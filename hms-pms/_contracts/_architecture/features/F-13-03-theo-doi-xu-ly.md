---
id: F-13-03
name: Theo dõi xử lý
module: ComplaintCompensation
module_no: 13
actor: LE_TAN — Lễ tân
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §2.7 §3 K52 K53 K54, doc/modules/MOD-13_khieu-nai-den-bu/04_F03_theo-doi-xu-ly.md, doc/modules/MOD-13_khieu-nai-den-bu/01_quy-tac-chung.md, doc/modules/MOD-13_khieu-nai-den-bu/05_du-lieu.md, doc/modules/MOD-13_khieu-nai-den-bu/06_tich-hop.md, doc/modules/MOD-13_khieu-nai-den-bu/07_nghiem-thu_F03.md, A-09, A-10, A-18, A-37, A-38, A-39, A-57, A-59, A-62, A-67, Q-30, Q-62, Q-66, DC-08, SM-08, XF-16, XF-22, EV-24, GAP-20, GAP-23, GAP-42, D32, D43, D89, D91, OQ-M13-009, OQ-M13-025]
tables:
  - sql-table/Complaint.sql | doc-ghi
  - sql-table/ComplaintCategory.sql | chi-doc
  - sql-table/Reservation.sql | chi-doc
  - sql-table/ReservationRoom.sql | chi-doc
  - sql-table/Room.sql | chi-doc
  - sql-table/Transaction.sql | chi-doc
  - sql-table/CommandRequest.sql | doc-ghi
enums: [EComplaintStatus, EComplaintSeverity, EProcessLogAction, EReservationRoomStatus, EPostMode, EPaymentKind]
open: []
---

# F-13-03 — Theo dõi xử lý

## Mục tiêu
Xem chi tiết một khiếu nại và theo dõi xử lý: phân công người phụ trách, bắt đầu xử lý, đánh dấu đã xử lý xong kèm cách xử lý, mở lại khiếu nại đã xử lý xong, gắn giao dịch hoàn tiền sau Check-out vào khiếu nại và gỡ gắn khi gắn nhầm (chỉ liên kết, không ghi tiền). Trạng thái xử lý theo SM-08 (nguồn cũ chỉ có Open và Resolved; InProgress, phân công và mở lại do hợp đồng chốt).

Chức năng này là chức năng của ba key ở luồng 7 (tệp luồng `16_NEW_BusinessFlow.md` mục 2.7 và §3), tác nhân Lễ tân (`LE_TAN`, A-37):

| Key | Tên | Hành động nhật ký | Trạng thái (từ → sang) | Quyền ở tệp luồng |
|---|---|---|---|---|
| **K52** | Nhận xử lý và chỉ định người phụ trách | `StartComplaint` | `KN.Mo` → `KN.DangXuLy` | `Complaint/Start` |
| **K53** | Đóng khiếu nại (ghi chú kết quả bắt buộc; đóng ngay không cần xử lý hoặc đóng sau xử lý) | `ResolveComplaint` | `KN.Mo, KN.DangXuLy` → `KN.DaXong` | `Complaint/Resolve` |
| **K54** | Mở lại khiếu nại (lý do bắt buộc) | `ReopenComplaint` | `KN.DaXong` → `KN.Mo` | `Complaint/Reopen` |

Ứng với mã hành động SRS: K52 là `M13-F03-START` (cùng thao tác con phân công `M13-F03-ASSIGN`, A-38); K53 là `M13-F03-RESOLVE`; K54 là `M13-F03-REOPEN`. KHÔNG là key (A-18, A-38: liên kết không phải trạng thái): xem chi tiết (`M13-F03-VIEW`), gắn hoàn tiền (`M13-F03-LINK_REFUND`) và gỡ gắn hoàn tiền (`M13-F03-UNLINK_REFUND`); ba việc này không đổi trạng thái.

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO; quyền theo `Controller/Action` ở SSO, giai đoạn 1 luồng phẳng nên vai trò quản trị có mọi quyền (A-09, D12). SRS cho Lễ tân và Quản lý cùng dùng mọi mã hành động; tệp luồng gán K52, K53, K54 cho Lễ tân (A-37, Q-30).
- Khiếu nại thuộc khách sạn đang mở. Năm hành động ghi (phân công, bắt đầu xử lý, đã xử lý xong, gắn hoàn tiền, gỡ gắn hoàn tiền) chỉ mở khi `Status` thuộc nhóm Chưa xử lý xong; Mở lại chỉ mở khi `Status` Resolved.
- Phân công đòi danh sách người dùng do lõi cung cấp (mục 14 hợp đồng); luồng phẳng giai đoạn 1 gồm mọi người dùng của lõi.
- Gắn hoàn tiền đòi đơn có giao dịch hoàn tiền sau Check-out do MOD-08 ghi bằng điều chỉnh (XF-22) và chưa gắn khiếu nại nào.

## Luồng chính
**Xem chi tiết** (M13-F03-VIEW): người dùng bấm Xem chi tiết hoặc bấm đúp một dòng ở danh sách (F-13-04), hoặc hộp ghi khiếu nại (F-13-01) vừa lưu xong: hệ thống nạp lại khiếu nại theo `Id`, đọc VW-04, VW-03, VW-05 (mỗi khung nhìn một lần, theo mã đơn, danh sách phòng-đơn và danh sách mã giao dịch), VW-07 (số phòng), VW-10 (tên loại) rồi mở chi tiết; khiếu nại không còn thì "Dữ liệu không tồn tại".

**Phân công** (M13-F03-ASSIGN, thao tác con của K52; `Status` không đổi)
1. Người dùng bấm Phân công (khiếu nại Open hoặc InProgress): hộp mở với người phụ trách hiện tại; giao diện sinh `RequestId` mới cho ý định này.
2. Chọn một người dùng hoặc bấm Giao cho tôi (chọn người đang đăng nhập), bấm Lưu: lệnh mang `RequestId`, `Status`, `UpdatedDate` đã thấy.
3. Máy chủ kiểm người dùng có trong danh sách của lõi (theo khách sạn khi bật phân quyền), ghi `AssignedUserId` bằng so sánh-rồi-ghi, điền `UpdatedDate`, `UpdatedUser`; lõi ghi nhật ký.

**Bắt đầu xử lý — key K52 `StartComplaint` (`KN.Mo` → `KN.DangXuLy`)** (M13-F03-START)
1. Người dùng bấm Bắt đầu xử lý (khiếu nại Open đã có người phụ trách); không có hộp thoại nên mỗi lần bấm là một ý định mới và nút khoá khi đang xử lý.
2. Máy chủ kiểm `Status` còn Open và `AssignedUserId` có giá trị, đặt `Status` InProgress bằng so sánh-rồi-ghi, điền `UpdatedDate`, `UpdatedUser`; lõi ghi nhật ký `StartComplaint`.

**Đã xử lý xong — key K53 `ResolveComplaint` (`KN.Mo, KN.DangXuLy` → `KN.DaXong`)** (M13-F03-RESOLVE)
1. Người dùng bấm Đã xử lý xong: hộp mở, hiện các dòng nhắc (R-13-03-10, R-13-03-13); giao diện sinh `RequestId` mới.
2. Nhập cách xử lý (1 đến 2000 ký tự) rồi bấm Xác nhận: lệnh mang `RequestId`, `Status`, `UpdatedDate`.
3. Máy chủ kiểm cách xử lý theo nội dung nhập; đọc lại hai dấu hiệu khách đã ẩn danh hoá (R-13-03-12); trong MỘT giao dịch ghi: đặt `Status` Resolved, `ResolvedNote`, `ResolvedDate` (và ghi đè `Description`, `ResolvedNote` nếu có dấu hiệu), điền `UpdatedDate`, `UpdatedUser`; lõi ghi nhật ký `ResolveComplaint`.

