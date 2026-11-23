---
id: PLAN-MOD-14
type: plan
module: MOD-14
title: Kế hoạch code MOD-14 Thông báo tự động
version: 0.1
status: draft
srs_version: 0.16
contract: SRS-FLOWS@0.4.47
updated: 2026-11-20
---
# Kế hoạch code MOD-14 Thông báo tự động

Giả định công nghệ (người dùng đồng ý, ghi để người đọc không hiểu thành yêu cầu của SRS): backend .NET 10 theo kiến trúc modular monolith, mỗi MOD là một module có ranh giới dữ liệu và giao diện công bố qua khung nhìn VW, lệnh CMD, sự kiện EV, cổng GATE; giao diện Angular 21 trở lên; cơ sở dữ liệu quan hệ có giao dịch và khoá mức dòng; một cơ sở dữ liệu cho một công ty nhiều khách sạn, mọi truy vấn kèm `HotelId`; đăng nhập, phân quyền theo mã hành động và nhật ký `AuditLog` do core của người dùng cung cấp qua một giao diện (adapter), chưa gắn cách core thực hiện. Mọi tên điểm vào API ở mục 3 là đề xuất. Nhà cung cấp email và SMS chưa được chọn (OQ-M14-015, OQ-M14-045): kế hoạch chỉ định nghĩa giao diện bộ chuyển đổi theo EP-03, không gắn một nhà cung cấp.

## 1. Tóm tắt

| Mục | Nội dung |
|---|---|
| Tầng và đợt | Tầng 3 (Vệ tinh), đợt xây dựng 5 theo `00_danh-sach-module.md` (cùng MOD-09, trước MOD-15); phạm vi dữ liệu `mixed` |
| Phụ thuộc xuống | MOD-02 (VW-07 khách sạn, phòng, kho, giờ chuẩn, CF-12), MOD-03 (VW-09 khách và đồng ý nhận thông báo kèm `HotelId`), MOD-06 (VW-03, VW-04, VW-21), MOD-11 (VW-01). Nhận sự kiện từ MOD-06 (EV-01, EV-03, EV-09, EV-20, EV-26), MOD-09 (EV-12), MOD-10 (EV-14), MOD-12 (EV-13), MOD-11 (EV-10, EV-23), MOD-16 (EV-32, giai đoạn 2), MOD-02 (EV-18), MOD-03 (EV-24, EV-30) bằng bên nhận sự kiện, không khai phụ thuộc (CR-06) |
| Module phụ thuộc vào module này | Chưa có module đọc ở giai đoạn 1: VW-17 chờ báo cáo thêm sau qua EP-06; module khác có thể nhận EV-17 do bộ hẹn giờ phát (EP-13) |
| Số liệu | 6 chức năng (M14-F01 đến M14-F06), 115 BR, 182 AC, 53 OQ trong đó 33 mở; 25 mã hành động; 8 bảng do MOD-14 làm chủ; 17 mẫu và 17 quy tắc chung khởi tạo |
| Mức rủi ro | Cao. Lý do: nhận 15 loại sự kiện không đồng bộ với chống gửi trùng nhiều lớp (`DedupKey`, khoá xử lý, gộp lô), gọi hệ thống ngoài chưa có nhà cung cấp cụ thể, bộ lập lịch quét theo ngày hệ thống và giờ UTC+7, 33 điểm mở, 182 AC |
| Không làm | Không đẩy thông báo ứng dụng di động, chatbot, Zalo; không quản lý đồng ý (MOD-03); không lập hay phát hành hoá đơn (MOD-09); không nút gửi thử; không gửi email hay SMS cho quản lý, cảnh báo vận hành chỉ hiện trong ứng dụng; không đa ngôn ngữ (OQ-M14-012); không xuất file hay in |

## 2. Mô hình dữ liệu cần cài

`NotificationTemplate` và `NotificationRule` có `HotelId` trống được (bản dùng chung); sáu bảng còn lại có `HotelId` bắt buộc và bất biến. Mã bản ghi của khách sạn khác với khách sạn đang chọn coi như không tìm thấy (INV-05). `EventInbox`, `EventOutbox`, `CommandRequest`, `BatchOperation` là hạ tầng của nền tảng, không thuộc MOD-14.

