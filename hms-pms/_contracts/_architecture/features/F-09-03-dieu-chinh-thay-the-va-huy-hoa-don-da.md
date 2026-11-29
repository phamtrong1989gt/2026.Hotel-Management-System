---
id: F-09-03
name: Điều chỉnh, thay thế và huỷ hoá đơn đã phát hành
module: EInvoice
module_no: 9
actor: KE_TOAN — Kế toán
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §2.5 §2.14 §2.15 §3 K37 K42, doc/modules/MOD-09_hoa-don-dien-tu/04_F03_dieu-chinh-thay-the-va-huy-hoa-don-da.md, doc/modules/MOD-09_hoa-don-dien-tu/01_quy-tac-chung.md, doc/modules/MOD-09_hoa-don-dien-tu/05_du-lieu.md, doc/modules/MOD-09_hoa-don-dien-tu/06_tich-hop.md, doc/modules/MOD-09_hoa-don-dien-tu/07_nghiem-thu_F03.md, doc/modules/MOD-09_hoa-don-dien-tu/08_diem-mo.md, A-09, A-10, A-18, A-31, A-32, A-33, A-55, A-59, A-60, A-62, A-67, A-74, Q-62, Q-69, Q-70, DC-04, DC-08, DC-14, DC-15, DC-16, DC-21, GATE-07, GATE-09, GATE-10, TX-15, VW-05, VW-22, XF-14, XF-22, INV-13, INV-16, INV-23, GAP-04, GAP-05, GAP-40, CF-14, CF-31, D81, D89, D90, HD-1, HD-2, HD-3, KT-4, KT-5, PC-4]
tables:
  - sql-table/EInvoice.sql | doc-ghi
  - sql-table/EInvoiceItem.sql | doc-ghi
  - sql-table/EInvoiceItemSource.sql | doc-ghi
  - sql-table/EInvoiceReservation.sql | doc-ghi
  - sql-table/EInvoiceTaxSummary.sql | doc-ghi
  - sql-table/EInvoiceProviderLog.sql | doc-ghi
  - sql-table/EInvoiceProviderRef.sql | doc-ghi
  - sql-table/EInvoiceProviderConfig.sql | chi-doc
  - sql-table/EInvoiceProviderConfigValue.sql | chi-doc
  - sql-table/EInvoiceSetting.sql | chi-doc
  - sql-table/EInvoiceTaxRateMap.sql | chi-doc
  - sql-table/Transaction.sql | chi-doc
  - sql-table/TransactionItem.sql | chi-doc
  - sql-table/Reservation.sql | chi-doc
  - sql-table/ReservationRoom.sql | chi-doc
  - sql-table/Room.sql | chi-doc
  - sql-table/Service.sql | chi-doc
  - sql-table/Unit.sql | chi-doc
  - sql-table/Customer.sql | chi-doc
  - sql-table/Partner.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
  - sql-table/TimeSystem.sql | chi-doc
  - sql-table/CommandRequest.sql | doc-ghi
enums: [EInvoiceStatus, EInvoiceType, EInvoiceRelationType, ETaxRateType, EPaymentMethodType, EInvoiceBuyerSourceType, EInvoiceBuyerIdType, EInvoiceProviderLogAction, EProcessLogAction]
open: []
---

# F-09-03 — Điều chỉnh, thay thế và huỷ hoá đơn đã phát hành

## Mục tiêu
Sửa sai cho hoá đơn đã phát hành theo SM-02: lập hoá đơn ĐIỀU CHỈNH (chỉ thêm dòng lấy từ bill điều chỉnh, khi gốc ở Đã phát hành hoặc Đã điều chỉnh), hoá đơn THAY THẾ (nhận lại bill của hoá đơn gốc, khi gốc Đã phát hành) hoặc HUỶ hoá đơn (khi gốc Đã phát hành). Mọi thao tác bắt buộc lý do và có nhật ký trước và sau. Ký và phát hành hoá đơn điều chỉnh hay thay thế đi qua F-09-02. Mỗi thao tác chỉ gọi nhà cung cấp khi bảng khả năng của nhà cung cấp khai có; chưa có thì khoá nút hoặc ghi nhận tay.

Chức năng là chức năng của hai key ở luồng 5 (tệp luồng `16_NEW_BusinessFlow.md` mục 2.5 và §3), tác nhân Kế toán (`KE_TOAN`, A-31):

| Key | Tên | Hành động nhật ký | Trạng thái (từ → sang) | Quyền ở tệp luồng |
|---|---|---|---|---|
| **K37** | Lập hoá đơn nháp (ở đây là hoá đơn điều chỉnh hoặc hoá đơn thay thế) | `CreateInvoiceDraft` | — → `HD.Draft` | `EInvoice/CreateDraft` |
| **K42** | Huỷ hoá đơn đã phát hành | `CancelIssuedInvoice` | `HD.Issued` → `HD.Cancelled` (mở khoá bill) | `EInvoice/CancelIssued` |

K37 là key của cả hai chức năng ở §3 (F-09-01 lập hoá đơn thường, F-09-03 lập nháp điều chỉnh và thay thế; A-32). Điều chỉnh và thay thế là hoá đơn MỚI có quan hệ với hoá đơn gốc, đi qua đúng vòng nháp → ký (K39) → phát hành (K40) ở F-09-02; khi hoá đơn quan hệ sang Đã phát hành thì K40 đổi hoá đơn gốc: `HD.Issued`, `HD.Adjusted` → `HD.Adjusted` hoặc `HD.Issued` → `HD.Replaced`. Sửa nháp điều chỉnh (`EDIT_ADJUSTMENT`) là thao tác con của K37 (A-18), không là key. Chức năng này KHÔNG có key đổi trạng thái hoá đơn gốc riêng (A-32).

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO và có vai trò Kế toán (quyền theo `Controller/Action` ở SSO, A-09; luồng phẳng D12).
- Hoá đơn gốc thuộc khách sạn đang mở (A-10) và `Status` Đã phát hành (điều chỉnh: Đã phát hành hoặc Đã điều chỉnh). Hoá đơn Đã thay thế, Đã huỷ không thao tác tiếp; hoá đơn Đã điều chỉnh không thay thế và không huỷ (SM-02).
- Thao tác dùng cấu hình nhà cung cấp mà hoá đơn gốc đã chụp lúc ký (`ProviderConfigId`), kể cả khi cấu hình hiện hành đã đổi.
- Muốn đổi số tiền của bill nằm trong hoá đơn gốc: ghi giao dịch điều chỉnh mới ở MOD-08 vào bill CHƯA khoá (F-08-08, K19, XF-22; mặc định bill chưa khoá có số nhỏ nhất của sổ quỹ chung) rồi mới lập hoá đơn điều chỉnh. Muốn huỷ giao dịch gốc thì phải thay thế hoặc huỷ hoá đơn gốc trước (GATE-07, GATE-09).
- Danh sách bill điều chỉnh qua GATE-10 như F-09-01 (đơn hoàn tất; kiểm của MOD-06 F-06-07, MOD-08 F-08-09, MOD-03 F-03-05).

## Luồng chính
**Xem hoá đơn đã phát hành và chuỗi quan hệ** (M09-F03-VIEW)
1. Kế toán mở màn Điều chỉnh, thay thế và huỷ: danh sách hoá đơn lọc theo Trạng thái (Đã phát hành mặc định, Đã điều chỉnh, Đã thay thế, Đã huỷ), Người mua, `InvoiceNumber`, khoảng ngày lập pháp lý; sắp theo `LegalInvoiceDate` giảm dần.
2. Mở chuỗi quan hệ của một hoá đơn: từ gốc tới các hoá đơn điều chỉnh và thay thế, và từ hoá đơn quan hệ về gốc (số hoá đơn hoặc số nháp, loại, trạng thái, ngày ký, lý do).

**Điều chỉnh — key K37 `CreateInvoiceDraft` (— → `HD.Draft`, nháp điều chỉnh)** (M09-F03-ADJUST)
1. Kế toán bấm Điều chỉnh trên hoá đơn Đã phát hành hoặc Đã điều chỉnh: hộp thoại nhập Lý do (5 đến 500 ký tự), Số văn bản thoả thuận, Ngày văn bản; giao diện sinh MỘT `RequestId` khi mở hộp. Nút khoá khi gốc đã có hoá đơn quan hệ đang mở hoặc khi nhà cung cấp của gốc không có khả năng Điều chỉnh.
2. Bấm Tạo hoá đơn điều chỉnh nháp: máy chủ tra `RequestId`, mở TX-15, kiểm trạng thái gốc, ghi một `EInvoice` Draft có `RelatedInvoiceId` là gốc, `RelationType` 0 (điều chỉnh), chép nguyên người mua và thiết lập từ gốc; nháp CHƯA có bill và CHƯA có dòng; lõi ghi nhật ký `CreateInvoiceDraft`.
3. Hộp sửa nháp điều chỉnh mở ngay (bước kế).

