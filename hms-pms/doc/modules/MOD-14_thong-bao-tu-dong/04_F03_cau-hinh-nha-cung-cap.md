---
part_of: MOD-14
file: 04_F03_cau-hinh-nha-cung-cap.md
kind: function
function: M14-F03
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F03.md]
---
### M14-F03 Cấu hình nhà cung cấp

#### Mục đích
Cho từng khách sạn khai báo nhà cung cấp gửi email và SMS mà không gắn một nhà cung cấp cụ thể: mã nhà cung cấp là chuỗi tự do, mỗi mã ứng với một bộ chuyển đổi (EP-03). Khoá của nhà cung cấp (`ApiSecret`) lưu nguyên văn và hiện đầy đủ ở màn này cho người được core cho vào màn (D90). Chức năng cũng giữ tham số gửi thông báo của khách sạn: ngưỡng gộp đơn đoàn, số lần và giãn cách thử lại, thời gian chờ nhà cung cấp, chu kỳ quét và hạn lưu địa chỉ nhận (CF-13, CF-22, CF-26).

#### Tác nhân và tiền điều kiện
Quản trị viên. Phạm vi `per_hotel`: khách sạn đã chọn, chọn rồi không đổi (BR-M14-001). Tiền điều kiện: người dùng đã đăng nhập qua core; khách sạn thuộc tập khách sạn được gán (INV-05). Cấu hình không bắt buộc: thiếu cấu hình thì hệ thống chỉ không gửi (CF-03, BR-M14-007).

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M14-F03-VIEW | Bộ lọc Kênh, Trạng thái (Tất cả, Hoạt động, Ngừng hoạt động); phân trang; tiêu đề cột | Xem, lọc, sắp xếp danh sách cấu hình của khách sạn đã chọn; cột: `Channel`, `ProviderCode`, `ApiEndpoint`, `ApiUsername`, `SenderName`, `ApiSecret` (hiện nguyên văn, BR-M14-111), `IsActive`, ngày tạo, ngày sửa | Luôn hiện |
| M14-F03-ADD | Nút Thêm mới; nút Lưu khi thêm | Mở hộp thoại trống và lưu cấu hình mới của khách sạn đã chọn | Lưu khoá khi form chưa hợp lệ hoặc đang xử lý |
| M14-F03-EDIT | Nút Sửa trên dòng; nút Lưu khi sửa; công tắc Hoạt động | Sửa cấu hình, đổi hoặc xoá `ApiSecret` (để trống là xoá khoá, BR-M14-111), đổi trạng thái hoạt động | Lưu khoá khi form chưa hợp lệ hoặc đang xử lý; ô `Channel` chỉ đọc khi sửa |
| M14-F03-DELETE | Nút Xoá trong hộp thoại sửa | Xoá cấu hình không hoạt động | Chỉ hiện khi sửa; khoá khi đang xử lý; chặn khi cấu hình đang hoạt động (BR-M14-045) |
| M14-F03-SETTING_EDIT | Khối Tham số gửi thông báo: ô nhập Ngưỡng gộp đơn đoàn (`GroupThreshold`); ô nhập Số lần thử lại (`RetryCount`); ô nhập Giãn cách thử lại, tính bằng phút (`RetryIntervalMinutes`); ô nhập Tuổi tối đa của chuỗi thử lại, tính bằng giờ (`RetryWindowHours`); ô nhập Số lần giao lại khi chờ gộp lô (`BatchWaitRetryCount`); ô nhập Giãn cách chờ gộp lô, tính bằng phút (`BatchWaitMinutes`); ô nhập Thời gian chờ nhà cung cấp, tính bằng giây (`ProviderTimeoutSeconds`); ô nhập Chu kỳ quét, tính bằng phút (`ScanIntervalMinutes`); ô nhập Hạn lưu địa chỉ nhận, tính bằng ngày (`AddressRetentionDays`, mặc định 3650, tối thiểu 90); công tắc Gửi cả thông báo giao dịch cho đơn kênh bán (`SendChannelOrderNotices`, mặc định Tắt); nút Lưu tham số | Xem và sửa tham số gửi thông báo của khách sạn đã chọn (CF-13, CF-22, CF-26; BR-M14-083, BR-M14-090, BR-M14-105). Mã mới của bản 0.4.0, khai `inherit_from` `M14-F03-EDIT` (CR-13) | Khối luôn hiện cùng danh sách cấu hình; nút Lưu tham số khoá khi chưa đổi giá trị, giá trị chưa hợp lệ hoặc đang xử lý (BR-M14-083) |
| M14-F03-VERIFY | Nút Kiểm tra kết nối trong hộp thoại thêm và sửa | Gọi hàm `Verify` của bộ chuyển đổi để xác thực kết nối bằng thông số đang nhập, hiện kết quả thành công hoặc thông điệp lỗi; không gửi thông báo nào và không ghi nhật ký gửi (BR-M14-107). Mã mới của bản 0.9, khai `inherit_from` `M14-F03-EDIT` (CR-13) | Chỉ hiện khi bộ chuyển đổi của `ProviderCode` đã khai hàm `Verify`; khoá khi thông số chưa hợp lệ hoặc đang xử lý |
| - | Nút Đóng | Đóng hộp thoại không lưu | Luôn hiện trong hộp thoại |
| - | Biểu tượng hợp lệ | Báo đã nhập đủ hoặc chưa đủ thông tin | Luôn hiện trong hộp thoại |

