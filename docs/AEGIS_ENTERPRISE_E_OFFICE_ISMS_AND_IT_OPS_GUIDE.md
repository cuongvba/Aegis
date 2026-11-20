# 🛡️ AEGIS ENTERPRISE E-OFFICE, ISMS ISO/IEC 27001:2022 & IT OPS GUIDE

> **Phạm vi**: Hồ sơ Kiến trúc Sống & Sổ tay Vận hành cho khối **Điều hành Văn bản, Sổ sách IT, An toàn Thông tin ISO/IEC 27001:2022, Két Mật khẩu 2FA & Ứng dụng Di động IT (`/m/it-ops`)**  
> **Cập nhật**: `2026-11-19` | **Chuẩn Tài liệu**: ALDS v1.0

---

## 1. Kiến trúc Hợp nhất & Điều hướng UI Mới
- **Mặt tiền 6 Kiệt tác Hợp nhất**: [`PersonaEntryPortals.tsx`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/Frontend/src/pages/landing/components/PersonaEntryPortals.tsx) & [`HeroSection.tsx`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/Frontend/src/pages/landing/components/HeroSection.tsx) (`/`).
- **Trung tâm Điều phối 4 Sứ mệnh Lạc Hồng (`/mission-hub`)**: [`LacHongMissionHubPage.tsx`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/Frontend/src/pages/hub/LacHongMissionHubPage.tsx).
- **Header Tinh gọn & Mega-Menu 2 Cột "Không gian làm việc"**: [`NavMenu.tsx`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/Frontend/src/widgets/app-header/NavMenu.tsx), [`AppHeader.tsx`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/Frontend/src/widgets/app-header/AppHeader.tsx), [`WorkspaceDropdown.tsx`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/Frontend/src/widgets/app-header/WorkspaceDropdown.tsx) — phân tách 2 cột *Giáo dục & Sáng tạo* vs. *Văn phòng • Điều hành • ISO 27001*, chống tràn ngang màn hình.

---

## 2. Luồng Công văn 7 Pha AI Auto-Pilot & Xác thực TOTP 2FA (`/dispatches`)
- **Backend**: [`OfficialDispatchController.cs`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/Backend/src/Aegis.API/Controllers/OfficialDispatchController.cs), [`DispatchWorkflowHelper.cs`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/Backend/src/Aegis.Infrastructure/Services/DispatchWorkflowHelper.cs).
- **Frontend**: [`OfficialDispatchPage.tsx`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/Frontend/src/pages/dispatch/OfficialDispatchPage.tsx), [`DispatchTotpModal.tsx`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/Frontend/src/components/dispatch/DispatchTotpModal.tsx), [`dispatchWorkflowApi.ts`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/Frontend/src/components/dispatch/dispatchWorkflowApi.ts).
- **Tính năng cốt lõi**:
  - 7 pha khép kín: Nhập OCR $\rightarrow$ Trình xử lý $\rightarrow$ Lãnh đạo Bút phê $\rightarrow$ Phân công (tự đồng bộ `/work-ledger` + Google Calendar) $\rightarrow$ Báo cáo $\rightarrow$ Đánh giá $\rightarrow$ Chốt điểm KPI bất biến (`EVALUATED_LOCKED`).
  - **AI Auto-Pilot (`POST /api/dispatches/{id}/autopilot`)**: Tự tính hạn SLA (`HOA_TOC` +1 ngày làm việc, `KHAN` +3 ngày, `THUONG` +7 ngày), gợi ý đơn vị chủ trì, soạn bút phê, mẫu báo cáo & dự báo KPI.
  - **Bảo vệ TOTP 2FA (RFC 6238)**: Tái sử dụng `TotpSecurityHelper` + mã hóa AES-256-GCM; khi bật 2FA, mọi bước chuyển trạng thái yêu cầu mã 6 số và ghi vết `[TOTP-2FA Verified]` vào `AuditHistory`.

---

