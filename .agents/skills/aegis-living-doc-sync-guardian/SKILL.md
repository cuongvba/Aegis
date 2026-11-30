---
name: aegis-living-doc-sync-guardian
description: Automated Post-Upgrade Living Documentation Synchronization Guardian for AegisGlobal (ALDS v1.0). Activate after any feature upgrade, new controller, entity, frontend page, or architecture change to synchronize README.md, docs/README.md, docs/INDEX.md, Master Specs, REST_API_REFERENCE.md, and DATA_MODELS.md.
---

# 📜 Aegis Living Doc Sync Guardian (ALDS v1.0 Zero-Drift Protocol)

## Khi nào BẮT BUỘC kích hoạt Skill này
Kích hoạt ngay sau khi hoàn thành bất kỳ nâng cấp nào thuộc một trong các nhóm sau:
1. Thêm hoặc sửa đổi API Controller (`Backend/src/Aegis.API/Controllers/*.cs`).
2. Thêm hoặc sửa đổi Thực thể DB / DDL (`Backend/src/Aegis.Domain/Entities/*.cs`, `DatabasePatcher.cs`).
3. Thêm hoặc sửa đổi Phân hệ Giao diện (`Frontend/src/pages/*`) hoặc chuẩn i18n (`Frontend/src/i18n.ts`).
4. Nâng cấp cơ chế Bảo mật, Phân quyền (`CRUDAPIE`, `SoD`, `Entitlements`), AI Triad hoặc Deployment/Docker.

## Quy trình Đồng bộ 5 Bước Bắt buộc (5-Step Sync Gate)

### Bước 1: Kiểm kê Số liệu Thực tế (Ground-Truth Inventory)
Đếm trực tiếp từ filesystem trước khi ghi bất kỳ con số nào vào tài liệu:
* Số API Controllers (`Backend/src/Aegis.API/Controllers/*.cs`).
* Số Unit Test Suites (`Backend/tests/Aegis.UnitTests/*.cs`).
* Số Frontend Page Modules (`Frontend/src/pages/*`).
* Số ngôn ngữ hỗ trợ (`Frontend/src/i18n.ts`).

### Bước 2: Đồng bộ 3 Cổng Vào (Entry-Point Trinity)
1. **[README.md](file:///d:/Cuong/DuAn/mybank/AegisGlobal/README.md)** (gốc): Cập nhật tóm tắt 5 trụ cột, số liệu thực tế (`Controllers / Tests / Pages / Languages`), và hướng dẫn Docker Quickstart + scripts E2E.
2. **[docs/README.md](file:///d:/Cuong/DuAn/mybank/AegisGlobal/docs/README.md)**: Bảo đảm mọi tài liệu SSoT mới đều có mặt trong cây thư mục kèm nhãn trạng thái (`[CURRENT SSoT]`, `[USER PLAYBOOK]`, `[ROADMAP]`, `[ARCHIVE]`).
3. **[docs/INDEX.md](file:///d:/Cuong/DuAn/mybank/AegisGlobal/docs/INDEX.md)**: Cập nhật liên kết SSoT và scripts kiểm thử mới nhất.

### Bước 3: Đồng bộ Đặc tả Lõi, API, Lược đồ Dữ liệu & AI System Manifest
* Cập nhật hồ sơ phân hệ tương ứng (VD: `AEGIS_ISMS_AND_OMNIWORK_SYSTEM_DOSSIER.md`) theo 5 Trụ cột ALDS v1.0.
* Cập nhật mục mới vào **[REST_API_REFERENCE.md](file:///d:/Cuong/DuAn/mybank/AegisGlobal/docs/api/REST_API_REFERENCE.md)** và **[DATA_MODELS.md](file:///d:/Cuong/DuAn/mybank/AegisGlobal/docs/architecture/DATA_MODELS.md)**.
* Cập nhật tóm tắt & liên kết vào **[AEGIS_UNIFIED_MASTER_SPECIFICATION.md](file:///d:/Cuong/DuAn/mybank/AegisGlobal/docs/AEGIS_UNIFIED_MASTER_SPECIFICATION.md)**.
* Cập nhật nút phân hệ tương ứng (phiên bản, `updated_at`, `code_anchors`, `achieved_results`, `upgrade_advice`) trong đồ thị máy đọc **[AEGIS_SYS_AI_MANIFEST.json](file:///d:/Cuong/DuAn/mybank/AegisGlobal/docs/AEGIS_SYS_AI_MANIFEST.json)**.

### Bước 4: Tách bạch Minh bạch `[IMPLEMENTED]` vs `[TARGET ARCHITECTURE]`
* Tuyệt đối không ghi tính năng `0% code` là đã hoàn thành; mọi tính năng đã xong phải gắn kết quả kiểm thử thực tế đã chạy sau lần sửa cuối.

### Bước 5: Chạy Gate Kiểm chứng Tự động
Thực thi lệnh kiểm chứng bắt buộc trước khi bàn giao:
```pwsh
pwsh -File scripts/verify-docs-sync.ps1
```
Chỉ báo cáo hoàn tất khi script trả về mã thoát `0` (`ALL DOC SYNC CHECKS PASSED`).
