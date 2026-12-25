---
part_of: MOD-14
file: 01_quy-tac-chung.md
kind: rules
read_first: 00_index.md
---
## 3. Quy tắc nghiệp vụ chung

Các quy tắc dưới đây áp dụng cho cả sáu chức năng. Nội dung đầy đủ chỉ nằm ở bảng này; mỗi khối chức năng liệt kê mã quy tắc áp dụng. Quy tắc riêng của chức năng nằm ở khối `Quy tắc áp dụng` của chức năng đó; luồng chuẩn LF cùng những danh mục dùng chung (loại thông báo, biến cho phép) nằm ở mục này.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M14-001 | PHẢI | `NotificationTemplate` và `NotificationRule` có `HotelId` trống được: trống là bản dùng chung cho mọi khách sạn, có giá trị là bản riêng của khách sạn đó. `NotificationProviderConfig`, `NotificationHotelSetting`, `NotificationLog`, `NotificationBatchItem` và `NotificationScheduleState` có `HotelId` bắt buộc. Khi vào chức năng, người dùng chọn phạm vi một lần: Chung hoặc một khách sạn (M14-F01, M14-F02); một khách sạn (M14-F03, M14-F04, M14-F05, M14-F06). Chọn rồi không đổi, muốn đổi phải thoát ra và vào lại. `HotelId` của bản ghi không đổi sau khi tạo; máy chủ đối chiếu `HotelId` của bản ghi với `HotelId` của lệnh và từ chối khi sai, kể cả khi gọi thẳng API. Ngoại lệ có tên của INV-05 về bản dùng chung (D89): mọi khách sạn được đọc dòng `HotelId` trống cùng dòng của khách sạn mình, và chỉ ghi dòng `HotelId` trống bằng phạm vi Chung, không đổi `HotelId`; mã mẫu, quy tắc, cấu hình hay dòng nhật ký thuộc khách sạn khác với khách sạn đang chọn coi như không tìm thấy, cùng thông điệp "Dữ liệu không tồn tại" với mã không tồn tại. Hồ sơ khách thuộc một khách sạn (D75): bộ xử lý EV-24 và EV-30 truy vấn `NotificationLog` theo cặp (`HotelId` của phong bì, mã khách), không có ngoại lệ không kèm `HotelId` (BR-M14-056, BR-M14-089). | D13; D75; D89; DC-02; INV-05; INV-37; DB Phần B.8 (`NotificationTemplate.HotelId` nullable) |
| BR-M14-002 | PHẢI | Mọi giờ trong ngày theo giờ Việt Nam UTC+7: `CreatedDate`, `SentDate`, `SendAtTime`, giờ so sánh của tác vụ theo lịch. Không có cột múi giờ. So sánh theo ngày nghiệp vụ (ngày nhận, ngày trả, ngày mục tiêu của nhắc) dùng ngày hệ thống của khách sạn đọc qua VW-01, không dùng ngày đồng hồ. | D28; DC-01; INV-04; GAP-24 |
| BR-M14-003 | PHẢI | Mỗi thao tác thêm, sửa, xoá mẫu, quy tắc, cấu hình nhà cung cấp, sửa tham số gửi thông báo, Gửi lại và Gửi lại tới địa chỉ khác sinh nhật ký thao tác do core ghi, kèm người thực hiện (DC-07) và `HotelId` (trống với bản dùng chung). Nội dung ghi do từng mã hành động tự khai (CO-3, D89): mẫu, quy tắc và tham số gửi thông báo ghi giá trị trước và sau; `M14-F03-ADD` và `M14-F03-EDIT` ghi giá trị trước và sau của mọi cột như mẫu và quy tắc, kể cả `ApiSecret` nguyên văn (D90, CO-3 của hợp đồng 0.4.42); `M14-F04-RESEND` ghi mã dòng nhật ký nguồn, kênh và người thực hiện; `M14-F04-RESEND_OTHER` (hành động nhạy cảm ở mục 12 của hợp đồng) ghi mã dòng nhật ký nguồn, kênh, lý do bắt buộc và người thực hiện, KHÔNG ghi địa chỉ cũ lẫn địa chỉ mới vì nhật ký của core không xoá và không che được (D32). `M14-F03-VERIFY` và `M14-F06-MARK_SEEN` không đổi dữ liệu nghiệp vụ nên không sinh nhật ký giá trị. | D14; D32; D89; D90; INV-14; CO-3; DB Phần B.8 (cột `ApiSecretEncrypted` của nguồn thành `ApiSecret` theo D90) |
| BR-M14-004 | PHẢI | `Channel` có ba giá trị: Email (0), SMS (1), Internal (2). Email và SMS gửi ra ngoài qua nhà cung cấp và cần địa chỉ nhận. Internal là kênh nội bộ: nội dung hiển thị trong ứng dụng cho quản lý (M14-F06), không cần nhà cung cấp, địa chỉ nhận hay đồng ý. Thêm kênh mới là thêm giá trị ở cuối (CR-02) kèm khai nhóm (CR-11), một bộ chuyển đổi nhà cung cấp, các dòng `CustomerChannelConsent` của khách ở MOD-03 cùng những dòng mẫu, quy tắc; không sửa lược đồ (EP-03). Giá trị Internal (2) suy từ cụm "kênh nội bộ" của XF-17 bước 4; nguồn cũ chỉ có Email (0) và SMS (1); điều phối đã chốt Internal là giá trị của `Channel` (OQ-M14-009 đã đóng). Mặc định kênh (hợp đồng 0.4.46, D93, XF-17 bước 2): kênh Email bật và kênh SMS tắt. Dữ liệu khởi tạo (mục 5) tạo mọi quy tắc chung kênh SMS ở trạng thái không hoạt động, còn quy tắc chung kênh Email hoạt động, trừ `BIRTHDAY_GREETING` và `EV-20` đã tắt từ trước (OQ-M14-001); `CHECKOUT_REMINDER` chỉ có mẫu SMS nên mặc định chưa có kênh nào hoạt động [CẦN XÁC NHẬN: OQ-M14-050]. Khách sạn chưa cấu hình nhà cung cấp SMS vẫn dùng đủ thông báo qua Email: nhà cung cấp SMS KHÔNG bắt buộc, quy tắc SMS chỉ phát sinh dòng bỏ qua `KHONG_CO_NHA_CUNG_CAP` sau khi khách sạn tự bật (BR-M14-007). Ngưỡng 9 đến 15 chữ số của số điện thoại (BR-M14-100 điểm (f)) chỉ được kiểm khi một quy tắc SMS đang hoạt động xử lý thông báo; số không đạt ngưỡng thì dòng SMS ghi bỏ qua `KHONG_CO_DIA_CHI`, còn nơi nhập số điện thoại ở đơn chỉ cảnh báo mềm và không chặn lưu (hợp đồng 0.4.47, XF-17 bước 2; OQ-M14-052 đã đóng). | EP-03; CR-02; CR-11; XF-17 bước 2 và bước 4; D93; DB Phần E (`ENotificationChannel`) |
| BR-M14-005 | PHẢI | `TriggerCode` (loại thông báo) có mười bốn giá trị ở bảng "Danh mục loại thông báo" bên dưới: mười là mã sự kiện EV-nn (`EV-01`, `EV-03`, `EV-09`, `EV-10`, `EV-12`, `EV-13`, `EV-14`, `EV-20`, `EV-23`, `EV-32`), bốn là loại mốc của EV-17 (`CHECKIN_REMINDER`, `CHECKOUT_REMINDER`, `BIRTHDAY_GREETING`, `HOLD_UNTIL`, chuỗi chữ in hoa nối gạch dưới). `TriggerCode` là tên cột của `NotificationRule` theo mục 2.3 của hợp đồng; mã `EV-nn` chính là `EventCode` ở phong bì sự kiện (DC-10), nên sự kiện tới khớp thẳng với quy tắc (OQ-M14-013 đã đóng). Tám loại hướng khách (bảy loại thay bảy giá trị của `ENotificationEventType` cũ, cộng `EV-20` mới) và sáu loại vận hành mới (`EV-13`, `EV-14`, `EV-23`, `HOLD_UNTIL` của bản 0.4.0; `EV-10` thêm ở cuối bảng từ bản 0.6, BR-M14-093; `EV-32` thêm ở cuối bảng từ bản 0.7, BR-M14-095). Giá trị không đổi nghĩa sau khi dùng (CR-03); giá trị mới chỉ thêm ở cuối bảng và PHẢI khai nhóm, kênh cho phép, người nhận, nguồn kích hoạt (CR-02, CR-11). EV-09 gom cả Huỷ và NoShow dưới một `TriggerCode`. `EV-15` (khiếu nại được ghi nhận) chưa có `TriggerCode`: sự kiện giữ làm điểm gắn (EP-04). | EP-03; CR-02; CR-03; CR-11; DB Phần E (`ENotificationEventType`); M19 mục 3; XF-17 bước 4 |
| BR-M14-006 | KHÔNG ĐƯỢC | Nội dung thông báo, `RenderedBody`, `RecipientAddress` và mọi cột của MOD-14 KHÔNG ĐƯỢC chứa số giấy tờ (CCCD, hộ chiếu) của khách. MOD-14 KHÔNG ĐƯỢC đọc VW-18 và KHÔNG ĐƯỢC lấy cột số giấy tờ của VW-09 nhóm (c) (MOD-14 đọc nhóm này chỉ để lấy điện thoại, email, đồng ý và `ConsentSource`); danh sách biến cho phép ở bảng "Biến cho phép" không có biến số giấy tờ. Mỗi lời gọi VW-09 của MOD-14 kèm `HotelId` và mang danh sách cột cố định gồm `Id`, `FullName`, `Phone`, `Email`, `Birthday`, `IsAnonymized` và dòng đồng ý (`Channel`, `IsAllowed`, `ConsentSource`) (D91); không lời gọi nào xin số giấy tờ, `IdentificationType`, `IdDocRevision`, địa chỉ cư trú, `Sex` hay cột khác ngoài danh sách đó, dù VW-09 trả nhóm (c) nguyên văn (D90). Từ hợp đồng 0.4.44 VW-09 chỉ trả đúng các cột mà bên đọc nêu ở mỗi lời gọi, nên số giấy tờ nguyên văn không rời MOD-03 sang MOD-14; danh sách cột là danh sách cố định của module, không đổi theo cấu hình hay người dùng, và MOD-03 dựa vào đó để không trao số giấy tờ cho MOD-14. Hợp đồng 0.4.45 (VW-09) nêu đúng danh sách này của MOD-14: `Id`, họ tên, `IsAnonymized`, ngày sinh (cho `BIRTHDAY_GREETING`, BR-M14-064), điện thoại, email và đồng ý kèm `ConsentSource` (OQ-M14-049 đã đóng). Đây là phạm vi nội dung thông báo của module, không phải quy tắc che hay mã hoá (D90). | D90; VW-09; VW-18; QĐ #14 (phần mã hoá và che thay bởi D90) |
| BR-M14-007 | PHẢI | Thiếu cấu hình không làm hỏng dữ liệu đã ghi và không chặn luồng nghiệp vụ của module phát sự kiện (bên nhận chạy sau commit). Thiếu quy tắc hoạt động hoặc thiếu nhà cung cấp thì không gửi và ghi một dòng nhật ký bỏ qua kèm lý do `KHONG_CO_QUY_TAC` hoặc `KHONG_CO_NHA_CUNG_CAP` (BR-M14-055). Dòng bỏ qua không cần kênh và mẫu: `Channel` và `TemplateId` của nhật ký trống được khi `Status` là Skipped (CF-03; OQ-M14-014 đã đóng). Thiếu mẫu hoặc đồng ý cũng ghi dòng bỏ qua kèm lý do. | CF-03; CR-05; CR-07; XF-01 bước 9; M16 mục 3 bước 15 |

