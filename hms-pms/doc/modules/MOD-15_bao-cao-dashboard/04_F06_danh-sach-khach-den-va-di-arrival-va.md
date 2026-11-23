---
part_of: MOD-15
file: 04_F06_danh-sach-khach-den-va-di-arrival-va.md
kind: function
function: M15-F06
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F06.md]
---
### M15-F06 Danh sách khách đến và đi (Arrival và Departure)

#### Mục đích
Cho lễ tân xem danh sách phòng-đơn đến và đi của một ngày, kèm trạng thái đã nhận phòng hoặc trả phòng chưa, để chuẩn bị đón khách và làm thủ tục trả phòng trong ngày.

#### Tác nhân và tiền điều kiện
Lễ tân. Phạm vi `per_hotel`: người dùng chọn khách sạn trong bộ lọc và đổi được (D21). Tiền điều kiện: người dùng đã đăng nhập qua core; khách sạn thuộc tập được gán nếu core đã cấu hình (INV-05); khách sạn đã có ngày hệ thống (BR-M15-006).

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M15-F06-VIEW | Ô chọn Khách sạn; ô chọn Ngày; thẻ Khách đến và thẻ Khách đi; ô chọn nhiều Trạng thái; ô chọn nhiều Loại phòng; ô Tìm kiếm; hộp Gom theo đơn; nút Xem; bảng kết quả; phân trang | Chọn bộ lọc, chạy và xem danh sách khách đến hoặc đi | Luôn hiện, chỉ đọc. Nút Xem khoá khi chưa chọn khách sạn, khi khách sạn chưa có ngày hệ thống hoặc khi đang chạy |
| M15-F06-EXPORT | Nút Xuất | Xuất bảng của thẻ đang xem ra tệp Excel (LF-M15-02) | Khoá khi báo cáo chưa chạy hoặc đang lỗi |
| M15-F06-PRINT | Nút In | In bảng của thẻ đang xem (LF-M15-02) | Khoá khi báo cáo chưa chạy hoặc đang lỗi |
| - | Nút Mở đơn trên một dòng | Điều hướng sang hộp thoại đơn của MOD-06; không ghi gì; quyền xem đơn do MOD-06 kiểm | Luôn hiện trên dòng có mã đặt phòng |
| - | Nút Đặt lại bộ lọc | Đưa các ô lọc về giá trị mặc định, giữ nguyên khách sạn đang chọn | Luôn hiện |

