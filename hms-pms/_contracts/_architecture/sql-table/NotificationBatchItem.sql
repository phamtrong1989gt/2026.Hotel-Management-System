-- NotificationBatchItem — Vùng đệm của lô (MOD-14, M14-F02): một dòng cho mỗi sự kiện EV-03, EV-09, EV-20 mang BatchId, và cho mỗi EV-20 ngoài lô (gom theo RequestId), chờ EV-26 hoặc lượt chạy kế tiếp của bộ lập lịch gộp thành thông báo (BR-M14-079..082).
-- Nguồn: doc/modules/MOD-14_thong-bao-tu-dong/05_du-lieu.md, 01_quy-tac-chung.md (LF-M14-13, LF-M14-16) và 04_F02_*.md (BR-M14-079..082). Quy ước chung: A-58, A-59, A-60, A-64 (decisions.md). Bảng DỮ LIỆU TẠM, không phải nhật ký, không chứa dữ liệu cá nhân; chỉ có CreatedDate (không có CreatedUser, không UpdatedDate / UpdatedUser).
-- Duy nhất: SourceEventId (EventId của sự kiện dòng; giao lại không ghi hai lần, BR-M14-080). Dòng của lô KHÔNG xoá ngay khi EV-26 xử lý xong mà đánh dấu ConsumedByEventId, xoá thật sau 7 ngày kể từ lúc đánh dấu (BR-M14-082, OQ-M14-048); dòng nhóm RequestId xoá thật sau khi nhóm được gửi. Enum: ENotificationTriggerCode (chỉ EV-03, EV-09, EV-20), EReservationRoomStatus (CancelType: chỉ 0 NoShow và 2 Cancel).
-- ◐ [CẦN XÁC NHẬN] Do AI đặt (xem qs-MOD-14): tên và kiểu cột CancelType (SRS chỉ ghi "loại Cancel hoặc NoShow với EV-09"), RequestId, ConsumedDate (SRS nêu "xoá sau 7 ngày kể từ lúc đánh dấu" nhưng KHÔNG có cột ghi lúc đánh dấu); các CK; bốn chỉ mục thường.
CREATE TABLE dbo.NotificationBatchItem (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bắt buộc (BR-M14-001); không khoá ngoại
    BatchId                       nvarchar(50)    NULL,     -- mã lô của sự kiện dòng (DC-13); trống với EV-20 ngoài lô. ◐ kiểu theo NotificationLog.BatchId (SRS nvarchar(50)); BatchOperation.BatchId của nền tảng là int
    RequestId                     varchar(64)     NULL,     -- mã lần thao tác (DC-08) của EV-20: khoá gom nhóm ngoài lô (BR-M14-079); có thể có cả khi sự kiện mang BatchId (LF-M14-16 bước 3). ◐ kiểu theo CommandRequest.RequestId
    TriggerCode                   nvarchar(50)    NOT NULL, -- ENotificationTriggerCode: chỉ EV-03, EV-09, EV-20
    CancelType                    tinyint         NULL,     -- EReservationRoomStatus: chỉ với EV-09, 0 NoShow hoặc 2 Cancel; trống với EV-03 và EV-20. ◐ tên cột và kiểu do AI đặt
    ReservationId                 int             NOT NULL, -- đơn (MOD-06); không khoá ngoại; cùng HotelId (BR-M14-059, máy chủ kiểm)
    ReservationRoomId             int             NOT NULL, -- phòng-đơn (MOD-06); không khoá ngoại
    SourceEventId                 nvarchar(50)    NOT NULL, -- EventId của sự kiện dòng (DC-10); duy nhất
    ConsumedByEventId             nvarchar(50)    NULL,     -- EventId của EV-26 đã gộp dòng này; trống = chưa gộp (BR-M14-082)
    ConsumedDate                  datetime2       NULL,     -- ◐ giờ UTC+7 lúc đánh dấu ConsumedByEventId, để xoá thật sau 7 ngày (BR-M14-082); trống khi chưa đánh dấu
    CreatedDate                   datetime2       NOT NULL, -- giờ UTC+7 lúc ghi; dòng chưa đánh dấu quá 24 giờ được lượt chạy của bộ lập lịch gửi như thao tác đơn lẻ rồi xoá (BR-M14-082)
    CONSTRAINT PK_NotificationBatchItem PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_NotificationBatchItem_TriggerCode CHECK (TriggerCode IN (N'EV-03', N'EV-09', N'EV-20')),
    -- EV-09 luôn có loại Cancel hoặc NoShow; EV-03 và EV-20 không có
    CONSTRAINT CK_NotificationBatchItem_CancelType CHECK ((TriggerCode = N'EV-09' AND CancelType IN (0, 2)) OR (TriggerCode <> N'EV-09' AND CancelType IS NULL)),
    -- Khoá gom nhóm: EV-03 và EV-09 chỉ vào vùng đệm khi mang BatchId; EV-20 mang BatchId hoặc RequestId (BR-M14-079, BR-M14-080)
    CONSTRAINT CK_NotificationBatchItem_Group CHECK (BatchId IS NOT NULL OR (TriggerCode = N'EV-20' AND RequestId IS NOT NULL)),
    CONSTRAINT CK_NotificationBatchItem_SourceEventId CHECK (LEN(LTRIM(RTRIM(SourceEventId))) > 0),
    -- ConsumedByEventId và ConsumedDate cùng có hoặc cùng trống
    CONSTRAINT CK_NotificationBatchItem_Consumed CHECK ((ConsumedByEventId IS NULL AND ConsumedDate IS NULL) OR (ConsumedByEventId IS NOT NULL AND ConsumedDate IS NOT NULL))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_NotificationBatchItem_SourceEventId ON dbo.NotificationBatchItem (SourceEventId);
CREATE NONCLUSTERED INDEX IX_NotificationBatchItem_HotelId_BatchId ON dbo.NotificationBatchItem (HotelId, BatchId);
CREATE NONCLUSTERED INDEX IX_NotificationBatchItem_HotelId_RequestId ON dbo.NotificationBatchItem (HotelId, RequestId);
CREATE NONCLUSTERED INDEX IX_NotificationBatchItem_HotelId_CreatedDate ON dbo.NotificationBatchItem (HotelId, CreatedDate);
CREATE NONCLUSTERED INDEX IX_NotificationBatchItem_ConsumedDate ON dbo.NotificationBatchItem (ConsumedDate);
