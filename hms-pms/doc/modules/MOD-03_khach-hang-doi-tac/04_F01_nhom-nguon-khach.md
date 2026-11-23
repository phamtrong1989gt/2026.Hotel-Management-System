---
part_of: MOD-03
file: 04_F01_nhom-nguon-khach.md
kind: function
function: M03-F01
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F01.md]
---
## 4. Đặc tả chức năng

### M03-F01 Nhóm nguồn khách

#### Mục đích
Quản lý danh mục nhóm nguồn khách hay kênh bán của một khách sạn (ví dụ Khách lẻ, Đại lý, OTA, Khách quen hoặc Công ty). Nhóm nguồn khách là khoá tra bảng giá mặc định khi đặt phòng (MOD-04) của cùng khách sạn; mỗi đối tác thuộc đúng một nhóm của khách sạn đó.

#### Tác nhân và tiền điều kiện
Quản trị viên. Phạm vi `per_hotel`: người dùng chọn một khách sạn khi vào chức năng, chọn rồi không đổi (D13); danh sách chọn lấy khách sạn Sử dụng của MOD-02 (VW-07). Riêng bộ lọc của màn danh sách và tìm có ô Khách sạn để xem hồ sơ của khách sạn khác ở chế độ chỉ đọc; khách sạn chọn lúc mở vẫn là khách sạn ghi (BR-M03-138). Tiền điều kiện: người dùng đã đăng nhập qua core.

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M03-F01-VIEW | Ô tìm nhanh; ô Khách sạn (bộ lọc, BR-M03-138); bộ lọc Trạng thái (Tất cả, Sử dụng, Không sử dụng); phân trang; tiêu đề cột | Xem, tìm, lọc, sắp xếp danh sách nhóm của khách sạn đang xem (mặc định là khách sạn đã chọn lúc mở; đổi ô Khách sạn để xem khách sạn khác ở chế độ chỉ đọc, BR-M03-138); cột: `Code`, `Name`, `IsOta` (hiện nhãn "OTA" khi true), `Status`; ô tìm nhanh khớp `Code` hoặc `Name` [CẦN XÁC NHẬN: OQ-M03-002] | Luôn hiện |
| M03-F01-ADD | Nút Thêm mới; ô tick Nhóm OTA; nút Lưu khi thêm | Thêm nhóm nguồn khách; ô tick Nhóm OTA mặc định không tick (BR-M03-184) | Lưu khoá khi form chưa hợp lệ hoặc đang xử lý; khoá khi màn chỉ đọc (BR-M03-138) |
| M03-F01-EDIT | Nút Sửa trên dòng; ô tick Nhóm OTA; nút Lưu khi sửa; công tắc Trạng thái | Sửa nhóm, đổi cờ Nhóm OTA, đổi trạng thái | Lưu khoá khi form chưa hợp lệ hoặc đang xử lý; khoá khi màn chỉ đọc (BR-M03-138) |
| M03-F01-DELETE | Nút Xoá trong hộp thoại sửa | Xoá nhóm chưa được tham chiếu | Chỉ hiện khi sửa; khoá khi đang xử lý; chặn khi có tham chiếu (BR-M03-013); khoá khi màn chỉ đọc (BR-M03-138) |
| - | Nút Đóng | Đóng hộp thoại không lưu | Luôn hiện trong hộp thoại |
| - | Biểu tượng hợp lệ | Báo đã nhập đủ hoặc chưa đủ thông tin | Luôn hiện trong hộp thoại |

