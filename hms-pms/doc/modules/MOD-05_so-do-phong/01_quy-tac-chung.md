---
part_of: MOD-05
file: 01_quy-tac-chung.md
kind: rules
read_first: 00_index.md
---
## 3. Quy tắc nghiệp vụ chung

Các quy tắc dưới đây áp dụng cho cả bốn chức năng. Nội dung đầy đủ chỉ nằm ở bảng này; mỗi khối chức năng liệt kê mã quy tắc áp dụng. Trong mọi quy tắc, D là ngày hệ thống của khách sạn đã chọn đọc từ VW-01.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M05-001 | PHẢI | Mọi chức năng chỉ xử lý khách sạn đã chọn. Mỗi truy vấn và lệnh mang `HotelId` (DC-02); máy chủ từ chối truy vấn hoặc lệnh có `RoomId`, `ReservationRoomId` hay `ReservationId` thuộc khách sạn khác, kể cả khi gọi thẳng không qua giao diện. | D13; INV-05; DC-02; M15 test 4 |
| BR-M05-002 | PHẢI | Tập phòng hiển thị gồm `Room` có `Status` true, thuộc `Zone` có `Type` Hotel (0), cùng `HotelId`. Phòng ngừng sử dụng và phòng thuộc `Zone` loại Kitchen (1), SPA (2), Other (3) KHÔNG hiện trên cả hai kiểu xem và không vào ô đếm, trừ ngoại lệ có tên ở BR-M05-106: phòng như vậy mà còn phòng-đơn Booked hoặc Checkin thì hiện ở nhóm riêng kèm chỉ báo "Phòng đã ngừng sử dụng, cần xếp lại" (D91, OQ-M05-034). | XF-01 bước 4; `01_Hotel.md` mục 3.2; QĐ #28 |
| BR-M05-003 | PHẢI | D đọc từ VW-01 (DC-01). Mọi trạng thái hiển thị và ô đếm so sánh với D theo ngày, không dùng ngày đồng hồ. Khách sạn chưa có ngày hệ thống thì màn hình hiện "Khách sạn chưa có ngày hệ thống" thay cho sơ đồ và khoá mọi nút ghi. | DC-01; INV-04; GAP-01 |
| BR-M05-004 | PHẢI | Trạng thái hiển thị của phòng là kết quả tính khi truy vấn, không lưu. Thứ tự ưu tiên (SM-04): khoá phòng hiệu lực lấn lên trên (hiệu lực đọc từ VW-07, BR-M05-005); rồi trạng thái phòng-đơn (sắp trả, đang ở, đã đặt); rồi trạng thái buồng phòng. Dữ liệu MOD-05 lưu chỉ có ba cột `Room.HousekeepingStatus`, `Room.HousekeepingNote` và `Room.HousekeepingUpdatedAt`. | SM-04; XF-19 bước 1; 0.4.0 |
| BR-M05-005 | PHẢI | Phòng ở trạng thái Hỏng (`OutOfOrders`) khi phòng có `RoomBlock` hiệu lực tại D, loại OutOfOrder (0) hoặc OutOfService (1). Hiệu lực đọc từ ba cột tính ra do MOD-02 làm chủ và công bố qua VW-07 (GAP-34): khoá hiệu lực tại D khi `EffectiveFrom` không sau D và `EffectiveTo` trống hoặc sau D (`EffectiveTo` là đầu mút nửa mở, trống nghĩa là hiệu lực tới khi đóng khoá). MOD-05 KHÔNG tự suy hiệu lực từ `StartDate`, `PlannedEndDate` hay `ActualEndDate`. Khoá có `IsOverdue` true (chưa đóng, ngày cuối khoá dự kiến đã qua) vẫn là Hỏng và hiện nhãn "Quá hạn dự kiến" (BR-M05-032, BR-M05-084). Khoá chưa bắt đầu và khoá có hiệu lực rỗng không làm phòng Hỏng ở D (BR-M05-103). | GAP-34; VW-07; `01_Hotel.md` mục 3.3; `IRoomPlanService` (phòng bảo trì); 0.4.0; 0.4.2 (`EffectiveTo` là đầu mút nửa mở) |
| BR-M05-103 | PHẢI | Hiệu lực khoá phòng theo khoảng nửa mở [`EffectiveFrom`, `EffectiveTo`) đọc từ VW-07 (GAP-34, hợp đồng 0.4.41), dùng đồng nhất cho mọi kiểm của MOD-05. (a) Khoá hiệu lực tại ngày d khi `EffectiveFrom` không sau d và (`EffectiveTo` trống hoặc sau d) (BR-M05-005, BR-M05-032). (b) Khoảng [ngày nhận, ngày trả) giao khoảng hiệu lực khi hiệu lực không rỗng, `EffectiveFrom` nhỏ hơn ngày trả và (`EffectiveTo` trống hoặc lớn hơn ngày nhận) (BR-M05-058, BR-M05-078). (c) Khoá chưa bắt đầu (`EffectiveFrom` lớn hơn D) không làm phòng Hỏng ở D, không chặn nhận phòng hôm nay (Check-in thuộc MOD-06) và không chặn tạo đơn có ngày trả không lớn hơn `EffectiveFrom`; ô ngày từ `EffectiveFrom` trở đi mới có nền Hỏng. (d) Khoá có hiệu lực rỗng (`EffectiveTo` không trống và không lớn hơn `EffectiveFrom`, ví dụ khoá mở lại trước hoặc trong chính ngày bắt đầu) không chặn gì: không có nền Hỏng, không có chỉ báo "Cần xếp lại", không loại phòng khỏi danh sách chọn. (e) MOD-05 KHÔNG tự suy hiệu lực từ `StartDate`, `PlannedEndDate`, `ActualEndDate`; không cần xử lý riêng khoá mới tạo có ngày bắt đầu trước ngày hệ thống vì MOD-02 không còn tạo khoá như vậy, còn khoá cũ có `EffectiveFrom` trước D vẫn theo (a). Kiểm cuối cùng khi tạo đơn do MOD-06 làm lúc nhận CMD-01 (INV-15). | GAP-34; VW-07 và INV-15 hợp đồng 0.4.41; R6-02-03 |
| BR-M05-006 | PHẢI | Phòng ở trạng thái Sắp trả (`DueOut`) khi phòng không Hỏng và có phòng-đơn `Status` Checkin (3) với ngày trả không sau D. Sắp trả ưu tiên hơn Đang ở: phòng thuộc `DueOutRooms` của VW-02 tại D không bị đếm vào `InHouseRooms` (hợp đồng 0.4.43, D91; năm bộ đếm số phòng của VW-02 chỉ đếm phòng thuộc tập cho thuê của BR-M05-002, hợp đồng 0.4.44). Phòng-đơn thuê giờ (`RentalType` giờ) ở Checkin có ngày trả bằng ngày nhận (thuê giờ trong ngày, cả buổi chiều sau giờ chuẩn nhận như 15:00 đến 18:00 lẫn buổi sáng như 09:00 đến 11:00) chỉ làm phòng Sắp trả ở ngày nhận, không làm phòng Đang ở. | `StatusDataForDate` (DueOut); GATE-05; VW-02 (0.4.44) |
| BR-M05-007 | PHẢI | Phòng ở trạng thái Đang ở (`Occupied`) khi phòng không Hỏng, không Sắp trả và có phòng-đơn `Status` Checkin (3) với ngày trả sau D. Phòng-đơn thuê giờ qua nửa đêm (ngày trả sau ngày nhận) là Đang ở ở các đêm nó giữ và là Sắp trả ở ngày trả. | `StatusDataForDate` (Occupied) |
| BR-M05-008 | PHẢI | Phòng ở trạng thái Đã đặt (`Reserved`) khi phòng không Hỏng, không Sắp trả, không Đang ở và có phòng-đơn `Status` Booked (1) thoả một trong hai: phòng bị giữ ở đêm D theo VW-02 (đêm D tính theo giờ chuẩn nhận và trả phòng của khách sạn, thông thường ngày nhận không sau D và ngày trả sau D); hoặc `RentalType` giờ (1) với ngày nhận bằng D. Phòng-đơn Booked thuê giờ có ngày nhận bằng D luôn làm phòng Đã đặt, kể cả khi khoảng giờ không giao đêm D (ví dụ 09:00 đến 11:00, chỉ vào `ArrivalRooms` của VW-02 và không vào `BookedRooms`): MOD-05 cộng phần này vào ô Đã đặt ở BR-M05-024. Phòng chỉ có phòng-đơn Booked với ngày nhận sau D KHÔNG ở trạng thái Đã đặt (khác bản cũ chỉ tính Booked ngày nhận bằng D, OQ-M05-004). `BookedRooms`, `ArrivalRooms` và `BookedExclDueOutRooms` của VW-02 chỉ đếm phòng thuộc tập cho thuê (hợp đồng 0.4.44). Phòng-đơn Booked của đơn tạm giữ (`Reservation.IsHold` true, hợp đồng 0.4.46) vẫn là phòng-đơn Booked: giữ phòng như thường nên phòng hiện Đã đặt; MOD-05 không đọc `IsHold`. | `StatusDataForDate` (Reserved); VW-02; VW-02 (0.4.44) |
| BR-M05-009 | PHẢI | Phòng ở trạng thái Trống (`Vacant`) khi phòng không Hỏng, không Sắp trả, không Đang ở, không Đã đặt. Phòng chưa dọn vẫn là Trống; trạng thái buồng phòng chỉ đổi màu và nhãn (BR-M05-012). | `StatusDataForDate` (Vacant); VW-02 |
| BR-M05-010 | PHẢI | Tổng là số phòng thuộc tập hiển thị (BR-M05-002) sau lọc loại phòng và không Hỏng; đây là mẫu số công suất. Trống là phần dư: Trống bằng Tổng trừ Đang ở trừ Đã đặt trừ Sắp trả, nên Trống cộng Đang ở cộng Đã đặt cộng Sắp trả luôn bằng Tổng và mỗi phòng chỉ tính một trạng thái (từ hợp đồng 0.4.43 `InHouseRooms` đã loại phòng của `DueOutRooms`); Tổng cộng Hỏng bằng số phòng thuộc tập hiển thị sau lọc loại phòng. Ô Trống KHÔNG lấy từ cột `FreeRooms` của VW-02: `FreeRooms` là số phòng còn bán được cho đêm D (số lớn hơn trong hai số 0 và `TotalRooms` trừ `HeldRooms`), không bằng số phòng Trống của màn hình, vì phòng Sắp trả hôm nay còn bán được đêm D nhưng hiện Sắp trả và phòng Booked thuê giờ 09:00 đến 11:00 hiện Đã đặt dù không giữ đêm D (OQ-M05-033 đã đóng, mặc định theo D91). Hợp đồng 0.4.44 (VW-02) ghi rõ cùng điều này: `FreeRooms` là số phòng còn bán được và khác ô Trống của sơ đồ phòng. Ô đếm chỉ lấy năm bộ đếm số phòng của VW-02 (chỉ đếm phòng thuộc tập cho thuê, cùng tập của BR-M05-002) và KHÔNG dùng `HeldRooms` để tính ô nào, vì `HeldRooms` tính cả phòng-đơn của phòng ngoài tập cho thuê (BR-M05-106). | `RoomPlanService.GetRoomPlan`; XF-19 bước 4; VW-02 (0.4.44) |
| BR-M05-011 | PHẢI | Bẩn (`Dirty`) là số phòng không Hỏng có `HousekeepingStatus` Dirty (0), tính chéo với trạng thái ở BR-M05-006, BR-M05-007, BR-M05-008, BR-M05-009: phòng đang ở hoặc sắp trả vẫn có thể Bẩn, nên Bẩn không nằm trong phép cộng của BR-M05-010. | `RoomPlanService.GetRoomPlan`; SM-04 |
| BR-M05-012 | PHẢI | Ô phòng có chín trạng thái hiển thị theo thứ tự ưu tiên: (1) Hỏng; (2) Sắp trả; (3) Đang ở; (4) Đã đặt; (5) Bẩn, tức Trống và `HousekeepingStatus` Dirty (0); (6) Đang dọn, tức Trống và Cleaning (1); (7) Trống sạch, tức Trống và Clean (2); (8) Đã kiểm, tức Trống và Inspected (3); (9) Không làm phiền, tức Trống và DoNotDisturb (4) [CẦN XÁC NHẬN: OQ-M05-023]. Phòng ở trạng thái (2), (3), (4) hiện thêm huy hiệu `HousekeepingStatus`, kể cả DoNotDisturb; phòng Hỏng không hiện huy hiệu buồng phòng. | SM-04; `00_danh-sach-module.md` (chú giải màu kiểu B); EP-08; 0.4.0 |
| BR-M05-013 | KHÔNG ĐƯỢC | MOD-05 KHÔNG tự tính khả dụng hay tồn phòng. Số phòng bị giữ và số phòng cho thuê theo ngày và loại phòng của hàng công suất lấy từ VW-02 dạng truy vấn theo khách sạn và khoảng ngày, một lần cho cả khoảng xem, KHÔNG gọi từng phòng; phòng bị giữ ở đêm D của các phòng trong một trang lấy từ VW-02 dạng theo danh sách phòng (tối đa 50 phòng một lần); thông tin phòng-đơn lấy từ VW-03 (phân trang, lọc theo danh sách `RoomId`, khoảng ngày giao; lọc theo danh sách tối đa 50 `RoomId` kèm khoảng ngày giao là ngoại lệ có tên của DC-14, trả đủ mọi phòng-đơn của các phòng đó trong một lần gọi, hợp đồng 0.4.43); thông tin đơn lấy từ VW-04 (OQ-M05-014 đã đóng). | XF-19 bước 1; DC-01; DC-14; VW-02; VW-03; 0.4.1 |
| BR-M05-014 | KHÔNG ĐƯỢC | MOD-05 chỉ ghi ba cột `Room.HousekeepingStatus`, `Room.HousekeepingNote` và `Room.HousekeepingUpdatedAt`. KHÔNG ghi trực tiếp `Reservation`, `ReservationRoom`, `ReservationRoomPrice`, `RoomMoveHistory`, `RoomBlock`, `RoomConnection`, `RoomAdvancedNote` hay cột khác của `Room`; tạo đơn chỉ qua CMD-01. | `03_luong-xuyen-module.md` mục 2.1; XF-03; 0.4.0 |
| BR-M05-015 | KHÔNG ĐƯỢC | KHÔNG hiển thị số giấy tờ của khách ở bất kỳ màn hình nào của module. Danh sách khách trong phòng chỉ hiện họ tên của khách đang ở (chưa có giờ rời) lấy từ VW-21 lọc theo danh sách tối đa 100 `ReservationRoomId` mỗi lần (MOD-05 là bên đọc của VW-21 từ hợp đồng 0.4.43; VW-04 chỉ trả đầu đơn và số khách, BR-M05-111). Đây là phạm vi của màn hình, không phải quy tắc che: số giấy tờ lưu và hiện nguyên văn ở màn khách của MOD-03 và ở danh sách khách của phòng-đơn của MOD-06 cho người được core cho vào màn đó (D90); sơ đồ phòng nhận diện khách bằng họ tên. [CẦN XÁC NHẬN: OQ-M05-032] | D90; hợp đồng 0.4.42 |
| BR-M05-016 | PHẢI | Mỗi thao tác ghi (cập nhật buồng phòng một hoặc nhiều phòng, đổi nhanh, tạo đơn kéo thả, đặt Dirty hoặc trả trạng thái khi nhận sự kiện) sinh nhật ký thao tác do core ghi, mang `HotelId`; mỗi phòng đã đổi có một dòng, lô buồng phòng ghi thêm một dòng tóm tắt kèm số dòng theo kết quả. | D14; INV-14; XF-26 bước 7 |
| BR-M05-017 | PHẢI | Sơ đồ luôn đọc dữ liệu tại thời điểm truy vấn. Màn hình đang mở tự nạp lại các nhóm đang mở cùng các ô đếm (và hàng công suất của Lịch) cách nhau tối đa 30 giây (hằng cố định của giai đoạn 1, không có cấu hình); nhóm thu gọn KHÔNG được nạp lại. Nạp lại ngay sau mỗi thao tác của chính người dùng, khi mở một nhóm và khi bấm nút Tìm kiếm hoặc Làm mới; đẩy tức thời là nâng cấp sau [CẦN XÁC NHẬN: OQ-M05-001]. | `M18_BaoCaoDashboard.md` báo cáo 6 (real-time); XF-19 bước 3; DC-14; 0.4.0 |
| BR-M05-105 | PHẢI | Mọi lệnh ghi của module chịu `ERR-BUSY` (hợp đồng 0.4.43, D91). Lệnh ghi buồng phòng (cập nhật tay, đổi nhanh, mỗi dòng của lô; TX-12) KHÔNG lấy khoá chia sẻ `TimeSystem`, chỉ lấy khoá độc quyền hàng `Room`; khi Đóng ngày đang giữ khoá `Room` (TX-08 khi Close giữ khoá chia sẻ `Room`) thì lệnh chờ tối đa CF-31 giây cộng 5 giây rồi nhận `ERR-BUSY`; CF-31 là `Hotel.GateRunTimeoutSeconds` đọc qua VW-07 (mặc định 60). Lệnh tạo đơn kéo thả đi qua CMD-01 (TX-01 lấy khoá chia sẻ `TimeSystem`) nên cũng nhận `ERR-BUSY` cùng hạn chờ. Khi nhận `ERR-BUSY`: không ghi gì, hộp thoại hoặc hàng giữ nguyên dữ liệu, hiện "Hệ thống đang đóng ngày, thử lại sau ít phút"; người dùng bấm lại được sau ít phút. `ERR-BUSY` khác `ERR-DAY` (ngày hệ thống đã đổi) và khác `ERR-STATE`; `ERR-BUSY` không lưu theo `RequestId` nên gửi lại cùng `RequestId` vẫn chạy được (DC-08). Dòng của lô gặp `ERR-BUSY` ghi kết quả Lỗi mã `ERR-BUSY`, Thử lại được và KHÔNG dừng lô: các dòng sau vẫn chạy, chỉ `ERR-DAY` dừng lô (DC-13 từ hợp đồng 0.4.44, TX-16). | TX-12; TX-08; TX-01; CF-31; `ERR-BUSY` mục 7 hợp đồng; DC-08; DC-13; D91 |
| BR-M05-106 | PHẢI | Phòng ngoài tập cho thuê còn đơn mở (D91, câu hỏi 1 của R9, phương án A; OQ-M05-034 đã đóng, mặc định theo D91). Phòng không thuộc tập hiển thị của BR-M05-002 (ngừng sử dụng, hoặc thuộc `Zone` loại Kitchen, SPA, Other) mà còn ít nhất một phòng-đơn Booked hoặc Checkin (NA-25 mục (d) cho phép phòng-đơn Checkin ở phòng đã ngừng sử dụng; GATE-08 chỉ cảnh báo khi ngừng sử dụng phòng còn đơn Booked) hiện ở nhóm riêng "Phòng ngoài tập cho thuê còn đơn mở" đặt sau các nhóm khu của Lịch phòng và của Bảng phòng, mở sẵn, sắp theo `Room.Code`. Mỗi phòng của nhóm mang chỉ báo "Phòng đã ngừng sử dụng, cần xếp lại" (phòng ngừng sử dụng) hoặc "Phòng thuộc khu vực không cho thuê, cần xếp lại" (phòng thuộc `Zone` loại Kitchen, SPA, Other) cùng thanh đơn hoặc dòng phòng-đơn của nó như phòng thường (BR-M05-019, BR-M05-020, BR-M05-040); bấm thanh đơn mở hộp thoại sửa đơn của MOD-06 để xếp lại phòng. Nhóm chỉ để xem và mở đơn: không có kéo thả tạo đơn, không cập nhật buồng phòng (BR-M05-046). Phòng ngoài tập mà không còn phòng-đơn Booked hoặc Checkin vẫn ẩn như BR-M05-002. Các phòng này KHÔNG vào bảy hoặc mười hai ô đếm và ô Tổng; hàng công suất lấy Giữ từ `HeldRooms` nguyên văn nên có thể cộng cả chỗ giữ của phòng-đơn ở các phòng này (BR-M05-022); một dòng chú thích hiện "Phòng ngoài tập cho thuê còn đơn mở: [n]" (n tính ở máy chủ: đọc VW-07 lấy phòng ngoài tập, chia lô 50 `RoomId` rồi gọi VW-03 lọc Booked và Checkin, đếm phòng có ít nhất một phòng-đơn). Bộ lọc Loại phòng áp cho nhóm này; hộp chọn trạng thái và bộ lọc Khu vực, Tầng không áp; ô Tìm phòng tìm cả phòng của nhóm. Hợp đồng 0.4.44 (VW-02) ghi rõ: năm bộ đếm số phòng (`InHouseRooms`, `DueOutRooms`, `BookedRooms`, `ArrivalRooms`, `BookedExclDueOutRooms`) chỉ đếm phòng thuộc tập cho thuê nên không gồm các phòng này, còn `HeldRooms` tính cả phòng-đơn của chúng theo hướng thận trọng để không bán dư; MOD-05 lấy nguyên văn, không dùng `HeldRooms` cho ô đếm và không tự chỉnh Giữ của hàng công suất (OQ-M05-035 đã đóng, mặc định theo D91). | NA-25 mục (d); GATE-08; XF-19 bước 1; VW-07; VW-03; VW-02 (0.4.44); R9-05-08; D91 |

