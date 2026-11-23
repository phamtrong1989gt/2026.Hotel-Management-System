---
part_of: MOD-15
file: 04_F03_revpar-doanh-thu-tren-phong-kha-dung.md
kind: function
function: M15-F03
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F03.md]
---
### M15-F03 RevPAR (doanh thu trên phòng khả dụng)

#### Mục đích
Cho GM xem doanh thu tiền phòng (tổng `Total`, tiền cuối khách phải thanh toán) trên mỗi phòng khả dụng (RevPAR), kể cả phòng trống, theo ngày hoặc theo tháng. RevPAR gộp hiệu quả giá (ADR) và hiệu quả lấp đầy (công suất) vào một con số.

#### Tác nhân và tiền điều kiện
GM. Phạm vi `per_hotel`: người dùng chọn khách sạn trong bộ lọc và đổi được (D21). Tiền điều kiện: người dùng đã đăng nhập qua core; khách sạn thuộc tập được gán nếu core đã cấu hình (INV-05); khách sạn đã có ngày hệ thống (BR-M15-006).

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M15-F03-VIEW | Ô chọn Khách sạn; ô chọn Từ ngày và Đến ngày; ô chọn Cách xem (Theo ngày, Theo tháng); nút Xem; bảng kết quả (cột Số liệu hiện nhãn Tạm tính); phân trang | Chọn bộ lọc, chạy và xem báo cáo RevPAR | Luôn hiện, chỉ đọc. Nút Xem khoá khi chưa chọn khách sạn, khi khách sạn chưa có ngày hệ thống hoặc khi đang chạy (bộ lọc sai thì báo lỗi dưới ô khi bấm Xem, BR-M15-006) |
| M15-F03-EXPORT | Nút Xuất | Xuất bảng đang xem ra tệp Excel (LF-M15-02) | Khoá khi báo cáo chưa chạy hoặc đang lỗi |
| M15-F03-PRINT | Nút In | In bảng đang xem (LF-M15-02) | Khoá khi báo cáo chưa chạy hoặc đang lỗi |
| - | Nút Đặt lại bộ lọc | Đưa các ô lọc về giá trị mặc định, giữ nguyên khách sạn đang chọn | Luôn hiện |

