---
id: F-15-06
name: Danh sách khách đến và đi (Arrival, Departure)
module: Reporting
module_no: 15
actor: QUAN_LY — Quản lý khách sạn
trang_thai: de-xuat
ma: chua-sinh
sources: [16_NEW_BusinessFlow §2.13 §4, doc/modules/MOD-15_bao-cao-dashboard/04_F06_danh-sach-khach-den-va-di-arrival-va.md, doc/modules/MOD-15_bao-cao-dashboard/01_quy-tac-chung.md, doc/modules/MOD-15_bao-cao-dashboard/05_du-lieu.md, doc/modules/MOD-15_bao-cao-dashboard/06_tich-hop.md, doc/modules/MOD-15_bao-cao-dashboard/07_nghiem-thu_F06.md, A-09, A-10, A-54, A-67, A-74, Q-62, Q-70, BR-M15-001, BR-M15-003, BR-M15-004, BR-M15-005, BR-M15-006, BR-M15-007, BR-M15-011, BR-M15-012, BR-M15-013, BR-M15-014, BR-M15-015, BR-M15-016, BR-M15-051, BR-M15-052, BR-M15-053, BR-M15-054, BR-M15-055, BR-M15-056, BR-M15-057, BR-M15-058, BR-M15-063, BR-M15-088, BR-M15-160, OQ-M15-021, OQ-M15-033, OQ-M15-059]
tables:
  - sql-table/TimeSystem.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
  - sql-table/Room.sql | chi-doc
  - sql-table/RoomType.sql | chi-doc
  - sql-table/Reservation.sql | chi-doc
  - sql-table/ReservationRoom.sql | chi-doc
  - sql-table/ReservationRoomCustomer.sql | chi-doc
  - sql-table/Customer.sql | chi-doc
  - sql-table/Partner.sql | chi-doc
  - sql-table/Transaction.sql | chi-doc
enums: [EReservationRoomStatus, ERentalType, EHousekeepingStatus]
open: [Q-70, OQ-M15-021, OQ-M15-033, OQ-M15-059]
---

# F-15-06 — Danh sách khách đến và đi (Arrival, Departure)

## Mục tiêu
Cho người dùng xem danh sách phòng-đơn đến và đi của MỘT ngày ở MỘT khách sạn, kèm trạng thái đã nhận phòng hoặc trả phòng chưa, để chuẩn bị đón khách và làm thủ tục trả phòng trong ngày. Thẻ Khách đến thêm cột Buồng phòng của phòng nhận khách; thẻ Khách đi thêm Số dư Folio và số bill khác 0 để xử lý trước khi bấm Check-out. Chế độ Gom theo đơn gộp đơn đoàn (tới CF-10 phòng-đơn mỗi đơn, mặc định 100) về một dòng.

Chức năng thuộc luồng 13 "Xem dữ liệu" (tệp luồng `16_NEW_BusinessFlow.md` mục 2.13 và §4, A-54): chỉ đọc, KHÔNG phải key quy trình, không đổi trạng thái hồ sơ nào. MOD-15 không có bảng riêng (BR-M15-004, A-74): mọi số liệu đọc qua khung nhìn VW của module chủ. Xuất và In ghi nhật ký thao tác của lõi (BR-M15-013); Xem không ghi gì.

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO; khách sạn thuộc tập khách sạn được gán nếu lõi đã cấu hình (INV-05); luồng phẳng giai đoạn 1 nên vai trò quản trị có mọi quyền (A-09, D12).
- Khách sạn đã có dòng `TimeSystem` (ngày hệ thống D, VW-01); chưa có thì Xem khoá (R-15-06-5).
- Ô Khách sạn đã chọn; client gửi `HotelId` trong mỗi request (A-10).
- Bảng đã có (đọc qua VW): `TimeSystem`, `Hotel`, `Room`, `RoomType`, `Reservation`, `ReservationRoom`, `ReservationRoomCustomer`, `Customer`, `Partner`, `Transaction`. Số dư Folio (VW-06) và số bill khác 0 (VW-22) là khung nhìn tính từ `Transaction` của MOD-08, không phải bảng.

