---
id: F-14-01
name: Mẫu thông báo
module: Notification
module_no: 14
actor: QUAN_TRI — Quản trị viên
trang_thai: de-xuat
ma: chua-sinh
sources: [16_NEW_BusinessFlow §4 §2.11 §2.12, doc/modules/MOD-14_thong-bao-tu-dong/04_F01_mau-thong-bao.md, doc/modules/MOD-14_thong-bao-tu-dong/01_quy-tac-chung.md, doc/modules/MOD-14_thong-bao-tu-dong/05_du-lieu.md, A-09, A-10, A-18, A-49, A-51, A-55, A-56, A-59, A-60, A-64, A-67, A-68, A-74, Q-57, Q-69, Q-70, DC-07, DC-12, DC-14, CR-10, EV-18, INV-05, OQ-M14-001, OQ-M14-010, OQ-M14-011, OQ-M14-012, OQ-M14-022, OQ-M14-026, OQ-M14-028, OQ-M14-036, OQ-M14-040, OQ-M14-041, OQ-M14-050, OQ-M14-051]
tables:
  - sql-table/NotificationTemplate.sql | doc-ghi
  - sql-table/NotificationRule.sql | doc-ghi
  - sql-table/NotificationLog.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
enums: [ENotificationChannel, ENotificationTriggerCode]
open: [OQ-M14-001, OQ-M14-010, OQ-M14-011, OQ-M14-012, OQ-M14-022, OQ-M14-026, OQ-M14-028, OQ-M14-036, OQ-M14-040, OQ-M14-041, OQ-M14-050, OQ-M14-051, Q-69, Q-70, Q-73]
---

# F-14-01 — Mẫu thông báo

## Mục tiêu
Quản lý mẫu nội dung thông báo (tiêu đề và thân thông báo có biến `{{Tên}}`) cho từng loại thông báo (`TriggerCode`, mười bốn loại) và từng kênh (`Channel`: Email, SMS, Internal). Mẫu dùng chung cho mọi khách sạn (`HotelId` trống) hoặc riêng của một khách sạn tự tuỳ biến. Thao tác gồm xem, thêm, sửa, xoá, xem trước và tạo bản riêng từ mẫu chung.

Chức năng ở §4 của tệp luồng (cấu hình, tác nhân Quản trị viên `QUAN_TRI`), KHÔNG phải key quy trình (A-51): không đổi trạng thái hồ sơ nào, không có hành động nhật ký `EProcessLogAction`. Ngoài ra bộ mẫu chung mặc định (mười bảy mẫu) do hàm khởi tạo của máy chủ BỔ SUNG khi MOD-14 nhận EV-18 ở bước tạo khách sạn (key K77 ở luồng 12, chức năng F-02-01); điểm nối này ghi ở Còn mở.

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO và có vai trò Quản trị viên (quyền theo `Controller/Action` ở SSO, A-09; luồng phẳng D12: vai trò quản trị có tất cả quyền).
- Khi vào chức năng người dùng chọn MỘT phạm vi: Chung (`HotelId` trống) hoặc khách sạn đang mở (A-10); chọn rồi không đổi, muốn đổi phải thoát ra và vào lại (BR-M14-001). Phạm vi Chung không yêu cầu chọn khách sạn.
- Tạo bản riêng từ mẫu chung chỉ làm được ở phạm vi một khách sạn và khi có ít nhất một mẫu chung.
- Xem trước không cần dữ liệu thật: dùng giá trị xem trước cố định của từng biến.
- Đếm tham chiếu khi xoá và khi tắt mẫu dùng hàm đếm của nền tảng (DC-12).
- Hàm khởi tạo bộ chung nhận EV-18 qua outbox / inbox dùng chung ở lõi [chờ A-55]; chưa có thì bộ chung nạp bằng cách chạy hàm một lần (xem Còn mở).

## Luồng chính
**Xem danh sách mẫu** (M14-F01-VIEW)
1. Người dùng mở chức năng và chọn phạm vi: hệ thống hiện trang đầu (50 dòng) của phạm vi, ngày tạo mới nhất trước.
2. Tìm theo `Code`, `Name` hoặc `Subject` chứa chuỗi nhập; lọc theo Loại thông báo, Kênh, Trạng thái (Tất cả, Hoạt động, Ngừng hoạt động); đổi trang, đổi số dòng (tối đa 100) hoặc bấm tiêu đề cột: máy chủ trả trang mới kèm tổng số dòng.

**Thêm mẫu** (M14-F01-ADD)
1. Bấm Thêm mới: hộp thoại trống, công tắc Hoạt động bật, `HotelId` là phạm vi đã chọn.
2. Chọn `TriggerCode` rồi `Channel`: danh sách `Channel` chỉ còn kênh cho phép của loại; danh sách biến cho phép hiện theo loại; ô `Subject` khoá khi chọn SMS.
3. Nhập `Code`, `Name`, `Subject`, `BodyTemplate`; bấm Xem trước nếu cần; biểu tượng hợp lệ báo đủ / thiếu; nút Lưu khoá khi form chưa hợp lệ hoặc đang xử lý.
4. Bấm Lưu: máy chủ chuẩn hoá `Code`, kiểm trùng mã, độ dài, biến hợp lệ; mẫu nhắc và tiếp thị thiếu `{{OptOutText}}` thì hiện cảnh báo và chờ xác nhận. Có lỗi thì hiện dưới ô sai, giữ hộp thoại, không ghi.
5. Hợp lệ: ghi mẫu (`HotelId` theo phạm vi), điền `CreatedDate` / `CreatedUser`, lõi ghi nhật ký cùng giao dịch; đóng hộp thoại và nạp lại danh sách.

**Sửa mẫu** (M14-F01-EDIT)
1. Bấm Sửa trên một dòng: hệ thống nạp lại mẫu mới nhất theo `Id` kèm `RowVersion` rồi mở hộp thoại; mẫu không còn hoặc thuộc khách sạn khác thì báo "Dữ liệu không tồn tại"; `Code`, `TriggerCode`, `Channel` chỉ đọc.
2. Đổi trường, bấm Lưu: kiểm như khi thêm, loại trừ chính mẫu; so `RowVersion` đã nạp với giá trị hiện tại.
3. Mẫu chung (`HotelId` trống): hiện cảnh báo "Mẫu chung: thay đổi áp dụng cho mọi khách sạn đang dùng mẫu này" và chờ xác nhận. Tắt mẫu đang được quy tắc hoạt động tham chiếu: hiện cảnh báo nêu số quy tắc và chờ xác nhận. Từ chối thì giữ hộp thoại.
4. Hợp lệ và đã xác nhận: ghi, điền `UpdatedDate` / `UpdatedUser`; lõi ghi nhật ký mỗi trường đổi; đóng hộp thoại và nạp lại danh sách.