#### Trường dữ liệu

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `Id` | int, tự tăng | có | - | tự sinh | Không nhập |
| `HotelId` | int, tham chiếu `Hotel.Id` | có | khách sạn đã chọn; không đổi sau khi tạo | khách sạn đang chọn | BR-M14-001, BR-M14-040 |
| `Channel` | tinyint | có | 0 Email; 1 SMS; không có giá trị Internal; không đổi sau khi tạo | - | BR-M14-004, BR-M14-040 |
| `ProviderCode` | nvarchar | có | từ 1 đến 50 ký tự, chuỗi tự do không phải enum, tự đổi chữ hoa, chỉ chữ A đến Z, số, gạch dưới; nguồn gợi ý SMTP, SENDGRID, ESMS, SPEEDSMS | - | BR-M14-041, BR-M14-107 |
| `ApiEndpoint` | nvarchar | không | tối đa 500 ký tự; có giá trị thì đúng dạng bộ chuyển đổi khai: địa chỉ bắt đầu bằng `https://` hoặc `máy-chủ[:cổng]` (BR-M14-107 điểm b) | trống | BR-M14-042, BR-M14-107 |
| `ApiUsername` | nvarchar | không | tối đa 200 ký tự | trống | BR-M14-042 |
| `ApiSecret` | nvarchar, ô nhập thường hiện giá trị đang lưu | không | tối đa 500 ký tự; lưu nguyên văn; để trống khi sửa là xoá khoá | trống | BR-M14-042, BR-M14-111 |
| `SenderName` | nvarchar | không | tối đa 100 ký tự | trống | BR-M14-044 |
| `FromAddress` | nvarchar | không | tối đa 200 ký tự; địa chỉ gửi đi của Email theo định nghĩa email của BR-M14-100; bắt buộc khi `Channel` Email, để trống khi SMS | trống | BR-M14-107 |
| `ExtraSettings` | nvarchar | không | tối đa 2000 ký tự, dạng JSON | trống | BR-M14-107 |
| `Setting.Id` | int, tự tăng (bảng `NotificationHotelSetting`) | có | - | tự sinh | Không nhập |
| `GroupThreshold` | int, ô nhập Ngưỡng gộp đơn đoàn (bảng `NotificationHotelSetting`) | có | từ 2 đến 500 phòng-đơn | 5 | BR-M14-083, BR-M14-081 |
| `RetryCount` | int, ô nhập Số lần thử lại (bảng `NotificationHotelSetting`) | có | từ 0 đến 10; 0 là không tự thử lại | 3 | BR-M14-083, BR-M14-084 |
| `RetryIntervalMinutes` | int, ô nhập Giãn cách thử lại (bảng `NotificationHotelSetting`) | có | từ 1 đến 1440 phút | 15 | BR-M14-083, BR-M14-084 |
| `RetryWindowHours` | int, ô nhập Tuổi tối đa của chuỗi thử lại (bảng `NotificationHotelSetting`) | có | từ 1 đến 168 giờ; `RetryCount` nhân (`RetryIntervalMinutes` cộng `ScanIntervalMinutes`) không vượt giá trị này nhân 60 | 24 | BR-M14-083, BR-M14-084 |
| `BatchWaitRetryCount` | int, ô nhập Số lần giao lại khi chờ gộp lô (bảng `NotificationHotelSetting`) | có | từ 1 đến 20 | 5 | BR-M14-083, BR-M14-082 |
| `BatchWaitMinutes` | int, ô nhập Giãn cách chờ gộp lô (bảng `NotificationHotelSetting`) | có | từ 1 đến 60 phút | 2 | BR-M14-083, BR-M14-082 |
| `ProviderTimeoutSeconds` | int, ô nhập Thời gian chờ nhà cung cấp (bảng `NotificationHotelSetting`) | có | từ 5 đến 120 giây | 30 | BR-M14-083, BR-M14-047 |
| `ScanIntervalMinutes` | int, ô nhập Chu kỳ quét (bảng `NotificationHotelSetting`) | có | từ 5 đến 60 phút | 15 | BR-M14-083, BR-M14-060 |
| `AddressRetentionDays` | int, ô nhập Hạn lưu địa chỉ nhận (bảng `NotificationHotelSetting`) | có | từ 90 đến 3650 ngày; dòng cũ để trống đọc là 3650 | 3650 | BR-M14-083, BR-M14-090 |
| `SendChannelOrderNotices` | bit, công tắc Gửi cả thông báo giao dịch cho đơn kênh bán (bảng `NotificationHotelSetting`) | có | true hoặc false | false | BR-M14-083, BR-M14-105 |
| `IsActive` | bit | có | true hoặc false | true | BR-M14-043 |
| `CreatedDate` | datetime2 | có | giờ UTC+7 | thời điểm tạo | BR-M14-002, BR-M14-003 |
| `CreatedUser` | int, mã người dùng của core | có | - | người dùng đang đăng nhập | BR-M14-003 |
| `UpdatedDate` | datetime2 | không | giờ UTC+7 | trống | BR-M14-002, BR-M14-003 |
| `UpdatedUser` | int, mã người dùng của core | không | - | trống | BR-M14-003 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M14-001, BR-M14-002, BR-M14-003, BR-M14-004, BR-M14-005, BR-M14-006, BR-M14-007.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M14-040 | PHẢI | Cấu hình nhà cung cấp là của một khách sạn: `HotelId` bắt buộc và không đổi sau khi tạo. `Channel` chỉ nhận Email (0) hoặc SMS (1); kênh Internal không có cấu hình vì không gửi ra ngoài. Nhà cung cấp chỉ khai theo khách sạn (CF-03); chuỗi nhiều khách sạn khai từng khách sạn (CF-03 bản 0.4.1 ghi nhà cung cấp theo khách sạn). | DB Phần B.8 (`NotificationProviderConfig`); BR-M14-004 |
| BR-M14-041 | PHẢI | `ProviderCode` bắt buộc, chuỗi tự do tối đa 50 ký tự, KHÔNG phải enum, được cắt khoảng trắng hai đầu, đổi chữ hoa và chỉ gồm A đến Z, 0 đến 9, gạch dưới (BR-M14-107). Mỗi `ProviderCode` ứng với một bộ chuyển đổi trong hệ thống. Lưu một mã chưa có bộ chuyển đổi vẫn được, sau khi hộp thoại cảnh báo "Chưa có bộ chuyển đổi cho mã này: thông báo sẽ bị bỏ qua"; lúc gửi ghi Skipped `KHONG_CO_BO_CHUYEN_DOI`. Nhà cung cấp cụ thể do đội triển khai chọn lúc triển khai thật, cùng cách làm với hoá đơn điện tử [CẦN XÁC NHẬN: OQ-M14-011]. | DB Phần B.8; M12 mục 2 điểm 1; EP-03 |
| BR-M14-042 | PHẢI | `ApiEndpoint` (tối đa 500 ký tự), `ApiUsername` (tối đa 200 ký tự), `ApiSecret` (tối đa 500 ký tự) đều không bắt buộc khi lưu, nhưng bộ chuyển đổi khai trường nào bắt buộc thì không bật được `IsActive` khi thiếu trường đó (BR-M14-107). `ApiSecret` lưu nguyên văn ở cột `ApiSecret` (tối đa 500 ký tự), không mã hoá và không che (D90); ô `ApiSecret` hiện đúng giá trị đang lưu như một ô thường, cách đổi và xoá khoá ở BR-M14-111. | DB Phần B.8 (cột `ApiSecretEncrypted` của nguồn thành `ApiSecret` theo D90); BR-M14-111 |
| BR-M14-043 | PHẢI | Tối đa một cấu hình `IsActive` true cho mỗi (`HotelId`, `Channel`). Bật hoặc thêm cấu hình hoạt động thứ hai cùng khách sạn và kênh thì chặn, hiện "Khách sạn đã có cấu hình [Kênh] đang hoạt động. Ngừng cấu hình đó trước." Số cấu hình không hoạt động không giới hạn. Ràng buộc này do người viết thêm [CẦN XÁC NHẬN: OQ-M14-011]. | DB Phần B.8 (nguồn không nêu) |
| BR-M14-044 | PHẢI | `SenderName` không bắt buộc, tối đa 100 ký tự: tên hiển thị của người gửi email hoặc tên thương hiệu của SMS; chuyển nguyên cho bộ chuyển đổi. Cột do người viết thêm [CẦN XÁC NHẬN: OQ-M14-011]. | DB Phần B.8 (nguồn không có cột này) |
| BR-M14-045 | PHẢI | Xoá cấu hình: chặn khi `IsActive` true, hiện "Cấu hình đang hoạt động. Ngừng hoạt động trước khi xoá."; các trường hợp còn lại xoá thật sau hộp thoại xác nhận. Nhật ký đã ghi giữ `ProviderCode` của lúc gửi nên không cần cấu hình cũ. | M19 mục 4; DB Phần D |
| BR-M14-047 | PHẢI | Bộ chuyển đổi nhà cung cấp là giao diện thống nhất cho mọi nhà cung cấp. Đầu vào: `Channel`, địa chỉ nhận, `Subject` (chỉ Email), nội dung, `SenderName`, `MessageKey` (băm của `DedupKey`, để nhà cung cấp có hỗ trợ khoá chống lặp thì không gửi hai lần) `FromAddress` (chỉ Email), `MessageClass` (`Transaction` với nhóm giao dịch, `Promotion` với nhóm nhắc và tiếp thị, để SMS chọn loại tin chăm sóc khách hàng hay quảng cáo) và thông số cấu hình (`ApiEndpoint`, `ApiUsername`, `ApiSecret`, `ExtraSettings`). Bộ chuyển đổi có thể khai hàm `Verify` (BR-M14-107). Đầu ra: thành công hoặc lỗi, `ProviderMessageId` nếu có, thông điệp lỗi. Thời gian chờ tối đa `ProviderTimeoutSeconds` (CF-22, mặc định 30 giây) cho mỗi lần gọi; quá hạn tính là lỗi. Bộ chuyển đổi có thể báo thư trả lại cho một `ProviderMessageId` (BR-M14-086). Thêm nhà cung cấp là thêm một bộ chuyển đổi, không sửa luồng gửi. | EP-03; M19 mục 5 |
| BR-M14-083 | PHẢI | Tham số gửi thông báo của khách sạn (CF-13, CF-22, CF-26) nằm ở bảng `NotificationHotelSetting`, tối đa một dòng cho mỗi `HotelId`, sửa ở M14-F03-SETTING_EDIT: `GroupThreshold` (số nguyên từ 2 đến 500, mặc định 5; CF-13); bảy giá trị của CF-22: `RetryCount` (từ 0 đến 10, mặc định 3), `RetryIntervalMinutes` (từ 1 đến 1440, mặc định 15), `RetryWindowHours` (tuổi tối đa của chuỗi thử lại tính từ lần gửi đầu, từ 1 đến 168 giờ, mặc định 24), `BatchWaitRetryCount` (số lần giao lại EV-26 khi dòng đệm chưa đủ, từ 1 đến 20, mặc định 5), `BatchWaitMinutes` (giãn cách giữa các lần giao lại đó, từ 1 đến 60 phút, mặc định 2), `ProviderTimeoutSeconds` (từ 5 đến 120, mặc định 30), `ScanIntervalMinutes` (từ 5 đến 60, mặc định 15); `AddressRetentionDays` (từ 90 đến 3650, mặc định 3650, dòng cũ để trống đọc là 3650; CF-26); và cờ `SendChannelOrderNotices` (công tắc, mặc định Tắt; BR-M14-105). Hai kiểm chéo (kiểm thứ nhất chặn lưu, kiểm thứ hai chỉ cảnh báo và cần xác nhận): `RetryCount` nhân (`RetryIntervalMinutes` cộng `ScanIntervalMinutes`) không được vượt `RetryWindowHours` nhân 60 (mỗi lần thử lại chỉ chạy ở lượt quét đầu tiên sau giãn cách nên độ trễ thật tới một chu kỳ quét; tính thêm một chu kỳ quét để chuỗi thử lại cuối không bị tuổi tối đa cắt, D91), sai thì hiện "Số lần thử lại nhân giãn cách không được vượt tuổi tối đa của chuỗi thử lại"; và `ScanIntervalMinutes` nên không lớn hơn một nửa `LeadOffset` nhỏ nhất của quy tắc loại phút đang áp dụng, kiểm cả lúc lưu `ScanIntervalMinutes` lẫn lúc lưu quy tắc loại phút; vi phạm thì hộp xác nhận chứ không chặn (BR-M14-103). Ô trống, số thập phân hay chữ thì chặn với "Giá trị [tên ô] không được để trống" hoặc "Giá trị [tên ô] phải là số nguyên". Hạ `AddressRetentionDays` so với giá trị đang lưu thì hộp xác nhận nêu số dòng nhật ký sẽ bị che địa chỉ, che dần tối đa 1000 dòng mỗi lượt chạy (BR-M14-090). Khách sạn chưa có dòng dùng mặc định và không bị chặn (CR-07). Giá trị mới áp cho xử lý sau thời điểm lưu; dòng nhật ký đã ghi giữ nguyên. Giá trị ngoài khoảng thì chặn lưu, hiện "Giá trị [tên ô] phải từ [nhỏ nhất] đến [lớn nhất]". Tên bảng và cột có ở mục 2.3 của hợp đồng 0.4.41 (ba cột `RetryWindowHours`, `BatchWaitRetryCount`, `BatchWaitMinutes` và cột `SendChannelOrderNotices` mặc định Tắt; `AddressRetentionDays` luôn có giá trị, dòng cũ để trống đọc là 3650, CF-26); khoảng `RetryWindowHours` 1 đến 168, `BatchWaitRetryCount` 1 đến 20 và `BatchWaitMinutes` 1 đến 60 là điều của CF-22 hợp đồng 0.4.41, các khoảng còn lại do module đặt và khách sạn đổi được trong khoảng đó (OQ-M14-016 đã đóng). Sửa tham số ghi nhật ký thao tác của core kèm giá trị trước và sau (BR-M14-003). | CF-13; CF-22; CF-26; CR-07; D89 |
| BR-M14-107 | PHẢI | Cấu hình nhà cung cấp kiểm được và đủ thông số: (a) `ProviderCode` được cắt khoảng trắng hai đầu, đổi chữ hoa, chỉ gồm A đến Z, 0 đến 9 và gạch dưới, từ 1 đến 50 ký tự; sai thì hiện "Mã nhà cung cấp phải có từ 1 đến 50 ký tự, chỉ gồm chữ, số, gạch dưới"; (b) mỗi bộ chuyển đổi khai dạng địa chỉ kết nối của mình, `EndpointKind`: `HTTPS` (mặc định, địa chỉ web của nhà cung cấp) hoặc `HOST` (tên máy chủ kèm cổng tuỳ chọn, dùng cho SMTP); `ApiEndpoint` có giá trị thì PHẢI đúng dạng đã khai (D91): `HTTPS` bắt đầu bằng `https://`, sai thì hiện "Địa chỉ kết nối phải bắt đầu bằng https://"; `HOST` có dạng `máy-chủ` hoặc `máy-chủ:cổng`, máy chủ chỉ gồm chữ, số, dấu chấm và gạch ngang (1 đến 253 ký tự, không có `://` hay dấu gạch chéo), cổng là số nguyên từ 1 đến 65535, sai thì hiện "Địa chỉ kết nối phải có dạng máy-chủ hoặc máy-chủ:cổng (ví dụ smtp.x.vn:587)" hoặc "Cổng phải từ 1 đến 65535"; cổng khai ở cả `ApiEndpoint` và khoá `Port` của `ExtraSettings` mà khác nhau thì chặn "Cổng khai hai nơi khác nhau"; `ProviderCode` chưa có bộ chuyển đổi (chưa biết dạng) chấp nhận một trong hai dạng, sai cả hai thì hiện "Địa chỉ kết nối phải bắt đầu bằng https:// hoặc có dạng máy-chủ hoặc máy-chủ:cổng"; quá giới hạn thì hiện "[Tên ô] tối đa [N] ký tự" (`ApiEndpoint` 500, `ApiUsername` 200, `ApiSecret` 500) (OQ-M14-045); (c) hai cột mới `FromAddress` (nvarchar tối đa 200 ký tự, địa chỉ gửi đi của Email theo định nghĩa email của BR-M14-100, bắt buộc khi `Channel` Email và để trống khi SMS) và `ExtraSettings` (nvarchar tối đa 2000 ký tự, dạng JSON, trống được, chứa cổng, tên thương hiệu SMS, chế độ bảo mật kết nối); (d) bộ chuyển đổi khai danh sách trường bắt buộc trong `ApiEndpoint`, `ApiUsername`, `ApiSecret`, `FromAddress`, `ExtraSettings`: thiếu trường thì không bật được `IsActive`, hiện "Nhà cung cấp [mã] cần [trường]"; (e) kiểm tra kết nối (M14-F03-VERIFY): bộ chuyển đổi có thể khai hàm `Verify` xác thực kết nối bằng thông số đang nhập, không gửi thông báo nào và không ghi nhật ký gửi (nên không phải nút gửi thử); bộ chuyển đổi đã khai `Verify` thì thêm mới hoặc bật `IsActive` yêu cầu `Verify` thành công ở chính lần lưu, lỗi thì chặn và hiện nguyên văn thông điệp của bộ chuyển đổi (BR-M14-112); bộ chuyển đổi không khai `Verify` thì không kiểm. Cảnh báo "nhà cung cấp lỗi liên tiếp" cho quản lý chưa làm ở giai đoạn 1 [CẦN XÁC NHẬN: OQ-M14-032]. | EP-03; BR-M14-047; D89; D90 |
| BR-M14-111 | PHẢI | Khoá của nhà cung cấp lưu và hiện nguyên văn (D90, hợp đồng 0.4.42 đã bỏ INV-33): (a) ô `ApiSecret` ở hộp thoại thêm, hộp thoại sửa và cột `ApiSecret` của danh sách hiện đúng giá trị đang lưu như một ô thường, cho người được core cho vào màn này; KHÔNG có chữ "Đã có khoá" hay "Chưa có khoá"; (b) để trống ô `ApiSecret` khi sửa nghĩa là xoá khoá (cột thành trống), KHÔNG còn nghĩa giữ khoá cũ; giữ nguyên giá trị đang hiện thì cột không đổi; (c) bộ chuyển đổi của `ProviderCode` đã khai `ApiSecret` bắt buộc (BR-M14-107 điểm d) thì không lưu được cấu hình `IsActive` true khi `ApiSecret` trống, hiện "Nhà cung cấp [mã] cần ApiSecret" và giữ nguyên khoá đang lưu; cấu hình không hoạt động xoá khoá được, và bật lại `IsActive` khi `ApiSecret` còn trống bị chặn cùng thông điệp; (d) nhật ký thao tác của core ghi giá trị trước và sau của `ApiSecret` như mọi cột (BR-M14-003). | D90; BR-M14-003; BR-M14-042; BR-M14-107 |

