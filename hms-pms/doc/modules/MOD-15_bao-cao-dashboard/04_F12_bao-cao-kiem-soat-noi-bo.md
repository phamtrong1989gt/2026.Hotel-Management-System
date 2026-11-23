---
part_of: MOD-15
file: 04_F12_bao-cao-kiem-soat-noi-bo.md
kind: function
function: M15-F12
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F12.md]
---
### M15-F12 Báo cáo kiểm soát nội bộ

#### Mục đích
Cho GM và Owner thấy ai ghi đền bù và điều chỉnh doanh thu, bao nhiêu mỗi tháng và chiếm bao nhiêu phần trăm doanh thu phòng, và ai ghi điều chỉnh kiểm kê kho theo từng tuần. Hệ thống không có hạn mức và không có người duyệt thứ hai cho đền bù (D32), nên báo cáo là công cụ để quản lý giám sát sau khi ghi.

#### Tác nhân và tiền điều kiện
GM, Owner. Phạm vi `per_hotel`: người dùng chọn khách sạn trong bộ lọc và đổi được (D21). Tiền điều kiện: người dùng đã đăng nhập qua core; khách sạn thuộc tập được gán nếu core đã cấu hình (INV-05); khách sạn đã có ngày hệ thống (BR-M15-006).

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M15-F12-VIEW | Ô chọn Khách sạn; ô chọn Từ ngày và Đến ngày; ô chọn Xem theo (Theo người, Theo tháng, Theo người và tháng); nút Xem; phần Đền bù và điều chỉnh; phần Điều chỉnh kiểm kê; phân trang | Chọn bộ lọc, chạy và xem báo cáo kiểm soát nội bộ | Luôn hiện, chỉ đọc. Nút Xem khoá khi chưa chọn khách sạn, khi khách sạn chưa có ngày hệ thống hoặc khi đang chạy (bộ lọc sai thì báo lỗi dưới ô khi bấm Xem, BR-M15-006) |
| M15-F12-EXPORT | Nút Xuất | Xuất hai phần ra tệp Excel, mỗi phần một trang tính (LF-M15-02) | Khoá khi báo cáo chưa chạy hoặc đang lỗi |
| - | Nút Đặt lại bộ lọc | Đưa các ô lọc về giá trị mặc định, giữ nguyên khách sạn đang chọn | Luôn hiện |

