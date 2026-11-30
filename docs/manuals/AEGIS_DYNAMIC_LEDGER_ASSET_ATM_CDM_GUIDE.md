# 🏧 CẨM NANG VẬN HÀNH TOÀN DIỆN: SỔ THEO DÕI ≡ TÀI SẢN THÔNG TIN ĐỘNG (`DYNAMIC LEDGER-AS-ASSET`)
## *Ví Dụ Thực Chiến: Thiết Lập & Khai Thác Sổ Theo Dõi Hệ Thống Máy `ATM / CDM` Cho 4 Đối Tượng*

> **Chuẩn tài liệu**: ALDS v1.0 (*Aegis Living Documentation Standard*)  
> **Đối tượng áp dụng**: **1. Quản trị Hệ thống** · **2. Người Thực Hiện (Cán bộ IT / Tổ ATM)** · **3. Người Kiểm Soát (KSV / Trưởng bộ phận)** · **4. Lãnh Đạo Đánh Giá (Giám đốc / CISO)**  
> **Mã nguồn SSoT liên kết**: [`DynamicLedgerRegistryHelper.cs`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/Backend/src/Aegis.Infrastructure/Services/DynamicLedgerRegistryHelper.cs) · [`IsmsController.cs`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/Backend/src/Aegis.API/Controllers/IsmsController.cs) · [`IsmsItLedgerViewer.tsx`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/Frontend/src/components/isms/IsmsItLedgerViewer.tsx) · [`OmniWorkGovernanceSection.tsx`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/Frontend/src/components/omniwork/OmniWorkGovernanceSection.tsx)

---

## 1. BỨC TRANH TỔNG THỂ: LUỒNG PHỐI HỢP 4 VAI TRÒ TRÊN MỘT SỔ `ATM / CDM`

Thay vì phải lập trình lại mỗi khi ngân hàng/doanh nghiệp phát sinh sổ theo dõi mới (*ATM/CDM, POS, Xếp hàng SmartForm, Camera, PCCC, Điện/UPS...*), **AegisGlobal** coi mỗi cuốn sổ là một **Tài sản Thông tin (`AssetType = INFORMATION`, `SubType = DYNAMIC_LEDGER`)** lưu hoàn toàn trong PostgreSQL (`jsonb`), thừa hưởng trọn vẹn phân cấp `Tenant / OrgTier`, `CRUDAPIE 8-bit`, `SoD 3 nấc` và chuỗi băm `SHA-256`.

```mermaid
sequenceDiagram
    autonumber
    actor ADM as 1. Quản trị Hệ thống (Admin)
    actor EXE as 2. Người Thực Hiện (IT / Tổ ATM)
    actor KSV as 3. Người Kiểm Soát (KSV)
    actor LD as 4. Lãnh Đạo (Giám đốc / CISO)

    ADM->>ADM: Bước 1: Mở /isms -> Nạp Mẫu Sổ DB hoặc Tạo Mẫu PAY_ATM_CDM + Gán Tài sản & Quyền CRUDAPIE
    EXE->>EXE: Bước 2: Mở Sổ PAY_ATM_CDM -> Nhập nhật ký kiểm tra đầu đọc thẻ, khay tiền, camera, tiếp quỹ
    EXE-->>KSV: Nếu phát hiện lỗi (VD: kẹt thẻ / lệch quỹ) -> Tự tạo phiếu IT_ISMS_ONLY & trình KSV
    KSV->>KSV: Bước 3: Đối chiếu bằng chứng ảnh/GPS, kiểm soát chéo (Checker != Maker) -> Duyệt hoặc Từ chối
    LD->>LD: Bước 4: Lãnh đạo Phê duyệt cuối (Publish & Lock SHA-256) & Đọc Dashboard KPI (SLA, MTTR, FinOps ROI)
```

---

## 2. HƯỚNG DẪN CHI TIẾT THEO TỪNG ĐỐI TƯỢNG (VÍ DỤ THỰC TẾ: SỔ `PAY_ATM_CDM`)

### Vai trò 1: 👤 NGƯỜI QUẢN TRỊ HỆ THỐNG (SYSTEM / TENANT ADMIN)
**Mục tiêu**: Khởi tạo cuốn sổ `PAY_ATM_CDM` từ Database (0 dòng code), gắn chủ quyền `Tenant / OrgTier`, chỉ định Người quản lý (`Custodian`), Người giám sát (`Supervisor`), luồng duyệt `SoD` và phân quyền `CRUDAPIE`.

