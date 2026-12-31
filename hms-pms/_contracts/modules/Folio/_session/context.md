---
module: Folio
project: PMS          # App.Modules.PMS
feModule: main        # features/main/folio
# scope = glob (từ gốc 1.DzonAI) của DẤU VÂN TAY fp — chuẩn §4. Luôn loại: _session/**, logs/**, bin/**, obj/**, node_modules/**. Dòng bắt đầu `!` = glob LOẠI TRỪ (vd tệp tên ghép của module khác lọt vào `*{M}*`)
scope:
  - _contracts/modules/Folio/**
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*Folio*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Persistence/TransactionRepository.Locks.cs
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/Folio/**
  - src/Apps/PMS/FE/src/app/features/main/folio/**
  - src/Apps/PMS/FE/scripts/tests/folio-*.test.mjs
  - src/Apps/PMS/scripts/sql/*folio*
---

# Context — Folio

## Ý nghĩa module

Folio / sổ giao dịch của đơn (MOD-08, module #31): thu ngân mở Folio của một đơn, xem số dư từng Folio và bill, ghi dịch vụ và bán sản phẩm, thu tiền (thanh toán, đặt cọc, hoàn tiền, công nợ đối tác), điều chỉnh một phần (ĐÃ BỎ 2026-12-23, Folio #55 / #68), đền bù, giảm giá toàn đơn, huỷ giao dịch (ghi giao dịch đảo dấu — sổ cái CHỈ GHI THÊM), thông tin khách của bill, cấu hình số trang. Dữ liệu THEO KHÁCH SẠN; giao dịch tiền mặt gắn ca của người ghi (#26). Đợt 1 = F-08-01, 02, 03, 04, 10 (A-110). Nguồn: PRD.md §0.

## Đã sinh và đã vibe

| Lớp | Sinh bởi bộ sinh | Thêm bằng vibe |
|---|---|---|
| Spec | PRD · module · model · api · screens · flow · ui-debt (2026-11-30) | api.yaml + AmountPreview, screens.yaml (5 hộp + M17 / M21), F-08-02 UI-08-02-9, decisions #50 (dev 2026-12-03); api.yaml + GetOrderSummaries + Stock, screens.yaml (M5 2xl, supportActions), F-08-01 / F-08-02, decisions #59 (dev 2026-12-09); `screens.yaml`, F-08-01 UI-08-01-5, F-08-02 UI-08-02-1 / 2 / R-08-02-4, `ui-design.md` v2.8 (dev 2026-12-10, #62) |
| BE | Domain 2 (FolioSetting, FolioPageInfo) · Persistence 8 (2 repository + 2 giao diện + 2 cấu hình EF + khoá hàng + ngoại lệ + FolioBillTotal) · Application ~40 (dịch vụ 11 tệp + DTO + lệnh) · Controller 1 (16 endpoint) | GET AmountPreview (FolioService.AmountPreview.cs + query + DTO; DiscountBasisAsync dùng chung), DTO thêm TotalFirstTax / TaxRate / ServiceRate (dev 2026-12-03); GET GetOrderSummaries (FolioService.OrderSummaries.cs + query + DTO) và số tồn trong GetPostContext (dev 2026-12-09) |
| FE | CHƯA (lượt 2 — chỉ khi BE xanh) | khối tóm tắt tiền `amount-summary/` + folio.amount.util.ts ở M5 / M7 / M8 / M9 / M14; cột như bill ở M17 / M21 (dev 2026-12-03); M5 ba cột `post-service/folio-post-body` + khối tiền gọn; màn chọn đơn ô hai dòng, chip «Đi hôm nay», bấm một lần mở (dev 2026-12-09); tab giả «+», nút «Thêm dịch vụ» theo loại, hộp theo loại hai / một cột, lưới 4 phần (dev 2026-12-10, #62) |
| Test | BE 77 ca Modules.Folio (quyền · DI · khoá · hợp đồng tiền mặt với ca · hàm tính tiền · hành vi ghi / điều chỉnh / giảm giá / đền bù / huỷ / cô lập khách sạn / thông tin khách / cấu hình / đọc / RequestId, kèm 42 đột biến đã chạy) | FolioAmountPreviewTests 14 ca + FolioAmountPreviewBindingTests 2 ca (đột biến 5/5) · node folio-amount.test.mjs 14 ca (đột biến 6/6) (dev 2026-12-03); FolioListSummaryTests 3 ca · node folio-util +2 ca (dev 2026-12-09) |

## Điểm nối dùng chung đã sửa

- `BE/Modules/App.Modules.PMS/PmsModule.cs` (đăng ký DI: 2 repository + khoá hàng = cùng thể hiện TransactionRepository + dịch vụ) · `Persistence/IPmsDbContext.cs` (2 DbSet) · `Persistence/TransactionRepository.cs` + `ITransactionRepository.cs` (partial + hàm SumByBillAsync — chỉ THÊM, không sửa cột / EF) · `scripts/sql/README.md` (1 dòng).
- ĐỢT 3 (A-136): KHÔNG sửa `PmsModule.cs` (sáu phụ thuộc mới của `FolioService` là tham số TUỲ CHỌN, đã có đăng ký sẵn) · `Persistence/IFolioRowLock.cs` + `TransactionRepository.Locks.cs` (+ `LockReservationRoomsSharedAsync`) · `FolioController` thành `partial` (+ `FolioController.Ops.cs`) · `scripts/sql/README.md` (1 dòng sso-116) · test `FakeFolioRowLock` (+ `RoomLocks`, `OnRoomsLock`), `FolioRig.Request` (+ 3 tham số tuỳ chọn).

## Việc còn mở

- 2026-12-28: phiếu thanh toán đưa cho khách (F-08-07, #102): dấu của sổ chỉ được đổi thành số dương + nhãn ở `FolioReceiptBuilder` (hàm thuần, có test bất biến ngẫu nhiên); `PmsReportDocuments.Receipt.cs` và `folio.receipt.util.ts` chỉ trình bày, không tính lại. Mã mẫu in `phieu-thanh-toan-khach-gon` (#111). Bill ngắn phải vừa MỘT trang: mỗi hàng của khung thông tin (hai mục) chiếm chỗ của hơn hai dòng bảng nên đừng thêm mục cố định.
- 2026-12-25: chân bảng giao dịch «Tiền DV (n dòng)» và hai cột phần trăm của Màn Folio do hàm thuần `txServiceFooter` / `txRate` (folio.util.ts) quyết — đổi luật cộng / luật để trống thì sửa ở đó, có test riêng (#93).
- Xem backlog.md (đợt 2–3, EV-05 / EV-06 / EV-26, trừ kho #38, hoá đơn #34, phân bổ phiếu thu #32) và decisions.md (mặc định chờ xác nhận).
