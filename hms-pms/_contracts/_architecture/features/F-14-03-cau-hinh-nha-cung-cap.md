---
id: F-14-03
name: Tham số gửi thông báo của khách sạn
module: Notification
module_no: 14
actor: QUAN_TRI — Quản trị viên
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §4 §2.11, doc/modules/MOD-14_thong-bao-tu-dong/04_F03_cau-hinh-nha-cung-cap.md, doc/modules/MOD-14_thong-bao-tu-dong/01_quy-tac-chung.md, doc/modules/MOD-14_thong-bao-tu-dong/05_du-lieu.md, A-09, A-10, A-18, A-49, A-51, A-56, A-59, A-60, A-62, A-67, A-68, A-74, A-83, A-101, Q-62, Q-69, Q-70, DC-07, DC-14, CF-03, CF-13, CF-22, CF-26, CR-07, CR-13, EP-03, INV-05, D90, OQ-M14-015, OQ-M14-019, OQ-M14-030, OQ-M14-031, OQ-M14-032]
tables:
  - sql-table/NotificationHotelSetting.sql | doc-ghi
  - sql-table/NotificationRule.sql | chi-doc
  - sql-table/NotificationLog.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
enums: [ENotificationTriggerCode]
open: []
---

# F-14-03 — Tham số gửi thông báo của khách sạn

## Mục tiêu
Cho từng khách sạn xem và sửa **tham số gửi thông báo** của mình trên MỘT trang: ngưỡng gộp đơn đoàn, số lần và giãn cách thử lại, tuổi tối đa của chuỗi thử lại, chờ gộp lô, chu kỳ quét, hạn lưu địa chỉ nhận và công tắc gửi thông báo giao dịch cho đơn kênh bán (CF-13, CF-22, CF-26). Tham số KHÔNG bắt buộc: khách sạn chưa lưu thì dùng giá trị mặc định (CR-07).

Nhà cung cấp gửi Email và SMS KHÔNG cấu hình ở PMS (A-101): hồ sơ nhà cung cấp, bí mật, tuyến gửi và nhật ký gửi dùng của module lõi `PTCore.Modules.Notification` và các màn của nó (R-14-03-36). Tên tệp và mã F-14-03 giữ nguyên. Chức năng ở §4 của tệp luồng (cấu hình, tác nhân Quản trị viên `QUAN_TRI`), KHÔNG phải key quy trình (A-51).

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO và có vai trò Quản trị viên (quyền theo `Controller/Action` ở SSO, A-09; luồng phẳng D12).
- Đang mở một khách sạn: máy chủ suy `HotelId` từ vai trò đang dùng, client không gửi (A-10, A-83); không có phạm vi chung.
- Lưu tham số KHÔNG cần đã cấu hình nhà cung cấp hay tuyến gửi ở lõi.
- Đếm dòng nhật ký sẽ bị che (khi hạ hạn lưu địa chỉ) đọc `NotificationLog`; so chu kỳ quét với số nhắc đọc `NotificationRule`.

## Luồng chính
**Xem tham số gửi thông báo** (M14-F03-VIEW)
1. Người dùng mở trang: hệ thống hiện chín ô với giá trị đã lưu của khách sạn đang mở; chưa có dòng thì hiện giá trị mặc định kèm thông báo chưa lưu.

**Sửa tham số gửi thông báo** (M14-F03-SETTING_EDIT)
1. Nút Lưu tham số khoá khi chưa đổi giá trị, kiểm chéo giữa các ô chưa đạt hoặc đang xử lý; giá trị ô chưa hợp lệ thì bấm Lưu hiện lỗi dưới ô và nhảy tới ô sai đầu tiên (UI/UX đợt 5).
2. Đổi một hoặc nhiều ô rồi bấm Lưu tham số: hệ thống kiểm khoảng từng ô, hai kiểm chéo (một chặn, một cảnh báo) và, khi hạ hạn lưu địa chỉ, đếm dòng nhật ký sẽ bị che.
3. Có ô ngoài khoảng: hiện lỗi dưới ô, giữ nguyên giá trị đang lưu, không ghi. Cần xác nhận (hạ hạn lưu địa chỉ, chu kỳ quét lớn so với số nhắc): hiện hộp xác nhận; từ chối thì không ghi.
4. Hợp lệ: ghi hoặc tạo dòng `NotificationHotelSetting` của khách sạn, điền `CreatedDate` / `CreatedUser` khi tạo hoặc `UpdatedDate` / `UpdatedUser` khi sửa; lõi ghi nhật ký mỗi trường đổi; xử lý thông báo sau thời điểm lưu dùng giá trị mới.

