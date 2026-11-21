---
id: F-05-02
name: Bảng phòng theo tầng (kiểu B)
module: RoomBoard
module_no: 5
actor: BUONG_PHONG — Buồng phòng
trang_thai: de-xuat
ma: chua-sinh
sources: [16_NEW_BusinessFlow §2.9 §4, doc/modules/MOD-05_so-do-phong/04_F02_bang-phong-theo-tang-kieu-b.md, doc/modules/MOD-05_so-do-phong/01_quy-tac-chung.md, doc/modules/MOD-05_so-do-phong/05_du-lieu.md, doc/modules/MOD-05_so-do-phong/06_tich-hop.md, doc/modules/MOD-05_so-do-phong/08_diem-mo.md, doc/modules/MOD-05_so-do-phong/07_nghiem-thu_F02.md, A-09, A-10, A-45, A-59, A-67, A-70, Q-64, OQ-M05-001, OQ-M05-004, OQ-M05-013, OQ-M05-015, OQ-M05-020, OQ-M05-023, OQ-M05-029, OQ-M05-031, OQ-M05-032, OQ-M05-040, BR-M05-001, BR-M05-004, BR-M05-005, BR-M05-012, BR-M05-035, BR-M05-037, BR-M05-040, BR-M05-079, BR-M05-080, BR-M05-081, BR-M05-082, BR-M05-083, BR-M05-097, BR-M05-098, BR-M05-099, BR-M05-103, BR-M05-106, BR-M05-111, DC-01, DC-02, DC-14, VW-01, VW-02, VW-03, VW-04, VW-07, VW-09, VW-10, VW-21, GATE-05, NA-35, GAP-34, INV-05, SM-04]
tables:
  - sql-table/Room.sql | chi-doc
  - sql-table/Zone.sql | chi-doc
  - sql-table/Floor.sql | chi-doc
  - sql-table/RoomType.sql | chi-doc
  - sql-table/RoomBlock.sql | chi-doc
  - sql-table/ReservationRoom.sql | chi-doc
  - sql-table/Reservation.sql | chi-doc
  - sql-table/ReservationRoomCustomer.sql | chi-doc
  - sql-table/Partner.sql | chi-doc
  - sql-table/RoomAdvancedNote.sql | chi-doc
  - sql-table/AdvancedNote.sql | chi-doc
  - sql-table/TimeSystem.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
enums: [EHousekeepingStatus, ERoomBlockType, EZoneType, EReservationRoomStatus, ERentalType]
open: [Q-64, OQ-M05-001, OQ-M05-004, OQ-M05-015, OQ-M05-020, OQ-M05-023, OQ-M05-029, OQ-M05-031, OQ-M05-032, OQ-M05-040]
---

# F-05-02 — Bảng phòng theo tầng (kiểu B)

## Mục tiêu
Cho nhân viên buồng phòng (cùng lễ tân, GM) thấy tình trạng từng phòng của khách sạn đang mở tại ngày hệ thống: mỗi phòng một ô, nhóm theo khu và tầng, tô màu theo chín trạng thái hiển thị, kèm mười hai ô đếm kiêm bộ lọc; nhóm khu và tầng thu gọn được và chỉ tải nhóm đang mở. Đây là báo cáo Bảng buồng phòng (báo cáo số 6 của M18, MOD-15 không lặp lại), thời gian thực dạng lưới. Từ ô phòng, người dùng xem chi tiết (đơn đang ở, khách trong phòng, khoá phòng), mở đơn, đổi trạng thái buồng phòng, chọn nhiều ô để đặt trạng thái cho cả lô và dùng chế độ gọn trên màn hình nhỏ; ba việc ghi này thuộc F-05-03 (K65). Chức năng còn là nơi MOD-05 trả kết quả kiểm NA-35 cho cổng GATE-05 của MOD-11 khi đóng ngày: phát hiện khoá phòng quá hạn dự kiến chưa ai đóng hay gia hạn, để công suất của ngày chốt không bị tính thiếu (chỉ cảnh báo, không chặn).

Chức năng ở bảng "chức năng không đổi trạng thái" (§4 tệp luồng, luồng 9), tác nhân Buồng phòng (`BUONG_PHONG`; SRS còn cho lễ tân và GM), KHÔNG thuộc key nào. Nhãn trống, đang ở, đã đặt, sắp trả, hỏng là quy tắc hiển thị, không là mã trạng thái (A-45, SM-04). Bảng phòng có thao tác ghi nên KHÔNG đổi khách sạn trong bộ lọc (khác báo cáo thông thường của MOD-15).

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO (quyền theo `Controller/Action` ở SSO, A-09; luồng phẳng D12).
- Khách sạn đang mở thuộc tập khách sạn được gán (INV-05) và không đổi trong chức năng (A-10, D13; OQ-M05-013 đã đóng).
- Khách sạn đã có ngày hệ thống (`TimeSystem`, VW-01 của MOD-11); chưa có thì chỉ hiện thông báo (R-05-02-3).
- Để trả kết quả NA-35: MOD-11 đang chạy cổng GATE-05 của Đóng ngày và gọi kiểm kèm `HotelId` và ngày D; NA-35 nằm trong danh sách kiểm bắt buộc của MOD-11 (NA-32) và KHÔNG chạy ở Rà soát dữ liệu (cột Rà soát của NA-35 là Không).
- Đọc qua khung nhìn của module chủ: VW-01 (MOD-11), VW-02, VW-03, VW-04, VW-21 (MOD-06), VW-07 (MOD-02), VW-09 (MOD-03), VW-10 (MOD-01). Bảng của các module này đã có tệp ở `sql-table/`; không có bảng của đợt sau mà chức năng này đụng.

## Luồng chính
**Xem Bảng phòng** (M05-F02-VIEW; luồng LF-M05-02)
1. Người dùng mở Bảng phòng: hệ thống đọc ngày hệ thống D từ VW-01; chưa có thì hiện "Khách sạn chưa có ngày hệ thống" và khoá mọi nút.
2. Máy chủ tính mười hai ô đếm cho cả khách sạn (sau bộ lọc khu vực, tầng, loại phòng) và đọc dữ liệu của các nhóm tầng đang mở: phòng (VW-07), phòng-đơn (VW-03), phòng bị giữ ở đêm D (VW-02 theo danh sách phòng), thông tin đơn (VW-04, VW-09), nhãn ghi chú nâng cao (VW-10).
3. Hệ thống hiện mười hai ô đếm, chú giải màu và lưới ô phòng nhóm theo khu và tầng (chỉ nhóm tầng đầu tiên mở); mặc định bật năm ô trạng thái nền, tắt mọi ô buồng phòng và ô Cần dọn gấp; có phòng ngoài tập cho thuê còn đơn mở thì hiện thêm nhóm riêng của chúng.
4. Người dùng mở hoặc thu gọn một nhóm (nhóm mở nạp 50 phòng, cuộn tới cuối nạp thêm 50), gõ Tìm phòng rồi chọn kết quả (tự mở nhóm chứa phòng và cuộn tới ô).
5. Người dùng bật hoặc tắt ô đếm, đổi Khu vực, Tầng, Loại phòng hoặc gõ Mã đặt phòng: hệ thống lọc lại lưới; ô đếm không đổi khi chỉ bật hoặc tắt ô lọc hay gõ mã đặt phòng.

**Xem chi tiết một phòng** (M05-F02-VIEW_ROOM)
1. Người dùng bấm một ô phòng: hệ thống mở bảng chi tiết gồm thông tin phòng, trạng thái buồng phòng và ghi chú, phòng-đơn quyết định trạng thái (hoặc cả hai phòng-đơn khi phòng vừa Sắp trả vừa có Booked đến cùng ngày), họ tên khách đang ở (một lần gọi VW-21) và khoá hiệu lực nếu có.
2. Nút `Đổi trạng thái buồng phòng` mở hộp của F-05-03 (một phòng); nút `Mở đơn` (mỗi phòng-đơn Booked hoặc Checkin một nút, M05-F02-OPEN_RESERVATION) mở hộp sửa đơn của MOD-06; khi hộp đóng, Bảng phòng nạp lại.

