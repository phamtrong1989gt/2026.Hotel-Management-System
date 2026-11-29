# Flow — Shift (K26 `OpenShift` · K27 `CloseShift` · K28 `WithdrawClose` · K29 `ApproveShift` · K30 `RejectShift` · K31 `ForceCloseShift`; F-10-01…04)

Nguồn: F-10-01…04 «Luồng chính» + R-10-01-18…21, R-10-02-32…34, R-10-03-7, R-10-04-17. Trạng thái ca (`Shift.Status`): `CA.Mo` 0 · `CA.Dong` 1 · `CA.ChoDuyet` 2.

## Máy trạng thái

```
(—) --Open--> CA.Mo --Close (|chênh lệch| ≤ ngưỡng)--> CA.Dong          [EV-14]
CA.Mo --Close (|chênh lệch| > ngưỡng)--> CA.ChoDuyet (ShiftCloseRequest Pending)
CA.ChoDuyet --Approve (người thứ hai)--> CA.Dong                         [EV-14]
CA.ChoDuyet --Reject (người thứ hai) / WithdrawClose (chủ ca)--> CA.Mo
CA.Mo --ForceClose (quản lý, người khác)--> CA.Dong (CloseKind 1)        [EV-14]
CA.Dong: bất biến.   CA.ChoDuyet KHÔNG đóng cưỡng bức được.
```

## Khung chung của mọi lệnh ghi (TX-14)

1. Hình dạng `RequestId` → tra `CommandRequest`: `OK` ⇒ trả kết quả cũ (`ERR-DUP`); `ERR-STATE` ⇒ đúng câu cũ.
2. Kiểm đầu vào độc lập giao diện (số tiền, độ dài lý do) — sai ⇒ lỗi theo ô, không lấy khoá, không lưu.
3. Thời hạn khoá = `Hotel.GateRunTimeoutSeconds` (mặc định 60) + 5 giây.
4. Giao dịch `ReadCommitted`: (1) khoá CHIA SẺ hàng `TimeSystem` → (2) khoá ĐỘC QUYỀN hàng `Shift` (Mở ca khi CF-44 bật: mọi ca khách sạn) → kiểm → ghi → nhật ký → `CommandRequest`. Quá hạn khoá ⇒ `ERR-BUSY` (không lưu). Lõi từ chối nhật ký ⇒ lùi cả lượt.
5. `ERR-STATE` lưu `CommandRequest` ở giao dịch RIÊNG sau khi giao dịch chính kết thúc không ghi gì.

## Open (K26)
Kiểm `OpeningCash` → khoá chia sẻ `TimeSystem` → (CF-44) khoá mọi ca → còn ca chưa đóng của mình? `ALREADY_OPEN` → (CF-44) ca chưa đóng của người khác? `SHARED_DRAWER_BUSY` → số bàn giao (CF-44 tắt: ca Closed gần nhất của CHÍNH mình; bật: của khách sạn) → khác số bàn giao ⇒ cần `OpeningReason` → ca định nghĩa cùng khách sạn và đang dùng → INSERT `Shift` (Status 0, `SuggestedOpeningCash`) → nhật ký `OpenShift`. Hai lệnh cùng lúc: chỉ mục `UX_Shift_HotelId_UserId_Open` ⇒ lệnh thua nhận `ERR-STATE`.

## EditOpening
Khoá `Shift` → ca còn `Open`? (không ⇒ `ERR-STATE`) → số mới ≠ số cũ → UPDATE `OpeningCash` + INSERT đúng MỘT `ShiftOpeningEdit` → nhật ký số cũ → mới + lý do.

## ViewDifference (bước một K27) · ForceViewDifference (bước một K31)
Khoá `Shift` → `Open`? → không còn khoản chi chờ xác nhận → (chủ ca) CF-20: `FirstCountedCash` đã có và `RecountCount ≥ N` ⇒ `RECOUNT_LIMIT` (trừ lượt miễn `RejectedCloseRequestId`) → tính `TotalCashIn/Out`, `TotalDrop/Payout`, `ExpectedCash`, `Difference` → (chủ ca) ghi dấu đếm; (quản lý) KHÔNG ghi vào ca → nhật ký → lưu kết quả theo `RequestId`.

## Close (K27)
Khoá `Shift` → `Open`? → khoản chi chờ? → tính lại `ExpectedCash`: khác `ExpectedCashSeen` ⇒ `ERR-STATE` (`EXPECTED_CASH_DOI`, lưu thêm `ShiftId` + `CountedCash`) → `CountedCash` khác `LastViewedCountedCash` ⇒ `ERR-STATE` (`SO_DEM_KHAC_LAN_XEM`) → `Difference` ≠ 0 mà thiếu lý do ⇒ lỗi ô → so ngưỡng CF-05:
- ≤ ngưỡng (hoặc không ngưỡng): ca → Closed (`CloseKind` 0, `ThresholdAtClose(Set)`), EV-14, nhật ký `CloseShift`.
- > ngưỡng: INSERT `ShiftCloseRequest` Pending + ca → `CA.ChoDuyet`, KHÔNG EV-14.

## WithdrawClose (K28) · Approve (K29) · Reject (K30)
Khoá `Shift` → ca còn `CA.ChoDuyet` và yêu cầu còn Pending (không ⇒ `ERR-STATE`). Approve/Reject: người quyết định ≠ chủ ca (`SAME_USER`). Approve tính lại `ExpectedCash` và so với yêu cầu (khác ⇒ `ERR-STATE`, yêu cầu giữ Pending) rồi đóng ca (`ClosedBy = ApprovedBy`, `ThresholdAtClose = ThresholdAtRequest`) + EV-14. Reject / Withdraw: yêu cầu → Rejected / Withdrawn, ca → `CA.Mo`.

## ForceClose (K31)
Ca của NGƯỜI KHÁC, `Open` (`OWN_SHIFT_BLOCKED` · `PENDING_CLOSE_BLOCKED` · `ERR-STATE`) → khoản chi chờ? → so `ExpectedCashSeen` → đóng ngay (không CF-05, không người duyệt): `CloseKind` 1, `ForceReason`, `DifferenceReason` = lý do khi chênh lệch ≠ 0, `FirstCountedCash` chỉ khi còn trống → EV-14.

## SaveSetting (F-10-06) — KHÔNG TX-14
Kiểm sáu giá trị → tra `RequestId` → so `ExpectedUpdatedDate` (lệch ⇒ `ERR-STATE`) → tạo dòng (`UpdatedDate` = `CreatedDate`) hoặc cập nhật cả sáu giá trị → y nguyên ⇒ OK không nhật ký → nhật ký một dòng mỗi trường.

## Giao diện (M1…M17)
Xem `screens.yaml`; hộp xác nhận / cờ xác nhận và `RequestId` theo ý định (`features/shared/request-intent.util.ts`); dừng sau mỗi `await` khi trang bị huỷ hoặc hộp «bỏ thay đổi» lõi đang mở (bài học #25).