#### Luồng
Luồng riêng của chức năng:

Luồng xem danh sách cấu hình.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Mở chức năng với khách sạn đã chọn | Hệ thống hiện danh sách cấu hình của khách sạn, sắp xếp theo `Channel` rồi ngày tạo mới nhất trước; `ApiSecret` hiện nguyên văn (BR-M14-111) |
| 2 | Người dùng | Chọn bộ lọc Kênh, Trạng thái | Danh sách chỉ còn cấu hình khớp |
| 3 | Người dùng | Đổi trang, đổi số dòng, hoặc bấm tiêu đề cột | Danh sách tải lại theo trang và thứ tự sắp xếp mới |

Luồng thêm cấu hình.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Bấm Thêm mới | Hộp thoại trống mở; công tắc Hoạt động bật; `HotelId` là khách sạn đã chọn |
| 2 | Người dùng | Chọn `Channel` (Email hoặc SMS), nhập `ProviderCode`, `ApiEndpoint`, `ApiUsername`, `ApiSecret`, `SenderName`, `FromAddress` (Email), `ExtraSettings`; bấm Kiểm tra kết nối nếu muốn (M14-F03-VERIFY) | Biểu tượng hợp lệ báo đủ hoặc thiếu; nút Lưu khoá khi chưa hợp lệ |
| 3 | Người dùng | Bấm Lưu | Hệ thống kiểm cấu hình hoạt động thứ hai cùng kênh (BR-M14-043) và bộ chuyển đổi của `ProviderCode` (BR-M14-041), thông số bắt buộc và kết quả `Verify` (BR-M14-107) |
| 4 | Hệ thống | Đã có cấu hình hoạt động cùng kênh | Chặn, hiện lỗi của BR-M14-043, không ghi |
| 5 | Hệ thống | Chưa có bộ chuyển đổi | Hiện cảnh báo của BR-M14-041 và chờ xác nhận |
| 6 | Hệ thống | Hợp lệ | Ghi cấu hình kèm `ApiSecret` nguyên văn, điền `CreatedDate` và `CreatedUser`; core ghi nhật ký giá trị sau (BR-M14-003); đóng hộp thoại và nạp lại danh sách |

