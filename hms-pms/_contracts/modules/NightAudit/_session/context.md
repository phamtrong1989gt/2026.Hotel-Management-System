---
module: NightAudit
project: PMS          # App.Modules.PMS
feModule: main        # features/main/night-audit
# scope = glob (từ gốc 1.DzonAI) của DẤU VÂN TAY fp — chuẩn §4. Luôn loại: _session/**, logs/**, bin/**, obj/**, node_modules/**. Dòng bắt đầu `!` = glob LOẠI TRỪ (vd tệp tên ghép của module khác lọt vào `*{M}*`)
# (Khối dưới chỉ là MẪU: `module-session-tool init` GHI ĐÈ bằng scope sinh từ tên module + mọi entity trong model.yaml. Tệp dùng chung / DTO tên riêng thêm tay; kiểm: `scope-gaps`.)
scope:
  - _contracts/modules/NightAudit/**
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Application/Events/InProcessEventPublisher.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Application/Events/EventRejectedException.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Application/Events/IEventPublisher.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Application/Events/IEventHandler.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Application/Events/HotelCreatedEvent.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Application/HotelService.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/PmsModule.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Persistence/HotelScope/ICrossHotelWriteRepository.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Persistence/HotelScope/HotelScopedRepository.cs
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/HotelScope/HotelScopeArchitectureTests.cs
  - src/Apps/PMS/FE/scripts/tests/night-audit*
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/NightAudit/**
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*NightAudit*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*TimeSystem*
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/PMS/**/*NightAudit*
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/PMS/**/*TimeSystem*
  - src/Apps/PMS/BE/App.Api.PMS/Export/NightAudit/**
  - src/Apps/PMS/FE/src/app/features/main/night-audit/**
  - src/Apps/PMS/scripts/sql/*night-audit*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Application/ReservationNewDayReopenCheck.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Application/FolioNewDayReopenCheck.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Application/ShiftOpenNightAuditCheck.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Persistence/IPmsDbContext.cs
---

# Context — NightAudit

## Ý nghĩa module

Ngày hệ thống (ngày kinh doanh) của từng khách sạn (MOD-11 · F-11-01, đợt 1): tạo đúng một dòng `TimeSystem` khi nhận EV-18 của K77 (đồng bộ, cùng giao dịch), công bố VW-01 `(HotelId, Date)`, hộp xem chỉ đọc cho người trực ca. F-11-02…06 HOÃN (PRD §0, §12).

## Đã sinh và đã vibe

| Lớp | Sinh bởi bộ sinh | Thêm bằng vibe |
|---|---|---|
| Spec | PRD.md · module / model / api / screens.yaml (2026-11-26; không flow.md) | — |
| BE | `NightAuditController` (1 endpoint) · `NightAuditService` · `NightAuditHotelCreatedHandler` · `NightAuditDateRules` · `ITimeSystemView` / `TimeSystemView` · 2 DTO · H3 (`InProcessEventPublisher`, `EventRejectedException`) · script `sso-080` | — |
| FE | `features/main/night-audit` (trang một thẻ · hộp `detail/` · service · model · util · i18n vi / en) · route `night-audit` | — |
| Test | BE `Modules/NightAudit` 31 ca (`--filter FullyQualifiedName~Modules.NightAudit.`) · FE 11 ca node (`night-audit*.test.mjs`) | — |

## Điểm nối dùng chung đã sửa

- `BE/Modules/App.Modules.PMS/PmsModule.cs` — H3 đổi `LoggingEventPublisher` → `InProcessEventPublisher`; khối đăng ký MOD-11 (bên nhận, `ITimeSystemView`, `INightAuditService`); một dòng chú thích tổng.
- `Application/Events/{IEventPublisher,IEventHandler,HotelCreatedEvent}.cs` — chú thích theo hành vi mới; XOÁ `LoggingEventPublisher.cs`.
- `Application/HotelService.cs` (#7) — thêm `catch (EventRejectedException)`; sửa chú thích dòng phát EV-18.
- `Persistence/{ITimeSystemRepository,TimeSystemRepository}.cs` — `ICrossHotelWriteRepository<TimeSystem>` + `AllowNewHotelWrites`; `Domain/TimeSystem.cs` — chú thích; `Persistence/HotelScope/{ICrossHotelWriteRepository,HotelScopedRepository}.cs` — chú thích (và câu `NotSupportedException`) nêu đủ ba đích.
- `Tests/App.Tests.PMS/HotelScope/HotelScopeArchitectureTests.cs` — danh sách người gọi / entity / tệp repository của đường ghi hẹp, luật CẶP người gọi ↔ đích (`NewHotelWritePairs`) + tự kiểm.
- README module PMS + README test project — dòng mô tả.
- `FE/src/app/features/main/main.routes.ts` — khối `module 24 NightAudit`.

## Đợt 2 (A-114, 2026-12-01 — pt-dev `spec,be`)

- Spec: PRD §13 · module / model / api (10 endpoint) / screens (7 màn) cập nhật tại chỗ; decisions #12–21.
- BE: `NightAuditLog` (model · EF · repository có phạm vi · DbSet · DI) · `ITimeSystemRowLock` (`TimeSystemRepository.Locks.cs`) · cơ chế `INightAuditCheck` + `NightAuditGateRunner` + kiểm sẵn (NA-01 / 33 / 37 / 32; GATE-06 hai kiểm) · `NightAuditPreviewStore` (`IDistributedCache`, 60 phút trượt) · `NightAuditService.{Preview,Close,Reopen,Log}.cs` · EV-10 / EV-11 / EV-23 · 9 kiểm ở module chủ (`Reservation*NightAuditCheck`, `ReservationNewDayReopenCheck`, `Folio*NightAuditCheck`, `FolioNewDayReopenCheck`, `ShiftOpenNightAuditCheck`) · script `sso-102`.
- Điểm nối dùng chung đợt 2: `PmsModule.cs` (khối MOD-11 đợt 2; `INightAuditService` đổi AddScoped → AddRoleService), `IPmsDbContext.cs` (DbSet `NightAuditLogs`), `ENightAuditAction` (+ `SetDate = 2`), `TimeSystemRepository.cs` (partial + trường khoá), `scripts/sql/README.md` (một dòng).
- Test: `Modules/NightAudit` 78 ca (31 cũ + 47 mới).

## Đợt 3 (A-135, 2026-12-01 — pt-dev `spec,be,fe`)

- Spec: PRD §14 · api (19 endpoint) · screens (10 màn) · module; decisions #29–38; script `sso-115` (SetDate · ScanIndex · ScanRun · ScanExport, KHÔNG cấp quyền).
- BE: `NightAuditService.SetDate.cs` (TX-18, GATE-06 FromDate = min(N, D)) · `NightAuditScanService` (+ `.Read.cs`, `NightAuditScanStore`, `NightAuditScanRules`, `NightAuditScanCatalog`) · `INightAuditCheck.SupportsScan` + `NightAuditCheckMode.Scan` · runner `RunChecksAsync` / `Registered` · `BlockCount` chỉ Chặn (A-134).
- Điểm nối / tệp module khác đã THÊM: `PmsModule.cs` (2 dòng), `main.routes.ts` (2 route), `scripts/sql/README.md` (1 dòng), `AppLogObjectIdRulesTests` (Allow runId); `SupportsScan` ở Folio NA-06 (+ nhánh Scan) / 07 / 34, Shift NA-11 / 12 / 13, Stock NA-28 / 29; `ReservationNewDayReopenCheck` (PHONG_DANG_O).
- FE: `set-date/` (trang + hộp + util) · `scan/` (trang + util) · bảng Vướng chế độ `scan` · i18n · test node `night-audit-dot3*.test.mjs`.

## 2026-12-12 / 13 — giao diện mới, soát lại, dọn để đóng (decisions #40…#50)

- FE: MỘT trang «Ngày hệ thống»; Đóng ngày · Mở lại · Sửa ngày · Rà soát · Nhật ký đều mở bằng HỘP (không còn route riêng). «Mở chỗ sửa» mở tab mới.
- Đóng ngày không tính tiền phòng (ở màn Folio); hoá đơn điện tử không liên quan (bỏ NA-30) — còn 30 cặp kiểm bắt buộc.
- Thông điệp kiểm gọi phòng bằng số phòng, Folio bằng «sổ quỹ chung» / «Folio Phòng N»; ngữ cảnh kiểm có `SystemDate` / `ScanToDate` cho Rà soát.

## Việc còn mở

- Xem [backlog.md](backlog.md) (phần đầu: của module này; phần «Chờ lõi hoặc module khác» không chặn việc đóng) và [resume.md](resume.md).