**Sửa nháp điều chỉnh** (M09-F03-EDIT_ADJUSTMENT, thao tác con của K37)
1. Kế toán mở nháp điều chỉnh, bấm Sửa nháp điều chỉnh; nháp đã ký thì `ERR-STATE`.
2. Tick hoặc bỏ bill điều chỉnh trong danh sách bill khả dụng; hệ thống dựng lại dòng từ mọi giao dịch Revenue của các bill đã chọn, tính lại tổng, tổng hợp thuế, số tiền bằng chữ. KHÔNG có ô nhập dòng.
3. Bấm Lưu: tổng sau điều chỉnh âm hoặc không còn bill nào thì không lưu; ngược lại ghi nháp trong một giao dịch.
4. Ký và phát hành nháp điều chỉnh ở F-09-02 (K39, K40); gốc sang Đã điều chỉnh khi hoá đơn điều chỉnh sang Đã phát hành.

**Thay thế — key K37 `CreateInvoiceDraft` (— → `HD.Draft`, nháp thay thế)** (M09-F03-REPLACE)
1. Kế toán bấm Thay thế trên hoá đơn Đã phát hành: hộp thoại như Điều chỉnh (Lý do, Số văn bản, Ngày văn bản); nút khoá khi gốc đã có hoá đơn quan hệ đang mở hoặc nhà cung cấp của gốc không có khả năng Thay thế.
2. Bấm Tạo hoá đơn thay thế nháp: ghi một `EInvoice` Draft có `RelatedInvoiceId` là gốc, `RelationType` 1; chép người mua, loại hoá đơn, loại có mã hay không mã, hình thức thanh toán, tuỳ chọn gộp dòng, MỌI bill (`EInvoiceReservation`) của gốc cùng dòng và giao dịch nguồn, với số tiền đọc lại từ VW-05; lõi ghi nhật ký `CreateInvoiceDraft`.
3. Sửa nháp thay thế như nháp thường ở hộp sửa nháp của F-09-01 (đổi người mua, bỏ bill, thêm bill đủ điều kiện); ký theo F-09-02: khoá bill chuyển từ gốc sang nháp thay thế; phát hành thì gốc sang Đã thay thế.

