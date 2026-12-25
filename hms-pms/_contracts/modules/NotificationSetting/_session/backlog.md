# Backlog — NotificationSetting

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

- [ ] Module dùng tham số (F-14-02 gộp / chờ lô / đơn kênh bán; F-14-04 thử lại + che địa chỉ; F-14-05 chu kỳ quét) đọc qua `INotificationHotelSettingRepository` + `NotificationSettingDefaults` · VIBE · BE.
- [ ] #43 NotificationRule: cảnh báo ngược chiều R-14-02-9 dùng lại `NotificationSettingRules.IsScanTooSlow` + `NotificationSettingDefaults` · VIBE · BE.
- [ ] Nếu dev muốn chặn bản cũ khi hai người sửa cùng một ô (decisions #12): thêm `ExpectedUpdatedDate` như #25 · VIBE · BE + FE + spec.
- [ ] `integerOrNull` (FE `shift-definition.util`) đang được trang này dùng lại: cân nhắc dời về `features/shared/` · VIBE · FE.
- [ ] Đề xuất lõi (chờ điều phối xác minh): `ct-numberbox` hiện câu `validate.required` chung trước lỗi mang câu nên ô muốn câu bắt buộc theo tên ô phải bỏ dấu *; SLS không có nhóm con trong một block `form` một command · LÕI · FE / spec.
- [x] UI/UX đợt 5 (2026-12-09): ba nhóm thay bốn; nút Lưu không khoá theo lỗi ô — decisions #19.