#### Trường dữ liệu

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `HotelId` (ô Khách sạn) | int | có | khách sạn thuộc tập xem được | khách sạn dùng gần nhất trong phiên | BR-M15-001, BR-M15-002, BR-M15-003 |
| `ReportDate` (Ngày) | date | có | ngày bất kỳ, kể cả ngày đã qua và ngày sắp tới | D | BR-M15-006, BR-M15-051 |
| `Tab` (thẻ) | tinyint | có | 0 là Khách đến; 1 là Khách đi | 0 | BR-M15-051 |
| `Statuses` (Trạng thái) | danh sách, chọn nhiều | không | thẻ Khách đến: Booked 1, Checkin 3, Checkout 4, NoShow 0, Cancel 2; thẻ Khách đi: Checkin 3, Checkout 4 | thẻ Khách đến: Booked, Checkin, Checkout, NoShow; thẻ Khách đi: Checkin, Checkout | BR-M15-052, BR-M15-053 |
| `RoomTypeIds` (Loại phòng) | danh sách `RoomType.Id`, chọn nhiều | không | loại phòng của khách sạn, gồm cả loại Ngừng sử dụng | rỗng, nghĩa là mọi loại | BR-M15-015, BR-M15-051 |
| `Keyword` (Tìm kiếm) | nvarchar | không | từ 2 đến 100 ký tự khi có nhập; khớp một phần mã đặt phòng, tên đơn (`BookingName`), họ tên người đặt, họ tên khách, mã phòng; không phân biệt hoa thường | trống | BR-M15-051 |
| `GroupByReservation` (Gom theo đơn) | bit | có | true hoặc false | false | BR-M15-088 |
| Mã đặt phòng | chuỗi, chỉ hiển thị | không | `BookingReference` | tính khi nạp | BR-M15-052, BR-M15-053 |
| Người đặt | chuỗi, chỉ hiển thị | không | `OrdererFullName` | tính khi nạp | BR-M15-055 |
| Khách ở, Số khách | chuỗi và int, chỉ hiển thị | không | họ tên khách của phòng-đơn đọc từ VW-21 và VW-09 (tối đa ba tên rồi "và N khách khác"); số khách có dòng ở phòng-đơn; dòng Booked chưa gán khách ở thẻ Khách đến hiện "dự kiến N" (BR-M15-055) | tính khi nạp | BR-M15-055 |
| Đối tác | chuỗi, chỉ hiển thị | không | `Partner.Name` | tính khi nạp | BR-M15-055 |
| Phòng, Loại phòng | chuỗi, chỉ hiển thị | không | `Room.Code`, "Chưa xếp" khi `RoomId` trống; `RoomType.Name` | tính khi nạp | BR-M15-056 |
| Ngày nhận, Ngày trả | datetime, chỉ hiển thị | không | `CheckInTime`, `CheckOutTime`, dạng dd/MM/yyyy HH:mm | tính khi nạp | BR-M15-052, BR-M15-053 |
| Số đêm, Hình thức thuê | int và chuỗi, chỉ hiển thị | không | số ngày giữa ngày trả và ngày nhận, "-" khi thuê giờ; Ngày hoặc Giờ theo `RentalType` | tính khi nạp | BR-M15-052 |
| Trạng thái | chuỗi, chỉ hiển thị | không | nhãn theo bảng của BR-M15-054 | tính khi nạp | BR-M15-054 |
| Buồng phòng | chuỗi, chỉ hiển thị | không | Dirty, Cleaning, Clean, Inspected hoặc DoNotDisturb của phòng đã xếp; hoặc "Chờ khách cũ trả" khi phòng còn phòng-đơn Checkin khác; chỉ ở thẻ Khách đến, dòng Chưa đến, khi Ngày bằng D | tính khi nạp | BR-M15-056 |
| Số dư Folio | số tiền VND, chỉ hiển thị | không | `Balance` của Folio phòng-đơn; chỉ ở thẻ Khách đi | tính khi nạp | BR-M15-057 |
| Bill khác 0 | int, chỉ hiển thị | không | số bill của Folio phòng-đơn có `Total` khác 0 (VW-22); chỉ ở thẻ Khách đi | tính khi nạp | BR-M15-057 |
| Khối tổng hợp đầu bảng | int, chỉ hiển thị | không | số liệu theo BR-M15-058 | tính khi nạp | BR-M15-058 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M15-001, BR-M15-002, BR-M15-003, BR-M15-004, BR-M15-005, BR-M15-006, BR-M15-007, BR-M15-008, BR-M15-009, BR-M15-010, BR-M15-011, BR-M15-012, BR-M15-013, BR-M15-014, BR-M15-015, BR-M15-016.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M15-051 | PHẢI | Ngày mặc định là ngày hệ thống D theo thời gian thực. Người dùng chọn được ngày đã qua hoặc ngày sắp tới để xem danh sách đặt phòng của ngày đó; đây là danh sách đơn đã có, không phải dự báo công suất. Thẻ mặc định là Khách đến. Ô Loại phòng và ô Tìm kiếm áp cho cả hai thẻ. Ô Tìm kiếm có từ 2 ký tự trở lên (ít hơn thì báo "Từ khoá tối thiểu 2 ký tự" và không chạy) và khớp một phần mã đặt phòng, tên đơn (`BookingName`), họ tên người đặt, họ tên khách và mã phòng, không phân biệt hoa thường. Cách đọc (hợp đồng 0.4.40, D89): nhánh thứ nhất đọc VW-04 lọc chuỗi chứa trên `BookingReference`, `BookingName` và họ tên người đặt để lấy tối đa 100 mã đơn rồi đọc VW-03 lọc theo danh sách mã đơn đó và theo khoảng ngày; nhánh thứ hai đọc VW-03 với từ khoá số phòng hoặc tên khách; kết quả là hợp hai nhánh, mỗi phòng-đơn một dòng. Nhánh thứ nhất khớp quá 100 đơn thì báo "Từ khoá quá rộng, hãy gõ thêm" và không chạy. Ô Trạng thái để trống nghĩa là mặc định của thẻ; đổi thẻ đặt ô Trạng thái về mặc định của thẻ mới, ô Loại phòng và ô Tìm kiếm giữ nguyên; ô Ngày để trống thì lấy D, sai định dạng thì báo "Ngày không hợp lệ". | `M18_BaoCaoDashboard.md` báo cáo 7 (theo ngày hệ thống); DC-01 |
| BR-M15-052 | PHẢI | Thẻ Khách đến liệt kê phòng-đơn trong VW-03 thoả cùng khách sạn, ngày của `CheckInTime` bằng Ngày đã chọn và `Status` thuộc ô Trạng thái. Mặc định gồm Booked (1), Checkin (3), Checkout (4) và NoShow (0); Cancel (2) mặc định ẩn, người dùng bật được. Thứ tự: `CheckInTime` tăng dần, bằng nhau thì mã đặt phòng. Mỗi phòng-đơn là một dòng ở chế độ thường; hộp Gom theo đơn (BR-M15-088) đổi thành mỗi đơn một dòng. | `M18_BaoCaoDashboard.md` báo cáo 7; VW-03; SM-01; M5-26 |
| BR-M15-053 | PHẢI | Thẻ Khách đi liệt kê phòng-đơn trong VW-03 thoả cùng khách sạn và một trong hai nhánh rời nhau (hợp đồng 0.4.46, D92, H-01): phòng-đơn Checkout (4) có ngày của `StatusDateSystem` (ngày bấm Check-out) bằng Ngày đã chọn, vì phòng-đơn Checkout rời sớm có ngày trả đã bị cắt ở Check-out và phòng-đơn trả muộn có ngày trả khác ngày bấm; phòng-đơn Checkin (3) có ngày của `CheckOutTime` (ngày trả dự kiến) bằng Ngày đã chọn. MOD-15 đọc hai nhánh bằng hai lần đọc VW-03 dạng danh sách (nhánh Checkout lọc khoảng `StatusDateSystem` bằng Ngày, nhánh Checkin lọc khoảng ngày trả bằng Ngày), mỗi nhánh theo trang, rồi hợp theo thứ tự dưới đây; mỗi phòng-đơn thuộc đúng một nhánh vì `Status` khác nhau, và ô Trạng thái chỉ còn Checkin hoặc Checkout thì chỉ đọc nhánh tương ứng. Phòng-đơn Booked, Cancel, NoShow KHÔNG vào thẻ này. Thứ tự: thời điểm trả tăng dần (`ActualCheckOutTime` với Checkout, `CheckOutTime` với Checkin), bằng nhau thì mã đặt phòng. Mỗi phòng-đơn là một dòng ở chế độ thường; hộp Gom theo đơn (BR-M15-088) đổi thành mỗi đơn một dòng. | `M18_BaoCaoDashboard.md` báo cáo 7; VW-03; SM-01; XF-10 bước 2; M5-26 |
| BR-M15-054 | PHẢI | Nhãn Trạng thái ở thẻ Khách đến: Booked ghi "Chưa đến"; Checkin ghi "Đã nhận phòng"; Checkout ghi "Đã trả phòng"; NoShow ghi "Khách không đến"; Cancel ghi "Đã huỷ". Ở thẻ Khách đi: Checkin ghi "Chờ trả phòng"; Checkout ghi "Đã trả phòng". Dòng "Chưa đến" và "Chờ trả phòng" tô nổi để lễ tân thấy việc còn lại. | `M18_BaoCaoDashboard.md` báo cáo 7 (kèm trạng thái đã Check-in hoặc Check-out chưa) |
| BR-M15-055 | PHẢI | Cột Người đặt lấy `OrdererFullName` của đơn (VW-04). Cột Khách ở liệt kê họ tên của khách có dòng ở phòng-đơn trong VW-21 và còn ở tại Ngày đã chọn theo định nghĩa khách của phòng-đơn ở BR-M15-063 (khách đã gỡ khỏi phòng-đơn từ trước Ngày không tính; mỗi dòng của VW-21 là một khách của một phòng-đơn; VW-04 chỉ trả đầu đơn và số khách), tên đọc từ `FullName` của VW-09 theo `CustomerId`, tối đa ba tên rồi "và N khách khác"; Số khách là số khách thoả định nghĩa trên trong VW-21; phòng-đơn chưa gán khách hiện "-", riêng dòng Booked chưa gán khách ở thẻ Khách đến hiện "dự kiến N" ở cột Số khách với N bằng `Adults` cộng `Childrens` cộng `Babies` của phòng-đơn (VW-03, hợp đồng 0.4.46, H-06; N bằng 0 thì hiện "-"); phòng-đơn đã gán khách luôn hiện số đã gán, không hiện số dự kiến, và số khách thực của báo cáo vẫn đếm từ VW-21. Cột Đối tác lấy `Partner.Name` của đối tác của đơn. Phòng-đơn Booked của đơn tạm giữ (`IsHold` true) có trong thẻ Khách đến như mọi phòng-đơn Booked, chưa tách nhãn riêng [CẦN XÁC NHẬN: OQ-M15-059]. Báo cáo KHÔNG hiển thị số giấy tờ; khách đã ẩn danh hoá hiện giá trị ẩn danh (BR-M15-012). | VW-04; VW-21; VW-09; INV-22; BR-M15-012 |
| BR-M15-056 | PHẢI | Cột Phòng hiện mã phòng đọc từ VW-07 theo `RoomId`, hoặc "Chưa xếp" khi `RoomId` trống (phòng-đơn Booked chưa xếp phòng). Cột Buồng phòng chỉ hiện ở thẻ Khách đến, ở dòng "Chưa đến" đã xếp phòng, khi Ngày bằng D. Nếu phòng đã xếp còn một phòng-đơn khác `Status` Checkin giữ cùng `RoomId` trong VW-03 (khách cũ chưa trả phòng, phòng đang Sắp trả) thì hiện "Chờ khách cũ trả" thay cho giá trị Buồng phòng, vì trạng thái buồng phòng cũ của phòng còn khách không cho biết phòng đã sẵn sàng đón khách mới; ngược lại hiện `HousekeepingStatus` hiện tại của phòng đọc từ VW-07 (Dirty 0, Cleaning 1, Clean 2, Inspected 3, DoNotDisturb 4) để lễ tân thấy phòng nhận khách đã sạch chưa. MOD-15 KHÔNG ghi cột này và KHÔNG lặp lại báo cáo Bảng buồng phòng của MOD-05. | VW-07; VW-03; XF-19 bước 1; XF-04 bước 5; S4-19 |
| BR-M15-057 | PHẢI | Cột Số dư Folio ở thẻ Khách đi là `Balance` của Folio phòng-đơn đọc qua VW-06; cột Bill khác 0 là số bill của Folio phòng-đơn có `Total` khác 0 đọc qua VW-22 với `BalanceSign` `NonZero` theo lô tối đa 100 mã đơn (lô rỗng thì không gọi). Dòng có Số dư Folio khác 0 hoặc Bill khác 0 lớn hơn 0 tô nổi để lễ tân xử lý trước khi bấm Check-out, vì Check-out bị chặn tới khi từng bill của Folio bằng 0 (XF-10 bước 4), kể cả khi `Balance` của Folio bằng 0 do bill dương và bill âm bù nhau. Báo cáo chỉ hiển thị, KHÔNG xử lý số dư. | VW-06; VW-22; XF-10 bước 4; INV-17 |
| BR-M15-058 | PHẢI | Đầu bảng có khối tổng hợp tính theo Ngày, Loại phòng và Tìm kiếm, KHÔNG theo ô Trạng thái. Thẻ Khách đến: Dự kiến là số phòng-đơn Booked, Checkin, Checkout, NoShow; Đã nhận phòng là số Checkin cộng Checkout; Chưa đến là số Booked; Không đến là số NoShow. Thẻ Khách đi: Dự kiến là số phòng-đơn Checkin cộng Checkout; Đã trả phòng là số Checkout; Chờ trả phòng là số Checkin. Nút Mở đơn chỉ điều hướng sang MOD-06, mã đơn gửi kèm `HotelId` (BR-M15-003). | `M18_BaoCaoDashboard.md` báo cáo 7 |
| BR-M15-088 | PHẢI | Hộp Gom theo đơn (`GroupByReservation`, mặc định tắt) áp cho cả thẻ Khách đến và thẻ Khách đi, để đơn đoàn không chiếm tới CF-10 dòng liền nhau. Khi bật, bảng hiện mỗi đơn có ít nhất một phòng-đơn khớp bộ lọc một dòng: Mã đặt phòng, Người đặt, Đối tác, Số phòng-đơn khớp, Số khách (số khách khác nhau có dòng ở các phòng-đơn khớp), Ngày nhận sớm nhất (thẻ Khách đến) hoặc Ngày trả muộn nhất (thẻ Khách đi), Trạng thái tổng hợp (số phòng-đơn theo từng nhãn của BR-M15-054, ví dụ "Chưa đến 30; Đã nhận phòng 10") và, ở thẻ Khách đi, Số dư Folio là tổng `Balance` Folio của các phòng-đơn khớp. Dòng đơn mở rộng được để xem các phòng-đơn của đơn theo cột của chế độ thường, phân trang theo DC-14. Phân trang, sắp xếp (theo ngày của phòng-đơn sớm nhất rồi mã đặt phòng) và tổng số dòng tính theo đơn ở máy chủ. Khối tổng hợp đầu bảng (BR-M15-058) vẫn đếm theo phòng-đơn và không đổi khi bật hộp. Xuất và In giữ chế độ đang chọn: gom thì mỗi đơn một dòng, không gom thì mỗi phòng-đơn một dòng. | M5-26; S4-19; DC-14; GAP-39; CF-10 |

