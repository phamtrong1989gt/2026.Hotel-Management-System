---
part_of: MOD-14
file: 04_F05_tac-vu-theo-lich-va-nhac.md
kind: function
function: M14-F05
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F05.md]
---
### M14-F05 Tác vụ theo lịch và nhắc

#### Mục đích
Quét theo ngày hệ thống và giờ Việt Nam để phát EV-17 cho bốn loại mốc (nhắc trước ngày Check-in, nhắc trước giờ Check-out, sinh nhật, hạn giữ phòng), rồi gửi nhắc qua khung chung hoặc hiện cảnh báo nội bộ. Cho quản lý xem trạng thái quét và bấm Chạy ngay khi cần. Bộ hẹn giờ này là điểm mở rộng chung: module khác nhận EV-17 để làm việc của mình (EP-13).

#### Tác nhân và tiền điều kiện
Hệ thống (bộ lập lịch quét, xử lý EV-17); Quản lý khách sạn (xem, Chạy ngay). Phạm vi `per_hotel`: khách sạn đã chọn, chọn rồi không đổi (BR-M14-001). Tiền điều kiện: người dùng đã đăng nhập qua core; khách sạn thuộc tập khách sạn được gán (INV-05); khách sạn có ít nhất một quy tắc hoạt động của loại mốc thì quét mới có việc; ba loại theo ngày hệ thống còn cần ngày hệ thống (VW-01) không nhỏ hơn ngày đồng hồ (BR-M14-061), `HOLD_UNTIL` không cần.

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M14-F05-VIEW | Ô Ngày hệ thống; ô Giờ hiện tại (UTC+7); bảng bốn dòng, mỗi dòng một loại mốc, cột: `TriggerCode`, số quy tắc hoạt động đang áp dụng, `LastScanAt`, `LastCandidateCount`, `LastEmittedCount`, `LastError`; nút Làm mới | Xem trạng thái quét của khách sạn đã chọn; nút Làm mới đọc lại ngày hệ thống từ VW-01 cùng những dòng `NotificationScheduleState` | Luôn hiện, chỉ đọc; khách sạn chưa có ngày hệ thống thì hiện "Khách sạn chưa có ngày hệ thống" |
| M14-F05-RUN_NOW | Nút Chạy ngay; hộp thoại xác nhận có nút Xác nhận chạy | Quét một lần cho khách sạn đã chọn với cả bốn loại mốc (BR-M14-070) | Nút Chạy ngay khoá khi khách sạn chưa có ngày hệ thống; nút Xác nhận chạy khoá khi đang xử lý |
| - | Nút Hủy trong hộp thoại xác nhận | Đóng hộp thoại, không quét | Luôn hiện trong hộp thoại |

