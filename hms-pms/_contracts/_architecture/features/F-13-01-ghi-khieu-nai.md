---
id: F-13-01
name: Ghi khiếu nại
module: ComplaintCompensation
module_no: 13
actor: LE_TAN — Lễ tân
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §2.7 §3 K51 K56, doc/modules/MOD-13_khieu-nai-den-bu/04_F01_ghi-khieu-nai.md, doc/modules/MOD-13_khieu-nai-den-bu/01_quy-tac-chung.md, doc/modules/MOD-13_khieu-nai-den-bu/05_du-lieu.md, doc/modules/MOD-13_khieu-nai-den-bu/06_tich-hop.md, doc/modules/MOD-13_khieu-nai-den-bu/07_nghiem-thu_F01.md, A-09, A-10, A-18, A-37, A-38, A-39, A-55, A-58, A-59, A-60, A-62, A-67, A-97, Q-30, Q-62, Q-66, DC-08, DC-10, GATE-11, EV-15, EV-24, OQ-M13-009, OQ-M13-021, OQ-M13-025, OQ-M13-026]
tables:
  - sql-table/Complaint.sql | doc-ghi
  - sql-table/ComplaintCategory.sql | chi-doc
  - sql-table/Reservation.sql | chi-doc
  - sql-table/ReservationRoom.sql | chi-doc
  - sql-table/ReservationRoomCustomer.sql | chi-doc
  - sql-table/Room.sql | chi-doc
  - sql-table/TimeSystem.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
  - sql-table/CommandRequest.sql | doc-ghi
enums: [EComplaintSeverity, EComplaintStatus, EProcessLogAction, EReservationRoomStatus]
open: []
---

# F-13-01 — Ghi khiếu nại

## Mục tiêu
Ghi nhận khiếu nại của khách gắn với MỘT đơn đặt phòng của khách sạn đang mở, kèm loại khiếu nại, mức độ, phòng liên quan (tuỳ chọn) và mô tả; sửa nội dung khi khiếu nại còn thuộc nhóm Chưa xử lý xong. Khiếu nại chỉ để ghi nhớ sự việc, không bắt buộc trước khi đền bù (D43). Chức năng cũng gồm hai phần do hệ thống làm: trả lời kiểm tra của cổng GATE-11 (cảnh báo khi khách sắp bị ẩn danh hoá hoặc gộp mà còn khiếu nại chưa đóng) và nhận sự kiện EV-24 để ghi đè mô tả khiếu nại của khách đã ẩn danh hoá.

Chức năng này là chức năng của hai key ở luồng 7 (tệp luồng `16_NEW_BusinessFlow.md` mục 2.7 và §3):

| Key | Tác nhân | Tên | Hành động nhật ký | Trạng thái (từ → sang) | Quyền ở tệp luồng |
|---|---|---|---|---|---|
| **K51** | `LE_TAN` | Ghi khiếu nại (chọn loại khiếu nại và đơn) | `CreateComplaint` | — → `KN.Mo` | `Complaint/Create` |
| **K56** | Hệ thống | Che mô tả khiếu nại của khách đã ẩn danh hoá, kể cả khiếu nại chưa đóng (nhận EV-24) | — (tệp luồng không ghi giá trị `EProcessLogAction`) | `KN.Mo, KN.DangXuLy, KN.DaXong` → giữ | — (hệ thống, không quyền) |

Sửa khiếu nại (`M13-F01-EDIT`) không đổi trạng thái nên không là key (A-18). Kiểm tra GATE-11 chỉ đọc, không phải key. Tình trạng K56 ở tệp luồng là `he-thong`.

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO; quyền theo `Controller/Action` ở SSO, giai đoạn 1 luồng phẳng nên vai trò quản trị có mọi quyền (A-09, D12). SRS cho Lễ tân và Quản lý cùng dùng mọi mã hành động của module; tệp luồng gán K51 cho Lễ tân (A-37, Q-30).
- Khách sạn đang mở (A-10) đã có ít nhất một đơn đặt phòng để gắn (MOD-06).
- Khách sạn đang mở có ít nhất một loại khiếu nại đang Sử dụng (MOD-01; danh mục riêng theo khách sạn, A-97); chưa có thì không ghi được (R-13-01-8).
- Đọc được ngày hệ thống của khách sạn qua VW-01 (MOD-11) để điền `DateSystem`; chưa có ngày hệ thống vẫn ghi được (R-13-01-14).
- Phần hệ thống: MOD-03 đã đăng ký kiểm GATE-11 và phát EV-24; nhận EV-24 dùng hàng đợi sự kiện của lõi [chờ A-55].

## Luồng chính
**Ghi khiếu nại — key K51 `CreateComplaint` (— → `KN.Mo`)** (M13-F01-ADD)
1. Người dùng bấm Ghi khiếu nại ở danh sách (F-13-04): hộp thoại mở trống, trạng thái hiển thị "Mới ghi nhận"; giao diện sinh MỘT `RequestId` cho ý định này và giữ khi bấm lại, gửi lại hoặc tải lại.
2. Người dùng gõ chuỗi vào ô tìm đơn rồi chọn một đơn: hệ thống đọc VW-04 và VW-03 theo R-13-01-5; khi chọn đơn, đọc VW-03 lọc `ReservationId` để lấy các phòng-đơn của đơn; hộp hiện mã đặt phòng, trạng thái đơn, người đặt, tên đặt phòng và danh sách phòng-đơn. Không có kết quả: "Không tìm thấy đơn trong khách sạn này".
3. Người dùng chọn loại khiếu nại (chỉ loại đang Sử dụng), mức độ, tuỳ chọn phòng liên quan, nhập mô tả; biểu tượng hợp lệ báo đủ hoặc thiếu; nút Lưu khoá khi chưa hợp lệ.
4. Bấm Lưu: lệnh mang `RequestId`. Máy chủ tra `RequestId` ở `CommandRequest` trước; kiểm `HotelId` của đơn bằng `HotelId` của lệnh, loại đang Sử dụng, phòng-đơn thuộc đơn, mức độ và mô tả hợp lệ; kiểm trùng mềm (R-13-01-15).
5. Có khiếu nại cùng loại chưa xử lý xong của đơn và lệnh chưa mang cờ xác nhận trùng: không ghi, trả cảnh báo "Đơn này đã có khiếu nại cùng loại chưa xử lý xong: mã [Id]"; người dùng bấm Vẫn ghi thì lệnh được gửi lại cùng `RequestId` kèm cờ xác nhận trùng.
6. Hợp lệ, trong MỘT giao dịch cơ sở dữ liệu: ghi `Complaint` với `Status` Open, `CreatedDate`, `CreatedUser`; điền `RoomId` từ phòng của phòng-đơn liên quan (R-13-01-13) và `DateSystem` đọc qua VW-01 (R-13-01-14); ghi EV-15 vào hàng đợi sự kiện (R-13-01-16); lõi ghi nhật ký (R-13-01-26); lưu kết quả Thành công theo `RequestId`.
7. Đóng hộp thêm và mở chi tiết khiếu nại vừa ghi (F-13-03) để phân công hoặc ghi đền bù (F-13-02).

