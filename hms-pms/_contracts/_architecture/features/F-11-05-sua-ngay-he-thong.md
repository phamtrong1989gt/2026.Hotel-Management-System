---
id: F-11-05
name: Sửa ngày hệ thống
module: NightAudit
module_no: 11
actor: QUAN_LY — Quản lý khách sạn
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §2.4 §3 K25, doc/modules/MOD-11_dong-ngay/04_F05_sua-ngay-he-thong.md, doc/modules/MOD-11_dong-ngay/01_quy-tac-chung.md, doc/modules/MOD-11_dong-ngay/05_du-lieu.md, doc/modules/MOD-11_dong-ngay/06_tich-hop.md, doc/modules/MOD-11_dong-ngay/07_nghiem-thu_F05.md, A-09, A-10, A-25, A-26, A-59, A-67, A-68, Q-60, Q-61, DC-08, XF-31, GATE-06, TX-18]
tables:
  - sql-table/TimeSystem.sql | doc-ghi
  - sql-table/NightAuditLog.sql | doc-ghi
  - sql-table/Hotel.sql | chi-doc
  - sql-table/CommandRequest.sql | doc-ghi
enums: [ENightAuditAction, EProcessLogAction]
open: []
---

# F-11-05 — Sửa ngày hệ thống

## Mục tiêu
Đặt ngày hệ thống của khách sạn về ngày N khi các ngày bị ảnh hưởng chưa có dữ liệu nghiệp vụ (cổng GATE-06): sửa ngày bắt đầu nhập sai của khách sạn mới, hoặc đưa ngày hệ thống về đúng ngày vận hành. Mỗi lần sửa ghi MỘT dòng nhật ký đóng ngày loại SetDate kèm ngày cũ, ngày mới và lý do bắt buộc; không ghi số phòng khả dụng và KHÔNG phát sự kiện nào (module khác đọc ngày mới qua VW-01).

Chức năng này là chức năng của một key ở luồng 4 (tệp luồng `16_NEW_BusinessFlow.md` mục 2.4 và §3), tác nhân Quản lý (`QUAN_LY`, A-25):

| Key | Tên | Hành động nhật ký | Trạng thái (từ → sang) | Quyền ở tệp luồng |
|---|---|---|---|---|
| **K25** | Sửa ngày hệ thống | `SetSystemDate` | `NG.Mo` → giữ (ngày hệ thống là dữ liệu: đổi GIÁ TRỊ ngày D thành ngày N, vẫn một trạng thái `NG.Mo`, A-26) | `NightAudit/SetDate` |

Màn xem trước điều kiện sửa ngày (`M11-F05-VIEW`) là thao tác chỉ xem, không phải key. Đóng ngày (K23, F-11-02) và Mở lại ngày (K24, F-11-03) là hai lối khác đổi ngày; chức năng này KHÔNG lùi ngày qua ngày đã đóng (muốn lùi thì dùng Mở lại ngày từng ngày).

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO và có vai trò Quản lý khách sạn (quyền theo `Controller/Action` ở SSO, A-09; luồng phẳng D12 nên Quản trị viên cũng dùng được).
- Khách sạn đang mở (A-10) có dòng `TimeSystem` (chưa có thì chức năng khoá, BR-M11-007).
- Người dùng xem đúng ngày hệ thống hiện tại (`ExpectedDate`) và đúng dòng nhật ký mới nhất (`ExpectedLogId`; trống khi khách sạn chưa có dòng nhật ký nào).
- Các module đăng ký kiểm vào GATE-06: MOD-08 (F-08-09), MOD-06 (bảng đã có ở `sql-table/`, A-70), MOD-07 (F-07-01), MOD-10 (F-10-07), MOD-12 (F-12-05) — không có hoá đơn điện tử (dev 2026-12-13: hoá đơn điện tử không liên quan đến đóng ngày); chưa có module nào thì cổng chỉ chạy kiểm sẵn của MOD-11.

## Luồng chính
**Xem trước điều kiện sửa ngày** (M11-F05-VIEW)
1. Người dùng mở màn Sửa ngày hệ thống: giao diện đọc ngày hệ thống D, ngày đồng hồ C giờ UTC+7, ngày đóng gần nhất L (`Date` của dòng Close mới nhất; trống nếu chưa có dòng Close) và khoảng ngày chọn được: lớn hơn L và không lớn hơn C + 1. Ô Ngày mới N trống; bảng Vướng trống cho tới khi N hợp lệ.
2. Người dùng chọn N: giao diện kiểm N theo ba điều kiện (khác D; không lớn hơn C + 1; lớn hơn L nếu có dòng Close); vi phạm thì hiện thông điệp của điều kiện đó và khoá nút Sửa ngày hệ thống.
3. N hợp lệ: máy chủ chạy GATE-06 ở chế độ xem trước (không khoá, không ghi, không phát sự kiện) với `FromDate` bằng nhỏ hơn của N và D, kèm loại thao tác và ngày mới N trong ngữ cảnh của cổng. Có vướng: bảng Vướng liệt kê tổng số vướng cùng tối đa 200 dòng chi tiết mỗi kiểm (phân trang), nút khoá, hiện "Không thể sửa ngày hệ thống từ [ngày D] sang [ngày N]: còn [số vướng] vướng."
4. Người dùng xử lý vướng ở module liên quan rồi bấm Kiểm tra lại: chạy lại xem trước.