#### Luồng
Áp dụng LF-M15-01, LF-M15-02. Các bước tính riêng của chức năng:

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Hệ thống | Đọc VW-03, lọc phòng-đơn của khách sạn theo ngày của `CheckInTime` (thẻ Khách đến) hoặc theo hai nhánh của BR-M15-053 (thẻ Khách đi: Checkout theo `StatusDateSystem`, Checkin theo `CheckOutTime`), `Status` và loại phòng | Tập phòng-đơn của ngày; khi ô Tìm kiếm có nhập thì đọc theo hai nhánh của BR-M15-051 (VW-04 lấy tối đa 100 mã đơn, khớp quá 100 đơn thì báo "Từ khoá quá rộng, hãy gõ thêm" và không chạy) (BR-M15-051, BR-M15-052, BR-M15-053) |
| 2 | Hệ thống | Đọc VW-04 lấy đơn, người đặt và đối tác; đọc VW-21 lấy khách của từng phòng-đơn (phân trang); đọc VW-09 lấy họ tên khách và tên đối tác; đọc VW-07 lấy mã phòng và `HousekeepingStatus`; đọc VW-03 lấy phòng-đơn Checkin giữ cùng phòng với dòng khách đến | Các cột Người đặt, Khách ở, Đối tác, Phòng, Buồng phòng (BR-M15-055, BR-M15-056) |
| 3 | Hệ thống (thẻ Khách đi) | Đọc `Balance` của Folio phòng-đơn qua VW-06 và đếm bill của Folio có `Total` khác 0 qua VW-22 | Cột Số dư Folio và Bill khác 0 (BR-M15-057) |
| 4 | Hệ thống | Áp ô Tìm kiếm, sắp thứ tự, tính khối tổng hợp; khi bật Gom theo đơn thì gom theo đơn ở máy chủ | Bảng kết quả (BR-M15-051, BR-M15-058, BR-M15-088) |

