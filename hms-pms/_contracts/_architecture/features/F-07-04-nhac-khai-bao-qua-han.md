---
id: F-07-04
name: Nhắc khai báo quá hạn
module: StayDeclaration
module_no: 7
actor: LE_TAN — Lễ tân
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §2.6 §4, doc/modules/MOD-07_khai-bao-luu-tru/04_F04_nhac-khai-bao-qua-han.md, doc/modules/MOD-07_khai-bao-luu-tru/01_quy-tac-chung.md, doc/modules/MOD-07_khai-bao-luu-tru/05_du-lieu.md, doc/modules/MOD-07_khai-bao-luu-tru/06_tich-hop.md, doc/modules/MOD-07_khai-bao-luu-tru/07_nghiem-thu_F04.md, doc/modules/MOD-07_khai-bao-luu-tru/08_diem-mo.md, A-09, A-10, A-15, A-36, A-55, A-58, A-60, A-63, A-70, Q-05, Q-62, Q-63, BR-M07-001, BR-M07-003, BR-M07-004, BR-M07-006, BR-M07-007, BR-M07-012, BR-M07-015, BR-M07-020, BR-M07-041, BR-M07-042, BR-M07-043, BR-M07-044, BR-M07-045, BR-M07-046, BR-M07-064, BR-M07-070, BR-M07-071, BR-M07-094, BR-M07-095, BR-M07-099, CF-04, CF-12, CF-31, DC-01, DC-14, GATE-05, NA-05, NA-31, XF-13, XF-15, XF-33, D48, D49]
tables:
  - sql-table/StayDeclaration.sql | chi-doc
  - sql-table/StayDeclarationSetting.sql | chi-doc
  - sql-table/ReservationRoom.sql | chi-doc
  - sql-table/ReservationRoomCustomer.sql | chi-doc
  - sql-table/Reservation.sql | chi-doc
  - sql-table/Room.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
enums: [EStayDeclarationStatus, EReservationRoomStatus]
open: [Q-05]
---

# F-07-04 — Nhắc khai báo quá hạn

## Mục tiêu
Nhắc Lễ tân những khách **chưa khai báo đã quá hạn** theo cấu hình hạn của khách sạn (CF-04), phân biệt khách Việt Nam, khách nước ngoài và phòng đã Check-in mà chưa có khách (hạn chặt nhất), đồng thời cho thấy khách còn hạn để xử lý trước. Nhắc là hiển thị trong ứng dụng; chức năng còn là bên đăng ký hai kiểm cảnh báo của cổng đóng ngày (GATE-05): còn hồ sơ quá hạn (NA-05) và còn phòng đang ở chưa có hồ sơ khai báo nào (NA-31). Không gửi thông báo ra ngoài.

Chức năng **không thuộc key nào**: là chức năng đọc, không đổi trạng thái hồ sơ, nằm ở bảng "chức năng không đổi trạng thái" §4 của tệp luồng (`16_NEW_BusinessFlow.md`, A-36): xem thẻ quá hạn theo loại khách. Hai kiểm NA-05, NA-31 cũng chỉ đọc, không là key của luồng 6 và không chặn đóng ngày.

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO và có vai trò Lễ tân; quyền theo `Controller/Action` ở SSO, giai đoạn 1 luồng phẳng nên vai trò quản trị có mọi quyền (A-09, D12). Khách sạn đang mở (A-10), chọn rồi không đổi.
- Hồ sơ đã được lập ở F-07-01 (hồ sơ chỉ có khi phòng-đơn Checkin hoặc Checkout).
- Đọc được cấu hình hạn của khách sạn (`StayDeclarationSetting`); chưa có dòng thì dùng mặc định CF-04 (23:00, 08:00, 12 giờ).
- Hai kiểm đóng ngày chạy khi MOD-11 (chủ cổng GATE-05) gọi kiểm đã đăng ký với `HotelId`, ngày D và `Mode` `Close`; đọc được `GateCheckTimeoutSeconds` (CF-12) và `GateRunTimeoutSeconds` (CF-31) của khách sạn.
- Quốc tịch và nội tệ là bảng `adm.Nationality` của lõi (A-58), không có tệp ở `sql-table/`.
- **Chưa có** `EventInbox` / `EventOutbox` (chờ outbox ở lõi, A-55); chức năng này không phát hay nhận sự kiện nên không bị chặn.

## Luồng chính
**Xem danh sách nhắc** (M07-F04-VIEW; thao tác chỉ xem, không phải key)
1. Người dùng mở màn Nhắc khai báo quá hạn: bộ lọc Tình trạng hạn mặc định "Quá hạn", Loại khách "Tất cả", hai ô ngày để trống (mọi ngày).
2. Máy chủ đọc hồ sơ của khách sạn có `Status` khác Đã khai báo, `IsObsolete` false, `IsPersonalDataCleared` false; đọc `StayDeclarationSetting` (không có thì dùng mặc định); tính `GuestKind` từ cờ nội tệ của quốc tịch và `Deadline` từng hồ sơ; so `Deadline` với giờ hiện tại UTC+7 để ra số phút quá hạn hoặc còn lại; tính bốn thẻ đếm; trả trang theo bộ lọc, sắp `Deadline` tăng dần. Không ghi dữ liệu nào.
3. Người dùng đổi tình trạng hạn, loại khách, khoảng ngày đến, nhập ô tìm ở cột, đổi trang hoặc chiều sắp xếp; hoặc bấm ô thẻ đếm để áp bộ lọc tương ứng.
4. Dòng thiếu khách hiện "Chưa có khách" kèm giờ Check-in thực. Người dùng bấm Mở danh sách khách (F-07-01) hoặc Mở xuất file (F-07-02).

