-- PartnerGroup — Nhóm nguồn khách (MOD-03, M03-F01). Khoá tra bảng giá mặc định khi đặt phòng; mỗi đối tác thuộc đúng một nhóm cùng khách sạn.
-- Nguồn: doc/modules/MOD-03_khach-hang-doi-tac/05_du-lieu.md và 04_F01_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- Duy nhất theo khách sạn, vĩnh viễn, tính cả Ngừng sử dụng: (HotelId, Code), (HotelId, Name) (BR-M03-005, BR-M03-007): chỉ mục thường, không lọc theo Status; so hoa thường theo collation CSDL (_config.json). Không có enum. HotelId bất biến sau khi tạo (BR-M03-001).
-- KHÔNG có dữ liệu khởi tạo ở tệp này: bốn nhóm đề xuất (KHACH_LE, DAI_LY, OTA, KHACH_QUEN) do quản trị viên tạo tay ở TỪNG khách sạn với HotelId đã chọn (05_du-lieu.md, XF-01 bước 7); tệp bảng không biết HotelId nào (A-64).
-- KHÔNG có cột Note dù giao diện cũ có (OQ-M03-001 [CẦN XÁC NHẬN]). Xoá cứng chỉ khi chưa có tham chiếu (BR-M03-013); chỉ mục cột tham chiếu của bảng khác thuộc tệp bảng đó.
CREATE TABLE dbo.PartnerGroup (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến sau khi tạo (BR-M03-001)
    Code                          nvarchar(50)    NOT NULL,
    Name                          nvarchar(200)   NOT NULL,
    Status                        bit             NOT NULL CONSTRAINT DF_PartnerGroup_Status DEFAULT (1), -- mặc định true (BR-M03-011, OQ-M03-002)
    IsOta                         bit             NOT NULL CONSTRAINT DF_PartnerGroup_IsOta DEFAULT (0), -- ô tick "Nhóm OTA" (BR-M03-184, D93); dữ liệu có trước nhận false (CR-01); công bố qua VW-09, MOD-09 đọc để đặt người mua hoá đơn
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_PartnerGroup PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_PartnerGroup_Code CHECK (LEN(Code) > 0 AND Code = LTRIM(RTRIM(Code))),
    CONSTRAINT CK_PartnerGroup_Name CHECK (LEN(Name) > 0 AND Name = LTRIM(RTRIM(Name)))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_PartnerGroup_HotelId_Code ON dbo.PartnerGroup (HotelId, Code);
CREATE UNIQUE NONCLUSTERED INDEX UX_PartnerGroup_HotelId_Name ON dbo.PartnerGroup (HotelId, Name);
