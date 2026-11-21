# App.Modules.PMS

**NGHIỆP VỤ CỦA PHẦN MỀM PMS** (Property Management System) — khung dựng 2026-11-20 bằng `_bmad/tests/new-project.mjs`; module nghiệp vụ đã sinh: **MOD-01 · F-01-02 Hạng khách** (`GuestClass`, 2026-11-21) · **MOD-01 · F-01-03 Đơn vị tính** (`MeasureUnit`, entity `Unit`, 2026-11-21).
Đây là nơi lập trình viên của phần mềm viết mã; lõi không biết gì về nó. Hồ sơ thiết kế nghiệp vụ nằm ở `doc/` (SRS, do dev chép vào) và `_contracts/` (`/arch-init` dựng khung).

**Cần:** `Identity` · `Category` · `FileStorage` · `Notification` · `AuditLog`.
**Được dùng bởi:** `App.Api.PMS` — **không module lõi nào** được phép tham chiếu tới đây (gate `ModuleDependencyRulesTests`).

## Hiện có gì

| Tệp | Vai trò |
|---|---|
| `PmsModule.cs` | `AddPmsModule()` — `IDepartmentUsageChecker` (hợp đồng bắt buộc của lõi), `PmsCategoryRegistry`, repository + dịch vụ + cache danh mục của từng entity. Mỗi entity mới: thêm repository + dịch vụ ở đây |
| `Persistence/IPmsDbContext.cs` | Lát cắt DbContext — `DbSet` của `GuestClass`, `Customer`, `Unit`, `Product`, `Service`; `OperationalContext` (host) kế thừa nó. Thêm bảng = khai `DbSet` ở đây |
| `Persistence/PmsDepartmentUsage.cs` | Bản cài `IDepartmentUsageChecker` — hiện trả rỗng (chưa có bảng nào tham chiếu đơn vị) |
| `Domain/GuestClass.cs` | Hạng khách — danh mục dùng chung (không `HotelId`), `[CategorySql]` → `categoryData.GuestClasses` |
| `Domain/Customer.cs` | Khách hàng của MOD-03 — CHỈ model chỉ đọc để đếm `GuestClassId` (luật B1–B2; không controller / dịch vụ / DTO); kèm enum `ESex`, `EIdentificationType` |
| `Domain/Unit.cs` | Đơn vị tính — danh mục dùng chung (không `HotelId`), `[CategorySql]` → `categoryData.Units` |
| `Domain/{Product,Service}.cs` | Sản phẩm / Dịch vụ của MOD-02 — CHỈ model chỉ đọc để đếm `UnitId` (luật B1–B2; không controller / dịch vụ / DTO); `Service.cs` kèm enum `EBillType` |
| `Persistence/{GuestClass,Customer,Unit,Product,Service}Repository.cs` (+ `I…`, `Configurations/…`) | Repository gắn route (ca B) + cấu hình EF `dbo.GuestClass`, `dbo.Customer`, `dbo.Unit`, `dbo.Product`, `dbo.Service` |
| `Application/` | `GuestClassService`, `UnitService` (SearchPaged · Count · GetById · Create · Edit · Delete · CountReferences; `UnitService.Edit` ép `ConfirmUnitRename` khi đổi tên đơn vị còn tham chiếu), `Command/`, `DTO/`, `PmsMappingProfile` (Mapster), `PmsCategoryRegistry` |
| `Controllers/GuestClassController.cs` | `api/main/GuestClass` — 7 endpoint, quyền Index / Edit / Delete (không Export / Import / BatchDelete) |
| `Controllers/MeasureUnitController.cs` | `api/main/MeasureUnit` — 7 endpoint, quyền Index / Edit / Delete (không Export / Import / BatchDelete) |

## Quy ước

- Bảng nghiệp vụ ở lược đồ `dbo`, khai tường minh `ToTable("X", "dbo")` (gate `AppSchemaRulesTests`).
- Mọi thay đổi dữ liệu ghi nhật ký (`ILogService`) trước khi lưu; mọi hàm có chú thích XML (làm gì, tham số, trả về, tác dụng phụ).
- Kho tệp CHỈ qua File API.
- Sinh module bằng chuỗi `/arch-init` → thiết kế → `/arch-features` → `/plan-modules` → `/gen-module NN`.
