# prep-prompt — Folio ĐỢT 2 (dev chốt 2026-12-01, A-111) — BỔ SUNG cho `prep-prompt.md` (đợt 1, A-110)

> Đợt 1 ĐÃ xong (BE 16 endpoint + FE, `sso-098` đã chạy). Đợt 2 MỞ RỘNG module cùng tên `Folio` (cùng controller, cùng spec, cùng thư mục FE `features/main/folio`). Nguồn chuẩn: `F-08-05`, `F-08-07`, `F-08-09`, và các phần còn hoãn của `F-08-03` (M11, M12) và `F-08-04` (M14, K18), đã `[dev duyệt 2026-11-21]`. Quy tắc chung của đợt 1 (A-110: H1, RequestId, khoá, ca, đếm mù A-108, ghi tiền có test hành vi + đột biến) VẪN ÁP.

```
Module: Folio   (spec = thư mục = controller = Folio; route api/main/Folio; FE features/main/folio) — MỞ RỘNG, không tạo module mới
Bảng: Transaction, TransactionItem, FolioPageInfo, FolioSetting → ĐÃ CÓ (dùng lại, KHÔNG đổi cột / EF). KHÔNG tạo BatchOperation / BatchOperationItem / PartnerReceiptAllocation.

── MÀN HÌNH ── (mục Giao diện đã duyệt của từng chức năng; CHỈ các màn sau)
M15 hộp Chuyển trang · M16 hộp Chuyển FOLIO (F-08-05) · M20 hộp phiếu thanh toán Folio — xem trước + IN (F-08-07) · M24 khối «Điều kiện trả phòng» trên thẻ Folio (F-08-09) · M11 hộp Thanh toán thay khách bỏ đi · M12 hộp Thanh toán các bill còn số dư (F-08-03) · M14 hộp Huỷ và ghi lại (F-08-04). KHÔNG dựng M7, M17–M19, M21–M23 (đợt 3).

DEV CHỐT (A-111)
1. ĐỢT 2 = F-08-05, F-08-07, F-08-09 (phần dưới) + M11, M12 + M14 (K18 `ReplaceTransaction`). Đợt 3 = F-08-06, F-08-08 + M7 KHÔNG làm. Prompt 31 giữ `chua-sinh`.
2. F-08-09 CHỈ làm: công bố số dư / bill (VW-06, VW-22) dưới dạng dịch vụ trong tiến trình (interface đặt trong module PMS để module khác gọi — Reservation #28 đợt 3 sẽ gọi cho Check-out; KHÔNG sửa Reservation để gọi nó ở đợt này) · hàm «đơn hoàn tất» (DC-16: mọi bill của mọi Folio của đơn bằng 0) · kiểm điều kiện trả phòng cho GATE-03 và GATE-04 · khối M24 «Điều kiện trả phòng» trên thẻ Folio (quyền `Folio/CheckoutCondition`). Các cổng GATE-05, 06, 10, 12 và kiểm NA (kể cả NA-34 niêm phong lệch) KHÔNG làm (chờ module chủ #24 đợt 2, #29, #34 …): ghi chú và backlog.
3. EV-07 (chuyển trang / Folio) và mọi sự kiện: KHÔNG phát (chưa có bên nhận / hộp sự kiện lõi). Kiểm GATE-07 như đợt 1 (hoá đơn #34 chưa có ⇒ ghi chú, bỏ qua; đóng sổ Folio vẫn kiểm).
4. In phiếu = hộp in của trình duyệt (không PDF phía máy chủ); lệnh `ReceiptPrint` chỉ ghi MỘT dòng nhật ký `adm.Log` (không dữ liệu cá nhân trong nhật ký); phiếu KHÔNG phải hoá đơn.
5. Quyền đợt 2 (tên theo đặc tả, tôi đã chốt): `Folio/MoveTransaction` (một quyền cho cả chuyển trang lẫn chuyển Folio) · `Folio/ReceiptView` · `Folio/ReceiptPrint` · `Folio/CheckoutCondition` · `Folio/PostPaymentOnBehalf` · `Folio/PostPaymentAllBills` · `Folio/ReplaceTransaction`. Nhạy cảm (`PostPaymentOnBehalf`, `PostPaymentAllBills`, `ReplaceTransaction`, `MoveTransaction`) khai `default: deny` nếu khung hỗ trợ. Script SSO MỚI `2026-12-01_sso-099_folio-dot-2.sql` (đăng ký thêm các hành động mới; KHÔNG cấp quyền; KHÔNG chạy SQL — điều phối chạy).
6. Dọn nợ đợt 1 (nhỏ, cùng lượt): (a) `GetTransaction` / điều chỉnh trả SỐ LƯỢNG CÒN LẠI theo sản phẩm (và theo giao dịch) để hộp điều chỉnh hiện đúng; (b) `FolioOverviewDTO` thêm số bill có thông tin khách (G5) để mục xoá thông tin khách khoá đúng; (c) khi GATE-07 vướng, trả danh sách mã giao dịch vướng (G4) để hộp huỷ đánh dấu đỏ; FE dùng cả ba.
7. FE: thêm MỘT nút «Mở Folio» ở hộp đơn của Đặt phòng (`features/main/reservation`, tệp của #28) mở màn Folio của đơn đó (chỉ khi người dùng có `Folio/Index`); giữ màn chọn đơn hiện tại; chỉ sửa đúng điểm nối, ghi vào SHARED_FILES + DEVIATIONS.
8. Thao tác nhiều giao dịch (chuyển, huỷ-và-ghi-lại, thanh toán các bill): nguyên tử (một dòng vướng ⇒ không ghi gì), khoá theo thứ tự đã dùng ở đợt 1 (TimeSystem(S) → Reservation(S/X) → Shift(S) → Transaction(X, Id tăng dần)); kiểm tổng Balance đơn trước = sau ở chuyển trang / Folio.
9. Idempotency: RequestId / CommandRequest như đợt 1 (lessons #22); mọi nhánh tiền MỚI có test hành vi + đột biến (lessons #29): trần, dấu, cổng ca, IDOR khách sạn khác, ERR-DUP.
10. Màn phức tạp ⇒ HOÃN UI/UX, ghi nợ thêm vào `ui-debt.md`; luật bố cục lõi 7.2 (UL22 / UL24 / UL10).
11. Hai lượt agent `pt-dev` (`spec,be` rồi `fe`), một review (không đọc lại khi chỉ còn lỗi nhỏ). BE chạy trước; FE chỉ khi BE xanh.
12. Không thêm màn / tính năng nào khác.
```
- Quy ước dự án: `_contracts/_architecture/_session/conventions.md`; bài học `_contracts/_plan/lessons.md` (đặc biệt #3, #13, #18, #22, #26, #29).
- Mẫu: chính module Folio đợt 1 (`FolioService*.cs`, `features/main/folio`) — dùng `module-outline.mjs Folio` thay vì đọc cả tệp.
