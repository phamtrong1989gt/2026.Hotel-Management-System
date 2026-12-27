-- TicketPriceForDay — Giá theo ngày: một dòng là giá MỘT ĐÊM của (loại phòng, nhóm nguồn khách) (MOD-04, F01).
-- Nguồn: doc/modules/MOD-04_bang-gia/05_du-lieu.md và 04_F01_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md). Duy nhất (HotelId, PartnerGroupId, RoomTypeId, Date) (BR-M04-017). Không có enum.
-- Không có dòng = thiếu giá (GAP-02); xoá thật nên KHÔNG có cột Status (OQ-M04-006). Có đủ bốn cột kiểm toán. PartnerGroupId (MOD-03, INV-37) và RoomTypeId (MOD-02, INV-16) phải cùng HotelId: máy chủ kiểm, không khoá ngoại.
-- ◐ [CẦN XÁC NHẬN] CHECK giá nguyên đồng 0..9999999999999 (BR-M04-005; OQ-M04-001 còn mở). ◐ CHECK Date chỉ có phần ngày (SRS: "datetime2, chỉ dùng phần ngày"). ◐ DEFAULT (1) của IsNET theo "true khi ghi".
CREATE TABLE dbo.TicketPriceForDay (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến sau khi tạo (BR-M04-001)
    PartnerGroupId                int             NOT NULL, -- nhóm nguồn khách của MOD-03, cùng HotelId (BR-M04-077, INV-37)
    RoomTypeId                    int             NOT NULL, -- loại phòng của MOD-02, cùng HotelId (INV-16)
    [Date]                        datetime2       NOT NULL, -- ngày của đêm; chỉ dùng phần ngày (◐ CK_TicketPriceForDay_Date)
    Price                         decimal(15,2)   NOT NULL, -- VND, số nguyên đồng 0..9,999,999,999,999 (BR-M04-005, DC-11); 0 là giá hợp lệ, không phải thiếu giá
    IsNET                         bit             NULL CONSTRAINT DF_TicketPriceForDay_IsNET DEFAULT (1), -- giá đã gồm thuế phí; hệ thống luôn ghi true (BR-M04-066); trống = theo IsNET của dịch vụ ROOM_DAY (CR-14); dữ liệu cũ giữ nguyên
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    RatePlanId                    int             NULL,     -- gói giá; CỘT CHỜ để trống (A-237 (8), K6-3): NULL = gói mặc định, phần mềm chưa ghi và chưa đọc. Khi mở gói giá phải thay UX_TicketPriceForDay_HotelId_PartnerGroupId_RoomTypeId_Date bằng chỉ mục có thêm cột này
    CONSTRAINT PK_TicketPriceForDay PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_TicketPriceForDay_Date CHECK ([Date] = CAST(CAST([Date] AS date) AS datetime2)),
    CONSTRAINT CK_TicketPriceForDay_Price CHECK (Price BETWEEN 0 AND 9999999999999 AND Price = FLOOR(Price))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_TicketPriceForDay_HotelId_PartnerGroupId_RoomTypeId_Date ON dbo.TicketPriceForDay (HotelId, PartnerGroupId, RoomTypeId, [Date]);
CREATE NONCLUSTERED INDEX IX_TicketPriceForDay_RoomTypeId ON dbo.TicketPriceForDay (RoomTypeId);
CREATE NONCLUSTERED INDEX IX_TicketPriceForDay_PartnerGroupId ON dbo.TicketPriceForDay (PartnerGroupId);
