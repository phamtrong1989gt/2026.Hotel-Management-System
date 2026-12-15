-- StockReceipt — Phiếu nhập kho: nhiều sản phẩm vào MỘT kho trong một lần lưu (MOD-12, F03, K57 / K81). Lưu là vào kho ngay (không nháp, không duyệt); sai thì HUỶ cả phiếu bằng dòng Export đối ứng, không xoá, không sửa dòng sổ kho cũ.
-- Nguồn: F-12-03-nhap-kho.md (R-12-03-26…30); quyết định A-197 (dev chốt 2026-12-15 trên bản mẫu features/sample/stock-receipt: «nhập kho phải theo danh sách, lập đơn để nhập»). Quy ước chung: A-10, A-59, A-60, A-64 (decisions.md).
-- Dòng của phiếu = các dòng StockMovement có StockReceiptId = Id của phiếu (Import khi lập phiếu; thêm một Export mỗi sản phẩm khi huỷ): KHÔNG có bảng dòng riêng. Mỗi (phiếu, sản phẩm) có tối đa một Import và một Export (chỉ mục duy nhất lọc ở StockMovement).
-- Biến thể AUD2 + thông tin huỷ (BR-M12-008): CreatedDate, CreatedUser; KHÔNG có UpdatedDate, UpdatedUser; Status chỉ đổi MỘT lần từ 1 (Posted) sang 2 (Cancelled) kèm CancelledDate / CancelledUser / CancelReason (CK_StockReceipt_Cancel). Enum: Status = EStockReceiptStatus. Tên nhà cung cấp là chữ gõ tay, không có danh mục nhà cung cấp, không có giá, không có số hoá đơn (R-12-03-19).
-- ◐ [CẦN XÁC NHẬN] Do AI đặt: CK_StockReceipt_Date, _Status, _Cancel; hai chỉ mục IX_StockReceipt_HotelId_Date (cho danh sách, lọc theo ngày) và IX_StockReceipt_WarehouseId (cột tham chiếu, DC-12); không FK (R-sql).
CREATE TABLE dbo.StockReceipt (
    Id                            int             IDENTITY(1,1) NOT NULL, -- số phiếu; bằng StockReceiptId của các dòng StockMovement của phiếu
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bằng HotelId của kho và của mọi sản phẩm trong phiếu (BR-M12-001)
    WarehouseId                   int             NOT NULL, -- kho nhập, đang Sử dụng lúc lập phiếu (BR-M12-083); một phiếu một kho
    Date                          datetime2       NOT NULL, -- ngày thuần (giờ 00:00:00), bằng ngày hệ thống lúc lập phiếu (BR-M12-006)
    SupplierName                  nvarchar(200)   NULL,     -- nhà cung cấp gõ tay, tối đa 200 ký tự; không có danh mục nhà cung cấp
    Note                          nvarchar(500)   NULL,     -- ghi chú, tối đa 500 ký tự
    Status                        tinyint         NOT NULL, -- EStockReceiptStatus: 1 Posted (Đã nhập), 2 Cancelled (Đã huỷ); giá trị mới chỉ thêm ở cuối (CR-02)
    CancelledDate                 datetime2       NULL,     -- thời điểm huỷ, giờ Việt Nam UTC+7; chỉ có khi Status = 2
    CancelledUser                 int             NULL,     -- người huỷ; chỉ có khi Status = 2
    CancelReason                  nvarchar(500)   NULL,     -- lý do huỷ, bắt buộc khi Status = 2, tối đa 500 ký tự
    CreatedDate                   datetime2       NOT NULL, -- thời điểm lập, giờ Việt Nam UTC+7 (BR-M12-007)
    CreatedUser                   int             NOT NULL, -- người bấm Lưu; 0 = Hệ thống (A-59)
    CONSTRAINT PK_StockReceipt PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_StockReceipt_Date CHECK (Date = CAST(CAST(Date AS date) AS datetime2)),
    CONSTRAINT CK_StockReceipt_Status CHECK (Status IN (1, 2)),
    CONSTRAINT CK_StockReceipt_Cancel CHECK (
        (Status = 1 AND CancelledDate IS NULL AND CancelledUser IS NULL AND CancelReason IS NULL)
        OR (Status = 2 AND CancelledDate IS NOT NULL AND CancelledUser IS NOT NULL AND CancelReason IS NOT NULL AND LEN(LTRIM(RTRIM(CancelReason))) > 0)
    )
);
CREATE NONCLUSTERED INDEX IX_StockReceipt_HotelId_Date ON dbo.StockReceipt (HotelId, Date);
CREATE NONCLUSTERED INDEX IX_StockReceipt_WarehouseId ON dbo.StockReceipt (WarehouseId);
