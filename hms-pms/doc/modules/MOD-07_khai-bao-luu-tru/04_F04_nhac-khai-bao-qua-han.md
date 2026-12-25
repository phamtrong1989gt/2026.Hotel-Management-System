---
part_of: MOD-07
file: 04_F04_nhac-khai-bao-qua-han.md
kind: function
function: M07-F04
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F04.md]
---
### M07-F04 Nhắc khai báo quá hạn

#### Mục đích
Nhắc lễ tân những khách chưa khai báo đã quá hạn theo cấu hình hạn của khách sạn (CF-04), phân biệt khách Việt Nam, khách nước ngoài và phòng đã Check-in mà chưa có khách (hạn chặt nhất), và cho thấy khách còn hạn để xử lý trước. Nhắc là hiển thị trong ứng dụng, cộng hai cảnh báo khi đóng ngày (GATE-05): còn hồ sơ quá hạn (NA-05) và còn phòng đang ở chưa có hồ sơ khai báo nào (NA-31); không gửi thông báo ra ngoài. Danh sách phòng đang ở chưa có hồ sơ cũng nằm ở chức năng này để lễ tân xem trước khi đóng ngày.

#### Tác nhân và tiền điều kiện
Lễ tân (xem). Hệ thống (trả kết quả kiểm GATE-05 khi đóng ngày, BR-M07-064, BR-M07-070, BR-M07-071). Phạm vi `per_hotel`: khách sạn đã chọn, chọn rồi không đổi. Tiền điều kiện: người dùng đã đăng nhập qua core; hồ sơ đã được lập ở M07-F01.

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M07-F04-VIEW | Bộ lọc Tình trạng hạn (Quá hạn, Còn hạn, Chưa xác định hạn, Tất cả chưa khai báo), Loại khách (Việt Nam, Nước ngoài, Chưa có khách, Tất cả), Từ ngày đến, Đến ngày đến; ô tìm nhanh; thẻ đếm (quá hạn khách Việt Nam, quá hạn khách nước ngoài, quá hạn chưa có khách, chưa xác định hạn); phân trang; tiêu đề cột; cột: Họ tên, Loại khách, Số giấy tờ, Ngày giờ đến, Số phòng, Trạng thái, Hạn, Thời gian quá hạn hoặc còn lại | Xem danh sách nhắc: hồ sơ chưa ở Đã khai báo của khách sạn, kèm hạn và thời gian quá hạn (hồ sơ có `ErasureRequestedAt` luôn là Đã khai báo nên không có ở đây, BR-M07-099); dòng thiếu khách hiện "Chưa có khách" kèm giờ Check-in thực | Luôn hiện, chỉ đọc |
| - | Thẻ Phòng đang ở chưa có hồ sơ: bộ lọc Từ ngày đến, Đến ngày đến; phân trang; tiêu đề cột; cột: Mã đặt phòng, Số phòng, Giờ Check-in thực | Xem phòng-đơn đang Checkin của khách sạn chưa có hồ sơ khai báo nào còn hiệu lực, cùng tập với kiểm NA-31 của cổng đóng ngày (BR-M07-070); hiện tổng số; là đường xem đầy đủ khi kiểm có hơn 200 dòng | Luôn hiện, chỉ đọc |
| - | Nút Mở Làm mới dữ liệu (trên thẻ Phòng đang ở chưa có hồ sơ) | Chuyển sang M07-F01 với khoảng ngày đến từ ngày của giờ Check-in thực sớm nhất đến ngày hệ thống, để lễ tân bấm Làm mới dữ liệu tạo hồ sơ còn thiếu (BR-M07-020, BR-M07-070) | Chỉ hiện trên thẻ này |
| - | Nút Mở danh sách khách | Chuyển sang M07-F01 | Luôn hiện |
| - | Nút Mở xuất file | Chuyển sang M07-F02 để xuất các hồ sơ đủ điều kiện | Luôn hiện |

#### Trường dữ liệu