**Mở lại — key K54 `ReopenComplaint` (`KN.DaXong` → `KN.Mo`)** (M13-F03-REOPEN)
1. Người dùng bấm Mở lại (khiếu nại Resolved): hộp mở, giao diện sinh `RequestId` mới; nhập lý do mở lại (1 đến 500 ký tự), bấm Xác nhận.
2. Máy chủ đặt `Status` Open, xoá `ResolvedNote` và `ResolvedDate`, giữ `AssignedUserId`, `TransactionId`, `RefundTransactionId`; điền `UpdatedDate`, `UpdatedUser`; lõi ghi nhật ký `ReopenComplaint` kèm lý do và việc hai cột đã bị xoá, KHÔNG chép nội dung cũ của hai cột.

**Gắn hoàn tiền** (M13-F03-LINK_REFUND, không là key)
1. Người dùng bấm Gắn hoàn tiền (khiếu nại thuộc nhóm Chưa xử lý xong, chưa có hoàn tiền hiệu lực): hệ thống đọc VW-05, liệt kê giao dịch hoàn tiền hiệu lực của đơn có `PostMode` `Adjustment` mà chưa gắn khiếu nại nào; không có giao dịch: "Đơn chưa có giao dịch hoàn tiền để gắn".
2. Chọn một giao dịch, bấm Xác nhận gắn hoàn tiền: lệnh mang `RequestId` sinh lúc mở hộp, `Status`, `UpdatedDate`, `RefundTransactionId` đã thấy.
3. Máy chủ kiểm năm điều kiện của giao dịch (R-13-03-23) rồi ghi `RefundTransactionId` bằng so sánh-rồi-ghi trong một giao dịch cơ sở dữ liệu; không gọi CMD-02, không dòng sổ cái nào được ghi; lõi ghi nhật ký.

