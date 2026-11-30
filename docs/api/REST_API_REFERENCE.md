# 🔌 Đặc Tả Giao Diện Lập Trình REST API (REST API Reference)

> **Giao thức**: HTTPS RESTful JSON  
> **Base URL**: `http://localhost:5000/api` (Local) hoặc `https://api.aegis.internal/api` (Production)  
> **Xác thực**: Bearer Token trong Header `Authorization: Bearer <JWT>`

---

## 1. Xác Thực & Định Danh Đa Phương Thức (`AuthController`, `PkiAuthController`)

### 1.1. Đăng Nhập Truyền Thống & Google Identity
#### `POST /api/auth/login`
- Đăng nhập hệ thống bằng email và mật khẩu.
- **Request Body**:
  ```json
  { "email": "student@dehoc.vn", "password": "SecretPassword123" }
  ```
- **Response (200 OK - Không 2FA)**:
  ```json
  { "token": "eyJhbGciOi...", "user": { "id": "u1", "name": "Nguyễn Văn A", "role": "TenantAdmin" } }
  ```
- **Response (200 OK - Yêu cầu 2FA)**:
  ```json
  { "requires2FA": true, "tempToken": "eyJhbGci...", "email": "student@dehoc.vn" }
  ```

#### `POST /api/auth/google`
- Đăng nhập thông qua Google Identity Services (GIS).
- **Request Body**: `{ "idToken": "<Google_ID_Token_JWT>" }`
- **Response**: Trả về Access Token hoặc yêu cầu 2FA tương tự `/api/auth/login`.

#### `POST /api/auth/register`
- Đăng ký tài khoản người học mới.

---

### 1.2. Đăng Nhập 1-Giây Bằng Quét Mã QR (Scan-to-Auth)
#### `POST /api/auth/qr/generate`
- Khởi tạo vé QR Code mới có hiệu lực 120 giây.
- **Response (200 OK)**:
  ```json
  {
    "ticket": "259aefb0ada846d695e1d9dc790c2b8d",
    "qrUrl": "http://localhost:3000/auth/qr-confirm?ticket=259aefb0ada846d695e1d9dc790c2b8d",
    "expiresIn": 120
  }
  ```

#### `GET /api/auth/qr/status`
- Web client thăm dò (polling mỗi 2s) kiểm tra trạng thái vé.
- **Query Param**: `?ticket=259aefb0ada846d695e1d9dc790c2b8d`
- **Response (Đang chờ)**: `{"status": "pending", "message": "Đang chờ quét mã..."}`
- **Response (Đã quét)**: `{"status": "scanned", "message": "Thiết bị di động đã quét mã."}`
- **Response (Đã xác nhận - Single Use)**:
  ```json
  {
    "status": "confirmed",
    "token": "eyJhbGciOi...",
    "user": { "id": "u1", "name": "Quản Trị Viên", "email": "admin@dehoc.vn", "role": "TenantAdmin" },
    "message": "Đăng nhập thành công!"
  }
  ```
  *(Lưu ý: Vé tự hủy ngay khi trả về JWT Token để ngăn chặn tấn công phát lại Replay Attack).*

#### `POST /api/auth/qr/scan`
- Điện thoại gọi khi vừa quét trúng mã QR để giao diện máy tính cập nhật hiệu ứng nhận diện.
- **Request Body**: `{ "ticket": "..." }`

#### `POST /api/auth/qr/confirm`
- Điện thoại gửi lệnh phê duyệt cho phép phiên web máy tính đăng nhập.
- **Request Body**:
  ```json
  {
    "ticket": "...",
    "userId": "usr-123",
    "email": "user@dehoc.vn",
    "fullName": "Nguyễn Văn B",
    "role": "Learner"
  }
  ```

#### `POST /api/auth/qr/demo-confirm`
- Hỗ trợ 1-click test trực tiếp trên trình duyệt máy tính mà không cần cầm điện thoại thật.
- **Request Body**: `{ "ticket": "..." }`

---

