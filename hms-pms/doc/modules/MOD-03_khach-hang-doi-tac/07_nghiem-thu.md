---
part_of: MOD-03
file: 07_nghiem-thu.md
kind: acceptance
read_first: 00_index.md
---
## 7. Điều kiện nghiệm thu

| Mã | Cho trước | Khi | Thì | Quy tắc liên quan |
|---|---|---|---|---|
| AC-M03-001 | Người dùng mở một chức năng bất kỳ của MOD-03; khách sạn B có bản ghi riêng | Mở chức năng và chọn khách sạn A; tạo một bản ghi rồi sửa nó; gửi lệnh ghi bản ghi của khách sạn A mang `HotelId` của khách sạn B | Hệ thống yêu cầu chọn khách sạn trước khi hiện dữ liệu và không cho đổi khách sạn ghi trong chức năng; bản ghi mới của bốn bảng mang `HotelId` của khách sạn A và `HotelId` không đổi sau khi sửa; lệnh mang `HotelId` khác bị máy chủ từ chối, không ghi gì | BR-M03-001 |
| AC-M03-002 | Quản trị viên vừa thêm, sửa, xoá một bản ghi, đổi đồng ý của một khách, ẩn danh hoá một khách, gộp hai khách và sao chép một khách sang khách sạn khác | Kiểm tra nhật ký của core | Mỗi thao tác có một dòng nhật ký mang mã người dùng và thời điểm | BR-M03-002 |
| AC-M03-136 | Người dùng được gán khách sạn A và B (cùng Sử dụng); khách sạn C Ngừng sử dụng; khách sạn D ngoài tập được gán; khách sạn B có khách 20 và đối tác riêng; M03-F03 mở ở khách sạn A | Ở M03-F03 mở ô Khách sạn trong bộ lọc rồi chọn B; thử bấm Thêm mới, Sửa, Xoá, Đồng ý nhận thông báo, Ẩn danh hoá, Ẩn danh hoá theo lô và Gộp khách; chọn lại A; khi đang xem B, MOD-06 của khách sạn A gọi VW-09 tìm khách 20; làm lại ở M03-F01 và M03-F02 với nút Thêm mới, Sửa, Xoá | Ô Khách sạn chỉ có A và B; chọn B thì danh sách chỉ còn bản ghi của B và hiện nhãn "Đang xem khách sạn B (chỉ đọc)"; mọi nút ghi và nút mở M03-F04, M03-F05, M03-F07 khoá, riêng nút Sao chép về khách sạn của tôi bật khi đã chọn khách (BR-M03-139); số giấy tờ hiện nguyên văn; `HotelId` của mọi bản ghi không đổi; chọn lại A thì danh sách của A hiện lại và nút ghi bật; VW-09 của MOD-06 ở khách sạn A không trả khách 20 ở cả hai trạng thái; M03-F01 và M03-F02 cho cùng kết quả | BR-M03-138, BR-M03-139, BR-M03-001, BR-M03-136 |