Luồng sửa cấu hình.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Bấm Sửa trên một dòng | Hệ thống nạp lại cấu hình mới nhất theo `Id` rồi mở hộp thoại; cấu hình không còn hoặc thuộc khách sạn khác thì báo "Dữ liệu không tồn tại"; ô `ApiSecret` hiện giá trị đang lưu (trống nếu chưa có); `Channel` chỉ đọc |
| 2 | Người dùng | Đổi trường rồi bấm Lưu | Hệ thống kiểm như luồng thêm, loại trừ chính cấu hình này khi đếm cấu hình hoạt động |
| 3 | Hệ thống | `ApiSecret` để trống | Xoá khoá: `ApiSecret` thành trống; nếu bộ chuyển đổi khai `ApiSecret` bắt buộc và cấu hình sẽ hoạt động thì chặn theo BR-M14-111, không ghi |
| 4 | Hệ thống | `ApiSecret` có giá trị | Ghi nguyên văn giá trị trong ô: giữ nguyên giá trị đang hiện thì cột không đổi, khác thì thay; nhật ký của core ghi giá trị trước và sau (BR-M14-003) |
| 5 | Hệ thống | Hợp lệ | Ghi cấu hình, điền `UpdatedDate` và `UpdatedUser`; đóng hộp thoại và nạp lại danh sách; thông báo gửi sau thời điểm lưu dùng giá trị mới |

