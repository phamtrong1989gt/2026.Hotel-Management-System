---
id: F-15-11
name: Đối chiếu doanh thu và hoá đơn
module: Reporting
module_no: 15
actor: QUAN_LY — Quản lý khách sạn
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §2.13 §4, doc/modules/MOD-15_bao-cao-dashboard/04_F11_doi-chieu-doanh-thu-va-hoa-don.md, doc/modules/MOD-15_bao-cao-dashboard/01_quy-tac-chung.md, doc/modules/MOD-15_bao-cao-dashboard/05_du-lieu.md, doc/modules/MOD-15_bao-cao-dashboard/07_nghiem-thu_F11.md, doc/modules/MOD-15_bao-cao-dashboard/07_nghiem-thu.md, doc/modules/MOD-15_bao-cao-dashboard/08_diem-mo.md, A-09, A-10, A-54, A-59, A-67, A-74, Q-62, Q-70, OQ-M15-017, OQ-M15-021, OQ-M15-053, OQ-M15-056, BR-M15-001, BR-M15-002, BR-M15-003, BR-M15-004, BR-M15-005, BR-M15-006, BR-M15-007, BR-M15-008, BR-M15-009, BR-M15-010, BR-M15-011, BR-M15-012, BR-M15-013, BR-M15-014, BR-M15-015, BR-M15-016, BR-M15-091, BR-M15-092, BR-M15-093, BR-M15-094, BR-M15-095, BR-M15-096, BR-M15-097, BR-M15-098, BR-M15-099, BR-M15-154, XF-14, XF-20, VW-01, VW-03, VW-04, VW-05, VW-07, VW-09, VW-12, VW-22, DC-05, DC-15, DC-16, INV-13, INV-17, INV-23, D87]
tables:
  - sql-table/TimeSystem.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
  - sql-table/Room.sql | chi-doc
  - sql-table/Reservation.sql | chi-doc
  - sql-table/ReservationRoom.sql | chi-doc
  - sql-table/Partner.sql | chi-doc
  - sql-table/Transaction.sql | chi-doc
  - sql-table/EInvoice.sql | chi-doc
  - sql-table/EInvoiceReservation.sql | chi-doc
  - sql-table/EInvoiceTaxSummary.sql | chi-doc
enums: [EServiceNature, EReservationRoomStatus, EInvoiceStatus, ETaxRateType]
open: []
---

# F-15-11 — Đối chiếu doanh thu và hoá đơn

## Mục tiêu
Cho Kế toán và Quản lý đặt cạnh nhau, trong một kỳ của MỘT khách sạn, doanh thu của sổ giao dịch và tổng hoá đơn điện tử đã phát hành theo năm nhóm thuế suất (0%, 5%, 8%, 10%, Khác), kèm chênh lệch; và liệt kê bill của đơn hoàn tất chưa nằm trong hoá đơn còn hiệu lực. **Chỉ đọc**: giúp thấy chênh lệch trước khi kê khai thuế, không lập, sửa hay thay thế hoá đơn (việc đó thuộc MOD-09).

Chức năng nằm ở §4 của tệp luồng (`16_NEW_BusinessFlow.md`, luồng 13 "Xem dữ liệu", mục 2.13), KHÔNG thuộc key nào: ô tác nhân ghi `QUAN_LY` là người xem chính theo đề xuất (A-54); SRS còn gán Kế toán, nên Kế toán dùng được theo luồng phẳng (D12).

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO; khách sạn chọn ở bộ lọc thuộc tập được gán nếu core đã cấu hình phân quyền (INV-05); giai đoạn 1 luồng phẳng, mọi người dùng vào được mọi khách sạn (A-10, D12).
- Khách sạn đã có ngày hệ thống D (`TimeSystem`); chưa có thì không chạy được (R-15-11-5).
- Các bảng nguồn đều đã có tệp: `TimeSystem`, `Hotel`, `Room`, `Reservation`, `ReservationRoom`, `Partner`, `Transaction` và ba bảng hoá đơn `EInvoice`, `EInvoiceReservation`, `EInvoiceTaxSummary` của MOD-09. MOD-15 không có bảng riêng và không lưu số liệu báo cáo (BR-M15-004, A-74).

## Luồng chính
**Xem báo cáo** (M15-F11-VIEW; luồng chung LF-M15-01)
1. Người dùng mở chức năng: hệ thống hiện bộ lọc với khách sạn mặc định (R-15-11-3), `Từ ngày` là ngày đầu của tháng chứa D, `Đến ngày` là D; mở màn KHÔNG tự chạy báo cáo (UI-15-11-3), chưa chọn khách sạn thì càng chưa chạy.
2. Người dùng chọn khách sạn: hệ thống đọc ngày hệ thống D qua VW-01; chưa có ngày hệ thống thì hiện "Khách sạn chưa có ngày hệ thống" và khoá nút Xem.
3. Người dùng chỉnh kỳ rồi bấm Xem: giao diện kiểm bộ lọc theo thứ tự của R-15-11-7; sai thì báo ngay dưới ô và không gửi.
4. Máy chủ đối chiếu `HotelId` của yêu cầu và của mọi mã bản ghi mang trong yêu cầu (R-15-11-4), kiểm lại mọi tham số, rồi lấy mốc đọc `ReadMark` ở lần đọc VW-05 đầu tiên (R-15-11-25).
5. Phía sổ cái: đọc VW-05 dạng tổng gom theo (`DateSystem`, `ServiceId`, `BindingCode`, `Nature`, `IsDiscountTrans`, `TaxRate`, `CreatedUser`) của kỳ, đọc mọi trang rồi cộng dồn, giữ nhóm Revenue, gộp theo `TaxRate` đã chép vào giao dịch thành năm nhóm thuế suất.
6. Phía hoá đơn: đọc VW-12 lọc `Status` Issued hoặc Adjusted và `LegalInvoiceDate` trong kỳ, lấy tổng theo `TaxRateType` (khách sạn của phần tổng lấy qua `EInvoice.HotelId`, R-15-11-11), gộp thành năm nhóm. Khách sạn chưa có hoá đơn Issued hoặc Adjusted nào (đợt 1): phía hoá đơn và ba cột Chênh lệch hiện "-" (R-15-11-18).
7. Hệ thống tính chênh lệch và hàng Tổng, kiểm hàng Tổng bằng tổng năm dòng và Tổng cộng của từng dòng bằng Trước thuế cộng Thuế (R-15-11-16); hiện bảng đối chiếu.
8. Bảng Bill chưa có hoá đơn: hệ thống lấy mã đơn ứng viên (VW-03 theo khoảng `StatusDateSystem` và nhóm trạng thái Cuối), đọc phòng-đơn, đơn, bill và hoá đơn theo lô tối đa 100 mã đơn (R-15-11-22), giữ bill thoả ba điều kiện (R-15-11-19), sắp thứ tự, phân trang và tính hàng Tổng.
9. Hệ thống hiện "Số liệu lúc" (giờ UTC+7 của lần đọc VW-05 đầu tiên) và ngày hệ thống D. Kỳ không có dữ liệu: bảng rỗng kèm "Không có dữ liệu trong khoảng đã chọn", hàng Tổng bằng 0. Một truy vấn lỗi hoặc quá 60 giây: "Lỗi tính báo cáo, vui lòng thử lại." và không hiện số nào (R-15-11-28).

