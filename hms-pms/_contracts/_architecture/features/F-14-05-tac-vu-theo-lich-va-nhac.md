---
id: F-14-05
name: Tác vụ theo lịch và nhắc
module: Notification
module_no: 14
actor: Hệ thống — Hệ thống
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §2.11 §3 K73, doc/modules/MOD-14_thong-bao-tu-dong/04_F05_tac-vu-theo-lich-va-nhac.md, doc/modules/MOD-14_thong-bao-tu-dong/01_quy-tac-chung.md, doc/modules/MOD-14_thong-bao-tu-dong/05_du-lieu.md, doc/modules/MOD-14_thong-bao-tu-dong/06_tich-hop.md, doc/modules/MOD-14_thong-bao-tu-dong/07_nghiem-thu_F05.md, doc/modules/MOD-14_thong-bao-tu-dong/08_diem-mo.md, A-09, A-10, A-18, A-49, A-50, A-51, A-55, A-60, A-67, A-74, A-101, Q-42, Q-43, Q-44, Q-62, Q-69, Q-70, BR-M14-001, BR-M14-002, BR-M14-003, BR-M14-004, BR-M14-005, BR-M14-006, BR-M14-007, BR-M14-060, BR-M14-061, BR-M14-062, BR-M14-063, BR-M14-064, BR-M14-065, BR-M14-066, BR-M14-067, BR-M14-068, BR-M14-069, BR-M14-070, BR-M14-071, BR-M14-091, BR-M14-098, BR-M14-103, BR-M14-114, LF-M14-07, LF-M14-08, XF-13 bước 7, XF-17 bước 3, EV-17, EP-13, DC-01, DC-14, GAP-24, GAP-35, GAP-36, CF-07, CF-22, CR-02, CR-05, CR-06, CR-07, CR-11, CR-12, INV-05, D12, D93, OQ-M14-001, OQ-M14-021, OQ-M14-023, OQ-M14-030, OQ-M14-046]
tables:
  - sql-table/NotificationScheduleState.sql | doc-ghi
  - sql-table/NotificationLog.sql | doc-ghi
  - sql-table/NotificationRule.sql | chi-doc
  - sql-table/NotificationHotelSetting.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
  - sql-table/TimeSystem.sql | chi-doc
  - sql-table/Reservation.sql | chi-doc
  - sql-table/ReservationRoom.sql | chi-doc
  - sql-table/ReservationRoomCustomer.sql | chi-doc
  - sql-table/Customer.sql | chi-doc
enums: [ENotificationTriggerCode, ENotificationChannel, ENotificationLogStatus, ENotificationReasonCode, EReservationRoomStatus, ERentalType]
open: []
---

# F-14-05 — Tác vụ theo lịch và nhắc

## Mục tiêu
Quét theo ngày hệ thống và giờ Việt Nam (UTC+7) để phát sự kiện EV-17 cho bốn loại mốc nhắc (nhắc trước ngày Check-in, nhắc trước giờ Check-out, chúc mừng sinh nhật, nhắc hạn giữ phòng), rồi gửi nhắc qua khung gửi chung hoặc hiện cảnh báo nội bộ. Quản lý khách sạn xem trạng thái quét của từng loại mốc và bấm `Chạy ngay` khi cần. Bộ hẹn giờ này là điểm mở rộng chung (EP-13): module khác nhận EV-17 để làm việc của mình.

Chức năng thuộc MỘT key ở luồng 11 (tệp luồng `16_NEW_BusinessFlow.md` mục 2.11 và §3), do **Hệ thống** làm, tình trạng `he-thong`:

| Key | Tên | Hành động nhật ký | Trạng thái (từ → sang) | Quyền ở tệp luồng |
|---|---|---|---|---|
| **K73** | Gửi thông báo tự động theo sự kiện hoặc theo lịch (kể cả cảnh báo vận hành nội bộ và tự thử lại khi `Failed` theo CF-22; quản lý có nút Chạy ngay), ghi MỘT dòng nhật ký mỗi lần xử lý | — | — → `TB.DaGhi` | — |

K73 gom ba nguồn kích hoạt (A-50): sự kiện nghiệp vụ, **lịch quét theo ngày hệ thống và giờ chuẩn khách sạn (chức năng này)** và cảnh báo vận hành nội bộ (F-14-06). Chức năng này làm phần "lịch": quét ứng viên, phát EV-17 và xử lý EV-17 (kiểm lại đối tượng rồi giao cho khung gửi của F-14-04, nơi dòng nhật ký `TB.DaGhi` được ghi). Nút `Chạy ngay` là thao tác con của K73, không là key riêng (tệp luồng §2.11). Màn xem trạng thái quét là thao tác chỉ xem. Phần tự thử lại, che địa chỉ hết hạn lưu cùng chạy trong lượt của bộ lập lịch nhưng thuộc F-14-04; gộp lô và nhóm EV-20 thuộc F-14-02; dải thông tin "chưa đóng ngày" hiện ở F-14-06.

## Tiền điều kiện
- Bộ lập lịch của nền tảng chạy tác vụ theo chu kỳ `ScanIntervalMinutes` của từng khách sạn (CF-22); chưa có hình dạng bộ lập lịch ở lõi (xem Còn mở). Chỉ quét khách sạn đang Sử dụng (`Hotel.Status`).
- Khách sạn có ít nhất một quy tắc hoạt động của loại mốc thì quét mới có việc (quy tắc, mẫu: F-14-01, F-14-02). Ba loại theo ngày hệ thống còn cần ngày hệ thống (`TimeSystem`) không nhỏ hơn ngày đồng hồ; `HOLD_UNTIL` không cần.
- EV-17 phát và nhận qua outbox và inbox của lõi [chờ A-55]; chưa có bảng `EventOutbox`, `EventInbox` ở PMS.
- Màn xem và `Chạy ngay`: người dùng đã đăng nhập qua SSO, vai trò Quản lý khách sạn, đang mở một khách sạn, chọn rồi không đổi (A-10, D13; quyền theo `Controller/Action`, A-09, luồng phẳng D12).