Các luồng chuẩn của module (mỗi luồng là một bảng):

Luồng LF-M05-01: Xem Lịch phòng.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Mở Lịch phòng với khách sạn đã chọn | Hệ thống đọc D từ VW-01; chưa có thì hiện "Khách sạn chưa có ngày hệ thống" thay cho lưới (BR-M05-003) |
| 2 | Hệ thống | Đọc ô đếm, hàng công suất và khối Chưa gán phòng cho cả khách sạn (VW-07, VW-03, VW-02 dạng theo khách sạn và khoảng ngày); đọc phòng, khoá phòng (VW-07), phòng-đơn (VW-03 lọc theo danh sách tối đa 50 `RoomId` của trang và khoảng ngày giao, một lần gọi theo ngoại lệ có tên của DC-14, BR-M05-019), phòng bị giữ ở đêm D (VW-02 dạng theo danh sách phòng, tối đa 50 phòng) và thông tin đơn (VW-04; VW-09 kèm `HotelId` của khách sạn đang chọn) chỉ của các nhóm tầng đang mở; đọc thêm phòng ngoài tập cho thuê còn đơn mở và phòng-đơn của chúng (BR-M05-106) | Tính trạng thái hiển thị và ô đếm (BR-M05-004, BR-M05-005, BR-M05-006, BR-M05-007, BR-M05-008, BR-M05-009, BR-M05-010, BR-M05-011, BR-M05-012, BR-M05-013) |
| 3 | Hệ thống | Hiện bảy ô đếm, hàng công suất, khối Chưa gán phòng cùng các nhóm khu, tầng theo giá trị mặc định: ngày đầu là D trừ 5 ngày, khoảng 31 ngày, mọi loại phòng, năm ô trạng thái nền bật, ô Bẩn tắt, màu Theo đoàn, hiển thị Đầy đủ, chỉ nhóm tầng đầu tiên được mở; có phòng ngoài tập cho thuê còn đơn mở thì hiện thêm nhóm riêng của chúng (BR-M05-106) | Lưới có khối Chưa gán phòng, các nhóm khu và tầng, hàng công suất (BR-M05-018, BR-M05-021, BR-M05-022, BR-M05-025, BR-M05-026, BR-M05-027, BR-M05-028, BR-M05-076) |
| 4 | Người dùng | Mở hoặc thu gọn một nhóm khu hoặc nhóm tầng; cuộn tới cuối nhóm đang mở | Nhóm mở nạp phòng và phòng-đơn của nhóm, mỗi lần 50 phòng; cuộn tới cuối nạp thêm 50 phòng; nhóm thu gọn không tải dữ liệu phòng (BR-M05-076) |
| 5 | Người dùng | Gõ vào ô Tìm phòng và chọn một kết quả | Tự mở nhóm khu và nhóm tầng chứa phòng, nạp trang chứa phòng và cuộn tới hàng phòng (BR-M05-077) |
| 6 | Người dùng | Đổi ô lọc, loại phòng, màu, kiểu hiển thị, khoảng xem hoặc ngày đầu, hoặc bấm Tìm kiếm | Hệ thống nạp lại các nhóm đang mở và vẽ lại; ô đếm và hàng công suất không đổi khi chỉ bật hoặc tắt ô lọc trạng thái (BR-M05-023, BR-M05-024) |
| 7 | Người dùng | Di chuột vào một thanh đơn | Hiện tooltip (BR-M05-029) |
| 8 | Người dùng | Bấm một thanh đơn | Mở hộp thoại sửa đơn của MOD-06; khi hộp thoại đóng, Lịch nạp lại các nhóm đang mở (BR-M05-030) |
| 9 | Người dùng | Nhấp đúp tên phòng ở hàng phòng | Mở hộp thoại cập nhật trạng thái buồng phòng của M05-F03 (BR-M05-033) |
| 10 | Người dùng | Bấm Thêm mới | Mở form tạo đơn theo hạng phòng của MOD-06 (BR-M05-034) |
| 11 | Hệ thống | Đọc dữ liệu bị lỗi | Hiện "Không tải được sơ đồ phòng"; không hiện số liệu sai; lần nạp tự động bị lỗi thì giữ nguyên dữ liệu đang hiện |

