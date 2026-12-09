---
id: F-06-10
name: Hoàn tác Check-in
module: ReservationStay
module_no: 6
actor: LE_TAN — Lễ tân
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §2.1 §2.15 §3 K10, doc/modules/MOD-06_dat-phong-luu-tru/04_F10_hoan-tac-check-in.md, doc/modules/MOD-06_dat-phong-luu-tru/01_quy-tac-chung.md, doc/modules/MOD-06_dat-phong-luu-tru/05_du-lieu.md, doc/modules/MOD-06_dat-phong-luu-tru/07_nghiem-thu_F10.md, A-09, A-10, A-19, A-55, A-59, A-60, A-67, Q-62, DC-01, DC-08, DC-15, XF-25, TX-03, EV-25, GATE-06, GATE-12, INV-11, INV-27, CF-48, CR-13, OQ-M06-079]
tables:
  - sql-table/ReservationRoom.sql | doc-ghi
  - sql-table/Reservation.sql | doc-ghi
  - sql-table/ReservationRoomPrice.sql | doc-ghi
  - sql-table/Room.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
  - sql-table/TimeSystem.sql | chi-doc
  - sql-table/Transaction.sql | chi-doc
  - sql-table/CommandRequest.sql | doc-ghi
enums: [EReservationRoomStatus, EProcessLogAction]
open: []
---

# F-06-10 — Hoàn tác Check-in

## Mục tiêu
Cho lễ tân đưa một phòng-đơn vừa Check-in nhầm trở về Booked, chỉ trong cùng ngày hệ thống và trong thời hạn CF-48 phút kể từ lúc Check-in, với điều kiện phòng-đơn không còn giao dịch hiệu lực nào ở mọi Folio của đơn (kể cả sổ quỹ chung); lý do bắt buộc, nhật ký ghi trước và sau. Chức năng thực hiện luồng XF-25 trong ranh giới TX-03. Hoàn tác Check-out (K11) và hoàn tác Huỷ hoặc NoShow (K12) là F-06-14 và F-06-15.

Chức năng này là chức năng của một key ở luồng 1 (tệp luồng `16_NEW_BusinessFlow.md` mục 2.1 và §3), tác nhân Lễ tân (`LE_TAN`, A-19):

| Key | Tên | Hành động nhật ký | Trạng thái (từ → sang) | Quyền ở tệp luồng |
|---|---|---|---|---|
| **K10** | Hoàn tác Check-in | `UndoCheckIn` | `RR.Checkin` → `RR.Booked` | `Reservation/UndoCheckIn` |

Hoàn tác là hành động nhạy cảm (mục 12 hợp đồng, A-19): lý do bắt buộc, nhật ký trước và sau. Phòng-đơn về Booked có thể Check-in lại bằng F-06-05 (K05).

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO và có vai trò Lễ tân; quyền theo `Controller/Action` ở SSO (A-09); luồng phẳng D12 nên vai trò quản trị có mọi quyền. SRS ghi thêm tác nhân Quản lý; tệp luồng chốt Lễ tân (A-19).
- Phòng-đơn đang `Checkin`, thuộc khách sạn đang mở (A-10), lần Check-in diễn ra trong ngày hệ thống hiện tại (`StatusDateSystem` bằng ngày hệ thống).
- Còn trong thời hạn CF-48 phút (`Hotel.CheckInUndoWithinMinutes`, MOD-02 làm chủ, mặc định 15) kể từ `StatusChangedAt`.
- Phòng-đơn không còn giao dịch hiệu lực nào ở mọi Folio của đơn; số dư tương ứng bằng 0 (đọc VW-06 của MOD-08, F-08-09).
- Khách sạn có dòng `TimeSystem` (MOD-11, VW-01).
- Bên nhận sự kiện EV-25: MOD-07 (huỷ hồ sơ khai báo lưu trú chưa khai báo, F-07-01).