**Đã bỏ theo A-101:** xem danh sách, thêm, sửa, xoá cấu hình nhà cung cấp và Kiểm tra kết nối (M14-F03-ADD, -EDIT, -DELETE, -VERIFY).

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-14-03-1 | Tham số gửi thông báo là của MỘT khách sạn: `HotelId` bắt buộc, lấy từ khách sạn đang mở (suy từ vai trò, client không gửi) và không đổi sau khi tạo. Máy chủ chỉ đọc và ghi dòng của khách sạn đang mở (H1, `IHotelScoped`) và từ chối bản ghi của khách sạn khác, kể cả gọi thẳng API. Hồ sơ nhà cung cấp và tuyến gửi ở lõi dùng chung cho mọi khách sạn (R-14-03-36). | A-101, A-10, A-83, A-84, BR-M14-001, INV-05 |
| R-14-03-2 | BỎ theo A-101. Thay: kênh gửi ra ngoài ở lõi là `MessageChannel` (1 Email, 2 SMS); PMS đổi mã kênh 0 / 1 của mình khi gửi (F-14-04 R-14-04-56). | A-101 (trước: BR-M14-040, BR-M14-004) |
| R-14-03-3 | BỎ theo A-101. Thay: mã hồ sơ nhà cung cấp do lõi quản ở màn nhà cung cấp; PMS không nhập `ProviderCode`. | A-101 (trước: BR-M14-041, BR-M14-107, OQ-M14-011) |
| R-14-03-4 | BỎ theo A-101. Thay: loại nhà cung cấp chọn ở màn lõi theo danh mục bộ chuyển đổi mà máy chủ đang chạy hỗ trợ; PMS không có cảnh báo "chưa có bộ chuyển đổi". | A-101 (trước: BR-M14-041, EP-03, AC-M14-044) |
| R-14-03-5 | BỎ theo A-101. Thay: giao diện bộ chuyển đổi là của lõi (`IMessageProviderAdapter`); thêm nhà cung cấp là việc ở lõi. | A-101 (trước: BR-M14-047, BR-M14-107, EP-03, OQ-M14-045) |
| R-14-03-6 | BỎ theo A-101. Thay: độ dài và trường bắt buộc của hồ sơ nhà cung cấp do lõi và bộ chuyển đổi kiểm. | A-101 (trước: BR-M14-042, BR-M14-107, AC-M14-132) |
| R-14-03-7 | BỎ theo A-101. Thay: PMS không còn ô địa chỉ kết nối dạng `HTTPS`. | A-101 (trước: BR-M14-107, OQ-M14-045, AC-M14-167) |
| R-14-03-8 | BỎ theo A-101. Thay: PMS không còn ô địa chỉ kết nối dạng `HOST` hay cổng. | A-101 (trước: BR-M14-107, OQ-M14-045, AC-M14-167) |
| R-14-03-9 | BỎ theo A-101. Thay: địa chỉ gửi đi là tuỳ chọn của hồ sơ nhà cung cấp ở lõi, chung cho mọi khách sạn (đánh đổi đã nêu ở A-101). | A-101 (trước: BR-M14-107, BR-M14-100) |
| R-14-03-10 | BỎ theo A-101. Thay: tuỳ chọn không bí mật của nhà cung cấp lưu ở hồ sơ lõi; PMS không có `ExtraSettings`. | A-101 (trước: BR-M14-107) |
| R-14-03-11 | BỎ theo A-101. Thay: tên người gửi là tuỳ chọn của hồ sơ nhà cung cấp ở lõi, chung cho mọi khách sạn. | A-101 (trước: BR-M14-044, OQ-M14-011, AC-M14-047) |
| R-14-03-12 | BỎ theo A-101. Thay: lõi chọn nhà cung cấp theo tuyến gửi của (mục đích, kênh), nhiều đích theo thứ tự ưu tiên, KHÔNG theo khách sạn. | A-101 (trước: BR-M14-043, OQ-M14-011, AC-M14-046) |
| R-14-03-13 | BỎ theo A-101. Thay: lõi không xoá cứng hồ sơ nhà cung cấp (chuyển trạng thái Lưu trữ). | A-101 (trước: BR-M14-045, AC-M14-048) |
| R-14-03-14 | BỎ theo A-101. Thay: kiểm cấu hình và gửi thử làm ở màn nhà cung cấp của lõi. | A-101 (trước: BR-M14-107, BR-M14-047) |
| R-14-03-15 | BỎ theo A-101. Thay: PMS không có bước `Verify` khi lưu. | A-101 (trước: BR-M14-107, BR-M14-112, AC-M14-132) |
| R-14-03-16 | BỎ theo A-101 (quy ước D90 lưu và hiện khoá nguyên văn ở PMS). Thay: bí mật nhà cung cấp do lõi giữ (mã hoá trong CSDL hoặc đọc từ `.env`); PMS không lưu, không đọc, không hiện. | A-101 (trước: BR-M14-042, BR-M14-111, D90, AC-M14-045) |
| R-14-03-17 | BỎ theo A-101. Thay: đặt, đổi, xoá khoá làm ở màn nhà cung cấp của lõi. | A-101 (trước: BR-M14-111, AC-M14-045) |
| R-14-03-18 | BỎ theo A-101. Thay: thiếu khoá bắt buộc do lõi kiểm cấu hình hồ sơ. | A-101 (trước: BR-M14-111, BR-M14-107, AC-M14-158) |
| R-14-03-19 | BỎ theo A-101. Thay: nhật ký của hồ sơ nhà cung cấp và bí mật là việc của lõi; PMS không ghi. | A-101 (trước: A-67, Q-62, BR-M14-003) |
| R-14-03-20 | BỎ theo A-101. Thay: PMS không nhận và không giữ bí mật nhà cung cấp. | A-101 (trước: D90, BR-M14-112) |
| R-14-03-21 | Tham số ở `NotificationHotelSetting`, tối đa MỘT dòng cho mỗi `HotelId` (`UX_NotificationHotelSetting_HotelId`). Khách sạn chưa có dòng thì dùng giá trị mặc định và không bị chặn (CR-07); lần Lưu tham số đầu tiên tạo dòng. Trang có đúng chín ô, mặc định: `GroupThreshold` 5, `RetryCount` 3, `RetryIntervalMinutes` 15, `RetryWindowHours` 24, `BatchWaitRetryCount` 5, `BatchWaitMinutes` 2, `ScanIntervalMinutes` 15, `AddressRetentionDays` 3650, `SendChannelOrderNotices` Tắt. Chín tham số đều bắt buộc có giá trị. Cột `ProviderTimeoutSeconds` xem R-14-03-35. | BR-M14-083, CR-07, CF-13, CF-22, CF-26, A-101, NotificationHotelSetting.sql |
| R-14-03-22 | Khoảng giá trị của tám ô số (số nguyên): `GroupThreshold` 2 đến 500 phòng-đơn; `RetryCount` 0 đến 10 (0 là không tự thử lại); `RetryIntervalMinutes` 1 đến 1440; `RetryWindowHours` 1 đến 168; `BatchWaitRetryCount` 1 đến 20; `BatchWaitMinutes` 1 đến 60; `ScanIntervalMinutes` 5 đến 60; `AddressRetentionDays` 90 đến 3650. Ngoài khoảng thì chặn lưu "Giá trị [tên ô] phải từ [nhỏ nhất] đến [lớn nhất]". Các `CK_NotificationHotelSetting_*` khoảng ở CSDL là lưới an toàn. | BR-M14-083, OQ-M14-016 (đã đóng), Q-69, A-101 |
| R-14-03-23 | Ô trống thì chặn "Giá trị [tên ô] không được để trống"; số thập phân hoặc chữ thì chặn "Giá trị [tên ô] phải là số nguyên". Máy chủ kiểm lại mọi giá trị, kể cả gọi thẳng API. | BR-M14-083, AC-M14-131 |
| R-14-03-24 | Kiểm chéo CHẶN lưu: `RetryCount` nhân (`RetryIntervalMinutes` cộng `ScanIntervalMinutes`) không được vượt `RetryWindowHours` nhân 60 (mỗi lần thử lại chỉ chạy ở lượt quét đầu sau giãn cách nên tính thêm một chu kỳ quét, D91); sai thì "Số lần thử lại nhân giãn cách không được vượt tuổi tối đa của chuỗi thử lại". `CK_NotificationHotelSetting_RetryWindow` là lưới an toàn. | BR-M14-083, D91, NotificationHotelSetting.sql |
| R-14-03-25 | Kiểm chéo CẢNH BÁO (không chặn): khi lưu `ScanIntervalMinutes` lớn hơn một nửa `LeadOffset` nhỏ nhất của các quy tắc hoạt động loại phút (`CHECKOUT_REMINDER`, `HOLD_UNTIL`) của khách sạn thì hiện hộp xác nhận "Chu kỳ quét [x] phút lớn hơn một nửa số phút nhắc [y] của quy tắc [TriggerCode], nhắc có thể trễ hoặc bị bỏ lỡ" (y là `LeadOffset` nhỏ nhất, `TriggerCode` là loại của quy tắc đó); xác nhận thì lưu. Khách sạn chưa có quy tắc loại phút hoạt động thì không cảnh báo. Lúc quét, khách sạn vẫn vi phạm thì ghi `LastError` (F-14-05). Kiểm ở hai nơi lưu, nơi còn lại ở F-14-02 (R-14-02-9). | BR-M14-103, CF-22, OQ-M14-047 (đã đóng), A-101 |
| R-14-03-26 | Hạ `AddressRetentionDays` so với giá trị đang áp (đã lưu hoặc mặc định) thì hiện hộp xác nhận nêu số dòng nhật ký sẽ bị che địa chỉ nhận ("N dòng nhật ký sẽ bị che địa chỉ nhận, che dần tối đa 1000 dòng mỗi lượt chạy"; N đếm dòng `NotificationLog` của khách sạn có `IsAddressMasked` false, `RecipientAddress` không trống và `CreatedDate` cũ hơn số ngày mới); từ chối thì giữ giá trị cũ và không che dòng nào; xác nhận thì lưu. Việc che thực hiện ở F-14-04 (LF-M14-18). | BR-M14-083, BR-M14-090, CF-26, AC-M14-133 |
| R-14-03-27 | `AddressRetentionDays` mặc định 3650 ngày (khoảng 10 năm), tối thiểu 90; mức mặc định và mức tối thiểu chờ pháp chế (PC-6). Dòng cũ để trống đọc là 3650 chỉ là chuyện dữ liệu cũ; bảng mới không có dòng như vậy. | CF-26, OQ-M14-019, NotificationHotelSetting.sql |
| R-14-03-28 | `SendChannelOrderNotices` (công tắc "Gửi cả thông báo giao dịch cho đơn kênh bán", mặc định Tắt): Tắt thì thông báo giao dịch của đơn kênh bán (đơn có `OnlineCode`) ghi dòng bỏ qua `DON_KENH_BAN`; Bật thì gửi như đơn thường. Chỉ áp cho ba loại giao dịch của đơn đặt phòng; hoá đơn và nhóm nhắc không bị chặn. Xử lý ở F-14-04; tên cột do CMD-08 đặt. | BR-M14-105, CMD-08 (ghi chú), AC-M14-128 |
| R-14-03-29 | Giá trị tham số mới áp dụng cho xử lý SAU thời điểm lưu; dòng nhật ký gửi đã ghi giữ nguyên. Giờ yên tĩnh (`QuietFrom`, `QuietTo`) và trần số tin mỗi khách mỗi ngày chưa có ở giai đoạn 1: chưa thêm cột nào vào `NotificationHotelSetting` (OQ-M14-030). | BR-M14-083, OQ-M14-030 |
| R-14-03-30 | Thiếu tham số hoặc thiếu tuyến gửi ở lõi không làm hỏng dữ liệu đã ghi và không chặn luồng nghiệp vụ của module phát sự kiện: thiếu dòng tham số thì dùng mặc định (CR-07); lõi chưa có tuyến cho (mục đích, kênh) thì trả `route_not_configured`, PMS xử lý theo F-14-04 R-14-04-58. Mặc định kênh: Email bật, SMS tắt; không bắt buộc cấu hình SMS (quy tắc SMS chỉ phát sinh dòng bỏ qua sau khi khách sạn tự bật). | BR-M14-007, BR-M14-004, CF-03, CR-07, A-101 |
| R-14-03-31 | Bốn cột kiểm toán của `NotificationHotelSetting`: `CreatedDate`, `CreatedUser` tự điền khi thêm (người đang đăng nhập); `UpdatedDate`, `UpdatedUser` để trống tới lần sửa đầu tiên rồi tự điền; người dùng không nhập; giờ UTC+7. | BR-M14-002, BR-M14-003, A-59 |
| R-14-03-32 | Mỗi lần Lưu tham số ghi nhật ký thao tác vào `adm.Log` của lõi, cùng giao dịch với dữ liệu: MỘT dòng cho mỗi trường đổi trong chín tham số, `Action` = "trường: cũ → mới", `ObjectType` / `ObjectId` = chức năng / bản ghi, `DepartmentId` = khách sạn (A-56). Lần lưu tạo dòng đầu tiên so với giá trị mặc định đang áp [AI đề xuất]. Xem trang không ghi nhật ký. | BR-M14-003, A-67, DC-07, AC-M14-100, A-101 |
| R-14-03-33 | BỎ theo A-101 (phân trang, lọc danh sách cấu hình). Thay: chức năng là một trang một bản ghi, không có danh sách. | A-101 (trước: SRS 04_F03, DC-14) |
| R-14-03-34 | Quyền: `NotificationSetting/Index` (xem trang) và `NotificationSetting/Edit` (Lưu tham số, mã SRS `M14-F03-SETTING_EDIT`); không có `Create`, `Delete`, `Verify`. Chức năng thuộc §4 tệp luồng (A-51): không đổi trạng thái hồ sơ, không có key; Quản trị viên là tác nhân duy nhất. | A-101, A-09, A-51, A-49, CR-13 |
| R-14-03-35 | Cột `ProviderTimeoutSeconds` giữ nguyên ở bảng (DEFAULT 30, CHECK 5 đến 120) nhưng KHÔNG dùng vì gửi qua lõi và lõi không nhận thời gian chờ theo từng tin: không hiện ở màn, lệnh sửa không có trường này, khi sửa KHÔNG ghi cột; dòng tạo mới để CSDL điền mặc định. API xem không trả cột này [AI đề xuất]; không xử lý nào của PMS đọc nó. | A-101, NotificationHotelSetting.sql [AI đề xuất cho API xem] |
| R-14-03-36 | PMS KHÔNG có bảng, màn hay API cấu hình nhà cung cấp; dùng của module lõi `PTCore.Modules.Notification` (đọc README và mã 2026-11-29): hồ sơ nhà cung cấp theo kênh và môi trường Thử nghiệm / Chính thức, trạng thái Nháp / Đang dùng / Tạm dừng / Lưu trữ, bí mật mã hoá trong CSDL hoặc đọc từ `.env`; tuyến gửi theo (mục đích, kênh) có thứ tự ưu tiên; nhật ký gửi của lõi; màn lõi route API `api/notification/*`. Thời gian chờ nhà cung cấp là cấu hình chung của lõi (`Messaging:HttpTimeoutSeconds`). Bộ chuyển đổi hiện có: Gmail API, Gmail SMTP, SendGrid (email) và bản giả email, SMS; SMS CHỈ có bản giả, chỉ ở môi trường Thử nghiệm. Cần tuyến theo đơn vị hoặc nhà cung cấp SMS thật là việc ở lõi. Quyền và quy tắc của các màn đó theo lõi. | A-101; PTCore.Modules.Notification (README, `MessageDispatcher.cs`, `NotificationModule.cs`) |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất]. Thông điệp theo SRS; câu không có ở SRS đánh dấu [AI đề xuất]. Mọi mã lỗi của cấu hình nhà cung cấp và Kiểm tra kết nối BỎ theo A-101.

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Tham số ngoài khoảng | OUT_OF_RANGE | "Giá trị [tên ô] phải từ [nhỏ nhất] đến [lớn nhất]", giữ giá trị đang lưu, không ghi |
| Tham số trống hoặc không phải số nguyên | REQUIRED / NOT_INTEGER | "Giá trị [tên ô] không được để trống" / "Giá trị [tên ô] phải là số nguyên", không ghi |
| Số lần thử lại nhân giãn cách vượt tuổi tối đa của chuỗi | RETRY_WINDOW_EXCEEDED | "Số lần thử lại nhân giãn cách không được vượt tuổi tối đa của chuỗi thử lại", không ghi |
| Chu kỳ quét lớn so với số phút nhắc, hạ hạn lưu địa chỉ nhận | CONFIRM_REQUIRED | Hộp xác nhận theo R-14-03-25, -26; chỉ ghi sau khi xác nhận; gọi thẳng API không kèm xác nhận thì trả cảnh báo và không ghi [AI đề xuất] |
| Đơn vị đang dùng chưa gắn khách sạn, hoặc truy cập bản ghi khách sạn khác | NOT_FOUND / FORBIDDEN | Từ chối theo H1, không ghi [AI đề xuất theo H1] |

