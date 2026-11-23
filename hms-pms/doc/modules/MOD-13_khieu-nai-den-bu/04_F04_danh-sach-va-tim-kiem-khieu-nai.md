---
part_of: MOD-13
file: 04_F04_danh-sach-va-tim-kiem-khieu-nai.md
kind: function
function: M13-F04
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F04.md]
---
### M13-F04 Danh sách và tìm kiếm khiếu nại

#### Mục đích
Xem, lọc, tìm và sắp xếp khiếu nại của khách sạn đang chọn, mở chi tiết, và thấy ngay số khiếu nại chưa xử lý xong. Đây là màn vào của module.

#### Tác nhân và tiền điều kiện
Lễ tân, Quản lý. Phạm vi `per_hotel`: khách sạn đã chọn, chọn rồi không đổi. Tiền điều kiện: người dùng đã đăng nhập qua core và khách sạn thuộc tập khách sạn được gán (INV-05). Chức năng chỉ đọc.

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M13-F04-VIEW | Bộ lọc Trạng thái, Mức độ, Loại khiếu nại, Người phụ trách, Có đền bù, Từ ngày, Đến ngày; công tắc Của tôi; ô tìm nhanh; phân trang; tiêu đề cột; ba thẻ đếm | Xem, lọc, tìm, sắp xếp danh sách; cột: Mã khiếu nại, Ngày ghi nhận, Mã đặt phòng, Phòng lúc ghi, Phòng hiện tại, Loại, Mức độ, Trạng thái, Người phụ trách, Số tiền đền bù, Người ghi nhận | Luôn hiện, chỉ đọc |
| - | Nút Ghi khiếu nại | Chuyển sang M13-F01-ADD; quyền kiểm ở M13-F01-ADD | Luôn hiện |
| - | Nút Xem chi tiết trên dòng | Mở chi tiết của M13-F03-VIEW | Luôn hiện |
| - | Nút Xoá bộ lọc | Đặt lại mọi bộ lọc về mặc định | Luôn hiện |

#### Trường dữ liệu