## Luồng chính
1. Người dùng mở màn: giao diện hiện hàng lọc, ô Khách sạn tự chọn theo R-15-06-2; chưa chọn được thì báo cáo chưa chạy. Có khách sạn thì đọc D (VW-01) và đặt ô Ngày bằng D, thẻ mặc định là Khách đến.
2. Người dùng chỉnh bộ lọc (Ngày, thẻ, Trạng thái, Loại phòng, Tìm kiếm, Gom theo đơn) rồi bấm Xem. Giao diện kiểm ô ngày và ô Tìm kiếm trước (R-15-06-6, R-15-06-7), sai thì báo ngay dưới ô và không gửi.
3. Máy chủ kiểm lại mọi tham số và đối chiếu `HotelId` với tập đã gán và với mọi mã bản ghi trong yêu cầu (R-15-06-3, R-15-06-8).
4. Thẻ Khách đến: máy chủ đọc VW-03 lọc ngày của `CheckInTime` bằng Ngày, `Status` thuộc ô Trạng thái, loại phòng, theo trang (R-15-06-10). Thẻ Khách đi: đọc VW-03 hai lần (nhánh Checkout lọc `StatusDateSystem` bằng Ngày, nhánh Checkin lọc ngày trả bằng Ngày) rồi hợp (R-15-06-11). Ô Tìm kiếm có nhập thì đọc theo hai nhánh VW-04 và VW-03 rồi hợp (R-15-06-9).
5. Máy chủ ghép các cột: đơn và người đặt (VW-04), khách của từng phòng-đơn (VW-21) và họ tên khách, tên đối tác (VW-09), mã phòng, loại phòng, `HousekeepingStatus` (VW-07), phòng-đơn Checkin khác giữ cùng phòng (VW-03); thẻ Khách đi thêm `Balance` Folio (VW-06) và số bill khác 0 (VW-22, theo lô tối đa 100 mã đơn).
6. Máy chủ tính khối tổng hợp đầu bảng (R-15-06-22); bật Gom theo đơn thì gom theo đơn ở máy chủ rồi phân trang theo đơn (R-15-06-23).
7. Giao diện hiện khối tổng hợp, bảng phân trang (mặc định 50 dòng), "Số liệu lúc" và ngày hệ thống D. Lỗi hoặc quá 60 giây ở bất kỳ truy vấn nào: hiện "Lỗi tính báo cáo, vui lòng thử lại." và KHÔNG hiện số nào (R-15-06-30).
8. Người dùng đổi thẻ (ô Trạng thái về mặc định thẻ mới, Loại phòng và Tìm kiếm giữ nguyên), đổi trang hoặc đổi cỡ trang, rồi bấm Xem lại khi đổi bộ lọc; bấm Mở đơn trên một dòng thì điều hướng sang hộp thoại đơn của MOD-06, không ghi gì (R-15-06-24).
9. Xuất hoặc In: máy chủ chạy lại truy vấn với đúng bộ lọc của lần Xem gần nhất, kiểm trần dòng, ghi nhật ký thao tác của lõi rồi mới tạo tệp `.xlsx` hoặc mở bản xem trước in (R-15-06-26 đến R-15-06-29).

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-15-06-1 | Chức năng chỉ đọc: KHÔNG ghi dữ liệu nghiệp vụ, KHÔNG gọi lệnh ghi, KHÔNG nhận hay phát sự kiện, KHÔNG có bảng riêng; một lần Xem, Xuất hoặc In không tạo, sửa, xoá bản ghi nào của PMS. Chức năng không thuộc key nên KHÔNG dùng enum `EProcessLogAction`. | BR-M15-004, A-54, A-74 |
| R-15-06-2 | Mỗi lần xem tính đúng MỘT khách sạn, chọn ở ô Khách sạn (bắt buộc), KHÔNG cộng gộp hai khách sạn. Mặc định: tập khách sạn xem được chỉ có một thì tự chọn; không thì khách sạn chọn gần nhất ở một báo cáo bất kỳ trong cùng phiên, miễn còn thuộc tập; chưa có thì để trống và chưa chạy. Danh sách gồm cả khách sạn Ngừng sử dụng (nhãn "Ngừng sử dụng"). Khi đổi khách sạn: ô Loại phòng về trống, ô Ngày về D của khách sạn mới; thẻ, Trạng thái, Tìm kiếm, Gom theo đơn, cỡ trang giữ nguyên. | BR-M15-001, BR-M15-002, BR-M15-015, A-10 |
| R-15-06-3 | Máy chủ chặn truy cập chéo khách sạn ở mọi yêu cầu, kể cả gọi thẳng API. (a) `HotelId` ngoài tập đã gán cho người dùng: từ chối "Bạn không có quyền xem dữ liệu của khách sạn này.", không trả dữ liệu. (b) Mã bản ghi mang trong yêu cầu (mã loại phòng, mã đơn của nút Mở đơn) không thuộc `HotelId` của yêu cầu: tra theo khoá chính kèm `HotelId` nên coi như không tìm thấy, trả "Không tìm thấy dữ liệu." cho cả yêu cầu, KHÔNG bỏ riêng mã sai để chạy phần còn lại. Ẩn nút ở giao diện không thay được việc chặn này. | BR-M15-003, DC-02, INV-05, INV-16, A-10 |
| R-15-06-4 | Dữ liệu của module khác chỉ đọc qua khung nhìn do module chủ công bố: VW-01 (ngày hệ thống), VW-03 (phòng-đơn), VW-04 (đơn, người đặt, lọc chuỗi), VW-06 (`Balance` Folio), VW-07 (phòng, loại phòng, `HousekeepingStatus`, tiêu đề Xuất và In), VW-09 (họ tên khách, tên đối tác; truy vấn kèm `HotelId`), VW-21 (khách của phòng-đơn), VW-22 (bill của đơn). KHÔNG đọc bảng nội bộ của module khác, KHÔNG dùng cột ngoài danh sách công bố; KHÔNG tự tính tồn phòng. | BR-M15-005, CR-01 |
| R-15-06-5 | Ngày hệ thống D của khách sạn đọc từ VW-01 và dùng cho mọi giá trị mặc định về ngày. Khách sạn chưa có ngày hệ thống: hiện "Khách sạn chưa có ngày hệ thống" và khoá nút Xem. Mọi giờ trong ngày hiển thị theo giờ Việt Nam UTC+7. | BR-M15-006, DC-01 |
| R-15-06-6 | Ô Ngày nhận ngày bất kỳ, kể cả ngày đã qua và ngày sắp tới (đây là danh sách đơn đã có, KHÔNG phải dự báo công suất); KHÔNG áp ràng buộc "không lớn hơn D" của các báo cáo khác. Ô trống thì lấy D; sai định dạng thì báo "Ngày không hợp lệ" và không chạy. Máy chủ kiểm lại cùng điều kiện và cùng thông điệp. | BR-M15-051, BR-M15-006 |
| R-15-06-7 | Ô Tìm kiếm cắt khoảng trắng hai đầu, từ 2 đến 100 ký tự khi có nhập; ít hơn 2 ký tự thì báo "Từ khoá tối thiểu 2 ký tự" dưới ô và không chạy. Mọi ký tự là ký tự thường (không có ký tự đại diện); so khớp một phần, không phân biệt hoa thường và dấu; ô trắng là không lọc. Máy chủ kiểm lại. | BR-M15-051, BR-M15-006 |
| R-15-06-8 | Máy chủ từ chối "Tham số không hợp lệ" và không trả dữ liệu khi: `Tab` ngoài 0 (Khách đến) và 1 (Khách đi); `Statuses` có giá trị ngoài miền của thẻ (thẻ Khách đến: NoShow 0, Booked 1, Cancel 2, Checkin 3, Checkout 4; thẻ Khách đi: Checkin 3, Checkout 4); cỡ trang ngoài 20, 50, 100; `GroupByReservation` không phải đúng hoặc sai. | BR-M15-006, BR-M15-007 |
| R-15-06-9 | Cách đọc khi ô Tìm kiếm có nhập là hợp của hai nhánh, mỗi phòng-đơn một dòng: nhánh 1 đọc VW-04 lọc chuỗi chứa trên `BookingReference`, `BookingName` và họ tên người đặt để lấy tối đa 100 mã đơn rồi đọc VW-03 theo danh sách mã đơn đó và theo khoảng ngày; nhánh 2 đọc VW-03 với từ khoá số phòng hoặc tên khách. Nhánh 1 khớp quá 100 đơn thì báo "Từ khoá quá rộng, hãy gõ thêm" và KHÔNG chạy. Ô Loại phòng và ô Tìm kiếm áp cho cả hai thẻ. | BR-M15-051 |
| R-15-06-10 | Thẻ Khách đến liệt kê phòng-đơn của VW-03 cùng khách sạn có ngày của `CheckInTime` bằng Ngày và `Status` thuộc ô Trạng thái. Mặc định gồm Booked, Checkin, Checkout, NoShow; Cancel mặc định ẩn, người dùng bật được. Thứ tự: `CheckInTime` tăng dần, bằng nhau thì mã đặt phòng. Mỗi phòng-đơn một dòng ở chế độ thường. | BR-M15-052, VW-03, SM-01 |
| R-15-06-11 | Thẻ Khách đi liệt kê phòng-đơn của VW-03 cùng khách sạn thuộc đúng MỘT trong hai nhánh rời nhau: Checkout có ngày của `StatusDateSystem` (ngày bấm Check-out) bằng Ngày; Checkin có ngày của `CheckOutTime` (ngày trả dự kiến) bằng Ngày. Phòng-đơn Booked, Cancel, NoShow KHÔNG vào thẻ này. Đọc hai nhánh bằng hai lần đọc VW-03 dạng danh sách theo trang rồi hợp; ô Trạng thái chỉ còn Checkin hoặc Checkout thì chỉ đọc nhánh tương ứng. Thứ tự: thời điểm trả tăng dần (`ActualCheckOutTime` với Checkout, `CheckOutTime` với Checkin), bằng nhau thì mã đặt phòng. | BR-M15-053, XF-10, D92 |
| R-15-06-12 | Mặc định thẻ là Khách đến; đổi thẻ đặt ô Trạng thái về mặc định của thẻ mới (Khách đi: Checkin, Checkout), giữ nguyên ô Loại phòng và ô Tìm kiếm. Ô Trạng thái để trống nghĩa là mặc định của thẻ. | BR-M15-051 |
| R-15-06-13 | Nhãn Trạng thái thẻ Khách đến: Booked "Chưa đến", Checkin "Đã nhận phòng", Checkout "Đã trả phòng", NoShow "Khách không đến", Cancel "Đã huỷ". Thẻ Khách đi: Checkin "Chờ trả phòng", Checkout "Đã trả phòng". Dòng "Chưa đến" và "Chờ trả phòng" tô nổi để lễ tân thấy việc còn lại. | BR-M15-054 |
| R-15-06-14 | Cột Ngày nhận, Ngày trả là `CheckInTime`, `CheckOutTime` dạng dd/MM/yyyy HH:mm; Số đêm là số ngày giữa ngày trả và ngày nhận, "-" khi thuê giờ; Hình thức thuê là Ngày hoặc Giờ theo `RentalType`. | 04_F06 Trường dữ liệu, ERentalType |
| R-15-06-15 | Cột Người đặt là `OrdererFullName` của đơn (VW-04). Cột Khách ở liệt kê họ tên khách có dòng ở phòng-đơn trong VW-21 và còn ở tại Ngày theo định nghĩa khách của phòng-đơn: giờ vào riêng (`CheckInTime` của khách, trống thì lấy của phòng-đơn) có ngày không sau Ngày và giờ rời riêng (trống thì lấy của phòng-đơn) có ngày không trước Ngày; khách đã gỡ khỏi phòng-đơn trước Ngày không tính, khách gỡ trong Ngày vẫn tính. Tên lấy `FullName` của VW-09 theo `CustomerId`, tối đa ba tên rồi "và N khách khác"; Số khách là số khách thoả định nghĩa; phòng-đơn chưa gán khách hiện "-". | BR-M15-055, BR-M15-063, OQ-M15-033, INV-22 |
| R-15-06-16 | Dòng Booked chưa gán khách ở thẻ Khách đến hiện "dự kiến N" ở cột Số khách với N bằng `Adults` cộng `Childrens` cộng `Babies` của phòng-đơn (VW-03); N bằng 0 thì hiện "-". Phòng-đơn đã gán khách luôn hiện số đã gán, không bao giờ hiện số dự kiến; số khách thực của báo cáo vẫn đếm từ VW-21. | BR-M15-055, hợp đồng 0.4.46 H-06 |
| R-15-06-17 | Phòng-đơn Booked của đơn tạm giữ (`IsHold` true) có trong thẻ Khách đến như mọi phòng-đơn Booked, chưa có nhãn riêng. | BR-M15-055, OQ-M15-059 |
| R-15-06-18 | Cột Đối tác là `Partner.Name` của đối tác của đơn (VW-09, tra theo `Id` kèm `HotelId`); cột Phòng là `Room.Code` (VW-07 theo `RoomId`) hoặc "Chưa xếp" khi `RoomId` trống; cột Loại phòng là `RoomType.Name`. Bản ghi Ngừng sử dụng vẫn hiện đúng tên ở dữ liệu cũ; ô lọc Loại phòng liệt kê cả loại Ngừng sử dụng kèm nhãn "Ngừng sử dụng". | BR-M15-055, BR-M15-056, BR-M15-015 |
| R-15-06-19 | Cột Buồng phòng chỉ có ở thẻ Khách đến, ở dòng "Chưa đến" đã xếp phòng, khi Ngày bằng D; ngày khác thì không có cột. Hiện `HousekeepingStatus` hiện tại của phòng đọc từ VW-07 (Dirty, Cleaning, Clean, Inspected, DoNotDisturb); nếu phòng đã xếp còn một phòng-đơn khác `Status` Checkin giữ cùng `RoomId` trong VW-03 (khách cũ chưa trả, phòng đang Sắp trả) thì hiện "Chờ khách cũ trả" thay cho giá trị Buồng phòng. Dòng "Chưa xếp" để trống cột này. MOD-15 KHÔNG ghi `HousekeepingStatus` và KHÔNG lặp lại báo cáo Bảng buồng phòng của MOD-05. | BR-M15-056, XF-19, XF-04, S4-19 |
| R-15-06-20 | Cột Số dư Folio (chỉ thẻ Khách đi) là `Balance` Folio của phòng-đơn qua VW-06; cột Bill khác 0 là số bill của Folio có `Total` khác 0 qua VW-22 với `BalanceSign` `NonZero`, đọc theo lô tối đa 100 mã đơn (lô rỗng thì KHÔNG gọi). Dòng có Số dư Folio khác 0 hoặc Bill khác 0 lớn hơn 0 tô nổi, kể cả khi `Balance` bằng 0 do bill dương và bill âm bù nhau, vì Check-out bị chặn tới khi từng bill của Folio bằng 0. Báo cáo chỉ hiển thị, KHÔNG xử lý số dư. Số tiền VND nguyên đồng, dấu phân cách hàng nghìn, số âm có dấu trừ. | BR-M15-057, BR-M15-008, XF-10, INV-17, DC-11 |
| R-15-06-21 | Đọc nhiều khung nhìn nên một truy vấn lỗi là cả báo cáo lỗi (R-15-06-30). Thông điệp riêng của khung nhìn (danh sách đơn rỗng hoặc quá 100 mã) KHÔNG chuyển cho người dùng: MOD-15 không bao giờ gửi danh sách rỗng hay quá 100 mã, gặp thì là lỗi chương trình và báo như một truy vấn lỗi. | BR-M15-011, BR-M15-057 |
| R-15-06-22 | Khối tổng hợp đầu bảng tính theo Ngày, Loại phòng và Tìm kiếm, KHÔNG theo ô Trạng thái, đếm theo phòng-đơn kể cả khi bật Gom theo đơn. Thẻ Khách đến: Dự kiến là số phòng-đơn Booked, Checkin, Checkout, NoShow; Đã nhận phòng là Checkin cộng Checkout; Chưa đến là Booked; Không đến là NoShow (Cancel không vào Dự kiến). Thẻ Khách đi: Dự kiến là Checkin cộng Checkout; Đã trả phòng là Checkout; Chờ trả phòng là Checkin. | BR-M15-058 |
| R-15-06-23 | Hộp Gom theo đơn (`GroupByReservation`, mặc định tắt, áp cho cả hai thẻ) đổi bảng thành mỗi đơn có ít nhất một phòng-đơn khớp một dòng: Mã đặt phòng, Người đặt, Đối tác, Số phòng-đơn khớp, Số khách (số khách khác nhau có dòng ở các phòng-đơn khớp), Ngày nhận sớm nhất (Khách đến) hoặc Ngày trả muộn nhất (Khách đi), Trạng thái tổng hợp (số phòng-đơn theo từng nhãn, ví dụ "Chưa đến 30; Đã nhận phòng 10") và, ở thẻ Khách đi, Số dư Folio bằng tổng `Balance` Folio của các phòng-đơn khớp. Dòng đơn mở ra được các phòng-đơn của đơn theo cột của chế độ thường, phân trang theo DC-14. Phân trang, sắp xếp (theo ngày của phòng-đơn sớm nhất rồi mã đặt phòng) và tổng số dòng tính theo đơn ở máy chủ. | BR-M15-088, DC-14, M5-26, CF-10 |
| R-15-06-24 | Nút Mở đơn trên dòng (luôn hiện ở dòng có mã đặt phòng) CHỈ điều hướng sang hộp thoại đơn của MOD-06, mã đơn gửi kèm `HotelId`; không ghi gì; quyền xem đơn do MOD-06 kiểm. | BR-M15-058, BR-M15-003 |
| R-15-06-25 | Mọi bảng kết quả phân trang, đếm và sắp xếp ở máy chủ theo DC-14: ba mức 20, 50, 100 dòng mỗi trang, mặc định 50, tối đa 100; hiện tổng số dòng khớp bộ lọc; KHÔNG có truy vấn trả toàn bộ. Khối tổng hợp không phân trang. | BR-M15-007, DC-14 |
| R-15-06-26 | Xuất lấy bảng của thẻ đang xem theo chế độ đang chọn (bật Gom theo đơn thì mỗi đơn một dòng, tắt thì mỗi phòng-đơn một dòng), đúng bộ lọc của lần Xem gần nhất, mọi dòng khớp (không phân trang) tới trần 50,000 dòng; vượt thì KHÔNG tạo tệp, hiện "Kết quả vượt 50,000 dòng, hãy thu hẹp bộ lọc" và không ghi nhật ký. Tệp `.xlsx` có tiêu đề gồm `CompanyReportTitle1`, `CompanyReportTitle2`, `Name`, `Address`, `Logo` của khách sạn, tên báo cáo, bộ lọc, "Số liệu lúc" và người thực hiện. | BR-M15-014, OQ-M15-021 |
| R-15-06-27 | In dùng đúng bộ lọc của lần Xem gần nhất, lấy mọi dòng khớp tới trần 2,000 dòng; vượt thì KHÔNG mở bản in, hiện "Kết quả vượt 2,000 dòng, hãy thu hẹp bộ lọc". In mở bản xem trước in của trình duyệt với cùng tiêu đề như tệp Xuất. | BR-M15-014, OQ-M15-021 |
| R-15-06-28 | Mỗi lần Xuất hoặc In PHẢI sinh MỘT dòng nhật ký thao tác của lõi (`adm.Log`, A-67): người thực hiện, thời điểm, tên báo cáo, khách sạn (`DepartmentId`) và bộ lọc, ghi TRƯỚC khi tạo tệp hoặc mở bản in. Không ghi được nhật ký thì KHÔNG tạo tệp, KHÔNG mở bản in và hiện "Không ghi được nhật ký thao tác, vui lòng thử lại."; Xem không ghi nhật ký. Chức năng không thuộc key nên chuỗi hành động nhật ký ("Xuất báo cáo", "In báo cáo") và cách điền `ObjectType`, `ObjectId` là [AI đề xuất]. | BR-M15-013, A-67, D14, INV-14 |
| R-15-06-29 | [AI đề xuất] Bộ lọc ghi vào nhật ký Xuất và In KHÔNG chép chuỗi ô Tìm kiếm (chuỗi có thể là họ tên khách): chỉ ghi "Tìm kiếm: có nhập". Nhật ký không chứa họ tên, số giấy tờ hay giá trị cột cá nhân của `Customer` (cùng luật chỉ ghi "đã đổi" của đợt 2). | Q-62, A-67, BR-M15-012 |
| R-15-06-30 | Một truy vấn lỗi hoặc quá 60 giây cho một lần Xem hoặc một lần Xuất thì báo cáo hiện "Lỗi tính báo cáo, vui lòng thử lại." và KHÔNG hiện số nào của lần chạy đó, kể cả khối tổng hợp hay tổng một phần; hai nút Xuất và In khoá. Phép kiểm cộng nội bộ sai (tổng các dòng gom khác số dòng phòng-đơn) cũng báo lỗi này và ghi nhật ký máy chủ (không phải nhật ký thao tác của lõi). 60 giây là hằng số giao diện. | BR-M15-011, OQ-M15-021 |
| R-15-06-31 | Báo cáo KHÔNG hiển thị, xuất hay in số giấy tờ của khách và thông tin khách nhập tay theo bill; chỉ dùng họ tên (`FullName` của VW-09); khách đã ẩn danh hoá hiện đúng giá trị ẩn danh đọc từ VW-09. MOD-15 chỉ xin nhóm cột (a) đối tác và nhóm cột (b) mức nhận diện của VW-09 (`Id`, `FullName`, `IsAnonymized`), KHÔNG đọc nhóm (c) liên hệ và giấy tờ, KHÔNG đọc VW-18. | BR-M15-012, BR-M15-160, D90, D37 |
| R-15-06-32 | Báo cáo hiện "Số liệu lúc" (ngày giờ UTC+7 của lần chạy) và ngày hệ thống D tại thời điểm đó. Xuất và In chạy lại truy vấn nên số của tệp hoặc bản in có thể khác lần Xem nếu dữ liệu đã đổi giữa hai lần; "Số liệu lúc" của tệp ghi đúng mốc của lần chạy lại. | BR-M15-010, BR-M15-014, LF-M15-02 |
| R-15-06-33 | Mã hành động SRS (chỉ để truy vết, không dùng làm tên quyền): `M15-F06-VIEW`, `M15-F06-EXPORT`, `M15-F06-PRINT`; chức năng KHÔNG có VIEW_DETAIL. Core chưa cấu hình phân quyền thì mọi nút dùng được (luồng phẳng); MOD-15 không có hành động nhạy cảm. | BR-M15-016, A-09, D12 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất]. Thông điệp theo SRS.

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| `HotelId` ngoài tập khách sạn đã gán cho người dùng | HOTEL_FORBIDDEN [AI đề xuất] | "Bạn không có quyền xem dữ liệu của khách sạn này."; không trả dữ liệu |
| Mã bản ghi trong yêu cầu (loại phòng, mã đơn) thuộc khách sạn khác | NOT_FOUND [AI đề xuất] | "Không tìm thấy dữ liệu." cho cả yêu cầu; không bỏ riêng mã sai |
| Tham số ngoài miền (`Tab`, `Statuses`, cỡ trang, `GroupByReservation`) | INVALID_PARAMETER [AI đề xuất] | "Tham số không hợp lệ"; không trả dữ liệu |
| Khách sạn chưa có ngày hệ thống | NO_TIME_SYSTEM [AI đề xuất] | "Khách sạn chưa có ngày hệ thống"; khoá nút Xem; không có bảng |
| Ô Ngày sai định dạng | DATE_INVALID [AI đề xuất] | "Ngày không hợp lệ" dưới ô; không chạy |
| Từ khoá ít hơn 2 ký tự | KEYWORD_TOO_SHORT [AI đề xuất] | "Từ khoá tối thiểu 2 ký tự"; không chạy |
| Nhánh VW-04 của từ khoá khớp quá 100 đơn | KEYWORD_TOO_BROAD [AI đề xuất] | "Từ khoá quá rộng, hãy gõ thêm"; không chạy |
| Truy vấn lỗi hoặc quá 60 giây | REPORT_FAILED [AI đề xuất] | "Lỗi tính báo cáo, vui lòng thử lại."; không hiện số nào; khoá Xuất và In |
| Xuất quá 50,000 dòng | EXPORT_LIMIT [AI đề xuất] | "Kết quả vượt 50,000 dòng, hãy thu hẹp bộ lọc"; không tạo tệp; không ghi nhật ký |
| In quá 2,000 dòng | PRINT_LIMIT [AI đề xuất] | "Kết quả vượt 2,000 dòng, hãy thu hẹp bộ lọc"; không mở bản in; không ghi nhật ký |
| Lõi không ghi được nhật ký thao tác khi Xuất hoặc In | LOG_FAILED [AI đề xuất] | "Không ghi được nhật ký thao tác, vui lòng thử lại."; không tạo tệp; không mở bản in |
| Người dùng không có quyền xem, xuất hoặc in | FORBIDDEN [AI đề xuất] | Ẩn hoặc khoá nút; gọi thẳng API bị từ chối |