**Gỡ gắn hoàn tiền** (M13-F03-UNLINK_REFUND, không là key): người dùng nhập lý do gỡ gắn (1 đến 500 ký tự), xác nhận "Bạn có muốn gỡ gắn hoàn tiền khỏi khiếu nại này không? Giao dịch hoàn tiền vẫn còn ở Folio"; máy chủ đặt `RefundTransactionId` về trống bằng so sánh-rồi-ghi; không gọi CMD-02, không ghi, huỷ hay chuyển giao dịch nào; lõi ghi nhật ký kèm lý do gỡ gắn.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-13-03-1 | Chức năng chỉ xử lý khách sạn đang mở: mọi lệnh và truy vấn mang `HotelId`; máy chủ đối chiếu `HotelId` của lệnh với khiếu nại, đơn, phòng-đơn và giao dịch, sai thì từ chối và không ghi gì, kể cả gọi thẳng API; giao dịch hoàn tiền phải cùng `HotelId` và thuộc đơn của khiếu nại. | BR-M13-001, A-10, INV-05, INV-16, DC-02 |
| R-13-03-2 | Chức năng thuộc ba key: K52 `StartComplaint` (`KN.Mo` → `KN.DangXuLy`, quyền `Complaint/Start`), K53 `ResolveComplaint` (`KN.Mo, KN.DangXuLy` → `KN.DaXong`, quyền `Complaint/Resolve`), K54 `ReopenComplaint` (`KN.DaXong` → `KN.Mo`, quyền `Complaint/Reopen`), tác nhân `LE_TAN`; mỗi key đổi trạng thái hồ sơ khiếu nại theo bảng ở Mục tiêu và ghi nhật ký với đúng hành động đó. K52 gom hai thao tác con "phân công người phụ trách" và "bắt đầu xử lý" (A-38); K53 gom "đóng ngay không cần xử lý" và "đóng sau xử lý". Xem chi tiết, gắn và gỡ gắn hoàn tiền KHÔNG là key. | 16_NEW_BusinessFlow §3, A-18, A-37, A-38 |
| R-13-03-3 | `Status` là tinyint theo SM-08: 0 Open (`KN.Mo`, Mới ghi nhận), 1 Resolved (`KN.DaXong`, Đã xử lý xong), 2 InProgress (`KN.DangXuLy`, Đang xử lý, thêm ở cuối theo CR-02). Chỉ có bốn đường chuyển: Open sang InProgress (có người phụ trách), InProgress sang Resolved và Open sang Resolved (ghi chú kết quả bắt buộc), Resolved sang Open (mở lại, lý do bắt buộc); KHÔNG có đường InProgress về Open. Nhóm Chưa xử lý xong gồm Open và InProgress, nhóm Đã đóng gồm Resolved; mọi kiểm tra viết theo nhóm, gặp giá trị chưa khai nhóm thì từ chối an toàn. | BR-M13-007, SM-08, CR-02, CR-11, EComplaintStatus |
| R-13-03-4 | Khiếu nại Resolved không sửa cột nào, không ghi đền bù, không gắn và không gỡ gắn đền bù, không gắn và không gỡ gắn hoàn tiền cho tới khi mở lại; ngoại lệ có tên duy nhất là việc ghi đè của bộ xử lý EV-24 (F-13-01). Việc che `Description` và `ResolvedNote` ở chính lệnh đóng (R-13-03-12) là một phần của đường sang Resolved, không phải ngoại lệ. Khiếu nại KHÔNG bị xoá: kết thúc ở Resolved và giữ làm lịch sử chất lượng dịch vụ. | BR-M13-007, BR-M13-006, BR-M13-052, BR-M13-065 |
| R-13-03-5 | Chi tiết nạp lại khiếu nại theo `Id` mỗi lần mở và đọc, mỗi khung nhìn MỘT lần: đơn qua VW-04 (lọc `ReservationId`), các phòng-đơn của đơn qua VW-03 (lọc `ReservationId`), số phòng hiện tại và số phòng lúc ghi qua VW-07, giao dịch đền bù và hoàn tiền qua VW-05 (lọc theo danh sách mã giao dịch gồm `TransactionId` và `RefundTransactionId`), tên loại qua VW-10. Hiện "Phòng lúc ghi" (số phòng của `RoomId`) và "Phòng hiện tại" (số phòng của phòng-đơn `ReservationRoomId`); tên loại tra theo `Id` kể cả loại đã Ngừng sử dụng. Người đặt lấy từ VW-04, MOD-13 không đọc hồ sơ khách; mọi dữ liệu của module khác hiển thị chỉ đọc. Khiếu nại không còn thì "Dữ liệu không tồn tại". | BR-M13-043, BR-M13-060, VW-03, VW-04, VW-05, VW-07, VW-10, D89 |
| R-13-03-6 | Phân công chọn một người dùng trong danh sách do lõi cung cấp (mục 14 hợp đồng): khi lõi bật phân quyền theo khách sạn thì chỉ gồm người dùng được gán vào khách sạn đang mở, luồng phẳng giai đoạn 1 gồm mọi người dùng; nút Giao cho tôi chọn người đang đăng nhập; chỉ khi `Status` Open hoặc InProgress. Đổi sang người khác được; để trống ("Chưa phân công") chỉ khi `Status` Open, InProgress luôn có người phụ trách. Lệnh gọi thẳng với người dùng không có trong danh sách của lõi hoặc chưa gán vào khách sạn bị từ chối "Người phụ trách không hợp lệ". | BR-M13-040, XF-16 bước 3, XF-01 bước 10, A-57, D7 |
| R-13-03-7 | Phân công KHÔNG đổi `Status` và KHÔNG gửi thông báo cho người được giao (MOD-13 chỉ lưu mã người dùng của lõi); nút Giao cho tôi và việc chọn người khác dùng CHUNG mã hành động `M13-F03-ASSIGN` nên lõi không tách được hai việc. Phân công là thao tác con của K52 nhưng không đổi trạng thái: nhật ký chỉ ghi dòng trường `AssignedUserId: cũ → mới`, hành động `StartComplaint` chỉ ghi khi Bắt đầu xử lý đổi sang `KN.DangXuLy` [AI đề xuất]. | BR-M13-040, A-38, A-67, BR-M13-005 [AI đề xuất cách ghi nhật ký của phân công] |
| R-13-03-8 | Bắt đầu xử lý chuyển `Status` Open sang InProgress theo SM-08 và CHỈ khi `AssignedUserId` có giá trị; chưa có thì chặn "Chưa có người phụ trách, hãy phân công trước". `Status` không còn là Open lúc ghi thì `ERR-STATE`. Lệnh này không có hộp thoại nên mỗi lần bấm nút là một thao tác mới; nút khoá khi đang xử lý, nên bấm đúp và gửi lại do mất kết nối dùng cùng `RequestId` (gửi lại cùng `RequestId` nhận `ERR-DUP`, `RequestId` mới trên khiếu nại đã InProgress nhận `ERR-STATE`). | BR-M13-041, BR-M13-002, SM-08, XF-16 bước 3 |
| R-13-03-9 | Đã xử lý xong chuyển `Status` Open hoặc InProgress sang Resolved theo SM-08. Người dùng PHẢI nhập ghi chú kết quả (`ResolvedNote`) từ 1 đến 2000 ký tự sau khi bỏ khoảng trắng đầu và cuối; thiếu thì chặn "Bạn chưa nhập cách xử lý"; quá 2000 ký tự thì khoá nút Xác nhận và lệnh gọi thẳng bị từ chối "Cách xử lý không quá 2000 ký tự". Hệ thống đặt `ResolvedDate` bằng thời điểm xác nhận theo giờ UTC+7. Không yêu cầu phải có người phụ trách. Cách xử lý không bằng tiền (xin lỗi, tặng quà, nâng hạng phòng) ghi ở `ResolvedNote`. `ResolvedNote` và `ResolvedDate` chỉ có giá trị khi Resolved (ràng buộc `CK_Complaint_Resolved` ở CSDL là lưới an toàn). | BR-M13-042, SM-08, XF-16 bước 3, DB Phần B.10, Complaint.sql, Q-66 |
| R-13-03-10 | Đóng khiếu nại KHÔNG bị chặn vì thiếu đền bù (D43): nhân viên NÊN ghi hoặc gắn đền bù và hoàn tiền của khiếu nại trước khi đóng vì khiếu nại Resolved không ghi, gắn hay gỡ gắn được; hộp chỉ nhắc, không chặn. Khi `TransactionId` còn trống hoặc giao dịch đã gắn đã bị huỷ, hộp hiện "Khiếu nại này chưa gắn đền bù bằng tiền; sau khi đóng chỉ ghi hoặc gắn được đền bù nếu mở lại"; nếu VW-05 còn cho thấy đơn có giao dịch đền bù hiệu lực chưa gắn khiếu nại nào (bốn điều kiện của F-13-02), hộp hiện thêm "Đơn có [n] giao dịch đền bù đã ghi chưa gắn khiếu nại nào; gắn trước khi đóng nếu liên quan". Cả hai dòng chỉ nhắc và vẫn cho đóng. | BR-M13-042, BR-M13-057, SM-08, D43, OQ-M13-018 (đã đóng) |
| R-13-03-11 | Sau Resolved mọi cột bị khoá và mọi nút ghi ẩn, trừ nút Mở lại; `ResolvedNote` và `ResolvedDate` bất biến cho tới khi mở lại. | BR-M13-042, BR-M13-007, BR-M13-050 |
| R-13-03-12 | Khi đóng khiếu nại, máy chủ xác định khiếu nại có thuộc khách đã ẩn danh hoá không bằng hai dấu hiệu, ĐỌC LẠI lúc ghi (không dùng giá trị hộp đã nạp): (1) họ tên người đặt của đơn đọc qua VW-04 theo `ReservationId` là "ĐÃ ẨN DANH" (MOD-06 che khi nhận EV-24); (2) `Description` hiện đã là "ĐÃ ẨN DANH" (bộ xử lý EV-24 của MOD-13 đã ghi đè, kể cả khi khách ẩn danh hoá là khách của phòng-đơn chứ không phải người đặt). Một trong hai đúng thì trong CÙNG giao dịch ghi của lệnh đóng, máy chủ ghi đè cả `Description` và `ResolvedNote` bằng "ĐÃ ẨN DANH" cùng với việc đặt `Status` Resolved và `ResolvedDate`, vì cách xử lý có thể chứa tên hoặc điện thoại của khách. Kiểm bắt buộc và độ dài của `ResolvedNote` (R-13-03-9) chạy TRƯỚC, theo nội dung nhân viên nhập. Hằng "ĐÃ ẨN DANH" là dấu nhận biết ổn định (hợp đồng không thêm cột cờ); MOD-06 đổi giá trị che thì báo MOD-13 và đổi hợp đồng. [CẦN XÁC NHẬN: OQ-M13-009] | BR-M13-065, R9-13-02, GAP-23, XF-24 bước 4, VW-04, INV-22, D91, OQ-M13-009 |
| R-13-03-13 | Hộp đóng hiện dòng nhắc "Khách của đơn đã ẩn danh hoá: mô tả khiếu nại và cách xử lý bạn nhập sẽ bị che khi đóng" khi một trong hai dấu hiệu đúng lúc mở hộp; dòng nhắc chỉ để báo, người dùng vẫn đóng được. Khiếu nại đóng khi khách của đơn chưa ẩn danh hoá thì không che; nếu khách bị ẩn danh hoá sau đó thì EV-24 ghi đè theo F-13-01. Việc che ghi nhật ký của lõi gồm người thực hiện, thời điểm và mã khiếu nại, KHÔNG chép nội dung cũ; cột khác không đổi. | BR-M13-065, BR-M13-005, BR-M13-052 |
| R-13-03-14 | Mở lại chuyển `Status` Resolved sang Open theo SM-08. Lý do mở lại PHẢI từ 1 đến 500 ký tự sau khi bỏ khoảng trắng đầu và cuối: thiếu thì chặn "Bạn chưa nhập lý do mở lại"; quá 500 ký tự thì khoá nút Xác nhận và lệnh gọi thẳng bị từ chối "Lý do mở lại không quá 500 ký tự". Hệ thống xoá `ResolvedNote` và `ResolvedDate`, giữ `AssignedUserId`, `TransactionId` và `RefundTransactionId`. Khiếu nại đã che mô tả (EV-24 hoặc R-13-03-12) mở lại vẫn giữ `Description` đã che. Mở lại KHÔNG phát EV-15. | BR-M13-050, SM-08, BR-M13-007, BR-M13-021 |
| R-13-03-15 | Sau khi mở lại, khiếu nại được sửa (F-13-01), phân công, bắt đầu xử lý và đóng lại như khiếu nại Open; ghi đền bù, gắn đền bù đã ghi và gỡ gắn đền bù (F-13-02) theo điều kiện của từng hành động; gắn hoàn tiền và gỡ gắn hoàn tiền theo R-13-03-22 và R-13-03-26. Nút Sửa, Ghi đền bù, Gắn đền bù đã ghi và Gỡ gắn đền bù trong chi tiết chuyển sang F-13-01 và F-13-02; quyền kiểm ở mã hành động của chức năng đích. | BR-M13-050, BR-M13-024, BR-M13-056, BR-M13-063 |
| R-13-03-16 | Mọi lệnh đổi trạng thái hoặc cột (phân công, bắt đầu, đóng, mở lại, gắn, gỡ gắn hoàn tiền) nêu `Status` và `UpdatedDate` (`CreatedDate` khi chưa sửa lần nào) mà giao diện đã thấy và ghi theo so sánh-rồi-ghi; lệch thì `ERR-STATE` ("Khiếu nại đã thay đổi so với lúc bạn mở, vui lòng tải lại rồi làm lại.") và không ghi gì. Hai người cùng đổi một khiếu nại thì một người thành công, người còn lại nhận `ERR-STATE`. | BR-M13-003, BR-M13-004 |
| R-13-03-17 | `RequestId` do giao diện sinh MỘT lần cho mỗi ý định thao tác: lệnh có hộp thoại (mọi lệnh trừ Bắt đầu xử lý) sinh khi mở hộp và giữ khi bấm lại, gửi lại hoặc tải lại màn hình; chỉ sinh mới sau Thành công, sau `ERR-STATE` hoặc khi bắt đầu thao tác khác. Máy chủ chỉ lưu kết quả Thành công và `ERR-STATE` theo (`HotelId`, `RequestId`) ở `CommandRequest`: gửi lại cùng cặp trả kết quả lần đầu kèm `ERR-DUP` ("Lệnh này đã được xử lý ở lần gửi trước, kết quả lần đó được giữ nguyên."), không ghi lần hai, kể cả khi lần đầu đã commit rồi mất kết nối; mọi từ chối khác không lưu. Các lệnh của chức năng không gọi CMD-02 và không lấy khoá `TimeSystem` hay `Room` nên không nhận `ERR-BUSY` hay `ERR-DAY`. | BR-M13-002, BR-M13-004, BR-M13-066, DC-08, INV-19, CommandRequest.sql |
| R-13-03-18 | Mọi lần ghi điền `UpdatedDate` và `UpdatedUser` (người dùng đang đăng nhập); `CreatedDate`, `CreatedUser` không đổi. Mọi thao tác của chức năng KHÔNG phát sự kiện nào. MOD-13 chỉ ghi bảng `Complaint`; dữ liệu module khác chỉ đọc qua khung nhìn. | BR-M13-009, BR-M13-011, DC-07 |
| R-13-03-19 | Nhật ký ghi vào `adm.Log` của lõi, cùng giao dịch với dữ liệu nghiệp vụ, kèm người thực hiện, thời điểm và `HotelId` (`DepartmentId` là khách sạn): K52, K53, K54 mỗi lần MỘT dòng thao tác với đúng hành động `StartComplaint`, `ResolveComplaint`, `ReopenComplaint` (`ObjectType` / `ObjectId` = chức năng / mã khiếu nại); kèm MỘT dòng mỗi trường đổi, `Action` = "trường: cũ → mới" cho `Status`, `AssignedUserId`, `RefundTransactionId`; gắn và gỡ gắn hoàn tiền không có hành động `EProcessLogAction` riêng (không là key), chỉ dòng trường `RefundTransactionId: cũ → mới` kèm lý do gỡ gắn; không có bảng `AuditLog`. | BR-M13-005, A-67, A-18, 16_NEW_BusinessFlow §3, INV-14 |
| R-13-03-20 | Dữ liệu cá nhân trong nhật ký: `Description` và `ResolvedNote` có thể chứa tên, điện thoại hay giấy tờ của khách và `adm.Log` chỉ ghi thêm, không xoá, nên khi đóng, mở lại hoặc che, nhật ký CHỈ ghi "ResolvedNote: đã đổi" và "Description: đã đổi", KHÔNG ghi giá trị cũ hay mới; MOD-13 không truyền nội dung hai cột cho lõi. Mở lại ghi lý do mở lại và việc `ResolvedNote`, `ResolvedDate` đã bị xoá, KHÔNG chép nội dung cũ (một cách ghi duy nhất). Nếu lõi tự ghi chênh lệch từng cột thì nội dung nằm vĩnh viễn trong nhật ký và không che được: ngoại lệ pháp lý chờ pháp chế (PC-4) và chờ lõi cho khai báo cột không chép nội dung (CO-2, CO-3). [CẦN XÁC NHẬN: OQ-M13-009] | BR-M13-005, BR-M13-050, A-67, Q-62, OQ-M13-009, GAP-23 [AI đề xuất cách soạn chuỗi "Tên trường: đã đổi"] |
| R-13-03-21 | Ô cách xử lý và ô lý do mở lại hiện dòng nhắc "Không nhập số giấy tờ của khách" (từ khoá NÊN): hệ thống không dò nội dung và không từ chối khi nhập; số giấy tờ lưu nguyên văn ở hồ sơ khách (MOD-03), văn bản tự do của khiếu nại không phải nơi lưu số giấy tờ; số gõ vào đây bị ghi đè khi khách của khiếu nại bị ẩn danh hoá và còn nguyên trước đó. Lý do mở lại và lý do gỡ gắn là chữ nhân viên nhập, ghi nguyên văn vào nhật ký theo SRS. [CẦN XÁC NHẬN: OQ-M13-025] | BR-M13-014, BR-M13-005, OQ-M13-025, D90 |
| R-13-03-22 | Gắn hoàn tiền sau Check-out (`M13-F03-LINK_REFUND`) chỉ liên kết, KHÔNG ghi tiền và KHÔNG gọi CMD-02: hoàn tiền do MOD-08 ghi TRƯỚC bằng điều chỉnh có giao dịch gốc (XF-22), sau đó nhân viên chọn giao dịch hoàn tiền để gắn vào `RefundTransactionId`. Chỉ gắn khi `Status` thuộc nhóm Chưa xử lý xong và khiếu nại chưa có hoàn tiền hiệu lực (`RefundTransactionId` trống, hoặc giao dịch đã gắn đã bị huỷ: ở trang 100 và có giao dịch đảo dấu). Khiếu nại thuộc nhóm Đã đóng: chặn "Khiếu nại đã xử lý xong, hãy mở lại khiếu nại trước khi gắn hoàn tiền"; đã có hoàn tiền hiệu lực: "Khiếu nại này đã có giao dịch hoàn tiền". Mỗi khiếu nại có tối đa MỘT hoàn tiền hiệu lực; nhiều hoàn tiền cho một khiếu nại không làm ở giai đoạn 1 (cần thì thêm bảng nối theo CR-01). | BR-M13-051, XF-16 bước 2, XF-22, GAP-20, GAP-42, OQ-M13-012 (đã đóng) |
| R-13-03-23 | Giao dịch được chọn để gắn hoàn tiền, đọc từ VW-05, PHẢI thoả đủ năm điều kiện: (1) cùng `HotelId` và thuộc đơn của khiếu nại; (2) dịch vụ Payment có `PaymentKind` Refund (2) và `Total` dương; (3) `PostMode` là `Adjustment` (dòng do điều chỉnh XF-22 ghi, không phải hoàn tiền thường); (4) chưa huỷ; (5) chưa là `RefundTransactionId` của khiếu nại nào. Giao dịch đảo dấu do huỷ giữ `PostMode` của giao dịch gốc nên lọc theo `Adjustment` thấy cả cặp gốc và đảo dấu; cặp đã huỷ ở trang 100 và dòng đảo dấu có `Total` âm bị loại bởi điều kiện (2) và (4). Không thoả: "Giao dịch hoàn tiền không đủ điều kiện để gắn vào khiếu nại này"; riêng giao dịch đã là `RefundTransactionId` của khiếu nại khác: "Giao dịch hoàn tiền này đã gắn cho khiếu nại khác". | BR-M13-051, VW-05, INV-16, XF-08, EPaymentKind, EPostMode |
| R-13-03-24 | Danh sách chọn hoàn tiền hiện `DateSystem`, dịch vụ, số tiền (giá trị tuyệt đối của `Total`), Folio và trang, ghi chú, người ghi; không có giao dịch thì "Đơn chưa có giao dịch hoàn tiền để gắn". Khối Hoàn tiền trong chi tiết đọc giao dịch qua VW-05 theo `RefundTransactionId` (tên dịch vụ, số tiền, Folio và trang, `DateSystem`, người ghi, `Note`, trạng thái huỷ); chưa gắn hiện "Chưa gắn giao dịch hoàn tiền". | BR-M13-039, LF-M13-03 bước 3, VW-05 |
| R-13-03-25 | Gắn hoàn tiền ghi `RefundTransactionId` bằng so sánh-rồi-ghi (`Status`, `UpdatedDate`, `RefundTransactionId` đã thấy) trong MỘT giao dịch cơ sở dữ liệu và điền `UpdatedDate`, `UpdatedUser`; `Status` và `TransactionId` không đổi; không có dòng sổ cái nào được ghi; lệch thì `ERR-STATE`. Hai khiếu nại cùng gắn một giao dịch hoàn tiền thì một thành công, khiếu nại còn lại nhận "Giao dịch hoàn tiền này đã gắn cho khiếu nại khác"; chỉ mục duy nhất có điều kiện `UX_Complaint_RefundTransactionId` là chốt cuối ở CSDL. MOD-13 KHÔNG ghi, sửa, huỷ hay chuyển giao dịch hoàn tiền. | BR-M13-051, BR-M13-003, BR-M13-013, A-62, Complaint.sql |
| R-13-03-26 | Gỡ gắn hoàn tiền (`M13-F03-UNLINK_REFUND`) chỉ gỡ liên kết: đặt `RefundTransactionId` về trống; KHÔNG gọi CMD-02, KHÔNG chạy GATE-09, KHÔNG ghi, sửa, huỷ hay chuyển giao dịch hoàn tiền và KHÔNG đổi số dư bill. Điều kiện: `Status` thuộc nhóm Chưa xử lý xong, ngược lại chặn "Khiếu nại đã xử lý xong, hãy mở lại khiếu nại trước khi gỡ gắn hoàn tiền"; `RefundTransactionId` có giá trị (giao dịch còn hiệu lực hoặc đã huỷ), ngược lại chặn "Khiếu nại này chưa gắn hoàn tiền". Lý do gỡ gắn BẮT BUỘC từ 1 đến 500 ký tự sau khi bỏ khoảng trắng đầu và cuối: thiếu thì "Bạn chưa nhập lý do gỡ gắn", quá 500 ký tự thì khoá nút Xác nhận gỡ gắn và lệnh gọi thẳng bị từ chối "Lý do gỡ gắn không quá 500 ký tự"; lý do chỉ ghi ở nhật ký của lõi. | BR-M13-064, BR-M13-003, D89 |
| R-13-03-27 | Sau khi gỡ gắn hoàn tiền, giao dịch không còn là `RefundTransactionId` của khiếu nại nào nên gắn được cho khiếu nại khác hoặc cho chính khiếu nại này; ô đơn của khiếu nại (F-13-01) mở lại khi cả hai cột giao dịch trống. Gỡ gắn không phát sự kiện; gửi lại cùng (`HotelId`, `RequestId`) không ghi lần hai. | BR-M13-064, BR-M13-023, BR-M13-002 |
| R-13-03-28 | Mã hành động và độ nhạy cảm (mục 12 hợp đồng): `M13-F03-UNLINK_REFUND` là hành động nhạy cảm dù chỉ gỡ liên kết và không ghi tiền (lý do bắt buộc, nhật ký trước và sau của `RefundTransactionId`), khai `inherit_from` `M13-F03-LINK_REFUND` (CR-13) để lõi sao quyền của mã gắn; `M13-F03-LINK_REFUND` không ghi tiền nên không thuộc nhóm nhạy cảm (như mã gắn đền bù đã ghi) nhưng có mã riêng để lõi cấu hình quyền. Giai đoạn 1 luồng phẳng, mã có sẵn, chưa phân quyền (D12). | BR-M13-064, BR-M13-059, CR-13, D12, D89 |
| R-13-03-29 | MOD-13 KHÔNG gửi thông báo, KHÔNG nhắc hạn và KHÔNG đo thời hạn xử lý (không có trong nguồn); không xuất file, không in, không báo cáo ở chức năng này (MOD-15 thêm báo cáo đọc VW-16 qua EP-06 khi cần). `Description` và `ResolvedNote` là nội bộ, không công bố qua VW-16. | 00_index "Không làm", BR-M13-014, VW-16, EP-06 |
| R-13-03-30 | Hai ràng buộc ở CSDL là lưới an toàn do AI đặt, máy chủ vẫn kiểm trước: `CK_Complaint_Assigned` (InProgress luôn có người phụ trách) và `CK_Complaint_Resolved` (Resolved có đủ `ResolvedNote` và `ResolvedDate`; Open và InProgress thì cả hai trống). Ghi đè của EV-24 ở khiếu nại Open hoặc InProgress chỉ đổi `Description` nên không chạm hai ràng buộc này. | BR-M13-040, BR-M13-042, Complaint.sql, Q-66 |
| R-13-03-31 | Phạm vi và quyền: Lễ tân và Quản lý của khách sạn đang mở xem và thao tác khiếu nại của khách sạn đó, không thấy khiếu nại của khách sạn khác (A-10). Bảy mã hành động riêng để lõi cấu hình quyền: `M13-F03-VIEW`, `-ASSIGN`, `-START`, `-RESOLVE`, `-REOPEN`, `-LINK_REFUND`, `-UNLINK_REFUND`; giai đoạn 1 luồng phẳng, không có mã nào chỉ dành riêng một vai trò. | BR-M13-001, A-09, D12 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý (mã `ERR-*` theo hợp đồng; tên có [AI đề xuất] do AI đặt). Thông điệp theo SRS.

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Khiếu nại không còn khi mở chi tiết | NOT_FOUND | "Dữ liệu không tồn tại" |
| Khiếu nại hoặc giao dịch không thuộc khách sạn đang mở | HOTEL_MISMATCH [AI đề xuất] | Từ chối ở máy chủ, không ghi |
| Phân công cho người dùng không có trong danh sách của lõi hoặc chưa gán vào khách sạn | ASSIGNEE_INVALID [AI đề xuất] | "Người phụ trách không hợp lệ"; không ghi |
| Để trống người phụ trách khi InProgress | ASSIGNEE_REQUIRED [AI đề xuất] | Không cho chọn "Chưa phân công"; lệnh gọi thẳng bị từ chối |
| Bắt đầu xử lý khi chưa có người phụ trách | NOT_ASSIGNED [AI đề xuất] | "Chưa có người phụ trách, hãy phân công trước"; không ghi |
| Bắt đầu xử lý khi `Status` không còn Open | ERR-STATE | Không ghi; lưu theo `RequestId` |
| Đóng khiếu nại thiếu cách xử lý | RESOLVED_NOTE_REQUIRED [AI đề xuất] | "Bạn chưa nhập cách xử lý"; `Status` không đổi |
| Cách xử lý quá 2000 ký tự | RESOLVED_NOTE_TOO_LONG [AI đề xuất] | "Cách xử lý không quá 2000 ký tự"; khoá Xác nhận; gọi thẳng bị từ chối |
| Mở lại thiếu lý do | REOPEN_REASON_REQUIRED [AI đề xuất] | "Bạn chưa nhập lý do mở lại"; `Status` không đổi |
| Lý do mở lại quá 500 ký tự | REOPEN_REASON_TOO_LONG [AI đề xuất] | "Lý do mở lại không quá 500 ký tự"; khoá Xác nhận; gọi thẳng bị từ chối |
| Thao tác ghi trên khiếu nại Resolved (trừ Mở lại) | ERR-STATE | Nút ẩn; lệnh gọi thẳng bị từ chối, không ghi |
| Gắn hoặc gỡ gắn hoàn tiền khi khiếu nại thuộc nhóm Đã đóng | COMPLAINT_CLOSED [AI đề xuất] | "Khiếu nại đã xử lý xong, hãy mở lại khiếu nại trước khi gắn hoàn tiền" hoặc "… gỡ gắn hoàn tiền" |
| Gắn khi khiếu nại đã có hoàn tiền hiệu lực | REFUND_EXISTS [AI đề xuất] | "Khiếu nại này đã có giao dịch hoàn tiền"; không mở hộp |
| Giao dịch không đủ năm điều kiện | TRANSACTION_NOT_ELIGIBLE [AI đề xuất] | "Giao dịch hoàn tiền không đủ điều kiện để gắn vào khiếu nại này"; không ghi |
| Giao dịch đã gắn cho khiếu nại khác | TRANSACTION_ALREADY_LINKED [AI đề xuất] | "Giao dịch hoàn tiền này đã gắn cho khiếu nại khác"; không ghi |
| Đơn chưa có giao dịch hoàn tiền để gắn | (danh sách rỗng) | "Đơn chưa có giao dịch hoàn tiền để gắn"; Xác nhận khoá |
| Gỡ gắn khi `RefundTransactionId` trống | NOT_LINKED [AI đề xuất] | "Khiếu nại này chưa gắn hoàn tiền" |
| Lý do gỡ gắn thiếu hoặc quá 500 ký tự | REASON_REQUIRED / REASON_TOO_LONG [AI đề xuất] | "Bạn chưa nhập lý do gỡ gắn" hoặc "Lý do gỡ gắn không quá 500 ký tự"; khoá Xác nhận gỡ gắn |
| `Status`, `UpdatedDate` hoặc `RefundTransactionId` lệch so với lúc mở | ERR-STATE | "Khiếu nại đã thay đổi so với lúc bạn mở, vui lòng tải lại rồi làm lại."; không ghi; lưu theo `RequestId`; giao diện sinh `RequestId` mới |
| Gửi lại cùng `RequestId` đã Thành công | ERR-DUP | "Lệnh này đã được xử lý ở lần gửi trước, kết quả lần đó được giữ nguyên."; không ghi lần hai |
| Người dùng không có quyền của mã hành động tương ứng | FORBIDDEN [AI đề xuất] | Nút không dùng được; gọi thẳng API bị từ chối |

