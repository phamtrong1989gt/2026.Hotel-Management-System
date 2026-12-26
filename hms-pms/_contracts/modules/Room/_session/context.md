---
module: Room
project: PMS          # App.Modules.PMS
feModule: main        # features/main/room
# scope = glob (từ gốc 1.DzonAI) của DẤU VÂN TAY fp — chuẩn §4. Luôn loại: _session/**, logs/**, bin/**, obj/**, node_modules/**. Dòng bắt đầu `!` = glob LOẠI TRỪ (vd tệp tên ghép của module khác lọt vào `*{M}*`)
# (Khối dưới chỉ là MẪU: `module-session-tool init` GHI ĐÈ bằng scope sinh từ tên module + mọi entity trong model.yaml. Tệp dùng chung / DTO tên riêng thêm tay; kiểm: `scope-gaps`.)
scope:
  - _contracts/modules/Room/**
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/Room*.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/IRoom*.cs
  - !src/Apps/PMS/BE/Modules/App.Modules.PMS/**/RoomType*
  - !src/Apps/PMS/BE/Modules/App.Modules.PMS/**/IRoomType*
  - !src/Apps/PMS/BE/Modules/App.Modules.PMS/**/RoomConnection*
  - !src/Apps/PMS/BE/Modules/App.Modules.PMS/**/IRoomConnection*
  - !src/Apps/PMS/BE/Modules/App.Modules.PMS/**/RoomAdvancedNote*
  - !src/Apps/PMS/BE/Modules/App.Modules.PMS/**/IRoomAdvancedNote*
  - !src/Apps/PMS/BE/Modules/App.Modules.PMS/**/RoomMoveHistory*
  - !src/Apps/PMS/BE/Modules/App.Modules.PMS/**/RoomBlock*
  - !src/Apps/PMS/BE/Modules/App.Modules.PMS/**/IRoomBlock*
  - !src/Apps/PMS/BE/Modules/App.Modules.PMS/**/ERoomBlock*
  - !src/Apps/PMS/BE/Modules/App.Modules.PMS/**/IRoomMoveHistory*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/CreateRoomCommand.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/EditRoomCommand.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/ERoom*.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/AllowAllRoomChangeGate.cs
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/RoomChange/*RoomStock*.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/ReservationRoomPrice*.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/IReservationRoomPrice*.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/StayDeclaration*.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/IStayDeclaration*.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/BatchOperationItemRepository.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/IBatchOperationItemRepository.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/BatchOperationItemConfiguration.cs
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/Room/**
  - src/Apps/PMS/BE/App.Api.PMS/Export/Room/**
  - src/Apps/PMS/FE/src/app/features/main/room/**
  - !src/Apps/PMS/FE/src/app/features/main/room/**/*room-connection*
  - !src/Apps/PMS/FE/src/app/features/main/room/**/*room-advanced-note*
  - src/Apps/PMS/FE/scripts/tests/room.util.test.mjs
  - src/Apps/PMS/FE/scripts/tests/room-wiring.test.mjs
  - src/Apps/PMS/scripts/sql/*_sso-073_room*
---

# Context — Room

## Ý nghĩa module

Danh mục phòng vật lý của MỘT khách sạn, cho Quản trị viên (F-02-05): thêm lẻ, Tạo theo dải, Nhập / Xuất Excel, sửa (qua cổng GATE-08 khi đổi loại / ngừng), xoá khi chưa có tham chiếu (DC-12), hàng loạt (Đổi loại · Gán ghi chú · Ngừng sử dụng). THEO KHÁCH SẠN (`HotelScopedRepository`). Cùng lượt với hai module anh em RoomConnection (F-02-07) và RoomAdvancedNote (F-02-08) — ba controller, ba thư mục spec, MỘT màn FE `room` (A-90).

## Đã sinh và đã vibe

| Lớp | Sinh bởi bộ sinh | Thêm bằng vibe |
|---|---|---|
| Spec | PRD.md + module / model / api / screens.yaml + `_session`, 2026-11-22 (22 action; M1 danh sách, M2 form, M3 Tạo theo dải + 5 hộp xác nhận; Xuất + Nhập Excel; KHÔNG xoá hàng loạt). | — |
| BE | `/developer` (pt-dev) 2026-11-22: `RoomService` (partial `.cs` / `.Read` / `.Batch` / `.Range` / `.Gate` / `.Helpers`) + `IRoomService` + `RoomController` (22 endpoint) + `RoomReferenceCounter` + `RoomImportService` + cổng `IRoomChangeGate` (+ bản mặc định cho qua) + EV-31 `RoomChangedEvent` + 8 lệnh + 11 DTO; model + EF + repository MỚI: `ReservationRoomPrice` · `RoomBlock` · `StayDeclaration`; `export.json`. | — |
| FE | `pt-dev` (fe) 2026-11-22: `features/main/room` — `RoomComponent` (M1 list chuẩn + chip + Xuất / Nhập Excel + hàng loạt) · `RoomEditComponent` (M2 + M5 «Vẫn lưu» + Xoá) · hai khối con `blocks/` (service riêng RoomConnection / RoomAdvancedNote) · `RoomRangeComponent` (M3) · `RoomBulkComponent` (M4a / M4b) · i18n vi + en · route `room`. | — |
| Test | FE `scripts/tests/room.util.test.mjs` (24 ca) + `room-wiring.test.mjs` (24 ca), có đột biến chứng minh. BE `Modules/Room/` — 30 ca (cô lập hai khách sạn, trùng Mã + cha, DC-12, GATE-08 + EV-31, hàng loạt, Tạo theo dải, Nhập Excel, xuất + binding lệnh, bảng quyền R67 của ba controller). | — |

## Điểm nối dùng chung đã sửa

Đã sửa (2026-11-22, chỉ THÊM — liệt kê khoá `SHARED_FILES` ở báo cáo): `PmsModule.cs` (khối «Phòng · Phòng thông nhau · Ghi chú nâng cao gắn phòng») · `Persistence/IPmsDbContext.cs` (4 DbSet) · `Application/PmsMappingProfile.cs` (khối «Room») · `Domain/Room.cs` (gắn `[CategoryEnum]` cho `EHousekeepingStatus`) · `IRoomRepository` / `RoomRepository` (`CountByStatusAsync`, `GetMaxOrderByFloorAsync`) · `IReservationRoomRepository` / `IRoomMoveHistoryRepository` / `ITransactionRepository` / `IComplaintRepository` + cài đặt (`CountByRoomAsync`) · `IRoomAdvancedNoteRepository` + cài đặt (`GetByRoomAsync`, `GetRoomIdsWithNoteAsync`).

## Việc còn mở

- **Dev chạy tay:** `scripts/sql/2026-11-22_sso-073_room.sql` (DryRun trước; menu «Phòng» thứ tự 5; RoomConnection / RoomAdvancedNote chức năng ẨN) + cấp quyền.
- **UI/UX M2 / M3 HOÃN** (`ui-debt.md`); chạy thử trên trình duyệt CHƯA (chỉ tsc · ngc · node test · check:all).
- **MOD-06 (#28):** đăng ký `IRoomChangeGate` thật; **#12 RoomBlock:** khoá phòng hàng loạt (R-02-05-40).
