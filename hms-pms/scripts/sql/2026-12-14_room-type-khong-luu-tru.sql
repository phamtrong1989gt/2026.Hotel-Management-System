/*
   2026-12-14 — room-type-khong-luu-tru (PMS): THÊM cột dbo.RoomType.IsNonLodging — ô «Không lưu trú» của Loại phòng, dùng cho phòng cho thuê không ở qua đêm
   như hội trường (A-186, R-02-04-22; dev chốt 2026-12-14).
       dbo.RoomType.IsNonLodging  bit NOT NULL, mặc định 0 (DF_RoomType_IsNonLodging) — dòng cũ nhận 0 = phòng lưu trú như trước.
   Bật ô này thì Check-in không bắt khách kèm giấy tờ (R-06-05-32) và không lập hồ sơ khai báo lưu trú (R-07-01-52). Script KHÔNG tự bật cho loại phòng nào.

   Mã EF đi kèm: Domain/RoomType.cs · Persistence/Configurations/RoomTypeConfiguration.cs.
   DDL nền: _contracts/_architecture/sql-table/RoomType.sql · sql/schema.current.sql.
   THỨ TỰ TRIỂN KHAI: chạy script TRƯỚC khi chạy bản API mới (bản mới đọc / ghi cột này; thiếu cột ⇒ lỗi SQL «Invalid column name»).
   Bản API cũ chạy tiếp được sau script (cột có mặc định, bản cũ không nêu cột khi ghi).

   CSDL ĐÍCH: OPER (CSDL NGHIỆP VỤ của PMS, vd HMS.OPER). KHÔNG chạy trên CSDL của máy chủ SSO (tự từ chối nếu thấy adm.IdpSession / adm.App — dừng 52002).
   Nhóm: A (chỉ THÊM cột có mặc định). Chạy lặp an toàn: CÓ (IF COL_LENGTH IS NULL; cột đã có nhưng sai định nghĩa ⇒ dừng 52702, không đổi gì).
   MỘT giao dịch (XACT_ABORT ON, chờ khoá tối đa 30 giây). MẶC ĐỊNH @DryRun = 1: làm hết trong giao dịch rồi ROLLBACK.
   Phụ thuộc: bảng RoomType đã có + 2026-11-20_adm-tables-for-app-db.sql (adm.SchemaVersion).

   MÃ LỖI (THROW): 52001 sai bảng mã · 52002 chạy nhầm CSDL / thiếu bảng · 52003 chưa xác nhận CSDL · 52702 cột đã có nhưng sai định nghĩa · 52710 lược đồ sau khi thêm không đúng định nghĩa.

   Chạy:  sqlcmd -S <máy> -d <CSDL nghiệp vụ> -E -b -I -f 65001 -i scripts\sql\2026-12-14_room-type-khong-luu-tru.sql   (chạy ở thư mục repo hms-pms)
          SAO LƯU CSDL trước khi chạy thật. Trước đó SỬA @ConfirmDb = đúng tên CSDL; kiểm bằng @DryRun = 1; duyệt xong đặt @DryRun = 0.
   Rollback (KHÔNG tự chạy; mất giá trị ô «Không lưu trú» đã đặt, không mất dữ liệu khác):
          ALTER TABLE dbo.RoomType DROP CONSTRAINT DF_RoomType_IsNonLodging; ALTER TABLE dbo.RoomType DROP COLUMN IsNonLodging;
          DELETE FROM adm.SchemaVersion WHERE Script = N'2026-12-14_room-type-khong-luu-tru.sql';
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET LOCK_TIMEOUT 30000;
IF UNICODE(N'ồ') <> 7891 THROW 52001, N'Sai bang ma: chay lai bang sqlcmd -f 65001 -i <file>', 1;
IF OBJECT_ID(N'dbo.RoomType', N'U') IS NULL OR OBJECT_ID(N'adm.SchemaVersion', N'U') IS NULL
   OR OBJECT_ID(N'adm.IdpSession', N'U') IS NOT NULL OR OBJECT_ID(N'adm.App', N'U') IS NOT NULL
    THROW 52002, N'Chạy nhầm CSDL hoặc thiếu bảng: script chỉ chạy trên CSDL NGHIỆP VỤ của PMS (cần dbo.RoomType, adm.SchemaVersion; KHÔNG được có adm.IdpSession / adm.App của máy chủ SSO). Không có gì bị đổi.', 1;

-- ⚠ BẮT BUỘC SỬA: đặt đúng tên CSDL nghiệp vụ. Để trống / sai tên → dừng, không đổi gì.
DECLARE @ConfirmDb   sysname       = N'';
DECLARE @DryRun      bit           = 1;                  -- MẶC ĐỊNH 1 = chạy thử (làm hết rồi ROLLBACK) · duyệt xong đặt 0 = chạy thật (COMMIT)
DECLARE @AppVersion  nvarchar(20)  = N'0.1.0';           -- ghi sổ adm.SchemaVersion — sửa theo bản phát hành của phần mềm

IF @ConfirmDb = N'' OR DB_NAME() <> @ConfirmDb
    THROW 52003, N'CHƯA XÁC NHẬN CSDL: sửa dòng khai báo @ConfirmDb = đúng tên CSDL nghiệp vụ (đang kết nối CSDL khác hoặc để trống). Không có gì bị đổi.', 1;

BEGIN TRAN;

-- Cột đã có thì phải ĐÚNG bit NOT NULL; sai định nghĩa ⇒ dừng (không đổi gì).
IF COL_LENGTH(N'dbo.RoomType', N'IsNonLodging') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id = c.user_type_id WHERE c.object_id = OBJECT_ID(N'dbo.RoomType') AND c.name = N'IsNonLodging' AND t.name = N'bit' AND c.is_nullable = 0)
    THROW 52702, N'dbo.RoomType.IsNonLodging đã có nhưng không phải bit NOT NULL. Không có gì bị đổi.', 1;

IF COL_LENGTH(N'dbo.RoomType', N'IsNonLodging') IS NULL
BEGIN
    EXEC (N'ALTER TABLE dbo.RoomType ADD IsNonLodging bit NOT NULL CONSTRAINT DF_RoomType_IsNonLodging DEFAULT (0);');
    PRINT N'  + thêm dbo.RoomType.IsNonLodging (bit NOT NULL, mặc định 0)';
END
ELSE PRINT N'  = đã có dbo.RoomType.IsNonLodging';

-- kiểm cuối
IF NOT EXISTS (SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id = c.user_type_id
               WHERE c.object_id = OBJECT_ID(N'dbo.RoomType') AND c.name = N'IsNonLodging' AND t.name = N'bit' AND c.is_nullable = 0)
    THROW 52710, N'Lược đồ sau khi thêm không đúng định nghĩa (cần dbo.RoomType.IsNonLodging bit NOT NULL). Không có gì bị đổi.', 1;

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
    WHERE Script = N'2026-12-14_room-type-khong-luu-tru.sql';
    IF @@ROWCOUNT = 0
        INSERT INTO adm.SchemaVersion (Script, AppVersion, AppliedAt, LastAppliedAt)
        VALUES (N'2026-12-14_room-type-khong-luu-tru.sql', @AppVersion, DATEADD(HOUR, 7, SYSUTCDATETIME()), DATEADD(HOUR, 7, SYSUTCDATETIME()));
END;