| Bảng | Cột chính và ràng buộc | Khoá duy nhất hoặc chỉ mục bắt buộc | Nguồn mã | Ghi chú cài đặt |
|---|---|---|---|---|
| `NotificationTemplate` | `Id`, `HotelId` (trống là chung), `Code` (tối đa 50), `Name` (tối đa 200), `TriggerCode`, `Channel` (0 Email, 1 SMS, 2 Internal; không đổi sau khi tạo), `Subject` (tối đa 200, bắt buộc với Email), `BodyTemplate` (văn bản thuần, biến dạng hai ngoặc nhọn), `IsActive` (mặc định true), `RowVersion`, audit AUD4 | Duy nhất (`HotelId`, `Code`) trong đó mẫu chung là một phạm vi | `05_du-lieu.md`; BR-M14-008 đến BR-M14-015, BR-M14-106 | Xoá thật chỉ khi không hoạt động và chưa được tham chiếu (BR-M14-015). `RowVersion` để hai người sửa không ghi đè nhau (BR-M14-106); cột nội bộ không công bố |
| `NotificationRule` | `Id`, `HotelId` (trống là chung), `TriggerCode` (14 giá trị), `Channel` (có thể trống với dòng đăng ký loại mốc của module khác), `TemplateId` (bắt buộc với 14 loại của MOD-14), `LeadOffset`, `SendAtTime` (HH:mm UTC+7), `IsActive`, audit AUD4 | Duy nhất (`HotelId`, `TriggerCode`, `Channel`) kể cả khi `Channel` trống; quy tắc chung là một phạm vi | `05_du-lieu.md`; BR-M14-020 đến BR-M14-028, BR-M14-068 | Quy tắc riêng chỉ trỏ mẫu chung hoặc mẫu của chính khách sạn (INV-16). Thiếu quy tắc thì không gửi, ghi nhật ký bỏ qua `KHONG_CO_QUY_TAC` |
| `NotificationProviderConfig` | `Id`, `HotelId`, `Channel`, `ProviderCode` (tối đa 50, tự do), `ApiEndpoint` (tối đa 500), `ApiUsername`, `ApiSecret` (tối đa 500, nguyên văn), `SenderName` (tối đa 100), `FromAddress`, `ExtraSettings`, `IsActive`, audit AUD4 | Tối đa một dòng `IsActive` true cho mỗi (`HotelId`, `Channel`) | `05_du-lieu.md`; BR-M14-040 đến BR-M14-045, BR-M14-107, BR-M14-111 | D90: khoá nhà cung cấp lưu và hiện nguyên văn, không mã hoá, không công bố qua khung nhìn; xoá chỉ khi không hoạt động |
| `NotificationLog` | `Id`, `HotelId`, `TriggerCode`, `Channel`, `Status` (0 Pending không ghi, 1 Sent, 2 Failed, 3 Skipped, 4 Bounced), `ReasonCode` (15 giá trị chuỗi), `TemplateId`, `ReservationId`, `ReservationRoomId`, `EInvoiceId`, `CustomerId` (cùng `HotelId`), `RecipientAddress` (tối đa 200), `ErrorMessage`, `DedupKey` (tối đa 300), `BatchId`, `AttemptNo`, `PreviousLogId`, `IsManualResend`, `RenderContext`, `IsHighAlert`, `ProviderMessageId`, `SentDate`, `CreatedDate` | Duy nhất (`DedupKey`) toàn bảng; chỉ mục (`HotelId`, `CreatedDate`) cho nhật ký mặc định 7 ngày; chỉ mục (`HotelId`, `CustomerId`) cho EV-24 và EV-30; chỉ mục (`HotelId`, `ReservationId`) | `05_du-lieu.md`; BR-M14-049, BR-M14-052, BR-M14-054, BR-M14-055, BR-M14-058, BR-M14-094 | Chỉ ghi thêm (INV-01); ba ngoại lệ có `AuditLog`: ghi đè `RecipientAddress` và `ErrorMessage` khi EV-24, khi hết hạn lưu CF-26, và đổi `CustomerId` khi EV-30. Không có `CreatedUser`, chỉ `CreatedDate` (OQ-M14-011). Cột công bố qua VW-17 ở BR-M14-058; cột còn lại nội bộ |
| `NotificationScheduleState` | `Id`, `HotelId`, `TriggerCode` (bốn loại mốc), mốc quét gần nhất, `DaySkipSince` | Duy nhất (`HotelId`, `TriggerCode`) | `05_du-lieu.md`; BR-M14-069, BR-M14-114 | Không phải nhật ký, không audit, ghi đè được; tạo ở lần quét đầu |
| `NotificationHotelSetting` | `Id`, `HotelId`, `GroupThreshold` (mặc định 5), `RetryCount` (3), `RetryIntervalMinutes` (15), `RetryWindowHours` (24), `BatchWaitRetryCount` (5), `BatchWaitMinutes` (2), `ProviderTimeoutSeconds` (30), `ScanIntervalMinutes` (15), `AddressRetentionDays` (3650, tối thiểu 90), `SendChannelOrderNotices` (false), audit AUD4 | Duy nhất (`HotelId`) | `05_du-lieu.md`; BR-M14-083, BR-M14-090; CF-13, CF-22, CF-26 | Thiếu dòng thì dùng mặc định (CR-07); khoảng giá trị ba cột CF-22 mới theo hợp đồng 0.4.41 |
| `NotificationBatchItem` | `Id`, `HotelId`, `ReservationId`, `ReservationRoomId`, `BatchId` hoặc `RequestId`, `TriggerCode`, loại Cancel hoặc NoShow, `SourceEventId`, `ConsumedByEventId`, `CreatedDate` | Duy nhất (`SourceEventId`) | `05_du-lieu.md`; BR-M14-079 đến BR-M14-082 | Vùng đệm gộp lô, không phải nhật ký; dòng đã gộp đánh dấu rồi xoá thật sau 7 ngày (OQ-M14-048 mở); dòng nhóm `RequestId` xoá thật sau khi gửi |
| `NotificationAlertSeen` | `Id`, `HotelId`, `UserId`, `LastSeenAt` | Duy nhất (`HotelId`, `UserId`) | `05_du-lieu.md`; BR-M14-104 | Mốc huy hiệu cảnh báo mới theo người dùng; ghi đè được; không đổi dòng cảnh báo |

### 2.1 Dữ liệu khởi tạo (seed)

Tạo khi MOD-14 nhận EV-18 lần đầu của một khách sạn (BR-M14-019, LF-M14-12): tìm theo mã trước khi tạo để lặp lại không trùng (CR-10). Mọi mẫu có `HotelId` trống và `IsActive` true; mỗi mẫu có đúng một quy tắc chung cùng `TriggerCode` và `Channel`, `HotelId` trống. Nội dung mẫu do người viết SRS soạn, khách sạn sửa được (OQ-M14-010).

| Hạng mục | Nội dung | Khi nào nạp | Nguồn mã | Ghi chú cài đặt |
|---|---|---|---|---|
| Mười một mẫu và quy tắc hoạt động | `TPL_BOOKING_CONFIRMED_EMAIL` (`EV-01`), `TPL_CHECKIN_REMINDER_EMAIL` (`CHECKIN_REMINDER`, `LeadOffset` 1 ngày, `SendAtTime` 09:00), `TPL_WELCOME_CHECKIN_EMAIL` (`EV-03`), `TPL_INVOICE_ISSUED_EMAIL` (`EV-12`), `TPL_RESERVATION_CANCELLED_EMAIL` (`EV-09`), `TPL_STOCK_NEGATIVE_ALERT_INTERNAL` (`EV-13`), `TPL_NIGHT_AUDIT_FAILED_ALERT_INTERNAL` (`EV-23`), `TPL_SHIFT_DIFFERENCE_ALERT_INTERNAL` (`EV-14`), `TPL_HOLD_UNTIL_ALERT_INTERNAL` (`HOLD_UNTIL`, `LeadOffset` 60 phút), `TPL_NIGHT_AUDIT_WARNING_ALERT_INTERNAL` (`EV-10`), `TPL_CHANNEL_NO_ROOM_ALERT_INTERNAL` (`EV-32`) | Khi nhận EV-18 | `05_du-lieu.md` bảng Dữ liệu khởi tạo; BR-M14-019, BR-M14-110 | Đếm các hàng không hoạt động cộng hoạt động phải đủ 17 mẫu và 17 quy tắc |
| Sáu mẫu và quy tắc tạo sẵn nhưng không hoạt động | `TPL_WELCOME_CHECKIN_SMS` (`EV-03`), `TPL_CHECKOUT_REMINDER_SMS` (`CHECKOUT_REMINDER`, 60 phút), `TPL_BIRTHDAY_GREETING_EMAIL` (`BIRTHDAY_GREETING`, 0 ngày, 09:00), `TPL_RESERVATION_CHANGED_EMAIL` (`EV-20`), `TPL_BOOKING_CONFIRMED_SMS` (`EV-01`), `TPL_RESERVATION_CANCELLED_SMS` (`EV-09`) | Khi nhận EV-18 | như trên; D93; OQ-M14-036, OQ-M14-050 | Mọi quy tắc SMS tạo sẵn đều không hoạt động; năm mẫu nhóm nhắc và tiếp thị có biến `{{OptOutText}}`; mẫu xác nhận đặt phòng Email có `{{BookingTerms}}` |
| `NotificationHotelSetting` | Không seed; thiếu dòng thì đọc mặc định | - | BR-M14-083 | Dòng chỉ tạo khi lưu tham số |
| Cấu hình nhà cung cấp | Không seed; thiếu thì không gửi và ghi `KHONG_CO_NHA_CUNG_CAP` | - | CF-03; XF-01 bước 9 | Không bắt buộc ở bước khởi tạo khách sạn |

