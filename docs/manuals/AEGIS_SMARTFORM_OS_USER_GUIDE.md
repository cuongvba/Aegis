# 📄 CẨM NANG HƯỚNG DẪN SỬ DỤNG TOÀN DIỆN: AEGIS SMARTFORM OS v2.0
## *Biểu Mẫu Động HTML5 Canonical IR · Quét NFC/QR CCCD · Cầu Nối CSV/XLSX · Kiểm Tra Hồ Sơ & Phân Quyền OU/Group `CRUDAPIE`*

> **Chuẩn tài liệu**: ALDS v1.0 (*Aegis Living Documentation Standard*)  
> **Đường dẫn giao diện**: `/smart-form` (hỗ trợ **13 ngôn ngữ & RTL** qua `<LanguageSwitcher />`)  
> **Đối tượng áp dụng**: **1. Quản trị Hệ thống** · **2. Người Lập / Giao dịch viên (Maker / RM)** · **3. Kiểm soát viên / Kiểm toán (Checker / Inspector)** · **4. Lãnh đạo Phê duyệt & Lưu trữ**  
> **Mã nguồn SSoT liên kết**: [`SmartFormController.cs`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/Backend/src/Aegis.API/Controllers/SmartFormController.cs) · [`SmartFormEngineHelper.cs`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/Backend/src/Aegis.Infrastructure/Services/SmartFormEngineHelper.cs) · [`SmartFormHtml5Transpiler.cs`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/Backend/src/Aegis.Infrastructure/Services/SmartFormHtml5Transpiler.cs) · [`SmartFormDataBridgeHelper.cs`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/Backend/src/Aegis.Infrastructure/Services/SmartFormDataBridgeHelper.cs) · [`SmartFormWorkspacePage.tsx`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/Frontend/src/pages/smartform/SmartFormWorkspacePage.tsx) · [`SmartFormV2BridgePanel.tsx`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/Frontend/src/components/smartform/SmartFormV2BridgePanel.tsx)

---

## 1. BỨC TRANH TỔNG THỂ: LUỒNG VẬN HÀNH 4 VAI TRÒ & VÒNG ĐỜI TÀI LIỆU

**Aegis SmartForm OS v2.0** coi mọi Khách hàng, Đối tác, Nhân sự và Hồ sơ/Hợp đồng sinh ra là **Tài sản Thông tin (`IsmsUnifiedAsset` — `AssetType = INFORMATION`)**, được phân loại trên **Cây Hồ sơ 4 Nhánh OCP**, bảo vệ bởi phân quyền **8-bit `CRUDAPIE` theo OU / Group**, và niêm phong toàn vẹn bằng chuỗi băm **`SHA-256`**.

```mermaid
sequenceDiagram
    autonumber
    actor ADM as 1. Quản trị (Admin)
    actor MK as 2. Giao dịch viên / RM (Maker)
    actor CK as 3. Kiểm soát viên (Checker)
    actor LD as 4. Lãnh đạo (Approver)

    ADM->>ADM: Bước 1: Nạp Mặc định (Cây 4 nhánh, Biểu mẫu, Alias, Biểu kiểm tra) & Cấu hình CRUDAPIE theo OU/Group
    MK->>MK: Bước 2: Quét NFC/QR CCCD 1-chạm hoặc Nạp CSV/XLSX -> Tự động hợp nhất 4 nguồn dữ liệu
    MK->>MK: Bước 3: Biên dịch mẫu [Biến#Hàm] về HTML5 IR, nhập Bảng động & Xuất HTML / DOCX / XLSX
    MK->>CK: Bước 4: Lưu Hồ sơ thành Tài sản Thông tin (DOC-*) & Trình kiểm tra
    CK->>CK: Bước 5: Chạy Biểu kiểm tra -> Ghi nhận Lỗi (Defect CRITICAL chặn duyệt nếu chưa sửa)
    LD->>LD: Bước 6: Phê duyệt khóa (APPROVED_LOCKED -> tước quyền U/D/I) -> Lưu trữ -> Hủy bỏ niêm phong SHA-256
```

---

## 2. HƯỚNG DẪN CHI TIẾT THEO TỪNG VAI TRÒ TẠI `/smart-form`

### Vai trò 1: 👤 QUẢN TRỊ HỆ THỐNG (SYSTEM / TENANT ADMIN)
**Mục tiêu**: Khởi tạo danh mục chuẩn, từ điển biến cũ, cây hồ sơ và ma trận quyền `CRUDAPIE`.

