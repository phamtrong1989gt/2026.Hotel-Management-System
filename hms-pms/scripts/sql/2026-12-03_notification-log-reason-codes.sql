/*
   2026-12-03 — notification-log-reason-codes (PMS): NỚI ràng buộc CK_NotificationLog_ReasonCode của dbo.NotificationLog — THÊM ở cuối hai mã lý do của DEV CHỐT 2 (A-147, module #45 NotificationLog):
     KHONG_RO_KET_QUA     — Failed: lõi gửi tin trả SubmissionUnknown (không rõ kết quả) ⇒ KHÔNG tự thử lại, gửi lại tay được
     CHUA_CAU_HINH_TUYEN  — Skipped: lõi trả route_not_configured (chưa có tuyến gửi cho mục đích pms.notification)
   Mười lăm mã cũ GIỮ NGUYÊN (CR-02: giá trị mới chỉ thêm ở cuối). Mã EF đi kèm: Domain/NotificationReasonCodes.cs. Chưa chạy script ⇒ chỉ dòng mang hai mã mới bị CSDL từ chối (chỉ xảy ra ở chế độ gửi Live / Sandbox).
   DDL nền: _contracts/_architecture/sql-table/NotificationLog.sql (KHÔNG sửa ở lượt này — đồng bộ khi điều phối / kiến trúc duyệt; enums.md ENotificationReasonCode thêm hai dòng).

   CSDL ĐÍCH: OPER (CSDL NGHIỆP VỤ của PMS, vd HMS.OPER). KHÔNG chạy trên CSDL của máy chủ SSO (tự từ chối nếu thấy adm.IdpSession / adm.App — dừng 52002).
   Nhóm: A (chỉ NỚI một CHECK — mọi dòng hợp lệ cũ vẫn hợp lệ; KHÔNG khoá ngoại — A-60). Chạy lặp an toàn: CÓ (ràng buộc đã có hai mã mới ⇒ không đổi gì).
   MỘT giao dịch (XACT_ABORT ON, chờ khoá tối đa 30 giây). MẶC ĐỊNH @DryRun = 1: làm hết trong giao dịch rồi ROLLBACK.
   Phụ thuộc: bảng dbo.NotificationLog + 2026-11-20_adm-tables-for-app-db.sql (adm.SchemaVersion).

   MÃ LỖI (THROW): 52001 sai bảng mã · 52002 chạy nhầm CSDL / thiếu bảng · 52003 chưa xác nhận CSDL · 52710 ràng buộc sau khi đổi không đúng định nghĩa.

   Chạy:  sqlcmd -S <máy> -d <CSDL nghiệp vụ> -E -b -I -f 65001 -i scripts\sql\2026-12-03_notification-log-reason-codes.sql   (chạy ở thư mục repo hms-pms)
          SAO LƯU CSDL trước khi chạy thật. Trước đó SỬA @ConfirmDb = đúng tên CSDL; kiểm bằng @DryRun = 1; duyệt xong đặt @DryRun = 0.
   Rollback (KHÔNG tự chạy; chỉ khi CHƯA có dòng nào mang hai mã mới): dựng lại CK_NotificationLog_ReasonCode với 15 mã của sql-table/NotificationLog.sql;
          DELETE FROM adm.SchemaVersion WHERE Script = N'2026-12-03_notification-log-reason-codes.sql';
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET LOCK_TIMEOUT 30000;
IF UNICODE(N'ồ') <> 7891 THROW 52001, N'Sai bang ma: chay lai bang sqlcmd -f 65001 -i <file>', 1;
IF OBJECT_ID(N'dbo.NotificationLog', N'U') IS NULL OR OBJECT_ID(N'adm.SchemaVersion', N'U') IS NULL
   OR OBJECT_ID(N'adm.IdpSession', N'U') IS NOT NULL OR OBJECT_ID(N'adm.App', N'U') IS NOT NULL
    THROW 52002, N'Chạy nhầm CSDL hoặc thiếu bảng: script chỉ chạy trên CSDL NGHIỆP VỤ của PMS (cần dbo.NotificationLog, adm.SchemaVersion; không có adm.App / adm.IdpSession). Không có gì bị đổi.', 1;

-- ⚠ BẮT BUỘC SỬA: đặt đúng tên CSDL nghiệp vụ. Để trống / sai tên → dừng, không đổi gì.
DECLARE @ConfirmDb   sysname       = N'';
DECLARE @DryRun      bit           = 1;                  -- MẶC ĐỊNH 1 = chạy thử (làm hết rồi ROLLBACK) · duyệt xong đặt 0 = chạy thật (COMMIT)
DECLARE @AppVersion  nvarchar(20)  = N'0.1.0';           -- ghi sổ adm.SchemaVersion — sửa theo bản phát hành của phần mềm

IF @ConfirmDb = N'' OR DB_NAME() <> @ConfirmDb
    THROW 52003, N'CHƯA XÁC NHẬN CSDL: sửa dòng khai báo @ConfirmDb = đúng tên CSDL nghiệp vụ (đang kết nối CSDL khác hoặc để trống). Không có gì bị đổi.', 1;

PRINT N'CSDL: ' + DB_NAME() + CASE WHEN @DryRun = 1 THEN N'  [CHẠY THỬ — sẽ ROLLBACK]' ELSE N'  [CHẠY THẬT]' END;

BEGIN TRAN;

DECLARE @Def nvarchar(max) = (SELECT definition FROM sys.check_constraints WHERE name = N'CK_NotificationLog_ReasonCode' AND parent_object_id = OBJECT_ID(N'dbo.NotificationLog'));
IF @Def IS NOT NULL AND @Def LIKE N'%KHONG_RO_KET_QUA%' AND @Def LIKE N'%CHUA_CAU_HINH_TUYEN%'
    PRINT N'Ràng buộc đã có hai mã mới — không đổi gì.';
ELSE
BEGIN
    IF @Def IS NOT NULL
        ALTER TABLE dbo.NotificationLog DROP CONSTRAINT CK_NotificationLog_ReasonCode;
    ALTER TABLE dbo.NotificationLog WITH CHECK ADD CONSTRAINT CK_NotificationLog_ReasonCode CHECK (ReasonCode IS NULL OR ReasonCode IN (
        N'KHONG_CO_QUY_TAC', N'KHONG_CO_NHA_CUNG_CAP', N'KHONG_CO_BO_CHUYEN_DOI', N'MAU_KHONG_HOAT_DONG', N'KHONG_CO_NGUOI_NHAN', N'KHONG_CO_DIA_CHI', N'KHONG_DONG_Y', N'DA_AN_DANH',
        N'DA_DOI_TRANG_THAI', N'NHA_CUNG_CAP_LOI', N'KHONG_DOC_DUOC_DU_LIEU', N'THU_TRA_LAI', N'QUA_HAN', N'DON_KENH_BAN', N'DON_TAM_GIU',
        N'KHONG_RO_KET_QUA', N'CHUA_CAU_HINH_TUYEN'));
    PRINT N'Đã nới CK_NotificationLog_ReasonCode: 15 → 17 mã.';
END;

SET @Def = (SELECT definition FROM sys.check_constraints WHERE name = N'CK_NotificationLog_ReasonCode' AND parent_object_id = OBJECT_ID(N'dbo.NotificationLog') AND is_disabled = 0 AND is_not_trusted = 0);
IF @Def IS NULL OR @Def NOT LIKE N'%KHONG_RO_KET_QUA%' OR @Def NOT LIKE N'%CHUA_CAU_HINH_TUYEN%' OR @Def NOT LIKE N'%DON_TAM_GIU%'
    THROW 52710, N'Ràng buộc sau khi đổi không đúng định nghĩa. ROLLBACK.', 1;

IF @DryRun = 1
BEGIN
    ROLLBACK TRAN;
    PRINT N'>>> CHẠY THỬ (@DryRun = 1): đã ROLLBACK, CSDL KHÔNG đổi.';
END
ELSE
BEGIN
    COMMIT TRAN;
    PRINT N'>>> ĐÃ CHẠY THẬT (COMMIT).';
END;

IF @DryRun = 0
BEGIN
    UPDATE adm.SchemaVersion SET LastAppliedAt = DATEADD(HOUR, 7, SYSUTCDATETIME()), RunCount = RunCount + 1, AppliedBy = SUSER_SNAME(), HostName = HOST_NAME()
    WHERE Script = N'2026-12-03_notification-log-reason-codes.sql';
    IF @@ROWCOUNT = 0
        INSERT INTO adm.SchemaVersion (Script, AppVersion, AppliedAt, LastAppliedAt)
        VALUES (N'2026-12-03_notification-log-reason-codes.sql', @AppVersion, DATEADD(HOUR, 7, SYSUTCDATETIME()), DATEADD(HOUR, 7, SYSUTCDATETIME()));
END;
