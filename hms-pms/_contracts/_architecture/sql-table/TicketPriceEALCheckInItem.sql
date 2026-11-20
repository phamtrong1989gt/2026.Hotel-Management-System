-- TicketPriceEALCheckInItem — Mốc giờ lệch của phụ phí đến sớm (Type 0) và về muộn (Type 1): mỗi mốc có bảy giá theo thứ trong tuần (MOD-04, F03).
-- Nguồn: doc/modules/MOD-04_bang-gia/05_du-lieu.md và 04_F03_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md). Duy nhất (TicketPriceEALCheckInId, Type, Hour) (BR-M04-049): Hour trùng giữa hai Type là hợp lệ. Enum: ETicketPriceEALCheckInItemType.
-- KHÔNG có HotelId, KHÔNG có bốn cột kiểm toán, KHÔNG có Status theo SRS (BR-M04-053, OQ-M04-009 còn mở): khách sạn của mốc là khách sạn của tiêu đề cha, mọi truy vấn nối qua TicketPriceEALCheckIn (máy chủ kiểm); dấu vết sửa nằm ở AuditLog của core (BR-M04-057).
-- ◐ [CẦN XÁC NHẬN] CHECK giá nguyên đồng 0..9999999999999 (BR-M04-005; OQ-M04-001 còn mở). ◐ DEFAULT (1) của IsNET theo "true khi ghi".
CREATE TABLE dbo.TicketPriceEALCheckInItem (
    Id                            int             IDENTITY(1,1) NOT NULL,
    TicketPriceEALCheckInId       int             NOT NULL, -- tiêu đề cha TicketPriceEALCheckIn; không đổi sau khi tạo
    [Type]                        tinyint         NOT NULL, -- ETicketPriceEALCheckInItemType: 0 CheckInSom (đến sớm), 1 CheckOutMuon (về muộn); hệ thống tự gán theo bảng đang thao tác, không sửa sau khi lưu (BR-M04-047); chỉ thêm giá trị ở cuối (CR-02)
    [Hour]                        int             NOT NULL, -- số giờ lệch so với giờ chuẩn 0..24 (BR-M04-048); 0 hợp lệ; không trùng trong cùng tiêu đề và cùng Type
    PriceMonday                   decimal(15,2)   NOT NULL, -- VND, số nguyên đồng 0..9,999,999,999,999 (BR-M04-005, BR-M04-050)
    PriceTuesday                  decimal(15,2)   NOT NULL,
    PriceWednesday                decimal(15,2)   NOT NULL,
    PriceThursday                 decimal(15,2)   NOT NULL,
    PriceFriday                   decimal(15,2)   NOT NULL,
    PriceSaturday                 decimal(15,2)   NOT NULL,
    PriceSunday                   decimal(15,2)   NOT NULL,
    IsNET                         bit             NULL CONSTRAINT DF_TicketPriceEALCheckInItem_IsNET DEFAULT (1), -- giá đã gồm thuế phí; hệ thống luôn ghi true (BR-M04-079); trống (mốc nạp ngoài) = theo IsNET của dịch vụ EAL_IN (Type 0) hoặc EAL_OUT (Type 1)
    CONSTRAINT PK_TicketPriceEALCheckInItem PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_TicketPriceEALCheckInItem_Type CHECK ([Type] IN (0, 1)),
    CONSTRAINT CK_TicketPriceEALCheckInItem_Hour CHECK ([Hour] BETWEEN 0 AND 24),
    CONSTRAINT CK_TicketPriceEALCheckInItem_PriceMonday CHECK (PriceMonday BETWEEN 0 AND 9999999999999 AND PriceMonday = FLOOR(PriceMonday)),
    CONSTRAINT CK_TicketPriceEALCheckInItem_PriceTuesday CHECK (PriceTuesday BETWEEN 0 AND 9999999999999 AND PriceTuesday = FLOOR(PriceTuesday)),
    CONSTRAINT CK_TicketPriceEALCheckInItem_PriceWednesday CHECK (PriceWednesday BETWEEN 0 AND 9999999999999 AND PriceWednesday = FLOOR(PriceWednesday)),
    CONSTRAINT CK_TicketPriceEALCheckInItem_PriceThursday CHECK (PriceThursday BETWEEN 0 AND 9999999999999 AND PriceThursday = FLOOR(PriceThursday)),
    CONSTRAINT CK_TicketPriceEALCheckInItem_PriceFriday CHECK (PriceFriday BETWEEN 0 AND 9999999999999 AND PriceFriday = FLOOR(PriceFriday)),
    CONSTRAINT CK_TicketPriceEALCheckInItem_PriceSaturday CHECK (PriceSaturday BETWEEN 0 AND 9999999999999 AND PriceSaturday = FLOOR(PriceSaturday)),
    CONSTRAINT CK_TicketPriceEALCheckInItem_PriceSunday CHECK (PriceSunday BETWEEN 0 AND 9999999999999 AND PriceSunday = FLOOR(PriceSunday))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_TicketPriceEALCheckInItem_TicketPriceEALCheckInId_Type_Hour ON dbo.TicketPriceEALCheckInItem (TicketPriceEALCheckInId, [Type], [Hour]);
