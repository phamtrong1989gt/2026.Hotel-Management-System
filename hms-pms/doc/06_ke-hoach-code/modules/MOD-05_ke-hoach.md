---
id: PLAN-MOD-05
type: plan
module: MOD-05
title: Kế hoạch code MOD-05 Sơ đồ phòng và buồng phòng
version: 0.1
status: draft
srs_version: 0.17
contract: SRS-FLOWS@0.4.47
updated: 2026-11-20
---
# Kế hoạch code MOD-05 Sơ đồ phòng và buồng phòng

> Giả định công nghệ (người dùng đồng ý, chưa phải quyết định kiến trúc): backend .NET 10 theo kiến trúc modular monolith (mỗi MOD là một module có ranh giới dữ liệu, giao diện công bố qua khung nhìn VW, lệnh CMD, sự kiện EV, cổng GATE); giao diện Angular 21 trở lên; cơ sở dữ liệu quan hệ có giao dịch và khoá mức dòng, một cơ sở dữ liệu cho công ty với nhiều khách sạn, mọi truy vấn kèm `HotelId`; đăng nhập, phân quyền theo mã hành động và nhật ký (`AuditLog`) do core cung cấp qua một giao diện (adapter), chưa gắn cách core thực hiện. Điều ngoài các giả định này ghi thành câu hỏi mở ở mục 8.

> Quy ước file: mã `F00-nn` rút gọn của `ST-M05-F00-nn` là story dùng chung của cả module, không gắn riêng một chức năng. Cột Phụ thuộc ghi rút gọn `Fnn-kk` cho story của chính module này và `MOD-xx` kèm mã cho phần của module khác. Mọi mã `BR`, `AC`, `OQ` chỉ có nghĩa trong thư mục `modules/MOD-05_so-do-phong/`; mã `VW`, `CMD`, `EV`, `TX`, `GATE`, `NA`, `XF`, `CF`, `INV`, `DC`, `EP`, `SM` trỏ về `03_luong-xuyen-module.md`.

## 1. Tóm tắt

| Mục | Nội dung |
|---|---|
| Tầng và đợt xây dựng | Tầng 3 (Vệ tinh, mục 3.1 hợp đồng); đợt 3, làm sau khi MOD-06 và MOD-08 đã có khung nhìn và giao dịch Check-out (`00_danh-sach-module.md` mục 2) |
| Phụ thuộc xuống (`depends_on`) | MOD-01 (VW-10), MOD-02 (VW-07), MOD-03 (VW-09, chỉ nhóm a), MOD-06 (VW-02, VW-03, VW-04, VW-21, CMD-01, EV-04, EV-08, EV-27), MOD-11 (VW-01, EV-10, GATE-05) |
| Module phụ thuộc vào module này | Không có (`used_by` rỗng). Có ba điểm nối ngược bằng cột, sự kiện và cổng: MOD-06 đọc ba cột buồng phòng qua VW-07 (cảnh báo Check-in, hộp thoại Check-out, `PrevHousekeepingStatus`); MOD-06 hiện thao tác cập nhật buồng phòng nhiều phòng ở hộp thoại đơn qua khung lô (EP-16); MOD-11 chạy kiểm NA-35 trong GATE-05; MOD-15 đọc cùng cột cho báo cáo |
| Chức năng, quy tắc, nghiệm thu, điểm mở | 4 chức năng (M05-F01 đến M05-F04), 111 BR, 160 AC, 41 OQ (18 mở, 23 đóng), 11 luồng chuẩn LF-M05-01 đến LF-M05-11, 16 mã hành động |
| Số story | 55 story: S 14, M 28, L 13 (không có XL: đã tách) |
| Phạm vi dữ liệu | Không có bảng riêng; chỉ ghi ba cột của `Room` (`HousekeepingStatus`, `HousekeepingNote`, `HousekeepingUpdatedAt`); mọi số đếm và trạng thái hiển thị tính khi truy vấn, không lưu (BR-M05-004) |
| Mức rủi ro | Vừa. Ghi dữ liệu ít, nhưng hai bộ xử lý sự kiện đồng bộ (EV-08, EV-04, EV-27) chạy bên trong giao dịch Check-out, Đổi phòng và hoàn tác Check-out của MOD-06 dưới khoá `Room`; truy vấn ô đếm và thanh đơn phải chạy được cho khách sạn 300 phòng; nhiều điểm đọc chỉ có khi MOD-06 và MOD-11 đã công bố khung nhìn |

Thang kích cỡ story: S nửa đến một ngày; M khoảng hai ngày; L ba đến bốn ngày; story lớn hơn đã được tách nên không có XL.

## 2. Mô hình dữ liệu cần cài

MOD-05 không có bảng riêng. Các hàng dưới đây là phần module ghi, phần module dùng của nền tảng, và yêu cầu với bảng của module khác. Cột mới do hợp đồng 0.4.47 đối với MOD-05: không có (hợp đồng 0.4.46 và 0.4.47 chỉ đổi mặc định CF-27 thành Bật và thêm số liệu cho MOD-06, MOD-08; `HousekeepingNote` do hợp đồng 0.3.8 thêm, `HousekeepingUpdatedAt` do hợp đồng 0.4.0 thêm).

| Bảng | Cột chính và ràng buộc | Khoá duy nhất hoặc chỉ mục bắt buộc | Nguồn mã | Ghi chú cài đặt |
|---|---|---|---|---|
| `Room` (MOD-02 làm chủ bảng; MOD-05 làm chủ ba cột) | `HousekeepingStatus` tinyint không trống, mặc định 0 (0 Dirty, 1 Cleaning, 2 Clean, 3 Inspected, 4 DoNotDisturb; giá trị mới chỉ thêm ở cuối, CR-02); `HousekeepingNote` nvarchar(500) trống được; `HousekeepingUpdatedAt` datetime2 trống được, giờ máy chủ UTC+7 của lần đổi `HousekeepingStatus` gần nhất | Không có khoá mới. Đề xuất cài đặt: chỉ mục (`HotelId`, `HousekeepingStatus`) để đếm Bẩn; chỉ mục phân nhóm (`HotelId`, `ZoneId`, `FloorId`, `Order`) do MOD-02 đã có | `05_du-lieu.md`; BR-M05-014, 043, 045, 052, 053, 089; hợp đồng mục 2.3 | Chỉ MOD-05 ghi ba cột; không ghi `UpdatedDate`, `UpdatedUser` (BR-M05-053); phòng mới Dirty và `HousekeepingUpdatedAt` trống (BR-M05-052); dữ liệu phòng cũ cần chuyển đổi một lần (story F00-01); không chặn giá trị ngoài 0 đến 4 bằng ràng buộc cơ sở dữ liệu vì giá trị mới thêm ở cuối, kiểm ở tầng ứng dụng |
| `BatchOperation`, `BatchOperationItem` (nền tảng, DC-13; MOD-05 là bên dùng) | Lô loại cập nhật buồng phòng: `HotelId`, `RequestId`, `ExpectedDate`, trạng thái SM-09 (Chờ xác nhận, Đang chạy, Hoàn tất, Hoàn tất có lỗi, Dừng do `ERR-DAY`); dòng: số thứ tự dòng, đối tượng là `RoomId` (từ Bảng phòng) hoặc phòng-đơn ánh xạ sang phòng (từ hộp thoại đơn), `ExpectedHousekeepingStatus`, kết quả (Đã xử lý, Bỏ qua kèm lý do, Lỗi kèm mã, Chưa xử lý kèm mã) | Khoá con (`BatchId`, số thứ tự dòng); mã chống lặp lô con sinh xác định từ (`RequestId` của lần xác nhận, k) | DC-13, SM-09; BR-M05-086, 087, 107, 108 | Cấu trúc cột do nền tảng đặt; cần xác nhận cột đối tượng dòng chứa được `RoomId` (mục 8, dòng M05-D1). EV-26 không mang mã đơn với lô loại này |
| `CommandRequest` (nền tảng) | (`HotelId`, `RequestId`, kết quả) chỉ với Thành công và `ERR-STATE` | Duy nhất (`HotelId`, `RequestId`) | DC-08; BR-M05-070, 107 | `ERR-BUSY` và `ERR-DAY` không lưu theo `RequestId`; gửi lại cùng `RequestId` chỉ chạy dòng chưa có kết quả |
| `EventOutbox`, `EventInbox` (nền tảng) | Ghi EV-16 (phòng, trạng thái cũ, trạng thái mới, `BatchId`) và EV-26 vào `EventOutbox` cùng giao dịch ghi; nhận EV-10 qua `EventInbox` | Duy nhất `EventId` | DC-10; BR-M05-048, 087, 091; CR-12 | Bộ xử lý EV-10 chạy lặp lại được, khoá theo `EventId`; EV-16 chưa có bên nhận (EP-04) |
| Bảng chỉ đọc qua khung nhìn | `Zone`, `Floor`, `RoomType`, `RoomBlock` (kèm `EffectiveFrom`, `EffectiveTo`, `IsOverdue`, `CreatedUser`, `CreatedDate`), `RoomAdvancedNote`, `AdvancedNote`, `Payment`, `BookingStatus`, `Partner`, `PartnerGroup`, `Reservation`, `ReservationRoom`, `ReservationRoomCustomer` | Không tạo; không truy vấn thẳng bảng của module khác (D23) | `05_du-lieu.md` | Đọc qua VW-07, VW-10, VW-09 (nhóm a), VW-02, VW-03, VW-04, VW-21; mọi truy vấn kèm `HotelId` (INV-05) |
| Yêu cầu chỉ mục với module khác | `ReservationRoom` theo (`HotelId`, `RoomId`, `Status`, khoảng ngày) cho VW-03 lọc danh sách 50 `RoomId`; `Room` theo (`HotelId`, `ZoneId`, `FloorId`) | Do MOD-06 và MOD-02 tạo | BR-M05-019, 035; DC-14 | Đề xuất cài đặt; MOD-05 chỉ nêu yêu cầu hiệu năng (OQ-M05-031: 3 giây cho 300 phòng) |
| Dữ liệu khởi tạo (seed) | Không có seed riêng. Cần có sẵn: giá trị mặc định cột `HousekeepingStatus` bằng 0 khi MOD-02 tạo phòng; cấu hình CF-07, CF-10, CF-11, CF-12, CF-27 (mặc định Bật từ 0.4.46), CF-31 của MOD-02; 16 mã hành động đăng ký với core | - | BR-M05-052; BR-M05-091; `04_phu-luc-ma-hanh-dong.md` mục MOD-05 | `M05-F04-SET_MANUAL_PRICE` khai mặc định từ chối; bốn mã `EDIT_BULK`, `RETRY_BULK`, `RESUME_BULK`, `EDIT_QUICK` khai kế thừa quyền (CR-13) |

