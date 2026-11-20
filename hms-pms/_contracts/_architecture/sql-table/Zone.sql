-- Zone — Khu vực (MOD-02, F02).
-- Nguồn: doc/modules/MOD-02_cau-hinh-khach-san/05_du-lieu.md và 04_F02_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- Duy nhất theo khách sạn, vĩnh viễn, tính cả Ngừng sử dụng: (HotelId, Code), (HotelId, Name). Type: EZoneType (enums.md); chỉ Type 0 (Hotel) hiện trên sơ đồ phòng.
CREATE TABLE dbo.Zone (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến sau khi tạo (BR-M02-002)
    Code                          nvarchar(50)    NOT NULL,
    Name                          nvarchar(200)   NOT NULL,
    Type                          tinyint         NOT NULL CONSTRAINT DF_Zone_Type DEFAULT (3), -- EZoneType: 0 Hotel, 1 Kitchen, 2 SPA, 3 Other
    Status                        bit             NOT NULL CONSTRAINT DF_Zone_Status DEFAULT (1),
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_Zone PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_Zone_Code CHECK (LEN(Code) > 0 AND Code = LTRIM(RTRIM(Code))),
    CONSTRAINT CK_Zone_Name CHECK (LEN(Name) > 0 AND Name = LTRIM(RTRIM(Name))),
    CONSTRAINT CK_Zone_Type CHECK (Type IN (0, 1, 2, 3))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_Zone_HotelId_Code ON dbo.Zone (HotelId, Code);
CREATE UNIQUE NONCLUSTERED INDEX UX_Zone_HotelId_Name ON dbo.Zone (HotelId, Name);
