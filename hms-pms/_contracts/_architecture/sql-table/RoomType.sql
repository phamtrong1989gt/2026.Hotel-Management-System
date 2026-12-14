-- RoomType — Loại phòng (MOD-02, F04).
-- Nguồn: doc/modules/MOD-02_cau-hinh-khach-san/05_du-lieu.md và 04_F04_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- Không có cột mã loại phòng của kênh bán: ánh xạ nằm ở bảng riêng của module kết nối kênh bán (D54, OQ-M02-039).
CREATE TABLE dbo.RoomType (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến sau khi tạo (BR-M02-002)
    Code                          nvarchar(50)    NOT NULL,
    Name                          nvarchar(200)   NOT NULL,
    GuestNumber                   int             NOT NULL CONSTRAINT DF_RoomType_GuestNumber DEFAULT (2), -- sức chứa mặc định 1..20 (BR-M02-030)
    [Order]                       int             NOT NULL, -- 0..9999
    Status                        bit             NOT NULL CONSTRAINT DF_RoomType_Status DEFAULT (1),
    IsNonLodging                  bit             NOT NULL CONSTRAINT DF_RoomType_IsNonLodging DEFAULT (0), -- Không lưu trú (hội trường, phòng họp): Check-in không bắt khách, không khai báo (A-186)
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_RoomType PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_RoomType_Code CHECK (LEN(Code) > 0 AND Code = LTRIM(RTRIM(Code))),
    CONSTRAINT CK_RoomType_Name CHECK (LEN(Name) > 0 AND Name = LTRIM(RTRIM(Name))),
    CONSTRAINT CK_RoomType_GuestNumber CHECK (GuestNumber BETWEEN 1 AND 20),
    CONSTRAINT CK_RoomType_Order CHECK ([Order] BETWEEN 0 AND 9999)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_RoomType_HotelId_Code ON dbo.RoomType (HotelId, Code);
CREATE UNIQUE NONCLUSTERED INDEX UX_RoomType_HotelId_Name ON dbo.RoomType (HotelId, Name);
