---
id: F-08-07
name: Phiếu thanh toán Folio
module: FolioLedger
module_no: 8
actor: THU_NGAN — Thu ngân
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §4, doc/modules/MOD-08_giao-dich-folio/04_F07_phieu-thanh-toan-folio.md, doc/modules/MOD-08_giao-dich-folio/01_quy-tac-chung.md, doc/modules/MOD-08_giao-dich-folio/05_du-lieu.md, doc/modules/MOD-08_giao-dich-folio/07_nghiem-thu_F07.md, A-09, A-10, A-55, A-60, A-67, A-70, Q-62, Q-63, Q-64, OQ-M08-015, OQ-M08-025, OQ-M08-026, OQ-M08-062, DC-03, GAP-33, INV-14, KT-10, D37, D90, BR-M08-001, BR-M08-004, BR-M08-008, BR-M08-088, BR-M08-089, BR-M08-090, BR-M08-091, BR-M08-092, BR-M08-112, BR-M08-114]
tables:
  - sql-table/Transaction.sql | chi-doc
  - sql-table/TransactionItem.sql | chi-doc
  - sql-table/FolioPageInfo.sql | chi-doc
  - sql-table/Reservation.sql | chi-doc
  - sql-table/ReservationRoom.sql | chi-doc
  - sql-table/Room.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
  - sql-table/Service.sql | chi-doc
  - sql-table/ServiceType.sql | chi-doc
enums: [EServiceNature, EPaymentKind, EBillType, EReservationRoomStatus]
open: []
---

# F-08-07 — Phiếu thanh toán Folio

## Mục tiêu
Cho Thu ngân xem và in **Phiếu thanh toán Folio** của một Folio và một trang (hoặc tất cả trang) của đơn, kèm thông tin khách nhập tay của từng bill (`FolioPageInfo`), để đưa khách đối chiếu. Phiếu **không phải hoá đơn** (không mẫu số, ký hiệu, số hoá đơn; hoá đơn điện tử do MOD-09 lập). Chức năng chỉ đọc: không ghi sổ cái, không đổi `FolioPageInfo`.

Chức năng này KHÔNG thuộc key nào: nó nằm ở bảng "chức năng không đổi trạng thái" §4 của tệp luồng `16_NEW_BusinessFlow.md` (tác nhân `THU_NGAN`, thao tác "Phiếu thanh toán Folio: xem, in", Đọc / in). Vì không đổi trạng thái giao dịch, không có hành động nhật ký quy trình (`EProcessLogAction`); mỗi lần IN chỉ ghi một dòng nhật ký thao tác (R-08-07-14).

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO và có vai trò Thu ngân (quyền theo `Controller/Action` ở SSO, A-09; luồng phẳng D12). SRS ghi "Lễ tân, thu ngân, kế toán"; tệp luồng §4 gán Thu ngân.
- Người dùng đã mở màn Folio (F-08-01) của một đơn thuộc khách sạn đang mở (A-10) và bấm IN PHIẾU.
- Dùng được với Folio ở MỌI trạng thái, kể cả đã đóng sổ (đơn Checkout, Cancel, NoShow, hoàn tất).
- Cơ chế in và mẫu in chi tiết còn chờ chốt (OQ-M08-015); chưa có phiếu thu hoặc phiếu chi số liên tục (OQ-M08-025).

## Luồng chính
**Xem phiếu** (M08-F07-VIEW)
1. Người dùng bấm IN PHIẾU ở màn Folio: hộp thoại mở, nạp danh sách Folio của đơn (kể cả sổ quỹ chung, tên "Sổ quỹ chung") kèm các trang có giao dịch hiệu lực của từng Folio. Mở từ màn Folio thì Folio và Trang đang xem được chọn sẵn (vẫn đổi được; trang không có giao dịch hiệu lực hoặc trang HUỶ thì chọn "Tất cả trang") và xem trước hiện ngay; chưa chọn Folio (mở từ chỗ không có Folio đang xem) thì nút IN PHIẾU khoá. Tên Folio ở ô chọn do giao diện dựng ("P.103 · Folio 10" / "Sổ quỹ chung") — không dùng nhãn "FOLIO [mã] - [mã phòng hoặc MAIN]" của máy chủ.
2. Người dùng chọn Folio (tìm theo số Folio, mã phòng hoặc tên phòng), rồi chọn Trang: "Tất cả trang" (mặc định) hoặc một trang có giao dịch hiệu lực; đổi Folio thì ô Trang về "Tất cả trang".
3. Hệ thống dựng khung xem trước theo nội dung phiếu: đầu phiếu, thông tin khách của bill (nếu có), thân phiếu nhóm theo loại dịch vụ, tổng từng nhóm, tổng đã thanh toán và số còn lại của phạm vi in. "Tất cả trang" dựng mỗi trang một phần riêng kèm thông tin khách riêng của trang đó rồi tổng cộng. Số liệu là bản đọc lúc xem.

