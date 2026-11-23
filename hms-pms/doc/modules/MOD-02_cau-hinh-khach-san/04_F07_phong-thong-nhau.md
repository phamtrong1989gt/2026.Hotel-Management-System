---
part_of: MOD-02
file: 04_F07_phong-thong-nhau.md
kind: function
function: M02-F07
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F07.md]
---
### M02-F07 Phòng thông nhau

#### Mục đích
Đánh dấu hai phòng thông nhau (cùng một lối đi riêng). Module đặt phòng dùng cặp này để ưu tiên xếp phòng cho đơn đoàn hoặc gia đình.

#### Tác nhân và tiền điều kiện
Quản lý khách sạn. Phạm vi `per_hotel` (kế thừa qua `Room`). Tiền điều kiện: khách sạn đang mở có ít nhất hai phòng.

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M02-F07-VIEW | Mục Phòng thông nhau trong hộp thoại sửa phòng (M02-F05) | Xem danh sách các phòng thông nhau với phòng đang mở; cột: `Code` của phòng kia, loại phòng, tầng | Luôn hiện |
| M02-F07-ADD | Nút Thêm phòng thông nhau; nút Lưu | Chọn một phòng khác và lưu cặp | Lưu khoá khi chưa chọn phòng hoặc đang xử lý |
| M02-F07-DELETE | Nút Xoá trên dòng liên kết | Xoá liên kết giữa hai phòng sau khi xác nhận | Khoá khi đang xử lý |
| - | Nút Đóng | Đóng hộp thoại không lưu | Luôn hiện trong hộp thoại |

#### Trường dữ liệu

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `RoomId` | int, tham chiếu `Room` | có | khoá chính ghép; phòng cùng khách sạn | phòng đang mở | BR-M02-003, BR-M02-049 |
| `ConnectedRoomId` | int, tham chiếu `Room` | có | khoá chính ghép; chỉ chọn phòng đang Sử dụng, khác `RoomId`, cùng khách sạn | - | BR-M02-003, BR-M02-049, BR-M02-050, BR-M02-051 |

Bảng nối thuần: không có `Id`, không có `HotelId`, không có cột kiểm toán (BR-M02-013).

#### Quy tắc áp dụng
Quy tắc chung: BR-M02-001, BR-M02-002, BR-M02-003, BR-M02-004, BR-M02-005, BR-M02-006, BR-M02-007, BR-M02-008, BR-M02-009, BR-M02-010, BR-M02-011, BR-M02-012, BR-M02-013, BR-M02-151, BR-M02-152.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M02-049 | PHẢI | Liên kết không định hướng: mỗi cặp hai phòng chỉ có một dòng. Hệ thống ghi cặp theo thứ tự `RoomId` nhỏ hơn đứng trước và kiểm trùng theo cặp không thứ tự; thêm cặp đã có (kể cả thứ tự ngược) bị từ chối với "Hai phòng này đã thông nhau". | `DB_CoSoDuLieu.md` Phần B.1 (`RoomConnection`); `02_DanhMuc/01_Hotel.md` mục 3.3 |
| BR-M02-050 | KHÔNG ĐƯỢC | Một phòng KHÔNG ĐƯỢC thông nhau với chính nó; hai phòng của một cặp PHẢI cùng khách sạn. | INV-16 |
| BR-M02-051 | PHẢI | Khi thêm, chỉ phòng `Status` true được chọn làm phòng thông nhau. Một phòng có thể thông nhau với nhiều phòng. | `DB_CoSoDuLieu.md` Phần C Nguyên tắc 1 |
| BR-M02-052 | PHẢI | Phòng thông nhau chỉ là thông tin ưu tiên khi xếp phòng cho đơn đoàn (XF-02 bước 6): KHÔNG chặn thao tác nào. Xoá liên kết là xoá thật, không cần đếm tham chiếu vì không có bản ghi nào tham chiếu `RoomConnection`; việc xoá không đổi đơn đã xếp. | XF-02 bước 6; `DB_CoSoDuLieu.md` Phần D (RoomConnection) |

#### Luồng
Áp dụng LF-M02-01, LF-M02-02 và LF-M02-04 với các khác biệt: không có ô tìm nhanh và không có bộ lọc Trạng thái (bảng không có `Status`); không có thao tác sửa nên LF-M02-03 không áp dụng; ở LF-M02-02 người dùng chỉ chọn phòng kia rồi Lưu, và hệ thống kiểm cặp trùng (BR-M02-049) thay cho kiểm `Code`, `Name`; ở LF-M02-04 bước 1 đếm tham chiếu luôn bằng 0.

#### Hậu điều kiện
Sau thêm thành công: một dòng cặp phòng có trong danh sách của cả hai phòng. Sau xoá thành công: cặp không còn. Core có nhật ký của thao tác.

#### Nghiệm thu
AC-M02-009, AC-M02-010, AC-M02-011, AC-M02-012, AC-M02-014, AC-M02-059, AC-M02-060, AC-M02-061, AC-M02-062, AC-M02-063.

#### Nguồn
`02_DanhMuc/01_Hotel.md` mục 3.3 (RoomConnection); `DB_CoSoDuLieu.md` Phần B.1, Phần C Nguyên tắc 5 và Phần D; `M17_MappingDuLieuCuMoi.md` dòng 14; XF-02 bước 6.

