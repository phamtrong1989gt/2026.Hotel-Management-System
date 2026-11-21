---
id: F-05-01
name: Lịch phòng (kiểu A)
module: RoomBoard
module_no: 5
actor: LE_TAN — Lễ tân
trang_thai: de-xuat
ma: chua-sinh
sources: [16_NEW_BusinessFlow §2.9 §4, doc/modules/MOD-05_so-do-phong/04_F01_lich-phong-kieu-a.md, doc/modules/MOD-05_so-do-phong/01_quy-tac-chung.md, doc/modules/MOD-05_so-do-phong/05_du-lieu.md, doc/modules/MOD-05_so-do-phong/06_tich-hop.md, doc/modules/MOD-05_so-do-phong/08_diem-mo.md, doc/modules/MOD-05_so-do-phong/07_nghiem-thu_F01.md, A-09, A-10, A-45, A-59, A-67, A-70, Q-64, OQ-M05-001, OQ-M05-003, OQ-M05-004, OQ-M05-015, OQ-M05-023, OQ-M05-031, OQ-M05-032, BR-M05-001, BR-M05-004, BR-M05-005, BR-M05-012, BR-M05-013, BR-M05-018, BR-M05-019, BR-M05-021, BR-M05-022, BR-M05-024, BR-M05-025, BR-M05-029, BR-M05-076, BR-M05-077, BR-M05-103, BR-M05-106, DC-01, DC-02, DC-14, VW-01, VW-02, VW-03, VW-04, VW-07, VW-09, GAP-34, INV-05, INV-15, SM-04]
tables:
  - sql-table/Room.sql | chi-doc
  - sql-table/Zone.sql | chi-doc
  - sql-table/Floor.sql | chi-doc
  - sql-table/RoomType.sql | chi-doc
  - sql-table/RoomBlock.sql | chi-doc
  - sql-table/ReservationRoom.sql | chi-doc
  - sql-table/Reservation.sql | chi-doc
  - sql-table/Partner.sql | chi-doc
  - sql-table/TimeSystem.sql | chi-doc
enums: [EHousekeepingStatus, ERoomBlockType, EZoneType, EReservationRoomStatus, ERentalType]
open: [Q-64, OQ-M05-001, OQ-M05-003, OQ-M05-004, OQ-M05-015, OQ-M05-023, OQ-M05-031, OQ-M05-032]
---

# F-05-01 — Lịch phòng (kiểu A)

## Mục tiêu
Cho lễ tân (và GM, nhân viên buồng phòng) nhìn toàn bộ phòng của khách sạn đang mở theo trục ngày trong 7, 15 hoặc 31 ngày: phòng nào trống, đang ở, đã đặt, sắp trả hay hỏng, kèm bảy ô đếm kiêm bộ lọc, hàng công suất, khối phòng-đơn chưa gán phòng và các phòng nhóm theo khu rồi tầng (thu gọn được, chỉ tải nhóm đang mở để chạy được với khách sạn vài trăm phòng). Từ lưới, người dùng mở đơn, mở hộp cập nhật buồng phòng (F-05-03), mở form tạo đơn theo hạng phòng của MOD-06, hoặc bắt đầu tạo đơn kéo thả (F-05-04). Đây là màn **chỉ đọc**: ở chức năng này MOD-05 không ghi bảng nào.

Chức năng ở bảng "chức năng không đổi trạng thái" (§4 tệp luồng, luồng 9), tác nhân Lễ tân (`LE_TAN`; SRS còn cho GM và nhân viên buồng phòng xem), KHÔNG thuộc key nào. Các nhãn trống, đang ở, đã đặt, sắp trả, hỏng là quy tắc hiển thị ghép từ khoá phòng, trạng thái phòng-đơn và buồng phòng (SM-04), không phải mã trạng thái (A-45). Tạo đơn kéo thả là key K02 ở F-05-04 (luồng 1); cập nhật buồng phòng là K65 ở F-05-03 (luồng 9).

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO (quyền theo `Controller/Action` ở SSO, A-09; luồng phẳng D12).
- Khách sạn đang mở thuộc tập khách sạn được gán (INV-05) và không đổi trong chức năng (A-10, D13).
- Khách sạn đã có ngày hệ thống (`TimeSystem`, đọc qua VW-01 của MOD-11); chưa có thì màn chỉ hiện thông báo (R-05-01-3).
- Khách sạn có ít nhất một phòng đang Sử dụng thuộc khu vực loại Hotel; chưa có thì lưới không có hàng phòng (XF-01 bước 4).
- Đọc qua khung nhìn của module chủ: VW-02, VW-03, VW-04 (MOD-06), VW-07 (MOD-02), VW-09 (MOD-03), VW-01 (MOD-11). Bảng của các module này đã có tệp ở `sql-table/`; không có bảng của đợt sau mà chức năng này đụng.

