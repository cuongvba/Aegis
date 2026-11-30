# 🌐 SỔ TAY HƯỚNG DẪN TOÀN DIỆN HỆ SINH THÁI AEGISGLOBAL (4 ĐỐI TƯỢNG)
## *Chuẩn Tài Liệu Quốc Tế ISO/IEC/IEEE 26514 & ALDS v1.0 — Dành Cho: Khách Hàng · Người Dùng · Người Quản Lý · Người Quản Trị*

> **Phiên bản Hệ thống**: `AegisGlobal 2026` (*OmniWork OS v4.1 · ISMS ISO 27001 · Dynamic Ledger-as-Asset · SmartForm OS v2.1 · Asset Valuation & Accounting · KaTeX Quantum/Physics & Office Studio*)  
> **Cổng truy cập Web**: `http://localhost:3000` (hỗ trợ **13 ngôn ngữ toàn cầu & RTL** qua `<LanguageSwitcher />`)  
> **Tài liệu chuyên sâu liên kết**: [`AEGIS_SMARTFORM_OS_USER_GUIDE.md`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/docs/manuals/AEGIS_SMARTFORM_OS_USER_GUIDE.md) · [`AEGIS_DYNAMIC_LEDGER_ASSET_ATM_CDM_GUIDE.md`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/docs/manuals/AEGIS_DYNAMIC_LEDGER_ASSET_ATM_CDM_GUIDE.md) · [`AEGIS_OMNIWORK_AND_ISMS_USER_PLAYBOOK.md`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/docs/manuals/AEGIS_OMNIWORK_AND_ISMS_USER_PLAYBOOK.md) · [`AEGIS_OFFICE_FREE_STUDIO_GUIDE.md`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/docs/AEGIS_OFFICE_FREE_STUDIO_GUIDE.md)

---

## 0. BỨC TRANH PHÂN VAI & MA TRẬN QUYỀN TRUY CẬP (`8-BIT CRUDAPIE`)

Mọi quy trình trong **AegisGlobal** vận hành theo nguyên tắc **Phân tách Trách nhiệm (SoD)** và **Chủ quyền Dữ liệu Đa tầng (`Tenant ∩ OU/Group ∩ Role ∩ User`)**:

```mermaid
flowchart LR
    C["1. KHÁCH HÀNG<br/>(NFC CCCD, /cskh, /arena)"] -->|"Yêu cầu / Hồ sơ / Đánh giá"| U["2. NGƯỜI DÙNG / MAKER<br/>(/smart-form, /office-studio, /isms)"]
    U -->|"Hồ sơ số, Sổ IT, Bút toán"| M["3. NGƯỜI QUẢN LÝ / CHECKER<br/>(Kiểm tra, Duyệt SoD, KPI)"]
    M -->|"Giám sát & Phê duyệt"| A["4. NGƯỜI QUẢN TRỊ / ADMIN<br/>(Cây OU, CRUDAPIE, 13-Lang, Docker)"]
    A -.->|"Cấp quyền & Mẫu chuẩn"| U
```

| Vai trò | Kênh thao tác chính | Quyền mặc định (`CRUDAPIE`) | Trách nhiệm cốt lõi |
| :--- | :--- | :--- | :--- |
| **1. Khách hàng** | `/cskh`, Quầy NFC/QR, `/arena` | `C, R` (Tạo yêu cầu, Xem tiến độ) | Cung cấp định danh CCCD, theo dõi dịch vụ, đánh giá CSAT 1–5 sao, học/thi |
| **2. Người dùng (Maker)** | `/smart-form`, `/office-studio`, `/isms` | `C, R, U, I, E` | Lập hồ sơ/hợp đồng, nhập sổ ATM/CDM, soạn công thức & tài liệu, nạp CSV/XLSX |
| **3. Người quản lý (Checker)** | `/smart-form`, `/omniwork`, `/isms` | `R, A, P, E` | Kiểm tra lỗi nghiệp vụ (`Checklist`), duyệt SoD 3 nấc, đối soát khấu hao & KPI |
| **4. Người quản trị (Admin)** | `/isms`, `/smart-form`, Hệ thống | `C, R, U, D, A, P, I, E` | Cấu hình cây OU, 4 nhánh hồ sơ OCP, `VariableAlias`, phân quyền OU/Group, Docker |

