---
part_of: MOD-02
file: 04_F04_loai-phong.md
kind: function
function: M02-F04
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F04.md]
---
### M02-F04 Loại phòng

#### Mục đích
Quản lý các hạng phòng của một khách sạn (ví dụ Standard, Deluxe). Loại phòng là đơn vị cấu hình giá ở MOD-04 và là thứ khách chọn khi đặt phòng theo hạng ở MOD-06.

#### Tác nhân và tiền điều kiện
Quản trị viên. Phạm vi `per_hotel`. Tiền điều kiện: khách sạn đang mở đã có `Id` (tab 5 hết khoá). Loại phòng độc lập với khu vực và tầng.

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M02-F04-VIEW | Danh sách loại phòng của khách sạn đang mở; ô tìm nhanh; bộ lọc Trạng thái | Xem danh sách; cột: `Order`, `Code`, `Name`, `GuestNumber`, `Status` | Luôn hiện |
| M02-F04-ADD | Nút Thêm dòng; nút Lưu dòng | Thêm loại phòng bằng dòng sửa tại chỗ | Lưu khoá khi dòng chưa hợp lệ hoặc đang xử lý |
| M02-F04-EDIT | Nút Sửa trên dòng; nút Lưu dòng; công tắc Trạng thái | Sửa loại phòng tại chỗ; đổi trạng thái | Lưu khoá khi dòng chưa hợp lệ hoặc đang xử lý; công tắc bị chặn theo BR-M02-012 |
| M02-F04-DELETE | Nút Xoá trên dòng | Xoá loại phòng chưa được tham chiếu | Khoá khi đang xử lý; chặn theo BR-M02-010 và BR-M02-032 |
| - | Nút Huỷ trên dòng đang sửa | Bỏ dòng mới chưa lưu hoặc nạp lại giá trị đã lưu của dòng cũ | Chỉ hiện khi dòng đang sửa |

#### Trường dữ liệu

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `Id` | int, tự tăng | có | - | tự sinh | Không nhập |
| `HotelId` | int | có | khách sạn đang mở | khách sạn đang mở | BR-M02-002 |
| `Code` | nvarchar | có | tối đa 50 ký tự | - | BR-M02-005, BR-M02-007, BR-M02-008 |
| `Name` | nvarchar | có | tối đa 200 ký tự | - | BR-M02-006, BR-M02-007, BR-M02-008 |
| `GuestNumber` | int | có | số nguyên từ 1 đến 20, sức chứa mặc định | 2 | BR-M02-030, BR-M02-151 |
| `Order` | int | có | số nguyên từ 0 đến 9999, không bắt buộc duy nhất | điền sẵn khi thêm: `Order` lớn nhất của các loại phòng cùng khách sạn cộng 1 (1 khi chưa có loại phòng) | BR-M02-031, BR-M02-151 |
| `Status` | bit | có | true hoặc false | true | BR-M02-009, BR-M02-012 |
| `CreatedDate` | datetime2 | có | - | thời điểm tạo | BR-M02-013 |
| `CreatedUser` | int, mã người dùng của core | có | - | người dùng đang đăng nhập | BR-M02-013 |
| `UpdatedDate` | datetime2 | không | - | trống | BR-M02-013 |
| `UpdatedUser` | int, mã người dùng của core | không | - | trống | BR-M02-013 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M02-001, BR-M02-002, BR-M02-003, BR-M02-004, BR-M02-005, BR-M02-006, BR-M02-007, BR-M02-008, BR-M02-009, BR-M02-010, BR-M02-011, BR-M02-012, BR-M02-013, BR-M02-151, BR-M02-152.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M02-030 | PHẢI | `GuestNumber` (sức chứa mặc định của loại phòng) là bắt buộc, mặc định 2, số nguyên từ 1 đến 20 (OQ-M02-020 đã đóng theo D89); ngoài khoảng bị từ chối "Sức chứa phải là số nguyên từ 1 đến 20" (BR-M02-151). | `02_DanhMuc/01_Hotel.md` mục 3.3; `DB_CoSoDuLieu.md` Phần B.1 |
| BR-M02-031 | PHẢI | `Order` là bắt buộc, quyết định thứ tự hiển thị; khi thêm loại phòng ô điền sẵn bằng `Order` lớn nhất của các loại phòng cùng khách sạn cộng 1 (1 khi chưa có loại phòng nào) và người dùng sửa được, hệ thống KHÔNG tự tăng khi lưu và KHÔNG điền lại khi người dùng xoá trắng ô (OQ-M02-050, mặc định theo D91); số nguyên từ 0 đến 9999, không bắt buộc duy nhất; ngoài khoảng bị từ chối "Thứ tự phải là số nguyên từ 0 đến 9999" (BR-M02-151). | `02_DanhMuc/01_Hotel.md` mục 3.3 |
| BR-M02-032 | PHẢI | Loại phòng chỉ xoá thật khi DC-12 đếm không còn phòng, phòng-đơn (kể cả lịch sử) hay dòng bảng giá nào tham chiếu; ngược lại chỉ Ngừng sử dụng. Ngừng sử dụng chặn khi còn phòng đang Sử dụng thuộc loại (BR-M02-012). | DC-12; `DB_CoSoDuLieu.md` Phần D (RoomType); `02_DanhMuc/00_TongQuan.md` mục 4 |

#### Luồng
Áp dụng LF-M02-01, LF-M02-02, LF-M02-03, LF-M02-04. Khác biệt: danh sách hiển thị kiểu sửa tại chỗ.

#### Hậu điều kiện
Sau thêm hoặc sửa thành công: loại phòng có trong danh sách với giá trị vừa lưu và xuất hiện trong danh sách chọn loại phòng khi tạo phòng và ở module bảng giá và đặt phòng. Sau xoá thành công: loại phòng không còn, mã và tên dùng lại được. Core có nhật ký của thao tác.

#### Nghiệm thu
AC-M02-001, AC-M02-002, AC-M02-003, AC-M02-004, AC-M02-005, AC-M02-006, AC-M02-007, AC-M02-008, AC-M02-009, AC-M02-010, AC-M02-011, AC-M02-012, AC-M02-013, AC-M02-014, AC-M02-015, AC-M02-016, AC-M02-017, AC-M02-035, AC-M02-036, AC-M02-037, AC-M02-214.

#### Nguồn
`02_DanhMuc/01_Hotel.md` mục 3.3 (RoomType); `DB_CoSoDuLieu.md` Phần B.1 (`RoomType`) và Phần D; `UX_PhanTichManHinh.md` mục 12.1.

