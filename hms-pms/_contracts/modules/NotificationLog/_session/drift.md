# Drift — NotificationLog

Sổ lệch **code ↔ spec** (và FE / tài liệu / test chưa đồng bộ). **Mục tiêu: RỖNG khi phát hành.** Mục OPEN PHẢI có **Hạn** (`YYYY-MM-DD`; `--hotfix` mặc định +3 ngày). Quá hạn: cảnh báo; `module-session-check --release` ⇒ FAIL.

**Thiếu** ∈ `api` · `screens` · `model` · `flow` · `usage` (USAGE.md) · `fe` · `test` · `sql` (script — coder chạy).

| # | Ngày | Mô tả (đã làm gì ở code) | Thiếu | Hạn | Trạng thái |
|---|---|---|---|---|---|
| 1 | 2026-12-03 | Mã lý do mới KHONG_RO_KET_QUA / CHUA_CAU_HINH_TUYEN và quy đổi SubmissionUnknown ⇒ Failed (không tự thử lại), route_not_configured ⇒ Skipped CHUA_CAU_HINH_TUYEN theo DEV CHỐT 2 — F-14-04 R-14-04-22, R-14-04-28, R-14-04-58 vẫn ghi KHONG_CO_NHA_CUNG_CAP / «SubmissionUnknown ⇒ Sent» | flow | 2026-12-06 | OPEN |
| 2 | 2026-12-03 | M2 / Gửi lại trả 403 (H1, A-84 mục 3) cho dòng khách sạn khác; R-14-04-1 ghi «Dữ liệu không tồn tại» | flow | 2026-12-06 | OPEN |
