/*
   2026-12-09 — tat-bat-buoc-ma-tham-chieu (PMS, dev: «không ép mã tham chiếu»): tắt «Bắt buộc mã tham chiếu thanh toán» của NĂM dịch vụ thanh toán bộ chuẩn
   (TT_CHUYEN_KHOAN · TT_THE · TT_QR_VI · DC_CHUYEN_KHOAN · HT_CHUYEN_KHOAN) ở mọi khách sạn. Dịch vụ do khách sạn tự thêm KHÔNG bị đụng; công tắc cấu hình vẫn còn.

   CSDL ĐÍCH: OPER (CSDL nghiệp vụ). Nhóm: B (SỬA dữ liệu). Chạy lặp an toàn: CÓ. MỘT giao dịch. MẶC ĐỊNH @DryRun = 1: làm rồi ROLLBACK.
   Chạy:  sqlcmd -S <máy> -d <CSDL nghiệp vụ> -E -b -I -f 65001 -i scripts/sql/2026-12-09_tat-bat-buoc-ma-tham-chieu.sql   (SAO LƯU trước khi chạy thật; sửa @ConfirmDb, @DryRun)
   Hoàn tác: bật lại công tắc ở màn Dịch vụ, hoặc khôi phục từ bản sao lưu.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET LOCK_TIMEOUT 30000;
IF UNICODE(N'ồ') <> 7891 THROW 52001, N'Sai bang ma: chay lai bang sqlcmd -f 65001 -i <file>', 1;
IF OBJECT_ID(N'dbo.Service', N'U') IS NULL OR OBJECT_ID(N'adm.SchemaVersion', N'U') IS NULL OR OBJECT_ID(N'adm.App', N'U') IS NOT NULL
    THROW 52002, N'Chạy nhầm CSDL: script chỉ chạy trên CSDL NGHIỆP VỤ của PMS. Không có gì bị đổi.', 1;

DECLARE @ConfirmDb  sysname      = N'';   -- ⚠ BẮT BUỘC SỬA: đúng tên CSDL nghiệp vụ
DECLARE @DryRun     bit          = 1;     -- 1 = chạy thử (ROLLBACK) · 0 = chạy thật
DECLARE @AppVersion nvarchar(20) = N'0.1.0';
IF @ConfirmDb <> DB_NAME() THROW 52003, N'CHƯA XÁC NHẬN CSDL: sửa @ConfirmDb = đúng tên CSDL nghiệp vụ. Không có gì bị đổi.', 1;

BEGIN TRAN;
UPDATE dbo.Service SET RequirePaymentRef = 0
WHERE RequirePaymentRef = 1 AND Code IN (N'TT_CHUYEN_KHOAN', N'TT_THE', N'TT_QR_VI', N'DC_CHUYEN_KHOAN', N'HT_CHUYEN_KHOAN');
PRINT N'Số dịch vụ được tắt: ' + CAST(@@ROWCOUNT AS nvarchar(10)) + CASE WHEN @DryRun = 1 THEN N'  [CHẠY THỬ — sẽ ROLLBACK]' ELSE N'  [CHẠY THẬT]' END;

IF @DryRun = 1
    ROLLBACK;
ELSE
BEGIN
    UPDATE adm.SchemaVersion SET LastAppliedAt = DATEADD(HOUR, 7, SYSUTCDATETIME()), RunCount = RunCount + 1, AppliedBy = SUSER_SNAME(), HostName = HOST_NAME()
    WHERE Script = N'2026-12-09_tat-bat-buoc-ma-tham-chieu.sql';
    IF @@ROWCOUNT = 0
        INSERT INTO adm.SchemaVersion (Script, AppVersion, AppliedAt, LastAppliedAt)
        VALUES (N'2026-12-09_tat-bat-buoc-ma-tham-chieu.sql', @AppVersion, DATEADD(HOUR, 7, SYSUTCDATETIME()), DATEADD(HOUR, 7, SYSUTCDATETIME()));
    COMMIT;
END;