## 3. Lệnh ghi và giao diện lập trình (đề xuất)

Tên điểm vào dưới đây là đề xuất theo quy ước REST (danh từ số nhiều, động từ theo lệnh); mã lệnh và mã hành động lấy đúng từ SRS. Mọi lệnh ghi mang `RequestId` (DC-08), `HotelId` (DC-02) và người thực hiện (DC-07). MOD-05 không công bố lệnh `CMD` nào cho module khác (`06_tich-hop.md`, dòng cuối).

### 3.1 Lệnh ghi

| Điểm vào đề xuất | Mã lệnh hoặc chức năng | Đầu vào chính | Mã lỗi | Khoá giao dịch TX | Ghi chú |
|---|---|---|---|---|---|
| `PUT /hotels/{hotelId}/rooms/{roomId}/housekeeping` | `M05-F03-EDIT` (LF-M05-03) | `HousekeepingStatus`, `HousekeepingNote`, `ExpectedHousekeepingStatus`, `RequestId` | `ERR-STATE`, `ERR-BUSY`, `ERR-DUP`; phòng ngừng sử dụng bị chặn (thông điệp nghiệp vụ); `ERR-INPUT` cho ghi chú quá 500 ký tự hoặc giá trị ngoài 0 đến 4 (mã chung của hợp đồng mục 7, MOD-05 chưa nêu rõ) | TX-12: khoá `Room` độc quyền, không lấy khoá chia sẻ `TimeSystem`, chờ khoá tối đa CF-31 giây cộng 5 giây | Cả trạng thái và ghi chú trùng giá trị đang lưu thì trả "Không có thay đổi", không ghi, không phát EV-16 (BR-M05-047) |
| `PATCH /hotels/{hotelId}/rooms/{roomId}/housekeeping-status` | `M05-F03-EDIT_QUICK` | `HousekeepingStatus`, `ExpectedHousekeepingStatus`, `RequestId`; giữ nguyên ghi chú | `ERR-STATE`, `ERR-BUSY`, `ERR-DUP` | TX-12 | Cùng giao dịch với lệnh trên; tách điểm vào để gắn mã hành động riêng (BR-M05-088) (04_F03) |
| `POST /hotels/{hotelId}/housekeeping-batches` | `M05-F03-EDIT_BULK` (LF-M05-10, XF-26) | `RequestId`, trạng thái đích, `ExpectedDate`, danh sách dòng (mã phòng và `ExpectedHousekeepingStatus`, hoặc phòng-đơn khi gọi từ hộp thoại đơn) | `ERR-DAY` (dừng lô), `ERR-STATE`, `ERR-BUSY` (chỉ dòng Lỗi), `ERR-LIMIT` (chỉ lô thuộc một đơn), `ERR-DUP` | TX-16: mỗi dòng một TX-12, không giữ khoá giữa hai dòng | Lô cấp khách sạn lớn hơn CF-10 tự chia nhiều lô, lô con CF-11, mã chống lặp (`RequestId`, k); trả bảng kết quả gộp (BR-M05-107) |
| `POST /hotels/{hotelId}/housekeeping-batches/{batchId}/retry` | `M05-F03-RETRY_BULK` | `RequestId` mới | `ERR-STATE`, `ERR-BUSY`, `ERR-DAY` | TX-16 | Cập nhật chính `BatchOperation`, phát EV-26 mới mỗi lần lô sang trạng thái cuối (BR-M05-087) (04_F03) |
| `POST /hotels/{hotelId}/housekeeping-batches/{batchId}/resume` | `M05-F03-RESUME_BULK` | `RequestId`, `ExpectedDate` là ngày hệ thống mới đã xác nhận | `ERR-DAY`, `ERR-STATE`, `ERR-BUSY` | TX-16 | Chỉ chạy dòng "Chưa xử lý (ERR-DAY)" (BR-M05-108) (04_F03) |
| `POST /hotels/{hotelId}/reservations` (điểm vào của MOD-06, MOD-05 là bên gọi) | `M05-F04-ADD`, `M05-F04-ADD_AND_OPEN`, `M05-F04-SET_MANUAL_PRICE` qua CMD-01 `AllocationMode` 1 | Danh sách tham số ở BR-M05-066: `PartnerId`, `RentalType`, `PaymentId`, người đặt, danh sách `RoomId`, `CheckInTime`, `CheckOutTime`, số khách, giá thủ công, `OnlineCode`, `RequestId` | `ERR-ROOM`, `ERR-LIMIT`, `ERR-BUSY`, `ERR-DUP`, `THIEU_GIA`, `THIEU_MOC_GIO`, lỗi nhập riêng của `OnlineCode` đã gắn đơn khác, không dùng mã xung đột chung (BR-M05-101) | TX-01 của MOD-06 | MOD-05 chỉ gọi và hiện nguyên văn thông điệp; không ghi bảng nào (BR-M05-014) |
| Bộ xử lý sự kiện nội bộ (không có điểm vào REST) | EV-04, EV-08, EV-27 đồng bộ; EV-10 không đồng bộ | Phong bì sự kiện (DC-10) | Lỗi bộ xử lý làm hỏng giao dịch của bên phát (EV-04, EV-08, EV-27) | TX-02, TX-04 của MOD-06 (khoá `Room` rồi `Reservation`); EV-10 mỗi phòng một TX-12 | Chi tiết ở mục 4.3 (BR-M05-049, 050, 090, 091; 04_F03) |

### 3.2 Điểm đọc

| Điểm vào đề xuất | Mã lệnh hoặc chức năng | Đầu vào chính | Mã lỗi | Khoá giao dịch TX | Ghi chú |
|---|---|---|---|---|---|
| `GET /hotels/{hotelId}/room-plan/calendar` | `M05-F01-VIEW` | Ngày đầu, khoảng xem 7, 15 hoặc 31, bộ lọc loại phòng, nhóm khu hoặc tầng, trang (50 phòng) | Từ chối theo INV-05 khi `HotelId` sai | - | Trả nhóm Zone, Floor, phòng, thanh đơn của trang; khách sạn chưa có ngày hệ thống trả thông báo (BR-M05-003) (BR-M05-018, 019, 021, 035; 04_F01) |
| `GET /hotels/{hotelId}/room-plan/calendar/summary` | `M05-F01-VIEW` | Khoảng ngày, bộ lọc loại phòng | Như trên | - | Bảy ô đếm và hàng công suất (Giữ, Tổng, phần trăm) từ VW-02 (BR-M05-022, 023, 024; 04_F01) |
| `GET /hotels/{hotelId}/room-plan/unassigned` | `M05-F01-VIEW` | Khoảng ngày, bộ lọc loại phòng | Như trên | - | Khối Chưa gán phòng từ VW-03 dạng đếm nhóm (BR-M05-102) (04_F01) |
| `GET /hotels/{hotelId}/room-plan/board` | `M05-F02-VIEW` | Khu vực, tầng, loại phòng, mã đặt phòng, trang | Như trên | - | Nhóm khu và tầng, ô phòng, trạng thái hiển thị chín giá trị (BR-M05-035, 036, 038; 04_F02) |
| `GET /hotels/{hotelId}/room-plan/board/summary` | `M05-F02-VIEW` | Bộ lọc như trên | Như trên | - | Mười hai ô đếm; không phụ thuộc phần đã nạp (BR-M05-037, 024; 04_F02) |
| `GET /hotels/{hotelId}/rooms/{roomId}/detail` | `M05-F02-VIEW_ROOM` | Mã phòng | Như trên | - | Chi tiết phòng, khách đang ở từ VW-21, khoá phòng, nhãn ghi chú nâng cao (BR-M05-040, 111; 04_F02) |
| `GET /hotels/{hotelId}/room-plan/selection` | `M05-F02-VIEW` (Chọn tất cả theo bộ lọc) | Bộ lọc, hộp chọn | Như trên | - | Trả danh sách mã phòng khớp và `ExpectedHousekeepingStatus` đọc lúc bấm (BR-M05-086) (BR-M05-082; 04_F02) |
| `GET /hotels/{hotelId}/rooms/search` | `M05-F01-VIEW`, `M05-F02-VIEW` | Một phần mã phòng | Như trên | - | Tìm trong cả tập hiển thị, trả nhóm khu và tầng chứa phòng (BR-M05-035, 077) (04_F01, 04_F02) |
| `GET /hotels/{hotelId}/room-plan/precheck` | `M05-F04-SELECT_RANGE` | Mã phòng, ngày nhận, ngày trả | Như trên | - | Kiểm sơ bộ BR-M05-058 từ VW-02 theo phòng và VW-07; chốt cuối do MOD-06 (04_F04) |
| `GET /hotels/{hotelId}/housekeeping-batches/{batchId}` | `M05-F03-EDIT_BULK` | Mã lô hoặc `RequestId` | Như trên | - | Bảng kết quả gộp mọi lô của lần xác nhận (BR-M05-107) (BR-M05-087; 04_F03) |
| `GET /hotels/{hotelId}/partners` | `M05-F04-ADD` | Từ khoá từ 2 ký tự | Như trên | - | Qua VW-09 nhóm (a), tối đa 20 dòng, kèm `Partner.IsDefault` (BR-M05-060, 104; 04_F04) |

