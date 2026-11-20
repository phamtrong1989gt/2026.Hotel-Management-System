-- Floor — Tầng (MOD-02, F03).
-- Nguồn: doc/modules/MOD-02_cau-hinh-khach-san/05_du-lieu.md và 04_F03_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- Name duy nhất theo (HotelId, ZoneId) (INV-10, BR-M02-095); Code duy nhất theo HotelId (OQ-M02-028). Không có Type. ZoneId cùng HotelId (kiểm ở máy chủ, BR-M02-003).
CREATE TABLE dbo.Floor (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến sau khi tạo (BR-M02-002)
    ZoneId                        int             NOT NULL, -- tham chiếu Zone cùng khách sạn (không khoá ngoại)
    Code                          nvarchar(50)    NOT NULL,
    Name                          nvarchar(200)   NOT NULL,
    [Order]                       int             NOT NULL, -- 0..9999, không bắt buộc duy nhất
    Status                        bit             NOT NULL CONSTRAINT DF_Floor_Status DEFAULT (1),
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_Floor PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_Floor_Code CHECK (LEN(Code) > 0 AND Code = LTRIM(RTRIM(Code))),
    CONSTRAINT CK_Floor_Name CHECK (LEN(Name) > 0 AND Name = LTRIM(RTRIM(Name))),
    CONSTRAINT CK_Floor_Order CHECK ([Order] BETWEEN 0 AND 9999)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_Floor_HotelId_Code ON dbo.Floor (HotelId, Code);
CREATE UNIQUE NONCLUSTERED INDEX UX_Floor_HotelId_ZoneId_Name ON dbo.Floor (HotelId, ZoneId, Name);
CREATE NONCLUSTERED INDEX IX_Floor_ZoneId ON dbo.Floor (ZoneId);