**Xoá mẫu** (M14-F01-DELETE)
1. Bấm Xoá trong hộp thoại sửa: hệ thống kiểm `IsActive` rồi đếm tham chiếu (`NotificationRule`, `NotificationLog` theo `TemplateId`).
2. Mẫu đang hoạt động hoặc còn tham chiếu: chặn, hiện thông điệp tương ứng, không xoá.
3. Không bị chặn: hộp thoại xác nhận (mẫu chung thuộc bộ mặc định có thêm dòng cảnh báo sẽ được tạo lại); xác nhận thì xoá thật, lõi ghi nhật ký, đóng hộp thoại, nạp lại danh sách; từ chối thì giữ hộp thoại sửa.

**Xem trước** (M14-F01-PREVIEW)
1. Bấm Xem trước trong hộp thêm hoặc sửa (khoá khi `TriggerCode`, `Channel` hoặc `BodyTemplate` chưa nhập): hệ thống kiểm biến hợp lệ như khi lưu.
2. Có biến sai: hiện lỗi như khi lưu, không dựng. Hợp lệ: hiện `Subject` và nội dung với giá trị xem trước của từng biến; không gửi, không ghi nhật ký gửi, không đọc dữ liệu thật.

**Tạo bản riêng từ mẫu chung** (M14-F01-COPY_SHARED)
1. Ở phạm vi một khách sạn bấm Tạo bản riêng từ mẫu chung: hộp thoại liệt kê mẫu chung đang có (cột `Code`, `Name`, `TriggerCode`, `Channel`).
2. Chọn một mẫu rồi bấm Tạo: hệ thống kiểm khách sạn chưa có mẫu cùng `Code`; đã có thì chặn "Khách sạn đã có mẫu mã [Code]".
3. Chưa có: ghi mẫu mới (`HotelId` là khách sạn đang chọn, `IsActive` true), lõi ghi nhật ký; mở hộp thoại sửa mẫu mới. Mẫu mới chưa ảnh hưởng thông báo cho tới khi một quy tắc riêng của khách sạn (F-14-02) trỏ tới nó.

