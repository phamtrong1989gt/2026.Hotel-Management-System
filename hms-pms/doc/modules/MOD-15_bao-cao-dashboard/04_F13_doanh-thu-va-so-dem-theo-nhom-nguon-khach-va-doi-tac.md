---
part_of: MOD-15
file: 04_F13_doanh-thu-va-so-dem-theo-nhom-nguon-khach-va-doi-tac.md
kind: function
function: M15-F13
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F13.md]
---
### M15-F13 Doanh thu và số đêm theo nhóm nguồn khách và đối tác

#### Mục đích
Cho quản lý khách sạn, chủ sở hữu và kế toán xem doanh thu (đã gồm thuế và phí) và số đêm phòng của khách sạn trong một khoảng ngày kinh doanh, nhóm theo nhóm nguồn khách của đơn và theo đối tác của đơn, kèm tổng và tỷ trọng, để biết nguồn khách nào mang lại doanh thu và đêm phòng. Báo cáo chỉ đọc, không thay thế báo cáo doanh thu theo nhóm dịch vụ (M15-F04) và không phải báo cáo theo kênh bán (để giai đoạn 2, D78).

#### Tác nhân và tiền điều kiện
Quản lý khách sạn, chủ sở hữu, kế toán. Phạm vi `per_hotel`: người dùng chọn khách sạn trong bộ lọc và đổi được (D21); nhóm nguồn khách và đối tác thuộc khách sạn đang chọn (D75). Tiền điều kiện: người dùng đã đăng nhập qua core; khách sạn thuộc tập được gán nếu core đã cấu hình (INV-05); khách sạn đã có ngày hệ thống (BR-M15-006).

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M15-F13-VIEW | Ô chọn Khách sạn; ô chọn Từ ngày và Đến ngày; ô chọn Xem theo (Theo nhóm nguồn khách, Theo đối tác); ô chọn nhiều Nhóm nguồn khách; ô chọn nhiều Đối tác; nút Xem; bảng kết quả; phân trang | Chọn bộ lọc, chạy và xem doanh thu và số đêm theo nhóm nguồn khách hoặc đối tác | Luôn hiện, chỉ đọc. Nút Xem khoá khi chưa chọn khách sạn, khi khách sạn chưa có ngày hệ thống hoặc khi đang chạy (bộ lọc sai thì báo lỗi dưới ô khi bấm Xem, BR-M15-006) |
| M15-F13-EXPORT | Nút Xuất | Xuất bảng đang xem ra tệp Excel (LF-M15-02) | Khoá khi báo cáo chưa chạy hoặc đang lỗi |
| M15-F13-PRINT | Nút In | In bảng đang xem (LF-M15-02) | Khoá khi báo cáo chưa chạy hoặc đang lỗi |
| - | Nút Đặt lại bộ lọc | Đưa các ô lọc về giá trị mặc định, giữ nguyên khách sạn đang chọn | Luôn hiện |

