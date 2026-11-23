---
part_of: MOD-03
file: 07_nghiem-thu_F01.md
kind: acceptance
function: M03-F01
read_first: 00_index.md
also_read: [04_F01_nhom-nguon-khach.md]
---
# MOD-03 Nghiệm thu M03-F01 Nhóm nguồn khách

| Mã | Cho trước | Khi | Thì | Quy tắc liên quan |
|---|---|---|---|---|
| AC-M03-004 | Chưa có nhóm nguồn khách `Code` "OTA" | Quản trị viên thêm nhóm `Code` "OTA", `Name` "Đại lý trực tuyến" | Nhóm được lưu với `Status` true, `CreatedDate` và `CreatedUser` có giá trị, `UpdatedDate` và `UpdatedUser` trống; danh sách hiện nhóm | BR-M03-004, BR-M03-006, BR-M03-011, BR-M03-015 |
| AC-M03-005 | Đã có nhóm đang Sử dụng `Code` "OTA" | Thêm nhóm khác với `Code` "ota " (chữ thường, có khoảng trắng cuối) | Hệ thống từ chối, hiện "Mã đã tồn tại" dưới trường `Code`, không ghi dữ liệu | BR-M03-005, BR-M03-009 |
| AC-M03-006 | Đã có nhóm Ngừng sử dụng `Code` "OTA" | Thêm nhóm mới với `Code` "OTA" | Hệ thống từ chối với lỗi "Mã đã tồn tại" | BR-M03-005, BR-M03-008 |
| AC-M03-007 | Đã có nhóm `Name` "Khách quen", một nhóm khác Ngừng sử dụng có `Name` "Đại lý" | Thêm nhóm mới `Name` " KHÁCH QUEN " (hoa, có khoảng trắng đầu và cuối), rồi thêm nhóm mới `Name` "đại lý" | Cả hai lần bị từ chối với lỗi "Tên đã tồn tại" dưới trường `Name` | BR-M03-007, BR-M03-009 |
| AC-M03-008 | Hộp thoại Thêm nhóm đang mở | Để trống `Code` hoặc `Name`, hoặc nhập `Code` 51 ký tự, hoặc `Name` 201 ký tự | Biểu tượng hợp lệ báo thiếu và nút Lưu khoá; dưới ô hiện "Bắt buộc nhập" khi để trống và "Tối đa 50 ký tự" hoặc "Tối đa 200 ký tự" khi vượt độ dài | BR-M03-004, BR-M03-006 |
| AC-M03-009 | Nhóm `Code` "OTA" đang có 3 đối tác tham chiếu | Sửa `Code` sang "OTA2" chưa dùng rồi Lưu; sau đó mở sửa, chỉ đổi `Status` rồi Lưu | Cả hai lần lưu thành công, không báo trùng với chính nó; `UpdatedDate` và `UpdatedUser` được điền; 3 đối tác vẫn trỏ đúng nhóm theo `Id` | BR-M03-009, BR-M03-010, BR-M03-015 |
| AC-M03-010 | Nhóm "OTA" Ngừng sử dụng đã gắn vào bảng giá và đơn cũ | Mở danh sách chọn nhóm ở form đối tác và form tạo đơn; mở đơn cũ | Danh sách chọn không hiện nhóm; đơn cũ vẫn hiện đúng tên nhóm | BR-M03-012 |
| AC-M03-011 | Nhóm có 2 `Partner`, 1 ô giá ở bảng giá và 3 `Reservation` tham chiếu | Bấm Xoá | Hệ thống chặn xoá, hiện "Không thể xoá vì đã có 6 bản ghi khác sử dụng"; nhóm còn nguyên | BR-M03-013 |
| AC-M03-012 | Nhóm chưa được tham chiếu | Bấm Xoá rồi xác nhận; ở một lần khác bấm Xoá rồi từ chối | Xác nhận thì nhóm bị xoá thật và thêm lại cùng `Code` thành công; từ chối thì nhóm còn nguyên | BR-M03-008, BR-M03-014 |
| AC-M03-013 | Cần ưu đãi giá riêng cho một đối tác | Quản trị viên mở M03-F01 và M03-F02 | Không có cột hay ô giá riêng theo đối tác; cách làm là tạo nhóm nguồn khách mới và gán đối tác vào nhóm đó | BR-M03-016 |
| AC-M03-127 | Khách sạn A đã có nhóm `Code` "OTA", `Name` "Đại lý trực tuyến"; khách sạn B chưa có nhóm nào | Quản trị viên chọn khách sạn B rồi thêm nhóm `Code` "OTA", `Name` "Đại lý trực tuyến"; thêm tiếp nhóm `Code` "ota" ở khách sạn B; mở lại chức năng và chọn khách sạn A để xem danh sách | Lần thêm đầu ở khách sạn B thành công và nhóm mang `HotelId` của khách sạn B; lần thêm tiếp bị từ chối "Mã đã tồn tại" vì trùng trong cùng khách sạn; danh sách của khách sạn A chỉ có nhóm của A, danh sách của khách sạn B chỉ có nhóm của B | BR-M03-001, BR-M03-005, BR-M03-007, BR-M03-136 |
| AC-M03-201 | Khách sạn A có nhóm "Booking.com", "Agoda", "Đại lý" và "Khách lẻ" cùng đang Sử dụng; nhóm có từ trước bản này, cờ `IsOta` của cả bốn là false | Quản trị viên sửa "Booking.com" tick Nhóm OTA rồi Lưu; sửa "Agoda" tick Nhóm OTA rồi Lưu; MOD-09 tra nhóm nguồn khách qua VW-09 kèm `HotelId` A nêu cột `Id`, `HotelId`, `IsOta`; sau đó quản trị viên đổi "Agoda" sang Ngừng sử dụng và MOD-09 tra lại | Danh sách M03-F01 hiện nhãn "OTA" ở "Booking.com" và "Agoda", không hiện ở "Đại lý" và "Khách lẻ"; lần tra đầu trả đúng ba cột, `IsOta` true cho hai nhóm OTA và false cho hai nhóm còn lại; lần tra sau khi Ngừng sử dụng vẫn trả "Agoda" với `IsOta` true; đổi cờ không đổi đơn, giá hay hoá đơn đã lập và có nhật ký thao tác của core | BR-M03-184, BR-M03-182, BR-M03-071 |