**Huỷ hoá đơn đã phát hành — key K42 `CancelIssuedInvoice` (`HD.Issued` → `HD.Cancelled`)** (M09-F03-CANCEL)
1. Kế toán bấm Huỷ hoá đơn trên hoá đơn Đã phát hành: hộp thoại nhập Lý do (5 đến 500 ký tự), Số văn bản thoả thuận, Ngày văn bản; hộp xác nhận luôn hiện. Nút khoá khi hoá đơn có hoá đơn quan hệ đang lập.
2. Nhà cung cấp khai có khả năng Huỷ: bộ chuyển đổi gọi Huỷ kèm mã nhà cung cấp và lý do, ghi một dòng `EInvoiceProviderLog` `Action` 3; chỉ khi nhà cung cấp chấp nhận thì trong TX-15 đặt `Cancelled`, ghi người huỷ, thời điểm huỷ, lý do, mở khoá mọi bill; lõi ghi nhật ký `CancelIssuedInvoice`.
3. Nhà cung cấp khai KHÔNG có khả năng Huỷ: hộp thêm ô tick "Tôi đã huỷ hoá đơn này trên cổng của nhà cung cấp và đã kiểm tra trạng thái trên cổng"; có tick thì ghi nhận tay: KHÔNG gọi nhà cung cấp, đặt `Cancelled` và mở khoá bill như trên.
4. Nhà cung cấp từ chối, lỗi hoặc quá hạn chờ thì giữ Đã phát hành, giữ khoá bill, hiện thông điệp rút gọn.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-09-03-1 | Chức năng thuộc hai key: K37 `CreateInvoiceDraft` (— → `HD.Draft`, quyền `EInvoice/CreateDraft`, cùng với F-09-01) cho nháp điều chỉnh và nháp thay thế, và K42 `CancelIssuedInvoice` (`HD.Issued` → `HD.Cancelled`, quyền `EInvoice/CancelIssued`); tác nhân Kế toán. Ký (K39) và phát hành (K40) hoá đơn quan hệ ở F-09-02; K40 là nơi hoá đơn gốc đổi sang `HD.Adjusted` hoặc `HD.Replaced`; sửa nháp điều chỉnh là thao tác con, không là key. | 16_NEW_BusinessFlow §3, A-18, A-31, A-32 |
| R-09-03-2 | Mọi thao tác chỉ xử lý khách sạn đang mở; `HotelId` bất biến; `RelatedInvoiceId` PHẢI cùng `HotelId` với hoá đơn quan hệ; máy chủ đối chiếu `HotelId` của gốc, bill, đơn, giao dịch với lệnh và từ chối khi sai, kể cả gọi thẳng API (ví dụ `RelatedInvoiceId` của hoá đơn khách sạn khác bị từ chối). | BR-M09-001, BR-M09-067, INV-16 |
| R-09-03-3 | Trạng thái nguồn: điều chỉnh làm trên hoá đơn Issued hoặc Adjusted; thay thế và huỷ chỉ làm trên hoá đơn Issued (ngược lại `ERR-STATE`). Hoá đơn Replaced và Cancelled KHÔNG thao tác tiếp; hoá đơn Adjusted KHÔNG thay thế và KHÔNG huỷ (SM-02 không có các chuyển tiếp đó). Hoá đơn gốc đã điều chỉnh được điều chỉnh tiếp (Adjusted sang Adjusted) khi hoá đơn điều chỉnh trước đó đã Issued và gốc không còn hoá đơn quan hệ đang mở. Lý do bắt buộc từ 5 đến 500 ký tự; hộp xác nhận luôn hiện, không có đường bỏ qua; thao tác dùng cấu hình nhà cung cấp mà gốc đã chụp lúc ký. | BR-M09-058, BR-M09-045, SM-02, GAP-05 |
| R-09-03-4 | Huỷ, điều chỉnh, thay thế chỉ gọi nhà cung cấp khi bảng khả năng của cấu hình mà gốc đã chụp khai thao tác đó là có (mục 3 bảng khả năng). Khai là không có thì nút hoặc hộp hiện "Nhà cung cấp này chưa hỗ trợ thao tác qua phần mềm, xử lý trên cổng nhà cung cấp rồi ghi nhận". Điều chỉnh và Thay thế khi khả năng là không có: nút khoá kèm thông điệp trên, máy chủ từ chối lệnh gọi thẳng API và không sinh nháp; KHÔNG có lối ghi nhận hoá đơn điều chỉnh hay thay thế đã làm trên cổng; muốn sửa sai bằng phần mềm thì Huỷ ghi nhận tay rồi lập hoá đơn mới cho bill. Ba bộ chuyển đổi đầu tiên: Huỷ chỉ `FAST` có; Điều chỉnh và Thay thế cả ba đều khai không có. ◐ [CẦN XÁC NHẬN: HD-1, HD-2, HD-3, OQ-M09-041, OQ-M09-042, OQ-M09-043, OQ-M09-050] | BR-M09-127, BR-M09-111, DC-21, D81 |
| R-09-03-5 | Huỷ hoá đơn Issued khi khả năng Huỷ là không có: hộp có ô tick `ManualCancelConfirmed` "Tôi đã huỷ hoá đơn này trên cổng của nhà cung cấp và đã kiểm tra trạng thái trên cổng"; chưa tick thì nút Xác nhận huỷ khoá; có tick thì MOD-09 KHÔNG gọi nhà cung cấp và đặt Cancelled theo R-09-03-15 (TX-15, mở khoá bill) với `CancelReason` ghi thêm "Ghi nhận tay: đã huỷ trên cổng nhà cung cấp" (máy chủ cắt cho vừa 500 ký tự), KHÔNG ghi `EInvoiceProviderLog` vì không có cuộc gọi. ◐ [CẦN XÁC NHẬN: HD-1, HD-3, OQ-M09-043] | BR-M09-127, BR-M09-059, BR-M09-053 |
| R-09-03-6 | Khi khả năng là có, bộ chuyển đổi dựng thêm từ dữ liệu có sẵn: số hoá đơn gốc ghép ký hiệu (từ `SeriesSymbol` và `InvoiceNumber` của gốc), giờ phát hành gốc chính xác tới giây (`IssuedAt` của gốc), văn bản thoả thuận (`RelationAgreementRef` tối đa 100 ký tự và `RelationAgreementDate`, của hoá đơn quan hệ hoặc của hoá đơn bị huỷ). Nhà cung cấp đòi văn bản thoả thuận mà hai ô còn trống thì bộ chuyển đổi trả Từ chối rõ TRƯỚC khi gọi "Nhà cung cấp [ProviderCode] đòi số và ngày văn bản thoả thuận", không ghi `EInvoiceProviderLog`. ◐ [CẦN XÁC NHẬN: HD-3, OQ-M09-054] | BR-M09-127, BR-M09-115, BR-M09-103 |
| R-09-03-7 | Tạo nháp điều chỉnh: ghi một `EInvoice` Draft có `RelatedInvoiceId` là gốc, `RelationType` 0, `RelationReason` là lý do (và `RelationAgreementRef`, `RelationAgreementDate` nếu có); chép NGUYÊN từ gốc `BuyerName`, `BuyerTaxCode`, `BuyerAddress`, `BuyerIdCard` (nguyên văn), `BuyerIdType`, `BuyerBudgetUnitCode`, `BuyerEmail`, `BuyerSourceType`, `BuyerSourceId`, `InvoiceType`, `HasTaxAuthorityCode`, `PaymentMethod`; `InvoiceDate` là ngày hệ thống; người mua KHÔNG sửa được ở nháp điều chỉnh (nên không kiểm lại đối tác thiếu mã số thuế). Nháp mới chưa có bill: bill điều chỉnh và dòng chênh lệch do người dùng chọn (R-09-03-9); KHÔNG chép bill của gốc vì gốc giữ khoá bill của nó. Hoá đơn điều chỉnh cùng `HotelId` với gốc. | BR-M09-061, BR-M09-067, SM-02 |
| R-09-03-8 | Không có dòng nhập tay ở hoá đơn điều chỉnh: mọi chênh lệch đi qua sổ cái (giao dịch Revenue mới trong bill điều chỉnh do XF-22 sinh, kể cả sửa thuế suất bằng cặp dòng âm và dương); hệ thống KHÔNG có ô nhập mô tả, số lượng, đơn giá hay loại thuế cho dòng điều chỉnh, và API lưu dòng không gắn giao dịch bị từ chối. Mỗi hoá đơn điều chỉnh có tối thiểu một dòng và tối đa `MaxLinesPerInvoice` dòng (CF-14); `TotalAmountBeforeTax`, `TotalTaxAmount`, `TotalAmount` bằng tổng các dòng (có thể âm hoặc 0); `EInvoiceTaxSummary` tính như F-09-01. Tổng `TotalAmount` của gốc, của mọi hoá đơn điều chỉnh đã Issued có `RelatedInvoiceId` là gốc đó và của nháp này PHẢI không âm, ngược lại chặn "Tổng sau điều chỉnh không được âm". ◐ [CẦN XÁC NHẬN: KT-4] | BR-M09-062, DC-04, INV-23, CK_EInvoice_TotalAmountPositive |
| R-09-03-9 | Dòng chênh lệch lấy từ giao dịch Revenue của bill điều chỉnh. Danh sách bill khả dụng gồm bill của các đơn thuộc hoá đơn gốc (đọc `EInvoiceReservation` của gốc và VW-22) có giao dịch `Nature` Revenue hiệu lực, chưa nằm trong hoá đơn còn hiệu lực, chưa ở trang 100; mỗi bill qua GATE-10 như F-09-01 (đơn phải hoàn tất); danh sách hiện thêm cột Có giao dịch điều chỉnh (có giao dịch Revenue `PostMode` Adjustment, VW-05), chỉ để hiển thị, không đổi điều kiện chọn. Mọi giao dịch Revenue của bill đã chọn thành một dòng (dương hoặc âm) theo công thức tiền của F-09-01 (R-09-01-13, làm tròn nửa lên theo giá trị tuyệt đối rồi giữ dấu nên dòng âm đối xứng dòng gốc), không gộp dòng; `TaxRateType` của dòng tra từ `TaxRate` đã lưu của giao dịch qua ánh xạ mức thuế; dòng có giao dịch trỏ `ReferentId` tới giao dịch thuộc gốc thì hiện `TaxRateType` của dòng gốc bên cạnh, khác nhau thì cảnh báo mức Cảnh báo "Thuế suất dòng điều chỉnh khác dòng gốc" (KHÔNG chặn). Hoá đơn điều chỉnh miễn điều kiện tổng lớn hơn 0 của hoá đơn thường. Khi ký, bill điều chỉnh được khoá như bill hoá đơn thường. ◐ [CẦN XÁC NHẬN: KT-4, OQ-M09-003] | BR-M09-094, BR-M09-007, XF-22, XF-14 |
| R-09-03-10 | Hoá đơn điều chỉnh đi qua Draft, Signed, Issued như hoá đơn thường (ký và phát hành ở F-09-02). Hoá đơn gốc chuyển Adjusted khi hoá đơn điều chỉnh được phát hành và GIỮ khoá bill: hoá đơn điều chỉnh KHÔNG mở khoá bill của gốc, nên GATE-07 và GATE-09 của MOD-09 vẫn chặn huỷ, chuyển và ghi giao dịch vào bill của gốc; muốn đổi số tiền thì ghi giao dịch điều chỉnh mới vào bill chưa khoá rồi lập hoá đơn điều chỉnh; muốn huỷ giao dịch gốc phải thay thế hoặc huỷ hoá đơn gốc trước. | BR-M09-063, GAP-04, GAP-05, XF-22 |
| R-09-03-11 | Tạo hoá đơn thay thế (gốc Issued): ghi một `EInvoice` Draft có `RelatedInvoiceId` là gốc, `RelationType` 1, `RelationReason` là lý do (và `RelationAgreementRef`, `RelationAgreementDate` nếu có); chép người mua, `InvoiceType`, `HasTaxAuthorityCode`, `PaymentMethod`, `LinesMerged`, mọi bill (`EInvoiceReservation`) của gốc cùng các dòng và giao dịch nguồn, với số tiền đọc lại từ VW-05 lúc tạo (không chép số cũ). Sửa như nháp thường ở F-09-01 (đổi người mua, bỏ bill, thêm bill đủ điều kiện); bill của gốc KHÔNG bị coi là `DA_TRONG_HOA_DON` khi lập thay thế của chính gốc đó. Ký theo điều kiện ký của F-09-02, kể cả INV-23. Tối đa `MaxLinesPerInvoice` dòng và `MaxOrdersPerInvoice` đơn; vượt thì chặn "Hoá đơn thay thế vượt trần [trần] của một hoá đơn, hãy bỏ bớt bill" (không tự tách vì một gốc chỉ có một hoá đơn thay thế); `TotalAmount` PHẢI lớn hơn 0. | BR-M09-064, BR-M09-032, CF-14, INV-23 |
| R-09-03-12 | Mỗi bill luôn bị khoá bởi tối đa một hoá đơn còn hiệu lực. Ký hoá đơn thay thế: khoá của bill do gốc đang giữ chuyển sang dòng `EInvoiceReservation` tương ứng của hoá đơn thay thế (gốc `IsLocked` false, thay thế true); bill thêm mới đặt true. Hoá đơn thay thế Signed bị huỷ: khoá của bill thuộc gốc trả về gốc (gốc true, thay thế false), khoá bill thêm mới đặt false. Hoá đơn thay thế sang Issued, gốc sang Replaced: các bill của gốc còn `IsLocked` true (bill không còn nằm trong hoá đơn thay thế do bỏ bill) được đặt false, tức mở khoá. Mọi thay đổi khoá nằm trong TX-15 của ký, huỷ hoặc phát hành. | BR-M09-065, BR-M09-005, INV-13 |
| R-09-03-13 | Mỗi hoá đơn gốc có tối đa MỘT hoá đơn quan hệ đang mở (Draft hoặc Signed): tạo điều chỉnh hoặc thay thế khi đã có thì chặn "Hoá đơn đã có hoá đơn điều chỉnh hoặc thay thế đang lập, hãy hoàn tất hoặc xoá hoá đơn đó trước". Chỉ mục duy nhất lọc `UX_EInvoice_RelatedInvoiceId_Open` ở CSDL là chốt cuối. | BR-M09-066, EInvoice.sql |
| R-09-03-14 | `RelatedInvoiceId` PHẢI cùng `HotelId` và không đổi sau khi tạo; `RelationType` chỉ có giá trị khi `RelatedInvoiceId` có giá trị; `RelationReason` bắt buộc khi có `RelatedInvoiceId`. Hoá đơn gốc KHÔNG bao giờ bị xoá hay sửa nội dung khi có hoá đơn quan hệ (xoá nháp quan hệ thì gốc giữ nguyên). | BR-M09-067, INV-16, INV-01 |
| R-09-03-15 | Huỷ hoá đơn Issued (K42) khi bộ chuyển đổi khai Huỷ là có: bộ chuyển đổi gọi Huỷ (log `Action` 3) kèm `ProviderInvoiceId` và lý do; chỉ khi nhà cung cấp chấp nhận thì trong TX-15 đặt `Status` 3 (so sánh-rồi-ghi từ Issued), ghi `CancelledAt`, `CancelledBy`, `CancelReason` (và `RelationAgreementRef`, `RelationAgreementDate` nếu có, lưu ở hoá đơn bị huỷ cùng giao dịch huỷ), đặt `IsLocked` false cho mọi bill của hoá đơn (bill được mở khoá, lập lại được hoá đơn mới), ghi nhật ký `CancelIssuedInvoice` trước và sau. | BR-M09-059, BR-M09-103, SM-02 |
| R-09-03-16 | Huỷ mà nhà cung cấp từ chối hoặc lỗi: giữ Issued, giữ khoá bill, ghi `EInvoiceProviderLog` `IsSuccess` false, hiện thông điệp rút gọn tối đa 500 ký tự. Quá hạn chờ (60 giây): giữ Issued; trước khi thử lại, hệ thống Tra cứu theo `ProviderInvoiceId` (log `Action` 6), nếu nhà cung cấp báo đã huỷ thì cập nhật Cancelled (ghi `CancelledAt`, `CancelledBy`, `CancelReason`, mở khoá mọi bill). ◐ [CẦN XÁC NHẬN: HD-1, HD-2] | BR-M09-059, BR-M09-112, BR-M09-013 |
| R-09-03-17 | Hoá đơn Issued đang có hoá đơn điều chỉnh hoặc thay thế ở Draft hoặc Signed thì KHÔNG huỷ trực tiếp: chặn "Hoá đơn đang có hoá đơn thay thế hoặc điều chỉnh chưa hoàn tất, hãy huỷ hoặc xoá hoá đơn đó trước". | BR-M09-060, SM-02, INV-13 |
| R-09-03-18 | Thoả thuận với người mua khi hoá đơn đã gửi: hộp Điều chỉnh, Thay thế và Huỷ có hai ô NÊN nhập là Số văn bản thoả thuận hoặc thông báo sai sót (`RelationAgreementRef`, tối đa 100 ký tự) và Ngày văn bản (`RelationAgreementDate`, không sau ngày hệ thống, máy chủ kiểm); hộp nhắc "Hoá đơn đã gửi người mua: nên có văn bản thoả thuận hoặc thông báo sai sót". Điều chỉnh và thay thế: giá trị lưu ở hoá đơn quan hệ và sửa được khi còn Draft; huỷ hoá đơn Issued: lưu ở hoá đơn bị huỷ cùng giao dịch huỷ. Không bắt buộc, không chặn thao tác. ◐ [CẦN XÁC NHẬN: KT-5, OQ-M09-027] | BR-M09-103, KT-5 |
| R-09-03-19 | Chi tiết hoá đơn hiện chuỗi quan hệ hai chiều: từ gốc tới các hoá đơn điều chỉnh và thay thế (số hoá đơn hoặc số nháp, loại, trạng thái, ngày ký, lý do) và từ hoá đơn quan hệ về gốc. Danh sách của chức năng lọc Trạng thái (2 Issued, 3 Cancelled, 4 Adjusted, 5 Replaced hoặc Tất cả; mặc định Issued), Người mua, `InvoiceNumber`, khoảng `LegalInvoiceDate`; sắp theo `LegalInvoiceDate` giảm dần; phân trang 20 dòng (chọn 10, 20, 50) ở máy chủ (DC-14). | BR-M09-068, DC-14 |
| R-09-03-20 | Lệnh hoá đơn TX-15 (tạo nháp quan hệ, huỷ, ghi kết quả) lấy khoá chia sẻ `TimeSystem` trước tiên: khi Đóng ngày, Mở lại ngày hoặc Sửa ngày giữ khoá quá `Hotel.GateRunTimeoutSeconds` (CF-31, mặc định 60) cộng 5 giây thì trả `ERR-BUSY` "Hệ thống đang đóng ngày, thử lại sau ít phút", không ghi gì, không lưu theo `RequestId`; thứ tự khoá như F-09-02 (`TimeSystem`, `Reservation` theo mã tăng dần, giao dịch theo mã tăng dần, `EInvoice`, `Customer` khi người mua là khách). | BR-M09-148, TX-15, CF-31 |
| R-09-03-21 | Mỗi lệnh ghi (Điều chỉnh, Thay thế, sửa nháp điều chỉnh, Huỷ) mang `RequestId` do giao diện sinh MỘT lần cho mỗi ý định thao tác (mở hộp), giữ khi bấm lại hoặc tải lại, chỉ sinh mới sau Thành công, sau `ERR-STATE` hoặc khi bắt đầu thao tác khác (DC-08). Máy chủ chỉ lưu kết quả Thành công và `ERR-STATE` ở `CommandRequest`; vướng Chặn, `ERR-BUSY`, từ chối nhà cung cấp KHÔNG lưu; tra `RequestId` TRƯỚC khi so trạng thái hay lấy khoá; gửi lại cùng cặp thì trả kết quả cũ (`ERR-DUP`). | BR-M09-009, DC-08, CommandRequest.sql |
| R-09-03-22 | Mỗi lần gọi nhà cung cấp cho huỷ ghi đúng một dòng `EInvoiceProviderLog`: `Action` 3 `Cancel`, 6 `Query` (còn 4 `Adjust` và 5 `Replace` do F-09-02 ghi khi phát hành hoá đơn quan hệ); payload lưu nguyên văn (D90); ghi trong giao dịch riêng; lệnh bị chặn trước khi gọi (khoá theo khả năng, thiếu văn bản thoả thuận khi nhà cung cấp đòi) và ghi nhận tay KHÔNG ghi dòng này. Bảng chỉ ghi thêm. ◐ [CẦN XÁC NHẬN: OQ-M09-001] | BR-M09-013, BR-M09-127, D90 |
| R-09-03-23 | Nhật ký ghi vào `adm.Log` của lõi cùng giao dịch (A-67): lập nháp điều chỉnh hoặc thay thế ghi hành động `CreateInvoiceDraft` (K37), huỷ ghi `CancelIssuedInvoice` (K42), mỗi lần một cặp nhật ký trước và sau (người, thời điểm, `Status` cũ và mới, `HotelId`, mã hoá đơn gốc). Điều chỉnh, thay thế, huỷ là hành động nhạy cảm có mã riêng (`M09-F03-ADJUST`, `-REPLACE`, `-CANCEL`) và lý do bắt buộc; sửa nháp điều chỉnh ghi MỘT dòng mỗi trường đổi, `Action` = "trường: cũ → mới". | BR-M09-002, A-67, EProcessLogAction |
| R-09-03-24 | Dữ liệu cá nhân trong nhật ký (Q-62 điểm 1): nháp điều chỉnh chép nguyên và nháp thay thế chép người mua của gốc (`BuyerName`, `BuyerTaxCode`, `BuyerAddress`, `BuyerIdCard`, `BuyerEmail` là bản chép dữ liệu cá nhân); dòng nhật ký lập nháp, đổi người mua ở nháp thay thế và huỷ CHỈ ghi tên trường dạng "Tên trường: đã đổi", KHÔNG ghi giá trị cũ hay mới; `RelationReason`, `CancelReason`, `RelationAgreementRef` là văn bản của người dùng và ghi nguyên văn nhưng người dùng KHÔNG nhập dữ liệu cá nhân vào đó (hộp nhắc). ◐ [CẦN XÁC NHẬN: PC-4, OQ-M09-019] | [AI đề xuất], Q-62, A-67, D90 |
| R-09-03-25 | Nháp thay thế còn Draft chịu EV-24 và EV-30 như nháp thường (che hoặc đổi mã khách của người mua, F-09-01); nháp điều chỉnh mang người mua của gốc nên nếu người mua là khách bị ẩn danh hoá thì GATE-11 chặn khi nháp còn Draft; hoá đơn từ Signed trở đi giữ nguyên (snapshot bất biến). Kiểm trước ở bước ký cho hoá đơn quan hệ: bộ chuyển đổi PHẢI có khả năng Điều chỉnh hoặc Thay thế (`THAO_TAC_KHONG_HO_TRO`) và `ProviderCode` của cấu hình hiệu lực PHẢI bằng của gốc (`NHA_CUNG_CAP_KHAC_GOC`, F-09-02 R-09-02-28). ◐ [CẦN XÁC NHẬN: OQ-M09-050] | BR-M09-037, BR-M09-038, BR-M09-120, BR-M09-004 |
| R-09-03-26 | Từ Signed trở đi nội dung hoá đơn bất biến: huỷ chỉ điền cột vòng đời (`Status`, `CancelledAt`, `CancelledBy`, `CancelReason`, `RelationAgreementRef`, `RelationAgreementDate`, `UpdatedDate`, `UpdatedUser`) và `IsLocked`, `LockedAt` của bill; không xoá hoá đơn, dòng, bill hay log nhà cung cấp. Thời hạn lưu chứng từ theo CF-09 (F-09-02 R-09-02-43). | BR-M09-004, BR-M09-015, INV-01 |
| R-09-03-27 | `EInvoice` mang bốn cột kiểm toán (A-59): nháp quan hệ ghi `CreatedDate`, `CreatedUser` là người đang đăng nhập; huỷ điền `UpdatedDate`, `UpdatedUser`; dữ liệu nạp ghi `CreatedUser` 0; ngày giờ dùng giờ Việt Nam UTC+7; `Status` chỉ MOD-09 đổi, mọi lần đổi trong TX-15, không có đường quay lui (Cancelled, Replaced, Adjusted không quay về Issued). | BR-M09-003, BR-M09-008, A-59, GAP-05 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là mã SRS khi có (`ERR-*`, mã vướng) hoặc tên gợi ý [AI đề xuất]. Thông điệp theo SRS; câu không có ở SRS đánh dấu [AI đề xuất].

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Hoá đơn gốc không ở trạng thái cho phép (Replaced, Cancelled; Adjusted mà thay thế hoặc huỷ) | ERR-STATE | "Trạng thái hoá đơn đã thay đổi so với lúc bạn mở màn hình, vui lòng tải lại rồi làm lại."; không đổi gì; lưu theo `RequestId` |
| Gửi lại cùng `RequestId` đã Thành công | ERR-DUP | "Lệnh này đã được xử lý ở lần gửi trước, kết quả lần đó được giữ nguyên." |
| Chờ khoá `TimeSystem` quá (CF-31 cộng 5 giây) | ERR-BUSY | "Hệ thống đang đóng ngày, thử lại sau ít phút"; không ghi; không lưu theo `RequestId` |
| Lý do trống hoặc ngoài 5 đến 500 ký tự | REASON_REQUIRED | "Lý do từ 5 đến 500 ký tự", không gửi lệnh [AI đề xuất câu chữ] |
| Ngày văn bản sau ngày hệ thống | AGREEMENT_DATE_INVALID | Từ chối, nhập ngày hợp lệ thì lưu [AI đề xuất tên mã và câu chữ] |
| Gốc đã có hoá đơn quan hệ đang mở | RELATION_OPEN_EXISTS | "Hoá đơn đã có hoá đơn điều chỉnh hoặc thay thế đang lập, hãy hoàn tất hoặc xoá hoá đơn đó trước" [AI đề xuất tên mã] |
| Huỷ hoá đơn đang có hoá đơn quan hệ Draft hoặc Signed | RELATION_OPEN_BLOCKS_CANCEL | "Hoá đơn đang có hoá đơn thay thế hoặc điều chỉnh chưa hoàn tất, hãy huỷ hoặc xoá hoá đơn đó trước" [AI đề xuất tên mã] |
| Nhà cung cấp không có khả năng Huỷ, Điều chỉnh hoặc Thay thế | OPERATION_NOT_SUPPORTED | "Nhà cung cấp này chưa hỗ trợ thao tác qua phần mềm, xử lý trên cổng nhà cung cấp rồi ghi nhận"; điều chỉnh, thay thế khoá nút và từ chối gọi thẳng API; huỷ cho ghi nhận tay có tick [AI đề xuất tên mã] |
| Huỷ ghi nhận tay mà chưa tick xác nhận | MANUAL_CANCEL_NOT_CONFIRMED | Nút Xác nhận huỷ khoá [AI đề xuất tên mã] |
| Nhà cung cấp đòi văn bản thoả thuận mà hai ô trống | AGREEMENT_REQUIRED_BY_PROVIDER | Từ chối rõ trước khi gọi: "Nhà cung cấp [ProviderCode] đòi số và ngày văn bản thoả thuận"; không ghi log nhà cung cấp [AI đề xuất tên mã] |
| Nhà cung cấp từ chối huỷ | PROVIDER_REJECTED | Giữ Issued và khoá bill, log `IsSuccess` false, thông điệp rút gọn [AI đề xuất tên mã] |
| Quá hạn chờ khi huỷ | PROVIDER_UNKNOWN | Giữ Issued; trước khi thử lại Tra cứu theo `ProviderInvoiceId`; báo đã huỷ thì cập nhật Cancelled |
| Tổng sau điều chỉnh âm | TOTAL_AFTER_ADJUST_NEGATIVE | "Tổng sau điều chỉnh không được âm", không lưu [AI đề xuất tên mã] |
| Nháp điều chỉnh không còn bill nào | NO_ADJUSTMENT_BILL | Không lưu; chọn ít nhất một bill hoặc xoá nháp [AI đề xuất tên mã] |
| Gọi thẳng API lưu dòng điều chỉnh không gắn giao dịch | MANUAL_LINE_NOT_ALLOWED | Từ chối, không ghi [AI đề xuất tên mã] |
| Hoá đơn thay thế vượt trần dòng hoặc đơn | REPLACEMENT_OVER_LIMIT | "Hoá đơn thay thế vượt trần [trần] của một hoá đơn, hãy bỏ bớt bill" |
| `RelatedInvoiceId` thuộc khách sạn khác | HOTEL_MISMATCH | Từ chối, không ghi [AI đề xuất tên mã] |
| Hoá đơn gốc không còn | NOT_FOUND | "Dữ liệu không tồn tại" |

