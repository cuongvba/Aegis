using System;

namespace Aegis.Domain.Entities
{
    /// <summary>
    /// Phase 1-3 + v2.0 + v3.0 Universal Multi-Species &amp; Ecosystem Work Item:
    /// Supports Human Staff, Internal Customers (Advocacy), B2B Partners, AI Agents, Embodied Robots, and Machine Customers.
    /// </summary>
    public class OrgWorkItem
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid TenantId { get; set; }
        public string ItemCode { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string SourceOrigin { get; set; } = "AD_HOC"; // DISPATCH, ITSM, SCHEDULED, CSKH, PARTNER_CO_DELIVERY, M2M_MACHINE, AD_HOC
        public string SourceRefId { get; set; } = string.Empty;
        public string Department { get; set; } = "GENERAL";
        public string OrgTier { get; set; } = "ORG";
        public string VisibilityScope { get; set; } = "TENANT_SHARED"; // TENANT_SHARED, DEPT_ONLY, PARTNER_SHARED_MASKED, IT_ISMS_ONLY
        public string Priority { get; set; } = "MEDIUM"; // LOW, MEDIUM, HIGH, CRITICAL
        public string Status { get; set; } = "OPEN"; // OPEN, IN_PROGRESS, BLOCKED, RESOLVED, CLOSED
        public string AssigneeName { get; set; } = string.Empty;
        public string AssigneeEmail { get; set; } = string.Empty;
        public string ReporterName { get; set; } = string.Empty;

        // v3.0 Universal Actor Ontology & Ecosystem Co-Delivery
        public string RequesterActorType { get; set; } = "HUMAN_STAFF"; // HUMAN_STAFF, EXTERNAL_CUSTOMER, INTERNAL_CUSTOMER, PARTNER_ORG, MACHINE_CUSTOMER
        public string RequesterActorId { get; set; } = string.Empty;
        public string ExecutorActorType { get; set; } = "HUMAN_STAFF"; // HUMAN_STAFF, PARTNER_ORG, AI_AGENT, ROBOT_EMBODIED
        public string ExecutorActorId { get; set; } = string.Empty;
        public string PartnerTenantCode { get; set; } = string.Empty;
        public string SharedCustomerRef { get; set; } = string.Empty;
        public string ReferralCode { get; set; } = string.Empty;
        public bool HitlRequired { get; set; }
        public string HitlApprovedBy { get; set; } = string.Empty;
        public DateTimeOffset? HitlApprovedAt { get; set; }
        public int HopCount { get; set; }

        public int SlaTargetHours { get; set; } = 24;
        public DateTimeOffset DueAt { get; set; } = DateTimeOffset.UtcNow.AddHours(24);
        public string SlaState { get; set; } = "ON_TRACK"; // ON_TRACK, WARNING_75, BREACHED_100, PAUSED, MET
        public DateTimeOffset? SlaWarned75At { get; set; }
        public DateTimeOffset? SlaEscalated100At { get; set; }
        public DateTimeOffset? SlaPausedAt { get; set; }
        public int PausedMinutes { get; set; }
        public string EscalatedTo { get; set; } = string.Empty;
        public int ProgressPercent { get; set; }
        public string ChecklistStateJson { get; set; } = "[]";
        public string ResolutionSummary { get; set; } = string.Empty;
        public string EvidenceJson { get; set; } = "[]";
        public int? CsatScore { get; set; }
        public string CsatComment { get; set; } = string.Empty;
        public string MetadataJson { get; set; } = "{}";
        public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
        public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
        public DateTimeOffset? CompletedAt { get; set; }
    }