**Bổ sung bộ mẫu chung mặc định** (Hệ thống, không có người thao tác)
1. MOD-14 nhận EV-18 (khách sạn được tạo) không đồng bộ, sau commit của giao dịch tạo khách sạn; hoặc chạy hàm khởi tạo một lần cho phạm vi chung khi triển khai bản mới.
2. Với mỗi dòng của bảng dữ liệu khởi tạo (mười bảy mẫu): tìm mẫu chung theo `Code`; thiếu thì tạo, đã có thì KHÔNG sửa. Phần quy tắc chung đi kèm làm cùng hàm (F-14-02).
3. Không tạo mẫu, quy tắc hay cấu hình nhà cung cấp riêng cho khách sạn mới.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-14-01-1 | `HotelId` của mẫu trống là mẫu chung dùng cho mọi khách sạn, có giá trị là mẫu riêng của khách sạn đó; không đổi sau khi tạo. Người dùng chọn phạm vi Chung hoặc khách sạn đang mở MỘT lần khi vào, chọn rồi không đổi. Máy chủ đối chiếu `HotelId` của bản ghi với `HotelId` của lệnh và từ chối khi sai, kể cả gọi thẳng API; mẫu của khách sạn khác với khách sạn đang chọn coi như không tìm thấy, cùng thông điệp "Dữ liệu không tồn tại". Ngoại lệ bản dùng chung của INV-05: mọi khách sạn được đọc dòng `HotelId` trống cùng dòng của khách sạn mình, và chỉ ghi dòng trống khi phạm vi là Chung. | BR-M14-001, INV-05, D13, D89, A-10 |
| R-14-01-2 | `Code` bắt buộc: máy chủ bỏ khoảng trắng hai đầu và đổi sang chữ hoa trước khi kiểm; chỉ gồm chữ hoa A đến Z, số 0 đến 9 và gạch dưới, từ 1 đến 50 ký tự; trống hoặc sai thì từ chối "Mã không được trống, tối đa 50 ký tự, chỉ gồm chữ hoa, số, gạch dưới" dưới ô `Code`. `Code` KHÔNG đổi khi sửa vì hàm khởi tạo tìm mẫu theo `Code` (đổi sẽ tạo bản trùng). | BR-M14-008, BR-M14-106 |
| R-14-01-3 | `Code` duy nhất theo (`HotelId`, `Code`), không phân biệt hoa thường, bỏ khoảng trắng đầu và cuối, tính cả mẫu không hoạt động; các mẫu chung là một phạm vi, mẫu của mỗi khách sạn là một phạm vi; mẫu chung và mẫu của một khách sạn được cùng `Code`. Trùng thì từ chối "Mã đã tồn tại" dưới ô `Code`, không ghi. Chỉ mục duy nhất `UX_NotificationTemplate_HotelId_Code` là chốt cuối ở CSDL. | BR-M14-008, CR-10, NotificationTemplate.sql |
| R-14-01-4 | `Name` bắt buộc, tối đa 200 ký tự, bỏ khoảng trắng đầu và cuối trước khi kiểm; `Name` KHÔNG duy nhất (hai mẫu khác kênh được cùng tên). | BR-M14-009, NotificationTemplate.sql |
| R-14-01-5 | `TriggerCode` bắt buộc, một trong mười bốn loại thông báo (enum `ENotificationTriggerCode`); chọn khi thêm và KHÔNG đổi khi sửa vì quy tắc và nhật ký gửi dựa vào giá trị này. Danh mục loại (tên tiếng Việt, nhóm, kênh cho phép) là dữ liệu cố định ở mã; thêm loại mới là thêm cuối danh mục kèm nới `CK_NotificationTemplate_TriggerCode` bằng script migration. | BR-M14-005, BR-M14-010, CR-02, CR-11, Q-69 |
| R-14-01-6 | `Channel` bắt buộc, 0 Email, 1 SMS, 2 Internal (enum `ENotificationChannel`), PHẢI thuộc kênh cho phép của `TriggerCode` theo bảng "Danh mục loại thông báo": `EV-12` và `EV-20` chỉ Email; sáu loại vận hành (nhóm Vận hành) chỉ Internal; các loại còn lại Email hoặc SMS. Sai thì chặn lưu "Loại thông báo này không dùng kênh đã chọn"; lệnh gọi thẳng API bị từ chối cùng thông điệp. `Channel` KHÔNG đổi khi sửa. `CK_NotificationTemplate_TriggerCode_Channel` là lưới an toàn ở CSDL. | BR-M14-004, BR-M14-010, NotificationTemplate.sql |
| R-14-01-7 | `Subject`: bắt buộc, tối đa 200 ký tự, một dòng, không có ký tự xuống dòng hay ký tự điều khiển khi `Channel` là Email hoặc Internal (Internal dùng làm tiêu đề cảnh báo); khi SMS ô bị khoá và PHẢI để trống, lưu là NULL chứ không là chuỗi rỗng. Sai thì từ chối "Tiêu đề không được trống, không xuống dòng, tối đa 200 ký tự". `CK_NotificationTemplate_Subject` là lưới an toàn. | BR-M14-011, BR-M14-106, NotificationTemplate.sql |
| R-14-01-8 | `BodyTemplate` bắt buộc, văn bản thuần (không HTML, thẻ HTML lưu nguyên văn, không kiểm); đếm theo ký tự Unicode; tối đa 20000 ký tự khi Email, 500 khi SMS, 2000 khi Internal; trống hoặc vượt thì khoá nút Lưu và hiện "Nội dung không được trống và tối đa [N] ký tự". Giới hạn độ dài còn chờ OQ-M14-012 nên chỉ máy chủ kiểm; CSDL chỉ có `CK_NotificationTemplate_BodyTemplate` (không rỗng). Một ngôn ngữ do khách sạn viết, không đa ngôn ngữ. | BR-M14-012, BR-M14-106, OQ-M14-012 |
| R-14-01-9 | Mọi biến dạng `{{Tên}}` trong `Subject` và `BodyTemplate` PHẢI nằm trong danh sách biến cho phép của `TriggerCode` (bảng "Biến cho phép" của SRS mục 3); tên biến phân biệt hoa thường, không cho khoảng trắng trong ngoặc; `{{` không có `}}` đóng và `}}` đứng riêng bị chặn cùng thông điệp. Có biến sai thì chặn lưu "Mẫu có biến không hợp lệ: [danh sách biến sai]". Danh sách biến theo loại là dữ liệu cố định ở mã, không lưu ở bảng [AI đề xuất]. | BR-M14-013, BR-M14-106, AC-M14-015 |
| R-14-01-10 | Danh sách biến cho phép KHÔNG có biến số giấy tờ (CCCD, hộ chiếu): mẫu chứa `{{IdentificationCard}}` hoặc biến ngoài danh sách bị chặn lưu; nội dung thông báo và mọi cột của MOD-14 không chứa số giấy tờ của khách. | BR-M14-006, AC-M14-007 |
| R-14-01-11 | Biến `{{BookingTerms}}` chỉ có ở `TriggerCode` `EV-01` và chỉ dùng trong `BodyTemplate` của mẫu kênh Email; nằm ở `Subject`, ở mẫu kênh SMS hoặc ở mẫu của loại khác thì chặn lưu theo R-14-01-9. Mẫu `EV-20` không in điều khoản. | BR-M14-116, OQ-M14-051, AC-M14-178 |
| R-14-01-12 | Biến `{{OptOutText}}` chỉ có ở bốn loại thuộc nhóm nhắc và tiếp thị (`EV-03`, `CHECKIN_REMINDER`, `CHECKOUT_REMINDER`, `BIRTHDAY_GREETING`). Lưu mẫu của bốn loại này mà `BodyTemplate` không có `{{OptOutText}}` thì hiện cảnh báo "Mẫu nhắc và tiếp thị nên có {{OptOutText}} (hướng dẫn từ chối nhận thông báo)" và chỉ lưu sau khi người dùng xác nhận, KHÔNG chặn; các loại khác dùng `{{OptOutText}}` thì chặn theo R-14-01-9. | BR-M14-078, OQ-M14-022, AC-M14-081 |
| R-14-01-13 | `IsActive` mặc định true khi thêm. Tắt một mẫu đang được quy tắc hoạt động (`NotificationRule` có `TemplateId` trỏ mẫu, `IsActive` true) tham chiếu thì CÓ THỂ lưu sau khi hộp cảnh báo nêu số quy tắc hoạt động đang dùng mẫu; từ lúc lưu, thông báo dùng mẫu đó bị bỏ qua với lý do `MAU_KHONG_HOAT_DONG` (xử lý ở F-14-04). | BR-M14-014, AC-M14-016 |
| R-14-01-14 | Xoá mẫu: chặn khi `IsActive` true với "Mẫu đang hoạt động. Ngừng hoạt động trước khi xoá."; chặn khi còn dòng `NotificationRule` hoặc `NotificationLog` tham chiếu `TemplateId` (đếm bằng DC-12) với "Không thể xoá vì đã có N bản ghi khác sử dụng", N là tổng; mẫu chung đếm tham chiếu ở mọi khách sạn theo ngoại lệ bản dùng chung của INV-05 và thông điệp không nêu khách sạn nào; các trường hợp còn lại xoá thật sau hộp thoại xác nhận. | BR-M14-015, DC-12, INV-05, AC-M14-017 |
| R-14-01-15 | Hộp xác nhận xoá một mẫu chung có `Code` thuộc bộ mười bảy mẫu mặc định thêm dòng "Mẫu hoặc quy tắc mặc định sẽ được tạo lại khi có khách sạn mới hoặc khi triển khai bản mới; muốn ngừng dùng hãy tắt hoạt động"; mẫu riêng của khách sạn hoặc mẫu chung không thuộc bộ mặc định không có dòng này. | BR-M14-110, OQ-M14-041, AC-M14-157 |
| R-14-01-16 | Sửa hoặc tắt mẫu chung (`HotelId` trống) hiện cảnh báo "Mẫu chung: thay đổi áp dụng cho mọi khách sạn đang dùng mẫu này" và chỉ lưu sau khi người dùng xác nhận; từ chối thì không ghi. | BR-M14-018, AC-M14-020 |
| R-14-01-17 | Sửa đồng thời: lúc mở sửa, máy chủ nạp lại mẫu kèm `RowVersion`; lúc Lưu so `RowVersion` đã nạp với giá trị hiện tại, lệch thì chặn "Mẫu đã bị người khác sửa, hãy nạp lại" và KHÔNG ghi đè. `RowVersion` là cột nội bộ, không hiển thị, không nhập, đổi sau mỗi lần lưu. | BR-M14-106, AC-M14-123, NotificationTemplate.sql |
| R-14-01-18 | Xem trước dựng `Subject` và `BodyTemplate` đang nhập bằng giá trị xem trước cố định của từng biến (bảng "Nguồn dữ liệu và giá trị xem trước" của SRS mục 3) theo cách định dạng của BR-M14-050 (ngày dd/MM/yyyy, giờ HH:mm); `{{OptOutText}}` và `{{BookingTerms}}` cũng dùng giá trị xem trước cố định, không lấy dữ liệu khách sạn thật. Xem trước KHÔNG đọc dữ liệu thật, KHÔNG gửi, KHÔNG ghi `NotificationLog`; biến sai thì báo lỗi như khi lưu và không dựng. | BR-M14-016, BR-M14-050, AC-M14-018, AC-M14-081 |
| R-14-01-19 | Tạo bản riêng từ mẫu chung chỉ khi phạm vi là một khách sạn: chép `Code`, `Name`, `TriggerCode`, `Channel`, `Subject`, `BodyTemplate` của mẫu chung được chọn thành mẫu mới có `HotelId` là khách sạn đang chọn và `IsActive` true. Khách sạn đã có mẫu cùng `Code` (kể cả không hoạt động) thì chặn "Khách sạn đã có mẫu mã [Code]". Sau khi tạo mở hộp thoại sửa mẫu mới. | BR-M14-017, AC-M14-019 |
| R-14-01-20 | Mẫu riêng chỉ có hiệu lực khi một quy tắc riêng của khách sạn (F-14-02) tham chiếu nó; quy tắc chỉ chọn được mẫu đang hoạt động cùng `TriggerCode`, cùng `Channel`, `HotelId` trống hoặc bằng `HotelId` của quy tắc. Chức năng này không tự gắn mẫu vào quy tắc. | BR-M14-017, BR-M14-022 |
| R-14-01-21 | Giai đoạn 1 không lưu phiên bản cũ của mẫu: sửa tại chỗ; lần thử lại và Gửi lại dựng bằng mẫu hiện hành nên chữ có thể khác lần gửi đầu và không tra lại được nội dung khách đã nhận. | BR-M14-106, OQ-M14-040 |
| R-14-01-22 | Bộ mẫu chung mặc định gồm đúng mười bảy mẫu theo `Code` ở bảng dữ liệu khởi tạo của SRS (`05_du-lieu.md`): bảy mẫu Email (`TPL_BOOKING_CONFIRMED_EMAIL`, `TPL_CHECKIN_REMINDER_EMAIL`, `TPL_WELCOME_CHECKIN_EMAIL`, `TPL_INVOICE_ISSUED_EMAIL`, `TPL_RESERVATION_CANCELLED_EMAIL`, `TPL_BIRTHDAY_GREETING_EMAIL`, `TPL_RESERVATION_CHANGED_EMAIL`), bốn mẫu SMS (`TPL_WELCOME_CHECKIN_SMS`, `TPL_CHECKOUT_REMINDER_SMS`, `TPL_BOOKING_CONFIRMED_SMS`, `TPL_RESERVATION_CANCELLED_SMS`), sáu mẫu Internal (`TPL_STOCK_NEGATIVE_ALERT_INTERNAL`, `TPL_NIGHT_AUDIT_FAILED_ALERT_INTERNAL`, `TPL_SHIFT_DIFFERENCE_ALERT_INTERNAL`, `TPL_HOLD_UNTIL_ALERT_INTERNAL`, `TPL_NIGHT_AUDIT_WARNING_ALERT_INTERNAL`, `TPL_CHANNEL_NO_ROOM_ALERT_INTERNAL`). Mọi mẫu `HotelId` trống, `IsActive` true; `Subject` của mẫu SMS là NULL (SRS viết "-"); `Name`, `Subject`, `BodyTemplate` lấy nguyên văn bảng đó, khách sạn sửa được. Nội dung do người viết SRS soạn. | BR-M14-019, OQ-M14-010, OQ-M14-001, OQ-M14-036, OQ-M14-050, OQ-M14-026, OQ-M14-028 |
| R-14-01-23 | Hàm khởi tạo bộ chung chạy lại được và chỉ BỔ SUNG: tìm mẫu chung theo `Code`; thiếu thì tạo, đã có thì KHÔNG sửa (kể cả nội dung khách sạn đã chỉnh). Chạy ở hai dịp: (a) khi MOD-14 nhận EV-18; (b) một lần cho phạm vi chung khi triển khai bản mới (không đợi EV-18) để thêm mẫu còn thiếu vào CSDL đã có. Chạy nhiều lần cho cùng kết quả, không tạo bản trùng. | BR-M14-019, CR-10, LF-M14-12, AC-M14-021, AC-M14-111 |
| R-14-01-24 | MOD-14 KHÔNG tạo mẫu, quy tắc hay cấu hình nhà cung cấp riêng cho khách sạn mới: khách sạn mới dùng bản chung, chưa cấu hình nhà cung cấp thì thông báo chỉ ghi dòng bỏ qua `KHONG_CO_NHA_CUNG_CAP` (F-14-04). | BR-M14-019, BR-M14-007, LF-M14-12 |
| R-14-01-25 | EV-18 được xử lý SAU commit của giao dịch tạo khách sạn (không đồng bộ): lỗi của MOD-14 KHÔNG làm hỏng hay chặn việc tạo khách sạn; EV-18 chưa xử lý xong thì sự kiện được giao lại và hàm chạy lại được nên không tạo trùng. Khác `TimeSystem` của MOD-11 (nhận EV-18 đồng bộ cùng giao dịch, lỗi thì không tạo khách sạn). Tệp luồng (luồng 12, bước ngoài giao dịch tạo khách sạn) ghi đúng hướng "sau commit, không đồng bộ, lỗi không chặn tạo khách sạn". | BR-M14-007, BR-M14-039, EV-18, F-02-01, Q-57, Q-69, Q-73 [AI đề xuất] |
| R-14-01-26 | Mẫu chung mặc định đã bị xoá thật sẽ được tạo lại ở lần chạy hàm kế tiếp (EV-18 của khách sạn mới hoặc triển khai bản mới); MOD-14 chấp nhận hành vi này và KHÔNG thêm bảng ghi nhận dòng đã tạo; muốn ngừng dùng một mẫu mặc định thì tắt `IsActive` thay vì xoá. | BR-M14-110, OQ-M14-041 |
| R-14-01-27 | Dòng do hàm khởi tạo ghi có `CreatedDate` là giờ UTC+7 lúc chạy, `CreatedUser` = 0 (Hệ thống, `CreatedUser int NOT NULL`) và `UpdatedUser` để trống; hàm KHÔNG sửa bản đã có nên không đổi `UpdatedDate` / `UpdatedUser` của mẫu khách sạn đã chỉnh. Hàm khởi tạo không có người đăng nhập nên không ghi `adm.Log` từng dòng [AI đề xuất]. Khác BR-M14-110 điểm (b) (SRS cho `CreatedUser` trống khi lõi chưa cấp người dùng hệ thống). | A-59, Q-69, BR-M14-110, AC-M14-157 [AI đề xuất] |
| R-14-01-28 | Bốn cột kiểm toán: `CreatedDate`, `CreatedUser` tự điền khi thêm (người đang đăng nhập); `UpdatedDate`, `UpdatedUser` để trống tới lần sửa đầu tiên rồi tự điền ở mỗi lần sửa; người dùng không nhập; giờ UTC+7. | BR-M14-002, BR-M14-003, A-59 |
| R-14-01-29 | Mỗi thêm, sửa, xoá và tạo bản riêng ghi nhật ký thao tác vào `adm.Log` của lõi, cùng giao dịch với dữ liệu: thêm, xoá, tạo bản riêng mỗi lần MỘT dòng thao tác; sửa MỘT dòng cho mỗi trường đổi với `Action` = "trường: cũ → mới" (`Name`, `Subject`, `IsActive`), `ObjectType` / `ObjectId` = chức năng / mẫu, `DepartmentId` = khách sạn (A-56). `Code`, `TriggerCode`, `Channel`, `HotelId` không đổi sau khi tạo nên không có dòng đổi. Xem danh sách và xem trước không ghi nhật ký. | BR-M14-003, A-67, DC-07 |
| R-14-01-30 | Nhật ký của mẫu CHUNG (`HotelId` trống): cột `adm.Log.DepartmentId` là `int NOT NULL` nên ghi 0 (không thuộc khách sạn nào) [AI đề xuất; dev hoặc lõi xác nhận]. | BR-M14-003 (HotelId trống với bản dùng chung), adm.Log, A-67 [AI đề xuất] |
| R-14-01-31 | `BodyTemplate` (tới 20000 ký tự) vượt độ dài cột `Action` của `adm.Log` (1000 ký tự), nên khi `BodyTemplate` đổi chỉ ghi "BodyTemplate: đã đổi", KHÔNG kèm nội dung cũ hay mới (cũng vì giai đoạn 1 không lưu bản cũ của mẫu, R-14-01-21). Mẫu chỉ chứa biến `{{Tên}}` nên nhật ký các trường còn lại không có dữ liệu cá nhân của khách. | adm.Log, A-67, OQ-M14-040 [AI đề xuất] |
| R-14-01-32 | Danh sách phân trang, tìm, lọc và đếm tổng ở máy chủ (DC-14, mặc định 50 dòng, tối đa 100); thứ tự mặc định `CreatedDate` giảm dần rồi `Id` giảm dần; ô tìm khớp khi `Code`, `Name` hoặc `Subject` chứa chuỗi nhập; bộ lọc Loại thông báo, Kênh, Trạng thái (Tất cả, Hoạt động, Ngừng hoạt động). Phạm vi một khách sạn chỉ liệt kê mẫu riêng của khách sạn; mẫu chung chỉ hiện ở hộp "Tạo bản riêng". | BR-M14-001, DC-14, SRS 04_F01 luồng xem danh sách; thứ tự phụ `Id` giảm dần [AI đề xuất] |
| R-14-01-33 | Chức năng thuộc §4 tệp luồng (A-51): thao tác không đổi trạng thái hồ sơ và không có key; Quản trị viên là tác nhân duy nhất (Lễ tân, Quản lý khách sạn không có quyền ở đây; xem nhật ký gửi ở F-14-04). | A-51, A-49, 16_NEW_BusinessFlow §4 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất]. Thông điệp theo SRS; câu không có ở SRS đánh dấu [AI đề xuất].

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| `Code` trống, quá 50 ký tự hoặc sai tập ký tự | CODE_INVALID | "Mã không được trống, tối đa 50 ký tự, chỉ gồm chữ hoa, số, gạch dưới" dưới ô `Code`, không ghi |
| `Code` trùng trong phạm vi | DUPLICATE | "Mã đã tồn tại" dưới ô `Code`, không ghi |
| `Name` trống hoặc quá 200 ký tự | REQUIRED / LENGTH | Khoá nút Lưu; câu độ dài dưới ô [AI đề xuất câu chữ] |
| `Channel` không thuộc kênh cho phép của `TriggerCode` | CHANNEL_NOT_ALLOWED | "Loại thông báo này không dùng kênh đã chọn", không ghi (kể cả gọi thẳng API) |
| `Subject` sai theo kênh (Email, Internal trống hoặc có xuống dòng; SMS có giá trị) | SUBJECT_INVALID | "Tiêu đề không được trống, không xuống dòng, tối đa 200 ký tự"; SMS có `Subject` thì từ chối [AI đề xuất câu chữ] |
| `BodyTemplate` trống hoặc vượt giới hạn của kênh | BODY_INVALID | "Nội dung không được trống và tối đa [N] ký tự", khoá nút Lưu |
| Biến ngoài danh sách, `{{` không đóng, `}}` đứng riêng, biến sai chữ hoa | VARIABLE_INVALID | "Mẫu có biến không hợp lệ: [danh sách biến sai]", không ghi; xem trước cũng báo như vậy |
| Đổi `Code`, `TriggerCode`, `Channel` hoặc `HotelId` khi sửa (gọi thẳng API) | IMMUTABLE_FIELD | Từ chối, không ghi [AI đề xuất tên mã và câu chữ] |
| Sửa khi `RowVersion` đã lệch | CONCURRENT_EDIT | "Mẫu đã bị người khác sửa, hãy nạp lại"; không ghi đè |
| Sửa mẫu chung, tắt mẫu đang được quy tắc dùng, mẫu nhắc thiếu `{{OptOutText}}` mà chưa xác nhận | CONFIRM_REQUIRED | Hiện hộp cảnh báo tương ứng, chỉ ghi sau khi xác nhận; gọi thẳng API không kèm xác nhận thì trả cảnh báo và không ghi [AI đề xuất cách bắt buộc xác nhận ở API] |
| Xoá mẫu đang hoạt động | TEMPLATE_ACTIVE | "Mẫu đang hoạt động. Ngừng hoạt động trước khi xoá." |
| Xoá mẫu còn quy tắc hoặc nhật ký tham chiếu | IN_USE | "Không thể xoá vì đã có N bản ghi khác sử dụng" |
| Tạo bản riêng khi khách sạn đã có mẫu cùng `Code` | TEMPLATE_EXISTS | "Khách sạn đã có mẫu mã [Code]", không ghi |
| Tạo bản riêng ở phạm vi Chung | NOT_ALLOWED | Nút không hiện; gọi thẳng API thì từ chối [AI đề xuất] |
| Mẫu không còn, hoặc thuộc khách sạn khác | NOT_FOUND | "Dữ liệu không tồn tại" |
| Hàm khởi tạo lỗi khi xử lý EV-18 | INIT_FAILED | KHÔNG chặn tạo khách sạn; ghi lỗi hệ thống kèm `EventId`; sự kiện giao lại, hàm chạy lại không tạo trùng [AI đề xuất tên mã] |

