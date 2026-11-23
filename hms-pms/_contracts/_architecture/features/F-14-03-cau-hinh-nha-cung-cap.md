---
id: F-14-03
name: Cấu hình nhà cung cấp gửi thông báo
module: Notification
module_no: 14
actor: QUAN_TRI — Quản trị viên
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §4 §2.11, doc/modules/MOD-14_thong-bao-tu-dong/04_F03_cau-hinh-nha-cung-cap.md, doc/modules/MOD-14_thong-bao-tu-dong/01_quy-tac-chung.md, doc/modules/MOD-14_thong-bao-tu-dong/05_du-lieu.md, A-09, A-10, A-18, A-49, A-51, A-56, A-59, A-60, A-62, A-67, A-68, A-74, Q-62, Q-69, Q-70, DC-07, DC-14, CF-03, CF-13, CF-22, CF-26, CR-07, CR-13, EP-03, INV-05, D90, OQ-M14-011, OQ-M14-015, OQ-M14-019, OQ-M14-030, OQ-M14-031, OQ-M14-032, OQ-M14-045]
tables:
  - sql-table/NotificationProviderConfig.sql | doc-ghi
  - sql-table/NotificationHotelSetting.sql | doc-ghi
  - sql-table/NotificationRule.sql | chi-doc
  - sql-table/NotificationLog.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
enums: [ENotificationChannel]
open: []
---

# F-14-03 — Cấu hình nhà cung cấp gửi thông báo

## Mục tiêu
Cho từng khách sạn khai báo nhà cung cấp gửi Email và SMS mà không gắn một nhà cung cấp cụ thể: mã nhà cung cấp (`ProviderCode`) là chuỗi tự do, mỗi mã ứng với một bộ chuyển đổi ở mã (EP-03). Chức năng cũng giữ **tham số gửi thông báo** của khách sạn: ngưỡng gộp đơn đoàn, số lần và giãn cách thử lại, tuổi tối đa của chuỗi thử lại, chờ gộp lô, thời gian chờ nhà cung cấp, chu kỳ quét, hạn lưu địa chỉ nhận và công tắc gửi thông báo giao dịch cho đơn kênh bán (CF-13, CF-22, CF-26).

Cấu hình KHÔNG bắt buộc: thiếu cấu hình thì hệ thống chỉ không gửi và ghi dòng bỏ qua (CF-03); khách sạn chưa có nhà cung cấp SMS vẫn dùng đủ thông báo Email. Chức năng ở §4 của tệp luồng (cấu hình, tác nhân Quản trị viên `QUAN_TRI`), KHÔNG phải key quy trình (A-51). **Cấu hình có thể chứa bí mật (khoá API):** nhật ký `adm.Log` KHÔNG ghi giá trị bí mật (R-14-03-19, nguồn `[AI đề xuất]`) và các điểm bí mật phải đưa vào `/security-review` (xem Còn mở).

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO và có vai trò Quản trị viên (quyền theo `Controller/Action` ở SSO, A-09; luồng phẳng D12).
- Phạm vi MỘT khách sạn: khách sạn đang mở (A-10), chọn rồi không đổi (BR-M14-001); chức năng không có phạm vi Chung.
- Nút Kiểm tra kết nối cần bộ chuyển đổi của `ProviderCode` đã khai hàm `Verify`; danh sách bộ chuyển đổi (mã nhà cung cấp, dạng địa chỉ kết nối, trường bắt buộc, có `Verify` hay không) là dữ liệu ở mã, chưa có bộ nào cụ thể (đội triển khai chọn nhà cung cấp lúc triển khai thật, OQ-M14-011, OQ-M14-015).
- Đếm dòng nhật ký sẽ bị che (khi hạ hạn lưu địa chỉ) đọc `NotificationLog`; so chu kỳ quét với số nhắc đọc `NotificationRule`.

## Luồng chính
**Xem danh sách cấu hình và tham số** (M14-F03-VIEW)
1. Người dùng mở chức năng với khách sạn đang mở: hệ thống hiện danh sách cấu hình nhà cung cấp của khách sạn (sắp theo `Channel` rồi ngày tạo mới nhất trước) và khối Tham số gửi thông báo cùng màn.
2. Lọc theo Kênh, Trạng thái (Tất cả, Hoạt động, Ngừng hoạt động); đổi trang, đổi số dòng hoặc bấm tiêu đề cột. Cột `ApiSecret` hiện nguyên văn (R-14-03-16). Khối tham số hiện giá trị đã lưu; chưa có dòng thì hiện giá trị mặc định.

**Thêm cấu hình** (M14-F03-ADD)
1. Bấm Thêm mới: hộp thoại trống, công tắc Hoạt động bật, `HotelId` là khách sạn đang mở.
2. Chọn `Channel` (Email hoặc SMS), nhập `ProviderCode`, `ApiEndpoint`, `ApiUsername`, `ApiSecret`, `SenderName`, `FromAddress` (chỉ Email), `ExtraSettings`; bấm Kiểm tra kết nối nếu muốn; biểu tượng hợp lệ báo đủ / thiếu; nút Lưu khoá khi chưa hợp lệ hoặc đang xử lý.
3. Bấm Lưu: máy chủ chuẩn hoá `ProviderCode`, kiểm cấu hình hoạt động thứ hai cùng kênh, bộ chuyển đổi của `ProviderCode`, thông số bắt buộc, dạng `ApiEndpoint`, và (khi bật hoạt động mà bộ chuyển đổi có `Verify`) kết quả `Verify`.
4. Có lỗi: hiện dưới ô sai hoặc đầu hộp, giữ hộp thoại, không ghi. Chưa có bộ chuyển đổi cho mã: hiện cảnh báo và chờ xác nhận.
5. Hợp lệ: ghi cấu hình kèm `ApiSecret` nguyên văn, điền `CreatedDate` / `CreatedUser`; lõi ghi nhật ký (không kèm giá trị bí mật); đóng hộp thoại và nạp lại danh sách.

**Sửa cấu hình** (M14-F03-EDIT)
1. Bấm Sửa trên một dòng: hệ thống nạp lại cấu hình mới nhất theo `Id` rồi mở hộp thoại; không còn hoặc thuộc khách sạn khác thì báo "Dữ liệu không tồn tại"; ô `ApiSecret` hiện giá trị đang lưu (trống nếu chưa có); `Channel` chỉ đọc.
2. Đổi trường rồi bấm Lưu: kiểm như khi thêm, loại trừ chính cấu hình khi đếm cấu hình hoạt động. `ApiSecret` để trống là xoá khoá; giữ nguyên giá trị đang hiện thì cột không đổi.
3. Hợp lệ: ghi, điền `UpdatedDate` / `UpdatedUser`; lõi ghi nhật ký; đóng hộp thoại và nạp lại danh sách; thông báo gửi sau thời điểm lưu dùng giá trị mới.

**Xoá cấu hình** (M14-F03-DELETE)
1. Bấm Xoá trong hộp thoại sửa: hệ thống kiểm `IsActive`; đang hoạt động thì chặn.
2. Không bị chặn: hộp thoại xác nhận; xác nhận thì xoá thật, lõi ghi nhật ký, đóng hộp thoại, nạp lại danh sách; từ chối thì giữ hộp thoại sửa. Nhật ký gửi đã ghi giữ `ProviderCode` lúc gửi nên không cần cấu hình cũ.

