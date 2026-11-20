-- SeedLedger — sổ dữ liệu khởi tạo đã nạp (MOD-01, BR-M01-049). Bảng NỘI BỘ: không màn hình, không khung nhìn, không HotelId, không bốn cột kiểm toán.
-- Nguồn: doc/modules/MOD-01_danh-muc-dung-chung/05_du-lieu.md. Ghi một dòng cho MỖI dòng khởi tạo đã nạp (cùng giao dịch với bản ghi); dòng đã có KHÔNG bao giờ nạp lại, dù bản ghi đã bị xoá hoặc đổi Code và Name.
-- CatalogTable: chỉ bốn danh mục có dữ liệu khởi tạo ở PMS (Nationality do SSO đồng bộ nên KHÔNG nạp và không có dòng ở đây — A-58).
-- Khoá chính (CatalogTable, SeedKey) so sánh KHÔNG phân biệt hoa thường theo collation CSDL (BR-M01-049, INV-10).
CREATE TABLE dbo.SeedLedger (
    CatalogTable  nvarchar(50)   NOT NULL,
    SeedKey       nvarchar(50)   NOT NULL,   -- Code của dòng khởi tạo
    SeededAt      datetime2      NOT NULL,
    CONSTRAINT PK_SeedLedger PRIMARY KEY CLUSTERED (CatalogTable, SeedKey),
    CONSTRAINT CK_SeedLedger_CatalogTable CHECK (CatalogTable IN (N'GuestClass', N'Unit', N'BookingStatus', N'Payment'))
);

-- Dòng sổ của MỌI dòng dữ liệu khởi tạo đã nạp ở các tệp GuestClass, Unit, BookingStatus, Payment (BR-M01-049). Chỉ ghi vào bảng này nên không phụ thuộc tệp bảng khác.
INSERT INTO dbo.SeedLedger (CatalogTable, SeedKey, SeededAt) VALUES (N'GuestClass', N'THUONG', DATEADD(HOUR, 7, SYSUTCDATETIME()));
INSERT INTO dbo.SeedLedger (CatalogTable, SeedKey, SeededAt) VALUES (N'GuestClass', N'VIP', DATEADD(HOUR, 7, SYSUTCDATETIME()));
INSERT INTO dbo.SeedLedger (CatalogTable, SeedKey, SeededAt) VALUES (N'GuestClass', N'VVIP', DATEADD(HOUR, 7, SYSUTCDATETIME()));
INSERT INTO dbo.SeedLedger (CatalogTable, SeedKey, SeededAt) VALUES (N'Unit', N'CAI', DATEADD(HOUR, 7, SYSUTCDATETIME()));
INSERT INTO dbo.SeedLedger (CatalogTable, SeedKey, SeededAt) VALUES (N'Unit', N'CHAI', DATEADD(HOUR, 7, SYSUTCDATETIME()));
INSERT INTO dbo.SeedLedger (CatalogTable, SeedKey, SeededAt) VALUES (N'Unit', N'LON', DATEADD(HOUR, 7, SYSUTCDATETIME()));
INSERT INTO dbo.SeedLedger (CatalogTable, SeedKey, SeededAt) VALUES (N'Unit', N'DEM', DATEADD(HOUR, 7, SYSUTCDATETIME()));
INSERT INTO dbo.SeedLedger (CatalogTable, SeedKey, SeededAt) VALUES (N'Unit', N'GIO', DATEADD(HOUR, 7, SYSUTCDATETIME()));
INSERT INTO dbo.SeedLedger (CatalogTable, SeedKey, SeededAt) VALUES (N'Unit', N'PHAN', DATEADD(HOUR, 7, SYSUTCDATETIME()));
INSERT INTO dbo.SeedLedger (CatalogTable, SeedKey, SeededAt) VALUES (N'BookingStatus', N'TRUC_TIEP', DATEADD(HOUR, 7, SYSUTCDATETIME()));
INSERT INTO dbo.SeedLedger (CatalogTable, SeedKey, SeededAt) VALUES (N'BookingStatus', N'DIEN_THOAI', DATEADD(HOUR, 7, SYSUTCDATETIME()));
INSERT INTO dbo.SeedLedger (CatalogTable, SeedKey, SeededAt) VALUES (N'BookingStatus', N'WEBSITE', DATEADD(HOUR, 7, SYSUTCDATETIME()));
INSERT INTO dbo.SeedLedger (CatalogTable, SeedKey, SeededAt) VALUES (N'BookingStatus', N'OTA', DATEADD(HOUR, 7, SYSUTCDATETIME()));
INSERT INTO dbo.SeedLedger (CatalogTable, SeedKey, SeededAt) VALUES (N'Payment', N'TIEN_MAT', DATEADD(HOUR, 7, SYSUTCDATETIME()));
INSERT INTO dbo.SeedLedger (CatalogTable, SeedKey, SeededAt) VALUES (N'Payment', N'CHUYEN_KHOAN', DATEADD(HOUR, 7, SYSUTCDATETIME()));
INSERT INTO dbo.SeedLedger (CatalogTable, SeedKey, SeededAt) VALUES (N'Payment', N'THE', DATEADD(HOUR, 7, SYSUTCDATETIME()));