**Sửa khiếu nại** (M13-F01-EDIT, không phải key)
1. Người dùng bấm Sửa trong chi tiết khiếu nại: hệ thống nạp lại khiếu nại theo `Id`; không còn thì "Dữ liệu không tồn tại"; `Status` Resolved thì không mở hộp thoại.
2. Đổi trường rồi bấm Lưu: lệnh mang `RequestId` sinh lúc mở hộp sửa cùng `Status` và `UpdatedDate` (hoặc `CreatedDate` khi chưa sửa lần nào) mà giao diện đã thấy.
3. Máy chủ kiểm theo R-13-01-7 đến R-13-01-11 và R-13-01-18, điền lại `RoomId` nếu `ReservationRoomId` đổi, ghi so sánh-rồi-ghi, điền `UpdatedDate`, `UpdatedUser`; lõi ghi nhật ký; KHÔNG phát EV-15.

**Trả lời kiểm tra GATE-11** (hệ thống, chỉ đọc)
1. Khi MOD-03 ẩn danh hoá hoặc gộp khách (XF-24 bước 2, XF-29 bước 2), cổng GATE-11 gọi kiểm tra của MOD-13 kèm mã khách, `HotelId` của khách và `Operation`.
2. MOD-13 đọc HẾT các trang (100 dòng mỗi trang) của VW-04 lọc `OrdererCustomerId` và của VW-21 lọc `CustomerId`, hợp thành tập mã đơn; chia nhóm tối đa 100 mã, tìm khiếu nại thuộc nhóm Chưa xử lý xong có `ReservationId` thuộc từng nhóm; đọc mã đặt phòng của các đơn đó bằng VW-04 theo danh sách mã đơn.
3. Mỗi khiếu nại tìm được là một vướng mức Cảnh báo `KHIEU_NAI_CHUA_DONG`; quá CF-12 giây thì dừng đọc và trả các vướng đã tìm được kèm cờ cắt "danh sách có thể chưa đủ".

