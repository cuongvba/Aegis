using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Aegis.Domain.Entities;

namespace Aegis.Infrastructure.Services;

public sealed record DynamicLedgerColumnDef(
    string Key,
    string Label,
    string Type,
    string[]? Options = null);

public static class DynamicLedgerRegistryHelper
{
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);

    private static string Cols(params DynamicLedgerColumnDef[] cols) => JsonSerializer.Serialize(cols, JsonOpts);
    private static string Rows(params Dictionary<string, string>[] rows) => JsonSerializer.Serialize(rows, JsonOpts);

    /// <summary>
    /// Built-in 100% DB-Driven Operations Ledger Templates covering:
    /// 1. Surveillance & Security (Camera, Alarm)
    /// 2. Facility Safety (PCCC, Pump, HVAC, Power/ATS/UPS, Electronic Display Board)
    /// 3. Payment & Self-Service Terminals (Queue/SmartForm, ATM/CDM, POS)
    /// </summary>
    public static IReadOnlyList<DynamicLedgerTemplate> GetBuiltInOperationsLedgerTemplates(Guid tenantId)
    {
        return new List<DynamicLedgerTemplate>
        {
            // ── 1. SURVEILLANCE & SECURITY ──────────────────────────────────────
            new()
            {
                TenantId = tenantId,
                TemplateCode = "SURV_CAMERA",
                CategoryGroup = "SURVEILLANCE_SECURITY",
                Title = "Giám sát: Sổ Theo Dõi Camera & Đầu Ghi NVR",
                Emoji = "📹",
                IsItOrIsoIsolated = true,
                DefaultCadence = "DAILY",
                ColumnsJson = Cols(
                    new("date", "Ngày kiểm tra", "date"),
                    new("zone", "Khu vực / Đầu ghi NVR", "text"),
                    new("signal", "Tín hiệu / Góc quay", "status", new[] { "Bình thường", "Mất tín hiệu", "Mờ / Lệch góc" }),
                    new("retention", "Lưu trữ (Ngày)", "text"),
                    new("operator", "Cán bộ kiểm tra", "text")),
                SampleRowsJson = Rows(new Dictionary<string, string>
                {
                    ["date"] = DateTime.UtcNow.ToString("yyyy-MM-dd"),
                    ["zone"] = "NVR-01 (Sảnh GD & Kho quỹ)",
                    ["signal"] = "Bình thường",
                    ["retention"] = "90 ngày",
                    ["operator"] = "Cán bộ IT trực"
                })
            },
            new()
            {
                TenantId = tenantId,
                TemplateCode = "SURV_ALARM",
                CategoryGroup = "SURVEILLANCE_SECURITY",
                Title = "Giám sát: Sổ Hệ Thống Báo Động & Kiểm Soát Ra Vào",
                Emoji = "🚨",
                IsItOrIsoIsolated = true,
                DefaultCadence = "DAILY",
                ColumnsJson = Cols(
                    new("date", "Ngày kiểm tra", "date"),
                    new("device", "Tủ trung tâm / Cảm biến cửa", "text"),
                    new("status", "Trạng thái kích hoạt", "status", new[] { "Sẵn sàng", "Cảnh báo giả", "Lỗi cảm biến" }),
                    new("battery", "Ắc quy dự phòng", "status", new[] { "Đủ nguồn", "Pin yếu" }),
                    new("note", "Ghi chú xử lý", "text")),
                SampleRowsJson = Rows(new Dictionary<string, string>
                {
                    ["date"] = DateTime.UtcNow.ToString("yyyy-MM-dd"),
                    ["device"] = "Trung tâm Báo động Kho tiền & Cửa từ",
                    ["status"] = "Sẵn sàng",
                    ["battery"] = "Đủ nguồn",
                    ["note"] = "Test còi & liên kết trung tâm OK"
                })
            },

            // ── 2. FACILITY SAFETY (PCCC, PUMP, HVAC, POWER, DISPLAY BOARD) ─────
            new()
            {
                TenantId = tenantId,
                TemplateCode = "SAFE_PCCC",
                CategoryGroup = "FACILITY_SAFETY",
                Title = "An toàn: Sổ Kiểm Tra Hệ Thống PCCC & Bình Chữa Cháy",
                Emoji = "🧯",
                IsItOrIsoIsolated = true,
                DefaultCadence = "WEEKLY",
                ColumnsJson = Cols(
                    new("date", "Ngày kiểm tra", "date"),
                    new("zone", "Tủ báo cháy / Bình CO2 / Đầu phun", "text"),
                    new("pressure", "Áp suất / Van", "status", new[] { "Đạt chuẩn", "Cần nạp lại", "Hỏng" }),
                    new("alarmTest", "Còi & Đèn thoát hiểm", "status", new[] { "Hoạt động", "Lỗi" }),
                    new("inspector", "Người kiểm tra", "text")),
                SampleRowsJson = Rows(new Dictionary<string, string>
                {
                    ["date"] = DateTime.UtcNow.ToString("yyyy-MM-dd"),
                    ["zone"] = "Tủ báo cháy Trung tâm + Bình FM200 Phòng máy",
                    ["pressure"] = "Đạt chuẩn",
                    ["alarmTest"] = "Hoạt động",
                    ["inspector"] = "Tổ An toàn PCCC"
                })
            },
            new()
            {
                TenantId = tenantId,
                TemplateCode = "SAFE_PUMP",
                CategoryGroup = "FACILITY_SAFETY",
                Title = "An toàn: Sổ Vận Hành Hệ Thống Máy Bơm & Cấp Thoát Nước",
                Emoji = "🚰",
                IsItOrIsoIsolated = false,
                DefaultCadence = "WEEKLY",
                ColumnsJson = Cols(
                    new("date", "Ngày kiểm tra", "date"),
                    new("pump", "Cụm bơm chữa cháy / Bơm tăng áp", "text"),
                    new("status", "Tình trạng chạy thử", "status", new[] { "Bình thường", "Rung / Ồn", "Sự cố" }),
                    new("pressureBar", "Áp lực đường ống (Bar)", "text"),
                    new("operator", "Kỹ thuật viên", "text")),
                SampleRowsJson = Rows(new Dictionary<string, string>
                {
                    ["date"] = DateTime.UtcNow.ToString("yyyy-MM-dd"),
                    ["pump"] = "Bơm PCCC Diesel + Bơm Điện chính",
                    ["status"] = "Bình thường",
                    ["pressureBar"] = "6.2 Bar",
                    ["operator"] = "Tổ Kỹ thuật Tòa nhà"
                })
            },
            new()
            {
                TenantId = tenantId,
                TemplateCode = "SAFE_HVAC",
                CategoryGroup = "FACILITY_SAFETY",
                Title = "An toàn: Sổ Theo Dõi Điều Hòa & Nhiệt Ẩm Phòng Máy / Sảnh",
                Emoji = "❄️",
                IsItOrIsoIsolated = true,
                DefaultCadence = "DAILY",
                ColumnsJson = Cols(
                    new("date", "Ngày kiểm tra", "date"),
                    new("unit", "Cụm điều hòa / Khu vực", "text"),
                    new("tempHum", "Nhiệt độ / Độ ẩm", "text"),
                    new("status", "Trạng thái vận hành", "status", new[] { "Bình thường", "Cần vệ sinh lưới", "Báo lỗi / Chảy nước" }),
                    new("operator", "Người trực", "text")),
                SampleRowsJson = Rows(new Dictionary<string, string>
                {
                    ["date"] = DateTime.UtcNow.ToString("yyyy-MM-dd"),
                    ["unit"] = "Điều hòa Inverter PMC 1 & 2 (Luân phiên)",
                    ["tempHum"] = "21°C / 52%",
                    ["status"] = "Bình thường",
                    ["operator"] = "Cán bộ IT trực"
                })
            },
            new()
            {
                TenantId = tenantId,
                TemplateCode = "SAFE_POWER",
                CategoryGroup = "FACILITY_SAFETY",
                Title = "An toàn: Sổ Hệ Thống Điện, Tủ ATS, UPS & Tiếp Địa",
                Emoji = "⚡",
                IsItOrIsoIsolated = true,
                DefaultCadence = "DAILY",
                ColumnsJson = Cols(
                    new("date", "Ngày kiểm tra", "date"),
                    new("panel", "Tủ điện / ATS / UPS", "text"),
                    new("loadPct", "Tải hiện tại (%)", "percent"),
                    new("status", "Trạng thái nguồn", "status", new[] { "Ổn định", "Cảnh báo tải cao", "Mất pha / Sự cố" }),
                    new("operator", "Người kiểm tra", "text")),
                SampleRowsJson = Rows(new Dictionary<string, string>
                {
                    ["date"] = DateTime.UtcNow.ToString("yyyy-MM-dd"),
                    ["panel"] = "Tủ ATS Tổng + UPS Online 20kVA",
                    ["loadPct"] = "42",
                    ["status"] = "Ổn định",
                    ["operator"] = "Cán bộ IT / Điện"
                })
            },
            new()
            {
                TenantId = tenantId,
                TemplateCode = "SAFE_DISPLAY_BOARD",
                CategoryGroup = "FACILITY_SAFETY",
                Title = "An toàn: Sổ Theo Dõi Bảng Điện Tử LED, Tỷ Giá & Màn Hình Sảnh",
                Emoji = "🖥️",
                IsItOrIsoIsolated = false,
                DefaultCadence = "DAILY",
                ColumnsJson = Cols(
                    new("date", "Ngày kiểm tra", "date"),
                    new("board", "Bảng tỷ giá / LED Mặt tiền", "text"),
                    new("status", "Hiển thị & Kết nối", "status", new[] { "Bình thường", "Sai dữ liệu", "Mất kết nối / Chết điểm LED" }),
                    new("syncTime", "Giờ đồng bộ gần nhất", "text"),
                    new("operator", "Phụ trách", "text")),
                SampleRowsJson = Rows(new Dictionary<string, string>
                {
                    ["date"] = DateTime.UtcNow.ToString("yyyy-MM-dd"),
                    ["board"] = "Bảng LED Tỷ giá Lãi suất Sảnh GD",
                    ["status"] = "Bình thường",
                    ["syncTime"] = "08:00",
                    ["operator"] = "Cán bộ IT"
                })
            },

            // ── 3. PAYMENT & SELF-SERVICE TERMINALS ─────────────────────────────
            new()
            {
                TenantId = tenantId,
                TemplateCode = "PAY_QUEUE_SMARTFORM",
                CategoryGroup = "PAYMENT_TERMINALS",
                Title = "Thanh toán: Sổ Hệ Thống Xếp Hàng Lấy Số & Kiosk Smart Form",
                Emoji = "🎫",
                IsItOrIsoIsolated = true,
                DefaultCadence = "DAILY",
                ColumnsJson = Cols(
                    new("date", "Ngày kiểm tra", "date"),
                    new("kiosk", "Máy lấy số / Kiosk Smart Form", "text"),
                    new("paperPrinter", "Máy in nhiệt & Cuộn giấy", "status", new[] { "Đủ giấy / In nét", "Sắp hết giấy", "Kẹt giấy / Lỗi" }),
                    new("network", "Kết nối Core / LCD gọi số", "status", new[] { "Online", "Offline" }),
                    new("operator", "Cán bộ kiểm tra", "text")),
                SampleRowsJson = Rows(new Dictionary<string, string>
                {
                    ["date"] = DateTime.UtcNow.ToString("yyyy-MM-dd"),
                    ["kiosk"] = "Kiosk Lấy số QMS-01 + Tablet Smart Form",
                    ["paperPrinter"] = "Đủ giấy / In nét",
                    ["network"] = "Online",
                    ["operator"] = "IT & Giao dịch viên"
                })
            },
            new()
            {
                TenantId = tenantId,
                TemplateCode = "PAY_ATM_CDM",
                CategoryGroup = "PAYMENT_TERMINALS",
                Title = "Thanh toán: Sổ Giám Sát Vận Hành Máy ATM / CDM",
                Emoji = "🏧",
                IsItOrIsoIsolated = true,
                DefaultCadence = "DAILY",
                ColumnsJson = Cols(
                    new("date", "Ngày kiểm tra", "date"),
                    new("terminalId", "Mã máy ATM / CDM & Địa điểm", "text"),
                    new("hardware", "Đầu đọc thẻ / Khay tiền / Camera", "status", new[] { "Hoạt động tốt", "Kẹt thẻ / Kẹt tiền", "Nghi ngờ Skimming" }),
                    new("cashStatus", "Tiếp quỹ & Đối soát", "status", new[] { "Đủ tiền", "Cần tiếp quỹ", "Lệch quỹ" }),
                    new("operator", "Tổ quản lý ATM", "text")),
                SampleRowsJson = Rows(new Dictionary<string, string>
                {
                    ["date"] = DateTime.UtcNow.ToString("yyyy-MM-dd"),
                    ["terminalId"] = "CDM-01 (Trụ sở Chi nhánh)",
                    ["hardware"] = "Hoạt động tốt",
                    ["cashStatus"] = "Đủ tiền",
                    ["operator"] = "Tổ ATM / IT"
                })
            },
            new()
            {
                TenantId = tenantId,
                TemplateCode = "PAY_POS",
                CategoryGroup = "PAYMENT_TERMINALS",
                Title = "Thanh toán: Sổ Quản Lý Thiết Bị POS / SoftPOS / VietQR",
                Emoji = "💳",
                IsItOrIsoIsolated = true,
                DefaultCadence = "WEEKLY",
                ColumnsJson = Cols(
                    new("date", "Ngày kiểm tra", "date"),
                    new("tid", "Mã TID / ĐVCNT / Quầy", "text"),
                    new("status", "Kết nối SIM/Wifi & Giao dịch", "status", new[] { "Ổn định", "Pin yếu / Mất sóng", "Lỗi phần cứng" }),
                    new("settlement", "Kết toán cuối ngày", "status", new[] { "Đã kết toán", "Chưa kết toán" }),
                    new("operator", "Cán bộ phụ trách", "text")),
                SampleRowsJson = Rows(new Dictionary<string, string>
                {
                    ["date"] = DateTime.UtcNow.ToString("yyyy-MM-dd"),
                    ["tid"] = "POS-QUAY-01 (Thanh toán thẻ Chip/NFC)",
                    ["status"] = "Ổn định",
                    ["settlement"] = "Đã kết toán",
                    ["operator"] = "Tổ Thanh toán / IT"
                })
            }
        };
    }

    public static DynamicLedgerTemplate NormalizeCustomTemplate(Guid tenantId, DynamicLedgerTemplate input)
    {
        var code = string.IsNullOrWhiteSpace(input.TemplateCode)
            ? $"CUSTOM_{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}"
            : input.TemplateCode.Trim().ToUpperInvariant().Replace(' ', '_');

        return new DynamicLedgerTemplate
        {
            Id = input.Id == Guid.Empty ? Guid.NewGuid() : input.Id,
            TenantId = tenantId,
            TemplateCode = code,
            CategoryGroup = string.IsNullOrWhiteSpace(input.CategoryGroup) ? "IT_SERVER_ROOM" : input.CategoryGroup.Trim().ToUpperInvariant(),
            Title = string.IsNullOrWhiteSpace(input.Title) ? code : input.Title.Trim(),
            Emoji = string.IsNullOrWhiteSpace(input.Emoji) ? "📋" : input.Emoji.Trim(),
            IsItOrIsoIsolated = input.IsItOrIsoIsolated,
            DefaultCadence = string.IsNullOrWhiteSpace(input.DefaultCadence) ? "DAILY" : input.DefaultCadence.Trim().ToUpperInvariant(),
            ColumnsJson = string.IsNullOrWhiteSpace(input.ColumnsJson) ? "[]" : input.ColumnsJson,
            SampleRowsJson = string.IsNullOrWhiteSpace(input.SampleRowsJson) ? "[]" : input.SampleRowsJson,
            AutoIncidentOnError = input.AutoIncidentOnError,
            IsActive = true,
            UpdatedAt = DateTimeOffset.UtcNow
        };
    }

    public sealed record LedgerAssetRegistrationInput(
        string? LedgerCode,
        string? Title,
        string? CategoryGroup,
        string? OrgTier,
        string? Classification,
        string? OwnerUnit,
        string? Custodian,
        string? Supervisor,
        string? ApprovalMode,
        string? PolicyCode,
        string? DefaultCadence,
        string? ColumnsJson,
        string? SampleRowsJson);

    /// <summary>
    /// Materializes any Dynamic Ledger into a first-class Information Asset (IsmsUnifiedAsset)
    /// so it inherits TenantId, OrgTier, MaterializedPath, Classification, Custodian, Supervisor,
    /// ApprovalMode (SoD), CRUDAPIE PolicyCode, and SHA-256 AuditSeal in one unified model.
    /// </summary>
    public static IsmsUnifiedAsset BuildDynamicLedgerInformationAsset(Guid tenantId, LedgerAssetRegistrationInput input)
    {
        var code = string.IsNullOrWhiteSpace(input.LedgerCode)
            ? $"LEDGER-{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}"
            : input.LedgerCode.Trim().ToUpperInvariant().Replace(' ', '_');
        var orgTier = string.IsNullOrWhiteSpace(input.OrgTier) ? "ORG" : input.OrgTier.Trim().ToUpperInvariant();
        var title = string.IsNullOrWhiteSpace(input.Title) ? code : input.Title.Trim();
        var category = string.IsNullOrWhiteSpace(input.CategoryGroup) ? "IT_SERVER_ROOM" : input.CategoryGroup.Trim().ToUpperInvariant();
        var classification = string.IsNullOrWhiteSpace(input.Classification) ? "INTERNAL" : input.Classification.Trim().ToUpperInvariant();
        var ownerUnit = string.IsNullOrWhiteSpace(input.OwnerUnit) ? "Phòng CNTT & Vận hành" : input.OwnerUnit.Trim();
        var custodian = string.IsNullOrWhiteSpace(input.Custodian) ? "Cán bộ lập sổ" : input.Custodian.Trim();
        var supervisor = string.IsNullOrWhiteSpace(input.Supervisor) ? "Trưởng bộ phận / KSV" : input.Supervisor.Trim();
        var approvalMode = string.IsNullOrWhiteSpace(input.ApprovalMode) ? "MAKER_CHECKER_PUBLISHER" : input.ApprovalMode.Trim().ToUpperInvariant();
        var policyCode = string.IsNullOrWhiteSpace(input.PolicyCode) ? code : input.PolicyCode.Trim().ToUpperInvariant();
        var cadence = string.IsNullOrWhiteSpace(input.DefaultCadence) ? "DAILY" : input.DefaultCadence.Trim().ToUpperInvariant();

        var attrs = new Dictionary<string, object?>
        {
            ["ledgerCode"] = code,
            ["categoryGroup"] = category,
            ["supervisor"] = supervisor,
            ["approvalMode"] = approvalMode,
            ["policyCode"] = policyCode,
            ["defaultCadence"] = cadence,
            ["columnsJson"] = string.IsNullOrWhiteSpace(input.ColumnsJson) ? "[]" : input.ColumnsJson,
            ["sampleRowsJson"] = string.IsNullOrWhiteSpace(input.SampleRowsJson) ? "[]" : input.SampleRowsJson,
            ["isUnifiedLedgerAsset"] = true
        };

        var attrsJson = JsonSerializer.Serialize(attrs, JsonOpts);
        var sealRaw = $"{tenantId:N}|{orgTier}|{code}|{title}|{custodian}|{supervisor}|{approvalMode}|{policyCode}";
        var seal = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(sealRaw))).ToLowerInvariant();

        return new IsmsUnifiedAsset
        {
            TenantId = tenantId,
            OrgTier = orgTier,
            AssetCode = code,
            AssetType = "INFORMATION",
            SubType = "DYNAMIC_LEDGER",
            MaterializedPath = $"/{orgTier}/INFORMATION/DYNAMIC_LEDGER/{code}",
            Name = title,
            Classification = classification,
            Status = "ACTIVE",
            OwnerUnit = ownerUnit,
            Custodian = custodian,
            Location = orgTier,
            AcquiredDate = DateTime.UtcNow.ToString("yyyy-MM-dd"),
            ControlNote = $"Approval={approvalMode} | Policy={policyCode} | Supervisor={supervisor}",
            AttributesJson = attrsJson,
            LifecycleHistoryJson = JsonSerializer.Serialize(new[]
            {
                new { action = "REGISTERED_AS_INFORMATION_ASSET", at = DateTimeOffset.UtcNow, by = custodian, supervisor, approvalMode }
            }, JsonOpts),
            AuditSeal = seal,
            UpdatedAt = DateTimeOffset.UtcNow
        };
    }
}
