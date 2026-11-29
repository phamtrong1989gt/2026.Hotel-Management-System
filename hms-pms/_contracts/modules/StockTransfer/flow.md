# Flow — StockTransfer (K58 `TransferStock`, F-12-07)

Nguồn: F-12-07 «Luồng chính» + R-12-07-16…19, -22. Phiếu chỉ ghi thêm (`— → SK.DaGhi`), không máy trạng thái.

## CreateStockTransfer

1. Hình dạng `RequestId` (trống / > 64 ⇒ lỗi dưới ô `RequestId`).
2. Tra `CommandRequest` (khách sạn, `RequestId`): `OK` ⇒ trả kết quả cũ (`ERR-DUP`, không ghi); `ERR-STATE` ⇒ đúng câu cũ.
3. `ExpectedDate` thiếu / không phải ngày thuần, hoặc `ExpectedStock` thiếu ⇒ `ERR-INPUT` (không lấy khoá).
4. Đọc `Hotel.GateRunTimeoutSeconds` (mặc định 60) ⇒ thời hạn khoá = giá trị + 5 giây.
5. Giao dịch TX-28:
   1. Khoá chia sẻ hàng `TimeSystem`, đọc ngày: trống ⇒ `NO_SYSTEM_DATE`; khác `ExpectedDate` ⇒ `ERR-DAY`.
   2. Khoá độc quyền hàng `Product` (bỏ qua khi chưa chọn sản phẩm — lỗi «Vui lòng chọn sản phẩm.»).
   3. Kiểm theo R-12-07-9: sản phẩm → kho nguồn → kho đích → hai kho khác nhau → số lượng; rồi ghi chú ≤ 500.
   4. Tồn S của sản phẩm ở kho nguồn tại ngày hệ thống: S ≠ `ExpectedStock` ⇒ `ERR-STATE`; S < `Quantity` ⇒ chặn.
   5. INSERT `StockTransfer`.
   6. INSERT dòng `Export` (kho nguồn) ⇒ tính tồn kho đó, < 0 ⇒ phát EV-13.
   7. INSERT dòng `Import` (kho đích) ⇒ tính tồn kho đó, < 0 ⇒ phát EV-13.
   8. Nhật ký thao tác `TransferStock`; INSERT `CommandRequest` `OK`.
6. `ERR-STATE`: lưu `CommandRequest` `ERR-STATE` ở giao dịch riêng (lần gửi song song cùng `RequestId` đã `OK` ⇒ phát lại kết quả đó).
7. Chờ khoá quá hạn ở 5.1 / 5.2 ⇒ rollback, `ERR-BUSY`, không lưu. Lỗi khác ⇒ rollback toàn bộ, lỗi chung.

## Giao diện (M2)

Mở hộp: sinh mã, khôi phục lần chờ (theo người dùng + khách sạn), đọc `GetFormContext` (giữ `ExpectedDate`), điền sẵn Kho chính. Đổi sản phẩm / kho ⇒ `GetStock` (giữ `ExpectedStock` = tồn kho nguồn đã hiện).

Bấm «Chuyển kho», chọn mã theo thứ tự: (1) mã hộp đang giữ mà còn đang chờ — giữ cả khi đổi nội dung; (2) lần chờ trong kho có một dấu nội dung trùng (hộp mở lại / tải lại trang), hộp giữ mã đó chừng nào còn chờ; (3) mã của hộp (sinh khi mở hộp / sau lần khép). Ghi dấu dưới mã TRƯỚC khi gọi. `OK` / `ERR-DUP` / `ERR-STATE` ⇒ khép lần chờ. Từ chối rõ (lỗi theo ô, `ERR-BUSY`, `ERR-DAY`, `ERR-INPUT`, `NO_SYSTEM_DATE`) ⇒ trừ lần gửi đó, hết lần chưa rõ thì bỏ lần chờ; mất phản hồi / lỗi chung ⇒ giữ. `ERR-DUP` ⇒ đóng hộp CHỈ khi hộp này đã gửi mã đó, phiếu mang ngày hệ thống hiện tại và trùng nội dung; còn lại giữ hộp, cảnh báo nêu phiếu (khác nội dung thì nói rõ chưa ghi). `ERR-DAY` + «Dùng ngày mới» ⇒ đọc lại ngày và tồn, không đụng lần chờ.
