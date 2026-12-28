/*
   2026-12-28 — PMS: thêm HAI báo cáo vào màn «Báo cáo» (dev 28/12/2026: chỉ dùng một loại báo cáo): «Đối chiếu doanh thu và hoá đơn» và «Kiểm soát nội bộ».
   Mỗi dòng trỏ một nguồn dữ liệu khai trong mã (PmsReportSources).

   ⛔ CHẠY TRÊN CSDL NGHIỆP VỤ CỦA PMS, SAU 2026-12-20_report-center-seed.sql, cùng lúc hoặc sau bản API có hai nguồn này (bản API cũ thì mở hai báo cáo báo không có nguồn).
   Chỉ THÊM dòng còn thiếu (theo mã); dòng đã có giữ nguyên tên / thứ tự / trạng thái người quản trị đã sửa. Chạy lại an toàn.
   Người xem «Đối chiếu doanh thu và hoá đơn» cần quyền RevenueReport/Reconciliation (sso-132); «Kiểm soát nội bộ» cần OperationsReport/Print. Script KHÔNG cấp quyền.
   Hoàn tác (KHÔNG tự chạy): xoá hai dòng adm.ReportDefinition theo mã ở bảng @Rep.
   Chạy: sqlcmd -S <máy> -d <CSDL PMS> -E -b -I -f 65001 -i <tệp> — sửa @ConfirmDb; @DryRun = 1 chạy thử, 0 chạy thật.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
IF UNICODE(N'ồ') <> 7891 THROW 52001, N'Sai bang ma: chay lai bang sqlcmd -f 65001 -i <file>', 1;
IF OBJECT_ID(N'adm.App', N'U') IS NOT NULL
    THROW 52002, N'Chạy nhầm CSDL: đây là CSDL của máy chủ SSO. Không có gì bị đổi.', 1;
IF OBJECT_ID(N'adm.ReportCategory', N'U') IS NULL OR OBJECT_ID(N'adm.ReportDefinition', N'U') IS NULL
    THROW 52002, N'Chưa có bảng adm.Report*: chạy 2026-12-20_report-center.sql của lõi trước. Không có gì bị đổi.', 1;

DECLARE @ConfirmDb  sysname        = N'';
DECLARE @DryRun     bit            = 1;
DECLARE @AppVersion nvarchar(20)   = N'0.1.0';

IF @ConfirmDb = N'' OR DB_NAME() <> @ConfirmDb
    THROW 52003, N'CHƯA XÁC NHẬN CSDL: sửa dòng DECLARE @ConfirmDb = đúng tên CSDL của PMS.', 1;

PRINT N'CSDL: ' + DB_NAME() + CASE WHEN @DryRun = 1 THEN N'  [CHẠY THỬ — sẽ ROLLBACK]' ELSE N'  [CHẠY THẬT]' END;

DECLARE @Now datetime2 = DATEADD(HOUR, 7, SYSUTCDATETIME());
DECLARE @Rep TABLE (Code nvarchar(64) COLLATE DATABASE_DEFAULT NOT NULL PRIMARY KEY, Name nvarchar(200) COLLATE DATABASE_DEFAULT NOT NULL,
                    Sibling nvarchar(64) COLLATE DATABASE_DEFAULT NOT NULL, SourceCode nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL, SortOrder int NOT NULL, CategoryId int NULL);
-- Loại báo cáo lấy theo báo cáo CÙNG NHÓM đã có (Sibling), không theo tên loại: người quản trị đổi được tên loại.
INSERT @Rep (Code, Name, Sibling, SourceCode, SortOrder) VALUES
    (N'doanh-thu-doi-chieu-hoa-don', N'Đối chiếu doanh thu và hoá đơn', N'doanh-thu-adr', N'pms.revenue.reconciliation', 7),
    (N'van-hanh-kiem-soat-noi-bo', N'Kiểm soát nội bộ', N'van-hanh-ton-kho', N'pms.operations.internal-control', 7);
UPDATE r SET CategoryId = x.CategoryId FROM @Rep r JOIN adm.ReportDefinition x ON x.Code = r.Sibling;

IF EXISTS (SELECT 1 FROM @Rep WHERE CategoryId IS NULL)
    THROW 52004, N'Chưa có các báo cáo nạp lần đầu: chạy 2026-12-20_report-center-seed.sql trước. Không có gì bị đổi.', 1;

BEGIN TRAN;

INSERT adm.ReportDefinition (Code, Name, Description, CategoryId, SourceCode, PresetJson, IsSystem, IsActive, SortOrder, CreatedDate, CreatedUser)
SELECT r.Code, r.Name, NULL, r.CategoryId, r.SourceCode, NULL, 1, 1, r.SortOrder, @Now, 0
FROM @Rep r
WHERE NOT EXISTS (SELECT 1 FROM adm.ReportDefinition x WHERE x.Code = r.Code);
PRINT N'1. adm.ReportDefinition: thêm ' + CAST(@@ROWCOUNT AS nvarchar(20));

IF EXISTS (SELECT 1 FROM @Rep r WHERE NOT EXISTS (SELECT 1 FROM adm.ReportDefinition x WHERE x.Code = r.Code))
    THROW 52009, N'Kiểm lại cuối: còn báo cáo chưa nạp được. Đã ROLLBACK.', 1;

IF @DryRun = 1
BEGIN
    ROLLBACK TRAN;
    PRINT N'>>> CHẠY THỬ (@DryRun = 1): đã ROLLBACK, CSDL KHÔNG đổi.';
END
ELSE
BEGIN
    COMMIT TRAN;
    PRINT N'>>> ĐÃ CHẠY THẬT (COMMIT).';
END

IF @DryRun = 0 AND OBJECT_ID(N'adm.SchemaVersion', N'U') IS NOT NULL
BEGIN
    UPDATE adm.SchemaVersion SET LastAppliedAt = @Now, RunCount = RunCount + 1, AppliedBy = SUSER_SNAME(), HostName = HOST_NAME()
    WHERE Script = N'2026-12-28_report-center-seed-bo-sung.sql';
    IF @@ROWCOUNT = 0
        INSERT INTO adm.SchemaVersion (Script, AppVersion, AppliedAt, LastAppliedAt) VALUES (N'2026-12-28_report-center-seed-bo-sung.sql', @AppVersion, @Now, @Now);
END
