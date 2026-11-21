---
id: F-14-02
name: Quy tắc thông báo
module: Notification
module_no: 14
actor: QUAN_TRI — Quản trị viên
trang_thai: de-xuat
ma: chua-sinh
sources: [16_NEW_BusinessFlow §4 §2.11 §2.12, doc/modules/MOD-14_thong-bao-tu-dong/04_F02_quy-tac-thong-bao.md, doc/modules/MOD-14_thong-bao-tu-dong/01_quy-tac-chung.md, doc/modules/MOD-14_thong-bao-tu-dong/05_du-lieu.md, A-09, A-10, A-18, A-49, A-51, A-55, A-56, A-59, A-60, A-62, A-64, A-67, A-68, A-74, Q-57, Q-69, Q-70, DC-07, DC-12, DC-14, CF-22, CR-07, CR-10, EV-18, EP-03, EP-13, INV-05, OQ-M14-001, OQ-M14-010, OQ-M14-011, OQ-M14-021, OQ-M14-022, OQ-M14-026, OQ-M14-028, OQ-M14-036, OQ-M14-041, OQ-M14-050]
tables:
  - sql-table/NotificationRule.sql | doc-ghi
  - sql-table/NotificationTemplate.sql | chi-doc
  - sql-table/NotificationHotelSetting.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
enums: [ENotificationChannel, ENotificationTriggerCode]
open: [OQ-M14-001, OQ-M14-010, OQ-M14-011, OQ-M14-021, OQ-M14-022, OQ-M14-026, OQ-M14-028, OQ-M14-036, OQ-M14-041, OQ-M14-050, Q-69, Q-70]
---

# F-14-02 — Quy tắc thông báo

## Mục tiêu
Khai báo, cho từng loại thông báo (`TriggerCode`) và từng kênh (`Channel`), mẫu nào được dùng (`TemplateId`) và với bốn loại mốc nhắc thì nhắc trước bao lâu (`LeadOffset`) và gửi lúc mấy giờ (`SendAtTime`), thay cho enum loại sự kiện và hằng số mốc nhắc của bản cũ (EP-03). Quy tắc chung (`HotelId` trống) áp dụng cho mọi khách sạn chưa có quy tắc riêng của loại đó; quy tắc riêng của khách sạn thay HẲN quy tắc chung của loại đó (BR-M14-025). Chức năng định nghĩa **tập quy tắc áp dụng** mà việc xử lý sự kiện và quét lịch (F-14-04, F-14-05) dùng để chọn quy tắc.

Thao tác gồm xem, thêm, sửa, xoá, tuỳ biến từ quy tắc chung (chép thành quy tắc riêng) và xem quy tắc đang áp dụng. Chức năng ở §4 của tệp luồng (cấu hình, tác nhân Quản trị viên `QUAN_TRI`), KHÔNG phải key quy trình (A-51): không đổi trạng thái hồ sơ, không có hành động nhật ký `EProcessLogAction`. Bộ mười bảy quy tắc chung mặc định do hàm khởi tạo của máy chủ BỔ SUNG khi MOD-14 nhận EV-18 (cùng hàm với bộ mẫu ở F-14-01); điểm nối với K77 ghi ở Còn mở. Cách xác định người nhận, kiểm đồng ý và gửi theo từng loại do F-14-04 xử lý, không nằm ở đây.

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO và có vai trò Quản trị viên (quyền theo `Controller/Action` ở SSO, A-09; luồng phẳng D12).
- Khi vào chức năng người dùng chọn MỘT phạm vi: Chung (`HotelId` trống) hoặc khách sạn đang mở (A-10); chọn rồi không đổi (BR-M14-001).
- Quy tắc cần ít nhất một mẫu hoạt động đúng loại thông báo, kênh và phạm vi (tạo ở F-14-01); chưa có thì không lưu được (BR-M14-022, BR-M14-108).
- Tuỳ biến và xem quy tắc đang áp dụng chỉ ở phạm vi một khách sạn; tuỳ biến cần khách sạn chưa có quy tắc riêng của loại được chọn.
- Đọc `Hotel.Phone`, `Hotel.Email` (cảnh báo hướng dẫn từ chối nhận) và `NotificationHotelSetting.ScanIntervalMinutes` (cảnh báo chu kỳ quét); thiếu dòng tham số thì dùng mặc định 15 phút (CR-07).
- Bộ chung nhận EV-18 qua outbox / inbox dùng chung ở lõi [chờ A-55].

## Luồng chính
**Xem danh sách quy tắc** (M14-F02-VIEW)
1. Người dùng mở chức năng và chọn phạm vi: hệ thống hiện danh sách quy tắc của phạm vi, sắp theo `TriggerCode` rồi `Channel`, kể cả quy tắc không hoạt động.
2. Lọc theo Loại thông báo, Kênh, Trạng thái (Tất cả, Hoạt động, Ngừng hoạt động); đổi trang, đổi số dòng hoặc bấm tiêu đề cột. Dòng đăng ký loại mốc của module khác (`Channel` trống) hiện ở chế độ chỉ đọc.

**Thêm quy tắc** (M14-F02-ADD)
1. Bấm Thêm mới: hộp thoại trống, công tắc Hoạt động bật, `HotelId` là phạm vi đã chọn.
2. Chọn `TriggerCode`: danh sách `Channel` chỉ còn kênh cho phép; ô `LeadOffset` và `SendAtTime` hiện hoặc khoá theo loại; `SendAtTime` điền sẵn 09:00 khi bắt buộc, `LeadOffset` điền sẵn theo loại.
3. Chọn `Channel` rồi chọn mẫu: danh sách mẫu chỉ hiện mẫu đang hoạt động cùng `TriggerCode`, cùng `Channel` và đúng phạm vi; rỗng thì hiện thông điệp và khoá nút Lưu.
4. Nhập `LeadOffset`, `SendAtTime` nếu có, bấm Lưu: máy chủ kiểm trùng bộ ba, kênh, mẫu, `LeadOffset`, `SendAtTime`, cảnh báo thiếu điện thoại và email khách sạn (nhóm nhắc và tiếp thị), cảnh báo chu kỳ quét. Có lỗi thì hiện dưới ô sai, giữ hộp thoại, không ghi.
5. Hợp lệ (và đã xác nhận cảnh báo nếu có): ghi quy tắc, điền `CreatedDate` / `CreatedUser`, lõi ghi nhật ký; đóng hộp thoại và nạp lại danh sách.