## Phạm vi dữ liệu & quyền
- Lễ tân và Quản lý của khách sạn đang mở xem chi tiết và thao tác khiếu nại của khách sạn đó; không thấy khiếu nại hay giao dịch của khách sạn khác (A-10). Người đặt hiển thị lấy từ VW-04, kể cả giá trị "ĐÃ ẨN DANH"; MOD-13 không đọc hồ sơ khách.
- Quyền theo `Controller/Action` ở SSO (A-09), tên ở tệp luồng §3: K52 `Complaint/Start`, K53 `Complaint/Resolve`, K54 `Complaint/Reopen`. Không là key nên tên quyền là [AI đề xuất]: xem chi tiết `Complaint/Detail`, phân công `Complaint/Assign`, gắn hoàn tiền `Complaint/LinkRefund`, gỡ gắn hoàn tiền `Complaint/UnlinkRefund`. Mã truy vết SRS (không dùng làm tên quyền): M13-F03-VIEW, -ASSIGN, -START, -RESOLVE, -REOPEN, -LINK_REFUND, -UNLINK_REFUND.
- Giai đoạn 1 luồng phẳng: vai trò quản trị có mọi quyền (D12); tệp luồng gán Lễ tân cho K52 đến K54 (A-37, Q-30). Danh sách người dùng để phân công do lõi cung cấp (mục 14 hợp đồng, A-57).

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `Complaint` | UPDATE (phân công) | `AssignedUserId`, `UpdatedDate`, `UpdatedUser` |
| `Complaint` | UPDATE (bắt đầu xử lý, K52) | `Status` (0 → 2), `UpdatedDate`, `UpdatedUser` |
| `Complaint` | UPDATE (đóng, K53) | `Status` (→ 1), `ResolvedNote`, `ResolvedDate`, `UpdatedDate`, `UpdatedUser`; ghi đè thêm `Description` và `ResolvedNote` bằng "ĐÃ ẨN DANH" khi có dấu hiệu khách đã ẩn danh hoá |
| `Complaint` | UPDATE (mở lại, K54) | `Status` (1 → 0), `ResolvedNote` và `ResolvedDate` về trống, `UpdatedDate`, `UpdatedUser`; giữ `AssignedUserId`, `TransactionId`, `RefundTransactionId` |
| `Complaint` | UPDATE (gắn, gỡ gắn hoàn tiền) | `RefundTransactionId` (gắn mã hoặc về trống), `UpdatedDate`, `UpdatedUser`; `Status`, `TransactionId` không đổi; không DELETE |
| `Complaint` | SELECT | Mọi cột của khiếu nại (nạp chi tiết, so sánh-rồi-ghi) |
| `ComplaintCategory` | SELECT | `Id`, `Code`, `Name`, `Status` — tên loại tra theo `Id` kể cả loại đã Ngừng sử dụng (VW-10) |
| `Reservation` | SELECT | `Id`, `HotelId`, `BookingReference`, `BookingName`, `OrdererFullName`, `Status` — hiển thị đơn và đọc lại dấu hiệu "ĐÃ ẨN DANH" khi đóng (VW-04) |
| `ReservationRoom` | SELECT | `Id`, `ReservationId`, `HotelId`, `RoomId`, `Status` — phòng-đơn của đơn, phòng hiện tại (VW-03) |
| `Room` | SELECT | `Id`, `HotelId`, `Code` — số phòng lúc ghi và phòng hiện tại (VW-07) |
| `Transaction` | SELECT | `Id`, `HotelId`, `ReservationId`, `ServiceName`, `BindingCode`, `PaymentKind`, `PostMode`, `Page`, `FolioReservationRoomId`, `Total`, `DateSystem`, `ReferentId`, `ReferentType`, `Note`, `CreatedUser` — hiển thị đền bù và hoàn tiền, danh sách hoàn tiền để gắn, nhận biết giao dịch đã huỷ (VW-05); MOD-13 không ghi bảng này |
| `CommandRequest` | SELECT / INSERT | `HotelId`, `RequestId`, `ResultCode` (`OK` hoặc `ERR-STATE`), `ReasonCode`, `ResultJson`, `CreatedDate` — tra trước khi ghi, lưu kết quả Thành công và `ERR-STATE` |
| `adm.Log` (lõi) | INSERT do lõi | `StartComplaint`, `ResolveComplaint`, `ReopenComplaint` mỗi lần một dòng; mỗi trường đổi một dòng "trường: cũ → mới" hoặc "Tên trường: đã đổi" (R-13-03-19, R-13-03-20) |