**Kiểm tra kết nối** (M14-F03-VERIFY)
1. Trong hộp thêm hoặc sửa, nút Kiểm tra kết nối chỉ hiện khi bộ chuyển đổi của `ProviderCode` đã khai `Verify`; bấm khi thông số đã hợp lệ.
2. Hệ thống gọi `Verify` với thông số ĐANG NHẬP (chưa lưu): hiện thành công hoặc nguyên văn thông điệp lỗi của bộ chuyển đổi. Không gửi thông báo nào, không ghi nhật ký gửi, không ghi dữ liệu.

**Sửa tham số gửi thông báo** (M14-F03-SETTING_EDIT)
1. Khối Tham số gửi thông báo hiện giá trị của khách sạn; chưa có dòng thì hiện mặc định. Nút Lưu tham số khoá khi chưa đổi giá trị, giá trị chưa hợp lệ hoặc đang xử lý.
2. Đổi một hoặc nhiều ô rồi bấm Lưu tham số: hệ thống kiểm khoảng từng ô, hai kiểm chéo (chặn và cảnh báo) và, khi hạ hạn lưu địa chỉ, đếm dòng nhật ký sẽ bị che.
3. Có ô ngoài khoảng: hiện lỗi dưới ô, giữ nguyên giá trị đang lưu, không ghi. Cần xác nhận (hạ hạn lưu địa chỉ, chu kỳ quét lớn so với số nhắc): hiện hộp xác nhận; từ chối thì không ghi.
4. Hợp lệ: ghi hoặc tạo dòng `NotificationHotelSetting` của khách sạn, điền `CreatedDate` / `CreatedUser` khi tạo hoặc `UpdatedDate` / `UpdatedUser` khi sửa; lõi ghi nhật ký mỗi trường đổi; xử lý thông báo sau thời điểm lưu dùng giá trị mới.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-14-03-1 | Cấu hình nhà cung cấp và tham số là của MỘT khách sạn: `HotelId` bắt buộc, không đổi sau khi tạo; chức năng chỉ xử lý khách sạn đang mở, chọn rồi không đổi. Máy chủ đối chiếu `HotelId` của bản ghi với `HotelId` của lệnh và từ chối khi sai, kể cả gọi thẳng API; bản ghi của khách sạn khác coi như không tìm thấy, "Dữ liệu không tồn tại". | BR-M14-001, BR-M14-040, INV-05, A-10 |
| R-14-03-2 | `Channel` bắt buộc, chỉ nhận Email (0) hoặc SMS (1) (enum `ENotificationChannel`); kênh Internal KHÔNG có cấu hình vì không gửi ra ngoài; không đổi sau khi tạo. `CK_NotificationProviderConfig_Channel` là lưới an toàn. | BR-M14-040, BR-M14-004, NotificationProviderConfig.sql |
| R-14-03-3 | `ProviderCode` bắt buộc, là chuỗi tự do KHÔNG phải enum: máy chủ bỏ khoảng trắng hai đầu, đổi chữ hoa, chỉ nhận chữ A đến Z, số 0 đến 9 và gạch dưới, từ 1 đến 50 ký tự; sai thì từ chối "Mã nhà cung cấp phải có từ 1 đến 50 ký tự, chỉ gồm chữ, số, gạch dưới". CSDL chỉ có `CK_NotificationProviderConfig_ProviderCode` (không rỗng, đã bỏ khoảng trắng), tập ký tự do máy chủ kiểm. Nguồn gợi ý cho đội triển khai: SMTP, SENDGRID, ESMS, SPEEDSMS. | BR-M14-041, BR-M14-107, NotificationProviderConfig.sql, OQ-M14-011 |
| R-14-03-4 | Mỗi `ProviderCode` ứng với một bộ chuyển đổi ở mã; lưu một mã CHƯA có bộ chuyển đổi vẫn được, sau hộp cảnh báo "Chưa có bộ chuyển đổi cho mã này: thông báo sẽ bị bỏ qua"; lúc gửi ghi dòng bỏ qua `KHONG_CO_BO_CHUYEN_DOI` (F-14-04). | BR-M14-041, EP-03, AC-M14-044 |
| R-14-03-5 | Mỗi bộ chuyển đổi khai ba điều cho màn này: (a) dạng địa chỉ kết nối `EndpointKind` là `HTTPS` (mặc định) hoặc `HOST`; (b) danh sách trường bắt buộc trong `ApiEndpoint`, `ApiUsername`, `ApiSecret`, `FromAddress`, `ExtraSettings`; (c) có khai hàm `Verify` hay không. Bộ chuyển đổi là giao diện thống nhất (đầu vào: kênh, địa chỉ nhận, `Subject`, nội dung, `SenderName`, `MessageKey`, `FromAddress`, `MessageClass`, thông số cấu hình; đầu ra: thành công hoặc lỗi, `ProviderMessageId`, thông điệp lỗi); thêm nhà cung cấp là thêm một bộ chuyển đổi, không sửa luồng gửi. | BR-M14-047, BR-M14-107, EP-03, OQ-M14-045 |
| R-14-03-6 | `ApiEndpoint` tối đa 500 ký tự, `ApiUsername` tối đa 200, `ApiSecret` tối đa 500; quá thì hiện "[Tên ô] tối đa [N] ký tự". Cả ba KHÔNG bắt buộc khi lưu, nhưng bộ chuyển đổi khai trường nào bắt buộc thì KHÔNG bật được `IsActive` khi thiếu trường đó, hiện "Nhà cung cấp [mã] cần [trường]". | BR-M14-042, BR-M14-107, AC-M14-132 |
| R-14-03-7 | Dạng `HTTPS` của `ApiEndpoint` (khi có giá trị): bắt đầu bằng `https://`, sai thì "Địa chỉ kết nối phải bắt đầu bằng https://". Mã chưa có bộ chuyển đổi (chưa biết dạng) chấp nhận một trong hai dạng, sai cả hai thì "Địa chỉ kết nối phải bắt đầu bằng https:// hoặc có dạng máy-chủ hoặc máy-chủ:cổng". | BR-M14-107, OQ-M14-045, AC-M14-167 |
| R-14-03-8 | Dạng `HOST` của `ApiEndpoint` (dùng cho SMTP; khi có giá trị): `máy-chủ` hoặc `máy-chủ:cổng`, máy chủ chỉ gồm chữ, số, dấu chấm, gạch ngang (1 đến 253 ký tự, không có `://` hay dấu gạch chéo), cổng là số nguyên từ 1 đến 65535; sai thì "Địa chỉ kết nối phải có dạng máy-chủ hoặc máy-chủ:cổng (ví dụ smtp.x.vn:587)" hoặc "Cổng phải từ 1 đến 65535". Cổng khai ở cả `ApiEndpoint` và khoá `Port` của `ExtraSettings` mà khác nhau thì chặn "Cổng khai hai nơi khác nhau". | BR-M14-107, OQ-M14-045, AC-M14-167 |
| R-14-03-9 | `FromAddress` (địa chỉ gửi đi của Email) tối đa 200 ký tự, theo định nghĩa email chung của MOD-14 (một `@`, hai phía không rỗng, phần sau có dấu chấm không ở đầu hay cuối, không khoảng trắng); BẮT BUỘC khi `Channel` Email và cấu hình hoạt động [AI đề xuất điều kiện "hoạt động": cột trống được theo `05_du-lieu.md`, bộ chuyển đổi khai bắt buộc theo R-14-03-6] và PHẢI để trống khi SMS. `CK_NotificationProviderConfig_FromAddress` (SMS thì NULL) là lưới an toàn. | BR-M14-107, BR-M14-100, NotificationProviderConfig.sql [AI đề xuất] |
| R-14-03-10 | `ExtraSettings` tối đa 2000 ký tự, dạng JSON hợp lệ, trống được (chứa cổng, tên thương hiệu SMS, chế độ bảo mật kết nối); máy chủ kiểm dạng JSON, CSDL không có CHECK `ISJSON`. | BR-M14-107, NotificationProviderConfig.sql |
| R-14-03-11 | `SenderName` không bắt buộc, tối đa 100 ký tự: tên hiển thị của người gửi email hoặc tên thương hiệu SMS; chuyển nguyên cho bộ chuyển đổi. Quá thì "[Tên ô] tối đa 100 ký tự". | BR-M14-044, OQ-M14-011, AC-M14-047 |
| R-14-03-12 | Tối đa MỘT cấu hình `IsActive` true cho mỗi (`HotelId`, `Channel`): bật hoặc thêm cấu hình hoạt động thứ hai cùng khách sạn và kênh thì chặn "Khách sạn đã có cấu hình [Kênh] đang hoạt động. Ngừng cấu hình đó trước."; số cấu hình không hoạt động không giới hạn. Chỉ mục duy nhất lọc `IsActive` = 1 (`UX_NotificationProviderConfig_HotelId_Channel_Active`) là chốt cuối; ràng buộc do người viết SRS thêm. | BR-M14-043, OQ-M14-011, AC-M14-046 |
| R-14-03-13 | Xoá cấu hình: chặn khi `IsActive` true với "Cấu hình đang hoạt động. Ngừng hoạt động trước khi xoá."; còn lại xoá thật sau hộp thoại xác nhận. Nhật ký gửi đã ghi giữ `ProviderCode` của lúc gửi nên không phụ thuộc cấu hình cũ. | BR-M14-045, AC-M14-048 |
| R-14-03-14 | Kiểm tra kết nối (`Verify`) chỉ hiện khi bộ chuyển đổi đã khai `Verify`; xác thực kết nối bằng thông số ĐANG NHẬP, hiện thành công hoặc nguyên văn thông điệp lỗi của bộ chuyển đổi; KHÔNG gửi thông báo nào, KHÔNG ghi `NotificationLog`, không ghi dữ liệu và không sinh nhật ký giá trị (không phải nút gửi thử). Thời hạn chờ dùng `ProviderTimeoutSeconds` của khách sạn [AI đề xuất]. | BR-M14-107, BR-M14-003, BR-M14-047 [AI đề xuất thời hạn] |
| R-14-03-15 | Bộ chuyển đổi đã khai `Verify` thì thêm mới hoặc bật `IsActive` yêu cầu `Verify` thành công ở chính lần Lưu: lỗi thì chặn và hiện nguyên văn thông điệp của bộ chuyển đổi, không ghi; cấu hình không hoạt động lưu không cần `Verify`; bộ chuyển đổi không khai `Verify` thì không kiểm. | BR-M14-107, BR-M14-112, AC-M14-132 |
| R-14-03-16 | `ApiSecret` lưu NGUYÊN VĂN, không mã hoá, không che (D90), tối đa 500 ký tự; ô `ApiSecret` ở hộp thêm, hộp sửa và cột `ApiSecret` ở danh sách hiện đúng giá trị đang lưu như một ô thường, cho người được SSO cho vào màn này; KHÔNG có chữ "Đã có khoá" hay "Chưa có khoá"; cột không công bố qua khung nhìn cho module khác. Đây là điểm bí mật cần `/security-review`. | BR-M14-042, BR-M14-111, D90, AC-M14-045 |
| R-14-03-17 | Khi sửa, để trống ô `ApiSecret` nghĩa là XOÁ khoá (cột thành trống), không còn nghĩa giữ khoá cũ; giữ nguyên giá trị đang hiện thì cột không đổi; nhập giá trị khác thì thay. | BR-M14-111, AC-M14-045 |
| R-14-03-18 | Bộ chuyển đổi của `ProviderCode` khai `ApiSecret` bắt buộc thì không lưu được cấu hình `IsActive` true khi `ApiSecret` trống: hiện "Nhà cung cấp [mã] cần ApiSecret" và giữ nguyên khoá đang lưu; cấu hình không hoạt động xoá khoá được; bật lại `IsActive` khi `ApiSecret` còn trống bị chặn cùng thông điệp. | BR-M14-111, BR-M14-107, AC-M14-158 |
| R-14-03-19 | Nhật ký `adm.Log` KHÔNG ghi giá trị bí mật. Với `ApiSecret` và `ExtraSettings` (JSON tự do, có thể chứa khoá), khi thêm, sửa hoặc xoá cấu hình chỉ ghi tên trường và việc đã làm, KHÔNG ghi giá trị cũ hay mới: "ApiSecret: đã đặt" (từ trống sang có), "ApiSecret: đã đổi", "ApiSecret: đã xoá" (từ có sang trống), "ExtraSettings: đã đổi"; dòng thao tác thêm và xoá cũng không kèm giá trị của hai cột này. Lý do: `adm.Log` chỉ ghi thêm, không xoá, không che nên khoá chép vào đó sẽ nằm lại vĩnh viễn. Khác SRS (BR-M14-003, CO-3 hợp đồng 0.4.42, AC-M14-049 đòi ghi nguyên văn giá trị cũ và mới của mọi cột, kể cả `ApiSecret`): dev xác nhận và sửa hợp đồng; điểm này đưa vào `/security-review`. | A-67, Q-62 (cùng cách với cột cá nhân), BR-M14-003 [AI đề xuất] |
| R-14-03-20 | Máy chủ KHÔNG ghi giá trị `ApiSecret` (và `ExtraSettings`) vào bất kỳ nhật ký kỹ thuật, nhật ký lỗi hay vết yêu cầu nào; chỉ trả giá trị này cho người có quyền xem màn này (`NotificationProviderConfig/Index` trở lên); lời gọi bộ chuyển đổi và hàm `Verify` không đưa khoá vào thông điệp lỗi của chính PMS. Thông điệp lỗi nguyên văn của nhà cung cấp (`NotificationLog.ErrorMessage`) có thể lặp lại khoá: xem Còn mở. | D90, BR-M14-112 [AI đề xuất] |
| R-14-03-21 | Tham số gửi thông báo của khách sạn ở `NotificationHotelSetting`, tối đa MỘT dòng cho mỗi `HotelId` (`UX_NotificationHotelSetting_HotelId`). Khách sạn chưa có dòng thì dùng giá trị mặc định và không bị chặn (CR-07); lần Lưu tham số đầu tiên tạo dòng. Mặc định: `GroupThreshold` 5, `RetryCount` 3, `RetryIntervalMinutes` 15, `RetryWindowHours` 24, `BatchWaitRetryCount` 5, `BatchWaitMinutes` 2, `ProviderTimeoutSeconds` 30, `ScanIntervalMinutes` 15, `AddressRetentionDays` 3650, `SendChannelOrderNotices` Tắt. Mười tham số đều bắt buộc có giá trị. | BR-M14-083, CR-07, CF-13, CF-22, CF-26, NotificationHotelSetting.sql |
| R-14-03-22 | Khoảng giá trị (số nguyên): `GroupThreshold` 2 đến 500 phòng-đơn; `RetryCount` 0 đến 10 (0 là không tự thử lại); `RetryIntervalMinutes` 1 đến 1440; `RetryWindowHours` 1 đến 168; `BatchWaitRetryCount` 1 đến 20; `BatchWaitMinutes` 1 đến 60; `ProviderTimeoutSeconds` 5 đến 120; `ScanIntervalMinutes` 5 đến 60; `AddressRetentionDays` 90 đến 3650. Ngoài khoảng thì chặn lưu "Giá trị [tên ô] phải từ [nhỏ nhất] đến [lớn nhất]". Chín `CK_NotificationHotelSetting_*` khoảng ở CSDL là lưới an toàn. | BR-M14-083, OQ-M14-016 (đã đóng), Q-69 |
| R-14-03-23 | Ô trống thì chặn "Giá trị [tên ô] không được để trống"; số thập phân hoặc chữ thì chặn "Giá trị [tên ô] phải là số nguyên". Máy chủ kiểm lại mọi giá trị, kể cả gọi thẳng API. | BR-M14-083, AC-M14-131 |
| R-14-03-24 | Kiểm chéo CHẶN lưu: `RetryCount` nhân (`RetryIntervalMinutes` cộng `ScanIntervalMinutes`) không được vượt `RetryWindowHours` nhân 60 (mỗi lần thử lại chỉ chạy ở lượt quét đầu sau giãn cách nên tính thêm một chu kỳ quét, D91); sai thì "Số lần thử lại nhân giãn cách không được vượt tuổi tối đa của chuỗi thử lại". `CK_NotificationHotelSetting_RetryWindow` là lưới an toàn. | BR-M14-083, D91, NotificationHotelSetting.sql |
| R-14-03-25 | Kiểm chéo CẢNH BÁO (không chặn): khi lưu `ScanIntervalMinutes` lớn hơn một nửa `LeadOffset` nhỏ nhất của các quy tắc hoạt động loại phút (`CHECKOUT_REMINDER`, `HOLD_UNTIL`) trong tập áp dụng của khách sạn thì hiện hộp xác nhận "Chu kỳ quét [x] phút lớn hơn một nửa số phút nhắc [y] của quy tắc [TriggerCode], nhắc có thể trễ hoặc bị bỏ lỡ" (y là `LeadOffset` nhỏ nhất, `TriggerCode` là loại của quy tắc đó); xác nhận thì lưu. Lúc quét, khách sạn vẫn vi phạm thì ghi `LastError` (F-14-05). Kiểm ở ba chỗ, hai chỗ còn lại ở F-14-02. | BR-M14-103, CF-22, OQ-M14-047 (đã đóng) |
| R-14-03-26 | Hạ `AddressRetentionDays` so với giá trị đang lưu thì hiện hộp xác nhận nêu số dòng nhật ký sẽ bị che địa chỉ nhận ("N dòng nhật ký sẽ bị che địa chỉ nhận, che dần tối đa 1000 dòng mỗi lượt chạy"; N đếm dòng `NotificationLog` có `IsAddressMasked` false, `RecipientAddress` không trống và `CreatedDate` cũ hơn số ngày mới); từ chối thì giữ giá trị cũ và không che dòng nào; xác nhận thì lưu. Việc che thực hiện ở F-14-04 (LF-M14-18). | BR-M14-083, BR-M14-090, CF-26, AC-M14-133 |
| R-14-03-27 | `AddressRetentionDays` mặc định 3650 ngày (khoảng 10 năm), tối thiểu 90; mức mặc định và mức tối thiểu chờ pháp chế (PC-6). Dòng cũ để trống đọc là 3650 chỉ là chuyện dữ liệu cũ; bảng mới không có dòng như vậy. | CF-26, OQ-M14-019, NotificationHotelSetting.sql |
| R-14-03-28 | `SendChannelOrderNotices` (công tắc "Gửi cả thông báo giao dịch cho đơn kênh bán", mặc định Tắt): Tắt thì thông báo giao dịch của đơn kênh bán (đơn có `OnlineCode`) ghi dòng bỏ qua `DON_KENH_BAN`; Bật thì gửi như đơn thường. Chỉ áp cho ba loại giao dịch của đơn đặt phòng; hoá đơn và nhóm nhắc không bị chặn. Xử lý ở F-14-04; tên cột do CMD-08 đặt. | BR-M14-105, CMD-08 (ghi chú), AC-M14-128 |
| R-14-03-29 | Giá trị tham số mới áp dụng cho xử lý SAU thời điểm lưu; dòng nhật ký gửi đã ghi giữ nguyên. Giờ yên tĩnh (`QuietFrom`, `QuietTo`) và trần số tin mỗi khách mỗi ngày chưa có ở giai đoạn 1: chưa thêm cột nào vào `NotificationHotelSetting` (OQ-M14-030). | BR-M14-083, OQ-M14-030 |
| R-14-03-30 | Thiếu cấu hình không làm hỏng dữ liệu đã ghi và không chặn luồng nghiệp vụ của module phát sự kiện: thiếu nhà cung cấp thì không gửi và ghi dòng bỏ qua `KHONG_CO_NHA_CUNG_CAP` (F-14-04). Mặc định kênh: Email bật, SMS tắt; nhà cung cấp SMS KHÔNG bắt buộc (quy tắc SMS chỉ phát sinh dòng bỏ qua sau khi khách sạn tự bật). | BR-M14-007, BR-M14-004, CF-03 |
| R-14-03-31 | Bốn cột kiểm toán của `NotificationProviderConfig` và `NotificationHotelSetting`: `CreatedDate`, `CreatedUser` tự điền khi thêm (người đang đăng nhập); `UpdatedDate`, `UpdatedUser` để trống tới lần sửa đầu tiên rồi tự điền; người dùng không nhập; giờ UTC+7. | BR-M14-002, BR-M14-003, A-59 |
| R-14-03-32 | Mỗi thêm, sửa, xoá cấu hình và mỗi lần sửa tham số ghi nhật ký thao tác vào `adm.Log` của lõi, cùng giao dịch với dữ liệu: thêm và xoá MỘT dòng thao tác; sửa MỘT dòng cho mỗi trường đổi với `Action` = "trường: cũ → mới" (`ProviderCode`, `ApiEndpoint`, `ApiUsername`, `SenderName`, `FromAddress`, `IsActive`, và mười tham số), `ObjectType` / `ObjectId` = chức năng / bản ghi, `DepartmentId` = khách sạn (A-56); riêng `ApiSecret` và `ExtraSettings` theo R-14-03-19. Xem danh sách và Kiểm tra kết nối không ghi nhật ký giá trị. | BR-M14-003, A-67, DC-07, AC-M14-100 |
| R-14-03-33 | Danh sách cấu hình phân trang, lọc và đếm tổng ở máy chủ (DC-14, mặc định 50 dòng, tối đa 100); thứ tự mặc định `Channel` rồi `CreatedDate` giảm dần, thứ tự phụ `Id` giảm dần; bộ lọc Kênh, Trạng thái. | SRS 04_F03 luồng xem danh sách, DC-14 [AI đề xuất thứ tự phụ] |
| R-14-03-34 | `M14-F03-SETTING_EDIT` và `M14-F03-VERIFY` khai `inherit_from` `M14-F03-EDIT` (CR-13): người có quyền sửa cấu hình có quyền sửa tham số và kiểm tra kết nối, không cần quyền riêng. Chức năng thuộc §4 tệp luồng (A-51): không đổi trạng thái hồ sơ, không có key; Quản trị viên là tác nhân duy nhất. | CR-13, AC-M14-100, A-51, A-49 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất]. Thông điệp theo SRS; câu không có ở SRS đánh dấu [AI đề xuất].

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| `Channel` ngoài Email, SMS (ví dụ Internal) | CHANNEL_INVALID | Từ chối, không ghi (kể cả gọi thẳng API) [AI đề xuất câu chữ] |
| `ProviderCode` sai độ dài hoặc ký tự | PROVIDER_CODE_INVALID | "Mã nhà cung cấp phải có từ 1 đến 50 ký tự, chỉ gồm chữ, số, gạch dưới", khoá nút Lưu |
| `ProviderCode` chưa có bộ chuyển đổi | NO_ADAPTER | Cảnh báo "Chưa có bộ chuyển đổi cho mã này: thông báo sẽ bị bỏ qua"; lưu được sau xác nhận |
| `ApiEndpoint`, `ApiUsername`, `ApiSecret`, `SenderName`, `FromAddress`, `ExtraSettings` quá độ dài | LENGTH | "[Tên ô] tối đa [N] ký tự", khoá nút Lưu |
| `ApiEndpoint` sai dạng HTTPS hoặc HOST, cổng ngoài khoảng | ENDPOINT_INVALID | Một trong các câu của R-14-03-7, -8, không ghi |
| Cổng khai hai nơi khác nhau (`ApiEndpoint` và `ExtraSettings.Port`) | PORT_CONFLICT | "Cổng khai hai nơi khác nhau", không ghi |
| `ExtraSettings` không phải JSON hợp lệ | EXTRA_SETTINGS_INVALID | Từ chối, không ghi [AI đề xuất câu chữ] |
| `FromAddress` sai dạng email, hoặc có giá trị khi SMS | FROM_ADDRESS_INVALID | Từ chối, không ghi [AI đề xuất câu chữ] |
| Bật `IsActive` khi thiếu trường bộ chuyển đổi đòi (kể cả `ApiSecret`) | PROVIDER_FIELD_REQUIRED | "Nhà cung cấp [mã] cần [trường]"; giữ khoá đang lưu; không ghi |
| Đã có cấu hình hoạt động cùng khách sạn và kênh | ACTIVE_EXISTS | "Khách sạn đã có cấu hình [Kênh] đang hoạt động. Ngừng cấu hình đó trước.", không ghi |
| `Verify` trả lỗi khi thêm hoặc bật hoạt động | VERIFY_FAILED | Chặn lưu, hiện nguyên văn thông điệp của bộ chuyển đổi, không ghi |
| Kiểm tra kết nối không trả lời trong thời hạn | VERIFY_TIMEOUT | Báo lỗi kết nối, không ghi, không gửi gì [AI đề xuất tên mã và câu chữ] |
| Đổi `Channel` hoặc `HotelId` khi sửa (gọi thẳng API) | IMMUTABLE_FIELD | Từ chối, không ghi [AI đề xuất tên mã và câu chữ] |
| Xoá cấu hình đang hoạt động | CONFIG_ACTIVE | "Cấu hình đang hoạt động. Ngừng hoạt động trước khi xoá." |
| Tham số ngoài khoảng | OUT_OF_RANGE | "Giá trị [tên ô] phải từ [nhỏ nhất] đến [lớn nhất]", giữ giá trị đang lưu, không ghi |
| Tham số trống hoặc không phải số nguyên | REQUIRED / NOT_INTEGER | "Giá trị [tên ô] không được để trống" / "Giá trị [tên ô] phải là số nguyên", không ghi |
| Số lần thử lại nhân giãn cách vượt tuổi tối đa của chuỗi | RETRY_WINDOW_EXCEEDED | "Số lần thử lại nhân giãn cách không được vượt tuổi tối đa của chuỗi thử lại", không ghi |
| Chu kỳ quét lớn so với số phút nhắc, hạ hạn lưu địa chỉ nhận | CONFIRM_REQUIRED | Hộp xác nhận theo R-14-03-25, -26; chỉ ghi sau khi xác nhận; gọi thẳng API không kèm xác nhận thì trả cảnh báo và không ghi [AI đề xuất] |
| Cấu hình hoặc tham số không còn, hoặc thuộc khách sạn khác | NOT_FOUND | "Dữ liệu không tồn tại" |