## 4. Khung nhìn, sự kiện, cổng và kiểm Đóng ngày

### 4.1 Khung nhìn đọc tiêu thụ

| Mã VW | Chủ | MOD-05 dùng để | Tham số hoặc cột chính | Story |
|---|---|---|---|---|
| VW-01 | MOD-11 | Ngày hệ thống D cho mọi so sánh ngày | Ngày hệ thống của `HotelId` | F00-06 |
| VW-02 | MOD-06 | Hàng công suất, bảy và mười hai ô đếm, kiểm sơ bộ ô | Dạng theo khách sạn và khoảng ngày (`InHouseRooms`, `DueOutRooms`, `BookedRooms`, `BookedExclDueOutRooms`, `ArrivalRooms`, `TotalRooms`, `HeldRooms`); dạng theo danh sách tối đa 50 phòng; dạng theo phòng | F00-05, F01-03, F04-02 |
| VW-03 | MOD-06 | Thanh đơn, trạng thái hiển thị, khối Chưa gán phòng, EV-10 | Lọc `Status`, danh sách tối đa 50 `RoomId` kèm khoảng ngày giao (ngoại lệ DC-14), dạng đếm nhóm, lọc 100 `ReservationId` | F01-02, F01-04, F00-04, F03-08 |
| VW-04 | MOD-06 | Mã đặt phòng, đối tác, người đặt, `ColorVisitors`, `OnlineCode` | Lọc `BookingReference` chứa chuỗi; không có họ tên khách | F01-02, F02-04 |
| VW-21 | MOD-06 | Họ tên khách đang ở ở bảng chi tiết phòng | Lọc danh sách tối đa 100 `ReservationRoomId`; không có số giấy tờ | F02-03 |
| VW-07 | MOD-02 | Khu vực, tầng, loại phòng, phòng, khoá phòng (khoảng nửa mở), nhãn, giờ chuẩn, CF-10, CF-11, CF-12, CF-27, CF-31 | `EffectiveFrom`, `EffectiveTo`, `IsOverdue`, `CreatedUser`, `CreatedDate` của khoá | F00-03, F01-05, F02-08 |
| VW-09 | MOD-03 | Tìm đối tác, nhóm nguồn khách, `Partner.IsDefault` | Chỉ nhóm (a), kèm `HotelId`, không đọc cột của `Customer` | F04-01 |
| VW-10 | MOD-01 | Hình thức thanh toán, nguồn đặt phòng, nhãn ghi chú nâng cao | Danh sách chỉ bản ghi Sử dụng; tra theo `Id` trả cả Ngừng sử dụng | F04-01, F02-03 |

### 4.2 Khung nhìn công bố

| Mã VW | Chủ khung nhìn | Nội dung MOD-05 công bố | Người đọc | Story |
|---|---|---|---|---|
| VW-07 (ba cột) | MOD-02 công bố; MOD-05 làm chủ giá trị | `Room.HousekeepingStatus`, `Room.HousekeepingNote`, `Room.HousekeepingUpdatedAt` (CR-01) | MOD-06 (cảnh báo Check-in, hộp thoại Check-out, `PrevHousekeepingStatus` mang trong EV-08 và EV-27), MOD-15 | F03-14 |
| Báo cáo Bảng buồng phòng | MOD-05 | Chính là M05-F02; MOD-15 không lặp lại | Người dùng | F02-01 |

### 4.3 Sự kiện phát và nhận

| Mã EV | Chiều | Cách xử lý | Payload chính | Story |
|---|---|---|---|---|
| EV-16 | Phát (outbox, cùng giao dịch ghi) | Khi `HousekeepingStatus` đổi giá trị; chỉ đổi ghi chú thì không phát; chưa có bên nhận (EP-04) | Phòng, trạng thái cũ, trạng thái mới, `BatchId` khi là dòng lô | F03-03 |
| EV-26 | Phát | Mỗi lần lô sang trạng thái cuối, kể cả sau Thử lại (EventId mới); MOD-14 bỏ qua vì không mang mã đơn | `BatchId`, loại thao tác, số dòng theo kết quả, trạng thái lô, mã đơn trống | F03-09, F03-10 |
| EV-08 | Nhận đồng bộ trong TX-04 | Đặt Dirty trừ khi `HousekeepingUpdatedAt` sau giờ rời thực; ghi `HousekeepingUpdatedAt` bằng `ActualCheckOutTime` | Mã `ReservationRoom`, `RoomId`, `ActualCheckOutTime`, `PrevHousekeepingStatus`, `BatchId` | F03-05 |
| EV-04 | Nhận đồng bộ trong TX-02 | Đặt Dirty phòng cũ kể cả DoNotDisturb; phòng mới giữ nguyên | Mã `ReservationRoom`, phòng cũ, phòng mới | F03-06 |
| EV-27 | Nhận đồng bộ trong hoàn tác Check-out | Trả về `PrevHousekeepingStatus` khi chưa ai cập nhật sau `ActualCheckOutTime` | Mã `ReservationRoom`, `RoomId`, `PrevHousekeepingStatus`, `ActualCheckOutTime` | F03-07 |
| EV-10 | Nhận không đồng bộ | Chỉ khi CF-27 Bật; Dirty phòng đang ở, trừ DoNotDisturb, phòng đã Dirty, phòng cập nhật sau giờ đóng, phòng vừa Check-in ngày mới | `NightAuditLog`, ngày vừa đóng, `WarningCount`, thời điểm đóng | F03-08 |
| EV-02, EV-03, EV-09, EV-11, EV-20, EV-21, EV-25, EV-28 | Không nhận | Sơ đồ làm mới bằng đọc VW-02, VW-03, VW-07 ở lần nạp kế tiếp; Mở lại ngày (EV-11) không hoàn tác Dirty | - | F00-07 |

### 4.4 Cổng, kiểm Đóng ngày và điểm mở rộng

| Mã | Vai trò của MOD-05 | Nội dung | Story |
|---|---|---|---|
| GATE-05, NA-35 | Đăng ký kiểm (EP-12) | Mã vướng `KHOA_PHONG_QUA_HAN`, mức Cảnh báo, không chặn, dạng tập một lần đọc VW-07, tối đa 200 dòng chi tiết, `ActorUser` là `CreatedUser` của khoá, `FixLink` là danh sách khoá của phòng ở MOD-02; cột Rà soát (XF-33) là Không; hạn CF-12 mỗi kiểm và CF-31 cả lần chạy | F02-08 |
| GATE-01 | Nhận kết quả | MOD-06 chạy khi nhận CMD-01 (trùng lịch, khoá hiệu lực, đủ giá, CF-10); MOD-05 hiện nguyên văn thông điệp | F04-03 |
| GATE-08 | Không tham gia | MOD-02 làm chủ; MOD-05 chỉ hiển thị khoá và không có nút khoá | F02-05 |
| EP-16 | Đăng ký loại thao tác lô | Cập nhật buồng phòng nhiều phòng vào khung lô của hộp thoại đơn MOD-06 | F03-12 |
| EP-17, EP-20 | Chưa làm | Đồ thất lạc; kiểm minibar trước Check-out | - |

## 5. Màn hình và thành phần giao diện

