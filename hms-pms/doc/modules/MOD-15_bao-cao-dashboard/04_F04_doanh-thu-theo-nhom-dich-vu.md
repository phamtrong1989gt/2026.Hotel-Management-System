---
part_of: MOD-15
file: 04_F04_doanh-thu-theo-nhom-dich-vu.md
kind: function
function: M15-F04
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F04.md]
---
### M15-F04 Doanh thu theo nhóm dịch vụ

#### Mục đích
Cho kế toán và GM xem doanh thu của khách sạn theo loại dịch vụ (và theo từng dịch vụ) trong một khoảng ngày kinh doanh. Tổng cộng (tổng `Total`, tiền cuối khách phải thanh toán) là số chính; Doanh thu thuần, phí dịch vụ và thuế hiện thêm ở ba cột riêng, đúng chuẩn báo cáo thuế (D83).

#### Tác nhân và tiền điều kiện
Kế toán, GM. Phạm vi `per_hotel`: người dùng chọn khách sạn trong bộ lọc và đổi được (D21). Tiền điều kiện: người dùng đã đăng nhập qua core; khách sạn thuộc tập được gán nếu core đã cấu hình (INV-05); khách sạn đã có ngày hệ thống (BR-M15-006).

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M15-F04-VIEW | Ô chọn Khách sạn; ô chọn Từ ngày và Đến ngày; ô chọn nhiều Loại dịch vụ; ô chọn Xem theo (Theo loại dịch vụ, Theo dịch vụ); ô chọn Giảm giá toàn đơn (Tất cả, Chỉ khoản giảm, Trừ khoản giảm); hộp chọn Chia theo ngày; nút Xem; bảng kết quả; phân trang | Chọn bộ lọc, chạy và xem báo cáo doanh thu | Luôn hiện, chỉ đọc. Nút Xem khoá khi chưa chọn khách sạn, khi khách sạn chưa có ngày hệ thống hoặc khi đang chạy (bộ lọc sai thì báo lỗi dưới ô khi bấm Xem, BR-M15-006) |
| M15-F04-VIEW_DETAIL | Con số Tổng cộng của một dòng nhóm hoặc dòng dịch vụ | Mở hộp thoại danh sách giao dịch cấu thành dòng đó | Khoá khi Tổng cộng của dòng bằng 0 và dòng không có giao dịch; khoá khi ô Giảm giá toàn đơn khác Tất cả (BR-M15-150) |
| M15-F04-EXPORT | Nút Xuất | Xuất bảng đang xem ra tệp Excel (LF-M15-02) | Khoá khi báo cáo chưa chạy hoặc đang lỗi |
| M15-F04-PRINT | Nút In | In bảng đang xem (LF-M15-02) | Khoá khi báo cáo chưa chạy hoặc đang lỗi |
| - | Nút Đặt lại bộ lọc | Đưa các ô lọc về giá trị mặc định, giữ nguyên khách sạn đang chọn | Luôn hiện |
| - | Nút Đóng của hộp thoại chi tiết | Đóng hộp thoại, không đổi gì | Chỉ hiện trong hộp thoại chi tiết |

