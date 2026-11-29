# Backlog — NotificationTemplate

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

- [ ] Khách sạn mới tự nạp 17 mẫu (EV-18) — VIBE · BE · HOÃN theo A-101 (R-14-01-24, -25), chờ outbox lõi A-55.
- [ ] UI/UX M2: ô chọn Loại có đầu nhóm, khung xem trước cạnh ô nội dung (UI-14-01-5 phương án khác) — SPEC · FE · HOÃN (A-101).
- [ ] LÕI (đề xuất, không tự vá): ô chọn kho cục bộ có đầu nhóm; ô lưới hai dòng (tên + mã nhỏ bên dưới).
- [ ] #43 khi ghi quy tắc (tạo / bật / đổi mẫu): kiểm mẫu đang hoạt động TRONG giao dịch ghi — chiều ngược của phép kiểm R-14-01-13 / -37 — VIBE · BE (module #43).
- [ ] LÕI (đề xuất): ô lọc bool nhận nhãn riêng («Hoạt động / Ngừng hoạt động»); lô per-row có điểm kiểm trong giao dịch cho CẢ LÔ; sửa review.md:210 (ReadCommitted, «không cấu hình gì thêm») cho khớp review.md:75 (Serializable / ValidateInTransaction).