Danh sách người dùng để phân công do lõi cung cấp (không phải bảng của PMS, không có ở `sql-table/`). Chức năng không phát hay nhận sự kiện nên không cần outbox của lõi [chờ A-55].

## Giao diện
[dev duyệt 2026-11-21] (Q-67, theo mặc định: chấp nhận các điểm đề xuất và điểm chung ở decisions.md; A-81) Căn cứ: loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`detail-dialog`, `form-dialog`, `confirm` trong `fe-ui-catalog.yaml`; `ux/kinds/detail-dialog.md`, `form-dialog.md`, `confirm.md`); ô, nút lấy từ bảng Trường dữ liệu và Hành động của SRS (`04_F03_theo-doi-xu-ly`), thông điệp lấy từ SRS. **SRS chỉ mô tả bằng chữ, không có mockup**, nên bố cục chi tiết là thiết kế mới của AI (D10). Chi tiết khiếu nại thoả tiêu chí màn xem thông tin (D11: nhiều hơn 8 trường, người dùng chủ yếu đọc và đối chiếu, có dữ liệu con là phòng-đơn của đơn, đền bù và hoàn tiền, có hành động nghiệp vụ gắn bản ghi, mở từ danh sách và từ hộp ghi khiếu nại) và SRS đã có `M13-F03-VIEW`, nên đề xuất M1 dưới đây là màn xem chung của module. Lưới chọn giao dịch trong hộp chưa kiểm template của khung (`list-in-dialog` hay `child-grid`): ghi "chưa kiểm".

