# Backlog — Room

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

- [ ] [LÕI/SPEC] MOD-06 (#28) đăng ký `IRoomChangeGate` thật (phòng đang Checkin ⇒ Chặn; phòng-đơn Booked ⇒ Cảnh báo gộp theo đơn) — loại bản mặc định `AllowAllRoomChangeGate`.
- [ ] [SPEC] #12 RoomBlock: khoá phòng hàng loạt (R-02-05-40, `M02-F05-BULK_BLOCK`) + nút «Khoá phòng» ở thanh hàng loạt của màn Phòng.
- [ ] [BE] Đọc `Hotel.BatchChunkSize` (CF-11) / `MaxRoomsPerReservation` (CF-10) thay hằng 50 khi cần chia lô theo cấu hình (hiện chỉ là nhịp kiểm huỷ).
- [x] [FE] Màn `room` (M1 · M2 + hai khối con · M3 · hộp hàng loạt · Nhập / Xuất Excel) — sinh 2026-11-22; UI/UX M2 / M3 HOÃN (`ui-debt.md`).
- [ ] [FE/UX] Hoãn: bố cục hộp Sửa (lưới con trong form), hộp Tạo theo dải nhiều bước, «Chọn tất cả N phòng khớp bộ lọc» (UI-02-05-6) — cần BE nhận bộ lọc.
- [ ] [LÕI] Hàng loạt «nhập MỘT giá trị» (loại phòng mới / ghi chú): khung chưa băm giá trị vào khoá idempotency — dùng cách ghép khoá trong module (lessons #12; `_pending` batch-preset đã có).
- [ ] [BE] Khi MOD-06 (#28) đăng ký `IRoomChangeGate` thật: quyết định (decisions #27) có gọi lại cổng TRONG giao dịch từng phòng ở hàng loạt (R-02-05-37) hay giữ MỘT lần ở `Validate`.