## Phạm vi dữ liệu & quyền
- Quản trị viên thấy mẫu của phạm vi đã chọn: phạm vi Chung thấy mẫu `HotelId` trống; phạm vi một khách sạn thấy mẫu riêng của khách sạn đó và đọc được mẫu chung để tạo bản riêng; không thấy mẫu của khách sạn khác (A-10, INV-05).
- Chỉ ghi mẫu chung khi phạm vi là Chung; ghi mẫu riêng chỉ ở khách sạn đang chọn.
- Quyền theo `Controller/Action` ở SSO (A-09): tên gợi ý [AI đề xuất] `NotificationTemplate/Index` (xem), `Create`, `Edit`, `Delete`, `Preview`, `CopyShared`; luồng phẳng cấp tất cả cho vai trò quản trị (D12). Mã truy vết SRS (không dùng làm tên quyền): M14-F01-VIEW, -ADD, -EDIT, -DELETE, -PREVIEW, -COPY_SHARED.
- Hàm khởi tạo EV-18 chạy bằng người dùng hệ thống, không qua kiểm quyền.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `NotificationTemplate` | SELECT | `Id`, `HotelId`, `Code`, `Name`, `TriggerCode`, `Channel`, `Subject`, `BodyTemplate`, `IsActive`, `RowVersion`, `CreatedDate`, `UpdatedDate` (lọc `HotelId` theo phạm vi; hộp "Tạo bản riêng" đọc thêm dòng `HotelId` trống) |
| `NotificationTemplate` | INSERT | `HotelId` (theo phạm vi, NULL ở phạm vi Chung), `Code`, `Name`, `TriggerCode`, `Channel`, `Subject`, `BodyTemplate`, `IsActive`, `CreatedDate`, `CreatedUser`; `RowVersion` do CSDL sinh. Cũng là thao tác của hàm khởi tạo EV-18 với `HotelId` NULL, `CreatedUser` 0 |
| `NotificationTemplate` | UPDATE | `Name`, `Subject`, `BodyTemplate`, `IsActive`, `UpdatedDate`, `UpdatedUser` (kèm so `RowVersion`); `Code`, `TriggerCode`, `Channel`, `HotelId` KHÔNG đổi |
| `NotificationTemplate` | DELETE | một dòng theo `Id`, chỉ khi `IsActive` false và không còn tham chiếu |
| `NotificationRule` | SELECT COUNT | `TemplateId`, `IsActive` — đếm tham chiếu khi xoá, đếm quy tắc hoạt động khi tắt mẫu |
| `NotificationRule` | INSERT | do hàm khởi tạo EV-18 (phần quy tắc chung mười bảy dòng, mô tả ở F-14-02): `HotelId` NULL, `TriggerCode`, `Channel`, `TemplateId`, `LeadOffset`, `SendAtTime`, `IsActive`, `CreatedDate`, `CreatedUser` 0 |
| `NotificationLog` | SELECT COUNT | `TemplateId` — đếm tham chiếu khi xoá mẫu |
| `Hotel` | SELECT | `Id`, `Code`, `Name`, `Status` — tên khách sạn ở ô phạm vi |
| `adm.Log` (lõi; không khai ở front matter, A-67) | INSERT | một dòng thao tác mỗi thêm, xoá, tạo bản riêng; một dòng mỗi trường đổi khi sửa: "trường: cũ → mới" (riêng `BodyTemplate` chỉ "đã đổi"), `DepartmentId` = khách sạn hoặc 0 với mẫu chung |

