/*
   2026-11-29 — seed-mau-thong-bao-theo-khach-san (PMS): nạp BỘ 17 MẪU THÔNG BÁO MẶC ĐỊNH cho MỌI khách sạn đang có (module NotificationTemplate #42; F-14-01 R-14-01-22, -23, -26, -27; A-101 — dev chốt 2026-11-29).
   Nội dung: NGUYÊN VĂN bảng dữ liệu khởi tạo ở doc/modules/MOD-14_thong-bao-tu-dong/05_du-lieu.md (Code, Name, TriggerCode, Channel, Subject, BodyTemplate; mẫu SMS Subject NULL; IsActive = 1). KHÔNG nạp quy tắc thông báo (làm ở #43).

   CSDL ĐÍCH: OPER (CSDL NGHIỆP VỤ của PMS, vd HMS.OPER). KHÔNG chạy trên CSDL của máy chủ SSO (tự từ chối nếu thấy adm.IdpSession / adm.App — dừng 52002).
   Phụ thuộc: schema nghiệp vụ đã cài + 2026-11-20_adm-tables-for-app-db.sql (adm.SchemaVersion) + 2026-11-29_thong-bao-mau-quy-tac-theo-khach-san.sql (HotelId NOT NULL — chạy TRƯỚC, thiếu thì dừng 52701).

   Nhóm: A (chỉ THÊM dữ liệu). Với từng khách sạn (mọi dòng dbo.Hotel, không lọc trạng thái [AI đề xuất]) và từng mẫu: tìm theo (HotelId, Code) — thiếu thì THÊM, đã có thì KHÔNG sửa (kể cả bản đã chỉnh hoặc đã tắt).
   Chạy lặp an toàn: CÓ — lần hai thêm 0 dòng. Mẫu mặc định đã bị xoá thật được thêm lại ở lần chạy sau (R-14-01-26). Khách sạn tạo sau: chạy lại script (R-14-01-24).
   Dòng thêm: CreatedDate = giờ Việt Nam (UTC+7), CreatedUser = 0 (Hệ thống), UpdatedDate / UpdatedUser để trống; KHÔNG ghi adm.Log từng dòng.
   MỘT giao dịch (XACT_ABORT ON, chờ khoá tối đa 30 giây). MẶC ĐỊNH @DryRun = 1: làm hết rồi ROLLBACK.

   MÃ LỖI (THROW): 52001 sai bảng mã · 52002 chạy nhầm CSDL / thiếu bảng · 52003 chưa xác nhận CSDL · 52701 HotelId còn cho phép trống (chạy script đổi cột trước) ·
         52702 bộ mẫu khai trong script không đủ 17 mã · 52703 kiểm lại cuối: còn khách sạn thiếu mẫu · 52704 dòng có sẵn bị đổi hoặc mất (không được phép).

   Chạy:  sqlcmd -S <máy> -d <CSDL nghiệp vụ> -E -b -I -f 65001 -i scripts\sql\2026-11-29_seed-mau-thong-bao-theo-khach-san.sql   (chạy ở thư mục repo hms-pms)
          SAO LƯU CSDL trước khi chạy thật. Trước đó SỬA @ConfirmDb = đúng tên CSDL; kiểm bằng @DryRun = 1; duyệt xong đặt @DryRun = 0.
   Rollback (KHÔNG tự chạy): khôi phục từ bản sao lưu; hoặc xoá đúng các dòng CreatedUser = 0, UpdatedDate IS NULL do lượt chạy thêm (chỉ khi chưa quy tắc / nhật ký nào trỏ tới).
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET LOCK_TIMEOUT 30000;
IF UNICODE(N'ồ') <> 7891 THROW 52001, N'Sai bang ma: chay lai bang sqlcmd -f 65001 -i <file>', 1;
IF OBJECT_ID(N'dbo.NotificationTemplate', N'U') IS NULL OR OBJECT_ID(N'dbo.Hotel', N'U') IS NULL OR OBJECT_ID(N'adm.SchemaVersion', N'U') IS NULL
   OR OBJECT_ID(N'adm.IdpSession', N'U') IS NOT NULL OR OBJECT_ID(N'adm.App', N'U') IS NOT NULL
    THROW 52002, N'Chạy nhầm CSDL hoặc thiếu bảng: script chỉ chạy trên CSDL NGHIỆP VỤ của PMS (cần NotificationTemplate, Hotel, adm.SchemaVersion; KHÔNG được có adm.IdpSession / adm.App của máy chủ SSO). Không có gì bị đổi.', 1;

-- ⚠ BẮT BUỘC SỬA: đặt đúng tên CSDL nghiệp vụ. Để trống / sai tên → dừng, không đổi gì.
DECLARE @ConfirmDb   sysname       = N'';
DECLARE @DryRun      bit           = 1;                  -- MẶC ĐỊNH 1 = chạy thử (làm hết rồi ROLLBACK) · duyệt xong đặt 0 = chạy thật (COMMIT)
DECLARE @AppVersion  nvarchar(20)  = N'0.1.0';           -- ghi sổ adm.SchemaVersion — sửa theo bản phát hành của phần mềm

IF @ConfirmDb = N'' OR DB_NAME() <> @ConfirmDb
    THROW 52003, N'CHƯA XÁC NHẬN CSDL: sửa dòng khai báo @ConfirmDb = đúng tên CSDL nghiệp vụ (đang kết nối CSDL khác hoặc để trống). Không có gì bị đổi.', 1;
IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.NotificationTemplate') AND name = N'HotelId' AND is_nullable = 1)
    THROW 52701, N'NotificationTemplate.HotelId còn cho phép trống: chạy script 2026-11-29_thong-bao-mau-quy-tac-theo-khach-san.sql trước. Không có gì bị đổi.', 1;

-- ═══════════════ BỘ MẪU MẶC ĐỊNH (nguyên văn SRS) ═══════════════
DECLARE @Tpl TABLE (Ord int NOT NULL PRIMARY KEY, Code nvarchar(50) COLLATE DATABASE_DEFAULT NOT NULL, Name nvarchar(200) NOT NULL, TriggerCode nvarchar(50) NOT NULL, Channel tinyint NOT NULL,
                    Subject nvarchar(200) NULL, BodyTemplate nvarchar(max) NOT NULL);
INSERT @Tpl (Ord, Code, Name, TriggerCode, Channel, Subject, BodyTemplate) VALUES
    (1, N'TPL_BOOKING_CONFIRMED_EMAIL', N'Xác nhận đặt phòng', N'EV-01', 0, N'Xác nhận đặt phòng {{BookingReference}} tại {{HotelName}}',
        N'Kính gửi {{GuestName}}, {{HotelName}} đã nhận đặt phòng {{BookingReference}} của quý khách, nhận phòng ngày {{CheckInDate}}, trả phòng ngày {{CheckOutDate}}. Cần hỗ trợ xin liên hệ {{HotelPhone}}. Trân trọng. {{BookingTerms}}'),
    (2, N'TPL_CHECKIN_REMINDER_EMAIL', N'Nhắc nhận phòng', N'CHECKIN_REMINDER', 0, N'Nhắc lịch nhận phòng tại {{HotelName}}',
        N'Kính gửi {{GuestName}}, quý khách có lịch nhận phòng ngày {{CheckInDate}} từ {{CheckInTime}} tại {{HotelName}}, mã đặt phòng {{BookingReference}}. Địa chỉ: {{HotelAddress}}. Liên hệ: {{HotelPhone}}. {{OptOutText}}'),
    (3, N'TPL_WELCOME_CHECKIN_EMAIL', N'Chào mừng Check-in', N'EV-03', 0, N'Chào mừng quý khách đến {{HotelName}}',
        N'Kính gửi {{GuestName}}, {{HotelName}} chào mừng quý khách đến phòng {{RoomCode}}. Giờ trả phòng {{CheckOutTime}} ngày {{CheckOutDate}}. Cần hỗ trợ xin liên hệ {{HotelPhone}}. {{OptOutText}}'),
    (4, N'TPL_WELCOME_CHECKIN_SMS', N'Chào mừng Check-in', N'EV-03', 1, NULL,
        N'{{HotelName}} chào mừng {{GuestName}} đến phòng {{RoomCode}}. Giờ trả phòng {{CheckOutTime}} ngày {{CheckOutDate}}. Cần hỗ trợ gọi {{HotelPhone}}. {{OptOutText}}'),
    (5, N'TPL_CHECKOUT_REMINDER_SMS', N'Nhắc trả phòng', N'CHECKOUT_REMINDER', 1, NULL,
        N'{{HotelName}} nhắc {{GuestName}}: giờ trả phòng {{CheckOutTime}} ngày {{CheckOutDate}}, phòng {{RoomCode}}. Cần gia hạn hoặc hỗ trợ gọi {{HotelPhone}}. {{OptOutText}}'),
    (6, N'TPL_INVOICE_ISSUED_EMAIL', N'Hoá đơn điện tử', N'EV-12', 0, N'Hoá đơn điện tử số {{InvoiceNumber}} từ {{HotelName}}',
        N'Kính gửi {{BuyerName}}, {{HotelName}} đã phát hành hoá đơn điện tử số {{InvoiceNumber}}. Mã tra cứu hoá đơn: {{LookupCode}}. Trân trọng.'),
    (7, N'TPL_RESERVATION_CANCELLED_EMAIL', N'Thông báo huỷ hoặc không đến', N'EV-09', 0, N'Đặt phòng {{BookingReference}}: {{CancelType}} phòng',
        N'Kính gửi {{GuestName}}, {{HotelName}} xác nhận phòng {{RoomTypeName}} của đặt phòng {{BookingReference}} (ngày {{CheckInDate}} và ngày {{CheckOutDate}}) đã ghi nhận: {{CancelType}}. Cần hỗ trợ xin liên hệ {{HotelPhone}}.'),
    (8, N'TPL_BIRTHDAY_GREETING_EMAIL', N'Chúc mừng sinh nhật', N'BIRTHDAY_GREETING', 0, N'{{HotelName}} chúc mừng sinh nhật {{GuestName}}',
        N'Kính gửi {{GuestName}}, {{HotelName}} xin chúc quý khách sinh nhật vui vẻ và hẹn gặp lại. Liên hệ: {{HotelPhone}}. {{OptOutText}}'),
    (9, N'TPL_STOCK_NEGATIVE_ALERT_INTERNAL', N'Cảnh báo tồn kho âm', N'EV-13', 2, N'Tồn kho âm: {{ProductName}} tại {{WarehouseName}}',
        N'Sản phẩm {{ProductName}} tại kho {{WarehouseName}} của {{HotelName}} có tồn {{CurrentStock}} sau dòng ghi kho ngày {{BusinessDate}}. Kiểm tra nhập kho hoặc điều chỉnh kiểm kê.'),
    (10, N'TPL_NIGHT_AUDIT_FAILED_ALERT_INTERNAL', N'Cảnh báo đóng ngày lỗi', N'EV-23', 2, N'Đóng ngày lỗi: {{HotelName}}',
        N'Đóng ngày {{BusinessDate}} của {{HotelName}} không hoàn tất, chưa đổi gì. Nguyên nhân: {{ErrorReason}}. Thử lại hoặc báo quản lý.'),
    (11, N'TPL_RESERVATION_CHANGED_EMAIL', N'Đơn đã thay đổi', N'EV-20', 0, N'Đặt phòng {{BookingReference}} đã thay đổi',
        N'Kính gửi {{GuestName}}, {{HotelName}} xác nhận đặt phòng {{BookingReference}} của quý khách đã được thay đổi: phòng {{RoomTypeName}}, nhận phòng ngày {{CheckInDate}}, trả phòng ngày {{CheckOutDate}}. Cần hỗ trợ xin liên hệ {{HotelPhone}}. Trân trọng.'),
    (12, N'TPL_SHIFT_DIFFERENCE_ALERT_INTERNAL', N'Cảnh báo ca đóng có chênh lệch', N'EV-14', 2, N'Ca {{ShiftId}} đóng có chênh lệch {{ShiftDifference}}',
        N'Ca {{ShiftId}} tại {{HotelName}} do người dùng {{ShiftUserId}} đóng ngày {{BusinessDate}} có chênh lệch tiền mặt {{ShiftDifference}}. Kiểm tra bảng kê thu chi của ca.'),
    (13, N'TPL_HOLD_UNTIL_ALERT_INTERNAL', N'Cảnh báo sắp hết hạn giữ phòng', N'HOLD_UNTIL', 2, N'Sắp hết hạn giữ phòng: {{BookingReference}}',
        N'Đơn {{BookingReference}} tại {{HotelName}} giữ phòng tới {{HoldUntil}}. Liên hệ đối tác để xác nhận hoặc nhả phòng.'),
    (14, N'TPL_NIGHT_AUDIT_WARNING_ALERT_INTERNAL', N'Cảnh báo đóng ngày có cảnh báo', N'EV-10', 2, N'Đóng ngày có cảnh báo: {{HotelName}} ngày {{BusinessDate}}',
        N'Đóng ngày {{BusinessDate}} của {{HotelName}} do người dùng {{CloseUserId}} thực hiện có {{WarningCount}} cảnh báo, trong đó {{HighWarningCount}} cảnh báo cao. Xem chi tiết ở báo cáo Night Audit của khách sạn.'),
    (15, N'TPL_CHANNEL_NO_ROOM_ALERT_INTERNAL', N'Cảnh báo đơn kênh bán hết phòng', N'EV-32', 2, N'Đơn kênh hết phòng: {{RoomTypeName}} đêm {{ShortageDate}}',
        N'Đơn kênh {{ChannelOrderCode}} tại {{HotelName}} chưa áp được vì loại phòng {{RoomTypeName}} thiếu {{ShortageRooms}} phòng từ đêm {{ShortageDate}}. Vào danh sách Cần xử lý của kết nối kênh bán để kiểm tra, xếp phòng hoặc quyết định áp dù hết phòng. Đơn khác cùng loại phòng và cùng đêm đầu tiên thiếu trong ngày hệ thống này không báo lại.'),
    (16, N'TPL_BOOKING_CONFIRMED_SMS', N'Xác nhận đặt phòng (SMS)', N'EV-01', 1, NULL,
        N'{{HotelName}} xác nhận đặt phòng {{BookingReference}} của {{GuestName}}: nhận phòng ngày {{CheckInDate}}, trả phòng ngày {{CheckOutDate}}. Liên hệ {{HotelPhone}}.'),
    (17, N'TPL_RESERVATION_CANCELLED_SMS', N'Thông báo huỷ hoặc không đến (SMS)', N'EV-09', 1, NULL,
        N'{{HotelName}} xác nhận phòng {{RoomTypeName}} của đặt phòng {{BookingReference}} đã ghi nhận: {{CancelType}}. Liên hệ {{HotelPhone}}.');

IF (SELECT COUNT(DISTINCT Code) FROM @Tpl) <> 17
    THROW 52702, N'Bộ mẫu khai trong script không đủ 17 mã khác nhau. Không có gì bị đổi.', 1;

DECLARE @Now datetime2 = DATEADD(HOUR, 7, SYSUTCDATETIME());   -- giờ Việt Nam
DECLARE @NHotel int, @NAdded int, @Before int, @Missing int, @Same int;
DECLARE @Old TABLE (Id int NOT NULL PRIMARY KEY, RowVer binary(8) NOT NULL);

PRINT N'CSDL: ' + DB_NAME() + CASE WHEN @DryRun = 1 THEN N'  [CHẠY THỬ — sẽ ROLLBACK]' ELSE N'  [CHẠY THẬT]' END;

BEGIN TRAN;

-- khoá khách sạn và mẫu tới hết giao dịch để hai lượt chạy song song không thêm trùng
SELECT @NHotel = COUNT(*) FROM dbo.Hotel WITH (HOLDLOCK);
INSERT @Old (Id, RowVer) SELECT Id, CONVERT(binary(8), RowVersion) FROM dbo.NotificationTemplate WITH (UPDLOCK, HOLDLOCK);
SELECT @Before = COUNT(*) FROM @Old;

IF @DryRun = 1
    SELECT CAST(N'SẼ THÊM mẫu' AS nvarchar(12)) AS ChuThich, h.Id AS HotelId, COUNT(*) AS SoMauThieu
    FROM dbo.Hotel h CROSS JOIN @Tpl t
    WHERE NOT EXISTS (SELECT 1 FROM dbo.NotificationTemplate x WHERE x.HotelId = h.Id AND x.Code = t.Code COLLATE Vietnamese_100_CI_AS)
    GROUP BY h.Id ORDER BY h.Id;

-- Chỉ THÊM dòng còn thiếu theo (HotelId, Code); không UPDATE, không DELETE.
INSERT dbo.NotificationTemplate (HotelId, Code, Name, TriggerCode, Channel, Subject, BodyTemplate, IsActive, CreatedDate, CreatedUser)
SELECT h.Id, t.Code, t.Name, t.TriggerCode, t.Channel, t.Subject, t.BodyTemplate, 1, @Now, 0
FROM dbo.Hotel h CROSS JOIN @Tpl t
WHERE NOT EXISTS (SELECT 1 FROM dbo.NotificationTemplate x WITH (UPDLOCK, HOLDLOCK) WHERE x.HotelId = h.Id AND x.Code = t.Code COLLATE Vietnamese_100_CI_AS)
ORDER BY h.Id, t.Ord;
SET @NAdded = @@ROWCOUNT;

-- ═══════════════ KIỂM LẠI ═══════════════
SELECT @Missing = COUNT(*) FROM dbo.Hotel h CROSS JOIN @Tpl t
WHERE NOT EXISTS (SELECT 1 FROM dbo.NotificationTemplate x WHERE x.HotelId = h.Id AND x.Code = t.Code COLLATE Vietnamese_100_CI_AS);
IF @Missing > 0
    THROW 52703, N'Kiểm lại cuối: còn khách sạn thiếu mẫu mặc định sau khi thêm. Đã ROLLBACK, không có gì bị đổi.', 1;
SELECT @Same = COUNT(*) FROM @Old o JOIN dbo.NotificationTemplate x ON x.Id = o.Id AND CONVERT(binary(8), x.RowVersion) = o.RowVer;
IF @Same <> @Before
    THROW 52704, N'Có dòng mẫu đã tồn tại bị đổi hoặc mất — script này chỉ được THÊM. Đã ROLLBACK.', 1;

PRINT N'Khách sạn: ' + CAST(@NHotel AS nvarchar(20)) + N' · mẫu có sẵn (giữ nguyên): ' + CAST(@Before AS nvarchar(20)) + N' · mẫu thêm mới: ' + CAST(@NAdded AS nvarchar(20));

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
    WHERE Script = N'2026-11-29_seed-mau-thong-bao-theo-khach-san.sql';
    IF @@ROWCOUNT = 0
        INSERT INTO adm.SchemaVersion (Script, AppVersion, AppliedAt, LastAppliedAt)
        VALUES (N'2026-11-29_seed-mau-thong-bao-theo-khach-san.sql', @AppVersion, DATEADD(HOUR, 7, SYSUTCDATETIME()), DATEADD(HOUR, 7, SYSUTCDATETIME()));
END