## Phạm vi dữ liệu & quyền
- Quản trị viên thấy và sửa cấu hình nhà cung cấp và tham số của khách sạn đang mở; không thấy của khách sạn khác (A-10, INV-05). Mọi quản trị viên có quyền xem màn đều thấy `ApiSecret` nguyên văn (D90; giai đoạn 1 luồng phẳng D12).
- Quyền theo `Controller/Action` ở SSO (A-09): tên gợi ý [AI đề xuất] `NotificationProviderConfig/Index` (xem), `Create`, `Edit`, `Delete`, `Verify`; `NotificationHotelSetting/Index`, `Edit`; `Verify` và sửa tham số thừa quyền Sửa (R-14-03-34). Mã truy vết SRS (không dùng làm tên quyền): M14-F03-VIEW, -ADD, -EDIT, -DELETE, -SETTING_EDIT, -VERIFY.
- `ApiSecret` không công bố qua khung nhìn cho module khác; `FromAddress`, `ExtraSettings` là cột nội bộ.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `NotificationProviderConfig` | SELECT | `Id`, `HotelId`, `Channel`, `ProviderCode`, `ApiEndpoint`, `ApiUsername`, `ApiSecret`, `SenderName`, `FromAddress`, `ExtraSettings`, `IsActive`, `CreatedDate`, `UpdatedDate` (lọc `HotelId`); đếm cấu hình hoạt động cùng (`HotelId`, `Channel`) |
| `NotificationProviderConfig` | INSERT | `HotelId`, `Channel`, `ProviderCode`, `ApiEndpoint`, `ApiUsername`, `ApiSecret`, `SenderName`, `FromAddress`, `ExtraSettings`, `IsActive`, `CreatedDate`, `CreatedUser` |
| `NotificationProviderConfig` | UPDATE | `ProviderCode`, `ApiEndpoint`, `ApiUsername`, `ApiSecret`, `SenderName`, `FromAddress`, `ExtraSettings`, `IsActive`, `UpdatedDate`, `UpdatedUser`; `HotelId`, `Channel` KHÔNG đổi |
| `NotificationProviderConfig` | DELETE | một dòng theo `Id`, chỉ khi `IsActive` false |
| `NotificationHotelSetting` | SELECT | `HotelId`, `GroupThreshold`, `RetryCount`, `RetryIntervalMinutes`, `RetryWindowHours`, `BatchWaitRetryCount`, `BatchWaitMinutes`, `ProviderTimeoutSeconds`, `ScanIntervalMinutes`, `AddressRetentionDays`, `SendChannelOrderNotices`; thiếu dòng thì dùng mặc định |
| `NotificationHotelSetting` | INSERT | cùng các cột tham số cộng `HotelId`, `CreatedDate`, `CreatedUser` — lần Lưu tham số đầu tiên của khách sạn |
| `NotificationHotelSetting` | UPDATE | mười cột tham số, `UpdatedDate`, `UpdatedUser`; `HotelId` KHÔNG đổi |
| `NotificationRule` | SELECT | `HotelId`, `TriggerCode`, `Channel`, `LeadOffset`, `IsActive` — tìm `LeadOffset` nhỏ nhất của quy tắc loại phút đang áp dụng để cảnh báo chu kỳ quét |
| `NotificationLog` | SELECT COUNT | `HotelId`, `RecipientAddress`, `IsAddressMasked`, `CreatedDate` — đếm dòng sẽ bị che khi hạ `AddressRetentionDays` |
| `Hotel` | SELECT | `Id`, `Code`, `Name`, `Status` — tên khách sạn đang mở |
| `adm.Log` (lõi; không khai ở front matter, A-67) | INSERT | một dòng thao tác mỗi thêm, xoá cấu hình; một dòng mỗi trường đổi khi sửa cấu hình hoặc tham số: "trường: cũ → mới"; `ApiSecret` và `ExtraSettings` chỉ "đã đặt / đã đổi / đã xoá", KHÔNG giá trị; `DepartmentId` = khách sạn |