## Phạm vi dữ liệu & quyền
- Quản trị viên thấy và sửa tham số của khách sạn đang mở; không thấy của khách sạn khác (A-10, A-101, INV-05). `HotelId` không do client gửi (A-83).
- Quyền theo `Controller/Action` ở SSO (A-09): `NotificationSetting/Index`, `NotificationSetting/Edit` (A-101). Mã truy vết SRS (không dùng làm tên quyền): M14-F03-VIEW, -SETTING_EDIT.
- Quyền cấu hình nhà cung cấp và tuyến gửi thuộc các màn của lõi, không thuộc chức năng này; hồ sơ và tuyến dùng chung mọi khách sạn nên chỉ cấp cho người quản trị toàn hệ thống [AI đề xuất].

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `NotificationHotelSetting` | SELECT | `HotelId`, `GroupThreshold`, `RetryCount`, `RetryIntervalMinutes`, `RetryWindowHours`, `BatchWaitRetryCount`, `BatchWaitMinutes`, `ScanIntervalMinutes`, `AddressRetentionDays`, `SendChannelOrderNotices`; thiếu dòng thì dùng mặc định |
| `NotificationHotelSetting` | INSERT | chín cột tham số ở dòng SELECT cộng `HotelId`, `CreatedDate`, `CreatedUser` — lần Lưu tham số đầu tiên của khách sạn; `ProviderTimeoutSeconds` KHÔNG nêu trong lệnh, CSDL điền mặc định |
| `NotificationHotelSetting` | UPDATE | chín cột tham số, `UpdatedDate`, `UpdatedUser`; `HotelId` và `ProviderTimeoutSeconds` KHÔNG đổi |
| `NotificationRule` | SELECT | `HotelId`, `TriggerCode`, `LeadOffset`, `IsActive` — tìm `LeadOffset` nhỏ nhất của quy tắc loại phút đang hoạt động để cảnh báo chu kỳ quét |
| `NotificationLog` | SELECT COUNT | `HotelId`, `RecipientAddress`, `IsAddressMasked`, `CreatedDate` — đếm dòng sẽ bị che khi hạ `AddressRetentionDays` |
| `Hotel` | SELECT | `Id`, `Code`, `Name`, `Status` — tên khách sạn đang mở |
| `adm.Log` (lõi; không khai ở front matter, A-67) | INSERT | một dòng mỗi trường đổi khi lưu tham số: "trường: cũ → mới", `DepartmentId` = khách sạn |