**Sửa ngày hệ thống — key K25 `SetSystemDate` (`NG.Mo` → giữ)** (M11-F05-SET_DATE)
1. Không còn vướng: nút Sửa ngày hệ thống mở. Bấm: hộp xác nhận "Sửa ngày hệ thống từ [ngày D] sang [ngày N]? Mọi form đang mở ở ngày cũ sẽ phải tải lại." kèm ô Lý do bắt buộc; giao diện sinh MỘT `RequestId` cho ý định này (giữ khi bấm lại hoặc tải lại màn). Bấm Hủy: đóng hộp, không đổi gì.
2. Bấm Xác nhận sửa ngày khi ô Lý do trống: hiện "Vui lòng nhập lý do sửa ngày hệ thống.", không gửi lệnh. Lý do hợp lệ: lệnh mang `NewDate`, `ExpectedDate`, `ExpectedLogId`, `RequestId`, `Note`.
3. Máy chủ kiểm đầu vào của lệnh (từ chối cả lệnh khi sai), mở TX-18: tra (`HotelId`, `RequestId`) ở `CommandRequest` TRƯỚC mọi so sánh; lấy khoá độc quyền dòng `TimeSystem` của khách sạn (chờ tối đa CF-31 giây); so `ExpectedDate` với `Date` hiện tại (khác thì `ERR-DAY`), rồi `ExpectedLogId` với `Id` dòng mới nhất (khác thì `ERR-STATE`).
4. Kiểm lại ba điều kiện của N dưới khoá, rồi chạy GATE-06 theo LF-M11-01 với `FromDate` bằng nhỏ hơn của N và D kèm ngày mới N: có vướng thì chặn cứng, nhả khoá, không ghi gì.
5. Không còn vướng, trong cùng TX-18: đặt `TimeSystem.Date` bằng N; ghi một dòng `NightAuditLog` loại SetDate (`Date` là N, `PreviousDate` là ngày hệ thống trước khi sửa, lý do); ghi nhật ký của lõi (hành động `SetSystemDate`, ngày trước và sau, lý do); lưu kết quả Thành công theo `RequestId`; commit; nhả khoá. KHÔNG ghi `NightAuditAvailability`, KHÔNG phát EV-10, EV-11 hay EV-23.
6. Sau commit: hiện "Đã sửa ngày hệ thống từ [ngày D] sang [ngày N]. Ngày hệ thống hiện tại là [ngày N]."; làm mới ô Ngày hệ thống; Nhật ký đóng ngày (F-11-04) có dòng mới; nút Mở lại ngày khoá vì dòng mới nhất là SetDate; form của module khác đang mở ở ngày cũ nhận `ERR-DAY` khi lưu.
7. TX-18 lỗi (kể cả lỗi ghi nhật ký của lõi): rollback toàn bộ, không đổi gì, hiện "Sửa ngày hệ thống không thành công, chưa đổi gì. Thử lại hoặc báo quản lý."

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-11-05-1 | Chức năng chỉ xử lý khách sạn đang mở; mọi lệnh và truy vấn mang `HotelId`; máy chủ đối chiếu `HotelId` của bản ghi với `HotelId` của lệnh và từ chối khi sai, kể cả gọi thẳng API. | BR-M11-001, A-10 |
| R-11-05-2 | Chức năng thuộc key K25 `SetSystemDate`, tác nhân `QUAN_LY` (SRS ghi "quản trị viên hoặc quản lý"; luồng phẳng giai đoạn 1 cho Quản trị viên dùng được), trạng thái `NG.Mo` → giữ; mỗi lần sửa thành công ghi nhật ký với đúng hành động `SetSystemDate`; quyền `NightAudit/SetDate`. | 16_NEW_BusinessFlow §3, A-25, A-26, A-09 |
| R-11-05-3 | `TimeSystem.Date` chỉ đổi qua ba lệnh của MOD-11 (Đóng ngày, Mở lại ngày, Sửa ngày hệ thống); không có màn hình hay lệnh nào khác và không xoá dòng `TimeSystem`. Ngày bắt đầu nhập sai sau khi tạo khách sạn sửa bằng chức năng này khi các ngày bị ảnh hưởng chưa có dữ liệu nghiệp vụ. Ngày chỉ là ngày thuần (giờ 00:00:00). | BR-M11-004, BR-M11-003, BR-M11-055, AC-M11-005, CK_TimeSystem_Date |
| R-11-05-4 | Khách sạn chưa có dòng `TimeSystem`: hiện "Khách sạn chưa có ngày hệ thống" và khoá Sửa ngày hệ thống; lệnh gọi thẳng bị từ chối. Giờ trong ngày (`CreatedDate`, ngày đồng hồ) theo giờ Việt Nam UTC+7. | BR-M11-006, BR-M11-007 |
| R-11-05-5 | Ngày mới N PHẢI khác ngày hệ thống hiện tại D; vi phạm thì chặn, không ghi gì, hiện "Ngày mới phải khác ngày hệ thống hiện tại [ngày D]." | BR-M11-065, AC-M11-089 |
| R-11-05-6 | N PHẢI không lớn hơn ngày đồng hồ UTC+7 cộng một ngày (MOD-11 đọc ngày đồng hồ lúc kiểm); vi phạm thì chặn, không ghi gì, hiện "Ngày mới [ngày N] lớn hơn ngày hiện tại cộng một ngày [ngày C cộng một]." | BR-M11-066, DC-01, AC-M11-090 |
| R-11-05-7 | Khi khách sạn đã có dòng `NightAuditLog` loại Close, N PHẢI lớn hơn `Date` của dòng Close mới nhất (dòng Close có `Id` lớn nhất, kể cả khi sau đó đã có dòng Reopen hoặc SetDate); chưa có dòng Close thì không áp dụng. Vi phạm thì chặn, không ghi gì, hiện "Ngày mới [ngày N] phải lớn hơn ngày đã đóng gần nhất [ngày L]." Chức năng KHÔNG lùi ngày hệ thống qua ngày đã đóng: muốn lùi thì dùng Mở lại ngày từng ngày. | BR-M11-067, AC-M11-091, AC-M11-010 |
| R-11-05-8 | KHÔNG có cảnh báo lùi quá 31 ngày và KHÔNG có cờ xác nhận ở lệnh gọi thẳng API: GATE-06 đã chặn cứng khi còn dữ liệu nghiệp vụ từ `FromDate` nên nhập lùi xa không làm sai dữ liệu; cảnh báo xác nhận khi lùi quá 31 ngày chỉ có ở form tạo khách sạn của MOD-02. | BR-M11-103, XF-31, AC-M11-163 |
| R-11-05-9 | Ba điều kiện của N (R-11-05-5, R-11-05-6, R-11-05-7) được kiểm ở giao diện khi chọn N và kiểm lại ở máy chủ dưới khoá độc quyền `TimeSystem` trong TX-18; vi phạm thì chặn, nêu điều kiện bằng đúng thông điệp trên, nhả khoá, không ghi gì. | BR-M11-070, XF-31 bước 1 |
| R-11-05-10 | Sau khi N qua ba điều kiện, chạy GATE-06 theo LF-M11-01 với `FromDate` bằng nhỏ hơn của N và ngày hệ thống hiện tại D, kèm loại thao tác và ngày mới N trong ngữ cảnh của cổng; mỗi kiểm chỉ kiểm không có dữ liệu nghiệp vụ mang ngày từ `FromDate`; dữ liệu của ngày trước `FromDate` KHÔNG làm chặn. | BR-M11-063, BR-M11-068, AC-M11-093, AC-M11-095 |
| R-11-05-11 | Mọi kiểm của GATE-06 chỉ có mức Chặn; có vướng thì chặn cứng, không ghi gì, hiện tổng số vướng (kể cả vướng nằm ngoài các dòng chi tiết) cùng các dòng chi tiết (tối đa 200 mỗi kiểm, phân trang theo DC-14: mặc định 50, tối đa 100) và liên kết Xem đầy đủ khi tổng lớn hơn số dòng đã trả; thông điệp "Không thể sửa ngày hệ thống từ [ngày D] sang [ngày N]: còn [số vướng] vướng." | BR-M11-068, BR-M11-057, AC-M11-094 |
| R-11-05-12 | Mỗi kiểm viết dạng tập, chỉ đọc, chạy song song, tối đa CF-12 giây mỗi kiểm và CF-31 giây cả lần; kiểm trả lỗi là vướng Chặn `KIEM_TRA_LOI`, kiểm quá hạn là vướng Chặn `QUA_THOI_GIAN`, thông điệp "Không kiểm tra được điều kiện của [module]"; các kiểm còn lại vẫn chạy. | BR-M11-058, BR-M11-081, LF-M11-01 |
| R-11-05-13 | MOD-08 đăng ký kiểm: chưa có giao dịch hiệu lực nào mang ngày từ `FromDate`; giao dịch ở trang 100 (đã huỷ, INV-25) không tính (F-08-09, R-08-09-64). | BR-M11-068, D45 |
| R-11-05-14 | MOD-06 đăng ký kiểm: chưa đổi trạng thái phòng-đơn ở ngày từ `FromDate` (đọc `StatusDateSystem`; Đổi phòng không tính); riêng khi N lớn hơn ngày hệ thống hiện tại thì không còn phòng-đơn Checkin (không nhảy qua đêm của phòng đang ở; MOD-06 so N với ngày hệ thống hiện tại qua ngữ cảnh của cổng) (bảng của MOD-06 đã có ở `sql-table/`, A-70). | BR-M11-068, BR-M11-040, D91, OQ-M11-015 (đã đóng), AC-M11-105 |
| R-11-05-15 | MOD-10 đăng ký kiểm: chưa có ca mở hoặc đóng từ `FromDate`; MOD-12: chưa có biến động kho từ `FromDate` (mã vướng `KHO_CO_BIEN_DONG_NGAY_MOI`, mọi kho, không tính cặp dòng kho đối ứng của giao dịch bán đã huỷ); hoá đơn điện tử không kiểm (dev 2026-12-13: hoá đơn điện tử không liên quan đến đóng ngày) (MOD-10 ở F-10-07, R-10-07-34; MOD-12 ở F-12-05). | BR-M11-068, BR-M11-042, BR-M11-041, BR-M11-043 |
| R-11-05-16 | MOD-07 đăng ký kiểm CHỈ ở GATE-06 của Sửa ngày hệ thống: chưa có hồ sơ khai báo lưu trú mang ngày đến từ `FromDate` (ngày của hồ sơ là ngày đồng hồ UTC+7 của `ActualCheckInTime`; hồ sơ có cờ lỗi thời `IsObsolete` true không tính), mã vướng `KHAI_BAO_CO_DU_LIEU` (F-07-01, R-07-01-47). MOD-13 không đăng ký kiểm: khiếu nại không chặn Sửa ngày hệ thống. | BR-M11-068, BR-M11-063, OQ-M11-026 (đã đóng) |
| R-11-05-17 | Xem trước chạy GATE-06 khi chọn N hợp lệ và khi bấm Kiểm tra lại, với `FromDate` tính theo N đang chọn; chỉ đọc: không giữ khoá độc quyền, không ghi, không phát sự kiện; kết quả chỉ để tham khảo vì TX-18 kiểm lại từ đầu. | BR-M11-074, BR-M11-030, AC-M11-102 |
| R-11-05-18 | Sửa ngày hệ thống bắt buộc có lý do: `Note` sau khi bỏ khoảng trắng đầu và cuối phải còn từ 1 đến 500 ký tự; thiếu thì không gửi lệnh và hiện "Vui lòng nhập lý do sửa ngày hệ thống."; quá 500 ký tự thì khoá nút Xác nhận sửa ngày. Ràng buộc `CK_NightAuditLog_Note` (dòng không phải Close phải có lý do không rỗng) là lưới an toàn ở CSDL. | BR-M11-069, AC-M11-096, NightAuditLog.sql |
| R-11-05-19 | Lệnh mang `NewDate`, `ExpectedDate` (ngày hệ thống người dùng thấy), `ExpectedLogId` (`Id` dòng mới nhất người dùng thấy; trống khi khách sạn chưa có dòng nhật ký, và vẫn hợp lệ), `RequestId` và `Note`. Thứ tự trong TX-18: tra (`HotelId`, `RequestId`) ở `CommandRequest` TRƯỚC mọi so sánh Expected và trước khi lấy khoá độc quyền (đã có kết quả đã lưu thì trả đúng kết quả đó, `ERR-DUP`); rồi lấy khoá độc quyền `TimeSystem`; `Date` hiện tại khác `ExpectedDate` thì `ERR-DAY` "Ngày hệ thống đã đổi từ [ngày cũ] sang [ngày mới]. Tải lại màn hình rồi làm lại."; dòng mới nhất có `Id` khác `ExpectedLogId` thì `ERR-STATE` "Dữ liệu đã đổi so với lúc bạn mở màn hình. Tải lại màn hình rồi làm lại."; cả hai không ghi gì. | BR-M11-070, DC-08, AC-M11-097 |
| R-11-05-20 | `RequestId` do giao diện sinh khi mở hộp xác nhận, giữ nguyên khi bấm lại cùng hộp hoặc tải lại màn để làm tiếp cùng ý định, sinh mới sau `ERR-STATE` hoặc khi mở lại hộp. Chỉ kết quả Thành công và `ERR-STATE` được lưu theo `RequestId`; `ERR-DAY`, `ERR-BUSY` và mọi từ chối khác không lưu, nên gửi lại sau khi lần đầu đã commit trả `ERR-DUP` (không nhận `ERR-DAY` hay `ERR-STATE` oan) và chỉ có một dòng SetDate. | BR-M11-070, DC-08, CommandRequest.sql, AC-M11-097 |
| R-11-05-21 | TX-18 lấy khoá độc quyền dòng `TimeSystem` của khách sạn; chờ mọi giao dịch đang giữ khoá chia sẻ (TX-01 đến TX-07, TX-13, TX-14, TX-15, TX-19, TX-21, TX-28 và mỗi dòng của lô TX-16) xong, tối đa CF-31 giây; hết hạn thì `ERR-BUSY` "Hệ thống đang bận, thử lại sau ít phút", rút khỏi hàng đợi, không ghi gì, không lưu theo `RequestId`. Giao dịch đến sau chờ ngày mới, hoặc nhận `ERR-DAY` nếu lệnh mang ngày cũ; không có giao dịch mang `DateSystem` lệch ngày hệ thống lúc commit. | BR-M11-070, BR-M11-101, BR-M11-016, AC-M11-098 |
| R-11-05-22 | Kiểm đầu vào của lệnh ở máy chủ (từ chối cả lệnh, không ghi gì, không phát sự kiện): `ExpectedDate` thiếu hoặc không phải ngày hợp lệ trả `ERR-INPUT` "Thiếu ngày hệ thống mong đợi hoặc ngày không hợp lệ" (trước khi lấy khoá, không lưu theo `RequestId`); `NewDate` thiếu hoặc không phải ngày hợp lệ "Thiếu ngày mới hoặc ngày không hợp lệ"; `ExpectedLogId` có mà không phải số nguyên "Mã dòng nhật ký không hợp lệ"; `RequestId` thiếu "Mã lệnh không hợp lệ"; `Note` trống hoặc chỉ khoảng trắng "Vui lòng nhập lý do sửa ngày hệ thống."; `Note` quá 500 ký tự sau khi bỏ khoảng trắng "Ghi chú tối đa 500 ký tự." | BR-M11-106, AC-M11-193 |
| R-11-05-23 | Khi không còn vướng, trong CÙNG một giao dịch TX-18: đặt `TimeSystem.Date` bằng N (giờ 00:00:00); ghi một dòng `NightAuditLog` (`Action` 2 SetDate, `Date` là N, `PreviousDate` là ngày hệ thống trước khi sửa, `UserId` là người bấm Xác nhận, `CreatedDate` giờ UTC+7 lúc ghi, `Note` là lý do; tám cột kết quả kiểm và niêm phong để trống); ghi nhật ký của lõi. Ràng buộc `CK_NightAuditLog_PreviousDate` (chỉ dòng SetDate có `PreviousDate`) là lưới an toàn. | BR-M11-071, NightAuditLog.sql, AC-M11-092, AC-M11-099 |
| R-11-05-24 | Sửa ngày hệ thống KHÔNG ghi `NightAuditAvailability` và KHÔNG phát sự kiện (không EV-10, EV-11, EV-23): module khác đọc ngày mới qua VW-01. Không sửa và không xoá dòng Close cũ hay dòng `NightAuditAvailability` đã có. | BR-M11-071, BR-M11-073, BR-M11-005, AC-M11-099 |
| R-11-05-25 | Nhật ký của lõi ghi trong cùng TX-18, kèm `HotelId`, người thực hiện, lý do, ngày hệ thống trước và sau (đổi giá trị ghi vào `adm.Log`, MỘT dòng mỗi trường đổi, `TimeSystem.Date`: cũ → mới, `ObjectType` / `ObjectId` là chức năng / bản ghi, `DepartmentId` là khách sạn; không có bảng `AuditLog`); lỗi ghi nhật ký cũng là lỗi của TX-18: rollback toàn bộ. | BR-M11-008, BR-M11-071, BR-M11-073, A-67, AC-M11-101 |
| R-11-05-26 | Lỗi ở bất kỳ bước ghi nào của TX-18: không đổi `TimeSystem`, không ghi `NightAuditLog`, không ghi nhật ký của lõi; EV-23 KHÔNG phát cho Sửa ngày hệ thống; người dùng thấy "Sửa ngày hệ thống không thành công, chưa đổi gì. Thử lại hoặc báo quản lý." | BR-M11-073, AC-M11-101 |
| R-11-05-27 | Sau Sửa ngày hệ thống, dòng `NightAuditLog` mới nhất là SetDate nên Mở lại ngày khoá ("Chỉ mở lại được ngày vừa đóng gần nhất. Dòng nhật ký mới nhất của khách sạn không phải Đóng ngày.") cho tới khi có một Đóng ngày thành công; dòng SetDate không che dòng Close mới nhất chưa bị Mở lại khi đối soát niêm phong ở lần Đóng ngày kế tiếp. | BR-M11-033, BR-M11-099, AC-M11-099, AC-M11-183 |
| R-11-05-28 | `NightAuditLog` chỉ ghi thêm: KHÔNG sửa, KHÔNG xoá qua ứng dụng, kể cả người có quyền cao nhất. | BR-M11-005, INV-01 |
| R-11-05-29 | Sửa ngày hệ thống là hành động nhạy cảm có mã truy vết `M11-F05-SET_DATE` (khai `default: deny`, CR-13) cùng mã xem `M11-F05-VIEW`; bắt buộc lý do; mã SRS chỉ là cột truy vết, tên quyền là `Controller/Action` ở SSO; vai trò nào được dùng do lõi cấu hình sau, giai đoạn 1 luồng phẳng. | BR-M11-072, A-09, CR-04, CR-13, D12, AC-M11-100 |
| R-11-05-30 | Nút Sửa ngày hệ thống khoá khi ô N trống hoặc vi phạm R-11-05-5, R-11-05-6, R-11-05-7, khi bảng Vướng còn vướng, khi khách sạn chưa có `TimeSystem`, hoặc khi đang xử lý; nút Xác nhận sửa ngày khoá CHỈ khi đang xử lý; ô Lý do trống thì bấm sẽ tô đỏ ô và nhảy tới ô, không gửi lệnh [dev 2026-12-24 chốt review UX S5a]. Ô Ngày mới N luôn nhập được; lỗi của N hiện NGAY dưới ô N (lõi), không còn khung lỗi rời [dev 2026-12-24 S5b]. | 04_F05 Hành động và nút, BR-M11-069 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý (mã `ERR-*` và mã vướng theo hợp đồng và SRS; tên có [AI đề xuất] do AI đặt). Thông điệp theo SRS.

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Khách sạn chưa có dòng `TimeSystem` | NO_SYSTEM_DATE [AI đề xuất; đổi từ NO_TIME_SYSTEM theo C1, Q-73] | "Khách sạn chưa có ngày hệ thống"; khoá Sửa ngày hệ thống; lệnh gọi thẳng bị từ chối |
| N bằng ngày hệ thống hiện tại | NEW_DATE_SAME [AI đề xuất] | "Ngày mới phải khác ngày hệ thống hiện tại [ngày D]."; khoá nút; lệnh gọi thẳng bị từ chối, không ghi |
| N lớn hơn ngày đồng hồ cộng một ngày | NEW_DATE_TOO_LATE [AI đề xuất] | "Ngày mới [ngày N] lớn hơn ngày hiện tại cộng một ngày [ngày C cộng một]."; khoá nút; từ chối, không ghi |
| N không lớn hơn ngày Close mới nhất | NEW_DATE_BEFORE_CLOSE [AI đề xuất] | "Ngày mới [ngày N] phải lớn hơn ngày đã đóng gần nhất [ngày L]."; khoá nút; từ chối, không ghi |
| Còn vướng của module đăng ký kiểm | GATE_BLOCKED [AI đề xuất] | "Không thể sửa ngày hệ thống từ [ngày D] sang [ngày N]: còn [số vướng] vướng."; liệt kê vướng; không ghi gì |
| Còn phòng-đơn Checkin mà N lớn hơn ngày hệ thống hiện tại | (mã vướng do MOD-06 đặt) | Vướng Chặn; không nhảy qua đêm của phòng đang ở |
| Hồ sơ khai báo lưu trú mang ngày đến từ `FromDate` | KHAI_BAO_CO_DU_LIEU | Vướng Chặn (chỉ ở Sửa ngày hệ thống) |
| Biến động kho từ `FromDate` | KHO_CO_BIEN_DONG_NGAY_MOI | Vướng Chặn |
| Giao dịch, đổi trạng thái phòng-đơn, ca từ `FromDate` | (mã vướng do MOD-08, MOD-06, MOD-10 đặt) | Vướng Chặn; nêu từng kiểm trong bảng Vướng |
| Một kiểm trả lỗi | KIEM_TRA_LOI | Vướng Chặn "Không kiểm tra được điều kiện của [module]" |
| Một kiểm quá CF-12 hoặc chưa trả lời khi hết CF-31 | QUA_THOI_GIAN | Vướng Chặn, thông điệp như trên |
| `ExpectedDate` thiếu hoặc không phải ngày hợp lệ | ERR-INPUT | "Thiếu ngày hệ thống mong đợi hoặc ngày không hợp lệ"; từ chối cả lệnh; không lưu theo `RequestId` |
| `NewDate` thiếu hoặc không phải ngày hợp lệ | NEW_DATE_INVALID [AI đề xuất] | "Thiếu ngày mới hoặc ngày không hợp lệ"; từ chối cả lệnh |
| `ExpectedLogId` có mà không phải số nguyên | EXPECTED_LOG_INVALID [AI đề xuất] | "Mã dòng nhật ký không hợp lệ"; từ chối cả lệnh (trống hợp lệ khi khách sạn chưa có dòng nhật ký) |
| `RequestId` thiếu | REQUEST_ID_INVALID [AI đề xuất] | "Mã lệnh không hợp lệ"; từ chối cả lệnh |
| `Note` trống hoặc chỉ khoảng trắng | REASON_REQUIRED [AI đề xuất] | "Vui lòng nhập lý do sửa ngày hệ thống."; không gửi lệnh (giao diện), từ chối (gọi thẳng) |
| `Note` quá 500 ký tự | NOTE_TOO_LONG [AI đề xuất] | "Ghi chú tối đa 500 ký tự."; từ chối cả lệnh |
| Ngày hệ thống đã đổi giữa lúc mở màn và lúc xác nhận | ERR-DAY | "Ngày hệ thống đã đổi từ [ngày cũ] sang [ngày mới]. Tải lại màn hình rồi làm lại."; không ghi gì; không lưu theo `RequestId` |
| Dòng nhật ký mới nhất đã đổi so với lúc mở màn | ERR-STATE | "Dữ liệu đã đổi so với lúc bạn mở màn hình. Tải lại màn hình rồi làm lại."; không ghi gì; lưu theo `RequestId`; giao diện sinh `RequestId` mới |
| Gửi lại cùng `RequestId` đã Thành công | ERR-DUP | Trả đúng kết quả của lần đầu; chỉ có một dòng SetDate |
| Chờ khoá độc quyền `TimeSystem` quá CF-31 giây | ERR-BUSY | "Hệ thống đang bận, thử lại sau ít phút"; rút khỏi hàng đợi; không ghi gì; không lưu theo `RequestId` |
| Lỗi ghi ở bước ghi của TX-18, kể cả lõi từ chối ghi nhật ký | WRITE_FAILED [AI đề xuất] | Rollback toàn bộ; "Sửa ngày hệ thống không thành công, chưa đổi gì. Thử lại hoặc báo quản lý."; không EV-23 |
| `HotelId` của lệnh lệch bản ghi | HOTEL_MISMATCH [AI đề xuất] | Từ chối ở máy chủ, không ghi |
| Người dùng không có quyền `NightAudit/SetDate` | FORBIDDEN [AI đề xuất] | Không dùng được nút Sửa ngày hệ thống; gọi thẳng API bị từ chối |

