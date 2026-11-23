---
part_of: MOD-06
file: 04_F14_hoan-tac-check-out.md
kind: function
function: M06-F14
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F14.md]
---
### M06-F14 Hoàn tác Check-out

#### Mục đích
Cho lễ tân đưa một phòng-đơn vừa Check-out nhầm trở về Checkin trong cùng ngày hệ thống, kèm lý do bắt buộc và nhật ký. Chức năng thực hiện luồng XF-27 trong ranh giới TX-04 và cổng GATE-12.

#### Tác nhân và tiền điều kiện
Lễ tân và quản lý; cả hai cần mã `M06-F14-UNDO_CHECKOUT` (hành động nhạy cảm, mục 12 hợp đồng). Phạm vi `per_hotel`: khách sạn đã chọn, chọn rồi không đổi. Tiền điều kiện: phòng-đơn đang Checkout và `StatusDateSystem` bằng ngày hệ thống hiện tại; khách sạn có dòng `TimeSystem`.

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M06-F14-UNDO_CHECKOUT | Mục "Hoàn tác Check-out" ở menu hành động của dòng phòng-đơn; hộp thoại hoàn tác: ô Lý do, nút Xác nhận hoàn tác | Đưa phòng-đơn Checkout về Checkin trong cùng ngày hệ thống | Chỉ hiện khi phòng-đơn Checkout và `StatusDateSystem` bằng ngày hệ thống; nút Xác nhận khoá khi Lý do trống hoặc đang xử lý |
| - | Nút Huỷ trong hộp thoại hoàn tác | Đóng hộp thoại, không đổi gì | Luôn hiện trong hộp thoại |

#### Trường dữ liệu

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `ReservationRoomId` | int | có | phòng-đơn của khách sạn đã chọn, đang Checkout | dòng phòng-đơn đang chọn | BR-M06-147 |
| `UndoReason` (ô Lý do) | nvarchar | có | tối đa 500 ký tự; cắt khoảng trắng đầu cuối, trống sau khi cắt coi là trống (BR-M06-215); ghi vào nhật ký thao tác và EV-27, không có cột riêng | trống | BR-M06-147, BR-M06-150 |
| `ExpectedStatus`, `ExpectedRoomId`, `ExpectedDate` | tinyint; int; date | có | bằng 4 Checkout; phòng giao diện đã đọc; ngày hệ thống lúc mở (VW-01); `ExpectedDate` bắt buộc ở lệnh hoàn tác của MOD-06 dù hợp đồng chỉ đòi ở CMD-02 và dòng lô: lệch thì `ERR-DAY` (BR-M06-008) | giá trị lúc mở | BR-M06-148 |
| `RequestId` | chuỗi định danh | có | duy nhất theo (`HotelId`, `RequestId`) | giao diện sinh mỗi lần bấm | BR-M06-007 |
| `ReservationRoom.Status` | tinyint | có | đổi từ 4 sang 3 Checkin | - | BR-M06-148 |
| `ReservationRoom.StatusDateSystem`, `PrevStatusDateSystem` | date | có | `StatusDateSystem` khôi phục từ `PrevStatusDateSystem`; sau đó `PrevStatusDateSystem` đặt về trống (BR-M06-012) | giá trị khôi phục; `PrevStatusDateSystem` trống | BR-M06-012, BR-M06-148 |
| `ReservationRoom.ActualCheckOutTime` | datetime2 | không | xoá (trống) sau hoàn tác | trống | BR-M06-148 |
| `ReservationRoomPrice.Status` | tinyint | có | đồng bộ 3 theo phòng-đơn | - | BR-M06-148 |
| `Reservation.Status` | tinyint | có | tính lại theo BR-M06-004 | - | BR-M06-148, BR-M06-152 |
| Dữ liệu của EV-27: mã `ReservationRoom`, `RoomId`, lý do, ngày hệ thống, `PrevHousekeepingStatus`, `ActualCheckOutTime` (giá trị trước khi xoá) | int; int; nvarchar; date; tinyint; datetime2 | có | chỉ thêm trường khi nâng cấp (CR-12) | - | BR-M06-149 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M06-001, BR-M06-002, BR-M06-003, BR-M06-004, BR-M06-005, BR-M06-006, BR-M06-007, BR-M06-008, BR-M06-009, BR-M06-010, BR-M06-011, BR-M06-012, BR-M06-013.

