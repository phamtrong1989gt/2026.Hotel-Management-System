/*
   2026-12-28 — sso-145 (PMS): CẤP cho vai trò «QUAN_TRI» của phần mềm hms BẢY hành động của màn «Nhật ký gửi thông báo» (NotificationLog — module #45):
       Index (xem danh sách) · Detail (xem chi tiết, có địa chỉ nhận của khách) · Resend (gửi lại) · Schedule (xem tác vụ theo lịch) · RunNow (chạy ngay) ·
       Alerts (xem cảnh báo vận hành) · MarkSeen (đánh dấu đã xem) — đã đăng ký ở sso-120.
       Lý do: dev 2026-12-28 (kiến trúc A-243, mục 27): menu có mục này nhưng Quản trị viên mở ra bị báo không có quyền; sso-143 chỉ cấp cho LE_TAN và QUAN_LY.
       Các vai trò khác giữ nguyên.

   ⛔ CHỈ chạy trên CSDL của máy chủ SSO (HMS.SSO). Sửa @ConfirmDb = đúng tên CSDL SSO; kiểm bằng @DryRun = 1 rồi đặt 0. SAO LƯU trước khi chạy thật.
   Nhóm: A (CHỈ THÊM dòng adm.RoleDetail; không xoá, không đổi vai trò khác). Chạy lặp an toàn: CÓ. MỘT giao dịch.
   MÃ LỖI: 52001 sai bảng mã · 52002 chạy nhầm CSDL · 52003 chưa xác nhận CSDL · 52181 không có phần mềm · 52192 không có vai trò ·
           52191 hành động chưa đăng ký · 52194 kiểm lại cuối thiếu quyền · 52195 quyền ngoài phạm vi bị đổi.

   Chạy (ở thư mục repo hms-pms):  sqlcmd -S <máy> -d <CSDL SSO> -E -b -I -f 65001 -i scripts\sql\2026-12-28_sso-145_notification-log-cap-quyen.sql
   Rollback (KHÔNG tự chạy): xoá các dòng adm.RoleDetail của vai trò này với ActionId của bảy hành động trên (chỉ khi dev duyệt; danh sách «cấp thêm» in ở kết quả chạy).
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
IF UNICODE(N'ồ') <> 7891 THROW 52001, N'Sai bang ma: chay lai bang sqlcmd -f 65001 -i <file>', 1;
IF OBJECT_ID(N'adm.App', N'U') IS NULL OR OBJECT_ID(N'adm.Role', N'U') IS NULL OR OBJECT_ID(N'adm.RoleDetail', N'U') IS NULL OR OBJECT_ID(N'adm.RoleAction', N'U') IS NULL
    THROW 52002, N'Chạy nhầm CSDL hoặc thiếu bảng: script chỉ chạy trên CSDL của máy chủ SSO.', 1;

DECLARE @ConfirmDb  sysname       = N'';
DECLARE @DryRun     bit           = 1;                  -- MẶC ĐỊNH 1 = chạy thử (làm hết rồi ROLLBACK) · duyệt xong đặt 0
DECLARE @AppCode    nvarchar(64)  = N'hms';
DECLARE @RoleCode   nvarchar(64)  = N'QUAN_TRI';

IF @ConfirmDb = N'' OR DB_NAME() <> @ConfirmDb
    THROW 52003, N'CHƯA XÁC NHẬN CSDL: sửa @ConfirmDb = đúng tên CSDL SSO. Không có gì bị đổi.', 1;

DECLARE @AppId int = (SELECT Id FROM adm.App WHERE Code = @AppCode);
IF @AppId IS NULL THROW 52181, N'Không có phần mềm mã @AppCode.', 1;
DECLARE @RoleId int = (SELECT Id FROM adm.Role WHERE AppId = @AppId AND Code = @RoleCode);
IF @RoleId IS NULL THROW 52192, N'Không có vai trò @RoleCode của phần mềm (chạy sso-065 trước).', 1;

DECLARE @Act TABLE (ControllerId nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL, ActionName nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL);
INSERT INTO @Act (ControllerId, ActionName) VALUES
    (N'NotificationLog', N'Index'), (N'NotificationLog', N'Detail'), (N'NotificationLog', N'Resend'), (N'NotificationLog', N'Schedule'),
    (N'NotificationLog', N'RunNow'), (N'NotificationLog', N'Alerts'), (N'NotificationLog', N'MarkSeen');
IF EXISTS (SELECT 1 FROM @Act s WHERE NOT EXISTS (SELECT 1 FROM adm.RoleAction a WHERE a.AppId = @AppId AND a.ControllerId = s.ControllerId COLLATE DATABASE_DEFAULT AND a.ActionName = s.ActionName COLLATE DATABASE_DEFAULT))
    THROW 52191, N'Hành động chưa đăng ký (chạy sso-120 trước).', 1;

DECLARE @Total int = (SELECT COUNT(*) FROM adm.RoleDetail);
DECLARE @Added int;

BEGIN TRAN;
INSERT INTO adm.RoleDetail (ActionId, RoleId)
SELECT a.Id, @RoleId
FROM adm.RoleAction a JOIN @Act s ON a.ControllerId = s.ControllerId COLLATE DATABASE_DEFAULT AND a.ActionName = s.ActionName COLLATE DATABASE_DEFAULT
WHERE a.AppId = @AppId
  AND NOT EXISTS (SELECT 1 FROM adm.RoleDetail d WHERE d.RoleId = @RoleId AND d.ActionId = a.Id);
SET @Added = @@ROWCOUNT;

IF EXISTS (SELECT 1 FROM adm.RoleAction a JOIN @Act s ON a.ControllerId = s.ControllerId COLLATE DATABASE_DEFAULT AND a.ActionName = s.ActionName COLLATE DATABASE_DEFAULT
           WHERE a.AppId = @AppId AND NOT EXISTS (SELECT 1 FROM adm.RoleDetail d WHERE d.RoleId = @RoleId AND d.ActionId = a.Id))
    THROW 52194, N'Kiểm lại cuối: vai trò vẫn thiếu hành động. ROLLBACK.', 1;
IF (SELECT COUNT(*) FROM adm.RoleDetail) <> @Total + @Added
    THROW 52195, N'Số dòng quyền đổi ngoài phạm vi. ROLLBACK.', 1;

SELECT a.ControllerId, a.ActionName
FROM adm.RoleDetail d JOIN adm.RoleAction a ON a.Id = d.ActionId
WHERE d.RoleId = @RoleId AND a.AppId = @AppId AND a.ControllerId = N'NotificationLog' ORDER BY a.ActionName;

PRINT N'TỔNG: cấp thêm ' + CAST(@Added AS nvarchar(10)) + N' hành động cho vai trò ' + @RoleCode + N' · adm.RoleDetail ' + CAST(@Total AS nvarchar(10)) + N' → ' + CAST(@Total + @Added AS nvarchar(10));

IF @DryRun = 1
BEGIN
    ROLLBACK TRAN;
    PRINT N'>>> CHẠY THỬ (@DryRun = 1): đã ROLLBACK, CSDL KHÔNG đổi.';
END
ELSE
BEGIN
    COMMIT TRAN;
    PRINT N'>>> ĐÃ CHẠY THẬT (COMMIT). Đăng nhập lại / chờ đồng bộ để nhận quyền mới.';
END;

IF @DryRun = 0 AND OBJECT_ID(N'adm.SchemaVersion', N'U') IS NOT NULL
BEGIN
    UPDATE adm.SchemaVersion SET LastAppliedAt = DATEADD(HOUR, 7, SYSUTCDATETIME()), RunCount = RunCount + 1, AppliedBy = SUSER_SNAME(), HostName = HOST_NAME()
    WHERE Script = N'2026-12-28_sso-145_notification-log-cap-quyen.sql';
    IF @@ROWCOUNT = 0
        INSERT INTO adm.SchemaVersion (Script, AppVersion, AppliedAt, LastAppliedAt)
        VALUES (N'2026-12-28_sso-145_notification-log-cap-quyen.sql', N'0.1.0', DATEADD(HOUR, 7, SYSUTCDATETIME()), DATEADD(HOUR, 7, SYSUTCDATETIME()));
END;
