using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Aegis.Application.Interfaces;
using Aegis.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Aegis.Infrastructure.Services
{
    /// <summary>
    /// [Zero Hard-code & Resilience] Bộ điều phối tự động vá và đồng bộ cấu trúc cơ sở dữ liệu.
    /// Tự động phát hiện các file *.sql từ thư mục cấu hình ngoài (Config/DbPatches)
    /// hoặc fallback qua Embedded Resources trong Assembly.
    /// </summary>
    public class DatabasePatcher : IDatabasePatcher
    {
        private readonly AegisDbContext _db;
        private readonly IConfiguration _config;
        private readonly ILogger<DatabasePatcher> _logger;

        public DatabasePatcher(
            AegisDbContext db,
            IConfiguration config,
            ILogger<DatabasePatcher> logger)
        {
            _db = db;
            _config = config;
            _logger = logger;
        }

        public async Task<int> ApplyPendingPatchesAsync(CancellationToken cancellationToken = default)
        {
            if (!_db.Database.IsNpgsql())
            {
                _logger.LogInformation("[DatabasePatcher] Non-Postgres database detected, skipping SQL patches.");
                return 0;
            }

            int executedStatements = 0;

            try
            {
                // 1. Đảm bảo bảng lịch sử bản vá & bảng ISMS Unified Assets luôn tồn tại
                await EnsurePatchHistoryTableExistsAsync(cancellationToken);
                await EnsureUnifiedIsmsAssetTablesAsync(cancellationToken);
                await EnsureOmniWorkTablesAsync(cancellationToken);
                await EnsureSmartFormTablesAsync(cancellationToken);
                await EnsureAssetFinancialTablesAsync(cancellationToken);

                // 2. Thu thập danh sách các bản vá (ưu tiên thư mục Config ngoài -> fallback Embedded)
                var patchSources = GetPatchSources();
                _logger.LogInformation("[DatabasePatcher] Found {Count} patch sources to evaluate.", patchSources.Count);

                var appliedPatches = await GetAppliedPatchesAsync(cancellationToken);

                foreach (var patch in patchSources.OrderBy(p => p.Key))
                {
                    string patchName = patch.Key;
                    string sqlContent = patch.Value;
                    string checksum = ComputeSha256(sqlContent);

                    // Bản vá 01_Emergency luôn được chạy để bảo đảm kiểu dữ liệu; các bản vá khác chỉ bỏ qua khi cùng Checksum
                    bool isEmergency = patchName.Contains("Emergency", StringComparison.OrdinalIgnoreCase);
                    if (!isEmergency && appliedPatches.TryGetValue(patchName, out var existingChecksum) &&
                        string.Equals(existingChecksum, checksum, StringComparison.OrdinalIgnoreCase))
                    {
                        _logger.LogDebug("[DatabasePatcher] Patch '{PatchName}' unchanged (checksum matched). Skipping.", patchName);
                        continue;
                    }

                    _logger.LogInformation("[DatabasePatcher] Applying patch '{PatchName}'...", patchName);
                    var statements = SplitSqlStatements(sqlContent);
                    int patchSuccessCount = 0;
                    int patchFailCount = 0;
                    var errorLogs = new List<string>();

                    foreach (var stmt in statements)
                    {
                        if (string.IsNullOrWhiteSpace(stmt)) continue;

                        try
                        {
                            await _db.Database.ExecuteSqlRawAsync(stmt, cancellationToken);
                            patchSuccessCount++;
                            executedStatements++;
                        }
                        catch (Exception ex)
                        {
                            patchFailCount++;
                            string err = $"Failed: {stmt.Trim().Substring(0, Math.Min(60, stmt.Trim().Length))}... -> {ex.Message}";
                            errorLogs.Add(err);
                            _logger.LogWarning("[DatabasePatcher] Statement notice in '{PatchName}': {Message}", patchName, ex.Message);
                        }
                    }

                    bool overallSuccess = patchFailCount == 0 || patchSuccessCount > 0;
                    string logSummary = $"Success: {patchSuccessCount}, Notices: {patchFailCount}. " + string.Join(" | ", errorLogs.Take(3));

                    await RecordPatchExecutionAsync(patchName, checksum, overallSuccess, logSummary, cancellationToken);
                    _logger.LogInformation("[DatabasePatcher] Patch '{PatchName}' completed ({SuccessCount} statements executed).", patchName, patchSuccessCount);
                }
            }
            catch (Exception exGlobal)
            {
                _logger.LogError(exGlobal, "[DatabasePatcher] Critical error during database patching: {Message}", exGlobal.Message);
            }

            return executedStatements;
        }

        private async Task EnsurePatchHistoryTableExistsAsync(CancellationToken ct)
        {
            const string createTableSql = @"
                CREATE TABLE IF NOT EXISTS ""__AegisPatchHistory"" (
                    ""PatchFileName"" text PRIMARY KEY,
                    ""Checksum"" text,
                    ""AppliedAt"" timestamp with time zone NOT NULL DEFAULT now(),
                    ""Success"" boolean NOT NULL DEFAULT true,
                    ""ExecutionLog"" text
                );
                ALTER TABLE ""__AegisPatchHistory"" ADD COLUMN IF NOT EXISTS ""Checksum"" text;";
            await _db.Database.ExecuteSqlRawAsync(createTableSql, ct);
        }

        private async Task EnsureUnifiedIsmsAssetTablesAsync(CancellationToken ct)
        {
            const string sql = @"
                CREATE TABLE IF NOT EXISTS ""IsmsAssets"" (
                    ""Id"" uuid PRIMARY KEY,
                    ""TenantId"" uuid NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000'::uuid,
                    ""OrgTier"" text NOT NULL DEFAULT 'ORG',
                    ""AssetCode"" text NOT NULL,
                    ""AssetType"" text NOT NULL DEFAULT 'INFORMATION',
                    ""SubType"" text NOT NULL DEFAULT 'DATA_RECORD',
                    ""ParentSystemId"" uuid NULL,
                    ""MaterializedPath"" text NOT NULL DEFAULT '/',
                    ""Name"" text NOT NULL,
                    ""Classification"" text NOT NULL DEFAULT 'INTERNAL',
                    ""Status"" text NOT NULL DEFAULT 'ACTIVE',
                    ""OwnerUnit"" text NOT NULL DEFAULT '',
                    ""Custodian"" text NOT NULL DEFAULT '',
                    ""Location"" text NOT NULL DEFAULT '',
                    ""AcquiredDate"" text NOT NULL DEFAULT '',
                    ""ControlNote"" text NOT NULL DEFAULT '',
                    ""AttributesJson"" jsonb NOT NULL DEFAULT '{{}}'::jsonb,
                    ""LifecycleHistoryJson"" jsonb NOT NULL DEFAULT '[]'::jsonb,
                    ""AuditSeal"" text NOT NULL DEFAULT '',
                    ""CreatedAt"" timestamp with time zone NOT NULL DEFAULT now(),
                    ""UpdatedAt"" timestamp with time zone NOT NULL DEFAULT now()
                );
                CREATE INDEX IF NOT EXISTS ""IX_IsmsAssets_Tenant_Type"" ON ""IsmsAssets"" (""TenantId"", ""AssetType"", ""SubType"");
                CREATE INDEX IF NOT EXISTS ""IX_IsmsAssets_Tenant_Code"" ON ""IsmsAssets"" (""TenantId"", ""AssetCode"");
                CREATE INDEX IF NOT EXISTS ""IX_IsmsAssets_Attrs_GIN"" ON ""IsmsAssets"" USING gin (""AttributesJson"");

                CREATE TABLE IF NOT EXISTS ""IsmsAssetRelations"" (
                    ""Id"" uuid PRIMARY KEY,
                    ""TenantId"" uuid NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000'::uuid,
                    ""SourceAssetId"" uuid NOT NULL,
                    ""TargetAssetId"" uuid NULL,
                    ""RelationType"" text NOT NULL DEFAULT 'GOVERNED_BY',
                    ""ExternalTargetId"" text NOT NULL DEFAULT '',
                    ""ExternalTargetLabel"" text NOT NULL DEFAULT '',
                    ""Note"" text NOT NULL DEFAULT '',
                    ""CreatedAt"" timestamp with time zone NOT NULL DEFAULT now()
                );
                CREATE INDEX IF NOT EXISTS ""IX_IsmsAssetRelations_Source"" ON ""IsmsAssetRelations"" (""TenantId"", ""SourceAssetId"");

                CREATE TABLE IF NOT EXISTS ""AssetAttributeSchemas"" (
                    ""Id"" uuid PRIMARY KEY,
                    ""TenantId"" uuid NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000'::uuid,
                    ""SubType"" text NOT NULL,
                    ""FieldKey"" text NOT NULL,
                    ""Label"" text NOT NULL,
                    ""DataType"" text NOT NULL DEFAULT 'text',
                    ""OptionsJson"" jsonb NOT NULL DEFAULT '[]'::jsonb,
                    ""ExcelHeader"" text NOT NULL DEFAULT '',
                    ""ShowInTable"" boolean NOT NULL DEFAULT false,
                    ""DisplayOrder"" integer NOT NULL DEFAULT 0
                );
                CREATE INDEX IF NOT EXISTS ""IX_AssetAttributeSchemas_Tenant_SubType"" ON ""AssetAttributeSchemas"" (""TenantId"", ""SubType"");

                CREATE TABLE IF NOT EXISTS ""DynamicLedgerTemplates"" (
                    ""Id"" uuid PRIMARY KEY,
                    ""TenantId"" uuid NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000'::uuid,
                    ""TemplateCode"" text NOT NULL,
                    ""CategoryGroup"" text NOT NULL DEFAULT 'IT_SERVER_ROOM',
                    ""Title"" text NOT NULL,
                    ""Emoji"" text NOT NULL DEFAULT '📋',
                    ""IsItOrIsoIsolated"" boolean NOT NULL DEFAULT true,
                    ""DefaultCadence"" text NOT NULL DEFAULT 'DAILY',
                    ""ColumnsJson"" jsonb NOT NULL DEFAULT '[]'::jsonb,
                    ""SampleRowsJson"" jsonb NOT NULL DEFAULT '[]'::jsonb,
                    ""AutoIncidentOnError"" boolean NOT NULL DEFAULT true,
                    ""IsActive"" boolean NOT NULL DEFAULT true,
                    ""CreatedAt"" timestamp with time zone NOT NULL DEFAULT now(),
                    ""UpdatedAt"" timestamp with time zone NOT NULL DEFAULT now()
                );
                CREATE UNIQUE INDEX IF NOT EXISTS ""IX_DynamicLedgerTemplates_Tenant_Code"" ON ""DynamicLedgerTemplates"" (""TenantId"", ""TemplateCode"");";
            await _db.Database.ExecuteSqlRawAsync(sql, ct);
        }

        private async Task EnsureSmartFormTablesAsync(CancellationToken ct)
        {
            const string sql = @"
                CREATE TABLE IF NOT EXISTS ""SmartFormTemplates"" (
                    ""Id"" uuid PRIMARY KEY,
                    ""TenantId"" uuid NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000'::uuid,
                    ""TemplateCode"" text NOT NULL,
                    ""DocSubType"" text NOT NULL DEFAULT 'CONTRACT',
                    ""Name"" text NOT NULL,
                    ""OutputFormat"" text NOT NULL DEFAULT 'HTML',
                    ""BodyTemplate"" text NOT NULL DEFAULT '',
                    ""BindingSchemaJson"" jsonb NOT NULL DEFAULT '{{}}'::jsonb,
                    ""DynamicTablesJson"" jsonb NOT NULL DEFAULT '[]'::jsonb,
                    ""DefaultApprovalMode"" text NOT NULL DEFAULT 'MAKER_CHECKER_PUBLISHER',
                    ""DefaultPolicyCode"" text NOT NULL DEFAULT 'CONTRACT',
                    ""IsActive"" boolean NOT NULL DEFAULT true,
                    ""CreatedAt"" timestamp with time zone NOT NULL DEFAULT now(),
                    ""UpdatedAt"" timestamp with time zone NOT NULL DEFAULT now()
                );
                CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SmartFormTemplates_Tenant_Code"" ON ""SmartFormTemplates"" (""TenantId"", ""TemplateCode"");

                CREATE TABLE IF NOT EXISTS ""DocumentTaxonomyNodes"" (
                    ""Id"" uuid PRIMARY KEY,
                    ""TenantId"" uuid NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000'::uuid,
                    ""NodeCode"" text NOT NULL,
                    ""DisplayName"" text NOT NULL,
                    ""ParentNodeCode"" text NOT NULL DEFAULT '',
                    ""AllowedChildCodesJson"" jsonb NOT NULL DEFAULT '[]'::jsonb,
                    ""DefaultPolicyCode"" text NOT NULL DEFAULT '',
                    ""DefaultInspectionCode"" text NOT NULL DEFAULT '',
                    ""OrgTierScope"" text NOT NULL DEFAULT 'ALL',
                    ""DisplayOrder"" integer NOT NULL DEFAULT 0
                );
                CREATE UNIQUE INDEX IF NOT EXISTS ""IX_DocumentTaxonomyNodes_Tenant_Code"" ON ""DocumentTaxonomyNodes"" (""TenantId"", ""NodeCode"");

                CREATE TABLE IF NOT EXISTS ""InspectionChecklistTemplates"" (
                    ""Id"" uuid PRIMARY KEY,
                    ""TenantId"" uuid NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000'::uuid,
                    ""ChecklistCode"" text NOT NULL,
                    ""DocSubType"" text NOT NULL DEFAULT 'CONTRACT',
                    ""Title"" text NOT NULL,
                    ""CriteriaJson"" jsonb NOT NULL DEFAULT '[]'::jsonb,
                    ""CreatedAt"" timestamp with time zone NOT NULL DEFAULT now()
                );

                CREATE TABLE IF NOT EXISTS ""DocumentDefectRecords"" (
                    ""Id"" uuid PRIMARY KEY,
                    ""TenantId"" uuid NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000'::uuid,
                    ""DefectCode"" text NOT NULL,
                    ""DocumentAssetId"" uuid NOT NULL,
                    ""ChecklistCode"" text NOT NULL DEFAULT '',
                    ""CriterionKey"" text NOT NULL DEFAULT '',
                    ""Severity"" text NOT NULL DEFAULT 'MAJOR',
                    ""Title"" text NOT NULL DEFAULT '',
                    ""Description"" text NOT NULL DEFAULT '',
                    ""AssignedOuOrGroup"" text NOT NULL DEFAULT '',
                    ""LinkedWorkItemCode"" text NOT NULL DEFAULT '',
                    ""Status"" text NOT NULL DEFAULT 'OPEN',
                    ""ReportedBy"" text NOT NULL DEFAULT '',
                    ""CreatedAt"" timestamp with time zone NOT NULL DEFAULT now()
                );
                CREATE INDEX IF NOT EXISTS ""IX_DocumentDefectRecords_Doc"" ON ""DocumentDefectRecords"" (""TenantId"", ""DocumentAssetId"", ""Status"");

                CREATE TABLE IF NOT EXISTS ""VariableAliasMappings"" (
                    ""Id"" uuid PRIMARY KEY,
                    ""TenantId"" uuid NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000'::uuid,
                    ""AliasName"" text NOT NULL,
                    ""CanonicalKey"" text NOT NULL,
                    ""DefaultPipes"" text NOT NULL DEFAULT '',
                    ""SourceDomain"" text NOT NULL DEFAULT 'CUSTOMER',
                    ""IsActive"" boolean NOT NULL DEFAULT true
                );

                CREATE TABLE IF NOT EXISTS ""DataMappingProfiles"" (
                    ""Id"" uuid PRIMARY KEY,
                    ""TenantId"" uuid NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000'::uuid,
                    ""ProfileCode"" text NOT NULL,
                    ""Name"" text NOT NULL,
                    ""SourceType"" text NOT NULL DEFAULT 'CSV_XLSX',
                    ""TargetMode"" text NOT NULL DEFAULT 'BOTH',
                    ""TargetSubType"" text NOT NULL DEFAULT 'CUSTOMER_PROFILE',
                    ""TableName"" text NOT NULL DEFAULT 'FinancialIndicators',
                    ""HeaderSignatureHash"" text NOT NULL DEFAULT '',
                    ""ColumnMappingsJson"" jsonb NOT NULL DEFAULT '[]'::jsonb,
                    ""UpdatedAt"" timestamp with time zone NOT NULL DEFAULT now()
                );";
            await _db.Database.ExecuteSqlRawAsync(sql, ct);
        }

        private async Task EnsureAssetFinancialTablesAsync(CancellationToken ct)
        {
            const string sql = @"
                CREATE TABLE IF NOT EXISTS ""AssetFinancialProfiles"" (
                    ""Id"" uuid PRIMARY KEY,
                    ""TenantId"" uuid NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000'::uuid,
                    ""AssetId"" uuid NOT NULL,
                    ""AssetCode"" text NOT NULL,
                    ""UnitOfMeasure"" text NOT NULL DEFAULT 'Cái',
                    ""Quantity"" numeric(18,4) NOT NULL DEFAULT 1,
                    ""AvailableQuantity"" numeric(18,4) NOT NULL DEFAULT 1,
                    ""ReservedQuantity"" numeric(18,4) NOT NULL DEFAULT 0,
                    ""UnitConversionJson"" jsonb NOT NULL DEFAULT '{{}}'::jsonb,
                    ""CurrencyCode"" text NOT NULL DEFAULT 'VND',
                    ""ExchangeRate"" numeric(18,6) NOT NULL DEFAULT 1,
                    ""OriginalCost"" numeric(18,2) NOT NULL DEFAULT 0,
                    ""AccumulatedDepreciation"" numeric(18,2) NOT NULL DEFAULT 0,
                    ""NetBookValue"" numeric(18,2) NOT NULL DEFAULT 0,
                    ""FairMarketValue"" numeric(18,2) NOT NULL DEFAULT 0,
                    ""SalvageValue"" numeric(18,2) NOT NULL DEFAULT 0,
                    ""DepreciationMethod"" text NOT NULL DEFAULT 'STRAIGHT_LINE',
                    ""UsefulLifeMonths"" integer NOT NULL DEFAULT 60,
                    ""TotalExpectedUnits"" numeric(18,4) NOT NULL DEFAULT 0,
                    ""InServiceDate"" text NOT NULL DEFAULT '',
                    ""AccountingClass"" text NOT NULL DEFAULT 'FIXED_ASSET_TANGIBLE',
                    ""GlAssetAccount"" text NOT NULL DEFAULT '2113',
                    ""GlDeprAccount"" text NOT NULL DEFAULT '2141',
                    ""GlExpenseAccount"" text NOT NULL DEFAULT '6424',
                    ""CostCenterCode"" text NOT NULL DEFAULT 'HO',
                    ""VatRate"" numeric(6,4) NOT NULL DEFAULT 0.10,
                    ""UpdatedAt"" timestamp with time zone NOT NULL DEFAULT now()
                );
                CREATE UNIQUE INDEX IF NOT EXISTS ""IX_AssetFinancialProfiles_Tenant_Code"" ON ""AssetFinancialProfiles"" (""TenantId"", ""AssetCode"");

                CREATE TABLE IF NOT EXISTS ""AccountingJournalEntries"" (
                    ""Id"" uuid PRIMARY KEY,
                    ""TenantId"" uuid NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000'::uuid,
                    ""JournalCode"" text NOT NULL,
                    ""EventType"" text NOT NULL,
                    ""AssetId"" uuid NOT NULL,
                    ""AssetCode"" text NOT NULL,
                    ""DebitAccount"" text NOT NULL,
                    ""CreditAccount"" text NOT NULL,
                    ""Amount"" numeric(18,2) NOT NULL DEFAULT 0,
                    ""CurrencyCode"" text NOT NULL DEFAULT 'VND',
                    ""BaseCurrencyAmount"" numeric(18,2) NOT NULL DEFAULT 0,
                    ""CostCenterCode"" text NOT NULL DEFAULT 'HO',
                    ""SourceDocumentCode"" text NOT NULL DEFAULT '',
                    ""Description"" text NOT NULL DEFAULT '',
                    ""AuditSeal"" text NOT NULL DEFAULT '',
                    ""PostedAt"" timestamp with time zone NOT NULL DEFAULT now()
                );
                CREATE INDEX IF NOT EXISTS ""IX_AccountingJournalEntries_Tenant_Asset"" ON ""AccountingJournalEntries"" (""TenantId"", ""AssetCode"", ""PostedAt"");";
            await _db.Database.ExecuteSqlRawAsync(sql, ct);
        }

        private async Task EnsureOmniWorkTablesAsync(CancellationToken ct)
        {
            const string sql = @"
                CREATE TABLE IF NOT EXISTS ""OrgWorkItems"" (
                    ""Id"" uuid PRIMARY KEY,
                    ""TenantId"" uuid NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000'::uuid,
                    ""ItemCode"" text NOT NULL,
                    ""Title"" text NOT NULL,
                    ""Description"" text NOT NULL DEFAULT '',
                    ""SourceOrigin"" text NOT NULL DEFAULT 'AD_HOC',
                    ""SourceRefId"" text NOT NULL DEFAULT '',
                    ""Department"" text NOT NULL DEFAULT 'GENERAL',
                    ""OrgTier"" text NOT NULL DEFAULT 'ORG',
                    ""VisibilityScope"" text NOT NULL DEFAULT 'TENANT_SHARED',
                    ""Priority"" text NOT NULL DEFAULT 'MEDIUM',
                    ""Status"" text NOT NULL DEFAULT 'OPEN',
                    ""AssigneeName"" text NOT NULL DEFAULT '',
                    ""AssigneeEmail"" text NOT NULL DEFAULT '',
                    ""ReporterName"" text NOT NULL DEFAULT '',
                    ""SlaTargetHours"" integer NOT NULL DEFAULT 24,
                    ""DueAt"" timestamp with time zone NOT NULL DEFAULT now(),
                    ""SlaState"" text NOT NULL DEFAULT 'ON_TRACK',
                    ""SlaWarned75At"" timestamp with time zone NULL,
                    ""SlaEscalated100At"" timestamp with time zone NULL,
                    ""EscalatedTo"" text NOT NULL DEFAULT '',
                    ""MetadataJson"" jsonb NOT NULL DEFAULT '{{}}'::jsonb,
                    ""CreatedAt"" timestamp with time zone NOT NULL DEFAULT now(),
                    ""UpdatedAt"" timestamp with time zone NOT NULL DEFAULT now(),
                    ""CompletedAt"" timestamp with time zone NULL
                );
                CREATE INDEX IF NOT EXISTS ""IX_OrgWorkItems_Tenant_Scope"" ON ""OrgWorkItems"" (""TenantId"", ""VisibilityScope"", ""Status"");
                CREATE INDEX IF NOT EXISTS ""IX_OrgWorkItems_Tenant_SLA"" ON ""OrgWorkItems"" (""TenantId"", ""SlaState"", ""DueAt"");
                CREATE INDEX IF NOT EXISTS ""IX_OrgWorkItems_Meta_GIN"" ON ""OrgWorkItems"" USING gin (""MetadataJson"");

                CREATE TABLE IF NOT EXISTS ""WorkflowTemplates"" (
                    ""Id"" uuid PRIMARY KEY,
                    ""TenantId"" uuid NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000'::uuid,
                    ""TemplateCode"" text NOT NULL,
                    ""Name"" text NOT NULL,
                    ""Department"" text NOT NULL DEFAULT 'IT',
                    ""OrgTier"" text NOT NULL DEFAULT 'ORG',
                    ""SourceOrigin"" text NOT NULL DEFAULT 'SCHEDULED',
                    ""Cadence"" text NOT NULL DEFAULT 'WEEKLY',
                    ""DefaultSlaHours"" integer NOT NULL DEFAULT 24,
                    ""DefaultPriority"" text NOT NULL DEFAULT 'MEDIUM',
                    ""VisibilityScope"" text NOT NULL DEFAULT 'TENANT_SHARED',
                    ""AutoAssignRole"" text NOT NULL DEFAULT '',
                    ""EscalationTarget"" text NOT NULL DEFAULT 'Trưởng phòng / Lãnh đạo',
                    ""ChecklistJson"" jsonb NOT NULL DEFAULT '[]'::jsonb,
                    ""IsActive"" boolean NOT NULL DEFAULT true,
                    ""LastGeneratedAt"" timestamp with time zone NULL,
                    ""NextRunAt"" timestamp with time zone NULL,
                    ""CreatedAt"" timestamp with time zone NOT NULL DEFAULT now()
                );
                CREATE INDEX IF NOT EXISTS ""IX_WorkflowTemplates_Tenant_Cadence"" ON ""WorkflowTemplates"" (""TenantId"", ""Cadence"", ""IsActive"");

                CREATE TABLE IF NOT EXISTS ""WorkItemLogs"" (
                    ""Id"" uuid PRIMARY KEY,
                    ""TenantId"" uuid NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000'::uuid,
                    ""WorkItemId"" uuid NOT NULL,
                    ""ActorName"" text NOT NULL DEFAULT 'System',
                    ""ActionType"" text NOT NULL DEFAULT 'CREATED',
                    ""Note"" text NOT NULL DEFAULT '',
                    ""PayloadJson"" jsonb NOT NULL DEFAULT '{{}}'::jsonb,
                    ""AuditSeal"" text NOT NULL DEFAULT '',
                    ""CreatedAt"" timestamp with time zone NOT NULL DEFAULT now()
                );
                CREATE INDEX IF NOT EXISTS ""IX_WorkItemLogs_Item"" ON ""WorkItemLogs"" (""TenantId"", ""WorkItemId"", ""CreatedAt"");

                ALTER TABLE ""OrgWorkItems"" ADD COLUMN IF NOT EXISTS ""SlaPausedAt"" timestamp with time zone NULL;
                ALTER TABLE ""OrgWorkItems"" ADD COLUMN IF NOT EXISTS ""PausedMinutes"" integer NOT NULL DEFAULT 0;
                ALTER TABLE ""OrgWorkItems"" ADD COLUMN IF NOT EXISTS ""ProgressPercent"" integer NOT NULL DEFAULT 0;
                ALTER TABLE ""OrgWorkItems"" ADD COLUMN IF NOT EXISTS ""ChecklistStateJson"" jsonb NOT NULL DEFAULT '[]'::jsonb;
                ALTER TABLE ""OrgWorkItems"" ADD COLUMN IF NOT EXISTS ""ResolutionSummary"" text NOT NULL DEFAULT '';
                ALTER TABLE ""OrgWorkItems"" ADD COLUMN IF NOT EXISTS ""EvidenceJson"" jsonb NOT NULL DEFAULT '[]'::jsonb;
                ALTER TABLE ""OrgWorkItems"" ADD COLUMN IF NOT EXISTS ""CsatScore"" integer NULL;
                ALTER TABLE ""OrgWorkItems"" ADD COLUMN IF NOT EXISTS ""CsatComment"" text NOT NULL DEFAULT '';
                ALTER TABLE ""WorkItemLogs"" ADD COLUMN IF NOT EXISTS ""PrevSeal"" text NOT NULL DEFAULT 'GENESIS';

                ALTER TABLE ""OrgWorkItems"" ADD COLUMN IF NOT EXISTS ""RequesterActorType"" text NOT NULL DEFAULT 'HUMAN_STAFF';
                ALTER TABLE ""OrgWorkItems"" ADD COLUMN IF NOT EXISTS ""RequesterActorId"" text NOT NULL DEFAULT '';
                ALTER TABLE ""OrgWorkItems"" ADD COLUMN IF NOT EXISTS ""ExecutorActorType"" text NOT NULL DEFAULT 'HUMAN_STAFF';
                ALTER TABLE ""OrgWorkItems"" ADD COLUMN IF NOT EXISTS ""ExecutorActorId"" text NOT NULL DEFAULT '';
                ALTER TABLE ""OrgWorkItems"" ADD COLUMN IF NOT EXISTS ""PartnerTenantCode"" text NOT NULL DEFAULT '';
                ALTER TABLE ""OrgWorkItems"" ADD COLUMN IF NOT EXISTS ""SharedCustomerRef"" text NOT NULL DEFAULT '';
                ALTER TABLE ""OrgWorkItems"" ADD COLUMN IF NOT EXISTS ""ReferralCode"" text NOT NULL DEFAULT '';
                ALTER TABLE ""OrgWorkItems"" ADD COLUMN IF NOT EXISTS ""HitlRequired"" boolean NOT NULL DEFAULT false;
                ALTER TABLE ""OrgWorkItems"" ADD COLUMN IF NOT EXISTS ""HitlApprovedBy"" text NOT NULL DEFAULT '';
                ALTER TABLE ""OrgWorkItems"" ADD COLUMN IF NOT EXISTS ""HitlApprovedAt"" timestamp with time zone NULL;
                ALTER TABLE ""OrgWorkItems"" ADD COLUMN IF NOT EXISTS ""HopCount"" integer NOT NULL DEFAULT 0;

                CREATE TABLE IF NOT EXISTS ""WorkforceActors"" (
                    ""Id"" uuid PRIMARY KEY,
                    ""TenantId"" uuid NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000'::uuid,
                    ""ActorCode"" text NOT NULL,
                    ""DisplayName"" text NOT NULL,
                    ""ActorType"" text NOT NULL DEFAULT 'HUMAN_STAFF',
                    ""Department"" text NOT NULL DEFAULT 'GENERAL',
                    ""CapabilitiesJson"" jsonb NOT NULL DEFAULT '[]'::jsonb,
                    ""HumanSponsorId"" text NOT NULL DEFAULT '',
                    ""ConfidenceThreshold"" double precision NOT NULL DEFAULT 0.95,
                    ""MaxConcurrentTasks"" integer NOT NULL DEFAULT 10,
                    ""ExecutionBudgetJson"" jsonb NOT NULL DEFAULT '{{}}'::jsonb,
                    ""IsActive"" boolean NOT NULL DEFAULT true,
                    ""CreatedAt"" timestamp with time zone NOT NULL DEFAULT now()
                );

                CREATE TABLE IF NOT EXISTS ""PartnerAgreements"" (
                    ""Id"" uuid PRIMARY KEY,
                    ""TenantId"" uuid NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000'::uuid,
                    ""AgreementCode"" text NOT NULL,
                    ""PartnerName"" text NOT NULL,
                    ""PartnerTenantCode"" text NOT NULL,
                    ""SharedCustomerScope"" text NOT NULL DEFAULT '',
                    ""CrossOrgSlaHours"" integer NOT NULL DEFAULT 24,
                    ""BenefitShareJson"" jsonb NOT NULL DEFAULT '{{}}'::jsonb,
                    ""MaskedFieldsJson"" jsonb NOT NULL DEFAULT '[]'::jsonb,
                    ""IsActive"" boolean NOT NULL DEFAULT true,
                    ""CreatedAt"" timestamp with time zone NOT NULL DEFAULT now()
                );

                CREATE TABLE IF NOT EXISTS ""CausalWorkFlows"" (
                    ""Id"" uuid PRIMARY KEY,
                    ""TenantId"" uuid NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000'::uuid,
                    ""FlowCode"" text NOT NULL,
                    ""Title"" text NOT NULL,
                    ""WorkDomain"" text NOT NULL DEFAULT 'SERVICE_OPS',
                    ""Status"" text NOT NULL DEFAULT 'RUNNING',
                    ""TargetOutcomeJson"" jsonb NOT NULL DEFAULT '{{}}'::jsonb,
                    ""NodesJson"" jsonb NOT NULL DEFAULT '[]'::jsonb,
                    ""CriticalPathHours"" double precision NOT NULL DEFAULT 0,
                    ""SequentialSumHours"" double precision NOT NULL DEFAULT 0,
                    ""OutcomeScore"" double precision NOT NULL DEFAULT 0,
                    ""OutcomePassed"" boolean NOT NULL DEFAULT false,
                    ""AuditSeal"" text NOT NULL DEFAULT '',
                    ""CreatedAt"" timestamp with time zone NOT NULL DEFAULT now(),
                    ""CompletedAt"" timestamp with time zone NULL
                );

                CREATE TABLE IF NOT EXISTS ""IoTSensorEndpoints"" (
                    ""Id"" uuid PRIMARY KEY,
                    ""TenantId"" uuid NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000'::uuid,
                    ""SensorCode"" text NOT NULL,
                    ""SensorName"" text NOT NULL,
                    ""SensorCategory"" text NOT NULL DEFAULT 'TEMPERATURE_HUMIDITY',
                    ""LocationLabel"" text NOT NULL DEFAULT '',
                    ""OrgTier"" text NOT NULL DEFAULT 'ORG',
                    ""TargetWorkDomain"" text NOT NULL DEFAULT 'IT_ISMS',
                    ""VisibilityScope"" text NOT NULL DEFAULT 'IT_ISMS_ONLY',
                    ""GeoLat"" double precision NOT NULL DEFAULT 0,
                    ""GeoLng"" double precision NOT NULL DEFAULT 0,
                    ""GeofenceRadiusMeters"" double precision NOT NULL DEFAULT 100,
                    ""ThresholdRulesJson"" jsonb NOT NULL DEFAULT '{{}}'::jsonb,
                    ""LastReadingJson"" jsonb NOT NULL DEFAULT '{{}}'::jsonb,
                    ""IsActive"" boolean NOT NULL DEFAULT true,
                    ""LastSeenAt"" timestamp with time zone NULL,
                    ""CreatedAt"" timestamp with time zone NOT NULL DEFAULT now()
                );

                CREATE TABLE IF NOT EXISTS ""OmniResources"" (
                    ""Id"" uuid PRIMARY KEY,
                    ""TenantId"" uuid NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000'::uuid,
                    ""ResourceCode"" text NOT NULL,
                    ""Name"" text NOT NULL,
                    ""ResourceType"" text NOT NULL DEFAULT 'SKU_STOCK',
                    ""Unit"" text NOT NULL DEFAULT 'Cái',
                    ""QuantityOnHand"" double precision NOT NULL DEFAULT 0,
                    ""MinSafetyStock"" double precision NOT NULL DEFAULT 5,
                    ""Status"" text NOT NULL DEFAULT 'AVAILABLE',
                    ""LocationLabel"" text NOT NULL DEFAULT '',
                    ""AttributesJson"" jsonb NOT NULL DEFAULT '{{}}'::jsonb,
                    ""UpdatedAt"" timestamp with time zone NOT NULL DEFAULT now()
                );

                CREATE TABLE IF NOT EXISTS ""GovernanceApprovals"" (
                    ""Id"" uuid PRIMARY KEY,
                    ""TenantId"" uuid NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000'::uuid,
                    ""CaseCode"" text NOT NULL,
                    ""Title"" text NOT NULL,
                    ""LinkedWorkItemId"" uuid NULL,
                    ""ApprovalMode"" text NOT NULL DEFAULT 'MAKER_CHECKER_PUBLISHER',
                    ""CurrentStage"" text NOT NULL DEFAULT 'MAKER_DRAFT',
                    ""MakerUserId"" text NOT NULL DEFAULT '',
                    ""CheckerUserId"" text NOT NULL DEFAULT '',
                    ""PublisherUserId"" text NOT NULL DEFAULT '',
                    ""TotalEligibleWeight"" double precision NOT NULL DEFAULT 100,
                    ""ThresholdPercent"" double precision NOT NULL DEFAULT 50,
                    ""RequireStrictGreaterThan"" boolean NOT NULL DEFAULT true,
                    ""VotesJson"" jsonb NOT NULL DEFAULT '[]'::jsonb,
                    ""AuditSeal"" text NOT NULL DEFAULT '',
                    ""CreatedAt"" timestamp with time zone NOT NULL DEFAULT now(),
                    ""UpdatedAt"" timestamp with time zone NOT NULL DEFAULT now()
                );

                CREATE TABLE IF NOT EXISTS ""HierarchicalPermissions"" (
                    ""Id"" uuid PRIMARY KEY,
                    ""TenantId"" uuid NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000'::uuid,
                    ""PolicyCode"" text NOT NULL,
                    ""DisplayName"" text NOT NULL,
                    ""TargetScope"" text NOT NULL DEFAULT 'DOMAIN',
                    ""TargetCode"" text NOT NULL,
                    ""ParentPolicyCode"" text NOT NULL DEFAULT 'TENANT_ROOT',
                    ""OrgTierScope"" text NOT NULL DEFAULT 'ALL',
                    ""RoleCrudapieMapJson"" jsonb NOT NULL DEFAULT '{{}}'::jsonb,
                    ""InheritFromParent"" boolean NOT NULL DEFAULT true,
                    ""IsApprovedLocked"" boolean NOT NULL DEFAULT false,
                    ""IsActive"" boolean NOT NULL DEFAULT true,
                    ""UpdatedAt"" timestamp with time zone NOT NULL DEFAULT now()
                );";
            await _db.Database.ExecuteSqlRawAsync(sql, ct);
        }

        private async Task<Dictionary<string, string>> GetAppliedPatchesAsync(CancellationToken ct)
        {
            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                using var cmd = _db.Database.GetDbConnection().CreateCommand();
                cmd.CommandText = @"SELECT ""PatchFileName"", COALESCE(""Checksum"", '') FROM ""__AegisPatchHistory"" WHERE ""Success"" = true;";
                if (cmd.Connection!.State != System.Data.ConnectionState.Open)
                {
                    await cmd.Connection.OpenAsync(ct);
                }
                using var reader = await cmd.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                {
                    map[reader.GetString(0)] = reader.IsDBNull(1) ? string.Empty : reader.GetString(1);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning("[DatabasePatcher] Could not read __AegisPatchHistory: {Message}", ex.Message);
            }
            return map;
        }

        private async Task RecordPatchExecutionAsync(string patchName, string checksum, bool success, string log, CancellationToken ct)
        {
            const string upsertSql = @"
                INSERT INTO ""__AegisPatchHistory"" (""PatchFileName"", ""Checksum"", ""AppliedAt"", ""Success"", ""ExecutionLog"")
                VALUES ({0}, {1}, now(), {2}, {3})
                ON CONFLICT (""PatchFileName"") DO UPDATE 
                SET ""Checksum"" = EXCLUDED.""Checksum"", ""AppliedAt"" = now(), ""Success"" = EXCLUDED.""Success"", ""ExecutionLog"" = EXCLUDED.""ExecutionLog"";";

            try
            {
                await _db.Database.ExecuteSqlRawAsync(upsertSql, new object[] { patchName, checksum, success, log }, ct);
            }
            catch (Exception ex)
            {
                _logger.LogWarning("[DatabasePatcher] Could not record patch '{PatchName}': {Message}", patchName, ex.Message);
            }
        }

        private static string ComputeSha256(string content)
        {
            var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(content ?? string.Empty));
            return Convert.ToHexString(bytes);
        }

        private Dictionary<string, string> GetPatchSources()
        {
            var sources = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            // 1. Kiểm tra thư mục cấu hình trên đĩa
            string configDir = _config["DatabasePatcher:ScriptsDirectory"] ?? "Config/DbPatches";
            string absolutePath = Path.IsPathRooted(configDir) 
                ? configDir 
                : Path.Combine(AppContext.BaseDirectory, configDir);

            if (Directory.Exists(absolutePath))
            {
                var files = Directory.GetFiles(absolutePath, "*.sql", SearchOption.TopDirectoryOnly);
                foreach (var file in files)
                {
                    string fileName = Path.GetFileName(file);
                    try
                    {
                        sources[fileName] = File.ReadAllText(file);
                        _logger.LogInformation("[DatabasePatcher] Loaded disk patch file: {FileName}", fileName);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "[DatabasePatcher] Failed to read disk patch file '{FileName}': {Message}", fileName, ex.Message);
                    }
                }
            }

            // 2. Fallback sang Embedded Resources nếu chưa có file đĩa tương ứng
            var assembly = typeof(AegisDbContext).Assembly;
            var resourceNames = assembly.GetManifestResourceNames()
                .Where(n => n.EndsWith(".sql", StringComparison.OrdinalIgnoreCase));

            foreach (var rName in resourceNames)
            {
                string shortName = rName.Split('.').Reverse().Skip(1).First() + ".sql";
                if (!sources.ContainsKey(shortName))
                {
                    try
                    {
                        using var stream = assembly.GetManifestResourceStream(rName);
                        if (stream != null)
                        {
                            using var reader = new StreamReader(stream);
                            sources[shortName] = reader.ReadToEnd();
                            _logger.LogInformation("[DatabasePatcher] Loaded embedded patch resource: {ResourceName} as {ShortName}", rName, shortName);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "[DatabasePatcher] Failed to read embedded resource '{ResourceName}': {Message}", rName, ex.Message);
                    }
                }
            }

            return sources;
        }

        private static List<string> SplitSqlStatements(string sql)
        {
            var list = new List<string>();
            if (string.IsNullOrWhiteSpace(sql)) return list;

            // Loại bỏ comment block /* ... */
            var withoutBlockComments = Regex.Replace(sql, @"/\*[\s\S]*?\*/", "", RegexOptions.Compiled);

            // Tách theo dòng, bảo toàn khối DO $$ ... END $$; của PostgreSQL
            var lines = withoutBlockComments.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);
            var sb = new StringBuilder();
            bool inDollarQuote = false;

            foreach (var rawLine in lines)
            {
                var trimmed = rawLine.Trim();
                // Bỏ qua dòng comment đơn -- (chỉ khi không ở trong khối $$)
                if (!inDollarQuote && trimmed.StartsWith("--")) continue;

                sb.AppendLine(rawLine);

                // Đếm số lần xuất hiện $$ trên dòng để theo dõi trạng thái mở/đóng khối PL/pgSQL
                int idx = 0;
                while ((idx = rawLine.IndexOf("$$", idx, StringComparison.Ordinal)) >= 0)
                {
                    inDollarQuote = !inDollarQuote;
                    idx += 2;
                }

                // Chỉ cắt câu lệnh khi đang ngoài khối $$ và dòng kết thúc bằng dấu chấm phẩy ;
                if (!inDollarQuote && trimmed.EndsWith(";"))
                {
                    var stmt = sb.ToString().Trim();
                    if (!string.IsNullOrWhiteSpace(stmt))
                    {
                        list.Add(stmt);
                    }
                    sb.Clear();
                }
            }

            var remaining = sb.ToString().Trim();
            if (!string.IsNullOrWhiteSpace(remaining))
            {
                list.Add(remaining);
            }

            return list;
        }
    }
}
