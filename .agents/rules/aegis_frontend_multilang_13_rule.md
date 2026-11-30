# 🌐 AEGIS GLOBAL FRONTEND MULTILANG & RTL MANDATORY RULE (13 LANGUAGES)

> **Phạm vi áp dụng**: Mọi trang (`Frontend/src/pages/**`) và component (`Frontend/src/components/**`, `Frontend/src/widgets/**`) mới tạo hoặc chỉnh sửa trên Frontend.

## 4 Điều Luật Bắt Buộc Khi Triển Khai UI Mới

1. **Zero Hard-Coded UI Text (Cấm chữ cứng trong JSX)**:
   - Mọi nhãn, tiêu đề, placeholder, nút bấm, thông báo lỗi/toast và trạng thái hiển thị cho người dùng **BẮT BUỘC** đi qua `useTranslation('<namespace>')` và `t('...')`.
   - Mọi trang độc lập (Standalone Page) phải gắn `<LanguageSwitcher />` từ [`LanguageSwitcher.tsx`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/Frontend/src/widgets/app-header/LanguageSwitcher.tsx).

2. **Chuẩn Key Theo Tiếng Anh (`EN Canonical Keys`) & Bắt Buộc Có `EN + VI` Để Test Ngay**:
   - Tên key trong JSON **BẮT BUỘC** đặt theo tiếng Anh chuẩn, có phân cấp rõ ràng (`section.element`, VD: `kpi.totalTasks`, `cskh.submitBtn`), **cấm đặt key bằng tiếng Việt không dấu**.
   - Khi triển khai tính năng UI mới, nếu chưa kịp dịch đủ cả 13 ngôn ngữ (`vi, en, zh, es, fr, ru, hi, pt, id, lo, ja, ko, ar`), **TỐI THIỂU BẮT BUỘC** phải tạo/cập nhật đồng bộ 2 tệp:
     - `Frontend/public/locales/en/<ns>.json` (Key & giá trị chuẩn tiếng Anh)
     - `Frontend/public/locales/vi/<ns>.json` (Dịch tiếng Việt để kiểm thử ngay)
   - Đăng ký `<ns>` vào mảng `ns` trong [`Frontend/src/i18n.ts`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/Frontend/src/i18n.ts). Cơ chế `fallbackLng: { default: ['en', 'vi'] }` sẽ tự động bảo đảm 11 ngôn ngữ còn lại không bao giờ hiển thị key thô.

3. **Tương Thích RTL & Định Dạng Đa Quốc Gia**:
   - Dùng CSS logical properties của Tailwind (`ms-`, `me-`, `ps-`, `pe-`, `text-start`, `start-0`, `end-0`) thay vì `ml-`/`mr-`/`text-left` để giao diện tiếng Ả Rập (`ar`, `dir="rtl"`) không bị vỡ bố cục.
   - Dùng `i18n.language` cho định dạng ngày/số thay vì hard-code `'vi-VN'`.

4. **Cổng Kiểm Chứng Tự Động (Bắt Buộc Trước Khi Bàn Giao)**:
   ```pwsh
   pwsh -File scripts/verify-multilang-sync.ps1
   ```
   - Không được báo cáo hoàn thành UI mới nếu `verify-multilang-sync.ps1` chưa trả về `0`.