Bộ lọc và cột của màn hình; nguồn dữ liệu là `Complaint` cùng các khung nhìn đọc.

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| Bộ lọc Trạng thái | danh sách chọn | không | Chưa xử lý xong (Open và InProgress), Tất cả, Mới ghi nhận (0), Đang xử lý (2), Đã xử lý xong (1) | Chưa xử lý xong | BR-M13-007, BR-M13-044 |
| Bộ lọc Mức độ | danh sách chọn | không | Tất cả, Thấp (0), Trung bình (1), Cao (2) | Tất cả | BR-M13-008, BR-M13-044 |
| Bộ lọc Loại khiếu nại | danh sách chọn | không | Tất cả cộng các loại theo BR-M13-049 | Tất cả | BR-M13-049 |
| Bộ lọc Người phụ trách | danh sách chọn | không | Tất cả, Chưa phân công, hoặc một người dùng đã được phân công ở khách sạn | Tất cả | BR-M13-044 |
| Công tắc Của tôi | bit | không | bật thì chỉ còn khiếu nại có `AssignedUserId` là người đang đăng nhập | tắt | BR-M13-044 |
| Bộ lọc Có đền bù | danh sách chọn | không | Tất cả; Có (có đền bù hiệu lực: `TransactionId` có giá trị và giao dịch chưa huỷ); Đã huỷ (`TransactionId` có giá trị và giao dịch đã huỷ); Không (`TransactionId` trống) | Tất cả | BR-M13-035, BR-M13-044, BR-M13-067 |
| Từ ngày, Đến ngày (ngày ghi nhận) | date | không | Đến ngày không nhỏ hơn Từ ngày; gồm cả hai đầu mút | trống | BR-M13-010, BR-M13-044 |
| Ô tìm nhanh | nvarchar | không | tối đa 100 ký tự | trống | BR-M13-045 |
| Số dòng mỗi trang | danh sách chọn | không | 10, 20 hoặc 50 | 20 | BR-M13-046 |
| Thứ tự sắp xếp | cột và chiều | không | cột Mã khiếu nại, Ngày ghi nhận, Mức độ, Trạng thái | `CreatedDate` giảm dần | BR-M13-046 |
| Ba thẻ đếm | số nguyên, tính ra | không | chưa xử lý xong; trong đó mức Cao; chưa xử lý xong giao cho tôi | tính mỗi lần mở và mỗi lần nạp lại | BR-M13-047 |
| Cột hiển thị | theo hành động VIEW | không | theo BR-M13-048 | - | BR-M13-048 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M13-001, BR-M13-002, BR-M13-003, BR-M13-004, BR-M13-005, BR-M13-006, BR-M13-007, BR-M13-008, BR-M13-009, BR-M13-010, BR-M13-011, BR-M13-012, BR-M13-013, BR-M13-014, BR-M13-015.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M13-044 | PHẢI | Danh sách chỉ gồm khiếu nại của khách sạn đang chọn; các bộ lọc kết hợp bằng phép và. Mặc định: Trạng thái "Chưa xử lý xong", các bộ lọc khác "Tất cả", công tắc Của tôi tắt, không giới hạn ngày. Lọc ngày theo ngày ghi nhận (BR-M13-010); Đến ngày nhỏ hơn Từ ngày thì chặn "Đến ngày phải không nhỏ hơn Từ ngày". Bộ lọc theo nhóm Chưa xử lý xong viết theo nhóm của BR-M13-007. Bộ lọc Có đền bù có bốn giá trị loại trừ nhau: Có là khiếu nại có đền bù hiệu lực (giao dịch `TransactionId` chưa huỷ, BR-M13-035), Đã huỷ là khiếu nại có `TransactionId` mà giao dịch đã huỷ, Không là khiếu nại có `TransactionId` trống; để phân biệt Có và Đã huỷ, máy chủ lấy các khiếu nại thoả các bộ lọc còn lại có `TransactionId`, đọc VW-05 theo danh sách mã giao dịch (tối đa 100 mã mỗi lần) để biết giao dịch nào đã huỷ, rồi lọc và phân trang. Giá trị này do người điều phối chấp nhận (OQ-M13-010 đã đóng). Hai giá trị Có và Đã huỷ chịu trần số khiếu nại của BR-M13-067. | BR-M13-001; CR-11; D21 |
| BR-M13-045 | PHẢI | Ô tìm nhanh khớp không phân biệt hoa thường khi một trong các giá trị sau chứa chuỗi nhập: `Description` (cột của `Complaint`); `BookingReference`, `BookingName`, họ tên người đặt (VW-04); số phòng của phòng lúc ghi (`Complaint.RoomId`, số phòng đọc từ VW-07); khi chuỗi nhập chỉ gồm chữ số thì khớp thêm mã khiếu nại bằng đúng số đó. Chuỗi ngắn hơn 2 ký tự chỉ khớp `Description` và mã khiếu nại, vì bộ lọc chuỗi của VW-04 đòi từ 2 ký tự. Cách chạy, số lần đọc không phụ thuộc số khiếu nại: (1) chuỗi từ 2 ký tự: đọc VW-04 hai lần, một lần với tham số `BookingReference` chứa chuỗi và một lần với từ khoá khớp `BookingName` hoặc họ tên người đặt (hai tham số riêng của VW-04, hợp đồng 0.4.41), hợp hai tập thành tập `ReservationId`, và đọc danh sách phòng của khách sạn qua VW-07 để lấy tập `RoomId` có số phòng chứa chuỗi, mỗi lần đọc hết các trang 100 dòng; (2) lọc `Complaint` có `Description` chứa chuỗi, hoặc `ReservationId` thuộc tập (chia nhóm tối đa 100 mã mỗi lần tra), hoặc `RoomId` thuộc tập, hoặc `Id` bằng số nhập, cùng các bộ lọc khác, rồi phân trang. Phòng hiện tại của phòng-đơn (sau khi đổi phòng) không dùng để tìm mà chỉ hiển thị (BR-M13-060, BR-M13-048). Cách kết hợp hai tham số chuỗi của VW-04 đã ghi ở hợp đồng 0.4.41 (OQ-M13-019 đã đóng). Quyết định phòng lúc ghi theo D89 (OQ-M13-023 đã đóng). Số lần đọc VW-04 là hai và không phụ thuộc số khiếu nại; số lần đọc VW-07 bằng số trang phòng của khách sạn (100 dòng mỗi trang, quy mô vài trăm phòng nên vài trang, D31) và cũng không phụ thuộc số khiếu nại (R9-13-05). | VW-04; VW-07; D89; hợp đồng 0.4.41 |
| BR-M13-046 | PHẢI | Sắp xếp mặc định theo `CreatedDate` giảm dần, bằng nhau thì `Id` giảm dần. Bấm tiêu đề cột Mã khiếu nại, Ngày ghi nhận, Mức độ hoặc Trạng thái để đổi cột và chiều sắp xếp. Số dòng mỗi trang chọn 10, 20 hoặc 50, mặc định 20. Giá trị này do người điều phối chấp nhận (OQ-M13-010 đã đóng). | khuôn danh sách chung của SRS |
| BR-M13-047 | PHẢI | Ba thẻ đếm đầu danh sách tính từ dữ liệu của khách sạn đang chọn, không phụ thuộc bộ lọc đang chọn và không lưu: số khiếu nại thuộc nhóm Chưa xử lý xong; trong đó số khiếu nại mức Cao (2); số khiếu nại thuộc nhóm Chưa xử lý xong đang giao cho người đăng nhập. | BR-M13-007; BR-M13-008 |
| BR-M13-048 | PHẢI | Mỗi dòng hiện: mã khiếu nại, ngày ghi nhận, mã đặt phòng và trạng thái đơn (VW-04), phòng lúc ghi (số phòng của `Complaint.RoomId`, VW-07; trống khi khiếu nại chung của đơn hoặc phòng-đơn chưa gán phòng lúc ghi), phòng hiện tại (số phòng của `RoomId` hiện tại của phòng-đơn `ReservationRoomId`, đọc VW-03 rồi VW-07; trống khi khiếu nại chung), tên loại (VW-10, tra theo `Id` kể cả loại đã Ngừng sử dụng), mức độ, trạng thái, người phụ trách, số tiền đền bù (giá trị tuyệt đối của `Total` giao dịch `TransactionId` đọc từ VW-05; hiện "Đã huỷ" khi giao dịch đã huỷ; trống khi chưa gắn) và người ghi nhận. Một trang đọc theo lô, số lần đọc không phụ thuộc số dòng của trang: VW-04 một lần với danh sách `ReservationId` của trang, VW-03 một lần với danh sách `ReservationRoomId` của trang, VW-05 một lần với danh sách mã giao dịch `TransactionId` của trang, VW-07 một lần cho số phòng của hai cột phòng; mỗi danh sách tối đa 100 mã nên trang 50 dòng luôn đủ một lần đọc mỗi khung nhìn (hợp đồng 0.4.40), không đọc 50 lần. | VW-04; VW-07; VW-05; VW-10; VW-03; D89; hợp đồng 0.4.41 (VW-03, VW-04, VW-05 lọc theo danh sách tối đa 100 mã) |
| BR-M13-049 | PHẢI | Bộ lọc Loại khiếu nại liệt kê các loại đang Sử dụng (VW-10) cộng các loại mà khiếu nại của khách sạn đang chọn đang tham chiếu (tra theo `Id`, kể cả loại đã Ngừng sử dụng) để lọc được khiếu nại cũ. | VW-10; DB Phần C Nguyên tắc 1 |
| BR-M13-067 | PHẢI | Bộ lọc Có đền bù có trần số khiếu nại phải đọc VW-05. Khi chọn Có hoặc Đã huỷ, máy chủ đếm trước các khiếu nại có `TransactionId` thoả các bộ lọc còn lại; nhiều hơn 1.000 thì KHÔNG đọc VW-05, từ chối với "Có hơn 1.000 khiếu nại có đền bù, hãy chọn khoảng ngày hẹp hơn hoặc thêm bộ lọc" (lệnh gọi thẳng cũng bị từ chối với cùng thông điệp); từ 1.000 trở xuống thì đọc VW-05 theo danh sách mã giao dịch (tối đa 100 mã mỗi lần, nên tối đa 10 lần đọc) rồi lọc và phân trang như BR-M13-044. Chọn Không hoặc Tất cả không đọc VW-05 để lọc và không chịu trần này; cột Số tiền đền bù của một trang vẫn đọc theo lô (BR-M13-048). Trần 1.000 là mặc định của người viết [CẦN XÁC NHẬN: OQ-M13-027]. | R9-13-05; VW-05; DC-14; D31; D91 |

