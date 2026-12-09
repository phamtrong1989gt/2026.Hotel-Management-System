# Drift — EInvoiceLog

Sổ lệch **code ↔ spec** (và FE / tài liệu / test chưa đồng bộ). **Mục tiêu: RỖNG khi phát hành.** Mục OPEN PHẢI có **Hạn** (`YYYY-MM-DD`; `--hotfix` mặc định +3 ngày). Quá hạn: cảnh báo; `module-session-check --release` ⇒ FAIL.

**Thiếu** ∈ `api` · `screens` · `model` · `flow` · `usage` (USAGE.md) · `fe` · `test` · `sql` (script — coder chạy).

| # | Ngày | Mô tả (đã làm gì ở code) | Thiếu | Hạn | Trạng thái |
|---|---|---|---|---|---|
| 1 | 2026-12-03 | Test HÀNH VI còn nợ (D-32 giữ — chỉ có gate nối dây): mỗi lệnh Folio Post / Payment / Cancel / Move / Replace / AdjustAfter khi bill trong hoá đơn còn hiệu lực ⇒ từ chối + 0 Transaction mới; ma trận trạng thái của EInvoiceFolioLockGateCheck (Draft · Signed · Issued · Adjusted · Cancelled · Replaced × IsLocked); NA-30 luôn đúng MỘT dòng kết quả (Đạt / Cảnh báo, Scan chỉ phần a); ViewPayload ghi MỘT dòng adm.Log không chứa nội dung payload + phản hồi no-store; Chuyển dòng XF-22 vào bill đã ký ⇒ vướng; Huỷ dòng XF-22 của bill đã ký ⇒ vướng; `ToQueryString` của `GetSourceMismatchesAsync` (so tổng tại CSDL). | test | 2026-12-31 | OPEN |