#### Bước 1.1: Nạp sẵn hoặc Tạo Mẫu Sổ Động `PAY_ATM_CDM`
1. Truy cập `/isms` $\rightarrow$ Chọn phân hệ **`1. Vận hành IT & Sổ Nhật ký IT Bảo mật`**.
2. Tại khung **Sổ Theo Dõi Chuyên Đề (`IsmsItLedgerViewer`)**:
   - **Cách nhanh (1-Chạm)**: Bấm nút **`Nạp 10 Sổ Giám Sát/PCCC/ATM`** (`POST /api/isms/ledger-templates/seed-ops`). Hệ thống tự động nạp vào DB 10 mẫu sổ (gồm `SURV_CAMERA`, `SURV_ALARM`, `SAFE_PCCC`, `SAFE_PUMP`, `SAFE_HVAC`, `SAFE_POWER`, `SAFE_DISPLAY_BOARD`, `PAY_QUEUE_SMARTFORM`, **`PAY_ATM_CDM`**, `PAY_POS`).
   - **Cách tùy biến mở rộng vô hạn**: Bấm **`+ Mẫu Sổ DB`** nếu muốn tạo biến thể riêng (VD: `PAY_ATM_OFFSITE`) với cột tùy chọn theo cú pháp `key:Nhãn:kiểu` (VD: `date:Ngày kiểm tra:date, terminalId:Mã máy ATM:text, hardware:Đầu đọc/Camera:status, cashStatus:Tiếp quỹ:status, operator:Tổ ATM:text`) rồi bấm **`Lưu Mẫu DB`**.

#### Bước 1.2: Đăng ký Sổ thành Tài sản Thông tin (`INFORMATION / DYNAMIC_LEDGER`) & Gắn Quyền `CRUDAPIE`
* Khi bấm **`Mở Sổ`**, hệ thống tự động gọi `POST /api/isms/ledger-assets/register` để tạo bản ghi `IsmsUnifiedAsset` trong bảng `IsmsAssets`:
  - `AssetCode`: `PAY_ATM_CDM` · `AssetType`: `INFORMATION` · `SubType`: `DYNAMIC_LEDGER`
  - `OrgTier`: `BR_L1` (Chi nhánh Cấp 1) · `MaterializedPath`: `/BR_L1/INFORMATION/DYNAMIC_LEDGER/PAY_ATM_CDM`
  - `Classification`: `CONFIDENTIAL` (tự động cô lập bảo mật trong `/isms`, không lộ ra `/work-ledger`)
  - `Custodian`: `GDV-01 / Tổ ATM` · `Supervisor`: `KSV-01 / Trưởng phòng Ngân quỹ`
  - `ApprovalMode`: `MAKER_CHECKER_PUBLISHER` (`GDV → KSV → Lãnh đạo`)
* **Bằng chứng xác thực Live trên Docker (`http://localhost:3000`)**:
  ```text
  Registered=PAY_ATM_CDM Type=INFORMATION/DYNAMIC_LEDGER Org=BR_L1 Seal=24574b0edd1c
  ```
* **Thiết lập Phân quyền 8-bit `CRUDAPIE` (tại `/omniwork` $\rightarrow$ Mục `9. Phê Duyệt Đa Tầng CRUDAPIE`)**:
  - Kế thừa từ `TENANT_ROOT → PAYMENT_TERMINALS → PAY_ATM_CDM`:
    - `Tổ ATM / IT (Maker)`: `CRUIE` (*Create, Read, Update, Import, Export* — **không có** `Approve/Publish/Delete`).
    - `KSV (Checker)`: `RA` (*Read, Approve*).
    - `Lãnh đạo (Publisher)`: `RP` (*Read, Publish*).

---

### Vai trò 2: 🛠️ NGƯỜI THỰC HIỆN (CÁN BỘ IT / TỔ QUẢN LÝ ATM)
**Mục tiêu**: Kiểm tra thực địa máy ATM/CDM hàng ngày, ghi nhận thông số vào sổ (kể cả khi mất sóng), đính kèm bằng chứng ảnh/GPS và báo cáo bất thường.

