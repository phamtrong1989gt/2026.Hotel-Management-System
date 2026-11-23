---
id: PLAN-MOD-11
type: plan
module: MOD-11
title: Kế hoạch code MOD-11 Đóng ngày (Night Audit)
version: 0.1
status: draft
srs_version: 0.15
contract: SRS-FLOWS@0.4.47
updated: 2026-11-20
---
# Kế hoạch code MOD-11 Đóng ngày (Night Audit)

Giả định công nghệ (người dùng đã đồng ý, không phải điều SRS quy định): backend .NET 10 kiến trúc modular monolith, mỗi MOD là một module có ranh giới dữ liệu và giao diện công bố qua khung nhìn VW, lệnh CMD, sự kiện EV, cổng GATE; giao diện Angular 21 trở lên; cơ sở dữ liệu quan hệ có giao dịch và khoá mức dòng; một cơ sở dữ liệu cho công ty, nhiều khách sạn, mọi truy vấn kèm `HotelId`; đăng nhập, phân quyền theo mã hành động và nhật ký (`AuditLog`) do core của người dùng cung cấp qua một adapter. Cách core thực hiện chưa biết.

Cách đọc file này: mã BR, AC, OQ, VW, CMD, EV, TX, GATE, NA, XF, CF, INV, DC, GAP trỏ vào `SRS/docs/modules/MOD-11_dong-ngay/` (file chức năng `04_F01` đến `04_F06`, `01_quy-tac-chung.md` có danh mục NA, `05_du-lieu.md`, `06_tich-hop.md`, `07_nghiem-thu*.md`, `08_diem-mo.md`) và hợp đồng `SRS/docs/03_luong-xuyen-module.md` (mục 3.4 cổng, mục 3.5 danh mục NA, mục 7 khoá). Kích cỡ story: S khoảng một ngày, M hai đến ba ngày, L bốn đến sáu ngày cho một người; không có XL vì XL đã tách. Nhóm `F00` là việc nền chung của module, không phải chức năng của SRS. Tên điểm vào API và tên lớp trong file này là đề xuất.

## 1. Tóm tắt

| Mục | Nội dung |
|---|---|
| Tầng và đợt | Tầng 1 Nền (mục 3.1 hợp đồng). Làm hai lần: đợt 2 chỉ phần ngày hệ thống M11-F01 (nhận EV-18, công bố VW-01) vì mọi module đọc ngày qua VW-01; đợt 4 hoàn thiện Đóng ngày, Mở lại ngày, Sửa ngày hệ thống và Rà soát (M11-F02 đến M11-F06) khi MOD-05, MOD-06, MOD-07, MOD-08, MOD-10 và MOD-12 đã đăng ký kiểm vào GATE-05 và GATE-06 |
| Phụ thuộc xuống | Chỉ MOD-02 (nhận EV-18 khi tạo khách sạn; VW-07: `Hotel`, CF-12, CF-30, CF-31, CF-32, `Room`, `RoomType`, `Zone`, `RoomBlock`). MOD-05, MOD-06, MOD-07, MOD-08, MOD-09, MOD-10, MOD-12, MOD-16 KHÔNG nằm trong `depends_on`: họ đăng ký kiểm vào cổng do MOD-11 làm chủ |
| Module phụ thuộc vào module này | `used_by` ở khối YAML gồm MOD-05, MOD-06, MOD-07, MOD-08, MOD-09, MOD-12, MOD-13, MOD-14, MOD-15, MOD-16 (đọc VW-01); MOD-10 không có trong YAML nhưng nhận EV-10, EV-11 và đăng ký kiểm GATE-05, GATE-06 (mục 8.3 dòng S-5); MOD-14 nhận EV-10 và EV-23; MOD-15 đọc VW-14 |
| Quy mô SRS | 6 chức năng (M11-F01 đến M11-F06), 107 BR, 206 AC, 32 OQ trong đó 11 còn mở, 1 luồng LF, 11 mã hành động (3 mã nhạy cảm: `M11-F02-CLOSE_DAY`, `M11-F03-REOPEN_DAY`, `M11-F05-SET_DATE`; mã `M11-F05-SET_DATE` và `M11-F05-VIEW` khai `default: deny`), 37 mã kiểm NA trong danh mục (31 cặp bắt buộc theo NA-32) |
| Mức rủi ro | Cao: Đóng ngày giữ khoá độc quyền `TimeSystem` của cả khách sạn trong lúc chạy song song hàng chục kiểm, mọi giao dịch ghi của mọi module xếp hàng sau khoá này; chạy sai thứ tự khoá hoặc để kiểm giữ khoá lâu làm cả khách sạn đứng, còn sai ranh giới ngày thì tiền của một ngày lọt sang ngày khác |
| Việc nền tảng phải có trước | `CommandRequest`, `EventOutbox` và giao ít nhất một lần, hàm đếm sự kiện chưa giao theo `HotelId` và tuổi (DC-18), chỗ lưu tạm dùng chung cho kết quả Rà soát, ghi `AuditLog` của core trong cùng giao dịch (xem mục 8 dòng N-1, N-4) |
| Story trong file này | 34 story: 7 S, 18 M, 9 L, không có XL (chi tiết mục 6) |

## 2. Mô hình dữ liệu cần cài

### 2.1 Bảng do MOD-11 làm chủ (ba bảng)

| Bảng | Cột chính và ràng buộc | Khoá duy nhất hoặc chỉ mục bắt buộc | Nguồn mã | Ghi chú cài đặt |
|---|---|---|---|---|
| `TimeSystem` | `Id`; `HotelId` tham chiếu `Hotel.Id`; `Date` (ngày hệ thống, giờ 00:00:00); không có cột audit | Duy nhất (`HotelId`): đúng một dòng mỗi khách sạn (INV-24) | `05_du-lieu.md`; BR-M11-010, BR-M11-011, BR-M11-012; INV-24 | `Date` chỉ đổi qua TX-08 (Đóng ngày, Mở lại ngày) và TX-18 (Sửa ngày hệ thống); mọi lần đổi có dòng `NightAuditLog` đi kèm. Đây là hàng bị khoá chia sẻ bởi hầu hết giao dịch ghi của mọi module, nên thiết kế là một hàng nhỏ riêng, không chung bảng với dữ liệu khác |
| `NightAuditLog` (cột nghiệp vụ) | `Id`; `HotelId`; `Date` (ngày được thao tác); `Action` 0 Close, 1 Reopen, 2 SetDate; `UserId` (mã người dùng của core, tên cột khác `CreatedUser`, OQ-M11-006); `CreatedDate`; `Note`; `PreviousDate` (chỉ dòng SetDate) | Chỉ mục (`HotelId`, `Id` giảm dần) để tìm "dòng mới nhất" và "dòng Close mới nhất chưa bị Mở lại" | BR-M11-024, BR-M11-045, BR-M11-071, BR-M11-099; INV-01 | Chỉ ghi thêm. Giá trị `Action` mới chỉ thêm cuối và phải khai nhóm (CR-02, CR-11); điều kiện "dòng mới nhất là Close" viết theo danh sách cho phép, giá trị chưa khai nhóm bị từ chối an toàn. `Note` của Reopen và SetDate là lý do bắt buộc |
| `NightAuditLog` (cột kết quả kiểm và niêm phong, thêm ở 0.4.10, chỉ dòng Close) | `CheckCount` int; `WarningCount` int; `CheckSummary` nvarchar(max); `CheckDurationMs` int; `SealTransactionCount` int không âm; `SealRevenue`, `SealPayment`, `SealCash` decimal(15,2) giữ dấu lưu của `Total` | Không | BR-M11-085, BR-M11-086, BR-M11-099; INV-29 | Trống ở dòng Close cũ, dòng Reopen và dòng SetDate. `HighWarningCount` KHÔNG phải cột, tính ra từ `CheckSummary` (OQ-M11-018). `CheckSummary` gồm các phần ngăn bằng dấu chấm phẩy, mỗi cặp (mã kiểm, mức) một phần dạng `mã kiểm:mức:số vướng:số vướng theo người:lý do`, tách tại bốn dấu hai chấm đầu tiên; mức `R`, `W`, `H` |
| `NightAuditAvailability` | `NightAuditLogId` (tham chiếu dòng Close); `RoomTypeId`; `AvailableRooms` int | Khoá chính (`NightAuditLogId`, `RoomTypeId`) (đề xuất của SRS) | BR-M11-060, BR-M11-064; INV-01 | Chỉ ghi thêm trong TX-08 của Đóng ngày; mỗi loại phòng có ít nhất một phòng thuộc khu vực cho thuê một dòng, kể cả `AvailableRooms` bằng 0. Mở lại ngày không sửa, không xoá; lần Đóng lại ghi dòng Close mới cùng các dòng mới |