`CommandRequest` không dùng (SRS không đặt `RequestId` cho các thao tác cấu hình). Việc che địa chỉ nhận ở `NotificationLog` do F-14-04 làm, chức năng này chỉ đếm. Nơi dùng các tham số của `NotificationHotelSetting` khi xử lý sự kiện: `GroupThreshold` ở F-14-02 R-14-02-66, R-14-02-67 (gộp thông báo chào mừng đơn đoàn); `BatchWaitRetryCount` và `BatchWaitMinutes` ở F-14-02 R-14-02-63 (chờ đủ dòng của lô); `SendChannelOrderNotices` ở F-14-02 R-14-02-47 (kiểm ở khung gửi F-14-04 R-14-04-7).

## Giao diện
[dev duyệt 2026-11-21] (Q-70, theo mặc định: chấp nhận các điểm đề xuất và điểm chung ở decisions.md; A-81) Căn cứ: loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`settings-page`, `form-dialog`, `confirm` trong `fe-ui-catalog.yaml`; `ux/kinds/settings-page.md`, `form-dialog.md`, `confirm.md`); cột, ô, nút lấy từ bảng Hành động và nút, bảng Trường dữ liệu của SRS (`04_F03_cau-hinh-nha-cung-cap`), thông điệp lấy từ SRS. **SRS chỉ mô tả bằng chữ, không có mockup** nên bố cục chi tiết là thiết kế mới của AI (D10). Áp điểm chung C1–C5 của đợt 1 (chip trạng thái, nút Lịch sử, không Xuất / Nhập Excel, một hộp thêm / sửa). Màn xem riêng: không có (hộp sửa đủ, D11).

