---
id: F-14-01
name: Mẫu thông báo
module: Notification
module_no: 14
actor: QUAN_TRI — Quản trị viên
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §4 §2.11 §2.12, doc/modules/MOD-14_thong-bao-tu-dong/00_index.md, doc/modules/MOD-14_thong-bao-tu-dong/04_F01_mau-thong-bao.md, doc/modules/MOD-14_thong-bao-tu-dong/01_quy-tac-chung.md, doc/modules/MOD-14_thong-bao-tu-dong/05_du-lieu.md, A-09, A-10, A-18, A-49, A-51, A-55, A-56, A-59, A-60, A-64, A-67, A-68, A-74, A-83, A-84, A-97, A-101, Q-57, Q-69, Q-70, DC-07, DC-12, DC-14, CR-10, EV-18, INV-05, OQ-M14-001, OQ-M14-010, OQ-M14-011, OQ-M14-012, OQ-M14-022, OQ-M14-026, OQ-M14-028, OQ-M14-036, OQ-M14-040, OQ-M14-041, OQ-M14-050, OQ-M14-051]
tables:
  - sql-table/NotificationTemplate.sql | doc-ghi
  - sql-table/NotificationRule.sql | chi-doc
  - sql-table/NotificationLog.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
enums: [ENotificationChannel, ENotificationTriggerCode]
open: []
---

# F-14-01 — Mẫu thông báo

## Mục tiêu
Quản lý mẫu nội dung thông báo (tiêu đề và thân thông báo có biến `{{Tên}}`) cho từng loại thông báo (`TriggerCode`, mười bốn loại) và từng kênh (`Channel`: Email, SMS, Internal). Mỗi mẫu thuộc đúng một khách sạn: người dùng chỉ làm việc trên mẫu của khách sạn đang mở (A-101). Thao tác gồm xem, thêm, sửa, xoá, xem trước và Bật / Tắt / Xoá hàng loạt.

Chức năng ở §4 của tệp luồng (cấu hình, tác nhân Quản trị viên `QUAN_TRI`), KHÔNG phải key quy trình (A-51): không đổi trạng thái hồ sơ nào, không có hành động nhật ký `EProcessLogAction`. Bộ mười bảy mẫu mặc định được nạp bằng script SQL cho các khách sạn đang có (R-14-01-22, R-14-01-23); phần tự nạp cho khách sạn mới (EV-18) HOÃN (A-101).

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO và có vai trò Quản trị viên (quyền theo `Controller/Action` ở SSO, A-09; luồng phẳng D12: vai trò quản trị có tất cả quyền).
- Đang mở một khách sạn: máy chủ suy `HotelId` từ vai trò đang dùng, client không gửi (A-10, A-83). Không có bước chọn phạm vi (A-101).
- Bảng `NotificationTemplate` đã có `HotelId` NOT NULL (A-101; CSDL đã cài bản cũ chuyển bằng `scripts/sql/2026-11-29_thong-bao-mau-quy-tac-theo-khach-san.sql` của repo phần mềm).
- Xem trước không cần dữ liệu thật: dùng giá trị xem trước cố định của từng biến.
- Đếm tham chiếu khi xoá và khi tắt mẫu dùng hàm đếm của nền tảng (DC-12).

## Luồng chính
**Xem danh sách mẫu** (M14-F01-VIEW)
1. Người dùng mở chức năng: hệ thống hiện trang đầu (50 dòng) mẫu của khách sạn đang mở, ngày tạo mới nhất trước.
2. Tìm theo `Code`, `Name` hoặc `Subject` chứa chuỗi nhập; lọc theo Loại thông báo, Kênh, Trạng thái (Tất cả, Hoạt động, Ngừng hoạt động); đổi trang, đổi số dòng (tối đa 100) hoặc bấm tiêu đề cột: máy chủ trả trang mới kèm tổng số dòng.

**Thêm mẫu** (M14-F01-ADD)
1. Bấm Thêm mới: hộp thoại trống, công tắc Hoạt động bật; mẫu thuộc khách sạn đang mở.
2. Chọn `TriggerCode` rồi `Channel`: danh sách `Channel` chỉ còn kênh cho phép của loại; danh sách biến cho phép hiện theo loại; ô `Subject` khoá khi chọn SMS.
3. Nhập `Code`, `Name`, `Subject`, `BodyTemplate`; bấm Xem trước nếu cần; biểu tượng hợp lệ báo đủ / thiếu; nút Lưu chỉ khoá khi đang xử lý hoặc thiếu quyền, ô còn lỗi thì bấm Lưu hiện lỗi và nhảy tới ô sai đầu tiên (UI/UX đợt 5).
4. Bấm Lưu: máy chủ chuẩn hoá `Code`, kiểm trùng mã, độ dài, biến hợp lệ; mẫu nhắc và tiếp thị thiếu `{{OptOutText}}` thì hiện cảnh báo và chờ xác nhận. Có lỗi thì hiện dưới ô sai, giữ hộp thoại, không ghi.
5. Hợp lệ: ghi mẫu (`HotelId` là khách sạn đang mở), điền `CreatedDate` / `CreatedUser`, lõi ghi nhật ký cùng giao dịch; đóng hộp thoại và nạp lại danh sách.

**Sửa mẫu** (M14-F01-EDIT)
1. Bấm Sửa trên một dòng: hệ thống nạp lại mẫu mới nhất theo `Id` kèm `RowVersion` rồi mở hộp thoại; mẫu không còn thì báo "Dữ liệu không tồn tại", mẫu của khách sạn khác bị từ chối (R-14-01-1); `Code`, `TriggerCode`, `Channel` chỉ đọc.
2. Đổi trường, bấm Lưu: kiểm như khi thêm, loại trừ chính mẫu; so `RowVersion` đã nạp với giá trị hiện tại.
3. Tắt mẫu đang được quy tắc hoạt động tham chiếu: hiện cảnh báo nêu số quy tắc và chờ xác nhận. Từ chối thì giữ hộp thoại.
4. Hợp lệ và đã xác nhận: ghi, điền `UpdatedDate` / `UpdatedUser`; lõi ghi nhật ký mỗi trường đổi; đóng hộp thoại và nạp lại danh sách.

**Xoá mẫu** (M14-F01-DELETE)
1. Bấm Xoá trong hộp thoại sửa: hệ thống kiểm `IsActive` rồi đếm tham chiếu (`NotificationRule`, `NotificationLog` theo `TemplateId`).
2. Mẫu đang hoạt động hoặc còn tham chiếu: chặn, hiện thông điệp tương ứng, không xoá.
3. Không bị chặn: hộp thoại xác nhận; xác nhận thì xoá thật, lõi ghi nhật ký, đóng hộp thoại, nạp lại danh sách; từ chối thì giữ hộp thoại sửa.

**Xem trước** (M14-F01-PREVIEW)
1. Bấm Xem trước trong hộp thêm hoặc sửa (khoá khi `TriggerCode`, `Channel` hoặc `BodyTemplate` chưa nhập): hệ thống kiểm biến hợp lệ như khi lưu.
2. Có biến sai: hiện lỗi như khi lưu, không dựng. Hợp lệ: hiện `Subject` và nội dung với giá trị xem trước của từng biến; không gửi, không ghi nhật ký gửi, không đọc dữ liệu thật.