### 2.2 Dữ liệu MOD-11 chỉ đọc, hằng số và hạ tầng

| Bảng | Cột chính và ràng buộc | Khoá duy nhất hoặc chỉ mục bắt buộc | Nguồn mã | Ghi chú cài đặt |
|---|---|---|---|---|
| `Hotel` (MOD-02) | `ReopenDayWithinHours` (CF-30, số nguyên giờ từ 0 đến 8760, mặc định 0 từ hợp đồng 0.4.46, trống là không giới hạn); `GateRunTimeoutSeconds` (CF-31, từ 5 đến 295, mặc định 60, không nhỏ hơn CF-12); `DataScanMaxDays` (CF-32, mặc định 31); CF-12 mặc định 15 giây | - | VW-07; BR-M11-058, BR-M11-075, BR-M11-081, BR-M11-091 | Đọc qua VW-07, không truy vấn thẳng bảng. Mặc định CF-30 bằng 0 nghĩa là Mở lại ngày mặc định không dùng được (OQ-M11-031) |
| `Room`, `RoomType`, `Zone`, `RoomBlock` (MOD-02, MOD-05) | Phòng đang sử dụng thuộc khu vực cho thuê phòng; `EffectiveFrom`, `EffectiveTo`, `IsOverdue` của khoá phòng | - | VW-07; BR-M11-060 | MOD-11 KHÔNG tự suy hiệu lực khoá phòng; công thức cùng nghĩa `TotalRooms` của VW-02 |
| Danh sách kiểm bắt buộc NA-32 | 31 cặp (mã kiểm, module trả) viết bằng chuỗi, không phải mã của module khác | - | BR-M11-083; CR-06 | Giá trị khởi tạo của bản 0.4.10; thêm hoặc bớt cặp là thay đổi theo CR-08. Đề xuất lưu như cấu hình của MOD-11, không như mã cứng trong từng kiểm |
| Hằng số giai đoạn 1 | `EventPendingMinutes` 15; `ObstacleDetailMax` 200; `SummaryActorMax` 5; `ActorCountMax` 20; `ScanRunMaxAge` bằng số ngày của khoảng nhân CF-31 giây cộng 300 giây | - | BR-M11-102 | Không có ô cấu hình ở giai đoạn 1; đặt thành hằng có tên để sau đổi sang cấu hình (CR-07) |
| Chỗ lưu tạm kết quả Rà soát | Theo bộ ba (người dùng, khách sạn, `ScanRunId`): dòng kết quả, vướng, bảng đếm theo người, tiến độ, trạng thái lượt (Đang chạy, Xong, Đã dừng, Lỗi, Hết hạn) | TTL 60 phút kể từ lần đọc cuối | BR-M11-104; OQ-M11-022 | Không phải bảng nghiệp vụ, không nhật ký, không giao dịch; dùng chỗ lưu tạm dùng chung cho mọi máy chủ ứng dụng của khách sạn (OQ-M11-022) |
| `CommandRequest`, `EventOutbox`, DC-18, `AuditLog` (core) | Khoá chống lặp (`HotelId`, `RequestId`); phong bì sự kiện EV-10, EV-11, EV-23; đếm sự kiện chưa giao theo `HotelId` và tuổi | Duy nhất (`HotelId`, `RequestId`) | DC-08, DC-10, DC-18; BR-M11-032, BR-M11-084 | MOD-11 không tự đọc `EventOutbox`, chỉ gọi hàm DC-18. Nhật ký core của Đóng ngày ghi trong cùng giao dịch TX-08 (chờ core xác nhận CO-7, OQ-M11-027) |

### 2.3 Dữ liệu khởi tạo (seed)

| Dữ liệu | Giá trị | Nguồn mã | Ghi chú |
|---|---|---|---|
| `TimeSystem` của khách sạn mới | Không seed: tạo đúng một dòng khi nhận EV-18 với ngày bắt đầu hợp lệ (không quá ngày đồng hồ cộng một, không trước 2000-01-01) | BR-M11-010, BR-M11-011 | EV-18 đồng bộ trong giao dịch tạo khách sạn: MOD-11 từ chối thì khách sạn không tạo được |
| Danh sách kiểm bắt buộc NA-32 | 31 cặp liệt kê ở BR-M11-083 (NA-02 đến NA-08, NA-11 đến NA-31 với NA-21 hai cặp, NA-34, NA-35) | BR-M11-083 | NA-36 của MOD-16 và NA-37 không có trong danh sách |
| Danh mục NA | Mã kiểm, module, mức, mã vướng, người thực hiện, cột Rà soát (bảng ở mục 3 của `01_quy-tac-chung.md`) | BR-M11-076 | MOD-11 làm chủ danh mục nhưng điều kiện chi tiết của từng kiểm do module đăng ký viết |

## 3. Lệnh ghi và giao diện lập trình đề xuất

Tên điểm vào dưới đây là đề xuất. Tiền tố chung `/api/hotels/{hotelId}`; `hotelId` khớp ngữ cảnh khách sạn đã chọn. Lệnh ghi (Đóng ngày, Mở lại ngày, Sửa ngày hệ thống) mang `requestId` sinh khi mở hộp thoại xác nhận và `expectedDate` là ngày hệ thống người dùng đang thấy; máy chủ kiểm đầu vào trước khi lấy khoá (BR-M11-106). Các điểm vào xem trước và Rà soát chỉ đọc, không lấy khoá `TimeSystem`. MOD-11 không có lệnh CMD công bố cho module khác; các hàng ghi "trong tiến trình" là giao diện nội bộ giữa module.

