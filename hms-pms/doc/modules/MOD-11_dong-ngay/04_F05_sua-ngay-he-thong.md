---
part_of: MOD-11
file: 04_F05_sua-ngay-he-thong.md
kind: function
function: M11-F05
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F05.md]
---
### M11-F05 Sửa ngày hệ thống

#### Mục đích
Đặt ngày hệ thống của khách sạn về ngày N khi các ngày bị ảnh hưởng chưa có dữ liệu nghiệp vụ, để sửa ngày bắt đầu nhập sai của khách sạn mới hoặc đưa ngày hệ thống về đúng ngày vận hành. Ghi một dòng nhật ký loại SetDate kèm ngày cũ, ngày mới và lý do.

#### Tác nhân và tiền điều kiện
Quản trị viên, Quản lý. Phạm vi `per_hotel`: khách sạn đã chọn, chọn rồi không đổi. Tiền điều kiện: người dùng đã đăng nhập qua core; khách sạn đã chọn có dòng `TimeSystem`; người dùng đang xem đúng ngày hệ thống hiện tại của khách sạn đó. Vai trò nào được dùng mã hành động sửa ngày do core cấu hình sau, giai đoạn 1 luồng phẳng (D12).

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M11-F05-VIEW | Màn hình Sửa ngày hệ thống: ô Ngày hệ thống hiện tại; ô Ngày đồng hồ (UTC+7); ô Ngày đóng gần nhất; ô Khoảng ngày chọn được; ô Ngày mới N; ô Tổng số vướng; bảng Vướng (Mã vướng, Thông điệp, Module, Nhóm, Số vướng) có phân trang; liên kết Xem đầy đủ của từng module; nút Kiểm tra lại | Xem điều kiện sửa ngày ở chế độ xem trước (GATE-06 với `FromDate` tính theo ngày N đang chọn); kết quả chạy khi chọn N hợp lệ và khi bấm Kiểm tra lại | Luôn hiện, chỉ đọc; không giữ khoá, không ghi, không phát sự kiện (BR-M11-074). Ô Ngày mới N luôn nhập được; bảng Vướng trống cho tới khi N hợp lệ |
| M11-F05-SET_DATE | Nút Sửa ngày hệ thống; hộp thoại xác nhận gồm ô Lý do và nút Xác nhận sửa ngày | Đặt ngày hệ thống về N và ghi một dòng SetDate | Nút Sửa ngày hệ thống khoá khi ô N trống hoặc vi phạm BR-M11-065, BR-M11-066 hoặc BR-M11-067, khi bảng Vướng còn vướng, khi khách sạn chưa có `TimeSystem`, hoặc khi đang xử lý. Nút Xác nhận sửa ngày khoá khi ô Lý do trống hoặc khi đang xử lý. Chức năng không có cảnh báo lùi quá 31 ngày (BR-M11-103). |
| - | Nút Hủy trong hộp thoại xác nhận | Đóng hộp thoại, không đổi gì | Luôn hiện trong hộp thoại |

