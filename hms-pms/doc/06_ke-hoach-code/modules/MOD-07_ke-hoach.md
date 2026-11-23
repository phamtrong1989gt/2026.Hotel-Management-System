---
id: PLAN-MOD-07
type: plan
module: MOD-07
title: Kế hoạch code MOD-07 Khai báo lưu trú
version: 0.1
status: draft
srs_version: 0.18
contract: SRS-FLOWS@0.4.47
updated: 2026-11-20
---
# Kế hoạch code MOD-07 Khai báo lưu trú

> Giả định công nghệ (người dùng đồng ý, chưa phải quyết định kiến trúc): backend .NET 10 theo kiến trúc modular monolith (mỗi MOD là một module có ranh giới dữ liệu, giao diện công bố qua khung nhìn VW, lệnh CMD, sự kiện EV, cổng GATE); giao diện Angular 21 trở lên; cơ sở dữ liệu quan hệ có giao dịch và khoá mức dòng, một cơ sở dữ liệu cho công ty với nhiều khách sạn, mọi truy vấn kèm `HotelId`; đăng nhập, phân quyền theo mã hành động và nhật ký (`AuditLog`) do core cung cấp qua một giao diện (adapter), chưa gắn cách core thực hiện. Điều ngoài các giả định này ghi thành câu hỏi mở ở mục 8.

> Quy ước file: mã `F00-nn` rút gọn của `ST-M07-F00-nn` là story dùng chung của cả module. Cột Phụ thuộc ghi rút gọn `Fnn-kk` cho story của chính module này và `MOD-xx` kèm mã cho phần của module khác. Mã `BR`, `AC`, `OQ`, `LF` chỉ có nghĩa trong thư mục `modules/MOD-07_khai-bao-luu-tru/`; mã `VW`, `CMD`, `EV`, `TX`, `GATE`, `NA`, `XF`, `CF`, `INV`, `DC`, `SM`, `GAP`, `PC` trỏ về `03_luong-xuyen-module.md`.

## 1. Tóm tắt

| Mục | Nội dung |
|---|---|
| Tầng và đợt xây dựng | Tầng 3 (Vệ tinh, mục 3.1 hợp đồng); đợt 3, làm sau MOD-06 và MOD-08 (`00_danh-sach-module.md` mục 2) |
| Phụ thuộc xuống (`depends_on`) | MOD-01 (VW-10 quốc tịch và cờ `IsDomestic`), MOD-02 (VW-07 số phòng, tên, địa chỉ, mã số thuế khách sạn), MOD-03 (VW-09, VW-18, kèm `HotelId`), MOD-06 (VW-03, VW-04, VW-21), MOD-11 (VW-01, GATE-05, GATE-06) |
| Module phụ thuộc vào module này | MOD-15 (đọc VW-15; khai `depends_on` MOD-07 từ 0.4.0). MOD-03 gọi kiểm tra của MOD-07 trong GATE-11 (ẩn danh hoá, gộp khách); MOD-11 gọi trong GATE-05 và GATE-06 |
| Chức năng, quy tắc, nghiệm thu, điểm mở | 7 chức năng (M07-F01 đến M07-F07), 100 BR, 141 AC, 38 OQ (19 mở, 19 đóng), 3 luồng chuẩn LF-M07-01 đến LF-M07-03, 17 mã hành động (ba mã `M07-F07-*` mặc định từ chối; `M07-F02-EXPORT`, `M07-F02-DOWNLOAD`, `M07-F03-REDECLARE` nhạy cảm) |
| Số story | 58 story: S 12, M 33, L 13 (không có XL: đã tách) |
| Phạm vi dữ liệu | Bốn bảng mới do MOD-07 làm chủ, cả bốn có `HotelId` bắt buộc và bất biến: `StayDeclaration`, `StayDeclarationExport`, `StayDeclarationHistory`, `StayDeclarationSetting`; M07-F07 chỉ đọc |
| Mức rủi ro | Vừa. Logic làm mới hồ sơ từ nhiều sự kiện giao lặp và đảo thứ tự, và đọc số giấy tờ nguyên văn theo lô lớn đều không khó về giao dịch; rủi ro nằm ở định dạng file của cổng chưa có (OQ-M07-001), ngưỡng pháp lý chờ pháp chế (hạn khai báo, thời hạn lưu, tuổi miễn giấy tờ) và dữ liệu cá nhân phải dọn đúng khi ẩn danh hoá |

Thang kích cỡ story: S nửa đến một ngày; M khoảng hai ngày; L ba đến bốn ngày; story lớn hơn đã được tách nên không có XL.

## 2. Mô hình dữ liệu cần cài

Cột mới do hợp đồng 0.4.47 đối với MOD-07: không có. Hợp đồng 0.4.46 đổi mặc định ngưỡng tuổi CF-47 (`StayDeclarationSetting.NoIdAgeThreshold`) từ 14 xuống 12 và chốt định dạng file là XML (PC-1). `05_du-lieu.md` chỉ liệt kê khoá và ràng buộc; tên, kiểu và độ dài cột nằm ở bảng Trường dữ liệu của `04_F01`, `04_F02` và `04_F05`, nên bảng dưới tổng hợp lại để người cài không phải ghép tay.

| Bảng | Cột chính và ràng buộc | Khoá duy nhất hoặc chỉ mục bắt buộc | Nguồn mã | Ghi chú cài đặt |
|---|---|---|---|---|
| `StayDeclaration` | `Id`, `HotelId`, `ReservationId`, `ReservationRoomId`, `CustomerId` (trống là dòng thiếu khách), `RoomId`, `FullName` nvarchar(100), `NationalityId`, `NationalityCode` nvarchar(10), `IdentificationCard` nvarchar(50) (số giấy tờ nguyên văn), `IdentificationType` tinyint, `NoIdDocument` bit, `ArrivedAt` datetime2 (UTC+7, bằng `ActualCheckInTime`), `DepartedOn` date, `MissingCodes` nvarchar(200), `IdDocRevision` int, `Status` tinyint (0 Chưa đủ, 1 Sẵn sàng, 2 Đã xuất, 3 Đã khai báo, 4 Lỗi), `ContentVersion` int từ 1, `ExportedContentVersion`, `DeclaredContentVersion`, `DeadlineBasisAt`, `LastExportId`, `ErrorCode` nvarchar(50), `ErrorMessage` nvarchar(500), `Note` nvarchar(500), `DeclaredAt`, `DeclaredBy`, `IsObsolete` bit, `IsPersonalDataCleared` bit, `PersonalDataClearedAt`, `ErasureRequestedAt`, `CheckinRevertedAt`, bốn cột audit | Duy nhất (`HotelId`, `ReservationRoomId`, `CustomerId`); tối đa một dòng `CustomerId` trống cho mỗi phòng-đơn (chỉ mục lọc, đề xuất cài đặt); chỉ mục (`HotelId`, `Status`, `ArrivedAt`), (`HotelId`, `CustomerId`) cho EV-24, EV-29, EV-30 và GATE-11, (`HotelId`, `IsObsolete`, `ArrivedAt`) cho GATE-06 (đề xuất) | `05_du-lieu.md`; `04_F01` bảng Trường dữ liệu; BR-M07-005, 006, 013, 016, 017, 072 | Không có thao tác xoá dòng (BR-M07-005); `GuestKind`, `Deadline`, `BirthdayHint` tính ra, không lưu; hồ sơ khoá hàng khi làm mới và khi đổi trạng thái (BR-M07-006); số giấy tờ chỉ nằm ở `IdentificationCard`, không vào lịch sử, lô, thông điệp, tên file, VW-15 (BR-M07-004) |
| `StayDeclarationExport` | `Id`, `HotelId`, `ArrivalDateFrom`, `ArrivalDateTo`, `RowCount`, `FailedCount`, `FormatCode` nvarchar(50), `FileName` nvarchar(200) dạng `KhaiBaoLuuTru_<HotelId>_<yyyyMMdd_HHmmss>`, `FileExpiresAt`, `FileDeletedAt`, `Result` tinyint (0 Đang tạo, 1 Thành công, 2 Thành công một phần, 3 Lỗi), `ErrorMessage` nvarchar(500), hai cột audit | Duy nhất (`HotelId`, `RequestId`) qua `CommandRequest`, khoá con là số thứ tự lô khi xuất nhiều lô (BR-M07-068) | `04_F02` bảng Trường dữ liệu; BR-M07-026 đến 031, 068 | Không chứa dữ liệu cá nhân; file nằm ngoài cơ sở dữ liệu; lô ở `Result` 0 quá 15 phút chuyển sang 3 khi mở danh sách lô (BR-M07-030) |
| `StayDeclarationHistory` | `Id`, `HotelId`, `StayDeclarationId`, `FromStatus` (trống được), `ToStatus`, `Trigger` nvarchar(50) (`EV-03`, `EV-25`, `EXPORT`, `CONFIRM` ...), `ExportId`, `Detail` nvarchar(200) chỉ chứa mã, hai cột audit | Không có | `04_F01` bảng Trường dữ liệu; BR-M07-002 | Chỉ ghi thêm; không chứa họ tên hay số giấy tờ; mỗi lần đổi `Status` kể cả do hệ thống ghi một dòng |
| `StayDeclarationSetting` | `HotelId` duy nhất, `DomesticCutoffTime` time (mặc định 23:00), `DomesticNextDayDeadlineTime` time (08:00), `ForeignDeadlineHours` 1 đến 72 (12), `ExportFileRetentionHours` 1 đến 24 (4), `RecordRetentionYears` 1 đến 30 (10), `NoIdAgeThreshold` 0 đến 18 (12), `FormatCode` nvarchar(50) trống được, bốn cột audit | Duy nhất `HotelId` | `04_F05` bảng Trường dữ liệu; BR-M07-046, 047, 091, 092, 093 | Khách sạn chưa có dòng thì dùng mặc định; `DomesticNextDayDeadlineTime` phải sớm hơn `DomesticCutoffTime`; không có cột danh sách mã quốc tịch (nhận biết khách trong nước bằng `Nationality.IsDomestic`) |
| `CommandRequest`, `EventInbox` (nền tảng) | (`HotelId`, `RequestId`, kết quả) chỉ Thành công và `ERR-STATE`; sự kiện nhận theo `EventId`, nhóm theo `BatchId` | Duy nhất (`HotelId`, `RequestId`) và `EventId` | DC-08, DC-10; BR-M07-007, 009, 019, 061 | MOD-07 không phát sự kiện nào |
| Kho tệp tạm (ngoài cơ sở dữ liệu) | File khai báo xuất, hạn `ExportFileRetentionHours` | Tên file không chứa dữ liệu cá nhân | BR-M07-029, 031, 051 | Xoá bởi tác vụ nền khi hết hạn và ngay khi nhận EV-24 cho lô chứa hồ sơ của khách |
| Bảng chỉ đọc qua khung nhìn | `ReservationRoom` (VW-03), `Reservation` (VW-04), `ReservationRoomCustomer` (VW-21), `Customer` (VW-09, VW-18), `Nationality` (VW-10), `Room`, `Hotel` (VW-07) | Không tạo; không truy vấn thẳng bảng của module khác (D23) | `06_tich-hop.md` | VW-09 tra tối đa 100 mã khách mỗi lệnh (chia lô); VW-18 tối đa 5.000 mã mỗi lệnh |
| Dữ liệu khởi tạo (seed) | Không có dữ liệu bắt buộc. Dòng `StayDeclarationSetting` có thể tạo trễ khi khách sạn sửa cấu hình; 17 mã hành động đăng ký với core; bộ chuyển đổi định dạng mặc định (`FormatCode` trống) | - | BR-M07-046, 093; `04_phu-luc-ma-hanh-dong.md` mục MOD-07 | Module mới, bản cũ chưa có khai báo lưu trú nên không có dữ liệu chuyển đổi; hồ sơ cho phòng-đơn đã Check-in trước khi bật module tạo bằng nút Làm mới (M07-F01) |