**Chọn nhiều phòng và chế độ gọn** (mở chức năng ghi của F-05-03)
1. Người dùng tick các ô phòng (hoặc bấm Chọn tất cả theo bộ lọc, lấy mọi phòng khớp bộ lọc của cả khách sạn): thanh thao tác cố định cuối màn hình hiện số phòng đã chọn; bấm Đặt trạng thái buồng phòng mở hộp lô của F-05-03.
2. Người dùng bật Chế độ gọn: lưới ô phòng thay bằng danh sách một cột các phòng của khu hoặc tầng đã chọn, mỗi hàng có năm nút đổi nhanh (F-05-03); chưa chọn khu hoặc tầng thì hiện "Chọn khu hoặc tầng".

**Trả kết quả kiểm NA-35 khi Đóng ngày** (hệ thống, không có màn; luồng LF-M05-11)
1. Người đóng ngày bấm Đóng ngày; MOD-11 chạy GATE-05 và gọi kiểm NA-35 của MOD-05, truyền `HotelId`, ngày D và ngữ cảnh của lệnh; `HotelId` khác khách sạn đang làm việc thì từ chối.
2. MOD-05 đọc VW-07 theo khách sạn MỘT lần (không gọi từng phòng): khoá loại OutOfOrder (0) chưa đóng có `IsOverdue` true của phòng thuộc tập hiển thị, kèm mã phòng, tầng, `Type`, `Reason`, `StartDate`, `PlannedEndDate`, `CreatedUser`, `CreatedDate`; chỉ đọc, không khoá, không ghi.
3. Không có khoá nào thoả điều kiện: trả đúng một dòng kết quả (NA-35, MOD-05, trạng thái Đạt, tổng 0, thời gian chạy tính bằng mili giây).
4. Có từ một khoá thoả điều kiện: trả dòng kết quả trạng thái Cảnh báo, tổng số vướng, tối đa 200 dòng chi tiết nhóm theo tầng, bảng đếm theo `ActorUser` (tối đa 20 người) và đường dẫn xem đầy đủ có phân trang; mỗi vướng mang mã `KHOA_PHONG_QUA_HAN`, `ActorUser`, `ActedAt`, `FixLink`.
5. MOD-11 gộp kết quả, đếm vướng vào `WarningCount`; người đóng ngày đọc và xác nhận; KHÔNG chặn đóng ngày. Kiểm trả lỗi, quá CF-12 giây hoặc quá CF-31 giây, hoặc không có dòng kết quả của cặp (NA-35, MOD-05): MOD-11 ghi vướng Chặn (`KIEM_TRA_LOI`, `QUA_THOI_GIAN`, `KIEM_TRA_KHONG_DANG_KY`); MOD-05 không ghi gì và không tự hạ mức.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-05-02-1 | Mọi truy vấn chỉ xử lý khách sạn đang mở: mang `HotelId` (DC-02); máy chủ từ chối truy vấn có `RoomId`, `ReservationRoomId` hay `ReservationId` thuộc khách sạn khác, kể cả gọi thẳng API. Bảng phòng có thao tác ghi nên KHÔNG có lựa chọn đổi khách sạn trong bộ lọc: muốn xem khách sạn khác thì thoát và vào lại. | BR-M05-001, INV-05, DC-02, D13, OQ-M05-013 (đã đóng) |
| R-05-02-2 | Tập phòng hiển thị gồm `Room` có `Status` true, thuộc `Zone` có `Type` Hotel (0), cùng `HotelId`; phòng ngừng sử dụng và phòng thuộc khu vực Kitchen (1), SPA (2), Other (3) KHÔNG hiện và không vào ô đếm, trừ ngoại lệ có tên ở R-05-02-32. | BR-M05-002, XF-01 bước 4 |
| R-05-02-3 | Ngày hệ thống D đọc từ VW-01 (DC-01); mọi trạng thái hiển thị và ô đếm so với D theo ngày, không dùng ngày đồng hồ. Khách sạn chưa có ngày hệ thống thì hiện "Khách sạn chưa có ngày hệ thống" thay cho lưới và khoá mọi nút ghi. | BR-M05-003, DC-01, GAP-01, INV-04 |
| R-05-02-4 | Trạng thái hiển thị của phòng là kết quả tính khi truy vấn, KHÔNG lưu; thứ tự ưu tiên: khoá phòng hiệu lực (đọc VW-07) lấn lên trên, rồi trạng thái phòng-đơn (sắp trả, đang ở, đã đặt), rồi trạng thái buồng phòng. Dữ liệu MOD-05 lưu chỉ có ba cột `Room.Housekeeping*` (do F-05-03 ghi). | BR-M05-004, SM-04, A-45 |
| R-05-02-5 | Hỏng: phòng có `RoomBlock` hiệu lực tại D, loại OutOfOrder (0) hoặc OutOfService (1); hiệu lực đọc từ ba cột tính ra của VW-07 (`EffectiveFrom`, `EffectiveTo`, `IsOverdue`) theo khoảng nửa mở, MOD-05 KHÔNG tự suy từ `StartDate`, `PlannedEndDate`, `ActualEndDate`. Khoá chưa bắt đầu (`EffectiveFrom` lớn hơn D) và khoá có hiệu lực rỗng không làm phòng Hỏng ở D. Khoá `IsOverdue` true vẫn là Hỏng và hiện nhãn "Quá hạn dự kiến". | BR-M05-005, BR-M05-103, GAP-34 |
| R-05-02-6 | Sắp trả: phòng không Hỏng có phòng-đơn Checkin (3) với ngày trả không sau D, ưu tiên hơn Đang ở (phòng của `DueOutRooms` không bị đếm vào `InHouseRooms`); phòng-đơn thuê giờ ở Checkin có ngày trả bằng ngày nhận chỉ làm phòng Sắp trả ở ngày nhận. Đang ở: phòng không Hỏng, không Sắp trả, có phòng-đơn Checkin với ngày trả sau D (thuê giờ qua nửa đêm là Đang ở các đêm nó giữ, Sắp trả ở ngày trả). | BR-M05-006, BR-M05-007, VW-02 (0.4.43, 0.4.44) |
| R-05-02-7 | Đã đặt: phòng không Hỏng, không Sắp trả, không Đang ở và có phòng-đơn Booked (1) giữ đêm D theo VW-02, hoặc Booked `RentalType` giờ (1) có ngày nhận bằng D (kể cả khoảng giờ không giao đêm D); phòng chỉ có Booked với ngày nhận sau D KHÔNG là Đã đặt. Đơn tạm giữ vẫn là Booked, MOD-05 không đọc `IsHold`. | BR-M05-008, VW-02, OQ-M05-004 |
| R-05-02-8 | Trống: phòng không Hỏng, không Sắp trả, không Đang ở, không Đã đặt; phòng chưa dọn vẫn là Trống, trạng thái buồng phòng chỉ đổi màu và nhãn. Tổng là số phòng thuộc tập hiển thị sau lọc và không Hỏng (mẫu số công suất); Trống là phần dư: Tổng trừ Đang ở trừ Đã đặt trừ Sắp trả, nên bốn ô cộng bằng Tổng; ô Trống KHÔNG lấy từ `FreeRooms` của VW-02. | BR-M05-009, BR-M05-010, OQ-M05-033 (đã đóng) |
| R-05-02-9 | Ô phòng có chín trạng thái hiển thị theo thứ tự ưu tiên: Hỏng, Sắp trả, Đang ở, Đã đặt, Bẩn (Trống và Dirty), Đang dọn (Trống và Cleaning), Trống sạch (Trống và Clean), Đã kiểm (Trống và Inspected), Không làm phiền (Trống và DoNotDisturb). Phòng Sắp trả, Đang ở, Đã đặt hiện thêm huy hiệu `HousekeepingStatus` (kể cả DoNotDisturb); phòng Hỏng không hiện huy hiệu buồng phòng. Bẩn là số phòng không Hỏng có Dirty, tính chéo nên không nằm trong phép cộng của Tổng. | BR-M05-011, BR-M05-012, EP-08, OQ-M05-023 |
| R-05-02-10 | MOD-05 KHÔNG tự tính khả dụng hay tồn phòng: số đếm lấy từ VW-02 dạng theo khách sạn và khoảng ngày (một lần, không gọi từng phòng); phòng bị giữ ở đêm D của các phòng một trang lấy từ VW-02 dạng theo danh sách phòng (tối đa 50 phòng một lần); phòng-đơn lấy từ VW-03; thông tin đơn lấy từ VW-04. | BR-M05-013, DC-14 |
| R-05-02-11 | Chức năng KHÔNG ghi bảng nào: việc ghi ba cột `HousekeepingStatus`, `HousekeepingNote`, `HousekeepingUpdatedAt` là của F-05-03; MOD-05 không ghi `Reservation`, `ReservationRoom`, `RoomBlock`, `RoomAdvancedNote` hay cột khác của `Room`; kiểm NA-35 cũng chỉ đọc. | BR-M05-014, BR-M05-099 |
| R-05-02-12 | KHÔNG hiển thị số giấy tờ của khách ở bất kỳ ô, bảng chi tiết hay kết quả kiểm nào; khách trong phòng chỉ hiện họ tên. Đây là phạm vi của màn hình, không phải quy tắc che. | BR-M05-015, D90, OQ-M05-032 |
| R-05-02-13 | Màn đang mở tự nạp lại các nhóm đang mở cùng mười hai ô đếm cách nhau tối đa 30 giây (hằng cố định giai đoạn 1, không cấu hình); nhóm thu gọn KHÔNG nạp lại; nạp lại ngay sau mỗi thao tác của chính người dùng, khi mở một nhóm và khi bấm Làm mới; lần nạp tự động lỗi thì giữ dữ liệu đang hiện. Đẩy tức thời là nâng cấp sau. | BR-M05-017, OQ-M05-001 |
| R-05-02-14 | Lưới nhóm theo `Zone` loại Hotel (sắp theo `Code`), trong khu theo `Floor` (sắp theo `Floor.Order` tăng dần), trong tầng mỗi phòng một ô sắp theo `Room.Order` rồi `Code`. Lọc theo Khu vực, Tầng, Loại phòng (chọn nhiều, rỗng là tất cả). Khi mở màn hình chỉ nhóm tầng đầu tiên mở, trạng thái mở hoặc thu gọn nhớ trong phiên; chỉ nhóm đang mở được nạp, mỗi lần tối đa 50 phòng, cuộn tới cuối thì nạp thêm 50 phòng (DC-14); tiêu đề nhóm hiện tên nhóm và số phòng. | BR-M05-035, DC-14 |
| R-05-02-15 | Ô Tìm phòng tìm theo mã phòng trong cả tập hiển thị của khách sạn (không chỉ phần đã nạp); chọn một kết quả thì tự mở nhóm khu và nhóm tầng chứa phòng rồi cuộn tới ô phòng; không có phòng khớp thì hiện "Không có phòng khớp" và không mở nhóm nào. | BR-M05-035, BR-M05-077, DC-14 |
| R-05-02-16 | Bảng phòng chỉ cho thấy tình trạng tại D, không có trục ngày; phòng chỉ có phòng-đơn Booked với ngày nhận sau D hiện là Trống. | BR-M05-036, BR-M05-008 |
| R-05-02-17 | Mười hai ô đếm: Trống, Đang ở, Đã đặt, Hỏng, Sắp trả, Tổng (định nghĩa ở R-05-02-5 đến R-05-02-8); năm ô buồng phòng Bẩn, Đang dọn, Sạch, Đã kiểm, Không làm phiền (mỗi ô là số phòng không Hỏng có `HousekeepingStatus` tương ứng Dirty 0, Cleaning 1, Clean 2, Inspected 3, DoNotDisturb 4); và ô Cần dọn gấp. Số đếm tính ở máy chủ trên mọi phòng thuộc tập hiển thị sau lọc khu vực, tầng, loại phòng và trước hộp chọn, KHÔNG phụ thuộc phần đã nạp hay nhóm đang mở: Đang ở, Sắp trả, Đã đặt lấy từ `InHouseRooms`, `DueOutRooms`, `BookedExclDueOutRooms` của VW-02 rồi hiệu chỉnh phòng Hỏng và phòng thuê giờ như BR-M05-024; Hỏng và năm ô buồng phòng lấy từ VW-07; khách sạn 300 phòng nạp xong trong 3 giây. Ô Tổng không có hộp chọn. | BR-M05-037, BR-M05-024, VW-02 (0.4.40, 0.4.44), OQ-M05-015, OQ-M05-031 |
| R-05-02-18 | Hộp chọn ghép: nhóm nền (Trống, Đang ở, Đã đặt, Hỏng, Sắp trả) lấy hợp, tắt cả năm ô thì không hiện phòng nào; nhóm buồng phòng (năm ô) lấy hợp, không bật ô nào thì không hạn chế; hộp Cần dọn gấp bật thì chỉ giữ phòng cần dọn gấp; ba nhóm lấy giao. Mặc định năm ô nền bật, năm ô buồng phòng và hộp Cần dọn gấp tắt. | BR-M05-037 |
| R-05-02-19 | Phòng thuộc nhóm Cần dọn gấp khi phòng không Hỏng, có phòng-đơn Booked với ngày nhận bằng D, và phòng ở trạng thái Sắp trả hoặc có `HousekeepingStatus` Dirty (0), để trưởng buồng phòng dọn trước giờ chuẩn nhận phòng. Ô đếm Cần dọn gấp tính ở máy chủ trên cả khách sạn từ giao của danh sách phòng có Booked ngày nhận bằng D (đối chiếu số với `ArrivalRooms` của VW-02) với danh sách phòng Sắp trả và phòng Dirty. | BR-M05-080 |
| R-05-02-20 | Ô phòng hiện: mã phòng; tên loại phòng; nhãn trạng thái hiển thị; với Sắp trả, Đang ở, Đã đặt hiện thêm tên đối tác và tên người đặt của phòng-đơn quyết định trạng thái cùng huy hiệu `HousekeepingStatus`; huy hiệu "Đến hôm nay"; biểu tượng ghi chú khi `HousekeepingNote` không trống; tên các nhãn Ghi chú nâng cao; với Hỏng hiện loại khoá, lý do và nhãn "Quá hạn dự kiến" khi `IsOverdue` true; chỉ báo "Cần xếp lại" khi phòng có phòng-đơn Booked giao khoảng hiệu lực của khoá. | BR-M05-038, BR-M05-084, BR-M05-078 |
| R-05-02-21 | Huy hiệu "Đến hôm nay" hiện trên ô phòng không Hỏng có phòng-đơn Booked với ngày nhận bằng D; theo R-05-02-6, R-05-02-7 phòng đó là Sắp trả hoặc Đã đặt nên huy hiệu xuất hiện trên ô Sắp trả và ô Đã đặt, không có trên ô Trống. | BR-M05-079, OQ-M05-020 |
| R-05-02-22 | Chú giải màu liệt kê đủ chín trạng thái hiển thị kèm tên; mỗi trạng thái một màu, hai trạng thái khác nhau không trùng màu. | BR-M05-039 |
| R-05-02-23 | Tên nhãn Ghi chú nâng cao hiện cho mọi nhãn gắn với phòng bất kể `AdvancedNote.Type` (trống, GuestFacing 0 hay InternalOnly 1): MOD-05 KHÔNG diễn giải `Type`, không ẩn nhãn theo `Type` và không coi `Type` trống là lỗi; tra nhãn theo `Id` qua VW-10 nên hiện cả nhãn đã Ngừng sử dụng còn gắn. | BR-M05-085, VW-10 |
| R-05-02-24 | Nhãn "Quá hạn dự kiến" hiện ở ô Hỏng và bảng chi tiết khi khoá hiệu lực có `IsOverdue` true; chỉ báo "Cần xếp lại" hiện ở ô phòng và ở dòng phòng-đơn của bảng chi tiết khi phòng-đơn Booked giao khoảng hiệu lực nửa mở của khoá; ô Hỏng còn phòng-đơn Checkin hiện thêm "Còn khách, trả [ngày trả]". Chỉ đọc: MOD-05 không đóng hay gia hạn khoá và không sửa phòng-đơn. | BR-M05-084, BR-M05-078, BR-M05-096 |
| R-05-02-25 | Bấm ô phòng mở bảng chi tiết gồm: (a) mã phòng, loại phòng, khu vực, tầng; (b) `HousekeepingStatus`, `HousekeepingNote` và dòng "Cập nhật lần cuối lúc [`HousekeepingUpdatedAt`]" khi cột có giá trị; (c) phòng-đơn quyết định trạng thái (hoặc cả hai phòng-đơn khi phòng vừa Sắp trả vừa có Booked đến cùng ngày): mã đặt phòng, đối tác, người đặt, trạng thái, `RentalType`, ngày đến, ngày đi, họ tên khách đang ở, chỉ báo "Cần xếp lại"; (d) khoá hiệu lực nếu có: loại, lý do, ngày bắt đầu, ngày dự kiến kết thúc (chỉ loại OutOfOrder), nhãn "Quá hạn dự kiến". | BR-M05-040, M05-F02-VIEW_ROOM |
| R-05-02-26 | Họ tên khách trong bảng chi tiết đọc từ VW-21: sau khi người dùng bấm ô phòng, MOD-05 gọi VW-21 MỘT lần lọc theo danh sách `ReservationRoomId` của bảng chi tiết (tối đa 100 mã; không gọi khi bảng không có phòng-đơn) kèm `HotelId`; chỉ hiện họ tên khách có `CheckOutTime` trống (đang ở); phòng-đơn chưa có khách hiện "Chưa có khách trong phòng"; VW-04 không dùng để lấy họ tên khách. | BR-M05-111, BR-M05-015, OQ-M05-040 |
| R-05-02-27 | Nút `Mở đơn` mở hộp thoại sửa đơn của MOD-06 cho phòng-đơn đã chọn; khi bảng chi tiết có hai phòng-đơn thì mỗi dòng có nút riêng; phòng không có phòng-đơn Booked hoặc Checkin thì không có nút. Khi hộp đóng, Bảng phòng nạp lại. | BR-M05-041, M05-F02-OPEN_RESERVATION |
| R-05-02-28 | Bảng chi tiết chỉ cho XEM khoá phòng: KHÔNG có nút Khoá hay Mở khoá (thuộc MOD-02, GATE-08); khoá trùng đơn tương lai chỉ cảnh báo mềm ở MOD-02. | BR-M05-042, GATE-08 |
| R-05-02-29 | Ô Mã đặt phòng nhận một phần `BookingReference` (từ 2 đến 20 ký tự, không phân biệt hoa thường; ít hơn 2 ký tự thì chưa lọc); sau khi ngừng gõ 0,5 giây gọi VW-04 lọc theo chuỗi chứa, rồi VW-03 lọc theo danh sách tối đa 100 `ReservationId` (phân trang DC-14) lấy các phòng-đơn Booked, Checkin hoặc Checkout; lưới chỉ hiện phòng của các đơn đó, vẫn nhóm theo khu và tầng. Khớp quá 100 đơn thì hiện "Có quá 100 đơn khớp, hãy nhập thêm ký tự" và chưa lọc; không đơn nào khớp thì hiện "Không có đơn khớp" và lưới không hiện phòng nào. Bộ lọc này chỉ thu hẹp lưới, KHÔNG làm đổi các ô đếm. | BR-M05-081, VW-03, VW-04, DC-14 |
| R-05-02-30 | Chọn nhiều ô: mỗi ô phòng có ô chọn; thanh thao tác cố định cuối màn hình hiện số phòng đã chọn, nút Chọn tất cả theo bộ lọc (lấy mọi phòng khớp bộ lọc và hộp chọn của cả khách sạn, không chỉ phần đã nạp), nút Bỏ chọn và nút Đặt trạng thái buồng phòng (mở hộp lô của F-05-03). Việc chọn không ghi dữ liệu; số phòng chọn không giới hạn, tập lớn hơn CF-10 phòng được máy chủ chia thành nhiều lô (theo F-05-03). | BR-M05-082, DC-13, DC-14, CF-10 |
| R-05-02-31 | Chế độ gọn thay lưới ô phòng bằng danh sách một cột các phòng của khu hoặc tầng đã chọn ở bộ lọc Khu vực và Tầng ("phòng của tôi"); chưa chọn khu hoặc tầng thì hiện "Chọn khu hoặc tầng" và chưa nạp phòng. Mỗi hàng gồm mã phòng, nhãn trạng thái hiển thị, huy hiệu buồng phòng, biểu tượng ghi chú, năm nút đổi nhanh (F-05-03) và ô chọn; nạp 50 phòng mỗi lần, cuộn tới cuối thì nạp thêm (DC-14); thanh thao tác hàng loạt dùng được ở chế độ này. Nút Chế độ gọn bật hoặc tắt; trên màn hình nhỏ giao diện NÊN mở sẵn. | BR-M05-083, DC-14, D27 |
| R-05-02-32 | Phòng ngoài tập cho thuê còn đơn mở: phòng không thuộc tập hiển thị (ngừng sử dụng, hoặc thuộc khu Kitchen, SPA, Other) mà còn ít nhất một phòng-đơn Booked hoặc Checkin hiện ở nhóm riêng "Phòng ngoài tập cho thuê còn đơn mở" đặt sau các nhóm khu, mở sẵn, sắp theo `Room.Code`, kèm chỉ báo "Phòng đã ngừng sử dụng, cần xếp lại" hoặc "Phòng thuộc khu vực không cho thuê, cần xếp lại"; chỉ để xem và mở đơn, không cập nhật buồng phòng; không vào mười hai ô đếm và ô Tổng; một dòng chú thích hiện "Phòng ngoài tập cho thuê còn đơn mở: [n]"; bộ lọc Loại phòng áp cho nhóm, hộp chọn và bộ lọc Khu vực, Tầng không áp; ô Tìm phòng tìm cả phòng của nhóm. | BR-M05-106, OQ-M05-034 (đã đóng), OQ-M05-035 (đã đóng) |
| R-05-02-33 | Quyền ghi của các nút mở từ Bảng phòng kiểm ở F-05-03, không ở đây: Đổi trạng thái buồng phòng theo `M05-F03-VIEW` và `M05-F03-EDIT`; Đặt trạng thái buồng phòng cho cả lô theo `M05-F03-EDIT_BULK`; năm nút đổi nhanh ở chế độ gọn theo `M05-F03-EDIT_QUICK`. Người dùng thiếu quyền ghi vẫn xem được Bảng phòng. | BR-M05-082, BR-M05-083, M05-F03-EDIT |
| R-05-02-34 | Kiểm NA-35 đăng ký vào cổng GATE-05 của MOD-11 theo EP-12 (MOD-11 là chủ cổng): mã kiểm NA-35, mã vướng `KHOA_PHONG_QUA_HAN`, mức Cảnh báo (KHÔNG chặn đóng ngày, không cần lý do). NA-35 nằm trong danh sách kiểm bắt buộc của MOD-11 (NA-32): MOD-05 PHẢI luôn trả đúng MỘT dòng kết quả, kể cả khi khách sạn không có khoá nào; thiếu dòng kết quả là vướng Chặn `KIEM_TRA_KHONG_DANG_KY` do MOD-11 ghi. | BR-M05-097, GATE-05, EP-12, NA-32 |
| R-05-02-35 | Điều kiện vướng của NA-35: phòng thuộc tập hiển thị (R-05-02-2) có khoá loại OutOfOrder (0) chưa đóng (`ActualEndDate` trống) mà VW-07 trả `IsOverdue` true, tức ngày cuối khoá dự kiến đã qua so với D đọc từ VW-01; khoá có `PlannedEndDate` bằng D chưa quá hạn; khoá OutOfService (1) không bao giờ vướng; khoá đã đóng (kể cả đóng muộn) không vướng. Chỉ khoá đang mở lúc chạy, không quét lịch sử nên dữ liệu cũ không bị quét lại (CR-09). | BR-M05-097, CR-09, CR-14 |
| R-05-02-36 | Kết quả NA-35: dòng kết quả (NA-35, MOD-05, trạng thái Đạt hoặc Cảnh báo, tổng số vướng, thời gian chạy tính bằng mili giây); mỗi vướng là một khoá quá hạn mang mã `KHOA_PHONG_QUA_HAN`, thông điệp "Còn [N] khoá phòng quá hạn dự kiến chưa đóng; công suất ngày [D] tính thiếu [N] phòng. Phòng [mã phòng], khoá từ [StartDate], dự kiến mở lại [PlannedEndDate], quá [k] ngày. Hãy đóng hoặc gia hạn khoá trước khi đóng ngày." (k là D trừ `PlannedEndDate`), `ActorUser` là `CreatedUser` của khoá (trống thì bảng kết quả hiện "Không xác định"), `ActedAt` là `CreatedDate` của khoá (giờ UTC+7), `FixLink`. | BR-M05-098, OQ-M05-028 (đã đóng) |
| R-05-02-37 | Kiểm viết dạng tập: một lần đọc VW-07 theo khách sạn, không lặp theo từng phòng; trả tổng số vướng không bị cắt, tối đa 200 dòng chi tiết nhóm theo tầng (mã phòng, tầng, `Type`, `Reason`, `StartDate`, `PlannedEndDate`, số ngày quá hạn, `ActorUser`, `ActedAt`), bảng đếm số vướng theo `ActorUser` (tối đa 20 người, không bị cắt ở 200 dòng) và đường dẫn xem đầy đủ có phân trang (DC-14) mở Bảng phòng với hộp chọn nền chỉ bật Hỏng, trong đó phòng vướng có nhãn "Quá hạn dự kiến". `FixLink` là danh sách khoá của phòng ở MOD-02 kèm mã phòng và mã khoá (MOD-05 không có nút đóng hay gia hạn khoá; MOD-11 chỉ hiển thị đường dẫn). | BR-M05-098, DC-14, OQ-M05-029 |
| R-05-02-38 | NA-35 chỉ đọc: KHÔNG ghi bảng nào, KHÔNG lấy khoá giao dịch, KHÔNG phát sự kiện, KHÔNG chặn đóng ngày (MOD-11 đếm vào `WarningCount`, ghi `CheckSummary` mức `W`); KHÔNG tự đóng hay gia hạn khoá. Kiểm trả lời trong CF-12 giây (mặc định 15) và nằm trong thời hạn tổng CF-31 giây (mặc định 60), cả hai đọc qua VW-07; kiểm lỗi hoặc quá hạn thì MOD-11 tính vướng Chặn `KIEM_TRA_LOI` hoặc `QUA_THOI_GIAN` và MOD-05 KHÔNG tự hạ mức hay trả kết quả giả. Kiểm nhận `HotelId` từ ngữ cảnh của chủ cổng, chỉ đọc khoá của phòng thuộc khách sạn đó; ngữ cảnh khác khách sạn đang làm việc bị từ chối. Không hiện số giấy tờ hay tên khách ở bất kỳ dòng nào. | BR-M05-099, BR-M05-001, BR-M05-015, CF-12, CF-31 |
| R-05-02-39 | Đọc dữ liệu lỗi thì hiện "Không tải được bảng phòng" và KHÔNG hiện số liệu sai. MOD-05 KHÔNG là bên nhận EV-02, EV-03, EV-09, EV-11, EV-20, EV-21, EV-25 và EV-28: Bảng phòng làm mới bằng đọc VW-02, VW-03, VW-07 ở lần nạp kế tiếp. | LF-M05-02 bước 11, BR-M05-093 |
| R-05-02-40 | Bảng phòng là báo cáo Bảng buồng phòng (báo cáo số 6 của M18): đếm phòng theo từng trạng thái dạng lưới, thời gian thực; MOD-15 không lặp lại báo cáo này mà đọc `HousekeepingStatus`, `HousekeepingUpdatedAt` qua VW-07 cho báo cáo khác. | BR-M05-037, 06_tich-hop (MOD-15) |
| R-05-02-41 | Bảng phòng thuộc bảng chức năng không đổi trạng thái (§4 tệp luồng): không phải key, không có hành động nhật ký quy trình; các mã `M05-F02-VIEW`, `M05-F02-VIEW_ROOM`, `M05-F02-OPEN_RESERVATION` chỉ là cột truy vết, không dùng làm tên quyền (A-09). Kiểm NA-35 chạy trong quyền Đóng ngày của MOD-11, không có mã hành động riêng (hợp đồng mục 12: không có hành động nhạy cảm mới). | 16_NEW_BusinessFlow §4, A-09, A-45 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất] (mã `ERR-*` theo hợp đồng). Thông điệp theo SRS; câu không có ở SRS đánh dấu [AI đề xuất].

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Khách sạn chưa có ngày hệ thống | NO_SYSTEM_DATE [AI đề xuất tên mã; đã đổi từ DAY_NOT_SET theo C1, Q-73] | "Khách sạn chưa có ngày hệ thống" thay cho lưới; khoá mọi nút ghi |
| Truy vấn mang `RoomId`, `ReservationRoomId` hoặc `ReservationId` của khách sạn khác | HOTEL_MISMATCH | Từ chối ở máy chủ, không trả dữ liệu [AI đề xuất tên mã] |
| Đọc dữ liệu lỗi hoặc quá thời gian | LOAD_FAILED | "Không tải được bảng phòng"; không hiện số sai; nút Thử lại; lần nạp tự động lỗi thì giữ dữ liệu cũ |
| Gõ Tìm phòng không có phòng khớp | NO_MATCH | "Không có phòng khớp"; không mở nhóm nào |
| Gõ Mã đặt phòng khớp quá 100 đơn | TOO_MANY_BOOKINGS | "Có quá 100 đơn khớp, hãy nhập thêm ký tự"; chưa lọc lưới |
| Gõ Mã đặt phòng không có đơn khớp | NO_BOOKING_MATCH | "Không có đơn khớp"; lưới không hiện phòng nào |
| Mã đặt phòng dưới 2 ký tự | (không là lỗi) | Chưa lọc |
| Chế độ gọn khi chưa chọn khu hoặc tầng | (không là lỗi) | "Chọn khu hoặc tầng"; chưa nạp phòng |
| Tắt cả năm ô nền, hoặc không phòng nào thoả bộ lọc | (không là lỗi) | Lưới không có hàng phòng; câu rỗng kèm nút Xóa lọc |
| Bấm ô phòng mà phòng không còn hoặc đã ngừng sử dụng | NOT_FOUND | "Dữ liệu không tồn tại"; nạp lại lưới |
| Gọi VW-21 với danh sách rỗng hoặc quá 100 mã | INPUT_INVALID | MOD-05 không gọi khi bảng chi tiết không có phòng-đơn; máy chủ từ chối lời gọi sai [AI đề xuất tên mã] |
| NA-35: có khoá quá hạn | KHOA_PHONG_QUA_HAN | Trả vướng mức Cảnh báo kèm thông điệp ở R-05-02-36; không chặn đóng ngày |
| NA-35: ngữ cảnh mang `HotelId` khác khách sạn đang làm việc | HOTEL_MISMATCH | Từ chối, không đọc, không trả kết quả |
| NA-35: kiểm lỗi, quá CF-12 hoặc CF-31 giây, hoặc không có dòng kết quả | KIEM_TRA_LOI, QUA_THOI_GIAN, KIEM_TRA_KHONG_DANG_KY | Do MOD-11 ghi vướng Chặn; MOD-05 không ghi gì và không tự hạ mức |
| Hộp sửa đơn hoặc hộp cập nhật buồng phòng báo lỗi | (của MOD-06 hoặc F-05-03) | Hiện ở hộp đó; Bảng phòng chỉ nạp lại khi hộp đóng |

