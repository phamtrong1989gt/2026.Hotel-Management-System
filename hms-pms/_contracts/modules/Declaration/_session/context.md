---
module: Declaration
project: PMS          # App.Modules.PMS
feModule: main        # features/main/declaration
# scope = glob (từ gốc 1.DzonAI) của DẤU VÂN TAY fp — chuẩn §4. Luôn loại: _session/**, logs/**, bin/**, obj/**, node_modules/**. Dòng bắt đầu `!` = glob LOẠI TRỪ (vd tệp tên ghép của module khác lọt vào `*{M}*`)
# (Khối dưới chỉ là MẪU: `module-session-tool init` GHI ĐÈ bằng scope sinh từ tên module + mọi entity trong model.yaml. Tệp dùng chung / DTO tên riêng thêm tay; kiểm: `scope-gaps`.)
scope:
  - _contracts/modules/Declaration/**
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*Declaration*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*StayDeclaration*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Persistence/StayRoomToRefresh.cs
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/Declaration/**
  - src/Apps/PMS/BE/App.Api.PMS/Export/Declaration/**
  - src/Apps/PMS/FE/src/app/features/main/declaration/**
  - src/Apps/PMS/FE/scripts/tests/declaration-*.test.mjs
  - src/Apps/PMS/scripts/sql/*_declaration.sql
  - "!src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*DeclarationSetting*"
  - "!src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*StayDeclarationSetting*"
  - "!src/Apps/PMS/FE/scripts/tests/declaration-setting-*.test.mjs"
---

# Context — Declaration

## Ý nghĩa module

Lễ tân xem khách đã đến cần khai báo lưu trú (hồ sơ `StayDeclaration` mỗi phòng-đơn × khách, cộng dòng thiếu khách), làm mới dữ liệu, xuất FILE khai báo theo lô (không gửi cổng), xác nhận / báo lỗi / thử lại / khai báo lại, xem nhắc quá hạn, ba thẻ dữ liệu cá nhân chỉ đọc và danh sách khách lưu trú giao công an (F-07-01, 02, 03, 04, 06, 07 — A-120).

## Đã sinh và đã vibe

| Lớp | Sinh bởi bộ sinh | Thêm bằng vibe |
|---|---|---|
| Spec | PRD · module · model (3 entity) · api (21 action + 1 con) · screens (16 màn) · flow · `scripts/sql/2026-12-01_sso-108_declaration.sql` (pt-dev #37 lượt 1, 2026-12-01) | 2026-12-13 gộp màn (decisions #22–#24): screens 9 màn (1 màn chính + 3 hộp danh sách), api / model / flow và F-07-01/02/03/04/06/07 đổi theo; drift #1 đóng |
| BE | entity + EF + repository `StayDeclarationHistory`, `StayDeclarationExport` (+ enum kết quả lô); `StayDeclarationRepository` (đã có từ #11) thêm truy vấn lọc / đếm / phòng cần làm mới / phòng chưa có hồ sơ; `DeclarationRules` (thuần), `DeclarationRefresher` (bước làm mới chung), `DeclarationService` (6 partial), controller `api/main/Declaration`, kiểm NA-05 / NA-31, kho tệp tạm, bộ chuyển đổi XML mặc định, chỗ cắm F-07-06 | — |
| FE | (lượt 2) | 2026-12-13: `declaration.component` = màn gộp; `parts/` chuyển từ bản mẫu (thư mục `features/sample/declaration` đã xoá); bỏ hàng tab và các trang export / process / overdue / personal-data / guest-list |
| Test | `Tests/App.Tests.PMS/Modules/Declaration/` — quy tắc thuần + hành vi SQLite + bảng quyền | 2026-12-13: `DeclarationMergedScreenTests` (lọc / sắp / đếm quá hạn, xuất tất cả chỉ Sẵn sàng, cờ Can*, câu báo, tên); test node FE canh màn gộp + chuyển hướng |

## Điểm nối dùng chung đã sửa

- `BE/Modules/App.Modules.PMS/PmsModule.cs` — khối «MOD-07 · F-07-01…07 Khai báo lưu trú (Declaration; module #37)»: `AddRoutedRepository` hai repository mới, `AddRoleService<IDeclarationService, DeclarationService>`, `AddSingleton<IDeclarationFileStore, DeclarationTempFileStore>`, hai `INightAuditCheck` (NA-05, NA-31).
- `BE/Modules/App.Modules.PMS/Persistence/IPmsDbContext.cs` — `DbSet<StayDeclarationHistory>`, `DbSet<StayDeclarationExport>`.
- `BE/Modules/App.Modules.PMS/Persistence/{IStayDeclarationRepository,StayDeclarationRepository}.cs` + `Configurations/StayDeclarationConfiguration.cs` (tạo ở #11, nay #37 sở hữu): thêm hàm, `partial`, thêm năm chỉ mục EF theo DDL.
- `scripts/sql/README.md` — một dòng sso-108.
- (2026-12-13) `FE/src/app/features/main/main.routes.ts` — route cũ của Declaration thành route chuyển hướng (`declarationRedirectUrl`); `FE/src/styles.scss` — khối kiểu in `.pms-print-root` / `body.pms-printing` ở cuối tệp; `features/sample/sample.routes.ts` — bỏ dòng mẫu declaration.
- Dùng lại KHÔNG sửa: `CommandRequestGuard`, `ConcurrentWriteConflict`, `DeclarationSettingDefaults / Values` (#36), `ReservationNightAuditText` (#28), `ITimeSystemView` (VW-01), `HotelReferenceTables` (đã có hai bảng mới).

## Việc còn mở

- 2026-12-25: «khách đã gỡ trước khi nhận phòng» nhận biết bằng SUY LUẬN từ bốn mốc giờ (#31) vì dòng khách trong phòng không có cột đánh dấu; đổi cách module Đặt phòng ghi giờ vào / rời của khách (gỡ khách, Check-in đóng dấu) thì phải xem lại `DeclarationRules.LeftBeforeArrival` và `DeclarationRemovedBeforeArrivalTests`.
- Chạy `sso-108` trên CSDL SSO rồi cấp quyền (dev); bảng `StayDeclarationHistory`, `StayDeclarationExport` phải có trong CSDL PMS (DDL `_architecture/sql-table/`) + xuất lại baseline.
- `decisions.md` #8, #9, #11, #13 chờ chốt. Backlog: nối EV-*, F-07-06, GATE-11 / VW-15, tác vụ nền xoá file. Màn gộp chờ dev xem thật (backlog «Đợt gộp màn»).
