using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Aegis.Domain.Entities;

namespace Aegis.Infrastructure.Services
{
    public record SlaEvaluationResult(
        string SlaState,
        double ElapsedPercent,
        bool NewlyWarned75,
        bool NewlyEscalated100);

    public record ChecklistStepItem(string Title, bool Done, string? Note = null);

    public record ChainVerificationResult(bool IsValid, int VerifiedCount, string? BrokenAtLogId, string Message);

    public record WorkDomainDefinition(string Code, string Name, string DefaultScope, string Description);

    public record ProactiveRecommendation(
        string Id,
        string Category, // CADENCE_ESCALATE, WORKLOAD_REBALANCE, SOP_SLA_IMPROVEMENT, PREVENTIVE_MAINTENANCE
        string Severity, // HIGH, MEDIUM, LOW
        string Title,
        string Rationale,
        string SuggestedAction,
        Guid? TargetTemplateId = null,
        string? SuggestedCadence = null);

    public record M2MGuardResult(bool Allowed, bool InjectionFlagged, string Reason);

    public record CausalDagNode(
        string NodeId,
        string Title,
        string ExecutorType, // HUMAN, AI_AGENT, ROBOT_EMBODIED, AI_QA_AUDITOR
        List<string> DependsOn,
        double DurationHours,
        double EstimatedCost,
        string Status = "PENDING", // PENDING, READY, COMPLETED, FAILED
        double QaScore = 100.0,
        string EvidenceNote = "");

    public record TargetOutcomeSpec(double MinQualityScore, double MaxSlaHours, double BudgetCost, double MinCsat);

    public record DagScheduleSummary(
        double CriticalPathHours,
        double SequentialSumHours,
        double ParallelSpeedupPercent,
        List<string> ReadyNodeIds,
        bool HasCycle);

    public record OutcomeEvaluationResult(double OutcomeScore, bool Passed, string Summary);

    public record LegacyConnectorDefinition(
        string ConnectorCode,
        string Name,
        string SourceSystemType, // LEGACY_CRM, LEGACY_ACCOUNTING, LEGACY_PAYMENT, LEGACY_ASSET, LEGACY_BPM
        string TargetWorkDomain,
        int DefaultSlaHours,
        string DefaultPriority);

    public record GeofenceVerificationResult(bool WithinGeofence, double DistanceMeters, string MapUrl, string Message);

    public record SensorTelemetryEvaluation(bool IsAnomaly, string Severity, string AlertTitle, string AlertDetail);

    public record IndustryPackTemplateSpec(string TemplateCode, string Name, string DomainCode, string Cadence, int SlaHours, string Priority);

    public record IndustryDomainPack(
        string PackCode,
        string IndustryName,
        string Description,
        List<WorkDomainDefinition> Domains,
        List<IndustryPackTemplateSpec> Templates);

    public record RouteStopInput(string StopId, string Label, double Lat, double Lng);
    public record OptimizedRouteResult(List<RouteStopInput> OrderedStops, double TotalDistanceMeters);
    public record InventoryEvalResult(bool Allowed, double NewQuantity, bool LowStockAlert, string Status);

    public record GovernanceVoteRecord(string VoterId, string VoterName, double Weight, string Decision, string Comment, DateTimeOffset VotedAt);
    public record StageTransitionResult(bool Allowed, string NextStage, string Error);
    public record QuorumVoteSummary(double ApproveWeight, double RejectWeight, double ApprovePercent, bool Passed);
    public record HierarchicalCrudapieResult(string EffectiveFlags, List<string> AppliedPolicyChain, string Reason);

    /// <summary>
    /// Pure, deterministic domain logic for OmniWork OS v2.0:
    /// - Pause-Aware 75% / 100% SLA Clock Evaluation
    /// - 8-Cadence Periodic Scheduler Calculation
    /// - IT_ISMS_ONLY Security Isolation Guard
    /// - SHA-256 Cryptographic Hash Chain (PrevSeal -> AuditSeal)
    /// - Checklist Progress &amp; Least-Loaded Routing
    /// </summary>
    public static class OmniWorkEngineHelper
    {
        public static SlaEvaluationResult EvaluateSla(
            DateTimeOffset createdAt,
            DateTimeOffset dueAt,
            string status,
            DateTimeOffset? alreadyWarned75At,
            DateTimeOffset? alreadyEscalated100At,
            DateTimeOffset now)
        {
            var normalizedStatus = (status ?? "OPEN").Trim().ToUpperInvariant();
            if (normalizedStatus is "RESOLVED" or "CLOSED")
            {
                return new SlaEvaluationResult("MET", 100.0, false, false);
            }

            if (normalizedStatus == "BLOCKED")
            {
                return new SlaEvaluationResult("PAUSED", 0.0, false, false);
            }

            var totalSpan = (dueAt - createdAt).TotalSeconds;
            if (totalSpan <= 0)
            {
                bool esc = alreadyEscalated100At == null;
                return new SlaEvaluationResult("BREACHED_100", 100.0, false, esc);
            }

            var elapsed = (now - createdAt).TotalSeconds;
            var pct = Math.Max(0.0, Math.Round((elapsed / totalSpan) * 100.0, 2));

            if (pct >= 100.0)
            {
                return new SlaEvaluationResult(
                    "BREACHED_100",
                    pct,
                    alreadyWarned75At == null,
                    alreadyEscalated100At == null);
            }

            if (pct >= 75.0)
            {
                return new SlaEvaluationResult(
                    "WARNING_75",
                    pct,
                    alreadyWarned75At == null,
                    false);
            }

            return new SlaEvaluationResult("ON_TRACK", pct, false, false);
        }

