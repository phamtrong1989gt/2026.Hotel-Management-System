---
part_of: MOD-11
file: 04_F04_nhat-ky-dong-ngay.md
kind: function
function: M11-F04
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F04.md]
---
### M11-F04 Nhật ký đóng ngày

#### Mục đích
Cho kế toán và quản lý xem lịch sử mọi lần Đóng ngày, Mở lại ngày và Sửa ngày hệ thống của khách sạn đang chọn: ngày, loại, người thực hiện, thời gian, ghi chú, ngày trước khi sửa, và với mỗi lần Đóng ngày: kết quả bộ kiểm toàn vẹn và số liệu niêm phong. Chỉ đọc, làm nguồn truy vết cho báo cáo Night Audit của MOD-15.

#### Tác nhân và tiền điều kiện
Kế toán, Quản lý. Phạm vi `per_hotel`: khách sạn đã chọn, chọn rồi không đổi. Tiền điều kiện: người dùng đã đăng nhập qua core và khách sạn thuộc tập khách sạn được gán (INV-05).

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M11-F04-VIEW | Bảng nhật ký (cột Ngày, Loại, Người thực hiện, Thời gian, Ghi chú, Ngày trước khi sửa; với dòng Đóng ngày thêm Số kiểm, Số cảnh báo, Số cảnh báo cao, Thời gian kiểm, Tóm tắt kiểm, Niêm phong); bộ lọc Từ ngày và Đến ngày; bộ lọc Loại (Tất cả, Đóng ngày, Mở lại ngày, Sửa ngày hệ thống); phân trang; tiêu đề cột | Xem, lọc, sắp xếp nhật ký đóng ngày, mở lại ngày và sửa ngày hệ thống của khách sạn đang chọn | Luôn hiện, chỉ đọc; không có nút Thêm, Sửa, Xoá (BR-M11-050) |