**Màn và luồng.** M1 Trang "Cấu hình thông báo" của khách sạn đang mở (`settings-page`, không máy bảng, hai thẻ `g-card--titled`): thẻ "Nhà cung cấp gửi thông báo" (lưới con + nút Thêm ở đầu thẻ) và thẻ "Tham số gửi thông báo" (form, một nút Lưu tham số). Bấm **Thêm**, hoặc bấm đúp / nút Sửa trên dòng → M2 Hộp thêm / sửa cấu hình (`form-dialog`, `dialog-lg`, dùng chung) → bấm **Kiểm tra kết nối** → kết quả hiện ngay trong M2 (M3, không mở hộp mới) → bấm **Xoá** trong M2 → M4 Xác nhận xoá (`confirm`, `dialog-md`). Lưu cấu hình chưa có bộ chuyển đổi, hạ hạn lưu địa chỉ nhận, hoặc chu kỳ quét lớn so với số nhắc → M5 Xác nhận cảnh báo (`confirm`, `dialog-md`, Xác nhận / Từ chối).

**M1 — Trang cấu hình (`settings-page`).** Đầu trang: tiêu đề "Cấu hình thông báo · [Tên khách sạn]", `Tải lại`, `Lịch sử`, trợ giúp. *Thẻ 1 "Nhà cung cấp gửi thông báo"* (nút `Thêm` cỡ nhỏ ở đầu thẻ): hàng chip trạng thái *Tất cả · Hoạt động · Ngừng hoạt động* và chip lọc Kênh *Email · SMS*; lưới con (≤ 8 cột hiện mặc định): STT · Kênh (pill xám có icon) · Mã nhà cung cấp · Địa chỉ kết nối · Tên đăng nhập · Khoá API (hiện nguyên văn, R-14-03-16) · Trạng thái (pill có viền) · Ngày sửa; Tên người gửi và Ngày tạo ẩn mặc định. Lưới con ít dòng nên không có hàng tìm ở cột (luật L4 miễn lưới con). Rỗng: "Chưa cấu hình nhà cung cấp. Thông báo Email và SMS sẽ được bỏ qua cho tới khi có cấu hình" + nút "Thêm nhà cung cấp"; lỗi tải: "Thử lại". *Thẻ 2 "Tham số gửi thông báo"*: một form, chia nhóm có tiêu đề (chín ô số và một công tắc): **Gộp và thử lại** (Ngưỡng gộp đơn đoàn · Số lần thử lại · Giãn cách thử lại (phút) · Tuổi tối đa của chuỗi thử lại (giờ)), **Chờ gộp lô** (Số lần giao lại khi chờ gộp lô · Giãn cách chờ gộp lô (phút)), **Nhà cung cấp và quét** (Thời gian chờ nhà cung cấp (giây) · Chu kỳ quét (phút)), **Lưu trữ và đơn kênh bán** (Hạn lưu địa chỉ nhận (ngày) · công tắc "Gửi cả thông báo giao dịch cho đơn kênh bán", mặc định Tắt). Mỗi ô có ghi chú khoảng giá trị (ví dụ "2 đến 500") và giá trị mặc định; chưa có dòng đã lưu thì dải `g-note` "Chưa lưu: đang dùng giá trị mặc định". Nút `Lưu tham số` ở cuối thẻ: khoá khi chưa đổi giá trị, giá trị chưa hợp lệ hoặc đang xử lý; lưu xong toast "Đã lưu tham số gửi thông báo, có hiệu lực ngay". Lỗi hiện dưới đúng ô.

