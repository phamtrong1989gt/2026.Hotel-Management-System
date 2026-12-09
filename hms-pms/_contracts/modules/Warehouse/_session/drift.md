# Drift — Warehouse

Sổ lệch **code ↔ spec** (và FE / tài liệu / test chưa đồng bộ). **Mục tiêu: RỖNG khi phát hành.** Mục OPEN PHẢI có **Hạn** (`YYYY-MM-DD`; `--hotfix` mặc định +3 ngày). Quá hạn: cảnh báo; `module-session-check --release` ⇒ FAIL.

**Thiếu** ∈ `api` · `screens` · `model` · `flow` · `usage` (USAGE.md) · `fe` · `test` · `sql` (script — coder chạy).

| # | Ngày | Mô tả (đã làm gì ở code) | Thiếu | Hạn | Trạng thái |
|---|---|---|---|---|---|
| 1 | 2026-11-22 | Tệp kiến trúc F-02-16 (UI-02-16-1 hộp nhúng tab 7; R-02-16-4 chữ báo trùng = câu của lõi) và PRD §9.17 (hộp M6 không hiện khi chỉ có Kho chính 0 tham chiếu) chưa đồng bộ với bản đã sinh — xem decisions.md #1 #26 #27 | arch | 2026-11-29 | DONE |
| 2 | 2026-12-01 | Phần còn lại của drift #1 (PRD §9.17 đã đồng bộ 2026-12-01, A-140): tệp kiến trúc F-02-16 (UI-02-16-1 hộp nhúng tab 7 → nay màn riêng route warehouse; R-02-16-4 chữ báo trùng = câu của lõi) chưa đồng bộ — tệp kiến trúc ngoài phạm vi module, việc của điều phối (decisions.md #1 #26) | arch | 2026-12-08 | OPEN |