**Xem phòng đang ở chưa có hồ sơ** (thẻ Phòng đang ở chưa có hồ sơ; thao tác chỉ xem)
1. Người dùng chuyển sang thẻ: máy chủ lấy phòng-đơn đang Checkin của khách sạn, có `ActualCheckInTime` (trống thì `CheckInTime`) không muộn hơn giờ truy vấn trừ 15 phút, mà không có dòng `StayDeclaration` nào của phòng-đơn có `IsObsolete` false; hiện tổng số, bộ lọc khoảng ngày, phân trang (mã đặt phòng, số phòng, giờ Check-in thực).
2. Người dùng bấm Mở Làm mới dữ liệu: chuyển sang F-07-01 với khoảng ngày đến từ ngày của giờ Check-in thực sớm nhất đến ngày hệ thống để bấm Làm mới tạo hồ sơ còn thiếu.

**Kiểm NA-05 khi đóng ngày (GATE-05, hệ thống làm, chỉ đọc)**
1. MOD-11 chạy GATE-05 cho đóng ngày và gọi song song hai kiểm của MOD-07 với `HotelId`, ngày D, `Mode` `Close`.
2. NA-05: máy chủ đếm hồ sơ quá hạn của khách sạn tại giờ chạy (kể cả dòng thiếu khách) bằng một truy vấn theo khách sạn, chia theo loại khách. Bằng 0: không vướng, trả một dòng kết quả Đạt. Lớn hơn 0: trả vướng mức Cảnh báo `KHAI_BAO_QUA_HAN` kèm tổng số, tối đa 200 dòng chi tiết nhóm theo đơn và đường dẫn tới màn này lọc Quá hạn.

