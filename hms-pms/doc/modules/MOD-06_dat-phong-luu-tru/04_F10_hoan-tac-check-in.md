---
part_of: MOD-06
file: 04_F10_hoan-tac-check-in.md
kind: function
function: M06-F10
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F10.md]
---
### M06-F10 Hoàn tác Check-in

#### Mục đích
Cho lễ tân đưa một phòng-đơn vừa Check-in nhầm trở về Booked trong cùng ngày hệ thống, với điều kiện phòng-đơn không còn giao dịch hiệu lực nào ở mọi Folio của đơn (kể cả sổ quỹ chung), kèm lý do bắt buộc và nhật ký. Chức năng thực hiện luồng XF-25 trong ranh giới TX-03. Hoàn tác Check-out và hoàn tác Huỷ hoặc NoShow là các chức năng M06-F14 và M06-F15.

#### Tác nhân và tiền điều kiện
Lễ tân, và quản lý; cả hai cần mã `M06-F10-UNDO_CHECKIN` (hành động nhạy cảm, mục 12 của hợp đồng). Phạm vi `per_hotel`: khách sạn đã chọn, chọn rồi không đổi. Tiền điều kiện: phòng-đơn đang Checkin; lần Check-in diễn ra trong ngày hệ thống hiện tại; phòng-đơn không còn giao dịch hiệu lực ở mọi Folio của đơn (BR-M06-109); khách sạn có dòng `TimeSystem`.

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M06-F10-UNDO_CHECKIN | Mục "Hoàn tác Check-in" ở menu hành động của dòng phòng-đơn; hộp thoại hoàn tác: ô Lý do, nút Xác nhận hoàn tác | Đưa phòng-đơn Checkin về Booked trong cùng ngày hệ thống | Chỉ hiện khi phòng-đơn Checkin và `StatusDateSystem` bằng ngày hệ thống; nút Xác nhận khoá khi Lý do trống hoặc đang xử lý |
| - | Nút Huỷ trong hộp thoại hoàn tác | Đóng hộp thoại, không đổi gì | Luôn hiện trong hộp thoại |