#### Trường dữ liệu

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `HotelId` (ô Khách sạn) | int | có | khách sạn thuộc tập xem được | khách sạn dùng gần nhất trong phiên | BR-M15-001, BR-M15-002, BR-M15-003 |
| `FromDate` (Từ ngày) | date | có | không lớn hơn `ToDate`; khoảng tối đa 366 ngày | ngày đầu của tháng chứa D | BR-M15-006, BR-M15-007, BR-M15-035 |
| `ToDate` (Đến ngày) | date | có | không lớn hơn D | D | BR-M15-006, BR-M15-035 |
| `ServiceTypeIds` (Loại dịch vụ) | danh sách `ServiceType.Id`, chọn nhiều | không | loại dịch vụ `Nature` Revenue của khách sạn, gồm cả loại Ngừng sử dụng | rỗng, nghĩa là mọi loại | BR-M15-015, BR-M15-035 |
| `ViewMode` (Xem theo) | tinyint | có | 0 là Theo loại dịch vụ; 1 là Theo dịch vụ | 0 | BR-M15-035, BR-M15-040 |
| `GroupByDate` (Chia theo ngày) | bit | có | true hoặc false | false | BR-M15-035 |
| `DiscountFilter` (Giảm giá toàn đơn) | tinyint | có | 0 là Tất cả; 1 là Chỉ khoản giảm toàn đơn; 2 là Trừ khoản giảm toàn đơn | 0 | BR-M15-150 |
| Ngày | date, chỉ hiển thị | không | chỉ có khi Chia theo ngày; mỗi ngày có doanh thu một nhóm dòng | tính khi nạp | BR-M15-035 |
| Loại dịch vụ | chuỗi, chỉ hiển thị | không | `ServiceType.Name` | tính khi nạp | BR-M15-040 |
| Dịch vụ | chuỗi, chỉ hiển thị | không | `Service.Name`; chỉ có khi Xem theo dịch vụ | tính khi nạp | BR-M15-040 |
| Số lượng | decimal ba chữ số thập phân, chỉ hiển thị | không | tổng `Quantity` có dấu; chỉ có ở dòng dịch vụ | tính khi nạp | BR-M15-039 |
| Doanh thu thuần | số tiền VND, chỉ hiển thị | không | tổng `TotalFirstTax` | tính khi nạp | BR-M15-037 |
| Phí dịch vụ | số tiền VND, chỉ hiển thị | không | tổng `TotalService` | tính khi nạp | BR-M15-037 |
| Thuế | số tiền VND, chỉ hiển thị | không | tổng `TotalTax` | tính khi nạp | BR-M15-037 |
| Tổng cộng | số tiền VND, chỉ hiển thị | không | tổng `Total` (số chính); thường bằng tổng ba cột trên, lệch thì mang nhãn "Lệch [n] đồng" (BR-M15-037) | tính khi nạp | BR-M15-037 |
| Tỷ trọng (%) | decimal một chữ số thập phân, chỉ hiển thị | không | "-" khi Tổng cộng của hàng Tổng bằng 0 | tính khi nạp | BR-M15-041 |
| Hàng Tổng | chỉ hiển thị | không | cộng mọi dòng cùng cấp; ba khoản của hàng Tổng bằng tổng các dòng | tính khi nạp | BR-M15-037, BR-M15-041 |
| Chi tiết: Mã giao dịch, Ngày, Giờ ghi, Mã đặt phòng, Phòng, Dịch vụ, Số lượng, Doanh thu thuần, Phí dịch vụ, Thuế, Tổng cộng, Trang, Loại giao dịch, Người ghi | chỉ hiển thị | không | `Id`; `DateSystem`; `CreatedDate`; `BookingReference`; `Room.Code` theo `RoomId` snapshot; `ServiceName` snapshot; `Quantity`; `TotalFirstTax`; `TotalService`; `TotalTax`; `Total`; `Page`; theo `ReferentType`; `CreatedUser` | tính khi nạp | BR-M15-038, BR-M15-042 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M15-001, BR-M15-002, BR-M15-003, BR-M15-004, BR-M15-005, BR-M15-006, BR-M15-007, BR-M15-008, BR-M15-009, BR-M15-010, BR-M15-011, BR-M15-012, BR-M15-013, BR-M15-014, BR-M15-015, BR-M15-016.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M15-035 | PHẢI | `Đến ngày` KHÔNG lớn hơn ngày hệ thống D. Mặc định `Từ ngày` là ngày đầu của tháng chứa D và `Đến ngày` là D. Ô Loại dịch vụ chọn nhiều, chỉ liệt kê loại dịch vụ `Nature` Revenue; không chọn loại nào được hiểu là mọi loại. Hộp Chia theo ngày bật thì mỗi dòng của bảng được chia tiếp theo từng ngày có doanh thu, sắp theo ngày tăng dần. | `M18_BaoCaoDashboard.md` báo cáo 4 (theo ngày hoặc kỳ); DC-01 |
| BR-M15-036 | PHẢI | Phạm vi giao dịch: các giao dịch trong VW-05 thoả cùng khách sạn, `Nature` Revenue (0) theo giá trị đã chép vào giao dịch lúc ghi (KHÔNG dùng `Nature` hiện tại của dịch vụ), và `DateSystem` nằm trong khoảng. Ngày của doanh thu là `DateSystem` (ngày kinh doanh), không phải `CreatedDate` và không phải ngày thu tiền; giao dịch ghi lúc 00:30 trước khi đóng ngày vẫn mang ngày D (GAP-24). Giao dịch `Nature` Payment (1) KHÔNG vào doanh thu. | XF-20 bước 2; DC-05; INV-04; `M10_KeToanTaiChinh.md` mục 1 điểm 1 (ghi nhận theo kỳ phát sinh) và mục 3 |
| BR-M15-037 | PHẢI | Tổng cộng là tổng `Total`, số chính của báo cáo (tiền cuối khách phải thanh toán, D83); ba khoản hiển thị thêm, mỗi khoản một cột: Doanh thu thuần là tổng `TotalFirstTax`; Phí dịch vụ là tổng `TotalService`; Thuế là tổng `TotalTax`. Mọi cột là tổng các cột đã lưu, KHÔNG tính lại bằng công thức DC-04 (BR-M15-009). Tổng cộng của từng dòng thường bằng tổng ba khoản; khác nhau (dữ liệu chuyển từ hệ thống cũ có thể lệch một đồng) thì báo cáo VẪN hiện số theo phép kiểm dữ liệu gốc của BR-M15-011 (b): dòng lệch mang nhãn "Lệch [n] đồng", dải cảnh báo trên bảng nêu tối đa 20 nhóm lệch (ngày, dịch vụ, `TaxRate`, người ghi) kèm số tiền lệch để kế toán mở hộp thoại chi tiết của nhóm đó tìm giao dịch, và hàng Tổng mang nhãn "Lệch [n] đồng" với n là tổng số lệch của các dòng. Từng cột của hàng Tổng PHẢI bằng tổng cột đó của các dòng; khác nhau thì báo lỗi theo BR-M15-011 (a), không hiện số. KHÔNG gộp ba khoản vào một cột. | XF-20 bước 2; DC-04; QĐ #7; QĐ #34; `M10_KeToanTaiChinh.md` mục 3 |
| BR-M15-038 | PHẢI | Cặp huỷ tự triệt tiêu: báo cáo KHÔNG lọc theo `Page`, KHÔNG loại giao dịch ở trang 100. Huỷ giao dịch chỉ làm được trong cùng ngày hệ thống (INV-12), nên giao dịch gốc và giao dịch đảo dấu mang cùng `DateSystem` và luôn cùng nằm trong hoặc cùng nằm ngoài một khoảng ngày; tổng cặp bằng 0 ở cả bốn cột tiền (INV-25). Hộp thoại chi tiết hiện cả hai dòng của cặp; cột Loại giao dịch dùng bảng nhãn chung theo `Page` và `ReferentType` ở mục 5 (BR-M15-131). | XF-20 bước 2; INV-12; INV-25; XF-08 bước 1 |
| BR-M15-039 | PHẢI | Giao dịch có số lượng âm (điều chỉnh một phần với `ReferentType` 2, trả hàng, điều chỉnh sau Check-out hoặc sau đóng ngày, đền bù của dịch vụ gán `COMPENSATION`) có ba khoản âm và làm giảm doanh thu của đúng loại dịch vụ của dịch vụ đó. Báo cáo hiển thị số âm, KHÔNG ẩn và KHÔNG gộp sang loại khác. Cột Số lượng là tổng `Quantity` có dấu của dòng. Giao dịch giảm giá toàn đơn (dịch vụ giảm giá, `Quantity` −1) cũng theo quy tắc này; ô Giảm giá toàn đơn (BR-M15-150) tách riêng khoản giảm khỏi dịch vụ thường theo cột snapshot `IsDiscountTrans` của VW-05, không dựa vào tên dịch vụ; công thức không đổi (D70). | DC-09; XF-08; XF-22; XF-16; D70 |
| BR-M15-040 | PHẢI | Loại dịch vụ của một giao dịch là `ServiceType` của dịch vụ có `Id` bằng `ServiceId` của giao dịch (đọc `Service.ServiceTypeId` và `ServiceType.Name` qua VW-07; `ServiceTypeId` không đổi sau khi tạo dịch vụ). Xem theo loại dịch vụ: mỗi loại một dòng; Xem theo dịch vụ: mỗi loại một dòng nhóm có các dòng dịch vụ con. Thứ tự dòng: Tổng cộng giảm dần, bằng nhau thì theo mã `Code` tăng dần. Dịch vụ và loại dịch vụ đã Ngừng sử dụng vẫn hiện đúng tên (BR-M15-015). Phân nhóm theo dịch vụ đã chép vào giao dịch (`ServiceId`), không theo cấu hình gán `HotelServiceBinding` hiện tại (XF-20 bước 2). | `M18_BaoCaoDashboard.md` báo cáo 4 (nhóm theo `ServiceType`); VW-07 |
| BR-M15-041 | PHẢI | Tỷ trọng (%) của một dòng bằng Tổng cộng của dòng chia Tổng cộng của hàng Tổng nhân 100, làm tròn nửa lên một chữ số thập phân; hàng Tổng hiển thị 100.0 khi Tổng cộng khác 0, ngược lại hiển thị "-". Tổng các tỷ trọng của dòng con có thể lệch 100.0 một chút do làm tròn; báo cáo KHÔNG chỉnh để khớp. | `M18_BaoCaoDashboard.md` báo cáo 4 |
| BR-M15-042 | PHẢI | Hộp thoại chi tiết của một dòng liệt kê mọi giao dịch cấu thành dòng đó, sắp theo `Id` tăng dần, phân trang, với các cột nêu ở bảng Trường. Tổng từng cột tiền của danh sách bằng đúng số của dòng đã bấm. Tên dịch vụ ở chi tiết là tên đã chép vào giao dịch lúc ghi (DC-05). Yêu cầu chi tiết chạy qua LF-M15-03 và máy chủ đối chiếu `HotelId` (BR-M15-003). | VW-05; DC-05; DC-02 |
| BR-M15-150 | PHẢI | Ô Giảm giá toàn đơn (`DiscountFilter`, mặc định Tất cả) lọc các dòng của dạng tổng gom của VW-05 theo cột `IsDiscountTrans` đã chép vào giao dịch lúc ghi (DC-05, D70): Chỉ khoản giảm giữ dòng `IsDiscountTrans` true; Trừ khoản giảm giữ dòng `IsDiscountTrans` false; Tất cả giữ cả hai. Ở Tất cả, Tổng cộng của hàng Tổng bằng tổng của hai lựa chọn còn lại. Ô này không đổi cách phân nhóm theo loại dịch vụ (BR-M15-040): khoản giảm vẫn nằm ở loại dịch vụ của dịch vụ giảm giá. Hộp thoại chi tiết (BR-M15-042) đọc dạng danh sách theo dịch vụ nên chỉ mở được khi ô ở Tất cả; hai lựa chọn còn lại khoá nút VIEW_DETAIL. | D70; DC-05; VW-05; BR-M15-039; BR-M15-040 |