1. **Khởi tạo 1-Chạm**:
   - Truy cập `/smart-form`, nhấn nút **`Nạp Mặc định (Cây, Biểu mẫu, Kiểm tra)`** (`POST /api/smart-form/seed-defaults`).
   - Hệ thống tự động nạp vào PostgreSQL:
     - **Cây Hồ sơ 4 Nhánh OCP**:
       1. `EXT_CUSTOMER`: Khách hàng & Dịch vụ Ngoài (`CUSTOMER -> PROFILE -> CONTRACT -> SUB_CONTRACT -> VOUCHER -> REPORT`).
       2. `PARTNER_VENDOR`: Đối tác & Hợp đồng Hợp tác (`PARTNER_CONTRACT`, `CO_SERVICE_APPENDIX`).
       3. `INTERNAL_OPS`: Tài liệu Nội bộ (`PROPOSAL_FORM` Tờ trình, `REQUEST_FORM` Phiếu yêu cầu, `DECISION`).
       4. `HR_PARTY_MEMBER`: Hồ sơ Nhân sự & Đảng viên (`EMPLOYEE_PROFILE`, `PARTY_MEMBER_PROFILE`).
     - **15 Biến Ánh xạ Chuẩn (`VariableAliasMapping`)**: Tự động hiểu `[Họ và tên]`, `«SO_CCCD»`, `[Số tiền]`, `[Tên đơn vị]`...
     - **Biểu Kiểm tra Mặc định (`CHK_CONTRACT`, ...)** với phân cấp lỗi `CRITICAL / MAJOR / MINOR`.
2. **Kiểm thử & Cấu hình Quyền `CRUDAPIE` theo OU / Group**:
   - Tại khung **Phân quyền 8-bit `CRUDAPIE` (OU / Group)** trên `/smart-form`, nhập `OU` (VD: `OU_TELLER`) và `Groups` (VD: `GRP_SME_RM,GRP_OPS`).
   - Nhấn **`Evaluate CRUDAPIE`** (`POST /api/smart-form/permissions/check`):
     - Nếu chưa khóa duyệt: hệ thống hợp nhất quyền theo OU + Group (VD: `CRUD`).
     - Khi tick **`Approved Locked (Freeze U/D)`**: hệ thống tự động tước bỏ quyền `Update (U)`, `Delete (D)`, `Import (I)` — chỉ giữ lại `CR` (Xem/Tạo bản mới), bảo vệ chứng từ đã ký không thể bị sửa lén.

---

### Vai trò 2: 🧑‍💼 NGƯỜI LẬP / GIAO DỊCH VIÊN / RM (MAKER)
**Mục tiêu**: Tiếp nhận khách hàng trong 3 giây, sinh hợp đồng/báo cáo chuẩn DOCX/XLSX/HTML5 và lưu vào Kho Tài sản Thông tin.

#### Cách A: Tiếp nhận Khách hàng 1-Chạm qua NFC / QR CCCD
1. Tại khung **1. Quét CCCD NFC / QR (1-Chạm)**, quét mã QR trên thẻ CCCD gắn chip (chuỗi 7 trường chuẩn: `CCCD|CMND|Họ tên|Ngày sinh|Giới tính|Địa chỉ|Ngày cấp`) hoặc đọc chip NFC JSON.
2. Nhấn **`Giải mã & Lưu Tài sản KH`** (`POST /api/smart-form/nfc-cccd/parse`):
   - Hệ thống tự động giải mã, điền vào các ô `Customer.FullName`, `Customer.CccdNumber`, `Customer.Address`.
   - Đồng thời **upsert vào Kho Tài sản Thông tin** với mã `CUST-{CCCD}` (`SubType = CUSTOMER_PROFILE`) để mọi giao dịch sau không phải nhập lại.

#### Cách B: Nạp Hàng loạt từ File CSV / Excel (`CSV/XLSX Data Bridge`)
1. Tại khung **SmartForm v2.0 — Chuẩn HTML5 IR & Cầu nối CSV/XLSX**, dán nội dung CSV (hoặc kết nối bảng Excel) có các cột như `SO_CCCD,HO_TEN,DiaChi` hoặc `ChiTieu,DauNam,CuoiNam`.
2. Nhấn **`Nạp CSV vào Kho Tài sản`** (`POST /api/smart-form/data-bridge/ingest`):
   - Hệ thống tự băm chữ ký cột (`HeaderSignatureHash`), đối chiếu `VariableAliasMapping`, lưu `DataMappingProfile` để lần sau nhận diện tự động và nạp thẳng vào `IsmsUnifiedAsset`.