## Luồng chính
**Quét theo lịch cho một khách sạn — K73 (LF-M14-07, M14-F05)**
1. Bộ lập lịch chạy theo chu kỳ, hoặc người dùng bấm `Chạy ngay`; lấy danh sách khách sạn đang Sử dụng; mỗi khách sạn quét độc lập, lỗi ở một khách sạn không dừng khách sạn khác.
2. Đọc giờ đồng hồ t theo UTC+7; với ba loại mốc theo ngày hệ thống đọc thêm ngày hệ thống D. Khách sạn chưa có D, hoặc D nhỏ hơn ngày của đồng hồ (chưa đóng ngày): bỏ ba loại mốc này, ghi `LastError` và `DaySkipSince`; `HOLD_UNTIL` vẫn quét.
3. Với mỗi loại mốc: chọn quy tắc áp dụng của khách sạn; không có quy tắc hoạt động thì bỏ loại mốc (không có ứng viên, không ghi dòng).
4. Với mỗi quy tắc: kiểm cổng giờ rồi tìm ứng viên theo loại (R-14-05-8 đến R-14-05-11).
5. Bỏ ứng viên đã có dòng nhật ký cùng khoá nhắc; với ứng viên còn lại ghi một EV-17 vào outbox của lõi [chờ A-55] mang `RuleId`, loại mốc, `TargetDate`, mã đối tượng, thời điểm.
6. Cập nhật `NotificationScheduleState` của (`HotelId`, loại mốc): `LastScanAt`, số ứng viên, số EV-17 đã phát, `LastError`, `DaySkipSince`.
7. Cùng lượt, KỂ CẢ khi bước 2 bỏ ba loại mốc: chạy tự thử lại thông báo `Failed` (F-14-04), gửi dòng đệm lô quá 24 giờ và các nhóm EV-20 ngoài lô rồi xoá dòng đệm đã gửi và dòng đệm đã gộp quá 7 ngày (`NotificationBatchItem`, F-14-02 R-14-02-57, R-14-02-70, R-14-02-71), rồi che địa chỉ hết hạn lưu (F-14-04) ở cuối lượt để không làm trễ quét nhắc; không phụ thuộc ngày hệ thống.

**Xử lý EV-17 — K73 (LF-M14-08)**
1. MOD-14 nhận EV-17 do chính mình phát (không đồng bộ); `EventId` đã xử lý thì bỏ qua.
2. Lấy quy tắc theo `RuleId`; quy tắc không còn hoạt động hoặc không còn trong tập áp dụng thì dừng, không ghi nhật ký.
3. Kiểm lại đối tượng tại thời điểm xử lý (R-14-05-16): đã đổi thì ghi Skipped `DA_DOI_TRANG_THAI`, đã quá hạn thì ghi Skipped `QUA_HAN`.
4. Xác định người nhận (R-14-05-17) và chạy khung gửi của F-14-04 cho quy tắc đó: một dòng nhật ký cho mỗi người nhận; `HOLD_UNTIL` ghi MỘT dòng Internal Sent kèm tiêu đề và nội dung để hiện ở F-14-06.
5. Module khác có thể nhận cùng EV-17 để làm việc của mình, lọc theo loại mốc; MOD-14 không chờ và không phụ thuộc họ (EP-13).

**Xem trạng thái quét (M14-F05-VIEW)**
1. Người dùng mở chức năng: máy chủ đọc ngày hệ thống (`TimeSystem`) và các dòng `NotificationScheduleState` của khách sạn đang mở, rồi đếm quy tắc hoạt động đang áp dụng của từng loại mốc.
2. Khách sạn có ngày hệ thống: hiện ngày hệ thống, giờ hiện tại UTC+7 và bốn dòng loại mốc. Chưa có ngày hệ thống: hiện "Khách sạn chưa có ngày hệ thống" và khoá `Chạy ngay`.
3. Bấm `Làm mới`: đọc lại và cập nhật các ô.