Nhận EV-18 qua `EventInbox` của lõi [chờ A-55]; PMS chưa có bảng này và không khai ở `tables:`. `CommandRequest` không dùng (SRS không đặt `RequestId` cho các thao tác mẫu).

## Giao diện
[AI đề xuất — chờ dev duyệt, Q-70] Căn cứ: loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`list`, `form-dialog`, `detail-dialog`, `confirm` trong `fe-ui-catalog.yaml`; `ux/kinds/list.md`, `form-dialog.md`, `confirm.md`, `detail-dialog.md`); cột, ô, nút lấy từ bảng Hành động và nút, bảng Trường dữ liệu của SRS (`04_F01_mau-thong-bao`), thông điệp lấy từ SRS. **SRS chỉ mô tả bằng chữ, không có mockup** nên bố cục chi tiết là thiết kế mới của AI (D10). Áp điểm chung C1–C5 của đợt 1 (chip trạng thái, nút Lịch sử, không Xuất / Nhập Excel, một hộp thêm / sửa, tìm ở tiêu đề cột). Màn xem riêng: không có (đã có hộp sửa và hộp xem trước, D11).

**Màn và luồng.** M0 Chọn phạm vi (khi vào màn: hai chip "Chung" và tên khách sạn đang mở; chưa chọn thì lưới chưa tải) → M1 Danh sách mẫu (`list`) → bấm **Thêm mới**, hoặc bấm đúp / nút Sửa trên dòng → M2 Hộp thêm / sửa mẫu (`form-dialog`, `dialog-lg`, dùng chung cho thêm và sửa) → bấm **Xem trước** → M3 Hộp xem trước (`detail-dialog`, `dialog-lg`, MỞ CHỒNG lên M2, không đóng M2) → bấm **Xoá** trong M2 → M4 Xác nhận xoá (`confirm`, `dialog-md`). Ở phạm vi một khách sạn, nút **Tạo bản riêng từ mẫu chung** (đầu trang) → M5 Hộp chọn mẫu chung (`form-dialog`, `dialog-xl`, lưới chọn một dòng; lưới trong hộp chưa kiểm template nào của khung khớp hoàn toàn: `child-grid` hay `list-in-dialog`, ghi "chưa kiểm") → tạo xong mở M2 ở chế độ sửa. Lưu mẫu chung, tắt mẫu đang được dùng, mẫu nhắc thiếu `{{OptOutText}}` → M6 Xác nhận cảnh báo (`confirm`, `dialog-md`, nút Xác nhận / Từ chối).