**Sửa quy tắc** (M14-F02-EDIT)
1. Bấm Sửa trên một dòng: hệ thống nạp lại quy tắc mới nhất theo `Id` rồi mở hộp thoại; không còn hoặc thuộc khách sạn khác thì báo "Dữ liệu không tồn tại"; `TriggerCode` và `Channel` chỉ đọc; dòng đăng ký của module khác không mở được.
2. Đổi mẫu, `LeadOffset`, `SendAtTime` hoặc công tắc Hoạt động rồi bấm Lưu: kiểm như khi thêm.
3. Hợp lệ: ghi, điền `UpdatedDate` / `UpdatedUser`; lõi ghi nhật ký mỗi trường đổi; đóng hộp thoại và nạp lại danh sách; thông báo xử lý sau thời điểm lưu theo giá trị mới.

**Xoá quy tắc** (M14-F02-DELETE)
1. Bấm Xoá trong hộp thoại sửa: hệ thống kiểm `IsActive`; đang hoạt động thì chặn.
2. Không bị chặn: hộp thoại xác nhận (quy tắc riêng cuối cùng của một loại ở khách sạn thì nêu "Khách sạn sẽ dùng quy tắc chung của loại thông báo này"; quy tắc chung thuộc bộ mặc định thì nêu sẽ được tạo lại). Xác nhận thì xoá thật, lõi ghi nhật ký; từ chối thì giữ hộp thoại sửa.

**Tuỳ biến từ quy tắc chung** (M14-F02-COPY_SHARED)
1. Ở phạm vi một khách sạn bấm Tuỳ biến từ quy tắc chung: hộp thoại liệt kê các loại thông báo có quy tắc chung.
2. Chọn một loại rồi bấm Tạo: hệ thống kiểm khách sạn chưa có quy tắc nào của loại đó; đã có thì chặn "Khách sạn đã có quy tắc cho loại thông báo này".
3. Chưa có: chép mọi quy tắc chung của loại (mỗi kênh một dòng) thành quy tắc của khách sạn trong MỘT lần ghi, lõi ghi nhật ký, nạp lại danh sách.

**Xem quy tắc đang áp dụng** (M14-F02-VIEW_EFFECTIVE)
1. Ở phạm vi một khách sạn bấm Xem quy tắc đang áp dụng: hệ thống chọn quy tắc áp dụng cho từng loại theo BR-M14-025.
2. Hiện bảng chỉ đọc, mỗi dòng một (`TriggerCode`, `Channel`) với nguồn Riêng hoặc Chung, mẫu, `LeadOffset`, `SendAtTime`; không ghi gì.