#### Trường dữ liệu

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `HotelId` (ô Khách sạn) | int | có | khách sạn thuộc tập xem được | khách sạn dùng gần nhất trong phiên | BR-M15-001, BR-M15-002, BR-M15-003 |
| `FromDate` (Từ ngày) | date | có | không lớn hơn `ToDate`; khoảng tối đa 366 ngày | ngày đầu của tháng chứa D | BR-M15-006, BR-M15-007, BR-M15-030 |
| `ToDate` (Đến ngày) | date | có | không lớn hơn D | D | BR-M15-006, BR-M15-030 |
| `ViewMode` (Cách xem) | tinyint | có | 0 là Theo ngày; 1 là Theo tháng | 0 | BR-M15-030 |
| Kỳ | chuỗi, chỉ hiển thị | không | dd/MM/yyyy khi Theo ngày; MM/yyyy khi Theo tháng | tính khi nạp | BR-M15-030 |
| Số liệu | chuỗi, chỉ hiển thị | không | "Tạm tính" ở dòng của ngày D (Theo ngày) hoặc của tháng chứa D (Theo tháng); trống ở dòng khác; hàng Tổng hiện dòng chú thích khi khoảng có ngày D | tính khi nạp | BR-M15-030 |
| Doanh thu phòng | số tiền VND, chỉ hiển thị | không | tổng `Total` của giao dịch mang `BindingCode` `ROOM_DAY`, `EAL_IN`, `EAL_OUT` | tính khi nạp | BR-M15-031 |
| Phòng-đêm khả dụng | int, chỉ hiển thị | không | tổng theo ngày của Phòng khả dụng | tính khi nạp | BR-M15-032 |
| RevPAR | số tiền VND, chỉ hiển thị | không | "-" khi Phòng-đêm khả dụng bằng 0 | tính khi nạp | BR-M15-033 |
| Phòng-đêm bán (tham chiếu) | int, chỉ hiển thị | không | số nguyên không âm | tính khi nạp | BR-M15-034 |
| Công suất (%) (tham chiếu) | decimal một chữ số thập phân, chỉ hiển thị | không | "-" khi Phòng-đêm khả dụng bằng 0 | tính khi nạp | BR-M15-034 |
| ADR (tham chiếu) | số tiền VND, chỉ hiển thị | không | "-" khi Phòng-đêm bán bằng 0 | tính khi nạp | BR-M15-034 |
| Giảm giá toàn đơn (không trừ vào RevPAR) | số tiền VND, chỉ hiển thị | không | tổng `Total` của giao dịch Revenue có `IsDiscountTrans` true theo ngày kinh doanh, thường là số âm; chỉ để xem | tính khi nạp | BR-M15-149 |
| Hàng Tổng | chỉ hiển thị | không | cộng mọi dòng; RevPAR của hàng Tổng bằng tổng doanh thu phòng chia tổng phòng-đêm khả dụng | tính khi nạp | BR-M15-033 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M15-001, BR-M15-002, BR-M15-003, BR-M15-004, BR-M15-005, BR-M15-006, BR-M15-007, BR-M15-008, BR-M15-009, BR-M15-010, BR-M15-011, BR-M15-012, BR-M15-013, BR-M15-014, BR-M15-015, BR-M15-016.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M15-030 | PHẢI | `Đến ngày` KHÔNG lớn hơn ngày hệ thống D. Mặc định `Từ ngày` là ngày đầu của tháng chứa D và `Đến ngày` là D. Cách xem Theo ngày cho mỗi ngày một dòng; cách xem Theo tháng cho mỗi tháng lịch một dòng, chỉ cộng các ngày nằm trong khoảng đã chọn. Dòng của ngày D (Theo ngày) và dòng của tháng chứa D (Theo tháng) ghi "Tạm tính" ở cột Số liệu kèm câu "Ngày chưa đóng, số liệu có thể đổi tới khi đóng ngày.", vì tiền phòng đêm D chưa ghi đủ trong khi phòng-đêm khả dụng của đêm D đã tính; hàng Tổng hiện chú thích "Gồm ngày hệ thống chưa đóng: số liệu của ngày [D] là Tạm tính." khi khoảng có ngày D. Dòng ngày nhỏ hơn D không có nhãn. | `M18_BaoCaoDashboard.md` báo cáo 3 (theo ngày hoặc tháng); DC-01; M4-10 |
| BR-M15-031 | PHẢI | Doanh thu phòng của một kỳ là tổng `Total` (tiền cuối khách phải thanh toán, đã gồm thuế và phí dịch vụ, D83) của các giao dịch trong VW-05 thoả: cùng khách sạn; `Nature` Revenue (0); `DateSystem` nằm trong kỳ; `BindingCode` đã chép vào giao dịch lúc ghi là `ROOM_DAY`, `EAL_IN` hoặc `EAL_OUT` (DC-05), không theo cấu hình gán hiện tại (OQ-M15-007 đã đóng). Doanh thu phòng đã gồm phí dịch vụ và thuế (`Total`), báo cáo KHÔNG tách ba khoản và KHÔNG dùng `TotalFirstTax` (OQ-M15-004 đã đóng theo D83). Doanh thu thuê giờ (`BindingCode` `ROOM_HOUR`) KHÔNG vào RevPAR (OQ-M15-003 đã đóng). Giao dịch đảo dấu do huỷ nằm trong tổng nên triệt tiêu giao dịch gốc. Danh sách mã gán tính vào doanh thu phòng (`ROOM_DAY`, `EAL_IN`, `EAL_OUT`) viết cố định trong module: mã gán mới thêm theo CF-01 muốn vào doanh thu phòng, ADR, RevPAR phải sửa MOD-15. | `M18_BaoCaoDashboard.md` báo cáo 3; XF-20 bước 2; DC-05; mục 2.3 hợp đồng; M4-31 |
| BR-M15-032 | PHẢI | Phòng-đêm khả dụng của một kỳ là tổng theo từng đêm của Phòng khả dụng toàn khách sạn: với mỗi đêm X và mỗi loại phòng của khách sạn lấy theo hai nguồn. (a) Số `AvailableRooms` đã chốt của dòng `NightAuditAvailability` trong VW-14 khi X nhỏ hơn D và dòng Close có `Id` lớn nhất của ngày X có dòng lưu của loại phòng đó (loại phòng không có dòng lưu của một ngày đã có dòng lưu thì tính 0). (b) Các đêm còn lại (X bằng D chưa đóng, ngày đã đóng chưa có dòng lưu, ngày đã mở lại chưa đóng lại): `TotalRooms` mà VW-02 trả cho khoảng một đêm [X, X+1), VW-02 được đọc một lần dạng bảng theo khoảng ngày (BR-M15-007). Cộng mọi loại phòng. Phòng trống vẫn nằm trong mẫu số; phòng bị khoá hiệu lực (OutOfOrder, OutOfService) và phòng ngừng sử dụng KHÔNG nằm trong mẫu số (GAP-34). Đổi cấu hình phòng sau khi đóng ngày KHÔNG đổi Phòng-đêm khả dụng của đêm thuộc nhóm (a) (OQ-M15-011 đã đóng). MOD-15 KHÔNG tự tính khả dụng. `TotalRooms` là số phòng cho thuê của khu vực loại Hotel (0); phòng thuộc khu vực Kitchen, SPA, Other không tính (OQ-M15-006 đã đóng). | `M18_BaoCaoDashboard.md` báo cáo 3 (kể cả phòng trống, trừ OOO hoặc OOS); VW-02; VW-14; GAP-34; M4-11; M4-16 |
| BR-M15-033 | PHẢI | RevPAR của một kỳ bằng Doanh thu phòng chia Phòng-đêm khả dụng của đúng kỳ đó, tính từ các tổng chưa làm tròn rồi làm tròn nửa lên về đồng nguyên khi hiển thị (BR-M15-009). Phòng-đêm khả dụng bằng 0 thì RevPAR hiển thị "-" (BR-M15-008). RevPAR của hàng Tổng bằng tổng doanh thu phòng chia tổng phòng-đêm khả dụng, KHÔNG phải trung bình cộng các RevPAR. | `M18_BaoCaoDashboard.md` báo cáo 3 |
| BR-M15-034 | PHẢI | Ba cột tham chiếu Phòng-đêm bán, Công suất (%) và ADR dùng đúng định nghĩa của Công suất phòng (Phòng-đêm bán là phòng-đơn thuê theo ngày Checkin hoặc Checkout giữ đêm X; công suất bằng phòng-đêm bán chia phòng-đêm khả dụng) và của ADR (doanh thu phòng chia phòng-đêm bán). RevPAR bằng ADR nhân Công suất về mặt toán học; báo cáo tính RevPAR trực tiếp từ các tổng, KHÔNG nhân hai số đã làm tròn, nên có thể lệch so với tích của hai số hiển thị khi công suất làm tròn một chữ số thập phân (ví dụ Công suất 63.6 nhân ADR 500,000 là 318,000 trong khi RevPAR hiển thị 318,182). Kỳ không có giao dịch `BindingCode` `ROOM_DAY` và khách sạn hiện chưa gán `ROOM_DAY` thì báo cáo hiện cảnh báo "Khách sạn chưa cấu hình dịch vụ tiền phòng theo ngày" và Doanh thu phòng, RevPAR, ADR hiển thị "-". | `M18_BaoCaoDashboard.md` báo cáo 2 và 3; CF-01; CR-07 |
| BR-M15-149 | PHẢI | Cột Giảm giá toàn đơn là tổng `Total` của các dòng dạng tổng gom của VW-05 có `Nature` Revenue (0) và `IsDiscountTrans` true trong kỳ (D70); khoản này KHÔNG nằm trong Doanh thu phòng và KHÔNG làm đổi RevPAR (BR-M15-031), cột hiện cạnh để người xem thấy phần giảm không trừ vào RevPAR. Điều chỉnh sau đóng ngày (XF-22) mang `DateSystem` là ngày ghi nên làm RevPAR của ngày ghi tăng, giảm hoặc âm và không đổi RevPAR ngày cũ; RevPAR âm hiển thị số âm có dấu trừ, không đổi thành "-"; điều chỉnh đã ghi xem ở M15-F12 (OQ-M15-042 đã đóng). | R6-15-17; D69; D70; VW-05; XF-22; BR-M15-031 |