**M0 — Chọn phạm vi.** Đầu trang: nhãn "Phạm vi" và hai chip: *Chung (mọi khách sạn)* · *[Tên khách sạn đang mở]*. Chọn một chip thì lưới tải và chip còn lại bị khoá, tooltip "Muốn đổi phạm vi, thoát màn hình rồi vào lại" (đúng BR-M14-001). Nút **Tạo bản riêng từ mẫu chung** chỉ hiện ở phạm vi một khách sạn.

**M1 — Danh sách mẫu.** Đầu trang: tiêu đề, nút `Thêm mới` (chính), `Tạo bản riêng từ mẫu chung`, `Lịch sử`, trợ giúp. Hàng chip trạng thái: *Tất cả · Hoạt động · Ngừng hoạt động* (kèm số đếm). Lưới (≤ 8 cột hiện mặc định): STT · Mã · Tên · Loại thông báo (tên tiếng Việt, mã nhỏ bên dưới) · Kênh (pill xám có icon: Email, SMS, Nội bộ) · Tiêu đề · Trạng thái (pill có viền: "Hoạt động" xanh, "Ngừng hoạt động" xám) · Ngày sửa; Ngày tạo ẩn mặc định, bật được. Hàng tìm ở tiêu đề cột (Mã, Tên, Tiêu đề; Loại thông báo, Kênh, Trạng thái là ô chọn nhiều); sắp mặc định ngày tạo mới nhất trước; phân trang 50 dòng. Rỗng chưa có dữ liệu: "Chưa có mẫu thông báo" + nút "Thêm mẫu"; rỗng do lọc: câu riêng + "Xóa bộ lọc"; lỗi tải: "Thử lại". Chưa chọn phạm vi: "Chọn phạm vi để xem mẫu".

