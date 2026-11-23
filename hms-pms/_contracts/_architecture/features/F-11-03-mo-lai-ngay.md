---
id: F-11-03
name: Mở lại ngày
module: NightAudit
module_no: 11
actor: QUAN_LY — Quản lý khách sạn
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §2.4 §3 K24, doc/modules/MOD-11_dong-ngay/04_F03_mo-lai-ngay.md, doc/modules/MOD-11_dong-ngay/01_quy-tac-chung.md, doc/modules/MOD-11_dong-ngay/05_du-lieu.md, doc/modules/MOD-11_dong-ngay/06_tich-hop.md, doc/modules/MOD-11_dong-ngay/07_nghiem-thu_F03.md, A-09, A-10, A-25, A-26, A-55, A-59, A-67, A-68, Q-60, Q-61, DC-08, GATE-06, TX-08, EV-11, CF-30, OQ-M11-002, OQ-M11-031]
tables:
  - sql-table/TimeSystem.sql | doc-ghi
  - sql-table/NightAuditLog.sql | doc-ghi
  - sql-table/Hotel.sql | chi-doc
  - sql-table/CommandRequest.sql | doc-ghi
enums: [ENightAuditAction, EProcessLogAction]
open: []
---

# F-11-03 — Mở lại ngày

## Mục tiêu
Mở lại ngày vừa đóng gần nhất: lùi ngày hệ thống đúng một ngày khi ngày mới chưa phát sinh dữ liệu nào cản (cổng GATE-06) và còn trong thời hạn mở lại của khách sạn (CF-30), ghi MỘT dòng nhật ký đóng ngày loại Reopen kèm lý do bắt buộc và phát sự kiện EV-11. Dùng để sửa việc đóng ngày nhầm, KHÔNG dùng để sửa dữ liệu của ngày cũ hơn. Thời hạn mở lại mặc định là 0 giờ (D93): khách sạn chưa nhập CF-30 thì Mở lại ngày không dùng được và sai sót sửa bằng giao dịch điều chỉnh.

Chức năng này là chức năng của một key ở luồng 4 (tệp luồng `16_NEW_BusinessFlow.md` mục 2.4 và §3), tác nhân Quản lý (`QUAN_LY`, A-25):

| Key | Tên | Hành động nhật ký | Trạng thái (từ → sang) | Quyền ở tệp luồng |
|---|---|---|---|---|
| **K24** | Mở lại ngày | `ReopenDay` | `NG.Mo` → giữ (ngày hệ thống là dữ liệu: đổi GIÁ TRỊ ngày D + 1 về D, vẫn một trạng thái `NG.Mo`, A-26) | `NightAudit/ReopenDay` |

Màn xem trước điều kiện mở lại ngày (`M11-F03-VIEW`) là thao tác chỉ xem, không phải key. Đóng ngày (K23, F-11-02) và Sửa ngày hệ thống (K25, F-11-05) là hai lối khác đổi ngày.

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO và có vai trò Quản lý khách sạn (quyền theo `Controller/Action` ở SSO, A-09; luồng phẳng D12).
- Khách sạn đang mở (A-10) có dòng `TimeSystem` (chưa có thì chức năng khoá, BR-M11-007).
- Dòng `NightAuditLog` mới nhất của khách sạn (dòng có `Id` lớn nhất) là Close.
- Còn trong thời hạn mở lại: `Hotel.ReopenDayWithinHours` (CF-30) trống (không giới hạn) hoặc lớn hơn 0 và chưa quá hạn kể từ `CreatedDate` của dòng Close mới nhất; bằng 0 (mặc định) thì không mở lại được.
- Người dùng xem đúng ngày hệ thống hiện tại (`ExpectedDate`) và đúng dòng nhật ký mới nhất (`ExpectedLogId`).
- Các module đăng ký kiểm vào GATE-06: MOD-08 (F-08-09), MOD-06 (bảng đã có ở `sql-table/`, A-70), MOD-10 (F-10-07), MOD-12 (F-12-05), MOD-09 (F-09-02); GATE-06 không có kiểm "thiếu đăng ký" như NA-32, nên module chưa có thì cổng chỉ chạy kiểm sẵn và các kiểm đã đăng ký.
- Hàng đợi sự kiện (EV-11) do outbox của lõi cung cấp [chờ A-55].

## Luồng chính
**Xem trước điều kiện mở lại ngày** (M11-F03-VIEW)
1. Người dùng mở màn Mở lại ngày: giao diện đọc ngày hệ thống D', ngày được mở lại (`Date` của dòng Close mới nhất; trống khi dòng mới nhất không phải Close), hạn mở lại và `ExpectedLogId` (`Id` dòng mới nhất). Máy chủ chạy GATE-06 ở chế độ xem trước (không khoá, không ghi, không phát sự kiện) với `FromDate` là ngày hệ thống hiện tại: kiểm sẵn (dòng mới nhất là Close; còn trong thời hạn CF-30) cùng mọi kiểm đã đăng ký, song song, mỗi kiểm tối đa CF-12 giây, cả lần tối đa CF-31 giây.
2. Dòng mới nhất không phải Close, hoặc quá hạn, hoặc CF-30 bằng 0: nút Mở lại ngày khoá và hiện thông điệp tương ứng. Có vướng: bảng Vướng liệt kê tổng số vướng cùng tối đa 200 dòng chi tiết mỗi kiểm (phân trang), nút khoá, hiện "Không thể mở lại ngày [ngày D]: còn [N] vướng."
3. Người dùng xử lý vướng ở module liên quan (ví dụ huỷ hết giao dịch của ngày mới ở Folio, hoàn tác Check-in nhầm) rồi bấm Kiểm tra lại: chạy lại xem trước và làm mới `ExpectedDate`, `ExpectedLogId` và ô Hạn mở lại.

