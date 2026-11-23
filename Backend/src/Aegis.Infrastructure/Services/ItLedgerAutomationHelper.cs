using System;
using System.Collections.Generic;
using System.Linq;

namespace Aegis.Infrastructure.Services
{
    public class ServerRoomVisitRequest
    {
        public string VisitorName { get; set; } = string.Empty;
        public string Purpose { get; set; } = string.Empty;
        public string Temperature { get; set; } = "21°C";
        public string Humidity { get; set; } = "50%";
        public bool BringDevice { get; set; }
        public string? DeviceNameAndSerial { get; set; }
        public bool IsMaintenance { get; set; }
        public string? SystemName { get; set; }
        public string? TotpCode { get; set; }
    }

    public class ItAutomationResult
    {
        public string CorrelationId { get; set; } = string.Empty;
        public string Timestamp { get; set; } = string.Empty;
        public List<string> TriggeredLedgers { get; set; } = new();
        public Dictionary<string, string> PmcCells { get; set; } = new();
        public Dictionary<string, string>? DeviceGateCells { get; set; }
        public Dictionary<string, string>? MaintenanceCells { get; set; }
        public string AuditSeal { get; set; } = string.Empty;
    }

    public static class ItLedgerAutomationHelper
    {
        public static ItAutomationResult BuildServerRoomVisitCascade(
            ServerRoomVisitRequest req,
            DateTimeOffset? referenceNow = null)
        {
            var now = referenceNow ?? DateTimeOffset.UtcNow;
            string ts = now.ToString("yyyy-MM-dd HH:mm");
            string dateOnly = now.ToString("yyyy-MM-dd");
            string corrId = $"pmc-{now.ToUnixTimeMilliseconds()}";
            string visitor = string.IsNullOrWhiteSpace(req.VisitorName) ? "Cán bộ IT trực" : req.VisitorName.Trim();
            string purpose = string.IsNullOrWhiteSpace(req.Purpose) ? "Kiểm tra & vận hành phòng máy chủ" : req.Purpose.Trim();

            var result = new ItAutomationResult
            {
                CorrelationId = corrId,
                Timestamp = ts,
                TriggeredLedgers = new List<string> { "PMC_SERVER_ROOM" },
                PmcCells = new Dictionary<string, string>
                {
                    ["dueDate"] = ts,
                    ["assignee"] = visitor,
                    ["task"] = $"[{corrId}] {purpose}",
                    ["temp"] = $"{req.Temperature} / {req.Humidity}",
                    ["status"] = "Bình thường"
                }
            };

            if (req.BringDevice || !string.IsNullOrWhiteSpace(req.DeviceNameAndSerial))
            {
                result.TriggeredLedgers.Add("IT_DEVICE_GATE");
                result.DeviceGateCells = new Dictionary<string, string>
                {
                    ["dueDate"] = ts,
                    ["assignee"] = visitor,
                    ["task"] = string.IsNullOrWhiteSpace(req.DeviceNameAndSerial) ? "Thiết bị kỹ thuật IT" : req.DeviceNameAndSerial.Trim(),
                    ["reason"] = $"Tự động sinh từ lượt vào PMC ({corrId}): {purpose}",
                    ["guard"] = "Auto-Verified (ISMS)",
                    ["status"] = "Đã cho phép"
                };
            }

            if (req.IsMaintenance || !string.IsNullOrWhiteSpace(req.SystemName))
            {
                result.TriggeredLedgers.Add("IT_MAINTENANCE");
                result.MaintenanceCells = new Dictionary<string, string>
                {
                    ["task"] = string.IsNullOrWhiteSpace(req.SystemName) ? "Hệ thống Server / Mạng PMC" : req.SystemName.Trim(),
                    ["mode"] = "Tại chỗ (Phòng Máy chủ)",
                    ["dueDate"] = dateOnly,
                    ["assignee"] = visitor,
                    ["status"] = "Đang thực hiện"
                };
            }

            result.AuditSeal = IsmsGovernanceHelper.ComputeSha256Seal(
                $"{corrId}|{visitor}|{string.Join(",", result.TriggeredLedgers)}");
            return result;
        }

