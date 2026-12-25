---
id: F-14-06
name: Cảnh báo vận hành nội bộ
module: Notification
module_no: 14
actor: QUAN_LY — Quản lý khách sạn
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §2.11 §3 K73 §4, doc/modules/MOD-14_thong-bao-tu-dong/04_F06_canh-bao-van-hanh-noi-bo.md, doc/modules/MOD-14_thong-bao-tu-dong/01_quy-tac-chung.md, doc/modules/MOD-14_thong-bao-tu-dong/05_du-lieu.md, doc/modules/MOD-14_thong-bao-tu-dong/06_tich-hop.md, doc/modules/MOD-14_thong-bao-tu-dong/07_nghiem-thu_F06.md, doc/modules/MOD-14_thong-bao-tu-dong/08_diem-mo.md, A-09, A-10, A-18, A-49, A-50, A-51, A-55, A-60, A-67, A-74, A-101, Q-42, Q-43, Q-44, Q-62, Q-69, Q-70, BR-M14-001, BR-M14-002, BR-M14-003, BR-M14-004, BR-M14-005, BR-M14-006, BR-M14-007, BR-M14-072, BR-M14-073, BR-M14-074, BR-M14-075, BR-M14-076, BR-M14-077, BR-M14-091, BR-M14-092, BR-M14-093, BR-M14-094, BR-M14-095, BR-M14-096, BR-M14-104, BR-M14-109, BR-M14-114, LF-M14-08, LF-M14-09, LF-M14-10, LF-M14-15, LF-M14-19, LF-M14-20, XF-12 bước 5, XF-13 bước 5 và 6, XF-17 bước 4, XF-18 bước 4, XF-36 bước 1, EV-10, EV-13, EV-14, EV-23, EV-32, INV-01, INV-16, CF-03, CR-12, DC-10, DC-14, D12, D48, D53, OQ-M14-020, OQ-M14-025, OQ-M14-026, OQ-M14-027, OQ-M14-034, OQ-M14-039, OQ-M14-046]
tables:
  - sql-table/NotificationLog.sql | doc-ghi
  - sql-table/NotificationAlertSeen.sql | doc-ghi
  - sql-table/NotificationScheduleState.sql | chi-doc
  - sql-table/NotificationRule.sql | chi-doc
  - sql-table/NotificationTemplate.sql | chi-doc
  - sql-table/NotificationHotelSetting.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
  - sql-table/TimeSystem.sql | chi-doc
  - sql-table/Product.sql | chi-doc
  - sql-table/Warehouse.sql | chi-doc
  - sql-table/RoomType.sql | chi-doc
  - sql-table/Reservation.sql | chi-doc
enums: [ENotificationTriggerCode, ENotificationChannel, ENotificationLogStatus, ENotificationReasonCode]
open: []
---

# F-14-06 — Cảnh báo vận hành nội bộ

## Mục tiêu
Cho Quản lý khách sạn thấy TRONG ỨNG DỤNG sáu loại cảnh báo vận hành: tồn kho nhỏ hơn 0 (nhận EV-13), đóng ngày lỗi (nhận EV-23), đóng ngày thành công nhưng có cảnh báo của bộ kiểm toàn vẹn (nhận EV-10, kèm nhãn "Cao" khi có cảnh báo cao), ca đóng có chênh lệch khác 0 (nhận EV-14), đơn kênh bán không đủ phòng (nhận EV-32 với mã lý do `HET_PHONG`) và sắp hết hạn giữ phòng (loại mốc `HOLD_UNTIL` của F-14-05). Cảnh báo dùng kênh Internal, không gửi email hay SMS. Mỗi người dùng đánh dấu "đã xem" cho riêng mình để huy hiệu "N cảnh báo mới" về 0; dòng cảnh báo không có trạng thái đã xem hay đã xử lý.

**Đối chiếu tệp luồng.** Chức năng này ở **§4** ("không đổi trạng thái"): tệp luồng `16_NEW_BusinessFlow.md` ghi F-14-06, tác nhân QUAN_LY, "Đọc; 'đã xem' là cờ theo người dùng (A-18), không đổi trạng thái hồ sơ" (A-51); KHÔNG có key riêng. Việc đánh dấu đã xem chỉ đặt một mốc theo người dùng ở `NotificationAlertSeen`, không phải key (A-18). Phần HỆ THỐNG tạo cảnh báo là nguồn kích hoạt thứ ba của K73 (§2.11 "cảnh báo vận hành qua kênh Internal"):

| Key | Tên | Tác nhân | Hành động nhật ký | Trạng thái (từ → sang) | Quyền ở tệp luồng | Chức năng ở §3 |
|---|---|---|---|---|---|---|
| **K73** | Gửi thông báo tự động theo sự kiện hoặc theo lịch, kể cả cảnh báo vận hành nội bộ; mỗi cảnh báo là MỘT dòng nhật ký kênh Internal, ghi qua khung gửi của F-14-04 | Hệ thống | — | — → `TB.DaGhi` | — (`he-thong`) | F-14-04 · F-14-05 |

Dòng cảnh báo chỉ có MỘT trạng thái `TB.DaGhi` (chỉ ghi thêm); `Status` Sent (cảnh báo hiển thị) hoặc Failed (dòng "Lỗi dựng nội dung") là cột kết quả, không là trạng thái chuyển (A-50). Tệp luồng §3 liệt kê K73 ở F-14-04 và F-14-05, không nêu F-14-06 dù SRS giao việc tạo cảnh báo cho chức năng này: tệp này nhận phần quy tắc tạo cảnh báo của SRS (R-14-06-4 đến R-14-06-17) và nêu rõ K73, dev quyết có thêm F-14-06 vào cột chức năng của K73 hay không (Còn mở).

## Tiền điều kiện
- **Tạo cảnh báo (K73):** hệ thống nhận EV-13 (MOD-12), EV-23, EV-10 (MOD-11), EV-14 (MOD-10), EV-32 (MOD-16, giai đoạn 2) qua hàng đợi nhận của lõi [chờ A-55], hoặc xử lý EV-17 loại `HOLD_UNTIL` (F-14-05). Khách sạn có quy tắc hoạt động kênh Internal cho loại cảnh báo (F-14-02); mẫu Internal (F-14-01). Không cần tuyến gửi của lõi (A-101), đồng ý hay địa chỉ.
- **Xem và đánh dấu đã xem:** người dùng đã đăng nhập qua SSO, vai trò Quản lý khách sạn, đang mở một khách sạn, chọn rồi không đổi (A-10, D13; quyền theo `Controller/Action`, A-09, luồng phẳng D12).
- Khách sạn có ngày hệ thống (`TimeSystem`) khi tính khoá cảnh báo của EV-13 và EV-32.