| Chức năng | Màn hoặc hộp thoại | Thành phần chính | Điều kiện hiện và khoá nút | Ghi chú |
|---|---|---|---|---|
| M05-F01 | Lịch phòng (kiểu A) | Bảy ô đếm (Trống, Đang ở, Đã đặt, Hỏng, Sắp trả, Bẩn, Tổng) kèm sáu hộp chọn; ô Ngày đầu, Khoảng xem 7, 15, 31, Màu (Theo đoàn, Theo trạng thái), Hiển thị (Đầy đủ, Theo ngày), bộ lọc Loại phòng, ô Tìm phòng; lưới nhóm khu rồi tầng rồi phòng; hàng công suất; khối Chưa gán phòng | `M05-F01-VIEW` luôn hiện; khách sạn chưa có ngày hệ thống chỉ hiện thông báo; nhóm tầng đầu mở sẵn, nhóm khác nạp khi mở | Cuộn ảo; tải 50 phòng mỗi lần (BR-M05-035); tự nạp lại 30 giây (BR-M05-018, 024, 035; 04_F01) |
| M05-F01 | Thanh đơn và tooltip | Thanh đơn trên hàng phòng, tooltip tám mục (mã đặt phòng, phòng, mã Online, tên đoàn, người đặt, nguồn khách, ngày đến, ngày đi) | `M05-F01-OPEN_RESERVATION` chỉ ở hàng phòng, không ở hàng nhóm và khối Chưa gán phòng | Không kéo, không đổi kích thước, không xoá (BR-M05-031) (BR-M05-029; 04_F01) |
| M05-F01 | Nút Thêm mới và nhấp đúp tên phòng | Mở form tạo đơn theo hạng phòng của MOD-06; mở hộp thoại cập nhật buồng phòng | `M05-F01-OPEN_CREATE_FORM` hiện khi có ngày hệ thống | Chỉ điều hướng (BR-M05-034; 04_F01) |
| M05-F02 | Bảng phòng theo khu và tầng (kiểu B) | Mười hai ô đếm; bộ lọc Khu vực, Tầng, Loại phòng, Mã đặt phòng, ô Tìm phòng; mười một hộp chọn; chú giải chín màu; ô phòng (mã, loại, nhãn trạng thái, đối tác, người đặt, huy hiệu buồng phòng, Đến hôm nay, Quá hạn dự kiến, Cần xếp lại, nhãn ghi chú nâng cao); nút Làm mới | `M05-F02-VIEW` luôn hiện; không đổi khách sạn trong bộ lọc vì có thao tác ghi | Mã đặt phòng từ 2 ký tự, chờ 0,5 giây (BR-M05-036, 037, 038; 04_F02) |
| M05-F02 | Bảng chi tiết phòng | Khu vực, tầng, loại phòng, trạng thái buồng phòng và ghi chú, phòng-đơn, khách đang ở, khoá phòng; nút Mở đơn, nút Đổi trạng thái buồng phòng, nút Đóng | `M05-F02-VIEW_ROOM`; nút Mở đơn (`M05-F02-OPEN_RESERVATION`) chỉ khi phòng có phòng-đơn Booked hoặc Checkin | Không có nút khoá hay mở khoá; không hiện số giấy tờ (BR-M05-040, 041, 042; 04_F02) |
| M05-F02 | Thanh thao tác hàng loạt và Chế độ gọn | Ô chọn từng phòng, Chọn tất cả theo bộ lọc, Bỏ chọn, nút Đặt trạng thái buồng phòng; danh sách một cột ở chế độ gọn | Thanh hiện khi đã chọn từ một phòng; Chế độ gọn luôn hiện, mở sẵn trên màn hình nhỏ | Không giới hạn số phòng chọn (BR-M05-082, 083; 04_F02) |
| M05-F03 | Hộp thoại Cập nhật trạng thái buồng phòng | Mã phòng, loại phòng, khu vực, tầng, ô chọn Trạng thái (năm giá trị), ô Ghi chú (500 ký tự), nhãn ghi chú nâng cao chỉ đọc, dòng Cập nhật lần cuối, biểu tượng hợp lệ, nút Lưu, nút Đóng | `M05-F03-VIEW`; ô chọn và ô ghi chú chỉ đọc khi thiếu `M05-F03-EDIT`; Lưu khoá khi chưa chọn, ghi chú quá 500 ký tự hoặc đang xử lý | Mở từ Lịch (nhấp đúp tên phòng) và Bảng (nút Đổi trạng thái buồng phòng) (BR-M05-043, 045, 056; 04_F03) |
| M05-F03 | Hộp thoại Đặt trạng thái cho N phòng | Ô chọn Trạng thái đích, nút Xác nhận, bảng kết quả từng phòng (mã phòng, kết quả, lý do hoặc mã lỗi, cột Lô), tổng theo kết quả, nút Thử lại dòng lỗi, nút Tiếp tục | `M05-F03-EDIT_BULK` khi đã chọn từ một phòng; Xác nhận khoá khi chưa chọn trạng thái đích hoặc lô đang chạy; `M05-F03-RETRY_BULK` khi lô có dòng Lỗi; `M05-F03-RESUME_BULK` khi lô Dừng do `ERR-DAY` | Đóng hộp thoại khi lô đang chạy thì lô vẫn chạy (BR-M05-086, 087, 107, 108; 04_F03) |
| M05-F03 | Năm nút đổi nhanh trên hàng phòng | Một nút cho mỗi giá trị trong năm giá trị | `M05-F03-EDIT_QUICK` chỉ ở chế độ gọn; khoá khi hàng đang xử lý | Giữ ghi chú; thông điệp ngay ở hàng (BR-M05-088; 04_F03) |
| M05-F04 | Hộp thoại tạo đơn kéo thả | Danh sách phòng đã chọn (nút bỏ chọn khi từ 2 phòng), họ tên, điện thoại, email, ô tìm Đối tác, Nhóm nguồn khách (chỉ đọc), Hình thức thanh toán, Nguồn đặt phòng, OnlineCode, RentalType, giờ nhận và trả, số khách, bữa sáng, màu, ghi chú, công tắc Giá thủ công, nút Lưu, nút Lưu và mở đơn, nút Đóng | `M05-F04-ADD` và `M05-F04-ADD_AND_OPEN` khoá khi form chưa hợp lệ hoặc đang xử lý; ô giá và lý do chỉ hiện khi bật công tắc; công tắc khoá khi thuê giờ | Hộp thoại riêng của MOD-05, không dùng chung form MOD-06; không có ô nhập mã đặt phòng (BR-M05-057 đến 073, 100; 04_F04) |
| M05-F04 | Chọn ô trên Lịch | Kéo chọn hoặc bấm ô ngày trống; giữ Ctrl hoặc công tắc Chọn nhiều phòng | `M05-F04-SELECT_RANGE` chỉ vào danh sách khi ô thoả BR-M05-058; không đạt thì hiện lý do | Ô nhóm khu, nhóm tầng, khối Chưa gán phòng không phản ứng (BR-M05-058, 094; 04_F04) |

## 6. Danh sách story

Mã story dạng `ST-M05-Fnn-kk`; `F00` là story dùng chung của module. Cột Quy tắc và AC liên quan là dải mã rút từ cột Quy tắc liên quan của các file `07_nghiem-thu*.md` (kết quả giao với danh sách BR của story); khi dải dài hơn giới hạn hiển thị có ghi số mã còn lại.