## Phạm vi dữ liệu & quyền
- Người dùng thấy phòng-đơn của MỘT khách sạn đã chọn mỗi lần; không thấy khách sạn khác dù gọi thẳng API (A-10, INV-05). Khi lõi chưa cấu hình phân quyền (luồng phẳng, D12) danh sách khách sạn gồm mọi khách sạn.
- Tác nhân: tệp luồng §4 ghi `QUAN_LY` cho cả 19 báo cáo (người xem chính theo đề xuất, chốt ở GĐ 4, A-54); SRS ghi Lễ tân là người dùng chính của báo cáo này. Luồng phẳng nên chưa lệch hành vi.
- Quyền theo `Controller/Action` ở SSO (A-09), chức năng không thuộc key nên tên quyền chưa có ở tệp luồng; đề xuất `Reporting/ArrivalDepartureIndex` (xem), `Reporting/ArrivalDepartureExport`, `Reporting/ArrivalDeparturePrint` [AI đề xuất]. Mã truy vết SRS (không dùng làm tên quyền): M15-F06-VIEW, M15-F06-EXPORT, M15-F06-PRINT.
- Nút Mở đơn hiện cho mọi người dùng; quyền mở hộp thoại đơn do MOD-06 quyết định.
- Báo cáo không hiện số giấy tờ khách; họ tên khách hiện cho người xem báo cáo (R-15-06-31).

