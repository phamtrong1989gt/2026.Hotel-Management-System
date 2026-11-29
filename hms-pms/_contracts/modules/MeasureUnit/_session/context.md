---
module: MeasureUnit
project: PMS          # App.Modules.PMS
feModule: main        # features/main/measure-unit
# scope = glob (từ gốc 1.DzonAI) của DẤU VÂN TAY fp — chuẩn §4. Luôn loại: _session/**, logs/**, bin/**, obj/**, node_modules/**. Dòng bắt đầu `!` = glob LOẠI TRỪ (vd tệp tên ghép của module khác lọt vào `*{M}*`)
# Sửa tay sau `init` (2026-11-21): (1) test của module ở Modules/MeasureUnit (như GuestClass), không Modules/PMS; (2) thêm tệp model + EF + repository của Product / Service (bảng chi-doc B2 do module này tạo — tên tệp CHÍNH XÁC, không glob rộng `*Service*`); (3) loại `*UnitOfWork*` khỏi glob `*Unit*`.
scope:
  - _contracts/modules/MeasureUnit/**
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*MeasureUnit*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*Unit*
  - !src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*UnitOfWork*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/Product.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/ProductConfiguration.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/ProductRepository.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/IProductRepository.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/Service.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/ServiceConfiguration.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/ServiceRepository.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/IServiceRepository.cs
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/MeasureUnit/**
  - src/Apps/PMS/BE/App.Api.PMS/Export/MeasureUnit/**
  - src/Apps/PMS/FE/src/app/features/main/measure-unit/**
  - src/Apps/PMS/FE/src/app/features/shared/unit-options.util.ts
  - src/Apps/PMS/FE/scripts/tests/measure-unit-wiring.test.mjs
  - src/Apps/PMS/FE/scripts/tests/unit-options.util.test.mjs
  - src/Apps/PMS/scripts/sql/*measure-unit*
---

# Context — MeasureUnit

## Ý nghĩa module

Danh mục đơn vị đo (Cái, Chai, Lon, Đêm, Giờ, Phần…) THEO KHÁCH SẠN (A-97, 2026-11-26; `IHotelScoped`, `HotelId` từ vai trò — A-83); `Service.UnitId` và `Product.UnitId` của CÙNG khách sạn tham chiếu theo `Id`. Điểm đặc thù: xoá / ngừng sử dụng / đổi tên phải đếm tham chiếu trong khách sạn trên HAI bảng (`Service`, `Product`; DC-12), và máy chủ ép xác nhận đổi tên qua `ConfirmUnitRename` kể cả gọi thẳng API (R-01-03-12). Module dùng nạp ô chọn qua `SearchUnits` và kiểm cùng khách sạn ở mọi đường ghi. Tên module / controller = `MeasureUnit`, entity gốc `Unit` (D-02). Nguồn: PRD.md §0 + §12, F-01-03.

## Đã sinh và đã vibe

| Lớp | Sinh bởi bộ sinh | Thêm bằng vibe |
|---|---|---|
| Spec | PRD.md v1 (`/spec-prep`) + module / model / api / screens.yaml (`/analyst`), 2026-11-21 — `flow.md` không có (tuỳ chọn) | — |
| BE | `/developer` 2026-11-21 (RUN gen-module): `Domain/{Unit,Product,Service}.cs` · `Persistence/{IUnitRepository,UnitRepository,IProductRepository,ProductRepository,IServiceRepository,ServiceRepository}.cs` + `Configurations/{Unit,Product,Service}Configuration.cs` · `Application/{IUnitService,UnitService}.cs` + `Command/{CreateUnit,EditUnit,UnitSearchPaged,UnitCount}Command.cs` + `DTO/{UnitDTO,MinUnitDTO,UnitReferenceCountDTO}.cs` · `Controllers/MeasureUnitController.cs` (7 endpoint; `Product`, `Service` chỉ model + EF + repository — B2). Chưa có FE | — |
| FE | `/fe-developer` 2026-11-21 (RUN gen-module, `features/main/measure-unit`): `measure-unit.model.ts` (UnitDTO · UnitCommand · UnitReferenceCountDTO · `isUnitRenamed`) · `measure-unit.service.ts` (+ `count` · `countReferences`) · `measure-unit.component.{ts,html}` (M1 danh sách, hàng chip BOOL, cỡ trang 50 qua `defaultPageSize`) · `edit/measure-unit-edit.component.{ts,html}` (M2 + M3 xoá qua `beforeDelete` + M4 ngừng sử dụng + M5 đổi tên) · `i18n/{vi,en}.json` (khoá gốc `measure-unit`) | — |
| Test | /vibe 2026-11-26: `Modules/MeasureUnit/MeasureUnitHotelScopeTests` (+ rig / request), `Modules/{Product,Service}/*UnitHotelTests`, node `measure-unit-wiring` + `unit-options.util`. Trước đó KHÔNG test hành vi (D-32 / S11). Có gate đặc thù `Modules/MeasureUnit/MeasureUnitControllersPermissionTests` (bảng quyền R67); gate kiến trúc dùng chung ở `App.Tests.PMS/Architecture/` đã có từ module #1 và quét cả module này (không khai thêm) | — |
| SQL | `scripts/sql/2026-11-21_sso-059_measure-unit.sql` (đăng ký quyền SSO MeasureUnit/Index · Detail · Edit · Delete; `@DryRun = 1`, `@ConfirmDb` rỗng — dev chạy tay) | — |

## Điểm nối dùng chung đã sửa

Sinh BE 2026-11-21 (đều qua khoá `tab-lock`): `PmsModule.cs` (+ `AddRoutedRepository` Unit / Product / Service, `AddRoleService<IUnitService, UnitService>`, `AddOperationalCategoryCache<Unit>`), `Persistence/IPmsDbContext.cs` (+ `DbSet<Unit> Units`, `DbSet<Product> Products`, `DbSet<Service> Services`), `Application/PmsMappingProfile.cs` (+ khối Unit: `Unit → UnitDTO / MinUnitDTO`, `CreateUnitCommand → Unit`, `EditUnitCommand → Unit`), `Application/PmsCategoryRegistry.cs` (chỉ sửa chú thích — registry tự dò `[CategorySql]`), `README.md` của module, `BE/Tests/App.Tests.PMS/README.md`. FE (2026-11-21, qua khoá `tab-lock`): `FE/src/app/features/main/main.routes.ts` — thêm khối `// ── module 02 MeasureUnit ── … // ── hết module 02 ──` (route `measure-unit`, lazy `MeasureUnitComponent`; tệp dùng chung của mọi module `main` nên KHÔNG đưa vào scope). `Architecture/AppLogObjectIdRulesTests` (sàn `MinCalls` = 2, hiện có 6 lời gọi `AddLogAsync` ở hai dịch vụ) KHÔNG đổi — không có dịch vụ con ghi theo cha nên không cần dòng `Allow`.

## Việc còn mở

- 2026-11-26 /vibe A-97: spec + BE + FE + test đã chuyển theo khách sạn; chờ review độc lập + script chuyển dữ liệu (backlog).
- Bước kế (trước A-97): `/review` (BE) theo gen-module Bước 4b, rồi `/fe-review` (FE đã sinh 2026-11-21; coder tự build / AOT, xem bằng mắt hộp M2 / M3 / M4 / M5 + hàng chip + cỡ trang 50 + độ rộng cột Mã).
- Dev chạy tay: script đăng ký quyền SSO `2026-11-21_sso-059_measure-unit.sql` (r84 RA3 đã PASS khi có script; `@DryRun = 1` rồi 0, đặt `@ConfirmDb`), bảng `dbo.Unit` có `HotelId` (A-97 — không dòng khởi tạo), bảng `dbo.Service` / `dbo.Product` (MOD-02) TRƯỚC khi bật Xoá / Ngừng sử dụng / đổi tên (PRD 9.13). Baseline `gen-baseline.ps1` (R79) chưa có ở PMS — không đụng.
- Điểm mở nghiệp vụ và GAP khung: `decisions.md` (#1…#29; FE ở #23…#29).
