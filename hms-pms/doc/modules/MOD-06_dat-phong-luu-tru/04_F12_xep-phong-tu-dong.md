---
part_of: MOD-06
file: 04_F12_xep-phong-tu-dong.md
kind: function
function: M06-F12
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F12.md]
---
### M06-F12 Xếp phòng tự động

#### Mục đích
Cho lễ tân xem gợi ý xếp phòng cho các phòng-đơn Booked còn thiếu phòng của một đơn và áp dụng gợi ý bằng một lô, thay cho gán từng phòng-đơn. Gợi ý chỉ đọc, xác định (cùng đầu vào cho cùng kết quả) và KHÔNG giữ chỗ.

#### Tác nhân và tiền điều kiện
Lễ tân (xem và áp dụng gợi ý); Hệ thống (công bố VW-19 cho chính MOD-06, chạy lô). Phạm vi `per_hotel`: khách sạn đã chọn, chọn rồi không đổi. Tiền điều kiện: đơn có ít nhất một phòng-đơn Booked chưa có `RoomId`; khách sạn có phòng đang Sử dụng cùng loại với phòng-đơn.

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M06-F12-SUGGEST | Nút Gợi ý xếp phòng (ở hộp thoại đơn); bảng gợi ý (phòng-đơn, phòng gợi ý, nhãn "thông nhau") | Tính và hiện gợi ý cho các phòng-đơn Booked chưa có phòng (BR-M06-138) | Chỉ hiện khi đơn có phòng-đơn Booked chưa gán phòng |
| M06-F12-APPLY | Nút Áp dụng gợi ý; ô chọn từng dòng gợi ý | Áp dụng các dòng gợi ý đã chọn bằng lô (M06-F11): mỗi dòng gán phòng bằng hàm gán phòng của M06-F03 (BR-M06-139) | Khoá khi chưa chọn dòng gợi ý nào hoặc đang xử lý |
| - | Nút Sửa tay một dòng gợi ý; nút Đóng | Đổi phòng của một dòng gợi ý sang phòng khác trong danh sách phòng trống; đóng không áp dụng (BR-M06-140) | Luôn hiện |

#### Trường dữ liệu

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| Đầu vào VW-19: `HotelId`, `ReservationId`, tập `ReservationRoomId` | int; int; danh sách int | có | phòng-đơn Booked chưa có `RoomId` của đơn; tối đa CF-10 dòng | mọi phòng-đơn Booked chưa gán của đơn | BR-M06-138 |
| Đầu ra VW-19: danh sách (phòng-đơn, phòng gợi ý, nhãn "thông nhau") và danh sách phòng-đơn còn thiếu phòng | danh sách | - | chỉ đọc; một phòng chỉ gợi ý cho một phòng-đơn | - | BR-M06-138 |
| `ExpectedStatus`, `ExpectedRoomId`, `ExpectedDate` của mỗi dòng áp dụng | tinyint; int; date | có | 1 Booked; `RoomId` trống lúc đọc; ngày hệ thống lúc xác nhận | giá trị lúc mở | BR-M06-139 |
| `RequestId` của lô | chuỗi định danh | có | duy nhất theo (`HotelId`, `RequestId`) | giao diện sinh mỗi lần bấm | BR-M06-007, BR-M06-139 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M06-001, BR-M06-002, BR-M06-003, BR-M06-004, BR-M06-005, BR-M06-006, BR-M06-007, BR-M06-008, BR-M06-009, BR-M06-010, BR-M06-011, BR-M06-012, BR-M06-013.

