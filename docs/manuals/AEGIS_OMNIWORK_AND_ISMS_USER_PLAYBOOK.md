# 📘 SỔ TAY HƯỚNG DẪN SỬ DỤNG THỰC CHIẾN: `AEGIS OMNIWORK OS` & `ISMS / IT OPS`

> **Chuẩn tài liệu**: ALDS v1.0 (*Aegis Living Documentation Standard*)  
> **Đối tượng áp dụng**: Người Quản Trị (`Admin`) · Người Kiểm Soát (`Manager / CISO / QA`) · Người Thực Hiện (`IT / Chuyên viên`) · Khách Hàng (`Khách hàng ngoài & Nội bộ`)  
> **Môi trường kiểm chứng**: Docker Desktop Live (`http://localhost:3000`) · Backend `.NET 10` · Frontend `React 19`  
> **Cập nhật lần cuối**: `2026-11-23`

---

## 1. BÀI TOÁN THỰC TẾ ĐẶT RA (KỊCH BẢN XUYÊN SUỐT 4 ĐỐI TƯỢNG)

### Bối cảnh tại Chi nhánh Cấp 1 (`BR_L1`)
Vào sáng thứ Hai, đơn vị gặp đồng thời **4 áp lực vận hành**:
1. **Hạ tầng phòng máy chủ (`ISMS / IT Ops`)**: Phòng máy có nhiều thiết bị (`UPS`, điều hòa, switch) và 5 máy chủ chuyên sâu (`Dell T620`, `Dell T440`, `Dell T430`, `Dell R660sx`). Nếu nhiệt độ phòng máy vượt `27°C` hoặc đèn ổ đĩa báo đỏ mà không phát hiện kịp thời, hệ thống lõi sẽ sập.
2. **Chỉ đạo từ Hội sở (`/dispatches`)**: Có công văn yêu cầu phối hợp nhiều phòng ban (`IT`, `TRAN_OFFICE`, `KE_TOAN`) xử lý đồng thời nhưng thông tin kỹ thuật CNTT phải **cô lập bảo mật tuyệt đối (`IT_ISMS_ONLY`)**.
3. **Phục vụ Khách hàng tại quầy (`/cskh`)**: Khách hàng chờ giao dịch lâu cần kênh phản ánh tức thì trên điện thoại, biết rõ ai đang xử lý, bao lâu xong (SLA) và đánh giá chất lượng sau khi xong.
4. **Liên thông hệ thống cũ & Quy trình song song**: Đơn vị vẫn đang dùng phần mềm kế toán/CRM cũ cần đổ việc vào luồng chung, đồng thời cần quy trình kết hợp cả **Con người + AI + Robot** chạy song song và có **AI Kiểm soát 100%** trước khi Lãnh đạo ký duyệt.

```mermaid
flowchart LR
    A["1. QUẢN TRỊ: Cấu hình Gói ngành, AD-06 Tài sản, IoT/GPS, AI Sponsor & Legacy"] --> B["2. THỰC HIỆN: Check-in GPS, Chụp LED, Tick Checklist, Chạy nhánh DAG"]
    B --> C["3. KIỂM SOÁT: Giao việc 1->N, Duyệt HITL, Verify Hash Chain, Cố vấn Chủ động"]
    D["4. KHÁCH HÀNG: Quét QR /cskh, Theo dõi mã OW-..., Chấm điểm CSAT 1-5★"] --> B
    C --> D
```

---

## 2. HƯỚNG DẪN CHI TIẾT CHO TỪNG ĐỐI TƯỢNG NGƯỜI DÙNG

### 2.1. Dành cho NGƯỜI QUẢN TRỊ (`System / Tenant Admin`)
**Mục tiêu**: Thiết lập toàn bộ nền tảng không cần sửa code trước khi vận hành.