        public static void ApplySlaPauseOnTransition(OrgWorkItem item, string previousStatus, string nextStatus, DateTimeOffset now)
        {
            var prev = (previousStatus ?? "OPEN").Trim().ToUpperInvariant();
            var next = (nextStatus ?? "OPEN").Trim().ToUpperInvariant();

            if (next == "BLOCKED" && prev != "BLOCKED")
            {
                item.SlaPausedAt = now;
                item.SlaState = "PAUSED";
            }
            else if (prev == "BLOCKED" && next != "BLOCKED" && item.SlaPausedAt.HasValue)
            {
                var pausedMins = Math.Max(0, (int)Math.Round((now - item.SlaPausedAt.Value).TotalMinutes));
                item.PausedMinutes += pausedMins;
                item.DueAt = item.DueAt.AddMinutes(pausedMins);
                item.SlaPausedAt = null;
            }
        }

        public static DateTimeOffset? ComputeNextRunAt(string cadence, DateTimeOffset fromUtc)
        {
            return (cadence ?? string.Empty).Trim().ToUpperInvariant() switch
            {
                "DAILY" => fromUtc.AddDays(1),
                "WEEKLY" => fromUtc.AddDays(7),
                "BIWEEKLY" => fromUtc.AddDays(15),
                "MONTHLY" => fromUtc.AddMonths(1),
                "QUARTERLY" => fromUtc.AddMonths(3),
                "SEMI_ANNUAL" => fromUtc.AddMonths(6),
                "ANNUAL" => fromUtc.AddYears(1),
                _ => null
            };
        }

        public static bool CanCallerViewWorkItem(OrgWorkItem item, bool isItOrCiso)
        {
            if (string.Equals(item.VisibilityScope, "IT_ISMS_ONLY", StringComparison.OrdinalIgnoreCase))
            {
                return isItOrCiso;
            }
            return true;
        }

        public static string ComputeAuditSeal(Guid tenantId, Guid workItemId, string actionType, string actorName, DateTimeOffset createdAt, string prevSeal = "GENESIS")
        {
            var normalizedPrev = string.IsNullOrWhiteSpace(prevSeal) ? "GENESIS" : prevSeal.Trim();
            var raw = $"{normalizedPrev}|{tenantId:N}|{workItemId:N}|{actionType}|{actorName}|{createdAt.ToUnixTimeMilliseconds()}";
            var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(raw));
            return Convert.ToHexString(bytes).ToLowerInvariant();
        }

        public static ChainVerificationResult VerifyAuditChain(IEnumerable<WorkItemLog> chronologicalLogs)
        {
            var logs = chronologicalLogs.OrderBy(l => l.CreatedAt).ToList();
            if (logs.Count == 0)
            {
                return new ChainVerificationResult(true, 0, null, "Chưa có log phát sinh.");
            }

            string expectedPrev = "GENESIS";
            foreach (var log in logs)
            {
                var actualPrev = string.IsNullOrWhiteSpace(log.PrevSeal) ? "GENESIS" : log.PrevSeal.Trim();
                if (!string.Equals(actualPrev, expectedPrev, StringComparison.OrdinalIgnoreCase))
                {
                    return new ChainVerificationResult(false, logs.IndexOf(log), log.Id.ToString(), $"Đứt gãy PrevSeal tại log {log.ActionType}.");
                }

                var recomputed = ComputeAuditSeal(log.TenantId, log.WorkItemId, log.ActionType, log.ActorName, log.CreatedAt, actualPrev);
                if (!string.Equals(recomputed, log.AuditSeal, StringComparison.OrdinalIgnoreCase))
                {
                    return new ChainVerificationResult(false, logs.IndexOf(log), log.Id.ToString(), $"Sai lệch SHA-256 AuditSeal tại log {log.ActionType}.");
                }

                expectedPrev = log.AuditSeal;
            }

            return new ChainVerificationResult(true, logs.Count, null, $"Chuỗi mật mã {logs.Count} log toàn vẹn 100%.");
        }

        public static int ComputeChecklistProgress(IEnumerable<ChecklistStepItem> steps)
        {
            var list = steps.ToList();
            if (list.Count == 0) return 0;
            int done = list.Count(s => s.Done);
            return (int)Math.Round((done / (double)list.Count) * 100.0);
        }