#### Trường dữ liệu

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `HotelId` (ô Khách sạn) | int | có | khách sạn thuộc tập xem được | khách sạn dùng gần nhất trong phiên | BR-M15-001, BR-M15-002, BR-M15-003 |
| `FromDate` (Từ ngày) | date | có | không lớn hơn `ToDate`; khoảng tối đa 366 ngày | ngày đầu của tháng chứa D | BR-M15-006, BR-M15-007, BR-M15-109 |
| `ToDate` (Đến ngày) | date | có | không lớn hơn D | D | BR-M15-006, BR-M15-109 |
| `ViewMode` (Xem theo) | tinyint | có | 0 là Theo nhóm nguồn khách; 1 là Theo đối tác | 0 | BR-M15-109, BR-M15-111 |
| `PartnerGroupIds` (Nhóm nguồn khách) | danh sách `PartnerGroup.Id`, chọn nhiều | không | nhóm nguồn khách của khách sạn đang chọn, gồm cả nhóm Ngừng sử dụng, kèm mục "Chưa xếp nhóm" (đơn không có nhóm, BR-M15-109) không phải `PartnerGroup.Id` nên máy chủ nhận như một giá trị lọc riêng là đơn có `PartnerGroupId` trống; đổi khách sạn thì về trống | rỗng, nghĩa là mọi nhóm | BR-M15-015, BR-M15-109 |
| `PartnerIds` (Đối tác) | danh sách `Partner.Id`, chọn nhiều | không | đối tác của khách sạn đang chọn, gồm cả đối tác Ngừng sử dụng; đổi khách sạn thì về trống | rỗng, nghĩa là mọi đối tác | BR-M15-015, BR-M15-109 |
| Nhóm nguồn khách | chuỗi, chỉ hiển thị | không | `PartnerGroup.Name` của nhóm nguồn khách của đơn; "Chưa xếp nhóm" khi đơn không có nhóm | tính khi nạp | BR-M15-111 |
| Đối tác | chuỗi, chỉ hiển thị | không | `Partner.Name` của đối tác của đơn; chỉ có khi Xem theo đối tác | tính khi nạp | BR-M15-111 |
| Số đêm phòng | int, chỉ hiển thị | không | số nguyên không âm, theo định nghĩa phòng-đêm bán | tính khi nạp | BR-M15-112 |
| Doanh thu | số tiền VND, chỉ hiển thị | không | tổng `Total` của giao dịch Revenue của các đơn thuộc dòng; có thể âm | tính khi nạp | BR-M15-110 |
| Tỷ trọng doanh thu (%) | decimal một chữ số thập phân, chỉ hiển thị | không | "-" khi Doanh thu của hàng Tổng bằng 0 | tính khi nạp | BR-M15-113 |
| Tỷ trọng số đêm (%) | decimal một chữ số thập phân, chỉ hiển thị | không | "-" khi Số đêm phòng của hàng Tổng bằng 0 | tính khi nạp | BR-M15-113 |
| Hàng Tổng | chỉ hiển thị | không | cộng mọi dòng cùng cấp; bằng tổng của cả kỳ, không chỉ trang đang xem | tính khi nạp | BR-M15-007, BR-M15-114 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M15-001, BR-M15-002, BR-M15-003, BR-M15-004, BR-M15-005, BR-M15-006, BR-M15-007, BR-M15-008, BR-M15-009, BR-M15-010, BR-M15-011, BR-M15-012, BR-M15-013, BR-M15-014, BR-M15-015, BR-M15-016.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M15-109 | PHẢI | `Đến ngày` KHÔNG lớn hơn ngày hệ thống D. Mặc định `Từ ngày` là ngày đầu của tháng chứa D và `Đến ngày` là D. Ô Xem theo chọn một trong hai cách: Theo nhóm nguồn khách (mỗi nhóm một dòng) hoặc Theo đối tác (mỗi nhóm một dòng nhóm, bên dưới là các đối tác con). Hai ô lọc Nhóm nguồn khách và Đối tác chọn nhiều, không chọn gì được hiểu là mọi bản ghi; ô Nhóm nguồn khách có thêm mục "Chưa xếp nhóm" (đơn không có nhóm) để lọc riêng; hai ô kết hợp bằng "và"; ô nào cũng lọc theo nhóm và đối tác của ĐƠN, không theo nhóm mặc định của đối tác. Khi khoảng có ngày D, hàng Tổng hiện chú thích "Gồm ngày hệ thống chưa đóng: số liệu của ngày [D] là Tạm tính." vì tiền phòng đêm D chỉ ghi lúc tính tiền phòng hoặc đóng ngày trong khi đêm D của phòng-đơn đang ở đã tính vào số đêm (BR-M15-024). | D78; DC-01; INV-04; BR-M15-024 |
| BR-M15-110 | PHẢI | Doanh thu của một dòng là tổng `Total` (đã gồm thuế và phí) của các giao dịch trong VW-05 thoả: cùng khách sạn; `Nature` Revenue (0) theo giá trị đã chép vào giao dịch lúc ghi (DC-05); `DateSystem` nằm trong kỳ; thuộc một đơn của dòng. Chỉ giao dịch hiệu lực vào số liệu: giao dịch đã huỷ và giao dịch đảo dấu của nó cùng `DateSystem` (INV-12) và tổng cặp bằng 0 (INV-25), nên báo cáo cộng cả hai dòng như BR-M15-038 của M15-F04 mà kết quả bằng loại cả cặp; báo cáo KHÔNG lọc theo `Page`. Giao dịch Revenue số lượng âm (điều chỉnh, đền bù, giảm giá toàn đơn) làm giảm doanh thu của đơn đó, hiển thị số âm, không ẩn. Mọi loại dịch vụ Revenue đều vào, kể cả tiền phòng thuê giờ và phí huỷ; giao dịch `Nature` Payment không vào. Cột là tổng cột đã lưu, KHÔNG tính lại bằng công thức DC-04 (BR-M15-009). Khi hai ô lọc Nhóm nguồn khách và Đối tác để trống, hàng Tổng bằng tổng `Total` Revenue của cả kỳ, tức bằng cột Tổng cộng của hàng Tổng ở M15-F04 cùng kỳ khi M15-F04 không lọc loại dịch vụ. | D78; DC-04; DC-05; INV-12; INV-25; BR-M15-036; BR-M15-038 |
| BR-M15-111 | PHẢI | Mỗi giao dịch và mỗi phòng-đơn thuộc đúng một đơn (`ReservationId`). Nhóm nguồn khách của dòng là `PartnerGroupId` của đơn và đối tác của dòng là `PartnerId` của đơn, đọc từ VW-04; báo cáo KHÔNG dùng nhóm mặc định của đối tác (`Partner.PartnerGroupId`) để tránh hai nguồn cho một con số. `PartnerGroupId` của đơn là nhóm áp giá (nhóm dùng để tra giá lúc đặt; người có quyền chọn được nhóm khác nhóm mặc định của đối tác, và nhóm hoặc đối tác của đơn đổi được giữa chừng), nên (1) khách lẻ được cho giá công ty hiện là doanh thu của nhóm "Công ty"; (2) đổi nhóm hoặc đối tác của một đơn chuyển toàn bộ doanh thu và số đêm của đơn đó sang dòng khác ở mọi kỳ, kể cả kỳ đã đóng, nên số của F13 cho một kỳ đã đóng có thể đổi theo thời điểm xem [CẦN XÁC NHẬN: OQ-M15-033]. Tên nhóm và tên đối tác đọc theo `Id` từ VW-09 kèm `HotelId` của báo cáo, nên chỉ có hồ sơ của khách sạn đang xem và bản ghi Ngừng sử dụng vẫn hiện đúng tên (D75, INV-37, BR-M15-015). Đơn không có nhóm nguồn khách hiện ở dòng "Chưa xếp nhóm", xếp cuối bảng; `PartnerGroupId` của đơn bắt buộc (MOD-06) nên dòng này chỉ có với dữ liệu cũ và là đường phòng vệ, không phải trường hợp thường (L2-08). Một đối tác có thể xuất hiện dưới hai nhóm khi các đơn của họ mang hai nhóm khác nhau; mỗi đơn chỉ vào một nhóm và một đối tác nên hàng Tổng không đếm trùng [CẦN XÁC NHẬN: OQ-M15-033]. | D78; VW-04; VW-09; INV-37 |
| BR-M15-112 | PHẢI | Số đêm phòng của một phòng-đơn trong kỳ là số ngày X trong khoảng `Từ ngày` đến `Đến ngày` thoả cả năm điều kiện của phòng-đêm bán (BR-M15-026): cùng khách sạn; `RentalType` là Day (0); `Status` là Checkin (3) hoặc Checkout (4); ngày của `CheckInTime` không sau X; X nhỏ hơn ngày của `CheckOutTime`. Số đêm của một dòng là tổng số đêm của các phòng-đơn thuộc các đơn của dòng. Phòng-đơn Booked, Cancel, NoShow và thuê giờ KHÔNG có đêm, nhưng doanh thu của chúng (phí huỷ, tiền thuê giờ) vẫn nằm ở cột Doanh thu, nên một dòng có thể có doanh thu lớn mà Số đêm bằng 0. Khi hai ô lọc để trống, hàng Tổng của Số đêm phòng bằng Phòng-đêm bán của M15-F02 cùng khách sạn và cùng kỳ. | D78; BR-M15-026; VW-03; SM-01 |
| BR-M15-113 | PHẢI | Tỷ trọng doanh thu (%) của một dòng bằng Doanh thu của dòng chia Doanh thu của hàng Tổng nhân 100; tỷ trọng số đêm (%) bằng Số đêm phòng của dòng chia Số đêm phòng của hàng Tổng nhân 100; cả hai làm tròn nửa lên một chữ số thập phân từ các tổng chưa làm tròn (BR-M15-009). Hàng Tổng hiện 100.0 khi mẫu số khác 0, ngược lại hiện "-" (BR-M15-008); dòng có doanh thu âm hiện tỷ trọng âm. Tổng các tỷ trọng của dòng con có thể lệch 100.0 một chút do làm tròn; báo cáo KHÔNG chỉnh để khớp. Thứ tự dòng: Doanh thu giảm dần, bằng nhau thì theo tên tăng dần; dòng "Chưa xếp nhóm" luôn ở cuối. | D78; BR-M15-008; BR-M15-009; BR-M15-041 |
| BR-M15-114 | PHẢI | Cách tính ở máy chủ, đọc ba dạng của hợp đồng 0.4.35 (D79) tại cùng mốc đọc, mỗi truy vấn kèm `HotelId` của báo cáo (INV-05). (a) Doanh thu: đọc VW-05 dạng tổng gom theo `ReservationId` cho khoảng `DateSystem` từ `Từ ngày` đến `Đến ngày` (tối đa 366 ngày, hai đầu tính cả); mỗi dòng là một nhóm (mã đơn, `Nature`, `BindingCode`, `IsDiscountTrans`) với tổng `Total` và tổng `TotalFirstTax` có dấu và số dòng giao dịch (kể cả dòng đảo dấu, báo cáo không dùng số này); máy chủ giữ nhóm có `Nature` Revenue (0), kể cả nhóm giảm giá toàn đơn (`IsDiscountTrans`), và cộng `Total` (đã gồm thuế và phí theo BR-M15-110, không lấy `TotalFirstTax`) theo `ReservationId` (nhóm đã là số ròng của cặp giao dịch huỷ và đảo dấu), rồi đọc VW-04 theo lô từ 1 đến 100 `ReservationId` mỗi lần (danh sách rỗng hoặc quá 100 mã bị từ chối) để lấy `PartnerGroupId` và `PartnerId` của đơn, mỗi mã đơn tra tối đa một lần trong một lần chạy; máy chủ cộng dồn từng trang rồi bỏ trang, KHÔNG giữ toàn bộ dòng. (b) Số đêm: đọc VW-03 dạng đếm nhóm cho khoảng ngày giao từ `Từ ngày` đến `Đến ngày` bằng một truy vấn logic (máy chủ đọc mọi trang theo thứ tự cố định rồi cộng dồn, BR-M15-007), kèm chiều `PartnerGroupId` và `PartnerId` của đơn, giữ nhóm có `RentalType` Day và `Status` Checkin hoặc Checkout; phòng-đơn được đếm vào mỗi đêm trong [ngày nhận, ngày trả), nên Số đêm của một dòng là tổng số đếm của mọi ngày của kỳ thuộc dòng; phòng-đơn thuê giờ qua nửa đêm vẫn được đếm vào đêm ở dạng này nên báo cáo loại bằng `RentalType` Day; phòng-đơn có ngày nhận bằng ngày trả (thuê trong ngày) không đếm vào đêm nào và có số đêm 0 theo quy ước của VW-03; báo cáo KHÔNG đọc dòng phòng-đơn nào. (c) Tên nhóm và tên đối tác đọc theo `Id` từ VW-09 kèm `HotelId`. Phần (a) là ngoại lệ có tên còn lại của BR-M15-007 vì VW-05 không có chiều nhóm nguồn khách và đối tác của đơn; phần (b) người gọi không phải đọc từng trang vì là một truy vấn logic. Tổng các dòng PHẢI bằng hàng Tổng, cả Doanh thu lẫn Số đêm phòng; khác nhau hoặc một truy vấn lỗi thì báo "Lỗi tính báo cáo, vui lòng thử lại." và không hiện số (BR-M15-011). | D78; D79; BR-M15-005; BR-M15-007; BR-M15-010; BR-M15-011; DC-14; INV-05 |
| BR-M15-156 | PHẢI | Cách xem Theo đối tác là bảng hai cấp (dòng nhóm nguồn khách, bên dưới là dòng đối tác). Phân trang theo dòng đối tác: ba mức 20, 50, 100 là số dòng đối tác mỗi trang, dòng nhóm của các đối tác nằm trên trang được lặp lại ở đầu nhóm của mỗi trang và không đếm vào số dòng của trang; "tổng số dòng" của bảng là số dòng đối tác khớp bộ lọc; thứ tự cố định theo BR-M15-113 (nhóm theo Doanh thu giảm dần, đối tác trong nhóm theo Doanh thu giảm dần, "Chưa xếp nhóm" cuối), KHÔNG sắp theo cột. Dòng nhóm luôn hiện Doanh thu và Số đêm phòng của cả nhóm (không chỉ phần các đối tác nằm trên trang). Xuất và trần 50,000 dòng đếm theo dòng đối tác, tệp ghi cả dòng nhóm. Cách xem Theo nhóm nguồn khách một cấp phân trang theo dòng nhóm. | R6-15-15; DC-14; BR-M15-007; BR-M15-113; BR-M15-014 |

