---
id: F-08-07
name: Phiếu thanh toán Folio
module: FolioLedger
module_no: 8
actor: THU_NGAN — Thu ngân
trang_thai: chot
ma: da-sinh
sources: [16_NEW_BusinessFlow §4, doc/modules/MOD-08_giao-dich-folio/04_F07_phieu-thanh-toan-folio.md, doc/modules/MOD-08_giao-dich-folio/01_quy-tac-chung.md, doc/modules/MOD-08_giao-dich-folio/05_du-lieu.md, doc/modules/MOD-08_giao-dich-folio/07_nghiem-thu_F07.md, A-09, A-10, A-55, A-60, A-67, A-70, Q-62, Q-63, Q-64, OQ-M08-015, OQ-M08-025, OQ-M08-026, OQ-M08-062, DC-03, GAP-33, INV-14, KT-10, D37, D90, BR-M08-001, BR-M08-004, BR-M08-008, BR-M08-088, BR-M08-089, BR-M08-090, BR-M08-091, BR-M08-092, BR-M08-112, BR-M08-114]
tables:
  - sql-table/Transaction.sql | chi-doc
  - sql-table/TransactionItem.sql | chi-doc
  - sql-table/FolioPageInfo.sql | chi-doc
  - sql-table/Reservation.sql | chi-doc
  - sql-table/ReservationRoom.sql | chi-doc
  - sql-table/Room.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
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
3. Hệ thống dựng khung xem trước theo nội dung phiếu: đầu phiếu, thông tin khách của bill (nếu có), bảng "Dịch vụ đã sử dụng", bảng "Thanh toán", phần tổng và câu ghi phí / thuế. Nội dung và con số giống hệt bản in, mọi con số đều dương (R-08-07-8, R-08-07-9). "Tất cả trang" xếp dòng theo từng trang trong hai bảng, kèm thông tin khách riêng của từng trang, rồi tổng cộng. Số liệu là bản đọc lúc xem.

