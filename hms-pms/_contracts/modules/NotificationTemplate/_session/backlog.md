# Backlog — NotificationTemplate

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

- [x] Khách sạn mới tự nạp 17 mẫu (EV-18) — ĐÃ CÓ theo A-107 (HotelDefaultsHotelCreatedHandler, đồng bộ trong giao dịch tạo khách sạn); cập nhật 2026-12-01 (A-140).
- [ ] UI/UX M2: ô chọn Loại có đầu nhóm, khung xem trước cạnh ô nội dung (UI-14-01-5 phương án khác) — SPEC · FE · HOÃN (A-101).
- [ ] LÕI (đề xuất, không tự vá): ô chọn kho cục bộ có đầu nhóm; ô lưới hai dòng (tên + mã nhỏ bên dưới).
- [ ] #43 khi ghi quy tắc (tạo / bật / đổi mẫu): kiểm mẫu đang hoạt động TRONG giao dịch ghi — chiều ngược của phép kiểm R-14-01-13 / -37 — VIBE · BE (module #43).
- [ ] LÕI (đề xuất): ô lọc bool nhận nhãn riêng («Hoạt động / Ngừng hoạt động»); lô per-row có điểm kiểm trong giao dịch cho CẢ LÔ; sửa review.md:210 (ReadCommitted, «không cấu hình gì thêm») cho khớp review.md:75 (Serializable / ValidateInTransaction).
- [ ] Ghi nợ A-140: NotificationTemplateRenderer chưa thoát HTML giá trị biến khi dựng thư Email và chưa kiểm độ dài SMS SAU khi dựng — làm cùng #45 (gửi thông báo) · VIBE · BE (#45).
- [ ] [framework] (A-140 review — điều phối chuyển lõi, KHÔNG tự vá): lô Atomic có ValidateInTransaction ném lỗi (deadlock 1205) ⇒ BatchActionExecutor ghi lỗi gốc Id 0 (mang câu MapFailure) + ATOMIC_ROLLBACK cho từng dòng; hộp kết quả lô hiện một dòng «Id 0» không gắn bản ghi nào. Đề xuất: lỗi gốc hiện ở phần tóm tắt, không thành dòng · LÕI · BE+FE.
- [x] 2026-12-13 (lượt ShiftCashMovement): tiêu đề nhóm trong hộp / khối in: `mat-icon` đưa vào TRONG `h3.g-cluster` để cùng dòng với tên (test `form-dialog-ul-sweep` canh), commit ec600b5. Chỉ dòng tiêu đề đã vào git, phần còn lại của lượt sửa trước ở tệp đó vẫn chưa commit. · FIX · FE