**In phiếu** (M08-F07-PRINT)
4. Người dùng bấm IN PHIẾU trong hộp thoại: giao diện gửi lệnh ghi nhận lần in; máy chủ ghi một dòng nhật ký thao tác vào `adm.Log`.
5. Ghi nhận xong, giao diện mở hộp thoại in của trình duyệt với đúng phiếu đang xem trước (có thể lưu thành PDF từ hộp thoại này). Không ghi nhận được thì không mở hộp in, hiện thông báo lỗi.
6. Người dùng đóng hộp thoại: không đổi dữ liệu. Nút "Thông tin khách" mở hộp nhập thông tin khách của bill đang xem ở F-08-01 (chỉ xem khi Folio của bill đã đóng sổ).

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-08-07-1 | Mọi thao tác chỉ xử lý khách sạn đang mở; Folio và đơn của phiếu phải cùng `HotelId` với khách sạn của lệnh, máy chủ từ chối khi khác (kể cả gọi thẳng API). | BR-M08-001, A-10 |
| R-08-07-2 | Chức năng CHỈ ĐỌC: không ghi, không sửa và không xoá `Transaction`, `TransactionItem` hay `FolioPageInfo`; số liệu của phiếu là bản đọc lúc xem hoặc lúc in, không chốt số. Việc ghi duy nhất là dòng nhật ký thao tác của lần in (R-08-07-14). | BR-M08-091, BR-M08-002 |
| R-08-07-3 | Phiếu KHÔNG phải hoá đơn: tên phiếu "PHIẾU THANH TOÁN FOLIO" kèm dòng "Phiếu này không có giá trị hoá đơn"; KHÔNG có mẫu số, ký hiệu hay số hoá đơn; nhãn "In hoá đơn" và "BILL PRINT" của bản cũ bỏ. Hoá đơn điện tử do MOD-09 lập. | BR-M08-088, GAP-33 |
| R-08-07-4 | Phải chọn Folio trước khi xem hoặc in. Ô Trang gồm "Tất cả trang" cùng các trang có giao dịch hiệu lực của Folio đã chọn (KHÔNG có trang 100); đổi Folio thì ô Trang về "Tất cả trang". Ô Folio hiện "FOLIO [mã] - [mã phòng hoặc MAIN]", tô màu theo trạng thái phòng-đơn; sổ quỹ chung (`FolioReservationRoomId` trống) là MAIN. | BR-M08-089, BR-M08-022 |
| R-08-07-5 | Phiếu in được cho Folio ở mọi trạng thái, kể cả đã đóng sổ (phòng-đơn Checkout, Cancel, NoShow hoặc đơn hoàn tất); không có điều kiện chặn theo trạng thái. | BR-M08-091, BR-M08-006 |
| R-08-07-6 | Đầu phiếu gồm: tên khách sạn, `BookingReference`, người đặt, mã Folio và phòng, giờ nhận và giờ trả của phòng-đơn, trang (hoặc "Tất cả trang"), ngày giờ in; chỉ hiển thị. | BR-M08-090 |
| R-08-07-7 | Thông tin khách của bill (`FolioPageInfo`: tên người nhận, địa chỉ, mã số thuế, điện thoại, email, ghi chú; sáu cột nhập tay) in ngay dưới đầu phiếu khi bill đã có thông tin. Bill chưa nhập thì KHÔNG in phần này; in lại tự điền thông tin đã lưu, không nhập lại. "Tất cả trang" in mỗi trang một phần riêng kèm thông tin khách riêng của trang đó rồi tổng cộng. | BR-M08-090, BR-M08-112, D37 |
| R-08-07-8 | Thân phiếu là các giao dịch HIỆU LỰC (không ở trang 100, nên cặp giao dịch huỷ không in) của Folio và trang đã chọn, nhóm theo loại dịch vụ; mỗi dòng hiện ngày hệ thống, dịch vụ, số lượng, giá, chiết khấu, phí, thuế, thành tiền (`Total`). Thành tiền giữ dấu của `Total` (thanh toán và đặt cọc âm, hoàn tiền dương) để khớp công thức `Balance` [AI đề xuất]; giao dịch bán sản phẩm kèm dòng chi tiết sản phẩm thụt vào dưới dòng cha [AI đề xuất]. | BR-M08-090, BR-M08-009, DC-03 |
| R-08-07-9 | Công thức các số cuối phiếu (D89), tính trên giao dịch hiệu lực của phạm vi in (một bill hoặc "Tất cả trang" của Folio, không có trang 100): "Tổng tiền dịch vụ" là tổng `Total` của giao dịch `Nature` Revenue (đã gồm giảm giá toàn đơn và đền bù là dòng âm); "Tổng đã thanh toán" là giá trị tuyệt đối của tổng `Total` giao dịch Payment và Deposit, trừ tổng `Total` giao dịch Refund (hoàn tiền làm giảm số đã thanh toán), KHÔNG gồm công nợ đối tác; "Công nợ đối tác (Receivable)" là giá trị tuyệt đối của tổng `Total` giao dịch Receivable, in ở dòng riêng và KHÔNG cộng vào "Tổng đã thanh toán"; "Còn lại" (`Balance`) bằng tổng tiền dịch vụ trừ tổng đã thanh toán trừ công nợ và khớp với tổng `Total` của phạm vi in. Ví dụ Revenue 1,155,000, Payment 600,000, Deposit 200,000, Refund 50,000, Receivable 205,000: đã thanh toán 750,000, công nợ 205,000, còn lại 200,000. **[SỬA 2026-12-11, dev duyệt sửa lỗi]** «Tổng đã thanh toán» và «Công nợ» lấy ĐỐI DẤU của tổng `Total` (không lấy trị tuyệt đối): kỳ chỉ còn dòng đảo thì ra số âm và các số vẫn cộng khớp (dịch vụ − đã thanh toán − công nợ = còn lại). | BR-M08-090, BR-M08-004, DC-03, KT-10, D89; Folio decisions #76 |
| R-08-07-10 | Phiếu KHÔNG in số giấy tờ của khách: nội dung phiếu chỉ gồm đầu phiếu, sáu cột nhập tay của `FolioPageInfo` (không có cột số giấy tờ) và giao dịch; đây là phạm vi nội dung của phiếu, không phải che số giấy tờ. Chức năng KHÔNG đọc hồ sơ khách (`Customer`, VW-18). D90 không đòi thêm số giấy tờ vào phiếu; nếu người dùng muốn in thì thêm một cột nhập tay ở `FolioPageInfo`, không đọc từ hồ sơ khách (OQ-M08-062, đang chờ). | BR-M08-091, BR-M08-112, D90, OQ-M08-062 |
| R-08-07-11 | Hộp thoại dựng phiếu thành trang xem trước; nút IN PHIẾU in trang đó bằng hộp thoại in của trình duyệt (có thể lưu thành PDF từ hộp thoại này). Bố cục, khổ giấy, logo của mẫu in chưa chốt; mặc định đang dùng: mẫu theo nội dung của R-08-07-6…9, khổ A4 dọc, không logo [AI đề xuất] (OQ-M08-015). **Cập nhật 2026-12-24 (A-226):** bản in là PDF qua Report Service (vị trí in `folio-phieu-thanh-toan`: khách sạn có bản riêng đang dùng thì in bản đó); đầu phiếu lấy từ khách sạn ĐANG CHỌN (tên hoặc «tiêu đề công ty 1 / 2» của F-02-01, địa chỉ, mã số thuế, điện thoại, email, tên công ty, logo nếu có — cùng nguồn với mọi bản in của PMS) và nhận «Đầu trang dùng chung» khi khách sạn đã phát hành. | BR-M08-092, OQ-M08-015 |
| R-08-07-12 | Phiếu thu hoặc phiếu chi tiền mặt có số liên tục theo chế độ kế toán chưa làm: dùng Phiếu thanh toán Folio (không giá trị hoá đơn) thay thế; chờ kế toán thuế quyết định dùng phiếu của hệ thống hay của phần mềm kế toán ngoài (OQ-M08-025, KT-10). | BR-M08-090, OQ-M08-025, KT-10 |
| R-08-07-13 | Thông tin khách của bill là bản sao dữ liệu cá nhân không có khoá khách; phạm vi lưu, việc che khi ẩn danh hoá và nhật ký giữ giá trị cũ còn chờ pháp chế (OQ-M08-026). Phiếu chỉ ĐỌC dữ liệu này; nút "Thông tin khách" điều hướng sang F-08-01 (mã quyền sửa `M08-F01-EDIT_PAGE_INFO`) và CHỈ XEM khi Folio của bill đã đóng sổ. Chức năng KHÔNG sửa, không xoá và không chuyển `FolioPageInfo`. | BR-M08-112, BR-M08-114, BR-M08-006, D37, OQ-M08-026 |
| R-08-07-14 | Mỗi lần IN (nút IN PHIẾU) sinh MỘT dòng nhật ký thao tác của lõi (mã truy vết `M08-F07-PRINT`) vào `adm.Log` (A-67): `ObjectType` / `ObjectId` = chức năng / Folio của đơn, `DepartmentId` = khách sạn, kèm đơn, Folio và trang in ("Tất cả trang" hoặc số trang); mỗi lần chỉ XEM không ghi nhật ký. Lệnh ghi nhận in là lệnh nhẹ, không ghi sổ cái, không mang `ExpectedDate`, không lấy khoá `TimeSystem`. Máy chủ ghi nhận xong thì giao diện mới mở hộp in; ghi nhận lỗi thì KHÔNG in, hiện "Không ghi nhận được lần in, hãy thử lại" [AI đề xuất]. | BR-M08-091, A-67, A-56, INV-14 |
| R-08-07-15 | Dữ liệu cá nhân trong nhật ký (Q-62): dòng nhật ký của lần in CHỈ ghi ai in, khi nào, đơn nào, Folio nào, trang nào; KHÔNG ghi nội dung phiếu, KHÔNG ghi giá trị của sáu cột `FolioPageInfo` (tên, địa chỉ, mã số thuế, điện thoại, email, ghi chú) hay tên người đặt, vì `adm.Log` chỉ ghi thêm, không xoá, không che nên giá trị cá nhân chép vào đó sẽ nằm lại sau khi hồ sơ bị ẩn danh hoá hoặc dữ liệu hết hạn lưu. | Q-62, A-67, BR-M08-112, D32 [AI đề xuất] |
| R-08-07-16 | Số tiền của phiếu là VND nguyên đồng (không phần thập phân), ngày hiển thị dd/MM/yyyy; không có mã tiền tệ hay tỷ giá ở giai đoạn 1. | BR-M08-008, EP-07 |
| R-08-07-17 | Folio chưa có giao dịch hiệu lực nào: ô Trang chỉ có "Tất cả trang", khung xem trước hiện "Folio này chưa có giao dịch" với số còn lại 0, và nút IN PHIẾU khoá [AI đề xuất]; sổ quỹ chung (MAIN) luôn có trong danh sách Folio của đơn để người dùng chọn. | BR-M08-089, BR-M08-022 [AI đề xuất] |
| R-08-07-18 | Chức năng KHÔNG thuộc key nào (§4 của tệp luồng, "Đọc / in"): không đổi trạng thái giao dịch, không có hành động nhật ký quy trình. Quyền là thao tác chỉ xem và in, không phải key. | 16_NEW_BusinessFlow §4, A-18, E2 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất]. Thông điệp theo SRS; câu không có ở SRS đánh dấu [AI đề xuất].

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Chưa chọn Folio | FOLIO_REQUIRED | Nút IN PHIẾU khoá, khung xem trước trống kèm "Hãy chọn Folio" [AI đề xuất câu chữ] |
| Folio hoặc đơn thuộc khách sạn khác | HOTEL_MISMATCH | Từ chối ở máy chủ, không trả dữ liệu [AI đề xuất tên mã] |
| Folio, đơn hoặc trang không còn / không tồn tại | NOT_FOUND | "Dữ liệu không tồn tại"; nạp lại danh sách Folio |
| Chọn trang không có giao dịch hiệu lực hoặc trang 100 (gọi thẳng API) | PAGE_INVALID | Từ chối, không dựng phiếu [AI đề xuất tên mã] |
| Folio chưa có giao dịch hiệu lực | NO_TRANSACTION | Xem trước "Folio này chưa có giao dịch"; nút IN PHIẾU khoá [AI đề xuất] |
| Không ghi nhận được lần in (nhật ký của lõi lỗi) | PRINT_LOG_FAILED | Không mở hộp in; "Không ghi nhận được lần in, hãy thử lại" [AI đề xuất tên mã và câu chữ] |
| Trình duyệt chặn hộp thoại in | PRINT_BLOCKED | Hiện hướng dẫn cho phép hộp thoại in; không ảnh hưởng dữ liệu [AI đề xuất] |

