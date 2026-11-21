-- EInvoiceProviderRef — Mã định danh của nhà cung cấp ngoài mã chính EInvoice.ProviderInvoiceId: mỗi dòng một cặp (RefKey, RefValue) do bộ chuyển đổi ghi (MOD-09, F02 ký và phát hành).
-- Nguồn: doc/modules/MOD-09_hoa-don-dien-tu/05_du-lieu.md và 04_F02_*.md (bảng Trường dữ liệu); BR-M09-004, BR-M09-115, BR-M09-123; quyết định D81. Quy ước chung: A-10, A-59, A-60, A-64 (decisions.md).
-- Biến thể AUD2 (05_du-lieu.md): chỉ CreatedDate, CreatedUser; KHÔNG có UpdatedDate, UpdatedUser, Status. CHỈ GHI THÊM, không bao giờ sửa hay xoá (BR-M09-004, BR-M09-115): một cặp ghi một lần; ghi lại cùng giá trị thì bỏ qua, ghi giá trị khác thì từ chối (máy chủ kiểm). Duy nhất (EInvoiceId, RefKey). Không công bố VW-12.
-- ◐ [CẦN XÁC NHẬN] Do AI đặt (SRS không viết CHECK; chi tiết ở qs-MOD-09): CK_EInvoiceProviderRef_RefKey, CK_EInvoiceProviderRef_RefValue. RefKey không CHECK miền: danh sách khoá do từng bộ chuyển đổi khai (mục 19 của bảng khả năng, BR-M09-111).
CREATE TABLE dbo.EInvoiceProviderRef (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bằng HotelId của hoá đơn, bất biến (BR-M09-001)
    EInvoiceId                    int             NOT NULL, -- hoá đơn đang phát hành (EInvoice) cùng HotelId; không khoá ngoại
    RefKey                        nvarchar(50)    NOT NULL, -- tên mã do bộ chuyển đổi đặt theo khai ở mục 19 của bảng khả năng (BR-M09-115, BR-M09-123)
    RefValue                      nvarchar(500)   NOT NULL, -- mã nhà cung cấp trả; ghi một lần, không sửa, không xoá (BR-M09-115)
    CreatedDate                   datetime2       NOT NULL, -- thời điểm ghi, giờ Việt Nam UTC+7; chỉ ghi thêm
    CreatedUser                   int             NOT NULL, -- người bấm nút dẫn tới lệnh; 0 = Hệ thống (A-59)
    CONSTRAINT PK_EInvoiceProviderRef PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_EInvoiceProviderRef_RefKey CHECK (LEN(RefKey) > 0 AND RefKey = LTRIM(RTRIM(RefKey))),
    CONSTRAINT CK_EInvoiceProviderRef_RefValue CHECK (LEN(RefValue) > 0)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_EInvoiceProviderRef_EInvoiceId_RefKey ON dbo.EInvoiceProviderRef (EInvoiceId, RefKey); -- mỗi khoá một dòng cho một hoá đơn (05_du-lieu.md, BR-M09-115)