#### Luồng
Áp dụng LF-M15-01, LF-M15-02. Các bước tính riêng của chức năng:

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Hệ thống | Đọc VW-05 dạng tổng gom theo (`DateSystem`, `ServiceId`, `BindingCode`, `Nature`, `IsDiscountTrans`, `TaxRate`, `CreatedUser`) cho khoảng của kỳ (đọc mọi trang rồi cộng dồn, BR-M15-007) và cộng `Total` của nhóm mang `BindingCode` `ROOM_DAY`, `EAL_IN`, `EAL_OUT` theo ngày hoặc tháng, tách riêng nhóm `IsDiscountTrans`; khi kỳ không có giao dịch `ROOM_DAY`, đọc `HotelServiceBinding` qua VW-07 | Doanh thu phòng theo kỳ và cột Giảm giá toàn đơn; thiếu gán và không có giao dịch: cảnh báo (BR-M15-031, BR-M15-034, BR-M15-149) |
| 2 | Hệ thống | Đọc VW-14 lấy số phòng khả dụng đã chốt của các ngày đã đóng; đọc `TotalRooms` của VW-02 một lần dạng bảng theo khoảng ngày cho các đêm còn lại; rồi cộng | Phòng-đêm khả dụng theo kỳ (BR-M15-032) |
| 3 | Hệ thống | Đọc VW-03 dạng đếm nhóm theo (ngày, loại phòng, `RentalType`, `Status`) bằng một truy vấn logic (máy chủ đọc mọi trang rồi cộng dồn, BR-M15-007) để đếm Phòng-đêm bán cho các cột tham chiếu | Phòng-đêm bán theo kỳ (BR-M15-034) |
| 4 | Hệ thống | Tính RevPAR, Công suất, ADR từ các tổng và tính hàng Tổng | Bảng kết quả (BR-M15-033) |

