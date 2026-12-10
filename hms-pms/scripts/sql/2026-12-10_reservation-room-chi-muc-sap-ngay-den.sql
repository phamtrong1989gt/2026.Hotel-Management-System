/*
   2026-12-10 — reservation-room-chi-muc-sap-ngay-den (PMS): THÊM chỉ mục thường IX_ReservationRoom_ReservationId_HotelId_CheckInTime ON dbo.ReservationRoom (ReservationId, HotelId, CheckInTime) —
   phục vụ SẮP XẾP danh sách đơn đặt phòng theo cột «Lưu trú» (Reservation F-06-01, dev chốt 2026-12-10 «làm mục 3», decisions #131). Ngày đến KHÔNG lưu trên đơn: là giờ nhận SỚM NHẤT của các phòng-đơn,
   nên câu sắp tính cho từng đơn của tập đã lọc:
       ORDER BY (SELECT MIN(r.CheckInTime) FROM dbo.ReservationRoom r WHERE r.ReservationId = x.Id AND r.HotelId = <khách sạn của yêu cầu>), x.Id
   (câu trên chỉ MINH HOẠ; HotelId do bộ lọc khách sạn của DbContext thêm vào.) Chỉ mục (ReservationId, HotelId, CheckInTime) cho phép lấy MIN bằng một lần SEEK mỗi đơn, không tra bảng.
   IX_ReservationRoom_ReservationId cũ GIỮ NGUYÊN (script chỉ THÊM).

   Mã EF đi kèm: Persistence/Configurations/ReservationRoomConfiguration.cs (HasIndex(ReservationId, HotelId, CheckInTime), cùng tên). DDL nền: _contracts/_architecture/sql-table/ReservationRoom.sql.
   Dữ liệu KHÔNG đổi, không cột mới, không khoá ngoại.
   THỨ TỰ TRIỂN KHAI: chạy trước hay sau bản API mới đều ĐÚNG KẾT QUẢ; thiếu chỉ mục thì sắp theo ngày đến chỉ chậm hơn.

   CSDL ĐÍCH: OPER (CSDL NGHIỆP VỤ của PMS, vd HMS.OPER). KHÔNG chạy trên CSDL của máy chủ SSO (tự từ chối nếu thấy adm.IdpSession / adm.App — dừng 52002).
   Nhóm: A (chỉ THÊM chỉ mục thường). Chạy lặp an toàn: CÓ (IF NOT EXISTS sys.indexes; chỉ mục cùng tên nhưng sai cột ⇒ dừng 52702, không đổi gì).
   BẢNG LỚN: tạo chỉ mục khoá lược đồ bảng trong lúc xây ⇒ CHẠY NGOÀI GIỜ CAO ĐIỂM (không dùng ONLINE = ON vì chỉ có ở bản Enterprise).
   MỘT giao dịch (XACT_ABORT ON, chờ khoá tối đa 30 giây). MẶC ĐỊNH @DryRun = 1: làm hết trong giao dịch rồi ROLLBACK.
   Phụ thuộc: bảng ReservationRoom đã có + 2026-11-20_adm-tables-for-app-db.sql (adm.SchemaVersion).

   MÃ LỖI (THROW): 52001 sai bảng mã · 52002 chạy nhầm CSDL / thiếu bảng · 52003 chưa xác nhận CSDL · 52702 chỉ mục cùng tên đã có nhưng sai cột / không phải chỉ mục không cụm ·
         52710 lược đồ sau khi thêm không đúng định nghĩa.

   Chạy:  sqlcmd -S <máy> -d <CSDL nghiệp vụ> -E -b -I -f 65001 -i scripts\sql\2026-12-10_reservation-room-chi-muc-sap-ngay-den.sql   (chạy ở thư mục repo hms-pms)
          SAO LƯU CSDL trước khi chạy thật. Trước đó SỬA @ConfirmDb = đúng tên CSDL; kiểm bằng @DryRun = 1; duyệt xong đặt @DryRun = 0.
          Sau khi chạy thật: xuất lại baseline / schema.current.sql theo quy trình của dự án (script KHÔNG tự làm).
   Rollback (KHÔNG tự chạy; chỉ mục thêm vào nên bỏ đi không mất dữ liệu): DROP INDEX IX_ReservationRoom_ReservationId_HotelId_CheckInTime ON dbo.ReservationRoom;
          DELETE FROM adm.SchemaVersion WHERE Script = N'2026-12-10_reservation-room-chi-muc-sap-ngay-den.sql';
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET LOCK_TIMEOUT 30000;
IF UNICODE(N'ồ') <> 7891 THROW 52001, N'Sai bang ma: chay lai bang sqlcmd -f 65001 -i <file>', 1;
IF OBJECT_ID(N'dbo.ReservationRoom', N'U') IS NULL OR OBJECT_ID(N'adm.SchemaVersion', N'U') IS NULL
   OR OBJECT_ID(N'adm.IdpSession', N'U') IS NOT NULL OR OBJECT_ID(N'adm.App', N'U') IS NOT NULL
    THROW 52002, N'Chạy nhầm CSDL hoặc thiếu bảng: script chỉ chạy trên CSDL NGHIỆP VỤ của PMS (cần dbo.ReservationRoom, adm.SchemaVersion; KHÔNG được có adm.IdpSession / adm.App của máy chủ SSO). Không có gì bị đổi.', 1;

-- ⚠ BẮT BUỘC SỬA: đặt đúng tên CSDL nghiệp vụ. Để trống / sai tên → dừng, không đổi gì.
DECLARE @ConfirmDb   sysname       = N'';
DECLARE @DryRun      bit           = 1;                  -- MẶC ĐỊNH 1 = chạy thử (làm hết rồi ROLLBACK) · duyệt xong đặt 0 = chạy thật (COMMIT)
DECLARE @AppVersion  nvarchar(20)  = N'0.1.0';           -- ghi sổ adm.SchemaVersion — sửa theo bản phát hành của phần mềm

IF @ConfirmDb = N'' OR DB_NAME() <> @ConfirmDb
    THROW 52003, N'CHƯA XÁC NHẬN CSDL: sửa dòng khai báo @ConfirmDb = đúng tên CSDL nghiệp vụ (đang kết nối CSDL khác hoặc để trống). Không có gì bị đổi.', 1;

BEGIN TRAN;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.ReservationRoom') AND name = N'IX_ReservationRoom_ReservationId_HotelId_CheckInTime')
BEGIN
    CREATE NONCLUSTERED INDEX IX_ReservationRoom_ReservationId_HotelId_CheckInTime ON dbo.ReservationRoom (ReservationId, HotelId, CheckInTime);   -- sắp danh sách đơn theo ngày đến
    PRINT N'  + thêm chỉ mục IX_ReservationRoom_ReservationId_HotelId_CheckInTime (ReservationId, HotelId, CheckInTime)';
END
ELSE
    PRINT N'  = đã có chỉ mục IX_ReservationRoom_ReservationId_HotelId_CheckInTime — kiểm định nghĩa';

-- kiểm cuối (cũng là chốt «cùng tên nhưng sai cột»): không cụm, không duy nhất, không lọc, đúng BA cột khoá theo thứ tự
IF NOT EXISTS (SELECT 1 FROM sys.indexes i
               WHERE i.object_id = OBJECT_ID(N'dbo.ReservationRoom') AND i.name = N'IX_ReservationRoom_ReservationId_HotelId_CheckInTime'
                 AND i.type = 2 AND i.is_unique = 0 AND i.has_filter = 0
                 AND (SELECT COUNT(*) FROM sys.index_columns k WHERE k.object_id = i.object_id AND k.index_id = i.index_id AND k.is_included_column = 0) = 3
                 AND (SELECT COUNT(*) FROM sys.index_columns ic JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
                      WHERE ic.object_id = i.object_id AND ic.index_id = i.index_id
                        AND ((ic.key_ordinal = 1 AND c.name = N'ReservationId') OR (ic.key_ordinal = 2 AND c.name = N'HotelId') OR (ic.key_ordinal = 3 AND c.name = N'CheckInTime'))) = 3)
    THROW 52710, N'Chỉ mục IX_ReservationRoom_ReservationId_HotelId_CheckInTime không đúng định nghĩa (cần không cụm, không duy nhất, không lọc, khoá ReservationId, HotelId, CheckInTime). Không có gì bị đổi.', 1;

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
    WHERE Script = N'2026-12-10_reservation-room-chi-muc-sap-ngay-den.sql';
    IF @@ROWCOUNT = 0
        INSERT INTO adm.SchemaVersion (Script, AppVersion, AppliedAt, LastAppliedAt)
        VALUES (N'2026-12-10_reservation-room-chi-muc-sap-ngay-den.sql', @AppVersion, DATEADD(HOUR, 7, SYSUTCDATETIME()), DATEADD(HOUR, 7, SYSUTCDATETIME()));
END;
