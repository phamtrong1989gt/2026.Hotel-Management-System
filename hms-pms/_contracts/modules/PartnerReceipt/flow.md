# Flow — PartnerReceipt (F-08-11)

> Quy tắc chuẩn: `_architecture/features/F-08-11-thu-cong-no-doi-tac.md` (R-08-11-*), luồng `_architecture/16_NEW_BusinessFlow.md` K20, K21. Tệp này chỉ vẽ trình tự để BE / FE / test thống nhất.

## Vòng đời phiếu (không có cột trạng thái — R-08-11-2)

```
        K20 CreatePartnerReceipt                 K21 ReversePartnerReceipt
   — ─────────────────────────▶ PT.DaGhi ───────────────────────────────▶ PT.DaDao
                               (Kind 0)      ghi THÊM phiếu Kind 1         (Kind 0 có phiếu Kind 1 trỏ về)
                                             ReversesReceiptId = phiếu gốc
```

Phiếu đảo (Kind 1) không có trạng thái riêng, không đảo được; mỗi phiếu thu bị đảo tối đa một lần (`UX_PartnerReceipt_ReversesReceiptId`).

## Công thức tại D (R-08-11-10…14) — `PartnerDebtMath` (hàm thuần)

- Receivable hiệu lực: `Nature` 1, `PaymentKind` 3, `Page` ≠ 100, `DateSystem` ≤ D, của đơn có `PartnerId` = đối tác (qua `IFolioReceivableView`).
- Gốc = Receivable hiệu lực không phải dòng đối ứng (`ReferentType` 2 có `ReferentId`). Đã đảo dấu = |Σ `Total` dòng đối ứng trỏ về gốc|.
- Phiếu thu chưa bị đảo tại D = `Kind` 0, `DateSystem` ≤ D, không có phiếu đảo `DateSystem` ≤ D trỏ tới.
- Phần còn nợ (gốc) = |Total| − đã đảo dấu − Σ phân bổ của phiếu chưa bị đảo.
- Công nợ = −Σ `Total` (Receivable hiệu lực) − Σ `Amount` (Kind 0 ≤ D) + Σ `Amount` (Kind 1 ≤ D).
- Dư chưa phân bổ = Σ (`Amount` − Σ phân bổ) của phiếu chưa bị đảo. Tuổi nợ = D − `DateSystem` gốc (ngày): 0–30 · 31–60 · 61–90 · > 90.

## Trình tự lệnh ghi (TX-19 — R-08-11-29…34)

1. Chuẩn hoá + kiểm hình dạng `RequestId` (trống / > 64 ⇒ lỗi ô, không lưu).
2. Tra `CommandRequest` (đã OK ⇒ ERR-DUP với kết quả cũ; đã ERR-STATE ⇒ đúng câu cũ).
3. Kiểm đầu vào độc lập giao diện (TRƯỚC khoá): ExpectedDate (ERR-INPUT), số tiền, dòng phân bổ (bỏ dòng 0, cộng dồn trùng, ≤ 200, tổng ≤ số tiền), lý do.
4. Giao dịch `ReadCommitted`: khoá CHIA SẺ `TimeSystem` (CF-31 + 5 giây; quá ⇒ ERR-BUSY) → so ExpectedDate (ERR-DAY) → `RequireSameHotelAsync` (đối tác / phiếu) → kiểm dịch vụ, mã tham chiếu, trần đọc → khoá ĐỘC QUYỀN `Partner` → khoá ĐỘC QUYỀN Receivable theo `Id` tăng (chỉ K20) → tính lại dưới khoá → INSERT → nhật ký `adm.Log` → `CommandRequest` OK — cùng commit.
5. ERR-STATE ⇒ giao dịch chính không ghi gì; lưu `CommandRequest` ERR-STATE ở giao dịch RIÊNG.

## Mã chặn KHÔNG lưu theo RequestId

`ERR-INPUT` · `ERR-DAY` · `ERR-BUSY` · `NO_SYSTEM_DATE` · lỗi ô (`Amount`, `PaymentRef`, `Note`, `Reason`) · `AMOUNT_ZERO` · `NO_DEBT` · `HOTEL_MISMATCH` (403) · `NOT_FOUND` · `SERVICE_INVALID` · `CASH_NOT_SUPPORTED` · `PAYMENT_REF_REQUIRED` · `WARN_DUP_PAYMENTREF` · `AMOUNT_EXCEEDS_DEBT` · `ALLOCATION_INVALID` · `ALLOCATION_EXCEEDS_AMOUNT` · `ALLOCATION_TOO_MANY` · `REASON_REQUIRED` · `REVERSE_NOT_ALLOWED`.

## Màn

M1 `partner-receipt` (SearchPaged) → M2 hộp công nợ (GetPartnerDebt + SearchReceivables + SearchReceipts) → M3 hộp thu công nợ (GetCreateContext → Create, qua M4) · M5 đảo phiếu (Reverse) · bấm dòng phiếu ở M2 ⇒ mở rộng chi tiết tại dòng (GetById). Sau OK / ERR-DUP: đóng hộp, nạp lại M2 + M1. ERR-STATE: giữ M3, nạp lại ngữ cảnh, RequestId mới. ERR-DAY: giữ hộp, làm mới ExpectedDate. ERR-BUSY: giữ hộp và RequestId (bài học #22).

## Điểm nối

- Folio (#31): tệp MỚI `IFolioReceivableView` / `FolioReceivableView` / `FolioReceivableRow` (đọc Receivable, tra trùng mã Payment, khoá Receivable qua `IFolioRowLock`).
- Folio chặn huỷ / đảo dấu Receivable đã phân bổ (R-08-11-39): `IPartnerReceiptAllocationCheck` đã công bố và nối vào `FolioService.Cancel` / `.AdjustAfter`. Thêm 2026-12-23 (R-08-11-54): huỷ Receivable làm công nợ đối tác sau huỷ nhỏ hơn 0 bị chặn `DEBT_NEGATIVE_AFTER_CANCEL` qua `IPartnerDebtCancelCheck` (cùng công thức R-08-11-10; đúng 0 được).
- MOD-15 (VW-20): `IPartnerDebtView` (chưa có bên gọi).