**Che mô tả khi nhận EV-24 — key K56 (`KN.Mo, KN.DangXuLy, KN.DaXong` → giữ)** (hệ thống, không có nút)
1. MOD-03 ẩn danh hoá khách thành công và ghi EV-24 (phong bì mang `HotelId` của khách) vào hàng đợi sự kiện; sự kiện giao ít nhất một lần, không đồng bộ.
2. MOD-13 nhận EV-24, bỏ qua nếu `EventId` đã xử lý; kiểm phong bì (R-13-01-37); đọc HẾT các trang VW-04 lọc `OrdererCustomerId` và VW-21 lọc `CustomerId` theo mã khách kèm `HotelId` của phong bì, hợp và bỏ trùng.
3. Chia tập mã đơn thành nhóm tối đa 100 mã; mỗi nhóm một truy vấn `Complaint` có `ReservationId` thuộc nhóm và `HotelId` của phong bì, ở mọi `Status`.
4. Mỗi khiếu nại tìm được được ghi đè trong một giao dịch riêng: khoá dòng `Complaint`, đọc lại `Status` dưới khoá, rồi ghi đè theo `Status` đọc được (R-13-01-33, R-13-01-34); đọc lỗi giữa chừng thì không đánh dấu `EventId` đã xử lý và sự kiện được giao lại.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-13-01-1 | Chức năng chỉ xử lý khách sạn đang mở: mọi lệnh và truy vấn mang `HotelId`; `Complaint.HotelId` bằng `HotelId` của đơn được gắn và KHÔNG đổi sau khi tạo; máy chủ đối chiếu `HotelId` của lệnh với `HotelId` của khiếu nại, đơn, phòng-đơn và loại, sai thì từ chối và không ghi gì, kể cả gọi thẳng API. Đơn không thuộc khách sạn đang mở hoặc không tồn tại: "Không tìm thấy đơn trong khách sạn này". | BR-M13-001, A-10, A-97, INV-05, INV-16, DC-02 |
| R-13-01-2 | Chức năng thuộc hai key: K51 `CreateComplaint` (tác nhân `LE_TAN`, — → `KN.Mo`, quyền `Complaint/Create`) và K56 (tác nhân Hệ thống, `KN.Mo, KN.DangXuLy, KN.DaXong` → giữ, hành động nhật ký `—`, không quyền, tình trạng `he-thong`). Mỗi lần thêm khiếu nại thành công ghi nhật ký với đúng hành động `CreateComplaint`. Sửa khiếu nại và kiểm tra GATE-11 không là key. | 16_NEW_BusinessFlow §3, A-18, A-37, A-39 |
| R-13-01-3 | Khi thêm, người dùng PHẢI nhập đơn, loại, mức độ và mô tả; thiếu một trường thì nút Lưu khoá và lệnh gọi thẳng bị từ chối. Hệ thống đặt `Status` Open (0) và `HotelId` bằng `HotelId` của đơn; `ReservationRoomId` tuỳ chọn; `RoomId` và `DateSystem` do hệ thống điền; `AssignedUserId`, `TransactionId`, `RefundTransactionId`, `ResolvedNote`, `ResolvedDate` để trống. | BR-M13-016, DB Phần B.10 |
| R-13-01-4 | Khiếu nại gắn với đúng một đơn của khách sạn đang mở (`ReservationId` bắt buộc), đơn ở MỌI trạng thái (Booked, Checkin, Checkout, Cancel, NoShow). Không có khiếu nại không gắn đơn. Trạng thái phòng-đơn đọc theo nhóm của SM-01 (Giữ chỗ, Đang ở, Cuối); gặp giá trị chưa khai nhóm thì từ chối an toàn. | BR-M13-012, INV-16, SM-01, CR-11 |
| R-13-01-5 | Ô tìm đơn chỉ chạy khi chuỗi nhập từ 2 ký tự trở lên, khớp không phân biệt hoa thường, mỗi lần chạy đọc TỐI ĐA bốn lần, không phụ thuộc số đơn khớp: (1) VW-04 với tham số `BookingReference` chứa chuỗi; (2) VW-04 với từ khoá khớp `BookingName` hoặc họ tên người đặt (hai tham số riêng, MOD-13 gửi cùng chuỗi cho cả hai); (3) VW-03 với từ khoá số phòng (từ khoá này cũng khớp tên khách đại diện nên đơn khớp theo tên khách đại diện cũng hiện); (4) VW-04 với danh sách `ReservationId` (tối đa 100) của ba lần trước để có mã đặt phòng, tên đặt phòng, người đặt, trạng thái đơn. | BR-M13-017, VW-03, VW-04, OQ-M13-019 (đã đóng), D89 |
| R-13-01-6 | Kết quả ô tìm đơn: hợp các tập đơn, bỏ trùng, chỉ giữ đơn của khách sạn đang mở, sắp theo `BookingReference` giảm dần, hiện tối đa 20 đơn; hợp quá 20 đơn, hoặc một trong ba nguồn còn trang sau trang đầu (100 dòng), thì hiện dòng nhắc "Có nhiều hơn 20 đơn, hãy nhập chuỗi tìm cụ thể hơn". Ô tìm đơn chỉ đọc, không cần quyền ghi. | BR-M13-017, OQ-M13-010 (đã đóng), DC-14 |
| R-13-01-7 | Loại khiếu nại PHẢI chọn từ danh sách loại đang Sử dụng của khách sạn đang mở (VW-10; loại cùng `HotelId` với khiếu nại, A-97). Khi sửa mà không đổi loại thì lưu được dù loại đó đã Ngừng sử dụng sau lần ghi trước và tên loại vẫn hiển thị đúng (tra theo `Id`); chọn sang loại khác thì loại mới PHẢI đang Sử dụng, loại không tồn tại hoặc đã Ngừng sử dụng bị từ chối với "Loại khiếu nại không còn được sử dụng". | BR-M13-018, VW-10, XF-16 bước 1, A-97 |
| R-13-01-8 | Khách sạn đang mở chưa có loại khiếu nại nào đang Sử dụng (danh mục theo khách sạn, không có dữ liệu khởi tạo; khách sạn mới có danh mục trống): danh sách loại trống, hộp hiện "Chưa có loại khiếu nại đang sử dụng, hãy thêm loại ở danh mục Loại khiếu nại trước", nút Lưu khoá và lệnh gọi thẳng bị từ chối; chỉ chặn việc ghi khiếu nại của khách sạn đó. | BR-M13-018, XF-16 bước 1, A-58, A-97 [AI đề xuất câu chữ "danh mục Loại khiếu nại"] |
| R-13-01-9 | `Severity` là bắt buộc, giá trị 0 Thấp, 1 Trung bình, 2 Cao; không có mặc định, người dùng chọn khi ghi. Lệnh gọi thẳng với giá trị ngoài 0 đến 2 bị từ chối với "Mức độ không hợp lệ". | BR-M13-008, EComplaintSeverity |
| R-13-01-10 | `ReservationRoomId` không bắt buộc; có giá trị thì PHẢI là phòng-đơn của chính đơn đã chọn, cùng `HotelId`, ở mọi trạng thái; sai thì từ chối với "Phòng liên quan không thuộc đơn đã chọn"; trống nghĩa là khiếu nại chung của đơn. | BR-M13-019, INV-16, CR-01 |
| R-13-01-11 | `Description` PHẢI có từ 1 đến 2000 ký tự sau khi bỏ khoảng trắng đầu và cuối; máy chủ lưu bản đã bỏ khoảng trắng. Trống hoặc chỉ có khoảng trắng: "Bạn chưa nhập mô tả khiếu nại"; quá 2000 ký tự: giao diện khoá nút Lưu và lệnh gọi thẳng bị từ chối với "Mô tả không quá 2000 ký tự". Ràng buộc `CK_Complaint_Description` của CSDL là lưới an toàn. | BR-M13-020, Complaint.sql, Q-66 |
| R-13-01-12 | Ô mô tả hiện dòng nhắc "Không nhập số giấy tờ của khách" (từ khoá NÊN): hệ thống không dò nội dung và không từ chối khi nhập; số giấy tờ lưu nguyên văn ở hồ sơ khách (MOD-03), văn bản tự do của khiếu nại không phải nơi lưu số giấy tờ, số gõ vào đây bị ghi đè khi khách của khiếu nại bị ẩn danh hoá (R-13-01-33). `Description` là nội bộ, không công bố qua VW-16. | BR-M13-014, OQ-M13-025, GAP-23, D90 |
| R-13-01-13 | `Complaint.RoomId` là "Phòng lúc ghi", không có ô nhập, nội bộ, không công bố qua VW-16. Khi lệnh thêm hoặc sửa mang `ReservationRoomId` có giá trị, máy chủ đọc `RoomId` của phòng-đơn đó qua VW-03 và ghi vào `Complaint.RoomId`; phòng-đơn chưa gán phòng thì trống; `ReservationRoomId` trống thì `RoomId` trống. Khi sửa chỉ điền lại nếu `ReservationRoomId` đổi (chọn phòng-đơn khác, bỏ chọn, hoặc bị đặt về trống do đổi đơn); phòng-đơn đổi phòng về sau (MOD-06) KHÔNG đổi `RoomId` của khiếu nại. `RoomId` cùng `HotelId` với khiếu nại; PMS không có khoá ngoại vật lý (A-60), nên hàm đếm tham chiếu của phòng (DC-12) tính khiếu nại qua danh sách tham chiếu logic (bảng, cột) do nền tảng đăng ký: cặp (`Complaint`, `RoomId`) nằm trong danh sách đó. | BR-M13-060, CR-01, DC-12, INV-16, CK_Complaint_RoomId, A-60; cách nêu tham chiếu logic [AI đề xuất, C6, Q-73] |
| R-13-01-14 | `Complaint.DateSystem` là ngày hệ thống lúc ghi: khi thêm, máy chủ đọc ngày hệ thống qua VW-01 trong cùng giao dịch ghi `Complaint`; giao diện không gửi ngày này, không có ô nhập, không có ngày mong đợi: ghi khiếu nại không lấy khoá `TimeSystem` và không có `ERR-DAY`. Khách sạn chưa có ngày hệ thống thì `DateSystem` trống và vẫn ghi được. Sửa, phân công, đổi trạng thái, gắn và gỡ gắn KHÔNG đổi `DateSystem`; sai lệch tối đa một ngày quanh lúc Đóng ngày được chấp nhận. Bộ lọc ngày của danh sách vẫn theo ngày ghi nhận của `CreatedDate` (F-13-04). | BR-M13-061, DC-01, VW-01, VW-16, R9-13-07 |
| R-13-01-15 | Khi thêm khiếu nại, nếu đơn đã có khiếu nại CÙNG LOẠI thuộc nhóm Chưa xử lý xong và lệnh chưa mang cờ xác nhận trùng thì máy chủ KHÔNG ghi và trả cảnh báo mềm "Đơn này đã có khiếu nại cùng loại chưa xử lý xong: mã [Id]" ([Id] là mã nhỏ nhất trong các khiếu nại đó); bấm Vẫn ghi thì giao diện gửi lại lệnh cùng `RequestId` (cảnh báo không lưu theo `RequestId`) và cờ xác nhận trùng true, máy chủ ghi không cảnh báo nữa. Cờ chỉ là đầu vào của lệnh, không lưu ở `Complaint`. Khiếu nại cùng loại đã Resolved không tính; hai khiếu nại cùng loại của cùng đơn vẫn hợp lệ (hai sự việc). Hai lệnh khác `RequestId` chạy đúng cùng lúc có thể cùng qua kiểm này và tạo hai khiếu nại; không khoá theo đơn. [CẦN XÁC NHẬN: OQ-M13-021] | BR-M13-062, OQ-M13-021, BR-M13-002, DC-08 |
| R-13-01-16 | Khi thêm thành công, trong cùng giao dịch với việc ghi `Complaint`, hệ thống ghi sự kiện EV-15 (Khiếu nại được ghi nhận) vào hàng đợi sự kiện, không đồng bộ; phát sự kiện qua outbox của lõi [chờ A-55]. Chưa có module nhận (EP-04) nên dòng được ghi với trạng thái đã giao ngay khi ghi: không tính vào DC-18 và không làm kiểm NA-33 của Đóng ngày báo `SU_KIEN_CHUA_GIAO`. Phong bì theo DC-10 mang `HotelId` của khiếu nại và mã đối tượng `Complaint.Id`; payload gồm mã khiếu nại, `ComplaintCategoryId`, `ReservationId`, chỉ thêm trường về sau. Sửa, phân công, đổi trạng thái, ghi đền bù, gắn và gỡ gắn KHÔNG phát EV-15. | BR-M13-021, EV-15, DC-10, DC-18, NA-33, CR-12, EP-04, A-55 |
| R-13-01-17 | Sửa chỉ khi `Status` thuộc nhóm Chưa xử lý xong (Open, InProgress). Cột sửa được ở chức năng này: `ReservationId` (theo R-13-01-18), `ReservationRoomId`, `ComplaintCategoryId`, `Severity`, `Description`. `HotelId`, `Status`, `AssignedUserId`, `TransactionId`, `RefundTransactionId`, `ResolvedNote`, `ResolvedDate`, `DateSystem` KHÔNG sửa ở đây (đổi qua F-13-02 và F-13-03). Khiếu nại Resolved: nút Sửa ẩn, lệnh gọi thẳng bị từ chối với `ERR-STATE`. | BR-M13-022, BR-M13-007 |
| R-13-01-18 | Đổi đơn khi sửa chỉ được khi `TransactionId` và `RefundTransactionId` đều trống, kể cả khi đền bù hoặc hoàn tiền đã gắn từng bị huỷ (cột vẫn có giá trị); đơn mới PHẢI cùng `HotelId`. Nếu `ReservationRoomId` hiện có không thuộc đơn mới thì hệ thống đặt nó và `RoomId` về trống. Một trong hai cột có giá trị thì ô đơn khoá; sau khi gỡ gắn làm cả hai trống thì ô đơn mở lại. | BR-M13-023, INV-16, BR-M13-063, BR-M13-064 |
| R-13-01-19 | Mọi lệnh sửa nêu `Status` và `UpdatedDate` mà giao diện đã thấy (`CreatedDate` khi khiếu nại chưa sửa lần nào) và ghi theo so sánh-rồi-ghi; lệch thì `ERR-STATE` và không ghi gì; hai người cùng sửa một khiếu nại thì một người thành công, người còn lại nhận `ERR-STATE`. | BR-M13-003 |
| R-13-01-20 | `RequestId` do giao diện sinh MỘT lần cho mỗi ý định thao tác (mở hộp thêm hoặc sửa), giữ nguyên khi bấm lại, gửi lại hoặc tải lại, sinh mới chỉ sau kết quả Thành công, sau `ERR-STATE` hoặc khi bắt đầu thao tác khác. Máy chủ chỉ lưu kết quả Thành công và `ERR-STATE` theo (`HotelId`, `RequestId`) ở `CommandRequest`: gửi lại cùng cặp trả kết quả lần đầu kèm `ERR-DUP`, không ghi lần hai, kể cả khi lần đầu đã commit rồi mất kết nối (tra `RequestId` TRƯỚC khi so trạng thái); mọi kết quả từ chối khác không lưu nên bấm lại vẫn chạy được. Hai hộp thoại mở riêng là hai ý định với hai `RequestId`: lệnh sửa được BR-M13-003 bảo vệ, lệnh thêm có cảnh báo trùng mềm. | BR-M13-002, DC-08, INV-19, CommandRequest.sql |
| R-13-01-21 | Hai thông điệp xung đột của chức năng này: `ERR-STATE` "Khiếu nại đã thay đổi so với lúc bạn mở, vui lòng tải lại rồi làm lại." và `ERR-DUP` "Lệnh này đã được xử lý ở lần gửi trước, kết quả lần đó được giữ nguyên." Không có trạng thái ghi một phần: lệnh gặp xung đột thì không ghi gì. Lệnh thêm và sửa không lấy khoá `TimeSystem` hay `Room` nên không nhận `ERR-BUSY` hay `ERR-DAY`. | BR-M13-004, BR-M13-061, BR-M13-066 |
| R-13-01-22 | KHÔNG có nút, lệnh hay API xoá khiếu nại: khiếu nại kết thúc ở trạng thái Resolved và được giữ làm lịch sử chất lượng dịch vụ. Không có hàng loạt, không xuất file, không in. | BR-M13-006, 00_index "Không làm" |
| R-13-01-23 | Bốn cột kiểm toán: `CreatedDate`, `CreatedUser` tự điền khi tạo; `UpdatedDate`, `UpdatedUser` để trống cho tới lần ghi đầu tiên sau khi tạo, từ đó tự điền ở mỗi lần ghi; người dùng không nhập. `CreatedUser` và `UpdatedUser` là mã người dùng của lõi. Bảng không có dữ liệu khởi tạo nên không có dòng `CreatedUser` = 0. | BR-M13-009, DC-07, A-59 |
| R-13-01-24 | Mọi so sánh ngày giờ dùng đồng hồ giờ Việt Nam UTC+7. "Ngày ghi nhận" của khiếu nại là ngày theo UTC+7 của `CreatedDate`, không phải ngày hệ thống. | BR-M13-010, DC-01, INV-04 |
| R-13-01-25 | MOD-13 chỉ ghi bảng `Complaint` và sự kiện EV-15; dữ liệu của module khác chỉ đọc qua khung nhìn: loại qua VW-10, đơn qua VW-04, phòng-đơn qua VW-03, số phòng qua VW-07, khách theo phòng-đơn qua VW-21, ngày hệ thống qua VW-01; KHÔNG đọc hồ sơ khách (VW-09), chỉ hiển thị người đặt và tên đặt phòng do VW-04 trả. MOD-13 KHÔNG ghi `Transaction` hay `TransactionItem`. | BR-M13-011, BR-M13-013, INV-01 |
| R-13-01-26 | Nhật ký ghi vào `adm.Log` của lõi, cùng giao dịch với dữ liệu nghiệp vụ, kèm người thực hiện (DC-07), thời điểm và `HotelId` (`DepartmentId` là khách sạn): thêm khiếu nại MỘT dòng thao tác `CreateComplaint` (`ObjectType` / `ObjectId` = chức năng / mã khiếu nại); sửa MỘT dòng mỗi trường đổi, `Action` = "trường: cũ → mới" cho `ComplaintCategoryId`, `Severity`, `ReservationId`, `ReservationRoomId`; không có bảng `AuditLog`. Nhật ký của lõi không xoá và không che. | BR-M13-005, A-67, DC-07, INV-14, D32 |
| R-13-01-27 | Dữ liệu cá nhân trong nhật ký: `Description` có thể chứa tên, số điện thoại hay giấy tờ của khách và `adm.Log` chỉ ghi thêm, không xoá, nên khi sửa mô tả dòng nhật ký CHỈ ghi "Description: đã đổi", KHÔNG ghi giá trị cũ hay mới; khi thêm khiếu nại dòng `CreateComplaint` không kèm nội dung mô tả; MOD-13 không truyền nội dung `Description` cho lõi. Nếu lõi tự ghi chênh lệch từng cột thì giá trị cũ nằm vĩnh viễn trong nhật ký và không che được: ngoại lệ pháp lý chờ pháp chế (PC-4) và chờ lõi cho khai báo cột không chép nội dung (CO-2, CO-3). [CẦN XÁC NHẬN: OQ-M13-009] | BR-M13-005, A-67, Q-62, OQ-M13-009, GAP-23 [AI đề xuất cách soạn chuỗi "Tên trường: đã đổi"] |
| R-13-01-28 | Phạm vi và quyền: Lễ tân và Quản lý của khách sạn đang mở thấy và ghi khiếu nại của khách sạn đó, không thấy khiếu nại của khách sạn khác (A-10). Ghi và sửa dùng hai mã hành động riêng để lõi cấu hình quyền (`M13-F01-ADD`, `M13-F01-EDIT`); giai đoạn 1 luồng phẳng, không có mã nào chỉ dành riêng một vai trò. | BR-M13-001, A-09, D12 |
| R-13-01-29 | MOD-13 đăng ký kiểm tra vào GATE-11 (MOD-03 làm chủ; tham số `Operation` là ẩn danh hoá hoặc gộp khách), chỉ đọc. Kiểm tra nhận mã khách và `HotelId` của khách (với gộp khách là cả hai hồ sơ, cùng khách sạn). Cách tìm: (1) đọc HẾT các trang (100 dòng mỗi trang) của VW-04 lọc `OrdererCustomerId` và của VW-21 lọc `CustomerId` kèm `HotelId` đó, hợp và bỏ trùng; (2) chia nhóm tối đa 100 mã đơn, mỗi nhóm một truy vấn `Complaint` có `ReservationId` thuộc nhóm và `Status` thuộc nhóm Chưa xử lý xong; (3) đọc `BookingReference` của đơn có khiếu nại bằng VW-04 theo danh sách mã đơn, một lần mỗi nhóm 100 đơn. | BR-M13-053, GATE-11, XF-24 bước 2, XF-29 bước 2, DC-14, D75 |
| R-13-01-30 | Mỗi khiếu nại thuộc nhóm Chưa xử lý xong tìm được là MỘT vướng mức Cảnh báo mã `KHIEU_NAI_CHUA_DONG`, thông điệp "Khách có khiếu nại chưa xử lý xong: mã [Id] của đơn [BookingReference]", với cả hai `Operation`. MOD-13 KHÔNG trả vướng mức Chặn (XF-24 bước 2 và XF-29 bước 2 chỉ cảnh báo); khiếu nại Resolved không tạo vướng; MOD-13 chỉ đọc nên GATE-11 không phải chờ khoá của MOD-13. Vướng chỉ để người dùng biết trước khi xác nhận ở MOD-03. | BR-M13-053, GATE-11, CR-09, EP-12 |
| R-13-01-31 | Thời gian đọc của kiểm GATE-11 vượt CF-12 giây (`Hotel.GateCheckTimeoutSeconds`, mặc định 15) thì MOD-13 dừng đọc và trả các vướng đã tìm được kèm cờ cắt "danh sách có thể chưa đủ" (cùng khuôn với cờ cắt MOD-06 trả cho MOD-03; MOD-03 hiện ở hộp xác nhận như một cảnh báo); đây là ngoại lệ có tên của GATE-11, không phải `QUA_THOI_GIAN` và không phải vướng mức Chặn. | BR-M13-053, CF-12, OQ-M13-020 (đã đóng) |
| R-13-01-32 | Mọi truy vấn theo mã khách của kiểm GATE-11 và bộ xử lý EV-24 kèm `HotelId` của khách (hồ sơ khách tách theo khách sạn, D75): khiếu nại của khách sạn khác không bị cảnh báo hay che dù cùng một người thật; MOD-13 KHÔNG nhận EV-30 vì `Complaint` không lưu mã khách (khiếu nại theo đơn, MOD-06 đổi tham chiếu khách khi gộp khách). | BR-M13-001, BR-M13-052, INV-37, D75, OQ-M13-014 (đã đóng) |
| R-13-01-33 | K56: khi nhận EV-24 (khách được ẩn danh hoá, MOD-03 phát), MOD-13 ghi đè `Description` của MỌI khiếu nại của đơn có khách đó bằng hằng "ĐÃ ẨN DANH", kể cả khiếu nại thuộc nhóm Chưa xử lý xong, và ghi đè thêm `ResolvedNote` của khiếu nại thuộc nhóm Đã đóng. Tập mã đơn lấy bằng cách đọc HẾT các trang (100 dòng, DC-14) của VW-04 lọc `OrdererCustomerId` và VW-21 lọc `CustomerId` (gồm cả khách đã rời phòng) kèm `HotelId` của phong bì, bỏ trùng, không giới hạn số đơn; đọc lỗi hoặc dừng giữa chừng thì báo lỗi, KHÔNG đánh dấu `EventId` đã xử lý và sự kiện được giao lại. Cột khác của `Complaint` KHÔNG đổi, không phát sự kiện nào. Cách che và phạm vi chờ pháp chế. [CẦN XÁC NHẬN: OQ-M13-009] | BR-M13-052, XF-24 bước 4, EV-24, GAP-23, D91, OQ-M13-009 |
| R-13-01-34 | K56 ghi đè từng khiếu nại trong MỘT giao dịch ghi riêng: khoá dòng `Complaint` (khoá cuối của thứ tự khoá mục 7), đọc lại `Status` dưới khoá rồi ghi đè theo `Status` đọc được. Nhóm Đã đóng: ghi đè cả `Description` và `ResolvedNote`, giữ `UpdatedDate` và `UpdatedUser`. Nhóm Chưa xử lý xong: chỉ ghi đè `Description` (`ResolvedNote` đã trống) và đặt `UpdatedDate` bằng thời điểm ghi đè, giữ `UpdatedUser`, để lệnh sửa đang mang `UpdatedDate` cũ nhận `ERR-STATE` thay vì ghi mô tả cũ đè lên mô tả đã ghi đè. Vì `Status` đọc lại dưới khoá, khiếu nại mở lại hoặc đóng xen vào vẫn được ghi đè đúng theo trạng thái lúc ghi; khiếu nại đóng sau đó che nốt `ResolvedNote` vừa nhập (F-13-03). | BR-M13-052, BR-M13-003, BR-M13-034, BR-M13-065, OQ-M13-028 (đã đóng) |
| R-13-01-35 | K56 chạy lặp lại được theo `EventId` (giao ít nhất một lần): bỏ qua nếu `EventId` đã xử lý (ghi nhận qua hàng đợi nhận sự kiện của lõi [chờ A-55]); khiếu nại có `Description` đã là "ĐÃ ẨN DANH" (và `ResolvedNote` đã là "ĐÃ ẨN DANH" nếu đã đóng) thì bỏ qua, không đổi gì kể cả `UpdatedDate`. | BR-M13-052, CR-12, A-55 |
| R-13-01-36 | K56 ghi nhật ký của lõi gồm người thực hiện (lấy từ phong bì sự kiện), thời điểm, mã khách nếu có và mã khiếu nại; dòng chỉ nêu "Description: đã đổi" (và "ResolvedNote: đã đổi" với khiếu nại đã đóng), KHÔNG chép nội dung cũ. Tệp luồng §3 ghi hành động nhật ký của K56 là `—` nên không có giá trị `EProcessLogAction` riêng; việc ghi dòng nhật ký theo SRS là [AI đề xuất] cho tới khi dev quyết (xem Còn mở). | BR-M13-005, BR-M13-052, 16_NEW_BusinessFlow §3 K56, Q-62 [AI đề xuất] |
| R-13-01-37 | Phong bì EV-24 thiếu mã khách hoặc thời điểm phát thì bộ xử lý KHÔNG ghi đè, ghi một dòng lỗi vào nhật ký vận hành kèm `EventId` và báo đã xử lý xong (không giao lại); phong bì thiếu người thực hiện thì VẪN ghi đè và nhật ký của lõi ghi người thực hiện để trống. | BR-M13-052, DC-10, AC-M13-091 |
| R-13-01-38 | MOD-13 KHÔNG thêm kiểm "còn khiếu nại chưa đóng" vào kiểm thời hạn lưu của lô ẩn danh hoá hết thời hạn lưu: lô cũng phát EV-24 nên mô tả khiếu nại chưa đóng của khách trong lô bị ghi đè; GATE-11 vẫn cảnh báo khiếu nại chưa đóng trước khi ẩn danh hoá thủ công. [CẦN XÁC NHẬN: OQ-M13-009] | BR-M13-052, BR-M13-053, OQ-M13-009 |
| R-13-01-39 | MOD-13 KHÔNG đăng ký kiểm tra vào GATE-06 (Mở lại ngày và sửa ngày hệ thống): ghi khiếu nại, sửa, phân công, đổi trạng thái, gắn và gỡ gắn không đổi số liệu tiền, kho, ca hay trạng thái phòng-đơn. Hệ quả chấp nhận: khiếu nại ghi ở ngày hệ thống D giữ `DateSystem` D sau khi ngày D được Mở lại, báo cáo theo `DateSystem` chấp nhận điều này. Khoản đền bù ghi từ khiếu nại đã chịu kiểm GATE-06 của MOD-08. [CẦN XÁC NHẬN: OQ-M13-026] | BR-M13-068, GATE-06, D91, OQ-M13-026 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý (mã `ERR-*` theo hợp đồng; tên có [AI đề xuất] do AI đặt). Thông điệp theo SRS.

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Đơn không thuộc khách sạn đang mở hoặc không tồn tại; `HotelId` của lệnh lệch bản ghi | HOTEL_MISMATCH [AI đề xuất] | "Không tìm thấy đơn trong khách sạn này"; từ chối ở máy chủ, không ghi gì |
| Thiếu đơn, loại, mức độ hoặc mô tả khi thêm | REQUIRED [AI đề xuất] | Nút Lưu khoá; lệnh gọi thẳng bị từ chối |
| Mô tả trống hoặc chỉ có khoảng trắng | DESCRIPTION_REQUIRED [AI đề xuất] | "Bạn chưa nhập mô tả khiếu nại"; không ghi |
| Mô tả quá 2000 ký tự | DESCRIPTION_TOO_LONG [AI đề xuất] | "Mô tả không quá 2000 ký tự"; không ghi |
| Mức độ ngoài 0 đến 2 | SEVERITY_INVALID [AI đề xuất] | "Mức độ không hợp lệ"; không ghi |
| Loại không tồn tại hoặc đã Ngừng sử dụng khi chọn mới | CATEGORY_INACTIVE [AI đề xuất] | "Loại khiếu nại không còn được sử dụng"; không ghi |
| Chưa có loại khiếu nại nào đang Sử dụng | NO_ACTIVE_CATEGORY [AI đề xuất] | "Chưa có loại khiếu nại đang sử dụng, hãy thêm loại ở danh mục Loại khiếu nại trước" [AI đề xuất câu chữ, A-97]; Lưu khoá; lệnh gọi thẳng bị từ chối |
| Phòng liên quan không thuộc đơn đã chọn | RESERVATION_ROOM_MISMATCH [AI đề xuất] | "Phòng liên quan không thuộc đơn đã chọn"; không ghi |
| Đã có khiếu nại cùng loại chưa xử lý xong của đơn, lệnh chưa mang cờ xác nhận trùng | (cảnh báo mềm) | "Đơn này đã có khiếu nại cùng loại chưa xử lý xong: mã [Id]"; không ghi; không lưu theo `RequestId`; bấm Vẫn ghi thì gửi lại cùng `RequestId` |
| Đổi đơn khi `TransactionId` hoặc `RefundTransactionId` còn giá trị | COMPLAINT_LINKED [AI đề xuất] | Ô đơn khoá ở giao diện; lệnh gọi thẳng bị từ chối, không ghi |
| Sửa khiếu nại Resolved | ERR-STATE | Nút Sửa ẩn; lệnh gọi thẳng bị từ chối, không ghi |
| `Status` hoặc `UpdatedDate` lệch so với lúc mở | ERR-STATE | "Khiếu nại đã thay đổi so với lúc bạn mở, vui lòng tải lại rồi làm lại."; lưu theo `RequestId`; giao diện sinh `RequestId` mới |
| Gửi lại cùng `RequestId` đã Thành công | ERR-DUP | "Lệnh này đã được xử lý ở lần gửi trước, kết quả lần đó được giữ nguyên."; không ghi lần hai |
| Khiếu nại không còn khi mở sửa | NOT_FOUND | "Dữ liệu không tồn tại" |
| Đọc VW-04 hoặc VW-21 lỗi giữa chừng khi nhận EV-24 | RETRY_LATER [AI đề xuất] | Không đánh dấu `EventId` đã xử lý; sự kiện được giao lại |
| Phong bì EV-24 thiếu mã khách hoặc thời điểm phát | EVENT_ENVELOPE_INVALID [AI đề xuất] | Không ghi đè; ghi một dòng lỗi vào nhật ký vận hành kèm `EventId`; báo đã xử lý xong |
| Kiểm GATE-11 quá CF-12 giây | (cờ cắt) | Trả các vướng đã tìm được kèm "danh sách có thể chưa đủ"; không phải `QUA_THOI_GIAN` |
| Người dùng không có quyền `Complaint/Create` | FORBIDDEN [AI đề xuất] | Nút Ghi khiếu nại không dùng được; gọi thẳng API bị từ chối |

