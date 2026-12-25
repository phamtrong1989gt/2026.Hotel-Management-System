---
id: F-08-11
name: Thu công nợ đối tác
module: FolioLedger
module_no: 8
actor: KE_TOAN — Kế toán
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §2.2 §3, doc/modules/MOD-08_giao-dich-folio/04_F11_thu-cong-no-doi-tac.md, doc/modules/MOD-08_giao-dich-folio/01_quy-tac-chung.md, doc/modules/MOD-08_giao-dich-folio/05_du-lieu.md, doc/modules/MOD-08_giao-dich-folio/06_tich-hop.md, doc/modules/MOD-08_giao-dich-folio/07_nghiem-thu_F11.md, doc/modules/MOD-08_giao-dich-folio/08_diem-mo.md, A-09, A-10, A-22, A-23, A-24, A-55, A-59, A-60, A-62, A-67, A-70, Q-62, Q-63, OQ-M08-031, DC-01, DC-08, DC-09, DC-14, GATE-06, TX-19, CMD-06, XF-21, XF-30, VW-01, VW-09, VW-20, INV-01, INV-02, INV-16, INV-19, INV-37, EP-14, CF-31, D13, D21, D75, D85, D88, D89, D91]
tables:
  - sql-table/PartnerReceipt.sql | doc-ghi
  - sql-table/PartnerReceiptAllocation.sql | doc-ghi
  - sql-table/Transaction.sql | chi-doc
  - sql-table/Reservation.sql | chi-doc
  - sql-table/Partner.sql | chi-doc
  - sql-table/Service.sql | chi-doc
  - sql-table/ServiceType.sql | chi-doc
  - sql-table/TimeSystem.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
  - sql-table/CommandRequest.sql | doc-ghi
enums: [EPartnerReceiptKind, EServiceNature, EPaymentKind, EProcessLogAction]
open: []
---

# F-08-11 — Thu công nợ đối tác

## Mục tiêu
Cho kế toán thu tiền công nợ của đối tác (các giao dịch Receivable ghi ở F-08-03 hoặc F-08-08) bằng phiếu thu KHÔNG gắn đơn, phân bổ vào các giao dịch Receivable cũ nhất; theo dõi công nợ còn lại và tuổi nợ của từng đối tác; và đảo phiếu khi ghi sai. Phiếu chỉ ghi thêm và không đổi bill của đơn (XF-30). Số công nợ, dư chưa phân bổ, bốn thẻ tuổi nợ và phần còn nợ của từng Receivable còn được công bố cho báo cáo công nợ (VW-20, MOD-15).

Chức năng là chức năng của hai key ở luồng 2 (tệp luồng `16_NEW_BusinessFlow.md` mục 2.2 và §3), tác nhân Kế toán (`KE_TOAN`, A-22; SRS ghi Thu ngân và Kế toán):

| Key | Tên | Hành động nhật ký | Trạng thái (từ → sang) | Quyền ở tệp luồng |
|---|---|---|---|---|
| **K20** | Thu công nợ đối tác (ghi phiếu thu) | `CreatePartnerReceipt` | — → `PT.DaGhi` | `PartnerReceipt/Create` |
| **K21** | Đảo phiếu thu công nợ | `ReversePartnerReceipt` | `PT.DaGhi` → `PT.DaDao` | `PartnerReceipt/Reverse` |

Xem công nợ, tuổi nợ, bảng Receivable còn nợ, bảng phiếu thu và chi tiết phiếu là thao tác chỉ xem, không phải key. Phiếu đảo (`Kind` 1) là bản ghi do K21 tạo, không có trạng thái riêng và không đảo được. Trạng thái của phiếu thu không có cột lưu: suy từ việc có phiếu đảo trỏ về nó hay không (A-24).

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO, chọn một khách sạn và có vai trò gán đủ quyền (quyền theo `Controller/Action` ở SSO, A-09; luồng phẳng D12). Công nợ, phiếu thu và phân bổ tính theo khách sạn đã chọn (A-10, D13).
- Khách sạn có ít nhất một dịch vụ Payment không tiền mặt (`IsCash` false) đang Sử dụng; thiếu thì không lập được phiếu thu.
- Đối tác có công nợ còn lại lớn hơn 0 khi lập phiếu thu, khác đối tác mặc định Khách lẻ (`IsDefault` false), cùng `HotelId` với khách sạn đã chọn (D75).
- Ngày hệ thống hiện tại đọc được từ MOD-11 (VW-01, `TimeSystem`); lệnh ghi mang `ExpectedDate` là ngày người dùng thấy lúc mở hộp thoại.
- Phiếu đảo cần phiếu thu (`Kind` 0) chưa bị đảo.
- Các giao dịch Receivable do F-08-03 (ghi công nợ đối tác) và F-08-08 (điều chỉnh) tạo; đối tác đọc qua VW-09 (F-03-02). Phiếu không gắn ca nên không đọc bảng ca (MOD-10; bảng `Shift` đã có ở `sql-table/`, A-72).

## Luồng chính
**Xem công nợ đối tác** (M08-F11-VIEW; thao tác chỉ xem, không phải key)
1. Người dùng mở màn Công nợ đối tác: hệ thống hiện danh sách đối tác có công nợ khác 0 ở khách sạn đã chọn (lựa chọn mặc định «Còn nợ»; đổi sang «Hết nợ» hoặc «Tất cả» để xem cả đối tác đã thu hết), phân trang ở máy chủ (DC-14), kèm công nợ còn lại; gõ vào ô tìm ở cột Mã hoặc Tên để thu hẹp, về trang 1.
2. Chọn một đối tác: hệ thống hiện công nợ còn lại, bốn thẻ tuổi nợ (0 đến 30, 31 đến 60, 61 đến 90, trên 90 ngày), dòng Dư chưa phân bổ, bảng giao dịch Receivable còn nợ và bảng phiếu thu của đối tác.
3. Bấm một phiếu thu: dòng phiếu mở rộng tại chỗ, hiện thông tin phiếu và các dòng phân bổ.

**Thu công nợ — key K20 `CreatePartnerReceipt` (— → `PT.DaGhi`)** (M08-F11-ADD_RECEIPT)
1. Người dùng bấm THU CÔNG NỢ trên đối tác (nút khoá khi là Khách lẻ hoặc công nợ bằng 0): hộp thoại mở, giao diện đọc ngày hệ thống làm `ExpectedDate` và sinh MỘT `RequestId` cho ý định này.
2. Chọn dịch vụ (Payment không tiền mặt), nhập số tiền, mã tham chiếu (bắt buộc khi dịch vụ có cờ `RequirePaymentRef`), ghi chú; hệ thống đề xuất phân bổ số tiền vào các Receivable còn nợ từ cũ nhất đến mới nhất; nút TỰ PHÂN BỔ chạy lại đề xuất.
3. Người dùng sửa số phân bổ từng dòng nếu cần (từ 0 tới phần còn nợ), bấm XÁC NHẬN THỰC HIỆN rồi xác nhận ở hộp xác nhận.
4. Máy chủ tra `RequestId` (đã có kết quả thì trả kết quả cũ), kiểm `ExpectedDate`, rồi trong MỘT giao dịch TX-19: khoá chia sẻ `TimeSystem`, khoá độc quyền `Partner` của đối tác, khoá độc quyền các giao dịch Receivable được phân bổ theo `Id` tăng dần; kiểm lại số tiền so với công nợ còn lại tính lại và phần còn nợ từng Receivable; ghi `PartnerReceipt` (`Kind` 0) và `PartnerReceiptAllocation` mang `DateSystem` đọc lúc commit; lõi ghi nhật ký cùng giao dịch.
5. Đóng hộp, nạp lại công nợ, thẻ tuổi nợ và hai bảng của đối tác.

