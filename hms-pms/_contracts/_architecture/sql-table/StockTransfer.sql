-- StockTransfer — Phiếu chuyển kho: một sản phẩm từ kho nguồn sang kho đích (MOD-12, F07). CHỈ GHI THÊM: không sửa, không huỷ, không xoá (BR-M12-088).
-- Nguồn: doc/modules/MOD-12_kho-toi-thieu/05_du-lieu.md (bảng "Cột của StockTransfer") và 04_F07_*.md (bảng Trường dữ liệu); BR-M12-086, BR-M12-087, BR-M12-088; hợp đồng 0.4.46 (D93), 0.4.47. Quy ước chung: A-10, A-59, A-60, A-64 (decisions.md).
-- Biến thể AUD2 (BR-M12-008): chỉ CreatedDate, CreatedUser; KHÔNG có UpdatedDate, UpdatedUser, Status. Mỗi phiếu có đúng hai dòng StockMovement mang TransferId bằng Id của phiếu (Export ở kho nguồn, Import ở kho đích). Không có ràng buộc duy nhất. Tồn kho nguồn đủ để chuyển là luật cần bảng khác: máy chủ kiểm (BR-M12-086).
-- ◐ [CẦN XÁC NHẬN] Do AI đặt (chi tiết ở qs-MOD-12): CK_StockTransfer_Date, _Quantity, _Warehouses; ba chỉ mục thường IX_StockTransfer_ProductId, _FromWarehouseId, _ToWarehouseId (cột tham chiếu, DC-12); chỉ mục (HotelId, Date) là của SRS.
CREATE TABLE dbo.StockTransfer (
    Id                            int             IDENTITY(1,1) NOT NULL, -- số phiếu; bằng TransferId của hai dòng kho (BR-M12-087)
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bằng HotelId của sản phẩm và của hai kho (BR-M12-001)
    FromWarehouseId               int             NOT NULL, -- kho nguồn, đang Sử dụng hoặc đã Ngừng sử dụng lúc ghi (BR-M12-086)
    ToWarehouseId                 int             NOT NULL, -- kho đích, đang Sử dụng lúc ghi, khác kho nguồn (BR-M12-086)
    ProductId                     int             NOT NULL, -- sản phẩm có UseWarehouse true và Status true lúc ghi (BR-M12-086)
    Quantity                      decimal(10,3)   NOT NULL, -- lớn hơn 0, tối đa 9,999,999.999 (do kiểu cột); không lớn hơn tồn kho nguồn lúc ghi (máy chủ kiểm)
    Date                          datetime2       NOT NULL, -- ngày thuần (giờ 00:00:00), bằng ngày hệ thống lúc ghi (BR-M12-006, BR-M12-087)
    Note                          nvarchar(500)   NULL,     -- ghi chú, tối đa 500 ký tự (BR-M12-087)
    CreatedDate                   datetime2       NOT NULL, -- thời điểm ghi, giờ Việt Nam UTC+7 (BR-M12-007)
    CreatedUser                   int             NOT NULL, -- người bấm Lưu; 0 = Hệ thống (A-59)
    CONSTRAINT PK_StockTransfer PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_StockTransfer_Date CHECK (Date = CAST(CAST(Date AS date) AS datetime2)),
    CONSTRAINT CK_StockTransfer_Quantity CHECK (Quantity > 0),
    CONSTRAINT CK_StockTransfer_Warehouses CHECK (FromWarehouseId <> ToWarehouseId)
);
CREATE NONCLUSTERED INDEX IX_StockTransfer_HotelId_Date ON dbo.StockTransfer (HotelId, Date);
CREATE NONCLUSTERED INDEX IX_StockTransfer_ProductId ON dbo.StockTransfer (ProductId);
CREATE NONCLUSTERED INDEX IX_StockTransfer_FromWarehouseId ON dbo.StockTransfer (FromWarehouseId);
CREATE NONCLUSTERED INDEX IX_StockTransfer_ToWarehouseId ON dbo.StockTransfer (ToWarehouseId);