**Thao tác hàng loạt** (A-101; không có mã hành động SRS)
1. Chọn nhiều dòng bằng ô chọn trong trang hiện tại, mở menu "Hành động (N)": Bật · Tắt · Xoá hàng loạt.
2. Bật: ghi ngay (R-14-01-36). Tắt: còn quy tắc hoạt động tham chiếu thì hiện một hộp xác nhận chung trước khi ghi (R-14-01-37). Xoá: hộp xác nhận phá huỷ; dòng bị chặn được giữ lại, dòng hợp lệ vẫn xoá (R-14-01-38).
3. Xong: hiện bảng kết quả từng dòng và nạp lại danh sách.

**Nạp bộ mẫu mặc định** (chạy script SQL, không có màn)
1. Chạy script nạp trên CSDL nghiệp vụ: với từng khách sạn đang có và từng dòng của bộ mười bảy mẫu, tìm mẫu theo (`HotelId`, `Code`); thiếu thì thêm, đã có thì KHÔNG sửa (R-14-01-23).
2. Chạy lại không tạo trùng và không đè bản đã sửa.

**Đã bỏ theo A-101:** bước chọn phạm vi Chung / khách sạn; "Tạo bản riêng từ mẫu chung" (M14-F01-COPY_SHARED).

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-14-01-1 | Mẫu thuộc đúng MỘT khách sạn: `HotelId` bắt buộc (NOT NULL), ghi lúc tạo từ khách sạn đang mở (suy từ vai trò đang dùng, client không gửi) và bất biến sau đó. Không còn mẫu chung và không có bước chọn phạm vi. Xem, thêm, sửa, xoá và hàng loạt chỉ xử lý mẫu của khách sạn đang mở: máy chủ lọc theo `HotelId` (H1, `IHotelScoped`) và từ chối mẫu của khách sạn khác, kể cả gọi thẳng API theo `Id` (403 theo H1 [AI đề xuất; SRS ghi "Dữ liệu không tồn tại"]); mã không tồn tại báo "Dữ liệu không tồn tại". Không dùng cache danh mục dùng chung của lõi. | A-101, A-97, A-83, A-84, INV-05, BR-M14-001 (phần mẫu chung bỏ theo A-101) |
| R-14-01-2 | `Code` bắt buộc: máy chủ bỏ khoảng trắng hai đầu và đổi sang chữ hoa trước khi kiểm; chỉ gồm chữ hoa A đến Z, số 0 đến 9 và gạch dưới, từ 1 đến 50 ký tự; trống hoặc sai thì từ chối "Mã không được trống, tối đa 50 ký tự, chỉ gồm chữ hoa, số, gạch dưới" dưới ô `Code`. `Code` KHÔNG đổi khi sửa vì script nạp mẫu mặc định tìm mẫu theo (`HotelId`, `Code`) (đổi sẽ tạo bản trùng); dev 2026-12-09: máy chủ TỪ CHỐI lệnh Sửa mang `Code` khác mã đang lưu (so sau khi cắt khoảng trắng và đổi chữ hoa như lệnh) bằng "Mã không đổi được sau khi tạo" dưới ô `Code` (cùng luật bất biến mã của mọi danh mục); hộp Sửa khoá ô Mã. | BR-M14-008, BR-M14-106, A-101 |
| R-14-01-3 | `Code` duy nhất theo (`HotelId`, `Code`), không phân biệt hoa thường, bỏ khoảng trắng đầu và cuối, tính cả mẫu không hoạt động; mẫu của mỗi khách sạn là một phạm vi, hai khách sạn được cùng `Code`. Trùng thì từ chối "Mã đã tồn tại" dưới ô `Code`, không ghi. Chỉ mục duy nhất `UX_NotificationTemplate_HotelId_Code` là chốt cuối ở CSDL. | BR-M14-008, CR-10, NotificationTemplate.sql, A-101 |
| R-14-01-4 | `Name` bắt buộc, tối đa 200 ký tự, bỏ khoảng trắng đầu và cuối trước khi kiểm; `Name` KHÔNG duy nhất (hai mẫu khác kênh được cùng tên). | BR-M14-009, NotificationTemplate.sql |
| R-14-01-5 | `TriggerCode` bắt buộc, một trong mười bốn loại thông báo (enum `ENotificationTriggerCode`); chọn khi thêm và KHÔNG đổi khi sửa vì quy tắc và nhật ký gửi dựa vào giá trị này. Danh mục loại (tên tiếng Việt, nhóm, kênh cho phép) là dữ liệu cố định ở mã; thêm loại mới là thêm cuối danh mục kèm nới `CK_NotificationTemplate_TriggerCode` bằng script migration. | BR-M14-005, BR-M14-010, CR-02, CR-11, Q-69 |
| R-14-01-6 | `Channel` bắt buộc, 0 Email, 1 SMS, 2 Internal (enum `ENotificationChannel`), PHẢI thuộc kênh cho phép của `TriggerCode` theo bảng "Danh mục loại thông báo": `EV-12` và `EV-20` chỉ Email; sáu loại vận hành (nhóm Vận hành) chỉ Internal; các loại còn lại Email hoặc SMS. Sai thì chặn lưu "Loại thông báo này không dùng kênh đã chọn"; lệnh gọi thẳng API bị từ chối cùng thông điệp. `Channel` KHÔNG đổi khi sửa. `CK_NotificationTemplate_TriggerCode_Channel` là lưới an toàn ở CSDL. | BR-M14-004, BR-M14-010, NotificationTemplate.sql |
| R-14-01-7 | `Subject`: bắt buộc, tối đa 200 ký tự, một dòng, không có ký tự xuống dòng hay ký tự điều khiển khi `Channel` là Email hoặc Internal (Internal dùng làm tiêu đề cảnh báo); khi SMS ô bị khoá và PHẢI để trống, lưu là NULL chứ không là chuỗi rỗng. Sai thì từ chối "Tiêu đề không được trống, không xuống dòng, tối đa 200 ký tự". `CK_NotificationTemplate_Subject` là lưới an toàn. | BR-M14-011, BR-M14-106, NotificationTemplate.sql |
| R-14-01-8 | `BodyTemplate` bắt buộc, văn bản thuần (không HTML, thẻ HTML lưu nguyên văn, không kiểm); đếm theo ký tự Unicode; tối đa 20000 ký tự khi Email, 500 khi SMS, 2000 khi Internal; trống hoặc vượt thì hiện lỗi dưới ô (trống: câu chung của lõi; vượt: "Nội dung không được trống và tối đa [N] ký tự"; bấm Lưu nhảy tới ô; máy chủ từ chối). Giới hạn độ dài còn chờ OQ-M14-012 nên chỉ máy chủ kiểm; CSDL chỉ có `CK_NotificationTemplate_BodyTemplate` (không rỗng). Một ngôn ngữ do khách sạn viết, không đa ngôn ngữ. | BR-M14-012, BR-M14-106, OQ-M14-012 |
| R-14-01-9 | Mọi biến dạng `{{Tên}}` trong `Subject` và `BodyTemplate` PHẢI nằm trong danh sách biến cho phép của `TriggerCode` (bảng "Biến cho phép" của SRS mục 3); tên biến phân biệt hoa thường, không cho khoảng trắng trong ngoặc; `{{` không có `}}` đóng và `}}` đứng riêng bị chặn cùng thông điệp. Có biến sai thì chặn lưu "Mẫu có biến không hợp lệ: [danh sách biến sai]". Danh sách biến theo loại là dữ liệu cố định ở mã, không lưu ở bảng [AI đề xuất]. | BR-M14-013, BR-M14-106, AC-M14-015 |
| R-14-01-10 | Danh sách biến cho phép KHÔNG có biến số giấy tờ (CCCD, hộ chiếu): mẫu chứa `{{IdentificationCard}}` hoặc biến ngoài danh sách bị chặn lưu; nội dung thông báo và mọi cột của MOD-14 không chứa số giấy tờ của khách. | BR-M14-006, AC-M14-007 |
| R-14-01-11 | Biến `{{BookingTerms}}` chỉ có ở `TriggerCode` `EV-01` và chỉ dùng trong `BodyTemplate` của mẫu kênh Email; nằm ở `Subject`, ở mẫu kênh SMS hoặc ở mẫu của loại khác thì chặn lưu theo R-14-01-9. Mẫu `EV-20` không in điều khoản. | BR-M14-116, OQ-M14-051, AC-M14-178 |
| R-14-01-12 | Biến `{{OptOutText}}` chỉ có ở bốn loại thuộc nhóm nhắc và tiếp thị (`EV-03`, `CHECKIN_REMINDER`, `CHECKOUT_REMINDER`, `BIRTHDAY_GREETING`). Lưu mẫu của bốn loại này mà `BodyTemplate` không có `{{OptOutText}}` thì hiện cảnh báo "Mẫu nhắc và tiếp thị nên có {{OptOutText}} (hướng dẫn từ chối nhận thông báo)" và chỉ lưu sau khi người dùng xác nhận, KHÔNG chặn; các loại khác dùng `{{OptOutText}}` thì chặn theo R-14-01-9. | BR-M14-078, OQ-M14-022, AC-M14-081 |
| R-14-01-13 | `IsActive` mặc định true khi thêm. Tắt một mẫu đang được quy tắc hoạt động (`NotificationRule` có `TemplateId` trỏ mẫu, `IsActive` true) tham chiếu thì CÓ THỂ lưu sau khi hộp cảnh báo nêu số quy tắc hoạt động đang dùng mẫu; từ lúc lưu, thông báo dùng mẫu đó bị bỏ qua với lý do `MAU_KHONG_HOAT_DONG` (xử lý ở F-14-04). Tắt hàng loạt theo R-14-01-37. | BR-M14-014, AC-M14-016, A-101 |
| R-14-01-14 | Xoá mẫu: chặn khi `IsActive` true với "Mẫu đang hoạt động. Ngừng hoạt động trước khi xoá."; chặn khi còn dòng `NotificationRule` hoặc `NotificationLog` tham chiếu `TemplateId` (đếm bằng DC-12, trong khách sạn đang mở vì chỉ quy tắc cùng khách sạn dùng được mẫu) với "Không thể xoá vì đã có N bản ghi khác sử dụng", N là tổng; các trường hợp còn lại xoá thật sau hộp thoại xác nhận. Áp cho từng dòng của Xoá hàng loạt (R-14-01-38). | BR-M14-015, BR-M14-022, DC-12, INV-05, AC-M14-017, A-101 [AI đề xuất cho phạm vi đếm] |
| R-14-01-15 | BỎ theo A-101 (cảnh báo của mẫu chung mặc định khi xoá). Thay: hộp xác nhận xoá chỉ nêu "Mẫu bị xoá vĩnh viễn"; việc mẫu mặc định được thêm lại ở lần chạy script nạp sau xem R-14-01-26. | A-101 (trước: BR-M14-110, OQ-M14-041, AC-M14-157) |
| R-14-01-16 | BỎ theo A-101 (cảnh báo "Mẫu chung" khi sửa hoặc tắt). Thay: chỉ còn các cảnh báo của R-14-01-12 và R-14-01-13. | A-101 (trước: BR-M14-018, AC-M14-020) |
| R-14-01-17 | Sửa đồng thời: lúc mở sửa, máy chủ nạp lại mẫu kèm `RowVersion`; lúc Lưu so `RowVersion` đã nạp với giá trị hiện tại, lệch thì chặn "Mẫu đã bị người khác sửa, hãy nạp lại" và KHÔNG ghi đè. `RowVersion` là cột nội bộ, không hiển thị, không nhập, đổi sau mỗi lần lưu. | BR-M14-106, AC-M14-123, NotificationTemplate.sql |
| R-14-01-18 | Xem trước dựng `Subject` và `BodyTemplate` đang nhập bằng giá trị xem trước cố định của từng biến (bảng "Nguồn dữ liệu và giá trị xem trước" của SRS mục 3) theo cách định dạng của BR-M14-050 (ngày dd/MM/yyyy, giờ HH:mm); `{{OptOutText}}` và `{{BookingTerms}}` cũng dùng giá trị xem trước cố định, không lấy dữ liệu khách sạn thật. Xem trước KHÔNG đọc dữ liệu thật, KHÔNG gửi, KHÔNG ghi `NotificationLog`; biến sai thì báo lỗi như khi lưu và không dựng. | BR-M14-016, BR-M14-050, AC-M14-018, AC-M14-081 |
| R-14-01-19 | BỎ theo A-101 (tạo bản riêng từ mẫu chung và quyền `CopyShared`). Thay: mỗi khách sạn có bộ mẫu của mình (nạp theo R-14-01-23); cần mẫu khác thì Thêm mới. | A-101 (trước: BR-M14-017, AC-M14-019) |
| R-14-01-20 | Mẫu chỉ có hiệu lực khi một quy tắc thông báo của CÙNG khách sạn (F-14-02) tham chiếu nó; quy tắc chỉ chọn được mẫu đang hoạt động cùng `TriggerCode`, cùng `Channel` và cùng `HotelId`. Chức năng này không tự gắn mẫu vào quy tắc. | BR-M14-022, A-101 |
| R-14-01-21 | Giai đoạn 1 không lưu phiên bản cũ của mẫu: sửa tại chỗ; lần thử lại và Gửi lại dựng bằng mẫu hiện hành nên chữ có thể khác lần gửi đầu và không tra lại được nội dung khách đã nhận. | BR-M14-106, OQ-M14-040 |
| R-14-01-22 | Bộ mẫu mặc định gồm đúng mười bảy mẫu theo `Code` ở bảng dữ liệu khởi tạo của SRS (`05_du-lieu.md`): bảy mẫu Email (`TPL_BOOKING_CONFIRMED_EMAIL`, `TPL_CHECKIN_REMINDER_EMAIL`, `TPL_WELCOME_CHECKIN_EMAIL`, `TPL_INVOICE_ISSUED_EMAIL`, `TPL_RESERVATION_CANCELLED_EMAIL`, `TPL_BIRTHDAY_GREETING_EMAIL`, `TPL_RESERVATION_CHANGED_EMAIL`), bốn mẫu SMS (`TPL_WELCOME_CHECKIN_SMS`, `TPL_CHECKOUT_REMINDER_SMS`, `TPL_BOOKING_CONFIRMED_SMS`, `TPL_RESERVATION_CANCELLED_SMS`), sáu mẫu Internal (`TPL_STOCK_NEGATIVE_ALERT_INTERNAL`, `TPL_NIGHT_AUDIT_FAILED_ALERT_INTERNAL`, `TPL_SHIFT_DIFFERENCE_ALERT_INTERNAL`, `TPL_HOLD_UNTIL_ALERT_INTERNAL`, `TPL_NIGHT_AUDIT_WARNING_ALERT_INTERNAL`, `TPL_CHANNEL_NO_ROOM_ALERT_INTERNAL`). Mỗi khách sạn có bộ RIÊNG (`HotelId` của khách sạn đó), `IsActive` true; `Subject` của mẫu SMS là NULL (SRS viết "-"); `Name`, `TriggerCode`, `Channel`, `Subject`, `BodyTemplate` lấy nguyên văn bảng đó, khách sạn sửa được phần cho sửa. Nội dung do người viết SRS soạn. | BR-M14-019, A-101, OQ-M14-010, OQ-M14-001, OQ-M14-036, OQ-M14-050, OQ-M14-026, OQ-M14-028 |
| R-14-01-23 | Nạp bộ mặc định bằng SCRIPT SQL cho các khách sạn đang có: với từng `HotelId`, tìm theo `Code`; thiếu thì thêm, đã có thì KHÔNG sửa (kể cả bản đã chỉnh hoặc đã tắt). Chạy lại nhiều lần cho cùng kết quả, không tạo bản trùng. "Khách sạn đang có" là mọi dòng `Hotel` tại lúc chạy, không lọc theo `Status` [AI đề xuất]. Script đặt ở `scripts/sql/` của repo phần mềm, viết khi sinh #42, theo khuôn script của dự án (xác nhận tên CSDL, mặc định chạy thử) [AI đề xuất]; không có hàm khởi tạo ở máy chủ, không có nút trên màn. | A-101, BR-M14-019, CR-10, AC-M14-021 |
| R-14-01-24 | ĐỔI theo A-107 (2026-11-29): khách sạn mới được TỰ nạp mười bảy mẫu mặc định khi tạo (R-14-01-25); khách sạn tạo trước đó nạp bằng script. BỎ theo A-101 (câu "không tạo mẫu, quy tắc, cấu hình riêng cho khách sạn mới, khách sạn mới dùng bản chung"). Thay: khách sạn tạo sau lần chạy script chưa có mẫu nào; việc tự nạp cho khách sạn mới LÀM SAU. Trong lúc đó Quản trị viên thêm mẫu trên màn, hoặc chạy lại script (R-14-01-23 chỉ bổ sung phần thiếu) [AI đề xuất]. | A-101 (trước: BR-M14-019, BR-M14-007, LF-M14-12) |
| R-14-01-25 | ĐỔI theo A-107 (2026-11-29): khi khách sạn được tạo, bên nhận EV-18 của MOD-02 nạp ĐỒNG BỘ mười bảy mẫu mặc định cho khách sạn mới trong cùng giao dịch K77 (từ chối ⇒ rollback cả việc tạo khách sạn), thay hướng «sau commit, không đồng bộ» đã ghi ở A-101; không cần outbox của lõi. | A-101; BR-M14-007, BR-M14-039, EV-18, F-02-01, Q-57, Q-69, Q-73 |
| R-14-01-26 | Mẫu mặc định đã bị xoá thật được thêm lại ở lần chạy script nạp kế tiếp (tìm theo `Code` trong từng khách sạn); MOD-14 chấp nhận hành vi này và KHÔNG thêm bảng ghi nhận dòng đã tạo; muốn ngừng dùng một mẫu mặc định thì tắt `IsActive` thay vì xoá. | BR-M14-110, OQ-M14-041, A-101 |
| R-14-01-27 | Dòng do script nạp ghi có `CreatedDate` là giờ UTC+7 lúc chạy, `CreatedUser` = 0 (Hệ thống, `CreatedUser int NOT NULL`) và `UpdatedUser` để trống; script KHÔNG sửa bản đã có nên không đổi `UpdatedDate` / `UpdatedUser` của mẫu đã chỉnh. Script không ghi `adm.Log` từng dòng [AI đề xuất]. Khác BR-M14-110 điểm (b) (SRS cho `CreatedUser` trống khi lõi chưa cấp người dùng hệ thống). | A-59, A-101, Q-69, BR-M14-110, AC-M14-157 [AI đề xuất] |
| R-14-01-28 | Bốn cột kiểm toán: `CreatedDate`, `CreatedUser` tự điền khi thêm (người đang đăng nhập); `UpdatedDate`, `UpdatedUser` để trống tới lần sửa đầu tiên rồi tự điền ở mỗi lần sửa; người dùng không nhập; giờ UTC+7. | BR-M14-002, BR-M14-003, A-59 |
| R-14-01-29 | Mỗi thêm, sửa, xoá (kể cả từng dòng của thao tác hàng loạt) ghi nhật ký thao tác vào `adm.Log` của lõi, cùng giao dịch với dữ liệu: thêm, xoá mỗi mẫu MỘT dòng thao tác; sửa MỘT dòng cho mỗi trường đổi với `Action` = "trường: cũ → mới" (`Name`, `Subject`, `IsActive`; Bật / Tắt hàng loạt là dòng đổi `IsActive` của từng mẫu thực sự đổi), `ObjectType` / `ObjectId` = chức năng / mẫu, `DepartmentId` = khách sạn (A-56). `Code`, `TriggerCode`, `Channel`, `HotelId` không đổi sau khi tạo nên không có dòng đổi. Xem danh sách và xem trước không ghi nhật ký. | BR-M14-003, A-67, A-101, DC-07 |
| R-14-01-30 | BỎ theo A-101 (nhật ký `DepartmentId` = 0 cho mẫu chung). Thay: mọi mẫu thuộc một khách sạn nên `DepartmentId` luôn là đơn vị của khách sạn (R-14-01-29). | A-101 (trước: BR-M14-003, A-67) |
| R-14-01-31 | `BodyTemplate` (tới 20000 ký tự) vượt độ dài cột `Action` của `adm.Log` (1000 ký tự), nên khi `BodyTemplate` đổi chỉ ghi "BodyTemplate: đã đổi", KHÔNG kèm nội dung cũ hay mới (cũng vì giai đoạn 1 không lưu bản cũ của mẫu, R-14-01-21). Mẫu chỉ chứa biến `{{Tên}}` nên nhật ký các trường còn lại không có dữ liệu cá nhân của khách. | adm.Log, A-67, OQ-M14-040 [AI đề xuất] |
| R-14-01-32 | Danh sách phân trang, tìm, lọc và đếm tổng ở máy chủ (DC-14, mặc định 50 dòng, tối đa 100); thứ tự mặc định `CreatedDate` giảm dần rồi `Id` giảm dần; ô tìm khớp khi `Code`, `Name` hoặc `Subject` chứa chuỗi nhập; bộ lọc Loại thông báo, Kênh, Trạng thái (Tất cả, Hoạt động, Ngừng hoạt động). Danh sách chỉ liệt kê mẫu của khách sạn đang mở (R-14-01-1). | BR-M14-001, DC-14, SRS 04_F01 luồng xem danh sách, A-101; thứ tự phụ `Id` giảm dần [AI đề xuất] |
| R-14-01-33 | Chức năng thuộc §4 tệp luồng (A-51): thao tác không đổi trạng thái hồ sơ và không có key; Quản trị viên là tác nhân duy nhất (Lễ tân, Quản lý khách sạn không có quyền ở đây; xem nhật ký gửi ở F-14-04). | A-51, A-49, 16_NEW_BusinessFlow §4 |
| R-14-01-34 | Chức năng KHÔNG có Xuất Excel, Nhập Excel, "Xuất đã chọn" và không in; không có endpoint hay quyền `Export` / `Import` (khai bỏ ở bộ list chuẩn: `listStandard.exclude` gồm `export`, `import`, lý do A-101). Nhập bỏ vì nội dung nhiều dòng và đã có bộ nạp sẵn. | A-101, SRS MOD-14 `00_index.md` ("Không xuất file, không in") |
| R-14-01-35 | Thao tác hàng loạt gồm đúng Bật, Tắt, Xoá: chọn dòng trong trang hiện tại (tối đa 100 mã một lô [AI đề xuất]), chỉ áp cho mẫu của khách sạn đang mở (R-14-01-1), xử lý TỪNG dòng độc lập (dòng lỗi không làm hỏng dòng khác), kết quả từng dòng hiện ở bảng kết quả hàng loạt; mỗi dòng đổi ghi nhật ký như thao tác đơn (R-14-01-29). Tên hành động theo chuẩn lõi: `BatchActivate`, `BatchDeactivate` (quyền `Edit`), `BatchDelete` (quyền `Delete`). Lô không so `RowVersion` [AI đề xuất]. Ngoại lệ ở Xoá hàng loạt (theo luật khung: xoá có đếm tham chiếu chạy nguyên khối): dòng bị chặn vẫn loại từng dòng, nhưng lỗi lúc GHI (người khác sửa hoặc xoá chen, khoá chết) thì không dòng nào của lô được xoá, người dùng chạy lại [AI đề xuất]. | A-101, A-09 |
| R-14-01-36 | Bật hàng loạt: đặt `IsActive` true; không có hộp xác nhận và không có điều kiện chặn. Dòng đã hoạt động tính là thành công, không ghi lại và không sinh nhật ký. Cảnh báo thiếu `{{OptOutText}}` (R-14-01-12) KHÔNG hiện vì lô không lưu nội dung mẫu [AI đề xuất]. | A-101, R-14-01-12 [AI đề xuất] |
| R-14-01-37 | Tắt hàng loạt: trước khi ghi, đếm quy tắc hoạt động trỏ tới từng mẫu đang hoạt động trong các dòng đã chọn (cùng phép đếm của R-14-01-13). Tổng lớn hơn 0 thì hiện MỘT hộp xác nhận chung nêu tổng số quy tắc hoạt động và số theo từng mẫu: Xác nhận thì tắt mọi dòng đã chọn, Từ chối thì không ghi dòng nào. Tổng bằng 0 thì tắt ngay. Dòng đã ngừng tính là thành công, không ghi lại. Máy chủ kiểm lại: lô có mẫu cần cảnh báo mà không kèm xác nhận thì không ghi dòng nào và trả cảnh báo, kể cả gọi thẳng API (`BatchActionRequest` của lõi chỉ có `ConfirmIrreversible`, nên lệnh Tắt cần cờ xác nhận riêng của module). Lượt Tắt hàng loạt KHÔNG kèm cờ xác nhận chạy nguyên khối để phép đếm nằm trong giao dịch ghi (theo luật khung): lỗi lúc ghi một dòng thì không dòng nào của lượt bị tắt, người dùng chạy lại; lượt CÓ cờ vẫn xử lý từng dòng [AI đề xuất]. | A-101, R-14-01-13 [AI đề xuất cho hộp chung, theo cách của R-01-06-20, và cho phép kiểm ở máy chủ] |
| R-14-01-38 | Xoá hàng loạt: hộp xác nhận phá huỷ của lõi có ô "Tôi hiểu…" (`ConfirmIrreversible`); kiểm TỪNG dòng như R-14-01-14: dòng đang hoạt động bị loại (`TEMPLATE_ACTIVE`, "Mẫu đang hoạt động. Ngừng hoạt động trước khi xoá."), dòng còn tham chiếu bị loại (`IN_USE`, "Không thể xoá vì đã có N bản ghi khác sử dụng"); dòng bị loại giữ nguyên, các dòng còn lại vẫn xoá thật; bảng kết quả nêu từng dòng bị loại kèm lý do, kể cả khi cả lô bị loại. | A-101, R-14-01-14, BR-M14-015 [AI đề xuất cho hộp theo chuẩn lõi] |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất]. Thông điệp theo SRS; câu không có ở SRS đánh dấu [AI đề xuất].

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| `Code` trống, quá 50 ký tự hoặc sai tập ký tự | CODE_INVALID | "Mã không được trống, tối đa 50 ký tự, chỉ gồm chữ hoa, số, gạch dưới" dưới ô `Code`, không ghi |
| `Code` trùng trong khách sạn | DUPLICATE | "Mã đã tồn tại" dưới ô `Code`, không ghi |
| `Name` trống hoặc quá 200 ký tự | REQUIRED / LENGTH | Câu lỗi dưới ô, bấm Lưu nhảy tới ô; máy chủ từ chối; câu độ dài dưới ô [AI đề xuất câu chữ] |
| `Channel` không thuộc kênh cho phép của `TriggerCode` | CHANNEL_NOT_ALLOWED | "Loại thông báo này không dùng kênh đã chọn", không ghi (kể cả gọi thẳng API) |
| `Subject` sai theo kênh (Email, Internal trống hoặc có xuống dòng; SMS có giá trị) | SUBJECT_INVALID | "Tiêu đề không được trống, không xuống dòng, tối đa 200 ký tự"; SMS có `Subject` thì từ chối [AI đề xuất câu chữ] |
| `BodyTemplate` trống hoặc vượt giới hạn của kênh | BODY_INVALID | Dưới ô: ô trống = câu chung của lõi «Thông tin này bắt buộc»; quá giới hạn = "Nội dung không được trống và tối đa [N] ký tự"; bấm Lưu nhảy tới ô; máy chủ từ chối |
| Biến ngoài danh sách, `{{` không đóng, `}}` đứng riêng, biến sai chữ hoa | VARIABLE_INVALID | "Mẫu có biến không hợp lệ: [danh sách biến sai]", không ghi; xem trước cũng báo như vậy |
| Đổi `TriggerCode`, `Channel` hoặc `HotelId` khi sửa (gọi thẳng API) | IMMUTABLE_FIELD | Từ chối, không ghi [AI đề xuất tên mã và câu chữ] |
| Sửa mang `Code` khác mã đang lưu | CODE_IMMUTABLE | "Mã không đổi được sau khi tạo" dưới ô `Code`, không ghi [dev 2026-12-09; tách khỏi IMMUTABLE_FIELD] |
| Sửa khi `RowVersion` đã lệch | CONCURRENT_EDIT | "Mẫu đã bị người khác sửa, hãy nạp lại"; không ghi đè |
| Tắt mẫu đang được quy tắc dùng (đơn hoặc hàng loạt), mẫu nhắc thiếu `{{OptOutText}}` khi lưu, mà chưa xác nhận | CONFIRM_REQUIRED | Hiện hộp cảnh báo tương ứng, chỉ ghi sau khi xác nhận; gọi thẳng API không kèm xác nhận thì trả cảnh báo và không ghi (lô: không ghi dòng nào) [AI đề xuất cách bắt buộc xác nhận ở API] |
| Xoá mẫu đang hoạt động | TEMPLATE_ACTIVE | "Mẫu đang hoạt động. Ngừng hoạt động trước khi xoá."; trong lô chỉ loại dòng đó |
| Xoá mẫu còn quy tắc hoặc nhật ký tham chiếu | IN_USE | "Không thể xoá vì đã có N bản ghi khác sử dụng"; trong lô chỉ loại dòng đó |
| Xoá hàng loạt không kèm xác nhận phá huỷ | CONFIRM_REQUIRED | Theo chuẩn lõi: không ghi [AI đề xuất] |
| Mẫu không còn | NOT_FOUND | "Dữ liệu không tồn tại"; trong lô chỉ loại dòng đó |
| Mẫu thuộc khách sạn khác (gọi thẳng API) | FORBIDDEN | Từ chối theo H1 (403), không ghi [AI đề xuất theo H1] |

