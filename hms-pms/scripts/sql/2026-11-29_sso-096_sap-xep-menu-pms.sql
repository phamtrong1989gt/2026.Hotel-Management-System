/*
   2026-11-29 — sso-096_sap-xep-menu-pms (PMS): sắp xếp lại menu của phần mềm hms thành HAI VÙNG gốc, mỗi vùng có các nhóm gập mở theo chức năng
   (A-105 — dev: «phân nhóm lại menu chuyên nghiệp»). Tài liệu cấu trúc: _contracts/_plan/menu.md.

     Vùng «Nghiệp vụ»  : Lễ tân · Thu ngân · Kho hàng · Khai báo lưu trú · Đóng ngày
     Vùng «Thiết lập»  : Khách sạn và phòng · Dịch vụ và sản phẩm · Bảng giá · Đối tác và hạng khách · Danh mục chung · Quy định vận hành · Thông báo · Hoá đơn điện tử

   CHỈ đổi adm.RoleGroup (tên, cha, thứ tự, biểu tượng) và adm.RoleController (GroupId, Order). KHÔNG đổi adm.RoleAction, KHÔNG đổi adm.RoleDetail (quyền đã cấp giữ nguyên),
   KHÔNG đổi tên / RouterLink / IsShow của controller.
   Nhóm cũ được TÁI DÙNG (đổi tên + đổi cha, giữ Id) theo tên gốc cũ; chưa có thì tạo mới. Chạy lặp an toàn: CÓ (lần sau chỉ kiểm lại). Đúng cả khi chạy trên CSDL cài mới
   (sau các script sso-087…095 đã tạo nhóm gốc kiểu cũ) lẫn CSDL đã sắp xếp. MỘT giao dịch (XACT_ABORT ON). MẶC ĐỊNH @DryRun = 1: làm hết rồi ROLLBACK.

   MÃ LỖI (THROW): 52001 sai bảng mã · 52002 chạy nhầm CSDL · 52003 chưa xác nhận CSDL · 52181 không có phần mềm @AppCode · 52182 @AppCode là máy chủ SSO ·
         52901 hai nhóm cũ cùng tên gốc (không tái dùng được, cần xử tay) · 52902 controller khai báo không có trong adm.RoleController · 52910 hình dạng cuối sai · 52911 adm.RoleDetail bị đổi.

   Chạy:  sqlcmd -S <máy> -d <CSDL SSO> -E -b -I -f 65001 -i scripts\sql\2026-11-29_sso-096_sap-xep-menu-pms.sql   (chạy ở thư mục repo hms-pms)
          SAO LƯU CSDL SSO trước khi chạy thật. Trước đó SỬA @ConfirmDb = đúng tên CSDL SSO; kiểm bằng @DryRun = 1; duyệt xong đặt @DryRun = 0.
   Sau khi chạy thật: khởi động lại API SSO (nạp lại cache menu), đăng nhập lại PMS.
   Hoàn tác (KHÔNG tự chạy): khôi phục từ bản sao lưu.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET LOCK_TIMEOUT 30000;
IF UNICODE(N'ồ') <> 7891 THROW 52001, N'Sai bang ma: chay lai bang sqlcmd -f 65001 -i <file>', 1;
IF OBJECT_ID(N'adm.App', N'U') IS NULL OR OBJECT_ID(N'adm.RoleGroup', N'U') IS NULL OR OBJECT_ID(N'adm.RoleController', N'U') IS NULL OR OBJECT_ID(N'adm.RoleDetail', N'U') IS NULL
    OR COL_LENGTH(N'adm.RoleGroup', N'AppId') IS NULL OR COL_LENGTH(N'adm.RoleController', N'AppId') IS NULL
    THROW 52002, N'Chạy nhầm CSDL hoặc thiếu script nền: script này chỉ chạy trên CSDL SSO đã có adm.App / adm.RoleGroup / adm.RoleController / adm.RoleDetail. Không có gì bị đổi.', 1;
IF NOT EXISTS (SELECT 1 FROM adm.App WHERE Id = 1 AND Code = N'sso')
    THROW 52002, N'adm.App chưa có dòng Id = 1, Code = ''sso'' — không phải CSDL SSO hợp lệ. Không có gì bị đổi.', 1;

-- ⚠ BẮT BUỘC SỬA: đặt đúng tên CSDL SSO. Để trống / sai tên → dừng, không đổi gì.
DECLARE @ConfirmDb   sysname       = N'';
DECLARE @DryRun      bit           = 1;                  -- MẶC ĐỊNH 1 = chạy thử (làm hết rồi ROLLBACK) · duyệt xong đặt 0 = chạy thật (COMMIT)
DECLARE @AppCode     nvarchar(64)  = N'hms';             -- adm.App.Code của phần mềm (= app.yaml sso_code)
DECLARE @AppVersion  nvarchar(20)  = N'0.1.0';
DECLARE @UpdatedUser int           = 0;                  -- 0 = hệ thống / script

IF @ConfirmDb = N'' OR DB_NAME() <> @ConfirmDb
    THROW 52003, N'CHƯA XÁC NHẬN CSDL: sửa dòng khai báo @ConfirmDb = đúng tên CSDL SSO (đang kết nối CSDL khác hoặc để trống). Không có gì bị đổi.', 1;

DECLARE @AppId int, @AppType int;
SELECT @AppId = Id, @AppType = [Type] FROM adm.App WHERE Code = @AppCode;
IF @AppId IS NULL THROW 52181, N'Không có phần mềm nào mang mã @AppCode trong adm.App. Không có gì bị đổi.', 1;
IF @AppId = 1 OR @AppType = 1 THROW 52182, N'@AppCode trỏ tới phần mềm máy chủ SSO — script này chỉ sắp xếp menu của phần mềm NGHIỆP VỤ. Không có gì bị đổi.', 1;

-- ═══════════════ KHAI BÁO ═══════════════
-- Vùng gốc (ParentId = 0): ZKey, tên, biểu tượng, thứ tự.
DECLARE @Zone TABLE (ZKey varchar(10) NOT NULL PRIMARY KEY, Name nvarchar(400) COLLATE DATABASE_DEFAULT NOT NULL, Icon nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL, [Order] int NOT NULL, Id int NULL);
INSERT @Zone (ZKey, Name, Icon, [Order]) VALUES
    ('NV', N'Nghiệp vụ', N'work',     1),
    ('TL', N'Thiết lập', N'settings', 2);

-- Nhóm con: GKey, vùng, TÊN GỐC CŨ (nhóm gốc kiểu cũ được tái dùng; NULL = nhóm mới), tên mới, biểu tượng, thứ tự trong vùng.
DECLARE @Grp TABLE (GKey varchar(10) NOT NULL PRIMARY KEY, ZKey varchar(10) NOT NULL, OldName nvarchar(400) COLLATE DATABASE_DEFAULT NULL, Name nvarchar(400) COLLATE DATABASE_DEFAULT NOT NULL,
                    Icon nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL, [Order] int NOT NULL, Id int NULL, Fresh bit NOT NULL DEFAULT 0);
INSERT @Grp (GKey, ZKey, OldName, Name, Icon, [Order]) VALUES
    ('LT', 'NV', NULL,                         N'Lễ tân',               N'concierge',        1),
    ('TN', 'NV', N'Ca làm việc',               N'Thu ngân',             N'point_of_sale',    2),
    ('KH', 'NV', N'Kho hàng',                  N'Kho hàng',             N'inventory',        3),
    ('KB', 'NV', N'Khai báo lưu trú',          N'Khai báo lưu trú',     N'badge',            4),
    ('DN', 'NV', N'Đóng ngày',                 N'Đóng ngày',            N'event_available',  5),
    ('KP', 'TL', N'Cấu hình khách sạn',        N'Khách sạn và phòng',   N'apartment',        1),
    ('DV', 'TL', NULL,                         N'Dịch vụ và sản phẩm',  N'room_service',     2),
    ('BG', 'TL', N'Bảng giá',                  N'Bảng giá',             N'payments',         3),
    ('DT', 'TL', N'Khách hàng và đối tác',     N'Đối tác và hạng khách',N'groups',           4),
    ('DM', 'TL', N'Danh mục dùng chung',       N'Danh mục chung',       N'category',         5),
    ('VH', 'TL', NULL,                         N'Quy định vận hành',    N'tune',             6),
    ('TB', 'TL', N'Thông báo',                 N'Thông báo',            N'notifications',    7),
    ('HD', 'TL', N'Hoá đơn điện tử',           N'Hoá đơn điện tử',      N'receipt_long',     8);

-- Mục menu: controller → nhóm, thứ tự trong nhóm.
DECLARE @Move TABLE (ControllerId nvarchar(200) COLLATE DATABASE_DEFAULT NOT NULL PRIMARY KEY, GKey varchar(10) NOT NULL, [Order] int NOT NULL);
INSERT @Move (ControllerId, GKey, [Order]) VALUES
    (N'Customer', 'LT', 4),
    (N'StockTransfer', 'KH', 3),
    (N'NightAudit', 'DN', 1),
    (N'Hotel', 'KP', 1), (N'Zone', 'KP', 2), (N'Floor', 'KP', 3), (N'RoomType', 'KP', 4), (N'Room', 'KP', 5),
    (N'RoomConnection', 'KP', 6), (N'RoomAdvancedNote', 'KP', 7), (N'RoomBlock', 'KP', 8),
    (N'ServiceType', 'DV', 1), (N'Service', 'DV', 2), (N'HotelServiceBinding', 'DV', 3), (N'Product', 'DV', 4),
    (N'MeasureUnit', 'DV', 5), (N'Warehouse', 'DV', 6), (N'TaxAndServiceCharge', 'DV', 7),
    (N'TicketPriceForDay', 'BG', 1), (N'TicketPriceForHour', 'BG', 2), (N'TicketPriceEarlyLate', 'BG', 3),
    (N'GuestClass', 'DT', 1), (N'PartnerGroup', 'DT', 2), (N'Partner', 'DT', 3),
    (N'BookingStatus', 'DM', 1), (N'PaymentMethod', 'DM', 2), (N'AdvancedNote', 'DM', 3), (N'ComplaintCategory', 'DM', 4),
    (N'ShiftDefinition', 'VH', 1), (N'DeclarationSetting', 'VH', 2),
    (N'NotificationTemplate', 'TB', 1), (N'NotificationRule', 'TB', 2), (N'NotificationSetting', 'TB', 3),
    (N'EInvoiceProvider', 'HD', 1), (N'EInvoiceTaxRateMap', 'HD', 2);

-- Controller khai ở đây mà CHƯA có trong CSDL (chức năng chưa đăng ký): bỏ qua, không lỗi. Có controller nhưng thuộc AppId khác: không đụng.
DECLARE @Now datetime2 = DATEADD(HOUR, 7, SYSUTCDATETIME());
DECLARE @n int, @DetailBefore int, @DetailAfter int, @nZoneNew int = 0, @nGrpNew int = 0, @nGrpReuse int = 0, @nMoved int = 0, @nSkipped int = 0;
PRINT N'CSDL: ' + DB_NAME() + CASE WHEN @DryRun = 1 THEN N'  [CHẠY THỬ — sẽ ROLLBACK]' ELSE N'  [CHẠY THẬT]' END + N' · phần mềm ' + @AppCode + N' (adm.App.Id = ' + CAST(@AppId AS nvarchar(20)) + N')';
SELECT @DetailBefore = COUNT(*) FROM adm.RoleDetail;

BEGIN TRAN;

-- ═══════════════ 1. Vùng gốc ═══════════════
UPDATE z SET z.Id = (SELECT MIN(x.Id) FROM adm.RoleGroup x WHERE x.AppId = @AppId AND x.ParentId = 0 AND x.Name = z.Name COLLATE DATABASE_DEFAULT) FROM @Zone z;
INSERT adm.RoleGroup (Name, Icon, Description, [Order], IsShow, ParentId, AppId, CreatedDate, CreatedUser)
SELECT z.Name, z.Icon, N'Vùng menu', z.[Order], 1, 0, @AppId, @Now, @UpdatedUser FROM @Zone z WHERE z.Id IS NULL;
SET @nZoneNew = @@ROWCOUNT;
UPDATE z SET z.Id = (SELECT MIN(x.Id) FROM adm.RoleGroup x WHERE x.AppId = @AppId AND x.ParentId = 0 AND x.Name = z.Name COLLATE DATABASE_DEFAULT) FROM @Zone z;
UPDATE g SET g.[Order] = z.[Order], g.IsShow = 1, g.UpdatedDate = @Now, g.UpdatedUser = @UpdatedUser
FROM adm.RoleGroup g JOIN @Zone z ON z.Id = g.Id WHERE g.[Order] <> z.[Order] OR g.IsShow = 0;

-- ═══════════════ 2. Nhóm con: tái dùng nhóm cũ (theo tên gốc cũ) hoặc tạo mới ═══════════════
-- 2a. Đã đúng chỗ (cùng cha, cùng tên mới).
UPDATE g SET g.Id = (SELECT MIN(x.Id) FROM adm.RoleGroup x WHERE x.AppId = @AppId AND x.ParentId = z.Id AND x.Name = g.Name COLLATE DATABASE_DEFAULT)
FROM @Grp g JOIN @Zone z ON z.ZKey = g.ZKey;
-- 2b. Chưa có: tái dùng nhóm gốc kiểu cũ. Hai nhóm gốc cũ cùng tên ⇒ không đoán.
IF EXISTS (SELECT 1 FROM @Grp g WHERE g.Id IS NULL AND g.OldName IS NOT NULL
           AND (SELECT COUNT(*) FROM adm.RoleGroup x WHERE x.AppId = @AppId AND x.ParentId = 0 AND x.Name = g.OldName COLLATE DATABASE_DEFAULT) > 1)
    THROW 52901, N'Có hai nhóm gốc cũ cùng tên cần tái dùng — xử tay (gộp hoặc đổi tên) rồi chạy lại. Không có gì bị đổi.', 1;
UPDATE g SET g.Id = (SELECT MIN(x.Id) FROM adm.RoleGroup x WHERE x.AppId = @AppId AND x.ParentId = 0 AND x.Name = g.OldName COLLATE DATABASE_DEFAULT)
FROM @Grp g WHERE g.Id IS NULL AND g.OldName IS NOT NULL;
UPDATE x SET x.Name = g.Name, x.Icon = g.Icon, x.ParentId = z.Id, x.[Order] = g.[Order], x.IsShow = 1, x.UpdatedDate = @Now, x.UpdatedUser = @UpdatedUser
FROM adm.RoleGroup x JOIN @Grp g ON g.Id = x.Id JOIN @Zone z ON z.ZKey = g.ZKey
WHERE x.ParentId <> z.Id;                       -- chỉ nhóm đang ở sai chỗ (tái dùng)
SET @nGrpReuse = @@ROWCOUNT;
-- 2c. Vẫn chưa có: tạo mới.
INSERT adm.RoleGroup (Name, Icon, Description, [Order], IsShow, ParentId, AppId, CreatedDate, CreatedUser)
SELECT g.Name, g.Icon, N'', g.[Order], 1, z.Id, @AppId, @Now, @UpdatedUser FROM @Grp g JOIN @Zone z ON z.ZKey = g.ZKey WHERE g.Id IS NULL;
SET @nGrpNew = @@ROWCOUNT;
UPDATE g SET g.Id = (SELECT MIN(x.Id) FROM adm.RoleGroup x WHERE x.AppId = @AppId AND x.ParentId = z.Id AND x.Name = g.Name COLLATE DATABASE_DEFAULT)
FROM @Grp g JOIN @Zone z ON z.ZKey = g.ZKey;
-- 2d. Thứ tự: nhóm đã đúng chỗ cũng được đặt lại thứ tự theo bảng khai báo.
UPDATE x SET x.[Order] = g.[Order], x.IsShow = 1, x.UpdatedDate = @Now, x.UpdatedUser = @UpdatedUser
FROM adm.RoleGroup x JOIN @Grp g ON g.Id = x.Id WHERE x.[Order] <> g.[Order] OR x.IsShow = 0;

-- ═══════════════ 3. Mục menu (controller) ═══════════════
SELECT @nSkipped = COUNT(*) FROM @Move m WHERE NOT EXISTS (SELECT 1 FROM adm.RoleController c WHERE c.AppId = @AppId AND c.Id = m.ControllerId);
UPDATE c SET c.GroupId = g.Id, c.[Order] = m.[Order], c.UpdatedDate = @Now, c.UpdatedUser = @UpdatedUser
FROM adm.RoleController c JOIN @Move m ON m.ControllerId = c.Id JOIN @Grp g ON g.GKey = m.GKey
WHERE c.AppId = @AppId AND (c.GroupId <> g.Id OR c.[Order] <> m.[Order]);
SET @nMoved = @@ROWCOUNT;

-- ═══════════════ 4. Kiểm lại hình dạng cuối ═══════════════
IF EXISTS (SELECT 1 FROM @Grp g WHERE g.Id IS NULL) OR EXISTS (SELECT 1 FROM @Zone z WHERE z.Id IS NULL)
    THROW 52910, N'Hình dạng cuối sai: còn nhóm / vùng chưa có Id. ROLLBACK.', 1;
IF EXISTS (SELECT 1 FROM @Move m JOIN @Grp g ON g.GKey = m.GKey JOIN adm.RoleController c ON c.AppId = @AppId AND c.Id = m.ControllerId WHERE c.GroupId <> g.Id)
    THROW 52910, N'Hình dạng cuối sai: còn controller chưa nằm đúng nhóm. ROLLBACK.', 1;
SELECT @DetailAfter = COUNT(*) FROM adm.RoleDetail;
IF @DetailAfter <> @DetailBefore THROW 52911, N'adm.RoleDetail bị đổi (script không được cấp / thu quyền). ROLLBACK.', 1;

PRINT N'1. Vùng gốc: thêm ' + CAST(@nZoneNew AS nvarchar(10)) + N' (đã có thì giữ).';
PRINT N'2. Nhóm con: tái dùng nhóm cũ (đổi tên / cha) ' + CAST(@nGrpReuse AS nvarchar(10)) + N', tạo mới ' + CAST(@nGrpNew AS nvarchar(10)) + N'.';
PRINT N'3. Mục menu: chuyển nhóm / đổi thứ tự ' + CAST(@nMoved AS nvarchar(10)) + N' controller; bỏ qua ' + CAST(@nSkipped AS nvarchar(10)) + N' (chưa đăng ký).';
PRINT N'4. adm.RoleDetail không đổi (' + CAST(@DetailAfter AS nvarchar(10)) + N' dòng) — quyền đã cấp giữ nguyên.';
-- Nhóm gốc kiểu cũ còn sót (không thuộc bảng khai báo): chỉ liệt kê để dev biết, KHÔNG xoá.
SELECT N'Nhóm gốc còn lại ngoài hai vùng' AS GhiChu, x.Id, x.Name, (SELECT COUNT(*) FROM adm.RoleController c WHERE c.AppId = @AppId AND c.GroupId = x.Id) AS SoMuc
FROM adm.RoleGroup x WHERE x.AppId = @AppId AND x.ParentId = 0 AND x.Id NOT IN (SELECT Id FROM @Zone);

IF @DryRun = 1
BEGIN
    ROLLBACK TRAN;
    PRINT N'>>> CHẠY THỬ (@DryRun = 1): đã ROLLBACK, CSDL KHÔNG đổi. Duyệt các dòng trên rồi đặt @DryRun = 0 để chạy thật.';
END
ELSE
BEGIN
    COMMIT TRAN;
    PRINT N'>>> ĐÃ CHẠY THẬT (COMMIT). Khởi động lại API SSO để nạp lại menu.';
END;

IF @DryRun = 0
BEGIN
    UPDATE adm.SchemaVersion SET LastAppliedAt = DATEADD(HOUR, 7, SYSUTCDATETIME()), RunCount = RunCount + 1, AppliedBy = SUSER_SNAME(), HostName = HOST_NAME()
    WHERE Script = N'2026-11-29_sso-096_sap-xep-menu-pms.sql';
    IF @@ROWCOUNT = 0
        INSERT INTO adm.SchemaVersion (Script, AppVersion, AppliedAt, LastAppliedAt)
        VALUES (N'2026-11-29_sso-096_sap-xep-menu-pms.sql', @AppVersion, DATEADD(HOUR, 7, SYSUTCDATETIME()), DATEADD(HOUR, 7, SYSUTCDATETIME()));
END;