| Điểm vào đề xuất | Mã lệnh hoặc chức năng | Đầu vào chính | Mã lỗi | Khoá giao dịch TX | Ghi chú |
|---|---|---|---|---|---|
| `GET /system-date` | M11-F01-VIEW | - | Khách sạn chưa có `TimeSystem` trả thông điệp "chưa có ngày hệ thống" | Không | Ngày hệ thống, ngày đồng hồ UTC+7, số ngày trễ; đọc lại từ VW-01 (BR-M11-012) |
| `GET /night-audit/preview` | M11-F02-VIEW | Lọc module và mức; `recheck` | Vướng `QUA_THOI_GIAN`, `KIEM_TRA_LOI`, `KIEM_TRA_KHONG_DANG_KY` | Không khoá độc quyền | Chạy GATE-05 xem trước không khoá, trả đủ mọi vướng và một dòng kết quả cho mỗi kiểm kể cả khi đạt (BR-M11-030, BR-M11-077) |
| `POST /night-audit/closures` | M11-F02-CLOSE_DAY | `requestId`, `expectedDate`, `note` tối đa 500 ký tự, `checkReasons` (mã kiểm kèm lý do từ 10 đến 500 ký tự) | `ERR-INPUT`, `ERR-DAY`, `ERR-STATE` (thiếu lý do của mã kiểm cần lý do), `ERR-BUSY`, `ERR-DUP`; vướng Chặn trả danh sách | TX-08: `TimeSystem` độc quyền (chờ tối đa CF-31 giây), khi Close thêm `Room` chia sẻ ngay sau đó | Dừng ở vướng Chặn đầu tiên rồi rollback và chạy lại xem trước không khoá; ghi `NightAuditLog` Close, `NightAuditAvailability`, niêm phong, EV-10; lỗi ghi EV-23 bằng giao dịch riêng (BR-M11-024, BR-M11-082) |
| `GET /night-audit/reopen-preview` | M11-F03-VIEW | - | `DONG_CUOI_KHONG_PHAI_DONG_NGAY`, `QUA_THOI_HAN_MO_LAI` | Không | Chạy GATE-06 xem trước với `FromDate` là ngày hệ thống hiện tại (BR-M11-038) |
| `POST /night-audit/reopenings` | M11-F03-REOPEN_DAY | `requestId`, `expectedDate`, `expectedLogId`, `note` bắt buộc 1 đến 500 ký tự | `ERR-INPUT`, `ERR-DAY`, `ERR-STATE`, `ERR-BUSY`, `ERR-DUP` | TX-08: `TimeSystem` độc quyền | Lùi đúng một ngày, ghi Reopen, EV-11; không phát EV-23 (BR-M11-044 đến 046) |
| `GET /night-audit-logs` | M11-F04-VIEW | Khoảng ngày theo `Date`, loại (Tất cả, Đóng ngày, Mở lại ngày, Sửa ngày hệ thống), trang | - | Không | Mặc định `Id` giảm dần; dòng Close hiện số kiểm, số cảnh báo, số cảnh báo cao, thời gian kiểm, tóm tắt, bốn số niêm phong (BR-M11-054, BR-M11-090) |
| `GET /system-date/change-preview` | M11-F05-VIEW | `newDate` | Chặn theo BR-M11-065, BR-M11-066, BR-M11-067 | Không | Chạy GATE-06 với `FromDate` bằng nhỏ hơn của ngày mới và ngày hệ thống hiện tại (BR-M11-074) |
| `POST /system-date/corrections` | M11-F05-SET_DATE | `requestId`, `newDate`, `expectedDate`, `expectedLogId`, `note` bắt buộc | `ERR-INPUT`, `ERR-DAY`, `ERR-STATE`, `ERR-BUSY`, `ERR-DUP` | TX-18: `TimeSystem` độc quyền (chờ tối đa CF-31 giây) | Ghi `NightAuditLog` SetDate kèm `PreviousDate`, `AuditLog` cùng giao dịch; không phát sự kiện (BR-M11-070 đến 073) |
| `POST /data-scans` | M11-F06-RUN_SCAN | `scanFromDate`, `scanToDate` (không quá CF-32 ngày, không quá ngày hệ thống), bộ lọc module và mã kiểm | `ERR-INPUT` | Không lấy `TimeSystem` | Trả ngay `scanRunId`, chạy nền tuần tự theo ngày (BR-M11-091 đến 094, BR-M11-104, BR-M11-107) |
| `GET /data-scans/{scanRunId}` | M11-F06-VIEW | Trang, lọc module, mã kiểm | Hết hạn: "Kết quả rà soát đã hết hạn hoặc không tồn tại, hãy chạy lại." | Không | Đọc từ bản lưu tạm nên cùng một kết quả giữa các trang; tiến độ "Đã xong x trên n ngày" |
| `POST /data-scans/{scanRunId}/stop` | M11-F06-RUN_SCAN | - | - | Không | Dừng sau ngày đang xử lý; ngày chưa chạy hiện "Chưa rà soát xong" kèm Chạy lại riêng ngày |
| `GET /data-scans/{scanRunId}/export` | M11-F06-EXPORT | `format` Excel hoặc CSV | Khoá khi chưa có kết quả | Không | Xuất đúng kết quả đang hiển thị, ghi nhật ký core (BR-M11-096) |
| Trong tiến trình: `ISystemDateReader.GetAsync` | VW-01 | `HotelId` | - | Khoá chia sẻ `TimeSystem` do giao dịch của module gọi giữ | Mọi module đọc ngày chỉ qua đây (BR-M11-012) |
| Trong tiến trình: `INightAuditReader` | VW-14 | Khoảng ngày | - | Không | `NightAuditLog` và `NightAuditAvailability` cho MOD-15 |
| Trong tiến trình: `IGateCheck` và `IGateRegistry` | GATE-05, GATE-06 | Ngữ cảnh: `HotelId`, ngày D, `LastCloseAt`, `DayStartAt`, `DayEndAt`, `Mode`, `FromDate` | Vướng của từng kiểm | Chỉ đọc | Module khác đăng ký kiểm vào đây; MOD-11 chạy và gộp (mục 4.3) |
| Trong tiến trình: bộ xử lý EV-18 | Tạo `TimeSystem` | `HotelId`, ngày bắt đầu | Từ chối ngày không hợp lệ hoặc khách sạn đã có dòng | Trong giao dịch tạo khách sạn của MOD-02 | Đồng bộ; gặp lại EV-18 không tạo lần hai (BR-M11-010) |

## 4. Khung nhìn đọc công bố và tiêu thụ (VW), sự kiện phát và nhận (EV), cổng đăng ký (GATE), kiểm Đóng ngày (NA)

### 4.1 Khung nhìn MOD-11 công bố và tiêu thụ

| Khung nhìn | Chiều | Nội dung | Bên liên quan | Nguồn mã |
|---|---|---|---|---|
| VW-01 | Công bố | `HotelId`, `Date`; một giá trị, không có trạng thái riêng | Mọi module; MOD-06 và MOD-08 so với ngày đồng hồ để hiện dải cảnh báo ngày trễ | BR-M11-012; DC-01 |
| VW-14 | Công bố | `NightAuditLog` kể cả `PreviousDate` và tám cột kết quả kiểm và niêm phong; `NightAuditAvailability` | MOD-15 (báo cáo công suất, ADR, RevPAR) | BR-M11-052; XF-20 |
| VW-07 | Tiêu thụ | `Hotel`, CF-12, CF-30, CF-31, CF-32, `Room`, `RoomType`, `Zone`, ba cột của `RoomBlock` | MOD-02 | BR-M11-058, BR-M11-060 |

### 4.2 Sự kiện

| Sự kiện | Chiều | Payload chính | Nguồn mã |
|---|---|---|---|
| EV-18 Khách sạn được tạo | Nhận, đồng bộ | `HotelId`, ngày hệ thống bắt đầu | BR-M11-010, BR-M11-011 |
| EV-10 Ngày được đóng | Phát, không đồng bộ, ghi `EventOutbox` trong TX-08 | Mã `NightAuditLog` (mã đối tượng), ngày vừa đóng, `WarningCount`, `HighWarningCount`, thời điểm đóng trong phong bì; bên nhận MOD-10, MOD-05 (chỉ khi CF-27 bật), MOD-14 | BR-M11-024, BR-M11-087 |
| EV-11 Ngày được mở lại | Phát, không đồng bộ, ghi `EventOutbox` trong TX-08 | Mã `NightAuditLog` của dòng Reopen, ngày được mở lại; bên nhận MOD-10, MOD-09 | BR-M11-045 |
| EV-23 Đóng ngày lỗi | Phát bằng giao dịch riêng sau khi TX-08 rollback; MOD-14 nhận | Khách sạn, ngày, mã nguyên nhân `GHI_LOI`, `HET_HAN_CHO_KHOA` hoặc `LOI_KHAC`; chống trùng theo (khách sạn, ngày, mã nguyên nhân); không phát khi cổng chặn từ chối, không phát cho Mở lại và Sửa ngày | BR-M11-025 |

### 4.3 Cổng GATE và kiểm sẵn

| Cổng hoặc kiểm | Vai trò MOD-11 | Nội dung | Nguồn mã |
|---|---|---|---|
| GATE-05 Đóng ngày và Rà soát (`Mode` `Close` hoặc `Scan`) | Chủ cổng | Chạy song song mọi kiểm đã đăng ký, mỗi kiểm tối đa CF-12 giây, cả lần chạy tối đa CF-31 giây; bốn mức Chặn, Cảnh báo cần lý do, Cảnh báo, Cảnh báo cao; ngữ cảnh gồm D, `LastCloseAt`, `DayStartAt`, `DayEndAt` (khoảng nửa mở (`DayStartAt`, `DayEndAt`]) | BR-M11-017, BR-M11-077, BR-M11-079, BR-M11-081, BR-M11-099 |
| GATE-06 Mở lại ngày và Sửa ngày hệ thống | Chủ cổng | Tham số `FromDate`; kiểm sẵn dòng mới nhất là Close và còn hạn CF-30 (chỉ Mở lại) | BR-M11-033, BR-M11-063, BR-M11-075 |
| GATE-09 Ghi giao dịch tiền | Chỉ công bố ngày | MOD-11 KHÔNG đăng ký kiểm; MOD-08 tự đọc VW-01 lúc commit và trả `ERR-DAY` | BR-M11-013 |
| NA-01 | Kiểm sẵn | `NGAY_SAU_DONG_VUOT_DONG_HO` Chặn khi ngày D lớn hơn ngày đồng hồ; `DONG_TRUOC_NUA_DEM` Cảnh báo khi bằng | BR-M11-056 |
| NA-09, NA-10 | Kiểm sẵn | `KIEM_TRA_LOI` Chặn (kiểm không trả được kết quả); `QUA_THOI_GIAN` Chặn (vượt CF-12 hoặc chưa trả khi hết CF-31) | BR-M11-081 |
| NA-32 | Kiểm sẵn, chạy sau cùng | `KIEM_TRA_KHONG_DANG_KY` Chặn khi thiếu dòng kết quả của một cặp bắt buộc | BR-M11-083 |
| NA-33 | Kiểm sẵn | `SU_KIEN_CHUA_GIAO` Cảnh báo: sự kiện chưa giao quá 15 phút, không tính sự kiện không có bên nhận, qua DC-18 | BR-M11-084 |
| NA-37 | Kiểm sẵn | `NGAY_HE_THONG_TRE` Cảnh báo cần lý do khi ngày đồng hồ trừ ngày hệ thống từ 2 ngày; chỉ cảnh báo, không chặn | BR-M11-108 |

### 4.4 Danh mục NA do module khác đăng ký vào GATE-05 (MOD-11 chạy và gộp)

