---
module: StockCount
project: PMS          # App.Modules.PMS
feModule: main        # features/main/stock-count
# scope = glob (từ gốc 1.DzonAI) của DẤU VÂN TAY fp — chuẩn §4. Luôn loại: _session/**, logs/**, bin/**, obj/**, node_modules/**. Dòng bắt đầu `!` = glob LOẠI TRỪ (vd tệp tên ghép của module khác lọt vào `*{M}*`)
# (Khối dưới chỉ là MẪU: `module-session-tool init` GHI ĐÈ bằng scope sinh từ tên module + mọi entity trong model.yaml. Tệp dùng chung / DTO tên riêng thêm tay; kiểm: `scope-gaps`.)
scope:
  - _contracts/modules/StockCount/**
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*StockCount*
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/StockCount/**/*StockCount*
  - src/Apps/PMS/BE/App.Api.PMS/Export/StockCount/**
  - src/Apps/PMS/FE/src/app/features/main/stock-count/**
  - src/Apps/PMS/FE/scripts/tests/stock-count-*.test.mjs
  - src/Apps/PMS/scripts/sql/*stock-count*
---
# Context — StockCount

## Ý nghĩa module

Kiểm kê kho MOD-12 phần 2 (module #39): Quản lý kho lập phiếu kiểm kê của MỘT kho, nhập số đếm (đếm mù — không thấy tồn sổ), lưu nháp, ghi phiếu K61 (lệch trong ngưỡng CF-21 ghi ngay từng sản phẩm thành dòng Điều chỉnh, vượt ⇒ Chờ duyệt), xoá phiếu nháp K62 (F-12-04); người thứ hai duyệt K63 / từ chối K64 và đặt ngưỡng CF-21 (F-12-06). Ghi kho qua đường ghi sổ dùng chung của #38.

## Đã sinh và đã vibe

| Lớp | Sinh bởi bộ sinh | Thêm bằng vibe |
|---|---|---|
| Spec | PRD · module · model · api (19 endpoint gốc + 1 con) · screens (M1–M6 + 5 hộp xác nhận) · flow (2026-12-01, lượt 1) | — |
| BE | `StockCountService` (.Read / .Draft / .Post / .Setting) · `StockCountRules` · `IStockCountRowLock` + `StockCountRepository.Locks.cs` · 14 lệnh / 7 DTO · `StockCountController` · script `sso-113` (chưa chạy) | — |
| FE | `features/main/stock-count` — M1 một danh sách (gộp duyệt; `stock-count/approve` chuyển hướng) · M2 lập phiếu · M3 đếm (`parts/count-lines`) · M5 xem / duyệt fullscreen (`parts/count-view-lines`) · M6 ngưỡng + hộp Duyệt / Từ chối; RequestIntent mỗi việc; test node `stock-count-util` + `-wiring` + `-screens` | — |
| Test | BE `Tests/App.Tests.PMS/Modules/StockCount` — 77 ca (xem STATE) | — |

## Điểm nối dùng chung đã sửa

- `BE/Modules/App.Modules.PMS/PmsModule.cs` — khối «MOD-12 · F-12-04 / 06 Kiểm kê»: `IStockCountRowLock` (= thể hiện `IStockCountRepository`) + `AddRoleService<IStockCountService, StockCountService>`.
- `BE/Modules/App.Modules.PMS/Persistence/StockCountRepository.cs` — thêm `partial` + một dòng gán `_lockHotelContext` ở hàm dựng (tệp có sẵn từ #14; phần khoá ở `StockCountRepository.Locks.cs`).
- `scripts/sql/README.md` — dòng `sso-113`.
- `FE/src/app/features/main/main.routes.ts` — khối «module 39 StockCount» (`stock-count`, `stock-count/approve`).
- `FE/src/app/features/main/stock/stock.component.ts` — nút dòng «Kiểm kê» + `openCount` (mở `stock-count?productId=&warehouseId=`); `stock/stock.util.ts` — thêm `stock-count`, `stock-count/approve` vào `STOCK_FIX_ROUTES`; `stock/i18n/{vi,en}.json` — khoá `stock.count`; `FE/scripts/tests/stock-util.test.mjs` — hai khẳng định lối sửa NA-27 đổi từ «null» sang đích thật.

## Việc còn mở

- Review (pt-rev); chạy script `sso-113` (dev) rồi cấp quyền (Duyệt / Từ chối cho người thứ hai).
- decisions #15 điều phối chốt giữ ERR-STATE (2026-12-01). Nợ UI/UX: `ui-debt.md`.