**Mở lại ngày — key K24 `ReopenDay` (`NG.Mo` → giữ)** (M11-F03-REOPEN_DAY)
1. Không còn vướng: nút Mở lại ngày mở. Bấm: hộp cảnh báo trách nhiệm mở với ô Lý do bắt buộc; giao diện sinh MỘT `RequestId` cho ý định này (giữ khi bấm lại hoặc tải lại màn). Bấm Hủy: đóng hộp, không đổi gì.
2. Bấm Xác nhận mở lại ngày khi ô Lý do trống: hiện "Vui lòng nhập lý do mở lại ngày.", không gửi lệnh. Lý do hợp lệ: lệnh mang `ExpectedDate`, `ExpectedLogId`, `RequestId`, `Note`.
3. Máy chủ kiểm đầu vào của lệnh (từ chối cả lệnh khi sai), mở TX-08: tra (`HotelId`, `RequestId`) ở `CommandRequest` TRƯỚC mọi so sánh; lấy khoá độc quyền dòng `TimeSystem` của khách sạn (chờ tối đa CF-31 giây); so `ExpectedDate` với `Date` hiện tại (khác thì `ERR-DAY`), rồi `ExpectedLogId` với `Id` dòng mới nhất (khác thì `ERR-STATE`).
4. Chạy GATE-06 theo LF-M11-01 dưới khoá: kiểm sẵn dòng mới nhất là Close và còn trong thời hạn mở lại (giờ máy chủ đọc sau khi đã lấy khoá), và kiểm của MOD-08, MOD-06, MOD-12, MOD-10, MOD-09 với ngữ cảnh gồm `FromDate` là ngày hệ thống hiện tại, loại thao tác (Mở lại ngày) và `LastCloseAt` (R-11-03-14). Có vướng: chặn cứng, nhả khoá, không ghi gì.
5. Không còn vướng, trong cùng TX-08: lùi `TimeSystem.Date` đúng một ngày; ghi một dòng `NightAuditLog` loại Reopen kèm lý do; ghi nhật ký của lõi (hành động `ReopenDay`, ngày trước và sau, lý do); ghi EV-11 vào hàng đợi sự kiện; lưu kết quả Thành công theo `RequestId`; commit; nhả khoá.
6. Sau commit: hiện "Đã mở lại ngày [ngày D]. Ngày hệ thống hiện tại là [ngày D]."; Nhật ký đóng ngày (F-11-04) có dòng mới; nút Mở lại ngày khoá vì dòng mới nhất là Reopen; MOD-10 và MOD-09 nhận EV-11 không đồng bộ.
7. TX-08 lỗi: rollback, không đổi gì, hiện "Mở lại ngày không thành công, chưa đổi gì. Thử lại hoặc báo quản lý." (không phát EV-23).

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-11-03-1 | Chức năng chỉ xử lý khách sạn đang mở; mọi lệnh và truy vấn mang `HotelId`; máy chủ đối chiếu `HotelId` của bản ghi với `HotelId` của lệnh và từ chối khi sai, kể cả gọi thẳng API. | BR-M11-001, A-10 |
| R-11-03-2 | Chức năng thuộc key K24 `ReopenDay`, tác nhân `QUAN_LY`, trạng thái `NG.Mo` → giữ; mỗi lần Mở lại ngày thành công ghi nhật ký với đúng hành động `ReopenDay`; quyền `NightAudit/ReopenDay`. | 16_NEW_BusinessFlow §3, A-25, A-26 |
| R-11-03-3 | Khách sạn chưa có dòng `TimeSystem`: hiện "Khách sạn chưa có ngày hệ thống" và khoá Mở lại ngày. `TimeSystem.Date` chỉ đổi qua ba lệnh (Đóng ngày, Mở lại ngày, Sửa ngày hệ thống); không có đường nào khác và không xoá dòng `TimeSystem`. | BR-M11-004, BR-M11-007 |
| R-11-03-4 | Chỉ mở lại ngày khi dòng `NightAuditLog` mới nhất của khách sạn (`Id` lớn nhất của `HotelId`) có `Action` 0 (Close); điều kiện viết theo danh sách cho phép (chỉ nhóm Đóng ngày), giá trị chưa khai nhóm bị từ chối an toàn. Khách sạn chưa có dòng nào, hoặc dòng mới nhất là Reopen hoặc SetDate: chặn "Chỉ mở lại được ngày vừa đóng gần nhất. Dòng nhật ký mới nhất của khách sạn không phải Đóng ngày." kèm mã vướng `DONG_CUOI_KHONG_PHAI_DONG_NGAY`; nhờ vậy cấm mở lại hai lần liên tiếp và sau Sửa ngày hệ thống không mở lại được ngày đã đóng trước đó. | BR-M11-033, CR-11, AC-M11-044, AC-M11-045 |
| R-11-03-5 | Chỉ mở lại đúng ngày vừa đóng gần nhất (`Date` của dòng Close mới nhất, bằng ngày hệ thống hiện tại trừ một ngày); mỗi lần lùi đúng một ngày; người dùng KHÔNG chọn ngày; ngày cũ hơn không mở được. Không có khoá kỳ kế toán tháng hay quý riêng. | BR-M11-034, BR-M11-009, AC-M11-046, AC-M11-010 |
| R-11-03-6 | Thời hạn mở lại (CF-30): H là `Hotel.ReopenDayWithinHours` đọc tại lúc kiểm (MOD-11 không lưu giá trị lúc đóng); H trống: không giới hạn thời gian, không có vướng thời hạn; H bằng 0: không cho mở lại, luôn chặn, không xét ranh giới; H lớn hơn 0 (số nguyên giờ, tối đa 8760): xét theo quy tắc dưới. H mặc định là 0 từ hợp đồng 0.4.46 (D93) nên Mở lại ngày mặc định không dùng được; khách sạn cần thì quản trị viên nhập số giờ lớn hơn 0 ở cấu hình khách sạn (F-02-01). | BR-M11-075, OQ-M11-031, OQ-M11-016 (đã đóng), D93, Hotel.sql |
| R-11-03-7 | Với H lớn hơn 0, T là `CreatedDate` của dòng Close mới nhất và now là giờ máy chủ UTC+7 đọc SAU khi đã lấy khoá độc quyền: còn hạn khi now không lớn hơn T cộng H giờ (đúng bằng hạn tính là còn hạn); now lớn hơn T cộng H giờ là quá hạn và chặn mã `QUA_THOI_HAN_MO_LAI` (mức Chặn, module MOD-11). Kiểm chạy ở xem trước và khi gửi lệnh, nên xem trước còn hạn mà lệnh đến sau hạn vẫn bị chặn, không ghi gì. Đóng ngày lần sau ghi dòng Close mới nên hạn tính lại từ dòng đó. | BR-M11-075, AC-M11-106, AC-M11-110, AC-M11-111, AC-M11-112 |
| R-11-03-8 | Thông điệp quá hạn (H lớn hơn 0): "Đã quá thời hạn mở lại ngày: ngày [ngày D] đóng lúc [giờ đóng], chỉ mở lại được trong [H] giờ, hạn là [giờ hạn]. Sai sót sau thời hạn này sửa bằng giao dịch điều chỉnh, không mở lại ngày." Thông điệp khi H bằng 0: "Khách sạn này không cho mở lại ngày. Sai sót sau khi đóng ngày sửa bằng giao dịch điều chỉnh. Quản trị viên khách sạn nhập Thời hạn mở lại ngày lớn hơn 0 giờ ở cấu hình khách sạn để dùng Mở lại ngày." Ô Hạn mở lại hiện thời điểm hết hạn, "Không giới hạn" khi H trống, "Không cho mở lại" khi H bằng 0, để trống khi dòng mới nhất không phải Close. | BR-M11-075, AC-M11-107, AC-M11-109, AC-M11-200 |
| R-11-03-9 | Mở lại ngày bắt buộc có lý do: `Note` sau khi bỏ khoảng trắng đầu và cuối phải còn từ 1 đến 500 ký tự; thiếu thì không thực hiện và hiện "Vui lòng nhập lý do mở lại ngày."; quá 500 ký tự thì khoá nút Xác nhận mở lại ngày. Ràng buộc `CK_NightAuditLog_Note` (dòng không phải Close phải có lý do không rỗng) là lưới an toàn ở CSDL. | BR-M11-035, AC-M11-047, NightAuditLog.sql |
| R-11-03-10 | Mở lại ngày PHẢI qua hộp cảnh báo trách nhiệm; chỉ khi người dùng xác nhận mới thực hiện. Nội dung: "Bạn sắp mở lại ngày [ngày D] đã đóng. Bạn phải chịu hoàn toàn trách nhiệm về dữ liệu phát sinh sau đó. Báo cáo đã chốt của ngày này có thể bị ảnh hưởng." Bấm Hủy thì không đổi gì. | BR-M11-036, AC-M11-048 |
| R-11-03-11 | Xem trước chạy GATE-06 khi mở màn và khi bấm Kiểm tra lại, với `FromDate` là ngày hệ thống hiện tại; chỉ đọc: không giữ khoá độc quyền, không ghi, không phát sự kiện; kết quả chỉ để tham khảo vì TX-08 kiểm lại từ đầu. Kiểm tra lại làm mới `ExpectedDate`, `ExpectedLogId` và ô Hạn mở lại theo trạng thái hiện tại để lệnh kế tiếp không nhận `ERR-DAY` hay `ERR-STATE` do dữ liệu cũ của màn hình. | BR-M11-038, BR-M11-044, AC-M11-190 |
| R-11-03-12 | Mọi kiểm của GATE-06 chỉ có mức Chặn; có vướng thì chặn cứng, không ghi gì, hiện tổng số vướng (kể cả vướng nằm ngoài các dòng chi tiết) cùng các dòng chi tiết (tối đa 200 mỗi kiểm, phân trang theo DC-14: mặc định 50, tối đa 100) và liên kết Xem đầy đủ khi tổng lớn hơn số dòng đã trả. Thông điệp "Không thể mở lại ngày [ngày D]: còn [N] vướng." với [ngày D] là `Date` của dòng Close mới nhất; khi dòng mới nhất không phải Close chỉ hiện thông điệp của R-11-03-4. | BR-M11-038, BR-M11-057, AC-M11-050 |
| R-11-03-13 | Mỗi kiểm viết dạng tập, chỉ đọc, chạy song song, tối đa CF-12 giây mỗi kiểm và CF-31 giây cả lần; kiểm trả lỗi là vướng Chặn `KIEM_TRA_LOI`, kiểm quá hạn là vướng Chặn `QUA_THOI_GIAN`, thông điệp "Không kiểm tra được điều kiện của [module]"; các kiểm còn lại vẫn chạy. | BR-M11-058, BR-M11-081, LF-M11-01 |
| R-11-03-14 | Ngữ cảnh MOD-11 truyền cho mọi kiểm của GATE-06 ở Mở lại ngày gồm ba giá trị: `FromDate` là ngày hệ thống hiện tại; loại thao tác (Mở lại ngày, để phân biệt với Sửa ngày hệ thống ở F-11-05); `LastCloseAt` là thời điểm (`CreatedDate`) của dòng Close mới nhất của khách sạn. Loại thao tác là đầu vào của MOD-10 (F-10-07 R-10-07-33 cho Mở lại ngày, R-10-07-34 cho Sửa ngày hệ thống rẽ nhánh theo loại); `LastCloseAt` là đầu vào của MOD-09 (F-09-02 R-09-02-38). Mỗi kiểm chỉ kiểm không có dữ liệu nghiệp vụ mang ngày từ `FromDate`, TRỪ hai kiểm so thời điểm thay vì ngày: kiểm của MOD-10 so `OpenedAt` của ca với `CutAt` của dòng `ShiftDayCut` mới nhất (F-10-07 R-10-07-33) và kiểm của MOD-09 so `SignedAt` của hoá đơn với `LastCloseAt` (R-11-03-19); dữ liệu của ngày trước `FromDate` KHÔNG làm chặn. MOD-13 không đăng ký kiểm vào GATE-06: khiếu nại ghi ở ngày mới không chặn Mở lại ngày và `Complaint.DateSystem` giữ ngày lúc ghi. | BR-M11-063, OQ-M11-026 (đã đóng), AC-M11-087, AC-M11-192; thêm loại thao tác và `LastCloseAt`, ngoại lệ MOD-10 / MOD-09 [AI đề xuất, Q-73] |
| R-11-03-15 | MOD-08 đăng ký kiểm: chưa có giao dịch HIỆU LỰC nào mang `DateSystem` từ `FromDate`; giao dịch ở trang 100 (đã huỷ, INV-25) không tính; phiếu thu công nợ chỉ tính phiếu thu gốc (`Kind` 0) chưa bị đảo, phiếu đảo (`Kind` 1) không bao giờ tính. Thông thường huỷ hết giao dịch của ngày mới ở Folio thì gỡ được vướng; thông điệp do MOD-08 đặt, nêu số giao dịch hiệu lực còn lại [N] cùng cách gỡ, MOD-11 hiện nguyên văn. Ngoại lệ: giao dịch điều chỉnh sau đóng ngày không huỷ được nên MOD-08 trả thông điệp riêng nêu Mở lại ngày không còn dùng được và sửa tiếp bằng điều chỉnh (F-08-09, R-08-09-64; điều chỉnh sau đóng ngày ở F-08-08, R-08-08-32). | BR-M11-039, D45, AC-M11-051, AC-M11-113, AC-M11-114, AC-M11-171, AC-M11-197 |
| R-11-03-16 | MOD-06 đăng ký kiểm: chưa có Check-in, Check-out, Huỷ hay NoShow nào ghi ngày từ `FromDate` (đọc `StatusDateSystem` của phòng-đơn). Hoàn tác Check-in, Check-out, Huỷ hoặc NoShow khôi phục `StatusDateSystem` nên không tính là đổi trạng thái ở ngày mới. Đổi phòng KHÔNG tính (không đổi `Status` hay số liệu tiền; Mở lại ngày giữ phòng mới của khách, `RoomMoveHistory.MovedDateSystem` không dùng cho GATE-06) (bảng của MOD-06 đã có ở `sql-table/`, A-70). | BR-M11-040, D91, AC-M11-052, AC-M11-086, AC-M11-168 |
| R-11-03-17 | MOD-12 đăng ký kiểm: chưa có biến động kho nào ở MỌI kho mang ngày từ `FromDate`, mã vướng `KHO_CO_BIEN_DONG_NGAY_MOI`; không tính cặp dòng kho tự sinh của một giao dịch bán đã huỷ (hai dòng cùng dòng chi tiết gốc, Export gốc và Import đối ứng, CẢ HAI cùng mang ngày từ `FromDate`); dòng Import đứng riêng mà dòng gốc mang ngày trước `FromDate` vẫn tính; Nhập kho, Chuyển kho và kiểm kê của ngày mới vẫn tính (F-12-05). | BR-M11-041, AC-M11-053, AC-M11-204, AC-M11-205 |
| R-11-03-18 | MOD-10 đăng ký kiểm (F-10-07, R-10-07-33): chưa có ca nào có `OpenedAt` sau `CutAt` của dòng mốc `ShiftDayCut` mới nhất (mốc do EV-10 mang về, tức thời điểm dòng Close mới nhất theo MOD-10), mã vướng `CA_SAU_DONG_NGAY`; ca của bất kỳ người dùng nào mở từ trước thời điểm đó KHÔNG tính dù đóng sau. Còn vướng mức Chặn `CA_CHUA_NHAN_SU_KIEN` (thông điệp do MOD-10 viết) trong ba trường hợp: (1) MOD-10 chưa nhận xong EV-10 của lần Đóng ngày gần nhất: người dùng thử lại sau ít phút, vướng tự hết khi EV-10 được giao; (2) dòng mốc đóng ngày gần nhất của MOD-10 là Reopen (ngày gần nhất đã được mở lại): vướng hết khi có một Đóng ngày mới; (3) khách sạn có dòng Close TỪ TRƯỚC khi có bảng `ShiftDayCut` (MOD-10 chưa có dòng mốc nào): vướng KHÔNG tự hết khi chờ, chặn cho tới lần Đóng ngày kế tiếp ghi dòng mốc, trừ khi `ShiftDayCut` được nạp từ `NightAuditLog` trước khi bật MOD-10 (F-10-07 R-10-07-33, OQ-M10-043). | BR-M11-042, AC-M11-054, AC-M11-060, AC-M11-191; trường hợp (3) theo F-10-07 R-10-07-33 [AI đề xuất, Q-73] |
| R-11-03-19 | MOD-09 đăng ký kiểm: chưa có hoá đơn điện tử ở trạng thái Signed hoặc Issued được ký sau thời điểm của dòng Close mới nhất; hoá đơn nháp KHÔNG chặn (F-09-02, R-09-02-38); thời điểm so là `LastCloseAt` mà MOD-11 truyền (R-11-03-14). | BR-M11-043, AC-M11-055 |
| R-11-03-20 | Mở lại ngày PHẢI lấy khoá độc quyền dòng `TimeSystem` của khách sạn trước khi kiểm GATE-06; chờ mọi giao dịch đang giữ khoá chia sẻ (TX-01 đến TX-07, TX-13, TX-14, TX-15, TX-19, TX-21, TX-28 và mỗi dòng của lô TX-16) xong; giao dịch đến sau chờ ngày mới hoặc nhận `ERR-DAY` nếu mang ngày cũ. Chờ khoá độc quyền quá CF-31 giây thì `ERR-BUSY` "Hệ thống đang bận, thử lại sau ít phút", rút khỏi hàng đợi, không ghi gì, không phát EV-23; giao dịch ghi khác chờ quá CF-31 cộng 5 giây nhận `ERR-BUSY`. | BR-M11-037, BR-M11-101, BR-M11-016, AC-M11-049 |
| R-11-03-21 | Lệnh Mở lại ngày mang `ExpectedDate` (ngày hệ thống người dùng thấy), `ExpectedLogId` (`Id` dòng mới nhất người dùng thấy), `RequestId` và `Note`. Trong TX-08, sau khi tra `RequestId` và lấy khoá: `Date` hiện tại khác `ExpectedDate` thì `ERR-DAY` "Ngày hệ thống đã đổi từ [ngày cũ] sang [ngày mới]. Tải lại màn hình rồi làm lại."; dòng mới nhất có `Id` khác `ExpectedLogId` thì `ERR-STATE` "Dữ liệu đã đổi so với lúc bạn mở màn hình. Tải lại màn hình rồi làm lại."; cả hai không ghi gì và nhả khoá. | BR-M11-044, AC-M11-056, AC-M11-057 |
| R-11-03-22 | `RequestId` do giao diện sinh khi mở hộp cảnh báo, giữ khi bấm lại hoặc tải lại để làm tiếp cùng ý định, sinh mới sau `ERR-STATE` hoặc khi mở lại hộp. Thứ tự kiểm: tra (`HotelId`, `RequestId`) ở `CommandRequest` TRƯỚC mọi so sánh `Expected` và trước khi lấy khoá độc quyền; đã có kết quả đã lưu thì trả đúng kết quả đó (`ERR-DUP` cho lệnh đã Thành công, không lùi thêm một ngày). Chỉ kết quả Thành công và `ERR-STATE` được lưu theo `RequestId`; `ERR-DAY`, `ERR-BUSY` và từ chối khác không lưu. | BR-M11-048, DC-08, CommandRequest.sql, AC-M11-061 |
| R-11-03-23 | Kiểm đầu vào của lệnh ở máy chủ (từ chối cả lệnh, không ghi gì, không phát sự kiện): `ExpectedDate` thiếu hoặc không phải ngày hợp lệ trả `ERR-INPUT` "Thiếu ngày hệ thống mong đợi hoặc ngày không hợp lệ" (trước khi lấy khoá, không lưu theo `RequestId`); `RequestId` thiếu "Mã lệnh không hợp lệ"; `ExpectedLogId` thiếu hoặc không phải số nguyên "Mã dòng nhật ký không hợp lệ"; `Note` trống hoặc chỉ khoảng trắng "Vui lòng nhập lý do mở lại ngày."; `Note` quá 500 ký tự sau khi bỏ khoảng trắng "Ghi chú tối đa 500 ký tự." | BR-M11-106, AC-M11-193 |
| R-11-03-24 | Khi không còn vướng, trong CÙNG một giao dịch TX-08: lùi `TimeSystem.Date` đúng một ngày; ghi một dòng `NightAuditLog` (`Action` 1 Reopen, `Date` là ngày được mở lại tức ngày hệ thống sau khi lùi, bằng `Date` của dòng Close bị mở lại, `UserId` là người bấm Xác nhận, `CreatedDate` giờ UTC+7 lúc ghi, `Note` là lý do; `PreviousDate` và tám cột kết quả kiểm, niêm phong để trống); ghi EV-11; ghi nhật ký của lõi. | BR-M11-045, OQ-M11-002, NightAuditLog.sql, AC-M11-043, AC-M11-058 |
| R-11-03-25 | EV-11 ghi vào hàng đợi sự kiện trong CÙNG TX-08, mang mã `NightAuditLog` (`Id`) của dòng Reopen vừa ghi (cũng là mã đối tượng của phong bì) và ngày được mở lại; bên nhận không đồng bộ là MOD-10 và MOD-09. Phát qua outbox của lõi [chờ A-55]. | BR-M11-045, EV-11, A-55 |
| R-11-03-26 | Mở lại ngày KHÔNG sửa hoặc xoá dòng `NightAuditAvailability` của dòng Close đã được mở lại và không đổi các cột kết quả kiểm, niêm phong của dòng Close đó; dòng Reopen không có dòng `NightAuditAvailability`; lần Đóng ngày sau ghi dòng Close mới cùng các dòng `NightAuditAvailability` mới, tính lại lúc đó. | BR-M11-064, BR-M11-085, AC-M11-088, AC-M11-132 |
| R-11-03-27 | Mở lại ngày KHÔNG hoàn tác việc MOD-05 đặt Dirty cho phòng đang ở khi nhận EV-10 (CF-27 bật; MOD-05 không nhận EV-11), và không hoàn tác Đổi phòng; nhân viên buồng phòng cập nhật lại bằng tay. | BR-M11-045, BR-M11-040, OQ-M11-028 (đã đóng), AC-M11-198 |
| R-11-03-28 | Lỗi ở bất kỳ bước ghi nào của TX-08: không đổi `TimeSystem`, không ghi `NightAuditLog`, không giữ EV-11; EV-23 KHÔNG phát cho Mở lại ngày (chỉ dành cho Đóng ngày lỗi); người dùng thấy "Mở lại ngày không thành công, chưa đổi gì. Thử lại hoặc báo quản lý." | BR-M11-046, AC-M11-059 |
| R-11-03-29 | Chuỗi Đóng ngày, Mở lại ngày, Đóng ngày lặp nhiều lần không gây lỗi trạng thái: mỗi lần ghi thêm một dòng `NightAuditLog` mới, không sửa hoặc dùng lại dòng cũ; Mở lại ngày chỉ làm lại được sau một Đóng ngày thành công. `NightAuditLog` chỉ ghi thêm, không sửa, không xoá. | BR-M11-047, BR-M11-005, INV-01, AC-M11-060 |
| R-11-03-30 | Sau Mở lại ngày, giao dịch có `DateSystem` là ngày được mở lại huỷ được trở lại (ngày giao dịch bằng ngày hệ thống); dòng nhật ký mới nhất là Reopen nên nút Mở lại ngày khoá cho tới khi có một Đóng ngày thành công. | BR-M11-033, GATE-07, 04_F03 Hậu điều kiện |
| R-11-03-31 | Mở lại ngày là hành động nhạy cảm có mã truy vết `M11-F03-REOPEN_DAY` (khai `default: deny`, CR-13) cùng mã xem `M11-F03-VIEW`; bắt buộc lý do; nhật ký của lõi ghi trong cùng TX-08 với `HotelId`, người thực hiện, lý do, ngày hệ thống trước và sau (đổi giá trị ghi vào `adm.Log`, MỘT dòng mỗi trường đổi, `TimeSystem.Date`: cũ → mới; không có bảng `AuditLog`). Mã SRS chỉ là cột truy vết, tên quyền là `Controller/Action` ở SSO. | BR-M11-049, BR-M11-008, A-09, A-67, CR-04, CR-13 |
| R-11-03-32 | Nút Mở lại ngày khoá khi dòng mới nhất không phải Close, khi quá hạn hoặc CF-30 bằng 0, khi bảng Vướng còn vướng, khi khách sạn chưa có `TimeSystem`, hoặc khi đang xử lý; nút Xác nhận mở lại ngày khoá khi ô Lý do trống hoặc khi đang xử lý. | 04_F03 Hành động và nút, BR-M11-035 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý (mã `ERR-*` và mã vướng theo hợp đồng và SRS; tên có [AI đề xuất] do AI đặt). Thông điệp theo SRS.

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Khách sạn chưa có dòng `TimeSystem` | NO_SYSTEM_DATE [AI đề xuất; đổi từ NO_TIME_SYSTEM theo C1, Q-73] | "Khách sạn chưa có ngày hệ thống"; khoá Mở lại ngày; lệnh gọi thẳng bị từ chối |
| Dòng nhật ký mới nhất không phải Close, hoặc khách sạn chưa có dòng nào | DONG_CUOI_KHONG_PHAI_DONG_NGAY | Vướng Chặn "Chỉ mở lại được ngày vừa đóng gần nhất. Dòng nhật ký mới nhất của khách sạn không phải Đóng ngày."; lệnh gọi thẳng bị từ chối |
| Quá thời hạn mở lại, hoặc CF-30 bằng 0 | QUA_THOI_HAN_MO_LAI | Vướng Chặn với thông điệp ở R-11-03-8; không ghi gì; không EV-11, không EV-23 |
| Còn vướng của module đăng ký kiểm | GATE_BLOCKED [AI đề xuất] | "Không thể mở lại ngày [ngày D]: còn [N] vướng."; liệt kê vướng; không ghi gì |
| Một kiểm trả lỗi | KIEM_TRA_LOI | Vướng Chặn "Không kiểm tra được điều kiện của [module]" |
| Một kiểm quá CF-12 hoặc chưa trả lời khi hết CF-31 | QUA_THOI_GIAN | Vướng Chặn, thông điệp như trên |
| Giao dịch hiệu lực của ngày mới | (mã vướng do MOD-08 đặt) | Vướng Chặn nêu số giao dịch và cách gỡ; MOD-11 hiện nguyên văn |
| Check-in, Check-out, Huỷ, NoShow ghi ngày mới | (mã vướng do MOD-06 đặt) | Vướng Chặn; hoàn tác thao tác đó thì hết vướng |
| Biến động kho của ngày mới | KHO_CO_BIEN_DONG_NGAY_MOI | Vướng Chặn |
| Ca mở sau Close, hoặc MOD-10 chưa có dòng mốc phù hợp (chưa nhận EV-10, mốc mới nhất là Reopen, hoặc Close từ trước khi có `ShiftDayCut`) | CA_SAU_DONG_NGAY, CA_CHUA_NHAN_SU_KIEN (mã do MOD-10 đặt, F-10-07 R-10-07-33) | Vướng Chặn; thử lại sau ít phút khi chưa nhận EV-10; mốc là Reopen thì chờ Đóng ngày mới; Close từ trước `ShiftDayCut` thì chặn tới lần Đóng ngày kế tiếp (R-11-03-18) |
| Hoá đơn Signed hoặc Issued ký sau Close | (mã vướng do MOD-09 đặt) | Vướng Chặn; hoá đơn nháp không chặn |
| `ExpectedDate` thiếu hoặc không phải ngày hợp lệ | ERR-INPUT | "Thiếu ngày hệ thống mong đợi hoặc ngày không hợp lệ"; từ chối cả lệnh; không lưu theo `RequestId` |
| `RequestId` thiếu | REQUEST_ID_INVALID [AI đề xuất] | "Mã lệnh không hợp lệ"; từ chối cả lệnh |
| `ExpectedLogId` thiếu hoặc không phải số nguyên | EXPECTED_LOG_INVALID [AI đề xuất] | "Mã dòng nhật ký không hợp lệ"; từ chối cả lệnh |
| `Note` trống hoặc chỉ khoảng trắng | REASON_REQUIRED [AI đề xuất] | "Vui lòng nhập lý do mở lại ngày."; không gửi lệnh (giao diện), từ chối (gọi thẳng) |
| `Note` quá 500 ký tự | NOTE_TOO_LONG [AI đề xuất] | "Ghi chú tối đa 500 ký tự."; từ chối cả lệnh |
| Ngày hệ thống đã đổi giữa lúc mở màn và lúc xác nhận | ERR-DAY | "Ngày hệ thống đã đổi từ [ngày cũ] sang [ngày mới]. Tải lại màn hình rồi làm lại."; không ghi gì; không lưu theo `RequestId` |
| Dòng nhật ký mới nhất đã đổi so với lúc mở màn | ERR-STATE | "Dữ liệu đã đổi so với lúc bạn mở màn hình. Tải lại màn hình rồi làm lại."; không ghi gì; lưu theo `RequestId`; giao diện sinh `RequestId` mới |
| Gửi lại cùng `RequestId` đã Thành công | ERR-DUP | Trả đúng kết quả của lần đầu; ngày chỉ lùi một ngày; không `ERR-DAY` hay `ERR-STATE` oan |
| Chờ khoá độc quyền `TimeSystem` quá CF-31 giây | ERR-BUSY | "Hệ thống đang bận, thử lại sau ít phút"; rút khỏi hàng đợi; không ghi gì; không EV-23; không lưu theo `RequestId` |
| Lỗi ghi ở bước ghi của TX-08, kể cả lõi từ chối ghi nhật ký | WRITE_FAILED [AI đề xuất] | Rollback toàn bộ; "Mở lại ngày không thành công, chưa đổi gì. Thử lại hoặc báo quản lý."; không EV-23 |
| `HotelId` của lệnh lệch bản ghi | HOTEL_MISMATCH [AI đề xuất] | Từ chối ở máy chủ, không ghi |
| Người dùng không có quyền `NightAudit/ReopenDay` | FORBIDDEN [AI đề xuất] | Không dùng được nút Mở lại ngày; gọi thẳng API bị từ chối |