        public static (int DurationMinutes, double FuelConsumed, bool LowFuelAlert) ComputeGeneratorMetrics(
            TimeSpan start,
            TimeSpan end,
            double fuelBeforePct,
            double fuelAfterPct)
        {
            int minutes = (int)Math.Max(0, (end - start).TotalMinutes);
            double consumed = Math.Round(Math.Max(0, fuelBeforePct - fuelAfterPct), 1);
            bool lowFuel = fuelAfterPct < 30.0;
            return (minutes, consumed, lowFuel);
        }

        public static ItAutomationResult BuildAssetLifecycleCascade(
            string assetCode,
            string assetName,
            string currentLocation,
            string eventType,
            string? newLocation,
            string? newOwner,
            string? performedBy,
            string? mode,
            string? note,
            DateTimeOffset? referenceNow = null)
        {
            var now = referenceNow ?? DateTimeOffset.UtcNow;
            string ts = now.ToString("yyyy-MM-dd HH:mm");
            string dateOnly = now.ToString("yyyy-MM-dd");
            string corrId = $"ast-{now.ToUnixTimeMilliseconds()}";
            string actor = string.IsNullOrWhiteSpace(performedBy) ? "Cán bộ QLVH CNTT" : performedBy.Trim();
            string targetLoc = string.IsNullOrWhiteSpace(newLocation) ? currentLocation : newLocation.Trim();
            string label = string.IsNullOrWhiteSpace(assetCode) ? assetName : $"[{assetCode}] {assetName}";
            bool isServerRoom = targetLoc.Contains("Máy chủ", StringComparison.OrdinalIgnoreCase)
                || currentLocation.Contains("Máy chủ", StringComparison.OrdinalIgnoreCase);

            var res = new ItAutomationResult
            {
                CorrelationId = corrId,
                Timestamp = ts,
                TriggeredLedgers = new List<string>()
            };

            if (eventType == "HANDOVER_INSTALL" || eventType == "DISPOSE")
            {
                res.TriggeredLedgers.Add("IT_HANDOVER_INSTALL");
                string actionTitle = eventType == "DISPOSE" ? $"[Thu hồi / Hủy A.7.14] {label}" : $"[Giao nhận & Lắp đặt] {label}";
                res.PmcCells = new Dictionary<string, string>
                {
                    ["dueDate"] = dateOnly,
                    ["task"] = actionTitle,
                    ["assignee"] = string.IsNullOrWhiteSpace(newOwner) ? actor : newOwner.Trim(),
                    ["location"] = targetLoc,
                    ["note"] = string.IsNullOrWhiteSpace(note) ? $"Thực hiện bởi {actor}" : note.Trim(),
                    ["status"] = "Hoàn thành"
                };

                if (eventType == "HANDOVER_INSTALL" && isServerRoom)
                {
                    res.TriggeredLedgers.Add("PMC_SERVER_ROOM");
                }
            }
            else if (eventType == "MAINTENANCE")
            {
                res.TriggeredLedgers.Add("IT_MAINTENANCE");
                string svcMode = string.IsNullOrWhiteSpace(mode) ? "Tại chỗ" : mode.Trim();
                res.MaintenanceCells = new Dictionary<string, string>
                {
                    ["task"] = label,
                    ["mode"] = $"Bảo trì / Bảo hành • {svcMode}",
                    ["dueDate"] = dateOnly,
                    ["assignee"] = actor,
                    ["status"] = "Đang thực hiện"
                };

                if (svcMode.Contains("ngoài", StringComparison.OrdinalIgnoreCase))
                {
                    res.TriggeredLedgers.Add("IT_DEVICE_GATE");
                    res.DeviceGateCells = new Dictionary<string, string>
                    {
                        ["dueDate"] = ts,
                        ["assignee"] = actor,
                        ["task"] = label,
                        ["reason"] = $"Mang ra ngoài bảo hành/sửa chữa ({corrId})",
                        ["guard"] = "Auto-Verified (ISMS)",
                        ["status"] = "Đã cho phép"
                    };
                }
                else if (isServerRoom)
                {
                    res.TriggeredLedgers.Add("PMC_SERVER_ROOM");
                }
            }
            else
            {
                res.TriggeredLedgers.Add("IT_DEVICE_GATE");
                res.DeviceGateCells = new Dictionary<string, string>
                {
                    ["dueDate"] = ts,
                    ["assignee"] = actor,
                    ["task"] = label,
                    ["reason"] = string.IsNullOrWhiteSpace(note) ? $"Xuất/Nhập thiết bị ({corrId})" : note.Trim(),
                    ["guard"] = "Auto-Verified (ISMS)",
                    ["status"] = "Đã cho phép"
                };
            }

            res.AuditSeal = IsmsGovernanceHelper.ComputeSha256Seal($"{corrId}|{assetCode}|{eventType}|{string.Join(",", res.TriggeredLedgers)}");
            return res;
        }