#### Trường dữ liệu

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `Id` | int, tự tăng | có | - | tự sinh | Không nhập |
| `HotelId` | int, tham chiếu `Hotel.Id` | có | duy nhất cùng `TriggerCode`; không đổi sau khi tạo | khách sạn đang quét | BR-M14-001, BR-M14-069 |
| `TriggerCode` | nvarchar | có | một trong bốn loại mốc `CHECKIN_REMINDER`, `CHECKOUT_REMINDER`, `BIRTHDAY_GREETING`, `HOLD_UNTIL` | - | BR-M14-069 |
| `LastScanAt` | datetime2 | không | giờ UTC+7; trống khi chưa quét lần nào | trống | BR-M14-002, BR-M14-069 |
| `LastCandidateCount` | int | không | số ứng viên tìm được ở lần quét gần nhất | trống | BR-M14-069 |
| `LastEmittedCount` | int | không | số EV-17 đã phát ở lần quét gần nhất | trống | BR-M14-069 |
| `LastError` | nvarchar | không | tối đa 1000 ký tự; trống nếu lần quét gần nhất không lỗi | trống | BR-M14-061, BR-M14-069 |
| `DaySkipSince` | datetime2 | không | giờ UTC+7; thời điểm lần quét đầu tiên trong chuỗi liên tiếp bị bỏ ba loại mốc theo ngày hệ thống vì chưa đóng ngày; trống khi lần quét gần nhất không bị bỏ; `HOLD_UNTIL` luôn trống | trống | BR-M14-114 |
| `BusinessDate` | date, tính ra, không lưu | không | ngày hệ thống của khách sạn qua VW-01 | ngày hiện tại của khách sạn | BR-M14-061 |
| `ClockNow` | datetime, tính ra, không lưu | không | giờ đồng hồ UTC+7 | giờ hiện tại | BR-M14-002 |
| `ActiveRuleCount` | int, tính ra, không lưu | không | số quy tắc hoạt động trong tập áp dụng theo BR-M14-025 của `TriggerCode` | - | BR-M14-025 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M14-001, BR-M14-002, BR-M14-003, BR-M14-004, BR-M14-005, BR-M14-006, BR-M14-007.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M14-060 | PHẢI | Tác vụ theo lịch do bộ lập lịch của nền tảng ứng dụng chạy theo chu kỳ `ScanIntervalMinutes` của từng khách sạn (CF-22, mặc định 15 phút; bộ lập lịch gọi tác vụ đủ dày để mỗi khách sạn quét đúng chu kỳ của mình) và khi người dùng bấm Chạy ngay. Chỉ quét khách sạn đang Sử dụng (VW-07). Mỗi khách sạn quét độc lập; lỗi ở một khách sạn không dừng khách sạn khác. Cùng lượt chạy, MOD-14 còn chạy tự thử lại thông báo Failed còn trong tuổi tối đa của chuỗi (LF-M14-14), gửi dòng đệm lô quá 24 giờ (BR-M14-082), gửi các nhóm EV-20 ngoài lô (BR-M14-079), rồi che địa chỉ hết hạn lưu theo lô tối đa 1000 dòng (LF-M14-18) ở cuối lượt để không làm trễ quét nhắc. Chu kỳ 15 phút đã chốt (OQ-M14-004 đã đóng); hợp đồng 0.4.0 đưa chu kỳ thành CF-22. | XF-17 bước 3; EP-13; GAP-35; CF-22 |
| BR-M14-061 | PHẢI | Mỗi lần quét đọc giờ đồng hồ t theo UTC+7 và, với ba loại mốc theo ngày hệ thống (`CHECKIN_REMINDER`, `CHECKOUT_REMINDER`, `BIRTHDAY_GREETING`), ngày hệ thống D của khách sạn qua VW-01. So sánh theo ngày dùng D; so sánh giờ trong ngày dùng t (DC-01). Khách sạn chưa có ngày hệ thống thì bỏ ba loại mốc này và ghi `LastError` "Khách sạn chưa có ngày hệ thống". D nhỏ hơn ngày của đồng hồ (khách sạn chưa đóng ngày) thì bỏ lần quét của ba loại mốc này và ghi `LastError` "Ngày hệ thống nhỏ hơn ngày đồng hồ: chưa đóng ngày" và đặt `DaySkipSince` (BR-M14-114); không phát EV-17 của ba loại này cho tới khi D không còn nhỏ hơn ngày đồng hồ. `HOLD_UNTIL` không thuộc quy tắc này: quét theo đồng hồ UTC+7 và `HoldUntil` của đơn, không đọc D (BR-M14-091; hợp đồng 0.4.1). | DC-01; GAP-24; XF-17 bước 3 |
| BR-M14-062 | PHẢI | `CHECKIN_REMINDER`: với mỗi quy tắc áp dụng, ngày mục tiêu T bằng D cộng `LeadOffset` ngày. Chỉ quét khi t không nhỏ hơn `SendAtTime` của quy tắc. Ứng viên là mỗi đơn có ít nhất một phòng-đơn Booked có ngày nhận (phần ngày của `CheckInTime` ở VW-03) bằng T. TargetDate là T. Giờ yên tĩnh và trần số tin mỗi khách trong ngày chưa quy định, nhắc chỉ bị chặn dưới `SendAtTime` [CẦN XÁC NHẬN: OQ-M14-030]. | M19 mục 3 (sự kiện 2); XF-17 bước 3 |
| BR-M14-063 | PHẢI | `CHECKOUT_REMINDER`: với mỗi quy tắc áp dụng, ứng viên là mỗi đơn có ít nhất một phòng-đơn Checkin, `RentalType` ngày, có ngày trả (phần ngày của `CheckOutTime` ở VW-03) bằng D, khi giờ chuẩn trả phòng của phòng-đơn trừ `LeadOffset` phút không lớn hơn t và t nhỏ hơn giờ chuẩn trả phòng đó. Giờ chuẩn trả phòng của phòng-đơn là `StdCheckOutTime` (VW-03); trống thì dùng giờ chuẩn hiện hành của khách sạn (VW-07, CF-07, CR-14) [CẦN XÁC NHẬN: OQ-M14-023]. Phòng-đơn thuê theo giờ không có nhắc trả phòng. TargetDate là D. | M19 mục 3 (sự kiện 4: theo giờ chuẩn của khách sạn); XF-17 bước 3; CF-07; GAP-36 |
| BR-M14-064 | PHẢI | `BIRTHDAY_GREETING` (tuỳ chọn, quy tắc chung mặc định không hoạt động): ngày mục tiêu T bằng D cộng `LeadOffset` ngày; chỉ quét khi t không nhỏ hơn `SendAtTime`. Ứng viên là mỗi khách đang có mặt trong phòng-đơn Checkin của khách sạn (đọc phòng-đơn Checkin qua VW-03 rồi khách của từng phòng-đơn qua VW-21, phân trang theo DC-14, chưa có `CheckOutTime` riêng của khách) có `Birthday` (VW-09 kèm `HotelId` của khách sạn đang quét, BR-M14-097) cùng ngày và tháng với T và `IsAnonymized` false; sinh nhật 29/02 tính là 28/02 ở năm không nhuận. TargetDate là T. Phạm vi ứng viên là khách đang ở và mốc nhắc sinh nhật: [CẦN XÁC NHẬN: OQ-M14-001]. | M19 mục 3 (sự kiện 7: tuỳ chọn, không bắt buộc đợt đầu) |
| BR-M14-065 | PHẢI | Với mỗi (quy tắc, ứng viên), tác vụ ghi một EV-17 vào `EventOutbox` mang `RuleId`, loại mốc (`MilestoneType`, bằng `TriggerCode` của quy tắc), `TargetDate`, mã đối tượng (mã đơn với `CHECKIN_REMINDER`, `CHECKOUT_REMINDER` và `HOLD_UNTIL`; mã khách với `BIRTHDAY_GREETING`) và thời điểm tới mốc (giờ UTC+7), đúng danh sách dữ liệu của EV-17 trong hợp đồng 0.4.0 (OQ-M14-003 đã đóng). EV-17 do MOD-14 phát và nhận, không đồng bộ. | EV-17; EP-13; CR-12 |
| BR-M14-066 | PHẢI | Chống gửi trùng: trước khi ghi EV-17, bỏ ứng viên đã có dòng `NotificationLog` có `DedupKey` cùng tiền tố `<TriggerCode>:<Phạm vi>:<Channel>:` (BR-M14-049); khi xử lý, `DedupKey` đầy đủ được kiểm lại (LF-M14-02 bước 1). Quét lặp nhiều lần trong ngày, hai lần quét chạy đồng thời, hoặc mở lại ngày rồi đóng lại (ngày hệ thống quay về giá trị cũ) đều không gửi trùng vì khoá có ngày mục tiêu. | XF-17 bước 3; XF-13 bước 7 |
| BR-M14-067 | PHẢI | Khi xử lý EV-17 (LF-M14-08), kiểm lại đối tượng còn hợp lệ: `CHECKIN_REMINDER` còn phòng-đơn Booked của đơn có ngày nhận bằng TargetDate; `CHECKOUT_REMINDER` còn phòng-đơn Checkin của đơn có ngày trả bằng TargetDate; `BIRTHDAY_GREETING` khách còn trong phòng-đơn Checkin và chưa ẩn danh hoá; `HOLD_UNTIL` đơn vẫn là đơn tạm giữ (`IsHold` true theo VW-04, hợp đồng 0.4.46), còn ít nhất một phòng-đơn Booked và `HoldUntil` của đơn vẫn thuộc ngày TargetDate. Không còn hợp lệ thì ghi Skipped `DA_DOI_TRANG_THAI`, hoặc `QUA_HAN` khi đã quá ngày mục tiêu hay quá giờ chuẩn trả phòng (BR-M14-098); cùng kiểm này áp cho mỗi lần tự thử lại và Gửi lại. | XF-17 bước 3; LF-M14-08 |
| BR-M14-068 | PHẢI | EP-13: loại mốc là giá trị chuỗi; module khác đăng ký loại mốc của mình bằng một dòng `NotificationRule` có `TriggerCode` là chuỗi loại mốc đó và `LeadOffset`, rồi nhận EV-17 bằng cách đăng ký bên nhận và lọc theo loại mốc; MOD-14 không chờ và không phụ thuộc bên nhận nào khác (CR-05). Bốn loại mốc của MOD-14 là `CHECKIN_REMINDER`, `CHECKOUT_REMINDER`, `BIRTHDAY_GREETING`, `HOLD_UNTIL`. Dòng đăng ký của module khác không có mẫu gửi thông báo nên `Channel` và `TemplateId` của dòng đó trống, dòng đó không qua M14-F02 mà do dữ liệu khởi tạo của module đăng ký; MOD-14 không gửi thông báo cho loại mốc ngoài bốn loại. Bộ quét của loại mốc mới chỉ thêm ở cuối cùng điểm mở rộng này, không đổi bốn loại đang chạy (CR-02, CR-11). Giai đoạn 1 chưa có loại mốc đăng ký nào (OQ-M14-003 đã đóng). | EP-13; CR-05; CR-02; CR-11 |
| BR-M14-069 | PHẢI | `NotificationScheduleState` có đúng một dòng cho mỗi (`HotelId`, `TriggerCode`) thuộc bốn loại mốc, tạo ở lần quét đầu của khách sạn. Mỗi lần quét cập nhật `LastScanAt` (giờ UTC+7), `LastCandidateCount`, `LastEmittedCount`, `LastError` (trống khi quét không lỗi) và `DaySkipSince` (BR-M14-114). Đây là bảng trạng thái ghi đè được, không phải nhật ký. Lượt quét cách `LastScanAt` cũ quá 1,5 lần `ScanIntervalMinutes` thì ghi `LastError` "Quét trễ: [n] phút kể từ lần quét trước" (BR-M14-103). | XF-17 bước 3 |
| BR-M14-070 | PHẢI | Chạy ngay quét một lần cho khách sạn đã chọn với cả bốn loại mốc, cùng logic và cùng cổng giờ như quét theo lịch (không bỏ qua cổng giờ). Hộp thoại xác nhận hiện trước khi chạy; kết quả hiện số ứng viên và số EV-17 đã phát. Bấm nhiều lần không gây gửi trùng (BR-M14-066). | BR-M14-066 |
| BR-M14-071 | KHÔNG ĐƯỢC | Tác vụ quét KHÔNG ĐƯỢC ghi, sửa hay xoá dữ liệu của module khác; chỉ đọc qua VW và ghi EV-17 cùng `NotificationScheduleState`. | CR-06; mục 2.1 của hợp đồng |
| BR-M14-091 | PHẢI | `HOLD_UNTIL` (nhắc hạn giữ phòng, kênh Internal): với mỗi quy tắc áp dụng, ứng viên là các đơn mà VW-04 trả về khi lọc `IsHold` true, `Status` Booked (đơn còn ít nhất một phòng-đơn Booked; đơn tạm giữ đã huỷ hoặc NoShow hết có `Status` khác nên không trả) và `HoldUntil` không sau thời điểm hiện tại của đồng hồ UTC+7 (cả ngày và giờ) cộng `LeadOffset` phút (hợp đồng 0.4.47, D93, K6-02), đọc theo trang (DC-14) chứ không đọc mọi đơn của khách sạn; MOD-14 giữ lại đơn có `HoldUntil` không trống và `HoldUntil` chưa qua. TargetDate là ngày của `HoldUntil`. Đơn đã qua `HoldUntil` không còn là ứng viên. Đơn có `IsHold` false KHÔNG bao giờ là ứng viên, kể cả khi `HoldUntil` còn giá trị cũ, vì `HoldUntil` chỉ có nghĩa khi `IsHold` true; lễ tân bỏ cờ bằng Xác nhận đặt phòng trước giờ nhắc thì mốc đã ghi bị bỏ ở kiểm lại của BR-M14-067 (Skipped `DA_DOI_TRANG_THAI`). Loại mốc này thuộc nhóm vận hành nội bộ (không kiểm đồng ý) và KHÔNG bị quy tắc ngày hệ thống nhỏ hơn ngày đồng hồ của BR-M14-061 chặn: quét theo đồng hồ UTC+7 và `HoldUntil`, kể cả khi khách sạn chưa đóng ngày. Quy tắc chung của `HOLD_UNTIL` tạo sẵn, hoạt động, `LeadOffset` 60 phút, không có `SendAtTime`. Khi xử lý EV-17, MOD-14 ghi một dòng Internal Sent kèm `RenderedSubject` và `RenderedBody` để hiện ở M14-F06; không có người nhận cá nhân, không kiểm đồng ý, không cần nhà cung cấp. `DedupKey` theo BR-M14-049 (đơn và ngày của `HoldUntil`): đổi `HoldUntil` sang ngày khác thì có nhắc mới, đổi trong cùng ngày thì không nhắc lại [CẦN XÁC NHẬN: OQ-M14-021]. | XF-17 bước 3; EP-13; VW-04 (lọc `IsHold`, `Status`, `HoldUntil`); EV-17; D31; D93 |
| BR-M14-103 | PHẢI | Ràng buộc nhắc loại phút với chu kỳ quét: cửa sổ nhắc của `CHECKOUT_REMINDER` và `HOLD_UNTIL` rộng đúng `LeadOffset` phút, nên chu kỳ quét `ScanIntervalMinutes` cần không lớn hơn một nửa `LeadOffset` nhỏ nhất của các quy tắc hoạt động loại phút trong tập áp dụng của khách sạn (BR-M14-025), để một lượt quét trễ không làm bỏ lỡ nhắc mà không để lại dấu vết. Hợp đồng 0.4.44 (CF-22) đặt mức sàn: số phút nhắc của quy tắc Chung không nhỏ hơn `ScanIntervalMinutes` của mọi khách sạn, và chỉ yêu cầu đếm, hiện số khách sạn vi phạm rồi cho lưu sau khi người dùng xác nhận (xác nhận chứ không chặn); MOD-14 đặt ngưỡng cảnh báo chặt hơn là hai lần `ScanIntervalMinutes`, cũng chỉ cảnh báo và xác nhận, không chặn. Kiểm ba chỗ (D91): M14-F03 khi lưu `ScanIntervalMinutes` vượt mức đó thì hiện hộp xác nhận "Chu kỳ quét [x] phút lớn hơn một nửa số phút nhắc [y] của quy tắc [TriggerCode], nhắc có thể trễ hoặc bị bỏ lỡ" (y là `LeadOffset` nhỏ nhất, TriggerCode là loại của quy tắc đó); M14-F02 ở phạm vi một khách sạn, khi `LeadOffset` loại phút nhỏ hơn hai lần `ScanIntervalMinutes` của khách sạn, hiện hộp xác nhận "Chu kỳ quét của khách sạn là [x] phút, số phút nhắc nên không nhỏ hơn [2 lần chu kỳ quét] phút, nhắc có thể trễ hoặc bị bỏ lỡ"; ở phạm vi Chung M14-F02 không chặn mức nào, kể cả giá trị nhỏ hơn 30: đếm số khách sạn đang dùng quy tắc Chung đó (không có quy tắc riêng cùng `TriggerCode`) mà hai lần `ScanIntervalMinutes` lớn hơn giá trị mới: có khách sạn vi phạm thì hộp xác nhận nêu "Có [n] khách sạn có chu kỳ quét quá lớn so với số phút nhắc này, nhắc ở các khách sạn đó có thể trễ hoặc bị bỏ lỡ" và cho lưu sau khi người dùng xác nhận (OQ-M14-047 đã đóng); không khách sạn nào vi phạm thì lưu không hỏi; mức sàn của hợp đồng yếu hơn ngưỡng hai lần nên mọi khách sạn vi phạm mức sàn đều có trong số đếm. Lúc quét, khách sạn nào vẫn vi phạm (đã xác nhận lưu, hoặc `ScanIntervalMinutes` đổi sau) thì ghi `LastError` "Chu kỳ quét [x] phút quá lớn so với số phút nhắc [y] của quy tắc [TriggerCode]" vào `NotificationScheduleState` của loại mốc đó và vẫn quét theo chu kỳ hiện có, không dừng. Mỗi lượt quét so `LastScanAt` cũ: cách quá 1,5 lần `ScanIntervalMinutes` thì ghi `LastError` "Quét trễ: [n] phút kể từ lần quét trước"; vẫn quét bình thường và không chạy bù ngoài cửa sổ nhắc (cửa sổ rộng hơn hai chu kỳ nên một lượt trễ vẫn nằm trong cửa sổ). | XF-17 bước 3; CF-22; D89 |
| BR-M14-114 | PHẢI | Báo chưa đóng ngày (D91, nhóm THẤP của báo cáo R9): ba loại mốc theo ngày hệ thống (`CHECKIN_REMINDER`, `CHECKOUT_REMINDER`, `BIRTHDAY_GREETING`) bị bỏ cả buổi sáng khi khách sạn chưa đóng ngày sau nửa đêm (BR-M14-061). `DaySkipSince` ghi thời điểm của lần quét đầu tiên trong chuỗi liên tiếp bị bỏ và được xoá (trống) ở lần quét đầu tiên không bị bỏ. Khi thời điểm hiện tại cách `DaySkipSince` không dưới hai lần `ScanIntervalMinutes` (từ lần quét thứ ba liên tiếp bị bỏ), M14-F06 hiện ở đầu danh sách một dải thông tin "Khách sạn chưa đóng ngày [D]: nhắc Check-in, nhắc Check-out và chúc mừng sinh nhật chưa được gửi" (một dải cho mỗi khách sạn; không phải dòng cảnh báo, không ghi `NotificationLog`, không tính vào huy hiệu, không gửi ra ngoài, tự biến mất khi lần quét không còn bị bỏ). `HOLD_UNTIL` không bị bỏ nên không vào dải. Ngưỡng hai chu kỳ do người viết đề xuất [CẦN XÁC NHẬN: OQ-M14-046]. | BR-M14-061; BR-M14-076; XF-17 bước 3; D91 |

