# Backlog — PartnerReceipt

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

- [x] R-08-11-39 đã nối vào `FolioService.Cancel` (F-08-04) — vòng sửa #32, 2026-12-01 (`RECEIVABLE_ALLOCATED` + BlockedIds; test qua FolioService thật). Replace (`FolioService.Replace.cs:74`) và AdjustPartial (`FolioService.Adjust.cs:239`, chỉ Revenue) đã chặn Receivable — đã kiểm · FIX · BE
- [ ] F-08-08 «Điều chỉnh sau đóng sổ / đảo dấu» (chưa sinh) PHẢI gọi `IPartnerReceiptAllocationCheck.GetAllocatedAsync` dưới khoá giao dịch gốc khi sinh (R-08-11-39) · VIBE · BE
- [ ] Huỷ Receivable CHƯA phân bổ khi đối tác còn dư chưa phân bổ ⇒ công nợ âm: TẠM CHẤP NHẬN (M1 / NA-23 hiện số âm) — chờ dev xác nhận luật (điều phối 2026-12-01) · SPEC · BE
- [ ] M1 / VW-20 tính công nợ trong bộ nhớ trên mọi Receivable của khách sạn (decisions #19) — vượt ~50 000 dòng thì chuyển tổng hợp xuống CSDL · PERF · BE
- [ ] Đóng ngày NA-23 `CONG_NO_DOI_TAC_LECH` / NA-21 phiếu thu (R-08-11-48) thuộc F-08-09 / #24 — chưa có ở module này · VIBE · BE
- [ ] Khoá TX-19 (HOLDLOCK TimeSystem → XLOCK Partner → XLOCK Transaction) chưa thử trên SQL Server thật — test dùng khoá giả ghi thứ tự · FIX · BE
- [x] 2026-12-13 (lượt ShiftCashMovement): tiêu đề nhóm trong hộp / khối in: `mat-icon` đưa vào TRONG `h3.g-cluster` để cùng dòng với tên (test `form-dialog-ul-sweep` canh), commit ec600b5. Chỉ dòng tiêu đề đã vào git, phần còn lại của lượt sửa trước ở tệp đó vẫn chưa commit. · FIX · FE
