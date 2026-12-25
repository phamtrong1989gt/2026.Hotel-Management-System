/*
   2026-12-25 — sso-140 (PMS): HIỆN LẠI «Dashboard» ở menu, ngay dưới «Bàn làm việc» (dev: «hiện lại mục Dashboard dưới Bàn làm việc», 25/12/2026 — A-228).
       Từ sso-136 (22/12/2026) mục «Vận hành» bị ẩn cùng «Doanh thu» và «Khách», nên Dashboard của quản lý khách sạn (F-15-10 — màn ĐẦU của route operations-report) hết đường vào từ menu.
   Đổi đúng HAI thứ của phần mềm @AppCode:
     1. adm.RoleGroup      thêm nhóm «Dashboard» dưới vùng gốc «Nghiệp vụ», thứ tự 0 (trước «Lễ tân» thứ tự 1) — tìm theo (AppId, cha, tên); chưa có thì tạo, đã có thì giữ nguyên.
     2. adm.RoleController controller OperationsReport: chuyển sang nhóm đó · Name «Vận hành» → «Dashboard» · Icon → dashboard · [Order] → 1 · IsShow 0 → 1.
   Nhóm chỉ bọc MỘT mục nên menu hiện thẳng mục «Dashboard» (luật MenuTreeBuilder của lõi), đứng đầu vùng «Nghiệp vụ» = mục đầu tiên sau «Bàn làm việc»
       («Bàn làm việc» do lõi vẽ cố định ở đầu menu, không phải dòng CSDL — không chèn được mục nào lên trên chữ vùng «NGHIỆP VỤ»).
   KHÔNG đổi: RouterLink (operations-report), Description, hành động (Index · Detail · Export · Print), HashRole, quyền đã cấp. RevenueReport · GuestReport vẫn ẩn như sso-136.
       Năm báo cáo còn lại của trang (Sổ công nợ đang mở · Khách đến và đi · Báo cáo nhanh cuối ngày · Tồn kho · Kiểm soát nội bộ) vẫn là các tab cạnh Dashboard.

   ⛔ CHỈ CHẠY TRÊN CSDL CỦA MÁY CHỦ SSO, SAU sso-096 / sso-112 / sso-136. KHÔNG chạy trên CSDL của phần mềm PMS (Operational).
      Từ SQL không biết CSDL có phải của SSO không → BẮT BUỘC đặt @ConfirmDb = đúng tên CSDL SSO, nếu không dừng 52003.

   Nhóm: B (THÊM một nhóm menu + SỬA nhóm / tên / biểu tượng / thứ tự / cờ hiện của MỘT dòng controller — không đổi lược đồ, không xoá dòng, không đụng phân quyền).
   Chạy lặp an toàn: CÓ — nhóm đã có thì không thêm; controller chỉ sửa khi còn khác giá trị đích; lần hai không đổi gì.
   Giao dịch: MỘT giao dịch (XACT_ABORT ON). MẶC ĐỊNH @DryRun = 1: làm hết rồi ROLLBACK, in số dòng sẽ đổi — duyệt xong đặt 0.
   SAU KHI CHẠY THẬT: menu nạp lại sau khi cache quyền hết hạn (khoảng 60 giây) hoặc khởi động lại API SSO; PMS nhận qua đồng bộ SSO (chế độ Linked).

   MÃ LỖI (THROW): 52001 sai bảng mã · 52002 chạy nhầm CSDL · 52003 chưa xác nhận CSDL · 52181 không có phần mềm mã @AppCode · 52182 @AppCode là phần mềm SSO ·
                   52941 chưa có vùng gốc «Nghiệp vụ» đang hiện (chạy sso-096 trước) · 52942 chưa có controller OperationsReport (chạy sso-112 trước) ·
                   52943 adm.RoleDetail bị đổi (không được phép) · 52944 kiểm lại cuối: «Dashboard» không ra đúng MỘT mục đứng đầu vùng «Nghiệp vụ» (đã ROLLBACK).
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
DECLARE @RootName  nvarchar(400)  = N'Nghiệp vụ';        -- vùng gốc (sso-096, _plan/menu.md)
DECLARE @GrpName   nvarchar(400)  = N'Dashboard';        -- nhóm một mục ⇒ menu hiện thẳng mục
DECLARE @GrpIcon   nvarchar(100)  = N'dashboard';
DECLARE @GrpDesc   nvarchar(1000) = N'Nhóm một mục: Dashboard của quản lý khách sạn (F-15-10) — hiện thẳng, đứng đầu vùng Nghiệp vụ';
DECLARE @GrpOrder  int            = 0;                   -- trước «Lễ tân» (1)
DECLARE @CtlId     nvarchar(100)  = N'OperationsReport';
DECLARE @CtlName   nvarchar(200)  = N'Dashboard';
DECLARE @CtlIcon   nvarchar(100)  = N'dashboard';
DECLARE @CtlOrder  int            = 1;

DECLARE @RootId int = (SELECT MIN(Id) FROM adm.RoleGroup WHERE AppId = @AppId AND ParentId = 0 AND IsShow = 1 AND Name = @RootName COLLATE DATABASE_DEFAULT);
IF @RootId IS NULL
    THROW 52941, N'Phần mềm này chưa có vùng gốc «Nghiệp vụ» đang hiện — chạy 2026-11-29_sso-096_sap-xep-menu-pms.sql trước. Không có gì bị đổi.', 1;
IF NOT EXISTS (SELECT 1 FROM adm.RoleController WHERE AppId = @AppId AND Id = @CtlId COLLATE DATABASE_DEFAULT)
    THROW 52942, N'Phần mềm này chưa có controller OperationsReport — chạy 2026-12-01_sso-112_operations-report.sql trước. Không có gì bị đổi.', 1;

DECLARE @Now datetime2 = DATEADD(HOUR, 7, SYSUTCDATETIME());   -- giờ Việt Nam (cùng quy ước các script khác)
DECLARE @GrpId int, @nGrp int = 0, @nCtl int = 0, @DetailBefore int, @DetailAfter int;
PRINT N'CSDL: ' + DB_NAME() + CASE WHEN @DryRun = 1 THEN N'  [CHẠY THỬ — sẽ ROLLBACK]' ELSE N'  [CHẠY THẬT]' END;

SELECT @DetailBefore = COUNT(*) FROM adm.RoleDetail;

BEGIN TRAN;

-- ═══════════════ 1. Nhóm «Dashboard» dưới vùng «Nghiệp vụ» ═══════════════
INSERT adm.RoleGroup (Name, Icon, Description, [Order], IsShow, ParentId, AppId, CreatedDate, CreatedUser)
SELECT @GrpName, @GrpIcon, @GrpDesc, @GrpOrder, 1, @RootId, @AppId, @Now, @CreatedUser
WHERE NOT EXISTS (SELECT 1 FROM adm.RoleGroup x WHERE x.AppId = @AppId AND x.ParentId = @RootId AND x.Name = @GrpName COLLATE DATABASE_DEFAULT);
SET @nGrp = @@ROWCOUNT;
SELECT @GrpId = MIN(Id) FROM adm.RoleGroup WHERE AppId = @AppId AND ParentId = @RootId AND Name = @GrpName COLLATE DATABASE_DEFAULT;
PRINT N'1. adm.RoleGroup: thêm ' + CAST(@nGrp AS nvarchar(20)) + N' nhóm (Id nhóm «Dashboard» = ' + CAST(@GrpId AS nvarchar(20)) + N'; đã có thì giữ nguyên)';

-- ═══════════════ 2. Controller OperationsReport ═══════════════
UPDATE adm.RoleController SET GroupId = @GrpId, Name = @CtlName, Icon = @CtlIcon, [Order] = @CtlOrder, IsShow = 1
WHERE AppId = @AppId AND Id = @CtlId COLLATE DATABASE_DEFAULT
  AND (GroupId <> @GrpId OR Name <> @CtlName COLLATE DATABASE_DEFAULT OR ISNULL(Icon, N'') <> @CtlIcon COLLATE DATABASE_DEFAULT OR [Order] <> @CtlOrder OR IsShow <> 1);
SET @nCtl = @@ROWCOUNT;
PRINT N'2. adm.RoleController: sửa ' + CAST(@nCtl AS nvarchar(20)) + N' controller (OperationsReport → nhóm «Dashboard», hiện ở menu)';

-- ═══════════════ 3. Kiểm lại hình dạng cuối + chứng minh KHÔNG cấp quyền ═══════════════
SELECT @DetailAfter = COUNT(*) FROM adm.RoleDetail;
IF @DetailAfter <> @DetailBefore
    THROW 52943, N'adm.RoleDetail bị đổi — script này KHÔNG được cấp / thu quyền cho vai trò nào. Đã ROLLBACK.', 1;

-- Mục «Dashboard» phải ra thẳng (nhóm đang hiện, không nhóm con, đúng MỘT controller đang hiện = OperationsReport) và đứng ĐẦU vùng
-- (không nhóm con / controller đang hiện nào khác của vùng xếp trước nó: [Order] nhỏ hơn, hoặc bằng mà tên đứng trước).
IF NOT EXISTS (SELECT 1 FROM adm.RoleGroup g WHERE g.Id = @GrpId AND g.IsShow = 1)
   OR EXISTS (SELECT 1 FROM adm.RoleGroup g WHERE g.AppId = @AppId AND g.ParentId = @GrpId AND g.IsShow = 1)
   OR (SELECT COUNT(*) FROM adm.RoleController c WHERE c.AppId = @AppId AND c.GroupId = @GrpId AND c.IsShow = 1) <> 1
   OR NOT EXISTS (SELECT 1 FROM adm.RoleController c WHERE c.AppId = @AppId AND c.GroupId = @GrpId AND c.IsShow = 1 AND c.Id = @CtlId COLLATE DATABASE_DEFAULT)
   OR EXISTS (SELECT 1 FROM adm.RoleGroup g JOIN adm.RoleGroup me ON me.Id = @GrpId
              WHERE g.AppId = @AppId AND g.ParentId = @RootId AND g.IsShow = 1 AND g.Id <> @GrpId AND (g.[Order] < me.[Order] OR (g.[Order] = me.[Order] AND g.Name < me.Name)))
   OR EXISTS (SELECT 1 FROM adm.RoleController c JOIN adm.RoleGroup me ON me.Id = @GrpId
              WHERE c.AppId = @AppId AND c.GroupId = @RootId AND c.IsShow = 1 AND (c.[Order] < me.[Order] OR (c.[Order] = me.[Order] AND c.Name < me.Name)))
    THROW 52944, N'Kiểm lại cuối: «Dashboard» không ra đúng MỘT mục đứng đầu vùng «Nghiệp vụ» (nhóm «Dashboard» có sẵn bị ẩn / có nhóm con / có controller khác, hoặc có mục khác xếp trước) — xem adm.RoleGroup / adm.RoleController rồi sửa tay. Đã ROLLBACK, không có gì bị đổi.', 1;

-- Các mục cấp 1 của vùng «Nghiệp vụ» theo đúng thứ tự menu (nhóm một mục in tên controller của nó).
SELECT g.[Order], g.Id AS GroupId, CAST(g.Name AS nvarchar(40)) AS Nhom,
       (SELECT COUNT(*) FROM adm.RoleController c WHERE c.AppId = @AppId AND c.GroupId = g.Id AND c.IsShow = 1) AS SoMucHien
FROM adm.RoleGroup g WHERE g.AppId = @AppId AND g.ParentId = @RootId AND g.IsShow = 1 ORDER BY g.[Order], g.Name;
SELECT CAST(Id AS nvarchar(24)) AS Id, GroupId, CAST(Name AS nvarchar(24)) AS Name, [Order], IsShow, CAST(Icon AS nvarchar(16)) AS Icon, CAST(RouterLink AS nvarchar(24)) AS RouterLink
FROM adm.RoleController WHERE AppId = @AppId AND Id IN (N'ReportCenter', N'RevenueReport', N'OperationsReport', N'GuestReport', N'ReportSetup') ORDER BY GroupId, [Order];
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
    WHERE Script = N'2026-12-25_sso-140_dashboard-menu-duoi-ban-lam-viec.sql';
    IF @@ROWCOUNT = 0
        INSERT INTO adm.SchemaVersion (Script, AppVersion, AppliedAt, LastAppliedAt)
        VALUES (N'2026-12-25_sso-140_dashboard-menu-duoi-ban-lam-viec.sql', @AppVersion, DATEADD(HOUR, 7, SYSUTCDATETIME()), DATEADD(HOUR, 7, SYSUTCDATETIME()));
END

/* ── Rollback (KHÔNG tự chạy; chỉ khi dev duyệt — trả về trạng thái sau sso-136; thay <AppId> bằng adm.App.Id của @AppCode, <Id nhóm Báo cáo> = nhóm «Báo cáo» dưới vùng «Nghiệp vụ»):
      UPDATE adm.RoleController SET GroupId = <Id nhóm Báo cáo>, Name = N'Vận hành', Icon = N'fact_check', [Order] = 2, IsShow = 0 WHERE AppId = <AppId> AND Id = N'OperationsReport';
      DELETE FROM adm.RoleGroup WHERE AppId = <AppId> AND Name = N'Dashboard' AND NOT EXISTS (SELECT 1 FROM adm.RoleController c WHERE c.AppId = <AppId> AND c.GroupId = adm.RoleGroup.Id);
      DELETE FROM adm.SchemaVersion WHERE Script = N'2026-12-25_sso-140_dashboard-menu-duoi-ban-lam-viec.sql'; ── */
