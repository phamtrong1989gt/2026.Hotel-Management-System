---
part_of: MOD-01
file: 04_F05_ghi-chu-nang-cao.md
kind: function
function: M01-F05
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F05.md]
---
### M01-F05 Ghi chú nâng cao

#### Mục đích
Quản lý danh mục nhãn gắn cho phòng (ví dụ "View đẹp", "Cần bảo trì", "Gần thang máy"). Danh sách nhãn dùng chung toàn hệ thống; việc gắn nhãn nào cho phòng nào của khách sạn nào là thao tác riêng của từng khách sạn ở MOD-02.

#### Tác nhân và tiền điều kiện
Quản trị viên. Phạm vi `shared`, không chọn khách sạn. Tiền điều kiện: người dùng đã đăng nhập qua core.

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M01-F05-VIEW | Ô tìm nhanh; bộ lọc Trạng thái; phân trang; tiêu đề cột | Xem, tìm, lọc, sắp xếp danh sách; cột: `Code`, `Name`, `Type`, `Status`, ngày tạo, ngày sửa. Cách lọc: [CẦN XÁC NHẬN: OQ-M01-003] | Luôn hiện |
| M01-F05-ADD | Nút Thêm mới; nút Lưu khi thêm | Thêm bản ghi | Lưu khoá khi form chưa hợp lệ hoặc đang xử lý |
| M01-F05-SAVE_AND_NEW | Nút Lưu và tạo mới tiếp | Lưu bản ghi rồi làm trống `Code` và `Name`, giữ hộp thoại mở để nhập tiếp | Chỉ hiện khi thêm; khoá khi form chưa hợp lệ hoặc đang xử lý |
| M01-F05-EDIT | Nút Sửa trên dòng; nút Lưu khi sửa; công tắc Trạng thái | Sửa bản ghi, đổi trạng thái; tắt công tắc Trạng thái kèm cảnh báo khi còn tham chiếu (BR-M01-039) | Lưu khoá khi form chưa hợp lệ hoặc đang xử lý |
| M01-F05-DELETE | Nút Xoá trong hộp thoại sửa | Xoá bản ghi chưa được tham chiếu | Chỉ hiện khi sửa; khoá khi đang xử lý; chặn khi có tham chiếu (BR-M01-011) |
| - | Nút Đóng | Đóng hộp thoại không lưu | Luôn hiện trong hộp thoại |
| - | Biểu tượng hợp lệ | Báo đã nhập đủ hoặc chưa đủ thông tin | Luôn hiện trong hộp thoại |

#### Trường dữ liệu

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `Id` | int, tự tăng | có | - | tự sinh | Không nhập |
| `Code` | nvarchar | có | tối đa 50 ký tự | - | BR-M01-001, BR-M01-002, BR-M01-005, BR-M01-006, BR-M01-007, BR-M01-008, BR-M01-047, BR-M01-048 |
| `Name` | nvarchar | có | tối đa 200 ký tự | - | BR-M01-003, BR-M01-004, BR-M01-005, BR-M01-006, BR-M01-007, BR-M01-008, BR-M01-047 |
| `Type` | tinyint | không | trống; 0 là GuestFacing (khách thấy được); 1 là InternalOnly (chỉ nhân viên thấy) | trống | BR-M01-026 |
| `Status` | bit | có | true hoặc false | true | BR-M01-009, BR-M01-010, BR-M01-039 |
| `CreatedDate` | datetime2 | có | - | thời điểm tạo | BR-M01-013 |
| `CreatedUser` | int, mã người dùng của core | có | cột cho phép NULL chỉ ở bản ghi do nạp dữ liệu khởi tạo khi core chưa cấp người dùng hệ thống (BR-M01-036) | người dùng đang đăng nhập; bản ghi nạp khởi tạo theo BR-M01-036 | BR-M01-013, BR-M01-036 |
| `UpdatedDate` | datetime2 | không | - | trống | BR-M01-013 |
| `UpdatedUser` | int, mã người dùng của core | không | - | trống | BR-M01-013 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M01-001, BR-M01-002, BR-M01-003, BR-M01-004, BR-M01-005, BR-M01-006, BR-M01-007, BR-M01-008, BR-M01-009, BR-M01-010, BR-M01-011, BR-M01-012, BR-M01-013, BR-M01-014, BR-M01-015, BR-M01-034, BR-M01-035, BR-M01-036, BR-M01-039, BR-M01-040, BR-M01-047, BR-M01-048, BR-M01-049, BR-M01-050.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M01-026 | PHẢI | `Type` không bắt buộc và chỉ nhận giá trị trống, 0 (GuestFacing) hoặc 1 (InternalOnly). Giai đoạn 1 chưa có màn hình cho khách dùng giá trị này: MOD-01 chỉ lưu và công bố `Type` qua VW-10, không tự ẩn hay hiện nhãn theo `Type`. Bản cũ không phân biệt hai loại. | `05_AdvancedNote.md` mục 1, 3; DB Phần E (`EAdvancedNoteType`); 0.4.0 |
| BR-M01-027 | PHẢI | Chặn xoá khi còn `RoomAdvancedNote` tham chiếu (còn phòng gắn nhãn); chỉ được Ngừng sử dụng. | `05_AdvancedNote.md` mục 3; DB Phần D |

#### Luồng
Áp dụng LF-M01-01, LF-M01-02, LF-M01-03, LF-M01-04. Khác biệt: ở luồng Thêm, khi người dùng bấm Lưu và tạo mới tiếp (M01-F05-SAVE_AND_NEW) thì hệ thống thực hiện các bước 3, 4 và 5 của LF-M01-02, sau đó làm trống `Code` và `Name`, giữ hộp thoại mở và không đóng ở bước 6.

#### Hậu điều kiện
Sau thêm hoặc sửa thành công: bản ghi có trong danh sách với giá trị vừa lưu. Sau xoá thành công: bản ghi không còn; mã và tên dùng lại được. Core có nhật ký của thao tác.

#### Nghiệm thu
AC-M01-001, AC-M01-002, AC-M01-003, AC-M01-004, AC-M01-005, AC-M01-006, AC-M01-007, AC-M01-008, AC-M01-009, AC-M01-010, AC-M01-011, AC-M01-012, AC-M01-013, AC-M01-014, AC-M01-015, AC-M01-016, AC-M01-017, AC-M01-018, AC-M01-019, AC-M01-022, AC-M01-023, AC-M01-028, AC-M01-039, AC-M01-040, AC-M01-044, AC-M01-045, AC-M01-046, AC-M01-047, AC-M01-056, AC-M01-057, AC-M01-058, AC-M01-059, AC-M01-060, AC-M01-061, AC-M01-062, AC-M01-063.

#### Nguồn
`01_DanhMucDungChung/05_AdvancedNote.md`; DB Phần B.1 (`AdvancedNote`), Phần D, Phần E. Có điểm lệch về cách lọc danh sách: [LỆCH: OQ-M01-003]. Từ 0.4.0: `Type` không bắt buộc (BR-M01-026).

