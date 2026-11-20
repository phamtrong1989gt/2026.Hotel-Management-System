-- Warehouse — Danh mục kho (MOD-02, F16).
-- Nguồn: doc/modules/MOD-02_cau-hinh-khach-san/05_du-lieu.md và 04_F16_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- Bảng mới từ hợp đồng 0.4.46 (D93). Dùng IsActive thay cho Status (tên cột theo hợp đồng). Mã KHO_CHINH dành riêng cho Kho chính; mỗi khách sạn có đúng một, tạo cùng giao dịch với Hotel (BR-M02-169, máy chủ làm). Duy nhất (HotelId, Code), (HotelId, Name), vĩnh viễn.
CREATE TABLE dbo.Warehouse (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến sau khi tạo (BR-M02-002)
    Code                          nvarchar(50)    NOT NULL, -- KHO_CHINH = Kho chính (dành riêng)
    Name                          nvarchar(200)   NOT NULL,
    IsActive                      bit             NOT NULL CONSTRAINT DF_Warehouse_IsActive DEFAULT (1),
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_Warehouse PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_Warehouse_Code CHECK (LEN(Code) > 0 AND Code = LTRIM(RTRIM(Code))),
    CONSTRAINT CK_Warehouse_Name CHECK (LEN(Name) > 0 AND Name = LTRIM(RTRIM(Name)))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_Warehouse_HotelId_Code ON dbo.Warehouse (HotelId, Code);
CREATE UNIQUE NONCLUSTERED INDEX UX_Warehouse_HotelId_Name ON dbo.Warehouse (HotelId, Name);
