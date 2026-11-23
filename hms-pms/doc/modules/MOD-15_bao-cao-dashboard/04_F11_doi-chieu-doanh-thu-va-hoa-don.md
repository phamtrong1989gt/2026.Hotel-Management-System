---
part_of: MOD-15
file: 04_F11_doi-chieu-doanh-thu-va-hoa-don.md
kind: function
function: M15-F11
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F11.md]
---
### M15-F11 Đối chiếu doanh thu và hoá đơn

#### Mục đích
Cho kế toán và GM đặt cạnh nhau doanh thu của sổ giao dịch và tổng hoá đơn điện tử đã phát hành trong một kỳ theo nhóm thuế suất, và liệt kê bill của đơn hoàn tất chưa có hoá đơn còn hiệu lực. Báo cáo chỉ đọc, giúp thấy chênh lệch trước khi kê khai thuế; việc lập, sửa hay thay thế hoá đơn thuộc MOD-09.

#### Tác nhân và tiền điều kiện
Kế toán, GM. Phạm vi `per_hotel`: người dùng chọn khách sạn trong bộ lọc và đổi được (D21). Tiền điều kiện: người dùng đã đăng nhập qua core; khách sạn thuộc tập được gán nếu core đã cấu hình (INV-05); khách sạn đã có ngày hệ thống (BR-M15-006).

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M15-F11-VIEW | Ô chọn Khách sạn; ô chọn Từ ngày và Đến ngày; nút Xem; bảng đối chiếu theo nhóm thuế suất; bảng Bill chưa có hoá đơn; phân trang | Chọn bộ lọc, chạy và xem báo cáo đối chiếu doanh thu và hoá đơn | Luôn hiện, chỉ đọc. Nút Xem khoá khi chưa chọn khách sạn, khi khách sạn chưa có ngày hệ thống hoặc khi đang chạy (bộ lọc sai thì báo lỗi dưới ô khi bấm Xem, BR-M15-006) |
| M15-F11-EXPORT | Nút Xuất | Xuất hai bảng ra tệp Excel, mỗi bảng một trang tính (LF-M15-02) | Khoá khi báo cáo chưa chạy hoặc đang lỗi |
| - | Nút Mở màn lập hoá đơn trên bảng Bill chưa có hoá đơn | Điều hướng sang màn bill chưa lập hoá đơn của MOD-09 với khách sạn đang chọn; không ghi gì; quyền xem do MOD-09 kiểm | Luôn hiện trên bảng Bill chưa có hoá đơn |
| - | Nút Đặt lại bộ lọc | Đưa các ô lọc về giá trị mặc định, giữ nguyên khách sạn đang chọn | Luôn hiện |