## Luồng chính
**Mở và xem Lịch phòng** (M05-F01-VIEW; luồng LF-M05-01)
1. Người dùng mở Lịch phòng với khách sạn đang mở: hệ thống đọc ngày hệ thống D từ VW-01; chưa có thì hiện "Khách sạn chưa có ngày hệ thống" thay cho lưới và khoá mọi nút.
2. Máy chủ đọc phần của cả khách sạn (không theo nhóm): bảy ô đếm (VW-02 dạng theo khách sạn và khoảng ngày, VW-07, hiệu chỉnh phòng Hỏng và Booked thuê giờ bằng VW-03 và VW-02 theo danh sách phòng), hàng công suất (VW-02), khối Chưa gán phòng (VW-03 dạng đếm).
3. Hệ thống hiện theo giá trị mặc định: ngày đầu là D trừ 5 ngày, khoảng 31 ngày, mọi loại phòng, năm ô trạng thái nền bật và ô Bẩn tắt, màu Theo đoàn, hiển thị Đầy đủ, chỉ nhóm tầng đầu tiên mở; có phòng ngoài tập cho thuê còn đơn mở thì hiện thêm nhóm riêng của chúng.
4. Người dùng mở hoặc thu gọn một nhóm khu hoặc tầng: nhóm mở nạp 50 phòng đầu của nhóm (VW-07), phòng-đơn của chúng trong khoảng xem (VW-03, một lần gọi), phòng bị giữ ở đêm D (VW-02 theo danh sách phòng) và thông tin đơn (VW-04, VW-09); cuộn tới cuối nhóm nạp thêm 50 phòng. Nhóm thu gọn không tải dữ liệu phòng.
5. Người dùng gõ vào ô Tìm phòng rồi chọn một kết quả: hệ thống mở nhóm khu và tầng chứa phòng, nạp trang chứa phòng và cuộn tới hàng phòng.
6. Người dùng đổi hộp chọn, loại phòng, màu, kiểu hiển thị, khoảng xem, ngày đầu hoặc bấm Tìm kiếm: hệ thống nạp lại các nhóm đang mở và vẽ lại; bảy ô đếm và hàng công suất không đổi khi chỉ bật hoặc tắt hộp chọn.
7. Di chuột (hoặc đưa tiêu điểm) vào một thanh đơn: hiện tooltip tám mục.
8. Bấm một thanh đơn: mở hộp thoại sửa đơn của MOD-06; khi hộp đóng, Lịch nạp lại các nhóm đang mở.
9. Nhấp đúp tên phòng ở hàng phòng: mở hộp cập nhật trạng thái buồng phòng của F-05-03; khi hộp đóng, Lịch nạp lại.
10. Bấm Thêm mới: mở form tạo đơn theo hạng phòng của MOD-06; khi form đóng, Lịch nạp lại và mở hộp sửa đơn nếu form trả về đơn mới.
11. Kéo chọn hoặc bấm ô ngày trống ở hàng phòng (thêm phòng khác bằng Ctrl hoặc công tắc "Chọn nhiều phòng" ở màn cảm ứng): chuyển sang F-05-04.
12. Màn đang mở tự nạp lại các nhóm đang mở cùng các ô đếm và hàng công suất cách nhau tối đa 30 giây; đọc dữ liệu lỗi thì hiện "Không tải được sơ đồ phòng" (lần nạp tự động lỗi thì giữ nguyên dữ liệu đang hiện).

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-05-01-1 | Mọi truy vấn chỉ xử lý khách sạn đang mở: mang `HotelId` (DC-02); máy chủ từ chối truy vấn có `RoomId`, `ReservationRoomId` hay `ReservationId` thuộc khách sạn khác, kể cả gọi thẳng API; khách sạn đã chọn không đổi trong chức năng. | BR-M05-001, INV-05, DC-02, A-10, D13 |
| R-05-01-2 | Tập phòng hiển thị gồm `Room` có `Status` true, thuộc `Zone` có `Type` Hotel (0), cùng `HotelId`; phòng ngừng sử dụng và phòng thuộc khu vực Kitchen (1), SPA (2), Other (3) KHÔNG hiện và không vào ô đếm, trừ ngoại lệ có tên ở R-05-01-37. | BR-M05-002, XF-01 bước 4 |
| R-05-01-3 | Ngày hệ thống D đọc từ VW-01 (DC-01); mọi trạng thái hiển thị và ô đếm so với D theo ngày, không dùng ngày đồng hồ. Khách sạn chưa có ngày hệ thống thì hiện "Khách sạn chưa có ngày hệ thống" thay cho lưới và khoá mọi nút (kể cả Thêm mới và chọn ô tạo đơn). | BR-M05-003, DC-01, GAP-01, INV-04 |
| R-05-01-4 | Trạng thái hiển thị của phòng là kết quả tính khi truy vấn, KHÔNG lưu; thứ tự ưu tiên: khoá phòng hiệu lực (đọc VW-07) lấn lên trên, rồi trạng thái phòng-đơn (sắp trả, đang ở, đã đặt), rồi trạng thái buồng phòng. Dữ liệu MOD-05 lưu chỉ có ba cột `Room.HousekeepingStatus`, `HousekeepingNote`, `HousekeepingUpdatedAt` (do F-05-03 ghi). | BR-M05-004, SM-04, A-45 |
| R-05-01-5 | Hỏng (`OutOfOrders`): phòng có `RoomBlock` hiệu lực tại D, loại OutOfOrder (0) hoặc OutOfService (1). Hiệu lực đọc từ ba cột tính ra của VW-07 (`EffectiveFrom`, `EffectiveTo`, `IsOverdue`) theo khoảng nửa mở: hiệu lực tại ngày d khi `EffectiveFrom` không sau d và (`EffectiveTo` trống hoặc sau d). MOD-05 KHÔNG tự suy hiệu lực từ `StartDate`, `PlannedEndDate`, `ActualEndDate`. | BR-M05-005, BR-M05-103, GAP-34 |
| R-05-01-6 | Khoá chưa bắt đầu (`EffectiveFrom` lớn hơn D) không làm phòng Hỏng ở D và chỉ tô nền Hỏng từ ô ngày `EffectiveFrom` trở đi; khoá có hiệu lực rỗng (`EffectiveTo` không trống và không lớn hơn `EffectiveFrom`) không tô ô nào, không gây chỉ báo "Cần xếp lại" và không loại phòng khỏi danh sách chọn. Khoá có `IsOverdue` true (chưa đóng, ngày cuối dự kiến đã qua) vẫn là Hỏng. | BR-M05-103, BR-M05-005, BR-M05-032 |
| R-05-01-7 | Sắp trả (`DueOut`): phòng không Hỏng có phòng-đơn Checkin (3) với ngày trả không sau D; ưu tiên hơn Đang ở. Phòng-đơn thuê giờ ở Checkin có ngày trả bằng ngày nhận (thuê giờ trong ngày, sáng hay chiều) chỉ làm phòng Sắp trả ở ngày nhận, không làm Đang ở. | BR-M05-006, VW-02 (0.4.44) |
| R-05-01-8 | Đang ở (`Occupied`): phòng không Hỏng, không Sắp trả và có phòng-đơn Checkin với ngày trả sau D; phòng-đơn thuê giờ qua nửa đêm là Đang ở ở các đêm nó giữ và Sắp trả ở ngày trả. | BR-M05-007 |
| R-05-01-9 | Đã đặt (`Reserved`): phòng không Hỏng, không Sắp trả, không Đang ở và có phòng-đơn Booked (1) giữ đêm D theo VW-02, hoặc Booked `RentalType` giờ (1) có ngày nhận bằng D (kể cả khoảng giờ không giao đêm D, vd 09:00 đến 11:00); phòng chỉ có Booked với ngày nhận sau D KHÔNG là Đã đặt. Phòng-đơn của đơn tạm giữ vẫn là Booked nên phòng hiện Đã đặt; MOD-05 không đọc `IsHold`. | BR-M05-008, VW-02, OQ-M05-004 |
| R-05-01-10 | Trống (`Vacant`): phòng không Hỏng, không Sắp trả, không Đang ở, không Đã đặt; phòng chưa dọn vẫn là Trống, trạng thái buồng phòng chỉ đổi màu và nhãn. | BR-M05-009 |
| R-05-01-11 | Tổng là số phòng thuộc tập hiển thị sau lọc loại phòng và không Hỏng (mẫu số công suất); Trống là phần dư: Tổng trừ Đang ở trừ Đã đặt trừ Sắp trả, nên bốn ô cộng bằng Tổng và mỗi phòng chỉ tính một trạng thái. Ô Trống KHÔNG lấy từ `FreeRooms` của VW-02 (số phòng còn bán được, khác ô Trống của sơ đồ). | BR-M05-010, OQ-M05-033 (đã đóng), VW-02 (0.4.44) |
| R-05-01-12 | Bẩn là số phòng không Hỏng có `HousekeepingStatus` Dirty (0), tính chéo với các trạng thái trên (phòng đang ở hoặc sắp trả vẫn có thể Bẩn) nên KHÔNG nằm trong phép cộng của Tổng. | BR-M05-011 |
| R-05-01-13 | Ô phòng có chín trạng thái hiển thị theo thứ tự ưu tiên: Hỏng, Sắp trả, Đang ở, Đã đặt, Bẩn (Trống và Dirty), Đang dọn (Trống và Cleaning), Trống sạch (Trống và Clean), Đã kiểm (Trống và Inspected), Không làm phiền (Trống và DoNotDisturb). Phòng Sắp trả, Đang ở, Đã đặt hiện thêm huy hiệu `HousekeepingStatus` (kể cả DoNotDisturb); phòng Hỏng không hiện huy hiệu buồng phòng. | BR-M05-012, SM-04, EP-08, OQ-M05-023 |
| R-05-01-14 | MOD-05 KHÔNG tự tính khả dụng hay tồn phòng: số phòng giữ và số phòng cho thuê của hàng công suất lấy từ VW-02 dạng theo khách sạn và khoảng ngày, một lần cho cả khoảng xem, không gọi từng phòng; phòng bị giữ ở đêm D của các phòng trong một trang lấy từ VW-02 dạng theo danh sách phòng (tối đa 50 phòng một lần); phòng-đơn lấy từ VW-03; thông tin đơn lấy từ VW-04. | BR-M05-013, DC-01, DC-14 |
| R-05-01-15 | Chức năng CHỈ ĐỌC: không ghi bảng nào (kể cả ba cột `Housekeeping*` của `Room`), không phát sự kiện, không sinh nhật ký thao tác. Đổi buồng phòng là F-05-03 (K65), tạo đơn kéo thả là F-05-04 (K02), khoá phòng thuộc MOD-02, sửa, dời, huỷ, Check-in, Check-out đơn thuộc MOD-06; Lịch KHÔNG có nút Khoá hay Mở khoá. | BR-M05-014, BR-M05-016, BR-M05-042 |
| R-05-01-16 | KHÔNG hiển thị số giấy tờ của khách ở bất kỳ ô, tooltip hay hộp nào của Lịch; Lịch nhận diện đơn bằng mã đặt phòng, tên đối tác, tên đoàn và người đặt (`OrdererFullName`, `OrdererPhone` ở tooltip). Đây là phạm vi của màn hình, không phải quy tắc che. | BR-M05-015, BR-M05-029, D90, OQ-M05-032 |
| R-05-01-17 | Sơ đồ luôn đọc dữ liệu tại thời điểm truy vấn. Màn đang mở tự nạp lại các nhóm đang mở cùng bảy ô đếm và hàng công suất cách nhau tối đa 30 giây (hằng cố định giai đoạn 1, không cấu hình); nhóm thu gọn KHÔNG được nạp lại; nạp lại ngay sau mỗi thao tác của chính người dùng, khi mở một nhóm và khi bấm Tìm kiếm hoặc Làm mới. Đẩy tức thời là nâng cấp sau. | BR-M05-017, OQ-M05-001 |
| R-05-01-18 | Khoảng xem chỉ nhận 7, 15 hoặc 31 ngày (mặc định 31); ngày đầu mặc định D trừ 5 ngày, chuyển bằng điều khiển chuyển ngày (mỗi lần chuyển nạp lại các nhóm đang mở); ngày đầu PHẢI từ D trừ 366 đến D cộng 366, ngoài khoảng bị từ chối "Ngày đầu phải từ [D trừ 366] đến [D cộng 366]", điều khiển dừng ở cận và Lịch giữ ngày đầu cũ. Ngày giờ hiển thị theo giờ Việt Nam UTC+7. | BR-M05-018, D28, D31 |
| R-05-01-19 | Với các phòng của một trang thuộc nhóm tầng đang mở (tối đa 50), nạp mọi phòng-đơn có khoảng từ ngày nhận tới ngày trả giao với khoảng đang xem (kể cả đơn dài bắt đầu trước ngày đầu và kết thúc sau ngày cuối) bằng MỘT lần gọi VW-03 lọc theo danh sách tối đa 50 `RoomId`, trạng thái (Booked, Checkin, Checkout) và khoảng ngày giao. Đây là ngoại lệ có tên "khung nhìn có giới hạn cứng" của DC-14: máy chủ trả đủ trong một lần gọi, MOD-05 không tự đọc từng trang. | BR-M05-019, DC-14, VW-03 |
| R-05-01-20 | Thanh đơn chỉ vẽ phòng-đơn có `RoomId` ở Booked (1), Checkin (3), Checkout (4); phòng-đơn Cancel (2) và NoShow (0) KHÔNG hiện; thanh chạy từ ngày nhận tới ngày trả. | BR-M05-020, SM-01 |
| R-05-01-21 | Lưới nhóm theo `Zone` loại Hotel (sắp theo `Code`), trong khu theo `Floor` (sắp theo `Floor.Order` tăng dần), hàng phòng của tầng ngay dưới hàng nhóm tầng (sắp theo `Room.Order` rồi `Code`). Phía trên các nhóm là khối Chưa gán phòng: mỗi loại phòng trong bộ lọc một hàng (sắp `RoomType.Order` rồi `Code`), mỗi ô ngày hiện bằng chữ đỏ số phòng-đơn Booked thuê ngày chưa có `RoomId` thuộc loại đó, có ngày nhận không sau ngày đó và ngày trả sau ngày đó (một lần gọi VW-03 dạng đếm cho cả khoảng xem); 0 thì để trống. Hàng nhóm khu, nhóm tầng và khối Chưa gán phòng không có thanh đơn và không cho tạo đơn. | BR-M05-021, VW-03 |
| R-05-01-22 | Khối Chưa gán phòng hiện cả phòng-đơn thuê giờ chưa gán: mỗi ô ngày hiện thêm số phòng-đơn Booked `RentalType` giờ chưa có `RoomId` có ngày nhận bằng ngày đó, hậu tố "g" (vd "2 + 1g"; chỉ thuê giờ thì "1g"); đơn thuê giờ vắt qua nửa đêm chỉ đếm ở ngày nhận. Khối chỉ đếm: bấm hoặc kéo ở khối không mở hộp tạo đơn; muốn xếp phòng thì mở đơn từ danh sách đơn của MOD-06. | BR-M05-102, BR-M05-021, VW-03 |
| R-05-01-23 | Hàng công suất ở tiêu đề mỗi ngày d hiện "Giữ/Tổng" và phần trăm, lấy từ VW-02 một lần cho cả khoảng xem: Giữ(d) là tổng `HeldRooms` của các loại phòng đã chọn (đêm d, gồm Booked và Checkin, thuê ngày hoặc giờ, có hoặc chưa có `RoomId`); Tổng(d) là tổng `TotalRooms` (phòng cho thuê của khu Hotel, không tính phòng ngừng sử dụng và phòng có khoá hiệu lực giao đêm d); phần trăm bằng Giữ chia Tổng nhân 100, làm tròn một chữ số thập phân, có thể vượt 100. Tổng bằng 0 thì hiện "0/0" và "-"; ngày d nhỏ hơn D hiện "-". `HeldRooms` gồm cả chỗ giữ của phòng ngoài tập cho thuê; MOD-05 lấy nguyên văn, không tự trừ. | BR-M05-022, VW-02 (0.4.44), INV-15, OQ-M05-003 |
| R-05-01-24 | Hàng công suất và khối Chưa gán phòng chỉ phụ thuộc bộ lọc Loại phòng; hộp chọn của sáu ô đếm không làm đổi hai phần này. | BR-M05-023 |
| R-05-01-25 | Bảy ô đếm (Trống, Đang ở, Đã đặt, Hỏng, Sắp trả, Bẩn, Tổng) tính ở máy chủ trên mọi phòng thuộc tập hiển thị của khách sạn sau bộ lọc Loại phòng, KHÔNG phụ thuộc phần đã nạp, nhóm đang mở hay hộp chọn: một lần gọi VW-02 dạng theo khách sạn và khoảng ngày tại D (`InHouseRooms` là Đang ở, `DueOutRooms` là Sắp trả, `BookedExclDueOutRooms` là Đã đặt), Hỏng và Bẩn từ VW-07, hiệu chỉnh phòng Hỏng (chỉ trừ ở bộ đếm đã đếm phòng đó) và phòng Booked thuê giờ ngày nhận bằng D chưa nằm trong bộ đếm; Trống là phần dư. Số lần gọi là hằng số cộng số trang của tập cần xét lại (mỗi 50 phòng thêm một lần VW-02 và một lần VW-03), không gọi từng phòng; khách sạn 300 phòng nạp xong trong 3 giây. Ô Tổng không có hộp chọn. | BR-M05-024, VW-02 (0.4.40, 0.4.44), D89, OQ-M05-015, OQ-M05-031 |
| R-05-01-26 | Hộp chọn áp ở máy chủ khi nạp từng nhóm: lấy hợp các phòng thuộc ô nền đang bật (Trống, Đang ở, Đã đặt, Hỏng, Sắp trả); ô Bẩn đang bật thì chỉ giữ thêm các phòng Bẩn. Mặc định năm ô nền bật, Bẩn tắt; tắt cả năm ô nền thì lưới không có hàng phòng nào; hàng phòng bị lọc mất thì thanh đơn của phòng đó cũng không hiện. Cách đọc "chỉ giữ thêm" của ô Bẩn là lấy giao với phần hợp đó (cùng cách ghép ba nhóm của Bảng phòng) [AI đề xuất]. | BR-M05-025, BR-M05-011 |
| R-05-01-27 | Bộ lọc Loại phòng chọn nhiều, gồm loại phòng đang Sử dụng của khách sạn; không chọn loại nào được hiểu là mọi loại; có liên kết Chọn tất cả và Bỏ tất cả. | BR-M05-026 |
| R-05-01-28 | Màu Theo đoàn (0, mặc định): thanh đơn dùng `Reservation.ColorVisitors` (mã `#RRGGBB`, 7 ký tự; trống hoặc sai dạng thì dùng màu đen và không báo lỗi). Màu Theo trạng thái (1): Booked xanh lá, Checkin xanh dương, Checkout tím. `ColorVisitors` chỉ là màu hiển thị, không phải dữ liệu nghiệp vụ. | BR-M05-027, BR-M05-110 |
| R-05-01-29 | Hiển thị Đầy đủ (0, mặc định): thanh vẽ từ ngày giờ nhận tới ngày giờ trả; Theo ngày (1): từ ngày nhận tới ngày trả, bỏ giờ. Phòng-đơn có ngày nhận bằng ngày trả (thuê giờ trong ngày, nhận biết bằng hai ngày bằng nhau, không phụ thuộc `RentalType`) KHÔNG bị ẩn và không vẽ độ dài 0: thanh vẽ đúng MỘT ô ngày của ngày nhận, viền đứt, hậu tố "g" ở nhãn khi thuê giờ; ở Đầy đủ vẽ theo giờ trong ô và rộng tối thiểu một phần tư ô để bấm được. Thuê giờ qua nửa đêm vẽ từ ngày nhận tới ngày trả như thường. | BR-M05-028 |
| R-05-01-30 | Tooltip của thanh đơn hiện đúng tám mục: Mã đặt phòng (`BookingReference`); Phòng (`Room.Code`); Mã Online (`OnlineCode`); Tên đoàn (`BookingName`); Người đặt (`OrdererFullName`) kèm Số phone (`OrdererPhone`); Nguồn khách hàng (tên đối tác); Ngày đến (`CheckInTime`); Ngày đi (`CheckOutTime`), ngày giờ dạng dd/MM/yyyy HH:mm; giá trị trống hiện "---". | BR-M05-029, VW-04, OQ-M05-006 (đã đóng) |
| R-05-01-31 | Bấm thanh đơn ở mọi trạng thái hiển thị mở hộp thoại sửa đơn của MOD-06 cho đơn đó và chọn sẵn phòng-đơn được bấm; khi hộp đóng, Lịch nạp lại các nhóm đang mở. Thanh đơn chỉ có ở hàng phòng. Lịch KHÔNG cho kéo dời, đổi kích thước hay xoá thanh đơn (đổi ngày và thêm phòng thuộc XF-21, đổi phòng thuộc XF-09, đều của MOD-06). | BR-M05-030, BR-M05-031, XF-21, XF-09 |
| R-05-01-32 | Ô ngày d của phòng có khoá hiệu lực tại d hiện nền Hỏng và KHÔNG cho bấm hay kéo để tạo đơn; khoá có `IsOverdue` true hiện thêm nhãn "Quá hạn dự kiến" ở ô tên phòng. Thanh đơn của phòng-đơn đã có từ trước vẫn hiện; MOD-05 không sửa phòng-đơn đó. | BR-M05-032, GAP-34, INV-15 |
| R-05-01-33 | Chỉ báo "Cần xếp lại" hiện trên thanh đơn của phòng-đơn Booked có `RoomId` khi khoảng [ngày nhận, ngày trả) giao khoảng hiệu lực nửa mở của một khoá của phòng đó (`EffectiveFrom` nhỏ hơn ngày trả và (`EffectiveTo` trống hoặc lớn hơn ngày nhận)); phòng-đơn Checkin và Checkout không mang chỉ báo; xếp lại phòng do MOD-06 làm. | BR-M05-078, BR-M05-103, GAP-34 |
| R-05-01-34 | Phòng còn phòng-đơn Checkin mà khoá bắt đầu từ ngày trả của phòng-đơn trở đi: từ ngày khoá bắt đầu phòng hiển thị Hỏng (chỉ tính vào ô Hỏng, không vào Sắp trả hay Đang ở); ô tên phòng hiện thêm chỉ báo "Còn khách, trả [ngày trả]" lấy từ VW-03; thanh đơn Checkin vẫn hiện và không mang "Cần xếp lại". | BR-M05-096, GATE-08 |
| R-05-01-35 | Ô tên phòng ở hàng phòng hiện mã phòng, chấm màu theo trạng thái hiển thị tại D, biểu tượng Bẩn khi phòng không Hỏng và `HousekeepingStatus` là Dirty; nhấp đúp mở hộp cập nhật buồng phòng của F-05-03 (quyền kiểm ở F-05-03). Hàng nhóm khu, nhóm tầng và khối Chưa gán phòng không có chấm màu và không nhấp đúp. Tiêu đề cột ngày hiện thứ và dd/MM; thứ Bảy và Chủ nhật tô màu khác. | BR-M05-033, M05-F03-VIEW |
| R-05-01-36 | Nút Thêm mới (hiện khi khách sạn có ngày hệ thống) mở form tạo đơn theo hạng phòng của MOD-06 (XF-02); form đó và hộp thoại của F-05-04 là hai form riêng, không dùng chung; khi form đóng, Lịch nạp lại và mở hộp sửa đơn nếu form trả về đơn mới. | BR-M05-034, M05-F01-OPEN_CREATE_FORM, XF-02 |
| R-05-01-37 | Phòng ngoài tập cho thuê còn đơn mở: phòng không thuộc tập hiển thị (ngừng sử dụng, hoặc thuộc khu Kitchen, SPA, Other) mà còn ít nhất một phòng-đơn Booked hoặc Checkin hiện ở nhóm riêng "Phòng ngoài tập cho thuê còn đơn mở" đặt sau các nhóm khu, mở sẵn, sắp theo `Room.Code`, mang chỉ báo "Phòng đã ngừng sử dụng, cần xếp lại" hoặc "Phòng thuộc khu vực không cho thuê, cần xếp lại"; chỉ để xem và mở đơn (không kéo thả tạo đơn, không cập nhật buồng phòng); không vào bảy ô đếm và ô Tổng; một dòng chú thích hiện "Phòng ngoài tập cho thuê còn đơn mở: [n]" (n tính ở máy chủ); bộ lọc Loại phòng và ô Tìm phòng áp cho nhóm, hộp chọn thì không; phòng ngoài tập không còn phòng-đơn Booked hoặc Checkin vẫn ẩn. | BR-M05-106, NA-25, GATE-08, OQ-M05-034 (đã đóng), OQ-M05-035 (đã đóng) |
| R-05-01-38 | Lịch nhóm phòng theo khu rồi tầng, thu gọn hoặc mở được; tiêu đề nhóm hiện tên nhóm và số phòng thuộc tập hiển thị sau lọc loại phòng. Khi mở màn hình chỉ nhóm tầng đầu tiên mở, các nhóm còn lại thu gọn; trạng thái mở hoặc thu gọn nhớ trong phiên làm việc. Chỉ nạp phòng và phòng-đơn của nhóm tầng đang mở, mỗi lần tối đa 50 phòng theo `Room.Order` rồi `Code` (DC-14); cuộn tới cuối nhóm thì nạp thêm 50 phòng tới hết; bảy ô đếm, hàng công suất và khối Chưa gán phòng không thuộc nhóm nào nên luôn nạp cho cả khách sạn. | BR-M05-076, DC-14, D31 |
| R-05-01-39 | Ô Tìm phòng nhận một phần mã phòng; sau khi người dùng ngừng gõ 0,5 giây máy chủ tìm trong tập hiển thị của cả khách sạn (không chỉ phần đã nạp) qua VW-07, trả danh sách phân trang theo DC-14 sắp theo `Zone.Code`, `Floor.Order`, `Room.Order`; chọn một kết quả thì mở nhóm khu và nhóm tầng chứa phòng, nạp trang chứa phòng, cuộn tới hàng phòng và làm nổi hàng đó; không có phòng khớp thì hiện "Không có phòng khớp" và không mở nhóm nào. | BR-M05-077, DC-14 |
| R-05-01-40 | Đọc dữ liệu lỗi thì hiện "Không tải được sơ đồ phòng" và KHÔNG hiện số liệu sai; lần nạp tự động bị lỗi thì giữ nguyên dữ liệu đang hiện. | LF-M05-01 bước 11, BR-M05-017 |
| R-05-01-41 | MOD-05 KHÔNG là bên nhận EV-02, EV-03, EV-09, EV-11, EV-20, EV-21, EV-25 và EV-28: Lịch làm mới bằng đọc VW-02, VW-03, VW-07 ở lần nạp kế tiếp, nên bỏ sót một sự kiện chỉ làm hiển thị chậm, không làm sai dữ liệu; phòng-đơn về Booked sau hoàn tác Check-in, Huỷ hoặc NoShow hiện lại là Đã đặt ở lần nạp đó. | BR-M05-093, BR-M05-074, LF-M05-07 |
| R-05-01-42 | Tên đối tác ở tooltip lấy từ VW-04 và VW-09 kèm `HotelId` của khách sạn đang chọn: chỉ đối tác của khách sạn đó (D75), chỉ nhóm (a) của VW-09, KHÔNG đọc cột nào của `Customer`. | BR-M05-104, BR-M05-029, D75 |
| R-05-01-43 | Kéo chọn hoặc bấm ô ngày trống ở hàng phòng (giữ Ctrl, hoặc bật công tắc "Chọn nhiều phòng" ở màn cảm ứng, rồi bấm ô cùng khoảng ngày ở hàng phòng khác) chuyển sang F-05-04 (K02). Việc kiểm điều kiện từng ô (ô thuộc hàng phòng, ngày nhận không nhỏ hơn D, không khoá, chưa bị giữ) và hộp tạo đơn thuộc F-05-04; ô thuộc hàng nhóm khu, nhóm tầng hay khối Chưa gán phòng không phản ứng. | BR-M05-058, BR-M05-094, M05-F04-SELECT_RANGE |
| R-05-01-44 | Lịch phòng thuộc bảng chức năng không đổi trạng thái (§4 tệp luồng): không phải key, không có hành động nhật ký quy trình; ba mã `M05-F01-VIEW`, `M05-F01-OPEN_RESERVATION`, `M05-F01-OPEN_CREATE_FORM` chỉ là cột truy vết, không dùng làm tên quyền. | 16_NEW_BusinessFlow §4, A-45, A-09 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất] (mã `ERR-*` theo hợp đồng). Thông điệp theo SRS; câu không có ở SRS đánh dấu [AI đề xuất].

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Khách sạn chưa có ngày hệ thống | DAY_NOT_SET | "Khách sạn chưa có ngày hệ thống" thay cho lưới; khoá mọi nút |
| Ngày đầu ngoài khoảng từ D trừ 366 đến D cộng 366 | DATE_OUT_OF_RANGE | "Ngày đầu phải từ [D trừ 366] đến [D cộng 366]"; không nạp; giữ ngày đầu cũ |
| Khoảng xem khác 7, 15, 31 (gọi thẳng API) | RANGE_INVALID | Từ chối, không nạp [AI đề xuất tên mã] |
| Truy vấn mang `RoomId`, `ReservationRoomId` hoặc `ReservationId` của khách sạn khác | HOTEL_MISMATCH | Từ chối ở máy chủ, không trả dữ liệu [AI đề xuất tên mã] |
| Đọc dữ liệu lỗi hoặc quá thời gian | LOAD_FAILED | "Không tải được sơ đồ phòng"; không hiện số sai; nút Thử lại; lần nạp tự động lỗi thì giữ dữ liệu cũ |
| Gõ Tìm phòng không có phòng khớp | NO_MATCH | "Không có phòng khớp"; không mở nhóm nào |
| Tắt cả năm ô nền, hoặc không phòng nào thoả bộ lọc | (không là lỗi) | Lưới không có hàng phòng; hiện câu rỗng kèm nút Xóa lọc |
| Nhấp đúp tên phòng mà phòng không còn hoặc đã ngừng sử dụng | NOT_FOUND | "Dữ liệu không tồn tại" (xử lý ở F-05-03) |
| Hộp sửa đơn hoặc form tạo đơn của MOD-06 báo lỗi | (của MOD-06) | Hiện ở hộp của MOD-06; Lịch chỉ nạp lại khi hộp đóng |