| Module đăng ký | Mã kiểm | Mức chính | Nguồn mã |
|---|---|---|---|
| MOD-05 | NA-35 `KHOA_PHONG_QUA_HAN` | Cảnh báo | BR-M11-076 |
| MOD-06 | NA-02 `PHONG_DEN_HAN_TRA` (Chặn), NA-03 `KHACH_CHUA_DEN` (Chặn từ 0.4.46), NA-04 `GIU_PHONG_QUA_HAN`, NA-25 (hai phần Chặn, hai phần Cảnh báo), NA-26 `TRANG_THAI_DON_LECH` (Cảnh báo cần lý do) | Chặn đến Cảnh báo cần lý do | BR-M11-018, BR-M11-019 |
| MOD-07 | NA-05 `KHAI_BAO_QUA_HAN`, NA-31 `KHAI_BAO_THIEU_HO_SO` | Cảnh báo | BR-M11-062 |
| MOD-08 | NA-06, NA-07, NA-15 đến NA-24, NA-34 | Xem kế hoạch MOD-08 mục 4.5 | BR-M11-020, BR-M11-021 |
| MOD-09 | NA-30 (ba phần a, b, c) | Cảnh báo | BR-M11-083 |
| MOD-10 | NA-08, NA-11, NA-12, NA-13, NA-14 | Xem kế hoạch MOD-10 mục 4.4 | BR-M11-022 |
| MOD-12 | NA-21 (phần kho, mọi kho), NA-27, NA-28, NA-29 | Cảnh báo đến Cảnh báo cần lý do | BR-M11-076 |
| MOD-16 (giai đoạn 2) | NA-36 `DON_KENH_CHO_XU_LY` | Cảnh báo; không thuộc danh sách bắt buộc | BR-M11-100 |

Với Mở lại ngày, GATE-06 còn có kiểm của MOD-08 (chưa có giao dịch hiệu lực hay phiếu thu gốc chưa bị đảo mang ngày từ `FromDate`; trang 100 không tính), MOD-06 (chưa có Check-in, Check-out, Huỷ, NoShow ghi ngày từ `FromDate`), MOD-12 (chưa có biến động kho ở mọi kho), MOD-10 (chưa có ca mở sau thời điểm Close; ca mở từ trước Close của mọi người dùng được miễn) và MOD-09 (chưa có hoá đơn Signed hoặc Issued ký sau thời điểm Close) (BR-M11-039 đến BR-M11-043).

## 5. Màn hình và thành phần giao diện

| Chức năng | Màn hoặc hộp thoại | Thành phần chính | Điều kiện hiện và khoá nút | Ghi chú |
|---|---|---|---|---|
| M11-F01 | Màn Ngày hệ thống | Ô Ngày hệ thống, ô Ngày đồng hồ UTC+7, ô Chênh lệch ngày, nút Làm mới | Luôn hiện, chỉ đọc; khách sạn chưa có `TimeSystem` thì nêu rõ | Dải cảnh báo ngày trễ từ hai ngày ở màn Folio và Check-in do MOD-08 và MOD-06 làm |
| M11-F02 | Màn Đóng ngày | Ô Ngày hệ thống, Ngày đồng hồ, Ngày sau khi đóng; tổng quan kết quả (số kiểm K, thời gian T, số vướng theo mức); bảng Vướng nhóm theo module (module có Chặn xếp trước); ô lọc Module và Mức; nút Kiểm tra lại; nút Đóng ngày | Nút Đóng ngày khoá khi còn vướng Chặn; chạy xem trước khi mở màn và khi bấm Kiểm tra lại | Không có đường đóng cưỡng bức (BR-M11-029); kết quả hiện cả kiểm đạt, không chỉ lỗi |
| M11-F02 | Hộp thoại xác nhận Đóng ngày | Danh sách vướng Cảnh báo và Cảnh báo cao; ô Lý do (10 đến 500 ký tự) cho mỗi mã kiểm mức Cảnh báo cần lý do; ô Ghi chú tuỳ chọn; nút Xác nhận đóng ngày; nút Huỷ | Nút Xác nhận khoá cho tới khi đủ lý do cho mọi mã kiểm cần lý do; chạy lại xem trước khi mở hộp thoại | Một lý do cho một mã kiểm, không cho từng dòng vướng; NA-21 hai module nhận một lý do chung (BR-M11-080) |
| M11-F02 | Liên kết trên dòng vướng | Liên kết Mở màn tính tiền phòng (dòng `THIEU_TIEN_PHONG`); liên kết Mở chỗ sửa `FixLink`; Xem đầy đủ phân trang | Hiện ở dòng vướng có đối tượng; không có lối sửa trong ứng dụng thì hiện "Cần hỗ trợ kỹ thuật" | MOD-11 chỉ hiển thị đường dẫn, không gọi màn đích (BR-M11-059) |
| M11-F03 | Màn Mở lại ngày; hộp thoại cảnh báo trách nhiệm | Ngày hệ thống, Ngày được mở lại, Hạn mở lại, tổng số vướng, bảng Vướng; ô Lý do; nút Xác nhận mở lại ngày | Nút Mở lại ngày khoá khi dòng mới nhất không phải Close, khi quá hạn CF-30 hoặc còn vướng | Hộp thoại nêu người dùng chịu trách nhiệm về dữ liệu (BR-M11-036); mặc định CF-30 bằng 0 nên màn thường báo không cho mở lại |
| M11-F04 | Màn Nhật ký đóng ngày | Bộ lọc khoảng ngày và Loại; bảng Ngày, Loại, Người thực hiện, Thời gian, Ghi chú, Ngày trước khi sửa; với dòng Đóng ngày thêm Số kiểm, Số cảnh báo, Số cảnh báo cao, Thời gian kiểm, Tóm tắt tách dòng, bốn số niêm phong | Chỉ đọc, không có nút Thêm, Sửa, Xoá | Dòng Close cũ hiện "Chưa có dữ liệu kiểm" (BR-M11-050, BR-M11-090) |
| M11-F05 | Màn Sửa ngày hệ thống; hộp thoại xác nhận | Ô Ngày hệ thống hiện tại, Ngày đồng hồ, Ngày đóng gần nhất, ô chọn ngày mới N, khoảng ngày chọn đụng tới, bảng Vướng, ô Lý do, nút Sửa ngày hệ thống | Nút khoá khi N trống hoặc vi phạm BR-M11-065 đến 067 hoặc còn vướng; hộp thoại không có cờ xác nhận lùi quá 31 ngày (BR-M11-103) | Xem trước khi chọn N hợp lệ và khi Kiểm tra lại |
| M11-F06 | Màn Rà soát dữ liệu | Ô Từ ngày, Đến ngày, bộ lọc Module và Mã kiểm, ô Giới hạn CF-32, nút Chạy rà soát, nút Dừng và thanh tiến độ, bảng Kết quả theo module rồi theo ngày, nút Chạy lại riêng ngày, nút Xuất file | Kết quả không tự chạy khi mở màn; Chạy rà soát khoá khi khoảng vượt CF-32 hoặc Đến ngày lớn hơn ngày hệ thống; Xuất khoá khi chưa có kết quả | Mặc định từ ngày hệ thống trừ 7 ngày đến ngày hệ thống (BR-M11-091); lượt chạy nền, đóng trình duyệt vẫn chạy tới xong |

## 6. Danh sách story