**M2 — Hộp thêm / sửa cấu hình (`dialog-lg`).** Chín ô chia hai nhóm có tiêu đề. *Nhóm "Nhà cung cấp"*: Kênh* (nhóm nút chọn Email · SMS; `readonly` khi sửa) · Mã nhà cung cấp* (chữ, ≤ 50, tự đổi chữ hoa; ghi chú "Ví dụ: SMTP, SENDGRID, ESMS, SPEEDSMS"; mã chưa có bộ chuyển đổi hiện `g-field__note--warn` "Chưa có bộ chuyển đổi cho mã này: thông báo sẽ bị bỏ qua") · Tên người gửi (≤ 100) · Địa chỉ gửi đi (email, ≤ 200; chỉ Email, khoá và trống khi SMS; có dấu * khi bộ chuyển đổi đòi) · Hoạt động (công tắc, bật sẵn). *Nhóm "Kết nối"*: Địa chỉ kết nối (≤ 500; ghi chú dạng theo bộ chuyển đổi: "bắt đầu bằng https://" hoặc "máy-chủ:cổng") · Tên đăng nhập API (≤ 200) · Khoá API (≤ 500, ô chữ thường hiện giá trị đang lưu, ghi chú "Để trống là xoá khoá") · Cấu hình bổ sung (JSON, nhiều dòng, ≤ 2000). Dấu * của từng ô theo danh sách trường bắt buộc mà bộ chuyển đổi của mã khai. Nút: `Lưu` (chính; khoá khi form chưa hợp lệ hoặc đang xử lý), `Kiểm tra kết nối` (viền; chỉ hiện khi bộ chuyển đổi khai `Verify`; khoá khi thông số chưa hợp lệ hoặc đang xử lý), `Đóng`, `Xoá` (chỉ khi sửa), `Lịch sử` ở đầu hộp khi sửa, biểu tượng hợp lệ. M3 (kết quả kiểm tra kết nối): nút quay vòng trong lúc chờ; xong hiện `g-note` tông thành công "Kết nối thành công" hoặc tông lỗi kèm nguyên văn thông điệp của bộ chuyển đổi, ở đầu thân hộp; kèm câu cố định "Chỉ kiểm tra kết nối, không gửi thông báo". Lỗi chặn khi Lưu (đã có cấu hình hoạt động, thiếu trường, `Verify` lỗi) hiện `g-note` tông lỗi ở đầu thân, giữ mọi giá trị đã nhập.

