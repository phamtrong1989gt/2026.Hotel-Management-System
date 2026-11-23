---
part_of: MOD-15
file: 04_F02_adr-gia-phong-binh-quan-thuc-thu.md
kind: function
function: M15-F02
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F02.md]
---
### M15-F02 ADR (giá phòng bình quân thực thu)

#### Mục đích
Cho GM và kế toán xem giá phòng bình quân thực thu (ADR) theo ngày hoặc theo tháng: tổng tiền phòng (`Total`, tiền cuối khách phải thanh toán, đã gồm thuế và phí dịch vụ) chia số phòng-đêm đã bán. ADR cho biết mỗi phòng-đêm bán ra thu về bao nhiêu tiền sau chiết khấu của chính các dòng tiền phòng; giảm giá toàn đơn (dịch vụ giảm giá riêng, D69) không gán mã tiền phòng nên không trừ vào ADR và hiện ở cột phụ riêng (BR-M15-148).

#### Tác nhân và tiền điều kiện
GM, kế toán. Phạm vi `per_hotel`: người dùng chọn khách sạn trong bộ lọc và đổi được (D21). Tiền điều kiện: người dùng đã đăng nhập qua core; khách sạn thuộc tập được gán nếu core đã cấu hình (INV-05); khách sạn đã có ngày hệ thống (BR-M15-006).

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M15-F02-VIEW | Ô chọn Khách sạn; ô chọn Từ ngày và Đến ngày; ô chọn Cách xem (Theo ngày, Theo tháng); nút Xem; bảng kết quả (cột Số liệu hiện nhãn Tạm tính); phân trang | Chọn bộ lọc, chạy và xem báo cáo ADR | Luôn hiện, chỉ đọc. Nút Xem khoá khi chưa chọn khách sạn, khi khách sạn chưa có ngày hệ thống hoặc khi đang chạy (bộ lọc sai thì báo lỗi dưới ô khi bấm Xem, BR-M15-006) |
| M15-F02-EXPORT | Nút Xuất | Xuất bảng đang xem ra tệp Excel (LF-M15-02) | Khoá khi báo cáo chưa chạy hoặc đang lỗi |
| M15-F02-PRINT | Nút In | In bảng đang xem (LF-M15-02) | Khoá khi báo cáo chưa chạy hoặc đang lỗi |
| - | Nút Đặt lại bộ lọc | Đưa các ô lọc về giá trị mặc định, giữ nguyên khách sạn đang chọn | Luôn hiện |