## 3. Lệnh ghi và giao diện lập trình (đề xuất)

Tên điểm vào là đề xuất theo quy ước REST; mã chức năng, mã hành động và mã lỗi lấy từ SRS. Mỗi lệnh ghi do người dùng bấm mang `RequestId` sinh một lần cho mỗi ý định thao tác (BR-M07-009), `HotelId` và người thực hiện, so sánh-rồi-ghi theo trạng thái mong đợi và trả `ERR-STATE` khi lệch (BR-M07-006). MOD-07 không công bố lệnh `CMD` và không phát sự kiện.

### 3.1 Lệnh ghi

| Điểm vào đề xuất | Mã lệnh hoặc chức năng | Đầu vào chính | Mã lỗi | Khoá giao dịch TX | Ghi chú |
|---|---|---|---|---|---|
| `POST /hotels/{hotelId}/stay-declarations/refresh` | `M07-F01-REFRESH` (LF-M07-01) | `ArrivalDateFrom`, `ArrivalDateTo` (tối đa 31 ngày) | Lỗi nhập khi khoảng quá 31 ngày; `ERR-STATE` cho nhóm đang bị người khác làm mới | TX-17: một giao dịch cho mỗi nhóm làm mới, khoá hàng hồ sơ, khoá chia sẻ `Customer` của khách được sao | Nhóm lỗi ghi mã và bỏ qua, nhóm khác tiếp tục (BR-M07-020) (BR-M07-020; 04_F01) |
| `POST /hotels/{hotelId}/stay-declaration-exports` | `M07-F02-EXPORT` | `SelectedIds` (1 đến 500) hoặc `SelectAllByFilter` kèm bộ lọc, `RequestId` | `ERR-STATE` (hồ sơ không còn đủ điều kiện), `ERR-DUP`, `KHONG_DOC_DUOC_GIAY_TO` và `LOI_TAO_FILE` ở từng hồ sơ | Ba giao dịch A, B, C của BR-M07-026 đến 030; mỗi lô một giao dịch A | Mã nhạy cảm; trên 500 hồ sơ theo bộ lọc chia lô 500; file ngoài cơ sở dữ liệu (BR-M07-024 đến 031, 068; 04_F02) |
| `GET /hotels/{hotelId}/stay-declaration-exports/{exportId}/file` | `M07-F02-DOWNLOAD` | Mã lô | Từ chối khi `Result` 0 hoặc 3, file đã xoá (`FileDeletedAt`) hoặc quá `FileExpiresAt` | - | Mã nhạy cảm; ghi nhật ký người tải (BR-M07-029, 031; 04_F02) |
| `POST /hotels/{hotelId}/stay-declarations/confirm` | `M07-F03-CONFIRM` | `SelectedIds`, `Note`, `RequestId` | `ERR-STATE` từng hồ sơ (bị loại kèm lý do, không chặn hồ sơ khác), `ERR-DUP` | Khoá hàng hồ sơ; chạy lại LF-M07-01 trước khi ghi (BR-M07-035) | Chỉ từ Đã xuất sang Đã khai báo (BR-M07-040) (BR-M07-035 đến 037, 040; 04_F03) |
| `POST /hotels/{hotelId}/stay-declarations/report-error` | `M07-F03-REPORT_ERROR` | `SelectedIds`, lý do cổng từ chối (1 đến 500 ký tự, không chứa số giấy tờ), `RequestId` | `ERR-STATE`, `ERR-DUP`, lỗi nhập | Khoá hàng hồ sơ | `ErrorCode` `CONG_TU_CHOI` (BR-M07-038; 04_F03) |
| `POST /hotels/{hotelId}/stay-declarations/retry` | `M07-F03-RETRY` | `SelectedIds`, `RequestId` | `ERR-STATE`, `ERR-DUP` | Khoá hàng hồ sơ | Chỉ hồ sơ Lỗi có `MissingCodes` rỗng (BR-M07-039; 04_F03) |
| `POST /hotels/{hotelId}/stay-declarations/redeclare` | `M07-F03-REDECLARE` | `SelectedIds`, lý do bắt buộc (1 đến 500 ký tự), `RequestId` | `ERR-STATE`, `ERR-DUP`, lỗi nhập | Khoá hàng hồ sơ | Mã nhạy cảm; đặt lại `DeadlineBasisAt` (BR-M07-041) (BR-M07-059; 04_F03) |
| `PUT /hotels/{hotelId}/stay-declaration-settings` | `M07-F05-EDIT` | Bảy tham số, `RequestId` | Lỗi nhập từng tham số, `ERR-DUP` | Khoá hàng cấu hình | Nhật ký thao tác kèm giá trị trước và sau (BR-M07-049) (BR-M07-047, 091 đến 093; 04_F05) |
| Bộ xử lý sự kiện nội bộ (không có điểm vào REST) | EV-03, EV-04, EV-08, EV-19, EV-20, EV-27, EV-28, EV-29 (làm mới); EV-25; EV-24; EV-30 | Phong bì sự kiện (DC-10) kèm `HotelId`, `BatchId` | Phong bì thiếu mã đối tượng hoặc thời điểm thì không xử lý, ghi dòng lỗi vận hành (DC-10) | TX-17 cho làm mới; khoá hàng hồ sơ cho EV-25, EV-24, EV-30 | Giao ít nhất một lần, chống lặp theo `EventId`; không báo ngược bên phát (BR-M07-019, 050, 057, 058, 060 đến 063) |
| Kiểm cổng nội bộ (không có điểm vào REST) | NA-05, NA-31 (GATE-05); `KHAI_BAO_CO_DU_LIEU` (GATE-06); `KHAI_BAO_CHUA_GUI`, `CON_TRONG_THOI_HAN_LUU` (GATE-11) | `HotelId`, `FromDate`, mã khách, `Operation`, chế độ `Close` hoặc `Scan` | `QUA_THOI_GIAN`, `KIEM_TRA_LOI` do chủ cổng ghi | Chỉ đọc | Cổng chủ do MOD-11 và MOD-03 (BR-M07-052, 053, 064, 065, 066, 070, 071) |
| Tác vụ nền (không có điểm vào REST) | Dọn hồ sơ Đã khai báo hết thời hạn lưu CF-25; xoá file tạm hết hạn | Ngày hệ thống, `RecordRetentionYears`, `FileExpiresAt` | - | Khoá hàng hồ sơ | Chạy ít nhất mỗi 24 giờ, lặp lại được (BR-M07-067) (BR-M07-051, 054) |

### 3.2 Điểm đọc