## Phạm vi dữ liệu & quyền
- Quản trị viên chỉ thấy và sửa mẫu của khách sạn đang mở; không thấy mẫu của khách sạn khác (A-10, A-101, INV-05). `HotelId` không do client gửi (A-83).
- Quyền theo `Controller/Action` ở SSO (A-09), theo luật R67 của khung (tên theo bản chất hành động): `NotificationTemplate/Index` (xem danh sách, nạp một mẫu, đếm, Xem trước), `Edit` (thêm, sửa, `BatchActivate`, `BatchDeactivate`), `Delete` (xoá đơn, `BatchDelete`); KHÔNG có quyền riêng `Create`, `Preview`; không có `CopyShared`, `Export`, `Import` (A-101). Luồng phẳng cấp tất cả cho vai trò quản trị (D12). Mã truy vết SRS (không dùng làm tên quyền): M14-F01-VIEW, -ADD, -EDIT, -DELETE, -PREVIEW.
- Script nạp bộ mẫu mặc định chạy ngoài ứng dụng, không qua kiểm quyền.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `NotificationTemplate` | SELECT | `Id`, `HotelId`, `Code`, `Name`, `TriggerCode`, `Channel`, `Subject`, `BodyTemplate`, `IsActive`, `RowVersion`, `CreatedDate`, `UpdatedDate` (luôn lọc `HotelId` của khách sạn đang mở) |
| `NotificationTemplate` | INSERT | `HotelId`, `Code`, `Name`, `TriggerCode`, `Channel`, `Subject`, `BodyTemplate`, `IsActive`, `CreatedDate`, `CreatedUser`; `RowVersion` do CSDL sinh. Cũng là thao tác của script nạp bộ mặc định: một bộ cho mỗi khách sạn đang có, `CreatedUser` 0, chỉ dòng còn thiếu theo (`HotelId`, `Code`) |
| `NotificationTemplate` | UPDATE | `Name`, `Subject`, `BodyTemplate`, `IsActive`, `UpdatedDate`, `UpdatedUser` (sửa đơn kèm so `RowVersion`; Bật / Tắt hàng loạt chỉ `IsActive` và hai cột kiểm toán); `Code`, `TriggerCode`, `Channel`, `HotelId` KHÔNG đổi |
| `NotificationTemplate` | DELETE | từng dòng theo `Id` thuộc khách sạn đang mở, chỉ khi `IsActive` false và không còn tham chiếu (cũng áp cho từng dòng của xoá hàng loạt) |
| `NotificationRule` | SELECT COUNT | `HotelId`, `TemplateId`, `IsActive` — đếm tham chiếu khi xoá, đếm quy tắc hoạt động khi tắt mẫu (đơn và hàng loạt); chức năng này KHÔNG ghi bảng này (quy tắc mặc định nạp khi sinh #43, F-14-02) |
| `NotificationLog` | SELECT COUNT | `HotelId`, `TemplateId` — đếm tham chiếu khi xoá mẫu |
| `Hotel` | SELECT | `Id` — script nạp bộ mặc định duyệt các khách sạn đang có |
| `adm.Log` (lõi; không khai ở front matter, A-67) | INSERT | một dòng thao tác mỗi thêm, xoá; một dòng mỗi trường đổi khi sửa hoặc Bật / Tắt hàng loạt: "trường: cũ → mới" (riêng `BodyTemplate` chỉ "đã đổi"), `DepartmentId` = khách sạn |

Phần nhận EV-18 qua `EventInbox` của lõi HOÃN theo A-101 [chờ A-55; PMS chưa có bảng này và không khai ở `tables:`]. `CommandRequest` không dùng (SRS không đặt `RequestId` cho các thao tác mẫu).

## Giao diện
[dev duyệt 2026-11-29] (A-101) cho phần đổi: mẫu theo khách sạn đang mở (bỏ bước chọn phạm vi M0, bỏ «Tạo bản riêng» M5 và cảnh báo mẫu chung), Bật / Tắt / Xoá hàng loạt, không Xuất / Nhập Excel; phần còn lại giữ bản dev duyệt 2026-11-21 (Q-70, theo mặc định; A-81).

Căn cứ: loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`list`, `form-dialog`, `detail-dialog`, `confirm` trong `fe-ui-catalog.yaml`; `ux/kinds/list.md`, `form-dialog.md`, `confirm.md`, `detail-dialog.md`); cột, ô, nút lấy từ bảng Hành động và nút, bảng Trường dữ liệu của SRS (`04_F01_mau-thong-bao`), thông điệp lấy từ SRS. **SRS chỉ mô tả bằng chữ, không có mockup** nên bố cục chi tiết là thiết kế mới của AI (D10). Áp điểm chung C1, C2, C4, C5 của đợt 1 (chip trạng thái, nút Lịch sử, một hộp thêm / sửa, tìm ở tiêu đề cột). Màn xem riêng: không có (đã có hộp sửa và hộp xem trước, D11). Chi tiết của phần hàng loạt (nội dung hộp M7, vị trí menu) là [AI đề xuất] theo bộ list chuẩn.