## Phạm vi dữ liệu & quyền
- Thu ngân xem và in phiếu của Folio thuộc đơn của khách sạn đang mở, ở mọi trạng thái; không thấy khách sạn khác (A-10). Chức năng không giới hạn theo ca hay người ghi.
- Quyền theo `Controller/Action` ở SSO (A-09): chức năng không thuộc key nên tên quyền chưa có ở tệp luồng; đề xuất `Folio/ReceiptView` (xem) và `Folio/ReceiptPrint` (in, kèm ghi nhật ký) [AI đề xuất]. Mã truy vết SRS (không dùng làm tên quyền): M08-F07-VIEW, M08-F07-PRINT; nút "Thông tin khách" dùng quyền của F-08-01 (`M08-F01-EDIT_PAGE_INFO`).
- SRS ghi Lễ tân, thu ngân, kế toán đều dùng được; tệp luồng gán Thu ngân; luồng phẳng (D12) nên chưa chặn ai.
- Phiếu in có sáu cột `FolioPageInfo` (dữ liệu cá nhân nhập tay): không mở rộng quyền xem ngoài người đã được xem Folio; không có xuất file ngoài hộp thoại in của trình duyệt.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `Transaction` | SELECT | `Id`, `HotelId`, `ReservationId`, `FolioReservationRoomId`, `Page`, `DateSystem`, `ServiceId`, `ServiceName`, `Nature`, `PaymentKind`, `BillType`, `Quantity`, `Price`, `TotalDiscount`, `TotalService`, `TotalTax`, `TotalFirstTax`, `Total` — giao dịch hiệu lực (Page khác 100) của Folio và trang đã chọn; tính tổng nhóm, tổng đã thanh toán, công nợ, còn lại; không INSERT, UPDATE, DELETE |
| `TransactionItem` | SELECT | `TransactionId`, `ProductName`, `Quantity`, `Price`, `Total` — dòng chi tiết sản phẩm của giao dịch bán sản phẩm [AI đề xuất] |
| `FolioPageInfo` | SELECT | `ReservationId`, `FolioReservationRoomId`, `Page`, `ReceiverName`, `ReceiverAddress`, `ReceiverTaxCode`, `ReceiverPhone`, `ReceiverEmail`, `Note` — thông tin khách của bill đang in; chỉ đọc |
| `Reservation` | SELECT | `Id`, `HotelId`, `BookingReference`, `OrdererFullName` — đầu phiếu |
| `ReservationRoom` | SELECT | `Id`, `ReservationId`, `RoomId`, `Status`, `CheckInTime`, `CheckOutTime`, `ActualCheckInTime`, `ActualCheckOutTime` — danh sách Folio, trạng thái phòng-đơn để tô màu, giờ nhận và giờ trả của đầu phiếu |
| `Room` | SELECT | `Id`, `Code` — nhãn "FOLIO [mã] - [mã phòng hoặc MAIN]" |
| `Hotel` | SELECT | `Id`, `Name` — tên khách sạn ở đầu phiếu |
| `Service`, `ServiceType` | SELECT | `Service.ServiceTypeId`; `ServiceType.Name`, `Nature` — nhóm thân phiếu theo loại dịch vụ |
| `adm.Log` (lõi) | INSERT do lõi | một dòng thao tác mỗi lần IN (R-08-07-14, R-08-07-15), không ghi nội dung phiếu |

