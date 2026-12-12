/*
   2026-12-12 — ca-ngay-he-thong-dot-2 (PMS): THÊM SÁU cột ngày hệ thống cho phần còn lại của màn Ca (Shift decisions #45, dev chốt 2026-12-12 «Làm đi» sau đợt 1 `2026-12-12_ca-ngay-he-thong.sql`):
       dbo.ShiftCloseRequest.BusinessDate        date NULL — ngày hệ thống lúc GỬI yêu cầu đóng ca («Chờ duyệt»)
       dbo.ShiftCloseRequest.DecidedBusinessDate date NULL — ngày hệ thống lúc Duyệt / Từ chối / Rút yêu cầu (đi cùng UpdatedDate)
       dbo.ShiftOpeningEdit.BusinessDate         date NULL — ngày hệ thống lúc Sửa tiền đầu ca (lịch sử sửa ở báo cáo bàn giao)
       dbo.Shift.FirstCountedBusinessDate        date NULL — ngày hệ thống lúc đếm tiền lần đầu (đi cùng FirstCountedAt)
       dbo.ShiftCashMovement.DecidedBusinessDate date NULL — ngày hệ thống lúc Xác nhận / Từ chối khoản chi (đi cùng DecidedAt)
       dbo.ShiftCashMovement.VoidedBusinessDate  date NULL — ngày hệ thống lúc Huỷ khoản (đi cùng UpdatedDate khi IsVoided)
   Giờ thật (CreatedDate, UpdatedDate, FirstCountedAt, DecidedAt) GIỮ NGUYÊN làm nhật ký VÀ làm mốc so «sau lần đếm đầu»; sáu cột mới chỉ để HIỂN THỊ, KHÔNG so, KHÔNG chặn thao tác nào.
   Máy chủ chép từ TimeSystem (VW-01) lúc ghi; khách sạn chưa có dòng TimeSystem ⇒ để trống.
   DÒNG CŨ: để NULL (script KHÔNG đoán ngày cho dữ liệu có sẵn) — màn rơi về ngày giờ thật cho dòng trống.

   Mã EF đi kèm: Domain/ShiftCloseRequest.cs · ShiftOpeningEdit.cs · Shift.cs · ShiftCashMovement.cs · Persistence/Configurations/(cùng tên)Configuration.cs (HasColumnType("date")).
   DDL nền: _contracts/_architecture/sql-table/ShiftCloseRequest.sql · ShiftOpeningEdit.sql · Shift.sql · ShiftCashMovement.sql · sql/schema.current.sql.
   THỨ TỰ TRIỂN KHAI: chạy script TRƯỚC khi chạy bản API mới (bản mới đọc / ghi sáu cột này; thiếu cột ⇒ lỗi SQL «Invalid column name»). Bản API cũ chạy tiếp được sau script (cột NULL, không dùng).

   CSDL ĐÍCH: OPER (CSDL NGHIỆP VỤ của PMS, vd HMS.OPER). KHÔNG chạy trên CSDL của máy chủ SSO (tự từ chối nếu thấy adm.IdpSession / adm.App — dừng 52002).
   Nhóm: A (chỉ THÊM cột có thể trống, không mặc định, không ràng buộc). Chạy lặp an toàn: CÓ (IF COL_LENGTH IS NULL; cột đã có nhưng sai kiểu ⇒ dừng 52702, không đổi gì).
   MỘT giao dịch (XACT_ABORT ON, chờ khoá tối đa 30 giây). MẶC ĐỊNH @DryRun = 1: làm hết trong giao dịch rồi ROLLBACK.
   Phụ thuộc: bảng Shift, ShiftCloseRequest, ShiftOpeningEdit, ShiftCashMovement đã có + 2026-11-20_adm-tables-for-app-db.sql (adm.SchemaVersion). Không cần đợt 1 chạy trước (hai đợt độc lập).

   MÃ LỖI (THROW): 52001 sai bảng mã · 52002 chạy nhầm CSDL / thiếu bảng · 52003 chưa xác nhận CSDL · 52702 cột đã có nhưng sai kiểu (không phải date NULL) · 52710 lược đồ sau khi thêm không đúng định nghĩa.

   Chạy:  sqlcmd -S <máy> -d <CSDL nghiệp vụ> -E -b -I -f 65001 -i scripts\sql\2026-12-12_ca-ngay-he-thong-dot-2.sql   (chạy ở thư mục repo hms-pms)
          SAO LƯU CSDL trước khi chạy thật. Trước đó SỬA @ConfirmDb = đúng tên CSDL; kiểm bằng @DryRun = 1; duyệt xong đặt @DryRun = 0.
          Sau khi chạy thật: xuất lại baseline / schema.current.sql theo quy trình của dự án (script KHÔNG tự làm).
   Rollback (KHÔNG tự chạy; mất giá trị ngày hệ thống đã ghi, không mất dữ liệu khác): ALTER TABLE dbo.ShiftCloseRequest DROP COLUMN BusinessDate, DecidedBusinessDate;
          ALTER TABLE dbo.ShiftOpeningEdit DROP COLUMN BusinessDate; ALTER TABLE dbo.Shift DROP COLUMN FirstCountedBusinessDate;
          ALTER TABLE dbo.ShiftCashMovement DROP COLUMN DecidedBusinessDate, VoidedBusinessDate; DELETE FROM adm.SchemaVersion WHERE Script = N'2026-12-12_ca-ngay-he-thong-dot-2.sql';
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET LOCK_TIMEOUT 30000;
IF UNICODE(N'ồ') <> 7891 THROW 52001, N'Sai bang ma: chay lai bang sqlcmd -f 65001 -i <file>', 1;
IF OBJECT_ID(N'dbo.Shift', N'U') IS NULL OR OBJECT_ID(N'dbo.ShiftCloseRequest', N'U') IS NULL OR OBJECT_ID(N'dbo.ShiftOpeningEdit', N'U') IS NULL
   OR OBJECT_ID(N'dbo.ShiftCashMovement', N'U') IS NULL OR OBJECT_ID(N'adm.SchemaVersion', N'U') IS NULL
   OR OBJECT_ID(N'adm.IdpSession', N'U') IS NOT NULL OR OBJECT_ID(N'adm.App', N'U') IS NOT NULL
    THROW 52002, N'Chạy nhầm CSDL hoặc thiếu bảng: script chỉ chạy trên CSDL NGHIỆP VỤ của PMS (cần dbo.Shift, dbo.ShiftCloseRequest, dbo.ShiftOpeningEdit, dbo.ShiftCashMovement, adm.SchemaVersion; KHÔNG được có adm.IdpSession / adm.App của máy chủ SSO). Không có gì bị đổi.', 1;

-- ⚠ BẮT BUỘC SỬA: đặt đúng tên CSDL nghiệp vụ. Để trống / sai tên → dừng, không đổi gì.
DECLARE @ConfirmDb   sysname       = N'';
DECLARE @DryRun      bit           = 1;                  -- MẶC ĐỊNH 1 = chạy thử (làm hết rồi ROLLBACK) · duyệt xong đặt 0 = chạy thật (COMMIT)
DECLARE @AppVersion  nvarchar(20)  = N'0.1.0';           -- ghi sổ adm.SchemaVersion — sửa theo bản phát hành của phần mềm

IF @ConfirmDb = N'' OR DB_NAME() <> @ConfirmDb
    THROW 52003, N'CHƯA XÁC NHẬN CSDL: sửa dòng khai báo @ConfirmDb = đúng tên CSDL nghiệp vụ (đang kết nối CSDL khác hoặc để trống). Không có gì bị đổi.', 1;

-- Danh sách cột cần có: (bảng, cột).
DECLARE @Cols TABLE (Id int IDENTITY(1,1) PRIMARY KEY, TableName sysname NOT NULL, ColName sysname NOT NULL);
INSERT INTO @Cols (TableName, ColName) VALUES
    (N'ShiftCloseRequest', N'BusinessDate'), (N'ShiftCloseRequest', N'DecidedBusinessDate'),
    (N'ShiftOpeningEdit', N'BusinessDate'),
    (N'Shift', N'FirstCountedBusinessDate'),
    (N'ShiftCashMovement', N'DecidedBusinessDate'), (N'ShiftCashMovement', N'VoidedBusinessDate');

BEGIN TRAN;

-- Cột đã có thì phải ĐÚNG kiểu date, cho phép trống; sai kiểu ⇒ dừng (không đổi gì).
DECLARE @Bad sysname = (
    SELECT TOP (1) c.TableName + N'.' + c.ColName
    FROM @Cols c
    WHERE COL_LENGTH(N'dbo.' + c.TableName, c.ColName) IS NOT NULL
      AND NOT EXISTS (SELECT 1 FROM sys.columns k JOIN sys.types t ON t.user_type_id = k.user_type_id
                      WHERE k.object_id = OBJECT_ID(N'dbo.' + c.TableName) AND k.name = c.ColName AND t.name = N'date' AND k.is_nullable = 1));
IF @Bad IS NOT NULL
BEGIN
    DECLARE @BadMsg nvarchar(400) = N'dbo.' + @Bad + N' đã có nhưng không phải date NULL. Không có gì bị đổi.';
    THROW 52702, @BadMsg, 1;
END;

DECLARE @i int = 1, @n int = (SELECT COUNT(*) FROM @Cols), @t sysname, @c sysname, @sql nvarchar(400);
WHILE @i <= @n
BEGIN
    SELECT @t = TableName, @c = ColName FROM @Cols WHERE Id = @i;
    IF COL_LENGTH(N'dbo.' + @t, @c) IS NULL
    BEGIN
        SET @sql = N'ALTER TABLE dbo.' + QUOTENAME(@t) + N' ADD ' + QUOTENAME(@c) + N' date NULL;';
        EXEC (@sql);
        PRINT N'  + thêm dbo.' + @t + N'.' + @c + N' (date NULL)';
    END
    ELSE PRINT N'  = đã có dbo.' + @t + N'.' + @c;
    SET @i += 1;
END;

-- kiểm cuối: đủ sáu cột, đúng kiểu date, cho phép trống
IF (SELECT COUNT(*) FROM @Cols c
    WHERE EXISTS (SELECT 1 FROM sys.columns k JOIN sys.types t ON t.user_type_id = k.user_type_id
                  WHERE k.object_id = OBJECT_ID(N'dbo.' + c.TableName) AND k.name = c.ColName AND t.name = N'date' AND k.is_nullable = 1)) <> 6
    THROW 52710, N'Lược đồ sau khi thêm không đúng định nghĩa (cần đủ sáu cột ngày hệ thống đều date NULL). Không có gì bị đổi.', 1;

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
    WHERE Script = N'2026-12-12_ca-ngay-he-thong-dot-2.sql';
    IF @@ROWCOUNT = 0
        INSERT INTO adm.SchemaVersion (Script, AppVersion, AppliedAt, LastAppliedAt)
        VALUES (N'2026-12-12_ca-ngay-he-thong-dot-2.sql', @AppVersion, DATEADD(HOUR, 7, SYSUTCDATETIME()), DATEADD(HOUR, 7, SYSUTCDATETIME()));
END;
