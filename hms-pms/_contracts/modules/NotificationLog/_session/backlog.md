# Backlog — NotificationLog

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

- [ ] K75 thư trả lại: ⚠️ STUB — lõi chưa có điểm báo ngược (webhook nhà cung cấp → PMS); khi có: tìm dòng Sent theo (ProviderCode, ProviderMessageId), ghi Bounced `#BOUNCE` (R-14-04-43, 44) · LÕI + VIBE · BE
- [ ] Job nền cần «ngữ cảnh khách sạn hệ thống» ở H1 (thay tài khoản dịch vụ dựng HttpContext) · LÕI/H1 · BE
- [ ] Gửi dòng đệm lô quá 24 giờ + nhóm EV-20 ngoài lô trong lượt chạy (R-14-05-4) — thuộc F-14-02 #43 đợt 2 · VIBE · BE
- [ ] EV-32 cảnh báo đơn kênh hết phòng (MOD-16, GĐ 2) · VIBE · BE
- [ ] Đồng bộ `_architecture/sql-table/NotificationLog.sql` + `enums.md` với hai mã lý do mới (DEV CHỐT 2) · SPEC · kiến trúc
- [ ] Hộp sự kiện lõi (A-55): thay `NotificationEventScope` đồng bộ bằng inbox — giao lại khi lỗi (R-14-04-29) · LÕI · BE
- [ ] FE lượt 2: M1–M8 + ba route con dưới `notification-log` (DEV CHỐT 6, 8) · VIBE · FE
- [ ] Tài khoản RunAs của job (`Pms:NotificationScheduler:RunAsUserId/RunAsRoleCode`) nên là tài khoản KHÔNG đăng nhập được (chỉ giữ vai trò ở đơn vị các khách sạn) · VẬN HÀNH · BE
- [x] UI/UX đợt 5 (2026-12-09): hộp «Gửi lại tới địa chỉ khác» — bỏ « *» gõ tay, nút không khoá theo lỗi ô — decisions #25.
- [ ] Đợt 5: ba trang (Nhật ký gửi · Tác vụ theo lịch · Cảnh báo vận hành) và hộp «Gửi lại tới địa chỉ khác» CHƯA mở thật bằng tài khoản dev — gọi vào trả 403 ⇒ về trang chủ (không đụng quyền theo lệnh dev). Phần sửa mới kiểm bằng bài test + `ngc`; kiểm tay khi có tài khoản đủ quyền Index / Resend.
- [ ] (2026-12-24, review UX S1a) DTO chi tiết chỉ có mã mẫu / hoá đơn / phòng-đơn — cần BE trả tên mẫu, số hoá đơn, mã phòng để thay mã trong «Chi tiết kỹ thuật» bằng tên · BE+FE