#### Trường dữ liệu

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `ReservationRoomId` | int | có | phòng-đơn của khách sạn đã chọn, đang Checkin | dòng phòng-đơn đang chọn | BR-M06-109 |
| `UndoReason` (ô Lý do) | nvarchar | có | tối đa 500 ký tự sau khi cắt khoảng trắng đầu và cuối; trống sau khi cắt coi như trống, thông điệp "Lý do không được để trống"; ghi vào nhật ký thao tác và EV-25, không có cột riêng | trống | BR-M06-111, BR-M06-112 |
| `ExpectedStatus` | tinyint | có | bằng 3 Checkin | 3 | BR-M06-110 |
| `ExpectedRoomId` | int | có | phòng giao diện đã đọc | phòng lúc mở | BR-M06-110 |
| `ExpectedDate` | date | có | ngày hệ thống giao diện đã đọc lúc mở hộp thoại (VW-01); lệch ngày hệ thống đọc lại dưới khoá `TimeSystem` thì `ERR-DAY` (R9-06-06) | ngày hệ thống lúc mở | BR-M06-211 |
| `ReservationRoom.ActualCheckInTime` | datetime2 | không | xoá (trống) sau hoàn tác | trống | BR-M06-110 |
| `ReservationRoom.PrevStatusDateSystem`, `ReservationRoom.CheckInUndoCount` | date; int | có | `StatusDateSystem` khôi phục từ `PrevStatusDateSystem` theo BR-M06-212 và `PrevStatusDateSystem` về trống sau hoàn tác; `CheckInUndoCount` tăng 1 mỗi lần hoàn tác | `CheckInUndoCount` 0 | BR-M06-110 |
| `RequestId` | chuỗi định danh | có | duy nhất theo (`HotelId`, `RequestId`) | giao diện sinh mỗi lần bấm | BR-M06-007 |
| `ReservationRoom.Status` | tinyint | có | đổi từ 3 sang 1 Booked | - | BR-M06-110 |
| `ReservationRoom.StatusDateSystem` | date | có | khôi phục từ `PrevStatusDateSystem` (giá trị trước lần Check-in) | giá trị khôi phục | BR-M06-012, BR-M06-110 |
| `ReservationRoomPrice.Status` | tinyint | có | đồng bộ 1 theo phòng-đơn; các dòng giá và `RoomId` giữ nguyên | - | BR-M06-110 |
| `Reservation.Status` | tinyint | có | tính lại theo BR-M06-004 | - | BR-M06-110, BR-M06-114 |
| Dữ liệu của EV-25: mã `ReservationRoom`, `RoomId`, lý do, ngày hệ thống | int; int; nvarchar; date | có | chỉ thêm trường khi nâng cấp (CR-12) | - | BR-M06-112 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M06-001, BR-M06-002, BR-M06-003, BR-M06-004, BR-M06-005, BR-M06-006, BR-M06-007, BR-M06-008, BR-M06-009, BR-M06-010, BR-M06-011, BR-M06-012, BR-M06-013.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M06-109 | PHẢI | Hoàn tác Check-in chỉ khi đủ các điều kiện sau, kiểm theo thứ tự và dừng ở lỗi đầu tiên (GATE-12 với `Operation` hoàn tác Check-in). (1) Phòng-đơn đang Checkin và `StatusDateSystem` bằng ngày hệ thống hiện tại (lần Check-in diễn ra cùng ngày hệ thống, tính theo ngày hệ thống chứ KHÔNG theo đồng hồ: Check-in lúc 00:30 trước khi đóng ngày vẫn mang ngày hệ thống cũ, GAP-24, GAP-36). MOD-06 KHÔNG so phần ngày của `ActualCheckInTime` (giờ đồng hồ thật) với ngày hệ thống; vì Đổi phòng không ghi đè `StatusDateSystem` (BR-M06-012, BR-M06-071), khi phòng-đơn đang Checkin thì `StatusDateSystem` luôn là ngày hệ thống của lần Check-in. Sai thì chặn bằng `ERR-STATE`; ngày hệ thống đọc lại dưới khoá lệch `ExpectedDate` thì `ERR-DAY` (BR-M06-211). (1b) Còn trong thời hạn CF-48 phút kể từ `StatusChangedAt` (BR-M06-234, hợp đồng 0.4.46); quá hạn thì chặn mã vướng `QUA_THOI_HAN_HOAN_TAC`. (2) Lý do có giá trị sau khi cắt khoảng trắng đầu và cuối (hành động nhạy cảm); trống thì từ chối với "Lý do không được để trống", kể cả khi gọi thẳng không qua giao diện. (3) Phòng-đơn không còn giao dịch hiệu lực nào theo `UseReservationRoomId` ở MỌI Folio của đơn, kể cả sổ quỹ chung (tiền phòng và dịch vụ đã ghi PHẢI được huỷ trước bằng XF-08 của MOD-08), và số dư tương ứng bằng 0; MOD-06 đọc số giao dịch còn hiệu lực qua VW-06. Sai thì hiện "Phòng còn giao dịch chưa huỷ, vui lòng huỷ trước khi hoàn tác". | XF-25 bước 1 và 2; hợp đồng 0.4.40 (T37); GATE-12; GAP-21; SM-01 (dòng Checkin sang Booked); VW-06; mục 3.1 hợp đồng (MOD-06 đọc VW-06) |
| BR-M06-110 | PHẢI | Hoàn tác là một giao dịch TX-03 theo LF-M06-02: lấy khoá chia sẻ `TimeSystem`, khoá chia sẻ `Room`, khoá `Reservation` độc quyền, khoá `ReservationRoom`; so sánh-rồi-ghi Checkin sang Booked (`ExpectedStatus` 3 và `ExpectedRoomId`, lệch thì `ERR-STATE`; `ExpectedDate` lệch ngày hệ thống đọc lại dưới khoá chia sẻ `TimeSystem` thì `ERR-DAY`, BR-M06-211); kiểm lại điều kiện (1) và (3) của BR-M06-109 dưới khoá; khôi phục `StatusDateSystem` từ `PrevStatusDateSystem` theo BR-M06-212; xoá `ActualCheckInTime`; đặt `StatusChangedAt` về trống; tăng `CheckInUndoCount`; đồng bộ `ReservationRoomPrice.Status` về 1; tính lại `Reservation.Status` (BR-M06-004). Giữ nguyên `RoomId`, `CheckInTime`, mọi dòng giá và mọi dòng `ReservationRoomCustomer`; KHÔNG xoá dòng nào. Hoàn tác với Check-out cùng lúc cho đúng một kết quả hợp lệ. Hoàn tác KHÔNG chạy theo lô: làm từng phòng-đơn (INV-27). (OQ-M06-012 đã đóng ở hợp đồng 0.3.10: hoàn tác Check-in là XF-25, sự kiện EV-25, ranh giới TX-03.) | XF-25 bước 3; TX-03; SM-01; INV-11; INV-27; mục 7 hợp đồng; hợp đồng 0.4.44 (XF-25 bước 3) |
| BR-M06-111 | PHẢI | Hoàn tác Check-in là hành động nhạy cảm có mã riêng `M06-F10-UNDO_CHECKIN`: lý do bắt buộc, tối đa 500 ký tự; nhật ký ghi trước và sau (trạng thái Checkin và Booked, ngày hệ thống, lý do, người thực hiện, `HotelId`). Vai trò được dùng mã này do core cấu hình sau; giai đoạn 1 luồng phẳng (D12). | Mục 12 hợp đồng; GAP-21; CR-04; CR-13; D12 |
| BR-M06-112 | PHẢI | Trong cùng giao dịch TX-03 (BR-M06-110), ghi EV-25 (Check-in được hoàn tác) vào `EventOutbox` mang mã phòng-đơn, `RoomId`, lý do, ngày hệ thống (giao dịch lỗi thì không có sự kiện; bên nhận chạy sau commit, DC-18). MOD-05 hiển thị phòng ở trạng thái đã đặt khi đọc VW-02, VW-03 (MOD-05 không nhận EV-25); MOD-07 huỷ hồ sơ khai báo lưu trú chưa khai báo của phòng-đơn (hồ sơ đã khai báo thì MOD-07 giữ và ghi chú). MOD-14 KHÔNG nhận EV-25, nên không có thông báo nào gửi khi hoàn tác. | XF-25 bước 4; EV-25; SM-01 (cột Sự kiện) |
| BR-M06-113 | KHÔNG ĐƯỢC | Hoàn tác Check-in KHÔNG ĐƯỢC áp dụng cho phòng-đơn Checkout (dùng M06-F14), cho phòng-đơn Checkin của ngày hệ thống khác, hay cho phòng-đơn không Checkin. Hoàn tác KHÔNG huỷ giao dịch tiền (MOD-06 không ghi `Transaction`) và KHÔNG đổi `Room.HousekeepingStatus`. Sau khi ngày hệ thống đã đổi thì KHÔNG hoàn tác được. | GAP-21; GAP-43; BR-M06-011 |
| BR-M06-114 | PHẢI | Sau hoàn tác, đơn tính lại theo BR-M06-004: phòng-đơn này là phòng Checkin duy nhất và không có phòng Checkout thì đơn về Booked (thứ tự 3); còn phòng-đơn Checkin khác thì đơn vẫn Checkin (thứ tự 1). Phòng-đơn Booked có thể Check-in lại bằng M06-F05. | SM-01; INV-11 |
| BR-M06-211 | PHẢI | Hoàn tác Check-in mang `ExpectedDate` (ngày hệ thống người dùng đang thấy lúc mở hộp thoại, đọc VW-01) như hoàn tác Check-out (M06-F14) và hoàn tác Huỷ hoặc NoShow (M06-F15) (D91, R9-06-06). Trong TX-03 MOD-06 đã giữ khoá chia sẻ `TimeSystem` từ đầu nên đọc lại ngày hệ thống và điều kiện (1) của BR-M06-109 dưới khoá. Ngày hệ thống đọc lại lệch `ExpectedDate` (Đóng ngày commit giữa bước kiểm ngoài khoá ở bước 2 và bước ghi ở bước 6) thì `ERR-DAY` với thông điệp "Ngày hệ thống đã đổi từ [ngày cũ] sang [ngày mới]. Tải lại màn hình rồi làm lại.", không đổi gì: hoàn tác KHÔNG chạy sau khi ngày hệ thống đã đổi (BR-M06-113). Ngày hệ thống còn bằng `ExpectedDate` mà phòng-đơn không còn Checkin hoặc `StatusDateSystem` không bằng ngày hệ thống thì `ERR-STATE`. `ERR-DAY` khác `ERR-STATE` và `ERR-BUSY` (BR-M06-009). | XF-25; TX-03; DC-08; BR-M06-009; BR-M06-113 |
| BR-M06-212 | PHẢI | Giá trị `StatusDateSystem` sau hoàn tác Check-in (D91, R9-06-24 mục a). MOD-06 đặt `StatusDateSystem` bằng `PrevStatusDateSystem` rồi đặt `PrevStatusDateSystem` về trống. Nếu giá trị khôi phục bằng hoặc sau ngày hệ thống hiện tại thì đặt `StatusDateSystem` về trống: chu trình cùng ngày (Check-in, Check-out, hoàn tác Check-out rồi hoàn tác Check-in) để `PrevStatusDateSystem` mang ngày của lần Check-in, mà phòng-đơn Booked sau hoàn tác không thể mang ngày đổi trạng thái bằng hoặc sau ngày hệ thống hiện tại. Nhờ vậy GATE-06 (Mở lại ngày) không chặn thừa vì một phòng-đơn đã trở về Booked (BR-M06-012). Phòng-đơn chưa từng đổi trạng thái trước lần Check-in thì `StatusDateSystem` về trống; hợp đồng 0.4.44 (XF-25 bước 3, mục 2.3) ghi rõ hành vi này (OQ-M06-067 đã đóng). | GAP-43; BR-M06-012; GATE-06; XF-25 bước 3; hợp đồng 0.4.44 (XF-25, mục 2.3) |
| BR-M06-234 | PHẢI | Thời hạn hoàn tác Check-in theo CF-48 (D93, XF-25 bước 1 và 3, GATE-12, hợp đồng 0.4.46: W27, W69 đến W73). Ngoài điều kiện cùng ngày hệ thống và chưa có giao dịch của BR-M06-109, hoàn tác Check-in chỉ khi giờ đồng hồ UTC+7 lúc xử lý lệnh (đọc dưới khoá trong TX-03) không quá `ReservationRoom.StatusChangedAt` cộng CF-48 phút (`Hotel.CheckInUndoWithinMinutes`, MOD-02 làm chủ, MOD-06 đọc qua VW-07; mặc định 15, số nguyên từ 1 đến 1.440); đúng hạn vẫn được. Quá hạn thì chặn mã vướng `QUA_THOI_HAN_HOAN_TAC` với "Đã quá [n] phút kể từ lúc Check-in, không hoàn tác được" ([n] là CF-48). `StatusChangedAt` trống (phòng-đơn Checkin có từ trước bản 0.4.46) thì coi là quá hạn: chặn mã `QUA_THOI_HAN_HOAN_TAC`, KHÔNG dùng `ActualCheckInTime` thay thế (hợp đồng 0.4.47). `StatusChangedAt` ghi lúc Check-in bằng giờ máy chủ UTC+7 (BR-M06-064) và KHÔNG dùng `ActualCheckInTime` vì giờ vào thực sửa được (BR-M06-121): sửa giờ vào thực không làm lại thời hạn. Đổi phòng không ghi `StatusChangedAt` nên không kéo dài thời hạn. Hoàn tác thành công đặt `StatusChangedAt` về trống (BR-M06-110). Hoàn tác Check-out và hoàn tác Huỷ hoặc NoShow không có thời hạn này. | XF-25 bước 1 và 3; GATE-12; SM-01; CF-48; mục 2.3 hợp đồng; D93; hợp đồng 0.4.46 (W27, W69 đến W73) |

