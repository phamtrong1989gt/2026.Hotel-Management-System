/*
   2026-12-27 — goi-gia-cot-cho (PMS): THÊM cột chờ RatePlanId int NULL vào dbo.TicketPriceForDay, dbo.ReservationRoom, dbo.ReservationRoomPrice (A-237 mục 8, dev chốt 2026-12-27; review K6-3 bước 1).
   Vì sao: phần mềm chưa có gói giá. Thêm cột từ bây giờ thì khi mở gói giá không phải điền ngược cho mọi đêm đã chốt. NULL = gói mặc định; phần mềm chưa ghi và chưa đọc cột này.
   DDL nền: _contracts/_architecture/sql-table/{TicketPriceForDay,ReservationRoom,ReservationRoomPrice}.sql. CSDL cài mới từ schema.current.sql đã có sẵn: chạy script này không đổi gì.

   CSDL ĐÍCH: OPER (CSDL NGHIỆP VỤ của PMS, vd HMS.OPER). KHÔNG chạy trên CSDL của máy chủ SSO (tự từ chối — dừng 52002).
   Nhóm: A (chỉ THÊM cột cho phép trống; không chép dữ liệu, không khoá bảng lâu). Chạy lặp an toàn: CÓ.
   PHẢI chạy TRƯỚC khi đưa bản API có A-237 lên: mô hình EF đã khai cột, thiếu cột thì mọi lệnh đọc đơn và bảng giá báo lỗi.
   MỘT giao dịch (XACT_ABORT ON, chờ khoá tối đa 30 giây). MẶC ĐỊNH @DryRun = 1: làm hết trong giao dịch rồi ROLLBACK.
   MÃ LỖI (THROW): 52001 sai bảng mã · 52002 chạy nhầm CSDL / thiếu bảng · 52003 chưa xác nhận CSDL · 52720 cột sau khi chạy không đúng kiểu.

   Chạy:  sqlcmd -S <máy> -d <CSDL nghiệp vụ> -E -b -I -f 65001 -i scripts\sql\2026-12-27_goi-gia-cot-cho.sql   (chạy ở thư mục repo hms-pms)
          SAO LƯU CSDL trước khi chạy thật. Trước đó SỬA @ConfirmDb = đúng tên CSDL; kiểm bằng @DryRun = 1; duyệt xong đặt @DryRun = 0.
   Rollback (KHÔNG tự chạy; chỉ khi bản API cũ hơn A-237 đang chạy và cả ba cột còn trống): ALTER TABLE … DROP COLUMN RatePlanId ở ba bảng.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET LOCK_TIMEOUT 30000;
IF UNICODE(N'ồ') <> 7891 THROW 52001, N'Sai bang ma: chay lai bang sqlcmd -f 65001 -i <file>', 1;
IF OBJECT_ID(N'dbo.TicketPriceForDay', N'U') IS NULL OR OBJECT_ID(N'dbo.ReservationRoom', N'U') IS NULL OR OBJECT_ID(N'dbo.ReservationRoomPrice', N'U') IS NULL OR OBJECT_ID(N'adm.SchemaVersion', N'U') IS NULL
   OR OBJECT_ID(N'adm.IdpSession', N'U') IS NOT NULL OR OBJECT_ID(N'adm.App', N'U') IS NOT NULL
    THROW 52002, N'Chạy nhầm CSDL hoặc thiếu bảng: script chỉ chạy trên CSDL NGHIỆP VỤ của PMS (cần dbo.TicketPriceForDay, dbo.ReservationRoom, dbo.ReservationRoomPrice, adm.SchemaVersion; không có adm.App / adm.IdpSession). Không có gì bị đổi.', 1;

-- ⚠ BẮT BUỘC SỬA: đặt đúng tên CSDL nghiệp vụ. Để trống / sai tên → dừng, không đổi gì.
DECLARE @ConfirmDb   sysname       = N'';
DECLARE @DryRun      bit           = 1;                  -- MẶC ĐỊNH 1 = chạy thử (làm hết rồi ROLLBACK) · duyệt xong đặt 0 = chạy thật (COMMIT)
DECLARE @AppVersion  nvarchar(20)  = N'0.1.0';           -- ghi sổ adm.SchemaVersion — sửa theo bản phát hành của phần mềm

IF @ConfirmDb = N'' OR DB_NAME() <> @ConfirmDb
    THROW 52003, N'CHƯA XÁC NHẬN CSDL: sửa dòng khai báo @ConfirmDb = đúng tên CSDL nghiệp vụ (đang kết nối CSDL khác hoặc để trống). Không có gì bị đổi.', 1;

PRINT N'CSDL: ' + DB_NAME() + CASE WHEN @DryRun = 1 THEN N'  [CHẠY THỬ — sẽ ROLLBACK]' ELSE N'  [CHẠY THẬT]' END;

BEGIN TRAN;

IF COL_LENGTH(N'dbo.TicketPriceForDay', N'RatePlanId') IS NULL    BEGIN ALTER TABLE dbo.TicketPriceForDay    ADD RatePlanId int NULL; PRINT N'Đã thêm TicketPriceForDay.RatePlanId.'; END;
IF COL_LENGTH(N'dbo.ReservationRoom', N'RatePlanId') IS NULL      BEGIN ALTER TABLE dbo.ReservationRoom      ADD RatePlanId int NULL; PRINT N'Đã thêm ReservationRoom.RatePlanId.'; END;
IF COL_LENGTH(N'dbo.ReservationRoomPrice', N'RatePlanId') IS NULL BEGIN ALTER TABLE dbo.ReservationRoomPrice ADD RatePlanId int NULL; PRINT N'Đã thêm ReservationRoomPrice.RatePlanId.'; END;

IF (SELECT COUNT(*) FROM sys.columns c WHERE c.name = N'RatePlanId' AND c.is_nullable = 1 AND TYPE_NAME(c.user_type_id) = N'int'
      AND c.object_id IN (OBJECT_ID(N'dbo.TicketPriceForDay'), OBJECT_ID(N'dbo.ReservationRoom'), OBJECT_ID(N'dbo.ReservationRoomPrice'))) <> 3
    THROW 52720, N'Cột RatePlanId ở ba bảng không đúng kiểu int cho phép trống. ROLLBACK.', 1;
PRINT N'Đủ ba cột RatePlanId (int, cho phép trống).';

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
    WHERE Script = N'2026-12-27_goi-gia-cot-cho.sql';
    IF @@ROWCOUNT = 0
        INSERT INTO adm.SchemaVersion (Script, AppVersion, AppliedAt, LastAppliedAt)
        VALUES (N'2026-12-27_goi-gia-cot-cho.sql', @AppVersion, DATEADD(HOUR, 7, SYSUTCDATETIME()), DATEADD(HOUR, 7, SYSUTCDATETIME()));
END;