#### Trường dữ liệu

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `NewDate` | date | có | ngày mới N: khác `Date` hiện tại; không lớn hơn `ClockDate` cộng một ngày; lớn hơn `LastCloseDate` khi khách sạn đã có dòng Close; không có cảnh báo lùi quá 31 ngày (BR-M11-103) | trống | BR-M11-065, BR-M11-066, BR-M11-067, BR-M11-103 |
| `ExpectedDate` | date | có | bằng `Date` mà màn hình đã hiện | ngày hệ thống lúc mở màn hình | BR-M11-070 |
| `ExpectedLogId` | int | không | bằng `Id` của dòng `NightAuditLog` mới nhất mà màn hình đã hiện; trống khi khách sạn chưa có dòng nào | `Id` dòng mới nhất lúc mở màn hình | BR-M11-070 |
| `RequestId` | chuỗi định danh | có | duy nhất theo (`HotelId`, `RequestId`) | giao diện sinh khi mở hộp thoại xác nhận, giữ nguyên khi bấm lại hoặc tải lại màn hình để làm tiếp cùng ý định, sinh mới sau Thành công, `ERR-STATE` hoặc khi bắt đầu thao tác khác (DC-08 của hợp đồng 0.4.45) | BR-M11-070 |
| `Note` | nvarchar | có | từ 1 đến 500 ký tự sau khi bỏ khoảng trắng đầu và cuối; là lý do sửa ngày | trống | BR-M11-069 |
| `ClockDate` | date, tính ra, không lưu | không | ngày đồng hồ giờ Việt Nam UTC+7 | ngày hiện tại | BR-M11-006, BR-M11-066 |
| `LastCloseDate` | date, tính ra, không lưu | không | `Date` của dòng Close mới nhất; trống khi chưa có dòng Close | - | BR-M11-067 |
| `FromDate` | date, tính ra, không lưu | không | nhỏ hơn của `NewDate` và `Date` hiện tại; truyền cho GATE-06 cùng ngày mới `NewDate` trong ngữ cảnh của cổng | - | BR-M11-063, BR-M11-068 |
| `ObstacleTotal` | int, tính ra, hiển thị | không | tổng số vướng của mọi kiểm tra, kể cả vướng nằm ngoài các dòng chi tiết | 0 | BR-M11-057, BR-M11-068 |
| `ObstacleCode` | chuỗi, hiển thị | có | mã do module đăng ký kiểm tra đặt; mã do MOD-11 đặt: `KIEM_TRA_LOI`, `QUA_THOI_GIAN` | - | BR-M11-058, BR-M11-068 |
| `ObstacleMessage` | nvarchar, hiển thị | có | thông điệp do module đăng ký kiểm tra đặt | - | BR-M11-068 |
| `ObstacleModule` | mã module, hiển thị | có | MOD-11 (kiểm sẵn: `KIEM_TRA_LOI`, `QUA_THOI_GIAN`), MOD-06, MOD-07, MOD-08, MOD-09, MOD-10, MOD-12, hoặc module đăng ký thêm sau (EP-12) | - | BR-M11-068 |
| `ObstacleGroup` | chuỗi, hiển thị | không | mã đơn hoặc tên tầng do module đăng ký kiểm tra đặt; trống với vướng không thuộc đơn hay tầng | - | BR-M11-057 |
| `ObstacleCount` | int, hiển thị | có | số vướng của dòng chi tiết, từ 1 trở lên | 1 | BR-M11-057 |
| `ObstacleFullLink` | đường dẫn, hiển thị | không | đường dẫn xem đầy đủ có phân trang do module đăng ký kiểm tra cung cấp; chỉ có khi tổng số vướng của kiểm tra lớn hơn số dòng chi tiết đã trả | - | BR-M11-057 |
| `NightAuditLog.Id` | int, tự tăng | có | - | tự sinh | BR-M11-005, BR-M11-071 |
| `NightAuditLog.HotelId` | int | có | tham chiếu `Hotel.Id` | khách sạn đang chọn | BR-M11-001 |
| `NightAuditLog.Date` | datetime2 | có | ngày mới N, giờ 00:00:00 | `NewDate` | BR-M11-071 |
| `NightAuditLog.Action` | tinyint | có | 0=Close, 1=Reopen, 2=SetDate; Sửa ngày hệ thống ghi 2 (mục 2.3 hợp đồng) | 2 | BR-M11-071 |
| `NightAuditLog.UserId` | int, mã người dùng của core | có | - | người bấm Xác nhận sửa ngày | BR-M11-008, BR-M11-071 |
| `NightAuditLog.CreatedDate` | datetime2 | có | giờ Việt Nam UTC+7 | thời điểm ghi | BR-M11-006, BR-M11-071 |
| `NightAuditLog.Note` | nvarchar(500) | có với dòng SetDate | tối đa 500 ký tự | lý do của người dùng | BR-M11-069, BR-M11-071 |
| `NightAuditLog.PreviousDate` | date | có với dòng SetDate | ngày hệ thống trước khi sửa | `Date` của `TimeSystem` trước khi sửa | BR-M11-071 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M11-001, BR-M11-002, BR-M11-003, BR-M11-004, BR-M11-005, BR-M11-006, BR-M11-007, BR-M11-008, BR-M11-009.