Quy tắc của chức năng khác cùng áp dụng: BR-M06-039, BR-M06-080, BR-M06-083, BR-M06-163 (chốt cuối một phòng một Checkin).

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M06-147 | PHẢI | Hoàn tác Check-out chỉ khi đủ các điều kiện sau, kiểm theo thứ tự và dừng ở lỗi đầu tiên (GATE-12 với `Operation` hoàn tác Check-out). (1) Phòng-đơn đang Checkout và `StatusDateSystem` bằng ngày hệ thống hiện tại; khác ngày hoặc không còn Checkout thì chặn `ERR-STATE`, và sau khi ngày hệ thống đã đổi thì xử lý thay thế bằng XF-22 của MOD-08. (2) Lý do có giá trị (sau khi cắt khoảng trắng đầu cuối, BR-M06-215); trống thì từ chối với "Lý do không được để trống", kể cả khi gọi thẳng không qua giao diện. (3) Không có phòng-đơn Booked hoặc Checkin khác giữ phòng trong khoảng của phòng-đơn (INV-15, kể cả khoảng đệm CF-17); có thì chặn với "Phòng [mã phòng] đã có phòng-đơn khác giữ (đơn [BookingReference]), không hoàn tác Check-out được.", với [BookingReference] của đơn đang giữ phòng. (4) MOD-09 đăng ký kiểm: đơn có bill nằm trong hoá đơn còn hiệu lực thì chặn, MOD-06 hiện nguyên văn thông điệp kiểm tra trả (nêu thay thế hoặc huỷ hoá đơn trước). | XF-27 bước 1 và 2; GATE-12; GAP-21; GAP-43; INV-15 |
| BR-M06-148 | PHẢI | Hoàn tác là một giao dịch TX-04 (biến thể hoàn tác) theo LF-M06-02: lấy khoá chia sẻ `TimeSystem`, khoá `Room` độc quyền (hàng phòng mà bộ xử lý EV-27 của MOD-05 ghi), khoá `Reservation` độc quyền rồi khoá `ReservationRoom` độc quyền; so sánh-rồi-ghi Checkout sang Checkin (`ExpectedStatus` 4, `ExpectedRoomId`, `ExpectedDate`; lệch thì `ERR-STATE` hoặc `ERR-DAY`); kiểm lại điều kiện (3) của BR-M06-147 dưới khoá; khôi phục `StatusDateSystem` từ `PrevStatusDateSystem` rồi đặt `PrevStatusDateSystem` về trống (BR-M06-012); xoá `ActualCheckOutTime`; đồng bộ `ReservationRoomPrice.Status` về 3; tính lại `Reservation.Status` (INV-11). Folio của phòng-đơn mở sổ lại (MOD-08 tính theo nhóm của phòng-đơn, GAP-16). Phát EV-27 đồng bộ cho MOD-05: MOD-05 trả `HousekeepingStatus` về giá trị trước Check-out nếu `Room.HousekeepingUpdatedAt` không sau `ActualCheckOutTime` mà EV-27 mang (chưa ai cập nhật buồng phòng sau Check-out); MOD-05 lỗi thì hoàn tác không thành công. Ghi tiền xen vào bị loại trừ bởi khoá `Reservation`. Chốt cuối của điều kiện (3) của BR-M06-147 là ràng buộc duy nhất một phòng một Checkin (BR-M06-163): phòng-đơn được đưa về Checkin vào phòng đã có phòng-đơn Checkin khác thì cơ sở dữ liệu từ chối, MOD-06 trả `ERR-ROOM` và không đổi gì. Hoàn tác KHÔNG khôi phục ngày trả, cũng không khôi phục những đêm đã cắt, khi phòng-đơn đã Check-out rời sớm (BR-M06-159, XF-27 bước 3; OQ-M06-030 đã đóng): muốn khách ở tiếp thì lễ tân kéo dài ngày trả bằng M06-F04, kiểm trùng phòng ở GATE-01 và ghi giá các đêm mới (BR-M06-049, BR-M06-050). | XF-27 bước 3 và 4; TX-04; INV-11; INV-27; GAP-16; GAP-43; mục 7 hợp đồng |
| BR-M06-149 | PHẢI | EV-27 (Check-out được hoàn tác) mang mã phòng-đơn, `RoomId`, lý do, ngày hệ thống, `PrevHousekeepingStatus` (đọc VW-07) và `ActualCheckOutTime` của lần Check-out vừa bị hoàn tác (giá trị trước khi xoá, để MOD-05 so với `Room.HousekeepingUpdatedAt` và ghi lại `Room.HousekeepingUpdatedAt` bằng đúng giá trị này khi trả trạng thái). MOD-05 nhận đồng bộ trong TX-04; MOD-07 phục hồi hồ sơ khai báo lưu trú (không đồng bộ). Sự kiện nằm trong `EventOutbox` cùng giao dịch hoàn tác. | EV-27; XF-27 bước 4; CR-12 |
| BR-M06-150 | PHẢI | Hoàn tác Check-out là hành động nhạy cảm có mã riêng `M06-F14-UNDO_CHECKOUT`: lý do bắt buộc, tối đa 500 ký tự; nhật ký ghi trước và sau (trạng thái Checkout và Checkin, ngày hệ thống, lý do, người thực hiện, `HotelId`). Vai trò được dùng mã này do core cấu hình sau; giai đoạn 1 luồng phẳng (D12). Hoàn tác KHÔNG chạy theo lô (INV-27). | Mục 12 hợp đồng; GAP-21; CR-04; CR-13; D12 |
| BR-M06-151 | KHÔNG ĐƯỢC | Hoàn tác Check-out KHÔNG ĐƯỢC áp dụng cho phòng-đơn Checkout của ngày hệ thống khác; KHÔNG ghi hoặc huỷ giao dịch tiền (MOD-06 không ghi `Transaction`; giao dịch `ROOM_HOUR` và `EAL_OUT` của lần Check-out vừa hoàn tác vẫn hiệu lực, BR-M06-220); KHÔNG ghi `Room.HousekeepingStatus` (MOD-05 ghi khi nhận EV-27); KHÔNG đổi `CheckOutTime` dự kiến; KHÔNG xoá dòng nào. | GAP-43; BR-M06-011 |
| BR-M06-152 | PHẢI | Sau hoàn tác, đơn tính lại theo BR-M06-004: phòng-đơn này là Checkin nên đơn Checkin (thứ tự 1) kể cả khi trước đó đơn là Checkout (thứ tự 4); các phòng-đơn nhóm Cuối khác của đơn giữ nguyên. Phòng-đơn Checkin có thể Check-out lại bằng M06-F07. | SM-01; INV-11 |
| BR-M06-220 | PHẢI | Nhắc tiền giờ khi hoàn tác Check-out thuê giờ (R9-06-14). Check-out thuê giờ làm MOD-08 ghi `ROOM_HOUR` và `EAL_OUT` theo giờ rời thực; hoàn tác Check-out xoá `ActualCheckOutTime` nhưng để nguyên hai giao dịch đó (BR-M06-151), và khi Check-out lại, hộp thoại giờ rời thực bị khoá bằng giờ ra đã dùng (`ChargedToTime` của giao dịch hiệu lực mới nhất, XF-10 bước 1; phòng-đơn còn giao dịch `ROOM_HOUR`, `EAL_OUT` hoặc `EAL_IN` hiệu lực không sửa được giờ rời thực). Vì vậy khi mở hộp thoại hoàn tác cho phòng-đơn còn giao dịch `ROOM_HOUR` hoặc `EAL_OUT` hiệu lực (cờ đọc qua VW-06), hộp thoại hiện dòng nhắc và KHÔNG chặn: "Phòng-đơn đã ghi tiền giờ. Nếu khách ở thêm, hãy huỷ giao dịch tiền giờ ở màn Folio trước khi Check-out lại, nếu không giờ rời thực bị khoá bằng giờ ra đã tính tiền." MOD-06 không huỷ giao dịch thay người dùng; phòng-đơn không có hai loại giao dịch đó thì không có dòng nhắc. | XF-27 bước 3; XF-10 bước 1; VW-06; GAP-36; BR-M06-151 |

