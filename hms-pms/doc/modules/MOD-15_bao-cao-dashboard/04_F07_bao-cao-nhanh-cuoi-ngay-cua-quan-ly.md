---
part_of: MOD-15
file: 04_F07_bao-cao-nhanh-cuoi-ngay-cua-quan-ly.md
kind: function
function: M15-F07
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F07.md]
---
### M15-F07 Báo cáo nhanh cuối ngày của quản lý (Daily Flash)

#### Mục đích
Cho GM và Owner xem trên một trang các chỉ số chính của một ngày kinh doanh: công suất, ADR, RevPAR, tổng doanh thu (tiền cuối khách phải thanh toán, `Total`) kèm dòng phụ Doanh thu thuần, Phí dịch vụ và Thuế, số khách đến và đi, năm dịch vụ bán chạy nhất. Báo cáo dùng sau khi đóng ngày để chủ và quản lý nắm kết quả ngày mà không phải mở từng báo cáo.

#### Tác nhân và tiền điều kiện
GM, Owner. Phạm vi `per_hotel`: người dùng chọn khách sạn trong bộ lọc và đổi được (D21). Tiền điều kiện: người dùng đã đăng nhập qua core; khách sạn thuộc tập được gán nếu core đã cấu hình (INV-05); khách sạn đã có ngày hệ thống (BR-M15-006).

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M15-F07-VIEW | Ô chọn Khách sạn; ô chọn Ngày kinh doanh; nút Xem; trang báo cáo | Chọn khách sạn và ngày, chạy và xem báo cáo nhanh cuối ngày | Luôn hiện, chỉ đọc. Nút Xem khoá khi chưa chọn khách sạn, khi khách sạn chưa có ngày hệ thống hoặc khi đang chạy |
| M15-F07-EXPORT | Nút Xuất | Xuất báo cáo ra tệp Excel một trang tính (LF-M15-02) | Khoá khi báo cáo chưa chạy hoặc đang lỗi |
| M15-F07-PRINT | Nút In | In báo cáo trên một trang (LF-M15-02) | Khoá khi báo cáo chưa chạy hoặc đang lỗi |
| - | Nút Đặt lại bộ lọc | Đưa ô Ngày kinh doanh về giá trị mặc định, giữ nguyên khách sạn đang chọn | Luôn hiện |

