---
module: RoomConnection
project: PMS          # App.Modules.PMS
feModule: main        # features/main/room-connection
# scope = glob (từ gốc 1.DzonAI) của DẤU VÂN TAY fp — chuẩn §4. Luôn loại: _session/**, logs/**, bin/**, obj/**, node_modules/**. Dòng bắt đầu `!` = glob LOẠI TRỪ (vd tệp tên ghép của module khác lọt vào `*{M}*`)
# (Khối dưới chỉ là MẪU: `module-session-tool init` GHI ĐÈ bằng scope sinh từ tên module + mọi entity trong model.yaml. Tệp dùng chung / DTO tên riêng thêm tay; kiểm: `scope-gaps`.)
scope:
  - _contracts/modules/RoomConnection/**
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*RoomConnection*
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/RoomConnection/**
  - src/Apps/PMS/FE/src/app/features/main/room/**/*room-connection*
  - src/Apps/PMS/FE/scripts/tests/room-connection*
---

# Context — RoomConnection

## Ý nghĩa module

Phòng thông nhau của MỘT phòng (F-02-07), cho Quản lý khách sạn: xem cả hai chiều, thêm cặp (RoomId nhỏ trước), gỡ. Bảng nối thuần (không `Id` / `HotelId`), phạm vi thừa hưởng từ `Room`. Khối NẰM TRONG hộp Sửa phòng của module Room — không route / menu riêng (A-90).

## Đã sinh và đã vibe

| Lớp | Sinh bởi bộ sinh | Thêm bằng vibe |
|---|---|---|
| Spec | PRD.md + module / model / api / screens.yaml + `_session`, 2026-11-22 (4 action; hộp chọn phòng M6 + xác nhận gỡ M7). | — |
| BE | `RoomConnectionService` + `IRoomConnectionService` + `RoomConnectionController` (4 endpoint) + 3 lệnh + 2 DTO; model `RoomConnection` + cấu hình EF + `IRoomConnectionRepository` MỚI. | — |
| FE | CHƯA — khối nhúng trong màn `room` (lượt FE riêng của module Room). | — |
| Test | BE `Modules/RoomConnection/` — 3 ca (thứ tự cặp + trùng + khách sạn khác, ô chọn phân trang, gỡ + nhật ký). | — |

## Điểm nối dùng chung đã sửa

Dùng chung điểm nối đã sửa ở module Room (xem `Room/_session/context.md`): `PmsModule.cs` · `IPmsDbContext.cs` (DbSet `RoomConnections`).

## Việc còn mở

- FE: lưới nhỏ + hộp chọn + xác nhận gỡ nhúng trong RoomForm (lượt FE của Room).