| Bước | Thao tác Cụ thể trên Giao diện / API | Kết quả & Bằng chứng Đã Kiểm Chứng |
| :--- | :--- | :--- |
| **B1. Nạp Tài sản & Tùy biến `AD-06` theo Máy chủ** | 1. Mở `http://localhost:3000/isms` $\rightarrow$ Chọn mục tài sản CNTT, nhập file `Pháp lý- App.xlsx` & `DanhMucTaiSanCNTT.xlsx`.<br>2. Bấm vào từng máy chủ (`Dell T620`, `Dell R660sx`...) để mở [`UnifiedAssetDetailModal.tsx`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/Frontend/src/components/isms/UnifiedAssetDetailModal.tsx).<br>3. Tại khung **Cấu hình Quản trị: Danh mục Kiểm tra AD-06** ([`AssetAd06ChecklistConfig.tsx`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/Frontend/src/components/isms/AssetAd06ChecklistConfig.tsx)), thêm/xóa các mục kiểm tra riêng cho máy chủ đó và bấm **Lưu List AD-06**. | Import live đạt **115** văn bản pháp lý, **25** ứng dụng, **146** tài sản; tự động gắn nhãn **11** thiết bị `PMC_02` & **5** máy chủ `PMC_02_AND_AD_06`. |
| **B2. Cài đặt Mảng Công việc & Đổi Chu kỳ Động** | 1. Mở `http://localhost:3000/omniwork` $\rightarrow$ Chọn mục **`2. Lập Lịch Định Kỳ 8 Chu Kỳ & Mẫu Chuẩn`** ([`OmniWorkTemplatesSection.tsx`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/Frontend/src/components/omniwork/OmniWorkTemplatesSection.tsx)).<br>2. Bấm **Nạp 10 Mẫu Toàn Tổ Chức** (bao phủ Nhân sự, Bộ máy, Tài sản, Quy trình, Dịch vụ, Khách hàng, Tài chính, Tín dụng, Pháp chế, CNTT).<br>3. Để đổi một sổ sách từ **Quý $\rightarrow$ Tháng**, chọn lại dropdown chu kỳ ngay trên thẻ mẫu (`QUARTERLY` $\rightarrow$ `MONTHLY`).<br>4. Hoặc mở mục **`8. Gói Ngành Nghề`** ([`OmniWorkDomainPacksSection.tsx`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/Frontend/src/components/omniwork/OmniWorkDomainPacksSection.tsx)) bấm **Cài đặt 1-Chạm** cho `F&B`, `Bán hàng`, `Kho bãi`, `Giao hàng`, `Sửa chữa`, `Tại nhà`. | API `POST /api/omniwork/packs/FNB_HOSPITALITY/install` trả về `domainsAdded=3` trên Docker live; API `GET /api/omniwork/domains` trả về **10** mảng chuẩn & `GET /api/omniwork/packs` trả về **6** gói ngành nghề. |
| **B3. Đăng ký Cảm biến IoT, Camera & Tọa độ GPS** | 1. Chọn mục **`7. Cảm Biến IoT, Camera & Định Vị Bản Đồ GPS`** ([`OmniWorkIotGeoSection.tsx`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/Frontend/src/components/omniwork/OmniWorkIotGeoSection.tsx)).<br>2. Nhập tên cảm biến (`Nhiệt ẩm kế Phòng máy`), chọn loại `TEMPERATURE_HUMIDITY` hoặc `CAMERA_ACCESS`, nhập tọa độ `(GeoLat, GeoLng)` và bán kính `100m`, bấm **Đăng ký IoT**. | Khi gửi telemetry vượt ngưỡng (`temp=29.5°C > 27°C`), hệ thống tự tạo phiếu **`OW-20261123-D160`** trên PostgreSQL live. |
| **B4. Đăng ký Chủ thể AI/Robot & Cầu nối Hệ thống Cũ** | 1. Tại mục **`4. Hệ Sinh Thái Đa Chủ Thể`** ([`OmniWorkEcosystemSection.tsx`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/Frontend/src/components/omniwork/OmniWorkEcosystemSection.tsx)): đăng ký `AI_AGENT` hoặc `ROBOT_EMBODIED` bắt buộc điền **Người giám hộ pháp lý (`HumanSponsorId`)**.<br>2. Tại mục **`6. Cầu Nối Hệ Thống Cũ`** ([`OmniWorkLegacyBridgeSection.tsx`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/Frontend/src/components/omniwork/OmniWorkLegacyBridgeSection.tsx)): chọn adapter (`CRM_OLD`, `ACC_OLD`, `PAY_OLD`, `ASSET_OLD`, `BPM_OLD`) và dán dữ liệu để đồng bộ (chống trùng lặp tự động). | Unit test xác nhận hệ thống từ chối AI/Robot không có `HumanSponsorId`; API `GET /api/omniwork/legacy/connectors` trả về **5** adapter chuẩn. |

