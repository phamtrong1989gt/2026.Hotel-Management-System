/*
   2026-12-01 — seed-chay-luong-dat-phong (PMS): nạp BÙ dữ liệu cấu hình tối thiểu để chạy được luồng ĐẶT PHÒNG → CHECK-IN → FOLIO → CHECK-OUT
   trên khách sạn đã có (dev: «tạo các bản ghi danh mục hoặc cấu hình đầu tiên để chạy được luồng tạo đơn phòng»).

   Vì sao: khách sạn tạo TRƯỚC A-107 không có dòng TimeSystem (D-31: «không nạp bù») ⇒ tạo đơn / ghi Folio báo «Khách sạn chưa có ngày hệ thống».
           Bảng giá ngày (TicketPriceForDay) chỉ nạp tới 30/12/2026 ⇒ đặt phòng qua ngày đó thiếu giá.

   Nạp (mỗi khách sạn đang hoạt động; có rồi thì GIỮ NGUYÊN, không đè):
     1. TimeSystem      : MỘT dòng Date = @NgayHeThong (mặc định NGÀY HÔM NAY giờ UTC+7, 00:00) nếu khách sạn chưa có. Có rồi ⇒ bỏ qua (không đổi ngày).
     2. TicketPriceForDay: với MỖI cặp (nhóm giá, loại phòng) đã có giá, kéo dài từ ngày sau ngày có giá cuối tới @GiaDenNgay, dùng giá + IsNET
                           của NGÀY CUỐI đã có. Không tạo giá cho cặp chưa từng có giá (không bịa giá cho nhóm đối tác mới).
   KHÔNG nạp: phòng, loại phòng, dịch vụ, đối tác (đã có ở seed-bo-chuan-khach-san), ca làm việc mở (người dùng tự mở ca ở màn Ca làm việc),
              cấu hình Folio / ca / giá giờ (dịch vụ có giá trị mặc định khi chưa có dòng).

   Nhóm: A (chỉ THÊM dữ liệu). Chạy lặp an toàn: CÓ. MỘT giao dịch (XACT_ABORT ON). MẶC ĐỊNH @DryRun = 1: làm hết rồi ROLLBACK.
   CHỈ chạy trên CSDL NGHIỆP VỤ của PMS; đặt @ConfirmDb = đúng tên CSDL. Ghi sổ adm.SchemaVersion khi chạy thật.
   MÃ LỖI: 52001 sai bảng mã · 52002 nhầm CSDL · 52003 chưa xác nhận CSDL · 52811 không có khách sạn đang hoạt động · 52812 tham số sai.

   Chạy: sqlcmd -S <máy> -d <CSDL nghiệp vụ> -E -b -I -f 65001 -i scripts\sql\2026-12-01_seed-chay-luong-dat-phong.sql
   Rollback (chỉ khi dev duyệt): DELETE dbo.TimeSystem / dbo.TicketPriceForDay WHERE CreatedUser = 0 AND … (xem các số in ra; TimeSystem không có cột tạo — chỉ xoá khi khách sạn chưa có giao dịch nào).
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
IF UNICODE(N'ồ') <> 7891 THROW 52001, N'Sai bang ma: chay lai bang sqlcmd -f 65001 -i <file>', 1;
IF OBJECT_ID(N'dbo.Hotel', N'U') IS NULL OR OBJECT_ID(N'dbo.TimeSystem', N'U') IS NULL OR OBJECT_ID(N'dbo.TicketPriceForDay', N'U') IS NULL OR OBJECT_ID(N'adm.SchemaVersion', N'U') IS NULL
    THROW 52002, N'Chạy nhầm CSDL hoặc thiếu bảng: script chỉ chạy trên CSDL NGHIỆP VỤ của PMS (cần dbo.Hotel, TimeSystem, TicketPriceForDay, adm.SchemaVersion). Không có gì bị đổi.', 1;

DECLARE @ConfirmDb    sysname       = N'';
DECLARE @DryRun       bit           = 1;                  -- MẶC ĐỊNH 1 = chạy thử (làm hết rồi ROLLBACK) · duyệt xong đặt 0 = chạy thật (COMMIT)
DECLARE @NgayHeThong  date          = NULL;               -- NULL = hôm nay (UTC+7). Chỉ dùng cho khách sạn CHƯA có TimeSystem.
DECLARE @GiaDenNgay   date          = '2027-03-31';       -- kéo dài giá ngày tới hết ngày này
DECLARE @AppVersion   nvarchar(20)  = N'0.1.0';
DECLARE @CreatedUser  int           = 0;                  -- 0 = Hệ thống (A-59)

DECLARE @XacNhanMoiTruongThu bit   = 0;                  -- 1 = «đây là CSDL dev / demo»: script kéo dài giá ngày cho MỌI khách sạn, không dùng ở máy thật (K2-19)
IF @XacNhanMoiTruongThu <> 1
    THROW 52821, N'CHƯA XÁC NHẬN MÔI TRƯỜNG THỬ: script chỉ dành cho CSDL dev / demo. Đặt @XacNhanMoiTruongThu = 1 nếu đúng vậy. Không có gì bị đổi.', 1;

IF @ConfirmDb = N'' OR DB_NAME() <> @ConfirmDb
    THROW 52003, N'CHƯA XÁC NHẬN CSDL: sửa dòng khai báo @ConfirmDb = đúng tên CSDL nghiệp vụ (đang kết nối CSDL khác hoặc để trống). Không có gì bị đổi.', 1;

DECLARE @Now datetime2 = DATEADD(HOUR, 7, SYSUTCDATETIME());
IF @NgayHeThong IS NULL SET @NgayHeThong = CAST(@Now AS date);
IF @GiaDenNgay < @NgayHeThong OR DATEDIFF(DAY, @NgayHeThong, @GiaDenNgay) > 730
    THROW 52812, N'@GiaDenNgay phải từ ngày hệ thống trở đi và không quá 2 năm. Không có gì bị đổi.', 1;

DECLARE @Hotels TABLE (HotelId int NOT NULL PRIMARY KEY);
INSERT @Hotels SELECT Id FROM dbo.Hotel WHERE Status = 1;
IF NOT EXISTS (SELECT 1 FROM @Hotels) THROW 52811, N'Không có khách sạn đang hoạt động nào. Không có gì bị đổi.', 1;

DECLARE @nHotel int = (SELECT COUNT(*) FROM @Hotels);
PRINT N'CSDL: ' + DB_NAME() + CASE WHEN @DryRun = 1 THEN N'  [CHẠY THỬ — sẽ ROLLBACK]' ELSE N'  [CHẠY THẬT]' END
    + N' · ' + CAST(@nHotel AS nvarchar(10)) + N' khách sạn · ngày hệ thống nạp bù ' + CONVERT(nvarchar(10), @NgayHeThong, 23)
    + N' · giá tới ' + CONVERT(nvarchar(10), @GiaDenNgay, 23);

DECLARE @nTs int = 0, @nPrice int = 0;

BEGIN TRAN;

-- 1. TimeSystem: chỉ khách sạn chưa có (UX_TimeSystem_HotelId bảo đảm một dòng).
INSERT INTO dbo.TimeSystem (HotelId, [Date])
SELECT h.HotelId, CAST(@NgayHeThong AS datetime2)
FROM @Hotels h
WHERE NOT EXISTS (SELECT 1 FROM dbo.TimeSystem t WHERE t.HotelId = h.HotelId);
SET @nTs = @@ROWCOUNT;
PRINT N'1. TimeSystem: thêm ' + CAST(@nTs AS nvarchar(10)) + N' dòng (khách sạn đã có ngày hệ thống thì giữ nguyên)';

-- 2. TicketPriceForDay: kéo dài từng cặp (HotelId, PartnerGroupId, RoomTypeId) bằng giá của ngày cuối đã có.
;WITH Last AS (
    SELECT p.HotelId, p.PartnerGroupId, p.RoomTypeId, p.[Date], p.Price, p.IsNET,
           ROW_NUMBER() OVER (PARTITION BY p.HotelId, p.PartnerGroupId, p.RoomTypeId ORDER BY p.[Date] DESC) AS rn
    FROM dbo.TicketPriceForDay p
    JOIN @Hotels h ON h.HotelId = p.HotelId
),
Days AS (
    SELECT TOP (DATEDIFF(DAY, @NgayHeThong, @GiaDenNgay) + 1)
           DATEADD(DAY, ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) - 1, @NgayHeThong) AS d
    FROM sys.all_objects a CROSS JOIN sys.all_objects b
)
INSERT INTO dbo.TicketPriceForDay (HotelId, PartnerGroupId, RoomTypeId, [Date], Price, IsNET, CreatedDate, CreatedUser)
SELECT l.HotelId, l.PartnerGroupId, l.RoomTypeId, CAST(x.d AS datetime2), l.Price, l.IsNET, @Now, @CreatedUser
FROM Last l
JOIN Days x ON x.d > CAST(l.[Date] AS date)
WHERE l.rn = 1
  AND NOT EXISTS (SELECT 1 FROM dbo.TicketPriceForDay e
                  WHERE e.HotelId = l.HotelId AND e.PartnerGroupId = l.PartnerGroupId AND e.RoomTypeId = l.RoomTypeId AND CAST(e.[Date] AS date) = x.d);
SET @nPrice = @@ROWCOUNT;
PRINT N'2. TicketPriceForDay: thêm ' + CAST(@nPrice AS nvarchar(10)) + N' dòng giá ngày';

-- 3. Kiểm cuối: mọi khách sạn có ngày hệ thống; mọi cặp đã có giá thì có giá cho mọi ngày từ ngày hệ thống tới @GiaDenNgay.
DECLARE @Bad int = (SELECT COUNT(*) FROM @Hotels h WHERE NOT EXISTS (SELECT 1 FROM dbo.TimeSystem t WHERE t.HotelId = h.HotelId));
IF @Bad > 0 THROW 52812, N'Kiểm cuối: còn khách sạn chưa có ngày hệ thống.', 1;
SELECT p.HotelId, p.PartnerGroupId, p.RoomTypeId,
       SUM(CASE WHEN CAST(p.[Date] AS date) BETWEEN @NgayHeThong AND @GiaDenNgay THEN 1 ELSE 0 END) AS SoNgayCoGia,
       DATEDIFF(DAY, @NgayHeThong, @GiaDenNgay) + 1 AS SoNgayCan
FROM dbo.TicketPriceForDay p JOIN @Hotels h ON h.HotelId = p.HotelId
GROUP BY p.HotelId, p.PartnerGroupId, p.RoomTypeId
ORDER BY p.HotelId, p.PartnerGroupId, p.RoomTypeId;
PRINT N'3. Kiểm cuối: đạt (xem bảng trên: SoNgayCoGia = SoNgayCan cho cặp có giá liên tục)';
PRINT N'TỔNG: TimeSystem +' + CAST(@nTs AS nvarchar(10)) + N' · giá ngày +' + CAST(@nPrice AS nvarchar(10));

IF @DryRun = 1
BEGIN
    ROLLBACK TRAN;
    PRINT N'>>> CHẠY THỬ (@DryRun = 1): đã ROLLBACK, CSDL KHÔNG đổi. Duyệt các số trên rồi đặt @DryRun = 0 để chạy thật.';
END
ELSE
BEGIN
    COMMIT TRAN;
    PRINT N'>>> ĐÃ CHẠY THẬT (COMMIT). Khởi động lại API PMS không bắt buộc; mở lại màn Ngày hệ thống / Đặt phòng để thấy.';
END;

IF @DryRun = 0
BEGIN
    UPDATE adm.SchemaVersion SET LastAppliedAt = DATEADD(HOUR, 7, SYSUTCDATETIME()), RunCount = RunCount + 1, AppliedBy = SUSER_SNAME(), HostName = HOST_NAME()
    WHERE Script = N'2026-12-01_seed-chay-luong-dat-phong.sql';
    IF @@ROWCOUNT = 0
        INSERT INTO adm.SchemaVersion (Script, AppVersion, AppliedAt, LastAppliedAt)
        VALUES (N'2026-12-01_seed-chay-luong-dat-phong.sql', @AppVersion, DATEADD(HOUR, 7, SYSUTCDATETIME()), DATEADD(HOUR, 7, SYSUTCDATETIME()));
END;