#### Trường dữ liệu

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `Id` | int, tự tăng | có | - | tự sinh | Không nhập; BR-M11-005 |
| `HotelId` | int | có | tham chiếu `Hotel.Id` | khách sạn đang chọn | BR-M11-001 |
| `Date` | datetime2 | có | ngày được thao tác, giờ 00:00:00; không đổi sau khi ghi | - | BR-M11-024, BR-M11-045, BR-M11-051 |
| `Action` | tinyint | có | 0=Close (hiện "Đóng ngày"), 1=Reopen (hiện "Mở lại ngày"), 2=SetDate (hiện "Sửa ngày hệ thống"); giá trị mới chỉ thêm ở cuối (CR-02) | - | BR-M11-051 |
| `UserId` | int, mã người dùng của core | có | hiện tên người dùng theo core | người thực hiện | BR-M11-008, BR-M11-051 |
| `CreatedDate` | datetime2 | có | giờ Việt Nam UTC+7 | thời điểm ghi | BR-M11-006, BR-M11-051 |
| `PreviousDate` | date | không | ngày hệ thống trước khi sửa; chỉ có giá trị ở dòng SetDate, trống ở dòng Close và Reopen | trống | BR-M11-051, BR-M11-071 |
| `CheckCount` | int | không | chỉ dòng Close; trống ở dòng Close cũ, dòng Reopen và dòng SetDate (hiện "Chưa có dữ liệu kiểm" ở dòng Close cũ) | trống | BR-M11-085, BR-M11-090 |
| `WarningCount` | int | không | chỉ dòng Close; số vướng cảnh báo mà lần chạy có hiệu lực của Đóng ngày ghi nhận | trống | BR-M11-085, BR-M11-090 |
| `HighWarningCount` | int, tính ra, không lưu thành cột | không | tính từ các phần mức `H` của `CheckSummary` | 0 | BR-M11-087, BR-M11-090 |
| `CheckDurationMs` | int | không | chỉ dòng Close; thời gian kiểm, mili giây | trống | BR-M11-085, BR-M11-090 |
| `CheckSummary` | nvarchar(max) | không | chỉ dòng Close; hiện tách thành từng dòng gồm mã kiểm, mức, số vướng, số vướng theo người, lý do | trống | BR-M11-085, BR-M11-090 |
| `SealTransactionCount`, `SealRevenue`, `SealPayment`, `SealCash` | int, decimal(15,2) | không | chỉ dòng Close; bốn số niêm phong của ngày vừa đóng | trống | BR-M11-086, BR-M11-090 |
| `Note` | nvarchar(500) | không | tối đa 500 ký tự; bắt buộc với dòng Reopen và dòng SetDate | - | BR-M11-028, BR-M11-035, BR-M11-069, BR-M11-051 |
| `LogFromDate` | date, bộ lọc | không | không lớn hơn `LogToDate`; cho phép chỉ nhập một đầu | trống | BR-M11-054 |
| `LogToDate` | date, bộ lọc | không | không nhỏ hơn `LogFromDate`; cho phép chỉ nhập một đầu | trống | BR-M11-054 |
| `ActionFilter` | enum, bộ lọc | không | Tất cả, Đóng ngày (0), Mở lại ngày (1), Sửa ngày hệ thống (2); giá trị khác bị từ chối khi gọi thẳng API | Tất cả | BR-M11-054 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M11-001, BR-M11-002, BR-M11-003, BR-M11-004, BR-M11-005, BR-M11-006, BR-M11-007, BR-M11-008, BR-M11-009.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M11-050 | KHÔNG ĐƯỢC | Nhật ký đóng ngày chỉ đọc: chức năng KHÔNG ĐƯỢC có nút Thêm, Sửa hay Xoá. Mọi dòng do TX-08 (Đóng ngày, Mở lại ngày) và TX-18 (Sửa ngày hệ thống) ghi. | `01_DongNgay.md` mục 3 (chỉ đọc); INV-01 |
| BR-M11-051 | PHẢI | Mỗi dòng hiện: Ngày (`Date`), Loại (`Action`: 0 Close hiện "Đóng ngày", 1 Reopen hiện "Mở lại ngày", 2 SetDate hiện "Sửa ngày hệ thống"), Người thực hiện (`UserId`, hiện tên người dùng của core), Thời gian (`CreatedDate`), Ghi chú (`Note`) và Ngày trước khi sửa (`PreviousDate`, chỉ dòng SetDate có giá trị). Cột người thực hiện của bảng là `UserId`, không phải `CreatedUser`: [LỆCH: OQ-M11-006] | `01_DongNgay.md` mục 3 và mục 5; DB Phần B.6; DB Quy ước audit; XF-31; 0.4.0 |
| BR-M11-052 | PHẢI | MOD-11 công bố `NightAuditLog` (mọi cột ở mục 5) và `NightAuditAvailability` (mọi cột ở mục 5) qua VW-14 cho MOD-15 đọc (VW-01 là khung nhìn riêng cho ngày hệ thống, BR-M11-012). Ngày đã đóng trước bản 0.4.0 không có dòng `NightAuditAvailability`: VW-14 không trả dòng và MOD-15 tính trực tiếp. Báo cáo Night Audit sau mỗi lần đóng ngày thuộc MOD-15 và KHÔNG làm ở MOD-11. | VW-14; `M18_BaoCaoDashboard.md` báo cáo 9; XF-20 bước 2; 0.4.0; M4-11 |
| BR-M11-053 | PHẢI | Nhật ký và ngày hệ thống luôn khớp nhau: nếu dòng mới nhất là Close thì `TimeSystem.Date` bằng `Date` của dòng đó cộng một ngày; nếu dòng mới nhất là Reopen hoặc SetDate thì `TimeSystem.Date` bằng `Date` của dòng đó. | BR-M11-024; BR-M11-045; BR-M11-071; SM-03 |
| BR-M11-054 | PHẢI | Danh sách mặc định sắp theo `Id` giảm dần (dòng mới nhất ở trên), có bộ lọc khoảng ngày theo `Date`, bộ lọc Loại (Tất cả, Đóng ngày, Mở lại ngày, Sửa ngày hệ thống) và phân trang theo DC-14 (mặc định 50 dòng mỗi trang, tối đa 100). Thứ tự mặc định và bộ lọc: [CẦN XÁC NHẬN: OQ-M11-007]. Kiểm đầu vào (D89, D91): `LogFromDate` lớn hơn `LogToDate` thì chặn với "Từ ngày không được lớn hơn Đến ngày." và không đọc; chỉ nhập một đầu của khoảng ngày thì đầu kia không giới hạn; ngày sai định dạng hoặc `ActionFilter` ngoài các giá trị Tất cả, 0, 1, 2 khi gọi thẳng API bị từ chối "Bộ lọc không hợp lệ." và không đọc; số trang vượt tổng số trang trả danh sách rỗng kèm tổng số dòng, không báo lỗi. | `01_DongNgay.md` mục 3 (chỉ nêu năm cột, chỉ đọc); DC-14; 0.4.0 |
| BR-M11-090 | PHẢI | Dòng Close của nhật ký hiện thêm kết quả kiểm: Số kiểm (`CheckCount`), Số cảnh báo ghi nhận (`WarningCount`), Số cảnh báo cao (`HighWarningCount`), Thời gian kiểm (`CheckDurationMs`), Tóm tắt kiểm (`CheckSummary` tách từng dòng mã kiểm, mức, số vướng, số vướng theo người, lý do) và bốn số niêm phong. Dòng Close cũ chưa có các cột (trống) hiện "Chưa có dữ liệu kiểm"; dòng Reopen và dòng SetDate không hiện các cột này. Chỉ đọc. VW-14 công bố các cột này cho báo cáo Night Audit của MOD-15 (BR-M11-052). | Mục 2.3 hợp đồng (cột kết quả kiểm và niêm phong); VW-14; XF-20 bước 2; D48; 0.4.10 |