## Luồng chính
**Tạo cảnh báo khi nhận sự kiện — K73 (LF-M14-09, LF-M14-10, LF-M14-15, LF-M14-19, LF-M14-20, `— → TB.DaGhi`)**
1. Module nguồn ghi sự kiện vào outbox của lõi trong cùng giao dịch của mình [chờ A-55]; MOD-14 nhận không đồng bộ, `EventId` đã xử lý thì bỏ qua.
2. Với EV-14, EV-10, EV-32 kiểm điều kiện báo trước (chênh lệch khác 0; `WarningCount` lớn hơn 0; mã lý do `HET_PHONG`): không đạt thì kết thúc, KHÔNG ghi dòng nào, kể cả khi thiếu quy tắc.
3. Chọn quy tắc hoạt động kênh Internal của (khách sạn, loại cảnh báo). Không có thì ghi một dòng Skipped `KHONG_CO_QUY_TAC` (không cảnh báo hiển thị) và dừng.
4. Đọc tên sản phẩm, kho, loại phòng, khách sạn và ngày hệ thống; tính `DedupKey` theo loại (R-14-06-7 đến R-14-06-13); đã có cảnh báo cùng khoá thì dừng, không ghi dòng mới.
5. Chạy khung gửi của F-14-04 với kênh Internal: dựng tiêu đề, nội dung từ mẫu; ghi MỘT dòng Sent kèm `RenderedSubject`, `RenderedBody`, `RecipientAddress` trống; không đọc được dữ liệu thì ghi Failed `KHONG_DOC_DUOC_DU_LIEU` (R-14-06-15).
6. Với `HOLD_UNTIL`: bước 5 chạy khi xử lý EV-17 của F-14-05 (sau khi kiểm lại đối tượng), không cần sự kiện nghiệp vụ.

**Xem cảnh báo — `NotificationAlert/Index` (M14-F06-VIEW)**
1. Người dùng mở chức năng: máy chủ trả trang đầu cảnh báo của khách sạn đang mở, 7 ngày gần nhất, mới nhất trước, kèm số cảnh báo mới của người dùng và, khi đủ điều kiện, dải thông tin "chưa đóng ngày".
2. Chọn khoảng ngày, loại cảnh báo, chip Cảnh báo cao: danh sách chỉ còn cảnh báo khớp.
3. Bấm đúp một dòng: hộp hiện đủ tiêu đề và nội dung.
4. Bấm `Làm mới`: đọc lại danh sách.