**M4 / M5.** M4: tiêu đề "Xoá cấu hình [Kênh] — [Mã nhà cung cấp]?", câu hậu quả "Cấu hình bị xoá vĩnh viễn; nhật ký gửi cũ giữ nguyên"; cấu hình đang hoạt động thì hiện lỗi "Cấu hình đang hoạt động. Ngừng hoạt động trước khi xoá." thay cho hộp xác nhận; nút `Xoá` (nguy hiểm) / `Huỷ`. M5: ba nội dung theo R-14-03-4, -25, -26 (ví dụ "1200 dòng nhật ký sẽ bị che địa chỉ nhận, che dần tối đa 1000 dòng mỗi lượt chạy"); nút `Xác nhận` (chính) / `Từ chối`.

**Hình phác (M1 / M2).**
```
 M1  Cấu hình thông báo · KS Mẫu                                   [Tải lại] [Lịch sử]
 ┌ Nhà cung cấp gửi thông báo ───────────────────────────────────────── [Thêm] ┐
 │ Tất cả | Hoạt động | Ngừng hoạt động        Kênh: [Email] [SMS]              │
 │ STT Kênh  Mã        Địa chỉ kết nối   Tên đăng nhập  Khoá API  Trạng thái    │
 │  1  Email SMTP      mail.x.vn:587     apiuser        abc123    Hoạt động     │
 └─────────────────────────────────────────────────────────────────────────────┘
 ┌ Tham số gửi thông báo ──────────────────────────────────────────────────────┐
 │ — Gộp và thử lại —   Ngưỡng gộp [ 5 ]  Số lần thử lại [ 3 ]  Giãn cách [ 15 ]  Tuổi tối đa [ 24 ] │
 │ — Chờ gộp lô —       Số lần giao lại [ 5 ]   Giãn cách [ 2 ]                    │
 │ — Nhà cung cấp và quét — Chờ nhà cung cấp [ 30 ]   Chu kỳ quét [ 15 ]          │
 │ — Lưu trữ và đơn kênh bán — Hạn lưu địa chỉ [ 3650 ]   Gửi cả đơn kênh bán (○) │
 │                                                          [Lưu tham số]       │
 └─────────────────────────────────────────────────────────────────────────────┘
 M2 (lg)  Cấu hình nhà cung cấp                                  [Lịch sử]
  — Nhà cung cấp —  Kênh* (Email)(SMS)   Mã* [ SMTP ]   Tên người gửi [   ]
                    Địa chỉ gửi đi [ no-reply@x.vn ]    Hoạt động (●)
  — Kết nối —       Địa chỉ kết nối [ mail.x.vn:587 ]   Tên đăng nhập API [ apiuser ]
                    Khoá API [ abc123 ]                  Cấu hình bổ sung [ {"Port":587} ]
                     [Xoá] [Kiểm tra kết nối] [Đóng] [Lưu]
```

**Điểm cần dev quyết**
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-14-03-1 | Một trang `settings-page` hai thẻ: lưới nhà cung cấp và form tham số cùng màn (đúng "khối luôn hiện cùng danh sách" của SRS), mỗi thẻ lưu riêng | Danh sách nhà cung cấp là màn `list` riêng, tham số sửa ở hộp hoặc trang riêng: tách rõ hai việc, thêm một màn và một lối vào |
| UI-14-03-2 | Khoá API hiện NGUYÊN VĂN ở cả cột lưới và ô hộp sửa như ô thường (đúng D90, BR-M14-111; khung `settings-page` ghi "giá trị bí mật chỉ xem, không hiện lại" nên lệch có chủ ý). Điểm bí mật đưa vào `/security-review` | Che bằng dấu chấm kèm nút "Hiện" bấm mới thấy, hoặc chỉ cho đổi không cho xem: lệch BR-M14-111 điểm (a) và AC-M14-045 / 049; giảm lộ khi chiếu màn hình hoặc chụp màn hình |
| UI-14-03-3 | Cột hiện mặc định 8 (SRS có 10 cột): ẩn Tên người gửi và Ngày tạo, bật lại ở cấu hình cột | Hiện đủ 10 cột (trái luật "≤ 8 cột hiện mặc định") hoặc ẩn cột Khoá API mặc định để khỏi phô khoá |
| UI-14-03-4 | Một nút `Lưu tham số` cho cả khối mười tham số (có kiểm chéo giữa các ô, SRS đòi MỘT lần lưu); chia nhóm có tiêu đề chỉ để dễ đọc | Mỗi nhóm một nút Lưu như chuẩn `settings-page`: lệch hai kiểm chéo giữa các ô khác nhóm (số lần thử lại, giãn cách, chu kỳ quét, tuổi tối đa) |
| UI-14-03-5 | Ô Mã nhà cung cấp là ô chữ có ghi chú gợi ý (SMTP, SENDGRID, ESMS, SPEEDSMS), cho gõ tự do (SRS: chuỗi tự do, không phải enum) — chưa kiểm control combobox "chọn hoặc gõ" của khung | Ô chọn danh sách bộ chuyển đổi đã có kèm mục "Khác…": chặn gõ sai nhưng không hợp "chưa có bộ chuyển đổi vẫn lưu được" |
| UI-14-03-6 | Kết quả Kiểm tra kết nối hiện ngay trong hộp sửa bằng `g-note` đầu thân (không mở hộp mới); nút Kiểm tra kết nối ẩn khi bộ chuyển đổi không khai `Verify` | Luôn hiện nút và báo "Nhà cung cấp này không hỗ trợ kiểm tra": SRS đòi chỉ hiện khi có `Verify` |
| UI-14-03-7 | Nút Xoá luôn hiện khi sửa; bấm khi cấu hình đang hoạt động thì báo lỗi của SRS | Khoá sẵn nút Xoá kèm tooltip "Ngừng hoạt động trước khi xoá": ít một lần bấm sai, lệch chữ "chặn khi đang hoạt động" của SRS |
| UI-14-03-8 | Khi chưa có dòng tham số hiện giá trị mặc định kèm dải "Chưa lưu: đang dùng giá trị mặc định"; nút Lưu tham số khoá tới khi đổi giá trị (SRS) nên muốn lưu đúng mặc định phải đổi một ô rồi đổi lại | Cho lưu cả khi chưa đổi để tạo dòng mặc định: lệch "khoá khi chưa đổi giá trị" của SRS |
| UI-14-03-9 | Không có Xuất / Nhập Excel và không in (SRS: không xuất file, không in; điểm chung C3) | Thêm `Xuất Excel` theo chuẩn list: thêm endpoint `Export`; không nên cho cột Khoá API vào tệp xuất |