## Phạm vi dữ liệu & quyền
- Nhân viên buồng phòng, lễ tân và GM thấy mọi phòng và phòng-đơn của khách sạn đang mở; không thấy dữ liệu khách sạn khác (A-10, INV-05). Giai đoạn 1 luồng phẳng (D12): vai trò quản trị có mọi quyền.
- Quyền theo `Controller/Action` ở SSO (A-09). Màn xem Bảng phòng là thao tác chỉ xem, không phải key (tên `Housekeeping/Index` [AI đề xuất]). Quyền ghi của nút mở từ Bảng phòng kiểm ở F-05-03 (K65 `Housekeeping/Update`; mã truy vết `M05-F03-EDIT`, `-EDIT_BULK`, `-EDIT_QUICK`); hộp sửa đơn theo quyền của MOD-06.
- Bảng chi tiết hiện họ tên khách đang ở nhưng KHÔNG hiện số giấy tờ (R-05-02-12).
- NA-35 chạy dưới quyền Đóng ngày của MOD-11; chỉ đọc khoá của khách sạn trong ngữ cảnh.

## Tác động bảng
Chức năng chỉ đọc; các khung nhìn VW-01, VW-02, VW-03, VW-04, VW-07, VW-09, VW-10, VW-21 đọc từ các bảng dưới đây.