**Đánh dấu đã xem — `NotificationAlert/MarkSeen` (M14-F06-MARK_SEEN, không là key)**
1. Người dùng bấm `Đánh dấu đã xem` (chỉ bật khi có cảnh báo mới).
2. Máy chủ đặt `LastSeenAt` của (khách sạn đang mở, người đang đăng nhập) bằng thời điểm hiện tại (tạo dòng nếu chưa có); huy hiệu về 0. Không đổi dòng cảnh báo, không ảnh hưởng người khác.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-14-06-1 | Cảnh báo là dòng `NotificationLog` có `HotelId` của phong bì sự kiện (hoặc của khách sạn đang quét), không đổi sau khi ghi. Màn xem chỉ xử lý khách sạn đang mở; cảnh báo của khách sạn khác không hiện; mã dòng của khách sạn khác coi như không tìm thấy ("Dữ liệu không tồn tại"), kể cả khi gọi thẳng API. | BR-M14-001, BR-M14-059, A-10, INV-05 |
| R-14-06-2 | Mọi giờ theo UTC+7 (`CreatedDate`, `LastSeenAt`); so sánh theo ngày nghiệp vụ (ngày hệ thống trong khoá cảnh báo) dùng ngày hệ thống của khách sạn (`TimeSystem`), không dùng ngày đồng hồ. | BR-M14-002, DC-01 |
| R-14-06-3 | Sáu loại cảnh báo (`TriggerCode`): `EV-13` tồn kho âm, `EV-23` đóng ngày lỗi, `EV-10` đóng ngày có cảnh báo, `EV-14` ca đóng có chênh lệch, `EV-32` đơn kênh hết phòng, `HOLD_UNTIL` sắp hết hạn giữ phòng. Cả sáu thuộc nhóm Vận hành, chỉ kênh Internal (2), người nhận là danh sách cảnh báo của khách sạn. | BR-M14-005, BR-M14-004, BR-M14-072 |
| R-14-06-4 | Cảnh báo dùng kênh Internal: không giao lõi gửi nên không cần tuyến gửi, không kiểm đồng ý, không có địa chỉ nhận. Dòng ghi `Status` Sent, `RenderedSubject`, `RenderedBody` đã dựng từ mẫu Internal, `RecipientAddress` trống. Lõi chưa có tuyến gửi vẫn có cảnh báo (không có dòng `KHONG_CO_NHA_CUNG_CAP`). Biến của sáu loại chỉ gồm dữ liệu vận hành (tên khách sạn, sản phẩm, kho, loại phòng, mã đơn kênh, mã ca, tên hiển thị người dùng vận hành ở EV-10 và EV-14, số liệu), KHÔNG có tên khách, liên hệ khách hay số giấy tờ. | BR-M14-074, BR-M14-006, BR-M14-004, A-101 |
| R-14-06-5 | Giai đoạn 1 KHÔNG gửi cảnh báo vận hành qua email hay SMS tới quản lý. Dòng cảnh báo KHÔNG có trạng thái đã xem hay đã xử lý vì dòng nhật ký không sửa được; việc mỗi người đã thấy tới đâu nằm ở mốc riêng theo người dùng ở `NotificationAlertSeen` (R-14-06-23), không nằm ở dòng cảnh báo. | BR-M14-076, INV-01, OQ-M14-034 |
| R-14-06-6 | Không có quy tắc hoạt động cho `EV-10`, `EV-13`, `EV-14`, `EV-23` hoặc `EV-32` theo tập áp dụng của khách sạn (F-14-02) thì KHÔNG tạo cảnh báo hiển thị và ghi MỘT dòng Skipped `KHONG_CO_QUY_TAC` (xem ở F-14-04); không có quy tắc hoạt động cho `HOLD_UNTIL` thì tác vụ quét không có ứng viên và không ghi dòng. Khách sạn tắt cảnh báo bằng cách tắt quy tắc của mình (A-101). | BR-M14-077, CF-03, CR-07, A-101 |
| R-14-06-7 | EV-13 (MOD-12 phát khi tồn của một kho nhỏ hơn 0): tạo cảnh báo tồn kho âm; `DedupKey` theo (kho, sản phẩm, ngày hệ thống): mỗi cặp (kho, sản phẩm) tối đa MỘT cảnh báo trong một ngày hệ thống dù EV-13 tới nhiều lần, nên một sản phẩm tồn âm ở hai kho có hai cảnh báo; sang ngày hệ thống sau, cặp còn tồn âm thì có cảnh báo mới ở lần EV-13 kế tiếp. Nội dung nêu tên kho (`{{WarehouseName}}`, trống nếu không đọc được) và tồn của KHO ĐÓ (`{{CurrentStock}}`, không phải tổng các kho, tối đa 3 chữ số thập phân). | BR-M14-072, XF-18 bước 4, LF-M14-09 |
| R-14-06-8 | EV-23 (MOD-11 phát khi giao dịch Đóng ngày không hoàn tất): tạo cảnh báo đóng ngày lỗi theo ngày lỗi và mã nguyên nhân `GHI_LOI`, `HET_HAN_CHO_KHOA` hoặc `LOI_KHAC`; mã khác ba giá trị hoặc trống xử lý như `LOI_KHAC` (không bỏ sự kiện để không mất cảnh báo). `{{ErrorReason}}` dựng từ mã: "Lỗi ghi dữ liệu", "Hệ thống đang bận, chờ quá thời gian", "Lỗi khác". `DedupKey` theo (khách sạn, ngày lỗi, mã nguyên nhân): mỗi bộ ba tối đa một cảnh báo; cùng ngày lỗi nhưng khác mã là hai cảnh báo. Cổng chặn từ chối Đóng ngày là kết quả bình thường: MOD-11 không phát EV-23, không có cảnh báo. | BR-M14-073, XF-13 bước 5, LF-M14-10 |
| R-14-06-9 | EV-14 (MOD-10 phát khi ca được đóng): chênh lệch bằng 0 thì KHÔNG tạo cảnh báo và KHÔNG ghi dòng nhật ký (kể cả khi thiếu quy tắc), vì không có gì để thông báo; chênh lệch khác 0 thì tạo cảnh báo; `DedupKey` theo `EventId` nên mỗi lần đóng ca có chênh lệch một cảnh báo riêng. Nội dung dùng `{{ShiftId}}`, `{{ShiftUserId}}`, `{{ShiftDifference}}` (giữ dấu của sự kiện, số nguyên có phân cách hàng nghìn), `{{BusinessDate}}` (ngày hệ thống lúc xử lý). `{{ShiftUserId}}` lấy từ `ClosedByUserId` của EV-14 (người bấm lệnh đóng ca: chủ ca khi đóng thường, người duyệt khi đóng qua duyệt chênh lệch, quản lý khi đóng cưỡng bức), không dùng `UserId` (chủ ca). (ĐỔI 2026-12-23, dev chốt mặc định, NotificationLog #26) Nội dung nêu TÊN HIỂN THỊ của người bấm đóng ca (trước là mã số, "người dùng 5"): MOD-14 tra TÊN HIỂN THỊ của người dùng core theo mã (dịch vụ người dùng của lõi; không có tên hiển thị thì dùng tên đăng nhập); không tra được hoặc mã không hợp lệ thì dựng "không rõ" và vẫn ghi cảnh báo; khoá biến `CloseUserId` / `ShiftUserId` GIỮ NGUYÊN để mẫu đã lưu và mẫu seed không hỏng; phong bì thiếu người thực hiện thì dựng "không rõ". | BR-M14-092, XF-12 bước 5, LF-M14-15, OQ-M14-020 |
| R-14-06-10 | EV-10 (MOD-11 phát sau khi Đóng ngày hoàn tất): `WarningCount` bằng 0 thì KHÔNG tạo cảnh báo và KHÔNG ghi dòng nhật ký, kể cả khi thiếu quy tắc; lớn hơn 0 thì tạo MỘT cảnh báo đóng ngày có cảnh báo, `DedupKey` theo `EventId` nên mỗi lần Đóng ngày một cảnh báo (kể cả mở lại ngày rồi đóng lại, mỗi lần `EventId` khác). Nội dung chỉ nêu ngày vừa đóng, tên hiển thị của người dùng core đã đóng ngày (mã lấy từ phong bì rồi tra tên, ĐỔI 2026-12-23, dev chốt mặc định, NotificationLog #26; không tra được thì "không rõ"; khoá biến `CloseUserId` giữ nguyên), `WarningCount`, `HighWarningCount`; chi tiết xem ở báo cáo Night Audit. Không có ngưỡng cấu hình. MOD-14 chỉ báo: KHÔNG chặn và KHÔNG đổi kết quả Đóng ngày. Mở lại ngày phát EV-11 mà MOD-14 không nhận. | BR-M14-093, XF-13 bước 6, LF-M14-19, OQ-M14-025 |
| R-14-06-11 | Đánh dấu cảnh báo cao: khi `HighWarningCount` của EV-10 lớn hơn 0, dòng cảnh báo ghi `IsHighAlert` true (ghi một lần khi ghi dòng, không sửa); mọi cảnh báo khác luôn false (CHECK ở cơ sở dữ liệu chỉ cho `EV-10`). Nhãn "Cao" KHÔNG thay `Status` và không đổi cách báo: vẫn Internal, vẫn Sent, không gửi ra ngoài. Cột `IsHighAlert` và mẫu mặc định của cảnh báo này do người viết SRS thêm. | BR-M14-094, OQ-M14-026 |
| R-14-06-12 | EV-32 (MOD-16 phát mỗi lần một đơn kênh vào danh sách Cần xử lý): chỉ mã lý do `HET_PHONG` tạo cảnh báo; mọi mã lý do khác (`DUYET_TAY`, `CHUA_ANH_XA_LOAI_PHONG`, `THIEU_GIA`…) KHÔNG tạo cảnh báo và KHÔNG ghi dòng nhật ký, kể cả khi khách sạn chưa có quy tắc. `RoomTypeId` của sự kiện PHẢI thuộc cùng `HotelId` với phong bì: không tra được tên loại phòng, hoặc loại phòng thuộc khách sạn khác, thì ghi Failed `KHONG_DOC_DUOC_DU_LIEU` và không dựng nội dung. Nội dung dùng `{{ChannelOrderCode}}`, `{{RoomTypeName}}`, `{{ShortageDate}}`, `{{ShortageRooms}}`, không có tên khách, liên hệ khách hay số giấy tờ; MOD-14 không đọc nội dung đơn kênh và KHÔNG sửa, KHÔNG chặn việc xử lý đơn của MOD-16. | BR-M14-095, XF-36 bước 1, INV-16, EP-04, OQ-M14-027 |
| R-14-06-13 | Chống báo lặp EV-32: `DedupKey` có phạm vi `T<RoomTypeId>@<ngày đầu tiên thiếu>@<ngày hệ thống>`: mỗi loại phòng và mỗi ngày đầu tiên thiếu có tối đa MỘT cảnh báo trong một ngày hệ thống dù nhiều đơn kênh hoặc nhiều phiên bản của một đơn cùng vào danh sách Cần xử lý; loại phòng khác hoặc ngày thiếu khác là cảnh báo riêng; sang ngày hệ thống sau có đơn mới thì có cảnh báo mới. Dòng bỏ qua `KHONG_CO_QUY_TAC` dùng cùng khoá. Mã đơn kênh và số phòng thiếu trong nội dung là của sự kiện đầu tiên trong khoá; danh sách đầy đủ ở MOD-16. | BR-M14-096, CR-12, DC-10, OQ-M14-027 |
| R-14-06-14 | `HOLD_UNTIL` (nhắc hạn giữ phòng): cảnh báo được ghi khi xử lý EV-17 (F-14-05) cho đơn tạm giữ còn hợp lệ: MỘT dòng Internal Sent kèm `RenderedSubject`, `RenderedBody` nêu `{{BookingReference}}` và `{{HoldUntil}}` (dd/MM/yyyy HH:mm); không có người nhận cá nhân, không kiểm đồng ý, không cần nhà cung cấp; `DedupKey` theo (đơn, ngày của `HoldUntil`). Đơn đã bỏ tạm giữ hoặc đổi hạn trước khi xử lý thì ghi Skipped `DA_DOI_TRANG_THAI` và KHÔNG có cảnh báo. | BR-M14-091, BR-M14-067, LF-M14-08 |
| R-14-06-15 | Dòng Failed `KHONG_DOC_DUOC_DU_LIEU` của kênh Internal (EV-13, EV-14, EV-32 không đọc được dữ liệu để dựng nội dung) hiện ở màn xem với nhãn "Lỗi dựng nội dung", không có `RenderedBody`, tính vào huy hiệu và vào bộ lọc loại cảnh báo. Kênh Internal KHÔNG tự thử lại; dòng Failed này có `DedupKey` thêm hậu tố `#F<SourceEventId>` nên KHÔNG chiếm khoá của cảnh báo thật: sự kiện cùng khoá tới sau, đọc được dữ liệu, tạo cảnh báo bình thường. | BR-M14-104, BR-M14-049, OQ-M14-039 |
| R-14-06-16 | Sự kiện nhận qua hàng đợi nhận của lõi [chờ A-55], giao ít nhất một lần: `EventId` đã xử lý thì bỏ qua; giao lại cùng `EventId` hoặc cùng khoá không tạo cảnh báo thứ hai nhờ `DedupKey`. Phong bì thiếu `HotelId` thì bỏ qua và ghi lỗi hệ thống, không ghi nhật ký. MOD-14 chỉ BÁO: cảnh báo không chặn và không đổi kết quả nghiệp vụ của module phát. | LF-M14-01, BR-M14-007, CR-12, A-55 |
| R-14-06-17 | Tiêu đề và nội dung cảnh báo dựng từ mẫu Internal của quy tắc (mẫu của khách sạn, nạp theo F-14-01 R-14-01-23; sửa được, A-101); biến thiếu thay chuỗi rỗng; tiêu đề cắt tối đa 200 ký tự, nội dung tối đa 2000 ký tự; ngày dạng dd/MM/yyyy. `{{BusinessDate}}`: ngày hệ thống của khách sạn (EV-13), ngày lỗi trong sự kiện (EV-23), ngày vừa đóng trong sự kiện (EV-10), ngày hệ thống lúc xử lý (EV-14). | BR-M14-050, BR-M14-074, 01_quy-tac-chung (Biến cho phép) |
| R-14-06-18 | Xem cảnh báo: danh sách dòng `NotificationLog` của khách sạn đã chọn có `Channel` Internal và `Status` Sent, cộng dòng Failed `KHONG_DOC_DUOC_DU_LIEU` của kênh Internal (nhãn "Lỗi dựng nội dung"); mặc định 7 ngày gần nhất, `CreatedDate` mới nhất trước; bộ lọc khoảng ngày, loại cảnh báo (sáu giá trị), chip Cảnh báo cao; phân trang, lọc, đếm ở máy chủ, mặc định 50 dòng, tối đa 100 (DC-14). Ai xem được do quyền theo `Controller/Action` ở SSO; giai đoạn 1 luồng phẳng. Một lần đọc KHÔNG tạo, sửa hay xoá dòng nào. | BR-M14-075, DC-14, D12 |
| R-14-06-19 | Kiểm bộ lọc ngày: `FromDate` và `ToDate` bắt buộc, điền sẵn 7 ngày gần nhất; trống hoặc sai dạng thì "Ngày không hợp lệ"; `ToDate` nhỏ hơn `FromDate` thì "Đến ngày phải không nhỏ hơn Từ ngày"; khoảng quá 92 ngày (tính cả hai đầu) thì "Khoảng ngày tối đa 92 ngày"; `ToDate` tính tới 23:59:59 UTC+7; cỡ trang trên 100 bị từ chối. Máy chủ kiểm lại mọi giá trị, kể cả gọi thẳng API. | BR-M14-109, DC-14 |
| R-14-06-20 | Chip "Chỉ cảnh báo cao" (`OnlyHighAlert`, bộ lọc không lưu): bật thì chỉ còn dòng `IsHighAlert` true, vẫn sắp theo `CreatedDate` mới nhất trước; tắt thì thấy cả hai loại. Nhãn "Cao" hiện ở dòng `IsHighAlert` true. | BR-M14-094, AC-M14-106 |
| R-14-06-21 | Dòng cảnh báo chỉ đọc: giao diện KHÔNG có nút Thêm, Sửa, Xoá, và API từ chối sửa, xoá dòng (kể cả vai trò có mọi quyền). | BR-M14-076, BR-M14-053, INV-01 |
| R-14-06-22 | Địa chỉ nhận của dòng cảnh báo luôn trống; không có cảnh báo nào chứa dữ liệu cá nhân của khách (R-14-06-4), nên dòng cảnh báo KHÔNG nằm trong phạm vi ghi đè khi khách ẩn danh hoá (F-14-04). | BR-M14-074, BR-M14-056 |
| R-14-06-23 | `NotificationAlertSeen` giữ cho mỗi cặp (`HotelId`, `UserId` của core) MỘT dòng, duy nhất; `LastSeenAt` (UTC+7) là mốc người dùng đã xem tới, không phải trạng thái của dòng cảnh báo. Dòng chỉ được tạo khi người dùng bấm `Đánh dấu đã xem` lần đầu; ghi đè được nên bảng KHÔNG có cột kiểm toán; bảng nội bộ, không công bố qua khung nhìn. | BR-M14-104, A-18, OQ-M14-034 |
| R-14-06-24 | Huy hiệu `NewAlertCount` (tính ra, không lưu): số dòng cảnh báo (tập của R-14-06-18) có `CreatedDate` sau `LastSeenAt` của người dùng; người chưa có dòng mốc thì tính từ 7 ngày gần nhất; hiện tối đa "99+"; hiện khi lớn hơn 0. Dải thông tin "chưa đóng ngày" không tính vào huy hiệu. | BR-M14-104, AC-M14-151 |
| R-14-06-25 | `M14-F06-MARK_SEEN` đặt `LastSeenAt` của người đang đăng nhập bằng thời điểm hiện tại cho khách sạn đã chọn, làm huy hiệu về 0; không đổi dòng nhật ký, không ảnh hưởng người khác (hai quản lý có huy hiệu khác nhau); nút khoá khi không có cảnh báo mới hoặc đang xử lý. Đây là CỜ theo người dùng (A-18), không là key, không đổi trạng thái hồ sơ, không có hành động `EProcessLogAction`. | BR-M14-104, A-18, 16_NEW_BusinessFlow §4 |
| R-14-06-26 | `M14-F06-MARK_SEEN` không đổi dữ liệu nghiệp vụ nên KHÔNG sinh nhật ký thao tác của lõi (`adm.Log`); việc hệ thống tạo cảnh báo cũng không ghi `adm.Log` vì không phải thao tác của người dùng. Dấu vết là chính dòng `NotificationLog` và `NotificationAlertSeen`. | BR-M14-003, A-67 |
| R-14-06-27 | Dải thông tin "chưa đóng ngày": khi thời điểm hiện tại cách `DaySkipSince` (của bất kỳ loại nào trong ba loại theo ngày hệ thống ở `NotificationScheduleState`) không dưới hai lần `ScanIntervalMinutes` của khách sạn (từ lần quét thứ ba liên tiếp bị bỏ), đầu danh sách hiện MỘT dải "Khách sạn chưa đóng ngày [D]: nhắc Check-in, nhắc Check-out và chúc mừng sinh nhật chưa được gửi" với D là ngày hệ thống. Dải KHÔNG phải dòng cảnh báo, KHÔNG ghi `NotificationLog`, KHÔNG tính vào huy hiệu, KHÔNG gửi ra ngoài, tự biến mất khi lần quét không còn bị bỏ. `HOLD_UNTIL` không bị bỏ nên không vào dải. | BR-M14-114, BR-M14-061, OQ-M14-046 |
| R-14-06-28 | Quyền theo `Controller/Action` ở SSO (A-09), luồng phẳng D12: tệp luồng §4 chỉ ghi tác nhân QUAN_LY, không đặt tên quyền (không phải key): xem `NotificationAlert/Index`, đánh dấu đã xem `NotificationAlert/MarkSeen` [AI đề xuất]. Mã truy vết SRS (không dùng làm tên quyền): M14-F06-VIEW, M14-F06-MARK_SEEN; `M14-F06-MARK_SEEN` khai kế thừa quyền của `M14-F06-VIEW` (CR-13). Việc hệ thống tạo cảnh báo không cần quyền. | A-09, 16_NEW_BusinessFlow §4, CR-13 [AI đề xuất tên quyền] |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất]. Thông điệp theo SRS; câu không có ở SRS đánh dấu [AI đề xuất].

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| `FromDate` hoặc `ToDate` trống hoặc sai dạng | DATE_INVALID | "Ngày không hợp lệ"; không tải danh sách |
| `ToDate` nhỏ hơn `FromDate` | RANGE_INVALID | "Đến ngày phải không nhỏ hơn Từ ngày" |
| Khoảng ngày quá 92 ngày | RANGE_TOO_LONG | "Khoảng ngày tối đa 92 ngày" |
| Cỡ trang trên 100 (gọi thẳng API) | PAGE_SIZE_INVALID | Từ chối [AI đề xuất] |
| Loại cảnh báo ngoài sáu giá trị | TYPE_INVALID | Từ chối, không tải [AI đề xuất] |
| Cảnh báo của khách sạn khác hoặc không còn | NOT_FOUND | "Dữ liệu không tồn tại" |
| Sửa hoặc xoá dòng cảnh báo (kể cả gọi thẳng API) | NOT_SUPPORTED | Từ chối, dòng không đổi |
| Đánh dấu đã xem khi không có cảnh báo mới | NOTHING_TO_MARK | Nút khoá; gọi thẳng API vẫn đặt `LastSeenAt` (không lỗi) [AI đề xuất] |
| Sự kiện EV-13, EV-14, EV-23, EV-10, EV-32 mà khách sạn không có quy tắc hoạt động | KHONG_CO_QUY_TAC | Không phải lỗi: ghi Skipped, không cảnh báo hiển thị |
| EV-14 chênh lệch 0, EV-10 `WarningCount` 0, EV-32 mã lý do khác `HET_PHONG` | (không phải lỗi) | Không ghi dòng nào, kể cả khi thiếu quy tắc |
| EV-13, EV-14, EV-32 không đọc được dữ liệu để dựng nội dung (tên sản phẩm, tên kho, loại phòng khác khách sạn) | KHONG_DOC_DUOC_DU_LIEU | Ghi Failed kênh Internal; hiện "Lỗi dựng nội dung"; không tự thử lại; không chiếm khoá cảnh báo thật |
| EV-23 mang mã nguyên nhân ngoài ba giá trị hoặc trống | (không phải lỗi) | Xử lý như `LOI_KHAC`, vẫn tạo cảnh báo |
| Sự kiện giao lại hoặc phát lặp cùng khoá | (không phải lỗi) | Không ghi dòng mới nhờ `DedupKey` |
| Phong bì sự kiện thiếu `HotelId` | ENVELOPE_INVALID | Bỏ qua, ghi lỗi hệ thống, không ghi nhật ký |

## Phạm vi dữ liệu & quyền
- Quản lý khách sạn thấy cảnh báo của khách sạn đang mở, không thấy khách sạn khác (A-10, INV-05); huy hiệu và mốc "đã xem" riêng từng người dùng và từng khách sạn.
- Quyền theo `Controller/Action` ở SSO (A-09): chức năng ở §4 nên tên quyền là [AI đề xuất] `NotificationAlert/Index`, `NotificationAlert/MarkSeen` (R-14-06-28); không có key, không có hành động `EProcessLogAction`. Việc tạo cảnh báo do hệ thống (K73) không cần quyền.
- Nội dung cảnh báo chỉ gồm dữ liệu vận hành (tên hiển thị người dùng vận hành của core, số liệu, tên sản phẩm, kho, loại phòng, khách sạn), không có dữ liệu cá nhân của khách (R-14-06-4).

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `NotificationLog` | INSERT | `HotelId`, `TriggerCode`, `Channel` (luôn 2), `TemplateId`, `Status` (Sent hoặc Failed), `ReasonCode` (Failed `KHONG_DOC_DUOC_DU_LIEU`, hoặc Skipped `KHONG_CO_QUY_TAC`, `DA_DOI_TRANG_THAI`), `RenderedSubject`, `RenderedBody`, `IsHighAlert`, `DedupKey`, `SourceEventId`, `AttemptNo`, `CreatedDate` — một dòng mỗi cảnh báo qua khung gửi của F-14-04 |
| `NotificationLog` | SELECT | `Id`, `HotelId`, `TriggerCode`, `Channel`, `Status`, `ReasonCode`, `RenderedSubject`, `RenderedBody`, `IsHighAlert`, `CreatedDate` (lọc `HotelId`, `Channel` = Internal, `CreatedDate`, `TriggerCode`, `IsHighAlert`); tìm cảnh báo cùng `DedupKey` |
| `NotificationAlertSeen` | SELECT | `HotelId`, `UserId`, `LastSeenAt` — mốc của người dùng để tính huy hiệu |
| `NotificationAlertSeen` | INSERT | `HotelId`, `UserId`, `LastSeenAt` — lần đầu người dùng bấm `Đánh dấu đã xem` ở khách sạn đó |
| `NotificationAlertSeen` | UPDATE | `LastSeenAt` — các lần bấm sau; ghi đè được, không có cột kiểm toán |
| `NotificationScheduleState` | SELECT | `HotelId`, `TriggerCode`, `DaySkipSince` — điều kiện dải thông tin "chưa đóng ngày" |
| `NotificationRule` | SELECT | `Id`, `HotelId`, `TriggerCode`, `Channel`, `TemplateId`, `IsActive` — quy tắc Internal hoạt động của loại cảnh báo |
| `NotificationTemplate` | SELECT | `Id`, `HotelId`, `Subject`, `BodyTemplate`, `IsActive` — dựng tiêu đề và nội dung |
| `NotificationHotelSetting` | SELECT | `ScanIntervalMinutes` — ngưỡng hai chu kỳ của dải thông tin |
| `Hotel` | SELECT | `Id`, `Name` — biến `{{HotelName}}` |
| `TimeSystem` | SELECT | `HotelId`, `Date` — ngày hệ thống cho khoá EV-13, EV-32 và `{{BusinessDate}}` |
| `Product` | SELECT | `Id`, `HotelId`, `Name` — biến `{{ProductName}}` của EV-13 |
| `Warehouse` | SELECT | `Id`, `HotelId`, `Name` — biến `{{WarehouseName}}` của EV-13 |
| `RoomType` | SELECT | `Id`, `HotelId`, `Name` — biến `{{RoomTypeName}}` của EV-32; kiểm cùng khách sạn |
| `Reservation` | SELECT | `Id`, `HotelId`, `BookingReference`, `HoldUntil`, `IsHold` — biến của `HOLD_UNTIL` |

Không ghi `adm.Log` (R-14-06-26). Sự kiện EV-10, EV-13, EV-14, EV-23, EV-32 nhận qua hàng đợi nhận của lõi [chờ A-55]; chưa có bảng `EventInbox` ở PMS. Việc quét, phát EV-17 và xử lý `HOLD_UNTIL` thuộc F-14-05; khung gửi và ghi dòng nhật ký thuộc F-14-04.

## Giao diện
[dev duyệt 2026-11-21] (Q-70, theo mặc định: chấp nhận các điểm đề xuất và điểm chung ở decisions.md; A-81) Căn cứ: loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`list`, `detail-dialog` trong `fe-ui-catalog.yaml`; `ux/kinds/list.md` mục L1, L4, L5, L6; `detail-dialog.md`); cột, bộ lọc, nút và thông điệp lấy từ bảng Hành động, Trường dữ liệu và Luồng của SRS (`04_F06_canh-bao-van-hanh-noi-bo`). **SRS chỉ mô tả bằng chữ, không có mockup**, nên bố cục chi tiết là thiết kế mới của AI (D10). Phần tạo cảnh báo (K73) là thuần BE, không có giao diện. Hai thứ khung chưa có tiền lệ sống ghi "chưa kiểm": huy hiệu số trên tab của hàng tab module, và dải thông tin `g-note` trên đầu lưới `list`. Màn xem (D11): SRS đòi "bấm một dòng để xem đủ nội dung" nên có hộp M2.

