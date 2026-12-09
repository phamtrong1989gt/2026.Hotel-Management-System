# Drift — BookingStatus

Sổ lệch **code ↔ spec** (và FE / tài liệu / test chưa đồng bộ). **Mục tiêu: RỖNG khi phát hành.** Mục OPEN PHẢI có **Hạn** (`YYYY-MM-DD`; `--hotfix` mặc định +3 ngày). Quá hạn: cảnh báo; `module-session-check --release` ⇒ FAIL.

**Thiếu** ∈ `api` · `screens` · `model` · `flow` · `usage` (USAGE.md) · `fe` · `test` · `sql` (script — coder chạy).

| # | Ngày | Mô tả (đã làm gì ở code) | Thiếu | Hạn | Trạng thái |
|---|---|---|---|---|---|
| 1 | 2026-12-01 | Nâng lõi 7.2.1 (bộ dò edit-command-bool-default, 2026-12-01): EditBookingStatusCommand.Status đổi từ bool = true sang [Required] bool? (thiếu trường ⇒ 400 'Trạng thái không được để trống'); BookingStatusService.Edit chặn lần hai khi null. Mặc định true (model.yaml default) nay CHỈ áp cho lệnh Thêm — api.yaml cần ghi Edit.Status bắt buộc. FE luôn gửi status nên không đổi. | api | 2026-12-08 | DONE |