## Tác động bảng
Chức năng không ghi bảng PMS nào. Mọi truy vấn kèm `HotelId`.

| Bảng | Thao tác | Cột |
|---|---|---|
| `TimeSystem` | SELECT | `HotelId`, `Date` (VW-01: ngày hệ thống D) |
| `Hotel` | SELECT | `Id`, `Code`, `Name`, `Status`, `Address`, `CompanyReportTitle1`, `CompanyReportTitle2`, `Logo` (VW-07: ô Khách sạn, tiêu đề Xuất và In) |
| `ReservationRoom` | SELECT | `Id`, `ReservationId`, `HotelId`, `RoomId`, `RoomTypeId`, `Status`, `RentalType`, `CheckInTime`, `CheckOutTime`, `ActualCheckOutTime`, `StatusDateSystem`, `Adults`, `Childrens`, `Babies` (VW-03; hai nhánh Khách đi, nhánh tìm từ khoá, phòng-đơn Checkin giữ cùng phòng) |
| `Reservation` | SELECT | `Id`, `HotelId`, `BookingReference`, `BookingName`, `Status`, `PartnerId`, `OrdererFullName` (VW-04; lọc chuỗi chứa tối đa 100 mã đơn) |
| `ReservationRoomCustomer` | SELECT | `ReservationRoomId`, `CustomerId`, `CheckInTime`, `CheckOutTime` (VW-21: khách của phòng-đơn theo giờ vào và giờ rời riêng) |
| `Customer` | SELECT | `Id`, `FullName`, `IsAnonymized` (VW-09 nhóm (b); KHÔNG đọc `IdentificationCard`, `Phone`, `Email`, `Address`, `Birthday`, `Note`) |
| `Partner` | SELECT | `Id`, `Name` (VW-09 nhóm (a): cột Đối tác) |
| `Room` | SELECT | `Id`, `HotelId`, `Code`, `HousekeepingStatus` (VW-07: cột Phòng, Buồng phòng; không ghi) |
| `RoomType` | SELECT | `Id`, `HotelId`, `Name`, `Status` (VW-07: cột Loại phòng, ô lọc) |
| `Transaction` | SELECT | `HotelId`, `ReservationId`, `FolioReservationRoomId`, `Page`, `Total` (không đọc trực tiếp: qua VW-06 `Balance` Folio và VW-22 số bill khác 0; ghi chú nội dung giao dịch không đọc) |
| `adm.Log` (lõi) | INSERT | Chỉ khi Xuất hoặc In: người thực hiện, thời điểm, hành động, `ObjectType`, `DepartmentId` (khách sạn), bộ lọc không chứa chuỗi Tìm kiếm (R-15-06-28, R-15-06-29); không ghi khi Xem |