## Phạm vi dữ liệu & quyền
- Quản lý khách sạn chỉ xem và mở lại ngày của khách sạn đang mở; không thấy dữ liệu của khách sạn khác (A-10).
- Quyền theo `Controller/Action` ở SSO (A-09), tên ở tệp luồng §3: K24 `NightAudit/ReopenDay`. Màn xem trước là thao tác chỉ xem, không phải key (tên `NightAudit/PreviewReopen` [AI đề xuất]). Mã truy vết SRS (không dùng làm tên quyền): M11-F03-VIEW, M11-F03-REOPEN_DAY. Quyền mở màn đích của dòng vướng do module đích quyết định.
- Giai đoạn 1 luồng phẳng: vai trò quản trị có mọi quyền (D12). Thời hạn mở lại (CF-30) đặt ở cấu hình khách sạn (F-02-01) bởi Quản trị viên, không đặt ở chức năng này.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `TimeSystem` | SELECT | `HotelId`, `Date` (lấy khoá độc quyền hàng của khách sạn trong TX-08; xem trước chỉ đọc, không khoá) |
| `TimeSystem` | UPDATE | `Date` (lùi đúng một ngày) |
| `NightAuditLog` | SELECT | `Id`, `HotelId`, `Date`, `Action`, `CreatedDate` (dòng mới nhất của khách sạn và dòng Close mới nhất, để xác định ngày được mở lại, hạn mở lại, `ExpectedLogId`) |
| `NightAuditLog` | INSERT | `HotelId`, `Date` (ngày được mở lại), `Action` (1), `UserId`, `CreatedDate`, `Note` (lý do); `PreviousDate` và tám cột kết quả kiểm, niêm phong để trống; không UPDATE, không DELETE |
| `Hotel` | SELECT | `Code`, `Name`, `ReopenDayWithinHours` (CF-30), `GateCheckTimeoutSeconds` (CF-12), `GateRunTimeoutSeconds` (CF-31) |
| `CommandRequest` | SELECT / INSERT | `HotelId`, `RequestId`, `ResultCode` (`OK` hoặc `ERR-STATE`), `ReasonCode`, `ResultJson`, `CreatedDate` — tra trước mọi so sánh, lưu kết quả Thành công và `ERR-STATE` |
| `adm.Log` (lõi) | INSERT | nhật ký thao tác và nhật ký đổi giá trị từng trường (A-67), cùng TX-08 |

