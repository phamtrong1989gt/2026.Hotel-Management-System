---
module: GuestClass
project: PMS          # App.Modules.PMS
feModule: main        # features/main/guest-class
scope:
  - _contracts/modules/GuestClass/**
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*GuestClass*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*Customer*
  - src/Apps/PMS/FE/src/app/features/main/guest-class/**
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/GuestClass/**
  - src/Apps/PMS/scripts/sql/*guest-class*
---

# Context — GuestClass

## Ý nghĩa module

Danh mục THEO KHÁCH SẠN (A-97, 2026-11-26 — thay danh mục dùng chung) phân hạng khách (ví dụ Thường, VIP, VVIP) cho Quản trị viên: `IHotelScoped`, `HotelId` từ vai trò, không cache danh mục. Chỉ là nhãn CRM, không ảnh hưởng giá; hạng bật cờ Nổi bật để MOD-06 hiện banner. Điểm đặc thù: xoá và ngừng sử dụng phải đếm tham chiếu `Customer.GuestClassId` trong khách sạn đang mở (DC-12); module Khách hàng nạp ô chọn qua `Customer/SearchGuestClasses`. Nguồn: PRD.md §0 + §12, F-01-02.

## Đã sinh và đã vibe

| Lớp | Sinh bởi bộ sinh | Thêm bằng vibe |
|---|---|---|
| Spec | PRD.md v1 (`/spec-prep`) + module / model / api / screens.yaml (`/analyst`), 2026-11-21 — `flow.md` không có (tuỳ chọn) | — |
| BE | `/developer` 2026-11-21 (vào `App.Modules.PMS`, S1): `Domain/GuestClass.cs` · `Domain/Customer.cs` (chỉ model + enum `ESex` / `EIdentificationType`) · `Persistence/{GuestClass,Customer}Repository` + `I…` + `Configurations/{GuestClass,Customer}Configuration` · `Application/GuestClassService` + `IGuestClassService` · `Application/Command/{Create,Edit}GuestClassCommand` + `GuestClassSearchPagedCommand` + `GuestClassCountCommand` · `Application/DTO/{GuestClass,MinGuestClass,GuestClassReferenceCount}DTO` · `Controllers/GuestClassController` (7 endpoint) | — |
| SQL | `scripts/sql/2026-11-21_sso-058_guest-class.sql` — đăng ký SSO (GuestClass · Index / Detail / Edit / Delete), `@DryRun = 1`, dev chạy tay | — |
| FE | `/fe-developer` 2026-11-21 (`features/main/guest-class`): `guest-class.model.ts` · `guest-class.service.ts` (+ `count` · `countReferences`) · `guest-class.component.{ts,html}` (M1 danh sách, hàng chip BOOL) · `edit/guest-class-edit.component.{ts,html}` (M2 + M3 xoá + M4 ngừng sử dụng) · `i18n/{vi,en}.json` (khoá gốc `guest-class`) | — |
| A-97 | `/vibe` 2026-11-26 | Spec 5 tệp theo F-01-02 mới; BE entity / repository / chỉ mục / dịch vụ theo khách sạn, bỏ cache; Customer: `SearchGuestClasses`, tên hạng theo khách sạn đang xem, kiểm cùng khách sạn khi lưu; FE tải lại khi làm mới tài khoản / quyền, Customer bỏ `categoryData.guestClasses` (nạp qua `createGuestClassLoader`); test `GuestClassHotelScopeTests`, `CustomerGuestClassScopeTests` |
| Test | GATE KIẾN TRÚC chuẩn (2026-11-21, wiring #5): `Modules/GuestClass/GuestClassControllersPermissionTests` (R67) + 7 gate dùng chung ở `Architecture/` (xem "Điểm nối dùng chung"). KHÔNG có test HÀNH VI (dự án chốt "viết mã trước, kiểm thử sau" — D-32 / S11) | — |

## Điểm nối dùng chung đã sửa

NGOÀI `scope` (dùng chung với các module sau — sửa ở đây làm đổi `fp` của mọi module PMS nên không đưa vào scope). Đường dẫn tính từ `hms-pms/BE/Modules/App.Modules.PMS/`:

- `PmsModule.cs` — thêm `using` + 5 dòng đăng ký: `AddScoped<IModuleCategoryRegistry, PmsCategoryRegistry>`; `AddRoutedRepository<IGuestClassRepository, GuestClassRepository>`; `AddRoleService<IGuestClassService, GuestClassService>`; `AddOperationalCategoryCache<GuestClass>` (+ hàm private cùng tên); `AddRoutedRepository<ICustomerRepository, CustomerRepository>`.
- `Persistence/IPmsDbContext.cs` — thêm `using` + `DbSet<GuestClass> GuestClasses` + `DbSet<Customer> Customers` (default impl `=> Set<T>()`).
- `Application/PmsMappingProfile.cs` — TẠO MỚI (Mapster `IRegister` của cả project PMS): khối GuestClass (4 cặp: `GuestClass→GuestClassDTO` · `GuestClass→MinGuestClassDTO` · `CreateGuestClassCommand→GuestClass` · `EditGuestClassCommand→GuestClass`). Module sau THÊM khối vào cùng tệp.
- `Application/PmsCategoryRegistry.cs` — TẠO MỚI (1 registry / project, tự dò `[CategorySql]` trong namespace `Domain`).
- `README.md` — bảng "Hiện có gì" + dòng mở đầu.
- `BE/Tests/App.Tests.PMS/Architecture/` — TẠO MỚI 7 lớp gate dùng chung (lớp con mỏng của `PTCore.Tests/Architecture/*RulesBase`): `AppNamespaceRulesTests` · `AppNullableRulesTests` · `AppOneTypePerFileRulesTests` · `AppLogObjectIdRulesTests` (MinCalls 2; Allow rỗng — dịch vụ con ghi theo cha thêm dòng ở đây) · `AppLogContentRulesTests` (MinCalls 1) · `CategorySqlMappingCoverageTests` · `CatalogMutationCacheContractTests` (dò tự động `[CategorySql]`); SỬA `AppSchemaRulesTests` (thêm `mappings.Should().NotBeEmpty`); SỬA `App.Tests.PMS/README.md` (mục "Hiện có" / "Chưa có"). Module sau: tăng sàn `MinCalls` khi thêm lời gọi, thêm `Modules/{Module}/{Module}ControllersPermissionTests.cs`.
- FE (đường dẫn tính từ `hms-pms/FE/`): `src/app/features/main/main.routes.ts` — thêm khối `// ── module 01 GuestClass ── … // ── hết module 01 ──` (route `guest-class`, lazy `GuestClassComponent`); tệp dùng chung của mọi module `main` nên KHÔNG đưa vào scope.
- A-97 (2026-11-26): `PmsModule.cs` BỎ `AddOperationalCategoryCache<GuestClass>`; `PmsCategoryRegistry.cs` / `IPmsDbContext.cs` / `PmsMappingProfile.cs` / `README.md` sửa chú thích; `Persistence/HotelReferenceTables.cs` thêm `GuestClass`; chú thích ca `CatalogMutationCacheContractTests` giữ nguyên; `PmsModule.cs` đưa hai khối chú thích hàm phụ về đúng hàm (review A-97 F10).
- KHÔNG sửa: `App.Api.PMS/Composition/*`, `Persistence/OperationalContext.cs` (khung đã nối sẵn: `typeof(PmsModule).Assembly` đã ở `projectMappers` + `ControllerAssemblies`; `IPmsDbContext` đã ở `OperationalContext`), `Persistence/PmsDepartmentUsage.cs` (GuestClass không có cột `DepartmentId`), `.csproj`, `.slnx`.

## Việc còn mở

- Dev chạy script SSO `2026-11-21_sso-058_guest-class.sql` (đặt `@ConfirmDb`, duyệt `@DryRun = 1` rồi 0) — r84 RA3 đã xanh về MÃ NGUỒN; phía SSO chỉ có hiệu lực sau khi chạy thật.
- Bảng `dbo.GuestClass` (bản theo khách sạn: `HotelId`, không dữ liệu khởi tạo — A-97) + `dbo.Customer` do dev chạy tay; CSDL đã có bảng dùng chung cũ thì cần script chuyển dữ liệu chung (chưa viết). `Customer` của MOD-03 phải có trước khi bật Xoá / Ngừng sử dụng — PRD 9.11.
- 5 quyết định nghiệp vụ chờ chốt — `decisions.md` (#5, #6, #17, #20, #25); #7, #8 đã đóng theo A-97.
- 5 GAP khung đã làm phương án gần nhất — `decisions.md` (#1, #2, #4, #9; #3 theo luật C30); #2 (cỡ trang) nay đã làm ở tầng mã — xem `decisions.md` #12.
- FE đã sinh (2026-11-21): chờ `/fe-review`, coder tự build / AOT (agent không build), xem bằng mắt hộp M2 / M3 / M4 + hàng chip + cỡ trang 50; 3 điểm ở `decisions.md` (#21…#26).
- Test HÀNH VI: đã có phạm vi khách sạn (A-97: `GuestClassHotelScopeTests`, `CustomerGuestClassScopeTests`); phần còn lại theo D-32 / S11 (viết mã trước, kiểm thử sau). Gate kiến trúc chuẩn ĐÃ thêm; còn thiếu các gate mà lõi chưa có lớp nền / mẫu cho phần mềm vệ tinh (`ControllerAuthCoverage`, `AppMethodDoc`, `CommandMaxLengthVsDb`, `AppApiRules`… — danh sách ở `App.Tests.PMS/README.md` mục "Chưa có").