---

## PHẦN 1: 👤 DÀNH CHO KHÁCH HÀNG / NGƯỜI THỤ HƯỞNG (CUSTOMER & LEARNER)

### 1.1. Giao dịch 1-Chạm tại Quầy bằng Thẻ CCCD gắn chip (NFC / QR)
* **Mục đích**: Không phải điền giấy tờ thủ công; dữ liệu định danh được xác thực chính xác và tái sử dụng cho mọi giao dịch sau.
* **Ví dụ thực tế**: Khách hàng **Nguyễn Văn An** đến quầy mở tài khoản và ký hợp đồng dịch vụ.
  1. Khách hàng đưa thẻ CCCD gắn chip vào đầu đọc NFC hoặc quét mã QR.
  2. Hệ thống tự động giải mã 7 trường chuẩn (`079092001234|123456789|NGUYEN VAN AN|15081992|NAM|123 NGUYEN HUE Q1 TPHCM|12042022`) và tạo Tài sản Thông tin `CUST-079092001234`.
  3. Toàn bộ Hợp đồng, Phụ lục, Phiếu dịch vụ được điền sẵn họ tên, địa chỉ, số CCCD trong `< 3 giây`.

### 1.2. Gửi Yêu cầu, Tra cứu Tiến độ & Đánh giá Hài lòng trên Cổng CSKH (`/cskh`)
* **Thao tác từng bước**:
  1. Truy cập `http://localhost:3000/cskh` (chọn ngôn ngữ Tiếng Việt/Anh/Nhật/Ả Rập... ở góc phải).
  2. Nhập tiêu đề, mô tả sự cố (VD: *"Thẻ bị nuốt tại ATM Sài Gòn 01"*), nhấn **Gửi yêu cầu** $\rightarrow$ nhận mã phiếu (VD: `CSKH-2026-0088`).
  3. Nhập mã phiếu vào ô **Tra cứu** để xem trạng thái theo thời gian thực (`NEW -> IN_PROGRESS -> RESOLVED`).
  4. Sau khi hoàn tất, chấm điểm **CSAT 1–5 sao** và gửi góp ý.

### 1.3. Học tập & Thi Đấu Trường (`/arena`) với Công thức Khoa học Chuẩn Quốc tế
* Khi làm bài thi hoặc đọc tài liệu khoa học (Toán, Hóa `mhchem`, Vật lý Lượng tử), mọi công thức phức tạp như $\bar{\lambda}_C = \frac{\hbar}{(\hbar\omega/c^2)c} = \frac{c}{\omega}$ hay $\hat{U}^\dagger \hat{U} = \mathbf{I}$ hiển thị sắc nét bằng Vector SVG 0ms qua **KaTeX**.

---

## PHẦN 2: 🧑‍💼 DÀNH CHO NGƯỜI DÙNG / CÁN BỘ THỰC HIỆN (MAKER / GDV / IT OPS / GIÁO VIÊN)

### 2.1. Tạo Biểu Mẫu Động, Biên dịch Mẫu Cũ & Xuất DOCX / XLSX (`/smart-form`)
* **Ví dụ thực tế**: Lập *Hợp đồng Dịch vụ & Bảng kê Tài sản* cho khách hàng **Nguyễn Văn An** với số tiền **1.250.000.000 VND**.
  1. Tại khung **1. Quét CCCD NFC/QR**, nhấn **`Giải mã & Lưu Tài sản KH`** để nạp `CUST-079092001234`.
  2. Tại khung **2. Bảng Danh Sách Động**, thêm dòng dịch vụ (`eKYC SmartAccount | 1008899001 | 0 VND`) và nhấn **`Xem Trước HTML`** hoặc **`Tải File .DOCX`**.
  3. Tại khung **SmartForm v2.0 (HTML5 IR & Cầu nối CSV/XLSX)**:
     - Dán mẫu văn bản cũ có ký pháp `[Biến#Hàm]`:
       `Kính gửi: [Tên đơn vị#INHOA] — Khách hàng: [Họ và tên#INHOA] — Số tiền: [Số tiền#Bằng chữ]`
     - Nhấn **`Biên dịch HTML5 IR & Merge`** $\rightarrow$ Hệ thống chuyển về chuẩn `<span data-aegis-var="..." data-aegis-pipes="...">` và tự động đọc thành chữ: *"Một tỷ hai trăm năm mươi triệu đồng chẵn"*.
     - Nhấn **`Xuất Excel (.xlsx) có =SUM()`** để tải file báo cáo tài chính có sẵn công thức cộng tổng `=SUM(...)`.
  4. Nhấn **`Lưu Tài sản Hồ sơ`** để lưu văn bản vào Kho Tài sản Thông tin (`DOC-YYYYMMDD-XXXX`).

