/*
   2026-11-29 — seed-bo-chuan-khach-san (PMS): nạp BỘ CHUẨN danh mục + cấu hình vận hành cho MỌI khách sạn đang hoạt động
   (A-106 — dev: «tạo các danh mục hotel chuẩn bao gồm cả cấu hình»). Bổ sung phần MOD-01 đã có (hạng khách, đơn vị tính, nguồn đặt, ghi chú, khiếu nại, hình thức thanh toán, thuế).

   Nạp (mỗi khách sạn, THEO (HotelId, Mã) và (HotelId, Tên): có rồi thì GIỮ NGUYÊN, không đè, không trùng):
     Kho            : + Kho minibar, Kho buồng phòng                                   (Kho chính đã có)
     Thuế           : + VAT 0 %, 5 %                                                   (8 %, 10 %, phí dịch vụ 5 % đã có)
     Khu vực / tầng : Khối khách sạn (loại Hotel) + Tầng 1…5
     Loại phòng     : Standard đơn · Standard đôi · Deluxe · Family · Suite
     Loại dịch vụ   : 6 loại doanh thu + 4 loại thanh toán (thanh toán · đặt cọc · hoàn tiền · công nợ)
     Dịch vụ        : 14 dịch vụ doanh thu + 9 dịch vụ thanh toán (tiền mặt gắn ca: IsCash; chuyển khoản / thẻ / QR: KHÔNG bắt mã tham chiếu — dev 2026-12-09)
     Gán dịch vụ cấu hình (HotelServiceBinding): ROOM_DAY · ROOM_HOUR · EAL_IN · EAL_OUT · CANCEL_FEE · COMPENSATION
     Ca làm việc    : Ca sáng 06:00–14:00 · Ca chiều 14:00–22:00 · Ca đêm 22:00–06:00
     Nhóm đối tác   : Khách lẻ · Công ty / Doanh nghiệp · Đại lý du lịch · OTA (IsOta) + đối tác mặc định «Khách lẻ» (IsDefault)
     (tuỳ chọn) @NapPhongMau = 1 : 20 phòng MẪU (5 tầng × 4) để chạy thử luồng — CHỈ cho khách sạn dev / demo, mặc định 0.

   KHÔNG nạp (cố ý — đặc tả: «không có dòng thì dùng mặc định trong mã, không có dữ liệu khởi tạo»): ShiftSetting, StockSetting, FolioSetting, StayDeclarationSetting,
   NotificationHotelSetting, TicketPriceHourSetting, EInvoiceSetting. KHÔNG nạp giá phòng (bảng giá do khách sạn quyết), TimeSystem (ngày hệ thống, A-95 / D-31), thông tin công ty ở Hotel.
   Thuế suất / phí dịch vụ ở các dịch vụ là MẶC ĐỊNH để kế toán chỉnh (VAT 8 % khớp danh mục thuế của khách sạn; phí dịch vụ 0 %, riêng ăn uống 5 %).

   Cuối script IN kiểm tra sẵn sàng (cùng 8 điều kiện bắt buộc của F-02-14) cho từng khách sạn.

   CSDL ĐÍCH: OPER (CSDL NGHIỆP VỤ, vd HMS.OPER). KHÔNG chạy trên CSDL SSO (tự từ chối — 52002). Nhóm: A (chỉ THÊM). Chạy lặp an toàn: CÓ. MỘT giao dịch.
   MẶC ĐỊNH @DryRun = 1: làm hết rồi ROLLBACK.
   MÃ LỖI: 52001 sai bảng mã · 52002 chạy nhầm CSDL / thiếu bảng · 52003 chưa xác nhận CSDL · 52801 thiếu đơn vị tính nền (chạy bộ MOD-01 trước) · 52802 kiểm cuối sai.
   Chạy:  sqlcmd -S <máy> -d <CSDL nghiệp vụ> -E -b -I -f 65001 -i scripts/sql/2026-11-29_seed-bo-chuan-khach-san.sql   (SAO LƯU trước khi chạy thật; sửa @ConfirmDb)
   Hoàn tác (KHÔNG tự chạy): khôi phục từ bản sao lưu.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET LOCK_TIMEOUT 30000;
IF UNICODE(N'ồ') <> 7891 THROW 52001, N'Sai bang ma: chay lai bang sqlcmd -f 65001 -i <file>', 1;
IF OBJECT_ID(N'dbo.Hotel', N'U') IS NULL OR OBJECT_ID(N'dbo.Service', N'U') IS NULL OR OBJECT_ID(N'dbo.HotelServiceBinding', N'U') IS NULL OR OBJECT_ID(N'dbo.Unit', N'U') IS NULL
   OR OBJECT_ID(N'dbo.PartnerGroup', N'U') IS NULL OR OBJECT_ID(N'dbo.ShiftDefinition', N'U') IS NULL OR OBJECT_ID(N'adm.SchemaVersion', N'U') IS NULL
   OR OBJECT_ID(N'adm.IdpSession', N'U') IS NOT NULL OR OBJECT_ID(N'adm.App', N'U') IS NOT NULL
    THROW 52002, N'Chạy nhầm CSDL hoặc thiếu bảng: script chỉ chạy trên CSDL NGHIỆP VỤ của PMS (cần dbo.Hotel, Service, HotelServiceBinding, Unit, PartnerGroup, ShiftDefinition, adm.SchemaVersion; KHÔNG được có adm.IdpSession / adm.App của máy chủ SSO). Không có gì bị đổi.', 1;

-- ⚠ BẮT BUỘC SỬA: đặt đúng tên CSDL nghiệp vụ. Để trống / sai tên → dừng, không đổi gì.
DECLARE @ConfirmDb    sysname       = N'';
DECLARE @DryRun       bit           = 1;                  -- MẶC ĐỊNH 1 = chạy thử (làm hết rồi ROLLBACK) · duyệt xong đặt 0 = chạy thật (COMMIT)
DECLARE @NapPhongMau  bit           = 0;                  -- 1 = nạp thêm 20 phòng MẪU (chỉ khách sạn dev / demo)
DECLARE @AppVersion   nvarchar(20)  = N'0.1.0';
DECLARE @CreatedUser  int           = 0;                  -- 0 = Hệ thống

IF @ConfirmDb = N'' OR DB_NAME() <> @ConfirmDb
    THROW 52003, N'CHƯA XÁC NHẬN CSDL: sửa dòng khai báo @ConfirmDb = đúng tên CSDL nghiệp vụ (đang kết nối CSDL khác hoặc để trống). Không có gì bị đổi.', 1;

DECLARE @Now datetime2 = DATEADD(HOUR, 7, SYSUTCDATETIME());
DECLARE @Hotels TABLE (HotelId int NOT NULL PRIMARY KEY);
INSERT @Hotels SELECT Id FROM dbo.Hotel WHERE Status = 1;
IF NOT EXISTS (SELECT 1 FROM @Hotels) THROW 52802, N'Không có khách sạn đang hoạt động nào để nạp. Không có gì bị đổi.', 1;
IF EXISTS (SELECT 1 FROM @Hotels h WHERE NOT EXISTS (SELECT 1 FROM dbo.Unit u WHERE u.HotelId = h.HotelId AND u.Name = N'Đêm'))
    THROW 52801, N'Có khách sạn chưa có đơn vị tính nền (Đêm, Giờ, Lần, Người, Phần, Kg, Chuyến, Cái): chạy bộ danh mục MOD-01 trước. Không có gì bị đổi.', 1;

DECLARE @n int, @nWh int = 0, @nTax int = 0, @nZone int = 0, @nFloor int = 0, @nRT int = 0, @nST int = 0, @nSv int = 0, @nBind int = 0, @nShift int = 0, @nPG int = 0, @nPartner int = 0, @nRoom int = 0;
DECLARE @nHotel int = (SELECT COUNT(*) FROM @Hotels);
PRINT N'CSDL: ' + DB_NAME() + CASE WHEN @DryRun = 1 THEN N'  [CHẠY THỬ — sẽ ROLLBACK]' ELSE N'  [CHẠY THẬT]' END + N' · ' + CAST(@nHotel AS nvarchar(10)) + N' khách sạn';

BEGIN TRAN;

-- ═══════════════ 1. Kho ═══════════════
INSERT dbo.Warehouse (HotelId, Code, Name, IsActive, CreatedDate, CreatedUser)
SELECT h.HotelId, w.Code, w.Name, 1, @Now, @CreatedUser
FROM @Hotels h CROSS JOIN (VALUES (N'KHO_MINIBAR', N'Kho minibar'), (N'KHO_BUONG_PHONG', N'Kho buồng phòng')) w (Code, Name)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Warehouse x WHERE x.HotelId = h.HotelId AND (x.Code = w.Code OR x.Name = w.Name));
SET @nWh = @@ROWCOUNT;

-- ═══════════════ 2. Thuế (VAT 0 %, 5 %) ═══════════════
INSERT dbo.TaxAndServiceCharge (HotelId, Type, Percentage, Status, CreatedDate, CreatedUser)
SELECT h.HotelId, 0, t.P, 1, @Now, @CreatedUser
FROM @Hotels h CROSS JOIN (VALUES (CAST(0 AS decimal(5,3))), (CAST(5 AS decimal(5,3)))) t (P)
WHERE NOT EXISTS (SELECT 1 FROM dbo.TaxAndServiceCharge x WHERE x.HotelId = h.HotelId AND x.Type = 0 AND x.Percentage = t.P);
SET @nTax = @@ROWCOUNT;

-- ═══════════════ 3. Khu vực, tầng ═══════════════
INSERT dbo.Zone (HotelId, Code, Name, Type, Status, CreatedDate, CreatedUser)
SELECT h.HotelId, N'KHOI_KHACH_SAN', N'Khối khách sạn', 0, 1, @Now, @CreatedUser FROM @Hotels h
WHERE NOT EXISTS (SELECT 1 FROM dbo.Zone x WHERE x.HotelId = h.HotelId AND (x.Code = N'KHOI_KHACH_SAN' OR x.Name = N'Khối khách sạn'));
SET @nZone = @@ROWCOUNT;
INSERT dbo.Floor (HotelId, ZoneId, Code, Name, [Order], Status, CreatedDate, CreatedUser)
SELECT h.HotelId, z.Id, N'TANG_' + CAST(f.N AS nvarchar(3)), N'Tầng ' + CAST(f.N AS nvarchar(3)), f.N, 1, @Now, @CreatedUser
FROM @Hotels h CROSS JOIN (VALUES (1), (2), (3), (4), (5)) f (N)
JOIN dbo.Zone z ON z.HotelId = h.HotelId AND z.Code = N'KHOI_KHACH_SAN'
WHERE NOT EXISTS (SELECT 1 FROM dbo.Floor x WHERE x.HotelId = h.HotelId AND (x.Code = N'TANG_' + CAST(f.N AS nvarchar(3)) OR (x.ZoneId = z.Id AND x.Name = N'Tầng ' + CAST(f.N AS nvarchar(3)))));
SET @nFloor = @@ROWCOUNT;

-- ═══════════════ 4. Loại phòng ═══════════════
INSERT dbo.RoomType (HotelId, Code, Name, GuestNumber, [Order], Status, CreatedDate, CreatedUser)
SELECT h.HotelId, r.Code, r.Name, r.Guests, r.Ord, 1, @Now, @CreatedUser
FROM @Hotels h CROSS JOIN (VALUES
    (N'STD_DON', N'Standard đơn', 1, 1), (N'STD_DOI', N'Standard đôi', 2, 2), (N'DELUXE', N'Deluxe', 2, 3), (N'FAMILY', N'Family', 4, 4), (N'SUITE', N'Suite', 3, 5)) r (Code, Name, Guests, Ord)
WHERE NOT EXISTS (SELECT 1 FROM dbo.RoomType x WHERE x.HotelId = h.HotelId AND (x.Code = r.Code OR x.Name = r.Name));
SET @nRT = @@ROWCOUNT;

-- ═══════════════ 5. Loại dịch vụ (Nature 0 = doanh thu, 1 = thanh toán) ═══════════════
INSERT dbo.ServiceType (HotelId, Code, Name, Nature, RequireRoom, PaymentKind, Status, CreatedDate, CreatedUser)
SELECT h.HotelId, s.Code, s.Name, s.Nature, s.RequireRoom, s.Kind, 1, @Now, @CreatedUser
FROM @Hotels h CROSS JOIN (VALUES
    (N'TIEN_PHONG', N'Tiền phòng',            0, 1, CAST(NULL AS tinyint)),
    (N'PHU_PHI',    N'Phụ phí và đền bù',     0, 1, NULL),
    (N'AN_UONG',    N'Ăn uống',               0, 1, NULL),
    (N'MINIBAR',    N'Minibar và đồ uống',    0, 1, NULL),
    (N'TIEN_ICH',   N'Tiện ích và vận chuyển',0, 1, NULL),
    (N'GIAM_GIA',   N'Giảm giá',              0, 1, NULL),
    (N'THANH_TOAN', N'Thanh toán',            1, 0, CAST(0 AS tinyint)),
    (N'DAT_COC',    N'Đặt cọc',               1, 0, 1),
    (N'HOAN_TIEN',  N'Hoàn tiền',             1, 0, 2),
    (N'CONG_NO',    N'Công nợ',               1, 0, 3)) s (Code, Name, Nature, RequireRoom, Kind)
WHERE NOT EXISTS (SELECT 1 FROM dbo.ServiceType x WHERE x.HotelId = h.HotelId AND (x.Code = s.Code OR x.Name = s.Name));
SET @nST = @@ROWCOUNT;

-- ═══════════════ 6. Dịch vụ ═══════════════
-- Cột: mã · tên · loại · đơn vị · thuế % · phí DV % · IsNET · cho sửa giá · giảm giá toàn đơn · tiền mặt · bắt mã tham chiếu · kiểu bill · kho (mã)
DECLARE @Sv TABLE (Code nvarchar(50) COLLATE DATABASE_DEFAULT PRIMARY KEY, Name nvarchar(200) COLLATE DATABASE_DEFAULT, TypeCode nvarchar(50) COLLATE DATABASE_DEFAULT, UnitName nvarchar(100) COLLATE DATABASE_DEFAULT NULL,
                   Tax decimal(5,2), Svc decimal(5,2), IsNET bit, EditPrice bit, IsDiscount bit, IsCash bit, RefReq bit, BillType tinyint, Wh nvarchar(50) COLLATE DATABASE_DEFAULT NULL);
INSERT @Sv VALUES
 (N'TIEN_PHONG_NGAY',   N'Tiền phòng theo ngày',    N'TIEN_PHONG', N'Đêm',    8, 0, 1, 1, 0, 0, 0, 0, NULL),
 (N'TIEN_PHONG_GIO',    N'Tiền phòng theo giờ',     N'TIEN_PHONG', N'Giờ',    8, 0, 1, 1, 0, 0, 0, 0, NULL),
 (N'PHU_PHI_DEN_SOM',   N'Phụ phí nhận phòng sớm',  N'PHU_PHI',    N'Lần',    8, 0, 1, 1, 0, 0, 0, 0, NULL),
 (N'PHU_PHI_VE_MUON',   N'Phụ phí trả phòng muộn',  N'PHU_PHI',    N'Lần',    8, 0, 1, 1, 0, 0, 0, 0, NULL),
 (N'PHI_HUY_PHONG',     N'Phí huỷ phòng',           N'PHU_PHI',    N'Lần',    8, 0, 1, 1, 0, 0, 0, 0, NULL),
 (N'DEN_BU',            N'Đền bù cho khách',        N'PHU_PHI',    N'Lần',    8, 0, 1, 1, 0, 0, 0, 0, NULL),
 (N'PHU_THU_THEM_NGUOI',N'Phụ thu thêm người',      N'PHU_PHI',    N'Người',  8, 0, 1, 1, 0, 0, 0, 0, NULL),
 (N'AN_SANG',           N'Ăn sáng',                 N'AN_UONG',    N'Phần',   8, 5, 1, 1, 0, 0, 0, 0, NULL),
 (N'AN_UONG_KHAC',      N'Ăn uống tại phòng / nhà hàng', N'AN_UONG', N'Phần', 8, 5, 1, 1, 0, 0, 0, 0, NULL),
 (N'MINIBAR',           N'Minibar',                 N'MINIBAR',    N'Cái',    8, 0, 1, 0, 0, 0, 0, 1, N'KHO_MINIBAR'),
 (N'GIAT_UI',           N'Giặt ủi',                 N'TIEN_ICH',   N'Kg',     8, 0, 1, 1, 0, 0, 0, 0, NULL),
 (N'DUA_DON_SAN_BAY',   N'Đưa đón sân bay',         N'TIEN_ICH',   N'Chuyến', 8, 0, 1, 1, 0, 0, 0, 0, NULL),
 (N'THUE_XE',           N'Thuê xe',                 N'TIEN_ICH',   N'Ngày',   8, 0, 1, 1, 0, 0, 0, 0, NULL),
 (N'GIAM_GIA_DON',      N'Giảm giá toàn đơn',       N'GIAM_GIA',   N'Lần',    0, 0, 0, 1, 1, 0, 0, 0, NULL),
 (N'TT_TIEN_MAT',       N'Thanh toán tiền mặt',     N'THANH_TOAN', NULL,      0, 0, 0, 0, 0, 1, 0, 0, NULL),
 (N'TT_CHUYEN_KHOAN',   N'Thanh toán chuyển khoản', N'THANH_TOAN', NULL,      0, 0, 0, 0, 0, 0, 0, 0, NULL),
 (N'TT_THE',            N'Thanh toán thẻ',          N'THANH_TOAN', NULL,      0, 0, 0, 0, 0, 0, 0, 0, NULL),
 (N'TT_QR_VI',          N'Thanh toán QR / ví điện tử', N'THANH_TOAN', NULL,   0, 0, 0, 0, 0, 0, 0, 0, NULL),
 (N'DC_TIEN_MAT',       N'Đặt cọc tiền mặt',        N'DAT_COC',    NULL,      0, 0, 0, 0, 0, 1, 0, 0, NULL),
 (N'DC_CHUYEN_KHOAN',   N'Đặt cọc chuyển khoản',    N'DAT_COC',    NULL,      0, 0, 0, 0, 0, 0, 0, 0, NULL),
 (N'HT_TIEN_MAT',       N'Hoàn tiền mặt',           N'HOAN_TIEN',  NULL,      0, 0, 0, 0, 0, 1, 0, 0, NULL),
 (N'HT_CHUYEN_KHOAN',   N'Hoàn tiền chuyển khoản',  N'HOAN_TIEN',  NULL,      0, 0, 0, 0, 0, 0, 0, 0, NULL),
 (N'CN_CONG_TY',        N'Ghi nợ công ty',          N'CONG_NO',    NULL,      0, 0, 0, 0, 0, 0, 0, 0, NULL);
INSERT dbo.Service (HotelId, ServiceTypeId, Code, Name, UnitId, Price, TaxRate, ServiceCharge, IsNET, BillType, IsAllowEditPrice, IsDiscountTrans, IsCash, RequirePaymentRef, WarehouseId, Status, CreatedDate, CreatedUser)
SELECT h.HotelId, st.Id, v.Code, v.Name, u.Id, 0, v.Tax, v.Svc, v.IsNET, v.BillType, v.EditPrice, v.IsDiscount, v.IsCash, v.RefReq, w.Id, 1, @Now, @CreatedUser
FROM @Hotels h CROSS JOIN @Sv v
JOIN dbo.ServiceType st ON st.HotelId = h.HotelId AND st.Code = v.TypeCode
LEFT JOIN dbo.Unit u ON u.HotelId = h.HotelId AND u.Name = v.UnitName
LEFT JOIN dbo.Warehouse w ON w.HotelId = h.HotelId AND w.Code = v.Wh
WHERE NOT EXISTS (SELECT 1 FROM dbo.Service x WHERE x.HotelId = h.HotelId AND (x.Code = v.Code OR x.Name = v.Name))
  AND (v.UnitName IS NULL OR u.Id IS NOT NULL) AND (v.Wh IS NULL OR w.Id IS NOT NULL);
SET @nSv = @@ROWCOUNT;

-- ═══════════════ 7. Gán dịch vụ cấu hình ═══════════════
INSERT dbo.HotelServiceBinding (HotelId, BindingCode, ServiceId, CreatedDate, CreatedUser)
SELECT h.HotelId, b.BindingCode, s.Id, @Now, @CreatedUser
FROM @Hotels h CROSS JOIN (VALUES
    ('ROOM_DAY', N'TIEN_PHONG_NGAY'), ('ROOM_HOUR', N'TIEN_PHONG_GIO'), ('EAL_IN', N'PHU_PHI_DEN_SOM'), ('EAL_OUT', N'PHU_PHI_VE_MUON'),
    ('CANCEL_FEE', N'PHI_HUY_PHONG'), ('COMPENSATION', N'DEN_BU')) b (BindingCode, SvCode)
JOIN dbo.Service s ON s.HotelId = h.HotelId AND s.Code = b.SvCode
WHERE NOT EXISTS (SELECT 1 FROM dbo.HotelServiceBinding x WHERE x.HotelId = h.HotelId AND (x.BindingCode = b.BindingCode OR x.ServiceId = s.Id));
SET @nBind = @@ROWCOUNT;

-- ═══════════════ 8. Ca làm việc ═══════════════
INSERT dbo.ShiftDefinition (HotelId, Name, StartTime, EndTime, [Order], IsActive, CreatedDate, CreatedUser, UpdatedDate)
SELECT h.HotelId, c.Name, c.S, c.E, c.Ord, 1, @Now, @CreatedUser, @Now
FROM @Hotels h CROSS JOIN (VALUES
    (N'Ca sáng',  CAST('06:00' AS time(0)), CAST('14:00' AS time(0)), 1),
    (N'Ca chiều', CAST('14:00' AS time(0)), CAST('22:00' AS time(0)), 2),
    (N'Ca đêm',   CAST('22:00' AS time(0)), CAST('06:00' AS time(0)), 3)) c (Name, S, E, Ord)
WHERE NOT EXISTS (SELECT 1 FROM dbo.ShiftDefinition x WHERE x.HotelId = h.HotelId AND x.Name = c.Name);
SET @nShift = @@ROWCOUNT;

-- ═══════════════ 9. Nhóm đối tác + đối tác mặc định «Khách lẻ» ═══════════════
INSERT dbo.PartnerGroup (HotelId, Code, Name, Status, IsOta, CreatedDate, CreatedUser)
SELECT h.HotelId, g.Code, g.Name, 1, g.IsOta, @Now, @CreatedUser
FROM @Hotels h CROSS JOIN (VALUES
    (N'KHACH_LE', N'Khách lẻ', 0), (N'DOANH_NGHIEP', N'Công ty / Doanh nghiệp', 0), (N'DAI_LY', N'Đại lý du lịch', 0), (N'OTA', N'OTA (Booking, Agoda, Traveloka…)', 1)) g (Code, Name, IsOta)
WHERE NOT EXISTS (SELECT 1 FROM dbo.PartnerGroup x WHERE x.HotelId = h.HotelId AND (x.Code = g.Code OR x.Name = g.Name));
SET @nPG = @@ROWCOUNT;
INSERT dbo.Partner (HotelId, PartnerGroupId, Code, Name, IsDefault, Status, CreatedDate, CreatedUser)
SELECT h.HotelId, pg.Id, N'KHACH_LE', N'Khách lẻ', 1, 1, @Now, @CreatedUser
FROM @Hotels h JOIN dbo.PartnerGroup pg ON pg.HotelId = h.HotelId AND pg.Code = N'KHACH_LE'
WHERE NOT EXISTS (SELECT 1 FROM dbo.Partner x WHERE x.HotelId = h.HotelId AND (UPPER(x.Code) = N'KHACH_LE' OR x.IsDefault = 1));
SET @nPartner = @@ROWCOUNT;

-- ═══════════════ 10. (tuỳ chọn) Phòng MẪU: 5 tầng × 4 phòng ═══════════════
IF @NapPhongMau = 1
BEGIN
    INSERT dbo.Room (HotelId, ZoneId, FloorId, RoomTypeId, Code, [Order], Status, CreatedDate, CreatedUser)
    SELECT h.HotelId, z.Id, f.Id, rt.Id, CAST(f.[Order] * 100 + r.N AS nvarchar(10)), f.[Order] * 100 + r.N, 1, @Now, @CreatedUser
    FROM @Hotels h
    JOIN dbo.Zone z ON z.HotelId = h.HotelId AND z.Code = N'KHOI_KHACH_SAN'
    JOIN dbo.Floor f ON f.HotelId = h.HotelId AND f.ZoneId = z.Id AND f.Code LIKE N'TANG[_]%' AND f.[Order] BETWEEN 1 AND 5
    CROSS JOIN (VALUES (1), (2), (3), (4)) r (N)
    JOIN dbo.RoomType rt ON rt.HotelId = h.HotelId AND rt.Code = CASE WHEN f.[Order] < 5 THEN CASE r.N WHEN 1 THEN N'STD_DON' WHEN 2 THEN N'STD_DOI' WHEN 3 THEN N'DELUXE' ELSE N'FAMILY' END
                                                                   ELSE CASE r.N WHEN 1 THEN N'STD_DOI' WHEN 2 THEN N'DELUXE' ELSE N'SUITE' END END
    WHERE NOT EXISTS (SELECT 1 FROM dbo.Room x WHERE x.HotelId = h.HotelId AND x.Code = CAST(f.[Order] * 100 + r.N AS nvarchar(10)));
    SET @nRoom = @@ROWCOUNT;
END;

-- ═══════════════ 11. Kiểm sẵn sàng (cùng 8 điều kiện bắt buộc của F-02-14) ═══════════════
DECLARE @Bad int = 0;
SELECT @Bad = COUNT(*) FROM @Hotels h WHERE
       NOT EXISTS (SELECT 1 FROM dbo.Zone z WHERE z.HotelId = h.HotelId AND z.Type = 0 AND z.Status = 1)
    OR NOT EXISTS (SELECT 1 FROM dbo.RoomType t WHERE t.HotelId = h.HotelId AND t.Status = 1)
    OR NOT EXISTS (SELECT 1 FROM dbo.Service s JOIN dbo.ServiceType t ON t.Id = s.ServiceTypeId WHERE s.HotelId = h.HotelId AND s.Status = 1 AND t.Nature = 1 AND t.PaymentKind = 0 AND s.IsCash = 1)
    OR NOT EXISTS (SELECT 1 FROM dbo.Service s JOIN dbo.ServiceType t ON t.Id = s.ServiceTypeId WHERE s.HotelId = h.HotelId AND s.Status = 1 AND t.Nature = 1 AND t.PaymentKind = 1)
    OR NOT EXISTS (SELECT 1 FROM dbo.Service s JOIN dbo.ServiceType t ON t.Id = s.ServiceTypeId WHERE s.HotelId = h.HotelId AND s.Status = 1 AND t.Nature = 1 AND t.PaymentKind = 2)
    OR NOT EXISTS (SELECT 1 FROM dbo.HotelServiceBinding b JOIN dbo.Service s ON s.Id = b.ServiceId WHERE b.HotelId = h.HotelId AND b.BindingCode = 'ROOM_DAY' AND s.Status = 1);
IF @Bad > 0 THROW 52802, N'Kiểm cuối: còn khách sạn thiếu điều kiện bắt buộc (khu vực Hotel, loại phòng, thanh toán tiền mặt, đặt cọc, hoàn tiền, gán ROOM_DAY). ROLLBACK.', 1;

PRINT N'Đã thêm: kho ' + CAST(@nWh AS nvarchar(10)) + N' · thuế ' + CAST(@nTax AS nvarchar(10)) + N' · khu vực ' + CAST(@nZone AS nvarchar(10)) + N' · tầng ' + CAST(@nFloor AS nvarchar(10))
    + N' · loại phòng ' + CAST(@nRT AS nvarchar(10)) + N' · loại dịch vụ ' + CAST(@nST AS nvarchar(10)) + N' · dịch vụ ' + CAST(@nSv AS nvarchar(10)) + N' · gán cấu hình ' + CAST(@nBind AS nvarchar(10))
    + N' · ca ' + CAST(@nShift AS nvarchar(10)) + N' · nhóm đối tác ' + CAST(@nPG AS nvarchar(10)) + N' · đối tác ' + CAST(@nPartner AS nvarchar(10)) + N' · phòng mẫu ' + CAST(@nRoom AS nvarchar(10));
SELECT h.HotelId AS KhachSan,
       (SELECT COUNT(*) FROM dbo.Zone z WHERE z.HotelId = h.HotelId AND z.Type = 0 AND z.Status = 1) AS KhuVucHotel,
       (SELECT COUNT(*) FROM dbo.RoomType t WHERE t.HotelId = h.HotelId AND t.Status = 1) AS LoaiPhong,
       (SELECT COUNT(*) FROM dbo.Room r WHERE r.HotelId = h.HotelId AND r.Status = 1) AS Phong,
       (SELECT COUNT(*) FROM dbo.Service s WHERE s.HotelId = h.HotelId AND s.Status = 1) AS DichVu,
       (SELECT COUNT(*) FROM dbo.HotelServiceBinding b WHERE b.HotelId = h.HotelId) AS GanCauHinh,
       (SELECT COUNT(*) FROM dbo.ShiftDefinition d WHERE d.HotelId = h.HotelId AND d.IsActive = 1) AS Ca,
       (SELECT COUNT(*) FROM dbo.Partner p WHERE p.HotelId = h.HotelId AND p.IsDefault = 1) AS KhachLe
FROM @Hotels h;

IF @DryRun = 1
BEGIN
    ROLLBACK TRAN;
    PRINT N'>>> CHẠY THỬ (@DryRun = 1): đã ROLLBACK, CSDL KHÔNG đổi. Duyệt các số trên rồi đặt @DryRun = 0 để chạy thật.';
END
ELSE
BEGIN
    COMMIT TRAN;
    PRINT N'>>> ĐÃ CHẠY THẬT (COMMIT).';
END;

IF @DryRun = 0
BEGIN
    UPDATE adm.SchemaVersion SET LastAppliedAt = DATEADD(HOUR, 7, SYSUTCDATETIME()), RunCount = RunCount + 1, AppliedBy = SUSER_SNAME(), HostName = HOST_NAME()
    WHERE Script = N'2026-11-29_seed-bo-chuan-khach-san.sql';
    IF @@ROWCOUNT = 0
        INSERT INTO adm.SchemaVersion (Script, AppVersion, AppliedAt, LastAppliedAt)
        VALUES (N'2026-11-29_seed-bo-chuan-khach-san.sql', @AppVersion, DATEADD(HOUR, 7, SYSUTCDATETIME()), DATEADD(HOUR, 7, SYSUTCDATETIME()));
END;