        public class ServerCheckItem
        {
            public string AssetCode { get; set; } = string.Empty;
            public string AssetName { get; set; } = string.Empty;
            public string Status { get; set; } = "Bình thường";
            public List<string>? IssueTags { get; set; }
            public string? Note { get; set; }
        }

        public class Pmc02CheckItem
        {
            public string AssetCode { get; set; } = string.Empty;
            public string DeviceName { get; set; } = string.Empty;
            public string Status { get; set; } = "OK";
            public string CheckContent { get; set; } = string.Empty;
            public string EvidenceSummary { get; set; } = string.Empty;
            public string? EvidenceDataUrl { get; set; }
        }

        public class Ad06CheckItem
        {
            public string AssetCode { get; set; } = string.Empty;
            public string ServerName { get; set; } = string.Empty;
            public string CheckContent { get; set; } = string.Empty;
            public string Status { get; set; } = "Bình thường";
            public string EvidenceSummary { get; set; } = string.Empty;
            public string? EvidenceDataUrl { get; set; }
            public string Executor { get; set; } = string.Empty;
            public string ExecutedAt { get; set; } = string.Empty;
            public string Recommendation { get; set; } = string.Empty;
        }

        public class ItDailyOperationRequest
        {
            public string OperationType { get; set; } = "DAILY_CHECK"; // DAILY_CHECK, BACKUP_PMC03, CHANGE_PMC04, MAINT_BTTB01, AD_ADMIN_AD06
            public string OperatorName { get; set; } = string.Empty;
            public string TargetName { get; set; } = string.Empty;
            public string? AssetId { get; set; }
            public string ActionDetail { get; set; } = string.Empty;
            public string Temperature { get; set; } = "21°C";
            public string Humidity { get; set; } = "52%";
            public string EquipmentHealth { get; set; } = "Bình thường";
            public string AdHealth { get; set; } = "Bình thường";
            public string BackupType { get; set; } = "Full + Offsite NAS";
            public string Mode { get; set; } = "Tại chỗ (Phòng Máy chủ)";
            public bool EnteredPmc { get; set; } = true;
            public string? IssueNote { get; set; }
            public string? EvidenceImageBase64 { get; set; }
            public List<ServerCheckItem>? ServerChecks { get; set; }
            public List<Pmc02CheckItem>? Pmc02Checks { get; set; }
            public List<Ad06CheckItem>? Ad06Checks { get; set; }
            public string? TotpCode { get; set; }
        }

        public class LedgerEntryInstruction
        {
            public string LedgerId { get; set; } = string.Empty;
            public string LedgerKind { get; set; } = string.Empty;
            public string LedgerTitle { get; set; } = string.Empty;
            public Dictionary<string, string> Cells { get; set; } = new();
        }

