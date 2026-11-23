---
part_of: MOD-15
file: 04_F14_khach-theo-quoc-tich-va-hang-khach.md
kind: function
function: M15-F14
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F14.md]
---
### M15-F14 Khách theo quốc tịch và hạng khách

#### Mục đích
Cho quản lý khách sạn và chủ sở hữu xem số khách khác nhau đã lưu trú trong một khoảng ngày, nhóm theo quốc tịch (kèm cờ khách trong nước) hoặc theo hạng khách, để biết cơ cấu khách. Báo cáo chỉ hiện số đếm, không liệt kê khách và không hiện dữ liệu cá nhân; khách đã ẩn danh hoá hiện ở một dòng riêng.

#### Tác nhân và tiền điều kiện
Quản lý khách sạn, chủ sở hữu. Phạm vi `per_hotel`: người dùng chọn khách sạn trong bộ lọc và đổi được (D21); hồ sơ khách thuộc đúng một khách sạn nên mỗi lần xem chỉ đếm khách của khách sạn đang chọn (D75). Tiền điều kiện: người dùng đã đăng nhập qua core; khách sạn thuộc tập được gán nếu core đã cấu hình (INV-05); khách sạn đã có ngày hệ thống (BR-M15-006).

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M15-F14-VIEW | Ô chọn Khách sạn; ô chọn Từ ngày và Đến ngày; ô chọn Xem theo (Theo quốc tịch, Theo hạng khách); nút Xem; khối tổng hợp; bảng kết quả; phân trang | Chọn bộ lọc, chạy và xem số khách theo quốc tịch hoặc hạng khách | Luôn hiện, chỉ đọc. Nút Xem khoá khi chưa chọn khách sạn, khi khách sạn chưa có ngày hệ thống hoặc khi đang chạy (bộ lọc sai thì báo lỗi dưới ô khi bấm Xem, BR-M15-006) |
| M15-F14-EXPORT | Nút Xuất | Xuất khối tổng hợp và bảng đang xem ra tệp Excel (LF-M15-02) | Khoá khi báo cáo chưa chạy hoặc đang lỗi |
| M15-F14-PRINT | Nút In | In khối tổng hợp và bảng đang xem (LF-M15-02) | Khoá khi báo cáo chưa chạy hoặc đang lỗi |
| - | Nút Đặt lại bộ lọc | Đưa các ô lọc về giá trị mặc định, giữ nguyên khách sạn đang chọn | Luôn hiện |