#### Luồng
Áp dụng LF-M06-01 (cổng GATE-12) và LF-M06-02. Luồng hoàn tác Check-out (XF-27):

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Ở dòng phòng-đơn Checkout bấm "Hoàn tác Check-out"; nhập Lý do; bấm Xác nhận hoàn tác | Nút Xác nhận khoá khi Lý do trống; khác ngày hoặc không còn Checkout: chặn `ERR-STATE`; phòng-đơn còn `ROOM_HOUR` hoặc `EAL_OUT` hiệu lực: hộp thoại hiện dòng nhắc của BR-M06-220 (không chặn) |
| 2 | MOD-06 | Chạy GATE-12 với `Operation` hoàn tác Check-out (BR-M06-147) | Phòng đã bị phòng-đơn khác giữ hoặc bill trong hoá đơn còn hiệu lực: chặn, nêu lý do |
| 3 | Giao diện | Sinh `RequestId`, gửi lệnh kèm `ExpectedStatus` 4, `ExpectedRoomId`, `ExpectedDate` | Lệnh mang `HotelId`, người thực hiện |
| 4 | MOD-06 | Mở TX-04 biến thể hoàn tác; lấy khoá; so sánh-rồi-ghi; kiểm lại điều kiện (3) dưới khoá | Lệch: `ERR-STATE`, `ERR-DAY`; không đổi gì |
| 5 | MOD-06 | Đổi về Checkin; khôi phục `StatusDateSystem` từ `PrevStatusDateSystem` rồi đặt `PrevStatusDateSystem` về trống; xoá `ActualCheckOutTime`; giữ nguyên ngày trả (không khôi phục ngày trả đã cắt do rời sớm); đồng bộ dòng giá; tính lại `Reservation.Status` | Cùng một giao dịch; lỗi một bước thì không đổi gì |
| 6 | MOD-06 | Phát EV-27: MOD-05 trả `HousekeepingStatus` đồng bộ; ghi phần không đồng bộ vào `EventOutbox`; commit | MOD-05 lỗi: hoàn tác không thành công; core ghi nhật ký trước và sau kèm lý do |