| Bảng | Thao tác | Cột |
|---|---|---|
| `Room` | SELECT | `Id`, `HotelId`, `ZoneId`, `FloorId`, `RoomTypeId`, `Code`, `Order`, `Status`, `HousekeepingStatus`, `HousekeepingNote`, `HousekeepingUpdatedAt` (lọc `HotelId`; tìm theo `Code`; chỉ ĐỌC, ghi là của F-05-03) |
| `Zone` | SELECT | `Id`, `Code`, `Name`, `Type` (nhóm khu, tập hiển thị, bộ lọc Khu vực) |
| `Floor` | SELECT | `Id`, `ZoneId`, `Name`, `Order` (nhóm tầng, bộ lọc Tầng) |
| `RoomType` | SELECT | `Id`, `Code`, `Name`, `Order`, `Status` (bộ lọc Loại phòng, nhãn loại phòng ở ô) |
| `RoomBlock` | SELECT | `RoomId`, `Type`, `Reason`, `StartDate`, `PlannedEndDate`, `CreatedUser`, `CreatedDate`; ba cột tính ra khi đọc, không lưu: `EffectiveFrom`, `EffectiveTo`, `IsOverdue` (hiệu lực, nhãn "Quá hạn dự kiến", chỉ báo "Cần xếp lại", kiểm NA-35) |
| `ReservationRoom` | SELECT | `Id`, `ReservationId`, `RoomId`, `Status`, `RentalType`, `CheckInTime`, `CheckOutTime` (phòng-đơn quyết định trạng thái, bộ đếm, phòng bị giữ, qua VW-02, VW-03) |
| `Reservation` | SELECT | `Id`, `BookingReference`, `PartnerId`, `OrdererFullName` (ô phòng, bảng chi tiết, lọc Mã đặt phòng, qua VW-04) |
| `ReservationRoomCustomer` | SELECT | `ReservationRoomId`, họ tên khách và `CheckOutTime` riêng của khách (chỉ khách chưa có giờ rời, qua VW-21); KHÔNG đọc số giấy tờ |
| `Partner` | SELECT | `Id`, `Name` (tên đối tác ở ô phòng, qua VW-09 kèm `HotelId`) |
| `RoomAdvancedNote` | SELECT | `RoomId`, `AdvancedNoteId` (nhãn gắn cho phòng, qua VW-07) |
| `AdvancedNote` | SELECT | `Id`, `Name` (tên nhãn, kể cả nhãn Ngừng sử dụng, qua VW-10; không dùng `Type`) |
| `TimeSystem` | SELECT | `Date` (ngày hệ thống D, qua VW-01) |
| `Hotel` | SELECT | `GateCheckTimeoutSeconds` (CF-12), `GateRunTimeoutSeconds` (CF-31) — thời hạn của kiểm NA-35 |

