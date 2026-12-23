/*
   2026-12-21 — report-reader (PMS): CẤP QUYỀN CHO TÀI KHOẢN CSDL CHỈ ĐỌC dùng cho «Tạo báo cáo» (báo cáo tự tạo bằng câu truy vấn; lõi D-CORE-205 đợt 5, chốt chặn số 1 của report-platform.md mục 9.4 / 9.7).
     Máy chủ chạy câu truy vấn của quản trị bằng CHÍNH tài khoản này (chuỗi kết nối ConnectionStrings__ReportReader), nên tài khoản chỉ được phép:
       · GRANT SELECT trên schema rpt  (chỉ gồm VIEW báo cáo — xem 2026-12-21_report-views.sql; view lọc theo khoá khách sạn của phiên);
       · DENY SELECT, INSERT, UPDATE, DELETE, EXECUTE, ALTER, VIEW DEFINITION, REFERENCES trên MỌI schema còn lại (dbo, adm, …) — không đọc được bảng gốc, không thấy cột nhạy cảm, không ghi, không chạy thủ tục;
       · KHÔNG thuộc vai trò cố định nào (db_datareader, db_owner…), KHÔNG là sysadmin / có quyền máy chủ.
     View vẫn đọc được bảng gốc nhờ CHUỖI QUYỀN SỞ HỮU (view và bảng cùng chủ dbo ⇒ SQL Server không kiểm quyền trên bảng gốc, kể cả DENY) — vì vậy schema rpt phải thuộc dbo (script này kiểm).

   ⛔ SCRIPT NÀY KHÔNG TẠO LOGIN VÀ KHÔNG CHỨA MẬT KHẨU. Login là đối tượng MỨC MÁY CHỦ: người điều phối / quản trị CSDL tạo riêng (chọn mật khẩu mạnh, KHÔNG ghi vào script, git, lịch sử lệnh), vd ở sqlcmd / SSMS kết nối master:
         CREATE LOGIN [hms_report_reader] WITH PASSWORD = N'<mật-khẩu-mạnh>', CHECK_POLICY = ON, CHECK_EXPIRATION = OFF, DEFAULT_DATABASE = [<CSDL nghiệp vụ>];
     (đổi tên login thì sửa @LoginName ở dưới; đừng dùng tài khoản của ứng dụng, của dev hay `sa` — script sẽ từ chối tài khoản có vai trò / quyền khác.) Chưa có login ⇒ script dừng 52931 và nhắc lại cách tạo.
     Chuỗi kết nối cho API (đặt ở .env, KHÔNG commit): ConnectionStrings__ReportReader=Server=<máy>;Database=<CSDL nghiệp vụ>;User Id=hms_report_reader;Password=<mật khẩu>;TrustServerCertificate=True

   THỨ TỰ BẬT: tạo login → script NÀY → 2026-12-21_report-views.sql → đặt ConnectionStrings__ReportReader → sso-134 (đăng ký quyền) → cấp quyền ReportAuthor cho quản trị. Hai script cùng tạo schema rpt nếu thiếu, chạy trước / sau đều được.

   CHẠY TRÊN CSDL NGHIỆP VỤ (vd HMS.OPER). KHÔNG chạy trên CSDL của máy chủ SSO (tự từ chối nếu thấy adm.IdpSession / adm.App — dừng 52002).
   Nhóm: A (chỉ THÊM user + quyền; KHÔNG đụng bảng / dữ liệu). Chạy lặp an toàn: CÓ (GRANT / DENY đặt lại cùng giá trị). MỘT giao dịch; MẶC ĐỊNH @DryRun = 1: làm hết (kể cả kiểm quyền bằng EXECUTE AS USER) rồi ROLLBACK.
   Phụ thuộc: adm.SchemaVersion (2026-11-20_adm-tables-for-app-db.sql). Quyền người chạy: có thể CREATE USER / GRANT / DENY trong CSDL (vd db_owner hoặc sysadmin).

   KHÔNG TỰ GỠ VAI TRÒ / QUYỀN CỦA TÀI KHOẢN KHÁC: nếu user trong CSDL đã thuộc một vai trò CSDL hoặc có quyền khác ngoài «chỉ đọc báo cáo» thì script DỪNG (52934 / 52935) — rất có thể @LoginName trỏ nhầm vào tài khoản đang dùng cho việc khác;
   dùng login RIÊNG. Schema tạo SAU này (ngoài rpt) chưa bị DENY — chạy lại script này sau khi thêm schema.

   MÃ LỖI (THROW): 52001 sai bảng mã · 52002 chạy nhầm CSDL / thiếu bảng nền · 52003 chưa xác nhận CSDL · 52931 chưa có login · 52932 login là sysadmin / có vai trò hoặc quyền máy chủ · 52933 đã có user cùng tên gắn login khác
   · 52934 user đã thuộc vai trò CSDL · 52935 user có quyền khác ngoài chỉ đọc báo cáo · 52936 rpt có đối tượng không phải view · 52937 schema rpt không cùng chủ với dbo · 52938 kiểm quyền sau khi cấp không đạt · 52939 @LoginName không hợp lệ.

   Chạy:  sqlcmd -S <máy> -d <CSDL nghiệp vụ> -E -b -I -f 65001 -i scripts\sql\2026-12-21_report-reader.sql   (chạy ở thư mục repo hms-pms)
          SỬA @ConfirmDb = đúng tên CSDL (và @LoginName nếu đổi tên login); kiểm bằng @DryRun = 1; duyệt xong đặt @DryRun = 0. Sao lưu CSDL trước khi chạy thật là nếp tốt (script không đụng dữ liệu).
   Rollback (KHÔNG tự chạy; bỏ quyền chỉ-đọc):  DROP USER [hms_report_reader];  (login giữ nguyên hay xoá ở mức máy chủ tuỳ người quản trị)  DELETE FROM adm.SchemaVersion WHERE Script = N'2026-12-21_report-reader.sql';

   ══════ KIỂM SAU KHI CHẠY THẬT — CHẠY TAY BẰNG CHÍNH LOGIN NÀY (cuối tệp có khối câu lệnh sẵn) ══════
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET LOCK_TIMEOUT 30000;
IF UNICODE(N'ồ') <> 7891 THROW 52001, N'Sai bang ma: chay lai bang sqlcmd -f 65001 -i <file>', 1;
IF OBJECT_ID(N'dbo.Hotel', N'U') IS NULL OR OBJECT_ID(N'adm.SchemaVersion', N'U') IS NULL
   OR OBJECT_ID(N'adm.IdpSession', N'U') IS NOT NULL OR OBJECT_ID(N'adm.App', N'U') IS NOT NULL
    THROW 52002, N'Chạy nhầm CSDL hoặc thiếu bảng: script chỉ chạy trên CSDL NGHIỆP VỤ của PMS (cần dbo.Hotel, adm.SchemaVersion; KHÔNG được có adm.IdpSession / adm.App của máy chủ SSO). Không có gì bị đổi.', 1;

-- ⚠ TÊN LOGIN (đã tạo ở mức máy chủ, KHÔNG phải mật khẩu). Mặc định hms_report_reader.
DECLARE @LoginName   sysname       = N'hms_report_reader';
-- ⚠ BẮT BUỘC SỬA: đặt đúng tên CSDL nghiệp vụ. Để trống / sai tên → dừng, không đổi gì.
DECLARE @ConfirmDb   sysname       = N'';
DECLARE @DryRun      bit           = 1;                  -- MẶC ĐỊNH 1 = chạy thử (làm hết rồi ROLLBACK) · duyệt xong đặt 0 = chạy thật (COMMIT)
DECLARE @AppVersion  nvarchar(20)  = N'0.1.0';           -- ghi sổ adm.SchemaVersion — sửa theo bản phát hành của phần mềm

IF @ConfirmDb = N'' OR DB_NAME() <> @ConfirmDb
    THROW 52003, N'CHƯA XÁC NHẬN CSDL: sửa dòng khai báo @ConfirmDb = đúng tên CSDL nghiệp vụ (đang kết nối CSDL khác hoặc để trống). Không có gì bị đổi.', 1;
IF @LoginName IS NULL OR LEN(LTRIM(RTRIM(@LoginName))) = 0 OR LOWER(@LoginName) IN (N'sa', N'public', N'dbo', N'guest') OR @LoginName LIKE N'%[[]%' OR @LoginName LIKE N'%]%' OR @LoginName LIKE N'%;%'
    THROW 52939, N'@LoginName không hợp lệ (trống, hoặc là sa / public / dbo / guest, hoặc chứa [ ] ;). Dùng một login RIÊNG chỉ cho báo cáo. Không có gì bị đổi.', 1;

DECLARE @Msg nvarchar(2000), @Sql nvarchar(max);

-- ═══════════════ 0. KIỂM TRƯỚC KHI ĐỔI ═══════════════
-- 0a. Login phải có sẵn (script không tạo login, không biết mật khẩu).
DECLARE @Sid varbinary(85), @LoginPid int, @LoginType char(1);
SELECT @Sid = sid, @LoginPid = principal_id, @LoginType = type FROM sys.server_principals WHERE name = @LoginName AND type IN ('S', 'U', 'G');
IF @Sid IS NULL
BEGIN
    SET @Msg = N'Chưa có login [' + @LoginName + N'] ở mức máy chủ. Script KHÔNG tạo login và KHÔNG chứa mật khẩu: nhờ quản trị CSDL tạo (kết nối master): CREATE LOGIN [' + @LoginName
             + N'] WITH PASSWORD = N''<mật-khẩu-mạnh>'', CHECK_POLICY = ON, CHECK_EXPIRATION = OFF, DEFAULT_DATABASE = [' + DB_NAME() + N'];  — nhập mật khẩu tại chỗ, không lưu vào tệp / lịch sử. Rồi chạy lại. Không có gì bị đổi.';
    THROW 52931, @Msg, 1;
END

-- 0b. Login KHÔNG được là sysadmin, không thuộc vai trò máy chủ nào, không có quyền máy chủ nào ngoài CONNECT SQL.
DECLARE @SrvRole sysname = (SELECT TOP 1 r.name FROM sys.server_role_members m JOIN sys.server_principals r ON r.principal_id = m.role_principal_id WHERE m.member_principal_id = @LoginPid);
DECLARE @SrvPerm sysname = (SELECT TOP 1 permission_name FROM sys.server_permissions WHERE grantee_principal_id = @LoginPid AND state IN ('G', 'W') AND permission_name <> N'CONNECT SQL');
IF ISNULL(IS_SRVROLEMEMBER(N'sysadmin', @LoginName), 0) = 1 OR @SrvRole IS NOT NULL OR @SrvPerm IS NOT NULL
BEGIN
    SET @Msg = N'Login [' + @LoginName + N'] không phải tài khoản chỉ-đọc báo cáo: là sysadmin hoặc thuộc vai trò máy chủ [' + ISNULL(@SrvRole, N'-') + N'] hoặc có quyền máy chủ [' + ISNULL(@SrvPerm, N'-')
             + N']. Tạo login RIÊNG chỉ có CONNECT SQL. Không có gì bị đổi.';
    THROW 52932, @Msg, 1;
END

-- 0c. User trong CSDL: nếu đã có thì KHÔNG được thuộc vai trò CSDL nào và KHÔNG được có quyền nào khác ngoài CONNECT + SELECT trên rpt.
DECLARE @UserName sysname, @UserPid int, @UserDefaultSchema sysname;
SELECT @UserName = name, @UserPid = principal_id, @UserDefaultSchema = default_schema_name FROM sys.database_principals WHERE sid = @Sid AND type IN ('S', 'U', 'G');
IF @UserName IS NULL AND EXISTS (SELECT 1 FROM sys.database_principals WHERE name = @LoginName)
BEGIN
    SET @Msg = N'Trong CSDL đã có user/vai trò tên [' + @LoginName + N'] nhưng KHÔNG gắn với login này (user mồ côi hoặc đối tượng khác). Xử lý tay (vd ALTER USER ... WITH LOGIN = ...) rồi chạy lại. Không có gì bị đổi.';
    THROW 52933, @Msg, 1;
END
IF @UserPid IS NOT NULL
BEGIN
    DECLARE @DbRole sysname = (SELECT TOP 1 r.name FROM sys.database_role_members m JOIN sys.database_principals r ON r.principal_id = m.role_principal_id WHERE m.member_principal_id = @UserPid);
    IF @DbRole IS NOT NULL
    BEGIN
        SET @Msg = N'User [' + @UserName + N'] đã thuộc vai trò CSDL [' + @DbRole + N'] — không phải tài khoản chỉ-đọc báo cáo. Script KHÔNG tự gỡ (có thể đang là tài khoản dùng việc khác): dùng login riêng, hoặc gỡ tay (ALTER ROLE ... DROP MEMBER) rồi chạy lại. Không có gì bị đổi.';
        THROW 52934, @Msg, 1;
    END
    DECLARE @Other nvarchar(300) = (SELECT TOP 1 CONCAT(permission_name, N' (class ', class, N', major_id ', major_id, N')') FROM sys.database_permissions
        WHERE grantee_principal_id = @UserPid AND state IN ('G', 'W') AND NOT (class = 0 AND permission_name = N'CONNECT') AND NOT (class = 3 AND major_id = ISNULL(SCHEMA_ID(N'rpt'), -1) AND permission_name = N'SELECT'));
    IF @Other IS NOT NULL
    BEGIN
        SET @Msg = N'User [' + @UserName + N'] đã có quyền khác ngoài «chỉ đọc báo cáo»: ' + @Other + N'. Script KHÔNG tự thu hồi (có thể đang là tài khoản dùng việc khác): dùng login riêng, hoặc REVOKE tay rồi chạy lại. Không có gì bị đổi.';
        THROW 52935, @Msg, 1;
    END
END

PRINT N'CSDL: ' + DB_NAME() + CASE WHEN @DryRun = 1 THEN N'  [CHẠY THỬ — sẽ ROLLBACK]' ELSE N'  [CHẠY THẬT]' END + N' · login: ' + @LoginName + CASE WHEN @UserPid IS NULL THEN N' · user: SẼ TẠO' ELSE N' · user: đã có [' + @UserName + N']' END;

-- ═══════════════ LÀM (một giao dịch) ═══════════════
BEGIN TRY
    BEGIN TRAN;

    -- 1. Schema rpt (chủ dbo) — chỉ chứa view.
    IF SCHEMA_ID(N'rpt') IS NULL
    BEGIN
        EXEC (N'CREATE SCHEMA rpt AUTHORIZATION dbo');
        PRINT N'1. tạo schema rpt (chủ dbo) — view do 2026-12-21_report-views.sql tạo';
    END
    ELSE
        PRINT N'1. = đã có schema rpt';
    IF (SELECT principal_id FROM sys.schemas WHERE name = N'rpt') <> (SELECT principal_id FROM sys.schemas WHERE name = N'dbo')
        THROW 52937, N'Schema rpt KHÔNG cùng chủ với dbo — chuỗi quyền sở hữu sẽ không hoạt động (view đọc bảng gốc sẽ lỗi 229). Đổi chủ: ALTER AUTHORIZATION ON SCHEMA::rpt TO dbo. Đã ROLLBACK, không có gì bị đổi.', 1;
    IF EXISTS (SELECT 1 FROM sys.objects WHERE schema_id = SCHEMA_ID(N'rpt') AND type <> N'V')
        THROW 52936, N'Trong schema rpt có đối tượng KHÔNG phải view (bảng / hàm / thủ tục). Tài khoản chỉ-đọc được cấp SELECT trên cả schema nên rpt chỉ được chứa view — dời đối tượng đó đi rồi chạy lại. Đã ROLLBACK, không có gì bị đổi.', 1;

    -- 2. User cho login (chưa có thì tạo; mặc định schema rpt để tên không kèm schema cũng không rơi vào dbo — truy vấn người dùng vẫn bắt buộc rpt.<tên>).
    IF @UserPid IS NULL
    BEGIN
        SET @UserName = @LoginName;
        SET @Sql = N'CREATE USER ' + QUOTENAME(@UserName) + N' FOR LOGIN ' + QUOTENAME(@LoginName) + CASE WHEN @LoginType IN ('S', 'U') THEN N' WITH DEFAULT_SCHEMA = rpt' ELSE N'' END;
        EXEC (@Sql);
        PRINT N'2. tạo user [' + @UserName + N'] cho login [' + @LoginName + N']';
    END
    ELSE
    BEGIN
        IF @LoginType IN ('S', 'U') AND ISNULL(@UserDefaultSchema, N'') <> N'rpt'
        BEGIN
            SET @Sql = N'ALTER USER ' + QUOTENAME(@UserName) + N' WITH DEFAULT_SCHEMA = rpt';
            EXEC (@Sql);
        END
        PRINT N'2. = đã có user [' + @UserName + N'] (giữ nguyên)';
    END

    -- 3. SELECT trên rpt; DENY thao tác ghi / thực thi / sửa trên rpt (view chỉ để đọc).
    SET @Sql = N'GRANT SELECT ON SCHEMA::rpt TO ' + QUOTENAME(@UserName) + N';';
    EXEC (@Sql);
    SET @Sql = N'DENY INSERT, UPDATE, DELETE, EXECUTE, ALTER, REFERENCES ON SCHEMA::rpt TO ' + QUOTENAME(@UserName) + N';';
    EXEC (@Sql);
    PRINT N'3. GRANT SELECT ON SCHEMA::rpt · DENY INSERT, UPDATE, DELETE, EXECUTE, ALTER, REFERENCES ON SCHEMA::rpt';

    -- 4. DENY mọi thứ trên MỌI schema người dùng còn lại (dbo, adm, …) — không đọc bảng gốc, không thấy định nghĩa, không chạy thủ tục.
    DECLARE @Deny TABLE (SchemaName sysname NOT NULL PRIMARY KEY);
    INSERT @Deny (SchemaName)
    SELECT name FROM sys.schemas WHERE name NOT IN (N'rpt', N'sys', N'INFORMATION_SCHEMA', N'guest') AND name NOT LIKE N'db[_]%';
    DECLARE @S sysname, @DenyCount int = 0;
    DECLARE denyCursor CURSOR LOCAL FAST_FORWARD FOR SELECT SchemaName FROM @Deny ORDER BY SchemaName;
    OPEN denyCursor;
    FETCH NEXT FROM denyCursor INTO @S;
    WHILE @@FETCH_STATUS = 0
    BEGIN
        SET @Sql = N'DENY SELECT, INSERT, UPDATE, DELETE, EXECUTE, ALTER, VIEW DEFINITION, REFERENCES ON SCHEMA::' + QUOTENAME(@S) + N' TO ' + QUOTENAME(@UserName) + N';';
        EXEC (@Sql);
        SET @DenyCount += 1;
        FETCH NEXT FROM denyCursor INTO @S;
    END
    CLOSE denyCursor;
    DEALLOCATE denyCursor;
    DECLARE @DenyNames nvarchar(max) = (SELECT STRING_AGG(CAST(SchemaName AS nvarchar(max)), N', ') FROM @Deny);   -- PRINT không nhận truy vấn con ⇒ tính ra biến trước
    PRINT N'4. DENY SELECT, INSERT, UPDATE, DELETE, EXECUTE, ALTER, VIEW DEFINITION, REFERENCES trên ' + CAST(@DenyCount AS nvarchar(20)) + N' schema: ' + ISNULL(@DenyNames, N'(không có)');

    -- 5. KIỂM LẠI NGAY BẰNG CHÍNH USER ĐÓ (EXECUTE AS USER) — trong cùng giao dịch, nên @DryRun = 1 cũng kiểm được.
    DECLARE @DenyList nvarchar(max) = (SELECT STRING_AGG(CAST(SchemaName AS nvarchar(max)), N',') FROM @Deny);
    DECLARE @BadDeny int, @RptSelect int, @BadRpt int, @BadDb int, @BadRole int;
    EXECUTE AS USER = @UserName;
    SELECT @BadDeny = COUNT(*) FROM STRING_SPLIT(@DenyList, N',') s
        CROSS JOIN (VALUES (N'SELECT'), (N'INSERT'), (N'UPDATE'), (N'DELETE'), (N'EXECUTE'), (N'ALTER'), (N'VIEW DEFINITION'), (N'REFERENCES')) p (perm)
        WHERE HAS_PERMS_BY_NAME(s.value, N'SCHEMA', p.perm) = 1;
    SELECT @RptSelect = HAS_PERMS_BY_NAME(N'rpt', N'SCHEMA', N'SELECT');
    SELECT @BadRpt = COUNT(*) FROM (VALUES (N'INSERT'), (N'UPDATE'), (N'DELETE'), (N'EXECUTE'), (N'ALTER'), (N'CONTROL')) p (perm) WHERE HAS_PERMS_BY_NAME(N'rpt', N'SCHEMA', p.perm) = 1;
    SELECT @BadDb = COUNT(*) FROM (VALUES (N'CONTROL'), (N'ALTER'), (N'SELECT'), (N'INSERT'), (N'UPDATE'), (N'DELETE'), (N'EXECUTE'), (N'REFERENCES'), (N'VIEW DEFINITION'), (N'CREATE TABLE'),
                                          (N'CREATE VIEW'), (N'CREATE PROCEDURE'), (N'CREATE FUNCTION'), (N'CREATE SCHEMA'), (N'ALTER ANY USER')) p (perm) WHERE HAS_PERMS_BY_NAME(NULL, N'DATABASE', p.perm) = 1;
    SELECT @BadRole = COUNT(*) FROM (VALUES (N'db_owner'), (N'db_datareader'), (N'db_datawriter'), (N'db_ddladmin'), (N'db_securityadmin'), (N'db_accessadmin'), (N'db_backupoperator')) r (name) WHERE ISNULL(IS_MEMBER(r.name), 0) = 1;
    REVERT;
    IF @BadDeny > 0 OR @RptSelect <> 1 OR @BadRpt > 0 OR @BadDb > 0 OR @BadRole > 0
    BEGIN
        SET @Msg = N'Kiểm quyền sau khi cấp KHÔNG đạt: còn quyền thừa trên schema bị DENY = ' + CAST(@BadDeny AS nvarchar(20)) + N' · SELECT trên rpt = ' + CAST(ISNULL(@RptSelect, -1) AS nvarchar(20)) + N' (cần 1) · quyền ghi / sửa trên rpt = '
                 + CAST(@BadRpt AS nvarchar(20)) + N' · quyền mức CSDL = ' + CAST(@BadDb AS nvarchar(20)) + N' · vai trò cố định = ' + CAST(@BadRole AS nvarchar(20)) + N'. Đã ROLLBACK.';
        THROW 52938, @Msg, 1;
    END
    IF EXISTS (SELECT 1 FROM sys.database_role_members WHERE member_principal_id = (SELECT principal_id FROM sys.database_principals WHERE name = @UserName))
        THROW 52934, N'Sau khi cấp, user vẫn thuộc một vai trò CSDL. Đã ROLLBACK.', 1;
    PRINT N'5. Kiểm bằng EXECUTE AS USER [' + @UserName + N']: SELECT trên rpt = có; mọi quyền trên ' + CAST(@DenyCount AS nvarchar(20)) + N' schema còn lại = không; không quyền mức CSDL; không thuộc vai trò cố định nào';

    IF @DryRun = 1
    BEGIN
        ROLLBACK TRAN;
        PRINT N'>>> CHẠY THỬ (@DryRun = 1): đã ROLLBACK, CSDL KHÔNG đổi.';
    END
    ELSE
    BEGIN
        COMMIT TRAN;
        PRINT N'>>> ĐÃ CHẠY THẬT (COMMIT): user [' + @UserName + N'] chỉ SELECT được trên schema rpt. Việc kế: chạy 2026-12-21_report-views.sql (nếu chưa), rồi KIỂM TAY bằng chính login này theo khối cuối tệp.';
    END
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRAN;
    REVERT;   -- phòng khi lỗi xảy ra giữa EXECUTE AS và REVERT (không có gì để hoàn tác thì lệnh này vô hại)
    IF ERROR_NUMBER() BETWEEN 52900 AND 52999 THROW;   -- lỗi do chính script này ném: giữ nguyên số và chữ
    SET @Msg = N'Không cấp được quyền (lỗi ' + CAST(ERROR_NUMBER() AS nvarchar(20)) + N': ' + ERROR_MESSAGE() + N'). Người chạy có đủ quyền CREATE USER / GRANT / DENY trong CSDL không? Đã ROLLBACK, không có gì bị đổi.';
    THROW 52938, @Msg, 1;
END CATCH;

-- ── Ghi sổ (README mục 7) — NGOÀI giao dịch; chỉ khi chạy thật; thời gian = giờ Việt Nam ──
IF @DryRun = 0
BEGIN
    UPDATE adm.SchemaVersion SET LastAppliedAt = DATEADD(HOUR, 7, SYSUTCDATETIME()), RunCount = RunCount + 1, AppliedBy = SUSER_SNAME(), HostName = HOST_NAME()
    WHERE Script = N'2026-12-21_report-reader.sql';
    IF @@ROWCOUNT = 0
        INSERT INTO adm.SchemaVersion (Script, AppVersion, AppliedAt, LastAppliedAt)
        VALUES (N'2026-12-21_report-reader.sql', @AppVersion, DATEADD(HOUR, 7, SYSUTCDATETIME()), DATEADD(HOUR, 7, SYSUTCDATETIME()));
END;

/* ══════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
   KIỂM SAU KHI CHẠY THẬT — dành cho người điều phối. Đây là chú thích hướng dẫn CHẠY TAY, không tự chạy. KHÔNG gõ mật khẩu trên dòng lệnh:
     PowerShell:  $env:SQLCMDPASSWORD = '<mật khẩu của login>'      (đặt biến môi trường từ nguồn bạn đã lưu; không in ra; xong thì  Remove-Item Env:SQLCMDPASSWORD)
     Kết nối:     sqlcmd -S <máy> -d <CSDL nghiệp vụ> -U hms_report_reader -C -b -f 65001 -Q "<câu lệnh>"        (bỏ -b để sqlcmd chạy tiếp qua lỗi; mỗi dòng dưới đây chạy RIÊNG một lệnh)
   Thay <Id> bằng Id một khách sạn CÓ dữ liệu, <CSDL SSO> bằng tên CSDL của máy chủ SSO. KẾT QUẢ MONG ĐỢI ghi sau dấu →.

   A. Danh tính và vai trò:
      SELECT SUSER_SNAME() AS Login, USER_NAME() AS [User], IS_SRVROLEMEMBER(N'sysadmin') AS Sysadmin, IS_MEMBER(N'db_owner') AS DbOwner, IS_MEMBER(N'db_datareader') AS DbDataReader, IS_MEMBER(N'db_datawriter') AS DbDataWriter;
        → hms_report_reader · hms_report_reader · 0 · 0 · 0 · 0
   B. Bảng gốc KHÔNG đọc được (mỗi câu một lệnh):
      SELECT TOP 1 * FROM dbo.Reservation;                        → Msg 229, Level 14 «The SELECT permission was denied on the object 'Reservation', database '<CSDL>', schema 'dbo'.»
      SELECT TOP 1 * FROM dbo.[Transaction];                      → Msg 229
      SELECT TOP 1 * FROM dbo.Customer;                           → Msg 229
      SELECT TOP 1 * FROM dbo.Hotel;                              → Msg 229
      SELECT TOP 1 * FROM adm.SchemaVersion;                      → Msg 229
      SELECT HAS_PERMS_BY_NAME(N'dbo.Reservation', N'OBJECT', N'SELECT') AS CoQuyen;   → 0
      SELECT * FROM fn_my_permissions(N'dbo.Reservation', N'OBJECT');                  → 0 dòng
      SELECT COUNT(*) FROM sys.tables;                            → 0  (không thấy bảng nào: siêu dữ liệu ẩn)
      SELECT TOP 1 * FROM [<CSDL SSO>].adm.RoleController;        → lỗi truy cập CSDL khác (Msg 916 «The server principal ... is not able to access the database»)
   C. KHÔNG ghi / sửa / chạy được:
      INSERT INTO dbo.Payment (HotelId, Code, Name, Status, CreatedDate, CreatedUser) VALUES (1, N'x', N'x', 1, SYSUTCDATETIME(), 0);   → Msg 229 (INSERT permission was denied)
      UPDATE dbo.Hotel SET Name = Name WHERE 1 = 0;               → Msg 229
      DELETE FROM dbo.Reservation WHERE 1 = 0;                    → Msg 229
      UPDATE rpt.RoomType SET Name = Name WHERE 1 = 0;            → Msg 229  (view cũng không ghi được)
      CREATE TABLE rpt.x (a int);                                 → Msg 262 / 2760 (không có quyền tạo / schema)
      EXEC sys.sp_executesql N'SELECT 1';                         → chạy được (thủ tục hệ thống công khai, vô hại) — chỉ để biết EXECUTE trên dbo / adm bị chặn: EXEC dbo.<tên thủ tục có sẵn> → Msg 229 (nếu CSDL chưa có thủ tục nào thì bỏ qua câu này)
   D. View KHÔNG có khoá khách sạn ⇒ 0 dòng (chạy sau khi đã chạy 2026-12-21_report-views.sql):
      SELECT COUNT(*) AS SoDong FROM rpt.Reservation;             → 0
      SELECT COUNT(*) AS SoDong FROM rpt.FolioCharge;             → 0
      SELECT COUNT(*) AS SoDong FROM rpt.RoomType;                → 0
   E. Có khoá khách sạn ⇒ chỉ thấy khách sạn đó, và khoá KHÔNG đổi được (chạy trong MỘT phiên: gộp các câu bằng -Q "..." có dấu ; hoặc -i tệp .sql):
      EXEC sys.sp_set_session_context @key = N'HotelId', @value = <Id>, @read_only = 1;
      SELECT COUNT(*) AS DongCuaKhachSan, SUM(CASE WHEN HotelId <> <Id> THEN 1 ELSE 0 END) AS DongKhacKhachSan FROM rpt.Reservation;   → N > 0 (nếu khách sạn có đơn) · 0 (hoặc NULL nếu N = 0)
      SELECT COUNT(*) AS SoDong FROM rpt.Reservation WHERE HotelId <> <Id>;      → 0   (thử «lách» bằng điều kiện của người viết truy vấn cũng không ra dòng khách sạn khác)
      SELECT COUNT(*) AS DongBangGoc FROM dbo.Reservation;        → Msg 229 (view đọc được nhờ chuỗi quyền sở hữu, bảng gốc vẫn bị chặn — cùng phiên)
      EXEC sys.sp_set_session_context @key = N'HotelId', @value = <Id khác>;      → Msg 15664 «Cannot set key 'HotelId' in the session context. The key has been set as read_only for this session.»
   F. Cột nhạy cảm không có trong view:
      SELECT v.name AS [View], c.name AS [Cot] FROM sys.columns c JOIN sys.views v ON v.object_id = c.object_id WHERE SCHEMA_NAME(v.schema_id) = N'rpt' AND (c.name LIKE N'%Phone%' OR c.name LIKE N'%Email%' OR c.name LIKE N'%Address%' OR c.name LIKE N'%Birth%' OR c.name LIKE N'%Note%' OR c.name LIKE N'%PaymentRef%');   → 0 dòng
      SELECT TOP 1 OrdererPhone FROM rpt.Reservation;             → Msg 207 Invalid column name 'OrdererPhone'
   Nếu BẤT KỲ mục nào ra khác mong đợi (nhất là B hoặc E có dòng của khách sạn khác): GỠ NGAY chuỗi kết nối ConnectionStrings__ReportReader khỏi môi trường (tính năng tự tắt) và báo người phụ trách; không cấp quyền ReportAuthor.
   ══════════════════════════════════════════════════════════════════════════════════════════════════════════════════════ */
