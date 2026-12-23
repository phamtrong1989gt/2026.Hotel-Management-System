/*
   2026-12-23 — sso-138 (PMS): GỠ hai mã chức năng ẨN ReportAuthor và ReportDesigner — BƯỚC 2 (sau sso-137).
       Lõi (dev chốt 2026-12-23): quyền «Soạn báo cáo» và «Thiết kế mẫu in» là hành động của ReportSetup («Quản lý báo cáo»); bản lõi mới KHÔNG còn đọc mã ReportAuthor / ReportDesigner.
       sso-137 đã đăng ký bốn hành động mới (Author · AuthorPublish · Design · DesignPublish) và SAO quyền sang. Script này gỡ phần cũ còn lại:
           adm.RoleDetail của 8 hành động cũ  →  adm.RoleAction (ReportAuthor ×5: Add Edit Index Preview Publish · ReportDesigner ×3: Index Edit Publish)  →  adm.RoleController (ReportAuthor, ReportDesigner).
   ⛔ CHỈ CHẠY SAU KHI bản lõi MỚI đã được dựng và chạy ổn (bản lõi CŨ còn đòi mã ReportAuthor / ReportDesigner — gỡ trước là mọi người bị 403 ở «Tạo báo cáo» / «Thiết kế mẫu»).
   ⛔ CHỈ CHẠY TRÊN CSDL CỦA MÁY CHỦ SSO. BẮT BUỘC đặt @ConfirmDb = đúng tên CSDL SSO, nếu không dừng 52003.

   AN TOÀN: trước khi xoá, kiểm MỌI vai trò đang giữ quyền cũ đều đã có quyền mới tương đương (Index ← Index cũ; AuthorPublish ← ReportAuthor/Publish; Design ← ReportDesigner/Edit; DesignPublish ← ReportDesigner/Publish;
            Author ← đủ Add + Edit + Preview) — thiếu ⇒ THROW 52197, không xoá gì. Vai trò giữ MỘT HAI trong ba quyền soạn cũ (không đủ để có Author) chỉ được liệt kê (cảnh báo), không chặn: bản lõi mới không dùng ba quyền đó nữa.
            Còn tham chiếu ở bảng phụ (RoleActionCustom · RoleSubsystemActionCustom · RoleSubsystemDetail · RoleGroupController) ⇒ THROW 52200 — người quyết, script không tự xoá.
   CHẠY (sqlcmd, BẮT BUỘC -f 65001): sửa @ConfirmDb; để @DryRun = 1 chạy thử (làm hết rồi ROLLBACK), duyệt xong đặt 0 chạy thật. Chạy lặp an toàn (đã gỡ thì không còn gì để xoá).
   Sao lưu COPY_ONLY sang tên tệp MỚI trước khi chạy thật (script xoá dòng ở ba bảng quyền). SAU KHI CHẠY THẬT: SSO nạp lại cache quyền (≤ 60 giây).

   MÃ LỖI (THROW): 52001 sai bảng mã · 52002 chạy nhầm CSDL · 52003 chưa xác nhận CSDL · 52181 không có phần mềm mã @AppCode · 52182 @AppCode là phần mềm SSO ·
                   52197 vai trò còn quyền cũ mà thiếu quyền mới tương đương · 52198 chưa có hành động mới của ReportSetup (chạy sso-137 trước) · 52199 số dòng bị xoá khác kỳ vọng ·
                   52200 còn tham chiếu ở bảng phụ · 52201 sau khi xoá vẫn còn dòng của mã cũ hoặc quyền mới bị đổi.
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

-- ⚠ BẮT BUỘC SỬA: đặt đúng tên CSDL SSO. Để trống / sai tên → dừng, không đổi gì.
DECLARE @ConfirmDb              sysname       = N'';
DECLARE @DryRun                 bit           = 1;                  -- MẶC ĐỊNH 1 = chạy thử (làm hết rồi ROLLBACK) · duyệt xong đặt 0 = chạy thật (COMMIT)
DECLARE @AppCode                nvarchar(64)  = N'hms';    -- adm.App.Code của phần mềm cần gỡ mã cũ (= app.yaml sso_code, bất biến). Máy kiểm R84 đọc dòng DECLARE này — GIỮ đúng dạng `DECLARE @AppCode nvarchar(64) = N'<mã>'`.
DECLARE @AppVersion             nvarchar(20)  = N'0.1.0'; -- ghi sổ adm.SchemaVersion — sửa theo bản phát hành của dự án

IF @ConfirmDb = N'' OR DB_NAME() <> @ConfirmDb
    THROW 52003, N'CHƯA XÁC NHẬN CSDL: sửa dòng khai báo @ConfirmDb = đúng tên CSDL SSO (đang kết nối CSDL khác hoặc để trống). Script này gỡ chức năng của một phần mềm — CHỈ dành cho CSDL của máy chủ SSO. Không có gì bị đổi.', 1;

DECLARE @AppId int, @AppType int;
SELECT @AppId = Id, @AppType = [Type] FROM adm.App WHERE Code = @AppCode;
IF @AppId IS NULL
    THROW 52181, N'Không có phần mềm nào mang mã @AppCode trong adm.App — kiểm lại @AppCode. Không có gì bị đổi.', 1;
IF @AppId = 1 OR @AppType = 1
    THROW 52182, N'@AppCode trỏ tới phần mềm máy chủ SSO (Type = Sso) — script này chỉ gỡ chức năng của phần mềm NGHIỆP VỤ. Không có gì bị đổi.', 1;

-- ═══════════════ KHAI BÁO DỮ LIỆU (chưa đụng CSDL) ═══════════════
DECLARE @OldCtl TABLE (Id nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL PRIMARY KEY);
INSERT @OldCtl (Id) VALUES (N'ReportAuthor'), (N'ReportDesigner');

-- Quyền cũ → quyền mới tương đương (một-một). «Author» (đủ Add + Edit + Preview) kiểm riêng.
DECLARE @Map TABLE (OldController nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL, OldAction nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL, NewAction nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL, PRIMARY KEY (OldController, OldAction));
INSERT @Map (OldController, OldAction, NewAction) VALUES
    (N'ReportAuthor', N'Index', N'Index'),
    (N'ReportDesigner', N'Index', N'Index'),
    (N'ReportAuthor', N'Publish', N'AuthorPublish'),
    (N'ReportDesigner', N'Edit', N'Design'),
    (N'ReportDesigner', N'Publish', N'DesignPublish');

PRINT N'CSDL: ' + DB_NAME() + CASE WHEN @DryRun = 1 THEN N'  [CHẠY THỬ — sẽ ROLLBACK]' ELSE N'  [CHẠY THẬT]' END;
PRINT N'Phần mềm: ' + @AppCode + N' (adm.App.Id = ' + CAST(@AppId AS nvarchar(20)) + N') · gỡ ReportAuthor + ReportDesigner (quyền đã nằm ở ReportSetup)';

-- ═══════════════ 0. KIỂM TRƯỚC KHI XOÁ ═══════════════
IF (SELECT COUNT(*) FROM adm.RoleAction WHERE AppId = @AppId AND ControllerId = N'ReportSetup' AND ActionName IN (N'Index', N'Author', N'AuthorPublish', N'Design', N'DesignPublish')) <> 5
    THROW 52198, N'Chưa đủ hành động mới của ReportSetup (Index · Author · AuthorPublish · Design · DesignPublish) — chạy 2026-12-23_sso-137_report-setup-actions.sql trước. Không có gì bị đổi.', 1;

DECLARE @OldActions TABLE (Id int NOT NULL PRIMARY KEY);
INSERT @OldActions (Id) SELECT a.Id FROM adm.RoleAction a JOIN @OldCtl c ON c.Id = a.ControllerId COLLATE DATABASE_DEFAULT WHERE a.AppId = @AppId;
DECLARE @nOldAct int = (SELECT COUNT(*) FROM @OldActions);
DECLARE @nOldCtl int = (SELECT COUNT(*) FROM adm.RoleController WHERE AppId = @AppId AND Id IN (SELECT Id FROM @OldCtl));
DECLARE @nOldGrant int = (SELECT COUNT(*) FROM adm.RoleDetail WHERE ActionId IN (SELECT Id FROM @OldActions));

-- (a) Vai trò giữ quyền cũ mà THIẾU quyền mới tương đương ⇒ dừng.
DECLARE @Missing TABLE (RoleId int NOT NULL, OldAction nvarchar(200) NOT NULL, NewAction nvarchar(100) NOT NULL);
INSERT @Missing (RoleId, OldAction, NewAction)
SELECT d.RoleId, o.ControllerId + N'/' + o.ActionName, m.NewAction
FROM @Map m
JOIN adm.RoleAction o ON o.AppId = @AppId AND o.ControllerId = m.OldController AND o.ActionName = m.OldAction
JOIN adm.RoleDetail d ON d.ActionId = o.Id
WHERE NOT EXISTS (SELECT 1 FROM adm.RoleDetail e JOIN adm.RoleAction nw ON nw.Id = e.ActionId
                  WHERE e.RoleId = d.RoleId AND nw.AppId = @AppId AND nw.ControllerId = N'ReportSetup' AND nw.ActionName = m.NewAction);
INSERT @Missing (RoleId, OldAction, NewAction)
SELECT r.RoleId, N'ReportAuthor/{Add+Edit+Preview}', N'Author'
FROM (SELECT d.RoleId FROM adm.RoleDetail d JOIN adm.RoleAction o ON o.Id = d.ActionId
      WHERE o.AppId = @AppId AND o.ControllerId = N'ReportAuthor' AND o.ActionName IN (N'Add', N'Edit', N'Preview')
      GROUP BY d.RoleId HAVING COUNT(DISTINCT o.ActionName) = 3) r
WHERE NOT EXISTS (SELECT 1 FROM adm.RoleDetail e JOIN adm.RoleAction nw ON nw.Id = e.ActionId
                  WHERE e.RoleId = r.RoleId AND nw.AppId = @AppId AND nw.ControllerId = N'ReportSetup' AND nw.ActionName = N'Author');
IF EXISTS (SELECT 1 FROM @Missing)
BEGIN
    SELECT N'THIẾU quyền mới tương đương — KHÔNG xoá' AS CanhBao, RoleId, OldAction, NewAction FROM @Missing ORDER BY RoleId, OldAction;
    THROW 52197, N'Có vai trò còn quyền cũ mà chưa có quyền mới tương đương ở ReportSetup (xem danh sách vừa in) — cấp quyền mới hoặc chạy lại sso-137 rồi chạy lại script này. Không có gì bị đổi.', 1;
END

-- (b) Vai trò giữ một hai trong ba quyền soạn cũ: chỉ cảnh báo (mất quyền lẻ này khi gỡ).
SELECT CAST(N'CẢNH BÁO: giữ thiếu quyền soạn cũ — sẽ mất khi gỡ' AS nvarchar(60)) AS ChuThich, d.RoleId, STRING_AGG(o.ActionName, N', ') AS QuyenSoanCu
FROM adm.RoleDetail d JOIN adm.RoleAction o ON o.Id = d.ActionId
WHERE o.AppId = @AppId AND o.ControllerId = N'ReportAuthor' AND o.ActionName IN (N'Add', N'Edit', N'Preview')
GROUP BY d.RoleId HAVING COUNT(DISTINCT o.ActionName) < 3;

-- (c) Bảng phụ còn tham chiếu ⇒ dừng (người quyết).
DECLARE @nExtra int = 0;
IF OBJECT_ID(N'adm.RoleActionCustom', N'U') IS NOT NULL SELECT @nExtra += COUNT(*) FROM adm.RoleActionCustom WHERE ActionId IN (SELECT Id FROM @OldActions);
IF OBJECT_ID(N'adm.RoleSubsystemActionCustom', N'U') IS NOT NULL SELECT @nExtra += COUNT(*) FROM adm.RoleSubsystemActionCustom WHERE ActionId IN (SELECT Id FROM @OldActions);
IF OBJECT_ID(N'adm.RoleSubsystemDetail', N'U') IS NOT NULL SELECT @nExtra += COUNT(*) FROM adm.RoleSubsystemDetail WHERE ActionId IN (SELECT Id FROM @OldActions);
IF OBJECT_ID(N'adm.RoleGroupController', N'U') IS NOT NULL SELECT @nExtra += COUNT(*) FROM adm.RoleGroupController WHERE AppId = @AppId AND ControllerId IN (SELECT Id FROM @OldCtl);
IF @nExtra > 0
    THROW 52200, N'Còn tham chiếu tới hành động / controller cũ ở RoleActionCustom · RoleSubsystemActionCustom · RoleSubsystemDetail · RoleGroupController — xử lý tay rồi chạy lại. Không có gì bị đổi.', 1;

DECLARE @DetailBefore int = (SELECT COUNT(*) FROM adm.RoleDetail);
DECLARE @NewGrantBefore int = (SELECT COUNT(*) FROM adm.RoleDetail d JOIN adm.RoleAction nw ON nw.Id = d.ActionId WHERE nw.AppId = @AppId AND nw.ControllerId = N'ReportSetup');
DECLARE @OtherActBefore int = (SELECT COUNT(*) FROM adm.RoleAction WHERE AppId = @AppId AND ControllerId NOT IN (SELECT Id FROM @OldCtl));
DECLARE @OtherCtlBefore int = (SELECT COUNT(*) FROM adm.RoleController WHERE AppId = @AppId AND Id NOT IN (SELECT Id FROM @OldCtl));
DECLARE @n int, @nDelDetail int = 0, @nDelAct int = 0, @nDelCtl int = 0;
PRINT N'Sẽ gỡ: ' + CAST(@nOldGrant AS nvarchar(20)) + N' dòng quyền · ' + CAST(@nOldAct AS nvarchar(20)) + N' hành động · ' + CAST(@nOldCtl AS nvarchar(20)) + N' controller.';

BEGIN TRAN;

-- ═══════════════ 1. Xoá theo thứ tự: quyền → hành động → controller ═══════════════
DELETE FROM adm.RoleDetail WHERE ActionId IN (SELECT Id FROM @OldActions);
SET @nDelDetail = @@ROWCOUNT;
DELETE FROM adm.RoleAction WHERE AppId = @AppId AND Id IN (SELECT Id FROM @OldActions);
SET @nDelAct = @@ROWCOUNT;
DELETE FROM adm.RoleController WHERE AppId = @AppId AND Id IN (SELECT Id FROM @OldCtl);
SET @nDelCtl = @@ROWCOUNT;
PRINT N'1. Đã xoá ' + CAST(@nDelDetail AS nvarchar(20)) + N' dòng quyền · ' + CAST(@nDelAct AS nvarchar(20)) + N' hành động · ' + CAST(@nDelCtl AS nvarchar(20)) + N' controller';

-- ═══════════════ 2. Kiểm lại ═══════════════
IF @nDelDetail <> @nOldGrant OR @nDelAct <> @nOldAct OR @nDelCtl <> @nOldCtl
    THROW 52199, N'Số dòng bị xoá khác số dòng đã đếm trước đó. Đã ROLLBACK, không có gì bị đổi.', 1;
IF EXISTS (SELECT 1 FROM adm.RoleAction WHERE AppId = @AppId AND ControllerId IN (SELECT Id FROM @OldCtl))
   OR EXISTS (SELECT 1 FROM adm.RoleController WHERE AppId = @AppId AND Id IN (SELECT Id FROM @OldCtl))
   OR (SELECT COUNT(*) FROM adm.RoleDetail) <> @DetailBefore - @nDelDetail
   OR (SELECT COUNT(*) FROM adm.RoleDetail d JOIN adm.RoleAction nw ON nw.Id = d.ActionId WHERE nw.AppId = @AppId AND nw.ControllerId = N'ReportSetup') <> @NewGrantBefore
   OR (SELECT COUNT(*) FROM adm.RoleAction WHERE AppId = @AppId AND ControllerId NOT IN (SELECT Id FROM @OldCtl)) <> @OtherActBefore
   OR (SELECT COUNT(*) FROM adm.RoleController WHERE AppId = @AppId AND Id NOT IN (SELECT Id FROM @OldCtl)) <> @OtherCtlBefore
    THROW 52201, N'Kiểm lại sau khi xoá không đạt: còn dòng của mã cũ, hoặc quyền mới / hành động / controller khác bị đổi. Đã ROLLBACK.', 1;
PRINT N'2. Kiểm lại: không còn ReportAuthor / ReportDesigner; quyền mới ở ReportSetup giữ nguyên (' + CAST(@NewGrantBefore AS nvarchar(20)) + N' dòng); adm.RoleDetail ' + CAST(@DetailBefore AS nvarchar(20)) + N' → ' + CAST(@DetailBefore - @nDelDetail AS nvarchar(20)) + N'.';

IF @DryRun = 1
BEGIN
    ROLLBACK TRAN;
    PRINT N'>>> CHẠY THỬ (@DryRun = 1): đã ROLLBACK, CSDL KHÔNG đổi. Duyệt các dòng trên rồi đặt @DryRun = 0 để chạy thật.';
END
ELSE
BEGIN
    COMMIT TRAN;
    PRINT N'>>> ĐÃ CHẠY THẬT (COMMIT): đã gỡ ReportAuthor + ReportDesigner của phần mềm ' + @AppCode + N'. SSO nạp lại quyền sau tối đa ≈ 60 giây.';
END

-- ── Ghi sổ (README mục 7) — NGOÀI giao dịch; chỉ khi chạy thật; thời gian = giờ Việt Nam ──
IF @DryRun = 0 AND OBJECT_ID(N'adm.SchemaVersion', N'U') IS NOT NULL
BEGIN
    UPDATE adm.SchemaVersion SET LastAppliedAt = DATEADD(HOUR, 7, SYSUTCDATETIME()), RunCount = RunCount + 1, AppliedBy = SUSER_SNAME(), HostName = HOST_NAME()
    WHERE Script = N'2026-12-23_sso-138_report-old-codes-remove.sql';
    IF @@ROWCOUNT = 0
        INSERT INTO adm.SchemaVersion (Script, AppVersion, AppliedAt, LastAppliedAt)
        VALUES (N'2026-12-23_sso-138_report-old-codes-remove.sql', @AppVersion, DATEADD(HOUR, 7, SYSUTCDATETIME()), DATEADD(HOUR, 7, SYSUTCDATETIME()));
END

/* ── Rollback (KHÔNG tự chạy): script xoá dòng nên KHÔNG đảo ngược bằng lệnh nhỏ — khôi phục từ bản sao lưu COPY_ONLY trước khi chạy (chỉ ba bảng adm.RoleDetail / adm.RoleAction / adm.RoleController của @AppCode),
   hoặc chạy lại 2026-12-20_sso-133 → 2026-12-21_sso-134 → 2026-12-22_sso-135 (đăng ký lại controller + hành động cũ, KHÔNG cấp quyền) rồi cấp lại quyền ở màn Vai trò. Bản lõi mới KHÔNG cần các dòng này. */
