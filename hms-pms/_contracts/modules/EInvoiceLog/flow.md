# Flow — EInvoiceLog (MOD-09 · F-09-06)

> Chức năng CHỈ ĐỌC (R-09-06-2). Quy tắc chi tiết: `_architecture/features/F-09-06-*.md` (R-09-06-*) — tệp này chỉ trích mã, không chép lại.

## 1. Màn tra cứu (M1 · M2 · M3 · M4 · M5 · M7)
1. Mở trang `e-invoice-log` ⇒ `GetContext` (ngày D, RetentionYears, số quá hạn lưu) + `Count` (chip theo khách sạn — R-09-06-41) + `SearchPaged` (Tất cả, CreatedDate giảm, 20 dòng).
2. Lọc / sắp / trang ⇒ `SearchPaged` ở máy chủ, đổi lọc về trang 1 (R-09-06-6). Hộp M7 đặt `NightCheckFilter` + `NightCheckDate` + `SignedFrom` / `SignedTo` (R-09-06-10, 11).
3. Xem chi tiết ⇒ `GetById` (R-09-06-13…20). Menu ⋮ ⇒ tab M3 lọc theo hoá đơn.
4. Tab M3 ⇒ `LogSearchPaged` (R-09-06-21). «Xem nội dung» (quyền `ViewPayload`, dòng có payload) ⇒ `ViewPayload`: ghi `adm.Log` (mã dòng log, mã hoá đơn) → trả nội dung đã cắt 20000 ký tự, `Cache-Control: no-store` (R-09-06-23…26).
5. Tab M5 ⇒ `SearchLocks` theo mã đặt phòng HOẶC mã giao dịch (R-09-06-28, 29).

## 2. GATE-07 / GATE-09 phía hoá đơn (Folio hỏi — R-09-06-44, 45)
```
FolioService (TX-05 / TX-07: TimeSystem S → Reservation → ReservationRoom S → Shift → Transaction X)
  Cancel / Replace (giao dịch cũ)  → IFolioInvoiceLockGate.CheckTransactionsAsync(Cancel, [giao dịch + bill])      ⇒ GIAO_DICH_TRONG_HOA_DON (Chặn)
  Move (chuyển trang / Folio)      → IFolioInvoiceLockGate.CheckTransactionsAsync(MovePage|MoveFolio, [..], đích)  ⇒ BILL_TRONG_HOA_DON (Chặn, nguồn hoặc đích)
  Ghi giao dịch tiền (mọi loại)    → IFolioInvoiceLockGate.CheckPostAsync(bill đích) sau CheckTarget, TRƯỚC lần ghi đầu ⇒ BILL_TRONG_HOA_DON (Chặn)
EInvoiceFolioLockGateCheck: đọc EInvoiceReservation (IsLocked) + EInvoice (Status ∉ {Draft, Cancelled, Replaced}) DƯỚI khoá Reservation mà Folio đang giữ —
Ký hoá đơn (TX-15) khoá X cùng hàng Reservation nên hai bên không chen nhau. Bản mặc định NoFolioInvoiceLockGate (không vướng) đăng ký TryAdd; MOD-09 AddScoped đè.
```

## 3. Đóng ngày — KHÔNG có kiểm hoá đơn (dev 2026-12-13: hoá đơn điện tử không liên quan đến đóng ngày; bỏ NA-30)
```
Bộ lọc «Hoá đơn cần xem lại» của M1 vẫn còn, chỉ để tra cứu — EInvoiceNightCheckQuery:
  (1) Signed / Issued / Adjusted, SignedAt trong khoảng đã chọn, TotalAmount ≠ Σ Transaction.Total nguồn (dòng + bảng kê) — tổng tại CSDL
  (2) Signed, Now − SignedAt > 24 giờ (mọi ngày)
  (3) Draft có bill của đơn hoàn tất (DC-16) ngày D
```

## 4. VW-12 (R-09-06-55)
`IEInvoiceReportView.GetPageAsync(query)` — lọc khoảng LegalInvoiceDate, Status (nhiều), ≤ 100 mã đơn (quá ⇒ LIST_TOO_LONG); phân trang (DC-14); trả hoá đơn + bill + tổng theo TaxRateType. KHÔNG cột Buyer*, AmountInWords, payload, ProviderEnvironment. Bên đọc MOD-15: chưa nối.

## 5. Edge cases
Xem PRD.md §9 (9.1 bộ lọc «Hoá đơn cần xem lại» · 9.2 xem payload dòng không có nội dung · 9.3 giao dịch đã huỷ / mã khách sạn khác).
