# Backlog — NotificationLog

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

`[→]` = việc theo dõi ở nơi khác: sổ của module chủ, hoặc nhóm đề nghị lõi ở [de-nghi-loi.md](../../../_plan/de-nghi-loi.md).

- [→] K75 thư trả lại: ⚠️ STUB — lõi chưa có điểm báo ngược (webhook nhà cung cấp → PMS); khi có: tìm dòng Sent theo (ProviderCode, ProviderMessageId), ghi Bounced `#BOUNCE`… ⟶ chờ lõi: nhóm 13 ở `_contracts/_plan/de-nghi-loi.md`.
- [→] Job nền cần «ngữ cảnh khách sạn hệ thống» ở H1 (thay tài khoản dịch vụ dựng HttpContext) · LÕI/H1 · BE ⟶ chờ lõi: nhóm 2 ở `_contracts/_plan/de-nghi-loi.md`.
- [→] Gửi dòng đệm lô quá 24 giờ + nhóm EV-20 ngoài lô trong lượt chạy (R-14-05-4) — thuộc F-14-02 #43 đợt 2 · VIBE · BE ⟶ theo dõi ở sổ NotificationRule, mục đợt 2 (gộp lô là việc của quy tắc gửi, module NotificationRule làm chủ).
- [ ] EV-32 cảnh báo đơn kênh hết phòng (MOD-16, GĐ 2) · VIBE · BE
- [ ] Đồng bộ `_architecture/sql-table/NotificationLog.sql` + `enums.md` với hai mã lý do mới (DEV CHỐT 2) · SPEC · kiến trúc
- [→] Hộp sự kiện lõi (A-55): thay `NotificationEventScope` đồng bộ bằng inbox — giao lại khi lỗi (R-14-04-29) · LÕI · BE ⟶ chờ lõi: nhóm 1 ở `_contracts/_plan/de-nghi-loi.md`.
- [x] FE lượt 2: M1–M8 + ba route con dưới `notification-log` (DEV CHỐT 6, 8) · VIBE · FE ⟶ ĐÓNG 2026-12-27 (A-238): màn đã dựng: `notification-log`, `alerts`, `schedule`, `detail`, `resend-other`.
- [ ] Tài khoản RunAs của job (`Pms:NotificationScheduler:RunAsUserId/RunAsRoleCode`) nên là tài khoản KHÔNG đăng nhập được (chỉ giữ vai trò ở đơn vị các khách sạn) · VẬN HÀNH · BE
- [x] UI/UX đợt 5 (2026-12-09): hộp «Gửi lại tới địa chỉ khác» — bỏ « *» gõ tay, nút không khoá theo lỗi ô — decisions #25.
- [ ] Ba trang (Nhật ký gửi · Tác vụ theo lịch · Cảnh báo vận hành) đã mở thật 25/12/2026 (`.local/review-20261225/snap/i-danh-muc-thong-bao/tb-*.jpg`). Còn hộp «Gửi lại tới địa chỉ khác» chưa ai bấm thử · FE
- [ ] (2026-12-24, review UX S1a) DTO chi tiết chỉ có mã mẫu / hoá đơn / phòng-đơn — cần BE trả tên mẫu, số hoá đơn, mã phòng để thay mã trong «Chi tiết kỹ thuật» bằng tên · BE+FE