**Xuất** (M15-F11-EXPORT; LF-M15-02)
1. Người dùng bấm Xuất khi báo cáo đang hiện số liệu: hệ thống chạy lại truy vấn với đúng bộ lọc của lần Xem gần nhất, lấy mọi dòng của hai bảng, kiểm trần 50,000 dòng.
2. Hệ thống ghi nhật ký thao tác của lõi TRƯỚC khi tạo tệp (R-15-11-31); không ghi được thì dừng.
3. Hệ thống tạo tệp `.xlsx` hai trang tính "Đối chiếu" và "Bill chưa có hoá đơn" kèm tiêu đề khách sạn, tên báo cáo, bộ lọc, "Số liệu lúc" và người thực hiện, trả về trong cùng yêu cầu (không lưu tệp).

**Mở màn lập hoá đơn** (không có mã hành động riêng)
1. Người dùng bấm nút trên bảng Bill chưa có hoá đơn: hệ thống điều hướng sang màn bill chưa lập hoá đơn của MOD-09 với khách sạn đang chọn; không ghi gì, quyền xem do MOD-09 kiểm (R-15-11-23).

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-15-11-1 | Báo cáo CHỈ ĐỌC: không ghi cột nào của bảng nghiệp vụ, không gọi lệnh ghi nào (CMD-01…09), không nhận sự kiện, không đăng ký kiểm tra vào cổng chặn; một lần Xem hoặc Xuất không tạo, sửa hay xoá bản ghi nào (không hoá đơn, bill hay giao dịch nào được tạo, sửa hoặc khoá). MOD-15 không có bảng riêng và không lưu số liệu báo cáo; bảng đệm dựng lại được (EP-06) chỉ thêm khi một báo cáo đo vượt 10 giây ba lần liên tiếp, chưa đo thì không thêm. | BR-M15-004, BR-M15-091, A-74, XF-20 |
| R-15-11-2 | Mỗi lần xem tính đúng MỘT khách sạn chọn ở ô Khách sạn (bắt buộc; không có "Tất cả khách sạn"; không cộng gộp hai khách sạn). Đổi khách sạn thì ô lọc theo danh mục về trống và hai ô ngày về mặc định theo ngày hệ thống D của khách sạn mới. | BR-M15-001, A-10, D21 |
| R-15-11-3 | Danh sách ô Khách sạn đọc qua VW-07, gồm cả khách sạn Ngừng sử dụng kèm nhãn "Ngừng sử dụng"; khi core đã cấu hình phân quyền chỉ gồm khách sạn thuộc tập đã gán, giai đoạn 1 luồng phẳng gồm mọi khách sạn. Mặc định: tập chỉ có một khách sạn thì tự chọn; không thì khách sạn chọn gần nhất ở một báo cáo bất kỳ trong phiên nếu còn thuộc tập; chưa có thì để trống và chưa chạy. | BR-M15-001, BR-M15-002, A-09, D12, INV-05 |
| R-15-11-4 | Máy chủ chặn truy cập chéo khách sạn ở mọi yêu cầu, kể cả gọi thẳng API: `HotelId` không thuộc tập đã gán thì từ chối "Bạn không có quyền xem dữ liệu của khách sạn này." và không trả dữ liệu; một mã bản ghi mang trong yêu cầu (mã đơn, mã bill, mã hoá đơn) không thuộc `HotelId` của yêu cầu thì trả "Không tìm thấy dữ liệu." cho cả yêu cầu, không bỏ riêng mã sai để chạy phần còn lại. Ẩn nút ở giao diện không thay được việc chặn này. | BR-M15-003, A-10, INV-05, INV-16, DC-02 |
| R-15-11-5 | Ngày hệ thống D của khách sạn đọc từ `TimeSystem` qua VW-01; mọi mặc định ngày và phép so ngày dùng D, không dùng ngày đồng hồ. Khách sạn chưa có ngày hệ thống thì hiện "Khách sạn chưa có ngày hệ thống" và khoá nút Xem. | BR-M15-006, DC-01, VW-01 |
| R-15-11-6 | Phạm vi: đúng một khách sạn và một kỳ `Từ ngày` đến `Đến ngày`, tính cả hai đầu; mặc định `Từ ngày` là ngày đầu của tháng chứa D và `Đến ngày` là D. `Đến ngày` lớn hơn D thì báo "Đối chiếu chỉ tính tới ngày hệ thống." và không chạy. | BR-M15-091, AC-M15-106 |
| R-15-11-7 | Giao diện kiểm theo thứ tự và báo lỗi đầu tiên gặp, ngay dưới ô, không gửi: (1) ngày trống "Hãy chọn Từ ngày và Đến ngày", sai định dạng "Ngày không hợp lệ"; (2) `Từ ngày` lớn hơn `Đến ngày` "Từ ngày phải nhỏ hơn hoặc bằng Đến ngày"; (3) `Đến ngày` lớn hơn D "Đối chiếu chỉ tính tới ngày hệ thống."; (4) quá 366 ngày "Khoảng ngày tối đa là 366 ngày". Máy chủ kiểm lại cùng điều kiện và cùng thông điệp; tham số ngoài miền (cỡ trang ngoài 20, 50, 100…) bị từ chối "Tham số không hợp lệ" và không trả dữ liệu. | BR-M15-006, BR-M15-007, BR-M15-091, AC-M15-106, AC-M15-184 |
| R-15-11-8 | Dữ liệu của module khác chỉ đọc qua khung nhìn công bố: VW-05 (sổ giao dịch), VW-12 (hoá đơn), VW-22 (bill của đơn), VW-04 và VW-03 (đơn và phòng-đơn), VW-09 (đối tác), VW-07 (mã phòng, khách sạn), VW-01 (ngày hệ thống); không đọc bảng nội bộ hay cột ngoài danh sách công bố. KHÔNG đọc người mua hay số giấy tờ của hoá đơn (VW-12 không công bố nhóm cột `Buyer*`). | BR-M15-005, BR-M15-091, VW-12 |
| R-15-11-9 | Phía sổ cái: giao dịch trong VW-05 cùng khách sạn có `Nature` Revenue (0) và `DateSystem` trong kỳ, nhóm theo `TaxRate` đã chép vào giao dịch lúc ghi (DC-05), KHÔNG theo thuế suất hiện hành của dịch vụ (đổi thuế suất dịch vụ sau khi ghi không làm giao dịch cũ đổi nhóm). Sổ cái gồm giao dịch của mọi đơn, kể cả đơn chưa hoàn tất và khách không lấy hoá đơn; cặp huỷ và đảo dấu tự triệt tiêu, không lọc theo `Page`. | BR-M15-092, DC-05, INV-25, AC-M15-107 |
| R-15-11-10 | Ba cột phía sổ cái: Trước thuế là tổng `TotalFirstTax` cộng tổng `TotalService`; Thuế là tổng `TotalTax`; Tổng cộng là tổng `Total` (trước thuế cộng thuế bằng `Total`, INV-23). Mọi cột là tổng các cột đã lưu, KHÔNG tính lại bằng DC-04 và KHÔNG dùng thuế suất để tính tiền (`TaxRate` chỉ là khoá nhóm). | BR-M15-092, BR-M15-009, INV-23, DC-04 |
| R-15-11-11 | Phía hoá đơn: hoá đơn trong VW-12 cùng khách sạn có `Status` Issued (2) hoặc Adjusted (4) và `LegalInvoiceDate` trong kỳ; lấy `TotalAmountBeforeTax` và `TotalTaxAmount` của từng `TaxRateType` (mỗi hoá đơn một dòng cho mỗi loại thuế suất), Tổng cộng là tổng hai số. Hoá đơn Draft, Signed, Cancelled, Replaced KHÔNG tính; hoá đơn điều chỉnh và thay thế đã Issued tính như hoá đơn thường, kể cả số âm của dòng điều chỉnh. Khách sạn của phần tổng theo `TaxRateType` lấy qua `EInvoice.HotelId` của hoá đơn: lấy tập hoá đơn của khách sạn ở VW-12 rồi lấy phần tổng của các hoá đơn đó theo `EInvoiceId`; VW-12 phần tổng theo `TaxRateType` chỉ công bố `EInvoiceId`, `TaxRateType`, `TotalAmountBeforeTax`, `TotalTaxAmount` nên MOD-15 KHÔNG đọc `EInvoiceTaxSummary.HotelId`. | BR-M15-093, SM-02, XF-14, AC-M15-108, VW-12, [AI đề xuất] Q-73 (soát chéo) |
| R-15-11-12 | `LegalInvoiceDate` là ngày đồng hồ UTC+7 lúc ký (phần ngày của `SignedAt`), không phải ngày hệ thống, nên giao dịch ghi cuối ngày D có thể có hoá đơn ký sang ngày kế tiếp; cách cắt kỳ này chờ kế toán thuế (KT-2) xác nhận. | BR-M15-093, GAP-25, OQ-M15-017 (mở) |
| R-15-11-13 | Bảng đối chiếu có đúng năm dòng nhóm cố định "0%", "5%", "8%", "10%", "Khác" cùng hàng Tổng. Sổ cái: `TaxRate` bằng 0, 5, 8 hoặc 10 (so đến 3 chữ số thập phân) vào nhóm tương ứng, mọi mức khác vào "Khác". Hoá đơn: `TaxRateType` 0 vào "0%", 1 vào "5%", 2 vào "8%", 3 vào "10%"; 4 (`KCT_KhongChiuThue`) và 5 (`KKKNT_KhongKeKhai`) cũng vào "0%". Nhóm "Khác" chỉ còn giao dịch cũ có mức thuế ngoài bốn mức; không loại hoá đơn nào vào "Khác" trừ giá trị `TaxRateType` thêm sau (CR-02). | BR-M15-094, AC-M15-109, CR-02 |
| R-15-11-14 | MOD-15 ghép nhóm thuế suất theo TÊN giá trị `ETaxRateType` và KHÔNG đọc ánh xạ mức thuế của MOD-09; vì ba loại 0% cùng một nhóm nên khách sạn ánh xạ mức 0% sang loại nào trong ba loại cũng không làm chênh lệch. Cách ghép chờ kế toán thuế xác nhận. | BR-M15-094, OQ-M15-017 (mở), VW-12 |
| R-15-11-15 | Chênh lệch của mỗi dòng nhóm và của hàng Tổng bằng số sổ cái trừ số hoá đơn ở ba cột Trước thuế, Thuế, Tổng cộng; hiển thị có dấu (dương là sổ cái nhiều hơn hoá đơn); chênh lệch khác 0 được tô nổi. Hàng Tổng cộng năm dòng nhóm ở từng cột. | BR-M15-095, AC-M15-110 |
| R-15-11-16 | Hai phép kiểm của bảng đối chiếu: (a) phép kiểm cộng — hàng Tổng PHẢI bằng tổng năm dòng; sai thì báo "Lỗi tính báo cáo, vui lòng thử lại." và không hiện số; (b) phép kiểm dữ liệu gốc — Tổng cộng của một dòng khác Trước thuế cộng Thuế (dữ liệu chuyển từ hệ thống cũ lệch một đồng) KHÔNG chặn: vẫn hiện số kèm nhãn "Lệch [n] đồng" ở dòng lệch và hàng Tổng, đặt trên bảng một dải cảnh báo nêu tối đa 20 dòng lệch kèm số tiền lệch và tổng số dòng lệch; dải cảnh báo có trong tệp Xuất; cả hai loại ghi nhật ký máy chủ tên phép kiểm, `HotelId`, bộ lọc và tối đa 20 mã nhóm gây lệch. | BR-M15-095, BR-M15-011, OQ-M15-053 (mở), AC-M15-110 |
| R-15-11-17 | Báo cáo KHÔNG kết luận nguyên nhân chênh lệch và KHÔNG tự lập hoá đơn: một phần nguyên nhân hiện ở bảng Bill chưa có hoá đơn, phần còn lại do khách không lấy hoá đơn, đơn chưa hoàn tất hoặc lệch kỳ giữa ngày giao dịch và ngày ký. | BR-M15-095, S3-16, M3-09 |
| R-15-11-18 | Thứ tự triển khai theo D87, làm hai đợt. Đợt 1 (khách sạn chưa có hoá đơn Issued hoặc Adjusted nào trong VW-12): phía hoá đơn và ba cột Chênh lệch hiện "-" kèm chú thích "Hoá đơn chưa phát hành được ở bản này", KHÔNG hiện 0 (để chênh lệch không bằng cả sổ cái); bảng Bill chưa có hoá đơn vẫn đầy đủ. Đợt nâng cấp (MOD-09 có ký và phát hành): hiện thêm phía hoá đơn và Chênh lệch. Việc chuyển đợt suy ra từ việc VW-12 có hoá đơn Issued hoặc Adjusted của khách sạn; không có cấu hình riêng. | BR-M15-154, D87, AC-M15-201 |
| R-15-11-19 | Bảng Bill chưa có hoá đơn liệt kê bill (DC-15) của đơn hoàn tất (DC-16) có Ngày hoàn tất đơn trong kỳ, thoả cả ba điều kiện: (a) đơn có `Status` Checkout (4), Cancel (2) hoặc NoShow (0) trong VW-04; (b) bill có trong VW-22 (không có dòng cho `Page` 100) với tổng Revenue lớn hơn 0; (c) bill KHÔNG có dòng `EInvoiceReservation` nào với `IsLocked` true (chưa nằm trong hoá đơn còn hiệu lực, INV-13). Bill chỉ nằm trong hoá đơn nháp vẫn hiện. | BR-M15-096, DC-15, DC-16, INV-13, INV-17, AC-M15-111 |
| R-15-11-20 | Ngày hoàn tất của đơn là giá trị lớn nhất của `StatusDateSystem` của các phòng-đơn của đơn (VW-03; ngày hệ thống lúc đổi trạng thái gần nhất, DC-16); đơn chỉ vào bảng khi MỌI phòng-đơn ở nhóm trạng thái Cuối. Đơn hoàn tác Check-out, Huỷ hoặc NoShow cùng ngày hệ thống làm phòng-đơn rời nhóm Cuối thì không còn thoả (a) của R-15-11-19 và rời bảng. | BR-M15-097, DC-16, XF-27, XF-28, AC-M15-112 |
| R-15-11-21 | Cột bảng Bill chưa có hoá đơn: Mã đặt phòng (`BookingReference`), Đối tác (`Partner.Name`), Ngày hoàn tất đơn, Folio (mã phòng `Room.Code` của Folio phòng-đơn, hoặc "Sổ quỹ chung"), Trang, Số giao dịch hiệu lực, Tổng Revenue của bill. Thứ tự: Ngày hoàn tất đơn tăng dần, rồi Mã đặt phòng, Folio, Trang. Bảng phân trang, lọc và đếm ở máy chủ; hàng Tổng hiện số bill và tổng Revenue của TOÀN BỘ danh sách khớp bộ lọc, không chỉ trang đang xem. | BR-M15-098, BR-M15-007, DC-14 |
| R-15-11-22 | Cách đọc bảng Bill: VW-03 lọc khoảng `StatusDateSystem` của kỳ (tối đa 366 ngày) và `Status` nhóm Cuối theo trang để lấy mã đơn ứng viên; VW-03 lọc danh sách tối đa 100 `ReservationId` mỗi lần lấy mọi phòng-đơn của các đơn đó; VW-04 theo lô tối đa 100 mã đơn lấy `Status` và đối tác; VW-22 theo lô tối đa 100 mã đơn (không lọc số dư vì bill đơn hoàn tất bằng 0); VW-12 lọc danh sách mã đơn của lô để biết bill nào có `IsLocked` true. Không đọc từng đơn riêng lẻ; không bao giờ gửi danh sách mã đơn rỗng (lô trống thì bỏ qua lần gọi) hay quá 100 mã. | BR-M15-096, BR-M15-007, BR-M15-011, AC-M15-201 |
| R-15-11-23 | Nút "Mở màn lập hoá đơn" chỉ điều hướng sang màn bill chưa lập hoá đơn của MOD-09 với khách sạn đang chọn (mã đơn gửi kèm `HotelId`); không ghi gì, quyền xem do MOD-09 kiểm. MOD-15 không lập, sửa, thay thế hoá đơn và không xử lý bill chưa có hoá đơn. Bảng KHÔNG hiện thông tin khách nhập tay của bill (`FolioPageInfo`) và KHÔNG hiện người mua. | BR-M15-098, BR-M15-091, BR-M15-012, D37 |
| R-15-11-24 | Phía sổ cái đọc VW-05 dạng tổng gom của kỳ tới 366 ngày bằng MỘT truy vấn logic: máy chủ đọc lần lượt mọi trang theo thứ tự cố định, cộng dồn vào bộ đếm rồi bỏ trang (không bỏ sót, không đếm trùng giữa hai trang), KHÔNG tải từng giao dịch về, và chỉ hiện số khi đã đọc xong mọi trang. | BR-M15-007, BR-M15-010 |
| R-15-11-25 | Đọc nhất quán: kỳ tách theo D thành các ngày đã qua (từ `Từ ngày` tới D trừ 1) và phần ngày D (chỉ khi kỳ chứa D). Phần ngày đã qua: lần đọc VW-05 đầu tiên không truyền `ReadMark` và nhận mốc về, mọi lần đọc VW-05 còn lại của lần Xem (và của mỗi lần chạy lại của Xuất) truyền lại đúng mốc đó. Phần ngày D đọc LẶP không truyền mốc, so hai lượt liền nhau (số dòng giao dịch và từng tổng tiền), nhận lượt sau khi giống nhau, tối đa 5 lượt rồi báo như một truy vấn lỗi. "Số liệu lúc" ghi mốc của lần đọc VW-05 đầu tiên và ngày hệ thống D. | BR-M15-010, OQ-M15-056 (mở), AC-M15-014 |
| R-15-11-26 | Bảng đối chiếu có số dòng cố định nhỏ (năm dòng nhóm và hàng Tổng) nên không phân trang; bảng Bill chưa có hoá đơn phân trang ở máy chủ theo ba mức 20, 50, 100 (mặc định 50, tối đa 100) và hiện tổng số dòng khớp bộ lọc. | BR-M15-007, DC-14, AC-M15-111 |
| R-15-11-27 | Số tiền là VND số nguyên đồng, hiện dấu phân cách hàng nghìn (phẩy), không phần thập phân; số âm hiện dấu trừ; báo cáo cộng các cột tiền đã lưu và KHÔNG làm tròn lại. Số tiền chính là tổng `Total` (tiền cuối khách phải thanh toán, đã gồm thuế và phí, D83); Trước thuế và Thuế là hai cột của riêng báo cáo này. | BR-M15-008, BR-M15-009, DC-11, D83 |
| R-15-11-28 | Một truy vấn lỗi hoặc quá 60 giây cho một lần Xem hoặc Xuất thì hiện "Lỗi tính báo cáo, vui lòng thử lại." và KHÔNG hiện số nào của lần chạy đó, kể cả tổng một phần; Xuất khoá. Thông điệp riêng của khung nhìn ("Mốc đọc không hợp lệ", "Danh sách đơn không được rỗng", "Danh sách đơn tối đa 100 mã") không chuyển cho người dùng mà báo như một truy vấn lỗi. | BR-M15-011, BR-M15-010 |
| R-15-11-29 | Tên đối tác và tên phòng đọc theo `Id` nên bản ghi Ngừng sử dụng vẫn hiện đúng tên ở dữ liệu cũ; ô Khách sạn liệt kê cả khách sạn Ngừng sử dụng kèm nhãn. Báo cáo KHÔNG hiện, xuất hay in số giấy tờ của khách hay thông tin khách nhập tay theo bill; MOD-15 không đọc VW-18. | BR-M15-015, BR-M15-012, D37, D90 |
| R-15-11-30 | Xuất tạo tệp Excel `.xlsx` hai trang tính: "Đối chiếu" (bảng nhóm thuế suất, kèm dải cảnh báo lệch nếu có) và "Bill chưa có hoá đơn" (mọi dòng khớp bộ lọc, tới trần 50,000 dòng); báo cáo KHÔNG có nút In (chỉ có VIEW và EXPORT). | BR-M15-099, BR-M15-014, BR-M15-016 |
| R-15-11-31 | Mỗi lần Xuất PHẢI ghi một dòng nhật ký thao tác của lõi (`adm.Log`), mang người thực hiện, thời điểm, tên báo cáo, khách sạn (`DepartmentId`) và bộ lọc; ghi TRƯỚC khi tạo tệp; không ghi được thì KHÔNG tạo tệp và hiện "Không ghi được nhật ký thao tác, vui lòng thử lại."; Xem không ghi nhật ký. | BR-M15-013, D14, INV-14, A-67, AC-M15-094 |
| R-15-11-32 | Dòng nhật ký Xuất chỉ ghi bộ lọc bằng ngày và mã (khách sạn, kỳ), không ghi tên khách, số giấy tờ hay bất kỳ dữ liệu cá nhân nào (bảy cột cá nhân của `Customer` và mọi bản chép của chúng), vì `adm.Log` chỉ ghi thêm, không xoá. | [AI đề xuất], Q-62, A-67 |
| R-15-11-33 | Xuất lấy đúng bộ lọc của lần Xem gần nhất và mọi dòng khớp (không phân trang) nhưng không quá trần 50,000 dòng; vượt thì KHÔNG tạo tệp, hiện "Kết quả vượt 50,000 dòng, hãy thu hẹp bộ lọc" và không ghi nhật ký. Tiêu đề tệp gồm `CompanyReportTitle1`, `CompanyReportTitle2`, `Name`, `Address`, `Logo` của khách sạn (VW-07), tên báo cáo, bộ lọc, "Số liệu lúc" và người thực hiện; thao tác chạy ở máy chủ, trả tệp trong cùng yêu cầu, không lưu tệp. Trần 50,000 dòng và mốc 60 giây là hằng số giao diện, chờ xác nhận. | BR-M15-014, OQ-M15-021 (mở), AC-M15-093 |
| R-15-11-34 | Mã hành động SRS (cột truy vết, không dùng làm tên quyền): `M15-F11-VIEW`, `M15-F11-EXPORT`; hai mã mới khai `default: deny` (CR-13). Quyền theo `Controller/Action` ở SSO (A-09): `Reporting/RevenueInvoiceReconciliation` (xem) và `Reporting/RevenueInvoiceReconciliationExport` (xuất) [AI đề xuất tên]; giai đoạn 1 luồng phẳng, vai trò quản trị có tất cả quyền (D12). MOD-15 không có hành động nhạy cảm. | BR-M15-016, A-09, D12, CR-13 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất]. Thông điệp theo SRS. Bộ mã dùng chung của MOD-15 theo C15 (đã đổi tên mã và thêm dòng thiếu theo soát chéo, Q-73).

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Chưa chọn khách sạn | HOTEL_REQUIRED [AI đề xuất; thêm theo C15, Q-73] | Báo cáo chưa chạy; nút Xem khoá |
| Khách sạn chưa có ngày hệ thống | NO_SYSTEM_DATE | "Khách sạn chưa có ngày hệ thống"; khoá nút Xem, không có bảng |
| Ngày trống | DATE_REQUIRED [AI đề xuất; tách khỏi DATE_INVALID theo C15, Q-73] | "Hãy chọn Từ ngày và Đến ngày"; không gửi |
| Ngày sai định dạng | DATE_INVALID | "Ngày không hợp lệ"; không gửi |
| `Từ ngày` lớn hơn `Đến ngày` | DATE_ORDER [đã đổi từ RANGE_ORDER theo C15, Q-73] | "Từ ngày phải nhỏ hơn hoặc bằng Đến ngày"; không gửi |
| `Đến ngày` lớn hơn D | DATE_AFTER_SYSTEM [đã đổi từ DATE_AFTER_D theo C15, Q-73] | "Đối chiếu chỉ tính tới ngày hệ thống."; không chạy |
| Khoảng quá 366 ngày | RANGE_TOO_LONG | "Khoảng ngày tối đa là 366 ngày"; không chạy |
| Tham số ngoài miền (cỡ trang, giá trị lạ) | PARAM_INVALID | "Tham số không hợp lệ"; từ chối, không trả dữ liệu |
| `HotelId` không thuộc tập đã gán | HOTEL_FORBIDDEN | "Bạn không có quyền xem dữ liệu của khách sạn này."; không trả dữ liệu |
| Mã bản ghi thuộc khách sạn khác | NOT_FOUND | "Không tìm thấy dữ liệu."; không trả dữ liệu, không bỏ riêng mã sai |
| Truy vấn lỗi, quá 60 giây, hoặc hàng Tổng khác tổng năm dòng | REPORT_FAILED | "Lỗi tính báo cáo, vui lòng thử lại."; không hiện số nào; Xuất khoá |
| Tổng cộng của một dòng khác Trước thuế cộng Thuế | (không lỗi) | Hiển thị ghi chú "Lệch [n] đồng" ở dòng lệch và hàng Tổng, kèm dải cảnh báo; vẫn hiện số (R-15-11-16) |
| Khách sạn chưa có hoá đơn Issued hoặc Adjusted | (không lỗi) | Phía hoá đơn và Chênh lệch hiện "-" kèm "Hoá đơn chưa phát hành được ở bản này" |
| Kỳ không có dữ liệu | (không lỗi) | Bảng rỗng kèm "Không có dữ liệu trong khoảng đã chọn"; hàng Tổng bằng 0 |
| Xuất vượt 50,000 dòng | EXPORT_LIMIT | "Kết quả vượt 50,000 dòng, hãy thu hẹp bộ lọc"; không tạo tệp, không ghi nhật ký |
| Không ghi được nhật ký thao tác của lõi | LOG_FAILED | "Không ghi được nhật ký thao tác, vui lòng thử lại."; không tạo tệp |
| Người dùng không có quyền `Reporting/RevenueInvoiceReconciliation` hoặc `…Export` | FORBIDDEN [AI đề xuất; thêm theo C15, Q-73] | Nút Xuất ẩn khi không có quyền; gọi thẳng API bị từ chối, không trả dữ liệu, không ghi nhật ký |