**Bổ sung bộ quy tắc chung mặc định** (Hệ thống, không có người thao tác)
1. MOD-14 nhận EV-18 sau commit của giao dịch tạo khách sạn, hoặc chạy hàm một lần cho phạm vi chung khi triển khai bản mới.
2. Với mỗi dòng của bảng dữ liệu khởi tạo (mười bảy dòng): tìm quy tắc chung theo (`TriggerCode`, `Channel`); thiếu thì tạo, trỏ tới mẫu chung cùng dòng (đã tìm hoặc vừa tạo theo `Code`, F-14-01); đã có thì KHÔNG sửa.
3. Không tạo quy tắc riêng cho khách sạn mới.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-14-02-1 | `HotelId` của quy tắc trống là quy tắc chung, có giá trị là quy tắc riêng của khách sạn; không đổi sau khi tạo. Phạm vi Chung hoặc khách sạn đang mở chọn MỘT lần khi vào, chọn rồi không đổi. Máy chủ đối chiếu `HotelId` của bản ghi với lệnh và từ chối khi sai kể cả gọi thẳng API; quy tắc của khách sạn khác coi như không tìm thấy, "Dữ liệu không tồn tại". Ngoại lệ INV-05: mọi khách sạn được đọc dòng `HotelId` trống, và chỉ ghi dòng trống khi phạm vi là Chung. | BR-M14-001, INV-05, D13, D89, A-10 |
| R-14-02-2 | Duy nhất theo (`HotelId`, `TriggerCode`, `Channel`) trong phạm vi, kể cả khi `Channel` trống và kể cả quy tắc không hoạt động; các quy tắc chung là một phạm vi. Trùng thì từ chối "Đã có quy tắc cho loại thông báo và kênh này trong phạm vi đã chọn". Chỉ mục duy nhất `UX_NotificationRule_HotelId_TriggerCode_Channel` là chốt cuối ở CSDL. | BR-M14-020, NotificationRule.sql |
| R-14-02-3 | `TriggerCode` bắt buộc, một trong mười bốn loại thông báo (enum `ENotificationTriggerCode`); `TriggerCode` và `Channel` KHÔNG đổi khi sửa (muốn đổi thì xoá và thêm lại). `TriggerCode` của dòng đăng ký loại mốc của module khác là chuỗi ngoài mười bốn giá trị nên CSDL không ép miền ở bảng này. | BR-M14-005, BR-M14-020, BR-M14-068, NotificationRule.sql |
| R-14-02-4 | `Channel` (0 Email, 1 SMS, 2 Internal; enum `ENotificationChannel`) PHẢI thuộc kênh cho phép của `TriggerCode` theo bảng "Danh mục loại thông báo": `EV-12` và `EV-20` chỉ Email; sáu loại vận hành chỉ Internal; các loại còn lại Email hoặc SMS. Sai thì chặn lưu "Loại thông báo này không dùng kênh đã chọn", kể cả gọi thẳng API. `CK_NotificationRule_TriggerCode_Channel` là lưới an toàn. | BR-M14-021, BR-M14-004, NotificationRule.sql |
| R-14-02-5 | `TemplateId` bắt buộc với mười bốn loại của MOD-14 (trống chỉ ở dòng đăng ký loại mốc của module khác, `Channel` cũng trống). Mẫu PHẢI cùng `TriggerCode` và cùng `Channel` với quy tắc, đang hoạt động khi chọn, và có `HotelId` trống hoặc bằng `HotelId` của quy tắc; quy tắc chung chỉ được chọn mẫu chung. Sai thì chặn lưu "Mẫu không khớp loại thông báo, kênh hoặc phạm vi của quy tắc". Kiểm chéo bảng do máy chủ làm (CSDL chỉ có `CK_NotificationRule_Channel_TemplateId`: cùng có hoặc cùng trống). | BR-M14-022, BR-M14-068, INV-16, A-60, A-62 |
| R-14-02-6 | Danh sách chọn mẫu chỉ hiện mẫu đang hoạt động thoả R-14-02-5; rỗng thì hiện "Chưa có mẫu hoạt động phù hợp, hãy tạo mẫu ở Mẫu thông báo" và khoá nút Lưu. Cột mẫu ở danh sách hiện `Code` và `Name` của mẫu kèm nhãn "ngừng hoạt động" khi mẫu của quy tắc không hoạt động. | BR-M14-108, BR-M14-014 |
| R-14-02-7 | `LeadOffset` (số nguyên) bắt buộc với `CHECKIN_REMINDER` (số ngày trước ngày nhận, 0 đến 30), `BIRTHDAY_GREETING` (số ngày trước ngày sinh, 0 đến 30), `CHECKOUT_REMINDER` (số phút trước giờ chuẩn trả phòng, 15 đến 720), `HOLD_UNTIL` (số phút trước hạn giữ phòng, 15 đến 1440); PHẢI để trống với mười loại còn lại. Điền sẵn khi chọn loại: 1 ngày, 0 ngày, 60 phút, 60 phút. Thông điệp (cả giao diện lẫn máy chủ): "Số ngày nhắc phải từ 0 đến 30", "Số phút nhắc trả phòng phải từ 15 đến 720", "Số phút nhắc hạn giữ phòng phải từ 15 đến 1440", "Loại thông báo này không dùng số nhắc". `CK_NotificationRule_LeadOffset` là lưới an toàn. | BR-M14-023, BR-M14-108, OQ-M14-021, NotificationRule.sql |
| R-14-02-8 | `SendAtTime` (giờ phút HH:mm UTC+7, giây luôn 0) bắt buộc với `CHECKIN_REMINDER` và `BIRTHDAY_GREETING`, điền sẵn 09:00; PHẢI để trống với mười hai loại còn lại (nhắc trả phòng dùng cửa sổ theo giờ chuẩn trả phòng). Sai thì "Giờ gửi phải có dạng HH:mm" hoặc "Loại thông báo này không dùng giờ gửi". `CK_NotificationRule_SendAtTime` là lưới an toàn. | BR-M14-024, BR-M14-108, BR-M14-002, NotificationRule.sql |
| R-14-02-9 | Số nhắc loại phút (`CHECKOUT_REMINDER`, `HOLD_UNTIL`) so với chu kỳ quét `ScanIntervalMinutes` chỉ CẢNH BÁO và cần xác nhận, KHÔNG chặn: (a) ở phạm vi một khách sạn, `LeadOffset` nhỏ hơn hai lần `ScanIntervalMinutes` của khách sạn (dòng tham số, thiếu thì mặc định 15) thì hiện "Chu kỳ quét của khách sạn là [x] phút, số phút nhắc nên không nhỏ hơn [2 lần chu kỳ quét] phút, nhắc có thể trễ hoặc bị bỏ lỡ"; (b) ở phạm vi Chung không chặn mức nào: đếm số khách sạn đang dùng quy tắc chung đó (không có quy tắc riêng cùng `TriggerCode`) mà hai lần `ScanIntervalMinutes` lớn hơn giá trị mới; có thì hiện "Có [n] khách sạn có chu kỳ quét quá lớn so với số phút nhắc này, nhắc ở các khách sạn đó có thể trễ hoặc bị bỏ lỡ" (chỉ số đếm, không nêu khách sạn nào) và cho lưu sau xác nhận. | BR-M14-103, CF-22, OQ-M14-047 (đã đóng) |
| R-14-02-10 | `IsActive` mặc định true khi thêm. Quy tắc không hoạt động vẫn được giữ trong danh sách; một khách sạn tắt một loại thông báo bằng cách giữ MỘT quy tắc riêng không hoạt động. | BR-M14-020, BR-M14-025 |
| R-14-02-11 | Chọn quy tắc áp dụng cho (khách sạn H, loại E): nếu H có ít nhất một quy tắc của E (hoạt động hay không) thì tập áp dụng là các quy tắc `IsActive` true của H cho E và BỎ mọi quy tắc chung của E; nếu H không có quy tắc nào của E thì tập áp dụng là các quy tắc `IsActive` true chung cho E. Dòng `HotelId` trống đọc theo ngoại lệ INV-05; quy tắc của khách sạn khác không bao giờ vào tập áp dụng. Đây là định nghĩa dùng chung của F-14-04, F-14-05 và hộp "Xem quy tắc đang áp dụng". | BR-M14-025, XF-17 bước 1, CF-03 |
| R-14-02-12 | Xoá quy tắc: chặn khi `IsActive` true với "Quy tắc đang hoạt động. Ngừng hoạt động trước khi xoá."; còn lại xoá thật sau hộp thoại xác nhận. Khi xoá quy tắc riêng cuối cùng của một `TriggerCode` ở khách sạn, hộp xác nhận nêu "Khách sạn sẽ dùng quy tắc chung của loại thông báo này". Nhật ký gửi đã ghi KHÔNG bị ảnh hưởng. | BR-M14-026, AC-M14-029 |
| R-14-02-13 | Hộp xác nhận xoá một quy tắc chung có (`TriggerCode`, `Channel`) thuộc bộ mười bảy quy tắc mặc định thêm dòng "Mẫu hoặc quy tắc mặc định sẽ được tạo lại khi có khách sạn mới hoặc khi triển khai bản mới; muốn ngừng dùng hãy tắt hoạt động"; quy tắc riêng của khách sạn hoặc không thuộc bộ mặc định không có dòng này. | BR-M14-110, OQ-M14-041, AC-M14-157 |
| R-14-02-14 | Tuỳ biến từ quy tắc chung (chỉ ở phạm vi một khách sạn): người dùng chọn một `TriggerCode`; hệ thống chép MỌI quy tắc chung của loại đó (mỗi `Channel` một dòng) thành quy tắc của khách sạn trong MỘT lần ghi, giữ `Channel`, `TemplateId`, `LeadOffset`, `SendAtTime`, `IsActive`. Khách sạn đã có quy tắc của loại đó (hoạt động hay không) thì chặn "Khách sạn đã có quy tắc cho loại thông báo này". Chép toàn bộ vì quy tắc riêng thay hẳn quy tắc chung. `TemplateId` giữ nguyên nên quy tắc riêng có thể trỏ mẫu chung (R-14-02-5 cho phép). | BR-M14-027, BR-M14-025, AC-M14-030 |
| R-14-02-15 | Xem quy tắc đang áp dụng (chỉ ở phạm vi một khách sạn): bảng chỉ đọc cho khách sạn đã chọn, mỗi dòng một (`TriggerCode`, `Channel`) thuộc tập áp dụng theo R-14-02-11, cột nguồn là "Riêng" hoặc "Chung", kèm mẫu, `LeadOffset`, `SendAtTime`. Dòng đăng ký loại mốc của module khác (`Channel` trống) không hiện. Chỉ đọc, không ghi gì. | BR-M14-028, AC-M14-031 |
| R-14-02-16 | Dòng đăng ký loại mốc của module khác (EP-13) có `Channel` và `TemplateId` trống; hiện ở danh sách chế độ chỉ đọc, KHÔNG sửa, KHÔNG xoá qua chức năng này và không do chức năng này tạo (module đăng ký nạp bằng dữ liệu khởi tạo của mình); MOD-14 không gửi thông báo cho loại mốc ngoài bốn loại của nó. Giai đoạn 1 chưa có dòng đăng ký nào. | BR-M14-020, BR-M14-068, EP-13 |
| R-14-02-17 | Mỗi `TriggerCode` thuộc đúng một nhóm (Giao dịch, Nhắc và tiếp thị, Vận hành) theo bảng danh mục cố định; nhóm quyết định việc kiểm đồng ý khi gửi (F-14-04) và KHÔNG đổi được ở quy tắc. Người nhận theo loại (người đặt, khách trong phòng, người mua, danh sách cảnh báo vận hành) cũng do danh mục quyết định, không khai ở quy tắc. | BR-M14-031, BR-M14-029, BR-M14-005 |
| R-14-02-18 | Ở phạm vi một khách sạn, bật hoặc lưu quy tắc HOẠT ĐỘNG của bốn loại nhắc và tiếp thị (`EV-03`, `CHECKIN_REMINDER`, `CHECKOUT_REMINDER`, `BIRTHDAY_GREETING`) khi `Hotel.Phone` và `Hotel.Email` đều trống thì hiện cảnh báo "Khách sạn chưa có điện thoại và email: hướng dẫn từ chối nhận thông báo sẽ trống" và chỉ lưu sau khi người dùng xác nhận; KHÔNG chặn. | BR-M14-108, BR-M14-099, OQ-M14-022 |
| R-14-02-19 | Mặc định theo kênh (hợp đồng 0.4.46): kênh Email bật, kênh SMS tắt. Bộ mười bảy quy tắc chung mặc định, mỗi quy tắc cùng `TriggerCode`, `Channel` và trỏ đúng mẫu cùng dòng của bộ mẫu (F-14-01): mười một quy tắc hoạt động (năm Email `EV-01`, `CHECKIN_REMINDER`, `EV-03`, `EV-12`, `EV-09`; sáu Internal `EV-13`, `EV-23`, `EV-14`, `HOLD_UNTIL`, `EV-10`, `EV-32`) và sáu quy tắc không hoạt động (bốn SMS `EV-03`, `CHECKOUT_REMINDER`, `EV-01`, `EV-09`; hai Email `BIRTHDAY_GREETING`, `EV-20`). `CHECKOUT_REMINDER` chỉ có mẫu SMS nên mặc định chưa có kênh nào hoạt động. | BR-M14-004, BR-M14-019, OQ-M14-001, OQ-M14-036, OQ-M14-050, OQ-M14-026, OQ-M14-028 |
| R-14-02-20 | Giá trị `LeadOffset` và `SendAtTime` của bộ quy tắc chung mặc định: `CHECKIN_REMINDER` 1 ngày lúc 09:00; `BIRTHDAY_GREETING` 0 ngày lúc 09:00; `CHECKOUT_REMINDER` 60 phút, không giờ gửi; `HOLD_UNTIL` 60 phút, không giờ gửi; mười loại còn lại để trống cả hai cột. Quy tắc chung `HOLD_UNTIL` hoạt động mặc định. | BR-M14-019, BR-M14-023, BR-M14-024, OQ-M14-021 |
| R-14-02-21 | Hàm khởi tạo bộ quy tắc chung chạy lại được và chỉ BỔ SUNG: tìm quy tắc chung theo (`TriggerCode`, `Channel`) với `HotelId` NULL; thiếu thì tạo và trỏ `TemplateId` tới mẫu chung cùng dòng (tìm theo `Code`, tạo mẫu trước nếu mẫu thiếu); đã có thì KHÔNG sửa, kể cả quy tắc khách sạn đã bật hoặc tắt. Chạy khi nhận EV-18 và một lần cho phạm vi chung khi triển khai bản mới; chạy lại không tạo thêm. | BR-M14-019, CR-10, LF-M14-12, AC-M14-021, AC-M14-125 |
| R-14-02-22 | MOD-14 KHÔNG tạo quy tắc, mẫu hay cấu hình nhà cung cấp riêng cho khách sạn mới: khách sạn mới dùng quy tắc chung (R-14-02-11), thiếu nhà cung cấp thì thông báo ghi dòng bỏ qua `KHONG_CO_NHA_CUNG_CAP` (F-14-04). | BR-M14-019, BR-M14-007, LF-M14-12 |
| R-14-02-23 | EV-18 được xử lý SAU commit của giao dịch tạo khách sạn (không đồng bộ): lỗi của MOD-14 KHÔNG làm hỏng hay chặn việc tạo khách sạn; sự kiện giao lại và hàm chạy lại được nên không tạo trùng. Khác `TimeSystem` của MOD-11 (EV-18 đồng bộ cùng giao dịch, lỗi thì không tạo khách sạn). | BR-M14-007, BR-M14-039, EV-18, F-02-01, Q-57, Q-69 |
| R-14-02-24 | Quy tắc chung mặc định đã bị xoá thật được tạo lại ở lần chạy hàm kế tiếp; MOD-14 chấp nhận và KHÔNG thêm bảng ghi nhận dòng đã tạo; muốn ngừng dùng thì tắt `IsActive` thay vì xoá. | BR-M14-110, OQ-M14-041 |
| R-14-02-25 | Dòng do hàm khởi tạo ghi có `CreatedDate` giờ UTC+7, `CreatedUser` = 0 (Hệ thống) và `UpdatedUser` để trống; hàm không có người đăng nhập nên không ghi `adm.Log` từng dòng [AI đề xuất]. Khác BR-M14-110 điểm (b) (SRS cho `CreatedUser` trống khi lõi chưa cấp người dùng hệ thống). | A-59, Q-69, BR-M14-110 [AI đề xuất] |
| R-14-02-26 | Sửa hoặc tắt quy tắc CHUNG (`HotelId` trống) hiện cảnh báo "Quy tắc chung: thay đổi áp dụng cho mọi khách sạn chưa có quy tắc riêng của loại này" và chỉ lưu sau khi người dùng xác nhận (cùng khuôn BR-M14-018 của mẫu chung); SRS chỉ đòi cảnh báo ở số nhắc loại phút (R-14-02-9). | BR-M14-018 (tương tự), BR-M14-025 [AI đề xuất] |
| R-14-02-27 | Bốn cột kiểm toán: `CreatedDate`, `CreatedUser` tự điền khi thêm (người đang đăng nhập); `UpdatedDate`, `UpdatedUser` để trống tới lần sửa đầu tiên rồi tự điền; người dùng không nhập; giờ UTC+7. | BR-M14-002, BR-M14-003, A-59 |
| R-14-02-28 | Mỗi thêm, sửa, xoá, tuỳ biến ghi nhật ký thao tác vào `adm.Log` của lõi, cùng giao dịch với dữ liệu: thêm và xoá mỗi lần MỘT dòng thao tác; sửa MỘT dòng cho mỗi trường đổi (`TemplateId`, `LeadOffset`, `SendAtTime`, `IsActive`) với `Action` = "trường: cũ → mới", `ObjectType` / `ObjectId` = chức năng / quy tắc, `DepartmentId` = khách sạn (A-56) hoặc 0 với quy tắc chung (cột `adm.Log.DepartmentId` NOT NULL) [AI đề xuất]; tuỳ biến mỗi quy tắc đã chép MỘT dòng thao tác thêm [AI đề xuất]. Quy tắc chỉ chứa mã và số, không có dữ liệu cá nhân. Xem danh sách, xem quy tắc đang áp dụng không ghi nhật ký. | BR-M14-003, A-67, DC-07 [AI đề xuất] |
| R-14-02-29 | Danh sách phân trang, lọc và đếm tổng ở máy chủ (DC-14, mặc định 50 dòng, tối đa 100); thứ tự mặc định `TriggerCode` rồi `Channel`, thứ tự phụ `Id`; bộ lọc Loại thông báo, Kênh, Trạng thái. Phạm vi một khách sạn chỉ liệt kê quy tắc riêng của khách sạn; quy tắc chung xem ở phạm vi Chung hoặc qua "Xem quy tắc đang áp dụng". | BR-M14-001, DC-14, SRS 04_F02 luồng xem danh sách |
| R-14-02-30 | Giá trị mới của quy tắc áp dụng cho thông báo xử lý SAU thời điểm lưu; dòng nhật ký gửi đã ghi và thông báo đang chờ thử lại không đổi theo. Chức năng thuộc §4 tệp luồng (A-51): không đổi trạng thái hồ sơ, không có key; Quản trị viên là tác nhân duy nhất. | SRS 04_F02 luồng sửa, A-51, A-49 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất]. Thông điệp theo SRS; câu không có ở SRS đánh dấu [AI đề xuất].

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Trùng bộ ba (`HotelId`, `TriggerCode`, `Channel`) | DUPLICATE | "Đã có quy tắc cho loại thông báo và kênh này trong phạm vi đã chọn", không ghi |
| `Channel` không thuộc kênh cho phép của `TriggerCode` | CHANNEL_NOT_ALLOWED | "Loại thông báo này không dùng kênh đã chọn", không ghi (kể cả gọi thẳng API) |
| Mẫu sai loại, kênh, phạm vi hoặc không hoạt động | TEMPLATE_MISMATCH | "Mẫu không khớp loại thông báo, kênh hoặc phạm vi của quy tắc", không ghi |
| Chưa có mẫu hoạt động phù hợp | NO_ACTIVE_TEMPLATE | "Chưa có mẫu hoạt động phù hợp, hãy tạo mẫu ở Mẫu thông báo"; khoá nút Lưu |
| `LeadOffset` thiếu hoặc ngoài khoảng của loại | LEAD_OFFSET_INVALID | "Số ngày nhắc phải từ 0 đến 30" / "Số phút nhắc trả phòng phải từ 15 đến 720" / "Số phút nhắc hạn giữ phòng phải từ 15 đến 1440", không ghi |
| `LeadOffset` có giá trị ở loại không dùng | LEAD_OFFSET_NOT_ALLOWED | "Loại thông báo này không dùng số nhắc", không ghi |
| `SendAtTime` thiếu hoặc sai dạng ở loại bắt buộc | SEND_AT_INVALID | "Giờ gửi phải có dạng HH:mm", không ghi |
| `SendAtTime` có giá trị ở loại không dùng | SEND_AT_NOT_ALLOWED | "Loại thông báo này không dùng giờ gửi", không ghi |
| Số nhắc loại phút nhỏ hơn hai lần chu kỳ quét (một khách sạn) hoặc có khách sạn có chu kỳ quét quá lớn (Chung) | CONFIRM_REQUIRED | Hiện hộp xác nhận theo R-14-02-9; chỉ ghi sau khi xác nhận; không chặn |
| Quy tắc nhắc và tiếp thị hoạt động mà khách sạn không có điện thoại và email | CONFIRM_REQUIRED | "Khách sạn chưa có điện thoại và email: hướng dẫn từ chối nhận thông báo sẽ trống"; chỉ ghi sau khi xác nhận |
| Sửa hoặc tắt quy tắc chung mà chưa xác nhận | CONFIRM_REQUIRED | Hiện cảnh báo của R-14-02-26 [AI đề xuất]; gọi thẳng API không kèm xác nhận thì trả cảnh báo và không ghi [AI đề xuất] |
| Đổi `TriggerCode`, `Channel` hoặc `HotelId` khi sửa (gọi thẳng API) | IMMUTABLE_FIELD | Từ chối, không ghi [AI đề xuất tên mã và câu chữ] |
| Sửa hoặc xoá dòng đăng ký loại mốc của module khác | REGISTERED_READONLY | Từ chối, không ghi [AI đề xuất tên mã và câu chữ] |
| Xoá quy tắc đang hoạt động | RULE_ACTIVE | "Quy tắc đang hoạt động. Ngừng hoạt động trước khi xoá." |
| Tuỳ biến khi khách sạn đã có quy tắc của loại | CUSTOMIZE_EXISTS | "Khách sạn đã có quy tắc cho loại thông báo này", không ghi |
| Tuỳ biến loại không có quy tắc chung | CUSTOMIZE_EMPTY | Từ chối, không ghi [AI đề xuất tên mã và câu chữ] |
| Tuỳ biến hoặc xem quy tắc đang áp dụng ở phạm vi Chung | NOT_ALLOWED | Nút không hiện; gọi thẳng API thì từ chối [AI đề xuất] |
| Quy tắc không còn, hoặc thuộc khách sạn khác | NOT_FOUND | "Dữ liệu không tồn tại" |
| Hàm khởi tạo lỗi khi xử lý EV-18 | INIT_FAILED | KHÔNG chặn tạo khách sạn; ghi lỗi hệ thống kèm `EventId`; sự kiện giao lại, hàm chạy lại không tạo trùng [AI đề xuất tên mã] |

