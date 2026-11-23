---
part_of: MOD-06
file: 04_F15_hoan-tac-huy-hoac-noshow.md
kind: function
function: M06-F15
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F15.md]
---
### M06-F15 Hoàn tác Huỷ hoặc NoShow

#### Mục đích
Cho lễ tân đưa một phòng-đơn vừa bị Huỷ hoặc đánh dấu NoShow nhầm trở về Booked trong cùng ngày hệ thống, kèm lý do bắt buộc và nhật ký. Chức năng thực hiện luồng XF-28 trong ranh giới TX-06 và cổng GATE-12.

#### Tác nhân và tiền điều kiện
Lễ tân và quản lý; cả hai cần mã `M06-F15-UNDO_CANCEL` (hành động nhạy cảm, mục 12 hợp đồng). Phạm vi `per_hotel`: khách sạn đã chọn, chọn rồi không đổi. Tiền điều kiện: phòng-đơn đang Cancel hoặc NoShow và `StatusDateSystem` bằng ngày hệ thống hiện tại; khách sạn có dòng `TimeSystem`.

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M06-F15-UNDO_CANCEL | Mục "Hoàn tác Huỷ hoặc NoShow" ở menu hành động của dòng phòng-đơn; hộp thoại hoàn tác: ô Lý do, nút Xác nhận hoàn tác | Đưa phòng-đơn Cancel hoặc NoShow về Booked trong cùng ngày hệ thống | Chỉ hiện khi phòng-đơn Cancel hoặc NoShow và `StatusDateSystem` bằng ngày hệ thống; nút Xác nhận khoá khi Lý do trống hoặc đang xử lý |
| - | Nút Huỷ trong hộp thoại hoàn tác | Đóng hộp thoại, không đổi gì | Luôn hiện trong hộp thoại |

#### Trường dữ liệu

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `ReservationRoomId` | int | có | phòng-đơn của khách sạn đã chọn, đang Cancel hoặc NoShow | dòng phòng-đơn đang chọn | BR-M06-153 |
| `UndoReason` (ô Lý do) | nvarchar | có | tối đa 500 ký tự; cắt khoảng trắng đầu cuối, trống sau khi cắt coi là trống (BR-M06-215); ghi vào nhật ký thao tác và EV-28, không có cột riêng | trống | BR-M06-153, BR-M06-156 |
| `ExpectedStatus`, `ExpectedDate` | tinyint; date | có | 2 Cancel hoặc 0 NoShow; ngày hệ thống lúc mở (VW-01); `ExpectedDate` bắt buộc ở lệnh hoàn tác của MOD-06 dù hợp đồng chỉ đòi ở CMD-02 và dòng lô: lệch thì `ERR-DAY` (BR-M06-008) | giá trị lúc mở | BR-M06-154 |
| `RequestId` | chuỗi định danh | có | duy nhất theo (`HotelId`, `RequestId`) | giao diện sinh mỗi lần bấm | BR-M06-007 |
| `ReservationRoom.Status` | tinyint | có | đổi từ 2 hoặc 0 sang 1 Booked | - | BR-M06-154 |
| `ReservationRoom.StatusDateSystem`, `PrevStatusDateSystem` | date | có | `StatusDateSystem` khôi phục từ `PrevStatusDateSystem`; sau đó `PrevStatusDateSystem` đặt về trống (BR-M06-012) | giá trị khôi phục; `PrevStatusDateSystem` trống | BR-M06-012, BR-M06-154 |
| `ReservationRoom.RoomId` | int | không | giữ nguyên; đặt trống khi phòng đã bị phòng-đơn khác giữ | giá trị cũ hoặc trống | BR-M06-154 |
| `ReservationRoomPrice.Status` | tinyint | có | đồng bộ 1 theo phòng-đơn | - | BR-M06-154 |
| `Reservation.Status` | tinyint | có | tính lại theo BR-M06-004 | - | BR-M06-154, BR-M06-158 |
| Dữ liệu của EV-28: mã đơn, mã `ReservationRoom`, lý do, loại cũ (Cancel hoặc NoShow), ngày hệ thống | int; int; nvarchar; enum; date | có | chỉ thêm trường khi nâng cấp (CR-12) | - | BR-M06-155 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M06-001, BR-M06-002, BR-M06-003, BR-M06-004, BR-M06-005, BR-M06-006, BR-M06-007, BR-M06-008, BR-M06-009, BR-M06-010, BR-M06-011, BR-M06-012, BR-M06-013.