### 2.2. Nạp Dữ liệu Hàng loạt từ File CSV / Excel (`Data Bridge` v2.1)
1. Chuẩn bị file CSV/Excel có các cột `SO_CCCD,HO_TEN,DiaChi` (ví dụ: `079092007777,Pham Van A,Q1`).
2. Dán vào ô CSV hoặc gọi `POST /api/smart-form/data-bridge/upload` (file `.xlsx`) rồi nhấn **`Nạp CSV vào Kho Tài sản`**.
3. Hệ thống tự động **khử trùng trong file**, thực hiện **True Upsert** (thêm mới hoặc cập nhật bản ghi đã có theo mã chính) và lưu bảng chỉ tiêu thành `DATASET_SNAPSHOT` (`DATA-*`).

### 2.3. Ghi tăng Tài sản & Vận hành Sổ ATM/CDM (`/smart-form` & `/isms`)
1. Tại khung **Định lượng, Định giá Tài sản & Bút toán Kế toán** trên `/smart-form`:
   - Nhập `AssetCode = ATM-SG-001`, `OriginalCost = 600000000`, `Months = 60`, `GL Account = 2113`.
   - Nhấn **`Ghi tăng & Định khoản`** $\rightarrow$ Hệ thống tự tạo hồ sơ tài sản và ghi bút toán kép **Nợ `2113` / Có `331` (`600,000,000 VND`)**.
2. Tại `/isms`, mở sổ **`PAY_ATM_CDM`** để ghi nhật ký kiểm tra đầu đọc thẻ, camera, tiếp quỹ hằng ngày; nếu phát hiện lỗi, hệ thống tự sinh phiếu `IT_ISMS_ONLY` chuyển cho Kiểm soát viên.

### 2.4. Soạn thảo Tài liệu & Công thức Chuyên sâu trong `/office-studio`
1. Truy cập `http://localhost:3000/office-studio`.
2. Nhấn biểu tượng $\Sigma$ để mở **Math Formula Studio**, chọn tab **Lượng tử & Vật lý Lý thuyết** (hoặc gõ trực tiếp `\lambdabar`, `\planck`, `\lie`, `\hat{U}^\dagger`, `U^*`, `\ket{\psi}`, `\[...\]`, `\(...\)`).
3. Nhấn **`Chèn vào tài liệu`** (`Ctrl + Enter`) và xuất bản A4 PDF chuẩn xác.

---

## PHẦN 3: 🔍 DÀNH CHO NGƯỜI QUẢN LÝ / KIỂM SOÁT VIÊN (MANAGER / CHECKER / KSV)

### 3.1. Kiểm tra Hồ sơ Số & Cơ chế Chặn Lỗi `CRITICAL` (`/smart-form`)
* **Ví dụ thực tế**: Kiểm soát hồ sơ hợp đồng `DOC-20261125-9CDA` do Giao dịch viên trình lên.
  1. Tại khung **3. Cây Danh Mục Hồ Sơ & Kiểm Tra Lỗi**, chọn hồ sơ `DOC-*` và nhấn **`Chạy Biểu Kiểm Tra`** (`CHK_CONTRACT`).
  2. Nếu phát hiện lỗi nghiêm trọng (VD: *Thiếu chữ ký KSV* hoặc *Không khớp CCCD NFC*), hệ thống tạo `DocumentDefectRecord` và trả về `passedCritical = false`, **tự động khóa không cho phép phê duyệt** cho đến khi khắc phục xong.