## Phạm vi dữ liệu & quyền
- Quản trị viên thấy quy tắc của phạm vi đã chọn: Chung thấy quy tắc `HotelId` trống; một khách sạn thấy quy tắc riêng của khách sạn đó và đọc quy tắc chung khi tuỳ biến hoặc xem quy tắc đang áp dụng; không thấy quy tắc của khách sạn khác (A-10, INV-05).
- Chỉ ghi quy tắc chung khi phạm vi là Chung; ghi quy tắc riêng chỉ ở khách sạn đang chọn. Đếm số khách sạn vi phạm chu kỳ quét ở phạm vi Chung (R-14-02-9) chỉ trả số đếm, không nêu khách sạn nào [AI đề xuất cách đọc chéo khách sạn chỉ để đếm].
- Quyền theo `Controller/Action` ở SSO (A-09): tên gợi ý [AI đề xuất] `NotificationRule/Index` (xem), `Create`, `Edit`, `Delete`, `CopyShared`, `ViewEffective`; luồng phẳng cấp tất cả cho vai trò quản trị (D12). Mã truy vết SRS (không dùng làm tên quyền): M14-F02-VIEW, -ADD, -EDIT, -DELETE, -COPY_SHARED, -VIEW_EFFECTIVE.
- Hàm khởi tạo EV-18 chạy bằng người dùng hệ thống, không qua kiểm quyền.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `NotificationRule` | SELECT | `Id`, `HotelId`, `TriggerCode`, `Channel`, `TemplateId`, `LeadOffset`, `SendAtTime`, `IsActive`, `CreatedDate`, `UpdatedDate` (lọc `HotelId` theo phạm vi; tuỳ biến và xem quy tắc đang áp dụng đọc thêm dòng `HotelId` trống) |
| `NotificationRule` | INSERT | `HotelId` (theo phạm vi), `TriggerCode`, `Channel`, `TemplateId`, `LeadOffset`, `SendAtTime`, `IsActive`, `CreatedDate`, `CreatedUser`; tuỳ biến chép nhiều dòng một lần; hàm khởi tạo EV-18 ghi `HotelId` NULL và `CreatedUser` 0 |
| `NotificationRule` | UPDATE | `TemplateId`, `LeadOffset`, `SendAtTime`, `IsActive`, `UpdatedDate`, `UpdatedUser`; `HotelId`, `TriggerCode`, `Channel` KHÔNG đổi |
| `NotificationRule` | DELETE | một dòng theo `Id`, chỉ khi `IsActive` false và không phải dòng đăng ký của module khác |
| `NotificationTemplate` | SELECT | `Id`, `HotelId`, `Code`, `Name`, `TriggerCode`, `Channel`, `IsActive` — danh sách chọn mẫu, kiểm mẫu khớp loại, kênh, phạm vi, hiện `Code` và `Name` của mẫu. Phần TẠO mẫu của hàm EV-18 thuộc F-14-01 |
| `NotificationHotelSetting` | SELECT | `HotelId`, `ScanIntervalMinutes` — so với `LeadOffset` loại phút; ở phạm vi Chung đọc của mọi khách sạn dùng quy tắc chung đó chỉ để đếm; thiếu dòng thì mặc định 15 |
| `Hotel` | SELECT | `Id`, `Code`, `Name`, `Phone`, `Email`, `Status` — tên khách sạn ở ô phạm vi, cảnh báo thiếu điện thoại và email |
| `adm.Log` (lõi; không khai ở front matter, A-67) | INSERT | một dòng thao tác mỗi thêm, xoá, quy tắc chép khi tuỳ biến; một dòng mỗi trường đổi khi sửa: "trường: cũ → mới", `DepartmentId` = khách sạn hoặc 0 với quy tắc chung |