**In phiếu** (M08-F07-PRINT)
4. Người dùng bấm IN PHIẾU trong hộp thoại: giao diện gửi lệnh ghi nhận lần in; máy chủ ghi một dòng nhật ký thao tác vào `adm.Log`.
5. Ghi nhận xong, giao diện mở hộp thoại in của trình duyệt với đúng phiếu đang xem trước (có thể lưu thành PDF từ hộp thoại này). Không ghi nhận được thì không mở hộp in, hiện thông báo lỗi.
6. Người dùng đóng hộp thoại: không đổi dữ liệu. Nút "Thông tin khách" mở hộp nhập thông tin khách của bill đang xem ở F-08-01 (chỉ xem khi Folio của bill đã đóng sổ).

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-08-07-1 | Mọi thao tác chỉ xử lý khách sạn đang mở; Folio và đơn của phiếu phải cùng `HotelId` với khách sạn của lệnh, máy chủ từ chối khi khác (kể cả gọi thẳng API). | BR-M08-001, A-10 |
| R-08-07-2 | Chức năng CHỈ ĐỌC: không ghi, không sửa và không xoá `Transaction`, `TransactionItem` hay `FolioPageInfo`; số liệu của phiếu là bản đọc lúc xem hoặc lúc in, không chốt số. Việc ghi duy nhất là dòng nhật ký thao tác của lần in (R-08-07-14). | BR-M08-091, BR-M08-002 |
| R-08-07-3 | Phiếu KHÔNG phải hoá đơn: tên phiếu "PHIẾU THANH TOÁN" kèm dòng "Phiếu này không có giá trị hoá đơn"; KHÔNG có mẫu số, ký hiệu hay số hoá đơn; nhãn "In hoá đơn" và "BILL PRINT" của bản cũ bỏ. Hoá đơn điện tử do MOD-09 lập. **[SỬA 2026-12-28, dev duyệt]** bỏ chữ "FOLIO" ở tên phiếu: phiếu đưa cho khách nên không mang chữ nội bộ (hộp thoại và nút của màn Folio giữ tên cũ). | BR-M08-088, GAP-33; Folio decisions #102 |
| R-08-07-4 | Phải chọn Folio trước khi xem hoặc in. Ô Trang gồm "Tất cả trang" cùng các trang có giao dịch hiệu lực của Folio đã chọn (KHÔNG có trang 100); đổi Folio thì ô Trang về "Tất cả trang". Ô Folio hiện "FOLIO [mã] - [mã phòng hoặc MAIN]", tô màu theo trạng thái phòng-đơn; sổ quỹ chung (`FolioReservationRoomId` trống) là MAIN. | BR-M08-089, BR-M08-022 |
| R-08-07-5 | Phiếu in được cho Folio ở mọi trạng thái, kể cả đã đóng sổ (phòng-đơn Checkout, Cancel, NoShow hoặc đơn hoàn tất); không có điều kiện chặn theo trạng thái. | BR-M08-091, BR-M08-006 |
| R-08-07-6 | Đầu phiếu gồm: đầu trang của khách sạn đang chọn (R-08-07-11), dòng phụ dưới tên phiếu "Phiếu này không có giá trị hoá đơn · In lúc [ngày giờ]", rồi khung thông tin theo thứ tự CỐ ĐỊNH "Khách hàng · Mã đặt phòng · Phòng · Nhận phòng – Trả phòng"; chỉ hiển thị. Hai giờ nhận / trả nằm chung một ô, sổ quỹ chung không có cả hai thì ghi một dấu "—". "Khách hàng" = tên người nhận đã nhập của bill khi in MỘT trang, chưa nhập thì là người đặt; khi khác người đặt thì thêm dòng "Người đặt". "Phòng" = số phòng; sổ quỹ chung ghi "Chung cho cả đơn", phòng-đơn chưa gán số ghi "Chưa xếp phòng". Dòng "Trang" chỉ in khi chọn MỘT trang mà Folio còn trang khác. **[SỬA 2026-12-28, dev duyệt]** bỏ mã Folio, chữ "Tất cả trang" và dòng tên khách sạn lặp lại đầu trang. **[SỬA 2026-12-31, dev «cho gọn một trang»]** khung thông tin từ sáu còn bốn mục để bill ngắn không sang trang hai chỉ có ô ký; không giảm cỡ chữ. | BR-M08-090; Folio decisions #102, #111 |
| R-08-07-7 | Thông tin khách của bill (`FolioPageInfo`: tên người nhận, địa chỉ, mã số thuế, điện thoại, email, ghi chú; sáu cột nhập tay) in ngay dưới đầu phiếu khi bill đã có thông tin. Bill chưa nhập thì KHÔNG in phần này; in lại tự điền thông tin đã lưu, không nhập lại. In MỘT trang thì tên người nhận nằm ở dòng "Khách hàng" (R-08-07-6), không lặp lại. "Tất cả trang" xếp dòng của từng trang dưới tên trang, thông tin khách của trang nào ghi rõ "(trang n)", rồi tổng cộng. | BR-M08-090, BR-M08-112, D37 |
| R-08-07-8 | **[SỬA 2026-12-28, dev duyệt]** Phiếu đưa cho khách KHÔNG có con số âm nào: ý nghĩa nằm ở TÊN dòng hoặc cột, không nằm ở dấu; màn Folio cho quản lý giữ nguyên dấu của sổ. Dòng lấy từ giao dịch HIỆU LỰC (không ở trang 100, nên cặp giao dịch huỷ không in) của Folio và trang đã chọn, chia hai bảng, mỗi bảng xếp theo ngày hệ thống rồi mã giao dịch, KHÔNG nhóm theo loại dịch vụ, KHÔNG dòng "Tổng nhóm". (1) "Dịch vụ đã sử dụng" (Ngày · Dịch vụ · SL · Đơn giá · Chiết khấu · Thành tiền): dòng doanh thu có tiền dương, kèm dòng sản phẩm thụt vào; cột "Chiết khấu" chỉ hiện khi có dòng được chiết khấu. (2) "Thanh toán" (Ngày · Hình thức thanh toán · Số tiền · Hoàn lại khách): thanh toán, đặt cọc, công nợ đối tác ghi số dương ở "Số tiền"; hoàn tiền ghi ở "Hoàn lại khách", cột này chỉ hiện khi có và đổi tên thành "Hoàn / huỷ" khi trong cột có dòng "Huỷ …" (khoản bị huỷ không phải tiền trao cho khách). (3) Giảm giá toàn đơn và đền bù KHÔNG thành dòng của bảng, cộng vào dòng "Giảm giá" của phần tổng. (4) Dòng điều chỉnh (`ReferentType` Edit) cùng trang với dòng gốc thì GỘP vào dòng gốc: giảm trọn số lượng ⇒ bớt số lượng; giảm một phần tiền ⇒ giữ số lượng và đơn giá, phần giảm vào cột "Chiết khấu" (giá chưa gồm phí và thuế thì là phần giảm trước phí, thuế); dịch vụ theo sản phẩm ⇒ bớt từng sản phẩm; gộp còn 0 thì không in (dòng miễn phí vốn đã 0 đồng vẫn in vì khách có dùng). Dòng gốc không cùng trang ⇒ phần giảm doanh thu cộng vào dòng "Điều chỉnh giảm" của phần tổng; đảo khoản thu / công nợ thành dòng "Huỷ khoản thu: …" / "Huỷ ghi nợ công ty: …" ở cột "Hoàn / huỷ", đảo khoản hoàn thành "Huỷ khoản hoàn: …" ở cột "Số tiền". Phí và thuế KHÔNG thành cột: cuối phiếu ghi "Thành tiền đã gồm phí phục vụ [M] và thuế [M]." (vế bằng 0 thì bỏ, cả hai bằng 0 thì không in câu này). | BR-M08-090, BR-M08-009, DC-03; Folio decisions #102 |
| R-08-07-9 | **[SỬA 2026-12-28, dev duyệt — thay cách in số có dấu của 2026-12-11]** Phần tổng của phạm vi in (một bill hoặc "Tất cả trang" của Folio, không có trang 100), đọc từ trên xuống, dòng bằng 0 thì ẩn, trừ "Còn phải trả": "Tiền dịch vụ" (tổng Thành tiền của bảng dịch vụ) · "Giảm giá" · "Điều chỉnh giảm" · **"Phải thanh toán"** (= Tiền dịch vụ − Giảm giá − Điều chỉnh giảm = tổng `Total` Revenue) · "Khách đã trả" (Thanh toán + Đặt cọc, KHÔNG gồm công nợ) · "Đã hoàn lại khách" (có dòng "Huỷ khoản thu" thì ghi "Đã hoàn / huỷ khoản thu") · "Công ty trả sau" (công nợ đối tác, KHÔNG cộng vào "Khách đã trả") · **"Còn phải trả"** (= Phải thanh toán − Khách đã trả + Đã hoàn − Công ty trả sau = tổng `Total` của phạm vi in). Số nào ra âm thì ĐỔI NHÃN, không in dấu trừ: "Phải thanh toán" ⇒ "Khách sạn phải hoàn khách", "Còn phải trả" ⇒ "Khách sạn còn phải hoàn khách", "Công ty trả sau" ⇒ "Giảm khoản công ty trả sau". Tiền tính bằng MỘT hàm `MoneyOf` (R-08-03-13). "Tất cả trang" có từ hai trang: cuối mỗi trang ở bảng dịch vụ có dòng giảm giá (nếu có) và "Phải thanh toán (trang n)", ở bảng thanh toán có "Còn phải trả (trang n)". Ví dụ Revenue 1.155.000, Payment 600.000, Deposit 200.000, Refund 50.000, Receivable 205.000: Tiền dịch vụ 1.155.000 · Phải thanh toán 1.155.000 · Khách đã trả 800.000 · Đã hoàn lại khách 50.000 · Công ty trả sau 205.000 · Còn phải trả 200.000. | BR-M08-090, BR-M08-004, DC-03, KT-10, D89; Folio decisions #76, #102 |
| R-08-07-10 | Phiếu KHÔNG in số giấy tờ của khách: nội dung phiếu chỉ gồm đầu phiếu, sáu cột nhập tay của `FolioPageInfo` (không có cột số giấy tờ) và giao dịch; đây là phạm vi nội dung của phiếu, không phải che số giấy tờ. Chức năng KHÔNG đọc hồ sơ khách (`Customer`, VW-18). D90 không đòi thêm số giấy tờ vào phiếu; nếu người dùng muốn in thì thêm một cột nhập tay ở `FolioPageInfo`, không đọc từ hồ sơ khách (OQ-M08-062, đang chờ). | BR-M08-091, BR-M08-112, D90, OQ-M08-062 |
| R-08-07-11 | Hộp thoại dựng phiếu thành trang xem trước; nút IN PHIẾU in trang đó bằng hộp thoại in của trình duyệt (có thể lưu thành PDF từ hộp thoại này). Bố cục, khổ giấy, logo của mẫu in chưa chốt; mặc định đang dùng: mẫu theo nội dung của R-08-07-6…9, khổ A4 dọc, không logo [AI đề xuất] (OQ-M08-015). **Cập nhật 2026-12-24 (A-226):** bản in là PDF qua Report Service (vị trí in `folio-phieu-thanh-toan`: khách sạn có bản riêng đang dùng thì in bản đó); đầu phiếu lấy từ khách sạn ĐANG CHỌN (tên hoặc «tiêu đề công ty 1 / 2» của F-02-01, địa chỉ, mã số thuế, điện thoại, email, tên công ty, logo nếu có — cùng nguồn với mọi bản in của PMS) và nhận «Đầu trang dùng chung» khi khách sạn đã phát hành. **Cập nhật 2026-12-28:** cuối phiếu có hai ô ký "Khách hàng" và "Thu ngân". Bố cục riêng của khách sạn ghi CỨNG nhãn dòng thông tin, tên cột và nhãn dòng tổng theo dữ liệu mẫu, nên phiếu có dòng tổng hay dòng thông tin khác mẫu (giảm giá, hoàn tiền, công nợ, thông tin khách…) thì in bằng mẫu gốc, không đổ số vào nhãn khác. Mã mẫu của phiếu mới là `phieu-thanh-toan-khach`: bố cục riêng thiết kế trên phiếu cũ (mã `phieu-thanh-toan`) không được áp nữa, khách sạn thiết kế lại từ phiếu mẫu mới. | BR-M08-092, OQ-M08-015 |
| R-08-07-12 | Phiếu thu hoặc phiếu chi tiền mặt có số liên tục theo chế độ kế toán chưa làm: dùng Phiếu thanh toán Folio (không giá trị hoá đơn) thay thế; chờ kế toán thuế quyết định dùng phiếu của hệ thống hay của phần mềm kế toán ngoài (OQ-M08-025, KT-10). | BR-M08-090, OQ-M08-025, KT-10 |
| R-08-07-13 | Thông tin khách của bill là bản sao dữ liệu cá nhân không có khoá khách; phạm vi lưu, việc che khi ẩn danh hoá và nhật ký giữ giá trị cũ còn chờ pháp chế (OQ-M08-026). Phiếu chỉ ĐỌC dữ liệu này; nút "Thông tin khách" điều hướng sang F-08-01 (mã quyền sửa `M08-F01-EDIT_PAGE_INFO`) và CHỈ XEM khi Folio của bill đã đóng sổ. Chức năng KHÔNG sửa, không xoá và không chuyển `FolioPageInfo`. | BR-M08-112, BR-M08-114, BR-M08-006, D37, OQ-M08-026 |
| R-08-07-14 | Mỗi lần IN (nút IN PHIẾU) sinh MỘT dòng nhật ký thao tác của lõi (mã truy vết `M08-F07-PRINT`) vào `adm.Log` (A-67): `ObjectType` / `ObjectId` = chức năng / Folio của đơn, `DepartmentId` = khách sạn, kèm đơn, Folio và trang in ("Tất cả trang" hoặc số trang); mỗi lần chỉ XEM không ghi nhật ký. Lệnh ghi nhận in là lệnh nhẹ, không ghi sổ cái, không mang `ExpectedDate`, không lấy khoá `TimeSystem`. Máy chủ ghi nhận xong thì giao diện mới mở hộp in; ghi nhận lỗi thì KHÔNG in, hiện "Không ghi nhận được lần in, hãy thử lại" [AI đề xuất]. | BR-M08-091, A-67, A-56, INV-14 |
| R-08-07-15 | Dữ liệu cá nhân trong nhật ký (Q-62): dòng nhật ký của lần in CHỈ ghi ai in, khi nào, đơn nào, Folio nào, trang nào; KHÔNG ghi nội dung phiếu, KHÔNG ghi giá trị của sáu cột `FolioPageInfo` (tên, địa chỉ, mã số thuế, điện thoại, email, ghi chú) hay tên người đặt, vì `adm.Log` chỉ ghi thêm, không xoá, không che nên giá trị cá nhân chép vào đó sẽ nằm lại sau khi hồ sơ bị ẩn danh hoá hoặc dữ liệu hết hạn lưu. | Q-62, A-67, BR-M08-112, D32 [AI đề xuất] |
| R-08-07-16 | Số tiền của phiếu là VND nguyên đồng (không phần thập phân), ngày hiển thị dd/MM/yyyy; không có mã tiền tệ hay tỷ giá ở giai đoạn 1. | BR-M08-008, EP-07 |
| R-08-07-17 | Folio chưa có giao dịch hiệu lực nào: ô Trang chỉ có "Tất cả trang", khung xem trước chỉ hiện "Folio này chưa có giao dịch" (không bảng, không phần tổng), và nút IN PHIẾU khoá [AI đề xuất]; sổ quỹ chung (MAIN) luôn có trong danh sách Folio của đơn để người dùng chọn. | BR-M08-089, BR-M08-022 [AI đề xuất] |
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
| `Transaction` | SELECT | `Id`, `HotelId`, `ReservationId`, `FolioReservationRoomId`, `Page`, `DateSystem`, `ServiceId`, `ServiceName`, `Nature`, `PaymentKind`, `BillType`, `Quantity`, `Price`, `TotalDiscount`, `TotalService`, `TotalTax`, `TotalFirstTax`, `Total`, `IsDiscountTrans`, `BindingCode`, `ReferentId`, `ReferentType` — giao dịch hiệu lực (Page khác 100) của Folio và trang đã chọn; chia hai bảng, gộp dòng điều chỉnh, tính phần tổng; không INSERT, UPDATE, DELETE |
| `TransactionItem` | SELECT | `TransactionId`, `ProductId`, `ProductName`, `Quantity`, `Price`, `Total` — dòng chi tiết sản phẩm của giao dịch bán sản phẩm [AI đề xuất] |
| `FolioPageInfo` | SELECT | `ReservationId`, `FolioReservationRoomId`, `Page`, `ReceiverName`, `ReceiverAddress`, `ReceiverTaxCode`, `ReceiverPhone`, `ReceiverEmail`, `Note` — thông tin khách của bill đang in; chỉ đọc |
| `Reservation` | SELECT | `Id`, `HotelId`, `BookingReference`, `OrdererFullName` — đầu phiếu |
| `ReservationRoom` | SELECT | `Id`, `ReservationId`, `RoomId`, `Status`, `CheckInTime`, `CheckOutTime`, `ActualCheckInTime`, `ActualCheckOutTime` — danh sách Folio, trạng thái phòng-đơn để tô màu, giờ nhận và giờ trả của đầu phiếu |
| `Room` | SELECT | `Id`, `Code` — nhãn "FOLIO [mã] - [mã phòng hoặc MAIN]" |
| `Hotel` | SELECT | `Id`, `Name` — tên khách sạn ở đầu phiếu |
| `adm.Log` (lõi) | INSERT do lõi | một dòng thao tác mỗi lần IN (R-08-07-14, R-08-07-15), không ghi nội dung phiếu |