## Phạm vi dữ liệu & quyền
- Lễ tân và Quản lý của khách sạn đang mở thấy và ghi khiếu nại của khách sạn đó; không thấy khiếu nại của khách sạn khác (A-10, A-56). Tên người ghi lấy theo người dùng của lõi.
- Quyền theo `Controller/Action` ở SSO (A-09), tên ở tệp luồng §3: K51 `Complaint/Create`. K56 do hệ thống làm, không quyền. Sửa khiếu nại không là key nên tên quyền `Complaint/Edit` là [AI đề xuất]; ô tìm đơn chỉ đọc, không cần quyền ghi. Mã truy vết SRS (không dùng làm tên quyền): M13-F01-ADD, M13-F01-EDIT.
- Giai đoạn 1 luồng phẳng: vai trò quản trị có mọi quyền (D12); SRS cho Lễ tân và Quản lý cùng dùng mọi mã hành động của MOD-13, tệp luồng gán Lễ tân cho K51 (A-37, Q-30).
- GATE-11 và EV-24 chạy không có người dùng đang thao tác; chỉ xử lý khiếu nại của khách sạn trong lệnh hoặc phong bì (D75).

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `Complaint` | INSERT | `HotelId`, `ReservationId`, `ReservationRoomId`, `RoomId`, `ComplaintCategoryId`, `Severity`, `Description`, `Status` (0), `DateSystem`, `CreatedDate`, `CreatedUser`; `AssignedUserId`, `ResolvedNote`, `ResolvedDate`, `TransactionId`, `RefundTransactionId`, `UpdatedDate`, `UpdatedUser` để trống |
| `Complaint` | UPDATE (sửa) | `ReservationId`, `ReservationRoomId`, `RoomId`, `ComplaintCategoryId`, `Severity`, `Description`, `UpdatedDate`, `UpdatedUser` — so sánh-rồi-ghi theo `Status` và `UpdatedDate` |
| `Complaint` | UPDATE (K56) | `Description` (mọi `Status`), `ResolvedNote` (chỉ `Status` Resolved), `UpdatedDate` (chỉ `Status` Open hoặc InProgress); khoá dòng và đọc lại `Status` dưới khoá; cột khác không đổi |
| `Complaint` | SELECT | `Id`, `HotelId`, `ReservationId`, `ReservationRoomId`, `ComplaintCategoryId`, `Status`, `Description`, `ResolvedNote`, `UpdatedDate`, `CreatedDate`, `TransactionId`, `RefundTransactionId` — kiểm trùng mềm, nạp lại khi sửa, kiểm GATE-11 và K56 (tìm theo `ReservationId`) |
| `ComplaintCategory` | SELECT | `Id`, `HotelId`, `Code`, `Name`, `Status` (lọc theo khách sạn đang mở) — danh sách chọn chỉ loại đang Sử dụng; tra theo `Id` cả loại đã Ngừng sử dụng (VW-10); kiểm cùng khách sạn trước khi ghi |
| `Reservation` | SELECT | `Id`, `HotelId`, `BookingReference`, `BookingName`, `OrdererCustomerId`, `OrdererFullName`, `Status` — ô tìm đơn, hiển thị đơn, GATE-11 và K56 (VW-04) |
| `ReservationRoom` | SELECT | `Id`, `ReservationId`, `HotelId`, `RoomId`, `Status` — phòng-đơn của đơn, nguồn của `Complaint.RoomId` (VW-03) |
| `ReservationRoomCustomer` | SELECT | `CustomerId`, `ReservationRoomId`, `HotelId` — tìm đơn theo mã khách cho GATE-11 và K56, gồm cả khách đã rời phòng (VW-21) |
| `Room` | SELECT | `Id`, `HotelId`, `Code` — số phòng hiển thị (VW-07) |
| `TimeSystem` | SELECT | `HotelId`, `Date` — điền `Complaint.DateSystem` (VW-01); không lấy khoá |
| `Hotel` | SELECT | `GateCheckTimeoutSeconds` (CF-12) — thời hạn đọc của kiểm GATE-11 |
| `CommandRequest` | SELECT / INSERT | `HotelId`, `RequestId`, `ResultCode` (`OK` hoặc `ERR-STATE`), `ReasonCode`, `ResultJson`, `CreatedDate` — tra trước khi ghi, lưu kết quả Thành công và `ERR-STATE` của lệnh thêm và sửa |
| `adm.Log` (lõi) | INSERT do lõi | `CreateComplaint` mỗi lần thêm; mỗi trường đổi khi sửa một dòng ("trường: cũ → mới" hoặc "Description: đã đổi"); K56 một dòng mỗi khiếu nại bị ghi đè (R-13-01-26, R-13-01-27, R-13-01-36) |

