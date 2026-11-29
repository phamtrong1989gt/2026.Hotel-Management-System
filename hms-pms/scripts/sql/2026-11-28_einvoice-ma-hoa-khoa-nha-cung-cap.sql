/*
   2026-11-28 — einvoice-ma-hoa-khoa-nha-cung-cap (PMS): khoá nhà cung cấp hoá đơn điện tử chuyển từ cột chữ thường sang cột MÃ HOÁ của lõi
   (A-100 điểm 1 — dev chốt 2026-11-28, thay D90 cho hai cột này; F-09-04 R-09-04-9).
     dbo.EInvoiceProviderConfig.ApiSecret       nvarchar(1000) NULL  →  ApiSecretEnc varbinary(3072) NULL
     dbo.EInvoiceProviderConfigValue.Value      nvarchar(2000) NULL  →  ValueEnc     varbinary(6144) NULL
   DDL đích: tệp cùng tên bảng ở _contracts/_architecture/sql-table.

   CSDL ĐÍCH: OPER (CSDL NGHIỆP VỤ của PMS, vd HMS.OPER). KHÔNG chạy trên CSDL của máy chủ SSO (tự từ chối nếu thấy adm.IdpSession / adm.App — dừng 52002).
   Nhóm: C (ĐỔI lược đồ: thêm cột mới, BỎ cột cũ — ngoài luật «chỉ THÊM», được phép theo A-100). SQL không mã hoá được dữ liệu của lõi, nên cột cũ
         CHỈ được bỏ khi KHÔNG còn giá trị nào (còn giá trị ⇒ dừng 52601, không đổi gì; khi đó phải nhập lại qua màn cấu hình rồi xoá giá trị cũ).
   Phụ thuộc: schema nghiệp vụ đã cài (86 bảng) + 2026-11-20_adm-tables-for-app-db.sql (adm.SchemaVersion).
   Chạy lặp an toàn: CÓ — đã chuyển thì chỉ kiểm lại và ghi sổ thêm một lượt. MỘT giao dịch (XACT_ABORT ON, chờ khoá tối đa 30 giây).
   MẶC ĐỊNH @DryRun = 1: làm hết trong giao dịch rồi ROLLBACK.

   MÃ LỖI (THROW): 52001 sai bảng mã · 52002 chạy nhầm CSDL / thiếu bảng · 52003 chưa xác nhận CSDL · 52601 cột cũ còn giá trị ·
         52602 cột mới đã có nhưng sai kiểu · 52610 lược đồ sau chuyển không đúng định nghĩa.

   Chạy:  sqlcmd -S <máy> -d <CSDL nghiệp vụ> -E -b -I -f 65001 -i scripts\sql\2026-11-28_einvoice-ma-hoa-khoa-nha-cung-cap.sql   (chạy ở thư mục repo hms-pms)
          SAO LƯU CSDL trước khi chạy thật. Trước đó SỬA @ConfirmDb = đúng tên CSDL; kiểm bằng @DryRun = 1; duyệt xong đặt @DryRun = 0.
   Rollback (KHÔNG tự chạy): khôi phục từ bản sao lưu; hoặc khi hai bảng chưa có giá trị khoá nào: ADD lại hai cột cũ (NULL) và DROP hai cột *Enc.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET LOCK_TIMEOUT 30000;
IF UNICODE(N'ồ') <> 7891 THROW 52001, N'Sai bang ma: chay lai bang sqlcmd -f 65001 -i <file>', 1;
IF OBJECT_ID(N'dbo.EInvoiceProviderConfig', N'U') IS NULL OR OBJECT_ID(N'dbo.EInvoiceProviderConfigValue', N'U') IS NULL
   OR OBJECT_ID(N'adm.SchemaVersion', N'U') IS NULL
   OR OBJECT_ID(N'adm.IdpSession', N'U') IS NOT NULL OR OBJECT_ID(N'adm.App', N'U') IS NOT NULL
    THROW 52002, N'Chạy nhầm CSDL hoặc thiếu bảng: script chỉ chạy trên CSDL NGHIỆP VỤ của PMS (cần EInvoiceProviderConfig, EInvoiceProviderConfigValue, adm.SchemaVersion; KHÔNG được có adm.IdpSession / adm.App của máy chủ SSO). Không có gì bị đổi.', 1;

-- ⚠ BẮT BUỘC SỬA: đặt đúng tên CSDL nghiệp vụ. Để trống / sai tên → dừng, không đổi gì.
DECLARE @ConfirmDb   sysname       = N'';
DECLARE @DryRun      bit           = 1;                  -- MẶC ĐỊNH 1 = chạy thử (làm hết rồi ROLLBACK) · duyệt xong đặt 0 = chạy thật (COMMIT)
DECLARE @AppVersion  nvarchar(20)  = N'0.1.0';           -- ghi sổ adm.SchemaVersion — sửa theo bản phát hành của phần mềm

IF @ConfirmDb = N'' OR DB_NAME() <> @ConfirmDb
    THROW 52003, N'CHƯA XÁC NHẬN CSDL: sửa dòng khai báo @ConfirmDb = đúng tên CSDL nghiệp vụ (đang kết nối CSDL khác hoặc để trống). Không có gì bị đổi.', 1;

DECLARE @Col TABLE (Seq int NOT NULL PRIMARY KEY, TableName sysname NOT NULL, OldName sysname NOT NULL, NewName sysname NOT NULL, NewBytes int NOT NULL);
INSERT INTO @Col (Seq, TableName, OldName, NewName, NewBytes) VALUES
    (1, N'EInvoiceProviderConfig',      N'ApiSecret', N'ApiSecretEnc', 3072),
    (2, N'EInvoiceProviderConfigValue', N'Value',     N'ValueEnc',     6144);

BEGIN TRAN;

DECLARE @Seq int = 1, @T sysname, @Old sysname, @New sysname, @Bytes int, @Sql nvarchar(max), @Count int;
WHILE @Seq <= 2
BEGIN
    SELECT @T = TableName, @Old = OldName, @New = NewName, @Bytes = NewBytes FROM @Col WHERE Seq = @Seq;

    -- khoá bảng tới hết giao dịch để không ai ghi thêm giá trị giữa lúc kiểm và lúc bỏ cột
    SET @Sql = N'SELECT @n = COUNT(*) FROM dbo.' + QUOTENAME(@T) + N' WITH (TABLOCKX, HOLDLOCK);';
    EXEC sys.sp_executesql @Sql, N'@n int OUTPUT', @n = @Count OUTPUT;
    PRINT @T + N': ' + CAST(@Count AS nvarchar(10)) + N' dòng.';

    IF COL_LENGTH(N'dbo.' + @T, @Old) IS NOT NULL
    BEGIN
        SET @Sql = N'SELECT @n = COUNT(*) FROM dbo.' + QUOTENAME(@T) + N' WHERE ' + QUOTENAME(@Old) + N' IS NOT NULL;';
        EXEC sys.sp_executesql @Sql, N'@n int OUTPUT', @n = @Count OUTPUT;
        IF @Count > 0
            THROW 52601, N'Cột khoá cũ còn giá trị: KHÔNG bỏ cột (script không mã hoá được). Nhập lại khoá qua màn cấu hình và xoá giá trị cũ rồi chạy lại. Không có gì bị đổi.', 1;
    END;

    IF COL_LENGTH(N'dbo.' + @T, @New) IS NULL
    BEGIN
        SET @Sql = N'ALTER TABLE dbo.' + QUOTENAME(@T) + N' ADD ' + QUOTENAME(@New) + N' varbinary(' + CAST(@Bytes AS nvarchar(10)) + N') NULL;';
        EXEC sys.sp_executesql @Sql;
        PRINT N'  + thêm cột ' + @New;
    END
    ELSE IF NOT EXISTS (SELECT 1 FROM sys.columns c JOIN sys.types y ON y.user_type_id = c.user_type_id
                        WHERE c.object_id = OBJECT_ID(N'dbo.' + @T) AND c.name = @New AND y.name = N'varbinary' AND c.max_length = @Bytes AND c.is_nullable = 1)
        THROW 52602, N'Cột mã hoá đã có nhưng không đúng kiểu / độ dài / cho NULL. Không có gì bị đổi.', 1;

    IF COL_LENGTH(N'dbo.' + @T, @Old) IS NOT NULL
    BEGIN
        SET @Sql = N'ALTER TABLE dbo.' + QUOTENAME(@T) + N' DROP COLUMN ' + QUOTENAME(@Old) + N';';
        EXEC sys.sp_executesql @Sql;
        PRINT N'  - bỏ cột ' + @Old + N' (không còn giá trị)';
    END;

    SET @Seq += 1;
END;

-- kiểm cuối
IF EXISTS (SELECT 1 FROM @Col k
           WHERE COL_LENGTH(N'dbo.' + k.TableName, k.OldName) IS NOT NULL
              OR NOT EXISTS (SELECT 1 FROM sys.columns c JOIN sys.types y ON y.user_type_id = c.user_type_id
                             WHERE c.object_id = OBJECT_ID(N'dbo.' + k.TableName) AND c.name = k.NewName AND y.name = N'varbinary'
                               AND c.max_length = k.NewBytes AND c.is_nullable = 1))
    THROW 52610, N'Lược đồ sau chuyển không đúng định nghĩa. ROLLBACK.', 1;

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
    WHERE Script = N'2026-11-28_einvoice-ma-hoa-khoa-nha-cung-cap.sql';
    IF @@ROWCOUNT = 0
        INSERT INTO adm.SchemaVersion (Script, AppVersion, AppliedAt, LastAppliedAt)
        VALUES (N'2026-11-28_einvoice-ma-hoa-khoa-nha-cung-cap.sql', @AppVersion, DATEADD(HOUR, 7, SYSUTCDATETIME()), DATEADD(HOUR, 7, SYSUTCDATETIME()));
END;