## Phạm vi dữ liệu & quyền
- Người dùng chỉ xem đúng MỘT khách sạn mỗi lần, chọn ở ô Khách sạn; khi core đã cấu hình phân quyền chỉ thấy khách sạn thuộc tập đã gán, giai đoạn 1 luồng phẳng thấy mọi khách sạn (A-10, A-56, D12). Máy chủ chặn truy cập chéo khách sạn kể cả khi gọi thẳng API (R-15-11-4).
- Báo cáo không phân biệt người xem theo vai trò: SRS gán Kế toán và Quản lý khách sạn, tệp luồng ghi `QUAN_LY`; luồng phẳng cấp quyền cho vai trò quản trị.
- Hai quyền theo `Controller/Action` ở SSO (A-09): `Reporting/RevenueInvoiceReconciliation`, `Reporting/RevenueInvoiceReconciliationExport` [AI đề xuất tên]. Mã truy vết SRS: `M15-F11-VIEW`, `M15-F11-EXPORT`. Không có quyền ghi vì chức năng không ghi.
- Nút "Mở màn lập hoá đơn" chỉ hiện khi vai trò mở được màn đích của MOD-09; quyền xem màn đó do MOD-09 kiểm.

## Tác động bảng
Toàn bộ là SELECT qua khung nhìn công bố (VW-xx); chức năng không INSERT, UPDATE hay DELETE bảng nghiệp vụ nào.