Danh mục loại thông báo (`TriggerCode`); cột Nhóm quyết định việc kiểm đồng ý (BR-M14-031):

| TriggerCode | Tên | Nhóm | Nguồn kích hoạt | Kênh cho phép | Người nhận | Đơn vị `LeadOffset` | Giá trị cũ của `ENotificationEventType` |
|---|---|---|---|---|---|---|---|
| `EV-01` | Đặt phòng thành công | Giao dịch | Sự kiện EV-01 (MOD-06 phát) | Email (0); SMS (1) | Người đặt của đơn | không dùng | BookingConfirmed (0) |
| `CHECKIN_REMINDER` | Nhắc trước ngày Check-in | Nhắc và tiếp thị | Loại mốc của EV-17 (MOD-14 phát) | Email (0); SMS (1) | Người đặt của đơn | ngày | CheckInReminder (1) |
| `EV-03` | Chào mừng khi Check-in | Nhắc và tiếp thị | Sự kiện EV-03 (MOD-06 phát) | Email (0); SMS (1) | Từng khách trong phòng-đơn vừa Check-in; người đặt của đơn khi một lô Check-in có từ CF-13 phòng-đơn của đơn đó (BR-M14-081) | không dùng | WelcomeCheckIn (2) |
| `CHECKOUT_REMINDER` | Nhắc trước giờ Check-out | Nhắc và tiếp thị | Loại mốc của EV-17 (MOD-14 phát) | Email (0); SMS (1) | Người đặt của đơn | phút | CheckOutReminder (3) |
| `EV-12` | Hoá đơn điện tử đã phát hành | Giao dịch | Sự kiện EV-12 (MOD-09 phát) | Email (0) | Người mua (email trong sự kiện) | không dùng | InvoiceIssued (4) |
| `EV-09` | Phòng-đơn bị huỷ hoặc không đến | Giao dịch | Sự kiện EV-09 (MOD-06 phát) | Email (0); SMS (1) | Người đặt của đơn, một thông báo cho mỗi lần thao tác huỷ hoặc mỗi lô (BR-M14-037, BR-M14-081) | không dùng | ReservationCancelled (5) |
| `BIRTHDAY_GREETING` | Chúc mừng sinh nhật (tuỳ chọn) | Nhắc và tiếp thị | Loại mốc của EV-17 (MOD-14 phát) | Email (0); SMS (1) | Khách có sinh nhật đang ở khách sạn | ngày | BirthdayGreeting (6) |
| `EV-20` | Đơn đã thay đổi (mặc định tắt) | Giao dịch | Sự kiện EV-20 (MOD-06 phát) | Email (0) | Người đặt của đơn | không dùng | không có (mới) |
| `EV-13` | Cảnh báo tồn kho âm | Vận hành | Sự kiện EV-13 (MOD-12 phát) | Internal (2) | Danh sách cảnh báo vận hành của khách sạn | không dùng | không có (mới) |
| `EV-23` | Cảnh báo đóng ngày lỗi | Vận hành | Sự kiện EV-23 (MOD-11 phát) | Internal (2) | Danh sách cảnh báo vận hành của khách sạn | không dùng | không có (mới) |
| `EV-14` | Cảnh báo ca đóng có chênh lệch | Vận hành | Sự kiện EV-14 (MOD-10 phát) | Internal (2) | Danh sách cảnh báo vận hành của khách sạn | không dùng | không có (mới) |
| `HOLD_UNTIL` | Nhắc hạn giữ phòng | Vận hành | Loại mốc của EV-17 (MOD-14 phát) | Internal (2) | Danh sách cảnh báo vận hành của khách sạn | phút | không có (mới) |
| `EV-10` | Cảnh báo đóng ngày có cảnh báo | Vận hành | Sự kiện EV-10 (MOD-11 phát, tạo cảnh báo khi `WarningCount` lớn hơn 0) | Internal (2) | Danh sách cảnh báo vận hành của khách sạn | không dùng | không có (mới) |
| `EV-32` | Cảnh báo đơn kênh bán hết phòng | Vận hành | Sự kiện EV-32 (MOD-16 phát, tạo cảnh báo khi mã lý do là `HET_PHONG`) | Internal (2) | Danh sách cảnh báo vận hành của khách sạn | không dùng | không có (mới) |

Biến cho phép trong mẫu (biến viết dạng `{{Tên}}`; mẫu chứa biến ngoài danh sách của `TriggerCode` bị chặn lưu, BR-M14-013):

| TriggerCode | Biến cho phép |
|---|---|
| `EV-01` | `{{HotelName}}`, `{{HotelAddress}}`, `{{HotelPhone}}`, `{{HotelEmail}}`, `{{GuestName}}`, `{{BookingReference}}`, `{{CheckInDate}}`, `{{CheckOutDate}}`, `{{BookingTerms}}` (chỉ ở `BodyTemplate` kênh Email, BR-M14-116) |
| `CHECKIN_REMINDER` | `{{HotelName}}`, `{{HotelAddress}}`, `{{HotelPhone}}`, `{{HotelEmail}}`, `{{GuestName}}`, `{{BookingReference}}`, `{{CheckInDate}}`, `{{CheckInTime}}`, `{{CheckOutDate}}`, `{{OptOutText}}` |
| `EV-03` | `{{HotelName}}`, `{{HotelAddress}}`, `{{HotelPhone}}`, `{{HotelEmail}}`, `{{GuestName}}`, `{{BookingReference}}`, `{{RoomCode}}`, `{{CheckOutDate}}`, `{{CheckOutTime}}`, `{{OptOutText}}` |
| `CHECKOUT_REMINDER` | `{{HotelName}}`, `{{HotelAddress}}`, `{{HotelPhone}}`, `{{HotelEmail}}`, `{{GuestName}}`, `{{BookingReference}}`, `{{RoomCode}}`, `{{CheckOutDate}}`, `{{CheckOutTime}}`, `{{OptOutText}}` |
| `EV-12` | `{{HotelName}}`, `{{HotelAddress}}`, `{{HotelPhone}}`, `{{HotelEmail}}`, `{{BuyerName}}`, `{{InvoiceNumber}}`, `{{LookupCode}}` |
| `EV-09` | `{{HotelName}}`, `{{HotelAddress}}`, `{{HotelPhone}}`, `{{HotelEmail}}`, `{{GuestName}}`, `{{BookingReference}}`, `{{RoomTypeName}}`, `{{CancelType}}`, `{{CheckInDate}}`, `{{CheckOutDate}}` |
| `BIRTHDAY_GREETING` | `{{HotelName}}`, `{{HotelAddress}}`, `{{HotelPhone}}`, `{{HotelEmail}}`, `{{GuestName}}`, `{{OptOutText}}` |
| `EV-20` | `{{HotelName}}`, `{{HotelAddress}}`, `{{HotelPhone}}`, `{{HotelEmail}}`, `{{GuestName}}`, `{{BookingReference}}`, `{{RoomTypeName}}`, `{{CheckInDate}}`, `{{CheckOutDate}}` |
| `EV-13` | `{{HotelName}}`, `{{ProductName}}`, `{{WarehouseName}}`, `{{CurrentStock}}`, `{{BusinessDate}}` |
| `EV-23` | `{{HotelName}}`, `{{BusinessDate}}`, `{{ErrorReason}}` |
| `EV-14` | `{{HotelName}}`, `{{ShiftId}}`, `{{ShiftUserId}}`, `{{ShiftDifference}}`, `{{BusinessDate}}` |
| `HOLD_UNTIL` | `{{HotelName}}`, `{{BookingReference}}`, `{{HoldUntil}}` |
| `EV-10` | `{{HotelName}}`, `{{BusinessDate}}`, `{{WarningCount}}`, `{{HighWarningCount}}`, `{{CloseUserId}}` |
| `EV-32` | `{{HotelName}}`, `{{ChannelOrderCode}}`, `{{RoomTypeName}}`, `{{ShortageDate}}`, `{{ShortageRooms}}` |