| Mã story | Tiêu đề | Loại | Phụ thuộc | Kích cỡ | Quy tắc và AC liên quan | Ghi chú rủi ro |
|---|---|---|---|---|---|---|
| ST-M11-F00-01 | Lược đồ `TimeSystem`, `NightAuditLog` (kể cả cột kết quả kiểm và niêm phong), `NightAuditAvailability` | dữ liệu | Nền tảng migration | M | BR-M11-001 đến 009, 052, 053; AC-M11-001 đến 010, 065, 066, 103, 138, 140, 175 | Mỗi khách sạn đúng một dòng `TimeSystem` (INV-24); nhật ký chỉ ghi thêm |
| ST-M11-F00-02 | Khung lệnh TX-08 và TX-18: `RequestId`, `ExpectedDate`, `ExpectedLogId`, `ERR-INPUT`, khoá độc quyền `TimeSystem` có hạn chờ CF-31 | lệnh | Nền tảng `CommandRequest`; MOD-02 VW-07 | L | BR-M11-016, 023, 031, 037, 044, 048, 070, 101, 106; AC-M11-020, 032, 041, 049, 056, 057, 061, 098, 111, 121, 160, 161, 164, 172, 178 đến 180, 190, 193, 199, 206 | Chờ khoá độc quyền quá CF-31 giây thì `ERR-BUSY` và rút khỏi hàng đợi; tra `RequestId` trước so ngày |
| ST-M11-F00-03 | Khung đăng ký kiểm: `IGateCheck`, `IGateRegistry`, bốn mức vướng, ngữ cảnh GATE-05 và GATE-06 | lệnh | F00-01 | M | BR-M11-076, 099; AC-M11-115, 127, 150 đến 153, 169, 183 | Ngữ cảnh `LastCloseAt`, `DayStartAt`, `DayEndAt` phải tính đúng khi có Mở lại và Sửa ngày chen giữa |
| ST-M11-F00-04 | Bộ chạy song song: thời hạn CF-12 và CF-31, `QUA_THOI_GIAN`, `KIEM_TRA_LOI`, tối đa 200 dòng, dừng ở vướng Chặn đầu tiên rồi chạy lại xem trước | lệnh | F00-03 | L | BR-M11-057, 058, 081, 082, 102; AC-M11-021, 022, 074 đến 076, 122 đến 125, 128, 130, 184 | Mỗi kiểm cần kết nối đọc riêng; kiểm treo không được giữ khoá độc quyền `TimeSystem` quá CF-31 |
| ST-M11-F00-05 | Gộp kết quả: một dòng kết quả mỗi kiểm, K và T, bảng đếm theo người, `CheckSummary` mức R, W, H | lệnh | F00-04 | M | BR-M11-077, 079, 080, 085, 088; AC-M11-116, 117, 119 đến 121, 129, 130, 132, 134, 135, 145, 154, 156, 169, 181, 184, 201 đến 203 | `CheckSummary` tách tại bốn dấu hai chấm đầu; NA-21 hai module một lý do |
| ST-M11-F00-06 | Danh mục NA và danh sách kiểm bắt buộc NA-32 dạng cấu hình, bộ kiểm thử hợp đồng đăng ký | dữ liệu | F00-03 | M | BR-M11-076, 083, 100; AC-M11-126, 127, 154 đến 158, 177, 202 | Danh sách 31 cặp; môi trường phát triển cần danh sách rút gọn (mục 8.2 N-3) |
| ST-M11-F00-07 | Đăng ký 11 mã hành động, mã `default: deny`, adapter core ghi `AuditLog` trong cùng giao dịch | lệnh | Adapter core | S | BR-M11-032, 049, 072, 097; AC-M11-035, 079, 084, 187 | Core từ chối ghi nhật ký thì TX-08 rollback và EV-23 mã `GHI_LOI` (OQ-M11-027) |
| ST-M11-F00-08 | Bộ kiểm thử đồng thời với module chủ lệnh ghi giả: giao dịch giữ khoá chia sẻ `TimeSystem`, giữ khoá giả lập quá hạn | kiểm thử | F00-02 | L | AC-M11-020, 036, 081, 098, 161, 164, 199, 206 | Phải xong trước các story kiểm thử của F02, F03, F05; dùng đúng loại CSDL sản xuất |
| ST-M11-F01-01 | Bộ xử lý EV-18: tạo `TimeSystem`, từ chối ngày không hợp lệ | lệnh | F00-01 | M | BR-M11-010, 011, 055; AC-M11-003, 005, 011 đến 014, 068, 093, 162, 188 | Đồng bộ trong giao dịch tạo khách sạn; ngày quá hôm nay cộng một hoặc trước 2000-01-01 thì khách sạn không tạo được |
| ST-M11-F01-02 | Khung nhìn VW-01 | khung nhìn | F00-01 | S | BR-M11-012, 013, 014; AC-M11-015 đến 017, 070, 161, 175, 189, 206 | Cần có ở đợt 2: mọi module khác đọc ngày qua đây |
| ST-M11-F01-03 | Giao diện màn Ngày hệ thống | giao diện | F01-02 | S | BR-M11-012; AC-M11-015 đến 017, 189 | - |
| ST-M11-F01-04 | Kiểm thử F01 | kiểm thử | F01-01 đến 03 | S | AC-M11-011 đến 017, 068, 070, 162, 175, 188, 189 | Nhóm T-9 mục 7 |
| ST-M11-F02-01 | Kiểm sẵn NA-01, NA-37, NA-32, NA-33 (và NA-09, NA-10 trong bộ chạy) | lệnh | F00-04, F00-06 | M | BR-M11-056, 083, 084, 108; AC-M11-023, 069, 071 đến 073, 126 đến 128, 158, 167, 176, 177, 202 | NA-37 chỉ cảnh báo cần lý do, không chặn; NA-33 qua hàm DC-18 của nền tảng |
| ST-M11-F02-02 | Lệnh Đóng ngày (TX-08): khoá, tăng ngày, ghi Close, `CheckReasons`, nhật ký core cùng giao dịch | lệnh | F00-02, F00-05, F02-01 | L | BR-M11-015, 016, 023 đến 029, 031, 032, 061; AC-M11-018 đến 020, 032, 033, 036 đến 039, 041, 042, 078, 081, 136, 160, 161, 164, 172, 178, 179, 187, 199, 206 | Không có đường bỏ qua vướng Chặn; thiếu lý do của mã kiểm cần lý do là `ERR-STATE` |
| ST-M11-F02-03 | Ghi `NightAuditAvailability` với khoá chia sẻ `Room` ngay sau `TimeSystem` | lệnh | F02-02 | M | BR-M11-016, 060; AC-M11-078 đến 080, 160, 199 | Khoá phòng xen vào TX-11 chờ; kết quả 19 hoặc 20 phòng Standard tuỳ bên commit trước |
| ST-M11-F02-04 | Ghi kết quả kiểm và bốn giá trị niêm phong vào dòng Close, truyền dòng Close mới nhất chưa Mở lại cho NA-34 | lệnh | F02-02; ST-M08-F09-08 | M | BR-M11-085, 086; AC-M11-120, 129 đến 132, 159, 181 đến 184 | Giữ đúng dấu lưu của `Total`; `SealCash` là số ròng |
| ST-M11-F02-05 | Phát EV-10 trong TX-08 và EV-23 bằng giao dịch riêng sau rollback | sự kiện | F02-02 | M | BR-M11-025, 087; AC-M11-034, 035, 079, 084, 133, 179, 184, 187 | EV-23 chống trùng theo (khách sạn, ngày, mã nguyên nhân); không phát khi cổng chặn |
| ST-M11-F02-06 | Xem trước Đóng ngày: chạy GATE-05 không khoá, Kiểm tra lại | khung nhìn | F00-04, F00-05 | M | BR-M11-030; AC-M11-040, 174 | Không giữ khoá độc quyền, không làm giao dịch khác chờ |
| ST-M11-F02-07 | Giao diện màn Đóng ngày và hộp thoại xác nhận có lý do theo mã kiểm | giao diện | F02-02, F02-06 | L | BR-M11-028, 059, 077, 079, 080, 088, 089; AC-M11-038, 042, 077, 116, 117, 119 đến 121, 134 đến 136, 145, 154, 156, 169, 172, 181, 201 đến 203 | Chạy lại xem trước khi mở hộp thoại; lý do từ 10 đến 500 ký tự |
| ST-M11-F02-08 | Kiểm thử F02 và nhóm khoá, niêm phong, thời hạn | kiểm thử | F02-01 đến 07 | L | AC-M11-018 đến 042, 069, 071 đến 085, 115 đến 136, 150 đến 161, 164, 167, 169, 172, 174, 176 đến 187, 199, 201 đến 203, 206 | Nhóm T-1 đến T-8, T-10 đến T-12 mục 7 |
| ST-M11-F03-01 | Lệnh Mở lại ngày (TX-08): kiểm dòng mới nhất là Close, hạn CF-30, `ExpectedLogId`, lùi ngày, ghi Reopen, EV-11 | lệnh | F00-02, F02-02 | L | BR-M11-033 đến 038, 044 đến 047, 063, 064, 075; AC-M11-043 đến 050, 056 đến 060, 086 đến 088, 099, 106 đến 112, 168, 171, 190 đến 193, 198, 200 | Chuỗi Đóng, Mở lại, Đóng không sinh lỗi trạng thái; không sửa `NightAuditAvailability` của dòng Close đã Mở lại |
| ST-M11-F03-02 | Giao diện Mở lại ngày: xem trước và hộp thoại cảnh báo trách nhiệm | giao diện | F03-01 | M | BR-M11-035, 036, 038; AC-M11-047, 048, 050, 107, 171, 190, 191, 193 | Lý do bắt buộc 1 đến 500 ký tự |
| ST-M11-F03-03 | Kiểm thử F03, gồm các kiểm của module khác trong GATE-06 | kiểm thử | F03-01, F03-02 | M | AC-M11-010, 043 đến 062, 086 đến 088, 099, 106 đến 114, 168, 171, 190 đến 193, 197, 198, 200, 204, 205, 206 | Nhóm T-4 mục 7 |
| ST-M11-F04-01 | Khung nhìn nhật ký đóng ngày và VW-14 | khung nhìn | F00-01 | M | BR-M11-050 đến 054, 090; AC-M11-063 đến 067, 103, 104, 137, 173, 194 | Nhật ký và ngày hệ thống luôn khớp (BR-M11-053) |
| ST-M11-F04-02 | Giao diện nhật ký đóng ngày | giao diện | F04-01 | S | BR-M11-051, 054, 090; AC-M11-063, 137 | Không có nút sửa hoặc xoá |
| ST-M11-F04-03 | Kiểm thử F04 | kiểm thử | F04-01, F04-02 | S | AC-M11-063 đến 067, 103, 104, 137, 173, 194 | - |
| ST-M11-F05-01 | Lệnh Sửa ngày hệ thống (TX-18): điều kiện ngày N, GATE-06 với `FromDate`, ghi SetDate | lệnh | F00-02 | M | BR-M11-065 đến 073, 103; AC-M11-089 đến 102, 105, 163, 193, 206 | Chỉ khi các ngày bị ảnh hưởng chưa có dữ liệu; không lùi qua ngày đã đóng |
| ST-M11-F05-02 | Giao diện Sửa ngày hệ thống | giao diện | F05-01 | M | BR-M11-065, 066, 067, 069, 074; AC-M11-089 đến 091, 095, 096, 102, 163 | Xem trước khi chọn N hợp lệ |
| ST-M11-F05-03 | Kiểm thử F05 | kiểm thử | F05-01, F05-02 | S | AC-M11-005, 089 đến 102, 105, 163 | Nhóm T-5 mục 7 |
| ST-M11-F06-01 | Lệnh chạy Rà soát nền: `ScanRunId`, tuần tự theo ngày, song song trong ngày, CF-32, bản lưu tạm, Dừng | lệnh | F00-04, F00-05 | L | BR-M11-091 đến 094, 104, 107; AC-M11-138 đến 143, 147, 149, 151, 157, 165, 166, 170, 195, 196 | Chỉ đọc, không khoá `TimeSystem`, không phát sự kiện; lượt Đang chạy quá `ScanRunMaxAge` chuyển Lỗi |
| ST-M11-F06-02 | Khung nhìn kết quả Rà soát: phân trang, lọc, Xem đầy đủ, `FixLink`, "Chưa rà soát xong" | khung nhìn | F06-01 | M | BR-M11-095, 098; AC-M11-118, 135, 144 đến 146, 148, 165 | Đọc từ bản lưu tạm nên cùng kết quả giữa các trang |
| ST-M11-F06-03 | Xuất file Excel hoặc CSV từ bản lưu tạm | lệnh | F06-02 | M | BR-M11-096, 097; AC-M11-146, 147, 165, 196 | Xuất đúng kết quả đang hiển thị; ghi nhật ký core; OQ-M11-020 về trần 200 dòng |
| ST-M11-F06-04 | Giao diện màn Rà soát dữ liệu | giao diện | F06-02, F06-03 | L | BR-M11-091, 095, 104; AC-M11-138, 144, 145, 148, 165, 195 | Tiến độ cập nhật định kỳ; nút Chạy lại riêng ngày |
| ST-M11-F06-05 | Kiểm thử F06 | kiểm thử | F06-01 đến 04 | M | AC-M11-138 đến 149, 165, 166, 170, 195, 196 | Nhóm T-8 mục 7 |