| Bảng | Thao tác | Cột |
|---|---|---|
| `TimeSystem` | SELECT | `HotelId`, `Date` (ngày hệ thống D, VW-01) |
| `Hotel` | SELECT | `Id`, `Code`, `Name`, `Status`, `Address`, `CompanyReportTitle1`, `CompanyReportTitle2`, `Logo` (ô Khách sạn và tiêu đề tệp Xuất, VW-07) |
| `Room` | SELECT | `Id`, `HotelId`, `Code` (mã phòng của Folio, VW-07) |
| `Reservation` | SELECT | `Id`, `HotelId`, `BookingReference`, `Status`, `PartnerId` (VW-04; lọc danh sách 1 đến 100 `ReservationId`) |
| `ReservationRoom` | SELECT | `Id`, `ReservationId`, `HotelId`, `RoomId`, `Status`, `StatusDateSystem` (VW-03; lọc khoảng `StatusDateSystem` và danh sách mã đơn) |
| `Partner` | SELECT | `Id`, `HotelId`, `Name` (VW-09, tra theo `Id` kèm `HotelId`) |
| `Transaction` | SELECT | `HotelId`, `ReservationId`, `FolioReservationRoomId`, `Page`, `Nature`, `DateSystem`, `TaxRate`, `TotalFirstTax`, `TotalService`, `TotalTax`, `Total` (VW-05 dạng tổng gom và VW-22 bill của đơn; không phải bảng riêng của MOD-15) |
| `EInvoice` | SELECT | `Id`, `HotelId`, `Status`, `LegalInvoiceDate`, `TotalAmountBeforeTax`, `TotalTaxAmount` (VW-12; không đọc cột `Buyer*`; `HotelId` này cũng là khách sạn của dòng tổng theo `TaxRateType`, R-15-11-11) |
| `EInvoiceReservation` | SELECT | `EInvoiceId`, `HotelId`, `ReservationId`, `FolioReservationRoomId`, `Page`, `IsLocked` (VW-12; bill đang nằm trong hoá đơn còn hiệu lực) |
| `EInvoiceTaxSummary` | SELECT | `EInvoiceId`, `TaxRateType`, `TotalAmountBeforeTax`, `TotalTaxAmount` (VW-12 phần tổng theo `TaxRateType`; KHÔNG đọc cột `HotelId` của bảng này — khách sạn lấy qua `EInvoice.HotelId`, R-15-11-11) |
| `adm.User` (lõi) | SELECT | `Id`, `DisplayName` — hiện tên người thực hiện ở tiêu đề tệp Xuất. Bảng lõi, không nằm ở `sql-table/` nên không khai ở `tables:` |
| `adm.Log` (lõi) | INSERT | một dòng mỗi lần Xuất (R-15-11-31): người thực hiện, thời điểm, tên báo cáo, `DepartmentId` là khách sạn, bộ lọc; Xem không ghi. Bảng lõi, không khai ở `tables:` |
| Mọi bảng nghiệp vụ | INSERT / UPDATE / DELETE | Không có |

