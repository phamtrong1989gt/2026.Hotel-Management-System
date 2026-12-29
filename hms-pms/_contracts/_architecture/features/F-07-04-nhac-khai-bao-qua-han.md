---
id: F-07-04
name: Nhắc khai báo quá hạn
module: StayDeclaration
module_no: 7
actor: LE_TAN — Lễ tân
trang_thai: chot
ma: da-sinh
sources: [16_NEW_BusinessFlow §2.6 §4, doc/modules/MOD-07_khai-bao-luu-tru/04_F04_nhac-khai-bao-qua-han.md, doc/modules/MOD-07_khai-bao-luu-tru/01_quy-tac-chung.md, doc/modules/MOD-07_khai-bao-luu-tru/05_du-lieu.md, doc/modules/MOD-07_khai-bao-luu-tru/06_tich-hop.md, doc/modules/MOD-07_khai-bao-luu-tru/07_nghiem-thu_F04.md, doc/modules/MOD-07_khai-bao-luu-tru/08_diem-mo.md, A-09, A-10, A-15, A-36, A-55, A-58, A-60, A-63, A-70, Q-05, Q-62, Q-63, BR-M07-001, BR-M07-003, BR-M07-004, BR-M07-006, BR-M07-007, BR-M07-012, BR-M07-015, BR-M07-020, BR-M07-041, BR-M07-042, BR-M07-043, BR-M07-044, BR-M07-045, BR-M07-046, BR-M07-064, BR-M07-070, BR-M07-071, BR-M07-094, BR-M07-095, BR-M07-099, CF-04, CF-12, CF-31, DC-01, DC-14, GATE-05, NA-05, NA-31, XF-13, XF-15, XF-33, D48, D49]
tables:
  - sql-table/StayDeclaration.sql | chi-doc
  - sql-table/StayDeclarationSetting.sql | chi-doc
  - sql-table/ReservationRoom.sql | chi-doc
  - sql-table/ReservationRoomCustomer.sql | chi-doc
  - sql-table/Customer.sql | chi-doc
  - sql-table/RoomType.sql | chi-doc
  - sql-table/Reservation.sql | chi-doc
  - sql-table/Room.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
enums: [EStayDeclarationStatus, EReservationRoomStatus]
open: [Q-05]
---

# F-07-04 — Nhắc khai báo quá hạn

