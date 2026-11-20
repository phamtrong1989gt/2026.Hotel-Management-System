-- Product — Sản phẩm (MOD-02, F11).
-- Nguồn: doc/modules/MOD-02_cau-hinh-khach-san/05_du-lieu.md và 04_F11_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- Xoá chỉ là Ngừng sử dụng (OQ-M02-001); Status là cột thêm mới [LỆCH: OQ-M02-001]. UseWarehouse không có mặc định (D92, BR-M02-164): nhập bắt buộc khi thêm. UnitId khoá khi còn StockMovement / TransactionItem (BR-M02-157, máy chủ kiểm).
CREATE TABLE dbo.Product (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến sau khi tạo (BR-M02-002)
    Code                          nvarchar(50)    NOT NULL,
    Name                          nvarchar(200)   NOT NULL,
    UnitId                        int             NOT NULL, -- tham chiếu Unit của MOD-01
    Price                         decimal(15,2)   NOT NULL, -- giá bán 0..9,999,999,999,999 (0 được phép: hàng tặng)
    ImportPrice                   decimal(15,2)   NOT NULL, -- giá nhập tham khảo
    MinimumInventory              decimal(10,2)   NULL, -- ngưỡng cảnh báo tồn tối thiểu
    MaximumInventory              decimal(10,2)   NULL, -- ngưỡng tồn tối đa
    UseWarehouse                  bit             NOT NULL, -- true = MOD-12 theo dõi tồn kho; không có mặc định
    Status                        bit             NOT NULL CONSTRAINT DF_Product_Status DEFAULT (1),
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_Product PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_Product_Code CHECK (LEN(Code) > 0 AND Code = LTRIM(RTRIM(Code))),
    CONSTRAINT CK_Product_Name CHECK (LEN(Name) > 0 AND Name = LTRIM(RTRIM(Name))),
    CONSTRAINT CK_Product_Price CHECK (Price >= 0 AND ImportPrice >= 0),
    CONSTRAINT CK_Product_Inventory CHECK ((MinimumInventory IS NULL OR MinimumInventory >= 0) AND (MaximumInventory IS NULL OR MaximumInventory >= 0) AND (MinimumInventory IS NULL OR MaximumInventory IS NULL OR MinimumInventory <= MaximumInventory))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_Product_HotelId_Code ON dbo.Product (HotelId, Code);
CREATE UNIQUE NONCLUSTERED INDEX UX_Product_HotelId_Name ON dbo.Product (HotelId, Name);
CREATE NONCLUSTERED INDEX IX_Product_UnitId ON dbo.Product (UnitId);
