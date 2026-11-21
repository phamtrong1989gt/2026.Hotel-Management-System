-- EInvoiceItem — Dòng hoá đơn: mỗi giao dịch Revenue của bill là một dòng, hoặc một dòng gộp nhiều giao dịch (MOD-09, F01 lập nháp; chép nguyên cho hoá đơn điều chỉnh, thay thế ở F03).
-- Nguồn: doc/modules/MOD-09_hoa-don-dien-tu/05_du-lieu.md và 04_F01_*.md (bảng Trường dữ liệu); BR-M09-004, BR-M09-007, BR-M09-021, BR-M09-098, BR-M09-108, BR-M09-128; hợp đồng 03 INV-23. Quy ước chung: A-10, A-59, A-60, A-64 (decisions.md).
-- Biến thể AUD2 (05_du-lieu.md "Bảng log: chỉ ghi CreatedDate, CreatedUser"): KHÔNG có UpdatedDate, UpdatedUser, Status. Dòng của nháp sửa và xoá được (Mô tả, Mã hàng, Đơn vị tính; bỏ bill); từ Signed bất biến (BR-M09-004). Duy nhất (EInvoiceId, [LineNo]). Enum: TaxRateType = ETaxRateType (enums.md).
-- Tên cột LineNo trùng từ khoá T-SQL LINENO nên viết [LineNo] (mọi chỗ gọi cột này phải đặt trong ngoặc vuông). Tiền VND decimal(15,2) đồng nguyên (DC-11, BR-M09-007); UnitPrice chỉ để hiển thị nên không ràng buộc đồng nguyên.
-- ◐ [CẦN XÁC NHẬN] Do AI đặt từ luật của SRS (SRS không viết CHECK; chi tiết ở qs-MOD-09): CK_EInvoiceItem_LineNo, _Description, _Unit, _TaxRateType, _WholeVnd, _IsDiscountLine; chỉ mục thường IX_EInvoiceItem_TransactionId.
CREATE TABLE dbo.EInvoiceItem (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bằng HotelId của hoá đơn, bất biến (BR-M09-001)
    EInvoiceId                    int             NOT NULL, -- hoá đơn cha (EInvoice); không khoá ngoại; xoá cứng cùng nháp (BR-M09-033)
    [LineNo]                      int             NOT NULL, -- số dòng từ 1, theo thứ tự (ReservationId, Folio với sổ quỹ chung trước, Page, DateSystem, mã giao dịch); dòng gộp theo giao dịch nguồn đầu tiên (BR-M09-021, BR-M09-098)
    Description                   nvarchar(500)   NOT NULL, -- mô tả dòng, tối đa 500 ký tự; sửa được ở nháp (BR-M09-021, BR-M09-098)
    ItemCode                      nvarchar(50)    NULL,     -- mã hàng chụp lúc lập nháp từ Service.Code (VW-07) của dịch vụ nguồn; sửa được ở nháp; bắt buộc khi bộ chuyển đổi cần mã hàng (BR-M09-120, BR-M09-128); nội bộ
    Unit                          nvarchar(50)    NOT NULL, -- đơn vị tính; mặc định tên đơn vị của dịch vụ (VW-10), không đọc được thì "Lần"; sửa được ở nháp (BR-M09-021)
    Quantity                      decimal(10,3)   NOT NULL, -- Quantity của giao dịch; dòng gộp là tổng Quantity của các giao dịch nguồn; không sửa (BR-M09-021, BR-M09-098)
    UnitPrice                     decimal(15,2)   NOT NULL, -- AmountBeforeTax chia Quantity làm tròn 2 chữ số, chỉ để hiển thị; không sửa (BR-M09-021)
    AmountBeforeTax               decimal(15,2)   NOT NULL, -- Total của giao dịch chia (1 + TaxRate/100), làm tròn nửa lên theo giá trị tuyệt đối rồi giữ dấu; dòng gộp là tổng các giao dịch nguồn (BR-M09-007, BR-M09-098)
    TaxRateType                   tinyint         NOT NULL, -- ETaxRateType: 0 Percent0, 1 Percent5, 2 Percent8, 3 Percent10, 4 KCT_KhongChiuThue, 5 KKKNT_KhongKeKhai; tra từ EInvoiceTaxRateMap, ghi cứng lúc ký (BR-M09-023)
    TaxAmount                     decimal(15,2)   NOT NULL, -- Total trừ AmountBeforeTax của giao dịch; dòng gộp là tổng các giao dịch nguồn (BR-M09-007, BR-M09-098)
    TransactionId                 int             NULL,     -- giao dịch nguồn (Transaction, MOD-08) của dòng không gộp, để truy vết đối soát; trống ở dòng gộp (nguồn ở EInvoiceItemSource); không khoá ngoại (BR-M09-021, BR-M09-098)
    TransactionItemId             int             NULL,     -- dòng sản phẩm của giao dịch (TransactionItem, MOD-08); LUÔN trống ở giai đoạn 1 vì mỗi giao dịch một dòng (BR-M09-021)
    IsDiscountLine                bit             NOT NULL CONSTRAINT DF_EInvoiceItem_IsDiscountLine DEFAULT (0), -- true khi dòng lấy từ giao dịch có IsDiscountTrans (giảm giá toàn đơn); false ở dòng gộp và mọi dòng khác; để bộ chuyển đổi gửi dòng chiết khấu chuyên dụng (BR-M09-108)
    CreatedDate                   datetime2       NOT NULL, -- thời điểm ghi, giờ Việt Nam UTC+7 (BR-M09-002)
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    CONSTRAINT PK_EInvoiceItem PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_EInvoiceItem_LineNo CHECK ([LineNo] >= 1),
    CONSTRAINT CK_EInvoiceItem_Description CHECK (LEN(Description) > 0), -- không rỗng; KHÔNG ép đã bỏ khoảng trắng cuối vì mô tả bị cắt ở 500 ký tự có thể kết thúc bằng khoảng trắng (BR-M09-021)
    CONSTRAINT CK_EInvoiceItem_Unit CHECK (LEN(Unit) > 0),
    CONSTRAINT CK_EInvoiceItem_TaxRateType CHECK (TaxRateType IN (0, 1, 2, 3, 4, 5)),
    CONSTRAINT CK_EInvoiceItem_WholeVnd CHECK (AmountBeforeTax = FLOOR(AmountBeforeTax) AND TaxAmount = FLOOR(TaxAmount)), -- BR-M09-007: đồng nguyên
    CONSTRAINT CK_EInvoiceItem_IsDiscountLine CHECK (IsDiscountLine = 0 OR TransactionId IS NOT NULL) -- BR-M09-108: dòng gộp (TransactionId trống) không là dòng chiết khấu
);
CREATE UNIQUE NONCLUSTERED INDEX UX_EInvoiceItem_EInvoiceId_LineNo ON dbo.EInvoiceItem (EInvoiceId, [LineNo]); -- mỗi hoá đơn một số dòng một lần (05_du-lieu.md)
CREATE NONCLUSTERED INDEX IX_EInvoiceItem_TransactionId ON dbo.EInvoiceItem (TransactionId); -- truy vết giao dịch nguồn: kiểm lệch nguồn NA-30 (a), tìm hoá đơn chứa giao dịch (BR-M09-106, M09-F06-VIEW_LOCKS) ◐