Bảng hoá đơn điện tử (MOD-09, nơi lập hoá đơn thay cho phiếu này) đã có ở `sql-table/` (A-74) nhưng không khai ở `tables:` vì chức năng không đọc hay ghi bảng đó (lập hoá đơn là việc của F-09-01). Chức năng không đọc ca (MOD-10), kho (MOD-12) hay hồ sơ khách (`Customer`).

## Giao diện
[dev duyệt 2026-11-21] (Q-64, theo mặc định: chấp nhận các điểm đề xuất và điểm chung ở decisions.md; A-81) Căn cứ: loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`detail-dialog` trong `fe-ui-catalog.yaml`; `ux/kinds/detail-dialog.md` mục "Chọn đúng khuôn" và "Footer theo cỡ hộp", `confirm.md`; nút in ở đầu hộp theo mẫu `g-button header-actions icon="print"` ở `fe-codegen-guide.md` mục 12a); nhãn, ô, nút và thông điệp lấy từ bảng Hành động, Trường dữ liệu và quy tắc của SRS (`04_F07_phieu-thanh-toan-folio`). **SRS chỉ mô tả bằng chữ, không có mockup** (mẫu in chi tiết còn mở, OQ-M08-015), nên bố cục hộp và trang phiếu là thiết kế mới của AI (D10). Chưa có tiền lệ dựng phiếu in trong khung FE (lõi đã gỡ `ngx-print`; iframe của `report-viewer` bị CSP chặn; mẫu có sẵn chỉ là nút `print` ở đầu hộp và tải PDF do máy chủ dựng ở `fe-patterns.md` B7-B): in bằng `window.print()` với CSS in là "chưa kiểm". Chức năng không phải danh sách nên không xét màn xem (D11).

