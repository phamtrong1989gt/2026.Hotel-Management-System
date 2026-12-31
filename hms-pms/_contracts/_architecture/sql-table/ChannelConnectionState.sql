-- ChannelConnectionState — Tình trạng chạy của kết nối kênh bán (MOD-16, BR-M16-128; A-255): kết quả xác thực, lần đẩy / nhận gần nhất, hạn thuê lượt chạy, danh sách loại phòng đã lấy từ Hotel Link.
-- Nguồn: doc/modules/MOD-16_ket-noi-kenh-ban/05_du-lieu.md; F-16-01, F-16-04, F-16-06. Quy ước chung: A-59, A-60. Do HỆ THỐNG ghi (CreatedUser = 0), không có màn sửa. Không khoá ngoại.
-- RoomCatalogJson: mảng [{ code, name }] của lần «Lấy loại phòng» gần nhất (thay bảng ChannelCatalog của SRS). Không có số đã đẩy (ChannelAriState của SRS): job so với số Hotel Link đang giữ lúc đẩy (A-210).
CREATE TABLE dbo.ChannelConnectionState (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL,
    LastAuthAt                    datetime2       NULL,
    LastAuthOk                    bit             NULL, -- NULL = chưa kiểm tra (đổi mã hoặc khoá thì về NULL)
    LastPushAt                    datetime2       NULL, -- lượt đẩy TỰ ĐỘNG gần nhất, kể cả lượt không có gì để đẩy
    LastPushOk                    bit             NULL,
    LastPushCells                 int             NULL,
    LastPushMessage               nvarchar(500)   NULL,
    LastPullAt                    datetime2       NULL, -- lượt kéo ĐẠT gần nhất (tự động, webhook hoặc bấm tay); lượt hỏng không đè
    LastPullOk                    bit             NULL,
    LastPullOrders                int             NULL, -- số đơn / phiên bản MỚI của lượt kéo ĐẠT gần nhất
    LastPullMessage               nvarchar(500)   NULL,
    LastOrderAt                   datetime2       NULL, -- lần gần nhất nhận được đơn hoặc phiên bản mới
    PullRequestedAt               datetime2       NULL, -- webhook xin kéo ngay; lượt kéo bắt đầu sau mốc này thì xoá
    FirstLivePullDone             bit             NOT NULL CONSTRAINT DF_ChannelConnectionState_FirstLivePullDone DEFAULT (0), -- đã kéo lượt đầu theo ngày trả sau khi chuyển Chạy thật
    PushLeaseUntil                datetime2       NULL, -- đang có lượt đẩy; quá mốc thì tự nhả
    PullLeaseUntil                datetime2       NULL,
    RoomCatalogJson               nvarchar(max)   NULL,
    RoomCatalogAt                 datetime2       NULL,
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL,
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_ChannelConnectionState PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_ChannelConnectionState_LastPushCells CHECK (LastPushCells IS NULL OR LastPushCells >= 0),
    CONSTRAINT CK_ChannelConnectionState_LastPullOrders CHECK (LastPullOrders IS NULL OR LastPullOrders >= 0)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_ChannelConnectionState_HotelId ON dbo.ChannelConnectionState (HotelId);