Luồng xoá cấu hình.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Bấm Xoá trong hộp thoại sửa | Hệ thống kiểm `IsActive` (BR-M14-045) |
| 2 | Hệ thống | `IsActive` true | Chặn, hiện "Cấu hình đang hoạt động. Ngừng hoạt động trước khi xoá." |
| 3 | Hệ thống | Không bị chặn | Hiện hộp thoại xác nhận xoá |
| 4 | Người dùng | Xác nhận | Xoá thật; core ghi nhật ký; đóng hộp thoại và nạp lại danh sách |
| 5 | Người dùng | Từ chối ở hộp thoại xác nhận | Không xoá, giữ hộp thoại sửa |

Luồng sửa tham số gửi thông báo.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Mở chức năng với khách sạn đã chọn | Khối Tham số gửi thông báo hiện giá trị của khách sạn; chưa có dòng thì hiện giá trị mặc định (BR-M14-083) |
| 2 | Người dùng | Đổi một hoặc nhiều ô rồi bấm Lưu tham số | Hệ thống kiểm khoảng giá trị của từng ô (BR-M14-083) |
| 3 | Hệ thống | Có ô ngoài khoảng | Hiện lỗi dưới ô sai, giữ nguyên giá trị đang lưu, không ghi |
| 4 | Hệ thống | Hợp lệ (nếu hạ `AddressRetentionDays` thì sau khi người dùng xác nhận số dòng sẽ che) | Ghi hoặc tạo dòng `NotificationHotelSetting` của khách sạn, điền `CreatedDate` và `CreatedUser` khi tạo hoặc `UpdatedDate` và `UpdatedUser` khi sửa; core ghi nhật ký trước và sau; xử lý thông báo sau thời điểm lưu dùng giá trị mới |