#### Luồng
Áp dụng LF-M15-01, LF-M15-02. Các bước tính riêng của chức năng:

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Hệ thống | Đọc VW-05 dạng tổng gom theo `ReservationId` cho khoảng `DateSystem` của kỳ, giữ nhóm `Nature` Revenue; cộng `Total` theo `ReservationId` | Doanh thu theo đơn (BR-M15-110, BR-M15-114) |
| 2 | Hệ thống | Đọc VW-03 dạng đếm nhóm cho khoảng ngày giao của kỳ kèm chiều `PartnerGroupId` và `PartnerId` của đơn, giữ nhóm `RentalType` Day và `Status` Checkin hoặc Checkout; cộng số đếm theo (nhóm nguồn khách, đối tác) | Số đêm theo (nhóm nguồn khách, đối tác) (BR-M15-112, BR-M15-114) |
| 3 | Hệ thống | Đọc VW-04 theo lô tối đa 100 `ReservationId` lấy `PartnerGroupId` và `PartnerId` của các đơn có doanh thu, cộng doanh thu vào dòng gom; đọc VW-09 kèm `HotelId` lấy tên nhóm và tên đối tác | Mỗi đơn có nhóm nguồn khách và đối tác (BR-M15-111, BR-M15-114) |
| 4 | Hệ thống | Hợp doanh thu và số đêm theo (nhóm nguồn khách, đối tác); áp ô lọc Nhóm nguồn khách và Đối tác, gom theo cách xem, tính tổng, tỷ trọng và sắp thứ tự | Bảng kết quả (BR-M15-109, BR-M15-113) |
| 5 | Hệ thống | Kiểm tổng các dòng bằng hàng Tổng | Khác nhau: báo lỗi, không hiện số (BR-M15-114) |

