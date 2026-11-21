# App.Tests.PMS — gate kiến trúc + test hạ tầng

Chạy (ở thư mục repo phần mềm): `dotnet test BE/Tests/App.Tests.PMS/App.Tests.PMS.csproj` (host `App.Api.PMS` đang chạy khoá DLL Debug ⇒ thêm `-c Release`). Gate quét mã nguồn nên module sinh sau bị canh tự động (module mới tự vào qua thư mục `Modules/App.Modules.*` và `ProjectComposition.ControllerAssemblies`).

## Hiện có (thêm 2026-11-21 cùng module đầu tiên — GuestClass)
Gate KIẾN TRÚC chuẩn — mỗi lớp là lớp con mỏng của lớp nền ở lõi (`PTCore.Tests/Architecture/*RulesBase`), đường dẫn quét lấy từ `RepoPaths`:
- `Architecture/AppModuleLayoutRulesTests` — bố cục module (README · `*Module.cs` · `Domain` + `Persistence` đi đôi).
- `Architecture/AppSchemaRulesTests` — bảng nghiệp vụ ở lược đồ `dbo`, khai tường minh; ĐÒI quét ra ≥ 1 bảng (chống xanh giả).
- `Architecture/AppNamespaceRulesTests` — namespace = tên project + thư mục (R72), gồm module · host · test.
- `Architecture/AppNullableRulesTests` — không `#nullable disable`, không tắt `<Nullable>`, cảnh báo nullable là lỗi build (R71).
- `Architecture/AppOneTypePerFileRulesTests` — một kiểu cấp cao một tệp trong `Application/` + `Controllers/`, DTO/Command không ở `Controllers/` (R80).
- `Architecture/AppLogObjectIdRulesTests` — `AddLogAsync` ghi đúng Id đối tượng (R69); dịch vụ CON ghi theo CHA thì khai `Allow` ở đây kèm lý do (wiring #5 mục 3).
- `Architecture/AppLogContentRulesTests` — mẫu `ILogger` tĩnh, không tên trường bí mật (R70). Sàn `MinCalls` = 1 (hiện 2 lời gọi ở `GuestClassService`); nâng khi thêm lời gọi.
- `Architecture/CategorySqlMappingCoverageTests` — mọi entity `[CategorySql]` có cặp Mapster → DTO, map được danh sách; enum → enum theo tên.
- `Architecture/CatalogMutationCacheContractTests` — Create/Edit/Delete của dịch vụ danh mục (dò tự động theo `[CategorySql]`) gọi `ICategoryCacheService.ExecuteAsync(ECacheAction.…)` (R51).
- `Modules/GuestClass/GuestClassControllersPermissionTests` — bảng quyền R67 của `GuestClassController` (Index ×4 · Edit ×2 · Delete ×1). Module mới: thêm tệp `Modules/{Module}/{Module}ControllersPermissionTests.cs` cùng khuôn.
- `Modules/MeasureUnit/MeasureUnitControllersPermissionTests` (thêm cùng module #2 — MeasureUnit, 2026-11-21) — bảng quyền R67 của `MeasureUnitController` (Index ×4 · Edit ×2 · Delete ×1; không Export / Import / BatchDelete). Các gate dùng chung ở trên quét CẢ module mới (không khai thêm gì; `AppLogObjectIdRulesTests` không cần dòng `Allow` vì `UnitService` chỉ ghi nhật ký theo Id của chính bản ghi).
- `RepoPaths` — đường dẫn gốc cho các gate quét mã (dùng chung).

Lõi (`PTCore.Tests`) còn chạy `MultiAppGateRulesTests` canh MỌI phần mềm của dự án: phải có dự án test này, hai gate bố cục / lược đồ và `Mappings` hai đối số.

## Chưa có (lõi CHƯA có lớp nền / mẫu cho phần mềm vệ tinh — xem `_contracts/modules/GuestClass/_session/backlog.md`)
`ControllerAuthCoverageTests` · `PermissionControllerNameTests` · `ProjectModulesOperationalRoleRulesTests` · `AppApiRulesTests` · `AppStartupPipelineRulesTests` · `AppApiCompositionTests` · `AppMethodDocRulesTests` ·
`CommandMaxLengthVsDbTests` · `QueryListBinderRulesTests` · `ImplicitRequiredBindingTests` · `SqlTableSourceTests` · `AppSearchPredicateRulesTests` · `AppHandWrittenPagingOrderingTests` · `ActivityLogRulesTests` (L1/L8 — gốc quét của lõi chỉ biết BDS).
Chỉ thêm khi lõi có lớp nền / mẫu thật — KHÔNG tự chép từ nơi khác.