#### Hậu điều kiện
Không dữ liệu nào đổi. Người dùng thấy danh sách khách đến hoặc đi của đúng khách sạn đã chọn, kèm "Số liệu lúc" và ngày hệ thống. Xuất và In sinh nhật ký thao tác của core (BR-M15-013).

#### Nghiệm thu
AC-M15-001, AC-M15-002, AC-M15-003, AC-M15-004, AC-M15-005, AC-M15-006, AC-M15-007, AC-M15-008, AC-M15-009, AC-M15-011, AC-M15-012, AC-M15-014, AC-M15-015, AC-M15-016, AC-M15-017, AC-M15-018, AC-M15-019, AC-M15-020, AC-M15-053, AC-M15-054, AC-M15-055, AC-M15-056, AC-M15-057, AC-M15-058, AC-M15-059, AC-M15-060, AC-M15-092, AC-M15-093, AC-M15-094, AC-M15-099, AC-M15-100, AC-M15-197, AC-M15-225, AC-M15-246, AC-M15-247.

#### Nguồn
`M18_BaoCaoDashboard.md` mục 1 báo cáo 7 (Arrival/Departure List: phòng-đơn lọc theo ngày nhận hoặc ngày trả bằng ngày hệ thống, kèm trạng thái đã Check-in hoặc Check-out chưa; cho lễ tân, thời gian thực); VW-03, VW-04, VW-06, VW-07, VW-09, VW-21; XF-10 bước 4; INV-22. Bản cũ chưa có báo cáo này. Bản 0.4.0: VW-21 thay VW-04 cho danh sách khách của phòng-đơn; dòng khách đến hiện "Chờ khách cũ trả"; chế độ Gom theo đơn (phiếu dòng S4-19, M5-26).

