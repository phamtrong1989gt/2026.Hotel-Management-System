-- TaxAndServiceCharge — Thuế và phí dịch vụ (MOD-02, F13).
-- Nguồn: doc/modules/MOD-02_cau-hinh-khach-san/05_du-lieu.md và 04_F13_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- KHÔNG có Code, Name, không có khoá ngoại từ Service. Duy nhất (HotelId, Type, Percentage) (OQ-M02-008). Mức đang là mặc định của khách sạn (Hotel.DefaultTaxRate / DefaultServiceCharge) không xoá, không ngừng, không đổi Type hay Percentage (BR-M02-138, máy chủ kiểm). Độ chính xác của phí dịch vụ: OQ-M02-005.
CREATE TABLE dbo.TaxAndServiceCharge (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến sau khi tạo (BR-M02-002)
    Type                          tinyint         NOT NULL, -- ETaxServiceChargeType: 0 Tax, 1 ServiceCharge
    Percentage                    decimal(5,3)    NOT NULL, -- Tax chỉ 0, 5, 8, 10 (D92); ServiceCharge 0..100
    Status                        bit             NOT NULL CONSTRAINT DF_TaxAndServiceCharge_Status DEFAULT (1),
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_TaxAndServiceCharge PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_TaxAndServiceCharge_Type CHECK (Type IN (0, 1)),
    CONSTRAINT CK_TaxAndServiceCharge_Percentage CHECK ((Type = 0 AND Percentage IN (0, 5, 8, 10)) OR (Type = 1 AND Percentage BETWEEN 0 AND 100))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_TaxAndServiceCharge_HotelId_Type_Percentage ON dbo.TaxAndServiceCharge (HotelId, Type, Percentage);