`NightAuditAvailability` KHÔNG đổi (Mở lại ngày không thêm, sửa hay xoá dòng nào, BR-M11-064) nên không khai ở `tables:`. Bảng của các module khác đã có ở `sql-table/` (A-70, A-72, A-74) nhưng không khai thêm vì MOD-11 không đọc trực tiếp (chỉ chạy kiểm do module sở hữu dữ liệu đăng ký): giao dịch, phiếu thu công nợ (MOD-08, F-08-09); phòng-đơn và `StatusDateSystem`, `RoomMoveHistory` (MOD-06); biến động kho ở mọi kho (MOD-12, F-12-05); ca làm việc và dòng mốc đóng ngày của MOD-10 (bảng `Shift*`, `ShiftDayCut`; F-10-07 R-10-07-33); hoá đơn điện tử (MOD-09, F-09-02). Sự kiện EV-11 phát qua outbox của lõi [chờ A-55]; chưa có bảng `EventOutbox` ở PMS.

## Giao diện
[dev duyệt 2026-11-21] (Q-61, theo mặc định: chấp nhận các điểm đề xuất và điểm chung ở decisions.md; A-81) Căn cứ: loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`analytics-dashboard`, `confirm`, `form-dialog` trong `fe-ui-catalog.yaml`; `ux/kinds/analytics-dashboard.md`, `confirm.md`, `ux-global.md`); ô, cột, nút và thông điệp lấy từ bảng "Hành động và nút", "Trường dữ liệu" và "Luồng" của SRS (`04_F03_mo-lai-ngay`). **SRS chỉ mô tả bằng chữ, không có mockup** (giao diện cũ không có màn Mở lại ngày; SRS ghi mọi nút là đề xuất của SRS mới), nên bố cục chi tiết là thiết kế mới của AI (D10). Khung FE chưa có kiểu "màn kiểm điều kiện trước khi thực hiện": M1 mượn khuôn `analytics-dashboard` (dải trạng thái, bảng chỉ xem có phân trang), chưa kiểm template nào khớp hoàn toàn (D4); M2 dùng hộp `confirmWithNote` của lõi, có giới hạn đã đọc ở `confirm.md` (nhãn ô và nút phụ viết cứng).