Quy tắc của chức năng khác cùng áp dụng: BR-M06-037, BR-M06-038, BR-M06-039, BR-M06-041, BR-M06-042, BR-M06-045, BR-M06-128, BR-M06-129, BR-M06-130, BR-M06-131, BR-M06-132.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M06-138 | PHẢI | VW-19 (gợi ý xếp phòng) chỉ đọc và KHÔNG ghi gì. Thuật toán xác định, cùng đầu vào cho cùng kết quả, chạy trong MỘT đơn (đơn đang mở; KHÔNG có xếp phòng cho nhiều đơn hay cho mọi đơn đến hôm nay). Giả mã: (1) P là các phòng-đơn Booked chưa có `RoomId` của đơn, sắp theo mã phòng-đơn tăng dần. (2) Với mỗi phòng-đơn p, C(p) là các phòng cùng `RoomTypeId` với p, thoả hàm gán phòng BR-M06-039 (trống trong [`CheckInTime`, `CheckOutTime`) kể cả khoảng đệm CF-17, không khoá hiệu lực, `Status` true) và chưa được gợi ý cho phòng-đơn khác trong lần tính; mỗi phòng-đơn luôn đòi đúng loại phòng của mình, kể cả khi ghép cặp thông nhau khác loại. (3) Nếu P có từ 2 phòng-đơn: ghép phòng-đơn theo cặp liền nhau trong P (thứ 1 với thứ 2, thứ 3 với thứ 4, và tiếp tục); với mỗi cặp (p, q) duyệt các phòng a thuộc C(p) theo `Floor.Order`, `Room.Order`, mã phòng tăng dần và chọn a đầu tiên có phòng thông nhau b (`RoomConnection`) thuộc C(q); tìm được thì gợi ý a cho p, b cho q kèm nhãn "thông nhau"; không tìm được thì cả hai phòng-đơn của cặp xuống bước (4); phòng-đơn lẻ cuối (số lẻ) cũng xuống bước (4); không cần `IsVisitors`. (4) Phòng-đơn còn lại, theo thứ tự P, nhận phòng đầu tiên của C(p) sắp theo `Floor.Order`, `Room.Order`, mã phòng tăng dần; C(p) rỗng thì phòng-đơn nằm trong danh sách còn thiếu phòng. (5) Một phòng chỉ được gợi ý cho một phòng-đơn trong cùng lần tính. Kết quả trả danh sách (phòng-đơn, phòng gợi ý, nhãn "thông nhau") và danh sách phòng-đơn còn thiếu phòng vì không còn phòng trống. Gợi ý KHÔNG giữ chỗ: lúc áp dụng mỗi dòng kiểm lại dưới khoá. Thuật toán tham lam theo mã phòng-đơn có giới hạn đã biết ở BR-M06-205. | XF-02 bước 6; VW-19; INV-15; R6-06-08; D89 |
| BR-M06-139 | PHẢI | Áp dụng gợi ý chạy bằng lô theo M06-F11 (loại thao tác Xếp phòng tự động): mỗi dòng là một phòng-đơn và chạy TX-02 như BR-M06-042, ghi EV-02 mang `BatchId`. Dòng có phòng vừa bị phòng-đơn khác giữ nhận `ERR-ROOM` (thông điệp nêu `BookingReference` của đơn đang giữ) và vào bảng kết quả; các dòng khác vẫn chạy. Lô kết thúc phát EV-26. Hai phiên cùng áp dụng cho cùng một phòng cho đúng một phòng-đơn được gán. | XF-02 bước 6; XF-26; TX-02; TX-16; EV-02; EV-26 |
| BR-M06-140 | PHẢI | Người dùng sửa tay một dòng gợi ý sang phòng khác trong danh sách phòng trống (BR-M06-041) trước khi áp dụng; phòng-đơn nhóm Cuối hoặc Checkin KHÔNG có trong gợi ý. Phòng-đơn còn thiếu phòng sau khi áp dụng giữ nguyên Booked chưa có phòng và hiện huy hiệu Chưa gán phòng (BR-M06-017). Xếp phòng tự động KHÔNG đổi `Status` của phòng-đơn hay của đơn và KHÔNG ghi `RoomMoveHistory` (BR-M06-045). | XF-02 bước 6; INV-06; SM-01 |
| BR-M06-205 | PHẢI | Giới hạn đã biết của thuật toán gợi ý (D91, R9-06-24). Thuật toán của BR-M06-138 chọn phòng đầu tiên cho từng phòng-đơn theo mã tăng dần và không thử xếp lại, nên có thể báo thiếu phòng dù còn cách xếp hợp lệ. Ví dụ: hai phòng Deluxe cùng trống, phòng 501 từ 2026-11-16 đến 2026-11-21 và phòng 502 từ 2026-11-16 đến 2026-11-19; P1 cần 2026-11-16 đến 2026-11-19 và P2 cần 2026-11-16 đến 2026-11-21, P1 có mã nhỏ hơn: P1 nhận 501 (đứng trước 502 theo `Room.Order`), P2 chỉ còn 501 nên vào danh sách còn thiếu phòng, trong khi P1 vào 502 và P2 vào 501 là hợp lệ. Cách xử lý ở giai đoạn 1: lễ tân sửa tay dòng P1 sang 502 (có trong danh sách phòng trống của P1, BR-M06-140) rồi gán P2 vào 501 bằng M06-F03; hệ thống KHÔNG tự xếp lại và KHÔNG đổi thứ tự xử lý. Muốn tối ưu thì thêm thuật toán ghép cực đại ở giai đoạn sau [CẦN XÁC NHẬN: OQ-M06-058]. | XF-02 bước 6; VW-19; D91; R9-06-24 |

