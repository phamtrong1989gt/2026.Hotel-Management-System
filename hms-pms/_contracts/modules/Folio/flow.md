# Flow — Folio (K13 `PostService` · K15 `PostPayment` · K16 `CancelTransaction`; F-08-01, 02, 03, 04, 10 — ĐỢT 1, A-110)

Nguồn: F-08-01…04 «Luồng chính» + R-08-02-18…20, R-08-03-21…23, R-08-04-23 / 24 + `16_NEW_BusinessFlow.md` K13, K15, K16, §3. Trạng thái giao dịch (`GD.*`): `GD.DaGhi` (hiệu lực) · `GD.DaHuy` (gốc và giao dịch đảo dấu đều ở trang 100; KHÔNG có key đi ra) — suy từ `Page` / `ReferentType`, KHÔNG lưu cột trạng thái.
K18 `ReplaceTransaction` (Huỷ và ghi lại) ĐÃ BỎ (dev 2026-12-11: sửa sai = huỷ giao dịch rồi ghi mới). F-08-10 (cấu hình) không thuộc key nào (R-08-10-1).

## Máy trạng thái

```
(—) --PostService / PostPayment / PostCompensation / PostDiscount--> GD.DaGhi     (Page 1..CF-08)
GD.DaGhi --CancelTransaction (cùng ngày hệ thống)--> GD.DaHuy       gốc: Page 100, ReferentType Cancel; sinh MỘT giao dịch đảo dấu (Page 100, ReferentType CreateCancel)
GD.DaHuy: bất biến (không huỷ lại, không chuyển).
```

Sổ cái CHỈ GHI THÊM: không có thao tác sửa / xoá. Số dư Folio / bill / đơn = SUM `Total` (tính ra, không lưu): dương khách còn nợ, âm khách thừa tiền, 0 sạch.

## Khung chung của mọi lệnh ghi TIỀN (TX-05 ghi · TX-07 huỷ)