| Mã story | Tiêu đề | Loại | Phụ thuộc | Kích cỡ | Quy tắc và AC liên quan | Ghi chú rủi ro |
|---|---|---|---|---|---|---|
| `ST-M05-F00-01` | Thêm ba cột buồng phòng vào Room: giá trị mặc định 0, ghi chú 500 ký tự, giờ cập nhật trống được; chuyển dữ liệu phòng cũ | dữ liệu | MOD-02 (bảng Room) | S | BR-M05-014,052..053,089; AC-M05-016,047,054,059..060,102 | Bảng thuộc MOD-02; hai module thống nhất migration và chỉ MOD-05 được ghi ba cột |
| `ST-M05-F00-02` | Khung truy cập dữ liệu và lệnh kèm HotelId: từ chối khi RoomId, ReservationRoomId hoặc mã đơn khác khách sạn | lệnh | lớp truy cập dữ liệu chung | M | BR-M05-001; AC-M05-001,126,155 | Mọi truy vấn và lệnh của module đi qua khung này; kiểm thử gọi thẳng API |
| `ST-M05-F00-03` | Bộ đọc tập phòng hiển thị (Status true, Zone loại Hotel) và nhóm phòng ngoài tập còn đơn mở | khung nhìn | F00-02; MOD-02 VW-07; MOD-06 VW-03 | M | BR-M05-002,106; AC-M05-002,122,143 | Nhóm ngoại lệ chỉ hiện khi còn phòng-đơn Booked hoặc Checkin |
| `ST-M05-F00-04` | Bộ tính trạng thái hiển thị chín giá trị theo thứ tự ưu tiên (khoá hiệu lực nửa mở, Sắp trả, Đang ở, Đã đặt, Bẩn, Đang dọn, Sạch, Đã kiểm, Không làm phiền) | khung nhìn | F00-03; MOD-06 VW-02, VW-03; MOD-11 VW-01 | L | BR-M05-004..012,103; AC-M05-005..014,040,044,047,087..088,119,131,136..137,139..140,160 | Tính lúc truy vấn, không lưu; thuê giờ qua nửa đêm và ngày nhận bằng ngày trả là chỗ dễ sai |
| `ST-M05-F00-05` | Bộ đếm toàn khách sạn từ VW-02 dạng theo khách sạn, không lấy từ FreeRooms; ô Trống là phần dư | khung nhìn | F00-04; MOD-06 VW-02 | M | BR-M05-010..011,013,022,024; AC-M05-005,012..013,015,025..027,029,040,089..090,114..116,131..132,139..140,143,160 | Chỉ số liệu máy chủ; mục tiêu 3 giây cho 300 phòng (OQ-M05-031) |
| `ST-M05-F00-06` | Đọc ngày hệ thống từ VW-01 và thông báo khi khách sạn chưa có ngày hệ thống | khung nhìn | MOD-11 VW-01 | S | BR-M05-003,018; AC-M05-003..004,020..021,142 | Không dùng đồng hồ máy cho trạng thái hiển thị |
| `ST-M05-F00-07` | Tự nạp lại nhóm đang mở và ô đếm tối đa 30 giây một lần khi màn hình hiện | giao diện | F00-04, F00-05 | S | BR-M05-017; AC-M05-019,084,109 | OQ-M05-001: chưa có đẩy tức thời; dừng nạp khi tab ẩn |
| `ST-M05-F00-08` | Ghi nhật ký thao tác qua giao diện core cho mọi lệnh ghi và cho từng dòng lô | lệnh | adapter core | S | BR-M05-016; AC-M05-018,060,098 | Lô ghi thêm một dòng nhật ký tổng kèm số dòng theo kết quả |
| `ST-M05-F00-09` | Đăng ký 16 mã hành động, khai kế thừa quyền và mặc định từ chối cho giá thủ công | lệnh | adapter core; phụ lục mã hành động | S | BR-M05-065; AC-M05-072,112,150 | Quan hệ inherit_from của EDIT_BULK, RETRY_BULK, RESUME_BULK, EDIT_QUICK (CR-13) |
| `ST-M05-F01-01` | Khung nhìn Lịch: nhóm Zone rồi Floor, phân trang 50 phòng theo nhóm đang mở, khoảng xem 7, 15 hoặc 31 ngày | khung nhìn | F00-03; F00-06 | M | BR-M05-018,021,076; AC-M05-020..021,024,084,132,142 | DC-14: lọc, đếm, phân trang ở máy chủ; ngày đầu trong khoảng cộng trừ 366 ngày |
| `ST-M05-F01-02` | Khung nhìn thanh đơn: một lần gọi VW-03 theo danh sách tối đa 50 RoomId và khoảng ngày giao, không bỏ sót đơn dài | khung nhìn | F01-01; MOD-06 VW-03 | L | BR-M05-019..020,078,096; AC-M05-022..023,047,086,089,115,118..119,136,140 | Ngoại lệ có tên của DC-14; thuê giờ qua nửa đêm, phòng Hỏng còn Checkin |
| `ST-M05-F01-03` | Hàng công suất từng ngày (Giữ trên Tổng, phần trăm) từ VW-02 theo loại phòng | khung nhìn | F01-01; MOD-06 VW-02 | M | BR-M05-013,022..023; AC-M05-015,025..027,089..090,115,131..132,143 | OQ-M05-003 phần trăm; ngày nhỏ hơn D hiện dấu gạch |
| `ST-M05-F01-04` | Khối Chưa gán phòng: đếm phòng-đơn chưa gán theo ngày, loại phòng và RentalType, cả thuê giờ | khung nhìn | F01-01; MOD-06 VW-03 dạng đếm | M | BR-M05-102; AC-M05-132 | Số giữ ở hàng công suất phải khớp khối này |
| `ST-M05-F01-05` | Ô ngày bị khoá hiệu lực, nhãn Cần xếp lại, nhóm phòng ngoài tập cho thuê | khung nhìn | F00-04; MOD-02 VW-07 | M | BR-M05-032..033,078,106; AC-M05-035..036,047,086..088,118,136,143 | Khoá nửa mở [EffectiveFrom, EffectiveTo); không tự suy hiệu lực |
| `ST-M05-F01-06` | Giao diện lưới Lịch: thanh đơn, tooltip tám mục, màu theo đoàn hoặc theo trạng thái, hiển thị đầy đủ hoặc theo ngày | giao diện | F01-02, F01-05 | L | BR-M05-027..029,033; AC-M05-020,030..032,036,141 | Lưới 300 phòng cần cuộn ảo; Lịch không cho kéo dời hay đổi kích thước thanh (BR-M05-031) |
| `ST-M05-F01-07` | Giao diện bộ lọc Lịch: bảy ô đếm, sáu hộp chọn, bộ lọc Loại phòng chọn nhiều, ô Tìm phòng gõ 0,5 giây | giao diện | F00-05, F01-06 | M | BR-M05-023..026,077; AC-M05-020,027..029,085,114,116,131,139..140 | Hộp chọn không đổi số ở ô đếm (OQ-M05-015); tìm phòng mở nhóm chứa phòng |
| `ST-M05-F01-08` | Giao diện mở đơn và mở form: bấm thanh đơn mở hộp thoại sửa đơn, nhấp đúp tên phòng mở cập nhật buồng phòng, nút Thêm mới | giao diện | F01-06; MOD-06 hộp thoại đơn và form tạo đơn | S | BR-M05-030..031,034; AC-M05-033..034,037 | Chỉ điều hướng; không ghi dữ liệu |
| `ST-M05-F01-09` | Kiểm thử Lịch: tập phòng, trạng thái, thanh đơn, công suất, khoá, hiệu năng 300 phòng | kiểm thử | F01-01 đến F01-08 | M | toàn bộ AC của file 07_nghiem-thu_F01.md (39 mã) | Dựng dữ liệu nhiều tầng và nhiều khoá để phủ ô biên |
| `ST-M05-F02-01` | Khung nhìn Bảng phòng: nhóm khu và tầng, ô phòng với trạng thái hiển thị, đối tác, người đặt, huy hiệu Đến hôm nay và Cần dọn gấp | khung nhìn | F00-03, F00-04 | L | BR-M05-035..036,038,079..080,084; AC-M05-038..039,042,091..092,096 | Bảng chỉ có tình trạng tại D; thuê giờ Booked cùng ngày vào nhóm Cần dọn gấp |
| `ST-M05-F02-02` | Mười hai ô đếm và hộp chọn năm cộng sáu trạng thái, tính chéo với trạng thái buồng phòng | khung nhìn | F00-05 | M | BR-M05-011,024..025,037; AC-M05-005,013,040..041,092 | Bẩn tính chéo với Đang ở và Sắp trả; kiểm thử số học từng ô |
| `ST-M05-F02-03` | Bảng chi tiết phòng: khách đang ở từ VW-21 (tối đa 100 ReservationRoomId), khoá phòng, nhãn ghi chú nâng cao | khung nhìn | F02-01; MOD-06 VW-21; MOD-01 VW-10 | M | BR-M05-015,040,085,111; AC-M05-017,044,097,124,155 | Không hiện số giấy tờ (BR-M05-015, OQ-M05-032); nhãn Ngừng sử dụng vẫn hiện |
| `ST-M05-F02-04` | Bộ lọc Mã đặt phòng (từ 2 ký tự, chứa chuỗi) qua VW-04 rồi thu gọn tập phòng | khung nhìn | F02-01; MOD-06 VW-04 | S | BR-M05-081; AC-M05-093,133 | Gõ dưới 2 ký tự không gọi máy chủ |
| `ST-M05-F02-05` | Giao diện lưới ô phòng, chú giải chín màu, bảng chi tiết, nút Mở đơn, nhãn Quá hạn dự kiến | giao diện | F02-01, F02-03 | L | BR-M05-038..042,084; AC-M05-042..046,096,155 | Không có nút khoá hay mở khoá (thuộc MOD-02) |
| `ST-M05-F02-06` | Giao diện chọn nhiều phòng, thanh thao tác hàng loạt, Chọn tất cả theo bộ lọc trả danh sách mã phòng và trạng thái hiện tại | giao diện | F02-02; F03-09 | M | BR-M05-082; AC-M05-094 | Chọn tất cả lấy cả phần chưa nạp; không giới hạn số phòng chọn |
| `ST-M05-F02-07` | Chế độ gọn cho màn hình nhỏ: danh sách một cột, mở sẵn trên điện thoại | giao diện | F02-05 | M | BR-M05-083; AC-M05-095 | Nút đổi nhanh thuộc F03-17 |
| `ST-M05-F02-08` | Kiểm NA-35 khoá phòng quá hạn đăng ký vào GATE-05: dạng tập, tối đa 200 dòng, ActorUser, ActedAt, FixLink | sự kiện | F00-03; MOD-11 GATE-05; MOD-02 VW-07 | L | BR-M05-097..099; AC-M05-120..127 | Chỉ đọc, mức Cảnh báo, trả một dòng kể cả khi đạt; CF-12 và CF-31 là hạn chờ; OQ-M05-029 FixLink |
| `ST-M05-F02-09` | Kiểm thử Bảng phòng và NA-35: ô đếm, tìm, chọn, chế độ gọn, vướng quá hạn | kiểm thử | F02-01 đến F02-08 | M | toàn bộ AC của file 07_nghiem-thu_F02.md (26 mã) | Phủ khách sạn 300 phòng cho NA-35 |
| `ST-M05-F03-01` | Giá trị HousekeepingStatus năm giá trị, ghi chú cắt khoảng trắng đầu cuối, DoNotDisturb thêm ở cuối | dữ liệu | F00-01 | S | BR-M05-043,045,055; AC-M05-048,050,062,156 | Thêm giá trị mới phải thêm đồng thời nút, nhãn, ô đếm (BR-M05-055) |
| `ST-M05-F03-02` | Lệnh cập nhật một phòng TX-12: khoá Room, so ExpectedHousekeepingStatus, Không có thay đổi, RequestId | lệnh | F03-01; F00-02, F00-08 | L | BR-M05-044,046..047,053..054; AC-M05-049,051..052,060..061,081,101,113,143..144 | ERR-STATE khi người khác đã đổi; bấm lại sau mất phản hồi không nhận ERR-STATE |
| `ST-M05-F03-03` | Ghi HousekeepingUpdatedAt và phát EV-16 vào EventOutbox trong cùng giao dịch; chỉ đổi ghi chú thì không phát | sự kiện | F03-02 | M | BR-M05-048,089; AC-M05-053..054,056,102 | EV-16 chưa có bên nhận (EP-04); OQ-M05-024 chỉ trạng thái đổi mới ghi giờ |
| `ST-M05-F03-04` | Lệnh đổi nhanh một phòng ở chế độ gọn, giữ nguyên ghi chú, thông điệp từng kết quả | lệnh | F03-02 | S | BR-M05-088; AC-M05-101 | Dùng chung TX-12; thông điệp nguyên văn của ERR-BUSY và ERR-STATE |
| `ST-M05-F03-05` | Bộ xử lý EV-08 đồng bộ trong TX-04: đặt Dirty trừ khi có cập nhật sau giờ rời thực; ghi HousekeepingUpdatedAt bằng ActualCheckOutTime | sự kiện | F03-02; MOD-06 TX-04 (F07-05) | L | BR-M05-049,092; AC-M05-054..056,103,108 | Chạy trong giao dịch Check-out của MOD-06; lỗi thì Check-out thất bại; thứ tự khoá Room trước Reservation |
| `ST-M05-F03-06` | Bộ xử lý EV-04 đồng bộ trong TX-02: đặt Dirty phòng cũ, kể cả khi DoNotDisturb; phòng mới giữ nguyên | sự kiện | F03-02; MOD-06 TX-02 (F06-01) | M | BR-M05-050,092; AC-M05-057,104,108 | Chạy lặp lại được khi gửi lại cùng RequestId (CR-12) |
| `ST-M05-F03-07` | Bộ xử lý EV-27 đồng bộ trong hoàn tác Check-out: trả về PrevHousekeepingStatus khi chưa ai cập nhật sau | sự kiện | F03-05; MOD-06 F14-02 | M | BR-M05-090; AC-M05-105 | So HousekeepingUpdatedAt với ActualCheckOutTime của sự kiện; khớp giờ đã ghi ở EV-08 |
| `ST-M05-F03-08` | Bộ xử lý EV-10 không đồng bộ khi CF-27 bật: đặt Dirty phòng đang ở theo lô con CF-11, trừ DoNotDisturb, phòng vừa Check-in ngày mới, phòng cập nhật sau giờ đóng | sự kiện | F03-02; MOD-11 EV-10; MOD-06 VW-03 | L | BR-M05-091..093; AC-M05-106..109,157..159 | CF-27 mặc định Bật từ 0.4.46; Mở lại ngày không hoàn tác (OQ-M05-041); khoá theo EventId |
| `ST-M05-F03-09` | Lệnh lô cập nhật nhiều phòng: BatchOperation dòng là phòng, tự chia lô CF-10, mã chống lặp mỗi lô con, ba kết quả từng dòng | lệnh | F03-02; MOD-06 khung lô (F11-01) | L | BR-M05-086,107; AC-M05-098..099,117,145,147..148,156 | Mỗi dòng một TX-12; ERR-DAY dừng lô; chỉ lưu kết quả Thành công và ERR-STATE theo RequestId |
| `ST-M05-F03-10` | Thử lại dòng lỗi trong chính BatchOperation, phát EV-26 mới mỗi lần lô sang trạng thái cuối | lệnh | F03-09 | M | BR-M05-087,105; AC-M05-100,117,144..145,147 | EV-26 không mang mã đơn nên MOD-14 bỏ qua; ERR-BUSY của dòng không dừng lô |
| `ST-M05-F03-11` | Tiếp tục lô Dừng do ERR-DAY sau khi xác nhận ngày hệ thống mới | lệnh | F03-09 | M | BR-M05-108; AC-M05-148 | Gửi lại cùng RequestId với ExpectedDate cũ không thay xác nhận ngày mới |
| `ST-M05-F03-12` | Đăng ký loại thao tác cập nhật buồng phòng vào khung lô của hộp thoại đơn: phòng-đơn ánh xạ sang phòng, bỏ qua phòng-đơn chưa có phòng | lệnh | F03-09; MOD-06 EP-16 | M | BR-M05-086; AC-M05-098..099,117,145,147,156 | Trần CF-10 chỉ chặn lô thuộc một đơn (ERR-LIMIT); ghi vào BatchOperationItem bằng RoomId |
| `ST-M05-F03-13` | Chờ khoá Room tối đa CF-31 cộng 5 giây khi Đóng ngày giữ khoá rồi trả ERR-BUSY, không lưu theo RequestId | lệnh | F03-02; MOD-11 TX-08 | M | BR-M05-105; AC-M05-144..145 | Không lấy khoá chia sẻ TimeSystem; áp cho cập nhật tay, đổi nhanh và từng dòng lô |
| `ST-M05-F03-14` | Công bố ba cột buồng phòng qua VW-07 cho MOD-06 (cảnh báo Check-in, hộp thoại Check-out, PrevHousekeepingStatus) và MOD-15 | khung nhìn | F00-01; MOD-02 VW-07 | S | BR-M05-051,074..075,089; AC-M05-054,058,082..083,102 | Check-in và hoàn tác Check-in không đổi cột (BR-M05-051, BR-M05-075) |
| `ST-M05-F03-15` | Giao diện hộp thoại cập nhật một phòng: trạng thái, ghi chú, nhãn chỉ đọc, dòng Cập nhật lần cuối | giao diện | F03-02 | M | BR-M05-043..045,056; AC-M05-048..050,063,156 | Nhãn Ghi chú nâng cao chỉ hiển thị; ô chỉ đọc khi thiếu mã M05-F03-EDIT |
| `ST-M05-F03-16` | Giao diện hộp thoại Đặt trạng thái cho N phòng: bảng kết quả gộp mọi lô, nút Thử lại, nút Tiếp tục và hộp xác nhận ngày | giao diện | F03-09, F03-10, F03-11 | L | BR-M05-086..087,107..108; AC-M05-098..100,117,145,147..148,156 | RequestId sinh một lần khi mở hộp thoại; đóng hộp thoại lô vẫn chạy tiếp |
| `ST-M05-F03-17` | Giao diện năm nút đổi nhanh trên hàng phòng chế độ gọn | giao diện | F03-04, F02-07 | S | BR-M05-088; AC-M05-101 | Nút của giá trị đang hiện ở trạng thái đã chọn; khoá khi hàng đang xử lý |
| `ST-M05-F03-18` | Kiểm thử đồng thời và sự kiện: hai người cùng đổi, EV-08 sau cập nhật, EV-27, EV-10 với Mở lại ngày, ERR-BUSY lúc Đóng ngày, lô lớn gửi lại | kiểm thử | F03-01 đến F03-17; MOD-06 F07, F14; MOD-11 | L | toàn bộ AC của file 07_nghiem-thu_F03.md (41 mã) | Cần môi trường có MOD-06 và MOD-11 thật hoặc bản giả có khoá thật |
| `ST-M05-F04-01` | Dữ liệu và khung nhìn hộp thoại: điền sẵn Khách lẻ, hình thức thanh toán và nguồn đặt phòng đang Sử dụng, giờ chuẩn CF-07 | khung nhìn | F00-02; MOD-03 VW-09; MOD-01 VW-10 | M | BR-M05-057,060..061,104; AC-M05-064,067..068,128,135,138,153 | Chỉ nhóm (a) của VW-09; đối tác cùng HotelId (INV-37) |
| `ST-M05-F04-02` | Kiểm sơ bộ ô được chọn: ngày nhận không nhỏ hơn D, không khoá hiệu lực, chưa bị giữ (VW-02 dạng theo phòng, thuê giờ theo phút) | khung nhìn | F04-01; MOD-06 VW-02; MOD-02 VW-07 | M | BR-M05-058,067,103; AC-M05-065,074,110..111,137,151 | Chỉ kiểm sơ bộ; chốt cuối là MOD-06 (ERR-ROOM) |
| `ST-M05-F04-03` | Lệnh tạo đơn: gọi CMD-01 theo phòng, một RequestId mỗi ý định, hiện nguyên văn thông điệp ERR-ROOM, ERR-LIMIT, ERR-BUSY, thiếu giá | lệnh | F04-02; MOD-06 CMD-01 (F02-03) | M | BR-M05-066..067,069..070,072,105; AC-M05-073..074,076..077,079,110,130,137,146,149,154 | Gửi lại cùng RequestId trả đơn cũ (ERR-DUP); MOD-05 không ghi bảng nào |
| `ST-M05-F04-04` | Chọn nhiều phòng tối đa CF-10 cùng khoảng ngày, nhập số khách một lần, IsVisitors luôn false | giao diện | F04-02 | M | BR-M05-094..095; AC-M05-110..112,154 | Phòng thứ CF-10 cộng 1 bị từ chối ở giao diện và ERR-LIMIT ở máy chủ |
| `ST-M05-F04-05` | Người đặt có điện thoại hoặc email, OnlineCode không trùng đơn khác, ghi chú và bữa sáng | giao diện | F04-03 | S | BR-M05-062,100..101; AC-M05-069,129..130,134,152..153 | D88; MOD-06 từ chối khi thiếu (BR-M06-185); định dạng do MOD-06 quy định |
| `ST-M05-F04-06` | Thuê giờ: giờ nhận làm tròn, giờ trả bằng giờ nhận cộng 1, giá thủ công khoá, thông điệp thiếu bảng giá giờ | giao diện | F04-03 | M | BR-M05-063,065,069,109; AC-M05-070,072,076,112,135,149..151 | OQ-M05-038; kiểm khoảng chiếm theo phút khi đổi RentalType |
| `ST-M05-F04-07` | Bảng màu tám màu cho ColorVisitors và hiển thị mã đơn sau khi tạo | giao diện | F04-03 | S | BR-M05-072,110; AC-M05-079,152 | OQ-M05-039; Lịch vẽ mọi mã màu hợp lệ do nguồn khác ghi |
| `ST-M05-F04-08` | Giao diện kéo chọn khoảng ngày, giữ Ctrl hoặc công tắc Chọn nhiều phòng, hộp thoại riêng của MOD-05 | giao diện | F01-06; F04-02, F04-04 | L | BR-M05-058..059,094; AC-M05-065..066,110..111,137,151 | Ô nhóm khu, nhóm tầng, khối Chưa gán phòng không phản ứng |
| `ST-M05-F04-09` | Hai nút Lưu và Lưu và mở đơn; không tự Check-in; giá thủ công cần mã nhạy cảm | giao diện | F04-03; F00-09 | S | BR-M05-065,071..073; AC-M05-072,078..080,112,150 | Mở hộp thoại sửa đơn của MOD-06 sau khi tạo |
| `ST-M05-F04-10` | Kiểm thử tạo đơn kéo thả: hai lễ tân cùng ô, gửi lại RequestId, thiếu giá, thuê giờ thiếu bảng giá, đơn nhiều phòng | kiểm thử | F04-01 đến F04-09; MOD-06 CMD-01 | M | toàn bộ AC của file 07_nghiem-thu_F04.md (34 mã) | Cần MOD-06 CMD-01 chạy thật để thử ERR-ROOM |

