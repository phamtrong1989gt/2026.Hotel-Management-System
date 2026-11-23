---
module: RoomAdvancedNote
project: PMS          # App.Modules.PMS
feModule: main        # features/main/room-advanced-note
# scope = glob (từ gốc 1.DzonAI) của DẤU VÂN TAY fp — chuẩn §4. Luôn loại: _session/**, logs/**, bin/**, obj/**, node_modules/**. Dòng bắt đầu `!` = glob LOẠI TRỪ (vd tệp tên ghép của module khác lọt vào `*{M}*`)
# (Khối dưới chỉ là MẪU: `module-session-tool init` GHI ĐÈ bằng scope sinh từ tên module + mọi entity trong model.yaml. Tệp dùng chung / DTO tên riêng thêm tay; kiểm: `scope-gaps`.)
scope:
  - _contracts/modules/RoomAdvancedNote/**
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*RoomAdvancedNote*
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/RoomAdvancedNote/**
  - src/Apps/PMS/FE/src/app/features/main/room/**/*room-advanced-note*
  - src/Apps/PMS/FE/scripts/tests/room-advanced-note*
---

# Context — RoomAdvancedNote

## Ý nghĩa module

Ghi chú nâng cao gắn phòng (F-02-08), cho Quản lý khách sạn: xem nhãn đã gắn (kể cả nhãn đã ngừng), gắn nhãn đang Sử dụng, gỡ. Bảng nối thuần (không `Id` / `HotelId`), phạm vi thừa hưởng từ `Room`; nhãn là danh mục dùng chung (chỉ đọc). Khối NẰM TRONG hộp Sửa phòng của module Room — không route / menu riêng (A-90).

## Đã sinh và đã vibe

| Lớp | Sinh bởi bộ sinh | Thêm bằng vibe |
|---|---|---|
| Spec | PRD.md + module / model / api / screens.yaml + `_session`, 2026-11-22 (4 action; hộp chọn nhãn M9 + xác nhận gỡ M10). | — |
| BE | `RoomAdvancedNoteService` + `IRoomAdvancedNoteService` + `RoomAdvancedNoteController` (4 endpoint) + 3 lệnh + 2 DTO; model + EF + `IRoomAdvancedNoteRepository` ĐÃ CÓ (module AdvancedNote #4) — THÊM `GetByRoomAsync`, `GetRoomIdsWithNoteAsync`. | — |
| FE | CHƯA — khối nhúng trong màn `room` (lượt FE riêng của module Room). | — |
| Test | BE `Modules/RoomAdvancedNote/` — 2 ca (gắn: nhãn ngừng / trùng / chưa phân loại / khách sạn khác; ô chọn + gỡ + nhật ký). | — |

## Điểm nối dùng chung đã sửa

Dùng chung điểm nối đã sửa ở module Room (xem `Room/_session/context.md`): `PmsModule.cs` (đăng ký dịch vụ) · `IRoomAdvancedNoteRepository` / `RoomAdvancedNoteRepository` (hai hàm đọc).

## Việc còn mở

- FE: lưới nhỏ + hộp chọn nhãn + xác nhận gỡ nhúng trong RoomForm (lượt FE của Room).