## Luồng chính
**Hoàn tác Check-in — key K10 `UndoCheckIn` (`RR.Checkin` → `RR.Booked`)** (M06-F10-UNDO_CHECKIN)
1. Người dùng bấm "Hoàn tác Check-in" ở dòng phòng-đơn `Checkin` (mục chỉ hiện khi `StatusDateSystem` bằng ngày hệ thống), nhập Lý do, bấm Xác nhận hoàn tác; giao diện sinh MỘT `RequestId` cho ý định này và giữ nó khi bấm lại hoặc tải lại.
2. Hệ thống nạp lại phòng-đơn mới nhất và kiểm theo thứ tự, dừng ở lỗi đầu tiên (GATE-12, `Operation` hoàn tác Check-in): (1) đang `Checkin` và `StatusDateSystem` bằng ngày hệ thống; (1b) còn trong CF-48 phút; (2) có lý do; (3) không còn giao dịch hiệu lực theo `UseReservationRoomId` ở mọi Folio của đơn.
3. Giao diện gửi lệnh kèm `ExpectedStatus` 3, `ExpectedRoomId` và `ExpectedDate` (ngày hệ thống lúc mở hộp). Máy chủ tra `RequestId` TRƯỚC mọi so sánh (đã Thành công hoặc `ERR-STATE` thì trả kết quả cũ).
4. Máy chủ mở TX-03: lấy khoá chia sẻ `TimeSystem`, khoá chia sẻ `Room`, khoá `Reservation` độc quyền, khoá `ReservationRoom`; so `ExpectedStatus`, `ExpectedRoomId` (lệch thì `ERR-STATE`) và `ExpectedDate` (lệch ngày hệ thống đọc lại thì `ERR-DAY`); kiểm lại điều kiện (1), (1b), (3) dưới khoá.
5. Hợp lệ, trong cùng TX-03: đổi phòng-đơn sang Booked; khôi phục `StatusDateSystem` từ `PrevStatusDateSystem` rồi đặt `PrevStatusDateSystem` về trống (đặt `StatusDateSystem` về trống khi giá trị khôi phục bằng hoặc sau ngày hệ thống); xoá `ActualCheckInTime`; đặt `StatusChangedAt` về trống; tăng `CheckInUndoCount`; đồng bộ `ReservationRoomPrice.Status` về 1; tính lại `Reservation.Status`; giữ nguyên `RoomId`, `CheckInTime`, mọi dòng giá và mọi dòng khách trong phòng.
6. Ghi EV-25 vào hàng đợi sự kiện, phát qua outbox của lõi [chờ A-55]; lõi ghi nhật ký thao tác (hành động `UndoCheckIn`) và nhật ký đổi giá trị; commit. MOD-07 huỷ hồ sơ khai báo chưa khai báo (hồ sơ đã khai báo thì giữ và ghi chú); MOD-05 đọc VW-02 và VW-03 để hiện phòng ở trạng thái đã đặt.
7. Thành công: hộp đóng, toast, hộp thoại đơn nạp lại, phòng-đơn hiện Booked.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-06-10-1 | Chức năng thuộc key K10 `UndoCheckIn`, tác nhân `LE_TAN`, trạng thái `RR.Checkin` → `RR.Booked`, quyền `Reservation/UndoCheckIn`; mỗi lần hoàn tác thành công ghi nhật ký với đúng hành động `UndoCheckIn`. | 16_NEW_BusinessFlow §3 K10, A-18, A-19 |
| R-06-10-2 | Mọi lệnh và truy vấn chỉ xử lý khách sạn đang mở và mang `HotelId`; máy chủ đối chiếu `HotelId` của phòng-đơn với `HotelId` của lệnh và từ chối khi sai, kể cả gọi thẳng API. | BR-M06-001, A-10 |
| R-06-10-3 | Điều kiện (1): phòng-đơn đang `Checkin` và `StatusDateSystem` bằng ngày hệ thống hiện tại. Tính theo ngày hệ thống, KHÔNG theo đồng hồ (Check-in lúc 00:30 trước khi đóng ngày vẫn mang ngày hệ thống cũ); MOD-06 KHÔNG so phần ngày của `ActualCheckInTime` với ngày hệ thống; vì Đổi phòng không ghi đè `StatusDateSystem`, phòng-đơn `Checkin` luôn mang ngày hệ thống của lần Check-in. Sai thì `ERR-STATE`. | BR-M06-109, BR-M06-012, GAP-24, GAP-36 |
| R-06-10-4 | Điều kiện (1b) thời hạn CF-48: hoàn tác chỉ khi giờ đồng hồ UTC+7 lúc xử lý lệnh (đọc dưới khoá trong TX-03) không quá `StatusChangedAt` cộng CF-48 phút (`Hotel.CheckInUndoWithinMinutes`, số nguyên 1 đến 1.440, trống đọc là 15); đúng hạn vẫn được; quá hạn thì chặn mã vướng `QUA_THOI_HAN_HOAN_TAC` với "Đã quá [n] phút kể từ lúc Check-in, không hoàn tác được" ([n] là CF-48). | BR-M06-234, BR-M06-109, CF-48, GATE-12 |
| R-06-10-5 | `StatusChangedAt` ghi lúc Check-in bằng giờ máy chủ UTC+7 và KHÔNG thay bằng `ActualCheckInTime` (giờ vào thực sửa được ở F-06-04, BR-M06-121): sửa giờ vào thực không làm lại thời hạn; Đổi phòng không ghi `StatusChangedAt` nên không kéo dài thời hạn. Phòng-đơn về `Checkin` qua K11 (hoàn tác Check-out, F-06-14) thì `StatusChangedAt` là giờ hoàn tác (R-06-14-10), không phải giờ Check-in ban đầu, và hạn CF-48 tính từ giờ hoàn tác đó (OQ-M06-079; mặc định "ghi giờ hoàn tác" đang chờ SRS chốt). `StatusChangedAt` trống (phòng-đơn `Checkin` có từ trước hợp đồng 0.4.46) thì coi là quá hạn: chặn `QUA_THOI_HAN_HOAN_TAC`, KHÔNG dùng `ActualCheckInTime` thay thế. | BR-M06-234, BR-M06-012, BR-M06-121, AC-M06-445, OQ-M06-079, R-06-14-10 (F-06-14); câu về K11 là [AI đề xuất, Q-73] |
| R-06-10-6 | Điều kiện (2): lý do có giá trị sau khi cắt khoảng trắng đầu và cuối, tối đa 500 ký tự; trống thì từ chối "Lý do không được để trống" kể cả khi gọi thẳng không qua giao diện; nút Xác nhận hoàn tác khoá khi lý do trống hoặc đang xử lý; lý do ghi ở nhật ký thao tác và EV-25, không có cột riêng. | BR-M06-109, BR-M06-111 |
| R-06-10-7 | Điều kiện (3): phòng-đơn không còn giao dịch hiệu lực nào theo `UseReservationRoomId` ở MỌI Folio của đơn, kể cả sổ quỹ chung, và số dư tương ứng bằng 0; MOD-06 đọc số giao dịch còn hiệu lực qua VW-06. Sai thì "Phòng còn giao dịch chưa huỷ, vui lòng huỷ trước khi hoàn tác"; tiền phòng và dịch vụ đã ghi PHẢI được huỷ trước bằng XF-08 của MOD-08 (F-08-04). | BR-M06-109, VW-06, DC-15, XF-08 |
| R-06-10-8 | Bốn điều kiện kiểm theo thứ tự (1), (1b), (2), (3) và dừng ở lỗi đầu tiên (GATE-12 với `Operation` hoàn tác Check-in); điều kiện (1), (1b), (3) kiểm lại trong TX-03 dưới khoá, có giao dịch hiệu lực mới xen vào thì chặn, không đổi gì. | BR-M06-109, BR-M06-110, GATE-12 |
| R-06-10-9 | Hoàn tác là MỘT giao dịch TX-03 theo LF-M06-02: khoá chia sẻ `TimeSystem`, khoá chia sẻ `Room`, khoá `Reservation` độc quyền, khoá `ReservationRoom`; so sánh-rồi-ghi `ExpectedStatus` 3 và `ExpectedRoomId` (lệch thì `ERR-STATE`) và `ExpectedDate`; một bước lỗi thì không đổi gì. Hoàn tác với Check-out cùng lúc cho đúng MỘT kết quả hợp lệ. | BR-M06-110, BR-M06-008, TX-03 |
| R-06-10-10 | Lệnh mang `ExpectedDate` là ngày hệ thống người dùng thấy lúc mở hộp (VW-01); ngày hệ thống đọc lại dưới khoá chia sẻ `TimeSystem` lệch thì `ERR-DAY` "Ngày hệ thống đã đổi từ [ngày cũ] sang [ngày mới]. Tải lại màn hình rồi làm lại.", không đổi gì; ngày còn bằng `ExpectedDate` mà phòng-đơn không còn `Checkin` hoặc `StatusDateSystem` không bằng ngày hệ thống thì `ERR-STATE`; `ERR-DAY` khác `ERR-STATE` và `ERR-BUSY`. | BR-M06-211, BR-M06-113, BR-M06-009 |
| R-06-10-11 | Lệnh mang `RequestId` do giao diện sinh MỘT lần cho mỗi ý định (mở hộp), giữ khi bấm lại, gửi lại hoặc tải lại, sinh mới sau Thành công hoặc `ERR-STATE`; chỉ lưu kết quả Thành công và `ERR-STATE` theo (`HotelId`, `RequestId`) ở `CommandRequest`; `ERR-DAY`, `ERR-BUSY` và mọi từ chối khác KHÔNG lưu; tra `RequestId` TRƯỚC khi so `Expected*` hay lấy khoá; gửi lại sau khi lần đầu đã commit trả kết quả cũ (`ERR-DUP`). | BR-M06-007, DC-08, CommandRequest.sql |
| R-06-10-12 | Ghi sau hoàn tác: `Status` 3 → 1 (Booked); `StatusDateSystem` khôi phục từ `PrevStatusDateSystem` rồi `PrevStatusDateSystem` về trống; nếu giá trị khôi phục bằng hoặc sau ngày hệ thống hiện tại (chu trình cùng ngày Check-in, Check-out, hoàn tác Check-out, hoàn tác Check-in) hoặc phòng-đơn chưa từng đổi trạng thái trước lần Check-in thì `StatusDateSystem` về trống, để GATE-06 (Mở lại ngày) không chặn thừa vì phòng-đơn đã về Booked. | BR-M06-110, BR-M06-212, BR-M06-012, GATE-06, GAP-43 |
| R-06-10-13 | Hoàn tác xoá `ActualCheckInTime`, đặt `StatusChangedAt` về trống, tăng `CheckInUndoCount` thêm 1 mỗi lần, đồng bộ `ReservationRoomPrice.Status` về 1 và ghi `UpdatedUser`, `UpdatedDate` của phòng-đơn trong cùng giao dịch; `CheckInUndoCount` lớn hơn 0 làm Huỷ hoặc NoShow phòng-đơn này sau đó bắt buộc lý do (F-06-08). | BR-M06-110, BR-M06-162, BR-M06-125 |
| R-06-10-14 | Hoàn tác GIỮ NGUYÊN `RoomId`, `CheckInTime`, mọi dòng giá (`Price`, `IsEffective`) và mọi dòng `ReservationRoomCustomer`; KHÔNG xoá dòng nào. | BR-M06-110 |
| R-06-10-15 | Sau hoàn tác đơn tính lại theo hàm của BR-M06-004: phòng-đơn này là phòng `Checkin` duy nhất và không có phòng `Checkout` thì đơn về Booked (thứ tự 3); còn phòng-đơn `Checkin` khác thì đơn vẫn `Checkin` (thứ tự 1). | BR-M06-114, BR-M06-004, INV-11 |
| R-06-10-16 | Hoàn tác Check-in KHÔNG áp cho phòng-đơn `Checkout` (dùng F-06-14), phòng-đơn `Checkin` của ngày hệ thống khác, hay phòng-đơn không `Checkin`; sau khi ngày hệ thống đã đổi thì KHÔNG hoàn tác được. Hoàn tác KHÔNG huỷ giao dịch tiền (MOD-06 không ghi `Transaction`) và KHÔNG đổi `Room.HousekeepingStatus`. | BR-M06-113, BR-M06-011, GAP-21, GAP-43 |
| R-06-10-17 | Hoàn tác KHÔNG chạy theo lô: làm từng phòng-đơn, mỗi giao dịch đổi đúng một phòng-đơn; thao tác hàng loạt (F-06-11) không có hoàn tác. | BR-M06-110, INV-27, 16_NEW_BusinessFlow §2.15 |
| R-06-10-18 | Trong cùng TX-03 ghi EV-25 (Check-in được hoàn tác) vào hàng đợi sự kiện mang mã phòng-đơn, `RoomId`, lý do, ngày hệ thống; giao dịch lỗi thì không có sự kiện; phát qua outbox của lõi [chờ A-55]. MOD-07 huỷ hồ sơ khai báo lưu trú chưa khai báo (hồ sơ đã khai báo thì giữ và ghi chú "Cần huỷ khai báo", PC-9 chờ pháp chế); MOD-05 không nhận EV-25 (đọc VW-02, VW-03); MOD-14 KHÔNG nhận EV-25 nên không gửi thông báo khi hoàn tác. | BR-M06-112, EV-25, A-55, 16_NEW_BusinessFlow §2.15 |
| R-06-10-19 | Hành động nhạy cảm mã `M06-F10-UNDO_CHECKIN` (`default: deny`, CR-13): lý do bắt buộc; nhật ký thao tác của lõi ghi hành động `UndoCheckIn` kèm trạng thái trước (`Checkin`) và sau (`Booked`), ngày hệ thống, lý do, người thực hiện, `HotelId`; nhật ký đổi giá trị vào `adm.Log`, MỘT dòng mỗi trường đổi (danh sách trường ở R-06-10-20), ghi cùng TX-03; lõi từ chối ghi thì rollback. Vai trò nào được dùng mã này do lõi cấu hình sau; giai đoạn 1 luồng phẳng. | BR-M06-111, BR-M06-010, A-09, A-67, CR-04, CR-13, D12 |
| R-06-10-20 | Các trường có dòng nhật ký đổi giá trị khi hoàn tác: `ReservationRoom.Status` (Checkin → Booked), `StatusDateSystem` (cũ → mới), `PrevStatusDateSystem`, `ActualCheckInTime` (đã đặt giá trị → trống), `StatusChangedAt`, `CheckInUndoCount` (n → n + 1) và `Reservation.Status` khi đơn đổi; không có cột cá nhân nào của khách trong các trường này nên không áp quy tắc "đã đổi" không ghi giá trị của Q-62. | BR-M06-111, A-67, Q-62 [AI đề xuất] |
| R-06-10-21 | TX-03 không giữ khoá lâu hơn thời hạn cho phép: Đóng ngày, Mở lại ngày hoặc Sửa ngày giữ khoá `TimeSystem` hoặc `Room` quá CF-31 cộng 5 giây (CF-31 trống tính 60) thì lệnh nhận `ERR-BUSY` "Hệ thống đang đóng ngày, thử lại sau ít phút.", không ghi gì, không lưu theo `RequestId`. | BR-M06-008, BR-M06-009 |
| R-06-10-22 | Mục "Hoàn tác Check-in" chỉ hiện khi phòng-đơn `Checkin` và `StatusDateSystem` bằng ngày hệ thống; giao diện KHÔNG ẩn mục theo CF-48, quá hạn do máy chủ báo `QUA_THOI_HAN_HOAN_TAC`. | M06-F10-UNDO_CHECKIN, BR-M06-234 [AI đề xuất] |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý (mã `ERR-*` và mã vướng theo hợp đồng và SRS; tên có [AI đề xuất] do AI đặt). Thông điệp theo SRS.

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Phòng-đơn không còn `Checkin`, `StatusDateSystem` khác ngày hệ thống, hoặc `RoomId` lệch `ExpectedRoomId` | ERR-STATE | "Trạng thái đã thay đổi so với lúc bạn mở. Tải lại rồi làm lại."; lưu theo `RequestId`; giao diện sinh `RequestId` mới |
| Ngày hệ thống đọc lại dưới khoá lệch `ExpectedDate` | ERR-DAY | "Ngày hệ thống đã đổi từ [ngày cũ] sang [ngày mới]. Tải lại màn hình rồi làm lại."; không ghi; không lưu theo `RequestId` |
| Quá CF-48 phút kể từ `StatusChangedAt`, hoặc `StatusChangedAt` trống | QUA_THOI_HAN_HOAN_TAC | "Đã quá [n] phút kể từ lúc Check-in, không hoàn tác được"; không ghi |
| Lý do trống sau khi cắt khoảng trắng, hoặc vượt 500 ký tự | REASON_REQUIRED / LENGTH [AI đề xuất tên mã] | "Lý do không được để trống" hoặc câu độ dài dưới ô; không ghi |
| Phòng-đơn còn giao dịch hiệu lực ở một Folio của đơn | HAS_ACTIVE_TRANSACTION [AI đề xuất tên mã] | "Phòng còn giao dịch chưa huỷ, vui lòng huỷ trước khi hoàn tác"; không ghi |
| Phòng-đơn thuộc khách sạn khác hoặc `HotelId` lệch | HOTEL_MISMATCH [AI đề xuất tên mã] | Từ chối ở máy chủ, không ghi |
| Đóng ngày, Mở lại ngày hoặc Sửa ngày giữ khoá quá CF-31 cộng 5 giây | ERR-BUSY | "Hệ thống đang đóng ngày, thử lại sau ít phút."; giữ hộp và lý do đã nhập; không lưu theo `RequestId` |
| Gửi lại cùng `RequestId` đã Thành công | ERR-DUP | Trả kết quả cũ, không ghi lần hai |
| Khách sạn chưa có dòng `TimeSystem` | NO_SYSTEM_DATE [AI đề xuất tên mã; đã đổi từ NO_TIME_SYSTEM theo C1, Q-73] | "Khách sạn chưa có ngày hệ thống"; khoá hoàn tác |
| Hoàn tác phòng-đơn `Checkout`, `Booked`, `Cancel` hoặc `NoShow` | ERR-STATE | Từ chối; dùng F-06-14 cho `Checkout`, F-06-15 cho `Cancel` và `NoShow` |
| Phòng-đơn không còn | NOT_FOUND | "Dữ liệu không tồn tại" |

