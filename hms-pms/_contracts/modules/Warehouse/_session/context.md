---
module: Warehouse
project: PMS          # App.Modules.PMS
feModule: main        # features/main/warehouse
# scope = glob (từ gốc 1.DzonAI) của DẤU VÂN TAY fp — chuẩn §4. Luôn loại: _session/**, logs/**, bin/**, obj/**, node_modules/**. Dòng bắt đầu `!` = glob LOẠI TRỪ (vd tệp tên ghép của module khác lọt vào `*{M}*`)
# `module-session-tool init` sinh scope tự động; đã SỬA TAY: dòng test (Modules/Warehouse, không phải Modules/PMS); BỎ dòng Export (module KHÔNG Xuất Excel); THÊM hai tệp repository `Service` (module này THÊM hàm đọc) và 4 bộ tệp bảng chi-doc (StockCount · StockMovement · StockTransfer · TransactionItem — chỉ model / EF / repository do module này tạo để đếm).
scope:
  - _contracts/modules/Warehouse/**
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*Warehouse*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/IServiceRepository.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/ServiceRepository.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*StockCount*.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*StockMovement*.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*StockTransfer*.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*TransactionItem*.cs
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/Warehouse/**
  - src/Apps/PMS/FE/src/app/features/main/warehouse/**
  - src/Apps/PMS/FE/scripts/tests/warehouse*
  - src/Apps/PMS/scripts/sql/*warehouse*
---

# Context — Warehouse

## Ý nghĩa module

Danh mục kho của MỘT khách sạn (Kho chính, kho quầy bar, kho tầng) cho Quản lý kho — MOD-02 · F-02-16, module #14, danh mục THEO KHÁCH SẠN (`HotelId` từ vai trò — A-83; H1 / A-84). Cột trạng thái là `IsActive` (không `Status`). Kho chính (`Code` `KHO_CHINH`, do K77 của Hotel #7 tạo): khoá Mã, không ngừng sử dụng, không xoá. Kho thường: chặn Ngừng sử dụng khi là kho xuất của dịch vụ đang Sử dụng (nêu ≤ 10 mã), cảnh báo theo số tham chiếu khi ngừng, chặn xoá khi còn tham chiếu ở 5 bảng (Service · TransactionItem · StockMovement · StockCount · StockTransfer — hai cột kho). KHÔNG Xuất / Nhập Excel (dev chốt 2026-11-22); CÓ ô chọn dòng + hàng loạt. Màn RIÊNG route `warehouse`. Tên module = entity = controller = `Warehouse`. Nguồn: PRD.md §0 + §12, F-02-16, prep-prompt.md.

## Đã sinh và đã vibe

| Lớp | Sinh bởi bộ sinh | Thêm bằng vibe |
|---|---|---|
| Spec | PRD.md + module / model / api / screens.yaml + prep-prompt.md, 2026-11-22 (11 action; 1 màn danh sách + 1 hộp form + 3 hộp xác nhận bespoke; KHÔNG flow.md). | — |
| BE | `/developer` 2026-11-22: `WarehouseService` (partial `.cs` / `.Read` / `.Batch` / `.Helpers`) + `IWarehouseService` + `WarehouseController` (11 endpoint) + 4 lệnh + 3 DTO + `WarehouseReferenceCounts` + model / EF / repository 4 bảng chi-doc (`StockCount` · `StockMovement` · `StockTransfer` · `TransactionItem`) + `WarehouseServiceUsage`; script SSO `scripts/sql/2026-11-22_sso-071_warehouse.sql` (r84 PASS) | — |
| FE | `/fe-developer` 2026-11-22: `features/main/warehouse` (model · service · `warehouse-references.util` · màn danh sách · hộp Thêm / Sửa · i18n vi + en 50 khoá lá) + route `warehouse` ở `main.routes.ts`. M1 danh sách chuẩn KHÔNG Excel (ô chọn dòng + hàng loạt, cột Trạng thái icon), M2 hộp 3 ô (Mã · Tên · Trạng thái; ở Kho chính khoá ô Mã + công tắc Trạng thái trước `initFormWithDto`, dải `g-note` đầu hộp, ẩn nút Xoá; câu chặn kho xuất hiện dưới công tắc), M3 / M4 / M6 theo recipe B24 (`createCountConfirm().inDialog({ blockedBy })` / `createGuardedBulkConfirm`); pill «Kho mặc định» bằng cell lõi `cellName(…, { suffixText })`; khoá theo dữ liệu dòng làm tay (GAP #18). Sửa vòng hai sau review FE: chữ chú thích, chính tả «Xóa», nhãn en, ca test Kho chính + so khớp `activeCountOf` lõi | — |
| Test | BE `Modules/Warehouse/` — 26 ca (cô lập hai khách sạn, trùng Mã / Tên, mã dành riêng + Kho chính, USED_BY_ACTIVE_SERVICE + DC-12 năm bảng, hàng loạt, SearchPaged, JSON lệnh Sửa, CRUD) + bảng quyền R67 · FE `scripts/tests/warehouse-references.util.test.mjs` 21 ca + `warehouse-i18n.test.mjs` 6 ca | — |

## Điểm nối dùng chung đã sửa

Đã sửa (2026-11-22, chỉ THÊM): `PmsModule.cs` (đăng ký `IWarehouseService` + 4 repository mới; dòng mô tả module) · `Persistence/IPmsDbContext.cs` (4 `DbSet`) · `Application/PmsMappingProfile.cs` (khối «Warehouse»; sửa MỘT câu chú thích ở khối Hotel) · `Persistence/IServiceRepository.cs` + `ServiceRepository.cs` (`CountByWarehouseAsync(ids, maxCodes)`) · README module PMS + README test. Cũng THÊM vào repository / entity CÓ SẴN của Hotel #7: `IWarehouseRepository` / `WarehouseRepository.CountByIsActiveAsync` (hàng chip) + sửa chữ chú thích của `Domain/Warehouse.cs` (không đổi thành viên). KHÔNG sửa `OperationalContext` / `ProjectComposition` / `PmsDepartmentUsage` (`ApplyConfigurationsFromAssembly` tự nạp cấu hình mới). FE: khối route `warehouse` ở `main.routes.ts` (2026-11-22).

## Việc còn mở

- **Dev chạy tay:** script SSO `scripts/sql/2026-11-22_sso-071_warehouse.sql` (DryRun trước; menu «Kho» thứ tự 16) + cấp quyền cho vai trò. Bốn bảng chi-doc mới (`StockCount` · `StockMovement` · `StockTransfer` · `TransactionItem`) do MOD-12 / MOD-08 tạo bằng script riêng — EF model đã khớp DDL `sql-table/`; bảng phải có trước khi dùng Xoá / Ngừng sử dụng (lệnh đếm tham chiếu truy vấn cả 5 bảng).
- **Điều phối chạy (A-145, 2026-12-03):** gỡ hành động `Warehouse/Detail` cũ trên CSDL SSO dev — khối «Gỡ Detail thừa» cuối `scripts/sql/2026-11-22_sso-071_warehouse.sql` (script nay chỉ khai Index · Edit · Delete).
- **Chờ coder:** xem [decisions.md](decisions.md) (#6 · #12 · #13); điểm khung GAP (#4 · #18 · FE #24–#28).
- **Chưa kiểm bằng mắt:** pill «Kho mặc định», khoá ô Kho chính, câu chặn dưới công tắc, hộp M3 / M4 / M6; chưa chạy SQL Server thật / pipeline MVC thật.