**Màn và luồng.** M1 Màn Mở lại ngày (trang, `analytics-dashboard` mượn khuôn, tự chạy xem trước khi mở) → bấm **Mở lại ngày** (chỉ khi đủ điều kiện) → M2 Hộp cảnh báo trách nhiệm (`confirmWithNote`, `dialog-md`) → Xác nhận thành công thì đóng hộp, toast, M1 tải lại (nút khoá vì dòng mới nhất là Reopen); thất bại thì M3. Lối phụ: liên kết Xem đầy đủ của từng kiểm, liên kết mở chỗ sửa của module đăng ký kiểm, liên kết sang Nhật ký đóng ngày (F-11-04) và sang cấu hình khách sạn (F-02-01) khi CF-30 bằng 0 (theo quyền). Không có màn xem riêng: M1 đã là màn xem (D11).

**M1 — Màn Mở lại ngày.** Đầu trang: tiêu đề "Mở lại ngày" kèm tên khách sạn; hai nút bên phải: `Kiểm tra lại` (viền, luôn hiện) và `Mở lại ngày` (chính; khoá theo R-11-03-32, nút khoá có chú thích nêu đúng lý do). Hàng thông tin chỉ đọc (`ct-info`): Ngày hệ thống [D'] · Ngày được mở lại [D] (trống khi dòng mới nhất không phải Close) · Hạn mở lại ("dd/MM/yyyy HH:mm" kèm pill "Còn hạn" xanh hoặc "Quá hạn" đỏ; "Không giới hạn"; "Không cho mở lại" kèm chữ phụ "Quản trị viên nhập Thời hạn mở lại ngày lớn hơn 0 giờ ở cấu hình khách sạn"; trống khi dòng mới nhất không phải Close) · Tổng số vướng. Dải trạng thái `g-status-band`: đỏ khi bị chặn (thông điệp của R-11-03-4, R-11-03-8 hoặc "Không thể mở lại ngày [D]: còn [N] vướng."), xanh khi đủ điều kiện ("Có thể mở lại ngày [D]. Ngày hệ thống sẽ lùi về [D].").
Thẻ **Vướng** (`readonly-table` tương tác, `paging: true`, 50 dòng mỗi trang, chọn 50 hoặc 100): Mã vướng · Thông điệp (xuống dòng) · Module · Nhóm · Số vướng · cột tác vụ nút icon `Xem đầy đủ` (chỉ khi tổng của kiểm lớn hơn số dòng chi tiết; kèm "Hiện [200] trong [N] vướng") và `Mở chỗ sửa` (nếu module trả lối sửa). Sắp theo module rồi mã vướng [AI đề xuất]. Không có hàng lọc (SRS không có).
Trạng thái: lần đầu `g-skeleton` kèm "Đang kiểm tra điều kiện mở lại ngày…"; tải lại giữ dữ liệu cũ + vạch tiến trình; lỗi tải `g-error-state` + `Thử lại`; không vướng: thẻ Vướng hiện "Không có vướng"; dòng mới nhất không phải Close hoặc quá hạn hoặc CF-30 bằng 0: ẩn thẻ Vướng (chỉ còn dải đỏ và thông điệp); khách sạn chưa có `TimeSystem`: `g-note` "Khách sạn chưa có ngày hệ thống", khoá cả hai nút.

**M2 — Hộp cảnh báo trách nhiệm (`confirmWithNote`, `dialog-md`).** Tiêu đề "Mở lại ngày [D]?". Thân theo thứ tự hậu quả, đối tượng, ô nhập: (1) `g-note` tông cảnh báo, chữ của SRS: "Bạn sắp mở lại ngày [D] đã đóng. Bạn phải chịu hoàn toàn trách nhiệm về dữ liệu phát sinh sau đó. Báo cáo đã chốt của ngày này có thể bị ảnh hưởng."; (2) `facts` (`ct-info` kiểu bảng): Khách sạn · Ngày hệ thống hiện tại → sau khi mở lại · Ngày được mở lại · Đóng lúc · Hạn mở lại; (3) ô nhiều dòng **Lý do** (bắt buộc, tối đa 500 ký tự sau khi bỏ khoảng trắng, đếm ký tự; trống hiện "Vui lòng nhập lý do mở lại ngày."); chân hộp: `Hủy` và `Xác nhận mở lại ngày` (nút chính, màu `primary`; khoá khi lý do trống hoặc đang xử lý). Lệnh chạy NGAY TRONG hộp: nút quay vòng, `Hủy` khoá; thất bại giữ hộp và lý do đã gõ.

**M3 — Kết quả lỗi.** `ERR-DAY` và `ERR-STATE`: toast lỗi với thông điệp ở R-11-03-21, đóng hộp, M1 tải lại và làm mới `ExpectedDate`, `ExpectedLogId`. Vướng mới phát sinh trong TX-08 (GATE-06 chặn) hoặc `QUA_THOI_HAN_MO_LAI` lúc gửi: đóng hộp, M1 chạy lại xem trước và hiện thông điệp. `ERR-BUSY`: giữ hộp, `g-note` "Hệ thống đang bận, thử lại sau ít phút", giữ `RequestId` và lý do. Lỗi ghi: `g-note` "Mở lại ngày không thành công, chưa đổi gì. Thử lại hoặc báo quản lý." giữ hộp. Thành công: đóng hộp, toast "Đã mở lại ngày [D]. Ngày hệ thống hiện tại là [D].", M1 tải lại.

**Hình phác (M1 / M2).**
```
 M1  Mở lại ngày · KS Demo                                         [Kiểm tra lại] [Mở lại ngày]
 Ngày hệ thống 15/11/2026 · Ngày được mở lại 14/11/2026 · Hạn mở lại 15/11/2026 23:30 (Còn hạn) · Tổng 2 vướng
 [ĐỎ] Không thể mở lại ngày 14/11/2026: còn 2 vướng.
 Vướng                                                                                (50 dòng / trang)
  Mã vướng                   Thông điệp                              Module  Nhóm  Số vướng
  [mã do MOD-08 đặt]         Còn 1 giao dịch chưa huỷ của ngày …     MOD-08  Folio  1   [Xem đầy đủ]
 M2 (md)  Mở lại ngày 14/11/2026?
  (!) Bạn sắp mở lại ngày 14/11/2026 đã đóng. Bạn phải chịu hoàn toàn trách nhiệm về dữ liệu phát sinh sau đó. …
  Khách sạn KS Demo | Ngày hệ thống 15/11/2026 → 14/11/2026 | Đóng lúc 14/11/2026 23:30 | Hạn 15/11/2026 23:30
  Lý do*  [ ............................................ ]  0/500
                                                   [Hủy] [Xác nhận mở lại ngày]
```

**Điểm cần dev quyết**
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-11-03-1 | M1 là TRANG mượn khuôn `analytics-dashboard` (dải `g-status-band`, `readonly-table` có `paging: true`); chưa kiểm template khung khớp hoàn toàn, và catalog ghi blockKind `status-band` "chỉ ở ops-config-page" nên khai spec cần kiểm gate | `detail-dialog` hiển thị trong hộp mở từ Nhật ký đóng ngày: gọn nhưng lệch SRS ("màn hình Mở lại ngày") và bảng Vướng phân trang trong hộp chưa kiểm; `list` với `g-table-template` cho bảng Vướng: có sẵn phân trang, lệch khuôn một màn một việc |
| UI-11-03-2 | Hộp cảnh báo dùng `confirmWithNote` của lõi (ghi chú tối đa 500 khớp SRS, chạy lệnh trong hộp, giữ lý do khi lỗi); nhãn ô là "Ghi chú (bắt buộc)" viết cứng thay cho "Lý do" của SRS, nút phụ "Hủy" khớp SRS | Hộp tự dựng (`fe-patterns` §B18) với nhãn "Lý do" đúng SRS: tốn công hơn, mất sự đồng nhất với các hộp lý do khác |
| UI-11-03-3 | Nút `Mở lại ngày` luôn hiện, khoá kèm chú thích nêu lý do (đúng SRS "khoá"); lý do đã có ở dải trạng thái | Ẩn nút khi dòng mới nhất không phải Close hoặc CF-30 bằng 0: giao diện gọn nhưng người dùng không biết chức năng có tồn tại hay phải bật |
| UI-11-03-4 | Khi CF-30 bằng 0, ô Hạn mở lại hiện "Không cho mở lại" kèm chữ phụ chỉ cách bật và liên kết sang cấu hình khách sạn (F-02-01) nếu người dùng có quyền | Chỉ hiện thông điệp, không liên kết: Quản lý (khác Quản trị viên) thường không có quyền cấu hình, tránh nút dẫn tới màn bị từ chối |
| UI-11-03-5 | Sau Mở lại ngày thành công ở lại M1 (nút khoá, dải đỏ nêu "dòng nhật ký mới nhất không phải Đóng ngày") và có liên kết "Xem nhật ký đóng ngày" | Tự chuyển sang Nhật ký đóng ngày (F-11-04) để thấy dòng Reopen vừa ghi: tiện kiểm nhưng mất ngữ cảnh khi cần đóng lại |
| UI-11-03-6 | Nút chính `Xác nhận mở lại ngày` màu `primary` (hộp lõi chỉ nhận `primary` hoặc `danger`); cảnh báo trách nhiệm nằm ở `g-note` tông cảnh báo | Màu `danger` vì hậu quả lớn: nhấn mạnh hơn, nhưng Mở lại ngày không xoá dữ liệu còn `confirm.md` dành `danger` cho thao tác phá huỷ |
| UI-11-03-7 | Bảng Vướng 5 cột như SRS (Mã vướng, Thông điệp, Module, Nhóm, Số vướng) cộng cột tác vụ; không lọc, không cột người thực hiện (GATE-06 không có `ActorUser` ở SRS) | Thêm lọc Module và cột Người thực hiện như màn Đóng ngày: ngoài SRS, MOD-08 và MOD-06 chưa cam kết trả người thực hiện cho GATE-06 |
| UI-11-03-8 | Không có Xuất / Nhập Excel và không có nút Lịch sử (điểm chung C3); nhật ký thao tác xem ở F-11-04 | Thêm `Xuất Excel` bảng Vướng: ngoài SRS, cần endpoint `Export` |

## Còn mở
- Giao diện: dev đã duyệt theo mặc định ngày 2026-11-21 (A-81).
- OQ-M11-002 (SRS) — `Date` của dòng Reopen là ngày được mở lại (ngày hệ thống sau khi lùi, bằng `Date` của dòng Close bị mở lại), khớp EV-11 (R-11-03-24); phương án khác của SRS là ngày hệ thống ngay trước khi lùi. Đang theo mặc định của SRS và `NightAuditLog.sql` (chỉ CHECK giờ 00:00:00, không chặn phương án nào).
- OQ-M11-031 (SRS) — CF-30 mặc định 0 giờ (D93): Mở lại ngày mặc định không dùng được, màn báo "Không cho mở lại" và nêu cách bật; dev giữ mặc định 0 hay đặt số giờ khác khi tạo khách sạn (F-02-01, `Hotel.ReopenDayWithinHours` DEFAULT 0 đã có ở `sql-table/Hotel.sql`). Mọi điều kiện nghiệm thu dùng Mở lại ngày của SRS đặt rõ CF-30 lớn hơn 0.
- Ngoài `open:` nhưng ghi để theo dõi, không đổi quy tắc của chức năng này: OQ-M11-006 (cột người thực hiện của `NightAuditLog` là `UserId`, lệch A-59, A-81 điểm 15); OQ-M11-030 (hợp đồng chưa nêu độ dài `RequestId`, `CommandRequest.RequestId` hiện `varchar(64)`); OQ-M11-027 (dòng "Core" ở `06_tich-hop` ghi nhật ký của lõi trong cùng TX-08 cho cả Đóng ngày và Mở lại ngày, chờ lõi xác nhận cách cam kết, CO-7; nếu lõi từ chối ghi thì Mở lại ngày rollback và KHÔNG phát EV-23).
- SRS nêu thông điệp "Khách sạn này không cho mở lại ngày…" ở BR-M11-075 và AC-M11-200 gồm câu thứ ba "Quản trị viên khách sạn nhập Thời hạn mở lại ngày lớn hơn 0 giờ…", còn AC-M11-109 chỉ hai câu đầu: đang theo bản đầy đủ (R-11-03-8).
- SRS gán Mở lại ngày cho Quản lý (GM) (D34); luồng phẳng giai đoạn 1 cho vai trò quản trị có mọi quyền nên Quản trị viên vẫn dùng được.
- Kiểm của MOD-10 cho GATE-06 đã có ở F-10-07 (R-10-07-24…34; riêng GATE-06: R-10-07-33 cho Mở lại ngày, R-10-07-34 cho Sửa ngày hệ thống); kiểm của MOD-08, MOD-12, MOD-09 ở F-08-09, F-12-05, F-09-02. Module nào chưa đăng ký thì cổng chỉ chạy kiểm sẵn và các kiểm đã đăng ký (Tiền điều kiện).
- Đã sửa theo soát chéo: (a) ngữ cảnh GATE-06 nay gồm `FromDate`, loại thao tác và `LastCloseAt` (R-11-03-14) kèm ngoại lệ "chỉ xét ngày từ `FromDate`" cho kiểm của MOD-10 và MOD-09; (b) R-11-03-18 thêm trường hợp khách sạn có dòng Close từ trước `ShiftDayCut` (vướng không tự hết); (c) mã lỗi chưa có ngày hệ thống là `NO_SYSTEM_DATE` (C1). Tên `LastCloseAt` và việc truyền loại thao tác là [AI đề xuất]; hợp đồng MOD-11 / MOD-10 chưa nêu tên tham số.