**M2 — Hộp thêm / sửa mẫu (`dialog-lg`).** Bảy ô nên chia hai nhóm có tiêu đề. *Nhóm "Loại và kênh"*: Loại thông báo* (ô chọn mười bốn loại, nhóm theo Giao dịch / Nhắc và tiếp thị / Vận hành) · Kênh* (ô chọn, chỉ còn kênh cho phép của loại) · Mã* (chữ, ≤ 50, tự đổi chữ hoa) · Tên* (chữ, ≤ 200) · Hoạt động (công tắc, bật sẵn). *Nhóm "Nội dung"*: Tiêu đề (một dòng, ≤ 200; Email và Internal bắt buộc, SMS khoá và trống kèm ghi chú "SMS không có tiêu đề") · Nội dung* (nhiều dòng, ≥ 6 dòng, kèm bộ đếm "n / giới hạn của kênh"); dưới ô là hàng **biến cho phép** của loại (mỗi biến một chip, bấm để chèn vào ô đang nhập, rê chuột hiện nghĩa của biến; biến chỉ có ở một vài loại như `{{BookingTerms}}`, `{{OptOutText}}` chỉ hiện đúng loại, kênh). Khi sửa: Mã, Loại thông báo, Kênh `readonly` (không đổi được). Mở mẫu chung ở phạm vi Chung: dải `g-note` tông cảnh báo ở đầu thân "Mẫu chung: thay đổi áp dụng cho mọi khách sạn đang dùng mẫu này". Nút: `Lưu` (chính; khoá khi form chưa hợp lệ hoặc đang xử lý), `Xem trước` (viền; khoá khi chưa chọn loại, kênh hoặc chưa nhập nội dung), `Đóng`, `Xoá` (chỉ khi sửa; khoá khi đang xử lý), biểu tượng hợp lệ, `Lịch sử` ở đầu hộp khi sửa. KHÔNG có "Lưu và thêm mới". Lỗi hiện dưới đúng ô; lỗi `CONCURRENT_EDIT` hiện `g-note` tông lỗi ở đầu thân kèm nút "Nạp lại".

**M3 / M4 / M5 / M6.** M3 (xem trước, chỉ đọc, footer chỉ nút `Đóng`): hai khối "Tiêu đề" và "Nội dung" với giá trị xem trước của biến; chữ phụ "Giá trị xem trước cố định, không phải dữ liệu thật". M4: tiêu đề "Xoá mẫu [Mã]?", câu nêu hậu quả "Mẫu bị xoá vĩnh viễn"; mẫu chung thuộc bộ mặc định thêm dòng "Mẫu hoặc quy tắc mặc định sẽ được tạo lại khi có khách sạn mới hoặc khi triển khai bản mới; muốn ngừng dùng hãy tắt hoạt động"; nút `Xoá` (nguy hiểm) / `Huỷ`; mẫu đang hoạt động hoặc còn tham chiếu thì hiện lỗi của R-14-01-14 thay cho hộp xác nhận. M5: lưới chọn một dòng (cột STT · Mã · Tên · Loại thông báo · Kênh), nút `Tạo` khoá khi chưa chọn dòng; chọn mẫu đã có bản riêng thì báo "Khách sạn đã có mẫu mã [Code]". M6: ba nội dung theo R-14-01-16, -13, -12; nút `Xác nhận` (chính) / `Từ chối`.

**Hình phác (M1 / M2).**
```
 M0  Phạm vi: [ Chung ]  [ KS Mẫu ]          M1 [Thêm mới] [Tạo bản riêng từ mẫu chung] [Lịch sử]
 Tất cả | Hoạt động | Ngừng hoạt động
 STT Mã                       Tên              Loại thông báo      Kênh    Tiêu đề                 Trạng thái
  1  TPL_BOOKING_CONFIRMED_E  Xác nhận đặt…   Đặt phòng thành…   Email   Xác nhận đặt phòng {{…  Hoạt động
 M2 (lg)  Mẫu thông báo                                               [Lịch sử]
  — Loại và kênh —
  Loại thông báo* [ Đặt phòng thành công (EV-01) v ]   Kênh* [ Email v ]
  Mã* [ TPL_X ]        Tên* [ Xác nhận đặt phòng ]     Hoạt động (●)
  — Nội dung —
  Tiêu đề  [ Xác nhận đặt phòng {{BookingReference}} tại {{HotelName}} ]
  Nội dung*[                                                          ]   1.250 / 20.000
  Biến: {{HotelName}} {{GuestName}} {{BookingReference}} {{CheckInDate}} …
                           [Xoá] [Xem trước] [Đóng] [Lưu]
```

**Điểm cần dev quyết**
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-14-01-1 | Phạm vi chọn MỘT lần khi vào bằng hai chip (Chung · khách sạn đang mở), sau đó khoá (đúng BR-M14-001); "một khách sạn" nghĩa là khách sạn đang mở ở bộ chọn khách sạn của ứng dụng (A-10), muốn khách sạn khác thì đổi khách sạn ở ứng dụng rồi vào lại | Cho đổi chip tự do trên màn (tiện nhưng lệch chữ "chọn rồi không đổi" của SRS) hoặc ô chọn bất kỳ khách sạn trong tập được gán (cần endpoint danh sách khách sạn, lệch A-10 "client gửi `HotelId` mỗi request") |
| UI-14-01-2 | Tìm ở **tiêu đề cột** (Mã, Tên, Tiêu đề) thay "ô tìm nhanh" chung của SRS (luật L4); tìm theo `Code`, `Name`, `Subject` vẫn làm được | Thêm một ô "Tìm nhanh" chung ngoài lưới: trái luật L4 của khung FE, cần ngoại lệ có tên |
| UI-14-01-3 | Chip trạng thái dùng chữ của SRS "Hoạt động / Ngừng hoạt động" (cột `IsActive`), khác chữ "Sử dụng / Ngừng sử dụng" ở danh mục MOD-01, MOD-02 (C1) | Dùng đúng chữ danh mục chung C1 cho thống nhất toàn phần mềm |
| UI-14-01-4 | Lưới hiện mặc định 8 cột (SRS có 8 cột cộng STT là 9): ẩn Ngày tạo, bật lại ở cấu hình cột | Hiện đủ 9 cột (trái luật "≤ 8 cột hiện mặc định") hoặc bỏ cột Tiêu đề |
| UI-14-01-5 | Hộp thêm / sửa `dialog-lg`, hai nhóm ô (RD-74), Xem trước mở chồng một hộp `detail-dialog` riêng (hành động chỉ đọc không đóng hộp sửa, E5) | Khung xem trước đặt cạnh ô nội dung trong hộp `dialog-2xl`, cập nhật khi gõ: tiện hơn nhưng lệch nút "Xem trước" của SRS và tốn bề ngang |
| UI-14-01-6 | Chip biến cho phép: bấm chèn `{{Tên}}` vào vị trí con trỏ của ô đang nhập (Tiêu đề hoặc Nội dung) — chưa kiểm template nào của khung có control chèn tại con trỏ; làm bằng chip của khung cộng mã component chèn theo vị trí chọn của ô nhập | Bấm chip chỉ nối biến vào CUỐI ô đang nhập, hoặc chỉ sao chép vào bộ nhớ tạm (đơn giản hơn, kém tiện) |
| UI-14-01-7 | Loại thông báo hiện tên tiếng Việt kèm mã (ví dụ "Đặt phòng thành công (EV-01)") lấy từ bảng danh mục loại thông báo của SRS | Chỉ hiện mã (`EV-01`) cho khỏi phải giữ bảng tên ở mã; người quản trị khó đọc |
| UI-14-01-8 | Mẫu chung mở ở phạm vi Chung có dải cảnh báo ở đầu hộp (ngoài hộp xác nhận lúc lưu của BR-M14-018) [AI đề xuất] | Chỉ hiện hộp xác nhận lúc lưu như SRS |
| UI-14-01-9 | Không có Xuất / Nhập Excel và không in (SRS: không xuất file, không in; điểm chung C3) | Thêm `Xuất Excel` theo chuẩn list: thêm endpoint `Export` |