## Phạm vi dữ liệu & quyền
- Quản lý khách sạn chỉ xem và sửa ngày hệ thống của khách sạn đang mở; không thấy dữ liệu của khách sạn khác (A-10).
- Quyền theo `Controller/Action` ở SSO (A-09), tên ở tệp luồng §3: K25 `NightAudit/SetDate`. Màn xem trước là thao tác chỉ xem, không phải key (tên `NightAudit/PreviewSetDate` [AI đề xuất]). Mã truy vết SRS (không dùng làm tên quyền): M11-F05-VIEW, M11-F05-SET_DATE. Quyền mở màn đích của dòng vướng do module đích quyết định.
- Giai đoạn 1 luồng phẳng: vai trò quản trị có mọi quyền (D12), nên Quản trị viên (SRS: "quản trị viên hoặc quản lý") vẫn dùng được dù key gán `QUAN_LY`.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `TimeSystem` | SELECT | `HotelId`, `Date` (lấy khoá độc quyền hàng của khách sạn trong TX-18; xem trước chỉ đọc, không khoá) |
| `TimeSystem` | UPDATE | `Date` (đặt bằng ngày mới N, có thể lớn hơn hoặc nhỏ hơn ngày hiện tại) |
| `NightAuditLog` | SELECT | `Id`, `HotelId`, `Date`, `Action` (dòng mới nhất, để xác định `ExpectedLogId`; dòng Close mới nhất, để xác định ngày đóng gần nhất L) |
| `NightAuditLog` | INSERT | `HotelId`, `Date` (N), `Action` (2), `UserId`, `CreatedDate`, `Note` (lý do), `PreviousDate` (ngày hệ thống trước khi sửa); tám cột kết quả kiểm, niêm phong để trống; không UPDATE, không DELETE |
| `Hotel` | SELECT | `Code`, `Name`, `GateCheckTimeoutSeconds` (CF-12), `GateRunTimeoutSeconds` (CF-31) |
| `CommandRequest` | SELECT / INSERT | `HotelId`, `RequestId`, `ResultCode` (`OK` hoặc `ERR-STATE`), `ReasonCode`, `ResultJson`, `CreatedDate` — tra trước mọi so sánh, lưu kết quả Thành công và `ERR-STATE` |
| `adm.Log` (lõi) | INSERT | nhật ký thao tác và nhật ký đổi giá trị từng trường (A-67), cùng TX-18 |

