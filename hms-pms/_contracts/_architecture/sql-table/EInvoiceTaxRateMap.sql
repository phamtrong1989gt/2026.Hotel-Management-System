-- EInvoiceTaxRateMap — Ánh xạ mức thuế suất của giao dịch (TaxRate, phần trăm) sang loại thuế suất của hoá đơn (TaxRateType) theo từng khách sạn (MOD-09, F05).
-- Nguồn: doc/modules/MOD-09_hoa-don-dien-tu/05_du-lieu.md và 04_F05_*.md (bảng Trường dữ liệu); BR-M09-023, BR-M09-078 đến BR-M09-083, BR-M09-130; hợp đồng 03 mục 2.3 (bảng mới), DC-04, GAP-17. Enum: TaxRateType = ETaxRateType (enums.md). Quy ước chung: A-10, A-59, A-60, A-64 (decisions.md).
-- Duy nhất (HotelId, TaxRate): mỗi mức thuế ánh xạ một loại duy nhất trong khách sạn (BR-M09-078). KHÔNG ánh xạ ngầm và KHÔNG có dữ liệu khởi tạo: nút Thêm ba mức phổ biến chỉ thêm 5, 8, 10 theo thao tác của người dùng, mức 0 do kế toán tự chọn (BR-M09-080). Xoá ánh xạ là xoá CỨNG sau xác nhận (BR-M09-081), nên không có Status. AUD4. Nội bộ, không công bố VW-12.
-- ◐ [CẦN XÁC NHẬN] Do AI đặt từ luật của SRS (SRS không viết CHECK; chi tiết ở qs-MOD-09): CK_EInvoiceTaxRateMap_TaxRate, _TaxRateType, _Pair (cặp hợp lệ của BR-M09-079 nên bảng chỉ nhận mức 0, 5, 8, 10; OQ-M09-003 còn mở).
CREATE TABLE dbo.EInvoiceTaxRateMap (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bằng khách sạn đã chọn, bất biến sau khi tạo (BR-M09-001)
    TaxRate                       decimal(5,3)    NOT NULL, -- mức thuế suất của giao dịch, phần trăm 0..100, tối đa 3 chữ số thập phân (DC-04, GAP-17); không đổi khi sửa (BR-M09-078)
    TaxRateType                   tinyint         NOT NULL, -- ETaxRateType: 0 Percent0, 1 Percent5, 2 Percent8, 3 Percent10, 4 KCT_KhongChiuThue, 5 KKKNT_KhongKeKhai (BR-M09-078, BR-M09-079)
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,     -- điền từ lần sửa đầu tiên
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_EInvoiceTaxRateMap PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_EInvoiceTaxRateMap_TaxRate CHECK (TaxRate BETWEEN 0 AND 100),
    CONSTRAINT CK_EInvoiceTaxRateMap_TaxRateType CHECK (TaxRateType IN (0, 1, 2, 3, 4, 5)),
    CONSTRAINT CK_EInvoiceTaxRateMap_Pair CHECK ((TaxRateType = 0 AND TaxRate = 0) OR (TaxRateType = 1 AND TaxRate = 5) OR (TaxRateType = 2 AND TaxRate = 8) OR (TaxRateType = 3 AND TaxRate = 10) OR (TaxRateType IN (4, 5) AND TaxRate = 0)) -- BR-M09-079: Percent0 chỉ với 0; Percent5 với 5; Percent8 với 8; Percent10 với 10; KCT_KhongChiuThue và KKKNT_KhongKeKhai chỉ với 0
);
CREATE UNIQUE NONCLUSTERED INDEX UX_EInvoiceTaxRateMap_HotelId_TaxRate ON dbo.EInvoiceTaxRateMap (HotelId, TaxRate); -- mỗi mức thuế một ánh xạ trong khách sạn; trùng thì "Mức thuế đã được ánh xạ" (BR-M09-078)
