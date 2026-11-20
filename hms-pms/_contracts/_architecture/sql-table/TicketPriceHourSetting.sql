-- TicketPriceHourSetting — Tham số giá theo giờ của khách sạn (CF-18): cách chọn mốc và số giờ chuyển sang giá ngày (MOD-04, F02).
-- Nguồn: doc/modules/MOD-04_bang-gia/05_du-lieu.md và 04_F02_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md). Enum: EHourTierMode (◐ tên và tên giá trị do AI đặt, SRS chỉ nêu nghĩa). Duy nhất HotelId: mỗi khách sạn tối đa một dòng (BR-M04-068).
-- Chưa có dòng nghĩa là dùng mặc định HourTierMode 0 và HourToDayAfterHours trống (CR-07); chỉ tạo hoặc sửa, không có nút xoá (nên không có Status). Có đủ bốn cột kiểm toán.
CREATE TABLE dbo.TicketPriceHourSetting (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến sau khi tạo (BR-M04-001)
    HourTierMode                  tinyint         NOT NULL CONSTRAINT DF_TicketPriceHourSetting_HourTierMode DEFAULT (0), -- EHourTierMode: 0 SmallestNotBelow (mốc nhỏ nhất không nhỏ hơn số giờ tính), 1 LargestNotAbove (mốc lớn nhất không vượt quá số giờ tính); chỉ thêm giá trị ở cuối (CR-02); áp cho giá giờ và phụ phí
    HourToDayAfterHours           int             NULL, -- 1..24; trống = không chuyển sang giá ngày (BR-M04-068, BR-M04-069); chỉ áp cho giá giờ
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_TicketPriceHourSetting PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_TicketPriceHourSetting_HourTierMode CHECK (HourTierMode IN (0, 1)),
    CONSTRAINT CK_TicketPriceHourSetting_HourToDayAfterHours CHECK (HourToDayAfterHours IS NULL OR HourToDayAfterHours BETWEEN 1 AND 24)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_TicketPriceHourSetting_HotelId ON dbo.TicketPriceHourSetting (HotelId);