## Phạm vi dữ liệu & quyền
- Kế toán thấy và thao tác hoá đơn Đã phát hành, Đã điều chỉnh, Đã thay thế, Đã huỷ của khách sạn đang mở; không thấy khách sạn khác (A-10). SRS ghi thêm Quản lý huỷ và xem; tệp luồng gán Kế toán (A-31) và luồng phẳng (D12) cấp mọi quyền cho vai trò quản trị nên chưa lệch hành vi.
- Quyền theo `Controller/Action` ở SSO (A-09), tên ở tệp luồng §3: K37 `EInvoice/CreateDraft` (lập nháp điều chỉnh và thay thế), K42 `EInvoice/CancelIssued`. Thao tác con và màn xem không là key, tên quyền [AI đề xuất]: `EInvoice/Index` (xem danh sách, chuỗi quan hệ), `EInvoice/EditAdjustment` (sửa nháp điều chỉnh). Mã truy vết SRS (không dùng làm tên quyền): M09-F03-VIEW, -ADJUST, -EDIT_ADJUSTMENT, -REPLACE, -CANCEL.
- Điều chỉnh, thay thế, huỷ là hành động nhạy cảm của lõi: lý do bắt buộc, nhật ký trước và sau.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `EInvoice` | INSERT | Nháp quan hệ: `HotelId`, `InvoiceType`, `HasTaxAuthorityCode`, `InvoiceDate`, `Status` (0), cột người mua chép từ gốc (`BuyerName`, `BuyerTaxCode`, `BuyerAddress`, `BuyerIdCard`, `BuyerIdType`, `BuyerBudgetUnitCode`, `BuyerEmail`, `BuyerSourceType`, `BuyerSourceId`), `PaymentMethod`, `LinesMerged`, tổng, `AmountInWords`, `RelatedInvoiceId`, `RelationType`, `RelationReason`, `RelationAgreementRef`, `RelationAgreementDate`, `CreatedDate`, `CreatedUser` |
| `EInvoice` | UPDATE | Nháp điều chỉnh: `RelationReason`, `RelationAgreementRef`, `RelationAgreementDate`, tổng, `AmountInWords`, `UpdatedDate`, `UpdatedUser`; huỷ: `Status` (3), `CancelledAt`, `CancelledBy`, `CancelReason`, `RelationAgreementRef`, `RelationAgreementDate`, `UpdatedDate`, `UpdatedUser` |
| `EInvoice` | SELECT | Hoá đơn gốc và chuỗi quan hệ: `Status`, `InvoiceNumber`, `SeriesSymbol`, `LegalInvoiceDate`, `IssuedAt`, `ProviderConfigId`, `ProviderInvoiceId`, `TotalAmount`, `RelatedInvoiceId`, `RelationType`, `RelationReason`, cột người mua; tìm hoá đơn quan hệ đang mở theo `RelatedInvoiceId` |
| `EInvoiceItem` | INSERT / UPDATE / DELETE / SELECT | INSERT dòng của nháp điều chỉnh (từ giao dịch của bill điều chỉnh) và nháp thay thế (chép dòng gốc, số tiền đọc lại từ VW-05); UPDATE/DELETE khi dựng lại dòng nháp; SELECT dòng gốc (`TaxRateType` để so `OriginalTaxRateType`) |
| `EInvoiceItemSource` | INSERT / DELETE / SELECT | Chép nguồn dòng gộp của gốc sang nháp thay thế; DELETE cùng nháp |
| `EInvoiceReservation` | INSERT / UPDATE / DELETE / SELECT | INSERT bill điều chỉnh (nháp điều chỉnh) và bill chép của gốc (nháp thay thế), `IsLocked` false; UPDATE `IsLocked`, `LockedAt` khi huỷ (false); SELECT bill của gốc và bill khả dụng |
| `EInvoiceTaxSummary` | INSERT / UPDATE / DELETE | `TaxRateType`, `TotalAmountBeforeTax`, `TotalTaxAmount` của nháp quan hệ |
| `EInvoiceProviderLog` | SELECT / INSERT | INSERT khi gọi nhà cung cấp để huỷ hoặc tra cứu: `HotelId`, `EInvoiceId`, `Action` (3, 6), `RequestId`, `AttemptNo`, `RequestPayload`, `ResponsePayload`, `IsSuccess`, `CreatedDate`, `CreatedUser`; không sửa, không xoá |
| `EInvoiceProviderRef` | SELECT / INSERT | Mã nhà cung cấp của gốc dùng để gọi; ghi thêm khi phản hồi mang mã mới (`EInvoiceId`, `RefKey`, `RefValue`) |
| `EInvoiceProviderConfig` | SELECT | Cấu hình gốc đã chụp: `ProviderCode`, `ApiEndpoint`, `ApiUsername`, `ApiSecretEnc` (mã hoá, A-100), `EnvironmentLabel`; cấu hình hiệu lực hiện hành để so `ProviderCode` |
| `EInvoiceProviderConfigValue` | SELECT | `KeyName`, `ValueEnc` (mã hoá, A-100) của cấu hình gốc đã chụp |
| `EInvoiceSetting` | SELECT | `MaxLinesPerInvoice`, `MaxOrdersPerInvoice` |
| `EInvoiceTaxRateMap` | SELECT | `TaxRate`, `TaxRateType` (dòng điều chỉnh và thay thế) |
| `Transaction` | SELECT | `Id`, `HotelId`, `ReservationId`, `FolioReservationRoomId`, `RoomId`, `ServiceId`, `ServiceName`, `Nature`, `BillType`, `Page`, `Quantity`, `TaxRate`, `Total`, `IsDiscountTrans`, `PostMode`, `ReferentId`, `ReferentType` (qua VW-05; không ghi) |
| `TransactionItem` | SELECT | `TransactionId`, `ProductName`, `Quantity` (mô tả dòng `BillType` 1) |
| `Reservation` | SELECT | `Id`, `HotelId`, `BookingReference` (qua VW-04; khoá độc quyền hàng trong TX-15) |
| `ReservationRoom` | SELECT | `ReservationId`, `Status`, `StatusDateSystem`, `RoomId` (đơn hoàn tất, ngày hoàn tất, qua VW-03) |
| `Room` | SELECT | `Id`, `Code` (mã phòng trong mô tả dòng, qua VW-07) |
| `Service` | SELECT | `Id`, `Code`, `UnitId` (mã hàng, đơn vị tính, qua VW-07) |
| `Unit` | SELECT | `Id`, `Name` (qua VW-10) |
| `Customer` | SELECT | `Id`, `HotelId`, `IsAnonymized` (đọc lại người mua là khách; khoá chia sẻ trong TX-15; qua VW-09) |
| `Partner` | SELECT | `Id`, `HotelId`, `Status` (đọc lại đối tác làm người mua khi đổi người mua ở nháp thay thế, qua VW-09) |
| `Hotel` | SELECT | `GateRunTimeoutSeconds` (thời hạn chờ khoá `TimeSystem`) |
| `TimeSystem` | SELECT | `Date` của khách sạn (ngày hệ thống, VW-01; kiểm ngày văn bản; khoá chia sẻ đầu tiên trong TX-15) |
| `CommandRequest` | SELECT / INSERT | `HotelId`, `RequestId`, `ResultCode` (`OK` hoặc `ERR-STATE`), `ReasonCode`, `ResultJson`, `CreatedDate` — tra trước khi ghi, lưu kết quả Thành công và `ERR-STATE` |

