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

## Việc còn mở

- Chuyển #12 / #15 sang VW-01 (A-96) · dev chạy `sso-080` + cấp quyền · thử thật SQL Server / trình duyệt · đợt 2 F-11-02…06.
