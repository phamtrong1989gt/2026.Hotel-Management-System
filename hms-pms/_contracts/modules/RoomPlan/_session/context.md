---
module: RoomPlan
project: PMS          # App.Modules.PMS
feModule: main        # features/main/room-plan
# scope = glob (từ gốc 1.DzonAI) của DẤU VÂN TAY fp — chuẩn §4. Luôn loại: _session/**, logs/**, bin/**, obj/**, node_modules/**. Dòng bắt đầu `!` = glob LOẠI TRỪ (vd tệp tên ghép của module khác lọt vào `*{M}*`)
# (Khối dưới chỉ là MẪU: `module-session-tool init` GHI ĐÈ bằng scope sinh từ tên module + mọi entity trong model.yaml. Tệp dùng chung / DTO tên riêng thêm tay; kiểm: `scope-gaps`.)
scope:
  - _contracts/modules/RoomPlan/**
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*RoomPlan*
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/RoomPlan/**
  - src/Apps/PMS/BE/App.Api.PMS/Export/RoomPlan/**
  - src/Apps/PMS/FE/src/app/features/main/room-plan/**
  - src/Apps/PMS/FE/scripts/tests/room-plan-*
  - src/Apps/PMS/FE/scripts/tests/_rp-*
  - src/Apps/PMS/scripts/sql/*room-plan*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*ReservationByRoom*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Application/ReservationService.CreateByRoom.cs
---

# Context — RoomPlan

## Ý nghĩa module

Sơ đồ phòng (MOD-05 · F-05-01 / 02 / 04, module #29): Lịch phòng theo trục 7 / 15 / 31 ngày, Bảng phòng theo tầng tại ngày hệ thống (+ bảng chi tiết phòng, chế độ gọn) cho lễ tân / GM / buồng phòng, và hộp tạo đơn kéo thả cho khách vãng lai (K02). Module KHÔNG sở hữu bảng: trạng thái phòng TÍNH khi đọc (A-45); tạo đơn qua CMD-01 theo phòng của MOD-06; kiểm NA-35 cho Đóng ngày.

## Đã sinh và đã vibe

| Lớp | Sinh bởi bộ sinh | Thêm bằng vibe |
|---|---|---|
| Spec | PRD · module · model · api (10 endpoint) · screens (4 màn + 1 extra) · flow (pt-dev 2026-12-01, làm tay — module không bảng) | 2026-12-06 chốt UI: F-05-01…04, screens, ui-design / ui-review / ui-debt; `GetSummary.DisplayTotals` (add-only) |
| BE | Controller RoomPlan · IRoomPlanService + RoomPlanService (.Read / .Detail / .Create) · RoomPlanRules · RoomPlanRoomState · RoomPlanBlockOverdueNightAuditCheck (NA-35) · IReservationByRoomCreator + ReservationService.CreateByRoom.cs · 3 enum Domain · 5 lệnh / truy vấn · 19 DTO · sso-107 | — |
| FE | — | M1 Lịch phòng · M2 Bảng phòng (+ M4 gọn) · M3 · M5 (`features/main/room-plan`; thiết kế chốt 2026-12-06 trên bản mẫu rồi chuyển sang; nạp mọi tầng song song ≤ 4; buồng phòng qua API Housekeeping) |
| Test | Modules/RoomPlan: Rules · Read · Create · NightAudit · ControllerPermission · Wiring (+ RoomPlanRig, NightAuditProbe) | 2026-12-06: BE RoomPlan 68 ca; FE `FE/scripts/tests/room-plan-*.test.mjs` 140 ca |

## Điểm nối dùng chung đã sửa

- `BE/Modules/App.Modules.PMS/PmsModule.cs` — khối «MOD-05 · Sơ đồ phòng (RoomPlan; module #29)»: `AddScoped<IReservationByRoomCreator>` chuyển tiếp về `IReservationService` · `AddScoped<INightAuditCheck, RoomPlanBlockOverdueNightAuditCheck>` · `AddRoleService<IRoomPlanService, RoomPlanService>` (giữ khoá tệp).
- `scripts/sql/README.md` — một dòng cho `2026-12-01_sso-107_room-plan.sql` (giữ khoá tệp).
- Partial MỚI `Application/ReservationService.CreateByRoom.cs` thêm `IReservationByRoomCreator` vào lớp `ReservationService` của #28 (không sửa tệp có sẵn — decisions #3).

## Việc còn mở

- FE đã xong (VIBE 2026-12-06); nợ UI / việc còn lại ở `backlog.md` (UI-05-01-D1, D2, RP-10, dev khởi động lại API) · decisions #4, #22 chờ coder chốt; #25, #26 là mặc định dev có thể đổi · GAPS VW-02 dạng khách sạn / VW-21 dạng danh sách (decisions #5, #7) — chi tiết ở `backlog.md`.
