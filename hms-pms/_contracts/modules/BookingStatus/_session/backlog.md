# Backlog — BookingStatus

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

- [ ] BE: sinh script đăng ký quyền SSO `BookingStatus/Index · Detail · Edit · Delete · Export` (khuôn `sso-register-functions.sql`, `@AppCode = hms`) để r84 RA3 xanh — SPEC / BE
- [ ] Đề xuất cho LÕI (không tự vá): (a) preset batch `Activate` / `Deactivate` hỗ trợ cờ `Status` bool + bước xác nhận theo số tham chiếu (bulk-toggle có hộp M6) — LÕI; (b) bộ thực thi lô ghi nhật ký từng trường theo từng dòng (R-01-04-20) — LÕI; (c) `sqlCache` có `transform` sắp Name tiếng Việt — LÕI