### 1.3. Xác Thực Hai Yếu Tố (2FA TOTP RFC 6238)
- `POST /api/auth/2fa/setup`: Khởi tạo Secret Base32 và mã URI `otpauth://` kèm QR Code SVG cho Google Authenticator.
- `POST /api/auth/2fa/enable`: Kích hoạt 2FA sau khi người dùng nhập đúng mã 6 số lần đầu.
- `POST /api/auth/2fa/verify`: Xác thực mã OTP khi đăng nhập (kèm `mfaTempToken`).
- `POST /api/auth/2fa/disable`: Hủy kích hoạt 2FA.

---

### 1.4. Chữ Ký Số Phần Cứng USB Token (PKI)
- `POST /api/auth/pki/challenge`: Sinh chuỗi nonce ngẫu nhiên 32 bytes chống Replay Attack.
- `POST /api/auth/pki/login`: Tiếp nhận chữ ký số phần cứng và chứng thư số X.509 để xác thực cán bộ ngân hàng.
- `POST /api/auth/pki/verify`: Xác thực tính toàn vẹn của chữ ký số trên bài thi.

---

### 1.5. Quản Lý Hồ Sơ & Đặt Lại Mật Khẩu
- `GET /api/auth/me`: Lấy thông tin tài khoản hiện tại kèm Tenant và OrgUnit.
- `PUT /api/auth/profile`: Cập nhật Họ tên, Số điện thoại, Avatar.
- `POST /api/auth/change-password`: Đổi mật khẩu có xác thực mật khẩu cũ.
- `POST /api/auth/forgot-password`: Yêu cầu gửi link đặt lại mật khẩu an toàn.
- `POST /api/auth/reset-password`: Đặt mật khẩu mới qua token bí mật.

---

## 2. Quản Lý Ngân Hàng Câu Hỏi & Đề Thi (`QuestionsController`, `TopicsController`)

### `GET /api/questions`
- Lấy danh sách câu hỏi phân trang theo chủ đề và độ khó.
- **Query Params**: `page=1&pageSize=20&topicId=uuid&difficulty=1.5`.

### `POST /api/questions/upload-docx`
- Tải lên file Word (.docx) để hệ thống tự động bóc tách đề thi và công thức toán học.
- **Content-Type**: `multipart/form-data`.
- **Form Data**: `file: [binary .docx]`.
- **Response**: Danh sách các câu hỏi đã bóc tách thành công kèm ảnh công thức và phương án.

### `GET /api/topics`
- Lấy cây danh mục lộ trình kiến thức và chương mục.

---

## 3. Quản Lý Bài Thi & Lượt Thi (`AttemptController`, `AdaptiveController`)

### `POST /api/attempt/start`
- Bắt đầu một lượt thi mới (Standard hoặc Mock Test).
- **Request Body**: `{ "examId": "exam-123" }`.
- **Response**: Trả về `attemptId`, thời gian giới hạn và danh sách câu hỏi.

---

## 6. Quản Lý Cây Phân Cấp Tổ Chức Đa Tầng (`OrganizationUnitsController`)

> **Base Route**: `/api/quiz/org-units`  
> **Áp dụng**: Kỳ quan 16 — Quản trị phân tầng 5 cấp (Hội sở -> Vùng -> Chi nhánh -> Phòng ban -> Lớp học).

### `GET /api/quiz/org-units/tree`
- Lấy toàn bộ cây tổ chức phân cấp lồng nhau (Hierarchical Tree) của Tenant hiện tại.
- **Headers**: `Authorization: Bearer <token>`, `X-Tenant-ID: <uuid>`
- **Response (200 OK)**:
  ```json
  [
    {
      "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "code": "HO",
      "name": "Hội sở chính Agribank",
      "unitType": "HeadOffice",
      "hierarchyPath": "/HO",
      "children": [
        {
          "id": "e4d29a1b-...",
          "parentId": "3fa85f64-...",
          "code": "MB_HN",
          "name": "Khu vực Miền Bắc - Hà Nội",
          "unitType": "Region",
          "hierarchyPath": "/HO/MB_HN",
          "children": [
            {
              "id": "f8a12c3d-...",
              "parentId": "e4d29a1b-...",
              "code": "CN_HOANKIEM",
              "name": "Chi nhánh Hoàn Kiếm",
              "unitType": "Branch",
              "hierarchyPath": "/HO/MB_HN/CN_HOANKIEM",
              "children": []
            }
          ]
        }
      ]
    }
  ]
  ```

