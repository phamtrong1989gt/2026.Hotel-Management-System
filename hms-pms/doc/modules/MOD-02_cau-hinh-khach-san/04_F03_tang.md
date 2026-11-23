---
part_of: MOD-02
file: 04_F03_tang.md
kind: function
function: M02-F03
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F03.md]
---
### M02-F03 Tầng

#### Mục đích
Quản lý các tầng của một khu vực. Tầng là cấp trung gian giữa khu vực và phòng; thứ tự hiển thị do `Order` quyết định.

#### Tác nhân và tiền điều kiện
Quản trị viên. Phạm vi `per_hotel`. Tiền điều kiện: khách sạn đang mở đã có `Id` và có ít nhất một khu vực; người dùng chọn một khu vực ở thanh tab ngang của tab 4.

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M02-F03-VIEW | Thanh tab ngang theo khu vực; danh sách tầng của khu vực đang chọn; ô tìm nhanh; bộ lọc Trạng thái | Xem danh sách tầng của một khu vực; cột: `Code`, `Name`, `Order`, `Status` | Luôn hiện |
| M02-F03-ADD | Nút Thêm dòng; nút Lưu dòng | Thêm tầng bằng dòng sửa tại chỗ; `ZoneId` điền sẵn bằng khu vực đang chọn | Lưu khoá khi dòng chưa hợp lệ hoặc đang xử lý |
| M02-F03-EDIT | Nút Sửa trên dòng; nút Lưu dòng; công tắc Trạng thái | Sửa tầng tại chỗ; đổi trạng thái | Lưu khoá khi dòng chưa hợp lệ hoặc đang xử lý; công tắc bị chặn theo BR-M02-012 |
| M02-F03-DELETE | Nút Xoá trên dòng | Xoá tầng chưa được tham chiếu | Khoá khi đang xử lý; chặn theo BR-M02-010 |
| - | Nút Ngừng sử dụng các phòng của tầng | Mở tab Phòng với bộ lọc khu vực và tầng đang chọn và thao tác Ngừng sử dụng hàng loạt đặt sẵn (M02-F05-BULK_DISABLE); việc ngừng sử dụng chạy ở chức năng Phòng (BR-M02-097) | Chỉ hiện khi tầng còn phòng đang Sử dụng |
| - | Nút Huỷ trên dòng đang sửa | Bỏ dòng mới chưa lưu hoặc nạp lại giá trị đã lưu của dòng cũ | Chỉ hiện khi dòng đang sửa |

