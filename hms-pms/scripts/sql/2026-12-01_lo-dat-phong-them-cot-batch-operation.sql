/*
   2026-12-01 — lo-dat-phong-them-cot-batch-operation (PMS): THÊM 4 cột cho phép NULL + 1 chỉ mục vào hai bảng NỀN TẢNG dùng chung của khung lô
   (DC-13, A-61) để chạy lô của MOD-06 Đặt phòng ĐỢT 4 (module #28, A-137 mục 6 — F-06-11 thao tác hàng loạt, F-06-12 xếp phòng tự động, F-06-13 nhập danh sách khách):
     dbo.BatchOperation.ReservationId      int            NULL   — đơn của lô (trống ở lô buồng phòng #30, lô ẩn danh khách #20)
     dbo.BatchOperation.ParamsJson         nvarchar(max)  NULL   — tham số chung của lô (giờ rời, ngày trả mới, lý do, chính sách trùng, khoá tệp tạm); KHÔNG dữ liệu cá nhân
     dbo.BatchOperationItem.FeeAmount      decimal(15,2)  NULL   — phí huỷ đã ghi của dòng (R-06-11-17)
     dbo.BatchOperationItem.CustomerId     int            NULL   — khách đã gán ở dòng nhập (R-06-13-19)
     IX_BatchOperation_HotelId_ReservationId (HotelId, ReservationId) — tab nhật ký lô của đơn (R-06-11-39)
   Mã EF đi kèm: Domain/BatchOperation.cs, Domain/BatchOperationItem.cs (thuộc tính nullable) + Persistence/Configurations/BatchOperation*Configuration.cs.
   Lô của #20 / #30 KHÔNG đổi hành vi (cột mới để trống). DDL nền: _contracts/_architecture/sql-table/BatchOperation.sql, BatchOperationItem.sql (không sửa tệp đó — CR-01).

   CSDL ĐÍCH: OPER (CSDL NGHIỆP VỤ của PMS, vd HMS.OPER). KHÔNG chạy trên CSDL của máy chủ SSO (tự từ chối nếu thấy adm.IdpSession / adm.App — dừng 52002).
   Nhóm: A (chỉ THÊM cột cho phép NULL + chỉ mục thường; KHÔNG khoá ngoại — A-60, R55). Chạy lặp an toàn: CÓ (IF COL_LENGTH / IF NOT EXISTS sys.indexes).
   MỘT giao dịch (XACT_ABORT ON, chờ khoá tối đa 30 giây). MẶC ĐỊNH @DryRun = 1: làm hết trong giao dịch rồi ROLLBACK.
   Phụ thuộc: bảng BatchOperation / BatchOperationItem đã có (module #30 Housekeeping) + 2026-11-20_adm-tables-for-app-db.sql (adm.SchemaVersion).

   MÃ LỖI (THROW): 52001 sai bảng mã · 52002 chạy nhầm CSDL / thiếu bảng · 52003 chưa xác nhận CSDL · 52702 cột đã có nhưng sai kiểu / không cho NULL ·
         52710 lược đồ sau khi thêm không đúng định nghĩa.

   Chạy:  sqlcmd -S <máy> -d <CSDL nghiệp vụ> -E -b -I -f 65001 -i scripts\sql\2026-12-01_lo-dat-phong-them-cot-batch-operation.sql   (chạy ở thư mục repo hms-pms)
          SAO LƯU CSDL trước khi chạy thật. Trước đó SỬA @ConfirmDb = đúng tên CSDL; kiểm bằng @DryRun = 1; duyệt xong đặt @DryRun = 0.
   Rollback (KHÔNG tự chạy; chỉ khi chưa có lô MOD-06 nào dùng các cột): DROP INDEX IX_BatchOperation_HotelId_ReservationId ON dbo.BatchOperation;
          ALTER TABLE dbo.BatchOperation DROP COLUMN ReservationId, ParamsJson; ALTER TABLE dbo.BatchOperationItem DROP COLUMN FeeAmount, CustomerId;
          DELETE FROM adm.SchemaVersion WHERE Script = N'2026-12-01_lo-dat-phong-them-cot-batch-operation.sql';
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET LOCK_TIMEOUT 30000;
IF UNICODE(N'ồ') <> 7891 THROW 52001, N'Sai bang ma: chay lai bang sqlcmd -f 65001 -i <file>', 1;
IF OBJECT_ID(N'dbo.BatchOperation', N'U') IS NULL OR OBJECT_ID(N'dbo.BatchOperationItem', N'U') IS NULL
   OR OBJECT_ID(N'adm.SchemaVersion', N'U') IS NULL
   OR OBJECT_ID(N'adm.IdpSession', N'U') IS NOT NULL OR OBJECT_ID(N'adm.App', N'U') IS NOT NULL
    THROW 52002, N'Chạy nhầm CSDL hoặc thiếu bảng: script chỉ chạy trên CSDL NGHIỆP VỤ của PMS (cần dbo.BatchOperation, dbo.BatchOperationItem, adm.SchemaVersion; KHÔNG được có adm.IdpSession / adm.App của máy chủ SSO). Không có gì bị đổi.', 1;

-- ⚠ BẮT BUỘC SỬA: đặt đúng tên CSDL nghiệp vụ. Để trống / sai tên → dừng, không đổi gì.
DECLARE @ConfirmDb   sysname       = N'';
DECLARE @DryRun      bit           = 1;                  -- MẶC ĐỊNH 1 = chạy thử (làm hết rồi ROLLBACK) · duyệt xong đặt 0 = chạy thật (COMMIT)
DECLARE @AppVersion  nvarchar(20)  = N'0.1.0';           -- ghi sổ adm.SchemaVersion — sửa theo bản phát hành của phần mềm

IF @ConfirmDb = N'' OR DB_NAME() <> @ConfirmDb
    THROW 52003, N'CHƯA XÁC NHẬN CSDL: sửa dòng khai báo @ConfirmDb = đúng tên CSDL nghiệp vụ (đang kết nối CSDL khác hoặc để trống). Không có gì bị đổi.', 1;

-- Định nghĩa cột cần có (TypeName / MaxLength theo sys.columns: nvarchar(max) = -1; decimal(15,2) = precision 15, scale 2).
DECLARE @Col TABLE (Seq int NOT NULL PRIMARY KEY, TableName sysname NOT NULL, ColName sysname NOT NULL, TypeSql nvarchar(50) NOT NULL,
                    TypeName sysname NOT NULL, MaxLength smallint NULL, Prec tinyint NULL, Scale tinyint NULL);
INSERT INTO @Col (Seq, TableName, ColName, TypeSql, TypeName, MaxLength, Prec, Scale) VALUES
    (1, N'BatchOperation',     N'ReservationId', N'int',           N'int',      NULL, NULL, NULL),
    (2, N'BatchOperation',     N'ParamsJson',    N'nvarchar(max)', N'nvarchar', -1,   NULL, NULL),
    (3, N'BatchOperationItem', N'FeeAmount',     N'decimal(15,2)', N'decimal',  NULL, 15,   2),
    (4, N'BatchOperationItem', N'CustomerId',    N'int',           N'int',      NULL, NULL, NULL);

BEGIN TRAN;

DECLARE @Seq int = 1, @T sysname, @C sysname, @Type nvarchar(50), @Sql nvarchar(max), @Added int = 0;
WHILE @Seq <= 4
BEGIN
    SELECT @T = TableName, @C = ColName, @Type = TypeSql FROM @Col WHERE Seq = @Seq;
    IF COL_LENGTH(N'dbo.' + @T, @C) IS NULL
    BEGIN
        SET @Sql = N'ALTER TABLE dbo.' + QUOTENAME(@T) + N' ADD ' + QUOTENAME(@C) + N' ' + @Type + N' NULL;';
        EXEC sys.sp_executesql @Sql;
        SET @Added += 1;
        PRINT N'  + thêm cột dbo.' + @T + N'.' + @C + N' ' + @Type + N' NULL';
    END
    ELSE IF NOT EXISTS (SELECT 1 FROM @Col k JOIN sys.columns c ON c.object_id = OBJECT_ID(N'dbo.' + k.TableName) AND c.name = k.ColName
                        JOIN sys.types y ON y.user_type_id = c.user_type_id
                        WHERE k.Seq = @Seq AND y.name = k.TypeName AND c.is_nullable = 1
                          AND (k.MaxLength IS NULL OR c.max_length = k.MaxLength)
                          AND (k.Prec IS NULL OR (c.precision = k.Prec AND c.scale = k.Scale)))
        THROW 52702, N'Cột đã có nhưng không đúng kiểu / độ dài / cho NULL (xem danh sách cột ở đầu tệp). Không có gì bị đổi.', 1;
    ELSE
        PRINT N'  = đã có cột dbo.' + @T + N'.' + @C + N' — giữ nguyên';
    SET @Seq += 1;
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.BatchOperation') AND name = N'IX_BatchOperation_HotelId_ReservationId')
BEGIN
    -- sp_executesql: cột vừa thêm trong CÙNG lô lệnh chưa được biên dịch thấy nếu viết thẳng
    EXEC sys.sp_executesql N'CREATE NONCLUSTERED INDEX IX_BatchOperation_HotelId_ReservationId ON dbo.BatchOperation (HotelId, ReservationId);';
    PRINT N'  + thêm chỉ mục IX_BatchOperation_HotelId_ReservationId (HotelId, ReservationId)';
END
ELSE
    PRINT N'  = đã có chỉ mục IX_BatchOperation_HotelId_ReservationId — giữ nguyên';

-- kiểm cuối
IF EXISTS (SELECT 1 FROM @Col k
           WHERE NOT EXISTS (SELECT 1 FROM sys.columns c JOIN sys.types y ON y.user_type_id = c.user_type_id
                             WHERE c.object_id = OBJECT_ID(N'dbo.' + k.TableName) AND c.name = k.ColName AND y.name = k.TypeName AND c.is_nullable = 1))
   OR NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.BatchOperation') AND name = N'IX_BatchOperation_HotelId_ReservationId')
    THROW 52710, N'Lược đồ sau khi thêm không đúng định nghĩa. ROLLBACK.', 1;

PRINT N'Thêm ' + CAST(@Added AS nvarchar(10)) + N' / 4 cột.';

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
    WHERE Script = N'2026-12-01_lo-dat-phong-them-cot-batch-operation.sql';
    IF @@ROWCOUNT = 0
        INSERT INTO adm.SchemaVersion (Script, AppVersion, AppliedAt, LastAppliedAt)
        VALUES (N'2026-12-01_lo-dat-phong-them-cot-batch-operation.sql', @AppVersion, DATEADD(HOUR, 7, SYSUTCDATETIME()), DATEADD(HOUR, 7, SYSUTCDATETIME()));
END;
