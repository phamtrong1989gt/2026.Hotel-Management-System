/*
   2026-11-29 — seed-quy-tac-thong-bao-theo-khach-san (PMS): nạp BỘ 17 QUY TẮC THÔNG BÁO MẶC ĐỊNH cho MỌI khách sạn đang có (module NotificationRule #43; F-14-02 R-14-02-19, -20, -21, -25; A-101, A-102 — dev chốt 2026-11-29).
   Bộ quy tắc: đúng bảng dữ liệu khởi tạo ở doc/modules/MOD-14_thong-bao-tu-dong/05_du-lieu.md (cột «Quy tắc chung mặc định», áp cho từng khách sạn theo A-101): 11 quy tắc hoạt động (5 Email + 6 Internal), 6 không hoạt động (4 SMS + 2 Email);
   CHECKIN_REMINDER 1 ngày 09:00, BIRTHDAY_GREETING 0 ngày 09:00, CHECKOUT_REMINDER 60 phút, HOLD_UNTIL 60 phút, loại khác để trống cả hai cột. Mỗi quy tắc trỏ mẫu CÙNG Code của CHÍNH khách sạn đó.

   CSDL ĐÍCH: OPER (CSDL NGHIỆP VỤ của PMS, vd HMS.OPER). KHÔNG chạy trên CSDL của máy chủ SSO (tự từ chối nếu thấy adm.IdpSession / adm.App — dừng 52002).
   Phụ thuộc: schema nghiệp vụ đã cài + 2026-11-20_adm-tables-for-app-db.sql (adm.SchemaVersion) + 2026-11-29_thong-bao-mau-quy-tac-theo-khach-san.sql (HotelId NOT NULL, thiếu thì dừng 52701)
              + 2026-11-29_seed-mau-thong-bao-theo-khach-san.sql (17 mẫu mỗi khách sạn — chạy TRƯỚC; khách sạn thiếu mẫu thì dừng 52705).

   Nhóm: A (chỉ THÊM dữ liệu). Với từng khách sạn (mọi dòng dbo.Hotel, không lọc trạng thái [AI đề xuất]) và từng dòng của bộ: tìm theo (HotelId, TriggerCode, Channel) — thiếu thì THÊM, đã có thì KHÔNG sửa (kể cả đã bật / tắt / đổi mẫu).
   AN TOÀN MẪU: quy tắc SẮP THÊM mà khách sạn không có mẫu đúng Code + đúng loại + đúng kênh, hoặc quy tắc hoạt động mà mẫu đã ngừng (R-14-02-72) ⇒ in danh sách rồi DỪNG 52705, KHÔNG thêm dòng nào (không tạo quy tắc trỏ sai) [AI đề xuất: mẫu đã ngừng cũng dừng].
   Chạy lặp an toàn: CÓ — lần hai thêm 0 dòng. Quy tắc mặc định đã bị xoá thật được thêm lại ở lần chạy sau (R-14-02-24). Khách sạn tạo sau: chạy lại script mẫu rồi script này (R-14-02-22).
   Dòng thêm: CreatedDate = giờ Việt Nam (UTC+7), CreatedUser = 0 (Hệ thống), UpdatedDate / UpdatedUser để trống; KHÔNG ghi adm.Log từng dòng (R-14-02-25).
   MỘT giao dịch (XACT_ABORT ON, chờ khoá tối đa 30 giây). MẶC ĐỊNH @DryRun = 1: làm hết rồi ROLLBACK.

   MÃ LỖI (THROW): 52001 sai bảng mã · 52002 chạy nhầm CSDL / thiếu bảng · 52003 chưa xác nhận CSDL · 52701 HotelId còn cho phép trống (chạy script đổi cột trước) ·
         52702 bộ quy tắc khai trong script không đúng 17 dòng (11 hoạt động) · 52703 kiểm lại cuối: còn khách sạn thiếu quy tắc · 52704 dòng có sẵn bị đổi hoặc mất (không được phép) ·
         52705 khách sạn thiếu mẫu cần thiết (xem danh sách vừa in).

   Chạy:  sqlcmd -S <máy> -d <CSDL nghiệp vụ> -E -b -I -f 65001 -i scripts\sql\2026-11-29_seed-quy-tac-thong-bao-theo-khach-san.sql   (chạy ở thư mục repo hms-pms)
          SAO LƯU CSDL trước khi chạy thật. Trước đó SỬA @ConfirmDb = đúng tên CSDL; kiểm bằng @DryRun = 1; duyệt xong đặt @DryRun = 0.
   Rollback (KHÔNG tự chạy): khôi phục từ bản sao lưu; hoặc xoá đúng các dòng CreatedUser = 0, UpdatedDate IS NULL do lượt chạy thêm.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET LOCK_TIMEOUT 30000;
IF UNICODE(N'ồ') <> 7891 THROW 52001, N'Sai bang ma: chay lai bang sqlcmd -f 65001 -i <file>', 1;
IF OBJECT_ID(N'dbo.NotificationRule', N'U') IS NULL OR OBJECT_ID(N'dbo.NotificationTemplate', N'U') IS NULL OR OBJECT_ID(N'dbo.Hotel', N'U') IS NULL
   OR OBJECT_ID(N'adm.SchemaVersion', N'U') IS NULL
   OR OBJECT_ID(N'adm.IdpSession', N'U') IS NOT NULL OR OBJECT_ID(N'adm.App', N'U') IS NOT NULL
    THROW 52002, N'Chạy nhầm CSDL hoặc thiếu bảng: script chỉ chạy trên CSDL NGHIỆP VỤ của PMS (cần NotificationRule, NotificationTemplate, Hotel, adm.SchemaVersion; KHÔNG được có adm.IdpSession / adm.App của máy chủ SSO). Không có gì bị đổi.', 1;

-- ⚠ BẮT BUỘC SỬA: đặt đúng tên CSDL nghiệp vụ. Để trống / sai tên → dừng, không đổi gì.
DECLARE @ConfirmDb   sysname       = N'';
DECLARE @DryRun      bit           = 1;                  -- MẶC ĐỊNH 1 = chạy thử (làm hết rồi ROLLBACK) · duyệt xong đặt 0 = chạy thật (COMMIT)
DECLARE @AppVersion  nvarchar(20)  = N'0.1.0';           -- ghi sổ adm.SchemaVersion — sửa theo bản phát hành của phần mềm

IF @ConfirmDb = N'' OR DB_NAME() <> @ConfirmDb
    THROW 52003, N'CHƯA XÁC NHẬN CSDL: sửa dòng khai báo @ConfirmDb = đúng tên CSDL nghiệp vụ (đang kết nối CSDL khác hoặc để trống). Không có gì bị đổi.', 1;
IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.NotificationRule') AND name = N'HotelId' AND is_nullable = 1)
    THROW 52701, N'NotificationRule.HotelId còn cho phép trống: chạy script 2026-11-29_thong-bao-mau-quy-tac-theo-khach-san.sql trước. Không có gì bị đổi.', 1;

-- ═══════════════ BỘ QUY TẮC MẶC ĐỊNH (R-14-02-19, -20) ═══════════════
-- (thứ tự, Code mẫu cùng dòng, TriggerCode, Channel 0 Email / 1 SMS / 2 Internal, LeadOffset, SendAtTime, IsActive)
DECLARE @Rule TABLE (Ord int NOT NULL PRIMARY KEY, TemplateCode nvarchar(50) COLLATE DATABASE_DEFAULT NOT NULL, TriggerCode nvarchar(50) COLLATE DATABASE_DEFAULT NOT NULL, Channel tinyint NOT NULL,
                     LeadOffset int NULL, SendAtTime time(0) NULL, IsActive bit NOT NULL);
INSERT @Rule (Ord, TemplateCode, TriggerCode, Channel, LeadOffset, SendAtTime, IsActive) VALUES
    ( 1, N'TPL_BOOKING_CONFIRMED_EMAIL',               N'EV-01',              0, NULL, NULL,    1),
    ( 2, N'TPL_CHECKIN_REMINDER_EMAIL',                N'CHECKIN_REMINDER',   0, 1,    '09:00', 1),
    ( 3, N'TPL_WELCOME_CHECKIN_EMAIL',                 N'EV-03',              0, NULL, NULL,    1),
    ( 4, N'TPL_WELCOME_CHECKIN_SMS',                   N'EV-03',              1, NULL, NULL,    0),
    ( 5, N'TPL_CHECKOUT_REMINDER_SMS',                 N'CHECKOUT_REMINDER',  1, 60,   NULL,    0),
    ( 6, N'TPL_INVOICE_ISSUED_EMAIL',                  N'EV-12',              0, NULL, NULL,    1),
    ( 7, N'TPL_RESERVATION_CANCELLED_EMAIL',           N'EV-09',              0, NULL, NULL,    1),
    ( 8, N'TPL_BIRTHDAY_GREETING_EMAIL',               N'BIRTHDAY_GREETING',  0, 0,    '09:00', 0),
    ( 9, N'TPL_STOCK_NEGATIVE_ALERT_INTERNAL',         N'EV-13',              2, NULL, NULL,    1),
    (10, N'TPL_NIGHT_AUDIT_FAILED_ALERT_INTERNAL',     N'EV-23',              2, NULL, NULL,    1),
    (11, N'TPL_RESERVATION_CHANGED_EMAIL',             N'EV-20',              0, NULL, NULL,    0),
    (12, N'TPL_SHIFT_DIFFERENCE_ALERT_INTERNAL',       N'EV-14',              2, NULL, NULL,    1),
    (13, N'TPL_HOLD_UNTIL_ALERT_INTERNAL',             N'HOLD_UNTIL',         2, 60,   NULL,    1),
    (14, N'TPL_NIGHT_AUDIT_WARNING_ALERT_INTERNAL',    N'EV-10',              2, NULL, NULL,    1),
    (15, N'TPL_CHANNEL_NO_ROOM_ALERT_INTERNAL',        N'EV-32',              2, NULL, NULL,    1),
    (16, N'TPL_BOOKING_CONFIRMED_SMS',                 N'EV-01',              1, NULL, NULL,    0),
    (17, N'TPL_RESERVATION_CANCELLED_SMS',             N'EV-09',              1, NULL, NULL,    0);

IF (SELECT COUNT(*) FROM (SELECT DISTINCT TriggerCode, Channel FROM @Rule) d) <> 17 OR (SELECT COUNT(*) FROM @Rule) <> 17 OR (SELECT COUNT(*) FROM @Rule WHERE IsActive = 1) <> 11
    THROW 52702, N'Bộ quy tắc khai trong script không đúng 17 cặp (loại, kênh) khác nhau với 11 quy tắc hoạt động. Không có gì bị đổi.', 1;

DECLARE @Now datetime2 = DATEADD(HOUR, 7, SYSUTCDATETIME());   -- giờ Việt Nam
DECLARE @NHotel int, @NAdded int, @Before int, @Missing int, @Changed int;
-- Ảnh chụp dòng có sẵn để chứng minh script không đổi / xoá dòng nào.
DECLARE @Old TABLE (Id int NOT NULL PRIMARY KEY, HotelId int NOT NULL, TriggerCode nvarchar(50) COLLATE DATABASE_DEFAULT NOT NULL, Channel tinyint NULL, TemplateId int NULL, LeadOffset int NULL,
                    SendAtTime time(0) NULL, IsActive bit NOT NULL, CreatedDate datetime2 NOT NULL, CreatedUser int NOT NULL, UpdatedDate datetime2 NULL, UpdatedUser int NULL);

PRINT N'CSDL: ' + DB_NAME() + CASE WHEN @DryRun = 1 THEN N'  [CHẠY THỬ — sẽ ROLLBACK]' ELSE N'  [CHẠY THẬT]' END;

BEGIN TRAN;

-- khoá khách sạn, mẫu và quy tắc tới hết giao dịch để hai lượt chạy song song không thêm trùng và không ai tắt mẫu giữa lúc kiểm và lúc thêm
SELECT @NHotel = COUNT(*) FROM dbo.Hotel WITH (HOLDLOCK);
INSERT @Old (Id, HotelId, TriggerCode, Channel, TemplateId, LeadOffset, SendAtTime, IsActive, CreatedDate, CreatedUser, UpdatedDate, UpdatedUser)
SELECT Id, HotelId, TriggerCode, Channel, TemplateId, LeadOffset, SendAtTime, IsActive, CreatedDate, CreatedUser, UpdatedDate, UpdatedUser
FROM dbo.NotificationRule WITH (UPDLOCK, HOLDLOCK);
SELECT @Before = COUNT(*) FROM @Old;

-- Quy tắc CÒN THIẾU của từng khách sạn kèm mẫu cùng Code của chính khách sạn đó (TemplateId NULL = không dùng được).
DECLARE @Need TABLE (HotelId int NOT NULL, Ord int NOT NULL, TemplateId int NULL, Reason nvarchar(100) NULL, PRIMARY KEY (HotelId, Ord));
INSERT @Need (HotelId, Ord, TemplateId, Reason)
SELECT h.Id, r.Ord,
       CASE WHEN t.Id IS NOT NULL AND t.TriggerCode = r.TriggerCode AND t.Channel = r.Channel AND (r.IsActive = 0 OR t.IsActive = 1) THEN t.Id END,
       CASE WHEN t.Id IS NULL THEN N'thiếu mẫu'
            WHEN t.TriggerCode <> r.TriggerCode OR t.Channel <> r.Channel THEN N'mẫu cùng mã nhưng khác loại hoặc kênh'
            WHEN r.IsActive = 1 AND t.IsActive = 0 THEN N'mẫu đã ngừng hoạt động mà quy tắc mặc định hoạt động'
       END
FROM dbo.Hotel h
CROSS JOIN @Rule r
LEFT JOIN dbo.NotificationTemplate t WITH (HOLDLOCK) ON t.HotelId = h.Id AND t.Code = r.TemplateCode COLLATE Vietnamese_100_CI_AS
WHERE NOT EXISTS (SELECT 1 FROM dbo.NotificationRule x WHERE x.HotelId = h.Id AND x.TriggerCode = r.TriggerCode AND x.Channel = r.Channel);

IF EXISTS (SELECT 1 FROM @Need WHERE TemplateId IS NULL)
BEGIN
    SELECT CAST(N'THIẾU MẪU' AS nvarchar(12)) AS CanhBao, n.HotelId, r.TemplateCode, r.TriggerCode, r.Channel, n.Reason
    FROM @Need n JOIN @Rule r ON r.Ord = n.Ord WHERE n.TemplateId IS NULL ORDER BY n.HotelId, n.Ord;
    THROW 52705, N'Có khách sạn thiếu mẫu cần cho quy tắc mặc định (xem danh sách vừa in): chạy 2026-11-29_seed-mau-thong-bao-theo-khach-san.sql hoặc bật / sửa mẫu rồi chạy lại. Không có gì bị đổi.', 1;
END

IF @DryRun = 1
    SELECT CAST(N'SẼ THÊM quy tắc' AS nvarchar(16)) AS ChuThich, n.HotelId, COUNT(*) AS SoQuyTacThieu
    FROM @Need n GROUP BY n.HotelId ORDER BY n.HotelId;

-- Chỉ THÊM dòng còn thiếu theo (HotelId, TriggerCode, Channel); không UPDATE, không DELETE.
INSERT dbo.NotificationRule (HotelId, TriggerCode, Channel, TemplateId, LeadOffset, SendAtTime, IsActive, CreatedDate, CreatedUser)
SELECT n.HotelId, r.TriggerCode, r.Channel, n.TemplateId, r.LeadOffset, r.SendAtTime, r.IsActive, @Now, 0
FROM @Need n JOIN @Rule r ON r.Ord = n.Ord
WHERE NOT EXISTS (SELECT 1 FROM dbo.NotificationRule x WITH (UPDLOCK, HOLDLOCK) WHERE x.HotelId = n.HotelId AND x.TriggerCode = r.TriggerCode AND x.Channel = r.Channel)
ORDER BY n.HotelId, r.Ord;
SET @NAdded = @@ROWCOUNT;

-- ═══════════════ KIỂM LẠI ═══════════════
SELECT @Missing = COUNT(*) FROM dbo.Hotel h CROSS JOIN @Rule r
WHERE NOT EXISTS (SELECT 1 FROM dbo.NotificationRule x WHERE x.HotelId = h.Id AND x.TriggerCode = r.TriggerCode AND x.Channel = r.Channel);
IF @Missing > 0
    THROW 52703, N'Kiểm lại cuối: còn khách sạn thiếu quy tắc mặc định sau khi thêm. Đã ROLLBACK, không có gì bị đổi.', 1;
SELECT @Changed = COUNT(*) FROM (
    SELECT Id, HotelId, TriggerCode, Channel, TemplateId, LeadOffset, SendAtTime, IsActive, CreatedDate, CreatedUser, UpdatedDate, UpdatedUser FROM @Old
    EXCEPT
    SELECT Id, HotelId, TriggerCode COLLATE DATABASE_DEFAULT, Channel, TemplateId, LeadOffset, SendAtTime, IsActive, CreatedDate, CreatedUser, UpdatedDate, UpdatedUser FROM dbo.NotificationRule) d;
IF @Changed > 0
    THROW 52704, N'Có dòng quy tắc đã tồn tại bị đổi hoặc mất — script này chỉ được THÊM. Đã ROLLBACK.', 1;

PRINT N'Khách sạn: ' + CAST(@NHotel AS nvarchar(20)) + N' · quy tắc có sẵn (giữ nguyên): ' + CAST(@Before AS nvarchar(20)) + N' · quy tắc thêm mới: ' + CAST(@NAdded AS nvarchar(20));

IF @DryRun = 1
BEGIN
    ROLLBACK TRAN;
    PRINT N'>>> CHẠY THỬ (@DryRun = 1): đã ROLLBACK, CSDL KHÔNG đổi. Duyệt số trên rồi đặt @DryRun = 0 để chạy thật.';
END
ELSE
BEGIN
    COMMIT TRAN;
    PRINT N'>>> ĐÃ CHẠY THẬT (COMMIT).';
END

-- ── Ghi sổ — NGOÀI giao dịch; chỉ khi chạy thật; thời gian = giờ Việt Nam ──
IF @DryRun = 0
BEGIN
    UPDATE adm.SchemaVersion SET LastAppliedAt = DATEADD(HOUR, 7, SYSUTCDATETIME()), RunCount = RunCount + 1, AppliedBy = SUSER_SNAME(), HostName = HOST_NAME()
    WHERE Script = N'2026-11-29_seed-quy-tac-thong-bao-theo-khach-san.sql';
    IF @@ROWCOUNT = 0
        INSERT INTO adm.SchemaVersion (Script, AppVersion, AppliedAt, LastAppliedAt)
        VALUES (N'2026-11-29_seed-quy-tac-thong-bao-theo-khach-san.sql', @AppVersion, DATEADD(HOUR, 7, SYSUTCDATETIME()), DATEADD(HOUR, 7, SYSUTCDATETIME()));
END
