-- EInvoiceSetting — Thiết lập hoá đơn điện tử của khách sạn: trần dòng và trần đơn mỗi hoá đơn (CF-14), số ngày cảnh báo lập chậm (CF-23), số lần phát hành tối đa, thời hạn lưu chứng từ (CF-09), có gửi số giấy tờ người mua lên nhà cung cấp (MOD-09, F04).
-- Nguồn: doc/modules/MOD-09_hoa-don-dien-tu/05_du-lieu.md và 04_F04_*.md (bảng Trường dữ liệu); BR-M09-015, BR-M09-051, BR-M09-075, BR-M09-099, BR-M09-102, BR-M09-129; hợp đồng 03 mục 2.3 (0.4.41, D89). Quy ước chung: A-10, A-59, A-60, A-62, A-64 (decisions.md).
-- Mỗi khách sạn TỐI ĐA MỘT dòng: duy nhất HotelId. Chưa có dòng thì dùng mặc định 100, 20, 3, 5, 10, false (CR-07, BR-M09-075) — KHÔNG tạo dòng tự động; tạo khi lưu thiết lập lần đầu. Đổi trần chỉ áp cho lần lập hoặc sửa nháp sau. AUD4, KHÔNG có Status.
-- ◐ [CẦN XÁC NHẬN] Do AI đặt từ luật của SRS (SRS không viết CHECK; chi tiết ở qs-MOD-09): CK_EInvoiceSetting_MaxLinesPerInvoice, _MaxOrdersPerInvoice, _LateInvoiceWarnDays, _MaxIssueAttempts, _RetentionYears (khoảng lấy từ cột Giới hạn; cận dưới 5 năm của RetentionYears chờ kế toán thuế, OQ-M09-065).
CREATE TABLE dbo.EInvoiceSetting (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); duy nhất trong bảng, bất biến sau khi tạo (BR-M09-001, BR-M09-075)
    MaxLinesPerInvoice            int             NOT NULL CONSTRAINT DF_EInvoiceSetting_MaxLinesPerInvoice DEFAULT (100), -- CF-14: số dòng tối đa mỗi hoá đơn, 1..500; vượt thì tách nhiều nháp (BR-M09-075, BR-M09-099)
    MaxOrdersPerInvoice           int             NOT NULL CONSTRAINT DF_EInvoiceSetting_MaxOrdersPerInvoice DEFAULT (20), -- CF-14: số đơn tối đa mỗi hoá đơn, 1..100 (BR-M09-075, BR-M09-099)
    LateInvoiceWarnDays           int             NULL CONSTRAINT DF_EInvoiceSetting_LateInvoiceWarnDays DEFAULT (3), -- CF-23: số ngày cảnh báo lập hoá đơn chậm, 1..365; TRỐNG = không cảnh báo (BR-M09-075, BR-M09-102)
    MaxIssueAttempts              int             NOT NULL CONSTRAINT DF_EInvoiceSetting_MaxIssueAttempts DEFAULT (5), -- số lần phát hành tối đa của một hoá đơn, 1..10 (BR-M09-051, BR-M09-075)
    RetentionYears                int             NOT NULL CONSTRAINT DF_EInvoiceSetting_RetentionYears DEFAULT (10), -- CF-09: số năm lưu chứng từ tính từ LegalInvoiceDate, 1..50; cận dưới 5 năm chờ kế toán thuế (BR-M09-015, BR-M09-075, OQ-M09-065)
    SendBuyerIdToProvider         bit             NOT NULL CONSTRAINT DF_EInvoiceSetting_SendBuyerIdToProvider DEFAULT (0), -- true thì bộ chuyển đổi khai nhận trường người mua mở rộng mới gửi số giấy tờ người mua lên nhà cung cấp; false thì không gửi (D89, BR-M09-129)
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,     -- điền từ lần sửa đầu tiên
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_EInvoiceSetting PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_EInvoiceSetting_MaxLinesPerInvoice CHECK (MaxLinesPerInvoice BETWEEN 1 AND 500),
    CONSTRAINT CK_EInvoiceSetting_MaxOrdersPerInvoice CHECK (MaxOrdersPerInvoice BETWEEN 1 AND 100),
    CONSTRAINT CK_EInvoiceSetting_LateInvoiceWarnDays CHECK (LateInvoiceWarnDays IS NULL OR LateInvoiceWarnDays BETWEEN 1 AND 365),
    CONSTRAINT CK_EInvoiceSetting_MaxIssueAttempts CHECK (MaxIssueAttempts BETWEEN 1 AND 10),
    CONSTRAINT CK_EInvoiceSetting_RetentionYears CHECK (RetentionYears BETWEEN 1 AND 50)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_EInvoiceSetting_HotelId ON dbo.EInvoiceSetting (HotelId); -- mỗi khách sạn tối đa một dòng (05_du-lieu.md, BR-M09-075)