Mọi bảng chức năng này dùng đã có tệp ở `sql-table/`. Chức năng này không phát và không nhận sự kiện nên không đụng `EventOutbox` / `EventInbox` của lõi; EV-12 khi hoá đơn quan hệ được phát hành do F-09-02 phát qua outbox của lõi [chờ A-55]. Nhật ký thao tác ghi vào `adm.Log` của lõi (A-67), không có bảng `AuditLog`.

## Giao diện
[dev duyệt 2026-11-21] (Q-70, theo mặc định: chấp nhận các điểm đề xuất và điểm chung ở decisions.md; A-81) Căn cứ: loại màn, cỡ hộp, nút và thông báo lấy từ khung FE (`list`, `form-dialog`, `master-detail-dialog`, `detail-dialog`, `confirm` trong `fe-ui-catalog.yaml`; `ux/kinds/list.md`, `form-dialog.md`, `master-detail-dialog.md`, `detail-dialog.md`, `confirm.md`); cột, ô, nút, thông điệp lấy từ bảng Hành động, Trường dữ liệu và quy tắc của SRS (`04_F03_dieu-chinh-thay-the-va-huy-hoa-don-da`). **SRS chỉ mô tả bằng chữ, không có mockup** (D10), nên bố cục chi tiết là thiết kế mới của AI. `master-detail-dialog` hiện CHƯA có mẫu biên dịch sống trong catalog (ghi "scaffold"), nên hộp sửa nháp điều chỉnh nêu rõ điểm "chưa kiểm" ở UI-09-03-3.

