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
4. Lượt bị ngắt giữa chừng (R-09-02-45, 46 — 2026-12-25): pha 2 và 3 KHÔNG theo tín hiệu huỷ của request (đóng tab / F5 không làm mất log và kết quả). Máy chủ dừng hẳn giữa chừng ⇒ hoá đơn còn `IssueStartedAt` cũ hơn 5 phút: lần bấm sau coi là CHƯA RÕ kết quả (dù `IssueAttemptCount` = 0, log trống) — Tra cứu trước, không tra cứu được ⇒ `RECONCILE_REQUIRED` tới khi tick; pha 1 của lần đó đặt `IssueUnknownResult` true + dòng nhật ký «Lượt phát hành trước bị ngắt giữa chừng…». Mốc vừa quá 5 phút giữa lần đọc trước khoá và lúc khoá ⇒ `ISSUE_IN_PROGRESS`, không gửi. Lượt đã giữ chỗ mà hỏng TRƯỚC lệnh gửi đầu tiên ⇒ tự nhả mốc của chính nó (nhật ký `IssueInvoiceAborted`), không để lần bấm sau bị đòi đối soát oan.

## Bộ chuyển đổi (DEV CHỐT 2)
`IEInvoiceProviderClient` (bảng khả năng `EInvoiceClientCapabilities`) — đăng ký theo `ProviderCode`. Giai đoạn này chỉ có `SIMULATOR` (giả lập, chỉ cấu hình nhãn Thử, không gọi mạng). Mã khác ⇒ `PROVIDER_ADAPTER_MISSING` (fail-closed) ở Ký / Phát hành / Xem trước / Huỷ có gọi.

## Sự kiện (DEV CHỐT 3 — chỉ điểm móc, A-55)
- Nhận EV-11 / EV-24 / EV-30: `IEInvoiceEventHandler` (chưa nối hộp sự kiện lõi).
- Phát EV-12: `IEInvoiceIssuedPublisher` (bản no-op), gọi trong TX-15 của mỗi lần sang Issued.
- GATE-11: `EInvoiceCustomerGateCheck` (nháp lấy khách làm người mua ⇒ Chặn `HOA_DON_NHAP_CAN_NGUOI_MUA`).
- GATE-12 (4) (A-146, R-09-06-46): `EInvoiceReservationUndoGateCheck` (`IReservationInvoiceGate`) — MOD-06 hỏi khi hoàn tác Check-out / Huỷ - NoShow, dưới khoá X `Reservation`; đơn có dòng `EInvoiceReservation` `IsLocked` của hoá đơn không Nháp / Đã huỷ / Đã thay thế ⇒ Chặn `DON_CO_BILL_TRONG_HOA_DON`. Chỉ đọc.
- GATE-06 (MOD-11 hỏi khi Mở lại / Sửa ngày): backlog.