Bảng của lõi không khai ở `tables:` vì chưa có tệp ở `sql-table/`: hàng đợi sự kiện `EventOutbox` (ghi EV-15) và hộp nhận `EventInbox` (nhận EV-24) — phát và nhận sự kiện qua outbox của lõi [chờ A-55]; chưa có hai bảng này ở PMS. Nhật ký vận hành cho phong bì EV-24 lỗi chưa có nơi ghi đã chốt [chờ A-55].

## Giao diện
[dev duyệt 2026-11-21] (Q-67, theo mặc định: chấp nhận các điểm đề xuất và điểm chung ở decisions.md; A-81) Căn cứ: loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`form-dialog`, `confirm` trong `fe-ui-catalog.yaml`; `ux/kinds/form-dialog.md`, `confirm.md`); ô, nút lấy từ bảng Trường dữ liệu và Hành động của SRS (`04_F01_ghi-khieu-nai`), thông điệp lấy từ SRS. **SRS chỉ mô tả bằng chữ, không có mockup** (nguồn cũ không có màn ghi khiếu nại: bố cục hộp, ô tìm đơn, mức độ là thiết kế mới), nên bố cục chi tiết là thiết kế mới của AI (D10). Tạo và sửa dùng chung MỘT `form-dialog` (điểm chung C5). Control chọn đơn có tìm kiếm từ xa chưa kiểm với khung: ghi "chưa kiểm". Phần hệ thống của chức năng (K56, kiểm GATE-11) KHÔNG có màn hay nút: vướng GATE-11 hiện ở hộp xác nhận ẩn danh hoá và gộp khách của MOD-03 (F-03-05, F-03-07).