## 3. Lệnh ghi và giao diện lập trình (đề xuất)

Điểm vào HTTP chỉ phục vụ giao diện quản trị; luồng chính của module là bộ nhận sự kiện (mục 4.2), bộ lập lịch (F05) và hàng đợi gửi (F04) chạy nền, không có điểm vào HTTP. Mọi lệnh ghi do người dùng bấm mang `RequestId` (DC-08) và nhật ký thao tác của core (BR-M14-003). Mã lỗi: `ERR-STATE` cho xung đột so sánh-rồi-ghi (kể cả `RowVersion` của mẫu, BR-M14-106), `ERR-DUP` khi bộ ba duy nhất đã có, `ERR-BUSY` khi chờ khoá ngày hệ thống quá hạn. Module không ghi sổ tiền, không dùng khoá giao dịch TX riêng của hợp đồng; việc chống gửi trùng dùng khoá ứng dụng theo (`HotelId`, khoá nguồn) (BR-M14-101).

| Điểm vào đề xuất | Mã lệnh hoặc chức năng | Đầu vào chính | Mã lỗi | Khoá giao dịch TX | Ghi chú |
|---|---|---|---|---|---|
| GET `/api/hotels/{hotelId}/notification-templates` | `M14-F01-VIEW` | phạm vi (chung hoặc khách sạn), `triggerCode`, `channel`, trang | - | Chỉ đọc | Mẫu chung của `HotelId` trống hiển thị cho mọi khách sạn |
| POST và PUT `/notification-templates` | `M14-F01-ADD`, `M14-F01-EDIT` | `code`, `name`, `triggerCode`, `channel`, `subject`, `bodyTemplate`, `isActive`, `RowVersion` khi sửa, `RequestId` | `ERR-DUP`, `ERR-STATE` | Giao dịch ngắn | `TriggerCode` và `Channel` không đổi sau khi tạo; sửa hoặc tắt mẫu chung có hộp xác nhận (BR-M14-018) |
| DELETE `/notification-templates/{id}` | `M14-F01-DELETE` | `id` | `ERR-STATE` | Giao dịch ngắn | Chặn khi hoạt động hoặc đã được quy tắc tham chiếu (BR-M14-015) |
| POST `/notification-templates/{id}/preview` | `M14-F01-PREVIEW` | `id`, dữ liệu mẫu | - | Chỉ đọc | Dựng bằng giá trị mẫu, không gửi (BR-M14-016) |
| POST `/notification-templates/{id}/copy-to-hotel` | `M14-F01-COPY_SHARED` | `id` | `ERR-DUP` | Giao dịch ngắn | Tạo bản riêng từ mẫu chung (BR-M14-017) |
| GET, POST, PUT, DELETE `/notification-rules` | `M14-F02-VIEW`, `ADD`, `EDIT`, `DELETE` | `triggerCode`, `channel`, `templateId`, `leadOffset`, `sendAtTime`, `isActive` | `ERR-DUP`, `ERR-STATE` | Giao dịch ngắn | Kênh phải thuộc kênh cho phép của loại (BR-M14-021); xoá chặn khi hoạt động (BR-M14-026) |
| POST `/notification-rules/{id}/copy-to-hotel`; GET `/notification-rules/effective` | `M14-F02-COPY_SHARED`, `M14-F02-VIEW_EFFECTIVE` | `id`; `triggerCode` | `ERR-DUP` | Chỉ đọc hoặc giao dịch ngắn | Quy tắc đang áp dụng cho khách sạn (BR-M14-025, BR-M14-027, BR-M14-028) |
| GET, POST, PUT, DELETE `/notification-provider-configs` | `M14-F03-VIEW`, `ADD`, `EDIT`, `DELETE` | `channel`, `providerCode`, `apiEndpoint`, `apiUsername`, `apiSecret`, `senderName`, `fromAddress`, `extraSettings`, `isActive` | `ERR-DUP`, `ERR-STATE` | Giao dịch ngắn | Tối đa một dòng hoạt động cho mỗi kênh (BR-M14-043); khoá hiện nguyên văn (D90) |
| GET và PUT `/notification-settings` | `M14-F03-VIEW`, `M14-F03-SETTING_EDIT` | các cột `NotificationHotelSetting` | `ERR-INPUT` cho giá trị ngoài khoảng | Giao dịch ngắn | Điều kiện chéo giữa `ScanIntervalMinutes` và nhắc loại phút (BR-M14-103) |
| POST `/notification-provider-configs/{id}/verify` | `M14-F03-VERIFY` | `id` | thông điệp rút gọn (BR-M14-112) | Không ghi nhật ký gửi | Chỉ xác thực kết nối, không gửi thông báo (BR-M14-107) |
| GET `/notification-logs` | `M14-F04-VIEW` | `from`, `to` (bắt buộc, mặc định 7 ngày), `triggerCode`, `channel`, `status`, `reasonCode`, tìm theo mã đặt phòng, trang | - | Chỉ đọc | BR-M14-057, BR-M14-109 |
| POST `/notification-logs/{id}/resend` và `/resend-other` | `M14-F04-RESEND`, `M14-F04-RESEND_OTHER` | `id`, `newAddress` (resend-other), `RequestId` | `ERR-STATE`, `ERR-DUP` | Khoá xử lý ứng dụng theo (`HotelId`, khoá nguồn) | Ghi dòng nhật ký nối tiếp `IsManualResend` (BR-M14-085, BR-M14-102); hai lễ tân bấm gần nhau chỉ một thành công |
| GET `/notification-schedules` và POST `/notification-schedules/run-now` | `M14-F05-VIEW`, `M14-F05-RUN_NOW` | `RequestId` khi chạy ngay | `ERR-BUSY` | Dùng cùng cổng giờ và logic của lần quét theo chu kỳ | Chạy ngay quét cả bốn loại mốc cho khách sạn đã chọn (BR-M14-070) |
| GET `/notification-alerts` và POST `/notification-alerts/mark-seen` | `M14-F06-VIEW`, `M14-F06-MARK_SEEN` | `from`, `to`; không có `id` | - | Giao dịch ngắn khi đánh dấu | Huy hiệu cảnh báo mới theo người dùng (BR-M14-075, BR-M14-104) |

## 4. Khung nhìn, sự kiện, cổng và kiểm Đóng ngày

### 4.1 Khung nhìn