**Đảo phiếu — key K21 `ReversePartnerReceipt` (`PT.DaGhi` → `PT.DaDao`)** (M08-F11-REVERSE)
1. Người dùng bấm ĐẢO PHIẾU trên dòng một phiếu thu chưa bị đảo: hộp lý do mở (giao diện sinh `RequestId` và `ExpectedDate`), nhập lý do bắt buộc.
2. Bấm XÁC NHẬN THỰC HIỆN: máy chủ chạy cùng ranh giới TX-19, ghi phiếu `Kind` 1 có `Amount` bằng `Amount` phiếu gốc, `ReversesReceiptId` trỏ phiếu gốc, lý do ở `Note`; phiếu gốc và phân bổ giữ nguyên nhưng thôi tính vào công nợ; lõi ghi nhật ký cùng giao dịch.
3. Công nợ của đối tác trở lại như trước phiếu gốc; phần còn nợ của các Receivable đã phân bổ trở lại.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-08-11-1 | Chức năng thuộc hai key: K20 `CreatePartnerReceipt` (— → `PT.DaGhi`, quyền `PartnerReceipt/Create`) và K21 `ReversePartnerReceipt` (`PT.DaGhi` → `PT.DaDao`, quyền `PartnerReceipt/Reverse`), tác nhân KE_TOAN; mỗi key đổi trạng thái hồ sơ phiếu thu đúng như bảng ở Mục tiêu và ghi nhật ký với đúng hành động đó. Xem công nợ là thao tác chỉ xem, không có key. | 16_NEW_BusinessFlow §3, A-22, A-24, BR-M08-128, BR-M08-134 |
| R-08-11-2 | Phiếu thu không có cột trạng thái: `PT.DaGhi` là phiếu `Kind` 0 chưa có phiếu `Kind` 1 trỏ về nó (`ReversesReceiptId`); `PT.DaDao` là phiếu `Kind` 0 đã có phiếu đảo; phiếu đảo `Kind` 1 không có trạng thái riêng và không đảo được. Mỗi phiếu thu bị đảo tối đa một lần (chỉ mục duy nhất `UX_PartnerReceipt_ReversesReceiptId` là chốt cuối ở CSDL). | A-24, BR-M08-134, PartnerReceipt.sql |
| R-08-11-3 | Chức năng chỉ xử lý khách sạn đã chọn: `PartnerReceipt` và `PartnerReceiptAllocation` mang `HotelId` bất biến; đối tác, phiếu thu và mọi giao dịch Receivable được phân bổ PHẢI cùng `HotelId`; máy chủ từ chối lập phiếu cho đối tác thuộc khách sạn khác, kể cả gọi thẳng API; công nợ của đối tác tính trong khách sạn của đối tác. | BR-M08-127, INV-05, INV-37, D21, D75, A-10 |
| R-08-11-4 | Chỉ đối tác khác đối tác mặc định Khách lẻ (`IsDefault` false, đọc qua VW-09) và còn công nợ lớn hơn 0 mới thu được; đối tác mặc định hoặc không còn công nợ thì chặn "Đối tác không có công nợ cần thu" và nút THU CÔNG NỢ khoá. | BR-M08-127, AC-M08-169 |
| R-08-11-5 | Đối tác ở trạng thái Ngừng sử dụng mà còn công nợ lớn hơn 0 vẫn hiện trong danh sách công nợ, lập được phiếu thu và đảo phiếu được vì công nợ thật vẫn phải thu; đối tác có công nợ bằng 0 không hiện ở lựa chọn mặc định «Còn nợ», chỉ hiện khi người dùng chọn «Hết nợ» hoặc «Tất cả» và đối tác đã có khoản công nợ hoặc phiếu thu (để mở lại phiếu đã ghi và đảo được). | BR-M08-221, BR-M08-127, AC-M08-371, [dev yêu cầu 2026-12-13] |
| R-08-11-6 | Phiếu thu KHÔNG gắn đơn và KHÔNG đổi bill của đơn: bill của đơn vẫn bằng 0 và đơn vẫn thoả DC-16; việc thu tiền chỉ giảm công nợ phải thu của đối tác. Phiếu không phải `Transaction` và không dùng tiền mặt nên không gắn `ShiftId`. | BR-M08-127, BR-M08-128, XF-30, AC-M08-172 |
| R-08-11-7 | MOD-06 chặn đổi đối tác của đơn (chức năng Sửa đơn F-06-04) khi cờ `EverHadReceivable` của VW-06 true, kể cả khi Receivable đã đảo dấu bằng F-08-08 hoặc đã huỷ; vì công nợ tính theo đối tác hiện tại của đơn và theo `AsOfDate`, nên `Reservation.PartnerId` không đổi sau khi đã ghi công nợ và công nợ theo `PartnerId` luôn khớp phiếu thu giữ `PartnerId` lúc lập; nhập nhầm đối tác sau khi đã ghi công nợ xử lý ngoài phần mềm. | BR-M08-127, BR-M08-129, XF-21 bước 6, D85, D89 |
| R-08-11-8 | Phiếu thu và phân bổ chỉ ghi thêm (INV-01): KHÔNG sửa và KHÔNG xoá; giao diện không có nút Sửa hay Xoá phiếu và máy chủ từ chối lệnh sửa hoặc xoá gọi thẳng; sai thì ghi phiếu đảo. | BR-M08-128, BR-M08-002, INV-01, AC-M08-174 |
| R-08-11-9 | Cột của phiếu: `Kind` 0 (phiếu thu) hoặc 1 (phiếu đảo); `Amount` luôn dương, số nguyên đồng; `ReversesReceiptId` chỉ có ở phiếu đảo; `DateSystem` là ngày hệ thống đọc lúc commit, không phải ngày đồng hồ; `CreatedDate` là thời điểm ghi thật, `CreatedUser` là người đang đăng nhập (dữ liệu nạp ghi 0). Hai bảng chỉ có `CreatedDate`, `CreatedUser` (biến thể AUD2), không có `UpdatedDate`, `UpdatedUser`, `Status`. | BR-M08-128, BR-M08-007, BR-M08-111, A-59 |
| R-08-11-10 | Công nợ còn lại của một đối tác tại khách sạn, tính tại ngày D, bằng số đối của tổng `Total` CÓ DẤU của các giao dịch Receivable hiệu lực (chưa huỷ, không ở trang 100) có `DateSystem` không sau D của các đơn của đối tác (theo `Reservation.PartnerId` hiện tại), trừ tổng `Amount` các phiếu thu (`Kind` 0) cộng tổng `Amount` các phiếu đảo (`Kind` 1) của đối tác có `DateSystem` không sau D; luôn tính ra, không lưu. Màn của chức năng luôn dùng D là ngày hệ thống hiện tại. | BR-M08-129, INV-02, DC-09, GAP-26 |
| R-08-11-11 | Phần còn nợ của một giao dịch Receivable gốc (không phải dòng đối ứng) có `DateSystem` không sau D bằng giá trị tuyệt đối của `Total` trừ phần đã đảo dấu (giá trị của dòng đối ứng hiệu lực trỏ về gốc bằng `ReferentId` có `DateSystem` không sau D) trừ tổng phân bổ của các phiếu thu chưa bị đảo tại D; dòng đối ứng không hiện thành một khoản nợ riêng. Phiếu thu chưa bị đảo tại D là phiếu `Kind` 0 có `DateSystem` không sau D và không có phiếu đảo `DateSystem` không sau D trỏ tới. | BR-M08-129, BR-M08-135, D91 |
| R-08-11-12 | Dư chưa phân bổ của đối tác bằng tổng (`Amount` trừ tổng phân bổ) của các phiếu thu chưa bị đảo tại D; công nợ còn lại bằng tổng phần còn nợ của các Receivable trừ dư chưa phân bổ. | BR-M08-129 |
| R-08-11-13 | Cặp gốc và dòng đảo dấu của HUỶ (cùng `DateSystem`, cùng ở trang 100) không vào tổng; cặp gốc và dòng đối ứng của ĐẢO DẤU ngày đã đóng (F-08-08, điểm c) khác `DateSystem` (dòng đối ứng mang ngày hệ thống lúc đảo), nên công nợ tại D trước ngày đảo vẫn tính gốc và từ ngày đảo cộng ra 0. | BR-M08-129, BR-M08-095, BR-M08-060 |
| R-08-11-14 | Tuổi nợ của phần còn nợ của một Receivable là số ngày từ `DateSystem` của giao dịch đến D (tới `AsOfDate` khi `AsOfDate` có giá trị không sau ngày hệ thống hiện tại). Bốn thẻ: 0 đến 30, 31 đến 60, 61 đến 90, trên 90 ngày; mỗi thẻ là tổng phần còn nợ của các Receivable có tuổi thuộc thẻ. Dư chưa phân bổ hiện thành một dòng riêng, không thuộc thẻ nào. | BR-M08-130, XF-30 bước 1, DC-01, AC-M08-167 |
| R-08-11-15 | Phiếu thu dùng một dịch vụ đang Sử dụng, cùng `HotelId`, `Nature` 1, `PaymentKind` Payment (0) và `IsCash` false (chuyển khoản, thẻ); dịch vụ Deposit, Refund, Receivable không chọn được. | BR-M08-131, GATE-09, EP-14 |
| R-08-11-16 | Danh sách dịch vụ chọn được rỗng thì chặn "Khách sạn chưa cấu hình dịch vụ thanh toán không tiền mặt". | BR-M08-131, AC-M08-169 |
| R-08-11-17 | Dịch vụ `IsCash` true bị chặn "Thu công nợ bằng tiền mặt chưa hỗ trợ" kèm hướng dẫn: "Đối tác trả tiền mặt tại quầy: nên đề nghị đối tác chuyển khoản; nếu đã nhận tiền mặt thì ghi nhận ngoài phần mềm, két sẽ thừa đúng số tiền đó nên người đóng ca ghi giải trình ở lý do chênh lệch của ca (MOD-10)". Mở thu tiền mặt (phiếu gắn ca, tính vào tiền kỳ vọng của ca) để đợt nâng cấp. | BR-M08-204, BR-M08-131, OQ-M08-023 (đã đóng), D85, D89 |
| R-08-11-18 | Số tiền (`Amount`) là số nguyên đồng lớn hơn 0, tối đa 9.999.999.999.999; bằng 0 thì chặn "Số tiền không thể bằng 0". | BR-M08-131, PartnerReceipt.sql |
| R-08-11-19 | Số tiền KHÔNG vượt công nợ còn lại của đối tác: vượt thì chặn "Số tiền vượt công nợ còn lại [X]" (X là công nợ còn lại); kiểm này chạy lại dưới khoá `Partner` độc quyền lúc commit: công nợ còn lại tính lại nhỏ hơn số tiền phiếu thì `ERR-STATE` kèm cùng thông điệp với X tính lại. Mặc định chặn thu vượt; dư chưa phân bổ chỉ phát sinh khi người dùng phân bổ ít hơn số tiền phiếu. | BR-M08-131, BR-M08-133, OQ-M08-031 |
| R-08-11-20 | `PaymentRef` tối đa 50 ký tự; BẮT BUỘC khi `Service.RequirePaymentRef` của dịch vụ đã chọn là true (mặc định true cho dịch vụ Payment không `IsCash`), 1 đến 50 ký tự sau khi cắt khoảng trắng hai đầu: thiếu thì nút XÁC NHẬN THỰC HIỆN khoá và máy chủ chặn "Hãy nhập mã tham chiếu thanh toán", không ghi `PartnerReceipt` hay `PartnerReceiptAllocation` nào; cờ false thì trống được. | BR-M08-192, BR-M08-188, BR-M08-131, D88, CMD-06 |
| R-08-11-21 | Đã có phiếu thu hoặc giao dịch Payment hiệu lực trùng (`HotelId`, `ServiceId`, `PaymentRef`) thì cảnh báo mềm như khi ghi thanh toán (F-08-03): cho ghi sau khi người dùng xác nhận. | BR-M08-131, BR-M08-118, AC-M08-174 |
| R-08-11-22 | `Note` không bắt buộc, tối đa 500 ký tự. | BR-M08-131, PartnerReceipt.sql |
| R-08-11-23 | Hệ thống đề xuất phân bổ số tiền phiếu vào các giao dịch Receivable còn nợ của đối tác từ cũ nhất đến mới nhất (theo `DateSystem` rồi `Id` tăng dần), mỗi giao dịch tối đa phần còn nợ; nút TỰ PHÂN BỔ chạy lại đề xuất. | BR-M08-132, XF-30 bước 2 |
| R-08-11-24 | Người dùng sửa được số phân bổ của từng dòng (từ 0 tới phần còn nợ) hoặc bỏ dòng; tổng phân bổ KHÔNG ĐƯỢC vượt số tiền phiếu, vượt thì chặn "Tổng phân bổ vượt số tiền phiếu". | BR-M08-132, AC-M08-168 |
| R-08-11-25 | Số phân bổ của một dòng âm, không phải số nguyên đồng hoặc vượt phần còn nợ của dòng thì chặn "Số phân bổ từ 0 đến phần còn nợ của giao dịch [X]" với X là phần còn nợ của giao dịch đó. | BR-M08-132, D89, AC-M08-306 |
| R-08-11-26 | Mỗi dòng phân bổ chỉ trỏ tới giao dịch Receivable (`Nature` Payment, `PaymentKind` 3) của CÙNG đối tác và cùng `HotelId`; dòng có số phân bổ 0 bị bỏ khỏi lệnh và KHÔNG ghi `PartnerReceiptAllocation` (mọi dòng ghi có `Amount` lớn hơn 0); mỗi phiếu có tối đa một dòng phân bổ cho mỗi giao dịch; tổng phân bổ có thể bằng 0 (phiếu chỉ ghi dư chưa phân bổ). | BR-M08-132, BR-M08-221, INV-16, PartnerReceiptAllocation.sql |
| R-08-11-27 | Mỗi phiếu có tối đa 200 dòng phân bổ: lệnh có hơn 200 dòng bị chặn "Phiếu tối đa 200 dòng phân bổ, hãy chia thành nhiều phiếu" và không ghi gì; nút TỰ PHÂN BỔ đề xuất tối đa 200 dòng cũ nhất; bảng phân bổ phân trang 50 dòng (DC-14). | BR-M08-221, DC-14, AC-M08-370 |
| R-08-11-28 | Phần số tiền chưa phân bổ hết là dư chưa phân bổ của phiếu (bằng số tiền trừ tổng phân bổ), được ghi nhận và hiện ở màn công nợ; chưa có chức năng phân bổ phần dư về sau, muốn phân bổ lại thì đảo phiếu rồi lập phiếu mới. | BR-M08-132, BR-M08-129 |
| R-08-11-29 | Ghi phiếu thu là một đơn vị nguyên tử (CMD-06, TX-19): khoá chia sẻ `TimeSystem` của khách sạn, rồi khoá `Partner` ĐỘC QUYỀN của đối tác nhận phiếu (sau `TimeSystem`, trước `Transaction`), rồi khoá độc quyền các giao dịch Receivable được phân bổ theo `Id` tăng dần, rồi kiểm lại và ghi `PartnerReceipt` cùng `PartnerReceiptAllocation` mang `DateSystem` là ngày hệ thống đọc lúc commit. Phiếu không giữ khoá `Reservation` vì không gắn đơn. | BR-M08-133, BR-M08-015, TX-19, CMD-06, D91 |
| R-08-11-30 | Dưới khoá `Partner`, máy chủ kiểm lại số tiền phiếu không vượt công nợ còn lại tính lại và phần còn nợ của từng Receivable: một Receivable đã bị phiếu khác phân bổ hết giữa lúc mở và lúc lưu thì `ERR-STATE` và không ghi gì. | BR-M08-133, AC-M08-171 |
| R-08-11-31 | Hai phiên cùng thu cho cùng một Receivable cho đúng một kết quả hợp lệ, không phân bổ quá phần còn nợ; hai phiên cùng đối tác phân bổ khác nhau chạy tuần tự nhờ khoá `Partner`, nên tổng các phiếu không vượt công nợ và công nợ của đối tác không âm. | BR-M08-133, AC-M08-349, AC-M08-171 |
| R-08-11-32 | Lệnh ghi mang `RequestId` do giao diện sinh MỘT lần khi mở hộp thoại, giữ khi bấm lại, gửi lại hoặc tải lại, chỉ sinh lại sau lần ghi thành công hoặc `ERR-STATE`; máy chủ chỉ lưu kết quả Thành công và `ERR-STATE` theo (`HotelId`, `RequestId`) ở `CommandRequest`; gửi lại cùng `RequestId` trả kết quả lần đầu (`ERR-DUP`), không ghi lần hai. | BR-M08-013, BR-M08-133, DC-08, INV-19, CommandRequest.sql |
| R-08-11-33 | Lệnh ghi (phiếu thu và phiếu đảo) mang `ExpectedDate` BẮT BUỘC là ngày hệ thống người dùng thấy lúc mở hộp thoại: ngày hệ thống đã đổi thì `ERR-DAY` và không ghi gì; thiếu hoặc không hợp lệ thì `ERR-INPUT` "Lệnh thiếu ngày hệ thống hoặc ngày không hợp lệ, hãy tải lại màn hình rồi làm lại", từ chối trước khi lấy khoá; hai kết quả này không lưu theo `RequestId`. | BR-M08-007, BR-M08-133, BR-M08-134, AC-M08-351 |
| R-08-11-34 | Chờ khoá chia sẻ `TimeSystem` mà Đóng ngày, Mở lại ngày hoặc Sửa ngày giữ quá CF-31 giây cộng 5 giây (`Hotel.GateRunTimeoutSeconds`) thì `ERR-BUSY` "Hệ thống đang đóng ngày, thử lại sau ít phút": không ghi phiếu, phân bổ hay phiếu đảo nào, hộp thoại và `RequestId` giữ nguyên, kết quả không lưu theo `RequestId` nên gửi lại vẫn chạy thật. | BR-M08-014, BR-M08-013, AC-M08-350, CF-31 |
| R-08-11-35 | Phiếu đảo: người dùng chọn một phiếu thu (`Kind` 0) chưa bị đảo và nhập lý do BẮT BUỘC (tối đa 500 ký tự, lưu ở `Note` của phiếu đảo); hệ thống ghi phiếu `Kind` 1 có `Amount` bằng `Amount` của phiếu gốc và `ReversesReceiptId` trỏ phiếu gốc, theo cùng ranh giới TX-19; lệnh đảo mang `RequestId` của hộp thoại và `ExpectedDate` bắt buộc như phiếu thu. | BR-M08-134, BR-M08-013, BR-M08-007, AC-M08-170 |
| R-08-11-36 | Không đảo phiếu đảo và không đảo một phần; đảo phiếu thu đã bị đảo bị chặn; muốn sửa thì đảo rồi lập phiếu mới. Nút ĐẢO PHIẾU khoá khi phiếu đã bị đảo, khi phiếu là phiếu đảo, khi chưa nhập lý do hoặc đang xử lý. | BR-M08-134, AC-M08-170 |
| R-08-11-37 | Sau phiếu đảo, phiếu gốc và phân bổ của nó giữ nguyên (không xoá) nhưng không còn tính vào công nợ: công nợ của đối tác trở lại như trước phiếu gốc và phần còn nợ của các Receivable đã phân bổ trở lại. Phiếu đảo KHÔNG có dòng phân bổ riêng, không có ô mã tham chiếu và không bị kiểm cờ `RequirePaymentRef`; phiếu thu cũ chưa có mã không bị kiểm lại khi đảo. | BR-M08-134, BR-M08-192, PartnerReceiptAllocation.sql |
| R-08-11-38 | Đảo phiếu là hành động nhạy cảm có mã riêng `M08-F11-REVERSE` để lõi cấu hình quyền về sau (tên quyền `PartnerReceipt/Reverse`); giai đoạn 1 luồng phẳng, vai trò quản trị có tất cả quyền (D12); mã truy vết SRS không dùng làm tên quyền. | BR-M08-021, A-09, D12 |
| R-08-11-39 | Giao dịch Receivable đã được phân bổ bởi một phiếu thu chưa bị đảo thì KHÔNG huỷ được ở F-08-04 và KHÔNG đảo dấu được ở F-08-08: lệnh bị từ chối cả lệnh bằng "Khoản công nợ đã có phiếu thu phân bổ, đảo phiếu thu trước"; sau khi đảo phiếu thu (K21) thì huỷ và đảo dấu được. Kiểm dưới khoá độc quyền giao dịch gốc và khoá Receivable độc quyền của TX-19, nên huỷ, đảo dấu và lập phiếu thu đồng thời cho cùng một Receivable cho đúng một kết quả hợp lệ. | BR-M08-136, BR-M08-060, XF-22 bước 2, TX-07, TX-19 |
| R-08-11-40 | Chuyển trang hoặc chuyển Folio giao dịch Receivable không ảnh hưởng phân bổ vì phân bổ trỏ theo mã giao dịch. | BR-M08-136 |
| R-08-11-41 | Điều kiện nút: THU CÔNG NỢ khoá khi đối tác là Khách lẻ hoặc công nợ còn lại bằng 0; XÁC NHẬN THỰC HIỆN của phiếu thu khoá khi dịch vụ là `IsCash`, số tiền chưa hợp lệ, mã tham chiếu còn trống khi dịch vụ có cờ `RequirePaymentRef` true, tổng phân bổ vượt số tiền, hoặc đang xử lý; mọi kiểm này máy chủ chạy lại. | 04_F11 bảng Hành động, BR-M08-131, BR-M08-132, BR-M08-192 |
| R-08-11-42 | Danh sách đối tác ở khách sạn đã chọn, mặc định chỉ đối tác có công nợ khác 0 («Còn nợ»); chọn được «Hết nợ» (công nợ bằng 0, đã có khoản công nợ hoặc phiếu thu) và «Tất cả»; phân trang, lọc và đếm ở máy chủ (DC-14, mặc định 50 dòng, tối đa 100), tìm theo tên hoặc mã đối tác; chỉ đối tác cùng `HotelId` hiện và chọn được. | BR-M08-127, BR-M08-221, DC-14, AC-M08-250, [dev yêu cầu 2026-12-13] |
| R-08-11-43 | VW-20 (Thu công nợ đối tác) chỉ đọc, công bố cho MOD-15: `PartnerReceipt` và `PartnerReceiptAllocation`, công nợ còn lại, dư chưa phân bổ, bốn thẻ tuổi nợ và phần còn nợ của từng giao dịch Receivable (`TransactionId`, `DateSystem`, số tiền là giá trị tuyệt đối của `Total`, phần đã đảo dấu, tổng phân bổ của các phiếu thu chưa bị đảo, phần còn nợ; kể cả dòng còn nợ bằng 0), mỗi dòng mang thêm `ReservationId` của đơn chứa giao dịch; phân trang DC-14 (50 dòng, tối đa 100); cột chỉ thêm, không đổi nghĩa (CR-01). | BR-M08-135, VW-20, DC-14, CR-01 |
| R-08-11-44 | Tham số `AsOfDate` của VW-20 (trống, hoặc sau ngày hệ thống hiện tại, là ngày hệ thống hiện tại) làm công nợ, tuổi nợ và phần còn nợ tính theo giao dịch, phiếu thu và phiếu đảo có `DateSystem` không sau `AsOfDate`, và tuổi nợ tính tới `AsOfDate`. | BR-M08-135, BR-M08-129, BR-M08-130, OQ-M08-035 (đã đóng) |
| R-08-11-45 | Dòng phần còn nợ của VW-20 lọc được theo danh sách tối đa 100 `ReservationId` mỗi lần: danh sách đã nêu mà rỗng thì từ chối "Danh sách đơn không được rỗng", quá 100 mã thì từ chối "Danh sách đơn tối đa 100 mã", mã trùng tính một lần, mã đơn của khách sạn khác không tạo dòng; bộ lọc chỉ thu hẹp dòng phần còn nợ, không đổi công nợ còn lại và tuổi nợ của đối tác. | BR-M08-135, BR-M08-184, AC-M08-311 |
| R-08-11-46 | Phiếu thu và phiếu đảo ở VW-20 lọc được theo khoảng `DateSystem` (`FromDate`, `ToDate`, hai đầu tính cả, tối đa 366 ngày): `FromDate` lớn hơn `ToDate` thì từ chối "Từ ngày không được lớn hơn đến ngày", quá 366 ngày thì từ chối "Khoảng ngày tối đa là 366 ngày, hai đầu tính cả"; trả `Kind`, `Amount`, `DateSystem` của từng phiếu; bộ lọc chỉ thu hẹp danh sách phiếu, không đổi công nợ còn lại, dư chưa phân bổ và tuổi nợ. | BR-M08-135, AC-M08-396 |
| R-08-11-47 | Với GATE-06 (Mở lại ngày, Sửa ngày hệ thống; F-11-03, F-11-05): phiếu thu gốc (`Kind` 0) chưa bị đảo mang `DateSystem` từ `FromDate` trở đi tính vào vướng `GIAO_DICH_NGAY_MOI`; phiếu đảo (`Kind` 1) KHÔNG BAO GIỜ tính, phiếu thu đã bị đảo không tính; chấp nhận phiếu đảo mang ngày lớn hơn ngày hệ thống sau Mở lại ngày vì công nợ tính theo `AsOfDate`. | BR-M08-106, GATE-06, OQ-M08-041 (đã đóng), OQ-M08-069 (đã đóng), AC-M08-348 |
| R-08-11-48 | Với bộ kiểm Đóng ngày (F-08-09): phiếu thu và phân bổ là đối tượng của NA-23 `CONG_NO_DOI_TAC_LECH` (tổng phân bổ vượt `Amount`, vượt giá trị tuyệt đối `Total` của Receivable, hoặc Receivable của đối tác Khách lẻ) và của NA-21 `GHI_SAI_NGAY` (phiếu mang ngày lớn hơn D, trừ phiếu đảo và phiếu thu gốc đã đảo mang ngày của ngày đã Mở lại); lối mở chỗ sửa là phiếu thu để đảo phiếu. | BR-M08-167, BR-M08-165, BR-M08-171 |
| R-08-11-49 | Nhật ký ghi vào `adm.Log` của lõi, cùng giao dịch với dữ liệu nghiệp vụ: K20 ghi MỘT dòng thao tác `CreatePartnerReceipt` mỗi phiếu thu, `ObjectType` / `ObjectId` = chức năng / `PartnerReceipt.Id`, `DepartmentId` = khách sạn; dòng nêu mã đối tác (`PartnerId`), dịch vụ, số tiền, mã tham chiếu và số dòng phân bổ. | BR-M08-020, A-67, A-56 [AI đề xuất nội dung chuỗi] |
| R-08-11-50 | K21 ghi MỘT dòng thao tác `ReversePartnerReceipt` mỗi phiếu đảo kèm lý do, mã phiếu gốc và mã phiếu đảo, cùng giao dịch với phiếu đảo. | BR-M08-020, BR-M08-134, A-67 [AI đề xuất nội dung chuỗi] |
| R-08-11-51 | Dòng nhật ký của hai key KHÔNG chép tên, điện thoại, email, địa chỉ hay mã số thuế của đối tác (đối tác tạo từ khách là bản chép dữ liệu cá nhân, F-03-03), chỉ nêu `PartnerId`, số tiền, mã tham chiếu và mã phiếu; lý do đảo là chữ nhập tay của người dùng, ghi nguyên văn. `adm.Log` chỉ ghi thêm, không xoá. | Q-62, A-67 [AI đề xuất] |
| R-08-11-52 | Chức năng KHÔNG thu tiền mặt, KHÔNG gắn ca, KHÔNG thu vượt công nợ, KHÔNG phân bổ phần dư về sau, KHÔNG sửa hay xoá phiếu; không phát và không nhận sự kiện (không dùng outbox [chờ A-55]); không in. Có Xuất Excel ở hai chỗ, chỉ đọc và ghi nhật ký «Kết xuất dữ liệu» của lõi: danh sách đối tác theo bộ lọc đang chọn (không xuất theo dòng tích), và các khoản công nợ của một đối tác theo đúng công tắc «Cả khoản đã trả» (không gồm danh sách phiếu thu). | BR-M08-204, BR-M08-131, BR-M08-132, BR-M08-128, EP-14, [dev yêu cầu 2026-12-13] |
| R-08-11-53 | Quyền theo `Controller/Action` ở SSO (A-09): K20 `PartnerReceipt/Create`, K21 `PartnerReceipt/Reverse`, màn xem công nợ `PartnerReceipt/Index` [AI đề xuất], Xuất Excel `PartnerReceipt/Export`. Mã truy vết SRS (không dùng làm tên quyền): M08-F11-VIEW, M08-F11-ADD_RECEIPT, M08-F11-REVERSE. | A-09, D12, 16_NEW_BusinessFlow §3 |
| R-08-11-54 | **[MỚI 2026-12-23, dev chốt mặc định; Folio #86]** Huỷ giao dịch Receivable (F-08-04) mà công nợ đối tác SAU huỷ nhỏ hơn 0 (phiếu thu đã thu KHÔNG phân bổ vào Receivable đó, nên tổng thu vượt tổng nợ còn lại) thì từ chối cả lệnh, mã `DEBT_NEGATIVE_AFTER_CANCEL`, câu báo "Huỷ khoản này làm công nợ đối tác âm [số tiền], đảo phiếu thu đã thu dư trước" [AI đề xuất mã và câu; số tiền viết kiểu Việt Nam]. Công nợ sau huỷ = công nợ hiện tại theo cùng công thức R-08-11-10 cộng tổng `Total` (âm) của các Receivable cùng đối tác trong lệnh (cộng gộp theo đối tác; công nợ sau huỷ đúng bằng 0 vẫn huỷ được; Receivable đã bị chặn bởi R-08-11-39 không tính lại; chỉ xét đối tác mà việc huỷ làm công nợ giảm). Cùng điều kiện «công nợ không âm» của DEV CHỐT 2 (R-08-11-19: phiếu thu không vượt công nợ còn lại). Kiểm DƯỚI khoá độc quyền giao dịch gốc của TX-07, ngay sau R-08-11-39 và trước kiểm hoá đơn MOD-09. Phạm vi: chỉ huỷ ở F-08-04; đảo dấu Receivable của F-08-08 và các đường khác chưa qua kiểm này (xem nợ đã ghi ở BR-M08-228, Folio decisions #86). Khe hở đã biết: huỷ chỉ giữ khoá giao dịch gốc của TX-07, chưa giữ khoá Partner độc quyền của TX-19, nên phiếu thu chưa phân bổ lập đồng thời vẫn có thể làm công nợ âm; chưa thêm khoá vì thứ tự khoá TX-19 là Partner rồi Transaction (nguy cơ khoá chết) [AI đề xuất]. Khe thứ hai (review độc lập 2026-12-23): hai lệnh huỷ ĐỒNG THỜI các Receivable KHÁC Id của cùng đối tác không tuần tự (khoá Reservation chỉ chia sẻ, khoá giao dịch gốc theo Id): ví dụ R1 30 và R2 30, thu 10 ⇒ công nợ 50, mỗi lệnh riêng còn 20 (được), nhưng cả hai cùng đọc 50 rồi cùng ghi ⇒ −10; đúng cả khi hai Receivable ở hai đơn khác nhau. Chưa thêm khoá và chưa đổi mã, chờ dev. | DEV CHỐT 2, R-08-11-10, R-08-11-19, R-08-11-39, BR-M08-228, TX-07, TX-19, Folio #86 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất] (mã `ERR-*` theo hợp đồng). Thông điệp theo SRS; câu không có ở SRS đánh dấu [AI đề xuất].

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Đối tác là Khách lẻ hoặc công nợ còn lại bằng 0 | NO_DEBT | "Đối tác không có công nợ cần thu"; nút THU CÔNG NỢ khoá; không ghi |
| Đối tác thuộc khách sạn khác (kể cả gọi thẳng API) | HOTEL_MISMATCH | Từ chối ở máy chủ, không ghi phiếu hay phân bổ [AI đề xuất tên mã] |
| Khách sạn chưa có dịch vụ Payment không tiền mặt | NO_PAYMENT_SERVICE | "Khách sạn chưa cấu hình dịch vụ thanh toán không tiền mặt"; không ghi |
| Dịch vụ `IsCash` true | CASH_NOT_SUPPORTED | "Thu công nợ bằng tiền mặt chưa hỗ trợ" kèm hướng dẫn vận hành (R-08-11-17); không ghi |
| Dịch vụ không phải Payment, hoặc Ngừng sử dụng, hoặc khác khách sạn | SERVICE_INVALID | Máy chủ từ chối, không ghi [AI đề xuất tên mã] |
| Số tiền bằng 0 | AMOUNT_ZERO | "Số tiền không thể bằng 0"; không ghi |
| Số tiền vượt công nợ còn lại | AMOUNT_EXCEEDS_DEBT | "Số tiền vượt công nợ còn lại [X]"; không ghi; lúc commit tính lại thì ERR-STATE kèm cùng thông điệp |
| Thiếu mã tham chiếu khi cờ `RequirePaymentRef` true | PAYMENT_REF_REQUIRED | "Hãy nhập mã tham chiếu thanh toán"; nút khoá; không ghi `PartnerReceipt` hay `PartnerReceiptAllocation` |
| Trùng mã tham chiếu với phiếu hoặc giao dịch Payment hiệu lực | (cảnh báo) | Cảnh báo mềm; ghi được sau khi người dùng xác nhận |
| Tổng phân bổ vượt số tiền phiếu | ALLOCATION_EXCEEDS_AMOUNT | "Tổng phân bổ vượt số tiền phiếu"; không ghi |
| Số phân bổ âm, không nguyên đồng hoặc vượt phần còn nợ | ALLOCATION_INVALID | "Số phân bổ từ 0 đến phần còn nợ của giao dịch [X]"; không ghi |
| Hơn 200 dòng phân bổ | ALLOCATION_TOO_MANY | "Phiếu tối đa 200 dòng phân bổ, hãy chia thành nhiều phiếu"; không ghi gì |
| Đảo phiếu thiếu lý do | REASON_REQUIRED | Nút khoá; máy chủ từ chối, không ghi [AI đề xuất câu chữ] |
| Đảo phiếu đã bị đảo, hoặc đảo phiếu đảo | REVERSE_NOT_ALLOWED | Nút khoá; máy chủ từ chối, không ghi [AI đề xuất tên mã] |
| Một Receivable đã bị phiếu khác phân bổ hết, hoặc công nợ tính lại nhỏ hơn số tiền phiếu | ERR-STATE | Không ghi gì; "Trạng thái đã thay đổi so với lúc bạn mở màn hình, vui lòng tải lại rồi làm lại." hoặc "Số tiền vượt công nợ còn lại [X]"; lưu theo `RequestId`; giao diện sinh `RequestId` mới |
| Ngày hệ thống đã đổi giữa lúc mở hộp và lúc lưu | ERR-DAY | "Ngày hệ thống đã đổi từ [ngày cũ] sang [ngày mới], vui lòng tải lại màn hình…"; không ghi; không lưu theo `RequestId` |
| Lệnh thiếu `ExpectedDate` hoặc không phải ngày hợp lệ | ERR-INPUT | "Lệnh thiếu ngày hệ thống hoặc ngày không hợp lệ, hãy tải lại màn hình rồi làm lại"; từ chối trước khi lấy khoá; không lưu theo `RequestId` |
| Chờ khoá `TimeSystem` quá CF-31 cộng 5 giây | ERR-BUSY | "Hệ thống đang đóng ngày, thử lại sau ít phút"; giữ hộp và `RequestId`; không lưu theo `RequestId` |
| Gửi lại cùng `RequestId` đã Thành công hoặc `ERR-STATE` | ERR-DUP | Trả kết quả lần đầu, không ghi lần hai |
| Huỷ hoặc đảo dấu Receivable đã có phiếu thu phân bổ (ở F-08-04, F-08-08) | RECEIVABLE_ALLOCATED | "Khoản công nợ đã có phiếu thu phân bổ, đảo phiếu thu trước"; từ chối cả lệnh |
| Huỷ Receivable (ở F-08-04) làm công nợ đối tác sau huỷ nhỏ hơn 0 (R-08-11-54) | DEBT_NEGATIVE_AFTER_CANCEL | "Huỷ khoản này làm công nợ đối tác âm [số tiền], đảo phiếu thu đã thu dư trước" [AI đề xuất]; từ chối cả lệnh |
| Sửa hoặc xoá phiếu thu, phân bổ | NOT_SUPPORTED | Giao diện không có nút; máy chủ từ chối nếu gọi thẳng |
| Đối tác hoặc phiếu không còn | NOT_FOUND | "Dữ liệu không tồn tại" |
| Danh sách mã đơn của VW-20 rỗng hoặc quá 100 | LIST_EMPTY / LIST_TOO_LONG | "Danh sách đơn không được rỗng" hoặc "Danh sách đơn tối đa 100 mã" |
| Khoảng ngày lọc phiếu của VW-20 sai | DATE_RANGE_INVALID | "Từ ngày không được lớn hơn đến ngày" hoặc "Khoảng ngày tối đa là 366 ngày, hai đầu tính cả" |

## Phạm vi dữ liệu & quyền
- Kế toán thấy và xử lý công nợ, phiếu thu, phân bổ của khách sạn đang mở; không thấy đối tác hay phiếu của khách sạn khác (A-10, INV-37). Giai đoạn 1 luồng phẳng (D12): mọi người dùng vào được mọi khách sạn.
- Quyền theo `Controller/Action` ở SSO (A-09), tên ở tệp luồng §3: K20 `PartnerReceipt/Create`, K21 `PartnerReceipt/Reverse`; màn xem công nợ là thao tác chỉ xem, không phải key (tên `PartnerReceipt/Index` [AI đề xuất]); Xuất Excel cũng chỉ xem, có quyền riêng `PartnerReceipt/Export`. Mã truy vết SRS (không dùng làm tên quyền): M08-F11-VIEW, M08-F11-ADD_RECEIPT, M08-F11-REVERSE (hành động nhạy cảm).
- MOD-15 đọc công nợ qua VW-20 (F-15-05, sổ công nợ đang mở); không ghi.
- Tác nhân: tệp luồng ghi KE_TOAN (A-22); SRS ghi Thu ngân và Kế toán — theo tệp luồng, chưa lệch hành vi vì luồng phẳng.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `PartnerReceipt` | SELECT | `Id`, `HotelId`, `PartnerId`, `ServiceId`, `Kind`, `Amount`, `PaymentRef`, `ReversesReceiptId`, `Note`, `DateSystem`, `CreatedDate`, `CreatedUser` — bảng phiếu thu, công nợ, dư chưa phân bổ, kiểm trùng `PaymentRef` |
| `PartnerReceipt` | INSERT | `HotelId`, `PartnerId`, `ServiceId`, `Kind` (0 khi thu, 1 khi đảo), `Amount`, `PaymentRef` (chỉ phiếu thu), `ReversesReceiptId` (chỉ phiếu đảo), `Note`, `DateSystem`, `CreatedDate`, `CreatedUser`; không UPDATE, không DELETE |
| `PartnerReceiptAllocation` | SELECT | `PartnerReceiptId`, `TransactionId`, `Amount` — phần còn nợ từng Receivable, dòng phân bổ của phiếu |
| `PartnerReceiptAllocation` | INSERT | `HotelId`, `PartnerReceiptId`, `TransactionId`, `Amount`, `CreatedDate`, `CreatedUser` — chỉ khi thu (K20), không có dòng cho phiếu đảo; không UPDATE, không DELETE |
| `Transaction` | SELECT | `Id`, `HotelId`, `ReservationId`, `Nature`, `PaymentKind`, `Total`, `Page`, `ReferentId`, `ReferentType`, `DateSystem`, `PaymentRef`, `ServiceId` — giao dịch Receivable còn nợ, dòng đối ứng đảo dấu, kiểm trùng mã tham chiếu; khoá độc quyền hàng Receivable được phân bổ, KHÔNG ghi `Transaction` |
| `Reservation` | SELECT | `Id`, `HotelId`, `BookingReference`, `PartnerId` — đơn của đối tác theo `PartnerId` hiện tại |
| `Partner` | SELECT | `Id`, `HotelId`, `Code`, `Name`, `IsDefault`, `Status` (đọc qua VW-09); khoá độc quyền hàng đối tác trong TX-19, KHÔNG ghi `Partner` |
| `Service` | SELECT | `Id`, `HotelId`, `ServiceTypeId`, `Code`, `Name`, `IsCash`, `RequirePaymentRef`, `Status` — danh sách dịch vụ chọn được |
| `ServiceType` | SELECT | `Id`, `Nature`, `PaymentKind` — chỉ giữ `Nature` Payment, `PaymentKind` Payment |
| `TimeSystem` | SELECT | `HotelId`, `Date` — ngày hệ thống hiện tại (VW-01); khoá chia sẻ trong TX-19 |
| `Hotel` | SELECT | `GateRunTimeoutSeconds` (CF-31) — thời hạn chờ khoá `TimeSystem` |
| `CommandRequest` | SELECT / INSERT | `HotelId`, `RequestId`, `ResultCode` (`OK` hoặc `ERR-STATE`), `ReasonCode`, `ResultJson`, `CreatedDate` — tra trước khi ghi, lưu kết quả Thành công và `ERR-STATE` |

Nhật ký thao tác ghi vào `adm.Log` của lõi (A-67), không có bảng riêng. Bảng ca làm việc (MOD-10) đã có ở `sql-table/` (A-72) nhưng không khai ở `tables:`: phiếu không gắn ca nên chức năng không đọc và không ghi bảng này. Chức năng không phát sự kiện nên không cần outbox [chờ A-55].

## Giao diện
[dev duyệt 2026-12-13] (chốt UI trên bản mẫu: hộp công nợ cỡ vừa hai nhóm bảng xếp dọc, hộp thu tự phân bổ, bỏ hộp chi tiết phiếu — thay các điểm UI-08-11-1, 2, 4, 5, 7, 11 của lượt duyệt trước; thiết kế ở `modules/PartnerReceipt/ui-design.md`)

[dev yêu cầu 2026-12-13] Thêm Xuất Excel (M1 và nhóm Giao dịch công nợ ở M2) và ba lựa chọn «Tất cả · Còn nợ · Hết nợ» ở M1 để xem lại đối tác đã thu hết; thay câu «không chip trạng thái, không Xuất Excel» của UI-08-11-2.
[dev duyệt 2026-11-21] (Q-64, theo mặc định: chấp nhận các điểm đề xuất và điểm chung ở decisions.md; A-81) Căn cứ: loại màn, cỡ hộp thoại, nút, trạng thái và thông báo lấy từ khung FE (`list`, `detail-dialog`, `form-dialog`, `confirm` trong `fe-ui-catalog.yaml`; `ux/kinds/list.md` L4, L5, L6, `detail-dialog.md`, `form-dialog.md`, `confirm.md`, khối `stat-card`, `child-grid` của `blockKinds`); tên ô, nút, thông điệp lấy từ SRS (`04_F11`, bảng Hành động và Trường dữ liệu, LF-M08-04). **SRS không có mockup**: có tên các khối (danh sách đối tác, bốn thẻ tuổi nợ, dòng Dư chưa phân bổ, bảng Receivable còn nợ, bảng phiếu thu, hộp thoại chi tiết phiếu, hộp Phiếu thu công nợ có bảng phân bổ) nhưng không có bố cục, nên phần bố cục là thiết kế mới của AI (D10). Màn tính tiền kế toán, không phải danh mục nên điểm chung C1–C5 không áp (chip công nợ và Xuất Excel là yêu cầu riêng của dev ngày 2026-12-13); nút Lịch sử theo chuẩn khung. **Thứ khung chưa có tiền lệ:** lưới phân bổ có ô nhập số trong hộp thu (mục M3) — `master-detail-dialog` chỉ dựng cha rồi con từng thao tác và cấm mảng con trong lệnh cha, `child-grid` không có ô nhập tại chỗ nhiều dòng; kèm phương án thay thế ở bảng điểm (UI-08-11-7); ghi "chưa kiểm template".

**Màn và luồng.** M1 Danh sách công nợ đối tác (`list`, mức khách sạn) → bấm đúp hoặc nút `Xem` trên dòng → M2 Hộp công nợ của đối tác (`detail-dialog`, `dialog-xl`, footer chỉ `Đóng`) → bấm **Thu công nợ** → M3 Hộp Thu công nợ (`form-dialog`, `dialog-lg`) → bấm **Xác nhận thực hiện** → M4 Xác nhận thu (`confirm`, `dialog-md`) → ghi xong về M2. Trong M2, nhóm Phiếu thu: bấm dòng → mở rộng chi tiết phiếu ngay tại dòng; bấm **Đảo phiếu** trên dòng → M5 Hộp lý do đảo phiếu (`confirmWithNote`, `dialog-md`). Không có thêm, sửa, xoá phiếu. Không dựng khối dưới lưới M1 (L5).

**M1 — Danh sách công nợ đối tác.** Đầu trang: tiêu đề "Công nợ đối tác", nút `Tải lại`, `Xuất Excel` (quyền `Export`; tệp theo bộ lọc đang chọn), trợ giúp. Trên lưới: ba lựa chọn kèm số đếm "Tất cả · Còn nợ · Hết nợ", mặc định "Còn nợ" (mở lại màn thì về mặc định). Lưới: STT · Mã (ô tìm ở tiêu đề cột) · Tên đối tác (ô tìm ở tiêu đề cột, một dòng có `title`, nhận phần rộng còn lại để cột hành động vừa đủ; đối tác ngừng sử dụng có biểu tượng cạnh tên) · Công nợ còn lại · "0–30 ngày" · "31–60 ngày" · "61–90 ngày" · "Trên 90 ngày" (tiền căn phải; 0 hiện "—"; 61–90 tô cảnh báo, trên 90 tô lỗi). Trạng thái và Dư chưa phân bổ ẩn mặc định, bật qua cấu hình cột. Sắp mặc định công nợ còn lại giảm dần; phân trang 50 dòng. Tác vụ dòng: `Xem` (mở M2). Rỗng chưa có dữ liệu: câu theo lựa chọn đang đứng ("Chưa có đối tác nào còn công nợ" / đã thu hết / chưa phát sinh công nợ); rỗng do lọc: câu riêng + "Xóa bộ lọc"; lỗi tải: "Thử lại". Không có nút Thêm.

**M2 — Hộp công nợ của đối tác.** `dialog-xl`, footer chỉ `Đóng`. Đầu hộp: tiêu đề "Công nợ đối tác · [Mã] [Tên]" kèm pill Trạng thái khi Ngừng sử dụng; bên phải `Tải lại` (icon), `Lịch sử` (nhật ký hồ sơ Đối tác), rồi MỘT nút chính `Thu công nợ` (khoá, kèm tooltip, khi là Khách lẻ hoặc công nợ còn lại bằng 0). Thân: MỘT dòng tóm tắt "Công nợ còn lại [số]" cùng các nhóm tuổi nợ khác 0 và "Dư chưa phân bổ" (chỉ khi lớn hơn 0); rồi hai nhóm xếp dọc, mỗi nhóm một tiêu đề có số đếm và một bảng gọn, phân trang máy chủ 10 dòng; nạp lại giữ nội dung cũ:
- Nhóm **Giao dịch công nợ**: STT · Ngày ghi nợ · Mã đơn · Tuổi nợ (ngày) · Số tiền · Còn nợ (kèm chú thích "Đã thu … · Đã đảo dấu …" khi khác 0). Công tắc *Cả khoản đã trả* (mặc định tắt: chỉ dòng còn nợ lớn hơn 0); bên cạnh là nút `Xuất Excel` (quyền `Export`), tệp gồm đúng các khoản công tắc đang cho hiện, mọi trang.
- Nhóm **Phiếu thu** (mới nhất trước): Ngày · Dịch vụ · Mã tham chiếu · Số tiền · Trạng thái (pill: "Đã ghi" xanh, "Đã đảo" xám, "Phiếu đảo" xám; phiếu đảo và phiếu đã đảo tô mờ); tác vụ dòng: `Đảo phiếu` (chỉ ở phiếu `Kind` 0 chưa đảo). Bấm dòng (quyền `Detail`) mở rộng tại chỗ: Trừ vào mã đơn nào và bao nhiêu · Dư chưa phân bổ của phiếu · "Đã bị đảo bởi phiếu [số] ngày [ngày]" hoặc "Đảo của phiếu [số]" · Ghi chú / Lý do · Số phiếu, Người ghi, thời điểm · nút `Lịch sử phiếu`.

**M3 — Hộp Thu công nợ.** `form-dialog`, `dialog-lg`, có footer. Đầu hộp: "Thu công nợ · [Mã] [Tên đối tác]". Đầu thân: "Công nợ còn lại [số]" kèm nút `Thu đủ`; bên phải Ngày hệ thống (dd/MM/yyyy, chỉ hiển thị, đọc lại lúc ghi). Ô nhập: **Số tiền*** (ô số nguyên đồng, ≤ 9.999.999.999.999), **Dịch vụ*** (ô chọn, chỉ dịch vụ Payment không tiền mặt đang Sử dụng; danh sách rỗng thì `g-note` tông lỗi "Khách sạn chưa cấu hình dịch vụ thanh toán không tiền mặt" và khoá hộp), **Mã tham chiếu** (có dấu * khi dịch vụ đã chọn có cờ `RequirePaymentRef`, ≤ 50 ký tự; cảnh báo mềm khi trùng), **Ghi chú** (≤ 500). Phân bổ: tự tính mỗi khi đổi số tiền (cũ nhất trước); một dòng tóm tắt "Tự trừ vào [n] khoản cũ nhất · còn dư [số]"; bảng ô nhập (Mã đơn · Ngày ghi nợ · Tuổi nợ · Còn nợ · Số phân bổ) đóng sẵn, mở khi `Sửa phân bổ` hoặc có ô sai; sửa tay một dòng thì thôi tự tính, `Tự phân bổ lại` trả về tự động; chỉ liệt kê Receivable còn nợ lớn hơn 0; phân trang 50 dòng; tối đa 200 dòng có số phân bổ lớn hơn 0. Lỗi hiện dưới đúng ô; lỗi máy chủ (`ERR-STATE`, `ERR-DAY`, `ERR-BUSY`) hiện `g-note` tông lỗi ở đầu thân, giữ mọi giá trị đã nhập. Nút chân hộp: `Đóng` (phụ), `Xác nhận thực hiện` (chính; khoá theo R-08-11-41).

**M4 — Xác nhận thu** (`confirm`, `dialog-md`). Tiêu đề "Thu công nợ [Tên đối tác]?". Mỗi ý một dòng: Số tiền · Dịch vụ · Mã tham chiếu · Trừ vào [n] khoản nợ, tổng [số] · Dư chưa phân bổ · Công nợ còn lại sau khi thu · "Phiếu không sửa hay xoá được; ghi sai thì đảo phiếu." Nút `Xác nhận` (chính) / `Huỷ`.

**M5 — Hộp lý do đảo phiếu** (`confirmWithNote`, `dialog-md`). Tiêu đề "Đảo phiếu thu?". Hậu quả đứng đầu (`g-note` warn): "Công nợ của [Tên] tăng [số tiền]; phần còn nợ của [N] giao dịch đã phân bổ trở lại; phiếu gốc và phân bổ giữ nguyên; phiếu đảo không đảo lại được." `facts`: Đối tác, Ngày phiếu, Dịch vụ, Mã tham chiếu, Số tiền. Ô lý do bắt buộc (≤ 500 ký tự; nút khoá khi trống hoặc toàn khoảng trắng). Nút `Xác nhận thực hiện` / `Hủy` (nhãn "Hủy" cứng của hộp lõi).

**Thông báo.** Thành công: toast `success` "Đã thu công nợ [số tiền] của [Tên]" hoặc "Đã đảo phiếu thu"; xong về M2 và nạp lại dòng tóm tắt, hai nhóm (về trang đầu). `ERR-STATE`: giữ M3, cập nhật Công nợ còn lại và phần còn nợ từng dòng, đánh dấu dòng đổi, sinh `RequestId` mới. `ERR-BUSY`: giữ hộp và `RequestId`, bấm lại được. `ERR-DAY`: giữ hộp, làm mới `ExpectedDate` và ngày hiển thị, người dùng bấm lại.

**Hình phác (M1, M2, M3).**
```
 M1  Công nợ đối tác                                        [Tải lại] [Xuất Excel]
     (Tất cả 5) (•Còn nợ 2) (Hết nợ 3)
 STT Mã ▾tìm   Tên đối tác ▾tìm        Công nợ còn lại   0–30 ngày   31–60 ngày   61–90 ngày   Trên 90 ngày
  1  C0123     Công ty ABC               80,000,000           —   30,000,000   50,000,000              —   [Xem]
  2  C0099     Công ty XYZ (ngừng)        4,000,000   4,000,000            —            —              —   [Xem]
 M2 (xl) Công nợ đối tác · C0123 Công ty ABC      [⟳] [Lịch sử] [Thu công nợ]   ×
 Công nợ còn lại 80,000,000            31–60 ngày 30,000,000   61–90 ngày 50,000,000
 Giao dịch công nợ (1)                           (o ) Cả khoản đã trả [Xuất Excel]
 STT Ngày ghi nợ  Mã đơn          Tuổi nợ  Số tiền      Còn nợ
  1  01/09/2026   BK-2026-00412   80 ngày  100,000,000  50,000,000
 Phiếu thu (1)
     Ngày        Dịch vụ        Mã tham chiếu  Số tiền     Trạng thái  Hành động
  ˅  01/10/2026  Chuyển khoản   FT001          50,000,000  [Đã ghi]    [Đảo phiếu]
                                                                        [Đóng]
 M3 (lg) Thu công nợ · C0123 Công ty ABC
 Công nợ còn lại 80,000,000 [Thu đủ]                    Ngày hệ thống 20/11/2026
  Số tiền* [80,000,000]                  Dịch vụ* [Chuyển khoản v]
  Mã tham chiếu* [FT150]                 Ghi chú  [                     ]
  Tự trừ vào 2 khoản cũ nhất · còn dư 0                          [Sửa phân bổ]
                                                   [Đóng] [Xác nhận thực hiện]
```

**Điểm cần dev quyết**
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-08-11-1 | [dev chốt UI 2026-12-13] Màn Công nợ đối tác là `list` mức khách sạn; chi tiết đối tác mở bằng hộp M2 `dialog-xl` (luật L5: chi tiết của một dòng mở bằng hộp, không dựng khối dưới lưới) | Hộp `dialog-fullscreen` (đề xuất cũ): thừa chỗ cho hai bảng ngắn; màn chia đôi cần ngoại lệ `SPLIT-OK` |
| UI-08-11-2 | [dev chốt UI 2026-12-13] Lưới M1 hiện Mã, Tên, Công nợ còn lại và bốn cột tuổi nợ; Trạng thái, Dư chưa phân bổ ẩn mặc định; [dev yêu cầu 2026-12-13, sau khi chốt] ba lựa chọn "Tất cả · Còn nợ (mặc định) · Hết nợ" và Xuất Excel theo bộ lọc (báo cáo công nợ tổng hợp vẫn ở F-15-05) | Ẩn bốn cột tuổi nợ (đề xuất cũ): kế toán phải mở từng đối tác mới thấy khoản cần đòi; không chip, không Xuất Excel (bản chốt trước): đối tác đã thu hết mất khỏi màn, không mở lại được phiếu để đảo |
| UI-08-11-3 | "Ô Tìm theo tên hoặc mã đối tác" của SRS đặt ở TIÊU ĐỀ CỘT Mã và Tên (luật L4) | Ô tìm riêng phía trên lưới: đúng chữ SRS nhưng trái luật L4 của khung |
| UI-08-11-4 | [dev chốt UI 2026-12-13] M2 một dòng tóm tắt rồi hai nhóm bảng xếp dọc (Giao dịch công nợ, Phiếu thu), không tab; nút chính `Thu công nợ` ở đầu hộp | Hàng thẻ KPI + hai tab (đề xuất cũ): phải đổi tab để đối chiếu khoản nợ với phiếu thu |
| UI-08-11-5 | Nhóm Giao dịch công nợ mặc định chỉ dòng còn nợ lớn hơn 0 vì SRS gọi là "bảng giao dịch Receivable còn nợ"; VW-20 trả cả dòng còn nợ bằng 0 nên có công tắc "Cả khoản đã trả" | Luôn hiện mọi dòng kể cả còn nợ 0 (bảng dài, nhiễu) |
| UI-08-11-6 | Phiếu `Kind` 1 hiện trong nhóm Phiếu thu cùng phiếu thu, phân biệt bằng pill "Phiếu đảo" ở cột Trạng thái, tô mờ | Tách "Phiếu đảo" thành chip lọc riêng hoặc gộp dòng phiếu đảo vào dòng phiếu gốc (một dòng hai trạng thái, gọn hơn nhưng khó đối chiếu số tiền) |
| UI-08-11-7 | [dev chốt UI 2026-12-13] M3 `form-dialog` `dialog-lg`: tự phân bổ khi đổi số tiền, bảng ô nhập đóng sẵn (`Sửa phân bổ`), phân trang 50 dòng ở máy khách trên tối đa 200 dòng | Hộp `dialog-2xl` luôn mở bảng và nút "Tự phân bổ" (đề xuất cũ): thêm một lần bấm cho ca thường gặp; wizard hai bước |
| UI-08-11-8 | Giữ hộp xác nhận M4 sau `Xác nhận thực hiện` (SRS bước 4: "bấm XÁC NHẬN THỰC HIỆN và xác nhận"), nêu tổng phân bổ, dư và công nợ sau khi thu | Bỏ M4 vì nút đã mang chữ xác nhận (bớt một bước, dễ bấm nhầm khi phân bổ sai) |
| UI-08-11-9 | Đảo phiếu dùng `confirmWithNote` của lõi (lý do bắt buộc ≤ 500 ký tự đúng bằng cột; nút phụ "Hủy" viết cứng) | Hộp tự dựng (§B18) để nhãn nút phụ là "Đóng" và thêm bảng phân bổ của phiếu bị đảo trong hộp |
| UI-08-11-10 | Nhãn nút theo chuẩn khung viết hoa chữ đầu: "Thu công nợ", "Thu đủ", "Xác nhận thực hiện", "Đảo phiếu" (SRS viết in hoa toàn chữ) | Giữ in hoa như SRS (THU CÔNG NỢ…): lệch kiểu chữ các màn khác |
| UI-08-11-11 | [dev chốt UI 2026-12-13] Chi tiết phiếu mở rộng ngay tại dòng của nhóm Phiếu thu (chỉ đọc); không còn hộp chi tiết riêng; `Đảo phiếu` chỉ ở dòng | Hộp chi tiết phiếu riêng (đề xuất cũ): thêm một lớp hộp chồng |

## Còn mở
- Giao diện: đề xuất ở mục Giao diện dev đã duyệt theo mặc định ngày 2026-11-21 (A-81), gồm mười một điểm UI-08-11-1…11; ngày 2026-12-13 dev chốt UI bản thiết kế lại (các điểm 1, 2, 4, 5, 7, 11 đổi theo — ghi ở bảng); cột "Đề xuất mặc định" là bản đang dùng. A-81 (điểm AI tự đặt ở bảng MOD-08: các CHECK `CK_PartnerReceipt_*`, `CK_PartnerReceiptAllocation_Amount` và chỉ mục thường) đang chờ dev xem.
- OQ-M08-031 (SRS còn mở): thu công nợ có được vượt công nợ còn lại (đối tác trả trước) không. Mặc định đang dùng: CHẶN, số tiền phiếu không vượt công nợ còn lại; dư chưa phân bổ chỉ phát sinh khi người dùng phân bổ ít hơn số tiền phiếu (R-08-11-19). Nếu dev cho thu vượt thì phải bỏ chặn ở R-08-11-19, R-08-11-30 và đổi cách tính công nợ âm (công nợ còn lại thành số âm).
- SRS lệch A-67: BR-M08-020 và BR-M08-134 nói phiếu đảo ghi `AuditLog` "trước và sau" kèm lý do; theo A-67 nhật ký ghi vào `adm.Log`, một dòng thao tác mỗi phiếu (R-08-11-49, R-08-11-50). Nội dung chuỗi nhật ký và việc không chép tên, điện thoại, email, địa chỉ, mã số thuế của đối tác (R-08-11-51, theo tinh thần A-81) là [AI đề xuất].
- Tác nhân SRS (Thu ngân, Kế toán) khác tệp luồng (KE_TOAN, A-22) — theo tệp luồng, chưa lệch hành vi vì luồng phẳng (D12).
- SRS dùng hai cách nói: danh sách đối tác "có công nợ khác 0" (luồng bước 1) và "công nợ còn lại lớn hơn 0 khi lập phiếu thu" (tiền điều kiện). Vì thu không vượt công nợ và Receivable đã phân bổ không huỷ hay đảo dấu được (R-08-11-39), công nợ không xuống dưới 0; đang hiểu hai cách nói là một.
- Bước xác nhận sau XÁC NHẬN THỰC HIỆN (M4) và phép phân trang bảng phân bổ ở máy khách là suy từ SRS [AI đề xuất]; GĐ 6 chốt cách nhận lệnh có tối đa 200 dòng phân bổ.
- Sửa Receivable đã phân bổ và các thông điệp RECEIVABLE_ALLOCATED thuộc F-08-04 và F-08-08 (cùng quy tắc, R-08-11-39 chỉ nêu điểm giao nhau).
- Tên quyền `PartnerReceipt/Index`, nội dung chuỗi nhật ký và tên các mã lỗi kỹ thuật là [AI đề xuất]; chốt ở GĐ 6.
