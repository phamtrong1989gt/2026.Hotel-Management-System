-- Customer — Khách hàng (MOD-03, M03-F03; cột ẩn danh hoá M03-F05, gộp khách M03-F07, sao chép M03-F08). Hồ sơ tách theo khách sạn, không dùng chung (D75, BR-M03-136).
-- Nguồn: doc/modules/MOD-03_khach-hang-doi-tac/05_du-lieu.md và 04_F03_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md). Enum: ESex, EIdentificationType (enums.md).
-- KHÔNG có Code, KHÔNG có cột Status [LỆCH: OQ-M03-003], KHÔNG có ràng buộc duy nhất: hai khách cùng FullName là hợp lệ, trùng giấy tờ / điện thoại chỉ cảnh báo mềm (BR-M03-049, BR-M03-053). Chỉ mục thường cho so trùng và tìm theo số giấy tờ / điện thoại trong một HotelId (BR-M03-050).
-- IdentificationCard lưu ở dạng đã chuẩn hoá (chữ hoa, bỏ khoảng trắng và dấu gạch ngang; BR-M03-161), KHÔNG mã hoá, KHÔNG có cột dẫn xuất (D90, BR-M03-050, BR-M03-178). Phone lưu đúng như nhập; chuẩn hoá chỉ khi so trùng (BR-M03-162). Email KHÔNG có CHECK dạng: dữ liệu cũ sai dạng vẫn lưu được khi không đổi (BR-M03-046, OQ-M03-047).
-- Ẩn danh hoá / gộp ghi đè bảy cột FullName, IdentificationCard, Birthday, Phone, Email, Address, Note (BR-M03-088, BR-M03-129) nên sáu cột sau để NULL được; DB KHÔNG đặt CHECK trạng thái đã ẩn danh vì giá trị che và phạm vi che còn chờ pháp chế (Q-05, PC-4, OQ-M03-023). Lý do ẩn danh hoá / gộp lưu ở nhật ký của core, không phải cột ở đây.
-- ◐ CHECK dưới đây do AI suy từ luật cứng một dòng của SRS (xem qs-MOD-03): CK_Customer_IdentificationCard, CK_Customer_IdDocPair, CK_Customer_Birthday, CK_Customer_IdDocRevision, CK_Customer_MergedIntoId_Self, CK_Customer_MergedIntoId_Anonymized.
CREATE TABLE dbo.Customer (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến sau khi tạo (BR-M03-001)
    FullName                      nvarchar(100)   NOT NULL, -- cắt và gộp khoảng trắng khi lưu (BR-M03-164); sau ẩn danh hoá / gộp là "ĐÃ ẨN DANH" (BR-M03-088)
    Sex                           tinyint         NOT NULL, -- ESex: 0 Nam, 1 Nữ, 2 Khác (BR-M03-041)
    NationalityId                 int             NOT NULL, -- quốc tịch (bảng lõi Nationality do SSO đồng bộ, A-58); chỉ quốc tịch Sử dụng khi chọn mới; không khoá ngoại
    IdentificationCard            nvarchar(50)    NULL, -- số giấy tờ đã chuẩn hoá, tối đa 50 ký tự (BR-M03-043, BR-M03-161); NULL = không có số
    IdentificationType            tinyint         NULL, -- EIdentificationType: 0 Căn cước công dân hoặc căn cước, 1 Chứng minh nhân dân, 2 Hộ chiếu, 3 Giấy phép lái xe, 9 Khác (D88); có số thì phải có loại, không dùng để so trùng (BR-M03-150, BR-M03-151)
    Phone                         nvarchar(20)    NULL,
    Email                         nvarchar(100)   NULL,
    Address                       nvarchar(200)   NULL,
    Birthday                      datetime2       NULL, -- chỉ dùng phần ngày; không trước 1900-01-01, không sau ngày hôm nay UTC+7 (BR-M03-163: phần "không sau hôm nay" do máy chủ kiểm)
    GuestClassId                  int             NULL, -- hạng khách (MOD-01), chỉ là nhãn CRM (BR-M03-047); không khoá ngoại
    CareStaffId                   int             NULL, -- mã người dùng của core, nhân viên chăm sóc (BR-M03-048)
    Note                          nvarchar(2000)  NULL, -- nội bộ, không công bố qua VW-09; bị che khi ẩn danh hoá và gộp (BR-M03-088)
    IsAnonymized                  bit             NOT NULL CONSTRAINT DF_Customer_IsAnonymized DEFAULT (0), -- chỉ M03-F05 và M03-F07 đặt true (BR-M03-064); true thì hồ sơ chỉ đọc (BR-M03-061)
    IdDocRevision                 int             NOT NULL CONSTRAINT DF_Customer_IdDocRevision DEFAULT (0), -- tăng 1 khi đổi số giấy tờ, loại giấy tờ, họ tên, quốc tịch hoặc ngày sinh; ẩn danh hoá và gộp không tăng (BR-M03-109)
    MergedIntoId                  int             NULL, -- hồ sơ giữ cùng HotelId khi hồ sơ này đã bị gộp; chỉ M03-F07 ghi (BR-M03-129); không khoá ngoại
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL, -- cũng là mốc chống sửa đồng thời của form sửa (BR-M03-166)
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_Customer PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_Customer_FullName CHECK (LEN(FullName) > 0 AND FullName = LTRIM(RTRIM(FullName))),
    CONSTRAINT CK_Customer_Sex CHECK (Sex IN (0, 1, 2)),
    CONSTRAINT CK_Customer_IdentificationType CHECK (IdentificationType IS NULL OR IdentificationType IN (0, 1, 2, 3, 9)),
    CONSTRAINT CK_Customer_IdentificationCard CHECK (IdentificationCard IS NULL OR (LEN(IdentificationCard) > 0 AND IdentificationCard = LTRIM(RTRIM(IdentificationCard)))),
    CONSTRAINT CK_Customer_IdDocPair CHECK ((IdentificationCard IS NOT NULL AND IdentificationType IS NOT NULL) OR (IdentificationCard IS NULL AND (IdentificationType IS NULL OR IsAnonymized = 1))), -- BR-M03-151; ngoại lệ BR-M03-156 / BR-M03-157: hồ sơ đã ẩn danh hoá hoặc bị gộp có thể còn loại mà không còn số (OQ-M03-040)
    CONSTRAINT CK_Customer_Birthday CHECK (Birthday IS NULL OR Birthday >= '1900-01-01'),
    CONSTRAINT CK_Customer_IdDocRevision CHECK (IdDocRevision >= 0),
    CONSTRAINT CK_Customer_MergedIntoId_Self CHECK (MergedIntoId IS NULL OR MergedIntoId <> Id), -- hồ sơ giữ khác hồ sơ bị gộp (BR-M03-126)
    CONSTRAINT CK_Customer_MergedIntoId_Anonymized CHECK (MergedIntoId IS NULL OR IsAnonymized = 1) -- hồ sơ bị gộp luôn mang IsAnonymized true (BR-M03-129)
);
CREATE NONCLUSTERED INDEX IX_Customer_HotelId_IdentificationCard ON dbo.Customer (HotelId, IdentificationCard); -- so trùng và tìm nhanh theo số giấy tờ (BR-M03-050, BR-M03-053, BR-M03-056)
CREATE NONCLUSTERED INDEX IX_Customer_HotelId_Phone ON dbo.Customer (HotelId, Phone); -- so trùng và tìm nhanh theo điện thoại (BR-M03-053, BR-M03-056)
CREATE NONCLUSTERED INDEX IX_Customer_MergedIntoId ON dbo.Customer (MergedIntoId); -- hồ sơ giữ có hồ sơ bị gộp trỏ tới thì không xoá được (BR-M03-059, DC-12)
CREATE NONCLUSTERED INDEX IX_Customer_GuestClassId ON dbo.Customer (GuestClassId); -- đếm tham chiếu khi xoá hạng khách (MOD-01, DC-12) và bộ lọc Hạng khách (BR-M03-058)
CREATE NONCLUSTERED INDEX IX_Customer_NationalityId ON dbo.Customer (NationalityId); -- bộ lọc Quốc tịch (BR-M03-058) và đếm tham chiếu (DC-12)