**Màn và luồng.** M1 Danh sách hoá đơn đã phát hành (`list`, trang, tab của module). Trên dòng: **Điều chỉnh** (hoá đơn Issued hoặc Adjusted) → M2 Hộp điều chỉnh (`form-dialog`, `dialog-md`) → tạo xong mở M5 Hộp sửa nháp điều chỉnh (`master-detail-dialog`, `dialog-2xl`); **Thay thế** (Issued) → M3 Hộp thay thế (`form-dialog`, `dialog-md`) → tạo xong mở hộp sửa nháp của F-09-01 (M5 của F-09-01, nháp thay thế); **Huỷ hoá đơn** (Issued) → M4 Hộp huỷ hoá đơn đã phát hành (hộp tự dựng, `dialog-md`); **Chuỗi quan hệ** → M6 Hộp chuỗi quan hệ (`detail-dialog`, `dialog-xl`). Bấm đúp dòng mở hộp chi tiết hoá đơn của F-09-06. Nút **Lịch sử** ở M1 mở nhật ký thao tác của lõi. Không có màn xem riêng ở chức năng này (D11): hộp chi tiết dùng chung là của F-09-06; M6 chỉ là khối chuỗi quan hệ nhỏ.

**M1 — Danh sách hoá đơn đã phát hành.** Hàng tab module ở đầu trang; nút trang `Lịch sử`. Hàng chip: *Đã phát hành · Đã điều chỉnh · Đã thay thế · Đã huỷ · Tất cả* (kèm số đếm; mặc định "Đã phát hành"). Lưới (≤ 8 cột, STT đầu): STT · Số hoá đơn (ký hiệu và số, định danh cố định) · Ngày lập pháp lý · Người mua · Tổng tiền · Trạng thái (pill: "Đã phát hành" xanh, "Đã điều chỉnh" xanh dương, "Đã thay thế" xám, "Đã huỷ" xám đỏ) · Quan hệ ("Gốc", "Điều chỉnh của số …", "Thay thế cho số …"; rê chuột xem lý do) · Môi trường (pill Thử hoặc Thật); ẩn mặc định: Số bill, Người huỷ, Ngày huỷ. Tìm ở tiêu đề cột: Người mua, Số hoá đơn, khoảng ngày lập pháp lý. Sắp mặc định `LegalInvoiceDate` giảm dần, 20 dòng mỗi trang. Cột tác vụ: `Điều chỉnh`, `Thay thế`, `Huỷ hoá đơn`, `Chuỗi quan hệ`; nút không đủ điều kiện hiện khoá kèm lý do trong `title` ("Hoá đơn đang có hoá đơn điều chỉnh hoặc thay thế đang lập", "Nhà cung cấp này chưa hỗ trợ thao tác qua phần mềm, xử lý trên cổng nhà cung cấp rồi ghi nhận", "Hoá đơn đã điều chỉnh không thay thế hoặc huỷ được"). Không Xuất Excel (UI-09-03-8). Rỗng: "Chưa có hoá đơn đã phát hành"; rỗng do lọc: câu riêng + "Xóa bộ lọc"; lỗi tải: "Thử lại".

