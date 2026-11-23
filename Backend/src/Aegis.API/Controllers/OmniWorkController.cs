using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Aegis.Application.Interfaces;
using Aegis.Domain.Entities;
using Aegis.Infrastructure.Data;
using Aegis.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Aegis.API.Controllers
{
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class OmniWorkPublicEndpointAttribute : Attribute { }

    public sealed class OmniWorkStrictAuthFilter : IAsyncActionFilter
    {
        private readonly IConfiguration _config;
        public OmniWorkStrictAuthFilter(IConfiguration config) => _config = config;

        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            bool strict = _config.GetValue<bool>("OmniWork:RequireStrictJwtAuth");
            bool isPublic = context.ActionDescriptor.EndpointMetadata.OfType<OmniWorkPublicEndpointAttribute>().Any();
            if (strict && !isPublic && context.HttpContext.User.Identity?.IsAuthenticated != true)
            {
                context.Result = new UnauthorizedObjectResult(new { message = "Strict JWT authentication is required in Production mode." });
                return;
            }
            await next();
        }
    }
    public record CreateOmniWorkRequest(
        string Title,
        string? Description,
        string? SourceOrigin,
        string? SourceRefId,
        string? Department,
        string? OrgTier,
        string? VisibilityScope,
        string? Priority,
        string? AssigneeName,
        string? AssigneeEmail,
        string? ReporterName,
        int? SlaTargetHours);

    public record TransitionOmniWorkRequest(
        string Status,
        string? AssigneeName,
        string? ActorName,
        string? Note,
        string? ResolutionSummary = null,
        List<string>? EvidenceRefs = null);

    public record UpdateChecklistRequest(List<ChecklistStepItem> Steps, string? ActorName);

    public record DispatchFanOutTargetDto(
        string Department,
        string OrgTier,
        string AssigneeName,
        string? AssigneeEmail,
        int? SlaTargetHours,
        string? Note);

    public record FanOutFromDispatchRequest(
        string DispatchNumber,
        string DispatchTitle,
        string? Priority,
        List<DispatchFanOutTargetDto> Targets);

    public record CreateIsmsItsmRequest(
        string Title,
        string? Description,
        string? AssetCode,
        string? IncidentId,
        string? Priority,
        string? AssigneeName,
        int? SlaTargetHours);

    public record CreateWorkflowTemplateRequest(
        string TemplateCode,
        string Name,
        string? Department,
        string? OrgTier,
        string? Cadence,
        int? DefaultSlaHours,
        string? DefaultPriority,
        string? VisibilityScope,
        string? AutoAssignRole,
        string? EscalationTarget);

    public record CskhSubmitRequest(
        string CustomerOrStaffName,
        string? ContactInfo,
        string? OrgTier,
        string? Category,
        string Title,
        string? Description,
        string? Priority,
        string? RequesterActorType = null,
        string? ReferralCode = null);

    public record SaveWorkforceActorRequest(
        string? ActorCode,
        string DisplayName,
        string ActorType,
        string? Department,
        string? HumanSponsorId,
        double? ConfidenceThreshold,
        int? MaxConcurrentTasks);

    public record SavePartnerAgreementRequest(
        string? AgreementCode,
        string PartnerName,
        string PartnerTenantCode,
        string? SharedCustomerScope,
        int? CrossOrgSlaHours);

    public record M2MIntakeRequest(
        string MachineActorId,
        string Title,
        string? Description,
        string? Department,
        string? ExecutorActorType,
        string? ExecutorActorId,
        string? Priority,
        int? HopCount,
        double? ConfidenceScore,
        int? SlaTargetHours);

    public record HitlApproveRequest(string? ApproverName, string? Note);

    public record CreateCausalDagRequest(
        string Title,
        string? WorkDomain,
        double? MinQualityScore,
        double? MaxSlaHours,
        double? BudgetCost,
        List<CausalDagNode>? Nodes = null);

    public record AdvanceDagNodeRequest(string NodeId, double? QaScore, string? EvidenceNote);

    public record LegacyIntakeRequest(string ConnectorCode, List<OmniWorkService.LegacyRecordInput> Records);

    public record SaveIoTSensorRequest(
        string? SensorCode,
        string SensorName,
        string? SensorCategory,
        string? LocationLabel,
        string? OrgTier,
        string? TargetWorkDomain,
        string? VisibilityScope,
        double GeoLat,
        double GeoLng,
        double? GeofenceRadiusMeters,
        Dictionary<string, double>? Thresholds);

    public record IoTTelemetryRequest(
        string SensorCode,
        Dictionary<string, double>? Metrics,
        bool BinaryAlertFlag = false,
        string? SnapshotUrl = null);

    public record GeofenceVerifyRequest(double UserLat, double UserLng, double SiteLat, double SiteLng, double? RadiusMeters);

    public record SaveResourceRequest(string? ResourceCode, string Name, string? ResourceType, string? Unit, double QuantityOnHand, double? MinSafetyStock, string? LocationLabel);
    public record AdjustResourceRequest(double DeltaQty, string? NewStatus);
    public record OptimizeRouteRequest(double StartLat, double StartLng, List<RouteStopInput> Stops);

    public record CreateGovernanceCaseRequest(string Title, string? ApprovalMode, string MakerUserId, double? TotalEligibleWeight, double? ThresholdPercent, bool? StrictGreaterThan);
    public record GovernanceStageRequest(string ActorId, string Action);
    public record GovernanceVoteRequest(string VoterId, string VoterName, double Weight, string Decision, string? Comment);
    public record CheckCrudapieRequest(string Role, int RoleWeight, string? MemberAclFlags, bool IsApprovedLocked, string RequiredFlag);

    public record SaveHierarchicalPolicyRequest(
        string PolicyCode,
        string DisplayName,
        string TargetScope,
        string TargetCode,
        string? ParentPolicyCode,
        string? OrgTierScope,
        Dictionary<string, string> RoleCrudapieMap,
        bool? InheritFromParent,
        bool? IsApprovedLocked);

    public record ResolveHierarchicalPolicyRequest(
        string TargetCode,
        string CallerRole,
        string? CallerUserId,
        string? CallerOrgTier,
        bool ForceApprovedLocked = false);

    public record CskhRateRequest(string ItemCode, int Score, string? Comment);

    public record UpdateWorkflowTemplateRequest(
        string? Cadence,
        string? Department,
        int? DefaultSlaHours,
        string? DefaultPriority,
        string? VisibilityScope,
        bool? IsActive);

    public record SaveWorkDomainRequest(string Code, string Name, string? DefaultScope, string? Description);

    [ApiController]
    [Route("api/omniwork")]
    [TypeFilter(typeof(OmniWorkStrictAuthFilter))]
    public class OmniWorkController : ControllerBase
    {
        private readonly AegisDbContext _db;
        private readonly ITenantContext _tenant;
        private readonly OmniWorkService _omniWork;
        private readonly IConfiguration _config;

        public OmniWorkController(AegisDbContext db, ITenantContext tenant, OmniWorkService omniWork, IConfiguration config)
        {
            _db = db;
            _tenant = tenant;
            _omniWork = omniWork;
            _config = config;
        }

        [HttpGet("security/mode")]
        [AllowAnonymous]
        public IActionResult GetSecurityMode() => Ok(new
        {
            requireStrictJwtAuth = _config.GetValue<bool>("OmniWork:RequireStrictJwtAuth"),
            isAuthenticated = User.Identity?.IsAuthenticated == true,
            verifiedActor = ResolveVerifiedActorId(null, "Anonymous")
        });

        private bool IsCallerItOrCiso()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return User.IsInRole("Admin") || User.IsInRole("SuperAdmin") || User.IsInRole("IT") || User.IsInRole("CISO");
            }
            var headerRole = Request.Headers["X-Aegis-Role"].FirstOrDefault() ?? string.Empty;
            return headerRole.Contains("IT", StringComparison.OrdinalIgnoreCase) ||
                   headerRole.Contains("CISO", StringComparison.OrdinalIgnoreCase) ||
                   headerRole.Contains("ADMIN", StringComparison.OrdinalIgnoreCase);
        }

        private string ResolveVerifiedActorId(string? fallbackFromRequest, string defaultLabel)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
                       ?? User.Identity.Name
                       ?? defaultLabel;
            }
            return string.IsNullOrWhiteSpace(fallbackFromRequest) ? defaultLabel : fallbackFromRequest.Trim();
        }

        [HttpGet("items")]
        [AllowAnonymous]
        public async Task<IActionResult> ListItems(
            [FromQuery] string? origin,
            [FromQuery] string? department,
            [FromQuery] string? status,
            [FromQuery] string? slaState,
            [FromQuery] bool includeItIsms = false,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 100,
            CancellationToken ct = default)
        {
            await _omniWork.EnsureTablesAsync(ct);
            bool canViewIt = IsCallerItOrCiso() || (User.Identity?.IsAuthenticated != true && includeItIsms);
            var tenantId = _tenant.CurrentTenantId;
            int safePage = Math.Max(1, page);
            int safeSize = Math.Clamp(pageSize, 1, 300);

            var query = _db.OrgWorkItems.AsNoTracking().Where(w => w.TenantId == tenantId);
            if (!canViewIt)
                query = query.Where(w => w.VisibilityScope != "IT_ISMS_ONLY");
            if (!string.IsNullOrWhiteSpace(origin))
                query = query.Where(w => w.SourceOrigin == origin.Trim().ToUpperInvariant());
            if (!string.IsNullOrWhiteSpace(department))
                query = query.Where(w => w.Department == department.Trim().ToUpperInvariant());
            if (!string.IsNullOrWhiteSpace(status))
                query = query.Where(w => w.Status == status.Trim().ToUpperInvariant());
            if (!string.IsNullOrWhiteSpace(slaState))
                query = query.Where(w => w.SlaState == slaState.Trim().ToUpperInvariant());

            var list = await query.OrderByDescending(w => w.CreatedAt).Skip((safePage - 1) * safeSize).Take(safeSize).ToListAsync(ct);
            return Ok(list);
        }

        [HttpPost("items")]
        [AllowAnonymous]
        public async Task<IActionResult> CreateItem([FromBody] CreateOmniWorkRequest req, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(req.Title)) return BadRequest(new { message = "Title is required." });
            var actor = User.Identity?.Name ?? req.ReporterName ?? "Staff";
            var item = await _omniWork.CreateWorkItemAsync(
                _tenant.CurrentTenantId,
                new CreateWorkItemInput(
                    req.Title,
                    req.Description ?? string.Empty,
                    req.SourceOrigin ?? "AD_HOC",
                    req.SourceRefId ?? string.Empty,
                    req.Department ?? "GENERAL",
                    req.OrgTier ?? "ORG",
                    req.VisibilityScope ?? "TENANT_SHARED",
                    req.Priority ?? "MEDIUM",
                    req.AssigneeName ?? string.Empty,
                    req.AssigneeEmail ?? string.Empty,
                    req.ReporterName ?? actor,
                    req.SlaTargetHours ?? 24),
                actor,
                ct);
            return Ok(item);
        }

        [HttpPost("items/{id:guid}/transition")]
        [AllowAnonymous]
        public async Task<IActionResult> TransitionItem(Guid id, [FromBody] TransitionOmniWorkRequest req, CancellationToken ct)
        {
            var actor = User.Identity?.Name ?? req.ActorName ?? "Staff";
            var updated = await _omniWork.TransitionWorkItemAsync(
                _tenant.CurrentTenantId,
                id,
                req.Status,
                req.AssigneeName,
                actor,
                req.Note ?? string.Empty,
                req.ResolutionSummary,
                req.EvidenceRefs,
                ct);
            return updated == null ? NotFound() : Ok(updated);
        }

        [HttpPost("items/{id:guid}/checklist")]
        [AllowAnonymous]
        public async Task<IActionResult> UpdateChecklist(Guid id, [FromBody] UpdateChecklistRequest req, CancellationToken ct)
        {
            var actor = User.Identity?.Name ?? req.ActorName ?? "Staff";
            var updated = await _omniWork.UpdateChecklistAsync(_tenant.CurrentTenantId, id, req.Steps ?? new(), actor, ct);
            return updated == null ? NotFound() : Ok(updated);
        }

        [HttpGet("items/{id:guid}/logs")]
        [AllowAnonymous]
        public async Task<IActionResult> GetLogs(Guid id, CancellationToken ct)
        {
            await _omniWork.EnsureTablesAsync(ct);
            var logs = await _db.WorkItemLogs.AsNoTracking()
                .Where(l => l.TenantId == _tenant.CurrentTenantId && l.WorkItemId == id)
                .OrderByDescending(l => l.CreatedAt)
                .ToListAsync(ct);
            return Ok(logs);
        }

        [HttpGet("items/{id:guid}/verify-chain")]
        [AllowAnonymous]
        public async Task<IActionResult> VerifyChain(Guid id, CancellationToken ct)
        {
            var result = await _omniWork.VerifyWorkItemChainAsync(_tenant.CurrentTenantId, id, ct);
            return Ok(result);
        }

        [HttpPost("from-dispatch/{dispatchId}")]
        [AllowAnonymous]
        public async Task<IActionResult> FanOutFromDispatch(string dispatchId, [FromBody] FanOutFromDispatchRequest req, CancellationToken ct)
        {
            if (req.Targets == null || req.Targets.Count == 0)
                return BadRequest(new { message = "At least one target department/assignee is required." });

            var actor = User.Identity?.Name ?? "Lãnh đạo / Văn thư";
            var created = new List<OrgWorkItem>();
            foreach (var target in req.Targets)
            {
                var scope = string.Equals(target.Department, "IT", StringComparison.OrdinalIgnoreCase)
                    ? "IT_ISMS_ONLY"
                    : "TENANT_SHARED";
                var item = await _omniWork.CreateWorkItemAsync(
                    _tenant.CurrentTenantId,
                    new CreateWorkItemInput(
                        $"[CV {req.DispatchNumber}] {req.DispatchTitle}",
                        target.Note ?? $"Triển khai thực hiện công văn {req.DispatchNumber}",
                        "DISPATCH",
                        dispatchId,
                        target.Department,
                        target.OrgTier,
                        scope,
                        req.Priority ?? "HIGH",
                        target.AssigneeName,
                        target.AssigneeEmail ?? string.Empty,
                        actor,
                        target.SlaTargetHours ?? 48,
                        JsonSerializer.Serialize(new { dispatchId, req.DispatchNumber })),
                    actor,
                    ct);
                created.Add(item);
            }

            return Ok(new { dispatchId, createdCount = created.Count, items = created });
        }

        [HttpGet("dispatch-progress/{dispatchId}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetDispatchProgress(string dispatchId, CancellationToken ct)
        {
            var progress = await _omniWork.GetDispatchProgressAsync(_tenant.CurrentTenantId, dispatchId, ct);
            return Ok(progress);
        }

        [HttpPost("from-isms-itsm")]
        [AllowAnonymous]
        public async Task<IActionResult> CreateFromIsmsItsm([FromBody] CreateIsmsItsmRequest req, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(req.Title)) return BadRequest(new { message = "Title is required." });
            var actor = User.Identity?.Name ?? "Cán bộ IT / CISO";
            var refId = !string.IsNullOrWhiteSpace(req.IncidentId) ? req.IncidentId : (req.AssetCode ?? string.Empty);
            var item = await _omniWork.CreateWorkItemAsync(
                _tenant.CurrentTenantId,
                new CreateWorkItemInput(
                    req.Title,
                    req.Description ?? string.Empty,
                    "ITSM",
                    refId,
                    "IT",
                    "ORG",
                    "IT_ISMS_ONLY",
                    req.Priority ?? "HIGH",
                    req.AssigneeName ?? string.Empty,
                    string.Empty,
                    actor,
                    req.SlaTargetHours ?? 8,
                    JsonSerializer.Serialize(new { assetCode = req.AssetCode ?? string.Empty, incidentId = req.IncidentId ?? string.Empty, securityLabel = "IT_ISMS_ONLY" })),
                actor,
                ct);
            return Ok(item);
        }

        [HttpGet("templates")]
        [AllowAnonymous]
        public async Task<IActionResult> ListTemplates(CancellationToken ct)
        {
            await _omniWork.EnsureTablesAsync(ct);
            var list = await _db.WorkflowTemplates.AsNoTracking()
                .Where(t => t.TenantId == _tenant.CurrentTenantId)
                .OrderBy(t => t.Department)
                .ThenBy(t => t.Cadence)
                .ToListAsync(ct);
            return Ok(list);
        }

        [HttpPost("templates")]
        [AllowAnonymous]
        public async Task<IActionResult> CreateTemplate([FromBody] CreateWorkflowTemplateRequest req, CancellationToken ct)
        {
            await _omniWork.EnsureTablesAsync(ct);
            if (string.IsNullOrWhiteSpace(req.Name)) return BadRequest(new { message = "Template Name is required." });
            var now = DateTimeOffset.UtcNow;
            var cadence = string.IsNullOrWhiteSpace(req.Cadence) ? "WEEKLY" : req.Cadence.Trim().ToUpperInvariant();
            var tpl = new WorkflowTemplate
            {
                Id = Guid.NewGuid(),
                TenantId = _tenant.CurrentTenantId,
                TemplateCode = string.IsNullOrWhiteSpace(req.TemplateCode) ? $"TPL-{now:yyyyMMddHHmm}" : req.TemplateCode.Trim().ToUpperInvariant(),
                Name = req.Name.Trim(),
                Department = string.IsNullOrWhiteSpace(req.Department) ? "IT" : req.Department.Trim().ToUpperInvariant(),
                OrgTier = string.IsNullOrWhiteSpace(req.OrgTier) ? "ORG" : req.OrgTier.Trim().ToUpperInvariant(),
                SourceOrigin = "SCHEDULED",
                Cadence = cadence,
                DefaultSlaHours = Math.Clamp(req.DefaultSlaHours ?? 24, 1, 8760),
                DefaultPriority = string.IsNullOrWhiteSpace(req.DefaultPriority) ? "MEDIUM" : req.DefaultPriority.Trim().ToUpperInvariant(),
                VisibilityScope = string.IsNullOrWhiteSpace(req.VisibilityScope) ? "TENANT_SHARED" : req.VisibilityScope.Trim().ToUpperInvariant(),
                AutoAssignRole = req.AutoAssignRole ?? string.Empty,
                EscalationTarget = string.IsNullOrWhiteSpace(req.EscalationTarget) ? "Trưởng phòng / Lãnh đạo" : req.EscalationTarget.Trim(),
                IsActive = true,
                NextRunAt = now,
                CreatedAt = now
            };
            _db.WorkflowTemplates.Add(tpl);
            await _db.SaveChangesAsync(ct);
            return Ok(tpl);
        }

        [HttpPost("templates/seed-enterprise")]
        [AllowAnonymous]
        public async Task<IActionResult> SeedEnterpriseTemplates(CancellationToken ct)
        {
            int added = await _omniWork.SeedEnterpriseTemplatesAsync(_tenant.CurrentTenantId, ct);
            return Ok(new { addedCount = added });
        }

        [HttpPut("templates/{id:guid}")]
        [AllowAnonymous]
        public async Task<IActionResult> UpdateTemplate(Guid id, [FromBody] UpdateWorkflowTemplateRequest req, CancellationToken ct)
        {
            var updated = await _omniWork.UpdateTemplateConfigAsync(
                _tenant.CurrentTenantId,
                id,
                req.Cadence,
                req.Department,
                req.DefaultSlaHours,
                req.DefaultPriority,
                req.VisibilityScope,
                req.IsActive,
                ct);
            return updated == null ? NotFound() : Ok(updated);
        }

        [HttpGet("domains")]
        [AllowAnonymous]
        public async Task<IActionResult> ListWorkDomains(CancellationToken ct)
        {
            var list = await _omniWork.GetWorkDomainsAsync(_tenant.CurrentTenantId, ct);
            return Ok(list);
        }

        [HttpPost("domains")]
        [AllowAnonymous]
        public async Task<IActionResult> SaveWorkDomain([FromBody] SaveWorkDomainRequest req, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(req.Code) || string.IsNullOrWhiteSpace(req.Name))
                return BadRequest(new { message = "Code and Name are required." });
            var saved = await _omniWork.SaveWorkDomainAsync(
                _tenant.CurrentTenantId,
                new WorkDomainDefinition(req.Code, req.Name, req.DefaultScope ?? "TENANT_SHARED", req.Description ?? string.Empty),
                ct);
            return Ok(saved);
        }

        [HttpGet("advisor")]
        [AllowAnonymous]
        public async Task<IActionResult> GetProactiveAdvisor([FromQuery] bool includeItIsms = false, CancellationToken ct = default)
        {
            var recs = await _omniWork.GetProactiveAdvisorAsync(_tenant.CurrentTenantId, IsCallerItOrCiso() || includeItIsms, ct);
            return Ok(recs);
        }

        [HttpPost("sweep")]
        [AllowAnonymous]
        public async Task<IActionResult> TriggerSweep(CancellationToken ct)
        {
            var summary = await _omniWork.RunSchedulerAndSlaSweepAsync(_tenant.CurrentTenantId, ct);
            return Ok(summary);
        }

        [HttpGet("kpi")]
        [AllowAnonymous]
        public async Task<IActionResult> GetKpiDashboard([FromQuery] bool includeItIsms = false, CancellationToken ct = default)
        {
            var kpi = await _omniWork.GetKpiDashboardAsync(_tenant.CurrentTenantId, IsCallerItOrCiso() || includeItIsms, ct);
            return Ok(kpi);
        }

        [HttpPost("cskh/submit")]
        [AllowAnonymous]
        [OmniWorkPublicEndpoint]
        public async Task<IActionResult> SubmitCskh([FromBody] CskhSubmitRequest req, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(req.Title)) return BadRequest(new { message = "Title is required." });
            var slaHours = (req.Priority ?? "MEDIUM").ToUpperInvariant() switch
            {
                "CRITICAL" => 2,
                "HIGH" => 4,
                _ => 8
            };
            var item = await _omniWork.CreateWorkItemAsync(
                _tenant.CurrentTenantId,
                new CreateWorkItemInput(
                    req.Title,
                    req.Description ?? string.Empty,
                    "CSKH",
                    "QR_PORTAL",
                    "CSKH",
                    req.OrgTier ?? "TRAN_OFFICE",
                    "TENANT_SHARED",
                    req.Priority ?? "MEDIUM",
                    string.Empty,
                    string.Empty,
                    req.CustomerOrStaffName,
                    slaHours,
                    JsonSerializer.Serialize(new { contact = req.ContactInfo ?? string.Empty, category = req.Category ?? "GENERAL" }),
                    null,
                    string.IsNullOrWhiteSpace(req.RequesterActorType) ? "EXTERNAL_CUSTOMER" : req.RequesterActorType,
                    req.ContactInfo ?? string.Empty,
                    "HUMAN_STAFF",
                    string.Empty,
                    string.Empty,
                    string.Empty,
                    req.ReferralCode ?? string.Empty),
                req.CustomerOrStaffName,
                ct);
            return Ok(new
            {
                item.Id,
                item.ItemCode,
                item.Status,
                item.SlaState,
                item.SlaTargetHours,
                item.DueAt,
                item.AssigneeName
            });
        }

        [HttpGet("cskh/track/{itemCode}")]
        [AllowAnonymous]
        [OmniWorkPublicEndpoint]
        public async Task<IActionResult> TrackCskh(string itemCode, CancellationToken ct)
        {
            await _omniWork.EnsureTablesAsync(ct);
            var item = await _db.OrgWorkItems.AsNoTracking()
                .FirstOrDefaultAsync(w => w.TenantId == _tenant.CurrentTenantId && w.ItemCode == itemCode.Trim().ToUpperInvariant(), ct);
            if (item == null) return NotFound(new { message = "Không tìm thấy mã phiếu." });
            return Ok(new
            {
                item.ItemCode,
                item.Title,
                item.Status,
                item.SlaState,
                item.SlaTargetHours,
                item.DueAt,
                item.AssigneeName,
                item.Department,
                item.ProgressPercent,
                item.ResolutionSummary,
                item.CsatScore,
                item.CsatComment,
                item.UpdatedAt
            });
        }

        [HttpPost("cskh/rate")]
        [AllowAnonymous]
        [OmniWorkPublicEndpoint]
        public async Task<IActionResult> RateCskh([FromBody] CskhRateRequest req, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(req.ItemCode)) return BadRequest(new { message = "ItemCode is required." });
            var updated = await _omniWork.SubmitCsatAsync(_tenant.CurrentTenantId, req.ItemCode, req.Score, req.Comment ?? string.Empty, ct);
            return updated == null ? NotFound() : Ok(new { updated.ItemCode, updated.CsatScore, updated.CsatComment });
        }

        [HttpPost("items/{id:guid}/hitl-approve")]
        [AllowAnonymous]
        public async Task<IActionResult> ApproveHitl(Guid id, [FromBody] HitlApproveRequest req, CancellationToken ct)
        {
            var approver = User.Identity?.Name ?? req.ApproverName ?? "Người giám hộ HITL";
            var updated = await _omniWork.ApproveHitlAsync(_tenant.CurrentTenantId, id, approver, req.Note ?? string.Empty, ct);
            return updated == null ? NotFound() : Ok(updated);
        }

        [HttpGet("actors")]
        [AllowAnonymous]
        public async Task<IActionResult> ListActors(CancellationToken ct)
        {
            var list = await _omniWork.GetActorsAsync(_tenant.CurrentTenantId, ct);
            return Ok(list);
        }

        [HttpPost("actors")]
        [AllowAnonymous]
        public async Task<IActionResult> SaveActor([FromBody] SaveWorkforceActorRequest req, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(req.DisplayName)) return BadRequest(new { message = "DisplayName is required." });
            var (actor, err) = await _omniWork.SaveActorAsync(_tenant.CurrentTenantId, new WorkforceActor
            {
                ActorCode = req.ActorCode ?? string.Empty,
                DisplayName = req.DisplayName.Trim(),
                ActorType = req.ActorType,
                Department = req.Department ?? "GENERAL",
                HumanSponsorId = req.HumanSponsorId ?? string.Empty,
                ConfidenceThreshold = req.ConfidenceThreshold ?? 0.95,
                MaxConcurrentTasks = req.MaxConcurrentTasks ?? 10
            }, ct);
            return actor == null ? BadRequest(new { message = err }) : Ok(actor);
        }

        [HttpGet("partners")]
        [AllowAnonymous]
        public async Task<IActionResult> ListPartners(CancellationToken ct)
        {
            var list = await _omniWork.GetPartnerAgreementsAsync(_tenant.CurrentTenantId, ct);
            return Ok(list);
        }

        [HttpPost("partners")]
        [AllowAnonymous]
        public async Task<IActionResult> SavePartner([FromBody] SavePartnerAgreementRequest req, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(req.PartnerName) || string.IsNullOrWhiteSpace(req.PartnerTenantCode))
                return BadRequest(new { message = "PartnerName and PartnerTenantCode are required." });
            var saved = await _omniWork.SavePartnerAgreementAsync(_tenant.CurrentTenantId, new PartnerAgreement
            {
                AgreementCode = req.AgreementCode ?? string.Empty,
                PartnerName = req.PartnerName.Trim(),
                PartnerTenantCode = req.PartnerTenantCode.Trim().ToUpperInvariant(),
                SharedCustomerScope = req.SharedCustomerScope ?? "CO_DELIVERY",
                CrossOrgSlaHours = req.CrossOrgSlaHours ?? 24
            }, ct);
            return Ok(saved);
        }

        /// <summary>
        /// v3.0 Machine-as-a-Customer &amp; AI/Robot M2M Intake with Loop &amp; Prompt Injection Guard.
        /// </summary>
        [HttpPost("m2m/intake")]
        [AllowAnonymous]
        [OmniWorkPublicEndpoint]
        public async Task<IActionResult> M2MIntake([FromBody] M2MIntakeRequest req, CancellationToken ct)
        {
            var guard = OmniWorkEngineHelper.EvaluateM2MGuard(req.HopCount ?? 0, maxHops: 3, $"{req.Title} {req.Description}");
            if (!guard.Allowed)
            {
                return StatusCode(429, new { message = guard.Reason });
            }

            var execType = string.IsNullOrWhiteSpace(req.ExecutorActorType) ? "AI_AGENT" : req.ExecutorActorType.Trim().ToUpperInvariant();
            var priority = string.IsNullOrWhiteSpace(req.Priority) ? "MEDIUM" : req.Priority.Trim().ToUpperInvariant();
            bool hitl = OmniWorkEngineHelper.EvaluateHitlRequirement(execType, priority, req.ConfidenceScore ?? 0.98, 0.95, guard.InjectionFlagged);

            var item = await _omniWork.CreateWorkItemAsync(
                _tenant.CurrentTenantId,
                new CreateWorkItemInput(
                    req.Title,
                    req.Description ?? string.Empty,
                    "M2M_MACHINE",
                    req.MachineActorId,
                    req.Department ?? "SERVICE_OPS",
                    "ORG",
                    "TENANT_SHARED",
                    priority,
                    req.ExecutorActorId ?? $"{execType}-Worker",
                    string.Empty,
                    req.MachineActorId,
                    req.SlaTargetHours ?? 4,
                    JsonSerializer.Serialize(new { guard.Reason, guard.InjectionFlagged }),
                    null,
                    "MACHINE_CUSTOMER",
                    req.MachineActorId,
                    execType,
                    req.ExecutorActorId ?? string.Empty,
                    string.Empty,
                    string.Empty,
                    string.Empty,
                    hitl,
                    (req.HopCount ?? 0) + 1),
                req.MachineActorId,
                ct);

            return Ok(new { item, guard });
        }

        [HttpGet("dags")]
        [AllowAnonymous]
        public async Task<IActionResult> ListCausalDags(CancellationToken ct)
        {
            var list = await _omniWork.ListCausalWorkFlowsAsync(_tenant.CurrentTenantId, ct);
            return Ok(list);
        }

        [HttpPost("dags")]
        [AllowAnonymous]
        public async Task<IActionResult> CreateCausalDag([FromBody] CreateCausalDagRequest req, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(req.Title)) return BadRequest(new { message = "Title is required." });
            var target = new TargetOutcomeSpec(
                req.MinQualityScore ?? 95.0,
                req.MaxSlaHours ?? 8.0,
                req.BudgetCost ?? 300.0,
                4.5);
            var (flow, err) = await _omniWork.CreateCausalWorkFlowAsync(_tenant.CurrentTenantId, req.Title, req.WorkDomain ?? "SERVICE_OPS", target, req.Nodes, ct);
            return flow == null ? BadRequest(new { message = err }) : Ok(flow);
        }

        [HttpPost("dags/{id:guid}/advance-node")]
        [AllowAnonymous]
        public async Task<IActionResult> AdvanceCausalDagNode(Guid id, [FromBody] AdvanceDagNodeRequest req, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(req.NodeId)) return BadRequest(new { message = "NodeId is required." });
            var updated = await _omniWork.AdvanceDagNodeAsync(_tenant.CurrentTenantId, id, req.NodeId, req.QaScore ?? 100.0, req.EvidenceNote ?? string.Empty, ct);
            return updated == null ? NotFound() : Ok(updated);
        }

        [HttpGet("legacy/connectors")]
        [AllowAnonymous]
        public IActionResult ListLegacyConnectors() => Ok(OmniWorkEngineHelper.GetBuiltInLegacyConnectors());

        [HttpPost("legacy/intake")]
        [AllowAnonymous]
        public async Task<IActionResult> IngestLegacy([FromBody] LegacyIntakeRequest req, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(req.ConnectorCode) || req.Records == null || req.Records.Count == 0)
                return BadRequest(new { message = "ConnectorCode and Records are required." });

            var actor = User.Identity?.Name ?? "Legacy Bridge";
            var res = await _omniWork.IngestLegacyRecordsAsync(_tenant.CurrentTenantId, req.ConnectorCode, req.Records, actor, ct);
            return Ok(res);
        }

        [HttpGet("items/export-csv")]
        [AllowAnonymous]
        public async Task<IActionResult> ExportItemsCsv([FromQuery] bool includeItIsms = false, CancellationToken ct = default)
        {
            await _omniWork.EnsureTablesAsync(ct);
            bool canViewIt = IsCallerItOrCiso() || includeItIsms;
            var items = await _db.OrgWorkItems.AsNoTracking()
                .Where(w => w.TenantId == _tenant.CurrentTenantId)
                .OrderByDescending(w => w.CreatedAt)
                .ToListAsync(ct);

            var visible = items.Where(w => OmniWorkEngineHelper.CanCallerViewWorkItem(w, canViewIt)).ToList();
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("ItemCode,SourceOrigin,Department,OrgTier,VisibilityScope,Status,SlaState,ProgressPercent,AssigneeName,Title");
            foreach (var it in visible)
            {
                string safeTitle = (it.Title ?? string.Empty).Replace("\"", "\"\"");
                sb.AppendLine($"\"{it.ItemCode}\",\"{it.SourceOrigin}\",\"{it.Department}\",\"{it.OrgTier}\",\"{it.VisibilityScope}\",\"{it.Status}\",\"{it.SlaState}\",{it.ProgressPercent},\"{it.AssigneeName}\",\"{safeTitle}\"");
            }

            var bytes = System.Text.Encoding.UTF8.GetPreamble().Concat(System.Text.Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
            return File(bytes, "text/csv; charset=utf-8", $"OmniWork_Export_{DateTime.UtcNow:yyyyMMdd}.csv");
        }

        [HttpGet("iot/sensors")]
        [AllowAnonymous]
        public async Task<IActionResult> ListIoTSensors(CancellationToken ct)
        {
            var list = await _omniWork.ListIoTSensorsAsync(_tenant.CurrentTenantId, ct);
            return Ok(list);
        }

        [HttpPost("iot/sensors")]
        [AllowAnonymous]
        public async Task<IActionResult> SaveIoTSensor([FromBody] SaveIoTSensorRequest req, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(req.SensorName)) return BadRequest(new { message = "SensorName is required." });
            var saved = await _omniWork.SaveIoTSensorAsync(_tenant.CurrentTenantId, new IoTSensorEndpoint
            {
                SensorCode = req.SensorCode ?? string.Empty,
                SensorName = req.SensorName.Trim(),
                SensorCategory = req.SensorCategory ?? "TEMPERATURE_HUMIDITY",
                LocationLabel = req.LocationLabel ?? string.Empty,
                OrgTier = req.OrgTier ?? "ORG",
                TargetWorkDomain = req.TargetWorkDomain ?? "IT_ISMS",
                VisibilityScope = req.VisibilityScope ?? "IT_ISMS_ONLY",
                GeoLat = req.GeoLat,
                GeoLng = req.GeoLng,
                GeofenceRadiusMeters = req.GeofenceRadiusMeters ?? 100.0,
                ThresholdRulesJson = JsonSerializer.Serialize(req.Thresholds ?? new Dictionary<string, double>())
            }, ct);
            return Ok(saved);
        }

        [HttpPost("iot/telemetry")]
        [AllowAnonymous]
        [OmniWorkPublicEndpoint]
        public async Task<IActionResult> IngestIoTTelemetry([FromBody] IoTTelemetryRequest req, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(req.SensorCode)) return BadRequest(new { message = "SensorCode is required." });
            var (eval, created) = await _omniWork.IngestIoTTelemetryAsync(
                _tenant.CurrentTenantId,
                req.SensorCode,
                req.Metrics ?? new(),
                req.BinaryAlertFlag,
                req.SnapshotUrl,
                ct);
            return Ok(new { evaluation = eval, triggeredWorkItem = created });
        }

        [HttpPost("geo/verify")]
        [AllowAnonymous]
        public IActionResult VerifyGeofence([FromBody] GeofenceVerifyRequest req)
        {
            var res = OmniWorkEngineHelper.EvaluateGeofence(req.UserLat, req.UserLng, req.SiteLat, req.SiteLng, req.RadiusMeters ?? 100.0);
            return Ok(res);
        }

        [HttpGet("packs")]
        [AllowAnonymous]
        public IActionResult ListIndustryPacks() => Ok(OmniWorkEngineHelper.GetBuiltInIndustryDomainPacks());

        [HttpPost("packs/{packCode}/install")]
        [AllowAnonymous]
        public async Task<IActionResult> InstallIndustryPack(string packCode, CancellationToken ct)
        {
            var (domainsAdded, templatesAdded) = await _omniWork.InstallIndustryPackAsync(_tenant.CurrentTenantId, packCode, ct);
            return Ok(new { packCode, domainsAdded, templatesAdded });
        }

        [HttpGet("resources")]
        [AllowAnonymous]
        public async Task<IActionResult> ListResources([FromQuery] string? resourceType, CancellationToken ct)
        {
            var list = await _omniWork.ListResourcesAsync(_tenant.CurrentTenantId, resourceType, ct);
            return Ok(list);
        }

        [HttpPost("resources")]
        [AllowAnonymous]
        public async Task<IActionResult> SaveResource([FromBody] SaveResourceRequest req, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(req.Name)) return BadRequest(new { message = "Name is required." });
            var saved = await _omniWork.SaveResourceAsync(_tenant.CurrentTenantId, new OmniResourceItem
            {
                ResourceCode = req.ResourceCode ?? string.Empty,
                Name = req.Name.Trim(),
                ResourceType = req.ResourceType ?? "SKU_STOCK",
                Unit = req.Unit ?? "Cái",
                QuantityOnHand = req.QuantityOnHand,
                MinSafetyStock = req.MinSafetyStock ?? 5,
                LocationLabel = req.LocationLabel ?? string.Empty
            }, ct);
            return Ok(saved);
        }

        [HttpPost("resources/{id:guid}/adjust")]
        [AllowAnonymous]
        public async Task<IActionResult> AdjustResource(Guid id, [FromBody] AdjustResourceRequest req, CancellationToken ct)
        {
            var (item, err, restock) = await _omniWork.AdjustResourceAsync(_tenant.CurrentTenantId, id, req.DeltaQty, req.NewStatus, ct);
            if (item == null) return BadRequest(new { message = err });
            return Ok(new { item, restockWorkItem = restock });
        }

        [HttpPost("route/optimize")]
        [AllowAnonymous]
        public IActionResult OptimizeRoute([FromBody] OptimizeRouteRequest req)
        {
            var res = OmniWorkEngineHelper.OptimizeNearestNeighborRoute(req.StartLat, req.StartLng, req.Stops ?? new());
            return Ok(res);
        }

        [HttpGet("governance")]
        [AllowAnonymous]
        public async Task<IActionResult> ListGovernanceCases(CancellationToken ct) =>
            Ok(await _omniWork.ListGovernanceCasesAsync(_tenant.CurrentTenantId, ct));

        [HttpPost("governance")]
        [AllowAnonymous]
        public async Task<IActionResult> CreateGovernanceCase([FromBody] CreateGovernanceCaseRequest req, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(req.Title) || string.IsNullOrWhiteSpace(req.MakerUserId))
                return BadRequest(new { message = "Title and MakerUserId are required." });
            var created = await _omniWork.CreateGovernanceCaseAsync(
                _tenant.CurrentTenantId,
                req.Title,
                req.ApprovalMode ?? "MAKER_CHECKER_PUBLISHER",
                req.MakerUserId,
                req.TotalEligibleWeight ?? 100.0,
                req.ThresholdPercent ?? 50.0,
                req.StrictGreaterThan ?? true,
                ct);
            return Ok(created);
        }

        [HttpPost("governance/{id:guid}/stage")]
        [AllowAnonymous]
        public async Task<IActionResult> TransitionGovernanceStage(Guid id, [FromBody] GovernanceStageRequest req, CancellationToken ct)
        {
            var verifiedActor = ResolveVerifiedActorId(req.ActorId, "Anonymous");
            var (updated, err) = await _omniWork.TransitionGovernanceStageAsync(_tenant.CurrentTenantId, id, verifiedActor, req.Action, ct);
            return updated == null ? BadRequest(new { message = err }) : Ok(updated);
        }

        [HttpPost("governance/{id:guid}/vote")]
        [AllowAnonymous]
        public async Task<IActionResult> VoteGovernance(Guid id, [FromBody] GovernanceVoteRequest req, CancellationToken ct)
        {
            var (updated, summary, err) = await _omniWork.CastGovernanceVoteAsync(
                _tenant.CurrentTenantId,
                id,
                new GovernanceVoteRecord(req.VoterId, req.VoterName, req.Weight, req.Decision, req.Comment ?? string.Empty, DateTimeOffset.UtcNow),
                ct);
            return updated == null ? BadRequest(new { message = err }) : Ok(new { governanceCase = updated, summary });
        }

        [HttpPost("governance/check-crudapie")]
        [AllowAnonymous]
        public IActionResult CheckCrudapie([FromBody] CheckCrudapieRequest req, [FromServices] ICrudapAccessControlService crudap)
        {
            var caller = new Aegis.Domain.Security.CallerSecurityContext
            {
                UserId = "preview-user",
                Role = req.Role,
                RoleWeight = req.RoleWeight,
                TenantId = _tenant.CurrentTenantId,
                IsAuthenticated = true
            };
            var policy = new Aegis.Domain.Security.ResourceAccessPolicy
            {
                TenantId = _tenant.CurrentTenantId,
                IsApprovedLocked = req.IsApprovedLocked,
                MemberPermissions = string.IsNullOrWhiteSpace(req.MemberAclFlags)
                    ? new()
                    : new() { [$"role:{req.Role}"] = req.MemberAclFlags }
            };
            var effective = crudap.ResolveEffectivePermissions(caller, policy);
            var required = crudap.ParsePermissions(req.RequiredFlag);
            return Ok(new
            {
                effectiveFlags = crudap.FormatPermissions(effective),
                allowed = (effective & required) == required
            });
        }

        [HttpGet("permissions/policies")]
        [AllowAnonymous]
        public async Task<IActionResult> ListPermissionPolicies(CancellationToken ct) =>
            Ok(await _omniWork.ListPermissionPoliciesAsync(_tenant.CurrentTenantId, ct));

        [HttpPost("permissions/policies")]
        [AllowAnonymous]
        public async Task<IActionResult> SavePermissionPolicy([FromBody] SaveHierarchicalPolicyRequest req, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(req.PolicyCode) || string.IsNullOrWhiteSpace(req.DisplayName))
                return BadRequest(new { message = "PolicyCode and DisplayName are required." });
            var saved = await _omniWork.SavePermissionPolicyAsync(_tenant.CurrentTenantId, new HierarchicalPermissionPolicy
            {
                PolicyCode = req.PolicyCode,
                DisplayName = req.DisplayName.Trim(),
                TargetScope = req.TargetScope ?? "DOMAIN",
                TargetCode = req.TargetCode ?? req.PolicyCode,
                ParentPolicyCode = req.ParentPolicyCode ?? "TENANT_ROOT",
                OrgTierScope = req.OrgTierScope ?? "ALL",
                RoleCrudapieMapJson = JsonSerializer.Serialize(req.RoleCrudapieMap ?? new()),
                InheritFromParent = req.InheritFromParent ?? true,
                IsApprovedLocked = req.IsApprovedLocked ?? false,
                IsActive = true
            }, ct);
            return Ok(saved);
        }

        [HttpPost("permissions/policies/seed-defaults")]
        [AllowAnonymous]
        public async Task<IActionResult> SeedPermissionPolicies(CancellationToken ct)
        {
            int added = await _omniWork.SeedDefaultPermissionPoliciesAsync(_tenant.CurrentTenantId, ct);
            return Ok(new { addedCount = added });
        }

        [HttpPost("permissions/resolve")]
        [AllowAnonymous]
        public async Task<IActionResult> ResolvePermissionPolicy([FromBody] ResolveHierarchicalPolicyRequest req, CancellationToken ct)
        {
            var all = await _omniWork.ListPermissionPoliciesAsync(_tenant.CurrentTenantId, ct);
            var res = OmniWorkEngineHelper.ResolveHierarchicalCrudapie(
                all,
                req.TargetCode,
                req.CallerRole,
                req.CallerUserId ?? string.Empty,
                req.CallerOrgTier ?? "ORG",
                req.ForceApprovedLocked);
            return Ok(res);
        }
    }
}