## 7. Nhóm kiểm thử khó phải có

Điều kiện chung của mục này. Thứ nhất, chạy trên đúng loại cơ sở dữ liệu sản xuất vì khoá chia sẻ và khoá độc quyền `TimeSystem`, khoá chia sẻ `Room` và thời hạn chờ khoá là hành vi của cơ sở dữ liệu. Thứ hai, cần module chủ lệnh ghi giả (giữ khoá chia sẻ `TimeSystem` đến điểm kiểm soát được) và module đăng ký kiểm giả (trả vướng theo kịch bản, có thể chạy lâu hơn CF-12). Thứ ba, mỗi kịch bản có hai phiên lặp ít nhất 200 lần vì các AC dùng cụm "nhiều lần". Thứ tư, sau mỗi kịch bản kiểm bất biến: không giao dịch nào mang `DateSystem` khác ngày hệ thống lúc commit (INV-04); nhật ký và ngày hệ thống khớp nhau (BR-M11-053: dòng mới nhất là Close thì `TimeSystem.Date` bằng `Date` của dòng đó cộng một ngày); dòng `NightAuditAvailability` của dòng Close không bao giờ đổi (INV-01). Ngày dùng đúng ví dụ của AC.

| Nhóm | Kịch bản và ví dụ số | Kết quả bắt buộc | Dải AC | Cách kiểm |
|---|---|---|---|---|
| T-1 Đóng ngày xen với ghi tiền | Phiên 1 ghi tiền phòng cho ngày 2026-11-14, phiên 2 Đóng ngày; làm lại với giao dịch giữ khoá chia sẻ `TimeSystem` chưa commit; làm lại với lệnh mang ngày cũ | Mỗi lần chỉ một kết quả hợp lệ: ghi tiền commit trước mang ngày 2026-11-14 và được GATE-05 kiểm, hoặc nhận `ERR-DAY` rồi ghi lại sang 2026-11-15; Đóng ngày chờ giao dịch đang giữ khoá; giao dịch đến sau chờ ngày mới hoặc nhận `ERR-BUSY` sau CF-31 giây cộng 5 giây | AC-M11-020, 036, 164 | Hai phiên có rào chắn với MOD-08 hoặc module chủ lệnh giả |
| T-2 Đóng ngày xen với Huỷ và ghi lại, chuyển kho, lô | Giao dịch minibar 100.000 ngày 2026-11-14 được Huỷ và ghi lại thành 120.000 (TX-21) xen Đóng ngày, kể cả như một dòng của lô; phiếu chuyển kho 5 chai kho A sang kho B (TX-28) xen Đóng ngày, Mở lại ngày, Sửa ngày; lô ghi dịch vụ 100 phòng-đơn đã xử lý 40 dòng thì Đóng ngày xen | TX-21 và TX-28 giữ khoá chia sẻ `TimeSystem`: hoặc commit trước và mang ngày 2026-11-14, hoặc `ERR-DAY` và không ghi gì; TX-21 chưa giữ khoá giao dịch cũ khi còn chờ `TimeSystem` nên không vòng chờ; lô: dòng đang chạy hoàn tất, dòng kế tiếp `ERR-DAY`, lô sang Dừng, 60 dòng "Chưa xử lý (ERR-DAY)", 40 dòng giữ nguyên | AC-M11-081, 161, 206 | Ba phiên có rào chắn; kiểm không có khoá chết bằng thời hạn chờ ngắn |
| T-3 Số phòng khả dụng và khoá phòng | Loại Standard 20 phòng, phiên 1 Đóng ngày 2026-11-14, phiên 2 khoá phòng 305 hiệu lực ngày đó (TX-11) bắt đầu giữa lúc Đóng ngày đang tính `AvailableRooms`; kiểm khoá `Room` giữ 80 giây với CF-31 bằng 60 | Hoặc khoá phòng commit trước và `AvailableRooms` là 19, hoặc chờ rồi ghi sau và là 20 với các dòng đã ghi không đổi; không bao giờ lệch trạng thái khoá tại lúc commit; khoá phòng và gán ghi chú phòng chờ rồi `ERR-BUSY` ở giây 65 | AC-M11-078 đến 080, 160, 199 | Hai phiên có rào chắn; móc giữ khoá `Room` giả lập |
| T-4 Mở lại ngày và chuỗi Đóng, Mở lại, Đóng | Dòng Close `Id` 10 có hai dòng `NightAuditAvailability`; Reopen `Id` 11; Close `Id` 12 cùng ngày 2026-11-14; hai lệnh cùng `RequestId`; người khác Mở lại rồi Đóng lại trong lúc màn đang mở; CF-30 bằng 24 giờ, bằng 0, trống | Dòng `Id` 10 giữ hai dòng cũ, `Id` 12 có dòng riêng, `Id` 11 không có; lệnh thứ hai cùng `RequestId` nhận kết quả lần đầu (`ERR-DUP`) không phải `ERR-DAY` hay `ERR-STATE`; `ExpectedLogId` lệch thì `ERR-STATE`; CF-30 bằng 0 luôn chặn, trống không giới hạn, quá hạn chặn "Đã quá thời hạn mở lại ngày"; kiểm của MOD-08, MOD-06, MOD-12, MOD-10, MOD-09 trong GATE-06 | AC-M11-043 đến 062, 086 đến 088, 106 đến 112, 168, 171, 190 đến 193, 198, 200 | Kiểm tích hợp với module đăng ký kiểm giả |
| T-5 Sửa ngày hệ thống | Ngày đồng hồ 2026-11-30, ngày hệ thống 2026-11-01: N bằng 2026-12-02 bị chặn, 2026-12-01 qua; N phải lớn hơn ngày Close mới nhất; ghi tiền đang giữ khoá chia sẻ khi Sửa ngày; hai lệnh cùng `RequestId`; ngày đổi giữa lúc mở và lúc gửi | Chỉ một kết quả hợp lệ: ghi tiền commit trước thì MOD-08 báo vướng làm Sửa ngày bị chặn, hoặc Sửa ngày commit trước thì lệnh ghi mang ngày cũ nhận `ERR-DAY`; không lùi ngày qua ngày đã đóng; không cảnh báo lùi quá 31 ngày | AC-M11-089 đến 102, 105, 163, 193 | Hai phiên có rào chắn; kiểm đầu vào bằng gọi thẳng API |
| T-6 Niêm phong NA-34 | Đóng ngày 2026-11-14 lưu `SealRevenue` 11.200.000 gồm một giao dịch 200.000; sửa ngoài ứng dụng thành 400.000; ngày 2026-11-15 chưa có dữ liệu, Sửa ngày sang 2026-11-16, rồi Đóng ngày 2026-11-16; làm lại với chuỗi Close `Id` 10, Reopen `Id` 11, Close `Id` 12 | NA-34 so dòng Close mới nhất chưa bị Mở lại (bỏ qua SetDate chen giữa): 11.400.000 lệch 11.200.000 nên `NIEM_PHONG_LECH` Cảnh báo cao, không chặn; so dòng `Id` 12 chứ không `Id` 10; vướng xuất hiện sau khi hộp thoại mở vẫn được TX-08 ghi nhận vào `WarningCount`, `CheckSummary` mức H và EV-10 `HighWarningCount` 1 mà không `ERR-STATE` | AC-M11-129 đến 132, 159, 181 đến 184 | Kiểm tích hợp với MOD-08 thật; tạo dữ liệu hỏng bằng chèn trực tiếp |
| T-7 Bộ chạy cổng và danh mục kiểm | Ba kiểm của ba module mỗi kiểm chạy 12 giây với CF-12 bằng 15; một kiểm vượt CF-12; cả lần chạy hết CF-31; thiếu đăng ký một cặp bắt buộc; ngày D có bốn vướng bốn mức | Ba kiểm song song, cả lần chạy khoảng 12 giây không phải 36; mỗi cặp (mã kiểm, module) đúng một dòng kết quả kể cả khi đạt; kiểm quá hạn là `QUA_THOI_GIAN` Chặn, kiểm lỗi là `KIEM_TRA_LOI`, thiếu đăng ký là `KIEM_TRA_KHONG_DANG_KY`; Chặn thì nút khoá không có đường bỏ qua; Cảnh báo cần lý do khoá xác nhận tới khi đủ lý do; `WarningCount` bằng tổng vướng ba mức | AC-M11-115 đến 128, 154 đến 158, 177 | Kiểm tích hợp với module đăng ký kiểm giả có độ trễ đặt được |
| T-8 Rà soát dữ liệu | Rà soát 7 ngày trong lúc có giao dịch ghi và Đóng ngày; 3 ngày mỗi ngày một kiểm chạy 5 giây; dừng giữa chừng; kết quả hết hạn sau 60 phút; xuất file | Rà soát không giữ khoá độc quyền `TimeSystem`, không chờ và không làm ai chờ, không ghi nghiệp vụ, không phát sự kiện; các ngày tuần tự tăng dần, trong ngày song song; mở `ScanRunId` hết hạn hoặc của người khác báo "Kết quả rà soát đã hết hạn hoặc không tồn tại, hãy chạy lại."; phân trang và xuất cùng một kết quả | AC-M11-040, 102, 138 đến 149, 165, 166, 170, 174, 195, 196 | Kiểm tích hợp; đo thời gian để chứng minh song song và tuần tự |
| T-9 Ngày hệ thống và EV-18 | Tạo khách sạn với ngày bắt đầu lớn hơn ngày đồng hồ cộng một, trước 2000-01-01, thiếu ngày, có phần giờ lệch múi; EV-18 đến hai lần | Khách sạn không tạo được khi ngày không hợp lệ; ngày có độ lệch múi đổi sang UTC+7 lấy phần ngày; mỗi khách sạn đúng một dòng `TimeSystem` | AC-M11-003, 005, 011 đến 014, 068, 093, 162, 188 | Kiểm tích hợp với MOD-02 hoặc bản giả phát EV-18 đồng bộ |
| T-10 Thời hạn chờ khoá | Đóng ngày giữ khoá độc quyền 70 giây với CF-31 bằng 60; giữ 50 giây; CF-31 bằng 5 và 295 | Quá CF-31 cộng 5 giây: giao dịch ghi nhận `ERR-BUSY` "Hệ thống đang đóng ngày, thử lại sau ít phút", form và `RequestId` giữ nguyên; giữ 50 giây thì chờ rồi `ERR-DAY` hoặc ghi thành công; chính Đóng ngày chờ khoá độc quyền quá CF-31 thì `ERR-BUSY` "Hệ thống đang bận" và rút khỏi hàng đợi; `ERR-BUSY` không lưu theo `RequestId` | AC-M11-020, 164, 179, 199 | Đặt CF-31 ngắn trong kiểm thử; hai phiên có rào chắn |
| T-11 Nhật ký core và EV-23 | Core từ chối ghi nhật ký trong TX-08; hết hạn chờ khoá; lỗi khác; EV-23 gửi hai lần cùng mã nguyên nhân | TX-08 rollback, `TimeSystem` và `NightAuditLog` không đổi, EV-10 không giữ; EV-23 ghi bằng giao dịch riêng với mã `GHI_LOI`, `HET_HAN_CHO_KHOA` hoặc `LOI_KHAC`, chống trùng; cổng chặn từ chối không phát EV-23 | AC-M11-035, 079, 084, 133, 179, 187 | Kiểm tích hợp với adapter core giả có thể từ chối |
| T-12 Cảnh báo cần lý do và ngày hệ thống trễ | Ngày hệ thống trễ 1, 2, 7 ngày so với ngày đồng hồ; gọi thẳng lệnh không lý do cho NA-37, lý do 9 ký tự, lý do 10 ký tự; NA-21 hai module một lý do | Trễ từ 2 ngày có vướng NA-37 cần lý do 10 đến 500 ký tự; thiếu hoặc quá ngắn thì `ERR-STATE`, giao diện chạy lại xem trước và hỏi lý do còn thiếu; NA-37 không chặn | AC-M11-121, 172, 201 đến 203 | Kiểm tích hợp |

