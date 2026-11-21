-- EInvoiceProviderConfigValue — Giá trị các khoá RIÊNG của nhà cung cấp trong một cấu hình: mỗi khoá một dòng (MOD-09, F04).
-- Nguồn: doc/modules/MOD-09_hoa-don-dien-tu/05_du-lieu.md và 04_F04_*.md (bảng Trường dữ liệu); BR-M09-012, BR-M09-072, BR-M09-073, BR-M09-116, BR-M09-150, BR-M09-152; quyết định D81, D90. Quy ước chung: A-10, A-59, A-60, A-64 (decisions.md).
-- Duy nhất (ProviderConfigId, KeyName). AUD4, KHÔNG có Status. Value lưu NGUYÊN văn, KHÔNG mã hoá, hiện đầy đủ ở màn cấu hình (D90, BR-M09-012, BR-M09-150). Danh sách KeyName hợp lệ do bộ chuyển đổi của cấu hình khai (BR-M09-111 mục 14) nên máy chủ kiểm, KHÔNG CHECK miền; khoá bắt buộc mà thiếu thì không lưu (máy chủ kiểm, BR-M09-116).
-- ◐ [CẦN XÁC NHẬN] Do AI đặt (SRS không viết CHECK; chi tiết ở qs-MOD-09): CK_EInvoiceProviderConfigValue_KeyName.
CREATE TABLE dbo.EInvoiceProviderConfigValue (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bằng HotelId của cấu hình, bất biến sau khi tạo (BR-M09-001)
    ProviderConfigId              int             NOT NULL, -- cấu hình cha (EInvoiceProviderConfig) cùng HotelId; không khoá ngoại (BR-M09-116)
    KeyName                       nvarchar(50)    NOT NULL, -- tên khoá riêng, thuộc danh sách khoá của bộ chuyển đổi của cấu hình (BR-M09-116)
    Value                         nvarchar(2000)  NULL,     -- giá trị khoá, lưu nguyên văn; để trống khi sửa nghĩa là xoá giá trị, riêng khoá bắt buộc thì không lưu (BR-M09-012, BR-M09-116)
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,     -- điền từ lần sửa đầu tiên
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_EInvoiceProviderConfigValue PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_EInvoiceProviderConfigValue_KeyName CHECK (LEN(KeyName) > 0 AND KeyName = LTRIM(RTRIM(KeyName)))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_EInvoiceProviderConfigValue_ProviderConfigId_KeyName ON dbo.EInvoiceProviderConfigValue (ProviderConfigId, KeyName); -- mỗi khoá một dòng trong một cấu hình (05_du-lieu.md, BR-M09-116)
