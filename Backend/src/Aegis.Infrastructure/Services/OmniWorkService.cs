using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Aegis.Domain.Entities;
using Aegis.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Aegis.Infrastructure.Services
{
    public record CreateWorkItemInput(
        string Title,
        string Description,
        string SourceOrigin,
        string SourceRefId,
        string Department,
        string OrgTier,
        string VisibilityScope,
        string Priority,
        string AssigneeName,
        string AssigneeEmail,
        string ReporterName,
        int SlaTargetHours,
        string? MetadataJson = null,
        string? ChecklistStateJson = null,
        string RequesterActorType = "HUMAN_STAFF",
        string RequesterActorId = "",
        string ExecutorActorType = "HUMAN_STAFF",
        string ExecutorActorId = "",
        string PartnerTenantCode = "",
        string SharedCustomerRef = "",
        string ReferralCode = "",
        bool HitlRequired = false,
        int HopCount = 0);

    public record OmniWorkSweepSummary(
        int GeneratedFromTemplates,
        int Warned75Count,
        int Escalated100Count,
        DateTimeOffset SweptAt);

    public record OmniWorkKpiSummary(
        int TotalItems,
        int OpenItems,
        int ResolvedOrClosedItems,
        int OnTrackCount,
        int Warning75Count,
        int Breached100Count,
        double SlaCompliancePercent,
        double AverageResolutionHours,
        double AverageCsatScore,
        int CsatResponseCount,
        string BottleneckDepartment,
        int InternalAdvocacyCount,
        int PartnerCoDeliveryCount,
        int AiRobotExecutedCount,
        int MachineCustomerCount,
        int HitlPendingCount,
        double TotalHoursSavedByDag,
        double AutomationRatioPercent,
        Dictionary<string, int> ByOrigin,
        Dictionary<string, int> ByDepartment,
        Dictionary<string, int> ByOrgTier);

    public record DispatchAggregatedProgress(
        string DispatchId,
        int TotalTasks,
        int CompletedTasks,
        int AverageProgressPercent,
        int BreachedTasks);

    public class OmniWorkService
    {
        private readonly AegisDbContext _db;
        private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };
        private static volatile bool _tablesEnsured;

        private static readonly Dictionary<string, string[]> DefaultDepartmentPools = new(StringComparer.OrdinalIgnoreCase)
        {
            ["IT"] = new[] { "Cán bộ IT Trực 1", "Cán bộ IT Trực 2", "Chuyên viên ATTT" },
            ["IT_ISMS"] = new[] { "Cán bộ IT Trực 1", "Cán bộ IT Trực 2", "Chuyên viên ATTT" },
            ["CSKH"] = new[] { "Tư vấn viên CSKH 1", "Tư vấn viên CSKH 2", "Tổ trưởng CSKH" },
            ["CUSTOMER_CRM"] = new[] { "Tư vấn viên CSKH 1", "Tư vấn viên CSKH 2", "Tổ trưởng CSKH" },
            ["HR_PERSONNEL"] = new[] { "Chuyên viên Nhân sự 1", "Chuyên viên Nhân sự 2" },
            ["ORG_STRUCTURE"] = new[] { "Chuyên viên Tổ chức Cán bộ", "Trưởng ban Tổ chức" },
            ["ASSET_FACILITY"] = new[] { "Cán bộ Quản lý Tài sản 1", "Cán bộ Quản lý Tài sản 2" },
            ["SOP_PROCESS"] = new[] { "Chuyên viên Quy trình & ISO", "Trưởng ban Kiểm soát Nội bộ" },
            ["SERVICE_OPS"] = new[] { "Chuyên viên Vận hành Dịch vụ", "Kiểm soát viên Giao dịch" },
            ["FINANCE_ACCOUNTING"] = new[] { "Kế toán viên 1", "Kế toán viên 2" },
            ["CREDIT_RISK"] = new[] { "Cán bộ Tín dụng 1", "Chuyên viên Quản trị Rủi ro" },
            ["LEGAL_COMPLIANCE"] = new[] { "Chuyên viên Pháp chế 1", "Chuyên viên Pháp chế 2" },
            ["KE_TOAN"] = new[] { "Kế toán viên 1", "Kế toán viên 2" },
            ["NHAN_SU"] = new[] { "Chuyên viên Nhân sự 1", "Chuyên viên Nhân sự 2" },
            ["TIN_DUNG"] = new[] { "Cán bộ Tín dụng 1", "Cán bộ Tín dụng 2" },
            ["PHAP_CHE"] = new[] { "Chuyên viên Pháp chế 1", "Chuyên viên Pháp chế 2" },
            ["TRAN_OFFICE"] = new[] { "Giao dịch viên Trưởng", "Kiểm soát viên Giao dịch" },
            ["GENERAL"] = new[] { "Chuyên viên Tổng hợp 1", "Chuyên viên Tổng hợp 2" }
        };

        public OmniWorkService(AegisDbContext db) => _db = db;

        public async Task EnsureTablesAsync(CancellationToken ct = default)
        {
            if (_tablesEnsured || !_db.Database.IsNpgsql()) return;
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
                    ""SlaPausedAt"" timestamp with time zone NULL,
                    ""PausedMinutes"" integer NOT NULL DEFAULT 0,
                    ""EscalatedTo"" text NOT NULL DEFAULT '',
                    ""ProgressPercent"" integer NOT NULL DEFAULT 0,
                    ""ChecklistStateJson"" jsonb NOT NULL DEFAULT '[]'::jsonb,
                    ""ResolutionSummary"" text NOT NULL DEFAULT '',
                    ""EvidenceJson"" jsonb NOT NULL DEFAULT '[]'::jsonb,
                    ""CsatScore"" integer NULL,
                    ""CsatComment"" text NOT NULL DEFAULT '',
                    ""MetadataJson"" jsonb NOT NULL DEFAULT '{{}}'::jsonb,
                    ""CreatedAt"" timestamp with time zone NOT NULL DEFAULT now(),
                    ""UpdatedAt"" timestamp with time zone NOT NULL DEFAULT now(),
                    ""CompletedAt"" timestamp with time zone NULL
                );
                CREATE INDEX IF NOT EXISTS ""IX_OrgWorkItems_Tenant_Scope"" ON ""OrgWorkItems"" (""TenantId"", ""VisibilityScope"", ""Status"");
                CREATE INDEX IF NOT EXISTS ""IX_OrgWorkItems_Tenant_SLA"" ON ""OrgWorkItems"" (""TenantId"", ""SlaState"", ""DueAt"");
                CREATE INDEX IF NOT EXISTS ""IX_OrgWorkItems_Meta_GIN"" ON ""OrgWorkItems"" USING gin (""MetadataJson"");

                ALTER TABLE ""OrgWorkItems"" ADD COLUMN IF NOT EXISTS ""SlaPausedAt"" timestamp with time zone NULL;
                ALTER TABLE ""OrgWorkItems"" ADD COLUMN IF NOT EXISTS ""PausedMinutes"" integer NOT NULL DEFAULT 0;
                ALTER TABLE ""OrgWorkItems"" ADD COLUMN IF NOT EXISTS ""ProgressPercent"" integer NOT NULL DEFAULT 0;
                ALTER TABLE ""OrgWorkItems"" ADD COLUMN IF NOT EXISTS ""ChecklistStateJson"" jsonb NOT NULL DEFAULT '[]'::jsonb;
                ALTER TABLE ""OrgWorkItems"" ADD COLUMN IF NOT EXISTS ""ResolutionSummary"" text NOT NULL DEFAULT '';
                ALTER TABLE ""OrgWorkItems"" ADD COLUMN IF NOT EXISTS ""EvidenceJson"" jsonb NOT NULL DEFAULT '[]'::jsonb;
                ALTER TABLE ""OrgWorkItems"" ADD COLUMN IF NOT EXISTS ""CsatScore"" integer NULL;
                ALTER TABLE ""OrgWorkItems"" ADD COLUMN IF NOT EXISTS ""CsatComment"" text NOT NULL DEFAULT '';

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
                    ""PrevSeal"" text NOT NULL DEFAULT 'GENESIS',
                    ""AuditSeal"" text NOT NULL DEFAULT '',
                    ""CreatedAt"" timestamp with time zone NOT NULL DEFAULT now()
                );
                ALTER TABLE ""WorkItemLogs"" ADD COLUMN IF NOT EXISTS ""PrevSeal"" text NOT NULL DEFAULT 'GENESIS';
                CREATE INDEX IF NOT EXISTS ""IX_WorkItemLogs_Item"" ON ""WorkItemLogs"" (""TenantId"", ""WorkItemId"", ""CreatedAt"");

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
            _tablesEnsured = true;
        }

        private async Task<string> GetLastSealAsync(Guid tenantId, Guid workItemId, CancellationToken ct)
        {
            var last = await _db.WorkItemLogs.AsNoTracking()
                .Where(l => l.TenantId == tenantId && l.WorkItemId == workItemId)
                .OrderByDescending(l => l.CreatedAt)
                .Select(l => l.AuditSeal)
                .FirstOrDefaultAsync(ct);
            return string.IsNullOrWhiteSpace(last) ? "GENESIS" : last;
        }

        private async Task AppendChainedLogAsync(
            Guid tenantId,
            Guid workItemId,
            string actorName,
            string actionType,
            string note,
            object payload,
            DateTimeOffset now,
            CancellationToken ct,
            string? knownPrevSeal = null)
        {
            var prevSeal = knownPrevSeal ?? await GetLastSealAsync(tenantId, workItemId, ct);
            var seal = OmniWorkEngineHelper.ComputeAuditSeal(tenantId, workItemId, actionType, actorName, now, prevSeal);
            _db.WorkItemLogs.Add(new WorkItemLog
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                WorkItemId = workItemId,
                ActorName = actorName,
                ActionType = actionType,
                Note = note,
                PayloadJson = JsonSerializer.Serialize(payload),
                PrevSeal = prevSeal,
                AuditSeal = seal,
                CreatedAt = now
            });
        }

        public async Task<OrgWorkItem> CreateWorkItemAsync(
            Guid tenantId,
            CreateWorkItemInput input,
            string actorName,
            CancellationToken ct = default)
        {
            await EnsureTablesAsync(ct);
            var now = DateTimeOffset.UtcNow;
            var slaHours = Math.Clamp(input.SlaTargetHours <= 0 ? 24 : input.SlaTargetHours, 1, 8760);
            var origin = string.IsNullOrWhiteSpace(input.SourceOrigin) ? "AD_HOC" : input.SourceOrigin.Trim().ToUpperInvariant();
            var dept = string.IsNullOrWhiteSpace(input.Department) ? (origin == "ITSM" ? "IT" : "GENERAL") : input.Department.Trim().ToUpperInvariant();
            var scope = origin == "ITSM"
                ? "IT_ISMS_ONLY"
                : (string.IsNullOrWhiteSpace(input.VisibilityScope) ? "TENANT_SHARED" : input.VisibilityScope.Trim().ToUpperInvariant());

            string assignee = input.AssigneeName?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(assignee))
            {
                var pool = DefaultDepartmentPools.TryGetValue(dept, out var p) ? p : DefaultDepartmentPools["GENERAL"];
                var openDeptItems = await _db.OrgWorkItems.AsNoTracking()
                    .Where(w => w.TenantId == tenantId && w.Department == dept && w.Status != "RESOLVED" && w.Status != "CLOSED")
                    .ToListAsync(ct);
                assignee = OmniWorkEngineHelper.PickLeastLoadedAssignee(pool, openDeptItems);
            }

            var checklistJson = string.IsNullOrWhiteSpace(input.ChecklistStateJson)
                ? JsonSerializer.Serialize(new[]
                {
                    new ChecklistStepItem("Tiếp nhận & xác minh yêu cầu", false),
                    new ChecklistStepItem("Thực hiện xử lý & đính kèm bằng chứng", false),
                    new ChecklistStepItem("Nghiệm thu kết quả & đóng phiếu", false)
                })
                : input.ChecklistStateJson;

            var item = new OrgWorkItem
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                ItemCode = $"OW-{now:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}",
                Title = input.Title.Trim(),
                Description = input.Description ?? string.Empty,
                SourceOrigin = origin,
                SourceRefId = input.SourceRefId ?? string.Empty,
                Department = dept,
                OrgTier = string.IsNullOrWhiteSpace(input.OrgTier) ? "ORG" : input.OrgTier.Trim().ToUpperInvariant(),
                VisibilityScope = scope,
                Priority = string.IsNullOrWhiteSpace(input.Priority) ? "MEDIUM" : input.Priority.Trim().ToUpperInvariant(),
                Status = "OPEN",
                AssigneeName = assignee,
                AssigneeEmail = input.AssigneeEmail ?? string.Empty,
                ReporterName = string.IsNullOrWhiteSpace(input.ReporterName) ? actorName : input.ReporterName,
                RequesterActorType = string.IsNullOrWhiteSpace(input.RequesterActorType) ? "HUMAN_STAFF" : input.RequesterActorType.Trim().ToUpperInvariant(),
                RequesterActorId = input.RequesterActorId ?? string.Empty,
                ExecutorActorType = string.IsNullOrWhiteSpace(input.ExecutorActorType) ? "HUMAN_STAFF" : input.ExecutorActorType.Trim().ToUpperInvariant(),
                ExecutorActorId = input.ExecutorActorId ?? string.Empty,
                PartnerTenantCode = input.PartnerTenantCode ?? string.Empty,
                SharedCustomerRef = input.SharedCustomerRef ?? string.Empty,
                ReferralCode = input.ReferralCode ?? string.Empty,
                HitlRequired = input.HitlRequired,
                HopCount = input.HopCount,
                SlaTargetHours = slaHours,
                DueAt = now.AddHours(slaHours),
                SlaState = "ON_TRACK",
                ProgressPercent = 0,
                ChecklistStateJson = checklistJson,
                MetadataJson = string.IsNullOrWhiteSpace(input.MetadataJson) ? "{}" : input.MetadataJson,
                CreatedAt = now,
                UpdatedAt = now
            };

            _db.OrgWorkItems.Add(item);
            await AppendChainedLogAsync(
                tenantId,
                item.Id,
                actorName,
                "CREATED",
                $"Khởi tạo từ nguồn {item.SourceOrigin} (Scope: {item.VisibilityScope}, SLA: {slaHours}h, Giao: {assignee}).",
                new { item.ItemCode, item.SourceOrigin, item.VisibilityScope, item.SlaTargetHours, item.AssigneeName },
                now,
                ct,
                "GENESIS");

            await _db.SaveChangesAsync(ct);
            return item;
        }

        public async Task<OrgWorkItem?> TransitionWorkItemAsync(
            Guid tenantId,
            Guid workItemId,
            string newStatus,
            string? assigneeName,
            string actorName,
            string note,
            string? resolutionSummary = null,
            List<string>? evidenceRefs = null,
            CancellationToken ct = default)
        {
            await EnsureTablesAsync(ct);
            var item = await _db.OrgWorkItems.FirstOrDefaultAsync(w => w.Id == workItemId && w.TenantId == tenantId, ct);
            if (item == null) return null;

            var now = DateTimeOffset.UtcNow;
            var normalized = string.IsNullOrWhiteSpace(newStatus) ? item.Status : newStatus.Trim().ToUpperInvariant();
            var prevStatus = item.Status;

            OmniWorkEngineHelper.ApplySlaPauseOnTransition(item, prevStatus, normalized, now);

            item.Status = normalized;
            if (!string.IsNullOrWhiteSpace(assigneeName)) item.AssigneeName = assigneeName.Trim();
            if (!string.IsNullOrWhiteSpace(resolutionSummary)) item.ResolutionSummary = resolutionSummary.Trim();
            if (evidenceRefs != null && evidenceRefs.Count > 0)
            {
                var existing = JsonSerializer.Deserialize<List<string>>(item.EvidenceJson, JsonOpts) ?? new();
                existing.AddRange(evidenceRefs.Where(e => !string.IsNullOrWhiteSpace(e)));
                item.EvidenceJson = JsonSerializer.Serialize(existing.Distinct().ToList());
            }

            item.UpdatedAt = now;

            string actionType = "STATUS_CHANGED";
            if (normalized == "BLOCKED" && prevStatus != "BLOCKED") actionType = "SLA_PAUSED";
            else if (prevStatus == "BLOCKED" && normalized != "BLOCKED") actionType = "SLA_RESUMED";
            else if (normalized is "RESOLVED" or "CLOSED") actionType = "COMPLETED";

            if (normalized is "RESOLVED" or "CLOSED")
            {
                item.CompletedAt ??= now;
                item.SlaState = "MET";
                item.ProgressPercent = 100;
                await TryAutoCloseLinkedIsmsIncidentAsync(tenantId, item, actorName, ct);
            }
            else if (normalized != "BLOCKED")
            {
                var eval = OmniWorkEngineHelper.EvaluateSla(item.CreatedAt, item.DueAt, item.Status, item.SlaWarned75At, item.SlaEscalated100At, now);
                item.SlaState = eval.SlaState;
            }

            await AppendChainedLogAsync(
                tenantId,
                item.Id,
                actorName,
                actionType,
                string.IsNullOrWhiteSpace(note) ? $"Chuyển trạng thái {prevStatus} -> {normalized}." : note.Trim(),
                new { prevStatus, newStatus = normalized, item.AssigneeName, item.PausedMinutes, item.ResolutionSummary },
                now,
                ct);

            await _db.SaveChangesAsync(ct);
            return item;
        }

        private async Task TryAutoCloseLinkedIsmsIncidentAsync(Guid tenantId, OrgWorkItem item, string actorName, CancellationToken ct)
        {
            if (!string.Equals(item.SourceOrigin, "ITSM", StringComparison.OrdinalIgnoreCase) || string.IsNullOrWhiteSpace(item.SourceRefId))
                return;

            var incPreset = await _db.TenantCoordinatePresets
                .FirstOrDefaultAsync(p => p.TenantId == tenantId && p.CoordinateType == "AEGIS_ISMS_INCIDENT" && p.PresetCode == item.SourceRefId, ct);
            if (incPreset == null) return;

            try
            {
                var dict = JsonSerializer.Deserialize<Dictionary<string, object>>(incPreset.SynonymsJson, JsonOpts) ?? new();
                dict["status"] = "CLOSED";
                dict["closedByOmniWorkItem"] = item.ItemCode;
                dict["closedBy"] = actorName;
                dict["closedAt"] = DateTimeOffset.UtcNow;
                incPreset.SynonymsJson = JsonSerializer.Serialize(dict);
            }
            catch { /* preserve resilience if JSON differs */ }
        }

        public async Task<OrgWorkItem?> UpdateChecklistAsync(
            Guid tenantId,
            Guid workItemId,
            List<ChecklistStepItem> steps,
            string actorName,
            CancellationToken ct = default)
        {
            await EnsureTablesAsync(ct);
            var item = await _db.OrgWorkItems.FirstOrDefaultAsync(w => w.Id == workItemId && w.TenantId == tenantId, ct);
            if (item == null) return null;

            var now = DateTimeOffset.UtcNow;
            item.ChecklistStateJson = JsonSerializer.Serialize(steps);
            item.ProgressPercent = OmniWorkEngineHelper.ComputeChecklistProgress(steps);
            item.UpdatedAt = now;

            await AppendChainedLogAsync(
                tenantId,
                item.Id,
                actorName,
                "CHECKLIST_UPDATED",
                $"Cập nhật tiến độ checklist: {item.ProgressPercent}% ({steps.Count(s => s.Done)}/{steps.Count} bước).",
                new { item.ProgressPercent, doneCount = steps.Count(s => s.Done), totalCount = steps.Count },
                now,
                ct);

            await _db.SaveChangesAsync(ct);
            return item;
        }

        public async Task<OrgWorkItem?> SubmitCsatAsync(
            Guid tenantId,
            string itemCode,
            int score,
            string comment,
            CancellationToken ct = default)
        {
            await EnsureTablesAsync(ct);
            var item = await _db.OrgWorkItems
                .FirstOrDefaultAsync(w => w.TenantId == tenantId && w.ItemCode == itemCode.Trim().ToUpperInvariant(), ct);
            if (item == null) return null;

            var now = DateTimeOffset.UtcNow;
            item.CsatScore = Math.Clamp(score, 1, 5);
            item.CsatComment = comment?.Trim() ?? string.Empty;
            item.UpdatedAt = now;

            await AppendChainedLogAsync(
                tenantId,
                item.Id,
                string.IsNullOrWhiteSpace(item.ReporterName) ? "Khách hàng" : item.ReporterName,
                "CSAT_RATED",
                $"Đánh giá chất lượng dịch vụ: {item.CsatScore}/5 sao.",
                new { item.CsatScore, item.CsatComment },
                now,
                ct);

            await _db.SaveChangesAsync(ct);
            return item;
        }

        public async Task<ChainVerificationResult> VerifyWorkItemChainAsync(Guid tenantId, Guid workItemId, CancellationToken ct = default)
        {
            await EnsureTablesAsync(ct);
            var logs = await _db.WorkItemLogs.AsNoTracking()
                .Where(l => l.TenantId == tenantId && l.WorkItemId == workItemId)
                .OrderBy(l => l.CreatedAt)
                .ToListAsync(ct);
            return OmniWorkEngineHelper.VerifyAuditChain(logs);
        }

        public async Task<DispatchAggregatedProgress> GetDispatchProgressAsync(Guid tenantId, string dispatchId, CancellationToken ct = default)
        {
            await EnsureTablesAsync(ct);
            var tasks = await _db.OrgWorkItems.AsNoTracking()
                .Where(w => w.TenantId == tenantId && w.SourceOrigin == "DISPATCH" && w.SourceRefId == dispatchId)
                .ToListAsync(ct);

            if (tasks.Count == 0) return new DispatchAggregatedProgress(dispatchId, 0, 0, 0, 0);
            int completed = tasks.Count(t => t.Status is "RESOLVED" or "CLOSED");
            int avgProg = (int)Math.Round(tasks.Average(t => t.Status is "RESOLVED" or "CLOSED" ? 100 : t.ProgressPercent));
            int breached = tasks.Count(t => t.SlaState == "BREACHED_100");
            return new DispatchAggregatedProgress(dispatchId, tasks.Count, completed, avgProg, breached);
        }

        public async Task<int> SeedEnterpriseTemplatesAsync(Guid tenantId, CancellationToken ct = default)
        {
            await EnsureTablesAsync(ct);
            var existingCodes = await _db.WorkflowTemplates.AsNoTracking()
                .Where(t => t.TenantId == tenantId)
                .Select(t => t.TemplateCode)
                .ToListAsync(ct);
            var existingSet = new HashSet<string>(existingCodes, StringComparer.OrdinalIgnoreCase);

            var now = DateTimeOffset.UtcNow;
            var presets = new[]
            {
                new WorkflowTemplate { TenantId = tenantId, TemplateCode = "TPL-HR-MONTHLY", Name = "Đánh giá KPI, Chấm công & Biến động Nhân sự", Department = "HR_PERSONNEL", Cadence = "MONTHLY", DefaultSlaHours = 48, DefaultPriority = "MEDIUM", VisibilityScope = "TENANT_SHARED", AutoAssignRole = "Chuyên viên Nhân sự 1", EscalationTarget = "Trưởng phòng Nhân sự", NextRunAt = now },
                new WorkflowTemplate { TenantId = tenantId, TemplateCode = "TPL-ORG-QUARTERLY", Name = "Rà soát Cơ cấu Bộ máy, Định biên & Phân quyền Chi nhánh", Department = "ORG_STRUCTURE", Cadence = "QUARTERLY", DefaultSlaHours = 72, DefaultPriority = "MEDIUM", VisibilityScope = "TENANT_SHARED", AutoAssignRole = "Chuyên viên Tổ chức Cán bộ", EscalationTarget = "Ban Giám đốc", NextRunAt = now },
                new WorkflowTemplate { TenantId = tenantId, TemplateCode = "TPL-ASSET-MONTHLY", Name = "Kiểm kê Tài sản Vật lý & Lịch Bảo trì Cơ sở vật chất", Department = "ASSET_FACILITY", Cadence = "MONTHLY", DefaultSlaHours = 48, DefaultPriority = "MEDIUM", VisibilityScope = "TENANT_SHARED", AutoAssignRole = "Cán bộ Quản lý Tài sản 1", EscalationTarget = "Phó Giám đốc Hành chính", NextRunAt = now },
                new WorkflowTemplate { TenantId = tenantId, TemplateCode = "TPL-SOP-QUARTERLY", Name = "Rà soát & Cập nhật Quy trình Nghiệp vụ (SOP / ISO)", Department = "SOP_PROCESS", Cadence = "QUARTERLY", DefaultSlaHours = 72, DefaultPriority = "MEDIUM", VisibilityScope = "TENANT_SHARED", AutoAssignRole = "Chuyên viên Quy trình & ISO", EscalationTarget = "Trưởng ban Kiểm soát Nội bộ", NextRunAt = now },
                new WorkflowTemplate { TenantId = tenantId, TemplateCode = "TPL-SVC-WEEKLY", Name = "Kiểm tra Chất lượng Vận hành Dịch vụ & Quầy Giao dịch", Department = "SERVICE_OPS", Cadence = "WEEKLY", DefaultSlaHours = 24, DefaultPriority = "HIGH", VisibilityScope = "TENANT_SHARED", AutoAssignRole = "Chuyên viên Vận hành Dịch vụ", EscalationTarget = "Giám đốc Vận hành", NextRunAt = now },
                new WorkflowTemplate { TenantId = tenantId, TemplateCode = "TPL-CRM-WEEKLY", Name = "Tổng hợp Chăm sóc Khách hàng, CSAT & Xử lý Khiếu nại", Department = "CUSTOMER_CRM", Cadence = "WEEKLY", DefaultSlaHours = 12, DefaultPriority = "HIGH", VisibilityScope = "TENANT_SHARED", AutoAssignRole = "Tổ trưởng CSKH", EscalationTarget = "Giám đốc Dịch vụ Khách hàng", NextRunAt = now },
                new WorkflowTemplate { TenantId = tenantId, TemplateCode = "TPL-FIN-MONTHLY", Name = "Đối soát Sổ phụ & Khóa sổ Tài chính Kế toán", Department = "FINANCE_ACCOUNTING", Cadence = "MONTHLY", DefaultSlaHours = 48, DefaultPriority = "HIGH", VisibilityScope = "TENANT_SHARED", AutoAssignRole = "Kế toán viên 1", EscalationTarget = "Kế toán Trưởng", NextRunAt = now },
                new WorkflowTemplate { TenantId = tenantId, TemplateCode = "TPL-CRD-WEEKLY", Name = "Rà soát Hồ sơ Tín dụng & Tài sản Bảo đảm", Department = "CREDIT_RISK", Cadence = "WEEKLY", DefaultSlaHours = 24, DefaultPriority = "HIGH", VisibilityScope = "TENANT_SHARED", AutoAssignRole = "Cán bộ Tín dụng 1", EscalationTarget = "Giám đốc Chi nhánh", NextRunAt = now },
                new WorkflowTemplate { TenantId = tenantId, TemplateCode = "TPL-LEG-QUARTERLY", Name = "Kiểm tra Tuân thủ Pháp lý, Hợp đồng & Quy định Nhà nước", Department = "LEGAL_COMPLIANCE", Cadence = "QUARTERLY", DefaultSlaHours = 72, DefaultPriority = "MEDIUM", VisibilityScope = "TENANT_SHARED", AutoAssignRole = "Chuyên viên Pháp chế 1", EscalationTarget = "Trưởng ban Pháp chế", NextRunAt = now },
                new WorkflowTemplate { TenantId = tenantId, TemplateCode = "TPL-IT-DAILY", Name = "Kiểm tra Phòng máy, Sao lưu & An toàn Thông tin (PMC-02/AD-06)", Department = "IT_ISMS", Cadence = "DAILY", DefaultSlaHours = 4, DefaultPriority = "HIGH", VisibilityScope = "IT_ISMS_ONLY", AutoAssignRole = "Cán bộ IT Trực 1", EscalationTarget = "CISO / Trưởng phòng IT", NextRunAt = now }
            };

            int added = 0;
            foreach (var p in presets)
            {
                if (!existingSet.Contains(p.TemplateCode))
                {
                    _db.WorkflowTemplates.Add(p);
                    added++;
                }
            }

            if (added > 0) await _db.SaveChangesAsync(ct);
            return added;
        }

        public async Task<WorkflowTemplate?> UpdateTemplateConfigAsync(
            Guid tenantId,
            Guid templateId,
            string? cadence,
            string? department,
            int? defaultSlaHours,
            string? defaultPriority,
            string? visibilityScope,
            bool? isActive,
            CancellationToken ct = default)
        {
            await EnsureTablesAsync(ct);
            var tpl = await _db.WorkflowTemplates.FirstOrDefaultAsync(t => t.Id == templateId && t.TenantId == tenantId, ct);
            if (tpl == null) return null;

            var now = DateTimeOffset.UtcNow;
            if (!string.IsNullOrWhiteSpace(cadence))
            {
                tpl.Cadence = cadence.Trim().ToUpperInvariant();
                tpl.NextRunAt = OmniWorkEngineHelper.ComputeNextRunAt(tpl.Cadence, now);
            }
            if (!string.IsNullOrWhiteSpace(department)) tpl.Department = department.Trim().ToUpperInvariant();
            if (defaultSlaHours.HasValue) tpl.DefaultSlaHours = Math.Clamp(defaultSlaHours.Value, 1, 8760);
            if (!string.IsNullOrWhiteSpace(defaultPriority)) tpl.DefaultPriority = defaultPriority.Trim().ToUpperInvariant();
            if (!string.IsNullOrWhiteSpace(visibilityScope)) tpl.VisibilityScope = visibilityScope.Trim().ToUpperInvariant();
            if (isActive.HasValue) tpl.IsActive = isActive.Value;

            await _db.SaveChangesAsync(ct);
            return tpl;
        }

        public async Task<List<WorkDomainDefinition>> GetWorkDomainsAsync(Guid tenantId, CancellationToken ct = default)
        {
            var merged = OmniWorkEngineHelper.GetBuiltInWorkDomains().ToDictionary(d => d.Code, StringComparer.OrdinalIgnoreCase);
            var customRows = await _db.TenantCoordinatePresets.AsNoTracking()
                .Where(p => p.TenantId == tenantId && p.CoordinateType == "AEGIS_OMNIWORK_DOMAIN")
                .ToListAsync(ct);

            foreach (var row in customRows)
            {
                try
                {
                    var def = JsonSerializer.Deserialize<WorkDomainDefinition>(row.SynonymsJson, JsonOpts);
                    if (def != null && !string.IsNullOrWhiteSpace(def.Code))
                    {
                        merged[def.Code] = def;
                    }
                }
                catch { /* ignore malformed custom row */ }
            }

            return merged.Values.ToList();
        }

        public async Task<WorkDomainDefinition> SaveWorkDomainAsync(Guid tenantId, WorkDomainDefinition def, CancellationToken ct = default)
        {
            var normalized = new WorkDomainDefinition(
                def.Code.Trim().ToUpperInvariant(),
                def.Name.Trim(),
                string.IsNullOrWhiteSpace(def.DefaultScope) ? "TENANT_SHARED" : def.DefaultScope.Trim().ToUpperInvariant(),
                def.Description?.Trim() ?? string.Empty);

            var existing = await _db.TenantCoordinatePresets
                .FirstOrDefaultAsync(p => p.TenantId == tenantId && p.CoordinateType == "AEGIS_OMNIWORK_DOMAIN" && p.PresetCode == normalized.Code, ct);

            var json = JsonSerializer.Serialize(normalized);
            if (existing == null)
            {
                _db.TenantCoordinatePresets.Add(new TenantCoordinatePreset
                {
                    TenantId = tenantId,
                    CoordinateType = "AEGIS_OMNIWORK_DOMAIN",
                    PresetCode = normalized.Code,
                    SynonymsJson = json
                });
            }
            else
            {
                existing.SynonymsJson = json;
            }

            await _db.SaveChangesAsync(ct);
            return normalized;
        }

        public async Task<List<ProactiveRecommendation>> GetProactiveAdvisorAsync(Guid tenantId, bool isItOrCiso, CancellationToken ct = default)
        {
            await EnsureTablesAsync(ct);
            var items = await _db.OrgWorkItems.AsNoTracking().Where(w => w.TenantId == tenantId).ToListAsync(ct);
            var visibleItems = items.Where(w => OmniWorkEngineHelper.CanCallerViewWorkItem(w, isItOrCiso)).ToList();
            var templates = await _db.WorkflowTemplates.AsNoTracking().Where(t => t.TenantId == tenantId).ToListAsync(ct);
            return OmniWorkEngineHelper.GenerateProactiveRecommendations(visibleItems, templates);
        }

        public async Task<OmniWorkSweepSummary> RunSchedulerAndSlaSweepAsync(Guid? tenantIdFilter = null, CancellationToken ct = default)
        {
            await EnsureTablesAsync(ct);
            var now = DateTimeOffset.UtcNow;
            int generated = 0, warned75 = 0, escalated100 = 0;

            var tplQuery = _db.WorkflowTemplates.Where(t => t.IsActive && t.Cadence != "AD_HOC");
            if (tenantIdFilter.HasValue) tplQuery = tplQuery.Where(t => t.TenantId == tenantIdFilter.Value);
            var dueTemplates = await tplQuery.Where(t => t.NextRunAt == null || t.NextRunAt <= now).ToListAsync(ct);

            foreach (var tpl in dueTemplates)
            {
                var dueAt = now.AddHours(Math.Max(1, tpl.DefaultSlaHours));
                var item = new OrgWorkItem
                {
                    Id = Guid.NewGuid(),
                    TenantId = tpl.TenantId,
                    ItemCode = $"OW-{now:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}",
                    Title = $"[{tpl.Cadence}] {tpl.Name}",
                    Description = $"Tự động sinh từ mẫu quy trình {tpl.TemplateCode} (Chu kỳ: {tpl.Cadence}).",
                    SourceOrigin = "SCHEDULED",
                    SourceRefId = tpl.Id.ToString(),
                    Department = tpl.Department,
                    OrgTier = tpl.OrgTier,
                    VisibilityScope = tpl.VisibilityScope,
                    Priority = tpl.DefaultPriority,
                    Status = "OPEN",
                    AssigneeName = tpl.AutoAssignRole,
                    ReporterName = "OmniWork Scheduler",
                    SlaTargetHours = Math.Max(1, tpl.DefaultSlaHours),
                    DueAt = dueAt,
                    SlaState = "ON_TRACK",
                    ChecklistStateJson = tpl.ChecklistJson,
                    MetadataJson = tpl.ChecklistJson,
                    CreatedAt = now,
                    UpdatedAt = now
                };
                _db.OrgWorkItems.Add(item);
                await AppendChainedLogAsync(
                    tpl.TenantId,
                    item.Id,
                    "OmniWork Scheduler",
                    "CREATED",
                    $"Tự động phát sinh công việc định kỳ {tpl.Cadence} từ mẫu {tpl.TemplateCode}.",
                    new { tpl.TemplateCode, tpl.Cadence },
                    now,
                    ct,
                    "GENESIS");

                tpl.LastGeneratedAt = now;
                tpl.NextRunAt = OmniWorkEngineHelper.ComputeNextRunAt(tpl.Cadence, now);
                generated++;
            }

            var openQuery = _db.OrgWorkItems.Where(w => w.Status != "RESOLVED" && w.Status != "CLOSED" && w.Status != "BLOCKED");
            if (tenantIdFilter.HasValue) openQuery = openQuery.Where(w => w.TenantId == tenantIdFilter.Value);
            var openItems = await openQuery.ToListAsync(ct);

            foreach (var item in openItems)
            {
                var eval = OmniWorkEngineHelper.EvaluateSla(item.CreatedAt, item.DueAt, item.Status, item.SlaWarned75At, item.SlaEscalated100At, now);
                if (eval.NewlyWarned75)
                {
                    item.SlaWarned75At = now;
                    item.SlaState = eval.SlaState;
                    item.UpdatedAt = now;
                    await AppendChainedLogAsync(
                        item.TenantId,
                        item.Id,
                        "SLA Clock Engine",
                        "SLA_WARNING_75",
                        $"Cảnh báo SLA đạt {eval.ElapsedPercent:F1}% (>=75%). Yêu cầu ưu tiên xử lý.",
                        new { eval.ElapsedPercent, Threshold = 75 },
                        now,
                        ct);
                    warned75++;
                }

                if (eval.NewlyEscalated100)
                {
                    item.SlaEscalated100At = now;
                    item.SlaState = "BREACHED_100";
                    if (string.IsNullOrWhiteSpace(item.EscalatedTo))
                        item.EscalatedTo = item.VisibilityScope == "IT_ISMS_ONLY" ? "CISO / Trưởng phòng IT" : "Trưởng phòng / Lãnh đạo Chi nhánh";
                    item.UpdatedAt = now;
                    await AppendChainedLogAsync(
                        item.TenantId,
                        item.Id,
                        "SLA Clock Engine",
                        "SLA_ESCALATED_100",
                        $"Quá hạn SLA 100% ({eval.ElapsedPercent:F1}%). Tự động leo thang lên: {item.EscalatedTo}.",
                        new { eval.ElapsedPercent, Threshold = 100, item.EscalatedTo },
                        now,
                        ct);
                    escalated100++;
                }
            }

            if (generated > 0 || warned75 > 0 || escalated100 > 0)
            {
                await _db.SaveChangesAsync(ct);
            }

            return new OmniWorkSweepSummary(generated, warned75, escalated100, now);
        }

        public async Task<OmniWorkKpiSummary> GetKpiDashboardAsync(Guid tenantId, bool isItOrCiso, CancellationToken ct = default)
        {
            await EnsureTablesAsync(ct);

            // SQL-level filtering & GROUP BY aggregation (scales to millions of rows with O(1) C# RAM)
            var baseQuery = _db.OrgWorkItems.AsNoTracking().Where(w => w.TenantId == tenantId);
            if (!isItOrCiso)
            {
                baseQuery = baseQuery.Where(w => w.VisibilityScope != "IT_ISMS_ONLY");
            }

            int total = await baseQuery.CountAsync(ct);
            int resolved = await baseQuery.CountAsync(w => w.Status == "RESOLVED" || w.Status == "CLOSED", ct);
            int open = total - resolved;
            int onTrack = await baseQuery.CountAsync(w => w.SlaState == "ON_TRACK", ct);
            int warn75 = await baseQuery.CountAsync(w => w.SlaState == "WARNING_75", ct);
            int breached = await baseQuery.CountAsync(w => w.SlaState == "BREACHED_100", ct);
            double compliance = total == 0 ? 100.0 : Math.Round(((total - breached) / (double)total) * 100.0, 1);

            var completedDurations = await baseQuery
                .Where(w => w.Status == "RESOLVED" || w.Status == "CLOSED")
                .Select(w => new { w.CreatedAt, EndAt = w.CompletedAt ?? w.UpdatedAt })
                .Take(5000)
                .ToListAsync(ct);
            double avgMttr = completedDurations.Count == 0
                ? 0.0
                : Math.Round(completedDurations.Average(x => Math.Max(0.1, (x.EndAt - x.CreatedAt).TotalHours)), 1);

            int csatCount = await baseQuery.CountAsync(w => w.CsatScore != null, ct);
            double avgCsat = csatCount == 0
                ? 0.0
                : Math.Round(await baseQuery.Where(w => w.CsatScore != null).AverageAsync(w => (double)w.CsatScore!, ct), 2);

            var byOrigin = await baseQuery.GroupBy(w => w.SourceOrigin).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count, ct);
            var byDept = await baseQuery.GroupBy(w => w.Department).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count, ct);
            var byTier = await baseQuery.GroupBy(w => w.OrgTier).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count, ct);

            var bottleneckRow = await baseQuery
                .Where(w => w.SlaState == "BREACHED_100" || w.SlaState == "WARNING_75")
                .GroupBy(w => w.Department)
                .Select(g => new { Dept = g.Key, Count = g.Count() })
                .OrderByDescending(x => x.Count)
                .FirstOrDefaultAsync(ct);
            string bottleneck = bottleneckRow != null ? $"{bottleneckRow.Dept} ({bottleneckRow.Count})" : "Không có điểm nghẽn";

            int internalAdvocacy = await baseQuery.CountAsync(w => w.RequesterActorType == "INTERNAL_CUSTOMER" || w.ReferralCode != "", ct);
            int partnerCoDelivery = await baseQuery.CountAsync(w => w.ExecutorActorType == "PARTNER_ORG" || w.PartnerTenantCode != "", ct);
            int aiRobotExecuted = await baseQuery.CountAsync(w => w.ExecutorActorType == "AI_AGENT" || w.ExecutorActorType == "ROBOT_EMBODIED", ct);
            int machineCustomers = await baseQuery.CountAsync(w => w.RequesterActorType == "MACHINE_CUSTOMER", ct);
            int hitlPending = await baseQuery.CountAsync(w => w.HitlRequired && w.HitlApprovedBy == "", ct);

            double hoursSaved = await _db.CausalWorkFlows.AsNoTracking()
                .Where(f => f.TenantId == tenantId && f.SequentialSumHours > f.CriticalPathHours)
                .SumAsync(f => (double?)(f.SequentialSumHours - f.CriticalPathHours), ct) ?? 0.0;
            int automatedItems = await baseQuery.CountAsync(w =>
                w.SourceOrigin == "SCHEDULED" || w.SourceOrigin == "IOT_SENSOR" || w.SourceOrigin == "M2M_MACHINE" ||
                w.ExecutorActorType == "AI_AGENT" || w.ExecutorActorType == "ROBOT_EMBODIED", ct);
            double autoRatio = total == 0 ? 0.0 : Math.Round((automatedItems / (double)total) * 100.0, 1);

            return new OmniWorkKpiSummary(
                total, open, resolved, onTrack, warn75, breached, compliance,
                avgMttr, avgCsat, csatCount, bottleneck,
                internalAdvocacy, partnerCoDelivery, aiRobotExecuted, machineCustomers, hitlPending,
                Math.Round(hoursSaved, 1), autoRatio,
                byOrigin, byDept, byTier);
        }

        public async Task<OrgWorkItem?> ApproveHitlAsync(Guid tenantId, Guid workItemId, string approverName, string note, CancellationToken ct = default)
        {
            await EnsureTablesAsync(ct);
            var item = await _db.OrgWorkItems.FirstOrDefaultAsync(w => w.Id == workItemId && w.TenantId == tenantId, ct);
            if (item == null) return null;

            var now = DateTimeOffset.UtcNow;
            item.HitlApprovedBy = approverName;
            item.HitlApprovedAt = now;
            item.UpdatedAt = now;

            await AppendChainedLogAsync(
                tenantId,
                item.Id,
                approverName,
                "HITL_APPROVED",
                string.IsNullOrWhiteSpace(note) ? $"Phê duyệt kiểm soát con người (HITL) cho tác tử {item.ExecutorActorType}." : note.Trim(),
                new { item.ExecutorActorType, item.ExecutorActorId, approverName },
                now,
                ct);

            await _db.SaveChangesAsync(ct);
            return item;
        }

        public async Task<List<WorkforceActor>> GetActorsAsync(Guid tenantId, CancellationToken ct = default)
        {
            await EnsureTablesAsync(ct);
            return await _db.WorkforceActors.AsNoTracking().Where(a => a.TenantId == tenantId).OrderBy(a => a.ActorType).ThenBy(a => a.DisplayName).ToListAsync(ct);
        }

        public async Task<(WorkforceActor? Actor, string Error)> SaveActorAsync(Guid tenantId, WorkforceActor actor, CancellationToken ct = default)
        {
            await EnsureTablesAsync(ct);
            actor.TenantId = tenantId;
            actor.ActorType = string.IsNullOrWhiteSpace(actor.ActorType) ? "HUMAN_STAFF" : actor.ActorType.Trim().ToUpperInvariant();
            actor.Department = string.IsNullOrWhiteSpace(actor.Department) ? "GENERAL" : actor.Department.Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(actor.ActorCode)) actor.ActorCode = $"ACT-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";

            var (isValid, err) = OmniWorkEngineHelper.ValidateActorRegistration(actor);
            if (!isValid) return (null, err);

            _db.WorkforceActors.Add(actor);
            await _db.SaveChangesAsync(ct);
            return (actor, string.Empty);
        }

        public async Task<List<PartnerAgreement>> GetPartnerAgreementsAsync(Guid tenantId, CancellationToken ct = default)
        {
            await EnsureTablesAsync(ct);
            return await _db.PartnerAgreements.AsNoTracking().Where(p => p.TenantId == tenantId).OrderBy(p => p.PartnerName).ToListAsync(ct);
        }

        public async Task<PartnerAgreement> SavePartnerAgreementAsync(Guid tenantId, PartnerAgreement agreement, CancellationToken ct = default)
        {
            await EnsureTablesAsync(ct);
            agreement.TenantId = tenantId;
            if (string.IsNullOrWhiteSpace(agreement.AgreementCode)) agreement.AgreementCode = $"PRT-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
            agreement.CrossOrgSlaHours = Math.Clamp(agreement.CrossOrgSlaHours <= 0 ? 24 : agreement.CrossOrgSlaHours, 1, 8760);
            _db.PartnerAgreements.Add(agreement);
            await _db.SaveChangesAsync(ct);
            return agreement;
        }

        public async Task<List<CausalWorkFlow>> ListCausalWorkFlowsAsync(Guid tenantId, CancellationToken ct = default)
        {
            await EnsureTablesAsync(ct);
            return await _db.CausalWorkFlows.AsNoTracking()
                .Where(f => f.TenantId == tenantId)
                .OrderByDescending(f => f.CreatedAt)
                .ToListAsync(ct);
        }

        public async Task<(CausalWorkFlow? Flow, string Error)> CreateCausalWorkFlowAsync(
            Guid tenantId,
            string title,
            string workDomain,
            TargetOutcomeSpec target,
            List<CausalDagNode>? customNodes,
            CancellationToken ct = default)
        {
            await EnsureTablesAsync(ct);
            var nodes = (customNodes != null && customNodes.Count > 0)
                ? customNodes
                : new List<CausalDagNode>
                {
                    new("N1_BEGIN", "Khởi tạo & Xác nhận Bối cảnh Yêu cầu", "HUMAN", new(), 0.5, 50, "READY"),
                    new("N2A_AI", "Đối chiếu 100% Quy định & Tổng hợp Hồ sơ", "AI_AGENT", new() { "N1_BEGIN" }, 1.0, 10, "PENDING"),
                    new("N2B_ROBOT", "Thu thập Dữ liệu Hiện trường / Thiết bị", "ROBOT_EMBODIED", new() { "N1_BEGIN" }, 1.5, 15, "PENDING"),
                    new("N2C_HUMAN", "Xử lý Ngoại lệ & Giao tiếp Đối tác/Khách hàng", "HUMAN", new() { "N1_BEGIN" }, 2.0, 80, "PENDING"),
                    new("N3_AI_QA", "AI Kiểm soát Chất lượng 100% Chứng cứ (Zero-Fatigue)", "AI_QA_AUDITOR", new() { "N2A_AI", "N2B_ROBOT", "N2C_HUMAN" }, 0.5, 5, "PENDING"),
                    new("N4_FINISH", "Phê duyệt HITL & Đối soát TargetOutcomeSpec", "HUMAN", new() { "N3_AI_QA" }, 0.5, 30, "PENDING")
                };

            var schedule = OmniWorkEngineHelper.EvaluateCausalDag(nodes);
            if (schedule.HasCycle)
            {
                return (null, "Đồ thị công việc chứa vòng lặp phụ thuộc (Cycle) — không thể thực thi.");
            }

            // Mark initial root nodes as READY
            var syncedNodes = nodes.Select(n =>
                schedule.ReadyNodeIds.Contains(n.NodeId, StringComparer.OrdinalIgnoreCase) && n.Status == "PENDING"
                    ? n with { Status = "READY" }
                    : n).ToList();

            var now = DateTimeOffset.UtcNow;
            var flow = new CausalWorkFlow
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                FlowCode = $"DAG-{now:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}",
                Title = title.Trim(),
                WorkDomain = string.IsNullOrWhiteSpace(workDomain) ? "SERVICE_OPS" : workDomain.Trim().ToUpperInvariant(),
                Status = "RUNNING",
                TargetOutcomeJson = JsonSerializer.Serialize(target),
                NodesJson = JsonSerializer.Serialize(syncedNodes),
                CriticalPathHours = schedule.CriticalPathHours,
                SequentialSumHours = schedule.SequentialSumHours,
                AuditSeal = OmniWorkEngineHelper.ComputeAuditSeal(tenantId, Guid.NewGuid(), "DAG_CREATED", "System", now),
                CreatedAt = now
            };

            _db.CausalWorkFlows.Add(flow);
            await _db.SaveChangesAsync(ct);
            return (flow, string.Empty);
        }

        public async Task<CausalWorkFlow?> AdvanceDagNodeAsync(
            Guid tenantId,
            Guid flowId,
            string nodeId,
            double qaScore,
            string evidenceNote,
            CancellationToken ct = default)
        {
            await EnsureTablesAsync(ct);
            var flow = await _db.CausalWorkFlows.FirstOrDefaultAsync(f => f.Id == flowId && f.TenantId == tenantId, ct);
            if (flow == null) return null;

            var nodes = JsonSerializer.Deserialize<List<CausalDagNode>>(flow.NodesJson, JsonOpts) ?? new();
            var targetSpec = JsonSerializer.Deserialize<TargetOutcomeSpec>(flow.TargetOutcomeJson, JsonOpts)
                             ?? new TargetOutcomeSpec(95.0, flow.CriticalPathHours + 1, 500, 4.0);

            int idx = nodes.FindIndex(n => string.Equals(n.NodeId, nodeId, StringComparison.OrdinalIgnoreCase));
            if (idx < 0) return null;

            var current = nodes[idx];
            if (string.Equals(current.ExecutorType, "AI_QA_AUDITOR", StringComparison.OrdinalIgnoreCase))
            {
                var (avgQa, qaPassed) = OmniWorkEngineHelper.RunAiQaAuditNode(nodes, targetSpec.MinQualityScore);
                nodes[idx] = current with
                {
                    Status = qaPassed ? "COMPLETED" : "FAILED",
                    QaScore = avgQa,
                    EvidenceNote = $"AI_QA_AUDITOR kiểm tra 100% nhánh: Điểm TB = {avgQa}% ({(qaPassed ? "ĐẠT" : "CHƯA ĐẠT")})"
                };
            }
            else
            {
                nodes[idx] = current with
                {
                    Status = "COMPLETED",
                    QaScore = Math.Clamp(qaScore <= 0 ? 100.0 : qaScore, 0, 100),
                    EvidenceNote = string.IsNullOrWhiteSpace(evidenceNote) ? "Hoàn tất đạt chuẩn" : evidenceNote.Trim()
                };
            }

            var schedule = OmniWorkEngineHelper.EvaluateCausalDag(nodes);
            for (int i = 0; i < nodes.Count; i++)
            {
                if (nodes[i].Status == "PENDING" && schedule.ReadyNodeIds.Contains(nodes[i].NodeId, StringComparer.OrdinalIgnoreCase))
                {
                    nodes[i] = nodes[i] with { Status = "READY" };
                }
            }

            if (nodes.All(n => n.Status == "COMPLETED"))
            {
                var (avgQa, _) = OmniWorkEngineHelper.RunAiQaAuditNode(nodes, targetSpec.MinQualityScore);
                double totalCost = nodes.Sum(n => n.EstimatedCost);
                var eval = OmniWorkEngineHelper.EvaluateFinalOutcome(targetSpec, flow.CriticalPathHours, avgQa, totalCost);
                flow.OutcomeScore = eval.OutcomeScore;
                flow.OutcomePassed = eval.Passed;
                flow.Status = eval.Passed ? "COMPLETED" : "FAILED_OUTCOME";
                flow.CompletedAt = DateTimeOffset.UtcNow;
                flow.AuditSeal = OmniWorkEngineHelper.ComputeAuditSeal(tenantId, flow.Id, "DAG_FINISHED", "HITL+AI_QA", DateTimeOffset.UtcNow, flow.AuditSeal);
            }
            else if (nodes.Any(n => n.Status == "FAILED"))
            {
                flow.Status = "FAILED_OUTCOME";
            }

            flow.NodesJson = JsonSerializer.Serialize(nodes);
            await _db.SaveChangesAsync(ct);
            return flow;
        }

        public record LegacyRecordInput(string ExternalId, string Title, string? Description, string? AssigneeName, string? OrgTier, int? SlaHours);
        public record LegacyIngestResult(string ConnectorCode, int CreatedCount, int SkippedDuplicates, List<string> CreatedItemCodes);

        public async Task<LegacyIngestResult> IngestLegacyRecordsAsync(
            Guid tenantId,
            string connectorCode,
            List<LegacyRecordInput> records,
            string actorName,
            CancellationToken ct = default)
        {
            await EnsureTablesAsync(ct);
            var connector = OmniWorkEngineHelper.GetBuiltInLegacyConnectors()
                .FirstOrDefault(c => string.Equals(c.ConnectorCode, connectorCode, StringComparison.OrdinalIgnoreCase))
                ?? new LegacyConnectorDefinition(connectorCode.Trim().ToUpperInvariant(), "Hệ thống Cũ Tùy biến", "LEGACY_CUSTOM", "GENERAL", 24, "MEDIUM");

            var incomingKeys = records
                .Where(r => !string.IsNullOrWhiteSpace(r.Title) && !string.IsNullOrWhiteSpace(r.ExternalId))
                .Select(r => OmniWorkEngineHelper.BuildLegacyIdempotencyKey(connector.ConnectorCode, r.ExternalId))
                .Distinct()
                .ToList();

            var existingRefs = incomingKeys.Count == 0
                ? new List<string>()
                : await _db.OrgWorkItems.AsNoTracking()
                    .Where(w => w.TenantId == tenantId && w.SourceOrigin == "LEGACY_BRIDGE" && incomingKeys.Contains(w.SourceRefId))
                    .Select(w => w.SourceRefId)
                    .ToListAsync(ct);
            var existingSet = new HashSet<string>(existingRefs, StringComparer.OrdinalIgnoreCase);

            int created = 0, skipped = 0;
            var codes = new List<string>();

            foreach (var rec in records.Where(r => !string.IsNullOrWhiteSpace(r.Title)))
            {
                var extId = string.IsNullOrWhiteSpace(rec.ExternalId) ? Guid.NewGuid().ToString("N")[..8] : rec.ExternalId.Trim();
                var idemKey = OmniWorkEngineHelper.BuildLegacyIdempotencyKey(connector.ConnectorCode, extId);
                if (existingSet.Contains(idemKey))
                {
                    skipped++;
                    continue;
                }

                var item = await CreateWorkItemAsync(
                    tenantId,
                    new CreateWorkItemInput(
                        $"[{connector.ConnectorCode}] {rec.Title.Trim()}",
                        rec.Description ?? $"Đồng bộ từ {connector.Name} (Mã gốc: {extId})",
                        "LEGACY_BRIDGE",
                        idemKey,
                        connector.TargetWorkDomain,
                        string.IsNullOrWhiteSpace(rec.OrgTier) ? "ORG" : rec.OrgTier,
                        "TENANT_SHARED",
                        connector.DefaultPriority,
                        rec.AssigneeName ?? string.Empty,
                        string.Empty,
                        actorName,
                        rec.SlaHours ?? connector.DefaultSlaHours,
                        JsonSerializer.Serialize(new { connector.ConnectorCode, connector.SourceSystemType, externalId = extId })),
                    actorName,
                    ct);

                existingSet.Add(idemKey);
                codes.Add(item.ItemCode);
                created++;
            }

            return new LegacyIngestResult(connector.ConnectorCode, created, skipped, codes);
        }

        public async Task<List<IoTSensorEndpoint>> ListIoTSensorsAsync(Guid tenantId, CancellationToken ct = default)
        {
            await EnsureTablesAsync(ct);
            return await _db.IoTSensorEndpoints.AsNoTracking()
                .Where(s => s.TenantId == tenantId)
                .OrderBy(s => s.SensorCategory)
                .ThenBy(s => s.SensorCode)
                .ToListAsync(ct);
        }

        public async Task<IoTSensorEndpoint> SaveIoTSensorAsync(Guid tenantId, IoTSensorEndpoint sensor, CancellationToken ct = default)
        {
            await EnsureTablesAsync(ct);
            sensor.TenantId = tenantId;
            if (string.IsNullOrWhiteSpace(sensor.SensorCode)) sensor.SensorCode = $"IOT-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
            sensor.SensorCategory = string.IsNullOrWhiteSpace(sensor.SensorCategory) ? "TEMPERATURE_HUMIDITY" : sensor.SensorCategory.Trim().ToUpperInvariant();
            sensor.VisibilityScope = sensor.SensorCategory is "CAMERA_ACCESS" or "DOOR_CONTACT" or "TEMPERATURE_HUMIDITY" or "POWER_UPS"
                ? (string.IsNullOrWhiteSpace(sensor.VisibilityScope) ? "IT_ISMS_ONLY" : sensor.VisibilityScope.Trim().ToUpperInvariant())
                : "TENANT_SHARED";
            _db.IoTSensorEndpoints.Add(sensor);
            await _db.SaveChangesAsync(ct);
            return sensor;
        }

        public async Task<(SensorTelemetryEvaluation Evaluation, OrgWorkItem? TriggeredItem)> IngestIoTTelemetryAsync(
            Guid tenantId,
            string sensorCode,
            Dictionary<string, double> metrics,
            bool binaryAlertFlag,
            string? snapshotUrl,
            CancellationToken ct = default)
        {
            await EnsureTablesAsync(ct);
            var sensor = await _db.IoTSensorEndpoints
                .FirstOrDefaultAsync(s => s.TenantId == tenantId && s.SensorCode == sensorCode.Trim(), ct);

            var category = sensor?.SensorCategory ?? "CUSTOM_IOT";
            var thresholds = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase)
            {
                ["maxTemp"] = 27.0,
                ["maxHumidity"] = 70.0,
                ["maxDoorOpenMinutes"] = 5.0,
                ["maxPeople"] = 30.0
            };

            if (sensor != null && !string.IsNullOrWhiteSpace(sensor.ThresholdRulesJson))
            {
                try
                {
                    var custom = JsonSerializer.Deserialize<Dictionary<string, double>>(sensor.ThresholdRulesJson, JsonOpts);
                    if (custom != null) foreach (var kv in custom) thresholds[kv.Key] = kv.Value;
                }
                catch { /* fallback to defaults */ }
            }

            var eval = OmniWorkEngineHelper.EvaluateSensorTelemetry(category, metrics, thresholds, binaryAlertFlag);
            if (sensor != null)
            {
                sensor.LastReadingJson = JsonSerializer.Serialize(new { metrics, binaryAlertFlag, eval.IsAnomaly, snapshotUrl });
                sensor.LastSeenAt = DateTimeOffset.UtcNow;
                await _db.SaveChangesAsync(ct);
            }

            OrgWorkItem? created = null;
            if (eval.IsAnomaly)
            {
                var scope = sensor?.VisibilityScope ?? "IT_ISMS_ONLY";
                created = await CreateWorkItemAsync(
                    tenantId,
                    new CreateWorkItemInput(
                        $"[{sensorCode}] {eval.AlertTitle}",
                        eval.AlertDetail + (string.IsNullOrWhiteSpace(snapshotUrl) ? string.Empty : $" | Snapshot: {snapshotUrl}"),
                        "IOT_SENSOR",
                        sensorCode,
                        sensor?.TargetWorkDomain ?? "IT_ISMS",
                        sensor?.OrgTier ?? "ORG",
                        scope,
                        eval.Severity,
                        string.Empty,
                        string.Empty,
                        $"IoT-{sensorCode}",
                        eval.Severity == "CRITICAL" ? 2 : 4,
                        JsonSerializer.Serialize(new { sensorCode, category, metrics, snapshotUrl }),
                        null,
                        "MACHINE_CUSTOMER",
                        sensorCode,
                        "HUMAN_STAFF",
                        string.Empty,
                        string.Empty,
                        string.Empty,
                        string.Empty,
                        eval.Severity == "CRITICAL"),
                    $"IoT-{sensorCode}",
                    ct);
            }

            return (eval, created);
        }

        public async Task<(int DomainsAdded, int TemplatesAdded)> InstallIndustryPackAsync(Guid tenantId, string packCode, CancellationToken ct = default)
        {
            await EnsureTablesAsync(ct);
            var pack = OmniWorkEngineHelper.GetBuiltInIndustryDomainPacks()
                .FirstOrDefault(p => string.Equals(p.PackCode, packCode, StringComparison.OrdinalIgnoreCase));
            if (pack == null) return (0, 0);

            int domAdded = 0;
            foreach (var d in pack.Domains)
            {
                await SaveWorkDomainAsync(tenantId, d, ct);
                domAdded++;
            }

            var existingCodes = await _db.WorkflowTemplates.AsNoTracking()
                .Where(t => t.TenantId == tenantId)
                .Select(t => t.TemplateCode)
                .ToListAsync(ct);
            var existingSet = new HashSet<string>(existingCodes, StringComparer.OrdinalIgnoreCase);

            int tplAdded = 0;
            var now = DateTimeOffset.UtcNow;
            foreach (var t in pack.Templates)
            {
                if (!existingSet.Contains(t.TemplateCode))
                {
                    _db.WorkflowTemplates.Add(new WorkflowTemplate
                    {
                        TenantId = tenantId,
                        TemplateCode = t.TemplateCode,
                        Name = t.Name,
                        Department = t.DomainCode,
                        Cadence = t.Cadence,
                        DefaultSlaHours = t.SlaHours,
                        DefaultPriority = t.Priority,
                        VisibilityScope = "TENANT_SHARED",
                        IsActive = true,
                        NextRunAt = now
                    });
                    tplAdded++;
                }
            }

            if (tplAdded > 0) await _db.SaveChangesAsync(ct);
            return (domAdded, tplAdded);
        }

        public async Task<List<OmniResourceItem>> ListResourcesAsync(Guid tenantId, string? resourceType = null, CancellationToken ct = default)
        {
            await EnsureTablesAsync(ct);
            var q = _db.OmniResources.AsNoTracking().Where(r => r.TenantId == tenantId);
            if (!string.IsNullOrWhiteSpace(resourceType)) q = q.Where(r => r.ResourceType == resourceType.Trim().ToUpperInvariant());
            return await q.OrderBy(r => r.ResourceType).ThenBy(r => r.Name).ToListAsync(ct);
        }

        public async Task<OmniResourceItem> SaveResourceAsync(Guid tenantId, OmniResourceItem item, CancellationToken ct = default)
        {
            await EnsureTablesAsync(ct);
            item.TenantId = tenantId;
            if (string.IsNullOrWhiteSpace(item.ResourceCode)) item.ResourceCode = $"RES-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
            item.ResourceType = string.IsNullOrWhiteSpace(item.ResourceType) ? "SKU_STOCK" : item.ResourceType.Trim().ToUpperInvariant();
            if (item.ResourceType != "TABLE_ROOM")
            {
                item.Status = item.QuantityOnHand <= item.MinSafetyStock ? "LOW_STOCK" : "AVAILABLE";
            }
            item.UpdatedAt = DateTimeOffset.UtcNow;
            _db.OmniResources.Add(item);
            await _db.SaveChangesAsync(ct);
            return item;
        }

        public async Task<(OmniResourceItem? Item, string Error, OrgWorkItem? RestockWorkItem)> AdjustResourceAsync(
            Guid tenantId,
            Guid resourceId,
            double deltaQty,
            string? newStatus,
            CancellationToken ct = default)
        {
            await EnsureTablesAsync(ct);
            var item = await _db.OmniResources.FirstOrDefaultAsync(r => r.Id == resourceId && r.TenantId == tenantId, ct);
            if (item == null) return (null, "Không tìm thấy tài nguyên/SKU.", null);

            OrgWorkItem? restockItem = null;
            if (!string.IsNullOrWhiteSpace(newStatus))
            {
                item.Status = newStatus.Trim().ToUpperInvariant();
            }
            else
            {
                var eval = OmniWorkEngineHelper.EvaluateInventoryMovement(item.QuantityOnHand, deltaQty, item.MinSafetyStock);
                if (!eval.Allowed) return (null, "Số lượng tồn kho không thể âm.", null);
                item.QuantityOnHand = eval.NewQuantity;
                item.Status = eval.Status;
                if (eval.LowStockAlert)
                {
                    restockItem = await CreateWorkItemAsync(
                        tenantId,
                        new CreateWorkItemInput(
                            $"[Tồn kho thấp] Nhập bổ sung {item.Name} ({item.ResourceCode})",
                            $"Số lượng hiện tại: {item.QuantityOnHand} {item.Unit} <= Ngưỡng an toàn {item.MinSafetyStock} {item.Unit}.",
                            "INVENTORY_ALERT",
                            item.ResourceCode,
                            "WAREHOUSE_INBOUND",
                            "ORG",
                            "TENANT_SHARED",
                            "HIGH",
                            string.Empty,
                            string.Empty,
                            "Inventory Guard",
                            12),
                        "Inventory Guard",
                        ct);
                }
            }

            item.UpdatedAt = DateTimeOffset.UtcNow;
            await _db.SaveChangesAsync(ct);
            return (item, string.Empty, restockItem);
        }

        public async Task<List<GovernanceApprovalCase>> ListGovernanceCasesAsync(Guid tenantId, CancellationToken ct = default)
        {
            await EnsureTablesAsync(ct);
            return await _db.GovernanceApprovals.AsNoTracking()
                .Where(g => g.TenantId == tenantId)
                .OrderByDescending(g => g.CreatedAt)
                .ToListAsync(ct);
        }

        public async Task<GovernanceApprovalCase> CreateGovernanceCaseAsync(
            Guid tenantId,
            string title,
            string approvalMode,
            string makerUserId,
            double totalEligibleWeight,
            double thresholdPercent,
            bool strictGreaterThan,
            CancellationToken ct = default)
        {
            await EnsureTablesAsync(ct);
            var mode = string.IsNullOrWhiteSpace(approvalMode) ? "MAKER_CHECKER_PUBLISHER" : approvalMode.Trim().ToUpperInvariant();
            var stage = mode is "COUNCIL_UNANIMOUS" or "WEIGHTED_QUORUM" ? "VOTING_OPEN" : "MAKER_DRAFT";
            var now = DateTimeOffset.UtcNow;
            var c = new GovernanceApprovalCase
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                CaseCode = $"GOV-{now:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}",
                Title = title.Trim(),
                ApprovalMode = mode,
                CurrentStage = stage,
                MakerUserId = makerUserId.Trim(),
                TotalEligibleWeight = Math.Max(1, totalEligibleWeight),
                ThresholdPercent = Math.Clamp(thresholdPercent, 1, 100),
                RequireStrictGreaterThan = strictGreaterThan,
                AuditSeal = OmniWorkEngineHelper.ComputeAuditSeal(tenantId, Guid.NewGuid(), "GOV_CREATED", makerUserId, now),
                CreatedAt = now,
                UpdatedAt = now
            };
            _db.GovernanceApprovals.Add(c);
            await _db.SaveChangesAsync(ct);
            return c;
        }

        public async Task<(GovernanceApprovalCase? Case, string Error)> TransitionGovernanceStageAsync(
            Guid tenantId,
            Guid caseId,
            string actorId,
            string action,
            CancellationToken ct = default)
        {
            await EnsureTablesAsync(ct);
            var c = await _db.GovernanceApprovals.FirstOrDefaultAsync(g => g.Id == caseId && g.TenantId == tenantId, ct);
            if (c == null) return (null, "Không tìm thấy hồ sơ phê duyệt.");

            var res = OmniWorkEngineHelper.EvaluateGovernanceStageAction(c, actorId, action);
            if (!res.Allowed) return (null, res.Error);

            c.CurrentStage = res.NextStage;
            if (action.Equals("CHECKER_APPROVE", StringComparison.OrdinalIgnoreCase)) c.CheckerUserId = actorId.Trim();
            if (action.Equals("CHECKER_REJECT", StringComparison.OrdinalIgnoreCase)) c.CheckerUserId = string.Empty;
            if (action.Equals("LEADER_PUBLISH", StringComparison.OrdinalIgnoreCase)) c.PublisherUserId = actorId.Trim();
            if (action.Equals("LEADER_REJECT", StringComparison.OrdinalIgnoreCase)) c.PublisherUserId = string.Empty;
            c.UpdatedAt = DateTimeOffset.UtcNow;
            c.AuditSeal = OmniWorkEngineHelper.ComputeAuditSeal(tenantId, c.Id, action.ToUpperInvariant(), actorId, c.UpdatedAt, c.AuditSeal);
            await _db.SaveChangesAsync(ct);
            return (c, string.Empty);
        }

        public async Task<(GovernanceApprovalCase? Case, QuorumVoteSummary? Summary, string Error)> CastGovernanceVoteAsync(
            Guid tenantId,
            Guid caseId,
            GovernanceVoteRecord vote,
            CancellationToken ct = default)
        {
            await EnsureTablesAsync(ct);
            var c = await _db.GovernanceApprovals.FirstOrDefaultAsync(g => g.Id == caseId && g.TenantId == tenantId, ct);
            if (c == null) return (null, null, "Không tìm thấy hồ sơ biểu quyết.");
            if (c.CurrentStage == "EXECUTED_LOCKED") return (null, null, "Hồ sơ đã khóa sau khi thông qua.");

            var votes = JsonSerializer.Deserialize<List<GovernanceVoteRecord>>(c.VotesJson, JsonOpts) ?? new();
            votes.Add(vote with { Decision = vote.Decision.Trim().ToUpperInvariant(), VotedAt = DateTimeOffset.UtcNow });
            c.VotesJson = JsonSerializer.Serialize(votes);

            var summary = OmniWorkEngineHelper.EvaluateWeightedVoting(votes, c.TotalEligibleWeight, c.ThresholdPercent, c.RequireStrictGreaterThan);
            if (summary.Passed)
            {
                c.CurrentStage = "EXECUTED_LOCKED";
            }
            c.UpdatedAt = DateTimeOffset.UtcNow;
            c.AuditSeal = OmniWorkEngineHelper.ComputeAuditSeal(tenantId, c.Id, $"VOTE_{vote.Decision}", vote.VoterId, c.UpdatedAt, c.AuditSeal);
            await _db.SaveChangesAsync(ct);
            return (c, summary, string.Empty);
        }

        public async Task<List<HierarchicalPermissionPolicy>> ListPermissionPoliciesAsync(Guid tenantId, CancellationToken ct = default)
        {
            await EnsureTablesAsync(ct);
            return await _db.HierarchicalPermissions.AsNoTracking()
                .Where(p => p.TenantId == tenantId)
                .OrderBy(p => p.TargetScope)
                .ThenBy(p => p.PolicyCode)
                .ToListAsync(ct);
        }

        public async Task<HierarchicalPermissionPolicy> SavePermissionPolicyAsync(Guid tenantId, HierarchicalPermissionPolicy policy, CancellationToken ct = default)
        {
            await EnsureTablesAsync(ct);
            var code = string.IsNullOrWhiteSpace(policy.PolicyCode) ? policy.TargetCode.Trim().ToUpperInvariant() : policy.PolicyCode.Trim().ToUpperInvariant();
            var existing = await _db.HierarchicalPermissions.FirstOrDefaultAsync(p => p.TenantId == tenantId && p.PolicyCode == code, ct);
            if (existing == null)
            {
                policy.TenantId = tenantId;
                policy.PolicyCode = code;
                policy.TargetCode = string.IsNullOrWhiteSpace(policy.TargetCode) ? code : policy.TargetCode.Trim().ToUpperInvariant();
                policy.UpdatedAt = DateTimeOffset.UtcNow;
                _db.HierarchicalPermissions.Add(policy);
                await _db.SaveChangesAsync(ct);
                return policy;
            }

            existing.DisplayName = policy.DisplayName;
            existing.TargetScope = policy.TargetScope;
            existing.TargetCode = string.IsNullOrWhiteSpace(policy.TargetCode) ? code : policy.TargetCode.Trim().ToUpperInvariant();
            existing.ParentPolicyCode = policy.ParentPolicyCode;
            existing.OrgTierScope = policy.OrgTierScope;
            existing.RoleCrudapieMapJson = policy.RoleCrudapieMapJson;
            existing.InheritFromParent = policy.InheritFromParent;
            existing.IsApprovedLocked = policy.IsApprovedLocked;
            existing.IsActive = policy.IsActive;
            existing.UpdatedAt = DateTimeOffset.UtcNow;
            await _db.SaveChangesAsync(ct);
            return existing;
        }

        public async Task<int> SeedDefaultPermissionPoliciesAsync(Guid tenantId, CancellationToken ct = default)
        {
            await EnsureTablesAsync(ct);
            var defaults = new[]
            {
                new HierarchicalPermissionPolicy
                {
                    PolicyCode = "TENANT_ROOT",
                    DisplayName = "Gốc Phân Quyền Toàn Tổ Chức",
                    TargetScope = "TENANT_ROOT",
                    TargetCode = "TENANT_ROOT",
                    ParentPolicyCode = "",
                    OrgTierScope = "ALL",
                    RoleCrudapieMapJson = JsonSerializer.Serialize(new Dictionary<string, string> { ["role:LEADER"] = "RAP", ["role:ADMIN"] = "CRUDAPIE" }),
                    InheritFromParent = false
                },
                new HierarchicalPermissionPolicy
                {
                    PolicyCode = "IT_ISMS",
                    DisplayName = "Mảng CNTT & An toàn Thông tin",
                    TargetScope = "DOMAIN",
                    TargetCode = "IT_ISMS",
                    ParentPolicyCode = "TENANT_ROOT",
                    OrgTierScope = "ALL",
                    RoleCrudapieMapJson = JsonSerializer.Serialize(new Dictionary<string, string> { ["role:IT"] = "CRUIE", ["role:CISO"] = "CRUDAPIE" })
                },
                new HierarchicalPermissionPolicy
                {
                    PolicyCode = "AD-06",
                    DisplayName = "Sổ Kiểm Tra Máy Chủ Chuyên Sâu AD-06",
                    TargetScope = "LEDGER_KIND",
                    TargetCode = "AD-06",
                    ParentPolicyCode = "IT_ISMS",
                    OrgTierScope = "ORG",
                    RoleCrudapieMapJson = JsonSerializer.Serialize(new Dictionary<string, string> { ["role:IT"] = "CRUE" })
                },
                new HierarchicalPermissionPolicy
                {
                    PolicyCode = "FINANCE_ACCOUNTING",
                    DisplayName = "Mảng Tài Chính & Kế Toán",
                    TargetScope = "DOMAIN",
                    TargetCode = "FINANCE_ACCOUNTING",
                    ParentPolicyCode = "TENANT_ROOT",
                    OrgTierScope = "ALL",
                    RoleCrudapieMapJson = JsonSerializer.Serialize(new Dictionary<string, string> { ["role:GDV"] = "CRU", ["role:KSV"] = "RAE" })
                }
            };

            int added = 0;
            foreach (var d in defaults)
            {
                bool exists = await _db.HierarchicalPermissions.AnyAsync(p => p.TenantId == tenantId && p.PolicyCode == d.PolicyCode, ct);
                if (!exists)
                {
                    await SavePermissionPolicyAsync(tenantId, d, ct);
                    added++;
                }
            }
            return added;
        }
    }
}
