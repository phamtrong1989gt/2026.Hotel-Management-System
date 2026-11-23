---
part_of: MOD-15
file: 04_F10_dashboard-cua-quan-ly-khach-san.md
kind: function
function: M15-F10
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F10.md]
---
### M15-F10 Dashboard của quản lý khách sạn

#### Mục đích
Cho GM và Owner thấy trên một màn hình, mỗi ngày, bốn số: tỷ lệ lấp đầy, ADR, RevPAR và số phòng trống ngày mai, kèm số lũy kế tháng, và số hồ sơ khai báo lưu trú quá hạn theo loại khách. Từ mỗi thẻ chỉ số mở được báo cáo chi tiết tương ứng; từ thẻ khai báo quá hạn mở được danh sách của MOD-07.

#### Tác nhân và tiền điều kiện
GM, Owner. Phạm vi `per_hotel`: người dùng chọn khách sạn trong bộ lọc và đổi được (D21). Tiền điều kiện: người dùng đã đăng nhập qua core; khách sạn thuộc tập được gán nếu core đã cấu hình (INV-05); khách sạn đã có ngày hệ thống (BR-M15-006).

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M15-F10-VIEW | Ô chọn Khách sạn; ô chọn Ngày xem; nút Làm mới; bốn thẻ chỉ số; thẻ Khai báo quá hạn; bảng Phòng trống ngày mai theo loại phòng | Chọn khách sạn và ngày, nạp và xem Dashboard | Luôn hiện, chỉ đọc. Nút Làm mới khoá khi chưa chọn khách sạn, khi khách sạn chưa có ngày hệ thống hoặc khi đang nạp |
| - | Nút Xem chi tiết trên thẻ Tỷ lệ lấp đầy, thẻ ADR, thẻ RevPAR | Mở báo cáo Công suất phòng, ADR, RevPAR của chính MOD-15 với khách sạn đang chọn và khoảng từ ngày đầu tháng tới Ngày xem; quyền mở do từng báo cáo kiểm | Luôn hiện trên ba thẻ; thẻ Số phòng trống ngày mai không có nút này |
| - | Nút Xem danh sách trên thẻ Khai báo quá hạn | Điều hướng sang màn danh sách khai báo lưu trú của MOD-07 (bộ lọc quá hạn); không ghi gì; quyền xem do MOD-07 kiểm | Luôn hiện trên thẻ Khai báo quá hạn |
| - | Nút Đặt lại bộ lọc | Đưa ô Ngày xem về D, giữ nguyên khách sạn đang chọn | Luôn hiện |

