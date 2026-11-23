---
part_of: MOD-02
file: 04_F08_ghi-chu-nang-cao-gan-phong.md
kind: function
function: M02-F08
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F08.md]
---
### M02-F08 Ghi chú nâng cao gắn phòng

#### Mục đích
Gắn các nhãn ghi chú nâng cao của MOD-01 (ví dụ "View đẹp", "Gần thang máy") cho từng phòng của khách sạn. Danh sách nhãn dùng chung; việc gắn nhãn nào cho phòng nào là thao tác riêng của từng khách sạn.

#### Tác nhân và tiền điều kiện
Quản lý khách sạn. Phạm vi `per_hotel` (kế thừa qua `Room`). Tiền điều kiện: có ít nhất một ghi chú nâng cao đang Sử dụng ở MOD-01 và phòng cần gắn thuộc khách sạn đang mở.

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M02-F08-VIEW | Mục Ghi chú nâng cao trong hộp thoại sửa phòng (M02-F05) | Xem các nhãn đã gắn cho phòng; cột: `Code`, `Name`, `Type` của nhãn (`Type` trống hiện "Chưa phân loại") | Luôn hiện |
| M02-F08-ADD | Nút Gắn ghi chú; nút Lưu | Chọn một nhãn đang Sử dụng và gắn cho phòng | Lưu khoá khi chưa chọn nhãn hoặc đang xử lý |
| M02-F08-DELETE | Nút Gỡ trên dòng nhãn | Gỡ nhãn khỏi phòng sau khi xác nhận | Khoá khi đang xử lý |
| - | Nút Đóng | Đóng hộp thoại không lưu | Luôn hiện trong hộp thoại |

#### Trường dữ liệu

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `RoomId` | int, tham chiếu `Room` | có | khoá chính ghép; phòng cùng khách sạn | phòng đang mở | BR-M02-003, BR-M02-053 |
| `AdvancedNoteId` | int, tham chiếu `AdvancedNote` của MOD-01 | có | khoá chính ghép; chỉ nhãn đang Sử dụng (đọc qua VW-10) | - | BR-M02-053 |

Bảng nối thuần: không có `Id`, không có `HotelId`, không có cột kiểm toán (BR-M02-013). Các cột `Code`, `Name`, `Type` (trống là chưa phân loại, 0 là GuestFacing, 1 là InternalOnly) chỉ hiển thị, thuộc `AdvancedNote` của MOD-01.

#### Quy tắc áp dụng
Quy tắc chung: BR-M02-001, BR-M02-002, BR-M02-003, BR-M02-004, BR-M02-005, BR-M02-006, BR-M02-007, BR-M02-008, BR-M02-009, BR-M02-010, BR-M02-011, BR-M02-012, BR-M02-013, BR-M02-151, BR-M02-152.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M02-053 | PHẢI | Chỉ nhãn có `Status` true ở MOD-01 mới được gắn. Mỗi cặp (phòng, nhãn) chỉ có một dòng; gắn trùng bị từ chối với "Phòng đã có ghi chú này". Nhãn đã gắn rồi mới Ngừng sử dụng ở MOD-01 vẫn hiển thị ở phòng đã gắn. | `01_DanhMucDungChung/05_AdvancedNote.md` mục Mô tả; `DB_CoSoDuLieu.md` Phần B.1 |
| BR-M02-054 | PHẢI | Một phòng gắn được nhiều nhãn. Hệ thống lưu mọi nhãn kèm `Type` của nhãn do MOD-01 quản lý: trống (nhãn chưa phân loại), 0 `GuestFacing` (khách thấy được) hoặc 1 `InternalOnly` (chỉ nhân viên thấy). `Type` trống KHÔNG là lỗi: nhãn vẫn gắn, hiển thị và gỡ như mọi nhãn, cột `Type` hiện "Chưa phân loại"; MOD-02 KHÔNG ĐƯỢC suy ra `GuestFacing` hay `InternalOnly` từ giá trị trống và KHÔNG ĐƯỢC tự ẩn nhãn theo `Type`. Việc ẩn nhãn `InternalOnly` khỏi khách và cách hiển thị nhãn chưa phân loại do module hiển thị thực hiện dựa vào `Type`; giai đoạn 1 chưa có màn hình cho khách. | `01_DanhMucDungChung/05_AdvancedNote.md` mục Mô tả; MOD-01 (`Type` không bắt buộc từ bản 0.4.0) |
| BR-M02-055 | PHẢI | Gỡ nhãn khỏi phòng là xoá thật dòng nối sau khi xác nhận, không cần đếm tham chiếu và không đổi bản ghi `AdvancedNote` của MOD-01. | `DB_CoSoDuLieu.md` Phần C Nguyên tắc 5 và Phần D (RoomAdvancedNote) |

#### Luồng
Áp dụng LF-M02-01, LF-M02-02 và LF-M02-04 với các khác biệt: không có ô tìm nhanh và không có bộ lọc Trạng thái; không có thao tác sửa nên LF-M02-03 không áp dụng; ở LF-M02-02 người dùng chọn nhãn rồi Lưu và hệ thống kiểm cặp trùng (BR-M02-053) thay cho kiểm `Code`, `Name`; LF-M02-04 là thao tác Gỡ.

#### Hậu điều kiện
Sau gắn thành công: phòng có thêm nhãn trong danh sách và nhãn hiện ở module hiển thị phòng. Sau gỡ thành công: nhãn không còn ở phòng. Core có nhật ký của thao tác.

#### Nghiệm thu
AC-M02-009, AC-M02-010, AC-M02-011, AC-M02-012, AC-M02-014, AC-M02-064, AC-M02-065, AC-M02-066, AC-M02-067, AC-M02-154.

#### Nguồn
`01_DanhMucDungChung/05_AdvancedNote.md` mục Mô tả và Chức năng; `02_DanhMuc/01_Hotel.md` mục 3.3 (RoomAdvancedNote); `DB_CoSoDuLieu.md` Phần B.1, Phần C Nguyên tắc 5 và Phần D; VW-10.