#### Trường dữ liệu

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `HotelId` (ô Khách sạn) | int | có | khách sạn thuộc tập xem được | khách sạn dùng gần nhất trong phiên | BR-M15-001, BR-M15-002, BR-M15-003 |
| `FromDate` (Từ ngày) | date | có | không lớn hơn `ToDate`; khoảng tối đa 366 ngày | ngày đầu của tháng chứa D | BR-M15-006, BR-M15-007, BR-M15-091 |
| `ToDate` (Đến ngày) | date | có | không lớn hơn D | D | BR-M15-006, BR-M15-091 |
| Nhóm thuế suất | chuỗi, chỉ hiển thị | không | năm dòng cố định: "0%", "5%", "8%", "10%", "Khác" (nhóm "Khác" chỉ còn dữ liệu cũ có mức thuế ngoài 0, 5, 8, 10) | tính khi nạp | BR-M15-094 |
| Sổ cái: Trước thuế, Thuế, Tổng cộng | số tiền VND, chỉ hiển thị | không | tổng `TotalFirstTax` cộng tổng `TotalService`; tổng `TotalTax`; tổng `Total` của giao dịch Revenue theo `TaxRate` đã chép | tính khi nạp | BR-M15-092 |
| Hoá đơn: Trước thuế, Thuế, Tổng cộng | số tiền VND, chỉ hiển thị | không | tổng `TotalAmountBeforeTax` và tổng `TotalTaxAmount` của `EInvoiceTaxSummary` theo `TaxRateType` của hoá đơn Issued hoặc Adjusted có `LegalInvoiceDate` trong kỳ; Tổng cộng là tổng hai số | tính khi nạp | BR-M15-093 |
| Chênh lệch: Trước thuế, Thuế, Tổng cộng | số tiền VND, chỉ hiển thị | không | số sổ cái trừ số hoá đơn, có dấu | tính khi nạp | BR-M15-095 |
| Hàng Tổng của bảng đối chiếu | chỉ hiển thị | không | cộng năm dòng nhóm ở từng cột | tính khi nạp | BR-M15-095 |
| Bill: Mã đặt phòng, Đối tác, Ngày hoàn tất đơn | chuỗi, chuỗi, date; chỉ hiển thị | không | `BookingReference`; `Partner.Name` của đơn; ngày lớn nhất của `StatusDateSystem` của các phòng-đơn của đơn | tính khi nạp | BR-M15-096, BR-M15-097, BR-M15-098 |
| Bill: Folio, Trang, Số giao dịch hiệu lực, Tổng Revenue | chuỗi, int, int, số tiền VND; chỉ hiển thị | không | Folio (mã phòng của Folio phòng-đơn hoặc "Sổ quỹ chung"); `Page`; số giao dịch hiệu lực và tổng Revenue của bill đọc từ VW-22 | tính khi nạp | BR-M15-096, BR-M15-098 |
| Hàng Tổng của bảng Bill | chỉ hiển thị | không | số bill và tổng Revenue của toàn bộ danh sách khớp bộ lọc | tính khi nạp | BR-M15-098 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M15-001, BR-M15-002, BR-M15-003, BR-M15-004, BR-M15-005, BR-M15-006, BR-M15-007, BR-M15-008, BR-M15-009, BR-M15-010, BR-M15-011, BR-M15-012, BR-M15-013, BR-M15-014, BR-M15-015, BR-M15-016.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M15-091 | PHẢI | Phạm vi: đúng một khách sạn và một kỳ (`Từ ngày` đến `Đến ngày`, tính cả hai đầu). `Đến ngày` KHÔNG lớn hơn D, lớn hơn thì báo "Đối chiếu chỉ tính tới ngày hệ thống." và không chạy; mặc định `Từ ngày` là ngày đầu của tháng chứa D và `Đến ngày` là D. Báo cáo đọc VW-05 (sổ giao dịch), VW-12 (hoá đơn), VW-22 (bill của đơn), VW-04 và VW-03 (đơn và phòng-đơn), VW-09 (đối tác) và VW-07 (mã phòng); KHÔNG ghi, KHÔNG gọi lệnh ghi và KHÔNG đọc người mua hay số giấy tờ của hoá đơn (VW-12 không công bố). | XF-20 bước 2; XF-14; VW-12; VW-22; S3-16; M3-09 |
| BR-M15-092 | PHẢI | Phía sổ cái: các giao dịch trong VW-05 cùng khách sạn có `Nature` Revenue (0) và `DateSystem` nằm trong kỳ, nhóm theo `TaxRate` đã chép vào giao dịch lúc ghi (DC-05), KHÔNG theo thuế suất hiện hành của dịch vụ. Ba cột: Trước thuế là tổng `TotalFirstTax` cộng tổng `TotalService`, Thuế là tổng `TotalTax`, Tổng cộng là tổng `Total` (trước thuế cộng thuế bằng `Total`, INV-23); mọi cột là tổng các cột đã lưu, KHÔNG tính lại bằng DC-04. Cặp huỷ tự triệt tiêu, không lọc theo `Page`. Sổ cái gồm giao dịch của mọi đơn, kể cả đơn chưa hoàn tất và khách không lấy hoá đơn. | XF-20 bước 2; DC-04; DC-05; INV-25; S3-16 |
| BR-M15-093 | PHẢI | Phía hoá đơn: hoá đơn trong VW-12 cùng khách sạn có `Status` Issued (2) hoặc Adjusted (4) và `LegalInvoiceDate` nằm trong kỳ; lấy `TotalAmountBeforeTax` và `TotalTaxAmount` của từng `TaxRateType` (mỗi hoá đơn một dòng cho mỗi `TaxRateType`), Tổng cộng là tổng hai số. Hoá đơn Draft, Signed, Cancelled và Replaced KHÔNG tính; hoá đơn điều chỉnh và hoá đơn thay thế đã phát hành (Issued) tính như hoá đơn thường, kể cả số âm của dòng điều chỉnh, nên hoá đơn gốc Adjusted cộng với hoá đơn điều chỉnh cho số đã điều chỉnh. `LegalInvoiceDate` là ngày đồng hồ UTC+7 lúc ký chứ không phải ngày hệ thống, nên giao dịch ghi cuối ngày D có thể có hoá đơn ký sang ngày kế tiếp; cách cắt kỳ này chờ kế toán thuế (KT-2) [CẦN XÁC NHẬN: OQ-M15-017]. | XF-14 bước 3; SM-02; GAP-25; VW-12; S3-16 |
| BR-M15-094 | PHẢI | Ghép nhóm thuế suất: bảng có năm dòng nhóm cố định "0%", "5%", "8%", "10%" và "Khác" cùng hàng Tổng. Phía sổ cái: `TaxRate` bằng 0, 5, 8 hoặc 10 (so sánh đến 3 chữ số thập phân) vào nhóm tương ứng; mọi mức khác vào "Khác". Phía hoá đơn: `TaxRateType` 0 (`Percent0`) vào "0%", 1 (`Percent5`) vào "5%", 2 (`Percent8`) vào "8%", 3 (`Percent10`) vào "10%"; 4 (`KCT_KhongChiuThue`) và 5 (`KKKNT_KhongKeKhai`) cũng vào "0%" (hợp đồng 0.4.46, VW-12). Mức thuế của dịch vụ doanh thu chỉ chọn 0, 5, 8, 10 (MOD-02), nên nhóm "Khác" chỉ còn giao dịch cũ có `TaxRate` ngoài bốn mức này và không có loại hoá đơn nào vào "Khác" trừ giá trị `TaxRateType` thêm sau (CR-02). VW-12 không công bố bảng ánh xạ mức thuế sang `TaxRateType` của MOD-09, nhưng vì ba loại 0% cùng nhóm nên khách sạn ánh xạ mức 0% sang loại nào trong ba loại cũng không làm chênh lệch [CẦN XÁC NHẬN: OQ-M15-017]. | XF-14 bước 1; VW-12; KT-2; S3-16 |
| BR-M15-095 | PHẢI | Chênh lệch của mỗi dòng nhóm và của hàng Tổng bằng số sổ cái trừ số hoá đơn ở ba cột Trước thuế, Thuế, Tổng cộng; hiển thị có dấu (dương là sổ cái nhiều hơn hoá đơn) và chênh lệch khác 0 tô nổi. Tổng cộng của từng dòng ở mỗi phía thường bằng Trước thuế cộng Thuế của dòng đó; một dòng lệch (dữ liệu chuyển từ hệ thống cũ) vẫn hiện số kèm nhãn "Lệch [n] đồng" và dải cảnh báo theo BR-M15-011 (b); hàng Tổng PHẢI bằng tổng năm dòng, khác nhau thì báo lỗi theo BR-M15-011 (a). Báo cáo KHÔNG kết luận nguyên nhân chênh lệch và KHÔNG tự lập hoá đơn: một phần nguyên nhân hiện ở bảng Bill chưa có hoá đơn, phần còn lại do khách không lấy hoá đơn, đơn chưa hoàn tất hoặc lệch kỳ giữa ngày giao dịch và ngày ký. | S3-16; M3-09; XF-20 bước 2 |
| BR-M15-096 | PHẢI | Bảng Bill chưa có hoá đơn liệt kê bill (DC-15) của đơn hoàn tất (DC-16) có Ngày hoàn tất đơn nằm trong kỳ, thoả cả ba điều kiện. (a) Đơn có `Status` Checkout (4), Cancel (2) hoặc NoShow (0) trong VW-04: đơn ở trạng thái cuối luôn thoả DC-16 (INV-17). (b) Bill có trong VW-22 (không có dòng cho trang 100) với tổng Revenue lớn hơn 0. (c) Bill KHÔNG có dòng `EInvoiceReservation` nào với `IsLocked` true trong VW-12 (chưa nằm trong hoá đơn còn hiệu lực, INV-13). Bill chỉ nằm trong hoá đơn nháp vẫn hiện. Thứ tự: Ngày hoàn tất đơn tăng dần, rồi Mã đặt phòng, Folio, Trang. Cách đọc (hợp đồng 0.4.40, D89): đọc VW-03 lọc khoảng `StatusDateSystem` của kỳ (hai đầu tính cả, tối đa 366 ngày) và `Status` thuộc nhóm Cuối theo trang để lấy mã đơn ứng viên; đọc VW-03 lọc danh sách tối đa 100 `ReservationId` mỗi lần để lấy mọi phòng-đơn của các đơn đó, tính Ngày hoàn tất (BR-M15-097) và giữ đơn có mọi phòng-đơn ở nhóm Cuối và Ngày hoàn tất trong kỳ; đọc VW-04 theo lô tối đa 100 mã đơn lấy `Status`, đối tác; đọc VW-22 theo lô tối đa 100 mã đơn (không lọc số dư vì bill của đơn hoàn tất bằng 0) lấy bill có tổng Revenue lớn hơn 0; đọc VW-12 lọc danh sách mã đơn của lô để biết bill nào có `IsLocked` true. | XF-14; DC-15; DC-16; INV-13; INV-17; S3-16; M3-09 |
| BR-M15-097 | PHẢI | Ngày hoàn tất của đơn là giá trị lớn nhất của `StatusDateSystem` (ngày hệ thống lúc đổi trạng thái gần nhất, VW-03) của các phòng-đơn của đơn; đây là định nghĩa ngày hoàn tất đơn của DC-16 (OQ-M15-016 đã đóng). Đơn hoàn tác Check-out, Huỷ hoặc NoShow cùng ngày hệ thống làm phòng-đơn rời nhóm Cuối thì không còn thoả điều kiện (a) của BR-M15-096 và rời bảng. | DC-16; XF-27; XF-28; VW-03; M3-09 |
| BR-M15-098 | PHẢI | Cột của bảng Bill chưa có hoá đơn: Mã đặt phòng (`BookingReference`), Đối tác (`Partner.Name`), Ngày hoàn tất đơn, Folio (mã phòng của Folio phòng-đơn hoặc "Sổ quỹ chung"), Trang, Số giao dịch hiệu lực, Tổng Revenue của bill. Bảng phân trang, lọc và đếm ở máy chủ (DC-14); hàng Tổng hiện số bill và tổng Revenue của toàn bộ danh sách khớp bộ lọc. Báo cáo KHÔNG hiện thông tin khách nhập tay của bill và KHÔNG hiện người mua (BR-M15-012). Nút Mở màn lập hoá đơn chỉ điều hướng sang MOD-09, mã đơn gửi kèm `HotelId` (BR-M15-003); MOD-15 không lập hoá đơn. | DC-14; D37; XF-14; M3-09 |
| BR-M15-099 | PHẢI | Xuất của báo cáo đối chiếu tạo tệp Excel hai trang tính: "Đối chiếu" (bảng nhóm thuế suất) và "Bill chưa có hoá đơn" (mọi dòng khớp bộ lọc, tới trần của BR-M15-014); tiêu đề tệp, "Số liệu lúc" và nhật ký thao tác theo BR-M15-013 và BR-M15-014. Báo cáo KHÔNG có nút In. | BR-M15-013; BR-M15-014; LF-M15-02 |
| BR-M15-154 | PHẢI | Thứ tự triển khai theo D87 (hoá đơn điện tử đợt 1 chỉ có khung dữ liệu và thêm, sửa, xoá nháp; ký và phát hành để đợt nâng cấp, MOD-09): M15-F11 làm hai đợt. Đợt 1 (chưa có hoá đơn Issued hoặc Adjusted): bảng Bill chưa có hoá đơn đọc VW-22 và VW-12 (`IsLocked`) hiện đầy đủ; bảng đối chiếu hiện phía sổ cái, còn phía hoá đơn và ba cột Chênh lệch hiện "-" kèm chú thích "Hoá đơn chưa phát hành được ở bản này" thay vì hiện 0, để chênh lệch không bằng cả sổ cái. Đợt nâng cấp (MOD-09 có ký và phát hành): thêm phía hoá đơn, ba cột Chênh lệch cùng điều kiện nghiệm thu của phía hoá đơn (AC-M15-108, AC-M15-109, AC-M15-110). Việc chuyển đợt do MOD-09 báo bằng việc VW-12 có hoá đơn Issued hoặc Adjusted của khách sạn; MOD-15 không có cấu hình riêng cho việc này. | D87; D35; VW-12; VW-22; BR-M15-093; BR-M15-096 |

