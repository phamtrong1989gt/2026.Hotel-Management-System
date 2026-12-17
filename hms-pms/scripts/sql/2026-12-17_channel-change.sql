/*
   2026-12-17 — channel-change (PMS): TẠO bảng dbo.ChannelChange — hàng đợi thay đổi đi lên kênh bán Hotel Link (MOD-16, M16-F04; quyết định A-211).
     Một dòng = «số phòng trống của loại phòng từ đêm DateFrom đến đêm DateTo có thể đã đổi». Bảng mới, chưa có dữ liệu; KHÔNG sửa bảng nào đang có.
     Chỉ khách sạn BẬT «Kết nối kênh bán» (Hotel.ChannelSyncEnabled = 1) mới có dòng.
   DDL nền: _contracts/_architecture/sql-table/ChannelChange.sql. Mã EF đi kèm: Domain/ChannelChange.cs, Persistence/Configurations/ChannelChangeConfiguration.cs.
   THỨ TỰ TRIỂN KHAI: chạy script này TRƯỚC khi chạy bản API mới. Thiếu bảng thì: khách sạn đang bật kết nối kênh bán LỖI khi tạo / sửa / huỷ / trả phòng / khoá phòng,
   và việc Ngừng sử dụng khách sạn (đếm tham chiếu) báo lỗi. Bản API cũ chạy tiếp được sau script.

   CSDL ĐÍCH: OPER (CSDL NGHIỆP VỤ của PMS, vd HMS.OPER). KHÔNG chạy trên CSDL của máy chủ SSO (tự từ chối nếu thấy adm.IdpSession / adm.App — dừng 52002).
   Nhóm: A (chỉ THÊM bảng và chỉ mục; KHÔNG khoá ngoại; KHÔNG sửa / xoá dữ liệu). Chạy lặp an toàn: CÓ (đã có thì giữ nguyên; thiếu cột ⇒ dừng, không đổi gì).
   MỘT giao dịch (XACT_ABORT ON, chờ khoá tối đa 30 giây). MẶC ĐỊNH @DryRun = 1: làm hết trong giao dịch rồi ROLLBACK.
   Phụ thuộc: bảng dbo.Hotel đã có + 2026-11-20_adm-tables-for-app-db.sql (adm.SchemaVersion).

   MÃ LỖI (THROW): 52001 sai bảng mã · 52002 chạy nhầm CSDL / thiếu bảng · 52003 chưa xác nhận CSDL · 52701 bảng cùng tên đã có nhưng thiếu cột · 52710 lược đồ sau khi tạo không đúng.

   Chạy:  sqlcmd -S <máy> -d <CSDL nghiệp vụ> -E -b -I -f 65001 -i scripts\sql\2026-12-17_channel-change.sql   (chạy ở thư mục repo hms-pms)
          SAO LƯU CSDL trước khi chạy thật. Trước đó SỬA @ConfirmDb = đúng tên CSDL; kiểm bằng @DryRun = 1; duyệt xong đặt @DryRun = 0.
   Rollback (KHÔNG tự chạy; mất các dòng đang chờ đẩy, không mất dữ liệu nghiệp vụ):
          DROP TABLE dbo.ChannelChange;
          DELETE FROM adm.SchemaVersion WHERE Script = N'2026-12-17_channel-change.sql';
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET LOCK_TIMEOUT 30000;
IF UNICODE(N'ồ') <> 7891 THROW 52001, N'Sai bang ma: chay lai bang sqlcmd -f 65001 -i <file>', 1;
IF OBJECT_ID(N'dbo.Hotel', N'U') IS NULL OR OBJECT_ID(N'adm.SchemaVersion', N'U') IS NULL
   OR OBJECT_ID(N'adm.IdpSession', N'U') IS NOT NULL OR OBJECT_ID(N'adm.App', N'U') IS NOT NULL
    THROW 52002, N'Chạy nhầm CSDL hoặc thiếu bảng: script chỉ chạy trên CSDL NGHIỆP VỤ của PMS (cần dbo.Hotel, adm.SchemaVersion; KHÔNG được có adm.IdpSession / adm.App của máy chủ SSO). Không có gì bị đổi.', 1;

-- ⚠ BẮT BUỘC SỬA: đặt đúng tên CSDL nghiệp vụ. Để trống / sai tên → dừng, không đổi gì.
DECLARE @ConfirmDb   sysname       = N'';
DECLARE @DryRun      bit           = 1;                  -- MẶC ĐỊNH 1 = chạy thử (làm hết rồi ROLLBACK) · duyệt xong đặt 0 = chạy thật (COMMIT)
DECLARE @AppVersion  nvarchar(20)  = N'0.1.0';           -- ghi sổ adm.SchemaVersion — sửa theo bản phát hành của phần mềm

IF @ConfirmDb = N'' OR DB_NAME() <> @ConfirmDb
    THROW 52003, N'CHƯA XÁC NHẬN CSDL: sửa dòng khai báo @ConfirmDb = đúng tên CSDL nghiệp vụ (đang kết nối CSDL khác hoặc để trống). Không có gì bị đổi.', 1;

BEGIN TRAN;

IF OBJECT_ID(N'dbo.ChannelChange', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ChannelChange (
        Id               int            IDENTITY(1,1) NOT NULL,
        HotelId          int            NOT NULL,
        RoomTypeId       int            NOT NULL,
        DateFrom         date           NOT NULL,
        DateTo           date           NOT NULL,
        SourceEventCode  nvarchar(10)   NOT NULL,
        SourceEventId    nvarchar(50)   NULL,
        Status           tinyint        NOT NULL CONSTRAINT DF_ChannelChange_Status DEFAULT (0),
        Attempts         int            NOT NULL CONSTRAINT DF_ChannelChange_Attempts DEFAULT (0),
        NextAttemptAt    datetime2      NOT NULL,
        LeaseUntil       datetime2      NULL,
        LastErrorCode    nvarchar(40)   NULL,
        LastErrorMessage nvarchar(200)  NULL,
        CreatedDate      datetime2      NOT NULL,
        UpdatedDate      datetime2      NULL,
        ProcessedDate    datetime2      NULL,
        CONSTRAINT PK_ChannelChange PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT CK_ChannelChange_Dates CHECK (DateTo >= DateFrom),
        CONSTRAINT CK_ChannelChange_Status CHECK (Status IN (0, 1, 2, 3, 4))
    );
    CREATE NONCLUSTERED INDEX IX_ChannelChange_HotelId_Status_NextAttemptAt ON dbo.ChannelChange (HotelId, Status, NextAttemptAt);
    PRINT N'  + tạo bảng dbo.ChannelChange (kèm 2 CHECK và 1 chỉ mục)';
END
ELSE IF EXISTS (SELECT 1 FROM (VALUES (N'Id'), (N'HotelId'), (N'RoomTypeId'), (N'DateFrom'), (N'DateTo'), (N'SourceEventCode'), (N'SourceEventId'), (N'Status'), (N'Attempts'),
                                      (N'NextAttemptAt'), (N'LeaseUntil'), (N'LastErrorCode'), (N'LastErrorMessage'), (N'CreatedDate'), (N'UpdatedDate'), (N'ProcessedDate')) v(n)
                WHERE NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.ChannelChange') AND name = v.n))
    THROW 52701, N'Bảng dbo.ChannelChange đã có nhưng thiếu cột so với định nghĩa (xem _contracts/_architecture/sql-table/ChannelChange.sql). Không có gì bị đổi.', 1;
ELSE
    PRINT N'  = đã có bảng dbo.ChannelChange — giữ nguyên';

-- kiểm cuối
IF OBJECT_ID(N'dbo.ChannelChange', N'U') IS NULL
   OR NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.ChannelChange') AND name = N'IX_ChannelChange_HotelId_Status_NextAttemptAt')
    THROW 52710, N'Lược đồ sau khi tạo không đúng định nghĩa. ROLLBACK.', 1;

IF @DryRun = 0
BEGIN
    UPDATE adm.SchemaVersion SET LastAppliedAt = DATEADD(HOUR, 7, SYSUTCDATETIME()), RunCount = RunCount + 1, AppliedBy = SUSER_SNAME(), HostName = HOST_NAME()
    WHERE Script = N'2026-12-17_channel-change.sql';
    IF @@ROWCOUNT = 0
        INSERT INTO adm.SchemaVersion (Script, AppVersion, AppliedAt, LastAppliedAt)
        VALUES (N'2026-12-17_channel-change.sql', @AppVersion, DATEADD(HOUR, 7, SYSUTCDATETIME()), DATEADD(HOUR, 7, SYSUTCDATETIME()));
END;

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