#### Cách C: Biên dịch Mẫu Cũ `[Biến#Hàm]` về Chuẩn HTML5 IR & Xuất DOCX / XLSX
1. **Sử dụng bảng ký pháp hỗ trợ sẵn**:

| Cú pháp mẫu cũ | Chuẩn HTML5 IR sau biên dịch | Kết quả hiển thị thực tế |
| :--- | :--- | :--- |
| `[Họ và tên#INHOA]` | `<span data-aegis-var="Customer.FullName" data-aegis-pipes="INHOA">` | `NGUYỄN VĂN AN` |
| `[Số tiền#Bằng chữ]` | `<span data-aegis-var="Contract.Amount" data-aegis-pipes="BANG_CHU">` | `Một tỷ hai trăm năm mươi triệu đồng chẵn` |
| `«SO_CCCD»` / `MERGEFIELD` | `<span data-aegis-var="Customer.CccdNumber">` | `079092001234` |
| `[Số CCCD#CHE(4)]` | `<span data-aegis-var="Customer.CccdNumber" data-aegis-pipes="CHE(4)">` | `********1234` |
| `[Ngày ký#NGAY_CHU]` | `<span data-aegis-var="..." data-aegis-pipes="NGAY_CHU">` | `ngày 25 tháng 11 năm 2026` |

2. **Thao tác xuất bản**:
   - Nhấn **`Biên dịch HTML5 IR & Merge`** để xem trước HTML5 đã xử lý pipe tiếng Việt.
   - Tại khung **2. Bảng Danh Sách Động**, thêm dòng dịch vụ/chỉ tiêu (`+ Thêm Dòng`) rồi nhấn:
     - **`Xem Trước HTML`** (`POST /api/smart-form/render`)
     - **`Tải File .DOCX`** (xuất file Word chuẩn OpenXML qua NPOI XWPF)
     - **`Xuất Excel (.xlsx) có =SUM()`** (`POST /api/smart-form/render-v2` với `outputFormat="XLSX"`, tự động sinh dòng `Tổng cộng` dùng công thức Excel thật `=SUM(...)`).
   - Nhấn **`Lưu Tài sản Hồ sơ`** (`POST /api/smart-form/documents`) để ghi nhận văn bản thành `IsmsUnifiedAsset` (mã `DOC-YYYYMMDD-XXXX`).

---

### Vai trò 3: 🔍 KIỂM SOÁT VIÊN / KIỂM TOÁN NGHIỆP VỤ (CHECKER)
**Mục tiêu**: Đối chiếu hồ sơ số với Biểu kiểm tra nghiệp vụ và kiểm soát lỗi trước khi phê duyệt.

1. Tại khung **3. Cây Danh Mục Hồ Sơ & Kiểm Tra Lỗi**, chọn hồ sơ `DOC-*` vừa tạo.
2. Nhấn **`Chạy Biểu Kiểm Tra`** (`POST /api/smart-form/documents/{assetId}/inspect`).
3. **Cơ chế chặn thông minh**:
   - Nếu có tiêu chí không đạt ở mức **`CRITICAL`** (ví dụ: *Thiếu chữ ký KSV*, *Lệch thông tin CCCD/NFC*), hệ thống ghi nhận `DocumentDefectRecord`, trả về `passedCritical = false` và **chặn không cho phát hành/phê duyệt** cho tới khi khắc phục.

---

### Vai trò 4: 🏛️ LÃNH ĐẠO PHÊ DUYỆT, LƯU TRỮ & HỦY BỎ TÀI LIỆU
**Mục tiêu**: Đóng băng chứng từ sau khi duyệt, quản lý lưu trữ và hủy bỏ hợp lệ khi hết hạn.

1. Gọi `POST /api/smart-form/documents/{assetId}/lifecycle` theo tuần tự vòng đời:
   - `SUBMIT_REVIEW` $\rightarrow$ `IN_REVIEW` (Trình duyệt)
   - `APPROVE_LOCK` $\rightarrow$ `APPROVED_LOCKED` (Phê duyệt & **tự động khóa quyền `U/D/I`** trong `CRUDAPIE`)
   - `ARCHIVE` $\rightarrow$ `ARCHIVED` (Đưa vào Kho Lưu trữ)
   - `REQUEST_DISPOSAL` / `DESTROY_SEALED` $\rightarrow$ `DESTROYED_SEALED` (**Hủy bỏ niêm phong SHA-256**: giữ lại dấu vết kiểm toán bất biến `AuditSeal` và lý do hủy, không thể hủy ngang khi tài liệu đang `ACTIVE`).

---

## 3. BẢNG TRA CỨU NHANH REST API SMARTFORM OS v2.0