#### Trường dữ liệu

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `HotelId` (ô Khách sạn) | int | có | khách sạn thuộc tập xem được | khách sạn dùng gần nhất trong phiên | BR-M15-001, BR-M15-002, BR-M15-003 |
| `FromDate` (Từ ngày) | date | có | không lớn hơn `ToDate`; khoảng tối đa 366 ngày | ngày đầu của tháng chứa D | BR-M15-006, BR-M15-007, BR-M15-024 |
| `ToDate` (Đến ngày) | date | có | không lớn hơn D | D | BR-M15-006, BR-M15-024 |
| `ViewMode` (Cách xem) | tinyint | có | 0 là Theo ngày; 1 là Theo tháng | 0 | BR-M15-024 |
| Kỳ | chuỗi, chỉ hiển thị | không | dd/MM/yyyy khi Theo ngày; MM/yyyy khi Theo tháng (chỉ gồm ngày nằm trong khoảng đã chọn) | tính khi nạp | BR-M15-024 |
| Số liệu | chuỗi, chỉ hiển thị | không | "Tạm tính" ở dòng của ngày D (Theo ngày) hoặc của tháng chứa D (Theo tháng); trống ở dòng khác; hàng Tổng hiện dòng chú thích khi khoảng có ngày D | tính khi nạp | BR-M15-024 |
| Tiền phòng theo ngày | số tiền VND, chỉ hiển thị | không | tổng `Total` của giao dịch mang `BindingCode` `ROOM_DAY` | tính khi nạp | BR-M15-025 |
| Phụ phí đến sớm | số tiền VND, chỉ hiển thị | không | tổng `Total` của giao dịch mang `BindingCode` `EAL_IN` | tính khi nạp | BR-M15-025 |
| Phụ phí về muộn | số tiền VND, chỉ hiển thị | không | tổng `Total` của giao dịch mang `BindingCode` `EAL_OUT` | tính khi nạp | BR-M15-025 |
| Doanh thu phòng | số tiền VND, chỉ hiển thị | không | tổng ba cột trên | tính khi nạp | BR-M15-025 |
| Phòng-đêm bán | int, chỉ hiển thị | không | số nguyên không âm | tính khi nạp | BR-M15-026 |
| ADR | số tiền VND, chỉ hiển thị | không | "-" khi Phòng-đêm bán bằng 0 | tính khi nạp | BR-M15-027 |
| Doanh thu thuê giờ | số tiền VND, chỉ hiển thị | không | tổng `Total` của giao dịch mang `BindingCode` `ROOM_HOUR`; không tính vào ADR | tính khi nạp | BR-M15-028 |
| Giảm giá toàn đơn (không trừ vào ADR) | số tiền VND, chỉ hiển thị | không | tổng `Total` của giao dịch Revenue có `IsDiscountTrans` true theo ngày kinh doanh, thường là số âm; chỉ để xem | tính khi nạp | BR-M15-148 |
| Hàng Tổng | chỉ hiển thị | không | cộng mọi dòng; ADR của hàng Tổng bằng tổng doanh thu phòng chia tổng phòng-đêm bán | tính khi nạp | BR-M15-027 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M15-001, BR-M15-002, BR-M15-003, BR-M15-004, BR-M15-005, BR-M15-006, BR-M15-007, BR-M15-008, BR-M15-009, BR-M15-010, BR-M15-011, BR-M15-012, BR-M15-013, BR-M15-014, BR-M15-015, BR-M15-016.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M15-024 | PHẢI | `Đến ngày` KHÔNG lớn hơn ngày hệ thống D. Mặc định `Từ ngày` là ngày đầu của tháng chứa D và `Đến ngày` là D. Cách xem Theo ngày cho mỗi ngày một dòng; cách xem Theo tháng cho mỗi tháng lịch một dòng, chỉ cộng các ngày nằm trong khoảng đã chọn (tháng chỉ có một phần thì hiện đúng phần đó). Ngày của doanh thu là `DateSystem` của giao dịch; ngày của phòng-đêm là đêm bán. Dòng của ngày D (Theo ngày) và dòng của tháng chứa D (Theo tháng) ghi "Tạm tính" ở cột Số liệu kèm câu "Ngày chưa đóng, số liệu có thể đổi tới khi đóng ngày.", vì tiền phòng đêm D chỉ ghi lúc tính tiền phòng hoặc đóng ngày trong khi phòng-đêm bán của đêm D đã tính nên ADR của ngày D có thể thấp; hàng Tổng hiện chú thích "Gồm ngày hệ thống chưa đóng: số liệu của ngày [D] là Tạm tính." khi khoảng có ngày D. Dòng ngày nhỏ hơn D không có nhãn. | `M18_BaoCaoDashboard.md` báo cáo 2 (theo ngày hoặc tháng); DC-01; M4-10 |
| BR-M15-025 | PHẢI | Doanh thu phòng của một kỳ là tổng `Total` (tiền cuối khách phải thanh toán, đã gồm thuế và phí dịch vụ, D83) của các giao dịch trong VW-05 thoả: cùng khách sạn; `Nature` Revenue (0); `DateSystem` nằm trong kỳ; `BindingCode` đã chép vào giao dịch lúc ghi là `ROOM_DAY`, `EAL_IN` hoặc `EAL_OUT` (DC-05). Báo cáo phân loại theo `BindingCode` và dịch vụ đã chép vào giao dịch, KHÔNG theo cấu hình `HotelServiceBinding` hiện tại, nên khách sạn đổi dịch vụ gán sau này không làm đổi doanh thu phòng của kỳ cũ (OQ-M15-007 đã đóng). Cột cộng là `Total` (sau chiết khấu, đã gồm phí dịch vụ và thuế); báo cáo KHÔNG tách ba khoản và KHÔNG dùng `TotalFirstTax` (OQ-M15-004 đã đóng theo D83). Giao dịch đảo dấu do huỷ nằm trong tổng nên triệt tiêu giao dịch gốc (BR-M15-038 của M15-F04 áp dụng cùng nguyên tắc). Danh sách mã gán tính vào doanh thu phòng (`ROOM_DAY`, `EAL_IN`, `EAL_OUT`) viết cố định trong module: mã gán mới thêm theo CF-01 muốn vào doanh thu phòng, ADR, RevPAR phải sửa MOD-15; giao dịch mang mã gán mới không nằm trong doanh thu phòng mà hiện ở loại dịch vụ của dịch vụ đó (M15-F04) hoặc ở nhóm Dịch vụ khác (M15-F07). | `M18_BaoCaoDashboard.md` báo cáo 2; `M10_KeToanTaiChinh.md` mục 3; XF-20 bước 2; DC-05; mục 2.3 hợp đồng (`Transaction.BindingCode`) |
| BR-M15-026 | PHẢI | Phòng-đêm bán của một ngày X là số phòng-đơn trong VW-03 thoả cả năm điều kiện: cùng khách sạn; `RentalType` là Day (0); `Status` là Checkin (3) hoặc Checkout (4); ngày của `CheckInTime` không sau X; X nhỏ hơn ngày của `CheckOutTime`. Phòng-đơn Booked chưa đến, Cancel, NoShow và phòng-đơn thuê giờ KHÔNG tính (OQ-M15-005 đã đóng). Phòng-đêm bán của một kỳ là tổng theo từng ngày của kỳ, đọc từ VW-03 dạng đếm nhóm theo (ngày, loại phòng, `RentalType`, `Status`) (BR-M15-007). | `M18_BaoCaoDashboard.md` báo cáo 2 (số đêm đã bán); VW-03; SM-01 |
| BR-M15-027 | PHẢI | ADR của một kỳ bằng Doanh thu phòng (tổng `Total`) chia Phòng-đêm bán của đúng kỳ đó, tính từ các tổng chưa làm tròn rồi làm tròn nửa lên về đồng nguyên khi hiển thị (BR-M15-009). Phòng-đêm bán bằng 0 thì ADR hiển thị "-" (BR-M15-008). ADR của hàng Tổng bằng tổng doanh thu phòng chia tổng phòng-đêm bán, KHÔNG phải trung bình cộng các ADR. | `M18_BaoCaoDashboard.md` báo cáo 2 (doanh thu phòng chia số đêm đã bán) |
| BR-M15-028 | PHẢI | Doanh thu thuê giờ (tổng `Total` của giao dịch mang `BindingCode` `ROOM_HOUR`) hiện ở cột riêng và KHÔNG tính vào Doanh thu phòng, Phòng-đêm bán hay ADR, vì thuê giờ không có đơn vị phòng-đêm (OQ-M15-003 đã đóng). | `M18_BaoCaoDashboard.md` báo cáo 2 (bốn dịch vụ tiền phòng); DC-05 |
| BR-M15-029 | PHẢI | Kỳ đã chọn không có giao dịch nào mang `BindingCode` `ROOM_DAY` và khách sạn hiện chưa gán dịch vụ cho `ROOM_DAY` (đọc `HotelServiceBinding` qua VW-07) thì báo cáo hiện cảnh báo "Khách sạn chưa cấu hình dịch vụ tiền phòng theo ngày", Doanh thu phòng và ADR hiển thị "-", và báo cáo vẫn hiện Phòng-đêm bán. Kỳ có giao dịch mang `ROOM_DAY` thì tính bình thường dù cấu hình gán hiện tại đã đổi hoặc đã bỏ. Không có giao dịch `EAL_IN` hoặc `EAL_OUT` thì cột tương ứng bằng 0 và KHÔNG cảnh báo. | CF-01; CR-07; XF-06 bước 1; DC-05 |
| BR-M15-148 | PHẢI | Cột Giảm giá toàn đơn là tổng `Total` của các dòng dạng tổng gom của VW-05 có `Nature` Revenue (0) và `IsDiscountTrans` true (cờ chép vào giao dịch lúc ghi, D70) trong kỳ; dòng này KHÔNG nằm trong Doanh thu phòng và KHÔNG nằm trong ADR (BR-M15-025), nên ADR không trừ giảm giá toàn đơn dù có mặt trong tổng doanh thu của M15-F04 và M15-F07. Ví dụ 5 phòng-đêm, Doanh thu phòng 2,500,000, giảm giá toàn đơn âm 250,000: ADR 500,000 và cột phụ ghi âm 250,000; người xem muốn giá bình quân sau giảm tự lấy hiệu hai cột chia Phòng-đêm bán. Điều chỉnh sau đóng ngày (XF-22) mang `DateSystem` là ngày ghi nên làm ADR của ngày ghi tăng, giảm hoặc âm và không đổi ADR ngày cũ; ADR âm hiển thị số âm có dấu trừ, KHÔNG đổi thành "-" (BR-M15-008 chỉ áp cho mẫu số bằng 0); nhãn Tạm tính chỉ gắn ngày D (BR-M15-024), muốn xem các điều chỉnh đã ghi thì dùng M15-F12. Cột riêng cho điều chỉnh sau đóng ngày không có vì dạng tổng gom của VW-05 không mang `PostMode` (OQ-M15-042 đã đóng). | R6-15-17; D69; D70; VW-05; XF-22; BR-M15-025; BR-M15-024 |

