---
part_of: MOD-08
file: 04_F07_phieu-thanh-toan-folio.md
kind: function
function: M08-F07
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F07.md]
---
### M08-F07 Phiếu thanh toán Folio

#### Mục đích
Cho xem và in Phiếu thanh toán Folio của một Folio và một trang (hoặc tất cả trang) của đơn, kèm thông tin khách nhập tay của từng bill, để đưa khách đối chiếu. Phiếu không phải hoá đơn: bản cũ gọi nhầm là "In hoá đơn" (GAP-33).

#### Tác nhân và tiền điều kiện
Lễ tân, thu ngân, kế toán. Phạm vi `per_hotel`. Tiền điều kiện: người dùng đã mở màn Folio (M08-F01) của một đơn thuộc khách sạn đã chọn. Dùng được với Folio ở mọi trạng thái, kể cả đã đóng sổ.

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M08-F07-VIEW | Hộp thoại Phiếu thanh toán Folio; ô Folio; ô Trang; khung xem trước | Chọn Folio và trang, xem trước nội dung phiếu | Luôn hiện từ nút IN PHIẾU của màn Folio |
| M08-F07-PRINT | Nút IN PHIẾU trong hộp thoại | In phiếu đang xem trước (BR-M08-092) | Khoá khi chưa chọn Folio |
| - | Nút Thông tin khách trong hộp thoại phiếu | Mở hộp thoại Thông tin khách của bill đang xem (điều hướng sang M08-F01; quyền theo mã `M08-F01-EDIT_PAGE_INFO`) | Chỉ xem khi Folio của bill đã đóng sổ |
| - | Nút ĐÓNG (dấu ×) | Đóng hộp thoại | Luôn hiện |

#### Trường dữ liệu

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| Folio | int | có | một Folio của đơn, tìm theo số Folio hoặc mã phòng hoặc tên phòng; hiện "FOLIO [mã] - [mã phòng hoặc MAIN]", tô màu theo trạng thái phòng-đơn | chưa chọn | BR-M08-089 |
| Trang | int | không | Tất cả trang, hoặc một trang có giao dịch hiệu lực của Folio; không có trang 100 | Tất cả trang | BR-M08-089, BR-M08-090 |
| Đầu phiếu | nvarchar | có | tên khách sạn, `BookingReference`, người đặt, mã Folio và phòng, giờ nhận và giờ trả, trang, ngày giờ in; chỉ hiển thị | - | BR-M08-090 |
| Thông tin khách của bill (`FolioPageInfo`) | nvarchar | không | tên người nhận, địa chỉ, mã số thuế, điện thoại, email, ghi chú của bill đang in; in ngay dưới đầu phiếu khi bill đã có thông tin; in lại tự điền; chưa nhập thì không in phần này; chỉ hiển thị | - | BR-M08-090 |
| Dòng giao dịch của phiếu | nvarchar và decimal | có | ngày hệ thống, dịch vụ, số lượng, giá, chiết khấu, phí, thuế, thành tiền (`Total`); chỉ hiển thị | - | BR-M08-090 |
| Tổng của phiếu | decimal(15,2) | có | tổng từng nhóm, tổng đã thanh toán và `Balance` (DN) của phạm vi in; chỉ hiển thị | - | BR-M08-090 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M08-001, BR-M08-002, BR-M08-003, BR-M08-004, BR-M08-005, BR-M08-006, BR-M08-007, BR-M08-008, BR-M08-009, BR-M08-010, BR-M08-011, BR-M08-012, BR-M08-013, BR-M08-014, BR-M08-015, BR-M08-016, BR-M08-017, BR-M08-018, BR-M08-019, BR-M08-020, BR-M08-021, BR-M08-022, BR-M08-023, BR-M08-024, BR-M08-025, BR-M08-026, BR-M08-027, BR-M08-137, BR-M08-193, BR-M08-194, BR-M08-195, BR-M08-196, BR-M08-215.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M08-088 | KHÔNG ĐƯỢC | Phiếu KHÔNG phải hoá đơn: tên phiếu là "PHIẾU THANH TOÁN FOLIO" kèm dòng "Phiếu này không có giá trị hoá đơn"; phiếu KHÔNG có mẫu số, ký hiệu, số hoá đơn. Hoá đơn điện tử do MOD-09 lập. Nhãn "In hoá đơn" và "BILL PRINT" của bản cũ bỏ. | GAP-33; `01_Transaction.md` mục 4.5 |
| BR-M08-089 | PHẢI | Phải chọn Folio trước khi xem hoặc in; ô Trang gồm "Tất cả trang" cùng các trang có giao dịch hiệu lực của Folio đã chọn (không có trang 100); đổi Folio thì ô Trang về "Tất cả trang". | `01_Transaction.md` mục 4.5; `transaction-print.component.html` |
| BR-M08-090 | PHẢI | Phiếu gồm đầu phiếu (khách sạn, `BookingReference`, người đặt, Folio, phòng, giờ nhận và trả, trang, ngày giờ in), phần thông tin khách của bill (`FolioPageInfo`: tên người nhận, địa chỉ, mã số thuế, điện thoại, email, ghi chú, D37), thân phiếu là các giao dịch hiệu lực (không ở trang 100) của Folio và trang đã chọn, nhóm theo loại dịch vụ, và cuối phiếu là tổng từng nhóm, tổng đã thanh toán, `Balance` của phạm vi in. "Tất cả trang" in mỗi trang một phần riêng kèm thông tin khách riêng của trang đó rồi tổng cộng. Bill chưa nhập thông tin khách thì không in phần thông tin khách; in lại tự điền lại thông tin đã lưu, không nhập lại. Phiếu thu hoặc phiếu chi tiền mặt có số liên tục chưa làm; dùng Phiếu thanh toán Folio [CẦN XÁC NHẬN: OQ-M08-025]. Mẫu in chi tiết [CẦN XÁC NHẬN: OQ-M08-015]. Công thức các số của phiếu (D89), tính trên giao dịch hiệu lực của phạm vi in (một bill hoặc Tất cả trang của Folio, không có trang 100): "Tổng tiền dịch vụ" là tổng `Total` của giao dịch `Nature` Revenue (đã gồm giảm giá toàn đơn và đền bù là dòng âm); "Tổng đã thanh toán" (không gồm công nợ đối tác, nên khác ô "Tổng thanh toán, gồm công nợ đối tác" của màn Folio ở BR-M08-034) là giá trị tuyệt đối của tổng `Total` giao dịch Payment và Deposit, trừ tổng `Total` giao dịch Refund (hoàn tiền làm giảm số đã thanh toán); "Công nợ đối tác (Receivable)" là giá trị tuyệt đối của tổng `Total` giao dịch Receivable, in ở dòng riêng và KHÔNG cộng vào "Tổng đã thanh toán"; số còn lại (`Balance`) bằng tổng tiền dịch vụ trừ tổng đã thanh toán trừ công nợ đối tác và khớp với tổng `Total` của phạm vi in. Ví dụ bill có Revenue 1,155,000, Payment 600,000, Deposit 200,000, Refund 50,000, Receivable 205,000: tổng đã thanh toán 750,000, công nợ 205,000, còn lại 200,000. | `01_Transaction.md` mục 4.5; DC-03; D37; KT-10 |
| BR-M08-091 | PHẢI | Phiếu in được cho Folio ở mọi trạng thái, kể cả đã đóng sổ. Chức năng chỉ đọc, KHÔNG ghi sổ cái; số liệu là bản đọc lúc in. Phiếu KHÔNG in số giấy tờ của khách: đây là phạm vi nội dung của phiếu (đầu phiếu, thông tin khách của bill `FolioPageInfo` chỉ có sáu cột nhập tay của BR-M08-112 và không có cột số giấy tờ, thân phiếu là giao dịch), không phải che số giấy tờ; D90 không đòi thêm số giấy tờ vào phiếu [CẦN XÁC NHẬN: OQ-M08-062]. Mỗi lần in core ghi nhật ký thao tác theo mã `M08-F07-PRINT`. | `01_Transaction.md` mục 4.5 (không điều kiện chặn); INV-14; D37; D90 |
| BR-M08-092 | PHẢI | Hộp thoại dựng phiếu thành trang xem trước; nút IN PHIẾU in trang đó bằng hộp thoại in của trình duyệt (có thể lưu thành PDF từ hộp thoại này). [CẦN XÁC NHẬN: OQ-M08-015] | `01_Transaction.md` mục 4.5 (cơ chế in chưa rõ) |