        public class ItUnifiedOperationResult
        {
            public string CorrelationId { get; set; } = string.Empty;
            public string Timestamp { get; set; } = string.Empty;
            public List<string> TriggeredLedgers { get; set; } = new();
            public List<LedgerEntryInstruction> Entries { get; set; } = new();
            public string AuditSeal { get; set; } = string.Empty;
        }

        public static ItUnifiedOperationResult BuildUnifiedItOperationCascade(
            ItDailyOperationRequest req,
            DateTimeOffset? referenceNow = null)
        {
            var now = referenceNow ?? DateTimeOffset.UtcNow;
            string ts = now.ToString("yyyy-MM-dd HH:mm");
            string dateOnly = now.ToString("yyyy-MM-dd");
            string corrId = $"itops-{now.ToUnixTimeMilliseconds()}";
            string actor = string.IsNullOrWhiteSpace(req.OperatorName) ? "Cán bộ IT trực" : req.OperatorName.Trim();
            string target = string.IsNullOrWhiteSpace(req.TargetName) ? "Hệ thống Server / AD / UPS" : req.TargetName.Trim();

            var result = new ItUnifiedOperationResult
            {
                CorrelationId = corrId,
                Timestamp = ts
            };

            void AddPmc01(string reason)
            {
                result.TriggeredLedgers.Add("PMC-01");
                result.Entries.Add(new LedgerEntryInstruction
                {
                    LedgerId = "it-pmc-01",
                    LedgerKind = "PMC_SERVER_ROOM",
                    LedgerTitle = "IT: Nhật Ký Ra/Vào & Môi Trường Phòng Máy Chủ (PMC-01)",
                    Cells = new Dictionary<string, string>
                    {
                        ["dueDate"] = ts,
                        ["assignee"] = actor,
                        ["task"] = $"[{corrId}] {reason}" + (!string.IsNullOrWhiteSpace(req.EvidenceImageBase64) ? " 📷[Có ảnh PMC]" : ""),
                        ["temp"] = $"{req.Temperature} / {req.Humidity}",
                        ["status"] = (!string.IsNullOrWhiteSpace(req.IssueNote) || req.EquipmentHealth != "Bình thường" || req.AdHealth != "Bình thường") ? "Cảnh báo nhẹ" : "Bình thường",
                        ["evidence"] = req.EvidenceImageBase64 ?? string.Empty
                    }
                });
            }

            string op = (req.OperationType ?? "DAILY_CHECK").Trim().ToUpperInvariant();
            if (op == "DAILY_CHECK")
            {
                AddPmc01("Kiểm tra môi trường & vận hành PMC đầu ngày (Auto-Cascade)");

                result.TriggeredLedgers.Add("PMC-02");
                if (req.Pmc02Checks != null && req.Pmc02Checks.Count > 0)
                {
                    var pmcWarnItems = req.Pmc02Checks.Where(c => c.Status != "OK" && c.Status != "Bình thường").ToList();
                    string pmcDetail = pmcWarnItems.Count > 0
                        ? string.Join("; ", pmcWarnItems.Select(c => $"[{c.AssetCode}] {c.DeviceName}: {c.Status} ({c.EvidenceSummary})"))
                        : $"{req.Pmc02Checks.Count} thiết bị PMC-02 kiểm tra OK";
                    string firstEvidence = req.Pmc02Checks.Select(c => c.EvidenceDataUrl).FirstOrDefault(u => !string.IsNullOrWhiteSpace(u))
                        ?? req.EvidenceImageBase64 ?? string.Empty;
                    result.Entries.Add(new LedgerEntryInstruction
                    {
                        LedgerId = "it-pmc-02",
                        LedgerKind = "PMC_DEVICE_CHECK",
                        LedgerTitle = "IT: Kiểm Tra Tình Trạng Thiết Bị PMC Hàng Ngày (PMC-02)",
                        Cells = new Dictionary<string, string>
                        {
                            ["dueDate"] = ts,
                            ["assignee"] = actor,
                            ["task"] = $"[{corrId}] Kiểm tra {req.Pmc02Checks.Count} thiết bị PMC-02",
                            ["detail"] = pmcDetail,
                            ["status"] = pmcWarnItems.Any(c => c.Status.Contains("Error", StringComparison.OrdinalIgnoreCase) || c.Status.Contains("Lỗi", StringComparison.OrdinalIgnoreCase))
                                ? "Lỗi phần cứng" : (pmcWarnItems.Count > 0 ? "Cảnh báo nhẹ" : "Bình thường"),
                            ["evidence"] = firstEvidence
                        }
                    });
                }
                else
                {
                    result.Entries.Add(new LedgerEntryInstruction
                    {
                        LedgerId = "it-pmc-02",
                        LedgerKind = "PMC_DEVICE_CHECK",
                        LedgerTitle = "IT: Kiểm Tra Tình Trạng Thiết Bị PMC Hàng Ngày (PMC-02)",
                        Cells = new Dictionary<string, string>
                        {
                            ["dueDate"] = ts,
                            ["assignee"] = actor,
                            ["task"] = $"[{corrId}] Server, UPS, Điều hòa, Switch/FW, NAS, PCCC",
                            ["detail"] = !string.IsNullOrWhiteSpace(req.IssueNote)
                                ? $"[Vấn đề] {req.IssueNote.Trim()}"
                                : (string.IsNullOrWhiteSpace(req.ActionDetail) ? "Kiểm tra tổng quan bằng ảnh / trạng thái" : req.ActionDetail.Trim()),
                            ["status"] = string.IsNullOrWhiteSpace(req.EquipmentHealth) ? "Bình thường" : req.EquipmentHealth.Trim(),
                            ["evidence"] = req.EvidenceImageBase64 ?? string.Empty
                        }
                    });
                }

                result.TriggeredLedgers.Add("AD-06");
                var faultyAdItems = req.Ad06Checks?.Where(c => c.Status != "Bình thường" && c.Status != "OK").ToList() ?? new();
                var faultyServers = req.ServerChecks?.Where(s => s.Status != "Bình thường").ToList() ?? new();
                string adTarget = req.Ad06Checks != null && req.Ad06Checks.Count > 0
                    ? $"{req.Ad06Checks.Select(c => c.AssetCode).Distinct().Count()} Máy chủ ({req.Ad06Checks.Count} hạng mục)"
                    : (req.ServerChecks != null && req.ServerChecks.Count > 0 ? $"{req.ServerChecks.Count} Máy chủ AD/PMC" : "Domain Controller (AD)");
                string adTask = faultyAdItems.Count > 0
                    ? $"[{corrId}] " + string.Join("; ", faultyAdItems.Select(c => $"[{c.AssetCode}] {c.CheckContent}: {c.Status} — {c.EvidenceSummary} | Kiến nghị: {c.Recommendation}"))
                    : (faultyServers.Count > 0
                        ? $"[{corrId}] Bất thường: {string.Join("; ", faultyServers.Select(s => $"{s.AssetCode} {s.AssetName} ({string.Join(",", s.IssueTags ?? new())}) {s.Note}"))}"
                        : $"[{corrId}] Kiểm tra sâu ({adTarget}) — Đạt chuẩn");
                string adStat = (faultyAdItems.Count > 0 || faultyServers.Count > 0)
                    ? "Cảnh báo"
                    : (string.IsNullOrWhiteSpace(req.AdHealth) ? "Bình thường" : req.AdHealth.Trim());
                string adEvidence = req.Ad06Checks?.Select(c => c.EvidenceDataUrl).FirstOrDefault(u => !string.IsNullOrWhiteSpace(u)) ?? string.Empty;

                result.Entries.Add(new LedgerEntryInstruction
                {
                    LedgerId = "it-ad-06",
                    LedgerKind = "AD_OPERATIONS_06",
                    LedgerTitle = "IT: Vận Hành & Quản Trị Hệ Thống AD / Máy Chủ (AD-06)",
                    Cells = new Dictionary<string, string>
                    {
                        ["dueDate"] = ts,
                        ["assignee"] = actor,
                        ["task"] = adTask,
                        ["target"] = adTarget,
                        ["status"] = adStat,
                        ["evidence"] = adEvidence
                    }
                });
            }
            else if (op == "BACKUP_PMC03")
            {
                result.TriggeredLedgers.Add("PMC-03");
                result.Entries.Add(new LedgerEntryInstruction
                {
                    LedgerId = "it-pmc-03",
                    LedgerKind = "PMC_BACKUP_03",
                    LedgerTitle = "IT: Sổ Sao Lưu Dữ Liệu Định Kỳ (PMC-03)",
                    Cells = new Dictionary<string, string>
                    {
                        ["dueDate"] = ts,
                        ["assignee"] = actor,
                        ["task"] = $"[{corrId}] {target}",
                        ["backupType"] = string.IsNullOrWhiteSpace(req.BackupType) ? "Full + Offsite NAS" : req.BackupType.Trim(),
                        ["status"] = string.IsNullOrWhiteSpace(req.EquipmentHealth) ? "Thành công" : req.EquipmentHealth.Trim()
                    }
                });
                if (req.EnteredPmc) AddPmc01($"[Auto from PMC-03] Sao lưu dữ liệu định kỳ: {target}");
            }
            else if (op == "CHANGE_PMC04")
            {
                string detail = string.IsNullOrWhiteSpace(req.ActionDetail) ? "Cài đặt / Lắp đặt / Sửa chữa / Thay thế" : req.ActionDetail.Trim();
                result.TriggeredLedgers.Add("PMC-04");
                result.Entries.Add(new LedgerEntryInstruction
                {
                    LedgerId = "it-pmc-04",
                    LedgerKind = "PMC_CHANGE_04",
                    LedgerTitle = "IT: Phát Sinh Cài Đặt / Lắp Đặt / Sửa Chữa / Thay Thế (PMC-04)",
                    Cells = new Dictionary<string, string>
                    {
                        ["dueDate"] = ts,
                        ["assignee"] = actor,
                        ["task"] = $"[{corrId}] {target}",
                        ["detail"] = detail,
                        ["status"] = "Hoàn thành"
                    }
                });
                if (req.EnteredPmc) AddPmc01($"[Auto from PMC-04] {detail}: {target}");
            }
            else if (op == "MAINT_BTTB01")
            {
                string detail = string.IsNullOrWhiteSpace(req.ActionDetail) ? "Bảo trì, bảo hành định kỳ thiết bị" : req.ActionDetail.Trim();
                result.TriggeredLedgers.Add("BTTB-01");
                result.Entries.Add(new LedgerEntryInstruction
                {
                    LedgerId = "it-bttb-01",
                    LedgerKind = "IT_MAINTENANCE",
                    LedgerTitle = "IT: Bảo Trì, Bảo Hành Thiết Bị (BTTB-01)",
                    Cells = new Dictionary<string, string>
                    {
                        ["task"] = $"[{corrId}] {target} — {detail}",
                        ["mode"] = req.Mode,
                        ["dueDate"] = dateOnly,
                        ["assignee"] = actor,
                        ["status"] = "Đang thực hiện"
                    }
                });
                if (req.EnteredPmc) AddPmc01($"[Auto from BTTB-01] Bảo trì/Bảo hành tại PMC: {target}");
            }
            else if (op == "AD_ADMIN_AD06")
            {
                string detail = string.IsNullOrWhiteSpace(req.ActionDetail) ? "Quản trị tài khoản AD / Cài đặt máy chủ" : req.ActionDetail.Trim();
                result.TriggeredLedgers.Add("AD-06");
                result.Entries.Add(new LedgerEntryInstruction
                {
                    LedgerId = "it-ad-06",
                    LedgerKind = "AD_OPERATIONS_06",
                    LedgerTitle = "IT: Vận Hành & Quản Trị Hệ Thống AD / Máy Chủ (AD-06)",
                    Cells = new Dictionary<string, string>
                    {
                        ["dueDate"] = ts,
                        ["assignee"] = actor,
                        ["task"] = $"[{corrId}] {detail}",
                        ["target"] = target,
                        ["status"] = "Hoàn thành"
                    }
                });
                if (req.EnteredPmc) AddPmc01($"[Auto from AD-06] Thao tác máy chủ/AD tại PMC: {target} ({detail})");
            }

            result.AuditSeal = IsmsGovernanceHelper.ComputeSha256Seal($"{corrId}|{actor}|{op}|{string.Join(",", result.TriggeredLedgers)}");
            return result;
        }

