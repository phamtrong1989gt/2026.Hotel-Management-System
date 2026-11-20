-- TicketPriceForHour — Tiêu đề (header) giá theo giờ của (loại phòng, nhóm nguồn khách); các mốc giờ nằm ở TicketPriceForHourItem (MOD-04, F02).
-- Nguồn: doc/modules/MOD-04_bang-gia/05_du-lieu.md và 04_F02_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md). Không có enum. Không có Code (BR-M04-027); không có Status mà dùng IsActive theo SRS.
-- Name duy nhất vĩnh viễn trong cùng HotelId, chỉ mục thường, kể cả tiêu đề đã tắt (BR-M04-028, chặt hơn INV-10 của hợp đồng 0.4.44 nên được phép). Tối đa MỘT tiêu đề IsActive = 1 cho mỗi (HotelId, RoomTypeId, PartnerGroupId): chỉ mục duy nhất LỌC theo IsActive (BR-M04-086) — ngoại lệ có chủ đích của quy ước "không lọc" ở A-60.
-- IsActive luôn 0 khi thêm, chỉ bật được khi đã có mốc (BR-M04-085: mã kiểm, cần bảng mốc). RoomTypeId và PartnerGroupId không đổi sau lần lưu đầu (BR-M04-030). PartnerGroupId (MOD-03, INV-37) và RoomTypeId (MOD-02, INV-16) cùng HotelId: máy chủ kiểm. Có đủ bốn cột kiểm toán.
CREATE TABLE dbo.TicketPriceForHour (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến sau khi tạo (BR-M04-001)
    PartnerGroupId                int             NOT NULL, -- nhóm nguồn khách của MOD-03, cùng HotelId (BR-M04-077, INV-37); không đổi sau lần lưu đầu
    RoomTypeId                    int             NOT NULL, -- loại phòng của MOD-02, cùng HotelId (INV-16); không đổi sau lần lưu đầu
    Name                          nvarchar(200)   NOT NULL,
    IsActive                      bit             NOT NULL CONSTRAINT DF_TicketPriceForHour_IsActive DEFAULT (0), -- luôn 0 khi thêm (BR-M04-085); 1 = tham gia tra giá VW-08
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_TicketPriceForHour PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_TicketPriceForHour_Name CHECK (LEN(Name) > 0 AND Name = LTRIM(RTRIM(Name)))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_TicketPriceForHour_HotelId_Name ON dbo.TicketPriceForHour (HotelId, Name);
CREATE UNIQUE NONCLUSTERED INDEX UX_TicketPriceForHour_HotelId_RoomTypeId_PartnerGroupId_Active ON dbo.TicketPriceForHour (HotelId, RoomTypeId, PartnerGroupId) WHERE IsActive = 1;
CREATE NONCLUSTERED INDEX IX_TicketPriceForHour_RoomTypeId ON dbo.TicketPriceForHour (RoomTypeId);
CREATE NONCLUSTERED INDEX IX_TicketPriceForHour_PartnerGroupId ON dbo.TicketPriceForHour (PartnerGroupId);