#### Luồng
Phần quét áp dụng LF-M14-07; phần xử lý mốc áp dụng LF-M14-08. Luồng riêng của chức năng:

Luồng xem tác vụ theo lịch.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Mở chức năng với khách sạn đã chọn | Hệ thống đọc ngày hệ thống qua VW-01 cùng những dòng `NotificationScheduleState` của khách sạn |
| 2 | Hệ thống | Khách sạn có ngày hệ thống | Hiện ngày hệ thống, giờ hiện tại UTC+7 và bảng bốn dòng loại mốc |
| 3 | Hệ thống | Khách sạn chưa có ngày hệ thống | Hiện "Khách sạn chưa có ngày hệ thống"; nút Chạy ngay khoá (BR-M14-061) |
| 4 | Người dùng | Bấm Làm mới | Đọc lại và cập nhật các ô |

Luồng chạy ngay.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Bấm Chạy ngay | Hộp thoại xác nhận hiện, nêu khách sạn và ngày hệ thống |
| 2 | Người dùng | Bấm Hủy | Đóng hộp thoại, không quét |
| 3 | Người dùng | Bấm Xác nhận chạy | Hệ thống chạy LF-M14-07 cho khách sạn đã chọn (BR-M14-070) |
| 4 | Hệ thống | Quét xong | Hiện số ứng viên và số EV-17 đã phát; cập nhật `NotificationScheduleState`; thông báo nhắc được gửi sau đó theo LF-M14-08 |
| 5 | Hệ thống | Quét lỗi | Hiện thông điệp lỗi, ghi `LastError`; không gửi gì |

