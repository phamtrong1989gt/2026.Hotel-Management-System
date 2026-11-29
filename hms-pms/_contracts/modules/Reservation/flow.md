# Flow — Reservation (đợt 1: K01 Create, K04 AssignRoom, K05 CheckIn, F-06-09 guests)

Nguồn: F-06-02 / 03 / 05 / 09 «Luồng chính» + R-06-02-14…18, R-06-03-10…12, R-06-05-4…26, R-06-09-6…8, -38. Không máy trạng thái mới ở đợt 1: `ReservationRoom.Status` Booked → Checkin (K05); đơn Booked (K01); xếp phòng giữ nguyên trạng thái (K04).

## CreateReservation (K01 — TX-01)
1. Hình dạng `RequestId`; tra `CommandRequest` (OK ⇒ trả đơn cũ `ERR-DUP`; `ERR-STATE` ⇒ câu cũ).
2. Kiểm người đặt TRƯỚC giao dịch (R-06-02-18/19): họ tên + ít nhất một cách liên hệ, định dạng điện thoại / email; kiểm hình dạng dòng loại phòng, giá nhập tay (lý do bắt buộc, 0…9999999999999), `HoldUntil`.
3. Thời hạn khoá = `Hotel.GateRunTimeoutSeconds ?? 60` + 5 giây.
4. TX-01 (ReadCommitted): khoá S `TimeSystem` → đọc ngày hệ thống (trống ⇒ `NO_SYSTEM_DATE`) → ngày nhận ≥ ngày hệ thống, ngày trả sau ngày nhận / giờ trả sau giờ nhận → khoá ngoại cùng khách sạn (Partner, PartnerGroup, Customer, RoomType: 403 / «không thuộc khách sạn này») → Payment / BookingStatus đang Sử dụng → `OnlineCode` trùng → tổng phòng-đơn ≤ CF-10 (`ERR-LIMIT`) → tồn: vượt Tồn quá CF-16 ⇒ `ERR-LIMIT` → giá từng đêm (VW-08 một lần mỗi loại phòng / đêm) hoặc giá nhập tay, thiếu ⇒ `THIEU_GIA`; thuê giờ ⇒ kiểm có bảng giá giờ `THIEU_MOC_GIO` → cấp `BookingReference` → INSERT `Reservation`, N `ReservationRoom` (Booked, RoomId trống), `ReservationRoomPrice` → nhật ký `Create` (+ một dòng mỗi dòng giá nhập tay) → EV-01 → `CommandRequest` OK.
5. Chờ khoá quá hạn ⇒ `ERR-BUSY`, không lưu. Lỗi khác ⇒ rollback cả giao dịch (không tiêu số).

## AssignRoom (K04 — TX-02)
1. `RequestId` → tra. 2. TX-02: khoá S `TimeSystem` → khoá X `Room` (phòng mới và `ExpectedRoomId`, Id tăng dần) → khoá X `ReservationRoom` → đọc lại: Status ≠ Booked hoặc RoomId ≠ `ExpectedRoomId` ⇒ `ERR-STATE` (lưu theo RequestId ở giao dịch riêng). 3. Kiểm theo thứ tự R-06-03-4: cùng khách sạn → `Status` phòng → cùng loại → khoá hiệu lực (RoomBlockRules) → trùng lịch INV-15 (`ERR-ROOM` nêu BookingReference). 4. Ghi `RoomId`, `UpdatedDate/User`, `RoomId` các dòng giá hiệu lực ≥ ngày hệ thống → nhật ký `AssignRoom` + «RoomId: cũ → mới» → EV-02 → OK.

## CheckIn (K05 — TX-03)
Precheck (GET): thứ tự (1) RoomId → (2) phòng dùng được → (2A) đơn không tạm giữ → (2B) có gán ROOM_DAY / ROOM_HOUR → (3) ngày nhận = ngày hệ thống → (4) không phòng-đơn Checkin khác → giấy tờ khách (R-06-05-10) → cảnh báo mềm (R-06-05-13).
Lệnh: `RequestId` → TX-03: khoá S `TimeSystem` → khoá S `Room` → khoá X `Reservation` → đọc lại tập phòng-đơn → khoá X `ReservationRoom` → `ExpectedStatus` / `ExpectedRoomId` (`ERR-STATE`) / `ExpectedDate` (`ERR-DAY`) → kiểm lại phòng, tạm giữ, còn khách → giá đêm còn lại → `Status` 3 + `ActualCheckInTime` (UTC+7) + `StatusDateSystem` + `PrevStatusDateSystem` + `StatusChangedAt` → dòng giá `Status` 3 → khách gán lúc Booked nhận `CheckInTime = ActualCheckInTime` → `Reservation.Status` tính lại (KHÔNG điền UpdatedDate) → nhật ký `CheckIn` → EV-03 → OK. Vỡ `UX_ReservationRoom_RoomId_Checkin` ⇒ rollback, `ERR-ROOM`. CMD-09 SAU commit.

## Khách trong phòng (TX-10 — không khoá TimeSystem)
Khoá X `ReservationRoom` → khoá S `Customer` → `ExpectedStatus` (đã sang nhóm Cuối ⇒ `ERR-STATE`) → gán / sửa giờ / gỡ / tick theo R-06-09-3…25 → nhật ký (không giá trị cá nhân) → EV-19.
