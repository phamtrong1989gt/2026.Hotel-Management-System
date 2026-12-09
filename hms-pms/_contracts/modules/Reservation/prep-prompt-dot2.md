# prep-prompt — Reservation ĐỢT 2 (dev chốt 2026-12-01, A-113) — BỔ SUNG cho `prep-prompt.md` (đợt 1, A-104)

> Đợt 1 ĐÃ xong (21 endpoint, sso-095 đã chạy). Đợt 2 MỞ RỘNG module cùng tên `Reservation` (cùng controller, cùng spec, FE `features/main/reservation`). Nguồn chuẩn: `F-06-04`, `F-06-06`, `F-06-07`, `F-06-08` (đã `[dev duyệt 2026-11-21]`). Quy tắc chung đợt 1 (H1, RequestId, khoá, applock tồn phòng, A-109) VẪN ÁP.

```
Module: Reservation   (spec = thư mục = controller = Reservation; route api/main/Reservation; FE features/main/reservation) — MỞ RỘNG
Bảng: Reservation, ReservationRoom, ReservationRoomPrice, ReservationRoomCustomer, RoomMoveHistory → ĐÃ CÓ (dùng lại; KHÔNG đổi cột / EF). KHÔNG tạo BatchOperation / BatchOperationItem (đợt 4).

── MÀN HÌNH ── (mục Giao diện đã duyệt của bốn chức năng; CHỈ các màn sau)
F-06-04 sửa đơn (trong hộp đơn F-06-01: thông tin người đặt, ghi chú, đổi ngày nhận / trả, thêm phòng, đổi nhóm nguồn khách, đổi đối tác, đổi loại phòng, xác nhận đặt phòng) · F-06-06 hộp đổi phòng · F-06-07 hộp Check-out (xác nhận kèm bill còn số dư, giờ rời thực) · F-06-08 hộp Huỷ / NoShow MỘT phòng-đơn (phí huỷ).

DEV CHỐT (A-113)
1. ĐỢT 2 = F-06-04, F-06-06, F-06-07, F-06-08 (một phòng-đơn). KHÔNG làm: F-06-11 (huỷ / NoShow hàng loạt, lô), F-06-12, F-06-13 (đợt 4), F-06-10 / 14 / 15 hoàn tác (đợt 3). Prompt 28 giữ `chua-sinh`.
2. Check-out (F-06-07) gọi `IFolioCheckoutGate` (GATE-03 / GATE-04) và `IFolioBalanceView` của Folio #31 (đã có, trong tiến trình) — KHÔNG đọc thẳng bảng `Transaction`; kiểm hoá đơn (#34 tạm dừng) ghi chú, bỏ qua.
3. OQ-M06-064: thiếu giá tiền giờ ⇒ KHÔNG cho nhập tay (R-06-07-36). OQ-M06-043: trả phòng 0 đêm không tự tính tiền phòng (hộp nhắc). OQ-M06-018: `Note` phòng-đơn 1000 ký tự. Các OQ khác theo mặc định đang dùng ở tệp chức năng.
4. Phí huỷ (F-06-08) = dịch vụ thường do lễ tân nhập số tiền, ghi qua Folio (dùng lệnh ghi dịch vụ của Folio trong cùng giao dịch, dịch vụ gán mã `CANCEL_FEE`) — đọc F-06-08 + F-08-02 R-08-02-5; nếu Folio chưa mở đường gọi trong tiến trình thì thêm interface hẹp ở Folio (điểm nối, ghi SHARED_FILES) — KHÔNG ghi thẳng `Transaction` từ Reservation.
5. Đổi phòng (F-06-06): ghi `RoomMoveHistory`, giữ giao dịch và giá các đêm đã qua; kiểm tồn phòng như đợt 1 (applock / khoá trước đọc tồn, A-109).
6. Sự kiện (EV-…) phát qua `IEventPublisher` trong tiến trình nếu đặc tả đòi; chưa có bên nhận thì không sao. Kiểm của đóng ngày (#24 đợt 2 chạy song song) KHÔNG làm ở đây.
7. Quyền: theo tệp luồng §3 cho K của bốn chức năng (tên `Reservation/<Action>`, R67 / R74); script SSO `2026-12-01_sso-101_reservation-dot-2.sql` (chỉ đăng ký hành động mới, KHÔNG cấp quyền).
8. Test hành vi + đột biến cho mọi nhánh trạng thái / tiền / tồn phòng (lessons #29): Check-out chặn khi bill còn dư / thiếu đêm (qua cổng Folio), đổi phòng tồn phòng, huỷ có phí, IDOR khách sạn khác, RequestId / ERR-DUP / ERR-STATE, ExpectedUpdatedDate.
9. Màn phức tạp ⇒ HOÃN UI/UX, ghi nợ; luật bố cục lõi 7.2.
10. Hai lượt `pt-dev` (`spec,be` rồi `fe`), một review. Chạy SONG SONG với #27 và #24 đợt 2 — mọi tệp nối chung giữ khoá `--file`; owner `Reservation`.
11. Không thêm màn / tính năng nào khác.
```
- Mẫu: chính Reservation đợt 1 + Folio (gọi cổng); `module-outline.mjs Reservation` / `Folio`.
