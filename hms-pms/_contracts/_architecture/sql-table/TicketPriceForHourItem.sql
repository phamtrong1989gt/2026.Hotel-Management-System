-- TicketPriceForHourItem — Mốc giờ của giá theo giờ: mỗi mốc có bảy giá theo thứ trong tuần (MOD-04, F02).
-- Nguồn: doc/modules/MOD-04_bang-gia/05_du-lieu.md và 04_F02_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md). Duy nhất (TicketPriceForHourId, Hour) (BR-M04-034). Không có enum.
-- KHÔNG có HotelId, KHÔNG có bốn cột kiểm toán, KHÔNG có Status theo SRS (BR-M04-038, OQ-M04-009 còn mở): khách sạn của mốc là khách sạn của tiêu đề cha, mọi truy vấn nối qua TicketPriceForHour (máy chủ kiểm); dấu vết sửa nằm ở AuditLog của core (BR-M04-057).
-- ◐ [CẦN XÁC NHẬN] CHECK giá nguyên đồng 0..9999999999999 (BR-M04-005; OQ-M04-001 còn mở). ◐ DEFAULT (1) của IsNET theo "true khi ghi".
CREATE TABLE dbo.TicketPriceForHourItem (
    Id                            int             IDENTITY(1,1) NOT NULL,
    TicketPriceForHourId          int             NOT NULL, -- tiêu đề cha TicketPriceForHour; không đổi sau khi tạo
    [Hour]                        int             NOT NULL, -- số giờ của mốc 0..24 (BR-M04-033); 0 hợp lệ; không trùng trong cùng tiêu đề
    PriceMonday                   decimal(15,2)   NOT NULL, -- VND, số nguyên đồng 0..9,999,999,999,999 (BR-M04-005, BR-M04-035)
    PriceTuesday                  decimal(15,2)   NOT NULL,
    PriceWednesday                decimal(15,2)   NOT NULL,
    PriceThursday                 decimal(15,2)   NOT NULL,
    PriceFriday                   decimal(15,2)   NOT NULL,
    PriceSaturday                 decimal(15,2)   NOT NULL,
    PriceSunday                   decimal(15,2)   NOT NULL,
    IsNET                         bit             NULL CONSTRAINT DF_TicketPriceForHourItem_IsNET DEFAULT (1), -- giá đã gồm thuế phí; hệ thống luôn ghi true (BR-M04-078); trống (mốc nạp ngoài) = theo IsNET của dịch vụ ROOM_HOUR
    CONSTRAINT PK_TicketPriceForHourItem PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_TicketPriceForHourItem_Hour CHECK ([Hour] BETWEEN 0 AND 24),
    CONSTRAINT CK_TicketPriceForHourItem_PriceMonday CHECK (PriceMonday BETWEEN 0 AND 9999999999999 AND PriceMonday = FLOOR(PriceMonday)),
    CONSTRAINT CK_TicketPriceForHourItem_PriceTuesday CHECK (PriceTuesday BETWEEN 0 AND 9999999999999 AND PriceTuesday = FLOOR(PriceTuesday)),
    CONSTRAINT CK_TicketPriceForHourItem_PriceWednesday CHECK (PriceWednesday BETWEEN 0 AND 9999999999999 AND PriceWednesday = FLOOR(PriceWednesday)),
    CONSTRAINT CK_TicketPriceForHourItem_PriceThursday CHECK (PriceThursday BETWEEN 0 AND 9999999999999 AND PriceThursday = FLOOR(PriceThursday)),
    CONSTRAINT CK_TicketPriceForHourItem_PriceFriday CHECK (PriceFriday BETWEEN 0 AND 9999999999999 AND PriceFriday = FLOOR(PriceFriday)),
    CONSTRAINT CK_TicketPriceForHourItem_PriceSaturday CHECK (PriceSaturday BETWEEN 0 AND 9999999999999 AND PriceSaturday = FLOOR(PriceSaturday)),
    CONSTRAINT CK_TicketPriceForHourItem_PriceSunday CHECK (PriceSunday BETWEEN 0 AND 9999999999999 AND PriceSunday = FLOOR(PriceSunday))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_TicketPriceForHourItem_TicketPriceForHourId_Hour ON dbo.TicketPriceForHourItem (TicketPriceForHourId, [Hour]);
