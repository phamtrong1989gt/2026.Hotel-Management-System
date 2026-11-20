-- CustomerChannelConsent — Đồng ý nhận thông báo theo kênh của khách (MOD-03, M03-F04). Thay hai cờ cũ nhận email và nhận SMS; thêm kênh mới không đổi lược đồ (EP-03, BR-M03-073).
-- Nguồn: doc/modules/MOD-03_khach-hang-doi-tac/05_du-lieu.md và 04_F04_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md). Enum: ENotificationChannel (dùng chung với MOD-14, ở đây chỉ Email và SMS), EConsentSource (enums.md).
-- Khoá chính theo SRS là (CustomerId, Channel) — KHÔNG có cột Id (khác quy ước chung, như bảng nối thuần); duy nhất thêm (HotelId, CustomerId, Channel) theo BR-M03-072. HotelId = HotelId của khách, bất biến (BR-M03-136). Có đủ bốn cột kiểm toán vì bảng có màn hình sửa (05_du-lieu.md).
-- Khách mới có sẵn một dòng mỗi kênh với IsAllowed false (BR-M03-074); kênh chưa có dòng đọc là không đồng ý (BR-M03-075). Ẩn danh hoá xoá mọi dòng của khách và không tạo lại; gộp khách xoá dòng của hồ sơ bị gộp (BR-M03-078): xoá thật, không có cột trạng thái.
-- ◐ CHECK miền của Channel và ConsentSource (quy tắc enum), và CHECK "tắt đồng ý thì nguồn trống" do AI đặt (xem qs-MOD-03): thêm kênh hoặc nguồn mới sẽ phải nới CHECK bằng script migration (CR-02).
CREATE TABLE dbo.CustomerChannelConsent (
    HotelId                       int             NOT NULL, -- bằng HotelId của khách (BR-M03-072); bất biến sau khi tạo
    CustomerId                    int             NOT NULL, -- khách cùng HotelId, chưa ẩn danh hoá (BR-M03-078); không khoá ngoại
    Channel                       tinyint         NOT NULL, -- ENotificationChannel: 0 Email, 1 SMS (BR-M03-073); giá trị mới chỉ thêm ở cuối, không đổi số (CR-02)
    IsAllowed                     bit             NOT NULL CONSTRAINT DF_CustomerChannelConsent_IsAllowed DEFAULT (0), -- false = chưa đồng ý (BR-M03-074)
    ConsentSource                 nvarchar(30)    NULL, -- EConsentSource: HOP_THOAI (hộp thoại M03-F04), FORM_KHACH (ô tick form thêm khách), CHECK_IN (hộp thoại Check-in MOD-06); trống ở dòng mặc định chưa đồng ý, dòng tắt đồng ý và dòng cũ (BR-M03-168, D89)
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_CustomerChannelConsent PRIMARY KEY CLUSTERED (CustomerId, Channel),
    CONSTRAINT CK_CustomerChannelConsent_Channel CHECK (Channel IN (0, 1)),
    CONSTRAINT CK_CustomerChannelConsent_ConsentSource CHECK (ConsentSource IS NULL OR ConsentSource IN (N'HOP_THOAI', N'FORM_KHACH', N'CHECK_IN')),
    CONSTRAINT CK_CustomerChannelConsent_Source_Allowed CHECK (ConsentSource IS NULL OR IsAllowed = 1) -- tắt đồng ý thì nguồn về trống (BR-M03-168)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_CustomerChannelConsent_HotelId_CustomerId_Channel ON dbo.CustomerChannelConsent (HotelId, CustomerId, Channel);
