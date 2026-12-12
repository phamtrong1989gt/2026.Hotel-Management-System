---
id: F-10-05
name: Danh sách ca và báo cáo bàn giao ca
module: ShiftCash
module_no: 10
actor: THU_NGAN — Thu ngân
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §2.3 §4, doc/modules/MOD-10_ca-lam-viec/04_F05_danh-sach-ca-va-bao-cao-ban-giao-ca.md, doc/modules/MOD-10_ca-lam-viec/01_quy-tac-chung.md, doc/modules/MOD-10_ca-lam-viec/05_du-lieu.md, doc/modules/MOD-10_ca-lam-viec/06_tich-hop.md, doc/modules/MOD-10_ca-lam-viec/07_nghiem-thu_F05.md, doc/modules/MOD-10_ca-lam-viec/08_diem-mo.md, A-09, A-10, A-59, A-60, A-67, Q-62, Q-64, Q-66, Q-67, OQ-M10-030, OQ-M10-036, OQ-M10-045, BR-M10-044, BR-M10-045, BR-M10-046, BR-M10-047, BR-M10-048, BR-M10-049, BR-M10-050, BR-M10-096, BR-M10-100, DC-14, VW-05, VW-07, GAP-03, GAP-39, INV-05]
tables:
  - sql-table/Shift.sql | chi-doc
  - sql-table/ShiftCloseRequest.sql | chi-doc
  - sql-table/ShiftCashMovement.sql | chi-doc
  - sql-table/ShiftOpeningEdit.sql | chi-doc
  - sql-table/ShiftDayCut.sql | chi-doc
  - sql-table/ShiftSetting.sql | chi-doc
  - sql-table/Transaction.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
enums: [EShiftStatus, EShiftCloseKind, EShiftCloseRequestStatus, EShiftCashMovementType, EShiftCashApprovalStatus, ENightAuditAction, EPaymentKind, EReferentType]
open: []
---

# F-10-05 — Danh sách ca và báo cáo bàn giao ca

## Mục tiêu
Cho Lễ tân, Thu ngân, Quản lý và Kế toán xem danh sách ca của khách sạn đang chọn và xem, in **báo cáo bàn giao ca**: tiền mặt (đầu ca, thu, chi, nộp két, chi tiền mặt, kỳ vọng, đếm thực tế, chênh lệch), tổng hợp theo phương thức thanh toán, chia theo ngày kinh doanh kèm mốc đóng ngày, kèm các lần sửa tiền đầu ca, số đếm lần đầu và số lần đếm lại. Chức năng **chỉ đọc và in**: không đổi dữ liệu nào của ca.

Chức năng KHÔNG thuộc key nào: ở tệp luồng `16_NEW_BusinessFlow.md` nằm ở §4 (luồng 3), tác nhân Thu ngân (`THU_NGAN`), loại "Đọc / in". SRS ghi bốn tác nhân (Lễ tân, Thu ngân, Quản lý, Kế toán); giai đoạn 1 luồng phẳng (D12) nên không chặn ai. Ca do các key khác tạo và đổi: K26 Mở ca (F-10-01), K27 và K28 Đóng ca và Rút yêu cầu (F-10-02), K29 và K30 Duyệt và Từ chối (F-10-03), K31 Đóng ca cưỡng bức (F-10-04), K32…K35 khoản nộp két và chi (F-10-08); mốc đóng ngày do K36 (F-10-07) ghi vào `ShiftDayCut`. Màn danh sách ca và báo cáo còn là đích mở của `FixLink` và "đường dẫn xem đầy đủ" của các kiểm NA-08, NA-12, NA-13, NA-14 và GATE-06 (F-10-07).

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO, khách sạn đã chọn thuộc tập khách sạn được gán (INV-05) và chọn rồi không đổi (A-10, D13); giai đoạn 1 luồng phẳng (A-09, D12).
- Khách sạn có thể chưa có ca nào: màn vẫn mở và hiện trạng thái rỗng.
- Đọc được sổ giao dịch theo `ShiftId` qua VW-05 của MOD-08 và `Hotel.Name` qua VW-07 của MOD-02; tên người dùng do lõi cung cấp theo `UserId`.
- Mốc đóng ngày hiện ở báo cáo chỉ có khi MOD-10 đã nhận EV-10 (F-10-07 ghi `ShiftDayCut`); chưa nhận thì báo cáo không có dòng mốc.

## Luồng chính
**Xem danh sách ca** (M10-F05-VIEW)
1. Người dùng mở chức năng: hệ thống hiện trang đầu của danh sách ca với bộ lọc mặc định (Từ ngày là 6 ngày trước ngày đồng hồ hiện tại, Đến ngày là ngày hiện tại, mọi người dùng, mọi trạng thái, mọi loại đóng), sắp `OpenedAt` giảm dần, 50 dòng mỗi trang, kèm tổng số ca khớp bộ lọc.
2. Người dùng đổi Từ ngày, Đến ngày (theo giờ mở ca), Người dùng, Trạng thái (Tất cả, Chưa đóng, Đang mở, Chờ duyệt đóng, Đã đóng), Loại đóng (Tất cả, Thường, Cưỡng bức), đổi trang hoặc bấm tiêu đề cột: máy chủ trả trang mới kèm tổng. Trạng thái là Chưa đóng, Đang mở hoặc Chờ duyệt đóng thì Từ ngày và Đến ngày bị bỏ qua (ca quên đóng quá 7 ngày vẫn hiện).
3. Bộ lọc sai (ngày sai định dạng, Đến ngày nhỏ hơn Từ ngày): chặn, hiện thông điệp, không đọc dữ liệu.
4. Có ca chưa đóng mở quá `MaxShiftHours` giờ (CF-45, mặc định 24): hiện cảnh báo "Ca đã mở quá [n] giờ, hãy đóng ca." (không chặn). Ca chưa đóng thì ba cột Tiền kỳ vọng, Tiền đếm, Chênh lệch để trống với chính chủ ca (R-10-05-9).

**Xem báo cáo bàn giao ca** (M10-F05-VIEW_DETAIL)
1. Người dùng bấm đúp hoặc nút Xem trên một dòng (hoặc mở từ `FixLink` kèm `ShiftId`): hệ thống nạp ca theo `ShiftId` và `HotelId` (không còn thì "Dữ liệu không tồn tại").
2. Máy chủ tính số liệu theo LF-M10-01 (VW-05 dạng gom và dạng danh sách cùng một `ReadMark`), đọc `ShiftDayCut`, `ShiftCashMovement`, `ShiftOpeningEdit` và yêu cầu duyệt của ca; ca `Closed` dùng số đã lưu, ca chưa đóng là bản tạm.
3. Hệ thống hiện sáu khối của báo cáo (R-10-05-12…25) và bảng Giao dịch của ca (phân trang).

