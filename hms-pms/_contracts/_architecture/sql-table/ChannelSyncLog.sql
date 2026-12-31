-- ChannelSyncLog — Nhật ký các lần gọi Hotel Link (MOD-16, M16-F08; A-255). Chỉ THÊM, không sửa; xoá chỉ bằng việc dọn theo hạn lưu (90 ngày).
-- Nguồn: doc/modules/MOD-16_ket-noi-kenh-ban/05_du-lieu.md, 04_F08_*.md; F-16-08. Quy ước chung: A-59, A-60. Enum: EChannelSyncOp, EChannelSyncResult (enums.md). Không khoá ngoại.
-- Một dòng = một LƯỢT việc (không phải một lần gọi HTTP). Lượt tự động thành công mà không có gì để đẩy / không có đơn mới thì KHÔNG ghi (đã có ở ChannelConnectionState), để nhật ký không tràn.
-- RequestPayload / ResponsePayload: dữ liệu gửi nhận đã LƯỢC khoá, mã xác thực và thông tin khách; mỗi cột cắt ở 100.000 ký tự.
CREATE TABLE dbo.ChannelSyncLog (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL,
    Operation                     tinyint         NOT NULL, -- EChannelSyncOp: 1 Push, 2 Receive, 3 Ack, 4 Catalog
    Result                        tinyint         NOT NULL, -- EChannelSyncResult: 1 Success, 2 Failed, 3 Test
    Scope                         nvarchar(200)   NOT NULL, -- khoảng ngày + số loại phòng, hoặc mã đơn kênh
    ItemCount                     int             NOT NULL CONSTRAINT DF_ChannelSyncLog_ItemCount DEFAULT (0), -- số ô, số đơn hoặc số loại phòng
    ErrorCode                     nvarchar(40)    NULL, -- XAC_THUC · TAM_THOI · VINH_VIEN · KHONG_RO
    Message                       nvarchar(500)   NULL,
    RequestPayload                nvarchar(max)   NULL,
    ResponsePayload               nvarchar(max)   NULL,
    DurationMs                    int             NOT NULL CONSTRAINT DF_ChannelSyncLog_DurationMs DEFAULT (0),
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = tự động
    CONSTRAINT PK_ChannelSyncLog PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_ChannelSyncLog_Operation CHECK (Operation IN (1, 2, 3, 4)),
    CONSTRAINT CK_ChannelSyncLog_Result CHECK (Result IN (1, 2, 3)),
    CONSTRAINT CK_ChannelSyncLog_ItemCount CHECK (ItemCount >= 0)
);
CREATE NONCLUSTERED INDEX IX_ChannelSyncLog_HotelId_CreatedDate ON dbo.ChannelSyncLog (HotelId, CreatedDate DESC);
CREATE NONCLUSTERED INDEX IX_ChannelSyncLog_CreatedDate ON dbo.ChannelSyncLog (CreatedDate); -- việc dọn theo hạn lưu