**Chạy ngay (M14-F05-RUN_NOW)**
1. Người dùng bấm `Chạy ngay`: hộp xác nhận nêu khách sạn và ngày hệ thống. Bấm `Hủy` thì đóng, không quét.
2. Bấm `Xác nhận chạy`: máy chủ chạy bước 2 đến 6 của quét theo lịch cho khách sạn đã chọn với cả bốn loại mốc, cùng logic và cùng cổng giờ (không bỏ qua cổng giờ).
3. Quét xong: hiện số ứng viên và số EV-17 đã phát, cập nhật `NotificationScheduleState`; nhắc được gửi sau đó theo xử lý EV-17. Quét lỗi: hiện thông điệp lỗi, ghi `LastError`, không gửi gì.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-14-05-1 | `NotificationScheduleState` có `HotelId` bắt buộc, không đổi sau khi tạo, và duy nhất cùng `TriggerCode`: mỗi (`HotelId`, `TriggerCode`) thuộc bốn loại mốc có đúng MỘT dòng, tạo ở lần quét đầu của khách sạn. Màn xem chỉ xử lý khách sạn đang mở; mã của khách sạn khác coi như không tìm thấy ("Dữ liệu không tồn tại"), kể cả khi gọi thẳng API. | BR-M14-001, BR-M14-069, A-10, INV-05 |
| R-14-05-2 | Mọi giờ trong ngày theo UTC+7. So sánh theo ngày dùng ngày hệ thống D của khách sạn (đọc `TimeSystem`); so sánh giờ trong ngày dùng giờ đồng hồ t. Chức năng không đổi ngày hệ thống. | BR-M14-002, BR-M14-061, DC-01, GAP-24 |
| R-14-05-3 | Tác vụ do bộ lập lịch của nền tảng chạy theo chu kỳ `ScanIntervalMinutes` của TỪNG khách sạn (CF-22, mặc định 15 phút, khoảng 5 đến 60; bộ lập lịch gọi đủ dày để mỗi khách sạn quét đúng chu kỳ của mình) và khi người dùng bấm `Chạy ngay`. Chỉ quét khách sạn đang Sử dụng. Mỗi khách sạn quét độc lập. Khách sạn chưa có dòng tham số thì dùng mặc định (CR-07). | BR-M14-060, CF-22, GAP-35, CR-07 |
| R-14-05-4 | Cùng lượt chạy của bộ lập lịch, MOD-14 còn chạy tự thử lại thông báo Failed còn trong tuổi tối đa của chuỗi (F-14-04), gửi dòng đệm lô quá 24 giờ và các nhóm EV-20 ngoài lô (F-14-02 R-14-02-57, R-14-02-70), xoá thật dòng đệm đã gộp quá 7 ngày (`NotificationBatchItem`, F-14-02 R-14-02-71; SRS nêu hạn xoá nhưng không nêu bước chạy xoá nên đặt ở lượt này [AI đề xuất]), rồi che địa chỉ hết hạn lưu theo lô tối đa 1000 dòng (F-14-04) Ở CUỐI lượt. Các việc này chạy kể cả khi ba loại mốc theo ngày hệ thống bị bỏ và không phụ thuộc ngày hệ thống. | BR-M14-060, LF-M14-07 bước 7, BR-M14-082, Q-73 [AI đề xuất cho bước xoá dòng đệm] |
| R-14-05-5 | Khách sạn chưa có ngày hệ thống thì bỏ ba loại mốc theo ngày hệ thống (`CHECKIN_REMINDER`, `CHECKOUT_REMINDER`, `BIRTHDAY_GREETING`) và ghi `LastError` "Khách sạn chưa có ngày hệ thống". Màn xem hiện cùng câu và khoá nút `Chạy ngay`. | BR-M14-061, AC-M14-064 |
| R-14-05-6 | D nhỏ hơn ngày của đồng hồ (khách sạn chưa đóng ngày): bỏ lần quét của ba loại mốc theo ngày hệ thống, ghi `LastError` "Ngày hệ thống nhỏ hơn ngày đồng hồ: chưa đóng ngày" và đặt `DaySkipSince` (R-14-05-23); KHÔNG phát EV-17 của ba loại này cho tới khi D không còn nhỏ hơn ngày đồng hồ. | BR-M14-061, BR-M14-114 |
| R-14-05-7 | `HOLD_UNTIL` KHÔNG thuộc quy tắc R-14-05-6: quét theo đồng hồ UTC+7 và `HoldUntil` của đơn, không đọc D, nên vẫn quét khi khách sạn chưa đóng ngày. | BR-M14-091, BR-M14-061 |
| R-14-05-8 | `CHECKIN_REMINDER`: với mỗi quy tắc áp dụng, ngày mục tiêu T bằng D cộng `LeadOffset` ngày (đơn vị ngày). Chỉ quét khi t không nhỏ hơn `SendAtTime` của quy tắc. Ứng viên là mỗi đơn có ít nhất một phòng-đơn Booked có ngày nhận (phần ngày của `CheckInTime`) bằng T. `TargetDate` là T. | BR-M14-062, XF-17 bước 3 |
| R-14-05-9 | `CHECKOUT_REMINDER`: ứng viên là mỗi đơn có ít nhất một phòng-đơn Checkin, thuê theo ngày (`RentalType`), có ngày trả (phần ngày của `CheckOutTime`) bằng D, khi giờ chuẩn trả phòng của phòng-đơn trừ `LeadOffset` phút (đơn vị phút) không lớn hơn t VÀ t nhỏ hơn giờ chuẩn đó. Giờ chuẩn là `StdCheckOutTime` của phòng-đơn; trống thì giờ chuẩn hiện hành của khách sạn (`Hotel.SettingCheckOutTime`, CF-07). Phòng-đơn thuê theo giờ không có nhắc trả phòng. Đơn nhiều phòng-đơn: nhắc khi ít nhất một phòng-đơn thoả điều kiện, biến lấy phòng-đơn trả sớm nhất. `TargetDate` là D. | BR-M14-063, CF-07, GAP-36, OQ-M14-023 |
| R-14-05-10 | `BIRTHDAY_GREETING` (tuỳ chọn, quy tắc mặc định của khách sạn không hoạt động, `LeadOffset` 0 ngày, `SendAtTime` 09:00): T bằng D cộng `LeadOffset` ngày; chỉ quét khi t không nhỏ hơn `SendAtTime`. Ứng viên là mỗi khách đang có mặt trong phòng-đơn Checkin của khách sạn (đọc phòng-đơn Checkin rồi khách của từng phòng-đơn, phân trang DC-14) có `Birthday` cùng ngày và tháng với T và `IsAnonymized` false; sinh nhật 29/02 tính là 28/02 ở năm không nhuận. Hồ sơ khách đọc kèm `HotelId` của khách sạn đang quét. `TargetDate` là T. | BR-M14-064, BR-M14-097, DC-14, OQ-M14-001 |
| R-14-05-11 | `HOLD_UNTIL` (nhắc hạn giữ phòng, kênh Internal): ứng viên là các đơn tạm giữ `IsHold` true còn ít nhất một phòng-đơn Booked, có `HoldUntil` không trống, chưa qua và không sau thời điểm hiện tại của đồng hồ UTC+7 cộng `LeadOffset` phút (cả ngày và giờ); đọc theo trang (DC-14), KHÔNG đọc mọi đơn của khách sạn. Đơn `IsHold` false KHÔNG bao giờ là ứng viên kể cả khi `HoldUntil` còn giá trị cũ; đơn đã qua `HoldUntil` không còn là ứng viên. `TargetDate` là ngày của `HoldUntil`. | BR-M14-091, DC-14, D93 |
| R-14-05-12 | Quy tắc mặc định `HOLD_UNTIL` của mỗi khách sạn (A-101) hoạt động, `LeadOffset` 60 phút, không có `SendAtTime`; loại này thuộc nhóm vận hành nội bộ: không kiểm đồng ý, không cần nhà cung cấp, không có người nhận cá nhân. Khóa chống trùng theo (đơn, ngày của `HoldUntil`): đổi `HoldUntil` sang NGÀY khác thì có nhắc mới, đổi trong cùng ngày thì không nhắc lại. | BR-M14-091, OQ-M14-021 |
| R-14-05-13 | Với mỗi (quy tắc, ứng viên) ghi MỘT EV-17 vào outbox của lõi [chờ A-55] mang `RuleId`, loại mốc (`MilestoneType`, bằng `TriggerCode` của quy tắc), `TargetDate`, mã đối tượng (mã đơn với `CHECKIN_REMINDER`, `CHECKOUT_REMINDER`, `HOLD_UNTIL`; mã khách với `BIRTHDAY_GREETING`) và thời điểm tới mốc (UTC+7). EV-17 do MOD-14 phát và nhận, không đồng bộ. | BR-M14-065, EV-17, CR-12, A-55 |
| R-14-05-14 | Chống gửi trùng ở bước quét: bỏ ứng viên đã có dòng `NotificationLog` có `DedupKey` cùng tiền tố `<TriggerCode>:<Phạm vi>:<Channel>:`; khi xử lý, `DedupKey` đầy đủ được kiểm lại ở khung gửi. Quét lặp nhiều lần trong ngày, hai lần quét chạy đồng thời, hoặc mở lại ngày rồi đóng lại (ngày hệ thống quay về giá trị cũ) đều không gửi trùng vì khoá có ngày mục tiêu. | BR-M14-066, XF-13 bước 7 |
| R-14-05-15 | Khi xử lý EV-17, kiểm quy tắc theo `RuleId` còn hoạt động và còn trong tập áp dụng của khách sạn (chọn quy tắc: F-14-02); không còn thì dừng, không ghi nhật ký. | LF-M14-08 bước 2, BR-M14-025 |
| R-14-05-16 | Khi xử lý EV-17, kiểm lại đối tượng còn hợp lệ: `CHECKIN_REMINDER` còn phòng-đơn Booked của đơn có ngày nhận bằng `TargetDate`; `CHECKOUT_REMINDER` còn phòng-đơn Checkin của đơn có ngày trả bằng `TargetDate` và giờ hiện tại nhỏ hơn giờ chuẩn trả phòng; `BIRTHDAY_GREETING` khách còn trong phòng-đơn Checkin và chưa ẩn danh hoá; `HOLD_UNTIL` đơn vẫn `IsHold` true, còn ít nhất một phòng-đơn Booked và `HoldUntil` vẫn thuộc ngày `TargetDate`. Không còn hợp lệ thì ghi Skipped `DA_DOI_TRANG_THAI` (đơn huỷ, khách đã trả phòng, hạn giữ đã đổi, đơn đã bỏ tạm giữ), hoặc `QUA_HAN` khi đã quá ngày mục tiêu hay quá giờ chuẩn trả phòng; cùng kiểm này áp cho mỗi lần tự thử lại và Gửi lại (F-14-04). | BR-M14-067, BR-M14-098 |
| R-14-05-17 | Người nhận khi xử lý EV-17: người đặt của đơn (xác định theo F-14-02) với `CHECKIN_REMINDER` và `CHECKOUT_REMINDER`; chính khách với `BIRTHDAY_GREETING`; `HOLD_UNTIL` không có người nhận cá nhân (kênh Internal). Nhóm nhắc và tiếp thị kiểm đồng ý ở khung gửi (F-14-04); `HOLD_UNTIL` không kiểm. | LF-M14-08 bước 4, BR-M14-030, GAP-12 |
| R-14-05-18 | Giờ yên tĩnh và trần số tin mỗi khách mỗi ngày CHƯA quy định: nhắc chỉ bị chặn dưới `SendAtTime` của quy tắc (cổng giờ), không bị cửa sổ giờ yên tĩnh; khách có ba đơn nhận ba nhắc cùng ngày. Chờ pháp chế. | BR-M14-062, OQ-M14-030, PC-5 |
| R-14-05-19 | Điểm mở rộng EP-13: loại mốc là chuỗi; module khác đăng ký loại mốc của mình bằng một dòng `NotificationRule` theo khách sạn (A-101) có `TriggerCode` là chuỗi loại mốc đó và `LeadOffset`, rồi nhận EV-17 và lọc theo loại mốc. Bốn loại mốc của MOD-14 là `CHECKIN_REMINDER`, `CHECKOUT_REMINDER`, `BIRTHDAY_GREETING`, `HOLD_UNTIL`; MOD-14 không gửi thông báo cho loại mốc ngoài bốn loại và không chờ bên nhận khác. Giai đoạn 1 chưa có loại mốc đăng ký nào. | BR-M14-068, EP-13, CR-05, CR-02, CR-11 |
| R-14-05-20 | `NotificationScheduleState` là bảng trạng thái ghi đè được, không phải nhật ký: mỗi lần quét cập nhật `LastScanAt` (UTC+7), `LastCandidateCount`, `LastEmittedCount`, `LastError` (trống khi quét không lỗi) và `DaySkipSince`. `BusinessDate`, `ClockNow` và `ActiveRuleCount` của màn xem là cột TÍNH RA, không lưu. | BR-M14-069, BR-M14-061 |
| R-14-05-21 | Quét trễ: lượt quét cách `LastScanAt` cũ quá 1,5 lần `ScanIntervalMinutes` thì ghi `LastError` "Quét trễ: [n] phút kể từ lần quét trước"; vẫn quét bình thường và KHÔNG chạy bù ngoài cửa sổ nhắc (cửa sổ nhắc loại phút rộng hơn hai chu kỳ nên một lượt trễ vẫn nằm trong cửa sổ). | BR-M14-103, BR-M14-069 |
| R-14-05-22 | Ràng buộc nhắc loại phút với chu kỳ quét: cửa sổ nhắc của `CHECKOUT_REMINDER` và `HOLD_UNTIL` rộng đúng `LeadOffset` phút nên `ScanIntervalMinutes` cần không lớn hơn một nửa `LeadOffset` nhỏ nhất của các quy tắc hoạt động loại phút trong tập áp dụng. Khách sạn nào vẫn vi phạm lúc quét (đã xác nhận lưu, hoặc `ScanIntervalMinutes` đổi sau) thì ghi `LastError` "Chu kỳ quét [x] phút quá lớn so với số phút nhắc [y] của quy tắc [TriggerCode]" vào dòng của loại mốc đó và VẪN quét theo chu kỳ hiện có, không dừng. Việc cảnh báo và xác nhận lúc lưu (không chặn) thuộc F-14-02 và F-14-03. | BR-M14-103, CF-22 |
| R-14-05-23 | `DaySkipSince` ghi thời điểm của lần quét đầu tiên trong chuỗi liên tiếp bị bỏ ba loại mốc theo ngày hệ thống vì chưa đóng ngày, và được xoá (trống) ở lần quét đầu tiên không bị bỏ; `HOLD_UNTIL` luôn trống (có CHECK ở cơ sở dữ liệu). Từ lần quét thứ ba liên tiếp bị bỏ (thời điểm hiện tại cách `DaySkipSince` không dưới hai lần `ScanIntervalMinutes`) F-14-06 hiện dải thông tin. | BR-M14-114, OQ-M14-046 |
| R-14-05-24 | Chạy ngay quét MỘT lần cho khách sạn đã chọn với cả bốn loại mốc, cùng logic và cùng cổng giờ như quét theo lịch (KHÔNG bỏ qua cổng giờ). Hộp xác nhận hiện trước khi chạy; kết quả hiện số ứng viên và số EV-17 đã phát. Bấm nhiều lần không gây gửi trùng (R-14-05-14). Nút khoá khi khách sạn chưa có ngày hệ thống; nút `Xác nhận chạy` khoá khi đang xử lý. | BR-M14-070, BR-M14-066 |
| R-14-05-25 | Tác vụ quét KHÔNG ĐƯỢC ghi, sửa hay xoá dữ liệu của module khác; chỉ đọc (khách sạn, đơn, phòng-đơn, khách, ngày hệ thống) và ghi EV-17 cùng `NotificationScheduleState`. Dữ liệu đơn, phòng-đơn, khách không đổi sau khi quét. | BR-M14-071, CR-06 |
| R-14-05-26 | Mọi cột của MOD-14 KHÔNG chứa số giấy tờ; chức năng này chỉ đọc cột tối thiểu của khách (mã, ngày sinh, cờ ẩn danh hoá) và không đọc số giấy tờ. | BR-M14-006, D90 |
| R-14-05-27 | Thiếu cấu hình KHÔNG làm hỏng dữ liệu và không chặn luồng nghiệp vụ: loại mốc không có quy tắc hoạt động thì bỏ qua (không ứng viên, không ghi dòng nhật ký). Dòng Skipped chỉ ghi khi đã tới bước xử lý EV-17 (R-14-05-16). | BR-M14-007, BR-M14-077, LF-M14-07 bước 3 |
| R-14-05-28 | K73 đi từ không hồ sơ sang `TB.DaGhi` ở khung gửi của F-14-04 (dòng Sent, Failed hoặc Skipped là cột `Status`, không là trạng thái chuyển); chức năng này tự ghi dòng nhật ký chỉ ở nhánh Skipped của bước xử lý EV-17 (`DA_DOI_TRANG_THAI`, `QUA_HAN`) và chỉ phát EV-17 ở các nhánh còn lại. K73 là key hệ thống: không có hành động `EProcessLogAction` ở §3 (ghi "—"). | 16_NEW_BusinessFlow §3, A-50 |
| R-14-05-29 | Quyền theo `Controller/Action` ở SSO (A-09), luồng phẳng D12: tệp luồng §3 để K73 quyền "—" (key hệ thống), nhưng người dùng Quản lý khách sạn cần quyền xem và `Chạy ngay`: tên `NotificationSchedule/Index` và `NotificationSchedule/RunNow` [AI đề xuất]; tệp luồng chưa có hàng quyền cho hai thao tác này (xem Còn mở). Mã truy vết SRS: M14-F05-VIEW, M14-F05-RUN_NOW. | A-09, 16_NEW_BusinessFlow §3 [AI đề xuất] |
| R-14-05-30 | Nhật ký thao tác của lõi (`adm.Log`) KHÔNG ghi cho `M14-F05-VIEW` và `M14-F05-RUN_NOW`: SRS chỉ kể mẫu, quy tắc, cấu hình nhà cung cấp (nay ở lõi, A-101), tham số gửi thông báo, Gửi lại và Gửi lại tới địa chỉ khác là thao tác sinh nhật ký thao tác (BR-M14-003); dấu vết của lần quét là `NotificationScheduleState` và các EV-17. | BR-M14-003, A-67 [AI đề xuất] |
| R-14-05-31 | Sự kiện EV-17 nhận lặp (giao ít nhất một lần): `EventId` đã xử lý thì bỏ qua; lỗi hệ thống thì không đánh dấu đã xử lý để giao lại, và `DedupKey` chặn gửi trùng. Phong bì EV-17 thiếu mã đối tượng hoặc thời điểm phát thì không xử lý, ghi lỗi hệ thống kèm `EventId` và đánh dấu đã xử lý. | LF-M14-01, CR-12, DC-10 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất]. Thông điệp theo SRS; câu không có ở SRS đánh dấu [AI đề xuất].

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Khách sạn chưa có ngày hệ thống | NO_SYSTEM_DATE | "Khách sạn chưa có ngày hệ thống"; bỏ ba loại mốc; khoá nút `Chạy ngay`; `LastError` ghi câu này |
| Ngày hệ thống nhỏ hơn ngày đồng hồ | DAY_NOT_CLOSED | `LastError` "Ngày hệ thống nhỏ hơn ngày đồng hồ: chưa đóng ngày"; đặt `DaySkipSince`; `HOLD_UNTIL` vẫn quét |
| Lượt quét cách lần trước quá 1,5 chu kỳ | SCAN_LATE | `LastError` "Quét trễ: [n] phút kể từ lần quét trước"; vẫn quét |
| `ScanIntervalMinutes` quá lớn so với `LeadOffset` loại phút | SCAN_INTERVAL_TOO_LARGE | `LastError` "Chu kỳ quét [x] phút quá lớn so với số phút nhắc [y] của quy tắc [TriggerCode]"; vẫn quét |
| Quét lỗi (đọc dữ liệu, cơ sở dữ liệu) ở một khách sạn | SCAN_FAILED | Hiện thông điệp lỗi, ghi `LastError`, không gửi gì; khách sạn khác vẫn quét [AI đề xuất tên mã] |
| `Chạy ngay` khi khách sạn chưa có ngày hệ thống (gọi thẳng API) | NO_SYSTEM_DATE | Từ chối, không quét |
| `Chạy ngay` trước `SendAtTime` | (không lỗi) | Không có ứng viên vì cổng giờ không bị bỏ qua; kết quả "0 ứng viên" |
| Khách sạn khác với khách sạn đang mở, hoặc không còn | NOT_FOUND | "Dữ liệu không tồn tại" |
| Đối tượng của EV-17 đã đổi hoặc quá hạn | (không phải lỗi) | Ghi Skipped `DA_DOI_TRANG_THAI` hoặc `QUA_HAN`, không gửi |
| Quy tắc của EV-17 không còn hoạt động | (không phải lỗi) | Dừng, không ghi nhật ký |
| Phong bì EV-17 thiếu mã đối tượng hoặc thời điểm phát | ENVELOPE_INVALID | Không xử lý, ghi lỗi hệ thống kèm `EventId`, đánh dấu đã xử lý |