## Giao diện
[dev duyệt 2026-11-21] (Q-70, theo mặc định: chấp nhận các điểm đề xuất và điểm chung ở decisions.md; A-81) Căn cứ (D10): bố cục, cỡ, nút và trạng thái lấy từ khung FE (`analytics-dashboard` — khuôn "xuất sổ / thống kê" và mục "nhiều báo cáo cạnh nhau (lưới card)", `readonly-table` có `paging`, `g-note`, `g-empty-state`, `g-error-state`, `g-loading` trong `fe-ui-catalog.yaml`, `ux/kinds/analytics-dashboard.md`, `ux-global.md` §1); cột, bộ lọc và thông điệp lấy từ bảng Hành động, Trường dữ liệu và điều kiện nghiệm thu AC-M15-106…113, 201 của SRS. **SRS chỉ mô tả bằng chữ, không có mockup**, nên bố cục là thiết kế mới của AI. **Màn xem (D11):** không áp dụng — mỗi dòng là số tổng hợp theo nhóm thuế suất hoặc một bill, SRS không có hộp chi tiết và không cần màn xem một dòng. Bảy điểm UI-15-11-1…7 là **điểm chung của báo cáo MOD-15** (cùng số và cách diễn đạt ở mọi tệp F-15-xx để dễ gộp; đổi từ năm sang bảy điểm theo soát chéo, Q-73); UI-15-11-8…13 riêng của báo cáo này.

