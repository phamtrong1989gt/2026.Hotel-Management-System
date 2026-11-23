---
module: Zone
project: PMS          # App.Modules.PMS
feModule: main        # features/main/zone
# scope = glob (từ gốc 1.DzonAI) của DẤU VÂN TAY fp — chuẩn §4. Luôn loại: _session/**, logs/**, bin/**, obj/**, node_modules/**. Dòng bắt đầu `!` = glob LOẠI TRỪ (vd tệp tên ghép của module khác lọt vào `*{M}*`)
# (Khối dưới chỉ là MẪU: `module-session-tool init` GHI ĐÈ bằng scope sinh từ tên module + mọi entity trong model.yaml. Tệp dùng chung / DTO tên riêng thêm tay; kiểm: `scope-gaps`.)
scope:
  - _contracts/modules/Zone/**
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*Zone*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/Floor.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/FloorConfiguration.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/FloorRepository.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/IFloorRepository.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/Room.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/RoomConfiguration.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/RoomRepository.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/IRoomRepository.cs
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/Zone/**
  - src/Apps/PMS/BE/App.Api.PMS/Export/Zone/**
  - src/Apps/PMS/FE/src/app/features/main/zone/**
  - src/Apps/PMS/FE/scripts/tests/zone-references*
  - src/Apps/PMS/scripts/sql/*zone*
---

# Context — Zone

## Ý nghĩa module

Danh mục khu vực của MỘT khách sạn (khu phòng nghỉ, bếp, SPA, khu khác) cho Quản trị viên; gắn cho tầng và phòng — chỉ khu vực loại Hotel đang Sử dụng mới gán được cho phòng (R-02-02-9). Là danh mục THEO KHÁCH SẠN ĐẦU TIÊN sinh bằng bộ sinh với H1 thật (`HotelScopedRepository`, `HotelId` suy từ vai trò — A-83, không do client gửi). Chặn đổi Loại khi còn phòng (ZONE_HAS_ROOMS), chặn Ngừng sử dụng khi còn tầng / phòng đang Sử dụng (CHILD_ACTIVE), chặn xoá khi còn tầng / phòng tham chiếu (IN_USE); có Xuất / Nhập Excel + hàng loạt. Nguồn: PRD.md §0 + §10, prep-prompt.md (dev chốt 2026-11-22).

## Đã sinh và đã vibe

| Lớp | Sinh bởi bộ sinh | Thêm bằng vibe |
|---|---|---|
| Spec | PRD.md + module / model / api / screens.yaml + prep-prompt.md, 2026-11-22 (14 action; 1 màn danh sách + 1 hộp form + 4 hộp xác nhận / nhập). | — |
| BE | `/developer` 2026-11-22 vào `App.Modules.PMS` (BE 28 tệp mới: `Zone` + `Floor` + `Room` (chỉ model / EF / repository, `Room` đủ cột cho #10 / #11) · `ZoneService` (4 tệp partial: ghi · đọc · hàng loạt · hàm riêng) · `ZoneImportService` · `ZoneController` (14 endpoint) · DTO / lệnh · `export.json`) + script SSO `sso-066`. | — |
| FE | `/fe-developer` 2026-11-22: `features/main/zone` (zone.model · zone.service · zone-references.util · zone.component · edit/zone-edit.component · i18n vi + en 45 khoá lá) · route `zone` · test node `zone-references.util.test.mjs` (6 ca) · M1 danh sách chuẩn đầy đủ, M2 hộp 4 ô, M3 / M4 / M6 hộp xác nhận, M5 hộp Nhập của lõi; sửa vòng hai (M6 thống nhất RoomType / ServiceType). | — |
| Test | `Modules/Zone` (13 ca — lệnh `dotnet test -c Release --filter Modules.Zone` 2026-11-22; hành vi nhắm đích — nhập Excel qua H1 ×2 · cô lập khách sạn · trùng theo khách sạn · ZONE_HAS_ROOMS / IN_USE / CHILD_ACTIVE đơn và hàng loạt ×2; vòng hai: ràng buộc lệnh Sửa · BatchActivate · BatchDelete ×1 · TYPE_INVALID + thứ tự kiểm Sửa · đếm tham chiếu chéo khách sạn · Xuất chéo khách sạn — + bảng quyền R67 + giàn `ZoneServiceRig`); gate kiến trúc của app tự quét mã mới. | — |

## Điểm nối dùng chung đã sửa

- `BE/Modules/App.Modules.PMS/PmsModule.cs` — đăng ký `IZoneRepository` / `IZoneService` / `ZoneImportService` (keyed `"Zone"`) + `IFloorRepository` / `IRoomRepository`.
- `BE/Modules/App.Modules.PMS/Persistence/IPmsDbContext.cs` — thêm 3 `DbSet` (`Zones`, `Floors`, `Rooms`).
- `BE/Modules/App.Modules.PMS/Application/PmsMappingProfile.cs` — khối «Zone» (`Zone → ZoneDTO`, lệnh Thêm / Sửa → `Zone`; KHÔNG ánh xạ Floor / Room).
- `BE/Modules/App.Modules.PMS/README.md` + `BE/Tests/App.Tests.PMS/README.md` — hàng bảng «Hiện có gì» + mục «MẪU ĐÃ CHẠY — module Zone».
- `FE/src/app/features/main/main.routes.ts` — thêm khối route của module (2026-11-22).

## Việc còn mở

- **Chạy script SSO** `scripts/sql/2026-11-22_sso-066_zone.sql` (điều phối / dev; KHÔNG chạy SQL ở bước BE) rồi cấp quyền Zone/* cho vai trò quản trị ở SSO; bảng `Zone` / `Floor` / `Room` phải có trong CSDL PMS (script tạo bảng + xuất baseline theo `gen-baseline.ps1`, R79 — việc của coder; DDL ở `_architecture/sql-table`).
- **FE** (`features/main/zone`) — ĐÃ SINH 2026-11-22 (xem dòng FE ở bảng trên); ba mã lỗi `HOTEL_*` ở FE (README H1 «Việc FE»).
- **Hoãn có chủ đích (dev 2026-11-22):** lối «Ngừng sử dụng các phòng của khu vực» (R-02-02-12) làm ở phần 2 cùng #11; tab «Khu vực» nhúng trong hộp khách sạn làm ở phần 2 của #7.
- **Chờ coder:** xem [decisions.md](decisions.md) (quyền `Index` hay `Edit` của hai hàm đếm · máy chủ có ép xác nhận khi chỉ còn con đã ngừng · nhật ký lô một dòng tổng kết).
- **Chưa kiểm:** SQL Server thật · pipeline MVC thật (`HotelScopeViolationFilter` chạy tay) · trình duyệt.