**Kiểm NA-31 khi đóng ngày (GATE-05, hệ thống làm, chỉ đọc)**
1. NA-31: máy chủ đọc phòng-đơn của khách sạn đang Checkin có `ActualCheckInTime` không muộn hơn thời điểm chạy trừ 15 phút, loại phòng-đơn có dòng `StayDeclaration` với `IsObsolete` false, bằng một truy vấn theo khách sạn. Bằng 0: trả dòng kết quả Đạt. Lớn hơn 0: trả vướng mức Cảnh báo `KHAI_BAO_THIEU_HO_SO` kèm tổng số, tối đa 200 dòng chi tiết nhóm theo đơn, `FixLink` tới F-07-01 và đường dẫn xem đầy đủ tới thẻ Phòng đang ở chưa có hồ sơ; kiểm KHÔNG tạo hồ sơ nào.
2. Với cả hai kiểm: trả một dòng kết quả (trạng thái, tổng số vướng, mili giây), `ActorUser` và `ActedAt` trống; MOD-11 gộp vào kết quả lần chạy, người dùng vẫn đóng ngày được.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-07-04-1 | Chức năng chỉ đọc: không thuộc key nào (nằm ở §4 tệp luồng), không đổi `Status` hay dữ liệu nào của hồ sơ, không ghi bảng nghiệp vụ, không phát sự kiện, không gửi thông báo; hạn và tình trạng quá hạn luôn tính lại theo cấu hình và giờ hiện tại của lần truy vấn. | 16_NEW_BusinessFlow §4, A-36, BR-M07-044 |
| R-07-04-2 | Mọi truy vấn mang `HotelId`; chỉ đọc hồ sơ của khách sạn đang mở, từ chối khách sạn khác kể cả khi gọi thẳng API; hai kiểm đóng ngày nhận `HotelId` từ chủ cổng. | BR-M07-001, A-10, INV-05 |
| R-07-04-3 | Tập hồ sơ cần nhắc: `Status` khác Đã khai báo (3), `IsObsolete` false, `IsPersonalDataCleared` false; hồ sơ có `ErasureRequestedAt` luôn là Đã khai báo nên không có ở đây; hồ sơ Đã khai báo không bao giờ quá hạn. | BR-M07-042, BR-M07-099 |
| R-07-04-4 | Hạn tính từ mốc `DeadlineBasisAt` (bằng `ArrivedAt`, giờ đến thực, khi hồ sơ tạo; đặt lại bằng thời điểm làm mới khi hồ sơ Đã khai báo quay về Chưa đủ, hoặc bằng thời điểm khai báo lại) theo cấu hình CF-04 của khách sạn. Khách Việt Nam (`GuestKind` 0): giờ trong ngày của mốc không muộn hơn `DomesticCutoffTime` (mặc định 23:00) thì hạn là ngày của mốc vào lúc `DomesticCutoffTime`; muộn hơn thì hạn là ngày kế tiếp vào lúc `DomesticNextDayDeadlineTime` (mặc định 08:00). | BR-M07-041, CF-04, GAP-31, OQ-M07-002 |
| R-07-04-5 | Khách nước ngoài (`GuestKind` 1): hạn là mốc cộng `ForeignDeadlineHours` giờ (mặc định 12). Hạn của phần khai báo lại tính từ thời điểm thay đổi hoặc thời điểm khai báo lại theo cùng quy tắc. | BR-M07-041, BR-M07-017, OQ-M07-002 |
| R-07-04-6 | Dòng thiếu khách (`CustomerId` trống, chưa biết loại khách) có hạn là hạn SỚM HƠN trong hai hạn của R-07-04-4 và R-07-04-5 tính từ cùng mốc (tính từ `ActualCheckInTime`) cho tới khi phòng-đơn có khách; phòng đã Check-in mà quên nhập khách KHÔNG ĐƯỢC rơi khỏi nhắc quá hạn; khi phòng-đơn có khách thì dòng thiếu khách hết hiệu lực và hạn của khách tính theo R-07-04-4, R-07-04-5. | BR-M07-041, BR-M07-012, GAP-36 |
| R-07-04-7 | Khách sạn chưa có dòng `StayDeclarationSetting` thì dùng mặc định CF-04 (23:00, 08:00, 12 giờ); đổi ba tham số hạn có hiệu lực ngay cho mọi hồ sơ chưa khai báo vì hạn tính khi truy vấn; thiếu cấu hình không làm hỏng dữ liệu đã ghi. | BR-M07-046, BR-M07-048, BR-M07-041 |
| R-07-04-8 | `GuestKind` (không lưu) tính từ quốc tịch: 0 Việt Nam khi quốc tịch của khách là nội tệ (`IsMainCurrency`, A-15; SRS ghi `IsDomestic`), 1 Nước ngoài, trống khi quốc tịch không tra được hoặc ở dòng thiếu khách; MOD-07 KHÔNG ĐƯỢC so mã quốc tịch với danh sách mã. | BR-M07-015, A-15, 16_NEW_BusinessFlow §6 |
| R-07-04-9 | Hồ sơ quá hạn khi `Status` khác Đã khai báo, `IsObsolete` false, `IsPersonalDataCleared` false, hạn xác định, giờ hiện tại (UTC+7) lớn hơn hạn và hồ sơ không thuộc diện R-07-04-11; quá hạn tính khi truy vấn, không lưu. Dòng thiếu khách của phòng-đơn đã Check-in tính vào quá hạn như mọi hồ sơ khác (thẻ riêng "quá hạn chưa có khách"). | BR-M07-042, DC-01, BR-M07-003 |
| R-07-04-10 | Hồ sơ chưa xác định được hạn (`GuestKind` trống vì quốc tịch không tra được, hoặc `DeadlineBasisAt` trống) hiện "Chưa xác định hạn", KHÔNG tính quá hạn, có tình trạng hạn riêng ở bộ lọc và thẻ đếm riêng để Lễ tân bổ sung dữ liệu; dòng thiếu khách KHÔNG thuộc nhóm này (có hạn chặt nhất và tính vào quá hạn). | BR-M07-043 |
| R-07-04-11 | Hồ sơ KHÔNG tính quá hạn khi đủ ba điều kiện: khách trong phòng có `NoIdDocument` true, `MissingCodes` chỉ có `THIEU_GIAY_TO` (không còn mã nào khác) và phòng-đơn có `Status` Checkout (đọc lúc truy vấn); khi phòng-đơn còn Checkin vẫn tính quá hạn để nhắc bổ sung. Hồ sơ ở lại Chưa đủ nhưng không vào thẻ quá hạn, không vào NA-05 và không vào bộ lọc Quá hạn; `Status`, hạn và `DeadlineBasisAt` không đổi. | BR-M07-095, BR-M07-094, CF-47, OQ-M07-007 |
| R-07-04-12 | Nhắc chỉ là hiển thị trong ứng dụng: giai đoạn 1 MOD-07 KHÔNG gửi nhắc quá hạn qua MOD-14, không email, SMS hay thông báo ra ngoài, không có tác vụ theo lịch cho việc nhắc; chỉ có danh sách trên màn này, thẻ đếm ở F-07-01 và cảnh báo trong ứng dụng khi đóng ngày. | BR-M07-044, OQ-M07-011 (đã đóng) |
| R-07-04-13 | Bộ lọc: Tình trạng hạn (0 Quá hạn, 1 Còn hạn, 2 Chưa xác định hạn, 3 Tất cả chưa khai báo) mặc định Quá hạn; Loại khách (Việt Nam, Nước ngoài, Chưa có khách, Tất cả) mặc định Tất cả; Từ ngày đến, Đến ngày đến mặc định trống (mọi ngày), ngày đầu không sau ngày cuối; ô tìm khớp `FullName` hoặc mã đặt phòng chứa chuỗi nhập (tối đa 100 ký tự). | BR-M07-044, LF-M07-03 |
| R-07-04-14 | Sắp xếp mặc định theo `Deadline` tăng dần (quá hạn lâu nhất đứng đầu), hồ sơ chưa xác định hạn ở cuối; cột Thời gian quá hạn hoặc còn lại hiện theo giờ và phút ("Quá hạn 2 giờ 15 phút", "Còn 3 giờ 40 phút"); số phút dương là đã quá hạn, âm là còn hạn. | BR-M07-045, BR-M07-042 |
| R-07-04-15 | Bốn thẻ đếm tính toàn khách sạn, không đổi theo bộ lọc đang chọn: quá hạn khách Việt Nam, quá hạn khách nước ngoài, quá hạn chưa có khách (dòng thiếu khách), chưa xác định hạn; thẻ quá hạn theo loại khách cũng hiện ở F-07-01. | BR-M07-044, BR-M07-043 |
| R-07-04-16 | Danh sách phân trang, lọc, sắp xếp và đếm ở máy chủ (DC-14, mặc định 50, tối đa 100 dòng); mọi so sánh giờ dùng đồng hồ UTC+7. | DC-14, DC-01, BR-M07-003 |
| R-07-04-17 | Số giấy tờ hiện NGUYÊN VĂN như đã lưu ở hồ sơ (bản chụp lúc làm mới, D90) cho người đã vào được màn; không xuất hiện trong thông điệp, chi tiết của hai kiểm đóng ngày hay nhật ký; hồ sơ đã dọn hiện "ĐÃ ẨN DANH", số trống (và không có trong tập nhắc theo R-07-04-3). | BR-M07-004, D90, OQ-M07-033 |
| R-07-04-18 | Thẻ Phòng đang ở chưa có hồ sơ (cùng tập với kiểm NA-31): phòng-đơn của khách sạn có `Status` Checkin đọc qua khung nhìn phòng-đơn, `ActualCheckInTime` (trống thì `CheckInTime`, CR-14) không muộn hơn giờ truy vấn trừ 15 phút theo UTC+7, và không có dòng `StayDeclaration` nào của phòng-đơn có `IsObsolete` false; hiện tổng số; bộ lọc khoảng ngày; phân trang (DC-14); là đường xem đầy đủ khi kiểm có hơn 200 dòng. | BR-M07-070, DC-14, CR-14 |
| R-07-04-19 | Phòng-đơn chỉ có dòng `IsObsolete` true vẫn là thiếu hồ sơ; dòng thiếu khách, dòng đã dọn dữ liệu cá nhân và dòng đóng băng đều là hồ sơ nên không vướng; phòng-đơn Booked, Checkout, Cancel, NoShow không xét. | BR-M07-070, OQ-M07-018 (đã đóng) |
| R-07-04-20 | Nút Mở Làm mới dữ liệu (chỉ ở thẻ Phòng đang ở chưa có hồ sơ) chuyển sang F-07-01 với `ArrivalDateTo` bằng ngày hệ thống D và `ArrivalDateFrom` bằng ngày đồng hồ của giờ Check-in thực sớm nhất nhưng không sớm hơn D trừ 30 ngày, để khoảng không quá 31 ngày và nút Làm mới luôn dùng được; phòng-đơn ở dài hơn 31 ngày vẫn làm mới được vì khoảng lưu trú của nó giao khoảng lọc. | BR-M07-070, BR-M07-020 |
| R-07-04-21 | NA-05 đăng ký vào GATE-05: đếm hồ sơ quá hạn của khách sạn theo R-07-04-9 tại giờ chạy, kể cả dòng thiếu khách; lớn hơn 0 thì trả MỘT vướng mức Cảnh báo (KHÔNG chặn đóng ngày) mã `KHAI_BAO_QUA_HAN`, thông điệp "Còn [N] hồ sơ khai báo lưu trú quá hạn ([a] khách Việt Nam, [b] khách nước ngoài, [c] chưa có khách). Hãy khai báo hoặc xử lý trước khi đóng ngày."; bằng 0 thì không trả vướng nhưng vẫn trả một dòng kết quả Đạt. | BR-M07-064, GATE-05, NA-05, XF-13 |
| R-07-04-22 | Vướng của NA-05 kèm tối đa 200 dòng chi tiết nhóm theo đơn (mã đặt phòng, số hồ sơ quá hạn của đơn, hạn sớm nhất; KHÔNG kèm họ tên hay số giấy tờ) và đường dẫn tới màn này lọc Quá hạn để xem đầy đủ có phân trang. | BR-M07-064, BR-M07-071 |
| R-07-04-23 | NA-31 đăng ký vào GATE-05: vướng khi phòng-đơn đang Checkin theo R-07-04-18 (ngưỡng 15 phút là giá trị cố định của hợp đồng, không tham số cấu hình; phòng-đơn vừa Check-in trong 15 phút gần nhất được bỏ qua để sự kiện EV-03 kịp xử lý); mức Cảnh báo, không chặn đóng ngày, không cần lý do; mã `KHAI_BAO_THIEU_HO_SO`, thông điệp "Còn [N] phòng đang ở chưa có hồ sơ khai báo lưu trú. Hồ sơ có thể chưa được tạo: mở Nhắc khai báo quá hạn, xem thẻ Phòng đang ở chưa có hồ sơ rồi bấm Làm mới dữ liệu và kiểm tra lại." | BR-M07-070, GATE-05, NA-31, D48, D49 |
| R-07-04-24 | NA-31 chỉ xét đối tượng đang mở là phòng-đơn đang Checkin ở thời điểm chạy, KHÔNG quét hồ sơ hay phòng-đơn của ngày đã qua; viết dạng tập (một truy vấn theo khách sạn lấy phòng-đơn Checkin rồi loại phòng-đơn có hồ sơ bằng khoá duy nhất `HotelId`, `ReservationRoomId`, `CustomerId`); chỉ đọc và KHÔNG ĐƯỢC tự tạo hồ sơ thiếu vì xem trước đóng ngày chạy không khoá. | BR-M07-070, XF-13, CR-14 |
| R-07-04-25 | Vướng của NA-31 kèm tổng số N, tối đa 200 dòng chi tiết nhóm theo đơn (mã đặt phòng, số phòng-đơn thiếu hồ sơ, `ActualCheckInTime` sớm nhất; KHÔNG kèm họ tên hay số giấy tờ); `FixLink` của mỗi dòng mở F-07-01 theo R-07-04-20; đường dẫn xem đầy đủ là thẻ Phòng đang ở chưa có hồ sơ. | BR-M07-070, BR-M07-071 |
| R-07-04-26 | Mỗi kiểm NA-05, NA-31 luôn trả đúng MỘT dòng kết quả kể cả khi đạt: khoá (mã kiểm, MOD-07), trạng thái (Đạt khi không vướng, ngược lại Cảnh báo), tổng số vướng và thời gian chạy tính bằng mili giây; mỗi vướng mang `ActorUser`, `ActedAt` (cả hai luôn trống vì không có bản ghi vi phạm cụ thể, bảng kết quả hiện "Không xác định") và `FixLink`; bảng đếm theo người chỉ có một dòng "Không xác định". | BR-M07-071, GATE-05 |
| R-07-04-27 | Mỗi kiểm trả lời trong CF-12 giây, cả lần chạy của chủ cổng tối đa CF-31 giây; kiểm lỗi hoặc chưa trả lời kịp bị chủ cổng ghi vướng Chặn `KIEM_TRA_LOI` hoặc `QUA_THOI_GIAN`; MOD-07 KHÔNG ĐƯỢC chặn đóng ngày vì hồ sơ quá hạn. | BR-M07-064, BR-M07-071, CF-12, CF-31, NA-09, NA-10 |
| R-07-04-28 | Cả hai kiểm chỉ đọc, viết dạng tập, không giữ khoá `TimeSystem`, không đổi dữ liệu và không phát sự kiện; kết quả của xem trước chỉ để tham khảo, kết quả trong giao dịch đóng ngày dưới khoá độc quyền của chủ cổng mới có hiệu lực; chỉ đăng ký cho `Mode` `Close`, Rà soát dữ liệu (XF-33) không gọi chúng. | BR-M07-071, XF-33, TX-08 |
| R-07-04-29 | Thông điệp và dòng chi tiết của NA-05, NA-31 KHÔNG chứa họ tên hay số giấy tờ; nhật ký của lõi KHÔNG ghi giá trị cá nhân của hồ sơ (chức năng chỉ đọc nên không ghi dòng `adm.Log` cho việc xem). | BR-M07-071, BR-M07-004, Q-62 [AI đề xuất] |
| R-07-04-30 | Mã hành động SRS `M07-F04-VIEW` chỉ là cột truy vết; quyền theo `Controller/Action` ở SSO, luồng phẳng giai đoạn 1 cấp tất cả quyền cho vai trò quản trị; hai kiểm đóng ngày chạy dưới ngữ cảnh người đóng ngày của chủ cổng, không cần quyền riêng. | A-09, D12 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất] (mã `ERR-*` theo hợp đồng). Thông điệp theo SRS; câu không có ở SRS đánh dấu [AI đề xuất].

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Khách sạn của yêu cầu không phải khách sạn đang mở | HOTEL_MISMATCH | Từ chối ở máy chủ, không trả dữ liệu [AI đề xuất tên mã] |
| Ngày đầu sau ngày cuối của bộ lọc | RANGE_INVALID | Giới hạn ở ô ngày; máy chủ từ chối [AI đề xuất tên mã] |
| Hồ sơ chưa xác định hạn (quốc tịch không tra được hoặc không có mốc) | (không lỗi) | Hiện "Chưa xác định hạn"; không tính quá hạn; vào thẻ và bộ lọc riêng |
| Chưa có dòng cấu hình hạn | (không lỗi) | Dùng mặc định CF-04 |
| Kiểm NA-05 hoặc NA-31 lỗi hoặc quá CF-12 | KIEM_TRA_LOI / QUA_THOI_GIAN | Do chủ cổng ghi vướng Chặn (NA-09, NA-10) |
| Cả lần chạy quá CF-31 | QUA_THOI_GIAN | Kiểm chưa trả lời kịp bị chủ cổng ghi vướng Chặn |
| Phòng-đơn vừa Check-in trong 15 phút gần nhất | (bỏ qua) | Không tính vướng NA-31 để sự kiện kịp xử lý |
| Còn hồ sơ quá hạn khi đóng ngày | KHAI_BAO_QUA_HAN | Vướng mức Cảnh báo; không chặn đóng ngày; kèm số theo loại khách và chi tiết |
| Còn phòng đang ở chưa có hồ sơ khi đóng ngày | KHAI_BAO_THIEU_HO_SO | Vướng mức Cảnh báo; không chặn; kèm `FixLink` tới F-07-01; kiểm không tạo hồ sơ |
| Gọi ghi, sửa hoặc xoá hồ sơ từ màn này | NOT_SUPPORTED | Từ chối; chức năng chỉ đọc |