#### Luồng
Áp dụng LF-M15-01, LF-M15-02, LF-M15-03. Các bước tính riêng của chức năng:

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Hệ thống | Đọc VW-05 dạng tổng gom theo (`DateSystem`, `ServiceId`, `BindingCode`, `Nature`, `IsDiscountTrans`, `TaxRate`, `CreatedUser`) cho khoảng của kỳ, đọc mọi trang rồi cộng dồn (BR-M15-007), giữ nhóm cùng khách sạn có `Nature` Revenue | Tổng theo (ngày, dịch vụ) của kỳ (BR-M15-036) |
| 2 | Hệ thống | Đọc VW-07 để tra loại dịch vụ và tên của từng `ServiceId`; lọc theo Loại dịch vụ đã chọn | Mỗi giao dịch có loại dịch vụ (BR-M15-040) |
| 3 | Hệ thống | Cộng `TotalFirstTax`, `TotalService`, `TotalTax`, `Total` và `Quantity` theo nhóm đã chọn (và theo ngày khi bật Chia theo ngày) | Bốn tổng cho mỗi dòng (BR-M15-037, BR-M15-038, BR-M15-039) |
| 4 | Hệ thống | Kiểm từng cột của hàng Tổng bằng tổng cột đó của các dòng; kiểm Tổng cộng bằng tổng ba khoản ở từng dòng; tính tỷ trọng | Hàng Tổng sai: báo lỗi, không hiện số; dòng lệch tổng ba khoản: hiện số kèm nhãn và dải cảnh báo (BR-M15-011, BR-M15-037, BR-M15-041) |