**Màn và luồng.** M1 Hộp Ghi khiếu nại / Sửa khiếu nại (`form-dialog`, `dialog-lg`), mở từ nút `Ghi khiếu nại` ở danh sách (F-13-04) hoặc nút `Sửa` ở chi tiết khiếu nại (F-13-03) → `Lưu`: thêm thành công thì đóng hộp và mở chi tiết khiếu nại vừa ghi (F-13-03); sửa thành công thì đóng và nạp lại chi tiết. Máy chủ trả cảnh báo trùng → M2 Hộp cảnh báo trùng (`confirm` tự dựng, `dialog-md`) → `Vẫn ghi` gửi lại lệnh. Không có nút Xoá khiếu nại (R-13-01-22). Màn xem thông tin (D11): chi tiết khiếu nại là M1 của F-13-03, chức năng này không dựng màn xem riêng.

**M1 — Hộp Ghi khiếu nại / Sửa khiếu nại (`dialog-lg`).** Tiêu đề "Ghi khiếu nại" hoặc "Sửa khiếu nại [Id]"; khi Sửa có nút `Lịch sử` ở đầu hộp (nhật ký của lõi) và chip trạng thái hiện nhãn trạng thái hiện tại (khi Thêm: "Mới ghi nhận", chỉ đọc). Lỗi chặn từ máy chủ (`ERR-STATE`, `ERR-DUP`, "Chưa có loại khiếu nại đang sử dụng…") hiện `g-note` tông lỗi ở đầu thân hộp, giữ mọi giá trị đã nhập. Form có 5 ô nhập nên chia hai nhóm có tiêu đề:
- Nhóm **Đơn đặt phòng**: Đơn* (ô chọn có tìm kiếm: gõ từ 2 ký tự mới gợi ý, mỗi gợi ý một dòng "BK-2026-00012 · Đoàn ABC · Lê Văn B · Booked", tối đa 20 gợi ý kèm dòng nhắc "Có nhiều hơn 20 đơn, hãy nhập chuỗi tìm cụ thể hơn"; không có kết quả: "Không tìm thấy đơn trong khách sạn này"; khi Sửa mà đơn đã có đền bù hoặc hoàn tiền gắn thì ô khoá kèm chú thích "Đã gắn giao dịch, gỡ gắn để đổi đơn"); sau khi chọn đơn hiện dải chỉ đọc `ct-info` gồm Mã đặt phòng · Trạng thái đơn · Người đặt · Tên đặt phòng; Phòng liên quan (ô chọn, không bắt buộc, khoá cho tới khi chọn đơn; mục đầu "Khiếu nại chung của đơn", các mục sau là phòng-đơn của đơn dạng "305 · Booked" hoặc "Chưa xếp phòng · Booked").
- Nhóm **Nội dung khiếu nại**: Loại khiếu nại* (ô chọn, chỉ loại đang Sử dụng), Mức độ* (ô chọn Thấp / Trung bình / Cao, không chọn sẵn), Mô tả* (ô nhiều dòng, đếm ký tự trên 2000, dòng nhắc "Không nhập số giấy tờ của khách" dưới ô).
- Nút (`g-dialog-footer`): `Lưu` (nút chính; khoá khi form chưa hợp lệ hoặc đang xử lý), `Đóng` (đóng không lưu), biểu tượng hợp lệ báo đủ hoặc thiếu; KHÔNG có `Lưu và thêm mới` (sau khi ghi mở chi tiết) và KHÔNG có `Xoá`. Lỗi từng ô hiện dưới ô: "Bạn chưa nhập mô tả khiếu nại", "Mô tả không quá 2000 ký tự", "Loại khiếu nại không còn được sử dụng", "Phòng liên quan không thuộc đơn đã chọn", "Mức độ không hợp lệ".