#### Luồng
Áp dụng LF-M15-01, LF-M15-02. Các bước tính riêng của chức năng:

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Hệ thống | Đọc VW-05 dạng tổng gom theo (`DateSystem`, `ServiceId`, `BindingCode`, `Nature`, `IsDiscountTrans`, `TaxRate`, `CreatedUser`) cho khoảng của kỳ (đọc mọi trang rồi cộng dồn, BR-M15-007), giữ nhóm Revenue, nhóm theo `TaxRate` đã chép vào giao dịch | Phía sổ cái (BR-M15-092) |
| 2 | Hệ thống | Đọc VW-12 lọc khoảng `LegalInvoiceDate` của kỳ và `Status` Issued, Adjusted (hợp đồng 0.4.40) lấy tổng theo `TaxRateType`; đợt 1 chưa có hoá đơn Issued hoặc Adjusted thì phía hoá đơn và ba cột Chênh lệch hiện "-" kèm "Hoá đơn chưa phát hành được ở bản này" | Phía hoá đơn (BR-M15-093, BR-M15-154) |
| 3 | Hệ thống | Ghép năm nhóm thuế suất, tính chênh lệch và hàng Tổng, kiểm Tổng cộng của từng dòng và hàng Tổng bằng tổng năm dòng | Bảng đối chiếu; một dòng lệch: vẫn hiện số kèm nhãn "Lệch [n] đồng" và dải cảnh báo theo BR-M15-011 (b); hàng Tổng lệch: lỗi theo BR-M15-011 (a) (BR-M15-094, BR-M15-095) |
| 4 | Hệ thống | Đọc VW-03 lấy `StatusDateSystem` và VW-04 lấy trạng thái đơn để xác định đơn hoàn tất trong kỳ; đọc VW-22 lấy bill của các đơn đó; đọc VW-12 loại bill đã nằm trong hoá đơn còn hiệu lực; đọc VW-07 lấy mã phòng của Folio; đọc VW-09 lấy đối tác (cách đọc theo lô nêu ở BR-M15-096) | Bảng Bill chưa có hoá đơn (BR-M15-096, BR-M15-097, BR-M15-098) |
| 5 | Hệ thống | Phân trang, sắp thứ tự và tính hàng Tổng của bảng Bill | Hai bảng hiển thị (BR-M15-098) |