| Điểm vào đề xuất | Mã lệnh hoặc chức năng | Đầu vào chính | Mã lỗi | Khoá giao dịch TX | Ghi chú |
|---|---|---|---|---|---|
| `GET /hotels/{hotelId}/stay-declarations` | `M07-F01-VIEW` | Khoảng ngày đến, trạng thái, loại khách, hiện hết hạn, từ khoá, đã hoàn tác, trang | Từ chối theo INV-05 khi `HotelId` sai | - | Mặc định ngày đến bằng ngày hệ thống; không hiện hồ sơ có `ErasureRequestedAt` (BR-M07-099) (BR-M07-021, 099; 04_F01) |
| `GET /hotels/{hotelId}/stay-declarations/{id}` | `M07-F01-VIEW` | Mã hồ sơ | Như trên | - | Mọi cột trừ `Id`, `HotelId`, kèm số phòng, `BookingReference` (BR-M07-022; 04_F01) |
| `GET /hotels/{hotelId}/stay-declarations/exportable` | `M07-F02-VIEW` | Bộ lọc ngày đến, loại khách | Như trên | - | Hồ sơ Sẵn sàng hoặc Đã xuất có `MissingCodes` rỗng (BR-M07-024; 04_F02) |
| `GET /hotels/{hotelId}/stay-declaration-exports` | `M07-F02-VIEW` | Trang | Như trên | - | Tự chuyển lô `Result` 0 quá 15 phút sang 3 (BR-M07-030; 04_F02) |
| `GET /hotels/{hotelId}/stay-declarations/pending` | `M07-F03-VIEW` | Trạng thái, mã lô | Như trên | - | Chờ xử lý gồm Đã xuất và Lỗi (04_F03) |
| `GET /hotels/{hotelId}/stay-declarations/overdue` | `M07-F04-VIEW` | Tình trạng hạn, loại khách, khoảng ngày đến, từ khoá | Như trên | - | Thẻ đếm quá hạn theo loại và dòng thiếu khách (BR-M07-042 đến 045; 04_F04) |
| `GET /hotels/{hotelId}/stay-declaration-settings` | `M07-F05-VIEW` | - | Như trên | - | Kèm ba số tính và danh sách quốc tịch trong nước (BR-M07-046, 069; 04_F05) |
| `GET /hotels/{hotelId}/stay-declarations/cleared` | `M07-F06-VIEW` | Mã khách, khoảng ngày dọn | Như trên | - | Ba thẻ Đã dọn, Chờ dọn, Hết thời hạn lưu (BR-M07-056; 04_F06) |
| `GET /hotels/{hotelId}/stay-guest-list` | `M07-F07-VIEW` | Kiểu lọc ngày, ngày, quốc tịch, trạng thái khai báo, số phòng, cỡ trang | Khoảng quá 31 ngày; từ chối theo INV-05 | - | Số giấy tờ đọc qua VW-18 theo lô tối đa 5.000 mã, không lưu ở máy chủ (BR-M07-074, 075, 077, 078, 080; 04_F07) |
| `GET /hotels/{hotelId}/stay-guest-list/export` | `M07-F07-EXPORT` | Bộ lọc của lần Xem gần nhất | Quá 5.000 dòng hoặc không có dòng thì khoá | - | Trả tệp .xlsx cho người dùng, không lưu (BR-M07-082, 084; 04_F07) |
| `GET /hotels/{hotelId}/stay-guest-list/print` | `M07-F07-PRINT` | Như trên | Như trên | - | Dữ liệu cho bản xem trước in của trình duyệt (BR-M07-083; 04_F07) |
| `GET /hotels/{hotelId}/stay-declarations/vw15` (khung nhìn nội bộ) | VW-15 | `HotelId`, `Status`, `GuestKind`, `Deadline`, khoảng ngày | Từ chối theo INV-05 | - | Cho MOD-15; không có họ tên và số giấy tờ (BR-M07-023; 05_du-lieu.md) |

## 4. Khung nhìn, sự kiện, cổng và kiểm Đóng ngày

### 4.1 Khung nhìn công bố

| Mã VW | Nội dung công bố | Người đọc | Quy tắc | Story |
|---|---|---|---|---|
| VW-15 | Trạng thái SM-07 theo khách và ngày, `Deadline`, `IsPersonalDataCleared`, `ArrivedAt`, `GuestKind`, `NationalityId`, `IsObsolete`, `DeclaredAt`; dạng đếm theo `Status`, `GuestKind` và `Deadline` nhỏ hơn thời điểm xem (số hồ sơ quá hạn) | MOD-15 | BR-M07-023 | F01-09 |

### 4.2 Khung nhìn tiêu thụ

| Mã VW | Chủ | MOD-07 dùng để | Tham số hoặc cột chính | Story |
|---|---|---|---|---|
| VW-01 | MOD-11 | Giá trị mặc định của bộ lọc ngày | Ngày hệ thống | F01-08, F07-01 |
| VW-03 | MOD-06 | Phòng-đơn Checkin và Checkout, `RoomId`, `ActualCheckInTime`, `ActualCheckOutTime`, `StatusDateSystem`; tập kiểm NA-31 | Phân trang (DC-14), khoảng ngày giao | F01-01, F01-07, F04-04, F07-01 |
| VW-04 | MOD-06 | `BookingReference` để hiển thị | Lọc theo `ReservationId` | F01-08 |
| VW-21 | MOD-06 | Khách theo phòng-đơn, `CheckOutTime` riêng, cờ `NoIdDocument` | Lọc theo tập phòng-đơn của nhóm làm mới và khoảng ngày giao | F01-01, F01-03, F07-01 |
| VW-09 | MOD-03 | Họ tên, quốc tịch, `IdentificationType`, `IdDocRevision`, ngày sinh, địa chỉ, giới tính | Kèm `HotelId`; tối đa 100 mã khách mỗi lệnh; nêu danh sách cột mỗi lời gọi | F00-04, F01-01, F07-02 |
| VW-18 | MOD-03 | Số giấy tờ nguyên văn cùng loại giấy tờ | Kèm `HotelId`; tối đa 5.000 mã khách mỗi lệnh; không có mục đích đọc hay mã lý do | F02-03, F07-02 |
| VW-10 | MOD-01 | Quốc tịch, `IsDomestic` | Tra theo `Id`, trả cả bản ghi Ngừng sử dụng | F01-02, F05-03, F07-02 |
| VW-07 | MOD-02 | Số hoặc mã phòng; `Hotel.Name`, `Address`, `TaxCode` cho đầu in; CF-10, CF-12, CF-31 | - | F01-08, F07-02 |

### 4.3 Sự kiện nhận (MOD-07 không phát sự kiện)

| Mã EV | Chiều | Cách xử lý | Payload chính | Story |
|---|---|---|---|---|
| EV-03, EV-04, EV-08, EV-19, EV-20, EV-27, EV-28 | Nhận từ MOD-06 (không đồng bộ) | Làm mới hồ sơ của phòng-đơn trong sự kiện, một lần cho mỗi `BatchId`; luôn đọc lại VW-03, VW-21, VW-09; EV-19 loại `DOI_NO_ID_DOCUMENT` đọc cờ hiện tại, không lấy từ phong bì; EV-27 giữ `Status` | Mã `ReservationRoom`, `RoomId`, `BatchId`, loại | F01-05 |
| EV-25 | Nhận từ MOD-06 | Hồ sơ chưa khai báo `IsObsolete` true; hồ sơ Đã khai báo giữ, ghi `CheckinRevertedAt` và nhãn Cần huỷ khai báo (OQ-M07-012) | Mã `ReservationRoom`, `RoomId`, lý do (không chép), ngày hệ thống | F01-06 |
| EV-29 | Nhận từ MOD-03 | Làm mới hồ sơ của khách trong khách sạn của phong bì | `HotelId`, `CustomerId`, `IdDocRevision`, `ChangedFields`; không có số giấy tờ | F01-05 |
| EV-24 | Nhận từ MOD-03 | Dọn họ tên, số giấy tờ, ghi chú, thông điệp lỗi hồ sơ chưa Đã khai báo; hồ sơ Đã khai báo đánh dấu `ErasureRequestedAt`; xoá file tạm của lô chứa hồ sơ | `HotelId`, mã khách, thời điểm | F06-01 |
| EV-30 | Nhận từ MOD-03 | Đổi `CustomerId` sang khách giữ; xử lý trùng cùng phòng-đơn | `HotelId`, mã khách giữ, mã khách bị gộp | F06-02 |

### 4.4 Cổng, kiểm Đóng ngày và điểm mở rộng

| Mã | Vai trò của MOD-07 | Nội dung | Story |
|---|---|---|---|
| GATE-05, NA-05 | Đăng ký kiểm | `KHAI_BAO_QUA_HAN`, mức Cảnh báo, đếm hồ sơ quá hạn của khách sạn; luôn trả một dòng kể cả khi đạt; cột Rà soát (XF-33) là Không | F04-04 |
| GATE-05, NA-31 | Đăng ký kiểm | `KHAI_BAO_THIEU_HO_SO`, mức Cảnh báo, phòng Checkin chưa có hồ sơ nào; chờ 15 phút kể từ Check-in nếu sự kiện chưa xử lý | F04-04 |
| GATE-06 | Đăng ký kiểm | Chỉ cho sửa ngày hệ thống: `KHAI_BAO_CO_DU_LIEU`, mức Chặn, hồ sơ mang ngày đến từ `FromDate` và `IsObsolete` false, tối đa 200 dòng chi tiết nhóm theo đơn | F01-10 |
| GATE-11 | Đăng ký kiểm | `KHAI_BAO_CHUA_GUI` (Chặn) khi khách còn hồ sơ Sẵn sàng, Đã xuất hoặc Lỗi; `CON_TRONG_THOI_HAN_LUU` khi ẩn danh hoá theo lô | F06-03 |
| CF-04, CF-25, CF-47, CF-12, CF-31, CF-10 | Làm chủ (CF-04, CF-25, CF-47) hoặc đọc | Hạn khai báo, giữ file, thời hạn lưu hồ sơ, ngưỡng tuổi; CF-12 hạn mỗi kiểm, CF-31 hạn cả lần chạy cổng, CF-10 trần phòng-đơn mỗi nhóm làm mới | F05-01, F05-02 |
| Điểm mở rộng | Không có điểm mở rộng đăng ký; gửi trực tiếp tới cổng là điểm mở rộng sau (GAP-11); bộ chuyển đổi định dạng thay theo `FormatCode` | Bộ chuyển đổi mặc định chỉ chạy thử | F02-05 |