1. Hình dạng `RequestId` → tra `CommandRequest`: `OK` ⇒ trả kết quả cũ (`ERR-DUP`); `ERR-STATE` ⇒ đúng câu cũ.
2. Kiểm đầu vào độc lập giao diện (số tiền, độ dài lý do, `ExpectedDate` có mặt) — sai ⇒ lỗi theo ô, không lấy khoá, không lưu.
3. Thời hạn khoá = `Hotel.GateRunTimeoutSeconds` (mặc định 60) + 5 giây.
4. Giao dịch `ReadCommitted`: (1) khoá CHIA SẺ `TimeSystem` và đọc ngày hệ thống → (2) so `ExpectedDate` (lệch ⇒ `ERR-DAY`) → (3) khoá `Reservation` ĐỘC QUYỀN (mọi lệnh ghi tiền, #100) → (4) khoá CHIA SẺ `Shift` của người ghi (chỉ khi có giao dịch Payment) → (5) khoá ĐỘC QUYỀN giao dịch gốc theo `Id` TĂNG DẦN (huỷ, điều chỉnh) → kiểm → ghi → nhật ký → `CommandRequest` OK.
5. `ERR-STATE` lưu `CommandRequest` ở giao dịch RIÊNG; `ERR-BUSY` · `ERR-DAY` · `ERR-INPUT` và mọi từ chối khác KHÔNG lưu (sửa rồi gửi lại vẫn chạy).
6. Không có trạng thái ghi một phần: lỗi ở bất kỳ phần nào thì cả giao dịch hoàn lại.

Bỏ qua ở đợt 1 (fail-closed với tiền / ca / ngày): kiểm hoá đơn MOD-09 (#34), phân bổ phiếu thu công nợ (#32), EV-05 / EV-06 (RoomPlan #29, Stock #38), EV-26, kiểm đóng ngày NA (#24 đợt 2), Housekeeping.

## PostService (K13)
Kiểm đầu vào (giá, chiết khấu, lý do giá) → TX-05 { khoá → dịch vụ Revenue, Sử dụng, không mã gán đặc biệt / giảm giá (`SERVICE_ROUTE`) → Folio chưa đóng sổ, trang 1..CF-08 → phòng phát sinh (`RequireRoom`) → số lượng ≤ CF-43 (hoặc dòng sản phẩm) → `FolioMath.Compute` → INSERT `Transaction` (ShiftId trống, PaymentRef trống, PostMode 0) + `TransactionItem` → nhật ký `PostService` → `CommandRequest` }.

## PostCompensation / PostDiscount (K13)
Đền bù: CF-29 Bật ⇒ ERR-STATE → dịch vụ `COMPENSATION` → đơn còn phòng-đơn Giữ chỗ / Đang ở → trần = số dư DƯƠNG của bill (khoá Reservation ĐỘC QUYỀN) → INSERT `Quantity` −1.
Giảm giá: dịch vụ `IsDiscountTrans` còn hiệu lực theo ngày hệ thống → (phần trăm) cơ sở = tổng `Total` Revenue của bill dưới khoá độc quyền → INSERT `Quantity` −1; số giảm vượt số khách còn nợ chỉ CẢNH BÁO (không chặn).

## PostPayment (K15)
Loại theo nút (Payment 0 · Deposit 1 · Refund 2 · Receivable 3) → dịch vụ Payment đúng loại → `PaymentRef` theo `RequirePaymentRef` → Receivable: đối tác khác mặc định → cảnh báo mềm trùng mã → `IsCash` ⇒ ca MỞ của người ghi (`CA_CHUA_MO` / `CA_CHO_DUYET`; ca đóng giữa chừng ⇒ ERR-STATE) → trần theo BILL (Refund không làm bill dương VÀ không vượt tiền thật đã thu ròng của bill — MỘT cửa kiểm `EnsureRefundAllowed`, A-232; Receivable không làm bill âm) → INSERT (Total ÂM trừ Refund, `ShiftId` = ca đó) → nhật ký `PostPayment`.

## CancelTransaction (K16)
Kiểm 1..200 giao dịch + lý do → TX-07 { khoá → GATE-07 từng giao dịch (chưa huỷ · đúng ngày hệ thống · Folio chưa đóng sổ trừ `CANCEL_FEE` của phòng-đơn Cancel / NoShow cùng ngày (Folio phòng: phòng của Folio; sổ quỹ chung: phòng PHÁT SINH phí; dòng `PostMode` 1 không miễn) · không còn dòng điều chỉnh · Receivable không có phân bổ của phiếu thu chưa đảo (R-08-11-39) · công nợ đối tác sau huỷ không âm, cộng gộp theo đối tác (R-08-11-54, `DEBT_NEGATIVE_AFTER_CANCEL`, Folio #86)) — MỘT vướng ⇒ từ chối CẢ lệnh → cờ `HasRealCash` → INSERT giao dịch đảo dấu (+ dòng sản phẩm đối trừ) → UPDATE đúng ba cột của gốc (`Page` → 100, `ReferentId`, `ReferentType` Cancel) → nhật ký `CancelTransaction` → `CommandRequest` }. Dòng đảo dấu của giao dịch tiền mặt thuộc ca của NGƯỜI HUỶ (R-10-02-19).

## SavePageInfo / ClearPageInfo (F-08-01)
`SavePageInfo` (TX-26): khoá Reservation CHIA SẺ + khoá ĐỘC QUYỀN dòng FolioPageInfo của bill, KHÔNG khoá TimeSystem; Folio đóng sổ ⇒ ERR-STATE; so `ExpectedUpdatedDate`; sáu ô trống ⇒ xoá dòng. `ClearPageInfo` (TX-27): khoá Reservation ĐỘC QUYỀN; xoá mọi dòng của đơn.

## SaveSetting (F-08-10)
Không TX-05 (không khoá TimeSystem), khoá ĐỘC QUYỀN dòng FolioSetting: so `ExpectedUpdatedDate` → giảm `MaxPage` dưới trang đang dùng ⇒ `MAX_PAGE_IN_USE` → INSERT / UPDATE `FolioSetting` → nhật ký «trường: cũ → mới».

## ĐỢT 2 (A-111) — ghi tiền thêm: MoveTransaction · PostPaymentOnBehalf · PostPaymentAllBills; đọc: ReceiptView · ReceiptPrint · CheckoutCondition

## MoveTransaction (K17)
Kiểm 1..200 giao dịch, kiểu, ghi chú → TX-07 { khoá TimeSystem S → Reservation **X** → giao dịch gốc X (Id tăng dần) → GATE-07 từng giao dịch (hiệu lực, cùng bill nguồn, Folio nguồn / đích chưa đóng sổ, chưa điều chỉnh sau đóng, đủ dòng điều chỉnh đi kèm) → kiểm DẤU mọi bill bị chạm (Refund không dương, đền bù không âm theo Id) → tiền thật đã thu của bill bị chạm không âm và thấp hơn trước (A-235, R-08-05-12 (c); SIGN_RULE «Chuyển làm tiền thật …») → đổi Page / FolioReservationRoomId; chuyển Folio thì giao dịch thanh toán đổi thêm phòng được tính tiền (UseReservationRoomId, RoomId = phòng đích; sổ quỹ chung = trống) (ShiftId, tiền, ngày KHÔNG đổi) → tổng Balance đơn trước = sau (lệch ⇒ FolioAbortException hoàn lại) → nhật ký → CommandRequest }. Một giao dịch vướng ⇒ từ chối CẢ lệnh, BlockedIds. EV-07 không phát.

## SplitPayment (K17, «Chia cho các phòng»)
`(gốc GD.DaGhi) → GD.DaHuy + một dòng đảo (Page 100, ReferentType Split)` và `(—) → GD.DaGhi` cho từng phần. Kiểm 1..50 phần (dương, tròn đồng, mỗi bill một) → TX-07 { khoá TimeSystem S → Reservation **X** → giao dịch gốc X → phiếu thu / cọc còn hiệu lực, chưa điều chỉnh → tổng phần ≤ phiếu → Folio nguồn / đích chưa đóng sổ, trang hợp lệ, hoá đơn → kiểm DẤU bill theo Id sau khi ghi → tiền thật đã thu của bill không âm và thấp hơn trước (A-235; SIGN_RULE «Chia làm tiền thật …») → ghi dòng đảo + các phần (và phần ở lại), gốc sang trang 100 → tổng Balance đơn không đổi → nhật ký `SplitPayment` → CommandRequest }. Không đòi ca mở, không đổi ngày / ca. Báo cáo thu chi bỏ cặp Split; niêm phong ngày bỏ dòng PostMode Split.

## PostPaymentOnBehalf (K15, PAY_ON_BEHALF)
Dùng chung lõi PostPayment (RunPaymentCoreAsync, Kind 0, khoá Reservation X từ đầu): lý do 1..500 → Note + nhật ký; số dư bill đọc DƯỚI khoá phải > 0 (BILL_NO_DEBT) và số tiền ≤ số dư (ONBEHALF_CAP); IsCash ⇒ ca mở của CHÍNH người ghi.

## PostPaymentAllBills (K15, PAY_ALL_BILLS)
Kiểm danh sách (1..200, MỖI bill MỘT cặp, số dư kỳ vọng ≠ 0, dịch vụ đúng loại) → TX-05 { khoá Reservation X → Folio mở + trang hợp lệ cho MỌI bill → PaymentRef → ca (IsCash) → số dư thật = kỳ vọng (lệch ⇒ ERR-STATE) → bill dư ÂM: trần hoàn theo BILL (`EnsureRefundAllowed`, A-232; một bill vướng ⇒ từ chối CẢ lệnh `REFUND_CAP`, chưa ghi dòng nào) → mỗi bill MỘT dòng Total = −số dư → kiểm lại mọi bill = 0 (lệch ⇒ hoàn lại) → nhật ký → CommandRequest }.

## ReceiptView / ReceiptPrint / CheckoutCondition (chỉ đọc; ReceiptPrint ghi MỘT dòng adm.Log)
ReceiptView: giao dịch hiệu lực (Page ≠ 100), nhóm theo loại dịch vụ, số cuối theo D89. ReceiptPrint: kiểm Folio / trang rồi MỘT dòng nhật ký không dữ liệu cá nhân. CheckoutCondition: IFolioCheckoutGate (GATE-03 / GATE-04) ở chế độ xem trước. IFolioBalanceView (VW-06, VW-22, DC-16) và IFolioCheckoutGate được công bố trong tiến trình cho Reservation #28 đợt 3.

## ĐỢT 3 (A-136) — K14 `PostRoomCharge` · M7 (K13 theo lô) · K19 `AdjustTransaction` · khoá phòng-đơn

Máy trạng thái giao dịch KHÔNG đổi: mọi dòng mới đi `(—) → GD.DaGhi`. Dòng của K19 mang `PostMode` 1 ở sổ quỹ chung, KHÔNG huỷ / chuyển / điều chỉnh một phần (ĐÃ BỎ 2026-12-23, Folio #55 / #68) được (R-08-08-22); sửa = một lần K19 bù.
Lô (`BatchOperation`, SM-09): `Running` → `Completed` · `CompletedWithErrors` · `StoppedByDayError`; Thử lại / Tiếp tục đưa CHÍNH lô về `Running` (DC-13).

**Khoá phòng-đơn (drift #28 đợt 3, A-134 / A-136 mục 4)** — thêm bước (3b) vào khung chung: sau khoá `Reservation`, khoá CHIA SẺ mọi `ReservationRoom` của đơn (một câu theo `IX_ReservationRoom_ReservationId`), RỒI mới nạp trạng thái phòng-đơn và INSERT. Thứ tự đầy đủ: TimeSystem(S) → Reservation(X; S chỉ khi lưu thông tin in trên bill) → ReservationRoom(S) → Shift(S) → Transaction(X, Id tăng dần) → Product (K59). Hoàn tác Check-in K10 / Check-out K07 lấy Reservation(X) → ReservationRoom(X) cùng chiều ⇒ không khoá vòng; giao dịch Folio và hoàn tác loại trừ nhau.

## PostRoomCharge (K14, F-08-06)
Xem trước (`RoomChargePreview`, chỉ đọc): biến thể → dịch vụ gán (thiếu ⇒ «Khách sạn chưa cấu hình dịch vụ [loại]») → phòng-đơn Checkin phù hợp (R-08-06-5…8) → lọc Tầng / Đơn (khớp đúng) / Loại thuê → báo giá cả tập một lượt (giá đêm · VW-08 giờ · VW-08 phụ phí; cắt giây; MinutesBlock; số truy vấn không tăng theo số phòng) → mã dòng TRUNG / THIEU_GIA / THIEU_MOC_GIO / CHUA_CO_GIO_RA → đếm chip, trang 50 (≤ 100), tập chọn «theo bộ lọc» + tổng tạm tính.
Commit: hình dạng (mã lô ≤ 48 không «#», ExpectedDate, trang, ghi chú, dòng không lặp, ≤ 1000; phạm vi đơn ≤ CF-10 ⇒ ERR-LIMIT) → phòng-đơn cùng khách sạn (khác ⇒ HOTEL_MISMATCH trước khi tạo lô) → sắp theo mã phòng-đơn → lô CF-10 dòng («RequestId#k») → MỖI dòng TX-05 riêng với khoá con «mã-lượt#k.n»: { khung chung (3b) → Checkin DƯỚI khoá → báo giá lại → TRUNG (dưới khoá; vi phạm `UX_Transaction_UseReservationRoomId_DateSystem_BindingCode` ⇒ TRUNG) → CHUA_CO_GIO_RA → lệch số tiền / cơ sở giá ⇒ CAN_XAC_NHAN_LAI → Folio DC-17 + trang → INSERT (Quantity 1, ShiftId trống, PostMode 0, ChargedToTime cho ROOM_HOUR / EAL_OUT) → nhật ký `PostRoomCharge` → CommandRequest OK của khoá con }. ERR-DAY ⇒ dừng lô; ERR-BUSY ⇒ dòng Lỗi, không dừng; lỗi hệ thống ở một dòng ⇒ dòng Lỗi ERR-ROW, không dừng, Thử lại được.

## PostServiceByRoom (M7, K13 theo lô)
Xem trước: từng dòng (phòng thuộc khách sạn → phòng-đơn Checkin (trong đơn khi có phạm vi) → dịch vụ doanh thu đang dùng, không mã gán đặc biệt → sản phẩm đã liên kết (BillType 1) → số lượng → trang) ⇒ Hợp lệ / Chặn kèm mã, số tiền giá niêm yết. Ghi: còn dòng Chặn ⇒ ROWS_BLOCKED (không tạo lô); đủ ⇒ lô `GHI_DICH_VU_THEO_SO_PHONG`, mỗi dòng gọi ĐÚNG `PostService` (K13) với khoá con, phòng-đơn phải còn Checkin DƯỚI khoá.

## Adjust (K19 `AdjustTransaction`, F-08-08)
Xem trước: điều kiện mở (phòng-đơn nhóm Cuối HOẶC thanh toán của ngày đã đóng) → bill mặc định (trang nhỏ nhất của MAIN số dư 0, không chứa cọc) → dòng đã tính + S theo bill + gợi ý dòng cân. Ghi: RequestId → hình dạng (lý do 1..500, mỗi gốc MỘT dòng, dòng cân dương) → TX-05 { TimeSystem(S) → ExpectedDate → Reservation(X) → ReservationRoom(S) → điều kiện mở → CF-10 (tính cả dòng cân) → Shift(S) khi có dòng tiền mặt → giao dịch gốc(X, Id tăng dần) → kế hoạch DƯỚI khoá: (a) gốc hợp lệ + Folio đóng sổ hoặc ngày đã đóng + số lượng / số tiền / % ≤ phần còn lại; (b) dịch vụ cho phép (cấm COMPENSATION / giảm giá / ROOM_HOUR / EAL_*); (c) thanh toán ngày đã đóng, chưa có đối ứng (có ⇒ ERR-STATE lưu), Receivable chưa phân bổ (#32), cờ tiền mặt thật → dòng cân đúng loại / mã tham chiếu / đối tác → bill trống trước, về ĐÚNG 0 sau → trần hoàn theo CẢ ĐƠN (`EnsureRefundAllowed`, A-232: phần hoàn CẦN để các bill bị chạm về 0 ≤ tiền thật đã thu ròng của mọi dòng đơn trừ trang 100 cộng các dòng không-phải-dòng-cân của lệnh, không min với số thừa của đơn; kiểm cả xem trước) → Product (K59) → INSERT mọi dòng (PostMode 1, MAIN, ngày hiện tại) → nhật ký `AdjustTransaction` (mỗi dòng + một dòng của lần điều chỉnh) → CommandRequest }. Một bill khác 0 ⇒ không ghi gì.