#### Trường dữ liệu

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `HotelId` (ô Khách sạn) | int | có | khách sạn thuộc tập xem được | khách sạn dùng gần nhất trong phiên | BR-M15-001, BR-M15-002, BR-M15-003 |
| `ViewDate` (Ngày xem) | date | có | không lớn hơn D | D | BR-M15-006, BR-M15-079 |
| Nhãn số liệu | chuỗi, chỉ hiển thị | không | "Đã chốt", "Tạm tính" hoặc "Chưa có số chốt" | tính khi nạp | BR-M15-084 |
| Thẻ Tỷ lệ lấp đầy: Công suất (%), Phòng bán trên Phòng khả dụng, Lũy kế tháng (%) | decimal một chữ số thập phân và int; chỉ hiển thị | không | "-" khi mẫu số bằng 0 | tính khi nạp | BR-M15-080 |
| Thẻ ADR: ADR, Lũy kế tháng | số tiền VND, chỉ hiển thị | không | "-" khi Phòng bán bằng 0 hoặc khi chưa ghi tiền phòng của Ngày xem (BR-M15-152) | tính khi nạp | BR-M15-081, BR-M15-152 |
| Thẻ RevPAR: RevPAR, Lũy kế tháng | số tiền VND, chỉ hiển thị | không | "-" khi Phòng khả dụng bằng 0 hoặc khi chưa ghi tiền phòng của Ngày xem (BR-M15-152) | tính khi nạp | BR-M15-082, BR-M15-152 |
| Thẻ Số phòng trống ngày mai | int, chỉ hiển thị | không | số nguyên không âm | tính khi nạp | BR-M15-083 |
| Thẻ Khai báo quá hạn: Tổng, Việt Nam, Nước ngoài, Chưa có khách | int, chỉ hiển thị | không | số hồ sơ khai báo lưu trú quá hạn tại "Số liệu lúc", không theo Ngày xem | tính khi nạp | BR-M15-090 |
| Bảng ngày mai: Loại phòng, Phòng khả dụng, Phòng bị giữ, Phòng trống | chuỗi và int, chỉ hiển thị | không | `RoomType.Name`; `TotalRooms`; `HeldRooms`; `FreeRooms` (khi `HeldRooms` lớn hơn `TotalRooms` hiện "Vượt N phòng") | tính khi nạp | BR-M15-083 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M15-001, BR-M15-002, BR-M15-003, BR-M15-004, BR-M15-005, BR-M15-006, BR-M15-007, BR-M15-008, BR-M15-009, BR-M15-010, BR-M15-011, BR-M15-012, BR-M15-013, BR-M15-014, BR-M15-015, BR-M15-016.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M15-079 | PHẢI | Dashboard tính cho đúng một khách sạn và một Ngày xem, `Ngày xem` KHÔNG lớn hơn D, mặc định D. Dashboard nạp khi mở và mỗi lần bấm Làm mới hoặc đổi khách sạn hoặc đổi ngày; giai đoạn 1 KHÔNG tự nạp lại định kỳ (đẩy tức thời là nâng cấp sau). Khách sạn chưa có ngày hệ thống thì hiện "Khách sạn chưa có ngày hệ thống" thay cho các thẻ. | `M14_VanHanhThucChien.md` mục 1 điểm 5; BR-M15-006 |
| BR-M15-080 | PHẢI | Thẻ Tỷ lệ lấp đầy hiện Công suất của Ngày xem X bằng Phòng bán chia Phòng khả dụng nhân 100, một chữ số thập phân. Phòng khả dụng là tổng theo loại phòng, lấy số `AvailableRooms` đã chốt trong VW-14 cho ngày đã đóng có dòng lưu (X nhỏ hơn D; loại phòng không có dòng lưu của một ngày đã có dòng lưu thì tính 0) và lấy `TotalRooms` mà VW-02 trả với khoảng một đêm [X, X+1) cho các ngày còn lại (X bằng D chưa đóng, ngày đã đóng chưa có dòng lưu); phòng bị khoá hiệu lực và phòng ngừng sử dụng bị loại khỏi mẫu số, chỉ khu vực cho thuê phòng (OQ-M15-006 đã đóng). Phòng bán là số phòng-đơn trong VW-03 có `RentalType` Day (0), `Status` Checkin (3) hoặc Checkout (4), ngày của `CheckInTime` không sau X và X nhỏ hơn ngày của `CheckOutTime`; Booked chưa đến không tính (OQ-M15-005 đã đóng). Lũy kế tháng bằng tổng phòng-đêm bán chia tổng phòng-đêm khả dụng từ ngày đầu của tháng chứa X tới X, mỗi đêm theo cùng nguồn của Phòng khả dụng ở trên, không phải trung bình cộng các ngày. | `M14_VanHanhThucChien.md` mục 1 điểm 5; `M18_BaoCaoDashboard.md` báo cáo 1; VW-02; VW-03 |
| BR-M15-081 | PHẢI | Thẻ ADR hiện ADR của Ngày xem X bằng Doanh thu phòng chia Phòng bán, làm tròn nửa lên về đồng nguyên khi hiển thị. Doanh thu phòng là tổng `Total` (đã gồm thuế và phí dịch vụ, D83) của giao dịch `Nature` Revenue có `DateSystem` bằng X và `BindingCode` là `ROOM_DAY`, `EAL_IN` hoặc `EAL_OUT` (VW-05; OQ-M15-004 đã đóng); Phòng bán như ở thẻ Tỷ lệ lấp đầy. Lũy kế tháng bằng tổng doanh thu phòng chia tổng phòng-đêm bán từ ngày đầu của tháng chứa X tới X (tới ngày liền trước X khi BR-M15-152 áp). Thuê giờ không nằm trong ADR (OQ-M15-003 đã đóng). Phòng bán bằng 0 thì hiển thị "-". Danh sách mã gán tính vào doanh thu phòng (`ROOM_DAY`, `EAL_IN`, `EAL_OUT`) viết cố định trong module: mã gán mới thêm theo CF-01 muốn vào doanh thu phòng phải sửa MOD-15 (BR-M15-061). Khách sạn chưa gán dịch vụ cho `ROOM_DAY` mà Ngày xem có Phòng bán thì Dashboard hiện cảnh báo "Khách sạn chưa cấu hình dịch vụ tiền phòng theo ngày" và ADR, RevPAR hiện "-" (cùng cách với M15-F02, BR-M15-029; từ hợp đồng 0.4.46 Check-in thuê ngày đã bị chặn khi chưa gán nên cảnh báo chỉ còn gặp với dữ liệu cũ, L1 H-05). | `M14_VanHanhThucChien.md` mục 1 điểm 5; `M18_BaoCaoDashboard.md` báo cáo 2 |
| BR-M15-082 | PHẢI | Thẻ RevPAR hiện RevPAR của Ngày xem X bằng Doanh thu phòng (như ở thẻ ADR) chia Phòng khả dụng (như ở thẻ Tỷ lệ lấp đầy), làm tròn nửa lên về đồng nguyên khi hiển thị. Lũy kế tháng bằng tổng doanh thu phòng chia tổng phòng-đêm khả dụng từ ngày đầu của tháng chứa X tới X (tới ngày liền trước X khi BR-M15-152 áp). Phòng khả dụng bằng 0 thì hiển thị "-". | `M14_VanHanhThucChien.md` mục 1 điểm 5; `M18_BaoCaoDashboard.md` báo cáo 3 |
| BR-M15-083 | PHẢI | Thẻ Số phòng trống ngày mai tính cho đêm [D+1, D+2) với D là ngày hệ thống, KHÔNG phụ thuộc Ngày xem. Với mỗi loại phòng, đọc `TotalRooms`, `HeldRooms` và `FreeRooms` của VW-02 cho khoảng đó (hợp đồng 0.4.43, D91, thay tên `Available` của bản trước): `HeldRooms` là số phòng-đơn Booked hoặc Checkin giữ đêm D+1; phòng bị khoá hiệu lực không nằm trong `TotalRooms`; `FreeRooms` là số lớn hơn trong hai số 0 và `TotalRooms` trừ `HeldRooms`, nên không âm (đặt vượt có kiểm soát làm `HeldRooms` lớn hơn `TotalRooms`). Số phòng trống của thẻ là tổng của `FreeRooms` theo từng loại phòng (loại phòng đặt vượt không bù cho loại phòng khác). Bảng theo loại phòng hiện Phòng trống bằng `FreeRooms`, và khi `HeldRooms` lớn hơn `TotalRooms` thì hiện "Vượt N phòng" với N là `HeldRooms` trừ `TotalRooms`. MOD-15 KHÔNG tự tính tồn phòng và không dùng năm bộ đếm `InHouseRooms`, `DueOutRooms`, `BookedRooms`, `ArrivalRooms`, `BookedExclDueOutRooms` của VW-02. `FreeRooms` là số phòng còn bán được cho đêm D+1 theo công thức tồn của XF-02 bước 2 (hợp đồng 0.4.44), KHÔNG phải số ô Trống của sơ đồ phòng (phòng Sắp trả hôm nay còn bán được cho đêm hôm nay mà sơ đồ phòng không tính Trống), nên thẻ ghi chú "Số phòng còn bán được cho đêm [D+1], không phải số ô Trống của sơ đồ phòng"; `HeldRooms` tính cả phòng-đơn của phòng ngoài tập cho thuê để không bán dư. | `M14_VanHanhThucChien.md` mục 1 điểm 5 (số phòng trống ngày mai); VW-02; XF-02 bước 2 |
| BR-M15-084 | PHẢI | Dashboard hiện nhãn "Đã chốt" khi Ngày xem nhỏ hơn D và "Tạm tính" khi Ngày xem bằng D (ngày chưa đóng, tiền phòng có thể chưa ghi đủ nên ADR và RevPAR có thể thấp hơn kết quả cuối ngày). Số Lũy kế tháng của Ngày xem bằng D cũng hiện "Tạm tính" vì gồm ngày D; Lũy kế tháng của Ngày xem nhỏ hơn D hiện "Đã chốt" khi VW-14 có dòng Close của ngày xem, còn khi không có dòng Close (ngày bị bỏ qua hoặc đóng trước bản có số chốt) hiện "Chưa có số chốt" (L1 H-11). Phòng khả dụng của các ngày đã đóng lấy số chốt lúc đóng ngày (BR-M15-080) nên đổi cấu hình phòng sau đó không đổi số "Đã chốt". Dashboard hiện "Số liệu lúc" và ngày hệ thống D. | INV-12; XF-13; GATE-05; VW-14; M4-10; M4-11 |
| BR-M15-085 | PHẢI | Nút Xem chi tiết của thẻ Tỷ lệ lấp đầy, ADR và RevPAR mở báo cáo Công suất phòng, ADR, RevPAR của MOD-15 với khách sạn đang chọn, `Từ ngày` là ngày đầu của tháng chứa Ngày xem và `Đến ngày` là Ngày xem. Việc mở chỉ là điều hướng, KHÔNG ghi gì; quyền mở do từng báo cáo kiểm bằng mã hành động VIEW của báo cáo đó. | D12; BR-M15-016 |
| BR-M15-086 | KHÔNG ĐƯỢC | Dashboard giai đoạn 1 KHÔNG có dự báo công suất, KHÔNG so sánh cùng kỳ năm trước, KHÔNG báo cáo theo kênh bán và KHÔNG biểu đồ xu hướng; chỉ có bốn thẻ chỉ số (Tỷ lệ lấp đầy, ADR, RevPAR, Số phòng trống ngày mai), thẻ Khai báo quá hạn (BR-M15-090) và bảng phòng trống ngày mai theo loại phòng. Bản cũ chỉ có khung Dashboard trống, không có logic để kế thừa. | `M18_BaoCaoDashboard.md` mục 3; `UX_PhanTichManHinh.md` mục 22; S3-26 |
| BR-M15-090 | PHẢI | Thẻ Khai báo quá hạn đếm hồ sơ khai báo lưu trú của khách sạn đang chọn trong VW-15 có `Status` khác Đã khai báo (3), `IsObsolete` false, `IsPersonalDataCleared` false và `Deadline` có giá trị nhỏ hơn giờ hiện tại theo giờ Việt Nam UTC+7 tại "Số liệu lúc". Hạn `Deadline` do MOD-07 tính theo cấu hình của khách sạn; MOD-15 KHÔNG tự tính hạn và KHÔNG đọc CF-04. Thẻ hiện Tổng và ba số theo loại khách: Việt Nam (`GuestKind` 0), Nước ngoài (`GuestKind` 1) và Chưa có khách (dòng thiếu khách của phòng-đơn đã Check-in, `CustomerId` trống). Hồ sơ chưa xác định hạn (`Deadline` trống) không tính. Thẻ KHÔNG phụ thuộc Ngày xem: luôn là số tại "Số liệu lúc". VW-15 không công bố họ tên hay số giấy tờ nên thẻ chỉ có số đếm; nút Xem danh sách chỉ điều hướng sang màn khai báo lưu trú của MOD-07, không ghi gì. Hồ sơ có `IsPersonalDataCleared` true (đã xoá dữ liệu cá nhân) không tính, cùng cách với màn của MOD-07 (OQ-M15-024 đã đóng). | XF-15 bước 4; SM-07; VW-15; S3-26 |
| BR-M15-152 | PHẢI | Khi Ngày xem chưa đóng (bằng D, hoặc ngày đã mở lại chưa đóng lại) mà Doanh thu phòng của Ngày xem bằng 0 và Phòng bán lớn hơn 0 (tiền phòng của đêm chưa được ghi, thường là ngày D trước khi chạy tính tiền phòng hoặc đóng ngày, BR-M15-024), thẻ ADR và thẻ RevPAR hiện "-" kèm chú thích "Chưa ghi tiền phòng của ngày" thay cho 0, và số Lũy kế tháng của hai thẻ loại phòng-đêm bán và phòng-đêm khả dụng của Ngày xem khỏi mẫu số (Lũy kế tính tới ngày liền trước Ngày xem, kèm nhãn "Lũy kế tới ngày liền trước"), để mẫu số không chứa ngày chưa có tiền phòng; thẻ Tỷ lệ lấp đầy và thẻ Số phòng trống ngày mai không đổi (công suất vẫn của hôm nay). Số Lũy kế tháng vẫn mang nhãn Tạm tính khi Ngày xem bằng D (BR-M15-084). Ngày đã đóng (có số chốt) mà Doanh thu phòng bằng 0 (ví dụ mọi phòng giá 0) thì ADR hiện 0 và RevPAR hiện 0, không chú thích, vì tiền phòng đã chốt; Doanh thu phòng khác 0 hoặc Phòng bán bằng 0 thì thẻ tính như cũ và không có chú thích; tiền phòng ghi một phần ở ngày chưa đóng thì thẻ tính theo số đã ghi và mang nhãn Tạm tính. Chọn mặc định ngày đã đóng gần nhất không áp dụng (D89, phương án C; OQ-M15-047 đã đóng). | D89; BR-M15-024; BR-M15-081; BR-M15-082; BR-M15-084 |

