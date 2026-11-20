-- Partner — Đối tác (MOD-03, M03-F02). Mỗi đối tác thuộc đúng một nhóm nguồn khách cùng khách sạn (BR-M03-017); là người mua hoá đơn khi lập cho đối tác (BR-M03-038).
-- Nguồn: doc/modules/MOD-03_khach-hang-doi-tac/05_du-lieu.md và 04_F02_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- Duy nhất theo khách sạn, vĩnh viễn, tính cả Ngừng sử dụng: (HotelId, Code) (BR-M03-019). Name KHÔNG duy nhất, chỉ cảnh báo mềm (BR-M03-021). Mỗi khách sạn tối đa MỘT đối tác IsDefault true (BR-M03-035): chỉ mục duy nhất LỌC theo IsDefault = 1 — ngoại lệ có chủ đích của quy ước "không lọc" ở A-60 (◐ SRS không liệt kê trong cột ràng buộc duy nhất; xem qs-MOD-03). Không có enum.
-- KHÔNG có dữ liệu khởi tạo ở tệp này: đối tác "Khách lẻ" (Code KHACH_LE, IsDefault true) do quản trị viên tạo tay ở TỪNG khách sạn, sau khi có nhóm KHACH_LE (05_du-lieu.md, OQ-M03-035); tệp bảng không biết HotelId nào (A-64). KHÔNG có cột Note (OQ-M03-001 [CẦN XÁC NHẬN]).
-- KHÔNG đặt CHECK dạng Email / TaxCode / Phone: dữ liệu cũ sai dạng vẫn lưu được khi không đổi (BR-M03-026, BR-M03-171); máy chủ kiểm. Address 200 ký tự theo từ điển dữ liệu (OQ-M03-007 [CẦN XÁC NHẬN]).
CREATE TABLE dbo.Partner (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến sau khi tạo (BR-M03-001)
    PartnerGroupId                int             NOT NULL, -- nhóm nguồn khách cùng HotelId, nhóm đang Sử dụng khi chọn mới (BR-M03-017, INV-37); không khoá ngoại
    Code                          nvarchar(50)    NOT NULL,
    Name                          nvarchar(200)   NOT NULL,
    TaxCode                       nvarchar(20)    NULL, -- bằng giới hạn người mua của hoá đơn (BR-M03-170); cảnh báo mềm khi không đủ 10 hoặc 13 chữ số (BR-M03-171)
    Phone                         nvarchar(20)    NULL,
    Email                         nvarchar(100)   NULL,
    Address                       nvarchar(200)   NULL, -- OQ-M03-007
    IsDefault                     bit             NOT NULL CONSTRAINT DF_Partner_IsDefault DEFAULT (0), -- true = đối tác mặc định "Khách lẻ"; không nhập trên form, hệ thống đặt khi Code là KHACH_LE (BR-M03-035, OQ-M03-035)
    Status                        bit             NOT NULL CONSTRAINT DF_Partner_Status DEFAULT (1), -- mặc định true (BR-M03-031, OQ-M03-002)
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_Partner PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_Partner_Code CHECK (LEN(Code) > 0 AND Code = LTRIM(RTRIM(Code))),
    CONSTRAINT CK_Partner_Name CHECK (LEN(Name) > 0 AND Name = LTRIM(RTRIM(Name))),
    CONSTRAINT CK_Partner_IsDefault_Status CHECK (IsDefault = 0 OR Status = 1) -- đối tác mặc định không được ngừng sử dụng (BR-M03-036)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_Partner_HotelId_Code ON dbo.Partner (HotelId, Code);
CREATE UNIQUE NONCLUSTERED INDEX UX_Partner_HotelId_IsDefault ON dbo.Partner (HotelId) WHERE IsDefault = 1; -- tối đa một đối tác mặc định mỗi khách sạn (BR-M03-035)
CREATE NONCLUSTERED INDEX IX_Partner_PartnerGroupId ON dbo.Partner (PartnerGroupId); -- đếm tham chiếu khi xoá nhóm (BR-M03-013, DC-12)
CREATE NONCLUSTERED INDEX IX_Partner_HotelId_Name ON dbo.Partner (HotelId, Name); -- tìm trùng mềm theo Name / TaxCode / Phone trong một khách sạn (BR-M03-022)
CREATE NONCLUSTERED INDEX IX_Partner_HotelId_TaxCode ON dbo.Partner (HotelId, TaxCode);
CREATE NONCLUSTERED INDEX IX_Partner_HotelId_Phone ON dbo.Partner (HotelId, Phone);