Luồng LF-M05-02: Xem Bảng phòng theo tầng.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Mở Bảng phòng với khách sạn đã chọn | Hệ thống đọc D từ VW-01; chưa có thì hiện "Khách sạn chưa có ngày hệ thống" (BR-M05-003) |
| 2 | Hệ thống | Đọc ô đếm cho cả khách sạn; đọc dữ liệu của các nhóm tầng đang mở như bước 2 của LF-M05-01 | Tính trạng thái hiển thị của từng phòng tại D (BR-M05-004, BR-M05-012) |
| 3 | Hệ thống | Hiện mười hai ô đếm, lưới ô phòng nhóm theo khu và tầng (chỉ nhóm tầng đầu tiên được mở), nhóm phòng ngoài tập cho thuê còn đơn mở khi có (BR-M05-106), chú giải màu | Mặc định bật năm ô trạng thái nền, mọi ô buồng phòng và ô Cần dọn gấp tắt (BR-M05-035, BR-M05-036, BR-M05-037, BR-M05-039) |
| 4 | Người dùng | Mở hoặc thu gọn một nhóm; gõ vào ô Tìm phòng | Nhóm mở nạp phòng, mỗi lần 50 phòng; chọn kết quả tìm thì tự mở nhóm chứa phòng (BR-M05-035) |
| 5 | Người dùng | Bật hoặc tắt ô đếm, đổi khu vực, tầng, loại phòng, hoặc gõ mã đặt phòng | Hệ thống lọc lại lưới; ô đếm không đổi khi chỉ bật hoặc tắt ô lọc hay gõ mã đặt phòng (BR-M05-037, BR-M05-081) |
| 6 | Người dùng | Bấm một ô phòng | Hiện bảng chi tiết phòng, họ tên khách đọc VW-21 một lần (BR-M05-040, BR-M05-111) |
| 7 | Người dùng | Bấm Mở đơn trong bảng chi tiết | Mở hộp thoại sửa đơn của MOD-06 cho phòng-đơn đã chọn; khi đóng, Bảng phòng nạp lại (BR-M05-041) |
| 8 | Người dùng | Bấm Đổi trạng thái buồng phòng trong bảng chi tiết | Mở hộp thoại của M05-F03 (LF-M05-03) |
| 9 | Người dùng | Chọn nhiều ô phòng rồi bấm Đặt trạng thái buồng phòng ở thanh thao tác | Mở hộp thoại cập nhật nhiều phòng của M05-F03 (LF-M05-10, BR-M05-082) |
| 10 | Người dùng | Bật Chế độ gọn | Danh sách một cột của phòng thuộc khu hoặc tầng đã chọn, có nút đổi nhanh (BR-M05-083, BR-M05-088) |
| 11 | Hệ thống | Đọc dữ liệu bị lỗi | Hiện "Không tải được bảng phòng"; không hiện số liệu sai |