Chức năng KHÔNG đọc `Zone`, `Product`, `StayDeclaration`, `NightAuditLog`. Không có bảng của đợt sau.

## Giao diện
[AI đề xuất — chờ dev duyệt, Q-70] Căn cứ: loại màn, cỡ, hàng lọc, trạng thái và nút lấy từ khung FE (`analytics-dashboard` khuôn «xuất sổ / thống kê», `readonly-table paging: true` trong `fe-ui-catalog.yaml`; `ux/kinds/analytics-dashboard.md`, `ux/kinds/list.md`, `ux/kinds/detail-dialog.md` mục "Khi nào CÓ màn xem thông tin", `ux/ux-global.md`); bộ lọc, cột, nhãn và thông điệp lấy từ bảng Hành động, Trường dữ liệu và quy tắc của SRS (`04_F06_danh-sach-khach-den-va-di-arrival-va`) và AC-M15-053 đến AC-M15-060, 099, 100, 197, 246, 247. **SRS chỉ mô tả bằng chữ, không có mockup**, nên bố cục chi tiết là thiết kế mới của AI (D10). Khung FE chưa có mẫu báo cáo «hai thẻ + khối tổng hợp + bảng phân trang + gom theo đơn»; chưa kiểm template nào khớp hoàn toàn (D4): M1 mượn khuôn xuất sổ / thống kê của `analytics-dashboard`, phương án thay thế là `list` (UI-15-06-6).

