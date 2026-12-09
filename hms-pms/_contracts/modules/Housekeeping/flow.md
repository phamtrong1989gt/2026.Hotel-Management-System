# FLOW — Housekeeping (F-05-03, K65 · K66 · K67)

> Luồng chuẩn ở F-05-03 «Luồng chính» (KHÔNG chép lại). Tệp này chỉ ghi các điểm CÀI ĐẶT mà quy tắc để mở (decisions #3–#11).

## K65 — Cập nhật tay (Update / QuickUpdate) — TX-12
```
khoá Room (độc quyền, CF-31 + 5 s) ─ quá hạn ─▶ ERR-BUSY (không ghi)
  └─ Room.Status = false ─▶ ROOM_INACTIVE
  └─ trạng thái == đang lưu ∧ ghi chú == đang lưu ─▶ NO_CHANGE (Status true, không ghi, không EV-16)     (R-05-03-9 — kiểm TRƯỚC Expected)
  └─ trạng thái != đang lưu ∧ đang lưu != Expected ─▶ ERR-STATE (không ghi)                               (R-05-03-8)
  └─ ghi: trạng thái đổi ⇒ HousekeepingUpdatedAt = giờ máy chủ + EV-16; ghi chú đổi ⇒ chỉ ghi chú; nhật ký từng trường (UpdateHousekeeping)
```
QuickUpdate = Update với ghi chú GIỮ NGUYÊN (R-05-03-14).

Máy chủ KHÔNG so ghi chú (chỉ so trạng thái khi lệnh đổi trạng thái). Hộp M1 đọc lại phòng (GetById) ngay trước Update: không đọc được ⇒ không gửi; ghi chú không sửa ⇒ gửi bản đang lưu; đã sửa mà bản đang lưu vừa đổi ⇒ chưa gửi, cho thấy, bấm lưu lần nữa (decisions #20).

## K65 — Lô (BatchUpdate / BatchRetry / BatchResume) — SM-09
```
BatchUpdate(RequestId, Target, ExpectedDate, Items)
  CommandRequest(RequestId) = OK ─▶ ERR-DUP: trả bảng gộp hiện có
  phòng ngoài khách sạn ─▶ 403 (không tạo lô)
  sắp theo Code (Ordinal) → chia lô CF-10 → lô k mang RequestId (k=1) | RequestId#k (k>1); lô đã có ⇒ dùng lại (gửi lại)
  mỗi lô Running: mỗi dòng NotProcessed chưa có mã (theo ItemNo, nhóm CF-11):
     ngày hệ thống != ExpectedDate ─▶ dòng này + mọi dòng chưa chạy của lô này và các lô sau: NotProcessed «ERR-DAY»; các lô đó StoppedByDayError
     TX-12: inactive ⇒ Skipped ROOM_INACTIVE · đã ở đích ⇒ Skipped NO_CHANGE · đang lưu != Expected ⇒ Error ERR-STATE · bận ⇒ Error ERR-BUSY · còn lại ⇒ Processed (+ EV-16 mang BatchId)
  lô kết thúc: có Error ⇒ CompletedWithErrors, không ⇒ Completed  → EV-26 + nhật ký tóm tắt (đối tượng BatchOperation)
  mọi lô đã ở trạng thái cuối khác StoppedByDayError ⇒ lưu CommandRequest OK (RequestId)
BatchRetry: lô Completed* có dòng Error → dòng Error chạy lại (Running), giữ ExpectedDate của lô
BatchResume: lô StoppedByDayError → ngày hệ thống == ExpectedDate của lệnh (ngày mới) → ExpectedDate := ngày mới, Running, chạy dòng «ERR-DAY»
```
Trạng thái đích của lô = hậu tố của `OperationType` «HousekeepingStatus.<đích>» (decisions #3).
Máy chủ KHÔNG so nội dung của một `RequestId` đã dùng ⇒ giao diện sinh mã theo NỘI DUNG gửi; mất phản hồi giữ mã, bảng phát lại có phòng đã đổi tiếp chỉ BÁO (R-05-03-20, decisions #18).
Lệnh lô lấy lỗi HTTP nguyên: 4xx (trừ 408) là từ chối rõ, hiện lý do; mất mạng / 408 / 5xx là chưa rõ kết quả. Thử lại / Tiếp tục bị phát lại mà còn dòng Lỗi ⇒ báo lần trước đã chạy (decisions #19).

## K66 — Tự đặt Dirty (EV-08 / EV-04: trong giao dịch của bên phát, KHÔNG khoá thêm · EV-10: sau commit TX-08 — A-123, mỗi phòng một TX-12 riêng + khoá Room + đọc lại dưới khoá)
| Sự kiện | Điều kiện ghi | HousekeepingUpdatedAt |
|---|---|---|
| EV-08 `ReservationRoomCheckedOutEvent` | phòng cùng HotelId; UpdatedAt trống hoặc ≤ ActualCheckOutTime; đang khác Dirty | = ActualCheckOutTime |
| EV-04 `ReservationRoomMovedEvent` (phòng CŨ) | phòng cùng HotelId; đang khác Dirty | = giờ máy chủ |
| EV-10 `NightAuditClosedEvent` | CF-27 bật; phòng có phòng-đơn Checkin với CheckOutTime.Date > ClosedDate; loại DoNotDisturb, đã Dirty, UpdatedAt > OccurredAt, ActualCheckInTime > OccurredAt | = giờ máy chủ |
Không khớp khách sạn / không có phòng (EV-08, EV-04) ⇒ `EventRejectedException` HANDLER_FAILED ⇒ bên phát rollback (R-05-03-2).

## K67 — Hoàn tác Check-out (EV-27) — `HousekeepingCheckOutUndoneHandler` (A-146, decisions #17)
Nhận EV-27 ĐỒNG BỘ trong giao dịch hoàn tác Check-out của MOD-06 (TX-04 biến thể, đã khoá X Room) → nạp phòng (không có / lệch khách sạn ⇒ HANDLER_FAILED, hoàn tác rollback) → luật thuần `HousekeepingAutoRules.ShouldRestoreOnUndoCheckout` (mốc trống hoặc ≤ giờ rời thực ∧ Prev có và khác hiện tại; sự kiện không mang giờ rời ⇒ không trả [AI-PROPOSED]) → `HousekeepingStatusWriter`: `HousekeepingStatus` ← Prev, `HousekeepingUpdatedAt` ← giờ rời thực, nhật ký «Hoàn tác Check-out: phòng …: HousekeepingStatus: cũ → mới», EV-16 → `SaveChanges` (nơi phát commit).