Nhận EV-18 qua `EventInbox` của lõi [chờ A-55]; PMS chưa có bảng này và không khai ở `tables:`. `CommandRequest` không dùng (SRS không đặt `RequestId` cho thao tác quy tắc).

## Giao diện
[AI đề xuất — chờ dev duyệt, Q-70] Căn cứ: loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`list`, `form-dialog`, `detail-dialog`, `confirm` trong `fe-ui-catalog.yaml`; `ux/kinds/list.md`, `form-dialog.md`, `confirm.md`, `detail-dialog.md`); cột, ô, nút lấy từ bảng Hành động và nút, bảng Trường dữ liệu của SRS (`04_F02_quy-tac-thong-bao`), thông điệp lấy từ SRS. **SRS chỉ mô tả bằng chữ, không có mockup** nên bố cục chi tiết là thiết kế mới của AI (D10). Áp điểm chung C1–C5 của đợt 1 (chip trạng thái, nút Lịch sử, không Xuất / Nhập Excel, một hộp thêm / sửa, tìm và lọc ở tiêu đề cột). Màn xem riêng của một quy tắc: không có (hộp sửa đủ; hộp "Quy tắc đang áp dụng" là hành động riêng của SRS, D11).

**Màn và luồng.** M0 Chọn phạm vi (hai chip: "Chung" và tên khách sạn đang mở) → M1 Danh sách quy tắc (`list`) → bấm **Thêm mới**, hoặc bấm đúp / nút Sửa trên dòng → M2 Hộp thêm / sửa quy tắc (`form-dialog`, `dialog-lg`, dùng chung) → bấm **Xoá** trong M2 → M3 Xác nhận xoá (`confirm`, `dialog-md`). Ở phạm vi một khách sạn: nút **Tuỳ biến từ quy tắc chung** → M4 Hộp chọn loại thông báo (`form-dialog`, `dialog-lg`, có bảng xem trước các quy tắc sẽ chép); nút **Xem quy tắc đang áp dụng** → M5 Hộp quy tắc đang áp dụng (`detail-dialog`, `dialog-xl`, chỉ đọc). Lưu quy tắc có cảnh báo (chu kỳ quét, thiếu điện thoại và email, quy tắc chung) → M6 Xác nhận cảnh báo (`confirm`, `dialog-md`, Xác nhận / Từ chối).

