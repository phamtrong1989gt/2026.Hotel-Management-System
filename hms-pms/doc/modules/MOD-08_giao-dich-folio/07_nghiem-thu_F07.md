---
part_of: MOD-08
file: 07_nghiem-thu_F07.md
kind: acceptance
function: M08-F07
read_first: 00_index.md
also_read: [04_F07_phieu-thanh-toan-folio.md]
---
# MOD-08 Nghiệm thu M08-F07 Phiếu thanh toán Folio

| Mã | Cho trước | Khi | Thì | Quy tắc liên quan |
|---|---|---|---|---|
| AC-M08-097 | Folio 101 có giao dịch | Mở Phiếu thanh toán Folio | Tên phiếu "PHIẾU THANH TOÁN FOLIO" kèm dòng "Phiếu này không có giá trị hoá đơn"; không có mẫu số, ký hiệu, số hoá đơn; không có nhãn "In hoá đơn" | BR-M08-088 |
| AC-M08-098 | Hộp thoại phiếu vừa mở | Chưa chọn Folio; chọn Folio 101; đổi sang Folio 102 | Chưa chọn Folio thì nút IN PHIẾU khoá; chọn Folio thì ô Trang gồm "Tất cả trang" cùng các trang có giao dịch hiệu lực, không có trang 100; đổi Folio thì ô Trang về "Tất cả trang" | BR-M08-089 |
| AC-M08-099 | Folio 101 có giao dịch ở trang 1, trang 2 và một cặp huỷ ở trang 100 | Xem phiếu "Tất cả trang"; xem phiếu trang 2 | Phiếu có đầu phiếu đủ thông tin, nhóm theo loại dịch vụ, tổng nhóm, tổng đã thanh toán và `Balance` của phạm vi in; "Tất cả trang" in mỗi trang một phần rồi tổng; cặp ở trang 100 không in | BR-M08-090 |
| AC-M08-100 | Folio của phòng-đơn Checkout; khách có số hộ chiếu | Bấm IN PHIẾU | Phiếu in được cho Folio đã đóng sổ; không có số giấy tờ của khách; không ghi giao dịch nào; core ghi nhật ký thao tác theo mã `M08-F07-PRINT` | BR-M08-091 |
| AC-M08-101 | Phiếu đang xem trước | Bấm IN PHIẾU | Hộp thoại in của trình duyệt mở với đúng phiếu đang xem trước [CẦN XÁC NHẬN: OQ-M08-015] | BR-M08-092 |
| AC-M08-155 | Folio 101 có bill trang 1 (thông tin khách "Công ty ABC", mã số thuế 0301234567) và bill trang 2 chưa nhập thông tin khách | In phiếu "Tất cả trang"; in phiếu trang 1; đóng rồi in lại phiếu trang 1 | Phiếu "Tất cả trang" in mỗi trang một phần: trang 1 kèm thông tin khách của bill, trang 2 không in phần thông tin khách; in lại tự điền thông tin đã lưu; phiếu không có số giấy tờ của khách và có dòng "Phiếu này không có giá trị hoá đơn"; không có phiếu thu hoặc phiếu chi số liên tục [CẦN XÁC NHẬN: OQ-M08-025] | BR-M08-090 |
| AC-M08-296 | Bill trang 1 của Folio 101 có Revenue 1,155,000; Payment −600,000; Deposit −200,000; Refund +50,000; Receivable −205,000; cặp huỷ một giao dịch ở trang 100 | In phiếu một trang; in Tất cả trang | Tổng tiền dịch vụ 1,155,000; tổng đã thanh toán 750,000 (600,000 cộng 200,000 trừ 50,000 hoàn tiền); công nợ đối tác 205,000 ở dòng riêng, không cộng vào tổng đã thanh toán; còn lại 200,000 bằng tổng `Total` của bill; Tất cả trang cộng các trang 1 đến 99 và không tính trang 100 | BR-M08-090 |
| AC-M08-314 | Phòng-đơn 101 đã Checkout; hồ sơ khách ở MOD-03 có số hộ chiếu B1234567 (lưu nguyên văn, MOD-03 hiện đầy đủ); bill trang 1 của Folio 101 có thông tin khách "Công ty ABC", mã số thuế 0301234567 | Mở hộp thoại Thông tin khách của bill trang 1 ở M08-F01; in phiếu trang 1 | Hộp thoại chỉ có sáu ô: Tên, Địa chỉ, Mã số thuế, Điện thoại, Email, Ghi chú; không có ô hay cột số giấy tờ; phiếu in tên "Công ty ABC" và mã số thuế 0301234567 nhưng không có chuỗi "B1234567" ở bất kỳ dạng nào (đủ, rút gọn hoặc thay ký tự), vì đây là phạm vi nội dung của phiếu chứ không phải che số giấy tờ; MOD-08 không đọc VW-18 và không đọc nhóm cột hồ sơ khách của VW-09 [CẦN XÁC NHẬN: OQ-M08-062] | BR-M08-091, BR-M08-112 |