#### Trường dữ liệu

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `HotelId` (ô Khách sạn) | int | có | khách sạn thuộc tập xem được | khách sạn dùng gần nhất trong phiên | BR-M15-001, BR-M15-002, BR-M15-003 |
| `ReportDate` (Ngày kinh doanh) | date | có | không lớn hơn D | ngày liền trước D nếu VW-14 có dòng Close của ngày đó, nếu không thì D | BR-M15-006, BR-M15-059 |
| Trạng thái số liệu | chuỗi, chỉ hiển thị | không | "Đã chốt", "Tạm tính" hoặc "Chưa có số chốt" | tính khi nạp | BR-M15-060 |
| Phòng khả dụng, Phòng bán, Công suất (%) | int, int, decimal một chữ số thập phân; chỉ hiển thị | không | "-" khi Phòng khả dụng bằng 0 | tính khi nạp | BR-M15-061 |
| Doanh thu phòng, ADR, RevPAR | số tiền VND, chỉ hiển thị | không | "-" khi mẫu số bằng 0 | tính khi nạp | BR-M15-061 |
| Tổng doanh thu | số tiền VND, chỉ hiển thị | không | tổng `Total` của giao dịch Revenue của ngày; số chính của khối doanh thu | tính khi nạp | BR-M15-062 |
| Trong đó phụ: Doanh thu thuần, Phí dịch vụ, Thuế | số tiền VND, chỉ hiển thị | không | tổng `TotalFirstTax`, `TotalService`, `TotalTax`; ba số thường cộng lại bằng Tổng doanh thu, lệch thì có dải cảnh báo (BR-M15-062) | tính khi nạp | BR-M15-062 |
| Trong đó: Tiền phòng, Thuê giờ, Dịch vụ khác | số tiền VND, chỉ hiển thị | không | ba số (tổng `Total`) cộng lại bằng Tổng doanh thu | tính khi nạp | BR-M15-062 |
| Phòng đến, Phòng đi, Khách đến, Khách đi | int, chỉ hiển thị | không | số nguyên không âm | tính khi nạp | BR-M15-063 |
| Top 5 dịch vụ: Tên dịch vụ, Số lượng, Doanh thu | chuỗi, decimal, số tiền VND; chỉ hiển thị | không | tối đa năm dòng; Doanh thu là tổng `Total` | tính khi nạp | BR-M15-064 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M15-001, BR-M15-002, BR-M15-003, BR-M15-004, BR-M15-005, BR-M15-006, BR-M15-007, BR-M15-008, BR-M15-009, BR-M15-010, BR-M15-011, BR-M15-012, BR-M15-013, BR-M15-014, BR-M15-015, BR-M15-016.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M15-059 | PHẢI | Báo cáo tính cho đúng một ngày kinh doanh, `Ngày kinh doanh` KHÔNG lớn hơn ngày hệ thống D. Mặc định là ngày liền trước D nếu VW-14 có dòng `NightAuditLog` loại Close (`Action` 0) của ngày đó (báo cáo dùng sau Night Audit); nếu không có thì mặc định là D. Dòng Reopen (`Action` 1) và dòng SetDate (`Action` 2, sửa ngày hệ thống) KHÔNG làm ngày thành ngày đã đóng. Người dùng chọn ngày khác được. | `M18_BaoCaoDashboard.md` báo cáo 8 (cuối ngày, sau Night Audit); VW-14; XF-31 |
| BR-M15-060 | PHẢI | Ngày nhỏ hơn D mà VW-14 có dòng Close của ngày hiển thị "Đã chốt": ngày đã đóng, giao dịch của ngày không huỷ được (INV-12) và Phòng khả dụng lấy số chốt lúc đóng ngày khi có (BR-M15-061); ngày nhỏ hơn D không có dòng Close (ngày bị bỏ qua khi sửa ngày hệ thống ở XF-31, hoặc đóng trước bản có số chốt) hiển thị "Chưa có số chốt" kèm câu "Ngày này không có dòng đóng ngày, số liệu tính theo cấu hình hiện có." (L1 H-11). Ngày bằng D hiển thị "Tạm tính" kèm câu "Ngày chưa đóng, số liệu có thể đổi tới khi đóng ngày." Mọi số liệu của trang tính cho đúng ngày đã chọn, không cộng dồn các ngày khác. | INV-12; XF-13; `M18_BaoCaoDashboard.md` báo cáo 8; M4-10; M4-11 |
| BR-M15-061 | PHẢI | Công suất, ADR, RevPAR của ngày X. Phòng khả dụng là tổng theo loại phòng, lấy theo hai nguồn: số `AvailableRooms` đã chốt trong VW-14 khi X nhỏ hơn D và dòng Close có `Id` lớn nhất của ngày X có dòng lưu của loại phòng đó (loại phòng không có dòng lưu của một ngày đã có dòng lưu thì tính 0); các trường hợp còn lại (X bằng D chưa đóng, ngày đã đóng chưa có dòng lưu, ngày đã mở lại chưa đóng lại) lấy `TotalRooms` của VW-02 cho khoảng một đêm [X, X+1). Phòng bị khoá hiệu lực và phòng ngừng sử dụng bị loại khỏi mẫu số, chỉ phòng thuộc khu vực loại Hotel (0) (OQ-M15-006 đã đóng); đổi cấu hình phòng sau khi đóng ngày KHÔNG đổi Phòng khả dụng của ngày đã có dòng lưu (OQ-M15-011 đã đóng). Phòng bán là số phòng-đơn trong VW-03 có `RentalType` Day (0), `Status` Checkin (3) hoặc Checkout (4), ngày của `CheckInTime` không sau X và X nhỏ hơn ngày của `CheckOutTime`; Booked chưa đến không tính (OQ-M15-005 đã đóng). Công suất bằng Phòng bán chia Phòng khả dụng nhân 100, một chữ số thập phân. Doanh thu phòng là tổng `Total` (đã gồm thuế và phí dịch vụ, D83) của giao dịch `Nature` Revenue có `DateSystem` bằng X và `BindingCode` đã chép vào giao dịch là `ROOM_DAY`, `EAL_IN` hoặc `EAL_OUT` (OQ-M15-004 đã đóng). ADR bằng Doanh thu phòng chia Phòng bán; RevPAR bằng Doanh thu phòng chia Phòng khả dụng; cả hai làm tròn nửa lên về đồng nguyên khi hiển thị, mẫu số bằng 0 thì hiển thị "-". Thuê giờ không nằm trong bốn chỉ số này (OQ-M15-003 đã đóng). Danh sách mã gán tính vào doanh thu phòng (`ROOM_DAY`, `EAL_IN`, `EAL_OUT`) viết cố định trong module: mã gán mới thêm theo CF-01 muốn vào doanh thu phòng phải sửa MOD-15. Khách sạn chưa gán dịch vụ cho `ROOM_DAY` (đọc `HotelServiceBinding` qua VW-07) mà ngày có Phòng bán thì báo cáo hiện cảnh báo "Khách sạn chưa cấu hình dịch vụ tiền phòng theo ngày", Doanh thu phòng, ADR và RevPAR hiện "-" (cùng cách với M15-F02, BR-M15-029); từ hợp đồng 0.4.46 Check-in thuê ngày bị chặn khi chưa gán nên cảnh báo chỉ còn gặp với dữ liệu cũ (L1 H-05). | `M18_BaoCaoDashboard.md` báo cáo 1, 2, 3 và 8; VW-02; VW-03; VW-05; VW-14; CF-01; M4-11; M4-31 |
| BR-M15-062 | PHẢI | Khối doanh thu cho ngày X có số chính là Tổng doanh thu, bằng tổng `Total` (tiền cuối khách phải thanh toán, D83) của mọi giao dịch `Nature` Revenue có `DateSystem` bằng X; cặp huỷ tự triệt tiêu, không lọc theo `Page`; mọi cột là tổng các cột đã lưu (BR-M15-009). Dòng "trong đó" chia Tổng doanh thu làm ba: Tiền phòng (giao dịch mang `BindingCode` `ROOM_DAY`, `EAL_IN`, `EAL_OUT`), Thuê giờ (`BindingCode` `ROOM_HOUR`), Dịch vụ khác (các giao dịch còn lại); ba số cộng lại bằng Tổng doanh thu. Dòng phụ "Trong đó phụ" hiện Doanh thu thuần (tổng `TotalFirstTax`), Phí dịch vụ (tổng `TotalService`) và Thuế (tổng `TotalTax`) cho người cần đối chiếu thuế; ba số này cộng lại bằng Tổng doanh thu và không phải số chính. Ba số của dòng "trong đó" cộng sai so với Tổng doanh thu thì báo lỗi theo BR-M15-011 (a); ba số phụ lệch Tổng doanh thu vì dữ liệu gốc (BR-M15-011 (b)) thì vẫn hiện số kèm dải cảnh báo "Doanh thu thuần, Phí dịch vụ và Thuế cộng lại lệch Tổng doanh thu [n] đồng, xem Doanh thu theo nhóm dịch vụ để tìm nhóm lệch". | `M18_BaoCaoDashboard.md` báo cáo 4 và 8; XF-20 bước 2; DC-05; D83 |
| BR-M15-063 | PHẢI | Phòng đến là số phòng-đơn trong VW-03, mọi `RentalType`, có `Status` Checkin (3) hoặc Checkout (4) và ngày của `CheckInTime` bằng X. Phòng đi là số phòng-đơn có `Status` Checkout (4) và ngày của `StatusDateSystem` (ngày bấm Check-out) bằng X, không dùng `CheckOutTime` vì ngày trả của phòng-đơn Checkout rời sớm đã bị cắt và phòng-đơn trả muộn có ngày trả khác ngày bấm (hợp đồng 0.4.46, D92, H-01). Cách đọc (D79, hợp đồng 0.4.40 và 0.4.46): Phòng đến đọc VW-03 dạng đếm nhóm theo ngày nhận cho khoảng một ngày X, mỗi phòng-đơn đếm đúng một lần, cộng các nhóm `Status` Checkin và Checkout của mọi `RentalType` và loại phòng; Phòng đi đọc VW-03 dạng danh sách lọc khoảng `StatusDateSystem` bằng X và `Status` Checkout, lấy phần đếm theo trạng thái của kết quả (mỗi phòng-đơn một lần), vì dạng đếm nhóm theo ngày trả dùng ngày trả đã lưu chứ không phải ngày bấm Check-out; KHÔNG dùng dạng đếm theo đêm của BR-M15-007 vì dạng đó đếm phòng-đơn vào từng đêm của [ngày nhận, ngày trả) nên không cho số phòng đến hay đi. Khách đến và Khách đi đọc VW-03 dạng danh sách lọc khoảng ngày nhận bằng X (khách đến) hoặc khoảng `StatusDateSystem` bằng X (khách đi) và `Status` của Phòng đến hoặc Phòng đi tương ứng để lấy `ReservationRoomId`, rồi đọc VW-21 lọc theo danh sách từ 1 đến 100 `ReservationRoomId` mỗi lần (hợp đồng 0.4.43); mỗi lô không quá 100 mã. Khách đến là số khách khác nhau (theo mã khách) của các phòng-đơn của Phòng đến; Khách đi là số khách khác nhau của các phòng-đơn của Phòng đi; dòng khách đọc từ VW-21 (mỗi dòng là một khách của một phòng-đơn). Khách của phòng-đơn tại ngày X, định nghĩa dùng chung của M15-F06, M15-F07 và M15-F14, là dòng VW-21 của phòng-đơn có ngày của giờ vào riêng (`CheckInTime` của khách, trống thì lấy `CheckInTime` của phòng-đơn) không sau X và ngày của giờ rời riêng (`CheckOutTime` của khách, trống thì lấy `CheckOutTime` của phòng-đơn) không trước X; khách đã gỡ khỏi phòng-đơn trước ngày X (giờ rời riêng trước X) không tính, khách gỡ trong ngày X vẫn tính [CẦN XÁC NHẬN: OQ-M15-033]. Phòng-đơn chưa gán khách không đóng góp vào số khách. | `M18_BaoCaoDashboard.md` báo cáo 8 (số khách đến và đi); VW-03; VW-21 |
| BR-M15-064 | PHẢI | Top 5 dịch vụ là năm dịch vụ có tổng `Total` lớn nhất trong ngày X, gộp theo `ServiceId` các giao dịch `Nature` Revenue có `DateSystem` bằng X, loại các giao dịch mang `BindingCode` `ROOM_DAY`, `EAL_IN`, `EAL_OUT`, `ROOM_HOUR` và `CANCEL_FEE` (phí huỷ không phải dịch vụ bán, L1 H-12). Thứ tự: tổng `Total` giảm dần, bằng nhau thì `Service.Code` tăng dần. Mỗi dòng hiện tên dịch vụ, tổng `Quantity` và tổng `Total`. Dịch vụ có tổng nhỏ hơn hoặc bằng 0 không vào bảng; ít hơn năm dịch vụ thì hiện đúng số có. Tiêu chí xếp hạng và việc loại dịch vụ tiền phòng đã được chốt theo đề xuất (OQ-M15-009 đã đóng; tiêu chí tính theo `Total` từ D83). Con số 5 của Top 5 là hằng số giao diện, không phải cấu hình khách sạn (BR-M15-007). | `M18_BaoCaoDashboard.md` báo cáo 8 (top 5 dịch vụ bán chạy); VW-05; VW-07 |
| BR-M15-065 | PHẢI | Trang báo cáo có bố cục để In vừa đúng một trang giấy khổ dọc, theo thứ tự từ trên xuống: tiêu đề khách sạn và ngày kinh doanh kèm trạng thái số liệu; khối Công suất; khối ADR và RevPAR; khối Doanh thu; khối Khách đến và đi; bảng Top 5 dịch vụ; dòng "Số liệu lúc". Tệp Xuất có một trang tính cùng nội dung theo cùng thứ tự. | `M18_BaoCaoDashboard.md` báo cáo 8 (một trang) |