**Màn và luồng.** M1 Đối chiếu doanh thu và hoá đơn (`analytics-dashboard`, chỉ đọc, một trang): hàng lọc → card 1 "Đối chiếu theo nhóm thuế suất" → card 2 "Bill chưa có hoá đơn". Nút `Mở màn lập hoá đơn` chuyển sang màn của MOD-09. Không có hộp thoại, không có hộp xác nhận (báo cáo không ghi).

**Hàng lọc (M1).** Khách sạn (bắt buộc, chọn một) · Từ ngày · Đến ngày (bắt buộc, `ct-date-range`, cùng một hàng) · nút `Xem` (primary; khoá khi chưa chọn khách sạn, khách sạn chưa có ngày hệ thống hoặc đang chạy) · `Đặt lại bộ lọc` (icon-only, giữ khách sạn) · `Xuất Excel` (outlined; ẩn khi không có quyền, khoá khi chưa chạy hoặc đang lỗi). Báo cáo này KHÔNG có nút `In`. Mở màn KHÔNG tự chạy (UI-15-11-3). Thanh "Đi tới" (hai nút văn bản) cuộn tới từng card.

**Card 1 — Đối chiếu theo nhóm thuế suất.** Đầu card: tiêu đề, dòng phụ "Số liệu lúc dd/MM/yyyy HH:mm · Ngày hệ thống dd/MM/yyyy". Phía trên bảng, theo thứ tự: `g-note--info` "Hoá đơn chưa phát hành được ở bản này" (chỉ ở đợt 1); `g-note--warn` dải cảnh báo lệch (tối đa 20 dòng nhóm lệch kèm số tiền lệch và tổng số dòng lệch). Bảng cố định 5 dòng nhóm + hàng Tổng, 10 cột chia ba nhóm: Nhóm thuế suất · **Sổ cái** (Trước thuế, Thuế, Tổng cộng) · **Hoá đơn** (Trước thuế, Thuế, Tổng cộng) · **Chênh lệch** (Trước thuế, Thuế, Tổng cộng); tiền hiện `price` căn phải, số âm dấu trừ; chênh lệch khác 0 tô nổi (nền cảnh báo nhạt và chữ đậm, không chỉ dựa vào màu); dòng lệch có nhãn nhỏ "Lệch [n] đồng". Đợt 1: phía hoá đơn và Chênh lệch hiện "-".

**Card 2 — Bill chưa có hoá đơn.** Đầu card: tiêu đề, nút `Mở màn lập hoá đơn` (outlined, chỉ hiện khi vai trò mở được màn MOD-09). Bảng 8 cột hiện mặc định: STT · Mã đặt phòng · Đối tác · Ngày hoàn tất đơn (dd/MM/yyyy) · Folio · Trang · Số giao dịch hiệu lực · Tổng Revenue; không có ô tìm hay sắp theo cột (thứ tự cố định theo R-15-11-21); chân bảng: hàng Tổng (số bill và tổng Revenue của cả danh sách) và phân trang 20 / 50 / 100 (mặc định 50) kèm tổng số dòng. Không có hành động trên dòng.

**Trạng thái.** Theo UI-15-11-6 (chạy báo cáo: UI-15-11-3). Riêng card 2 rỗng: "Không có dữ liệu trong khoảng đã chọn"; hai card có trạng thái đang tải, rỗng, lỗi RIÊNG nhưng một truy vấn lỗi làm cả báo cáo báo "Lỗi tính báo cáo, vui lòng thử lại." (R-15-11-28), không hiện số nào.

**Thông báo.** Lỗi bộ lọc hiện dưới ô theo R-15-11-7; lỗi tính, trần Xuất, lỗi nhật ký theo bảng "Ngoại lệ & mã lỗi" (dải `g-note` cho Xuất vượt trần, toast cho lỗi nhật ký của Xuất, `g-error-state` cho lỗi tính). Không có hộp xác nhận.

**Hình phác (M1).**
```
 M1  Đối chiếu doanh thu và hoá đơn                                            [?]
 Khách sạn [Khách sạn A  v]  Từ ngày [01/11/2026]  Đến ngày [14/11/2026]  [Xem] [↺]  [Xuất Excel]
 Đi tới:  Đối chiếu theo nhóm thuế suất · Bill chưa có hoá đơn

 ┌ Đối chiếu theo nhóm thuế suất ─ Số liệu lúc 14/11/2026 09:30 · Ngày hệ thống 14/11/2026 ┐
 │ (i) Hoá đơn chưa phát hành được ở bản này                                (chỉ đợt 1)    │
 │ (!) 1 dòng lệch: nhóm 10% Tổng cộng khác Trước thuế + Thuế — Lệch 1 đồng                │
 │              │          Sổ cái           │          Hoá đơn          │    Chênh lệch    │
 │ Nhóm thuế    │ Trước thuế   Thuế   Tổng  │ Trước thuế   Thuế   Tổng  │ Trước  Thuế Tổng │
 │ 0%           │          0      0       0  │          0      0       0  │     0     0    0 │
 │ 10%          │ 10,500,000 1,050,000 11,550,000 │ 9,450,000 945,000 10,395,000 │ 1,050,000 105,000 1,155,000 │
 │ Tổng         │ ...                                                                      │
 └──────────────────────────────────────────────────────────────────────────────────────────┘
 ┌ Bill chưa có hoá đơn ───────────────────────────────── [Mở màn lập hoá đơn] ┐
 │ STT  Mã đặt phòng    Đối tác   Ngày hoàn tất  Folio  Trang  Số GD  Tổng Revenue │
 │  1   BK-2026-00020   Công ty A  12/11/2026    101      1      3    1,155,000   │
 │ Tổng: 2 bill                                                     1,155,000      │
 │                                         Hiển thị 1–2 / 2   Dòng/trang [50 v]     │
 └──────────────────────────────────────────────────────────────────────────────────┘
```