#### Trường dữ liệu

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `HotelId` (ô Khách sạn) | int | có | khách sạn thuộc tập xem được | khách sạn dùng gần nhất trong phiên | BR-M15-001, BR-M15-002, BR-M15-003 |
| `FromDate` (Từ ngày) | date | có | không lớn hơn `ToDate`; khoảng tối đa 366 ngày | ngày đầu của tháng chứa D | BR-M15-006, BR-M15-007, BR-M15-115 |
| `ToDate` (Đến ngày) | date | có | không lớn hơn D | D | BR-M15-006, BR-M15-115 |
| `ViewMode` (Xem theo) | tinyint | có | 0 là Theo quốc tịch; 1 là Theo hạng khách | 0 | BR-M15-115, BR-M15-117 |
| Quốc tịch | chuỗi, chỉ hiển thị | không | `Nationality.Name` tra theo `Id` nên có cả quốc tịch Ngừng sử dụng; chỉ ở cách xem Theo quốc tịch | tính khi nạp | BR-M15-117 |
| Trong nước | chuỗi, chỉ hiển thị | không | "Có" khi `Nationality.IsDomestic` true, "Không" khi false; trống ở dòng "Đã ẩn danh hoá" | tính khi nạp | BR-M15-117 |
| Hạng khách | chuỗi, chỉ hiển thị | không | `GuestClass.Name` tra theo `Id`; "Chưa phân hạng" khi hồ sơ khách không có hạng; chỉ ở cách xem Theo hạng khách | tính khi nạp | BR-M15-117 |
| Nổi bật | chuỗi, chỉ hiển thị | không | "Có" khi `GuestClass.IsHighlighted` true, ngược lại "Không"; chỉ ở cách xem Theo hạng khách | tính khi nạp | BR-M15-117 |
| Số khách | int, chỉ hiển thị | không | số hồ sơ khách khác nhau, số nguyên không âm | tính khi nạp | BR-M15-116 |
| Tỷ trọng (%) | decimal một chữ số thập phân, chỉ hiển thị | không | "-" khi Số khách của hàng Tổng bằng 0 | tính khi nạp | BR-M15-118 |
| Khối tổng hợp đầu bảng | int, chỉ hiển thị | không | Khách trong nước, Khách nước ngoài, Đã ẩn danh hoá, Tổng số khách, Phòng-đơn lưu trú chưa gán khách | tính khi nạp | BR-M15-118 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M15-001, BR-M15-002, BR-M15-003, BR-M15-004, BR-M15-005, BR-M15-006, BR-M15-007, BR-M15-008, BR-M15-009, BR-M15-010, BR-M15-011, BR-M15-012, BR-M15-013, BR-M15-014, BR-M15-015, BR-M15-016.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M15-115 | PHẢI | `Đến ngày` KHÔNG lớn hơn ngày hệ thống D. Mặc định `Từ ngày` là ngày đầu của tháng chứa D và `Đến ngày` là D. Ô Xem theo chọn một trong hai cách: Theo quốc tịch hoặc Theo hạng khách; mỗi cách là một bảng, cả hai cùng có khối tổng hợp đầu bảng. Báo cáo KHÔNG có ô tìm khách, KHÔNG liệt kê khách và KHÔNG có hộp thoại chi tiết: chỉ hiện số đếm. Khi khoảng có ngày D, hàng Tổng hiện chú thích "Gồm ngày hệ thống chưa đóng: số liệu của ngày [D] là Tạm tính." vì khách đang ở ngày D có thể còn thay đổi. | D78; DC-01; BR-M15-012 |
| BR-M15-116 | PHẢI | Khách lưu trú trong kỳ là hồ sơ khách (`CustomerId`) có ít nhất một dòng trong VW-21 ở một phòng-đơn trong VW-03 thoả: cùng khách sạn; `Status` Checkin (3) hoặc Checkout (4); ngày của `CheckInTime` không sau `Đến ngày` và ngày của `CheckOutTime` không trước `Từ ngày` (cả phòng-đơn thuê ngày lẫn thuê giờ; phòng-đơn Checkin chưa trả thì `CheckOutTime` là giờ trả dự kiến). Dòng khách chỉ tính khi khách còn ở phòng-đơn trong kỳ theo định nghĩa khách của phòng-đơn ở BR-M15-063: ngày của giờ vào riêng của khách (trống thì lấy `CheckInTime` của phòng-đơn) không sau `Đến ngày` và ngày của giờ rời riêng (trống thì lấy `CheckOutTime` của phòng-đơn) không trước `Từ ngày`; khách đã gỡ khỏi phòng-đơn trước `Từ ngày` không tính [CẦN XÁC NHẬN: OQ-M15-033]. Số khách đếm theo hồ sơ khác nhau: một khách ở nhiều phòng-đơn, nhiều đêm hoặc nhiều lần trong kỳ chỉ đếm một lần. Hồ sơ của hai khách sạn là hai hồ sơ độc lập, không tự liên kết và không gộp (D75), nên khách ở hai khách sạn chỉ được đếm ở khách sạn đang xem. Khách đã gộp vào hồ sơ giữ đã được MOD-06 đổi tham chiếu (EV-30) nên không đếm hai lần. Phòng-đơn Booked, Cancel, NoShow không có khách lưu trú. Phòng-đơn thuộc tập mà chưa gán khách nào (chỉ còn từ dữ liệu cũ hoặc khi mọi khách đã gỡ, vì Check-in từ D88 chặn phòng-đơn không có khách) không thêm khách, và được đếm ở dòng "Phòng-đơn lưu trú chưa gán khách" của khối tổng hợp. | D78; VW-03; VW-21; SM-01; D75; EV-30 |
| BR-M15-117 | PHẢI | Quốc tịch và hạng của khách đọc từ hồ sơ khách `NationalityId` và `GuestClassId` qua VW-09 kèm `HotelId` của báo cáo (OQ-M15-032 đã đóng); tên quốc tịch, cờ `IsDomestic`, tên hạng và cờ `IsHighlighted` tra theo `Id` ở VW-10 nên bản ghi Ngừng sử dụng vẫn hiện đúng tên (BR-M15-015). Cách xem Theo quốc tịch: mỗi quốc tịch có khách một dòng, kèm cột Trong nước; cách xem Theo hạng khách: mỗi hạng một dòng, hồ sơ khách không có hạng vào dòng "Chưa phân hạng". Khách có `IsAnonymized` true vào MỘT dòng riêng "Đã ẩn danh hoá" ở cả hai cách xem và KHÔNG chia theo quốc tịch hay hạng, dù hồ sơ còn giữ hai cột này sau ẩn danh hoá, để số đếm không giúp suy ra ai là chủ hồ sơ đã ẩn danh; dòng này vào hàng Tổng. Thứ tự dòng: Số khách giảm dần, bằng nhau thì theo tên tăng dần; "Chưa phân hạng" và "Đã ẩn danh hoá" ở cuối. Số khách của báo cáo là số khách đã gán cho phòng-đơn (dòng của VW-21), không phải số nhập `Adults`, `Childrens`, `Babies` (hợp đồng 0.4.46); Check-in chỉ cảnh báo mềm khi số đã gán nhỏ hơn Người lớn cộng Trẻ em nên số khách của báo cáo có thể thấp hơn số nhập khi lễ tân bỏ qua cảnh báo. Báo cáo KHÔNG hiện họ tên, số giấy tờ, điện thoại, email, ngày sinh hay địa chỉ của khách (BR-M15-012). Việc gộp khách đã ẩn danh hoá vào một dòng riêng và việc tính cả phòng-đơn thuê giờ vào khách lưu trú là lựa chọn của người viết [CẦN XÁC NHẬN: OQ-M15-033]. | D78; VW-09; VW-10; INV-22; D75 |
| BR-M15-118 | PHẢI | Khối tổng hợp đầu bảng, tính một lần cho kỳ và không đổi theo ô Xem theo: Khách trong nước là số khách chưa ẩn danh hoá có quốc tịch `IsDomestic` true; Khách nước ngoài là số khách chưa ẩn danh hoá có quốc tịch `IsDomestic` false; Đã ẩn danh hoá là số khách `IsAnonymized` true; Tổng số khách là tổng ba số; Phòng-đơn lưu trú chưa gán khách là số phòng-đơn của BR-M15-116 không có dòng khách nào. Tỷ trọng (%) của một dòng bằng Số khách của dòng chia Tổng số khách nhân 100, làm tròn nửa lên một chữ số thập phân; hàng Tổng hiện 100.0 khi Tổng số khách khác 0, ngược lại "-" (BR-M15-008); tổng các tỷ trọng có thể lệch 100.0 một chút do làm tròn. Tổng các dòng của bảng PHẢI bằng Tổng số khách của khối tổng hợp; khác nhau thì báo lỗi theo BR-M15-011. | D78; BR-M15-008; BR-M15-011; BR-M15-041 |
| BR-M15-119 | PHẢI | Cách tính ở máy chủ, đọc các dạng của hợp đồng 0.4.35 (D79) tại cùng mốc đọc, mỗi truy vấn kèm `HotelId` của báo cáo (INV-05). (a) Phòng-đơn giao khoảng: đọc VW-21 theo khoảng ngày giao từ `Từ ngày` đến `Đến ngày` của phòng-đơn (nửa mở [ngày nhận, ngày trả); phòng-đơn có ngày nhận bằng ngày trả giao khoảng khi ngày nhận nằm trong kỳ, theo quy ước của VW-03) lọc `Status` của phòng-đơn là Checkin và Checkout (mỗi dòng trả kèm `Status`), lấy `ReservationRoomId`, `CustomerId` cùng `CheckInTime` và `CheckOutTime` riêng của khách rồi giữ dòng khách thoả BR-M15-116. (b) Phòng-đơn trả đúng `Từ ngày`: phòng-đơn có ngày trả bằng `Từ ngày` và ngày nhận trước `Từ ngày` thoả BR-M15-116 nhưng không giao khoảng nửa mở nên không có ở (a); máy chủ đọc VW-03 dạng danh sách lọc `Status` Checkin hoặc Checkout và khoảng ngày trả từ `Từ ngày` đến `Từ ngày`, giữ phòng-đơn có ngày nhận trước `Từ ngày`, rồi đọc VW-21 theo danh sách `ReservationId` của chúng (mỗi lần từ 1 đến 100 mã đơn; danh sách rỗng hoặc quá 100 mã bị từ chối, nên không gọi khi phần này không có phòng-đơn) và giữ dòng của đúng các phòng-đơn đó. (c) Đếm: khử trùng `CustomerId` của (a) và (b); số phòng-đơn của tập bằng tổng số dòng (DC-14) của VW-03 dạng danh sách lọc `Status` Checkin hoặc Checkout và khoảng ngày giao của kỳ, cộng số phòng-đơn của (b); Phòng-đơn lưu trú chưa gán khách bằng số phòng-đơn của tập trừ số `ReservationRoomId` khác nhau có dòng khách. (d) Đọc VW-09 kèm `HotelId` lấy `NationalityId`, `GuestClassId`, `IsAnonymized` của các khách khác nhau theo danh sách tối đa 100 mã khách mỗi lần (hợp đồng 0.4.40; danh sách rỗng hoặc quá 100 bị từ chối); tra VW-10 theo `Id`. Máy chủ cộng dồn từng trang của VW-21, chỉ giữ tập mã khách và tập mã phòng-đơn có khách, KHÔNG giữ dòng khách; phần này là ngoại lệ có tên còn lại của BR-M15-007. Một truy vấn lỗi hoặc quá thời gian thì báo "Lỗi tính báo cáo, vui lòng thử lại." và không hiện số (BR-M15-011). | D78; D79; BR-M15-007; BR-M15-010; DC-14; INV-05 |
| BR-M15-160 | PHẢI | Cột của VW-09 mà MOD-15 đọc (hợp đồng 0.4.41, D89; mọi truy vấn kèm `HotelId` của báo cáo, D75). VW-09 chia cột ba nhóm và mỗi module chỉ đọc nhóm của mình; MOD-15 đọc nhóm (a) nguồn khách và đối tác (`PartnerGroup`, `Partner`) và nhóm (b) khách ở mức nhận diện, trong nhóm (b) chỉ xin `Id`, `FullName`, `NationalityId`, `GuestClassId` và `IsAnonymized` (M15-F14 dùng `Id`, `NationalityId`, `GuestClassId` và `IsAnonymized`, không dùng `FullName` vì báo cáo không hiện họ tên (BR-M15-117), dù cột này nằm trong danh sách cố định; báo cáo khác chỉ cần `Id` và `FullName`). MOD-15 KHÔNG xin nhóm (c) liên hệ và giấy tờ: điện thoại, email, địa chỉ, ngày sinh, `Sex`, số giấy tờ (VW-09 trả nguyên văn, D90), `IdDocRevision`, đồng ý nhận thông báo kèm `ConsentSource`; cũng không xin `IdentificationType`, nhãn chăm sóc khách hàng và `MergedIntoId` vì không báo cáo nào cần (khách đã gộp đã được MOD-06 đổi tham chiếu, BR-M15-116). Mỗi lời gọi VW-09 của MOD-15 mang danh sách cột cố định gồm cột nhóm (a) và nhóm (b) nêu trên; không báo cáo nào hiển thị, xuất hay in cột ngoài danh sách đó (BR-M15-012). | VW-09; D75; D89; D90; BR-M15-012; BR-M15-117 |