**Màn và luồng.** M1 Chi tiết khiếu nại (`detail-dialog`, `dialog-xl`, khuôn hồ sơ gọn), mở từ danh sách (F-13-04: bấm đúp hoặc nút `Xem chi tiết`) hoặc ngay sau khi ghi khiếu nại (F-13-01). Từ M1: `Phân công` → M2 Hộp phân công (`form-dialog`, `dialog-md`); `Bắt đầu xử lý` ghi trực tiếp, không hộp; `Đã xử lý xong` → M3 Hộp đã xử lý xong (`form-dialog`, `dialog-md`); `Mở lại` → M4 Hộp mở lại (`form-dialog`, `dialog-md`); `Gắn hoàn tiền` → M5 Hộp gắn hoàn tiền (`form-dialog`, `dialog-xl`); `Gỡ gắn hoàn tiền` → M6 Hộp gỡ gắn hoàn tiền (`confirm` có lý do, `dialog-md`). `Sửa` mở hộp của F-13-01; `Ghi đền bù`, `Gắn đền bù đã ghi`, `Gỡ gắn đền bù` mở hộp của F-13-02. Thành công thì đóng hộp con và nạp lại M1.

**M1 — Chi tiết khiếu nại (`dialog-xl`, chỉ đọc, footer chỉ nút `Đóng`).** Đầu hộp (`g-dialog-header`): tiêu đề "Khiếu nại [Id]" kèm pill Trạng thái (Mới ghi nhận, Đang xử lý, Đã xử lý xong) và pill Mức độ; nút theo điều kiện: `Lịch sử` (chuẩn khung, mở nhật ký `adm.Log` của khiếu nại), `Sửa` (khi thuộc nhóm Chưa xử lý xong), `Phân công` (khi Open hoặc InProgress), `Bắt đầu xử lý` (khi Open; khoá có chú thích "Chưa có người phụ trách, hãy phân công trước"), `Đã xử lý xong` (khi Open hoặc InProgress), `Mở lại` (khi Resolved). Tối đa 5 nút cùng lúc nên không cần menu ⋮ (D2: ngưỡng quá 5 nút); nút bước kế tiếp theo trạng thái là nút chính. Thân hộp dùng `ct-info layout="table" [bordered]` hai cột chia nhóm có tiêu đề (hộp chỉ đọc từ 10 trường):
- Nhóm **Khiếu nại**: Mã khiếu nại · Ngày ghi nhận · Loại (pill xám) · Mức độ (pill) · Trạng thái (pill) · Người ghi nhận · Mô tả (nhiều dòng, `g-col-full`, hiện nguyên "ĐÃ ẨN DANH" khi đã che).
- Nhóm **Đơn đặt phòng**: Mã đặt phòng · Trạng thái đơn (pill) · Người đặt · Tên đặt phòng · Phòng lúc ghi · Phòng hiện tại · Phòng-đơn của đơn (danh sách số phòng và trạng thái).
- Nhóm **Xử lý**: Người phụ trách ("Chưa phân công" khi trống) · Cách xử lý (nhiều dòng) · Ngày xử lý xong; hai ô cuối hiện "—" khi chưa Resolved.
- Khối **Đền bù bằng tiền** (nút và nội dung theo F-13-02 M1) và khối **Hoàn tiền sau Check-out**: giao dịch đã gắn hiện Dịch vụ · Số tiền · Folio và trang · Ngày hệ thống · Người ghi · Ghi chú, nhãn "Đã huỷ" nếu có; chưa gắn: "Chưa gắn giao dịch hoàn tiền"; nút `Gắn hoàn tiền` (khi nhóm Chưa xử lý xong và chưa có hoàn tiền hiệu lực), `Gỡ gắn hoàn tiền` (khi `RefundTransactionId` có giá trị và nhóm Chưa xử lý xong). Khiếu nại Resolved: hai khối chỉ đọc, không nút.
- Cuối hộp: dòng `g-audit-line` "Ghi lúc … bởi …; cập nhật lúc … bởi …". Đang tải: `g-skeleton`; lỗi tải: thông báo và `Thử lại`; khiếu nại không còn: "Dữ liệu không tồn tại". Giá trị rỗng hiện "—".