#### Luồng
Áp dụng LF-M06-02. Luồng hoàn tác Check-in (XF-25):

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Ở dòng phòng-đơn Checkin bấm "Hoàn tác Check-in"; nhập Lý do; bấm Xác nhận hoàn tác | Hệ thống nạp lại phòng-đơn mới nhất; nút Xác nhận khoá khi Lý do trống |
| 2 | MOD-06 | Kiểm phòng-đơn đang Checkin và cùng ngày hệ thống với lần Check-in (BR-M06-109, điều kiện 1) | Khác ngày hoặc không còn Checkin: chặn bằng `ERR-STATE`, không đổi gì |
| 3 | MOD-06 đọc VW-06 | Kiểm phòng-đơn không còn giao dịch hiệu lực theo `UseReservationRoomId` ở mọi Folio của đơn, kể cả sổ quỹ chung, và số dư tương ứng bằng 0 (BR-M06-109, điều kiện 3) | Còn giao dịch: "Phòng còn giao dịch chưa huỷ, vui lòng huỷ trước khi hoàn tác"; dừng, không đổi gì |
| 4 | Giao diện | Sinh `RequestId`, gửi lệnh kèm `ExpectedStatus` 3, `ExpectedRoomId` và `ExpectedDate` | Lệnh mang `HotelId`, người thực hiện |
| 5 | MOD-06 | Mở TX-03: lấy khoá chia sẻ `TimeSystem`, khoá chia sẻ `Room`, khoá `Reservation` độc quyền, khoá `ReservationRoom`; so `ExpectedStatus`, `ExpectedRoomId` và `ExpectedDate`; kiểm lại điều kiện (1) và (3) dưới khoá | Lệch trạng thái hoặc phòng: `ERR-STATE`; lệch ngày hệ thống: `ERR-DAY`; có giao dịch hiệu lực mới: chặn; không đổi gì |
| 6 | MOD-06 | Đổi phòng-đơn về Booked; giữ `RoomId` và giá từng đêm; đồng bộ `ReservationRoomPrice.Status`; khôi phục `StatusDateSystem` từ `PrevStatusDateSystem` theo BR-M06-212; xoá `ActualCheckInTime`; tăng `CheckInUndoCount`; tính lại `Reservation.Status` | Cùng một giao dịch; lỗi một bước thì không đổi gì |
| 7 | MOD-06 | Ghi EV-25 vào `EventOutbox`; commit | MOD-07 huỷ hồ sơ chưa khai báo; MOD-05 đọc VW-02, VW-03; core ghi nhật ký trước và sau kèm lý do |

