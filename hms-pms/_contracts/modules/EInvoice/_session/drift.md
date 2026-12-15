# Drift — EInvoice

Sổ lệch **code ↔ spec** (và FE / tài liệu / test chưa đồng bộ). **Mục tiêu: RỖNG khi phát hành.** Mục OPEN PHẢI có **Hạn** (`YYYY-MM-DD`; `--hotfix` mặc định +3 ngày). Quá hạn: cảnh báo; `module-session-check --release` ⇒ FAIL.

**Thiếu** ∈ `api` · `screens` · `model` · `flow` · `usage` (USAGE.md) · `fe` · `test` · `sql` (script — coder chạy).

| # | Ngày | Mô tả (đã làm gì ở code) | Thiếu | Hạn | Trạng thái |
|---|---|---|---|---|---|
| 1 | 2026-12-03 | Lọc danh sách hoá đơn (EInvoiceService.Read.cs PredicateAsync) tự ghép biểu thức, CHƯA dùng SearchBuilder.BuildPredicate (coreFirstHelpers): lọc theo nhóm View ⇒ tập trạng thái + mã đặt phòng tra qua bảng bill — đổi là viết lại lớn, rủi ro đổi hành vi (review vòng 1 mục 14) | arch | 2026-12-17 | OPEN |
| 2 | 2026-12-03 | Test hành vi CHƯA viết (D-32): CreateDraft tách nhóm vượt trần ⇒ không ghi gì; Validate cùng RequestId không xoá cờ hai lần; SignIssue thiếu Sign ⇒ 403; SignIssue thành công trả Issued; Issue đã thử + quá hạn giữ / số lần chưa ghi ⇒ RECONCILE_REQUIRED + dòng nhật ký tick; CancelSigned trong thời gian giữ ⇒ ISSUE_IN_PROGRESS; CancelIssued có quan hệ mở sinh chen ⇒ RELATION_OPEN_BLOCKS_CANCEL; SearchBills thiếu / quá 31 ngày ⇒ từ chối; xuất dòng chọn có DisplayNumber; lastError không lộ ResponsePayload; SIMULATOR + nhãn Thật ⇒ từ chối (#33) | test | 2026-12-17 | OPEN |
| 3 | 2026-12-15 | Lớp features/ mới đồng bộ R-09-01-32, R-09-01-38, UI-09-01-1 (soát 2026-12-15); CÒN THIẾU quy tắc riêng cho gom tiền phòng (#37, #42), kiểu người mua theo NĐ 254/2026 (#38, #44) ở F-09-01 và nguồn tra cứu mã số thuế (#41, #45, #47–#49: cổng, tên miền công khai, khoá theo lời gọi, giới hạn gọi, trần 20 giây) ở F-09-04; flow.md và api.yaml đã có | arch | 2026-12-29 | OPEN |
