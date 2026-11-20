-- Room — Phòng (MOD-02, F05).
-- Nguồn: doc/modules/MOD-02_cau-hinh-khach-san/05_du-lieu.md và 04_F05_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- KHÔNG có Name (BR-M02-006 không áp dụng). Code là số phòng, duy nhất theo (HotelId, Code), vĩnh viễn.
-- HousekeepingStatus, HousekeepingNote, HousekeepingUpdatedAt do MOD-05 ghi sau khi tạo phòng (BR-M02-035); MOD-02 chỉ đặt 0 khi tạo. EHousekeepingStatus (enums.md). Được Complaint.RoomId tham chiếu (BR-M02-159).
CREATE TABLE dbo.Room (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến sau khi tạo (BR-M02-002)
    ZoneId                        int             NOT NULL, -- khu vực Type 0 (Hotel), cùng khách sạn
    FloorId                       int             NOT NULL, -- tầng thuộc ZoneId
    RoomTypeId                    int             NOT NULL, -- loại phòng cùng khách sạn
    Code                          nvarchar(50)    NOT NULL,
    HousekeepingStatus            tinyint         NOT NULL CONSTRAINT DF_Room_HousekeepingStatus DEFAULT (0), -- EHousekeepingStatus: 0 Dirty, 1 Cleaning, 2 Clean, 3 Inspected, 4 DoNotDisturb
    HousekeepingNote              nvarchar(500)   NULL,
    HousekeepingUpdatedAt         datetime2       NULL, -- thời điểm cập nhật buồng phòng gần nhất (MOD-05 ghi), công bố qua VW-07
    [Order]                       int             NOT NULL, -- 0..9999
    Status                        bit             NOT NULL CONSTRAINT DF_Room_Status DEFAULT (1),
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_Room PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_Room_Code CHECK (LEN(Code) > 0 AND Code = LTRIM(RTRIM(Code))),
    CONSTRAINT CK_Room_HousekeepingStatus CHECK (HousekeepingStatus BETWEEN 0 AND 4),
    CONSTRAINT CK_Room_Order CHECK ([Order] BETWEEN 0 AND 9999)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_Room_HotelId_Code ON dbo.Room (HotelId, Code);
CREATE NONCLUSTERED INDEX IX_Room_ZoneId ON dbo.Room (ZoneId);
CREATE NONCLUSTERED INDEX IX_Room_FloorId ON dbo.Room (FloorId);
CREATE NONCLUSTERED INDEX IX_Room_RoomTypeId ON dbo.Room (RoomTypeId);