Luồng LF-M05-03: Cập nhật trạng thái buồng phòng bằng tay.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Nhấp đúp tên phòng ở Lịch phòng, hoặc bấm Đổi trạng thái buồng phòng ở Bảng phòng | Hệ thống nạp lại `Room` mới nhất theo `Id`; phòng không còn hoặc đã ngừng sử dụng thì báo "Dữ liệu không tồn tại" |
| 2 | Hệ thống | Mở hộp thoại | Hiện mã phòng, loại phòng, khu vực, tầng (chỉ đọc); ô chọn Trạng thái buồng phòng mang giá trị hiện tại; ô Ghi chú buồng phòng; danh sách nhãn Ghi chú nâng cao của phòng (chỉ đọc); dòng "Cập nhật lần cuối lúc [`HousekeepingUpdatedAt`]" khi cột có giá trị |
| 3 | Người dùng | Đổi trạng thái hoặc ghi chú rồi bấm Lưu | Hệ thống kiểm ô chọn bắt buộc và ghi chú không quá 500 ký tự (BR-M05-043, BR-M05-045) |
| 4 | Hệ thống | Mở giao dịch TX-12: lấy khoá độc quyền hàng `Room`; kiểm phòng chưa ngừng sử dụng | Phòng đã ngừng sử dụng: chặn, hiện "Phòng đã ngừng sử dụng, không cập nhật được" (BR-M05-046); chờ khoá `Room` quá CF-31 giây cộng 5 giây: `ERR-BUSY`, hiện "Hệ thống đang đóng ngày, thử lại sau ít phút", giữ hộp thoại, không ghi gì (BR-M05-105) |
| 5 | Hệ thống | So trạng thái và ghi chú người dùng chọn với giá trị đang lưu | Cả hai trùng: hiện "Không có thay đổi", đóng hộp thoại, không ghi, không phát sự kiện, không đổi `HousekeepingUpdatedAt` (BR-M05-047) |
| 6 | Hệ thống | Trạng thái người dùng chọn khác giá trị đang lưu và giá trị đang lưu khác `ExpectedHousekeepingStatus` | Từ chối bằng `ERR-STATE`, hiện "Trạng thái buồng phòng đã bị thay đổi bởi người khác hoặc hệ thống. Hãy tải lại rồi cập nhật lại.", giữ hộp thoại (BR-M05-046) |
| 7 | Hệ thống | Ghi `HousekeepingStatus` và `HousekeepingNote` trong giao dịch TX-12; khi `HousekeepingStatus` đổi giá trị thì ghi `HousekeepingUpdatedAt` | Core ghi nhật ký (BR-M05-016); không ghi `UpdatedDate`, `UpdatedUser` của `Room` (BR-M05-053, BR-M05-089) |
| 8 | Hệ thống | `HousekeepingStatus` đã đổi | Ghi EV-16 vào `EventOutbox` trong cùng giao dịch (BR-M05-048) |
| 9 | Hệ thống | Sau khi ghi | Đóng hộp thoại và nạp lại màn hình đang mở |
| 10 | Người dùng | Ở chế độ gọn bấm một nút đổi nhanh trên hàng phòng | Bỏ bước 1 đến bước 3: không mở hộp thoại; `ExpectedHousekeepingStatus` là giá trị đang hiện ở hàng; chạy từ bước 4; không đổi `HousekeepingNote`; kết quả hiện ngay ở hàng (BR-M05-088) |