#### Bước 2.1: Ghi Nhật Ký Kiểm Tra Hàng Ngày Trên Sổ `PAY_ATM_CDM`
1. Mở `/isms` (hỗ trợ chuyển đổi **13 ngôn ngữ + RTL** ngay góc trên phải) $\rightarrow$ Chọn sổ **`🏧 Thanh toán: Sổ Giám Sát Vận Hành Máy ATM / CDM`**.
2. Kiểm tra **Thanh Quản trị Tài sản Thông tin** hiển thị ngay đầu sổ để biết rõ người giám sát (`KSV-01`) và cơ chế duyệt (`MAKER_CHECKER_PUBLISHER`).
3. Điền dòng kiểm tra mới trên bảng động:
   - `Ngày kiểm tra`: `2026-11-25`
   - `Mã máy ATM / CDM & Địa điểm`: `CDM-01 (Trụ sở Chi nhánh)`
   - `Đầu đọc thẻ / Khay tiền / Camera`: Chọn **`Hoạt động tốt`** (hoặc **`Kẹt thẻ / Kẹt tiền`** / **`Nghi ngờ Skimming`**)
   - `Tiếp quỹ & Đối soát`: Chọn **`Đủ tiền`** (hoặc **`Cần tiếp quỹ`** / **`Lệch quỹ`**)
   - `Tổ quản lý ATM`: `GDV-01`
4. **Đính kèm bằng chứng hiện trường (Mobile / Offline-First)**:
   - Nếu đang ở cây ATM ngoài trụ sở (hoặc trong phòng máy mất sóng): dùng **`MobileCameraQuickScan`** chụp ảnh đầu đọc thẻ/camera/két tiền và bấm **`Ghi Tọa độ GPS`** để lấy dấu vị trí Haversine. Nếu mất 4G, hệ thống lưu tự động vào hàng đợi Offline (`mobileOfflineQueue.ts`) và đồng bộ ngay khi có mạng.

#### Bước 2.2: Xử Lý Khi Phát Hiện Sự Cố & Trình Kiểm Soát
* Nếu chọn trạng thái bất thường (VD: `Nghi ngờ Skimming` hoặc `Lệch quỹ`):
  1. Bấm **`+ ITSM (IT_ISMS_ONLY)`** (hoặc gửi qua phiếu liên kết) để đẩy ngay sự cố sang `/omniwork` với đồng hồ **SLA 4h / 8h**.
  2. Tại `/omniwork` $\rightarrow$ Mục **`9. Phê Duyệt Đa Tầng CRUDAPIE`**, người lập (`GDV-01`) tạo hồ sơ chốt sổ/xử lý lệch quỹ và bấm **`GDV Trình KS`** (`MAKER_DRAFT → CHECKER_REVIEW`).

---

### Vai trò 3: 🔍 NGƯỜI KIỂM SOÁT (KSV / TRƯỞNG BỘ PHẬN)
**Mục tiêu**: Kiểm tra tính trung thực của dữ liệu nhập và bằng chứng hiện trường; thực thi nguyên tắc **Tứ mắt / Phân tách Nhiệm vụ (`Maker != Checker`)**.

#### Bước 3.1: Rà Soát Sổ & Bằng Chứng Thực Địa
1. Vào `/isms` $\rightarrow$ Chọn sổ `PAY_ATM_CDM`, kiểm tra lịch sử dòng mới, ảnh hiện trường, tọa độ GPS và dấu niêm phong `SHA-256`.
2. Vào `/omniwork` $\rightarrow$ Mục **`1. Bảng Điều Phối`** kiểm tra các phiếu `IT_ISMS_ONLY` phát sinh từ máy ATM/CDM xem tiến độ checklist đã đạt 100% chưa, đồng hồ SLA có bị chạm ngưỡng cảnh báo `75%` hay không.

#### Bước 3.2: Kiểm Duyệt Hồ Sơ (`CHECKER_REVIEW`)
1. Tại `/omniwork` $\rightarrow$ Mục **`9. Phê Duyệt Đa Tầng CRUDAPIE`**, chọn vai trò thao tác là **`KSV-01`**.
2. Kiểm tra nguyên tắc bảo vệ SoD: Nếu chính `GDV-01` tự bấm duyệt, hệ thống **tự động từ chối** (`Maker != Checker`).
3. Ra quyết định:
   - **Nếu đạt chuẩn**: Bấm **`KSV / Admin 2 Duyệt`** $\rightarrow$ Hồ sơ chuyển sang `PUBLISHER_REVIEW` chờ Lãnh đạo.
   - **Nếu thiếu bằng chứng hoặc sai số liệu**: Bấm **`KSV Từ chối về GDV`** $\rightarrow$ Hồ sơ trả về `MAKER_DRAFT` để `GDV-01` sửa hoặc hủy lệnh. *(Lưu ý: Khi KSV đã duyệt lên Lãnh đạo, KSV không thể tự ý hủy duyệt trừ khi Lãnh đạo từ chối trả về KSV).*