**Ghi chú 2026-11-29 (A-101) — đổi so với bản đã duyệt, chưa hỏi lại dev, sẽ hỏi ở phỏng vấn #45:** tab "Nhà cung cấp" ở hàng tab của module không còn (F-14-03 nay là trang tham số gửi); mẫu và quy tắc tạo cảnh báo là của khách sạn đang mở, không còn mẫu hay quy tắc chung.

**Màn và luồng.** M1 Cảnh báo vận hành (`list`, chỉ đọc) đứng ở hàng tab của module (cùng F-14-01…F-14-06), kèm huy hiệu "N" ở tab. Bấm đúp một dòng hoặc nút `Xem` ở cột tác vụ → M2 Nội dung cảnh báo (`detail-dialog`, `dialog-md`, footer chỉ `Đóng`, chỉ đọc, không có hành động xử lý). `Đánh dấu đã xem` và `Làm mới` ở thanh nút của M1, không mở hộp (không xác nhận vì không phá huỷ và vô hại). Không có nút Thêm, Sửa, Xoá, Xuất Excel, Nhập Excel.

**M1 — Cảnh báo vận hành.**
- Đầu trang: hàng tab của module; huy hiệu "N cảnh báo mới" (tối đa "99+", chỉ hiện khi lớn hơn 0) cạnh tên tab và nhắc lại ở thanh nút; bên phải `Đánh dấu đã xem` (chính; khoá khi N bằng 0 hoặc đang xử lý) và `Làm mới` (biểu tượng).
- **Dải thông tin** (`g-note` tông thông tin, đứng giữa hàng tab và lưới, chỉ khi thoả R-14-06-27): "Khách sạn chưa đóng ngày [dd/MM/yyyy]: nhắc Check-in, nhắc Check-out và chúc mừng sinh nhật chưa được gửi". Không phải dòng cảnh báo, không có nút.
- Hàng chip lọc nhanh bên phải (L1): chip "Cảnh báo cao" (kèm số đếm, sáng khi đang lọc) và nút "Xóa bộ lọc (n)" khi có bộ lọc ngoài mặc định.
- Lưới (STT + 5 cột): Thời điểm (dd/MM/yyyy HH:mm; dòng MỚI, tức `CreatedDate` sau `LastSeenAt` của người dùng, có chấm xanh đứng trước và chữ đậm) · Loại cảnh báo (pill xám có biểu tượng: "Tồn kho âm", "Đóng ngày lỗi", "Đóng ngày có cảnh báo", "Ca đóng có chênh lệch", "Đơn kênh hết phòng", "Sắp hết hạn giữ phòng") · Mức (pill có viền, cột màu mạnh DUY NHẤT: "Cao" đỏ khi `IsHighAlert`; "Lỗi dựng nội dung" cam với dòng Failed; trống với dòng thường) · Tiêu đề (`RenderedSubject`; dòng Failed hiện "Không dựng được nội dung cảnh báo") · cột tác vụ `Xem`. Chữ bị cắt có `title`.
- Hàng tìm ở tiêu đề cột (L4): Thời điểm (khoảng ngày, BẮT BUỘC, mặc định 7 ngày, "Xóa bộ lọc" về lại 7 ngày; lỗi đúng câu của R-14-06-19), Loại cảnh báo (chọn nhiều, sáu giá trị). Sắp xếp mặc định Thời điểm giảm dần; phân trang 50 dòng (tối đa 100).
- Trạng thái: rỗng chưa có dữ liệu "Chưa có cảnh báo nào trong khoảng ngày này"; rỗng do lọc: câu riêng + "Xóa bộ lọc"; lỗi tải: "Thử lại". Huy hiệu và dải theo L6: luôn vẽ đủ cấu trúc, mặc định "0", điền khi có kết quả, không nhảy bố cục.

