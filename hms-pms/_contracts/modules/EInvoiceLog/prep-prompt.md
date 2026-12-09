# prep-prompt — EInvoiceLog (dev chốt 2026-12-03, A-147)

> Ráp ở Bước 1 của `/gen-module 35 45` từ: prompt `_plan/prompts/35-EInvoiceLog.md`, chức năng `F-09-06` (nguồn chuẩn của quy tắc `R-09-06-*`, lỗi, «Tác động bảng», giao diện — đã `[dev duyệt 2026-11-21]`, A-81; 14 điểm UI-09-06-1…14 theo cột «Đề xuất mặc định»), `_architecture/sql-table/*.sql`. F-09-06 ở §4 tệp luồng (chỉ đọc, KHÔNG key). Dev trả lời «chốt» = nhận mọi đề xuất Q1…Q5 của phỏng vấn.

```
Module: EInvoiceLog   (moduleName: Main; spec = thư mục = controller = EInvoiceLog; route api/main/EInvoiceLog; FE features/main/e-invoice-log; entity gốc EInvoiceProviderRef — chỉ để khung; màn chính đọc EInvoice / EInvoiceProviderLog)
Các bảng liên quan:
- EInvoiceProviderRef, EInvoiceProviderLog → (chu-dinh-nghia theo kế hoạch; model + repository ĐÃ CÓ (do #34 tạo) ⇒ DÙNG NGUYÊN, chỉ THÊM hàm đọc; KHÔNG sửa cột / cấu hình EF; KHÔNG ghi gì ở lượt này vì M6 hoãn)
- EInvoice, EInvoiceItem, EInvoiceItemSource, EInvoiceReservation, EInvoiceTaxSummary, EInvoiceProviderConfig, EInvoiceProviderConfigValue, EInvoiceSetting, Hotel, Reservation, ReservationRoom, TimeSystem, Transaction → (lookup, external — CHỈ ĐỌC, đã có; thêm hàm đọc ở repository khi cần, không sửa hàm cũ)

── MÀN HÌNH ── (mục Giao diện F-09-06, [dev duyệt 2026-11-21]; CHỈ các màn sau)
Một trang, HÀNG TAB (U21), mỗi tab một list:
M1 tab Hoá đơn (chip trạng thái + số đếm qua Count; chip «Quá thời hạn lưu (N)»; nút «Kiểm Đóng ngày» mở M7; 8 cột mặc định) ·
M2 hộp chi tiết hoá đơn (detail-dialog, dialog-fullscreen, CHỈ ĐỌC, KHÔNG footer; 4 tab Thông tin chung · Dòng hàng và thuế · Bill và đơn · Lịch sử và quan hệ; menu ⋮ «Nhật ký nhà cung cấp của hoá đơn này») ·
M3 tab Nhật ký nhà cung cấp (chip Tất cả · Thành công · Lỗi; nút «Xem nội dung» chỉ khi có quyền ViewPayload) ·
M4 hộp nội dung gửi và nhận (detail-dialog, dialog-xl, footer Đóng, g-note cảnh báo, cắt 20000 ký tự, KHÔNG sao chép / tải) ·
M5 tab Bill đã lập hoá đơn (hai ô tra cứu Mã đặt phòng / Mã giao dịch + nút Tra cứu, lưới trống tới khi tra) ·
M7 hộp lọc Kiểm Đóng ngày (hộp tự dựng dialog-md, Đặt lại · Huỷ · Áp dụng).
KHÔNG M6 (xem file hoá đơn đã phát hành) — HOÃN (DEV CHỐT 1).

── NGUỒN DỮ LIỆU ── (a) Operational, theo khách sạn (HotelId) — mọi truy vấn lọc HotelId (H1).

── RULE ── theo F-09-06: mọi hàng R-09-06-*, bảng «Ngoại lệ & mã lỗi», «Tác động bảng» (trừ phần xem file R-09-06-30…41 — hoãn). Xem payload: ghi adm.Log (người, thời điểm, mã dòng log — KHÔNG nội dung, R-09-06-26), phản hồi no-store. Payload ghi / hiện nguyên văn theo D90 (OQ-M09-068).

DEV CHỐT (A-147)
1. HOÃN M6 «Xem hoá đơn đã phát hành» + quyền ViewFile (D87 «đợt sau»; chưa có nhà cung cấp thật, CSP frame-src chưa mở) ⇒ backlog.
2. Làm phần HỆ THỐNG còn thiếu của F-09-06: (a) GATE-07 + GATE-09 phần hoá đơn (R-09-06-44, 45): giao diện MỚI phía Folio `IFolioInvoiceLockGate` (bản mặc định «không vướng», TryAdd) + Folio GỌI nó ở đúng các chỗ đang ghi «Bỏ qua: hoá đơn MOD-09» (Cancel / Move / Replace / ghi giao dịch tiền — GATE-09) — sửa Folio CHỈ THÊM lời gọi, không đổi logic khác; MOD-09 cài bản thật (bill / giao dịch nằm trong hoá đơn còn hiệu lực ⇒ vướng Chặn, câu đúng tệp chức năng); (b) NA-30 = lớp `INightAuditCheck` đăng ký vào GATE-05 (R-09-06-47…54; luôn đúng MỘT dòng kết quả); (c) VW-12 = giao diện đọc + bản cài cho MOD-15 (R-09-06-55), CHƯA nối bên đọc. GATE-12 ĐÃ CÓ (`EInvoiceReservationUndoGateCheck`, A-146) — KHÔNG làm lại.
3. MỘT controller `EInvoiceLog`; hành động (quyền SSO): `Index` (M1 + Count + chi tiết danh sách) · `Detail` (M2) · `LogIndex` (M3) · `ViewPayload` (M4, mặc định KHÔNG cấp) · `Locks` (M5). Script đăng ký SSO mới `{app_root}/scripts/sql/2026-12-03_sso-119_e-invoice-log.sql` (số 119 dành riêng cho #35; từ khuôn sso-register-functions.sql; @ConfirmDb + @DryRun; KHÔNG cấp quyền vai trò).
4. Bộ list: KHÔNG Xuất, KHÔNG Nhập, KHÔNG ô chọn dòng / hàng loạt (SRS BR-M09-092 cấm xuất; màn chỉ đọc) ⇒ `listStandard.exclude: [export, import, bulk]` + dòng lý do ở decisions.md.
5. Menu: «Tra cứu hoá đơn điện tử» (RouterLink e-invoice-log) cạnh menu Hoá đơn điện tử của #34 (cùng nhóm cha).
6. Màn phức tạp M2 (detail fullscreen 4 tab) ⇒ HOÃN UI/UX: ux/kinds + control có sẵn, không CSS riêng; ghi nợ (ui-debt.md). Bám luật bố cục lõi 7.2.
7. Giao `pt-dev` hai lượt: (a) spec + BE (kể cả 2a/2b/2c); (b) FE sau khi BE xanh.
8. Chụp màn thật (ui-snap): BỎ QUA — chưa có tài khoản thử.
9. Không thêm màn / tính năng nào khác.
```
- Quy ước dự án: `_contracts/_architecture/_session/conventions.md` (H1 HotelScope; không `UpdateWhereAsync` / `ExecuteUpdate`; không cache danh mục theo khách sạn).
- Mẫu gần nhất: EInvoice (#34 — entity, repo, adapter, DTO hoá đơn), NightAudit checks (`FolioSealNightAuditCheck`, `DeclarationOverdueNightAuditCheck`), GATE-12 `EInvoiceReservationUndoGateCheck` + `IReservationInvoiceGate`, Folio Cancel/Move/Replace — xem bằng module-outline, đừng đọc cả tệp.