## 7. Nhóm kiểm thử khó phải có

| Nhóm | Tình huống bắt buộc | Dải AC | Story |
|---|---|---|---|
| Quyền khách sạn | Gọi thẳng API với `RoomId` của phòng khách sạn khác cho Lịch, Bảng, cập nhật buồng phòng và tạo đơn: từ chối, không trả dữ liệu, không ghi | AC-M05-001,126,155 | F00-02, F04-10 |
| Trạng thái hiển thị và ô đếm | Ví dụ số: khách sạn 20 phòng, 3 Hỏng, 4 Đang ở, 2 Sắp trả, 3 Đã đặt, Tổng 17 và Trống 8; phòng thuê giờ 15:00 đến 18:00 chỉ đếm vào Sắp trả của ngày nhận; Bẩn tính chéo; hộp chọn không đổi số | AC-M05-005..014,040,044,047,087..088,119,131,136..137,139..140,160 | F00-04, F00-05, F01-09, F02-09 |
| So sánh-rồi-ghi hai người | Hai người cùng đổi một phòng: người sau nhận `ERR-STATE`; bấm lại sau mất phản hồi nhận "Không có thay đổi"; chỉ đổi ghi chú không xung đột trạng thái | AC-M05-051..052,081,101,113,143..144 | F03-02, F03-18 |
| `ERR-BUSY` lúc Đóng ngày | Đóng ngày giữ khoá `Room` quá CF-31 giây cộng 5 giây: lệnh cập nhật tay, đổi nhanh, tạo đơn kéo thả trả "Hệ thống đang đóng ngày", không ghi, không lưu theo `RequestId`; dòng lô Lỗi mã `ERR-BUSY` Thử lại được và không dừng lô | AC-M05-144..146 | F03-13, F03-18, F04-10 |
| Bộ xử lý sự kiện đồng bộ | Check-out đặt Dirty trong cùng giao dịch; có cập nhật sau giờ rời thực thì không đặt Dirty và không phát EV-16; Đổi phòng đặt Dirty phòng cũ kể cả DoNotDisturb; hoàn tác Check-out trả đúng trạng thái trước khi chưa ai cập nhật sau; bộ xử lý lỗi làm Check-out thất bại | AC-M05-054..057,103..105 | F03-05, F03-06, F03-07, F03-18 |
| EV-10 và Mở lại ngày | CF-27 Bật: Dirty phòng đang ở theo lô con CF-11, trừ DoNotDisturb, phòng đã Dirty, phòng cập nhật sau giờ đóng, phòng vừa Check-in ngày mới; CF-27 Tắt: không làm gì; Mở lại ngày không hoàn tác; chạy lặp theo `EventId` | AC-M05-106..107,109,157..159 | F03-08, F03-18 |
| Lô lớn | Ví dụ số: chọn 250 phòng với CF-10 bằng 100: ba lô 100, 100, 50, mỗi lô con 50; ngày hệ thống đổi giữa lô thì lô dừng `ERR-DAY` và dòng chưa chạy ghi "Chưa xử lý (ERR-DAY)"; Tiếp tục chỉ chạy dòng chưa có kết quả; gửi lại cùng `RequestId` không chạy lại dòng Lỗi; Thử lại phát EV-26 mới | AC-M05-094,098..100,117,145,147..148,156 | F03-09, F03-10, F03-11, F03-18 |
| Tạo đơn kéo thả đồng thời | Hai lễ tân chọn cùng ô: người sau nhận `ERR-ROOM` nêu `BookingReference`; gửi lại cùng `RequestId` trả đơn cũ; thiếu giá một đêm chặn nêu ngày; thuê giờ thiếu bảng giá `THIEU_MOC_GIO`; chọn quá CF-10 phòng | AC-M05-065,074,077,110..111,137,146,151 | F04-03, F04-04, F04-10 |
| Khoá hiệu lực nửa mở | Khoá `EffectiveFrom` bằng ngày trả không chặn; khoá hiệu lực rỗng không chặn; phòng Hỏng còn phòng-đơn Checkin có khoá bắt đầu từ ngày trả trở đi | AC-M05-005,035,047,065,087..088,111,118..119,136..137,151 | F00-04, F01-05, F04-02 |
| NA-35 | 201 khoá quá hạn trả 200 dòng chi tiết nhóm theo tầng kèm tổng; khoá OutOfService không bao giờ vướng; `ActorUser` trống hiện Không xác định; không chặn đóng ngày | AC-M05-120..127 | F02-08, F02-09 |
| Thuê giờ | Phòng-đơn thuê giờ qua nửa đêm, ngày nhận bằng ngày trả, giờ mặc định cộng 1 giờ, giá thủ công khoá | AC-M05-006..007,011,044,070,135,139,151 | F00-04, F04-06 |
| Hiệu năng | Khách sạn 300 phòng: bảy hoặc mười hai ô đếm trong 3 giây (OQ-M05-031); thanh đơn của 50 phòng có hơn 100 phòng-đơn trong khoảng xem không bị thiếu | AC-M05-027,029,114,116,131,139..140 | F00-05, F01-02, F01-09 |
| Dữ liệu cá nhân | Bảng chi tiết phòng không hiện số giấy tờ, chỉ khách đang ở | AC-M05-017,044,097,124,155 | F02-03 |

