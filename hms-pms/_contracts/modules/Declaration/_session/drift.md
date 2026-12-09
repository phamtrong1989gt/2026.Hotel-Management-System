# Drift — Declaration

Sổ lệch **code ↔ spec** (và FE / tài liệu / test chưa đồng bộ). **Mục tiêu: RỖNG khi phát hành.** Mục OPEN PHẢI có **Hạn** (`YYYY-MM-DD`; `--hotfix` mặc định +3 ngày). Quá hạn: cảnh báo; `module-session-check --release` ⇒ FAIL.

**Thiếu** ∈ `api` · `screens` · `model` · `flow` · `usage` (USAGE.md) · `fe` · `test` · `sql` (script — coder chạy).

| # | Ngày | Mô tả (đã làm gì ở code) | Thiếu | Hạn | Trạng thái |
|---|---|---|---|---|---|
| 1 | 2026-12-01 | Tên file xuất thêm hậu tố _<mã lô> (KhaiBaoLuuTru_<HotelId>_<yyyyMMdd_HHmmss>_<lô>.xml) để nhiều lô cùng giây không trùng — R-07-02-14 chưa ghi hậu tố | api | 2026-12-04 | OPEN |
