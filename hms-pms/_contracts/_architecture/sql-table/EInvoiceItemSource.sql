-- EInvoiceItemSource — Nguồn của dòng hoá đơn gộp: mỗi giao dịch Revenue nguồn của một dòng gộp là một dòng (MOD-09, F01; bảng kê của dòng gộp và kiểm lệch nguồn NA-30).
-- Nguồn: doc/modules/MOD-09_hoa-don-dien-tu/05_du-lieu.md và 04_F01_*.md (bảng Trường dữ liệu); BR-M09-004, BR-M09-007, BR-M09-098; hợp đồng 03 mục 2.3 (bảng mới), INV-23, NA-30. Quy ước chung: A-10, A-59, A-60, A-64 (decisions.md).
-- Biến thể AUD2 (05_du-lieu.md): chỉ CreatedDate, CreatedUser; KHÔNG có UpdatedDate, UpdatedUser, Status. Chỉ có dòng cho dòng hoá đơn GỘP (LinesMerged); xoá cùng nháp, bất biến từ Signed. Duy nhất (EInvoiceItemId, TransactionId). Tiền VND decimal(15,2) đồng nguyên (DC-11).
-- ◐ [CẦN XÁC NHẬN] Do AI đặt từ luật của SRS (SRS không viết CHECK; chi tiết ở qs-MOD-09): CK_EInvoiceItemSource_WholeVnd; chỉ mục thường IX_EInvoiceItemSource_EInvoiceId, IX_EInvoiceItemSource_TransactionId.
CREATE TABLE dbo.EInvoiceItemSource (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bằng HotelId của hoá đơn, bất biến (BR-M09-001)
    EInvoiceId                    int             NOT NULL, -- hoá đơn cha (EInvoice); không khoá ngoại
    EInvoiceItemId                int             NOT NULL, -- dòng hoá đơn gộp (EInvoiceItem); không khoá ngoại; chỉ có cho dòng gộp (BR-M09-098)
    TransactionId                 int             NOT NULL, -- giao dịch Revenue nguồn (Transaction, MOD-08) cùng HotelId; không khoá ngoại
    Quantity                      decimal(10,3)   NOT NULL, -- Quantity của giao dịch nguồn
    AmountBeforeTax               decimal(15,2)   NOT NULL, -- Total của giao dịch nguồn chia (1 + TaxRate/100), làm tròn nửa lên theo giá trị tuyệt đối rồi giữ dấu (BR-M09-007)
    TaxAmount                     decimal(15,2)   NOT NULL, -- Total trừ AmountBeforeTax của giao dịch nguồn
    CreatedDate                   datetime2       NOT NULL, -- thời điểm ghi, giờ Việt Nam UTC+7 (BR-M09-002)
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    CONSTRAINT PK_EInvoiceItemSource PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_EInvoiceItemSource_WholeVnd CHECK (AmountBeforeTax = FLOOR(AmountBeforeTax) AND TaxAmount = FLOOR(TaxAmount)) -- BR-M09-007: đồng nguyên
);
CREATE UNIQUE NONCLUSTERED INDEX UX_EInvoiceItemSource_EInvoiceItemId_TransactionId ON dbo.EInvoiceItemSource (EInvoiceItemId, TransactionId); -- một giao dịch chỉ vào một dòng gộp một lần (05_du-lieu.md)
CREATE NONCLUSTERED INDEX IX_EInvoiceItemSource_EInvoiceId ON dbo.EInvoiceItemSource (EInvoiceId); -- nạp mọi nguồn của một hoá đơn: bảng kê dòng gộp, kiểm lệch nguồn NA-30 (a) (BR-M09-098, BR-M09-106) ◐
CREATE NONCLUSTERED INDEX IX_EInvoiceItemSource_TransactionId ON dbo.EInvoiceItemSource (TransactionId); -- tìm hoá đơn chứa một giao dịch ở dòng gộp (M09-F06-VIEW_LOCKS) ◐