Luồng LF-M05-04: Tạo đơn kéo thả cho khách vãng lai.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Kéo chọn hoặc bấm một ô ngày trống ở hàng phòng của Lịch phòng; tuỳ chọn thêm phòng khác cùng khoảng ngày | Giao diện kiểm từng ô theo BR-M05-058; ô không đạt thì hiện lý do và không vào danh sách chọn; không có ô nào đạt thì không mở hộp thoại (BR-M05-094) |
| 2 | Hệ thống | Mở hộp thoại tạo đơn kéo thả | Điền sẵn các phòng đã chọn, loại phòng của từng phòng, ngày nhận, ngày trả, giờ chuẩn, số người lớn (BR-M05-057, BR-M05-064, BR-M05-094) |
| 3 | Người dùng | Nhập người đặt (họ tên, điện thoại hoặc email), tìm và chọn đối tác của khách sạn đang chọn, hình thức thanh toán, các trường còn lại | Nút lưu khoá khi form chưa hợp lệ (BR-M05-060, BR-M05-061, BR-M05-062, BR-M05-063, BR-M05-065, BR-M05-100) |
| 4 | Người dùng | Bấm Lưu, hoặc Lưu và mở đơn | Giao diện sinh `RequestId` (DC-08), khoá nút trong lúc xử lý (BR-M05-070) |
| 5 | Hệ thống | Gọi CMD-01 ở chế độ theo phòng với `HotelId`, danh sách `RoomId`, đối tác (cùng `HotelId` với đơn, INV-37), `RentalType`, hình thức thanh toán, người đặt, khoảng ngày, số khách, giá thủ công nếu có cùng mọi trường còn lại của BR-M05-066 | MOD-06 kiểm người đặt (BR-M05-100), chạy GATE-01 và TX-01 (khoá `Room` theo mã tăng dần) (BR-M05-066) |
| 6 | Hệ thống | Một phòng trùng lịch, có khoá hiệu lực, hoặc vừa bị giữ bởi đơn khác; hoặc số phòng-đơn của đơn vượt CF-10 | Nhận `ERR-ROOM` hoặc `ERR-LIMIT`; hiện nguyên thông điệp do MOD-06 trả về; không tạo đơn nào; giữ hộp thoại; nạp lại Lịch ở nền (BR-M05-067, BR-M05-094) |
| 6A | Hệ thống | Người đặt thiếu cả điện thoại và email, hoặc điện thoại hay email sai định dạng (lệnh gọi thẳng, hoặc giao diện chưa kiểm kịp) | Nhận lỗi nhập của MOD-06 với "Hãy nhập điện thoại hoặc email của người đặt" hoặc thông điệp định dạng; hiện nguyên thông điệp; không tạo đơn nào; giữ hộp thoại và dữ liệu đã nhập (BR-M05-100) |
| 6B | Hệ thống | Mã đặt phòng trực tuyến `OnlineCode` đã gắn với đơn khác của khách sạn | Nhận lỗi nhập của MOD-06 (quy tắc kiểm trùng mã đặt phòng trực tuyến, không phải mã xung đột chung) với "Mã đặt phòng trực tuyến [mã] đã gắn với đơn [BookingReference]. Nhập mã khác hoặc để trống."; hiện nguyên thông điệp, đánh dấu lỗi ở ô `OnlineCode`; không tạo đơn nào; giữ hộp thoại và dữ liệu đã nhập (BR-M05-101) |
| 6C | Hệ thống | CMD-01 trả `ERR-BUSY` vì Đóng ngày đang giữ khoá quá hạn chờ | Hiện "Hệ thống đang đóng ngày, thử lại sau ít phút"; không tạo đơn nào; giữ hộp thoại và dữ liệu đã nhập; nút Lưu mở lại để bấm lại sau ít phút (BR-M05-105) |
| 7 | Hệ thống | Thuê ngày thiếu giá một đêm và không có giá thủ công của đêm đó; hoặc thuê giờ mà VW-08 trả `THIEU_MOC_GIO` (chưa có bảng giá giờ cho loại phòng và nhóm nguồn khách của đơn) | Nhận lỗi chặn của MOD-06: thuê ngày nêu các ngày thiếu giá (GAP-02); thuê giờ có thông điệp "Chưa có bảng giá giờ cho [tên loại phòng], [tên nhóm nguồn khách]. Thêm bảng giá giờ ở Bảng giá hoặc chọn thuê theo ngày." hiện nguyên văn; giữ hộp thoại và dữ liệu đã nhập; không tạo gì (BR-M05-069) |
| 8 | Hệ thống | Tạo thành công | MOD-06 tạo `Reservation` và một `ReservationRoom` Booked có `RoomId` cho mỗi phòng đã chọn, cấp `BookingReference`, phát EV-01 và EV-02; MOD-05 hiện "Đã tạo đơn [BookingReference]" (BR-M05-066, BR-M05-072, BR-M05-073) |
| 9 | Hệ thống | Người dùng bấm Lưu | Đóng hộp thoại, nạp lại Lịch (BR-M05-071) |
| 10 | Hệ thống | Người dùng bấm Lưu và mở đơn | Đóng hộp thoại, nạp lại Lịch, mở hộp thoại sửa đơn của MOD-06 cho đơn vừa tạo (BR-M05-071) |
| 11 | Hệ thống | Gửi lại lệnh cùng `RequestId` | Nhận `ERR-DUP`: trả kết quả của lần đầu, không tạo đơn thứ hai (BR-M05-070); `ERR-BUSY` không lưu theo `RequestId` nên gửi lại sau đó vẫn chạy được (BR-M05-105) |