## Phạm vi dữ liệu & quyền
- Lễ tân thấy hồ sơ chưa khai báo và phòng-đơn thiếu hồ sơ của khách sạn đang mở (A-10, D13); không thấy khách sạn khác. Giai đoạn 1 luồng phẳng, mọi người dùng vào được mọi khách sạn (D12).
- Chức năng không có key nên không có quyền ở tệp luồng §3; quyền xem [AI đề xuất] `Declaration/Overdue` (tên chốt ở GĐ 6). Mã truy vết SRS (không dùng làm tên quyền): `M07-F04-VIEW`. Không nhạy cảm, không ghi nhật ký cho việc xem.
- NA-05, NA-31 do chủ cổng MOD-11 gọi khi đóng ngày; kết quả hiện cho người đóng ngày ở F-11-02, không qua quyền của chức năng này.
- Số giấy tờ nguyên văn chỉ hiện cho người đã vào được màn; không có hành động hay lý do riêng để xem số (BR-M07-004).

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `StayDeclaration` | SELECT | `HotelId`, `CustomerId`, `ReservationRoomId`, `ReservationId`, `FullName`, `NationalityId`, `IdentificationCard`, `IdentificationType`, `NoIdDocument`, `ArrivedAt`, `RoomId`, `MissingCodes`, `Status`, `DeadlineBasisAt`, `IsObsolete`, `IsPersonalDataCleared`, `ErasureRequestedAt`; `GuestKind`, `Deadline`, `OverdueMinutes` và bốn số đếm tính ra khi đọc, không lưu; không ghi |
| `StayDeclarationSetting` | SELECT | `DomesticCutoffTime`, `DomesticNextDayDeadlineTime`, `ForeignDeadlineHours`, `NoIdAgeThreshold`; chưa có dòng thì dùng mặc định |
| `ReservationRoom` | SELECT | `Id`, `ReservationId`, `Status`, `RoomId`, `CheckInTime`, `ActualCheckInTime` — kiểm NA-31, thẻ Phòng đang ở chưa có hồ sơ và điều kiện `Status` Checkout của R-07-04-11 (khung nhìn phòng-đơn) |
| `ReservationRoomCustomer` | SELECT | `ReservationRoomId`, `CustomerId`, `NoIdDocument` — điều kiện của R-07-04-11 (khung nhìn khách trong phòng) |
| `Reservation` | SELECT | `Id`, `BookingReference` — mã đặt phòng ở danh sách, ô tìm, thẻ Phòng đang ở và chi tiết vướng; `BookingReference` không phải cột của hồ sơ |
| `Room` | SELECT | `Id`, `Code` — số phòng hiển thị |
| `Hotel` | SELECT | `GateCheckTimeoutSeconds` (CF-12), `GateRunTimeoutSeconds` (CF-31) — thời hạn của hai kiểm đóng ngày |
| `adm.Nationality` (lõi, A-58) | SELECT | `Id`, `Code`, `Name`, `IsMainCurrency` — tính `GuestKind`; không có tệp ở `sql-table/` nên không khai ở `tables:` |