Nguồn dữ liệu và giá trị xem trước của từng biến (giá trị xem trước dùng cho M14-F01-PREVIEW, không đọc dữ liệu thật):

| Biến | Nghĩa và nguồn | Giá trị xem trước |
|---|---|---|
| `{{HotelName}}` | Tên khách sạn: `Hotel.Name` qua VW-07 | Khách sạn Mẫu |
| `{{HotelAddress}}` | Địa chỉ khách sạn: `Hotel.Address` qua VW-07 | 12 Đường Mẫu, Quận 1 |
| `{{HotelPhone}}` | Điện thoại khách sạn: `Hotel.Phone` qua VW-07 | 0900000000 |
| `{{HotelEmail}}` | Email khách sạn: `Hotel.Email` qua VW-07 | lienhe@khachsanmau.example |
| `{{BookingTerms}}` | Điều khoản chung và chính sách huỷ của khách sạn (CF-49): `Hotel.BookingTerms` qua VW-07, in nguyên văn kể cả các dòng xuống hàng; trống thì dựng ra chuỗi rỗng; chỉ có ở mẫu `EV-01` kênh Email (BR-M14-116) | Huỷ miễn phí trước ngày nhận 2 ngày. Huỷ muộn tính phí 1 đêm. |
| `{{GuestName}}` | Họ tên người nhận: `Customer.FullName` qua VW-09, hoặc `OrdererFullName` qua VW-04 khi đơn chưa gắn khách; trống thì thay bằng "Quý khách" | Nguyễn Văn A |
| `{{BuyerName}}` | Tên người mua trong sự kiện EV-12; trống thì thay bằng "Quý khách" | Công ty Mẫu |
| `{{BookingReference}}` | `BookingReference` của đơn qua VW-04 | BK-2026-00001 |
| `{{CheckInDate}}` | Ngày nhận, định dạng dd/MM/yyyy: EV-01 là ngày nhận nhỏ nhất của đơn; `CHECKIN_REMINDER` là ngày mục tiêu; EV-09 và EV-20 là ngày nhận nhỏ nhất của các phòng-đơn trong thông báo (đọc VW-03) | 15/11/2026 |
| `{{CheckOutDate}}` | Ngày trả, định dạng dd/MM/yyyy: EV-01 là ngày trả lớn nhất của đơn; EV-03 là ngày trả của phòng-đơn; EV-09 và EV-20 là ngày trả lớn nhất của các phòng-đơn trong thông báo (đọc VW-03); `CHECKOUT_REMINDER` là ngày mục tiêu | 17/11/2026 |
| `{{CheckInTime}}` | Giờ chuẩn nhận phòng, định dạng HH:mm: `StdCheckInTime` của phòng-đơn nhận sớm nhất của đơn (VW-03); trống thì giờ chuẩn hiện hành của khách sạn từ VW-07 (CF-07, CR-14) [CẦN XÁC NHẬN: OQ-M14-023] | 14:00 |
| `{{CheckOutTime}}` | Giờ chuẩn trả phòng, định dạng HH:mm: `StdCheckOutTime` của phòng-đơn (VW-03); trống thì giờ chuẩn hiện hành của khách sạn từ VW-07 (CF-07, CR-14) [CẦN XÁC NHẬN: OQ-M14-023] | 12:00 |
| `{{RoomCode}}` | `Room.Code` qua VW-07; nhiều phòng nối bằng dấu phẩy theo mã phòng tăng dần, liệt kê tối đa 5 mã đầu rồi thêm "và N phòng khác" với N là số phòng còn lại; giới hạn độ dài của kênh áp cho nội dung đã dựng (BR-M14-050) (OQ-M14-016 đã đóng) | 201 |
| `{{RoomTypeName}}` | Tên loại phòng của các phòng-đơn trong một thông báo huỷ hoặc đơn đã thay đổi: `RoomTypeId` của VW-03 tra qua VW-07, mỗi tên một lần, nối bằng dấu phẩy; với EV-32 là tên loại phòng của `RoomTypeId` thiếu trong sự kiện, tra qua VW-07 | Deluxe |
| `{{CancelType}}` | Loại của EV-09: "Huỷ" hoặc "Không đến" | Huỷ |
| `{{InvoiceNumber}}` | Số hoá đơn trong sự kiện EV-12 | 0000123 |
| `{{LookupCode}}` | Mã tra cứu hoá đơn (`LookupCode`) trong sự kiện EV-12 | TC123456 |
| `{{ProductName}}` | `Product.Name` của sản phẩm trong EV-13 qua VW-07 | Nước suối |
| `{{WarehouseName}}` | `Warehouse.Name` của kho trong EV-13 qua VW-07 (hợp đồng 0.4.47); không đọc được tên kho thì thay chuỗi rỗng (BR-M14-050) | Kho chính |
| `{{CurrentStock}}` | Tồn hiện tại của kho đó trong EV-13 (không phải tồn cộng các kho), tối đa 3 chữ số thập phân | -2 |
| `{{BusinessDate}}` | Ngày hệ thống của khách sạn (VW-01), định dạng dd/MM/yyyy; với EV-23 là ngày đóng bị lỗi trong sự kiện; với EV-10 là ngày vừa đóng trong sự kiện; với EV-14 là ngày hệ thống lúc xử lý | 14/11/2026 |
| `{{ErrorReason}}` | Câu cố định theo mã nguyên nhân của EV-23 (BR-M14-073): `GHI_LOI` là "Lỗi ghi dữ liệu", `HET_HAN_CHO_KHOA` là "Hệ thống đang bận, chờ quá thời gian", `LOI_KHAC` hoặc mã khác là "Lỗi khác" | Lỗi ghi dữ liệu |
| `{{OptOutText}}` | Hướng dẫn từ chối nhận thông báo: chuỗi "Để ngừng nhận thông báo này, vui lòng liên hệ " cộng `Hotel.Phone` qua VW-07 (cộng `Hotel.Email` khi khách sạn không có điện thoại; khách sạn không có cả hai thì biến dựng ra chuỗi rỗng, BR-M14-099 và BR-M14-108); chỉ có ở bốn loại thuộc nhóm nhắc và tiếp thị [CẦN XÁC NHẬN: OQ-M14-022] | Để ngừng nhận thông báo này, vui lòng liên hệ 0900000000. |
| `{{ShiftId}}` | Mã ca trong sự kiện EV-14 | 12 |
| `{{ShiftUserId}}` | Tên hiển thị của người dùng core đã bấm đóng ca (ĐỔI 2026-12-23, dev chốt mặc định, NotificationLog #26; trước là mã số; MOD-14 tra TÊN HIỂN THỊ của người dùng core theo mã (dịch vụ người dùng của lõi; không có tên hiển thị thì dùng tên đăng nhập); không tra được hoặc mã không hợp lệ thì dựng "không rõ" và vẫn ghi cảnh báo; khoá biến `CloseUserId` / `ShiftUserId` GIỮ NGUYÊN để mẫu đã lưu và mẫu seed không hỏng), lấy từ trường `ClosedByUserId` của sự kiện EV-14 (hợp đồng 0.4.41: EV-14 mang `UserId` là chủ ca và `ClosedByUserId` là người bấm đóng ca; khi đóng thường là chủ ca, khi đóng qua duyệt chênh lệch là người duyệt bấm làm ca sang Closed, khi đóng cưỡng bức là quản lý, luôn cùng người thực hiện của phong bì; ở hai đường sau người đó không phải chủ ca `UserId`, hợp đồng 0.4.43; phong bì thiếu người thực hiện thì dựng "không rõ", BR-M14-115; OQ-M14-020 phần (c) đã đóng) | Lê Thu Hà |
| `{{ShiftDifference}}` | Chênh lệch tiền mặt của ca trong sự kiện EV-14, giữ dấu của sự kiện, định dạng số nguyên có dấu phân cách hàng nghìn [CẦN XÁC NHẬN: OQ-M14-020] | -50,000 |
| `{{HoldUntil}}` | `Reservation.HoldUntil` của đơn tạm giữ (`IsHold` true) qua VW-04, định dạng dd/MM/yyyy HH:mm | 10/12/2026 18:00 |
| `{{WarningCount}}` | Số vướng mức cảnh báo mà lần chạy trong giao dịch Đóng ngày ghi nhận (kể cả vướng người đóng ngày chưa thấy ở lần xem trước), trong sự kiện EV-10 (`WarningCount`, do MOD-11 đếm); số nguyên | 3 |
| `{{HighWarningCount}}` | Trong số đó, số vướng mức Cảnh báo cao, trong sự kiện EV-10 (`HighWarningCount`); số nguyên | 1 |
| `{{CloseUserId}}` | Tên hiển thị của người dùng core đã bấm Đóng ngày (ĐỔI 2026-12-23, dev chốt mặc định, NotificationLog #26; trước là mã số; MOD-14 tra TÊN HIỂN THỊ của người dùng core theo mã (dịch vụ người dùng của lõi; không có tên hiển thị thì dùng tên đăng nhập); không tra được hoặc mã không hợp lệ thì dựng "không rõ" và vẫn ghi cảnh báo; khoá biến `CloseUserId` / `ShiftUserId` GIỮ NGUYÊN để mẫu đã lưu và mẫu seed không hỏng), lấy từ phong bì của EV-10 (DC-10); phong bì thiếu người thực hiện, hoặc không tra được tên, thì dựng "không rõ" (BR-M14-115) | Lê Thu Hà |
| `{{ChannelOrderCode}}` | Mã đơn kênh (`ChannelOrderCode`) trong sự kiện EV-32; mã do kênh bán cấp cho đơn, không phải dữ liệu cá nhân | HL-6007 |
| `{{ShortageDate}}` | Ngày đầu tiên thiếu phòng trong sự kiện EV-32 (mã lý do `HET_PHONG`), định dạng dd/MM/yyyy | 10/12/2026 |
| `{{ShortageRooms}}` | Số phòng thiếu của loại phòng ở ngày đầu tiên thiếu, trong sự kiện EV-32; số nguyên | 1 |

Các luồng chuẩn của module (mỗi luồng là một bảng). Luồng LF-M14-01 và LF-M14-02 là khung chung; các luồng còn lại xử lý từng sự kiện kích hoạt.

Luồng LF-M14-01: Nhận một sự kiện kích hoạt thông báo (khung chung của LF-M14-03, LF-M14-04, LF-M14-05, LF-M14-06, LF-M14-09, LF-M14-10, LF-M14-15, LF-M14-16, LF-M14-19, LF-M14-20).

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Hệ thống | Nhận sự kiện từ `EventOutbox` của module phát vào `EventInbox` của MOD-14, giao ít nhất một lần | `EventId` đã xử lý: bỏ qua, không làm gì thêm (BR-M14-039) |
| 2 | MOD-14 | Lấy `HotelId` từ phong bì sự kiện (DC-10) và đối chiếu `EventCode` của phong bì với `TriggerCode` ở bảng "Danh mục loại thông báo" (với EV-17 dùng loại mốc của sự kiện) | Phong bì thiếu `HotelId`: bỏ qua và ghi lỗi hệ thống, không ghi nhật ký gửi; thiếu mã đối tượng hoặc thời điểm phát: không xử lý, ghi dòng lỗi vào nhật ký vận hành kèm `EventId` và đánh dấu đã xử lý (BR-M14-115) |
| 3 | MOD-14 | Chọn các quy tắc áp dụng của (khách sạn, `TriggerCode`) theo BR-M14-025 | Không có quy tắc hoạt động: ghi một dòng Skipped `KHONG_CO_QUY_TAC` (`Channel` và `TemplateId` trống) rồi dừng (BR-M14-007); sự kiện mang `BatchId` ghi một dòng cho cả lô (BR-M14-049) |
| 4 | MOD-14 | Với mỗi quy tắc áp dụng: xác định người nhận theo luồng riêng của sự kiện; sự kiện EV-03, EV-09, EV-20 mang `BatchId` thì chỉ ghi vùng đệm `NotificationBatchItem` rồi dừng, thông báo gửi khi nhận EV-26 (LF-M14-13); EV-20 không mang `BatchId` cũng ghi vùng đệm theo `RequestId` (LF-M14-16) | Không xác định được người nhận: ghi nhật ký bỏ qua `KHONG_CO_NGUOI_NHAN` (BR-M14-029) |
| 5 | MOD-14 | Với mỗi cặp (quy tắc, người nhận): chạy LF-M14-02 | Mỗi cặp ghi đúng một dòng nhật ký, hoặc không ghi khi `DedupKey` đã có |
| 6 | Hệ thống | Mọi cặp đã xử lý xong | Đánh dấu `EventId` đã xử lý; lỗi hệ thống ở bước bất kỳ thì không đánh dấu, sự kiện được giao lại và chạy lặp lại không gửi trùng nhờ `DedupKey` (BR-M14-049) |

Luồng LF-M14-02: Gửi một thông báo tới một người nhận (khung chung của mọi lần gửi).

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | MOD-14 | Tính `DedupKey` theo BR-M14-049, chiếm khoá xử lý độc quyền theo (`HotelId`, khoá nguồn) (BR-M14-101), rồi tìm dòng `NotificationLog` có cùng `DedupKey` | Đã có: nhả khoá, dừng, không ghi dòng mới, không gửi |
| 2 | MOD-14 | Kiểm mẫu của quy tắc tồn tại và `IsActive` true; với `EV-01`, `EV-09`, `EV-20` kiểm thêm đơn kênh bán (BR-M14-105) | Mẫu không hoạt động: ghi Skipped `MAU_KHONG_HOAT_DONG`; đơn có `OnlineCode` khác trống mà khách sạn chưa bật gửi cả đơn kênh: ghi Skipped `DON_KENH_BAN` |
| 3 | MOD-14 | `Channel` là Internal: chuyển sang bước 6 | Internal không cần đồng ý, địa chỉ, nhà cung cấp |
| 4 | MOD-14 | `Channel` là Email hoặc SMS: kiểm người nhận theo BR-M14-031, BR-M14-032, BR-M14-033, BR-M14-034 | Khách đã ẩn danh hoá: Skipped `DA_AN_DANH`; thông báo nhóm nhắc và tiếp thị mà không có dòng đồng ý hoặc `IsAllowed` false: Skipped `KHONG_DONG_Y` (nhóm giao dịch không kiểm đồng ý; riêng EV-03 không mang `BatchId`, khách có cờ `ConsentGivenAtCheckIn` true được coi là đồng ý cho chính thông báo của sự kiện đó, BR-M14-113); địa chỉ trống hoặc sai dạng: Skipped `KHONG_CO_DIA_CHI` |
| 5 | MOD-14 | Tìm cấu hình `NotificationProviderConfig` có `IsActive` true của (`HotelId`, `Channel`) và bộ chuyển đổi của `ProviderCode` | Không có cấu hình: Skipped `KHONG_CO_NHA_CUNG_CAP`; không có bộ chuyển đổi: Skipped `KHONG_CO_BO_CHUYEN_DOI` |
| 6 | MOD-14 | Dựng Subject và nội dung từ mẫu theo BR-M14-050 và BR-M14-099 | Không đọc được dữ liệu cần cho biến, hoặc thiếu biến bắt buộc: Failed `KHONG_DOC_DUOC_DU_LIEU`; dòng Failed của kênh Internal mang `DedupKey` kèm hậu tố `#F<SourceEventId>` để không chiếm khoá của cảnh báo thật (BR-M14-104) |
| 7 | MOD-14 | Email, SMS: gọi bộ chuyển đổi theo BR-M14-051; Internal: không gọi nhà cung cấp | Thành công: Sent; lỗi hoặc quá thời gian chờ `ProviderTimeoutSeconds` (CF-22, mặc định 30 giây): Failed `NHA_CUNG_CAP_LOI`, tự thử lại theo LF-M14-14 |
| 8 | MOD-14 | Ghi đúng một dòng `NotificationLog` với trạng thái cuối (BR-M14-052), `AttemptNo` 1, rồi nhả khoá xử lý | Hai xử lý đồng thời cùng `DedupKey`: xử lý đến sau chờ khoá ở bước 1, kiểm lại thấy dòng đã ghi thì dừng, không gọi nhà cung cấp lần hai, không báo lỗi (BR-M14-101) |

Luồng LF-M14-03: Xử lý EV-01 (đặt phòng thành công).

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | MOD-06 | Ghi EV-01 vào `EventOutbox` trong cùng giao dịch tạo đơn (XF-02 bước 5, XF-03 bước 3), và ghi thêm một EV-01 mới khi Xác nhận đặt phòng một đơn tạm giữ (XF-21 bước 5) | EV-01 mang mã đơn, `BookingReference`, khoảng ngày, đối tác, người đặt và `IsHold` (true với đơn tạm giữ lúc tạo, false ở lần phát khi Xác nhận đặt phòng, hợp đồng 0.4.47) |
| 2 | MOD-14 | Chạy LF-M14-01 bước 1 đến bước 3 với `TriggerCode` `EV-01`; sự kiện mang `IsHold` true thì với mỗi quy tắc áp dụng ghi một dòng Skipped `DON_TAM_GIU` rồi dừng, không đọc đơn (BR-M14-035) | Theo LF-M14-01; đơn tạm giữ chưa nhận thư nào |
| 3 | MOD-14 | Đọc VW-04 theo mã đơn: `BookingReference`, `OrdererFullName`, `OrdererEmail`, `OrdererPhone`, `OrdererCustomerId`, `OnlineCode` | Không đọc được đơn: Failed `KHONG_DOC_DUOC_DU_LIEU` |
| 4 | MOD-14 | Xác định người nhận là người đặt theo BR-M14-030: địa chỉ lấy từ bản chụp của đơn trước, hồ sơ khách sau | Đơn chưa gắn khách: Email tới `OrdererEmail`, SMS tới `OrdererPhone` khi khách sạn có quy tắc SMS hoạt động (BR-M14-032); thiếu địa chỉ của kênh: Skipped `KHONG_CO_DIA_CHI` |
| 5 | MOD-14 | Chạy LF-M14-02 cho từng quy tắc; `{{CheckInDate}}` và `{{CheckOutDate}}` lấy từ khoảng ngày trong sự kiện (BR-M14-035) | Mỗi quy tắc một dòng nhật ký |

Luồng LF-M14-04: Xử lý EV-03 (Check-in).

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | MOD-06 | Ghi EV-03 vào `EventOutbox` trong cùng giao dịch Check-in (XF-04 bước 8); mang `BatchId` khi Check-in chạy trong lô (XF-26) | EV-03 mang mã phòng-đơn, `RoomId`, danh sách khách trong phòng (mỗi khách kèm cờ `ConsentGivenAtCheckIn`: true khi khách được tick đồng ý ở hộp thoại Check-in này; CMD-09 do MOD-06 gọi sau commit nên có thể chưa xong lúc MOD-14 xử lý, BR-M14-113), ngày hệ thống, `ActualCheckInTime`, `BatchId` |
| 2 | MOD-14 | Chạy LF-M14-01 bước 1 đến bước 3 với `TriggerCode` `EV-03` | Theo LF-M14-01 |
| 3 | MOD-14 | Sự kiện không mang `BatchId`: lấy danh sách khách trong phòng từ sự kiện; đọc từng khách qua VW-09 kèm `HotelId` của phong bì (BR-M14-097) và lấy cờ `ConsentGivenAtCheckIn` của từng khách từ sự kiện (BR-M14-113); đọc mã đơn và ngày trả qua VW-03; đọc mã phòng qua VW-07. Sự kiện mang `BatchId`: ghi vùng đệm và dừng, thông báo gửi khi nhận EV-26 (LF-M14-13) | Danh sách khách trống: ghi Skipped `KHONG_CO_NGUOI_NHAN` một dòng cho mỗi quy tắc (BR-M14-036) |
| 4 | MOD-14 | Sự kiện không mang `BatchId`: chạy LF-M14-02 cho từng (quy tắc, khách) | Mỗi khách một dòng nhật ký cho mỗi quy tắc |

Luồng LF-M14-05: Xử lý EV-09 (huỷ hoặc không đến), một thông báo cho mỗi lần thao tác huỷ.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | MOD-06 | Ghi một EV-09 cho mỗi phòng-đơn bị huỷ hoặc không đến vào `EventOutbox` trong cùng giao dịch huỷ (XF-11 bước 5); huỷ từ 2 phòng-đơn trở lên chạy trong lô nên mỗi sự kiện mang `BatchId` | EV-09 mang mã đơn, mã phòng-đơn, lý do, loại (Cancel hoặc NoShow), `BatchId` |
| 2 | MOD-14 | Chạy LF-M14-01 bước 1 đến bước 3 với `TriggerCode` `EV-09` | Theo LF-M14-01 |
| 3 | MOD-14 | Sự kiện mang `BatchId`: ghi vùng đệm và dừng, một thông báo cho mỗi đơn của lô được gửi khi nhận EV-26 (LF-M14-13) | Theo LF-M14-13 |
| 4 | MOD-14 | Sự kiện không mang `BatchId` (thao tác một phòng-đơn): đọc VW-03 theo mã phòng-đơn của sự kiện (`RoomTypeId`, ngày nhận, ngày trả) và VW-04 theo mã đơn | Không đọc được: Failed `KHONG_DOC_DUOC_DU_LIEU` |
| 5 | MOD-14 | Tính `DedupKey` theo mã đơn, loại và mã lần thao tác `RequestId` mà EV-09 mang (BR-M14-049): mỗi lần thao tác huỷ một thông báo | `DedupKey` đã có (giao lại cùng `RequestId`): dừng, không ghi dòng mới (BR-M14-037) |
| 6 | MOD-14 | Xác định người nhận là người đặt theo BR-M14-030; `{{CancelType}}` là "Huỷ" khi loại là Cancel, "Không đến" khi loại là NoShow; `{{RoomTypeName}}`, `{{CheckInDate}}`, `{{CheckOutDate}}` lấy theo phòng-đơn của sự kiện; lý do KHÔNG đưa vào nội dung | Người nhận theo BR-M14-030 |
| 7 | MOD-14 | Chạy LF-M14-02 cho từng quy tắc | Một dòng nhật ký cho mỗi lần thao tác huỷ và quy tắc: huỷ phòng A rồi huỷ phòng B cùng ngày là hai thông báo |

Luồng LF-M14-06: Xử lý EV-12 (hoá đơn được phát hành).

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | MOD-09 | Ghi EV-12 vào `EventOutbox` trong cùng giao dịch làm hoá đơn sang Issued (XF-14 bước 4) | EV-12 mang mã hoá đơn, số hoá đơn, tên và email người mua, mã tra cứu `LookupCode`, `CustomerId` (trống được); MOD-09 KHÔNG tự gửi email hoá đơn (XF-14) |
| 2 | MOD-14 | Chạy LF-M14-01 bước 1 đến bước 3 với `TriggerCode` `EV-12` | Theo LF-M14-01 |
| 3 | MOD-14 | Lấy email người mua từ sự kiện làm người nhận duy nhất (BR-M14-038); ghi mã hoá đơn vào `EInvoiceId` của nhật ký và `CustomerId` của sự kiện (nếu có) vào `CustomerId` của nhật ký; ghi `RenderContext` (số hoá đơn, mã tra cứu) để Gửi lại tới địa chỉ khác dựng lại được (BR-M14-054) | Email trống: Skipped `KHONG_CO_DIA_CHI`; `CustomerId` có giá trị mà khách đã ẩn danh hoá (VW-09): Skipped `DA_AN_DANH` |
| 4 | MOD-14 | Chạy LF-M14-02 cho quy tắc kênh Email; `{{InvoiceNumber}}`, `{{BuyerName}}`, `{{LookupCode}}` lấy từ sự kiện | Một dòng nhật ký cho mỗi quy tắc; `ReservationId` để trống vì một hoá đơn có thể gộp nhiều đơn |

Luồng LF-M14-07: Quét tác vụ theo lịch cho một khách sạn (phát EV-17).

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Hệ thống | Bộ lập lịch của nền tảng chạy tác vụ theo chu kỳ `ScanIntervalMinutes` của khách sạn (CF-22, mặc định 15 phút), hoặc người dùng bấm Chạy ngay (M14-F05-RUN_NOW); lấy danh sách khách sạn đang Sử dụng qua VW-07 (BR-M14-060) | Mỗi khách sạn quét độc lập; lỗi ở một khách sạn không dừng khách sạn khác |
| 2 | MOD-14 | Đọc giờ đồng hồ t theo UTC+7; với ba loại mốc theo ngày hệ thống đọc thêm ngày hệ thống D qua VW-01 (BR-M14-061) | Khách sạn chưa có ngày hệ thống, hoặc D nhỏ hơn ngày của đồng hồ (chưa đóng ngày): bỏ `CHECKIN_REMINDER`, `CHECKOUT_REMINDER`, `BIRTHDAY_GREETING` ở bước 3 đến bước 5 và ghi `LastError` cùng `DaySkipSince` vào `NotificationScheduleState` (BR-M14-114); `HOLD_UNTIL` vẫn quét |
| 3 | MOD-14 | Với mỗi loại mốc (`CHECKIN_REMINDER`, `CHECKOUT_REMINDER`, `BIRTHDAY_GREETING`, `HOLD_UNTIL`): chọn quy tắc áp dụng theo BR-M14-025 | Không có quy tắc hoạt động: bỏ loại mốc, không có ứng viên để ghi nhật ký |
| 4 | MOD-14 | Với mỗi quy tắc: kiểm cổng giờ rồi tìm ứng viên theo BR-M14-062, BR-M14-063, BR-M14-064, BR-M14-091 | Ngoài cổng giờ: không có ứng viên ở lần quét này |
| 5 | MOD-14 | Bỏ ứng viên đã có dòng nhật ký cùng khoá nhắc (BR-M14-066); với ứng viên còn lại ghi một EV-17 vào `EventOutbox` mang `RuleId`, loại mốc, `TargetDate`, mã đối tượng, thời điểm (BR-M14-065) | Không ghi gì vào dữ liệu của module khác (BR-M14-071) |
| 6 | MOD-14 | Cập nhật `NotificationScheduleState` của (`HotelId`, `TriggerCode`) (BR-M14-069) | `LastScanAt`, số ứng viên, số EV-17 đã phát, `LastError` |
| 7 | Hệ thống | Cùng lượt chạy, kể cả khi bước 2 bỏ khách sạn: chạy tự thử lại thông báo Failed còn trong tuổi tối đa của chuỗi (LF-M14-14 bước 1 đến bước 3), gửi dòng đệm lô quá 24 giờ như thao tác đơn lẻ (BR-M14-082), gửi các nhóm EV-20 ngoài lô cùng `RequestId` (LF-M14-16 bước 4), rồi che địa chỉ hết hạn lưu theo lô tối đa 1000 dòng (LF-M14-18) ở cuối lượt để không làm trễ quét nhắc; so `LastScanAt` cũ để ghi `LastError` khi quét trễ (BR-M14-103) | Không phụ thuộc ngày hệ thống |

Luồng LF-M14-08: Xử lý EV-17 (mốc nhắc: `CHECKIN_REMINDER`, `CHECKOUT_REMINDER`, `BIRTHDAY_GREETING`, `HOLD_UNTIL`).

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | MOD-14 | Nhận EV-17 do chính MOD-14 phát; `EventId` đã xử lý thì bỏ qua (BR-M14-039) | Không làm gì thêm |
| 2 | MOD-14 | Lấy quy tắc theo `RuleId` trong sự kiện; kiểm quy tắc còn hoạt động và còn nằm trong tập áp dụng theo BR-M14-025 | Không còn: dừng, không ghi nhật ký |
| 3 | MOD-14 | Kiểm lại đối tượng theo mã đối tượng và `TargetDate` của sự kiện qua VW-03, VW-04, VW-09, VW-21 theo BR-M14-067 và BR-M14-098 | Đã đổi (đơn bị huỷ, khách đã trả phòng, khách ẩn danh hoá, hạn giữ phòng đã đổi, đơn đã bỏ tạm giữ (`IsHold` false) hoặc đơn hết phòng-đơn Booked): ghi Skipped `DA_DOI_TRANG_THAI`; đã quá hạn (quá ngày mục tiêu hoặc quá giờ chuẩn trả phòng): ghi Skipped `QUA_HAN` |
| 4 | MOD-14 | Xác định người nhận: người đặt của đơn (BR-M14-030) với hai loại nhắc theo đơn; chính khách với `BIRTHDAY_GREETING`; `HOLD_UNTIL` không có người nhận cá nhân vì kênh là Internal | Theo BR-M14-030 |
| 5 | MOD-14 | Chạy LF-M14-02 cho quy tắc đó | Một dòng nhật ký cho mỗi người nhận; `HOLD_UNTIL` một dòng Internal Sent kèm `RenderedSubject` và `RenderedBody` |
| 6 | Module khác | Có thể nhận cùng EV-17 để làm việc của mình, lọc theo loại mốc (BR-M14-068) | MOD-14 không phụ thuộc bên nhận khác |

Luồng LF-M14-09: Xử lý EV-13 (tồn kho nhỏ hơn 0).

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | MOD-12 | Ghi EV-13 vào `EventOutbox` trong cùng giao dịch ghi dòng kho làm tồn nhỏ hơn 0 (XF-18 bước 4) | EV-13 mang sản phẩm, kho và tồn hiện tại của kho đó (hợp đồng 0.4.46) |
| 2 | MOD-14 | Chạy LF-M14-01 bước 1 đến bước 3 với `TriggerCode` `EV-13` | Không có quy tắc hoạt động: ghi Skipped `KHONG_CO_QUY_TAC`, không tạo cảnh báo ở M14-F06 (BR-M14-077) |
| 3 | MOD-14 | Đọc tên sản phẩm và tên kho qua VW-07 và ngày hệ thống qua VW-01; tính `DedupKey` theo (kho, sản phẩm, ngày hệ thống) (BR-M14-072) | Đã có cảnh báo cùng kho, cùng sản phẩm, cùng ngày hệ thống: dừng, không ghi dòng mới |
| 4 | MOD-14 | Chạy LF-M14-02 với `Channel` Internal | Một dòng Sent kèm `RenderedSubject` và `RenderedBody`; quản lý thấy ở M14-F06 |

Luồng LF-M14-10: Xử lý EV-23 (đóng ngày lỗi).

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | MOD-11 | Ghi EV-23 vào `EventOutbox` khi giao dịch Đóng ngày không hoàn tất (XF-13 bước 5); cổng chặn từ chối không phát EV-23 | EV-23 mang khách sạn (phong bì), ngày lỗi và mã nguyên nhân `GHI_LOI`, `HET_HAN_CHO_KHOA` hoặc `LOI_KHAC` |
| 2 | MOD-14 | Chạy LF-M14-01 bước 1 đến bước 3 với `TriggerCode` `EV-23` | Không có quy tắc hoạt động: ghi Skipped `KHONG_CO_QUY_TAC`, không tạo cảnh báo ở M14-F06 (BR-M14-077) |
| 3 | MOD-14 | Tính `DedupKey` theo (khách sạn, ngày lỗi, mã nguyên nhân) (BR-M14-073, BR-M14-049); dựng `{{ErrorReason}}` từ mã; chạy LF-M14-02 với `Channel` Internal | Mỗi bộ ba một cảnh báo; bộ ba đã có (EV-23 phát lặp với `EventId` khác): dừng, không ghi dòng mới |

Luồng LF-M14-11: Xử lý EV-24 (khách được ẩn danh hoá).

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | MOD-03 | Ghi EV-24 vào `EventOutbox` trong cùng giao dịch ẩn danh hoá (XF-24 bước 4); phong bì mang `HotelId` của khách (DC-10, D75) | EV-24 mang mã khách, thời điểm, người thực hiện |
| 2 | MOD-14 | Nhận EV-24; `EventId` đã xử lý thì bỏ qua | Theo BR-M14-039 |
| 3 | MOD-14 | Tìm mọi dòng `NotificationLog` có `HotelId` bằng `HotelId` của phong bì và `CustomerId` bằng mã khách (khách chỉ có dòng ở khách sạn của mình, INV-37), kể cả dòng EV-12 mang `CustomerId` | Không có dòng: kết thúc |
| 4 | MOD-14 | Với mỗi dòng chưa che: đặt `RecipientAddress` thành `***`, đặt `ErrorMessage` thành "Đã xoá thông tin cá nhân" khi cột này không trống và đặt `IsAddressMasked` true; KHÔNG đổi cột nào khác (BR-M14-056, BR-M14-112) | Dòng đã che thì bỏ qua |
| 5 | MOD-14 | Ghi một dòng `AuditLog` cho mỗi cột đã ghi đè của mỗi dòng: bảng, mã dòng, tên cột (`RecipientAddress`, và `ErrorMessage` khi cột này đã bị ghi đè), giá trị mới (`***` hoặc hằng văn bản), `HotelId`, người thực hiện lấy từ EV-24; KHÔNG ghi giá trị cũ | Nhật ký còn đủ dòng, hai cột không còn địa chỉ hay số điện thoại của khách, có vết đã ghi đè; dòng không mang `CustomerId` không nằm trong phạm vi (BR-M14-056) |

Luồng LF-M14-12: Xử lý EV-18 (khách sạn được tạo, khởi tạo bộ mẫu và quy tắc chung mặc định).

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | MOD-02 | Ghi EV-18 vào `EventOutbox` trong cùng giao dịch tạo khách sạn (XF-01 bước 2) | EV-18 mang mã khách sạn, ngày hệ thống bắt đầu |
| 2 | MOD-14 | Nhận EV-18 (không đồng bộ); `EventId` đã xử lý thì bỏ qua | Theo BR-M14-039 |
| 3 | MOD-14 | Với mỗi dòng của bảng dữ liệu khởi tạo (mục 5, mười bảy dòng): tìm mẫu chung theo `Code`; thiếu thì tạo (BR-M14-019; tìm theo mã trước khi tạo, CR-10) | Mẫu đã có: không sửa |
| 4 | MOD-14 | Với mỗi dòng của bảng dữ liệu khởi tạo: tìm quy tắc chung theo (`TriggerCode`, `Channel`); thiếu thì tạo, trỏ tới mẫu vừa tìm hoặc tạo | Quy tắc đã có: không sửa |
| 5 | MOD-14 | Kết thúc; KHÔNG tạo mẫu, quy tắc hay cấu hình nhà cung cấp riêng cho khách sạn mới | Khách sạn mới dùng bản chung; chưa có nhà cung cấp thì chỉ ghi nhật ký bỏ qua `KHONG_CO_NHA_CUNG_CAP` (BR-M14-007) |

Luồng LF-M14-13: Xử lý lô: sự kiện của từng dòng mang `BatchId` (EV-03, EV-09, EV-20) và EV-26 (lô kết thúc).

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | MOD-06 | Ghi sự kiện của từng dòng lô vào `EventOutbox` kèm `BatchId` (XF-26 bước 4); khi lô sang Hoàn tất, Hoàn tất có lỗi hoặc Dừng do `ERR-DAY` ghi EV-26 (XF-26 bước 7); mỗi lần lô sang trạng thái cuối, kể cả sau Thử lại, là một EV-26 mới (DC-13) | EV-26 mang `BatchId`, loại thao tác, mã đơn, số dòng theo kết quả của lô lúc đó, cộng dồn cả lô (Đã xử lý, Bỏ qua, Lỗi, Chưa xử lý), trạng thái lô (SM-09) |
| 2 | MOD-14 | Nhận sự kiện dòng mang `BatchId`: chạy LF-M14-01 bước 1 đến bước 3; có quy tắc hoạt động thì ghi một dòng `NotificationBatchItem` (`BatchId`, `TriggerCode`, mã đơn, mã phòng-đơn, loại Cancel hoặc NoShow với EV-09, `SourceEventId`) và dừng, chưa gửi thông báo nào (BR-M14-080) | Giao lại cùng `EventId`: không ghi dòng thứ hai (duy nhất theo `SourceEventId`). Không có quy tắc hoạt động: một dòng Skipped `KHONG_CO_QUY_TAC` cho cả lô và `TriggerCode` (BR-M14-049) |
| 3 | MOD-14 | Nhận EV-26: `EventId` đã xử lý thì bỏ qua; EV-26 không mang mã đơn thì bỏ qua; tìm các dòng `NotificationBatchItem` của `BatchId` | Không có dòng đệm (lô của loại thao tác không phát EV-03, EV-09 hay EV-20, hoặc không có quy tắc hoạt động) hoặc EV-26 không mang mã đơn (lô khách, lô phòng, lô ở phạm vi khách sạn): kết thúc, không ghi nhật ký (BR-M14-080) |
| 4 | MOD-14 | So tổng số dòng đệm của `BatchId` (kể cả dòng đã được EV-26 trước đánh dấu `ConsumedByEventId`) với số dòng "Đã xử lý" của EV-26, vốn cộng dồn cả lô (BR-M14-082) | Thiếu: chưa đánh dấu `EventId` đã xử lý, EV-26 được giao lại sau mỗi `BatchWaitMinutes` phút (CF-22); hết `BatchWaitRetryCount` lần giao lại (CF-22) mà vẫn thiếu thì xử lý với những dòng đang có; hai tham số này tách khỏi `RetryCount` nên `RetryCount` 0 không đổi việc chờ gộp lô |
| 5 | MOD-14 | Nhóm các dòng đệm CHƯA đánh dấu `ConsumedByEventId` theo mã đơn và `TriggerCode`; với `EV-09` và `EV-20`: mỗi đơn một thông báo cho người đặt theo BR-M14-030, liệt kê mọi phòng-đơn của đơn trong lô, kể cả khi số phòng-đơn nhỏ hơn `GroupThreshold` (BR-M14-081); `DedupKey` theo BR-M14-049 | Người đặt không xác định được: Skipped `KHONG_CO_NGUOI_NHAN`; không còn dòng chưa đánh dấu (EV-26 phát lại sau Thử lại mà không có dòng nào chạy thêm thành công): kết thúc, không ghi nhật ký |
| 6 | MOD-14 | Với `EV-03`: n là số phòng-đơn của đơn trong các dòng đệm chưa đánh dấu `ConsumedByEventId` mà EV-26 này gộp (BR-M14-081); n không nhỏ hơn `GroupThreshold` (CF-13): một thông báo cho người đặt, `{{RoomCode}}` liệt kê phòng theo BR-M14-081; n nhỏ hơn `GroupThreshold`: mỗi khách của mỗi phòng-đơn (đọc qua VW-21 theo mã phòng-đơn) một thông báo như thao tác đơn lẻ (LF-M14-04 bước 4) | Danh sách khách trống: Skipped `KHONG_CO_NGUOI_NHAN` |
| 7 | MOD-14 | Chạy LF-M14-02 cho từng (quy tắc, người nhận); ghi `BatchId` vào dòng nhật ký | Mỗi cặp một dòng nhật ký |
| 8 | MOD-14 | Đánh dấu `ConsumedByEventId` bằng `EventId` của EV-26 cho các dòng đệm vừa gộp (xoá thật sau 7 ngày, BR-M14-080); đánh dấu `EventId` của EV-26 đã xử lý | Lỗi hệ thống ở bước 5 đến bước 7: không đánh dấu dòng đệm, không đánh dấu EV-26, EV-26 giao lại và `DedupKey` chặn gửi trùng (BR-M14-049) |

Luồng LF-M14-14: Tự thử lại thông báo Failed, Gửi lại bằng tay và ghi thư trả lại.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Hệ thống | Mỗi lượt chạy của bộ lập lịch (BR-M14-060) chọn các dòng `NotificationLog` có `Status` Failed, `Channel` Email hoặc SMS (kênh Internal không tự thử lại, BR-M14-104), `IsManualResend` false, `AttemptNo` nhỏ hơn 1 cộng `RetryCount` (CF-22), `IsAddressMasked` false, chưa có dòng nào mang `PreviousLogId` bằng `Id` của dòng, `CreatedDate` cộng `RetryIntervalMinutes` (CF-22) không lớn hơn thời điểm hiện tại, và chuỗi còn trong tuổi tối đa: thời điểm hiện tại không quá `RetryWindowHours` giờ (CF-22) sau `CreatedDate` của dòng gửi đầu của chuỗi, tìm bằng `DedupKey` gốc bỏ hậu tố `#A<AttemptNo>` (BR-M14-084) | Không có dòng: kết thúc; dòng quá tuổi coi là đã hết thử lại, không chọn lại và không ghi dòng mới, nên nâng `RetryCount` không gửi lại hàng loạt thông báo cũ |
| 2 | MOD-14 | Với mỗi dòng: kiểm lại mẫu, ẩn danh hoá, đối tượng còn hợp lệ (BR-M14-098), đồng ý của nhóm nhắc và tiếp thị (đọc lại `CustomerChannelConsent`, không dùng cờ `ConsentGivenAtCheckIn` của EV-03, BR-M14-113), địa chỉ, nhà cung cấp như LF-M14-02 bước 2 đến bước 5, giữ khoá xử lý theo dòng nguồn (BR-M14-101); dựng lại nội dung từ mẫu hiện hành, dữ liệu đọc lại và `RenderContext` (BR-M14-050) | Không còn đủ điều kiện: ghi một dòng Skipped (lý do của kiểm tra không đạt, kể cả `DA_DOI_TRANG_THAI` và `QUA_HAN`) mang `PreviousLogId`, chuỗi kết thúc |
| 3 | MOD-14 | Gọi bộ chuyển đổi với `MessageKey` là băm của `DedupKey` gốc (BR-M14-087); ghi dòng mới theo BR-M14-102 có `AttemptNo` cộng 1, `PreviousLogId` là `Id` của dòng Failed, `DedupKey` gốc kèm hậu tố `#A` và `AttemptNo` | Thành công: Sent, chuỗi kết thúc; lỗi: Failed, dòng đó được chọn lại ở lượt sau cho tới khi `AttemptNo` không nhỏ hơn 1 cộng `RetryCount` hoặc chuỗi quá tuổi |
| 4 | Người dùng | Ở nhật ký (M14-F04) mở một dòng đủ điều kiện (BR-M14-085): dòng Failed Email hoặc SMS đã hết lần tự thử lại (`AttemptNo` không nhỏ hơn 1 cộng `RetryCount`) hoặc quá tuổi tối đa của chuỗi, dòng Failed của lần gửi lại bằng tay, hoặc dòng Bounced chưa có dòng nối tiếp; bấm Gửi lại (M14-F04-RESEND) hoặc Gửi lại tới địa chỉ khác (M14-F04-RESEND_OTHER, nhập địa chỉ mới và lý do bắt buộc); riêng nút thứ hai còn mở cho dòng Skipped nhóm giao dịch lý do `KHONG_CO_DIA_CHI`, `KHONG_CO_NHA_CUNG_CAP`, `KHONG_CO_BO_CHUYEN_DOI`, `MAU_KHONG_HOAT_DONG` và dòng Sent của `EV-01`, `EV-09`, `EV-12`, `EV-20` (khách báo chưa nhận) | Nút khoá khi `IsAddressMasked` true, kênh Internal, hoặc đã có dòng nối tiếp (BR-M14-085) |
| 5 | MOD-14 | Giữ khoá xử lý theo dòng nguồn (BR-M14-101); kiểm như bước 2 (địa chỉ mới chuẩn hoá và kiểm dạng theo BR-M14-100); đủ điều kiện thì gọi bộ chuyển đổi với `MessageKey` mới (băm của `DedupKey` có hậu tố), ghi dòng mới theo BR-M14-102 với `IsManualResend` true, `AttemptNo` cộng 1, `PreviousLogId`; core ghi nhật ký thao tác kèm người thực hiện (BR-M14-003) | Kiểm không đạt: KHÔNG ghi dòng nào, hiện lý do cho người dùng (khác lần tự thử lại ở bước 2 vốn ghi Skipped); gọi lỗi: dòng Failed, KHÔNG tự thử lại |
| 6 | Nhà cung cấp | Báo thư trả lại cho một `ProviderMessageId` qua bộ chuyển đổi, kèm cấu hình đã xác thực của lời gọi (`NotificationProviderConfig.Id`, BR-M14-086) | MOD-14 tìm dòng Sent có `HotelId` của cấu hình đó, `ProviderCode` và `ProviderMessageId` đó (không tìm riêng theo `ProviderMessageId` vì mã chỉ duy nhất trong một tài khoản nhà cung cấp); không thấy: bỏ qua, ghi lỗi hệ thống |
| 7 | MOD-14 | Ghi dòng mới `Status` Bounced, `ReasonCode` `THU_TRA_LAI`, `PreviousLogId` là `Id` của dòng Sent, `ErrorMessage` là nguyên văn thông điệp của nhà cung cấp (BR-M14-112), trừ khi dòng Sent đã che (`IsAddressMasked` true) thì dòng Bounced mang `IsAddressMasked` true và `ErrorMessage` là "Đã xoá thông tin cá nhân" (BR-M14-086); dòng Sent không đổi | Đã có dòng Bounced cho dòng Sent: không ghi thêm |

Luồng LF-M14-15: Xử lý EV-14 (ca được đóng, cảnh báo chênh lệch).

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | MOD-10 | Ghi EV-14 vào `EventOutbox` trong cùng giao dịch đóng ca (XF-12 bước 5) | EV-14 mang mã ca, người dùng, số liệu thu chi, chênh lệch, cùng `FirstCountedCash` và `RecountCount` (MOD-14 chưa dùng hai trường này [CẦN XÁC NHẬN: OQ-M14-033]) |
| 2 | MOD-14 | Nhận EV-14; `EventId` đã xử lý thì bỏ qua; chênh lệch bằng 0 thì kết thúc | Chênh lệch bằng 0: không có gì để cảnh báo, KHÔNG ghi dòng nhật ký (BR-M14-092) |
| 3 | MOD-14 | Chạy LF-M14-01 bước 1 đến bước 3 với `TriggerCode` `EV-14` | Không có quy tắc hoạt động: ghi Skipped `KHONG_CO_QUY_TAC`, không tạo cảnh báo ở M14-F06 (BR-M14-077) |
| 4 | MOD-14 | Tính `DedupKey` theo `EventId` (BR-M14-049); chạy LF-M14-02 với `Channel` Internal | Mỗi lần đóng ca có chênh lệch một cảnh báo riêng |

Luồng LF-M14-16: Xử lý EV-20 (đơn được sửa).

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | MOD-06 | Ghi EV-20 vào `EventOutbox` trong cùng giao dịch sửa đơn (XF-21 bước 5), một sự kiện cho một phòng-đơn bị ảnh hưởng; các EV-20 của cùng một lệnh sửa mang cùng `RequestId`; mang `BatchId` khi sửa chạy trong lô | EV-20 mang mã đơn, mã phòng-đơn, loại sửa, khoảng ngày cũ và mới, `RequestId`, `BatchId` |
| 2 | MOD-14 | Chạy LF-M14-01 bước 1 đến bước 3 với `TriggerCode` `EV-20` | Quy tắc chung mặc định không hoạt động: khách sạn chưa bật thì ghi Skipped `KHONG_CO_QUY_TAC`, một dòng cho mỗi lệnh sửa hoặc mỗi lô (BR-M14-049) |
| 3 | MOD-14 | Ghi một dòng `NotificationBatchItem` cho sự kiện (cột `RequestId`, và cột `BatchId` khi sự kiện mang `BatchId`) rồi dừng; sự kiện mang `BatchId` chờ EV-26 (LF-M14-13) | Giao lại cùng `EventId`: không ghi dòng thứ hai (duy nhất theo `SourceEventId`) |
| 4 | Hệ thống | Lượt chạy kế tiếp của bộ lập lịch (BR-M14-060): với mỗi nhóm dòng đệm không có `BatchId` cùng `RequestId`: đọc VW-03 theo các mã phòng-đơn của nhóm và VW-04 theo mã đơn | Không đọc được: Failed `KHONG_DOC_DUOC_DU_LIEU` |
| 5 | MOD-14 | Xác định người nhận là người đặt theo BR-M14-030; tính `DedupKey` theo mã đơn và `RequestId` (BR-M14-049): mọi EV-20 của một lệnh sửa chung một khoá | `DedupKey` đã có (EV-20 tới muộn của cùng lệnh sửa, hoặc giao lại): dừng, không ghi dòng nhật ký, xoá dòng đệm |
| 6 | MOD-14 | Chạy LF-M14-02 cho từng quy tắc; `{{RoomTypeName}}`, `{{CheckInDate}}`, `{{CheckOutDate}}` lấy theo các phòng-đơn bị ảnh hưởng của nhóm (BR-M14-079); xoá dòng đệm của nhóm | Một dòng nhật ký cho mỗi lệnh sửa và quy tắc |

Luồng LF-M14-17: Xử lý EV-30 (khách được gộp).

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | MOD-03 | Ghi EV-30 vào `EventOutbox` trong cùng giao dịch gộp khách (XF-29 bước 4); phong bì mang `HotelId` của khách, cũng là khách sạn của cả hai hồ sơ (DC-10, D75) | EV-30 mang mã khách giữ, mã khách bị gộp, thời điểm, người thực hiện |
| 2 | MOD-14 | Nhận EV-30; `EventId` đã xử lý thì bỏ qua | Theo BR-M14-039 |
| 3 | MOD-14 | Tìm mọi dòng `NotificationLog` có `HotelId` bằng `HotelId` của phong bì và `CustomerId` bằng mã khách bị gộp | Không có dòng: kết thúc |
| 4 | MOD-14 | Đặt `CustomerId` của mỗi dòng thành mã khách giữ; KHÔNG đổi `RecipientAddress`, `DedupKey` hay cột khác (BR-M14-089) | Dòng đã trỏ khách giữ thì bỏ qua |
| 5 | MOD-14 | Ghi một dòng `AuditLog` cho mỗi dòng đã đổi: bảng, mã dòng, cột `CustomerId`, giá trị cũ và mới (mã khách, không phải dữ liệu cá nhân), `HotelId` của dòng, người thực hiện lấy từ EV-30 | Xử lý lặp lại được |

Luồng LF-M14-18: Che địa chỉ nhận hết hạn lưu (CF-26).

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Hệ thống | Cuối mỗi lượt chạy của bộ lập lịch (BR-M14-060), sau quét nhắc, tự thử lại và gửi dòng đệm: với mỗi khách sạn lấy `AddressRetentionDays` đã lưu (dòng cũ để trống đọc là 3650, CF-26); chọn tối đa 1000 dòng `NotificationLog` có `IsAddressMasked` false, `RecipientAddress` không trống và `CreatedDate` cũ hơn số ngày đó, `CreatedDate` cũ nhất trước (BR-M14-090) | Không có dòng: kết thúc; còn dòng thì lượt chạy kế tiếp che tiếp |
| 2 | MOD-14 | Ghi đè từng dòng như LF-M14-11 bước 4 và bước 5 (cả `RecipientAddress` lẫn `ErrorMessage`); người thực hiện của `AuditLog` là hệ thống | Dòng đã che thì bỏ qua |

Luồng LF-M14-19: Xử lý EV-10 (ngày được đóng, báo cảnh báo của lần đóng).

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | MOD-11 | Ghi EV-10 vào `EventOutbox` trong cùng giao dịch Đóng ngày hoàn tất (XF-13 bước 6); EV-10 mang mã `NightAuditLog`, ngày vừa đóng, `WarningCount` và `HighWarningCount`; người đóng ngày và thời điểm đóng ở phong bì (DC-10) | Mở lại ngày phát EV-11, không phát EV-10; lần Đóng ngày lỗi hoặc bị cổng chặn từ chối không phát EV-10 |
| 2 | MOD-14 | Nhận EV-10 (không đồng bộ); `EventId` đã xử lý thì bỏ qua | Theo BR-M14-039 |
| 3 | MOD-14 | Đọc `WarningCount` và `HighWarningCount` của sự kiện | `WarningCount` bằng 0: không có gì để cảnh báo, KHÔNG ghi dòng nhật ký kể cả khi thiếu quy tắc (BR-M14-093) |
| 4 | MOD-14 | `WarningCount` lớn hơn 0: chạy LF-M14-01 bước 1 đến bước 3 với `TriggerCode` `EV-10` | Không có quy tắc hoạt động: ghi Skipped `KHONG_CO_QUY_TAC`, không tạo cảnh báo ở M14-F06 (BR-M14-077) |
| 5 | MOD-14 | Dựng nội dung từ `{{BusinessDate}}`, `{{WarningCount}}`, `{{HighWarningCount}}`, `{{CloseUserId}}`; tính `DedupKey` theo `EventId` (BR-M14-049); chạy LF-M14-02 với `Channel` Internal; `HighWarningCount` lớn hơn 0 thì ghi `IsHighAlert` true (BR-M14-094) | Một dòng Sent; quản lý thấy ở M14-F06; mỗi lần Đóng ngày có cảnh báo một cảnh báo riêng |

Luồng LF-M14-20: Xử lý EV-32 (đơn kênh bán vào danh sách Cần xử lý, cảnh báo khi hết phòng).

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | MOD-16 | Ghi EV-32 vào `EventOutbox` trong cùng giao dịch đưa một đơn kênh vào danh sách Cần xử lý (XF-36 bước 1), mọi mã lý do; EV-32 mang `ChannelOrderCode`, `OrderVersion`, mã lý do, ngày nhận, số phòng; với `HET_PHONG` thêm `RoomTypeId` thiếu, ngày đầu tiên thiếu và số phòng thiếu | Phong bì mang `HotelId` (DC-10); EV-32 vẫn phát khi MOD-14 chưa có quy tắc |
| 2 | MOD-14 | Nhận EV-32 (không đồng bộ); `EventId` đã xử lý thì bỏ qua | Theo BR-M14-039 |
| 3 | MOD-14 | Đọc mã lý do của sự kiện | Khác `HET_PHONG`: không có gì để cảnh báo, KHÔNG ghi dòng nhật ký kể cả khi thiếu quy tắc (BR-M14-095) |
| 4 | MOD-14 | Mã lý do `HET_PHONG`: chạy LF-M14-01 bước 1 đến bước 3 với `TriggerCode` `EV-32` | Không có quy tắc hoạt động: ghi Skipped `KHONG_CO_QUY_TAC`, không tạo cảnh báo ở M14-F06 (BR-M14-077) |
| 5 | MOD-14 | Đọc tên loại phòng của `RoomTypeId` qua VW-07 (đối chiếu `HotelId` của phong bì) và ngày hệ thống qua VW-01; tính `DedupKey` theo (loại phòng, ngày đầu tiên thiếu, ngày hệ thống) (BR-M14-096) | Không đọc được hoặc loại phòng thuộc khách sạn khác: Failed `KHONG_DOC_DUOC_DU_LIEU` (BR-M14-095); đã có cảnh báo cùng khoá: dừng, không ghi dòng mới |
| 6 | MOD-14 | Chạy LF-M14-02 với `Channel` Internal | Một dòng Sent kèm `RenderedSubject` và `RenderedBody`; quản lý thấy ở M14-F06 |