#### Luồng
Áp dụng LF-M15-01, LF-M15-02. Các bước tính riêng của chức năng:

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Hệ thống | Đọc VW-05 dạng tổng gom theo (`DateSystem`, `ServiceId`, `BindingCode`, `Nature`, `IsDiscountTrans`, `TaxRate`, `CreatedUser`) cho khoảng của kỳ, đọc mọi trang rồi cộng dồn (BR-M15-007), giữ nhóm `Nature` Revenue, phân theo `BindingCode` đã chép vào giao dịch và tách nhóm `IsDiscountTrans` | Tổng tiền phòng, thuê giờ và giảm giá toàn đơn của kỳ (BR-M15-025, BR-M15-028, BR-M15-148) |
| 2 | Hệ thống | Cộng `Total` của từng nhóm `BindingCode` theo ngày hoặc tháng; khi kỳ không có giao dịch `ROOM_DAY`, đọc `HotelServiceBinding` qua VW-07 để biết khách sạn hiện đã gán `ROOM_DAY` chưa | Doanh thu phòng và doanh thu thuê giờ theo kỳ; thiếu gán và không có giao dịch: cảnh báo (BR-M15-029) |
| 3 | Hệ thống | Đọc VW-03 dạng đếm nhóm theo (ngày, loại phòng, `RentalType`, `Status`) bằng một truy vấn logic cho khoảng ngày (máy chủ đọc mọi trang rồi cộng dồn, BR-M15-007) rồi cộng Phòng-đêm bán theo kỳ | Phòng-đêm bán theo kỳ (BR-M15-026) |
| 4 | Hệ thống | Tính ADR từ các tổng và tính hàng Tổng | Bảng kết quả (BR-M15-027) |

