/*
   2026-12-21 — hotel-logo-image (PMS): THÊM cột dbo.Hotel.LogoImage nvarchar(max) NULL — ẢNH LOGO NHÚNG của khách sạn (chuỗi `data:image/png;base64,…` hoặc `data:image/jpeg;base64,…`).
   Dev chốt 2026-12-21 («oke theo đề xuất, logo lấy từ hồ sơ khách sạn»): form khách sạn chọn ảnh bằng ô chọn ảnh của khung, báo cáo in qua Report Service lấy logo của khách sạn đang chọn
   (F-02-01 R-02-01-9, OQ-M02-009 đóng; module Hotel decisions #29). Luật loại / cỡ ảnh do MÁY CHỦ kiểm khi lưu (chỉ PNG / JPEG, ≤ 100.000 ký tự, chữ ký tệp khớp) — KHÔNG có CHECK ở CSDL.

   CHỈ THÊM: một cột cho phép NULL (thao tác chỉ đổi siêu dữ liệu, không ghi lại dòng nào). Cột `Logo` nvarchar(200) (đường dẫn cũ) GIỮ NGUYÊN, không xoá, không đổi — hợp đồng API cũ vẫn đọc được.
   Mã EF đi kèm: Domain/Hotel.cs + Persistence/Configurations/HotelConfiguration.cs (chặng BE của lượt này). Thứ tự: chạy script NÀY TRƯỚC khi chạy bản API mới đọc / ghi cột (thiếu cột ⇒ lỗi SQL
   «Invalid column name 'LogoImage'»); bản API cũ chạy tiếp được vì EF liệt kê cột tường minh, không SELECT *. Không view nào trong schema rpt đọc dbo.Hotel nên báo cáo tự tạo không bị ảnh hưởng.
   DDL nền: _contracts/_architecture/sql-table/Hotel.sql (đã thêm cột cùng lượt) và sql/schema.current.sql (sinh lại).

   CSDL ĐÍCH: OPER (CSDL NGHIỆP VỤ của PMS, vd HMS.OPER). KHÔNG chạy trên CSDL của máy chủ SSO (tự từ chối nếu thấy adm.IdpSession / adm.App — dừng 52002).
   Nhóm: A (chỉ THÊM cột NULL; KHÔNG khoá ngoại — A-60; KHÔNG đổi dữ liệu). Chạy lặp an toàn: CÓ (đã có cột ⇒ không đổi gì, chỉ kiểm lại kiểu). MỘT giao dịch (XACT_ABORT ON, chờ khoá tối đa 30 giây).
   MẶC ĐỊNH @DryRun = 1: làm hết trong giao dịch rồi ROLLBACK. Phụ thuộc: bảng dbo.Hotel + 2026-11-20_adm-tables-for-app-db.sql (adm.SchemaVersion).
   Cột nvarchar(max): đừng đọc cả thực thể Hotel ở đường nóng khi dựng mã (mỗi lần có thể kéo tới ~200 KB) — mã BE chiếu / tách cột; ngoài phạm vi script.

   MÃ LỖI (THROW): 52001 sai bảng mã · 52002 chạy nhầm CSDL / thiếu bảng · 52003 chưa xác nhận CSDL · 52720 cột sau khi thêm không đúng kiểu (nvarchar(max), cho phép NULL).

   Chạy:  sqlcmd -S <máy> -d <CSDL nghiệp vụ> -E -b -I -f 65001 -i scripts\sql\2026-12-21_hotel-logo-image.sql   (chạy ở thư mục repo hms-pms)
          SAO LƯU CSDL trước khi chạy thật. Trước đó SỬA @ConfirmDb = đúng tên CSDL; kiểm bằng @DryRun = 1; duyệt xong đặt @DryRun = 0.
   Kiểm sau khi chạy thật:  SELECT name, system_type_id, max_length, is_nullable FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.Hotel') AND name IN (N'Logo', N'LogoImage');
          → Logo: nvarchar max_length 400 (200 ký tự), NULL · LogoImage: nvarchar max_length -1, is_nullable 1.
   Rollback (KHÔNG tự chạy; MẤT ảnh logo đã lưu — xuất ra trước nếu cần):  ALTER TABLE dbo.Hotel DROP COLUMN LogoImage;
          DELETE FROM adm.SchemaVersion WHERE Script = N'2026-12-21_hotel-logo-image.sql';
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET LOCK_TIMEOUT 30000;
IF UNICODE(N'ồ') <> 7891 THROW 52001, N'Sai bang ma: chay lai bang sqlcmd -f 65001 -i <file>', 1;
IF OBJECT_ID(N'dbo.Hotel', N'U') IS NULL OR OBJECT_ID(N'adm.SchemaVersion', N'U') IS NULL
   OR OBJECT_ID(N'adm.IdpSession', N'U') IS NOT NULL OR OBJECT_ID(N'adm.App', N'U') IS NOT NULL
    THROW 52002, N'Chạy nhầm CSDL hoặc thiếu bảng: script chỉ chạy trên CSDL NGHIỆP VỤ của PMS (cần dbo.Hotel, adm.SchemaVersion; không có adm.App / adm.IdpSession). Không có gì bị đổi.', 1;

-- ⚠ BẮT BUỘC SỬA: đặt đúng tên CSDL nghiệp vụ. Để trống / sai tên → dừng, không đổi gì.
DECLARE @ConfirmDb   sysname       = N'';
DECLARE @DryRun      bit           = 1;                  -- MẶC ĐỊNH 1 = chạy thử (làm hết rồi ROLLBACK) · duyệt xong đặt 0 = chạy thật (COMMIT)
DECLARE @AppVersion  nvarchar(20)  = N'0.1.0';           -- ghi sổ adm.SchemaVersion — sửa theo bản phát hành của phần mềm

IF @ConfirmDb = N'' OR DB_NAME() <> @ConfirmDb
    THROW 52003, N'CHƯA XÁC NHẬN CSDL: sửa dòng khai báo @ConfirmDb = đúng tên CSDL nghiệp vụ (đang kết nối CSDL khác hoặc để trống). Không có gì bị đổi.', 1;

PRINT N'CSDL: ' + DB_NAME() + CASE WHEN @DryRun = 1 THEN N'  [CHẠY THỬ — sẽ ROLLBACK]' ELSE N'  [CHẠY THẬT]' END;

BEGIN TRAN;

-- 1. Cột ảnh logo nhúng (idempotent theo COL_LENGTH; nvarchar(max) ⇒ COL_LENGTH trả -1, vẫn khác NULL khi cột đã có).
IF COL_LENGTH(N'dbo.Hotel', N'LogoImage') IS NULL
BEGIN
    ALTER TABLE dbo.Hotel ADD LogoImage nvarchar(max) NULL;   -- ảnh logo nhúng PNG / JPEG (R-02-01-9); trống = không có logo; luật loại / cỡ ở máy chủ
    PRINT N'1. Đã thêm dbo.Hotel.LogoImage nvarchar(max) NULL.';
END
ELSE
    PRINT N'1. = dbo.Hotel.LogoImage đã có — không đổi.';

-- 2. Kiểm kiểu SAU khi thêm (tra siêu dữ liệu — không gọi tên cột trực tiếp để lô lệnh không lỗi biên dịch khi cột vừa được thêm cùng lô).
DECLARE @TypeName sysname, @MaxLen smallint, @IsNull bit;
SELECT @TypeName = TYPE_NAME(c.system_type_id), @MaxLen = c.max_length, @IsNull = c.is_nullable
FROM sys.columns AS c
WHERE c.object_id = OBJECT_ID(N'dbo.Hotel') AND c.name = N'LogoImage';
IF @TypeName IS NULL OR @TypeName <> N'nvarchar' OR @MaxLen <> -1 OR @IsNull <> 1
    THROW 52720, N'dbo.Hotel.LogoImage không đúng kiểu (cần nvarchar(max), cho phép NULL). ROLLBACK, không đổi gì.', 1;
PRINT N'2. Kiểm kiểu: LogoImage nvarchar(max) NULL — đúng.';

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
    WHERE Script = N'2026-12-21_hotel-logo-image.sql';
    IF @@ROWCOUNT = 0
        INSERT INTO adm.SchemaVersion (Script, AppVersion, AppliedAt, LastAppliedAt)
        VALUES (N'2026-12-21_hotel-logo-image.sql', @AppVersion, DATEADD(HOUR, 7, SYSUTCDATETIME()), DATEADD(HOUR, 7, SYSUTCDATETIME()));
END;
