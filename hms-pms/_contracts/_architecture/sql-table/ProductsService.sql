-- ProductsService — Liên kết sản phẩm với dịch vụ (MOD-02, F11).
-- Nguồn: doc/modules/MOD-02_cau-hinh-khach-san/05_du-lieu.md và 04_F11_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- Bảng nối thuần: KHÔNG có Id, HotelId, cột kiểm toán. Sản phẩm phải gắn ít nhất một dịch vụ BillType 1 đang Sử dụng cùng khách sạn (BR-M02-073, máy chủ kiểm). Công bố qua VW-07. Xoá sản phẩm hoặc dịch vụ thì xoá các dòng của nó (BR-M02-011).
CREATE TABLE dbo.ProductsService (
    ProductId                     int             NOT NULL,
    ServiceId                     int             NOT NULL,
    CONSTRAINT PK_ProductsService PRIMARY KEY CLUSTERED (ProductId, ServiceId)
);
CREATE NONCLUSTERED INDEX IX_ProductsService_ServiceId ON dbo.ProductsService (ServiceId);