#### Trường dữ liệu

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `Id` | int, tự tăng | có | - | tự sinh | Không nhập |
| `HotelId` | int, tham chiếu `Hotel` | có | khách sạn đã chọn, không đổi sau khi tạo | khách sạn đã chọn | BR-M03-001 |
| `Code` | nvarchar | có | tối đa 50 ký tự | - | BR-M03-004, BR-M03-005, BR-M03-008, BR-M03-009, BR-M03-010 |
| `Name` | nvarchar | có | tối đa 200 ký tự | - | BR-M03-006, BR-M03-007, BR-M03-008, BR-M03-009, BR-M03-010 |
| `Status` | bit | có | true hoặc false | true | BR-M03-011, BR-M03-012 |
| `IsOta` | bit | có | true hoặc false; ô tick "Nhóm OTA", không tick là false | false | BR-M03-184 |
| `CreatedDate` | datetime2 | có | - | thời điểm tạo | BR-M03-015 |
| `CreatedUser` | int, mã người dùng của core | có | - | người dùng đang đăng nhập | BR-M03-015 |
| `UpdatedDate` | datetime2 | không | - | trống | BR-M03-015 |
| `UpdatedUser` | int, mã người dùng của core | không | - | trống | BR-M03-015 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M03-001, BR-M03-002, BR-M03-003, BR-M03-136, BR-M03-138.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M03-004 | PHẢI | `Code` là trường bắt buộc, tối đa 50 ký tự. | `01_PartnerGroup.md` mục 3 |
| BR-M03-005 | PHẢI | `Code` duy nhất vĩnh viễn trong một khách sạn (cùng `HotelId`), kể cả với nhóm đã Ngừng sử dụng. So sánh không phân biệt hoa thường, sau khi bỏ khoảng trắng đầu và cuối. Ràng buộc duy nhất là loại thông thường, không phải chỉ mục lọc theo `Status`. | DB Phần C Nguyên tắc 1; INV-10; M15 test 3 |
| BR-M03-006 | PHẢI | `Name` là trường bắt buộc, tối đa 200 ký tự. | `01_PartnerGroup.md` mục 3 |
| BR-M03-007 | PHẢI | `Name` duy nhất vĩnh viễn trong một khách sạn (cùng `HotelId`), chặn cứng, cùng cách so sánh và phạm vi với `Code`, kể cả với nhóm đã Ngừng sử dụng. Chốt ngày 2026-09-08. | `01_PartnerGroup.md` mục 3, mục 4; M9 §3 dòng 5; INV-10 |
| BR-M03-008 | PHẢI | Mã hoặc tên của nhóm đã bị xoá thật được dùng lại. Mã hoặc tên của nhóm chỉ Ngừng sử dụng KHÔNG được dùng lại. | DB Phần C Nguyên tắc 1 |
| BR-M03-009 | PHẢI | Khi `Code` hoặc `Name` trùng, hệ thống từ chối lưu, hiện lỗi "Mã đã tồn tại" hoặc "Tên đã tồn tại" ngay dưới đúng trường trùng và không ghi dữ liệu. Khi sửa, kiểm tra trùng loại trừ chính nhóm đang sửa. | `01_PartnerGroup.md` mục 3 |
| BR-M03-010 | PHẢI | Khi sửa, không trường nào bị khoá sau khi tạo, kể cả `Code`. Các đơn và đối tác đã gắn nhóm vẫn trỏ đúng nhóm theo `Id`. | `01_PartnerGroup.md` mục 3 |
| BR-M03-011 | PHẢI | `Status` mặc định `true` (Sử dụng) khi thêm. [CẦN XÁC NHẬN: OQ-M03-002] | `01_PartnerGroup.md` (nguồn không nêu mặc định) |
| BR-M03-012 | PHẢI | Nhóm `Status=false` (Ngừng sử dụng) bị ẩn khỏi danh sách chọn khi tạo mới ở module khác (chọn nhóm cho đối tác, chọn nhóm khi tạo đơn, chọn nhóm khi lập bảng giá) và vẫn hiển thị đúng ở dữ liệu lịch sử và báo cáo đã gắn nó. | DB Phần C Nguyên tắc 1 |
| BR-M03-013 | PHẢI | Trước khi cho nút Xoá hoạt động, hệ thống đếm số bản ghi đang tham chiếu nhóm: `Partner` (cột `PartnerGroupId`), `Reservation` của MOD-06 (cột `PartnerGroupId`) và bảng giá của MOD-04 (cột `PartnerGroupId` của giá theo ngày, giá theo giờ, phụ phí đến sớm và về muộn). Có tham chiếu thì chặn xoá, hiện "Không thể xoá vì đã có N bản ghi khác sử dụng" (N là số đếm được) và chỉ cho chuyển sang Ngừng sử dụng. | DB Phần C Nguyên tắc 1, 2, 4; DB Phần D; M9 §3 dòng 1 |
| BR-M03-014 | PHẢI | Khi không có tham chiếu, Xoá là xoá thật và luôn hiện hộp thoại xác nhận trước khi xoá. | `01_PartnerGroup.md` mục 3 |
| BR-M03-015 | PHẢI | `CreatedDate` và `CreatedUser` tự điền khi tạo. `UpdatedDate` và `UpdatedUser` để trống cho tới lần sửa đầu tiên, từ đó tự điền ở mỗi lần sửa. Người dùng không nhập bốn trường này. | DB quy ước audit (AUD4) |
| BR-M03-016 | KHÔNG ĐƯỢC | Module này KHÔNG có lớp giá hay cột giá riêng theo `PartnerId`. Muốn ưu đãi riêng cho một đối tác thì tạo một nhóm nguồn khách mới chỉ chứa đối tác đó. | `01_PartnerGroup.md` mục 1 |
| BR-M03-184 | PHẢI | Cờ `IsOta` của nhóm nguồn khách (D93, hợp đồng 0.4.46, mục 2.3, KT-8). Ô tick "Nhóm OTA" ở form thêm và sửa, mặc định không tick (false); khách sạn tự tick cho nhóm của kênh OTA (ví dụ Booking.com, Agoda), nhiều nhóm tick được, và sửa được ở mọi lúc kể cả nhóm đã có đơn: đổi cờ chỉ ảnh hưởng hoá đơn lập sau đó ở MOD-09, không đổi đơn, không đổi giá, không hồi tố hoá đơn đã lập. Nhóm có từ trước bản này nhận false (CR-01). VW-09 công bố `IsOta` cùng `Id`, `HotelId`, `Code`, `Name`, `Status` của nhóm (nhóm (a), kể cả nhóm Ngừng sử dụng để đơn cũ vẫn nhận đúng cờ); MOD-09 đọc cờ này để đặt người mua mặc định của hoá đơn là đối tác của đơn khi nhóm nguồn khách của đơn là nhóm OTA (XF-14 bước 2). MOD-03 KHÔNG tự đoán nhóm OTA theo `Code` hay `Name`. Đổi cờ có nhật ký thao tác của core như mọi cột. | D93; hợp đồng 0.4.46 (mục 2.3 cột `PartnerGroup.IsOta`, VW-09, XF-14 bước 2); KT-8 |

