---
module: Service
project: PMS          # App.Modules.PMS
feModule: main        # features/main/service
# scope = glob (từ gốc 1.DzonAI) của DẤU VÂN TAY fp — chuẩn §4. Luôn loại: _session/**, logs/**, bin/**, obj/**, node_modules/**. Dòng bắt đầu `!` = glob LOẠI TRỪ (vd tệp tên ghép của module khác lọt vào `*{M}*`)
# (Khối dưới chỉ là MẪU: `module-session-tool init` GHI ĐÈ bằng scope sinh từ tên module + mọi entity trong model.yaml. Tệp dùng chung / DTO tên riêng thêm tay; kiểm: `scope-gaps`.)
scope:
  - _contracts/modules/Service/**
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/Service*.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/IService*.cs
  - !src/Apps/PMS/BE/Modules/App.Modules.PMS/**/ServiceType*
  - !src/Apps/PMS/BE/Modules/App.Modules.PMS/**/IServiceType*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/CreateServiceCommand.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/EditServiceCommand.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/ProductsService*.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/IProductsService*.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/TimeSystem*.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/ITimeSystem*.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/Transaction.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/TransactionConfiguration.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/TransactionRepository.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/ITransactionRepository.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/PartnerReceipt*.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/IPartnerReceiptRepository.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/HotelContextExtensions.cs
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/Service/**
  - !src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/Service/HotelServiceBindingTests.cs
  - src/Apps/PMS/BE/App.Api.PMS/Export/Service/**
  - src/Apps/PMS/FE/src/app/features/main/service/**
  - src/Apps/PMS/FE/scripts/tests/service-payload*
  - src/Apps/PMS/FE/scripts/tests/service-wiring*
  - src/Apps/PMS/scripts/sql/*sso-072*
---

# Context — Service

## Ý nghĩa module

Danh mục dịch vụ CỤ THỂ của MỘT khách sạn cho Quản trị viên: dịch vụ khách dùng (Revenue: giá niêm yết, thuế suất tự do 0–100, phí dịch vụ, cờ hành vi) và phương thức thanh toán (Payment). Đổi giá / thuế / phí là hành động nhạy cảm riêng (quyền `ChangePricing`, cả đơn lẫn hàng loạt «nhập một giá trị»); ngừng / xoá chặn khi đang gán cấu hình (module HotelServiceBinding) và xoá chặn khi còn giao dịch / phiếu thu (DC-12). Màn riêng route `service`.

## Đã sinh và đã vibe

| Lớp | Sinh bởi bộ sinh | Thêm bằng vibe |
|---|---|---|
| Spec | PRD.md + module / model / api / screens.yaml + prep-prompt.md (dev chốt 2026-11-22), 2026-11-22 (22 action, 1 màn danh sách + 2 hộp form + 5 hộp xác nhận; hộp M2 UI/UX HOÃN — `ui-debt.md`) | — |
| BE | `/developer` 2026-11-22 vào `App.Modules.PMS`: `ServiceService` (5 tệp partial) + `ServiceImportService` + `ServiceController` (22 endpoint) + model / EF / repository `ProductsService` · `TimeSystem` · `Transaction` · `PartnerReceipt` (chỉ để đếm / đọc) + chuyển `Service` sang `IHotelScoped`; module anh em `HotelServiceBinding` (5 endpoint) sinh cùng lượt | — |
| FE | `pt-dev` PHASES fe 2026-11-22: `features/main/service` (13 tệp: model · service · `service-payload.util` · lưới + hàng loạt + Excel · hộp M2 `dialog-lg` (từ 2026-12-09; trước đó xl) · hộp Đổi giá · hộp «Đổi thuế / phí hàng loạt») + route `service` ở `main.routes.ts` + i18n vi = en 128 khoá lá; 28 + 22 ca node (`service-payload.util` · `service-wiring`); thuế / phí hiện vi-VN «10,5»; hộp M2 bản CƠ BẢN (UI/UX hoãn — `ui-debt.md`) | — |
| Test | `Modules/Service` (85 ca ở `Modules/Service` — đếm bằng `--filter "FullyQualifiedName~Modules.Service."` CÓ DẤU CHẤM, vì `Modules.Service` khớp cả `ServiceType`; toàn bộ `App.Tests.PMS` 749/749); hành vi nhắm đích: cô lập hai khách sạn · trùng Mã / Tên · miền Thuế 0–100 · ô theo Nature · đổi giá · khoá DC-12 · hàng loạt đổi thuế / phí · Nhập Excel qua H1 · gán cấu hình | — |

## Điểm nối dùng chung đã sửa

- `BE/Modules/App.Modules.PMS/PmsModule.cs` — đăng ký 5 repository (HotelServiceBinding · ProductsService · TimeSystem · Transaction · PartnerReceipt) + `IServiceService` / `IHotelServiceBindingService` (`AddRoleService`) + `ServiceImportService` keyed «Service»
- `BE/Modules/App.Modules.PMS/Persistence/IPmsDbContext.cs` — 5 `DbSet` mới (HotelServiceBindings · ProductsServices · TimeSystems · Transactions · PartnerReceipts)
- `BE/Modules/App.Modules.PMS/Application/PmsMappingProfile.cs` — cặp `Service → ServiceDTO`
- `BE/Modules/App.Modules.PMS/Domain/Service.cs` + `Persistence/{IServiceRepository,ServiceRepository}.cs` — **chuyển `Service` sang `IHotelScoped` + `HotelScopedRepository`** (ba hàm đếm cũ giữ chữ ký, nay CHỈ khách sạn của request); thêm `CountByStatusAsync`
- `BE/Tests/App.Tests.PMS/HotelScope/HotelScopeArchitectureTests.cs` — GỠ mục `Service` khỏi danh sách nợ `OutstandingReadOnlyModels` (đúng việc «module chủ sinh thì gỡ»); `Modules/ServiceType/ServiceTypeRequest.cs` + `Modules/Warehouse/WarehouseServiceRig.cs` — thêm đối số `hotel` cho `new ServiceRepository(...)`
- `BE/Modules/App.Modules.PMS/README.md` + `BE/Tests/App.Tests.PMS/README.md` — dòng module + nợ S1…S5
- `FE/src/app/features/main/main.routes.ts` — khối «module 15» (route `service` · `hotel-service-binding`)
- `BE/Modules/App.Modules.PMS/Persistence/HotelScope/HotelScopedDbContext.cs` — MỘT dòng ở `TranslateAsync` (bỏ qua entity KHÔNG có cột `Id` khi dịch lỗi đồng thời; entity khoá tổ hợp `HotelServiceBinding` làm lộ lỗi) — hạ tầng H1 NGOÀI module, `pt-rev` đánh giá an toàn; **đã chốt 2026-12-03 theo mã (A-143)** (decisions #21) — test trực tiếp `BE/Tests/App.Tests.PMS/HotelScope/HotelScopedDbContextCompositeKeyTests.cs`
- `scripts/sql/2026-11-22_sso-072_service.sql` — đăng ký SSO (menu «Dịch vụ» + «Gán dịch vụ cấu hình», hai controller); dev tự chạy

## Việc còn mở

- **XEM BẰNG MẮT:** hộp M2 (hai bản chất) + hộp Đổi giá đã chụp màn thật 2026-12-09 (ui-snap); còn hộp đổi thuế / phí hàng loạt + màn Gán; sắp theo cột Thuế / Phí gửi `sortby=taxRate`.
- Dev chạy tay: script SSO `2026-11-22_sso-072_service.sql` (DryRun trước); bảng vật lý `dbo.Service` · `dbo.HotelServiceBinding` · `dbo.ProductsService` · `dbo.TimeSystem` · `dbo.Transaction` · `dbo.PartnerReceipt` theo DDL (**`CK_Service_TaxRate` đã đổi 0–100**).
- Nợ S1 (MeasureUnit đếm `Service.UnitId` liên khách sạn) ĐÃ ĐÓNG 2026-11-26: đơn vị tính theo khách sạn (A-97; decisions #23).
- Chờ dev: duyệt `detailExport: enabled false`; Q-75 (một đơn vị nhiều khách sạn).
