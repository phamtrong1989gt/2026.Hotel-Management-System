---
module: RoomType
project: PMS          # App.Modules.PMS
feModule: main        # features/main/room-type
# scope = glob (từ gốc 1.DzonAI) của DẤU VÂN TAY fp — chuẩn §4. Luôn loại: _session/**, logs/**, bin/**, obj/**, node_modules/**. Dòng bắt đầu `!` = glob LOẠI TRỪ (vd tệp tên ghép của module khác lọt vào `*{M}*`)
# (Khối dưới chỉ là MẪU: `module-session-tool init` GHI ĐÈ bằng scope sinh từ tên module + mọi entity trong model.yaml. Tệp dùng chung / DTO tên riêng thêm tay; kiểm: `scope-gaps`.)
scope:
  - _contracts/modules/RoomType/**
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*RoomType*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/ReservationRoom.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/ReservationRoomConfiguration.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/ReservationRoomRepository.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/IReservationRoomRepository.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/RoomMoveHistory*.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/IRoomMoveHistoryRepository.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/TicketPriceForDay*.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/ITicketPriceForDayRepository.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/TicketPriceForHour*.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/ITicketPriceForHourRepository.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/TicketPriceEALCheckIn*.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/ITicketPriceEALCheckInRepository.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/NightAuditAvailability*.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/INightAuditAvailabilityRepository.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/IRoomRepository.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/RoomRepository.cs
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/RoomType/**
  - src/Apps/PMS/BE/App.Api.PMS/Export/RoomType/**
  - src/Apps/PMS/FE/src/app/features/main/room-type/**
  - src/Apps/PMS/FE/scripts/tests/room-type*
  - src/Apps/PMS/scripts/sql/*room-type*
---

# Context — RoomType

## Ý nghĩa module

Danh mục loại phòng (hạng phòng: Standard, Deluxe…) của MỘT khách sạn cho Quản trị viên — đơn vị cấu hình giá (MOD-04) và thứ khách chọn khi đặt phòng theo hạng (MOD-06); độc lập với khu vực và tầng. Danh mục THEO KHÁCH SẠN (`HotelScopedRepository`, `HotelId` suy từ vai trò — A-83, không do client gửi). Mã / Tên duy nhất THEO khách sạn (tính cả Ngừng sử dụng); Sức chứa 1–20 và Thứ tự 0–9999 kiểm ở máy chủ; Thứ tự điền sẵn bằng `GetNextOrder`; chặn Ngừng sử dụng khi còn phòng đang Sử dụng (CHILD_ACTIVE); chặn xoá khi còn tham chiếu ở 8 cột của 7 bảng (IN_USE, DC-12); có Xuất / Nhập Excel + hàng loạt. Nguồn: PRD.md §0 + §12, prep-prompt.md (dev chốt 2026-11-22).

## Đã sinh và đã vibe

| Lớp | Sinh bởi bộ sinh | Thêm bằng vibe |
|---|---|---|
| Spec | PRD.md + module / model / api / screens.yaml + prep-prompt.md, 2026-11-22 (15 action; 1 màn danh sách + 1 hộp form + 4 hộp xác nhận / nhập). | — |
| BE | `pt-agent-dev-backend` 2026-11-22 vào `App.Modules.PMS`: `RoomType` (entity IHotelScoped · EF · `RoomTypeRepository : HotelScopedRepository` · `RoomTypeService` 4 tệp partial: ghi · đọc · hàng loạt · hàm riêng · `RoomTypeReferenceCounts` · `RoomTypeImportService` · `RoomTypeController` 15 endpoint · lệnh / DTO · `export.json`) + sáu bảng chi-doc chỉ model / EF / repository (`ReservationRoom` · `RoomMoveHistory` · `TicketPriceForDay` · `TicketPriceForHour` · `TicketPriceEALCheckIn` · `NightAuditAvailability` — bảng cuối KHÔNG IHotelScoped, khoá chính tổ hợp) + thêm MỘT hàm đếm `CountByRoomTypeAsync` vào `IRoomRepository` / `RoomRepository` (do chuỗi Zone tạo) + script SSO `sso-067`. | — |
| FE | `/fe-developer` 2026-11-22: `features/main/room-type` (room-type.model · service · util · component · edit/room-type-edit.component · i18n vi + en 54 khoá lá) · route `room-type` · test node `room-type.util.test.mjs` (10 ca) · M1 danh sách 10 cột chuẩn đầy đủ, M2 hộp 5 ô 2 nhóm (Thứ tự điền sẵn qua `GetNextOrder`), M3 / M4 / M6, M5 hộp Nhập của lõi; sửa vòng hai (khoá i18n `blockedNote`). | — |
| Test | `Modules/RoomType` (22 ca chạy — 21 thuộc tính [Fact] / [Theory], Theory bật / tắt hàng loạt mốc tương lai có 2 InlineData; lệnh `dotnet test -c Release --filter Modules.RoomType` 2026-12-02 ⇒ 22 pass; hành vi nhắm đích — nhập Excel qua H1 · cô lập khách sạn · trùng theo khách sạn · CHILD_ACTIVE + IN_USE 8 cột đơn và hàng loạt · miền Sức chứa / Thứ tự + thứ tự kiểm Sửa · `GetNextOrder` · BatchDelete / Activate / Deactivate · hàm THEO ID / LÔ / Xuất chéo khách sạn ⇒ 403 · JSON Sửa + ánh xạ · kẹp trang 50 / 100 + SortType · số chip = số dòng lưới · Xuất theo bộ lọc 105 dòng — + bảng quyền R67 + giàn `RoomTypeServiceRig`); gate kiến trúc của app tự quét mã mới. | — |

## Điểm nối dùng chung đã sửa

- `BE/Modules/App.Modules.PMS/PmsModule.cs` — đăng ký `IRoomTypeRepository` / `IRoomTypeService` / `RoomTypeImportService` (keyed `"RoomType"`) + sáu repository chi-doc (`IReservationRoomRepository` · `IRoomMoveHistoryRepository` · `ITicketPriceForDayRepository` · `ITicketPriceForHourRepository` · `ITicketPriceEALCheckInRepository` · `INightAuditAvailabilityRepository`); dòng giới thiệu trong summary.
- `BE/Modules/App.Modules.PMS/Persistence/IPmsDbContext.cs` — thêm 7 `DbSet` (`RoomTypes`, `ReservationRooms`, `RoomMoveHistories`, `TicketPriceForDays`, `TicketPriceForHours`, `TicketPriceEALCheckIns`, `NightAuditAvailabilities`).
- `BE/Modules/App.Modules.PMS/Application/PmsMappingProfile.cs` — khối «RoomType» (`RoomType → RoomTypeDTO` / `MinRoomTypeDTO`, lệnh Thêm / Sửa → `RoomType` gán TƯỜNG MINH `.Value`; KHÔNG ánh xạ sáu bảng chi-doc).
- `BE/Modules/App.Modules.PMS/Persistence/IRoomRepository.cs` + `RoomRepository.cs` — thêm hàm ĐỌC `CountByRoomTypeAsync` (tổng + đang Sử dụng theo `RoomTypeId`) — tệp do chuỗi Zone tạo, chỉ THÊM, không ghi đè phần đã có.
- `BE/Modules/App.Modules.PMS/README.md` + `BE/Tests/App.Tests.PMS/README.md` — hàng bảng «Hiện có gì» + mục «MẪU ĐÃ CHẠY — module RoomType» (nếu có).
- `FE/src/app/features/main/main.routes.ts` — thêm khối route của module (2026-11-22).

## Việc còn mở

- **Chạy script SSO** `scripts/sql/2026-11-22_sso-067_room-type.sql` (điều phối / dev; KHÔNG chạy SQL ở bước BE) rồi cấp quyền RoomType/* cho vai trò quản trị ở SSO; bảng `RoomType` / `ReservationRoom` / `RoomMoveHistory` / `TicketPriceForDay` / `TicketPriceForHour` / `TicketPriceEALCheckIn` / `NightAuditAvailability` phải có trong CSDL PMS (script tạo bảng + xuất baseline theo `gen-baseline.ps1`, R79 — việc của coder; DDL ở `_architecture/sql-table`).
- **FE** (`features/main/room-type`) — ĐÃ ĐỦ 9 tệp (5 `room-type.*` + `edit/` 2 tệp + `i18n/` vi · en 2 tệp), route đã nối; ba mã lỗi `HOTEL_*` ở FE (README H1 «Việc FE»).
- **Hoãn có chủ đích (dev 2026-11-22):** tab «Loại phòng» nhúng trong hộp khách sạn làm ở phần 2 của #7.
- **Chờ coder:** xem [decisions.md](decisions.md) (Sức chứa trống khi nhập Excel = 2 · danh sách tham chiếu logic QP-5).
- **Chưa kiểm:** SQL Server thật · pipeline MVC thật (`HotelScopeViolationFilter` chạy tay) · trình duyệt · cột `time(0)` / `date` của `ReservationRoom` / `RoomMoveHistory` trên SQL Server (đã chạy trên SQLite).