Luồng LF-M05-05: Đặt Dirty khi nhận EV-08 đồng bộ.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Hệ thống | MOD-06 phát EV-08 đồng bộ trong giao dịch Check-out (TX-04, XF-10 bước 5); MOD-05 nhận | Bộ xử lý chạy trong cùng giao dịch (BR-M05-049) |
| 2 | Hệ thống | Đọc `Room` theo `RoomId` của sự kiện và đối chiếu `HotelId` của phong bì với `HotelId` của phòng | Không khớp hoặc không có phòng: bộ xử lý trả lỗi (bước 6) |
| 3 | Hệ thống | `Room.HousekeepingUpdatedAt` có giá trị sau giờ rời thực (`ActualCheckOutTime` mang trong sự kiện) | Không ghi, không phát EV-16, trả thành công; giữ trạng thái nhân viên đã đặt (BR-M05-049) |
| 4 | Hệ thống | `HousekeepingUpdatedAt` trống hoặc không sau giờ rời thực: ghi `HousekeepingStatus` bằng Dirty (0), bất kể giá trị hiện tại, không dùng so sánh trạng thái cũ; ghi `HousekeepingUpdatedAt` bằng `ActualCheckOutTime` của sự kiện (SM-04) | Phòng đã Dirty thì không ghi thêm và vẫn thành công |
| 5 | Hệ thống | Giá trị đã đổi | Ghi EV-16 vào `EventOutbox` trong cùng giao dịch, mang phòng, trạng thái cũ, trạng thái mới (BR-M05-048); core ghi nhật ký (BR-M05-016) |
| 6 | Hệ thống | Bộ xử lý lỗi (phòng không tồn tại, không cùng khách sạn, lỗi ghi) | Bộ xử lý trả lỗi cho MOD-06: giao dịch Check-out hoàn tác, Check-out không thành công (TX-04) |
| 7 | Hệ thống | Thành công | Không đổi `HousekeepingNote`; Bảng phòng và Lịch thấy phòng Dirty ở lần nạp kế tiếp (BR-M05-017) |

