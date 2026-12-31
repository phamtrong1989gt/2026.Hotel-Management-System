-- ChannelRoomMap — Ghép một loại phòng của PMS với một loại phòng trên Hotel Link và số phòng giữ lại không bán trên kênh (MOD-16, M16-F02; A-255).
-- Nguồn: doc/modules/MOD-16_ket-noi-kenh-ban/05_du-lieu.md, 04_F02_*.md; F-16-02. Quy ước chung: A-59, A-60. Không khoá ngoại.
-- Quan hệ một-một hai chiều trong khách sạn. «Không đồng bộ» = KHÔNG có dòng (bỏ ghép thì xoá dòng, nhật ký giữ giá trị cũ). Hotel Link không có gói giá để ghép (BR-M16-147).
CREATE TABLE dbo.ChannelRoomMap (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL,
    RoomTypeId                    int             NOT NULL,
    ChannelRoomCode               nvarchar(100)   NOT NULL, -- RoomId của Hotel Link (chuỗi định danh)
    ChannelRoomName               nvarchar(200)   NOT NULL, -- tên lúc ghép, để đọc được khi chưa lấy lại danh sách
    ReserveRooms                  int             NOT NULL CONSTRAINT DF_ChannelRoomMap_ReserveRooms DEFAULT (0), -- số phòng giữ lại, không đưa lên kênh
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL,
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_ChannelRoomMap PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_ChannelRoomMap_ChannelRoomCode CHECK (LEN(ChannelRoomCode) > 0 AND ChannelRoomCode = LTRIM(RTRIM(ChannelRoomCode))),
    CONSTRAINT CK_ChannelRoomMap_ReserveRooms CHECK (ReserveRooms >= 0)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_ChannelRoomMap_HotelId_RoomTypeId ON dbo.ChannelRoomMap (HotelId, RoomTypeId);
CREATE UNIQUE NONCLUSTERED INDEX UX_ChannelRoomMap_HotelId_ChannelRoomCode ON dbo.ChannelRoomMap (HotelId, ChannelRoomCode);