## Phạm vi dữ liệu & quyền
- Quản lý khách sạn xem trạng thái quét và bấm `Chạy ngay` của khách sạn đang mở; không thấy khách sạn khác (A-10, INV-05). Việc quét theo lịch chạy bởi hệ thống cho mọi khách sạn đang Sử dụng, mỗi khách sạn độc lập.
- Quyền theo `Controller/Action` ở SSO (A-09): K73 là key hệ thống, quyền "—" ở tệp luồng; xem và `Chạy ngay` dùng `NotificationSchedule/Index`, `NotificationSchedule/RunNow` [AI đề xuất, R-14-05-29]. Mã truy vết SRS (không dùng làm tên quyền): M14-F05-VIEW, M14-F05-RUN_NOW.
- Chức năng không đọc số giấy tờ của khách (R-14-05-26); hồ sơ khách đọc kèm `HotelId` của khách sạn đang quét (D75).

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `NotificationScheduleState` | SELECT | `Id`, `HotelId`, `TriggerCode`, `LastScanAt`, `LastCandidateCount`, `LastEmittedCount`, `LastError`, `DaySkipSince` — màn xem và so `LastScanAt` cũ |
| `NotificationScheduleState` | INSERT | `HotelId`, `TriggerCode`, `LastScanAt`, `LastCandidateCount`, `LastEmittedCount`, `LastError`, `DaySkipSince` — dòng của từng loại mốc ở lần quét đầu của khách sạn |
| `NotificationScheduleState` | UPDATE | `LastScanAt`, `LastCandidateCount`, `LastEmittedCount`, `LastError`, `DaySkipSince` — mỗi lần quét; ghi đè được; không có cột kiểm toán |
| `NotificationLog` | SELECT | `HotelId`, `DedupKey` (khoá tiền tố `<TriggerCode>:<Phạm vi>:<Channel>:`) — bỏ ứng viên đã có dòng nhật ký |
| `NotificationLog` | INSERT | dòng Skipped `DA_DOI_TRANG_THAI` hoặc `QUA_HAN` của bước xử lý EV-17 (`HotelId`, `TriggerCode`, `Status`, `ReasonCode`, `DedupKey`, `SourceEventId`, `CreatedDate`, …); các dòng Sent, Failed của lần gửi do khung gửi của F-14-04 ghi |
| `NotificationRule` | SELECT | `Id`, `HotelId`, `TriggerCode`, `Channel`, `LeadOffset`, `SendAtTime`, `IsActive` — quy tắc áp dụng của (khách sạn, loại mốc), đếm `ActiveRuleCount` |
| `NotificationHotelSetting` | SELECT | `ScanIntervalMinutes` — chu kỳ quét; thiếu dòng thì mặc định 15 |
| `Hotel` | SELECT | `Id`, `Status`, `SettingCheckOutTime` — danh sách khách sạn đang Sử dụng, giờ chuẩn trả phòng hiện hành |
| `TimeSystem` | SELECT | `HotelId`, `Date` — ngày hệ thống D |
| `Reservation` | SELECT | `Id`, `HotelId`, `IsHold`, `HoldUntil`, `BookingReference` — ứng viên `HOLD_UNTIL`, kiểm lại đối tượng |
| `ReservationRoom` | SELECT | `Id`, `ReservationId`, `HotelId`, `Status`, `RentalType`, `CheckInTime`, `CheckOutTime`, `StdCheckOutTime` — ứng viên nhắc Check-in, nhắc Check-out, phòng-đơn Checkin |
| `ReservationRoomCustomer` | SELECT | `ReservationRoomId`, `HotelId`, `CustomerId` — khách đang ở của ứng viên sinh nhật |
| `Customer` | SELECT | `Id`, `HotelId`, `Birthday`, `IsAnonymized` — ứng viên sinh nhật; KHÔNG đọc số giấy tờ |