Không ghi bảng nào, không phát sự kiện, không ghi `adm.Log`; kiểm NA-35 cũng không ghi (R-05-02-38). Không có bảng của đợt sau mà chức năng này đụng (MOD-05 không có bảng riêng, A-70).

## Giao diện
[AI đề xuất — chờ dev duyệt, Q-64] Căn cứ: (a) nhãn, ô lọc, nút và thông điệp lấy từ bảng Hành động và nút, Trường dữ liệu và quy tắc của SRS (`04_F02_bang-phong-theo-tang-kieu-b`, `01_quy-tac-chung`); (b) loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`analytics-dashboard`, `detail-dialog`, `confirm`, `list` trong `fe-ui-catalog.yaml`; `ux/kinds/analytics-dashboard.md`, `detail-dialog.md`, `list.md`); (c) luồng và quy tắc lấy từ chính chức năng. **SRS chỉ mô tả bằng chữ (ô đếm, ô lọc, nút, bảng chi tiết, thông điệp), không có mockup**, nên bố cục chi tiết là thiết kế mới của AI (D10).

**Khung FE chưa có lưới thẻ phòng chọn được.** Đã đọc `fe-ui-catalog.yaml` và `ux/kinds`: `list` là bảng dòng cột cố định có phân trang (chọn dòng và bulk bar là `g-table-footer` của list, `R-fe.19`); `readonly-table` chỉ xem; `media-gallery` có lưới thẻ nhưng cho ảnh và video; `stat-card` / `g-stat-tiles` là ô số bấm được (`analytics-dashboard`); `ct-choice-group` là nhóm nút phân đoạn 2 đến 5 giá trị; `detail-dialog` có `ct-info` cho bảng chi tiết. Chưa có control "lưới thẻ có ô chọn, nhóm thu gọn, nạp theo nhóm" và chưa có chuẩn màn hình nhỏ ngoài ba bố cục theo bề ngang của form dài (`form-dialog.md`, chuẩn E2). Vì vậy M1 là trang bespoke theo khuôn `analytics-dashboard` (cùng hướng với F-04-01) cộng một khối lưới thẻ phòng tự dựng (cần ngoại lệ có tên, chưa kiểm gate); phương án thay thế ở UI-05-02-1. Mọi điểm "chưa kiểm" là chưa thử qua gate.