## Phạm vi dữ liệu & quyền
- Lễ tân chỉ thấy và hoàn tác phòng-đơn của khách sạn đang mở; không thấy phòng-đơn của khách sạn khác (A-10).
- Quyền theo `Controller/Action` ở SSO (A-09), tên ở tệp luồng §3: K10 `Reservation/UndoCheckIn`. Mã truy vết SRS (không dùng làm tên quyền): M06-F10-UNDO_CHECKIN, khai `default: deny` (CR-13).
- Giai đoạn 1 luồng phẳng: vai trò quản trị có mọi quyền (D12); SRS gán "lễ tân, và quản lý", tệp luồng chốt Lễ tân (A-19); tách quyền riêng về sau theo CR-13.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `ReservationRoom` | SELECT | `Id`, `ReservationId`, `HotelId`, `RoomId`, `Status`, `StatusDateSystem`, `PrevStatusDateSystem`, `StatusChangedAt`, `CheckInUndoCount`, `ActualCheckInTime` (khoá `ReservationRoom` trong TX-03; so `ExpectedStatus`, `ExpectedRoomId`) |
| `ReservationRoom` | UPDATE | `Status` (3 → 1), `StatusDateSystem`, `PrevStatusDateSystem` (về trống), `ActualCheckInTime` (về trống), `StatusChangedAt` (về trống), `CheckInUndoCount` (+1), `UpdatedDate`, `UpdatedUser`; không đổi `RoomId`, `CheckInTime` |
| `ReservationRoomPrice` | UPDATE | `Status` (về 1) của các dòng giá của phòng-đơn; không đổi `Price`, `IsEffective`, `RoomId`, không xoá dòng |
| `Reservation` | SELECT / UPDATE | SELECT `Id`, `HotelId`, `BookingReference`, `Status` (khoá `Reservation` độc quyền, đọc lại tập phòng-đơn của đơn); UPDATE `Status` (tính lại theo BR-M06-004), `UpdatedDate`, `UpdatedUser` |
| `Room` | SELECT | `Id`, `HotelId`, `Code` (khoá chia sẻ `Room` trong TX-03, chặn khoá phòng của MOD-02 xen vào; KHÔNG ghi `HousekeepingStatus`) |
| `Hotel` | SELECT | `CheckInUndoWithinMinutes` (CF-48), `GateRunTimeoutSeconds` (CF-31) |
| `TimeSystem` | SELECT | `Date` qua VW-01 (khoá chia sẻ hàng của khách sạn trong TX-03, giữ tới commit) |
| `Transaction` | SELECT | chỉ qua VW-06 của MOD-08: số giao dịch còn hiệu lực theo `UseReservationRoomId` ở mọi Folio của đơn và số dư; MOD-06 KHÔNG ghi, KHÔNG huỷ giao dịch |
| `CommandRequest` | SELECT / INSERT | `HotelId`, `RequestId`, `ResultCode` (`OK` hoặc `ERR-STATE`), `ReasonCode`, `ResultJson`, `CreatedDate` — tra trước mọi so sánh, lưu kết quả Thành công và `ERR-STATE` |
| `adm.Log` (lõi) | INSERT | nhật ký thao tác và nhật ký đổi giá trị từng trường (A-67), cùng TX-03; lỗi ghi thì TX-03 rollback |