Quy tắc của chức năng khác cùng áp dụng: BR-M11-057 (hiện vướng), BR-M11-058 (kiểm tra dạng tập và thời hạn CF-12), BR-M11-063 (tham số `FromDate` của GATE-06).

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M11-065 | PHẢI | Ngày mới N PHẢI khác ngày hệ thống hiện tại của khách sạn. Vi phạm thì chặn, không ghi gì, hiện "Ngày mới phải khác ngày hệ thống hiện tại [ngày D]." | XF-31 bước 1; 0.4.0 |
| BR-M11-066 | PHẢI | N PHẢI không lớn hơn ngày đồng hồ UTC+7 cộng một ngày; MOD-11 đọc ngày đồng hồ lúc kiểm. Vi phạm thì chặn, không ghi gì, hiện "Ngày mới [ngày N] lớn hơn ngày hiện tại cộng một ngày [ngày C cộng một]." | XF-31 bước 1; DC-01; 0.4.0 |
| BR-M11-067 | PHẢI | Khi khách sạn đã có dòng `NightAuditLog` loại Close, N PHẢI lớn hơn `Date` của dòng Close mới nhất (dòng Close có `Id` lớn nhất, kể cả khi sau đó đã có dòng Reopen hoặc SetDate); chưa có dòng Close thì không áp dụng. Vi phạm thì chặn, không ghi gì, hiện "Ngày mới [ngày N] phải lớn hơn ngày đã đóng gần nhất [ngày L]." Chức năng này KHÔNG lùi ngày hệ thống qua ngày đã đóng: muốn lùi thì dùng Mở lại ngày từng ngày (M11-F03); việc đóng nhầm hai ngày được ngăn từ đầu bằng kiểm sẵn của GATE-05 (BR-M11-056). | XF-31 bước 1; 0.4.0; 0.4.1; M2-04; OQ-M11-013 (đã đóng, hợp đồng 0.4.1) |
| BR-M11-068 | PHẢI | Sau khi N qua BR-M11-065, BR-M11-066 và BR-M11-067, Sửa ngày hệ thống chạy GATE-06 theo LF-M11-01 với `FromDate` bằng nhỏ hơn của N và ngày hệ thống hiện tại (BR-M11-063). Mỗi module đăng ký kiểm: MOD-08 chưa có giao dịch hiệu lực mang ngày từ `FromDate` (giao dịch ở trang 100, đã huỷ theo INV-25, không tính; D45); MOD-06 chưa đổi trạng thái phòng-đơn ở ngày từ `FromDate` (Đổi phòng không tính, BR-M11-040, D91) và, riêng khi N lớn hơn ngày hệ thống hiện tại, không còn phòng-đơn Checkin (không nhảy qua đêm của phòng đang ở); MOD-10 chưa có ca mở hoặc đóng từ `FromDate`; MOD-12 chưa có biến động kho từ `FromDate` (mã vướng `KHO_CO_BIEN_DONG_NGAY_MOI`); MOD-09 chưa có hoá đơn Signed hoặc Issued ký từ 00:00 của `FromDate` (hoá đơn nháp không chặn); MOD-07 chưa có hồ sơ khai báo lưu trú mang ngày đến từ `FromDate` (ngày của hồ sơ là ngày đồng hồ UTC+7 của `ActualCheckInTime`; hồ sơ có cờ lỗi thời `IsObsolete` true không tính), mã vướng `KHAI_BAO_CO_DU_LIEU`. MOD-13 không đăng ký kiểm này (BR-M11-063). Có vướng thì chặn cứng, không ghi gì, hiện tổng số vướng cùng các dòng chi tiết theo BR-M11-057. Thông điệp: "Không thể sửa ngày hệ thống từ [ngày D] sang [ngày N]: còn [số vướng] vướng." | XF-31 bước 1 và bước 2; GATE-06; SM-03; 0.4.0; 0.4.1; OQ-M11-015 (đã đóng, hợp đồng 0.4.1) |
| BR-M11-069 | PHẢI | Sửa ngày hệ thống bắt buộc có lý do: `Note` sau khi bỏ khoảng trắng đầu và cuối phải còn từ 1 đến 500 ký tự. Thiếu lý do thì không gửi lệnh và hiện "Vui lòng nhập lý do sửa ngày hệ thống." | XF-31 bước 1; mục 12 hợp đồng; 0.4.0 |
| BR-M11-070 | PHẢI | Lệnh Sửa ngày hệ thống mang `NewDate`, `ExpectedDate` (ngày hệ thống người dùng thấy), `ExpectedLogId` (`Id` dòng `NightAuditLog` mới nhất người dùng thấy, trống nếu chưa có dòng) và `RequestId` do giao diện sinh khi mở hộp thoại xác nhận (giữ nguyên khi bấm lại cùng hộp thoại, sinh mới sau `ERR-STATE` hoặc khi mở lại hộp thoại). Thứ tự kiểm trong TX-18 (DC-08, D91): tra (`HotelId`, `RequestId`) TRƯỚC mọi so sánh Expected và trước khi lấy khoá độc quyền: đã có kết quả đã lưu thì trả đúng kết quả đó (`ERR-DUP`), không ghi thêm gì; chưa có thì lấy khoá độc quyền `TimeSystem` của khách sạn, rồi `Date` hiện tại khác `ExpectedDate` thì `ERR-DAY`, dòng mới nhất có `Id` khác `ExpectedLogId` thì `ERR-STATE`, cả hai không ghi gì. Chỉ kết quả Thành công và `ERR-STATE` được lưu theo `RequestId`. Sau các so sánh, MOD-11 kiểm lại BR-M11-065, BR-M11-066, BR-M11-067 và GATE-06 dưới khoá. Giao dịch đang giữ khoá chia sẻ `TimeSystem` (TX-01, TX-02, TX-03, TX-04, TX-05, TX-06, TX-07, TX-13, TX-14, TX-15, TX-19, TX-21, TX-28) thì Sửa ngày hệ thống chờ tối đa CF-31 giây, hết hạn thì `ERR-BUSY` "Hệ thống đang bận, thử lại sau ít phút" và rút khỏi hàng đợi (BR-M11-016, BR-M11-101); giao dịch đến sau chờ ngày mới, hoặc nhận `ERR-DAY` nếu lệnh mang ngày cũ. TX-21 (Huỷ và ghi lại giao dịch) và TX-28 (Chuyển kho của MOD-12, hợp đồng 0.4.46) thuộc danh sách; giao dịch ghi chờ khoá quá hạn nhận `ERR-BUSY` (BR-M11-101). | XF-31 bước 1 và bước 3; TX-18; mục 7 hợp đồng; DC-08; 0.4.0; 0.4.1; OQ-M11-011 (đã đóng, hợp đồng 0.4.1); D91 |
| BR-M11-071 | PHẢI | Khi không còn vướng, trong cùng một giao dịch TX-18, MOD-11: đặt `TimeSystem.Date` bằng N; ghi một dòng `NightAuditLog` (`Action` 2 là SetDate, `Date` là N, `UserId`, `CreatedDate`, `Note` là lý do, `PreviousDate` là ngày hệ thống trước khi sửa; cột và giá trị `Action` 2 theo mục 2.3 hợp đồng); ghi `AuditLog` của core (hành động Sửa ngày hệ thống, ngày trước và sau, lý do) trong cùng giao dịch TX-18. MOD-11 KHÔNG ghi `NightAuditAvailability` và KHÔNG phát sự kiện: module khác đọc ngày mới qua VW-01. | XF-31 bước 3; CR-02; SM-03; mục 2.3 hợp đồng; 0.4.0; 0.4.1; OQ-M11-010 (đã đóng, hợp đồng 0.4.1) |
| BR-M11-103 | KHÔNG ĐƯỢC | Sửa ngày hệ thống KHÔNG ĐƯỢC có cảnh báo lùi quá 31 ngày và KHÔNG ĐƯỢC có cờ xác nhận ở lệnh gọi thẳng API (hợp đồng 0.4.43, XF-31 bước 1, D91): GATE-06 đã chặn cứng khi còn dữ liệu nghiệp vụ từ `FromDate`, nên nhập lùi xa không làm sai dữ liệu. Cảnh báo xác nhận khi lùi quá 31 ngày chỉ có ở form tạo khách sạn của MOD-02 (XF-01 bước 2, BR-M11-055). Khách sạn đã có dòng Close thì N phải lớn hơn ngày Close mới nhất (BR-M11-067). | XF-31 bước 1; XF-01 bước 2; D89; D91 |
| BR-M11-072 | PHẢI | Sửa ngày hệ thống là hành động nhạy cảm: có mã hành động riêng `M11-F05-SET_DATE`, bắt buộc lý do, nhật ký của core ghi ngày hệ thống trước và sau. `M11-F05-SET_DATE` và `M11-F05-VIEW` là mã hành động mới của bản 0.4.0 (CR-04), khai `default: deny` (CR-13); vai trò được dùng do core cấu hình sau, giai đoạn 1 luồng phẳng (D12). | Mục 12 hợp đồng; CR-04; CR-13; D12; 0.4.0 |
| BR-M11-073 | PHẢI | Lỗi ở bất kỳ bước ghi nào của TX-18: không đổi `TimeSystem`, không ghi `NightAuditLog` và không ghi `AuditLog` (lỗi ghi `AuditLog` cũng là lỗi của TX-18: rollback toàn bộ). EV-23 KHÔNG phát cho Sửa ngày hệ thống (EV-23 chỉ dành cho Đóng ngày lỗi); EV-10 và EV-11 KHÔNG phát. Người dùng thấy "Sửa ngày hệ thống không thành công, chưa đổi gì. Thử lại hoặc báo quản lý." | TX-18; EV-23; 0.4.0 |
| BR-M11-074 | PHẢI | Màn hình Sửa ngày hệ thống chạy GATE-06 ở chế độ xem trước khi chọn N hợp lệ và khi bấm Kiểm tra lại, với `FromDate` tính theo N đang chọn. Xem trước chỉ đọc: không giữ khoá độc quyền, không ghi gì, không phát sự kiện. Kết quả xem trước chỉ để tham khảo; TX-18 kiểm lại từ đầu. | XF-31 bước 2; BR-M11-030 (cùng cách làm của Đóng ngày); 0.4.0 |