## 8. Điểm mở chặn việc cài và giả định tạm

### 8.1 Điểm mở của SRS ảnh hưởng thiết kế (OQ còn mở)

| Điểm | Ảnh hưởng thiết kế | Mặc định đề xuất cho cài đặt |
|---|---|---|
| OQ-M11-002 | Dòng Reopen ghi `Date` là ngày được mở lại (ngày hệ thống sau khi lùi) hay ngày trước khi lùi | Ngày được mở lại, đúng EV-11 và BR-M11-045 |
| OQ-M11-006 | `NightAuditLog` dùng `UserId` thay `CreatedUser` | Giữ `UserId` theo từ điển dữ liệu; adapter core vẫn nhận mã người dùng |
| OQ-M11-007 | Thứ tự và bộ lọc mặc định của nhật ký | `Id` giảm dần; lọc khoảng ngày và loại, trang 50 (BR-M11-054) |
| OQ-M11-018 | Lưu `HighWarningCount` thế nào khi hợp đồng liệt kê nó như cột nhưng không có cột | Không có cột, tính ra từ `CheckSummary` mức H (BR-M11-085) |
| OQ-M11-020 | Xuất file chỉ có tối đa 200 dòng chi tiết mỗi kiểm mỗi ngày | Xuất đúng kết quả đang hiển thị; chưa làm xuất đủ mọi dòng |
| OQ-M11-022 | Bản lưu tạm kết quả xem trước và Rà soát giữ bao lâu, ở đâu | 60 phút kể từ lần đọc cuối, chỗ lưu tạm dùng chung cho mọi máy chủ; hết hạn thì chạy lại |
| OQ-M11-024 | Thông điệp NA-27 (phiếu kiểm kê treo) có nêu cách xử lý phiếu Chờ duyệt lập từ ngày trước không | Thông điệp do MOD-12 viết; MOD-11 chỉ hiển thị |
| OQ-M11-027 | Nhật ký core của Đóng ngày ghi trong cùng giao dịch hay sau commit | Trong cùng giao dịch TX-08; core từ chối thì rollback và EV-23 `GHI_LOI` (chờ core xác nhận CO-7) |
| OQ-M11-030 | `RequestId` không có độ dài tối đa | Chỉ kiểm thiếu; giới hạn theo cột của `CommandRequest` do nền tảng quyết |
| OQ-M11-031 | CF-30 mặc định 0 giờ khiến Mở lại ngày mặc định không dùng được | Giữ 0 như hợp đồng 0.4.46; khách sạn cần thì quản trị viên nhập số giờ |
| OQ-M11-032 | NA-03 khách chưa đến là Chặn từ 0.4.46, mỗi tối mất thêm một bước NoShow | Giữ Chặn; lễ tân dùng NoShow hàng loạt (XF-26) |

