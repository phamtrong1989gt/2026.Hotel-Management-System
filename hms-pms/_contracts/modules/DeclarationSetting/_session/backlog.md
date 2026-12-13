# Backlog — DeclarationSetting

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

- [ ] Gộp trang vào hàng tab chung của «Khai báo lưu trú» khi sinh F-07-01…04 (DEV CHỐT 3; UI-07-01-1) · VIBE · FE.
- [ ] Module đọc cấu hình (F-07-01 / 02 / 04 / 06) dùng `IStayDeclarationSettingRepository` + `DeclarationSettingDefaults`; thêm bộ chuyển đổi mới ở `DeclarationSettingFormats` (OQ-M07-001) · VIBE · BE.
- [ ] `shift-definition.util` (FE) đang được trang này dùng lại (`integerOrNull`, `normalizeTime`, `newRequestId`…): cân nhắc dời về `features/shared/` · VIBE · FE.
- [ ] Đề xuất lõi (chờ điều phối xác minh): SLS không có nhóm con trong một block `form` một command; chưa có `control: time`; ô số đếm chưa có trạng thái «đang tải» không cần CSS · LÕI · spec / FE.
- [ ] Ghi nợ A-140 (thuộc #37 Declaration): khai báo đang ghi cứng DefaultFormatCode, chưa đọc StayDeclarationSetting.FormatCode — sửa khi có bộ chuyển đổi thứ hai · VIBE · BE (#37).
- [ ] A-140 review (lessons #13): FormatCode của lệnh lưu cấu hình khai báo là string? KHÔNG [Required] ⇒ client bỏ trường có thể lặng lẽ đổi về mặc định; FE luôn gửi đủ. Khi có bộ chuyển đổi thứ hai (cùng nợ #37): thêm [Required] + kiểm thuộc DeclarationSettingFormats · VIBE · BE.
- [x] UI/UX đợt 5 (2026-12-09): pill «Đang dùng mặc định» vào đầu thẻ; nút Lưu không khoá theo lỗi ô — decisions #15.
