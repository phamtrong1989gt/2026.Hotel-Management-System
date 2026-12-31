-- ChannelConnection — Cấu hình kết nối kênh bán Hotel Link của MỘT khách sạn (MOD-16, M16-F01; A-255): mã khách sạn trên Hotel Link, khoá, chế độ, mặc định cho đơn, lịch chạy, mã bí mật webhook.
-- Nguồn: doc/modules/MOD-16_ket-noi-kenh-ban/05_du-lieu.md, 04_F01_*.md; F-16-01. Quy ước chung: A-58, A-59, A-60. Enum: EChannelMode (enums.md). Không khoá ngoại.
-- Chỉ NGƯỜI DÙNG ghi bảng này; job ghi ChannelConnectionState (BR-M16-128), nên UpdatedDate chỉ đổi khi người dùng lưu.
-- AuthKeyEnc: MÃ HOÁ bằng cột mã hoá của lõi (AES-256-GCM), không hiện lại ở màn, không vào nhật ký. Tên đăng nhập / mật khẩu API là MỘT cặp chung ở .env máy chủ, KHÔNG nằm ở đây (A-255).
-- Khác SRS có chủ đích (A-255): khoá nằm chung bảng (không có ChannelCredential); không có nhóm nguồn tra giá, đóng bán khi thiếu giá, cách áp, tạm dừng (dùng công tắc Hotel.ChannelSyncEnabled).
CREATE TABLE dbo.ChannelConnection (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- bất biến sau khi tạo
    ProviderCode                  nvarchar(30)    NOT NULL CONSTRAINT DF_ChannelConnection_ProviderCode DEFAULT (N'HOTELLINK'),
    PropertyCode                  nvarchar(100)   NULL, -- mã khách sạn trên Hotel Link (Credential.HotelId)
    AuthKeyEnc                    varbinary(1024) NULL, -- khoá xác thực của khách sạn (Credential.HotelAuthenticationChannelKey), mã hoá
    Mode                          tinyint         NOT NULL CONSTRAINT DF_ChannelConnection_Mode DEFAULT (0), -- EChannelMode: 0 Test (chỉ đọc), 1 Live
    BookingStatusId               int             NULL, -- nguồn đặt phòng mặc định của đơn kênh
    PartnerId                     int             NULL, -- đối tác mặc định của đơn kênh
    PaymentId                     int             NULL, -- hình thức thanh toán mặc định của đơn kênh
    PushEnabled                   bit             NOT NULL CONSTRAINT DF_ChannelConnection_PushEnabled DEFAULT (1),
    PushIntervalMinutes           int             NOT NULL CONSTRAINT DF_ChannelConnection_PushIntervalMinutes DEFAULT (5),
    PushDays                      int             NOT NULL CONSTRAINT DF_ChannelConnection_PushDays DEFAULT (365), -- số đêm đẩy trước, tính từ ngày hệ thống
    PullEnabled                   bit             NOT NULL CONSTRAINT DF_ChannelConnection_PullEnabled DEFAULT (1),
    PullIntervalMinutes           int             NOT NULL CONSTRAINT DF_ChannelConnection_PullIntervalMinutes DEFAULT (1),
    PullLookbackDays              int             NOT NULL CONSTRAINT DF_ChannelConnection_PullLookbackDays DEFAULT (3),
    WebhookKey                    nvarchar(64)    NOT NULL, -- mã bí mật trong địa chỉ webhook, sinh ngẫu nhiên khi tạo dòng; chỉ người được sửa cấu hình thấy
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_ChannelConnection PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_ChannelConnection_PropertyCode CHECK (PropertyCode IS NULL OR (LEN(PropertyCode) > 0 AND PropertyCode = LTRIM(RTRIM(PropertyCode)))),
    CONSTRAINT CK_ChannelConnection_WebhookKey CHECK (LEN(WebhookKey) >= 32),
    CONSTRAINT CK_ChannelConnection_Mode CHECK (Mode IN (0, 1)),
    CONSTRAINT CK_ChannelConnection_PushIntervalMinutes CHECK (PushIntervalMinutes BETWEEN 1 AND 1440),
    CONSTRAINT CK_ChannelConnection_PushDays CHECK (PushDays BETWEEN 1 AND 720),
    CONSTRAINT CK_ChannelConnection_PullIntervalMinutes CHECK (PullIntervalMinutes BETWEEN 1 AND 1440),
    CONSTRAINT CK_ChannelConnection_PullLookbackDays CHECK (PullLookbackDays BETWEEN 1 AND 30)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_ChannelConnection_HotelId ON dbo.ChannelConnection (HotelId);
CREATE UNIQUE NONCLUSTERED INDEX UX_ChannelConnection_WebhookKey ON dbo.ChannelConnection (WebhookKey);
