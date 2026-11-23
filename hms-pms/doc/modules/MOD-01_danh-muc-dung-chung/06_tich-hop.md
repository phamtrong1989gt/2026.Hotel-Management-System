---
part_of: MOD-01
file: 06_tich-hop.md
kind: integration
read_first: 00_index.md
---
## 6. Tích hợp

| Module khác | Chiều | Dữ liệu | Quy tắc liên quan |
|---|---|---|---|
| MOD-02 | MOD-01 cung cấp | `Unit` cho `Service`, `Product`; `AdvancedNote` cho gắn nhãn phòng (`Type` trống được). Điều kiện của MOD-01 cho khách sạn mới: ít nhất một loại khiếu nại và ít nhất một quốc tịch có `Status` true; MOD-02 nhắc hai điều kiện này ở màn kiểm tra sẵn sàng (XF-01 bước 12) chỉ như lời nhắc, không đọc dữ liệu của MOD-01 (CR-06); sau khi nạp dữ liệu khởi tạo thì quốc tịch có sẵn 31 bản ghi Sử dụng, còn loại khiếu nại không có dữ liệu khởi tạo nên quản trị viên phải thêm; MOD-02 khoá `Product.UnitId` khi còn biến động kho còn MOD-01 cảnh báo xác nhận khi đổi `Name` của đơn vị còn tham chiếu (BR-M01-056) | BR-M01-010, BR-M01-023, BR-M01-026, BR-M01-027, BR-M01-038, BR-M01-041, BR-M01-056 |
| MOD-03 | MOD-01 cung cấp | `Nationality`, `GuestClass` cho `Customer`; `PrefixPhone` của quốc tịch để gợi ý đầu số điện thoại: cột công bố qua VW-10 từ hợp đồng 0.4.41 (OQ-M01-015 đã đóng), MOD-03 dùng nguyên chuỗi làm gợi ý, trống được và không duy nhất giữa các quốc tịch | BR-M01-016, BR-M01-018, BR-M01-020, BR-M01-022, BR-M01-038, BR-M01-054 |
| MOD-05 | MOD-01 cung cấp | `AdvancedNote` hiển thị trên phòng (mọi giá trị `Type` kể cả trống); `Payment` và `BookingStatus` đang Sử dụng cho hộp thoại tạo đơn từ sơ đồ phòng | BR-M01-010, BR-M01-026, BR-M01-027, BR-M01-031 |
| MOD-06 | MOD-01 cung cấp | `BookingStatus`, `Payment` cho `Reservation`; `GuestClass` kèm cờ `IsHighlighted` cho banner khách nổi bật | BR-M01-021, BR-M01-024, BR-M01-025, BR-M01-029, BR-M01-030, BR-M01-031 |
| MOD-07 | MOD-01 cung cấp | `Nationality` kèm cờ `IsDomestic` cho khai báo lưu trú (nhận biết khách trong nước thay danh sách mã; MOD-07 tính loại khách từ cờ mỗi lần truy vấn nên đổi cờ có hiệu lực ngay; tra theo `Id` trả cả bản ghi Ngừng sử dụng) | BR-M01-018, BR-M01-032, BR-M01-033, BR-M01-037 |
| MOD-09 | MOD-01 cung cấp | `Unit` (tên đơn vị tính) làm đơn vị mặc định của dòng hoá đơn, tra theo `Id` | BR-M01-010, BR-M01-023 |
| MOD-12 | MOD-01 cung cấp | `Unit` (tên đơn vị tính) của sản phẩm, tra theo `Id`; MOD-12 không quy đổi đơn vị nên đổi `Name` của đơn vị còn tham chiếu phải qua cảnh báo xác nhận của MOD-01 (BR-M01-056) | BR-M01-010, BR-M01-023, BR-M01-056 |
| MOD-13 | MOD-01 cung cấp | `ComplaintCategory` cho `Complaint` | BR-M01-028 |
| MOD-15 | MOD-01 cung cấp | `Unit` (tên đơn vị tính) của sản phẩm trong báo cáo tồn kho; `Nationality` (tên, `IsDomestic`) và `GuestClass` (tên, `IsHighlighted`) trong báo cáo thống kê khách; tra theo `Id` nên có cả bản ghi Ngừng sử dụng | BR-M01-010, BR-M01-023, BR-M01-032, BR-M01-021 |
| MOD-16 | MOD-01 cung cấp | `Nationality.Currency` và `Nationality.Exchange` qua VW-10 để quy đổi giá ngoại tệ của đơn kênh sang VND (số tiền của SRS vẫn là VND, DC-11); `BookingStatus`, `Payment` cho đơn kênh | BR-M01-045 |
| Nền tảng ứng dụng | MOD-01 dùng | Hàm đếm tham chiếu (DC-12); quy ước danh sách lớn (DC-14); tập lệnh nạp dữ liệu khởi tạo và bảng nội bộ `SeedLedger` | BR-M01-011, BR-M01-033, BR-M01-034, BR-M01-039, BR-M01-040, BR-M01-049 |
| Core | MOD-01 dùng | Đăng nhập, quyền theo nút (mã hành động ở mục 2), nhật ký thao tác; người dùng hệ thống cho tập lệnh nạp dữ liệu khởi tạo (`CreatedUser` của bản ghi nạp; yêu cầu CO-6 ở mục 14 của hợp đồng 0.4.41); chưa có thì `CreatedUser` NULL riêng cho bản ghi nạp (ngoại lệ có tên của DC-07) [CẦN XÁC NHẬN: OQ-M01-009] | BR-M01-014, BR-M01-036 |