**M2 — Hộp cảnh báo trùng (`dialog-md`).** Tiêu đề "Đã có khiếu nại cùng loại"; `g-note` tông cảnh báo: "Đơn này đã có khiếu nại cùng loại chưa xử lý xong: mã [Id]" kèm câu "Hai khiếu nại cùng loại vẫn hợp lệ nếu là hai sự việc khác nhau"; nút `Vẫn ghi` (chính) và `Đóng cảnh báo` (đóng M2, trở về M1 giữ nguyên dữ liệu). Bấm đúp `Vẫn ghi` không ghi hai lần vì cùng `RequestId`.

**Hình phác (M1).**
```
 Ghi khiếu nại                                              [Mới ghi nhận]
 ┌ Đơn đặt phòng ─────────────────────────────────────────────────────────┐
 │ Đơn*            [ BK-2026-00012 · Đoàn ABC · Lê Văn B · Booked     v ] │
 │ Mã đặt phòng BK-2026-00012 | Trạng thái đơn Booked | Người đặt Lê Văn B │
 │ Phòng liên quan [ 305 · Booked                                     v ] │
 └────────────────────────────────────────────────────────────────────────┘
 ┌ Nội dung khiếu nại ────────────────────────────────────────────────────┐
 │ Loại khiếu nại* [ Ồn ào        v ]        Mức độ* [ Trung bình    v ]  │
 │ Mô tả*          [ Phòng bên cạnh ồn sau 23:00                   ]  0/2000│
 │                 Không nhập số giấy tờ của khách                        │
 └────────────────────────────────────────────────────────────────────────┘
                                          (hợp lệ ✓)   [Đóng]  [Lưu]
```

