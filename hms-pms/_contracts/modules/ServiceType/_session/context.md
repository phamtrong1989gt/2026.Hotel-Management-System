---
module: ServiceType
project: PMS          # App.Modules.PMS
feModule: main        # features/main/service-type
# scope = glob (từ gốc 1.DzonAI) của DẤU VÂN TAY fp — chuẩn §4. Luôn loại: _session/**, logs/**, bin/**, obj/**, node_modules/**. Dòng bắt đầu `!` = glob LOẠI TRỪ (vd tệp tên ghép của module khác lọt vào `*{M}*`)
# `module-session-tool init` sinh scope tự động; đã SỬA TAY: dòng test (Modules/ServiceType, không phải Modules/PMS) + hai tệp repository `Service` mà module này THÊM một hàm đọc (IServiceRepository / ServiceRepository).
scope:
  - _contracts/modules/ServiceType/**
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*ServiceType*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/IServiceRepository.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/ServiceRepository.cs
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/ServiceType/**
  - src/Apps/PMS/BE/App.Api.PMS/Export/ServiceType/**
  - src/Apps/PMS/FE/src/app/features/main/service-type/**
  - src/Apps/PMS/FE/scripts/tests/service-type*
  - src/Apps/PMS/scripts/sql/*service-type*
---

# Context — ServiceType

## Ý nghĩa module

Loại dịch vụ và loại thanh toán của MỘT khách sạn (Phòng, Minibar, Thanh toán tiền, Đặt cọc, Hoàn tiền…) — MOD-02 · F-02-09, module #13, danh mục THEO KHÁCH SẠN (`HotelId` từ vai trò — A-83; H1 / A-84). Loại quyết định Bản chất (Doanh thu / Thanh toán), Gắn phòng (có bắt buộc gắn phòng không) và, với loại Thanh toán, Loại thanh toán (Thanh toán · Đặt cọc · Hoàn tiền · Ghi công nợ đối tác); ba thuộc tính đó KHOÁ khi `Service.ServiceTypeId` đã có dịch vụ (kể cả đã ngừng) — máy chủ chặn cả khi gọi thẳng API. Chặn Ngừng sử dụng khi còn dịch vụ ĐANG Sử dụng; chặn xoá khi còn tham chiếu. Có Xuất / Nhập Excel + ô chọn dòng + hàng loạt (dev chốt 2026-11-22). Màn RIÊNG trong menu (route `service-type`), chưa có khung phải «Dịch vụ của loại» (F-02-10 / #15). Tên module = entity = controller = `ServiceType`. Nguồn: PRD.md §0 + §12, F-02-09, prep-prompt.md.

## Đã sinh và đã vibe

| Lớp | Sinh bởi bộ sinh | Thêm bằng vibe |
|---|---|---|
| Spec | PRD.md + module / model / api / screens.yaml (spec-prep → analyst, 2026-11-22); `flow.md` không có (tuỳ chọn) | — |
| BE | 2026-11-22 (agent dev-backend, Bước 3b): 20 tệp mới trong `App.Modules.PMS` — `Domain/ServiceType.cs` (+ hai enum `EServiceTypeNature` / `EServiceTypePaymentKind`, `[CategoryEnum]`) · `Persistence/{IServiceTypeRepository,ServiceTypeRepository,Configurations/ServiceTypeConfiguration}.cs` (repository kế thừa `HotelScopedRepository<,>`) · `Application/{IServiceTypeService,ServiceTypeService (+ .Read / .Write / .Batch),ServiceTypeRules}.cs` · `Command/` ×4 · `DTO/` ×4 · `Import/ServiceTypeImportService.cs` · `Controllers/ServiceTypeController.cs` (14 endpoint) · `App.Api.PMS/Export/ServiceType/export.json` (8 cột) · script SSO `scripts/sql/2026-11-22_sso-068_service-type.sql` (Index · Detail · Edit · Delete · Export) | — |
| FE | `/fe-developer` 2026-11-22: `features/main/service-type` (service-type.model · service · service-type-payload.util · component · edit/service-type-edit.component · i18n vi + en 51 khoá lá) · route `service-type` · test node `service-type-payload.util.test.mjs` (12 ca) · M1 danh sách 8 cột chuẩn đầy đủ (KHÔNG chia đôi), M2 hộp `dialog-lg` 6 ô 2 nhóm 2 ô phụ thuộc 3 ô khoá khi sửa, M3 / M4 / M6, M5 hộp Nhập của lõi; sửa vòng hai + ba. | — |
| Test | 9 tệp trong `Tests/App.Tests.PMS/Modules/ServiceType/`: bảng quyền R67 + 8 tệp test hành vi nhắm đích / giàn thử (nhập Excel qua H1 + ô enum số · cô lập hai khách sạn · trùng theo khách sạn · KEY_ATTRIBUTE_LOCKED · kiểm chéo Nature ↔ PaymentKind · HAS_ACTIVE_CHILD · hàng loạt BatchDelete / Activate / Deactivate (IN_USE · thiếu xác nhận · id khách sạn khác) · SearchPaged kẹp cỡ trang · Xuất Excel hai chế độ · ràng buộc JSON Newtonsoft) — 26 ca (lệnh `dotnet test -c Release --filter Modules.ServiceType` 2026-11-22); `App.Tests.PMS` 604 / 604 | — |

## Điểm nối dùng chung đã sửa

BE (qua khoá `tab-lock`): `PmsModule.cs` (+ `AddRoutedRepository<IServiceTypeRepository, …>`, `AddRoleService<IServiceTypeService, …>`, `AddKeyedScoped<IImportService, ServiceTypeImportService>("ServiceType")`; KHÔNG cache danh mục), `Persistence/IPmsDbContext.cs` (+ `DbSet ServiceTypes`), `Application/PmsMappingProfile.cs` (+ khối ServiceType: DTO, Min DTO, hai lệnh với `.Map(… .Value)` tường minh), `Persistence/IServiceRepository.cs` + `Persistence/ServiceRepository.cs` (THÊM một hàm đọc `CountByServiceTypeAsync` — tổng + đang Sử dụng theo loại, MỘT GROUP BY; không đổi thành viên khác), `README.md` ×2 (module + test). `PmsCategoryRegistry.cs` KHÔNG sửa (registry tự dò enum có `[CategoryEnum]`: `categoryData.ServiceTypeNatures` / `ServiceTypePaymentKinds`, đã đo bằng `EnumDiscovery`). FE: chưa.

## Việc còn mở

- Dev chạy tay: script SSO `2026-11-22_sso-068_service-type.sql` (`@DryRun = 1` rồi 0, đặt `@ConfirmDb`; sau đó cấp quyền Index · Edit · Delete · Export ở màn Vai trò); bảng `dbo.ServiceType` (DDL `sql-table/ServiceType.sql`) + `gen-baseline.ps1` / baseline R79 (chưa có ở PMS); bảng `dbo.Service` (MOD-02 F10) TRƯỚC khi bật Xoá / Ngừng sử dụng / đổi thuộc tính khoá; mẫu `export.xlsx` (tuỳ chọn).
- FE (Bước 4): `features/main/service-type` — bản cơ bản theo `ux/kinds`, nợ UI/UX hoãn → `ui-debt.md` (Bước 5); FE phải xử lý ba mã `HOTEL_ACCESS_DENIED` / `HOTEL_NOT_ASSIGNED` / `HOTEL_RESOLVE_FAILED` (README PMS «Việc FE khi có module có phạm vi»).
- Backlog / điểm mở: `decisions.md` (#1…#12), `backlog.md`.