Luồng LF-M05-06: Đặt Dirty cho phòng cũ khi nhận EV-04 đồng bộ.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Hệ thống | MOD-06 phát EV-04 đồng bộ trong giao dịch Đổi phòng (TX-02, XF-09 bước 5) sau khi `RoomId` đã đổi; MOD-05 nhận | Mang `ReservationRoom`, phòng cũ, phòng mới, thời điểm; TX-02 đã khoá hàng `Room` của hai phòng theo mã tăng dần (BR-M05-050) |
| 2 | Hệ thống | Đọc `Room` của phòng cũ và đối chiếu `HotelId` của phong bì | Không khớp hoặc không có phòng: bộ xử lý trả lỗi (bước 5) |
| 3 | Hệ thống | Ghi `HousekeepingStatus` của phòng cũ bằng Dirty (0), bất kể giá trị hiện tại (kể cả DoNotDisturb), và ghi `HousekeepingUpdatedAt`; phòng mới không đổi | Phòng cũ đã Dirty thì không ghi thêm và vẫn thành công (BR-M05-050) |
| 4 | Hệ thống | Giá trị đã đổi | Ghi EV-16 vào `EventOutbox` trong cùng giao dịch; core ghi nhật ký (BR-M05-048, BR-M05-016) |
| 5 | Hệ thống | Bộ xử lý lỗi | Đổi phòng không thành công: toàn bộ giao dịch TX-02 hoàn tác, phòng-đơn vẫn ở phòng cũ |

Luồng LF-M05-07: Làm mới hiển thị khi MOD-05 không nhận sự kiện.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Hệ thống | MOD-06 phát EV-02, EV-03, EV-09, EV-20, EV-25 hoặc EV-28 và MOD-02 phát EV-21; MOD-05 KHÔNG là bên nhận | MOD-05 không có bộ xử lý và không ghi dữ liệu (BR-M05-093) |
| 2 | Hệ thống | Lần nạp tự động, lần nạp sau thao tác của người dùng hoặc lần nạp khi mở nhóm đọc VW-02, VW-03, VW-07 của đúng `HotelId` | Cơ chế nạp lại: [CẦN XÁC NHẬN: OQ-M05-001] |
| 3 | Hệ thống | Tính lại trạng thái hiển thị từ dữ liệu hiện hành | Trạng thái hiển thị luôn tính lại từ dữ liệu (BR-M05-004, BR-M05-017), nên bỏ sót một sự kiện chỉ làm hiển thị chậm tới lần nạp kế tiếp, không làm sai dữ liệu |

Luồng LF-M05-08: Trả trạng thái buồng phòng khi nhận EV-27 đồng bộ.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Hệ thống | MOD-06 phát EV-27 đồng bộ trong giao dịch hoàn tác Check-out (TX-04, XF-27 bước 4); MOD-05 nhận | Bộ xử lý chạy trong cùng giao dịch, dưới khoá độc quyền `Room` của TX-04 (BR-M05-090) |
| 2 | Hệ thống | Đọc `Room` theo `RoomId` của sự kiện và đối chiếu `HotelId` của phong bì | Không khớp hoặc không có phòng: bộ xử lý trả lỗi (bước 6) |
| 3 | Hệ thống | `Room.HousekeepingUpdatedAt` trống hoặc không sau `ActualCheckOutTime` mà EV-27 mang, và `PrevHousekeepingStatus` khác `HousekeepingStatus` hiện tại | Ghi `HousekeepingStatus` bằng `PrevHousekeepingStatus` và `HousekeepingUpdatedAt` bằng `ActualCheckOutTime` (BR-M05-090) |
| 4 | Hệ thống | `HousekeepingUpdatedAt` sau `ActualCheckOutTime` (đã có cập nhật sau Check-out), hoặc `PrevHousekeepingStatus` bằng giá trị hiện tại | Không ghi, không phát EV-16, trả thành công |
| 5 | Hệ thống | Giá trị đã đổi | Ghi EV-16 vào `EventOutbox` trong cùng giao dịch (BR-M05-048); core ghi nhật ký |
| 6 | Hệ thống | Bộ xử lý lỗi | Hoàn tác Check-out không thành công (TX-04): phòng-đơn vẫn Checkout |

Luồng LF-M05-09: Đặt Dirty cho phòng đang ở khi nhận EV-10 (CF-27 bật).

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Hệ thống | MOD-11 đóng ngày; `EventOutbox` giao EV-10 cho MOD-05 (không đồng bộ) | Mang mã `NightAuditLog` và ngày vừa đóng; người đóng và thời điểm đóng ở phong bì (DC-10) |
| 2 | Hệ thống | Kiểm `EventId` trong `EventInbox` | Đã xử lý thì bỏ qua (CR-12) |
| 3 | Hệ thống | Đọc CF-27 của khách sạn trong phong bì qua VW-07 | CF-27 tắt (khách sạn chủ động tắt, mặc định là Bật từ hợp đồng 0.4.46): bỏ qua, không ghi gì, đánh dấu đã xử lý |
| 4 | Hệ thống | CF-27 bật: lập danh sách phòng có phòng-đơn Checkin với ngày trả sau ngày vừa đóng (VW-03 phân trang theo DC-14); loại phòng DoNotDisturb, phòng đã Dirty, phòng có `HousekeepingUpdatedAt` sau thời điểm của phong bì và phòng có phòng-đơn Checkin mà `ActualCheckInTime` (VW-03) sau thời điểm của phong bì | Danh sách phòng cần đặt Dirty; cập nhật của nhân viên trong ngày mới không bị ghi đè (BR-M05-091) |
| 5 | Hệ thống | Với mỗi phòng theo mã tăng dần, mỗi đợt CF-11 phòng: một giao dịch TX-12 ghi `HousekeepingStatus` bằng Dirty (0) và `HousekeepingUpdatedAt` | Giá trị đã đổi thì ghi EV-16 (BR-M05-048) và nhật ký (BR-M05-016) |
| 6 | Hệ thống | Một phòng lỗi | Ghi nhận lỗi và tiếp tục phòng khác; bộ xử lý trả lỗi ở cuối để cơ chế giao ít nhất một lần chạy lại; phòng đã Dirty bị bỏ qua nên chạy lại không ghi hai lần (BR-M05-091) |

