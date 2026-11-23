---
part_of: MOD-02
file: 07_nghiem-thu_F09.md
kind: acceptance
function: M02-F09
read_first: 00_index.md
also_read: [04_F09_loai-dich-vu.md]
---
# MOD-02 Nghiệm thu M02-F09 Loại dịch vụ

| Mã | Cho trước | Khi | Thì | Quy tắc liên quan |
|---|---|---|---|---|
| AC-M02-068 | Hộp thoại thêm loại dịch vụ đang mở | Chọn `Nature` Revenue với `RequireRoom` true rồi Lưu; sau đó chọn `Nature` Payment | Với Revenue: ô `PaymentKind` ẩn và để trống, lưu được. Với Payment: ô `PaymentKind` hiện, mặc định Payment (0), chọn được Deposit, Refund, Receivable | BR-M02-056, BR-M02-057 |
| AC-M02-069 | Loại dịch vụ Payment không có giá trị `PaymentKind` (dữ liệu nạp thiếu cột); quản trị viên cần thêm một loại thanh toán mới | MOD-08 đọc loại dịch vụ thiếu `PaymentKind`; quản trị viên thêm loại dịch vụ `PaymentKind` Receivable | MOD-08 hiểu là Payment; loại Receivable thêm được bằng dữ liệu cấu hình, không đổi mã | BR-M02-060 |
| AC-M02-070 | Loại "Minibar" (`Nature` Revenue) có dịch vụ "MB01" đã phát sinh giao dịch; loại "Thẻ" (`Nature` Payment, `PaymentKind` Payment) có dịch vụ "Visa" đã phát sinh giao dịch | Ở "Minibar" đổi `Nature` sang Payment; riêng lần khác đổi `RequireRoom`; ở "Thẻ" đổi `PaymentKind` sang Deposit | Cả ba trường hợp bị chặn với "Không thể đổi vì đã có N bản ghi khác sử dụng; hãy tạo loại dịch vụ và dịch vụ mới với thuộc tính cần dùng", kèm danh sách bảng và số lượng | BR-M02-058, BR-M02-059 |
| AC-M02-071 | Loại dịch vụ mới tạo, chưa có dịch vụ nào | Đổi `Nature` từ Revenue sang Payment (chọn `PaymentKind`) rồi lưu; sau đó đổi `RequireRoom` | Lưu được cả hai lần vì DC-12 đếm bằng 0 | BR-M02-058 |
| AC-M02-072 | Loại dịch vụ Revenue `RequireRoom` true có dịch vụ đang gán cho `ROOM_DAY` | Đổi `RequireRoom` sang false rồi Lưu | Bị chặn với thông báo của BR-M02-059; dòng `HotelServiceBinding` vẫn hợp lệ | BR-M02-058, BR-M02-059 |
| AC-M02-073 | Hộp thoại thêm loại dịch vụ đang mở | Để trống `Nature` hoặc để trống `RequireRoom` rồi Lưu | Nút Lưu khoá; chọn đủ hai trường thì lưu được | BR-M02-056 |
| AC-M02-231 | Hộp thoại thêm loại dịch vụ đang mở | Chọn `Nature` Payment; chọn `Nature` Revenue | Chọn Payment thì `RequireRoom` điền sẵn false (đổi được; loại Đặt cọc giữ false vì cọc cấp đơn không gắn phòng); chọn Revenue thì `RequireRoom` không điền sẵn và Lưu khoá cho tới khi người dùng chọn | BR-M02-056, BR-M02-154 |