#### Trường dữ liệu

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `Id` | int, tự tăng | có | - | tự sinh | Không nhập |
| `HotelId` | int | có | khách sạn đang mở | khách sạn đang mở | BR-M02-002 |
| `ZoneId` | int, tham chiếu `Zone` | có | khu vực cùng khách sạn | khu vực đang chọn | BR-M02-003, BR-M02-027 |
| `Code` | nvarchar | có | tối đa 50 ký tự | - | BR-M02-005, BR-M02-007, BR-M02-008 |
| `Name` | nvarchar | có | tối đa 200 ký tự | - | BR-M02-006, BR-M02-007, BR-M02-008, BR-M02-095 |
| `Order` | int | có | số nguyên từ 0 đến 9999, không bắt buộc duy nhất | điền sẵn khi thêm: `Order` lớn nhất của các tầng cùng khu vực cộng 1 (1 khi khu vực chưa có tầng) | BR-M02-028, BR-M02-151 |
| `Status` | bit | có | true hoặc false | true | BR-M02-009, BR-M02-012 |
| `CreatedDate` | datetime2 | có | - | thời điểm tạo | BR-M02-013 |
| `CreatedUser` | int, mã người dùng của core | có | - | người dùng đang đăng nhập | BR-M02-013 |
| `UpdatedDate` | datetime2 | không | - | trống | BR-M02-013 |
| `UpdatedUser` | int, mã người dùng của core | không | - | trống | BR-M02-013 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M02-001, BR-M02-002, BR-M02-003, BR-M02-004, BR-M02-005, BR-M02-006, BR-M02-007, BR-M02-008, BR-M02-009, BR-M02-010, BR-M02-011, BR-M02-012, BR-M02-013, BR-M02-151, BR-M02-152.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M02-027 | PHẢI | `ZoneId` là bắt buộc, tự điền bằng khu vực đang chọn ở thanh tab ngang và KHÔNG đổi được, kể cả khi sửa. | `02_DanhMuc/01_Hotel.md` mục 3.2 |
| BR-M02-028 | PHẢI | `Order` là bắt buộc; khi thêm tầng ô điền sẵn bằng `Order` lớn nhất của các tầng cùng khu vực cộng 1 (1 khi khu vực chưa có tầng) và người dùng sửa được; hệ thống chỉ điền sẵn lúc mở dòng thêm, KHÔNG tự tăng khi lưu và KHÔNG điền lại khi người dùng xoá trắng ô (OQ-M02-050, mặc định theo D91). Giới hạn: số nguyên từ 0 đến 9999, không bắt buộc duy nhất (OQ-M02-020 đã đóng theo D89); ngoài khoảng bị từ chối "Thứ tự phải là số nguyên từ 0 đến 9999" (BR-M02-151). Tầng chỉ thêm dưới khu vực đang Sử dụng và chỉ bật lại khi khu vực đang Sử dụng (BR-M02-152) | `02_DanhMuc/01_Hotel.md` mục 3.2 |
| BR-M02-029 | KHÔNG ĐƯỢC | `Floor` KHÔNG có cột `Type` (bản cũ chỉ có giá trị `Default`, không có ý nghĩa). | `02_DanhMuc/00_TongQuan.md` mục 5; `M17_MappingDuLieuCuMoi.md` dòng 8 |
| BR-M02-095 | PHẢI | `Floor.Name` duy nhất theo (`HotelId`, `ZoneId`): hai khu vực của cùng khách sạn có thể cùng có tầng "Tầng 5", nhưng một khu vực không có hai tầng cùng tên (so sánh không phân biệt hoa thường, bỏ khoảng trắng đầu cuối, tính cả tầng Ngừng sử dụng). Trùng thì từ chối với "Tên đã tồn tại" dưới ô `Name`. `Floor.Code` duy nhất theo `HotelId`: [CẦN XÁC NHẬN: OQ-M02-028]. `ZoneId` không đổi được sau khi tạo (BR-M02-027) nên không có trường hợp đổi khu vực gây trùng tên. | INV-10; BR-M02-005; BR-M02-006 |
| BR-M02-097 | PHẢI | Khi người dùng tắt công tắc Trạng thái của tầng còn phòng đang Sử dụng, hệ thống chặn theo BR-M02-012 và hiện nút Ngừng sử dụng các phòng của tầng. Nút mở tab Phòng đã lọc theo khu vực và tầng này, chọn sẵn mọi phòng đang Sử dụng của tầng (nhiều hơn CF-10 phòng thì tự chia lô) và đặt sẵn thao tác Ngừng sử dụng hàng loạt (BR-M02-103, BR-M02-104). Tắt công tắc tầng chỉ lưu được khi tầng không còn phòng đang Sử dụng. | BR-M02-012; DC-13; GAP-39 |

#### Luồng
Áp dụng LF-M02-01, LF-M02-02, LF-M02-03, LF-M02-04. Khác biệt: danh sách hiển thị kiểu sửa tại chỗ và lọc theo khu vực đang chọn ở thanh tab ngang.

#### Hậu điều kiện
Sau thêm hoặc sửa thành công: tầng có trong danh sách của khu vực với giá trị vừa lưu và xuất hiện trong danh sách chọn tầng khi tạo phòng. Sau xoá thành công: tầng không còn, mã và tên dùng lại được. Core có nhật ký của thao tác.

#### Nghiệm thu
AC-M02-001, AC-M02-002, AC-M02-003, AC-M02-004, AC-M02-005, AC-M02-006, AC-M02-007, AC-M02-008, AC-M02-009, AC-M02-010, AC-M02-011, AC-M02-012, AC-M02-013, AC-M02-014, AC-M02-015, AC-M02-016, AC-M02-017, AC-M02-032, AC-M02-033, AC-M02-034, AC-M02-116, AC-M02-119, AC-M02-213.

#### Nguồn
`02_DanhMuc/01_Hotel.md` mục 3.2 (Floor); `02_DanhMuc/00_TongQuan.md` mục 5; `DB_CoSoDuLieu.md` Phần B.1 (`Floor`) và Phần D; `UX_PhanTichManHinh.md` mục 12.1; `M17_MappingDuLieuCuMoi.md` dòng 8.