Quy tắc của chức năng khác cùng áp dụng: BR-M06-039, BR-M06-091, BR-M06-092, BR-M06-095.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M06-153 | PHẢI | Hoàn tác Huỷ hoặc NoShow chỉ khi đủ các điều kiện sau, kiểm theo thứ tự và dừng ở lỗi đầu tiên (GATE-12 với `Operation` hoàn tác Huỷ hoặc NoShow). (1) Phòng-đơn đang Cancel hoặc NoShow và `StatusDateSystem` bằng ngày hệ thống hiện tại; khác ngày hoặc không còn Cancel hoặc NoShow thì chặn `ERR-STATE`, và sau khi ngày hệ thống đã đổi thì khách đến muộn dùng đơn mới. (2) Lý do có giá trị (sau khi cắt khoảng trắng đầu cuối, BR-M06-215); trống thì từ chối với "Lý do không được để trống", kể cả khi gọi thẳng không qua giao diện. (3) MOD-08 đăng ký kiểm: phòng-đơn còn giao dịch `CANCEL_FEE` hiệu lực thì chặn với mã vướng `CON_PHI_HUY`, MOD-06 hiện nguyên văn thông điệp kiểm tra trả ("Phòng-đơn còn phí huỷ [số tiền]; hãy huỷ giao dịch phí huỷ cùng ngày hệ thống trước bằng Huỷ giao dịch rồi hoàn tác lại; sau khi hoàn tác thì huỷ khoản cân bill ghi cùng phí huỷ (công nợ đối tác hoặc thanh toán của phí huỷ) nếu có"; chữ do MOD-08 đặt, MOD-06 không đổi) (nêu huỷ giao dịch phí huỷ trước bằng XF-08 cùng ngày (GATE-07 cho phép huỷ giao dịch `CANCEL_FEE` của phòng-đơn Cancel hoặc NoShow có `StatusDateSystem` bằng ngày hệ thống dù Folio đã đóng sổ)). Thứ tự làm được (hợp đồng 0.4.45, XF-28 bước 2): huỷ giao dịch phí huỷ, rồi hoàn tác Huỷ hoặc NoShow (Folio mở lại), rồi huỷ khoản cân bill ghi cùng phí huỷ (Receivable hoặc Payment cùng bill) nếu cần, vì khoản cân còn bị chặn ở Folio đã đóng sổ trước khi hoàn tác. (4) MOD-09 đăng ký kiểm: đơn có bill nằm trong hoá đơn còn hiệu lực thì chặn, MOD-06 hiện nguyên văn thông điệp kiểm tra trả. (5) Phòng-đơn không có `RoomId` thì kiểm tồn theo CF-16 (BR-M06-221). | XF-28 bước 1 và 2; GATE-12; GAP-21; GAP-43 |
| BR-M06-154 | PHẢI | Hoàn tác là một giao dịch TX-06 (biến thể hoàn tác) theo LF-M06-02: lấy khoá chia sẻ `TimeSystem`, khoá `Room` (khi phòng-đơn còn `RoomId`), khoá `Reservation` độc quyền rồi khoá `ReservationRoom`; so sánh-rồi-ghi Cancel hoặc NoShow sang Booked (`ExpectedStatus`, `ExpectedDate`; lệch thì `ERR-STATE` hoặc `ERR-DAY`); khôi phục `StatusDateSystem` từ `PrevStatusDateSystem` rồi đặt `PrevStatusDateSystem` về trống (BR-M06-012); kiểm lại INV-15: phòng đã bị phòng-đơn khác giữ thì đặt `RoomId` của phòng-đơn và của các dòng giá hiệu lực từ ngày hệ thống về trống để xếp lại (BR-M06-042, M06-F12); đồng bộ `ReservationRoomPrice.Status` về 1; tính lại `Reservation.Status` (INV-11); phòng-đơn không có `RoomId` thì kiểm lại tồn theo CF-16 dưới khoá `Reservation` độc quyền (BR-M06-221). Hoàn tác KHÔNG ghi tiền (phí huỷ đã được huỷ trước bằng XF-08). | XF-28 bước 3; TX-06; INV-15; INV-11; INV-27 |
| BR-M06-155 | PHẢI | EV-28 (Huỷ hoặc NoShow được hoàn tác) mang mã đơn, mã phòng-đơn, lý do, loại cũ (Cancel hoặc NoShow) và ngày hệ thống. MOD-07 làm mới (không đồng bộ); MOD-05 KHÔNG nhận EV-28 và làm mới sơ đồ bằng đọc VW-02, VW-03, VW-07. Hoàn tác KHÔNG phát EV-01 hay EV-09; thông báo huỷ đã gửi cho người đặt không rút lại được vì MOD-14 không nhận EV-28. | EV-28; XF-28 bước 4; CR-12 |
| BR-M06-156 | PHẢI | Hoàn tác Huỷ hoặc NoShow là hành động nhạy cảm có mã riêng `M06-F15-UNDO_CANCEL`: lý do bắt buộc, tối đa 500 ký tự; nhật ký ghi trước và sau (trạng thái cũ và Booked, ngày hệ thống, lý do, người thực hiện, `HotelId`). Vai trò được dùng mã này do core cấu hình sau; giai đoạn 1 luồng phẳng (D12). Hoàn tác KHÔNG chạy theo lô (INV-27). | Mục 12 hợp đồng; GAP-21; CR-04; CR-13; D12 |
| BR-M06-157 | KHÔNG ĐƯỢC | Hoàn tác Huỷ hoặc NoShow KHÔNG ĐƯỢC áp dụng cho phòng-đơn của ngày hệ thống khác, cho phòng-đơn không Cancel hoặc NoShow, hay khi còn giao dịch `CANCEL_FEE` hiệu lực; KHÔNG ghi hoặc huỷ giao dịch tiền; KHÔNG xoá dòng nào. | GAP-43; BR-M06-011; BR-M06-005 |
| BR-M06-158 | PHẢI | Sau hoàn tác, đơn tính lại theo BR-M06-004: đơn Cancel hoặc NoShow (thứ tự 5, 6) về Booked (thứ tự 3) khi phòng-đơn này là phòng-đơn duy nhất còn lại hoặc các phòng-đơn khác Cancel hoặc NoShow; đơn Checkin giữ Checkin khi còn phòng-đơn Checkin. Phòng-đơn Booked có thể Check-in, huỷ lại bằng M06-F05, M06-F08. | SM-01; INV-11 |
| BR-M06-221 | PHẢI | Kiểm tồn khi hoàn tác Huỷ hoặc NoShow cho phòng-đơn không có `RoomId` (R9-06-13, D91). Phòng-đơn không có `RoomId` (đặt theo loại phòng, hoặc `RoomId` đã trống) không chạm INV-15, nên MOD-06 thêm kiểm sẵn riêng cho GATE-12 ở bước hoàn tác này, chạy ở bước 2 của luồng và chạy lại dưới khoá `Reservation` độc quyền ở TX-06 (BR-M06-154). Với từng đêm của khoảng phòng-đơn, đọc VW-02 theo loại phòng để lấy `TotalRooms` và `HeldRooms`; số phòng vượt là N bằng `HeldRooms` cộng 1 trừ `TotalRooms` (không tính phòng-đơn đang hoàn tác trong `HeldRooms` vì nó đang ở nhóm Cuối). Khi khách sạn đã đặt CF-16 và N của một đêm nào đó lớn hơn CF-16 thì chặn `ERR-LIMIT` với "Vượt giới hạn đặt quá [CF-16] phòng. Giảm số phòng hoặc liên hệ quản lý." và không đổi gì. N lớn hơn 0 nhưng không lớn hơn CF-16, hoặc CF-16 chưa đặt (không giới hạn): cho qua và hộp thoại hiện cảnh báo mềm "Vượt [N] phòng trống" (như BR-M06-025), người dùng vẫn bấm Xác nhận hoàn tác được. Phòng-đơn có `RoomId` vẫn theo INV-15 ở BR-M06-154 và không áp kiểm này. | XF-02 bước 2; XF-28 bước 3; GATE-12; VW-02; CF-16; BR-M06-025; R9-06-13 |

