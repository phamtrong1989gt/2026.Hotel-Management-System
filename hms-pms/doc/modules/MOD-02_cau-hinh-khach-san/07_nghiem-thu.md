---
part_of: MOD-02
file: 07_nghiem-thu.md
kind: acceptance
read_first: 00_index.md
---
## 7. Điều kiện nghiệm thu

| Mã | Cho trước | Khi | Thì | Quy tắc liên quan |
|---|---|---|---|---|
| AC-M02-001 | Khách sạn A đang mở trong hộp thoại cấu hình; bảng đang thao tác là bảng riêng theo khách sạn | Quản trị viên thêm một bản ghi hợp lệ | Bản ghi được lưu với `HotelId` là khách sạn A; `Status` là true nếu bảng có `Status`; `CreatedDate` và `CreatedUser` có giá trị; `UpdatedDate` và `UpdatedUser` trống; danh sách hiện bản ghi | BR-M02-002, BR-M02-009, BR-M02-013 |
| AC-M02-002 | Khách sạn A đã có bản ghi đang Sử dụng với `Code` "A1" | Thêm bản ghi khác cùng bảng với `Code` "A1" ở khách sạn A | Hệ thống từ chối, hiện "Mã đã tồn tại" dưới trường `Code`, không ghi dữ liệu | BR-M02-005, BR-M02-008 |
| AC-M02-003 | Khách sạn A đã có phòng "201" ở trạng thái Ngừng sử dụng | Thêm phòng mới với `Code` "201" ở khách sạn A | Hệ thống từ chối với "Mã đã tồn tại" (mã đã dùng không cấp lại) | BR-M02-005, BR-M02-007 |
| AC-M02-004 | Khách sạn A đã có bản ghi `Code` "A1" | Thêm bản ghi `Code` " a1 " (khác hoa thường, thừa khoảng trắng) ở khách sạn A; rồi thêm bản ghi `Code` "A1" ở khách sạn B | Trường hợp ở khách sạn A bị từ chối với "Mã đã tồn tại"; trường hợp ở khách sạn B lưu được | BR-M02-005 |
| AC-M02-005 | Đã có bản ghi với `Name` "Tầng trệt" ở khách sạn A | Thêm bản ghi mới với `Name` "TẦNG TRỆT", rồi với `Name` " Tầng trệt " | Cả hai bị từ chối với "Tên đã tồn tại" dưới trường `Name` | BR-M02-006, BR-M02-008 |
| AC-M02-006 | Đã có bản ghi Ngừng sử dụng với `Name` "Tầng trệt" ở khách sạn A | Thêm bản ghi mới với `Name` "Tầng trệt" | Hệ thống từ chối với "Tên đã tồn tại" | BR-M02-006, BR-M02-007 |
| AC-M02-007 | Bản ghi chưa được tham chiếu, `Code` "A1", `Name` "Tên 1" | Quản trị viên xoá bản ghi rồi thêm lại với `Code` "A1" và `Name` "Tên 1" | Thêm lại thành công (mã và tên của bản ghi đã xoá thật được dùng lại) | BR-M02-007 |
| AC-M02-008 | Bản ghi `Code` "A1", `Name` "Tên 1" đang được sửa | Không đổi `Code` và `Name`, đổi trường khác rồi Lưu | Không báo trùng với chính nó; lưu thành công | BR-M02-008 |
| AC-M02-009 | Quản trị viên mở khách sạn A trong hộp thoại cấu hình | Mở một tab bất kỳ ngoài tab 1 | Không có bước chọn khách sạn; danh sách chỉ gồm bản ghi của khách sạn A; muốn xem khách sạn B phải đóng hộp thoại và mở khách sạn B | BR-M02-001 |
| AC-M02-010 | Khách sạn A đang mở; bản ghi X thuộc khách sạn B | Gửi lệnh sửa hoặc xoá mang mã bản ghi X thẳng tới máy chủ, không qua giao diện | Máy chủ từ chối, bản ghi X không đổi (kiểm tra ở tầng máy chủ, không chỉ ẩn nút) | BR-M02-002 |
| AC-M02-011 | Khách sạn A có khu vực Z1; khách sạn B có khu vực Z2 | Thêm tầng ở khách sạn A với `ZoneId` là Z2, gọi thẳng máy chủ | Máy chủ từ chối, không ghi | BR-M02-003 |
| AC-M02-012 | Quản trị viên vừa thêm, sửa, xoá, đóng khoá, gán và bỏ gán một bản ghi | Kiểm tra nhật ký của core | Mỗi thao tác có một dòng nhật ký thao tác | BR-M02-004 |
| AC-M02-013 | Bản ghi đang được 3 bản ghi khác tham chiếu | Bấm Xoá; sau đó (với bảng có `Status`) tắt công tắc Trạng thái rồi Lưu | Hệ thống gọi DC-12 và chặn xoá, hiện "Không thể xoá vì đã có 3 bản ghi khác sử dụng", bản ghi còn nguyên; tắt công tắc thì hiện cảnh báo nêu số lượng theo bảng và lưu được sau khi người dùng xác nhận | BR-M02-009, BR-M02-010 |
| AC-M02-014 | Bản ghi chưa được tham chiếu và có các dòng bảng nối gắn riêng với nó | Bấm Xoá rồi từ chối ở hộp thoại xác nhận; sau đó bấm Xoá rồi xác nhận | Lần từ chối: bản ghi còn nguyên. Lần xác nhận: bản ghi bị xoá thật cùng các dòng bảng nối gắn riêng với nó | BR-M02-011 |
| AC-M02-015 | Bản ghi Ngừng sử dụng đã gắn vào dữ liệu cũ | Mở danh sách chọn khi tạo mới ở chức năng khác; mở dữ liệu cũ đã gắn bản ghi; chọn bộ lọc Trạng thái "Không sử dụng" ở danh sách | Danh sách chọn không hiện bản ghi; dữ liệu cũ hiện đúng bản ghi; bộ lọc chỉ hiện bản ghi có `Status` false | BR-M02-009 |
| AC-M02-017 | Bản ghi chưa từng sửa | Đổi một trường hợp lệ rồi Lưu | `UpdatedDate` và `UpdatedUser` được điền; `CreatedDate` và `CreatedUser` không đổi; bảng nối thuần không có cột kiểm toán nào | BR-M02-013 |
| AC-M02-031 | Khu vực có một tầng và hai phòng tham chiếu (một phòng đã Ngừng sử dụng) | Bấm Xoá khu vực | Chặn với "Không thể xoá vì đã có 3 bản ghi khác sử dụng"; chỉ cho Ngừng sử dụng khi tầng và phòng đang Sử dụng đã được ngừng | BR-M02-010, BR-M02-012 |
| AC-M02-041 | Phòng "201" đã Ngừng sử dụng | Thêm phòng mới `Code` "201" | Hệ thống từ chối với "Mã đã tồn tại" | BR-M02-005, BR-M02-007 |
| AC-M02-117 | Phòng "0501" đã có ở khu vực "Toà A" của khách sạn | Thêm phòng "0501" ở khu vực "Toà B" của cùng khách sạn; thêm phòng "0501" ở khách sạn khác | Lần một bị từ chối "Mã đã tồn tại" vì `Room.Code` duy nhất theo khách sạn; lần hai lưu được vì mỗi khách sạn có phạm vi mã riêng | BR-M02-005, BR-M02-002 |