## Phạm vi dữ liệu & quyền
- Lễ tân, GM và nhân viên buồng phòng thấy mọi phòng và phòng-đơn của khách sạn đang mở; không thấy dữ liệu khách sạn khác (A-10, INV-05). Giai đoạn 1 luồng phẳng (D12): vai trò quản trị có mọi quyền.
- Quyền theo `Controller/Action` ở SSO (A-09). Màn xem Lịch là thao tác chỉ xem, không phải key (tên `RoomPlan/Index` [AI đề xuất]). Quyền của các thao tác mở từ Lịch kiểm ở chức năng đích: nhấp đúp tên phòng theo F-05-03 (`M05-F03-VIEW`, `M05-F03-EDIT`; K65 `Housekeeping/Update`), kéo chọn ô theo F-05-04 (`M05-F04-SELECT_RANGE`; K02 `RoomPlan/CreateReservation`), hộp sửa đơn và form tạo đơn theo hạng phòng theo MOD-06.
- Tooltip hiện họ tên và điện thoại của người đặt (`OrdererFullName`, `OrdererPhone`) nhưng KHÔNG hiện số giấy tờ của khách (R-05-01-16).

## Tác động bảng
Chức năng chỉ đọc; các khung nhìn VW-01, VW-02, VW-03, VW-04, VW-07, VW-09 đọc từ các bảng dưới đây.

