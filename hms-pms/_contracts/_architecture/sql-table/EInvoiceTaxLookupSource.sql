-- EInvoiceTaxLookupSource — Nguồn tra cứu mã số thuế người mua (MOD-09, F-09-04; quyết định EInvoice #41): DÙNG CHUNG mọi khách sạn nên KHÔNG có HotelId.
-- HeadersEnc: danh sách header (tên + giá trị) dạng JSON, MÃ HOÁ bằng cột mã hoá của lõi (AES-256-GCM); giá trị không bao giờ trả về client và không ghi nhật ký.
-- Chỉ máy chủ gọi URL; chỉ https, cổng 443 hoặc 8443; máy chủ phải là TÊN MIỀN công khai (không IP viết thẳng, không localhost / tên nội bộ); máy chủ phân giải lại ở mỗi lần nối và nối thẳng vào địa chỉ đã kiểm (chặn nội bộ, IPv6 nhúng IPv4, 168.63.129.16), tắt chuyển hướng, giới hạn thời gian (một nguồn 1-30 giây, cả vòng 20 giây) và kích thước phản hồi.
-- ◐ [CẦN XÁC NHẬN] Do AI đặt (SRS không có bảng này): toàn bộ tên cột và ràng buộc.
CREATE TABLE dbo.EInvoiceTaxLookupSource (
    Id                            int             IDENTITY(1,1) NOT NULL,
    SortOrder                     int             NOT NULL, -- thứ tự gọi: số nhỏ gọi trước
    Name                          nvarchar(100)   NOT NULL, -- tên nguồn
    IsActive                      bit             NOT NULL CONSTRAINT DF_EInvoiceTaxLookupSource_IsActive DEFAULT (1),
    Method                        tinyint         NOT NULL CONSTRAINT DF_EInvoiceTaxLookupSource_Method DEFAULT (0), -- ETaxLookupMethod: 0 Get, 1 Post
    Url                           nvarchar(500)   NOT NULL, -- địa chỉ https, chứa {mst} (nguồn POST có thể để {mst} ở body)
    Body                          nvarchar(4000)  NULL,     -- khuôn nội dung gửi của nguồn POST
    HeadersEnc                    varbinary(8000) NULL,     -- JSON [{name,value}] mã hoá; NULL = không có header
    TimeoutSeconds                int             NOT NULL CONSTRAINT DF_EInvoiceTaxLookupSource_TimeoutSeconds DEFAULT (10),
    SuccessPath                   nvarchar(200)   NULL,     -- đường dẫn JSON của điều kiện thành công; lệnh Tạo / Sửa BẮT BUỘC có (cùng SuccessValue) — cột vẫn cho NULL để đọc được hàng ghi tay, hàng đó khi tra cứu chỉ xét mã HTTP
    SuccessValue                  nvarchar(200)   NULL,     -- giá trị mong đợi ở SuccessPath; lệnh Tạo / Sửa BẮT BUỘC có (xem SuccessPath)
    NamePath                      nvarchar(200)   NOT NULL, -- đường dẫn JSON của tên đơn vị
    AddressPath                   nvarchar(200)   NOT NULL, -- đường dẫn JSON của địa chỉ
    StatusPath                    nvarchar(200)   NULL,     -- đường dẫn JSON của tình trạng hoạt động
    EmailPath                     nvarchar(200)   NULL,     -- đường dẫn JSON của email
    LastTestOk                    bit             NULL,     -- kết quả lần «Gọi thử» gần nhất — do MÁY CHỦ ghi từ lần gọi thật trên nguồn đã lưu (không nhận từ client); đổi cấu hình gọi thì về NULL
    LastTestAt                    datetime2       NULL,     -- giờ lần «Gọi thử» gần nhất
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL,
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_EInvoiceTaxLookupSource PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_EInvoiceTaxLookupSource_Method CHECK (Method IN (0, 1)),
    CONSTRAINT CK_EInvoiceTaxLookupSource_Name CHECK (LEN(Name) > 0 AND Name = LTRIM(RTRIM(Name))),
    CONSTRAINT CK_EInvoiceTaxLookupSource_Url CHECK (Url LIKE N'https://%'),
    CONSTRAINT CK_EInvoiceTaxLookupSource_Timeout CHECK (TimeoutSeconds BETWEEN 1 AND 30),
    CONSTRAINT CK_EInvoiceTaxLookupSource_SortOrder CHECK (SortOrder >= 0)
);