## Mục tiêu
Nhắc Lễ tân những khách **chưa khai báo đã quá hạn** theo cấu hình hạn của khách sạn (CF-04), phân biệt khách Việt Nam, khách nước ngoài và phòng đã Check-in mà chưa có khách (hạn chặt nhất), đồng thời cho thấy khách còn hạn để xử lý trước. Nhắc là hiển thị trong ứng dụng; chức năng còn là bên đăng ký hai kiểm cảnh báo của cổng đóng ngày (GATE-05): còn hồ sơ quá hạn (NA-05) và còn khách chưa có hồ sơ khai báo (NA-31, tính theo từng khách từ 2026-12-29 — A-250). Không gửi thông báo ra ngoài.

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
2. Máy chủ đọc hồ sơ của khách sạn có `Status` khác Đã khai báo, `IsObsolete` false, `IsPersonalDataCleared` false; đọc `StayDeclarationSetting` (không có thì dùng mặc định); tính `GuestKind` từ cờ nội tệ của quốc tịch và `Deadline` từng hồ sơ; so `Deadline` với giờ nghiệp vụ hiện tại của ngày hệ thống (R-07-04-16; ĐỔI 2026-12-23, Declaration #27) để ra số phút quá hạn hoặc còn lại; tính bốn thẻ đếm; trả trang theo bộ lọc, sắp `Deadline` tăng dần. Không ghi dữ liệu nào.
3. Người dùng đổi tình trạng hạn, loại khách, khoảng ngày đến, nhập ô tìm ở cột, đổi trang hoặc chiều sắp xếp; hoặc bấm ô thẻ đếm để áp bộ lọc tương ứng.
4. Dòng thiếu khách hiện "Chưa có khách" kèm giờ Check-in thực. Người dùng bấm Mở danh sách khách (F-07-01) hoặc Mở xuất file (F-07-02).

**Xem phòng còn thiếu hồ sơ** (dòng báo trên màn gộp; ĐỔI 2026-12-29, A-250)
1. Mở màn: máy chủ đếm phòng còn thiếu hồ sơ theo R-07-04-18 (cùng tập với NA-31); lớn hơn 0 thì hiện dòng báo «N phòng còn thiếu hồ sơ khai báo» kèm nút `Làm mới`.
2. Người dùng bấm nút: làm mới dữ liệu cho khoảng ngày từ giờ nhận phòng sớm nhất còn thiếu đến ngày hệ thống (R-07-04-20); hồ sơ được lập thì nút biến mất.

**Kiểm NA-05 khi đóng ngày (GATE-05, hệ thống làm, chỉ đọc)**
1. MOD-11 chạy GATE-05 cho đóng ngày và gọi song song hai kiểm của MOD-07 với `HotelId`, ngày D, `Mode` `Close`.
2. NA-05: máy chủ đếm hồ sơ quá hạn của khách sạn tại giờ chạy (kể cả dòng thiếu khách) bằng một truy vấn theo khách sạn, chia theo loại khách. Bằng 0: không vướng, trả một dòng kết quả Đạt. Lớn hơn 0: trả vướng mức Cảnh báo `KHAI_BAO_QUA_HAN` kèm tổng số, tối đa 200 dòng chi tiết nhóm theo đơn và đường dẫn tới màn này lọc Quá hạn.

**Kiểm NA-31 khi đóng ngày (GATE-05, hệ thống làm, chỉ đọc)**
1. NA-31: máy chủ đếm khách chưa có hồ sơ, số phòng của các khách đó và số phòng đang ở chưa nhập khách theo R-07-04-18, tại giờ nghiệp vụ của ngày đang đóng, bằng hai truy vấn theo khách sạn. Đều bằng 0: trả dòng kết quả Đạt. Còn thiếu: trả vướng mức Cảnh báo `KHAI_BAO_THIEU_HO_SO` kèm các số đó và `FixLink` tới màn Khai báo lưu trú, nơi có nút làm mới; kiểm KHÔNG tạo hồ sơ nào.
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
| R-07-04-9 | Hồ sơ quá hạn khi `Status` khác Đã khai báo, `IsObsolete` false, `IsPersonalDataCleared` false, hạn xác định, giờ nghiệp vụ hiện tại (R-07-04-16) lớn hơn hạn (ĐỔI 2026-12-23, dev chốt mặc định, Declaration #27; trước đây so thẳng với đồng hồ UTC+7, nên khi ngày hệ thống trễ ngày đồng hồ (chưa Đóng ngày) hồ sơ bị báo quá hạn sớm một ngày so với ngày nghiệp vụ; nay quá hạn chỉ tính theo ngày hệ thống) và hồ sơ không thuộc diện R-07-04-11; quá hạn tính khi truy vấn, không lưu. Dòng thiếu khách của phòng-đơn đã Check-in tính vào quá hạn như mọi hồ sơ khác (thẻ riêng "quá hạn chưa có khách"). | BR-M07-042, DC-01, BR-M07-003 |
| R-07-04-10 | Hồ sơ chưa xác định được hạn (`GuestKind` trống vì quốc tịch không tra được, hoặc `DeadlineBasisAt` trống) hiện "Chưa xác định hạn", KHÔNG tính quá hạn, có tình trạng hạn riêng ở bộ lọc và thẻ đếm riêng để Lễ tân bổ sung dữ liệu; dòng thiếu khách KHÔNG thuộc nhóm này (có hạn chặt nhất và tính vào quá hạn). | BR-M07-043 |
| R-07-04-11 | Hồ sơ KHÔNG tính quá hạn khi đủ ba điều kiện: khách trong phòng có `NoIdDocument` true, `MissingCodes` chỉ có `THIEU_GIAY_TO` (không còn mã nào khác) và phòng-đơn có `Status` Checkout (đọc lúc truy vấn); khi phòng-đơn còn Checkin vẫn tính quá hạn để nhắc bổ sung. Hồ sơ ở lại Chưa đủ nhưng không vào thẻ quá hạn, không vào NA-05 và không vào bộ lọc Quá hạn; `Status`, hạn và `DeadlineBasisAt` không đổi. | BR-M07-095, BR-M07-094, CF-47, OQ-M07-007 |
| R-07-04-12 | Nhắc chỉ là hiển thị trong ứng dụng: giai đoạn 1 MOD-07 KHÔNG gửi nhắc quá hạn qua MOD-14, không email, SMS hay thông báo ra ngoài, không có tác vụ theo lịch cho việc nhắc; chỉ có danh sách trên màn này, thẻ đếm ở F-07-01 và cảnh báo trong ứng dụng khi đóng ngày. | BR-M07-044, OQ-M07-011 (đã đóng) |
| R-07-04-13 | Bộ lọc: Tình trạng hạn (0 Quá hạn, 1 Còn hạn, 2 Chưa xác định hạn, 3 Tất cả chưa khai báo) mặc định Quá hạn; Loại khách (Việt Nam, Nước ngoài, Chưa có khách, Tất cả) mặc định Tất cả; Từ ngày đến, Đến ngày đến mặc định trống (mọi ngày), ngày đầu không sau ngày cuối; ô tìm khớp `FullName` hoặc mã đặt phòng chứa chuỗi nhập (tối đa 100 ký tự). [Đợt gộp 2026-12-13: giao diện chỉ còn nút `Quá hạn` (tình trạng 0); bỏ lọc «Còn hạn» / «Chưa xác định hạn» — endpoint `SearchOverdue` giữ nguyên.] | BR-M07-044, LF-M07-03 |
| R-07-04-14 | Sắp xếp mặc định theo `Deadline` tăng dần (quá hạn lâu nhất đứng đầu), hồ sơ chưa xác định hạn ở cuối; cột Thời gian quá hạn hoặc còn lại hiện theo giờ và phút ("Quá hạn 2 giờ 15 phút", "Còn 3 giờ 40 phút"); số phút dương là đã quá hạn, âm là còn hạn. [Đợt gộp 2026-12-13: bật `Quá hạn` trên màn gộp thì `SearchPaged` sắp `Deadline` tăng dần, so tới phút, cùng phút thì khách đến trước đứng trước.] | BR-M07-045, BR-M07-042 |
| R-07-04-15 | Bốn thẻ đếm tính toàn khách sạn, không đổi theo bộ lọc đang chọn: quá hạn khách Việt Nam, quá hạn khách nước ngoài, quá hạn chưa có khách (dòng thiếu khách), chưa xác định hạn; thẻ quá hạn theo loại khách cũng hiện ở F-07-01. [Đợt gộp 2026-12-13: màn gộp hiện MỘT nút `Quá hạn (n)` = tổng ba nhóm quá hạn; chi tiết theo loại khách và số chưa xác định hạn ở tooltip. Hồ sơ được miễn quá hạn trả `MinutesOverdue` trống.] | BR-M07-044, BR-M07-043 |
| R-07-04-16 | Danh sách phân trang, lọc, sắp xếp và đếm ở máy chủ (DC-14, mặc định 50, tối đa 100 dòng); mọi so sánh giờ dùng đồng hồ UTC+7, RIÊNG hai phép so «bây giờ» với mốc nghiệp vụ dùng giờ nghiệp vụ của ngày hệ thống (`ReservationActualTimeRules.ActualNow`): bằng giờ đồng hồ UTC+7 khi ngày đồng hồ bằng ngày hệ thống; bằng cuối ngày hệ thống (23:59:59) khi đồng hồ đã sang ngày sau mà chưa Đóng ngày; bằng giờ đồng hồ khi đồng hồ còn trước ngày hệ thống (đóng ngày sớm, cùng cách đóng dấu giờ thực của phòng-đơn) (ĐỔI 2026-12-23, dev chốt mặc định, Declaration #27): (a) giờ nghiệp vụ lớn hơn hạn khai báo (quá hạn R-07-04-9, `MinutesOverdue`, thẻ đếm, lọc Quá hạn, xuất tất cả theo bộ lọc Quá hạn, dấu " (quá hạn)" của F-07-07, NA-05); (b) `ActualCheckInTime` (trống thì `CheckInTime`) so với giờ nghiệp vụ trừ 15 phút (R-07-04-18, NA-31) vì giờ vào thực là mốc nghiệp vụ đóng dấu theo ngày hệ thống. Các mốc giờ thật vẫn là đồng hồ (hạn xoá file, tên file, giờ in, ngày tạo, ngày sửa, giờ ghi nhật ký). ĐÃ CHỐT GIỮ NGUYÊN (dev 2026-12-24, sau review độc lập 2026-12-23 — NA-05 chỉ là cảnh báo; nhãn «Quá hạn» ở ca này hiểu là «ngày hệ thống đáng lẽ đã đóng»; KHÔNG thêm cột giờ thật, KHÔNG giấu cờ quá hạn khi ngày hệ thống trễ): Check-in lúc ngày hệ thống trễ ngày đồng hồ đóng dấu mốc = ngày hệ thống + giờ đồng hồ, trong khi «bây giờ» = cuối ngày hệ thống, nên khách Việt Nam có mốc trước 23:00 (hạn 23:00 cùng ngày hệ thống) và khách nước ngoài có mốc trước 12:00 (hạn mốc + 12 giờ vẫn trong ngày hệ thống) báo «Quá hạn» NGAY sau Check-in. Ví dụ: ngày hệ thống 22/12, đồng hồ 23/12 10:00 ⇒ mốc 22/12 10:00; khách Việt Nam hạn 22/12 23:00 quá hạn 0 giờ 59 phút; khách nước ngoài hạn 22/12 22:00 quá hạn 1 giờ 59 phút. Đợt đổi này chỉ hết «quá hạn sớm» ở ca mốc muộn trong ngày và ca đồng hồ qua nửa đêm với hạn sau nửa đêm (AC-M07-143). | DC-14, DC-01, BR-M07-003 |
| R-07-04-17 | Số giấy tờ hiện NGUYÊN VĂN như đã lưu ở hồ sơ (bản chụp lúc làm mới, D90) cho người đã vào được màn; không xuất hiện trong thông điệp, chi tiết của hai kiểm đóng ngày hay nhật ký; hồ sơ đã dọn hiện "ĐÃ ẨN DANH", số trống (và không có trong tập nhắc theo R-07-04-3). | BR-M07-004, D90, OQ-M07-033 |
| R-07-04-18 | **Còn thiếu hồ sơ** — MỘT định nghĩa cho NA-31, dòng báo trên màn gộp và phần «chưa có hồ sơ» của «Việc hôm nay» (R-06-01-30 (11)); mã: `DeclarationMissingRecords`. **[ĐỔI dev 2026-12-29 «cho NA-31 tính theo từng khách», A-250; trước đó chỉ xét phòng đang ở không có hồ sơ nào]** Gồm hai phần, là những hồ sơ lần Làm mới kế tiếp sẽ lập (R-07-01-4…9, 36, 52, 53), trừ phòng đã trả mà không có khách nào (R-07-04-19): (a) KHÁCH chưa có hồ sơ, đếm theo từng phòng-đơn (một người ở hai phòng là hai), của phòng-đơn đang Checkin, hoặc đã Checkout có `CheckOutTime` từ 00:00 ngày D trừ 30 ngày và `CheckInTime` không sau ngày D (khoảng mà nút Làm mới phủ tới — R-07-04-20); không tính khách đã ẩn danh, khách đã gỡ trước khi nhận phòng; (b) PHÒNG đang Checkin chưa có khách nào từng lưu trú và chưa có dòng thiếu khách. Phòng-đơn đang Checkin chỉ xét khi `ActualCheckInTime` (trống thì `CheckInTime`, CR-14) không muộn hơn giờ nghiệp vụ hiện tại (R-07-04-16) trừ 15 phút (Declaration #27). Không tính loại phòng Không lưu trú. Màn gộp hiện nút `Làm mới N phòng còn thiếu hồ sơ` (N = số phòng của cả hai phần), chỉ khi N > 0. | BR-M07-070, DC-14, CR-14, A-250 |
| R-07-04-19 | Hồ sơ `IsObsolete` true không tính là đã có (lần Làm mới sau dựng lại); hồ sơ đóng băng (đã dọn dữ liệu cá nhân hoặc đang chờ xoá — R-07-01-36) thì tính là đã có, dù hết hiệu lực. Dòng thiếu khách tính cho phòng chưa có khách, KHÔNG thay hồ sơ của khách nhập sau. Phòng-đơn Booked, Cancel, NoShow không xét; phòng-đơn đã Checkout mà không có khách nào cũng không xét: không có ai để khai. [ĐỔI 2026-12-29, A-250: trước đó phòng-đơn Checkout không xét, và một hồ sơ bất kỳ là đủ cho cả phòng] | BR-M07-070, OQ-M07-018 (đã đóng), A-250 |
| R-07-04-20 | Nút `Làm mới` ở dòng báo phòng còn thiếu hồ sơ làm mới với `ArrivalDateTo` bằng ngày hệ thống D và `ArrivalDateFrom` bằng ngày đồng hồ của giờ Check-in thực sớm nhất nhưng không sớm hơn D trừ 30 ngày, để khoảng không quá 31 ngày và nút Làm mới luôn dùng được; phòng-đơn ở dài hơn 31 ngày vẫn làm mới được vì khoảng lưu trú của nó giao khoảng lọc. | BR-M07-070, BR-M07-020 |
| R-07-04-21 | NA-05 đăng ký vào GATE-05: đếm hồ sơ quá hạn của khách sạn theo R-07-04-9 tại giờ nghiệp vụ của ngày đang đóng (R-07-04-16, ĐỔI 2026-12-23, dev chốt mặc định, Declaration #27), kể cả dòng thiếu khách; lớn hơn 0 thì trả MỘT vướng mức Cảnh báo (KHÔNG chặn đóng ngày) mã `KHAI_BAO_QUA_HAN`, thông điệp "Còn [N] hồ sơ khai báo lưu trú quá hạn ([a] khách Việt Nam, [b] khách nước ngoài, [c] chưa có khách). Hãy khai báo hoặc xử lý trước khi đóng ngày."; bằng 0 thì không trả vướng nhưng vẫn trả một dòng kết quả Đạt. **[THÊM 2026-12-29, A-249]** Tập hồ sơ và nguồn tính hạn là MỘT định nghĩa (`DeclarationOverdueNightAuditCheck.Undeclared`, `.DeadlineSourcesAsync`), «Việc hôm nay» của một đơn (R-06-01-30) dùng lại qua `IStayDeclarationDueView`. | BR-M07-064, GATE-05, NA-05, XF-13 |
| R-07-04-22 | Vướng của NA-05 kèm tối đa 200 dòng chi tiết nhóm theo đơn (mã đặt phòng, số hồ sơ quá hạn của đơn, hạn sớm nhất; KHÔNG kèm họ tên hay số giấy tờ) và đường dẫn tới màn này lọc Quá hạn để xem đầy đủ có phân trang. | BR-M07-064, BR-M07-071 |
| R-07-04-23 | NA-31 đăng ký vào GATE-05: vướng khi còn khách hoặc phòng thiếu hồ sơ theo R-07-04-18 (ngưỡng 15 phút là giá trị cố định của hợp đồng, không tham số cấu hình, trừ từ giờ nghiệp vụ của ngày đang đóng theo R-07-04-16 (ĐỔI 2026-12-23, dev chốt mặc định, Declaration #27); phòng-đơn vừa Check-in trong 15 phút gần nhất được bỏ qua để sự kiện EV-03 kịp xử lý); mức Cảnh báo, không chặn đóng ngày, không cần lý do; mã `KHAI_BAO_THIEU_HO_SO`, thông điệp "Còn [N] khách của [P] phòng chưa có hồ sơ khai báo lưu trú. Hồ sơ có thể chưa được tạo: mở Khai báo lưu trú, bấm Làm mới dữ liệu rồi kiểm tra lại."; có phòng đang ở chưa nhập khách thì thêm "và [Q] phòng đang ở (chưa nhập khách)" sau [P] phòng, chỉ có phòng như vậy thì câu là "Còn [Q] phòng đang ở (chưa nhập khách) chưa có hồ sơ…". **[ĐỔI 2026-12-29, A-250]** đếm theo từng khách. | BR-M07-070, GATE-05, NA-31, D48, D49 |
| R-07-04-24 | NA-31 xét theo tình trạng ở thời điểm chạy, KHÔNG quét hồ sơ của ngày đã qua; ngoài phòng-đơn đang Checkin chỉ xét thêm phòng-đơn đã Checkout trong khoảng của R-07-04-18 (ĐỔI 2026-12-29, A-250). Viết dạng tập (hai truy vấn theo khách sạn, không tăng theo số phòng; loại khách đã có hồ sơ bằng khoá duy nhất `HotelId`, `ReservationRoomId`, `CustomerId`); chỉ đọc và KHÔNG ĐƯỢC tự tạo hồ sơ thiếu vì xem trước đóng ngày chạy không khoá. | BR-M07-070, XF-13, CR-14, A-250 |
| R-07-04-25 | Vướng của NA-31 kèm tổng số N, tối đa 200 dòng chi tiết nhóm theo đơn (mã đặt phòng, số khách và số phòng-đơn thiếu hồ sơ, `ActualCheckInTime` sớm nhất; KHÔNG kèm họ tên hay số giấy tờ); `FixLink` mở màn Khai báo lưu trú, nơi có nút làm mới theo R-07-04-20. | BR-M07-070, BR-M07-071 |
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
| Còn khách hoặc phòng thiếu hồ sơ khi đóng ngày (R-07-04-18) | KHAI_BAO_THIEU_HO_SO | Vướng mức Cảnh báo; không chặn; kèm `FixLink` tới F-07-01; kiểm không tạo hồ sơ |
| Gọi ghi, sửa hoặc xoá hồ sơ từ màn này | NOT_SUPPORTED | Từ chối; chức năng chỉ đọc |

## Phạm vi dữ liệu & quyền
- Lễ tân thấy hồ sơ chưa khai báo và phòng-đơn thiếu hồ sơ của khách sạn đang mở (A-10, D13); không thấy khách sạn khác. Giai đoạn 1 luồng phẳng, mọi người dùng vào được mọi khách sạn (D12).
- Chức năng không có key nên không có quyền ở tệp luồng §3; quyền xem [AI đề xuất] `Declaration/Overdue` (tên chốt ở GĐ 6). Mã truy vết SRS (không dùng làm tên quyền): `M07-F04-VIEW`. Không nhạy cảm, không ghi nhật ký cho việc xem.
- NA-05, NA-31 do chủ cổng MOD-11 gọi khi đóng ngày; kết quả hiện cho người đóng ngày ở F-11-02, không qua quyền của chức năng này.
- Lưới nhắc chỉ hiện số giấy tờ đã che (8 dấu «•» + 4 ký tự cuối, máy chủ che — A-237).

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `StayDeclaration` | SELECT | `HotelId`, `CustomerId`, `ReservationRoomId`, `ReservationId`, `FullName`, `NationalityId`, `IdentificationCard`, `IdentificationType`, `NoIdDocument`, `ArrivedAt`, `RoomId`, `MissingCodes`, `Status`, `DeadlineBasisAt`, `IsObsolete`, `IsPersonalDataCleared`, `ErasureRequestedAt`; `GuestKind`, `Deadline`, `OverdueMinutes` và bốn số đếm tính ra khi đọc, không lưu; không ghi |
| `StayDeclarationSetting` | SELECT | `DomesticCutoffTime`, `DomesticNextDayDeadlineTime`, `ForeignDeadlineHours`, `NoIdAgeThreshold`; chưa có dòng thì dùng mặc định |
| `ReservationRoom` | SELECT | `Id`, `ReservationId`, `Status`, `RoomId`, `RoomTypeId`, `CheckInTime`, `CheckOutTime`, `ActualCheckInTime` — kiểm NA-31, nút phòng còn thiếu hồ sơ và điều kiện `Status` Checkout của R-07-04-11 (khung nhìn phòng-đơn) |
| `ReservationRoomCustomer` | SELECT | `ReservationRoomId`, `CustomerId`, `NoIdDocument`, `CheckInTime`, `CheckOutTime`, `CreatedDate` — điều kiện của R-07-04-11 và R-07-04-18 (khung nhìn khách trong phòng) |
| `Customer` | SELECT | `Id`, `NationalityId`, `IsAnonymized` — khách chưa có hồ sơ (R-07-04-18); KHÔNG đọc họ tên hay số giấy tờ |
| `RoomType` | SELECT | `Id`, `IsNonLodging` — bỏ loại phòng Không lưu trú (R-07-04-18) |
| `Reservation` | SELECT | `Id`, `BookingReference` — mã đặt phòng ở danh sách, ô tìm và chi tiết vướng; `BookingReference` không phải cột của hồ sơ |
| `Room` | SELECT | `Id`, `Code` — số phòng hiển thị |
| `Hotel` | SELECT | `GateCheckTimeoutSeconds` (CF-12), `GateRunTimeoutSeconds` (CF-31) — thời hạn của hai kiểm đóng ngày |
| `adm.Nationality` (lõi, A-58) | SELECT | `Id`, `Code`, `Name`, `IsMainCurrency` — tính `GuestKind`; không có tệp ở `sql-table/` nên không khai ở `tables:` |

Chức năng không INSERT, UPDATE hay DELETE bảng nào và không ghi `adm.Log`. Kết quả hai kiểm đóng ngày trả cho MOD-11 (chủ cổng), MOD-11 ghi vào `NightAuditLog` ở F-11-02, không phải ở đây.

## Giao diện
[dev duyệt 2026-12-13] Đợt gộp màn (decisions #22, #24). Không còn màn Nhắc khai báo quá hạn: trên màn gộp bật `Quá hạn (n)` thì lưới là tập quá hạn (R-07-04-3), hạn cũ nhất trước; phòng còn thiếu hồ sơ là một dòng báo. Route `declaration/overdue` (đường dẫn của NA-05 / NA-31 và báo cáo vận hành) chuyển hướng về màn gộp bật `Quá hạn`, giữ `guestKind`.

[dev duyệt 2026-11-21] (Q-64, theo mặc định: chấp nhận các điểm đề xuất và điểm chung ở decisions.md; A-81) Căn cứ: loại màn, nút và thông báo lấy từ khung FE (`list` trong `fe-ui-catalog.yaml`; `ux/kinds/list.md`); cột, bộ lọc, nút lấy từ bảng Hành động và Trường dữ liệu của SRS (`04_F04_nhac-khai-bao-qua-han`); thông điệp lấy từ SRS. **SRS chỉ mô tả bằng chữ, không có mockup**, nên bố cục chi tiết là thiết kế mới của AI (D10). Hai thứ khung chưa có tiền lệ sống, ghi "chưa kiểm": hai lưới trong một màn và dải thẻ đếm bấm được để lọc.

**Điểm cần dev quyết** (dev đã duyệt cả bảng theo mặc định 2026-11-21, A-81)
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-07-04-1 | **[Đổi 2026-12-13]** Không còn màn riêng: phòng còn thiếu hồ sơ là một dòng báo trên màn gộp. | Lưới phòng đang ở riêng (bản đầu) |
| UI-07-04-2 | **[Đổi 2026-12-13]** Một nút `Quá hạn (n)` thay dải bốn ô; chi tiết ở tooltip (decisions #24). | Dải bốn ô số liệu (bản đầu) |
| UI-07-04-3 | Màu mạnh chỉ ở cột Thời gian (đỏ quá hạn, cam chưa xác định hạn, xanh lá nhạt còn hạn); cột Trạng thái là pill xám trung tính ở màn này (khác F-07-01) để một dòng không có hai cột màu mạnh | Giữ pill trạng thái có màu như F-07-01 (hai cột màu mạnh trên một dòng); bỏ cột Trạng thái (Lễ tân xem trạng thái ở F-07-01) |
| UI-07-04-4 | **[Đổi 2026-12-13]** Thời gian quá hạn tính khi truy vấn, không tự cập nhật; giờ tính ở tooltip của nút `Quá hạn`, nút tải lại ở menu đầu trang. | Chú thích «Tính lúc HH:mm:ss» cạnh nút tải lại (bản đầu) |
| UI-07-04-5 | **[Đổi 2026-12-13]** Quá hạn là nút bật/tắt cạnh hàng chip trạng thái; không còn hàng chip Tình trạng hạn (decisions #24). | Hàng chip Tình trạng hạn bốn lựa chọn (bản đầu) |
| UI-07-04-6 | Không có Xuất Excel, Nhập Excel hay nút Lịch sử ở màn này (SRS không đòi, chức năng chỉ đọc; chuẩn `list` đòi Xuất Excel nên cần dev duyệt ngoại lệ `listStandard.exclude`) | Thêm Xuất Excel danh sách nhắc (ngoài SRS, đưa số giấy tờ nguyên văn ra tệp); thêm `Lịch sử` mở nhật ký lõi (không có gì để hiện vì chức năng không ghi nhật ký) |
| UI-07-04-7 | **[Đổi 2026-12-13]** Bấm đúp hoặc «Xem» trên dòng mở hộp chi tiết chỉ đọc (kể cả dòng thiếu khách). | Không mở được hộp từ lối quá hạn |
| UI-07-04-8 | Khoảng ngày của `Mở Làm mới dữ liệu` theo `FixLink` của NA-31: từ ngày của giờ Check-in thực sớm nhất nhưng không sớm hơn ngày hệ thống trừ 30 ngày, đến ngày hệ thống (BR-M07-070); lấy cả khi người dùng đang lọc khoảng ngày khác ở lưới | Lấy đúng khoảng ngày đang lọc ở lưới phòng (có thể vượt 31 ngày và nút Làm mới khoá) |
| UI-07-04-9 | Dòng thiếu khách hiện họ tên "Chưa có khách" kèm giờ Check-in thực, pill Loại khách "Chưa có khách" và luôn có hạn (R-07-04-6) | Gộp dòng thiếu khách vào số phòng còn thiếu hồ sơ (sai: hai tập khác nhau, một đã có hồ sơ, một chưa) |

## Còn mở
- Giao diện: dev đã duyệt theo mặc định ngày 2026-11-21 (A-81) (đợt 3 MOD-07); điểm khung chưa kiểm: UI-07-04-1 (hai lưới một màn), UI-07-04-2 (dải thẻ đếm bấm được), UI-07-04-5 (chip một lựa chọn mặc định).
- **OQ-M07-002** (PC-3): hạn khai báo (23:00 cùng ngày hoặc 08:00 hôm sau cho khách Việt Nam, 12 giờ cho khách nước ngoài) và hạn của phần khai báo lại (tính từ thời điểm đổi hoặc khai báo lại) có đúng theo Luật Cư trú 2020 và Luật Xuất nhập cảnh 2014 không; đang dùng mặc định CF-04 của hợp đồng, chờ pháp chế xác nhận.
- **OQ-M07-007** (PC-1, PC-2): khách tick Không có giấy tờ mà không có ngày sinh hoặc từ ngưỡng tuổi trở lên giữ Chưa đủ nhưng không tính quá hạn sau Check-out (R-07-04-11); ngưỡng tuổi và giấy tờ thay thế chờ pháp chế.
- **OQ-M07-033** (liên quan Q-05, A-81): số giấy tờ (đã che, A-237) hiện ở lưới nhắc nhưng không có trong thông điệp, chi tiết của hai kiểm đóng ngày hay nhật ký; pháp chế có yêu cầu thời hạn hoặc cách xoá khác thì đổi.
- Nhắc chỉ hiển thị trong ứng dụng (OQ-M07-011 đã đóng theo người điều phối): nếu sau này cần gửi nhắc quá hạn qua MOD-14 thì thêm MOD-07 làm bên phát sự kiện mới và MOD-14 đăng ký nhận; chưa làm ở giai đoạn 1.
- Tên quyền `Declaration/Overdue` và tên mã lỗi `HOTEL_MISMATCH`, `RANGE_INVALID` là [AI đề xuất], chốt ở GĐ 6; mã vướng `KHAI_BAO_QUA_HAN`, `KHAI_BAO_THIEU_HO_SO`, `KIEM_TRA_LOI`, `QUA_THOI_GIAN` theo hợp đồng.
- Số giây `GateCheckTimeoutSeconds` (CF-12), `GateRunTimeoutSeconds` (CF-31) đọc qua khung nhìn khách sạn (VW-07) của MOD-02; chưa có outbox / inbox của lõi (A-55) nhưng chức năng này không phát hay nhận sự kiện nên không bị chặn.