### 8.2 Điều chặn hoặc rủi ro ngoài danh sách OQ

| Mã | Điều cần chốt | Ảnh hưởng | Mặc định đề xuất |
|---|---|---|---|
| N-1 | Nền tảng ứng dụng chưa có chủ: `CommandRequest`, `EventOutbox`, hàm đếm sự kiện chưa giao DC-18, chỗ lưu tạm dùng chung | Chặn F00-02, F02-01 (NA-33), F02-05, F06-01 | Kiến trúc BMAD tạo module nền tảng trước đợt 1 |
| N-2 | Kiểm chỉ đọc chạy song song bên trong giao dịch TX-08 đang giữ khoá độc quyền `TimeSystem`; một kết nối cơ sở dữ liệu không chạy song song nhiều truy vấn | Quyết định cách cài bộ chạy cổng (F00-04) | Mỗi kiểm dùng kết nối đọc riêng, đọc dữ liệu đã commit; vì mọi giao dịch ghi số liệu theo ngày đều chờ khoá chia sẻ `TimeSystem` nên dữ liệu các kiểm đọc ổn định suốt lúc giữ khoá độc quyền. Ngoại lệ TX-11 và TX-12 không lấy `TimeSystem` đã được xử lý bằng khoá chia sẻ `Room` ở TX-08. Cần kiến trúc xác nhận |
| N-3 | Danh sách kiểm bắt buộc NA-32 có cặp (NA-30, MOD-09) và MOD-09 xếp đợt 5 sau đợt 4 của Đóng ngày; Đóng ngày đầu cuối không thành công khi còn thiếu cặp bắt buộc | Chặn thử Đóng ngày đầu cuối ở đợt 4 | Danh sách bắt buộc là cấu hình theo môi trường: môi trường phát triển dùng bản rút gọn theo các module đã có; môi trường thử và sản xuất bắt buộc đủ 31 cặp; hoặc MOD-09 đăng ký sớm kiểm NA-30 luôn Đạt (cho phép theo BR-M11-083 khi chưa có chức năng ký) |
| N-4 | Ghi `AuditLog` của core trong cùng giao dịch TX-08 và TX-18 | Quyết định rollback khi core lỗi | Adapter nhận chung giao dịch cơ sở dữ liệu (OQ-M11-027) |
| N-5 | Hai lần xây MOD-11 (đợt 2 và đợt 4) | Phần F01 phải giữ ổn định giao diện VW-01 từ đợt 2; phần F02 đến F06 thêm sau không đổi VW-01 | Đợt 2 chỉ F00-01, F01-01 đến F01-04, F00-07; phần còn lại từ đợt 4 |

### 8.3 Mâu thuẫn hoặc chỗ chưa khớp trong SRS (mỗi điều một dòng)

| Mã | Điều thấy | Cách tạm xử lý |
|---|---|---|
| S-1 | `00_danh-sach-module.md` xếp MOD-09 ở đợt 5 sau khi MOD-11 hoàn thiện ở đợt 4, trong khi BR-M11-083 đưa NA-30 của MOD-09 vào danh sách kiểm bắt buộc và nói MOD-09 đăng ký "từ đợt 1" (đợt của riêng MOD-09 theo D87, không phải đợt xây dựng chung) | Xem N-3 |
| S-2 | Mục 2.3 của hợp đồng liệt kê tám cột kết quả kiểm và niêm phong của `NightAuditLog` nhưng EV-10 mang thêm `HighWarningCount` không có cột (OQ-M11-018 đã ghi) | Tính ra từ `CheckSummary` |
| S-3 | `NightAuditLog` dùng `UserId` còn DC-07 ghi người thực hiện vào `CreatedUser` (OQ-M11-006 đã ghi) | Giữ `UserId` |
| S-4 | CF-30 mặc định 0 từ hợp đồng 0.4.46 nhưng toàn bộ AC Mở lại ngày vẫn dùng "CF-30 là 24 giờ" (đã ghi nhãn trong từng AC) và D44, D45 vẫn nhắc mặc định 24 giờ (OQ-M11-031 đã ghi) | Cài mặc định 0; mọi kiểm thử Mở lại ngày đặt CF-30 bằng 24 một cách tường minh |
| S-5 | Khối YAML `used_by` của `00_index.md` MOD-11 không liệt kê MOD-10, trong khi mục Được dùng bởi, `06_tich-hop.md` và `05_du-lieu.md` của MOD-10 nêu MOD-10 nhận EV-10, EV-11 và đăng ký kiểm vào GATE-05, GATE-06 | Coi MOD-10 là bên dùng; không ảnh hưởng vòng phụ thuộc vì MOD-10 ở tầng 3 và quan hệ đi lên bằng cổng và sự kiện |

### 8.4 Phần chưa đọc

Chưa đọc toàn văn: Luồng LF-M11-01 và phần Luồng, Hậu điều kiện của M11-F01 đến M11-F06; toàn văn các BR dài của M11-F02 (chỉ đọc phần đầu của đa số BR và toàn văn BR-M11-011, 016, 024, 056, 060, 075, 082, 083, 085, 086, 099, 102, 104, 106); nội dung các kiểm NA do module khác viết (chỉ đọc cột mô tả ở bảng danh mục NA và bảng tích hợp); `09_truy-vet.md`, `10_kiem-tra.md`; các OQ đã đóng; `07_nghiem-thu*.md` chỉ đọc khoảng 45 AC mẫu, dải AC ở mục 6 lấy tự động theo cột "Quy tắc liên quan" của từng AC; mục 3.2 và 3.3 của hợp đồng ngoài các hàng được `06_tich-hop.md` trích.

## 9. Thứ tự cài đề xuất trong module

| Bước | Việc | Story hoặc nhóm story | Điều kiện để sang bước sau |
|---|---|---|---|
| 1 (đợt 2) | Lược đồ ngày hệ thống, mã hành động, nhận EV-18, VW-01 và màn Ngày hệ thống | F00-01, F00-07, F01-01, F01-02, F01-03, F01-04 | Mọi module đọc được ngày qua VW-01; T-9 xanh |
| 2 (đợt 4) | Chốt nền tảng (mục 8.2 N-1, N-2, N-4), khung lệnh, bộ kiểm thử đồng thời | F00-02, F00-08 | Hai phiên có rào chắn với module chủ lệnh giả chạy được |
| 3 | Khung đăng ký kiểm, bộ chạy song song, gộp kết quả, danh mục NA | F00-03, F00-04, F00-05, F00-06 | T-7 xanh với module đăng ký kiểm giả |
| 4 | Kiểm sẵn và xem trước Đóng ngày | F02-01, F02-06 | Xem trước không khoá, trả đủ vướng |
| 5 | Lệnh Đóng ngày, số phòng khả dụng, niêm phong, sự kiện | F02-02, F02-03, F02-04, F02-05 | T-1, T-2, T-3, T-6, T-10, T-11, T-12 xanh |
| 6 | Mở lại ngày | F03-01 | T-4 xanh |
| 7 | Nhật ký và VW-14 | F04-01 | MOD-15 đọc được VW-14 |
| 8 | Sửa ngày hệ thống | F05-01 | T-5 xanh |
| 9 | Rà soát dữ liệu | F06-01, F06-02, F06-03 | T-8 xanh |
| 10 | Giao diện các chức năng | F02-07, F03-02, F04-02, F05-02, F06-04 | Kiểm thử giao diện từng chức năng |
| 11 | Ghép đầu cuối với các module đăng ký kiểm thật khi đã có (MOD-05, 06, 07, 08, 10, 12, rồi MOD-09 ở đợt 5) | F02-08, F03-03, F00-06 (đủ 31 cặp) | Đóng ngày đầu cuối thành công trên môi trường có đủ module |
| 12 | Kiểm thử từng chức năng và toàn module | F01-04, F02-08, F03-03, F04-03, F05-03, F06-05 | Nhóm T-1 đến T-12 xanh |
