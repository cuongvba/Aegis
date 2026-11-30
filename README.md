# 🌐 AEGIS GLOBAL — COGNITIVE INFRASTRUCTURE & SOVEREIGN WORK OS
### *The Cognitive Intelligence, Assessment & Sovereign Verification Standard*

> **Quy mô Thực tế (Verified Codebase)**: **54 API Controllers** (`.NET 10`) · **90 Unit Test Suites** (`xUnit`) · **25 Phân hệ Giao diện** (`React 19`) · **Python 3.12 FastAPI** (`IRT 3-PL / CAT`) · **PostgreSQL (`jsonb/GIN/RLS`) + Redis 7 + Keycloak OIDC** · **13 Ngôn ngữ Toàn cầu + RTL (`ar`)**  
> **Hiến chương Định vị Thương hiệu**: 📖 [AEGIS_GLOBAL_BRAND_POSITIONING_CHARTER.md](docs/standards/AEGIS_GLOBAL_BRAND_POSITIONING_CHARTER.md) · **Đánh giá Tổng thể Quốc tế**: 📊 [AEGIS_GLOBAL_HOLISTIC_EVALUATION_AND_FUTURE_SUPREMACY_2026.md](docs/architecture/AEGIS_GLOBAL_HOLISTIC_EVALUATION_AND_FUTURE_SUPREMACY_2026.md)

---

## 🌟 5 Đại Trụ Cột Của Hệ Sinh Thái AegisGlobal

1. **📐 Bóc Tách Tài Liệu Siêu Cấp (`DOCX / PDF / Excel → Đề thi & Tri thức`)**:
   - **Tam Giác Vàng SoC & SSoT**: `DocxStateMachineClassifier` + `DynamicQuestionIngestionEngine` (CIG 4-Specs) + `UniversalCoordinateTaxonomyEngine` (5 Trục tọa độ, Pivot $O(1)$).
   - **Giải mã Toán học Nhị phân & PDF Không gian**: Chuyển trực tiếp byte WMF/MTEF sang Vector SVG & KaTeX không cần MS Office; xuất/nhập **IMS QTI 3.0, Moodle XML, GIFT, LTI 1.3**.
2. **🎓 Đào Tạo, Tâm Trắc Học, `Zen Studio`, `Arena` & `Kids World`**:
   - **Khảo thí Thích ứng**: **IRT 3-PL** ($a, b, c$) + **CAT**, Deep Knowledge Tracing (`DKT`), **FSRS v5**, `ACSE Micro-Course`, và Sát hạch GPLX Quốc gia.
   - **Creator Zen Studio & Arena**: Tạo đề 3 chạm, nạp RAM Prewarm (`ExamFortress`), 6 Gameshow Plugins (*Olympia, Rung Chuông Vàng, Chiếc Nón Kỳ Diệu, University Challenge, Jeopardy!, Nhanh Như Chớp*) chạy 60fps Canvas & Web Audio.
   - **Kids World, Office Studio & V-OS Music**: Giáo dục Di sản & Neural TTS (3–11 tuổi), Office-Free Studio, `AegisNotebook` đa nguồn, `Visual Lab` và `V-OS Sonic Studio`.
3. **🧠 Hệ Ba Ngôi AI Biện Chứng (`Epistemic AI Triad`)**:
   - `UniversalAiRouter` (Pareto FinOps + Semantic Cache) $\rightarrow$ `WolfPackSwarmEngine` (Đồng thuận SCI) $\rightarrow$ `UniversalSymposiumEngine` (6 Pha tranh biện) + `SymposiumPromptComposer` (`L0..Ln` Hot-Reload).
4. **🛡️ Bảo Mật, Đa Khách Thuê (`CDSA`), Thanh Toán Toàn Cầu & `B2B SaaS`**:
   - Cô lập 3 tầng (`Middleware → EF Global QueryFilter → PostgreSQL RLS`), TOTP 2FA, BYOK `AES-GCM`, CAS/COW SHA-256, `PaymentOrchestratorService` (PayOS, VietQR EMVCo, Stripe, Web3 Polygon), và Ma trận Bản quyền 4 tầng.