**Điểm cần dev quyết**
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-15-11-1 | **Điểm chung của báo cáo MOD-15 — loại màn và bố cục.** `analytics-dashboard` theo khuôn "xuất sổ / thống kê": `fix-page--fill` > `g-header` > hàng lọc cỡ `sm` > card báo cáo `g-card--titled` có dòng phụ "Số liệu lúc dd/MM/yyyy HH:mm · Ngày hệ thống dd/MM/yyyy"; bảng `readonly-table` (phân trang và hàng Tổng: UI-15-11-7); bảng tổng hợp theo nhóm không có cột STT, bảng liệt kê bản ghi có STT; không có ô tìm ở tiêu đề cột (mọi bộ lọc nằm ở hàng lọc chung) | `list` (L4: tìm ở tiêu đề cột, `Xuất` ở `pageActions`): quen với màn danh mục, nhưng báo cáo là truy vấn tổng hợp theo kỳ chứ không phải danh sách bản ghi, và `list` đòi `SearchPaged`, `Count` và ô tìm từng cột (ngoài SRS) |
| UI-15-11-2 | **Điểm chung của báo cáo MOD-15 — bộ lọc khách sạn và ngày.** Hàng lọc theo thứ tự: Khách sạn (bắt buộc, chọn một, gồm khách sạn Ngừng sử dụng kèm nhãn; tự chọn khi chỉ có một khách sạn; nhớ lần chọn gần nhất trong phiên) → Từ ngày · Đến ngày (`ct-date-range`, cùng một hàng, mặc định theo ngày hệ thống D của khách sạn; lỗi ngày hiện dưới ô theo thứ tự BR-M15-006 khi bấm `Xem` và không gửi) → ô riêng của báo cáo → `Xem` (primary) → `Đặt lại bộ lọc` (icon-only, giữ khách sạn); đổi khách sạn thì ô lọc theo danh mục về trống và ngày về mặc định theo D mới | Hai ô `ct-date` rời: dễ chọn lệch cặp ngày; hoặc đặt ô Khách sạn lên thanh dùng chung của MOD-15 (cần khung chọn khách sạn dùng chung, chưa kiểm) |
| UI-15-11-3 | **Điểm chung của báo cáo MOD-15 — chạy báo cáo.** Mở màn KHÔNG tự chạy (C13, `analytics-dashboard`): vùng kết quả hiện `g-empty-state` "Chọn khách sạn và bộ lọc rồi bấm Xem"; chỉ bấm `Xem` mới chạy, đổi ô lọc không chạy; `Xem` khoá khi chưa chọn khách sạn, khách sạn chưa có ngày hệ thống hoặc đang chạy; lúc chạy giữ bảng cũ kèm lớp phủ `g-loading` và quá 10 giây thêm chữ "Đang tính báo cáo…" [AI đề xuất, Q-73] | Tự chạy một lần khi mở màn nếu đã có khách sạn: ít thao tác hơn nhưng mỗi lần mở màn là một truy vấn tới 366 ngày; hoặc chạy ngay khi đổi ô (bỏ nút `Xem`): mỗi lần đổi ô là một truy vấn tới 366 ngày (có thể vài giây) |
| UI-15-11-4 | **Điểm chung của báo cáo MOD-15 — Xuất.** Nút `Xuất Excel` (outlined, giữ chữ) ở cuối hàng lọc, vai trò `Export`; ẩn khi không có quyền xuất, khoá khi báo cáo chưa chạy hoặc đang lỗi; lúc chạy khoá nút và toast "Đang tạo tệp…"; vượt trần dòng hiện dải `g-note` "Kết quả vượt 50,000 dòng, hãy thu hẹp bộ lọc", không ghi được nhật ký hiện toast đúng câu của máy chủ; tệp lấy bộ lọc của lần Xem gần nhất, không phải ô đang sửa dở | Cảnh báo "Bộ lọc đã đổi, bấm Xem lại trước khi xuất" khi ô lọc khác lần Xem gần nhất (chặt hơn, thêm một bước); hoặc đặt nút ở đầu từng card (mẫu `place-statistics`, nhưng báo cáo nhiều bảng vẫn xuất MỘT tệp) |
| UI-15-11-5 | **Điểm chung của báo cáo MOD-15 — In.** Chỉ báo cáo có mã PRINT trong SRS mới có nút `In` (outlined, cạnh `Xuất Excel`, ẩn khi không có quyền, khoá cùng điều kiện): máy chủ ghi nhật ký rồi giao diện dựng khung in riêng (`@media print`) gồm tiêu đề khách sạn, tên báo cáo, bộ lọc, "Số liệu lúc", người thực hiện và đủ các dòng của bảng, rồi gọi `window.print()` mở bản xem trước in của trình duyệt; khung FE CHƯA có tiền lệ nút In (catalog không có loại in; chưa kiểm) nên đây là phương án tự dựng. **Báo cáo này không có mã PRINT nên KHÔNG có nút `In`** | Thêm `In` cho báo cáo này: lệch SRS (chỉ VIEW và EXPORT); hoặc `In` = tải PDF từ máy chủ (cần thư viện tạo PDF ở BE, ngoài SRS) |
| UI-15-11-6 | **Điểm chung của báo cáo MOD-15 — trạng thái rỗng, lỗi, đang tải.** Chưa chọn khách sạn hoặc chưa bấm `Xem`: câu hướng dẫn "Chọn khách sạn và bộ lọc rồi bấm Xem", nút `Xem` khoá khi chưa chọn khách sạn; chưa có ngày hệ thống: "Khách sạn chưa có ngày hệ thống" và khoá `Xem`. Đang tải: lần đầu `g-skeleton`, chạy lại giữ bảng cũ kèm lớp phủ `g-loading` mờ nhẹ, quá 10 giây thêm chữ "Đang tính báo cáo…". Rỗng: `g-empty-state` "Không có dữ liệu trong khoảng đã chọn", hàng Tổng 0. Lỗi: `g-error-state` "Lỗi tính báo cáo, vui lòng thử lại." kèm `Thử lại`, KHÔNG hiện số một phần, `Xuất` khoá. Báo vượt trần Xuất: dải `g-note` phía trên bảng, không thay bảng | Giữ số cũ khi lỗi: lệch BR-M15-011 và dễ nhầm với kỳ mới; skeleton cả khi chạy lại: bố cục nhảy |
| UI-15-11-7 | **Điểm chung của báo cáo MOD-15 — phân trang và hàng Tổng.** Bảng có số dòng cố định nhỏ (bảng đối chiếu: năm dòng nhóm và hàng Tổng) không phân trang; bảng liệt kê bản ghi (Bill chưa có hoá đơn) phân trang ở máy chủ 20 / 50 / 100 (mặc định 50) kèm "Tổng [N] dòng"; hàng Tổng nằm ở chân bảng và tính trên TOÀN BỘ danh sách khớp bộ lọc, không chỉ trang đang xem; tiền căn phải, số âm có dấu trừ | Phân trang cả bảng đối chiếu: thừa vì chỉ năm dòng; hàng Tổng chỉ tính trang đang xem: lệch BR-M15-007 và R-15-11-21 |
| UI-15-11-8 | Hai card xếp DỌC, mỗi card một hàng đầy chiều rộng (không chia hai cột, không tab), thanh "Đi tới" hai nút; bảng đối chiếu rộng 10 cột cần cả chiều ngang | Lưới hai cột từ 1280px đúng mẫu khung (bảng đối chiếu phải cuộn ngang); hoặc hai tab (khung nói rõ KHÔNG tab cho nhiều báo cáo ngang hàng) |
| UI-15-11-9 | Bảng đối chiếu có hàng tiêu đề nhóm gộp cột ("Sổ cái", "Hoá đơn", "Chênh lệch" mỗi nhóm ba cột): `g-simple-table` chưa kiểm có hỗ trợ tiêu đề nhóm, nên dựng bằng bảng HTML tay trong `.g-table-wrap` (bảng chỉ xem, cố định 5 dòng) | Ba bảng nhỏ xếp ngang (Sổ cái, Hoá đơn, Chênh lệch) dùng `g-simple-table`: dễ dựng nhưng khó đọc theo dòng; hoặc một bảng phẳng 10 cột tên dài "Sổ cái — Trước thuế…" |
| UI-15-11-10 | Chênh lệch khác 0 tô nổi bằng nền cảnh báo nhạt và chữ đậm (không chỉ màu), số âm dấu trừ không tô đỏ riêng; dòng lệch dữ liệu gốc có nhãn nhỏ "Lệch [n] đồng" | `cellMoney` tô đỏ số âm: số âm ở đây chỉ nghĩa hoá đơn nhiều hơn sổ cái, không phải lỗi nên dễ gây hiểu lầm |
| UI-15-11-11 | Đợt 1: chú thích "Hoá đơn chưa phát hành được ở bản này" là `g-note--info` ở đầu card 1 và sáu ô số phía hoá đơn và Chênh lệch hiện "-" (giữ nguyên bố cục để đợt nâng cấp chỉ điền số) | Ẩn hẳn sáu cột ở đợt 1: gọn hơn nhưng đợt nâng cấp phải đổi bố cục |
| UI-15-11-12 | Dải cảnh báo lệch dữ liệu gốc (`g-note--warn`) đặt phía trên bảng đối chiếu, liệt kê tối đa 20 dòng nhóm lệch kèm số tiền lệch và tổng số dòng lệch; có trong tệp Xuất | Chỉ nhãn "Lệch [n] đồng" ở dòng, không dải: ít chiếm chỗ nhưng bỏ sót hàng Tổng lệch và lệch BR-M15-011 (b) |
| UI-15-11-13 | Nút `Mở màn lập hoá đơn` ở đầu card 2, chỉ hiện khi vai trò mở được màn đích của MOD-09; đích là màn M2 "Bill chưa lập hoá đơn" của MOD-09 (F-09-01 R-09-01-56, thẻ riêng của hàng tab; quyền xem `EInvoice/Index` [AI đề xuất tên]); đường dẫn (route) cụ thể chưa chốt, ghi giữ chỗ cho tới khi sinh mã MOD-09 | Bấm dòng bill để mở đơn ở MOD-06 (ngoài SRS, cần quyền xem đơn); hoặc bỏ nút tới khi MOD-09 có màn |