Sự kiện EV-17 phát và nhận qua outbox, inbox của lõi [chờ A-55]; chưa có bảng `EventOutbox`, `EventInbox` ở PMS. Việc ghi dòng nhật ký Sent, Failed của lần gửi nhắc thuộc F-14-04; dòng cảnh báo `HOLD_UNTIL` hiện ở F-14-06.

## Giao diện
[dev duyệt 2026-11-21] (Q-70, theo mặc định: chấp nhận các điểm đề xuất và điểm chung ở decisions.md; A-81) Căn cứ: loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`ops-config-page`, `confirm` trong `fe-ui-catalog.yaml`; `ux/kinds/ops-config-page.md`, `confirm.md`); ô, nút và thông điệp lấy từ bảng Hành động, Trường dữ liệu và Luồng của SRS (`04_F05_tac-vu-theo-lich-va-nhac`). **SRS chỉ mô tả bằng chữ, không có mockup**, nên bố cục chi tiết là thiết kế mới của AI (D10); SRS nói "bảng bốn dòng, mỗi dòng một loại mốc", đề xuất dưới đây trình bày bốn dòng đó dưới dạng bốn thẻ của `ops-config-page` (phương án bảng ở UI-14-05-1). Khung `ops-config-page` chưa có tiền lệ cho màn mà thẻ không có nút Cấu hình riêng: ghi "chưa kiểm". Màn xem (D11): bốn dòng trạng thái quét đã hiện đủ, không dựng màn xem riêng.