#### Luồng
Áp dụng LF-M15-01, LF-M15-02. Các bước tính riêng của chức năng:

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Hệ thống | Đọc VW-14 để xác định ngày mặc định; đọc VW-01 để biết D và gán nhãn "Đã chốt" hoặc "Tạm tính" | Ngày kinh doanh và nhãn (BR-M15-059, BR-M15-060) |
| 2 | Hệ thống | Đọc VW-14 (số phòng khả dụng đã chốt của ngày đã đóng), VW-02 (cho các trường hợp còn lại) và VW-03 (dạng đếm nhóm theo đêm bằng một truy vấn logic để tính Phòng bán; dạng đếm nhóm theo ngày nhận để tính Phòng đến và dạng danh sách lọc `StatusDateSystem` để tính Phòng đi, BR-M15-007, BR-M15-063) để tính Phòng khả dụng, Phòng bán, Phòng đến, Phòng đi; đọc VW-03 dạng danh sách rồi VW-21 theo lô tối đa 100 `ReservationRoomId` để đếm khách theo định nghĩa khách của phòng-đơn (BR-M15-063) | Khối Công suất và khối Khách (BR-M15-061, BR-M15-063) |
| 3 | Hệ thống | Đọc VW-05 dạng tổng gom theo (`DateSystem`, `ServiceId`, `BindingCode`, `Nature`, `IsDiscountTrans`, `TaxRate`, `CreatedUser`) cho đúng ngày X (đọc mọi trang rồi cộng dồn, BR-M15-007), giữ nhóm Revenue, phân theo `BindingCode` đã chép vào giao dịch; đọc VW-07 lấy loại dịch vụ | Khối Doanh thu, Doanh thu phòng, Top 5 (BR-M15-062, BR-M15-064) |
| 4 | Hệ thống | Tính Công suất, ADR, RevPAR từ các tổng; kiểm ba số "trong đó" cộng bằng Tổng doanh thu (sai: lỗi) và ba số phụ cộng bằng Tổng doanh thu (lệch: dải cảnh báo) | Trang báo cáo; phép kiểm cộng sai: lỗi theo BR-M15-011 (a); ba số phụ lệch: dải cảnh báo theo BR-M15-011 (b) (BR-M15-061, BR-M15-062) |

