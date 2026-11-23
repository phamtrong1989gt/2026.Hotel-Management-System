---
part_of: MOD-08
file: 04_F10_so-trang-folio-toi-da.md
kind: function
function: M08-F10
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F10.md]
---
### M08-F10 Số trang Folio tối đa

#### Mục đích
Cho khách sạn đặt số trang Folio tối đa (CF-08): số bill (trang) mà người dùng chọn được khi ghi giao dịch hoặc chuyển trang; cận trên 99, mặc định 6. Dùng bao nhiêu trang do người ghi chọn, hệ thống không sinh trang theo số khách (D36). Từ hợp đồng 0.4.40 (D89) cùng màn cấu hình này đặt thêm số lượng tối đa của một dòng giao dịch (CF-43, `MaxQuantity`) và công tắc cho nhập tay tiền giờ khi thiếu mốc giờ ở Check-out (CF-46, `AllowManualHourPrice`); tên chức năng giữ nguyên để không đổi mã.

#### Tác nhân và tiền điều kiện
Quản lý, quản trị viên. Phạm vi `per_hotel`. Tiền điều kiện: người dùng đã đăng nhập qua core và chọn một khách sạn. Việc lưu cấu hình ở bảng `FolioSetting` theo hợp đồng 0.4.1 (mục 2.3; OQ-M08-016 đã đóng).

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M08-F10-VIEW | Mục Số trang Folio tối đa trong cấu hình của khách sạn | Xem giá trị hiện hành của khách sạn đã chọn | Luôn hiện |
| M08-F10-EDIT | Ô Số trang Folio tối đa; ô Số lượng tối đa của một dòng giao dịch; công tắc Cho nhập tay tiền giờ khi thiếu mốc giờ; nút Lưu | Sửa và lưu các giá trị cấu hình của `FolioSetting` | Lưu khoá khi một giá trị chưa hợp lệ hoặc đang xử lý |
| - | Nút Đóng | Đóng hộp thoại không lưu | Luôn hiện |