---

### Vai trò 4: 🏛️ LÃNH ĐẠO ĐÁNH GIÁ (GIÁM ĐỐC CHI NHÁNH / CISO / HỘI ĐỒNG)
**Mục tiêu**: Phê duyệt hiệu lực cuối cùng (`Publish & Lock`), giám sát sức khỏe vận hành toàn đơn vị qua KPI/Cố vấn chủ động và xuất hồ sơ phục vụ thanh tra.

#### Bước 4.1: Phê Duyệt Cuối & Khóa Hồ Sơ (`PUBLISHER_REVIEW → EXECUTED_LOCKED`)
1. Tại `/omniwork` $\rightarrow$ Mục **`9`**, chọn vai trò **`LD-01 (Publisher)`**:
   - Bấm **`Lãnh đạo Duyệt (Publish)`**: Hệ thống khóa cứng giao dịch/kỳ chốt sổ (`EXECUTED_LOCKED`), ghi vết không thể sửa vào chuỗi băm `PrevSeal → AuditSeal`. Kể từ lúc khóa (`IsApprovedLocked`), quyền `Update | Delete | Import` trên hồ sơ đó bị thu hồi hoàn toàn đối với người dùng thường.
   - *(Với các quyết định mang tính Hội đồng hoặc Cổ đông, dùng chế độ **`WEIGHTED_QUORUM (> 50%)`** hoặc **`COUNCIL_UNANIMOUS (100%)`** để các thành viên bỏ phiếu theo trọng số cổ phần/tín nhiệm).*

#### Bước 4.2: Đánh Giá Kết Quả Công Việc & Hiệu Quả Kinh Tế – Xã Hội
Lãnh đạo chọn vai trò hiển thị `MANAGER` tại `/omniwork` và xem Mục **`3. Dashboard KPI SLA, MTTR, CSAT & Cố Vấn`**:
1. **Chỉ số Kỷ luật Vận hành**:
   - **Tuân thủ SLA (`%`)**, **Cảnh báo 75%**, **Leo thang 100%**, và **Điểm nghẽn (`BottleneckDepartment`)** để biết bộ phận nào hay để trễ việc kiểm tra ATM/CDM.
2. **Chỉ số Chất lượng & Tốc độ**:
   - **MTTR Trung bình (giờ)**: Thời gian xử lý xong một sự cố ATM/CDM từ lúc phát sinh đến khi đóng.
   - **CSAT Trung bình (`/5`)**: Điểm hài lòng từ khách hàng/nội bộ qua cổng QR `/cskh`.
3. **Chỉ số Hiệu quả FinOps & Tự động hóa**:
   - **`DagHoursSaved` (giờ tiết kiệm)** nhờ chạy song song các bước kiểm tra/đối soát.
   - **`AutomationRatioPercent` (%)**: Tỷ lệ công việc được tự động hóa qua định kỳ 8 chu kỳ, cảm biến IoT/Camera và AI-QA.
4. **Cố vấn Chủ động (`Proactive Advisor`)**: Nếu hệ thống phát hiện cụm ATM-01 hay lỗi định kỳ theo tháng, Cố vấn đề xuất nâng tần suất kiểm tra sang **Hàng tuần (`WEEKLY`)** kèm nút **1-Click Áp dụng ngay**.
5. **Xuất Hồ sơ Thanh tra / Kiểm toán**:
   - Tại `/isms`: Bấm **`Xuất Bộ Hồ Sơ Audit`** (kèm dấu `SHA-256` & đồ thị `Tài sản ↔ Sổ ↔ Pháp lý`).
   - Tại `/omniwork`: Bấm **`Xuất CSV Báo Cáo Thủ Công`** (`GET /api/omniwork/items/export-csv`) phục vụ giao ban tuần/tháng.
