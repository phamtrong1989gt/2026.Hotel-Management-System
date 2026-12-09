# prep-prompt — EInvoice (dev chốt 2026-12-03, A-144)

> Ráp ở Bước 1 của `/gen-module 34` từ: prompt `_plan/prompts/34-EInvoice.md`, chức năng `F-09-01`, `F-09-02`, `F-09-03` (nguồn chuẩn của quy tắc `R-09-0x-*`, lỗi, «Tác động bảng», giao diện — đã `[dev duyệt 2026-11-21]`, A-81), `_architecture/sql-table/*.sql`, `_architecture/16_NEW_BusinessFlow.md` (K37…K42). Dev trả lời «chốt» = nhận mọi đề xuất của bước phỏng vấn (Q1 a · Q2 ok · Q3 ok · Q4 bỏ qua).

```
Module: EInvoice   (moduleName: Main; spec = thư mục = controller = EInvoice; route api/main/EInvoice; FE features/main/e-invoice; entity gốc EInvoice; sở hữu EInvoice · EInvoiceItem · EInvoiceItemSource · EInvoiceReservation · EInvoiceTaxSummary)
Các bảng liên quan:
- EInvoice → (chính, OWNED; model + repository ĐÃ CÓ ⇒ DÙNG LẠI, chỉ thêm hàm; KHÔNG sửa cột / cấu hình EF)
- EInvoiceItem, EInvoiceItemSource, EInvoiceReservation, EInvoiceTaxSummary → (chính, OWNED; CHƯA có ⇒ TỰ TẠO model + repository theo sql-table; THEO KHÁCH SẠN nếu bảng có HotelId: IHotelScoped + HotelScopedRepository)
- EInvoiceProviderLog, EInvoiceProviderRef → (external, đọc-ghi; CHƯA có ⇒ TỰ TẠO model + repository theo sql-table, KHÔNG controller / dịch vụ / DTO riêng — B2)
- CommandRequest → (external, đọc-ghi theo RequestId, đã có)
- Customer, EInvoiceProviderConfig, EInvoiceProviderConfigValue, EInvoiceSetting, EInvoiceTaxRateMap, FolioPageInfo, Hotel, Partner, PartnerGroup, Reservation, ReservationRoom, Room, Service, TimeSystem, Transaction, TransactionItem, Unit → (lookup, external — chỉ đọc, đã có)

── MÀN HÌNH ── (mục Giao diện của F-09-01, 02, 03, [dev duyệt 2026-11-21]; CHỈ các màn sau)
M1 danh sách hoá đơn nháp · M2 bill chưa lập hoá đơn · M3 chọn bill để lập · M4 hộp lập nháp (dialog-xl, hai cột) · M5 hộp sửa nháp (toàn màn, không footer) · M6 danh sách chờ ký / đã ký · M7 hộp xác nhận ký / ký và phát hành / phát hành · M8 danh sách đã phát hành · M9 hộp huỷ hoá đơn đã phát hành (dialog-md) · M10 hộp sửa nháp điều chỉnh (master-detail, dialog-2xl) · M11 hộp chuỗi quan hệ (detail, dialog-xl)

── NGUỒN DỮ LIỆU ── (a) Operational, theo khách sạn (HotelId).

── RULE ── theo F-09-01, 02, 03: mọi hàng R-09-01-*, R-09-02-*, R-09-03-*, bảng «Ngoại lệ & mã lỗi», «Tác động bảng», GATE-10 / GATE-06 / GATE-12 như tệp chức năng; key K37…K42 đúng quyền / từ → sang / hành động nhật ký ở tệp luồng §3. Kiểm phụ thuộc module chưa sinh (#35 EInvoiceLog, #45 NotificationLog) ghi chú và bỏ qua, nêu ở báo cáo.

DEV CHỐT (A-144)
1. Làm ĐỦ ba chức năng F-09-01, F-09-02, F-09-03 (K37…K42) trong lượt này; #35, #45, #43 đợt 2 làm SAU (phụ thuộc #34).
2. Nhà cung cấp: MỘT giao diện bộ chuyển đổi chung (ký / phát hành / huỷ / điều chỉnh / thay thế / tra cứu / xem trước + bảng khả năng theo mục 6 SRS) + bộ chuyển đổi GIẢ LẬP (mã nhà cung cấp riêng, chạy thử trọn luồng, không gọi mạng, chỉ bật ở cấu hình nhà cung cấp có nhãn môi trường Thử). Bộ chuyển đổi thật MINVOICE / FAST / VIETTEL: KHÔNG viết (chưa có tài liệu API, OQ-M09-001) — chọn nhà cung cấp chưa có bộ chuyển đổi ⇒ lỗi rõ ràng, fail-closed; ghi nợ backlog.
3. Sự kiện EV-11, EV-24, EV-30 (nhận) và EV-12 (phát): chỉ để điểm móc (chưa có hộp sự kiện lõi, A-55); ghi backlog.
4. Dữ liệu cá nhân người mua (OQ-M09-019): che nháp khi nhận EV-24 (điểm móc), giữ hoá đơn từ Signed theo CF-09; nhật ký năm cột người mua chỉ «Tên trường: đã đổi» (R-09-01-53).
5. Các con số do module chọn (OQ-M09-011: trần 100 dòng / 20 đơn, 5 phút giữ IssueStartedAt, 60 giây chờ, 5 lần thử…) dùng đúng như tệp chức năng.
6. Bộ list: Xuất Excel CÓ ở các danh sách hoá đơn; Nhập Excel KHÔNG (`listStandard.exclude: import` — hoá đơn sinh từ bill); ô chọn dòng + hàng loạt CÓ đúng theo tệp chức năng (xoá nháp, ký nhiều).
7. Quyền (tên theo tệp luồng, R67): `EInvoice/Index` · `Detail` · `Export` · `CreateDraft` · `DeleteDraft` · `Sign` · `Issue` · `CancelSigned` · `CancelIssued` (+ hành động riêng của F-09-03 nếu tệp luồng có); thao tác con (Sửa nháp, Kiểm tra, Xem trước, Lấy số giấy tờ, gộp dòng) đi theo quyền của key chủ (A-18). Script đăng ký SSO `{app_root}/scripts/sql/*_sso-NNN_*.sql` từ khuôn `sso-register-functions.sql`, `@AppCode = hms`, có `@DryRun`; KHÔNG cấp quyền cho vai trò.
8. Idempotency: RequestId / CommandRequest; khoá chống phát hành hai lần (IssueStartedAt / IssueRequestId) đúng đặc tả; khoá bill khi ký (FolioPageInfo) và mở khoá khi huỷ Signed.
9. Màn phức tạp (M4, M5, M10) ⇒ HOÃN UI/UX: ux/kinds + control có sẵn, không CSS riêng; ghi nợ (ui-debt.md). Bám luật bố cục lõi 7.2 (UL22, UL24, tra cứu nâng cao, căn lề cột, ô số `cellNumber` cho số thập phân).
10. Khối lượng lớn ⇒ giao `pt-dev` nhiều lượt: (a) spec + BE cho cả ba chức năng; (b) FE. FE chỉ sau khi BE xanh. Lượt quá lớn thì tách theo chức năng, báo `partial` kèm việc còn lại.
11. Chụp màn thật (ui-snap): BỎ QUA — chưa có tài khoản thử (`ui-snap=skip(chưa có .local/ui-snap.cred)`).
12. Không thêm màn / tính năng nào khác; Hotel Link vẫn tạm dừng.
```
- Quy ước dự án: `_contracts/_architecture/_session/conventions.md` (H1; `RequireSameHotelAsync` cho khoá ngoại tới Reservation / Room / Service / Partner / Customer; không `UpdateWhereAsync` / `ExecuteUpdate`; không cache danh mục theo khách sạn).
- Mẫu gần nhất: Folio (#31, khoá bill, RequestId), Reservation (#28), Declaration (#37, quy trình nhiều trạng thái + nhà cung cấp ngoài), EInvoiceProvider (#33, cấu hình nhà cung cấp) — xem bằng module-outline, đừng đọc cả tệp.