### `GET /api/quiz/org-units`
- Lấy danh sách phẳng tất cả đơn vị trực thuộc Tenant (phục vụ bộ lọc, dropdown).
- **Query Params**: `unitType=3` (tùy chọn lọc theo loại đơn vị: 1: HeadOffice, 2: Region, 3: Branch, 4: Department, 5: Classroom).

### `POST /api/quiz/org-units`
- Tạo mới một đơn vị trong cây phân cấp. Hệ thống tự động tính toán `hierarchyPath`.
- **Request Body**:
  ```json
  {
    "parentId": "3fa85f64-...",
    "code": "CN_DONGDA",
    "name": "Chi nhánh Đống Đa",
    "unitType": 3,
    "email": "dongda@agribank.com.vn",
    "phoneNumber": "024.3852.xxxx"
  }
  ```

### `PUT /api/quiz/org-units/{id}`
- Cập nhật thông tin đơn vị tổ chức (tên, liên hệ, thứ tự hiển thị).

### `DELETE /api/quiz/org-units/{id}`
- Vô hiệu hóa đơn vị tổ chức (Chặn xóa nếu còn đơn vị con trực thuộc để bảo vệ tính toàn vẹn cây).

---

## 7. Quản Lý Ngành Động & Tọa Độ Tri Thức (`DomainsController`)

> **Base Route**: `/api/quiz/domains`  
> **Áp dụng**: Kỳ quan 16 — Động cơ Tri thức Đa ngành Động & Hệ Tọa độ Tri thức Đặc thù.

### `GET /api/quiz/domains`
- Lấy danh sách các ngành nghề ĐANG BẬT cho Tenant hiện tại.
- Tự động fallback về 7 ngành chuẩn toàn cầu nếu Tenant chưa cấu hình riêng.
- **Response (200 OK)**:
  ```json
  [
    {
      "code": "BANKING",
      "name": "Tài chính - Ngân hàng",
      "description": "Nghiệp vụ tín dụng, thanh toán, ngân quỹ, quản trị rủi ro",
      "icon": "Landmark",
      "colorBadge": "#059669",
      "isSystemStandard": true,
      "displayOrder": 1
    },
    {
      "code": "AGRI_SPECIAL",
      "name": "Tín dụng Nông nghiệp Nông thôn",
      "description": "Nghiệp vụ đặc thù Tam nông theo Nghị định 55",
      "icon": "Wheat",
      "colorBadge": "#16a34a",
      "isSystemStandard": false,
      "displayOrder": 2
    }
  ]
  ```

### `GET /api/quiz/domains/catalog`
- Lấy toàn bộ danh mục ngành (gồm cả ngành đã bật và tắt) để Quản trị viên cấu hình.
- **Response**: Trả về danh sách kèm thuộc tính `isEnabled: true/false` và `customDisplayName`.

### `PUT /api/quiz/domains/configs`
- Cập nhật trạng thái bật/tắt ngành của Tenant.
- **Request Body**:
  ```json
  [
    { "domainCode": "BANKING", "isEnabled": true, "customDisplayName": "Nghiệp vụ Agribank", "displayOrder": 1 },
    { "domainCode": "IT_SECURITY", "isEnabled": true, "displayOrder": 2 },
    { "domainCode": "HEALTHCARE", "isEnabled": false, "displayOrder": 99 }
  ]
  ```

### `POST /api/quiz/domains`
- Tạo mới một ngành hoặc tiểu ngành đặc thù cho Tenant.
- **Request Body**:
  ```json
  {
    "code": "AGRI_CREDIT",
    "name": "Tín dụng Nông nghiệp",
    "description": "Chuyên môn thẩm định dự án nông lâm ngư nghiệp",
    "icon": "Sprout",
    "colorBadge": "#15803d",
    "parentDomainCode": "BANKING"
  }
  ```

### `GET /api/quiz/domains/presets`
- Lấy danh sách bộ tọa độ tri thức đặc thù của Tenant.
- **Query Params**: `domainCode=BANKING&coordinateType=TARGET_LEVEL`.

