# Backlog — BookingStatus

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

- [ ] BE: sinh script đăng ký quyền SSO `BookingStatus/Index · Detail · Edit · Delete · Export` (khuôn `sso-register-functions.sql`, `@AppCode = hms`) để r84 RA3 xanh — SPEC / BE
- [ ] Đề xuất cho LÕI (không tự vá): (a) preset batch `Activate` / `Deactivate` hỗ trợ cờ `Status` bool + bước xác nhận theo số tham chiếu (bulk-toggle có hộp M6) — LÕI; (b) bộ thực thi lô ghi nhật ký từng trường theo từng dòng (R-01-04-20) — LÕI; (c) `sqlCache` có `transform` sắp Name tiếng Việt — LÕI
- [x] A-97 (2026-11-26, /vibe): chuyển Nguồn đặt phòng sang THEO KHÁCH SẠN (spec + BE + FE + test) · VIBE · BE/FE/spec
- [ ] A-97: script chuyển dữ liệu (thêm `HotelId`, chép nguồn cho MỌI khách sạn đang có, trỏ lại `Reservation.BookingStatusId` theo `Code`, đổi chỉ mục `UX_BookingStatus_HotelId_*`) — MỘT script chung ở lượt sau; CHƯA có thì màn lỗi trên CSDL cũ (thiếu cột `HotelId`) · VIBE · SQL
- [ ] Script `scripts/sql/2026-11-22_seed-danh-muc-khach-san.sql` chèn `BookingStatus` KHÔNG có `HotelId` ⇒ sẽ lỗi trên bảng mới; xử lý cùng script chuyển dữ liệu (điều phối) · VIBE · SQL
- [ ] A-97: «khách sạn mới tự tạo danh mục mặc định» (TRUC_TIEP / DIEN_THOAI / WEBSITE / OTA — R-01-04-12, R-01-04-17) — làm sau · VIBE · BE
- [ ] Khi sinh MOD-06: `Reservation` sang `IHotelScoped` + repository có phạm vi, gỡ khỏi `OutstandingReadOnlyModels`; kiểm `BookingStatusId` cùng khách sạn trước khi lưu đơn; mở API ô chọn (VW-10) — decisions #16, #19 · VIBE · BE
- [ ] CÓ SẴN (không do A-97): `EditBookingStatusCommand.Status` mặc định `true` — client bỏ trường ⇒ lặng lẽ bật cờ (bài học #13): đổi `bool?` + `[Required]` · FIX · BE
- [ ] FE: hộp Thêm / Sửa đang mở khi đổi khách sạn KHÔNG tự đóng — Sửa / Xoá bị máy chủ chặn 403, nhưng Lưu của hộp Thêm sẽ ghi vào khách sạn MỚI; hộp Nhập Excel của lõi cũng vậy (dùng chung mọi màn theo khách sạn ⇒ đề xuất lõi đóng hộp khi đổi đơn vị) · VIBE · FE / LÕI
- [ ] Nhóm menu SSO của script `sso-060` (nếu đặt «Danh mục dùng chung») không còn đúng tên với danh mục theo khách sạn — dev chốt · SPEC · SQL
- [ ] CÓ SẴN (không do A-97): `BookingStatusService` còn `NormalizePageSize` / `ValidateSortBy` / `Quote` / `FlagText` tự viết (bài học #2: dùng `ListStandard` / `ChangeLogText` của lõi) · FIX · BE
- [x] FE (điều phối, 2026-12-24): bundle `assets/i18n-platform` CŨ so với nguồn (thiếu `booking-status.chipOn` / `chipOff`…) ⇒ chạy `npm run i18n:build` trước khi xem màn (agent cụm A không được sửa `FE/src/assets/i18n/*`) · FIX · FE ⟶ ĐÓNG 2026-12-24 (R13-A): điều phối đã chạy `npm run i18n:build`; bundle `assets/i18n-platform/vi.json` + `en.json` có khoá booking-status.chipOn (kiểm bằng lệnh đọc JSON).