---

### 2.2. Dành cho NGƯỜI THỰC HIỆN (`Cán bộ IT / Chuyên viên Phòng ban`)
**Mục tiêu**: Thao tác nhanh nhất (< 30 giây tại hiện trường), có bằng chứng GPS/Ảnh đầy đủ.

| Bước | Thao tác Cụ thể trên Giao diện | Kết quả & Bằng chứng Đã Kiểm Chứng |
| :--- | :--- | :--- |
| **B1. Check-in GPS & Chụp ảnh Phòng máy trên Mobile** | 1. Mở `http://localhost:3000/isms` trên điện thoại $\rightarrow$ Chọn mục `1. Vận hành IT & Sổ Nhật ký IT Bảo mật`.<br>2. Tại khung [`MobileCameraQuickScan.tsx`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/Frontend/src/components/isms/MobileCameraQuickScan.tsx), bấm **Ghi Tọa độ GPS** để xác thực đứng đúng phòng máy (kèm link OpenStreetMap).<br>3. Chạm **💡 Đèn Thiết bị (AI LED)** để chụp đèn máy chủ, sau đó chạm **⚡ Ghi Kiểm tra Đầu ngày** (chỉ bấm vào tên máy chủ nếu có lỗi `AD-06` hoặc thêm mục kiểm tra phát sinh). | Ảnh đèn LED Đỏ (`1.50%` red pixel) tự động nhận diện `detectedStatus: "Error"`; công thức Haversine xác thực `WithinGeofence` chính xác. |
| **B2. Xử lý Công việc, Tick Checklist & Tạm dừng SLA** | 1. Mở `http://localhost:3000/omniwork` $\rightarrow$ Mục **`1. Bảng Điều Phối & Thực Thi`** ([`OmniWorkDashboardPage.tsx`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/Frontend/src/pages/omniwork/OmniWorkDashboardPage.tsx)).<br>2. Bấm **Xử lý** để nhận việc (`IN_PROGRESS`), mở **Chi tiết & Merkle** để tick từng bước Checklist (thanh % tiến độ tự tăng).<br>3. Nếu phải chờ linh kiện/khách hàng phản hồi, bấm **Tạm dừng SLA** (`BLOCKED`) — khi mở lại, `DueAt` tự động được cộng bù số phút tạm dừng.<br>4. Nhập tóm tắt kết quả và bấm **Nghiệm thu** (`RESOLVED`). | Unit test xác nhận tạm dừng 90 phút tự động tịnh tiến `DueAt` thêm 90 phút; `ProgressPercent` tính tự động theo tỷ lệ bước hoàn thành. |
| **B3. Thực thi Nhánh Song Song (`Causal DAG`)** | 1. Mở mục **`5. Quy Trình Nhân-Quả Song Song`** ([`OmniWorkDagSection.tsx`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/Frontend/src/components/omniwork/OmniWorkDagSection.tsx)).<br>2. Thực hiện các node đang ở trạng thái **`READY`** và bấm **Hoàn thành Node**; các node phụ thuộc phía sau (Join Gate) sẽ tự động mở khóa. | Trên Docker live (`POST /api/omniwork/dags`), quy trình 6 bước song song rút ngắn Đường găng từ **`6h`** tuần tự xuống còn **`3.5h`**. |

---

### 2.3. Dành cho NGƯỜI KIỂM SOÁT & QUẢN LÝ (`Trưởng phòng / CISO / Kiểm soát viên`)
**Mục tiêu**: Điều phối đa phòng ban, giữ chốt an toàn cuối (`HITL`), kiểm toán bất biến và tối ưu hóa chủ động.