### `POST /api/quiz/domains/presets`
- Thêm mới tọa độ tri thức kèm từ đồng nghĩa cho AI tự động học:
- **Request Body**:
  ```json
  {
    "domainCode": "BANKING",
    "coordinateType": "TARGET_LEVEL",
    "presetCode": "KHDN",
    "presetLabel": "Tín dụng Khách hàng Doanh nghiệp",
    "synonymsJson": "[\"KHDN\", \"Tín dụng doanh nghiệp\", \"Corporate Credit\"]"
  }
  ```

### `DELETE /api/quiz/domains/presets/{id}`
- Xóa bộ tọa độ tri thức tùy biến.

### `POST /api/attempt/finalize`
- Nộp toàn bộ bài thi và tính toán điểm tổng kết.

### `POST /api/adaptive/next-question`
- Gọi thuật toán IRT để lấy câu hỏi thích ứng tiếp theo dựa trên năng lực $\theta$.

---

## 4. Phân Hệ Đấu Trường Gameshow (`ArenaController`)

### `GET /api/arena/games`
- Lấy danh sách tất cả các thể thức Gameshow được hỗ trợ cùng metadata (Olympia, Rung Chuông Vàng, Chiếc Nón Kỳ Diệu...).

### `GET /api/arena/rooms`
- Lấy danh sách các phòng thi đấu đang mở.

### `GET /api/arena/rooms/{roomId}`
- Lấy chi tiết trạng thái phòng thi đấu, danh sách người chơi và vòng thi hiện tại.

### `POST /api/arena/rooms`
- Tạo phòng thi đấu mới.
- **Request Body**:
  ```json
  {
    "gameCode": "OLYMPIA",
    "roomName": "Tranh Tài Khối 12",
    "hostPlayerName": "Thầy Tuấn"
  }
  ```
- **Response**: Trạng thái phòng thi đấu `ArenaRoomState` ban đầu.

---

## 5. Phân Hệ Quản Trị An Toàn Thông Tin ISMS (`IsmsController`, `UnifiedAssetsController`)

- `GET /api/isms/overview?orgTier=TRAN_OFFICE`: Tổng quan tuân thủ ISO/IEC 27001:2022, rủi ro, sự cố, SoA 93 controls và phân loại thiết bị `PMC_02` / `PMC_02_AND_AD_06`.
- `POST /api/isms/import-phap-ly-app`: Nhập sổ Excel `Pháp lý- App.xlsx` (chuẩn hóa `NATIONAL / SECTOR / ORG` và liên kết ứng dụng).
- `POST /api/isms/assets/import-excel` & `GET /api/isms/assets/export-excel`: Nhập/xuất Excel 5 sheet `DanhMucTaiSanCNTT.xlsx`.
- `POST /api/isms/unified-assets/sync`: Đồng bộ Đồ thị Tài sản & Pháp lý Hợp nhất.
- `POST /api/isms/it-events/analyze-photo`: Phân tích phổ màu RGB đèn LED/thiết bị phòng máy từ ảnh Mobile.
- `POST /api/isms/it-events/unified-cascade`: Ghi liên hoàn 1-chạm sổ `PMC-01`, `PMC-02`, `AD-06` và tự mở sự cố/CAPA khi có lỗi.
- `GET/POST /api/isms/ledger-templates` & `POST /api/isms/ledger-templates/seed-ops`: Đăng ký và nạp 100% DB-Driven các mẫu sổ theo dõi động (Giám sát Camera/Báo động · An toàn PCCC/Máy bơm/Điều hòa/Điện/Bảng điện tử · Máy thanh toán Xếp hàng/SmartForm/ATM/CDM/POS).
- `GET /api/isms/ledger-assets` & `POST /api/isms/ledger-assets/register`: Quản lý hợp nhất **Sổ Theo Dõi ≡ Tài sản Thông tin** (`IsmsUnifiedAsset`, `AssetType = INFORMATION`, `SubType = DYNAMIC_LEDGER`) kèm `TenantId`, `OrgTier`, `OwnerUnit`, `Custodian`, `Supervisor`, `ApprovalMode`, `PolicyCode` (`CRUDAPIE`) và `AuditSeal` SHA-256.

---

## 6. Hệ Điều Hành Công Việc `OmniWork OS` & Cổng CSKH (`OmniWorkController`)