Chức năng không INSERT, UPDATE hay DELETE bảng nào và không ghi `adm.Log`. Kết quả hai kiểm đóng ngày trả cho MOD-11 (chủ cổng), MOD-11 ghi vào `NightAuditLog` ở F-11-02, không phải ở đây.

## Giao diện
[dev duyệt 2026-11-21] (Q-64, theo mặc định: chấp nhận các điểm đề xuất và điểm chung ở decisions.md; A-81) Căn cứ: loại màn, nút và thông báo lấy từ khung FE (`list` trong `fe-ui-catalog.yaml`; `ux/kinds/list.md`); cột, bộ lọc, nút lấy từ bảng Hành động và Trường dữ liệu của SRS (`04_F04_nhac-khai-bao-qua-han`); thông điệp lấy từ SRS. **SRS chỉ mô tả bằng chữ, không có mockup**, nên bố cục chi tiết là thiết kế mới của AI (D10). Hai thứ khung chưa có tiền lệ sống, ghi "chưa kiểm": hai lưới trong một màn và dải thẻ đếm bấm được để lọc.

**Màn và luồng.** M1 Nhắc khai báo quá hạn (`list`, chỉ đọc) đứng ở hàng tab của module (cùng F-07-01, F-07-02, F-07-03); trong màn có ô chuyển hai lưới "Hồ sơ cần nhắc" và "Phòng đang ở chưa có hồ sơ (N)". Bấm ô thẻ đếm → áp bộ lọc tương ứng vào lưới. Bấm `Mở Làm mới dữ liệu` (chỉ ở lưới phòng đang ở) → chuyển sang màn F-07-01 với khoảng ngày; `Mở danh sách khách` → F-07-01; `Mở xuất file` → F-07-02. **Màn xem (D11):** hồ sơ nhiều trường hơn lưới và được mở từ đường dẫn của kiểm đóng ngày (tiêu chí a, f), nhưng đã có hộp chi tiết chỉ đọc M2 của F-07-01 nên bấm đúp dòng hồ sơ mở lại hộp đó (UI-07-04-7), không dựng màn xem riêng.