**Màn và luồng.** M1 Hộp phiếu thanh toán Folio (`detail-dialog` `dialog-xl`, chỉ đọc) mở từ nút **IN PHIẾU** của màn Folio (F-08-01). Từ M1: nút `In phiếu` → hộp thoại in của trình duyệt (không phải màn của ứng dụng); nút `Thông tin khách` → hộp thông tin khách của bill ở F-08-01 (chỉ xem khi Folio đã đóng sổ); nút `Đóng`. Không có hộp xác nhận (chỉ đọc, không phá huỷ).

**M1 — Hộp phiếu thanh toán Folio (`dialog-xl`).** Đầu hộp (`g-dialog-header`): tiêu đề "Phiếu thanh toán Folio" và hai nút ở đầu hộp: `Thông tin khách` (phụ) và `In phiếu` (chính, icon `print`, khoá khi chưa chọn Folio, khi Folio chưa có giao dịch hoặc khi đang ghi nhận in). Hàng chọn (một hàng hai ô): *Folio** (ô chọn có ô tìm, tên "P.[số phòng] · Folio [mã]" — phòng chưa gán số thì "Chưa gán phòng · Folio [mã]", sổ quỹ chung thì "Sổ quỹ chung" — do giao diện dựng từ thẻ Folio của màn Folio, KHÔNG hiện nhãn "FOLIO [mã] - [mã phòng hoặc MAIN]" máy chủ trả kèm; chọn sẵn Folio đang xem khi mở từ màn Folio — Folio decisions #87c, #91; chưa chọn thì khung xem trước hiện "Hãy chọn Folio") và *Trang* ("Tất cả trang" mặc định, kèm các trang có giao dịch hiệu lực; đổi Folio thì về "Tất cả trang"). Khung xem trước (chỉ đọc, cuộn trong hộp, dựng như trang giấy A4 dọc trên nền trắng): tên phiếu "PHIẾU THANH TOÁN FOLIO" và dòng "Phiếu này không có giá trị hoá đơn"; đầu phiếu (tên khách sạn, mã đặt phòng, người đặt, Folio và phòng, giờ nhận và trả, trang, ngày giờ in); khối thông tin khách của bill (chỉ khi có; sáu dòng nhãn và giá trị); thân phiếu theo từng nhóm loại dịch vụ (bảng: Ngày · Dịch vụ · SL · Giá · Chiết khấu · Phí · Thuế · Thành tiền, tổng nhóm ở cuối nhóm); cuối phiếu bốn dòng "Tổng tiền dịch vụ · Tổng đã thanh toán · Công nợ đối tác · Còn lại". "Tất cả trang" lặp từng trang (mỗi trang một khối thông tin khách riêng) rồi một khối tổng cộng, ngắt trang khi in giữa các trang bill. Footer có nút `Đóng` (hộp `xl` kiểu trang có footer "Đóng"). Rỗng: "Hãy chọn Folio" hoặc "Folio này chưa có giao dịch"; lỗi tải: "Thử lại". Thông báo lỗi ghi nhận in hiện `g-note` tông lỗi ở đầu thân hộp.

**Hình phác (M1).**
```
 Phiếu thanh toán Folio                                     [Thông tin khách] [In phiếu]
 Folio* [ P.101 · Folio 101 v ]      Trang [ Tất cả trang v ]
 ┌───────────────────────────────────────────────────────────────┐
 │            PHIẾU THANH TOÁN FOLIO                             │
 │       Phiếu này không có giá trị hoá đơn                      │
 │ Khách sạn: Sunrise   Đặt phòng: BK-2026-00123   Người đặt: ...│
 │ P.101 · Folio 101  Nhận 14:00 12/11   Trả 12:00 14/11  Trang 1│
 │ Khách: Công ty ABC · MST 0301234567 · ...    (chỉ khi có)     │
 │ Tiền phòng                                                    │
 │  12/11 Tiền phòng đêm  1  1,000,000  ...  1,155,000           │
 │ Tổng tiền dịch vụ 1,155,000   Đã thanh toán 750,000           │
 │ Công nợ đối tác 205,000       Còn lại 200,000                 │
 └───────────────────────────────────────────────────────────────┘
                                                            [Đóng]
```

**Điểm cần dev quyết**
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-08-07-1 | M1 là `detail-dialog` `dialog-xl` chỉ đọc có hai ô chọn ở đầu thân, nút `In phiếu` và `Thông tin khách` ở đầu hộp (mẫu `header-actions`), footer "Đóng" (hộp `xl` có footer) | `form-dialog` `dialog-lg` chỉ có hai ô và nút In: gọn nhưng khung xem trước hẹp, khó đối chiếu phiếu dài; hoặc màn riêng toàn trang (mất ngữ cảnh màn Folio) |
| UI-08-07-2 | Cơ chế in: dựng khung xem trước HTML trong hộp và in bằng hộp thoại in của trình duyệt (`window.print()` kèm CSS in), đúng SRS BR-M08-092 (có thể lưu PDF từ hộp in). Khung FE chưa có tiền lệ phiếu in, `ngx-print` đã gỡ: "chưa kiểm" [OQ-M08-015] | Máy chủ dựng PDF và tải về theo mẫu B7-B (`report-artifacts`): mẫu in ổn định, kiểm soát khổ giấy, nhưng ngoài SRS và cần endpoint dựng PDF; hoặc in qua iframe (bị CSP chặn, không dùng được) |
| UI-08-07-3 | Bấm `In phiếu` gọi lệnh ghi nhận lần in rồi MỚI mở hộp in; ghi nhận lỗi thì không in (R-08-07-14), vì in phiếu có dữ liệu cá nhân cần dấu vết đầy đủ | Ghi nhận nền không chặn in: người dùng không bị kẹt khi lõi lỗi nhưng có thể in mà không có nhật ký |
| UI-08-07-4 | Mẫu in: khổ A4 dọc, một cột, đầu phiếu theo khách sạn đang chọn (tên, địa chỉ, MST, điện thoại, email, tên công ty, logo nếu có; A-226); tên phiếu và dòng "Phiếu này không có giá trị hoá đơn" nằm giữa đầu trang (nội dung theo R-08-07-6…9) | Thêm logo và địa chỉ khách sạn từ `Hotel` và tuỳ chọn khổ K80 cho máy in nhiệt: cần quyết ở OQ-M08-015 |
| UI-08-07-5 | "Tất cả trang" hiện một phiếu dài, mỗi trang bill một khối riêng và ngắt trang khi in, tổng cộng ở cuối | Hiện từng trang trên một tab của hộp rồi in từng tab: thêm thao tác, SRS nói "in mỗi trang một phần riêng rồi tổng cộng" |
| UI-08-07-6 | Hộp mở từ màn Folio với Folio + Trang đang xem CHỌN SẴN (vẫn đổi được; trang không có giao dịch hiệu lực / trang HUỶ ⇒ "Tất cả trang"; Folio không có trong phiếu ⇒ để trống) và xem trước hiện ngay — dev chốt 2026-12-24 (Folio decisions #87c, D1c). Sửa theo mã hiện tại: bản đầu của mục này để trống ô Folio theo chữ SRS | Để trống ô Folio (đúng chữ SRS: mặc định chưa chọn, nút In khoá), người dùng tự chọn: ít nguy cơ in nhầm Folio nhưng thêm thao tác mỗi lần mở |
| UI-08-07-7 | Nút `Thông tin khách` mở hộp của F-08-01 cho bill đang xem; khoá khi Trang là "Tất cả trang" (phải chọn một trang cụ thể), và hộp đó chỉ xem khi Folio của bill đã đóng sổ | Sửa thông tin khách ngay trong phiếu: ngoài SRS, phiếu thành màn ghi |
| UI-08-07-8 | Phiếu KHÔNG có số giấy tờ của khách và không có Xuất Excel; thành tiền giữ dấu của `Total` (thanh toán âm); dòng chi tiết sản phẩm thụt vào dưới dòng cha | Thêm cột số giấy tờ nhập tay ở `FolioPageInfo` (OQ-M08-062); hiện thanh toán là số dương trong nhóm "Thanh toán" cho dễ đọc nhưng lệch công thức `Balance` |
| UI-08-07-9 | Folio chưa có giao dịch: xem trước hiện "Folio này chưa có giao dịch", nút `In phiếu` khoá | Cho in phiếu rỗng (số còn lại 0): vô ích nhưng không bất ngờ cho người quen bản cũ |

## Còn mở
- Giao diện: dev đã duyệt theo mặc định ngày 2026-11-21 (A-81); chín điểm ở bảng "Điểm cần dev quyết" áp mặc định cho tới khi duyệt.
- **OQ-M08-015** (SRS còn mở): cơ chế in và mẫu in Phiếu thanh toán Folio (cửa sổ in của trình duyệt hay xuất PDF; bố cục, khổ giấy, logo). Đang dùng mặc định của SRS: xem trước trong hộp thoại, in bằng hộp thoại in của trình duyệt (có thể lưu PDF); mẫu theo nội dung ở R-08-07-6…9; khổ A4 dọc, không logo [AI đề xuất].
- **OQ-M08-025** (chờ kế toán thuế, KT-10): phiếu thu và phiếu chi tiền mặt có số liên tục — dùng phiếu của hệ thống hay của phần mềm kế toán ngoài. Đang dùng mặc định: chưa làm, dùng Phiếu thanh toán Folio (không giá trị hoá đơn).
- **OQ-M08-026** (chờ pháp chế, PC-11): `FolioPageInfo` là bản sao dữ liệu cá nhân không có khoá khách — thời hạn lưu, có che khi ẩn danh hoá khách không, nhật ký giữ giá trị cũ. Chức năng chỉ đọc và in dữ liệu này; mặc định của SRS: giữ theo thời hạn lưu của đơn, ẩn danh hoá bằng chức năng xoá thông tin khách của bill theo đơn (thuộc F-08-01).
- **OQ-M08-062** (SRS còn mở): theo D90 số giấy tờ lưu nguyên văn ở màn của MOD-03 nhưng phiếu và `FolioPageInfo` vẫn không có số giấy tờ vì là phạm vi nội dung của phiếu. Mặc định: không thêm; nếu muốn in số giấy tờ thì thêm cột nhập tay `ReceiverIdCard` (≤ 50 ký tự, nguyên văn) vào `FolioPageInfo` và một dòng vào phiếu, không đọc từ hồ sơ khách. `FolioPageInfo.sql` hiện chưa có cột này.
- Nhật ký lần in: SRS nói "core ghi nhật ký thao tác theo mã `M08-F07-PRINT`"; theo A-67 ghi vào `adm.Log` và theo A-81 không ghi giá trị cá nhân (R-08-07-14, R-08-07-15) [AI đề xuất]; việc lệnh ghi nhận in chạy TRƯỚC khi mở hộp in (và chặn in khi lõi lỗi) là thiết kế của AI, chờ dev ở UI-08-07-3.
- Tên quyền `Folio/ReceiptView`, `Folio/ReceiptPrint` là đề xuất của AI vì §4 của tệp luồng không ghi quyền cho chức năng không đổi trạng thái; chốt ở GĐ 6.
- Tác nhân: SRS ghi Lễ tân, thu ngân, kế toán; tệp luồng §4 gán Thu ngân; theo tệp luồng.
