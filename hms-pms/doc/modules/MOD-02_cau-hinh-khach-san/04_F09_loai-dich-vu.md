---
part_of: MOD-02
file: 04_F09_loai-dich-vu.md
kind: function
function: M02-F09
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F09.md]
---
### M02-F09 Loại dịch vụ

#### Mục đích
Quản lý các loại dịch vụ và loại thanh toán của khách sạn (ví dụ "Phòng", "Minibar", "Thanh toán tiền", "Đặt cọc", "Hoàn tiền"). Loại dịch vụ quyết định bản chất (`Nature`), việc có bắt buộc gắn phòng (`RequireRoom`) và, với thanh toán, dấu của số tiền (`PaymentKind`) của mọi dịch vụ thuộc loại đó.

#### Tác nhân và tiền điều kiện
Quản trị viên. Phạm vi `per_hotel`. Tiền điều kiện: khách sạn đang mở đã có `Id` (tab 2 hết khoá). Màn hình gồm hai khung: khung trái là danh sách loại dịch vụ (chức năng này), khung phải là danh sách dịch vụ của loại đang chọn (M02-F10).

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M02-F09-VIEW | Khung trái; ô tìm nhanh; bộ lọc `Nature` (Tất cả, Revenue, Payment); bộ lọc Trạng thái; phân trang | Xem danh sách loại dịch vụ của khách sạn đang mở; cột: `Code`, `Name`, `Nature`, `RequireRoom`, `PaymentKind`, `Status`; chọn một dòng thì khung phải nạp dịch vụ của loại đó | Luôn hiện |
| M02-F09-ADD | Nút Thêm loại; nút Lưu khi thêm | Mở hộp thoại nhỏ thêm loại dịch vụ | Lưu khoá khi form chưa hợp lệ hoặc đang xử lý |
| M02-F09-EDIT | Nút Sửa trên dòng; nút Lưu khi sửa; công tắc Trạng thái | Sửa loại dịch vụ; đổi trạng thái | Lưu khoá khi form chưa hợp lệ hoặc đang xử lý; `Nature`, `RequireRoom` và `PaymentKind` khoá theo BR-M02-058; công tắc Trạng thái bị chặn theo BR-M02-012 |
| M02-F09-DELETE | Nút Xoá trong hộp thoại sửa | Xoá loại dịch vụ chưa được tham chiếu | Chỉ hiện khi sửa; khoá khi đang xử lý; chặn theo BR-M02-010 |
| - | Nút Đóng | Đóng hộp thoại không lưu | Luôn hiện trong hộp thoại |
| - | Biểu tượng hợp lệ | Báo đã nhập đủ hoặc chưa đủ thông tin | Luôn hiện trong hộp thoại |

#### Trường dữ liệu

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `Id` | int, tự tăng | có | - | tự sinh | Không nhập |
| `HotelId` | int | có | khách sạn đang mở | khách sạn đang mở | BR-M02-002 |
| `Code` | nvarchar | có | tối đa 50 ký tự | - | BR-M02-005, BR-M02-007, BR-M02-008 |
| `Name` | nvarchar | có | tối đa 200 ký tự | - | BR-M02-006, BR-M02-007, BR-M02-008 |
| `Nature` | tinyint | có | 0 là Revenue (dịch vụ khách dùng), 1 là Payment (thanh toán) | - | BR-M02-056, BR-M02-058 |
| `RequireRoom` | bit | có | true hoặc false | điền sẵn false khi `Nature` là 1; không điền sẵn khi `Nature` là 0 | BR-M02-056, BR-M02-059, BR-M02-154 |
| `PaymentKind` | tinyint | có khi `Nature` là 1; trống khi `Nature` là 0 | 0 là Payment, 1 là Deposit, 2 là Refund, 3 là Receivable | 0 khi `Nature` là 1 | BR-M02-057, BR-M02-058, BR-M02-060 |
| `Status` | bit | có | true hoặc false | true | BR-M02-009, BR-M02-012 |
| `CreatedDate` | datetime2 | có | - | thời điểm tạo | BR-M02-013 |
| `CreatedUser` | int, mã người dùng của core | có | - | người dùng đang đăng nhập | BR-M02-013 |
| `UpdatedDate` | datetime2 | không | - | trống | BR-M02-013 |
| `UpdatedUser` | int, mã người dùng của core | không | - | trống | BR-M02-013 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M02-001, BR-M02-002, BR-M02-003, BR-M02-004, BR-M02-005, BR-M02-006, BR-M02-007, BR-M02-008, BR-M02-009, BR-M02-010, BR-M02-011, BR-M02-012, BR-M02-013, BR-M02-151, BR-M02-152.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M02-056 | PHẢI | `Nature` là bắt buộc: 0 (Revenue, dịch vụ khách dùng và ghi doanh thu) hoặc 1 (Payment, thanh toán). `RequireRoom` là bắt buộc: true nghĩa là giao dịch của mọi dịch vụ thuộc loại này PHẢI gắn một phòng-đơn cụ thể; false nghĩa là có thể để trống (loại Đặt cọc dùng giá trị này); chọn `Nature` 1 thì ô `RequireRoom` điền sẵn false (BR-M02-154). Chọn `Nature` trước vì nó quyết định các trường hiện ở dịch vụ con. | `02_DanhMuc/01_Hotel.md` mục 3.4 (BP-03); `DB_CoSoDuLieu.md` Phần B.1 và Phần E (`ETransactionNature`) |
| BR-M02-057 | PHẢI | `PaymentKind` là bắt buộc khi `Nature` là 1: 0 (Payment, thanh toán), 1 (Deposit, đặt cọc), 2 (Refund, hoàn tiền), 3 (Receivable, ghi công nợ đối tác); mặc định 0. Khi `Nature` là 0 thì ô ẩn và để trống (không áp dụng). Giá trị mới chỉ thêm ở cuối, không đổi số cũ (CR-02). Dấu của số tiền theo `PaymentKind` do MOD-08 gán theo DC-09. | hợp đồng luồng mục 2.3; DC-09; GAP-19; CR-02 |
| BR-M02-058 | KHÔNG ĐƯỢC | `Nature`, `RequireRoom` và `PaymentKind` của loại dịch vụ là thuộc tính khoá: khi DC-12 đếm tham chiếu tới loại dịch vụ lớn hơn 0 thì KHÔNG đổi được ba thuộc tính này. Mọi dịch vụ thuộc loại (kể cả dịch vụ đã Ngừng sử dụng) là tham chiếu; loại chưa có dịch vụ nào thì đổi tự do. | DC-12; INV-10; M9 mục 2 dòng 3; `02_DanhMuc/01_Hotel.md` mục 3.4; OQ-M02-016 (đã đóng) |
| BR-M02-059 | PHẢI | Khi việc đổi thuộc tính khoá bị chặn theo BR-M02-058, hệ thống hiện "Không thể đổi vì đã có N bản ghi khác sử dụng; hãy tạo loại dịch vụ và dịch vụ mới với thuộc tính cần dùng" kèm danh sách bảng và số lượng do DC-12 trả về, và không ghi. | DC-12; `DB_CoSoDuLieu.md` Phần D (ServiceType) |
| BR-M02-060 | PHẢI | Thêm loại dịch vụ và phương thức thanh toán mới bằng dữ liệu cấu hình, không sửa mã (EP-01). Loại dịch vụ thiếu `PaymentKind` được hiểu là 0 (Payment). Hệ thống KHÔNG có bảng `ServiceGroup`: nhóm dịch vụ chính là `Nature` cộng các loại dịch vụ do khách sạn tự cấu hình. | EP-01; GAP-19; `02_DanhMuc/00_TongQuan.md` mục 5 |

