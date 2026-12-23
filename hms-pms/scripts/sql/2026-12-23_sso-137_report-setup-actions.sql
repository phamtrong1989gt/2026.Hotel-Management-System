/*
   2026-12-23 — sso-137 (PMS): GỘP quyền «Soạn báo cáo» + «Thiết kế mẫu in» vào «Quản lý báo cáo» — BƯỚC 1 (THÊM + SAO QUYỀN; chưa gỡ gì).
       Lõi (dev chốt 2026-12-23, «làm theo phương án đề xuất»): hai mã chức năng ẨN ReportAuthor và ReportDesigner BỎ; quyền của chúng là HÀNH ĐỘNG của chính ReportSetup («Quản lý báo cáo»).
       Script này ĐĂNG KÝ bốn hành động mới của ReportSetup rồi SAO quyền đã cấp từ mã cũ sang (không cấp cho ai chưa từng có quyền tương đương):
           ReportSetup/Author         «Soạn báo cáo bằng truy vấn: tạo, sửa nháp, kiểm, chạy thử trên dữ liệu thật, thư viện ô lọc»   ← vai trò có ĐỦ ReportAuthor/Add + Edit + Preview
           ReportSetup/AuthorPublish  «Phát hành báo cáo tự tạo»                                                                       ← ReportAuthor/Publish
           ReportSetup/Design         «Thiết kế và lưu nháp bản riêng của mẫu in»                                                       ← ReportDesigner/Edit
           ReportSetup/DesignPublish  «Phát hành, dừng dùng, khôi phục bản riêng và gán mẫu cho vị trí in»                              ← ReportDesigner/Publish
           ReportSetup/Index (có sẵn: «Xem cấu hình báo cáo», nay gồm cả xem truy vấn, mẫu in, lịch sử)                                 ← ReportAuthor/Index hoặc ReportDesigner/Index
       Hành động cũ và quyền cũ GIỮ NGUYÊN ở bước này ⇒ bản lõi CŨ vẫn chạy bình thường (bản lõi MỚI đọc mã ReportSetup). Gỡ mã cũ = script sso-138, chạy SAU khi bản lõi mới đã chạy ổn.
   Nguồn quyền: src/Core/Modules/PTCore.Modules.ReportCenter/Controllers (ReportAuthorController · ReportDesignerController — mọi endpoint khai [AuthorizePermission("<hành động>", "ReportSetup")]; bảng quyền khoá bằng test lõi ReportCenterControllersPermissionTests).
   ⚠ «Author» gộp ba quyền cũ Add + Edit + Preview (người soạn được thì cũng chạy thử) — vì vậy chỉ vai trò có ĐỦ ba quyền cũ mới được sao; vai trò chỉ có MỘT HAI trong ba bị liệt kê để quản trị quyết, KHÔNG tự cấp.
   ⚠ Quyền chạy truy vấn thật chỉ giao cho quản trị hệ thống (như trước).

   ⛔ CHỈ CHẠY TRÊN CSDL CỦA MÁY CHỦ SSO, SAU sso-133 / 134 / 135 (cần controller ReportSetup + hai mã cũ). KHÔNG chạy trên CSDL của phần mềm PMS (Operational).
      Từ SQL không biết CSDL có phải của SSO không → BẮT BUỘC đặt @ConfirmDb = đúng tên CSDL SSO, nếu không dừng 52003.

   CHẠY (sqlcmd, BẮT BUỘC -f 65001): sửa @ConfirmDb; để @DryRun = 1 chạy thử (làm hết rồi ROLLBACK), duyệt xong đặt 0 chạy thật. Chạy lại nhiều lần an toàn (chỉ thêm dòng thiếu).
   Sao lưu COPY_ONLY sang tên tệp MỚI trước khi chạy thật (script ghi adm.RoleAction + adm.RoleDetail).
   SAU KHI CHẠY THẬT: SSO nạp lại cache quyền (≤ 60 giây hoặc khởi động lại API SSO).

   MÃ LỖI (THROW): 52001 sai bảng mã · 52002 chạy nhầm CSDL · 52003 chưa xác nhận CSDL · 52181 không có phần mềm mã @AppCode · 52182 @AppCode là phần mềm SSO ·
                   52183 công thức băm sai · 52184 HashRole lệch · 52185 HashRole trùng cặp khác · 52187 hành động thiếu sau khi thêm · 52193 thiếu controller ReportSetup (chạy sso-133 trước) ·
                   52194 quyền mới cấp cho vai trò KHÔNG có quyền cũ tương đương · 52195 adm.RoleDetail đổi ngoài số dòng sao quyền · 52196 quyền cũ bị đổi.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
IF UNICODE(N'ồ') <> 7891 THROW 52001, N'Sai bang ma: chay lai bang sqlcmd -f 65001 -i <file>', 1;
IF OBJECT_ID(N'adm.App', N'U') IS NULL OR OBJECT_ID(N'adm.RoleController', N'U') IS NULL OR OBJECT_ID(N'adm.RoleAction', N'U') IS NULL
    OR OBJECT_ID(N'adm.RoleDetail', N'U') IS NULL OR COL_LENGTH(N'adm.RoleController', N'AppId') IS NULL OR COL_LENGTH(N'adm.RoleAction', N'AppId') IS NULL
    THROW 52002, N'Chạy nhầm CSDL hoặc thiếu script nền: không có adm.App / adm.RoleController / adm.RoleAction / adm.RoleDetail hoặc cột AppId — script này chỉ chạy trên CSDL SSO ĐÃ chạy 2026-10-28_sso-001_app-and-appid.sql. Không có gì bị đổi.', 1;
IF NOT EXISTS (SELECT 1 FROM adm.App WHERE Id = 1 AND Code = N'sso')
    THROW 52002, N'adm.App chưa có dòng Id = 1, Code = ''sso'' (script sso-001 chưa chạy xong?) — không phải CSDL SSO hợp lệ. Không có gì bị đổi.', 1;

-- ⚠ BẮT BUỘC SỬA: đặt đúng tên CSDL SSO. Để trống / sai tên → dừng, không đổi gì. KHÔNG đặt tên CSDL của phần mềm đứng một mình / liên kết.
DECLARE @ConfirmDb              sysname       = N'';
DECLARE @DryRun                 bit           = 1;                  -- MẶC ĐỊNH 1 = chạy thử (làm hết rồi ROLLBACK, in số dòng sẽ thêm) · duyệt xong đặt 0 = chạy thật (COMMIT)
DECLARE @AppCode                nvarchar(64)  = N'hms';    -- adm.App.Code của phần mềm cần đăng ký chức năng (= app.yaml sso_code, bất biến). Máy kiểm R84 (RA3) đọc dòng DECLARE này — GIỮ đúng dạng `DECLARE @AppCode nvarchar(64) = N'<mã>'`.
DECLARE @AppVersion             nvarchar(20)  = N'0.1.0'; -- ghi sổ adm.SchemaVersion — sửa theo bản phát hành của dự án

IF @ConfirmDb = N'' OR DB_NAME() <> @ConfirmDb
    THROW 52003, N'CHƯA XÁC NHẬN CSDL: sửa dòng khai báo @ConfirmDb = đúng tên CSDL SSO (đang kết nối CSDL khác hoặc để trống). Script này đăng ký chức năng của một phần mềm — CHỈ dành cho CSDL của máy chủ SSO. Không có gì bị đổi.', 1;

DECLARE @AppId int, @AppType int, @AppActive bit;
SELECT @AppId = Id, @AppType = [Type], @AppActive = IsActive FROM adm.App WHERE Code = @AppCode;
IF @AppId IS NULL
    THROW 52181, N'Không có phần mềm nào mang mã @AppCode trong adm.App — tạo phần mềm ở màn Danh mục phần mềm (hoặc kiểm lại @AppCode) rồi chạy lại. Không có gì bị đổi.', 1;
IF @AppId = 1 OR @AppType = 1
    THROW 52182, N'@AppCode trỏ tới phần mềm máy chủ SSO (Type = Sso) — script này chỉ đăng ký chức năng của phần mềm NGHIỆP VỤ. Không có gì bị đổi.', 1;
IF NOT EXISTS (SELECT 1 FROM adm.RoleController WHERE AppId = @AppId AND Id = N'ReportSetup')
    THROW 52193, N'Phần mềm chưa có controller ReportSetup («Quản lý báo cáo») — chạy 2026-12-20_sso-133_report-center.sql trước. Không có gì bị đổi.', 1;

-- ═══════════════ KHAI BÁO DỮ LIỆU (chưa đụng CSDL) ═══════════════
-- Hành động MỚI của ReportSetup: (ControllerId, ActionName, Tên hiển thị, Thứ tự, IsShow). HashRole là cột TÍNH: MD5 của chữ thường "controller/action", băm ASCII (varchar) = UtilityFunction.Md5Hash của mã.
DECLARE @Act TABLE (ControllerId nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL, ActionName nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL, Name nvarchar(200) COLLATE DATABASE_DEFAULT NOT NULL,
                    [Order] int NOT NULL, IsShow bit NOT NULL,
                    HashRole AS LOWER(CONVERT(varchar(32), HASHBYTES('MD5', CONVERT(varchar(600), LOWER(ControllerId + N'/' + ActionName))), 2)),
                    PRIMARY KEY (ControllerId, ActionName));
INSERT @Act (ControllerId, ActionName, Name, [Order], IsShow) VALUES
    (N'ReportSetup', N'Author', N'Soạn báo cáo bằng truy vấn (tạo, sửa nháp, kiểm, chạy thử trên dữ liệu thật, thư viện ô lọc)', 5, 1),
    (N'ReportSetup', N'AuthorPublish', N'Phát hành báo cáo tự tạo', 6, 1),
    (N'ReportSetup', N'Design', N'Thiết kế và lưu nháp bản riêng của mẫu in', 7, 1),
    (N'ReportSetup', N'DesignPublish', N'Phát hành, dừng dùng, khôi phục bản riêng và gán mẫu cho vị trí in', 8, 1);

-- Sao quyền MỘT-MỘT: (mã cũ, hành động cũ, hành động mới của ReportSetup). «Author» là quy tắc riêng (đủ ba quyền cũ) ở bước 4.
DECLARE @Map TABLE (OldController nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL, OldAction nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL, NewAction nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL, PRIMARY KEY (OldController, OldAction));
INSERT @Map (OldController, OldAction, NewAction) VALUES
    (N'ReportAuthor', N'Index', N'Index'),
    (N'ReportDesigner', N'Index', N'Index'),
    (N'ReportAuthor', N'Publish', N'AuthorPublish'),
    (N'ReportDesigner', N'Edit', N'Design'),
    (N'ReportDesigner', N'Publish', N'DesignPublish');

DECLARE @NAct int = (SELECT COUNT(*) FROM @Act);

-- ═══════════════ 0. KIỂM TRƯỚC KHI ĐỔI ═══════════════
DECLARE @HashOk int;
SELECT @HashOk = COUNT(*) FROM (VALUES
        (N'VmsApp',        N'Login', '7ad9b309fdfd07521ad0f29a632b438c'),
        (N'PlaceNational', N'Live',  '715a3ce49dff33ccd17307a74dcbe4e4'),
        (N'SystemConfig',  N'Index', '17bacab3b66e09a222171b0dc9cbf87b')) p (c, a, h)
    WHERE LOWER(CONVERT(varchar(32), HASHBYTES('MD5', CONVERT(varchar(600), LOWER(p.c + N'/' + p.a))), 2)) = p.h;
IF @HashOk <> 3
    THROW 52183, N'Công thức băm HashRole trong script KHÔNG khớp băm mã tính (ba cặp mẫu VmsApp/Login · PlaceNational/Live · SystemConfig/Index) — sai bảng mã hoặc công thức bị sửa. Không có gì bị đổi.', 1;

IF EXISTS (SELECT 1 FROM @Act a JOIN adm.RoleAction x ON x.AppId = @AppId AND x.ControllerId = a.ControllerId AND x.ActionName = a.ActionName WHERE ISNULL(x.HashRole, N'') <> a.HashRole COLLATE DATABASE_DEFAULT)
BEGIN
    SELECT N'HashRole lệch công thức MD5(chữ thường controller/action)' AS CanhBao, x.Id, x.ControllerId, x.ActionName, x.HashRole AS HashDangCo, a.HashRole AS HashKyVong
    FROM @Act a JOIN adm.RoleAction x ON x.AppId = @AppId AND x.ControllerId = a.ControllerId AND x.ActionName = a.ActionName WHERE ISNULL(x.HashRole, N'') <> a.HashRole COLLATE DATABASE_DEFAULT;
    THROW 52184, N'Có dòng adm.RoleAction đã tồn tại nhưng HashRole khác công thức MD5(chữ thường "controller/action") (xem danh sách vừa in) — sửa tay rồi chạy lại. Không có gì bị đổi.', 1;
END

IF EXISTS (SELECT 1 FROM @Act a JOIN adm.RoleAction x ON x.AppId = @AppId AND x.HashRole = a.HashRole COLLATE DATABASE_DEFAULT AND (x.ControllerId <> a.ControllerId OR x.ActionName <> a.ActionName))
    THROW 52185, N'HashRole của một hành động sắp thêm trùng một cặp (controller, action) khác đã có trong cùng phần mềm. Không có gì bị đổi.', 1;

DECLARE @Now datetime2 = DATEADD(HOUR, 7, SYSUTCDATETIME());   -- giờ Việt Nam (cùng quy ước các script khác)
DECLARE @n int, @nActAdded int = 0, @nGrant int = 0, @nGrantAuthor int = 0, @DetailBefore int, @DetailAfter int, @OldBefore int, @OldAfter int;
PRINT N'CSDL: ' + DB_NAME() + CASE WHEN @DryRun = 1 THEN N'  [CHẠY THỬ — sẽ ROLLBACK]' ELSE N'  [CHẠY THẬT]' END;
PRINT N'Phần mềm: ' + @AppCode + N' (adm.App.Id = ' + CAST(@AppId AS nvarchar(20)) + CASE WHEN @AppActive = 0 THEN N', ĐANG TẮT' ELSE N'' END + N') · thêm ' + CAST(@NAct AS nvarchar(20)) + N' hành động cho ReportSetup, sao quyền từ ReportAuthor / ReportDesigner';

SELECT @DetailBefore = COUNT(*) FROM adm.RoleDetail;
SELECT @OldBefore = COUNT(*) FROM adm.RoleDetail d JOIN adm.RoleAction o ON o.Id = d.ActionId WHERE o.AppId = @AppId AND o.ControllerId IN (N'ReportAuthor', N'ReportDesigner');

-- ═══════════════ Vai trò giữ MỘT HAI trong ba quyền soạn cũ (chỉ liệt kê — KHÔNG tự cấp) ═══════════════
SELECT CAST(N'GIỮ THIẾU quyền soạn — KHÔNG sao, quản trị quyết' AS nvarchar(60)) AS ChuThich, d.RoleId, STRING_AGG(o.ActionName, N', ') AS QuyenSoanCu
FROM adm.RoleDetail d JOIN adm.RoleAction o ON o.Id = d.ActionId
WHERE o.AppId = @AppId AND o.ControllerId = N'ReportAuthor' AND o.ActionName IN (N'Add', N'Edit', N'Preview')
GROUP BY d.RoleId HAVING COUNT(DISTINCT o.ActionName) < 3;

BEGIN TRAN;

-- ═══════════════ 3. Hành động ═══════════════
IF @DryRun = 1
    SELECT CAST(N'SẼ THÊM hành động' AS nvarchar(20)) AS ChuThich, CAST(a.ControllerId AS nvarchar(24)) AS ControllerId, CAST(a.ActionName AS nvarchar(24)) AS ActionName, a.HashRole
    FROM @Act a
    WHERE NOT EXISTS (SELECT 1 FROM adm.RoleAction x WHERE x.AppId = @AppId AND x.ControllerId = a.ControllerId COLLATE DATABASE_DEFAULT AND x.ActionName = a.ActionName COLLATE DATABASE_DEFAULT)
    ORDER BY a.[Order];
INSERT adm.RoleAction (ControllerId, AppId, Name, ActionName, Description, [Order], IsShow, HashRole)
SELECT a.ControllerId, @AppId, a.Name, a.ActionName, N'', a.[Order], a.IsShow, a.HashRole
FROM @Act a
WHERE NOT EXISTS (SELECT 1 FROM adm.RoleAction x WHERE x.AppId = @AppId AND x.ControllerId = a.ControllerId COLLATE DATABASE_DEFAULT AND x.ActionName = a.ActionName COLLATE DATABASE_DEFAULT);
SET @nActAdded = @@ROWCOUNT;
PRINT N'3. adm.RoleAction: thêm ' + CAST(@nActAdded AS nvarchar(20)) + N' / ' + CAST(@NAct AS nvarchar(20)) + N' hành động (đã có thì giữ nguyên)';

SELECT @n = COUNT(*) FROM @Act a
WHERE NOT EXISTS (SELECT 1 FROM adm.RoleAction x WHERE x.AppId = @AppId AND x.ControllerId = a.ControllerId COLLATE DATABASE_DEFAULT AND x.ActionName = a.ActionName COLLATE DATABASE_DEFAULT AND x.HashRole = a.HashRole COLLATE DATABASE_DEFAULT);
IF @n > 0
    THROW 52187, N'Kiểm lại: còn hành động khai báo thiếu hoặc HashRole sai sau khi thêm. Đã ROLLBACK, không có gì bị đổi.', 1;

-- ═══════════════ 4. SAO quyền từ mã cũ (chỉ thêm dòng thiếu; không bao giờ cấp cho vai trò không có quyền cũ tương đương) ═══════════════
-- 4a. Một-một: Index · AuthorPublish · Design · DesignPublish.
INSERT adm.RoleDetail (RoleId, ActionId)
SELECT DISTINCT d.RoleId, nw.Id
FROM @Map m
JOIN adm.RoleAction o ON o.AppId = @AppId AND o.ControllerId = m.OldController AND o.ActionName = m.OldAction
JOIN adm.RoleDetail d ON d.ActionId = o.Id
JOIN adm.RoleAction nw ON nw.AppId = @AppId AND nw.ControllerId = N'ReportSetup' AND nw.ActionName = m.NewAction
WHERE NOT EXISTS (SELECT 1 FROM adm.RoleDetail e WHERE e.RoleId = d.RoleId AND e.ActionId = nw.Id);
SET @nGrant = @@ROWCOUNT;
-- 4b. Author: chỉ vai trò có ĐỦ ReportAuthor/Add + Edit + Preview.
INSERT adm.RoleDetail (RoleId, ActionId)
SELECT r.RoleId, nw.Id
FROM (SELECT d.RoleId
      FROM adm.RoleDetail d JOIN adm.RoleAction o ON o.Id = d.ActionId
      WHERE o.AppId = @AppId AND o.ControllerId = N'ReportAuthor' AND o.ActionName IN (N'Add', N'Edit', N'Preview')
      GROUP BY d.RoleId HAVING COUNT(DISTINCT o.ActionName) = 3) r
JOIN adm.RoleAction nw ON nw.AppId = @AppId AND nw.ControllerId = N'ReportSetup' AND nw.ActionName = N'Author'
WHERE NOT EXISTS (SELECT 1 FROM adm.RoleDetail e WHERE e.RoleId = r.RoleId AND e.ActionId = nw.Id);
SET @nGrantAuthor = @@ROWCOUNT;
PRINT N'4. adm.RoleDetail: sao ' + CAST(@nGrant + @nGrantAuthor AS nvarchar(20)) + N' dòng quyền (một-một ' + CAST(@nGrant AS nvarchar(20)) + N' · Author ' + CAST(@nGrantAuthor AS nvarchar(20)) + N')';

IF @DryRun = 1
    SELECT CAST(N'VAI TRÒ giữ hành động mới' AS nvarchar(30)) AS ChuThich, d.RoleId, STRING_AGG(nw.ActionName, N', ') AS HanhDongMoi
    FROM adm.RoleDetail d JOIN adm.RoleAction nw ON nw.Id = d.ActionId
    WHERE nw.AppId = @AppId AND nw.ControllerId = N'ReportSetup' GROUP BY d.RoleId;

-- ═══════════════ 5. Kiểm lại: quyền mới chỉ ở vai trò có quyền cũ tương đương · quyền cũ không đổi ═══════════════
IF EXISTS (
    SELECT 1 FROM adm.RoleDetail d JOIN adm.RoleAction nw ON nw.Id = d.ActionId AND nw.AppId = @AppId AND nw.ControllerId = N'ReportSetup'
    WHERE nw.ActionName IN (N'AuthorPublish', N'Design', N'DesignPublish', N'Author')
      AND NOT EXISTS (
            SELECT 1 FROM adm.RoleDetail od JOIN adm.RoleAction o ON o.Id = od.ActionId AND o.AppId = @AppId
            WHERE od.RoleId = d.RoleId
              AND ((nw.ActionName = N'AuthorPublish' AND o.ControllerId = N'ReportAuthor' AND o.ActionName = N'Publish')
                OR (nw.ActionName = N'Design' AND o.ControllerId = N'ReportDesigner' AND o.ActionName = N'Edit')
                OR (nw.ActionName = N'DesignPublish' AND o.ControllerId = N'ReportDesigner' AND o.ActionName = N'Publish')
                OR (nw.ActionName = N'Author' AND o.ControllerId = N'ReportAuthor' AND o.ActionName = N'Preview'))))
    THROW 52194, N'Có vai trò giữ hành động mới của ReportSetup mà KHÔNG có quyền cũ tương đương — script chỉ được SAO quyền, không cấp mới. Đã ROLLBACK.', 1;
SELECT @DetailAfter = COUNT(*) FROM adm.RoleDetail;
IF @DetailAfter - @DetailBefore <> @nGrant + @nGrantAuthor
    THROW 52195, N'adm.RoleDetail đổi khác số dòng sao quyền (đã in ở bước 4). Đã ROLLBACK.', 1;
SELECT @OldAfter = COUNT(*) FROM adm.RoleDetail d JOIN adm.RoleAction o ON o.Id = d.ActionId WHERE o.AppId = @AppId AND o.ControllerId IN (N'ReportAuthor', N'ReportDesigner');
IF @OldAfter <> @OldBefore
    THROW 52196, N'Quyền của ReportAuthor / ReportDesigner bị đổi — bước này KHÔNG được đụng tới quyền cũ (gỡ là việc của sso-138). Đã ROLLBACK.', 1;
PRINT N'5. Kiểm lại: quyền mới chỉ ở vai trò có quyền cũ tương đương; quyền cũ giữ nguyên (' + CAST(@OldAfter AS nvarchar(20)) + N' dòng); adm.RoleDetail ' + CAST(@DetailBefore AS nvarchar(20)) + N' → ' + CAST(@DetailAfter AS nvarchar(20)) + N'.';

PRINT N'TỔNG: hành động +' + CAST(@nActAdded AS nvarchar(20)) + N' · sao quyền +' + CAST(@nGrant + @nGrantAuthor AS nvarchar(20));

IF @DryRun = 1
BEGIN
    ROLLBACK TRAN;
    PRINT N'>>> CHẠY THỬ (@DryRun = 1): đã ROLLBACK, CSDL KHÔNG đổi. Duyệt các dòng trên rồi đặt @DryRun = 0 để chạy thật.';
END
ELSE
BEGIN
    COMMIT TRAN;
    PRINT N'>>> ĐÃ CHẠY THẬT (COMMIT): đã đăng ký hành động mới của ReportSetup cho phần mềm ' + @AppCode + N' và sao quyền. SSO nạp lại quyền sau tối đa ≈ 60 giây. Bước kế: dựng bản lõi mới, kiểm, rồi sso-138 (gỡ mã cũ).';
END

-- ── Ghi sổ (README mục 7) — NGOÀI giao dịch; chỉ khi chạy thật; thời gian = giờ Việt Nam ──
IF @DryRun = 0 AND OBJECT_ID(N'adm.SchemaVersion', N'U') IS NOT NULL
BEGIN
    UPDATE adm.SchemaVersion SET LastAppliedAt = DATEADD(HOUR, 7, SYSUTCDATETIME()), RunCount = RunCount + 1, AppliedBy = SUSER_SNAME(), HostName = HOST_NAME()
    WHERE Script = N'2026-12-23_sso-137_report-setup-actions.sql';
    IF @@ROWCOUNT = 0
        INSERT INTO adm.SchemaVersion (Script, AppVersion, AppliedAt, LastAppliedAt)
        VALUES (N'2026-12-23_sso-137_report-setup-actions.sql', @AppVersion, DATEADD(HOUR, 7, SYSUTCDATETIME()), DATEADD(HOUR, 7, SYSUTCDATETIME()));
END

/* ── Rollback (KHÔNG tự chạy; chỉ khi dev duyệt — gỡ bốn hành động mới và quyền của chúng; quyền cũ ReportAuthor / ReportDesigner còn nguyên ở bước này; thay <AppId> bằng adm.App.Id của @AppCode) ──
   BEGIN TRAN;
     DELETE d FROM adm.RoleDetail d JOIN adm.RoleAction a ON a.Id = d.ActionId
       WHERE a.AppId = <AppId> AND a.ControllerId = N'ReportSetup' AND a.ActionName IN (N'Author', N'AuthorPublish', N'Design', N'DesignPublish');
     DELETE FROM adm.RoleAction WHERE AppId = <AppId> AND ControllerId = N'ReportSetup' AND ActionName IN (N'Author', N'AuthorPublish', N'Design', N'DesignPublish');
     DELETE FROM adm.SchemaVersion WHERE Script = N'2026-12-23_sso-137_report-setup-actions.sql';
   COMMIT TRAN;
   (Quyền `ReportSetup/Index` sao thêm từ ReportAuthor / ReportDesigner KHÔNG tự gỡ được — xem so với bản sao lưu COPY_ONLY trước khi chạy.) */
