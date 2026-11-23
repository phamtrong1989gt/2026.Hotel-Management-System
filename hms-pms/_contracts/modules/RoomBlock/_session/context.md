---
module: RoomBlock
project: PMS          # App.Modules.PMS
feModule: main        # features/main/room-block
# scope = glob (từ gốc 1.DzonAI) của DẤU VÂN TAY fp — chuẩn §4. Luôn loại: _session/**, logs/**, bin/**, obj/**, node_modules/**. Dòng bắt đầu `!` = glob LOẠI TRỪ (vd tệp tên ghép của module khác lọt vào `*{M}*`)
# Tệp dùng chung đã sửa (PmsModule.cs · IPmsDbContext.cs · PmsMappingProfile.cs · README) KHÔNG nằm trong scope — xem mục «Điểm nối dùng chung đã sửa».
scope:
  - _contracts/modules/RoomBlock/**
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*RoomBlock*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*CommandRequest*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Application/RoomChange/IRoomChangeGate.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Application/RoomChange/AllowAllRoomChangeGate.cs
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/RoomBlock/**
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/Room/ScriptedRoomChangeGate.cs
  - src/Apps/PMS/BE/App.Api.PMS/Export/RoomBlock/**
  - src/Apps/PMS/FE/src/app/features/main/room-block/**
  - src/Apps/PMS/FE/scripts/tests/room-block*
  - src/Apps/PMS/scripts/sql/*room-block*
---

# Context — RoomBlock

## Ý nghĩa module

Khoá phòng của MỘT khách sạn (F-02-06): Quản lý khách sạn xem khoá của một phòng, khoá phòng (K78, `OutOfOrder` có ngày cuối dự kiến / `OutOfService` dài hạn), gia hạn khoá `OutOfOrder` (K79), mở khoá = đóng khoá (K80), xuất Excel; Quản trị viên khoá HÀNG LOẠT (R-02-05-40, quyền `BatchCreate`). Khoá CHỈ thêm và đóng. Chống gửi trùng bằng `RequestId` + `CommandRequest`; cổng GATE-08 `CheckBlockAsync`; EV-21; ba cột tính ra `EffectiveFrom` · `EffectiveTo` · `IsOverdue` là hợp đồng cho MOD-05 / MOD-06. Không menu riêng (mở từ menu ⋮ của dòng phòng ở màn Room). Nguồn: PRD.md §0 + §12; A-91.

## Đã sinh và đã vibe

| Lớp | Sinh bởi bộ sinh | Thêm bằng vibe |
|---|---|---|
| Spec | PRD.md + module / model / api / screens.yaml + `_session`, 2026-11-23 (8 action; M1 danh sách trong hộp, M2 / M3 / B6 form, M4 / M5 xác nhận). `screens-check` PASS · R83 / R84 / R88 PASS. | — |
| BE | `RoomBlockService` (partial ×5) + `IRoomBlockService` + `RoomBlockRules` + `RoomBlockController` (8 endpoint) + 6 lệnh + 4 DTO + EV-21 + 3 kiểu kết quả cổng; model `CommandRequest` + EF + `ICommandRequestRepository` MỚI; THÊM vào `IRoomBlockRepository` · `RoomBlockConfiguration` (chỉ mục duy nhất) · `IRoomChangeGate.CheckBlockAsync`; `export.json`; script SSO sso-074 (dev tự chạy). | — |
| FE | `features/main/room-block` 14 tệp (model · util · service · M1 danh sách TRONG hộp + chip · M2 · M3 · B6 · lớp nền hộp · i18n vi / en) + SỬA THÊM màn Room (menu ⋮ + thanh hàng loạt: `room.component.ts` · i18n vi / en · `room-wiring.test.mjs`), 2026-11-23; `tsc` + `ngc` exit 0; `node --test` room-block 41/41, Room 48/48 (số liệu: `logs/gen-module.state.md`). | — |
| Test | BE `Modules/RoomBlock/` — 81 ca (`FullyQualifiedName~Modules.RoomBlock.`; toàn App.Tests.PMS 871/871): hàm thuần · K78 · K79 / K80 · hàng loạt (mỗi phòng MỘT giao dịch) · đọc / chip / DC-12 · cô lập khách sạn + gate R67; 13 + 9 + 4 đột biến chứng minh test bắt được. FE: 41/41 + 48/48 (`FE/scripts/tests/room-block*`, `room-wiring`). | — |

## Điểm nối dùng chung đã sửa

- `BE/Modules/App.Modules.PMS/PmsModule.cs` — khối `ICommandRequestRepository` + `IRoomBlockService` (module #12).
- `BE/Modules/App.Modules.PMS/Persistence/IPmsDbContext.cs` — `DbSet<CommandRequest> CommandRequests`.
- `BE/Modules/App.Modules.PMS/Application/PmsMappingProfile.cs` — cặp `RoomBlock → RoomBlockDTO`.
- `BE/Modules/App.Modules.PMS/Application/RoomChange/IRoomChangeGate.cs` + `AllowAllRoomChangeGate.cs` — THÊM `CheckBlockAsync` (+ ba kiểu kết quả `RoomBlockGate*` / `RoomBlockOrderWarning`); `BE/Tests/App.Tests.PMS/Modules/Room/ScriptedRoomChangeGate.cs` — thêm phương thức cho còn biên dịch.
- Tệp #11 dùng lại: `Persistence/IRoomBlockRepository.cs` · `RoomBlockRepository.cs` (thêm `GetOpenByRoomAsync` · `CountByClosedAsync`), `Persistence/Configurations/RoomBlockConfiguration.cs` (chỉ mục duy nhất `UX_RoomBlock_RoomId_Type_Open`), `Domain/ERoomBlockType.cs` (`[CategoryEnum]`).
- `BE/Modules/App.Modules.PMS/README.md` · `BE/Tests/App.Tests.PMS/README.md` — hai dòng mỗi tệp.
- FE (lượt FE): `FE/src/app/features/main/room/room.component.ts` + i18n vi / en + `FE/scripts/tests/room-wiring.test.mjs` (THÊM «Khoá phòng» vào menu ⋮ và thanh hàng loạt, không đổi hành vi cũ); `main.routes.ts` KHÔNG đổi (không route riêng).

## Việc còn mở

- Chờ coder chốt (decisions #29): hạn chờ cổng GATE-08 ("quá thời gian" ⇒ Chặn) làm ngay bằng CancelAfter hay chờ MOD-06 #28.
- Dev: chạy `scripts/sql/2026-11-23_sso-074_room-block.sql` (DryRun trước), cấp quyền; tạo bảng `CommandRequest` + chỉ mục `UX_RoomBlock_RoomId_Type_Open` ở CSDL PMS và xuất lại baseline (`gen-baseline.ps1`).
- Chờ coder chốt (decisions #15): hộp liệt kê đơn trùng từng phòng sau khoá hàng loạt.