**Màn và luồng.** M1 Bảng phòng (trang riêng: mười hai ô đếm, hàng lọc, chú giải màu, lưới ô phòng; có thể đổi sang chế độ gọn M3). Từ M1: bấm ô phòng → M2 Bảng chi tiết phòng (`detail-dialog`, `dialog-xl`); trong M2 bấm `Đổi trạng thái buồng phòng` → M4 Hộp cập nhật buồng phòng (F-05-03), bấm `Mở đơn` → M5 Hộp sửa đơn (MOD-06); tick ô và bấm `Đặt trạng thái buồng phòng` ở thanh cuối màn hình → M6 Hộp đặt trạng thái cho nhiều phòng (F-05-03); bấm `Chế độ gọn` → M3 (cùng trang, thân đổi thành danh sách một cột, năm nút đổi nhanh của F-05-03). Màn xem ở D11: SRS đã nêu bảng chi tiết nên M2 là màn xem. Không có nút `Lịch sử` và không Xuất / Nhập Excel (màn chỉ đọc; điểm chung C3; SRS "không xuất file, không in"). Kiểm NA-35 không có màn của chức năng này: kết quả hiện ở màn đóng ngày của MOD-11.

**M1 — Bảng phòng.** Đầu trang `g-header`: tiêu đề "Bảng phòng · Ngày hệ thống [dd/MM/yyyy]", nút `Chế độ gọn` (công tắc), `Làm mới` (vòng xoay khi nạp), trợ giúp. *Mười hai ô đếm* (`g-stat-tiles` + `card-stat`, hai hàng; vẽ đủ ô với "0" khi tải): hàng 1 Trống · Đang ở · Đã đặt · Hỏng · Sắp trả · Tổng; hàng 2 Bẩn · Đang dọn · Sạch · Đã kiểm · Không làm phiền · Cần dọn gấp; mười một ô bấm bật hoặc tắt (`aria-pressed`, viền và dấu tick), Tổng không bấm được; mặc định năm ô nền bật. *Hàng lọc* (một hàng flex-wrap, ô cỡ `sm`): Khu vực (chọn nhiều), Tầng (chọn nhiều, chỉ tầng của khu đã chọn), Loại phòng (chọn nhiều), Mã đặt phòng (ô gõ), Tìm phòng (ô gõ có gợi ý), `Xóa lọc` (nút icon). *Chú giải* một hàng: chín chấm trạng thái kèm chữ. *Lưới*: nhóm "▾ [Khu] ([n] phòng)" rồi "▾ [Tầng] ([n] phòng)" thu gọn được; mỗi phòng là một thẻ trong lưới tự co theo bề ngang: ô chọn ở góc, mã phòng đậm và loại phòng, nhãn trạng thái (pill có biểu tượng), với Sắp trả, Đang ở, Đã đặt hiện đối tác và người đặt (cắt dài, có `title`) và huy hiệu buồng phòng, huy hiệu "Đến hôm nay", biểu tượng ghi chú buồng phòng, tối đa hai nhãn ghi chú nâng cao kèm "+n"; ô Hỏng hiện loại khoá, lý do, "Quá hạn dự kiến"; chỉ báo "Cần xếp lại" và "Còn khách, trả [dd/MM]" bằng biểu tượng kèm chữ. Bấm thẻ (trừ ô chọn) mở M2. *Thanh thao tác* cố định cuối màn hình, chỉ hiện khi đã chọn từ một phòng: "Đã chọn [N] phòng" · `Chọn tất cả [M] phòng khớp bộ lọc` · `Bỏ chọn` · `Đặt trạng thái buồng phòng` (chính). Nhóm cuối "▾ Phòng ngoài tập cho thuê còn đơn mở ([n])" kèm chú thích. Trạng thái: lần đầu skeleton, tải lại có vạch tiến trình và giữ dữ liệu; mỗi nhóm có lớp phủ tải riêng; lỗi "Không tải được bảng phòng" + `Thử lại`; rỗng do lọc "Không có phòng khớp bộ lọc" + `Xóa lọc`; Mã đặt phòng quá 100 đơn hoặc không có đơn hiện câu riêng dưới ô; chưa có ngày hệ thống: chỉ thông báo thay cho cả trang. Mở từ đường dẫn của NA-35: hộp chọn nền chỉ bật Hỏng, các ô còn lại tắt.