**M0 — Chọn phạm vi.** Nhãn "Phạm vi" và hai chip: *Chung (mọi khách sạn)* · *[Tên khách sạn đang mở]*; chọn một chip thì lưới tải và chip kia khoá, tooltip "Muốn đổi phạm vi, thoát màn hình rồi vào lại" (BR-M14-001). Hai nút Tuỳ biến và Xem quy tắc đang áp dụng chỉ hiện ở phạm vi một khách sạn.

**M1 — Danh sách quy tắc.** Đầu trang: tiêu đề, nút `Thêm mới` (chính), `Tuỳ biến từ quy tắc chung`, `Xem quy tắc đang áp dụng`, `Lịch sử`, trợ giúp. Hàng chip trạng thái: *Tất cả · Hoạt động · Ngừng hoạt động* (kèm số đếm). Lưới (≤ 8 cột hiện mặc định): STT · Loại thông báo (tên tiếng Việt, mã nhỏ bên dưới) · Kênh (pill xám có icon) · Mẫu (`Code` — `Name`; pill cam "ngừng hoạt động" khi mẫu tắt) · Số nhắc (ví dụ "1 ngày", "60 phút", "—") · Giờ gửi ("09:00" hoặc "—") · Trạng thái (pill có viền) · Ngày sửa; Ngày tạo ẩn mặc định. Lọc ở tiêu đề cột (Loại thông báo, Kênh, Trạng thái là ô chọn nhiều; Mẫu là ô chữ); sắp mặc định `TriggerCode` rồi `Channel`; phân trang 50 dòng. Dòng đăng ký của module khác: cột Kênh và Mẫu hiện "—", pill xám "Đăng ký của module khác", không có nút Sửa, bấm đúp không mở hộp. Rỗng chưa có dữ liệu: "Chưa có quy tắc thông báo" + nút "Thêm quy tắc" (ở phạm vi khách sạn thêm câu "Khách sạn đang dùng quy tắc chung; bấm Tuỳ biến để tạo quy tắc riêng"); rỗng do lọc: câu riêng + "Xóa bộ lọc"; lỗi tải: "Thử lại".

