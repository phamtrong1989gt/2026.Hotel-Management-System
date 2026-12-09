-- NotificationLog — Nhật ký gửi thông báo (MOD-14, M14-F04; cũng là nguồn của cảnh báo vận hành nội bộ M14-F06): mỗi lần xử lý ghi đúng MỘT dòng kết quả Sent, Failed, Skipped hoặc Bounced; thử lại, gửi lại, thư trả lại ghi dòng MỚI nối bằng PreviousLogId.
-- Nguồn: doc/modules/MOD-14_thong-bao-tu-dong/05_du-lieu.md, 04_F04_*.md và 04_F06_*.md (bảng Trường dữ liệu, BR-M14-049..059, BR-M14-084..090, BR-M14-102, BR-M14-104). Quy ước chung: A-58, A-59, A-60, A-64 (decisions.md). Enum: ENotificationChannel, ENotificationLogStatus, ENotificationTriggerCode, ENotificationReasonCode (enums.md).
-- CHỈ GHI THÊM (INV-01, BR-M14-053): dòng không sửa, không xoá; ba ngoại lệ có AuditLog là ghi đè RecipientAddress và ErrorMessage (EV-24, hết hạn lưu CF-26) và đổi CustomerId khi gộp khách (EV-30). Chỉ có CreatedDate, KHÔNG có CreatedUser, UpdatedDate, UpdatedUser (theo bảng B.8 của nguồn, [LỆCH: OQ-M14-011]); người bấm Gửi lại ghi ở nhật ký thao tác của core. Trạng thái luồng chỉ là TB.DaGhi (A-50): Status là KẾT QUẢ của dòng, không phải trạng thái chuyển.
-- Duy nhất DedupKey (BR-M14-049). Bảng KHÔNG có Pending (0): Status chỉ 1..4 (BR-M14-052). Cột Reason / NewAddress / FromDate / ToDate / SearchText của F04 là ô nhập hoặc bộ lọc, KHÔNG lưu; NewAlertCount, OnlyHighAlert của F06 là tính ra / bộ lọc, KHÔNG lưu.
-- ◐ [CẦN XÁC NHẬN] Do AI đặt (xem qs-MOD-14): độ dài TriggerCode 50; các CK miền (TriggerCode, Channel, Status, ReasonCode) và CK liên cột suy từ cột "Giới hạn" của F04 / F06 (xem từng dòng); sáu chỉ mục thường cho cột tham chiếu hay tra cứu (SRS không nêu chỉ mục; suy từ BR-M14-057 xem nhật ký, BR-M14-056 và BR-M14-089 tra theo (HotelId, CustomerId), BR-M14-084 chọn dòng Failed để thử lại, BR-M14-015 đếm tham chiếu mẫu bằng DC-12, PreviousLogId nối dòng).
CREATE TABLE dbo.NotificationLog (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn của phong bì sự kiện hoặc đang quét (BR-M14-059); bất biến sau khi ghi; không khoá ngoại
    TriggerCode                   nvarchar(50)    NOT NULL, -- ENotificationTriggerCode: một trong 14 loại thông báo (BR-M14-005)
    Channel                       tinyint         NULL,     -- ENotificationChannel: 0 Email, 1 SMS, 2 Internal; bắt buộc khi Sent / Failed / Bounced; trống được khi Skipped, luôn trống với KHONG_CO_QUY_TAC (BR-M14-052)
    TemplateId                    int             NULL,     -- NotificationTemplate.Id của quy tắc đã dùng; bắt buộc khi Sent / Failed / Bounced; trống được khi Skipped (BR-M14-052); không khoá ngoại
    ReservationId                 int             NULL,     -- trống với EV-12, BIRTHDAY_GREETING và năm cảnh báo EV-10, EV-13, EV-14, EV-23, EV-32; cùng HotelId (BR-M14-059, máy chủ kiểm)
    ReservationRoomId             int             NULL,     -- chỉ có với EV-03 và EV-09; thông báo gộp theo lô lấy phòng-đơn có mã nhỏ nhất (BR-M14-081)
    EInvoiceId                    int             NULL,     -- chỉ có với EV-12
    CustomerId                    int             NULL,     -- trống khi người nhận không phải khách có hồ sơ; có giá trị thì khách cùng HotelId với dòng (INV-37, BR-M14-097, máy chủ kiểm); đổi sang mã khách giữ khi nhận EV-30 (BR-M14-089)
    RecipientAddress              nvarchar(200)   NULL,     -- snapshot địa chỉ lúc gửi; chỉ ghi khi Sent / Failed / Bounced, trống khi Skipped; thành '***' sau EV-24 hoặc hết hạn lưu CF-26 (BR-M14-054, BR-M14-056, BR-M14-090); KHÔNG chứa số giấy tờ (BR-M14-006)
    IsAddressMasked               bit             NOT NULL CONSTRAINT DF_NotificationLog_IsAddressMasked DEFAULT (0), -- true = RecipientAddress đã thành '***' và ErrorMessage (nếu có) đã bị ghi đè (BR-M14-056, BR-M14-090)
    Status                        tinyint         NOT NULL, -- ENotificationLogStatus: 1 Sent, 2 Failed, 3 Skipped, 4 Bounced; 0 Pending KHÔNG được ghi (BR-M14-052)
    ReasonCode                    nvarchar(50)    NULL,     -- ENotificationReasonCode: bắt buộc khi Failed / Skipped / Bounced, trống khi Sent (BR-M14-054, BR-M14-055)
    ErrorMessage                  nvarchar(1000)  NULL,     -- chỉ khi Failed / Bounced; nguyên văn thông điệp nhà cung cấp, không lọc (BR-M14-112); thành "Đã xoá thông tin cá nhân" khi bị ghi đè
    ProviderCode                  nvarchar(50)    NULL,     -- chép từ cấu hình lúc gọi nhà cung cấp; trống với Internal và dòng bỏ qua trước bước gọi
    ProviderMessageId             nvarchar(100)   NULL,     -- mã tin do nhà cung cấp trả khi có
    SentDate                      datetime2       NULL,     -- giờ UTC+7; chỉ khi Sent (BR-M14-051)
    RenderedSubject               nvarchar(200)   NULL,     -- chỉ kênh Internal (BR-M14-054); Email và SMS không lưu nội dung đã dựng vì chứa dữ liệu cá nhân
    RenderedBody                  nvarchar(2000)  NULL,     -- chỉ kênh Internal (BR-M14-054)
    DedupKey                      nvarchar(300)   NOT NULL, -- <TriggerCode>:<Phạm vi>:<Channel>:<RecipientKey> (BR-M14-049); duy nhất; không hiển thị
    SourceEventId                 nvarchar(50)    NULL,     -- EventId của sự kiện gây ra dòng này
    BatchId                       nvarchar(50)    NULL,     -- mã lô của thông báo gộp theo lô (BR-M14-081); trống với thao tác đơn lẻ. ◐ kiểu theo SRS nvarchar(50); BatchOperation.BatchId của nền tảng là int
    AttemptNo                     int             NOT NULL CONSTRAINT DF_NotificationLog_AttemptNo DEFAULT (1), -- từ 1; 1 = lần gửi đầu, mỗi lần thử lại hoặc Gửi lại bằng tay cộng 1 (BR-M14-052, BR-M14-084, BR-M14-085)
    PreviousLogId                 int             NULL,     -- NotificationLog.Id của dòng nguồn mà dòng này thử lại / gửi lại / báo Bounced; trống ở lần gửi đầu (BR-M14-084..086); không khoá ngoại
    IsManualResend                bit             NOT NULL CONSTRAINT DF_NotificationLog_IsManualResend DEFAULT (0), -- true = dòng do Gửi lại hoặc Gửi lại tới địa chỉ khác; không tự thử lại (BR-M14-085)
    RenderContext                 nvarchar(2000)  NULL,     -- số hoá đơn và mã tra cứu của EV-12 hoặc danh sách mã phòng-đơn của thông báo gộp; không có tên, địa chỉ, số giấy tờ; không hiển thị (BR-M14-054)
    IsHighAlert                   bit             NOT NULL CONSTRAINT DF_NotificationLog_IsHighAlert DEFAULT (0), -- true chỉ với dòng EV-10 có HighWarningCount lớn hơn 0; ghi một lần, không sửa (BR-M14-094)
    CreatedDate                   datetime2       NOT NULL, -- giờ UTC+7 lúc ghi (BR-M14-052); KHÔNG có CreatedUser
    CONSTRAINT PK_NotificationLog PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_NotificationLog_TriggerCode CHECK (TriggerCode IN (N'EV-01', N'CHECKIN_REMINDER', N'EV-03', N'CHECKOUT_REMINDER', N'EV-12', N'EV-09', N'BIRTHDAY_GREETING', N'EV-13', N'EV-23', N'EV-20', N'EV-14', N'HOLD_UNTIL', N'EV-10', N'EV-32')),
    CONSTRAINT CK_NotificationLog_Channel CHECK (Channel IS NULL OR Channel IN (0, 1, 2)),
    CONSTRAINT CK_NotificationLog_Status CHECK (Status IN (1, 2, 3, 4)),
    CONSTRAINT CK_NotificationLog_ReasonCode CHECK (ReasonCode IS NULL OR ReasonCode IN (N'KHONG_CO_QUY_TAC', N'KHONG_CO_NHA_CUNG_CAP', N'KHONG_CO_BO_CHUYEN_DOI', N'MAU_KHONG_HOAT_DONG', N'KHONG_CO_NGUOI_NHAN', N'KHONG_CO_DIA_CHI', N'KHONG_DONG_Y', N'DA_AN_DANH', N'DA_DOI_TRANG_THAI', N'NHA_CUNG_CAP_LOI', N'KHONG_DOC_DUOC_DU_LIEU', N'THU_TRA_LAI', N'QUA_HAN', N'DON_KENH_BAN', N'DON_TAM_GIU', N'KHONG_RO_KET_QUA', N'CHUA_CAU_HINH_TUYEN')),   -- hai mã cuối thêm 2026-12-03 (A-147, CR-02; script scripts/sql/2026-12-03_notification-log-reason-codes.sql)
    -- ReasonCode: Sent thì trống; Failed, Skipped, Bounced thì bắt buộc (BR-M14-054)
    CONSTRAINT CK_NotificationLog_Status_ReasonCode CHECK ((Status = 1 AND ReasonCode IS NULL) OR (Status IN (2, 3, 4) AND ReasonCode IS NOT NULL)),
    -- Channel và TemplateId: Sent, Failed, Bounced luôn có cả hai; chỉ Skipped được trống (BR-M14-052)
    CONSTRAINT CK_NotificationLog_Channel_TemplateId CHECK (Status = 3 OR (Channel IS NOT NULL AND TemplateId IS NOT NULL)),
    -- RecipientAddress chỉ ghi khi Sent / Failed / Bounced (BR-M14-054); ErrorMessage chỉ khi Failed / Bounced; SentDate chỉ khi Sent
    CONSTRAINT CK_NotificationLog_RecipientAddress CHECK (RecipientAddress IS NULL OR Status IN (1, 2, 4)),
    CONSTRAINT CK_NotificationLog_ErrorMessage CHECK (ErrorMessage IS NULL OR Status IN (2, 4)),
    CONSTRAINT CK_NotificationLog_SentDate CHECK (SentDate IS NULL OR Status = 1),
    -- Nội dung đã dựng chỉ lưu ở kênh Internal (BR-M14-054)
    CONSTRAINT CK_NotificationLog_Rendered CHECK ((RenderedSubject IS NULL AND RenderedBody IS NULL) OR ISNULL(Channel, 255) = 2),
    CONSTRAINT CK_NotificationLog_AttemptNo CHECK (AttemptNo >= 1),
    CONSTRAINT CK_NotificationLog_DedupKey CHECK (LEN(LTRIM(RTRIM(DedupKey))) > 0),
    -- Cờ cảnh báo cao chỉ có ở dòng EV-10 (BR-M14-094)
    CONSTRAINT CK_NotificationLog_IsHighAlert CHECK (IsHighAlert = 0 OR TriggerCode = N'EV-10')
);
CREATE UNIQUE NONCLUSTERED INDEX UX_NotificationLog_DedupKey ON dbo.NotificationLog (DedupKey);
CREATE NONCLUSTERED INDEX IX_NotificationLog_HotelId_CreatedDate ON dbo.NotificationLog (HotelId, CreatedDate);
CREATE NONCLUSTERED INDEX IX_NotificationLog_HotelId_Status_CreatedDate ON dbo.NotificationLog (HotelId, Status, CreatedDate);
CREATE NONCLUSTERED INDEX IX_NotificationLog_HotelId_CustomerId ON dbo.NotificationLog (HotelId, CustomerId);
CREATE NONCLUSTERED INDEX IX_NotificationLog_HotelId_ReservationId ON dbo.NotificationLog (HotelId, ReservationId);
CREATE NONCLUSTERED INDEX IX_NotificationLog_TemplateId ON dbo.NotificationLog (TemplateId);
CREATE NONCLUSTERED INDEX IX_NotificationLog_PreviousLogId ON dbo.NotificationLog (PreviousLogId);