| Bảng | Thao tác | Cột |
|---|---|---|
| `Room` | SELECT | `Id`, `HotelId`, `ZoneId`, `FloorId`, `RoomTypeId`, `Code`, `Order`, `Status`, `HousekeepingStatus` (lọc `HotelId`; tìm theo `Code`) |
| `Zone` | SELECT | `Id`, `Code`, `Name`, `Type` (lọc `HotelId`; nhóm khu, tập hiển thị) |
| `Floor` | SELECT | `Id`, `ZoneId`, `Name`, `Order` (nhóm tầng) |
| `RoomType` | SELECT | `Id`, `Code`, `Name`, `Order`, `Status` (bộ lọc Loại phòng, hàng của khối Chưa gán phòng) |
| `RoomBlock` | SELECT | `RoomId`, `Type`, `Reason`; ba cột tính ra khi đọc, không lưu: `EffectiveFrom`, `EffectiveTo`, `IsOverdue` (hiệu lực, nhãn "Quá hạn dự kiến", chỉ báo "Cần xếp lại") |
| `ReservationRoom` | SELECT | `Id`, `ReservationId`, `RoomId`, `RoomTypeId`, `Status`, `RentalType`, `CheckInTime`, `CheckOutTime` (thanh đơn, khối Chưa gán phòng, bộ đếm và phòng bị giữ qua VW-02, VW-03) |
| `Reservation` | SELECT | `Id`, `BookingReference`, `PartnerId`, `OrdererFullName`, `OrdererPhone`, `BookingName`, `ColorVisitors`, `OnlineCode` (tooltip, màu thanh đơn, qua VW-04) |
| `Partner` | SELECT | `Id`, `Name` (tên đối tác ở tooltip, qua VW-09 kèm `HotelId`) |
| `TimeSystem` | SELECT | `Date` (ngày hệ thống D, qua VW-01) |