**Màn và luồng.** M1 Danh sách khách đến và đi (TRANG chỉ đọc, `analytics-dashboard` mượn khuôn, nằm trong nhóm menu Báo cáo). Bấm Mở đơn trên một dòng → hộp thoại đơn của MOD-06 (điều hướng, không thuộc F-15-06). Bật Gom theo đơn: bấm dòng đơn → M2 hộp xem phòng-đơn của đơn (UI-15-06-10). Xuất → tải tệp `.xlsx`; In → bản xem trước in của trình duyệt. Không có màn thêm, sửa, xoá và không có hộp xác nhận. Màn xem thông tin riêng: KHÔNG đề xuất (D11, UI-15-06-12).

**M1 — Màn Danh sách khách đến và đi.** Đầu trang: tiêu đề "Khách đến và đi" kèm tên khách sạn đang chọn; bên phải hai nút `Xuất` (viền, có chữ) và `In` (viền, có chữ), khoá khi báo cáo chưa chạy hoặc đang lỗi (UI-15-06-2, UI-15-06-3). Hàng «Sổ»: `g-tabs` variant `segmented`, chỉ đầu tab: `Khách đến` (mặc định) · `Khách đi`. Hàng lọc (MỘT hàng flex-wrap, ô cỡ `sm`, rộng theo nội dung):

| Ô | Nhãn | Loại ô | Bắt buộc | Ghi chú |
|---|---|---|---|---|
| `HotelId` | Khách sạn | chọn một (`ct-field select`) | có | kèm nhãn "Ngừng sử dụng"; tự chọn theo R-15-06-2 |
| `ReportDate` | Ngày | ngày (`ct-date`) | có (trống thì lấy D) | mặc định D; nhận ngày bất kỳ |
| `Statuses` | Trạng thái | chọn nhiều | không | miền theo thẻ; về mặc định khi đổi thẻ |
| `RoomTypeIds` | Loại phòng | chọn nhiều | không | kèm "Ngừng sử dụng"; về trống khi đổi khách sạn |
| `Keyword` | Tìm kiếm | ô chữ, 2 đến 100 ký tự | không | khớp mã đặt phòng, tên đơn, người đặt, khách, mã phòng (UI-15-06-9) |
| `GroupByReservation` | Gom theo đơn | hộp chọn (công tắc) | có (mặc định tắt) | áp cho cả hai thẻ |
| — | `Xem` (nút chính) · `Đặt lại bộ lọc` (nút icon) | nút | — | `Xem` khoá khi chưa chọn khách sạn, chưa có ngày hệ thống hoặc đang chạy; `Đặt lại` giữ nguyên khách sạn |