**M2 — Bảng chi tiết phòng (`detail-dialog`, `dialog-xl`, footer chỉ `Đóng`).** Đầu hộp: "Phòng [Mã] · [Loại phòng]" kèm pill trạng thái hiển thị; nút ở đầu hộp: `Đổi trạng thái buồng phòng` (chính, luôn hiện). Thân (`ct-info` bố cục bảng có viền, bốn nhóm): "Vị trí" (khu vực, tầng, loại phòng); "Buồng phòng" (trạng thái, ghi chú, "Cập nhật lần cuối lúc [dd/MM/yyyy HH:mm]" khi có, nhãn ghi chú nâng cao); "Phòng-đơn" (một hoặc hai dòng: mã đặt phòng, đối tác, người đặt, trạng thái, loại thuê, ngày đến, ngày đi, chỉ báo "Cần xếp lại", nút `Mở đơn` mỗi dòng; không có phòng-đơn thì nhóm ẩn); "Khách trong phòng" (họ tên từng khách đang ở, hoặc "Chưa có khách trong phòng"; không số giấy tờ); "Khoá phòng hiệu lực" (chỉ khi có: loại, lý do, ngày bắt đầu, ngày dự kiến kết thúc chỉ với OutOfOrder, nhãn "Quá hạn dự kiến"; KHÔNG có nút Khoá hay Mở khoá). Giá trị rỗng hiện "—". Nạp: skeleton; lỗi: `g-error-state` + Thử lại.

**M3 — Chế độ gọn.** Cùng trang M1, thân thay bằng danh sách một cột: chưa chọn khu hoặc tầng thì "Chọn khu hoặc tầng"; mỗi hàng: ô chọn · mã phòng · nhãn trạng thái · huy hiệu buồng phòng · biểu tượng ghi chú · nhóm năm nút đổi nhanh (F-05-03, nút của giá trị đang hiện ở trạng thái đã chọn); nạp 50 phòng, cuộn tới cuối nạp thêm; thanh thao tác cuối màn hình dùng được. Trên màn hình nhỏ mở sẵn.

**M4 đến M6 (chỉ nêu cách mở).** M4 Hộp cập nhật buồng phòng và M6 Hộp đặt trạng thái cho nhiều phòng: thiết kế ở F-05-03. M5 Hộp sửa đơn của MOD-06: mở chồng, đóng thì Bảng phòng nạp lại.

**Hình phác (M1 / M2).**
```
 M1  Bảng phòng · Ngày hệ thống 21/11/2026                         [Chế độ gọn] [Làm mới] [?]
 [v]Trống 41  [v]Đang ở 30  [v]Đã đặt 12  [v]Hỏng 2  [v]Sắp trả 5      Tổng 90
 [ ]Bẩn 9  [ ]Đang dọn 3  [ ]Sạch 40  [ ]Đã kiểm 12  [ ]Không làm phiền 1  [ ]Cần dọn gấp 4
 Khu vực [Toà A v]  Tầng [Tất cả v]  Loại phòng [Tất cả v]  Mã đặt phòng [____]  Tìm phòng [____] [x]
 Chú giải: ● Hỏng ● Sắp trả ● Đang ở ● Đã đặt ● Bẩn ● Đang dọn ● Trống sạch ● Đã kiểm ● Không làm phiền
 ▾ Toà A (86 phòng)
  ▾ Tầng 2 (14 phòng)
   [ ] 201 Deluxe        [ ] 202 Deluxe           [ ] 203 Standard
       ● Đang ở [Bẩn]       ● Hỏng · Hỏng điều hoà   ● Đã đặt [Đến hôm nay]
       Công ty ABC · A       Quá hạn dự kiến          Khách lẻ · Trần B
  ▸ Tầng 3 (14 phòng)
 ────────────────────────────────────────────────────────────────────────────
 Đã chọn 3 phòng   [Chọn tất cả 14 phòng khớp bộ lọc] [Bỏ chọn] [Đặt trạng thái buồng phòng]

 M2 (xl)  Phòng 201 · Deluxe  ● Đang ở                          [Đổi trạng thái buồng phòng]
 Vị trí            Toà A · Tầng 2 · Deluxe
 Buồng phòng       Bẩn · Ghi chú: Thay ga · Cập nhật lần cuối lúc 21/11/2026 07:50
 Phòng-đơn         BK-2026-00123 · Công ty ABC · Nguyễn A · Checkin · Theo ngày · 19/11 14:00 → 22/11 12:00   [Mở đơn]
 Khách trong phòng Nguyễn Văn A; Trần Thị B
 Khoá hiệu lực     —
                                                                                    [Đóng]
```