Bảng hoá đơn điện tử (MOD-09, nơi lập hoá đơn thay cho phiếu này) đã có ở `sql-table/` (A-74) nhưng không khai ở `tables:` vì chức năng không đọc hay ghi bảng đó (lập hoá đơn là việc của F-09-01). Chức năng không đọc ca (MOD-10), kho (MOD-12) hay hồ sơ khách (`Customer`).

## Giao diện
[dev duyệt 2026-11-21] (Q-64, theo mặc định: chấp nhận các điểm đề xuất và điểm chung ở decisions.md; A-81) Căn cứ: loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`detail-dialog` trong `fe-ui-catalog.yaml`; `ux/kinds/detail-dialog.md` mục "Chọn đúng khuôn" và "Footer theo cỡ hộp", `confirm.md`; nút in ở đầu hộp theo mẫu `g-button header-actions icon="print"` ở `fe-codegen-guide.md` mục 12a); nhãn, ô, nút và thông điệp lấy từ bảng Hành động, Trường dữ liệu và quy tắc của SRS (`04_F07_phieu-thanh-toan-folio`). **SRS chỉ mô tả bằng chữ, không có mockup** (mẫu in chi tiết còn mở, OQ-M08-015), nên bố cục hộp và trang phiếu là thiết kế mới của AI (D10). Chưa có tiền lệ dựng phiếu in trong khung FE (lõi đã gỡ `ngx-print`; iframe của `report-viewer` bị CSP chặn; mẫu có sẵn chỉ là nút `print` ở đầu hộp và tải PDF do máy chủ dựng ở `fe-patterns.md` B7-B): in bằng `window.print()` với CSS in là "chưa kiểm". Chức năng không phải danh sách nên không xét màn xem (D11).