Không ghi bảng nào, không phát sự kiện, không ghi `adm.Log`. Không có bảng của đợt sau mà chức năng này đụng (MOD-05 không có bảng riêng, A-70).

## Giao diện
[AI đề xuất — chờ dev duyệt, Q-64] Căn cứ: (a) nhãn, nút, ô lọc và thông điệp lấy từ bảng Hành động và nút, Trường dữ liệu và quy tắc của SRS (`04_F01_lich-phong-kieu-a`, `01_quy-tac-chung`); (b) loại màn, cỡ hộp thoại, ô đếm, nút và thông báo lấy từ khung FE (`analytics-dashboard`, `confirm`, `form-dialog` trong `fe-ui-catalog.yaml`; `ux/kinds/analytics-dashboard.md`, `list.md`, `confirm.md`); (c) luồng và quy tắc lấy từ chính chức năng. **SRS chỉ mô tả bằng chữ (nút, ô, nhãn, thông điệp), không có mockup**, nên bố cục chi tiết là thiết kế mới của AI (D10).

**Khung FE chưa có kiểu lịch phòng, nhưng đã cài sẵn thư viện.** Đã đọc `fe-ui-catalog.yaml`, `ux/kinds` và `docs/ui-gap-report.md`: `screenKinds` và `blockKinds` không có lịch, lịch tài nguyên (hàng là phòng, cột là ngày, thanh trải nhiều ngày) hay lưới kéo chọn ô. Mục C2 "Calendar / Scheduler" của `ui-gap-report` ghi chưa có: thư viện `angular-calendar@0.32.2` (kèm `angular-draggable-droppable` và `angular-resizable-element`) đã cài và đã khai `CalendarModule.forRoot` ở cấu hình ứng dụng lõi, nhưng 0 tài liệu, 0 wrapper, 0 màn dùng; thư viện chỉ có chế độ xem tháng, tuần, ngày (sự kiện kéo và đổi cỡ được), KHÔNG có chế độ mỗi hàng một tài nguyên như phòng. Mục C1 "Kanban" ghi CDK DragDrop (`@angular/cdk` 22, gói `drag-drop` đã cài) sẵn để dựng nhưng chưa có mẫu. Trong `src/Core/FE/platform` và `modules` không tệp nào dùng `mwl-calendar`, `cdkDrag` hay `dragula`. `list` khai cột cố định lúc thiết kế và phân trang; `readonly-table` / `g-simple-table` là bảng chỉ xem, không chọn ô, không ô tuỳ biến tương tác (ngoại lệ phân trang và chọn dòng chỉ ở `analytics-dashboard`, không cho lưới nhiều thanh); `ct-date` chỉ chọn một ngày (date, month, year); `ct-tree-view` có kéo thả nhưng cho cây CRUD. `R-fe.19` ghi lô của `list` "KHÔNG drag-select" (D-03; phạm vi là lô chọn dòng của list, không phải lưới lịch, nhưng nghĩa là kéo chọn ô là việc chưa có tiền lệ). Vì vậy M1 dựng như một trang bespoke theo khuôn `analytics-dashboard` (cùng hướng với lưới ma trận ở F-04-01) cộng MỘT control lưới lịch phòng tự dựng bằng lưới CSS và sự kiện con trỏ (phần kéo có thể dựa CDK DragDrop): cần ngoại lệ có tên "lưới lịch tài nguyên theo ngày" và chưa kiểm qua gate; phương án thay thế ở UI-05-01-1 và UI-05-01-2. Mọi điểm "chưa kiểm" là chưa thử qua gate.