#### Hậu điều kiện
Sau mỗi lần quét: `NotificationScheduleState` có `LastScanAt` mới; mỗi ứng viên chưa có thông báo có đúng một EV-17 trong `EventOutbox`; dữ liệu của module khác không đổi. Sau khi xử lý EV-17: mỗi (quy tắc, người nhận) có tối đa một dòng nhật ký cho mỗi ngày mục tiêu.

#### Nghiệm thu
AC-M14-002, AC-M14-003, AC-M14-005, AC-M14-006, AC-M14-007, AC-M14-008, AC-M14-063, AC-M14-064, AC-M14-065, AC-M14-066, AC-M14-067, AC-M14-068, AC-M14-069, AC-M14-070, AC-M14-071, AC-M14-072, AC-M14-073, AC-M14-074, AC-M14-096, AC-M14-097, AC-M14-102, AC-M14-149, AC-M14-150, AC-M14-164, AC-M14-165, AC-M14-179, AC-M14-182.

#### Nguồn
`M19_ThongBaoTuDong.md` mục 3 (sự kiện 2, 4, 7); `M16_OnboardingHotelMoi.md` mục 3 bước 15; XF-17 bước 3, XF-13 bước 7, EV-17, EP-13, DC-01, GAP-24, GAP-35, CF-07, CR-12, CF-22, GAP-36, VW-21; hợp đồng 0.4.40 (D89): CF-22, EV-17 (bốn loại mốc), XF-17 bước 3; hợp đồng 0.4.43 (D91): CF-22 điều kiện chéo giữa `ScanIntervalMinutes` và `LeadOffset` của quy tắc Chung.

