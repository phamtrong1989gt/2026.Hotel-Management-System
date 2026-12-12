/*
   2026-12-12 — ca-ngay-he-thong (PMS): THÊM ba cột ngày hệ thống để màn Ca hiện «ngày hệ thống + giờ trong ngày» (Shift decisions #43, dev chốt 2026-12-12:
   «1 dòng 1/12 sao có thể cùng sổ với 11/12 được nhỉ»):
       dbo.Shift.BusinessDate            date NULL — ngày hệ thống lúc Mở ca
       dbo.Shift.ClosedBusinessDate      date NULL — ngày hệ thống lúc đóng ca (khác ngày mở khi ca băng qua Đóng ngày)
       dbo.ShiftCashMovement.BusinessDate date NULL — ngày hệ thống lúc ghi khoản nộp két / chi tiền mặt
   Giờ thật (OpenedAt, ClosedAt, CreatedDate) GIỮ NGUYÊN làm nhật ký; ba cột mới chỉ để HIỂN THỊ, KHÔNG so, KHÔNG chặn Mở ca / ghi khoản (R-10-01-4 vẫn đúng ở chỗ «không ERR-DAY»).
   Máy chủ chép từ TimeSystem (VW-01) lúc ghi; khách sạn chưa có dòng TimeSystem ⇒ để trống.
   DÒNG CŨ: để NULL (script KHÔNG đoán ngày cho dữ liệu có sẵn) — màn rơi về ngày giờ thật cho dòng trống.

   Mã EF đi kèm: Domain/Shift.cs · Domain/ShiftCashMovement.cs · Persistence/Configurations/ShiftConfiguration.cs · ShiftCashMovementConfiguration.cs (HasColumnType("date")).
   DDL nền: _contracts/_architecture/sql-table/Shift.sql · ShiftCashMovement.sql · sql/schema.current.sql.
   THỨ TỰ TRIỂN KHAI: chạy script TRƯỚC khi chạy bản API mới (bản mới đọc / ghi ba cột này; thiếu cột ⇒ lỗi SQL «Invalid column name»). Bản API cũ chạy tiếp được sau script (cột NULL, không dùng).

   CSDL ĐÍCH: OPER (CSDL NGHIỆP VỤ của PMS, vd HMS.OPER). KHÔNG chạy trên CSDL của máy chủ SSO (tự từ chối nếu thấy adm.IdpSession / adm.App — dừng 52002).
   Nhóm: A (chỉ THÊM cột có thể trống, không mặc định, không ràng buộc). Chạy lặp an toàn: CÓ (IF COL_LENGTH IS NULL; cột đã có nhưng sai kiểu ⇒ dừng 52702, không đổi gì).
   MỘT giao dịch (XACT_ABORT ON, chờ khoá tối đa 30 giây). MẶC ĐỊNH @DryRun = 1: làm hết trong giao dịch rồi ROLLBACK.
   Phụ thuộc: bảng Shift, ShiftCashMovement đã có + 2026-11-20_adm-tables-for-app-db.sql (adm.SchemaVersion).

   MÃ LỖI (THROW): 52001 sai bảng mã · 52002 chạy nhầm CSDL / thiếu bảng · 52003 chưa xác nhận CSDL · 52702 cột đã có nhưng sai kiểu (không phải date NULL) · 52710 lược đồ sau khi thêm không đúng định nghĩa.

   Chạy:  sqlcmd -S <máy> -d <CSDL nghiệp vụ> -E -b -I -f 65001 -i scripts\sql\2026-12-12_ca-ngay-he-thong.sql   (chạy ở thư mục repo hms-pms)
          SAO LƯU CSDL trước khi chạy thật. Trước đó SỬA @ConfirmDb = đúng tên CSDL; kiểm bằng @DryRun = 1; duyệt xong đặt @DryRun = 0.
          Sau khi chạy thật: xuất lại baseline / schema.current.sql theo quy trình của dự án (script KHÔNG tự làm).
   Rollback (KHÔNG tự chạy; mất giá trị ngày hệ thống đã ghi, không mất dữ liệu khác): ALTER TABLE dbo.Shift DROP COLUMN BusinessDate, ClosedBusinessDate;
          ALTER TABLE dbo.ShiftCashMovement DROP COLUMN BusinessDate; DELETE FROM adm.SchemaVersion WHERE Script = N'2026-12-12_ca-ngay-he-thong.sql';
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET LOCK_TIMEOUT 30000;
IF UNICODE(N'ồ') <> 7891 THROW 52001, N'Sai bang ma: chay lai bang sqlcmd -f 65001 -i <file>', 1;
IF OBJECT_ID(N'dbo.Shift', N'U') IS NULL OR OBJECT_ID(N'dbo.ShiftCashMovement', N'U') IS NULL OR OBJECT_ID(N'adm.SchemaVersion', N'U') IS NULL
   OR OBJECT_ID(N'adm.IdpSession', N'U') IS NOT NULL OR OBJECT_ID(N'adm.App', N'U') IS NOT NULL
    THROW 52002, N'Chạy nhầm CSDL hoặc thiếu bảng: script chỉ chạy trên CSDL NGHIỆP VỤ của PMS (cần dbo.Shift, dbo.ShiftCashMovement, adm.SchemaVersion; KHÔNG được có adm.IdpSession / adm.App của máy chủ SSO). Không có gì bị đổi.', 1;

-- ⚠ BẮT BUỘC SỬA: đặt đúng tên CSDL nghiệp vụ. Để trống / sai tên → dừng, không đổi gì.
DECLARE @ConfirmDb   sysname       = N'';
DECLARE @DryRun      bit           = 1;                  -- MẶC ĐỊNH 1 = chạy thử (làm hết rồi ROLLBACK) · duyệt xong đặt 0 = chạy thật (COMMIT)
DECLARE @AppVersion  nvarchar(20)  = N'0.1.0';           -- ghi sổ adm.SchemaVersion — sửa theo bản phát hành của phần mềm

IF @ConfirmDb = N'' OR DB_NAME() <> @ConfirmDb
    THROW 52003, N'CHƯA XÁC NHẬN CSDL: sửa dòng khai báo @ConfirmDb = đúng tên CSDL nghiệp vụ (đang kết nối CSDL khác hoặc để trống). Không có gì bị đổi.', 1;

BEGIN TRAN;

-- Cột đã có thì phải ĐÚNG kiểu date, cho phép trống; sai kiểu ⇒ dừng (không đổi gì).
IF COL_LENGTH(N'dbo.Shift', N'BusinessDate') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id = c.user_type_id WHERE c.object_id = OBJECT_ID(N'dbo.Shift') AND c.name = N'BusinessDate' AND t.name = N'date' AND c.is_nullable = 1)
    THROW 52702, N'dbo.Shift.BusinessDate đã có nhưng không phải date NULL. Không có gì bị đổi.', 1;
IF COL_LENGTH(N'dbo.Shift', N'ClosedBusinessDate') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id = c.user_type_id WHERE c.object_id = OBJECT_ID(N'dbo.Shift') AND c.name = N'ClosedBusinessDate' AND t.name = N'date' AND c.is_nullable = 1)
    THROW 52702, N'dbo.Shift.ClosedBusinessDate đã có nhưng không phải date NULL. Không có gì bị đổi.', 1;
IF COL_LENGTH(N'dbo.ShiftCashMovement', N'BusinessDate') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id = c.user_type_id WHERE c.object_id = OBJECT_ID(N'dbo.ShiftCashMovement') AND c.name = N'BusinessDate' AND t.name = N'date' AND c.is_nullable = 1)
    THROW 52702, N'dbo.ShiftCashMovement.BusinessDate đã có nhưng không phải date NULL. Không có gì bị đổi.', 1;

IF COL_LENGTH(N'dbo.Shift', N'BusinessDate') IS NULL
BEGIN
    EXEC (N'ALTER TABLE dbo.Shift ADD BusinessDate date NULL;');
    PRINT N'  + thêm dbo.Shift.BusinessDate (date NULL)';
END
ELSE PRINT N'  = đã có dbo.Shift.BusinessDate';

IF COL_LENGTH(N'dbo.Shift', N'ClosedBusinessDate') IS NULL
BEGIN
    EXEC (N'ALTER TABLE dbo.Shift ADD ClosedBusinessDate date NULL;');
    PRINT N'  + thêm dbo.Shift.ClosedBusinessDate (date NULL)';
END
ELSE PRINT N'  = đã có dbo.Shift.ClosedBusinessDate';

IF COL_LENGTH(N'dbo.ShiftCashMovement', N'BusinessDate') IS NULL
BEGIN
    EXEC (N'ALTER TABLE dbo.ShiftCashMovement ADD BusinessDate date NULL;');
    PRINT N'  + thêm dbo.ShiftCashMovement.BusinessDate (date NULL)';
END
ELSE PRINT N'  = đã có dbo.ShiftCashMovement.BusinessDate';

-- kiểm cuối: đủ ba cột, đúng kiểu date, cho phép trống
IF (SELECT COUNT(*) FROM sys.columns c JOIN sys.types t ON t.user_type_id = c.user_type_id
    WHERE t.name = N'date' AND c.is_nullable = 1
      AND ((c.object_id = OBJECT_ID(N'dbo.Shift') AND c.name IN (N'BusinessDate', N'ClosedBusinessDate'))
        OR (c.object_id = OBJECT_ID(N'dbo.ShiftCashMovement') AND c.name = N'BusinessDate'))) <> 3
    THROW 52710, N'Lược đồ sau khi thêm không đúng định nghĩa (cần Shift.BusinessDate, Shift.ClosedBusinessDate, ShiftCashMovement.BusinessDate đều date NULL). Không có gì bị đổi.', 1;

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
    WHERE Script = N'2026-12-12_ca-ngay-he-thong.sql';
    IF @@ROWCOUNT = 0
        INSERT INTO adm.SchemaVersion (Script, AppVersion, AppliedAt, LastAppliedAt)
        VALUES (N'2026-12-12_ca-ngay-he-thong.sql', @AppVersion, DATEADD(HOUR, 7, SYSUTCDATETIME()), DATEADD(HOUR, 7, SYSUTCDATETIME()));
END;