| Mã | Chiều | Nội dung và cột chính | Bên liên quan | Ghi chú |
|---|---|---|---|---|
| VW-17 | Công bố | Nhật ký gửi, cột ở BR-M14-058 (`Id`, `HotelId`, `TriggerCode`, `Channel`, `Status`, `ReasonCode`, `ReservationId` và các cột nhận diện) | Chưa có người đọc ở giai đoạn 1 | Cột công bố theo BR-M14-058; cột còn lại nội bộ |
| VW-01, VW-07 | Đọc | Ngày hệ thống; thông tin khách sạn, phòng, loại phòng, kho (tên kho cho cảnh báo tồn âm), giờ chuẩn nhận và trả phòng, `BookingTerms` (CF-49) | MOD-11, MOD-02 chủ | Dựng biến mẫu |
| VW-03, VW-04, VW-21 | Đọc | Phòng-đơn (trạng thái, ngày nhận, ngày trả, loại phòng, `StdCheckInTime`, `StdCheckOutTime`); đơn (`BookingReference`, người đặt, `IsHold`, `HoldUntil`, `OnlineCode`); khách theo phòng-đơn có giờ riêng, phân trang | MOD-06 chủ | `HOLD_UNTIL` đọc có lọc `IsHold`, `Status` Booked, `HoldUntil` không sau một thời điểm, không đọc mọi đơn (BR-M14-091) |
| VW-09 | Đọc | Khách (kèm `HotelId`), đồng ý nhận thông báo theo kênh kèm `ConsentSource` | MOD-03 chủ | Không xin số giấy tờ (BR-M14-006); khách ở khách sạn khác coi như không có (INV-37) |

### 4.2 Sự kiện

| Mã | Chiều | Payload chính | Đồng bộ | Ghi chú |
|---|---|---|---|---|
| EV-01 | Nhận | Đơn tạo hoặc xác nhận, `IsHold` | Không đồng bộ | `IsHold` true ghi bỏ qua `DON_TAM_GIU`; false gửi thư đặt phòng (BR-M14-035) |
| EV-03 | Nhận | Phòng Check-in, cờ `ConsentGivenAtCheckIn` mỗi khách, `BatchId` tuỳ chọn | Không đồng bộ | Gộp theo ngưỡng CF-13 (BR-M14-036, BR-M14-113) |
| EV-09 | Nhận | Phòng-đơn huỷ hoặc NoShow, `BatchId` tuỳ chọn | Không đồng bộ | Mỗi lần thao tác một thông báo (BR-M14-037) |
| EV-12 | Nhận | Mã hoá đơn, số hoá đơn, tên và email người mua, `LookupCode`, `CustomerId` | Không đồng bộ | Email hoá đơn tới người mua (BR-M14-038) |
| EV-20 | Nhận | Đơn được sửa, một sự kiện cho một phòng-đơn | Không đồng bộ | Gộp theo `RequestId`, mặc định tắt (BR-M14-079) |
| EV-26 | Nhận | Lô kết thúc, số dòng theo kết quả | Không đồng bộ | Gộp thông báo mỗi đơn; mỗi lần Thử lại là một EV-26 mới với số dòng cộng dồn (BR-M14-081, BR-M14-082) |
| EV-13, EV-23, EV-14, EV-10, EV-32 | Nhận | Tồn âm (kho, sản phẩm, tồn); Đóng ngày lỗi (ngày lỗi, mã nguyên nhân); ca đóng chênh lệch; Đóng ngày có `WarningCount`, `HighWarningCount`; đơn kênh Cần xử lý mã `HET_PHONG` | Không đồng bộ | Cảnh báo kênh Internal, chống trùng theo khoá riêng từng loại (BR-M14-072, BR-M14-073, BR-M14-092 đến BR-M14-096) |
| EV-18 | Nhận | Khách sạn được tạo | Không đồng bộ | Khởi tạo mẫu và quy tắc chung còn thiếu (BR-M14-019) |
| EV-24, EV-30 | Nhận | Khách ẩn danh hoá, khách được gộp; phong bì mang `HotelId` của khách | Không đồng bộ | Ghi đè địa chỉ nhận và `ErrorMessage` (`***`, hằng văn bản); đổi `CustomerId` (BR-M14-056, BR-M14-089) |
| EV-17 | Phát và nhận | `RuleId`, `MilestoneType`, mã đối tượng | Không đồng bộ, qua `EventOutbox` | Bộ lập lịch phát rồi tự nhận để gửi nhắc; module khác đăng ký nhận qua EP-13 |

### 4.3 Cổng và kiểm Đóng ngày

MOD-14 không đăng ký cổng nào và không có kiểm Đóng ngày (NA); Đóng ngày chỉ đếm sự kiện chưa giao qua DC-18 (NA-33 của MOD-11). Ba điểm cần lưu ý cho kiểm thử liên module: báo chưa đóng ngày khi ba loại nhắc theo ngày hệ thống bị bỏ cả buổi (BR-M14-114, OQ-M14-046); MOD-14 không chặn luồng nghiệp vụ của module phát (BR-M14-007).

## 5. Màn hình và thành phần giao diện

| Chức năng | Màn hoặc hộp thoại | Thành phần chính | Điều kiện hiện và khoá nút | Ghi chú |
|---|---|---|---|---|
| M14-F01 | Màn Mẫu thông báo; hộp thoại Thêm và Sửa mẫu; hộp thoại Xem trước | Danh sách mẫu chung và mẫu riêng, ô Mã, Tên, Loại, Kênh, Tiêu đề, Nội dung có danh sách biến chèn, công tắc Hoạt động; nút Xem trước, Tạo bản riêng, Xoá | Loại và Kênh khoá khi sửa; Xoá khoá khi mẫu hoạt động hoặc đang được tham chiếu; sửa mẫu chung hiện hộp xác nhận | `RowVersion` để hai người sửa không ghi đè nhau |
| M14-F02 | Màn Quy tắc thông báo | Bảng quy tắc, ô Loại, Kênh, Mẫu, Độ lệch (`LeadOffset`), Giờ gửi, công tắc Hoạt động; khung Quy tắc đang áp dụng; nút Tuỳ biến từ quy tắc chung | Kênh chỉ chọn trong kênh cho phép của loại; Xoá khoá khi hoạt động | Quy tắc riêng đè quy tắc chung (BR-M14-025) |
| M14-F03 | Màn Cấu hình nhà cung cấp và tham số gửi | Bảng cấu hình theo kênh, form với ô Nhà cung cấp, Địa chỉ kết nối, Tên đăng nhập, Khoá (hiện nguyên văn), Tên người gửi; khối Tham số gửi thông báo; nút Kiểm tra kết nối | Một cấu hình hoạt động cho mỗi kênh; xoá khoá khi cấu hình hoạt động | Khoá hiện đầy đủ theo D90 |
| M14-F04 | Màn Nhật ký gửi và hộp thoại chi tiết | Bộ lọc Từ ngày và Đến ngày (bắt buộc, 7 ngày), Loại, Kênh, Trạng thái, Lý do, tìm nhanh; cột Trạng thái, Lý do, Người nhận; nút Gửi lại, Gửi lại tới địa chỉ khác | Gửi lại chỉ hiện khi dòng đủ điều kiện (Failed hoặc Bounced); khoá khi đang xử lý | Phân trang ở máy chủ (DC-14) |
| M14-F05 | Màn Tác vụ theo lịch và nhắc | Bảng trạng thái từng loại mốc (lần quét gần nhất, kết quả), nút Chạy ngay kèm hộp xác nhận | Chạy ngay khoá khi ngoài cổng giờ hoặc đang chạy | Báo chưa đóng ngày (BR-M14-114) |
| M14-F06 | Màn Cảnh báo vận hành nội bộ và huy hiệu | Danh sách cảnh báo kênh Internal, bộ lọc ngày, nút Đánh dấu đã xem, huy hiệu cảnh báo mới trên thanh điều hướng | Chỉ đọc; huy hiệu theo người dùng | Cảnh báo cao cho EV-10 có `HighWarningCount` lớn hơn 0 (BR-M14-094) |

