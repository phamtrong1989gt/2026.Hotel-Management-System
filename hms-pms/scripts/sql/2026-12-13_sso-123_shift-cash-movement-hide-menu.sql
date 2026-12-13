/*
   2026-12-13 — sso-123 (PMS): GỠ MỤC MENU «Nộp két và chi tiền mặt» và đổi chữ «Nộp két» thành «Nộp quỹ» (A-181, F-10-08).
       Mọi việc của chức năng nay làm ở trang «Ca làm việc»; controller ShiftCashMovement GIỮ NGUYÊN cùng sáu quyền (Index · Detail · Add · Void · Confirm · Reject), chỉ ẩn khỏi menu (IsShow = 0).
   Đổi đúng ba thứ của phần mềm @AppCode, controller ShiftCashMovement:
     1. adm.RoleController.IsShow 1 → 0.
     2. adm.RoleController.Name / Description theo chữ «Nộp quỹ».
     3. adm.RoleAction.Name của các hành động có chữ «nộp két» (tên hiện ở màn Vai trò). ActionName / HashRole KHÔNG đổi ⇒ quyền đã cấp giữ nguyên.

   ⛔ CHỈ CHẠY TRÊN CSDL CỦA MÁY CHỦ SSO, SAU 2026-12-01_sso-100_shift-cash-movement.sql. KHÔNG chạy trên CSDL của phần mềm PMS (Operational).
      Từ SQL không biết CSDL có phải của SSO không → BẮT BUỘC đặt @ConfirmDb = đúng tên CSDL SSO, nếu không dừng 52003.

   Nhóm: B (SỬA tên / cờ hiện của dòng danh mục chức năng — không đổi lược đồ, không thêm / xoá dòng, không đụng phân quyền).
   Chạy lặp an toàn: CÓ — chỉ sửa dòng còn khác giá trị đích; lần hai không đổi gì.
   Giao dịch: MỘT giao dịch (XACT_ABORT ON). MẶC ĐỊNH @DryRun = 1: làm hết rồi ROLLBACK, in số dòng sẽ đổi — duyệt xong đặt 0.
   SAU KHI CHẠY THẬT: khởi động lại API SSO (nạp lại cache quyền / menu); PMS nhận qua đồng bộ SSO (chế độ Linked).

   MÃ LỖI (THROW): 52001 sai bảng mã · 52002 chạy nhầm CSDL · 52003 chưa xác nhận CSDL · 52181 không có phần mềm mã @AppCode · 52182 @AppCode là phần mềm SSO ·
                   52189 chưa có controller ShiftCashMovement (chạy sso-100 trước) · 52190 adm.RoleDetail bị đổi (không được phép).
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
IF UNICODE(N'ồ') <> 7891 THROW 52001, N'Sai bang ma: chay lai bang sqlcmd -f 65001 -i <file>', 1;
IF OBJECT_ID(N'adm.App', N'U') IS NULL OR OBJECT_ID(N'adm.RoleController', N'U') IS NULL OR OBJECT_ID(N'adm.RoleAction', N'U') IS NULL
    OR OBJECT_ID(N'adm.RoleDetail', N'U') IS NULL OR COL_LENGTH(N'adm.RoleController', N'AppId') IS NULL OR COL_LENGTH(N'adm.RoleAction', N'AppId') IS NULL
    THROW 52002, N'Chạy nhầm CSDL hoặc thiếu script nền: không có adm.App / adm.RoleController / adm.RoleAction / adm.RoleDetail hoặc cột AppId — script này chỉ chạy trên CSDL SSO. Không có gì bị đổi.', 1;

-- ⚠ BẮT BUỘC SỬA: đặt đúng tên CSDL SSO. Để trống / sai tên → dừng, không đổi gì.
DECLARE @ConfirmDb   sysname       = N'';
DECLARE @DryRun      bit           = 1;                  -- MẶC ĐỊNH 1 = chạy thử · duyệt xong đặt 0 = chạy thật (COMMIT)
DECLARE @AppCode     nvarchar(64)  = N'hms';    -- adm.App.Code của phần mềm (= app.yaml sso_code). Máy kiểm R84 đọc dòng DECLARE này — GIỮ đúng dạng `DECLARE @AppCode nvarchar(64) = N'<mã>'`.
DECLARE @AppVersion  nvarchar(20)  = N'0.1.0';

IF @ConfirmDb = N'' OR DB_NAME() <> @ConfirmDb
    THROW 52003, N'CHƯA XÁC NHẬN CSDL: sửa dòng khai báo @ConfirmDb = đúng tên CSDL SSO (đang kết nối CSDL khác hoặc để trống). Không có gì bị đổi.', 1;

DECLARE @AppId int, @AppType int;
SELECT @AppId = Id, @AppType = [Type] FROM adm.App WHERE Code = @AppCode;
IF @AppId IS NULL
    THROW 52181, N'Không có phần mềm nào mang mã @AppCode trong adm.App. Không có gì bị đổi.', 1;
IF @AppId = 1 OR @AppType = 1
    THROW 52182, N'@AppCode trỏ tới phần mềm máy chủ SSO — script này chỉ sửa chức năng của phần mềm NGHIỆP VỤ. Không có gì bị đổi.', 1;
IF NOT EXISTS (SELECT 1 FROM adm.RoleController WHERE AppId = @AppId AND Id = N'ShiftCashMovement')
    THROW 52189, N'Phần mềm này chưa có controller ShiftCashMovement — chạy 2026-12-01_sso-100_shift-cash-movement.sql trước. Không có gì bị đổi.', 1;

DECLARE @Name nvarchar(200) = N'Nộp quỹ và chi tiền mặt';
DECLARE @Description nvarchar(1000) = N'Ghi khoản nộp quỹ và chi tiền mặt trong ca, huỷ khoản ghi nhầm, xác nhận hoặc từ chối khoản chi vượt hạn mức (làm ở trang Ca làm việc)';
DECLARE @Act TABLE (ActionName nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL PRIMARY KEY, Name nvarchar(200) COLLATE DATABASE_DEFAULT NOT NULL);
INSERT @Act (ActionName, Name) VALUES
    (N'Index',  N'Xem khoản nộp quỹ, chi tiền mặt của ca và khoản chi chờ xác nhận'),
    (N'Detail', N'Xem chi tiết một khoản nộp quỹ / chi tiền mặt'),
    (N'Add',    N'Ghi khoản nộp quỹ hoặc chi tiền mặt'),
    (N'Void',   N'Huỷ khoản nộp quỹ / chi tiền mặt');

DECLARE @nCtl int = 0, @nAct int = 0, @DetailBefore int, @DetailAfter int;
PRINT N'CSDL: ' + DB_NAME() + CASE WHEN @DryRun = 1 THEN N'  [CHẠY THỬ — sẽ ROLLBACK]' ELSE N'  [CHẠY THẬT]' END;

SELECT @DetailBefore = COUNT(*) FROM adm.RoleDetail;

BEGIN TRAN;

UPDATE adm.RoleController SET IsShow = 0, Name = @Name, Description = @Description
WHERE AppId = @AppId AND Id = N'ShiftCashMovement'
  AND (IsShow <> 0 OR Name <> @Name COLLATE DATABASE_DEFAULT OR ISNULL(Description, N'') <> @Description COLLATE DATABASE_DEFAULT);
SET @nCtl = @@ROWCOUNT;

UPDATE x SET x.Name = a.Name
FROM adm.RoleAction x JOIN @Act a ON a.ActionName = x.ActionName COLLATE DATABASE_DEFAULT
WHERE x.AppId = @AppId AND x.ControllerId = N'ShiftCashMovement' AND x.Name <> a.Name COLLATE DATABASE_DEFAULT;
SET @nAct = @@ROWCOUNT;

SELECT @DetailAfter = COUNT(*) FROM adm.RoleDetail;
IF @DetailAfter <> @DetailBefore
    THROW 52190, N'adm.RoleDetail bị đổi — script này KHÔNG được cấp / thu quyền cho vai trò nào. Đã ROLLBACK.', 1;

SELECT Id, IsShow, RouterLink, Name FROM adm.RoleController WHERE AppId = @AppId AND Id = N'ShiftCashMovement';
SELECT ActionName, Name FROM adm.RoleAction WHERE AppId = @AppId AND ControllerId = N'ShiftCashMovement' ORDER BY [Order];
PRINT N'TỔNG: controller đổi ' + CAST(@nCtl AS nvarchar(20)) + N' · hành động đổi tên ' + CAST(@nAct AS nvarchar(20)) + N' · quyền đã cấp không đổi';

IF @DryRun = 1
BEGIN
    ROLLBACK TRAN;
    PRINT N'>>> CHẠY THỬ (@DryRun = 1): đã ROLLBACK, CSDL KHÔNG đổi. Duyệt rồi đặt @DryRun = 0 để chạy thật.';
END
ELSE
BEGIN
    COMMIT TRAN;
    PRINT N'>>> ĐÃ CHẠY THẬT (COMMIT). Khởi động lại API SSO để nạp lại quyền / menu.';
END

-- ── Ghi sổ (README mục 7) — NGOÀI giao dịch; chỉ khi chạy thật; thời gian = giờ Việt Nam ──
IF @DryRun = 0 AND OBJECT_ID(N'adm.SchemaVersion', N'U') IS NOT NULL
BEGIN
    UPDATE adm.SchemaVersion SET LastAppliedAt = DATEADD(HOUR, 7, SYSUTCDATETIME()), RunCount = RunCount + 1, AppliedBy = SUSER_SNAME(), HostName = HOST_NAME()
    WHERE Script = N'2026-12-13_sso-123_shift-cash-movement-hide-menu.sql';
    IF @@ROWCOUNT = 0
        INSERT INTO adm.SchemaVersion (Script, AppVersion, AppliedAt, LastAppliedAt)
        VALUES (N'2026-12-13_sso-123_shift-cash-movement-hide-menu.sql', @AppVersion, DATEADD(HOUR, 7, SYSUTCDATETIME()), DATEADD(HOUR, 7, SYSUTCDATETIME()));
END

/* ── Rollback (KHÔNG tự chạy; chỉ khi dev duyệt): đặt lại IsShow = 1 và tên cũ (xem sso-100) cho đúng controller / hành động trên,
      rồi DELETE FROM adm.SchemaVersion WHERE Script = N'2026-12-13_sso-123_shift-cash-movement-hide-menu.sql'; ── */