`CommandRequest` không dùng (SRS không đặt `RequestId` cho thao tác cấu hình). Chức năng không đọc, không ghi bảng gửi tin nào của lõi (`adm.Message*`). Việc che địa chỉ nhận ở `NotificationLog` do F-14-04 làm, chức năng này chỉ đếm. Nơi dùng các tham số khi xử lý sự kiện: `GroupThreshold` ở F-14-02 R-14-02-66, R-14-02-67 (gộp thông báo chào mừng đơn đoàn); `BatchWaitRetryCount` và `BatchWaitMinutes` ở F-14-02 R-14-02-63 (chờ đủ dòng của lô); `SendChannelOrderNotices` ở F-14-02 R-14-02-47 (kiểm ở khung gửi F-14-04 R-14-04-7).

## Giao diện
[dev duyệt 2026-11-29] (A-101) cho phần đổi: bỏ lưới nhà cung cấp, hộp thêm / sửa và Kiểm tra kết nối; một trang tham số chín ô (bỏ «Thời gian chờ nhà cung cấp»); phần còn lại giữ bản dev duyệt 2026-11-21 (Q-70, theo mặc định; A-81).

Căn cứ: loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`settings-page`, `confirm` trong `fe-ui-catalog.yaml`; `ux/kinds/settings-page.md`, `confirm.md`); ô, nút lấy từ bảng Hành động và nút, bảng Trường dữ liệu của SRS (`04_F03_cau-hinh-nha-cung-cap`), thông điệp lấy từ SRS. **SRS chỉ mô tả bằng chữ, không có mockup** nên bố cục chi tiết là thiết kế mới của AI (D10). Áp điểm chung C2 (nút Lịch sử) và C3 (không Xuất / Nhập Excel). Tên tiêu đề trang và tên nhóm "Quét" là [AI đề xuất] theo phạm vi mới.