## 6. Danh sách story

Quy ước kích cỡ: S dưới một ngày; M một đến hai ngày; L ba đến năm ngày; XL phải tách. AC của từng chức năng ở `07_nghiem-thu_Fnn.md`; AC chung ở `07_nghiem-thu.md`.

| Mã story | Tiêu đề | Loại | Phụ thuộc | Kích cỡ | Quy tắc và AC liên quan | Ghi chú rủi ro |
|---|---|---|---|---|---|---|
| ST-M14-F01-01 | Tạo bảng `NotificationTemplate` kèm `RowVersion` | dữ liệu | MOD-02 (`Hotel`) | S | BR-M14-001, BR-M14-008, BR-M14-009, BR-M14-106 | `HotelId` trống được; duy nhất theo phạm vi |
| ST-M14-F01-02 | Lệnh thêm, sửa, xoá mẫu; chặn đổi `TriggerCode`, `Channel`; xác nhận khi sửa mẫu chung | lệnh | ST-M14-F01-01 | M | BR-M14-010 đến BR-M14-015, BR-M14-018; AC-M14-011 | - |
| ST-M14-F01-03 | Danh mục biến mẫu và bộ dựng nội dung an toàn | lệnh | ST-M14-F01-01, MOD-02 (VW-07), MOD-06 (VW-04) | L | BR-M14-013, BR-M14-050, BR-M14-099, BR-M14-116 | Bỏ ký tự điều khiển, giá trị thiếu thay chuỗi trống; biến `{{BookingTerms}}` chỉ ở thư xác nhận Email |
| ST-M14-F01-04 | Xem trước mẫu và Tạo bản riêng từ mẫu chung | lệnh | ST-M14-F01-03 | M | BR-M14-016, BR-M14-017 | - |
| ST-M14-F01-05 | Khởi tạo mười bảy mẫu và mười bảy quy tắc chung khi nhận EV-18 | sự kiện | ST-M14-F01-01, ST-M14-F02-01 | L | BR-M14-019, BR-M14-110; OQ-M14-041 | Lặp lại không tạo trùng, tìm theo mã; nội dung mẫu cần soát tiếng Việt |
| ST-M14-F01-06 | Giao diện Mẫu thông báo | giao diện | ST-M14-F01-02, ST-M14-F01-04 | L | BR-M14-008 đến BR-M14-018 | - |
| ST-M14-F01-07 | Kiểm thử F01 (27 AC) | kiểm thử | ST-M14-F01-06 | M | `07_nghiem-thu_F01.md` | - |
| ST-M14-F02-01 | Tạo bảng `NotificationRule` và `NotificationBatchItem` | dữ liệu | MOD-02 (`Hotel`) | M | BR-M14-020, BR-M14-079 đến BR-M14-082 | Duy nhất (`HotelId`, `TriggerCode`, `Channel`) kể cả `Channel` trống |
| ST-M14-F02-02 | Lệnh thêm, sửa, xoá quy tắc và ràng buộc kênh, `LeadOffset`, `SendAtTime` | lệnh | ST-M14-F02-01, ST-M14-F01-01 | M | BR-M14-021 đến BR-M14-024, BR-M14-026, BR-M14-108; AC-M14-022 | OQ-M14-004 về mặc định `SendAtTime` |
| ST-M14-F02-03 | Bộ chọn quy tắc đang áp dụng, Tuỳ biến từ quy tắc chung, VIEW_EFFECTIVE | lệnh | ST-M14-F02-02 | M | BR-M14-025, BR-M14-027, BR-M14-028 | Quy tắc riêng đè quy tắc chung |
| ST-M14-F02-04 | Xác định người nhận và địa chỉ nhận theo nguồn, kiểm đồng ý nhóm nhắc và tiếp thị | lệnh | ST-M14-F02-03, MOD-03 (VW-09) | L | BR-M14-029 đến BR-M14-034, BR-M14-097, BR-M14-100; AC-M14-034, AC-M14-039, AC-M14-121, AC-M14-127 | Nhóm giao dịch không kiểm đồng ý; khách ở khách sạn khác là hồ sơ độc lập (INV-37) |
| ST-M14-F02-05 | Bộ nhận EV-01 (đơn tạm giữ), EV-09, EV-12, EV-20 gộp theo `RequestId` | sự kiện | ST-M14-F02-04, ST-M14-F04-02 | L | BR-M14-035, BR-M14-037 đến BR-M14-039, BR-M14-079, BR-M14-105, BR-M14-115; AC-M14-040 | Đơn kênh bán mặc định bỏ qua `DON_KENH_BAN` (BR-M14-105) |
| ST-M14-F02-06 | Bộ nhận EV-03 với cờ `ConsentGivenAtCheckIn` và gộp theo CF-13 | sự kiện | ST-M14-F02-04 | M | BR-M14-036, BR-M14-113; AC-M14-101, AC-M14-160, AC-M14-161, AC-M14-172, AC-M14-176 | Đơn 5 phòng-đơn trở lên gộp một thông báo; OQ-M14-043 |
| ST-M14-F02-07 | Bộ nhận EV-26 và vùng đệm gộp lô theo đơn | sự kiện | ST-M14-F02-01, ST-M14-F02-05 | L | BR-M14-080 đến BR-M14-082; AC-M14-083, AC-M14-130 | Đơn 100 phòng-đơn; giao lại khi vùng đệm chưa đủ (`BatchWaitRetryCount`, `BatchWaitMinutes`); OQ-M14-048 |
| ST-M14-F02-08 | Giao diện Quy tắc thông báo | giao diện | ST-M14-F02-02, ST-M14-F02-03 | M | BR-M14-020 đến BR-M14-028 | - |
| ST-M14-F02-09 | Kiểm thử F02 (45 AC) | kiểm thử | ST-M14-F02-08 | L | `07_nghiem-thu_F02.md` | Nhiều AC phụ thuộc dữ liệu đồng ý và nhà cung cấp giả lập |
| ST-M14-F03-01 | Tạo bảng `NotificationProviderConfig` và `NotificationHotelSetting` | dữ liệu | MOD-02 (`Hotel`) | S | BR-M14-040, BR-M14-043, BR-M14-083 | Một cấu hình hoạt động cho mỗi (`HotelId`, `Channel`) |
| ST-M14-F03-02 | Lệnh thêm, sửa, xoá cấu hình và sửa tham số gửi | lệnh | ST-M14-F03-01 | M | BR-M14-041 đến BR-M14-045, BR-M14-083, BR-M14-103, BR-M14-111 | Khoá nguyên văn (D90) |
| ST-M14-F03-03 | Giao diện bộ chuyển đổi kênh Email, SMS và sổ đăng ký (EP-03) | lệnh | ST-M14-F03-01 | L | BR-M14-047, BR-M14-004; OQ-M14-015, OQ-M14-045 | Nhà cung cấp chưa chọn; chỉ cài giao diện và một bộ chuyển đổi giả cho kiểm thử |
| ST-M14-F03-04 | Lệnh Kiểm tra kết nối (VERIFY) | lệnh | ST-M14-F03-03 | M | BR-M14-107, BR-M14-112 | Không gửi thông báo nào |
| ST-M14-F03-05 | Giao diện cấu hình nhà cung cấp và tham số gửi | giao diện | ST-M14-F03-02, ST-M14-F03-04 | M | BR-M14-040 đến BR-M14-045, BR-M14-083 | - |
| ST-M14-F03-06 | Kiểm thử F03 (16 AC) | kiểm thử | ST-M14-F03-05 | M | `07_nghiem-thu_F03.md` | - |
| ST-M14-F04-01 | Tạo bảng `NotificationLog`, `DedupKey` duy nhất và chỉ mục | dữ liệu | MOD-02 (`Hotel`) | M | BR-M14-049, BR-M14-052, BR-M14-054, BR-M14-055, BR-M14-059 | Bảng chỉ ghi thêm; khoá ngoại khách cùng `HotelId` (INV-37) |
| ST-M14-F04-02 | Chuỗi kiểm trước khi gửi: chiếm khoá xử lý, `DedupKey`, quy tắc, mẫu, nhà cung cấp, đồng ý, địa chỉ | lệnh | ST-M14-F04-01, ST-M14-F02-03 | L | BR-M14-048, BR-M14-049, BR-M14-101, BR-M14-098; AC-M14-003 | Nhiều tiến trình xử lý cùng lúc không gửi trùng |
| ST-M14-F04-03 | Hàng đợi gửi tuần tự theo khách sạn, gọi bộ chuyển đổi ngoài giao dịch, ghi nhật ký sau kết quả | lệnh | ST-M14-F04-02, ST-M14-F03-03 | L | BR-M14-051, BR-M14-087, BR-M14-088, BR-M14-099; AC-M14-055 | Không có trạng thái Pending; sập giữa chừng có thể gửi trùng (chấp nhận theo BR-M14-087) |
| ST-M14-F04-04 | Tự thử lại thông báo Failed trong tuổi tối đa của chuỗi | lệnh | ST-M14-F04-03 | L | BR-M14-084, BR-M14-098, BR-M14-102 | `RetryCount` 3, giãn cách 15 phút, 24 giờ; kiểm đối tượng còn hợp lệ ở mỗi lần |
| ST-M14-F04-05 | Gửi lại bằng tay và gửi lại tới địa chỉ khác | lệnh | ST-M14-F04-03 | M | BR-M14-085, BR-M14-102; AC-M14-138 | Hai người bấm gần nhau; OQ-M14-038 |
| ST-M14-F04-06 | Ghi thư trả lại (Bounced) theo `ProviderMessageId` | lệnh | ST-M14-F04-03 | S | BR-M14-086 | Chỉ khi nhà cung cấp hỗ trợ |
| ST-M14-F04-07 | Bộ nhận EV-24 (ghi đè địa chỉ, `ErrorMessage`) và EV-30 (đổi `CustomerId`) | sự kiện | ST-M14-F04-01 | M | BR-M14-056, BR-M14-089; AC-M14-094 | Có `AuditLog`; dòng EV-12 mang `CustomerId` cũng bị ghi đè |
| ST-M14-F04-08 | Tác vụ hạn lưu địa chỉ nhận (CF-26) ghi đè theo lô tối đa 1000 dòng | lệnh | ST-M14-F04-01, ST-M14-F03-01 | M | BR-M14-090, BR-M14-056; AC-M14-133, AC-M14-148 | Hộp xác nhận nêu số dòng; mặc định 3650 ngày, tối thiểu 90 |
| ST-M14-F04-09 | Khung nhìn nhật ký và công bố VW-17 | khung nhìn | ST-M14-F04-01 | M | BR-M14-057, BR-M14-058, BR-M14-109 | Mặc định 7 ngày, ngày bắt buộc |
| ST-M14-F04-10 | Giao diện Nhật ký gửi | giao diện | ST-M14-F04-09, ST-M14-F04-05 | M | BR-M14-057, BR-M14-085, BR-M14-109 | - |
| ST-M14-F04-11 | Kiểm thử F04 (42 AC): trùng, thử lại, ghi đè | kiểm thử | ST-M14-F04-10 | L | `07_nghiem-thu_F04.md` | Cần nhà cung cấp giả lập có lỗi, quá hạn và thư trả lại |
| ST-M14-F05-01 | Bảng `NotificationScheduleState` và bộ lập lịch quét theo `ScanIntervalMinutes` | lệnh | MOD-11 (VW-01) | L | BR-M14-060, BR-M14-061, BR-M14-069 | Cổng giờ theo UTC+7; ba loại mốc theo ngày hệ thống |
| ST-M14-F05-02 | Quét `CHECKIN_REMINDER` và `CHECKOUT_REMINDER` | lệnh | ST-M14-F05-01 | L | BR-M14-062, BR-M14-063, BR-M14-103; AC-M14-069 | `LeadOffset` theo ngày hoặc phút; cửa sổ nhắc bằng đúng độ rộng |
| ST-M14-F05-03 | Quét `BIRTHDAY_GREETING` và `HOLD_UNTIL` | lệnh | ST-M14-F05-01, MOD-06 (VW-04, VW-21) | M | BR-M14-064, BR-M14-091 | Không đọc mọi đơn; chỉ đơn tạm giữ |
| ST-M14-F05-04 | Ghi và nhận EV-17, chống gửi trùng theo `DedupKey` | sự kiện | ST-M14-F05-02, ST-M14-F04-02 | M | BR-M14-065 đến BR-M14-068; AC-M14-069 | EP-13: module khác đăng ký loại mốc bằng một dòng quy tắc |
| ST-M14-F05-05 | Chạy ngay và báo chưa đóng ngày | lệnh | ST-M14-F05-01 | S | BR-M14-070, BR-M14-114; AC-M14-073 | OQ-M14-046 |
| ST-M14-F05-06 | Giao diện Tác vụ theo lịch | giao diện | ST-M14-F05-05 | M | BR-M14-069, BR-M14-070 | - |
| ST-M14-F05-07 | Kiểm thử F05 (20 AC) | kiểm thử | ST-M14-F05-06 | L | `07_nghiem-thu_F05.md` | Cần đồng hồ giả lập và ngày hệ thống giả lập |
| ST-M14-F06-01 | Bộ nhận EV-13 và EV-23 tạo cảnh báo Internal chống trùng | sự kiện | ST-M14-F04-02 | M | BR-M14-072, BR-M14-073, BR-M14-074 | EV-13 theo (kho, sản phẩm, ngày hệ thống); EV-23 theo (ngày lỗi, mã nguyên nhân) |
| ST-M14-F06-02 | Bộ nhận EV-14, EV-10, EV-32 | sự kiện | ST-M14-F06-01 | M | BR-M14-092 đến BR-M14-096, BR-M14-077 | EV-10 đánh dấu `IsHighAlert`; EV-32 chỉ mã `HET_PHONG` (giai đoạn 2) |
| ST-M14-F06-03 | Bảng `NotificationAlertSeen` và huy hiệu cảnh báo mới theo người dùng | lệnh | ST-M14-F04-01 | M | BR-M14-104; OQ-M14-034 | Đảo câu "không có trạng thái đã xem" (OQ-M14-009 đóng) |
| ST-M14-F06-04 | Khung nhìn danh sách cảnh báo | khung nhìn | ST-M14-F04-01 | S | BR-M14-075 | - |
| ST-M14-F06-05 | Giao diện Cảnh báo vận hành và huy hiệu | giao diện | ST-M14-F06-03, ST-M14-F06-04 | M | BR-M14-075, BR-M14-104 | - |
| ST-M14-F06-06 | Kiểm thử F06 (26 AC) | kiểm thử | ST-M14-F06-05 | M | `07_nghiem-thu_F06.md` | - |
| ST-M14-F00-01 | Kiểm thử chung: cách ly khách sạn, múi giờ, nhật ký thao tác (6 AC) | kiểm thử | mọi story của module | S | `07_nghiem-thu.md` | - |

