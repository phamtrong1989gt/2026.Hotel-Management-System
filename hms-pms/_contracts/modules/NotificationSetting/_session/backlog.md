# Backlog — NotificationSetting

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

`[→]` = việc theo dõi ở nơi khác: sổ của module chủ, hoặc nhóm đề nghị lõi ở [de-nghi-loi.md](../../../_plan/de-nghi-loi.md).

- [x] Module dùng tham số (F-14-02 gộp / chờ lô / đơn kênh bán; F-14-04 thử lại + che địa chỉ; F-14-05 chu kỳ quét) đọc qua `INotificationHotelSettingRepository` + `NotificationSettingDefaults` · VIBE · BE. ⟶ ĐÓNG 2026-12-27 (A-238): `NotificationSettingDefaults` được đọc ở `NotificationLogService`, `NotificationScheduleRunner`, `NotificationRuleService.Helpers`.
- [x] #43 NotificationRule: cảnh báo ngược chiều R-14-02-9 dùng lại `NotificationSettingRules.IsScanTooSlow` + `NotificationSettingDefaults` · VIBE · BE. ⟶ ĐÓNG 2026-12-27 (A-238): `NotificationRuleRules.cs:228` dùng lại `IsScanTooSlow`.
- [ ] Nếu dev muốn chặn bản cũ khi hai người sửa cùng một ô (decisions #12): thêm `ExpectedUpdatedDate` như #25 · VIBE · BE + FE + spec.
- [→] `integerOrNull` (FE `shift-definition.util`) đang được trang này dùng lại: cân nhắc dời về `features/shared/` · VIBE · FE. ⟶ theo dõi ở sổ DeclarationSetting, mục `shift-definition.util` (trùng).
- [→] Đề xuất lõi (chờ điều phối xác minh): `ct-numberbox` hiện câu `validate.required` chung trước lỗi mang câu nên ô muốn câu bắt buộc theo tên ô phải bỏ dấu *; SLS không có… ⟶ chờ lõi: nhóm 8 ở `_contracts/_plan/de-nghi-loi.md`.
- [x] UI/UX đợt 5 (2026-12-09): ba nhóm thay bốn; nút Lưu không khoá theo lỗi ô — decisions #19.
