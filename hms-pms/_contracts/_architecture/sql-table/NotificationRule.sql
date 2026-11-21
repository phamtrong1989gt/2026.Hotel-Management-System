-- NotificationRule — Quy tắc thông báo (MOD-14, M14-F02): cho (loại thông báo, kênh) chọn mẫu và, với bốn loại mốc, số nhắc trước (LeadOffset) và giờ gửi (SendAtTime). Thay enum loại sự kiện và hằng số mốc nhắc cũ (EP-03, mục 2.3 hợp đồng).
-- Nguồn: doc/modules/MOD-14_thong-bao-tu-dong/05_du-lieu.md và 04_F02_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60, A-64 (decisions.md). Enum: ENotificationChannel, ENotificationTriggerCode (enums.md).
-- HotelId trống = quy tắc CHUNG, có giá trị = quy tắc riêng của khách sạn (BR-M14-001). Duy nhất (HotelId, TriggerCode, Channel) kể cả khi Channel trống, vĩnh viễn, tính cả quy tắc không hoạt động (BR-M14-020): các NULL bằng nhau trong chỉ mục duy nhất của SQL Server nên đúng ý SRS.
-- Dòng ĐĂNG KÝ LOẠI MỐC CỦA MODULE KHÁC (BR-M14-068): TriggerCode là chuỗi loại mốc đó, Channel và TemplateId trống, nên CK miền TriggerCode KHÔNG đặt ở bảng này (chỉ ép luật cho 14 loại của MOD-14). Bộ 17 quy tắc chung mặc định do hàm khởi tạo tạo khi nhận EV-18 (BR-M14-019) — KHÔNG có INSERT ở tệp này (A-64; xem qs-MOD-14), vì mỗi quy tắc cần Id của mẫu ở bảng khác.
-- ◐ [CẦN XÁC NHẬN] Do AI đặt (xem qs-MOD-14): độ dài TriggerCode 50; CK LeadOffset / SendAtTime theo loại; CK Channel và TemplateId cùng có hoặc cùng trống; CK cặp (TriggerCode, Channel); chỉ mục thường IX_NotificationRule_TemplateId (DC-12). Cùng HotelId / TriggerCode / Channel của mẫu (BR-M14-022) cần bảng khác nên máy chủ kiểm.
CREATE TABLE dbo.NotificationRule (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NULL,     -- trống = quy tắc chung (BR-M14-001); không khoá ngoại, bất biến sau khi tạo
    TriggerCode                   nvarchar(50)    NOT NULL, -- ENotificationTriggerCode (14 loại) hoặc loại mốc của module khác (BR-M14-068); không đổi sau khi tạo (BR-M14-020)
    Channel                       tinyint         NULL,     -- ENotificationChannel: 0 Email, 1 SMS, 2 Internal; trống chỉ ở dòng đăng ký loại mốc của module khác (BR-M14-020, BR-M14-068); không đổi sau khi tạo
    TemplateId                    int             NULL,     -- NotificationTemplate.Id (mẫu hoạt động, cùng TriggerCode và Channel, HotelId trống hoặc cùng HotelId — máy chủ kiểm, BR-M14-022); trống chỉ ở dòng đăng ký của module khác; không khoá ngoại
    LeadOffset                    int             NULL,     -- số nhắc trước: CHECKIN_REMINDER, BIRTHDAY_GREETING 0..30 ngày; CHECKOUT_REMINDER 15..720 phút; HOLD_UNTIL 15..1440 phút; trống với loại khác (BR-M14-023)
    SendAtTime                    time(0)         NULL,     -- giờ gửi HH:mm UTC+7: bắt buộc với CHECKIN_REMINDER và BIRTHDAY_GREETING, trống với loại khác của MOD-14 (BR-M14-024)
    IsActive                      bit             NOT NULL CONSTRAINT DF_NotificationRule_IsActive DEFAULT (1), -- BR-M14-020
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59); hàm khởi tạo ghi 0 (BR-M14-110)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_NotificationRule PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_NotificationRule_TriggerCode CHECK (LEN(TriggerCode) > 0 AND TriggerCode = LTRIM(RTRIM(TriggerCode))),
    CONSTRAINT CK_NotificationRule_Channel CHECK (Channel IS NULL OR Channel IN (0, 1, 2)),
    -- Channel và TemplateId cùng có hoặc cùng trống; 14 loại của MOD-14 luôn có cả hai (BR-M14-020, BR-M14-068)
    CONSTRAINT CK_NotificationRule_Channel_TemplateId CHECK (
        (Channel IS NOT NULL AND TemplateId IS NOT NULL)
        OR (Channel IS NULL AND TemplateId IS NULL AND TriggerCode NOT IN (N'EV-01', N'CHECKIN_REMINDER', N'EV-03', N'CHECKOUT_REMINDER', N'EV-12', N'EV-09', N'BIRTHDAY_GREETING', N'EV-13', N'EV-23', N'EV-20', N'EV-14', N'HOLD_UNTIL', N'EV-10', N'EV-32'))
    ),
    -- Kênh cho phép của từng TriggerCode (bảng danh mục ở 01_quy-tac-chung.md, BR-M14-021): EV-12, EV-20 chỉ Email; sáu loại vận hành chỉ Internal; còn lại Email hoặc SMS; loại mốc của module khác không ép
    CONSTRAINT CK_NotificationRule_TriggerCode_Channel CHECK (
        (TriggerCode IN (N'EV-01', N'CHECKIN_REMINDER', N'EV-03', N'CHECKOUT_REMINDER', N'EV-09', N'BIRTHDAY_GREETING') AND Channel IN (0, 1))
        OR (TriggerCode IN (N'EV-12', N'EV-20') AND Channel = 0)
        OR (TriggerCode IN (N'EV-13', N'EV-23', N'EV-14', N'HOLD_UNTIL', N'EV-10', N'EV-32') AND Channel = 2)
        OR TriggerCode NOT IN (N'EV-01', N'CHECKIN_REMINDER', N'EV-03', N'CHECKOUT_REMINDER', N'EV-12', N'EV-09', N'BIRTHDAY_GREETING', N'EV-13', N'EV-23', N'EV-20', N'EV-14', N'HOLD_UNTIL', N'EV-10', N'EV-32')
    ),
    -- LeadOffset: bắt buộc và đúng khoảng với bốn loại mốc; trống với mười loại EV-nn; loại mốc của module khác không ép (BR-M14-023, BR-M14-068)
    CONSTRAINT CK_NotificationRule_LeadOffset CHECK (
        CASE
            WHEN TriggerCode IN (N'CHECKIN_REMINDER', N'BIRTHDAY_GREETING') THEN IIF(LeadOffset BETWEEN 0 AND 30, 1, 0)
            WHEN TriggerCode = N'CHECKOUT_REMINDER' THEN IIF(LeadOffset BETWEEN 15 AND 720, 1, 0)
            WHEN TriggerCode = N'HOLD_UNTIL' THEN IIF(LeadOffset BETWEEN 15 AND 1440, 1, 0)
            WHEN TriggerCode IN (N'EV-01', N'EV-03', N'EV-12', N'EV-09', N'EV-13', N'EV-23', N'EV-20', N'EV-14', N'EV-10', N'EV-32') THEN IIF(LeadOffset IS NULL, 1, 0)
            ELSE 1
        END = 1
    ),
    -- SendAtTime: bắt buộc với CHECKIN_REMINDER và BIRTHDAY_GREETING; trống với mười hai loại còn lại của MOD-14; giờ phút, giây luôn 0 (BR-M14-024)
    CONSTRAINT CK_NotificationRule_SendAtTime CHECK (
        CASE
            WHEN TriggerCode IN (N'CHECKIN_REMINDER', N'BIRTHDAY_GREETING') THEN IIF(SendAtTime IS NOT NULL AND DATEPART(SECOND, SendAtTime) = 0, 1, 0)
            WHEN TriggerCode IN (N'EV-01', N'EV-03', N'CHECKOUT_REMINDER', N'EV-12', N'EV-09', N'EV-13', N'EV-23', N'EV-20', N'EV-14', N'HOLD_UNTIL', N'EV-10', N'EV-32') THEN IIF(SendAtTime IS NULL, 1, 0)
            ELSE 1
        END = 1
    )
);
CREATE UNIQUE NONCLUSTERED INDEX UX_NotificationRule_HotelId_TriggerCode_Channel ON dbo.NotificationRule (HotelId, TriggerCode, Channel);
CREATE NONCLUSTERED INDEX IX_NotificationRule_TemplateId ON dbo.NotificationRule (TemplateId);