**Màn và luồng.** M1 Hộp phiếu thanh toán Folio (`detail-dialog` `dialog-xl`, chỉ đọc) mở từ nút **IN PHIẾU** của màn Folio (F-08-01). Từ M1: nút `In phiếu` → hộp thoại in của trình duyệt (không phải màn của ứng dụng); nút `Thông tin khách` → hộp thông tin khách của bill ở F-08-01 (chỉ xem khi Folio đã đóng sổ); nút `Đóng`. Không có hộp xác nhận (chỉ đọc, không phá huỷ).

**M1 — Hộp phiếu thanh toán Folio (`dialog-xl`).** Đầu hộp (`g-dialog-header`): tiêu đề "Phiếu thanh toán Folio" và hai nút ở đầu hộp: `Thông tin khách` (phụ) và `In phiếu` (chính, icon `print`, khoá khi chưa chọn Folio, khi Folio chưa có giao dịch hoặc khi đang ghi nhận in). Hàng chọn (một hàng hai ô): *Folio** (ô chọn có ô tìm, tên "P.[số phòng] · Folio [mã]" — phòng chưa gán số thì "Chưa gán phòng · Folio [mã]", sổ quỹ chung thì "Sổ quỹ chung" — do giao diện dựng từ thẻ Folio của màn Folio, KHÔNG hiện nhãn "FOLIO [mã] - [mã phòng hoặc MAIN]" máy chủ trả kèm; chọn sẵn Folio đang xem khi mở từ màn Folio — Folio decisions #87c, #91; chưa chọn thì khung xem trước hiện "Hãy chọn Folio") và *Trang* ("Tất cả trang" mặc định, kèm các trang có giao dịch hiệu lực; đổi Folio thì về "Tất cả trang"). Khung xem trước (chỉ đọc, cuộn trong hộp, dựng như trang giấy A4 dọc trên nền trắng): (sửa 2026-12-28, khớp bản in) tên khách sạn, tên phiếu "PHIẾU THANH TOÁN" và dòng "Phiếu này không có giá trị hoá đơn · In lúc …"; khung thông tin (khách hàng, mã đặt phòng, phòng, nhận phòng – trả phòng, rồi thông tin khách của bill khi có); bảng "Dịch vụ đã sử dụng" (Ngày · Dịch vụ · SL · Đơn giá · Thành tiền, thêm Chiết khấu khi có); bảng "Thanh toán" (Ngày · Hình thức thanh toán · Số tiền, thêm Hoàn lại khách khi có); phần tổng sát lề phải theo R-08-07-9; câu ghi phí / thuế; hai ô ký "Khách hàng" và "Thu ngân". Không con số nào mang dấu trừ. "Tất cả trang" có từ hai trang: tên trang là dòng đậm trong hai bảng, cuối trang có số của trang, rồi phần tổng chung. Footer có nút `Đóng` (hộp `xl` kiểu trang có footer "Đóng"). Rỗng: "Hãy chọn Folio" hoặc "Folio này chưa có giao dịch"; lỗi tải: "Thử lại". Thông báo lỗi ghi nhận in hiện `g-note` tông lỗi ở đầu thân hộp.

**Hình phác (M1).**
```
 Phiếu thanh toán Folio                                     [Thông tin khách] [In phiếu]
 Folio* [ P.101 · Folio 101 v ]      Trang [ Tất cả trang v ]
 ┌───────────────────────────────────────────────────────────────┐
 │                     PHIẾU THANH TOÁN                          │
 │  Phiếu này không có giá trị hoá đơn · In lúc 14/11/2026 11:50 │
 │ Khách hàng: Công ty ABC          Mã đặt phòng: BK-2026-00123  │
 │ Phòng: 101                       Nhận phòng – Trả phòng:      │
 │                          12/11/2026 14:00 – 14/11/2026 12:00  │
 │ Dịch vụ đã sử dụng                                            │
 │  12/11/2026  Tiền phòng đêm   1   1.155.000        1.155.000  │
 │ Thanh toán                       Số tiền    Hoàn lại khách    │
 │  12/11/2026  Đặt cọc             200.000                      │
 │  14/11/2026  Tiền mặt            600.000                      │
 │  14/11/2026  Hoàn tiền mặt                          50.000    │
 │                               Tiền dịch vụ         1.155.000  │
 │                               Phải thanh toán      1.155.000  │
 │                               Khách đã trả           800.000  │
 │                               Đã hoàn lại khách       50.000  │
 │                               Còn phải trả           405.000  │
 │ Thành tiền đã gồm thuế 105.000.                               │
 │          Khách hàng                       Thu ngân            │
 │     (Ký, ghi rõ họ tên)              (Ký, ghi rõ họ tên)      │
 └───────────────────────────────────────────────────────────────┘
                                                            [Đóng]
```

**Điểm cần dev quyết**
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-08-07-1 | M1 là `detail-dialog` `dialog-xl` chỉ đọc có hai ô chọn ở đầu thân, nút `In phiếu` và `Thông tin khách` ở đầu hộp (mẫu `header-actions`), footer "Đóng" (hộp `xl` có footer) | `form-dialog` `dialog-lg` chỉ có hai ô và nút In: gọn nhưng khung xem trước hẹp, khó đối chiếu phiếu dài; hoặc màn riêng toàn trang (mất ngữ cảnh màn Folio) |
| UI-08-07-2 | Cơ chế in: dựng khung xem trước HTML trong hộp và in bằng hộp thoại in của trình duyệt (`window.print()` kèm CSS in), đúng SRS BR-M08-092 (có thể lưu PDF từ hộp in). Khung FE chưa có tiền lệ phiếu in, `ngx-print` đã gỡ: "chưa kiểm" [OQ-M08-015] | Máy chủ dựng PDF và tải về theo mẫu B7-B (`report-artifacts`): mẫu in ổn định, kiểm soát khổ giấy, nhưng ngoài SRS và cần endpoint dựng PDF; hoặc in qua iframe (bị CSP chặn, không dùng được) |
| UI-08-07-3 | Bấm `In phiếu` gọi lệnh ghi nhận lần in rồi MỚI mở hộp in; ghi nhận lỗi thì không in (R-08-07-14), vì in phiếu có dữ liệu cá nhân cần dấu vết đầy đủ | Ghi nhận nền không chặn in: người dùng không bị kẹt khi lõi lỗi nhưng có thể in mà không có nhật ký |
| UI-08-07-4 | Mẫu in: khổ A4 dọc, một cột, đầu phiếu theo khách sạn đang chọn (tên, địa chỉ, MST, điện thoại, email, tên công ty, logo nếu có; A-226); tên phiếu và dòng "Phiếu này không có giá trị hoá đơn · In lúc …" nằm giữa đầu trang (nội dung theo R-08-07-6…9) | Thêm logo và địa chỉ khách sạn từ `Hotel` và tuỳ chọn khổ K80 cho máy in nhiệt: cần quyết ở OQ-M08-015 |
| UI-08-07-5 | "Tất cả trang" hiện một phiếu dài, mỗi trang bill một khối riêng và ngắt trang khi in, tổng cộng ở cuối | Hiện từng trang trên một tab của hộp rồi in từng tab: thêm thao tác, SRS nói "in mỗi trang một phần riêng rồi tổng cộng" |
| UI-08-07-6 | Hộp mở từ màn Folio với Folio + Trang đang xem CHỌN SẴN (vẫn đổi được; trang không có giao dịch hiệu lực / trang HUỶ ⇒ "Tất cả trang"; Folio không có trong phiếu ⇒ để trống) và xem trước hiện ngay — dev chốt 2026-12-24 (Folio decisions #87c, D1c). Sửa theo mã hiện tại: bản đầu của mục này để trống ô Folio theo chữ SRS | Để trống ô Folio (đúng chữ SRS: mặc định chưa chọn, nút In khoá), người dùng tự chọn: ít nguy cơ in nhầm Folio nhưng thêm thao tác mỗi lần mở |
| UI-08-07-7 | Nút `Thông tin khách` mở hộp của F-08-01 cho bill đang xem; khoá khi Trang là "Tất cả trang" (phải chọn một trang cụ thể), và hộp đó chỉ xem khi Folio của bill đã đóng sổ | Sửa thông tin khách ngay trong phiếu: ngoài SRS, phiếu thành màn ghi |
| UI-08-07-8 | Phiếu KHÔNG có số giấy tờ của khách và không có Xuất Excel; **mọi con số trên phiếu đều dương**, thanh toán tách bảng riêng, số còn lại vẫn khớp `Balance` (dev chốt 2026-12-28: "in cho khách hàng không thế được, các con số phải là dương"; Folio decisions #102); dòng chi tiết sản phẩm thụt vào dưới dòng cha | Thêm cột số giấy tờ nhập tay ở `FolioPageInfo` (OQ-M08-062); giữ dấu của `Total` (mặc định cũ, đã bỏ: khách đọc "−1.500.000" không hiểu là mình đã trả) |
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