| Chức năng | Method & Endpoint | Ghi chú |
| :--- | :--- | :--- |
| Nạp dữ liệu chuẩn | `POST /api/smart-form/seed-defaults` | Cây 4 nhánh, Mẫu, Alias, Checklist |
| Giải mã NFC/QR CCCD | `POST /api/smart-form/nfc-cccd/parse` | Upsert `CUST-{CCCD}` vào `IsmsAssets` |
| Biên dịch mẫu cũ $\rightarrow$ HTML5 | `POST /api/smart-form/transpile-html5` | `[Biến#Hàm]`, `«...»`, `MERGEFIELD`, `{{...}}` |
| Render HTML / DOCX / XLSX | `POST /api/smart-form/render` & `/render-v2` | Hỗ trợ Pipe `BANG_CHU`, `INHOA`, `=SUM()` |
| Hợp nhất 4 nguồn ngữ cảnh | `POST /api/smart-form/context/resolve` | `Org` + `Partner` + `Customer` + `Staff` |
| Nạp & Map CSV/XLSX | `POST /api/smart-form/data-bridge/profile-csv` & `/ingest` | Tự gợi ý cột & lưu `DataMappingProfile` |
| Tạo & Kiểm tra Hồ sơ | `POST /api/smart-form/documents` & `/{id}/inspect` | Sinh `DocumentDefectRecord` |
| Vòng đời & Hủy bỏ | `POST /api/smart-form/documents/{id}/lifecycle` | `ARCHIVE -> DESTROY_SEALED` + `AuditSeal` |
| Kiểm tra quyền OU/Group | `POST /api/smart-form/permissions/check` | 8-bit `CRUDAPIE` + `IsApprovedLocked` |
| Upload `.xlsx` / `.csv` | `POST /api/smart-form/data-bridge/upload` | Đọc trực tiếp Excel (NPOI) & CSV |
| Định lượng & Định giá Tài sản | `GET/POST /api/asset-accounting/profiles` | `OriginalCost`, `NBV`, `FairValue`, GL `2113/2141/6424` |
| Khấu hao & Thanh lý Kế toán | `POST /api/asset-accounting/profiles/{code}/depreciate` & `/dispose` | Sinh bút toán kép `MONTHLY_DEPRECIATION` / `ASSET_DISPOSAL` |
| Sổ Bút toán & Xuất CSV | `GET /api/asset-accounting/journals` & `/export-csv` | Chuẩn đối soát MISA / FAST / SAP / Core |

---

## 4. ĐỊNH LƯỢNG, ĐỊNH GIÁ TÀI SẢN & CẦU NỐI KẾ TOÁN (`/api/asset-accounting/*`)

1. **Ghi tăng & Định khoản Tài sản** *(tại khung **Định lượng, Định giá Tài sản & Bút toán Kế toán** trên `/smart-form`)*:
   - Nhập `AssetCode` (VD: `ATM-SG-001`), `OriginalCost` (Nguyên giá), `UsefulLifeMonths` (60 tháng), `GlAssetAccount` (`2113`), nhấn **`Ghi tăng & Định khoản`**.
   - Hệ thống tự động tạo `AssetFinancialProfile` (`NetBookValue = OriginalCost`) và sinh bút toán kép **Nợ `2113` / Có `331`** gắn `AuditSeal` SHA-256.
2. **Trích Khấu hao 1 kỳ & Thanh lý**:
   - Nhấn **`Khấu hao 1 kỳ`** (`STRAIGHT_LINE`, `DECLINING_BALANCE`, `UNITS_OF_PRODUCTION`, hoặc `NO_DEPRECIATION`) $\rightarrow$ tự động cập nhật `NetBookValue` và ghi bút toán **Nợ `6424` / Có `2141`**.
   - Các biến `{{Asset.OriginalCost}}`, `{{Asset.NetBookValue}}`, `{{Asset.FairMarketValue}}` tự động sẵn sàng cho SmartForm đọc thành chữ (`[Asset.NetBookValue#Bằng chữ]`), hoặc xuất CSV bút toán qua **`Xuất CSV Bút toán`**.
3. **Nạp dữ liệu CSV/XLSX An toàn (v2.1)**:
   - `POST /api/smart-form/data-bridge/ingest` tự động khử trùng trong nội bộ file (`duplicateInFileCount`), thực hiện **True Upsert** (`insertedCount`, `updatedCount`) theo mã chính, và lưu bảng chỉ tiêu thành `DATASET_SNAPSHOT` (`DATA-*`) để tái sử dụng.