#### Luồng
Áp dụng LF-M15-01, LF-M15-02. Các bước tính riêng của chức năng:

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Hệ thống | Đọc VW-21 theo khoảng ngày giao của kỳ lọc `Status` của phòng-đơn là Checkin và Checkout; đọc VW-03 dạng danh sách lọc khoảng ngày trả từ `Từ ngày` đến `Từ ngày`, giữ phòng-đơn Checkin hoặc Checkout có ngày nhận trước `Từ ngày`, rồi đọc VW-21 theo danh sách mã đơn của chúng | Tập phòng-đơn lưu trú trong kỳ và dòng khách của chúng (BR-M15-116, BR-M15-119) |
| 2 | Hệ thống | Khử trùng `CustomerId`; đếm số phòng-đơn của tập (tổng số dòng của VW-03 dạng danh sách lọc khoảng ngày giao, cộng phần trả đúng `Từ ngày`) và số phòng-đơn có dòng khách | Tập khách khác nhau; số phòng-đơn chưa gán khách (BR-M15-116, BR-M15-119) |
| 3 | Hệ thống | Đọc VW-09 kèm `HotelId` lấy quốc tịch, hạng và cờ ẩn danh hoá; tra tên và cờ ở VW-10 | Mỗi khách có quốc tịch và hạng, hoặc thuộc dòng "Đã ẩn danh hoá" (BR-M15-117) |
| 4 | Hệ thống | Đếm khách theo cách xem đã chọn, tính khối tổng hợp, tỷ trọng và sắp thứ tự | Bảng kết quả (BR-M15-117, BR-M15-118) |
| 5 | Hệ thống | Kiểm tổng các dòng bằng Tổng số khách | Khác nhau: báo lỗi, không hiện số (BR-M15-118) |