> **Bảo mật API**: Toàn bộ endpoint nội bộ chịu sự kiểm soát của `OmniWorkStrictAuthFilter` (khi `OmniWork:RequireStrictJwtAuth = true` trả `401` nếu thiếu JWT); các cổng công khai gắn `[OmniWorkPublicEndpoint]`.

- `GET /api/omniwork/security/mode`: Kiểm tra trạng thái cấu hình `requireStrictJwtAuth`.
- `GET /api/omniwork/items?page=1&pageSize=20&includeItIsms=true` & `POST /api/omniwork/items`: Danh sách (có phân trang) và tạo mới `OrgWorkItem`.
- `POST /api/omniwork/items/{id}/transition` & `GET /api/omniwork/items/{id}/verify-chain`: Chuyển trạng thái (SLA Pause-Aware khi `BLOCKED`) và xác minh toàn vẹn chuỗi băm `SHA-256` (`PrevSeal → AuditSeal`).
- `GET/POST /api/omniwork/dags` & `POST /api/omniwork/dags/{id}/advance-node`: Quản trị quy trình Causal Fork-Join DAG & cổng kiểm soát chất lượng `AI_QA_AUDITOR`.
- `GET/POST /api/omniwork/domains`, `GET/POST/PUT /api/omniwork/templates`, `GET/POST /api/omniwork/packs/{packCode}/install`: Cấu hình động Mảng công việc, 8 chu kỳ định kỳ và 6 Gói Ngành nghề.
- `POST /api/omniwork/legacy/intake`, `POST /api/omniwork/iot/telemetry` *(Public)*, `POST /api/omniwork/geo/verify`, `POST /api/omniwork/route/optimize`: Cầu nối Legacy Bridge, IoT/Camera, Geofence Haversine & tối ưu lộ trình VRP.
- `GET/POST /api/omniwork/governance`, `POST /api/omniwork/governance/{id}/transition`, `POST /api/omniwork/governance/{id}/vote`: Động cơ phê duyệt 3 nấc Ngân hàng (`GDV → KSV → Lãnh đạo`), `Dual-Admin`, và biểu quyết Quorum `> 50%`.
- `GET/POST /api/omniwork/permissions/policies` & `POST /api/omniwork/permissions/resolve`: Đăng ký & phân giải phân quyền 8-bit `CRUDAPIE` kế thừa động 3 tầng.
- `POST /api/omniwork/cskh/submit`, `GET /api/omniwork/cskh/track/{itemCode}`, `POST /api/omniwork/cskh/rate` *(Public)*: Cổng tiếp nhận yêu cầu 1-chạm & đánh giá CSAT 1–5 sao.
- `GET /api/omniwork/kpi`: Thống kê KPI hợp nhất SQL (`MTTR`, `CSAT`, `TotalHoursSavedByDag`, `AutomationRatioPercent`).

---

## 7. Hồ Sơ Vận Hành "Một Lõi – Hai Thế Giới" (`SystemCapabilitiesController`)

- `GET /api/system/capabilities` *(Public)*: Trả về `SystemCapabilitiesSnapshot` (`SOVEREIGN_VAULT` vs `NANO_LITE` từ `AEGIS_IMPACT_MODE`), danh sách module kích hoạt, `strictJwtAuth`, và `recommendedMemoryBudgetMb`.
- `POST /api/system/commons/sanitize-export`: Xuất gói tri thức `1-for-100` (`AegisCommonsPack`) đã gỡ bỏ `TenantId`, email và SĐT cá nhân cho các Nano Node vùng sâu.
- `POST /api/system/commons/import-preview`: Kiểm tra tính hợp lệ của gói `.aegis-commons.json` trước khi nạp offline/LAN.

---

## 8. Hệ Sinh Thái Tài Liệu Động & Kiểm Tra Hồ Sơ (`SmartFormController` — SmartForm OS v1.0)