**M1 — Nhắc khai báo quá hạn.**
- Đầu trang: hàng tab của module; bên phải cùng hàng `Mở danh sách khách`, `Mở xuất file` (`pageBtn`) và `Tải lại` (biểu tượng); chú thích nhỏ "Tính lúc HH:mm:ss" (giờ máy chủ UTC+7) cạnh nút tải lại.
- Ô chuyển (`g-tabs` kiểu segmented chỉ dựng đầu tab, tiền lệ `features/main/port-statistics`): "Hồ sơ cần nhắc" và "Phòng đang ở chưa có hồ sơ (N)".
- **Dải thẻ đếm** (L6, luôn hiện đủ bốn ô, mặc định "0", gọi API sau khi vẽ rồi điền, tải lại giữ số cũ, lỗi giữ ô kèm "Thử lại"): "Quá hạn · Việt Nam", "Quá hạn · Nước ngoài", "Quá hạn · Chưa có khách", "Chưa xác định hạn". Bấm ô áp bộ lọc: ba ô đầu = Tình trạng hạn Quá hạn kèm loại khách tương ứng; ô cuối = Chưa xác định hạn. Ô "Quá hạn" mang màu cảnh báo `error` khi lớn hơn 0.
- Hàng chip Tình trạng hạn (`g-status-chips`, kèm số đếm): *Quá hạn · Còn hạn · Chưa xác định hạn · Tất cả chưa khai báo*, mặc định "Quá hạn" (đặt bằng `initParams`; Xóa bộ lọc KHÔNG khôi phục lọc mặc định này).
- **Lưới Hồ sơ cần nhắc** (STT + 7 cột): Họ tên (dòng phụ: số giấy tờ nguyên văn; dòng thiếu khách "Chưa có khách" kèm giờ Check-in thực) · Loại khách (pill xám: Việt Nam, Nước ngoài, Chưa có khách) · Ngày giờ đến · Số phòng · Trạng thái (pill xám trung tính có biểu tượng: Chưa đủ, Sẵn sàng, Đã xuất, Lỗi) · Hạn (dd/MM/yyyy HH:mm; "Chưa xác định hạn" khi trống) · Thời gian (pill có viền, MỘT cột màu mạnh: "Quá hạn 2 giờ 15 phút" đỏ, "Còn 3 giờ 40 phút" xanh lá nhạt, "Chưa xác định hạn" cam). Hàng tìm ở tiêu đề cột: Họ tên (chữ, khớp họ tên hoặc mã đặt phòng), Loại khách (chọn một), Ngày giờ đến (khoảng ngày, mặc định trống). Sắp mặc định `Deadline` tăng dần, chưa xác định hạn cuối; phân trang 20, 50 hoặc 100 dòng (mặc định 50). Cột tác vụ: `Xem chi tiết`.
- **Lưới Phòng đang ở chưa có hồ sơ** (STT + 3 cột): Mã đặt phòng · Số phòng · Giờ Check-in thực; hàng tìm ở tiêu đề cột Giờ Check-in thực (khoảng ngày) và Mã đặt phòng (chữ); dòng cuối thanh công cụ lưới có `Mở Làm mới dữ liệu` (chỉ hiện ở lưới này) và tổng số "N phòng đang ở chưa có hồ sơ".
- Trạng thái: rỗng chưa có dữ liệu lưới nhắc (lọc Quá hạn): "Không có hồ sơ quá hạn." kèm liên kết "Xem tất cả chưa khai báo"; rỗng lưới phòng: "Mọi phòng đang ở đã có hồ sơ khai báo."; rỗng do lọc: câu riêng + "Xóa bộ lọc"; lỗi tải: "Thử lại".