**M2 — Nội dung cảnh báo (`dialog-md`).** `ct-info` bố cục `table` có viền, hai cột (không quá 8 trường): Loại cảnh báo · Mức (pill dùng CHUNG ô với lưới) · Thời điểm · Tiêu đề · Nội dung (`g-text-block`, chữ dài nhiều dòng, có sao chép). Dòng Failed: Nội dung hiện "Không dựng được nội dung vì không đọc được dữ liệu cần thiết. Sự kiện sau cùng khoá vẫn tạo cảnh báo bình thường." Footer chỉ `Đóng`.

**Hình phác (M1).**
```
 [Mẫu][Quy tắc][Nhà cung cấp][Nhật ký gửi][Tác vụ lịch][Cảnh báo (3)]        [Đánh dấu đã xem] [↻]
 (i) Khách sạn chưa đóng ngày 20/11/2026: nhắc Check-in, nhắc Check-out và chúc mừng sinh nhật chưa được gửi
 ( Cảnh báo cao 1 )                                                          [Xóa bộ lọc (1)]
 STT Thời điểm        Loại cảnh báo          Mức                 Tiêu đề
  1  ● 21/11 09:40    Đóng ngày có cảnh báo  [Cao]               Đóng ngày có cảnh báo: Khách sạn Mẫu ngày 20/11/2026   [Xem]
  2  ● 21/11 09:10    Tồn kho âm                                 Tồn kho âm: Nước suối tại Kho chính                    [Xem]
  3    20/11 17:00    Sắp hết hạn giữ phòng                      Sắp hết hạn giữ phòng: BK-2026-00012                   [Xem]
```