**Màn và luồng.** M1 Danh sách mẫu (`list`) → bấm **Thêm mới**, hoặc bấm đúp / nút Sửa trên dòng → M2 Hộp thêm / sửa mẫu (`form-dialog`, `dialog-lg`, dùng chung cho thêm và sửa) → bấm **Xem trước** → M3 Hộp xem trước (`detail-dialog`, `dialog-lg`, MỞ CHỒNG lên M2, không đóng M2) → bấm **Xoá** trong M2 → M4 Xác nhận xoá (`confirm`, `dialog-md`). Tắt mẫu đang được dùng, mẫu nhắc thiếu `{{OptOutText}}` khi Lưu → M6 Xác nhận cảnh báo (`confirm`, `dialog-md`, nút Xác nhận / Từ chối). Chọn dòng bằng ô chọn rồi mở menu **Hành động (N)**: Bật ghi ngay; Tắt mở M7 khi còn quy tắc hoạt động tham chiếu; Xoá hàng loạt mở M8; mọi thao tác hàng loạt xong thì hiện bảng kết quả từng dòng (hộp kết quả hàng loạt của lõi).

**M0 — Chọn phạm vi.** BỎ theo A-101: không có chip phạm vi; vào màn là lưới mẫu của khách sạn đang mở.

**M1 — Danh sách mẫu.** Đầu trang: tiêu đề, nút `Thêm mới` (chính), `Lịch sử`, trợ giúp; menu `Hành động (N)` hiện khi có dòng được chọn: Bật · Tắt · Xoá hàng loạt (không có "Xuất đã chọn"). Hàng chip trạng thái: *Tất cả · Hoạt động · Ngừng hoạt động* (kèm số đếm). Lưới (ô chọn dòng, rồi ≤ 8 cột hiện mặc định): STT · Mã · Tên · Loại thông báo (tên tiếng Việt, mã nhỏ bên dưới) · Kênh (pill xám có icon: Email, SMS, Nội bộ) · Tiêu đề · Trạng thái (pill có viền: "Hoạt động" xanh, "Ngừng hoạt động" xám) · Ngày sửa; Ngày tạo ẩn mặc định, bật được. Không có cột khách sạn. Hàng tìm ở tiêu đề cột (Mã, Tên, Tiêu đề; Loại thông báo, Kênh, Trạng thái là ô chọn nhiều); sắp mặc định ngày tạo mới nhất trước; phân trang 50 dòng. Rỗng chưa có dữ liệu: "Chưa có mẫu thông báo" + nút "Thêm mẫu"; rỗng do lọc: câu riêng + "Xóa bộ lọc"; lỗi tải: "Thử lại".