#### Trường dữ liệu

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `Id` | int, tự tăng | có | không nhập | tự sinh | BR-M08-111 |
| `HotelId` | int | có | khách sạn đã chọn; không đổi sau khi tạo | khách sạn đã chọn | BR-M08-001, BR-M08-111 |
| `MaxPage` | int | có | số nguyên từ 1 đến 99; sai thì chặn "Số trang tối đa phải là số nguyên từ 1 đến 99" | 6 | BR-M08-109, BR-M08-110 |
| `MaxQuantity` | decimal(15,3) | có | số từ 1 đến 9,999.999, tối đa 3 chữ số thập phân; sai thì chặn "Số lượng tối đa phải từ 1 đến 9,999.999" | 100 | BR-M08-195, BR-M08-203 |
| `AllowManualHourPrice` | bit | có | bật hoặc tắt | tắt | BR-M08-202, BR-M08-203 |
| `CreatedDate` | datetime2 | có | - | thời điểm tạo | BR-M08-111 |
| `CreatedUser` | int, mã người dùng của core | có | - | người dùng đang đăng nhập | BR-M08-111 |
| `UpdatedDate` | datetime2 | không | - | trống | BR-M08-111 |
| `UpdatedUser` | int, mã người dùng của core | không | - | trống | BR-M08-111 |
| `RequestId` của lệnh lưu | mã do giao diện sinh | có | sinh khi mở hộp thoại, giữ khi bấm Lưu lại, chỉ sinh lại sau lần lưu thành công hoặc `ERR-STATE`; không phải cột của `FolioSetting` | sinh khi mở | BR-M08-212 |
| `ExpectedUpdatedDate` của lệnh lưu | datetime2 | không | `UpdatedDate` của dòng lúc mở hộp thoại, trống thì `CreatedDate`; trống hẳn khi khách sạn chưa có dòng; lệch thì `ERR-STATE`; không phải cột của `FolioSetting` | theo dòng lúc mở | BR-M08-212 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M08-001, BR-M08-002, BR-M08-003, BR-M08-004, BR-M08-005, BR-M08-006, BR-M08-007, BR-M08-008, BR-M08-009, BR-M08-010, BR-M08-011, BR-M08-012, BR-M08-013, BR-M08-014, BR-M08-015, BR-M08-016, BR-M08-017, BR-M08-018, BR-M08-019, BR-M08-020, BR-M08-021, BR-M08-022, BR-M08-023, BR-M08-024, BR-M08-025, BR-M08-026, BR-M08-027, BR-M08-137, BR-M08-193, BR-M08-194, BR-M08-195, BR-M08-196, BR-M08-215.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M08-109 | PHẢI | `MaxPage` là bắt buộc, số nguyên từ 1 đến 99 (cận trên 99), mặc định 6. Giá trị 100 bị loại vì trang 100 dành riêng cho giao dịch đã huỷ. `MaxPage` là số bill (trang) chọn được của một Folio; dùng bao nhiêu trang do người ghi chọn và hệ thống KHÔNG tự tạo trang theo số khách (D36). Hộp thoại cấu hình hiện hướng dẫn: "Mỗi trang là một bill của Folio; muốn mỗi người trả riêng một bill thì đặt số trang tối đa không nhỏ hơn số bill cần dùng." | CF-08; D36; `00_TongQuan.md` mục 2 |
| BR-M08-110 | PHẢI | Đổi `MaxPage` chỉ áp cho thao tác mới, KHÔNG đổi `Page` của giao dịch cũ. Giảm `MaxPage` xuống thấp hơn trang lớn nhất đang có giao dịch hiệu lực (chưa ở trang 100) của khách sạn thì chặn "Không thể giảm xuống [N]: khách sạn đang có giao dịch ở trang [M]". Giao dịch hiệu lực của đơn đã hoàn tất cũng tính, vì thẻ Trang chỉ liệt kê trang từ 1 đến CF-08 nên giao dịch ở trang lớn hơn sẽ không còn thấy [CẦN XÁC NHẬN: OQ-M08-074]. | CF-08; INV-01 |
| BR-M08-111 | PHẢI | Mỗi khách sạn có tối đa một dòng `FolioSetting`. Chưa có dòng thì mọi chức năng dùng 6 và không tạo dòng tự động (CR-07); lưu lần đầu tạo dòng. `CreatedDate`, `CreatedUser` tự điền khi tạo; `UpdatedDate`, `UpdatedUser` để trống đến lần sửa đầu tiên rồi tự điền mỗi lần sửa; mỗi lần lưu core ghi nhật ký thao tác. | CF-08; CR-07; DB quy ước audit (AUD4) |
| BR-M08-203 | PHẢI | Hai cột cấu hình thêm của `FolioSetting` (hợp đồng 0.4.40, D89). `MaxQuantity` (CF-43): số lượng tối đa của một dòng giao dịch khi ghi dịch vụ, từ 1 đến 9,999.999, mặc định 100 khi chưa có dòng cấu hình hoặc cột trống (CR-07); giá trị dùng ở GATE-09 theo BR-M08-195. `AllowManualHourPrice` (CF-46): mặc định tắt, bật thì hộp thoại Check-out cho nhập tiền giờ bằng tay khi thiếu mốc giờ (BR-M08-202). Đổi hai giá trị chỉ áp cho thao tác mới, không đổi giao dịch đã ghi; lưu ghi `AuditLog` giá trị cũ và mới cùng `HotelId` (BR-M08-020) và core ghi nhật ký thao tác. Hạ `MaxQuantity` không bị chặn bởi giao dịch cũ có số lượng lớn hơn. Lưu chung một lần với `MaxPage` (cùng một dòng `FolioSetting`). | CF-43; CF-46; CR-07; D89 |
| BR-M08-212 | PHẢI | Lưu cấu hình `FolioSetting` khi nhiều người cùng làm (D91, đầu vào của M08-F10). Lệnh lưu mang `RequestId` (sinh khi mở hộp thoại, giữ khi bấm Lưu lại, chỉ sinh lại sau lần lưu thành công hoặc `ERR-STATE`, BR-M08-013) và `ExpectedUpdatedDate` (`UpdatedDate` của dòng lúc mở hộp thoại, trống thì `CreatedDate`, trống hẳn khi khách sạn chưa có dòng). Máy chủ tra `RequestId` trước (DC-08), rồi so `ExpectedUpdatedDate` với dòng hiện có: dòng đã được người khác sửa, hoặc chưa có dòng lúc mở mà nay đã có, thì trả `ERR-STATE` "Cấu hình số trang Folio đã được người khác sửa, hãy mở lại hộp thoại" và không ghi gì; nhờ vậy hai quản lý cùng lưu lần đầu không gây lỗi ràng buộc duy nhất `HotelId` không tên (BR-M08-111). Bấm Lưu hai lần cùng `RequestId` chỉ ghi một lần và chỉ một dòng `AuditLog` (BR-M08-203). Lệnh lưu không ghi số liệu theo ngày nên không lấy khoá chia sẻ `TimeSystem` và không nhận `ERR-BUSY` (BR-M08-014); so sánh-rồi-ghi `ExpectedUpdatedDate` trong một giao dịch là đủ chống ghi đè. | BR-M08-111; BR-M08-203; DC-08; CR-07 |

#### Luồng
Luồng riêng của chức năng:

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Mở mục Số trang Folio tối đa | Hộp thoại hiện `MaxPage` hiện hành, hoặc 6 khi chưa có dòng cấu hình (BR-M08-111) |
| 2 | Người dùng | Nhập giá trị mới và bấm Lưu | Hệ thống kiểm 1 đến 99 (BR-M08-109) và kiểm trang đang dùng (BR-M08-110) |
| 3 | Hệ thống | Hợp lệ | Ghi `FolioSetting`, điền các cột audit, core ghi nhật ký thao tác (BR-M08-111) |
| 4 | Hệ thống | Có giao dịch ở trang lớn hơn giá trị mới | Chặn, giữ hộp thoại, không ghi (BR-M08-110) |

#### Hậu điều kiện
Sau lưu thành công: khách sạn có `MaxPage` mới; các hộp thoại ghi, huỷ, chuyển lấy số trang tối đa mới cho thao tác từ lúc đó; giao dịch cũ không đổi.

#### Nghiệm thu
AC-M08-001, AC-M08-030, AC-M08-118, AC-M08-119, AC-M08-120, AC-M08-287, AC-M08-328, AC-M08-329

#### Nguồn
Hợp đồng luồng: CF-08 (số trang Folio tối đa, chủ MOD-08, mặc định 6), CR-07; `06_GiaoDichHoaDon/00_TongQuan.md` mục 2 (`Page` 1 đến 6 là lựa chọn giao diện, 100 là đã huỷ); `DB_CoSoDuLieu.md__1.md` (quy ước audit AUD4). Bảng `FolioSetting` do hợp đồng 0.4.1 định nghĩa ở mục 2.3 (OQ-M08-016 đã đóng). Bổ sung bản 0.4.0: CF-08 có cận trên 99 và ghi chú số bill chọn được của một Folio (hợp đồng luồng 0.4.0, DC-15), quyết định D36 (số trang do người ghi chọn).