#### Hậu điều kiện
Sau khi hoàn tác thành công: phòng-đơn ở trạng thái Booked với `StatusDateSystem` khôi phục từ `PrevStatusDateSystem` theo BR-M06-212, `PrevStatusDateSystem` trống, `ActualCheckInTime` trống và `CheckInUndoCount` tăng 1; `RoomId`, dòng giá và khách trong phòng giữ nguyên; `Reservation.Status` tính lại; có một EV-25 trong `EventOutbox`; nhật ký ghi lý do và trạng thái trước, sau. Hoàn tác bị chặn hoặc lỗi thì không đổi gì.

#### Nghiệm thu
AC-M06-001, AC-M06-002, AC-M06-003, AC-M06-004, AC-M06-005, AC-M06-006, AC-M06-007, AC-M06-008, AC-M06-009, AC-M06-010, AC-M06-011, AC-M06-012, AC-M06-013, AC-M06-014, AC-M06-136, AC-M06-137, AC-M06-138, AC-M06-139, AC-M06-140, AC-M06-141, AC-M06-142, AC-M06-143, AC-M06-144, AC-M06-197, AC-M06-198, AC-M06-199, AC-M06-341, AC-M06-378, AC-M06-379, AC-M06-380, AC-M06-441, AC-M06-445.

#### Nguồn
Hợp đồng luồng: XF-25 (hoàn tác Check-in, đề xuất, không có trong SRS cũ), GAP-21, SM-01 (dòng Checkin sang Booked), mục 12, mục 3.1 (MOD-06 đọc VW-06), VW-06, TX-03, EV-25; XF-08; XF-22; INV-11. Từ điển dữ liệu `DB_CoSoDuLieu.md` Phần B.4 (`ReservationRoom`, `ReservationRoomPrice`) cho các cột bị đổi. Chức năng này là đề xuất của hợp đồng, chưa có đặc tả ở SRS cũ.