Bảng của module khác đã có ở `sql-table/` nhưng không khai ở `tables:` vì chức năng này không đọc hay ghi trực tiếp: hồ sơ khai báo lưu trú `StayDeclaration` (MOD-07, A-70) do MOD-07 xử lý EV-25 (MOD-06 không đọc; F-07-01); thông báo (MOD-14, A-74; MOD-14 không nhận EV-25). Sự kiện EV-25 phát qua outbox của lõi [chờ A-55]; chưa có bảng `EventOutbox` ở PMS.

## Giao diện
[dev duyệt 2026-11-21] (Q-64, theo mặc định: chấp nhận các điểm đề xuất và điểm chung ở decisions.md; A-81) Căn cứ: loại màn, cỡ hộp, nút và thông báo lấy từ khung FE (`confirm` trong `fe-ui-catalog.yaml`; `ux/kinds/confirm.md`: hàng "Một bản ghi nhạy cảm, cần lý do vào nhật ký" dùng `confirmWithNote`); ô, nút và thông điệp lấy từ bảng Trường dữ liệu và Hành động của SRS (`04_F10_hoan-tac-check-in`). **SRS chỉ mô tả bằng chữ, không có mockup**, nên bố cục chi tiết là thiết kế mới của AI (D10). Hộp thoại đơn và menu hành động của dòng phòng-đơn thuộc F-06-01 và F-06-04: chức năng này chỉ thêm MỘT mục menu và MỘT hộp.