**Màn và luồng.** M1 Trang "Tham số gửi thông báo" của khách sạn đang mở (`settings-page`, không máy bảng, MỘT thẻ `g-card--titled`, một form, một nút Lưu tham số). Hạ hạn lưu địa chỉ nhận, hoặc chu kỳ quét lớn so với số nhắc → M5 Xác nhận cảnh báo (`confirm`, `dialog-md`, Xác nhận / Từ chối). Không có hộp thoại thêm / sửa.

**M1 — Trang tham số (`settings-page`).** Đầu trang: tiêu đề "Tham số gửi thông báo · [Tên khách sạn]", `Tải lại`, `Lịch sử`, trợ giúp. Thẻ "Tham số gửi thông báo": chín ô (tám ô số và một công tắc) chia BA nhóm có tiêu đề [UI/UX đợt 5, dev duyệt 2026-12-09 «ok duyệt, làm đi»: gộp «Chờ gộp lô» và «Quét» thành một nhóm, ba ô một hàng]: **Gộp và thử lại** (Ngưỡng gộp đơn đoàn · Số lần thử lại · Giãn cách thử lại (phút) · Tuổi tối đa của chuỗi thử lại (giờ)), **Chờ gộp lô và quét** (Số lần giao lại khi chờ gộp lô · Giãn cách chờ gộp lô (phút) · Chu kỳ quét (phút)), **Lưu trữ và đơn kênh bán** (Hạn lưu địa chỉ nhận (ngày) · công tắc "Gửi cả thông báo giao dịch cho đơn kênh bán", mặc định Tắt). Mỗi ô số có ghi chú khoảng giá trị (ví dụ "2 đến 500") và giá trị mặc định; chưa có dòng đã lưu thì dải `g-note` "Chưa lưu: đang dùng giá trị mặc định". Nút `Lưu tham số` ở cuối thẻ: khoá khi chưa đổi giá trị, kiểm chéo giữa các ô chưa đạt (có ghi chú hiện sẵn), thiếu quyền hoặc đang xử lý — ô còn lỗi thì bấm Lưu hiện đủ lỗi dưới ô và nhảy tới ô sai đầu tiên (không khoá theo lỗi ô); lưu xong toast "Đã lưu tham số gửi thông báo, có hiệu lực ngay". Lỗi hiện dưới đúng ô; lỗi kiểm chéo chặn hiện ở thẻ, giữ mọi giá trị đã nhập. Nạp: `g-skeleton`; lỗi tải: "Thử lại". Người không có quyền `Edit` thấy các ô ở chế độ chỉ đọc [AI đề xuất].