#### Luồng
Áp dụng LF-M06-03; mỗi dòng chạy TX-02 như luồng xếp phòng của M06-F03. Luồng xếp phòng tự động (XF-02 bước 6, XF-26):

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Ở hộp thoại đơn bấm Gợi ý xếp phòng | MOD-06 đọc VW-19 (BR-M06-138) và hiện bảng gợi ý; gợi ý rỗng (mọi phòng-đơn đều thiếu phòng) thì hiện "Không còn phòng trống đúng loại và khoảng ngày" và nút Áp dụng gợi ý khoá; đơn không có phòng-đơn Booked chưa gán phòng thì nút Gợi ý xếp phòng không hiện (điều kiện hiển thị ở bảng Hành động) |
| 2 | Người dùng | Xem gợi ý, sửa tay dòng nếu cần, chọn các dòng, bấm Áp dụng gợi ý | Hộp thoại xác nhận nêu số dòng (BR-M06-140) |
| 3 | MOD-06 | Tạo lô loại Xếp phòng tự động và chạy theo M06-F11 | Mỗi dòng một giao dịch TX-02 (BR-M06-139) |
| 4 | MOD-06 | Ghi kết quả từng dòng; ghi EV-02 mang `BatchId`; ghi EV-26 khi lô kết thúc | Dòng `ERR-ROOM` vào bảng kết quả, không chặn dòng khác |

#### Hậu điều kiện
Sau khi áp dụng: các phòng-đơn Đã xử lý có `RoomId` và dòng giá từ ngày hệ thống mang `RoomId` đó, vẫn Booked, không có `RoomMoveHistory`; phòng-đơn nhận `ERR-ROOM` hoặc còn thiếu phòng giữ nguyên chưa có phòng; EV-02 của mỗi dòng và EV-26 nằm trong `EventOutbox`. Tra gợi ý không đổi dữ liệu.

#### Nghiệm thu
AC-M06-001, AC-M06-002, AC-M06-003, AC-M06-004, AC-M06-005, AC-M06-006, AC-M06-007, AC-M06-008, AC-M06-009, AC-M06-010, AC-M06-011, AC-M06-012, AC-M06-013, AC-M06-014, AC-M06-162, AC-M06-214, AC-M06-215, AC-M06-216, AC-M06-217, AC-M06-342, AC-M06-343, AC-M06-344, AC-M06-373.

#### Nguồn
Hợp đồng luồng: XF-02 bước 6 (hàm gán phòng), VW-19 (thuật toán xác định), XF-26, TX-02, TX-16, EV-02, EV-26, INV-15, INV-06. SRS cũ chỉ có xếp phòng từng phòng-đơn (`01_Reservation.md` mục 3.1, BP-14); xếp phòng tự động là yêu cầu mới của quy mô vài trăm phòng.

