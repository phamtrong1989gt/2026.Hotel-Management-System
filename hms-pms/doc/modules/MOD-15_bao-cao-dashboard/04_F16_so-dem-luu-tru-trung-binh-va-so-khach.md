---
part_of: MOD-15
file: 04_F16_so-dem-luu-tru-trung-binh-va-so-khach.md
kind: function
function: M15-F16
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F16.md]
---
### M15-F16 Số đêm lưu trú trung bình và số khách

#### Mục đích
Cho quản lý khách sạn và chủ sở hữu xem, trong một khoảng ngày, mỗi phòng-đơn thuê ngày đã trả phòng (Checkout) ở trung bình bao nhiêu đêm và có trung bình bao nhiêu khách, theo loại phòng, để biết độ dài lưu trú và số người mỗi phòng. Công thức viết tường minh ở BR-M15-127 để kế toán và quản lý cùng kiểm lại.

#### Tác nhân và tiền điều kiện
Quản lý khách sạn, chủ sở hữu. Phạm vi `per_hotel`: người dùng chọn khách sạn trong bộ lọc và đổi được (D21). Tiền điều kiện: người dùng đã đăng nhập qua core; khách sạn thuộc tập được gán nếu core đã cấu hình (INV-05); khách sạn đã có ngày hệ thống (BR-M15-006).

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M15-F16-VIEW | Ô chọn Khách sạn; ô chọn Từ ngày và Đến ngày; ô chọn nhiều Loại phòng; nút Xem; bảng kết quả; phân trang | Chọn bộ lọc, chạy và xem số đêm và số khách trung bình theo loại phòng | Luôn hiện, chỉ đọc. Nút Xem khoá khi chưa chọn khách sạn, khi khách sạn chưa có ngày hệ thống hoặc khi đang chạy (bộ lọc sai thì báo lỗi dưới ô khi bấm Xem, BR-M15-006) |
| M15-F16-EXPORT | Nút Xuất | Xuất bảng đang xem ra tệp Excel (LF-M15-02) | Khoá khi báo cáo chưa chạy hoặc đang lỗi |
| M15-F16-PRINT | Nút In | In bảng đang xem (LF-M15-02) | Khoá khi báo cáo chưa chạy hoặc đang lỗi |
| - | Nút Đặt lại bộ lọc | Đưa các ô lọc về giá trị mặc định, giữ nguyên khách sạn đang chọn | Luôn hiện |