**Điểm cần dev quyết**
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-05-02-1 | M1 là trang bespoke theo khuôn `analytics-dashboard` cộng khối lưới thẻ phòng tự dựng: nhóm khu và tầng thu gọn có nạp từng nhóm, thẻ có ô chọn, nút bấm mở M2. Cần ngoại lệ có tên ở screens.yaml và gate (chưa kiểm khả thi) | (A) Bảng `list` mỗi dòng một phòng (cột STT, Khu vực, Tầng, Phòng, Loại phòng, Trạng thái, Đối tác, Buồng phòng; lọc ở tiêu đề cột, chip trạng thái, chọn dòng và bulk bar chuẩn của list): đúng khung và qua gate dễ, nhưng mất hình sơ đồ ô, nhóm thu gọn và chú giải tô màu. (B) Cả hai: lưới thẻ là mặc định, nút đổi sang bảng `list` cho người thích bảng (nhiều việc hơn, nhưng dùng lại được chế độ gọn) |
| UI-05-02-2 | Mười hai ô đếm là `g-stat-tiles` bấm được (mười một ô bật hoặc tắt, `aria-pressed`, viền và dấu tick; Tổng không bấm) thay "hộp chọn" của SRS; sáu ô nền ở hàng trên, sáu ô buồng phòng và Cần dọn gấp ở hàng dưới | Hộp tick thật trong từng ô (đúng chữ SRS, ô to hơn); hoặc hai nhóm `g-status-chips` nhiều lựa chọn (nhóm nền, nhóm buồng phòng): có số đếm sẵn nhưng chip đếm lại theo lưới, SRS đòi số không đổi khi bật hoặc tắt (chưa kiểm) |
| UI-05-02-3 | Bảng chi tiết (M2) là `detail-dialog` `dialog-xl` mở khi bấm ô, hành động `Đổi trạng thái buồng phòng` ở đầu hộp, footer chỉ `Đóng`; `Mở đơn` nằm ở từng dòng phòng-đơn | Bảng bên phải lưới (panel dính, chưa có trong khung): xem nhanh khi lướt nhiều ô nhưng thêm bố cục lớn và khó dùng ở màn nhỏ. Popover nhỏ chỉ vài dòng: không đủ nhóm phòng-đơn và khoá |
| UI-05-02-4 | Chế độ gọn là danh sách một cột bespoke (cùng trang M1), nạp 50 phòng và cuộn nạp thêm như SRS; hàng gọn có ô chọn và nhóm năm nút đổi nhanh. Trên màn hình nhỏ mở sẵn khi bề ngang dưới 600px (theo ngưỡng của bố cục "accordion" ở form dài, chuẩn E2) [AI đề xuất ngưỡng] | Dùng loại `list` có phân trang (đúng khung, nhưng "cuộn tới cuối nạp thêm" của SRS thành phân trang theo trang). Không tự mở sẵn, người dùng tự bật: ít bất ngờ nhưng trái chữ "NÊN mở sẵn" |
| UI-05-02-5 | Bảng màu chín trạng thái dùng bộ biến màu cục bộ kèm chữ và biểu tượng (token nghĩa của khung chỉ có sáu màu mà SRS đòi chín màu khác nhau); cùng bảng với Lịch phòng (UI-05-01-4) | Chỉ sáu token, hai trạng thái cùng sắc nhưng khác biểu tượng và chữ: trái "không trùng màu" của BR-M05-039 |
| UI-05-02-6 | Thanh thao tác hàng loạt cố định cuối màn hình do trang tự dựng (bulk bar chuẩn của khung là `g-table-footer` của `list`, chưa có cho lưới thẻ; chưa kiểm) | Menu "Hành động (N)" ở đầu trang như màn `list`: gần khung hơn nhưng không "cố định ở cuối" như SRS, khó với thao tác một tay trên điện thoại |
| UI-05-02-7 | Mở từ đường dẫn của NA-35: tham số URL đặt hộp chọn nền chỉ bật Hỏng (cơ chế `changeUrl` của màn; chưa kiểm cách truyền vào lưới bespoke) | Đường dẫn chỉ mở Bảng phòng mặc định và người dùng tự bật Hỏng: lệch BR-M05-098 |
| UI-05-02-8 | Mã đặt phòng và Tìm phòng là hai ô ở hàng lọc (màn không phải `list` nên không áp luật tìm ở tiêu đề cột L4); Mã đặt phòng ≥ 2 ký tự, sau 0,5 giây | Gộp một ô tìm đa năng (mã phòng hoặc mã đặt phòng): ít ô hơn nhưng SRS tách hai bộ lọc có hành vi khác nhau (ô đếm, nhóm) |
| UI-05-02-9 | Năm nút đổi nhanh ở chế độ gọn và hộp chọn trạng thái ở F-05-03 theo thiết kế của F-05-03 (UI-05-03-3); M2 chỉ có nút `Đổi trạng thái buồng phòng` | Thêm năm nút đổi nhanh vào M2: tiện nhưng lệch SRS (đổi nhanh chỉ ở chế độ gọn) |
| UI-05-02-10 | Huy hiệu "Đến hôm nay" là nhãn nhỏ có biểu tượng đồng hồ kèm chữ, hiện trên ô Sắp trả và Đã đặt (OQ-M05-020) | Chỉ biểu tượng, chữ ở `title`: gọn hơn nhưng khó đọc bằng trình đọc màn hình nếu thiếu `aria-label` |
| UI-05-02-11 | Không `Lịch sử`, không Xuất / Nhập Excel (màn chỉ đọc; điểm chung C3); không màn xem riêng ngoài M2 (D11) | Thêm `Xuất Excel` lưới đang lọc: ngoài SRS, cần endpoint `Export` |

## Còn mở
- Giao diện: chờ dev duyệt (Q-64), gồm mười một điểm ở bảng trên, đặc biệt UI-05-02-1 (khung FE chưa có lưới thẻ phòng chọn được) và UI-05-02-4 (chế độ gọn cho màn nhỏ).
- OQ-M05-001 (SRS, cơ chế thời gian thực): đang dùng tự nạp lại tối đa 30 giây khi màn hiển thị; đẩy tức thời làm ở bản sau.
- OQ-M05-004 (SRS, trạng thái Đã đặt): đang dùng Đã đặt khi VW-02 báo phòng bị giữ ở đêm D; phòng chỉ có Booked ngày nhận sau D hiện Trống.
- OQ-M05-015 (SRS, phạm vi ô đếm): đang dùng "sau bộ lọc Khu vực, Tầng, Loại phòng, không phụ thuộc phần đã nạp, nhóm đang mở, hộp chọn và ô Mã đặt phòng".
- OQ-M05-020 (SRS, huy hiệu Đến hôm nay): đang dùng hiện trên mọi ô phòng không Hỏng có Booked ngày nhận bằng D, tức ô Sắp trả và Đã đặt (phiếu cũ ghi Sắp trả và Trống).
- OQ-M05-023 (SRS, DoNotDisturb): đang dùng trạng thái hiển thị thứ chín "Không làm phiền", ô đếm và hộp chọn "Không làm phiền" ở Bảng phòng.
- OQ-M05-029 (SRS, `FixLink` của NA-35): đang dùng "mở danh sách khoá của phòng ở MOD-02 và đánh dấu khoá có mã đã cho"; chưa có thì mở danh sách khoá của phòng, không kèm mã khoá.
- OQ-M05-031 (SRS, thời hạn nạp ô đếm): đang dùng 3 giây cho khách sạn 300 phòng; chỉnh khi có số đo thật.
- OQ-M05-032 (SRS, số giấy tờ ở bảng chi tiết): đang dùng "không hiện, nhận diện khách bằng họ tên"; muốn hiện thì phải đổi hợp đồng để MOD-05 đọc nhóm (c) của VW-09.
- OQ-M05-040 (SRS, khách trong bảng chi tiết): đang dùng chỉ khách đang ở (chưa có giờ rời); khách đã gỡ xem ở danh sách khách của phòng-đơn thuộc MOD-06.
- Tên quyền xem `Housekeeping/Index` không có ở tệp luồng (§4 không có cột quyền) nên là [AI đề xuất]; tên module tạm `RoomBoard`, `/plan-modules` đổi lại nếu cần.
- Kiểm NA-35: SRS đặt NA-35 ở chức năng này (Bảng phòng) dù không có màn; ở tệp luồng chức năng là §4 "Đọc" của tác nhân Buồng phòng, còn người chạy kiểm là MOD-11 (hệ thống). Đang theo SRS (chức năng giữ NA-35); nếu dev muốn tách thành chức năng riêng thì thêm một dòng ở §4 trước.