        public record ItScheduleConfig(string LedgerId, string LedgerName, string Cadence);

        public record ItScheduleStatusDto(
            string LedgerId,
            string LedgerName,
            string Cadence,
            string CadenceLabel,
            string LastExecutedAt,
            string NextDueDate,
            int DaysRemaining,
            string UrgencyStatus); // OVERDUE, DUE_TODAY, UPCOMING, ON_TRACK, AD_HOC

        public static readonly Dictionary<string, (string Label, int Days)> CadenceDefs = new(StringComparer.OrdinalIgnoreCase)
        {
            ["AD_HOC"] = ("Đột xuất", 0),
            ["DAILY"] = ("Hàng ngày", 1),
            ["WEEKLY"] = ("Hàng tuần", 7),
            ["BIWEEKLY"] = ("15 ngày", 15),
            ["MONTHLY"] = ("Hàng tháng", 30),
            ["QUARTERLY"] = ("Hàng quý", 90),
            ["SEMI_ANNUAL"] = ("6 tháng", 180),
            ["ANNUAL"] = ("Hàng năm", 365)
        };

        public static List<ItScheduleConfig> GetDefaultItSchedules() => new()
        {
            new("it-pmc-01", "PMC-01: Nhật ký Phòng Máy chủ", "DAILY"),
            new("it-pmc-02", "PMC-02: Kiểm tra Thiết bị PMC", "DAILY"),
            new("it-ad-06", "AD-06: Vận hành Hệ thống AD/Server", "DAILY"),
            new("it-pmc-03", "PMC-03: Sao lưu Dữ liệu", "WEEKLY"),
            new("it-mpd-generator", "MPĐ: Nổ máy Phát điện", "BIWEEKLY"),
            new("it-bttb-01", "BTTB-01: Bảo trì, Bảo hành", "MONTHLY"),
            new("it-doc-vault", "Kho CT: Kiểm kê Chứng từ", "QUARTERLY"),
            new("it-pmc-04", "PMC-04: Cài đặt / Sửa chữa / Thay thế", "AD_HOC")
        };