Luồng LF-M05-10: Cập nhật trạng thái buồng phòng nhiều phòng (lô).

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Ở Bảng phòng chọn từ một phòng trở lên bằng ô chọn từng phòng hoặc Chọn tất cả theo bộ lọc; hoặc ở hộp thoại đơn của MOD-06 chọn loại thao tác cập nhật buồng phòng cho từ một phòng-đơn trở lên | Thanh thao tác hiện số phòng đã chọn; chọn từ hộp thoại đơn thì tối đa CF-10 phòng-đơn của đơn, chọn ở Bảng phòng không bị chặn và tự chia thành nhiều lô tối đa CF-10 phòng, mỗi lô chạy theo lô con CF-11 phòng (BR-M05-082, BR-M05-086) |
| 2 | Người dùng | Bấm Đặt trạng thái buồng phòng, chọn trạng thái đích, bấm Xác nhận | Giao diện sinh `RequestId` mới, ghi `ExpectedDate` bằng ngày hệ thống D và `ExpectedHousekeepingStatus` của từng phòng bằng giá trị đang hiện (với Chọn tất cả theo bộ lọc: giá trị đọc ở lúc bấm Chọn tất cả, kể cả phòng chưa nạp, BR-M05-086); khoá nút trong lúc xử lý |
| 3 | Hệ thống | Tạo lô (SM-09, Đang chạy; tập lớn hơn CF-10 phòng thì máy chủ chia thành nhiều lô tối đa CF-10 phòng, mỗi lô mang mã chống lặp (`RequestId` của lần xác nhận, số thứ tự lô), chạy lần lượt; BR-M05-107) và chạy theo mã phòng tăng dần, theo lô con CF-11 phòng | Mỗi dòng một giao dịch TX-12 (TX-16); dòng của lô là phòng (DC-13) |
| 4 | Hệ thống | Mỗi dòng: đọc lại ngày hệ thống; lấy khoá độc quyền hàng `Room`; kiểm phòng chưa ngừng sử dụng | Ngày lệch `ExpectedDate`: dừng lô, dòng chưa chạy ghi "Chưa xử lý (ERR-DAY)"; phòng ngừng sử dụng: Bỏ qua kèm lý do; chờ khoá `Room` quá CF-31 giây cộng 5 giây: dòng Lỗi mã `ERR-BUSY`, Thử lại được, lô không dừng (BR-M05-105) |
| 5 | Hệ thống | Phòng đã ở trạng thái đích | Bỏ qua kèm lý do "Không có thay đổi"; không ghi, không phát EV-16 |
| 6 | Hệ thống | Giá trị đang lưu khác `ExpectedHousekeepingStatus` và khác trạng thái đích | Lỗi `ERR-STATE`, không ghi; các dòng khác vẫn chạy |
| 7 | Hệ thống | Ghi `HousekeepingStatus` và `HousekeepingUpdatedAt`; ghi EV-16 mang `BatchId` vào `EventOutbox` | Dòng Đã xử lý; core ghi nhật ký (BR-M05-016) |
| 8 | Hệ thống | Mọi dòng đã có kết quả hoặc lô dừng | Trạng thái Hoàn tất, Hoàn tất có lỗi hoặc Dừng do `ERR-DAY` (SM-09); phát EV-26 (mỗi lần lô sang trạng thái cuối, kể cả sau Thử lại); hiện bảng kết quả từng phòng (BR-M05-087) |
| 9 | Người dùng | Bấm Thử lại dòng lỗi | Chỉ dòng Lỗi chạy lại từ bước 3 với `ExpectedHousekeepingStatus` là giá trị đang hiện trong bảng kết quả; chạy trong chính `BatchOperation` của lô (kết quả mới thay kết quả Lỗi, lô tính lại trạng thái cuối và phát EV-26 mới ở bước 8) |
| 10 | Hệ thống | Gửi lại lệnh lô cùng `RequestId` | Trả bảng kết quả hiện có và chỉ xử lý dòng chưa có kết quả cùng mọi lô chưa tạo của lần xác nhận (DC-08); không chạy lại dòng Lỗi đã có kết quả; `ERR-BUSY` và `ERR-DAY` không lưu theo `RequestId` (BR-M05-107) |
| 11 | Người dùng | Lô Dừng do `ERR-DAY`: xem ngày hệ thống mới rồi bấm Tiếp tục (`M05-F03-RESUME_BULK`) | Hộp xác nhận nêu ngày hệ thống mới và số dòng "Chưa xử lý (ERR-DAY)"; sau khi xác nhận lô sang Đang chạy với `ExpectedDate` là ngày mới, chạy tiếp chỉ các dòng "Chưa xử lý (ERR-DAY)" với `ExpectedHousekeepingStatus` là giá trị đang hiện; dòng đã có kết quả không chạy lại (BR-M05-108) |

Luồng LF-M05-11: Trả kết quả kiểm NA-35 (khoá phòng quá hạn) khi đóng ngày.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | MOD-11 | Người dùng bấm Đóng ngày; MOD-11 chạy GATE-05 (XF-13 bước 2) và gọi kiểm NA-35 của MOD-05, truyền `HotelId`, ngày D và ngữ cảnh của lệnh | MOD-05 nhận; `HotelId` của ngữ cảnh khác khách sạn đang làm việc thì từ chối (BR-M05-001, BR-M05-099) |
| 2 | MOD-05 | Một lần đọc VW-07 theo khách sạn (không gọi từng phòng): khoá loại OutOfOrder (0) chưa đóng có `IsOverdue` true của phòng thuộc tập hiển thị (BR-M05-002), kèm mã phòng, tầng, `Type`, `Reason`, `StartDate`, `PlannedEndDate`, `CreatedUser`, `CreatedDate` | Chỉ đọc, không khoá, không ghi (BR-M05-097, BR-M05-099) |
| 3 | MOD-05 | Không có khoá nào thoả điều kiện | Trả đúng một dòng kết quả: NA-35, MOD-05, trạng thái Đạt, tổng 0, thời gian chạy tính bằng mili giây; không có vướng (BR-M05-098) |
| 4 | MOD-05 | Có từ một khoá thoả điều kiện | Trả dòng kết quả trạng thái Cảnh báo, tổng số vướng, tối đa 200 dòng chi tiết nhóm theo tầng, bảng đếm theo `ActorUser` (tối đa 20 người) và đường dẫn xem đầy đủ có phân trang; mỗi vướng mang mã `KHOA_PHONG_QUA_HAN`, `ActorUser`, `ActedAt`, `FixLink` (BR-M05-098) |
| 5 | MOD-11 | Gộp kết quả với các kiểm khác theo module; đếm vướng của NA-35 vào `WarningCount`; người đóng ngày đọc và xác nhận | Không chặn đóng ngày (BR-M05-099) |
| 6 | MOD-11 | Kiểm trả lỗi, quá CF-12 giây hoặc quá thời hạn tổng CF-31 giây; hoặc không có dòng kết quả của cặp (NA-35, MOD-05) | MOD-11 ghi vướng Chặn `KIEM_TRA_LOI`, `QUA_THOI_GIAN` hoặc `KIEM_TRA_KHONG_DANG_KY`; MOD-05 không ghi gì và không tự hạ mức (BR-M05-097, BR-M05-099) |


