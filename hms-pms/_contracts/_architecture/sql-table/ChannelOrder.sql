-- ChannelOrder — Hộp thư đơn nhận từ Hotel Link (MOD-16, M16-F06, M16-F07; A-255). Một dòng = MỘT PHIÊN BẢN của một đơn kênh (mới / sửa / huỷ).
-- Nguồn: doc/modules/MOD-16_ket-noi-kenh-ban/05_du-lieu.md, 04_F06_*.md, 04_F07_*.md; F-16-06, F-16-07. Quy ước chung: A-59, A-60. Enum: EChannelOrderStatus, EChannelNotificationType, EChannelReceivedVia, EChannelAckState. Không khoá ngoại.
-- Chống trùng: (HotelId, ChannelOrderCode, VersionHash) duy nhất. VersionHash = SHA-256 của loại thông báo + nội dung đã chuẩn hoá (Hotel Link không có số phiên bản, BR-M16-085).
-- Khác SRS có chủ đích (A-255): MỘT bảng, các dòng phòng / đêm / dịch vụ thêm nằm trong Content (JSON đã chuẩn hoá, có lược đồ trong mã); không có bảng con ChannelInboxRoom / Night / Extra.
-- Dữ liệu cá nhân: GuestName và phần khách trong Content được làm trống sau 30 ngày kể từ ngày trả phòng (BR-M16-021), đánh dấu PersonalDataClearedAt.
CREATE TABLE dbo.ChannelOrder (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL,
    ChannelOrderCode              nvarchar(100)   NOT NULL, -- BookingId của Hotel Link; bằng Reservation.OnlineCode của đặt phòng đã áp
    OtaReference                  nvarchar(100)   NULL, -- mã đơn trên trang bán (ExtBookingRef)
    SourceName                    nvarchar(100)   NULL, -- tên trang bán (Booking.com, Agoda…)
    NotificationType              tinyint         NOT NULL, -- EChannelNotificationType: 1 New, 2 Modified, 3 Cancelled
    VersionHash                   char(64)        NOT NULL,
    Status                        tinyint         NOT NULL CONSTRAINT DF_ChannelOrder_Status DEFAULT (0), -- EChannelOrderStatus: 0 Pending, 1 Applied, 2 NeedAction, 3 Failed, 4 Handled, 5 TestOnly, 6 Ignored, 7 Superseded
    ReasonCode                    nvarchar(40)    NULL,
    ReasonMessage                 nvarchar(500)   NULL,
    Attempts                      int             NOT NULL CONSTRAINT DF_ChannelOrder_Attempts DEFAULT (0),
    NextAttemptAt                 datetime2       NULL,
    GuestName                     nvarchar(200)   NULL,
    ArrivalDate                   date            NOT NULL,
    DepartureDate                 date            NOT NULL,
    RoomCount                     int             NOT NULL,
    RoomsText                     nvarchar(500)   NULL, -- «Superior Twin, 2 Standard Double» để hiện và tìm ở danh sách
    TotalAmount                   decimal(18, 2)  NOT NULL CONSTRAINT DF_ChannelOrder_TotalAmount DEFAULT (0), -- theo tiền tệ của kênh, chỉ tham khảo
    CurrencyCode                  nvarchar(10)    NOT NULL CONSTRAINT DF_ChannelOrder_CurrencyCode DEFAULT (N'VND'),
    Content                       nvarchar(max)   NOT NULL, -- JSON chuẩn hoá: khách, dòng phòng, giá từng đêm, tiền tham khảo, dịch vụ thêm, ghi chú
    ReceivedAt                    datetime2       NOT NULL,
    ReceivedVia                   tinyint         NOT NULL, -- EChannelReceivedVia: 1 Webhook, 2 Schedule, 3 Manual
    AckState                      tinyint         NOT NULL CONSTRAINT DF_ChannelOrder_AckState DEFAULT (0), -- EChannelAckState: 0 Waiting, 1 Acked, 2 NotNeeded
    AckedAt                       datetime2       NULL,
    ReservationId                 int             NULL, -- đặt phòng đã tạo / sửa / huỷ, hoặc đặt phòng nhân viên chọn khi xử lý tay
    AppliedAt                     datetime2       NULL,
    PersonalDataClearedAt         datetime2       NULL,
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL,
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_ChannelOrder PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_ChannelOrder_ChannelOrderCode CHECK (LEN(ChannelOrderCode) > 0 AND ChannelOrderCode = LTRIM(RTRIM(ChannelOrderCode))),
    CONSTRAINT CK_ChannelOrder_NotificationType CHECK (NotificationType IN (1, 2, 3)),
    CONSTRAINT CK_ChannelOrder_Status CHECK (Status BETWEEN 0 AND 7),
    CONSTRAINT CK_ChannelOrder_ReceivedVia CHECK (ReceivedVia IN (1, 2, 3)),
    CONSTRAINT CK_ChannelOrder_AckState CHECK (AckState IN (0, 1, 2)),
    CONSTRAINT CK_ChannelOrder_Dates CHECK (DepartureDate >= ArrivalDate),
    CONSTRAINT CK_ChannelOrder_RoomCount CHECK (RoomCount >= 0)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_ChannelOrder_HotelId_Code_Version ON dbo.ChannelOrder (HotelId, ChannelOrderCode, VersionHash);
CREATE NONCLUSTERED INDEX IX_ChannelOrder_HotelId_Status_NextAttemptAt ON dbo.ChannelOrder (HotelId, Status, NextAttemptAt);
CREATE NONCLUSTERED INDEX IX_ChannelOrder_HotelId_ReceivedAt ON dbo.ChannelOrder (HotelId, ReceivedAt DESC);