#### Hậu điều kiện
Không dữ liệu nào đổi. Người dùng thấy bảng doanh thu của đúng khách sạn đã chọn với ba khoản riêng, kèm "Số liệu lúc" và ngày hệ thống. Xuất và In sinh nhật ký thao tác của core (BR-M15-013).

#### Nghiệm thu
AC-M15-001, AC-M15-002, AC-M15-003, AC-M15-004, AC-M15-005, AC-M15-006, AC-M15-007, AC-M15-008, AC-M15-009, AC-M15-010, AC-M15-011, AC-M15-012, AC-M15-013, AC-M15-014, AC-M15-015, AC-M15-017, AC-M15-018, AC-M15-019, AC-M15-020, AC-M15-037, AC-M15-038, AC-M15-039, AC-M15-040, AC-M15-041, AC-M15-042, AC-M15-043, AC-M15-044, AC-M15-092, AC-M15-093, AC-M15-094, AC-M15-161, AC-M15-182, AC-M15-184, AC-M15-192, AC-M15-193, AC-M15-237.

#### Nguồn
`M18_BaoCaoDashboard.md` mục 1 báo cáo 4 (Revenue Report: tổng `Total` theo `ServiceType`, tách riêng thuế và phí dịch vụ khỏi doanh thu thuần) và mục 2 (dùng đúng công thức đã chốt, không suy diễn công thức riêng); `M10_KeToanTaiChinh.md` mục 1 và mục 3 (báo cáo doanh thu tối thiểu: theo khách sạn, theo ngày kinh doanh, theo nhóm dịch vụ `Nature` Revenue, tách thuế và phí); `M15_QA_KeHoachKiemThu.md` test 10; QĐ #7, #12, #34; XF-20 bước 2; DC-04, DC-05, INV-25. Bản cũ chưa có báo cáo này.