- `POST /api/smart-form/seed-defaults`: Nạp mặc định 7 cấp Cây Danh Mục Hồ Sơ (`DOMAIN -> CUSTOMER -> PROFILE -> CONTRACT -> SUB_CONTRACT -> VOUCHER -> REPORT`), Biểu kiểm tra, và Mẫu biểu SmartForm.
- `GET/POST /api/smart-form/templates` & `GET/POST /api/smart-form/taxonomy`: Quản trị Mẫu biểu động (`HTML`, `DOCX`, `XLSX`) và Cây phân cấp Tài liệu.
- `POST /api/smart-form/nfc-cccd/parse`: Giải mã 7 trường chuẩn NFC/QR CCCD 1-chạm và đồng bộ/upsert vào `IsmsUnifiedAsset` (`INFORMATION` — `CUS-*`).
- `POST /api/smart-form/render`: Hợp nhất biến động + Bảng danh sách (`{{#table:ListName}}`) ra HTML hoặc tệp `.docx` OpenXML (NPOI XWPF).
- `GET/POST /api/smart-form/documents`: Quản trị Hồ sơ/Tài liệu như một `IsmsUnifiedAsset` (`INFORMATION`) gắn `MaterializedPath`, `OrgTier`, `Custodian`, `Supervisor`, `AuditSeal`.
- `GET /api/smart-form/inspections` & `POST /api/smart-form/documents/{assetId}/inspect`: Thực thi Biểu kiểm tra hồ sơ; tự động ghi nhận `DocumentDefectRecord` và khóa phê duyệt khi có lỗi `CRITICAL`.
- `POST /api/smart-form/permissions/check`: Phân giải quyền 8-bit `CRUDAPIE` theo OU / Group / Role / User kèm cơ chế đóng băng `U | D | I` khi tài liệu đã phê duyệt (`IsApprovedLocked`).
- `POST /api/smart-form/transpile-html5` & `POST /api/smart-form/render-v2`: Biên dịch mọi cú pháp mẫu cũ (`[Biến#Hàm]`, `«...»`, `MERGEFIELD`, `{{...}}`) về chuẩn **HTML5 Canonical IR (`data-aegis-*`)**, thực thi Pipe (`INHOA`, `BANG_CHU`, `SO`, `NGAY_CHU`, `CHE`) và xuất HTML5 hoặc `.xlsx` có công thức `=SUM(...)`.
- `POST /api/smart-form/context/resolve`: Hợp nhất ngữ cảnh 4 nguồn (`Org`, `Partner`, `Customer`, `Staff`).
- `POST /api/smart-form/data-bridge/profile-csv`, `POST /api/smart-form/data-bridge/upload` & `POST /api/smart-form/data-bridge/ingest`: Quét cấu trúc CSV/XLSX (`IFormFile`), khử trùng lặp nội bộ file, thực hiện True Upsert vào `IsmsUnifiedAsset`, lưu `DATASET_SNAPSHOT` & `DataMappingProfile`.
- `POST /api/smart-form/documents/{assetId}/lifecycle`: Chuyển trạng thái vòng đời (`IN_REVIEW -> APPROVED_LOCKED -> ARCHIVED -> DISPOSAL_REQUESTED -> DESTROYED_SEALED`) kèm niêm phong `AuditSeal` SHA-256.

---

## 9. Định Lượng, Định Giá Tài Sản & Cầu Nối Bút Toán Kế Toán (`AssetAccountingController`)

- `GET/POST /api/asset-accounting/profiles`: Quản trị hồ sơ định lượng (`Quantity`, `UnitOfMeasure`), định giá (`OriginalCost`, `NetBookValue`, `FairMarketValue`) & tài khoản kế toán (`GlAssetAccount`, `GlDeprAccount`, `GlExpenseAccount`, `CostCenterCode`); tự động ghi bút toán `ASSET_ACQUIRED`.
- `POST /api/asset-accounting/profiles/{assetCode}/depreciate` & `/dispose`: Tính khấu hao theo phương pháp OCP (`STRAIGHT_LINE`, `DECLINING_BALANCE`, `UNITS_OF_PRODUCTION`, `NO_DEPRECIATION`) và sinh bút toán kép `MONTHLY_DEPRECIATION` / `ASSET_DISPOSAL` gắn `AuditSeal` SHA-256.
- `GET /api/asset-accounting/journals`, `GET /api/asset-accounting/journals/export-csv` & `GET /api/asset-accounting/smartform-summary`: Tra cứu, xuất CSV bút toán kế toán và tổng hợp bảng `{ChiTieu, DauNam, CuoiNam, TangGiam}` cho SmartForm OS.
