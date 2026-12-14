-- StockCountLine — Dòng phiếu kiểm kê: mỗi dòng một sản phẩm của phiếu, kèm tồn lúc bắt đầu đếm, số đếm và kết quả ghi (MOD-12, F04, F06).
-- Nguồn: doc/modules/MOD-12_kho-toi-thieu/05_du-lieu.md (bảng "Cột của StockCountLine") và 04_F04, F06_*.md (bảng Trường dữ liệu); BR-M12-030, BR-M12-031, BR-M12-035, BR-M12-052 đến BR-M12-055, BR-M12-081. Quy ước chung: A-10, A-59, A-60, A-64 (decisions.md).
-- Enum: Result = EStockCountLineResult. Duy nhất (StockCountId, ProductId): mỗi sản phẩm tối đa một dòng trong một phiếu (BR-M12-052). ProductId là khoá tham chiếu tới Product nên hàm đếm DC-12 đếm cả bảng này khi xoá sản phẩm. Các cột Lệch dự kiến, Giá trị lệch, Vượt ngưỡng là cột TÍNH RA, không lưu (BR-M12-034).
-- ◐ [CẦN XÁC NHẬN] Do AI đặt (chi tiết ở qs-MOD-12): CK_StockCountLine_Result, _CountedQuantity, _UnitPrice, _StockMovement; UnitPrice không DEFAULT; chỉ mục thường IX_StockCountLine_ProductId và IX_StockCountLine_StockMovementId (sổ biến động lọc dòng phiếu theo StockMovementId, 2026-12-14). Tên cột do người viết SRS đặt (OQ-M12-011 còn mở).
CREATE TABLE dbo.StockCountLine (
    Id                            int             IDENTITY(1,1) NOT NULL,
    StockCountId                  int             NOT NULL, -- phiếu cha
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bằng HotelId của phiếu và của sản phẩm (BR-M12-001)
    ProductId                     int             NOT NULL, -- sản phẩm cùng khách sạn có UseWarehouse true, mọi Status của sản phẩm (BR-M12-030)
    ExpectedStock                 decimal(15,3)   NOT NULL, -- tồn của (kho của phiếu, sản phẩm) lúc thêm dòng / Lấy lại tồn / Xác nhận tồn mới; có thể âm (BR-M12-052)
    CountedQuantity               decimal(10,3)   NULL,     -- số đếm từ 0 đến 9,999,999.999; trống đến khi người dùng nhập, bắt buộc khi ghi phiếu (BR-M12-031)
    UnitPrice                     decimal(15,2)   NOT NULL, -- Product.Price hệ thống chép vào dòng lúc thêm dòng (BR-M12-081); không đổi khi giá bán đổi sau đó
    Result                        tinyint         NOT NULL CONSTRAINT DF_StockCountLine_Result DEFAULT (0), -- EStockCountLineResult: 0 NotPosted (Chưa ghi), 1 Posted (Đã ghi), 2 Matched (Khớp), 3 StockChanged (Tồn đã đổi), 4 Skipped (Bỏ qua do sản phẩm không còn theo dõi kho); giá trị mới chỉ thêm ở cuối (CR-02)
    StockAtPosting                decimal(15,3)   NULL,     -- tồn đọc dưới khoá Product ở lần ghi gần nhất (BR-M12-054)
    Difference                    decimal(15,3)   NULL,     -- số đếm trừ tồn lúc ghi (BR-M12-054); trống khi lệch vượt giới hạn một dòng kho (BR-M12-076)
    StockMovementId               int             NULL,     -- dòng Adjustment đã ghi; chỉ có khi Result = 1 (BR-M12-035)
    ResultMessage                 nvarchar(500)   NULL,     -- thông điệp của lần ghi gần nhất (BR-M12-054)
    Note                          nvarchar(400)   NULL,     -- ghi chú riêng của dòng, tối đa 400 ký tự (BR-M12-033)
    CreatedDate                   datetime2       NOT NULL, -- thời điểm thêm dòng, giờ Việt Nam UTC+7 (BR-M12-007)
    CreatedUser                   int             NOT NULL, -- người thêm dòng; 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_StockCountLine PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_StockCountLine_Result CHECK (Result IN (0, 1, 2, 3, 4)),
    CONSTRAINT CK_StockCountLine_CountedQuantity CHECK (CountedQuantity IS NULL OR CountedQuantity >= 0),
    CONSTRAINT CK_StockCountLine_UnitPrice CHECK (UnitPrice >= 0),
    CONSTRAINT CK_StockCountLine_StockMovement CHECK (StockMovementId IS NULL OR Result = 1)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_StockCountLine_StockCountId_ProductId ON dbo.StockCountLine (StockCountId, ProductId);
CREATE NONCLUSTERED INDEX IX_StockCountLine_ProductId ON dbo.StockCountLine (ProductId);
CREATE NONCLUSTERED INDEX IX_StockCountLine_StockMovementId ON dbo.StockCountLine (StockMovementId);