#### Luồng
Áp dụng LF-M06-01 (cổng GATE-12) và LF-M06-02. Luồng hoàn tác Huỷ hoặc NoShow (XF-28):

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Ở dòng phòng-đơn Cancel hoặc NoShow bấm "Hoàn tác Huỷ hoặc NoShow"; nhập Lý do; bấm Xác nhận hoàn tác | Nút Xác nhận khoá khi Lý do trống; khác ngày hoặc không còn Cancel hoặc NoShow: chặn `ERR-STATE` |
| 2 | MOD-06 | Chạy GATE-12 với `Operation` hoàn tác Huỷ hoặc NoShow (BR-M06-153) | Còn giao dịch `CANCEL_FEE` hiệu lực hoặc bill trong hoá đơn còn hiệu lực: chặn, nêu lý do; phòng-đơn không có `RoomId` mà vượt tồn quá CF-16: chặn `ERR-LIMIT` (BR-M06-221) |
| 3 | Giao diện | Sinh `RequestId`, gửi lệnh kèm `ExpectedStatus` và `ExpectedDate` | Lệnh mang `HotelId`, người thực hiện |
| 4 | MOD-06 | Mở TX-06 biến thể hoàn tác; lấy khoá; so sánh-rồi-ghi; kiểm lại INV-15 | Lệch: `ERR-STATE`, `ERR-DAY`; không đổi gì |
| 5 | MOD-06 | Đổi về Booked; khôi phục `StatusDateSystem` và đặt `PrevStatusDateSystem` về trống; đặt `RoomId` trống nếu phòng đã bị giữ; đồng bộ dòng giá; tính lại `Reservation.Status` | Cùng một giao dịch; lỗi một bước thì không đổi gì |
| 6 | MOD-06 | Ghi EV-28 vào `EventOutbox`; commit | MOD-07 làm mới (MOD-05 đọc VW-02, VW-03, VW-07); core ghi nhật ký trước và sau kèm lý do |

