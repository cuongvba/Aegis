using System;

namespace Aegis.Domain.Entities
{
    /// <summary>
    /// Unified ISO/IEC 27001:2022 &amp; ITSM Asset Registry Entity (Single-Table + JSONB).
    /// Covers SYSTEM (Mẫu 01), SOFTWARE (Mẫu 02 + 3.App), PHYSICAL (Mẫu 03 + TSVL-MayPC),
    /// and INFORMATION (Mẫu 04 + 1.VBPhapLy).
    /// </summary>
    public class IsmsUnifiedAsset
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid TenantId { get; set; }
        public string OrgTier { get; set; } = "ORG";
        public string AssetCode { get; set; } = string.Empty;
        public string AssetType { get; set; } = "INFORMATION"; // SYSTEM, SOFTWARE, PHYSICAL, INFORMATION
        public string SubType { get; set; } = "DATA_RECORD";   // INFO_SYSTEM, INTERNAL_SW, APP_CATALOG, SERVER_NET, WORKSTATION_PC, DATA_RECORD, LEGAL_DOC
        public Guid? ParentSystemId { get; set; }
        public string MaterializedPath { get; set; } = "/";
        public string Name { get; set; } = string.Empty;
        public string Classification { get; set; } = "INTERNAL";
        public string Status { get; set; } = "ACTIVE";
        public string OwnerUnit { get; set; } = string.Empty;
        public string Custodian { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty;
        public string AcquiredDate { get; set; } = string.Empty;
        public string ControlNote { get; set; } = string.Empty;
        public string AttributesJson { get; set; } = "{}";
        public string LifecycleHistoryJson { get; set; } = "[]";
        public string AuditSeal { get; set; } = string.Empty;
        public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
        public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    }

    /// <summary>
    /// Many-to-many Knowledge Graph edge linking Unified Assets with each other,
    /// Official Dispatches (/dispatches), and App Vault credentials (/app-vault).
    /// </summary>
    public class IsmsAssetRelation
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid TenantId { get; set; }
        public Guid SourceAssetId { get; set; }
        public Guid? TargetAssetId { get; set; }
        public string RelationType { get; set; } = "GOVERNED_BY"; // GOVERNED_BY, RUNS_ON, STORES, LINKED_DISPATCH, LINKED_APP_VAULT, REPLACES
        public string ExternalTargetId { get; set; } = string.Empty;
        public string ExternalTargetLabel { get; set; } = string.Empty;
        public string Note { get; set; } = string.Empty;
        public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    }

    /// <summary>
    /// Tenant-configurable Dynamic Custom Attribute Schema Registry for AttributesJson.
    /// </summary>
    public class AssetAttributeSchema
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid TenantId { get; set; }
        public string SubType { get; set; } = "WORKSTATION_PC";
        public string FieldKey { get; set; } = string.Empty;
        public string Label { get; set; } = string.Empty;
        public string DataType { get; set; } = "text"; // text, number, date, select, boolean, url
        public string OptionsJson { get; set; } = "[]";
        public string ExcelHeader { get; set; } = string.Empty;
        public bool ShowInTable { get; set; }
        public int DisplayOrder { get; set; }
    }

    /// <summary>
    /// 100% DB-Driven Dynamic Ledger Template Registry (OCP):
    /// Allows adding Surveillance (Camera/Alarm), Safety (PCCC/Pump/HVAC/Power/LED Board),
    /// Payment Terminals (Queue/SmartForm/ATM/CDM/POS), or any domain ledger directly in DB.
    /// </summary>
    public class DynamicLedgerTemplate
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid TenantId { get; set; }
        public string TemplateCode { get; set; } = string.Empty;
        public string CategoryGroup { get; set; } = "IT_SERVER_ROOM"; // SURVEILLANCE_SECURITY | FACILITY_SAFETY | PAYMENT_TERMINALS | IT_SERVER_ROOM
        public string Title { get; set; } = string.Empty;
        public string Emoji { get; set; } = "📋";
        public bool IsItOrIsoIsolated { get; set; } = true;
        public string DefaultCadence { get; set; } = "DAILY";
        public string ColumnsJson { get; set; } = "[]";
        public string SampleRowsJson { get; set; } = "[]";
        public bool AutoIncidentOnError { get; set; } = true;
        public bool IsActive { get; set; } = true;
        public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
        public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    }
}