#### Trường dữ liệu

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `HotelId` (ô Khách sạn) | int | có | khách sạn thuộc tập xem được | khách sạn dùng gần nhất trong phiên | BR-M15-001, BR-M15-002, BR-M15-003 |
| `FromDate` (Từ ngày) | date | có | không lớn hơn `ToDate`; khoảng tối đa 366 ngày | ngày đầu của tháng chứa D | BR-M15-006, BR-M15-007, BR-M15-126 |
| `ToDate` (Đến ngày) | date | có | không lớn hơn D | D | BR-M15-006, BR-M15-126 |
| `RoomTypeIds` (Loại phòng) | danh sách `RoomType.Id`, chọn nhiều | không | loại phòng của khách sạn đang chọn, gồm cả loại Ngừng sử dụng | rỗng, nghĩa là mọi loại | BR-M15-015, BR-M15-126 |
| Loại phòng | chuỗi, chỉ hiển thị | không | `RoomType.Name` tra theo `Id` | tính khi nạp | BR-M15-126 |
| Số phòng-đơn | int, chỉ hiển thị | không | số phòng-đơn của tập, số nguyên không âm | tính khi nạp | BR-M15-126 |
| Tổng số đêm | int, chỉ hiển thị | không | tổng số đêm của các phòng-đơn của tập | tính khi nạp | BR-M15-127 |
| Số đêm trung bình | decimal hai chữ số thập phân, chỉ hiển thị | không | "-" khi Số phòng-đơn bằng 0 | tính khi nạp | BR-M15-127 |
| Tổng số khách | int, chỉ hiển thị | không | tổng `GuestCount` của các phòng-đơn của tập | tính khi nạp | BR-M15-127 |
| Số khách trung bình | decimal hai chữ số thập phân, chỉ hiển thị | không | "-" khi Số phòng-đơn bằng 0 | tính khi nạp | BR-M15-127 |
| Phòng-đơn thuê giờ không tính | int, chỉ hiển thị | không | số phòng-đơn Checkout thuê giờ có ngày trả trong kỳ; hiện một lần dưới bảng | tính khi nạp | BR-M15-126 |
| Hàng Tổng | chỉ hiển thị | không | công thức trên tổng của cả kỳ, không phải trung bình các dòng | tính khi nạp | BR-M15-007, BR-M15-127 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M15-001, BR-M15-002, BR-M15-003, BR-M15-004, BR-M15-005, BR-M15-006, BR-M15-007, BR-M15-008, BR-M15-009, BR-M15-010, BR-M15-011, BR-M15-012, BR-M15-013, BR-M15-014, BR-M15-015, BR-M15-016.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M15-126 | PHẢI | `Đến ngày` KHÔNG lớn hơn ngày hệ thống D. Mặc định `Từ ngày` là ngày đầu của tháng chứa D và `Đến ngày` là D. Tập phòng-đơn của kỳ là mọi phòng-đơn trong VW-03 thoả: cùng khách sạn; `Status` Checkout (4); `RentalType` Day (0); ngày của `CheckOutTime` (ngày trả phòng) nằm trong khoảng `Từ ngày` đến `Đến ngày`; thuộc loại phòng của ô Loại phòng khi ô này có chọn. Phòng-đơn Booked, Checkin, Cancel, NoShow KHÔNG vào vì chưa có lưu trú trọn vẹn; phòng-đơn thuê giờ KHÔNG vào vì không có đơn vị đêm (cùng lý do với BR-M15-028), và số phòng-đơn Checkout thuê giờ có ngày trả trong kỳ hiện một lần dưới bảng để người xem biết phần bị loại. Kỳ tính theo ngày trả phòng đã lưu (`CheckOutTime`) nên phòng-đơn đã trả trong kỳ vào đúng một kỳ; thẻ Khách đi (BR-M15-053) và Phòng đi của M15-F07 tính theo ngày bấm Check-out (`StatusDateSystem`, hợp đồng 0.4.46), hai nguồn ngày chỉ lệch ở phòng-đơn trả muộn hoặc rời sớm so với ngày dự kiến. Khi khoảng có ngày D, hàng Tổng hiện chú thích "Gồm ngày hệ thống chưa đóng: số liệu của ngày [D] là Tạm tính." vì phòng-đơn trả phòng trong ngày D còn thay đổi. | D78; VW-03; SM-01; BR-M15-028; BR-M15-053 |
| BR-M15-127 | PHẢI | Công thức: (a) Số đêm của một phòng-đơn bằng số ngày giữa ngày của `CheckOutTime` và ngày của `CheckInTime` (ngày trả trừ ngày nhận, cùng cách tính với cột Số đêm của BR-M15-052), không âm; phòng-đơn trả cùng ngày nhận có số đêm bằng 0 và vẫn nằm trong tập. (b) Tổng số đêm của một dòng bằng tổng số đêm của các phòng-đơn của dòng. (c) Số đêm trung bình của một dòng bằng Tổng số đêm của dòng chia Số phòng-đơn của dòng. (d) Số khách của một phòng-đơn là `GuestCount` (số khách đang gán cho phòng-đơn, VW-03), không phải số người lớn hay trẻ em của đơn (hợp đồng 0.4.46: số khách của báo cáo là số khách đã gán, Check-in chỉ cảnh báo mềm khi số đã gán nhỏ hơn Người lớn cộng Trẻ em); `GuestCount` chỉ gồm khách chưa gỡ khỏi phòng-đơn, nên Số khách trung bình là số khách đang gán lúc xem, khác số khách đã ở trong kỳ của M15-F14 [CẦN XÁC NHẬN: OQ-M15-033]; phòng-đơn chưa gán khách có `GuestCount` bằng 0 và vẫn nằm trong mẫu số. (e) Số khách trung bình của một dòng bằng Tổng số khách của dòng chia Số phòng-đơn của dòng. (f) Hàng Tổng dùng cùng công thức trên tổng các dòng (tổng số đêm chia tổng số phòng-đơn), KHÔNG phải trung bình cộng các số trung bình. Hai số trung bình làm tròn nửa lên hai chữ số thập phân từ các tổng chưa làm tròn (BR-M15-009); mẫu số bằng 0 thì hiện "-" (BR-M15-008). Thứ tự dòng: Số phòng-đơn giảm dần, bằng nhau thì theo tên loại phòng tăng dần. Việc tính cả phòng-đơn 0 đêm và 0 khách vào mẫu số là lựa chọn của người viết [CẦN XÁC NHẬN: OQ-M15-033]. | D78; BR-M15-008; BR-M15-009; BR-M15-052 |
| BR-M15-128 | PHẢI | Cách tính ở máy chủ, đọc theo hợp đồng 0.4.35 (D79) tại cùng mốc đọc, mỗi truy vấn kèm `HotelId` của báo cáo (INV-05): đọc VW-03 dạng danh sách theo trang lọc `Status` Checkout, `RentalType` Day, khoảng ngày trả từ `Từ ngày` đến `Đến ngày` (hai đầu tính cả) và loại phòng của ô Loại phòng, không đọc khoảng ngày giao rồi giữ lại; với mỗi dòng tính số đêm theo BR-M15-127 và lấy `GuestCount`, cộng dồn theo `RoomTypeId` từng trang rồi bỏ trang, KHÔNG giữ toàn bộ dòng. Số phòng-đơn thuê giờ không tính lấy từ tổng số dòng (DC-14) của một lần đọc VW-03 lọc `Status` Checkout, `RentalType` Hour và khoảng ngày trả của kỳ, không đọc dòng. Dạng đếm nhóm của VW-03 KHÔNG dùng ở báo cáo này: nó đếm phòng-đơn theo từng đêm và nhóm của nó có chiều ngày nên tổng `GuestCount` trả kèm là số khách-đêm, không cho số phòng-đơn và Tổng số khách của phòng-đơn. Ô Loại phòng chọn nhiều thì mỗi loại phòng đã chọn một lần đọc VW-03 rồi cộng kết quả (VW-03 lọc một loại phòng mỗi lần); ô trống thì đọc không lọc loại phòng. Phần cộng dồn theo trang là ngoại lệ có tên còn lại của BR-M15-007. Tên loại phòng đọc qua VW-07 theo `Id` nên loại Ngừng sử dụng vẫn hiện đúng tên (BR-M15-015). Tổng các dòng PHẢI bằng hàng Tổng ở Số phòng-đơn, Tổng số đêm và Tổng số khách; khác nhau hoặc một truy vấn lỗi thì báo "Lỗi tính báo cáo, vui lòng thử lại." và không hiện số (BR-M15-011). | D78; D79; BR-M15-005; BR-M15-007; BR-M15-010; BR-M15-011; DC-14; INV-05 |

