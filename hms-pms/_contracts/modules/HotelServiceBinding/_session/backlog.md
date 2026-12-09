# Backlog — HotelServiceBinding

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

- [x] **FE «Gán dịch vụ cấu hình»** — gen-module — FE: đã có (2026-11-22); đổi khách sạn + mốc dịch vụ 2026-12-03 (decisions #5, #8).
- [ ] **Q-75 — tập khách sạn được phép nhiều hơn một** — SPEC / LÕI — BE: `SearchHotels` hiện trả MỘT khách sạn; khi nới (A-88) chỉ đổi `ResolveHotelAsync` + `SearchHotels`.
- [x] **Gỡ RoleAction `HotelServiceBinding/Detail` ở CSDL SSO đã chạy sso-072 bản cũ** — SQL (coder chạy) — script: khối Rollback cuối `2026-11-22_sso-072_service.sql` (decisions #7). — XONG: đã gỡ trên HMS.SSO dev 2026-12-03 (A-142(10)).