#### Luồng
Áp dụng LF-M11-01 ở bước 12 của luồng dưới đây. Luồng sửa ngày hệ thống:

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Mở chức năng Sửa ngày hệ thống với khách sạn đã chọn | Hệ thống hiện ngày hệ thống D, ngày đồng hồ C, ngày đóng gần nhất L (trống nếu chưa có dòng Close) và khoảng ngày chọn được: lớn hơn L và không lớn hơn C cộng một ngày |
| 2 | Người dùng | Chọn ngày mới N | Hệ thống kiểm N: N bằng D thì "Ngày mới phải khác ngày hệ thống hiện tại [ngày D]."; N lớn hơn C cộng một ngày thì "Ngày mới [ngày N] lớn hơn ngày hiện tại cộng một ngày [ngày C cộng một]."; N không lớn hơn L thì "Ngày mới [ngày N] phải lớn hơn ngày đã đóng gần nhất [ngày L]."; có vi phạm thì nút Sửa ngày hệ thống khoá (BR-M11-065, BR-M11-066, BR-M11-067); kiểm N lớn hơn D mà còn phòng-đơn Checkin do MOD-06 trả ở bước 3 (BR-M11-068) |
| 3 | Hệ thống | N hợp lệ: chạy GATE-06 ở chế độ xem trước với `FromDate` bằng nhỏ hơn của N và D, kèm ngày mới N trong ngữ cảnh của cổng | Có vướng: bảng Vướng liệt kê tổng số vướng cùng các dòng chi tiết, nút Sửa ngày hệ thống khoá, hiện "Không thể sửa ngày hệ thống từ [ngày D] sang [ngày N]: còn [số vướng] vướng." (BR-M11-068, BR-M11-074) |
| 4 | Người dùng | Xử lý vướng ở module liên quan rồi bấm Kiểm tra lại | Chạy lại xem trước; bảng Vướng cập nhật |
| 5 | Người dùng | Bấm Sửa ngày hệ thống khi không còn vướng | Hộp thoại xác nhận: "Sửa ngày hệ thống từ [ngày D] sang [ngày N]? Mọi form đang mở ở ngày cũ sẽ phải tải lại." kèm ô Lý do bắt buộc |
| 6 | Người dùng | Bấm Hủy | Đóng hộp thoại, không đổi gì |
| 7 | Người dùng | Bấm Xác nhận sửa ngày khi ô Lý do trống | Hiện "Vui lòng nhập lý do sửa ngày hệ thống."; không gửi lệnh (BR-M11-069) |
| 8 | Người dùng | Bấm Xác nhận sửa ngày khi lý do hợp lệ | Giao diện dùng `RequestId` sinh khi mở hộp thoại (BR-M11-070), gửi lệnh mang `NewDate`, `ExpectedDate`, `ExpectedLogId`, `Note` (BR-M11-070) |
| 9 | MOD-11 | Tra (`HotelId`, `RequestId`) trước mọi so sánh: đã có kết quả đã lưu thì trả đúng kết quả đó và dừng (BR-M11-070); chưa có thì mở TX-18; lấy khoá độc quyền dòng `TimeSystem` của khách sạn (XF-31 bước 3) | Chờ các giao dịch đang giữ khoá chia sẻ; lô đang chạy chờ xong dòng hiện tại; giao dịch mới chờ khoá; chờ khoá độc quyền quá CF-31 giây thì `ERR-BUSY`, rút khỏi hàng đợi, không ghi gì (BR-M11-101) |
| 10 | MOD-11 | So `ExpectedDate` với `Date` hiện tại, rồi `ExpectedLogId` với `Id` dòng nhật ký mới nhất | Ngày khác: `ERR-DAY` "Ngày hệ thống đã đổi từ [ngày cũ] sang [ngày mới]. Tải lại màn hình rồi làm lại."; dòng khác: `ERR-STATE` "Dữ liệu đã đổi so với lúc bạn mở màn hình. Tải lại màn hình rồi làm lại."; nhả khoá, không ghi gì (BR-M11-070) |
| 11 | MOD-11 | Kiểm lại điều kiện của N dưới khoá | Vi phạm: chặn, nêu điều kiện bằng thông điệp ở bước 2, nhả khoá, không ghi gì |
| 12 | MOD-11 | Chạy GATE-06 theo LF-M11-01 với `FromDate` bằng nhỏ hơn của N và D, kèm ngày mới N: MOD-08 kiểm giao dịch, MOD-06 kiểm đổi trạng thái phòng-đơn và (khi N lớn hơn D) kiểm còn phòng-đơn Checkin, MOD-10 kiểm ca, MOD-12 kiểm biến động kho, MOD-09 kiểm hoá đơn ký, MOD-07 kiểm hồ sơ khai báo (XF-31 bước 1 và bước 2) | Có vướng: chặn cứng, nhả khoá, không ghi gì, hiện tổng số vướng và danh sách mã vướng (BR-M11-068, BR-M11-057) |
| 13 | MOD-11 | Không còn vướng: đặt `TimeSystem.Date` bằng N; ghi một dòng `NightAuditLog` loại SetDate kèm ngày cũ, ngày mới, lý do; ghi `AuditLog` của core; commit; nhả khoá (XF-31 bước 3) | Ngày hệ thống là N; không có sự kiện (BR-M11-071) |
| 14 | MOD-11 | Lỗi ở bước 13 (kể cả lỗi ghi `AuditLog`) | Không đổi gì; không phát EV-23; hiện "Sửa ngày hệ thống không thành công, chưa đổi gì. Thử lại hoặc báo quản lý." (BR-M11-073) |
| 15 | Hệ thống | Sau commit | Hiện "Đã sửa ngày hệ thống từ [ngày D] sang [ngày N]. Ngày hệ thống hiện tại là [ngày N]."; cập nhật ô Ngày hệ thống; chức năng Nhật ký đóng ngày có dòng mới; nút Mở lại ngày khoá vì dòng mới nhất là SetDate (BR-M11-033); form của module khác đang mở ở ngày cũ nhận `ERR-DAY` khi lưu |

