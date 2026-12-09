# Backlog — Room

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

- [ ] [LÕI/SPEC] MOD-06 (#28) đăng ký `IRoomChangeGate` thật (phòng đang Checkin ⇒ Chặn; phòng-đơn Booked ⇒ Cảnh báo gộp theo đơn) — loại bản mặc định `AllowAllRoomChangeGate`.
- [ ] [BE] (review Room 2026-12-02, MOD-06 #28) Cổng GATE-08 (`IRoomChangeGate`) chạy BÊN TRONG giao dịch Serializable của Sửa phòng (`RoomService.cs:~317`, `CheckEditGateAsync`) và trong `Validate` của lô (`RoomService.Batch.cs:63-64 / 162-163`, `GateFailuresAsync`) — bên cài cổng thật chỉ được ĐỌC, đọc ngắn, không gọi dịch vụ ngoài; nếu cần đọc nặng thì đưa ra ngoài giao dịch.
- [x] [SPEC] #12 RoomBlock: khoá phòng hàng loạt (R-02-05-40, `M02-F05-BULK_BLOCK`) + nút «Khoá phòng» ở thanh hàng loạt VÀ menu dòng của màn Phòng — xong ở #12 (FE đã có; quyền RoomBlock/Index · BatchCreate); cập nhật decisions #3 ngày 2026-12-02.
- [ ] [BE] Đọc `Hotel.BatchChunkSize` (CF-11) / `MaxRoomsPerReservation` (CF-10) thay hằng 50 khi cần chia lô theo cấu hình (hiện chỉ là nhịp kiểm huỷ).
- [x] [FE] Màn `room` (M1 · M2 + hai khối con · M3 · hộp hàng loạt · Nhập / Xuất Excel) — sinh 2026-11-22; UI/UX M2 / M3 HOÃN (`ui-debt.md`).
- [ ] [FE/UX] Hoãn: bố cục hộp Sửa (lưới con trong form), hộp Tạo theo dải nhiều bước, «Chọn tất cả N phòng khớp bộ lọc» (UI-02-05-6) — cần BE nhận bộ lọc.
- [ ] [LÕI] Hàng loạt «nhập MỘT giá trị» (loại phòng mới / ghi chú): khung chưa băm giá trị vào khoá idempotency — dùng cách ghép khoá trong module (lessons #12; `_pending` batch-preset đã có).
- [ ] [BE] Khi MOD-06 (#28) đăng ký `IRoomChangeGate` thật: quyết định (decisions #27) có gọi lại cổng TRONG giao dịch từng phòng ở hàng loạt (R-02-05-37) hay giữ MỘT lần ở `Validate`.
- [ ] [BE] (review Room 2026-12-02) Lô Đổi loại: CHƯA bắt `Serializable` cho CẢ lô (dev chốt) — chỉ từng phòng; xem lại khi MOD-06 (#28) đăng ký cổng thật (decisions #27/#28).
- [ ] [TEST] Nhánh Edit «hàng mất ⇒ NotFound» sau `DbUpdateConcurrencyException` chưa có test (SQLite hoàn lại bản xoá chen cùng giao dịch) — cần giàn thử có hook NGOÀI giao dịch.
- [ ] **[FE] Room Sửa — `detailWithOptions` chờ chi tiết VÀ cả 3 danh sách (Khu vực / Tầng / Loại phòng): MỘT request treo không bao giờ về giữ thân hộp ẩn vô thời hạn (chỉ còn Đóng); không có «Thử lại» khi chi tiết lỗi (Customer có `retryLoad`, Hotel có `reload(true)`)** (rà 3 hộp Sửa 2026-12-06, warn; lỗi danh sách đã bị nuốt `catchError → []` nên không kẹt khi lỗi). Mặc định chấp nhận; nếu cần: timeout cho nguồn danh sách hoặc «Thử lại» như Hotel
- [ ] **[FE] Lưới danh sách Phòng — «nút đè nhau» Trạng thái ↔ refresh ở tiêu đề lưới** (ui-snap 2026-12-06) — NGOÀI phạm vi đợt sửa hộp Sửa
- [ ] **[TEST] Room — đường lỗi nạp thật, nút Xoá + hộp xác nhận «Vẫn lưu» / RoomDeleteConfirm chưa bấm thật** sau đợt sửa 3 hộp (2026-12-06)
