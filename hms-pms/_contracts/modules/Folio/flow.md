# Flow — Folio (K13 `PostService` · K15 `PostPayment` · K16 `CancelTransaction`; F-08-01, 02, 03, 04, 10 — ĐỢT 1, A-110)

Nguồn: F-08-01…04 «Luồng chính» + R-08-02-18…20, R-08-03-21…23, R-08-04-23 / 24 + `16_NEW_BusinessFlow.md` K13, K15, K16, §3. Trạng thái giao dịch (`GD.*`): `GD.DaGhi` (hiệu lực) · `GD.DaHuy` (gốc và giao dịch đảo dấu đều ở trang 100; KHÔNG có key đi ra) — suy từ `Page` / `ReferentType`, KHÔNG lưu cột trạng thái.
K18 `ReplaceTransaction` (Huỷ và ghi lại) KHÔNG làm ở đợt 1. F-08-10 (cấu hình) không thuộc key nào (R-08-10-1).

## Máy trạng thái

```
(—) --PostService / PostPayment / PostCompensation / PostDiscount / AdjustPartial--> GD.DaGhi     (Page 1..CF-08)
GD.DaGhi --CancelTransaction (cùng ngày hệ thống)--> GD.DaHuy       gốc: Page 100, ReferentType Cancel; sinh MỘT giao dịch đảo dấu (Page 100, ReferentType CreateCancel)
GD.DaHuy: bất biến (không huỷ lại, không chuyển).
```

Sổ cái CHỈ GHI THÊM: không có thao tác sửa / xoá. Số dư Folio / bill / đơn = SUM `Total` (tính ra, không lưu): dương khách còn nợ, âm khách thừa tiền, 0 sạch.

## Khung chung của mọi lệnh ghi TIỀN (TX-05 ghi · TX-07 huỷ)

1. Hình dạng `RequestId` → tra `CommandRequest`: `OK` ⇒ trả kết quả cũ (`ERR-DUP`); `ERR-STATE` ⇒ đúng câu cũ.
2. Kiểm đầu vào độc lập giao diện (số tiền, độ dài lý do, `ExpectedDate` có mặt) — sai ⇒ lỗi theo ô, không lấy khoá, không lưu.
3. Thời hạn khoá = `Hotel.GateRunTimeoutSeconds` (mặc định 60) + 5 giây.
4. Giao dịch `ReadCommitted`: (1) khoá CHIA SẺ `TimeSystem` và đọc ngày hệ thống → (2) so `ExpectedDate` (lệch ⇒ `ERR-DAY`) → (3) khoá `Reservation` (ĐỘC QUYỀN khi Refund / Receivable / đền bù / giảm giá phần trăm) → (4) khoá CHIA SẺ `Shift` của người ghi (chỉ khi có giao dịch Payment) → (5) khoá ĐỘC QUYỀN giao dịch gốc theo `Id` TĂNG DẦN (huỷ, điều chỉnh) → kiểm → ghi → nhật ký → `CommandRequest` OK.
5. `ERR-STATE` lưu `CommandRequest` ở giao dịch RIÊNG; `ERR-BUSY` · `ERR-DAY` · `ERR-INPUT` và mọi từ chối khác KHÔNG lưu (sửa rồi gửi lại vẫn chạy).
6. Không có trạng thái ghi một phần: lỗi ở bất kỳ phần nào thì cả giao dịch hoàn lại.