## 5. Màn hình và thành phần giao diện

| Chức năng | Màn hoặc hộp thoại | Thành phần chính | Điều kiện hiện và khoá nút | Ghi chú |
|---|---|---|---|---|
| M07-F01 | Danh sách khách cần khai báo | Bộ lọc Từ ngày đến, Đến ngày đến, Trạng thái, Loại khách; công tắc Hiện hồ sơ hết hiệu lực; ô tìm họ tên hoặc mã đặt phòng; bộ lọc Đã hoàn tác; bảng hồ sơ; nút Làm mới dữ liệu; nút Xuất file khai báo; hộp thoại Xem chi tiết; nút Đóng | `M07-F01-VIEW` luôn hiện, chỉ đọc; `M07-F01-REFRESH` khoá khi khoảng ngày đến quá 31 ngày hoặc đang xử lý | Mặc định ngày đến bằng ngày hệ thống; hồ sơ có `ErasureRequestedAt` không hiện (BR-M07-020 đến 022; 04_F01) |
| M07-F02 | Xuất file khai báo | Bộ lọc ngày đến và loại khách; bảng hồ sơ đủ điều kiện (chọn từng dòng, Chọn tất cả theo bộ lọc); nút Xuất file khai báo; hộp thoại xác nhận (số hồ sơ, số lô); nút Hủy; bảng lô đã xuất (kết quả, hạn xoá file, nút Tải file); nút Mở xác nhận đã khai báo | `M07-F02-EXPORT` khoá khi chưa chọn hồ sơ, chọn tay quá 500 hồ sơ hoặc đang xử lý; `M07-F02-DOWNLOAD` khoá khi lô lỗi hoặc file hết hạn hay đã xoá | Nút Mở xác nhận chỉ hiện sau khi xuất xong (BR-M07-024, 025, 031, 068; 04_F02) |
| M07-F03 | Xác nhận, xử lý lỗi và khai báo lại | Bộ lọc Trạng thái (Chờ xử lý, Đã xuất, Lỗi, Đã khai báo) và mã lô; bảng; nút Xác nhận đã khai báo (ô Ghi chú); nút Báo lỗi (ô Lý do cổng từ chối); nút Thử lại; nút Khai báo lại (ô Lý do, dòng nhắc chỉ dùng khi khai báo sai); nút Hủy; nút Mở xuất file | Mọi nút khoá khi chưa chọn hồ sơ hoặc đang xử lý; nút Lưu lỗi khoá khi lý do trống hoặc quá 500 ký tự; Thử lại bị loại với hồ sơ còn `MissingCodes` | Không nhập số giấy tờ vào ô văn bản (BR-M07-096) (BR-M07-035 đến 040, 059, 096; 04_F03) |
| M07-F04 | Nhắc khai báo quá hạn | Bộ lọc Tình trạng hạn (mặc định Quá hạn), Loại khách, khoảng ngày đến, ô tìm; thẻ đếm quá hạn theo loại và thiếu khách; thẻ Phòng đang ở chưa có hồ sơ; bảng sắp theo `Deadline`; nút Mở Làm mới dữ liệu, Mở danh sách khách, Mở xuất file | `M07-F04-VIEW` luôn hiện, chỉ đọc | Chỉ nhắc trong ứng dụng, không qua MOD-14 (BR-M07-044, 045; 04_F04) |
| M07-F05 | Hạn khai báo và thời hạn lưu | Bảng bảy tham số (tên, giá trị hiện hành, mặc định), nút Sửa, ô nhập từng tham số, nút Lưu, nút Hủy, ba số tính, danh sách quốc tịch trong nước chỉ đọc | `M07-F05-VIEW` luôn hiện; `M07-F05-EDIT`: Lưu khoá khi có ô trống hoặc ngoài giới hạn hoặc đang xử lý | Lưu ghi nhật ký giá trị trước và sau (BR-M07-046 đến 049, 069; 04_F05) |
| M07-F06 | Dữ liệu cá nhân khi ẩn danh hoá và gộp khách | Ba thẻ Đã dọn, Chờ dọn khi hết thời hạn lưu, Hết thời hạn lưu; bộ lọc mã khách, khoảng ngày dọn | `M07-F06-VIEW` luôn hiện, chỉ đọc | Phần xử lý EV-24, EV-30 và kiểm GATE-11 không có giao diện (BR-M07-056; 04_F06) |
| M07-F07 | Danh sách khách lưu trú giao cơ quan công an | Kiểu lọc ngày, Ngày lưu trú hoặc Từ ngày và Đến ngày, Quốc tịch, Trạng thái khai báo, Số phòng, cỡ trang 20, 50, 100; bảng mười một cột (STT, họ tên, giới tính, ngày sinh, quốc tịch, loại và số giấy tờ, địa chỉ, số phòng, ngày đến, ngày đi, trạng thái khai báo); dòng Tổng số khách; nút Xem, Đặt lại bộ lọc, Xuất Excel, In | `M07-F07-VIEW`, `M07-F07-EXPORT`, `M07-F07-PRINT` mặc định từ chối; Xuất Excel và In khoá khi chưa Xem, không có dòng hoặc quá 5.000 dòng | Đầu in: tên, địa chỉ, mã số thuế khách sạn, ngày giờ lập, người lập, khoảng ngày (BR-M07-075, 082, 084, 086, 090; 04_F07) |

## 6. Danh sách story

Mã story dạng `ST-M07-Fnn-kk`; `F00` là story dùng chung của module. Cột Quy tắc và AC liên quan là dải mã rút từ cột Quy tắc liên quan của các file `07_nghiem-thu*.md` (giao với danh sách BR của story); khi dải dài hơn giới hạn hiển thị có ghi số mã còn lại.

