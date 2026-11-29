-- EInvoiceProviderConfig — Cấu hình nhà cung cấp hoá đơn điện tử của khách sạn: nhà cung cấp, mẫu số, ký hiệu, địa chỉ kết nối, tài khoản, khoảng hiệu lực, nhãn môi trường (MOD-09, F04). Khoá riêng của từng nhà cung cấp ở EInvoiceProviderConfigValue.
-- Nguồn: doc/modules/MOD-09_hoa-don-dien-tu/05_du-lieu.md và 04_F04_*.md (bảng Trường dữ liệu); BR-M09-012, BR-M09-069 đến BR-M09-074, BR-M09-116, BR-M09-117, BR-M09-150, BR-M09-151; quyết định D81, D90, A-100. Enum: EnvironmentLabel = EInvoiceEnvironment (enums.md). Quy ước chung: A-10, A-59, A-60, A-64 (decisions.md).
-- Không có chỉ mục duy nhất: SRS chỉ đòi khoảng hiệu lực của dòng IsActive không giao nhau trong một khách sạn (BR-M09-070) — cần đọc các dòng khác nên máy chủ kiểm, KHÔNG đặt ở DB. KHÔNG xoá dòng: đóng bằng EffectiveTo hoặc tắt IsActive (BR-M09-071). Đổi nhà cung cấp là thêm dòng mới (BR-M09-119). Trạng thái là IsActive theo SRS (không có Status). AUD4.
-- ApiSecretEnc: khoá hoặc mật khẩu MÃ HOÁ bằng cột mã hoá của lõi (AES-256-GCM, khoá chủ Crypto__PartnerKeyEncryptionKey), KHÔNG hiện lại ở màn cấu hình (A-100, thay D90 và BR-M09-073, BR-M09-150 ở điểm lưu và hiển thị). ApiUsername, ApiSecretEnc, EnvironmentLabel cho phép NULL ở lớp lưu trữ (CR-01, BR-M09-069, BR-M09-117, BR-M09-151); bắt buộc theo bộ chuyển đổi do máy chủ kiểm. ProviderCode chọn trong danh sách bộ chuyển đổi đã cài (MINVOICE, FAST, VIETTEL) do máy chủ kiểm, KHÔNG CHECK miền (BR-M09-074).
-- ◐ [CẦN XÁC NHẬN] Do AI đặt từ luật của SRS (SRS không viết CHECK; chi tiết ở qs-MOD-09): CK_EInvoiceProviderConfig_ProviderCode, _TemplateNo, _SeriesSymbol, _ApiEndpoint, _EnvironmentLabel, _EffectiveTo; chỉ mục thường IX_EInvoiceProviderConfig_HotelId_IsActive_EffectiveFrom.
CREATE TABLE dbo.EInvoiceProviderConfig (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bằng khách sạn đã chọn, bất biến sau khi tạo (BR-M09-001)
    ProviderCode                  nvarchar(50)    NOT NULL, -- mã nhà cung cấp chọn trong danh sách bộ chuyển đổi đã cài, không nhập tự do; khoá sau khi có hoá đơn dùng (BR-M09-069, BR-M09-072, BR-M09-074)
    TemplateNo                    nvarchar(20)    NOT NULL, -- mẫu số hoá đơn mặc định; khoá sau khi có hoá đơn dùng (BR-M09-069, BR-M09-072)
    SeriesSymbol                  nvarchar(20)    NOT NULL, -- ký hiệu hoá đơn mặc định; khoá sau khi có hoá đơn dùng (BR-M09-069, BR-M09-072)
    ApiEndpoint                   nvarchar(500)   NOT NULL, -- địa chỉ kết nối tuyệt đối bắt đầu bằng https:// (ngoại lệ http://localhost hoặc http://127.0.0.1 chỉ khi môi trường Thử), vì tên đăng nhập, khoá và token đi qua địa chỉ này (BR-M09-069)
    ApiUsername                   nvarchar(200)   NULL,     -- tên đăng nhập; bắt buộc khi bộ chuyển đổi khai bắt buộc (ba bộ đầu tiên đều bắt buộc, BR-M09-151); trống được ở lớp lưu trữ (CR-01)
    ApiSecretEnc                  varbinary(3072) NULL,     -- khoá hoặc mật khẩu (bản rõ tối đa 1000 ký tự) mã hoá bằng cột mã hoá của lõi, không hiện lại; NULL = chưa đặt (BR-M09-012, BR-M09-151, A-100); trống được ở lớp lưu trữ (CR-01)
    IsActive                      bit             NOT NULL CONSTRAINT DF_EInvoiceProviderConfig_IsActive DEFAULT (1), -- true = áp dụng; hiệu lực tại T là IsActive true, EffectiveFrom không sau T và (EffectiveTo trống hoặc T trước EffectiveTo) (BR-M09-070)
    EffectiveFrom                 datetime2       NOT NULL, -- bắt đầu hiệu lực, giờ Việt Nam UTC+7; mặc định lúc tạo (BR-M09-070)
    EffectiveTo                   datetime2       NULL,     -- kết thúc hiệu lực; trống = đang áp dụng; lớn hơn EffectiveFrom (BR-M09-070)
    EnvironmentLabel              tinyint         NULL,     -- EInvoiceEnvironment: 0 Thu (Thử), 1 That (Thật); bắt buộc chọn ở màn hình, không có DEFAULT; nhãn trống được coi là Thử (BR-M09-117)
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,     -- điền từ lần sửa đầu tiên
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_EInvoiceProviderConfig PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_EInvoiceProviderConfig_ProviderCode CHECK (LEN(ProviderCode) > 0 AND ProviderCode = LTRIM(RTRIM(ProviderCode))),
    CONSTRAINT CK_EInvoiceProviderConfig_TemplateNo CHECK (LEN(TemplateNo) > 0 AND TemplateNo = LTRIM(RTRIM(TemplateNo))),
    CONSTRAINT CK_EInvoiceProviderConfig_SeriesSymbol CHECK (LEN(SeriesSymbol) > 0 AND SeriesSymbol = LTRIM(RTRIM(SeriesSymbol))),
    CONSTRAINT CK_EInvoiceProviderConfig_ApiEndpoint CHECK (ApiEndpoint LIKE N'https://_%' OR ((EnvironmentLabel IS NULL OR EnvironmentLabel = 0) AND (ApiEndpoint LIKE N'http://localhost%' OR ApiEndpoint LIKE N'http://127.0.0.1%'))), -- BR-M09-069: https bắt buộc, ngoại lệ máy cục bộ chỉ khi Thử (nhãn trống tính là Thử, BR-M09-117)
    CONSTRAINT CK_EInvoiceProviderConfig_EnvironmentLabel CHECK (EnvironmentLabel IS NULL OR EnvironmentLabel IN (0, 1)),
    CONSTRAINT CK_EInvoiceProviderConfig_EffectiveTo CHECK (EffectiveTo IS NULL OR EffectiveTo > EffectiveFrom) -- BR-M09-070
);
CREATE NONCLUSTERED INDEX IX_EInvoiceProviderConfig_HotelId_IsActive_EffectiveFrom ON dbo.EInvoiceProviderConfig (HotelId, IsActive, EffectiveFrom); -- tìm cấu hình hiệu lực tại thời điểm T của khách sạn lúc ký, kiểm khoảng hiệu lực giao nhau, danh sách cấu hình (BR-M09-014, BR-M09-070) ◐
