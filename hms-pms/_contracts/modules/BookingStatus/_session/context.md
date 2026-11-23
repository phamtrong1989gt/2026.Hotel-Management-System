---
module: BookingStatus
project: PMS          # App.Modules.PMS
feModule: main        # features/main/booking-status
# scope = glob (từ gốc 1.DzonAI) của DẤU VÂN TAY fp — chuẩn §4. Luôn loại: _session/**, logs/**, bin/**, obj/**, node_modules/**. Dòng bắt đầu `!` = glob LOẠI TRỪ (vd tệp tên ghép của module khác lọt vào `*{M}*`)
# (Khối dưới chỉ là MẪU: `module-session-tool init` GHI ĐÈ bằng scope sinh từ tên module + mọi entity trong model.yaml. Tệp dùng chung / DTO tên riêng thêm tay; kiểm: `scope-gaps`.)
scope:
  - _contracts/modules/BookingStatus/**
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*BookingStatus*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/Reservation.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/ReservationConfiguration.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/ReservationRepository.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/IReservationRepository.cs
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/BookingStatus/**
  - src/Apps/PMS/BE/App.Api.PMS/Export/BookingStatus/**
  - src/Apps/PMS/FE/src/app/features/main/booking-status/**
  - src/Apps/PMS/scripts/sql/*booking-status*
---

# Context — BookingStatus

## Ý nghĩa module

Danh mục DÙNG CHUNG nguồn đặt phòng (Trực tiếp, Điện thoại, Website, OTA…) cho Quản trị viên, KHÔNG có `HotelId` (A-10, BR-M01-015); `Reservation.BookingStatusId` của MOD-06 tham chiếu theo `Id`. Điểm đặc thù: module ĐẦU TIÊN của PMS có Xuất / Nhập Excel + ô chọn dòng + menu hàng loạt (Xuất đã chọn · Đặt Sử dụng · Đặt Ngừng sử dụng · Xoá hàng loạt — R-01-04-18…22); xoá / ngừng sử dụng đếm tham chiếu MỘT bảng (`Reservation`, DC-12), ngừng sử dụng hàng loạt có MỘT hộp xác nhận chung (M6); KHÔNG có luật xác nhận đổi tên. Tên module = entity = controller = `BookingStatus`. Nguồn: PRD.md §0 + §12, F-01-04.

## Đã sinh và đã vibe

| Lớp | Sinh bởi bộ sinh | Thêm bằng vibe |
|---|---|---|
| Spec | PRD.md v1 (`/spec-prep`) + module / model / api / screens.yaml (`/analyst`), 2026-11-21 — `flow.md` không có (tuỳ chọn) | — |
| BE | 2026-11-21 (agent dev-backend): entity `BookingStatus` + `Reservation` (chi-doc B2, 26 cột) · EF · repository · `BookingStatusService` · `BookingStatusImportService` (CatalogImportBase) · `BookingStatusController` 14 endpoint · `export.json` 5 cột · script SSO `2026-11-21_sso-060_booking-status.sql` · bảng quyền R67 | review BE: bỏ `isReadOnly: true` ở `CountReferencesBatch` (điều phối) |
| FE | 2026-11-21 (agent dev-frontend): `features/main/booking-status` — M1 list (colSelect · Xuất / Nhập Excel · menu hàng loạt · chip), M2 form + M3 beforeDelete + M4 saveApi, M6 tự dựng trong list (`bulkBtn` + `bulkDeactivate`); i18n vi + en; route ở `main.routes.ts` | review FE: cờ bận `deactivating` + thu hẹp `try` ở `bulkDeactivate` (điều phối) |
| Test | chỉ gate kiến trúc (bảng quyền R67; `App.Tests.PMS` 111 / 0 / 0 skip); test hành vi hoãn (D-32 / S11) | — |

## Điểm nối dùng chung đã sửa

BE (qua khoá `tab-lock`): `PmsModule.cs` (+ `AddRoutedRepository` BookingStatus / Reservation, `AddRoleService`, `AddOperationalCategoryCache<BookingStatus>`, `AddKeyedScoped<IImportService, BookingStatusImportService>("BookingStatus")`), `Persistence/IPmsDbContext.cs` (+ `DbSet BookingStatuses`, `Reservations`), `Application/PmsMappingProfile.cs` (+ khối BookingStatus), `Application/PmsCategoryRegistry.cs` (chỉ chú thích), `README.md` ×2. FE: `features/main/main.routes.ts` (+ khối module 03; tệp dùng chung nên KHÔNG đưa vào scope). Scope đã sửa 2026-11-21 và `scope-gaps` phủ đủ 37 tệp.

## Việc còn mở

- Dev chạy tay: script SSO `2026-11-21_sso-060_booking-status.sql` (`@DryRun = 1` rồi 0, đặt `@ConfirmDb`; sau đó cấp quyền Index · Edit · Delete · Export ở màn Vai trò, nếu không nút bị ẩn); bảng `dbo.BookingStatus` + 4 dòng khởi tạo + `SeedLedger`; bảng `dbo.Reservation` (MOD-06) TRƯỚC khi bật Xoá / Ngừng sử dụng; mẫu `export.xlsx` (tuỳ chọn); xem bằng mắt M1 / M2 / M4 / M5 / M6 + menu hàng loạt; baseline R79 chưa có ở PMS.
- Điểm mở nghiệp vụ và GAP khung: `decisions.md` (#1…#14).
