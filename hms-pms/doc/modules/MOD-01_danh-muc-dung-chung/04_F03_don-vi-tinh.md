---
part_of: MOD-01
file: 04_F03_don-vi-tinh.md
kind: function
function: M01-F03
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F03.md]
---
### M01-F03 Đơn vị tính

#### Mục đích
Quản lý danh mục đơn vị đo (ví dụ Chai, Lon, Giờ, Đêm) gán cho dịch vụ và sản phẩm. Dùng chung vì đơn vị đo không khác nhau giữa các khách sạn.

#### Tác nhân và tiền điều kiện
Quản trị viên. Phạm vi `shared`, không chọn khách sạn. Tiền điều kiện: người dùng đã đăng nhập qua core.

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M01-F03-VIEW | Ô tìm nhanh; bộ lọc Trạng thái; phân trang; tiêu đề cột | Xem, tìm, lọc, sắp xếp danh sách; cột: `Code`, `Name`, `Status`, ngày tạo, ngày sửa | Luôn hiện |
| M01-F03-ADD | Nút Thêm mới; nút Lưu khi thêm | Thêm bản ghi | Lưu khoá khi form chưa hợp lệ hoặc đang xử lý |
| M01-F03-EDIT | Nút Sửa trên dòng; nút Lưu khi sửa; công tắc Trạng thái | Sửa bản ghi, đổi trạng thái; đổi `Name` kèm cảnh báo xác nhận khi đơn vị còn tham chiếu (BR-M01-056); tắt công tắc Trạng thái kèm cảnh báo khi còn tham chiếu (BR-M01-039) | Lưu khoá khi form chưa hợp lệ hoặc đang xử lý |
| M01-F03-DELETE | Nút Xoá trong hộp thoại sửa | Xoá bản ghi chưa được tham chiếu | Chỉ hiện khi sửa; khoá khi đang xử lý; chặn khi có tham chiếu (BR-M01-011) |
| - | Nút Đóng | Đóng hộp thoại không lưu | Luôn hiện trong hộp thoại |
| - | Biểu tượng hợp lệ | Báo đã nhập đủ hoặc chưa đủ thông tin | Luôn hiện trong hộp thoại |

#### Trường dữ liệu

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `Id` | int, tự tăng | có | - | tự sinh | Không nhập |
| `Code` | nvarchar | có | tối đa 50 ký tự | - | BR-M01-001, BR-M01-002, BR-M01-005, BR-M01-006, BR-M01-007, BR-M01-008, BR-M01-047, BR-M01-048 |
| `Name` | nvarchar | có | tối đa 100 ký tự | - | BR-M01-003, BR-M01-004, BR-M01-005, BR-M01-006, BR-M01-007, BR-M01-008, BR-M01-047, BR-M01-056 |
| `Status` | bit | có | true hoặc false | true | BR-M01-009, BR-M01-010, BR-M01-039 |
| `CreatedDate` | datetime2 | có | - | thời điểm tạo | BR-M01-013 |
| `CreatedUser` | int, mã người dùng của core | có | cột cho phép NULL chỉ ở bản ghi do nạp dữ liệu khởi tạo khi core chưa cấp người dùng hệ thống (BR-M01-036) | người dùng đang đăng nhập; bản ghi nạp khởi tạo theo BR-M01-036 | BR-M01-013, BR-M01-036 |
| `UpdatedDate` | datetime2 | không | - | trống | BR-M01-013 |
| `UpdatedUser` | int, mã người dùng của core | không | - | trống | BR-M01-013 |
| `ConfirmUnitRename` (đầu vào của lệnh sửa) | bit, không lưu ở `Unit` | không | true khi người dùng bấm Xác nhận ở hộp thoại cảnh báo đổi `Name` của đơn vị còn tham chiếu; máy chủ từ chối đổi `Name` của đơn vị còn tham chiếu khi tham số khác true | false | BR-M01-056 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M01-001, BR-M01-002, BR-M01-003, BR-M01-004, BR-M01-005, BR-M01-006, BR-M01-007, BR-M01-008, BR-M01-009, BR-M01-010, BR-M01-011, BR-M01-012, BR-M01-013, BR-M01-014, BR-M01-015, BR-M01-034, BR-M01-035, BR-M01-036, BR-M01-039, BR-M01-040, BR-M01-047, BR-M01-048, BR-M01-049, BR-M01-050.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M01-023 | PHẢI | Chặn xoá khi còn `Service` hoặc `Product` tham chiếu `UnitId`; chỉ được Ngừng sử dụng. | `03_Unit.md` mục 3; DB Phần D |
| BR-M01-056 | PHẢI | Khi người dùng đổi `Name` của đơn vị tính (giá trị sau khi bỏ khoảng trắng đầu và cuối khác giá trị đang lưu; chỉ đổi chữ hoa, chữ thường hay dấu cũng là đổi) rồi bấm Lưu, hệ thống gọi hàm đếm tham chiếu (DC-12). Đếm lớn hơn 0 thì PHẢI hiện cảnh báo "Đơn vị tính đang được N bản ghi khác sử dụng: [bảng] n; [bảng] n. Đổi tên làm các bản ghi đó hiển thị tên mới đi kèm số lượng đã ghi. Xác nhận đổi tên?" (N là tổng, kèm số theo từng bảng) và chỉ ghi khi người dùng xác nhận; từ chối thì không ghi. Đếm bằng 0 thì không cảnh báo. Lệnh sửa mang tham số xác nhận `ConfirmUnitRename` (bit, đầu vào của lệnh, không lưu ở `Unit`, mặc định false): giao diện đặt true khi người dùng xác nhận; máy chủ từ chối lệnh đổi `Name` khi đếm lớn hơn 0 và `ConfirmUnitRename` khác true, kể cả khi gọi thẳng API, với "Đơn vị tính đang được sử dụng, cần xác nhận đổi tên" và không ghi gì. Cảnh báo không chặn và không thay luật duy nhất của `Name` (BR-M01-004). Đổi `Code` không cảnh báo vì bản ghi khác tham chiếu theo `Id` (BR-M01-008). Lý do: MOD-12 không quy đổi đơn vị và MOD-02 khoá việc đổi đơn vị của sản phẩm còn biến động kho, nên tên đơn vị là chữ đi cùng số lượng đã ghi và đổi tên âm thầm làm số đã ghi đổi nghĩa. Khi một lần Lưu vừa đổi `Name` vừa tắt `Status`, hộp thoại của BR-M01-056 hiện trước hộp thoại của BR-M01-039; từ chối ở hộp thoại nào cũng không ghi gì (OQ-M01-017 đã đóng, mặc định theo D91). | D91 (R9-01-03, R9-12-05); DC-12; BR-M01-008; BR-M01-039 |