**Điểm cần dev quyết** (dev đã duyệt cả bảng theo mặc định 2026-11-21, A-81)
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-14-06-1 | M1 là `list` chỉ đọc ở hàng tab của module, mới nhất trước, đúng chữ SRS "danh sách cảnh báo" | Màn tổng quan dạng thẻ (dashboard) gom theo loại: đẹp hơn nhưng ngoài SRS và cần endpoint đếm theo loại |
| UI-14-06-2 | Huy hiệu số cảnh báo mới đặt cạnh tên tab F-14-06 của hàng tab module và nhắc lại ở thanh nút; chưa kiểm khung hàng tab có huy hiệu số (SRS: "mục M14-F06 trong ứng dụng hiện huy hiệu") | Chỉ hiện ở thanh nút trong màn (người ở màn khác không thấy cảnh báo mới); huy hiệu ở menu chính của ứng dụng (cần việc của lõi, hỏi dev) |
| UI-14-06-3 | Dòng mới (sau `LastSeenAt` của người dùng) có chấm xanh và chữ đậm để dễ nhận (SRS không nêu cách nhận biết) | Không đánh dấu dòng, chỉ có số huy hiệu; hoặc tô nền cả dòng (hai cột màu, trái luật) |
| UI-14-06-4 | `Đánh dấu đã xem` là nút ở thanh nút, không hộp xác nhận (vô hại, không phá huỷ); sau khi bấm huy hiệu về 0 và dòng hết đậm tại chỗ | Tự đánh dấu khi mở màn hoặc cuộn hết danh sách (ngoài SRS, mất mốc nếu mở nhầm); thêm hộp xác nhận (thừa) |
| UI-14-06-5 | Hộp tick "Chỉ cảnh báo cao" của SRS thành chip lọc nhanh "Cảnh báo cao" ở hàng chip bên phải (L1), kèm đếm | Giữ hộp tick đúng chữ SRS ở đầu lưới (ô lọc riêng ngoài lưới, gần trái L4); thêm chip cho từng loại cảnh báo (nhiều chip) |
| UI-14-06-6 | Dải "chưa đóng ngày" là `g-note` tông thông tin giữa hàng tab và lưới, một dải cho khách sạn đang mở (chưa kiểm vị trí này trong khung `list`) | Dải trong thanh nút bên phải; hoặc dải nằm trong hộp riêng bấm từ huy hiệu |
| UI-14-06-7 | Bấm đúp dòng mở hộp M2 `dialog-md` chỉ đọc (L5), không mở rộng dòng tại chỗ hay khối dưới lưới | Mở rộng dòng tại chỗ (cấm ở L5); chỉ hiện tiêu đề, bỏ hộp (mất nội dung `RenderedBody`) |
| UI-14-06-8 | Không có Xuất Excel, Nhập Excel, Lịch sử, Thêm, Sửa, Xoá (SRS: "Không xuất file, không in"; chức năng chỉ đọc; cần dev duyệt ngoại lệ `listStandard.exclude` kèm dòng ở `decisions.md`) | Thêm Xuất Excel danh sách cảnh báo (ngoài SRS, thêm endpoint `Export` và quyền riêng) |
| UI-14-06-9 | Nội dung cảnh báo là chữ thuần, KHÔNG có liên kết sang báo cáo Night Audit, ca, kho, đơn kênh (SRS: "xem chi tiết ở báo cáo Night Audit", không nêu liên kết) | Thêm liên kết "Mở" theo loại (đòi đối tượng đích và quyền xem ở module khác, ngoài phạm vi MOD-14) |
| UI-14-06-10 | Cột Mức là cột màu mạnh DUY NHẤT: "Cao" đỏ, "Lỗi dựng nội dung" cam; Loại cảnh báo là pill xám có biểu tượng | Tô theo nhóm loại cảnh báo (nhiều màu mạnh trên một dòng, trái luật `list.md`) |
| UI-14-06-11 | Khoảng ngày là ô lọc của cột Thời điểm, bắt buộc, mặc định 7 ngày (`defaultTimeWindow`); "Xóa bộ lọc" về lại 7 ngày chứ không mở cả bảng | Ô lọc ngày riêng ngoài lưới đúng chữ SRS (trái L4); mặc định hôm nay |

