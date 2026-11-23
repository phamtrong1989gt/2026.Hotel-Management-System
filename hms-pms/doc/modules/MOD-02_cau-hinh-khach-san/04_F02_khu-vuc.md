---
part_of: MOD-02
file: 04_F02_khu-vuc.md
kind: function
function: M02-F02
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F02.md]
---
### M02-F02 Khu vực

#### Mục đích
Quản lý các khu vực của một khách sạn (khu phòng nghỉ, bếp, SPA, khu khác). Chỉ khu vực loại `Hotel` mới gán được cho phòng và mới hiện trên sơ đồ phòng.

#### Tác nhân và tiền điều kiện
Quản trị viên. Phạm vi `per_hotel`. Tiền điều kiện: khách sạn đang mở đã có `Id` (tab 3 hết khoá).

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M02-F02-VIEW | Danh sách khu vực của khách sạn đang mở; ô tìm nhanh; bộ lọc Trạng thái | Xem danh sách; cột: `Code`, `Name`, `Type`, `Status` | Luôn hiện |
| M02-F02-ADD | Nút Thêm dòng; nút Lưu dòng | Thêm khu vực bằng dòng sửa tại chỗ (LF-M02-02) | Lưu khoá khi dòng chưa hợp lệ hoặc đang xử lý |
| M02-F02-EDIT | Nút Sửa trên dòng; nút Lưu dòng; công tắc Trạng thái | Sửa khu vực tại chỗ; đổi trạng thái | Lưu khoá khi dòng chưa hợp lệ hoặc đang xử lý; công tắc bị chặn theo BR-M02-012 |
| M02-F02-DELETE | Nút Xoá trên dòng | Xoá khu vực chưa được tham chiếu | Khoá khi đang xử lý; chặn theo BR-M02-010 |
| - | Nút Ngừng sử dụng các phòng của khu vực | Mở tab Phòng với bộ lọc khu vực đang chọn và thao tác Ngừng sử dụng hàng loạt đặt sẵn (M02-F05-BULK_DISABLE); việc ngừng sử dụng chạy ở chức năng Phòng (BR-M02-096) | Chỉ hiện khi khu vực còn phòng đang Sử dụng |
| - | Nút Huỷ trên dòng đang sửa | Bỏ dòng mới chưa lưu hoặc nạp lại giá trị đã lưu của dòng cũ (LF-M02-03 bước 5) | Chỉ hiện khi dòng đang sửa |