Dưới hàng lọc: khối tổng hợp `g-stat-tiles` (vẽ đủ ô ngay từ đầu): thẻ Khách đến gồm Dự kiến · Đã nhận phòng · Chưa đến · Không đến; thẻ Khách đi gồm Dự kiến · Đã trả phòng · Chờ trả phòng. Số của khối không đổi khi đổi ô Trạng thái hay bật Gom theo đơn (R-15-06-22). Dòng "Số liệu lúc [giờ] · Ngày hệ thống [D]" nhỏ dưới hàng lọc (UI-15-06-5).

Bảng kết quả (`readonly-table`, `paging: true`, máy chủ phân trang 50 dòng, chọn 20, 50, 100; chiều cao lấp phần còn lại của trang). Cột hiện mặc định chế độ thường (8 cột, UI-15-06-8), thẻ Khách đến: STT · Mã đặt phòng (dòng phụ: Đối tác) · Người đặt · Khách ở (dòng phụ: Số khách, hoặc "dự kiến N") · Phòng (dòng phụ: Loại phòng, hoặc "Chưa xếp") · Lưu trú (Ngày nhận → Ngày trả, dòng phụ: Số đêm · Hình thức thuê) · Trạng thái (pill) · Buồng phòng (chỉ khi Ngày bằng D); cột tác vụ cuối: nút icon `Mở đơn`. Thẻ Khách đi thay cột Buồng phòng bằng Số dư Folio (dòng phụ: "Bill khác 0: n"). Dòng "Chưa đến" và "Chờ trả phòng", cùng dòng Số dư Folio khác 0 hoặc Bill khác 0 lớn hơn 0, tô nổi bằng nền nhạt tông cảnh báo kèm biểu tượng và chữ (không dựa riêng màu, UI-15-06-11). Bật Gom theo đơn thì cột đổi thành: STT · Mã đặt phòng · Người đặt · Đối tác · Số phòng-đơn · Số khách · Ngày nhận sớm nhất (hoặc Ngày trả muộn nhất) · Trạng thái tổng hợp (thẻ Khách đi thêm Số dư Folio ở dòng phụ của Trạng thái tổng hợp).

Trạng thái đặc biệt: chưa chọn khách sạn: `g-empty-state` "Chọn khách sạn để xem danh sách"; khách sạn chưa có ngày hệ thống: `g-note` tông cảnh báo "Khách sạn chưa có ngày hệ thống", nút Xem khoá; rỗng sau khi chạy: "Không có phòng-đơn đến (hoặc đi) trong ngày đã chọn" và khối tổng hợp bằng 0; lỗi: xem UI-15-06-4. Đổi trang không chạy lại khối tổng hợp.

**M2 — Hộp xem phòng-đơn của một đơn (chỉ khi bật Gom theo đơn).** `detail-dialog` cỡ `xl`, chỉ đọc, header: mã đặt phòng và Người đặt; thân: bảng phòng-đơn theo cột chế độ thường, phân trang DC-14 (50 dòng); footer chỉ có nút `Đóng` (hộp cỡ `xl` có footer, `ux/kinds/detail-dialog.md`); mỗi dòng giữ nút `Mở đơn`.

**Hình phác (M1).**
```
 M1  Khách đến và đi · KS Demo                                            [Xuất] [In]
 ( Khách đến | Khách đi )
 Khách sạn [KS Demo v]  Ngày [14/11/2026]  Trạng thái [Chưa đến, Đã nhận… v]  Loại phòng [Tất cả v]
 Tìm [.........]  [ ] Gom theo đơn            [Xem] (↺)
 Số liệu lúc 21/11/2026 08:30 · Ngày hệ thống 14/11/2026
 [Dự kiến 7] [Đã nhận phòng 3] [Chưa đến 3] [Không đến 1]
 STT Mã đặt phòng      Người đặt  Khách ở            Phòng    Lưu trú                 Trạng thái   Buồng phòng
  1  BK-2026-00050      Lê Hoa     Lê Hoa (1)         301      14/11 14:00 → 16/11 12:00 (Chưa đến)  Chờ khách cũ trả [Mở đơn]
     Đối tác: Công ty A                                         2 đêm · Ngày
  2  BK-2026-00051      Trần Nam   dự kiến 3          Chưa xếp 14/11 14:00 → 15/11 12:00 (Chưa đến)  -            [Mở đơn]
 Tổng 32 dòng                                                              Trang 1/1  50 dòng
```