| Mã story | Tiêu đề | Loại | Phụ thuộc | Kích cỡ | Quy tắc và AC liên quan | Ghi chú rủi ro |
|---|---|---|---|---|---|---|
| `ST-M07-F00-01` | Bốn bảng StayDeclaration, StayDeclarationExport, StayDeclarationHistory, StayDeclarationSetting: cột, HotelId bất biến, chỉ mục duy nhất (HotelId, ReservationRoomId, CustomerId) và tối đa một dòng thiếu khách mỗi phòng-đơn | dữ liệu | MOD-06 (ReservationRoom); MOD-03 (Customer) | L | BR-M07-001,003,005..006; AC-M07-001,003,005..006,039,042,065,075,092..093,103 | Không có thao tác xoá; Status mở rộng chỉ thêm ở cuối (CR-02); cột nội dung khai báo phụ thuộc bộ chuyển đổi |
| `ST-M07-F00-02` | Khung lệnh ghi: RequestId sinh một lần mỗi ý định, so sánh-rồi-ghi theo Status mong đợi, nhật ký không chứa số giấy tờ | lệnh | nền tảng CommandRequest; adapter core | M | BR-M07-002,004,006,009; AC-M07-002,004,006,009,024,039,042,071,101,103,108,136 | ERR-STATE; số giấy tờ không vào nhật ký, lịch sử, thông điệp lỗi và tên file |
| `ST-M07-F00-03` | Bộ nhận sự kiện không đồng bộ: chống lặp theo EventId, gom các sự kiện cùng BatchId, bỏ qua phong bì thiếu trường và ghi dòng lỗi | sự kiện | nền tảng EventInbox | M | BR-M07-007,019,061; AC-M07-007,021,062,065,068,089,125,132,137,140 | Giao ít nhất một lần; không tin nội dung payload, luôn đọc lại VW-03, VW-21, VW-09 (BR-M07-007) |
| `ST-M07-F00-04` | Bộ nối đọc VW-01, VW-03, VW-04, VW-07, VW-09, VW-10, VW-18 và VW-21: chia lô 100 mã khách, nêu danh sách cột mỗi lời gọi | khung nhìn | MOD-01, MOD-02, MOD-03, MOD-06, MOD-11 | M | BR-M07-003,100,102; AC-M07-003,065,068,132..134,138..139 | Mọi lời gọi kèm HotelId của hồ sơ; VW-18 tối đa 5.000 mã mỗi lệnh |
| `ST-M07-F00-05` | Đăng ký 17 mã hành động; ba mã của M07-F07 mặc định từ chối; ba mã nhạy cảm của xuất, tải file và khai báo lại | lệnh | adapter core; phụ lục mã hành động | S | BR-M07-025,059,086; AC-M07-027,034,061,071..072,074,082,109,127,131 | M07-F02-EXPORT, M07-F02-DOWNLOAD, M07-F03-REDECLARE ghi lý do và nhật ký (OQ-M07-035) |
| `ST-M07-F01-01` | Làm mới hồ sơ của một nhóm phòng-đơn (LF-M07-01, TX-17): tạo dòng cho mỗi khách đang gán và một dòng thiếu khách khi chưa có khách | lệnh | F00-01, F00-04 | L | BR-M07-010..013,072; AC-M07-004..005,010..013,060,065,067,092,138 | Phòng-đơn Checkin hoặc Checkout; khoá chia sẻ Customer; mốc đến là ActualCheckInTime |
| `ST-M07-F01-02` | Đánh giá MissingCodes, GuestKind, Status theo SM-07 và tăng ContentVersion khi đổi cột có trong file | lệnh | F01-01; MOD-01 VW-10 | L | BR-M07-014..017,087..088; AC-M07-014..019,037,041,059,069..070,080,083,110..112,115,117,126,136 | GuestKind tính ra không lưu; khách trong nước theo Nationality.IsDomestic; OQ-M07-001 bộ chuyển đổi định nghĩa mã thiếu |
| `ST-M07-F01-03` | Miễn số giấy tờ theo tuổi (CF-47) cho khách tick Không có giấy tờ; lời nhắc nhập ngày sinh | lệnh | F01-02; MOD-06 VW-21 | M | BR-M07-089,094,097,101; AC-M07-083,112,115..116,125..126,134,138,140..141 | Mặc định 12 tuổi từ 0.4.46; không có ngày sinh thì Chưa đủ nhưng không tính quá hạn sau Check-out |
| `ST-M07-F01-04` | Hồ sơ đã dọn dữ liệu cá nhân bị đóng băng: làm mới bỏ qua, danh sách hiện họ tên ĐÃ ẨN DANH | lệnh | F01-01 | S | BR-M07-018; AC-M07-020,068,074 | Phối hợp với F06-01 |
| `ST-M07-F01-05` | Bộ nhận EV-03, EV-04, EV-08, EV-19 (kể cả DOI_NO_ID_DOCUMENT), EV-20, EV-27, EV-28 và EV-29 để làm mới hồ sơ | sự kiện | F01-01, F00-03; MOD-06; MOD-03 EV-29 | L | BR-M07-019,060..062,097; AC-M07-007,021,065,068,070,073,117,125..126,140 | Một lần cho mỗi BatchId; EV-27 không đổi Status; cờ NoIdDocument đọc lại từ VW-21, không lấy từ phong bì |
| `ST-M07-F01-06` | Bộ nhận EV-25: đánh dấu IsObsolete cho hồ sơ chưa khai báo, giữ hồ sơ Đã khai báo kèm CheckinRevertedAt và nhãn Cần huỷ khai báo | sự kiện | F01-01, F00-03; MOD-06 F10-02 | M | BR-M07-057..058; AC-M07-060..062 | OQ-M07-012: xử lý ngoài hệ thống, chờ pháp chế; EV-28 xử lý như EV-25 |
| `ST-M07-F01-07` | Nút Làm mới dữ liệu cho khoảng ngày đến tối đa 31 ngày, đọc VW-03 phân trang, mỗi đơn một nhóm | lệnh | F01-01 | M | BR-M07-020; AC-M07-022,089,132 | Nhóm lỗi ghi mã và bỏ qua, nhóm khác tiếp tục; CF-10 là trần phòng-đơn mỗi nhóm |
| `ST-M07-F01-08` | Truy vấn danh sách hồ sơ với bộ lọc ngày đến, trạng thái, loại khách, hiện hết hạn, tìm; hộp thoại xem chi tiết | khung nhìn | F01-02 | M | BR-M07-021..022; AC-M07-003,023..024,061 | Mặc định lọc theo ngày hệ thống (VW-01); phân trang tối đa 100 dòng |
| `ST-M07-F01-09` | VW-15 công bố cho MOD-15: trạng thái, Deadline, IsPersonalDataCleared và dạng đếm theo Status, GuestKind, quá hạn | khung nhìn | F01-02, F04-01 | S | BR-M07-023; AC-M07-025 | Không kèm họ tên hay số giấy tờ |
| `ST-M07-F01-10` | Đăng ký kiểm GATE-06 cho sửa ngày hệ thống: chặn khi còn hồ sơ khai báo từ FromDate (KHAI_BAO_CO_DU_LIEU) | sự kiện | F01-01; MOD-11 GATE-06 | M | BR-M07-065; AC-M07-079,135 | Hồ sơ có ErasureRequestedAt vẫn tính (OQ-M07-038); tối đa 200 dòng chi tiết nhóm theo đơn |
| `ST-M07-F01-11` | Giao diện danh sách khách cần khai báo: bộ lọc, bảng, hộp thoại chi tiết, nút Làm mới và Xuất file | giao diện | F01-07, F01-08 | M | BR-M07-021..022; AC-M07-003,023..024,061 | Không hiện hồ sơ có ErasureRequestedAt (BR-M07-099) |
| `ST-M07-F01-12` | Kiểm thử làm mới: từng sự kiện, gom BatchId, dòng thiếu khách, miễn tuổi, hoàn tác Check-in, Check-out, đổi phòng, đổi giấy tờ | kiểm thử | F01-01 đến F01-11 | L | toàn bộ AC của file 07_nghiem-thu_F01.md (53 mã) | Dựng chuỗi sự kiện giao lặp và đảo thứ tự |
| `ST-M07-F02-01` | Chọn hồ sơ đủ điều kiện xuất: Sẵn sàng hoặc Đã xuất, MissingCodes rỗng, tối đa 500 hồ sơ chọn tay; Chọn tất cả theo bộ lọc | khung nhìn | F01-02 | M | BR-M07-024,068; AC-M07-026,082,118 | Chọn tất cả theo bộ lọc quá 500 hồ sơ thì chia lô 500, chạy lần lượt, một lô lỗi không dừng lô sau (BR-M07-068) |
| `ST-M07-F02-02` | Giao dịch A của lệnh Xuất: ghi lô Result 0 và đặt hồ sơ Sẵn sàng sang Đã xuất, ExportedContentVersion, lịch sử | lệnh | F02-01, F00-02 | L | BR-M07-025..026,031; AC-M07-009,027..029,033..034,082 | Mã nhạy cảm EXPORT; RequestId duy nhất theo (HotelId, RequestId) |
| `ST-M07-F02-03` | Giao dịch B: đọc số giấy tờ qua VW-18 cho hồ sơ có CustomerId, trừ hồ sơ được miễn theo tuổi | lệnh | F02-02, F00-04; MOD-03 VW-18 | M | BR-M07-027; AC-M07-029,114,118 | Đọc ngoài giao dịch A; khách đã ẩn danh hoá không còn số |
| `ST-M07-F02-04` | Giao dịch C: dựng file bằng bộ chuyển đổi, ghi file tạm, lỗi thì hồ sơ về Lỗi kèm ErrorCode, Result 1, 2 hoặc 3 | lệnh | F02-02, F02-03, F02-05 | L | BR-M07-030..031; AC-M07-029,032..033 | LOI_TAO_FILE; Result 2 là thành công một phần; không chứa dữ liệu cá nhân trong ErrorMessage |
| `ST-M07-F02-05` | Bộ chuyển đổi định dạng theo FormatCode: bộ mặc định chạy thử xuất XML UTF-8 với tên phần tử tạm | lệnh | F02-03 | M | BR-M07-016,028; AC-M07-008,030,114,118,142 | OQ-M07-001 chặn: chưa có lược đồ cổng; thiết kế giao diện bộ chuyển đổi để thay không sửa luồng |
| `ST-M07-F02-06` | File tạm ngoài cơ sở dữ liệu, tên KhaiBaoLuuTru_HotelId_ngàygiờ, hạn ExportFileRetentionHours, tác vụ xoá, nút Tải file | lệnh | F02-04, F00-05 | M | BR-M07-029,031; AC-M07-029,031,033,123,142 | Mã DOWNLOAD nhạy cảm; xoá sớm khi nhận EV-24 (F06-01); khoá nút khi file hết hạn |
| `ST-M07-F02-07` | Xuất lại hồ sơ Đã xuất khi file hết hạn hoặc cần lô mới, giữ Status | lệnh | F02-02 | S | BR-M07-033..034; AC-M07-035..036 | Xuất file không đặt Đã khai báo; chỉ xác nhận ở F03 mới đặt |
| `ST-M07-F02-08` | Giao diện xuất file: bảng hồ sơ đủ điều kiện, hộp thoại xác nhận số hồ sơ và số lô, bảng lô đã xuất | giao diện | F02-01, F02-02, F02-06 | M | BR-M07-024..025,068; AC-M07-026..027,034,082,118 | Nút Xuất khoá khi chưa chọn hoặc chọn quá 500 hồ sơ |
| `ST-M07-F02-09` | Kiểm thử xuất file: lô một phần, lỗi dựng file, xuất lại, hết hạn file, hai người cùng xuất một hồ sơ, EV-24 giữa lúc xuất | kiểm thử | F02-01 đến F02-08 | M | toàn bộ AC của file 07_nghiem-thu_F02.md (18 mã) | Phủ đồng thời giữa giao dịch A và B |
| `ST-M07-F03-01` | Lệnh Xác nhận đã khai báo: chỉ hồ sơ Đã xuất, MissingCodes rỗng, ExportedContentVersion khớp; mỗi hồ sơ xử lý độc lập | lệnh | F00-02, F02-02 | M | BR-M07-035..037,040; AC-M07-038..039,042,072 | Không có đường tắt tới Đã khai báo; hồ sơ đổi dữ liệu sau khi xuất bị loại kèm lý do |
| `ST-M07-F03-02` | Lệnh Báo lỗi (CONG_TU_CHOI) và Thử lại cho hồ sơ Lỗi có MissingCodes rỗng | lệnh | F03-01 | M | BR-M07-038..039; AC-M07-040 | Lý do cổng từ chối bắt buộc, tối đa 500 ký tự, không chứa số giấy tờ |
| `ST-M07-F03-03` | Lệnh Khai báo lại cho hồ sơ Đã khai báo: lý do bắt buộc, nhật ký, đưa về Sẵn sàng | lệnh | F03-01 | M | BR-M07-059; AC-M07-071..072 | Mã nhạy cảm REDECLARE; chỉ dùng khi khai báo sai |
| `ST-M07-F03-04` | Kiểm các ô văn bản tự do không nhận chuỗi giống số giấy tờ (Note, ErrorMessage, lý do khai báo lại) | lệnh | F03-01 | S | BR-M07-096; AC-M07-124 | OQ-M07-034: chỉ là vệ sinh nhập liệu, không phải che |
| `ST-M07-F03-05` | Giao diện bảng Chờ xử lý và bốn hộp thoại Xác nhận, Báo lỗi, Thử lại, Khai báo lại | giao diện | F03-01 đến F03-04 | M | BR-M07-035..039; AC-M07-038..040,072 | Nút khoá khi chưa chọn hồ sơ hoặc đang xử lý |
| `ST-M07-F03-06` | Kiểm thử xác nhận và xử lý lỗi: chọn nhiều hồ sơ, hồ sơ đổi dữ liệu giữa chừng, ERR-STATE, khai báo lại | kiểm thử | F03-01 đến F03-05 | M | toàn bộ AC của file 07_nghiem-thu_F03.md (8 mã) | Hai lễ tân cùng xác nhận một hồ sơ |
| `ST-M07-F04-01` | Tính Deadline theo CF-04: khách trong nước trước giờ cắt cùng ngày hoặc sáng hôm sau, khách nước ngoài theo số giờ, dòng thiếu khách, hạn chưa xác định | lệnh | F01-02; F05-01 | L | BR-M07-041,043; AC-M07-043..044,046,063..064,066 | Giờ UTC+7; GuestKind trống khi VW-10 không trả quốc tịch; OQ-M07-002 mặc định chờ pháp chế |
| `ST-M07-F04-02` | Điều kiện quá hạn và không tính quá hạn cho khách miễn tuổi sau Check-out | lệnh | F04-01, F01-03 | M | BR-M07-042,095; AC-M07-044..045,063..064,066,119 | IsObsolete và IsPersonalDataCleared loại khỏi nhóm quá hạn |
| `ST-M07-F04-03` | Truy vấn nhắc: bộ lọc Tình trạng hạn, thẻ đếm theo loại khách, phòng đang ở chưa có hồ sơ, sắp theo Deadline | khung nhìn | F04-02 | M | BR-M07-044..045; AC-M07-044,047..048,078 | Phòng Checkin không có dòng StayDeclaration nào là điểm vá lưới an toàn (OQ-M07-031) |
| `ST-M07-F04-04` | Đăng ký NA-05 và NA-31 vào GATE-05: mức Cảnh báo, luôn trả một dòng, tối đa 200 dòng chi tiết, FixLink, chạy song song, CF-12 và CF-31 | sự kiện | F04-02; MOD-11 GATE-05 | L | BR-M07-064,070..071; AC-M07-078,084..088,090..091,119 | Cột Rà soát của hai kiểm là Không; kiểm quá hạn bị ghi vướng QUA_THOI_GIAN |
| `ST-M07-F04-05` | Giao diện màn Nhắc khai báo quá hạn: thẻ đếm, bộ lọc, bảng, nút Mở danh sách, Mở xuất file, Làm mới | giao diện | F04-03 | M | BR-M07-044..045; AC-M07-044,047..048,078 | Chỉ nhắc trong ứng dụng, không đi qua MOD-14 |
| `ST-M07-F04-06` | Kiểm thử nhắc quá hạn và hai kiểm đóng ngày: ranh 23:00, qua nửa đêm, dòng thiếu khách, 200 vướng | kiểm thử | F04-01 đến F04-05 | M | toàn bộ AC của file 07_nghiem-thu_F04.md (18 mã) | Ví dụ số: đến 23:30 hạn 08:00 hôm sau |
| `ST-M07-F05-01` | Bảng StayDeclarationSetting, giá trị mặc định khi khách sạn chưa có dòng | dữ liệu | F00-01 | S | BR-M07-046; AC-M07-049,081,120 | CF-04 4 giờ giữ file, CF-25 10 năm, CF-47 12 tuổi |
| `ST-M07-F05-02` | Lệnh lưu bảy tham số: kiểm biên, giờ sáng hôm sau sớm hơn giờ trong ngày, FormatCode trong bộ đã cài, nhật ký trước và sau | lệnh | F05-01, F00-02 | M | BR-M07-047..049,091..093; AC-M07-050..052,081,120..122 | Đổi hạn giữ file chỉ áp cho lô tạo sau |
| `ST-M07-F05-03` | Ba số tính: số khách Việt Nam, nước ngoài, chưa xác định; danh sách quốc tịch trong nước hiện chỉ đọc | khung nhìn | F05-01; MOD-01 VW-10 | S | BR-M07-069 | Hiện lúc mở màn hình |
| `ST-M07-F05-04` | Giao diện bảng bảy tham số, sửa và hủy | giao diện | F05-02, F05-03 | S | BR-M07-046..047; AC-M07-049..050,081,120..121 | Nút Lưu khoá khi ô trống hoặc ngoài giới hạn |
| `ST-M07-F05-05` | Kiểm thử cấu hình: biên từng tham số, đổi giờ giữa chừng, nhật ký | kiểm thử | F05-01 đến F05-04 | S | toàn bộ AC của file 07_nghiem-thu_F05.md (8 mã) | - |
| `ST-M07-F06-01` | Bộ nhận EV-24: dọn họ tên, số giấy tờ, ghi chú, thông điệp lỗi của hồ sơ chưa Đã khai báo; hồ sơ Đã khai báo đánh dấu ErasureRequestedAt; xoá file tạm | sự kiện | F00-03, F02-06; MOD-03 EV-24 | L | BR-M07-050..051,055; AC-M07-053..054,058,131 | Kèm HotelId; không sửa dữ liệu khách hay bản sao ở module khác |
| `ST-M07-F06-02` | Bộ nhận EV-30: đổi CustomerId sang khách giữ, xử lý trùng cùng phòng-đơn | sự kiện | F00-03; MOD-03 EV-30 | M | BR-M07-063; AC-M07-076,128..130,137 | Hồ sơ Đã khai báo giữ Status |
| `ST-M07-F06-03` | Đăng ký kiểm GATE-11: khách còn hồ sơ Sẵn sàng, Đã xuất hoặc Lỗi thì chặn; ẩn danh hoá theo lô thêm kiểm CON_TRONG_THOI_HAN_LUU | sự kiện | F01-02; MOD-03 GATE-11 | M | BR-M07-052..053,066; AC-M07-055..056,077 | Chưa đủ không chặn; truy vấn kèm HotelId của khách |
| `ST-M07-F06-04` | Tác vụ nền dọn hồ sơ Đã khai báo hết thời hạn lưu CF-25, chạy ít nhất mỗi 24 giờ, lặp lại được | lệnh | F00-01, F05-01 | L | BR-M07-054,067; AC-M07-057,075,130 | OQ-M07-009 và OQ-M07-033 giữ nguyên văn tới hết CF-25; không xoá dòng |
| `ST-M07-F06-05` | Màn xem ba thẻ Đã dọn, Chờ dọn, Hết thời hạn lưu; hồ sơ ErasureRequestedAt không hiện ở ba màn thường | khung nhìn | F06-01, F06-04 | M | BR-M07-056,099; AC-M07-058,131 | OQ-M07-036: truy xuất ngoài phần mềm |
| `ST-M07-F06-06` | Kiểm thử dữ liệu cá nhân: ẩn danh hoá giữa lúc xuất, gộp khách, tác vụ nền chạy lặp, GATE-11 | kiểm thử | F06-01 đến F06-05 | M | toàn bộ AC của file 07_nghiem-thu_F06.md (14 mã) | Phủ EV-24 đến sau EV-30 |
| `ST-M07-F07-01` | Truy vấn danh sách khách lưu trú: mỗi cặp (phòng-đơn Checkin hoặc Checkout, khách đang gán), kiểu lọc một ngày hoặc khoảng ngày, trang 20, 50, 100, STT liên tục | khung nhìn | F00-04; MOD-06 VW-03, VW-21 | L | BR-M07-074..075; AC-M07-094..097 | Quy ước khoảng [ngày nhận, ngày trả) (OQ-M07-027); khoảng ngày tối đa 31 ngày (BR-M07-075) |
| `ST-M07-F07-02` | Ghép cột từ khung nhìn: họ tên, giới tính, ngày sinh, quốc tịch, địa chỉ, loại và số giấy tờ qua VW-18 theo lô tối đa 5.000, số phòng | khung nhìn | F07-01; MOD-03 VW-09, VW-18; MOD-01 VW-10 | L | BR-M07-077..078,080,090; AC-M07-099..101,103..104,113,133,139 | Số giấy tờ nguyên văn (D90); khách ẩn danh hoá hiện ĐÃ ẨN DANH (OQ-M07-024) |
| `ST-M07-F07-03` | Nhãn trạng thái khai báo đối chiếu StayDeclaration và bộ lọc quốc tịch, trạng thái, số phòng | khung nhìn | F07-01, F01-01 | M | BR-M07-076; AC-M07-098 | Chưa có hồ sơ thì nhãn Chưa có hồ sơ; không tạo hồ sơ |
| `ST-M07-F07-04` | Xuất Excel .xlsx đúng bộ lọc của lần Xem gần nhất, không phân trang, từ 1 đến 5.000 dòng | lệnh | F07-02 | M | BR-M07-082,084; AC-M07-105,107 | OQ-M07-022 trần 5.000; mã EXPORT mặc định từ chối; ghi nhật ký |
| `ST-M07-F07-05` | In bằng bản xem trước in của trình duyệt, đầu in khách sạn, ngày giờ lập, người lập, Tổng số khách | giao diện | F07-02 | S | BR-M07-083; AC-M07-106 | Không dựng PDF ở máy chủ |
| `ST-M07-F07-06` | Nhật ký thao tác cho Xem, Xuất Excel, In (không ghi khi đổi trang) | lệnh | F07-01; adapter core | S | BR-M07-085; AC-M07-108 | Nhật ký thao tác không chứa họ tên hay số giấy tờ (BR-M07-002, 004); nội dung nhật ký theo BR-M07-085 |
| `ST-M07-F07-07` | Chức năng chỉ đọc: không ghi bốn bảng MOD-07 và không thêm bảng hay cột; ba mã hành động mặc định từ chối | lệnh | F00-05 | S | BR-M07-073,086,098; AC-M07-093,101,104..105,109,127 | OQ-M07-035 giữ mã nhạy cảm của xuất file |
| `ST-M07-F07-08` | Giao diện danh sách giao cơ quan công an: bộ lọc, bảng, phân trang, Xuất Excel, In, Đặt lại | giao diện | F07-01 đến F07-06 | M | BR-M07-075,084; AC-M07-096..097,107 | Khoá Xuất và In khi không có dòng hoặc quá 5.000 dòng |
| `ST-M07-F07-09` | Kiểm thử danh sách giao công an: một ngày và khoảng ngày, khách ẩn danh hoá, trẻ em không giấy tờ, trần 5.000, ba mã mặc định từ chối | kiểm thử | F07-01 đến F07-08 | M | toàn bộ AC của file 07_nghiem-thu_F07.md (20 mã) | Dữ liệu 5.001 dòng cho biên trần |