**Màn và luồng.** M1 Mục "Hoàn tác Check-in" ở menu hành động của dòng phòng-đơn trong hộp thoại đơn (chỉ hiện khi phòng-đơn `Checkin` và `StatusDateSystem` bằng ngày hệ thống) → M2 Hộp hoàn tác (`confirmWithNote`, `dialog-md`) → Xác nhận thành công thì đóng hộp, toast, nạp lại hộp thoại đơn; thất bại thì giữ hộp. Không có màn xem riêng và không có danh sách: chức năng là một thao tác trên dòng (D11).

**M2 — Hộp hoàn tác (`confirmWithNote`, `dialog-md`).** Tiêu đề "Hoàn tác Check-in phòng [mã phòng]?" (động từ + đối tượng). Thân theo thứ tự `confirm.md`: (1) hậu quả bằng `g-note` tông cảnh báo: "Phòng-đơn về Booked, giữ phòng, giá và khách; giờ vào thực bị xoá; hồ sơ khai báo lưu trú chưa khai báo bị huỷ. Giao dịch tiền KHÔNG tự huỷ: phòng không được còn giao dịch nào."; (2) đối tượng bằng `ct-info` (bảng): Phòng · Đơn (`BookingReference`) · Trạng thái "Checkin → Booked" · Ngày hệ thống · Check-in lúc · Còn hạn hoàn tác tới [giờ] ([CF-48] phút); (3) ô **Lý do*** (nhiều dòng, bắt buộc, ≤ 500 ký tự, đếm ký tự; lỗi "Lý do không được để trống"); (4) chân hộp: `Xác nhận hoàn tác` (nút chính, không phải nút nguy hiểm; khoá khi lý do trống hoặc đang xử lý) và nút phụ. Khi gửi: nút quay vòng, nút phụ khoá. Thất bại (`QUA_THOI_HAN_HOAN_TAC`, "Phòng còn giao dịch chưa huỷ, vui lòng huỷ trước khi hoàn tác", `ERR-STATE`, `ERR-BUSY`): toast cảnh báo và GIỮ hộp, không mất lý do đã gõ; `ERR-DAY`: toast "Ngày hệ thống đã đổi từ [ngày cũ] sang [ngày mới]. Tải lại màn hình rồi làm lại.", đóng hộp, nạp lại hộp thoại đơn.