#### Hậu điều kiện
Sau khi hoàn tác thành công: phòng-đơn ở trạng thái Booked với `StatusDateSystem` khôi phục từ `PrevStatusDateSystem`, `PrevStatusDateSystem` trống, dòng giá `Status` 1, giữ lịch phòng trở lại (hoặc `RoomId` trống nếu phòng đã bị giữ); `Reservation.Status` tính lại; EV-28 nằm trong `EventOutbox`; nhật ký ghi lý do và trạng thái trước, sau. Hoàn tác bị chặn hoặc lỗi thì không đổi gì.

#### Nghiệm thu
AC-M06-001, AC-M06-002, AC-M06-003, AC-M06-004, AC-M06-005, AC-M06-006, AC-M06-007, AC-M06-008, AC-M06-009, AC-M06-010, AC-M06-011, AC-M06-012, AC-M06-013, AC-M06-014, AC-M06-230, AC-M06-231, AC-M06-232, AC-M06-233, AC-M06-234, AC-M06-235, AC-M06-239, AC-M06-253, AC-M06-418, AC-M06-419, AC-M06-420.

#### Nguồn
Hợp đồng luồng: XF-28 (hoàn tác Huỷ hoặc NoShow, đề xuất, không có trong SRS cũ), GATE-12, GAP-21, GAP-43, SM-01 (dòng Cancel, NoShow sang Booked), mục 12, TX-06, EV-28, INV-15. Chức năng này là đề xuất của hợp đồng, chưa có đặc tả ở SRS cũ.