| Bước | Thao tác Cụ thể trên Giao diện | Kết quả & Bằng chứng Đã Kiểm Chứng |
| :--- | :--- | :--- |
| **B1. Giao việc `1→N` từ Công văn & Cô lập Bảo mật** | 1. Mở `http://localhost:3000/dispatches` ([`OfficialDispatchPage.tsx`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/Frontend/src/pages/dispatch/OfficialDispatchPage.tsx)).<br>2. Tick chọn các phòng ban nhận việc (`IT`, `TRAN_OFFICE`, `KE_TOAN`...) và bấm **Giao việc OmniWork**. Riêng việc giao cho `IT` tự động gắn cờ `IT_ISMS_ONLY` (người ngoài IT không thấy).<br>3. Theo dõi dòng **Tiến độ OmniWork: X/Y xong (%)** tổng hợp ngược ngay trên hồ sơ công văn. | Đã kiểm chứng `CanCallerViewWorkItem()` chặn 100% truy cập trái phép vào phiếu `IT_ISMS_ONLY`. |
| **B2. Phê duyệt `HITL` & Kiểm chứng Chuỗi Mật mã `SHA-256`** | 1. Tại `/omniwork` (Mục 1), lọc các phiếu có nút **`HITL Duyệt`** (do AI/Robot thực thi hoặc sự cố `CRITICAL`) để kiểm tra và ký duyệt.<br>2. Bấm **Chi tiết & Merkle** trên bất kỳ công việc nào để xem huy hiệu **`Chuỗi mật mã X log toàn vẹn 100%`** (`PrevSeal → AuditSeal`). | Unit test xác nhận chỉ cần sửa 1 ký tự trong lịch sử log, hàm `VerifyAuditChain()` phát hiện đứt gãy ngay lập tức. |
| **B3. Giám sát KPI, `AI_QA_AUDITOR` & Cố vấn Chủ động** | 1. Mở mục **`3. Dashboard KPI SLA, MTTR, CSAT & Cố Vấn`** ([`OmniWorkKpiSection.tsx`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/Frontend/src/components/omniwork/OmniWorkKpiSection.tsx)).<br>2. Xem các thẻ **Tuân thủ SLA %**, **MTTR Trung bình**, **CSAT Trung bình**, **Điểm nghẽn SLA**, và hộp **Cố Vấn Chủ Động**. Bấm **Áp dụng ngay (`MONTHLY`)** nếu cố vấn đề xuất nâng tần suất kiểm tra.<br>3. Bấm **Xuất CSV Báo Cáo Thủ Công** (Mục 6) hoặc **Xuất Bộ Hồ Sơ Audit** tại `/isms` để nộp thanh tra. | Docker live trả về `GET /api/omniwork/kpi` chính xác; **20/20** unit tests `OmniWorkEngineTests` & **13/13** `IsmsGovernanceHelperTests` đạt 100%. |
| **B4. Phê duyệt Đa tầng `CRUDAPIE` & Phân cấp Quyền Động** | 1. Mở mục **`9. Phê Duyệt Đa Tầng CRUDAPIE & Biểu Quyết (> 50%)`** ([`OmniWorkGovernanceSection.tsx`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/Frontend/src/components/omniwork/OmniWorkGovernanceSection.tsx)).<br>2. Thực hiện quy trình Ngân hàng 3 nấc (`GDV Trình KS` $\rightarrow$ `KSV Duyệt/Từ chối` $\rightarrow$ `Lãnh đạo Duyệt/Từ chối`), `Dual-Admin`, hoặc bỏ phiếu Cổ phần/Hội đồng (`> 50%`).<br>3. Quản trị cấu hình cây phân quyền động `TENANT_ROOT → DOMAIN → WORK_TYPE → LEDGER_KIND` (`C·R·U·D·A·P·I·E`) tại [`OmniWorkPermissionRegistryPanel.tsx`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/Frontend/src/components/omniwork/OmniWorkPermissionRegistryPanel.tsx). | Unit test xác nhận chặn tự duyệt (`SoD`), khóa đảo chiều phân tầng, `I=Import / E=Export`, và kế thừa 3 tầng theo `OrgTier`. |