        public static ItScheduleStatusDto ComputeCadenceStatus(
            ItScheduleConfig cfg,
            DateTimeOffset? lastRun,
            DateTimeOffset? referenceNow = null)
        {
            var now = (referenceNow ?? DateTimeOffset.UtcNow).Date;
            string cadence = CadenceDefs.ContainsKey(cfg.Cadence) ? cfg.Cadence.ToUpperInvariant() : "AD_HOC";
            var (label, days) = CadenceDefs[cadence];

            if (days == 0)
            {
                return new ItScheduleStatusDto(cfg.LedgerId, cfg.LedgerName, cadence, label,
                    lastRun?.ToString("yyyy-MM-dd HH:mm") ?? "Chưa phát sinh", "Khi phát sinh", 0, "AD_HOC");
            }

            if (!lastRun.HasValue)
            {
                return new ItScheduleStatusDto(cfg.LedgerId, cfg.LedgerName, cadence, label,
                    "Chưa thực hiện", now.ToString("yyyy-MM-dd"), 0, "DUE_TODAY");
            }

            var nextDue = lastRun.Value.Date.AddDays(days);
            int remaining = (int)(nextDue - now).TotalDays;
            string urgency = remaining < 0 ? "OVERDUE"
                : remaining == 0 ? "DUE_TODAY"
                : remaining <= 3 ? "UPCOMING"
                : "ON_TRACK";

            return new ItScheduleStatusDto(cfg.LedgerId, cfg.LedgerName, cadence, label,
                lastRun.Value.ToString("yyyy-MM-dd HH:mm"), nextDue.ToString("yyyy-MM-dd"), remaining, urgency);
        }