#### Hậu điều kiện
Không dữ liệu nào đổi; không hoá đơn, bill hay giao dịch nào được tạo, sửa hay khoá. Người dùng thấy bảng đối chiếu và bảng Bill chưa có hoá đơn của đúng khách sạn đã chọn, kèm "Số liệu lúc" và ngày hệ thống. Xuất sinh nhật ký thao tác của core (BR-M15-013).

#### Nghiệm thu
AC-M15-001, AC-M15-002, AC-M15-003, AC-M15-004, AC-M15-005, AC-M15-006, AC-M15-007, AC-M15-008, AC-M15-009, AC-M15-010, AC-M15-011, AC-M15-012, AC-M15-013, AC-M15-014, AC-M15-015, AC-M15-016, AC-M15-017, AC-M15-018, AC-M15-019, AC-M15-020, AC-M15-092, AC-M15-093, AC-M15-094, AC-M15-106, AC-M15-107, AC-M15-108, AC-M15-109, AC-M15-110, AC-M15-111, AC-M15-112, AC-M15-113, AC-M15-201.

#### Nguồn
Phiếu 0.4.0 dòng S3-16 và M3-09 (báo cáo đối chiếu doanh thu và hoá đơn, danh sách bill của đơn hoàn tất chưa có hoá đơn); hợp đồng luồng 0.4.0: XF-14, XF-20, VW-05, VW-12, VW-22, DC-15, DC-16, INV-13, INV-17, INV-23, SM-02, GAP-25, GAP-40; D35. Bản cũ chưa có báo cáo này.