`NightAuditAvailability` KHÔNG đổi (Sửa ngày hệ thống không ghi dòng nào) nên không khai ở `tables:`. Bảng của các module khác đã có ở `sql-table/` (A-70, A-72, A-74) nhưng không khai thêm vì MOD-11 không đọc trực tiếp (chỉ chạy kiểm do module sở hữu dữ liệu đăng ký): giao dịch (MOD-08, F-08-09), phòng-đơn và `StatusDateSystem` (MOD-06), hồ sơ khai báo lưu trú (MOD-07, F-07-01); ca làm việc (MOD-10, bảng `Shift*`, `ShiftDayCut`; F-10-07), biến động kho (MOD-12, F-12-05). Chức năng không phát sự kiện nên không dùng outbox của lõi.

## Giao diện

**[dev 2026-12-12 — «các chức năng phụ mở popup là tốt nhất»]** M1 mở bằng HỘP `dialog-xl` trên trang «Ngày hệ thống» (không còn trang / route riêng). Đầu hộp: `Kiểm tra lại` · trợ giúp; chân hộp: `Đóng` · `Sửa ngày hệ thống` (khoá kèm chú thích). Bảng «Kết quả kiểm» hiện TÊN điều kiện; thẻ Vướng chỉ hiện khi có vướng. Sửa xong thì trang đọc lại ngày. Chỗ nào bên dưới còn ghi «trang» / «nút trang» thì đọc là hộp.
[dev duyệt 2026-11-21] (Q-61, theo mặc định: chấp nhận các điểm đề xuất và điểm chung ở decisions.md; A-81) Căn cứ: loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`analytics-dashboard`, `confirm`, `form-dialog` trong `fe-ui-catalog.yaml`; `ux/kinds/analytics-dashboard.md`, `confirm.md`, `ux-global.md`); ô, cột, nút và thông điệp lấy từ bảng "Hành động và nút", "Trường dữ liệu" và "Luồng" của SRS (`04_F05_sua-ngay-he-thong`). **SRS chỉ mô tả bằng chữ, không có mockup** (SRS cũ không có chức năng sửa ngày hệ thống; SRS ghi mọi nút, thông điệp và hộp thoại là đề xuất của SRS mới), nên bố cục chi tiết là thiết kế mới của AI (D10). Khung FE chưa có kiểu "màn chọn giá trị rồi kiểm điều kiện": M1 mượn khuôn `analytics-dashboard` (dải trạng thái, bảng chỉ xem có phân trang) cộng một ô ngày, chưa kiểm template nào khớp hoàn toàn (D4); M2 dùng hộp `confirmWithNote` của lõi, có giới hạn đã đọc ở `confirm.md` (nhãn ô và nút phụ viết cứng).