**M2 — Hộp thêm / sửa quy tắc (`dialog-lg`).** Sáu ô chia hai nhóm có tiêu đề. *Nhóm "Áp dụng cho"*: Loại thông báo* (ô chọn mười bốn loại, nhóm theo Giao dịch / Nhắc và tiếp thị / Vận hành) · Kênh* (ô chọn, chỉ còn kênh cho phép của loại) · Hoạt động (công tắc, bật sẵn). *Nhóm "Mẫu và thời điểm"*: Mẫu* (ô chọn có tìm, chỉ mẫu hoạt động đúng loại, kênh, phạm vi; mỗi dòng "Mã — Tên" kèm chữ phụ "mẫu chung" hoặc "mẫu riêng") · Số nhắc* (số nguyên; nhãn đổi theo loại: "Nhắc trước ngày nhận (ngày)", "Chúc trước ngày sinh (ngày)", "Nhắc trước giờ trả phòng (phút)", "Nhắc trước hạn giữ phòng (phút)"; điền sẵn 1, 0, 60, 60; với mười loại còn lại ô khoá `disabled` và trống kèm ghi chú "Loại này gửi ngay khi có sự kiện, không dùng số nhắc") · Giờ gửi* (ô giờ HH:mm, điền sẵn 09:00 ở hai loại bắt buộc; các loại khác khoá và trống kèm ghi chú). Khi sửa: Loại thông báo và Kênh `readonly`. Danh sách mẫu rỗng: ô Mẫu hiện "Chưa có mẫu hoạt động phù hợp, hãy tạo mẫu ở Mẫu thông báo" và khoá nút Lưu. Nút: `Lưu` (chính; khoá khi form chưa hợp lệ hoặc đang xử lý), `Đóng`, `Xoá` (chỉ khi sửa; khoá khi đang xử lý), biểu tượng hợp lệ, `Lịch sử` ở đầu hộp khi sửa. KHÔNG có "Lưu và thêm mới". Lỗi hiện dưới đúng ô.

**M3 / M4 / M5 / M6.** M3: tiêu đề "Xoá quy tắc [Loại] — [Kênh]?", câu hậu quả; riêng quy tắc riêng cuối cùng của loại ở khách sạn thêm "Khách sạn sẽ dùng quy tắc chung của loại thông báo này"; quy tắc chung thuộc bộ mặc định thêm câu sẽ được tạo lại; nút `Xoá` (nguy hiểm) / `Huỷ`; quy tắc đang hoạt động thì hiện lỗi "Quy tắc đang hoạt động. Ngừng hoạt động trước khi xoá." thay cho hộp xác nhận. M4: ô chọn Loại thông báo* (chỉ các loại có quy tắc chung; loại khách sạn đã có quy tắc riêng hiện mờ kèm "đã có quy tắc riêng" và không chọn được) và bảng chỉ đọc "Sẽ chép N quy tắc" (Kênh · Mẫu · Số nhắc · Giờ gửi · Hoạt động); nút `Tạo` khoá khi chưa chọn loại, `Đóng`. M5 (footer chỉ nút `Đóng`): chữ phụ "Quy tắc thực sự áp dụng cho [Tên khách sạn]; loại nào đã có quy tắc riêng thì quy tắc chung của loại đó không áp dụng"; lưới STT · Loại thông báo · Kênh · Nguồn (pill: "Riêng" xanh, "Chung" xám) · Mẫu · Số nhắc · Giờ gửi; không có hàng tìm (lưới con ít dòng). M6: ba câu theo R-14-02-9, R-14-02-18, R-14-02-26; nút `Xác nhận` (chính) / `Từ chối`.

**Hình phác (M1 / M2).**
```
 M0  Phạm vi: [ Chung ]  [ KS Mẫu ]     M1 [Thêm mới] [Tuỳ biến từ quy tắc chung] [Xem quy tắc đang áp dụng] [Lịch sử]
 Tất cả | Hoạt động | Ngừng hoạt động
 STT Loại thông báo        Kênh    Mẫu                              Số nhắc  Giờ gửi  Trạng thái
  1  Đặt phòng thành công  Email   TPL_BOOKING_CONFIRMED_EMAIL      —        —        Hoạt động
  2  Nhắc nhận phòng       Email   TPL_CHECKIN_REMINDER_EMAIL       1 ngày   09:00    Hoạt động
  3  Nhắc trả phòng        SMS     TPL_CHECKOUT_REMINDER_SMS        60 phút  —        Ngừng hoạt động
 M2 (lg)  Quy tắc thông báo                                    [Lịch sử]
  — Áp dụng cho —
  Loại thông báo* [ Nhắc trước ngày Check-in v ]   Kênh* [ Email v ]   Hoạt động (●)
  — Mẫu và thời điểm —
  Mẫu* [ TPL_CHECKIN_REMINDER_EMAIL — Nhắc nhận phòng (mẫu chung) v ]
  Nhắc trước ngày nhận (ngày)* [ 1 ]        Giờ gửi* [ 09:00 ]
                                          [Xoá] [Đóng] [Lưu]
```

