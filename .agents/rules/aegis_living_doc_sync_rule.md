# 📜 AEGIS LIVING DOCUMENTATION SYNCHRONIZATION RULE (ZERO-DRIFT GATE)

> **Phạm vi áp dụng**: Mọi tác vụ nâng cấp mã nguồn Backend, Frontend, Database, Security, hoặc Deployment trong `AegisGlobal`.

## Quy tắc Bắt buộc Sau Mỗi Lần Nâng Cấp
1. **Không để Tài liệu Trôi (Zero Documentation Drift)**: Khi thêm mới hoặc thay đổi Controller, Entity, Frontend Page, i18n Namespace, hoặc Cơ chế Bảo mật, tác tử phải đồng bộ tài liệu trước khi kết thúc tác vụ.
2. **Kích hoạt Skill Chuyên trách**: Đọc và thực thi quy trình 5 bước trong [`aegis-living-doc-sync-guardian/SKILL.md`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/.agents/skills/aegis-living-doc-sync-guardian/SKILL.md).
3. **Điểm vào SSoT Đồng nhất**:
   - [`README.md`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/README.md) (gốc) phải phản ánh đúng số lượng thực tế Controllers, Unit Test Suites, Frontend Modules, và lệnh Docker/E2E.
   - [`docs/README.md`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/docs/README.md) và [`docs/INDEX.md`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/docs/INDEX.md) phải đồng bộ 100% danh mục tài liệu SSoT.
   - [`REST_API_REFERENCE.md`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/docs/api/REST_API_REFERENCE.md) và [`DATA_MODELS.md`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/docs/architecture/DATA_MODELS.md) phải ghi nhận các endpoint và bảng mới.
4. **Kiểm chứng Tự động Bắt buộc**: Chạy `pwsh -File scripts/verify-docs-sync.ps1` và bảo đảm đạt `0` lỗi trước khi báo cáo hoàn thành.