**Điểm cần dev quyết**
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-15-06-1 | Điểm chung của báo cáo MOD-15 — bộ lọc: hàng lọc trên cùng (một hàng, ô cỡ `sm`) gồm ô Khách sạn (chọn một, bắt buộc, kèm nhãn "Ngừng sử dụng"), các ô lọc của báo cáo, nút `Xem` (chính) và nút icon `Đặt lại bộ lọc`; báo cáo chỉ chạy khi bấm `Xem`, ô ngày sai báo ngay dưới ô | Tự chạy khi đổi ô lọc: ít thao tác hơn nhưng mỗi lần đổi chạy lại nhiều khung nhìn (tải nặng) và lệch SRS ("bấm Xem") |
| UI-15-06-2 | Điểm chung của báo cáo MOD-15 — Xuất: nút `Xuất` (viền, có chữ) ở đầu trang, khoá khi chưa chạy hoặc đang lỗi; máy chủ tạo `.xlsx` trong cùng yêu cầu và trình duyệt tải về (khoá nút, toast "Đang tạo tệp…"), không lưu tệp | Tạo tệp ở nền rồi báo khi xong: không chặn màn nhưng phải lưu tệp tạm, ngoài SRS (OQ-M15-021 chọn trần số dòng, không chạy nền) |
| UI-15-06-3 | Điểm chung của báo cáo MOD-15 — In: nút `In` (viền, có chữ) cạnh `Xuất`, mở bản xem trước in của trình duyệt từ một khuôn in riêng của báo cáo; khung FE chưa có tiền lệ trang in (chưa kiểm) | In ra tệp PDF do máy chủ dựng: giữ nguyên bố cục nhưng cần bộ dựng PDF; khung FE đã gỡ `report-viewer` vì CSP chặn khung nhúng |
| UI-15-06-4 | Điểm chung của báo cáo MOD-15 — trạng thái rỗng, lỗi, đang tải: lần đầu `g-skeleton` ở bảng (riêng dải ô số vẽ đủ ô rồi điền); tải lại giữ dữ liệu cũ kèm vạch tiến trình; rỗng "Không có dữ liệu trong khoảng đã chọn" kèm hàng tổng bằng 0; lỗi `g-error-state` "Lỗi tính báo cáo, vui lòng thử lại." kèm `Thử lại` và KHÔNG hiện số nào của lần chạy; chưa chọn khách sạn: "Chọn khách sạn để xem báo cáo" | Báo lỗi bằng toast rồi để màn trống: gọn hơn nhưng người dùng dễ bỏ sót và không có nút `Thử lại` |
| UI-15-06-5 | Điểm chung của báo cáo MOD-15 — bố cục: báo cáo là TRANG trong menu Báo cáo (không hộp thoại), đầu trang là tiêu đề + tên khách sạn + `Xuất`, `In`, rồi hàng lọc, rồi khối kết quả cuộn tự nhiên; giữ dòng "Số liệu lúc [giờ] · Ngày hệ thống [D]" vì SRS đòi (BR-M15-010 (c)), chỉ bỏ vế "không thời gian thực" mà khuôn FE cấm | Bỏ dòng "Số liệu lúc" cho khớp khuôn FE: trái SRS và người dùng không biết số lấy lúc nào |
| UI-15-06-6 | M1 là TRANG mượn khuôn «xuất sổ / thống kê» của `analytics-dashboard` (hàng «Sổ» `g-tabs segmented`, hàng lọc, `g-stat-tiles`, `readonly-table paging: true`); chưa kiểm template nào khớp hoàn toàn | `list` với `g-table-template`: có sẵn phân trang, sắp, cấu hình cột nhưng ô lọc là tham số báo cáo chứ không phải lọc cột, và khối tổng hợp, hai thẻ phải tự dựng thêm |
| UI-15-06-7 | Hai thẻ Khách đến và Khách đi là hai mục của `g-tabs segmented` cùng một trang (đúng SRS: "thẻ"), mỗi thẻ có miền Trạng thái riêng | Hai trang riêng trong menu: bộ lọc chung không giữ khi chuyển, lệch SRS |
| UI-15-06-8 | Gộp 15 cột của SRS xuống 8 cột hiện mặc định (Đối tác vào dòng phụ của Mã đặt phòng, Số khách vào dòng phụ của Khách ở, Loại phòng vào dòng phụ của Phòng, Ngày nhận, Ngày trả, Số đêm, Hình thức thuê vào một cột Lưu trú, Bill khác 0 vào dòng phụ của Số dư Folio); Xuất ra đủ từng cột riêng | Tách đủ 15 cột như SRS: cuộn ngang, khó đọc; hoặc ẩn bớt cột mặc định để người dùng bật trong cấu hình cột |
| UI-15-06-9 | Ô Tìm kiếm là một ô riêng ở hàng lọc (tham số của báo cáo, khớp nhiều cột và có hai nhánh VW-04 và VW-03), nút `Xem` mới chạy | Chuyển tìm kiếm vào tiêu đề cột theo luật L4 (mỗi cột Mã đặt phòng, Người đặt, Khách ở, Phòng một ô tìm): đúng khuôn danh sách nhưng bỏ ô từ khoá chung và quy tắc 2 ký tự, lệch SRS |
| UI-15-06-10 | Bật Gom theo đơn: bấm dòng đơn mở hộp M2 (`detail-dialog` `xl`) liệt kê phòng-đơn phân trang, vì khung FE chưa chuẩn hoá hàng mở rộng tại chỗ (`ui-layout-patterns`: Expandable row "chưa chuẩn hoá") | Hàng mở rộng ngay trong bảng như SRS ("dòng đơn mở rộng được"): tự dựng, chưa có mẫu, phân trang lồng trong bảng khó làm |
| UI-15-06-11 | Dòng cần xử lý tô nổi bằng nền nhạt + biểu tượng + chữ trạng thái (pill "Chưa đến", "Chờ trả phòng"), không dựa riêng màu; không tô cả hàng đỏ | Chỉ pill, không tô nền hàng: ít nổi, dễ bỏ sót dòng cần xử lý |
| UI-15-06-12 | KHÔNG có màn xem thông tin riêng (D11): bản ghi nhiều trường và chủ yếu để đọc, nhưng SRS đã có lối xem chi tiết là nút Mở đơn sang hộp thoại đơn của MOD-06 | Thêm hộp xem nhanh khách của dòng (đủ tên khách thay cho "và N khách khác"): ngoài SRS, thêm một mã hành động và một endpoint |

## Còn mở
- Giao diện: chờ dev duyệt (Q-70); chưa có nhãn `[dev duyệt …]`.
- OQ-M15-021 (SRS) — ba hằng số do người viết SRS đề xuất: trần Xuất 50,000 dòng, trần In 2,000 dòng, 60 giây cho một lần Xem hoặc Xuất (R-15-06-26, R-15-06-27, R-15-06-30); mặc định đang dùng: chọn trần số dòng, không chạy nền, không lưu tệp; đổi khi đo thực tế.
- OQ-M15-033 (SRS) — định nghĩa "khách của phòng-đơn tại Ngày" theo giờ vào và giờ rời riêng của khách, khách đã gỡ không tính, khách gỡ trong Ngày vẫn tính (R-15-06-15): mặc định đang dùng là định nghĩa của SRS, chờ quản lý khách sạn xác nhận.
- OQ-M15-059 (SRS) — phòng-đơn Booked của đơn tạm giữ đếm như Booked ở thẻ Khách đến (R-15-06-17), chưa có nhãn riêng: mặc định đang dùng là đếm như Booked; nếu cần tách thì thêm nhãn "Tạm giữ" đọc `IsHold` của VW-04.
- Ngoài `open:` nhưng ghi để theo dõi: OQ-M15-055 (Check-in lệch ngày nhận có đổi `CheckInTime` không: thẻ Khách đến lọc theo ngày của `CheckInTime`, chờ MOD-06 xác nhận); OQ-M15-043 không áp dụng (báo cáo không hiện ghi chú văn bản tự do).
- Tên quyền `Reporting/ArrivalDepartureIndex`, `Reporting/ArrivalDepartureExport`, `Reporting/ArrivalDeparturePrint` và chuỗi hành động nhật ký Xuất, In là [AI đề xuất], chốt ở GĐ 6.
- Tác nhân: tệp luồng ghi `QUAN_LY`, SRS ghi Lễ tân; không đổi hành vi ở luồng phẳng, ghi để khi bật phân quyền thì chốt lại (A-54).