**Màn và luồng.** M1 Màn Sửa ngày hệ thống (trang; chọn ngày mới N → tự chạy xem trước) → bấm **Sửa ngày hệ thống** (chỉ khi N hợp lệ và không vướng) → M2 Hộp xác nhận sửa ngày (`confirmWithNote`, `dialog-md`) → Xác nhận thành công thì đóng hộp, toast, M1 tải lại với ngày mới; thất bại thì M3. Lối phụ: liên kết Xem đầy đủ của từng kiểm, liên kết mở chỗ sửa của module đăng ký kiểm, liên kết sang Nhật ký đóng ngày (F-11-04). Không có màn xem riêng: M1 đã là màn xem (D11).

**M1 — Màn Sửa ngày hệ thống.** Đầu trang: tiêu đề "Sửa ngày hệ thống" kèm tên khách sạn; hai nút bên phải: `Kiểm tra lại` (viền, luôn hiện) và `Sửa ngày hệ thống` (chính; khoá theo R-11-05-30, khoá thì có chú thích nêu đúng lý do). Hàng thông tin chỉ đọc (`ct-info`): Ngày hệ thống hiện tại [D] · Ngày đồng hồ (UTC+7) [C] · Ngày đóng gần nhất [L] ("Chưa có" khi chưa có dòng Close) · Khoảng ngày chọn được ("[L + 1] đến [C + 1]"; chưa có Close thì "đến [C + 1]"). Ô nhập: **Ngày mới N*** (ô ngày `ct-date`, trống, luôn nhập được; lỗi hiện ngay dưới ô bằng đúng ba thông điệp của R-11-05-5 đến R-11-05-7; khi N hợp lệ hiện chữ phụ "Kiểm dữ liệu từ ngày [FromDate]" [AI đề xuất]). Dải trạng thái: trước khi chọn N là `g-note` tông thông tin "Chọn ngày mới để kiểm tra điều kiện"; N vi phạm hoặc còn vướng thì `g-status-band` đỏ ("Không thể sửa ngày hệ thống từ [D] sang [N]: còn [số vướng] vướng." hoặc thông điệp của điều kiện vi phạm); sạch thì xanh ("Có thể sửa ngày hệ thống từ [D] sang [N]"); bên phải dải: "Tổng [số vướng] vướng".
Thẻ **Vướng** (`readonly-table` tương tác, `paging: true`, 50 dòng mỗi trang, chọn 50 hoặc 100): Mã vướng · Thông điệp (xuống dòng) · Module · Nhóm · Số vướng · cột tác vụ nút icon `Xem đầy đủ` (chỉ khi tổng của kiểm lớn hơn số dòng chi tiết; kèm "Hiện [200] trong [N] vướng") và `Mở chỗ sửa` (nếu module trả lối sửa). Sắp theo module rồi mã vướng [AI đề xuất]. Không có hàng lọc (SRS không có).
Trạng thái: bảng Vướng trống (chưa vẽ thẻ) cho tới khi N hợp lệ; sau đó lần đầu `g-skeleton` kèm "Đang kiểm tra điều kiện sửa ngày…"; tải lại giữ dữ liệu cũ + vạch tiến trình; lỗi tải `g-error-state` + `Thử lại`; không vướng: thẻ Vướng hiện "Không có vướng"; khách sạn chưa có `TimeSystem`: `g-note` "Khách sạn chưa có ngày hệ thống", ẩn ô N, khoá cả hai nút. Đổi N khi đang chạy thì huỷ lượt cũ và chạy lượt mới (đề xuất chờ 500 ms sau lần gõ cuối [AI đề xuất]).