#### Hậu điều kiện
Sau khi hoàn tác thành công: phòng-đơn ở trạng thái Checkin với `StatusDateSystem` khôi phục từ `PrevStatusDateSystem`, `PrevStatusDateSystem` trống, `ActualCheckOutTime` trống, ngày trả giữ nguyên như sau Check-out (đã cắt nếu rời sớm), dòng giá `Status` 3; `Reservation.Status` tính lại; Folio của phòng-đơn mở sổ lại; `HousekeepingStatus` trả về giá trị trước Check-out nếu chưa ai cập nhật sau; EV-27 nằm trong `EventOutbox`; nhật ký ghi lý do và trạng thái trước, sau. Hoàn tác bị chặn hoặc lỗi thì không đổi gì.

#### Nghiệm thu
AC-M06-001, AC-M06-002, AC-M06-003, AC-M06-004, AC-M06-005, AC-M06-006, AC-M06-007, AC-M06-008, AC-M06-009, AC-M06-010, AC-M06-011, AC-M06-012, AC-M06-013, AC-M06-014, AC-M06-224, AC-M06-225, AC-M06-226, AC-M06-227, AC-M06-228, AC-M06-229, AC-M06-238, AC-M06-248, AC-M06-262, AC-M06-273, AC-M06-416, AC-M06-417, AC-M06-420.

#### Nguồn
Hợp đồng luồng: XF-27 (hoàn tác Check-out, đề xuất, không có trong SRS cũ), GATE-12, GAP-21, GAP-43, SM-01 (dòng Checkout sang Checkin), mục 12, TX-04, EV-27, INV-15, INV-17. Từ điển dữ liệu `DB_CoSoDuLieu.md` Phần B.4 (`ReservationRoom`, `ReservationRoomPrice`) cho các cột bị đổi. Chức năng này là đề xuất của hợp đồng, chưa có đặc tả ở SRS cũ.