## 8. Điểm mở chặn việc cài và giả định tạm

### 8.1 Điểm mở của SRS ảnh hưởng thiết kế

Chưa có điểm mở nào chặn hoàn toàn việc cài; mọi điểm dưới đây có mặc định đã áp trong quy tắc. Cột Mức: "Không chặn" là cài theo mặc định rồi đổi sau; "Chặn một phần" là phần việc nêu tên phải chờ.

| Mã OQ | Điều chưa chắc | Ảnh hưởng đến story | Mặc định đề xuất để cài | Mức |
|---|---|---|---|---|
| OQ-M05-001 | Làm mới định kỳ hay đẩy tức thời | F00-07 | Nạp lại tối đa 30 giây một lần khi màn hình hiện; đẩy tức thời để bản sau | Không chặn |
| OQ-M05-003 | Cách tính phần trăm ở hàng công suất | F01-03 | Giữ chia Tổng nhân 100; báo cáo Occupancy của MOD-15 tính riêng | Không chặn |
| OQ-M05-004, 020 | Phòng Booked quá ngày nhận; huy hiệu Đến hôm nay hiện ở ô nào | F00-04, F02-01 | Tính Đã đặt khi VW-02 báo giữ ở đêm D; huy hiệu ở ô Sắp trả và Đã đặt | Không chặn |
| OQ-M05-008, 009, 021 | Nguồn đặt phòng bắt buộc không; ghi đè nhóm nguồn khách; số khách nhiều phòng | F04-01, F04-04 | Không bắt buộc; chỉ đọc; nhập một lần áp mọi phòng, `IsVisitors` false | Không chặn |
| OQ-M05-012 | Màn Cập nhật phòng của bản cũ dở dang | F03-15 | Không giữ; làm mới theo SM-04 và GAP-15 | Không chặn |
| OQ-M05-015 | Ô đếm tính trên toàn khách sạn hay sau bộ lọc | F00-05, F01-07 | Sau bộ lọc, không phụ thuộc phần đã nạp; hộp chọn không đổi số | Không chặn |
| OQ-M05-023 | Trạng thái hiển thị Không làm phiền | F00-04, F02-02 | Có: trạng thái thứ chín, ô đếm và hộp chọn riêng | Không chặn |
| OQ-M05-024 | Đổi riêng ghi chú có đổi `HousekeepingUpdatedAt` không | F03-03 | Không | Không chặn |
| OQ-M05-029 | `FixLink` của NA-35 mở thẳng danh sách khoá của phòng ở MOD-02 | F02-08 | Mở danh sách khoá của phòng kèm mã khoá nếu MOD-02 nhận, không thì chỉ mở danh sách | Chặn một phần: cần MOD-02 chốt đường dẫn |
| OQ-M05-031 | Thời hạn nạp ô đếm | F00-05, F01-09 | 3 giây cho 300 phòng đo ở máy chủ | Không chặn |
| OQ-M05-032 | Bảng chi tiết phòng có hiện số giấy tờ không | F02-03 | Không hiện | Không chặn |
| OQ-M05-038, 039 | Giờ mặc định khi thuê giờ; bảng màu tám màu | F04-06, F04-07 | Giờ hiện tại cắt giây, giờ trả cộng 1 giờ; tám màu của BR-M05-110 | Không chặn |
| OQ-M05-040 | Bảng chi tiết hiện khách đã gỡ không | F02-03 | Chỉ khách đang ở | Không chặn |
| OQ-M05-041 | Mở lại ngày có trả Dirty của EV-10 về trạng thái trước không | F03-08 | Không hoàn tác; nhân viên cập nhật tay | Không chặn; chờ người dùng xem |

