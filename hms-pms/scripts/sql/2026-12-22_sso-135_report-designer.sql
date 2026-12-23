/*
   2026-12-22 — sso-135 (PMS): đăng ký chức năng «Thiết kế mẫu in» (controller ReportDesigner, 3 hành động) của module «Báo cáo» (lõi PTCore.Modules.ReportCenter, D-CORE-205 đợt 4 · 4.2 / 4.3 — mẫu in và bản riêng của khách sạn).
       ReportDesigner — Index «Xem mẫu in, vị trí in và lịch sử bản riêng» · Edit «Thiết kế và lưu nháp bản riêng của mẫu in» · Publish «Phát hành, dừng dùng, khôi phục bản riêng và gán mẫu cho vị trí in»
       Controller ẨN (IsShow = 0, RouterLink rỗng): KHÔNG có trang riêng ở menu — hộp «Thiết kế mẫu» mở bằng nút «Thiết kế mẫu» ở màn «Quản lý báo cáo» (ReportSetup).
   Nguồn quyền: src/Core/Modules/PTCore.Modules.ReportCenter/Controllers (ReportDesignerController; bảng quyền khoá bằng test ReportCenterControllersPermissionTests). Thiết kế: src/Core/_session/backlog/report-platform.md mục 4.2 / 4.3.
   Ba hành động tách theo mức rủi ro: Index chỉ XEM; Edit là mở trình thiết kế + Lưu nháp (CHƯA ảnh hưởng bản in — bản nháp không bao giờ được in); Publish là bước làm bản riêng có hiệu lực cho cả khách sạn (bản in thật đổi theo) — chỉ giao cho người chịu trách nhiệm mẫu in.
   ⚠ KHÔNG cấp cho vai trò nào ở script này. Cấp ở màn Vai trò của SSO (chọn phần mềm = hms) khi dev nói; ba quyền độc lập — Edit đòi kèm Index để thấy danh sách (màn tự ẩn nút khi thiếu quyền, máy chủ kiểm lại từng gọi).
   ⚠ Tính năng chỉ chạy khi đã: (1) chạy src/Core/scripts/sql/2026-12-22_report-layout.sql trên CSDL nghiệp vụ của PMS (hai bảng adm.ReportLayout, adm.ReportPrintAssignment); (2) bật Report Service với ReportService__Designer__Enabled = true; (3) FE khai provideReportCenter({ designer }).
       Thiếu một trong ba ⇒ nút «Thiết kế mẫu» báo lỗi gọn / không có; in vẫn dùng mẫu gốc (không ảnh hưởng người in).
   Khuôn: cùng bản sso-134.

   ⛔ CHỈ CHẠY TRÊN CSDL CỦA MÁY CHỦ SSO ĐÃ chạy 2026-10-28_sso-001_app-and-appid.sql (có adm.App + dòng 'sso' + cột AppId). KHÔNG chạy trên CSDL của phần mềm PMS (Operational).
      Từ SQL không biết CSDL có phải của SSO không → BẮT BUỘC đặt @ConfirmDb = đúng tên CSDL SSO, nếu không dừng 52003.

   CHẠY (sqlcmd, BẮT BUỘC -f 65001): sửa @ConfirmDb; để @DryRun = 1 chạy thử (làm hết rồi ROLLBACK), duyệt xong đặt 0 chạy thật. Chạy lại nhiều lần an toàn (chỉ thêm dòng thiếu).

   SAU KHI CHẠY THẬT: SSO nạp lại cache quyền / menu (khởi động lại API SSO hoặc chờ cache hết hạn); CẤP quyền cho vai trò ở màn Vai trò của SSO (chọn phần mềm = hms) khi dev nói.

   MÃ LỖI (THROW): như sso-110 — 52001 sai bảng mã · 52002 chạy nhầm CSDL · 52003 chưa xác nhận CSDL · 52181 … 52188.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
IF UNICODE(N'ồ') <> 7891 THROW 52001, N'Sai bang ma: chay lai bang sqlcmd -f 65001 -i <file>', 1;
IF OBJECT_ID(N'adm.App', N'U') IS NULL OR OBJECT_ID(N'adm.RoleGroup', N'U') IS NULL OR OBJECT_ID(N'adm.RoleController', N'U') IS NULL OR OBJECT_ID(N'adm.RoleAction', N'U') IS NULL
    OR OBJECT_ID(N'adm.RoleDetail', N'U') IS NULL OR COL_LENGTH(N'adm.RoleGroup', N'AppId') IS NULL OR COL_LENGTH(N'adm.RoleController', N'AppId') IS NULL OR COL_LENGTH(N'adm.RoleAction', N'AppId') IS NULL
    THROW 52002, N'Chạy nhầm CSDL hoặc thiếu script nền: không có adm.App / adm.RoleGroup / adm.RoleController / adm.RoleAction / adm.RoleDetail hoặc cột AppId — script này chỉ chạy trên CSDL SSO ĐÃ chạy 2026-10-28_sso-001_app-and-appid.sql. Không có gì bị đổi.', 1;
IF NOT EXISTS (SELECT 1 FROM adm.App WHERE Id = 1 AND Code = N'sso')
    THROW 52002, N'adm.App chưa có dòng Id = 1, Code = ''sso'' (script sso-001 chưa chạy xong?) — không phải CSDL SSO hợp lệ. Không có gì bị đổi.', 1;

-- ⚠ BẮT BUỘC SỬA: đặt đúng tên CSDL SSO. Để trống / sai tên → dừng, không đổi gì. KHÔNG đặt tên CSDL của phần mềm đứng một mình / liên kết.
DECLARE @ConfirmDb              sysname       = N'';
DECLARE @DryRun                 bit           = 1;                  -- MẶC ĐỊNH 1 = chạy thử (làm hết rồi ROLLBACK, in số dòng sẽ thêm) · duyệt xong đặt 0 = chạy thật (COMMIT)
DECLARE @AppCode                nvarchar(64)  = N'hms';    -- adm.App.Code của phần mềm cần đăng ký chức năng (= app.yaml sso_code, bất biến). Máy kiểm R84 (RA3) đọc dòng DECLARE này để biết script thuộc phần mềm nào — GIỮ đúng dạng `DECLARE @AppCode nvarchar(64) = N'<mã>'`.
DECLARE @AppVersion             nvarchar(20)  = N'0.1.0'; -- ghi sổ adm.SchemaVersion — sửa theo bản phát hành của dự án
DECLARE @CreatedUser            int           = 0;                  -- Id ghi vào cột CreatedUser (0 = hệ thống / script, cùng dòng seed adm.App)

IF @ConfirmDb = N'' OR DB_NAME() <> @ConfirmDb
    THROW 52003, N'CHƯA XÁC NHẬN CSDL: sửa dòng khai báo @ConfirmDb = đúng tên CSDL SSO (đang kết nối CSDL khác hoặc để trống). Script này đăng ký chức năng của một phần mềm — CHỈ dành cho CSDL của máy chủ SSO. Không có gì bị đổi.', 1;

DECLARE @AppId int, @AppType int, @AppActive bit;
SELECT @AppId = Id, @AppType = [Type], @AppActive = IsActive FROM adm.App WHERE Code = @AppCode;
IF @AppId IS NULL
    THROW 52181, N'Không có phần mềm nào mang mã @AppCode trong adm.App — tạo phần mềm ở màn Danh mục phần mềm (hoặc kiểm lại @AppCode) rồi chạy lại. Không có gì bị đổi.', 1;
IF @AppId = 1 OR @AppType = 1
    THROW 52182, N'@AppCode trỏ tới phần mềm máy chủ SSO (Type = Sso) — script này chỉ đăng ký chức năng của phần mềm NGHIỆP VỤ. Không có gì bị đổi.', 1;

-- ═══════════════ KHAI BÁO DỮ LIỆU (chưa đụng CSDL) ═══════════════
-- Nhóm menu: GKey duy nhất trong script; ParentKey NULL = vùng gốc. Nhóm đã có (cùng AppId + cha + tên) thì GIỮ NGUYÊN, không ghi đè Order / Icon / Description.
--   Hàng:  ('KEY', NULL | 'KEYCHA', N'Tên', N'icon', N'Mô tả', thứ tự, 0)      (cột cuối IsSystem: giữ 0 — khuôn này không dùng)
DECLARE @Grp TABLE (GKey varchar(30) COLLATE DATABASE_DEFAULT NOT NULL PRIMARY KEY, ParentKey varchar(30) COLLATE DATABASE_DEFAULT NULL, Name nvarchar(400) COLLATE DATABASE_DEFAULT NOT NULL,
                    Icon nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL, Description nvarchar(1000) COLLATE DATABASE_DEFAULT NOT NULL, [Order] int NOT NULL, IsSystem bit NOT NULL, Id int NULL);
INSERT @Grp (GKey, ParentKey, Name, Icon, Description, [Order], IsSystem) VALUES
    ('NGHIEPVU', NULL, N'Nghiệp vụ', N'work', N'Vùng menu gốc: các màn nghiệp vụ hằng ngày của khách sạn', 1, 0),
    ('BAOCAO', 'NGHIEPVU', N'Báo cáo', N'assessment', N'Nhóm: báo cáo kinh doanh của khách sạn (MOD-15)', 6, 0);

-- Controller (mục menu): Id = RoleController.Id = tên controller; RouterLink = route FE (rỗng nếu không có trang web).
--   Hàng:  (N'Controller', 'KEYNHOM', N'Tên menu', N'Mô tả', thứ tự, N'icon', N'route-fe', 0, 1)
--   Giá trị CUỐI = IsShow (UNRELEASED 2026-11-23, _pending `sso-register-functions-cung-isshow-1…`): 1 = hiện ở menu SSO (thường); 0 = controller ẨN — khối nằm trong hộp của màn khác hoặc mở từ menu ⋮, không có menu riêng
--   (vd RoomConnection / RoomAdvancedNote / RoomBlock của PMS: RouterLink để rỗng). Chỉ chọn 0 khi spec / prep-prompt nói rõ controller không có màn riêng.
DECLARE @Ctl TABLE (Id nvarchar(450) COLLATE DATABASE_DEFAULT NOT NULL PRIMARY KEY, GKey varchar(30) COLLATE DATABASE_DEFAULT NOT NULL, Name nvarchar(200) COLLATE DATABASE_DEFAULT NOT NULL,
                    Description nvarchar(1000) COLLATE DATABASE_DEFAULT NOT NULL, [Order] int NOT NULL, Icon nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL, RouterLink nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL, IsSystem bit NOT NULL, IsShow bit NOT NULL DEFAULT 1);
INSERT @Ctl (Id, GKey, Name, Description, [Order], Icon, RouterLink, IsSystem, IsShow) VALUES
    (N'ReportDesigner', 'BAOCAO', N'Thiết kế mẫu in', N'Xem / thiết kế / phát hành bản riêng của mẫu in và gán mẫu cho vị trí in của khách sạn đang chọn; mở từ màn «Quản lý báo cáo»', 11, N'design_services', N'', 0, 0);

-- Hành động: (ControllerId, ActionName, Tên hiển thị, Thứ tự, IsShow). HashRole là cột TÍNH: MD5 của chữ thường "controller/action", băm ASCII (varchar, KHÔNG nvarchar/UTF-16) = UtilityFunction.Md5Hash của mã.
-- MỘT nơi duy nhất tính băm: bước kiểm mẫu, kiểm trùng, thêm dòng và kiểm lại cuối đều dùng cột này.
--   Hàng:  (N'Controller', N'Action', N'Tên hiển thị', thứ tự, 1)      — quyền nhạy cảm (Emergency*…) vẫn chỉ ĐĂNG KÝ ở đây; cấp cho vai trò là việc của quản trị viên ở màn Vai trò.
DECLARE @Act TABLE (ControllerId nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL, ActionName nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL, Name nvarchar(200) COLLATE DATABASE_DEFAULT NOT NULL,
                    [Order] int NOT NULL, IsShow bit NOT NULL,
                    HashRole AS LOWER(CONVERT(varchar(32), HASHBYTES('MD5', CONVERT(varchar(600), LOWER(ControllerId + N'/' + ActionName))), 2)),
                    PRIMARY KEY (ControllerId, ActionName));
INSERT @Act (ControllerId, ActionName, Name, [Order], IsShow) VALUES
    (N'ReportDesigner', N'Index', N'Xem mẫu in, vị trí in và lịch sử bản riêng', 1, 1),
    (N'ReportDesigner', N'Edit', N'Thiết kế và lưu nháp bản riêng của mẫu in', 2, 1),
    (N'ReportDesigner', N'Publish', N'Phát hành, dừng dùng, khôi phục bản riêng và gán mẫu cho vị trí in', 3, 1);

DECLARE @NCtl int = (SELECT COUNT(*) FROM @Ctl);
DECLARE @NAct int = (SELECT COUNT(*) FROM @Act a WHERE EXISTS (SELECT 1 FROM @Ctl c WHERE c.Id = a.ControllerId));

-- ═══════════════ 0. KIỂM TRƯỚC KHI ĐỔI ═══════════════
-- 0a. Công thức băm khớp mã: ba cặp mẫu cố định đối chiếu hằng số tính NGOÀI SQL (Node: MD5 của chữ thường "controller/action"; VmsAppPermissions.Hash("Login") của mã C# cho cùng giá trị).
--     Tính trực tiếp từ chuỗi mẫu bằng CÙNG công thức của cột tính @Act.HashRole — không phụ thuộc dữ liệu của script này.
DECLARE @HashOk int;
SELECT @HashOk = COUNT(*) FROM (VALUES
        (N'VmsApp',        N'Login', '7ad9b309fdfd07521ad0f29a632b438c'),
        (N'PlaceNational', N'Live',  '715a3ce49dff33ccd17307a74dcbe4e4'),
        (N'SystemConfig',  N'Index', '17bacab3b66e09a222171b0dc9cbf87b')) p (c, a, h)
    WHERE LOWER(CONVERT(varchar(32), HASHBYTES('MD5', CONVERT(varchar(600), LOWER(p.c + N'/' + p.a))), 2)) = p.h;
IF @HashOk <> 3
    THROW 52183, N'Công thức băm HashRole trong script KHÔNG khớp băm mã tính (ba cặp mẫu VmsApp/Login · PlaceNational/Live · SystemConfig/Index) — sai bảng mã hoặc công thức bị sửa. Không có gì bị đổi.', 1;

-- 0b. Dòng đã có cùng (controller, action) nhưng HashRole khác → bộ lọc quyền sẽ không bao giờ khớp: dừng, in danh sách, KHÔNG tự sửa.
IF EXISTS (SELECT 1 FROM @Act a JOIN @Ctl s ON s.Id = a.ControllerId
           JOIN adm.RoleAction x ON x.AppId = @AppId AND x.ControllerId = a.ControllerId AND x.ActionName = a.ActionName WHERE ISNULL(x.HashRole, N'') <> a.HashRole COLLATE DATABASE_DEFAULT)
BEGIN
    SELECT N'HashRole lệch công thức MD5(chữ thường controller/action)' AS CanhBao, x.Id, x.ControllerId, x.ActionName, x.HashRole AS HashDangCo, a.HashRole AS HashKyVong
    FROM @Act a JOIN @Ctl s ON s.Id = a.ControllerId JOIN adm.RoleAction x ON x.AppId = @AppId AND x.ControllerId = a.ControllerId AND x.ActionName = a.ActionName
    WHERE ISNULL(x.HashRole, N'') <> a.HashRole COLLATE DATABASE_DEFAULT;
    THROW 52184, N'Có dòng adm.RoleAction đã tồn tại nhưng HashRole khác công thức MD5(chữ thường "controller/action") (xem danh sách vừa in) — sửa tay rồi chạy lại. Không có gì bị đổi.', 1;
END

-- 0c. HashRole của dòng sắp thêm trùng một cặp KHÁC đã có trong cùng phần mềm (chỉ mục duy nhất (AppId, HashRole)).
IF EXISTS (SELECT 1 FROM @Act a JOIN @Ctl s ON s.Id = a.ControllerId
           JOIN adm.RoleAction x ON x.AppId = @AppId AND x.HashRole = a.HashRole COLLATE DATABASE_DEFAULT AND (x.ControllerId <> a.ControllerId OR x.ActionName <> a.ActionName))
BEGIN
    SELECT N'HashRole trùng một cặp khác' AS CanhBao, x.Id, x.ControllerId AS DangCo_Controller, x.ActionName AS DangCo_Action, a.ControllerId AS Moi_Controller, a.ActionName AS Moi_Action
    FROM @Act a JOIN @Ctl s ON s.Id = a.ControllerId JOIN adm.RoleAction x ON x.AppId = @AppId AND x.HashRole = a.HashRole COLLATE DATABASE_DEFAULT AND (x.ControllerId <> a.ControllerId OR x.ActionName <> a.ActionName);
    THROW 52185, N'HashRole của một hành động sắp thêm trùng một cặp (controller, action) khác đã có trong cùng phần mềm (xem danh sách vừa in). Không có gì bị đổi.', 1;
END

-- 0d. Mã riêng của phần mềm KHÔNG được trùng mã nhóm Core (AppId = 0) — thiết kế mục 6 (cùng luật sso-012: 52010).
IF EXISTS (SELECT 1 FROM adm.RoleController c JOIN @Ctl s ON s.Id = c.Id COLLATE DATABASE_DEFAULT WHERE c.AppId = 0)
    THROW 52186, N'Nhóm Core (AppId = 0) đã có controller cùng mã với một chức năng sắp đăng ký — mã riêng của phần mềm không được trùng mã nhóm Core. Không có gì bị đổi.', 1;

DECLARE @Now datetime2 = DATEADD(HOUR, 7, SYSUTCDATETIME());   -- giờ Việt Nam (cùng quy ước các script khác)
DECLARE @n int, @nGrp int = 0, @nCtlAdded int = 0, @nActAdded int = 0, @DetailBefore int, @DetailAfter int;
PRINT N'CSDL: ' + DB_NAME() + CASE WHEN @DryRun = 1 THEN N'  [CHẠY THỬ — sẽ ROLLBACK]' ELSE N'  [CHẠY THẬT]' END;
PRINT N'Phần mềm: ' + @AppCode + N' (adm.App.Id = ' + CAST(@AppId AS nvarchar(20)) + CASE WHEN @AppActive = 0 THEN N', ĐANG TẮT' ELSE N'' END + N') · phạm vi: ' + CAST(@NCtl AS nvarchar(20)) + N' controller, ' + CAST(@NAct AS nvarchar(20)) + N' hành động';

SELECT @DetailBefore = COUNT(*) FROM adm.RoleDetail;

BEGIN TRAN;

-- ═══════════════ 1. Nhóm menu ═══════════════
-- 1a. Vùng gốc (ParentId = 0): tìm theo (AppId, tên); chưa có thì tạo; ghi lại Id.
INSERT adm.RoleGroup (Name, Icon, Description, [Order], IsShow, ParentId, AppId, CreatedDate, CreatedUser)
SELECT g.Name, g.Icon, g.Description, g.[Order], 1, 0, @AppId, @Now, @CreatedUser
FROM @Grp g
WHERE g.ParentKey IS NULL
  AND NOT EXISTS (SELECT 1 FROM adm.RoleGroup x WHERE x.AppId = @AppId AND x.ParentId = 0 AND x.Name = g.Name COLLATE DATABASE_DEFAULT);
SET @n = @@ROWCOUNT; SET @nGrp += @n;
UPDATE g SET g.Id = (SELECT MIN(x.Id) FROM adm.RoleGroup x WHERE x.AppId = @AppId AND x.ParentId = 0 AND x.Name = g.Name COLLATE DATABASE_DEFAULT)
FROM @Grp g WHERE g.ParentKey IS NULL;
-- 1b. Nhóm con: cha đã có Id (bước 1a); tìm theo (AppId, cha, tên); chưa có thì tạo.
INSERT adm.RoleGroup (Name, Icon, Description, [Order], IsShow, ParentId, AppId, CreatedDate, CreatedUser)
SELECT g.Name, g.Icon, g.Description, g.[Order], 1, p.Id, @AppId, @Now, @CreatedUser
FROM @Grp g JOIN @Grp p ON p.GKey = g.ParentKey
WHERE g.ParentKey IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM adm.RoleGroup x WHERE x.AppId = @AppId AND x.ParentId = p.Id AND x.Name = g.Name COLLATE DATABASE_DEFAULT);
SET @n = @@ROWCOUNT; SET @nGrp += @n;
UPDATE g SET g.Id = (SELECT MIN(x.Id) FROM adm.RoleGroup x WHERE x.AppId = @AppId AND x.ParentId = p.Id AND x.Name = g.Name COLLATE DATABASE_DEFAULT)
FROM @Grp g JOIN @Grp p ON p.GKey = g.ParentKey WHERE g.ParentKey IS NOT NULL;
PRINT N'1. adm.RoleGroup: thêm ' + CAST(@nGrp AS nvarchar(20)) + N' nhóm (nhóm đã có thì giữ nguyên tên / thứ tự / biểu tượng)';

-- ═══════════════ 2. Controller ═══════════════
INSERT adm.RoleController (Id, AppId, GroupId, Name, Description, [Order], IsShow, Href, Icon, RouterLink, CreatedUser, CreatedDate)
SELECT c.Id, @AppId, g.Id, c.Name, c.Description, c.[Order], c.IsShow, N'', c.Icon, c.RouterLink, @CreatedUser, @Now
FROM @Ctl c JOIN @Grp g ON g.GKey = c.GKey
WHERE g.Id IS NOT NULL AND NOT EXISTS (SELECT 1 FROM adm.RoleController x WHERE x.AppId = @AppId AND x.Id = c.Id COLLATE DATABASE_DEFAULT);
SET @nCtlAdded = @@ROWCOUNT;
PRINT N'2. adm.RoleController: thêm ' + CAST(@nCtlAdded AS nvarchar(20)) + N' / ' + CAST(@NCtl AS nvarchar(20)) + N' controller (đã có thì giữ nguyên tên / nhóm / thứ tự)';

-- ═══════════════ 3. Hành động ═══════════════
IF @DryRun = 1
    SELECT CAST(N'SẼ THÊM hành động' AS nvarchar(20)) AS ChuThich, CAST(a.ControllerId AS nvarchar(24)) AS ControllerId, CAST(a.ActionName AS nvarchar(24)) AS ActionName, a.HashRole
    FROM @Act a JOIN @Ctl s ON s.Id = a.ControllerId
    WHERE NOT EXISTS (SELECT 1 FROM adm.RoleAction x WHERE x.AppId = @AppId AND x.ControllerId = a.ControllerId COLLATE DATABASE_DEFAULT AND x.ActionName = a.ActionName COLLATE DATABASE_DEFAULT)
    ORDER BY a.ControllerId, a.[Order];
INSERT adm.RoleAction (ControllerId, AppId, Name, ActionName, Description, [Order], IsShow, HashRole)
SELECT a.ControllerId, @AppId, a.Name, a.ActionName, N'', a.[Order], a.IsShow, a.HashRole
FROM @Act a JOIN @Ctl s ON s.Id = a.ControllerId
WHERE EXISTS (SELECT 1 FROM adm.RoleController c WHERE c.AppId = @AppId AND c.Id = a.ControllerId COLLATE DATABASE_DEFAULT)
  AND NOT EXISTS (SELECT 1 FROM adm.RoleAction x WHERE x.AppId = @AppId AND x.ControllerId = a.ControllerId COLLATE DATABASE_DEFAULT AND x.ActionName = a.ActionName COLLATE DATABASE_DEFAULT);
SET @nActAdded = @@ROWCOUNT;
PRINT N'3. adm.RoleAction: thêm ' + CAST(@nActAdded AS nvarchar(20)) + N' / ' + CAST(@NAct AS nvarchar(20)) + N' hành động (đã có thì giữ nguyên)';

-- ═══════════════ 4. Kiểm lại hình dạng cuối + chứng minh KHÔNG cấp quyền ═══════════════
SELECT @n = COUNT(*) FROM @Act a JOIN @Ctl s ON s.Id = a.ControllerId
WHERE NOT EXISTS (SELECT 1 FROM adm.RoleAction x WHERE x.AppId = @AppId AND x.ControllerId = a.ControllerId COLLATE DATABASE_DEFAULT AND x.ActionName = a.ActionName COLLATE DATABASE_DEFAULT AND x.HashRole = a.HashRole COLLATE DATABASE_DEFAULT);
IF @n > 0
    THROW 52187, N'Kiểm lại cuối: còn hành động khai báo thiếu hoặc HashRole sai sau khi thêm (controller chưa tạo được? nhóm menu thiếu?). Đã ROLLBACK, không có gì bị đổi.', 1;
SELECT @DetailAfter = COUNT(*) FROM adm.RoleDetail;
IF @DetailAfter <> @DetailBefore
    THROW 52188, N'adm.RoleDetail bị đổi — script này KHÔNG được cấp / thu quyền cho vai trò nào. Đã ROLLBACK.', 1;
PRINT N'4. Kiểm lại: đủ ' + CAST(@NAct AS nvarchar(20)) + N' hành động, băm đúng; adm.RoleDetail không đổi (' + CAST(@DetailAfter AS nvarchar(20)) + N' dòng) — script KHÔNG cấp quyền cho vai trò nào.';

PRINT N'TỔNG: nhóm +' + CAST(@nGrp AS nvarchar(20)) + N' · controller +' + CAST(@nCtlAdded AS nvarchar(20)) + N' · hành động +' + CAST(@nActAdded AS nvarchar(20)) + N' · cấp quyền 0';

IF @DryRun = 1
BEGIN
    ROLLBACK TRAN;
    PRINT N'>>> CHẠY THỬ (@DryRun = 1): đã ROLLBACK, CSDL KHÔNG đổi. Duyệt các dòng trên rồi đặt @DryRun = 0 để chạy thật.';
END
ELSE
BEGIN
    COMMIT TRAN;
    PRINT N'>>> ĐÃ CHẠY THẬT (COMMIT): đã đăng ký chức năng của phần mềm ' + @AppCode + N'. Khởi động lại API SSO để nạp lại quyền / menu. Cấp quyền cho vai trò: trong màn Vai trò (chọn phần mềm = ' + @AppCode + N').';
END

-- ── Ghi sổ (README mục 7) — NGOÀI giao dịch; chỉ khi chạy thật; thời gian = giờ Việt Nam ──
IF @DryRun = 0 AND OBJECT_ID(N'adm.SchemaVersion', N'U') IS NOT NULL
BEGIN
    UPDATE adm.SchemaVersion SET LastAppliedAt = DATEADD(HOUR, 7, SYSUTCDATETIME()), RunCount = RunCount + 1, AppliedBy = SUSER_SNAME(), HostName = HOST_NAME()
    WHERE Script = N'2026-12-22_sso-135_report-designer.sql';
    IF @@ROWCOUNT = 0
        INSERT INTO adm.SchemaVersion (Script, AppVersion, AppliedAt, LastAppliedAt)
        VALUES (N'2026-12-22_sso-135_report-designer.sql', @AppVersion, DATEADD(HOUR, 7, SYSUTCDATETIME()), DATEADD(HOUR, 7, SYSUTCDATETIME()));
END

/* ── Rollback (KHÔNG tự chạy; chỉ khi dev duyệt — gỡ ĐÚNG ba hành động của ReportDesigner nếu chưa cấp cho vai trò nào; thay <AppId> bằng adm.App.Id của @AppCode) ──
   BEGIN TRAN;
     SELECT d.RoleId, a.ControllerId, a.ActionName FROM adm.RoleDetail d JOIN adm.RoleAction a ON a.Id = d.ActionId
     WHERE a.AppId = <AppId> AND a.ControllerId = N'ReportDesigner';   -- có dòng thì KHÔNG xoá (thu quyền ở màn Vai trò trước)
     DELETE FROM adm.RoleAction WHERE AppId = <AppId> AND ControllerId = N'ReportDesigner' AND Id NOT IN (SELECT ActionId FROM adm.RoleDetail);
     DELETE FROM adm.RoleController WHERE AppId = <AppId> AND Id = N'ReportDesigner' AND NOT EXISTS (SELECT 1 FROM adm.RoleAction a WHERE a.AppId = <AppId> AND a.ControllerId = adm.RoleController.Id);
     DELETE FROM adm.SchemaVersion WHERE Script = N'2026-12-22_sso-135_report-designer.sql';
   COMMIT TRAN; */