**M2 — Hộp xác nhận sửa ngày (`confirmWithNote`, `dialog-md`).** Tiêu đề "Sửa ngày hệ thống?". Thân theo thứ tự hậu quả, đối tượng, ô nhập: (1) `g-note` tông cảnh báo, chữ của SRS: "Sửa ngày hệ thống từ [D] sang [N]? Mọi form đang mở ở ngày cũ sẽ phải tải lại."; (2) `facts` (`ct-info` kiểu bảng): Khách sạn · Từ ngày · Sang ngày · Kiểm dữ liệu từ ngày [FromDate]; (3) ô nhiều dòng **Lý do** (bắt buộc, tối đa 500 ký tự sau khi bỏ khoảng trắng, đếm ký tự; trống hiện "Vui lòng nhập lý do sửa ngày hệ thống."); chân hộp: `Hủy` và `Xác nhận sửa ngày` (nút chính `primary`; khoá khi lý do trống hoặc đang xử lý). Lệnh chạy NGAY TRONG hộp: nút quay vòng, `Hủy` khoá; thất bại giữ hộp và lý do đã gõ.

**M3 — Kết quả lỗi.** `ERR-DAY` và `ERR-STATE`: toast lỗi với thông điệp ở R-11-05-19, đóng hộp, M1 tải lại và làm mới `ExpectedDate`, `ExpectedLogId`. Vướng mới phát sinh trong TX-18 hoặc N vi phạm khi kiểm lại dưới khoá: đóng hộp, M1 chạy lại và hiện thông điệp. `ERR-BUSY`: giữ hộp, `g-note` "Hệ thống đang bận, thử lại sau ít phút", giữ `RequestId` và lý do. Lỗi ghi: `g-note` "Sửa ngày hệ thống không thành công, chưa đổi gì. Thử lại hoặc báo quản lý." giữ hộp. Thành công: đóng hộp, toast "Đã sửa ngày hệ thống từ [D] sang [N]. Ngày hệ thống hiện tại là [N].", M1 tải lại.

