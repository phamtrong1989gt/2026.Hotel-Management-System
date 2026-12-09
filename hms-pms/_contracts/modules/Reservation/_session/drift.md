# Drift — Reservation

Sổ lệch **code ↔ spec** (và FE / tài liệu / test chưa đồng bộ). **Mục tiêu: RỖNG khi phát hành.** Mục OPEN PHẢI có **Hạn** (`YYYY-MM-DD`; `--hotfix` mặc định +3 ngày). Quá hạn: cảnh báo; `module-session-check --release` ⇒ FAIL.

**Thiếu** ∈ `api` · `screens` · `model` · `flow` · `usage` (USAGE.md) · `fe` · `test` · `sql` (script — coder chạy).

| # | Ngày | Mô tả (đã làm gì ở code) | Thiếu | Hạn | Trạng thái |
|---|---|---|---|---|---|
| 1 | 2026-12-01 | R-06-10-8 / R-06-14-8 (khoá giữa Reservation và Folio): Folio ghi giao dịch KHÔNG khoá hàng ReservationRoom ⇒ K10 UndoCheckIn (kiểm EffectiveCount dưới khoá Reservation / ReservationRoom) và K07 CheckOut đợt 2 (GATE-03) cùng hở: một giao dịch Folio có thể chen giữa lúc kiểm và commit. Đề xuất (a) Folio lấy khoá CHIA SẺ hàng ReservationRoom (UseReservationRoomId) trước INSERT Transaction — làm ở lượt Folio sau; phương án khác (b) applock chung theo phòng-đơn (decisions #45). Reservation KHÔNG sửa Folio lượt này. | arch,test | 2026-12-15 | DONE |