5. **🏛️ Quản Trị Tổ Chức, `ISMS ISO/IEC 27001:2022` & `OmniWork OS v1.0–v4.1` (13-Lang RTL)**:
   - Đồ thị Pháp lý $\leftrightarrow$ Ứng dụng $\leftrightarrow$ Tài sản, kiểm tra 2 tầng `PMC-02 + AD-06`, Mobile AI/LED + Offline-First Queue, cô lập `IT_ISMS_ONLY`.
   - `OmniWork OS`: Khép vòng `/dispatches` & `/isms`, SLA Pause-Aware `75%/100%`, Causal Fork-Join DAG + `AI_QA_AUDITOR`, Legacy Bridge (5 connectors), IoT + GPS Haversine, 6 Gói Ngành nghề + VRP, **Phân quyền 8-bit `CRUDAPIE` (`I=Import, E=Export`)**, **Phê duyệt Đa tầng (`GDV → KSV → Lãnh đạo`, Dual-Admin, Quorum `> 50%`)**, `OmniWorkStrictAuthFilter`, và **13 ngôn ngữ + RTL**.

---

## 🚀 Khởi Chạy Nhanh (Quick Start — Docker Compose & Local Dev)

### Cách 1: Chạy Full-Stack bằng Docker Compose *(Khuyến nghị)*
```bash
docker compose up -d --build
```
* Truy cập Web UI: `http://localhost:3000` (hoặc `/omniwork`, `/cskh`, `/isms`, `/smart-form`, `/office-studio`, `/arena`, `/kids`)
* Kiểm chứng sống toàn hệ thống (`8/8 E2E` + `Doc Sync`):
```pwsh
pwsh -File scripts/verify-omniwork-e2e.ps1
pwsh -File scripts/verify-docs-sync.ps1
```

### Cách 2: Chạy Phát triển Cục bộ (Local Dev)
* **Backend (.NET 10)**: `cd Backend/src/Aegis.API && dotnet run`
* **Frontend (React 19)**: `cd Frontend && npm install && npm run dev`
* **Scoped Unit Tests**: `dotnet test Backend/tests/Aegis.UnitTests --filter "FullyQualifiedName~OmniWorkEngineTests|FullyQualifiedName~IsmsGovernanceHelperTests"`

---

## 📚 Trung Tâm Tài Liệu Hệ Thống (Documentation Hub — ALDS v1.0)

* 🗺️ **[Cổng Tài Liệu Toàn Hệ Thống (`docs/README.md`)](docs/README.md)** & **[Chỉ Mục SSoT (`docs/INDEX.md`)](docs/INDEX.md)**
* 🤖 **[Đồ Thị Tri Thức Máy Đọc cho AI (`AEGIS_SYS_AI_MANIFEST.json`)](docs/AEGIS_SYS_AI_MANIFEST.json)** — Cây JSON `AegisSys` cấu trúc hóa toàn bộ phân hệ, điểm đánh giá, đối chuẩn & bước nâng đời.
* 📊 **[Đánh Giá Tổng Thể Theo Chuẩn Quốc Tế & Lộ Trình Dẫn Đầu Thế Giới (2026)](docs/architecture/AEGIS_GLOBAL_HOLISTIC_EVALUATION_AND_FUTURE_SUPREMACY_2026.md)**
* 🌌 **[Đại Đặc Tả Hệ Thống Thống Nhất (`AEGIS_UNIFIED_MASTER_SPECIFICATION.md`)](docs/AEGIS_UNIFIED_MASTER_SPECIFICATION.md)**
* 🏛️ **[Hồ Sơ Kiến Trúc & Vận Hành `ISMS` & `OmniWork OS`](docs/architecture/AEGIS_ISMS_AND_OMNIWORK_SYSTEM_DOSSIER.md)** & **[Sổ Tay 4 Đối Tượng Chuẩn Quốc Tế](docs/manuals/AEGIS_GLOBAL_4_PERSONA_MASTER_HANDBOOK.md)**
* 📄 **[Cẩm Nang `SmartForm OS v2.1` & Kế Toán Tài Sản](docs/manuals/AEGIS_SMARTFORM_OS_USER_GUIDE.md)** · **[Cẩm Nang Sổ `ATM/CDM` Động](docs/manuals/AEGIS_DYNAMIC_LEDGER_ASSET_ATM_CDM_GUIDE.md)** · **[`Office-Free Studio Guide`](docs/AEGIS_OFFICE_FREE_STUDIO_GUIDE.md)**
* 🔌 **[Đặc Tả `REST API`](docs/api/REST_API_REFERENCE.md)** · **[Lược Đồ Dữ Liệu `DATA_MODELS`](docs/architecture/DATA_MODELS.md)** · **[Quản Trị Đồng Bộ Tài Liệu (`aegis-living-doc-sync-guardian`)](.agents/skills/aegis-living-doc-sync-guardian/SKILL.md)**
