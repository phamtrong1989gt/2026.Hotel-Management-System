/*
   2026-11-27 — mod01-danh-muc-theo-khach-san (PMS): CHUYỂN sáu danh mục MOD-01 từ DÙNG CHUNG sang THEO KHÁCH SẠN
   (A-97, câu B — dev chốt 2026-11-26; thay phần «dùng chung» của BR-M01-015 / A-10 cho sáu bảng; duy nhất theo khách sạn: BR-M01-002, BR-M01-004).
   Sáu bảng: dbo.GuestClass · dbo.Unit · dbo.BookingStatus · dbo.AdvancedNote · dbo.ComplaintCategory · dbo.Payment.
   DDL đích: tệp cùng tên bảng ở _contracts/_architecture/sql-table (HotelId int NOT NULL, KHÔNG DEFAULT, KHÔNG khoá ngoại — A-60;
   chỉ mục duy nhất thường UX_{Bảng}_HotelId_Code (HotelId, Code) và UX_{Bảng}_HotelId_Name (HotelId, Name)).

   CSDL ĐÍCH: OPER (CSDL NGHIỆP VỤ của PMS, vd HMS.OPER). KHÔNG chạy trên CSDL của máy chủ SSO (tự từ chối nếu thấy adm.IdpSession / adm.App — dừng 52002).
   Nhóm: C (ĐỔI lược đồ và chuyển dữ liệu: thêm cột, đổi cột sang NOT NULL, bỏ chỉ mục duy nhất cũ — ngoài luật «chỉ THÊM», được phép theo A-97).
         KHÔNG DROP bảng, KHÔNG xoá dòng dữ liệu nào; dbo.SeedLedger giữ nguyên (không đổi DDL, không xoá dòng).
   Chạy KHI API PMS ĐÃ DỪNG, rồi khởi động API bản có HotelId ở sáu thực thể (bản API cũ không thêm được dòng danh mục sau script này;
         khởi động lại cũng bỏ cache danh mục dùng chung đang giữ).
   Phụ thuộc: schema nghiệp vụ đã cài (86 bảng) + 2026-11-20_adm-tables-for-app-db.sql (adm.SchemaVersion). 2026-11-22_seed-danh-muc-khach-san.sql
         nếu cần thì phải chạy TRƯỚC script này (sau script này nó hết hiệu lực).

   LÀM GÌ (MỘT giao dịch, đúng thứ tự):
     0. Khoá các bảng liên quan; kiểm trước: trạng thái cột HotelId · cột tham chiếu LẠ chưa được xử lý · tham chiếu mồ côi · trùng Code / Name ·
        0 khách sạn mà bảng có dữ liệu. Sai bất kỳ ⇒ dừng, CHƯA đổi gì. Chụp (cột tham chiếu, khách sạn, Code, số dòng) để so cuối.
     1. Thêm cột HotelId int NULL.
     2. Bỏ chỉ mục duy nhất cũ UX_{Bảng}_Code, UX_{Bảng}_Name (PHẢI bỏ trước bước nhân bản: bản sao mang cùng Code / Name).
     3. Gán mọi dòng gốc cho khách sạn có Id NHỎ NHẤT (kể cả dòng Ngừng sử dụng).
     4. Nhân bản mọi dòng cho TỪNG khách sạn còn lại (mọi dòng dbo.Hotel, kể cả khách sạn Ngừng sử dụng). Bản sao giữ nguyên mọi cột nghiệp vụ;
        [AI-PROPOSED] CreatedDate = giờ Việt Nam lúc chạy, CreatedUser = 0 (Hệ thống, A-59), UpdatedDate / UpdatedUser trống.
     5. Trỏ lại tham chiếu theo Code sang bản của ĐÚNG khách sạn của dòng tham chiếu — 7 cột: Product.UnitId · Service.UnitId · Customer.GuestClassId ·
        RoomAdvancedNote.AdvancedNoteId (khách sạn qua Room) · Reservation.BookingStatusId · Reservation.PaymentId · Complaint.ComplaintCategoryId.
        [AI-PROPOSED] không đổi UpdatedDate / UpdatedUser của dòng tham chiếu (đổi kỹ thuật, không phải thao tác nghiệp vụ).
     6. KIỂM CUỐI bằng SELECT: 0 dòng danh mục HotelId trống / khách sạn lạ · đủ bản sao mỗi khách sạn · 0 tham chiếu mồ côi / lạc khách sạn ở cả 7 cột ·
        mỗi (cột tham chiếu, khách sạn, Code) giữ nguyên số dòng. Không đạt ⇒ THROW, ROLLBACK.
     7. ALTER COLUMN HotelId int NOT NULL.
     8. Tạo UX_{Bảng}_HotelId_Code, UX_{Bảng}_HotelId_Name; kiểm lại đúng định nghĩa.
     9. Ghi sổ adm.SchemaVersion (ngoài giao dịch, chỉ khi chạy thật).

   Chạy lặp an toàn: CÓ — bảng đã có HotelId NOT NULL được coi là đã chuyển: KHÔNG gán, KHÔNG nhân bản, KHÔNG trỏ lại (khách sạn tạo sau lần chuyển
         KHÔNG được chép danh mục — A-97: làm sau); chỉ kiểm lại và ghi sổ thêm một lượt. Chạy lại mà phát hiện tham chiếu lạc khách sạn ⇒ báo 52510, không sửa hộ.
   Giao dịch: MỘT giao dịch (XACT_ABORT ON, chờ khoá tối đa 30 giây). MẶC ĐỊNH @DryRun = 1: làm hết trong giao dịch, in số dòng, ROLLBACK.
         (Chạy thử khi có từ hai khách sạn vẫn tiêu hao số IDENTITY — khoảng trống Id, vô hại.)

   MÃ LỖI (THROW): 52001 sai bảng mã · 52002 chạy nhầm CSDL / thiếu bảng, cột · 52003 chưa xác nhận CSDL · 52501 cột HotelId sai kiểu ·
         52502 trạng thái nửa chừng (cột cho NULL nhưng đã có giá trị) · 52503 tham chiếu mồ côi trước khi chuyển · 52504 không có khách sạn mà danh mục có dữ liệu ·
         52505 trùng Code / Name · 52506 có cột tham chiếu chưa được script xử lý · 52507 còn chỉ mục duy nhất khác không chứa HotelId ·
         52510 kiểm cuối không đạt · 52511 lược đồ sau chuyển không đúng định nghĩa.

   Chạy:  sqlcmd -S <máy> -d <CSDL nghiệp vụ> -E -b -I -f 65001 -i scripts\sql\2026-11-27_mod01-danh-muc-theo-khach-san.sql   (chạy ở thư mục repo hms-pms)
          SAO LƯU CSDL trước khi chạy thật. Trước đó SỬA @ConfirmDb = đúng tên CSDL; kiểm bằng @DryRun = 1; duyệt xong đặt @DryRun = 0.
   Rollback (KHÔNG tự chạy): khối cuối tệp.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
-- Bắt buộc khi sửa dòng của bảng có chỉ mục lọc (Reservation, Complaint)
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET NUMERIC_ROUNDABORT OFF;
IF UNICODE(N'ồ') <> 7891 THROW 52001, N'Sai bang ma: chay lai bang sqlcmd -f 65001 -i <file>', 1;
IF OBJECT_ID(N'dbo.Hotel', N'U') IS NULL OR OBJECT_ID(N'dbo.SeedLedger', N'U') IS NULL
   OR OBJECT_ID(N'dbo.GuestClass', N'U') IS NULL OR OBJECT_ID(N'dbo.Unit', N'U') IS NULL OR OBJECT_ID(N'dbo.BookingStatus', N'U') IS NULL
   OR OBJECT_ID(N'dbo.AdvancedNote', N'U') IS NULL OR OBJECT_ID(N'dbo.ComplaintCategory', N'U') IS NULL OR OBJECT_ID(N'dbo.Payment', N'U') IS NULL
   OR COL_LENGTH(N'dbo.Product', N'UnitId') IS NULL OR COL_LENGTH(N'dbo.Product', N'HotelId') IS NULL
   OR COL_LENGTH(N'dbo.Service', N'UnitId') IS NULL OR COL_LENGTH(N'dbo.Service', N'HotelId') IS NULL
   OR COL_LENGTH(N'dbo.Customer', N'GuestClassId') IS NULL OR COL_LENGTH(N'dbo.Customer', N'HotelId') IS NULL
   OR COL_LENGTH(N'dbo.RoomAdvancedNote', N'AdvancedNoteId') IS NULL OR COL_LENGTH(N'dbo.RoomAdvancedNote', N'RoomId') IS NULL OR COL_LENGTH(N'dbo.Room', N'HotelId') IS NULL
   OR COL_LENGTH(N'dbo.Reservation', N'BookingStatusId') IS NULL OR COL_LENGTH(N'dbo.Reservation', N'PaymentId') IS NULL OR COL_LENGTH(N'dbo.Reservation', N'HotelId') IS NULL
   OR COL_LENGTH(N'dbo.Complaint', N'ComplaintCategoryId') IS NULL OR COL_LENGTH(N'dbo.Complaint', N'HotelId') IS NULL
   OR OBJECT_ID(N'adm.SchemaVersion', N'U') IS NULL
   OR OBJECT_ID(N'adm.IdpSession', N'U') IS NOT NULL OR OBJECT_ID(N'adm.App', N'U') IS NOT NULL
    THROW 52002, N'Chạy nhầm CSDL hoặc thiếu bảng / cột: script chỉ chạy trên CSDL NGHIỆP VỤ của PMS (cần dbo.Hotel, sáu bảng danh mục, SeedLedger, Product, Service, Customer, Room, RoomAdvancedNote, Reservation, Complaint, adm.SchemaVersion; KHÔNG được có adm.IdpSession / adm.App của máy chủ SSO). Không có gì bị đổi.', 1;

-- ⚠ BẮT BUỘC SỬA: đặt đúng tên CSDL nghiệp vụ. Để trống / sai tên → dừng, không đổi gì.
DECLARE @ConfirmDb              sysname       = N'';
DECLARE @DryRun                 bit           = 1;                  -- MẶC ĐỊNH 1 = chạy thử (làm hết rồi ROLLBACK, in số dòng) · duyệt xong đặt 0 = chạy thật (COMMIT)
DECLARE @AppVersion             nvarchar(20)  = N'0.1.0';           -- ghi sổ adm.SchemaVersion — sửa theo bản phát hành của phần mềm
DECLARE @CreatedUser            int           = 0;                  -- 0 = Hệ thống (dòng nhân bản do script tạo, A-59)

IF @ConfirmDb = N'' OR DB_NAME() <> @ConfirmDb
    THROW 52003, N'CHƯA XÁC NHẬN CSDL: sửa dòng khai báo @ConfirmDb = đúng tên CSDL nghiệp vụ (đang kết nối CSDL khác hoặc để trống). Không có gì bị đổi.', 1;

DECLARE @Now datetime2 = DATEADD(HOUR, 7, SYSUTCDATETIME());        -- giờ Việt Nam

-- Sáu danh mục. Pending = 1: bảng CHƯA chuyển (chưa có HotelId hoặc cột còn cho NULL).
DECLARE @Cat TABLE (Seq int NOT NULL PRIMARY KEY, Name sysname NOT NULL, Pending bit NOT NULL DEFAULT (0),
    RowsBefore int NOT NULL DEFAULT (0), Assigned int NOT NULL DEFAULT (0), Cloned int NOT NULL DEFAULT (0), RowsAfter int NOT NULL DEFAULT (0));
INSERT @Cat (Seq, Name) VALUES (1, N'GuestClass'), (2, N'Unit'), (3, N'BookingStatus'), (4, N'AdvancedNote'), (5, N'ComplaintCategory'), (6, N'Payment');

-- MỌI cột tham chiếu tới sáu danh mục (rà sql-table 86 bảng). FromSql: bảng tham chiếu (bí danh r) + đường tới khách sạn; HotelExpr: khách sạn của dòng tham chiếu.
DECLARE @Ref TABLE (Seq int NOT NULL PRIMARY KEY, Cat sysname NOT NULL, Tbl sysname NOT NULL, Col sysname NOT NULL,
    FromSql nvarchar(200) NOT NULL, HotelExpr nvarchar(20) NOT NULL, Repointed int NOT NULL DEFAULT (0));
INSERT @Ref (Seq, Cat, Tbl, Col, FromSql, HotelExpr) VALUES
 (1, N'Unit',              N'Product',          N'UnitId',              N'dbo.Product r',     N'r.HotelId'),
 (2, N'Unit',              N'Service',          N'UnitId',              N'dbo.Service r',     N'r.HotelId'),
 (3, N'GuestClass',        N'Customer',         N'GuestClassId',        N'dbo.Customer r',    N'r.HotelId'),
 (4, N'AdvancedNote',      N'RoomAdvancedNote', N'AdvancedNoteId',      N'dbo.RoomAdvancedNote r LEFT JOIN dbo.Room rm ON rm.Id = r.RoomId', N'rm.HotelId'),
 (5, N'BookingStatus',     N'Reservation',      N'BookingStatusId',     N'dbo.Reservation r', N'r.HotelId'),
 (6, N'Payment',           N'Reservation',      N'PaymentId',           N'dbo.Reservation r', N'r.HotelId'),
 (7, N'ComplaintCategory', N'Complaint',        N'ComplaintCategoryId', N'dbo.Complaint r',   N'r.HotelId');

DECLARE @SnapBefore TABLE (RefSeq int NOT NULL, HotelId int NULL, Code nvarchar(50) NOT NULL, Cnt int NOT NULL);
DECLARE @SnapAfter  TABLE (RefSeq int NOT NULL, HotelId int NULL, Code nvarchar(50) NOT NULL, Cnt int NOT NULL);
DECLARE @Check  TABLE (Seq int IDENTITY(1,1) NOT NULL, Item nvarchar(120) NOT NULL, Bad int NOT NULL);

DECLARE @NCat int = (SELECT COUNT(*) FROM @Cat), @NRef int = (SELECT COUNT(*) FROM @Ref);
DECLARE @i int, @n int, @m int, @before int, @pending bit, @NHotel int, @HomeHotel int;
DECLARE @t sysname, @col sysname, @key sysname, @idx sysname;
DECLARE @from nvarchar(200), @hotel nvarchar(20);
DECLARE @sql nvarchar(max), @SnapSql nvarchar(max) = N'', @cols nvarchar(max), @scols nvarchar(max);
DECLARE @msg nvarchar(2048);

SET LOCK_TIMEOUT 30000;
-- TRY / CATCH: lỗi biên dịch trong câu SQL động KHÔNG bị XACT_ABORT chặn — không có khối này, lô chạy tiếp và có thể COMMIT dở dang.
BEGIN TRY
BEGIN TRAN;

-- ═══════════════ 0. Khoá + kiểm trước (chưa đổi gì) ═══════════════
-- Khoá độc quyền tới hết giao dịch: không ai chèn khách sạn / danh mục / tham chiếu xen giữa lúc chuyển và lúc kiểm.
SELECT @n = COUNT(*) FROM dbo.Hotel             WITH (TABLOCKX, HOLDLOCK);
SELECT @n = COUNT(*) FROM dbo.GuestClass        WITH (TABLOCKX, HOLDLOCK);
SELECT @n = COUNT(*) FROM dbo.Unit              WITH (TABLOCKX, HOLDLOCK);
SELECT @n = COUNT(*) FROM dbo.BookingStatus     WITH (TABLOCKX, HOLDLOCK);
SELECT @n = COUNT(*) FROM dbo.AdvancedNote      WITH (TABLOCKX, HOLDLOCK);
SELECT @n = COUNT(*) FROM dbo.ComplaintCategory WITH (TABLOCKX, HOLDLOCK);
SELECT @n = COUNT(*) FROM dbo.Payment           WITH (TABLOCKX, HOLDLOCK);
SELECT @n = COUNT(*) FROM dbo.Product           WITH (TABLOCKX, HOLDLOCK);
SELECT @n = COUNT(*) FROM dbo.Service           WITH (TABLOCKX, HOLDLOCK);
SELECT @n = COUNT(*) FROM dbo.Customer          WITH (TABLOCKX, HOLDLOCK);
SELECT @n = COUNT(*) FROM dbo.Room              WITH (TABLOCKX, HOLDLOCK);
SELECT @n = COUNT(*) FROM dbo.RoomAdvancedNote  WITH (TABLOCKX, HOLDLOCK);
SELECT @n = COUNT(*) FROM dbo.Reservation       WITH (TABLOCKX, HOLDLOCK);
SELECT @n = COUNT(*) FROM dbo.Complaint         WITH (TABLOCKX, HOLDLOCK);

SELECT @NHotel = COUNT(*), @HomeHotel = MIN(Id) FROM dbo.Hotel;
PRINT N'CSDL: ' + DB_NAME() + CASE WHEN @DryRun = 1 THEN N'  [CHẠY THỬ — sẽ ROLLBACK]' ELSE N'  [CHẠY THẬT]' END;
PRINT N'0. Khách sạn: ' + CAST(@NHotel AS nvarchar(10)) + N' · khách sạn nhận dòng gốc (Id nhỏ nhất): ' + ISNULL(CAST(@HomeHotel AS nvarchar(10)), N'(không có)');

-- 0a. Trạng thái cột HotelId
IF EXISTS (SELECT 1 FROM @Cat c JOIN sys.columns s ON s.object_id = OBJECT_ID(N'dbo.' + QUOTENAME(c.Name)) AND s.name = N'HotelId'
           WHERE s.system_type_id <> TYPE_ID(N'int'))
    THROW 52501, N'Có bảng danh mục mang cột HotelId KHÔNG phải kiểu int — kiểm tay. Không có gì bị đổi.', 1;
UPDATE c SET Pending = CASE WHEN EXISTS (SELECT 1 FROM sys.columns s WHERE s.object_id = OBJECT_ID(N'dbo.' + QUOTENAME(c.Name)) AND s.name = N'HotelId' AND s.is_nullable = 0)
                            THEN 0 ELSE 1 END
FROM @Cat c;

-- 0b. Cột tham chiếu LẠ (bảng thêm sau lượt rà): thiếu một cột là tham chiếu lạc khách sạn
SET @msg = NULL;
SELECT @msg = STRING_AGG(CAST((t.name + N'.' + s.name) COLLATE DATABASE_DEFAULT AS nvarchar(max)), N', ')
FROM sys.tables t
JOIN sys.columns s ON s.object_id = t.object_id
JOIN @Cat c ON s.name COLLATE DATABASE_DEFAULT LIKE N'%' + c.Name + N'Id'
WHERE t.schema_id = SCHEMA_ID(N'dbo')
  AND NOT EXISTS (SELECT 1 FROM @Ref x WHERE x.Tbl = t.name COLLATE DATABASE_DEFAULT AND x.Col = s.name COLLATE DATABASE_DEFAULT);
IF @msg IS NOT NULL
BEGIN
    SET @msg = N'Có cột tham chiếu tới danh mục mà script CHƯA xử lý: ' + @msg + N'. Bổ sung vào bảng @Ref rồi chạy lại. Không có gì bị đổi.';
    THROW 52506, @msg, 1;
END;

-- 0c. Số dòng, trạng thái nửa chừng, trùng Code / Name, thiếu khách sạn
SET @i = 1;
WHILE @i <= @NCat
BEGIN
    SELECT @t = Name, @pending = Pending FROM @Cat WHERE Seq = @i;
    SET @sql = N'SELECT @n = COUNT(*) FROM dbo.' + QUOTENAME(@t) + N';';
    EXEC sys.sp_executesql @sql, N'@n int OUTPUT', @n = @before OUTPUT;
    UPDATE @Cat SET RowsBefore = @before WHERE Seq = @i;
    IF @pending = 1
    BEGIN
        IF COL_LENGTH(N'dbo.' + @t, N'HotelId') IS NOT NULL
        BEGIN
            SET @sql = N'SELECT @n = COUNT(*) FROM dbo.' + QUOTENAME(@t) + N' WHERE HotelId IS NOT NULL;';
            EXEC sys.sp_executesql @sql, N'@n int OUTPUT', @n = @n OUTPUT;
            IF @n > 0
            BEGIN
                SET @msg = N'Bảng ' + @t + N' ở trạng thái nửa chừng: cột HotelId còn cho NULL nhưng đã có giá trị (không do script này tạo) — kiểm tay. Không có gì bị đổi.';
                THROW 52502, @msg, 1;
            END;
        END;
        SET @sql = N'SELECT @n = (SELECT COUNT(*) FROM (SELECT Code FROM dbo.' + QUOTENAME(@t) + N' GROUP BY Code HAVING COUNT(*) > 1) a)'
                 + N' + (SELECT COUNT(*) FROM (SELECT Name FROM dbo.' + QUOTENAME(@t) + N' GROUP BY Name HAVING COUNT(*) > 1) b);';
        EXEC sys.sp_executesql @sql, N'@n int OUTPUT', @n = @n OUTPUT;
        IF @n > 0
        BEGIN
            SET @msg = N'Bảng ' + @t + N' có Code hoặc Name trùng — không trỏ lại theo Code và không tạo chỉ mục duy nhất được. Không có gì bị đổi.';
            THROW 52505, @msg, 1;
        END;
        IF @NHotel = 0 AND @before > 0
        BEGIN
            SET @msg = N'Chưa có khách sạn nào (dbo.Hotel rỗng) mà bảng ' + @t + N' đã có dữ liệu — không biết gán cho khách sạn nào. Tạo khách sạn trước rồi chạy lại. Không có gì bị đổi.';
            THROW 52504, @msg, 1;
        END;
    END;
    SET @i += 1;
END;

-- 0d. Tham chiếu mồ côi TRƯỚC khi chuyển (dòng danh mục, khách sạn hoặc phòng không tồn tại) — in đủ 7 cột rồi mới dừng
SET @m = 0;
SET @i = 1;
WHILE @i <= @NRef
BEGIN
    SELECT @t = Cat, @col = Col, @from = FromSql, @hotel = HotelExpr, @key = Tbl FROM @Ref WHERE Seq = @i;
    SET @sql = N'SELECT @n = COUNT(*) FROM ' + @from + N' WHERE r.' + QUOTENAME(@col) + N' IS NOT NULL'
             + N' AND (NOT EXISTS (SELECT 1 FROM dbo.' + QUOTENAME(@t) + N' o WHERE o.Id = r.' + QUOTENAME(@col) + N')'
             + N' OR NOT EXISTS (SELECT 1 FROM dbo.Hotel h WHERE h.Id = ' + @hotel + N'));';
    EXEC sys.sp_executesql @sql, N'@n int OUTPUT', @n = @n OUTPUT;
    IF @n > 0 PRINT N'   MỒ CÔI trước khi chuyển — ' + @key + N'.' + @col + N': ' + CAST(@n AS nvarchar(10)) + N' dòng';
    SET @m += @n;
    -- câu chụp (cột tham chiếu, khách sạn, Code, số dòng) dùng lại ở kiểm cuối
    SET @SnapSql += CASE WHEN @i > 1 THEN N' UNION ALL ' ELSE N'' END
                  + N'SELECT ' + CAST(@i AS nvarchar(10)) + N', ' + @hotel + N', o.Code, COUNT(*) FROM ' + @from
                  + N' JOIN dbo.' + QUOTENAME(@t) + N' o ON o.Id = r.' + QUOTENAME(@col) + N' GROUP BY ' + @hotel + N', o.Code';
    SET @i += 1;
END;
IF @m > 0
BEGIN
    SET @msg = N'Có ' + CAST(@m AS nvarchar(10)) + N' tham chiếu mồ côi từ trước (xem các dòng MỒ CÔI ở trên) — sửa dữ liệu rồi chạy lại. Không có gì bị đổi.';
    THROW 52503, @msg, 1;
END;
INSERT @SnapBefore (RefSeq, HotelId, Code, Cnt) EXEC sys.sp_executesql @SnapSql;

-- ═══════════════ 1. Thêm cột HotelId (NULL) ═══════════════
SET @i = 1;
WHILE @i <= @NCat
BEGIN
    SELECT @t = Name FROM @Cat WHERE Seq = @i;
    IF COL_LENGTH(N'dbo.' + @t, N'HotelId') IS NULL
    BEGIN
        SET @sql = N'ALTER TABLE dbo.' + QUOTENAME(@t) + N' ADD HotelId int NULL;';
        EXEC sys.sp_executesql @sql;
        PRINT N'1. + thêm cột dbo.' + @t + N'.HotelId';
    END
    ELSE PRINT N'1. = dbo.' + @t + N'.HotelId đã có';
    SET @i += 1;
END;

-- ═══════════════ 2. Bỏ chỉ mục duy nhất cũ (toàn hệ thống) — trước khi nhân bản ═══════════════
SET @i = 1;
WHILE @i <= @NCat
BEGIN
    SELECT @t = Name FROM @Cat WHERE Seq = @i;
    SET @m = 1;
    WHILE @m <= 2
    BEGIN
        SET @idx = N'UX_' + @t + N'_' + CASE @m WHEN 1 THEN N'Code' ELSE N'Name' END;
        IF EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.' + QUOTENAME(@t)) AND name = @idx)
        BEGIN
            SET @sql = N'DROP INDEX ' + QUOTENAME(@idx) + N' ON dbo.' + QUOTENAME(@t) + N';';
            EXEC sys.sp_executesql @sql;
            PRINT N'2. - bỏ chỉ mục cũ ' + @idx;
        END;
        SET @m += 1;
    END;
    SET @i += 1;
END;
SET @msg = NULL;
SELECT @msg = STRING_AGG(CAST(c.Name + N'.' + x.name COLLATE DATABASE_DEFAULT AS nvarchar(max)), N', ')
FROM @Cat c
JOIN sys.indexes x ON x.object_id = OBJECT_ID(N'dbo.' + QUOTENAME(c.Name))
WHERE x.is_unique = 1 AND x.is_primary_key = 0
  AND NOT EXISTS (SELECT 1 FROM sys.index_columns ic JOIN sys.columns s ON s.object_id = ic.object_id AND s.column_id = ic.column_id
                  WHERE ic.object_id = x.object_id AND ic.index_id = x.index_id AND ic.is_included_column = 0 AND s.name = N'HotelId');
IF @msg IS NOT NULL
BEGIN
    SET @msg = N'Còn chỉ mục / ràng buộc duy nhất không chứa HotelId ngoài định nghĩa sql-table: ' + @msg + N' — kiểm tay. ROLLBACK, không có gì bị đổi.';
    THROW 52507, @msg, 1;
END;

-- ═══════════════ 3. Gán dòng gốc  ·  4. Nhân bản cho khách sạn còn lại ═══════════════
SET @i = 1;
WHILE @i <= @NCat
BEGIN
    SELECT @t = Name, @pending = Pending FROM @Cat WHERE Seq = @i;
    IF @pending = 1 AND @NHotel > 0
    BEGIN
        SET @sql = N'UPDATE dbo.' + QUOTENAME(@t) + N' SET HotelId = @home WHERE HotelId IS NULL; SET @n = @@ROWCOUNT;';
        EXEC sys.sp_executesql @sql, N'@home int, @n int OUTPUT', @home = @HomeHotel, @n = @n OUTPUT;
        UPDATE @Cat SET Assigned = @n WHERE Seq = @i;
        PRINT N'3. ' + @t + N': gán ' + CAST(@n AS nvarchar(10)) + N' dòng gốc cho khách sạn Id = ' + CAST(@HomeHotel AS nvarchar(10));

        IF @NHotel > 1
        BEGIN
            -- mọi cột của bảng (đọc từ CSDL, để không bỏ sót cột nào), trừ Id, HotelId và bốn cột kiểm toán
            SELECT @cols  = STRING_AGG(CAST(QUOTENAME(s.name) AS nvarchar(max)), N', ') WITHIN GROUP (ORDER BY s.column_id),
                   @scols = STRING_AGG(CAST(N's.' + QUOTENAME(s.name) AS nvarchar(max)), N', ') WITHIN GROUP (ORDER BY s.column_id)
            FROM sys.columns s
            WHERE s.object_id = OBJECT_ID(N'dbo.' + QUOTENAME(@t)) AND s.is_identity = 0 AND s.is_computed = 0
              AND s.name NOT IN (N'HotelId', N'CreatedDate', N'CreatedUser', N'UpdatedDate', N'UpdatedUser');
            SET @sql = N'INSERT INTO dbo.' + QUOTENAME(@t) + N' (HotelId, ' + @cols + N', CreatedDate, CreatedUser)'
                     + N' SELECT h.Id, ' + @scols + N', @now, @user FROM dbo.' + QUOTENAME(@t) + N' s CROSS JOIN dbo.Hotel h'
                     + N' WHERE s.HotelId = @home AND h.Id <> @home'
                     + N' AND NOT EXISTS (SELECT 1 FROM dbo.' + QUOTENAME(@t) + N' d WHERE d.HotelId = h.Id AND d.Code = s.Code)'
                     + N' ORDER BY h.Id, s.Id; SET @n = @@ROWCOUNT;';
            EXEC sys.sp_executesql @sql, N'@home int, @now datetime2, @user int, @n int OUTPUT', @home = @HomeHotel, @now = @Now, @user = @CreatedUser, @n = @n OUTPUT;
            UPDATE @Cat SET Cloned = @n WHERE Seq = @i;
        END
        ELSE SET @n = 0;
        PRINT N'4. ' + @t + N': nhân bản ' + CAST(@n AS nvarchar(10)) + N' dòng cho ' + CAST(@NHotel - 1 AS nvarchar(10)) + N' khách sạn còn lại';
    END
    ELSE IF @pending = 0 PRINT N'3-4. ' + @t + N': đã chuyển từ trước — không gán, không nhân bản';
    SET @i += 1;
END;

-- ═══════════════ 5. Trỏ lại tham chiếu theo Code sang bản của đúng khách sạn ═══════════════
SET @i = 1;
WHILE @i <= @NRef
BEGIN
    SELECT @t = r.Cat, @col = r.Col, @from = r.FromSql, @hotel = r.HotelExpr, @key = r.Tbl, @pending = c.Pending
    FROM @Ref r JOIN @Cat c ON c.Name = r.Cat WHERE r.Seq = @i;
    IF @pending = 1
    BEGIN
        SET @sql = N'UPDATE r SET ' + QUOTENAME(@col) + N' = n.Id FROM ' + @from
                 + N' JOIN dbo.' + QUOTENAME(@t) + N' o ON o.Id = r.' + QUOTENAME(@col)
                 + N' JOIN dbo.' + QUOTENAME(@t) + N' n ON n.HotelId = ' + @hotel + N' AND n.Code = o.Code'
                 + N' WHERE o.HotelId <> ' + @hotel + N'; SET @n = @@ROWCOUNT;';
        EXEC sys.sp_executesql @sql, N'@n int OUTPUT', @n = @n OUTPUT;
        UPDATE @Ref SET Repointed = @n WHERE Seq = @i;
        PRINT N'5. ' + @key + N'.' + @col + N' → ' + @t + N': trỏ lại ' + CAST(@n AS nvarchar(10)) + N' dòng';
    END;
    SET @i += 1;
END;

-- ═══════════════ 6. KIỂM CUỐI (mọi số «SoDongSai» phải = 0) ═══════════════
SET @i = 1;
WHILE @i <= @NCat
BEGIN
    SELECT @t = Name, @pending = Pending, @before = RowsBefore FROM @Cat WHERE Seq = @i;

    SET @sql = N'SELECT @n = COUNT(*) FROM dbo.' + QUOTENAME(@t) + N' WHERE HotelId IS NULL;';
    EXEC sys.sp_executesql @sql, N'@n int OUTPUT', @n = @n OUTPUT;
    INSERT @Check (Item, Bad) VALUES (@t + N': dòng HotelId trống', @n);

    SET @sql = N'SELECT @n = COUNT(*) FROM dbo.' + QUOTENAME(@t) + N' x WHERE x.HotelId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Hotel h WHERE h.Id = x.HotelId);';
    EXEC sys.sp_executesql @sql, N'@n int OUTPUT', @n = @n OUTPUT;
    INSERT @Check (Item, Bad) VALUES (@t + N': dòng gắn khách sạn không tồn tại', @n);

    SET @sql = N'SELECT @n = COUNT(*) FROM dbo.' + QUOTENAME(@t) + N';';
    EXEC sys.sp_executesql @sql, N'@n int OUTPUT', @n = @n OUTPUT;
    UPDATE @Cat SET RowsAfter = @n WHERE Seq = @i;

    IF @pending = 1
    BEGIN
        INSERT @Check (Item, Bad) VALUES (@t + N': tổng dòng lệch «dòng trước × số khách sạn»', ABS(@n - @before * @NHotel));
        SET @sql = N'SELECT @n = COUNT(*) FROM dbo.Hotel h WHERE (SELECT COUNT(*) FROM dbo.' + QUOTENAME(@t) + N' x WHERE x.HotelId = h.Id) <> @before;';
        EXEC sys.sp_executesql @sql, N'@before int, @n int OUTPUT', @before = @before, @n = @n OUTPUT;
        INSERT @Check (Item, Bad) VALUES (@t + N': khách sạn không đủ số dòng danh mục', @n);
    END;
    SET @i += 1;
END;

SET @i = 1;
WHILE @i <= @NRef
BEGIN
    SELECT @t = Cat, @col = Col, @from = FromSql, @hotel = HotelExpr, @key = Tbl FROM @Ref WHERE Seq = @i;

    SET @sql = N'SELECT @n = COUNT(*) FROM ' + @from + N' LEFT JOIN dbo.' + QUOTENAME(@t) + N' o ON o.Id = r.' + QUOTENAME(@col)
             + N' WHERE r.' + QUOTENAME(@col) + N' IS NOT NULL AND (o.Id IS NULL OR NOT EXISTS (SELECT 1 FROM dbo.Hotel h WHERE h.Id = ' + @hotel + N'));';
    EXEC sys.sp_executesql @sql, N'@n int OUTPUT', @n = @n OUTPUT;
    INSERT @Check (Item, Bad) VALUES (@key + N'.' + @col + N': tham chiếu mồ côi', @n);

    SET @sql = N'SELECT @n = COUNT(*) FROM ' + @from + N' JOIN dbo.' + QUOTENAME(@t) + N' o ON o.Id = r.' + QUOTENAME(@col)
             + N' WHERE o.HotelId IS NULL OR ' + @hotel + N' IS NULL OR o.HotelId <> ' + @hotel + N';';
    EXEC sys.sp_executesql @sql, N'@n int OUTPUT', @n = @n OUTPUT;
    INSERT @Check (Item, Bad) VALUES (@key + N'.' + @col + N': tham chiếu lạc khách sạn', @n);
    SET @i += 1;
END;

-- Trỏ lại KHÔNG được làm đổi / mất tham chiếu: (cột, khách sạn, Code, số dòng) trước = sau
INSERT @SnapAfter (RefSeq, HotelId, Code, Cnt) EXEC sys.sp_executesql @SnapSql;
INSERT @Check (Item, Bad)
SELECT r.Tbl + N'.' + r.Col + N': nhóm (khách sạn, Code) lệch so với trước', SUM(CASE WHEN d.RefSeq IS NULL THEN 0 ELSE 1 END)
FROM @Ref r
LEFT JOIN (
    SELECT a.RefSeq FROM (SELECT RefSeq, HotelId, Code, Cnt FROM @SnapBefore EXCEPT SELECT RefSeq, HotelId, Code, Cnt FROM @SnapAfter) a
    UNION ALL
    SELECT b.RefSeq FROM (SELECT RefSeq, HotelId, Code, Cnt FROM @SnapAfter EXCEPT SELECT RefSeq, HotelId, Code, Cnt FROM @SnapBefore) b
) d ON d.RefSeq = r.Seq
GROUP BY r.Seq, r.Tbl, r.Col
ORDER BY r.Seq;

SELECT CAST(Name AS nvarchar(20)) AS DanhMuc,
       CAST(CASE WHEN Pending = 1 THEN N'chuyển lượt này' ELSE N'đã chuyển trước' END AS nvarchar(16)) AS TrangThai,
       RowsBefore AS DongTruoc, Assigned AS GanKhachSanGoc, Cloned AS NhanBan, RowsAfter AS DongSau
FROM @Cat ORDER BY Seq;
SELECT CAST(r.Tbl + N'.' + r.Col AS nvarchar(40)) AS CotThamChieu, CAST(r.Cat AS nvarchar(20)) AS DanhMuc,
       ISNULL((SELECT SUM(b.Cnt) FROM @SnapBefore b WHERE b.RefSeq = r.Seq), 0) AS ThamChieuTruoc,
       ISNULL((SELECT SUM(a.Cnt) FROM @SnapAfter a WHERE a.RefSeq = r.Seq), 0) AS ThamChieuSau,
       r.Repointed AS TroLai
FROM @Ref r ORDER BY r.Seq;
SELECT Seq AS STT, CAST(Item AS nvarchar(90)) AS KiemTra, Bad AS SoDongSai FROM @Check ORDER BY Seq;

IF EXISTS (SELECT 1 FROM @Check WHERE Bad <> 0)
BEGIN
    SET @msg = NULL;
    SELECT @msg = STRING_AGG(CAST(Item + N' = ' + CAST(Bad AS nvarchar(10)) AS nvarchar(max)), N'; ') WITHIN GROUP (ORDER BY Seq) FROM @Check WHERE Bad <> 0;
    SET @msg = N'KIỂM CUỐI KHÔNG ĐẠT (đã ROLLBACK, không có gì bị đổi): ' + @msg;
    THROW 52510, @msg, 1;
END;
SELECT @n = COUNT(*) FROM @Check;
PRINT N'6. Kiểm cuối ĐẠT: ' + CAST(@n AS nvarchar(10)) + N' phép kiểm đều = 0';

-- ═══════════════ 7. HotelId NOT NULL  ·  8. Chỉ mục duy nhất theo khách sạn ═══════════════
SET @i = 1;
WHILE @i <= @NCat
BEGIN
    SELECT @t = Name FROM @Cat WHERE Seq = @i;
    IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.' + QUOTENAME(@t)) AND name = N'HotelId' AND is_nullable = 1)
    BEGIN
        SET @sql = N'ALTER TABLE dbo.' + QUOTENAME(@t) + N' ALTER COLUMN HotelId int NOT NULL;';
        EXEC sys.sp_executesql @sql;
        PRINT N'7. dbo.' + @t + N'.HotelId → NOT NULL';
    END;
    SET @m = 1;
    WHILE @m <= 2
    BEGIN
        SET @col = CASE @m WHEN 1 THEN N'Code' ELSE N'Name' END;
        SET @idx = N'UX_' + @t + N'_HotelId_' + @col;
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.' + QUOTENAME(@t)) AND name = @idx)
        BEGIN
            SET @sql = N'CREATE UNIQUE NONCLUSTERED INDEX ' + QUOTENAME(@idx) + N' ON dbo.' + QUOTENAME(@t) + N' (HotelId, ' + QUOTENAME(@col) + N');';
            EXEC sys.sp_executesql @sql;
            PRINT N'8. + tạo chỉ mục ' + @idx;
        END
        ELSE PRINT N'8. = chỉ mục ' + @idx + N' đã có';
        SET @m += 1;
    END;
    SET @i += 1;
END;

-- Kiểm lại lược đồ: cột int NOT NULL · 12 chỉ mục mới đúng định nghĩa · không còn chỉ mục cũ
SELECT @n = COUNT(*) FROM @Cat c
WHERE NOT EXISTS (SELECT 1 FROM sys.columns s WHERE s.object_id = OBJECT_ID(N'dbo.' + QUOTENAME(c.Name)) AND s.name = N'HotelId'
                  AND s.system_type_id = TYPE_ID(N'int') AND s.is_nullable = 0);
SELECT @m = COUNT(*) FROM @Cat c CROSS JOIN (VALUES (N'Code'), (N'Name')) k(KeyCol)
WHERE NOT EXISTS (
    SELECT 1 FROM sys.indexes x
    WHERE x.object_id = OBJECT_ID(N'dbo.' + QUOTENAME(c.Name)) AND x.name COLLATE DATABASE_DEFAULT = N'UX_' + c.Name + N'_HotelId_' + k.KeyCol
      AND x.[type] = 2 AND x.is_unique = 1 AND x.has_filter = 0 AND x.is_disabled = 0
      AND (SELECT COUNT(*) FROM sys.index_columns ic WHERE ic.object_id = x.object_id AND ic.index_id = x.index_id) = 2
      AND EXISTS (SELECT 1 FROM sys.index_columns ic JOIN sys.columns s ON s.object_id = ic.object_id AND s.column_id = ic.column_id
                  WHERE ic.object_id = x.object_id AND ic.index_id = x.index_id AND ic.key_ordinal = 1 AND s.name = N'HotelId')
      AND EXISTS (SELECT 1 FROM sys.index_columns ic JOIN sys.columns s ON s.object_id = ic.object_id AND s.column_id = ic.column_id
                  WHERE ic.object_id = x.object_id AND ic.index_id = x.index_id AND ic.key_ordinal = 2 AND s.name COLLATE DATABASE_DEFAULT = k.KeyCol));
SELECT @m += COUNT(*) FROM @Cat c CROSS JOIN (VALUES (N'Code'), (N'Name')) k(KeyCol)
JOIN sys.indexes x ON x.object_id = OBJECT_ID(N'dbo.' + QUOTENAME(c.Name)) AND x.name COLLATE DATABASE_DEFAULT = N'UX_' + c.Name + N'_' + k.KeyCol;
IF @n <> 0 OR @m <> 0
BEGIN
    SET @msg = N'Lược đồ sau chuyển không đúng định nghĩa: cột HotelId sai ' + CAST(@n AS nvarchar(10)) + N' bảng · chỉ mục sai / còn chỉ mục cũ ' + CAST(@m AS nvarchar(10)) + N'. ROLLBACK, không có gì bị đổi.';
    THROW 52511, @msg, 1;
END;
PRINT N'8. Kiểm lại lược đồ ĐẠT: 6 cột HotelId int NOT NULL · 12 chỉ mục (HotelId, Code) / (HotelId, Name) · không còn chỉ mục cũ';

SELECT @n = SUM(Assigned), @m = SUM(Cloned) FROM @Cat;
SELECT @before = SUM(Repointed) FROM @Ref;
PRINT N'TỔNG: gán ' + CAST(@n AS nvarchar(10)) + N' dòng gốc · nhân bản ' + CAST(@m AS nvarchar(10)) + N' dòng · trỏ lại ' + CAST(@before AS nvarchar(10)) + N' tham chiếu · xoá 0 dòng · SeedLedger giữ nguyên';

IF @DryRun = 1
BEGIN
    ROLLBACK TRAN;
    PRINT N'>>> CHẠY THỬ (@DryRun = 1): đã ROLLBACK, CSDL KHÔNG đổi. Duyệt các dòng trên rồi đặt @DryRun = 0 để chạy thật.';
END
ELSE
BEGIN
    COMMIT TRAN;
    PRINT N'>>> ĐÃ CHẠY THẬT (COMMIT): sáu danh mục MOD-01 đã theo khách sạn. Khởi động API PMS bản mới.';
END;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRAN;
    PRINT N'>>> LỖI: đã ROLLBACK, CSDL KHÔNG đổi. Xem thông báo lỗi bên dưới.';
    THROW;      -- ném lại đúng lỗi gốc, dừng lô ⇒ không ghi sổ
END CATCH;
SET LOCK_TIMEOUT -1;

-- ── Ghi sổ (README mục 7) — NGOÀI giao dịch; chỉ khi chạy thật; thời gian = giờ Việt Nam ──
IF @DryRun = 0 AND OBJECT_ID(N'adm.SchemaVersion', N'U') IS NOT NULL
BEGIN
    UPDATE adm.SchemaVersion SET LastAppliedAt = DATEADD(HOUR, 7, SYSUTCDATETIME()), RunCount = RunCount + 1, AppliedBy = SUSER_SNAME(), HostName = HOST_NAME()
    WHERE Script = N'2026-11-27_mod01-danh-muc-theo-khach-san.sql';
    IF @@ROWCOUNT = 0
        INSERT INTO adm.SchemaVersion (Script, AppVersion, AppliedAt, LastAppliedAt)
        VALUES (N'2026-11-27_mod01-danh-muc-theo-khach-san.sql', @AppVersion, DATEADD(HOUR, 7, SYSUTCDATETIME()), DATEADD(HOUR, 7, SYSUTCDATETIME()));
END;

/* ── Rollback (KHÔNG tự chạy; chỉ khi dev duyệt) ──
   Đường lùi CHÍNH: khôi phục từ bản sao lưu chụp ngay trước khi chạy thật.
   Lùi tay CHỈ được khi lần chạy thật báo «nhân bản 0 dòng · trỏ lại 0 tham chiếu» (một khách sạn) VÀ từ đó chưa thêm dòng danh mục nào ở khách sạn khác
   (nếu có Code / Name trùng giữa hai khách sạn thì chỉ mục cũ không tạo lại được). Có nhân bản ⇒ lùi tay phải xoá dòng, dùng bản sao lưu.
   SET XACT_ABORT ON;
   BEGIN TRAN;
     DROP INDEX UX_GuestClass_HotelId_Code ON dbo.GuestClass;               DROP INDEX UX_GuestClass_HotelId_Name ON dbo.GuestClass;
     DROP INDEX UX_Unit_HotelId_Code ON dbo.Unit;                           DROP INDEX UX_Unit_HotelId_Name ON dbo.Unit;
     DROP INDEX UX_BookingStatus_HotelId_Code ON dbo.BookingStatus;         DROP INDEX UX_BookingStatus_HotelId_Name ON dbo.BookingStatus;
     DROP INDEX UX_AdvancedNote_HotelId_Code ON dbo.AdvancedNote;           DROP INDEX UX_AdvancedNote_HotelId_Name ON dbo.AdvancedNote;
     DROP INDEX UX_ComplaintCategory_HotelId_Code ON dbo.ComplaintCategory; DROP INDEX UX_ComplaintCategory_HotelId_Name ON dbo.ComplaintCategory;
     DROP INDEX UX_Payment_HotelId_Code ON dbo.Payment;                     DROP INDEX UX_Payment_HotelId_Name ON dbo.Payment;
     ALTER TABLE dbo.GuestClass DROP COLUMN HotelId;        ALTER TABLE dbo.Unit DROP COLUMN HotelId;
     ALTER TABLE dbo.BookingStatus DROP COLUMN HotelId;     ALTER TABLE dbo.AdvancedNote DROP COLUMN HotelId;
     ALTER TABLE dbo.ComplaintCategory DROP COLUMN HotelId; ALTER TABLE dbo.Payment DROP COLUMN HotelId;
     CREATE UNIQUE NONCLUSTERED INDEX UX_GuestClass_Code ON dbo.GuestClass (Code);               CREATE UNIQUE NONCLUSTERED INDEX UX_GuestClass_Name ON dbo.GuestClass (Name);
     CREATE UNIQUE NONCLUSTERED INDEX UX_Unit_Code ON dbo.Unit (Code);                           CREATE UNIQUE NONCLUSTERED INDEX UX_Unit_Name ON dbo.Unit (Name);
     CREATE UNIQUE NONCLUSTERED INDEX UX_BookingStatus_Code ON dbo.BookingStatus (Code);         CREATE UNIQUE NONCLUSTERED INDEX UX_BookingStatus_Name ON dbo.BookingStatus (Name);
     CREATE UNIQUE NONCLUSTERED INDEX UX_AdvancedNote_Code ON dbo.AdvancedNote (Code);           CREATE UNIQUE NONCLUSTERED INDEX UX_AdvancedNote_Name ON dbo.AdvancedNote (Name);
     CREATE UNIQUE NONCLUSTERED INDEX UX_ComplaintCategory_Code ON dbo.ComplaintCategory (Code); CREATE UNIQUE NONCLUSTERED INDEX UX_ComplaintCategory_Name ON dbo.ComplaintCategory (Name);
     CREATE UNIQUE NONCLUSTERED INDEX UX_Payment_Code ON dbo.Payment (Code);                     CREATE UNIQUE NONCLUSTERED INDEX UX_Payment_Name ON dbo.Payment (Name);
     DELETE FROM adm.SchemaVersion WHERE Script = N'2026-11-27_mod01-danh-muc-theo-khach-san.sql';
   COMMIT TRAN; */
