# Flow — EInvoice (SM-02, K37…K42)

> Nguồn: `16_NEW_BusinessFlow.md` §3 (K37…K42) · F-09-01, 02, 03 (R-09-0n-*). Chỉ trích mã, KHÔNG chép quy tắc.

## Máy trạng thái hoá đơn (EInvoiceStatus)

```
            K37 CreateInvoiceDraft (CreateDraft / CreateAdjustment / CreateReplacement)
   —  ───────────────────────────────────────────────────────────────►  Draft (0)
   Draft ── K38 DeleteInvoiceDraft (DeleteDraft, xoá CỨNG — HD.Bo không lưu) ──► (không còn)
   Draft ── K39 SignInvoice (Sign / pha 1 của SignIssue) ───────────────────────► Signed (1)
   Signed ─ K40 IssueInvoice (Issue / Thử lại / Reconcile «Đã phát hành» / pha 2 của SignIssue) ─► Issued (2)
   Signed ─ K41 CancelSignedInvoice (CancelSigned) ─────────────────────────────► Cancelled (3)
   Issued ─ K42 CancelIssuedInvoice (CancelIssued) ─────────────────────────────► Cancelled (3)
   gốc Issued | Adjusted ─ (trong K40 của hoá đơn điều chỉnh) ──────────────────► Adjusted (4)
   gốc Issued ─ (trong K40 của hoá đơn thay thế) ──────────────────────────────► Replaced (5)
```
Không đường quay lui (R-09-02-44, R-09-03-27). Mọi lần đổi `Status` trong TX-15 bằng so-sánh-rồi-ghi.

## Khoá bill (`EInvoiceReservation.IsLocked`) — INV-13
| Sự kiện | Bill của hoá đơn | Bill của gốc (thay thế) |
|---|---|---|
| Ký (K39) | true + `LockedAt` | gốc → false (chuyển khoá, R-09-03-12) |
| Huỷ Signed (K41) | false | trả khoá cho gốc (true) |
| Phát hành thay thế (K40) | giữ true | gốc → Replaced, bill gốc còn true mà không nằm trong thay thế → false |
| Phát hành điều chỉnh (K40) | giữ true | gốc → Adjusted, GIỮ khoá |
| Huỷ Issued (K42) | false | — |
Chỉ mục lọc `UX_EInvoiceReservation_…_Locked` là chốt cuối ở CSDL (vi phạm ⇒ ERR-STATE).

## Phát hành (K40) — ba pha
1. Giao dịch riêng: so-sánh-rồi-ghi `IssueStartedAt` (trống hoặc cũ hơn 5 phút; ngược lại `ISSUE_IN_PROGRESS`), sinh `IssueRequestId` (lần đầu), chụp `ProviderEnvironment`.
2. NGOÀI giao dịch: (lần ≥ 2) Tra cứu trước khi có khả năng; gọi bộ chuyển đổi (Phát hành / Điều chỉnh / Thay thế; hai bước: Tạo nháp → ghi `EInvoiceProviderRef` → Ký); mỗi cuộc gọi MỘT `EInvoiceProviderLog` (giao dịch riêng).
3. TX-15: Thành công ⇒ Issued + gốc + EV-12 (điểm móc) + nhật ký `IssueInvoice`; Từ chối rõ ⇒ `IssueAttemptCount`+1 (trừ `NGAY_PHAT_HANH`); Chưa rõ ⇒ +1 và `IssueUnknownResult` true; luôn xoá `IssueStartedAt`.

## Bộ chuyển đổi (DEV CHỐT 2)
`IEInvoiceProviderClient` (bảng khả năng `EInvoiceClientCapabilities`) — đăng ký theo `ProviderCode`. Giai đoạn này chỉ có `SIMULATOR` (giả lập, chỉ cấu hình nhãn Thử, không gọi mạng). Mã khác ⇒ `PROVIDER_ADAPTER_MISSING` (fail-closed) ở Ký / Phát hành / Xem trước / Huỷ có gọi.

## Sự kiện (DEV CHỐT 3 — chỉ điểm móc, A-55)
- Nhận EV-11 / EV-24 / EV-30: `IEInvoiceEventHandler` (chưa nối hộp sự kiện lõi).
- Phát EV-12: `IEInvoiceIssuedPublisher` (bản no-op), gọi trong TX-15 của mỗi lần sang Issued.
- GATE-11: `EInvoiceCustomerGateCheck` (nháp lấy khách làm người mua ⇒ Chặn `HOA_DON_NHAP_CAN_NGUOI_MUA`).
- GATE-12 (4) (A-146, R-09-06-46): `EInvoiceReservationUndoGateCheck` (`IReservationInvoiceGate`) — MOD-06 hỏi khi hoàn tác Check-out / Huỷ - NoShow, dưới khoá X `Reservation`; đơn có dòng `EInvoiceReservation` `IsLocked` của hoá đơn không Nháp / Đã huỷ / Đã thay thế ⇒ Chặn `DON_CO_BILL_TRONG_HOA_DON`. Chỉ đọc.
- GATE-06 (MOD-11 hỏi khi Mở lại / Sửa ngày): backlog.
