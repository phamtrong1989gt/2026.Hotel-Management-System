---
part_of: MOD-01
file: 04_F02_hang-khach.md
kind: function
function: M01-F02
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F02.md]
---
### M01-F02 Hạng khách

#### Mục đích
Quản lý danh mục phân hạng khách (ví dụ VIP, Thường, Diamond) gán cho khách hàng. Hạng khách chỉ là nhãn CRM; hạng có cờ `IsHighlighted` bật là điều kiện để hiện banner nổi bật khi mở đơn hoặc Check-in cho khách thuộc hạng đó (QĐ #5).

#### Tác nhân và tiền điều kiện
Quản trị viên. Phạm vi `shared`, không chọn khách sạn. Tiền điều kiện: người dùng đã đăng nhập qua core.

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M01-F02-VIEW | Ô tìm nhanh; bộ lọc Trạng thái; phân trang; tiêu đề cột | Xem, tìm, lọc, sắp xếp danh sách; cột: `Code`, `Name`, `Note`, `IsHighlighted`, `Status`, ngày tạo, ngày sửa | Luôn hiện |
| M01-F02-ADD | Nút Thêm mới; ô bật tắt Nổi bật; nút Lưu khi thêm | Thêm bản ghi, đặt cờ nổi bật (`IsHighlighted`, mặc định tắt) | Lưu khoá khi form chưa hợp lệ hoặc đang xử lý |
| M01-F02-EDIT | Nút Sửa trên dòng; ô bật tắt Nổi bật; nút Lưu khi sửa; công tắc Trạng thái | Sửa bản ghi, đổi cờ nổi bật, đổi trạng thái; tắt công tắc Trạng thái kèm cảnh báo khi còn tham chiếu (BR-M01-039) | Lưu khoá khi form chưa hợp lệ hoặc đang xử lý |
| M01-F02-DELETE | Nút Xoá trong hộp thoại sửa | Xoá bản ghi chưa được tham chiếu | Chỉ hiện khi sửa; khoá khi đang xử lý; chặn khi có tham chiếu (BR-M01-011) |
| - | Nút Đóng | Đóng hộp thoại không lưu | Luôn hiện trong hộp thoại |
| - | Biểu tượng hợp lệ | Báo đã nhập đủ hoặc chưa đủ thông tin | Luôn hiện trong hộp thoại |

#### Trường dữ liệu

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `Id` | int, tự tăng | có | - | tự sinh | Không nhập |
| `Code` | nvarchar | có | tối đa 50 ký tự | - | BR-M01-001, BR-M01-002, BR-M01-005, BR-M01-006, BR-M01-007, BR-M01-008, BR-M01-047, BR-M01-048 |
| `Name` | nvarchar | có | tối đa 200 ký tự | - | BR-M01-003, BR-M01-004, BR-M01-005, BR-M01-006, BR-M01-007, BR-M01-008, BR-M01-047 |
| `Note` | nvarchar | không | tối đa 2000 ký tự, ô nhập nhiều dòng | - | BR-M01-019 |
| `IsHighlighted` | bit | có | true hoặc false | false | BR-M01-021 |
| `Status` | bit | có | true hoặc false | true | BR-M01-009, BR-M01-010, BR-M01-039 |
| `CreatedDate` | datetime2 | có | - | thời điểm tạo | BR-M01-013 |
| `CreatedUser` | int, mã người dùng của core | có | cột cho phép NULL chỉ ở bản ghi do nạp dữ liệu khởi tạo khi core chưa cấp người dùng hệ thống (BR-M01-036) | người dùng đang đăng nhập; bản ghi nạp khởi tạo theo BR-M01-036 | BR-M01-013, BR-M01-036 |
| `UpdatedDate` | datetime2 | không | - | trống | BR-M01-013 |
| `UpdatedUser` | int, mã người dùng của core | không | - | trống | BR-M01-013 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M01-001, BR-M01-002, BR-M01-003, BR-M01-004, BR-M01-005, BR-M01-006, BR-M01-007, BR-M01-008, BR-M01-009, BR-M01-010, BR-M01-011, BR-M01-012, BR-M01-013, BR-M01-014, BR-M01-015, BR-M01-034, BR-M01-035, BR-M01-036, BR-M01-039, BR-M01-040, BR-M01-047, BR-M01-048, BR-M01-049, BR-M01-050.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M01-019 | PHẢI | `Note` không bắt buộc, tối đa 2000 ký tự. | `02_GuestClass.md` mục 3 |
| BR-M01-020 | KHÔNG ĐƯỢC | Hạng khách KHÔNG ảnh hưởng giá phòng hay giá dịch vụ; chỉ là nhãn CRM. | `02_GuestClass.md`; `03_KhachHangDoiTac/00_TongQuan.md` mục 4.2 |
| BR-M01-021 | PHẢI | Khách thuộc hạng có `IsHighlighted` true PHẢI được hiển thị banner nổi bật khi mở đơn hoặc Check-in; khách thuộc hạng có `IsHighlighted` false hoặc chưa có hạng không hiện banner. `IsHighlighted` là cột bit, mặc định false khi thêm, và là cột công bố của VW-10. Việc hiển thị banner do MOD-06 thực hiện; MOD-01 chỉ lưu và công bố cờ. | QĐ #5; 0.4.0 (hợp đồng mục 2.3, VW-10) |
| BR-M01-022 | PHẢI | Chặn xoá khi còn `Customer` tham chiếu `GuestClassId`; chỉ được Ngừng sử dụng. | DB Phần D |
| BR-M01-046 | PHẢI | Dữ liệu khởi tạo của `GuestClass` (D88) gồm ba dòng theo thứ tự nạp: `Code` `THUONG`, `Name` "Thường", `IsHighlighted` false; `Code` `VIP`, `Name` "VIP", `IsHighlighted` true; `Code` `VVIP`, `Name` "VVIP", `IsHighlighted` true; `Note` trống, `Status` true. Hạng khởi tạo là bản ghi thường: quản trị viên đổi `IsHighlighted`, `Name` hoặc `Status` sau khi nạp thì lần nạp lại KHÔNG ghi đè (BR-M01-034). | D88; XF-01 bước 1; CR-10 |

#### Luồng
Áp dụng LF-M01-01, LF-M01-02, LF-M01-03, LF-M01-04. Không có bước khác biệt.

#### Hậu điều kiện
Sau thêm hoặc sửa thành công: bản ghi có trong danh sách với giá trị vừa lưu. Sau xoá thành công: bản ghi không còn; mã và tên dùng lại được. Core có nhật ký của thao tác.

#### Nghiệm thu
AC-M01-001, AC-M01-002, AC-M01-003, AC-M01-004, AC-M01-005, AC-M01-006, AC-M01-007, AC-M01-008, AC-M01-009, AC-M01-010, AC-M01-011, AC-M01-012, AC-M01-013, AC-M01-014, AC-M01-015, AC-M01-016, AC-M01-017, AC-M01-018, AC-M01-019, AC-M01-021, AC-M01-025, AC-M01-032, AC-M01-033, AC-M01-039, AC-M01-040, AC-M01-043, AC-M01-044, AC-M01-045, AC-M01-046, AC-M01-047, AC-M01-053, AC-M01-054, AC-M01-055, AC-M01-056, AC-M01-057, AC-M01-058, AC-M01-059, AC-M01-060, AC-M01-061, AC-M01-062, AC-M01-063.

#### Nguồn
`01_DanhMucDungChung/02_GuestClass.md`; DB Phần B.1 (`GuestClass`) và Phần D; QĐ #5. Từ 0.4.0: cột `IsHighlighted` theo hợp đồng mục 2.3 và VW-10 (OQ-M01-002 đã đóng); danh sách khởi tạo theo `M16_OnboardingHotelMoi.md` mục 2 (OQ-M01-008 đã đóng theo D88, BR-M01-046).