#### Luồng
Không áp dụng luồng chuẩn LF-M11-01 (chức năng chỉ đọc). Luồng xem nhật ký:

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Mở chức năng Nhật ký đóng ngày với khách sạn đã chọn | Hệ thống hiện trang đầu của danh sách theo thứ tự mặc định (BR-M11-054) |
| 2 | Người dùng | Chọn Từ ngày và Đến ngày | Danh sách chỉ còn dòng có `Date` trong khoảng |
| 3 | Người dùng | Chọn bộ lọc Loại | Danh sách chỉ còn dòng có `Action` tương ứng |
| 4 | Người dùng | Đổi trang, hoặc bấm tiêu đề cột | Danh sách tải lại theo trang và thứ tự mới |
| 5 | Hệ thống | Khách sạn chưa có dòng nào, hoặc bộ lọc không khớp dòng nào | Hiện "Chưa có lần đóng ngày, mở lại ngày hoặc sửa ngày hệ thống nào." |

#### Hậu điều kiện
Không dữ liệu nào đổi. Người dùng thấy đúng các dòng `NightAuditLog` của khách sạn đang chọn.

#### Nghiệm thu
AC-M11-001, AC-M11-002, AC-M11-003, AC-M11-004, AC-M11-005, AC-M11-006, AC-M11-007, AC-M11-008, AC-M11-009, AC-M11-010, AC-M11-063, AC-M11-064, AC-M11-065, AC-M11-066, AC-M11-067, AC-M11-103, AC-M11-104, AC-M11-129, AC-M11-137, AC-M11-173, AC-M11-194.

#### Nguồn
`07_VanHanhHeThong/01_DongNgay.md` mục 3 (xem lịch sử đóng và mở ngày) và mục 5; DB Phần B.6 (`NightAuditLog`); DB Quy ước audit (điểm lệch về cột `UserId`, OQ-M11-006); M9 mục 7 dòng 4; `M18_BaoCaoDashboard.md` báo cáo 9 (Night Audit Report, thuộc MOD-15); VW-14 (hợp đồng 0.4.0: thêm `NightAuditAvailability`); DC-14; XF-31 (dòng SetDate); phát hiện review M4-11; hợp đồng 0.4.10: mục 2.3 (cột kết quả kiểm và niêm phong), VW-14, D48.