#### Luồng
Áp dụng LF-M15-01. Các bước tính riêng của chức năng:

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Hệ thống | Đọc VW-01 lấy D; xác định Ngày xem, ngày đầu tháng và D+1 | Mốc ngày của Dashboard (BR-M15-079) |
| 2 | Hệ thống | Đọc VW-14 (số phòng khả dụng đã chốt của ngày đã đóng), VW-02 (cho các ngày còn lại) và VW-03 (dạng đếm nhóm bằng một truy vấn logic, BR-M15-007) để tính Phòng khả dụng và Phòng bán của Ngày xem và của cả tháng tới Ngày xem | Thẻ Tỷ lệ lấp đầy (BR-M15-080) |
| 3 | Hệ thống | Đọc VW-05 dạng tổng gom theo (`DateSystem`, `ServiceId`, `BindingCode`, `Nature`, `IsDiscountTrans`, `TaxRate`, `CreatedUser`) cho khoảng từ ngày đầu tháng tới Ngày xem (đọc mọi trang rồi cộng dồn, BR-M15-007) và cộng doanh thu phòng (nhóm mang `BindingCode` `ROOM_DAY`, `EAL_IN`, `EAL_OUT`) của Ngày xem và của cả tháng tới Ngày xem | Thẻ ADR và thẻ RevPAR; doanh thu phòng bằng 0 mà có phòng bán thì "-" kèm chú thích (BR-M15-081, BR-M15-082, BR-M15-152) |
| 4 | Hệ thống | Đọc VW-02 cho từng loại phòng ở đêm D+1; cộng `FreeRooms` theo loại phòng | Thẻ Số phòng trống ngày mai và bảng theo loại phòng (BR-M15-083) |
| 5 | Hệ thống | Đọc VW-15 dạng đếm theo `Status`, `GuestKind` và `Deadline` nhỏ hơn thời điểm xem (hợp đồng 0.4.40), giữ hồ sơ chưa Đã khai báo, `IsObsolete` false, `IsPersonalDataCleared` false, có `Deadline` nhỏ hơn giờ hiện tại UTC+7; đếm theo `GuestKind` và dòng thiếu khách | Thẻ Khai báo quá hạn (BR-M15-090) |
| 6 | Hệ thống | Gán nhãn "Đã chốt" hoặc "Tạm tính"; ghi "Số liệu lúc" | Dashboard hiển thị (BR-M15-084) |