## 7. Nhóm kiểm thử khó phải có

| Nhóm | Tình huống và ví dụ số | Dải AC | Ghi chú |
|---|---|---|---|
| Múi giờ | Đồng hồ máy chủ 2026-11-14 18:30 UTC thì `CreatedDate` là 2026-11-15 01:30 UTC+7 | AC-M14-003 | Một múi giờ cố định, không cột múi giờ |
| Gộp lô theo đơn | Đơn 100 phòng-đơn lô Huỷ 100 EV-09 rồi EV-26: một thông báo cho đơn; đơn 100 phòng-đơn Check-in gộp SMS với `GroupThreshold` 5; EV-26 có 3 dòng nhưng vùng đệm 2 dòng thì giao lại | AC-M14-083, AC-M14-101, AC-M14-130 | Thử lại tạo EV-26 mới cộng dồn |
| Đồng ý nhận thông báo | Nhóm giao dịch không kiểm đồng ý; nhóm nhắc và tiếp thị cần đồng ý; cờ `ConsentGivenAtCheckIn` thay đồng ý cho chính thông báo chào mừng; khách K ở khách sạn B không ảnh hưởng khách sạn A | AC-M14-034, AC-M14-039, AC-M14-121, AC-M14-160, AC-M14-161, AC-M14-172 | D75, D89 |
| Chọn địa chỉ nhận | Khách có email đồng ý false nhưng bản chụp người đặt có email; đơn chưa gắn khách chỉ có điện thoại | AC-M14-127 | BR-M14-100 |
| Chống gửi trùng | Gửi lại do hai lễ tân bấm gần nhau; nhắc đã gửi cho ngày mục tiêu rồi Mở lại ngày (CF-30 24 giờ); Chạy ngay bấm hai lần | AC-M14-138, AC-M14-069, AC-M14-073 | `DedupKey`, khoá xử lý ứng dụng |
| Hạn lưu và ẩn danh hoá | 1200 hoặc 2500 dòng nhật ký cũ ghi đè theo lô tối đa 1000; 300 dòng không mang `CustomerId`; gộp khách K1 vào K2 đổi `CustomerId` | AC-M14-133, AC-M14-148, AC-M14-094 | Ngoại lệ INV-01 kèm `AuditLog` |
| Lỗi nhà cung cấp | Phản hồi lỗi chứa khoá và số điện thoại: `ErrorMessage` rút gọn theo BR-M14-112; không có Pending | AC-M14-055 | D90 và OQ-M14-045 |
| Cảnh báo vận hành | EV-13 theo (kho, sản phẩm, ngày), EV-23 chống trùng, EV-10 có `HighWarningCount`, EV-32 chỉ `HET_PHONG` | AC trong `07_nghiem-thu_F06.md` | Kênh Internal |
| Cách ly khách sạn | Mẫu và quy tắc chung hiển thị cho mọi khách sạn nhưng bản ghi riêng của khách sạn khác coi như không tìm thấy | AC-M14-002 | INV-05 |

