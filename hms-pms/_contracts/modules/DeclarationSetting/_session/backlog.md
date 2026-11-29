# Backlog — DeclarationSetting

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

- [ ] Gộp trang vào hàng tab chung của «Khai báo lưu trú» khi sinh F-07-01…04 (DEV CHỐT 3; UI-07-01-1) · VIBE · FE.
- [ ] Module đọc cấu hình (F-07-01 / 02 / 04 / 06) dùng `IStayDeclarationSettingRepository` + `DeclarationSettingDefaults`; thêm bộ chuyển đổi mới ở `DeclarationSettingFormats` (OQ-M07-001) · VIBE · BE.
- [ ] `shift-definition.util` (FE) đang được trang này dùng lại (`integerOrNull`, `normalizeTime`, `newRequestId`…): cân nhắc dời về `features/shared/` · VIBE · FE.
- [ ] Đề xuất lõi (chờ điều phối xác minh): SLS không có nhóm con trong một block `form` một command; chưa có `control: time`; ô số đếm chưa có trạng thái «đang tải» không cần CSS · LÕI · spec / FE.