Tham gia luồng (hợp đồng luồng ở `03_luong-xuyen-module.md`):

| Mã luồng hoặc bất biến | Vai trò | Bước hoặc sự kiện | Chức năng thực hiện |
|---|---|---|---|
| XF-01 | Cung cấp dữ liệu khởi tạo | Bước 1: danh mục dùng chung có sẵn trước khi cấu hình khách sạn; dữ liệu khởi tạo (quốc tịch kèm cờ `IsDomestic`, đơn vị tính, nguồn đặt phòng, hạng khách, hình thức thanh toán; loại khiếu nại và ghi chú nâng cao không có dữ liệu khởi tạo) nạp lặp lại được, mỗi dòng một lần nhờ `SeedLedger`, tìm theo `Code` trước khi tạo (CR-10, LF-M01-05). Bước 12: MOD-02 nhắc điều kiện của MOD-01 (ít nhất một loại khiếu nại và một quốc tịch Sử dụng), MOD-01 không làm gì thêm | M01-F01, M01-F02, M01-F03, M01-F04, M01-F05, M01-F06, M01-F07 |
| XF-02 | Cung cấp danh mục | Bước 1: danh sách Hình thức thanh toán và Nguồn đặt phòng cho form tạo đơn | M01-F04, M01-F07 |
| XF-03 | Cung cấp danh mục | Bước 1: danh sách Hình thức thanh toán và Nguồn đặt phòng đang Sử dụng cho hộp thoại tạo đơn từ sơ đồ phòng, qua VW-10 | M01-F04, M01-F07 |
| XF-07 | Không tham gia | Hình thức thanh toán của MOD-01 chỉ là nhãn tham khảo trên đơn; việc ghi thanh toán dùng dịch vụ loại Payment của MOD-02, không dùng danh mục này | M01-F07 |
| XF-15 | Cung cấp danh mục | Bước 1: cờ `IsDomestic` của quốc tịch và tra quốc tịch theo `Id` (kể cả bản ghi Ngừng sử dụng) để MOD-07 nhận biết khách trong nước khi lập danh sách khai báo | M01-F01 |
| XF-16 | Cung cấp danh mục | Bước 1: danh sách Loại khiếu nại cho khiếu nại; danh mục không có dữ liệu khởi tạo nên chưa có loại Sử dụng thì MOD-13 chưa ghi được khiếu nại, quản trị viên thêm loại trước (BR-M01-041) | M01-F06 |
| VW-10 | Công bố | Khung nhìn danh mục dùng chung: bảy danh mục, danh sách chọn chỉ trả bản ghi đang Sử dụng, sắp theo `Name` tăng dần (BR-M01-050), trả theo trang tối đa 100 dòng kèm từ khoá và tham số `Status` (BR-M01-040), còn tra theo `Id` trả cả bản ghi Ngừng sử dụng để hiển thị dữ liệu cũ, cột công bố ghi ở mục 5 (kể cả `Nationality.IsDomestic`, `Nationality.PrefixPhone`, `Nationality.Currency`, `Nationality.Exchange` và `GuestClass.IsHighlighted`; thứ tự `Name`, phân trang và tra theo `Id` đúng chữ của VW-10 ở hợp đồng 0.4.41); người đọc: MOD-02, MOD-03, MOD-05, MOD-06, MOD-07, MOD-09, MOD-12, MOD-13, MOD-15, MOD-16; module khác đọc danh mục chỉ qua khung nhìn này | M01-F01, M01-F02, M01-F03, M01-F04, M01-F05, M01-F06, M01-F07 |
| INV-10 | Bảo đảm | `Code` và `Name` duy nhất vĩnh viễn trong phạm vi toàn hệ thống (bảy bảng đều dùng chung), so sánh không phân biệt hoa thường và bỏ khoảng trắng đầu cuối; bản ghi đã được tham chiếu không xoá cứng | M01-F01, M01-F02, M01-F03, M01-F04, M01-F05, M01-F06, M01-F07 |
| CF-04 | Cung cấp cờ | MOD-07 đọc `Nationality.IsDomestic` để nhận biết khách trong nước khi tính hạn khai báo lưu trú; MOD-01 không đọc và không ghi giá trị CF-04 | M01-F01 |
| CR-10 | Áp dụng | Dữ liệu khởi tạo bổ sung tìm theo `Code` trước khi tạo và chạy lặp lại được; bảng nội bộ `SeedLedger` bảo đảm mỗi dòng chỉ nạp một lần, không hồi sinh bản ghi đã xoá (BR-M01-034, BR-M01-049, LF-M01-05) | M01-F01, M01-F02, M01-F03, M01-F04, M01-F05, M01-F06, M01-F07 |
| DC-12 | Gọi hàm | Đếm tham chiếu khi Xoá (BR-M01-011), khi Ngừng sử dụng (BR-M01-039) và khi tắt cờ trong nước hoặc đổi mã `VN` (BR-M01-033) và khi đổi `Name` của đơn vị tính còn tham chiếu (BR-M01-056) | M01-F01, M01-F02, M01-F03, M01-F04, M01-F05, M01-F06, M01-F07 |
| DC-14 | Áp dụng | Danh sách phân trang, lọc, sắp xếp và đếm ở máy chủ; trang mặc định 50 dòng, tối đa 100 dòng (BR-M01-040) | M01-F01, M01-F02, M01-F03, M01-F04, M01-F05, M01-F06, M01-F07 |
| EP-10 | Chủ điểm mở rộng | Thêm nhãn tham khảo mới trên đơn bằng một danh mục mới của MOD-01 là thay đổi mã kèm mã hành động mới theo CR-04 và CR-13; nhãn không điều khiển logic | M01-F04, M01-F07 |

