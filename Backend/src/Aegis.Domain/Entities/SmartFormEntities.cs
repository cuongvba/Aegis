using System;

namespace Aegis.Domain.Entities;

/// <summary>
/// Dynamic SmartForm Template supporting DOCX, XLSX, and HTML with multi-entity bindings
/// ({{Customer.*}}, {{Org.*}}, {{Partner.*}}, {{Asset.*}}) and {{#table:ListName}} dynamic lists.
/// </summary>
public class SmartFormTemplate
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }
    public string TemplateCode { get; set; } = string.Empty;
    public string DocSubType { get; set; } = "CONTRACT";
    public string Name { get; set; } = string.Empty;
    public string OutputFormat { get; set; } = "HTML"; // HTML | DOCX | XLSX
    public string BodyTemplate { get; set; } = string.Empty;
    public string BindingSchemaJson { get; set; } = "{}";
    public string DynamicTablesJson { get; set; } = "[]";
    public string DefaultApprovalMode { get; set; } = "MAKER_CHECKER_PUBLISHER";
    public string DefaultPolicyCode { get; set; } = "CONTRACT";
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}

/// <summary>
/// Flexible N-tier Document Taxonomy Rule (not hardcoded to fixed depth):
/// e.g. DOMAIN -> CUSTOMER -> PROFILE -> CONTRACT -> SUB_CONTRACT -> VOUCHER -> REPORT.
/// </summary>
public class DocumentTaxonomyNode
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }
    public string NodeCode { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string ParentNodeCode { get; set; } = string.Empty;
    public string AllowedChildCodesJson { get; set; } = "[]";
    public string DefaultPolicyCode { get; set; } = string.Empty;
    public string DefaultInspectionCode { get; set; } = string.Empty;
    public string OrgTierScope { get; set; } = "ALL";
    public int DisplayOrder { get; set; }
}

/// <summary>
/// Inspection Checklist Template mapped to a Document SubType (Biểu kiểm tra -> Các tiêu chí/lỗi).
/// </summary>
public class InspectionChecklistTemplate
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }
    public string ChecklistCode { get; set; } = string.Empty;
    public string DocSubType { get; set; } = "CONTRACT";
    public string Title { get; set; } = string.Empty;
    public string CriteriaJson { get; set; } = "[]"; // [{ key, label, severity, required }]
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

/// <summary>
/// Defect raised during Document Inspection; blocks PUBLISH_LOCK if Severity == CRITICAL and Status == OPEN.
/// </summary>
public class DocumentDefectRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }
    public string DefectCode { get; set; } = string.Empty;
    public Guid DocumentAssetId { get; set; }
    public string ChecklistCode { get; set; } = string.Empty;
    public string CriterionKey { get; set; } = string.Empty;
    public string Severity { get; set; } = "MAJOR"; // CRITICAL | MAJOR | MINOR
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string AssignedOuOrGroup { get; set; } = string.Empty;
    public string LinkedWorkItemCode { get; set; } = string.Empty;
    public string Status { get; set; } = "OPEN"; // OPEN | IN_PROGRESS | FIXED_VERIFIED
    public string ReportedBy { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

/// <summary>
/// Dynamic Variable Alias Catalog (OCP): maps legacy variable names ("Họ và tên", "HoVaTen", "SO_CCCD")
/// to Canonical 4-Source Keys ("Customer.FullName", "Org.Name", "Partner.TaxCode", "Staff.FullName").
/// </summary>
public class VariableAliasMapping
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }
    public string AliasName { get; set; } = string.Empty;
    public string CanonicalKey { get; set; } = string.Empty;
    public string DefaultPipes { get; set; } = string.Empty; // e.g., "INHOA", "BANG_CHU", "SO(0)"
    public string SourceDomain { get; set; } = "CUSTOMER"; // ORG | PARTNER | CUSTOMER | STAFF | TABLE
    public bool IsActive { get; set; } = true;
}

/// <summary>
/// Reusable CSV/XLSX/External Data Mapping Profile for ingesting legacy files/databases
/// into IsmsUnifiedAsset (Master Data) or SmartForm DynamicTables.
/// </summary>
public class DataMappingProfile
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; set; }
    public string ProfileCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string SourceType { get; set; } = "CSV_XLSX"; // CSV_XLSX | REST_API | SQL_VIEW
    public string TargetMode { get; set; } = "BOTH"; // ASSET_UPSERT | DYNAMIC_TABLE | BOTH
    public string TargetSubType { get; set; } = "CUSTOMER_PROFILE";
    public string TableName { get; set; } = "FinancialIndicators";
    public string HeaderSignatureHash { get; set; } = string.Empty;
    public string ColumnMappingsJson { get; set; } = "[]"; // [{ sourceColumn, canonicalKey, pipes, isKey }]
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