#### Luồng
Áp dụng LF-M13-05. Không có bước khác biệt.

#### Hậu điều kiện
Chức năng chỉ đọc: không có dữ liệu nào thay đổi. Danh sách hiện đúng khiếu nại của khách sạn đang chọn theo bộ lọc, chuỗi tìm, thứ tự và trang đã chọn.

#### Nghiệm thu
AC-M13-001, AC-M13-002, AC-M13-013, AC-M13-044, AC-M13-045, AC-M13-046, AC-M13-047, AC-M13-048, AC-M13-049, AC-M13-071, AC-M13-083, AC-M13-086.

#### Nguồn
`DB_CoSoDuLieu.md__4.md` Phần B.10 (cột của `Complaint`); `DB_CoSoDuLieu.md__5.md` Phần C Nguyên tắc 1 (bản ghi ngừng sử dụng vẫn hiển thị ở dữ liệu lịch sử); `06_ComplaintCategory.md` (loại khiếu nại gán cho khiếu nại). Nguồn cũ không có màn danh sách khiếu nại: bộ lọc, ô tìm, thẻ đếm và thứ tự mặc định là thiết kế mới của người viết. Hợp đồng 0.4.40 (D89): VW-03, VW-04, VW-05 (bộ lọc mới). Trần 1.000 khiếu nại của bộ lọc Có đền bù là thiết kế của người viết theo R9-13-05 (D91).

