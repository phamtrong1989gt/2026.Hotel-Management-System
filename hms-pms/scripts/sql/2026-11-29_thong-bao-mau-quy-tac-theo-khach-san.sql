/*
   2026-11-29 — thong-bao-mau-quy-tac-theo-khach-san (PMS): mẫu và quy tắc thông báo chuyển sang THEO KHÁCH SẠN
   (A-101 điểm 2 — dev chốt 2026-11-29; F-14-01).
     dbo.NotificationTemplate.HotelId   int NULL  →  int NOT NULL
     dbo.NotificationRule.HotelId       int NULL  →  int NOT NULL
   DDL đích: tệp cùng tên bảng ở _contracts/_architecture/sql-table.
   KHÔNG đụng dbo.NotificationProviderConfig (A-101 bỏ khỏi đặc tả; bảng cũ để nguyên tới khi dev bảo xoá).

   CSDL ĐÍCH: OPER (CSDL NGHIỆP VỤ của PMS, vd HMS.OPER). KHÔNG chạy trên CSDL của máy chủ SSO (tự từ chối nếu thấy adm.IdpSession / adm.App — dừng 52002).
   Nhóm: C (ĐỔI lược đồ: ALTER COLUMN, tạo lại chỉ mục — ngoài luật «chỉ THÊM», được phép theo A-101). Còn dòng HotelId trống ⇒ dừng 52601, không đổi gì.
   Phụ thuộc: schema nghiệp vụ đã cài + 2026-11-20_adm-tables-for-app-db.sql (adm.SchemaVersion).
   Chạy lặp an toàn: CÓ — đã chuyển thì chỉ kiểm lại và ghi sổ thêm một lượt. MỘT giao dịch (XACT_ABORT ON, chờ khoá tối đa 30 giây).
   MẶC ĐỊNH @DryRun = 1: làm hết trong giao dịch rồi ROLLBACK.

   MÃ LỖI (THROW): 52001 sai bảng mã · 52002 chạy nhầm CSDL / thiếu bảng · 52003 chưa xác nhận CSDL · 52601 còn dòng HotelId trống ·
         52610 lược đồ sau chuyển không đúng định nghĩa.

   Chạy:  sqlcmd -S <máy> -d <CSDL nghiệp vụ> -E -b -I -f 65001 -i scripts\sql\2026-11-29_thong-bao-mau-quy-tac-theo-khach-san.sql   (chạy ở thư mục repo hms-pms)
          SAO LƯU CSDL trước khi chạy thật. Trước đó SỬA @ConfirmDb = đúng tên CSDL; kiểm bằng @DryRun = 1; duyệt xong đặt @DryRun = 0.
   Rollback (KHÔNG tự chạy): khôi phục từ bản sao lưu; hoặc ALTER COLUMN lại thành int NULL (bỏ và tạo lại cùng các chỉ mục).
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET LOCK_TIMEOUT 30000;
IF UNICODE(N'ồ') <> 7891 THROW 52001, N'Sai bang ma: chay lai bang sqlcmd -f 65001 -i <file>', 1;
IF OBJECT_ID(N'dbo.NotificationTemplate', N'U') IS NULL OR OBJECT_ID(N'dbo.NotificationRule', N'U') IS NULL
   OR OBJECT_ID(N'adm.SchemaVersion', N'U') IS NULL
   OR OBJECT_ID(N'adm.IdpSession', N'U') IS NOT NULL OR OBJECT_ID(N'adm.App', N'U') IS NOT NULL
    THROW 52002, N'Chạy nhầm CSDL hoặc thiếu bảng: script chỉ chạy trên CSDL NGHIỆP VỤ của PMS (cần NotificationTemplate, NotificationRule, adm.SchemaVersion; KHÔNG được có adm.IdpSession / adm.App của máy chủ SSO). Không có gì bị đổi.', 1;

-- ⚠ BẮT BUỘC SỬA: đặt đúng tên CSDL nghiệp vụ. Để trống / sai tên → dừng, không đổi gì.
DECLARE @ConfirmDb   sysname       = N'';
DECLARE @DryRun      bit           = 1;                  -- MẶC ĐỊNH 1 = chạy thử (làm hết rồi ROLLBACK) · duyệt xong đặt 0 = chạy thật (COMMIT)
DECLARE @AppVersion  nvarchar(20)  = N'0.1.0';           -- ghi sổ adm.SchemaVersion — sửa theo bản phát hành của phần mềm

IF @ConfirmDb = N'' OR DB_NAME() <> @ConfirmDb
    THROW 52003, N'CHƯA XÁC NHẬN CSDL: sửa dòng khai báo @ConfirmDb = đúng tên CSDL nghiệp vụ (đang kết nối CSDL khác hoặc để trống). Không có gì bị đổi.', 1;

DECLARE @Count int;

BEGIN TRAN;

-- khoá hai bảng tới hết giao dịch để không ai ghi thêm dòng HotelId trống giữa lúc kiểm và lúc đổi cột
SELECT @Count = COUNT(*) FROM dbo.NotificationTemplate WITH (TABLOCKX, HOLDLOCK) WHERE HotelId IS NULL;
IF @Count > 0
    THROW 52601, N'NotificationTemplate còn dòng HotelId trống (mẫu chung): gán khách sạn hoặc xoá trước khi chạy. Không có gì bị đổi.', 1;
SELECT @Count = COUNT(*) FROM dbo.NotificationRule WITH (TABLOCKX, HOLDLOCK) WHERE HotelId IS NULL;
IF @Count > 0
    THROW 52601, N'NotificationRule còn dòng HotelId trống (quy tắc chung): gán khách sạn hoặc xoá trước khi chạy. Không có gì bị đổi.', 1;

IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.NotificationTemplate') AND name = N'HotelId' AND is_nullable = 1)
BEGIN
    DROP INDEX IF EXISTS UX_NotificationTemplate_HotelId_Code ON dbo.NotificationTemplate;
    DROP INDEX IF EXISTS IX_NotificationTemplate_HotelId_TriggerCode_Channel ON dbo.NotificationTemplate;
    ALTER TABLE dbo.NotificationTemplate ALTER COLUMN HotelId int NOT NULL;
    PRINT N'  NotificationTemplate.HotelId → NOT NULL';
END;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.NotificationTemplate') AND name = N'UX_NotificationTemplate_HotelId_Code')
    CREATE UNIQUE NONCLUSTERED INDEX UX_NotificationTemplate_HotelId_Code ON dbo.NotificationTemplate (HotelId, Code);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.NotificationTemplate') AND name = N'IX_NotificationTemplate_HotelId_TriggerCode_Channel')
    CREATE NONCLUSTERED INDEX IX_NotificationTemplate_HotelId_TriggerCode_Channel ON dbo.NotificationTemplate (HotelId, TriggerCode, Channel);

IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.NotificationRule') AND name = N'HotelId' AND is_nullable = 1)
BEGIN
    DROP INDEX IF EXISTS UX_NotificationRule_HotelId_TriggerCode_Channel ON dbo.NotificationRule;
    ALTER TABLE dbo.NotificationRule ALTER COLUMN HotelId int NOT NULL;
    PRINT N'  NotificationRule.HotelId → NOT NULL';
END;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.NotificationRule') AND name = N'UX_NotificationRule_HotelId_TriggerCode_Channel')
    CREATE UNIQUE NONCLUSTERED INDEX UX_NotificationRule_HotelId_TriggerCode_Channel ON dbo.NotificationRule (HotelId, TriggerCode, Channel);

-- kiểm cuối
IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id IN (OBJECT_ID(N'dbo.NotificationTemplate'), OBJECT_ID(N'dbo.NotificationRule')) AND name = N'HotelId' AND is_nullable = 1)
   OR (SELECT COUNT(*) FROM sys.indexes WHERE object_id IN (OBJECT_ID(N'dbo.NotificationTemplate'), OBJECT_ID(N'dbo.NotificationRule'))
       AND name IN (N'UX_NotificationTemplate_HotelId_Code', N'IX_NotificationTemplate_HotelId_TriggerCode_Channel', N'UX_NotificationRule_HotelId_TriggerCode_Channel')) <> 3
    THROW 52610, N'Lược đồ sau chuyển không đúng định nghĩa. ROLLBACK.', 1;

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
    WHERE Script = N'2026-11-29_thong-bao-mau-quy-tac-theo-khach-san.sql';
    IF @@ROWCOUNT = 0
        INSERT INTO adm.SchemaVersion (Script, AppVersion, AppliedAt, LastAppliedAt)
        VALUES (N'2026-11-29_thong-bao-mau-quy-tac-theo-khach-san.sql', @AppVersion, DATEADD(HOUR, 7, SYSUTCDATETIME()), DATEADD(HOUR, 7, SYSUTCDATETIME()));
END;