Giao diện cũ có ô `Note` cho nhóm nguồn khách (tối đa 1000 ký tự) nhưng từ điển dữ liệu không có cột `Note`; module này không có trường `Note` cho nhóm [CẦN XÁC NHẬN: OQ-M03-001].

#### Luồng
Áp dụng LF-M03-01, LF-M03-02, LF-M03-03, LF-M03-04. Các bước khác biệt:

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | LF-M03-01 bước 2: nhập chuỗi vào ô tìm nhanh | Danh sách còn nhóm có `Code` hoặc `Name` chứa chuỗi nhập |
| 2 | Người dùng | LF-M03-01 bước 3: chọn bộ lọc Trạng thái | Danh sách còn nhóm có `Status` tương ứng (Tất cả, Sử dụng, Không sử dụng) |
| 3 | Hệ thống | LF-M03-02 bước 3 và LF-M03-03 bước 2: kiểm `Code` và `Name` | Kiểm bắt buộc, độ dài (BR-M03-004, BR-M03-006) và trùng cứng (BR-M03-005, BR-M03-007); không có cảnh báo mềm |
| 4 | Hệ thống | LF-M03-04 bước 1: đếm tham chiếu | Đếm ở `Partner`, `Reservation`, bảng giá (BR-M03-013) |
| 5 | Hệ thống | LF-M03-04 bước 4: xoá thật | Mã và tên của nhóm đã xoá được dùng lại (BR-M03-008) |
| 6 | Người dùng | LF-M03-01 bước 5: đổi ô Khách sạn trong bộ lọc | Danh sách nhóm của khách sạn vừa chọn; khác khách sạn đã chọn lúc mở thì chỉ đọc, hiện nhãn "Đang xem khách sạn <tên> (chỉ đọc)" và khoá nút ghi (BR-M03-138) |

#### Hậu điều kiện
Sau thêm hoặc sửa thành công: nhóm có trong danh sách với giá trị vừa lưu; nhóm đang Sử dụng xuất hiện trong danh sách chọn của MOD-03, MOD-04, MOD-06 của cùng khách sạn. Sau xoá thành công: nhóm không còn; mã và tên dùng lại được. Core có nhật ký của thao tác.

#### Nghiệm thu
AC-M03-001, AC-M03-002, AC-M03-003, AC-M03-004, AC-M03-005, AC-M03-006, AC-M03-007, AC-M03-008, AC-M03-009, AC-M03-010, AC-M03-011, AC-M03-012, AC-M03-013, AC-M03-127, AC-M03-136, AC-M03-201.

#### Nguồn
`03_KhachHangDoiTac/01_PartnerGroup.md`; `03_KhachHangDoiTac/00_TongQuan.md`; DB Phần B.2 (`PartnerGroup`), Phần C Nguyên tắc 1, 2, 4 và Phần D; M9 §3 dòng 1 và 5; `UX_PhanTichManHinh` mục 11 (khuôn danh mục, bộ lọc trạng thái); M15 test 3; QĐ #1; D75; D76.