        public class PhotoAnalyzeRequest
        {
            public string SceneType { get; set; } = "DEVICE_LED"; // DOOR, CAMERA, THERMOMETER, DEVICE_LED
            public string? DeviceName { get; set; }
            public double RedPct { get; set; }
            public double AmberPct { get; set; }
            public double GreenPct { get; set; }
            public double Brightness { get; set; } = 120;
            public string? ImageBase64 { get; set; }
        }

        public record PhotoAnalyzeResult(
            string SceneType,
            string DetectedStatus,
            string Summary,
            string Recommendation);

        public static PhotoAnalyzeResult AnalyzeHardwarePhotoTelemetry(PhotoAnalyzeRequest req)
        {
            string scene = (req.SceneType ?? "DEVICE_LED").Trim().ToUpperInvariant();
            string target = string.IsNullOrWhiteSpace(req.DeviceName) ? "Thiết bị PMC" : req.DeviceName.Trim();

            if (req.Brightness < 22)
            {
                return new PhotoAnalyzeResult(scene, "Warn",
                    $"📷 Ảnh tối (độ sáng {req.Brightness:F0}/255) — kiểm tra nguồn điện/đèn {target}",
                    "Kiểm tra nguồn cấp hoặc chụp lại nơi đủ sáng");
            }

            if (scene == "DEVICE_LED")
            {
                if (req.RedPct >= 0.35)
                {
                    return new PhotoAnalyzeResult(scene, "Error",
                        $"🔴 Phát hiện LED Đỏ ({req.RedPct:F2}%) trên {target} — cảnh báo lỗi phần cứng/nguồn!",
                        "Kiểm tra ngay log thiết bị, nguồn UPS/ổ cứng và mở sự cố xử lý");
                }
                if (req.AmberPct >= 0.55)
                {
                    return new PhotoAnalyzeResult(scene, "Warn",
                        $"🟠 Phát hiện LED Vàng/Hổ phách ({req.AmberPct:F2}%) trên {target} — cần theo dõi",
                        "Kiểm tra cảnh báo nhẹ hoặc trạng thái đồng bộ/ắc quy");
                }
                return new PhotoAnalyzeResult(scene, "OK",
                    $"🟢 Đèn tín hiệu {target} ổn định (Xanh {req.GreenPct:F2}%, không có LED đỏ/vàng)",
                    "Không cần xử lý");
            }

            if (scene == "DOOR")
            {
                return new PhotoAnalyzeResult(scene, "OK",
                    $"🚪 Đã ghi nhận ảnh kiểm tra Khóa cửa PMC (Độ sáng {req.Brightness:F0})",
                    "Khóa cửa an toàn");
            }
            if (scene == "CAMERA")
            {
                return new PhotoAnalyzeResult(scene, "OK",
                    $"📹 Đã ghi nhận ảnh kiểm tra Camera giám sát PMC",
                    "Camera hoạt động bình thường");
            }
            return new PhotoAnalyzeResult(scene, "OK",
                $"🌡️ Đã ghi nhận ảnh đồng hồ Nhiệt/Ẩm kế PMC",
                "Đối chiếu nhiệt độ 18-24°C, độ ẩm 40-60%");
        }
    }
}