#### Trường dữ liệu

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `HotelId` (ô Khách sạn) | int | có | khách sạn thuộc tập xem được | khách sạn dùng gần nhất trong phiên | BR-M15-001, BR-M15-002, BR-M15-003 |
| `FromDate` (Từ ngày) | date | có | không lớn hơn `ToDate`; khoảng tối đa 366 ngày | ngày đầu của tháng cách tháng chứa D hai tháng | BR-M15-006, BR-M15-007, BR-M15-100 |
| `ToDate` (Đến ngày) | date | có | không lớn hơn D | D | BR-M15-006, BR-M15-100 |
| `ViewMode` (Xem theo) | tinyint | có | 0 là Theo người; 1 là Theo tháng; 2 là Theo người và tháng; chỉ áp cho phần Đền bù và điều chỉnh | 0 | BR-M15-103 |
| Người ghi | chuỗi, chỉ hiển thị | không | tên người dùng của core theo `Transaction.CreatedUser`; không có ở cách xem Theo tháng | tính khi nạp | BR-M15-103 |
| Tháng | chuỗi, chỉ hiển thị | không | MM/yyyy theo `DateSystem`, chỉ gồm ngày nằm trong khoảng; không có ở cách xem Theo người | tính khi nạp | BR-M15-103 |
| Đền bù: Số giao dịch, Tổng cộng, Trong đó doanh thu thuần | int và số tiền VND, chỉ hiển thị | không | số giao dịch `Page` khác 100; số đối của tổng `Total` (số chính) và của tổng `TotalFirstTax` (cột phụ) của giao dịch mang `BindingCode` `COMPENSATION` | tính khi nạp | BR-M15-101 |
| Điều chỉnh: Số giao dịch, Tổng cộng, Trong đó doanh thu thuần | int và số tiền VND, chỉ hiển thị | không | số giao dịch `Page` khác 100; số đối của tổng `Total` (số chính) và của tổng `TotalFirstTax` (cột phụ) của giao dịch Revenue có `ReferentType` Edit hoặc `PostMode` Adjustment (dương khi làm giảm doanh thu) | tính khi nạp | BR-M15-102 |
| Giảm trừ (tổng cộng) | số tiền VND, chỉ hiển thị | không | Tổng cộng đền bù cộng Tổng cộng điều chỉnh | tính khi nạp | BR-M15-103 |
| Doanh thu phòng, Tỷ lệ trên doanh thu phòng (%) | số tiền VND và decimal một chữ số thập phân, chỉ hiển thị | không | mẫu số theo BR-M15-103; "-" khi mẫu số bằng 0 | tính khi nạp | BR-M15-103 |
| Kiểm kê: Người lập phiếu, Người duyệt | chuỗi, chỉ hiển thị | không | tên người dùng của core theo `StockCount.CreatedUser` và `StockCount.ResolvedUser`; "-" khi không có | tính khi nạp | BR-M15-104 |
| Kiểm kê: Tuần | chuỗi, chỉ hiển thị | không | "Tuần từ dd/MM/yyyy" ghi ngày thứ Hai của tuần chứa `StockMovement.Date` | tính khi nạp | BR-M15-104 |
| Kiểm kê: Số dòng giảm tồn, Giá trị giảm tồn, Số dòng tăng tồn, Giá trị tăng tồn | int và số tiền VND, chỉ hiển thị | không | số dòng Adjustment có `Quantity` âm hoặc dương; tổng giá trị tuyệt đối `Quantity` nhân `UnitPrice` của dòng phiếu | tính khi nạp | BR-M15-104 |
| Hàng Tổng của mỗi phần | chỉ hiển thị | không | cộng toàn bộ kết quả của bộ lọc; tỷ lệ của hàng Tổng tính từ tổng | tính khi nạp | BR-M15-103, BR-M15-104 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M15-001, BR-M15-002, BR-M15-003, BR-M15-004, BR-M15-005, BR-M15-006, BR-M15-007, BR-M15-008, BR-M15-009, BR-M15-010, BR-M15-011, BR-M15-012, BR-M15-013, BR-M15-014, BR-M15-015, BR-M15-016.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M15-100 | PHẢI | Phạm vi: đúng một khách sạn và một kỳ (tính cả hai đầu), tối đa 366 ngày; `Đến ngày` KHÔNG lớn hơn D; mặc định `Từ ngày` là ngày đầu của tháng cách tháng chứa D hai tháng và `Đến ngày` là D (ba tháng gần nhất). Báo cáo có hai phần cùng bộ lọc ngày: phần Đền bù và điều chỉnh (đọc VW-05) và phần Điều chỉnh kiểm kê (đọc VW-13 và VW-07). Báo cáo KHÔNG đọc VW-16, KHÔNG ghi gì và KHÔNG chặn, duyệt hay cảnh báo giao dịch nào: chỉ hiển thị để quản lý giám sát (D32: đền bù không hạn mức và không người duyệt thứ hai). | XF-20 bước 2; XF-16; XF-22; XF-18; D32; S3-34; S4-35 |
| BR-M15-101 | PHẢI | Giao dịch đền bù là giao dịch trong VW-05 cùng khách sạn có `Nature` Revenue (0), `BindingCode` `COMPENSATION` (mã gán đã chép vào giao dịch lúc ghi, đọc bằng bộ lọc `BindingCode` của VW-05 từ hợp đồng 0.4.43, không theo dịch vụ đang gán hiện tại nên đổi gán dịch vụ không làm đền bù cũ rơi khỏi báo cáo), `Page` khác 100 và `DateSystem` trong kỳ. Đền bù lưu số lượng âm nên ba khoản của giao dịch âm; báo cáo hiện Tổng cộng và Trong đó doanh thu thuần của đền bù là số đối của tổng (số dương). Số giao dịch chỉ đếm giao dịch `Page` khác 100; giao dịch đã huỷ (cặp ở trang 100) không đếm và không có giá trị. Dịch vụ mang `BindingCode` `COMPENSATION` do kế toán gán theo CF-01; khách sạn chưa gán thì phần đền bù bằng 0 và KHÔNG cảnh báo. | XF-16; DC-05; DC-09; GAP-14; CF-01; D32 |
| BR-M15-102 | PHẢI | Giao dịch điều chỉnh là giao dịch trong VW-05 cùng khách sạn có `Nature` Revenue (0), `BindingCode` khác `COMPENSATION`, `Page` khác 100, `DateSystem` trong kỳ và thuộc một trong hai nhóm: `ReferentType` Edit (2), tức điều chỉnh một phần, trả hàng và điều chỉnh sau Check-out hoặc sau đóng ngày (XF-08, XF-22); hoặc `PostMode` Adjustment kể cả khi không có giao dịch gốc, tức dòng bổ sung `ROOM_DAY` của XF-22 bước 2 cho đêm đã đóng ngày (hợp đồng 0.4.43, D91). Máy chủ đọc hai tập rời nhau để không đếm trùng: tập một lọc `PostMode` Adjustment, tập hai lọc `ReferentType` Edit và `PostMode` Normal, nên dòng có cả Edit và Adjustment chỉ vào tập một; bộ lọc `BindingCode` của VW-05 chỉ nhận danh sách giá trị nên dòng mang `COMPENSATION` bị loại ở máy chủ MOD-15 sau khi đọc (ngoại lệ (h) của BR-M15-007). Tổng cộng và Trong đó doanh thu thuần của điều chỉnh là số đối của tổng (dương khi điều chỉnh làm giảm doanh thu, âm khi làm tăng). Dòng Payment, Deposit, Refund và Receivable của cặp điều chỉnh KHÔNG tính vì không phải doanh thu. Giao dịch đền bù chỉ tính ở BR-M15-101, không tính lại ở đây. Dòng bổ sung `ROOM_DAY` của Điều chỉnh sau Check-out (`PostMode` Adjustment, không có giao dịch gốc) mang ngày hệ thống hiện tại và là Revenue dương: nó vào nhóm Điều chỉnh của báo cáo này nhưng KHÔNG bị loại khỏi Doanh thu phòng của ngày ghi ở các báo cáo doanh thu (BR-M15-072); dòng điều chỉnh một phần (`ReferentType` Edit, `PostMode` Normal) là Revenue âm kể cả khi kế thừa `BindingCode` `ROOM_DAY` (AC-M15-244). | XF-08; XF-22; DC-09; GAP-20; S3-34 |
| BR-M15-103 | PHẢI | Người ghi là `CreatedUser` của giao dịch (DC-07), hiện tên người dùng của core. Tháng là tháng lịch của `DateSystem`. Giảm trừ bằng Tổng cộng đền bù cộng Tổng cộng điều chỉnh (tổng `Total`, tiền cuối khách phải thanh toán, D83); cột Trong đó doanh thu thuần (tổng `TotalFirstTax`) chỉ là cột phụ và không vào Giảm trừ. Mẫu số của tỷ lệ là Doanh thu phòng tính như ADR (tổng `Total` của giao dịch Revenue mang `BindingCode` `ROOM_DAY`, `EAL_IN`, `EAL_OUT` có `DateSystem` trong khoảng, cặp huỷ tự triệt tiêu; thuê giờ và mã gán mới không vào mẫu số, như BR-M15-025): Theo người dùng doanh thu phòng cả kỳ của khách sạn, Theo tháng và Theo người và tháng dùng doanh thu phòng của tháng (tháng chỉ có một phần trong kỳ thì chỉ cộng phần đó). Tỷ lệ (%) bằng Giảm trừ chia Doanh thu phòng nhân 100, làm tròn nửa lên một chữ số thập phân; mẫu số bằng 0 thì hiển thị "-" (BR-M15-008). Thứ tự: Theo người thì Giảm trừ giảm dần; Theo tháng thì tháng tăng dần; Theo người và tháng thì tháng tăng dần rồi Giảm trừ giảm dần. Hàng Tổng tính trên toàn bộ kết quả, với tỷ lệ bằng tổng Giảm trừ chia doanh thu phòng của cả kỳ. Định nghĩa người ghi, điều chỉnh và mẫu số do người viết đề xuất [CẦN XÁC NHẬN: OQ-M15-023]. | DC-05; DC-07; XF-20 bước 2; S3-34 |
| BR-M15-104 | PHẢI | Phần Điều chỉnh kiểm kê liệt kê biến động kho loại Adjustment (2) có `Date` trong kỳ của khách sạn từ VW-13; mỗi dòng kho nối với dòng phiếu kiểm kê qua `StockCountLine.StockMovementId` và với phiếu `StockCount`. Người lập phiếu là `StockCount.CreatedUser`; Người duyệt là `StockCount.ResolvedUser` ("-" khi phiếu không qua duyệt người thứ hai); dòng Adjustment không nối được với phiếu hiện "-" ở cả hai cột người. Báo cáo chỉ đếm dòng có biến động Adjustment nối được qua `StockCountLine.StockMovementId` (Kết quả Đã ghi, 1); dòng có Kết quả Khớp (2) hoặc Bỏ qua do sản phẩm không còn theo dõi kho (4, `Skipped`, hợp đồng 0.4.43, không ghi kho) không có biến động nên không vào số dòng giảm tồn hay tăng tồn và không thành cột riêng: báo cáo không đếm dòng phiếu theo `Result` (AC-M15-243). Tuần là tuần lịch từ thứ Hai đến Chủ nhật của `StockMovement.Date`, ghi bằng ngày thứ Hai ("Tuần từ dd/MM/yyyy"). Mỗi dòng bảng nhóm theo (Người lập phiếu, Người duyệt, Tuần) với Số dòng giảm tồn (`Quantity` âm), Giá trị giảm tồn, Số dòng tăng tồn (`Quantity` dương), Giá trị tăng tồn; giá trị là tổng của giá trị tuyệt đối `Quantity` nhân `UnitPrice` đã chép vào dòng phiếu lúc ghi (`StockCountLine.UnitPrice`, VW-13, hợp đồng 0.4.46); dòng phiếu có `UnitPrice` trống (ghi trước bản 0.4.46) đóng góp giá trị 0 và vẫn đếm vào số dòng; số lượng của các sản phẩm khác đơn vị không cộng được nên không có cột số lượng. Thứ tự: Tuần giảm dần rồi Giá trị giảm tồn giảm dần. Người lập phiếu, người gửi duyệt và người duyệt hoặc từ chối là các cột VW-13 công bố theo hợp đồng 0.4.1 (SM-10), tên cột theo mục 5 của MOD-12 (OQ-M15-015 đã đóng); chỉ phiếu Đã ghi (`Status` Posted 2) có dòng Adjustment; tuần bắt đầu thứ Hai do người viết đề xuất [CẦN XÁC NHẬN: OQ-M15-023]. Bảng theo người và theo tuần này là lưới đỡ cho việc kiểm soát phiếu kiểm kê lệch lớn của MOD-12: người xem thấy ai lập, ai duyệt và tuần nào có nhiều điều chỉnh giảm tồn, không thay bước duyệt của MOD-12. | XF-18 bước 2; SM-10; INV-20; VW-13; VW-07; S4-35 |
| BR-M15-105 | PHẢI | Xuất tạo tệp Excel hai trang tính "Đền bù và điều chỉnh" và "Điều chỉnh kiểm kê" theo BR-M15-014 và BR-M15-013; báo cáo KHÔNG có nút In. Hai phần phân trang riêng theo DC-14. Báo cáo KHÔNG hiện họ tên hay số giấy tờ của khách, chỉ hiện tên người dùng của core. | BR-M15-013; BR-M15-014; DC-14; BR-M15-012 |
| BR-M15-155 | PHẢI | Phạm vi của báo cáo là ba nhóm: đền bù (`BindingCode` `COMPENSATION`), điều chỉnh doanh thu (`ReferentType` Edit) và điều chỉnh kiểm kê. Báo cáo KHÔNG đếm huỷ giao dịch đã thu (cặp ở trang 100), Huỷ và ghi lại (`ReferentType` 3), giảm giá toàn đơn (`IsDiscountTrans`), hoàn tiền; riêng dòng bổ sung `ROOM_DAY` của điều chỉnh (`PostMode` Adjustment) được đếm ở nhóm điều chỉnh theo BR-M15-102 và vẫn nằm trong doanh thu phòng của ngày ghi ở các báo cáo doanh thu (BR-M15-072; chỉ M15-F12 phân loại dòng này, hợp đồng 0.4.44, XF-22 bước 2; OQ-M15-054 đã đóng), nên dưới bảng phần Đền bù và điều chỉnh có dòng chú thích "Báo cáo chỉ gồm đền bù, điều chỉnh doanh thu và điều chỉnh kiểm kê; không gồm huỷ giao dịch, giảm giá toàn đơn và hoàn tiền." (Xuất và In giữ chú thích). Giá trị của phần Điều chỉnh kiểm kê theo đơn giá chép vào dòng phiếu lúc ghi (`StockCountLine.UnitPrice`, hợp đồng 0.4.46, XF-18 bước 2, L2-09) nên cố định và không đổi khi đổi giá bán; tiêu đề cột ghi "Giá trị giảm tồn" và "Giá trị tăng tồn"; báo cáo KHÔNG đọc `Product.Price`. | R6-15-20; D32; BR-M15-009; BR-M15-101; BR-M15-102; BR-M15-104 |

