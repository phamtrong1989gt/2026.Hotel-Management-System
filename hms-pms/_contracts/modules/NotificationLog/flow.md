# Flow — NotificationLog (K73…K76; F-14-04, F-14-05, F-14-06)

> Nguồn: `16_NEW_BusinessFlow.md` §3 (K73 · K74 · K75 · K76) · F-14-04 / 05 / 06 (R-14-0x-*). Chỉ trích mã, KHÔNG chép quy tắc. Không state machine: một trạng thái luồng `TB.DaGhi`; `Status` là kết quả của dòng (R-14-04-5).

## Key
| Key | Từ → tới | Ai | Quyền | Nhật ký lõi | Mã |
|---|---|---|---|---|---|
| K73 gửi / thử lại / cảnh báo | — → `TB.DaGhi` | Hệ thống | — | — | `NotificationSender`, `NotificationRetryRunner`, `NotificationAlertWriter` |
| K74 ResendNotification | — → `TB.DaGhi` (dòng MỚI) | Lễ tân | `NotificationLog/Resend` | `ResendNotification` (R-14-04-41) | `NotificationLogService.Resend*` |
| K75 thư trả lại | — → `TB.DaGhi` | Hệ thống | — | — | ⚠️ STUB (lõi chưa có điểm báo ngược — R-14-04-43; backlog) |
| K76 che địa chỉ | `TB.DaGhi` → giữ | Hệ thống | — | «RecipientAddress: đã đổi» (R-14-04-49) | `NotificationAddressMasker` (EV-24, CF-26) |

## Khung gửi một (quy tắc, người nhận) — R-14-04-7, 13
```
khoá phiên sp_getapplock (HotelId, DedupKey) ≤ 35 s ─► DedupKey đã có? ─có─► dừng (không ghi)
   │ không
   ▼
mẫu hoạt động? ─không─► Skipped MAU_KHONG_HOAT_DONG
   ▼ Email / SMS
ẩn danh? ─► DA_AN_DANH · đồng ý (chỉ nhóm nhắc)? ─► KHONG_DONG_Y · địa chỉ hợp lệ? ─► KHONG_CO_DIA_CHI
   ▼
dựng nội dung (thiếu biến bắt buộc ─► Failed KHONG_DOC_DUOC_DU_LIEU)
   ▼
IMessageDispatcher (NGOÀI giao dịch) ─► ánh xạ DEV CHỐT 2 ─► ghi MỘT dòng ─► nhả khoá
```
Internal: không khoá phiên, không đồng ý / địa chỉ / lõi; ghi Sent + RenderedSubject / RenderedBody; trùng DedupKey (chỉ mục duy nhất) ⇒ coi như đã có.

## Lượt chạy của bộ lập lịch (mỗi khách sạn) — R-14-05-3, 4
1. Quét bốn loại mốc (ngày hệ thống D, cổng giờ) → `NotificationScheduleState` → EV-17 (`NotificationMilestoneEvent`, trong tiến trình).
2. Tự thử lại Failed (R-14-04-30).
3. Dọn `NotificationBatchItem` đã gộp quá 7 ngày (R-14-05-4). Gửi dòng đệm quá 24 giờ / nhóm EV-20: F-14-02 (#43 đợt 2).
4. Che địa chỉ hết hạn lưu (≤ 1000 dòng, CF-26) Ở CUỐI.

## Sự kiện nhận (trong tiến trình — A-55 chưa có)
| Sự kiện | Bên nhận | Ghi |
|---|---|---|
| EV-10 NightAuditClosedEvent | `NotificationNightAuditClosedHandler` | Internal EV-10 khi WarningCount > 0 |
| EV-13 StockNegativeEvent | `NotificationStockNegativeHandler` | Internal EV-13 |
| EV-14 ShiftClosedEvent | `NotificationShiftClosedHandler` | Internal EV-14 khi Difference ≠ 0 |
| EV-23 NightAuditCloseFailedEvent | `NotificationNightAuditCloseFailedHandler` | Internal EV-23 (phát SAU rollback ⇒ scope DI riêng) |
| EV-24 CustomerAnonymizedEvent | `NotificationCustomerAnonymizedHandler` | K76 che |
| EV-30 CustomerMergedEvent | `NotificationCustomerMergedHandler` | đổi CustomerId |
| EV-17 NotificationMilestoneEvent | `NotificationMilestoneHandler` | nhắc / HOLD_UNTIL |
Mọi bên nhận: scope DI riêng, bắt mọi lỗi, ghi log máy chủ, KHÔNG ném ra nơi phát.
