/*
   2026-12-28 — sso-148 (PMS): bấm «Báo cáo» ở menu là VÀO THẲNG màn báo cáo; «Quản lý báo cáo» tách sang vùng «Thiết lập»
       (dev: «tách phần quản lý báo cáo qua chỗ khác, để menu báo cáo click vào là vô dc luôn», 28/12/2026 — A-246).
   Trước: nhóm «Báo cáo» có HAI mục («Báo cáo» và «Quản lý báo cáo») nên phải mở nhóm rồi mới bấm được.
   Đổi đúng HAI thứ của phần mềm @AppCode:
     1. adm.RoleGroup      thêm nhóm «Quản lý báo cáo» dưới vùng gốc «Thiết lập», thứ tự 9 (sau «Hoá đơn điện tử» thứ tự 8) — tìm theo (AppId, cha, tên); đã có thì giữ nguyên.
     2. adm.RoleController controller ReportSetup: chuyển sang nhóm đó · Icon → settings · [Order] → 1.
   Cả hai nhóm nay chỉ bọc MỘT mục hiện nên menu hiện thẳng mục (luật MenuTreeBuilder của lõi): «Báo cáo» cuối vùng «Nghiệp vụ», «Quản lý báo cáo» cuối vùng «Thiết lập».
   KHÔNG đổi: controller ReportCenter và nhóm «Báo cáo»; tên, RouterLink (report-setup), hành động, HashRole, quyền đã cấp của ReportSetup. RevenueReport · GuestReport vẫn ẩn như sso-136.

   ⛔ CHỈ CHẠY TRÊN CSDL CỦA MÁY CHỦ SSO, SAU sso-096 / sso-133 / sso-136. KHÔNG chạy trên CSDL của phần mềm PMS (Operational).
      Từ SQL không biết CSDL có phải của SSO không → BẮT BUỘC đặt @ConfirmDb = đúng tên CSDL SSO, nếu không dừng 52003.

   Nhóm: B (THÊM một nhóm menu + SỬA nhóm / biểu tượng / thứ tự của MỘT dòng controller — không đổi lược đồ, không xoá dòng, không đụng phân quyền).
   Chạy lặp an toàn: CÓ — nhóm đã có thì không thêm; controller chỉ sửa khi còn khác giá trị đích; lần hai không đổi gì.
   Giao dịch: MỘT giao dịch (XACT_ABORT ON). MẶC ĐỊNH @DryRun = 1: làm hết rồi ROLLBACK, in số dòng sẽ đổi — duyệt xong đặt 0.
   SAU KHI CHẠY THẬT: menu nạp lại sau khi cache quyền hết hạn (khoảng 60 giây) hoặc khởi động lại API SSO; PMS nhận qua đồng bộ SSO (chế độ Linked, khoảng 5 phút).

   MÃ LỖI (THROW): 52001 sai bảng mã · 52002 chạy nhầm CSDL · 52003 chưa xác nhận CSDL · 52181 không có phần mềm mã @AppCode · 52182 @AppCode là phần mềm SSO ·
                   52941 chưa có vùng gốc «Thiết lập» đang hiện (chạy sso-096 trước) · 52942 chưa có controller ReportCenter đang hiện / ReportSetup (chạy sso-133 trước) ·
                   52943 adm.RoleDetail bị đổi (không được phép) · 52944 kiểm lại cuối: «Báo cáo» hoặc «Quản lý báo cáo» chưa ra thẳng thành một mục (đã ROLLBACK).
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
IF UNICODE(N'ồ') <> 7891 THROW 52001, N'Sai bang ma: chay lai bang sqlcmd -f 65001 -i <file>', 1;
IF OBJECT_ID(N'adm.App', N'U') IS NULL OR OBJECT_ID(N'adm.RoleGroup', N'U') IS NULL OR OBJECT_ID(N'adm.RoleController', N'U') IS NULL OR OBJECT_ID(N'adm.RoleAction', N'U') IS NULL
    OR OBJECT_ID(N'adm.RoleDetail', N'U') IS NULL OR COL_LENGTH(N'adm.RoleGroup', N'AppId') IS NULL OR COL_LENGTH(N'adm.RoleController', N'AppId') IS NULL
    THROW 52002, N'Chạy nhầm CSDL hoặc thiếu script nền: không có adm.App / adm.RoleGroup / adm.RoleController / adm.RoleAction / adm.RoleDetail hoặc cột AppId — script này chỉ chạy trên CSDL SSO. Không có gì bị đổi.', 1;

-- ⚠ BẮT BUỘC SỬA: đặt đúng tên CSDL SSO. Để trống / sai tên → dừng, không đổi gì.
DECLARE @ConfirmDb   sysname       = N'';
DECLARE @DryRun      bit           = 1;                  -- MẶC ĐỊNH 1 = chạy thử · duyệt xong đặt 0 = chạy thật (COMMIT)
DECLARE @AppCode     nvarchar(64)  = N'hms';    -- adm.App.Code của phần mềm (= app.yaml sso_code). Máy kiểm R84 đọc dòng DECLARE này — GIỮ đúng dạng `DECLARE @AppCode nvarchar(64) = N'<mã>'`.
DECLARE @AppVersion  nvarchar(20)  = N'0.1.0';
DECLARE @CreatedUser int           = 0;                  -- Id ghi vào cột CreatedUser của nhóm mới (0 = hệ thống / script)

IF @ConfirmDb = N'' OR DB_NAME() <> @ConfirmDb
    THROW 52003, N'CHƯA XÁC NHẬN CSDL: sửa dòng khai báo @ConfirmDb = đúng tên CSDL SSO (đang kết nối CSDL khác hoặc để trống). Không có gì bị đổi.', 1;

DECLARE @AppId int, @AppType int;
SELECT @AppId = Id, @AppType = [Type] FROM adm.App WHERE Code = @AppCode;
IF @AppId IS NULL
    THROW 52181, N'Không có phần mềm nào mang mã @AppCode trong adm.App. Không có gì bị đổi.', 1;
IF @AppId = 1 OR @AppType = 1
    THROW 52182, N'@AppCode trỏ tới phần mềm máy chủ SSO — script này chỉ sửa chức năng của phần mềm NGHIỆP VỤ. Không có gì bị đổi.', 1;

-- ═══════════════ KHAI BÁO GIÁ TRỊ ĐÍCH (chưa đụng CSDL) ═══════════════
DECLARE @RootName  nvarchar(400)  = N'Thiết lập';        -- vùng gốc (sso-096, _plan/menu.md)
DECLARE @GrpName   nvarchar(400)  = N'Quản lý báo cáo';  -- nhóm một mục ⇒ menu hiện thẳng mục
DECLARE @GrpIcon   nvarchar(100)  = N'settings';
DECLARE @GrpDesc   nvarchar(1000) = N'Nhóm một mục: màn Quản lý báo cáo — hiện thẳng, đứng cuối vùng Thiết lập';
DECLARE @GrpOrder  int            = 9;                   -- sau «Hoá đơn điện tử» (8)
DECLARE @CtlId     nvarchar(100)  = N'ReportSetup';
DECLARE @CtlIcon   nvarchar(100)  = N'settings';
DECLARE @CtlOrder  int            = 1;

DECLARE @RootId int = (SELECT MIN(Id) FROM adm.RoleGroup WHERE AppId = @AppId AND ParentId = 0 AND IsShow = 1 AND Name = @RootName COLLATE DATABASE_DEFAULT);
IF @RootId IS NULL
    THROW 52941, N'Phần mềm này chưa có vùng gốc «Thiết lập» đang hiện — chạy 2026-11-29_sso-096_sap-xep-menu-pms.sql trước. Không có gì bị đổi.', 1;
DECLARE @ViewGrpId int = (SELECT GroupId FROM adm.RoleController WHERE AppId = @AppId AND Id = N'ReportCenter' AND IsShow = 1);
IF @ViewGrpId IS NULL OR NOT EXISTS (SELECT 1 FROM adm.RoleController WHERE AppId = @AppId AND Id = @CtlId COLLATE DATABASE_DEFAULT AND IsShow = 1)
    THROW 52942, N'Phần mềm này chưa có mục «Báo cáo» (ReportCenter) hoặc «Quản lý báo cáo» (ReportSetup) đang hiện — chạy 2026-12-20_sso-133_report-center.sql trước. Không có gì bị đổi.', 1;

DECLARE @Now datetime2 = DATEADD(HOUR, 7, SYSUTCDATETIME());   -- giờ Việt Nam (cùng quy ước các script khác)
DECLARE @GrpId int, @nGrp int = 0, @nCtl int = 0, @DetailBefore int, @DetailAfter int;
PRINT N'CSDL: ' + DB_NAME() + CASE WHEN @DryRun = 1 THEN N'  [CHẠY THỬ — sẽ ROLLBACK]' ELSE N'  [CHẠY THẬT]' END;

SELECT @DetailBefore = COUNT(*) FROM adm.RoleDetail;

BEGIN TRAN;

-- ═══════════════ 1. Nhóm «Quản lý báo cáo» dưới vùng «Thiết lập» ═══════════════
INSERT adm.RoleGroup (Name, Icon, Description, [Order], IsShow, ParentId, AppId, CreatedDate, CreatedUser)
SELECT @GrpName, @GrpIcon, @GrpDesc, @GrpOrder, 1, @RootId, @AppId, @Now, @CreatedUser
WHERE NOT EXISTS (SELECT 1 FROM adm.RoleGroup x WHERE x.AppId = @AppId AND x.ParentId = @RootId AND x.Name = @GrpName COLLATE DATABASE_DEFAULT);
SET @nGrp = @@ROWCOUNT;
SELECT @GrpId = MIN(Id) FROM adm.RoleGroup WHERE AppId = @AppId AND ParentId = @RootId AND Name = @GrpName COLLATE DATABASE_DEFAULT;
PRINT N'1. adm.RoleGroup: thêm ' + CAST(@nGrp AS nvarchar(20)) + N' nhóm (Id nhóm «Quản lý báo cáo» = ' + CAST(@GrpId AS nvarchar(20)) + N'; đã có thì giữ nguyên)';

-- ═══════════════ 2. Controller ReportSetup ═══════════════
UPDATE adm.RoleController SET GroupId = @GrpId, Icon = @CtlIcon, [Order] = @CtlOrder
WHERE AppId = @AppId AND Id = @CtlId COLLATE DATABASE_DEFAULT
  AND (GroupId <> @GrpId OR ISNULL(Icon, N'') <> @CtlIcon COLLATE DATABASE_DEFAULT OR [Order] <> @CtlOrder);
SET @nCtl = @@ROWCOUNT;
PRINT N'2. adm.RoleController: sửa ' + CAST(@nCtl AS nvarchar(20)) + N' controller (ReportSetup → vùng «Thiết lập»)';

-- ═══════════════ 3. Kiểm lại hình dạng cuối + chứng minh KHÔNG cấp quyền ═══════════════
SELECT @DetailAfter = COUNT(*) FROM adm.RoleDetail;
IF @DetailAfter <> @DetailBefore
    THROW 52943, N'adm.RoleDetail bị đổi — script này KHÔNG được cấp / thu quyền cho vai trò nào. Đã ROLLBACK.', 1;

-- Mỗi mục phải ra thẳng: nhóm của nó đang hiện, không nhóm con đang hiện, và đúng MỘT controller đang hiện là chính nó.
IF EXISTS (SELECT 1 FROM (VALUES (@ViewGrpId, N'ReportCenter'), (@GrpId, @CtlId)) t (GroupId, ControllerId)
           WHERE NOT EXISTS (SELECT 1 FROM adm.RoleGroup g WHERE g.AppId = @AppId AND g.Id = t.GroupId AND g.IsShow = 1)
              OR EXISTS (SELECT 1 FROM adm.RoleGroup g WHERE g.AppId = @AppId AND g.ParentId = t.GroupId AND g.IsShow = 1)
              OR (SELECT COUNT(*) FROM adm.RoleController c WHERE c.AppId = @AppId AND c.GroupId = t.GroupId AND c.IsShow = 1) <> 1
              OR NOT EXISTS (SELECT 1 FROM adm.RoleController c WHERE c.AppId = @AppId AND c.GroupId = t.GroupId AND c.IsShow = 1 AND c.Id = t.ControllerId COLLATE DATABASE_DEFAULT))
    THROW 52944, N'Kiểm lại cuối: «Báo cáo» hoặc «Quản lý báo cáo» chưa ra thẳng thành một mục (nhóm bị ẩn, có nhóm con hoặc còn mục khác đang hiện) — xem adm.RoleGroup / adm.RoleController rồi sửa tay. Đã ROLLBACK, không có gì bị đổi.', 1;

SELECT CAST(r.Name AS nvarchar(16)) AS Vung, g.[Order], g.Id AS GroupId, CAST(g.Name AS nvarchar(30)) AS Nhom, CAST(c.Id AS nvarchar(20)) AS Controller, CAST(c.Name AS nvarchar(24)) AS Muc, c.IsShow, CAST(c.Icon AS nvarchar(16)) AS Icon, CAST(c.RouterLink AS nvarchar(24)) AS RouterLink
FROM adm.RoleController c JOIN adm.RoleGroup g ON g.Id = c.GroupId JOIN adm.RoleGroup r ON r.Id = g.ParentId
WHERE c.AppId = @AppId AND c.GroupId IN (@ViewGrpId, @GrpId) ORDER BY r.[Order], g.[Order], c.[Order];
PRINT N'TỔNG: nhóm +' + CAST(@nGrp AS nvarchar(20)) + N' · controller đổi ' + CAST(@nCtl AS nvarchar(20)) + N' · quyền đã cấp không đổi (' + CAST(@DetailAfter AS nvarchar(20)) + N' dòng adm.RoleDetail)';

IF @DryRun = 1
BEGIN
    ROLLBACK TRAN;
    PRINT N'>>> CHẠY THỬ (@DryRun = 1): đã ROLLBACK, CSDL KHÔNG đổi. Duyệt rồi đặt @DryRun = 0 để chạy thật.';
END
ELSE
BEGIN
    COMMIT TRAN;
    PRINT N'>>> ĐÃ CHẠY THẬT (COMMIT). Menu nạp lại sau khi cache quyền hết hạn (~60 giây) hoặc khởi động lại API SSO; PMS nhận qua đồng bộ SSO.';
END

-- ── Ghi sổ (README mục 7) — NGOÀI giao dịch; chỉ khi chạy thật; thời gian = giờ Việt Nam ──
IF @DryRun = 0 AND OBJECT_ID(N'adm.SchemaVersion', N'U') IS NOT NULL
BEGIN
    UPDATE adm.SchemaVersion SET LastAppliedAt = DATEADD(HOUR, 7, SYSUTCDATETIME()), RunCount = RunCount + 1, AppliedBy = SUSER_SNAME(), HostName = HOST_NAME()
    WHERE Script = N'2026-12-28_sso-148_bao-cao-vao-thang-tach-quan-ly.sql';
    IF @@ROWCOUNT = 0
        INSERT INTO adm.SchemaVersion (Script, AppVersion, AppliedAt, LastAppliedAt)
        VALUES (N'2026-12-28_sso-148_bao-cao-vao-thang-tach-quan-ly.sql', @AppVersion, DATEADD(HOUR, 7, SYSUTCDATETIME()), DATEADD(HOUR, 7, SYSUTCDATETIME()));
END

/* ── Rollback (KHÔNG tự chạy; chỉ khi dev duyệt — trả về trạng thái sau sso-140; thay <AppId> bằng adm.App.Id của @AppCode, <Id nhóm Báo cáo> = nhóm của ReportCenter):
      UPDATE adm.RoleController SET GroupId = <Id nhóm Báo cáo>, Icon = N'tune', [Order] = 9 WHERE AppId = <AppId> AND Id = N'ReportSetup';
      DELETE FROM adm.RoleGroup WHERE AppId = <AppId> AND Name = N'Quản lý báo cáo' AND NOT EXISTS (SELECT 1 FROM adm.RoleController c WHERE c.AppId = <AppId> AND c.GroupId = adm.RoleGroup.Id);
      DELETE FROM adm.SchemaVersion WHERE Script = N'2026-12-28_sso-148_bao-cao-vao-thang-tach-quan-ly.sql'; ── */