#### Luồng
Áp dụng LF-M08-03. Khác biệt:

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Bấm IN PHIẾU ở màn Folio | Hộp thoại mở, nạp danh sách Folio của đơn kèm các trang có giao dịch (BR-M08-089) |
| 2 | Người dùng | Chọn Folio rồi chọn Trang | Khung xem trước dựng phiếu theo BR-M08-090 |
| 3 | Người dùng | Bấm IN PHIẾU | Hộp thoại in mở với phiếu đang xem (BR-M08-092); core ghi nhật ký thao tác (BR-M08-091) |
| 4 | Người dùng | Đóng hộp thoại | Không đổi dữ liệu |

#### Hậu điều kiện
Chức năng chỉ đọc: không có giao dịch nào được ghi hay đổi. Core có nhật ký thao tác của mỗi lần in.

#### Nghiệm thu
AC-M08-001, AC-M08-003, AC-M08-005, AC-M08-030, AC-M08-097, AC-M08-098, AC-M08-099, AC-M08-100, AC-M08-101, AC-M08-155, AC-M08-296, AC-M08-314

#### Nguồn
`06_GiaoDichHoaDon/01_Transaction.md` mục 4.5 (In hoá đơn, `TransactionPrintComponent`); hợp đồng GAP-33 (đổi tên Phiếu thanh toán Folio); `DB_CoSoDuLieu.md__3.md` mục B.5. Mã bản cũ đã đối chiếu: `transaction-print.component.html`, `transaction-print.component.ts`. Khác bản cũ: đổi tên, thêm dòng không có giá trị hoá đơn, định nghĩa nội dung phiếu; cơ chế in còn mở [CẦN XÁC NHẬN: OQ-M08-015]. Bổ sung bản module 0.18: quyết định D90 (không che và không mã hoá trường nào; phiếu không in số giấy tờ là phạm vi nội dung của phiếu, không còn dẫn INV-22, OQ-M08-062). Bổ sung bản 0.4.0: quyết định D37 (thông tin khách nhập tay của từng bill in ở đầu phiếu, chờ pháp chế [CẦN XÁC NHẬN: OQ-M08-026]) và điểm KT-10 (phiếu thu hoặc phiếu chi số liên tục chờ kế toán thuế, OQ-M08-025).

