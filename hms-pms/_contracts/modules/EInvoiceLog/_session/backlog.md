# Backlog — EInvoiceLog

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

`[→]` = việc theo dõi ở nơi khác: sổ của module chủ, hoặc nhóm đề nghị lõi ở [de-nghi-loi.md](../../../_plan/de-nghi-loi.md).

- [ ] M6 «Xem hoá đơn đã phát hành» + quyền `ViewFile` (R-09-06-30…41; ghi `EInvoiceProviderLog` Action 8 + adm.Log) — HOÃN (DEV CHỐT 1, D87; chưa có nhà cung cấp thật, CSP frame-src chưa mở) · VIBE · BE+FE+spec
- [ ] M2 UI/UX đầy đủ + ô lọc Người huỷ (ui-debt.md) · VIBE · FE
- [x] #34 `EInvoiceSearchPagedCommand.Status` (List) thiếu `CommaSeparatedEnumListBinder` ⇒ chip chọn nhiều «2,4» có thể không bind — kiểm ở #34 (không sửa ở #35) · FIX · BE (#34) ⟶ ĐÓNG 2026-12-27 (A-238): `EInvoiceSearchPagedCommand.Status` đã gắn `CommaSeparatedEnumListBinder`.
- [x] ~~FixLink của NA-30 mở chi tiết ở màn #34~~ — không còn: NA-30 đã bỏ (dev 2026-12-13: hoá đơn điện tử không liên quan đến đóng ngày).
- [x] ~~Đường dẫn bộ lọc từ kết quả GATE-05 sang M1~~ — không còn: NA-30 đã bỏ (dev 2026-12-13: hoá đơn điện tử không liên quan đến đóng ngày).
- [x] VW-12 (`IEInvoiceReportView`) chưa có bên đọc — nối khi làm MOD-15 · VIBE · BE (MOD-15) ⟶ ĐÓNG 2026-12-27 (A-238): `RevenueReportService.Reconciliation.cs` đọc `IEInvoiceReportView` (báo cáo đối chiếu hoá đơn, A-215).
- [ ] Đếm chip cho M3 (Thành công / Lỗi) nếu dev muốn số đếm: thêm endpoint `LogCount` (decisions #18) · SPEC · BE+FE
- [ ] Hai trang «Tra cứu» và «Nhật ký nhà cung cấp» đã mở thật 25/12/2026 (`.local/review-20261225/snap/g-hoa-don-khai-bao/hd-tra-cuu.jpg`, `hd-nhat-ky-ncc.jpg`). Còn chưa rà UI/UX kỹ như đợt 5 · FE
- [→] LÕI (đề xuất, đợt 5): `/e-invoice-log/locks` báo cảnh báo console NG01354 (`ct-textbox` dùng `ngModel` không có tên form) — lỗi ở control lõi, PMS chưa vá. ⟶ chờ lõi: nhóm 8 ở `_contracts/_plan/de-nghi-loi.md`.

## Review UX độc lập 2026-12-24 (cụm E, chỉ FE) — việc CHƯA làm
- [ ] **CẦN BE** (S10c): cột «Mã đặt phòng» ở tab Hoá đơn (mã đầu + «+n») kèm ô lọc ở cột đó thay ô «Số đơn» đang ẩn — `EInvoiceLogListItemDTO` mới có `OrderCount`, chưa có danh sách mã đặt phòng (dựng ở `EInvoiceLogService.Invoice.cs` · `ToListItemsAsync`) và lệnh tìm chưa lọc theo mã đặt phòng của cột; thêm `BookingReferences` (+ ô lọc) rồi FE mới nối · VIBE · BE+FE
- [x] (2026-12-24, decisions #28) Hàng chip «Quá thời hạn lưu» chỉ giữ chỗ vô hình tới khi ngữ cảnh về (`ctxLoaded`) — đã đúng chuẩn «giữ chỗ trước khi về», giữ nguyên · FE
- [x] (2026-12-24, decisions #28, R1) Lỗi cặp ô «Ký từ lúc / Ký đến lúc» đổi sang dạng `{ signedRange: { messageKey } }` để lõi hiện câu dưới ô · FE
- [x] Nhãn dựng bằng `translate.instant` không dựng lại khi đổi ngôn ngữ — không làm vì app cố định tiếng Việt · FE ⟶ ĐÓNG 2026-12-27 (A-238): A-237 (14): PMS chỉ chạy tiếng Việt, chưa làm nút đổi ngôn ngữ. Khi nào mở nút đó thì xem mục «dựng lại nhãn» ở sổ Reservation.