**M2 — Hộp phân công (`dialog-md`).** Tiêu đề "Phân công khiếu nại [Id]". Ô Người phụ trách (ô chọn người dùng của lõi, điền sẵn người hiện tại; mục "Chưa phân công" chỉ có khi Open) và nút phụ `Giao cho tôi` cạnh ô (điền ô bằng người đang đăng nhập rồi bấm `Lưu`). Nút: `Lưu` (chính; khoá khi chưa đổi gì hoặc đang xử lý), `Đóng`. Lỗi "Người phụ trách không hợp lệ" hiện `g-note` tông lỗi.

**M3 — Hộp đã xử lý xong (`dialog-md`).** Đầu thân là `g-note`: (a) tông cảnh báo "Khách của đơn đã ẩn danh hoá: mô tả khiếu nại và cách xử lý bạn nhập sẽ bị che khi đóng" khi một trong hai dấu hiệu đúng; (b) tông thông tin "Khiếu nại này chưa gắn đền bù bằng tiền; sau khi đóng chỉ ghi hoặc gắn được đền bù nếu mở lại" khi chưa có đền bù hiệu lực, kèm "Đơn có [n] giao dịch đền bù đã ghi chưa gắn khiếu nại nào; gắn trước khi đóng nếu liên quan" khi có. Ô Cách xử lý* (nhiều dòng, đếm ký tự trên 2000, dòng nhắc "Không nhập số giấy tờ của khách"). Nút: `Xác nhận` (chính; khoá khi chưa nhập, quá 2000 ký tự hoặc đang xử lý), `Đóng`. Lỗi dưới ô: "Bạn chưa nhập cách xử lý", "Cách xử lý không quá 2000 ký tự".

**M4 — Hộp mở lại (`dialog-md`).** Tiêu đề "Mở lại khiếu nại [Id]". `g-note` hậu quả: "Cách xử lý và ngày xử lý xong hiện có sẽ bị xoá; nhật ký chỉ ghi lý do mở lại". Ô Lý do mở lại* (nhiều dòng, đếm ký tự trên 500, dòng nhắc "Không nhập số giấy tờ của khách"). Nút: `Xác nhận` (chính; khoá khi trống, quá 500 ký tự hoặc đang xử lý), `Đóng`. Lỗi: "Bạn chưa nhập lý do mở lại", "Lý do mở lại không quá 500 ký tự".

**M5 — Hộp gắn hoàn tiền (`dialog-xl`).** Tiêu đề "Gắn hoàn tiền vào khiếu nại [Id]". Lưới chọn MỘT dòng (cột chọn kiểu radio, cột STT đầu): STT · Ngày hệ thống · Dịch vụ · Số tiền · Folio và trang · Ghi chú · Người ghi (≤ 8 cột), sắp theo ngày hệ thống giảm dần; lưới con ít dòng nên không có hàng tìm ở cột. Rỗng: "Đơn chưa có giao dịch hoàn tiền để gắn"; lỗi tải: `Thử lại`. Nút: `Xác nhận gắn hoàn tiền` (chính; khoá khi chưa chọn dòng hoặc đang xử lý), `Đóng`; không có hộp xác nhận thứ hai (đúng LF-M13-03).

**M6 — Hộp gỡ gắn hoàn tiền (`confirm` có lý do, `dialog-md`, `confirmWithNote` của lõi).** Hậu quả đứng đầu: "Bạn có muốn gỡ gắn hoàn tiền khỏi khiếu nại này không? Giao dịch hoàn tiền vẫn còn ở Folio"; khung đối tượng `facts` (`ct-info table bordered`): Khiếu nại · Giao dịch đang gắn · Số tiền · Trạng thái (nhãn "Đã huỷ" nếu có); ô ghi chú BẮT BUỘC (1 đến 500 ký tự) dùng làm Lý do gỡ gắn; nút `Gỡ gắn` (chính; khoá khi trống, quá 500 ký tự hoặc đang xử lý) / `Hủy`. API chạy trong hộp; thất bại thì giữ hộp và lý do đã gõ.

**Hình phác (M1).**
```
 Khiếu nại 12  [Đang xử lý] [Cao]        [Lịch sử] [Sửa] [Phân công] [Đã xử lý xong]
 ┌ Khiếu nại ─────────────────────────────┬────────────────────────────────┐
 │ Mã khiếu nại   12                       │ Ngày ghi nhận   21/11/2026     │
 │ Loại           Ồn ào                    │ Người ghi nhận  letan01        │
 │ Mô tả          Phòng bên cạnh ồn sau 23:00                              │
 ├ Đơn đặt phòng ─────────────────────────┼────────────────────────────────┤
 │ Mã đặt phòng   BK-2026-00012            │ Trạng thái đơn  Checkin        │
 │ Người đặt      Lê Văn B                 │ Tên đặt phòng   Đoàn ABC       │
 │ Phòng lúc ghi  305                      │ Phòng hiện tại  410            │
 ├ Xử lý ─────────────────────────────────┼────────────────────────────────┤
 │ Người phụ trách  Nguyễn Thị C           │ Ngày xử lý xong —              │
 └────────────────────────────────────────┴────────────────────────────────┘
 Đền bù bằng tiền            Chưa có đền bù bằng tiền      [Ghi đền bù] [Gắn đền bù đã ghi]
 Hoàn tiền sau Check-out     Chưa gắn giao dịch hoàn tiền  [Gắn hoàn tiền]
 Ghi lúc 21/11/2026 22:10 bởi letan01                                    [Đóng]
```

