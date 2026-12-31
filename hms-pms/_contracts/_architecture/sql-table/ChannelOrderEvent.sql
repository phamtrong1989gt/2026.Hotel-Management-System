-- ChannelOrderEvent — Lịch sử xử lý của một đơn kênh (MOD-16; A-255): nhận, áp, vướng, thử lại, báo đã nhận, xử lý tay, bỏ qua. Chỉ THÊM.
-- Nguồn: F-16-06, F-16-07 (khối «Lịch sử xử lý» của hộp chi tiết). Quy ước chung: A-59, A-60. Không khoá ngoại. Không chứa tên, điện thoại, email của khách (BR-M16-021).
CREATE TABLE dbo.ChannelOrderEvent (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL,
    ChannelOrderId                int             NOT NULL,
    Action                        nvarchar(40)    NOT NULL, -- RECEIVED · APPLIED · NEED_ACTION · FAILED · RETRY · OVERBOOK · HANDLED · IGNORED · ACKED · SUPERSEDED
    Note                          nvarchar(500)   NULL, -- kết quả hoặc lý do người dùng nhập
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống
    CONSTRAINT PK_ChannelOrderEvent PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_ChannelOrderEvent_Action CHECK (LEN(Action) > 0)
);
CREATE NONCLUSTERED INDEX IX_ChannelOrderEvent_ChannelOrderId ON dbo.ChannelOrderEvent (ChannelOrderId, CreatedDate);
