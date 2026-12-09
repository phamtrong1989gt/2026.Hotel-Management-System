# Drift — Floor

Sổ lệch **code ↔ spec** (và FE / tài liệu / test chưa đồng bộ). **Mục tiêu: RỖNG khi phát hành.** Mục OPEN PHẢI có **Hạn** (`YYYY-MM-DD`; `--hotfix` mặc định +3 ngày). Quá hạn: cảnh báo; `module-session-check --release` ⇒ FAIL.

**Thiếu** ∈ `api` · `screens` · `model` · `flow` · `usage` (USAGE.md) · `fe` · `test` · `sql` (script — coder chạy).

| # | Ngày | Mô tả (đã làm gì ở code) | Thiếu | Hạn | Trạng thái |
|---|---|---|---|---|---|
| 1 | 2026-11-22 | Tệp kiến trúc F-02-03 (UI-02-03-2 lọc Khu vực chọn nhiều; UI-02-03-6 nút «Ngừng sử dụng các phòng của tầng»; UI-02-03-7 tab) và PRD (NormalizePageSize ↔ mã ListStandard.ClampPageSize; Khu vực bất biến khi sửa lệch prompt chuẩn bị) chưa đồng bộ với bản đã sinh — xem decisions.md #1 #4 #14 — GIA HẠN 2026-12-01 (A-140 C8): đồng bộ tệp kiến trúc F-02-03 (UI-02-03-2 / 6 / 7) KHÔNG đơn giản, để lượt `/spec-update`; «Khu vực bất biến» đã chốt (decisions #1), PRD 9.19 đã sửa theo Serializable | arch | 2026-12-08 | OPEN |