**M2 / M3 — Hộp điều chỉnh, hộp thay thế (`dialog-md`).** Thứ tự thân: `g-note` hậu quả — điều chỉnh: "Tạo hoá đơn điều chỉnh nháp cho hoá đơn [số]; hoá đơn gốc vẫn Đã phát hành và giữ khoá bill cho tới khi hoá đơn điều chỉnh được phát hành"; thay thế: "Tạo hoá đơn thay thế nháp chép bill và dòng của hoá đơn [số]; khi hoá đơn thay thế được phát hành, hoá đơn gốc chuyển Đã thay thế" — rồi `ct-info` đối tượng (số hoá đơn, người mua, tổng tiền, ngày lập pháp lý), rồi ô: Lý do* (nhiều dòng, 5 đến 500, đếm ký tự), Số văn bản thoả thuận hoặc thông báo sai sót (≤ 100), Ngày văn bản (ô ngày, không sau ngày hệ thống), dòng nhắc "Hoá đơn đã gửi người mua: nên có văn bản thoả thuận hoặc thông báo sai sót". Footer: `Tạo hoá đơn điều chỉnh nháp` hoặc `Tạo hoá đơn thay thế nháp` (chính, khoá khi lý do chưa hợp lệ hoặc đang xử lý) / `Hủy bỏ`. Lỗi chặn (`ERR-STATE`, quan hệ đang mở, `ERR-BUSY`) hiện `g-note` tông lỗi ở đầu thân, giữ giá trị đã nhập.

**M4 — Hộp huỷ hoá đơn đã phát hành (`dialog-md`, hộp tự dựng).** `g-note` hậu quả "Hoá đơn chuyển sang Đã huỷ, các bill được mở khoá và lập lại được hoá đơn mới; không hoàn tác"; `ct-info` đối tượng (số hoá đơn, người mua, tổng tiền, nhà cung cấp, môi trường); ô Lý do* (5 đến 500), Số văn bản thoả thuận, Ngày văn bản; khi nhà cung cấp không có Huỷ: `g-note` "Nhà cung cấp này chưa hỗ trợ thao tác qua phần mềm, xử lý trên cổng nhà cung cấp rồi ghi nhận" và ô tick "Tôi đã huỷ hoá đơn này trên cổng của nhà cung cấp và đã kiểm tra trạng thái trên cổng". Footer: `Xác nhận huỷ` (nguy hiểm, không nhận focus mặc định, khoá tới khi lý do hợp lệ và đã tick khi cần) / `Hủy bỏ`. Khi nhà cung cấp từ chối: `g-note` tông lỗi với thông điệp rút gọn, giữ hộp.

**M5 — Hộp sửa nháp điều chỉnh (`master-detail-dialog`, `dialog-2xl`).** Đầu hộp: "Hoá đơn điều chỉnh nháp số [mã] của hoá đơn [số gốc]" và nút `Lưu` (chính), `Kiểm tra`, `Xoá nháp`, `Lịch sử`, `Đóng`. Khối cha (`ct-info` chỉ đọc ba cột): Hoá đơn gốc (số, ký hiệu, ngày lập pháp lý), Người mua (chép từ gốc, không sửa được, hiện nguyên văn số giấy tờ theo D90), Tổng gốc; ô sửa được: Lý do*, Số văn bản, Ngày văn bản. Khối con 1 *Bill điều chỉnh khả dụng* (lưới có cột chọn và STT): Mã đặt phòng · Folio · Trang · Số giao dịch Revenue · Tổng Revenue · Có giao dịch điều chỉnh (pill) · Điều kiện (đủ hoặc mã vướng). Khối con 2 *Dòng điều chỉnh* (chỉ xem, KHÔNG ô nhập, không nút Thêm dòng): STT · Mô tả · Số lượng · Tiền trước thuế · Loại thuế · Loại thuế dòng gốc (hiện khi có) · Tiền thuế; dòng có thuế suất khác dòng gốc gắn biểu tượng cảnh báo cam kèm "Thuế suất dòng điều chỉnh khác dòng gốc". Dải tổng cuối hộp, căn phải: Tổng hoá đơn điều chỉnh · Tổng sau điều chỉnh (gốc cộng các điều chỉnh đã phát hành cộng nháp này; đỏ kèm "Tổng sau điều chỉnh không được âm" khi âm). Nháp không còn Draft thì mọi ô chỉ đọc.

**M6 — Hộp chuỗi quan hệ (`detail-dialog`, `dialog-xl`, footer Đóng).** Lưới chỉ đọc: Số hoá đơn hoặc số nháp · Vai trò (Gốc, Điều chỉnh, Thay thế) · Trạng thái (pill) · Ngày ký · Lý do; dòng của hoá đơn đang mở nổi bật; nút `Mở` trên dòng mở hộp chi tiết của F-09-06.

**Hình phác (M1 và M5).**
```
 M1  Điều chỉnh, thay thế và huỷ hoá đơn                                         [Lịch sử]
 Đã phát hành (12) | Đã điều chỉnh (2) | Đã thay thế (1) | Đã huỷ (3) | Tất cả
 STT Số hoá đơn  Ngày lập   Người mua  Tổng tiền   Trạng thái    Quan hệ            Môi trường
  1  C26TAA-17   15/11/2026 Cty ABC    4.620.000   Đã phát hành  Gốc                Thật     [Điều chỉnh][Thay thế][Huỷ][Chuỗi]
  2  C26TAA-18   16/11/2026 Khách lẻ   1.100.000   Đã điều chỉnh Gốc                Thật     [Điều chỉnh][Chuỗi]
 M5 (2xl)  Hoá đơn điều chỉnh nháp số 131 của C26TAA-17        [Lưu][Kiểm tra][Xoá nháp][Lịch sử]
  Gốc C26TAA-17 | Người mua Cty ABC (chép từ gốc) | Tổng gốc 4.620.000 | Lý do* [ Hoàn tiền điều hoà hỏng ]
  Bill điều chỉnh khả dụng:  [x] HD-1001 | Quỹ | 1 | 1 GD | -500.000 | Có GD điều chỉnh | Đủ điều kiện
  Dòng điều chỉnh:  1  Hoàn tiền điều hoà hỏng   -1   -454.545   10% (gốc 10%)   -45.455
  Tổng điều chỉnh -500.000 · Tổng sau điều chỉnh 4.120.000
```

