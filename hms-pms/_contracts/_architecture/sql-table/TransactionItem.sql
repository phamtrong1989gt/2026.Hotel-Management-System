-- TransactionItem — Dòng chi tiết sản phẩm của một giao dịch dịch vụ BillType 1 (MOD-08, F01, F02, F04, F08). Đổi tên từ BillItem của bản cũ. CHỈ GHI THÊM (INV-01, BR-M08-002): không sửa, không xoá; số lượng âm là dòng đối trừ (huỷ) hoặc điều chỉnh.
-- Nguồn: doc/modules/MOD-08_giao-dich-folio/05_du-lieu.md (đoạn "Các cột của TransactionItem") và 04_F02_*.md; BR-M08-044, BR-M08-049, BR-M08-062, BR-M08-225; DC-05. Quy ước chung: A-10, A-59, A-60, A-62, A-64 (decisions.md).
-- Biến thể AUD2 (BR-M08-111): chỉ CreatedDate, CreatedUser; KHÔNG có UpdatedDate, UpdatedUser, Status. Không có ràng buộc duy nhất: một giao dịch có thể có nhiều dòng cùng sản phẩm sau điều chỉnh. Chỉ có khi dịch vụ của giao dịch có BillType 1.
-- ◐ [CẦN XÁC NHẬN] Do AI đặt từ luật của SRS (chi tiết ở qs-MOD-08): CK_TransactionItem_ProductName, CK_TransactionItem_Price, CK_TransactionItem_Total; ba chỉ mục thường IX_TransactionItem_*.
CREATE TABLE dbo.TransactionItem (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10), BẤT BIẾN (BR-M08-001); cùng khách sạn với giao dịch cha
    TransactionId                 int             NOT NULL, -- giao dịch cha
    ProductId                     int             NOT NULL, -- sản phẩm (MOD-02) cùng khách sạn
    ProductName                   nvarchar(200)   NOT NULL, -- snapshot tên sản phẩm lúc bán (DC-05, bản 0.3.9)
    WarehouseId                   int             NULL,     -- snapshot kho của dòng bán: chép từ kho của dịch vụ; trống thì kho có mã KHO_CHINH; trống nữa khi khách sạn không có kho này (MOD-12 đọc trống là Kho chính); bất biến (BR-M08-225, hợp đồng 0.4.46, 0.4.47)
    Quantity                      decimal(10,3)   NOT NULL, -- khác 0; âm khi đối trừ hoặc điều chỉnh (BR-M08-049, BR-M08-062)
    Price                         decimal(15,2)   NOT NULL, -- giá tại thời điểm bán; dòng đối trừ giữ giá của dòng gốc
    Total                         decimal(15,2)   NOT NULL, -- = Giá × Số lượng làm tròn về đồng nguyên (BR-M08-044)
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    CONSTRAINT PK_TransactionItem PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_TransactionItem_ProductName CHECK (LEN(ProductName) > 0 AND ProductName = LTRIM(RTRIM(ProductName))),
    CONSTRAINT CK_TransactionItem_Quantity CHECK (Quantity <> 0),
    CONSTRAINT CK_TransactionItem_Price CHECK (Price >= 0),
    CONSTRAINT CK_TransactionItem_Total CHECK (Total = FLOOR(Total) AND ABS(Total - Price * Quantity) <= 0.5)
);
CREATE NONCLUSTERED INDEX IX_TransactionItem_TransactionId ON dbo.TransactionItem (TransactionId); -- đọc dòng chi tiết của giao dịch; sinh dòng đối trừ khi huỷ (BR-M08-062)
CREATE NONCLUSTERED INDEX IX_TransactionItem_ProductId ON dbo.TransactionItem (ProductId); -- đếm tham chiếu khi xoá hoặc ngừng sản phẩm (MOD-02, DC-12) ◐
CREATE NONCLUSTERED INDEX IX_TransactionItem_WarehouseId ON dbo.TransactionItem (WarehouseId); -- đếm tham chiếu khi xoá kho (MOD-02, DC-12) và MOD-12 đọc theo kho (VW-05) ◐