## Còn mở
- Giao diện: M1 và mười ba điểm UI-15-11-1…13 ở trên (UI-15-11-1…7 là điểm chung của báo cáo MOD-15), dev đã duyệt theo mặc định ngày 2026-11-21 (A-81).
- Đã sửa theo soát chéo: bộ mã lỗi chung MOD-15 (C15: `DATE_ORDER`, `DATE_AFTER_SYSTEM`, thêm `HOTEL_REQUIRED`, `DATE_REQUIRED`, `FORBIDDEN`); bỏ đọc `EInvoiceTaxSummary.HotelId`, khách sạn lấy qua `EInvoice.HotelId` (R-15-11-11); giao diện đổi sang bảy điểm chung (M2): ô khoảng ngày `ct-date-range`, chữ chờ sau 10 giây, vượt trần Xuất báo bằng dải `g-note`, điểm riêng đánh số lại UI-15-11-8…13; nút `Mở màn lập hoá đơn` trỏ tới F-09-01.
- **OQ-M15-017** (SRS, kế toán thuế KT-2) — (a) ghép nhóm thuế suất theo tên giá trị `ETaxRateType`, (b) cắt kỳ hoá đơn theo `LegalInvoiceDate` (ngày đồng hồ lúc ký) còn sổ cái cắt theo `DateSystem`, (c) chỉ tính hoá đơn Issued và Adjusted. Đang dùng đúng ba cách này (R-15-11-11, R-15-11-12, R-15-11-13, R-15-11-14); mặc định của SRS: nếu kế toán thuế đổi cách cắt kỳ hoặc tính hoá đơn Signed thì sửa BR-M15-093.
- **OQ-M15-053** (SRS) — Tổng cộng của một dòng khác tổng ba khoản đã lưu: đang dùng "hiện số kèm dải cảnh báo và nhãn Lệch [n] đồng", chỉ phép kiểm cộng sai mới chặn (R-15-11-16); kế toán chưa xác nhận.
- **OQ-M15-056** (SRS) — phần ngày hệ thống D của kỳ chứa D đọc lặp tối đa 5 lượt (R-15-11-25); số lượt là đề xuất của người viết SRS.
- **OQ-M15-021** (SRS) — trần Xuất 50,000 dòng và mốc 60 giây là hằng số giao diện do người viết đề xuất (R-15-11-33); ngưỡng 10 giây thêm bảng đệm (EP-06) chưa đo.
- Vì còn các câu trên nên `trang_thai: de-xuat`.
- Ghi nhận lệch để dev biết (không có mã câu hỏi): (a) lệch với `sql-table/`: **MOD-09 đã có bảng `EInvoiceTaxRateMap`** (ánh xạ `TaxRate` sang `TaxRateType` theo khách sạn) và mục `VW-12` của hợp đồng liệt kê "ánh xạ mức thuế sang `TaxRateType`" ở nguồn, nhưng SRS MOD-15 (BR-M15-094, OQ-M15-017 (a)) vẫn nói VW-12 không công bố ánh xạ và ghép theo tên giá trị; đang dùng: không đọc `EInvoiceTaxRateMap`, không khai ở `tables:`; (b) MOD-09 có 11 bảng `EInvoice*` nhưng F-15-11 chỉ đọc ba (`EInvoice`, `EInvoiceReservation`, `EInvoiceTaxSummary`) theo `05_du-lieu.md`; (c) hai chỉ mục mà SRS mong cho báo cáo này nay đã có ở bảng của MOD-09: `IX_EInvoice_HotelId_LegalInvoiceDate` và `IX_EInvoiceReservation_ReservationId_FolioReservationRoomId_Page` (INCLUDE `EInvoiceId`, `IsLocked`); (d) hiệu năng (AC-M15-182): `IX_Transaction_HotelId_DateSystem` chưa phủ `ServiceId`, `TaxRate`, `CreatedUser`, `TotalService`, `TotalTax` nên dạng tổng gom theo `TaxRate` sẽ tra thêm dòng gốc; theo BR-M15-004 chưa đo thì không thêm chỉ mục; (e) người xem: SRS gán Kế toán và Quản lý khách sạn, tệp luồng ghi `QUAN_LY` (A-54), chưa lệch hành vi vì luồng phẳng; (f) tên người dùng của Người thực hiện đọc `adm.User.DisplayName`, tên cột lõi chưa kiểm ngoài script `adm`; (g) `Controller/Action` của hai quyền là tên đề xuất, chốt ở GĐ 6.