**M2 — Hộp thêm / sửa mẫu (`dialog-lg`).** [UI/UX đợt 5, dev duyệt 2026-12-09 «ok duyệt, làm đi»] Bảy ô chia BA nhóm có tiêu đề (`h3.g-h6` kèm biểu tượng), thứ tự Tab = thứ tự gõ: *Nhóm "Loại và kênh"*: Loại thông báo* (ô chọn mười bốn loại, nhóm theo Giao dịch / Nhắc và tiếp thị / Vận hành) · Kênh* (ô chọn, chỉ còn kênh cho phép của loại) · Mã* (chữ, ≤ 50, tự đổi chữ hoa) · Tên* (chữ, ≤ 200). *Nhóm "Nội dung"*: Tiêu đề* (một dòng, ≤ 200; Email và Internal bắt buộc, SMS khoá và trống kèm ghi chú "SMS không có tiêu đề") · Nội dung* (nhiều dòng, ≥ 6 dòng, kèm bộ đếm "n / giới hạn của kênh"); dấu * do lõi vẽ từ bộ kiểm bắt buộc của ô (nhãn không gõ tay), ô để trống hiện câu chung của lõi «Thông tin này bắt buộc» (bộ kiểm vẫn mang câu riêng ở messageKey nhưng lõi hiện câu chung — nợ lõi, xem backlog), còn quá độ dài / sai dạng giữ đúng câu của đặc tả ("Nội dung không được trống và tối đa [N] ký tự"). *Nhóm "Tuỳ chọn khác"* (ít đụng tới, đứng cuối): Hoạt động (công tắc, bật sẵn). Dưới ô Nội dung là hàng **biến cho phép** của loại (mỗi biến một chip, bấm để chèn vào ô đang nhập, rê chuột hiện nghĩa của biến; biến chỉ có ở một vài loại như `{{BookingTerms}}`, `{{OptOutText}}` chỉ hiện đúng loại, kênh). Khi sửa: Mã, Loại thông báo, Kênh `readonly` (không đổi được). Nút: `Lưu` (chính; chỉ khoá khi đang xử lý hoặc thiếu quyền — ô còn lỗi thì bấm Lưu hiện đủ lỗi dưới ô và nhảy tới ô sai đầu tiên, máy chủ vẫn từ chối dữ liệu sai), `Xem trước` (viền; khoá khi chưa chọn loại, kênh hoặc chưa nhập nội dung), `Đóng`, `Xoá` (chỉ khi sửa; khoá khi đang xử lý), biểu tượng hợp lệ, `Lịch sử` ở đầu hộp khi sửa. KHÔNG có "Lưu và thêm mới". Lỗi hiện dưới đúng ô; lỗi `CONCURRENT_EDIT` hiện `g-note` tông lỗi ở đầu thân kèm nút "Nạp lại".