#### Hậu điều kiện
Không dữ liệu nào đổi. Người dùng thấy số khách khác nhau của đúng khách sạn đã chọn theo quốc tịch hoặc hạng khách, kèm "Số liệu lúc" và ngày hệ thống; không màn hình, tệp hay bản in nào có dữ liệu cá nhân của khách. Xuất và In sinh nhật ký thao tác của core (BR-M15-013).

#### Nghiệm thu
AC-M15-001, AC-M15-002, AC-M15-003, AC-M15-004, AC-M15-005, AC-M15-006, AC-M15-007, AC-M15-008, AC-M15-009, AC-M15-010, AC-M15-011, AC-M15-012, AC-M15-014, AC-M15-015, AC-M15-016, AC-M15-017, AC-M15-018, AC-M15-019, AC-M15-020, AC-M15-092, AC-M15-093, AC-M15-094, AC-M15-135, AC-M15-136, AC-M15-137, AC-M15-138, AC-M15-139, AC-M15-152, AC-M15-205, AC-M15-221, AC-M15-225.

#### Nguồn
Quyết định D78 (người dùng, 2026-11-18: bốn báo cáo thống kê, trong đó khách theo quốc tịch kèm cờ khách trong nước và hạng khách); hợp đồng luồng 0.4.34: VW-03, VW-09, VW-10 (`Nationality.IsDomestic`, `GuestClass.IsHighlighted`), VW-21, SM-01, INV-22, INV-37, EV-30, D75. Bản cũ chưa có báo cáo này. Quyết định D79 (người dùng, 2026-11-19) và hợp đồng luồng 0.4.35: VW-03 (lọc theo khoảng ngày trả), VW-21 (lọc theo danh sách mã đơn hoặc khoảng ngày giao kèm `Status`), INV-05.