**Ghi chú 2026-11-29 (A-101) — đổi so với bản đã duyệt, chưa hỏi lại dev, sẽ hỏi ở phỏng vấn #45:** tab "Nhà cung cấp" ở hàng tab của module không còn (F-14-03 nay là trang tham số gửi); quy tắc ở các thẻ là quy tắc của khách sạn đang mở, không còn quy tắc chung.

**Màn và luồng.** M1 Tác vụ theo lịch và nhắc (`ops-config-page`, `isStaticData`) đứng ở hàng tab của module (cùng F-14-01…F-14-06). Bấm `Chạy ngay` ở dải trạng thái → M2 Xác nhận chạy ngay (`confirm`, `dialog-md`). Không có màn xem riêng, không có nút Thêm, Sửa, Xoá, Xuất Excel, Nhập Excel.

**M1 — Tác vụ theo lịch và nhắc.**
- **Dải trạng thái** (`status-band` ok, warn hoặc error; mảng màu DUY NHẤT của màn): tiêu đề một câu tình trạng ("Tác vụ theo lịch đang chạy bình thường", "Có loại nhắc cần chú ý", "Khách sạn chưa có ngày hệ thống") và danh sách lý do (chữ đen, mỗi lý do MỘT dòng, lấy từ `LastError` của các loại mốc). Hàng thông tin: Ngày hệ thống (dd/MM/yyyy) · Giờ hiện tại (HH:mm, UTC+7) · Chu kỳ quét ("15 phút"). Nút bên phải: `Chạy ngay` (chính; khoá khi chưa có ngày hệ thống hoặc đang chạy), `Làm mới`.
- **Bốn thẻ** (`g-card--titled`, theo thứ tự `CHECKIN_REMINDER`, `CHECKOUT_REMINDER`, `BIRTHDAY_GREETING`, `HOLD_UNTIL`): tiêu đề là tên tiếng Việt của loại ("Nhắc trước ngày Check-in", "Nhắc trước giờ Check-out", "Chúc mừng sinh nhật", "Nhắc hạn giữ phòng"); huy hiệu `g-badge--warn` "Chưa có quy tắc hoạt động" khi `ActiveRuleCount` bằng 0 (tooltip "Bật quy tắc ở màn Quy tắc thông báo") và liên kết văn bản `Mở quy tắc` sang F-14-02. Dòng kết quả `g-result-line` MỘT dòng: "09:15 · 12 ứng viên · 12 nhắc đã tạo" (từ `LastScanAt`, `LastCandidateCount`, `LastEmittedCount`), hoặc câu `LastError` kèm biểu tượng cảnh báo; chưa quét lần nào: "Chưa quét lần nào". Tầng `g-cfg` đóng sẵn: "Quy tắc hoạt động đang áp dụng: n" (digest).
- Trạng thái: tải lần đầu `g-skeleton`; tải lại giữ dữ liệu; lỗi tải `g-error-state` + `Thử lại`; khách sạn chưa có ngày hệ thống: dải mức lỗi, ba thẻ theo ngày hệ thống hiện "Khách sạn chưa có ngày hệ thống", thẻ `HOLD_UNTIL` vẫn hiện kết quả.