Bỏ qua ở đợt 1 (fail-closed với tiền / ca / ngày): kiểm hoá đơn MOD-09 (#34), phân bổ phiếu thu công nợ (#32), EV-05 / EV-06 (RoomPlan #29, Stock #38), EV-26, kiểm đóng ngày NA (#24 đợt 2), Housekeeping.

## PostService (K13)
Kiểm đầu vào (giá, chiết khấu, lý do giá) → TX-05 { khoá → dịch vụ Revenue, Sử dụng, không mã gán đặc biệt / giảm giá (`SERVICE_ROUTE`) → Folio chưa đóng sổ, trang 1..CF-08 → phòng phát sinh (`RequireRoom`) → số lượng ≤ CF-43 (hoặc dòng sản phẩm) → `FolioMath.Compute` → INSERT `Transaction` (ShiftId trống, PaymentRef trống, PostMode 0) + `TransactionItem` → nhật ký `PostService` → `CommandRequest` }.

## AdjustPartial (K13)
TX-05 { khoá → khoá giao dịch gốc → mọi gốc hợp lệ (Revenue dương, không điều chỉnh / giảm giá / đền bù / phí huỷ) cùng MỘT bill → số lượng còn lại DƯỚI khoá → `quantity` · `products` · `percent` · `amount` (phân bổ phần dư lớn nhất có chặn trần) → INSERT dòng điều chỉnh (`Quantity` ÂM, `ReferentId` = gốc, `ReferentType` Edit) → nhật ký → `CommandRequest` }. Gốc KHÔNG đổi.

## PostCompensation / PostDiscount (K13)
Đền bù: CF-29 Bật ⇒ ERR-STATE → dịch vụ `COMPENSATION` → đơn còn phòng-đơn Giữ chỗ / Đang ở → trần = số dư DƯƠNG của bill (khoá Reservation ĐỘC QUYỀN) → INSERT `Quantity` −1.
Giảm giá: dịch vụ `IsDiscountTrans` còn hiệu lực theo ngày hệ thống → (phần trăm) cơ sở = tổng `Total` Revenue của bill dưới khoá độc quyền → INSERT `Quantity` −1; số giảm vượt số khách còn nợ chỉ CẢNH BÁO (không chặn).

## PostPayment (K15)
Loại theo nút (Payment 0 · Deposit 1 · Refund 2 · Receivable 3) → dịch vụ Payment đúng loại → `PaymentRef` theo `RequirePaymentRef` → Receivable: đối tác khác mặc định → cảnh báo mềm trùng mã → `IsCash` ⇒ ca MỞ của người ghi (`CA_CHUA_MO` / `CA_CHO_DUYET`; ca đóng giữa chừng ⇒ ERR-STATE) → trần theo BILL (Refund không làm bill dương; Receivable không làm bill âm) → INSERT (Total ÂM trừ Refund, `ShiftId` = ca đó) → nhật ký `PostPayment`.

## CancelTransaction (K16)
Kiểm 1..200 giao dịch + lý do → TX-07 { khoá → GATE-07 từng giao dịch (chưa huỷ · đúng ngày hệ thống · Folio chưa đóng sổ trừ `CANCEL_FEE` của phòng-đơn Cancel / NoShow cùng ngày · không còn dòng điều chỉnh) — MỘT vướng ⇒ từ chối CẢ lệnh → cờ `HasRealCash` → INSERT giao dịch đảo dấu (+ dòng sản phẩm đối trừ) → UPDATE đúng ba cột của gốc (`Page` → 100, `ReferentId`, `ReferentType` Cancel) → nhật ký `CancelTransaction` → `CommandRequest` }. Dòng đảo dấu của giao dịch tiền mặt thuộc ca của NGƯỜI HUỶ (R-10-02-19).

## SavePageInfo / ClearPageInfo (F-08-01)
`SavePageInfo` (TX-26): khoá Reservation CHIA SẺ + khoá ĐỘC QUYỀN dòng FolioPageInfo của bill, KHÔNG khoá TimeSystem; Folio đóng sổ ⇒ ERR-STATE; so `ExpectedUpdatedDate`; sáu ô trống ⇒ xoá dòng. `ClearPageInfo` (TX-27): khoá Reservation ĐỘC QUYỀN; xoá mọi dòng của đơn.

## SaveSetting (F-08-10)
Không TX-05 (không khoá TimeSystem), khoá ĐỘC QUYỀN dòng FolioSetting: so `ExpectedUpdatedDate` → giảm `MaxPage` dưới trang đang dùng ⇒ `MAX_PAGE_IN_USE` → INSERT / UPDATE `FolioSetting` → nhật ký «trường: cũ → mới».