## Quyết định #36…#40 trên luồng (2026-12-15)
- Lập nháp (K37) chỉ nhận bill của đơn ĐÃ KẾT THÚC (DC-16) — hộp chọn không liệt kê đơn khác, máy chủ kiểm lại khi lưu và khi ký (#36).
- Draft: sửa người mua theo kiểu (#38), gom tiền phòng (#37), điều chỉnh tay dòng (#39). Signed trở đi: không sửa, chỉ xem (#40).
- Ký (K39) kiểm thêm: nháp phải có kiểu người mua và đủ trường của kiểu (nháp điều chỉnh miễn); dòng đã sửa tay phải bằng tổng giao dịch nguồn (#38, #39).
- Tra cứu mã số thuế (#41) không phải bước của luồng: chỉ điền sẵn ô người mua khi lập / sửa nháp.

## Gom tiền phòng, điều chỉnh tay dòng và tra cứu MST trên luồng (#37, #39, #41, #42, #43 — soát 2026-12-15)
- **Gom tiền phòng (`RoomNightsGrouped`, #37 / #42):** trong dựng dòng của K37 (CreateDraft / PrepareDraft) và dựng lại của sửa nháp (EditDraft), giao dịch tiền phòng (dấu `ROOM_DAY`, số lượng 1, dương, không phải sửa / chiết khấu) của MỘT phòng có đêm LIỀN NHAU, cùng đơn giá và thuế suất ⇒ MỘT dòng «Tiền phòng {phòng} từ ngày … đến ngày …», ĐVT đêm, SL = số đêm. Đêm xen kẽ giữa các phòng, ngày trùng, đêm đứt quãng, đổi giá ⇒ tách dòng; tổng các dòng KHÔNG đổi (R-09-01-38, INV-23). Cờ lưu theo hoá đơn, độc lập với `LinesMerged`; đổi cờ ở EditDraft ⇒ dựng lại dòng.
- **Điều chỉnh tay dòng (#39 / #43), trong CreateDraft và EditDraft:** `ManualAdjusted` true ⇒ `EInvoiceLineAdjuster.Apply(dòng trước, dòng tự động hiện hành, dòng gửi lên)`: kiểm từng dòng, trần dòng (quá trần ⇒ trả lỗi ngay), gắn nguồn, rồi so TỔNG gồm thuế với tổng giao dịch nguồn — lệch ⇒ `TONG_LECH_NGUON` (cùng kiểm này ở Ký, R-09-02-3). ở EditDraft `Lines` rỗng khi bật điều chỉnh ⇒ từ chối, không dùng lại dòng cũ (CreateDraft chưa có dòng cũ: `Lines` vắng ⇒ dựng dòng tự động như thường, nháp không đánh dấu điều chỉnh). Đã điều chỉnh (`LinesAdjusted`) ⇒ khoá đổi bill / gom / gộp (`DA_DIEU_CHINH_DONG`) tới khi bỏ điều chỉnh.
- **Khoá hàng:** EditDraft và EditAdjustment khoá hàng hoá đơn (`LockInvoicesAsync`, như DeleteDraft và Sign) TRƯỚC khi đọc, rồi mới kiểm `Status` Draft + dấu thời gian; Signed / Issued / Cancelled ⇒ `ERR-STATE`, không ghi gì.
- **LookupTaxCode (#41, thao tác con của K37 — CHỈ ĐỌC, không phải bước của máy trạng thái):** quyền `CreateDraft`; giới hạn gọi theo tài khoản (chính sách `read-user` của khung); kiểm định dạng mã số thuế ⇒ duyệt các nguồn ĐANG BẬT theo `SortOrder`; mỗi nguồn: dựng yêu cầu (https, cổng 443 / 8443, máy chủ là tên miền công khai) ⇒ phân giải lại + nối thẳng vào địa chỉ đã kiểm ⇒ đọc điều kiện thành công ⇒ ánh xạ tên / địa chỉ / tình trạng / email; nguồn đầu tiên tìm thấy thì dừng, nguồn lỗi hay không thấy thì thử nguồn kế; cả vòng có trần TỔNG 20 giây (hết ⇒ dừng, báo hết giờ). Không ghi CSDL, không lưu kết quả (không cache MST).
- **EInvoiceTaxLookup (cấu hình nguồn, controller riêng, #41):** Tạo / Sửa / Xoá kiểm cấu hình (https, cổng, tên miền công khai, `{mst}`, `SuccessPath` + `SuccessValue` BẮT BUỘC), tối đa 10 nguồn đếm TRONG giao dịch; khoá header mã hoá cột `HeadersEnc`. «Gọi thử» (Test, 10 lần / phút / địa chỉ IP, ghi nhật ký máy chủ đích + người gọi): khoá đã lưu chỉ dùng lại khi phương thức, địa chỉ và nội dung gửi KHÔNG đổi so với bản đã lưu, đổi gì cũng phải nhập lại khoá; `LastTestOk` / `LastTestAt` do máy chủ ghi từ lần gọi thật trên nguồn đã lưu với đúng cấu hình đã lưu, đổi cấu hình gọi thì đặt lại.
- Lớp chống gọi ra ngoài tự vá ở PMS (`EInvoiceTaxLookupAddressRules`, `EInvoiceTaxLookupHttp.ConnectCheckedAsync`) vì chặn của lõi `SsrfGuard` dùng một mình chưa đủ — xem `_session/backlog.md`.