Dữ liệu khởi tạo (XF-01 bước 1, CR-10, LF-M01-05, D88): các dòng dưới đây nạp một lần cho mọi khách sạn bằng tập lệnh cài đặt và chạy lại được, mỗi dòng nạp một lần nhờ `SeedLedger`, tìm theo `Code` trước khi tạo (BR-M01-034, BR-M01-049). Bốn danh mục Đơn vị tính, Hình thức thanh toán, Nguồn đặt phòng và Hạng khách đã chốt đủ dòng và `Code` ở bảng dòng khởi tạo bên dưới (16 dòng); danh mục Quốc tịch có 31 dòng theo đề xuất mặc định, người dùng xem và bổ sung [CẦN XÁC NHẬN: OQ-M01-007]; tổng 47 dòng. `Code` là khoá nạp ổn định, không đổi giữa các phiên bản: viết hoa không dấu, ngăn từ bằng dấu gạch dưới (đúng tập ký tự của BR-M01-048), riêng Quốc tịch là mã hai chữ cái ISO 3166-1 alpha-2.

| Danh mục | Bảng | Dữ liệu khởi tạo | Cột đặc biệt |
|---|---|---|---|
| Quốc tịch | `Nationality` | `VN` cộng 30 quốc tịch khách thường gặp (31 dòng, liệt kê ở bảng dòng khởi tạo bên dưới, BR-M01-051); phần còn lại của ISO 3166-1 quản trị viên thêm bằng chức năng Quốc tịch, không nạp sẵn và không có nhập tệp [CẦN XÁC NHẬN: OQ-M01-016] | `IsDomestic` true cho `Code` `VN`, false cho mọi dòng khác (BR-M01-037, BR-M01-055); `Currency` `VND` và `Exchange` 1 chỉ cho `VN`, trống cho mọi dòng khác, không gán `USD` hay `EUR` (BR-M01-037, BR-M01-055, OQ-M01-012); `PrefixPhone` theo mã gọi quốc tế |
| Đơn vị tính | `Unit` | Cái, Chai, Lon, Đêm, Giờ, Phần (6 dòng) | - |
| Hình thức thanh toán | `Payment` | Tiền mặt, Chuyển khoản, Thẻ (3 dòng) | - |
| Nguồn đặt phòng | `BookingStatus` | Trực tiếp, Điện thoại, Website, OTA (4 dòng) | - |
| Hạng khách | `GuestClass` | Thường, VIP, VVIP (3 dòng) | `IsHighlighted` false cho Thường, true cho VIP và VVIP (BR-M01-046) |
| Ghi chú nâng cao | `AdvancedNote` | Không có dữ liệu khởi tạo; quản trị viên tự tạo bằng chức năng Ghi chú nâng cao | - |
| Loại khiếu nại | `ComplaintCategory` | Không có dữ liệu khởi tạo (BR-M01-041); chưa có loại Sử dụng thì MOD-13 chưa ghi được khiếu nại | - |