**In báo cáo** (M10-F05-PRINT)
1. Người dùng (tuỳ chọn) bật "In kèm danh sách giao dịch" (mặc định tắt; khoá với chủ ca của ca chưa đóng), rồi bấm In báo cáo bàn giao ca.
2. Giao diện dựng vùng in: sáu khối, và khi bật tuỳ chọn thì nạp hết các trang của bảng Giao dịch của ca (cùng `ReadMark`) làm phụ lục; rồi mở hộp thoại in của trình duyệt (`window.print()`, có thể lưu PDF). Không ghi gì.
3. Người dùng đóng hộp thoại in và bấm Đóng để về danh sách.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-10-05-1 | Chức năng CHỈ ĐỌC và in, KHÔNG thuộc key nào (§4 tệp luồng: "Đọc / in"): không đổi dữ liệu nào, không phát sự kiện, không giữ khoá ghi, không có nút Sửa hay Xoá ca; ca `Closed` bất biến và báo cáo của ca `Closed` cho cùng một bộ số ở mọi lần xem và in. | 16_NEW_BusinessFlow §4, BR-M10-005, BR-M10-048, 04_F05 Hậu điều kiện |
| R-10-05-2 | Phạm vi theo khách sạn: mọi truy vấn mang `HotelId`; máy chủ đối chiếu `HotelId` của ca và của dữ liệu đọc với `HotelId` của truy vấn và tập khách sạn được gán, từ chối khi sai (kể cả gọi thẳng API); ca của khách sạn khác không mở được và không trả số liệu. | BR-M10-001, A-10, INV-05 |
| R-10-05-3 | Bộ lọc mặc định: `FromDate` là 6 ngày trước ngày đồng hồ hiện tại và `ToDate` là ngày hiện tại (ngày đồng hồ UTC+7, lọc theo `OpenedAt`), mọi người dùng, mọi trạng thái, sắp `OpenedAt` giảm dần, 50 dòng mỗi trang (tối đa 100: yêu cầu 500 dòng chỉ nhận 100), kèm tổng số ca khớp bộ lọc; phân trang, lọc, sắp xếp và đếm ở máy chủ. **Đổi 2026-12-11 (dev chốt, decisions Shift #32):** khoảng ngày CHỈ áp cho ca đã đóng; ca chưa đóng (Đang mở, Chờ duyệt đóng) luôn hiện dù ngoài khoảng và luôn đứng đầu, kể cả khi chọn cột sắp khác. | BR-M10-044, BR-M10-072, DC-14, AC-M10-031 |
| R-10-05-4 | Khi bộ lọc Trạng thái là Chưa đóng (`Status` 0 và 2), Đang mở hoặc Chờ duyệt đóng thì `FromDate` và `ToDate` bị BỎ QUA: danh sách gồm mọi ca chưa đóng của khách sạn bất kể ngày mở; Đã đóng và Tất cả vẫn lọc theo ngày. Xoá trống `FromDate` hoặc `ToDate` là không giới hạn đầu đó. **Đổi 2026-12-11 (dev chốt, decisions Shift #32):** không còn lựa chọn «Chưa đóng» trên giao diện (ca chưa đóng luôn hiện); trạng thái lọc bằng hàng chip của lõi (Tất cả, Đang mở, Chờ duyệt đóng, Đã đóng; số đếm qua `Count`). | BR-M10-044, BR-M10-083, AC-M10-131 |
| R-10-05-5 | Kiểm bộ lọc ở máy chủ, kể cả gọi thẳng API: ngày sai định dạng bị từ chối "Ngày không hợp lệ."; `ToDate` nhỏ hơn `FromDate` bị chặn "Đến ngày phải bằng hoặc sau Từ ngày."; không đọc dữ liệu khi bộ lọc sai (bộ lọc ngày bị bỏ qua thì không kiểm). | 04_F05 Trường dữ liệu, BR-M10-044, AC-M10-131 |
| R-10-05-6 | Danh sách chọn của bộ lọc Người dùng gồm người dùng của lõi được gán cho khách sạn (khi lõi cung cấp) và mọi người dùng có ít nhất một ca ở khách sạn (đọc từ `Shift`), bỏ trùng; nên người đã rời khách sạn vẫn lọc được ca cũ. Không nguồn nào cung cấp thì chỉ còn nguồn đọc từ `Shift`. | BR-M10-050, AC-M10-132, OQ-M10-030 (mở) |
| R-10-05-7 | Mọi người dùng vào được chức năng đều xem được ca của mọi người dùng trong khách sạn đang chọn (luồng phẳng D12; hạn chế xem theo người do lõi cấu hình sau). MOD-10 KHÔNG xuất file ở giai đoạn 1: chỉ có in báo cáo bàn giao ca, không có Xuất Excel. | BR-M10-050, D12, 00_index (Không làm) |
| R-10-05-8 | Danh sách hiện mỗi dòng: Mã ca, Người dùng (tên theo lõi), Giờ mở, Giờ đóng (trống khi chưa đóng), Trạng thái (Đang mở, Chờ duyệt đóng, Đã đóng), Tiền đầu ca, Tiền kỳ vọng, Tiền đếm, Chênh lệch, Số lần đếm lại, Loại đóng (Thường, Cưỡng bức), Người duyệt (`ApprovedByUserId`, trống khi không cần duyệt hoặc đóng cưỡng bức); ca `Closed` dùng `ExpectedCash`, `CountedCash`, `Difference` đã lưu. | BR-M10-044, BR-M10-048, 04_F05 Hành động |
| R-10-05-9 | Đếm mù ở danh sách: với ca chưa đóng (`Open` hoặc `PendingClose`), CHÍNH chủ ca không thấy `ExpectedCash`, `CountedCash`, `Difference` (ba cột để trống), `FirstCountedCash` (trống) và không nhận các số này trong phản hồi của máy chủ (không chỉ ẩn ở giao diện), kể cả sau khi đã Xem chênh lệch; `RecountCount` luôn hiện. Người dùng khác chủ ca (quản lý, kế toán) thấy ở mọi màn; ca `Closed` hiện đủ. Quản lý thấy `ExpectedCash` của ca chưa đóng ở danh sách này dù đóng cưỡng bức đang đếm mù trong hộp thoại. | BR-M10-065, BR-M10-073, AC-M10-129, OQ-M10-036 (mở) |
| R-10-05-10 | Cột Mã ca (`ShiftId`) hiện ở mọi dòng của danh sách và ở tiêu đề báo cáo, là số nguyên chọn và sao chép được để người dùng gõ vào ô Ca (ô nhập mã) của báo cáo thanh toán của khách do MOD-15 làm chủ; cột KHÔNG bị ẩn với chủ ca của ca chưa đóng vì mã ca không phải số tiền, có mặt dù bộ lọc đổi, chỉ gồm ca của khách sạn đã chọn. | BR-M10-100, BR-M10-065, BR-M10-001, AC-M10-120 |
| R-10-05-11 | Ca chưa đóng có `OpenedAt` cách giờ hiện tại hơn `MaxShiftHours` giờ (CF-45, mặc định 24 khi chưa có dòng `ShiftSetting` hoặc cột trống) thì danh sách hiện "Ca đã mở quá [n] giờ, hãy đóng ca." ([n] là `MaxShiftHours`); cảnh báo không chặn thao tác nào. | BR-M10-064, BR-M10-097, CF-45 |
| R-10-05-12 | Báo cáo bàn giao ca gồm SÁU khối theo thứ tự: (1) tiêu đề; (2) tiền mặt; (3) tổng hợp theo phương thức thanh toán; (4) theo ngày kinh doanh kèm mốc đóng ngày; (5) bốn phần in riêng 5a Nộp két, 5b Chi tiền mặt, 5c Sửa tiền đầu ca, 5d Giao dịch đảo dấu tiền mặt; (6) khối chữ ký. Bản in có đúng sáu khối này; bảng Giao dịch của ca KHÔNG nằm trong bản in trừ khi chọn In kèm danh sách giao dịch. | BR-M10-045, BR-M10-049, AC-M10-036 |
| R-10-05-13 | Khối 1 (tiêu đề) hiện: tên báo cáo, tên khách sạn (`Hotel.Name` qua VW-07), mã ca, chủ ca, giờ mở, giờ đóng, loại đóng; ca chưa đóng mang dòng "Bản tạm, ca chưa đóng" ở tiêu đề. | BR-M10-045, BR-M10-048, VW-07 |
| R-10-05-14 | Khối 2 (tiền mặt) hiện theo thứ tự: tiền đầu ca lúc mở, tổng thu, tổng chi, nộp két, chi tiền mặt, kỳ vọng, đếm thực tế, số đếm lần đầu kèm thời điểm (`FirstCountedAt`), số lần đếm lại, chênh lệch, lý do chênh lệch, người duyệt hoặc người đóng cưỡng bức kèm lý do. Với chính chủ ca của ca chưa đóng, các số tổng thu, tổng chi, nộp két, chi tiền mặt, kỳ vọng, đếm thực tế, chênh lệch và số đếm lần đầu bị ẩn (R-10-05-9); tiền đầu ca và số lần đếm lại vẫn hiện. | BR-M10-045, BR-M10-065, BR-M10-073 |
| R-10-05-15 | Tiền đầu ca lúc mở ở khối 2 là số cũ của lần Sửa tiền đầu ca đầu tiên nếu có sửa, nếu không là `OpeningCash`; kèm số bàn giao `SuggestedOpeningCash` và số lệch bằng tiền đầu ca lúc mở trừ số bàn giao (âm là thiếu so với bàn giao) cùng `OpeningReason` khi có; chưa có số bàn giao thì không in dòng số bàn giao và số lệch. | BR-M10-045, BR-M10-104, BR-M10-022, BR-M10-092 |
| R-10-05-16 | "Người duyệt hoặc người đóng cưỡng bức kèm lý do": ca đóng qua duyệt hiện người duyệt (`ApprovedByUserId`) kèm ghi chú duyệt (`DecisionNote` của yêu cầu `Approved`); ca đóng cưỡng bức hiện người đóng (`ClosedByUserId`) kèm `ForceReason`; ca đóng thường không cần duyệt không có dòng này. | BR-M10-045, 04_F05 Trường dữ liệu, AC-M10-036 [AI đề xuất nguồn ghi chú duyệt] |
| R-10-05-17 | Số liệu do máy chủ tính theo LF-M10-01: `TotalCashIn` là giá trị tuyệt đối của `TotalNegative` và `TotalCashOut` là `TotalPositive` của nhóm `IsCash` true và `HasRealCash` 1 của VW-05 dạng gom theo `ShiftId` (không lọc trang, mỗi giao dịch tính theo `ShiftId` của chính nó); `ExpectedCash` bằng `OpeningCash` cộng `TotalCashIn` trừ `TotalCashOut` trừ `TotalDrop` trừ `TotalPayout`; lần đọc dạng danh sách dùng cùng `ReadMark` với lần đọc dạng gom. | BR-M10-009, BR-M10-010, BR-M10-072, LF-M10-01, VW-05 |
| R-10-05-18 | Khối 3 (tổng hợp theo phương thức): một dòng cho mỗi dịch vụ thanh toán có giao dịch trong ca, nhóm theo `ServiceId`, tên phương thức là `ServiceName` đã chép vào giao dịch, cột Tiền mặt "có" khi `IsCash` true; cột Số giao dịch thu, Tổng thu, Số giao dịch chi, Tổng chi, Thu trừ chi (thu có `Total` âm, chi có `Total` dương, DC-09; đảo dấu tính theo dấu của chính nó); dòng không tiền mặt hiển thị nhưng KHÔNG vào `ExpectedCash`; hàng tổng của các dòng tiền mặt khớp `TotalCashIn` và `TotalCashOut`. Bảng tính từ VW-05 dạng danh sách rồi cộng dồn theo `ServiceId`, không dùng khoá nhóm `ServiceId` của dạng gom. | BR-M10-046, GAP-03, DC-05, DC-09, AC-M10-033 |
| R-10-05-19 | Dòng sửa sổ: giao dịch `HasRealCash` 0 (đảo dấu hoặc đối ứng của khoản tiền mặt thuộc ca đã chốt số đếm mà người thực hiện xác nhận không có tiền mặt thật) KHÔNG vào cột Thu, Chi, Thu trừ chi và hàng tổng tiền mặt của khối 3 mà hiện thành một dòng riêng "Sửa sổ (không có tiền mặt thật)" ngoài hàng tổng, có số giao dịch và tổng; nhờ đó cột Tổng chi của hàng tổng bằng `TotalCashOut` ở khối 2. | BR-M10-046, BR-M10-091, AC-M10-106 |
| R-10-05-20 | Khối 4 (theo ngày kinh doanh): nhóm giao dịch của ca theo `Transaction.DateSystem` (không theo ngày đồng hồ hay ngày mở ca), cột Ngày, Thu tiền mặt, Chi tiền mặt, Sửa sổ, Thu không tiền mặt, Chi không tiền mặt; tổng các nhóm bằng tổng giao dịch của ca (khoản nộp két và chi tiền mặt ở khối riêng, không vào bảng này); ca kéo qua Đóng ngày hiện thành nhiều nhóm ngày. | BR-M10-047, BR-M10-013, AC-M10-032 |
| R-10-05-21 | Mốc đóng ngày giữa các nhóm ngày hiện dạng "Ngày [ngày] được đóng lúc [giờ] bởi [người]": là dòng `ShiftDayCut` `Action` Close có `CutAt` nằm từ `OpenedAt` đến `ClosedAt` (ca chưa đóng: đến giờ hiện tại) và chưa có dòng Reopen với `NightAuditLogId` lớn hơn liền sau nó (đã Mở lại ngày thì mốc biến mất). `BusinessDate` hoặc `CutByUserId` trống (phong bì thiếu) thì hiện "Không rõ" [AI đề xuất]. | BR-M10-047, BR-M10-061, BR-M10-105, AC-M10-054 |
| R-10-05-22 | Phần 5a Nộp két liệt kê từng khoản (giờ ghi, số tiền, lý do, người nhận khi có, trạng thái Hiệu lực hoặc Đã huỷ, lý do huỷ); phần 5b Chi tiền mặt liệt kê từng khoản kèm trạng thái xác nhận (trống, Chờ xác nhận, Đã xác nhận, Bị từ chối), người xác nhận hoặc từ chối và ghi chú; khoản Bị từ chối nêu riêng và KHÔNG nằm trong tổng chi; báo cáo liệt kê từng khoản Chi để quản lý thấy khoản chia nhỏ. | BR-M10-045, BR-M10-079, BR-M10-080, BR-M10-081, OQ-M10-020 (đã đóng) |
| R-10-05-23 | Phần 5c Sửa tiền đầu ca liệt kê từng lần sửa lấy từ `ShiftOpeningEdit` (giờ sửa, người sửa, số cũ, số mới, lý do), sắp theo giờ sửa tăng dần. | BR-M10-045, BR-M10-024, ShiftOpeningEdit.sql |
| R-10-05-24 | Phần 5d chỉ xét giao dịch `IsCash` true có `ReferentType` 1 (đảo dấu do huỷ) hoặc 2 (dòng đối ứng của điều chỉnh sau Check-out; đảo dấu không tiền mặt không vào): một dòng cho đảo dấu có tiền thật (`HasRealCash` 1, đã vào tiền kỳ vọng) với số giao dịch và tổng, và danh sách "Sửa sổ" của đảo dấu không có tiền thật (`HasRealCash` 0) kèm mã giao dịch, số tiền, giờ, người thực hiện và lý do (`Note`). Với chính chủ ca của ca chưa đóng, tổng và số tiền của phần này ẩn như mọi số tiền mặt khác (R-10-05-9). | BR-M10-045, BR-M10-091, BR-M10-065, AC-M10-130 |
| R-10-05-25 | Dấu vết sau lần đếm đầu: ở 5a, 5b, 5c dòng ghi có `CreatedDate` sau `Shift.FirstCountedAt` mang nhãn "Ghi sau lần đếm đầu"; khoản đã huỷ có `UpdatedDate` sau `FirstCountedAt` mang nhãn "Huỷ sau lần đếm đầu" (khoản ghi trước mốc rồi huỷ sau mốc chỉ mang nhãn huỷ; khoản vừa ghi vừa huỷ sau mốc mang cả hai); dấu được tính ra khi hiển thị, không lưu cột; ca không có `FirstCountedAt` (chưa Xem chênh lệch, ca cũ, đóng cưỡng bức mà chủ ca chưa từng Xem) không có dấu. | BR-M10-094, BR-M10-095, BR-M10-073 |
| R-10-05-26 | Khối 6 (chữ ký) gồm ba ô: Người giao ca (in sẵn tên chủ ca), Người nhận ca (để trống cho ký tay, hệ thống KHÔNG ghi người nhận ca) và Quản lý. | BR-M10-045, BR-M10-092 (e), AC-M10-106 |
| R-10-05-27 | Ca `Closed`: báo cáo dùng `ExpectedCash`, `CountedCash`, `Difference`, `FirstCountedCash`, `RecountCount` đã lưu; số theo phương thức và theo ngày tính từ VW-05 nên giống nhau ở mọi lần xem và in (ca `Closed` không nhận thêm giao dịch; khoản huỷ về sau nằm ở ca của người huỷ). Ca chưa đóng: bản tạm, số tính tại lúc xem. Ca `PendingClose`: chủ ca thấy nội dung yêu cầu của mình ở màn Đóng ca (F-10-02), KHÔNG ở màn này. | BR-M10-048, BR-M10-012, BR-M10-065, AC-M10-034, AC-M10-129 |
| R-10-05-28 | Bảng Giao dịch của ca liệt kê mọi giao dịch có `ShiftId` bằng mã ca, sắp `CreatedDate` tăng dần, chỉ đọc, phân trang ở máy chủ (mặc định 50, tối đa 100); cột Mã giao dịch, Giờ ghi, Ngày kinh doanh, Mã đơn (`ReservationId`, vì MOD-10 không đọc VW-04), Phương thức, Mã tham chiếu (`PaymentRef`, trống nếu không có), Tiền mặt, Số tiền, Loại (Thanh toán, Đặt cọc, Hoàn tiền, Công nợ đối tác theo `PaymentKind`; "Đảo dấu do huỷ" khi `ReferentType` 1; "Đảo dấu (điều chỉnh)" khi 2; thêm nhãn "Sửa sổ" khi `HasRealCash` 0), Người ghi; không có nút Sửa hay Xoá. Với chủ ca của ca chưa đóng, cột tiền của giao dịch `IsCash` true bị ẩn. | BR-M10-049, BR-M10-072, BR-M10-065, AC-M10-035 |
| R-10-05-29 | In: nút In báo cáo bàn giao ca CHỈ hiện trong màn báo cáo; bấm mở hộp thoại in của trình duyệt với bố cục sáu khối (`window.print()`, có thể lưu PDF); khổ A4 dọc, không logo, một liên [AI đề xuất khổ giấy; OQ-M10-012 đã đóng: sáu khối, không logo, một liên]. Hộp thoại in là của trình duyệt, không phải màn của ứng dụng. | BR-M10-045, M10-F05-PRINT, OQ-M10-012 (đã đóng), Q-64 điểm 5 |
| R-10-05-30 | Tuỳ chọn "In kèm danh sách giao dịch" (công tắc trên giao diện, không lưu, mặc định tắt): bật thì sau sáu khối bản in thêm phụ lục là bảng Giao dịch của ca (loại, mã đơn, dịch vụ, số tiền, mã tham chiếu `PaymentRef`) lấy từ VW-05 theo `ShiftId` với cùng `ReadMark` của lần xem, phân trang theo DC-14 khi dựng và in hết các trang; chủ ca của ca chưa đóng KHÔNG chọn được tuỳ chọn vì cột tiền của giao dịch tiền mặt bị ẩn. | BR-M10-096, BR-M10-049, BR-M10-065, DC-14, AC-M10-115 |
| R-10-05-31 | Xem và in chỉ đọc nên KHÔNG ghi nhật ký thao tác: lần in không sinh dòng `adm.Log` và không gọi lệnh ghi nhận in (khác F-08-07); báo cáo không chứa dữ liệu cá nhân của khách (tên người dùng nội bộ, mã đơn, tiền), nên quy tắc che dữ liệu cá nhân của Q-62 điểm 1 không áp. | 04_F05 Hậu điều kiện, A-67, Q-62 [AI đề xuất] |
| R-10-05-32 | Thời điểm hiển thị theo giờ máy chủ Việt Nam UTC+7 (ngày đồng hồ cho bộ lọc, ngày kinh doanh `DateSystem` cho khối 4); số tiền VND làm tròn đồng nguyên, hiển thị có dấu phân cách hàng nghìn; số âm chỉ ở kết quả tính (`Difference`, `Thu trừ chi`). | BR-M10-006, BR-M10-007, BR-M10-013 |
| R-10-05-33 | Đường dẫn xem đầy đủ từ kiểm Đóng ngày và Rà soát (F-10-07, F-11-02): NA-08 và NA-14 mở danh sách lọc Trạng thái Chưa đóng (bỏ lọc ngày); NA-13 mở danh sách lọc Đã đóng, Từ ngày là ngày đồng hồ UTC+7 của `OpenedAt` nhỏ nhất và Đến ngày là ngày đồng hồ của `ClosedAt` lớn nhất trong các vướng; GATE-06 mở danh sách lọc Tất cả theo khoảng ngày của vướng; NA-12 và NA-13 mở thẳng báo cáo của một ca kèm `ShiftId` (vướng NA-12 mà ca thuộc khách sạn khác thì `FixLink` mở giao dịch của MOD-08 vì ca đó không mở được từ khách sạn đang chọn). Màn nhận Trạng thái, `FromDate`, `ToDate`, `ShiftId` qua đường dẫn. **Đổi 2026-12-11 (dev chốt, decisions Shift #32):** liên kết `/main/shift?shiftId=` mở tab «Tất cả ca» chỉ ca đó, bỏ khoảng ngày. | BR-M10-083, BR-M10-090, GAP-39, INV-05 |
| R-10-05-34 | Tên khách sạn ở báo cáo là `Hotel.Name` đọc qua VW-07; tên người dùng (chủ ca, người duyệt, người đóng, người ghi, người đóng ngày) do lõi cung cấp theo mã người dùng, không tìm thấy thì hiện mã [AI đề xuất]. | BR-M10-045, VW-07, DC-07 |
| R-10-05-35 | Danh sách ca chưa hiện và chưa lọc theo ca định nghĩa (`Shift.ShiftDefinitionId`, danh mục ca F-10-09) và báo cáo chưa in tên ca; mặc định chưa làm, thêm khi có yêu cầu (sửa tệp này trước). | OQ-M10-045 (mở), BR-M10-112, BR-M10-113 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất] (mã `ERR-*` theo hợp đồng). Thông điệp theo SRS; câu không có ở SRS đánh dấu [AI đề xuất].

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Ngày sai định dạng | DATE_INVALID | "Ngày không hợp lệ." dưới ô; không đọc dữ liệu; máy chủ từ chối |
| `ToDate` nhỏ hơn `FromDate` | DATE_RANGE_INVALID | "Đến ngày phải bằng hoặc sau Từ ngày."; không đọc dữ liệu |
| Yêu cầu quá 100 dòng mỗi trang | (không lỗi) | Máy chủ cắt còn 100 dòng, trả đúng tổng số ca khớp bộ lọc |
| Số trang vượt tổng số trang | (không lỗi) | Trả danh sách rỗng kèm tổng số ca [AI đề xuất] |
| Ca không còn hoặc `ShiftId` không tồn tại | NOT_FOUND | "Dữ liệu không tồn tại"; về danh sách |
| Ca của khách sạn khác hoặc `HotelId` lệch | HOTEL_MISMATCH | Từ chối ở máy chủ, không trả số liệu [AI đề xuất tên mã] |
| Chủ ca của ca chưa đóng gọi thẳng API đọc số tiền bị ẩn | (không lỗi) | Máy chủ trả ca nhưng bỏ các số tiền mặt kỳ vọng, đếm, chênh lệch và cột tiền mặt; không có mã lỗi |
| Chủ ca của ca chưa đóng bật In kèm danh sách giao dịch | PRINT_APPENDIX_NOT_ALLOWED | Công tắc khoá; máy chủ từ chối trả phụ lục [AI đề xuất] |
| Nạp phụ lục (nhiều trang giao dịch) lỗi giữa chừng | PRINT_APPENDIX_FAILED | Không mở hộp in; "Không nạp đủ danh sách giao dịch, hãy thử lại" [AI đề xuất] |
| Trình duyệt chặn hộp thoại in | PRINT_BLOCKED | Hiện hướng dẫn cho phép hộp thoại in; không ảnh hưởng dữ liệu [AI đề xuất] |
| Không có ca nào khớp bộ lọc hoặc khách sạn chưa có ca | (rỗng) | Câu trạng thái rỗng, khi đang lọc kèm "Xóa bộ lọc" [AI đề xuất câu chữ] |
| Lõi chưa cung cấp danh sách người dùng được gán | (không lỗi) | Bộ lọc Người dùng chỉ gồm người có ca ở khách sạn (R-10-05-6) |
| Người dùng không có quyền xem hoặc in | FORBIDDEN | Ẩn nút; gọi thẳng API bị từ chối [AI đề xuất tên mã] |

## Phạm vi dữ liệu & quyền
- Người dùng xem được ca của MỌI người dùng thuộc khách sạn đang mở (luồng phẳng D12, BR-M10-050); không thấy ca của khách sạn khác (A-10, INV-05). Số tiền kỳ vọng, đếm và chênh lệch của ca chưa đóng bị ẩn với chính chủ ca (R-10-05-9).
- Quyền theo `Controller/Action` ở SSO (A-09): chức năng không thuộc key nên tên quyền chưa có ở tệp luồng; đề xuất `Shift/Index` (danh sách), `Shift/Report` (xem báo cáo) và `Shift/ReportPrint` (in) [AI đề xuất]. Mã truy vết SRS (không dùng làm tên quyền): M10-F05-VIEW, M10-F05-VIEW_DETAIL, M10-F05-PRINT. Không có hành động nhạy cảm riêng.
- Tác nhân: tệp luồng §4 ghi `THU_NGAN`; SRS ghi Lễ tân, Thu ngân, Quản lý và Kế toán — theo tệp luồng, chưa lệch hành vi vì luồng phẳng.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `Shift` | SELECT | `Id`, `HotelId`, `UserId`, `Status`, `OpenedAt`, `ClosedAt`, `OpeningCash`, `OpeningReason`, `SuggestedOpeningCash`, `ExpectedCash`, `CountedCash`, `Difference`, `DifferenceReason`, `CloseKind`, `ClosedByUserId`, `ApprovedByUserId`, `ForceReason`, `FirstCountedCash`, `FirstCountedAt`, `RecountCount` (lọc `HotelId`, `OpenedAt`, `UserId`, `Status`, `CloseKind`); `TotalCashIn`, `TotalCashOut`, `TotalDrop`, `TotalPayout` và `ExpectedCash` của ca chưa đóng tính ra khi đọc, không lưu |
| `ShiftCloseRequest` | SELECT | `ShiftId`, `Status`, `DecisionNote`, `UpdatedUser` — ghi chú duyệt của yêu cầu `Approved` ở khối 2 |
| `ShiftCashMovement` | SELECT | `ShiftId`, `Type`, `Amount`, `Reason`, `Recipient`, `IsVoided`, `VoidReason`, `ApprovalStatus`, `DecidedByUserId`, `DecidedAt`, `DecisionNote`, `CreatedDate`, `CreatedUser`, `UpdatedDate` — khối 5a, 5b, `TotalDrop`, `TotalPayout` |
| `ShiftOpeningEdit` | SELECT | `ShiftId`, `OldOpeningCash`, `NewOpeningCash`, `EditReason`, `CreatedDate`, `CreatedUser` — khối 5c và tiền đầu ca lúc mở |
| `ShiftDayCut` | SELECT | `HotelId`, `NightAuditLogId`, `Action`, `BusinessDate`, `CutAt`, `CutByUserId` — mốc đóng ngày ở khối 4 |
| `ShiftSetting` | SELECT | `MaxShiftHours` — cảnh báo ca mở quá giờ; chưa có dòng thì dùng 24, không INSERT |
| `Transaction` | SELECT | `HotelId`, `ShiftId`, `ReservationId`, `ServiceId`, `ServiceName`, `Nature`, `PaymentKind`, `IsCash`, `HasRealCash`, `ReferentType`, `DateSystem`, `PaymentRef`, `Total`, `Note`, `CreatedDate`, `CreatedUser` — đọc qua VW-05 theo `ShiftId` (dạng gom và dạng danh sách); MOD-10 KHÔNG ghi `ShiftId` hay giao dịch nào |
| `Hotel` | SELECT | `Id`, `Name` — tiêu đề báo cáo (qua VW-07) |

Chức năng chỉ đọc: không INSERT, UPDATE hay DELETE bảng nào, không ghi nhật ký của lõi, không phát sự kiện (nên không cần outbox [chờ A-55]). Mọi bảng đã có tệp ở `sql-table/`; không có bảng nào còn thiếu tệp.

## Giao diện
[dev duyệt 2026-11-21] (Q-67, theo mặc định: chấp nhận các điểm đề xuất và điểm chung ở decisions.md; A-81) Căn cứ: loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`list`, `detail-dialog` cỡ `fullscreen`, `multi-tab-dialog` trong `fe-ui-catalog.yaml`; `ux/kinds/list.md`, `detail-dialog.md` mục "Footer theo cỡ hộp" và "`ct-info` trong hộp / tab CHỈ ĐỌC"); cột, bộ lọc, nút và thông điệp lấy từ bảng Hành động và Trường dữ liệu của SRS (`04_F05`) cùng AC-M10-031…036, 106, 115, 120, 129…132. **SRS không có mockup** (nguồn cũ không có màn ca; "bố cục danh sách và báo cáo là thiết kế mới của người viết") nên bố cục chi tiết là thiết kế mới của AI (D10). **Màn xem (D11):** SRS đã nêu màn báo cáo bàn giao ca mở từ nút Xem (`M10-F05-VIEW_DETAIL`), nên M2 theo SRS, không phải đề xuất thêm. In bằng `window.print()` theo tiền lệ F-08-07 (Q-64 điểm 5; lõi đã gỡ `ngx-print`); **chưa kiểm template khung có phiếu in** (vùng in và CSS in là thiết kế mới). Không phải danh mục nên điểm chung C1–C5 không áp.

**Màn và luồng.** M1 Danh sách ca (`list`, chỉ đọc) → bấm đúp hoặc nút `Xem` trên dòng → M2 Báo cáo bàn giao ca (`detail-dialog`, `dialog-fullscreen`, hai tab: *Báo cáo*, *Giao dịch của ca*) → nút `In báo cáo` → hộp thoại in của trình duyệt (không phải màn của ứng dụng) → đóng M2 (×) về M1. Không có thêm, sửa, xoá, không có hộp xác nhận.

**M1 — Danh sách ca.** Đầu trang: tiêu đề "Danh sách ca", nút `Làm mới`, trợ giúp; KHÔNG có `Thêm mới`, `Xuất Excel`, `Nhập Excel`, `Lịch sử` (UI-10-05-10). Dải `g-note` tông cảnh báo trên lưới khi khách sạn có ca chưa đóng quá `MaxShiftHours` giờ: "Ca đã mở quá [n] giờ, hãy đóng ca." (nêu số ca, kèm nút `Xem` đặt chip Chưa đóng; đếm trên mọi ca chưa đóng của khách sạn, không theo bộ lọc). Hàng chip trạng thái: *Tất cả · Chưa đóng · Đang mở · Chờ duyệt đóng · Đã đóng* (kèm số đếm; mặc định "Tất cả"). Lưới (8 cột hiện mặc định): STT · Mã ca (chọn và sao chép được) · Người dùng · Giờ mở · Giờ đóng · Trạng thái (pill: "Đang mở" xanh dương, "Chờ duyệt đóng" cam, "Đã đóng" xám; ca quá giờ thêm chữ phụ "quá [n] giờ") · Chênh lệch (số có dấu; trống với chính chủ ca của ca chưa đóng) · Loại đóng (pill xám có biểu tượng: "Thường", "Cưỡng bức"). Cột ẩn mặc định (bật trong cấu hình cột): Tiền đầu ca · Tiền kỳ vọng · Tiền đếm · Số lần đếm lại · Người duyệt. Hàng tìm ở tiêu đề cột: **Giờ mở** (khoảng Từ ngày–Đến ngày, mặc định 7 ngày gần nhất; ô khoá kèm tooltip "Bỏ qua khi lọc ca chưa đóng" khi chip là Chưa đóng, Đang mở hoặc Chờ duyệt đóng), **Người dùng** (chọn), **Trạng thái** (chọn, đồng bộ với chip), **Loại đóng** (chọn). Lỗi ngày hiện ngay dưới ô lọc và chặn gọi. "Xóa bộ lọc" về lại cửa sổ 7 ngày. Sắp mặc định `OpenedAt` giảm dần; phân trang 50 dòng (tối đa 100). Cột tác vụ: nút `Xem`. Rỗng chưa có dữ liệu: "Khách sạn chưa có ca nào" [AI đề xuất]; rỗng do lọc: "Không có ca nào khớp bộ lọc" + "Xóa bộ lọc"; lỗi tải: "Thử lại".

**M2 — Báo cáo bàn giao ca (`dialog-fullscreen`, chỉ đọc, KHÔNG footer).** Đầu hộp (`g-dialog-header`): tiêu đề "Báo cáo bàn giao ca · [mã ca] · [chủ ca]" kèm pill trạng thái ("Bản tạm, ca chưa đóng" khi chưa đóng); ở `header-actions`, theo thứ tự: công tắc *In kèm danh sách giao dịch* (khoá với chủ ca của ca chưa đóng, kèm tooltip lý do), nút icon `Tải lại`, nút `In báo cáo bàn giao ca` (chính, icon `print`, cuối cụm; khoá khi đang nạp hoặc đang dựng phụ lục); đóng bằng × hoặc Esc. Thân: `g-tabs` hai tab.
- **Tab *Báo cáo*:** một thẻ trắng rộng như khổ giấy (cũng là vùng in) gồm sáu khối đánh số. Khối 1 tiêu đề (tên báo cáo, khách sạn, mã ca, chủ ca, giờ mở, giờ đóng, loại đóng). Khối 2 tiền mặt `ct-info layout="table" bordered` theo nhóm (Đầu ca · Thu chi trong ca · Kết quả đếm · Người duyệt hoặc người đóng cưỡng bức); ô rỗng "—"; với chủ ca của ca chưa đóng các ô bị ẩn hiện "Ẩn tới khi đóng ca" kèm `g-note` tông info "Số tiền mặt của ca đang mở được ẩn với chủ ca cho tới khi ca đóng." Khối 3 bảng theo phương thức (Phương thức · Tiền mặt · Số GD thu · Tổng thu · Số GD chi · Tổng chi · Thu trừ chi; hàng tổng tiền mặt; dòng "Sửa sổ (không có tiền mặt thật)" ngoài hàng tổng). Khối 4 bảng theo ngày (Ngày · Thu tiền mặt · Chi tiền mặt · Sửa sổ · Thu không tiền mặt · Chi không tiền mặt) với dòng mốc "Ngày [ngày] được đóng lúc [giờ] bởi [người]" xen giữa các nhóm. Khối 5: bốn bảng nhỏ 5a Nộp két, 5b Chi tiền mặt, 5c Sửa tiền đầu ca, 5d Đảo dấu tiền mặt (nhãn "Ghi sau lần đếm đầu" và "Huỷ sau lần đếm đầu" dạng pill cam nhỏ ở dòng). Khối 6 ba ô chữ ký (Người giao ca in sẵn tên, Người nhận ca trống, Quản lý trống).
- **Tab *Giao dịch của ca (N)*:** lưới con chỉ đọc, 8 cột hiện: STT · Mã giao dịch · Giờ ghi · Mã đơn · Phương thức (kèm chữ phụ "Tiền mặt" khi `IsCash`) · Mã tham chiếu · Số tiền · Loại; ẩn mặc định: Ngày kinh doanh · Người ghi. Phân trang 50 dòng. Chú thích đầu tab: "Chỉ hiện trên màn hình; không nằm trong bản in trừ khi bật In kèm danh sách giao dịch."
- **Bản in:** `@media print` ẩn đầu hộp, tab, thanh cuộn và mọi thứ ngoài vùng in; sáu khối nối tiếp, ngắt trang trước phụ lục, bảng dài lặp tiêu đề cột và không cắt giữa dòng; phụ lục (khi bật) nạp hết các trang trước khi mở hộp in.

**Trạng thái và thông báo.** Nạp: `g-skeleton`; lỗi nạp: `g-error-state` + "Thử lại". Không còn ca: "Dữ liệu không tồn tại" và về M1. Ca chưa đóng, người xem không phải chủ ca: bản tạm đủ số. Không có hộp xác nhận (chỉ đọc, không phá huỷ).

**Hình phác (M1 / M2).**
```
 M1  Danh sách ca                                              [Làm mới] [?]
 (!) Có 1 ca đã mở quá 24 giờ, hãy đóng ca.                      [Xem]
 Tất cả (12) | Chưa đóng (2) | Đang mở (1) | Chờ duyệt đóng (1) | Đã đóng (10)
 STT Mã ca Người dùng Giờ mở         Giờ đóng       Trạng thái    Chênh lệch Loại đóng
  1  105   An         21/11 14:00     —              Chờ duyệt đóng   (ẩn)    —        [Xem]
  2  104   Bình       20/11 22:00     21/11 07:10    Đã đóng       -150.000   Cưỡng bức [Xem]

 M2 (fullscreen)  Báo cáo bàn giao ca · 104 · Bình   [ In kèm GD: tắt ] [Tải lại] [In báo cáo bàn giao ca]  ×
  [ Báo cáo | Giao dịch của ca (14) ]
  ┌ 1 BÁO CÁO BÀN GIAO CA — Khách sạn Sen — Ca 104 — Chủ ca Bình — Mở 20/11 22:00 — Đóng 21/11 07:10 ┐
  │ 2 Tiền mặt  Đầu ca 2.000.000 | Thu 1.500.000 | Chi 0 | Nộp két 0 | Chi tiền mặt 0 | Kỳ vọng 3.500.000 │
  │             Đếm 3.350.000 | Chênh lệch -150.000 | Đóng cưỡng bức bởi Quản lý: "Bình nghỉ ca"       │
  │ 3 Theo phương thức ...  4 Theo ngày kinh doanh ...  5a 5b 5c 5d ...                                │
  │ 6 Người giao ca: Bình      Người nhận ca: ______      Quản lý: ______                              │
  └──────────────────────────────────────────────────────────────────────────────────────────────────┘
```

**Điểm cần dev quyết**
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-10-05-1 | M1 là `list` chỉ đọc; M2 báo cáo là `detail-dialog` `dialog-fullscreen` (nhiều vùng, nhiều bảng) có hai tab, KHÔNG footer, hành động ở đầu hộp, đóng bằng × (SRS có nút `Đóng` thì × đảm nhiệm) | `dialog-xl` một thẻ cuộn dọc kèm footer chỉ nút `Đóng`: đúng chữ SRS "nút Đóng" nhưng hẹp cho bảng 7 cột và bảng giao dịch |
| UI-10-05-2 | In bằng `window.print()` với CSS in trên chính vùng báo cáo (đúng SRS "mở hộp thoại in của trình duyệt"; tiền lệ F-08-07, Q-64 điểm 5); khổ A4 dọc, không logo, một liên; chưa kiểm template khung | Máy chủ dựng PDF và tải về (mẫu `report-artifacts`): mẫu in ổn định, kiểm soát khổ giấy nhưng ngoài SRS, cần endpoint dựng PDF; thêm logo và khổ K80 cho máy in nhiệt: cần quyết mẫu in (OQ-M10-012 đã đóng "không logo") |
| UI-10-05-3 | 8 cột hiện mặc định của M1: STT, Mã ca, Người dùng, Giờ mở, Giờ đóng, Trạng thái, Chênh lệch, Loại đóng; ẩn mặc định Tiền đầu ca, Tiền kỳ vọng, Tiền đếm, Số lần đếm lại, Người duyệt (SRS có 12 cột, luật khung ≤ 8) | Hiện Tiền kỳ vọng và Tiền đếm thay cho Loại đóng: thấy ngay số tiền nhưng mất cột Loại đóng (lọc Cưỡng bức vẫn có ở ô lọc cột) |
| UI-10-05-4 | Hàng chip trạng thái (Tất cả, Chưa đóng, Đang mở, Chờ duyệt đóng, Đã đóng) cùng ô lọc Trạng thái ở tiêu đề cột; chip cần endpoint `Count` (khung đòi, ngoài SRS) **Đổi 2026-12-11 (dev chốt, decisions Shift #32):** chỉ hàng chip (không ô lọc Trạng thái ở cột); thêm «Bộ lọc nâng cao» của lõi với các trường Mã ca, Giờ mở, Giờ đóng, Trạng thái, Tiền đầu ca, Số lần đếm lại — không lọc theo kỳ vọng, tiền đếm, chênh lệch (đếm mù). | Chỉ ô lọc ở cột, không chip, không `Count`: gọn hơn nhưng khó bấm nhanh "Chưa đóng" (đường vào của vướng NA-08) |
| UI-10-05-5 | Lọc ngày là ô khoảng ở tiêu đề cột Giờ mở, mặc định 7 ngày bằng `defaultTimeWindow` (nút "Xóa bộ lọc" về 7 ngày); ô khoá khi chip là Chưa đóng, Đang mở, Chờ duyệt đóng **Đổi 2026-12-11 (dev chốt, decisions Shift #32):** ô ngày không khoá theo chip; dưới thanh công cụ có dòng «Ca chưa đóng luôn hiện, kể cả ngoài khoảng ngày». | Hai ô Từ ngày và Đến ngày riêng ở đầu trang (đúng chữ SRS nhưng ngoài luật L4 tìm ở cột) |
| UI-10-05-6 | Dải cảnh báo ca quá giờ đếm trên MỌI ca chưa đóng của khách sạn (không theo bộ lọc) kèm nút `Xem`; pill "quá [n] giờ" ở dòng (cần một giá trị đếm riêng trong phản hồi danh sách) | Chỉ pill ở dòng như SRS "dòng cảnh báo": không dải, nhưng ca quên quá 7 ngày không hiện dưới bộ lọc mặc định nên dễ bỏ sót |
| UI-10-05-7 | M2 chia hai tab (Báo cáo, Giao dịch của ca): vùng in tách khỏi lưới giao dịch phân trang, đúng SRS "bảng Giao dịch chỉ hiện trên màn hình" | Một trang cuộn dọc có hai thẻ: thấy cả hai cùng lúc nhưng lưới phân trang lồng trong trang cuộn, khó tách khỏi vùng in |
| UI-10-05-8 | Công tắc *In kèm danh sách giao dịch* đặt ở đầu hộp ngay cạnh nút In (một thao tác), khoá với chủ ca của ca chưa đóng | Hộp "Tuỳ chọn in" mở khi bấm In có công tắc và nút `In`: thêm một bước nhưng rõ phạm vi in |
| UI-10-05-9 | Với chủ ca của ca chưa đóng, các ô tiền bị ẩn giữ nguyên chỗ và hiện "Ẩn tới khi đóng ca" kèm một dải `g-note` giải thích (người dùng hiểu vì sao trống) | Bỏ hẳn dòng bị ẩn: gọn hơn nhưng người dùng tưởng số bằng 0 |
| UI-10-05-10 | M1 không có `Xuất Excel`, `Nhập Excel`, `Lịch sử`, `Thêm mới`, `Xoá` (SRS: MOD-10 không xuất file ở giai đoạn 1, BR-M10-050; chỉ đọc; điểm chung C3) | Thêm `Xuất Excel` theo chuẩn `list` (R83): thêm endpoint `Export` và mã hành động, ngoài SRS và ngoài phạm vi "chỉ in" |
| UI-10-05-11 | In không ghi nhật ký (đúng SRS chỉ đọc; báo cáo không có dữ liệu cá nhân của khách), nút `In` mở thẳng hộp in | Gọi lệnh ghi nhận lần in rồi mới mở hộp in như F-08-07: có dấu vết ai in báo cáo số tiền kỳ vọng, nhưng ngoài SRS và thêm điểm lỗi (lõi lỗi thì không in) |
| UI-10-05-12 | Nút icon `Tải lại` ở đầu M2 để làm mới bản tạm của ca chưa đóng (số tính lúc xem) [AI đề xuất, SRS không nêu] | Không có nút: người dùng phải đóng và mở lại báo cáo để thấy giao dịch mới |

## Còn mở
- Giao diện: đề xuất ở mục Giao diện dev đã duyệt theo mặc định ngày 2026-11-21 (A-81), gồm mười hai điểm UI-10-05-1…12; mặc định đang dùng là cột "Đề xuất mặc định".
- **OQ-M10-030** (SRS còn mở) — nguồn danh sách người dùng được gán cho khách sạn (bộ lọc Người dùng; cũng dùng cho cảnh báo khách sạn một người ở F-10-06): lõi chưa xác minh có cung cấp. Đang dùng: danh sách của lõi khi có, nguồn dự phòng là mọi người có ít nhất một ca ở khách sạn (đọc từ `Shift`) (R-10-05-6).
- **OQ-M10-036** (SRS còn mở) — quản lý thấy `ExpectedCash` của ca chưa đóng ở danh sách này (luồng phẳng D12) nên đếm mù của đóng cưỡng bức (F-10-04) chỉ bảo vệ trong hộp thoại. Đang dùng (SRS giữ): không ẩn với quản lý (R-10-05-9).
- **OQ-M10-045** (SRS còn mở) — danh sách ca và báo cáo chưa hiện hay lọc theo ca định nghĩa (`Shift.ShiftDefinitionId`, F-10-09) và `ShiftDefinitionId` bất biến sau Mở ca. Đang dùng: chưa làm (R-10-05-35); nếu cần thì thêm cột Ca, ô lọc ở M1 và dòng ở khối 1, sửa tệp này trước.
- Vì còn ba câu OQ trên nên `trang_thai: de-xuat`.
- SRS tự lệch: BR-M10-091 kết câu "Chủ ca của ca chưa đóng thấy tổng khối 5d như mọi số tiền mặt khác khi đã Xem chênh lệch" trong khi BR-M10-065 và BR-M10-048 (hợp đồng 0.4.43) nói MỌI màn khác ngoài kết quả Xem chênh lệch ở Đóng ca đều ẩn số tiền mặt cho tới khi ca `Closed`, kể cả sau khi Xem. Đang theo BR-M10-065 (ẩn, R-10-05-24): tổng khối 5d là một phần của tiền mặt thu chi nên để lộ sẽ lộ `TotalCashOut`.
- SRS nói phụ lục In kèm danh sách giao dịch gồm "loại, mã đơn, dịch vụ, số tiền, mã tham chiếu" (BR-M10-096) còn bảng Giao dịch của ca có thêm Mã giao dịch, Giờ ghi, Ngày kinh doanh, Tiền mặt, Người ghi (BR-M10-049). Đang dùng: phụ lục gồm cột của bảng Giao dịch của ca đang hiện, ít nhất năm cột BR-M10-096 (R-10-05-30).
- Tên cột tên người dùng của lõi (`adm.User`) chưa kiểm ngoài script `adm`; "Ghi chú duyệt" lấy từ `ShiftCloseRequest.DecisionNote` của yêu cầu `Approved` (R-10-05-16) là [AI đề xuất]: SRS chỉ nói "người duyệt kèm lý do".
- Mốc đóng ngày ở khối 4 phụ thuộc F-10-07 ghi `ShiftDayCut` khi nhận EV-10 (phát qua outbox của lõi, [chờ A-55]); khách sạn đã có dòng Close ở `NightAuditLog` từ trước chưa có `ShiftDayCut` thì chưa có mốc cho tới khi nạp (OQ-M10-043, việc triển khai).
- Tên quyền `Shift/Index`, `Shift/Report`, `Shift/ReportPrint`, tên các mã lỗi kỹ thuật và khổ giấy A4 dọc là [AI đề xuất], chốt ở GĐ 6.
- **A-108 (2026-11-30): với chủ ca của ca chưa đóng, `NumbersHidden` ẩn cả bảng giao dịch tiền mặt của ca và các khối báo cáo có số tiền (3, 4, 5a, 5b, 5c, 5d); chỉ khối phi tiền còn hiện.**