**M3 / M4 / M6.** M3 (xem trước, chỉ đọc, footer chỉ nút `Đóng`): hai khối "Tiêu đề" và "Nội dung" với giá trị xem trước của biến; chữ phụ "Giá trị xem trước cố định, không phải dữ liệu thật". M4: tiêu đề "Xoá mẫu [Mã]?", câu nêu hậu quả "Mẫu bị xoá vĩnh viễn"; nút `Xoá` (nguy hiểm) / `Huỷ`; mẫu đang hoạt động hoặc còn tham chiếu thì hiện lỗi của R-14-01-14 thay cho hộp xác nhận. M6: hai nội dung theo R-14-01-13 và R-14-01-12; nút `Xác nhận` (chính) / `Từ chối`.

**M5 — Hộp chọn mẫu chung.** BỎ theo A-101.

**M7 — Xác nhận Tắt hàng loạt (`confirm`, `dialog-md`).** Tiêu đề "Tắt [N] mẫu?"; câu nêu tổng số quy tắc hoạt động đang dùng các mẫu đã chọn, kèm danh sách mã mẫu và số quy tắc của từng mẫu; câu hậu quả "Thông báo dùng các mẫu này sẽ bị bỏ qua"; nút `Xác nhận` (chính) / `Từ chối` [AI đề xuất câu chữ]. Không mở khi tổng bằng 0.