**M2 — Hộp thêm / sửa cấu hình.** BỎ theo A-101.

**M3 — Kết quả kiểm tra kết nối.** BỎ theo A-101.

**M4 — Xác nhận xoá cấu hình.** BỎ theo A-101.

**M5 — Xác nhận cảnh báo (`confirm`, `dialog-md`).** Hai nội dung theo R-14-03-25 và R-14-03-26 (ví dụ "1200 dòng nhật ký sẽ bị che địa chỉ nhận, che dần tối đa 1000 dòng mỗi lượt chạy"); cả hai cùng xảy ra thì nêu cả hai trong một hộp [AI đề xuất]; nút `Xác nhận` (chính) / `Từ chối`.

**Hình phác (M1).**
```
 M1  Tham số gửi thông báo · KS Mẫu                                 [Tải lại] [Lịch sử]
 ┌ Tham số gửi thông báo ──────────────────────────────────────────────────────┐
 │ (i) Chưa lưu: đang dùng giá trị mặc định                                     │
 │ — Gộp và thử lại —   Ngưỡng gộp [ 5 ]  Số lần thử lại [ 3 ]  Giãn cách [ 15 ]  Tuổi tối đa [ 24 ] │
 │ — Chờ gộp lô —       Số lần giao lại [ 5 ]   Giãn cách [ 2 ]                    │
 │ — Quét —             Chu kỳ quét [ 15 ]                                         │
 │ — Lưu trữ và đơn kênh bán — Hạn lưu địa chỉ [ 3650 ]   Gửi cả đơn kênh bán (○) │
 │                                                          [Lưu tham số]       │
 └─────────────────────────────────────────────────────────────────────────────┘
```