## Còn mở
- Giao diện (Q-70): đang chờ dev duyệt; chưa duyệt thì không tự chốt các điểm UI-14-01-1…9.
- **Điểm nối với F-02-01 (K77, Q-57):** khi MOD-14 nhận EV-18 (phát ở bước 2 của XF-01, sau commit của giao dịch tạo khách sạn, không đồng bộ), hàm khởi tạo của máy chủ chỉ BỔ SUNG bộ mẫu chung còn thiếu: mười bảy mẫu `HotelId` NULL, chạy lại được, tìm theo `Code`, không sửa bản đã có, `CreatedUser` = 0 (R-14-01-22…27); phần quy tắc đi kèm ở F-14-02. Lỗi của MOD-14 KHÔNG chặn tạo khách sạn (khác `TimeSystem` của MOD-11 cùng giao dịch). Tác động bảng của K77 bên MOD-14: ghi `NotificationTemplate` và `NotificationRule` (chỉ dòng chung còn thiếu). F-02-01 nay đã khai hai bảng này ở `tables:` và đã đóng Q-57 (A-75, 2026-11-21). Nhận EV-18 qua outbox và inbox của lõi [chờ A-55]. EV-18 giữ "sau commit, không đồng bộ" (R-14-01-25; đã nối Q-73 theo soát chéo).
- **Q-69** (điểm AI tự đặt ở bảng MOD-14, chờ dev duyệt) liên quan chức năng này: (a) `NotificationTemplate` có CHECK miền `TriggerCode`, CHECK cặp (`TriggerCode`, `Channel`) và CHECK `Subject` theo kênh, nên thêm loại hoặc kênh mới phải nới CHECK bằng script migration; (b) KHÔNG đặt CHECK độ dài `BodyTemplate` theo kênh vì OQ-M14-012 còn mở; (c) `RowVersion` kiểu `rowversion` (lần đầu ở dự án; đã chạy được với công cụ cài đặt, A-74); (d) dữ liệu khởi tạo do hàm nạp, không `INSERT` ở tệp bảng (A-64); (e) `CreatedUser` NOT NULL = 0 trái BR-M14-110 điểm (b). Đang dùng mặc định "chấp nhận như đã viết".
- **Cách chạy hàm khởi tạo ngoài EV-18** (một lần cho phạm vi chung khi triển khai bản mới, hoặc ngay sau khi cài đặt trước khi có khách sạn nào): chốt ở GĐ 6 (script nạp riêng hoặc bước khởi động ứng dụng); đang giả định hàm gọi được độc lập với sự kiện.
- **SRS lệch số mẫu:** "Hậu điều kiện" của M14-F01 ghi "đủ mười sáu mẫu" còn bảng dữ liệu khởi tạo, BR-M14-019 và AC-M14-021 đều là mười bảy; đang theo mười bảy.
- **OQ-M14-010** (SRS, mở): nội dung mẫu mặc định do người viết soạn, khách sạn sửa được; chưa có người xác nhận nội dung. Đang dùng nguyên văn bảng khởi tạo.
- **OQ-M14-001** (SRS, mở): kênh mặc định và nhóm sự kiện bắt buộc; mười bảy mẫu tạo đủ, bốn mẫu SMS và hai mẫu Email (`BIRTHDAY_GREETING`, `EV-20`) đi kèm quy tắc không hoạt động. Đang dùng mặc định của SRS.
- **OQ-M14-011** (SRS, mở): `Code`, `Name`, `RowVersion` do người viết thêm ngoài từ điển dữ liệu. Đang giữ như đã viết.
- **OQ-M14-012** (SRS, mở): định dạng và ngôn ngữ nội dung; giai đoạn 1 chỉ văn bản thuần một ngôn ngữ, giới hạn 20000 / 500 / 2000 ký tự theo kênh. HTML và đa ngôn ngữ để sau.
- **OQ-M14-022** (SRS, mở, chờ pháp chế PC-5): nội dung `{{OptOutText}}` và cách xử lý từ chối; đang dùng câu hướng dẫn liên hệ khách sạn, không xử lý trả lời "STOP", không có liên kết huỷ nhận.
- **OQ-M14-026, OQ-M14-028, OQ-M14-036, OQ-M14-050** (SRS, mở): bốn mẫu do người viết thêm (`TPL_NIGHT_AUDIT_WARNING_ALERT_INTERNAL`, `TPL_CHANNEL_NO_ROOM_ALERT_INTERNAL`, hai mẫu SMS giao dịch, mẫu Email chào mừng) và cặp quy tắc chung đi kèm; đang chấp nhận như đã viết; không thêm mẫu Email nhắc trả phòng (`CHECKOUT_REMINDER` mặc định chưa có kênh nào hoạt động).
- **OQ-M14-040** (SRS, mở): không lưu phiên bản mẫu (không có `TemplateRevision`); thêm sau bằng bảng và cột trống được nếu cần tra lại nội dung khách đã nhận.
- **OQ-M14-041** (SRS, mở): mẫu mặc định đã xoá thật được tạo lại ở lần chạy hàm kế tiếp; đang chấp nhận và nêu ở hộp xác nhận xoá.
- **OQ-M14-051** (SRS, mở): biến `{{BookingTerms}}` chỉ ở `BodyTemplate` mẫu `EV-01` Email, in nguyên văn kể cả dòng xuống hàng; `EV-20` không in điều khoản.
- Nhật ký `adm.Log` của mẫu chung: `DepartmentId` ghi 0 vì cột NOT NULL (R-14-01-30) và `BodyTemplate` chỉ ghi "đã đổi" (R-14-01-31) là điều AI đề xuất; dev hoặc lõi xác nhận. `adm.Log` chỉ ghi thêm nên không rút lại được.
- Mã lỗi, tên quyền và cách bắt buộc xác nhận cho lời gọi thẳng API là tên gợi ý [AI đề xuất], chốt ở GĐ 6.
