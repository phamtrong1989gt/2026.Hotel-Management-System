-- PartnerReceiptAllocation — Phân bổ phiếu thu công nợ đối tác vào giao dịch Receivable (MOD-08, F11; BR-M08-132, BR-M08-133, BR-M08-221). CHỈ GHI THÊM (INV-01): không sửa, không xoá; phiếu đảo KHÔNG có dòng phân bổ riêng — phiếu gốc và phân bổ của nó giữ nguyên nhưng thôi tính vào công nợ.
-- Nguồn: doc/modules/MOD-08_giao-dich-folio/05_du-lieu.md (dòng bảng và đoạn "Các cột của PartnerReceiptAllocation") và 04_F11_*.md. Quy ước chung: A-10, A-59, A-60, A-62, A-64 (decisions.md).
-- Biến thể AUD2 (BR-M08-111): chỉ CreatedDate, CreatedUser; KHÔNG có UpdatedDate, UpdatedUser, Status. Duy nhất (PartnerReceiptId, TransactionId): một phiếu phân bổ vào mỗi giao dịch Receivable tối đa một dòng. Dòng phân bổ 0 KHÔNG ghi (Amount luôn > 0, BR-M08-221). Tối đa 200 dòng mỗi phiếu do máy chủ kiểm.
-- ◐ [CẦN XÁC NHẬN] Do AI đặt từ luật của SRS (chi tiết ở qs-MOD-08): CK_PartnerReceiptAllocation_Amount; chỉ mục thường IX_PartnerReceiptAllocation_TransactionId.
CREATE TABLE dbo.PartnerReceiptAllocation (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10), bất biến; cùng khách sạn với phiếu thu và giao dịch Receivable
    PartnerReceiptId              int             NOT NULL, -- phiếu thu được phân bổ
    TransactionId                 int             NOT NULL, -- giao dịch Receivable (Nature Payment, PaymentKind 3) của CÙNG đối tác (máy chủ kiểm, INV-16)
    Amount                        decimal(15,2)   NOT NULL, -- số nguyên đồng lớn hơn 0 và không vượt phần còn nợ của giao dịch (máy chủ kiểm, BR-M08-132)
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    CONSTRAINT PK_PartnerReceiptAllocation PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_PartnerReceiptAllocation_Amount CHECK (Amount > 0 AND Amount <= 9999999999999 AND Amount = FLOOR(Amount))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_PartnerReceiptAllocation_PartnerReceiptId_TransactionId ON dbo.PartnerReceiptAllocation (PartnerReceiptId, TransactionId);
CREATE NONCLUSTERED INDEX IX_PartnerReceiptAllocation_TransactionId ON dbo.PartnerReceiptAllocation (TransactionId); -- phần còn nợ của từng giao dịch Receivable (VW-20); huỷ Receivable chỉ khi chưa phân bổ (BR-M08-060) ◐