**Điểm cần dev quyết**
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-14-03-1 | [dev duyệt 2026-11-29] (A-101): một trang `settings-page` chỉ có form tham số chín ô, không lưới nhà cung cấp | — |
| UI-14-03-2 | BỎ theo A-101: không còn ô khoá API | — |
| UI-14-03-3 | BỎ theo A-101: không còn lưới | — |
| UI-14-03-4 | Một nút `Lưu tham số` cho cả chín ô (có kiểm chéo giữa các ô, SRS đòi MỘT lần lưu); chia nhóm có tiêu đề chỉ để dễ đọc | Mỗi nhóm một nút Lưu như chuẩn `settings-page`: lệch hai kiểm chéo giữa các ô khác nhóm (số lần thử lại, giãn cách, chu kỳ quét, tuổi tối đa) |
| UI-14-03-5 | BỎ theo A-101: không còn ô Mã nhà cung cấp | — |
| UI-14-03-6 | BỎ theo A-101: không còn Kiểm tra kết nối | — |
| UI-14-03-7 | BỎ theo A-101: không còn nút Xoá | — |
| UI-14-03-8 | Khi chưa có dòng tham số hiện giá trị mặc định kèm dải "Chưa lưu: đang dùng giá trị mặc định"; nút Lưu tham số khoá tới khi đổi giá trị (SRS) nên muốn lưu đúng mặc định phải đổi một ô rồi đổi lại | Cho lưu cả khi chưa đổi để tạo dòng mặc định: lệch "khoá khi chưa đổi giá trị" của SRS |
| UI-14-03-9 | Không có Xuất / Nhập Excel và không in (SRS: không xuất file, không in) | Thêm `Xuất Excel`: ngoài SRS, trang chỉ có một bản ghi |