## 3. Asset-First ISMS ISO/IEC 27001:2022 & Sổ Sách IT Liên Hoàn (`/isms`, `/work-ledger`)
- **Danh mục Đủ 93 Controls Annex A**: [`Iso27001AnnexACatalog.cs`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/Backend/src/Aegis.Infrastructure/Services/Iso27001AnnexACatalog.cs) (`A.5` [37], `A.6` [8], `A.7` [14], `A.8` [34]).
- **Import `DanhMucTaiSanCNTT.xlsx` (Mẫu 01–04)**: [`ItAssetExcelParser.cs`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/Backend/src/Aegis.Infrastructure/Services/ItAssetExcelParser.cs) đọc 4 sheet (`Mau01_DMHTTT`, `Mau02_TSPM`, `Mau 03_TSVL`, `Mau 04_TSTT`) qua NPOI; tự động phát hiện thiết bị hết bảo hành để mở Rủi ro `A.7.13` + đẩy task `/work-ledger`, và tự động xác minh **`A.5.9`**, **`A.5.12`**, **`A.5.34`**.
- **6 Mẫu Sổ IT Chuẩn Đơn vị** ([`smartLedgerRegistry.ts`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/Frontend/src/components/ledger/smartLedgerRegistry.ts), [`SmartLedgerPage.tsx`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/Frontend/src/pages/ledger/SmartLedgerPage.tsx)):
  - `PMC_SERVER_ROOM` (Nhật ký Phòng Máy chủ PMC-01 $\rightarrow$ `A.7.1`, `A.7.2`, `A.7.5`)
  - `MPD_GENERATOR` (Nhật ký Máy phát điện MPĐ $\rightarrow$ `A.7.11`, `A.5.30`)
  - `IT_DEVICE_GATE` (Mang Thiết bị Vào/Ra Mẫu 01/04 $\rightarrow$ `A.7.9`, `A.7.10`)
  - `IT_MAINTENANCE` (Bảo trì, Bảo hành BTBH01/02 $\rightarrow$ `A.7.13`)
  - `IT_HANDOVER_INSTALL` (Giao nhận, Xuất nhập & Lắp đặt Mẫu 02)
  - `DOC_VAULT_LOG` (Nhật ký Kho Chứng từ Kho CT $\rightarrow$ `A.5.33`)
- **Động cơ Tự động Liên hoàn**: [`ItLedgerAutomationHelper.cs`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/Backend/src/Aegis.Infrastructure/Services/ItLedgerAutomationHelper.cs), [`IsmsController.cs`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/Backend/src/Aegis.API/Controllers/IsmsController.cs), [`IsmsGovernancePage.tsx`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/Frontend/src/pages/isms/IsmsGovernancePage.tsx), [`ItAutomationPanel.tsx`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/Frontend/src/components/isms/ItAutomationPanel.tsx).
  - Check-in Phòng Máy chủ tự động ghi `PMC_SERVER_ROOM` + `IT_DEVICE_GATE` + `IT_MAINTENANCE`.
  - Vòng đời Tài sản (`POST /api/isms/assets/{id}/lifecycle-event`) tự động cập nhật hồ sơ gốc (`LifecycleHistory`, `Location`, `Owner`) và ghi các sổ liên quan + niêm phong **SHA-256**.

---

## 4. Két Tài khoản, Vòng đời Mật khẩu & App Mobile IT (`/app-vault`, `/m/it-ops`)
- **Backend**: [`AppVaultController.cs`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/Backend/src/Aegis.API/Controllers/AppVaultController.cs), [`AppVaultHelper.cs`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/Backend/src/Aegis.Infrastructure/Services/AppVaultHelper.cs).
- **Frontend & Mobile**: [`AppVaultPage.tsx`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/Frontend/src/pages/vault/AppVaultPage.tsx), [`appVaultApi.ts`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/Frontend/src/components/vault/appVaultApi.ts), [`MobileItVaultPmcPage.tsx`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/Frontend/src/mobile/pages/MobileItVaultPmcPage.tsx).
- **Bảo mật & Tiện ích**:
  - Quản trị Danh mục Ứng dụng (`URI`, `GovernancePolicy`, `RotationDays`, `RelatedAppCodes` liên kết hệ thống).
  - Mã hóa mật khẩu **AES-256-GCM**; `GET /api/app-vault/accounts` không bao giờ trả mật khẩu rõ; bắt buộc xác thực **TOTP 2FA (RFC 6238)** khi giải mã xem mật khẩu (`/reveal`), kèm nhắc lịch đổi mật khẩu trên Google Calendar và bản Mobile PWA `/m/it-ops`.

---

## 5. Bằng chứng Kiểm thử Khoanh vùng (Verified `2026-11-19`)
- [`DispatchWorkflowHelperTests.cs`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/Backend/tests/Aegis.UnitTests/DispatchWorkflowHelperTests.cs): **5/5 Passed**.
- [`IsmsGovernanceHelperTests.cs`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/Backend/tests/Aegis.UnitTests/IsmsGovernanceHelperTests.cs): **7/7 Passed**.
- **TypeScript (`npx tsc -b`)**: **0 lỗi**.
- **Live Docker Verification (`http://localhost:3000`)**: Đã xác minh import thực tế 39 tài sản từ `DanhMucTaiSanCNTT.xlsx`, Check-in Phòng Máy chủ liên hoàn 3 sổ, Vòng đời tài sản `BRCD140009`, AppVault AES-256-GCM + chặn `403` khi thiếu 2FA, và `/m/it-ops` HTTP **200**.
