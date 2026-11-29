-- NotificationHotelSetting — Tham số gửi thông báo của khách sạn (MOD-14, M14-F03-SETTING_EDIT; CF-13, CF-22, CF-26): ngưỡng gộp đơn đoàn, thử lại, chờ gộp lô, thời gian chờ nhà cung cấp, chu kỳ quét, hạn lưu địa chỉ nhận, cờ gửi thông báo đơn kênh bán.
-- Nguồn: doc/modules/MOD-14_thong-bao-tu-dong/05_du-lieu.md, 04_F03_*.md (bảng Trường dữ liệu, BR-M14-083) và mục 2.3 hợp đồng 0.4.41. Quy ước chung: A-58, A-59, A-60, A-64 (decisions.md). Không có enum. Duy nhất HotelId: mỗi khách sạn tối đa MỘT dòng; thiếu dòng thì máy chủ dùng mặc định (CR-07).
-- Mọi cột tham số BẮT BUỘC và có DEFAULT theo SRS ("luôn có giá trị", kể cả AddressRetentionDays: dòng cũ trống đọc là 3650 là chuyện của dữ liệu cũ, bảng mới NOT NULL). Không có cột Status: SRS không có (khác Hotel).
-- ◐ [CẦN XÁC NHẬN] Do AI đặt (xem qs-MOD-14): CK khoảng của chín tham số số nguyên (khoảng đã chốt, OQ-M14-016 đã đóng — khác cách MOD-02 ở A-62 điểm 1 vì khoảng của Hotel còn [CẦN XÁC NHẬN]) và CK chéo RetryCount × (RetryIntervalMinutes + ScanIntervalMinutes) ≤ RetryWindowHours × 60 (BR-M14-083). Kiểm chéo cảnh báo của BR-M14-103 (ScanIntervalMinutes so với LeadOffset) cần bảng khác nên máy chủ kiểm.
CREATE TABLE dbo.NotificationHotelSetting (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bắt buộc, bất biến sau khi tạo; không khoá ngoại
    GroupThreshold                int             NOT NULL CONSTRAINT DF_NotificationHotelSetting_GroupThreshold DEFAULT (5), -- CF-13: 2..500 phòng-đơn; ngưỡng gộp Check-in đơn đoàn thành một thông báo cho người đặt
    RetryCount                    int             NOT NULL CONSTRAINT DF_NotificationHotelSetting_RetryCount DEFAULT (3), -- CF-22: 0..10; 0 = không tự thử lại
    RetryIntervalMinutes          int             NOT NULL CONSTRAINT DF_NotificationHotelSetting_RetryIntervalMinutes DEFAULT (15), -- CF-22: 1..1440 phút
    RetryWindowHours              int             NOT NULL CONSTRAINT DF_NotificationHotelSetting_RetryWindowHours DEFAULT (24), -- CF-22: 1..168 giờ; tuổi tối đa của chuỗi thử lại tính từ lần gửi đầu
    BatchWaitRetryCount           int             NOT NULL CONSTRAINT DF_NotificationHotelSetting_BatchWaitRetryCount DEFAULT (5), -- CF-22: 1..20; số lần giao lại EV-26 khi dòng đệm chưa đủ
    BatchWaitMinutes              int             NOT NULL CONSTRAINT DF_NotificationHotelSetting_BatchWaitMinutes DEFAULT (2), -- CF-22: 1..60 phút; giãn cách giữa các lần giao lại đó
    ProviderTimeoutSeconds        int             NOT NULL CONSTRAINT DF_NotificationHotelSetting_ProviderTimeoutSeconds DEFAULT (30), -- CF-22: 5..120 giây; KHÔNG dùng từ A-101 (gửi qua lõi), không hiện ở màn
    ScanIntervalMinutes           int             NOT NULL CONSTRAINT DF_NotificationHotelSetting_ScanIntervalMinutes DEFAULT (15), -- CF-22: 5..60 phút; chu kỳ quét của tác vụ theo lịch
    AddressRetentionDays          int             NOT NULL CONSTRAINT DF_NotificationHotelSetting_AddressRetentionDays DEFAULT (3650), -- CF-26: 90..3650 ngày; hạn lưu địa chỉ nhận trong nhật ký gửi (BR-M14-090)
    SendChannelOrderNotices       bit             NOT NULL CONSTRAINT DF_NotificationHotelSetting_SendChannelOrderNotices DEFAULT (0), -- BR-M14-105: Tắt thì không gửi thông báo giao dịch cho đơn kênh bán (có OnlineCode)
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_NotificationHotelSetting PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_NotificationHotelSetting_GroupThreshold CHECK (GroupThreshold BETWEEN 2 AND 500),
    CONSTRAINT CK_NotificationHotelSetting_RetryCount CHECK (RetryCount BETWEEN 0 AND 10),
    CONSTRAINT CK_NotificationHotelSetting_RetryIntervalMinutes CHECK (RetryIntervalMinutes BETWEEN 1 AND 1440),
    CONSTRAINT CK_NotificationHotelSetting_RetryWindowHours CHECK (RetryWindowHours BETWEEN 1 AND 168),
    CONSTRAINT CK_NotificationHotelSetting_BatchWaitRetryCount CHECK (BatchWaitRetryCount BETWEEN 1 AND 20),
    CONSTRAINT CK_NotificationHotelSetting_BatchWaitMinutes CHECK (BatchWaitMinutes BETWEEN 1 AND 60),
    CONSTRAINT CK_NotificationHotelSetting_ProviderTimeoutSeconds CHECK (ProviderTimeoutSeconds BETWEEN 5 AND 120),
    CONSTRAINT CK_NotificationHotelSetting_ScanIntervalMinutes CHECK (ScanIntervalMinutes BETWEEN 5 AND 60),
    CONSTRAINT CK_NotificationHotelSetting_AddressRetentionDays CHECK (AddressRetentionDays BETWEEN 90 AND 3650),
    -- Kiểm chéo chặn lưu của BR-M14-083: mỗi lần thử lại chỉ chạy ở lượt quét đầu sau giãn cách nên tính thêm một chu kỳ quét (D91)
    CONSTRAINT CK_NotificationHotelSetting_RetryWindow CHECK (RetryCount * (RetryIntervalMinutes + ScanIntervalMinutes) <= RetryWindowHours * 60)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_NotificationHotelSetting_HotelId ON dbo.NotificationHotelSetting (HotelId);
