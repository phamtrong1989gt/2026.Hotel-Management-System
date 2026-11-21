-- NotificationTemplate — Mẫu thông báo (MOD-14, M14-F01): mỗi mẫu gắn MỘT loại thông báo (TriggerCode) và MỘT kênh (Channel); Subject / BodyTemplate có biến {{Tên}} (BR-M14-013).
-- Nguồn: doc/modules/MOD-14_thong-bao-tu-dong/05_du-lieu.md và 04_F01_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60, A-64 (decisions.md). Enum: ENotificationChannel (dùng chung MOD-03), ENotificationTriggerCode (enums.md).
-- HotelId trống = mẫu CHUNG cho mọi khách sạn, có giá trị = mẫu riêng (BR-M14-001), bất biến sau khi tạo. Duy nhất (HotelId, Code), vĩnh viễn, tính cả mẫu không hoạt động (BR-M14-008): SQL Server coi các NULL bằng nhau trong chỉ mục duy nhất nên "mẫu chung là một phạm vi" đúng ý SRS.
-- Xoá thật khi không hoạt động và chưa được tham chiếu (BR-M14-015): máy chủ kiểm bằng DC-12, không đặt ở DB. Bộ 17 mẫu chung mặc định (05_du-lieu.md) do hàm khởi tạo của máy chủ tạo khi nhận EV-18 (BR-M14-019, LF-M14-12) — KHÔNG có INSERT ở tệp này (A-64; xem qs-MOD-14).
-- ◐ [CẦN XÁC NHẬN] Do AI đặt (xem qs-MOD-14): độ dài TriggerCode 50; CK miền TriggerCode; CK cặp (TriggerCode, Channel) theo bảng danh mục loại thông báo; CK Subject theo kênh; KHÔNG đặt CK độ dài BodyTemplate theo kênh vì OQ-M14-012 còn mở; chỉ mục thường IX_NotificationTemplate_HotelId_TriggerCode_Channel.
CREATE TABLE dbo.NotificationTemplate (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NULL,     -- trống = mẫu chung (BR-M14-001); không khoá ngoại, bất biến sau khi tạo
    Code                          nvarchar(50)    NOT NULL, -- chữ hoa A-Z, số, gạch dưới (máy chủ chuẩn hoá, BR-M14-106); không đổi sau khi tạo (hàm khởi tạo tìm mẫu theo Code, BR-M14-019)
    Name                          nvarchar(200)   NOT NULL, -- KHÔNG duy nhất (BR-M14-009)
    TriggerCode                   nvarchar(50)    NOT NULL, -- ENotificationTriggerCode: một trong 14 loại thông báo (BR-M14-005); không đổi sau khi tạo (BR-M14-010)
    Channel                       tinyint         NOT NULL, -- ENotificationChannel: 0 Email, 1 SMS, 2 Internal; phải thuộc kênh cho phép của TriggerCode (BR-M14-010); không đổi sau khi tạo
    Subject                       nvarchar(200)   NULL,     -- một dòng, không ký tự điều khiển; bắt buộc khi Email hoặc Internal, luôn trống (NULL) khi SMS (BR-M14-011)
    BodyTemplate                  nvarchar(max)   NOT NULL, -- văn bản thuần; tối đa 20000 ký tự Email / 500 SMS / 2000 Internal (BR-M14-012, máy chủ kiểm, OQ-M14-012 còn mở)
    IsActive                      bit             NOT NULL CONSTRAINT DF_NotificationTemplate_IsActive DEFAULT (1), -- BR-M14-014
    RowVersion                    rowversion      NOT NULL, -- kiểm sửa đồng thời (BR-M14-106 điểm e); cột nội bộ, không công bố qua khung nhìn (hợp đồng 0.4.41)
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59); hàm khởi tạo ghi 0 (BR-M14-110)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_NotificationTemplate PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_NotificationTemplate_Code CHECK (LEN(Code) > 0 AND Code = LTRIM(RTRIM(Code))),
    CONSTRAINT CK_NotificationTemplate_Name CHECK (LEN(Name) > 0 AND Name = LTRIM(RTRIM(Name))),
    CONSTRAINT CK_NotificationTemplate_TriggerCode CHECK (TriggerCode IN (N'EV-01', N'CHECKIN_REMINDER', N'EV-03', N'CHECKOUT_REMINDER', N'EV-12', N'EV-09', N'BIRTHDAY_GREETING', N'EV-13', N'EV-23', N'EV-20', N'EV-14', N'HOLD_UNTIL', N'EV-10', N'EV-32')),
    CONSTRAINT CK_NotificationTemplate_Channel CHECK (Channel IN (0, 1, 2)),
    -- Kênh cho phép của từng TriggerCode (bảng danh mục ở 01_quy-tac-chung.md, BR-M14-010): EV-12, EV-20 chỉ Email; sáu loại vận hành chỉ Internal; còn lại Email hoặc SMS
    CONSTRAINT CK_NotificationTemplate_TriggerCode_Channel CHECK (
        (TriggerCode IN (N'EV-01', N'CHECKIN_REMINDER', N'EV-03', N'CHECKOUT_REMINDER', N'EV-09', N'BIRTHDAY_GREETING') AND Channel IN (0, 1))
        OR (TriggerCode IN (N'EV-12', N'EV-20') AND Channel = 0)
        OR (TriggerCode IN (N'EV-13', N'EV-23', N'EV-14', N'HOLD_UNTIL', N'EV-10', N'EV-32') AND Channel = 2)
    ),
    CONSTRAINT CK_NotificationTemplate_Subject CHECK ((Channel = 1 AND Subject IS NULL) OR (Channel IN (0, 2) AND Subject IS NOT NULL AND LEN(Subject) > 0)),
    CONSTRAINT CK_NotificationTemplate_BodyTemplate CHECK (LEN(BodyTemplate) > 0)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_NotificationTemplate_HotelId_Code ON dbo.NotificationTemplate (HotelId, Code);
CREATE NONCLUSTERED INDEX IX_NotificationTemplate_HotelId_TriggerCode_Channel ON dbo.NotificationTemplate (HotelId, TriggerCode, Channel);