## 8. Điểm mở chặn việc cài và giả định tạm

Trong 33 điểm còn mở, các điểm sau ảnh hưởng thiết kế; các điểm còn lại là chi tiết giao diện có mặc định trong module.

| Mã | Nội dung ảnh hưởng | Mặc định đề xuất để cài | Ảnh hưởng story |
|---|---|---|---|
| OQ-M14-015, OQ-M14-045 | Nhà cung cấp email và SMS chưa chọn; giới hạn tốc độ, dung lượng, dạng địa chỉ kết nối (SMTP cần máy chủ và cổng, SMS cần địa chỉ https) | Giao diện bộ chuyển đổi một cột `ApiEndpoint` cộng `ExtraSettings`; cài bộ chuyển đổi giả cho kiểm thử; nhà cung cấp thật làm khi chọn | ST-M14-F03-03, ST-M14-F04-03 |
| OQ-M14-019, OQ-M14-035 | Địa chỉ nhận không có `CustomerId`; ba định nghĩa email khác độ dài (100, 100, 200) | Dùng định nghĩa chung của BR-M14-034 và BR-M14-100; kiểm 200 ký tự ở MOD-14 | ST-M14-F02-04 |
| OQ-M14-001, OQ-M14-036, OQ-M14-050 | Kênh mặc định từng loại; mẫu và quy tắc SMS mặc định | Email hoạt động, SMS không hoạt động khi khởi tạo (D93) | ST-M14-F01-05 |
| OQ-M14-010, OQ-M14-041 | Ai tạo bộ mẫu mặc định, tạo lại bản đã xoá | Hàm khởi tạo theo mã khi nhận EV-18, chỉ tạo bản chưa có; tạo lại bản đã xoá thật ở lần EV-18 sau chờ chủ SRS (OQ-M14-041) | ST-M14-F01-05 |
| OQ-M14-020, OQ-M14-053 | Phạm vi EV-20; đơn tạm giữ với thông báo ngoài EV-01 | EV-20 mặc định tắt; chỉ EV-01 bỏ qua `DON_TAM_GIU` | ST-M14-F02-05 |
| OQ-M14-021 | Nhắc hạn giữ phòng: mặc định quy tắc hoạt động, `LeadOffset` 60 phút, kênh Internal | Như seed | ST-M14-F05-03 |
| OQ-M14-040 | Phiên bản mẫu: sửa tại chỗ, lần thử lại dựng bằng mẫu hiện hành | Giữ; không lưu bản cũ | ST-M14-F04-04 |
| OQ-M14-048 | Vùng đệm lô sau Thử lại, xoá thật sau 7 ngày kể từ khi đánh dấu | Đánh dấu `ConsumedByEventId`, xoá thật sau 7 ngày | ST-M14-F02-07 |
| OQ-M14-046 | Báo chưa đóng ngày khi ba loại nhắc bị bỏ cả buổi sáng | Giữ BR-M14-114 | ST-M14-F05-05 |
| OQ-M14-030, OQ-M14-031 | Giờ yên tĩnh; thời hạn xử lý bằng chứng đồng ý | Chỉ chặn dưới giờ gửi của nhắc theo ngày; SMS chào mừng gửi ngay | ST-M14-F02-06 |
| OQ-M14-012 | Định dạng HTML và nhiều ngôn ngữ | Văn bản thuần, một ngôn ngữ (BR-M14-012) | ST-M14-F01-03 |

