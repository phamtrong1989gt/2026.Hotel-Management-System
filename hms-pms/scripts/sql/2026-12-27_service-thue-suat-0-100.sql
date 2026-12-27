/*
   2026-12-27 — service-thue-suat-0-100 (PMS): NỚI ràng buộc CK_Service_TaxRate của dbo.Service từ danh sách 0 / 5 / 8 / 10 sang khoảng 0..100 (A-87, dev chốt 2026-11-22; R-02-10-10).
   Vì sao: A-87 đã đổi tệp bảng và mã, nhưng CSDL dựng TRƯỚC ngày đó chưa có script nào đổi theo ⇒ nhập thuế suất khác bốn giá trị cũ (vd 7%) thì phần mềm cho qua mà CSDL từ chối («lỗi hệ thống»).
   DDL nền: _contracts/_architecture/sql-table/Service.sql (đã đúng, không đổi). CSDL cài mới từ schema.current.sql đã đúng sẵn: chạy script này không đổi gì.

   CSDL ĐÍCH: OPER (CSDL NGHIỆP VỤ của PMS, vd HMS.OPER). KHÔNG chạy trên CSDL của máy chủ SSO (tự từ chối — dừng 52002).
   Nhóm: A (chỉ NỚI một CHECK — mọi dòng hợp lệ cũ vẫn hợp lệ). Chạy lặp an toàn: CÓ.
   MỘT giao dịch (XACT_ABORT ON, chờ khoá tối đa 30 giây). MẶC ĐỊNH @DryRun = 1: làm hết trong giao dịch rồi ROLLBACK.
   MÃ LỖI (THROW): 52001 sai bảng mã · 52002 chạy nhầm CSDL / thiếu bảng · 52003 chưa xác nhận CSDL · 52710 ràng buộc sau khi đổi không đúng định nghĩa.

   Chạy:  sqlcmd -S <máy> -d <CSDL nghiệp vụ> -E -b -I -f 65001 -i scripts\sql\2026-12-27_service-thue-suat-0-100.sql   (chạy ở thư mục repo hms-pms)
          SAO LƯU CSDL trước khi chạy thật. Trước đó SỬA @ConfirmDb = đúng tên CSDL; kiểm bằng @DryRun = 1; duyệt xong đặt @DryRun = 0.
   Rollback (KHÔNG tự chạy; chỉ khi chưa có dịch vụ nào mang thuế suất khác 0 / 5 / 8 / 10): dựng lại CK_Service_TaxRate CHECK (TaxRate IN (0, 5, 8, 10)).
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET LOCK_TIMEOUT 30000;
IF UNICODE(N'ồ') <> 7891 THROW 52001, N'Sai bang ma: chay lai bang sqlcmd -f 65001 -i <file>', 1;
IF OBJECT_ID(N'dbo.Service', N'U') IS NULL OR OBJECT_ID(N'adm.SchemaVersion', N'U') IS NULL
   OR OBJECT_ID(N'adm.IdpSession', N'U') IS NOT NULL OR OBJECT_ID(N'adm.App', N'U') IS NOT NULL
    THROW 52002, N'Chạy nhầm CSDL hoặc thiếu bảng: script chỉ chạy trên CSDL NGHIỆP VỤ của PMS (cần dbo.Service, adm.SchemaVersion; không có adm.App / adm.IdpSession). Không có gì bị đổi.', 1;

-- ⚠ BẮT BUỘC SỬA: đặt đúng tên CSDL nghiệp vụ. Để trống / sai tên → dừng, không đổi gì.
DECLARE @ConfirmDb   sysname       = N'';
DECLARE @DryRun      bit           = 1;                  -- MẶC ĐỊNH 1 = chạy thử (làm hết rồi ROLLBACK) · duyệt xong đặt 0 = chạy thật (COMMIT)
DECLARE @AppVersion  nvarchar(20)  = N'0.1.0';           -- ghi sổ adm.SchemaVersion — sửa theo bản phát hành của phần mềm

IF @ConfirmDb = N'' OR DB_NAME() <> @ConfirmDb
    THROW 52003, N'CHƯA XÁC NHẬN CSDL: sửa dòng khai báo @ConfirmDb = đúng tên CSDL nghiệp vụ (đang kết nối CSDL khác hoặc để trống). Không có gì bị đổi.', 1;

PRINT N'CSDL: ' + DB_NAME() + CASE WHEN @DryRun = 1 THEN N'  [CHẠY THỬ — sẽ ROLLBACK]' ELSE N'  [CHẠY THẬT]' END;

BEGIN TRAN;

-- So theo HÀNH VI của ràng buộc (định nghĩa SQL Server lưu lại khác chữ gốc): bản mới là khoảng 0..100, bản cũ là danh sách 0 / 5 / 8 / 10.
DECLARE @Def nvarchar(max) = (SELECT definition FROM sys.check_constraints WHERE name = N'CK_Service_TaxRate' AND parent_object_id = OBJECT_ID(N'dbo.Service'));
IF @Def IS NOT NULL AND @Def LIKE N'%>=(0)%' AND @Def LIKE N'%<=(100)%'
    PRINT N'Ràng buộc đã là khoảng 0..100 — không đổi gì.';
ELSE
BEGIN
    IF @Def IS NOT NULL
        ALTER TABLE dbo.Service DROP CONSTRAINT CK_Service_TaxRate;
    ALTER TABLE dbo.Service WITH CHECK ADD CONSTRAINT CK_Service_TaxRate CHECK (TaxRate BETWEEN 0 AND 100);
    PRINT N'Đã nới CK_Service_TaxRate: danh sách 0 / 5 / 8 / 10 → khoảng 0..100.';
END;

SET @Def = (SELECT definition FROM sys.check_constraints WHERE name = N'CK_Service_TaxRate' AND parent_object_id = OBJECT_ID(N'dbo.Service') AND is_disabled = 0 AND is_not_trusted = 0);
IF @Def IS NULL OR @Def NOT LIKE N'%>=(0)%' OR @Def NOT LIKE N'%<=(100)%'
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
    WHERE Script = N'2026-12-27_service-thue-suat-0-100.sql';
    IF @@ROWCOUNT = 0
        INSERT INTO adm.SchemaVersion (Script, AppVersion, AppliedAt, LastAppliedAt)
        VALUES (N'2026-12-27_service-thue-suat-0-100.sql', @AppVersion, DATEADD(HOUR, 7, SYSUTCDATETIME()), DATEADD(HOUR, 7, SYSUTCDATETIME()));
END;