#### Hậu điều kiện
Không dữ liệu nào đổi. Người dùng thấy bảng ADR của đúng khách sạn đã chọn, kèm "Số liệu lúc" và ngày hệ thống. Xuất và In sinh nhật ký thao tác của core (BR-M15-013).

#### Nghiệm thu
AC-M15-001, AC-M15-002, AC-M15-003, AC-M15-004, AC-M15-005, AC-M15-006, AC-M15-007, AC-M15-008, AC-M15-009, AC-M15-010, AC-M15-011, AC-M15-012, AC-M15-013, AC-M15-014, AC-M15-015, AC-M15-017, AC-M15-018, AC-M15-020, AC-M15-029, AC-M15-030, AC-M15-031, AC-M15-032, AC-M15-033, AC-M15-087, AC-M15-088, AC-M15-092, AC-M15-093, AC-M15-094, AC-M15-105, AC-M15-157, AC-M15-190.

#### Nguồn
`M18_BaoCaoDashboard.md` mục 1 báo cáo 2 (ADR: doanh thu phòng chia số đêm đã bán; nguồn `ReservationRoomPrice`, `Transaction` Revenue của bốn dịch vụ tiền phòng; theo ngày hoặc tháng; cho GM và kế toán); `M10_KeToanTaiChinh.md` mục 1 điểm 1 (ghi nhận doanh thu theo đêm phát sinh) và mục 3; VW-03, VW-05, VW-07; CF-01. Bản cũ chưa có báo cáo này.