#### Hậu điều kiện
Không dữ liệu nào đổi. Người dùng thấy báo cáo một trang của đúng khách sạn và ngày đã chọn, kèm trạng thái số liệu, "Số liệu lúc" và ngày hệ thống. Xuất và In sinh nhật ký thao tác của core (BR-M15-013).

#### Nghiệm thu
AC-M15-001, AC-M15-002, AC-M15-003, AC-M15-004, AC-M15-005, AC-M15-006, AC-M15-007, AC-M15-008, AC-M15-009, AC-M15-012, AC-M15-013, AC-M15-014, AC-M15-015, AC-M15-017, AC-M15-018, AC-M15-019, AC-M15-020, AC-M15-061, AC-M15-062, AC-M15-063, AC-M15-064, AC-M15-065, AC-M15-066, AC-M15-067, AC-M15-089, AC-M15-093, AC-M15-094, AC-M15-105, AC-M15-159, AC-M15-161, AC-M15-198, AC-M15-234, AC-M15-236, AC-M15-251, AC-M15-254.

#### Nguồn
`M18_BaoCaoDashboard.md` mục 1 báo cáo 8 (Manager's Daily Flash Report: tổng hợp báo cáo 1 đến 4, một trang gồm Occupancy, ADR, RevPAR, tổng doanh thu, số khách đến và đi, top 5 dịch vụ bán chạy; cuối ngày sau Night Audit; cho GM và Owner); `M14_VanHanhThucChien.md` mục 1 điểm 5; VW-02, VW-03, VW-04, VW-05, VW-07, VW-14. Bản cũ chưa có báo cáo này.