#### Trường dữ liệu

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `Id` | int, tự tăng | có | - | tự sinh | Không nhập |
| `HotelId` | int | có | khách sạn đang mở | khách sạn đang mở | BR-M02-002 |
| `Code` | nvarchar | có | tối đa 50 ký tự | - | BR-M02-005, BR-M02-007, BR-M02-008 |
| `Name` | nvarchar | có | tối đa 200 ký tự | - | BR-M02-006, BR-M02-007, BR-M02-008 |
| `Type` | tinyint | có | 0 là Hotel (khu phòng nghỉ), 1 là Kitchen, 2 là SPA, 3 là Other | 3 | BR-M02-023, BR-M02-024, BR-M02-025, BR-M02-026 |
| `Status` | bit | có | true hoặc false | true | BR-M02-009, BR-M02-012 |
| `CreatedDate` | datetime2 | có | - | thời điểm tạo | BR-M02-013 |
| `CreatedUser` | int, mã người dùng của core | có | - | người dùng đang đăng nhập | BR-M02-013 |
| `UpdatedDate` | datetime2 | không | - | trống | BR-M02-013 |
| `UpdatedUser` | int, mã người dùng của core | không | - | trống | BR-M02-013 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M02-001, BR-M02-002, BR-M02-003, BR-M02-004, BR-M02-005, BR-M02-006, BR-M02-007, BR-M02-008, BR-M02-009, BR-M02-010, BR-M02-011, BR-M02-012, BR-M02-013, BR-M02-151, BR-M02-152.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M02-023 | PHẢI | `Type` là bắt buộc và chỉ nhận 0 (Hotel), 1 (Kitchen), 2 (SPA), 3 (Other); mặc định 3 (Other). | `02_DanhMuc/01_Hotel.md` mục 3.2; `DB_CoSoDuLieu.md` Phần B.1 và Phần E (`EZoneType`) |
| BR-M02-024 | PHẢI | Khi lưu khu vực có `Type` là 3 (Other), hệ thống hiện cảnh báo mềm "Khu vực loại khác Hotel sẽ không hiện trên sơ đồ phòng" và vẫn lưu (cảnh báo không chặn). Khu vực có `Type` là 0 (Hotel), 1 (Kitchen) hoặc 2 (SPA) không hiện cảnh báo này: tên loại Kitchen và SPA đã cho biết đó không phải khu phòng nghỉ (QĐ #28), chỉ loại Other mơ hồ nên được nhắc [CẦN XÁC NHẬN: OQ-M02-051]. | QĐ #28; M9 mục 2 dòng 9 |
| BR-M02-025 | PHẢI | Chỉ khu vực có `Type` là 0 (Hotel) và `Status` true mới được chọn khi tạo phòng và mới hiện trên sơ đồ phòng. Khu vực Kitchen, SPA, Other không gán cho phòng ở. | `02_DanhMuc/01_Hotel.md` mục 3.2; `UX_PhanTichManHinh.md` mục 12.3 |
| BR-M02-026 | KHÔNG ĐƯỢC | Khu vực còn phòng (`Room`) tham chiếu KHÔNG ĐƯỢC đổi `Type` sang giá trị khác 0 (Hotel), vì phòng sẽ biến khỏi sơ đồ phòng. Báo "Khu vực đang có phòng, không thể đổi sang loại khác Hotel". Quy tắc này do người viết suy từ BR-M02-025: [CẦN XÁC NHẬN: OQ-M02-013] | `02_DanhMuc/01_Hotel.md` mục 3.2; `M17_MappingDuLieuCuMoi.md` dòng 9 |
| BR-M02-096 | PHẢI | Khi người dùng tắt công tắc Trạng thái của khu vực còn phòng đang Sử dụng, hệ thống chặn theo BR-M02-012 và hiện nút Ngừng sử dụng các phòng của khu vực. Nút mở tab Phòng đã lọc theo khu vực này, chọn sẵn mọi phòng đang Sử dụng của khu vực (nhiều hơn CF-10 phòng thì tự chia lô) và đặt sẵn thao tác Ngừng sử dụng hàng loạt (BR-M02-103, BR-M02-104). Tắt công tắc khu vực chỉ lưu được khi khu vực không còn tầng và phòng đang Sử dụng. | BR-M02-012; DC-13; GAP-39 |

#### Luồng
Áp dụng LF-M02-01, LF-M02-02, LF-M02-03, LF-M02-04. Khác biệt: danh sách hiển thị kiểu sửa tại chỗ; ở LF-M02-02 và LF-M02-03, sau khi kiểm trùng hợp lệ và trước khi ghi, nếu `Type` là 3 (Other) thì hệ thống hiện cảnh báo mềm của BR-M02-024 và vẫn ghi.

#### Hậu điều kiện
Sau thêm hoặc sửa thành công: khu vực có trong danh sách với giá trị vừa lưu. Khu vực `Type` Hotel đang Sử dụng xuất hiện trong danh sách chọn khu vực khi tạo phòng. Sau xoá thành công: khu vực không còn, mã và tên dùng lại được. Core có nhật ký của thao tác.

#### Nghiệm thu
AC-M02-001, AC-M02-002, AC-M02-003, AC-M02-004, AC-M02-005, AC-M02-006, AC-M02-007, AC-M02-008, AC-M02-009, AC-M02-010, AC-M02-011, AC-M02-012, AC-M02-013, AC-M02-014, AC-M02-015, AC-M02-016, AC-M02-017, AC-M02-027, AC-M02-028, AC-M02-029, AC-M02-030, AC-M02-031, AC-M02-118.

#### Nguồn
`02_DanhMuc/01_Hotel.md` mục 3.2 (Zone); `02_DanhMuc/00_TongQuan.md` mục 5; `DB_CoSoDuLieu.md` Phần B.1 (`Zone`), Phần D và Phần E; `UX_PhanTichManHinh.md` mục 12.1 và 12.3; QĐ #28; `M17_MappingDuLieuCuMoi.md` dòng 9.