**Màn và luồng.** M1 Lịch phòng (trang riêng: dải bảy ô đếm, hàng lọc, chú giải màu, lưới lịch). Từ M1: bấm thanh đơn → M2 Hộp sửa đơn (MOD-06, ngoài chức năng); nhấp đúp tên phòng → M3 Hộp cập nhật buồng phòng (F-05-03); `Thêm mới` → M4 Form tạo đơn theo hạng phòng (MOD-06); kéo chọn hoặc bấm ô trống → M5 Hộp tạo đơn kéo thả (F-05-04). Di chuột vào thanh đơn hiện tooltip (không là màn). Không có màn xem riêng (D11): thanh đơn mở hộp sửa đơn của MOD-06 và tooltip đã đủ thông tin; không có nút `Lịch sử` (màn chỉ đọc, luật nút Lịch sử chỉ cho màn CRUD) và không có Xuất / Nhập Excel (điểm chung C3; SRS "không xuất file, không in").

**M1 — Lịch phòng.** Đầu trang `g-header`: tiêu đề "Lịch phòng · Ngày hệ thống [dd/MM/yyyy]", nút `Thêm mới` (chính), `Làm mới` (nút icon, `ariaLabel`), trợ giúp. *Dải bảy ô đếm* (`g-stat-tiles` + `card-stat`; vẽ đủ ô với "0" khi tải, không skeleton): Trống · Đang ở · Đã đặt · Hỏng · Sắp trả · Bẩn · Tổng, mỗi ô nêu số phòng và đơn vị "phòng"; sáu ô đầu bấm bật hoặc tắt (`role="button"`, `aria-pressed`; ô bật có viền và dấu tick, không chỉ dựa màu), mặc định năm ô nền bật và Bẩn tắt; ô Tổng không bấm được. *Hàng lọc* (MỘT hàng flex-wrap, ô cỡ `sm`, rộng theo nội dung): Ngày đầu* (ô ngày + nút ‹ ›), Khoảng xem* (nhóm nút phân đoạn 7 · 15 · 31, mặc định 31), Loại phòng (chọn nhiều, liên kết "Chọn tất cả" · "Bỏ tất cả"), Màu (nhóm nút: Theo đoàn · Theo trạng thái), Hiển thị (nhóm nút: Đầy đủ · Theo ngày), Tìm phòng (ô gõ có gợi ý, nút xoá), `Tìm kiếm` (chính; vòng xoay khi đang nạp), `Xóa lọc` (nút icon). *Chú giải* một hàng dưới hàng lọc: chín chấm trạng thái (kèm chữ) và ba màu thanh đơn khi chọn Theo trạng thái. *Lưới lịch* (một khối cuộn, cột Phòng dính trái, hàng tiêu đề dính trên): tiêu đề mỗi ngày hai dòng (thứ và dd/MM; thứ Bảy, Chủ nhật nền khác) và dòng công suất "Giữ/Tổng" kèm phần trăm (ngày trước D hiện "-"); khối "Chưa gán phòng" (mỗi loại phòng một hàng, ô ngày hiện số đỏ và hậu tố "g", 0 để trống); các nhóm "▾ [Khu] ([n] phòng)" rồi "▾ [Tầng] ([n] phòng)" thu gọn được (nút có `aria-expanded`), hàng phòng: ô tên phòng gồm chấm màu trạng thái, mã phòng, biểu tượng Bẩn và nhãn "Quá hạn dự kiến" hoặc "Còn khách, trả [dd/MM]"; ô ngày trống bấm hoặc kéo được, ô ngày có khoá hiện nền Hỏng (kèm gạch chéo hoặc icon, không chỉ màu) và không bấm được; thanh đơn là phần tử `button` rộng theo số ô ngày, nhãn tên đối tác hoặc tên đoàn, tooltip tám mục khi di chuột hoặc tiêu điểm, chỉ báo "Cần xếp lại" bằng biểu tượng cảnh báo; nhóm cuối "▾ Phòng ngoài tập cho thuê còn đơn mở ([n])" kèm chú thích. Trạng thái: lần đầu skeleton, tải lại có vạch tiến trình và giữ dữ liệu; mỗi nhóm có lớp phủ tải riêng khi mở; lỗi tải "Không tải được sơ đồ phòng" + nút `Thử lại`; rỗng do lọc "Không có phòng khớp bộ lọc" + `Xóa lọc`; chưa có ngày hệ thống: chỉ thông báo thay cho cả trang. Bàn phím: thanh đơn Tab tới được, Enter mở đơn; ô tên phòng Enter mở hộp cập nhật buồng phòng; chọn ô tạo đơn bằng hai lần bấm (UI-05-01-2). Chữ "Giữ/Tổng", số và ngày dùng chữ số cùng độ rộng (`tabular-nums`).