**M2 — Xác nhận chạy ngay (`confirm`, `dialog-md`).** Tiêu đề "Chạy ngay tác vụ theo lịch?"; `g-note` tông thông tin: "Quét một lần cho [tên khách sạn] với cả bốn loại nhắc, theo ngày hệ thống [dd/MM/yyyy] và giờ [HH:mm]. Nhắc chưa tới giờ gửi hoặc đã có thông báo sẽ không phát lại." Nút `Xác nhận chạy` (chính, không phải nút nguy hiểm), `Hủy`. Đang chạy: nút khoá, quay vòng. Xong: đóng hộp, toast "Đã quét: [n] ứng viên, [m] nhắc đã tạo" và các thẻ cập nhật; lỗi: toast thông điệp lỗi, `LastError` cập nhật.

**Hình phác (M1).**
```
 [Mẫu][Quy tắc][Nhà cung cấp][Nhật ký gửi][Tác vụ lịch][Cảnh báo]
 ┌ (!) Có loại nhắc cần chú ý                                            [Làm mới] [Chạy ngay]
 │  • Ngày hệ thống nhỏ hơn ngày đồng hồ: chưa đóng ngày
 │  Ngày hệ thống 20/11/2026 · Giờ hiện tại 00:35 (UTC+7) · Chu kỳ quét 15 phút
 └
 Nhắc trước ngày Check-in      [Chưa có quy tắc hoạt động] Mở quy tắc
   (!) Ngày hệ thống nhỏ hơn ngày đồng hồ: chưa đóng ngày
 Nhắc trước giờ Check-out
   (!) Ngày hệ thống nhỏ hơn ngày đồng hồ: chưa đóng ngày
 Chúc mừng sinh nhật           [Chưa có quy tắc hoạt động] Mở quy tắc
   Chưa quét lần nào
 Nhắc hạn giữ phòng
   ✓ 00:35 · 2 ứng viên · 2 nhắc đã tạo
```