#### Luồng
Áp dụng LF-M15-01, LF-M15-02. Các bước tính riêng của chức năng:

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Hệ thống | Đọc VW-03 dạng danh sách lọc phòng-đơn Checkout thuê ngày của khách sạn có khoảng ngày trả từ `Từ ngày` đến `Đến ngày` và áp ô Loại phòng; lấy tổng số dòng của lần đọc phòng-đơn Checkout thuê giờ cùng khoảng ngày trả | Tập phòng-đơn Checkout của kỳ; số phòng-đơn thuê giờ bị loại (BR-M15-126, BR-M15-128) |
| 2 | Hệ thống | Tính số đêm của từng phòng-đơn thuê ngày và lấy `GuestCount` | Số đêm và số khách của từng phòng-đơn (BR-M15-127) |
| 3 | Hệ thống | Cộng theo loại phòng; đọc VW-07 lấy tên loại phòng | Số phòng-đơn, Tổng số đêm, Tổng số khách của từng dòng (BR-M15-128) |
| 4 | Hệ thống | Tính hai số trung bình của từng dòng và của hàng Tổng, kiểm tổng các dòng bằng hàng Tổng | Bảng kết quả; khác nhau: báo lỗi, không hiện số (BR-M15-127, BR-M15-128) |

#### Hậu điều kiện
Không dữ liệu nào đổi. Người dùng thấy số phòng-đơn, tổng và trung bình số đêm, tổng và trung bình số khách theo loại phòng của đúng khách sạn đã chọn, kèm "Số liệu lúc" và ngày hệ thống. Xuất và In sinh nhật ký thao tác của core (BR-M15-013).

#### Nghiệm thu
AC-M15-001, AC-M15-002, AC-M15-003, AC-M15-004, AC-M15-005, AC-M15-006, AC-M15-007, AC-M15-008, AC-M15-009, AC-M15-010, AC-M15-011, AC-M15-012, AC-M15-014, AC-M15-015, AC-M15-017, AC-M15-018, AC-M15-019, AC-M15-020, AC-M15-092, AC-M15-093, AC-M15-094, AC-M15-146, AC-M15-147, AC-M15-148, AC-M15-149, AC-M15-150, AC-M15-156, AC-M15-207.

#### Nguồn
Quyết định D78 (người dùng, 2026-11-18: bốn báo cáo thống kê, trong đó số đêm lưu trú trung bình và số khách); hợp đồng luồng 0.4.34: VW-03 (`GuestCount`, ngày nhận, ngày trả), VW-07, SM-01, XF-10; quy tắc BR-M15-028, BR-M15-052, BR-M15-053. Bản cũ chưa có báo cáo này. Quyết định D79 (người dùng, 2026-11-19) và hợp đồng luồng 0.4.35: VW-03 (lọc theo khoảng ngày trả), INV-05.

