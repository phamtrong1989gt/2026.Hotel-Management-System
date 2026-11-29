---
module: StockTransfer
project: PMS          # App.Modules.PMS
feModule: main        # features/main/stock-transfer
# scope = glob (từ gốc 1.DzonAI) của DẤU VÂN TAY fp — chuẩn §4. Luôn loại: _session/**, logs/**, bin/**, obj/**, node_modules/**. Dòng bắt đầu `!` = glob LOẠI TRỪ (vd tệp tên ghép của module khác lọt vào `*{M}*`)
# (Khối dưới chỉ là MẪU: `module-session-tool init` GHI ĐÈ bằng scope sinh từ tên module + mọi entity trong model.yaml. Tệp dùng chung / DTO tên riêng thêm tay; kiểm: `scope-gaps`.)
scope:
  - _contracts/modules/StockTransfer/**
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*StockTransfer*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Application/Events/StockNegativeEvent.cs
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/StockTransfer/**
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Persistence/*StockMovementRepository.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Application/Events/StockNegativeEvent.cs
  - src/Apps/PMS/BE/App.Api.PMS/Export/StockTransfer/**
  - src/Apps/PMS/FE/src/app/features/main/stock-transfer/**
  - src/Apps/PMS/FE/scripts/tests/stock-transfer-*.test.mjs
  - src/Apps/PMS/scripts/sql/*stock-transfer*
---

# Context — StockTransfer

## Ý nghĩa module

Chuyển hàng của MỘT sản phẩm từ kho này sang kho khác của cùng khách sạn: mỗi lần lưu ghi một phiếu `StockTransfer` và hai dòng sổ kho cùng `TransferId` trong một giao dịch; danh sách và hộp xem phiếu chỉ đọc, phiếu chỉ ghi thêm (F-12-07 R-12-07-1…31; key K58).

## Đã sinh và đã vibe

| Lớp | Sinh bởi bộ sinh | Thêm bằng vibe |
|---|---|---|
| Spec | PRD · module · model · api (8 endpoint) · screens (M1–M3) · flow (2026-11-28) | — |
| BE | `StockTransferService` (.Read / .Write) · `StockTransferRules` · lệnh / DTO · `StockNegativeEvent` · `IStockTransferRowLock` (trong `StockTransferRepository.Locks.cs`) · `StockTransferLockTimeoutException` · `GetStockByWarehouseAsync` · `StockTransferController` · script `sso-088` (chưa chạy) | — |
| FE | `features/main/stock-transfer`: danh sách · `form/` (M2) · `detail/` (M3) · model / service / util · i18n vi + en | — |
| Test | BE `Tests/App.Tests.PMS/Modules/StockTransfer` (xem STATE) · FE `scripts/tests/stock-transfer-{util,wiring}.test.mjs` (67 ca) | — |

## Điểm nối dùng chung đã sửa

- `BE/Modules/App.Modules.PMS/PmsModule.cs` — khối «MOD-12 · F-12-07 Chuyển kho»: `AddScoped<IStockTransferRowLock>` + `AddRoleService<IStockTransferService, StockTransferService>`.
- `BE/Modules/App.Modules.PMS/Application/PmsMappingProfile.cs` — khối `StockTransfer → StockTransferDTO`.
- `BE/Modules/App.Modules.PMS/Persistence/StockTransferRepository.cs` — thêm `partial` + trường ngữ cảnh khách sạn cho tệp khoá.
- `BE/Modules/App.Modules.PMS/Persistence/{IStockMovementRepository,StockMovementRepository}.cs` — thêm `GetStockByWarehouseAsync`.
- `BE/Modules/App.Modules.PMS/README.md` — ba dòng bảng «Hiện có gì». `BE/Tests/App.Tests.PMS/README.md` — một dòng «Hiện có».
- `FE/src/app/features/main/main.routes.ts` — khối route «module 40 StockTransfer».
- `IPmsDbContext.cs`: KHÔNG sửa (DbSet đã có).

## Việc còn mở

- Chạy script `sso-088` (dev) rồi cấp quyền cho vai trò.
- Khoá TX-28 đã kiểm 2026-11-28 trên SQL Server LocalDB bằng dịch vụ thật (điều phối): hai lệnh cùng sản phẩm một ghi một `ERR-STATE`; 12 lệnh đồng thời không deadlock; sản phẩm khác không chờ; đóng ngày bị chặn khi đang chuyển; chờ quá hạn ⇒ `ERR-BUSY`, gửi lại cùng mã thì chạy. CHƯA kiểm: RCSI bật, hai khách sạn chặn nhau, tải lớn.
- Nợ UI/UX M2 (`ui-debt.md`); lối mở từ F-12-01 / F-12-02 làm khi sinh hai màn đó.
- Quyết định chờ chốt ở `decisions.md`.