**Điểm cần dev quyết**
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-14-02-1 | Phạm vi chọn MỘT lần khi vào bằng hai chip (Chung · khách sạn đang mở), sau đó khoá (BR-M14-001); "một khách sạn" là khách sạn đang mở ở ứng dụng (A-10) | Cho đổi chip tự do (lệch chữ "chọn rồi không đổi") hoặc chọn bất kỳ khách sạn trong tập được gán (cần endpoint danh sách khách sạn, lệch A-10) |
| UI-14-02-2 | Lọc Loại thông báo, Kênh, Trạng thái là ô lọc ở **tiêu đề cột** (luật L4), không thanh lọc riêng ngoài lưới; SRS không có ô tìm nhanh cho quy tắc | Hai ô chọn riêng ngoài lưới ở đầu trang: trái luật L4, cần ngoại lệ có tên |
| UI-14-02-3 | Chip trạng thái dùng chữ của SRS "Hoạt động / Ngừng hoạt động" (cột `IsActive`), khác chữ "Sử dụng / Ngừng sử dụng" ở danh mục MOD-01, MOD-02 (C1) | Dùng chữ danh mục chung C1 |
| UI-14-02-4 | Ô Số nhắc và Giờ gửi LUÔN hiện, khoá `disabled` kèm ghi chú khi loại không dùng (đúng "hiện hoặc khoá" của SRS) | Ẩn hẳn hai ô khi loại không dùng: gọn hơn, nhưng người dùng không biết loại đó gửi ngay khi có sự kiện |
| UI-14-02-5 | Ô Mẫu là ô chọn có tìm, ghi rõ "mẫu chung" hoặc "mẫu riêng" ở chữ phụ; không có nút tạo mẫu ngay trong hộp (tạo mẫu ở F-14-01) | Thêm nút "Tạo mẫu mới" mở hộp mẫu chồng lên: tiện nhưng nối hai chức năng, cần điều phối phạm vi và quyền |
| UI-14-02-6 | Hộp Tuỳ biến hiện mờ các loại khách sạn đã có quy tắc riêng và không cho chọn (máy chủ vẫn chặn theo R-14-02-14) | Cho chọn mọi loại rồi báo lỗi lúc bấm Tạo (đúng chữ SRS, thêm một lần thử sai) |
| UI-14-02-7 | Hộp "Quy tắc đang áp dụng" chỉ liệt kê quy tắc `IsActive` thuộc tập áp dụng (đúng BR-M14-028) | Thêm công tắc "Hiện cả loại chưa có quy tắc hoạt động" để thấy loại nào bị tắt hẳn: ngoài SRS, cần thêm cách tính phía máy chủ |
| UI-14-02-8 | Sửa hoặc tắt quy tắc CHUNG có hộp cảnh báo (R-14-02-26) cho cùng khuôn mẫu chung của F-14-01 [AI đề xuất] | Không cảnh báo, đúng chữ SRS (chỉ cảnh báo số nhắc loại phút); quản trị có thể tắt nhầm một loại cho mọi khách sạn |
| UI-14-02-9 | Dòng đăng ký loại mốc của module khác hiện ở danh sách, chỉ đọc, pill xám (BR-M14-020); giai đoạn 1 chưa có dòng nào | Ẩn hẳn khỏi danh sách: lệch chữ "hiện trong danh sách ở chế độ chỉ đọc" |
| UI-14-02-10 | Không có Xuất / Nhập Excel và không in (SRS: không xuất file, không in; điểm chung C3) | Thêm `Xuất Excel` theo chuẩn list: thêm endpoint `Export` |

## Còn mở
- Giao diện (Q-70): đang chờ dev duyệt; chưa duyệt thì không tự chốt các điểm UI-14-02-1…10.
- **Điểm nối với F-02-01 (K77, Q-57):** khi MOD-14 nhận EV-18 (phát ở bước 2 của XF-01, sau commit của giao dịch tạo khách sạn, không đồng bộ), hàm khởi tạo của máy chủ chỉ BỔ SUNG bộ quy tắc thông báo chung còn thiếu: mười bảy quy tắc `HotelId` NULL (mười một hoạt động, sáu không hoạt động, R-14-02-19), chạy lại được, tìm theo (`TriggerCode`, `Channel`), không sửa bản đã có, `CreatedUser` = 0 (R-14-02-21…25); phần mẫu đi kèm ở F-14-01. Lỗi của MOD-14 KHÔNG chặn tạo khách sạn (khác `TimeSystem` của MOD-11 cùng giao dịch). Tác động bảng của K77 bên MOD-14: ghi `NotificationTemplate` và `NotificationRule` (chỉ dòng chung còn thiếu). F-02-01 nay đã khai hai bảng này ở `tables:` và đã đóng Q-57 (A-75, 2026-11-21); mã Q-57 còn ở `open:` của tệp này cho tới khi người điều phối cập nhật. Nhận EV-18 qua outbox và inbox của lõi [chờ A-55].
- **Q-69** (điểm AI tự đặt ở bảng MOD-14, chờ dev duyệt) liên quan chức năng này: `NotificationRule` KHÔNG có CHECK miền `TriggerCode` (vì dòng đăng ký loại mốc của module khác); có CHECK cặp (`TriggerCode`, `Channel`), CHECK `Channel` và `TemplateId` cùng có hoặc cùng trống, CHECK `LeadOffset` và `SendAtTime` theo loại (nên thêm loại hoặc đổi khoảng phải nới CHECK bằng script migration); chỉ mục thường `IX_NotificationRule_TemplateId` cho DC-12; kiểm quy tắc khớp mẫu (cùng loại, kênh, phạm vi) cần bảng khác nên do máy chủ làm; dữ liệu khởi tạo do hàm nạp, không `INSERT` ở tệp bảng (A-64); `CreatedUser` NOT NULL = 0 trái BR-M14-110 điểm (b). Đang dùng mặc định "chấp nhận như đã viết".
- **Cách chạy hàm khởi tạo ngoài EV-18** (triển khai bản mới, hoặc ngay sau khi cài đặt trước khi có khách sạn nào): chốt ở GĐ 6 (script nạp riêng hoặc bước khởi động ứng dụng).
- **OQ-M14-001, OQ-M14-010, OQ-M14-036, OQ-M14-050, OQ-M14-026, OQ-M14-028** (SRS, mở): bộ quy tắc mặc định (kênh mặc định, nhóm bắt buộc, nội dung mẫu do người viết soạn, hai cặp SMS giao dịch, mẫu Email chào mừng, cảnh báo `EV-10` và `EV-32`); đang chấp nhận như SRS và R-14-02-19, -20.
- **OQ-M14-011** (SRS, mở): `IsActive` và `SendAtTime` của quy tắc do người viết thêm ngoài từ điển dữ liệu. Đang giữ như đã viết.
- **OQ-M14-021** (SRS, mở): nhắc hạn giữ phòng (`HOLD_UNTIL`) mặc định hoạt động, 60 phút, khoá nhắc theo ngày của hạn (đổi hạn trong cùng ngày không nhắc lại, thuộc F-14-05). Đang theo mặc định.
- **OQ-M14-022** (SRS, mở, chờ pháp chế PC-5): hướng dẫn từ chối nhận thông báo; khi khách sạn thiếu cả điện thoại và email chỉ cảnh báo khi bật quy tắc nhắc và tiếp thị (R-14-02-18), việc cho lưu chờ pháp chế.
- **OQ-M14-041** (SRS, mở): quy tắc mặc định đã xoá thật được tạo lại ở lần chạy hàm kế tiếp; đang chấp nhận và nêu ở hộp xác nhận xoá.
- Đếm khách sạn vi phạm chu kỳ quét ở phạm vi Chung (R-14-02-9 b) cần đọc `NotificationHotelSetting` của mọi khách sạn; chỉ trả số đếm. Đang giả định ngoại lệ đọc chéo khách sạn chỉ để đếm là chấp nhận được, dev xác nhận [AI đề xuất].
- Cảnh báo khi sửa hoặc tắt quy tắc chung (R-14-02-26), `DepartmentId` = 0 ở nhật ký của quy tắc chung (R-14-02-28), một dòng thao tác cho mỗi quy tắc chép khi tuỳ biến, tên quyền, mã lỗi và cách bắt buộc xác nhận cho lời gọi thẳng API là điều AI đề xuất, chốt ở GĐ 6. `adm.Log` chỉ ghi thêm nên không rút lại được.