Điểm thấy trong SRS khi lập kế hoạch (ghi để chủ SRS xem, không tự sửa):

| Điểm | Mô tả | Gợi ý |
|---|---|---|
| Cột log thiếu `CreatedUser` | `NotificationLog` chỉ có `CreatedDate`, lệch quy ước audit chung (OQ-M14-011); dòng nối tiếp do người bấm Gửi lại không ghi người | Quyết định nơi truy vết người bấm: dựa vào `AuditLog` của core |
| Số luồng chuẩn lệch giữa hai nơi | `00_danh-sach-module.md` mục 3 ghi MOD-14 có 18 luồng chuẩn nhưng bảng số liệu cùng file ghi 20 | Dùng `00_index.md` của module và `08_diem-mo.md` làm nguồn; đếm lại bằng công cụ trước khi lập kế hoạch kiểm thử theo luồng |
| Phụ thuộc không khai | MOD-14 nhận sự kiện từ MOD-09, MOD-10, MOD-12, MOD-16 nhưng `depends_on` chỉ có bốn module | Hợp lệ theo CR-06; kiểm thử liên module cần các module phát sự kiện hoặc bộ phát giả |

Phần chưa đọc: toàn văn từng BR của `04_F01` đến `04_F06` (chỉ đọc 60 đến 135 ký tự đầu mỗi BR), `01_quy-tac-chung.md` ngoài BR-M14-001 đến BR-M14-007, danh mục biến mẫu ở mục 3 của module, `07_nghiem-thu_F01.md`, `07_nghiem-thu_F03.md`, `09_truy-vet.md`, `10_kiem-tra.md`, các luồng LF-M14-01 đến LF-M14-20, chi tiết OQ chưa nêu ở bảng trên.

## 9. Thứ tự cài đề xuất trong module

| Bước | Nội dung | Story hoặc nhóm | Điều kiện đầu vào |
|---|---|---|---|
| 1 | Bảng mẫu, quy tắc, cấu hình, tham số, nhật ký | ST-M14-F01-01, ST-M14-F02-01, ST-M14-F03-01, ST-M14-F04-01 | MOD-02 có `Hotel`; hạ tầng `EventInbox`, `EventOutbox` của nền tảng |
| 2 | Lệnh quản trị mẫu, quy tắc, cấu hình và bộ dựng nội dung | ST-M14-F01-02 đến ST-M14-F01-04, ST-M14-F02-02, ST-M14-F02-03, ST-M14-F03-02, ST-M14-F03-03, ST-M14-F03-04 | Bước 1 |
| 3 | Khởi tạo bộ mẫu và quy tắc chung khi nhận EV-18 | ST-M14-F01-05 | Bước 2; MOD-02 phát EV-18 |
| 4 | Chuỗi kiểm trước khi gửi, hàng đợi gửi, người nhận và đồng ý | ST-M14-F02-04, ST-M14-F04-02, ST-M14-F04-03 | Bước 2; bộ chuyển đổi giả |
| 5 | Bộ nhận sự kiện giao dịch và nhắc: EV-01, EV-03, EV-09, EV-12, EV-20, EV-26 | ST-M14-F02-05 đến ST-M14-F02-07 | Bước 4; MOD-06 phát EV; MOD-09 phát EV-12 (đợt cùng) |
| 6 | Tự thử lại, gửi lại, trả lại, ghi đè theo EV-24, EV-30 và hạn lưu | ST-M14-F04-04 đến ST-M14-F04-08 | Bước 4; MOD-03 phát EV-24, EV-30 |
| 7 | Bộ lập lịch, bốn loại mốc, EV-17, Chạy ngay | ST-M14-F05-01 đến ST-M14-F05-05 | Bước 4; MOD-11 VW-01; MOD-06 VW-04, VW-21 |
| 8 | Cảnh báo vận hành nội bộ và huy hiệu | ST-M14-F06-01 đến ST-M14-F06-04 | Bước 4; MOD-10, MOD-11, MOD-12 phát EV-14, EV-10, EV-23, EV-13 |
| 9 | Khung nhìn nhật ký, VW-17 và giao diện | ST-M14-F04-09, ST-M14-F04-10, ST-M14-F01-06, ST-M14-F02-08, ST-M14-F03-05, ST-M14-F05-06, ST-M14-F06-05 | Bước 1 đến 8 |
| 10 | Kiểm thử từng chức năng, kiểm thử chung và nhà cung cấp thật khi chọn | ST-M14-F01-07, ST-M14-F02-09, ST-M14-F03-06, ST-M14-F04-11, ST-M14-F05-07, ST-M14-F06-06, ST-M14-F00-01 | Bước 1 đến 9 |
