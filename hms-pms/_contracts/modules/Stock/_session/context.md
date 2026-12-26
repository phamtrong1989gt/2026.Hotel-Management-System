---
module: Stock
project: PMS          # App.Modules.PMS
feModule: main        # features/main/stock
# scope = glob (từ gốc 1.DzonAI) của DẤU VÂN TAY fp — chuẩn §4. Luôn loại: _session/**, logs/**, bin/**, obj/**, node_modules/**. Dòng bắt đầu `!` = glob LOẠI TRỪ (vd tệp tên ghép của module khác lọt vào `*{M}*`)
scope:
  - _contracts/modules/Stock/**
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*Stock*
  - "!src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*StockTransfer*"
  - "!src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*StockCount*"
  - !src/Apps/PMS/BE/Modules/App.Modules.PMS/**/ReservationStock*
  - !src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*RoomStock*
  - "!src/Apps/PMS/BE/Modules/App.Modules.PMS/Application/Events/StockNegativeEvent.cs"
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Application/IFolioStockSink.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Domain/EStockLevel.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Domain/EStockSourceKind.cs
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/Stock/**
  - src/Apps/PMS/FE/src/app/features/main/stock/**
  - src/Apps/PMS/FE/src/app/features/main/stock-receipt/**
  - src/Apps/PMS/FE/scripts/tests/stock-*.test.mjs
  - "!src/Apps/PMS/FE/scripts/tests/stock-transfer-*.test.mjs"
  - "!src/Apps/PMS/FE/scripts/tests/stock-count-*.test.mjs"
  - src/Apps/PMS/scripts/sql/*sso-106_stock*
  - src/Apps/PMS/scripts/sql/*stock-receipt*
  - src/Apps/PMS/scripts/sql/*sso-128_stock-receipt*
  - src/Apps/PMS/scripts/sql/*sso-130_stock*
---

# Context — Stock

## Ý nghĩa module

Kho tối thiểu MOD-12 phần 1 (module #38): xem tồn TÍNH RA từ sổ `StockMovement` theo sản phẩm / theo kho kèm Tình trạng so ngưỡng (F-12-01), sổ biến động chỉ đọc (F-12-02), nhập kho K57 theo PHIẾU nhiều dòng (một phiếu một kho, ghi ngay vào kho, huỷ bằng K81 ghi dòng Xuất đối ứng) có khoá `TimeSystem` → `Product` theo Id tăng dần và chống gửi trùng `RequestId` (F-12-03, A-197), ghi kho tự động K59 khi Folio bán / trả / huỷ sản phẩm theo dõi kho + đối soát + bốn kiểm GATE-05 và kiểm GATE-06 (F-12-05). Sổ chỉ ghi thêm.

## Đã sinh và đã vibe

| Lớp | Sinh bởi bộ sinh | Thêm bằng vibe |
|---|---|---|
| Spec | PRD · module · model · api (13 endpoint) · screens (M1–M8) · flow (2026-12-01, lượt 1) | 2026-12-13: Nghiệp vụ / Chứng từ / chip 4 nhóm, `GetFilterOptions`, «Nhập và nhập tiếp», tên kiểm đọc được; thêm `ui-design.md` (yêu cầu UI tích luỹ) — decisions #20–#27 |
| BE | `StockService` (.Inventory / .Ledger / .Reconciliation; .Receive đã bỏ 2026-12-15) · `StockRules` · `StockFolioSink` (+ `IFolioStockSink` phía Folio) · `StockIntegrityCollector` + 4 kiểm GATE-05 + 1 kiểm GATE-06 · lệnh / DTO · `EStockLevel`, `EStockSourceKind` · `StockSetting` (model + EF + repository) · `GetStockTotalsAsync` · `StockController` (từ 2026-12-15, A-200: BỐN controller đọc `Stock` · `StockMovement` · `StockReconciliation` · `StockIntegrity` dùng chung một `IStockService`) · scripts `sso-106`, `sso-130` | 2026-12-13: `EStockOperation`, `EStockOperationGroup`, sổ đọc `StockCountLine` (chỉ đọc), `CountByOriginAsync` / `GetCreatorIdsAsync`; dùng lại DTO + luật nhãn ô lọc của Chuyển kho. 2026-12-15 (A-197): phiếu nhập kho — `StockReceipt` (model + EF + repository), `StockReceiptService` (.Read / .Write), `StockReceiptController` (7 action), `EStockReceiptStatus`, `EStockOperation.ReceiptCancelled`, `StockMovement.StockReceiptId`; BỎ `Stock/Receive`, `ReceiveStockCommand`, `GetStock`; scripts `2026-12-15_stock-receipt.sql`, `sso-128`, `sso-129` |
| FE | 8 màn M1–M8 (lượt 2, 2026-12-01; `features/main/stock`) + 3 màn phiếu nhập M9–M11 | 2026-12-15: thêm `features/main/stock-receipt` (M9 danh sách, M10 hộp Nhập kho lập phiếu, M11 xem / huỷ), mục menu «Phiếu nhập kho», bỏ hộp nhập một sản phẩm `stock/receive`. 2026-12-13: cột M2 theo thứ tự dev duyệt (khoá `StockMovementV3` từ 2026-12-14: giờ ghi ở dòng phụ «Người ghi», vừa 1366; ô lọc Ngày bản gọn; decisions #28, #29), `parts/stock-document.ts`, «Nhập và nhập tiếp» (đã thay bằng phiếu nhiều dòng 2026-12-15), nút «Nhập kho» ở M1, cột số canh phải 2026-12-15 (A-200, #34): BỎ hàng tab chung (`parts/stock-tabs.component.ts` đã xoá); `stock.service.ts` chỉ còn M1, thêm `movement/stock-movement.service.ts` · `reconciliation/stock-reconciliation.service.ts` · `integrity/stock-integrity.service.ts`; `parts/stock-role.ts` (khoá quyền của màn ĐÍCH) · `stock-route.util.ts` (route cũ `stock/<màn>` → route phẳng, giữ truy vấn); i18n bỏ `stock.tabs`; `StockReceipt` / `StockTransfer` chỉ bỏ `<app-stock-tabs>` |
| Test | BE `Tests/App.Tests.PMS/Modules/Stock` (xem STATE) | 2026-12-13: thêm ca Nghiệp vụ / Chứng từ / chip / người ghi / cách ly khách sạn; FE `scripts/tests/stock-{util,wiring}.test.mjs` |

## Điểm nối dùng chung đã sửa

- `BE/Modules/App.Modules.PMS/Application/FolioService.cs` — tham số tuỳ chọn cuối `IFolioStockSink? stockSink = null` + trường `_stockSink` (không đổi logic tiền / khoá / ca).
- `BE/Modules/App.Modules.PMS/Application/FolioService.Helpers.cs` — `InsertAsync`: MỘT lời gọi `_stockSink.OnTransactionInsertedAsync`; thêm `LockStockProductsAsync` (khoá TRƯỚC hợp ProductId qua `IFolioStockSink.LockProductsAsync`, vòng sửa review).
- `FolioService.{Post,Adjust,Cancel,Replace}.cs` — MỘT dòng `await LockStockProductsAsync(…)` SAU khoá Transaction, TRƯỚC lần ghi đầu (R-12-05-16 / 19; decisions #12).
- `BE/Modules/App.Modules.PMS/PmsModule.cs` — khối «MOD-12 · #38 Stock»: repository StockSetting, `StockIntegrityCollector`, 5 `INightAuditCheck`, `IFolioStockSink`, `IStockService`.
- `BE/Modules/App.Modules.PMS/Persistence/IPmsDbContext.cs` — `DbSet<StockSetting>`.
- `BE/Modules/App.Modules.PMS/Persistence/{IStockMovementRepository,StockMovementRepository}.cs` — thêm `GetStockTotalsAsync` (+ `StockTotalRow`).
- `scripts/sql/README.md` — dòng `sso-106`.
- (2026-12-15, #34 / A-200) `FE/src/app/features/main/main.routes.ts` — ba route phẳng `stock-movement` · `stock-reconciliation` · `stock-integrity` + ba đường cũ `stock/…` chuyển hướng (mẫu `stock-count/approve`); `FE/src/app/features/main/night-audit/night-audit.util.ts` — danh sách route lối sửa (`stock/movement` → `stock-movement`); `scripts/sql/README.md` — dòng `sso-130`.
- (2026-12-13) `StockService` nhận thêm `IStockCountLineRepository`; `IStockMovementRepository` đổi `CountByTypeAsync` thành `CountByOriginAsync`, thêm `GetCreatorIdsAsync`; `FE/.../stock-transfer/stock-transfer.component.ts` — MỘT thuộc tính `align: 'right'` ở cột Số lượng.

## Việc còn mở

- (2026-12-15, #34) Môi trường khác: chạy `2026-12-15_sso-130_stock-tach-controller.sql` (CSDL SSO) TRƯỚC khi triển khai BE + FE, rồi khởi động lại API SSO; sau đó chụp sáu màn Kho (ui-snap) kiểm thẩm mỹ.

- FE lượt 2 (8 màn) + review; chạy script `sso-106` (dev) rồi cấp quyền; bảng `dbo.StockSetting` ở CSDL PMS.
- Chế độ `Scan` (XF-33) của bốn kiểm chưa làm (MOD-11 chưa có chế độ) — decisions #18.
- Quyết định ở `decisions.md`.
