-- EInvoiceTaxSummary — Tổng hợp thuế của hoá đơn theo từng loại thuế suất: mỗi loại một dòng (MOD-09, F01 lập nháp; ghi cứng lại lần cuối lúc ký ở F02).
-- Nguồn: doc/modules/MOD-09_hoa-don-dien-tu/05_du-lieu.md và 04_F01_*.md (bảng Trường dữ liệu); BR-M09-004, BR-M09-007, BR-M09-024, BR-M09-043; hợp đồng 03 INV-23. Quy ước chung: A-10, A-59, A-60, A-64 (decisions.md).
-- Biến thể theo SRS: bảng dẫn xuất 1-1 với hoá đơn cha, KHÔNG audit và KHÔNG có Status ("Audit: không", quy ước từ điển dữ liệu); ghi cứng, không tính lúc đọc (BR-M09-024). Xoá cùng nháp, bất biến từ Signed. Duy nhất (EInvoiceId, TaxRateType). Enum: TaxRateType = ETaxRateType (enums.md). Tiền VND decimal(15,2) đồng nguyên (DC-11).
-- ◐ [CẦN XÁC NHẬN] Do AI đặt từ luật của SRS (SRS không viết CHECK; chi tiết ở qs-MOD-09): CK_EInvoiceTaxSummary_TaxRateType, CK_EInvoiceTaxSummary_WholeVnd.
CREATE TABLE dbo.EInvoiceTaxSummary (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bằng HotelId của hoá đơn, bất biến (BR-M09-001)
    EInvoiceId                    int             NOT NULL, -- hoá đơn cha (EInvoice); không khoá ngoại
    TaxRateType                   tinyint         NOT NULL, -- ETaxRateType: 0 Percent0, 1 Percent5, 2 Percent8, 3 Percent10, 4 KCT_KhongChiuThue, 5 KKKNT_KhongKeKhai; mỗi giá trị tối đa một dòng cho mỗi hoá đơn (BR-M09-024)
    TotalAmountBeforeTax          decimal(15,2)   NOT NULL, -- tổng AmountBeforeTax các dòng cùng mức (BR-M09-024)
    TotalTaxAmount                decimal(15,2)   NOT NULL, -- tổng TaxAmount các dòng cùng mức (BR-M09-024)
    CONSTRAINT PK_EInvoiceTaxSummary PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_EInvoiceTaxSummary_TaxRateType CHECK (TaxRateType IN (0, 1, 2, 3, 4, 5)),
    CONSTRAINT CK_EInvoiceTaxSummary_WholeVnd CHECK (TotalAmountBeforeTax = FLOOR(TotalAmountBeforeTax) AND TotalTaxAmount = FLOOR(TotalTaxAmount)) -- BR-M09-007: đồng nguyên
);
CREATE UNIQUE NONCLUSTERED INDEX UX_EInvoiceTaxSummary_EInvoiceId_TaxRateType ON dbo.EInvoiceTaxSummary (EInvoiceId, TaxRateType); -- mỗi loại thuế suất tối đa một dòng trong một hoá đơn (05_du-lieu.md)