#### Luồng
Áp dụng LF-M01-01, LF-M01-02, LF-M01-03, LF-M01-04. Khác biệt ở luồng Sửa: sau bước 3 của LF-M01-03 (kiểm tra lỗi và trùng) và trước bước 4 của LF-M01-03 (cảnh báo Ngừng sử dụng), hệ thống kiểm việc đổi `Name` theo bảng dưới.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Hệ thống | Kiểm tra trùng đã đạt; `Name` sau khi bỏ khoảng trắng đầu và cuối khác giá trị đang lưu | Gọi hàm đếm tham chiếu (DC-12); `Name` không đổi thì sang bước 4 của LF-M01-03 |
| 2 | Hệ thống | Đếm lớn hơn 0 | Hiện hộp thoại cảnh báo của BR-M01-056 nêu tổng và số theo từng bảng, có nút Xác nhận và nút Từ chối; đếm bằng 0 thì sang bước 4 của LF-M01-03 |
| 3 | Người dùng | Xác nhận | Hệ thống tiếp tục bước 4 của LF-M01-03 và gửi kèm `ConfirmUnitRename` true cho máy chủ |
| 4 | Người dùng | Từ chối | Không ghi, giữ nguyên hộp thoại sửa; `Name` trong cơ sở dữ liệu giữ nguyên |

#### Hậu điều kiện
Sau thêm hoặc sửa thành công: bản ghi có trong danh sách với giá trị vừa lưu. Sau xoá thành công: bản ghi không còn; mã và tên dùng lại được. Core có nhật ký của thao tác.

#### Nghiệm thu
AC-M01-001, AC-M01-002, AC-M01-003, AC-M01-004, AC-M01-005, AC-M01-006, AC-M01-007, AC-M01-008, AC-M01-009, AC-M01-010, AC-M01-011, AC-M01-012, AC-M01-013, AC-M01-014, AC-M01-015, AC-M01-016, AC-M01-017, AC-M01-018, AC-M01-019, AC-M01-026, AC-M01-039, AC-M01-040, AC-M01-044, AC-M01-045, AC-M01-046, AC-M01-047, AC-M01-053, AC-M01-054, AC-M01-055, AC-M01-056, AC-M01-057, AC-M01-058, AC-M01-059, AC-M01-060, AC-M01-061, AC-M01-062, AC-M01-063, AC-M01-072.

#### Nguồn
`01_DanhMucDungChung/03_Unit.md`; DB Phần B.1 (`Unit`) và Phần D. Từ D91 (R10, R9-01-03): cảnh báo xác nhận khi đổi `Name` của đơn vị còn tham chiếu (BR-M01-056).