## Còn mở
- Giao diện: dev đã duyệt theo mặc định ngày 2026-11-21 (A-81); chưa duyệt thì không tự chốt các điểm UI-14-03-1…9.
- **Bí mật, đưa vào `/security-review`** (cấu hình có thể chứa khoá API): (1) nhật ký `adm.Log` KHÔNG ghi giá trị `ApiSecret` và `ExtraSettings` (R-14-03-19, `[AI đề xuất]`) — LỆCH SRS (BR-M14-003, CO-3 hợp đồng 0.4.42, AC-M14-049 đòi ghi nguyên văn cũ và mới): dev xác nhận, và hợp đồng cần sửa; `adm.Log` chỉ ghi thêm nên không rút lại được nên chọn không ghi từ đầu; (2) `ApiSecret` lưu nguyên văn không mã hoá và hiện nguyên văn ở lưới và hộp sửa (D90, R-14-03-16): xem lại nơi lưu (cột, bản sao lưu), nơi trả (API, khung nhìn), bản chụp màn hình; (3) `NotificationLog.ErrorMessage` nguyên văn thông điệp của nhà cung cấp có thể lặp lại khoá API (AC-M14-049, BR-M14-112 cố ý không lọc) và hiện ở nhật ký gửi (F-14-04); (4) `ExtraSettings` là JSON tự do có thể chứa mật khẩu hay khoá; (5) `ApiEndpoint` do quản trị nhập rồi máy chủ gọi tới (Kiểm tra kết nối và lúc gửi): nguy cơ SSRF (gọi vào địa chỉ nội bộ), chưa có quy tắc chặn vì SMTP nội bộ cũng là cách dùng hợp lệ; (6) máy chủ không đưa `ApiSecret` vào nhật ký kỹ thuật (R-14-03-20, `[AI đề xuất]`); (7) nhà cung cấp có thể đặt ở nước ngoài (OQ-M14-031).
- **A-81** (điểm AI tự đặt ở bảng MOD-14, dev đã duyệt theo mặc định ngày 2026-11-21 (A-81)) liên quan chức năng này: `NotificationHotelSetting` có chín CHECK khoảng và CHECK chéo thử lại (khác `Hotel` ở A-62 điểm 1; muốn sửa khoảng bằng cấu hình thì bỏ CHECK khoảng, giữ CHECK chéo); mười cột tham số đều NOT NULL kèm DEFAULT; `NotificationProviderConfig` có CHECK `ProviderCode` không rỗng, CHECK "SMS thì `FromAddress` NULL", chỉ mục duy nhất lọc `IsActive` = 1 (ngoại lệ có chủ đích của quy ước không lọc ở A-60); KHÔNG CHECK `ISJSON`, dạng `ApiEndpoint`, ký tự `ProviderCode` (máy chủ kiểm); `ApiSecret` lưu nguyên văn theo D90. Đang dùng mặc định "chấp nhận như đã viết".
- **OQ-M14-011** (SRS, mở): `SenderName` và ràng buộc một cấu hình hoạt động cho mỗi (khách sạn, kênh) do người viết thêm; nhà cung cấp email và SMS cụ thể chưa chọn, chọn lúc triển khai thật. Đang giữ như đã viết; danh sách bộ chuyển đổi (mã, `EndpointKind`, trường bắt buộc, có `Verify`) là dữ liệu ở mã chốt ở GĐ 6, hiện chưa có bộ nào.
- **OQ-M14-015** (SRS, mở): giới hạn tốc độ gửi, cách nhà cung cấp báo thư trả lại và khoá chống lặp qua `MessageKey` chưa biết cho tới khi chọn nhà cung cấp; bộ chuyển đổi khai các điều này, MOD-14 gửi tuần tự theo giới hạn đó.
- **OQ-M14-019** (SRS, mở, chờ pháp chế PC-6): hạn lưu địa chỉ nhận (mặc định 3650 ngày, tối thiểu 90) và cách che bản sao không gắn khách; đang theo mặc định của SRS.
- **OQ-M14-030** (SRS, mở, chờ pháp chế PC-5): giờ yên tĩnh (`QuietFrom`, `QuietTo`) và trần số tin mỗi khách mỗi ngày; chưa thêm cột nào vào `NotificationHotelSetting` (thêm sau bằng cột trống được, CR-01).
- **OQ-M14-031** (SRS, mở, chờ pháp chế PC-12): bằng chứng đồng ý, thời hạn xử lý khi khách từ chối, và việc dùng nhà cung cấp đặt ở nước ngoài; chưa có ràng buộc nào ở màn này.
- **OQ-M14-032** (SRS, mở): chưa có cảnh báo "nhà cung cấp lỗi liên tiếp" ở giai đoạn 1; nút Kiểm tra kết nối là biện pháp duy nhất bắt sai cấu hình sớm; khi cần thêm một loại thông báo cuối danh mục (CR-02).
- **OQ-M14-045** (SRS, mở): bộ chuyển đổi tự khai `EndpointKind` `HTTPS` hoặc `HOST`; mã chưa có bộ chuyển đổi nhận một trong hai dạng; chờ đội triển khai xác nhận khi chọn nhà cung cấp thật.
- **SRS lệch nhỏ:** bảng Trường dữ liệu của M14-F03 ghi `FromAddress` "bắt buộc khi `Channel` Email", còn `05_du-lieu.md` và `NotificationProviderConfig.sql` cho cột trống được và BR-M14-107 điểm (d) chỉ đòi theo bộ chuyển đổi; đang theo máy chủ kiểm khi cấu hình hoạt động (R-14-03-9, `[AI đề xuất]`).
- **SRS lệch nhỏ:** CF-22 hợp đồng 0.4.44 đặt mức sàn "số phút nhắc của quy tắc Chung không nhỏ hơn `ScanIntervalMinutes` của mọi khách sạn", còn M14-F02 và M14-F03 chỉ cảnh báo, không chặn (OQ-M14-047 đã đóng); đang theo SRS module (R-14-03-25).
- Mã lỗi, tên quyền, thời hạn của Kiểm tra kết nối (`ProviderTimeoutSeconds`) và cách bắt buộc xác nhận cho lời gọi thẳng API là điều AI đề xuất, chốt ở GĐ 6.