        public static string PickLeastLoadedAssignee(IEnumerable<string> candidatePool, IEnumerable<OrgWorkItem> openDepartmentItems)
        {
            var pool = candidatePool.Where(c => !string.IsNullOrWhiteSpace(c)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (pool.Count == 0) return string.Empty;

            var counts = pool.ToDictionary(c => c, _ => 0, StringComparer.OrdinalIgnoreCase);
            foreach (var item in openDepartmentItems)
            {
                if (!string.IsNullOrWhiteSpace(item.AssigneeName) && counts.ContainsKey(item.AssigneeName))
                {
                    counts[item.AssigneeName]++;
                }
            }

            return counts.OrderBy(kv => kv.Value).ThenBy(kv => kv.Key).First().Key;
        }

        public static IReadOnlyList<WorkDomainDefinition> GetBuiltInWorkDomains() => new[]
        {
            new WorkDomainDefinition("HR_PERSONNEL", "Quản lý Nhân sự", "TENANT_SHARED", "Tuyển dụng, chấm công, đào tạo, đánh giá KPI nhân sự"),
            new WorkDomainDefinition("ORG_STRUCTURE", "Quản lý Bộ máy & Tổ chức", "TENANT_SHARED", "Cơ cấu chi nhánh ORG→TranOffice, bổ nhiệm, phân quyền"),
            new WorkDomainDefinition("ASSET_FACILITY", "Quản lý Tài sản & Cơ sở vật chất", "TENANT_SHARED", "Kiểm kê, bảo trì, điều chuyển, thanh lý tài sản"),
            new WorkDomainDefinition("SOP_PROCESS", "Quản lý Quy trình & SOP", "TENANT_SHARED", "Ban hành, rà soát quy trình nghiệp vụ & chuẩn ISO"),
            new WorkDomainDefinition("SERVICE_OPS", "Quản lý Dịch vụ & Vận hành", "TENANT_SHARED", "Vận hành dịch vụ quầy, SLA nội bộ, đối tác"),
            new WorkDomainDefinition("CUSTOMER_CRM", "Quản lý Khách hàng & CSKH", "TENANT_SHARED", "Tiếp nhận QR, giải quyết khiếu nại, đo CSAT"),
            new WorkDomainDefinition("FINANCE_ACCOUNTING", "Tài chính & Kế toán", "TENANT_SHARED", "Đối soát sổ phụ, khóa sổ, ngân sách, thanh toán"),
            new WorkDomainDefinition("CREDIT_RISK", "Tín dụng & Quản trị Rủi ro", "TENANT_SHARED", "Thẩm định hồ sơ, tài sản bảo đảm, kiểm soát rủi ro"),
            new WorkDomainDefinition("LEGAL_COMPLIANCE", "Pháp chế & Tuân thủ", "TENANT_SHARED", "Hợp đồng, văn bản pháp quy, thanh tra kiểm toán"),
            new WorkDomainDefinition("IT_ISMS", "CNTT & An toàn Thông tin", "IT_ISMS_ONLY", "Hạ tầng phòng máy, AD-06, ITSM & ISO 27001 (Cô lập)")
        };

        public static string? SuggestTighterCadence(string currentCadence) => (currentCadence ?? string.Empty).Trim().ToUpperInvariant() switch
        {
            "ANNUAL" => "SEMI_ANNUAL",
            "SEMI_ANNUAL" => "QUARTERLY",
            "QUARTERLY" => "MONTHLY",
            "MONTHLY" => "BIWEEKLY",
            "BIWEEKLY" => "WEEKLY",
            "WEEKLY" => "DAILY",
            _ => null
        };

        public static List<ProactiveRecommendation> GenerateProactiveRecommendations(
            IEnumerable<OrgWorkItem> items,
            IEnumerable<WorkflowTemplate> templates)
        {
            var allItems = items.ToList();
            var allTemplates = templates.ToList();
            var recs = new List<ProactiveRecommendation>();

            // 1. Cadence Escalation: domains/templates with >=2 SLA breaches or high/critical open issues
            foreach (var tpl in allTemplates.Where(t => t.IsActive))
            {
                var tighter = SuggestTighterCadence(tpl.Cadence);
                if (tighter == null) continue;

                var relatedIssues = allItems.Where(w =>
                    string.Equals(w.Department, tpl.Department, StringComparison.OrdinalIgnoreCase) &&
                    (w.SlaState == "BREACHED_100" || w.Priority is "HIGH" or "CRITICAL")).ToList();

                if (relatedIssues.Count >= 2)
                {
                    recs.Add(new ProactiveRecommendation(
                        $"ADV-CAD-{tpl.TemplateCode}",
                        "CADENCE_ESCALATE",
                        "HIGH",
                        $"Đề xuất tăng tần suất kiểm tra [{tpl.Name}] ({tpl.Cadence} → {tighter})",
                        $"Phát hiện {relatedIssues.Count} đầu việc trễ SLA hoặc mức độ Cao/Khẩn cấp tại mảng {tpl.Department}.",
                        $"Chuyển chu kỳ từ {tpl.Cadence} sang {tighter} để phát hiện sớm rủi ro.",
                        tpl.Id,
                        tighter));
                }
            }

            // 2. Workload Rebalancing
            var openByAssignee = allItems
                .Where(w => w.Status is not ("RESOLVED" or "CLOSED") && !string.IsNullOrWhiteSpace(w.AssigneeName))
                .GroupBy(w => w.AssigneeName)
                .Select(g => new { Assignee = g.Key, Count = g.Count() })
                .OrderByDescending(x => x.Count)
                .ToList();

            if (openByAssignee.Count >= 2)
            {
                var top = openByAssignee.First();
                var avg = openByAssignee.Average(x => x.Count);
                if (top.Count >= 3 && top.Count >= avg * 1.5)
                {
                    recs.Add(new ProactiveRecommendation(
                        $"ADV-LOAD-{top.Assignee}",
                        "WORKLOAD_REBALANCE",
                        "MEDIUM",
                        $"Quá tải xử lý tại [{top.Assignee}] ({top.Count} việc đang mở)",
                        $"Số việc đang mở cao hơn {Math.Round(top.Count / Math.Max(1, avg), 1)}x mức trung bình ({Math.Round(avg, 1)}).",
                        $"Tái phân bổ bớt đầu việc mới sang nhân sự có tải thấp hơn ({openByAssignee.Last().Assignee})."));
                }
            }

            // 3. SOP / CSAT Improvement
            foreach (var deptGroup in allItems.GroupBy(w => w.Department))
            {
                var rated = deptGroup.Where(w => w.CsatScore.HasValue).ToList();
                if (rated.Count > 0 && rated.Average(w => w.CsatScore!.Value) < 3.5)
                {
                    recs.Add(new ProactiveRecommendation(
                        $"ADV-CSAT-{deptGroup.Key}",
                        "SOP_SLA_IMPROVEMENT",
                        "HIGH",
                        $"Chất lượng dịch vụ mảng [{deptGroup.Key}] dưới ngưỡng (CSAT < 3.5/5)",
                        $"Điểm hài lòng trung bình đạt {Math.Round(rated.Average(w => w.CsatScore!.Value), 2)}/5 qua {rated.Count} lượt.",
                        "Rà soát lại SOP xử lý, bổ sung Checklist chuẩn và rút ngắn thời gian phản hồi ban đầu."));
                }
            }

            // 4. Preventive Maintenance for repeated incidents on same SourceRefId
            var repeatedRefs = allItems
                .Where(w => !string.IsNullOrWhiteSpace(w.SourceRefId) && w.SourceOrigin is "ITSM" or "CSKH")
                .GroupBy(w => w.SourceRefId)
                .Where(g => g.Count() >= 2);

            foreach (var g in repeatedRefs)
            {
                recs.Add(new ProactiveRecommendation(
                    $"ADV-PREV-{g.Key}",
                    "PREVENTIVE_MAINTENANCE",
                    "MEDIUM",
                    $"Phát sinh lặp lại ({g.Count()} lần) trên đối tượng [{g.Key}]",
                    "Sự cố/yêu cầu lặp lại nhiều lần cho thấy nguyên nhân gốc chưa được xử lý triệt để.",
                    "Lập kế hoạch bảo trì phòng ngừa, nâng cấp cấu hình hoặc cập nhật quy trình hướng dẫn."));
            }

            return recs;
        }

        public static M2MGuardResult EvaluateM2MGuard(int currentHopCount, int maxHops, string? payloadText)
        {
            if (currentHopCount >= Math.Max(1, maxHops))
            {
                return new M2MGuardResult(false, false, $"Vượt quá giới hạn chuỗi M2M ({currentHopCount}/{maxHops} hops) — ngắt mạch chống vòng lặp vô hạn.");
            }

            var text = (payloadText ?? string.Empty).ToLowerInvariant();
            string[] injectionMarkers = { "ignore previous instructions", "system:", "<|im_start|>", "drop table", "rm -rf" };
            bool flagged = injectionMarkers.Any(m => text.Contains(m, StringComparison.Ordinal));
            if (flagged)
            {
                return new M2MGuardResult(true, true, "Phát hiện dấu hiệu Prompt Injection trong payload M2M — bắt buộc khóa HITL duyệt người thật.");
            }

            return new M2MGuardResult(true, false, "M2M Guard hợp lệ.");
        }

        public static bool EvaluateHitlRequirement(string executorActorType, string priority, double confidenceScore, double threshold, bool injectionFlagged)
        {
            if (injectionFlagged) return true;
            var exec = (executorActorType ?? string.Empty).Trim().ToUpperInvariant();
            if (exec is "AI_AGENT" or "ROBOT_EMBODIED")
            {
                if (string.Equals(priority, "CRITICAL", StringComparison.OrdinalIgnoreCase)) return true;
                if (confidenceScore < threshold) return true;
            }
            return false;
        }

        public static (bool IsValid, string Error) ValidateActorRegistration(WorkforceActor actor)
        {
            var type = (actor.ActorType ?? string.Empty).Trim().ToUpperInvariant();
            if (type is "AI_AGENT" or "ROBOT_EMBODIED" && string.IsNullOrWhiteSpace(actor.HumanSponsorId))
            {
                return (false, "AI_AGENT và ROBOT_EMBODIED bắt buộc phải gắn HumanSponsorId (Người chịu trách nhiệm giám hộ pháp lý).");
            }
            return (true, string.Empty);
        }

        public static DagScheduleSummary EvaluateCausalDag(List<CausalDagNode> nodes)
        {
            if (nodes.Count == 0) return new DagScheduleSummary(0, 0, 0, new(), false);

            var map = nodes.ToDictionary(n => n.NodeId, StringComparer.OrdinalIgnoreCase);
            var inDegree = nodes.ToDictionary(n => n.NodeId, _ => 0, StringComparer.OrdinalIgnoreCase);
            var adj = nodes.ToDictionary(n => n.NodeId, _ => new List<string>(), StringComparer.OrdinalIgnoreCase);

            foreach (var n in nodes)
            {
                foreach (var dep in n.DependsOn ?? new())
                {
                    if (map.ContainsKey(dep))
                    {
                        adj[dep].Add(n.NodeId);
                        inDegree[n.NodeId]++;
                    }
                }
            }

            var queue = new Queue<string>(inDegree.Where(kv => kv.Value == 0).Select(kv => kv.Key));
            var earliestFinish = nodes.ToDictionary(n => n.NodeId, n => n.DurationHours, StringComparer.OrdinalIgnoreCase);
            int visited = 0;

            while (queue.Count > 0)
            {
                var u = queue.Dequeue();
                visited++;
                foreach (var v in adj[u])
                {
                    earliestFinish[v] = Math.Max(earliestFinish[v], earliestFinish[u] + map[v].DurationHours);
                    inDegree[v]--;
                    if (inDegree[v] == 0) queue.Enqueue(v);
                }
            }

            bool hasCycle = visited < nodes.Count;
            double critical = hasCycle ? 0 : earliestFinish.Values.DefaultIfEmpty(0).Max();
            double seqSum = nodes.Sum(n => Math.Max(0, n.DurationHours));
            double speedup = seqSum <= 0 ? 0 : Math.Round(((seqSum - critical) / seqSum) * 100.0, 1);

            var ready = nodes
                .Where(n => n.Status is "PENDING" or "READY")
                .Where(n => (n.DependsOn ?? new()).All(d => map.TryGetValue(d, out var depNode) && depNode.Status == "COMPLETED"))
                .Select(n => n.NodeId)
                .ToList();

            return new DagScheduleSummary(Math.Round(critical, 2), Math.Round(seqSum, 2), speedup, ready, hasCycle);
        }

        public static (double AverageQaScore, bool Passed) RunAiQaAuditNode(IEnumerable<CausalDagNode> executionNodes, double minQualityThreshold)
        {
            var list = executionNodes.Where(n => !string.Equals(n.ExecutorType, "AI_QA_AUDITOR", StringComparison.OrdinalIgnoreCase)).ToList();
            if (list.Count == 0) return (100.0, true);
            double avg = Math.Round(list.Average(n => Math.Clamp(n.QaScore, 0, 100)), 1);
            bool allCompleted = list.All(n => n.Status == "COMPLETED");
            return (avg, allCompleted && avg >= minQualityThreshold);
        }

        public static OutcomeEvaluationResult EvaluateFinalOutcome(
            TargetOutcomeSpec target,
            double actualHours,
            double qaQualityScore,
            double actualCost,
            double csatScore = 5.0)
        {
            double slaComponent = actualHours <= target.MaxSlaHours ? 100.0 : Math.Max(0, 100.0 - ((actualHours - target.MaxSlaHours) / Math.Max(1, target.MaxSlaHours)) * 100.0);
            double qualityComponent = Math.Clamp(qaQualityScore, 0, 100);
            double csatComponent = Math.Clamp((csatScore / 5.0) * 100.0, 0, 100);
            double costComponent = target.BudgetCost <= 0 ? 100.0 : Math.Clamp((1.0 - Math.Max(0, actualCost - target.BudgetCost) / target.BudgetCost) * 100.0, 0, 100);

            double score = Math.Round(0.30 * slaComponent + 0.35 * qualityComponent + 0.20 * csatComponent + 0.15 * costComponent, 1);
            bool passed = qaQualityScore >= target.MinQualityScore && actualHours <= target.MaxSlaHours;
            string summary = passed
                ? $"Đạt chuẩn cam kết ({score}/100): Quality {qaQualityScore}% >= {target.MinQualityScore}%, CriticalPath {actualHours}h <= {target.MaxSlaHours}h."
                : $"Chưa đạt cam kết ({score}/100): Quality {qaQualityScore}% (Mục tiêu {target.MinQualityScore}%), Thời gian {actualHours}h (Mục tiêu {target.MaxSlaHours}h).";

            return new OutcomeEvaluationResult(score, passed, summary);
        }

        public static IReadOnlyList<LegacyConnectorDefinition> GetBuiltInLegacyConnectors() => new[]
        {
            new LegacyConnectorDefinition("CRM_OLD", "Hệ thống Quản lý Khách hàng Cũ", "LEGACY_CRM", "CUSTOMER_CRM", 8, "HIGH"),
            new LegacyConnectorDefinition("ACC_OLD", "Hệ thống Quản lý Kế toán Cũ", "LEGACY_ACCOUNTING", "FINANCE_ACCOUNTING", 24, "HIGH"),
            new LegacyConnectorDefinition("PAY_OLD", "Hệ thống Quản lý Thanh toán Cũ", "LEGACY_PAYMENT", "SERVICE_OPS", 4, "CRITICAL"),
            new LegacyConnectorDefinition("ASSET_OLD", "Hệ thống Quản lý Tài sản Cũ", "LEGACY_ASSET", "ASSET_FACILITY", 48, "MEDIUM"),
            new LegacyConnectorDefinition("BPM_OLD", "Hệ thống Quản lý Quy trình Cũ", "LEGACY_BPM", "SOP_PROCESS", 24, "MEDIUM")
        };

        public static string BuildLegacyIdempotencyKey(string connectorCode, string externalRecordId)
        {
            var c = (connectorCode ?? "LEGACY").Trim().ToUpperInvariant();
            var r = (externalRecordId ?? string.Empty).Trim();
            return $"{c}::{r}";
        }

        public static double ComputeHaversineDistanceMeters(double lat1, double lng1, double lat2, double lng2)
        {
            const double R = 6371000.0;
            double dLat = (lat2 - lat1) * Math.PI / 180.0;
            double dLng = (lng2 - lng1) * Math.PI / 180.0;
            double a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                       Math.Cos(lat1 * Math.PI / 180.0) * Math.Cos(lat2 * Math.PI / 180.0) *
                       Math.Sin(dLng / 2) * Math.Sin(dLng / 2);
            double c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
            return Math.Round(R * c, 1);
        }

        public static GeofenceVerificationResult EvaluateGeofence(double userLat, double userLng, double siteLat, double siteLng, double radiusMeters)
        {
            string mapUrl = $"https://www.openstreetmap.org/?mlat={userLat:F6}&mlon={userLng:F6}#map=18/{userLat:F6}/{userLng:F6}";
            if (Math.Abs(siteLat) < 0.0001 && Math.Abs(siteLng) < 0.0001)
            {
                return new GeofenceVerificationResult(true, 0, mapUrl, "Chưa cấu hình tọa độ gốc — ghi nhận GPS thực tế.");
            }

            double dist = ComputeHaversineDistanceMeters(userLat, userLng, siteLat, siteLng);
            double effectiveRadius = Math.Max(10.0, radiusMeters);
            bool within = dist <= effectiveRadius;
            string msg = within
                ? $"Xác thực ĐÚNG VỊ TRÍ (cách tâm {dist}m <= {effectiveRadius}m)."
                : $"CẢNH BÁO NGOÀI VÙNG VỊ TRÍ (cách tâm {dist}m > {effectiveRadius}m).";
            return new GeofenceVerificationResult(within, dist, mapUrl, msg);
        }

        public static SensorTelemetryEvaluation EvaluateSensorTelemetry(
            string sensorCategory,
            Dictionary<string, double> metrics,
            Dictionary<string, double> thresholds,
            bool binaryAlertFlag = false)
        {
            var cat = (sensorCategory ?? "CUSTOM_IOT").Trim().ToUpperInvariant();
            if (binaryAlertFlag)
            {
                return new SensorTelemetryEvaluation(
                    true,
                    "CRITICAL",
                    $"Cảnh báo An ninh / Sự cố từ [{cat}]",
                    "Cảm biến/Camera kích hoạt cờ cảnh báo tức thời (xâm nhập / mở cửa trái phép / mất nguồn).");
            }

            if (metrics.TryGetValue("temp", out double temp) && thresholds.TryGetValue("maxTemp", out double maxT) && temp > maxT)
            {
                return new SensorTelemetryEvaluation(true, "HIGH", $"Nhiệt độ vượt ngưỡng ({temp}°C > {maxT}°C)", $"Cảm biến {cat} ghi nhận nhiệt độ {temp}°C vượt ngưỡng {maxT}°C.");
            }

            if (metrics.TryGetValue("humidity", out double hum) && thresholds.TryGetValue("maxHumidity", out double maxH) && hum > maxH)
            {
                return new SensorTelemetryEvaluation(true, "HIGH", $"Độ ẩm vượt ngưỡng ({hum}% > {maxH}%)", $"Cảm biến {cat} ghi nhận độ ẩm {hum}% vượt ngưỡng {maxH}%.");
            }

            if (metrics.TryGetValue("doorOpenMinutes", out double doorMin) && thresholds.TryGetValue("maxDoorOpenMinutes", out double maxDoor) && doorMin > maxDoor)
            {
                return new SensorTelemetryEvaluation(true, "CRITICAL", $"Cửa phòng máy mở quá lâu ({doorMin} phút > {maxDoor} phút)", "Phát hiện cửa mở vượt thời gian cho phép.");
            }

            if (metrics.TryGetValue("peopleCount", out double ppl) && thresholds.TryGetValue("maxPeople", out double maxPpl) && ppl > maxPpl)
            {
                return new SensorTelemetryEvaluation(true, "MEDIUM", $"Lưu lượng vượt ngưỡng ({ppl} người > {maxPpl})", "Cần điều phối thêm nhân sự hỗ trợ quầy/khu vực.");
            }

            return new SensorTelemetryEvaluation(false, "LOW", "Bình thường", "Các chỉ số cảm biến nằm trong ngưỡng an toàn.");
        }

        public static IReadOnlyList<IndustryDomainPack> GetBuiltInIndustryDomainPacks() => new[]
        {
            new IndustryDomainPack(
                "FNB_HOSPITALITY",
                "Nhà hàng & Khách sạn (F&B / Hospitality)",
                "Quản lý bàn/phòng, buồng phòng, bếp, QR gọi món & bảo trì thiết bị lạnh.",
                new()
                {
                    new("FRONT_DESK", "Lễ tân & Đặt bàn/Phòng", "TENANT_SHARED", "Check-in/out, tiếp nhận yêu cầu khách qua QR"),
                    new("HOUSEKEEPING", "Buồng phòng & Vệ sinh", "TENANT_SHARED", "Dọn phòng, kiểm tra minibar, đồ vải"),
                    new("KITCHEN_OPS", "Vận hành Bếp & An toàn Thực phẩm", "TENANT_SHARED", "Kiểm soát nhiệt độ tủ đông, định lượng nguyên liệu")
                },
                new()
                {
                    new("FNB-HK-DAILY", "Kiểm tra & Dọn dẹp Phòng/Bàn Đầu ca", "HOUSEKEEPING", "DAILY", 2, "HIGH"),
                    new("FNB-KIT-DAILY", "Kiểm tra Nhiệt độ Kho lạnh & Vệ sinh Bếp", "KITCHEN_OPS", "DAILY", 1, "CRITICAL")
                }),
            new IndustryDomainPack(
                "RETAIL_SALES",
                "Quản lý Bán hàng (Retail / B2B Sales)",
                "Pipeline bán hàng, chăm sóc khách hàng, mã giới thiệu nội bộ & chốt đơn.",
                new()
                {
                    new("SALES_PIPELINE", "Quy trình Tư vấn & Chốt đơn", "TENANT_SHARED", "Theo dõi cơ hội, báo giá, hợp đồng"),
                    new("STORE_OPS", "Vận hành Cửa hàng / Điểm bán", "TENANT_SHARED", "Mở/đóng ca, trưng bày, đối soát doanh thu")
                },
                new()
                {
                    new("SLS-CA-DAILY", "Đối soát Doanh thu & Tồn quầy Cuối ngày", "STORE_OPS", "DAILY", 2, "HIGH"),
                    new("SLS-PIPE-WEEKLY", "Rà soát Cơ hội Bán hàng & Tái chăm sóc", "SALES_PIPELINE", "WEEKLY", 24, "MEDIUM")
                }),
            new IndustryDomainPack(
                "WMS_WAREHOUSE",
                "Quản lý Kho bãi (WMS & Cold Chain)",
                "Xuất nhập tồn SKU, cảnh báo tồn kho tối thiểu, cảm biến kho lạnh & xe nâng.",
                new()
                {
                    new("WAREHOUSE_INBOUND", "Nhập kho & Kiểm đếm", "TENANT_SHARED", "Kiểm tra chất lượng đầu vào, xếp vị trí"),
                    new("WAREHOUSE_COLD", "Giám sát Kho lạnh & An toàn", "TENANT_SHARED", "Theo dõi nhiệt/ẩm IoT 24/7")
                },
                new()
                {
                    new("WMS-INV-WEEKLY", "Kiểm kê Tồn kho & Hạn sử dụng SKU", "WAREHOUSE_INBOUND", "WEEKLY", 24, "HIGH"),
                    new("WMS-COLD-DAILY", "Kiểm tra Cảm biến Kho lạnh & Cửa kho", "WAREHOUSE_COLD", "DAILY", 1, "CRITICAL")
                }),
            new IndustryDomainPack(
                "LAST_MILE_DELIVERY",
                "Quản lý Giao hàng (Last-Mile Logistics)",
                "Điều phối shipper/đối tác, tối ưu lộ trình đa điểm & xác thực GPS giao hàng.",
                new()
                {
                    new("DISPATCH_DELIVERY", "Điều phối Giao nhận", "TENANT_SHARED", "Phân tuyến, giao hàng, chụp ảnh chứng từ"),
                    new("COD_SETTLEMENT", "Đối soát Thu hộ (COD)", "TENANT_SHARED", "Đối soát tiền thu hộ cuối ngày")
                },
                new()
                {
                    new("DEL-COD-DAILY", "Đối soát Tiền thu hộ COD Shipper", "COD_SETTLEMENT", "DAILY", 4, "HIGH")
                }),
            new IndustryDomainPack(
                "REPAIR_WORKSHOP",
                "Dịch vụ Sửa chữa & Bảo hành",
                "Tiếp nhận thiết bị, chờ linh kiện (SLA Pause), AI kiểm tra chất lượng & trả máy.",
                new()
                {
                    new("REPAIR_INTAKE", "Tiếp nhận & Chẩn đoán Lỗi", "TENANT_SHARED", "Ghi nhận tình trạng ban đầu, báo giá"),
                    new("QA_HANDOVER", "Kiểm thử & Bàn giao Bảo hành", "TENANT_SHARED", "Kiểm tra ảnh trước/sau & CSAT")
                },
                new()
                {
                    new("REP-TOOL-WEEKLY", "Bảo dưỡng Dụng cụ & Kho Linh kiện", "REPAIR_INTAKE", "WEEKLY", 24, "MEDIUM")
                }),
            new IndustryDomainPack(
                "HOME_FIELD_SERVICE",
                "Dịch vụ Tại nhà (Home & Field Service)",
                "Đặt lịch QR tại nhà, tối ưu tuyến kỹ thuật viên, check-in GPS & đánh giá CSAT.",
                new()
                {
                    new("FIELD_DISPATCH", "Điều phối Kỹ thuật viên Tại nhà", "TENANT_SHARED", "Phân công theo tải & vị trí GPS"),
                    new("HOME_MAINTENANCE", "Chăm sóc & Bảo trì Định kỳ Tại nhà", "TENANT_SHARED", "Nhắc lịch bảo dưỡng định kỳ cho khách")
                },
                new()
                {
                    new("HOM-FOLLOW-MONTHLY", "Nhắc lịch Bảo dưỡng Định kỳ Khách hàng", "HOME_MAINTENANCE", "MONTHLY", 48, "MEDIUM")
                })
        };

        public static OptimizedRouteResult OptimizeNearestNeighborRoute(double startLat, double startLng, IEnumerable<RouteStopInput> stops)
        {
            var remaining = stops.ToList();
            var ordered = new List<RouteStopInput>();
            double curLat = startLat, curLng = startLng, totalDist = 0;

            while (remaining.Count > 0)
            {
                int bestIdx = 0;
                double bestDist = double.MaxValue;
                for (int i = 0; i < remaining.Count; i++)
                {
                    double d = ComputeHaversineDistanceMeters(curLat, curLng, remaining[i].Lat, remaining[i].Lng);
                    if (d < bestDist)
                    {
                        bestDist = d;
                        bestIdx = i;
                    }
                }

                var next = remaining[bestIdx];
                ordered.Add(next);
                totalDist += bestDist;
                curLat = next.Lat;
                curLng = next.Lng;
                remaining.RemoveAt(bestIdx);
            }

            return new OptimizedRouteResult(ordered, Math.Round(totalDist, 1));
        }

        public static InventoryEvalResult EvaluateInventoryMovement(double currentQty, double deltaQty, double minSafetyStock)
        {
            double next = Math.Round(currentQty + deltaQty, 3);
            if (next < 0)
            {
                return new InventoryEvalResult(false, currentQty, currentQty <= minSafetyStock, currentQty <= minSafetyStock ? "LOW_STOCK" : "AVAILABLE");
            }
            bool low = next <= minSafetyStock;
            return new InventoryEvalResult(true, next, low, low ? "LOW_STOCK" : "AVAILABLE");
        }

        public static StageTransitionResult EvaluateGovernanceStageAction(GovernanceApprovalCase c, string actorId, string action)
        {
            var act = (action ?? string.Empty).Trim().ToUpperInvariant();
            var actor = (actorId ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(actor)) return new StageTransitionResult(false, c.CurrentStage, "Thiếu định danh người thực hiện.");

            return (c.CurrentStage, act) switch
            {
                ("MAKER_DRAFT", "SUBMIT") when string.Equals(actor, c.MakerUserId, StringComparison.OrdinalIgnoreCase)
                    => new StageTransitionResult(true, "CHECKER_REVIEW", string.Empty),
                ("MAKER_DRAFT", "SUBMIT")
                    => new StageTransitionResult(false, c.CurrentStage, "Chỉ người lập lệnh (Maker) mới được trình kiểm soát."),

                ("CHECKER_REVIEW", "CHECKER_APPROVE") when !string.Equals(actor, c.MakerUserId, StringComparison.OrdinalIgnoreCase)
                    => new StageTransitionResult(true, c.ApprovalMode == "DUAL_ADMIN" ? "EXECUTED_LOCKED" : "PUBLISHER_REVIEW", string.Empty),
                ("CHECKER_REVIEW", "CHECKER_APPROVE")
                    => new StageTransitionResult(false, c.CurrentStage, "Vi phạm SoD: Người kiểm duyệt (Checker/Admin 2) phải khác người lập (Maker/Admin 1)."),

                ("CHECKER_REVIEW", "CHECKER_REJECT") when !string.Equals(actor, c.MakerUserId, StringComparison.OrdinalIgnoreCase)
                    => new StageTransitionResult(true, "MAKER_DRAFT", string.Empty),
                ("CHECKER_REVIEW", "CHECKER_REJECT")
                    => new StageTransitionResult(false, c.CurrentStage, "Chỉ KSV/Admin 2 khác Maker mới được từ chối trả về."),

                ("PUBLISHER_REVIEW", "LEADER_PUBLISH") when !string.Equals(actor, c.MakerUserId, StringComparison.OrdinalIgnoreCase) && !string.Equals(actor, c.CheckerUserId, StringComparison.OrdinalIgnoreCase)
                    => new StageTransitionResult(true, "EXECUTED_LOCKED", string.Empty),
                ("PUBLISHER_REVIEW", "LEADER_PUBLISH")
                    => new StageTransitionResult(false, c.CurrentStage, "Vi phạm SoD: Lãnh đạo phê duyệt (Publisher) phải khác cả GDV (Maker) và KSV (Checker)."),

                ("PUBLISHER_REVIEW", "LEADER_REJECT") when !string.Equals(actor, c.MakerUserId, StringComparison.OrdinalIgnoreCase) && !string.Equals(actor, c.CheckerUserId, StringComparison.OrdinalIgnoreCase)
                    => new StageTransitionResult(true, "CHECKER_REVIEW", string.Empty),
                ("PUBLISHER_REVIEW", "LEADER_REJECT")
                    => new StageTransitionResult(false, c.CurrentStage, "Chỉ Lãnh đạo khác Maker/Checker mới được từ chối phê duyệt."),

                _ => new StageTransitionResult(false, c.CurrentStage, $"Không thể thực hiện thao tác {act} tại trạng thái {c.CurrentStage}.")
            };
        }

        public static QuorumVoteSummary EvaluateWeightedVoting(
            IEnumerable<GovernanceVoteRecord> votes,
            double totalEligibleWeight,
            double thresholdPercent,
            bool strictGreaterThan)
        {
            double total = Math.Max(0.0001, totalEligibleWeight);
            var latestByVoter = votes.GroupBy(v => v.VoterId, StringComparer.OrdinalIgnoreCase).Select(g => g.OrderByDescending(x => x.VotedAt).First()).ToList();
            double approve = latestByVoter.Where(v => v.Decision == "APPROVE").Sum(v => Math.Max(0, v.Weight));
            double reject = latestByVoter.Where(v => v.Decision == "REJECT").Sum(v => Math.Max(0, v.Weight));
            double pct = Math.Round((approve / total) * 100.0, 2);
            bool passed = strictGreaterThan ? pct > thresholdPercent : pct >= thresholdPercent;
            return new QuorumVoteSummary(approve, reject, pct, passed);
        }

        public static int GetOrgTierWeight(string? orgTier) => (orgTier ?? "ALL").Trim().ToUpperInvariant() switch
        {
            "ORG" => 50,
            "AREA" => 40,
            "BR_L1" => 30,
            "BR_L2" => 20,
            "TRAN_OFFICE" => 10,
            _ => 0 // ALL
        };

        public static HierarchicalCrudapieResult ResolveHierarchicalCrudapie(
            IEnumerable<HierarchicalPermissionPolicy> allPolicies,
            string targetCode,
            string callerRole,
            string callerUserId,
            string callerOrgTier,
            bool forceApprovedLocked = false)
        {
            var active = allPolicies.Where(p => p.IsActive).ToList();
            var byCode = active.ToDictionary(p => p.PolicyCode, StringComparer.OrdinalIgnoreCase);
            var leaf = active.FirstOrDefault(p => string.Equals(p.TargetCode, targetCode, StringComparison.OrdinalIgnoreCase)
                                               || string.Equals(p.PolicyCode, targetCode, StringComparison.OrdinalIgnoreCase));

            if (leaf == null)
            {
                return new HierarchicalCrudapieResult("R", new(), $"Chưa cấu hình chính sách cho {targetCode} — áp dụng mặc định chỉ Đọc (R).");
            }

            // Build inheritance chain from root -> leaf with cycle guard
            var chain = new List<HierarchicalPermissionPolicy>();
            var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var cursor = leaf;
            while (cursor != null && visited.Add(cursor.PolicyCode))
            {
                chain.Add(cursor);
                if (!cursor.InheritFromParent || string.IsNullOrWhiteSpace(cursor.ParentPolicyCode)) break;
                byCode.TryGetValue(cursor.ParentPolicyCode, out cursor);
            }
            chain.Reverse();

            var crudapSvc = new Aegis.Infrastructure.Security.CrudapAccessControlService();
            var effective = Aegis.Domain.Security.CrudapPermission.None;
            int callerTierW = GetOrgTierWeight(callerOrgTier);
            bool anyLocked = forceApprovedLocked;
            var appliedCodes = new List<string>();

            foreach (var pol in chain)
            {
                appliedCodes.Add(pol.PolicyCode);
                int requiredTierW = GetOrgTierWeight(pol.OrgTierScope);
                if (requiredTierW > 0 && callerTierW < requiredTierW)
                {
                    return new HierarchicalCrudapieResult(
                        string.Empty,
                        appliedCodes,
                        $"Từ chối tại {pol.PolicyCode}: yêu cầu cấp đơn vị >= {pol.OrgTierScope} (Caller: {callerOrgTier}).");
                }

                if (pol.IsApprovedLocked) anyLocked = true;

                try
                {
                    var map = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(pol.RoleCrudapieMapJson)
                              ?? new(StringComparer.OrdinalIgnoreCase);
                    var ciMap = new Dictionary<string, string>(map, StringComparer.OrdinalIgnoreCase);

                    if (!string.IsNullOrWhiteSpace(callerRole) && ciMap.TryGetValue($"role:{callerRole.Trim()}", out var rFlags))
                        effective |= crudapSvc.ParsePermissions(rFlags);
                    if (!string.IsNullOrWhiteSpace(callerUserId) && ciMap.TryGetValue($"user:{callerUserId.Trim()}", out var uFlags))
                        effective |= crudapSvc.ParsePermissions(uFlags);
                }
                catch { /* ignore malformed policy JSON */ }
            }

            if (anyLocked && !string.Equals(callerRole, "SUPER_ADMIN", StringComparison.OrdinalIgnoreCase))
            {
                effective &= ~(Aegis.Domain.Security.CrudapPermission.Update |
                               Aegis.Domain.Security.CrudapPermission.Delete |
                               Aegis.Domain.Security.CrudapPermission.Import);
            }

            return new HierarchicalCrudapieResult(
                crudapSvc.FormatPermissions(effective),
                appliedCodes,
                $"Kế thừa {appliedCodes.Count} tầng thành công.");
        }
    }
}