**Hình phác (M1).**
```
 [Danh sách khách][Xuất file][Xác nhận & lỗi][Nhắc quá hạn] ...   [Mở danh sách khách] [Mở xuất file] [↻] Tính lúc 10:15:03
 ( Hồ sơ cần nhắc | Phòng đang ở chưa có hồ sơ (2) )
 [Quá hạn · Việt Nam 3] [Quá hạn · Nước ngoài 1] [Quá hạn · Chưa có khách 1] [Chưa xác định hạn 0]
 (Quá hạn 5) Còn hạn 12 | Chưa xác định hạn 0 | Tất cả chưa khai báo 17
 STT Họ tên           Loại khách  Ngày giờ đến     Phòng Trạng thái  Hạn               Thời gian
  1  Chưa có khách     Chưa có khách 14/11 15:30   301   Chưa đủ     14/11 23:00       Quá hạn 11 giờ 15 phút
  2  Nguyễn Văn A      Việt Nam    14/11 16:05      302   Sẵn sàng    14/11 23:00       Quá hạn 11 giờ 15 phút
     079123456789
  3  John O'Neil       Nước ngoài  15/11 02:10      303   Đã xuất     15/11 14:10       Còn 3 giờ 55 phút
```

**Điểm cần dev quyết** (dev đã duyệt cả bảng theo mặc định 2026-11-21, A-81)
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-07-04-1 | Hai lưới (hồ sơ cần nhắc, phòng đang ở chưa có hồ sơ) trong MỘT màn bằng ô chuyển segmented chỉ dựng đầu tab (tiền lệ `port-statistics`; chưa kiểm cho lưới thứ hai đứng sau ô chuyển); "thẻ" của SRS hiểu là một lưới con | Thẻ Phòng đang ở là hộp `dialog-xl` mở từ nút trên đầu trang (thêm một lớp); hoặc một lưới gộp có cột "Loại" (trộn hai tập có cột khác nhau) |
| UI-07-04-2 | Dải bốn ô số liệu theo L6 (mặc định "0", không đổi bố cục khi tải), bấm ô áp bộ lọc; số 0 trước khi tải xong có thể làm Lễ tân tưởng không có hồ sơ quá hạn nên ô mờ nhẹ và `aria-busy` khi đang tải | Đánh `STAT-NA` và hiện "—" khi đang tải (đúng nghĩa nguy hiểm của số 0 nhưng khung nhảy); bỏ dải, chỉ giữ hàng chip đếm |
| UI-07-04-3 | Màu mạnh chỉ ở cột Thời gian (đỏ quá hạn, cam chưa xác định hạn, xanh lá nhạt còn hạn); cột Trạng thái là pill xám trung tính ở màn này (khác F-07-01) để một dòng không có hai cột màu mạnh | Giữ pill trạng thái có màu như F-07-01 (hai cột màu mạnh trên một dòng); bỏ cột Trạng thái (Lễ tân xem trạng thái ở F-07-01) |
| UI-07-04-4 | Thời gian quá hạn tính khi truy vấn, không tự cập nhật; nút `Tải lại` và chú thích "Tính lúc HH:mm:ss" cho người đọc biết độ mới | Tự làm mới mỗi 60 giây (ngoài SRS, tốn truy vấn); tính thời gian ở trình duyệt từ `Deadline` (lệch đồng hồ trình duyệt so với UTC+7) |
| UI-07-04-5 | Tình trạng hạn là hàng chip mặc định "Quá hạn" bằng `initParams`; Loại khách, khoảng ngày đến và ô tìm đều ở tiêu đề cột (luật L4); chưa kiểm hiển thị chip một lựa chọn kèm đếm | Ô lọc chọn một ở cột Hạn (không chip, ít nổi); popup lọc đúng chữ SRS "bộ lọc" |
| UI-07-04-6 | Không có Xuất Excel, Nhập Excel hay nút Lịch sử ở màn này (SRS không đòi, chức năng chỉ đọc; chuẩn `list` đòi Xuất Excel nên cần dev duyệt ngoại lệ `listStandard.exclude`) | Thêm Xuất Excel danh sách nhắc (ngoài SRS, đưa số giấy tờ nguyên văn ra tệp); thêm `Lịch sử` mở nhật ký lõi (không có gì để hiện vì chức năng không ghi nhật ký) |
| UI-07-04-7 | Bấm đúp dòng hồ sơ mở lại hộp chi tiết chỉ đọc M2 của F-07-01 (dùng chung, không dựng màn xem riêng); dòng phòng-đơn thiếu hồ sơ không có hộp (chưa có hồ sơ để xem), bấm đúp mở F-07-01 như nút Làm mới | Không mở được hộp từ màn này (Lễ tân sang Danh sách khách để xem chi tiết); bấm đúp dòng phòng đang ở không làm gì |
| UI-07-04-8 | Khoảng ngày của `Mở Làm mới dữ liệu` theo `FixLink` của NA-31: từ ngày của giờ Check-in thực sớm nhất nhưng không sớm hơn ngày hệ thống trừ 30 ngày, đến ngày hệ thống (BR-M07-070); lấy cả khi người dùng đang lọc khoảng ngày khác ở lưới | Lấy đúng khoảng ngày đang lọc ở lưới phòng (có thể vượt 31 ngày và nút Làm mới khoá) |
| UI-07-04-9 | Dòng thiếu khách hiện họ tên "Chưa có khách" kèm giờ Check-in thực, pill Loại khách "Chưa có khách" và luôn có hạn (R-07-04-6) | Gộp dòng thiếu khách vào lưới phòng đang ở chưa có hồ sơ (sai: hai tập khác nhau, một đã có hồ sơ, một chưa) |

