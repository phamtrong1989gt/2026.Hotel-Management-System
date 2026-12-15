-- StockMovement — Sổ biến động kho: dòng Nhập kho (Import), Xuất kho (Export) và Điều chỉnh kiểm kê (Adjustment) theo (kho, sản phẩm) (MOD-12, F01, F02, F03, F04, F05, F07). CHỈ GHI THÊM: không sửa, không xoá qua ứng dụng (INV-01, BR-M12-002).
-- Nguồn: doc/modules/MOD-12_kho-toi-thieu/05_du-lieu.md (bảng "Cột của StockMovement") và 04_F02, F03, F05, F07_*.md (bảng Trường dữ liệu); BR-M12-003, BR-M12-004, BR-M12-010, BR-M12-080. Quy ước chung: A-10, A-59, A-60, A-64 (decisions.md).
-- Biến thể AUD2 (BR-M12-008): chỉ CreatedDate, CreatedUser; KHÔNG có UpdatedDate, UpdatedUser, Status. Tồn KHÔNG lưu: luôn tính ra từ bảng này (BR-M12-003); không có giá vốn (BR-M12-015). Enum: Type = EStockMovementType. Duy nhất (Type, ReferenceTransactionItemId) CHỈ khi ReferenceTransactionItemId không trống (BR-M12-010): chỉ mục LỌC theo SRS, nếu không thì mọi dòng thủ công (cột này trống) đụng nhau.
-- ◐ [CẦN XÁC NHẬN] Do AI đặt (chi tiết ở qs-MOD-12): CreatedUser NOT NULL, 0 = Hệ thống thay cho NULL của SRS (BR-M12-079, A-59); WarehouseId, Date, CreatedDate không DEFAULT; CK_StockMovement_Date, _Quantity, _Note, _Reference, _Transfer, _Receipt (A-197); ba chỉ mục thường IX_StockMovement_ProductId, _WarehouseId, _TransferId (ba chỉ mục tính tồn và theo ngày là của SRS, BR-M12-003).
CREATE TABLE dbo.StockMovement (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến, bằng HotelId của sản phẩm và của kho (BR-M12-001)
    ProductId                     int             NOT NULL, -- sản phẩm cùng khách sạn có UseWarehouse true lúc ghi (BR-M12-005)
    WarehouseId                   int             NOT NULL, -- kho mà dòng làm đổi tồn, cùng khách sạn (BR-M12-080); mặc định ứng dụng là Kho chính (KHO_CHINH), không đặt DEFAULT ở DB vì Id của kho khác nhau theo khách sạn
    Type                          tinyint         NOT NULL, -- EStockMovementType: 0 Import (nhập kho), 1 Export (xuất kho), 2 Adjustment (điều chỉnh kiểm kê); giá trị mới chỉ thêm ở cuối (CR-02)
    Quantity                      decimal(10,3)   NOT NULL, -- Import và Export lớn hơn 0 (Export lưu số dương, trừ khi tính tồn); Adjustment khác 0 (âm giảm tồn, dương tăng tồn); tối đa 9,999,999.999 theo giá trị tuyệt đối (do kiểu cột)
    Date                          datetime2       NOT NULL, -- ngày thuần (giờ 00:00:00), bằng ngày hệ thống lúc ghi (BR-M12-006)
    ReferenceTransactionItemId    int             NULL,     -- dòng chi tiết giao dịch nguồn: chỉ có với dòng Export/Import tự sinh (BR-M12-010); trống với dòng thủ công
    TransferId                    int             NULL,     -- phiếu chuyển kho: chỉ có với hai dòng (một Export, một Import) của một phiếu chuyển kho (BR-M12-010, BR-M12-087)
    StockReceiptId                int             NULL,     -- phiếu nhập kho (F03): có với dòng Import khi lập phiếu và dòng Export đối ứng khi huỷ phiếu (A-197); trống với mọi dòng khác
    Note                          nvarchar(500)   NULL,     -- ghi chú; bắt buộc với Adjustment (BR-M12-033)
    CreatedDate                   datetime2       NOT NULL, -- thời điểm ghi, giờ Việt Nam UTC+7 (BR-M12-007)
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59): cũng là giá trị của dòng tự sinh khi phong bì sự kiện thiếu người thực hiện (BR-M12-079)
    CONSTRAINT PK_StockMovement PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_StockMovement_Type CHECK (Type IN (0, 1, 2)),
    CONSTRAINT CK_StockMovement_Quantity CHECK ((Type IN (0, 1) AND Quantity > 0) OR (Type = 2 AND Quantity <> 0)),
    CONSTRAINT CK_StockMovement_Date CHECK (Date = CAST(CAST(Date AS date) AS datetime2)),
    CONSTRAINT CK_StockMovement_Note CHECK (Type <> 2 OR (Note IS NOT NULL AND LEN(LTRIM(RTRIM(Note))) > 0)),
    CONSTRAINT CK_StockMovement_Reference CHECK (ReferenceTransactionItemId IS NULL OR (Type IN (0, 1) AND TransferId IS NULL)),
    CONSTRAINT CK_StockMovement_Transfer CHECK (TransferId IS NULL OR Type IN (0, 1)),
    CONSTRAINT CK_StockMovement_Receipt CHECK (StockReceiptId IS NULL OR (Type IN (0, 1) AND TransferId IS NULL AND ReferenceTransactionItemId IS NULL))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_StockMovement_Type_ReferenceTransactionItemId ON dbo.StockMovement (Type, ReferenceTransactionItemId) WHERE ReferenceTransactionItemId IS NOT NULL;
CREATE UNIQUE NONCLUSTERED INDEX UX_StockMovement_StockReceiptId_ProductId_Type ON dbo.StockMovement (StockReceiptId, ProductId, Type) WHERE StockReceiptId IS NOT NULL;
CREATE NONCLUSTERED INDEX IX_StockMovement_HotelId_WarehouseId_ProductId_Date ON dbo.StockMovement (HotelId, WarehouseId, ProductId, Date);
CREATE NONCLUSTERED INDEX IX_StockMovement_HotelId_ProductId_Date ON dbo.StockMovement (HotelId, ProductId, Date);
CREATE NONCLUSTERED INDEX IX_StockMovement_HotelId_Date ON dbo.StockMovement (HotelId, Date);
CREATE NONCLUSTERED INDEX IX_StockMovement_ProductId ON dbo.StockMovement (ProductId);
CREATE NONCLUSTERED INDEX IX_StockMovement_WarehouseId ON dbo.StockMovement (WarehouseId);
CREATE NONCLUSTERED INDEX IX_StockMovement_TransferId ON dbo.StockMovement (TransferId);