**Điểm cần dev quyết**
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-09-03-1 | Danh sách của chức năng là màn riêng (đúng SRS `M09-F03-VIEW`, bộ lọc mặc định Đã phát hành, nút Điều chỉnh, Thay thế, Huỷ trên dòng), tách khỏi danh sách tra cứu của F-09-06 | Gộp với danh sách tra cứu F-09-06 thành MỘT danh sách hoá đơn có menu hành động: bớt một màn trùng nguồn `EInvoice`, nhưng khác bộ lọc mặc định và quyền theo nút |
| UI-09-03-2 | Điều chỉnh và Thay thế dùng cùng khuôn `form-dialog` `dialog-md` (chỉ khác `g-note` hậu quả và nhãn nút); Huỷ là hộp tự dựng riêng vì có ô tick ghi nhận tay | Một hộp chung có nút chọn loại thao tác: ít màn hơn, nhưng dễ bấm nhầm thao tác nhạy cảm |
| UI-09-03-3 | Hộp sửa nháp điều chỉnh M5 là `master-detail-dialog` `dialog-2xl` với MỘT nút `Lưu` ghi các bill đã chọn, dựng lại dòng, tổng, thuế, số tiền bằng chữ trong một giao dịch (đúng BR-M09-062, BR-M09-094). **Chưa kiểm khung**: `master-detail-dialog` chưa có mẫu biên dịch sống, và khung chuẩn lưu cha trước rồi con từng thao tác (R88 v2 cấm mảng con trong lệnh cha) | Tick hoặc bỏ mỗi bill lưu ngay một giao dịch (khung chuẩn): dòng tự dựng lại sau mỗi lần, nhiều dòng nhật ký, nhưng khớp khung; tổng âm chặn ngay ở thao tác tick |
| UI-09-03-4 | Nút Điều chỉnh, Thay thế, Huỷ không đủ điều kiện hiện khoá kèm lý do trong `title` | Ẩn nút: dòng gọn hơn nhưng người dùng không biết vì sao thiếu nút (nhất là khi nhà cung cấp không hỗ trợ) |
| UI-09-03-5 | Ô tick ghi nhận tay chỉ hiện khi nhà cung cấp của gốc khai không có Huỷ; nút Xác nhận huỷ khoá tới khi tick (đúng BR-M09-127) | Luôn hiện ô tick ở mọi nhà cung cấp: người dùng dễ tick theo thói quen khi nhà cung cấp đã huỷ được qua phần mềm |
| UI-09-03-6 | Ô Ngày văn bản là ô ngày (không giờ), không chọn được ngày sau ngày hệ thống; hai ô văn bản thoả thuận là NÊN, không bắt buộc | Bắt buộc hai ô khi nhà cung cấp đòi (`VIETTEL`, theo dữ liệu bộ chuyển đổi): ít lỗi từ chối nhà cung cấp, nhưng phải khai nhà cung cấp nào đòi (OQ-M09-043) |
| UI-09-03-7 | Chuỗi quan hệ mở ở hộp M6 nhỏ từ nút trên dòng; F-09-06 dùng lại cùng khối trong hộp chi tiết hoá đơn | Chỉ hiện chuỗi trong hộp chi tiết của F-09-06 (bỏ M6): bớt một hộp, nhưng thêm một bước mở hộp lớn |
| UI-09-03-8 | Không có Xuất Excel và Nhập Excel ở M1 (SRS "Không xuất danh sách hoá đơn ra file"); lệch `list.md` (bộ list chuẩn có Xuất Excel) | Thêm `Xuất Excel` theo chuẩn list: thêm endpoint `Export`, ngoài SRS |
| UI-09-03-9 | Cột Quan hệ ở M1 hiện "Gốc", "Điều chỉnh của …", "Thay thế cho …" dạng chữ kèm `title` lý do, không thêm cột riêng cho lý do | Thêm cột Lý do ẩn mặc định: tiện tìm, thêm một cột nhật ký văn bản tự do ở lưới |

## Còn mở
- Giao diện: dev đã duyệt theo mặc định ngày 2026-11-21 (A-81) (đợt 5 MOD-09); điểm khung FE chưa kiểm là UI-09-03-3 (`master-detail-dialog` chưa có mẫu sống, một nút Lưu cho cả con); điểm lệch SRS là UI-09-03-8.
- **Bảng MOD-09 do AI đặt**: `CK_EInvoice_Relation`, `_RelationReason` (từ 5 ký tự), `_TotalAmountPositive` (chỉ điều chỉnh được âm hoặc 0), `_Cancelled`, `_CancelReason`, điều kiện lọc `Status <= 1` của `UX_EInvoice_RelatedInvoiceId_Open` là điểm ◐ dev đã duyệt theo mặc định ngày 2026-11-21 (A-81); `CancelReason` có thể bị ghi thêm vượt 500 ký tự khi ghi nhận tay (BR-M09-053) nên máy chủ cắt cho vừa; `RelationAgreementDate` không sau ngày hệ thống do máy chủ kiểm (không CHECK). **Đưa vào `/security-review`**: nháp điều chỉnh và thay thế chép `BuyerIdCard` nguyên văn của gốc (D90); payload `EInvoiceProviderLog` của lệnh huỷ lưu nguyên văn khoá và token (OQ-M09-068); `ApiSecret` và `Value` khoá riêng của cấu hình gốc (mã hoá ở cột, A-100) được giải mã ở máy chủ để gọi nhà cung cấp, không ghi vào nhật ký.
- **OQ-M09-001** (HD-1, HD-2, HD-3, **OQ-M09-041**, **OQ-M09-042**, **OQ-M09-043**): khả năng huỷ, điều chỉnh, thay thế của ba nhà cung cấp chưa có tài liệu ngoài mã của người dùng: chỉ `FAST` có lệnh huỷ (chưa chạy thật), `MINVOICE` và `VIETTEL` khai không có; điều chỉnh và thay thế cả ba khai không có; đang khai khả năng chưa xác nhận là không có (R-09-03-4), nên thực tế điều chỉnh và thay thế qua phần mềm chưa dùng được cho ba nhà cung cấp đầu tiên cho tới khi có tài liệu.
- **OQ-M09-050**: điều chỉnh hoặc thay thế khi nhà cung cấp không có khả năng đó, hoặc khi khách sạn đã đổi nhà cung cấp sau khi phát hành gốc: đang khoá nút, không có lối ghi nhận tay hoá đơn điều chỉnh hay thay thế làm trên cổng, chỉ Huỷ ghi nhận tay rồi lập hoá đơn mới; kiểm `NHA_CUNG_CAP_KHAC_GOC` ở bước ký.
- **KT-4** (chờ kế toán thuế): bỏ dòng nhập tay, mọi chênh lệch qua sổ cái, thuế suất dòng lấy từ giao dịch của bill điều chỉnh, phạm vi danh sách bill khả dụng là mặc định của module, tổng sau điều chỉnh không âm (R-09-03-8, R-09-03-9). **OQ-M09-003** (KT-1): công thức chia ngược thuế và làm tròn đối xứng cho dòng âm (R-09-03-9).
- **OQ-M09-027** (KT-5): thủ tục khi huỷ, thay thế, điều chỉnh hoá đơn đã gửi người mua (văn bản thoả thuận, thông báo cơ quan thuế): đang NÊN nhập hai ô, không bắt buộc, không chặn; chưa có luồng thông báo cơ quan thuế.
- **OQ-M09-019** (PC-4): bản chép người mua ở nháp điều chỉnh và thay thế là dữ liệu cá nhân; nhật ký chỉ "Tên trường: đã đổi" (R-09-03-24) [AI đề xuất, A-81], lệch SRS D90. **OQ-M09-054**: `IssuedAt` của gốc chính xác tới giây là dữ liệu bộ chuyển đổi cần cho lệnh điều chỉnh, thay thế; phụ thuộc nhà cung cấp trả giờ ở phản hồi phát hành hay phải Tra cứu.
- Giao điểm: tên tệp F-09-03 theo SRS là `…huy-hoa-don-da.md` (phần "da-phat-hanh" bị cắt), còn liên kết ở mục 2.5 của tệp luồng ghi `…huy-hoa-don-da-phat-hanh.md` nên liên kết ở tệp luồng chưa mở được; tệp luồng thuộc phạm vi dev sửa. Ghi giao dịch điều chỉnh vào bill chưa khoá ở F-08-08 (K19); ký và phát hành hoá đơn quan hệ ở F-09-02; chi tiết hoá đơn và GATE-07, GATE-09, GATE-12 ở F-09-06.
- SRS lệch tệp luồng: tác nhân SRS ghi "Kế toán; Quản lý" cho F03 (Quản lý huỷ và xem), tệp luồng gán Kế toán cho K37 và K42 (A-31, A-31); luồng phẳng nên chưa lệch hành vi. Tên quyền K37 `EInvoice/CreateDraft` dùng chung cho hoá đơn thường, điều chỉnh, thay thế trong khi SRS đặt ba mã nhạy cảm riêng (`M09-F03-ADJUST`, `-REPLACE`); mã SRS giữ làm cột truy vết (A-09).
