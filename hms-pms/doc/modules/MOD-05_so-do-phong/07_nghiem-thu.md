---
part_of: MOD-05
file: 07_nghiem-thu.md
kind: acceptance
read_first: 00_index.md
---
## 7. Điều kiện nghiệm thu

| Mã | Cho trước | Khi | Thì | Quy tắc liên quan |
|---|---|---|---|---|
| AC-M05-001 | Người dùng đang làm việc với khách sạn A; phòng 501 thuộc khách sạn B | Gọi trực tiếp API Lịch phòng, Bảng phòng, cập nhật buồng phòng hoặc tạo đơn kéo thả với `RoomId` của phòng 501, không qua giao diện | Máy chủ từ chối, không trả dữ liệu và không ghi gì | BR-M05-001 |
| AC-M05-002 | Khách sạn có phòng 101 (`Status` true, khu vực loại Hotel), phòng 102 (`Status` false), phòng 201 thuộc khu vực loại SPA | Mở Lịch phòng và Bảng phòng | Chỉ phòng 101 hiện; ô Tổng không đếm phòng 102 và 201 | BR-M05-002 |
| AC-M05-003 | Khách sạn chưa có dòng ngày hệ thống | Mở Lịch phòng, Bảng phòng hoặc hộp thoại tạo đơn kéo thả | Hiện "Khách sạn chưa có ngày hệ thống" thay cho sơ đồ; mọi nút ghi khoá | BR-M05-003 |
| AC-M05-004 | Ngày hệ thống D là 2026-11-14 trong khi đồng hồ đã qua 00:30 của 2026-11-15 | Mở Lịch phòng | Trạng thái và ô đếm tính theo D là 2026-11-14, không theo ngày đồng hồ | BR-M05-003 |
| AC-M05-005 | Phòng 101 có khoá hiệu lực tại D (loại OutOfOrder; VW-07: `EffectiveFrom` không sau D, `EffectiveTo` trống hoặc sau D) và `HousekeepingStatus` Dirty | Mở Lịch phòng | Phòng 101 hiện Hỏng; ô Hỏng tăng 1; ô Tổng và ô Bẩn không đếm phòng 101; không có huy hiệu buồng phòng | BR-M05-004, BR-M05-005, BR-M05-010, BR-M05-011, BR-M05-012 |
| AC-M05-006 | Phòng 102 có phòng-đơn Checkin với ngày trả bằng D | Mở Lịch phòng | Phòng 102 hiện Sắp trả và không đếm vào ô Đang ở | BR-M05-006 |
| AC-M05-007 | Phòng 103 có phòng-đơn Checkin với ngày trả D cộng 2 | Mở Lịch phòng | Phòng 103 hiện Đang ở | BR-M05-007 |
| AC-M05-008 | Phòng 104 có phòng-đơn Booked với ngày nhận D và ngày trả D cộng 1 | Mở Lịch phòng | Phòng 104 hiện Đã đặt | BR-M05-008 |
| AC-M05-009 | Phòng 105 có phòng-đơn Booked với ngày nhận D trừ 1, ngày trả D cộng 2, chưa Check-in | Mở Lịch phòng | Phòng 105 hiện Đã đặt, không hiện Trống (bản cũ hiện Trống) | BR-M05-008 |
| AC-M05-010 | Phòng 106 chỉ có phòng-đơn Booked với ngày nhận D cộng 3 | Mở Lịch phòng | Phòng 106 hiện Trống | BR-M05-008, BR-M05-009 |
| AC-M05-011 | Phòng 107 có phòng-đơn Checkin với ngày trả D và phòng-đơn Booked với ngày nhận D | Mở Lịch phòng | Phòng 107 hiện Sắp trả, không đếm vào ô Đã đặt; ô Tổng không đổi | BR-M05-006, BR-M05-008 |
| AC-M05-012 | Tập hiển thị có 12 phòng: 2 Hỏng, 3 Trống, 4 Đang ở, 1 Đã đặt, 2 Sắp trả | Mở Lịch phòng | Trống 3, Đang ở 4, Đã đặt 1, Sắp trả 2, Hỏng 2, Tổng 10; Trống cộng Đang ở cộng Đã đặt cộng Sắp trả bằng Tổng; Tổng cộng Hỏng bằng 12 | BR-M05-010 |
| AC-M05-013 | Phòng đang ở có `HousekeepingStatus` Dirty | Mở Lịch phòng | Ô Đang ở tăng 1 và ô Bẩn tăng 1; phòng hiện Đang ở kèm huy hiệu Bẩn | BR-M05-011, BR-M05-012 |
| AC-M05-014 | Năm phòng Trống có `HousekeepingStatus` lần lượt Dirty, Cleaning, Clean, Inspected, DoNotDisturb | Mở Bảng phòng | Năm ô có nhãn Bẩn, Đang dọn, Trống sạch, Đã kiểm, Không làm phiền; cả năm phòng đều tính vào ô Trống | BR-M05-009, BR-M05-012 |
| AC-M05-015 | VW-02 báo phòng 108 bị giữ ở đêm D bởi một phòng-đơn Booked | Mở Lịch phòng | Phòng 108 không hiện Trống; MOD-05 không dùng phép tính khả dụng riêng | BR-M05-013 |
| AC-M05-016 | Người dùng lần lượt tạo một đơn kéo thả và cập nhật một trạng thái buồng phòng | Đối chiếu các lần ghi dữ liệu | MOD-05 chỉ ghi ba cột `Room.HousekeepingStatus`, `Room.HousekeepingNote` và `Room.HousekeepingUpdatedAt`; `Reservation` và `ReservationRoom` do MOD-06 ghi qua CMD-01; không có lần ghi nào của MOD-05 vào `RoomBlock`, `RoomAdvancedNote`, `RoomMoveHistory` | BR-M05-014 |
| AC-M05-017 | Phòng-đơn có khách với số giấy tờ | Mở bảng chi tiết phòng ở Bảng phòng và tooltip ở Lịch phòng | Chỉ hiện họ tên khách; không màn hình nào hiện số giấy tờ | BR-M05-015 |
| AC-M05-018 | Người dùng cập nhật buồng phòng một phòng, đặt trạng thái cho 3 phòng bằng một lô, tạo đơn kéo thả; Check-out làm phòng sang Dirty | Xem nhật ký thao tác của core | Mỗi thao tác có một dòng nhật ký mang `HotelId` và người thực hiện; mỗi phòng của lô có một dòng và lô có thêm một dòng tóm tắt kèm số dòng theo kết quả | BR-M05-016 |
| AC-M05-019 | Lịch phòng đang mở với một nhóm tầng mở và một nhóm tầng thu gọn, người dùng không thao tác | Lễ tân khác Check-in phòng 101 (nhóm mở) và phòng 201 (nhóm thu gọn); chờ tối đa 30 giây; sau đó mở nhóm của phòng 201 | Lịch tự nạp lại nhóm đang mở và phòng 101 hiện Đang ở mà người dùng không bấm gì; nhóm thu gọn không có yêu cầu nạp; khi mở nhóm của phòng 201 thì nạp và phòng 201 hiện Đang ở | BR-M05-017 |
| AC-M05-143 | Ngày hệ thống D; tập hiển thị 20 phòng không Hỏng; phòng 701 đã ngừng sử dụng (`Status` false) còn phòng-đơn Checkin ngày trả D cộng 1; phòng 702 thuộc `Zone` loại Kitchen còn phòng-đơn Booked từ D cộng 2 tới D cộng 3; phòng 703 đã ngừng sử dụng và không còn phòng-đơn Booked hay Checkin | Mở Lịch phòng và Bảng phòng; bấm thanh đơn của phòng 701 ở Lịch; thử kéo chọn ô ngày trống của phòng 702 ở Lịch; tìm nút Đổi trạng thái buồng phòng ở phòng 701 | Cả hai kiểu hiện nhóm "Phòng ngoài tập cho thuê còn đơn mở" gồm phòng 701 kèm chỉ báo "Phòng đã ngừng sử dụng, cần xếp lại" và phòng 702 kèm chỉ báo "Phòng thuộc khu vực không cho thuê, cần xếp lại"; không có phòng 703; chú thích "Phòng ngoài tập cho thuê còn đơn mở: 2"; ô Tổng vẫn 20 và mười hai ô đếm không đổi so với khi không có hai phòng này; hàng công suất lấy Giữ theo `HeldRooms` của VW-02 nên ngày D hiện Giữ lớn hơn 1 so với khi không có phòng 701 (phòng-đơn Checkin của phòng 701 giữ đêm D) và ngày D cộng 2 hiện Giữ lớn hơn 1 so với khi không có phòng 702 (phòng-đơn Booked của phòng 702 giữ đêm D cộng 2), còn Tổng của hai ngày đó không đổi; bấm thanh đơn mở hộp thoại sửa đơn của MOD-06; kéo chọn ô ở phòng 702 không mở hộp thoại tạo đơn; nhóm không có nút Đổi trạng thái buồng phòng | BR-M05-002, BR-M05-106, BR-M05-046, BR-M05-022 |