## 7. Nhóm kiểm thử khó phải có

| Nhóm | Tình huống bắt buộc | Dải AC | Story |
|---|---|---|---|
| Quyền khách sạn và khách cùng khách sạn | Gọi thẳng API với hồ sơ hoặc lô của khách sạn khác: từ chối; hồ sơ trỏ khách khác `HotelId` bị từ chối lúc ghi; truy vấn theo mã khách khi xử lý EV-24, EV-29, EV-30 và GATE-11 luôn kèm `HotelId` | AC-M07-001,092..093,103 | F00-02, F01-12 |
| Làm mới từ sự kiện giao lặp | Cùng sự kiện giao hai lần xử lý một lần theo `EventId`; hai sự kiện cùng `BatchId` làm mới một lần; phong bì thiếu trường không xử lý; sự kiện đến đảo thứ tự vẫn đọc lại dữ liệu mới nhất | AC-M07-007,021,060..062,065,068,070,073,117,140 | F00-03, F01-05, F01-12 |
| Hạn khai báo | Ví dụ số: khách Việt Nam đến 22:30 hạn 23:00 cùng ngày; đến 23:30 hạn 08:00 hôm sau; khách nước ngoài đến 10:00 hạn 22:00; dòng thiếu khách lấy hạn chặt hơn; GuestKind không xác định thì chưa xác định hạn | AC-M07-017,043..046,063..067,081,083,119 | F04-01, F04-06 |
| Miễn giấy tờ theo tuổi | Khách tick Không có giấy tờ dưới 12 tuổi thì không sinh `THIEU_GIAY_TO`; không có ngày sinh hoặc từ 12 tuổi trở lên thì Chưa đủ và không tính quá hạn sau Check-out; đổi cờ sau Check-in qua EV-19; đổi ngưỡng ở cấu hình | AC-M07-083,112,115..116,118..119,125..126,134,138,140..141 | F01-03, F04-02 |
| Xuất file nhiều bước | Ba giao dịch A, B, C: số giấy tờ chỉ đọc sau khi A commit; một khách đã ẩn danh hoá giữa A và B thì hồ sơ Lỗi `KHONG_DOC_DUOC_GIAY_TO`; lỗi dựng file chuyển cả lô sang Lỗi; Chọn tất cả quá 500 chia lô 500 (ví dụ 1.200 hồ sơ thành 500, 500, 200), một lô lỗi không dừng lô sau; gửi lại cùng `RequestId` | AC-M07-008..009,026..035,082,112,114..115,118,122..123,136,142 | F02-02, F02-03, F02-04, F02-09 |
| Xác nhận và ERR-STATE | Hai lễ tân cùng xác nhận một hồ sơ; hồ sơ đổi dữ liệu sau khi xuất bị loại kèm lý do; chọn nhiều hồ sơ thì mỗi hồ sơ độc lập; không có đường tắt tới Đã khai báo | AC-M07-037..039,042,072 | F03-01, F03-06 |
| Ẩn danh hoá và dọn dữ liệu | EV-24 dọn hồ sơ chưa khai báo và xoá file tạm; hồ sơ Đã khai báo giữ nguyên tới hết CF-25 rồi tác vụ nền dọn; chạy lặp tác vụ nền không hỏng; EV-30 gộp khách đổi `CustomerId`; EV-24 đến sau EV-30 | AC-M07-053..054,057..058,072,074..075,077,130..131,135 | F06-01, F06-02, F06-04, F06-06 |
| Cổng đóng ngày | NA-05 và NA-31 mức Cảnh báo, luôn trả một dòng, tối đa 200 dòng chi tiết; GATE-06 chặn khi còn hồ sơ từ `FromDate`; GATE-11 chặn ẩn danh hoá khi còn hồ sơ Sẵn sàng, Đã xuất, Lỗi | AC-M07-078..079,084..091,119,135 | F04-04, F01-10, F06-03 |
| Dòng thiếu khách | Phòng-đơn Checkin chưa có khách tạo một dòng thiếu khách; tối đa một dòng mỗi phòng-đơn; tạo dòng khách thật thì dòng thiếu khách hết hiệu lực | AC-M07-012,066 | F01-01, F01-12 |
| Danh sách giao công an | Hai đầu khoảng tính cả; phòng-đơn trả phòng sáng ngày D theo quy ước VW-03; trẻ em không giấy tờ hiện dòng; khách ẩn danh hoá hiện ĐÃ ẨN DANH; trần 5.000 dòng cho phép và 5.001 bị chặn; Xuất và In dùng bộ lọc của lần Xem gần nhất | AC-M07-094..097,100..101,103..104,105,107,108,113,127,133,139 | F07-01, F07-04, F07-09 |
| Cấu hình | Biên từng tham số (1 và 72 giờ, 0 và 18 tuổi), giờ sáng hôm sau không sớm hơn giờ trong ngày bị chặn, đổi hạn giữ file chỉ áp cho lô sau | AC-M07-049..051,059,081,116,120..122,141 | F05-02, F05-05 |
| Số giấy tờ không lọt vào nơi cấm | Số giấy tờ không có trong lịch sử, lô, thông điệp lỗi, tên file, VW-15 và nhật ký thao tác; ô văn bản tự do cảnh báo không nhập số | AC-M07-004,024,101,103,108,124,136 | F00-02, F03-04 |

