/*
   2026-12-28 — transaction-chi-muc-so-du-bill (PMS): MỞ RỘNG phần INCLUDE của chỉ mục IX_Transaction_HotelId_ReservationId ON dbo.[Transaction] (HotelId, ReservationId, FolioReservationRoomId, Page):
   INCLUDE (Total) → INCLUDE (Total, Nature, PaymentKind) — để câu đọc số dư từng bill của một đơn (TransactionRepository: FolioReservationRoomId, Page, Nature, PaymentKind, Total) lấy đủ cột ngay trong chỉ mục.
   Câu này chạy trong MỌI lệnh ghi Folio, sau khi đã thêm dòng mới. Thiếu hai cột, máy chủ quét cả bảng khi bảng còn nhỏ và chạm vào dòng CHƯA lưu của quầy khác: hai quầy ghi dịch vụ vào hai đơn khác nhau
   khoá chéo nhau, một quầy bị báo bận (bộ kiểm scripts/e2e, A-238).

   Mã EF đi kèm: Persistence/Configurations/TransactionConfiguration.cs (HasIndex cùng tên, chú thích SqlServer:Include). DDL nền: _contracts/_architecture/sql-table/Transaction.sql.
   Dữ liệu KHÔNG đổi, không cột mới, không khoá ngoại, cột khoá của chỉ mục giữ nguyên.
   THỨ TỰ TRIỂN KHAI: chạy trước hay sau bản API mới đều ĐÚNG KẾT QUẢ; thiếu script thì vẫn có thể khoá chéo khi nhiều quầy cùng ghi tiền.

   CSDL ĐÍCH: OPER (CSDL NGHIỆP VỤ của PMS, vd HMS.OPER). KHÔNG chạy trên CSDL của máy chủ SSO (tự từ chối nếu thấy adm.IdpSession / adm.App — dừng 52002).
   Nhóm: B (dựng lại MỘT chỉ mục thường bằng DROP_EXISTING, trong một giao dịch). Chạy lặp an toàn: CÓ (đã đủ ba cột kèm thì bỏ qua; sai cột khoá ⇒ dừng 52710, không đổi gì).
   BẢNG LỚN: dựng chỉ mục khoá lược đồ bảng trong lúc xây ⇒ CHẠY NGOÀI GIỜ CAO ĐIỂM (không dùng ONLINE = ON vì chỉ có ở bản Enterprise).
   MỘT giao dịch (XACT_ABORT ON, chờ khoá tối đa 30 giây). MẶC ĐỊNH @DryRun = 1: làm hết trong giao dịch rồi ROLLBACK.
   Phụ thuộc: bảng Transaction đã có + 2026-11-20_adm-tables-for-app-db.sql (adm.SchemaVersion).

   MÃ LỖI (THROW): 52001 sai bảng mã · 52002 chạy nhầm CSDL / thiếu bảng · 52003 chưa xác nhận CSDL · 52710 chỉ mục sau khi dựng không đúng định nghĩa.

   Chạy:  sqlcmd -S <máy> -d <CSDL nghiệp vụ> -E -b -I -f 65001 -i scripts\sql\2026-12-28_transaction-chi-muc-so-du-bill.sql   (chạy ở thư mục repo hms-pms)
          SAO LƯU CSDL trước khi chạy thật. Trước đó SỬA @ConfirmDb = đúng tên CSDL; kiểm bằng @DryRun = 1; duyệt xong đặt @DryRun = 0.
          Sau khi chạy thật: xuất lại baseline / schema.current.sql theo quy trình của dự án (script KHÔNG tự làm).
   Rollback (KHÔNG tự chạy): CREATE NONCLUSTERED INDEX IX_Transaction_HotelId_ReservationId ON dbo.[Transaction] (HotelId, ReservationId, FolioReservationRoomId, Page) INCLUDE (Total) WITH (DROP_EXISTING = ON);
          DELETE FROM adm.SchemaVersion WHERE Script = N'2026-12-28_transaction-chi-muc-so-du-bill.sql';
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET LOCK_TIMEOUT 30000;
IF UNICODE(N'ồ') <> 7891 THROW 52001, N'Sai bang ma: chay lai bang sqlcmd -f 65001 -i <file>', 1;
IF OBJECT_ID(N'dbo.[Transaction]', N'U') IS NULL OR OBJECT_ID(N'adm.SchemaVersion', N'U') IS NULL
   OR OBJECT_ID(N'adm.IdpSession', N'U') IS NOT NULL OR OBJECT_ID(N'adm.App', N'U') IS NOT NULL
    THROW 52002, N'Chạy nhầm CSDL hoặc thiếu bảng: script chỉ chạy trên CSDL NGHIỆP VỤ của PMS (cần dbo.[Transaction], adm.SchemaVersion; KHÔNG được có adm.IdpSession / adm.App của máy chủ SSO). Không có gì bị đổi.', 1;

-- ⚠ BẮT BUỘC SỬA: đặt đúng tên CSDL nghiệp vụ. Để trống / sai tên → dừng, không đổi gì.
DECLARE @ConfirmDb   sysname       = N'';
DECLARE @DryRun      bit           = 1;                  -- MẶC ĐỊNH 1 = chạy thử (làm hết rồi ROLLBACK) · duyệt xong đặt 0 = chạy thật (COMMIT)
DECLARE @AppVersion  nvarchar(20)  = N'0.1.0';           -- ghi sổ adm.SchemaVersion — sửa theo bản phát hành của phần mềm

IF @ConfirmDb = N'' OR DB_NAME() <> @ConfirmDb
    THROW 52003, N'CHƯA XÁC NHẬN CSDL: sửa dòng khai báo @ConfirmDb = đúng tên CSDL nghiệp vụ (đang kết nối CSDL khác hoặc để trống). Không có gì bị đổi.', 1;

BEGIN TRAN;

DECLARE @Ten sysname = N'IX_Transaction_HotelId_ReservationId';
-- đủ = không cụm, không duy nhất, không lọc, đúng BỐN cột khoá theo thứ tự và đúng BA cột kèm
DECLARE @Dem nvarchar(max) = N'SELECT @n = COUNT(*) FROM sys.indexes i
    WHERE i.object_id = OBJECT_ID(N''dbo.[Transaction]'') AND i.name = @Ten AND i.type = 2 AND i.is_unique = 0 AND i.has_filter = 0
      AND (SELECT COUNT(*) FROM sys.index_columns k WHERE k.object_id = i.object_id AND k.index_id = i.index_id) = 7
      AND (SELECT COUNT(*) FROM sys.index_columns ic JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
           WHERE ic.object_id = i.object_id AND ic.index_id = i.index_id
             AND ((ic.key_ordinal = 1 AND c.name = N''HotelId'') OR (ic.key_ordinal = 2 AND c.name = N''ReservationId'') OR (ic.key_ordinal = 3 AND c.name = N''FolioReservationRoomId'')
               OR (ic.key_ordinal = 4 AND c.name = N''Page'') OR (ic.is_included_column = 1 AND c.name IN (N''Total'', N''Nature'', N''PaymentKind'')))) = 7;';
DECLARE @Du int = 0;
EXEC sys.sp_executesql @Dem, N'@Ten sysname, @n int OUTPUT', @Ten = @Ten, @n = @Du OUTPUT;

IF @Du = 1
    PRINT N'  = chỉ mục IX_Transaction_HotelId_ReservationId đã đủ cột kèm (Total, Nature, PaymentKind) — bỏ qua';
ELSE IF EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.[Transaction]') AND name = @Ten)
BEGIN
    CREATE NONCLUSTERED INDEX IX_Transaction_HotelId_ReservationId ON dbo.[Transaction] (HotelId, ReservationId, FolioReservationRoomId, Page) INCLUDE (Total, Nature, PaymentKind) WITH (DROP_EXISTING = ON);
    PRINT N'  ~ dựng lại chỉ mục IX_Transaction_HotelId_ReservationId: kèm thêm Nature, PaymentKind';
END
ELSE
BEGIN
    CREATE NONCLUSTERED INDEX IX_Transaction_HotelId_ReservationId ON dbo.[Transaction] (HotelId, ReservationId, FolioReservationRoomId, Page) INCLUDE (Total, Nature, PaymentKind);
    PRINT N'  + thêm chỉ mục IX_Transaction_HotelId_ReservationId';
END;

SET @Du = 0;
EXEC sys.sp_executesql @Dem, N'@Ten sysname, @n int OUTPUT', @Ten = @Ten, @n = @Du OUTPUT;
IF @Du <> 1
    THROW 52710, N'Chỉ mục IX_Transaction_HotelId_ReservationId không đúng định nghĩa sau khi dựng (khoá HotelId, ReservationId, FolioReservationRoomId, Page; kèm Total, Nature, PaymentKind). Không có gì bị đổi.', 1;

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
    WHERE Script = N'2026-12-28_transaction-chi-muc-so-du-bill.sql';
    IF @@ROWCOUNT = 0
        INSERT INTO adm.SchemaVersion (Script, AppVersion, AppliedAt, LastAppliedAt)
        VALUES (N'2026-12-28_transaction-chi-muc-so-du-bill.sql', @AppVersion, DATEADD(HOUR, 7, SYSUTCDATETIME()), DATEADD(HOUR, 7, SYSUTCDATETIME()));
END;
