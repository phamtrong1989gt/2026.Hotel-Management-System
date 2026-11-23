---
module: PartnerGroup
project: PMS          # App.Modules.PMS
feModule: main        # features/main/partner-group
# scope = glob (từ gốc 1.DzonAI) của DẤU VÂN TAY fp — chuẩn §4. Luôn loại: _session/**, logs/**, bin/**, obj/**, node_modules/**. Dòng bắt đầu `!` = glob LOẠI TRỪ (vd tệp tên ghép của module khác lọt vào `*{M}*`)
# (Khối dưới chỉ là MẪU: `module-session-tool init` GHI ĐÈ bằng scope sinh từ tên module + mọi entity trong model.yaml. Tệp dùng chung / DTO tên riêng thêm tay; kiểm: `scope-gaps`.)
scope:
  - _contracts/modules/PartnerGroup/**
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*PartnerGroup*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/Partner.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/PartnerConfiguration.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/PartnerRepository.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/IPartnerRepository.cs
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/PartnerGroup/**
  - src/Apps/PMS/BE/App.Api.PMS/Export/PartnerGroup/**
  - src/Apps/PMS/FE/src/app/features/main/partner-group/**
  - src/Apps/PMS/FE/scripts/tests/partner-group*
  - src/Apps/PMS/scripts/sql/*partner-group*
---

# Context — PartnerGroup

## Ý nghĩa module

Danh mục nhóm đối tác (nhóm nguồn khách: Khách lẻ, Đại lý, OTA…) của MỘT khách sạn cho Quản trị viên; khoá tra bảng giá khi đặt phòng và nhóm mà mỗi đối tác thuộc về; cờ `IsOta` cho hoá đơn OTA (MOD-09). THEO KHÁCH SẠN (`HotelId` từ vai trò — A-83); điểm khó DUY NHẤT: ô lọc Khách sạn = ĐỌC CHÉO tường minh CHỈ-ĐỌC (`ICrossHotelReadRepository.GetAllFromHotelAsync`), mọi lệnh GHI mang `HotelId` khác khách sạn của vai trò ⇒ 403. Ngừng sử dụng KHÔNG chặn / không cảnh báo (R-03-01-12); xoá đếm DC-12 ở 5 bảng. Nguồn: PRD.md §0 + §12, prep-prompt.md (dev chốt 2026-11-23), A-93.

## Đã sinh và đã vibe

| Lớp | Sinh bởi bộ sinh | Thêm bằng vibe |
|---|---|---|
| Spec | PRD.md + module / model / api / screens.yaml + prep-prompt.md, 2026-11-23 (15 action; 1 màn danh sách + 1 hộp form + 1 hộp xác nhận xoá + hộp Nhập / xoá hàng loạt của lõi). | — |
| BE | pt-dev 2026-11-23 vào `App.Modules.PMS`: `PartnerGroup` (sở hữu) + `Partner` (chi-doc, đủ cột) model / EF / repository · `CountByPartnerGroupAsync` thêm vào repository Reservation + ba bảng giá · `PartnerGroupService` (4 tệp partial) · `PartnerGroupImportService` · `PartnerGroupController` (15 endpoint) · DTO / lệnh · `export.json` · script SSO `sso-076`. | — |
| FE | pt-dev 2026-11-23: `features/main/partner-group` (model · service · util thuần · component danh sách + hộp Sửa · i18n vi + en) · route `partner-group` · 2 tệp test node (`partner-group.util.test.mjs`, `partner-group-wiring.test.mjs`). | — |
| Test | `Modules/PartnerGroup` (33 ca: 1 bảng quyền R67 + 32 ca hành vi — đọc chéo · cô lập khi ghi · trùng theo khách sạn · đếm 5 bảng + chặn xoá · Ngừng sử dụng không chặn · nhật ký IsOta · ràng buộc lệnh · nhập Excel · hàng loạt · xuất) + giàn `PartnerGroupServiceRig`. | — |

## Điểm nối dùng chung đã sửa

- `BE/Modules/App.Modules.PMS/PmsModule.cs` — đăng ký `IPartnerGroupRepository` / `IPartnerGroupService` / `PartnerGroupImportService` (keyed "PartnerGroup") + `IPartnerRepository`.
- `BE/Modules/App.Modules.PMS/Persistence/IPmsDbContext.cs` — thêm 2 `DbSet` (`PartnerGroups`, `Partners`).
- `BE/Modules/App.Modules.PMS/Application/PmsMappingProfile.cs` — khối «PartnerGroup» (Create / Edit → entity, `HotelId` Ignore).
- `BE/Modules/App.Modules.PMS/Persistence/{IReservationRepository,ReservationRepository,ITicketPriceForDayRepository,TicketPriceForDayRepository,ITicketPriceForHourRepository,TicketPriceForHourRepository,ITicketPriceEALCheckInRepository,TicketPriceEALCheckInRepository}.cs` — CHỈ THÊM `CountByPartnerGroupAsync`.
- `BE/Modules/App.Modules.PMS/README.md` + `BE/Tests/App.Tests.PMS/README.md` — hàng bảng «Hiện có gì» + mục gate / test của module.
- `FE/src/app/features/main/main.routes.ts` — thêm khối route của module (2026-11-23).

## Việc còn mở

- **Dev chạy script SSO** `scripts/sql/2026-11-23_sso-076_partner-group.sql` (KHÔNG chạy SQL ở bước sinh) rồi cấp quyền PartnerGroup/* cho vai trò quản trị; **tạo bảng `PartnerGroup` + `Partner`** ở CSDL PMS (DDL ở `_architecture/sql-table`; script tạo bảng + xuất baseline là việc của coder, R79).
- **Chờ coder chốt:** xem [decisions.md](decisions.md) (quyền Index hay Edit của hai hàm đếm · hàng loạt mang Id khách sạn khác trả NOT_FOUND từng dòng hay 403 · nhật ký lô một dòng tổng kết · cột Nhóm OTA / Trạng thái icon hay pill chữ).
- **Chưa kiểm:** SQL Server thật (so Mã / Tên không phân biệt hoa thường dựa collation; `CountByKeyAsync` GROUP BY) · pipeline MVC thật (`HotelScopeViolationFilter`) · trình duyệt (chế độ chỉ đọc, ô lọc `select-api` Khách sạn).