#### Luồng
Áp dụng LF-M15-01, LF-M15-02. Các bước tính riêng của chức năng:

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Hệ thống | Đọc VW-05 dạng danh sách phân trang (trang khác 100) lọc `Nature` Revenue, khoảng `DateSystem` và một trong ba bộ lọc rời nhau: `BindingCode` `COMPENSATION` (đền bù), `PostMode` Adjustment, `ReferentType` Edit cùng `PostMode` Normal (điều chỉnh, bỏ dòng mang `COMPENSATION`), cộng dồn theo (người ghi, tháng) (ngoại lệ (h) của BR-M15-007); đọc VW-05 dạng tổng gom (BR-M15-007) cho giao dịch tiền phòng của mẫu số | Ba tập giao dịch (BR-M15-101, BR-M15-102, BR-M15-103) |
| 2 | Hệ thống | Nhóm theo `CreatedUser` và tháng của `DateSystem` theo ô Xem theo; tính Giảm trừ, doanh thu phòng và tỷ lệ | Phần Đền bù và điều chỉnh (BR-M15-103) |
| 3 | Hệ thống | Đọc VW-13 lấy biến động Adjustment, dòng phiếu (kèm `UnitPrice`) và phiếu | Tập điều chỉnh kiểm kê (BR-M15-104) |
| 4 | Hệ thống | Nhóm theo (Người lập phiếu, Người duyệt, Tuần), tính số dòng và giá trị, sắp thứ tự, phân trang | Phần Điều chỉnh kiểm kê (BR-M15-104) |

