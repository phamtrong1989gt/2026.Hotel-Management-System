---
module: Product
project: PMS          # App.Modules.PMS
feModule: main        # features/main/product
# scope = glob (từ gốc 1.DzonAI) của DẤU VÂN TAY fp — chuẩn §4. Luôn loại: _session/**, logs/**, bin/**, obj/**, node_modules/**. Dòng bắt đầu `!` = glob LOẠI TRỪ (vd tệp tên ghép của module khác lọt vào `*{M}*`)
# (Khối dưới chỉ là MẪU: `module-session-tool init` GHI ĐÈ bằng scope sinh từ tên module + mọi entity trong model.yaml. Tệp dùng chung / DTO tên riêng thêm tay; kiểm: `scope-gaps`.)
scope:
  - _contracts/modules/Product/**
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*Product*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*StockCountLine*
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/Product/**
  - src/Apps/PMS/BE/App.Api.PMS/Export/Product/**
  - src/Apps/PMS/FE/src/app/features/main/product/**
  - src/Apps/PMS/FE/scripts/tests/product-*.test.mjs
  - src/Apps/PMS/scripts/sql/*product*
---

# Context — Product

## Ý nghĩa module

Hàng hoá bán kèm của MỘT khách sạn (vd bia, nước ngọt trong Minibar): thêm / sửa / xoá, gắn dịch vụ `BillType` 1, đổi giá - giá nhập - cờ theo dõi kho (quyền riêng `EditPricing`), ngừng sử dụng, Xuất / Nhập Excel, hàng loạt (PRD §0, §12; F-02-11 R-02-11-1…28).

## Đã sinh và đã vibe

| Lớp | Sinh bởi bộ sinh | Thêm bằng vibe |
|---|---|---|
| Spec | PRD + module / model / api / screens + ui-debt.md (2026-11-26) | — |
| BE | `ProductService*` (partial) · controller 17 endpoint · import · export.json · `StockCountLine` (model chỉ đọc) · script `sso-078` (2026-11-26) | đơn vị tính theo khách sạn (`SearchUnits`, A-97) · câu trần ngưỡng tồn (2026-11-27) |
| FE | `features/main/product` (danh sách · hộp Thêm / Sửa · hộp Đổi giá) · route `product` · i18n (2026-11-26) | ô đơn vị theo khách sạn (A-97) · tìm dịch vụ phía máy chủ `product-service-choices.util.ts` · chữ «phân hệ Kho» (2026-11-27) |
| Test | `Modules/Product/**`: bảng quyền R67 + luật ghi trọng yếu, hàng loạt, xuất, nhập hai lượt (không phủ rộng — D-32) · node `scripts/tests/product-{payload.util,wiring}.test.mjs` | đơn vị hai khách sạn · `ProductServiceLookupTests` (trần 50 / từ khoá) · nhập dòng lỗi cùng Mã · `product-service-choices.util.test.mjs` |

## Điểm nối dùng chung đã sửa

- `BE/Modules/App.Modules.PMS/PmsModule.cs` — khối «module #16»: `IStockCountLineRepository`, `IProductService` (`AddRoleService`), `ProductImportService` keyed «Product»
- `BE/Modules/App.Modules.PMS/Persistence/IPmsDbContext.cs` — `DbSet<StockCountLine> StockCountLines`
- `BE/Modules/App.Modules.PMS/Application/PmsMappingProfile.cs` — cặp `Product → ProductDTO`
- `BE/Modules/App.Modules.PMS/README.md` — hai dòng module Sản phẩm
- `Domain/Product.cs` + `Persistence/{IProductRepository,ProductRepository}.cs` — **chuyển `Product` sang `IHotelScoped` + `HotelScopedRepository`**, thêm `CountByStatusAsync`
- `Persistence/{IStockMovementRepository,StockMovementRepository,IStockTransferRepository,StockTransferRepository,ITransactionItemRepository,TransactionItemRepository}.cs` — CHỈ THÊM `CountByProductAsync`
- `BE/Tests/App.Tests.PMS/HotelScope/HotelScopeArchitectureTests.cs` — gỡ mục `Product` khỏi danh sách nợ `OutstandingReadOnlyModels`
- `FE/src/app/features/main/main.routes.ts` — khối «module 16 Product»
- `scripts/sql/2026-11-26_sso-078_product.sql` — đăng ký SSO (menu «Thiết lập» ▸ «Dịch vụ và sản phẩm» ▸ «Sản phẩm»; quyền Index · Edit · Delete · Export · EditPricing — Detail bỏ 2026-12-03 A-145); dev tự chạy

## Việc còn mở

- Review lượt sửa, xem trên trình duyệt; việc cho lõi / module khác ở `backlog.md`; nợ UI/UX M2 ở `../ui-debt.md`.