#### Hậu điều kiện
Không dữ liệu nào đổi. Người dùng thấy Dashboard của đúng khách sạn và ngày đã chọn, kèm nhãn số liệu, "Số liệu lúc" và ngày hệ thống.

#### Nghiệm thu
AC-M15-001, AC-M15-002, AC-M15-003, AC-M15-004, AC-M15-005, AC-M15-006, AC-M15-007, AC-M15-008, AC-M15-009, AC-M15-012, AC-M15-013, AC-M15-014, AC-M15-015, AC-M15-019, AC-M15-020, AC-M15-081, AC-M15-082, AC-M15-083, AC-M15-084, AC-M15-085, AC-M15-086, AC-M15-089, AC-M15-104, AC-M15-105, AC-M15-160, AC-M15-200, AC-M15-254.

#### Nguồn
`M14_VanHanhThucChien.md` mục 1 điểm 5 và mục 3 (Dashboard là ưu tiên số 1 của GM, xem mỗi ngày bốn chỉ số: tỷ lệ lấp đầy, ADR, RevPAR, số phòng trống ngày mai; thứ tự build Dashboard trước); `M18_BaoCaoDashboard.md` mục 1 báo cáo 1, 2, 3 và mục 3; `UX_PhanTichManHinh.md__4.md` mục 22 (Dashboard bản cũ trống hoàn toàn; không có logic cũ để kế thừa, xây mới); VW-02, VW-03, VW-05, VW-07; bản 0.4.0: VW-14, VW-15 (phiếu dòng S3-26, M4-10, M4-11, M4-31). Mã bản cũ đã mở để lấy khung: `DashboardController` của backend (controller rỗng, không có action) và thư mục `admin/dashboard` của frontend (`dashboard.component.html` rỗng 0 byte, `dashboard.service.ts` chỉ có hàm xử lý lỗi, `dashboard.model.ts` mô tả đặt bàn quán bar không khớp khách sạn); không nằm trong thư mục SRS.

