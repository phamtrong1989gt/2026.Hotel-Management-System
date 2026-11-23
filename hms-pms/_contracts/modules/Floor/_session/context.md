---
module: Floor
project: PMS          # App.Modules.PMS
feModule: main        # features/main/floor
# scope = glob (từ gốc 1.DzonAI) của DẤU VÂN TAY fp — chuẩn §4. Luôn loại: _session/**, logs/**, bin/**, obj/**, node_modules/**. Dòng bắt đầu `!` = glob LOẠI TRỪ (vd tệp tên ghép của module khác lọt vào `*{M}*`)
# (Khối dưới chỉ là MẪU: `module-session-tool init` GHI ĐÈ bằng scope sinh từ tên module + mọi entity trong model.yaml. Tệp dùng chung / DTO tên riêng thêm tay; kiểm: `scope-gaps`.)
# Floor / Zone / Room ĐÃ CÓ model + EF + repository (chuỗi Zone #8): `*Floor*` phủ Floor.cs · FloorConfiguration · FloorRepository · IFloorRepository; Room chỉ THÊM hàm đếm ở IRoomRepository / RoomRepository.
scope:
  - _contracts/modules/Floor/**
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*Floor*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/IRoomRepository.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/RoomRepository.cs
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/Floor/**
  - src/Apps/PMS/FE/src/app/features/main/floor/**
  - src/Apps/PMS/FE/scripts/tests/floor*
  - src/Apps/PMS/scripts/sql/*floor*
---

# Context — Floor

## Ý nghĩa module

Danh mục tầng của MỘT khu vực trong khách sạn đang mở, cho Quản trị viên — cấp trung gian giữa khu vực (Zone) và phòng (Room); thứ tự hiển thị do `Order`. Danh mục THEO KHÁCH SẠN (`HotelScopedRepository`, `HotelId` suy từ vai trò — A-83, không do client gửi); `ZoneId` là khoá ngoại LOGIC tới khu vực cùng khách sạn đang Sử dụng, bất biến sau khi tạo. Mã duy nhất THEO khách sạn, Tên duy nhất THEO (khách sạn, khu vực); Thứ tự 0–9999 điền sẵn theo khu vực (`GetNextOrder`); chặn Ngừng sử dụng khi còn phòng đang Sử dụng (CHILD_ACTIVE), chặn bật lại khi khu vực cha đang ngừng (PARENT_INACTIVE), chặn xoá khi còn phòng tham chiếu (IN_USE, DC-12); có ô chọn dòng + hàng loạt; KHÔNG Xuất / Nhập Excel (dev chốt 2026-11-22). Nguồn: PRD.md §0 + §12, prep-prompt.md.

## Đã sinh và đã vibe

| Lớp | Sinh bởi bộ sinh | Thêm bằng vibe |
|---|---|---|
| Spec | PRD.md + module / model / api / screens.yaml + prep-prompt.md, 2026-11-22 (14 action; 1 màn danh sách + 1 hộp form + 3 hộp xác nhận; KHÔNG Excel). | — |
| BE | `/developer` 2026-11-22: `FloorService` (partial `.cs` / `.Read` / `.Batch` / `.Helpers`) + `IFloorService` + `FloorController` (14 endpoint, mỗi action 1 `[AuthorizePermission]`) + 6 lệnh + 5 DTO + `FloorRoomCount`; model / EF / `IFloorRepository` có sẵn từ chuỗi Zone #8 (chỉ THÊM hàm đọc). `ZoneId` bất biến sau khi tạo (R-02-03-2); dùng helper lõi `ListStandard` + `ChangeLogText` + `StatusCountBuilder`; script SSO `scripts/sql/2026-11-22_sso-070_floor.sql` (r84 PASS) | — |
| FE | `/fe-developer` 2026-11-22: `features/main/floor` (model · service · `floor.util` · màn danh sách · hộp Thêm / Sửa · i18n vi + en 54 khoá lá) + route `floor` ở `main.routes.ts`. M1 danh sách chuẩn KHÔNG Excel (ô chọn dòng + hàng loạt), M2 hộp 5 ô (Khu vực khoá khi Sửa; Thứ tự điền sẵn theo khu vực, `rangeWithMessage`), M3 / M4 / M6 theo recipe B24. Sửa vòng hai sau review FE: Thứ tự điền sẵn chỉ khi dirty, `beforeFocusInvalid`, `noActiveZone` ba trạng thái, test nối dây `floor-wiring` | — |
| Test | BE `Modules/Floor/` — 17 ca (cô lập hai khách sạn, trùng Mã / Tên theo khu vực, khu vực cha, CHILD_ACTIVE / IN_USE, hàng loạt, SearchPaged, NextOrder, khoảng Thứ tự, binding lệnh) + bảng quyền R67 · FE `scripts/tests/floor.util.test.mjs` 16 ca + `floor-wiring.test.mjs` 16 ca | — |

## Điểm nối dùng chung đã sửa

Đã sửa (2026-11-22, chỉ THÊM): `PmsModule.cs` (đăng ký `IFloorService` / `FloorService`) · `Application/PmsMappingProfile.cs` (khối «Floor») · `Persistence/IRoomRepository.cs` + `RoomRepository.cs` (hàm đọc `CountByFloorAsync`) · README module PMS + README test · FE `features/main/main.routes.ts` (khối «module 09 Floor»).

## Việc còn mở

- **Dev chạy tay:** script SSO `scripts/sql/2026-11-22_sso-070_floor.sql` (DryRun trước; menu «Tầng» thứ tự 3 icon `stairs` — chọn lại nếu trùng thứ tự với các script sso-064/066/067/068/069) + cấp quyền `Floor/Index · Detail · Edit · Delete` cho vai trò (KHÔNG Export / Import).
- **Chưa kiểm bằng mắt:** hộp M2 (Khu vực khoá + Thứ tự điền sẵn), lưới + chip, hộp M3 / M4 / M6, màn rỗng khi chưa có khu vực Sử dụng; chưa chạy SQL Server thật / pipeline MVC thật.
- Điểm mở và GAP khung: [decisions.md](decisions.md) (D-FE1…D-FE5 + #1…); việc còn lại / nợ: `backlog.md`. `chờ coder chốt` còn: #1 (Khu vực KHÔNG đổi khi Sửa — spec theo R-02-03-2, lệch prep-prompt).