## Còn mở
- Giao diện: dev đã duyệt theo mặc định ngày 2026-11-21 (A-81) (đợt 3 MOD-07); điểm khung chưa kiểm: UI-07-04-1 (hai lưới một màn), UI-07-04-2 (dải thẻ đếm bấm được), UI-07-04-5 (chip một lựa chọn mặc định).
- **OQ-M07-002** (PC-3): hạn khai báo (23:00 cùng ngày hoặc 08:00 hôm sau cho khách Việt Nam, 12 giờ cho khách nước ngoài) và hạn của phần khai báo lại (tính từ thời điểm đổi hoặc khai báo lại) có đúng theo Luật Cư trú 2020 và Luật Xuất nhập cảnh 2014 không; đang dùng mặc định CF-04 của hợp đồng, chờ pháp chế xác nhận.
- **OQ-M07-007** (PC-1, PC-2): khách tick Không có giấy tờ mà không có ngày sinh hoặc từ ngưỡng tuổi trở lên giữ Chưa đủ nhưng không tính quá hạn sau Check-out (R-07-04-11); ngưỡng tuổi và giấy tờ thay thế chờ pháp chế.
- **OQ-M07-033** (liên quan Q-05, A-81): số giấy tờ nguyên văn (D90) hiện ở lưới nhắc nhưng không có trong thông điệp, chi tiết của hai kiểm đóng ngày hay nhật ký; pháp chế có yêu cầu thời hạn hoặc cách xoá khác thì đổi.
- Nhắc chỉ hiển thị trong ứng dụng (OQ-M07-011 đã đóng theo người điều phối): nếu sau này cần gửi nhắc quá hạn qua MOD-14 thì thêm MOD-07 làm bên phát sự kiện mới và MOD-14 đăng ký nhận; chưa làm ở giai đoạn 1.
- Tên quyền `Declaration/Overdue` và tên mã lỗi `HOTEL_MISMATCH`, `RANGE_INVALID` là [AI đề xuất], chốt ở GĐ 6; mã vướng `KHAI_BAO_QUA_HAN`, `KHAI_BAO_THIEU_HO_SO`, `KIEM_TRA_LOI`, `QUA_THOI_GIAN` theo hợp đồng.
- Số giây `GateCheckTimeoutSeconds` (CF-12), `GateRunTimeoutSeconds` (CF-31) đọc qua khung nhìn khách sạn (VW-07) của MOD-02; chưa có outbox / inbox của lõi (A-55) nhưng chức năng này không phát hay nhận sự kiện nên không bị chặn.
