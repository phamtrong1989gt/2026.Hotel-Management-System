/*
   2026-12-15 — sso-126 (PMS): ĐĂNG KÝ chức năng «Nguồn tra cứu mã số thuế» (controller EInvoiceTaxLookup, ẨN khỏi menu) và 5 hành động
   Index · Create · Edit · Delete · Test (quyết định EInvoice #41). Quyền cấu hình là quyền RIÊNG; quyền TRA CỨU không có hành động mới (đi cùng EInvoice/CreateDraft).
   Controller ẨN (IsShow = 0, RouterLink rỗng): khối cấu hình nằm trong màn «Cấu hình hoá đơn điện tử», đặt cùng nhóm menu với controller EInvoiceProvider (lấy GroupId từ dòng đó).

   ⛔ CHỈ chạy trên CSDL của máy chủ SSO (HMS.SSO). KHÔNG chạy trên CSDL nghiệp vụ. Sửa @ConfirmDb = đúng tên CSDL SSO; kiểm bằng @DryRun = 1 rồi đặt 0. SAO LƯU trước khi chạy thật.
   Nhóm: A (chỉ THÊM dòng; KHÔNG cấp quyền cho vai trò nào — cấp ở sso-127). Chạy lặp an toàn: CÓ. MỘT giao dịch.
   Phụ thuộc: sso-089 (EInvoiceProvider) đã chạy.

   MÃ LỖI: 52001 sai bảng mã · 52002 chạy nhầm CSDL · 52003 chưa xác nhận CSDL · 52181 không có phần mềm · 52182 phần mềm SSO · 52183 công thức băm · 52184 HashRole lệch ·
           52185 HashRole trùng · 52186 trùng nhóm Core · 52187 kiểm lại cuối · 52188 quyền bị đổi · 52189 chưa đăng ký EInvoiceProvider (chạy sso-089 trước).

   Chạy (ở thư mục repo hms-pms):  sqlcmd -S <máy> -d <CSDL SSO> -E -b -I -f 65001 -i scripts\sql\2026-12-15_sso-126_e-invoice-tax-lookup.sql
   Rollback (KHÔNG tự chạy; chỉ khi chưa cấp cho vai trò nào): xoá adm.RoleAction rồi adm.RoleController có (AppId của phần mềm, ControllerId = N'EInvoiceTaxLookup') và dòng adm.SchemaVersion của script này.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
IF UNICODE(N'ồ') <> 7891 THROW 52001, N'Sai bang ma: chay lai bang sqlcmd -f 65001 -i <file>', 1;
IF OBJECT_ID(N'adm.App', N'U') IS NULL OR OBJECT_ID(N'adm.RoleGroup', N'U') IS NULL OR OBJECT_ID(N'adm.RoleController', N'U') IS NULL OR OBJECT_ID(N'adm.RoleAction', N'U') IS NULL
    OR OBJECT_ID(N'adm.RoleDetail', N'U') IS NULL OR COL_LENGTH(N'adm.RoleController', N'AppId') IS NULL OR COL_LENGTH(N'adm.RoleAction', N'AppId') IS NULL
    THROW 52002, N'Chạy nhầm CSDL hoặc thiếu script nền: script chỉ chạy trên CSDL SSO ĐÃ chạy 2026-10-28_sso-001_app-and-appid.sql. Không có gì bị đổi.', 1;
IF NOT EXISTS (SELECT 1 FROM adm.App WHERE Id = 1 AND Code = N'sso')
    THROW 52002, N'adm.App chưa có dòng Id = 1, Code = ''sso'' — không phải CSDL SSO hợp lệ. Không có gì bị đổi.', 1;

-- ⚠ BẮT BUỘC SỬA: đặt đúng tên CSDL SSO.
DECLARE @ConfirmDb              sysname       = N'';
DECLARE @DryRun                 bit           = 1;                  -- MẶC ĐỊNH 1 = chạy thử (làm hết rồi ROLLBACK) · duyệt xong đặt 0 = chạy thật (COMMIT)
DECLARE @AppCode                nvarchar(64)  = N'hms';    -- adm.App.Code của phần mềm cần đăng ký chức năng (= app.yaml sso_code, bất biến). Máy kiểm R84 (RA3) đọc dòng DECLARE này để biết script thuộc phần mềm nào — GIỮ đúng dạng `DECLARE @AppCode nvarchar(64) = N'<mã>'`.
DECLARE @AppVersion             nvarchar(20)  = N'0.1.0';
DECLARE @CreatedUser            int           = 0;

IF @ConfirmDb = N'' OR DB_NAME() <> @ConfirmDb
    THROW 52003, N'CHƯA XÁC NHẬN CSDL: sửa @ConfirmDb = đúng tên CSDL SSO. Không có gì bị đổi.', 1;

DECLARE @AppId int, @AppType int;
SELECT @AppId = Id, @AppType = [Type] FROM adm.App WHERE Code = @AppCode;
IF @AppId IS NULL
    THROW 52181, N'Không có phần mềm nào mang mã @AppCode trong adm.App. Không có gì bị đổi.', 1;
IF @AppId = 1 OR @AppType = 1
    THROW 52182, N'@AppCode trỏ tới phần mềm máy chủ SSO — script này chỉ đăng ký chức năng của phần mềm NGHIỆP VỤ. Không có gì bị đổi.', 1;

DECLARE @GroupId int = (SELECT GroupId FROM adm.RoleController WHERE AppId = @AppId AND Id = N'EInvoiceProvider');
IF @GroupId IS NULL
    THROW 52189, N'Chưa đăng ký controller EInvoiceProvider (chạy sso-089 trước). Không có gì bị đổi.', 1;

-- Controller: ẨN (IsShow = 0), không có route riêng.
DECLARE @Ctl TABLE (Id nvarchar(450) COLLATE DATABASE_DEFAULT NOT NULL PRIMARY KEY, Name nvarchar(200) COLLATE DATABASE_DEFAULT NOT NULL,
                    Description nvarchar(1000) COLLATE DATABASE_DEFAULT NOT NULL, [Order] int NOT NULL, Icon nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL, RouterLink nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL, IsShow bit NOT NULL);
INSERT @Ctl (Id, Name, Description, [Order], Icon, RouterLink, IsShow) VALUES
    (N'EInvoiceTaxLookup', N'Nguồn tra cứu mã số thuế', N'Cấu hình nguồn tra cứu mã số thuế dùng chung mọi khách sạn (khối trong màn Cấu hình hoá đơn điện tử)', 3, N'travel_explore', N'', 0);

DECLARE @Act TABLE (ControllerId nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL, ActionName nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL, Name nvarchar(200) COLLATE DATABASE_DEFAULT NOT NULL,
                    [Order] int NOT NULL, IsShow bit NOT NULL,
                    HashRole AS LOWER(CONVERT(varchar(32), HASHBYTES('MD5', CONVERT(varchar(600), LOWER(ControllerId + N'/' + ActionName))), 2)),
                    PRIMARY KEY (ControllerId, ActionName));
INSERT @Act (ControllerId, ActionName, Name, [Order], IsShow) VALUES
    (N'EInvoiceTaxLookup', N'Index',  N'Xem nguồn tra cứu mã số thuế', 1, 1),
    (N'EInvoiceTaxLookup', N'Create', N'Thêm nguồn tra cứu mã số thuế', 2, 1),
    (N'EInvoiceTaxLookup', N'Edit',   N'Sửa nguồn tra cứu mã số thuế', 3, 1),
    (N'EInvoiceTaxLookup', N'Delete', N'Xoá nguồn tra cứu mã số thuế', 4, 1),
    (N'EInvoiceTaxLookup', N'Test',   N'Gọi thử nguồn tra cứu mã số thuế', 5, 1);

DECLARE @NAct int = (SELECT COUNT(*) FROM @Act);

DECLARE @HashOk int;
SELECT @HashOk = COUNT(*) FROM (VALUES
        (N'VmsApp',        N'Login', '7ad9b309fdfd07521ad0f29a632b438c'),
        (N'PlaceNational', N'Live',  '715a3ce49dff33ccd17307a74dcbe4e4'),
        (N'SystemConfig',  N'Index', '17bacab3b66e09a222171b0dc9cbf87b')) p (c, a, h)
    WHERE LOWER(CONVERT(varchar(32), HASHBYTES('MD5', CONVERT(varchar(600), LOWER(p.c + N'/' + p.a))), 2)) = p.h;
IF @HashOk <> 3
    THROW 52183, N'Công thức băm HashRole trong script KHÔNG khớp băm mã tính. Không có gì bị đổi.', 1;

IF EXISTS (SELECT 1 FROM @Act a JOIN adm.RoleAction x ON x.AppId = @AppId AND x.ControllerId = a.ControllerId AND x.ActionName = a.ActionName WHERE ISNULL(x.HashRole, N'') <> a.HashRole COLLATE DATABASE_DEFAULT)
    THROW 52184, N'Có dòng adm.RoleAction đã tồn tại nhưng HashRole khác công thức. Không có gì bị đổi.', 1;
IF EXISTS (SELECT 1 FROM @Act a JOIN adm.RoleAction x ON x.AppId = @AppId AND x.HashRole = a.HashRole COLLATE DATABASE_DEFAULT AND (x.ControllerId <> a.ControllerId OR x.ActionName <> a.ActionName))
    THROW 52185, N'HashRole của một hành động sắp thêm trùng một cặp khác đã có. Không có gì bị đổi.', 1;
IF EXISTS (SELECT 1 FROM adm.RoleController c JOIN @Ctl s ON s.Id = c.Id COLLATE DATABASE_DEFAULT WHERE c.AppId = 0)
    THROW 52186, N'Nhóm Core (AppId = 0) đã có controller cùng mã. Không có gì bị đổi.', 1;

DECLARE @Now datetime2 = DATEADD(HOUR, 7, SYSUTCDATETIME());
DECLARE @n int, @nCtlAdded int = 0, @nActAdded int = 0, @DetailBefore int, @DetailAfter int;
PRINT N'CSDL: ' + DB_NAME() + CASE WHEN @DryRun = 1 THEN N'  [CHẠY THỬ — sẽ ROLLBACK]' ELSE N'  [CHẠY THẬT]' END;
SELECT @DetailBefore = COUNT(*) FROM adm.RoleDetail;

BEGIN TRAN;

INSERT adm.RoleController (Id, AppId, GroupId, Name, Description, [Order], IsShow, Href, Icon, RouterLink, CreatedUser, CreatedDate)
SELECT c.Id, @AppId, @GroupId, c.Name, c.Description, c.[Order], c.IsShow, N'', c.Icon, c.RouterLink, @CreatedUser, @Now
FROM @Ctl c
WHERE NOT EXISTS (SELECT 1 FROM adm.RoleController x WHERE x.AppId = @AppId AND x.Id = c.Id COLLATE DATABASE_DEFAULT);
SET @nCtlAdded = @@ROWCOUNT;
PRINT N'adm.RoleController: thêm ' + CAST(@nCtlAdded AS nvarchar(20)) + N' controller';

INSERT adm.RoleAction (ControllerId, AppId, Name, ActionName, Description, [Order], IsShow, HashRole)
SELECT a.ControllerId, @AppId, a.Name, a.ActionName, N'', a.[Order], a.IsShow, a.HashRole
FROM @Act a
WHERE NOT EXISTS (SELECT 1 FROM adm.RoleAction x WHERE x.AppId = @AppId AND x.ControllerId = a.ControllerId COLLATE DATABASE_DEFAULT AND x.ActionName = a.ActionName COLLATE DATABASE_DEFAULT);
SET @nActAdded = @@ROWCOUNT;
PRINT N'adm.RoleAction: thêm ' + CAST(@nActAdded AS nvarchar(20)) + N' / ' + CAST(@NAct AS nvarchar(20)) + N' hành động';

SELECT @n = COUNT(*) FROM @Act a
WHERE NOT EXISTS (SELECT 1 FROM adm.RoleAction x WHERE x.AppId = @AppId AND x.ControllerId = a.ControllerId COLLATE DATABASE_DEFAULT AND x.ActionName = a.ActionName COLLATE DATABASE_DEFAULT AND x.HashRole = a.HashRole COLLATE DATABASE_DEFAULT);
IF @n > 0
    THROW 52187, N'Kiểm lại cuối: còn hành động khai báo thiếu hoặc HashRole sai. Đã ROLLBACK.', 1;
SELECT @DetailAfter = COUNT(*) FROM adm.RoleDetail;
IF @DetailAfter <> @DetailBefore
    THROW 52188, N'adm.RoleDetail bị đổi — script này KHÔNG được cấp / thu quyền. Đã ROLLBACK.', 1;

IF @DryRun = 1
BEGIN
    ROLLBACK TRAN;
    PRINT N'>>> CHẠY THỬ (@DryRun = 1): đã ROLLBACK, CSDL KHÔNG đổi.';
END
ELSE
BEGIN
    COMMIT TRAN;
    PRINT N'>>> ĐÃ CHẠY THẬT (COMMIT). Khởi động lại API SSO để nạp lại quyền.';
END

IF @DryRun = 0 AND OBJECT_ID(N'adm.SchemaVersion', N'U') IS NOT NULL
BEGIN
    UPDATE adm.SchemaVersion SET LastAppliedAt = DATEADD(HOUR, 7, SYSUTCDATETIME()), RunCount = RunCount + 1, AppliedBy = SUSER_SNAME(), HostName = HOST_NAME()
    WHERE Script = N'2026-12-15_sso-126_e-invoice-tax-lookup.sql';
    IF @@ROWCOUNT = 0
        INSERT INTO adm.SchemaVersion (Script, AppVersion, AppliedAt, LastAppliedAt)
        VALUES (N'2026-12-15_sso-126_e-invoice-tax-lookup.sql', @AppVersion, DATEADD(HOUR, 7, SYSUTCDATETIME()), DATEADD(HOUR, 7, SYSUTCDATETIME()));
END