#### Hậu điều kiện
Không dữ liệu nào đổi; không giao dịch, phiếu kiểm kê hay nhật ký nghiệp vụ nào được tạo, sửa hay duyệt. Người dùng thấy hai phần của đúng khách sạn đã chọn, kèm "Số liệu lúc" và ngày hệ thống. Xuất sinh nhật ký thao tác của core (BR-M15-013).

#### Nghiệm thu
AC-M15-001, AC-M15-002, AC-M15-003, AC-M15-004, AC-M15-005, AC-M15-006, AC-M15-007, AC-M15-008, AC-M15-009, AC-M15-010, AC-M15-011, AC-M15-012, AC-M15-013, AC-M15-014, AC-M15-015, AC-M15-016, AC-M15-017, AC-M15-018, AC-M15-019, AC-M15-020, AC-M15-092, AC-M15-093, AC-M15-094, AC-M15-114, AC-M15-115, AC-M15-116, AC-M15-117, AC-M15-118, AC-M15-119, AC-M15-202, AC-M15-233, AC-M15-243, AC-M15-244.

#### Nguồn
Phiếu 0.4.0 dòng S3-34 và S4-35 (báo cáo đền bù và điều chỉnh theo người, điều chỉnh kiểm kê theo người và tuần); hợp đồng luồng 0.4.0: XF-08, XF-16, XF-18, XF-20, XF-22, VW-05, VW-07, VW-13, GAP-14, GAP-20, DC-05, DC-07, DC-09; D32. Bản cũ chưa có báo cáo này.

