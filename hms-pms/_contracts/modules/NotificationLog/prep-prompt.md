# prep-prompt — NotificationLog (dev chốt 2026-12-03, A-147)

> Ráp ở Bước 1 của `/gen-module 35 45` từ: prompt `_plan/prompts/45-NotificationLog.md` (sửa theo A-101), chức năng `F-14-04`, `F-14-05`, `F-14-06` (nguồn chuẩn của quy tắc `R-14-0x-*`, lỗi, «Tác động bảng», giao diện — `[dev duyệt 2026-11-21]`, A-81; các điểm UI-14-0x-* theo cột «Đề xuất mặc định»), `_architecture/sql-table/*.sql`, `_architecture/16_NEW_BusinessFlow.md` (K73…K76). Dev trả lời «chốt» = nhận mọi đề xuất Q1…Q6 của phỏng vấn.

```
Module: NotificationLog   (moduleName: Main; spec = thư mục = controller = NotificationLog; route api/main/NotificationLog; FE features/main/notification-log; entity gốc NotificationLog; sở hữu NotificationLog · NotificationBatchItem · NotificationScheduleState · NotificationAlertSeen)
Các bảng liên quan:
- NotificationLog → (chính, OWNED; model + repository ĐÃ CÓ ⇒ DÙNG LẠI, chỉ THÊM hàm; KHÔNG sửa cột / cấu hình EF)
- NotificationBatchItem, NotificationScheduleState, NotificationAlertSeen → (chính, OWNED; CHƯA có ⇒ TỰ TẠO model + cấu hình EF + repository theo sql-table (bảng đã có trên HMS.OPER, cột 12 / 8 / 4); THEO KHÁCH SẠN nếu bảng có HotelId: IHotelScoped + HotelScopedRepository)
- Customer, CustomerChannelConsent, Hotel, NotificationHotelSetting, NotificationRule, NotificationTemplate, Product, Reservation, ReservationRoom, ReservationRoomCustomer, Room, RoomType, TimeSystem, Warehouse → (lookup, external — CHỈ ĐỌC, đã có)

── MÀN HÌNH ── (mục Giao diện F-14-04, 05, 06, [dev duyệt 2026-11-21]; CHỈ các màn sau)
M1 Nhật ký gửi thông báo (list; chip trạng thái + Count; khoảng ngày cột Thời điểm bắt buộc, defaultTimeWindow 7 ngày; hai ô tìm ở tiêu đề cột Địa chỉ nhận / Mã đặt phòng; 8 cột mặc định) ·
M2 Chi tiết dòng nhật ký (detail-dialog, dialog-xl; Gửi lại · Gửi lại tới địa chỉ khác · Lịch sử ở đầu hộp) ·
M3 Xác nhận gửi lại (confirm, dialog-md, API chạy trong hộp) ·
M4 Gửi tới địa chỉ khác (form-dialog tự dựng, dialog-md: địa chỉ + lý do ≤ 500, dòng «Sẽ gửi tới») ·
M5 Tác vụ theo lịch và nhắc (ops-config-page; trạng thái quét từng loại mốc) · M6 Xác nhận chạy ngay (confirm) ·
M7 Cảnh báo vận hành (list; huy hiệu «N cảnh báo mới»; đánh dấu đã xem theo người dùng) · M8 Nội dung cảnh báo (detail-dialog, dialog-md).

── NGUỒN DỮ LIỆU ── (a) Operational, theo khách sạn (HotelId) — mọi truy vấn lọc HotelId (H1); job nền chạy theo TỪNG khách sạn.

── RULE ── theo F-14-04, 05, 06: mọi hàng R-14-04-*, R-14-05-*, R-14-06-*, «Ngoại lệ & mã lỗi», «Tác động bảng»; key K73…K76 đúng tệp luồng §3 (K74 quyền NotificationLog/Resend, hành động nhật ký ResendNotification). Dòng nhật ký chỉ ghi thêm (INV-01); ĐÚNG ba ngoại lệ ghi đè của R-14-04-4.

DEV CHỐT (A-147)
1. Phạm vi khi lõi CHƯA có hộp sự kiện (A-55): dùng `IEventPublisher` / `IEventHandler<T>` đồng bộ trong tiến trình hiện có của PMS. LÀM: khung gửi chung (F-14-04: kiểm mẫu, đồng ý, địa chỉ, dựng nội dung, giao lõi gửi, MỘT dòng nhật ký mỗi lần xử lý kể cả Skipped), gửi lại tay K74 (M3, M4), tự thử lại Failed (CF-22, RetryCount), che địa chỉ K76 khi nhận `CustomerAnonymizedEvent` (EV-24) + đổi CustomerId khi `CustomerMergedEvent` (EV-30) + hết hạn lưu CF-26; quét lịch F-14-05 bằng `BackgroundService` TRONG API (mẫu `DeclarationFileSweeper`, mỗi lượt một scope DI, chịu lỗi, báo `IBackgroundJobRegistry` nếu có), EV-17 xử lý trong tiến trình; cảnh báo vận hành F-14-06 từ EV-10 (`NightAuditClosedEvent`), EV-13 (`StockNegativeEvent`), EV-14 (`ShiftClosedEvent`), EV-23 (`NightAuditCloseFailedEvent`) — bên nhận KHÔNG BAO GIỜ ném ra nơi phát (bắt lỗi, ghi log máy chủ; không làm hỏng giao dịch nghiệp vụ). KHÔNG LÀM: gửi theo sự kiện nghiệp vụ đặt phòng / chọn quy tắc / người nhận / gộp lô (F-14-02 = #43 đợt 2); EV-32 (MOD-16, giai đoạn 2); K75 thư trả lại (lõi chưa có điểm báo ngược ⇒ ⚠️ STUB + backlog).
2. Nối `IMessageDispatcher` của lõi (A-101 điểm a…h): Purpose MỘT mã `pms.notification`; TemplateCode = mã mẫu PMS; Mode lấy từ cấu hình (vd `Pms:Notification:DispatchMode`), MẶC ĐỊNH `Fake`; Email: HtmlBody dựng từ mẫu PMS (giá trị biến HTML-encode), SMS: HtmlBody rỗng; kênh PMS 0 / 1 → `MessageChannel` 1 / 2. Quy đổi kết quả: Accepted · Delivered · Simulated → Sent; Failed · Undelivered → Failed (tự thử lại); Bounced → Bounced; SubmissionUnknown → Failed mã `KHONG_RO_KET_QUA`, KHÔNG tự thử lại (tránh gửi trùng), gửi lại tay được; ErrorCode `route_not_configured` → Skipped `CHUA_CAU_HINH_TUYEN`. IdempotencyKey theo TỪNG dòng nhật ký (vd `pms-ntf:{LogId}`). ProviderCode / ProviderMessageId dài hơn cột PMS ⇒ cắt. Thời gian chờ khoá / chữ lý do: theo tệp chức năng (R-14-04-13, …).
3. MỘT controller `NotificationLog`; hành động (quyền SSO): `Index` (M1 + Count) · `Detail` (M2) · `Resend` (CẢ hai nút gửi lại — UI-14-04-10, theo tệp luồng) · `Schedule` (M5) · `RunNow` (M6) · `Alerts` (M7 + huy hiệu) · `MarkSeen`. (Thay cho tên `NotificationSchedule/*`, `NotificationAlert/*` [AI đề xuất] ở F-14-05, F-14-06.) Script đăng ký SSO mới `{app_root}/scripts/sql/2026-12-03_sso-120_notification-log.sql` (số 120 dành riêng cho #45; khuôn sso-register-functions.sql; @ConfirmDb + @DryRun; KHÔNG cấp quyền vai trò).
4. Bộ list: KHÔNG Xuất, KHÔNG Nhập (SRS cấm; nhật ký chứa địa chỉ khách — UI-14-04-1); không hàng loạt ⇒ `listStandard.exclude: [export, import, bulk]` + dòng lý do ở decisions.md.
5. Job quét lịch BẬT mặc định, tắt được bằng cấu hình (vd `Pms:NotificationScheduler:Enabled`); chu kỳ theo `ScanIntervalMinutes` của từng khách sạn (NotificationHotelSetting). Gửi thật chỉ khi Mode = Live (cấu hình môi trường).
6. Menu: ba mục «Nhật ký gửi thông báo» · «Tác vụ theo lịch» · «Cảnh báo vận hành» cùng nhóm cha với Mẫu / Quy tắc / Thiết lập thông báo (#42, #43, #44). Ba route con dưới `notification-log` (một RouterLink controller).
7. Không màn phức tạp ⇒ 1b bỏ qua (ux/kinds). Bám luật bố cục lõi 7.2.
8. Giao `pt-dev` hai lượt: (a) spec + BE; (b) FE sau khi BE xanh.
9. Chụp màn thật (ui-snap): BỎ QUA — chưa có tài khoản thử.
10. Việc tay sau sinh: tạo tuyến gửi ở lõi cho mục đích `pms.notification` (cần mẫu lõi mang mã này cho mỗi kênh để màn tuyến chọn được).
```
- Quy ước dự án: `_contracts/_architecture/_session/conventions.md` (H1 HotelScope; `RequireSameHotelAsync`; không `UpdateWhereAsync` / `ExecuteUpdate`; không cache danh mục theo khách sạn).
- Mẫu gần nhất: NotificationRule (#43 đợt 1), NotificationTemplate (#42), NotificationSetting (#44), `DeclarationFileSweeper` (job nền), các `IEventHandler<T>` hiện có (vd bên nhận `HotelCreatedEvent`), Folio / Declaration cho RequestId — xem bằng module-outline, đừng đọc cả tệp.