#### Luồng
Áp dụng LF-M02-01, LF-M02-02, LF-M02-03, LF-M02-04. Khác biệt: danh sách hiển thị ở khung trái, chọn một dòng thì khung phải nạp dịch vụ của loại (M02-F10). Ở LF-M02-02 bước 1, hộp thoại yêu cầu chọn `Nature` trước; chọn 1 (Payment) thì hiện thêm ô `PaymentKind`, chọn 0 (Revenue) thì ẩn ô này. Ở LF-M02-03, việc đổi `Nature`, `RequireRoom` hoặc `PaymentKind` của loại đã có dịch vụ bị chặn với thông báo của BR-M02-059 (DC-12).

#### Hậu điều kiện
Sau thêm hoặc sửa thành công: loại dịch vụ có trong danh sách; dịch vụ thuộc loại lấy hành vi từ `Nature`, `RequireRoom`, `PaymentKind` của loại. Sau xoá thành công: loại không còn, mã và tên dùng lại được. Core có nhật ký của thao tác.

#### Nghiệm thu
AC-M02-001, AC-M02-002, AC-M02-003, AC-M02-004, AC-M02-005, AC-M02-006, AC-M02-007, AC-M02-008, AC-M02-009, AC-M02-010, AC-M02-011, AC-M02-012, AC-M02-013, AC-M02-014, AC-M02-015, AC-M02-016, AC-M02-017, AC-M02-068, AC-M02-069, AC-M02-070, AC-M02-071, AC-M02-072, AC-M02-073, AC-M02-231.

#### Nguồn
`02_DanhMuc/01_Hotel.md` mục 3.4 (ServiceType, BP-03); `02_DanhMuc/00_TongQuan.md` mục 5; `DB_CoSoDuLieu.md` Phần B.1 (`ServiceType`), Phần D và Phần E; `M9_QuyTacValidate.md` mục 2 dòng 3; `UX_PhanTichManHinh.md` mục 12.1 và 12.3; hợp đồng luồng mục 2.3, DC-09, GAP-19, EP-01. Khác bản cũ: thêm cột `PaymentKind`. Nguồn lệch nhau về việc đổi `Nature` và `RequireRoom` sau khi đã có giao dịch (`M9` và `01_Hotel.md` chặn cứng `Nature`; `DB_CoSoDuLieu.md` Phần D cho phép kèm cảnh báo); hợp đồng 0.3.5 đã chốt bằng DC-12 (OQ-M02-016 đã đóng): đếm tham chiếu lớn hơn 0 thì chặn đổi. Phần D ghi loại dịch vụ bị chặn xoá khi "đang là một trong bốn cấu hình đặc biệt của khách sạn" trong khi bốn cột tham chiếu dịch vụ chứ không tham chiếu loại: SRS này xử lý bằng BR-M02-058 và BR-M02-012 (loại không ngừng sử dụng khi còn dịch vụ Sử dụng, và dịch vụ đang gán thì không ngừng sử dụng được).