## 8. Điểm mở chặn việc cài và giả định tạm

### 8.1 Điểm mở của SRS ảnh hưởng thiết kế

Điểm mở nặng nhất là OQ-M07-001 (định dạng file của cổng). Các điểm còn lại có mặc định đã áp trong quy tắc.

| Mã OQ | Điều chưa chắc | Ảnh hưởng đến story | Mặc định đề xuất để cài | Mức |
|---|---|---|---|---|
| OQ-M07-001 | Định dạng file của cổng: người vận hành xác nhận XML gửi cổng công an khu vực nhưng chưa có lược đồ hay file mẫu | F02-04, F02-05 | Bộ chuyển đổi mặc định ghi tệp XML UTF-8 với tên phần tử tạm, chỉ để chạy thử; giao diện bộ chuyển đổi tách theo `FormatCode` để thay khi có lược đồ | Chặn một phần: không dùng cho khai báo thật khi chưa có lược đồ |
| OQ-M07-002 | Hạn khai báo (23:00, 08:00 hôm sau, 12 giờ) và thời gian giữ file | F04-01, F05-02 | Dùng mặc định CF-04 và CF-25 của hợp đồng | Không chặn; chờ pháp chế (GAP-31) |
| OQ-M07-007 | Khách không có giấy tờ kẹt ở Chưa đủ | F01-03 | Đã áp theo D89 và PC-2: khách tick Không có giấy tờ dưới ngưỡng tuổi được miễn | Không chặn |
| OQ-M07-009 | Dọn hồ sơ Đã khai báo khi ẩn danh hoá | F06-01, F06-04 | Hồ sơ Đã khai báo giữ nguyên văn tới hết CF-25 (đánh dấu `ErasureRequestedAt`), tác vụ nền dọn; hồ sơ chưa khai báo dọn ngay | Không chặn; chờ pháp chế |
| OQ-M07-012 | Hoàn tác Check-in sau khi hồ sơ Đã khai báo: có phải huỷ khai báo với công an | F01-06 | Giữ hồ sơ, ghi chú Cần huỷ khai báo, xử lý thủ công ngoài hệ thống | Không chặn |
| OQ-M07-020 | Mẫu danh sách khách của công an địa phương (cột, thứ tự) | F07-02, F07-04 | Giữ mười một cột của BR-M07-082 theo thứ tự đó | Không chặn |
| OQ-M07-022 | Trần 5.000 dòng mỗi lần xuất | F07-01, F07-04 | Hằng số 5.000; vượt thì thu hẹp bộ lọc | Không chặn |
| OQ-M07-023, 024 | Dòng của trẻ em không giấy tờ và khách đã ẩn danh hoá trong danh sách giao công an | F07-02 | Vẫn hiện dòng; "Không có giấy tờ" khi tick, "ĐÃ ẨN DANH" ở họ tên | Không chặn |
| OQ-M07-025 | Địa chỉ thường trú và tạm trú | F07-02 | Cột Địa chỉ lấy `Address`; MOD-03 thêm cột khi pháp chế đòi | Không chặn |
| OQ-M07-027 | Khách trả phòng sáng ngày D có trong danh sách ngày D | F07-01 | Theo VW-03: chọn khoảng ngày gồm ngày D trừ 1 để thấy khách vừa trả | Không chặn |
| OQ-M07-028 | Phòng-đơn đã Check-in chưa gán khách có dòng "Chưa có khách" trong danh sách giao công an | F07-01 | Không có dòng; nhắc ở M07-F04 | Không chặn |
| OQ-M07-031 | MOD-06 có cho gỡ khách cuối khỏi phòng-đơn Checkin | F01-01 | Giữ dòng thiếu khách làm lưới an toàn; khớp OQ-M06-054 | Không chặn |
| OQ-M07-032 | Tắt cờ Không có giấy tờ sau khi hồ sơ đã Đã xuất hoặc Đã khai báo | F01-03 | Cờ không làm `ContentVersion` tăng (BR-M07-089); số giấy tờ nhập mới thì EV-29 làm tăng | Không chặn |
| OQ-M07-033, 034, 035, 036 | Thời hạn lưu số giấy tờ nguyên văn; cảnh báo ô văn bản tự do; coi xuất và tải file là nhạy cảm; truy xuất hồ sơ có `ErasureRequestedAt` | F06-04, F03-04, F00-05, F06-05 | Giữ tới hết CF-25; giữ cảnh báo; giữ hai mã nhạy cảm; truy xuất ngoài phần mềm | Không chặn; chờ người dùng xem |
| OQ-M07-038 | Hồ sơ có `ErasureRequestedAt` vẫn tính vào GATE-06 | F01-10 | Chấp nhận có điều kiện (0.4.45); XF-31 chỉ dùng khi chưa có dữ liệu nghiệp vụ | Không chặn |