#### Hậu điều kiện
Không dữ liệu nào đổi. Người dùng thấy bảng RevPAR của đúng khách sạn đã chọn, kèm "Số liệu lúc" và ngày hệ thống. Xuất và In sinh nhật ký thao tác của core (BR-M15-013).

#### Nghiệm thu
AC-M15-001, AC-M15-002, AC-M15-003, AC-M15-004, AC-M15-005, AC-M15-006, AC-M15-007, AC-M15-008, AC-M15-009, AC-M15-010, AC-M15-011, AC-M15-012, AC-M15-013, AC-M15-014, AC-M15-015, AC-M15-017, AC-M15-018, AC-M15-020, AC-M15-034, AC-M15-035, AC-M15-036, AC-M15-087, AC-M15-088, AC-M15-089, AC-M15-090, AC-M15-091, AC-M15-092, AC-M15-093, AC-M15-094, AC-M15-105, AC-M15-158, AC-M15-191.

#### Nguồn
`M18_BaoCaoDashboard.md` mục 1 báo cáo 3 (RevPAR: doanh thu phòng chia tổng số phòng khả dụng kể cả phòng trống, trừ OOO hoặc OOS; theo ngày hoặc tháng; cho GM); `M14_VanHanhThucChien.md` mục 1 điểm 5; VW-02, VW-05, VW-07; GAP-34; CF-01. Bản cũ chưa có báo cáo này.

