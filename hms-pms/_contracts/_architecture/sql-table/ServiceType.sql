-- ServiceType — Loại dịch vụ (MOD-02, F09).
-- Nguồn: doc/modules/MOD-02_cau-hinh-khach-san/05_du-lieu.md và 04_F09_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- Nature: EServiceNature; PaymentKind: EPaymentKind, chỉ có khi Nature = 1 (Payment), trống khi Nature = 0 (BR-M02-057, BR-M02-058).
CREATE TABLE dbo.ServiceType (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến sau khi tạo (BR-M02-002)
    Code                          nvarchar(50)    NOT NULL,
    Name                          nvarchar(200)   NOT NULL,
    Nature                        tinyint         NOT NULL, -- EServiceNature: 0 Revenue (dịch vụ khách dùng), 1 Payment (thanh toán)
    RequireRoom                   bit             NOT NULL, -- điền sẵn false khi Nature = 1
    PaymentKind                   tinyint         NULL, -- EPaymentKind: 0 Payment, 1 Deposit, 2 Refund, 3 Receivable
    Status                        bit             NOT NULL CONSTRAINT DF_ServiceType_Status DEFAULT (1),
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_ServiceType PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_ServiceType_Code CHECK (LEN(Code) > 0 AND Code = LTRIM(RTRIM(Code))),
    CONSTRAINT CK_ServiceType_Name CHECK (LEN(Name) > 0 AND Name = LTRIM(RTRIM(Name))),
    CONSTRAINT CK_ServiceType_Nature CHECK (Nature IN (0, 1)),
    CONSTRAINT CK_ServiceType_PaymentKind CHECK ((Nature = 1 AND PaymentKind IN (0, 1, 2, 3)) OR (Nature = 0 AND PaymentKind IS NULL))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_ServiceType_HotelId_Code ON dbo.ServiceType (HotelId, Code);
CREATE UNIQUE NONCLUSTERED INDEX UX_ServiceType_HotelId_Name ON dbo.ServiceType (HotelId, Name);
