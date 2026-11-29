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

-- Dev chốt 2026-11-26: sáu danh mục MOD-01 theo KHÁCH SẠN nên script cài đặt KHÔNG còn nạp dòng khởi tạo (chưa có khách sạn) ⇒ KHÔNG ghi sổ ở đây.
-- «Khách sạn mới tự tạo danh mục mặc định» làm SAU; lượt đó quyết DDL bảng này (đề xuất: thêm HotelId, khoá chính (HotelId, CatalogTable, SeedKey) — khoá hiện tại chỉ đủ cho một khách sạn).
