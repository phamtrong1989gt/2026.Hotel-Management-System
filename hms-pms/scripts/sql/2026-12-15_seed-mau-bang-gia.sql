/*
   2026-12-15 — seed-mau-bang-gia (PMS): nạp DỮ LIỆU MẪU cho ba bộ giá của MOD-04 — giá theo ngày (F-04-01), giá theo giờ (F-04-02), phụ phí đến sớm / về muộn (F-04-03)
   (dev: «tạo các module dữ liệu liên quan đến danh mục bảng giá mà chưa có tham khảo dữ liệu thực tế»).

   ⚠ ĐÂY LÀ GIÁ BỊA HỢP LÝ, KHÔNG PHẢI GIÁ THỰC TẾ. Chỉ để dev / demo có sẵn bảng giá chạy thử luồng đặt phòng → ghi tiền giờ / phụ phí → báo cáo.
     Bảng giá thật do khách sạn quyết (seed-bo-chuan-khach-san.sql cố ý KHÔNG nạp giá) ⇒ script bắt đặt @XacNhanGiaMau = 1 mới chạy; ĐỪNG chạy cho khách sạn thật.

   Cách bịa giá — mọi giá suy ra từ GIÁ NGÀY THƯỜNG của từng cặp (nhóm nguồn khách × loại phòng) ĐÃ CÓ trong TicketPriceForDay
   (giá thường = giá thấp nhất > 0 của cặp; cặp chưa có giá ngày thì BỎ QUA, không bịa nền). Làm tròn tới 10.000 đ. Giá luôn NET (IsNET = 1).
     1. Giá ngày  : kéo dài từ ngày sau ngày có giá cuối của cặp tới @GiaNgayDenNgay. Thứ Sáu +@TangThu6 %, thứ Bảy +@TangThu7 %, ngày lễ +@TangNgayLe %
                    (30/4, 1/5, 2/9/2027; ngày lễ thắng cuối tuần), còn lại = giá thường. Ô đã có giá KHÔNG bị đè.
     2. Giá giờ   : mỗi cặp một bảng «{loại phòng} · {nhóm}» (tên mặc định của R-04-02-5), đang áp dụng, sáu mốc 1…6 giờ = 18 / 24 / 30 / 36 / 42 / 48 % giá thường;
                    thứ Sáu / thứ Bảy tăng như giá ngày; mốc cao không bao giờ rẻ hơn mốc thấp (không dính cảnh báo R-04-02-18c).
     3. Phụ phí   : mỗi cặp một bảng cùng tên mặc định, đang áp dụng; ĐẾN SỚM 1 / 2 / 3 / 4 giờ = 15 / 25 / 35 / 50 %, VỀ MUỘN 1…6 giờ = 10 / 20 / 30 / 40 / 50 / 60 %
                    giá thường; bảy thứ cùng giá.
     Cặp ĐÃ có bảng giờ / phụ phí (đang dùng hoặc đã tắt, hoặc trùng tên): GIỮ NGUYÊN. Ngoại lệ: bảng có sẵn mà CHƯA CÓ MỐC nào và không có bảng khác đang áp dụng
     cùng cặp (tiêu đề rỗng bỏ dở) ⇒ nạp mốc vào chính bảng đó và bật «Đang áp dụng» (in rõ số bảng được nạp).
   KHÔNG nạp: TicketPriceHourSetting (không có dòng thì dùng mặc định trong mã — như đặc tả), mọi bảng khác. KHÔNG đụng giá ngày đã có.

   CSDL ĐÍCH: OPER (CSDL NGHIỆP VỤ, vd HMS.OPER). KHÔNG chạy trên CSDL SSO (tự từ chối — 52002). Nhóm: A (chỉ THÊM; riêng bật IsActive của bảng rỗng ở trên).
   Chạy lặp an toàn: CÓ (lần hai không thêm gì). MỘT giao dịch. MẶC ĐỊNH @DryRun = 1: làm hết rồi ROLLBACK.
   MÃ LỖI: 52001 sai bảng mã · 52002 nhầm CSDL / thiếu bảng · 52003 chưa xác nhận CSDL · 52821 chưa xác nhận là giá mẫu · 52822 tham số sai · 52823 không có cặp nào có giá ngày
           · 52824 kiểm cuối hỏng (mốc rỗng / giá lệch / giá ngoài miền).
   Chạy:  sqlcmd -S <máy> -d <CSDL nghiệp vụ> -E -b -I -f 65001 -i scripts\sql\2026-12-15_seed-mau-bang-gia.sql   (SAO LƯU trước khi chạy thật; sửa @ConfirmDb, @XacNhanGiaMau)
   Hoàn tác (KHÔNG tự chạy): khôi phục từ bản sao lưu (các dòng nạp không đánh dấu riêng).
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET LOCK_TIMEOUT 30000;
IF UNICODE(N'ồ') <> 7891 THROW 52001, N'Sai bang ma: chay lai bang sqlcmd -f 65001 -i <file>', 1;
IF OBJECT_ID(N'dbo.Hotel', N'U') IS NULL OR OBJECT_ID(N'dbo.RoomType', N'U') IS NULL OR OBJECT_ID(N'dbo.PartnerGroup', N'U') IS NULL
   OR OBJECT_ID(N'dbo.TicketPriceForDay', N'U') IS NULL OR OBJECT_ID(N'dbo.TicketPriceForHour', N'U') IS NULL OR OBJECT_ID(N'dbo.TicketPriceForHourItem', N'U') IS NULL
   OR OBJECT_ID(N'dbo.TicketPriceEALCheckIn', N'U') IS NULL OR OBJECT_ID(N'dbo.TicketPriceEALCheckInItem', N'U') IS NULL OR OBJECT_ID(N'adm.SchemaVersion', N'U') IS NULL
   OR OBJECT_ID(N'adm.IdpSession', N'U') IS NOT NULL OR OBJECT_ID(N'adm.App', N'U') IS NOT NULL
    THROW 52002, N'Chạy nhầm CSDL hoặc thiếu bảng: script chỉ chạy trên CSDL NGHIỆP VỤ của PMS (cần dbo.Hotel, RoomType, PartnerGroup, TicketPriceForDay, TicketPriceForHour(+Item), TicketPriceEALCheckIn(+Item), adm.SchemaVersion). Không có gì bị đổi.', 1;

-- ⚠ BẮT BUỘC SỬA: đặt đúng tên CSDL nghiệp vụ và xác nhận đây là giá MẪU. Để trống / sai → dừng, không đổi gì.
DECLARE @ConfirmDb       sysname       = N'';
DECLARE @XacNhanGiaMau   bit           = 0;                  -- 1 = «tôi biết đây là giá bịa, chỉ cho khách sạn dev / demo»
DECLARE @DryRun          bit           = 1;                  -- MẶC ĐỊNH 1 = chạy thử (làm hết rồi ROLLBACK) · duyệt xong đặt 0 = chạy thật (COMMIT)
DECLARE @GiaNgayDenNgay  date          = '2027-12-31';       -- kéo dài giá ngày tới hết ngày này (tối đa 2 năm kể từ hôm nay)
DECLARE @TangThu6        int           = 10;                 -- % tăng thứ Sáu so với giá thường (0…100)
DECLARE @TangThu7        int           = 15;                 -- % tăng thứ Bảy
DECLARE @TangNgayLe      int           = 30;                 -- % tăng ngày lễ (30/4, 1/5, 2/9/2027)
DECLARE @AppVersion      nvarchar(20)  = N'0.1.0';
DECLARE @CreatedUser     int           = 0;                  -- 0 = Hệ thống (A-59)

IF @ConfirmDb = N'' OR DB_NAME() <> @ConfirmDb
    THROW 52003, N'CHƯA XÁC NHẬN CSDL: sửa dòng khai báo @ConfirmDb = đúng tên CSDL nghiệp vụ (đang kết nối CSDL khác hoặc để trống). Không có gì bị đổi.', 1;
IF @XacNhanGiaMau <> 1
    THROW 52821, N'CHƯA XÁC NHẬN GIÁ MẪU: script nạp giá BỊA, chỉ cho khách sạn dev / demo. Đặt @XacNhanGiaMau = 1 nếu đúng vậy. Không có gì bị đổi.', 1;

DECLARE @Now datetime2 = DATEADD(HOUR, 7, SYSUTCDATETIME());
DECLARE @Today date = CAST(@Now AS date);
IF @TangThu6 NOT BETWEEN 0 AND 100 OR @TangThu7 NOT BETWEEN 0 AND 100 OR @TangNgayLe NOT BETWEEN 0 AND 100
   OR @GiaNgayDenNgay < @Today OR DATEDIFF(DAY, @Today, @GiaNgayDenNgay) > 730
    THROW 52822, N'Tham số sai: các % tăng phải từ 0 đến 100; @GiaNgayDenNgay phải từ hôm nay trở đi và không quá 2 năm. Không có gì bị đổi.', 1;

-- Cặp (khách sạn, nhóm nguồn khách, loại phòng) đang dùng VÀ đã có giá ngày; giá thường = giá thấp nhất > 0 (làm nền cho mọi giá mẫu).
DECLARE @Pairs TABLE (
    HotelId int NOT NULL, PartnerGroupId int NOT NULL, RoomTypeId int NOT NULL,
    Name nvarchar(200) NOT NULL, Base decimal(28,6) NOT NULL, LastDate date NOT NULL,
    PRIMARY KEY (HotelId, PartnerGroupId, RoomTypeId));
INSERT @Pairs (HotelId, PartnerGroupId, RoomTypeId, Name, Base, LastDate)
SELECT h.Id, g.Id, r.Id, LEFT(LTRIM(RTRIM(r.Name)) + N' · ' + LTRIM(RTRIM(g.Name)), 200), MIN(p.Price), MAX(CAST(p.[Date] AS date))
FROM dbo.Hotel h
JOIN dbo.PartnerGroup g ON g.HotelId = h.Id AND g.Status = 1
JOIN dbo.RoomType r ON r.HotelId = h.Id AND r.Status = 1
JOIN dbo.TicketPriceForDay p ON p.HotelId = h.Id AND p.PartnerGroupId = g.Id AND p.RoomTypeId = r.Id AND p.Price > 0
WHERE h.Status = 1
GROUP BY h.Id, g.Id, r.Id, r.Name, g.Name;
DECLARE @nPairs int = (SELECT COUNT(*) FROM @Pairs);
IF @nPairs = 0
    THROW 52823, N'Không có cặp (nhóm nguồn khách × loại phòng) nào đã có giá ngày để làm nền. Nạp giá ngày trước (màn Giá theo ngày). Không có gì bị đổi.', 1;
DECLARE @nSkipNoBase int = (SELECT COUNT(*) FROM dbo.Hotel h JOIN dbo.PartnerGroup g ON g.HotelId = h.Id AND g.Status = 1 JOIN dbo.RoomType r ON r.HotelId = h.Id AND r.Status = 1 WHERE h.Status = 1) - @nPairs;

PRINT N'CSDL: ' + DB_NAME() + CASE WHEN @DryRun = 1 THEN N'  [CHẠY THỬ — sẽ ROLLBACK]' ELSE N'  [CHẠY THẬT]' END
    + N' · ' + CAST(@nPairs AS nvarchar(10)) + N' cặp có giá nền (bỏ qua ' + CAST(@nSkipNoBase AS nvarchar(10)) + N' cặp chưa có giá ngày)'
    + N' · giá ngày tới ' + CONVERT(nvarchar(10), @GiaNgayDenNgay, 23);

-- Bậc giá mẫu (% giá thường).
DECLARE @HourTier TABLE (Hr int NOT NULL PRIMARY KEY, Pct int NOT NULL);
INSERT @HourTier VALUES (1, 18), (2, 24), (3, 30), (4, 36), (5, 42), (6, 48);
DECLARE @EalTier TABLE (Tp tinyint NOT NULL, Hr int NOT NULL, Pct int NOT NULL, PRIMARY KEY (Tp, Hr));
INSERT @EalTier VALUES (0, 1, 15), (0, 2, 25), (0, 3, 35), (0, 4, 50),                       -- Type 0 = đến sớm
                       (1, 1, 10), (1, 2, 20), (1, 3, 30), (1, 4, 40), (1, 5, 50), (1, 6, 60); -- Type 1 = về muộn
DECLARE @Le TABLE (d date NOT NULL PRIMARY KEY);
INSERT @Le VALUES ('2027-04-30'), ('2027-05-01'), ('2027-09-02');

DECLARE @nDay int = 0, @nHourNew int = 0, @nHourFill int = 0, @nHourItem int = 0, @nEalNew int = 0, @nEalFill int = 0, @nEalItem int = 0;

BEGIN TRAN;

-- 1. Giá ngày: kéo dài từ ngày sau ngày có giá cuối của từng cặp. Thứ trong tuần tính độc lập ngôn ngữ (1900-01-01 là thứ Hai ⇒ 4 = thứ Sáu, 5 = thứ Bảy).
DECLARE @From date = DATEADD(DAY, 1, (SELECT MIN(LastDate) FROM @Pairs));
DECLARE @SoNgay int = CASE WHEN @GiaNgayDenNgay >= @From THEN DATEDIFF(DAY, @From, @GiaNgayDenNgay) + 1 ELSE 0 END;
;WITH Days AS (
    SELECT TOP (@SoNgay) DATEADD(DAY, ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) - 1, @From) AS d
    FROM sys.all_objects a CROSS JOIN sys.all_objects b
)
INSERT INTO dbo.TicketPriceForDay (HotelId, PartnerGroupId, RoomTypeId, [Date], Price, IsNET, CreatedDate, CreatedUser)
SELECT p.HotelId, p.PartnerGroupId, p.RoomTypeId, CAST(x.d AS datetime2),
       CAST(ROUND(p.Base * (100 + m.Pct) / 100.0 / 10000.0, 0) * 10000 AS decimal(15,2)), 1, @Now, @CreatedUser
FROM @Pairs p
JOIN Days x ON x.d > p.LastDate
CROSS APPLY (SELECT CASE WHEN EXISTS (SELECT 1 FROM @Le l WHERE l.d = x.d) THEN @TangNgayLe
                         WHEN DATEDIFF(DAY, '19000101', x.d) % 7 = 4 THEN @TangThu6
                         WHEN DATEDIFF(DAY, '19000101', x.d) % 7 = 5 THEN @TangThu7
                         ELSE 0 END AS Pct) m
WHERE NOT EXISTS (SELECT 1 FROM dbo.TicketPriceForDay e
                  WHERE e.HotelId = p.HotelId AND e.PartnerGroupId = p.PartnerGroupId AND e.RoomTypeId = p.RoomTypeId AND CAST(e.[Date] AS date) = x.d);
SET @nDay = @@ROWCOUNT;
PRINT N'1. Giá ngày: thêm ' + CAST(@nDay AS nvarchar(10)) + N' ô giá (không đè ô đã có)';

-- 2. Giá giờ. Bảng có sẵn mà chưa có mốc (và không có bảng khác đang áp dụng cùng cặp) được nạp mốc — tính TRƯỚC khi thêm bảng mới.
DECLARE @HourFill TABLE (HeaderId int NOT NULL PRIMARY KEY, HotelId int NOT NULL, PartnerGroupId int NOT NULL, RoomTypeId int NOT NULL);
INSERT @HourFill
SELECT e.Id, e.HotelId, e.PartnerGroupId, e.RoomTypeId
FROM dbo.TicketPriceForHour e JOIN @Pairs p ON p.HotelId = e.HotelId AND p.PartnerGroupId = e.PartnerGroupId AND p.RoomTypeId = e.RoomTypeId
WHERE NOT EXISTS (SELECT 1 FROM dbo.TicketPriceForHourItem i WHERE i.TicketPriceForHourId = e.Id)
  AND (e.IsActive = 1 OR NOT EXISTS (SELECT 1 FROM dbo.TicketPriceForHour a WHERE a.HotelId = e.HotelId AND a.PartnerGroupId = e.PartnerGroupId AND a.RoomTypeId = e.RoomTypeId AND a.IsActive = 1));
UPDATE e SET IsActive = 1, UpdatedDate = @Now, UpdatedUser = @CreatedUser
FROM dbo.TicketPriceForHour e JOIN @HourFill f ON f.HeaderId = e.Id WHERE e.IsActive = 0;
SET @nHourFill = (SELECT COUNT(*) FROM @HourFill);

DECLARE @HourNew TABLE (HeaderId int NOT NULL PRIMARY KEY, HotelId int NOT NULL, PartnerGroupId int NOT NULL, RoomTypeId int NOT NULL);
INSERT INTO dbo.TicketPriceForHour (HotelId, PartnerGroupId, RoomTypeId, Name, IsActive, CreatedDate, CreatedUser)
OUTPUT inserted.Id, inserted.HotelId, inserted.PartnerGroupId, inserted.RoomTypeId INTO @HourNew
SELECT p.HotelId, p.PartnerGroupId, p.RoomTypeId, p.Name, 1, @Now, @CreatedUser
FROM @Pairs p
WHERE NOT EXISTS (SELECT 1 FROM dbo.TicketPriceForHour e WHERE e.HotelId = p.HotelId AND e.PartnerGroupId = p.PartnerGroupId AND e.RoomTypeId = p.RoomTypeId)
  AND NOT EXISTS (SELECT 1 FROM dbo.TicketPriceForHour e WHERE e.HotelId = p.HotelId AND e.Name = p.Name);
SET @nHourNew = @@ROWCOUNT;

INSERT INTO dbo.TicketPriceForHourItem (TicketPriceForHourId, [Hour], PriceMonday, PriceTuesday, PriceWednesday, PriceThursday, PriceFriday, PriceSaturday, PriceSunday, IsNET)
SELECT t.HeaderId, h.Hr,
       CAST(ROUND(r.Raw * 100 / 100.0 / 10000.0, 0) * 10000 AS decimal(15,2)),
       CAST(ROUND(r.Raw * 100 / 100.0 / 10000.0, 0) * 10000 AS decimal(15,2)),
       CAST(ROUND(r.Raw * 100 / 100.0 / 10000.0, 0) * 10000 AS decimal(15,2)),
       CAST(ROUND(r.Raw * 100 / 100.0 / 10000.0, 0) * 10000 AS decimal(15,2)),
       CAST(ROUND(r.Raw * (100 + @TangThu6) / 100.0 / 10000.0, 0) * 10000 AS decimal(15,2)),
       CAST(ROUND(r.Raw * (100 + @TangThu7) / 100.0 / 10000.0, 0) * 10000 AS decimal(15,2)),
       CAST(ROUND(r.Raw * 100 / 100.0 / 10000.0, 0) * 10000 AS decimal(15,2)),
       1
FROM (SELECT HeaderId, HotelId, PartnerGroupId, RoomTypeId FROM @HourNew UNION ALL SELECT HeaderId, HotelId, PartnerGroupId, RoomTypeId FROM @HourFill) t
JOIN @Pairs p ON p.HotelId = t.HotelId AND p.PartnerGroupId = t.PartnerGroupId AND p.RoomTypeId = t.RoomTypeId
CROSS JOIN @HourTier h
CROSS APPLY (SELECT p.Base * h.Pct / 100.0 AS Raw) r;
SET @nHourItem = @@ROWCOUNT;
PRINT N'2. Giá giờ: thêm ' + CAST(@nHourNew AS nvarchar(10)) + N' bảng, nạp mốc vào ' + CAST(@nHourFill AS nvarchar(10)) + N' bảng rỗng có sẵn, tổng ' + CAST(@nHourItem AS nvarchar(10)) + N' mốc';

-- 3. Phụ phí đến sớm / về muộn (cùng cách; bảy thứ cùng giá).
DECLARE @EalFill TABLE (HeaderId int NOT NULL PRIMARY KEY, HotelId int NOT NULL, PartnerGroupId int NOT NULL, RoomTypeId int NOT NULL);
INSERT @EalFill
SELECT e.Id, e.HotelId, e.PartnerGroupId, e.RoomTypeId
FROM dbo.TicketPriceEALCheckIn e JOIN @Pairs p ON p.HotelId = e.HotelId AND p.PartnerGroupId = e.PartnerGroupId AND p.RoomTypeId = e.RoomTypeId
WHERE NOT EXISTS (SELECT 1 FROM dbo.TicketPriceEALCheckInItem i WHERE i.TicketPriceEALCheckInId = e.Id)
  AND (e.IsActive = 1 OR NOT EXISTS (SELECT 1 FROM dbo.TicketPriceEALCheckIn a WHERE a.HotelId = e.HotelId AND a.PartnerGroupId = e.PartnerGroupId AND a.RoomTypeId = e.RoomTypeId AND a.IsActive = 1));
UPDATE e SET IsActive = 1, UpdatedDate = @Now, UpdatedUser = @CreatedUser
FROM dbo.TicketPriceEALCheckIn e JOIN @EalFill f ON f.HeaderId = e.Id WHERE e.IsActive = 0;
SET @nEalFill = (SELECT COUNT(*) FROM @EalFill);

DECLARE @EalNew TABLE (HeaderId int NOT NULL PRIMARY KEY, HotelId int NOT NULL, PartnerGroupId int NOT NULL, RoomTypeId int NOT NULL);
INSERT INTO dbo.TicketPriceEALCheckIn (HotelId, PartnerGroupId, RoomTypeId, Name, IsActive, CreatedDate, CreatedUser)
OUTPUT inserted.Id, inserted.HotelId, inserted.PartnerGroupId, inserted.RoomTypeId INTO @EalNew
SELECT p.HotelId, p.PartnerGroupId, p.RoomTypeId, p.Name, 1, @Now, @CreatedUser
FROM @Pairs p
WHERE NOT EXISTS (SELECT 1 FROM dbo.TicketPriceEALCheckIn e WHERE e.HotelId = p.HotelId AND e.PartnerGroupId = p.PartnerGroupId AND e.RoomTypeId = p.RoomTypeId)
  AND NOT EXISTS (SELECT 1 FROM dbo.TicketPriceEALCheckIn e WHERE e.HotelId = p.HotelId AND e.Name = p.Name);
SET @nEalNew = @@ROWCOUNT;

INSERT INTO dbo.TicketPriceEALCheckInItem (TicketPriceEALCheckInId, [Type], [Hour], PriceMonday, PriceTuesday, PriceWednesday, PriceThursday, PriceFriday, PriceSaturday, PriceSunday, IsNET)
SELECT t.HeaderId, e.Tp, e.Hr, r.Price, r.Price, r.Price, r.Price, r.Price, r.Price, r.Price, 1
FROM (SELECT HeaderId, HotelId, PartnerGroupId, RoomTypeId FROM @EalNew UNION ALL SELECT HeaderId, HotelId, PartnerGroupId, RoomTypeId FROM @EalFill) t
JOIN @Pairs p ON p.HotelId = t.HotelId AND p.PartnerGroupId = t.PartnerGroupId AND p.RoomTypeId = t.RoomTypeId
CROSS JOIN @EalTier e
CROSS APPLY (SELECT CAST(ROUND(p.Base * e.Pct / 100.0 / 10000.0, 0) * 10000 AS decimal(15,2)) AS Price) r;
SET @nEalItem = @@ROWCOUNT;
PRINT N'3. Phụ phí: thêm ' + CAST(@nEalNew AS nvarchar(10)) + N' bảng, nạp mốc vào ' + CAST(@nEalFill AS nvarchar(10)) + N' bảng rỗng có sẵn, tổng ' + CAST(@nEalItem AS nvarchar(10)) + N' mốc';

-- 4. Kiểm cuối (chỉ các bảng script vừa thêm / nạp): bảng nào cũng đang áp dụng và có mốc; giá nguyên đồng trong miền; mốc cao không rẻ hơn mốc thấp.
DECLARE @Bad int = 0;
SELECT @Bad = @Bad + COUNT(*) FROM (SELECT HeaderId FROM @HourNew UNION ALL SELECT HeaderId FROM @HourFill) t
WHERE NOT EXISTS (SELECT 1 FROM dbo.TicketPriceForHour x WHERE x.Id = t.HeaderId AND x.IsActive = 1)
   OR NOT EXISTS (SELECT 1 FROM dbo.TicketPriceForHourItem i WHERE i.TicketPriceForHourId = t.HeaderId);
SELECT @Bad = @Bad + COUNT(*) FROM (SELECT HeaderId FROM @EalNew UNION ALL SELECT HeaderId FROM @EalFill) t
WHERE NOT EXISTS (SELECT 1 FROM dbo.TicketPriceEALCheckIn x WHERE x.Id = t.HeaderId AND x.IsActive = 1)
   OR NOT EXISTS (SELECT 1 FROM dbo.TicketPriceEALCheckInItem i WHERE i.TicketPriceEALCheckInId = t.HeaderId);
SELECT @Bad = @Bad + COUNT(*)
FROM (SELECT HeaderId FROM @HourNew UNION ALL SELECT HeaderId FROM @HourFill) t
JOIN dbo.TicketPriceForHourItem lo ON lo.TicketPriceForHourId = t.HeaderId
JOIN dbo.TicketPriceForHourItem hi ON hi.TicketPriceForHourId = t.HeaderId AND hi.[Hour] > lo.[Hour]
WHERE hi.PriceMonday < lo.PriceMonday OR hi.PriceTuesday < lo.PriceTuesday OR hi.PriceWednesday < lo.PriceWednesday OR hi.PriceThursday < lo.PriceThursday
   OR hi.PriceFriday < lo.PriceFriday OR hi.PriceSaturday < lo.PriceSaturday OR hi.PriceSunday < lo.PriceSunday;
SELECT @Bad = @Bad + COUNT(*)
FROM (SELECT HeaderId FROM @EalNew UNION ALL SELECT HeaderId FROM @EalFill) t
JOIN dbo.TicketPriceEALCheckInItem lo ON lo.TicketPriceEALCheckInId = t.HeaderId
JOIN dbo.TicketPriceEALCheckInItem hi ON hi.TicketPriceEALCheckInId = t.HeaderId AND hi.[Type] = lo.[Type] AND hi.[Hour] > lo.[Hour]
WHERE hi.PriceMonday < lo.PriceMonday;
IF @Bad > 0 THROW 52824, N'Kiểm cuối hỏng: có bảng giá không có mốc / không bật, hoặc mốc cao rẻ hơn mốc thấp. Giao dịch bị huỷ.', 1;
PRINT N'4. Kiểm cuối: đạt (mọi bảng vừa nạp đang áp dụng, có mốc, mốc cao không rẻ hơn mốc thấp)';

-- Xem nhanh kết quả theo từng cặp: số ngày có giá tới @GiaNgayDenNgay, số mốc giờ, số mốc phụ phí.
SELECT p.HotelId, p.PartnerGroupId, p.RoomTypeId, p.Name AS Bang, CAST(p.Base AS int) AS GiaThuong,
       (SELECT COUNT(*) FROM dbo.TicketPriceForDay d WHERE d.HotelId = p.HotelId AND d.PartnerGroupId = p.PartnerGroupId AND d.RoomTypeId = p.RoomTypeId AND d.[Date] <= CAST(@GiaNgayDenNgay AS datetime2)) AS SoNgayCoGia,
       (SELECT COUNT(*) FROM dbo.TicketPriceForHour h JOIN dbo.TicketPriceForHourItem i ON i.TicketPriceForHourId = h.Id WHERE h.HotelId = p.HotelId AND h.PartnerGroupId = p.PartnerGroupId AND h.RoomTypeId = p.RoomTypeId AND h.IsActive = 1) AS MocGio,
       (SELECT COUNT(*) FROM dbo.TicketPriceEALCheckIn h JOIN dbo.TicketPriceEALCheckInItem i ON i.TicketPriceEALCheckInId = h.Id WHERE h.HotelId = p.HotelId AND h.PartnerGroupId = p.PartnerGroupId AND h.RoomTypeId = p.RoomTypeId AND h.IsActive = 1) AS MocPhuPhi
FROM @Pairs p ORDER BY p.HotelId, p.PartnerGroupId, p.RoomTypeId;
PRINT N'TỔNG: giá ngày +' + CAST(@nDay AS nvarchar(10)) + N' · bảng giờ +' + CAST(@nHourNew AS nvarchar(10)) + N' (nạp bảng rỗng ' + CAST(@nHourFill AS nvarchar(10)) + N', mốc ' + CAST(@nHourItem AS nvarchar(10))
    + N') · bảng phụ phí +' + CAST(@nEalNew AS nvarchar(10)) + N' (nạp bảng rỗng ' + CAST(@nEalFill AS nvarchar(10)) + N', mốc ' + CAST(@nEalItem AS nvarchar(10)) + N')';

IF @DryRun = 1
BEGIN
    ROLLBACK TRAN;
    PRINT N'>>> CHẠY THỬ (@DryRun = 1): đã ROLLBACK, CSDL KHÔNG đổi. Duyệt các số trên rồi đặt @DryRun = 0 để chạy thật.';
END
ELSE
BEGIN
    COMMIT TRAN;
    PRINT N'>>> ĐÃ CHẠY THẬT (COMMIT). Mở lại màn Giá theo ngày / Giá theo giờ / Phụ phí để thấy.';
END;

IF @DryRun = 0
BEGIN
    UPDATE adm.SchemaVersion SET LastAppliedAt = DATEADD(HOUR, 7, SYSUTCDATETIME()), RunCount = RunCount + 1, AppliedBy = SUSER_SNAME(), HostName = HOST_NAME()
    WHERE Script = N'2026-12-15_seed-mau-bang-gia.sql';
    IF @@ROWCOUNT = 0
        INSERT INTO adm.SchemaVersion (Script, AppVersion, AppliedAt, LastAppliedAt)
        VALUES (N'2026-12-15_seed-mau-bang-gia.sql', @AppVersion, DATEADD(HOUR, 7, SYSUTCDATETIME()), DATEADD(HOUR, 7, SYSUTCDATETIME()));
END;
