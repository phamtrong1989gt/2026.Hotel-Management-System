# Drift — Folio

Sổ lệch **code ↔ spec** (và FE / tài liệu / test chưa đồng bộ). **Mục tiêu: RỖNG khi phát hành.** Mục OPEN PHẢI có **Hạn** (`YYYY-MM-DD`; `--hotfix` mặc định +3 ngày). Quá hạn: cảnh báo; `module-session-check --release` ⇒ FAIL.

**Thiếu** ∈ `api` · `screens` · `model` · `flow` · `usage` (USAGE.md) · `fe` · `test` · `sql` (script — coder chạy).

| # | Ngày | Mô tả (đã làm gì ở code) | Thiếu | Hạn | Trạng thái |
|---|---|---|---|---|---|
| 1 | 2026-12-01 | M17 ROOM_HOUR / EAL_OUT chưa bao giờ ghi được từ giao diện: FE luôn gửi CheckoutTime trống; lối vào có giờ ra (R-08-06-9a, từ hộp Check-out của MOD-06) chưa có — chờ #28 mở M17 kèm giờ rời thực (review đợt 3 · major 3) | fe | 2026-12-04 | DONE |