Dòng dữ liệu khởi tạo của năm danh mục (bốn danh mục theo D88, Quốc tịch theo OQ-M01-007). Thứ tự nạp là thứ tự dòng trong tập lệnh và quyết định `Id` tăng dần của bản ghi mới tạo; bảy bảng không có cột thứ tự hiển thị riêng nên không thêm cột, thứ tự sắp danh sách theo BR-M01-050. Mọi dòng có `Status` true (BR-M01-036); hạng khách có `Note` trống. Quốc tịch: `IsDomestic` true chỉ cho `VN` và false cho 30 dòng còn lại; `Currency` và `Exchange` chỉ có ở `VN` (`VND` và 1) và trống ở 30 dòng còn lại; cột đặc thù ghi `PrefixPhone` của từng dòng.

| Danh mục | Bảng | Thứ tự nạp | `Code` | `Name` | Cột đặc thù |
|---|---|---|---|---|---|
| Đơn vị tính | `Unit` | 1 | `CAI` | Cái | - |
| Đơn vị tính | `Unit` | 2 | `CHAI` | Chai | - |
| Đơn vị tính | `Unit` | 3 | `LON` | Lon | - |
| Đơn vị tính | `Unit` | 4 | `DEM` | Đêm | - |
| Đơn vị tính | `Unit` | 5 | `GIO` | Giờ | - |
| Đơn vị tính | `Unit` | 6 | `PHAN` | Phần | - |
| Hình thức thanh toán | `Payment` | 1 | `TIEN_MAT` | Tiền mặt | - |
| Hình thức thanh toán | `Payment` | 2 | `CHUYEN_KHOAN` | Chuyển khoản | - |
| Hình thức thanh toán | `Payment` | 3 | `THE` | Thẻ | - |
| Nguồn đặt phòng | `BookingStatus` | 1 | `TRUC_TIEP` | Trực tiếp | - |
| Nguồn đặt phòng | `BookingStatus` | 2 | `DIEN_THOAI` | Điện thoại | - |
| Nguồn đặt phòng | `BookingStatus` | 3 | `WEBSITE` | Website | - |
| Nguồn đặt phòng | `BookingStatus` | 4 | `OTA` | OTA | - |
| Hạng khách | `GuestClass` | 1 | `THUONG` | Thường | `IsHighlighted` false |
| Hạng khách | `GuestClass` | 2 | `VIP` | VIP | `IsHighlighted` true |
| Hạng khách | `GuestClass` | 3 | `VVIP` | VVIP | `IsHighlighted` true |
| Quốc tịch | `Nationality` | 1 | `VN` | Việt Nam | `PrefixPhone` +84; `IsDomestic` true; `Currency` `VND`; `Exchange` 1 |
| Quốc tịch | `Nationality` | 2 | `CN` | Trung Quốc | `PrefixPhone` +86 |
| Quốc tịch | `Nationality` | 3 | `KR` | Hàn Quốc | `PrefixPhone` +82 |
| Quốc tịch | `Nationality` | 4 | `JP` | Nhật Bản | `PrefixPhone` +81 |
| Quốc tịch | `Nationality` | 5 | `US` | Hoa Kỳ | `PrefixPhone` +1 |
| Quốc tịch | `Nationality` | 6 | `GB` | Anh | `PrefixPhone` +44 |
| Quốc tịch | `Nationality` | 7 | `FR` | Pháp | `PrefixPhone` +33 |
| Quốc tịch | `Nationality` | 8 | `DE` | Đức | `PrefixPhone` +49 |
| Quốc tịch | `Nationality` | 9 | `RU` | Nga | `PrefixPhone` +7 |
| Quốc tịch | `Nationality` | 10 | `AU` | Úc | `PrefixPhone` +61 |
| Quốc tịch | `Nationality` | 11 | `TH` | Thái Lan | `PrefixPhone` +66 |
| Quốc tịch | `Nationality` | 12 | `SG` | Singapore | `PrefixPhone` +65 |
| Quốc tịch | `Nationality` | 13 | `MY` | Malaysia | `PrefixPhone` +60 |
| Quốc tịch | `Nationality` | 14 | `TW` | Đài Loan | `PrefixPhone` +886 |
| Quốc tịch | `Nationality` | 15 | `IN` | Ấn Độ | `PrefixPhone` +91 |
| Quốc tịch | `Nationality` | 16 | `CA` | Canada | `PrefixPhone` +1 |
| Quốc tịch | `Nationality` | 17 | `HK` | Hồng Kông | `PrefixPhone` +852 |
| Quốc tịch | `Nationality` | 18 | `ID` | Indonesia | `PrefixPhone` +62 |
| Quốc tịch | `Nationality` | 19 | `PH` | Philippines | `PrefixPhone` +63 |
| Quốc tịch | `Nationality` | 20 | `KH` | Campuchia | `PrefixPhone` +855 |
| Quốc tịch | `Nationality` | 21 | `LA` | Lào | `PrefixPhone` +856 |
| Quốc tịch | `Nationality` | 22 | `MM` | Myanmar | `PrefixPhone` +95 |
| Quốc tịch | `Nationality` | 23 | `NZ` | New Zealand | `PrefixPhone` +64 |
| Quốc tịch | `Nationality` | 24 | `IT` | Ý | `PrefixPhone` +39 |
| Quốc tịch | `Nationality` | 25 | `ES` | Tây Ban Nha | `PrefixPhone` +34 |
| Quốc tịch | `Nationality` | 26 | `NL` | Hà Lan | `PrefixPhone` +31 |
| Quốc tịch | `Nationality` | 27 | `CH` | Thụy Sĩ | `PrefixPhone` +41 |
| Quốc tịch | `Nationality` | 28 | `SE` | Thụy Điển | `PrefixPhone` +46 |
| Quốc tịch | `Nationality` | 29 | `DK` | Đan Mạch | `PrefixPhone` +45 |
| Quốc tịch | `Nationality` | 30 | `BE` | Bỉ | `PrefixPhone` +32 |
| Quốc tịch | `Nationality` | 31 | `PL` | Ba Lan | `PrefixPhone` +48 |

