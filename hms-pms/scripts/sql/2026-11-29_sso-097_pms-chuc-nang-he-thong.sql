/*
   2026-11-29 — sso-097 (PMS): ĐĂNG KÝ NHÓM CHỨC NĂNG HỆ THỐNG (module quản trị / vận hành) cho phần mềm hms như các phần mềm vệ tinh BDS / PMKT / BPHCM
   (dev 2026-11-29: «thiếu các module quản lý ở oper»). Cùng khuôn sso-050 (BPHCM): SAO CHÉP nhóm / controller / hành động từ phần mềm nguồn nên không lệch danh sách hành động.

   12 controller hệ thống của module lõi (Platform · Operations · AuditLog):
     Cấu hình hệ thống : SystemConfig · Maintenance · Branding
     Giám sát & An toàn: SystemHealth · ChangeHistory · UsageDashboard · SsoSync
     Xem nhật ký       : ActivityLogs · LogViewer · AppLogs · SystemLogs · LogFiles
   KHÔNG sao chép «Đối tác API» (ApiPartners) và «Kho lưu trữ» (StorageExplorer): PMS không dùng (FE không có STORAGE_EXPLORER_ROUTES).
   Vùng menu gốc «Hệ thống» (thứ tự 90, cuối menu) + 3 nhóm con, sao chép TÊN / biểu tượng / mô tả từ phần mềm nguồn.
   + 2 VAI TRÒ HỆ THỐNG (HMS_SYSTEM · HMS_LOG) cấp quyền cho nhóm đó và gán cho đơn vị hệ thống của hms. Vai trò QUAN_TRI (quản trị khách sạn) KHÔNG được cấp:
   tách quản trị hệ thống khỏi quản trị khách sạn; dev gán HMS_SYSTEM / HMS_LOG cho tài khoản cần.

   ⛔ CHỈ CHẠY TRÊN CSDL SSO (HMS.SSO). Nhóm: A (chỉ THÊM dữ liệu). Chạy lặp an toàn: CÓ — nhóm / controller / hành động đã có GIỮ NGUYÊN; quyền và gán đơn vị CHỈ cấp cho vai trò VỪA TẠO trong lần chạy này.
   MỘT giao dịch (XACT_ABORT ON). MẶC ĐỊNH @DryRun = 1. Chạy: sqlcmd -S <máy> -d <CSDL SSO> -E -b -I -f 65001 -i scripts/sql/2026-11-29_sso-097_pms-chuc-nang-he-thong.sql
   Mã lỗi: 52003 sai CSDL · 52270 phần mềm đích / nguồn sai · 52271 phần mềm nguồn thiếu nhóm / controller hệ thống · 52272 tên vai trò trùng · 52273 kiểm cuối sai.
   SAO LƯU trước khi chạy thật. Sau khi chạy: khởi động lại API SSO, gán HMS_SYSTEM / HMS_LOG cho tài khoản. Rollback: khối cuối tệp.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @ConfirmDb       sysname       = N'';
DECLARE @DryRun          bit           = 1;                    -- 1 = chạy thử (ROLLBACK) · 0 = chạy thật (COMMIT)
DECLARE @AppCode         nvarchar(64)  = N'hms';
DECLARE @SourceAppCode   nvarchar(64)  = N'a06-nvkt';          -- phần mềm nguồn để sao chép nhóm / controller / hành động hệ thống (PMKT)
DECLARE @AppVersion      nvarchar(20)  = N'7.0.0';
DECLARE @CreatedUser     int           = 0;

IF DB_NAME() <> @ConfirmDb
    THROW 52003, N'CHUA XAC NHAN CSDL: dong DECLARE @ConfirmDb phai bang dung ten CSDL dang ket noi. Khong co gi bi doi.', 1;
IF OBJECT_ID(N'adm.App', N'U') IS NULL OR NOT EXISTS (SELECT 1 FROM adm.App WHERE Id = 1 AND Code = N'sso') THROW 52003, N'Chi chay tren CSDL SSO (adm.App co dong sso). Khong co gi bi doi.', 1;
PRINT N'CSDL: ' + DB_NAME() + CASE WHEN @DryRun = 1 THEN N'  [CHAY THU - se ROLLBACK]' ELSE N'  [CHAY THAT]' END;

DECLARE @Now datetime2 = DATEADD(HOUR, 7, SYSUTCDATETIME());
DECLARE @AppId int, @AppType int, @AppActive bit, @SrcId int, @SrcType int;
DECLARE @msg nvarchar(1500), @n int;

SELECT @AppId = Id, @AppType = [Type], @AppActive = IsActive FROM adm.App WHERE Code = @AppCode;
SELECT @SrcId = Id, @SrcType = [Type] FROM adm.App WHERE Code = @SourceAppCode;
IF @AppId IS NULL OR @AppType <> 2 OR @AppActive <> 1 OR @SrcId IS NULL OR @SrcType <> 2 OR @SrcId = @AppId
    THROW 52270, N'Phan mem dich / nguon khong co trong adm.App, khong phai phan mem nghiep vu (Type 2), dang tat, hoac trung nhau - chay sso-048 truoc.', 1;

DECLARE @Ctl TABLE (Id nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL PRIMARY KEY, IsLog bit NOT NULL);
INSERT @Ctl (Id, IsLog) VALUES
    (N'SystemConfig', 0), (N'Maintenance', 0), (N'Branding', 0),
    (N'SystemHealth', 0), (N'ChangeHistory', 0), (N'UsageDashboard', 0), (N'SsoSync', 0),
    (N'ActivityLogs', 1), (N'LogViewer', 1), (N'AppLogs', 1), (N'SystemLogs', 1), (N'LogFiles', 1);

-- 0. Phần mềm nguồn phải có đủ controller hệ thống + vùng «Hệ thống» (ParentId = 0)
DECLARE @SrcRoot int = (SELECT TOP 1 Id FROM adm.RoleGroup WHERE AppId = @SrcId AND ParentId = 0 AND Name = N'Hệ thống' COLLATE DATABASE_DEFAULT ORDER BY Id);
IF @SrcRoot IS NULL OR EXISTS (SELECT 1 FROM @Ctl k WHERE NOT EXISTS (SELECT 1 FROM adm.RoleController c WHERE c.AppId = @SrcId AND c.Id = k.Id COLLATE DATABASE_DEFAULT))
    THROW 52271, N'Phan mem nguon thieu vung menu He thong hoac thieu controller he thong (SystemConfig... LogFiles).', 1;

BEGIN TRAN;

-- 1. Nhóm menu: vùng gốc «Hệ thống» + nhóm con (theo tên; chưa có thì tạo)
INSERT adm.RoleGroup (Name, Icon, Description, [Order], IsShow, ParentId, AppId, CreatedDate, CreatedUser)
SELECT g.Name, g.Icon, g.Description, 90, 1, 0, @AppId, @Now, @CreatedUser
FROM adm.RoleGroup g
WHERE g.Id = @SrcRoot AND NOT EXISTS (SELECT 1 FROM adm.RoleGroup x WHERE x.AppId = @AppId AND x.ParentId = 0 AND x.Name = g.Name COLLATE DATABASE_DEFAULT);
DECLARE @nGrp int = @@ROWCOUNT;
DECLARE @DstRoot int = (SELECT MIN(Id) FROM adm.RoleGroup WHERE AppId = @AppId AND ParentId = 0 AND Name = N'Hệ thống' COLLATE DATABASE_DEFAULT);
INSERT adm.RoleGroup (Name, Icon, Description, [Order], IsShow, ParentId, AppId, CreatedDate, CreatedUser)
SELECT g.Name, g.Icon, g.Description, g.[Order], 1, @DstRoot, @AppId, @Now, @CreatedUser
FROM adm.RoleGroup g
WHERE g.AppId = @SrcId AND g.ParentId = @SrcRoot
  AND g.Id IN (SELECT c.GroupId FROM adm.RoleController c JOIN @Ctl k ON k.Id = c.Id COLLATE DATABASE_DEFAULT WHERE c.AppId = @SrcId)
  AND NOT EXISTS (SELECT 1 FROM adm.RoleGroup x WHERE x.AppId = @AppId AND x.ParentId = @DstRoot AND x.Name = g.Name COLLATE DATABASE_DEFAULT);
SET @nGrp += @@ROWCOUNT;
PRINT N'1. adm.RoleGroup: them ' + CAST(@nGrp AS nvarchar(20)) + N' nhom (vung He thong + nhom con)';

-- 2. Controller: sao chép từ nguồn, nhóm đích theo TÊN nhóm nguồn
INSERT adm.RoleController (Id, AppId, GroupId, Name, Description, [Order], IsShow, Href, Icon, RouterLink, CreatedUser, CreatedDate)
SELECT c.Id, @AppId, dg.Id, c.Name, c.Description, c.[Order], c.IsShow, c.Href, c.Icon, c.RouterLink, @CreatedUser, @Now
FROM adm.RoleController c
JOIN @Ctl k ON k.Id = c.Id COLLATE DATABASE_DEFAULT
JOIN adm.RoleGroup sg ON sg.Id = c.GroupId
JOIN adm.RoleGroup dg ON dg.AppId = @AppId AND dg.ParentId = @DstRoot AND dg.Name = sg.Name COLLATE DATABASE_DEFAULT
WHERE c.AppId = @SrcId AND NOT EXISTS (SELECT 1 FROM adm.RoleController x WHERE x.AppId = @AppId AND x.Id = c.Id COLLATE DATABASE_DEFAULT);
DECLARE @nCtl int = @@ROWCOUNT;
PRINT N'2. adm.RoleController: them ' + CAST(@nCtl AS nvarchar(20)) + N' / 12 controller he thong';

-- 3. Hành động: sao chép từ nguồn (HashRole copy nguyên — cùng công thức MD5(chữ thường controller/action))
INSERT adm.RoleAction (ControllerId, AppId, Name, ActionName, Description, [Order], IsShow, HashRole)
SELECT a.ControllerId, @AppId, a.Name, a.ActionName, a.Description, a.[Order], a.IsShow, a.HashRole
FROM adm.RoleAction a JOIN @Ctl k ON k.Id = a.ControllerId COLLATE DATABASE_DEFAULT
WHERE a.AppId = @SrcId
  AND EXISTS (SELECT 1 FROM adm.RoleController c WHERE c.AppId = @AppId AND c.Id = a.ControllerId COLLATE DATABASE_DEFAULT)
  AND NOT EXISTS (SELECT 1 FROM adm.RoleAction x WHERE x.AppId = @AppId AND x.ControllerId = a.ControllerId COLLATE DATABASE_DEFAULT AND x.ActionName = a.ActionName COLLATE DATABASE_DEFAULT);
DECLARE @nAct int = @@ROWCOUNT;
PRINT N'3. adm.RoleAction: them ' + CAST(@nAct AS nvarchar(20)) + N' hanh dong (sao chep tu ' + @SourceAppCode + N')';

-- 4. Kiểm: mọi hành động nguồn của 12 controller đã có ở đích, băm khớp
SELECT @n = COUNT(*) FROM adm.RoleAction a JOIN @Ctl k ON k.Id = a.ControllerId COLLATE DATABASE_DEFAULT
WHERE a.AppId = @SrcId AND NOT EXISTS (SELECT 1 FROM adm.RoleAction x WHERE x.AppId = @AppId AND x.ControllerId = a.ControllerId AND x.ActionName = a.ActionName AND x.HashRole = a.HashRole);
IF @n > 0 BEGIN SET @msg = N'Kiem cuoi: ' + CAST(@n AS nvarchar(20)) + N' hanh dong nguon chua co o dich hoac HashRole lech.'; THROW 52273, @msg, 1; END
PRINT N'4. Kiem lai: moi hanh dong he thong cua nguon da co o dich, bam khop - dat';

-- 5. Vai trò hệ thống (Name theo khuôn PMKT; hậu tố « (mã)» nếu tên chuẩn hoá trùng vai trò khác)
DECLARE @R TABLE (Code nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL PRIMARY KEY, Name nvarchar(512) COLLATE DATABASE_DEFAULT NOT NULL, Icon nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL, Descr nvarchar(1000) COLLATE DATABASE_DEFAULT NOT NULL, OnlyLog bit NOT NULL);
INSERT @R (Code, Name, Icon, Descr, OnlyLog) VALUES
    (N'HMS_SYSTEM', N'Quản trị hệ thống PMS', N'admin_panel_settings', N'Quản trị hệ thống của phần mềm: cấu hình, giám sát máy chủ, nhật ký.', 0),
    (N'HMS_LOG',    N'Xem nhật ký PMS',       N'menu_book',            N'Chỉ xem nhật ký của phần mềm: hành động, sự kiện bảo mật, kỹ thuật, hệ thống, tệp nhật ký.', 1);
UPDATE r SET r.Name = r.Name + N' (' + @AppCode + N')'
FROM @R r
WHERE NOT EXISTS (SELECT 1 FROM adm.[Role] y WHERE y.AppId = @AppId AND y.Code = r.Code COLLATE DATABASE_DEFAULT)
  AND EXISTS (SELECT 1 FROM adm.[Role] x WHERE x.NormalizedName = UPPER(r.Name) COLLATE DATABASE_DEFAULT);
IF EXISTS (SELECT 1 FROM @R r WHERE NOT EXISTS (SELECT 1 FROM adm.[Role] y WHERE y.AppId = @AppId AND y.Code = r.Code COLLATE DATABASE_DEFAULT)
             AND EXISTS (SELECT 1 FROM adm.[Role] x WHERE x.NormalizedName = UPPER(r.Name) COLLATE DATABASE_DEFAULT))
    THROW 52272, N'Ten chuan hoa cua vai tro he thong trung vai tro KHAC ngay ca sau hau to - doi ten trong khoi @R.', 1;
DECLARE @NewRoles TABLE (Id int NOT NULL PRIMARY KEY, Code nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL);
INSERT adm.[Role] (Code, Icon, [Description], [Type], Name, NormalizedName, ConcurrencyStamp, CreatedUser, CreatedDate, IsSystem, AppId)
OUTPUT INSERTED.Id, INSERTED.Code INTO @NewRoles (Id, Code)
SELECT r.Code, r.Icon, r.Descr, 0, r.Name, UPPER(r.Name), CONVERT(nvarchar(36), NEWID()), @CreatedUser, @Now, 0, @AppId
FROM @R r WHERE NOT EXISTS (SELECT 1 FROM adm.[Role] x WHERE x.AppId = @AppId AND x.Code = r.Code COLLATE DATABASE_DEFAULT);
DECLARE @nRole int = @@ROWCOUNT;
PRINT N'5. adm.Role: them ' + CAST(@nRole AS nvarchar(20)) + N' / 2 vai tro he thong';

-- 6. Quyền (CHỈ vai trò vừa tạo): HMS_SYSTEM = mọi hành động của 12 controller · HMS_LOG = 5 controller nhật ký
INSERT adm.RoleDetail (RoleId, ActionId)
SELECT n.Id, a.Id
FROM @NewRoles n
JOIN @R r ON r.Code = n.Code
JOIN adm.RoleAction a ON a.AppId = @AppId
JOIN @Ctl k ON k.Id = a.ControllerId COLLATE DATABASE_DEFAULT AND (r.OnlyLog = 0 OR k.IsLog = 1)
WHERE NOT EXISTS (SELECT 1 FROM adm.RoleDetail d WHERE d.RoleId = n.Id AND d.ActionId = a.Id);
DECLARE @nGrant int = @@ROWCOUNT;
PRINT N'6. adm.RoleDetail: cap ' + CAST(@nGrant AS nvarchar(20)) + N' quyen cho vai tro he thong VUA TAO';

-- 7. Gán vai trò hệ thống cho đơn vị hệ thống (như sso-016 bước 7)
DECLARE @SysUnit int = (SELECT TOP 1 Id FROM adm.Department WHERE AppId = @AppId AND IsSystem = 1 AND [Status] = 1 ORDER BY Id);
DECLARE @nDeptRole int = 0;
IF @SysUnit IS NOT NULL
BEGIN
    INSERT adm.DepartmentRole (DepartmentId, RoleId, CreatedUser, CreatedDate, AppId)
    SELECT @SysUnit, n.Id, @CreatedUser, @Now, @AppId FROM @NewRoles n
    WHERE NOT EXISTS (SELECT 1 FROM adm.DepartmentRole x WHERE x.DepartmentId = @SysUnit AND x.RoleId = n.Id);
    SET @nDeptRole = @@ROWCOUNT;
END
PRINT N'7. adm.DepartmentRole: them ' + CAST(@nDeptRole AS nvarchar(20)) + N' dong (don vi he thong #' + ISNULL(CAST(@SysUnit AS nvarchar(20)), N'?') + N')';

-- 8. Kiểm cuối: vai trò hệ thống chỉ giữ hành động của chính phần mềm; không đổi quyền vai trò khác
SELECT @n = COUNT(*) FROM adm.RoleDetail d JOIN adm.[Role] r ON r.Id = d.RoleId JOIN adm.RoleAction a ON a.Id = d.ActionId
WHERE r.AppId = @AppId AND r.Code COLLATE DATABASE_DEFAULT IN (SELECT Code FROM @R) AND a.AppId <> @AppId;
IF @n > 0 BEGIN SET @msg = N'Kiem cuoi: ' + CAST(@n AS nvarchar(20)) + N' dong RoleDetail tro toi hanh dong KHONG thuoc phan mem nay.'; THROW 52273, @msg, 1; END
IF (SELECT COUNT(*) FROM adm.RoleController WHERE AppId = @AppId AND Id IN (SELECT Id FROM @Ctl)) <> 12
    THROW 52273, N'Kiem cuoi: phan mem phai co du 12 controller he thong.', 1;
PRINT N'8. Kiem lai: du 12 controller he thong, quyen cua vai tro he thong chi tro toi hanh dong cua phan mem - dat';

IF @DryRun = 1
BEGIN
    ROLLBACK TRAN;
    PRINT N'>>> CHAY THU (@DryRun = 1): da ROLLBACK, CSDL KHONG doi.';
END
ELSE
BEGIN
    COMMIT TRAN;
    PRINT N'>>> DA CHAY THAT (COMMIT): da dang ky chuc nang he thong cho ' + @AppCode + N'. Khoi dong lai API SSO de nap lai quyen / menu; gan HMS_SYSTEM / HMS_LOG cho tai khoan.';
END

IF @DryRun = 0 AND OBJECT_ID(N'adm.SchemaVersion', N'U') IS NOT NULL
BEGIN
    UPDATE adm.SchemaVersion SET LastAppliedAt = DATEADD(HOUR, 7, SYSUTCDATETIME()), RunCount = RunCount + 1, AppliedBy = SUSER_SNAME(), HostName = HOST_NAME()
    WHERE Script = N'2026-11-29_sso-097_pms-chuc-nang-he-thong.sql';
    IF @@ROWCOUNT = 0
        INSERT INTO adm.SchemaVersion (Script, AppVersion, AppliedAt, LastAppliedAt)
        VALUES (N'2026-11-29_sso-097_pms-chuc-nang-he-thong.sql', @AppVersion, DATEADD(HOUR, 7, SYSUTCDATETIME()), DATEADD(HOUR, 7, SYSUTCDATETIME()));
END

/* ── Rollback (KHÔNG tự chạy; chỉ khi chưa tài khoản nào được gán HMS_SYSTEM / HMS_LOG) ──
   BEGIN TRAN;
     DECLARE @AppId int = (SELECT Id FROM adm.App WHERE Code = N'hms');
     DECLARE @Roles TABLE (Id int);
     INSERT @Roles SELECT Id FROM adm.[Role] WHERE AppId = @AppId AND Code IN (N'HMS_SYSTEM', N'HMS_LOG');
     SELECT ur.UserId, ur.RoleId FROM adm.UserRole ur WHERE ur.RoleId IN (SELECT Id FROM @Roles);                 -- có dòng ⇒ DỪNG
     DELETE FROM adm.DepartmentRole WHERE RoleId IN (SELECT Id FROM @Roles);
     DELETE FROM adm.RoleDetail     WHERE RoleId IN (SELECT Id FROM @Roles);
     DELETE FROM adm.[Role]         WHERE Id IN (SELECT Id FROM @Roles);
     DECLARE @C TABLE (Id nvarchar(100));
     INSERT @C VALUES (N'SystemConfig'),(N'Maintenance'),(N'Branding'),(N'SystemHealth'),(N'ChangeHistory'),(N'UsageDashboard'),(N'SsoSync'),(N'ActivityLogs'),(N'LogViewer'),(N'AppLogs'),(N'SystemLogs'),(N'LogFiles');
     DELETE FROM adm.RoleDetail     WHERE ActionId IN (SELECT Id FROM adm.RoleAction WHERE AppId = @AppId AND ControllerId IN (SELECT Id FROM @C));
     DELETE FROM adm.RoleAction     WHERE AppId = @AppId AND ControllerId IN (SELECT Id FROM @C);
     DELETE FROM adm.RoleController WHERE AppId = @AppId AND Id IN (SELECT Id FROM @C);
     DELETE FROM adm.SchemaVersion  WHERE Script = N'2026-11-29_sso-097_pms-chuc-nang-he-thong.sql';
   COMMIT TRAN;   -- nhóm menu «Hệ thống» giữ lại */
