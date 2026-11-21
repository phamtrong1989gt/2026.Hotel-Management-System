-- NotificationProviderConfig — Cấu hình nhà cung cấp gửi thông báo của một khách sạn theo kênh Email hoặc SMS (MOD-14, M14-F03). Kênh Internal không gửi ra ngoài nên không có cấu hình (BR-M14-040).
-- Nguồn: doc/modules/MOD-14_thong-bao-tu-dong/05_du-lieu.md và 04_F03_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60, A-64 (decisions.md). Enum: ENotificationChannel (ở đây chỉ 0 Email và 1 SMS).
-- Tối đa MỘT dòng IsActive = 1 cho mỗi (HotelId, Channel) (BR-M14-043): chỉ mục duy nhất LỌC theo IsActive — ngoại lệ có chủ đích của quy ước "không lọc" ở A-60 vì SRS đòi đúng ràng buộc này (số cấu hình không hoạt động không giới hạn). ApiSecret lưu NGUYÊN VĂN, không mã hoá, không công bố qua khung nhìn (D90, BR-M14-042, BR-M14-111).
-- ◐ [CẦN XÁC NHẬN] Do AI đặt (xem qs-MOD-14): độ dài ProviderCode 50 (SRS ghi "từ 1 đến 50 ký tự"); CK ProviderCode đã cắt khoảng trắng; CK "SMS thì FromAddress trống"; KHÔNG đặt CK dạng JSON của ExtraSettings, dạng ApiEndpoint, ký tự của ProviderCode (máy chủ kiểm, BR-M14-107); chỉ mục thường IX_NotificationProviderConfig_HotelId_Channel.
CREATE TABLE dbo.NotificationProviderConfig (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bắt buộc, bất biến sau khi tạo (BR-M14-040); không khoá ngoại
    Channel                       tinyint         NOT NULL, -- ENotificationChannel: 0 Email, 1 SMS (không có Internal); không đổi sau khi tạo
    ProviderCode                  nvarchar(50)    NOT NULL, -- chuỗi tự do KHÔNG phải enum; máy chủ cắt khoảng trắng, đổi chữ hoa, chỉ A-Z, 0-9, gạch dưới (BR-M14-041, BR-M14-107); mỗi mã ứng với một bộ chuyển đổi (SMTP, SENDGRID, ESMS, SPEEDSMS gợi ý)
    ApiEndpoint                   nvarchar(500)   NULL,     -- https://… hoặc máy-chủ[:cổng] theo dạng bộ chuyển đổi khai (BR-M14-107 điểm b)
    ApiUsername                   nvarchar(200)   NULL,
    ApiSecret                     nvarchar(500)   NULL,     -- nguyên văn, không mã hoá, không che (D90); trống khi sửa = xoá khoá (BR-M14-111)
    SenderName                    nvarchar(100)   NULL,     -- tên hiển thị người gửi email hoặc tên thương hiệu SMS (BR-M14-044)
    FromAddress                   nvarchar(200)   NULL,     -- địa chỉ gửi đi của Email; bắt buộc khi Email (máy chủ kiểm, cột trống được theo 05_du-lieu.md), trống khi SMS (BR-M14-107); cột nội bộ, không công bố qua khung nhìn
    ExtraSettings                 nvarchar(2000)  NULL,     -- JSON: cổng, tên thương hiệu SMS, chế độ bảo mật kết nối (BR-M14-107); cột nội bộ, không công bố qua khung nhìn
    IsActive                      bit             NOT NULL CONSTRAINT DF_NotificationProviderConfig_IsActive DEFAULT (1), -- BR-M14-043
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_NotificationProviderConfig PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_NotificationProviderConfig_Channel CHECK (Channel IN (0, 1)),
    CONSTRAINT CK_NotificationProviderConfig_ProviderCode CHECK (LEN(ProviderCode) > 0 AND ProviderCode = LTRIM(RTRIM(ProviderCode))),
    CONSTRAINT CK_NotificationProviderConfig_FromAddress CHECK (Channel = 0 OR FromAddress IS NULL) -- SMS thì FromAddress trống (BR-M14-107 điểm c)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_NotificationProviderConfig_HotelId_Channel_Active ON dbo.NotificationProviderConfig (HotelId, Channel) WHERE IsActive = 1;
CREATE NONCLUSTERED INDEX IX_NotificationProviderConfig_HotelId_Channel ON dbo.NotificationProviderConfig (HotelId, Channel);