## Còn mở
- Giao diện: phần đổi do A-101 dev duyệt ngày 2026-11-29; phần giữ nguyên dev đã duyệt theo mặc định ngày 2026-11-21 (A-81). UI/UX phức tạp HOÃN, ghi nợ (A-101).
- **Đánh đổi đã nêu ở A-101:** mọi khách sạn dùng chung nhà cung cấp và địa chỉ gửi; SMS chỉ có bộ giả của lõi; cần tuyến theo đơn vị thì là việc ở lõi.
- **Chờ phỏng vấn #45** (đường gửi, F-14-04 R-14-04-57, R-14-04-58): mã mục đích gửi của PMS, cách mã đó xuất hiện ở ô chọn mục đích của màn tuyến gửi lõi, chế độ gửi và ánh xạ kết quả của lõi sang nhật ký PMS. Chưa chốt thì chưa dặn được người quản trị lập tuyến nào.
- **Chi tiết AI tự đặt, chờ dev xác nhận:** nhật ký của lần lưu đầu (R-14-03-32), API xem không trả `ProviderTimeoutSeconds` (R-14-03-35), chế độ chỉ đọc khi thiếu quyền `Edit`, gộp hai cảnh báo vào một hộp, người được cấp quyền các màn lõi.
- **CSDL:** bảng `NotificationProviderConfig` đã bỏ khỏi đặc tả (A-101); CSDL đã cài bản cũ còn bảng đó, để nguyên tới khi dev bảo xoá.
- **SRS lệch do A-101:** màn và quy tắc cấu hình nhà cung cấp của M14-F03 (BR-M14-040…047 phần nhà cung cấp, BR-M14-107, BR-M14-111) không áp dụng ở PMS; thời gian chờ nhà cung cấp của CF-22 không dùng. SRS ở `doc/` giữ nguyên.
- **A-81** (điểm AI tự đặt ở bảng MOD-14, dev đã duyệt theo mặc định ngày 2026-11-21 (A-81)) liên quan chức năng này: `NotificationHotelSetting` có CHECK khoảng cho từng cột số (kể cả cột không dùng `ProviderTimeoutSeconds`) và CHECK chéo thử lại (khác `Hotel` ở A-62 điểm 1; muốn sửa khoảng bằng cấu hình thì bỏ CHECK khoảng, giữ CHECK chéo); mười cột tham số đều NOT NULL kèm DEFAULT. Đang dùng mặc định "chấp nhận như đã viết".
- **OQ-M14-015** (SRS, mở): giới hạn tốc độ gửi, cách nhà cung cấp báo thư trả lại và khoá chống lặp nay phụ thuộc lõi; điểm nối ở F-14-04.
- **OQ-M14-019** (SRS, mở, chờ pháp chế PC-6): hạn lưu địa chỉ nhận (mặc định 3650 ngày, tối thiểu 90) và cách che bản sao không gắn khách; đang theo mặc định của SRS.
- **OQ-M14-030** (SRS, mở, chờ pháp chế PC-5): giờ yên tĩnh (`QuietFrom`, `QuietTo`) và trần số tin mỗi khách mỗi ngày; chưa thêm cột nào vào `NotificationHotelSetting` (thêm sau bằng cột trống được, CR-01).
- **OQ-M14-031** (SRS, mở, chờ pháp chế PC-12): bằng chứng đồng ý, thời hạn xử lý khi khách từ chối, và việc dùng nhà cung cấp đặt ở nước ngoài (nay chọn ở màn lõi); chưa có ràng buộc nào ở trang này.
- **OQ-M14-032** (SRS, mở): chưa có cảnh báo "nhà cung cấp lỗi liên tiếp" ở giai đoạn 1; kiểm sớm cấu hình sai bằng kiểm cấu hình và gửi thử ở màn lõi; khi cần thêm một loại thông báo cuối danh mục (CR-02).
- **SRS lệch nhỏ:** CF-22 hợp đồng 0.4.44 đặt mức sàn "số phút nhắc của quy tắc Chung không nhỏ hơn `ScanIntervalMinutes` của mọi khách sạn"; không còn quy tắc chung (A-101) nên PMS chỉ giữ cảnh báo theo khách sạn (R-14-03-25).
- Mã lỗi và cách bắt buộc xác nhận cho lời gọi thẳng API là điều AI đề xuất, chốt ở GĐ 6.
