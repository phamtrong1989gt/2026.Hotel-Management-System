/*
   2026-12-20 — PMS: nạp loại báo cáo và 18 báo cáo có sẵn vào module «Báo cáo» (D-CORE-206). Mỗi dòng trỏ một nguồn dữ liệu khai trong mã (PmsReportSources).

   ⛔ CHẠY TRÊN CSDL NGHIỆP VỤ CỦA PMS, SAU src/Core/scripts/sql/2026-12-20_report-center.sql (ba bảng adm.Report*).
   Chỉ THÊM dòng còn thiếu (loại theo tên, báo cáo theo mã); dòng đã có giữ nguyên tên / thứ tự / trạng thái người quản trị đã sửa. Chạy lại an toàn.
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
    THROW 52002, N'Chưa có bảng adm.Report*: chạy 2026-12-20_report-center.sql trước. Không có gì bị đổi.', 1;

DECLARE @ConfirmDb  sysname        = N'';
DECLARE @DryRun     bit            = 1;
DECLARE @AppVersion nvarchar(20)   = N'0.1.0';

IF @ConfirmDb = N'' OR DB_NAME() <> @ConfirmDb
    THROW 52003, N'CHƯA XÁC NHẬN CSDL: sửa dòng DECLARE @ConfirmDb = đúng tên CSDL của PMS.', 1;

PRINT N'CSDL: ' + DB_NAME() + CASE WHEN @DryRun = 1 THEN N'  [CHẠY THỬ — sẽ ROLLBACK]' ELSE N'  [CHẠY THẬT]' END;

DECLARE @Now datetime2 = DATEADD(HOUR, 7, SYSUTCDATETIME());
DECLARE @Cat TABLE (Name nvarchar(200) COLLATE DATABASE_DEFAULT NOT NULL PRIMARY KEY, SortOrder int NOT NULL);
INSERT @Cat (Name, SortOrder) VALUES
    (N'Doanh thu', 1),
    (N'Vận hành', 2),
    (N'Khách', 3);

DECLARE @Rep TABLE (Code nvarchar(64) COLLATE DATABASE_DEFAULT NOT NULL PRIMARY KEY, Name nvarchar(200) COLLATE DATABASE_DEFAULT NOT NULL,
                    Category nvarchar(200) COLLATE DATABASE_DEFAULT NOT NULL, SourceCode nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL, SortOrder int NOT NULL);
INSERT @Rep (Code, Name, Category, SourceCode, SortOrder) VALUES
    (N'doanh-thu-cong-suat', N'Công suất phòng', N'Doanh thu', N'pms.revenue.occupancy', 1),
    (N'doanh-thu-adr', N'Giá phòng bình quân (ADR)', N'Doanh thu', N'pms.revenue.adr', 2),
    (N'doanh-thu-revpar', N'Doanh thu trên phòng khả dụng (RevPAR)', N'Doanh thu', N'pms.revenue.revpar', 3),
    (N'doanh-thu-nhom-dich-vu', N'Doanh thu theo nhóm dịch vụ', N'Doanh thu', N'pms.revenue.service', 4),
    (N'doanh-thu-night-audit', N'Báo cáo Night Audit', N'Doanh thu', N'pms.revenue.night-audit', 5),
    (N'doanh-thu-nguon-khach', N'Doanh thu theo nguồn khách', N'Doanh thu', N'pms.revenue.source', 6),
    (N'van-hanh-guest-ledger', N'Guest Ledger', N'Vận hành', N'pms.operations.guest-ledger', 1),
    (N'van-hanh-city-ledger', N'City Ledger', N'Vận hành', N'pms.operations.city-ledger', 2),
    (N'van-hanh-tien-coc', N'Tiền cọc nhận trước', N'Vận hành', N'pms.operations.deposit', 3),
    (N'van-hanh-khach-den-di', N'Khách đến và đi', N'Vận hành', N'pms.operations.arrival', 4),
    (N'van-hanh-bao-cao-nhanh', N'Báo cáo nhanh cuối ngày', N'Vận hành', N'pms.operations.daily-flash', 5),
    (N'van-hanh-ton-kho', N'Tồn kho', N'Vận hành', N'pms.operations.stock', 6),
    (N'khach-quoc-tich', N'Khách theo quốc tịch và hạng khách', N'Khách', N'pms.guest.nationality', 1),
    (N'khach-huy-noshow', N'Tỷ lệ huỷ và NoShow', N'Khách', N'pms.guest.cancel', 2),
    (N'khach-so-dem', N'Số đêm lưu trú trung bình', N'Khách', N'pms.guest.stay-length', 3),
    (N'khach-dich-vu', N'Dịch vụ sử dụng', N'Khách', N'pms.guest.service-usage', 4),
    (N'khach-thanh-toan', N'Thanh toán của khách', N'Khách', N'pms.guest.payments', 5),
    (N'khach-theo-don', N'Báo cáo theo đơn', N'Khách', N'pms.guest.orders', 6);

BEGIN TRAN;

INSERT adm.ReportCategory (Name, SortOrder, IsActive, CreatedDate, CreatedUser)
SELECT c.Name, c.SortOrder, 1, @Now, 0 FROM @Cat c
WHERE NOT EXISTS (SELECT 1 FROM adm.ReportCategory x WHERE x.Name = c.Name);
PRINT N'1. adm.ReportCategory: thêm ' + CAST(@@ROWCOUNT AS nvarchar(20));

INSERT adm.ReportDefinition (Code, Name, Description, CategoryId, SourceCode, PresetJson, IsSystem, IsActive, SortOrder, CreatedDate, CreatedUser)
SELECT r.Code, r.Name, NULL, c.Id, r.SourceCode, NULL, 1, 1, r.SortOrder, @Now, 0
FROM @Rep r JOIN adm.ReportCategory c ON c.Name = r.Category
WHERE NOT EXISTS (SELECT 1 FROM adm.ReportDefinition x WHERE x.Code = r.Code);
PRINT N'2. adm.ReportDefinition: thêm ' + CAST(@@ROWCOUNT AS nvarchar(20));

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
    WHERE Script = N'2026-12-20_report-center-seed.sql';
    IF @@ROWCOUNT = 0
        INSERT INTO adm.SchemaVersion (Script, AppVersion, AppliedAt, LastAppliedAt) VALUES (N'2026-12-20_report-center-seed.sql', @AppVersion, @Now, @Now);
END