**Hình phác (M1 / M2).** **[dev 2026-12-24, NightAudit decisions #52 S1]** Chữ trong hình phác theo MÀN HIỆN TẠI: không mã kiểm `NA-nn`, mã vướng, mã module, không «ms» (cột thời gian, đuôi dải), không «UTC+7»; hiện tên đọc được (tên kiểm, tên module), ngày kiểu dd/MM/yyyy, nhãn «Ngày thật hôm nay» thay «Ngày đồng hồ», cột nút «Hành động», nút «Huỷ». Mã chỉ còn ở chú giải biểu tượng «Cần hỗ trợ kỹ thuật». Các chữ «UTC+7», «ms», «Mã kiểm» trong phần mô tả M1 / M2 ở trên là chữ gốc của SRS; màn thật không hiện. Bố cục khối của hình phác vẫn là phác SRS; bố cục thật xem `_contracts/modules/NightAudit/ui-design.md`.
```
 M1  Sửa ngày hệ thống · KS Demo                                [Kiểm tra lại] [Sửa ngày hệ thống]
 Ngày hệ thống 10/11/2026 · Ngày thật hôm nay 17/11/2026 · Ngày đóng gần nhất Chưa có · Chọn được: đến 18/11/2026
 Ngày mới N* [ 17/11/2026 ]   Kiểm dữ liệu từ ngày 10/11/2026
 [ĐỎ] Không thể sửa ngày hệ thống từ 10/11/2026 sang 17/11/2026: còn 6 vướng.        Tổng 6 vướng
 Vướng                                                                                (50 dòng / trang)
  Điều kiện                         Thông điệp                              Module            Người thực hiện   Hành động
  Khai báo lưu trú trong ngày mới   Có hồ sơ khai báo mang ngày đến …        Khai báo lưu trú  Không xác định    [Mở chỗ sửa]
 M2 (md)  Sửa ngày hệ thống?
  (!) Sửa ngày hệ thống từ 10/11/2026 sang 17/11/2026? Mọi form đang mở ở ngày cũ sẽ phải tải lại.
  Khách sạn KS Demo | Từ ngày 10/11/2026 | Sang ngày 17/11/2026 | Kiểm dữ liệu từ ngày 10/11/2026
  Lý do*  [ ............................................ ]  0/500
                                                   [Huỷ] [Xác nhận sửa ngày]
```

**Điểm cần dev quyết**
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-11-05-1 | **Thay (dev 2026-12-12): M1 là HỘP** (trước: trang) mượn khuôn `analytics-dashboard` (dải `g-status-band`, `readonly-table` có `paging: true`) cộng ô ngày N; chưa kiểm template khung khớp hoàn toàn, và catalog ghi blockKind `status-band` "chỉ ở ops-config-page" nên khai spec cần kiểm gate | `form-dialog` nhập N rồi hiện kết quả trong hộp `dialog-xl`: gọn nhưng bảng Vướng phân trang trong hộp chưa kiểm; `wizard` "Chọn ngày → Kiểm tra → Xác nhận": khung chưa có consumer thật, SRS không mô tả bước |
| UI-11-05-2 | Ô N là ô ngày nhập tự do (SRS: "luôn nhập được"), vi phạm thì báo lỗi dưới ô và khoá nút; không giới hạn trong lịch | Giới hạn lịch theo khoảng chọn được (từ L + 1 đến C + 1): ít lỗi nhập hơn nhưng chưa kiểm `ct-date` có nhận cận dưới và cận trên, và lệch SRS |
| UI-11-05-3 | Xem trước tự chạy khi N hợp lệ (đúng SRS), chờ 500 ms sau lần gõ cuối, huỷ lượt cũ khi đổi N | Chỉ chạy khi bấm Kiểm tra lại: ít tải cho GATE-06 nhưng thêm một thao tác và lệch SRS ("chạy khi chọn N hợp lệ") |
| UI-11-05-4 | Hộp xác nhận dùng `confirmWithNote` của lõi (ghi chú tối đa 500 khớp SRS, chạy lệnh trong hộp, giữ lý do khi lỗi); nhãn ô là "Ghi chú (bắt buộc)" viết cứng thay cho "Lý do" của SRS | Hộp tự dựng (`fe-patterns` §B18) với nhãn "Lý do" đúng SRS: tốn công hơn, mất sự đồng nhất với các hộp lý do khác |
| UI-11-05-5 | Hiện thêm dòng "Kiểm dữ liệu từ ngày [FromDate]" (nhỏ hơn của N và D) ở M1 và M2 để người dùng hiểu vì sao kiểm các ngày đó | Không hiện (đúng chữ SRS): gọn hơn nhưng khó hiểu khi N nhỏ hơn D mà vướng ở ngày D |
| UI-11-05-6 | KHÔNG có cảnh báo lùi quá 31 ngày và không có ô xác nhận thêm (BR-M11-103 cấm) | Thêm cảnh báo mềm khi lùi xa: trái BR-M11-103 ("KHÔNG ĐƯỢC"), cần đổi SRS trước |
| UI-11-05-7 | Sau khi sửa thành công ở lại M1, dải nêu ngày hệ thống mới và có liên kết "Xem nhật ký đóng ngày" | Tự chuyển sang Nhật ký đóng ngày (F-11-04) để thấy dòng SetDate vừa ghi: tiện kiểm nhưng mất ngữ cảnh khi cần sửa tiếp |
| UI-11-05-8 | Không có Xuất / Nhập Excel và không có nút Lịch sử (điểm chung C3); nhật ký thao tác xem ở F-11-04 | Thêm `Xuất Excel` bảng Vướng: ngoài SRS, cần endpoint `Export` |

## Còn mở
- Đã sửa theo soát chéo: mã lỗi khách sạn chưa có ngày hệ thống là `NO_SYSTEM_DATE` (C1).
- Giao diện: dev đã duyệt theo mặc định ngày 2026-11-21 (A-81).
- Chức năng không có OQ của SRS mở ở chính nó (OQ-M11-003, OQ-M11-010, OQ-M11-011, OQ-M11-013, OQ-M11-015 đã đóng bằng hợp đồng 0.4.1), nên `trang_thai` là `chot`; chỉ giao diện còn chờ duyệt.
- SRS không đặt cận dưới cho N ngoài "lớn hơn ngày đóng gần nhất" (khi có): EV-18 chặn ngày bắt đầu trước 2000-01-01 (BR-M11-011) nhưng Sửa ngày hệ thống thì không, và `TimeSystem.sql` cũng không đặt cận (A-81 điểm 14). Đang theo SRS (không cận); nếu dev muốn cùng cận 2000-01-01 thì thêm quy tắc kiểm ở máy chủ và ở giao diện (SRS chưa nêu).
- SRS ghi nhật ký của lõi là `AuditLog`; theo A-67 chỉ có `adm.Log` của lõi, MỘT dòng mỗi trường đổi (R-11-05-25). Cách đối chiếu "lỗi ghi nhật ký là lỗi của TX-18" với cam kết của lõi chờ CO-7 (OQ-M11-027, nêu ở F-11-02).
- Ngoài `open:` nhưng ghi để theo dõi, không đổi quy tắc của chức năng này: OQ-M11-006 (cột người thực hiện của `NightAuditLog` là `UserId`, lệch A-59, A-81 điểm 15); OQ-M11-030 (hợp đồng chưa nêu độ dài `RequestId`, `CommandRequest.RequestId` hiện `varchar(64)`).
- SRS gán tác nhân "quản trị viên hoặc quản lý" (D34); tệp luồng chốt Quản lý (A-25, A-25); luồng phẳng giai đoạn 1 khiến Quản trị viên vẫn dùng được, cần quyết lại khi bật phân quyền.
- Phần Sửa ngày hệ thống hoàn thiện ở đợt 4 (SRS `00_danh-sach-module`), khi MOD-06, MOD-07, MOD-08, MOD-10, MOD-12 đã đăng ký kiểm vào GATE-06; trước đó cổng chỉ chạy kiểm sẵn của MOD-11 (khách sạn mới chưa có dữ liệu nên sửa được ngay).
