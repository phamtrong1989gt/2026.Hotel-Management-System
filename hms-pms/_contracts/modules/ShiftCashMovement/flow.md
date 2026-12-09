# Flow — ShiftCashMovement (F-10-08)

> Quy tắc chuẩn: `_architecture/features/F-10-08-nop-ket-va-chi-tien-mat-trong-ca.md` (R-10-08-*), luồng `_architecture/16_NEW_BusinessFlow.md` K32–K35, §2.15. Tệp này chỉ vẽ trình tự để BE / FE / test thống nhất.

## Vòng đời khoản

```
            K32 (Nộp két, hoặc Chi ≤ CF-19, hoặc CF-19 trống)
   —  ───────────────────────────────▶  KT.HieuLuc (ApprovalStatus trống)
   │        K32 (Chi > CF-19)                     │ K33
   └────────────────────────────────▶ KT.ChoXacNhan (0) ──K33──▶ KT.DaHuy (IsVoided = 1)
                                         │   │                     ▲
                                    K34  │   │ K35                 │ K33
                                         ▼   ▼                     │
                              KT.DaXacNhan (1)   KT.BiTuChoi (2, cuối — không huỷ)
```

Tính vào tiền mặt kỳ vọng (Shift tính, DEV CHỐT 2): Nộp két chưa huỷ ⇒ `TotalDrop`; Chi chưa huỷ và KHÔNG Bị từ chối (gồm Chờ xác nhận, Đã xác nhận) ⇒ `TotalPayout`.

## Trình tự lệnh ghi (TX-14 — R-10-08-20 / 22 / 23)

1. Chuẩn hoá + kiểm hình dạng `RequestId` (trống / > 64 ⇒ lỗi ô, không lưu).
2. Tra `CommandRequest` (đã OK ⇒ ERR-DUP với kết quả cũ; đã ERR-STATE ⇒ đúng câu cũ).
3. Kiểm đầu vào độc lập giao diện (TRƯỚC khoá) — lỗi ô không lưu.
4. Giao dịch `ReadCommitted`: khoá CHIA SẺ `TimeSystem` (CF-31 + 5 giây; quá ⇒ ERR-BUSY không lưu) → xác định ca (Add: ca chưa đóng của tôi; Void / Confirm / Reject: `RequireSameHotelAsync(khoản)` rồi ca của khoản) → khoá ĐỘC QUYỀN dòng `Shift` → nạp lại ca + khoản có theo dõi → kiểm trạng thái → ghi → nhật ký `adm.Log` → `CommandRequest` OK — cùng commit.
5. ERR-STATE ⇒ giao dịch chính không ghi gì; lưu `CommandRequest` ERR-STATE ở giao dịch RIÊNG.

## Mã chặn KHÔNG lưu theo RequestId

`TYPE_INVALID` · lỗi ô (`Amount`, `Reason`, `Recipient`, `VoidReason`, `DecisionNote`) · `CA_CHUA_MO` · `CA_CHO_DUYET` · `NOT_SHIFT_OWNER` · `SAME_USER` · `NOT_FOUND` · `HOTEL_MISMATCH` (403) · `ERR-BUSY`.

## Màn

M1 tab 1 `shift-cash-movement` (SearchPaged + GetContext) · M1 tab 2 `shift-cash-movement/pending` (SearchPending) · M2 hộp ghi (Add) · M3 hộp huỷ (Void) · M4 hộp xác nhận / từ chối (Confirm / Reject) · M5 hộp xem (GetById). Sau OK / ERR-DUP / ERR-STATE màn nạp lại; RequestId mới sau OK / ERR-STATE (bài học #22).

## Điểm nối với Shift (#26)

- `ShiftService.ComputeCashAsync` (Helpers) đã khớp DEV CHỐT 2 — không sửa.
- `ShiftService.PendingPayoutCountAsync` chặn Xem chênh lệch / Đóng ca khi còn khoản Chờ xác nhận chưa huỷ (R-10-08-34) — không sửa.
- `ShiftService.Report.cs` khối 5a / 5b: trần 200 khoản MỚI NHẤT mỗi khối + `DropCount` / `PayoutCount`; tổng tính trên mọi khoản.