    public class WorkflowTemplate
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid TenantId { get; set; }
        public string TemplateCode { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Department { get; set; } = "IT";
        public string OrgTier { get; set; } = "ORG";
        public string SourceOrigin { get; set; } = "SCHEDULED";
        public string Cadence { get; set; } = "WEEKLY";
        public int DefaultSlaHours { get; set; } = 24;
        public string DefaultPriority { get; set; } = "MEDIUM";
        public string VisibilityScope { get; set; } = "TENANT_SHARED";
        public string AutoAssignRole { get; set; } = string.Empty;
        public string EscalationTarget { get; set; } = "Trưởng phòng / Lãnh đạo";
        public string ChecklistJson { get; set; } = "[]";
        public bool IsActive { get; set; } = true;
        public DateTimeOffset? LastGeneratedAt { get; set; }
        public DateTimeOffset? NextRunAt { get; set; }
        public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    }

    public class WorkItemLog
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid TenantId { get; set; }
        public Guid WorkItemId { get; set; }
        public string ActorName { get; set; } = "System";
        public string ActionType { get; set; } = "CREATED";
        public string Note { get; set; } = string.Empty;
        public string PayloadJson { get; set; } = "{}";
        public string PrevSeal { get; set; } = "GENESIS";
        public string AuditSeal { get; set; } = string.Empty;
        public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    }

    /// <summary>
    /// v3.0 Universal Workforce &amp; Customer Actor Registry (Human, Partner, AI Agent, Robot, Machine Customer).
    /// </summary>
    public class WorkforceActor
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid TenantId { get; set; }
        public string ActorCode { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string ActorType { get; set; } = "HUMAN_STAFF"; // HUMAN_STAFF, PARTNER_ORG, AI_AGENT, ROBOT_EMBODIED, MACHINE_CUSTOMER
        public string Department { get; set; } = "GENERAL";
        public string CapabilitiesJson { get; set; } = "[]";
        public string HumanSponsorId { get; set; } = string.Empty; // Mandatory legal guardian for AI_AGENT / ROBOT_EMBODIED
        public double ConfidenceThreshold { get; set; } = 0.95;
        public int MaxConcurrentTasks { get; set; } = 10;
        public string ExecutionBudgetJson { get; set; } = "{}";
        public bool IsActive { get; set; } = true;
        public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    }

    /// <summary>
    /// v3.0 B2B Partner Co-Delivery Agreement for shared customers &amp; cross-org SLAs.
    /// </summary>
    public class PartnerAgreement
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid TenantId { get; set; }
        public string AgreementCode { get; set; } = string.Empty;
        public string PartnerName { get; set; } = string.Empty;
        public string PartnerTenantCode { get; set; } = string.Empty;
        public string SharedCustomerScope { get; set; } = string.Empty;
        public int CrossOrgSlaHours { get; set; } = 24;
        public string BenefitShareJson { get; set; } = "{}";
        public string MaskedFieldsJson { get; set; } = "[]";
        public bool IsActive { get; set; } = true;
        public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    }

    /// <summary>
    /// v4.1 Causal Fork-Join DAG Workflow with Comparative-Advantage Allocation (Human, AI, Robot, AI-QA)
    /// and Goal-Anchored TargetOutcomeSpec verification.
    /// </summary>
    public class CausalWorkFlow
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid TenantId { get; set; }
        public string FlowCode { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string WorkDomain { get; set; } = "SERVICE_OPS";
        public string Status { get; set; } = "RUNNING"; // RUNNING, QA_REVIEW, HITL_PENDING, COMPLETED, FAILED_OUTCOME
        public string TargetOutcomeJson { get; set; } = "{}";
        public string NodesJson { get; set; } = "[]";
        public double CriticalPathHours { get; set; }
        public double SequentialSumHours { get; set; }
        public double OutcomeScore { get; set; }
        public bool OutcomePassed { get; set; }
        public string AuditSeal { get; set; } = string.Empty;
        public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
        public DateTimeOffset? CompletedAt { get; set; }
    }

    /// <summary>
    /// OCP IoT Sensor, Camera Access Control &amp; Site Geofence Registry.
    /// </summary>
    public class IoTSensorEndpoint
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid TenantId { get; set; }
        public string SensorCode { get; set; } = string.Empty;
        public string SensorName { get; set; } = string.Empty;
        public string SensorCategory { get; set; } = "TEMPERATURE_HUMIDITY"; // TEMPERATURE_HUMIDITY, DOOR_CONTACT, PEOPLE_COUNTER, CAMERA_ACCESS, POWER_UPS, CUSTOM_IOT
        public string LocationLabel { get; set; } = string.Empty;
        public string OrgTier { get; set; } = "ORG";
        public string TargetWorkDomain { get; set; } = "IT_ISMS";
        public string VisibilityScope { get; set; } = "IT_ISMS_ONLY";
        public double GeoLat { get; set; }
        public double GeoLng { get; set; }
        public double GeofenceRadiusMeters { get; set; } = 100.0;
        public string ThresholdRulesJson { get; set; } = "{}";
        public string LastReadingJson { get; set; } = "{}";
        public bool IsActive { get; set; } = true;
        public DateTimeOffset? LastSeenAt { get; set; }
        public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    }

    /// <summary>
    /// Universal OCP Resource &amp; Inventory Entity (SKU_STOCK, TABLE_ROOM, REPAIR_PART).
    /// </summary>
    public class OmniResourceItem
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid TenantId { get; set; }
        public string ResourceCode { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string ResourceType { get; set; } = "SKU_STOCK"; // SKU_STOCK, TABLE_ROOM, REPAIR_PART
        public string Unit { get; set; } = "Cái";
        public double QuantityOnHand { get; set; }
        public double MinSafetyStock { get; set; } = 5;
        public string Status { get; set; } = "AVAILABLE"; // AVAILABLE, OCCUPIED, RESERVED, LOW_STOCK
        public string LocationLabel { get; set; } = string.Empty;
        public string AttributesJson { get; set; } = "{}";
        public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    }

    /// <summary>
    /// Multi-Tier CRUDAPIE Governance Case:
    /// - MAKER_CHECKER_PUBLISHER (GDV -> KSV -> Lãnh đạo with Hierarchical Rejection Lock)
    /// - DUAL_ADMIN (Admin 1 -> Admin 2)
    /// - COUNCIL_UNANIMOUS / WEIGHTED_QUORUM (> 50% Trust / Share Voting)
    /// </summary>
    public class GovernanceApprovalCase
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid TenantId { get; set; }
        public string CaseCode { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public Guid? LinkedWorkItemId { get; set; }
        public string ApprovalMode { get; set; } = "MAKER_CHECKER_PUBLISHER";
        public string CurrentStage { get; set; } = "MAKER_DRAFT"; // MAKER_DRAFT, CHECKER_REVIEW, PUBLISHER_REVIEW, VOTING_OPEN, EXECUTED_LOCKED
        public string MakerUserId { get; set; } = string.Empty;
        public string CheckerUserId { get; set; } = string.Empty;
        public string PublisherUserId { get; set; } = string.Empty;
        public double TotalEligibleWeight { get; set; } = 100.0;
        public double ThresholdPercent { get; set; } = 50.0;
        public bool RequireStrictGreaterThan { get; set; } = true; // true => > 50%
        public string VotesJson { get; set; } = "[]";
        public string AuditSeal { get; set; } = string.Empty;
        public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
        public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    }

    /// <summary>
    /// OCP Dynamic Hierarchical CRUDAPIE Policy Registry across
    /// TENANT_ROOT -> DOMAIN -> WORK_TYPE -> LEDGER_KIND.
    /// </summary>
    public class HierarchicalPermissionPolicy
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid TenantId { get; set; }
        public string PolicyCode { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string TargetScope { get; set; } = "DOMAIN"; // TENANT_ROOT, DOMAIN, WORK_TYPE, LEDGER_KIND, CUSTOM
        public string TargetCode { get; set; } = string.Empty;
        public string ParentPolicyCode { get; set; } = "TENANT_ROOT";
        public string OrgTierScope { get; set; } = "ALL"; // ALL, ORG, AREA, BR_L1, BR_L2, TRAN_OFFICE
        public string RoleCrudapieMapJson { get; set; } = "{}";
        public bool InheritFromParent { get; set; } = true;
        public bool IsApprovedLocked { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    }
}