**M2 đến M5 (chỉ nêu cách mở).** M2 Hộp sửa đơn của MOD-06: mở chồng, chọn sẵn phòng-đơn đã bấm, đóng thì Lịch nạp lại. M3 Hộp cập nhật buồng phòng: thiết kế ở F-05-03, mở bằng nhấp đúp hoặc Enter ở ô tên phòng. M4 Form tạo đơn theo hạng phòng: thiết kế ở MOD-06; khi đóng và trả về đơn mới, mở M2 cho đơn đó. M5 Hộp tạo đơn kéo thả: thiết kế ở F-05-04; Lịch chỉ truyền danh sách phòng đã chọn và khoảng ngày chung.

**Hình phác (M1).**
```
 M1  Lịch phòng · Ngày hệ thống 21/11/2026                       [Thêm mới] [Làm mới] [?]
 [v]Trống 41  [v]Đang ở 30  [v]Đã đặt 12  [v]Hỏng 2  [v]Sắp trả 5  [ ]Bẩn 9    Tổng 90
 Ngày đầu [16/11/2026][‹][›]  Xem (7|15|31)  Loại phòng [Tất cả v]  Màu (Theo đoàn|Theo trạng thái)
 Hiển thị (Đầy đủ|Theo ngày)  Tìm phòng [____]  [Tìm kiếm] [x]
 Chú giải: ● Hỏng  ● Sắp trả  ● Đang ở  ● Đã đặt  ● Bẩn  ● Đang dọn  ● Trống sạch  ● Đã kiểm  ● Không làm phiền
 Phòng              | T2 16/11  | T3 17/11  | T4 18/11  | T5 19/11  | T6 20/11  | T7 21/11 | CN 22/11
 Giữ/Tổng  %        | 40/90 44% | 42/90 47% | 45/90 50% | 38/90 42% | 51/90 57% | 60/90 67%| 62/90 69%
 ▾ Chưa gán phòng
   Deluxe           |           | 2 + 1g    |           |           |           |          |
 ▾ Toà A (86 phòng)
  ▾ Tầng 2 (14 phòng)
   ● 201 [Bẩn]      | [═ BK-2026-00123 · Công ty ABC ═══════════] [═ BK-2026-00140 · Khách lẻ ═]
   ● 202 Quá hạn dự kiến | ░░░░░░░░░░░░░░ Hỏng ░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░░
   ● 203            |           | [═ BK-2026-00151 · Đoàn VN-2 ⚠ Cần xếp lại ═══════════════]
  ▸ Tầng 3 (14 phòng)
 ▾ Phòng ngoài tập cho thuê còn đơn mở (1)      Phòng ngoài tập cho thuê còn đơn mở: 1
   ● 901 Phòng đã ngừng sử dụng, cần xếp lại | [═ BK-2026-00099 ═══]
```

