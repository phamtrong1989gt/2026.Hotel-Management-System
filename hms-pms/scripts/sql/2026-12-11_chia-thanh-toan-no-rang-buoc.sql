/*
   2026-12-11 — chia-thanh-toan-no-rang-buoc (PMS, «Chia cho các phòng»): nới HAI ràng buộc CHECK của sổ giao dịch để đánh dấu lệnh chia.
     CK_Transaction_ReferentType: thêm 4 (Split — phiếu gốc và dòng đảo của lệnh chia)
     CK_Transaction_PostMode    : thêm 2 (Split — dòng do lệnh chia sinh ra)
   Chỉ NỚI tập giá trị: không đụng dữ liệu, không đổi cột.

   CSDL ĐÍCH: OPER (CSDL nghiệp vụ). Nhóm: A (đổi lược đồ). Chạy lặp an toàn: CÓ. MỘT giao dịch. MẶC ĐỊNH @DryRun = 1: làm rồi ROLLBACK.
   Chạy:  sqlcmd -S <máy> -d <CSDL nghiệp vụ> -E -b -I -f 65001 -i scripts/sql/2026-12-11_chia-thanh-toan-no-rang-buoc.sql   (SAO LƯU trước khi chạy thật; sửa @ConfirmDb, @DryRun)
   Hoàn tác: chỉ khi CHƯA có lần chia nào — tạo lại hai CHECK với tập cũ (0,1,2,3) và (0,1).
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET LOCK_TIMEOUT 30000;
IF UNICODE(N'ồ') <> 7891 THROW 52001, N'Sai bang ma: chay lai bang sqlcmd -f 65001 -i <file>', 1;
IF OBJECT_ID(N'dbo.[Transaction]', N'U') IS NULL OR OBJECT_ID(N'adm.SchemaVersion', N'U') IS NULL OR OBJECT_ID(N'adm.App', N'U') IS NOT NULL
    THROW 52002, N'Chạy nhầm CSDL: script chỉ chạy trên CSDL NGHIỆP VỤ của PMS. Không có gì bị đổi.', 1;

DECLARE @ConfirmDb  sysname      = N'';   -- ⚠ BẮT BUỘC SỬA: đúng tên CSDL nghiệp vụ
DECLARE @DryRun     bit          = 1;     -- 1 = chạy thử (ROLLBACK) · 0 = chạy thật
DECLARE @AppVersion nvarchar(20) = N'0.1.0';
IF @ConfirmDb <> DB_NAME() THROW 52003, N'CHƯA XÁC NHẬN CSDL: sửa @ConfirmDb = đúng tên CSDL nghiệp vụ. Không có gì bị đổi.', 1;

BEGIN TRAN;
IF OBJECT_ID(N'dbo.CK_Transaction_ReferentType', N'C') IS NOT NULL
    ALTER TABLE dbo.[Transaction] DROP CONSTRAINT CK_Transaction_ReferentType;
ALTER TABLE dbo.[Transaction] WITH CHECK ADD CONSTRAINT CK_Transaction_ReferentType CHECK (ReferentType IS NULL OR ReferentType IN (0, 1, 2, 3, 4));

IF OBJECT_ID(N'dbo.CK_Transaction_PostMode', N'C') IS NOT NULL
    ALTER TABLE dbo.[Transaction] DROP CONSTRAINT CK_Transaction_PostMode;
ALTER TABLE dbo.[Transaction] WITH CHECK ADD CONSTRAINT CK_Transaction_PostMode CHECK (PostMode IS NULL OR PostMode IN (0, 1, 2));

SELECT name, definition FROM sys.check_constraints WHERE name IN (N'CK_Transaction_ReferentType', N'CK_Transaction_PostMode') ORDER BY name;
PRINT CASE WHEN @DryRun = 1 THEN N'[CHẠY THỬ — sẽ ROLLBACK]' ELSE N'[CHẠY THẬT]' END;

IF @DryRun = 1
    ROLLBACK;
ELSE
BEGIN
    UPDATE adm.SchemaVersion SET LastAppliedAt = DATEADD(HOUR, 7, SYSUTCDATETIME()), RunCount = RunCount + 1, AppliedBy = SUSER_SNAME(), HostName = HOST_NAME()
    WHERE Script = N'2026-12-11_chia-thanh-toan-no-rang-buoc.sql';
    IF @@ROWCOUNT = 0
        INSERT INTO adm.SchemaVersion (Script, AppVersion, AppliedAt, LastAppliedAt)
        VALUES (N'2026-12-11_chia-thanh-toan-no-rang-buoc.sql', @AppVersion, DATEADD(HOUR, 7, SYSUTCDATETIME()), DATEADD(HOUR, 7, SYSUTCDATETIME()));
    COMMIT;
END;