#### Hậu điều kiện
Sau Sửa ngày hệ thống thành công: `TimeSystem.Date` bằng N; có thêm một dòng `NightAuditLog` với `Action` 2 (SetDate), `Date` là N, `PreviousDate` là ngày cũ và `Note` là lý do; dòng nhật ký mới nhất là SetDate nên Mở lại ngày khoá cho tới khi có một Đóng ngày thành công; không có sự kiện nào trong `EventOutbox`; module khác đọc ngày mới qua VW-01; core có nhật ký kèm lý do, ngày hệ thống trước và sau. Sau khi bị chặn hoặc lỗi: không dữ liệu nào đổi. Sau xem trước: không dữ liệu nào đổi.

#### Nghiệm thu
AC-M11-001, AC-M11-002, AC-M11-003, AC-M11-004, AC-M11-005, AC-M11-006, AC-M11-007, AC-M11-008, AC-M11-009, AC-M11-010, AC-M11-089, AC-M11-090, AC-M11-091, AC-M11-092, AC-M11-093, AC-M11-094, AC-M11-095, AC-M11-096, AC-M11-097, AC-M11-098, AC-M11-099, AC-M11-100, AC-M11-101, AC-M11-102, AC-M11-105, AC-M11-163, AC-M11-193.

#### Nguồn
XF-31; SM-03; TX-18; GATE-06 (tham số `FromDate`); mục 12 hợp đồng; CR-02; CR-04; CR-13; D34; hợp đồng 0.4.1: XF-31 bước 1 (`ExpectedLogId`, không lùi qua ngày đã đóng, không nhảy qua đêm của phòng đang ở), VW-14, mục 2.3 (`PreviousDate`, `Action` 2); OQ-M11-003 (đã đóng bằng chức năng này); OQ-M11-010, OQ-M11-011, OQ-M11-013, OQ-M11-015 (đã đóng, hợp đồng 0.4.1); phát hiện review M2-04, S4-11, S2-32. SRS cũ không có chức năng sửa ngày hệ thống: mọi nút, thông điệp và hộp thoại ở khối Hành động và Luồng là đề xuất của SRS mới theo hợp đồng 0.4.0.