**Hình phác (M2).**
```
 M2 (md) Hoàn tác Check-in phòng 201?                                    [x]
  (!) Phòng-đơn về Booked, giữ phòng, giá và khách; giờ vào thực bị xoá;
      hồ sơ khai báo chưa khai báo bị huỷ. Giao dịch tiền không tự huỷ.
  Phòng 201 | Đơn BK-2026-00017 | Checkin → Booked | Ngày hệ thống 14/11/2026
  Check-in lúc 09:05 | Còn hạn hoàn tác tới 09:20 (15 phút)
  Lý do*   [ Check-in nhầm phòng, khách chưa đến                  ]  36/500
                                              [Huỷ] [Xác nhận hoàn tác]
```

**Điểm cần dev quyết**
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-06-10-1 | Hộp hoàn tác là `confirmWithNote` (`facts` = `ct-info`, `noteRequired`, `confirmLabel` "Xác nhận hoàn tác"); giới hạn lõi: ghi chú ≤ 500 (đúng cột lý do), nút phụ viết cứng "Hủy" | Hộp tự dựng (`fe-patterns` §B18) nếu cần nút phụ "Huỷ" hoặc thêm khối kiểm điều kiện: nhiều việc hơn, lệch hộp lõi |
| UI-06-10-2 | Nhãn nút phụ theo hộp lõi là "Hủy"; SRS dùng "Huỷ" (cùng điểm với UI-11-02-9) | Thống nhất "Huỷ" toàn dự án: cần sửa hộp lõi hoặc dùng hộp tự dựng |
| UI-06-10-3 | Mục menu hiện theo SRS: chỉ khi `Checkin` và `StatusDateSystem` bằng ngày hệ thống; hết hạn CF-48 thì máy chủ báo (không ẩn mục) | Ẩn hoặc khoá mục kèm tooltip "Đã quá [n] phút kể từ lúc Check-in" khi đã quá CF-48 (giao diện phải biết `StatusChangedAt` và CF-48: thêm cột công bố ở VW-03 và VW-07) |
| UI-06-10-4 | Hộp hiện sẵn "Còn hạn hoàn tác tới [giờ]" tính từ `StatusChangedAt` cộng CF-48 để người dùng biết còn bao lâu; chỉ là thông tin, máy chủ vẫn quyết định | Không hiện hạn: gọn hơn nhưng người dùng chỉ biết khi bị chặn |
| UI-06-10-5 | Kiểm điều kiện (3) giao dịch hiệu lực ở lúc gửi lệnh, báo bằng toast; không kiểm trước khi mở hộp | Kiểm trước khi mở hộp (đọc VW-06) và khoá nút kèm liên kết "Mở Folio" (F-08-01): ít vòng lặp hơn nhưng thêm một lần đọc và một đường điều hướng ngoài SRS |
| UI-06-10-6 | Không có Xuất / Nhập Excel; không có nút `Lịch sử` ở hộp (điểm chung C3) | Thêm `Lịch sử` ở đầu hộp: nhật ký của lõi đã có ở hộp thoại đơn |