**Điểm cần dev quyết** (dev đã duyệt cả bảng theo mặc định 2026-11-21, A-81)
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-13-03-1 | Chi tiết là hộp `dialog-xl` khuôn hồ sơ gọn (`ct-info table bordered`, footer chỉ `Đóng`); đủ cho mười lăm trường và hai khối con | `dialog-fullscreen` kiểu trang (cột trái hồ sơ, cột phải tab Đền bù và Hoàn tiền): rộng hơn khi sau này thêm dòng thời gian; hộp fullscreen không có footer, mọi nút ở đầu hộp |
| UI-13-03-2 | Năm nút ở đầu hộp theo điều kiện (Lịch sử, Sửa, Phân công, Bắt đầu xử lý, Đã xử lý xong hoặc Mở lại), tối đa 5 cùng lúc nên không cần menu ⋮; nút bước kế tiếp là nút chính | Nút chính đổi theo trạng thái, các nút còn lại vào menu ⋮: gọn hơn, thêm một thao tác mở menu |
| UI-13-03-3 | `Bắt đầu xử lý` ghi trực tiếp, không hộp xác nhận (đúng SRS: không hộp thoại) | Thêm `confirm` cỡ `sm` "Chuyển khiếu nại sang Đang xử lý?": chắc tay hơn, thêm một bước cho thao tác không phá huỷ |
| UI-13-03-4 | `Giao cho tôi` là nút phụ trong hộp phân công (điền ô rồi `Lưu`, đúng SRS "bấm Giao cho tôi, bấm Lưu") | Nút `Giao cho tôi` ở đầu hộp chi tiết ghi ngay một cú bấm (cùng mã `M13-F03-ASSIGN`): nhanh hơn, ngoài SRS |
| UI-13-03-5 | Các dòng nhắc ở hộp đóng hiện bằng `g-note` đầu thân hộp; dòng nhắc đền bù và dòng nhắc ẩn danh hoá là hai note riêng | Gộp thành một note nhiều dòng: gọn hơn, khó thấy dòng ẩn danh hoá |
| UI-13-03-6 | Nút `Gắn hoàn tiền` và `Gỡ gắn hoàn tiền` nằm TRONG khối Hoàn tiền (như UI-13-02-2; chưa có tiền lệ trong `detail-dialog.md`) | Đưa vào menu ⋮ ở đầu hộp: đúng khung hơn, xa dữ liệu liên quan |
| UI-13-03-7 | Gỡ gắn hoàn tiền dùng `confirmWithNote` của lõi (nhãn ô "Ghi chú", nút phụ "Hủy" viết cứng, lệch chữ "Lý do gỡ gắn" của SRS) | Hộp tự dựng theo `fe-patterns` §B18 với nhãn "Lý do gỡ gắn": đúng chữ SRS, thêm một component |
| UI-13-03-8 | Lịch sử là nút `Lịch sử` chuẩn khung ở đầu hộp (nhật ký `adm.Log`), KHÔNG có tab riêng; nhật ký không chứa nội dung `Description` và `ResolvedNote` (chỉ "đã đổi") nên người xem không thấy nội dung cũ | Thêm "Dòng thời gian" nghiệp vụ riêng của khiếu nại (ghi, phân công, đóng, mở lại): ngoài SRS, cần endpoint và dữ liệu thêm |
| UI-13-03-9 | Hiển thị nguyên chữ "ĐÃ ẨN DANH" ở Mô tả, Cách xử lý và Người đặt khi đã che, không thêm biểu tượng hay chú thích | Thêm pill "Đã ẩn danh hoá" cạnh trường bị che: dễ hiểu hơn, cần cờ máy chủ trả về (hợp đồng không thêm cột cờ) |

## Còn mở
- Giao diện: dev đã duyệt theo mặc định ngày 2026-11-21 (A-81) theo A-81 (mặc định ở bảng "Điểm cần dev quyết"); chưa duyệt thì AI không tự chốt các điểm giao diện còn mở.
- OQ-M13-009 (mở, chờ pháp chế PC-4 và lõi CO-2, CO-3): có che cả `ResolvedNote` nhập khi đóng và có kiểm cả khách của phòng-đơn (không chỉ người đặt) không; cách che và phạm vi. Mặc định đang dùng: đóng khiếu nại mà họ tên người đặt đọc qua VW-04 hoặc `Description` đã là "ĐÃ ẨN DANH" thì ghi đè luôn `Description` và `ResolvedNote`; mở lại chỉ ghi lý do mở lại và việc hai cột đã bị xoá, không chép nội dung cũ; MOD-13 không truyền nội dung hai cột cho lõi; việc lõi tự chép giá trị cũ (nếu có) là ngoại lệ chờ PC-4.
- OQ-M13-025 (mở): dòng nhắc "không nhập số giấy tờ" ở ô cách xử lý và lý do mở lại (từ khoá NÊN). Mặc định: giữ dòng nhắc, hệ thống không dò và không từ chối.
- Lệch tệp luồng và SRS (không sửa ở đây): tệp luồng gom K52 `KN.Mo` → `KN.DangXuLy` thành MỘT key "nhận xử lý và chỉ định người phụ trách" còn SRS tách `M13-F03-ASSIGN` (không đổi trạng thái, dùng được cả khi InProgress để đổi người) và `M13-F03-START` (cần có người phụ trách). Tệp này coi phân công là thao tác con của K52 (A-38) và chỉ ghi dòng nhật ký trường cho phân công, hành động `StartComplaint` chỉ ghi khi đổi sang `KN.DangXuLy` [AI đề xuất]; dev quyết có ghi `StartComplaint` cho cả lần đổi người phụ trách không.
- Gắn và gỡ gắn hoàn tiền không có giá trị `EProcessLogAction` ở §3 (A-18, A-38) trong khi gỡ gắn là hành động nhạy cảm (lý do bắt buộc, nhật ký trước và sau); tệp này ghi nhật ký trường `RefundTransactionId` qua `adm.Log`. Dev quyết có thêm giá trị `EProcessLogAction` cho gắn và gỡ gắn không (nếu thêm thì sửa tệp luồng và `enums.md` trước).
- Lý do mở lại và lý do gỡ gắn là chữ nhân viên nhập, ghi nguyên văn vào `adm.Log` (SRS BR-M13-005) trong khi nhật ký không xoá và không che; chữ này có thể chứa dữ liệu cá nhân. SRS chỉ đặt dòng nhắc cho lý do mở lại (BR-M13-014); chờ pháp chế (PC-4) quyết có áp quy tắc "đã đổi" hay dòng nhắc cho lý do gỡ gắn không. Mặc định: ghi nguyên văn, có dòng nhắc [AI đề xuất].
- Danh sách người dùng của lõi để phân công theo khách sạn phụ thuộc API tra người dùng theo đơn vị (CO-4) mà A-57 ghi "chưa kiểm ở lõi"; luồng phẳng giai đoạn 1 gồm mọi người dùng nên chưa chặn.
- Tác nhân: SRS cho Lễ tân và Quản lý cùng dùng mọi mã hành động; tệp luồng chốt `LE_TAN` cho K52 đến K54 (A-37, A-37).
- Tên quyền `Complaint/Detail`, `Complaint/Assign`, `Complaint/LinkRefund`, `Complaint/UnlinkRefund` chỉ là gợi ý [AI đề xuất], chốt ở GĐ 6.