### 3.2. Trích Khấu hao Định kỳ, Thanh lý & Đối soát Bút toán Kế toán
1. Tại khung **Định lượng, Định giá Tài sản & Bút toán Kế toán**:
   - Nhấn **`Khấu hao 1 kỳ`** trên `ATM-SG-001` $\rightarrow$ Hệ thống tính chính xác `10,000,000 VND` (theo phương pháp Đường thẳng 60 tháng), giảm `NetBookValue` còn `590,000,000 VND` và tự động ghi bút toán **Nợ `6424` / Có `2141`**.
   - Nhấn **`Xuất CSV Bút toán`** (`GET /api/asset-accounting/journals/export-csv`) để nạp thẳng vào phần mềm kế toán (MISA, FAST, SAP, Core Banking).
2. Khi tài sản/hồ sơ hết hạn lưu trữ, thực hiện chuyển trạng thái tuần tự `ARCHIVE -> DESTROY_SEALED` (`POST /api/smart-form/documents/{id}/lifecycle`) để **niêm phong hủy bỏ SHA-256** (không thể hủy ngang khi tài liệu đang hoạt động).

### 3.3. Phê duyệt Đa tầng SoD & Giám sát KPI (`/omniwork`)
* Kiểm tra nguyên tắc **Maker $\neq$ Checker**: Tài khoản lập phiếu không thể tự duyệt phiếu của chính mình.
* Theo dõi chỉ số **SLA Pause-Aware** (`75%` cảnh báo vàng, `100%` quá hạn đỏ), **MTTR** và **CSAT** trên bảng điều khiển `/omniwork`.

---

## PHẦN 4: 🛡️ DÀNH CHO NGƯỜI QUẢN TRỊ HỆ THỐNG (SYSTEM / TENANT ADMIN)

### 4.1. Khởi tạo Chuẩn Hệ thống & Cây Hồ sơ 4 Nhánh OCP
1. Truy cập `/smart-form`, nhấn **`Nạp Mặc định (Cây, Biểu mẫu, Kiểm tra)`** (`POST /api/smart-form/seed-defaults`) để nạp:
   - **4 nhánh cây hồ sơ OCP**: `EXT_CUSTOMER` (Khách hàng), `PARTNER_VENDOR` (Đối tác), `INTERNAL_OPS` (Tờ trình/Phiếu yêu cầu nội bộ), `HR_PARTY_MEMBER` (Hồ sơ Nhân viên/Đảng viên).
   - **15 ánh xạ biến chuẩn (`VariableAliasMapping`)** và **Biểu kiểm tra mặc định**.
2. Truy cập `/isms`, nhấn **`Nạp 10 Sổ Giám Sát/PCCC/ATM`** để khởi tạo đồng bộ 10 sổ vận hành IT/An toàn/Thanh toán mà không cần sửa code.

### 4.2. Cấu hình & Kiểm thử Ma trận Phân quyền `8-bit CRUDAPIE` theo OU / Group
* Tại khung **Phân quyền 8-bit `CRUDAPIE` (OU / Group)** trên `/smart-form`:
  - Nhập `OU` (VD: `OU_TELLER` có quyền `CRU`) và `Groups` (VD: `GRP_SME_RM` có quyền `CRUD`).
  - Bật/tắt tùy chọn **`Approved Locked (Freeze U/D)`**: khi tài liệu đã phê duyệt, hệ thống tự động tước quyền `Update (U)`, `Delete (D)`, `Import (I)` $\rightarrow$ chỉ còn `CR` (Xem & Tạo bản mới), bảo vệ tuyệt đối tính toàn vẹn chứng từ.

### 4.3. Quản trị Đa ngôn ngữ (13 Thứ tiếng + RTL) & Vận hành Docker Desktop
* **Đổi ngôn ngữ giao diện**: Bấm `<LanguageSwitcher />` ở góc trên phải để chuyển đổi tức thì giữa `vi, en, zh, es, fr, ru, hi, pt, id, lo, ja, ko, ar` (tự động đảo chiều bố cục RTL cho tiếng Ả Rập).
* **Lệnh kiểm định & triển khai chuẩn**:
  - Khởi chạy toàn hệ thống: `docker compose up -d --build`
  - Kiểm tra đồng bộ 13 ngôn ngữ: `pwsh -File scripts/verify-multilang-sync.ps1`
  - Kiểm tra đồng bộ Tài liệu Sống (`0 drift`): `pwsh -File scripts/verify-docs-sync.ps1`