**Điểm cần dev quyết**
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-05-01-1 | M1 là trang bespoke theo khuôn `analytics-dashboard` (dải ô đếm, hàng lọc, khối lưới) cộng MỘT control "lưới lịch phòng" tự dựng bằng lưới CSS: cột Phòng dính trái, N cột ngày (7, 15 hoặc 31), thanh đơn là phần tử trải N ô, nhóm khu và tầng thu gọn có nạp từng nhóm. Cần ngoại lệ có tên "lưới lịch tài nguyên theo ngày" ở screens.yaml và gate (khai báo màn khai cột cố định, còn số cột ngày và nhóm chỉ biết lúc chạy; chưa kiểm khả thi) | (A) Dựng wrapper trên `angular-calendar` đã cài (có sẵn kéo và đổi cỡ sự kiện) hoặc thêm thư viện lịch tài nguyên: `angular-calendar` chỉ có chế độ tháng, tuần, ngày, không có hàng theo phòng nên phải ghép hoặc thêm thư viện; việc ở lõi FE (R-fe.27, phải hỏi dev). (B) Ma trận chỉ đọc `g-simple-table` ô là mã đơn rút gọn, không có thanh trải ngày: đúng khung nhưng mất hình thanh đơn và kéo chọn. (C) Chỉ danh sách phòng-đơn dạng `list` (VW-03) kèm nút Tạo đơn: mất sơ đồ phòng, trái mục đích của chức năng |
| UI-05-01-2 | Chọn ô để tạo đơn có HAI cách: kéo con trỏ qua các ô trống; và bấm ô đầu rồi bấm ô cuối (dùng cho cảm ứng và bàn phím, kèm phím Esc để bỏ chọn); thêm phòng khác bằng Ctrl hoặc công tắc "Chọn nhiều phòng". Bấm-bấm là lối chính, kéo là tiện ích (CDK DragDrop đã cài nhưng 0 màn dùng; R-fe.19 D-03 cấm drag-select cho lô của list) | Chỉ bấm-bấm (bỏ kéo): dễ qua gate và dùng được bàn phím, lệch chữ SRS "kéo chọn". Chỉ kéo (đúng chữ SRS): không dùng được bằng bàn phím và khó trên cảm ứng. Thay bằng nút "Tạo đơn" ở menu của hàng phòng mở thẳng hộp F-05-04 với ô ngày: không cần chọn ô nhưng thêm một lối vào |
| UI-05-01-3 | Bảy ô đếm là `g-stat-tiles` bấm được thay cho "hộp chọn" của SRS: sáu ô đầu bấm để bật hoặc tắt (`aria-pressed`, viền và dấu tick), ô Tổng không bấm | Hộp tick thật (`ct-checkbox`) nằm trong mỗi ô: đúng chữ SRS, ô to hơn. Dùng `g-status-chips` nhiều lựa chọn: có sẵn số đếm nhưng chip đếm lại theo lưới, mà SRS đòi số không đổi khi bật hoặc tắt (chưa kiểm) |
| UI-05-01-4 | Chín trạng thái và ba màu thanh đơn dùng bảng màu cục bộ (biến CSS đặt tên theo trạng thái) kèm chữ và biểu tượng, vì token nghĩa của khung (`success`, `error`, `warn`, `info`, `muted`, `primary`) chỉ có sáu màu mà BR-M05-039 đòi chín màu khác nhau (BR-M05-039 là của Bảng phòng; Lịch dùng cùng bảng cho chấm màu) | Chỉ sáu token, hai trạng thái dùng chung sắc nhưng khác biểu tượng và chữ: không phá khung nhưng trái "không trùng màu". Màu hex trực tiếp: bị gate chặn, không khuyến nghị |
| UI-05-01-5 | Hàng lọc riêng có nút `Tìm kiếm` và ô Tìm phòng gợi ý (gõ rồi chọn kết quả, "Zone – Tầng – Phòng"); màn không phải `list` nên không áp luật tìm ở tiêu đề cột (L4), cùng cách F-04-01 | Ô tìm nằm ở tiêu đề cột Phòng của lưới: tìm được trong cả khách sạn cần ngoại lệ vì lưới chỉ nạp nhóm đang mở. Tự chạy lại khi đổi ô lọc và bỏ nút Tìm kiếm: lệch chữ SRS |
| UI-05-01-6 | Nhóm khu và tầng là hàng tiêu đề thu gọn có `aria-expanded`, nhớ mở hoặc thu gọn trong phiên (bộ nhớ trình duyệt, bọc try và catch); chỉ nhóm tầng đầu tiên mở; mỗi nhóm có lớp phủ tải riêng | Mở sẵn mọi nhóm của khu đầu tiên: nhanh với khách sạn nhỏ nhưng trái SRS và hại hiệu năng khi hàng trăm phòng |
| UI-05-01-7 | Tự nạp lại mỗi 30 giây chỉ khi tab đang hiển thị (dừng khi tab ẩn, dọn khi rời màn), không bật polling dư | Nạp liên tục kể cả khi tab ẩn (đúng chữ SRS nhưng tốn máy chủ). Chỉ nạp khi bấm Làm mới: mất "thời gian thực" của báo cáo |
| UI-05-01-8 | Trên màn hình nhỏ (cảm ứng): lưới cuộn ngang, cột Phòng dính trái, hàng công suất dính trên, công tắc "Chọn nhiều phòng" hiện thay phím Ctrl; khung chưa có chuẩn cho màn nhỏ của loại màn này (chỉ có ba bố cục theo bề ngang của form dài), nên cỡ chữ và vùng bấm tối thiểu 44px chỉ là đề xuất [AI đề xuất] | Giới hạn Lịch ở máy tính để bàn, màn nhỏ dùng Bảng phòng (F-05-02): đơn giản, nhưng SRS có nêu công tắc cảm ứng ở Lịch |
| UI-05-01-9 | Không nút `Lịch sử` và không Xuất / Nhập Excel (màn chỉ đọc; điểm chung C3) | Thêm `Xuất Excel` lưới đang xem: ngoài SRS, cần endpoint `Export` |
| UI-05-01-10 | Không màn xem riêng (D11); tooltip tám mục và hộp sửa đơn của MOD-06 thay màn xem | Thêm hộp "Chi tiết phòng" như Bảng phòng: trùng F-05-02, ngoài SRS |

## Còn mở
- Giao diện: chờ dev duyệt (Q-64), gồm mười điểm ở bảng trên, đặc biệt UI-05-01-1 và UI-05-01-2 (khung FE chưa có lưới lịch phòng và chưa có kéo chọn).
- OQ-M05-001 (SRS, cơ chế thời gian thực): đang dùng tự nạp lại tối đa 30 giây khi màn hiển thị cộng nạp ngay sau thao tác; đẩy tức thời làm ở bản sau.
- OQ-M05-003 (SRS, phần trăm công suất): bản cũ tính phần trăm phòng còn trống, báo cáo Occupancy của M18 tính khác; đang dùng Giữ chia Tổng nhân 100 (tỷ lệ phòng bị giữ).
- OQ-M05-004 (SRS, trạng thái Đã đặt): đang dùng Đã đặt khi VW-02 báo phòng bị giữ ở đêm D (không chỉ ngày nhận bằng D như bản cũ).
- OQ-M05-015 (SRS, phạm vi ô đếm): đang dùng "sau bộ lọc Loại phòng, không phụ thuộc phần đã nạp, nhóm đang mở và hộp chọn".
- OQ-M05-023 (SRS, DoNotDisturb): đang dùng trạng thái hiển thị thứ chín "Không làm phiền" và huy hiệu cho phòng Sắp trả, Đang ở, Đã đặt.
- OQ-M05-031 (SRS, thời hạn nạp ô đếm): đang dùng 3 giây cho khách sạn 300 phòng; chỉnh khi có số đo thật.
- OQ-M05-032 (SRS, số giấy tờ): đang dùng "không hiện số giấy tờ ở sơ đồ phòng"; muốn hiện thì phải đổi hợp đồng để MOD-05 đọc nhóm (c) của VW-09.
- Cách đọc ô Bẩn ở Lịch: SRS viết "chỉ giữ thêm các phòng Bẩn"; đang dùng lấy giao với phần hợp của năm ô nền, cùng cách ghép của Bảng phòng (R-05-01-26) [AI đề xuất].
- Tên quyền xem `RoomPlan/Index` không có ở tệp luồng (§4 không có cột quyền) nên là [AI đề xuất]; tên module tạm `RoomBoard`, `/plan-modules` đổi lại nếu cần.
- Các khung nhìn VW-02, VW-03, VW-04, VW-07, VW-09 là hợp đồng của module chủ; tên cột công bố của chúng còn phụ thuộc GĐ 5 và GĐ 6, chức năng này chỉ nêu cột nghiệp vụ.
