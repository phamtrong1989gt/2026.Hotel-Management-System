# Nợ UI/UX — Folio (#31, đợt 1)

> Ghi theo DEV CHỐT 10 (A-110): màn phức tạp HOÃN UI/UX — dựng bản cơ bản bằng `ux/kinds` + control có sẵn, KHÔNG CSS riêng. Số đo thật ghi ở Bước 5 (sau lượt FE).

| Mã | Màn | Nợ | Ghi chú |
|---|---|---|---|
| UI-08-01-1 | M1 Màn Folio của đơn (fullscreen) | Khung 1·2 (thẻ Folio bên trái, thẻ Trang + bảng giao dịch nhóm theo loại dịch vụ bên phải), sáu ô tổng hợp, dải ngày trễ, tự làm mới 20 / 5 giây | Khung `master-detail-dialog` fullscreen chưa có mẫu biên dịch sống ⇒ dựng bằng `g-form-sections` + bảng (cùng nợ UI-06-01-1 của Reservation) |
| UI-08-02-1 | M5 Thêm giao dịch dịch vụ (xl) | Danh sách dịch vụ theo nhóm loại, bảng sản phẩm cho dịch vụ `BillType` 1, các ô tổng tính lại tức thời, LƯU & THÊM MỚI | Hộp lớn nhiều khối |
| UI-08-03-1 | M10 Hộp thanh toán (lg) | Bốn loại theo nút, nút «Tính số dư về 0», hiện số dư hiện tại và sau khi ghi, cảnh báo mềm trùng mã tham chiếu | Hộp phức tạp |
| UI-08-04-1 | M13 Huỷ giao dịch (lg) | Danh sách giao dịch + tổng giá trị huỷ + ô «Có trả hoặc nhận tiền mặt thật» theo từng giao dịch thuộc ca đã chốt | — |
| UI-08-01-2 | Khoá nút theo trạng thái Folio | Nút ghi khoá khi Folio đóng sổ; ghi chú «làm ở đợt sau» cho M7, M11, M12, M14 | Máy chủ vẫn kiểm lại mọi điều kiện |