Cột của `StayDeclaration` và `StayDeclarationSetting` mà chức năng đọc (định nghĩa đầy đủ ở M07-F01 và M07-F05), cột tính ra và bộ lọc.

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `Status` | tinyint | có | chỉ hiện hồ sơ khác Đã khai báo (3) | theo hồ sơ | BR-M07-042 |
| `GuestKind` | tinyint, tính ra, không lưu | không | 0 Việt Nam, 1 Nước ngoài; trống khi chưa có khách (dòng thiếu khách) hoặc quốc tịch không tra được | tính từ `Nationality.IsDomestic` (BR-M07-015) | BR-M07-015, BR-M07-041 |
| `DeadlineBasisAt` | datetime2 | không | mốc tính hạn | theo hồ sơ | BR-M07-041 |
| `Deadline` | datetime2, tính ra, không lưu | không | hạn theo BR-M07-041; trống khi chưa xác định | - | BR-M07-041, BR-M07-043 |
| `OverdueMinutes` | int, tính ra, không lưu | không | số phút từ hạn đến giờ nghiệp vụ hiện tại (BR-M07-003); dương là đã quá hạn, âm là còn hạn | - | BR-M07-042, BR-M07-045 |
| `OverdueVnCount` | int, tính ra, không lưu | không | số hồ sơ quá hạn của khách Việt Nam trong khách sạn | - | BR-M07-044 |
| `OverdueForeignCount` | int, tính ra, không lưu | không | số hồ sơ quá hạn của khách nước ngoài trong khách sạn | - | BR-M07-044 |
| `OverdueNoGuestCount` | int, tính ra, không lưu | không | số dòng thiếu khách quá hạn trong khách sạn (hạn chặt nhất, BR-M07-041) | - | BR-M07-012, BR-M07-044 |
| `UnknownDeadlineCount` | int, tính ra, không lưu | không | số hồ sơ chưa xác định hạn trong khách sạn | - | BR-M07-043, BR-M07-044 |
| `MissingRecordCount` | int, tính ra, không lưu | không | số phòng-đơn Checkin của khách sạn không có dòng `StayDeclaration` nào với `IsObsolete` false và có `ActualCheckInTime` không muộn hơn giờ truy vấn trừ 15 phút; hiện ở thẻ Phòng đang ở chưa có hồ sơ và là tổng số vướng của kiểm NA-31 | - | BR-M07-070 |
| `ActorUser` | int, mã người dùng của core, tính ra, không lưu | không | người thực hiện của vướng trong kết quả kiểm GATE-05; luôn trống ở NA-05 và NA-31 vì không có bản ghi vi phạm cụ thể; bảng kết quả hiện "Không xác định" | trống | BR-M07-071 |
| `ActedAt` | datetime2, tính ra, không lưu | không | thời điểm ghi bản ghi vi phạm; luôn trống ở NA-05 và NA-31 | trống | BR-M07-071 |
| `FixLink` | nvarchar, tính ra, không lưu | không | màn hình đích kèm mã đối tượng để mở chỗ sửa: NA-05 là M07-F04 lọc Quá hạn, NA-31 là M07-F01 kèm khoảng ngày đến theo BR-M07-070 | trống | BR-M07-064, BR-M07-070, BR-M07-071 |
| `DeadlineStatusFilter` | tinyint, bộ lọc, không lưu | không | 0 Quá hạn, 1 Còn hạn, 2 Chưa xác định hạn, 3 Tất cả chưa khai báo | 0 | BR-M07-044 |
| `GuestKindFilter` | tinyint, bộ lọc, không lưu | không | 0, 1, Chưa có khách hoặc Tất cả | Tất cả | BR-M07-044 |
| `ArrivalDateFrom` | date, bộ lọc, không lưu | không | không sau `ArrivalDateTo` | trống (mọi ngày) | BR-M07-044 |
| `ArrivalDateTo` | date, bộ lọc, không lưu | không | không trước `ArrivalDateFrom` | trống (mọi ngày) | BR-M07-044 |
| `SearchKey` | nvarchar, bộ lọc, không lưu | không | tối đa 100 ký tự; khớp `FullName` hoặc `BookingReference` | trống | BR-M07-044 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M07-001, BR-M07-002, BR-M07-003, BR-M07-004, BR-M07-005, BR-M07-006, BR-M07-007, BR-M07-008, BR-M07-009.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M07-041 | PHẢI | Hạn tính từ mốc `DeadlineBasisAt` (bằng `ArrivedAt`, giờ đến thực, khi hồ sơ tạo; đặt lại bằng thời điểm làm mới khi hồ sơ Đã khai báo quay về Chưa đủ, BR-M07-017, hoặc bằng thời điểm khai báo lại, BR-M07-059) theo cấu hình CF-04 của khách sạn (M07-F05; thiếu hàng cấu hình thì dùng mặc định). Khách Việt Nam (`GuestKind` 0): giờ trong ngày của mốc không muộn hơn `DomesticCutoffTime` (mặc định 23:00) thì hạn là ngày của mốc vào lúc `DomesticCutoffTime`; muộn hơn thì hạn là ngày kế tiếp vào lúc `DomesticNextDayDeadlineTime` (mặc định 08:00). Khách nước ngoài (`GuestKind` 1): hạn là mốc cộng `ForeignDeadlineHours` giờ (mặc định 12). Dòng thiếu khách (`CustomerId` trống, chưa biết loại khách): hạn là hạn sớm hơn trong hai hạn trên tính từ cùng mốc (hạn chặt nhất, tính từ `ActualCheckInTime`; hợp đồng 0.4.1 chốt cách này, bằng 12 giờ khi hạn khách nước ngoài là hạn sớm hơn) cho tới khi phòng-đơn có khách. Hạn của phần khai báo lại tính từ thời điểm thay đổi theo cùng quy tắc. [CẦN XÁC NHẬN: OQ-M07-002] | CF-04; GAP-31; GAP-36; XF-15 bước 1 và 4; SM-07; M3-03; S3-20; S3-21; S3-22; OQ-M07-013 đã đóng; 0.4.0 |
| BR-M07-042 | PHẢI | Hồ sơ quá hạn khi `Status` khác Đã khai báo (3), `IsObsolete` false, `IsPersonalDataCleared` false, hạn xác định, giờ nghiệp vụ hiện tại (BR-M07-003) lớn hơn hạn (ĐỔI 2026-12-23, dev chốt mặc định, Declaration #27; trước đây so với đồng hồ UTC+7) và hồ sơ không thuộc diện không tính quá hạn của BR-M07-095. Dòng thiếu khách của phòng-đơn đã Check-in tính vào quá hạn như mọi hồ sơ khác (thẻ riêng "quá hạn chưa có khách"); khi phòng-đơn có khách thì dòng thiếu khách hết hiệu lực và hạn của khách tính theo BR-M07-041. Quá hạn tính khi truy vấn, không lưu. Hồ sơ Đã khai báo không bao giờ quá hạn. | XF-15 bước 4; DC-01; M3-03; 0.4.0 |
| BR-M07-043 | PHẢI | Hồ sơ chưa xác định được hạn (`GuestKind` trống vì VW-10 không trả quốc tịch của khách, hoặc `DeadlineBasisAt` trống): hiện "Chưa xác định hạn", không tính quá hạn, có tình trạng hạn riêng ở bộ lọc và thẻ đếm riêng để lễ tân bổ sung dữ liệu. Dòng thiếu khách KHÔNG thuộc nhóm này: có hạn chặt nhất và tính vào quá hạn (BR-M07-041, BR-M07-042). | XF-15 bước 1 và 4; M3-03; 0.4.0 |
| BR-M07-044 | PHẢI | Nhắc là hiển thị trong ứng dụng: bộ lọc Tình trạng hạn mặc định là Quá hạn; thẻ đếm quá hạn theo loại khách (Việt Nam, nước ngoài, chưa có khách) cũng hiện ở M07-F01. Theo quyết định của người điều phối, giai đoạn 1 MOD-07 KHÔNG ĐƯỢC gửi nhắc quá hạn qua MOD-14, không gửi email, SMS hay thông báo ra ngoài, và không có tác vụ theo lịch cho việc nhắc; chỉ có danh sách nhắc trên màn hình MOD-07 và cảnh báo trong ứng dụng khi đóng ngày (BR-M07-064), không phải thông báo ra ngoài. | XF-15 bước 4 (kết quả: danh sách nhắc); quyết định của người điều phối (OQ-M07-011 đã đóng) |
| BR-M07-045 | PHẢI | Sắp xếp mặc định theo `Deadline` tăng dần (quá hạn lâu nhất đứng đầu), hồ sơ chưa xác định hạn ở cuối. Cột Thời gian quá hạn hoặc còn lại hiện theo giờ và phút ("Quá hạn 2 giờ 15 phút" hoặc "Còn 3 giờ 40 phút"). | XF-15 bước 4 |
| BR-M07-064 | PHẢI | MOD-07 đăng ký kiểm NA-05 vào GATE-05 (MOD-11 là chủ cổng, XF-13 bước 2): đếm hồ sơ quá hạn của khách sạn theo BR-M07-042 tại giờ nghiệp vụ của ngày đang đóng (BR-M07-003, ĐỔI 2026-12-23, dev chốt mặc định, Declaration #27), kể cả dòng thiếu khách. Đếm lớn hơn 0: trả một vướng mức Cảnh báo (KHÔNG chặn đóng ngày) mã `KHAI_BAO_QUA_HAN` với thông điệp "Còn [N] hồ sơ khai báo lưu trú quá hạn ([a] khách Việt Nam, [b] khách nước ngoài, [c] chưa có khách). Hãy khai báo hoặc xử lý trước khi đóng ngày." kèm tối đa 200 dòng chi tiết nhóm theo đơn (mã đặt phòng, số hồ sơ quá hạn của đơn, hạn sớm nhất; KHÔNG kèm họ tên hay số giấy tờ) và đường dẫn tới M07-F04 lọc Quá hạn để xem đầy đủ có phân trang. Đếm bằng 0: không trả vướng, vẫn trả một dòng kết quả Đạt (BR-M07-071). Kiểm tra viết dạng tập (một truy vấn theo khách sạn), chỉ đọc, trả lời trong CF-12 giây; kiểm tra lỗi hoặc quá hạn do chủ cổng tính là vướng Chặn (mục 3.4 hợp đồng). MOD-07 KHÔNG ĐƯỢC chặn đóng ngày vì hồ sơ quá hạn và KHÔNG gửi nhắc ra ngoài (BR-M07-044). | GATE-05; XF-13 bước 2; XF-15 bước 4; NA-05 (mục 3.5 hợp đồng 0.4.10); S3-26; 0.4.0 |
| BR-M07-070 | PHẢI | MOD-07 đăng ký kiểm NA-31 vào GATE-05 (MOD-11 là chủ cổng, XF-13 bước 2, XF-15 bước 4) để cổng không đóng ngày im lặng khi hồ sơ khai báo chưa được tạo: hồ sơ tạo khi nhận EV-03, nhận không đồng bộ nên có thể chưa tạo. Điều kiện vướng: phòng-đơn của khách sạn đang ở `Status` Checkin (3) đọc qua VW-03, có giờ vào thực `ActualCheckInTime` không muộn hơn giờ nghiệp vụ của ngày đang đóng (BR-M07-003) trừ 15 phút (ĐỔI 2026-12-23, dev chốt mặc định, Declaration #27) (trống thì `CheckInTime` của phòng-đơn, CR-14; phòng-đơn có `ActualCheckInTime` muộn hơn mốc đó, tức vừa Check-in trong 15 phút gần nhất, được bỏ qua để EV-03 kịp được xử lý), và không có dòng `StayDeclaration` nào của phòng-đơn đó có `IsObsolete` false. Dòng thiếu khách, dòng đã dọn dữ liệu cá nhân và dòng đóng băng đều là hồ sơ nên không vướng; phòng-đơn chỉ có dòng `IsObsolete` true vẫn là thiếu hồ sơ (OQ-M07-018 đã đóng theo hợp đồng 0.4.14). Ngưỡng 15 phút là giá trị cố định của hợp đồng 0.4.14, không có tham số cấu hình (OQ-M07-019 đã đóng). Phạm vi: chỉ đối tượng đang mở là phòng-đơn đang Checkin ở thời điểm chạy; phòng-đơn Booked, Checkout, Cancel, NoShow không xét; kiểm KHÔNG ĐƯỢC quét hồ sơ hay phòng-đơn của ngày đã qua nên dữ liệu cũ không bị quét lại (hợp đồng mục 13 xếp NA-31 vào nhóm xét trạng thái hiện tại, không có truy vấn rà dữ liệu cũ). Mức Cảnh báo (KHÔNG chặn đóng ngày, không cần lý do), mã vướng `KHAI_BAO_THIEU_HO_SO`, thông điệp "Còn [N] phòng đang ở chưa có hồ sơ khai báo lưu trú. Hồ sơ có thể chưa được tạo: mở Nhắc khai báo quá hạn, xem thẻ Phòng đang ở chưa có hồ sơ rồi bấm Làm mới dữ liệu và kiểm tra lại." Kiểm trả tổng số vướng N (số phòng-đơn thiếu hồ sơ) cùng tối đa 200 dòng chi tiết nhóm theo đơn (mã đặt phòng, số phòng-đơn thiếu hồ sơ, `ActualCheckInTime` sớm nhất; KHÔNG kèm họ tên hay số giấy tờ); đường dẫn xem đầy đủ có phân trang (DC-14) là thẻ Phòng đang ở chưa có hồ sơ ở M07-F04, cùng tập với kiểm. `FixLink` của mỗi dòng luôn mở được đối tượng vướng: M07-F01 kèm `ArrivalDateTo` bằng ngày hệ thống D và `ArrivalDateFrom` bằng ngày đồng hồ của `ActualCheckInTime` sớm nhất của đơn nhưng không sớm hơn D trừ 30 ngày, để khoảng không quá 31 ngày và nút Làm mới (BR-M07-020) luôn dùng được; phòng-đơn ở dài hơn 31 ngày vẫn được làm mới vì khoảng lưu trú của nó giao khoảng lọc; lễ tân bấm Làm mới dữ liệu để tạo hồ sơ còn thiếu. Kiểm viết dạng tập: một truy vấn theo khách sạn lấy phòng-đơn Checkin từ VW-03 rồi loại phòng-đơn có hồ sơ bằng khoá duy nhất (`HotelId`, `ReservationRoomId`, `CustomerId`), không lặp theo từng phòng-đơn; chỉ đọc và KHÔNG ĐƯỢC tự tạo hồ sơ thiếu vì xem trước đóng ngày chạy không khoá. | XF-13 bước 2; XF-15 bước 4; GATE-05; NA-31 (mục 3.5 hợp đồng 0.4.10); D48; D49; CR-14 |
| BR-M07-071 | PHẢI | Quy tắc chung của hai kiểm NA-05 (BR-M07-064) và NA-31 (BR-M07-070) khi chủ cổng chạy GATE-05. (1) Mỗi kiểm luôn trả đúng một dòng kết quả kể cả khi đạt: khoá (mã kiểm, MOD-07), trạng thái (Đạt khi không có vướng, ngược lại Cảnh báo), tổng số vướng và thời gian chạy tính bằng mili giây; người dùng thấy cả kiểm đạt. (2) Mỗi vướng mang `ActorUser`, `ActedAt` và `FixLink`: cả hai kiểm có `ActorUser` và `ActedAt` trống vì không có bản ghi vi phạm cụ thể (hồ sơ quá hạn do thời gian trôi, hồ sơ thiếu do chưa được tạo), bảng kết quả hiện "Không xác định"; bảng đếm số vướng theo `ActorUser` chỉ có một dòng "Không xác định" bằng tổng số vướng của kiểm; `FixLink` của NA-05 là M07-F04 lọc Quá hạn, của NA-31 theo BR-M07-070; cả hai luôn mở được đối tượng vướng và đều có lối xử lý trong ứng dụng nên không cần nhãn "Cần hỗ trợ kỹ thuật". (3) Giới hạn: mỗi kiểm trả lời trong CF-12 giây, cả lần chạy của chủ cổng tối đa CF-31 giây; kiểm lỗi hoặc chưa trả lời kịp bị chủ cổng ghi vướng Chặn `KIEM_TRA_LOI` hoặc `QUA_THOI_GIAN` (NA-09, NA-10). (4) Cả hai kiểm chỉ đọc, viết dạng tập, không giữ khoá `TimeSystem`, không đổi dữ liệu và không phát sự kiện; kết quả của xem trước chỉ để tham khảo, kết quả trong TX-08 dưới khoá độc quyền của chủ cổng mới có hiệu lực. (5) Mức Cảnh báo, không cần lý do và không chặn đóng ngày. (6) Cột Rà soát dữ liệu (XF-33) của cả hai kiểm là Không: MOD-07 chỉ đăng ký hai kiểm cho `Mode` `Close`, Rà soát dữ liệu không gọi chúng. (7) Thông điệp và dòng chi tiết KHÔNG chứa họ tên hay số giấy tờ (BR-M07-004). | GATE-05; mục 3.4 hợp đồng 0.4.10 (dòng kết quả, trường của vướng, chạy GATE-05); XF-13 bước 2; XF-33; INV-22; D49 |
| BR-M07-095 | PHẢI | Hồ sơ KHÔNG tính quá hạn (BR-M07-042) khi đủ ba điều kiện: khách trong phòng có `NoIdDocument` true (VW-21), `MissingCodes` chỉ có `THIEU_GIAY_TO` (không còn mã thiếu nào khác) và phòng-đơn của hồ sơ có `Status` Checkout (VW-03, đọc lúc truy vấn). Đó là khách tick Không có giấy tờ mà không có ngày sinh hoặc từ ngưỡng tuổi `NoIdAgeThreshold` trở lên (BR-M07-094 điểm 2): khi phòng-đơn còn Checkin vẫn tính quá hạn để nhắc bổ sung giấy tờ; sau Check-out không còn việc để nhắc nên hồ sơ ở lại Chưa đủ nhưng không vào thẻ quá hạn, không vào NA-05 (BR-M07-064) và không vào bộ lọc Quá hạn của mọi nơi dùng định nghĩa quá hạn của BR-M07-042. Hồ sơ vẫn hiện ở thẻ Chưa đủ để lễ tân bổ sung khi cần; `Status`, hạn và `DeadlineBasisAt` không đổi. Chờ pháp chế (PC-2) [CẦN XÁC NHẬN: OQ-M07-007]. | D89; PC-2; CF-47; XF-15 bước 4 |

#### Luồng
Áp dụng LF-M07-03 cho bảng danh sách nhắc. Luồng riêng:

Luồng tính hạn và quá hạn.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Hệ thống | Đọc hồ sơ của khách sạn có `Status` khác Đã khai báo, `IsObsolete` false, `IsPersonalDataCleared` false | Tập hồ sơ cần nhắc |
| 2 | Hệ thống | Đọc `StayDeclarationSetting` của khách sạn; không có hàng thì dùng mặc định CF-04 | Các tham số cấu hình (BR-M07-046) |
| 3 | Hệ thống | Tính `GuestKind` từ cờ `IsDomestic` (BR-M07-015) và `Deadline` từng hồ sơ theo BR-M07-041; dòng thiếu khách dùng hạn chặt nhất | Không đủ `GuestKind` (hồ sơ có khách) hoặc `DeadlineBasisAt`: "Chưa xác định hạn" (BR-M07-043) |
| 4 | Hệ thống | So `Deadline` với giờ nghiệp vụ hiện tại (BR-M07-003) và tính `OverdueMinutes` | Quá hạn hoặc còn hạn (BR-M07-042) |
| 5 | Hệ thống | Tính bốn thẻ đếm và hiện danh sách theo bộ lọc, sắp xếp theo BR-M07-045 | Không ghi dữ liệu nào |

Luồng kiểm GATE-05 khi đóng ngày.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | MOD-11 | Chạy GATE-05 cho đóng ngày (XF-13 bước 2) và gọi song song hai kiểm tra đã đăng ký của MOD-07 (NA-05 và NA-31) với `HotelId`, ngày D và `Mode` `Close` | MOD-07 nhận `HotelId` |
| 2 | MOD-07 | NA-05: tính số hồ sơ quá hạn của khách sạn theo BR-M07-042 bằng một truy vấn theo khách sạn, chia theo loại khách (Việt Nam, nước ngoài, chưa có khách) | Bằng 0: trả danh sách vướng rỗng và dòng kết quả Đạt (BR-M07-071) |
| 3 | MOD-07 | NA-05 lớn hơn 0: trả vướng mức Cảnh báo `KHAI_BAO_QUA_HAN` kèm tổng số, tối đa 200 dòng chi tiết nhóm theo đơn và đường dẫn tới M07-F04 lọc Quá hạn (BR-M07-064) | MOD-11 hiện cảnh báo; người dùng đóng ngày được, KHÔNG bị chặn |
| 4 | MOD-07 | NA-31: đọc VW-03 lấy phòng-đơn của khách sạn đang Checkin có `ActualCheckInTime` không muộn hơn thời điểm chạy trừ 15 phút, loại phòng-đơn có dòng `StayDeclaration` với `IsObsolete` false, bằng một truy vấn theo khách sạn (BR-M07-070) | Bằng 0: trả dòng kết quả Đạt, không có vướng |
| 5 | MOD-07 | NA-31 lớn hơn 0: trả vướng mức Cảnh báo `KHAI_BAO_THIEU_HO_SO` kèm tổng số, tối đa 200 dòng chi tiết nhóm theo đơn, `FixLink` tới M07-F01 và đường dẫn xem đầy đủ tới thẻ Phòng đang ở chưa có hồ sơ của M07-F04 (BR-M07-070) | MOD-11 hiện cảnh báo; người dùng đóng ngày được, KHÔNG bị chặn; kiểm không tạo hồ sơ nào |
| 6 | MOD-07 | Với cả hai kiểm: trả một dòng kết quả (trạng thái, tổng số vướng, mili giây), `ActorUser` và `ActedAt` trống, bảng đếm theo người có một dòng "Không xác định" (BR-M07-071) | MOD-11 gộp vào kết quả của lần chạy; kiểm lỗi hoặc quá CF-12, CF-31 do chủ cổng tính là vướng Chặn |

#### Hậu điều kiện
Chức năng chỉ đọc: không dữ liệu nào đổi, không có sự kiện hay thông báo nào được phát. Hạn và tình trạng quá hạn luôn tính lại theo cấu hình và giờ hiện tại của lần truy vấn. Hai kiểm GATE-05 khi đóng ngày (NA-05, NA-31) cũng chỉ đọc, không tạo hồ sơ, không chặn đóng ngày và luôn trả một dòng kết quả kể cả khi đạt.

#### Nghiệm thu
AC-M07-001, AC-M07-003, AC-M07-143, AC-M07-144, AC-M07-043, AC-M07-044, AC-M07-045, AC-M07-046, AC-M07-047, AC-M07-048, AC-M07-063, AC-M07-064, AC-M07-065, AC-M07-066, AC-M07-078, AC-M07-081, AC-M07-083, AC-M07-084, AC-M07-085, AC-M07-086, AC-M07-087, AC-M07-088, AC-M07-089, AC-M07-090, AC-M07-091, AC-M07-119, AC-M07-131.

#### Nguồn
`M12_PhapLyTuanThu.md` mục 1 điểm 2 (khai báo trong thời hạn quy định); QĐ #3; hợp đồng XF-15 bước 4, CF-04, GAP-31, DC-01; từ 0.4.0: GAP-36, GATE-05, XF-13 bước 2, VW-15 (cột `Deadline`), phiếu dòng M3-03, S3-20, S3-21, S3-22, S3-26; từ 0.4.10 và 0.4.14 (D48, D49): mục 3.4, mục 3.5 (NA-05, NA-31), XF-33, CF-31. SRS cũ không nêu hạn cụ thể; giá trị mặc định lấy từ CF-04 theo thông lệ Luật Cư trú 2020 và Luật Xuất nhập cảnh 2014, chờ pháp chế xác nhận.

