-- Service — Dịch vụ (MOD-02, F10).
-- Nguồn: doc/modules/MOD-02_cau-hinh-khach-san/05_du-lieu.md và 04_F10_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- KHÔNG có cờ dùng kho (chuyển sang Product.UseWarehouse, BR-M02-068). Dịch vụ thuộc loại Nature 1 (Payment): UnitId trống, Price, TaxRate, ServiceCharge = 0, IsNET, IsAllowEditPrice, IsDiscountTrans = false (BR-M02-154) — ràng buộc theo loại cha do máy chủ kiểm (cần đọc ServiceType).
-- IsCash không có mặc định (D92, BR-M02-162): nhập bắt buộc khi thêm. TaxRate tự do 0..100, tối đa 2 chữ số thập phân (dev 2026-11-22 nới D92 / BR-M02-163 CHO RIÊNG Service; Hotel.DefaultTaxRate và TaxAndServiceCharge vẫn 0, 5, 8, 10). WarehouseId trống = Kho chính (BR-M02-166). ValidFrom / ValidTo chỉ cho dịch vụ giảm giá (BR-M02-165).
CREATE TABLE dbo.Service (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến sau khi tạo (BR-M02-002)
    ServiceTypeId                 int             NOT NULL, -- loại dịch vụ cùng khách sạn; không đổi khi sửa
    Code                          nvarchar(50)    NOT NULL,
    Name                          nvarchar(200)   NOT NULL,
    UnitId                        int             NULL, -- tham chiếu Unit của MOD-01; trống ở dịch vụ Nature 1
    Price                         decimal(15,2)   NOT NULL CONSTRAINT DF_Service_Price DEFAULT (0), -- giá niêm yết 0..9,999,999,999,999
    TaxRate                       decimal(5,2)    NOT NULL CONSTRAINT DF_Service_TaxRate DEFAULT (0), -- 0..100, tự do (dev 2026-11-22)
    ServiceCharge                 decimal(5,2)    NOT NULL CONSTRAINT DF_Service_ServiceCharge DEFAULT (0), -- 0..100
    IsNET                         bit             NOT NULL CONSTRAINT DF_Service_IsNET DEFAULT (0), -- true = giá nhập đã gồm thuế và phí
    BillType                      tinyint         NOT NULL CONSTRAINT DF_Service_BillType DEFAULT (0), -- EBillType: 0 Default, 1 BillItems (ghi theo từng sản phẩm)
    IsAllowEditPrice              bit             NOT NULL CONSTRAINT DF_Service_IsAllowEditPrice DEFAULT (0),
    IsDiscountTrans               bit             NOT NULL CONSTRAINT DF_Service_IsDiscountTrans DEFAULT (0), -- dịch vụ giảm giá toàn đơn
    IsCash                        bit             NOT NULL, -- tiền mặt (gắn ca, INV-18); không có mặc định (D92)
    RequirePaymentRef             bit             NOT NULL CONSTRAINT DF_Service_RequirePaymentRef DEFAULT (0), -- bắt buộc PaymentRef khi MOD-08 ghi (D88, BR-M02-143)
    WarehouseId                   int             NULL, -- tham chiếu Warehouse; chỉ khi BillType = 1; trống = Kho chính
    ValidFrom                     date            NULL, -- chỉ khi IsDiscountTrans
    ValidTo                       date            NULL, -- chỉ khi IsDiscountTrans; không nhỏ hơn ValidFrom
    Status                        bit             NOT NULL CONSTRAINT DF_Service_Status DEFAULT (1),
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_Service PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_Service_Code CHECK (LEN(Code) > 0 AND Code = LTRIM(RTRIM(Code))),
    CONSTRAINT CK_Service_Name CHECK (LEN(Name) > 0 AND Name = LTRIM(RTRIM(Name))),
    CONSTRAINT CK_Service_Price CHECK (Price >= 0),
    CONSTRAINT CK_Service_TaxRate CHECK (TaxRate BETWEEN 0 AND 100),
    CONSTRAINT CK_Service_ServiceCharge CHECK (ServiceCharge BETWEEN 0 AND 100),
    CONSTRAINT CK_Service_BillType CHECK (BillType IN (0, 1)),
    CONSTRAINT CK_Service_DiscountBill CHECK (NOT (IsDiscountTrans = 1 AND BillType = 1)),
    CONSTRAINT CK_Service_Warehouse CHECK (WarehouseId IS NULL OR BillType = 1),
    CONSTRAINT CK_Service_Valid CHECK ((ValidFrom IS NULL AND ValidTo IS NULL) OR (IsDiscountTrans = 1 AND (ValidFrom IS NULL OR ValidTo IS NULL OR ValidTo >= ValidFrom)))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_Service_HotelId_Code ON dbo.Service (HotelId, Code);
CREATE UNIQUE NONCLUSTERED INDEX UX_Service_HotelId_Name ON dbo.Service (HotelId, Name);
CREATE NONCLUSTERED INDEX IX_Service_ServiceTypeId ON dbo.Service (ServiceTypeId);
CREATE NONCLUSTERED INDEX IX_Service_UnitId ON dbo.Service (UnitId);
CREATE NONCLUSTERED INDEX IX_Service_WarehouseId ON dbo.Service (WarehouseId);
