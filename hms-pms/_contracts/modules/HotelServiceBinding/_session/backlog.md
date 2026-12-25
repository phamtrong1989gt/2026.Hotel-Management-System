# Backlog — HotelServiceBinding

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

- [x] **FE «Gán dịch vụ cấu hình»** — gen-module — FE: đã có (2026-11-22); đổi khách sạn + mốc dịch vụ 2026-12-03 (decisions #5, #8).
- [ ] **Q-75 — tập khách sạn được phép nhiều hơn một** — SPEC / LÕI — BE: `SearchHotels` hiện trả MỘT khách sạn; khi nới (A-88) chỉ đổi `ResolveHotelAsync` + `SearchHotels`.
- [x] **Gỡ RoleAction `HotelServiceBinding/Detail` ở CSDL SSO đã chạy sso-072 bản cũ** — SQL (coder chạy) — script: khối Rollback cuối `2026-11-22_sso-072_service.sql` (decisions #7). — XONG: đã gỡ trên HMS.SSO dev 2026-12-03 (A-142(10)).
- [ ] **API `SearchHotels` + `hotelId` tuỳ chọn không còn FE nào dùng** (decisions #13) — VIBE — BE / spec: gỡ là đổi hợp đồng API, chỉ làm khi dev yêu cầu.
- [ ] **Mã kỹ thuật còn lộ từ máy chủ** — FIX — BE: nhật ký «Lịch sử» ghi «Gán dịch vụ ROOM_DAY…» và câu lỗi IsNET nêu CANCEL_FEE / COMPENSATION; đổi sang tên đọc được khi dev yêu cầu.
- [ ] **Câu xác nhận Bỏ gán còn hiện «Mã – Tên» dịch vụ**, bảng chọn chỉ hiện tên (review đóng đợt 2026-12-14) — VIBE — FE: đổi khi dev yêu cầu.
- [ ] **Chưa kiểm trên môi trường thật** (từ A-145): hộp khoá khi đổi khách sạn · ghi đồng thời trên SQL Server thật — KIỂM — FE / BE.