#### Hậu điều kiện
Không dữ liệu nào đổi. Người dùng thấy doanh thu và số đêm của đúng khách sạn đã chọn, nhóm theo nhóm nguồn khách hoặc đối tác, kèm "Số liệu lúc" và ngày hệ thống. Xuất và In sinh nhật ký thao tác của core (BR-M15-013).

#### Nghiệm thu
AC-M15-001, AC-M15-002, AC-M15-003, AC-M15-004, AC-M15-005, AC-M15-006, AC-M15-007, AC-M15-008, AC-M15-009, AC-M15-010, AC-M15-011, AC-M15-012, AC-M15-014, AC-M15-015, AC-M15-017, AC-M15-018, AC-M15-019, AC-M15-020, AC-M15-092, AC-M15-093, AC-M15-094, AC-M15-129, AC-M15-130, AC-M15-131, AC-M15-132, AC-M15-133, AC-M15-134, AC-M15-151, AC-M15-161, AC-M15-189, AC-M15-203, AC-M15-204.

#### Nguồn
Quyết định D78 (người dùng, 2026-11-18: bốn báo cáo thống kê, trong đó doanh thu và số đêm theo nhóm nguồn khách và đối tác); hợp đồng luồng 0.4.34: VW-03, VW-04, VW-05, VW-09, XF-20 bước 2, DC-04, DC-05, INV-12, INV-25, INV-37; quy tắc BR-M15-024, BR-M15-026, BR-M15-036, BR-M15-038 của M15-F02 và M15-F04. Bản cũ chưa có báo cáo này. Quyết định D79 (người dùng, 2026-11-19) và hợp đồng luồng 0.4.35: VW-03 (dạng đếm nhóm có chiều nhóm nguồn khách và đối tác, quy ước thuê trong ngày), VW-04 (lọc theo danh sách mã đơn), VW-05 (dạng tổng gom theo đơn), INV-05.