**M8 — Xác nhận Xoá hàng loạt.** Hộp xác nhận phá huỷ chuẩn của lõi có ô "Tôi hiểu…"; sau đó bảng kết quả hàng loạt của lõi nêu từng dòng không xoá được kèm lý do (R-14-01-38).

**Hình phác (M1 / M2).**
```
 M1 [Thêm mới] [Lịch sử]                                              (có dòng chọn: [Hành động (2) v] Bật · Tắt · Xoá)
 Tất cả | Hoạt động | Ngừng hoạt động
 [ ] STT Mã                       Tên              Loại thông báo      Kênh    Tiêu đề                 Trạng thái
 [x]  1  TPL_BOOKING_CONFIRMED_E  Xác nhận đặt…   Đặt phòng thành…   Email   Xác nhận đặt phòng {{…  Hoạt động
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
| UI-14-01-1 | BỎ theo A-101: không còn bước chọn phạm vi; danh sách luôn là mẫu của khách sạn đang mở | — |
| UI-14-01-2 | Tìm ở **tiêu đề cột** (Mã, Tên, Tiêu đề) thay "ô tìm nhanh" chung của SRS (luật L4); tìm theo `Code`, `Name`, `Subject` vẫn làm được | Thêm một ô "Tìm nhanh" chung ngoài lưới: trái luật L4 của khung FE, cần ngoại lệ có tên |
| UI-14-01-3 | Chip trạng thái dùng chữ của SRS "Hoạt động / Ngừng hoạt động" (cột `IsActive`), khác chữ "Sử dụng / Ngừng sử dụng" ở danh mục MOD-01, MOD-02 (C1) | Dùng đúng chữ danh mục chung C1 cho thống nhất toàn phần mềm |
| UI-14-01-4 | Lưới hiện mặc định 8 cột (SRS có 8 cột cộng STT là 9): ẩn Ngày tạo, bật lại ở cấu hình cột | Hiện đủ 9 cột (trái luật "≤ 8 cột hiện mặc định") hoặc bỏ cột Tiêu đề |
| UI-14-01-5 | Hộp thêm / sửa `dialog-lg`, hai nhóm ô (RD-74), Xem trước mở chồng một hộp `detail-dialog` riêng (hành động chỉ đọc không đóng hộp sửa, E5) | Khung xem trước đặt cạnh ô nội dung trong hộp `dialog-2xl`, cập nhật khi gõ: tiện hơn nhưng lệch nút "Xem trước" của SRS và tốn bề ngang |
| UI-14-01-6 | Chip biến cho phép: bấm chèn `{{Tên}}` vào vị trí con trỏ của ô đang nhập (Tiêu đề hoặc Nội dung) — chưa kiểm template nào của khung có control chèn tại con trỏ; làm bằng chip của khung cộng mã component chèn theo vị trí chọn của ô nhập | Bấm chip chỉ nối biến vào CUỐI ô đang nhập, hoặc chỉ sao chép vào bộ nhớ tạm (đơn giản hơn, kém tiện) |
| UI-14-01-7 | Loại thông báo hiện tên tiếng Việt kèm mã (ví dụ "Đặt phòng thành công (EV-01)") lấy từ bảng danh mục loại thông báo của SRS | Chỉ hiện mã (`EV-01`) cho khỏi phải giữ bảng tên ở mã; người quản trị khó đọc |
| UI-14-01-8 | BỎ theo A-101: không còn mẫu chung nên không có dải cảnh báo mẫu chung | — |
| UI-14-01-9 | [dev duyệt 2026-11-29] (A-101): không có Xuất / Nhập Excel và không in | — |
| UI-14-01-10 | [dev duyệt 2026-11-29] (A-101): có ô chọn dòng và menu "Hành động (N)": Bật · Tắt · Xoá hàng loạt, giữ cảnh báo và chặn của đặc tả | — |
| UI-14-01-11 | [AI đề xuất] Tắt hàng loạt dùng MỘT hộp xác nhận chung (M7); Bật hàng loạt không hỏi | Bỏ qua mẫu đang được dùng và chỉ tắt phần còn lại (người dùng phải tắt lẻ từng mẫu còn lại) |

## Còn mở
- Giao diện: phần đổi do A-101 dev duyệt ngày 2026-11-29; phần giữ nguyên dev đã duyệt theo mặc định ngày 2026-11-21 (A-81). UI/UX phức tạp HOÃN, ghi nợ (A-101).
- **Chi tiết AI tự đặt theo A-101, chờ dev xác nhận:** phép kiểm xác nhận ở máy chủ và hộp chung của Tắt hàng loạt (R-14-01-37); Bật hàng loạt không cảnh báo `{{OptOutText}}` (R-14-01-36); trần 100 mã một lô và lô không so `RowVersion` (R-14-01-35); script nạp lấy mọi khách sạn kể cả Ngừng sử dụng (R-14-01-23); mẫu của khách sạn khác trả 403 theo H1 thay câu "Dữ liệu không tồn tại" của SRS (R-14-01-1).
- **Khách sạn mới (A-101 làm sau, ĐÃ ĐỔI theo A-107: tự nạp đồng bộ khi tạo — xem R-14-01-25; phần còn lại của dòng này là lịch sử):** chưa có cơ chế tự nạp mười bảy mẫu khi tạo khách sạn (R-14-01-24, R-14-01-25). Khi làm: nối EV-18 qua outbox và inbox của lõi [chờ A-55], sau commit, lỗi không chặn tạo khách sạn; tác động bảng của K77 bên MOD-14 ở F-02-01.
- **Script nạp mười bảy mẫu** chưa viết: viết khi sinh #42 (R-14-01-23). Script chuyển `HotelId` sang NOT NULL đã có ở repo phần mềm (`scripts/sql/2026-11-29_thong-bao-mau-quy-tac-theo-khach-san.sql`) và chạy trước.
- **SRS lệch do A-101:** BR-M14-001, -017, -018 (mẫu chung, chọn phạm vi, tạo bản riêng, cảnh báo mẫu chung) và phần EV-18 của BR-M14-019 không áp dụng; SRS ở `doc/` giữ nguyên.
- **A-81** (điểm AI tự đặt ở bảng MOD-14, dev đã duyệt theo mặc định ngày 2026-11-21 (A-81)) liên quan chức năng này: (a) `NotificationTemplate` có CHECK miền `TriggerCode`, CHECK cặp (`TriggerCode`, `Channel`) và CHECK `Subject` theo kênh, nên thêm loại hoặc kênh mới phải nới CHECK bằng script migration; (b) KHÔNG đặt CHECK độ dài `BodyTemplate` theo kênh vì OQ-M14-012 còn mở; (c) `RowVersion` kiểu `rowversion` (lần đầu ở dự án; đã chạy được với công cụ cài đặt, A-74); (d) dữ liệu khởi tạo không `INSERT` ở tệp bảng (A-64), nạp bằng script riêng (A-101); (e) `CreatedUser` NOT NULL = 0 trái BR-M14-110 điểm (b). Đang dùng mặc định "chấp nhận như đã viết".
- **SRS lệch số mẫu:** "Hậu điều kiện" của M14-F01 ghi "đủ mười sáu mẫu" còn bảng dữ liệu khởi tạo, BR-M14-019 và AC-M14-021 đều là mười bảy; đang theo mười bảy.
- **OQ-M14-010** (SRS, mở): nội dung mẫu mặc định do người viết soạn, khách sạn sửa được; chưa có người xác nhận nội dung. Đang dùng nguyên văn bảng khởi tạo.
- **OQ-M14-001** (SRS, mở): kênh mặc định và nhóm sự kiện bắt buộc; mười bảy mẫu tạo đủ, bốn mẫu SMS và hai mẫu Email (`BIRTHDAY_GREETING`, `EV-20`) đi kèm quy tắc không hoạt động (quy tắc nạp khi sinh #43). Đang dùng mặc định của SRS.
- **OQ-M14-011** (SRS, mở): `Code`, `Name`, `RowVersion` do người viết thêm ngoài từ điển dữ liệu. Đang giữ như đã viết.
- **OQ-M14-012** (SRS, mở): định dạng và ngôn ngữ nội dung; giai đoạn 1 chỉ văn bản thuần một ngôn ngữ, giới hạn 20000 / 500 / 2000 ký tự theo kênh. HTML và đa ngôn ngữ để sau.
- **OQ-M14-022** (SRS, mở, chờ pháp chế PC-5): nội dung `{{OptOutText}}` và cách xử lý từ chối; đang dùng câu hướng dẫn liên hệ khách sạn, không xử lý trả lời "STOP", không có liên kết huỷ nhận.
- **OQ-M14-026, OQ-M14-028, OQ-M14-036, OQ-M14-050** (SRS, mở): bốn mẫu do người viết thêm (`TPL_NIGHT_AUDIT_WARNING_ALERT_INTERNAL`, `TPL_CHANNEL_NO_ROOM_ALERT_INTERNAL`, hai mẫu SMS giao dịch, mẫu Email chào mừng) và cặp quy tắc đi kèm; đang chấp nhận như đã viết; không thêm mẫu Email nhắc trả phòng (`CHECKOUT_REMINDER` mặc định chưa có kênh nào hoạt động).
- **OQ-M14-040** (SRS, mở): không lưu phiên bản mẫu (không có `TemplateRevision`); thêm sau bằng bảng và cột trống được nếu cần tra lại nội dung khách đã nhận.
- **OQ-M14-041** (SRS, mở): mẫu mặc định đã xoá thật được thêm lại ở lần chạy script nạp kế tiếp; đang chấp nhận (R-14-01-26). Hộp xác nhận xoá không còn dòng nêu việc này (R-14-01-15).
- **OQ-M14-051** (SRS, mở): biến `{{BookingTerms}}` chỉ ở `BodyTemplate` mẫu `EV-01` Email, in nguyên văn kể cả dòng xuống hàng; `EV-20` không in điều khoản.
- Nhật ký `adm.Log`: `BodyTemplate` chỉ ghi "đã đổi" (R-14-01-31) là điều AI đề xuất; dev hoặc lõi xác nhận. `adm.Log` chỉ ghi thêm nên không rút lại được.
- Mã lỗi, tên quyền và cách bắt buộc xác nhận cho lời gọi thẳng API là tên gợi ý [AI đề xuất], chốt ở GĐ 6.
- **A-107 (2026-11-29): mười bảy mẫu mặc định của khách sạn MỚI được nạp ĐỒNG BỘ trong giao dịch tạo khách sạn (bên nhận EV-18 của MOD-02), thay phần «EV-18 không đồng bộ, HOÃN» của A-101. Khách sạn có trước nạp bằng script.**