#### Hậu điều kiện
Sau thêm hoặc sửa thành công: cấu hình có trong danh sách; `ApiSecret` đúng giá trị nguyên văn của ô (trống nếu để trống); thông báo Email hoặc SMS của khách sạn gửi qua cấu hình hoạt động của kênh đó. Sau xoá thành công: cấu hình không còn; nhật ký gửi cũ giữ nguyên. Core có nhật ký giá trị trước và sau của mọi cột, kể cả `ApiSecret`. Sau lưu tham số gửi thông báo: khách sạn có đúng một dòng `NotificationHotelSetting` với giá trị mới.

#### Nghiệm thu
AC-M14-002, AC-M14-003, AC-M14-004, AC-M14-005, AC-M14-043, AC-M14-044, AC-M14-045, AC-M14-046, AC-M14-047, AC-M14-048, AC-M14-049, AC-M14-050, AC-M14-087, AC-M14-100, AC-M14-131, AC-M14-132, AC-M14-133, AC-M14-144, AC-M14-149, AC-M14-154, AC-M14-158, AC-M14-167.

#### Nguồn
`M19_ThongBaoTuDong.md` mục 2, 4, 5; DB Phần B.8 (`NotificationProviderConfig`), Phần D; `M12_PhapLyTuanThu.md` mục 2 điểm 1 (nhà cung cấp là một dòng cấu hình, không chặn thiết kế); `M16_OnboardingHotelMoi.md` mục 3 bước 15; CF-03; EP-03; CF-13; CF-22; CF-26; hợp đồng 0.4.40 (D89): mục 2.3 (`NotificationHotelSetting`), CF-22, CF-26, INV-05, CO-3; hợp đồng 0.4.42 (D90): CO-3 (nhật ký ghi như mọi sửa cấu hình), INV-33 đã bỏ; hợp đồng 0.4.43 (D91): CF-22 điều kiện chéo giữa `ScanIntervalMinutes` và `LeadOffset` của quy tắc Chung.