## Còn mở
- Giao diện: dev đã duyệt theo mặc định ngày 2026-11-21 (A-81) (đợt 5 MOD-14). Điểm khung chưa kiểm: UI-14-06-2 (huy hiệu số trên tab), UI-14-06-6 (dải `g-note` trên lưới `list`).
- **Tệp luồng §3 và §4** (luật E4, dev quyết): K73 ở §3 chỉ liệt kê F-14-04 · F-14-05 mà tạo cảnh báo vận hành nội bộ là nguồn kích hoạt thứ ba của K73 và SRS giao việc đó cho chức năng này; §4 ghi F-14-06 "xem, đánh dấu đã xem". Tệp này nhận phần quy tắc tạo cảnh báo của SRS (R-14-06-4 đến R-14-06-17) và nêu K73 nhưng KHÔNG thêm key; dev quyết có thêm F-14-06 vào cột "Chức năng" của K73 hay giữ như hiện tại. Tệp luồng §2.11 ghi "K73 gom ba nguồn kích hoạt (A-23)" nhưng A-23 là quyết định của luồng 2; quyết định đúng là A-50.
- **OQ-M14-020** (phần a, b còn mở; phần c đã đóng): cảnh báo EV-14 nêu mã ca, tên hiển thị người dùng của core (ĐỔI 2026-12-23, NotificationLog #26; trước là mã, không tra tên) và chênh lệch có dấu; đang theo mặc định (R-14-06-9). Phần (a) (EV-20 có gửi mọi loại sửa không) thuộc F-14-02.
- **OQ-M14-025**: cảnh báo EV-10 không có ngưỡng cấu hình (báo khi `WarningCount` lớn hơn 0), nội dung không có chi tiết từng kiểm; khách sạn không muốn nhận thì tắt quy tắc của mình (R-14-06-10, A-101).
- **OQ-M14-026**: cột `NotificationLog.IsHighAlert` và mẫu `TPL_NIGHT_AUDIT_WARNING_ALERT_INTERNAL` do người viết SRS thêm để thực hiện "đánh dấu cảnh báo cao" của hợp đồng 0.4.10; mục 2.3 của hợp đồng không liệt kê cột này (R-14-06-11).
- **OQ-M14-027**: EV-32 chỉ tạo cảnh báo với `HET_PHONG` (các mã lý do khác không), chống báo lặp theo (loại phòng, ngày đầu tiên thiếu, ngày hệ thống); muốn báo lại khi số phòng thiếu tăng hoặc theo cửa sổ giờ thì thêm cột sau (CR-01). EV-32 chỉ có khi MOD-16 hoạt động (giai đoạn 2, A-05).
- **OQ-M14-034**: huy hiệu theo người dùng bằng bảng `NotificationAlertSeen` đảo câu "không có trạng thái đã xem" của OQ-M14-009; dev xác nhận. `UserId` là mã người dùng của core (số nguyên, không khoá ngoại).
- **OQ-M14-039**: dòng Failed của kênh Internal hiện ở màn xem với nhãn "Lỗi dựng nội dung", không tự thử lại, không chiếm khoá cảnh báo thật (R-14-06-15).
- **OQ-M14-046**: dải thông tin "chưa đóng ngày" và ngưỡng hai chu kỳ quét (R-14-06-27) do người viết SRS đề xuất; muốn cảnh báo Internal mỗi ngày một lần thì thêm một loại thông báo ở cuối danh mục (CR-02).
- Sự kiện EV-10, EV-13, EV-14, EV-23, EV-32 nhận qua hàng đợi nhận của lõi [chờ A-55]; chưa có bảng `EventInbox` ở PMS. Tên quyền `NotificationAlert/Index`, `NotificationAlert/MarkSeen` và các mã lỗi ở bảng Ngoại lệ là [AI đề xuất], chốt ở GĐ 6.
- BR-M14-072 và BR-M14-095 nói đọc tên sản phẩm, kho, loại phòng qua khung nhìn VW-07: PMS chưa có khung nhìn, chức năng đọc trực tiếp `Product`, `Warehouse`, `RoomType`, `Hotel`; chốt ở GĐ 6.
- Cảnh báo "nhà cung cấp lỗi liên tiếp" (loại thứ mười lăm, OQ-M14-032 ở F-14-03; cấu hình nhà cung cấp nay ở lõi, A-101) chưa thêm ở giai đoạn 1; thêm một loại ở cuối danh mục khi cần (CR-02).
