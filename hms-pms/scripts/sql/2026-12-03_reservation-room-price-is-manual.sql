/*
   2026-12-03 — reservation-room-price-is-manual (PMS): THÊM cột dbo.ReservationRoomPrice.IsManual bit NOT NULL DEFAULT (0) — đánh dấu ĐÊM có giá nhập tay
     (MOD-06 · module #28 · F-06-04 R-06-04-16 / -17 / -18 ĐỔI 2026-12-03 theo dev, UI-06-01-14 «sửa giá TỪNG ĐÊM»; decisions #86).
   Điền dữ liệu cũ: dòng giá của phòng-đơn có ReservationRoom.IsDefaultPrice = 0 (giá tay CẢ phòng trước ngày 2026-12-03) ⇒ IsManual = 1, để đổi nhóm nguồn khách / đối tác / loại phòng
     vẫn bỏ qua đúng các đêm đó như trước (trước đây bỏ qua cả phòng theo IsDefaultPrice). Dòng khác giữ 0.
   Mã EF đi kèm: Domain/ReservationRoomPrice.cs (IsManual) + Persistence/Configurations/ReservationRoomPriceConfiguration.cs (HasDefaultValue(false)). DDL nền: _contracts/_architecture/sql-table/ReservationRoomPrice.sql
     (đã sửa cùng lượt; schema.current.sql sinh lại bằng scripts/sql-table/build-install-script.mjs của thư mục dự án). Mã mới đọc / ghi cột này ⇒ PHẢI chạy script TRƯỚC khi chạy bản API mới.

   CSDL ĐÍCH: OPER (CSDL NGHIỆP VỤ của PMS, vd HMS.OPER). KHÔNG chạy trên CSDL của máy chủ SSO (tự từ chối nếu thấy adm.IdpSession / adm.App — dừng 52002).
   Nhóm: A (chỉ THÊM một cột có mặc định + điền dữ liệu cho dòng cũ; KHÔNG khoá ngoại — A-60). Chạy lặp an toàn: CÓ (cột đã có đúng định nghĩa ⇒ không thêm, KHÔNG điền lại; bước điền chỉ chạy ở lần VỪA thêm cột, chạm dòng IsManual = 0
     của phòng-đơn IsDefaultPrice = 0 — sau khi có «sửa giá theo đêm», đêm «tra lại bảng giá» của phòng-đơn giá tay mang IsManual = 0 đúng nghĩa, xem decisions #86).
   MỘT giao dịch (XACT_ABORT ON, chờ khoá tối đa 30 giây). MẶC ĐỊNH @DryRun = 1: làm hết trong giao dịch rồi ROLLBACK.
   Phụ thuộc: bảng dbo.ReservationRoomPrice, dbo.ReservationRoom + 2026-11-20_adm-tables-for-app-db.sql (adm.SchemaVersion).

   MÃ LỖI (THROW): 52001 sai bảng mã · 52002 chạy nhầm CSDL / thiếu bảng · 52003 chưa xác nhận CSDL · 52702 cột đã có nhưng sai kiểu / cho NULL / thiếu mặc định 0 · 52710 lược đồ sau khi thêm không đúng định nghĩa.

   Chạy:  sqlcmd -S <máy> -d <CSDL nghiệp vụ> -E -b -I -f 65001 -i scripts\sql\2026-12-03_reservation-room-price-is-manual.sql   (chạy ở thư mục repo hms-pms)
          SAO LƯU CSDL trước khi chạy thật. Trước đó SỬA @ConfirmDb = đúng tên CSDL; kiểm bằng @DryRun = 1; duyệt xong đặt @DryRun = 0.
   Kiểm sau khi chạy (chỉ đọc): SELECT COUNT(*) FROM dbo.ReservationRoomPrice p JOIN dbo.ReservationRoom r ON r.Id = p.ReservationRoomId WHERE r.IsDefaultPrice = 0 AND p.IsManual = 0;   -- phải = 0
   Rollback (KHÔNG tự chạy; chỉ khi CHƯA chạy bản API mới — sau đó IsManual mang thông tin «đêm giá tay» không suy lại được):
          ALTER TABLE dbo.ReservationRoomPrice DROP CONSTRAINT DF_ReservationRoomPrice_IsManual; ALTER TABLE dbo.ReservationRoomPrice DROP COLUMN IsManual;
          DELETE FROM adm.SchemaVersion WHERE Script = N'2026-12-03_reservation-room-price-is-manual.sql';
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET LOCK_TIMEOUT 30000;
IF UNICODE(N'ồ') <> 7891 THROW 52001, N'Sai bang ma: chay lai bang sqlcmd -f 65001 -i <file>', 1;
IF OBJECT_ID(N'dbo.ReservationRoomPrice', N'U') IS NULL OR OBJECT_ID(N'dbo.ReservationRoom', N'U') IS NULL
   OR OBJECT_ID(N'adm.SchemaVersion', N'U') IS NULL
   OR OBJECT_ID(N'adm.IdpSession', N'U') IS NOT NULL OR OBJECT_ID(N'adm.App', N'U') IS NOT NULL
    THROW 52002, N'Chạy nhầm CSDL hoặc thiếu bảng: script chỉ chạy trên CSDL NGHIỆP VỤ của PMS (cần dbo.ReservationRoomPrice, dbo.ReservationRoom, adm.SchemaVersion; KHÔNG được có adm.IdpSession / adm.App của máy chủ SSO). Không có gì bị đổi.', 1;

-- ⚠ BẮT BUỘC SỬA: đặt đúng tên CSDL nghiệp vụ. Để trống / sai tên → dừng, không đổi gì.
DECLARE @ConfirmDb   sysname       = N'';
DECLARE @DryRun      bit           = 1;                  -- MẶC ĐỊNH 1 = chạy thử (làm hết rồi ROLLBACK) · duyệt xong đặt 0 = chạy thật (COMMIT)
DECLARE @AppVersion  nvarchar(20)  = N'0.1.0';           -- ghi sổ adm.SchemaVersion — sửa theo bản phát hành của phần mềm

IF @ConfirmDb = N'' OR DB_NAME() <> @ConfirmDb
    THROW 52003, N'CHƯA XÁC NHẬN CSDL: sửa dòng khai báo @ConfirmDb = đúng tên CSDL nghiệp vụ (đang kết nối CSDL khác hoặc để trống). Không có gì bị đổi.', 1;

PRINT N'CSDL: ' + DB_NAME() + CASE WHEN @DryRun = 1 THEN N'  [CHẠY THỬ — sẽ ROLLBACK]' ELSE N'  [CHẠY THẬT]' END;

BEGIN TRAN;

DECLARE @Added bit = 0, @Filled int = 0;

-- 1. Cột IsManual bit NOT NULL DEFAULT (0) — thêm khi chưa có; đã có thì PHẢI đúng kiểu / NOT NULL / mặc định 0.
IF COL_LENGTH(N'dbo.ReservationRoomPrice', N'IsManual') IS NULL
BEGIN
    -- sp_executesql: cột / ràng buộc mới trong CÙNG lô lệnh chưa được biên dịch thấy nếu viết thẳng ở các câu sau
    EXEC sys.sp_executesql N'ALTER TABLE dbo.ReservationRoomPrice ADD IsManual bit NOT NULL CONSTRAINT DF_ReservationRoomPrice_IsManual DEFAULT (0);';
    SET @Added = 1;
    PRINT N'  + thêm cột dbo.ReservationRoomPrice.IsManual bit NOT NULL DEFAULT (0)';
END
ELSE IF NOT EXISTS (SELECT 1 FROM sys.columns c JOIN sys.types y ON y.user_type_id = c.user_type_id
                    JOIN sys.default_constraints d ON d.object_id = c.default_object_id
                    WHERE c.object_id = OBJECT_ID(N'dbo.ReservationRoomPrice') AND c.name = N'IsManual' AND y.name = N'bit' AND c.is_nullable = 0
                      AND REPLACE(REPLACE(d.definition, N'(', N''), N')', N'') = N'0')
    THROW 52702, N'Cột dbo.ReservationRoomPrice.IsManual đã có nhưng không đúng định nghĩa (cần bit NOT NULL DEFAULT (0)). Không có gì bị đổi.', 1;
ELSE
    PRINT N'  = đã có cột dbo.ReservationRoomPrice.IsManual — giữ nguyên';

-- 2. Điền dữ liệu cũ — CHỈ ở lần vừa thêm cột: phòng-đơn giá tay CẢ phòng (IsDefaultPrice = 0, cách làm trước 2026-12-03) ⇒ mọi đêm của nó là đêm giá tay.
--    Cột đã có (chạy lại / bản API mới đã ghi) ⇒ KHÔNG điền lại: sau khi có «sửa giá theo đêm», phòng-đơn IsDefaultPrice = 0 có thể có đêm đã «tra lại bảng giá» (IsManual = 0 đúng nghĩa).
DECLARE @Left int = 0;
IF @Added = 1
BEGIN
    EXEC sys.sp_executesql N'UPDATE p SET p.IsManual = 1
        FROM dbo.ReservationRoomPrice p
        JOIN dbo.ReservationRoom r ON r.Id = p.ReservationRoomId
        WHERE r.IsDefaultPrice = 0 AND p.IsManual = 0;
        SET @n = @@ROWCOUNT;', N'@n int OUTPUT', @n = @Filled OUTPUT;
    PRINT N'  điền IsManual = 1 cho ' + CAST(@Filled AS nvarchar(10)) + N' dòng giá của phòng-đơn IsDefaultPrice = 0';
    EXEC sys.sp_executesql N'SELECT @x = COUNT(*) FROM dbo.ReservationRoomPrice p JOIN dbo.ReservationRoom r ON r.Id = p.ReservationRoomId WHERE r.IsDefaultPrice = 0 AND p.IsManual = 0;',
        N'@x int OUTPUT', @x = @Left OUTPUT;
END
ELSE
    PRINT N'  = cột đã có — KHÔNG điền lại dữ liệu cũ';

-- 3. Kiểm cuối
IF NOT EXISTS (SELECT 1 FROM sys.columns c JOIN sys.types y ON y.user_type_id = c.user_type_id
               JOIN sys.default_constraints d ON d.object_id = c.default_object_id
               WHERE c.object_id = OBJECT_ID(N'dbo.ReservationRoomPrice') AND c.name = N'IsManual' AND y.name = N'bit' AND c.is_nullable = 0)
   OR @Left <> 0
    THROW 52710, N'Lược đồ / dữ liệu sau khi thêm không đúng định nghĩa (thiếu cột / mặc định, hoặc còn đêm của phòng-đơn giá tay chưa đánh dấu). ROLLBACK.', 1;

PRINT N'Cột mới: ' + CASE WHEN @Added = 1 THEN N'1' ELSE N'0' END + N' · dòng điền: ' + CAST(@Filled AS nvarchar(10));

IF @DryRun = 1
BEGIN
    ROLLBACK TRAN;
    PRINT N'>>> CHẠY THỬ (@DryRun = 1): đã ROLLBACK, CSDL KHÔNG đổi.';
END
ELSE
BEGIN
    COMMIT TRAN;
    PRINT N'>>> ĐÃ CHẠY THẬT (COMMIT).';
END;

IF @DryRun = 0
BEGIN
    UPDATE adm.SchemaVersion SET LastAppliedAt = DATEADD(HOUR, 7, SYSUTCDATETIME()), RunCount = RunCount + 1, AppliedBy = SUSER_SNAME(), HostName = HOST_NAME()
    WHERE Script = N'2026-12-03_reservation-room-price-is-manual.sql';
    IF @@ROWCOUNT = 0
        INSERT INTO adm.SchemaVersion (Script, AppVersion, AppliedAt, LastAppliedAt)
        VALUES (N'2026-12-03_reservation-room-price-is-manual.sql', @AppVersion, DATEADD(HOUR, 7, SYSUTCDATETIME()), DATEADD(HOUR, 7, SYSUTCDATETIME()));
END;