### 8.2 Mâu thuẫn, chỗ lạ và việc cần thoả thuận giữa các module

Mỗi dòng một điều; không sửa SRS, chỉ ghi để người duyệt xử lý.

| Mã | Điều phát hiện | Nơi nêu trong SRS | Đề nghị |
|---|---|---|---|
| M05-D1 | `BatchOperationItem` do nền tảng làm chủ, MOD-05 cần dòng là phòng (RoomId) và từ hộp thoại đơn là phòng-đơn ánh xạ sang phòng; SRS chưa nêu cột đối tượng dòng chứa kiểu nào | `05_du-lieu.md` (không có hàng cho bảng lô), DC-13, BR-M05-086 | Xác nhận với nền tảng trước khi cài F03-09; mặc định cột kiểu đối tượng và mã đối tượng |
| M05-D2 | MOD-05 làm chủ ba cột nhưng bảng `Room` thuộc MOD-02; ba bộ xử lý đồng bộ (EV-08, EV-04, EV-27) ghi cột này bên trong giao dịch của MOD-06. D23 nói ghi chéo qua lệnh CMD, trong khi MOD-05 không công bố CMD nào | `06_tich-hop.md` dòng cuối, BR-M05-014, hợp đồng mục 2.1 | Thống nhất cơ chế: bộ xử lý sự kiện chạy cùng kết nối và cùng giao dịch với bên phát; nếu mỗi module một ngữ cảnh dữ liệu riêng thì cần giao diện ghi ba cột do MOD-05 công bố |
| M05-D3 | Nhiều OQ vẫn ghi trạng thái mở dù mặc định đã áp trong BR và AC (OQ-M05-004, 008, 009, 012, 015, 020, 021, 023, 024, 039, 040) | `08_diem-mo.md` | Người duyệt chốt để đóng; không ảnh hưởng cài đặt |
| M05-D4 | EV-16 và việc làm mới Lịch: SRS dựa vào nạp lại 30 giây (BR-M05-017), nhưng EV-16 phát ra chưa có bên nhận | BR-M05-048, EP-04 | Không cần làm thêm giai đoạn này; ghi để khi đẩy tức thời (OQ-M05-001) thì EV-16 là điểm gắn |

### 8.3 Giả định tạm khi cài

- Giả định công nghệ ở đầu file: .NET 10, Angular 21 trở lên, một cơ sở dữ liệu nhiều khách sạn, core qua adapter.
- Khi MOD-06 hoặc MOD-11 chưa có khung nhìn, dùng bản giả trả dữ liệu theo đúng cột công bố của SRS; không đọc thẳng bảng của MOD-06.
- Mã lỗi `ERR-INPUT` cho đầu vào sai ở MOD-05 là đề xuất theo hợp đồng mục 7; SRS của MOD-05 chỉ nêu thông điệp.
- Điểm vào REST ở mục 3 là đề xuất, đổi được khi kiến trúc BMAD chốt.

### 8.4 Phần chưa đọc

Đã đọc trọn `00_index.md`, `01_quy-tac-chung.md` (qua bảng quy tắc), `05_du-lieu.md`, `06_tich-hop.md`, bảng hành động, quy tắc và trường dữ liệu của bốn file chức năng, `08_diem-mo.md` (chỉ điểm mở còn mở). Chưa đọc từng dòng: nội dung bảng luồng LF-M05-01 đến LF-M05-11, mục Mục đích và Hậu điều kiện của file chức năng, `09_truy-vet.md`, `10_kiem-tra.md`, và lời văn từng AC (chỉ dùng cột Quy tắc liên quan để ghép dải mã). Chưa đọc ngoài MOD-05: nội dung mục 7 (TX), mục 8 (INV) và mục 11 (CF) của hợp đồng ngoài các hàng đã tra bằng mã.

## 9. Thứ tự cài đề xuất trong module

| Bước | Việc | Story hoặc nhóm story | Điều kiện để bắt đầu |
|---|---|---|---|
| 1 | Nền dữ liệu và truy cập: ba cột `Room`, khung HotelId, nhật ký, mã hành động | F00-01, F00-02, F00-08, F00-09 | MOD-02 đã có bảng `Room` và core adapter |
| 2 | Ghi buồng phòng một phòng và công bố cột | F03-01, F03-02, F03-03, F03-04, F03-13, F03-14 | Bước 1 |
| 3 | Nối khung nhìn của module khác (bản giả nếu chưa có): tập phòng, ngày hệ thống | F00-03, F00-06 | MOD-02 VW-07, MOD-11 VW-01 |
| 4 | Trạng thái hiển thị và bộ đếm | F00-04, F00-05 | MOD-06 VW-02, VW-03 |
| 5 | Bảng phòng (đọc) và giao diện cập nhật một phòng | F02-01 đến F02-05, F02-07, F03-15, F03-17 | Bước 2 đến 4 |
| 6 | Lô cập nhật nhiều phòng | F02-06, F03-09, F03-10, F03-11, F03-12, F03-16 | Bước 5; khung lô của MOD-06 (F11-01) cho F03-12 |
| 7 | Lịch phòng | F01-01 đến F01-08 | Bước 4; MOD-06 VW-03 lọc 50 `RoomId` |
| 8 | Bộ xử lý sự kiện đồng bộ và không đồng bộ, cùng lúc với giao dịch của MOD-06 | F03-05, F03-06, F03-07, F03-08 | MOD-06 F07-05, F06-01, F14-02; MOD-11 EV-10 |
| 9 | Tạo đơn kéo thả | F04-01 đến F04-09 | MOD-06 CMD-01 chế độ theo phòng (F02-03 của MOD-06), MOD-03 VW-09 |
| 10 | Kiểm NA-35 vào cổng đóng ngày | F02-08 | MOD-11 GATE-05 và MOD-02 VW-07 có `CreatedUser`, `CreatedDate` |
| 11 | Kiểm thử từng chức năng rồi kiểm thử tích hợp với MOD-06 và MOD-11 | F01-09, F02-09, F03-18, F04-10 | Các bước trên |
