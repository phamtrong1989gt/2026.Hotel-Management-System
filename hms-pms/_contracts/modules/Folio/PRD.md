---
module: Folio
version: 1
trang_thai: gen-dot-1
nguon: F-08-01, 02, 03, 04, 10 · prep-prompt.md (A-110) · _plan/prompts/31-Folio.md
---

# PRD — Folio (Folio / sổ giao dịch của đơn) — MOD-08 · F-08-01, 02, 03, 04, 10 (đợt 1, A-110) + F-08-05, 07, 09 + M11, M12, M14 (đợt 2, A-111) + F-08-06, 08 + M7 (đợt 3, A-136); F-08-11 thuộc #32

> Quy tắc chuẩn nằm ở `_architecture/features/F-08-0n-*.md` (mã `R-08-0n-*`); tệp này CHỈ trỏ và chốt phạm vi đợt 1, không chép nguyên văn quy tắc.

## 0. Executive Summary
Thu ngân (hoặc lễ tân — luồng phẳng) mở Folio của một đơn để xem số dư từng Folio và bill, ghi dịch vụ và bán sản phẩm, thu tiền (thanh toán, đặt cọc, hoàn tiền, công nợ đối tác), điều chỉnh một phần (ĐÃ BỎ 2026-12-23, Folio #55 / #68), ghi đền bù và giảm giá toàn đơn, huỷ giao dịch và nhập thông tin khách của bill. Mọi giao dịch nằm ở SỔ CÁI chỉ ghi thêm: không sửa, không xoá; huỷ là ghi một giao dịch đảo dấu. Giao dịch tiền mặt gắn vào ca của người ghi (MOD-10) để đối soát lúc đóng ca. Dữ liệu THEO KHÁCH SẠN.

## 1. Mục đích và phạm vi đợt 1 (A-110)
| Mã | Chức năng | Key / quyền | Đợt 1 |
|---|---|---|---|
| F-08-01 | Folio và sổ giao dịch của đơn (xem · chi tiết · thông tin khách của bill · xoá thông tin khách) | `Folio/Index` · `Detail` · `SavePageInfo` · `ClearPageInfo` | CÓ (M1–M4) |
| F-08-02 | Ghi dịch vụ và bán sản phẩm · điều chỉnh một phần (ĐÃ BỎ 2026-12-23, Folio #55 / #68) · đền bù · giảm giá toàn đơn | K13 `Folio/PostService` · `AdjustPartial` (ĐÃ BỎ 2026-12-23, Folio #55 / #68) · `PostCompensation` · `PostDiscount` | CÓ (M5, M6, M8, M9); M7 (ghi theo số phòng) KHÔNG |
| F-08-03 | Thanh toán, đặt cọc, hoàn tiền, công nợ đối tác | K15 `Folio/PostPayment` | CÓ (M10); M11, M12 KHÔNG |
| F-08-04 | Huỷ giao dịch | K16 `Folio/CancelTransaction` | CÓ (M13); «Huỷ và ghi lại» K18 / M14 KHÔNG — ĐÃ BỎ HẲN 2026-12-11 |
| F-08-10 | Số trang Folio tối đa | `Folio/Edit` (R67) | CÓ (M25) |
| F-08-05 · 06 · 07 · 08 · 09 · 11 | Chuyển trang / Folio · tính tiền phòng hàng loạt · phiếu thanh toán · điều chỉnh sau Check-out · số dư và kiểm điều kiện · phiếu thu công nợ | — | KHÔNG (đợt 2–3; F-08-11 thuộc #32) |

DEV CHỐT (A-110): (1) đợt 1 = 5 chức năng trên; (2) huỷ chỉ HUỶ; (3) bán sản phẩm bật kho ghi giao dịch nhưng KHÔNG trừ kho (chờ #38); (4) EV-05 / EV-26 không phát, kiểm hoá đơn / đóng ngày / Housekeeping bỏ qua; (5) thuế phí theo R-08-02-15; (6) tiền mặt gắn đúng ca, `TransactionCashReader` giữ nguyên, có test; (7) không Xuất Excel; (8) quyền theo tên đặc tả, Create và Edit chung Edit; (9) `RequestId` + khoá + cô lập theo bài học #22, #26; (10) màn phức tạp hoãn UI/UX; (11) hai lượt agent; (12) không thêm gì khác. Chi tiết: `_session/decisions.md`.

## 2. Schema (tóm tắt — DDL ở `_architecture/sql-table/` là nguồn chuẩn)
4 entity sở hữu (R33): `Transaction` (37 cột, ĐÃ CÓ từ #15 / #26 — dùng lại, KHÔNG sửa cột / EF) · `TransactionItem` (11, ĐÃ CÓ từ #14) · `FolioPageInfo` (15, TẠO) · `FolioSetting` (9, TẠO). Bảng ngoài đọc: `Reservation`, `ReservationRoom`, `Room`, `Service`, `ServiceType`, `HotelServiceBinding`, `Product`, `ProductsService`, `Warehouse`, `Partner`, `Shift`, `TimeSystem`, `Hotel`; ghi nền tảng: `CommandRequest`. Không tạo `BatchOperation`, `BatchOperationItem`, `PartnerReceiptAllocation`.

## 3. Hợp đồng với module khác
- Ca (#26): giao dịch `IsCash` gắn `ShiftId` = ca MỞ của CHÍNH người ghi; `ITransactionCashReader` đọc lại đúng số (test `FolioCashContractTests`).
- Đơn (#28): đọc `Reservation` / `ReservationRoom` (nhóm Giữ chỗ · Đang ở · Cuối); không đổi trạng thái phòng-đơn.
- Dịch vụ (#15), sản phẩm (#16), kho (#14), đối tác: chỉ đọc; khoá ngoại qua `RequireSameHotelAsync`.
- Ngày hệ thống (#24 đợt 1): `ITimeSystemView` (VW-01) để đọc; khoá chia sẻ `TimeSystem` ở `IFolioRowLock`.
- Chưa có: hoá đơn #34 · phiếu thu công nợ #32 · RoomPlan #29 · Stock #38 · đóng ngày #24 đợt 2 — ghi chú ở `module.yaml notes.skipped`, `_session/backlog.md`.

## 4. Quyền (SSO, `Controller/Action`, A-09)
`Folio/Index` · `Detail` · `SavePageInfo` · `ClearPageInfo` · `PostService` · `AdjustPartial` (ĐÃ BỎ 2026-12-23, Folio #55 / #68): quyền SSO gỡ bằng sso-139 · `PostCompensation` · `PostDiscount` · `PostPayment` · `CancelTransaction` · `Edit`. Hành động nhạy cảm `CancelTransaction` · `PostDiscount` · `PostCompensation` · `ClearPageInfo`: `default: deny`. Script `scripts/sql/2026-11-30_sso-098_folio.sql` (KHÔNG cấp quyền cho vai trò nào).

## 5. Màn hình (đợt 1)
M1 màn Folio của đơn (hộp toàn màn hình) · M2 chi tiết giao dịch · M3 thông tin khách của bill · M4 xoá thông tin khách của đơn · M5 thêm giao dịch dịch vụ · M6 điều chỉnh một phần (ĐÃ BỎ 2026-12-23, Folio #55 / #68) · M8 ghi đền bù · M9 giảm giá toàn đơn · M10 hộp thanh toán · M13 huỷ giao dịch · M25 cấu hình số trang. UI/UX phức tạp hoãn (`ui-debt.md`).

## 6. ĐỢT 2 (A-111, dev chốt 2026-12-01)

Mở rộng CÙNG module Folio (cùng controller, cùng spec, cùng thư mục FE) — KHÔNG đổi cột / EF, KHÔNG module mới:
- **F-08-05** Chuyển trang và chuyển Folio (K17 `MoveTransaction`, M15 / M16); **F-08-07** Phiếu thanh toán Folio (M20; `ReceiptView` / `ReceiptPrint`); **F-08-09** (một phần) số dư và kiểm điều kiện: dịch vụ trong tiến trình `IFolioBalanceView` (VW-06, VW-22, DC-16) và `IFolioCheckoutGate` (GATE-03, GATE-04), khối M24 (`CheckoutCondition`);
- **F-08-03** M11 Thanh toán thay khách bỏ đi (`PostPaymentOnBehalf`), M12 Thanh toán các bill còn số dư (`PostPaymentAllBills`); **F-08-04** ~~M14 Huỷ và ghi lại (K18 `ReplaceTransaction`)~~ (đã bỏ 2026-12-11);
- Dọn nợ đợt 1: số lượng CÒN LẠI (theo giao dịch / sản phẩm), `BillsWithInfoCount`, `BlockedIds` (G4), lọc `SearchBills`.

KHÔNG làm (ở đợt 2): GATE-05, 06, 10, 12 và kiểm NA (kể cả NA-34); EV-07 và mọi sự kiện; F-08-06, F-08-08, M7, M17–M19, M21–M23 (đợt 3).
Quyền mới (`ReplaceTransaction` không còn dùng từ 2026-12-11): `MoveTransaction` · `ReceiptView` · `ReceiptPrint` · `CheckoutCondition` · `PostPaymentOnBehalf` · `PostPaymentAllBills` · `ReplaceTransaction` (script `2026-12-01_sso-099_folio-dot-2.sql`; nhạy cảm khai `default: deny`).

## 7. ĐỢT 3 (A-136, dev chốt 2026-12-01)

Mở rộng CÙNG module Folio (cùng spec, cùng dịch vụ `FolioService`, cùng thư mục FE) — KHÔNG đổi cột / EF, KHÔNG bảng mới (dùng lại bảng nền tảng `BatchOperation` / `BatchOperationItem` của #30). Bốn endpoint mới ở cùng controller `Folio` (tệp partial `FolioController.Ops.cs`, route `api/main/Folio`):
- **F-08-06** Tính tiền phòng hàng loạt — K14 `Folio/PostRoomCharge` (xem trước `RoomChargePreview` + Commit `PostRoomCharge`; M17 / M18 / M19): bốn biến thể `ROOM_DAY` (giá đêm đã chốt) · `ROOM_HOUR` · `EAL_IN` · `EAL_OUT` (VW-08 của MOD-04); MỘT hàm báo giá dùng chung cho xem trước và ghi; partial-commit theo lô `TINH_TIEN_PHONG` (CF-10 dòng mỗi lô, mỗi dòng MỘT giao dịch TX-05 riêng, khoá con «RequestId#k.n»); «Cần xác nhận lại» khi lệch số tiền; trùng (TRUNG) kiểm dưới khoá + chỉ mục duy nhất; ERR-DAY dừng lô, Thử lại / Tiếp tục cập nhật CHÍNH lô; đường DUY NHẤT ghi tiền phòng (PostService chặn bốn mã gán), cùng định nghĩa «đủ tiền phòng» với VW-06 và kiểm NA-06. Giao diện (dev 2026-12-28, decisions #104): ở Folio MỘT nút «Tiền phòng» ⇒ một hộp gồm khoản còn thiếu của cả bốn biến thể; hộp M17 / M19 chỉ còn cho toàn khách sạn (ROOM_DAY).
- **F-08-02 M7** Ghi dịch vụ theo số phòng — thao tác con của K13 (`Folio/PostService`, endpoint `PostServiceByRoom` có cờ xem trước): lô `GHI_DICH_VU_THEO_SO_PHONG`, mỗi dòng gọi ĐÚNG đường ghi K13; phòng-đơn PHẢI còn Checkin dưới khoá.
- **F-08-08** Điều chỉnh sau Check-out / sau đóng ngày — K19 `Folio/Adjust` (`Adjust` có cờ xem trước; M21 / M22 / M23): dòng MỚI ở sổ quỹ chung, `PostMode` 1, ngày hệ thống hiện tại; ba dạng dòng (có gốc · bổ sung · đảo dấu thanh toán của ngày đã đóng) + dòng cân để MỖI bill bị chạm về ĐÚNG 0; gọi `IPartnerReceiptAllocationCheck` (#32) cho Receivable; OQ-M08-001 / 010 / 032 / 054 / 070 theo mặc định SRS.
- **Drift #28 đợt 3 (A-134)**: MỌI lệnh ghi giao dịch của Folio khoá CHIA SẺ phòng-đơn của đơn ngay sau khoá `Reservation`, TRƯỚC khi đọc trạng thái / INSERT (thứ tự TimeSystem → Reservation → ReservationRoom → Shift → Transaction → Product, cùng chiều K07 / K10).

Quyền mới: `PostRoomCharge` · `Adjust` (script `2026-12-01_sso-116_folio-dot-3.sql`; `Adjust` nhạy cảm, `default: deny`). M7 dùng `PostService` có sẵn. Nợ UI (ui-design.md, 5 điểm) và lỗi M5 BR-M08-047: lượt FE.
KHÔNG làm (chưa có module chủ): GATE-09 phần hoá đơn MOD-09 (#34), EV-05 ngoài điểm nối kho K59, EV-26 (chờ A-55), GATE-05 / 06 phía Đóng ngày (#24).

## 8. Tiền của bill — MỘT hàm, MỘT cửa kiểm hoàn (vibe 2026-12-26, A-232, decisions #95)

Gốc kiến trúc «tiền của bill» (review K1-2 / K3-2), chỉ đổi BE + hộp Hoàn tiền, KHÔNG đổi bảng / quyền / bố cục:
- **MỘT hàm tính tiền** `FolioRules.MoneyOf` (`FolioRules.Money.cs`) cho mọi tập dòng giao dịch: Tiền DV · tiền thật đã thu ròng (Thanh toán + Đặt cọc − Hoàn tiền, KHÔNG công nợ) · công nợ đối tác · số dư · trần hoàn = số nhỏ hơn giữa số thừa và tiền thật. `SumByBillAsync` đọc thêm `Nature` / `PaymentKind` để mỗi bill kèm số đó dưới cùng khoá; test kiến trúc `FolioMoneyDefinitionRulesTests` cấm nơi khác trong Folio tự lọc `PaymentKind` để cộng tiền.
- **MỘT cửa kiểm** `EnsureRefundAllowed` (F-08-03 R-08-03-13, R-08-03-28; F-08-08 R-08-08-16) cho ba đường tạo dòng Hoàn tiền: lệnh Hoàn tiền (theo bill), Thanh toán các bill còn số dư (theo bill, từ chối cả lệnh), dòng cân Điều chỉnh sau Check-out (theo CẢ ĐƠN: phần hoàn cần để bill bị chạm về 0 so với tiền thật của đơn, không min với số thừa của đơn; kiểm cả xem trước). Mã `REFUND_CAP`; câu nguyên văn ở `api.yaml`. Gợi ý «hoàn ở bill khác» chỉ trỏ bill còn trần > 0; câu công nợ chỉ nối khi tiền DV không âm.
- `FolioBillDTO.RefundableMax` (GetPostContext · SearchBills · CheckoutCondition); hộp Hoàn tiền (M10) báo vượt trần và điền «Tính số dư về 0» theo số đó (UI-08-03-3).
- Số «Tiền thanh toán» trên màn Folio và danh sách đơn GIỮ NGUYÊN (vẫn gồm công nợ); bản in phiếu vẫn tách công nợ.