---

### 2.4. Dành cho KHÁCH HÀNG (`Khách hàng Bên ngoài` & `Khách hàng Nội bộ / Đại sứ`)
**Mục tiêu**: Gửi yêu cầu 1-chạm qua QR, theo dõi minh bạch tiến độ và chấm điểm chất lượng dịch vụ.

| Bước | Thao tác Cụ thể trên Giao diện `/cskh` | Kết quả & Bằng chứng Đã Kiểm Chứng |
| :--- | :--- | :--- |
| **B1. Quét QR & Gửi Yêu cầu 1-Chạm** | 1. Truy cập `http://localhost:3000/cskh` ([`CskhPortalPage.tsx`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/Frontend/src/pages/omniwork/CskhPortalPage.tsx)).<br>2. Chọn vai trò: **Khách hàng Bên ngoài** hoặc **Nhân sự (Khách hàng Nội bộ & Đại sứ)** (có thể nhập **Mã giới thiệu / Lan tỏa** nếu giới thiệu dịch vụ cho khách hàng ngoài).<br>3. Chọn đơn vị (`Phòng Giao dịch`, `Chi nhánh`...), mức độ (`Chuẩn 8h`, `Ưu tiên 4h`, `Khẩn cấp 2h`), nhập nội dung và bấm **Gửi Yêu Cầu Ngay**. | Hệ thống tự động cân bằng tải phân công nhân sự ít việc nhất và cấp ngay **Mã tra cứu `OW-YYYYMMDD-XXXX`**. |
| **B2. Tra cứu Tiến độ & Chấm điểm CSAT `1–5★`** | 1. Nhập mã `OW-...` vào ô **Tra cứu** ở cuối trang `/cskh` để xem trạng thái (`OPEN / IN_PROGRESS / RESOLVED`), % tiến độ và người phụ trách.<br>2. Khi phiếu chuyển sang **`RESOLVED`**, chọn số sao (**1★ – 5★**), nhập góp ý và bấm **Gửi CSAT**. | Điểm CSAT tự động niêm phong vào `WorkItemLogs` (`CSAT_RATED`) và cập nhật trực tiếp lên Dashboard KPI Lãnh đạo. |

---

## 3. TỔNG HỢP BẰNG CHỨNG KIỂM CHỨNG THỰC TẾ (VERIFIED EVIDENCE)

* **Kiểm thử Đơn vị Backend**:
  - `OmniWorkEngineTests`: **20/20 Passed** (`97 ms`) — [`OmniWorkEngineTests.cs`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/Backend/tests/Aegis.UnitTests/OmniWorkEngineTests.cs)
  - `IsmsGovernanceHelperTests`: **13/13 Passed** — [`IsmsGovernanceHelperTests.cs`](file:///d:/Cuong/DuAn/mybank/AegisGlobal/Backend/tests/Aegis.UnitTests/IsmsGovernanceHelperTests.cs)
* **Kiểm tra Biên dịch**: `dotnet build Backend/src/Aegis.API/Aegis.API.csproj --no-restore` (**0 Errors**) · `npx tsc -b` (**0 Errors**).
* **Kiểm chứng Docker Desktop Live (`http://localhost:3000`)**:
  - `GET /health` $\rightarrow$ `"Healthy"` (7 containers đang chạy ổn định: `aegis-backend`, `aegis-frontend`, `aegis-postgres`, `aegis-redis`, `aegis-irt-service`, `aegis-keycloak`, `aegis-local-ai`).
  - `GET /api/omniwork/domains` (`10`), `GET /api/omniwork/packs` (`6`), `GET /api/omniwork/legacy/connectors` (`5`).
  - `POST /api/omniwork/packs/FNB_HOSPITALITY/install` $\rightarrow$ `domainsAdded: 3`.
  - `POST /api/omniwork/dags` $\rightarrow$ `criticalPathHours: 3.5` vs `sequentialSumHours: 6`.
  - `POST /api/omniwork/iot/telemetry` (`temp: 29.5`) $\rightarrow$ tự sinh phiếu `OW-20261123-D160`.