### 8.2 Mâu thuẫn, chỗ lạ và việc cần thoả thuận giữa các module

Mỗi dòng một điều; không sửa SRS, chỉ ghi để người duyệt xử lý.

| Mã | Điều phát hiện | Nơi nêu trong SRS | Đề nghị |
|---|---|---|---|
| M07-D1 | `05_du-lieu.md` chỉ nêu khoá, tham chiếu và ràng buộc của bốn bảng; tên cột, kiểu và độ dài nằm rải ở bảng Trường dữ liệu của `04_F01`, `04_F02`, `04_F05` | `05_du-lieu.md`; `04_F01` mục Trường dữ liệu | Mục 2 của file này đã tổng hợp; người duyệt nên đối chiếu một lần khi tạo lược đồ cơ sở dữ liệu |
| M07-D2 | Hai thang ngày: ngày đến của hồ sơ là ngày đồng hồ UTC+7 của `ArrivedAt` (BR-M07-003), nhưng GATE-06 so với `FromDate` là ngày hệ thống (VW-01) và bộ lọc mặc định của M07-F01 và M07-F07 là ngày hệ thống; khi ngày hệ thống trễ hơn ngày đồng hồ, kết quả các màn có thể lệch | BR-M07-003, BR-M07-065, BR-M07-075 | Cần ví dụ số xác nhận trước khi cài F01-10 và F07-01 (ví dụ ngày hệ thống 18 còn ngày đồng hồ 19) |
| M07-D3 | Số giấy tờ nguyên văn nằm ở cột `IdentificationCard` nhưng BR-M07-002 và BR-M07-004 cấm có trong nhật ký thao tác; SRS không nói nhật ký trước và sau tự động của core (nếu core ghi theo bảng) có chép cột này không | BR-M07-002, BR-M07-004, D90 | Hỏi core: loại cột `IdentificationCard` khỏi nhật ký trước và sau của bảng `StayDeclaration`, hoặc ghi rõ đây là điều chấp nhận được |
| M07-D4 | Hồ sơ có `ErasureRequestedAt` không hiện ở ba màn nhưng vẫn chặn sửa ngày hệ thống (GATE-06): người dùng bị chặn bởi hồ sơ không thấy | BR-M07-065, BR-M07-099, OQ-M07-038 | Đã chấp nhận có điều kiện; khi cài, kèm hướng dẫn vận hành như hợp đồng 0.4.45 |
| M07-D5 | Cùng một câu hỏi về gỡ khách cuối hai nơi mở, mặc định khác nhau (MOD-06 cấm, MOD-07 giữ lưới an toàn) | OQ-M07-031, OQ-M06-054 | Chốt một lần; nếu MOD-06 cấm thì dòng thiếu khách vẫn cần cho dữ liệu cũ |
| M07-D6 | Nhiều OQ vẫn ghi mở dù mặc định đã áp trong BR và AC (ví dụ OQ-M07-007, 022, 023, 024, 025, 027, 028) | `08_diem-mo.md` | Người duyệt chốt để đóng; không ảnh hưởng thứ tự cài |

### 8.3 Giả định tạm khi cài

- Giả định công nghệ ở đầu file: .NET 10, Angular 21 trở lên, một cơ sở dữ liệu nhiều khách sạn, core qua adapter.
- Khi MOD-03 hoặc MOD-06 chưa có khung nhìn, dùng bản giả đúng cột công bố của SRS; VW-18 giả trả số giấy tờ thử nghiệm, không dùng dữ liệu thật.
- Bộ chuyển đổi định dạng chỉ là bản chạy thử đến khi OQ-M07-001 có lược đồ; không cho nộp thật.
- Mặc định CF-04 (23:00, 08:00, 12 giờ, giữ file 4 giờ), CF-25 (10 năm), CF-47 (12 tuổi) là số của hợp đồng, chưa pháp chế xác nhận.
- Điểm vào REST ở mục 3 là đề xuất; các mã lỗi nghiệp vụ lấy nguyên từ SRS.

### 8.4 Phần chưa đọc

Đã đọc đủ: `00_index.md`, `05_du-lieu.md`, `06_tich-hop.md` (mọi hàng, mỗi ô rút còn khoảng 250 ký tự), `01_quy-tac-chung.md` (đoạn đầu mỗi quy tắc, đọc trọn BR-M07-002, 004, 006), bảng Hành động và nút, bảng Trường dữ liệu của M07-F01, M07-F02, M07-F05, danh sách điểm mở còn mở. Đọc một phần: bảng Quy tắc áp dụng của bảy file chức năng (đoạn đầu mỗi quy tắc, khoảng 100 ký tự; đọc đến khoảng 800 ký tự với mười quy tắc BR-M07-026, 027, 030, 031, 035, 041, 068, 074, 075, 084), cột Quy tắc liên quan của các file nghiệm thu (chỉ để ghép dải mã). Chưa đọc: lời văn từng AC, bảng luồng chuẩn LF-M07-01 đến 03 và bảng luồng từng bước (chỉ đọc dòng đầu và vài bước), bảng Trường dữ liệu của M07-F03, M07-F04, M07-F06, M07-F07 (chỉ đọc qua tóm tắt), `07_nghiem-thu.md` chung, `09_truy-vet.md`, `10_kiem-tra.md`; ngoài MOD-07: mục 7, 8 và 11 của hợp đồng ngoài các hàng đã tra bằng mã.

## 9. Thứ tự cài đề xuất trong module

| Bước | Việc | Story hoặc nhóm story | Điều kiện để bắt đầu |
|---|---|---|---|
| 1 | Dữ liệu, khung lệnh, bộ nhận sự kiện, bộ nối khung nhìn, mã hành động | F00-01 đến F00-05 | MOD-06 có VW-03, VW-21; MOD-03 có VW-09, VW-18 (hoặc bản giả) |
| 2 | Cấu hình (cần cho hạn khai báo) | F05-01, F05-02, F05-03 | Bước 1 |
| 3 | Làm mới hồ sơ và đánh giá trạng thái | F01-01 đến F01-04 | Bước 2 |
| 4 | Nhận sự kiện làm mới và hoàn tác | F01-05, F01-06 | Bước 3; MOD-06 phát EV-03, EV-04, EV-08, EV-19, EV-20, EV-25, EV-27, EV-28; MOD-03 phát EV-29 |
| 5 | Nút Làm mới, danh sách, chi tiết, VW-15, giao diện danh sách | F01-07, F01-08, F01-09, F01-11, F05-04 | Bước 3 |
| 6 | Xuất file (bộ chuyển đổi chạy thử) | F02-01 đến F02-08 | Bước 5; MOD-03 VW-18 |
| 7 | Xác nhận, báo lỗi, thử lại, khai báo lại | F03-01 đến F03-05 | Bước 6 |
| 8 | Nhắc quá hạn và kiểm cổng đóng ngày, sửa ngày hệ thống | F04-01 đến F04-05, F01-10 | Bước 3; MOD-11 GATE-05, GATE-06 |
| 9 | Ẩn danh hoá, gộp khách, dọn theo thời hạn lưu | F06-01 đến F06-05 | Bước 6; MOD-03 EV-24, EV-30, GATE-11 |
| 10 | Danh sách giao cơ quan công an | F07-01 đến F07-08 | Bước 5; MOD-03 VW-18 theo lô 5.000 |
| 11 | Kiểm thử từng chức năng rồi kiểm thử tích hợp luồng XF-15, XF-24, XF-25, XF-31 | F01-12, F02-09, F03-06, F04-06, F05-05, F06-06, F07-09 | Các bước trên |
| 12 | Thay bộ chuyển đổi định dạng thật khi có lược đồ của cổng | Phần mở rộng của F02-05 | OQ-M07-001 được trả lời |