**Điểm cần dev quyết** (dev đã duyệt cả bảng theo mặc định 2026-11-21, A-81)
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-14-05-1 | M1 là `ops-config-page` (dải trạng thái + bốn thẻ, mỗi loại mốc một thẻ) để người quản lý biết trong vài giây "ổn hay không" và vì sao; chưa kiểm tiền lệ thẻ không có nút `Cấu hình` | Một lưới `list` cố định bốn dòng đúng chữ SRS (cột `TriggerCode`, quy tắc, `LastScanAt`, ứng viên, EV-17 đã phát, `LastError`; ngoại lệ `FIND-NA` cho bảng ngắn; không Thêm, Xuất, Lịch sử): đơn giản hơn nhưng không có dải mức tổng |
| UI-14-05-2 | `Chạy ngay` là MỘT nút ở dải trạng thái, quét cả bốn loại mốc đúng chữ SRS (BR-M14-070) | Nút `Chạy ngay` riêng trên từng thẻ (quét một loại; ngoài SRS, cần tham số loại mốc ở máy chủ) |
| UI-14-05-3 | Thẻ không có nút `Cấu hình`: cấu hình ở F-14-02 và F-14-03; mỗi thẻ có liên kết `Mở quy tắc` sang F-14-02 | Thêm nút `Cấu hình` mở hộp tham số `ScanIntervalMinutes` của F-14-03 từ đây (hai nơi sửa cùng giá trị) |
| UI-14-05-4 | Mức dải trạng thái: lỗi khi chưa có ngày hệ thống hoặc có `LastError` là lỗi quét; cảnh báo khi `LastError` là "chưa đóng ngày", "Quét trễ" hoặc "chu kỳ quét quá lớn"; ổn còn lại; "Chưa quét lần nào" không tính | Mọi `LastError` đều là mức lỗi (đơn giản, nhưng "chưa đóng ngày" là việc bình thường ban đêm nên hay đỏ oan) |
| UI-14-05-5 | `Làm mới` thủ công đúng chữ SRS; giờ hiện tại và số liệu chỉ đổi khi làm mới; không tự làm mới | Tự làm mới 60 giây (ngoài SRS, thêm truy vấn); đồng hồ chạy ở trình duyệt (lệch giờ trình duyệt so với UTC+7) |
| UI-14-05-6 | `Chạy ngay` chạy đồng bộ trong hộp (máy chủ trả số ứng viên và số EV-17); chưa kiểm khi quét lâu | Chạy nền kèm huy hiệu "đang chạy" và polling 5 giây theo mẫu `ops-config-page` (cần trạng thái chạy ở máy chủ, ngoài SRS) |
| UI-14-05-7 | Quyền `NotificationSchedule/Index`, `NotificationSchedule/RunNow` [AI đề xuất]; tệp luồng §3 K73 để quyền "—" nên cần dev quyết có thêm hàng quyền cho hai thao tác này ở tệp luồng (luật E4) | Để cả hai không quyền riêng, dùng chung quyền của F-14-06 (Quản lý khách sạn xem là đủ; nhưng `Chạy ngay` ghi EV-17 nên khó coi là chỉ xem) |
| UI-14-05-8 | Dải thông tin "Khách sạn chưa đóng ngày [D]" chỉ hiện ở F-14-06 đúng SRS; ở đây chỉ có chữ `LastError` ở dải trạng thái và thẻ | Hiện thêm dải cùng câu ở M1 (hai nơi cùng báo một việc) |
| UI-14-05-9 | Không có Xuất Excel, Nhập Excel, Lịch sử (chức năng chỉ đọc kèm một lệnh chạy, SRS không đòi, R-14-05-30 không ghi nhật ký thao tác) | Thêm `Lịch sử` để biết ai bấm `Chạy ngay` (cần ghi `adm.Log` cho `RUN_NOW`, ngoài SRS) |

## Còn mở
- Giao diện: dev đã duyệt theo mặc định ngày 2026-11-21 (A-81) (đợt 5 MOD-14). Điểm khung chưa kiểm: UI-14-05-1 (`ops-config-page` khi thẻ không có `Cấu hình`), UI-14-05-6 (đồng bộ hay polling).
- **OQ-M14-001**: phạm vi nhắc sinh nhật (khách đang ở hay mọi khách có sinh nhật), `LeadOffset` 0 ngày, quy tắc mặc định của khách sạn KHÔNG hoạt động; đang theo mặc định (khách đang ở).
- **OQ-M14-021**: `HOLD_UNTIL` mặc định hoạt động, `LeadOffset` 60 phút, kênh Internal; khoá nhắc theo ngày của `HoldUntil` nên đổi hạn trong cùng ngày không nhắc lại (R-14-05-12). Đang theo mặc định.
- **OQ-M14-023**: giờ chuẩn của nhắc trả phòng dùng `StdCheckOutTime` của phòng-đơn, trống thì giờ chuẩn hiện hành của khách sạn; đơn nhiều phòng-đơn nhắc khi ít nhất một phòng-đơn thoả điều kiện (R-14-05-9). Đang theo mặc định.
- **OQ-M14-030** (PC-5): giờ yên tĩnh và trần số tin mỗi khách mỗi ngày chưa quy định (R-14-05-18); SRS đề xuất `QuietFrom`, `QuietTo` vào `NotificationHotelSetting` nhưng bảng ở `sql-table/` chưa có hai cột này; chờ pháp chế rồi thêm bằng migration (CR-01).
- **OQ-M14-046**: dải thông tin "chưa đóng ngày" và ngưỡng hai chu kỳ quét (R-14-05-23) do người viết SRS đề xuất; muốn cảnh báo Internal mỗi ngày một lần thì thêm một loại thông báo ở cuối danh mục (CR-02).
- Tệp luồng §3 để K73 hành động nhật ký "—" và quyền "—" nhưng SRS có hai thao tác của người dùng (xem, `Chạy ngay`) cần quyền; cùng loại với K44 và nút Làm mới ở A-81 điểm 1. Đang đặt tên quyền [AI đề xuất] (R-14-05-29); dev quyết có sửa tệp luồng (luật E4).
- BR-M14-064 và BR-M14-091 nói đọc qua khung nhìn VW-21, VW-04: PMS chưa có khung nhìn, chức năng đọc trực tiếp `ReservationRoomCustomer`, `Reservation`, `ReservationRoom`; hình dạng truy vấn phân trang chốt ở GĐ 6.
- Chưa có outbox và inbox của lõi (A-55) cho EV-17; chưa có bộ lập lịch của lõi (chu kỳ riêng từng khách sạn, `ScanIntervalMinutes`): chờ hình dạng ở lõi. Tên quyền và mã lỗi ở bảng Ngoại lệ là [AI đề xuất].
- Quy tắc kiểm lúc lưu `ScanIntervalMinutes` và `LeadOffset` (hộp xác nhận, không chặn, BR-M14-103) thuộc F-14-02 và F-14-03; chức năng này chỉ ghi `LastError` lúc quét.
- Đã sửa theo soát chéo: thêm vào lượt chạy việc xoá dòng đệm `NotificationBatchItem` (đã gửi, và đã gộp quá 7 ngày) cùng nối tới F-14-02 R-14-02-57, R-14-02-70, R-14-02-71. SRS (BR-M14-082, OQ-M14-048) nêu hạn 7 ngày nhưng không nêu bước chạy nào xoá: đặt ở lượt chạy này là điều AI đề xuất, dev xác nhận.
