/*
   2026-12-30 — channel-tables (PMS): TẠO SÁU BẢNG của kênh bán Hotel Link (MOD-16; quyết định A-255). Bảng mới, chưa có dữ liệu; KHÔNG sửa bảng nào đang có.
     dbo.ChannelConnection       cấu hình kết nối của MỘT khách sạn (khoá xác thực lưu mã hoá)
     dbo.ChannelConnectionState  tình trạng chạy: xác thực, lần đẩy / nhận gần nhất, hạn thuê lượt, danh sách loại phòng Hotel Link
     dbo.ChannelRoomMap          ghép loại phòng PMS với loại phòng Hotel Link, số phòng giữ lại
     dbo.ChannelSyncLog          nhật ký các lần gọi Hotel Link (đã lược khoá và thông tin khách)
     dbo.ChannelOrder            hộp thư đơn nhận từ kênh, một dòng = một phiên bản đơn
     dbo.ChannelOrderEvent       lịch sử xử lý của từng đơn kênh
     Hàng đợi thay đổi dbo.ChannelChange đã có từ 2026-12-17_channel-change.sql, script này không đụng tới.
   DDL nền: _contracts/_architecture/sql-table/Channel*.sql. Mã EF đi kèm: module ChannelConfig (#49), ChannelOrder (#50), ChannelSync (#51).
   THỨ TỰ TRIỂN KHAI: chạy script này TRƯỚC khi chạy bản API có ba module trên; thiếu bảng thì ba màn Hotel Link và việc xoá Loại phòng / Đối tác / Nguồn đặt / Hình thức thanh toán báo lỗi.
   Bản API cũ chạy tiếp được sau script.

   CSDL ĐÍCH: OPER (CSDL NGHIỆP VỤ của PMS, vd HMS.OPER). KHÔNG chạy trên CSDL của máy chủ SSO (tự từ chối nếu thấy adm.IdpSession / adm.App — dừng 52002).
   Nhóm: A (chỉ THÊM bảng và chỉ mục; KHÔNG khoá ngoại; KHÔNG sửa / xoá dữ liệu). Chạy lặp an toàn: CÓ (đã có thì giữ nguyên; thiếu cột ⇒ dừng, không đổi gì).
   MỘT giao dịch (XACT_ABORT ON, chờ khoá tối đa 30 giây). MẶC ĐỊNH @DryRun = 1: làm hết trong giao dịch rồi ROLLBACK.
   Phụ thuộc: 2026-12-17_channel-change.sql + 2026-11-20_adm-tables-for-app-db.sql (adm.SchemaVersion).

   MÃ LỖI (THROW): 52001 sai bảng mã · 52002 chạy nhầm CSDL / thiếu bảng · 52003 chưa xác nhận CSDL · 52701 bảng cùng tên đã có nhưng thiếu cột · 52710 lược đồ sau khi tạo không đúng.

   Chạy:  sqlcmd -S <máy> -d <CSDL nghiệp vụ> -E -b -I -f 65001 -i scripts\sql\2026-12-30_channel-tables.sql   (chạy ở thư mục repo hms-pms)
          SAO LƯU CSDL trước khi chạy thật. Trước đó SỬA @ConfirmDb = đúng tên CSDL; kiểm bằng @DryRun = 1; duyệt xong đặt @DryRun = 0.
   Rollback (KHÔNG tự chạy; mất cấu hình kết nối, đơn đã nhận và nhật ký; đặt phòng đã tạo từ kênh thì còn nguyên):
          DROP TABLE dbo.ChannelOrderEvent;
          DROP TABLE dbo.ChannelOrder;
          DROP TABLE dbo.ChannelSyncLog;
          DROP TABLE dbo.ChannelRoomMap;
          DROP TABLE dbo.ChannelConnectionState;
          DROP TABLE dbo.ChannelConnection;
          DELETE FROM adm.SchemaVersion WHERE Script = N'2026-12-30_channel-tables.sql';
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET LOCK_TIMEOUT 30000;
IF UNICODE(N'ồ') <> 7891 THROW 52001, N'Sai bang ma: chay lai bang sqlcmd -f 65001 -i <file>', 1;
IF OBJECT_ID(N'dbo.Hotel', N'U') IS NULL OR OBJECT_ID(N'dbo.ChannelChange', N'U') IS NULL OR OBJECT_ID(N'adm.SchemaVersion', N'U') IS NULL
   OR OBJECT_ID(N'adm.IdpSession', N'U') IS NOT NULL OR OBJECT_ID(N'adm.App', N'U') IS NOT NULL
    THROW 52002, N'Chạy nhầm CSDL hoặc thiếu bảng: script chỉ chạy trên CSDL NGHIỆP VỤ của PMS (cần dbo.Hotel, dbo.ChannelChange, adm.SchemaVersion; KHÔNG được có adm.IdpSession / adm.App của máy chủ SSO). Không có gì bị đổi.', 1;

-- ⚠ BẮT BUỘC SỬA: đặt đúng tên CSDL nghiệp vụ. Để trống / sai tên → dừng, không đổi gì.
DECLARE @ConfirmDb   sysname       = N'';
DECLARE @DryRun      bit           = 1;                  -- MẶC ĐỊNH 1 = chạy thử (làm hết rồi ROLLBACK) · duyệt xong đặt 0 = chạy thật (COMMIT)
DECLARE @AppVersion  nvarchar(20)  = N'0.1.0';           -- ghi sổ adm.SchemaVersion — sửa theo bản phát hành của phần mềm
DECLARE @nTable      int           = 0;

IF @ConfirmDb = N'' OR DB_NAME() <> @ConfirmDb
    THROW 52003, N'CHƯA XÁC NHẬN CSDL: sửa dòng khai báo @ConfirmDb = đúng tên CSDL nghiệp vụ (đang kết nối CSDL khác hoặc để trống). Không có gì bị đổi.', 1;

-- Định nghĩa mong đợi: dùng để dừng sớm khi bảng cùng tên đã có mà thiếu cột, và để kiểm lại sau khi tạo.
DECLARE @Col TABLE (T sysname COLLATE DATABASE_DEFAULT NOT NULL, C sysname COLLATE DATABASE_DEFAULT NOT NULL, PRIMARY KEY (T, C));
INSERT @Col (T, C) VALUES
    (N'ChannelConnection', N'Id'), (N'ChannelConnection', N'HotelId'), (N'ChannelConnection', N'ProviderCode'), (N'ChannelConnection', N'PropertyCode'), (N'ChannelConnection', N'AuthKeyEnc'),
    (N'ChannelConnection', N'Mode'), (N'ChannelConnection', N'BookingStatusId'), (N'ChannelConnection', N'PartnerId'), (N'ChannelConnection', N'PaymentId'), (N'ChannelConnection', N'PushEnabled'),
    (N'ChannelConnection', N'PushIntervalMinutes'), (N'ChannelConnection', N'PushDays'), (N'ChannelConnection', N'PullEnabled'), (N'ChannelConnection', N'PullIntervalMinutes'), (N'ChannelConnection', N'PullLookbackDays'),
    (N'ChannelConnection', N'WebhookKey'), (N'ChannelConnection', N'CreatedDate'), (N'ChannelConnection', N'CreatedUser'), (N'ChannelConnection', N'UpdatedDate'), (N'ChannelConnection', N'UpdatedUser'),
    (N'ChannelConnectionState', N'Id'), (N'ChannelConnectionState', N'HotelId'), (N'ChannelConnectionState', N'LastAuthAt'), (N'ChannelConnectionState', N'LastAuthOk'), (N'ChannelConnectionState', N'LastPushAt'),
    (N'ChannelConnectionState', N'LastPushOk'), (N'ChannelConnectionState', N'LastPushCells'), (N'ChannelConnectionState', N'LastPushMessage'), (N'ChannelConnectionState', N'LastPullAt'), (N'ChannelConnectionState', N'LastPullOk'),
    (N'ChannelConnectionState', N'LastPullOrders'), (N'ChannelConnectionState', N'LastPullMessage'), (N'ChannelConnectionState', N'LastOrderAt'), (N'ChannelConnectionState', N'PullRequestedAt'), (N'ChannelConnectionState', N'FirstLivePullDone'),
    (N'ChannelConnectionState', N'PushLeaseUntil'), (N'ChannelConnectionState', N'PullLeaseUntil'), (N'ChannelConnectionState', N'RoomCatalogJson'), (N'ChannelConnectionState', N'RoomCatalogAt'), (N'ChannelConnectionState', N'CreatedDate'),
    (N'ChannelConnectionState', N'CreatedUser'), (N'ChannelConnectionState', N'UpdatedDate'), (N'ChannelConnectionState', N'UpdatedUser'), (N'ChannelRoomMap', N'Id'), (N'ChannelRoomMap', N'HotelId'),
    (N'ChannelRoomMap', N'RoomTypeId'), (N'ChannelRoomMap', N'ChannelRoomCode'), (N'ChannelRoomMap', N'ChannelRoomName'), (N'ChannelRoomMap', N'ReserveRooms'), (N'ChannelRoomMap', N'CreatedDate'),
    (N'ChannelRoomMap', N'CreatedUser'), (N'ChannelRoomMap', N'UpdatedDate'), (N'ChannelRoomMap', N'UpdatedUser'), (N'ChannelSyncLog', N'Id'), (N'ChannelSyncLog', N'HotelId'),
    (N'ChannelSyncLog', N'Operation'), (N'ChannelSyncLog', N'Result'), (N'ChannelSyncLog', N'Scope'), (N'ChannelSyncLog', N'ItemCount'), (N'ChannelSyncLog', N'ErrorCode'),
    (N'ChannelSyncLog', N'Message'), (N'ChannelSyncLog', N'RequestPayload'), (N'ChannelSyncLog', N'ResponsePayload'), (N'ChannelSyncLog', N'DurationMs'), (N'ChannelSyncLog', N'CreatedDate'),
    (N'ChannelSyncLog', N'CreatedUser'), (N'ChannelOrder', N'Id'), (N'ChannelOrder', N'HotelId'), (N'ChannelOrder', N'ChannelOrderCode'), (N'ChannelOrder', N'OtaReference'),
    (N'ChannelOrder', N'SourceName'), (N'ChannelOrder', N'NotificationType'), (N'ChannelOrder', N'VersionHash'), (N'ChannelOrder', N'Status'), (N'ChannelOrder', N'ReasonCode'),
    (N'ChannelOrder', N'ReasonMessage'), (N'ChannelOrder', N'Attempts'), (N'ChannelOrder', N'NextAttemptAt'), (N'ChannelOrder', N'GuestName'), (N'ChannelOrder', N'ArrivalDate'),
    (N'ChannelOrder', N'DepartureDate'), (N'ChannelOrder', N'RoomCount'), (N'ChannelOrder', N'RoomsText'), (N'ChannelOrder', N'TotalAmount'), (N'ChannelOrder', N'CurrencyCode'),
    (N'ChannelOrder', N'Content'), (N'ChannelOrder', N'ReceivedAt'), (N'ChannelOrder', N'ReceivedVia'), (N'ChannelOrder', N'AckState'), (N'ChannelOrder', N'AckedAt'),
    (N'ChannelOrder', N'ReservationId'), (N'ChannelOrder', N'AppliedAt'), (N'ChannelOrder', N'PersonalDataClearedAt'), (N'ChannelOrder', N'CreatedDate'), (N'ChannelOrder', N'CreatedUser'),
    (N'ChannelOrder', N'UpdatedDate'), (N'ChannelOrder', N'UpdatedUser'), (N'ChannelOrderEvent', N'Id'), (N'ChannelOrderEvent', N'HotelId'), (N'ChannelOrderEvent', N'ChannelOrderId'),
    (N'ChannelOrderEvent', N'Action'), (N'ChannelOrderEvent', N'Note'), (N'ChannelOrderEvent', N'CreatedDate'), (N'ChannelOrderEvent', N'CreatedUser');
DECLARE @Obj TABLE (T sysname COLLATE DATABASE_DEFAULT NOT NULL, N sysname COLLATE DATABASE_DEFAULT NOT NULL, PRIMARY KEY (T, N)); -- chỉ mục và CHECK
INSERT @Obj (T, N) VALUES
    (N'ChannelConnection', N'UX_ChannelConnection_HotelId'), (N'ChannelConnection', N'UX_ChannelConnection_WebhookKey'), (N'ChannelConnectionState', N'UX_ChannelConnectionState_HotelId'),
    (N'ChannelRoomMap', N'UX_ChannelRoomMap_HotelId_RoomTypeId'), (N'ChannelRoomMap', N'UX_ChannelRoomMap_HotelId_ChannelRoomCode'), (N'ChannelSyncLog', N'IX_ChannelSyncLog_HotelId_CreatedDate'),
    (N'ChannelSyncLog', N'IX_ChannelSyncLog_CreatedDate'), (N'ChannelOrder', N'UX_ChannelOrder_HotelId_Code_Version'), (N'ChannelOrder', N'IX_ChannelOrder_HotelId_Status_NextAttemptAt'),
    (N'ChannelOrder', N'IX_ChannelOrder_HotelId_ReceivedAt'), (N'ChannelOrderEvent', N'IX_ChannelOrderEvent_ChannelOrderId'), (N'ChannelConnection', N'CK_ChannelConnection_PropertyCode'),
    (N'ChannelConnection', N'CK_ChannelConnection_WebhookKey'), (N'ChannelConnection', N'CK_ChannelConnection_Mode'), (N'ChannelConnection', N'CK_ChannelConnection_PushIntervalMinutes'),
    (N'ChannelConnection', N'CK_ChannelConnection_PushDays'), (N'ChannelConnection', N'CK_ChannelConnection_PullIntervalMinutes'), (N'ChannelConnection', N'CK_ChannelConnection_PullLookbackDays'),
    (N'ChannelConnectionState', N'CK_ChannelConnectionState_LastPushCells'), (N'ChannelConnectionState', N'CK_ChannelConnectionState_LastPullOrders'), (N'ChannelRoomMap', N'CK_ChannelRoomMap_ChannelRoomCode'),
    (N'ChannelRoomMap', N'CK_ChannelRoomMap_ReserveRooms'), (N'ChannelSyncLog', N'CK_ChannelSyncLog_Operation'), (N'ChannelSyncLog', N'CK_ChannelSyncLog_Result'),
    (N'ChannelSyncLog', N'CK_ChannelSyncLog_ItemCount'), (N'ChannelOrder', N'CK_ChannelOrder_ChannelOrderCode'), (N'ChannelOrder', N'CK_ChannelOrder_NotificationType'),
    (N'ChannelOrder', N'CK_ChannelOrder_Status'), (N'ChannelOrder', N'CK_ChannelOrder_ReceivedVia'), (N'ChannelOrder', N'CK_ChannelOrder_AckState'),
    (N'ChannelOrder', N'CK_ChannelOrder_Dates'), (N'ChannelOrder', N'CK_ChannelOrder_RoomCount'), (N'ChannelOrderEvent', N'CK_ChannelOrderEvent_Action');

IF EXISTS (SELECT 1 FROM @Col k WHERE OBJECT_ID(N'dbo.' + k.T, N'U') IS NOT NULL AND COL_LENGTH(N'dbo.' + k.T, k.C) IS NULL)
BEGIN
    SELECT k.T AS Bang, k.C AS CotThieu FROM @Col k WHERE OBJECT_ID(N'dbo.' + k.T, N'U') IS NOT NULL AND COL_LENGTH(N'dbo.' + k.T, k.C) IS NULL;
    THROW 52701, N'Có bảng kênh bán cùng tên nhưng thiếu cột so với định nghĩa (xem danh sách vừa in và _contracts/_architecture/sql-table). Không có gì bị đổi.', 1;
END;

BEGIN TRAN;

-- ═══════════════ dbo.ChannelConnection — cấu hình kết nối của MỘT khách sạn (khoá xác thực lưu mã hoá) ═══════════════
IF OBJECT_ID(N'dbo.ChannelConnection', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ChannelConnection (
        Id                            int             IDENTITY(1,1) NOT NULL,
        HotelId                       int             NOT NULL, -- bất biến sau khi tạo
        ProviderCode                  nvarchar(30)    NOT NULL CONSTRAINT DF_ChannelConnection_ProviderCode DEFAULT (N'HOTELLINK'),
        PropertyCode                  nvarchar(100)   NULL, -- mã khách sạn trên Hotel Link (Credential.HotelId)
        AuthKeyEnc                    varbinary(1024) NULL, -- khoá xác thực của khách sạn (Credential.HotelAuthenticationChannelKey), mã hoá
        Mode                          tinyint         NOT NULL CONSTRAINT DF_ChannelConnection_Mode DEFAULT (0), -- EChannelMode: 0 Test (chỉ đọc), 1 Live
        BookingStatusId               int             NULL, -- nguồn đặt phòng mặc định của đơn kênh
        PartnerId                     int             NULL, -- đối tác mặc định của đơn kênh
        PaymentId                     int             NULL, -- hình thức thanh toán mặc định của đơn kênh
        PushEnabled                   bit             NOT NULL CONSTRAINT DF_ChannelConnection_PushEnabled DEFAULT (1),
        PushIntervalMinutes           int             NOT NULL CONSTRAINT DF_ChannelConnection_PushIntervalMinutes DEFAULT (5),
        PushDays                      int             NOT NULL CONSTRAINT DF_ChannelConnection_PushDays DEFAULT (365), -- số đêm đẩy trước, tính từ ngày hệ thống
        PullEnabled                   bit             NOT NULL CONSTRAINT DF_ChannelConnection_PullEnabled DEFAULT (1),
        PullIntervalMinutes           int             NOT NULL CONSTRAINT DF_ChannelConnection_PullIntervalMinutes DEFAULT (1),
        PullLookbackDays              int             NOT NULL CONSTRAINT DF_ChannelConnection_PullLookbackDays DEFAULT (3),
        WebhookKey                    nvarchar(64)    NOT NULL, -- mã bí mật trong địa chỉ webhook, sinh ngẫu nhiên khi tạo dòng; chỉ người được sửa cấu hình thấy
        CreatedDate                   datetime2       NOT NULL,
        CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
        UpdatedDate                   datetime2       NULL,
        UpdatedUser                   int             NULL,
        CONSTRAINT PK_ChannelConnection PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT CK_ChannelConnection_PropertyCode CHECK (PropertyCode IS NULL OR (LEN(PropertyCode) > 0 AND PropertyCode = LTRIM(RTRIM(PropertyCode)))),
        CONSTRAINT CK_ChannelConnection_WebhookKey CHECK (LEN(WebhookKey) >= 32),
        CONSTRAINT CK_ChannelConnection_Mode CHECK (Mode IN (0, 1)),
        CONSTRAINT CK_ChannelConnection_PushIntervalMinutes CHECK (PushIntervalMinutes BETWEEN 1 AND 1440),
        CONSTRAINT CK_ChannelConnection_PushDays CHECK (PushDays BETWEEN 1 AND 720),
        CONSTRAINT CK_ChannelConnection_PullIntervalMinutes CHECK (PullIntervalMinutes BETWEEN 1 AND 1440),
        CONSTRAINT CK_ChannelConnection_PullLookbackDays CHECK (PullLookbackDays BETWEEN 1 AND 30)
    );
    CREATE UNIQUE NONCLUSTERED INDEX UX_ChannelConnection_HotelId ON dbo.ChannelConnection (HotelId);
    CREATE UNIQUE NONCLUSTERED INDEX UX_ChannelConnection_WebhookKey ON dbo.ChannelConnection (WebhookKey);
    SET @nTable += 1;
    PRINT N'  + tạo bảng dbo.ChannelConnection (20 cột, 7 CHECK, 2 chỉ mục)';
END
ELSE
    PRINT N'  = đã có bảng dbo.ChannelConnection — giữ nguyên';

-- ═══════════════ dbo.ChannelConnectionState — tình trạng chạy: xác thực, lần đẩy / nhận gần nhất, hạn thuê lượt, danh sách loại phòng Hotel Link ═══════════════
IF OBJECT_ID(N'dbo.ChannelConnectionState', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ChannelConnectionState (
        Id                            int             IDENTITY(1,1) NOT NULL,
        HotelId                       int             NOT NULL,
        LastAuthAt                    datetime2       NULL,
        LastAuthOk                    bit             NULL, -- NULL = chưa kiểm tra (đổi mã hoặc khoá thì về NULL)
        LastPushAt                    datetime2       NULL, -- lượt đẩy TỰ ĐỘNG gần nhất, kể cả lượt không có gì để đẩy
        LastPushOk                    bit             NULL,
        LastPushCells                 int             NULL,
        LastPushMessage               nvarchar(500)   NULL,
        LastPullAt                    datetime2       NULL, -- lượt kéo ĐẠT gần nhất (tự động, webhook hoặc bấm tay); lượt hỏng không đè
        LastPullOk                    bit             NULL,
        LastPullOrders                int             NULL, -- số đơn / phiên bản MỚI của lượt kéo ĐẠT gần nhất
        LastPullMessage               nvarchar(500)   NULL,
        LastOrderAt                   datetime2       NULL, -- lần gần nhất nhận được đơn hoặc phiên bản mới
        PullRequestedAt               datetime2       NULL, -- webhook xin kéo ngay; lượt kéo bắt đầu sau mốc này thì xoá
        FirstLivePullDone             bit             NOT NULL CONSTRAINT DF_ChannelConnectionState_FirstLivePullDone DEFAULT (0), -- đã kéo lượt đầu theo ngày trả sau khi chuyển Chạy thật
        PushLeaseUntil                datetime2       NULL, -- đang có lượt đẩy; quá mốc thì tự nhả
        PullLeaseUntil                datetime2       NULL,
        RoomCatalogJson               nvarchar(max)   NULL,
        RoomCatalogAt                 datetime2       NULL,
        CreatedDate                   datetime2       NOT NULL,
        CreatedUser                   int             NOT NULL,
        UpdatedDate                   datetime2       NULL,
        UpdatedUser                   int             NULL,
        CONSTRAINT PK_ChannelConnectionState PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT CK_ChannelConnectionState_LastPushCells CHECK (LastPushCells IS NULL OR LastPushCells >= 0),
        CONSTRAINT CK_ChannelConnectionState_LastPullOrders CHECK (LastPullOrders IS NULL OR LastPullOrders >= 0)
    );
    CREATE UNIQUE NONCLUSTERED INDEX UX_ChannelConnectionState_HotelId ON dbo.ChannelConnectionState (HotelId);
    SET @nTable += 1;
    PRINT N'  + tạo bảng dbo.ChannelConnectionState (23 cột, 2 CHECK, 1 chỉ mục)';
END
ELSE
    PRINT N'  = đã có bảng dbo.ChannelConnectionState — giữ nguyên';

-- ═══════════════ dbo.ChannelRoomMap — ghép loại phòng PMS với loại phòng Hotel Link, số phòng giữ lại ═══════════════
IF OBJECT_ID(N'dbo.ChannelRoomMap', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ChannelRoomMap (
        Id                            int             IDENTITY(1,1) NOT NULL,
        HotelId                       int             NOT NULL,
        RoomTypeId                    int             NOT NULL,
        ChannelRoomCode               nvarchar(100)   NOT NULL, -- RoomId của Hotel Link (chuỗi định danh)
        ChannelRoomName               nvarchar(200)   NOT NULL, -- tên lúc ghép, để đọc được khi chưa lấy lại danh sách
        ReserveRooms                  int             NOT NULL CONSTRAINT DF_ChannelRoomMap_ReserveRooms DEFAULT (0), -- số phòng giữ lại, không đưa lên kênh
        CreatedDate                   datetime2       NOT NULL,
        CreatedUser                   int             NOT NULL,
        UpdatedDate                   datetime2       NULL,
        UpdatedUser                   int             NULL,
        CONSTRAINT PK_ChannelRoomMap PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT CK_ChannelRoomMap_ChannelRoomCode CHECK (LEN(ChannelRoomCode) > 0 AND ChannelRoomCode = LTRIM(RTRIM(ChannelRoomCode))),
        CONSTRAINT CK_ChannelRoomMap_ReserveRooms CHECK (ReserveRooms >= 0)
    );
    CREATE UNIQUE NONCLUSTERED INDEX UX_ChannelRoomMap_HotelId_RoomTypeId ON dbo.ChannelRoomMap (HotelId, RoomTypeId);
    CREATE UNIQUE NONCLUSTERED INDEX UX_ChannelRoomMap_HotelId_ChannelRoomCode ON dbo.ChannelRoomMap (HotelId, ChannelRoomCode);
    SET @nTable += 1;
    PRINT N'  + tạo bảng dbo.ChannelRoomMap (10 cột, 2 CHECK, 2 chỉ mục)';
END
ELSE
    PRINT N'  = đã có bảng dbo.ChannelRoomMap — giữ nguyên';

-- ═══════════════ dbo.ChannelSyncLog — nhật ký các lần gọi Hotel Link (đã lược khoá và thông tin khách) ═══════════════
IF OBJECT_ID(N'dbo.ChannelSyncLog', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ChannelSyncLog (
        Id                            int             IDENTITY(1,1) NOT NULL,
        HotelId                       int             NOT NULL,
        Operation                     tinyint         NOT NULL, -- EChannelSyncOp: 1 Push, 2 Receive, 3 Ack, 4 Catalog
        Result                        tinyint         NOT NULL, -- EChannelSyncResult: 1 Success, 2 Failed, 3 Test
        Scope                         nvarchar(200)   NOT NULL, -- khoảng ngày + số loại phòng, hoặc mã đơn kênh
        ItemCount                     int             NOT NULL CONSTRAINT DF_ChannelSyncLog_ItemCount DEFAULT (0), -- số ô, số đơn hoặc số loại phòng
        ErrorCode                     nvarchar(40)    NULL, -- XAC_THUC · TAM_THOI · VINH_VIEN · KHONG_RO
        Message                       nvarchar(500)   NULL,
        RequestPayload                nvarchar(max)   NULL,
        ResponsePayload               nvarchar(max)   NULL,
        DurationMs                    int             NOT NULL CONSTRAINT DF_ChannelSyncLog_DurationMs DEFAULT (0),
        CreatedDate                   datetime2       NOT NULL,
        CreatedUser                   int             NOT NULL, -- 0 = tự động
        CONSTRAINT PK_ChannelSyncLog PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT CK_ChannelSyncLog_Operation CHECK (Operation IN (1, 2, 3, 4)),
        CONSTRAINT CK_ChannelSyncLog_Result CHECK (Result IN (1, 2, 3)),
        CONSTRAINT CK_ChannelSyncLog_ItemCount CHECK (ItemCount >= 0)
    );
    CREATE NONCLUSTERED INDEX IX_ChannelSyncLog_HotelId_CreatedDate ON dbo.ChannelSyncLog (HotelId, CreatedDate DESC);
    CREATE NONCLUSTERED INDEX IX_ChannelSyncLog_CreatedDate ON dbo.ChannelSyncLog (CreatedDate); -- việc dọn theo hạn lưu
    SET @nTable += 1;
    PRINT N'  + tạo bảng dbo.ChannelSyncLog (13 cột, 3 CHECK, 2 chỉ mục)';
END
ELSE
    PRINT N'  = đã có bảng dbo.ChannelSyncLog — giữ nguyên';

-- ═══════════════ dbo.ChannelOrder — hộp thư đơn nhận từ kênh, một dòng = một phiên bản đơn ═══════════════
IF OBJECT_ID(N'dbo.ChannelOrder', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ChannelOrder (
        Id                            int             IDENTITY(1,1) NOT NULL,
        HotelId                       int             NOT NULL,
        ChannelOrderCode              nvarchar(100)   NOT NULL, -- BookingId của Hotel Link; bằng Reservation.OnlineCode của đặt phòng đã áp
        OtaReference                  nvarchar(100)   NULL, -- mã đơn trên trang bán (ExtBookingRef)
        SourceName                    nvarchar(100)   NULL, -- tên trang bán (Booking.com, Agoda…)
        NotificationType              tinyint         NOT NULL, -- EChannelNotificationType: 1 New, 2 Modified, 3 Cancelled
        VersionHash                   char(64)        NOT NULL,
        Status                        tinyint         NOT NULL CONSTRAINT DF_ChannelOrder_Status DEFAULT (0), -- EChannelOrderStatus: 0 Pending, 1 Applied, 2 NeedAction, 3 Failed, 4 Handled, 5 TestOnly, 6 Ignored, 7 Superseded
        ReasonCode                    nvarchar(40)    NULL,
        ReasonMessage                 nvarchar(500)   NULL,
        Attempts                      int             NOT NULL CONSTRAINT DF_ChannelOrder_Attempts DEFAULT (0),
        NextAttemptAt                 datetime2       NULL,
        GuestName                     nvarchar(200)   NULL,
        ArrivalDate                   date            NOT NULL,
        DepartureDate                 date            NOT NULL,
        RoomCount                     int             NOT NULL,
        RoomsText                     nvarchar(500)   NULL, -- «Superior Twin, 2 Standard Double» để hiện và tìm ở danh sách
        TotalAmount                   decimal(18, 2)  NOT NULL CONSTRAINT DF_ChannelOrder_TotalAmount DEFAULT (0), -- theo tiền tệ của kênh, chỉ tham khảo
        CurrencyCode                  nvarchar(10)    NOT NULL CONSTRAINT DF_ChannelOrder_CurrencyCode DEFAULT (N'VND'),
        Content                       nvarchar(max)   NOT NULL, -- JSON chuẩn hoá: khách, dòng phòng, giá từng đêm, tiền tham khảo, dịch vụ thêm, ghi chú
        ReceivedAt                    datetime2       NOT NULL,
        ReceivedVia                   tinyint         NOT NULL, -- EChannelReceivedVia: 1 Webhook, 2 Schedule, 3 Manual
        AckState                      tinyint         NOT NULL CONSTRAINT DF_ChannelOrder_AckState DEFAULT (0), -- EChannelAckState: 0 Waiting, 1 Acked, 2 NotNeeded
        AckedAt                       datetime2       NULL,
        ReservationId                 int             NULL, -- đặt phòng đã tạo / sửa / huỷ, hoặc đặt phòng nhân viên chọn khi xử lý tay
        AppliedAt                     datetime2       NULL,
        PersonalDataClearedAt         datetime2       NULL,
        CreatedDate                   datetime2       NOT NULL,
        CreatedUser                   int             NOT NULL,
        UpdatedDate                   datetime2       NULL,
        UpdatedUser                   int             NULL,
        CONSTRAINT PK_ChannelOrder PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT CK_ChannelOrder_ChannelOrderCode CHECK (LEN(ChannelOrderCode) > 0 AND ChannelOrderCode = LTRIM(RTRIM(ChannelOrderCode))),
        CONSTRAINT CK_ChannelOrder_NotificationType CHECK (NotificationType IN (1, 2, 3)),
        CONSTRAINT CK_ChannelOrder_Status CHECK (Status BETWEEN 0 AND 7),
        CONSTRAINT CK_ChannelOrder_ReceivedVia CHECK (ReceivedVia IN (1, 2, 3)),
        CONSTRAINT CK_ChannelOrder_AckState CHECK (AckState IN (0, 1, 2)),
        CONSTRAINT CK_ChannelOrder_Dates CHECK (DepartureDate >= ArrivalDate),
        CONSTRAINT CK_ChannelOrder_RoomCount CHECK (RoomCount >= 0)
    );
    CREATE UNIQUE NONCLUSTERED INDEX UX_ChannelOrder_HotelId_Code_Version ON dbo.ChannelOrder (HotelId, ChannelOrderCode, VersionHash);
    CREATE NONCLUSTERED INDEX IX_ChannelOrder_HotelId_Status_NextAttemptAt ON dbo.ChannelOrder (HotelId, Status, NextAttemptAt);
    CREATE NONCLUSTERED INDEX IX_ChannelOrder_HotelId_ReceivedAt ON dbo.ChannelOrder (HotelId, ReceivedAt DESC);
    SET @nTable += 1;
    PRINT N'  + tạo bảng dbo.ChannelOrder (31 cột, 7 CHECK, 3 chỉ mục)';
END
ELSE
    PRINT N'  = đã có bảng dbo.ChannelOrder — giữ nguyên';

-- ═══════════════ dbo.ChannelOrderEvent — lịch sử xử lý của từng đơn kênh ═══════════════
IF OBJECT_ID(N'dbo.ChannelOrderEvent', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ChannelOrderEvent (
        Id                            int             IDENTITY(1,1) NOT NULL,
        HotelId                       int             NOT NULL,
        ChannelOrderId                int             NOT NULL,
        Action                        nvarchar(40)    NOT NULL, -- RECEIVED · APPLIED · NEED_ACTION · FAILED · RETRY · OVERBOOK · HANDLED · IGNORED · ACKED · SUPERSEDED
        Note                          nvarchar(500)   NULL, -- kết quả hoặc lý do người dùng nhập
        CreatedDate                   datetime2       NOT NULL,
        CreatedUser                   int             NOT NULL, -- 0 = Hệ thống
        CONSTRAINT PK_ChannelOrderEvent PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT CK_ChannelOrderEvent_Action CHECK (LEN(Action) > 0)
    );
    CREATE NONCLUSTERED INDEX IX_ChannelOrderEvent_ChannelOrderId ON dbo.ChannelOrderEvent (ChannelOrderId, CreatedDate);
    SET @nTable += 1;
    PRINT N'  + tạo bảng dbo.ChannelOrderEvent (7 cột, 1 CHECK, 1 chỉ mục)';
END
ELSE
    PRINT N'  = đã có bảng dbo.ChannelOrderEvent — giữ nguyên';

-- kiểm cuối: đủ cột, đủ chỉ mục và CHECK
IF EXISTS (SELECT 1 FROM @Col k WHERE COL_LENGTH(N'dbo.' + k.T, k.C) IS NULL)
   OR EXISTS (SELECT 1 FROM @Obj o
              WHERE NOT EXISTS (SELECT 1 FROM sys.indexes i WHERE i.object_id = OBJECT_ID(N'dbo.' + o.T) AND i.name = o.N COLLATE DATABASE_DEFAULT)
                AND NOT EXISTS (SELECT 1 FROM sys.check_constraints c WHERE c.parent_object_id = OBJECT_ID(N'dbo.' + o.T) AND c.name = o.N COLLATE DATABASE_DEFAULT))
    THROW 52710, N'Lược đồ sau khi tạo không đúng định nghĩa. ROLLBACK.', 1;
PRINT N'TỔNG: tạo mới ' + CAST(@nTable AS nvarchar(10)) + N' / 6 bảng; kiểm đủ 104 cột, 11 chỉ mục, 22 CHECK.';

IF @DryRun = 0
BEGIN
    UPDATE adm.SchemaVersion SET LastAppliedAt = DATEADD(HOUR, 7, SYSUTCDATETIME()), RunCount = RunCount + 1, AppliedBy = SUSER_SNAME(), HostName = HOST_NAME()
    WHERE Script = N'2026-12-30_channel-tables.sql';
    IF @@ROWCOUNT = 0
        INSERT INTO adm.SchemaVersion (Script, AppVersion, AppliedAt, LastAppliedAt)
        VALUES (N'2026-12-30_channel-tables.sql', @AppVersion, DATEADD(HOUR, 7, SYSUTCDATETIME()), DATEADD(HOUR, 7, SYSUTCDATETIME()));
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