**Điểm cần dev quyết** (dev đã duyệt cả bảng theo mặc định 2026-11-21, A-81)
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-13-01-1 | Chọn đơn bằng ô chọn có tìm kiếm từ xa NGAY TRONG hộp M1 (gõ từ 2 ký tự, tối đa 20 gợi ý). Control chưa kiểm với khung (`chưa kiểm`: `findSelectApi` hay ô gợi ý khác) | Hộp chọn đơn riêng (lưới trong hộp, có ô tìm và phân trang): rõ hơn khi hơn 20 đơn nhưng thêm một bước và một màn |
| UI-13-01-2 | Tạo và sửa dùng chung M1 (`dialog-lg`, hai nhóm); khi Sửa có nút Lịch sử | Tách hộp Sửa riêng: lệch điểm chung C5; thêm một màn |
| UI-13-01-3 | Sau khi thêm thành công đóng hộp và mở ngay chi tiết khiếu nại vừa ghi (đúng LF-M13-01 bước 7) để phân công hoặc ghi đền bù | Chỉ đóng hộp, toast "Đã ghi khiếu nại [Id]" và nạp lại danh sách: nhẹ hơn, lễ tân phải tự mở chi tiết |
| UI-13-01-4 | Cảnh báo trùng là hộp M2 riêng với `Vẫn ghi` và `Đóng cảnh báo` (đúng SRS) | `g-note` cảnh báo ngay trong M1 và đổi nút `Lưu` thành `Vẫn ghi`: bớt một hộp chồng, lệch chữ "hộp cảnh báo" của SRS |
| UI-13-01-5 | Mức độ là ô chọn ba giá trị, không chọn sẵn (SRS: không mặc định) | Ba nút chọn nhanh có màu (Thấp, Trung bình, Cao): nhanh hơn một thao tác, cần control chưa kiểm |
| UI-13-01-6 | Dòng nhắc "Không nhập số giấy tờ của khách" hiện dưới ô Mô tả (từ khoá NÊN, hệ thống không dò nội dung) | Bỏ dòng nhắc nếu pháp chế (OQ-M13-025) xác nhận không cần: người dùng có thể gõ số giấy tờ vào mô tả, số này chỉ bị ghi đè khi ẩn danh hoá |

## Còn mở
- Đã sửa theo soát chéo: R-13-01-13 nêu `Complaint.RoomId` là tham chiếu logic do nền tảng đăng ký cho hàm đếm DC-12, không viết "khoá ngoại" (C6, A-60).
- Giao diện: dev đã duyệt theo mặc định ngày 2026-11-21 (A-81) theo A-81 (mặc định ở bảng "Điểm cần dev quyết"); chưa duyệt thì AI không tự chốt các điểm giao diện còn mở.
- OQ-M13-009 (mở, chờ pháp chế PC-4 và lõi CO-2, CO-3): cách che và phạm vi ghi đè của K56. Mặc định đang dùng: ghi đè `Description` của mọi khiếu nại của khách (kể cả chưa đóng) và `ResolvedNote` của khiếu nại đã đóng bằng "ĐÃ ẨN DANH"; GATE-11 vẫn chỉ cảnh báo; lô hết thời hạn lưu không có kiểm khiếu nại chưa đóng; MOD-13 không truyền nội dung `Description` và `ResolvedNote` cho lõi; nếu lõi tự chép chênh lệch thì nội dung nằm vĩnh viễn trong `adm.Log` (ngoại lệ pháp lý).
- OQ-M13-021 (mở): cảnh báo trùng là kiểm lúc ghi, không phải ràng buộc duy nhất; hai lệnh khác `RequestId` chạy đúng cùng lúc có thể tạo hai khiếu nại. Mặc định: không khoá theo đơn.
- OQ-M13-025 (mở): sau D90, quy tắc "không nhập số giấy tờ vào văn bản tự do" giữ làm dòng nhắc từ khoá NÊN. Mặc định: giữ dòng nhắc, hệ thống không dò và không từ chối.
- OQ-M13-026: SRS (`08_diem-mo.md`) ghi đã đóng theo mặc định D91, nhưng BR-M13-068 vẫn gắn thẻ `[CẦN XÁC NHẬN]`; giữ ở `open:` để dev xác nhận. Mặc định: MOD-13 không đăng ký GATE-06; khiếu nại giữ `DateSystem` cũ sau Mở lại ngày.
- Lệch tệp luồng và SRS (không sửa ở đây): tệp luồng §3 ghi hành động nhật ký của K56 là `—` (và K22, K50 tương tự ở A-81), trong khi SRS BR-M13-005 đòi lõi ghi nhật ký việc ghi đè (người thực hiện, thời điểm, mã khách, mã khiếu nại, không chép nội dung cũ). Tệp này theo tệp luồng (không có giá trị `EProcessLogAction` cho K56) và ghi thêm dòng nhật ký trường theo SRS [AI đề xuất]; dev quyết có thêm giá trị `EProcessLogAction` cho K56 không (nếu thêm thì sửa tệp luồng và `enums.md` trước).
- Nơi ghi "nhật ký vận hành" cho phong bì EV-24 thiếu mã khách hoặc thời điểm phát: SRS không nêu nơi chứa, PMS chưa có bảng nhật ký vận hành; giả định dùng nhật ký ứng dụng của lõi [chờ A-55].
- Tác nhân: SRS cho Lễ tân và Quản lý cùng dùng mọi mã hành động; tệp luồng chốt `LE_TAN` cho K51 (A-37, A-37); quyền của Quản lý do SSO cấu hình sau.
- Tên quyền `Complaint/Edit` và `Complaint/Index` chỉ là gợi ý [AI đề xuất], chốt ở GĐ 6.
- Không có hàng loạt, xuất file hay in ở chức năng này (SRS "Không làm"); EV-15 chưa có module nhận (EP-04), MOD-14 không tham gia.
