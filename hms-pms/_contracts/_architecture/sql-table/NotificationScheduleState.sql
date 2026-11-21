-- NotificationScheduleState — Trạng thái quét của tác vụ theo lịch (MOD-14, M14-F05): mỗi (khách sạn, loại mốc) MỘT dòng ghi lần quét gần nhất để quản lý xem tác vụ có chạy và có lỗi không.
-- Nguồn: doc/modules/MOD-14_thong-bao-tu-dong/05_du-lieu.md và 04_F05_*.md (bảng Trường dữ liệu, BR-M14-061, BR-M14-069, BR-M14-114). Quy ước chung: A-58, A-59, A-60, A-64 (decisions.md). Enum: ENotificationTriggerCode (chỉ bốn loại mốc).
-- Duy nhất (HotelId, TriggerCode), tạo ở lần quét đầu của khách sạn. KHÔNG có cột audit và KHÔNG có Status (bảng trạng thái hệ thống tự quản, ghi đè được, không phải nhật ký). BusinessDate, ClockNow, ActiveRuleCount của F05 là cột TÍNH RA, không lưu.
-- ◐ [CẦN XÁC NHẬN] Do AI đặt (xem qs-MOD-14): độ dài TriggerCode 50; CK miền bốn loại mốc; CK "HOLD_UNTIL thì DaySkipSince trống" (BR-M14-114).
CREATE TABLE dbo.NotificationScheduleState (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bắt buộc, bất biến; không khoá ngoại
    TriggerCode                   nvarchar(50)    NOT NULL, -- ENotificationTriggerCode, chỉ CHECKIN_REMINDER, CHECKOUT_REMINDER, BIRTHDAY_GREETING, HOLD_UNTIL (BR-M14-069)
    LastScanAt                    datetime2       NULL,     -- giờ UTC+7 của lần quét gần nhất; trống khi chưa quét lần nào
    LastCandidateCount            int             NULL,     -- số ứng viên tìm được ở lần quét gần nhất
    LastEmittedCount              int             NULL,     -- số EV-17 đã phát ở lần quét gần nhất
    LastError                     nvarchar(1000)  NULL,     -- trống nếu lần quét gần nhất không lỗi (BR-M14-061, BR-M14-069, BR-M14-103)
    DaySkipSince                  datetime2       NULL,     -- giờ UTC+7 của lần quét đầu tiên trong chuỗi liên tiếp bị bỏ ba loại mốc theo ngày hệ thống vì chưa đóng ngày; trống khi lần quét gần nhất không bị bỏ; HOLD_UNTIL luôn trống (BR-M14-114)
    CONSTRAINT PK_NotificationScheduleState PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_NotificationScheduleState_TriggerCode CHECK (TriggerCode IN (N'CHECKIN_REMINDER', N'CHECKOUT_REMINDER', N'BIRTHDAY_GREETING', N'HOLD_UNTIL')),
    CONSTRAINT CK_NotificationScheduleState_DaySkipSince CHECK (TriggerCode <> N'HOLD_UNTIL' OR DaySkipSince IS NULL)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_NotificationScheduleState_HotelId_TriggerCode ON dbo.NotificationScheduleState (HotelId, TriggerCode);
