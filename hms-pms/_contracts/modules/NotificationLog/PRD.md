---
bmad_artifact: PRD
module: NotificationLog
version: 1
created: 2026-12-03
source: prep-prompt.md (DEV CHỐT 1–10, A-147) · F-14-04 · F-14-05 · F-14-06 · sql-table (NotificationLog, NotificationBatchItem, NotificationScheduleState, NotificationAlertSeen) · 16_NEW_BusinessFlow §3 K73…K76
author: pt-dev (gen-module #45, pha spec)
---

# PRD — NotificationLog (Gửi thông báo, nhật ký gửi, tác vụ theo lịch, cảnh báo vận hành)

## §0 Executive Summary
Module MOD-14 phần vận hành: (1) **khung gửi chung** (F-14-04) — kiểm mẫu, ẩn danh hoá, đồng ý, địa chỉ, dựng nội dung từ mẫu của khách sạn, giao `IMessageDispatcher` của lõi, ghi ĐÚNG MỘT dòng `NotificationLog` mỗi lần xử lý (kể cả Skipped); tự thử lại dòng Failed; Gửi lại bằng tay (K74); che địa chỉ (K76: EV-24, hết hạn lưu CF-26) và đổi khách khi gộp (EV-30); (2) **quét theo lịch** (F-14-05) — bốn loại mốc, trạng thái quét, Chạy ngay, job nền trong API; (3) **cảnh báo vận hành nội bộ** (F-14-06) — kênh Internal từ EV-10, EV-13, EV-14, EV-23 và `HOLD_UNTIL`, huy hiệu theo người dùng. Theo khách sạn (H1). Nhật ký CHỈ ghi thêm (INV-01, R-14-04-4).

## §1 Phạm vi lượt này (DEV CHỐT 1)
- LÀM: khung gửi chung + điểm vào cho #43 (F-14-02 đợt 2) · gửi lại tay (M3, M4) · tự thử lại (CF-22) · K76 (EV-24, CF-26) + EV-30 · quét lịch (BackgroundService trong API, `Pms:NotificationScheduler:Enabled`, BẬT mặc định) + EV-17 xử lý trong tiến trình + RunNow · cảnh báo EV-10 / EV-13 / EV-14 / EV-23 + HOLD_UNTIL.
- KHÔNG LÀM: gửi theo sự kiện đặt phòng / chọn quy tắc / gộp lô (F-14-02 = #43 đợt 2) · EV-32 (MOD-16, GĐ 2) · K75 thư trả lại (⚠️ STUB + backlog — lõi chưa có điểm báo ngược).
- Hộp sự kiện của lõi CHƯA có (A-55) ⇒ `IEventPublisher` / `IEventHandler<T>` đồng bộ trong tiến trình; bên nhận KHÔNG BAO GIỜ ném ra nơi phát.

## §2 Vocabulary
- audit: KHÔNG AUD4 (NotificationLog chỉ `CreatedDate`; ba bảng còn lại không cột kiểm toán — sql-table, OQ-M14-011).
- naturalKey: `DedupKey` (duy nhất toàn bảng) · (HotelId, TriggerCode) của ScheduleState · (HotelId, UserId) của AlertSeen.
- permission: `NotificationLog/Index · Detail · Resend · Schedule · RunNow · Alerts · MarkSeen` (DEV CHỐT 3).
- volume: lớn (mỗi thông báo một dòng) — mọi danh sách phân trang ở máy chủ, khoảng ngày bắt buộc ≤ 92 ngày.
- crud: chỉ đọc + lệnh gửi lại / chạy ngay / đánh dấu đã xem; KHÔNG Thêm / Sửa / Xoá (R-14-04-4, R-14-06-21).

## §3 Bảng
| Bảng | Vai trò | Ghi chú |
|---|---|---|
| NotificationLog | chính (đã có model + repo — DÙNG LẠI, chỉ THÊM hàm) | 28 cột; INSERT; UPDATE chỉ ba ngoại lệ INV-01 |
| NotificationBatchItem | sở hữu (TẠO model + EF + repo) | 12 cột; lượt này chỉ dọn dòng đã gộp quá 7 ngày (R-14-05-4) |
| NotificationScheduleState | sở hữu (TẠO) | 8 cột; ghi đè được |
| NotificationAlertSeen | sở hữu (TẠO) | 4 cột; ghi đè được |
| Customer, CustomerChannelConsent, Hotel, NotificationHotelSetting, NotificationRule, NotificationTemplate, Product, Reservation, ReservationRoom, ReservationRoomCustomer, Room, RoomType, TimeSystem, Warehouse | chi-doc | dùng nguyên |

## §4 Entity tree
```
NotificationLog (root, IHotelScoped) — nhật ký chỉ ghi thêm
├── NotificationBatchItem (IHotelScoped) — vùng đệm lô (F-14-02 ghi; F-14-05 dọn)
├── NotificationScheduleState (IHotelScoped) — 1 dòng / (khách sạn, loại mốc)
└── NotificationAlertSeen (IHotelScoped) — 1 dòng / (khách sạn, người dùng)
```

## §5 Functions
### 5.1 Xem nhật ký (M1, Index)
Khoảng ngày bắt buộc (mặc định 7 ngày, ≤ 92), lọc Loại · Kênh · Trạng thái · Lý do, ô tìm địa chỉ / mã đặt phòng (≥ 3 ký tự), chip trạng thái + đếm; trang mặc định 50, tối đa 100 (R-14-04-51, 52). Xem [9.1](#91-bộ-lọc-sai).
### 5.2 Chi tiết (M2, Detail)
Mọi cột trừ `DedupKey`, `RenderContext`; dòng đã che hiện `***`; cờ nút Gửi lại / Gửi lại tới địa chỉ khác (R-14-04-35, 36, 53).
### 5.3 Gửi lại (M3) / Gửi lại tới địa chỉ khác (M4) — K74
RequestId (lessons #22); giữ khoá theo dòng nguồn; kiểm lại như lần đầu; không đủ ⇒ hiện lý do, KHÔNG ghi; đủ ⇒ giao lõi gửi NGOÀI giao dịch, rồi MỘT giao dịch ghi dòng mới + `adm.Log ResendNotification` + CommandRequest (R-14-04-37…42). Xem [9.2](#92-hai-người-gửi-lại-cùng-dòng).
### 5.4 Khung gửi chung (điểm vào #43) — K73
Khoá (HotelId, DedupKey) → trùng thì dừng → mẫu → ẩn danh / đồng ý / địa chỉ → dựng → `IMessageDispatcher` → ghi một dòng (R-14-04-7…28; ánh xạ kết quả theo DEV CHỐT 2).
### 5.5 Tự thử lại / che địa chỉ / gộp khách
R-14-04-30…33 (thử lại), R-14-04-45…50 (K76, EV-30).
### 5.6 Trạng thái quét (M5, Schedule) và Chạy ngay (M6, RunNow)
Bốn loại mốc; ngày hệ thống; Chạy ngay quét một khách sạn, cùng cổng giờ (R-14-05-*). Job nền theo `ScanIntervalMinutes` từng khách sạn.
### 5.7 Cảnh báo vận hành (M7, M8, Alerts) và Đánh dấu đã xem (MarkSeen)
Danh sách Internal Sent + Failed `KHONG_DOC_DUOC_DU_LIEU`; huy hiệu theo `NotificationAlertSeen`; dải «chưa đóng ngày» (R-14-06-18…27).

## §6 Trạng thái
Một trạng thái luồng `TB.DaGhi`; `Status` 1 Sent · 2 Failed · 3 Skipped · 4 Bounced là kết quả của dòng (R-14-04-5). Không state machine.

## §7 Quyền
DEV CHỐT 3 (thay tên `NotificationSchedule/*`, `NotificationAlert/*` [AI đề xuất] của F-14-05, F-14-06). Script `2026-12-03_sso-120_notification-log.sql`, KHÔNG cấp quyền vai trò.

## §8 Tích hợp
- Lõi: `IMessageDispatcher` (Purpose `pms.notification`, Mode `Pms:Notification:DispatchMode` mặc định Fake); `ILogService` (adm.Log); `IBackgroundJobRegistry`.
- Nhận: EV-10, EV-13, EV-14, EV-23, EV-24, EV-30 (trong tiến trình); phát + nhận EV-17 (`NotificationMilestoneEvent`).

## §9 Edge cases
### 9.1 Bộ lọc sai
- Trigger: ngày trống / sai, ngược, > 92 ngày, tìm < 3 ký tự, cỡ trang > 100. Detection: máy chủ kiểm mọi lần. Handling: từ chối với câu của R-14-04-52. Confidence: ✅ (SRS).
### 9.2 Hai người gửi lại cùng dòng
- Trigger: hai phiên bấm Gửi lại cùng dòng / trùng lượt tự thử lại. Detection: khoá ứng dụng theo dòng nguồn (sp_getapplock phiên, chờ 0). Handling: phiên sau nhận «Thông báo đang được xử lý hoặc đã có dòng nối tiếp», không gọi lõi. Confidence: ✅ (R-14-04-40).
### 9.3 Lõi trả SubmissionUnknown
- Trigger: nhà cung cấp quá hạn. Detection: `MessageDeliveryStatus.SubmissionUnknown`. Handling: Failed `KHONG_RO_KET_QUA`, KHÔNG tự thử lại, Gửi lại tay được. Confidence: ✅ DEV CHỐT 2 (lệch R-14-04-58 — xem DEVIATIONS).
### 9.4 EV-23 phát sau rollback
- Trigger: Đóng ngày lỗi. Detection: bên nhận chạy trong request có DbContext còn thay đổi đã rollback. Handling: bên nhận ghi ở SCOPE DI RIÊNG (DbContext riêng) — không bao giờ lưu lại thay đổi của giao dịch hỏng; mọi lỗi chỉ ghi log máy chủ. Confidence: ⚠️ Verify [AI-PROPOSED].
### 9.5 Job nền không có ngữ cảnh khách sạn
- Trigger: BackgroundService chạy ngoài request (H1 chỉ phân giải từ vai trò). Handling: chạy dưới tài khoản dịch vụ cấu hình (`Pms:NotificationScheduler:RunAsUserId` + `RunAsRoleCode`), H1 vẫn kiểm vai trò ở đơn vị của từng khách sạn; chưa cấu hình ⇒ job báo «chưa cấu hình» và không quét. Confidence: ⚠️ Verify (GAP khung).

## §10 Ngoài phạm vi
EV-32, K75 (STUB), gửi theo EV-01/03/09/12/20 và gộp lô (F-14-02 #43 đợt 2), Xuất / Nhập Excel (DEV CHỐT 4).

## §11 CategoryData
Enum: `ENotificationChannel` (đã có), `ENotificationTriggerCode` (đã có, CSDL lưu chuỗi), `ENotificationLogStatus` (MỚI), mã lý do chuỗi `NotificationReasonCodes` (MỚI; 15 mã + 2 mã DEV CHỐT 2 — cần nới CHECK bằng script).

## §12 Screen inventory
| # | Tên | Loại | API |
|---|---|---|---|
| M1 | NotificationLogList | list | SearchPaged, Count, Catalog |
| M2 | NotificationLogDetail | detail-dialog (xl) | GetById |
| M3 | NotificationResendConfirm | confirm (md) | Resend |
| M4 | NotificationResendOther | form-dialog (md) | ResendOther |
| M5 | NotificationSchedulePage | ops-config-page | GetSchedule |
| M6 | NotificationRunNowConfirm | confirm (md) | RunNow |
| M7 | NotificationAlertList | list | SearchAlerts, AlertSummary, MarkSeen |
| M8 | NotificationAlertDetail | detail-dialog (md) | GetAlert |

---
Dev verify: §9.4, §9.5, mã lý do mới (§11). Bước sau: `/analyst Module:NotificationLog`.