> **dev 2026-12-03 (decisions #92 — thiết kế lại hộp vệ tinh nhóm A, `_contracts/modules/Reservation/ui-review-ve-tinh-A.md`):** Hộp hoàn tác `dialog-md`: khối đối tượng MỘT cột nhãn 96 px (Phòng · Lưu trú · Đơn · Trạng thái «Đang ở → Đã đặt» · Check-in lúc ‹dd/MM/yyyy HH:mm› · còn hạn tới ‹HH:mm› (n phút) · Ngày HT); ngày giờ qua formatter lõi (không ISO); nút chính «Hoàn tác Check-in» KHÔNG tô nguy hiểm; chặn ⇒ note lỗi + «Mở Folio» + MỘT nút «Tải lại» ở chân; Lý do* tooltip, lỗi đỏ trên ô. Khuôn chung nhóm A: thứ tự thân theo `confirm.md` của lõi (hậu quả → đối tượng → tiền → MỘT hộp cảnh báo gộp → ô nhập); MỘT nút chính tô đặc, bo pill, ghi đúng động từ + đối tượng; lỗi ô đỏ trên ô (nút chính chỉ khoá khi vướng không thuộc ô); không dòng lỗi xám ở đáy; ngày giờ `dd/MM/yyyy HH:mm` qua formatter lõi; không mã nội bộ phòng-đơn ở tiêu đề / bảng.

## Còn mở
- Giao diện: dev đã duyệt theo mặc định ngày 2026-11-21 (A-81).
- OQ-M06-079 (SRS) — `StatusChangedAt` sau hoàn tác Check-out (F-06-14) hoặc hoàn tác Huỷ hoặc NoShow (F-06-15) ghi giờ hoàn tác hay giữ giá trị cũ: ảnh hưởng thời hạn CF-48 nếu sau đó hoàn tác Check-in. Đang dùng mặc định "ghi giờ hoàn tác" (đúng nghĩa "đổi gần nhất"): thời hạn tính từ lần đổi trạng thái cuối (R-06-10-4).
- SRS (`00_index`) ghi tác nhân "Quản lý; Lễ tân" và F10 "Lễ tân, và quản lý"; tệp luồng chốt Lễ tân (A-19). Theo tệp luồng; chưa lệch hành vi vì luồng phẳng (D12).
- PC-9 (chờ pháp chế): hồ sơ khai báo đã khai báo khi hoàn tác Check-in thì MOD-07 giữ nguyên và ghi chú "Cần huỷ khai báo" (việc của MOD-07, không thuộc chức năng này).
- Mã hành động nhật ký `UndoCheckIn` ở `EProcessLogAction` giá trị 9 (K10) đã có ở `enums.md`.
- Đã sửa theo soát chéo: R-06-10-5 ghi rõ phòng-đơn về `Checkin` qua K11 (hoàn tác Check-out, F-06-14) thì `StatusChangedAt` là giờ hoàn tác và hạn CF-48 tính từ đó (OQ-M06-079); mã lỗi chưa có ngày hệ thống là `NO_SYSTEM_DATE` (C1).
- **ĐỢT 3 (A-104): sau #31 Folio; không hiện thực ở đợt 1 của #28.**
