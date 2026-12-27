/*
   ⛔ HẾT HIỆU LỰC (A-97, 2026-11-26): sáu danh mục MOD-01 chuyển sang THEO KHÁCH SẠN. Sau khi chạy 2026-11-27_mod01-danh-muc-theo-khach-san.sql
   (hoặc trên CSDL cài mới từ schema.current.sql hiện hành) KHÔNG chạy script này: các lệnh INSERT không có HotelId (cột NOT NULL) và so trùng Code / Name
   toàn hệ thống. CSDL CHƯA chuyển mà cần dữ liệu này thì chạy script này TRƯỚC script 2026-11-27. Nội dung bên dưới giữ nguyên làm lịch sử.

   2026-11-22 — seed-danh-muc-khach-san (PMS): NẠP BỔ SUNG dữ liệu danh mục DÙNG CHUNG (MOD-01) theo nghiệp vụ khách sạn, để môi trường chạy thử có danh mục đủ dùng.
   Dev đã duyệt nguyên bản đề xuất (2026-11-22): 60 dòng cho 6 danh mục — Hạng khách +5 · Đơn vị tính +13 · Nguồn đặt phòng (bảng BookingStatus) +10 · Hình thức thanh toán (bảng Payment) +5 ·
   Loại khiếu nại +12 · Ghi chú nâng cao +15.
   Quan hệ với script cài đặt (schema.current.sql): script cài đặt đã nạp 16 dòng khởi tạo tối thiểu (3 hạng khách · 6 đơn vị · 4 nguồn · 3 hình thức thanh toán). Script này CHỈ THÊM, không đụng 16 dòng đó.
   Lệch tài liệu (dev duyệt): R-01-06-11 (Loại khiếu nại) và R-01-05-14 (Ghi chú nâng cao) ghi «KHÔNG có dữ liệu khởi tạo»; script này nạp chúng như BẢN GHI THƯỜNG (sửa, ngừng, xoá được trên giao diện).
   Sổ nạp dbo.SeedLedger (BR-M01-049): ghi cho 4 danh mục được phép (GuestClass · Unit · BookingStatus · Payment) — dòng đã có trong sổ KHÔNG nạp lại (admin xoá thì không bị thêm lại). Hai danh mục còn lại KHÔNG ghi sổ được
   (CK_SeedLedger_CatalogTable chỉ cho bốn bảng) nên chỉ idempotent theo Code / Name (chạy lại sẽ thêm lại dòng đã xoá).

   ⛔ CHỈ CHẠY TRÊN CSDL NGHIỆP VỤ CỦA PHẦN MỀM (HMS.OPER). KHÔNG chạy trên CSDL của máy chủ SSO (tự từ chối nếu thấy adm.IdpSession / adm.App — dừng 52002). @ConfirmDb = đúng tên CSDL, nếu không dừng 52003.
   Nhóm: A (CHỈ THÊM). Chạy lặp an toàn: CÓ — dòng nào đã có theo Code HOẶC Name (không phân biệt hoa thường theo collation) thì bỏ qua. KHÔNG sửa / xoá dòng nào.
   Giao dịch: MỘT giao dịch (XACT_ABORT ON). MẶC ĐỊNH @DryRun = 1: làm hết rồi ROLLBACK, in số dòng sẽ thêm — duyệt xong đặt 0.
   Bốn cột kiểm toán: CreatedDate = giờ Việt Nam, CreatedUser = 0 (Hệ thống — dữ liệu nạp, A-59); không ghi nhật ký adm.Log (dữ liệu nạp bằng script).
   Quy tắc mã (R-01-02-1): chữ không dấu, chữ số, gạch dưới, gạch nối, ≤ 50 ký tự; tên ≤ 200 ký tự.

   MÃ LỖI (THROW): 52001 sai bảng mã · 52002 chạy nhầm CSDL / thiếu bảng · 52003 chưa xác nhận CSDL · 52301 dòng nạp vi phạm quy tắc mã / độ dài · 52302 số dòng thêm khác kỳ vọng sau kiểm lại.

   Chạy:  sqlcmd -S <máy> -d <CSDL nghiệp vụ> -E -b -I -f 65001 -i scripts\sql\2026-11-22_seed-danh-muc-khach-san.sql   (chạy ở thư mục repo hms-pms)
          (trước đó SỬA @ConfirmDb = đúng tên CSDL; kiểm trước bằng @DryRun = 1; duyệt xong đặt @DryRun = 0).
   Rollback (KHÔNG tự chạy): khối cuối tệp.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
IF UNICODE(N'ồ') <> 7891 THROW 52001, N'Sai bang ma: chay lai bang sqlcmd -f 65001 -i <file>', 1;
IF OBJECT_ID(N'dbo.GuestClass', N'U') IS NULL OR OBJECT_ID(N'dbo.Unit', N'U') IS NULL OR OBJECT_ID(N'dbo.BookingStatus', N'U') IS NULL OR OBJECT_ID(N'dbo.Payment', N'U') IS NULL
   OR OBJECT_ID(N'dbo.ComplaintCategory', N'U') IS NULL OR OBJECT_ID(N'dbo.AdvancedNote', N'U') IS NULL OR OBJECT_ID(N'dbo.SeedLedger', N'U') IS NULL
   OR OBJECT_ID(N'adm.IdpSession', N'U') IS NOT NULL OR OBJECT_ID(N'adm.App', N'U') IS NOT NULL
    THROW 52002, N'Chạy nhầm CSDL hoặc thiếu bảng: script chỉ chạy trên CSDL NGHIỆP VỤ của PMS (cần dbo.GuestClass / Unit / BookingStatus / Payment / ComplaintCategory / AdvancedNote / SeedLedger; KHÔNG được có adm.IdpSession / adm.App của máy chủ SSO). Không có gì bị đổi.', 1;

-- ⚠ BẮT BUỘC SỬA: đặt đúng tên CSDL nghiệp vụ. Để trống / sai tên → dừng, không đổi gì.
DECLARE @ConfirmDb              sysname       = N'';
DECLARE @DryRun                 bit           = 1;                  -- MẶC ĐỊNH 1 = chạy thử (làm hết rồi ROLLBACK, in số dòng sẽ thêm) · duyệt xong đặt 0 = chạy thật (COMMIT)
DECLARE @CreatedUser            int           = 0;                  -- 0 = Hệ thống (dữ liệu nạp, A-59)

-- Hết hiệu lực từ A-97: sáu danh mục đã theo khách sạn thì dừng ngay (K2-19)
IF COL_LENGTH(N'dbo.GuestClass', N'HotelId') IS NOT NULL
    THROW 52820, N'SCRIPT ĐÃ HẾT HIỆU LỰC (A-97): danh mục của CSDL này đã theo từng khách sạn; khách sạn mới được phần mềm tự nạp danh mục chuẩn. Không có gì bị đổi.', 1;

IF @ConfirmDb = N'' OR DB_NAME() <> @ConfirmDb
    THROW 52003, N'CHƯA XÁC NHẬN CSDL: sửa dòng khai báo @ConfirmDb = đúng tên CSDL nghiệp vụ (đang kết nối CSDL khác hoặc để trống). Không có gì bị đổi.', 1;

DECLARE @Now datetime2 = DATEADD(HOUR, 7, SYSUTCDATETIME());   -- giờ Việt Nam (cùng quy ước các script khác)

-- Dữ liệu: Cat = danh mục; Flag = IsHighlighted (GuestClass) hoặc Type (AdvancedNote: 0 hiển thị cho khách · 1 chỉ nhân viên); Note = ghi chú (chỉ GuestClass).
DECLARE @Seed TABLE (Cat nvarchar(30) NOT NULL, Code nvarchar(50) NOT NULL, Name nvarchar(200) NOT NULL, Note nvarchar(500) NULL, Flag tinyint NULL);
INSERT @Seed (Cat, Code, Name, Note, Flag) VALUES
 -- Hạng khách (+5)
 (N'GuestClass', N'KHACH_QUEN',   N'Khách quen',        N'Khách đã lưu trú nhiều lần — ưu tiên chăm sóc, nhận phòng nhanh.', 1),
 (N'GuestClass', N'DOANH_NGHIEP', N'Doanh nghiệp',      N'Khách theo hợp đồng / giá công ty; thường xuất hoá đơn công ty.', 0),
 (N'GuestClass', N'DOAN_TOUR',    N'Đoàn / Tour',       N'Khách đi theo đoàn hoặc công ty du lịch; đặt nhiều phòng cùng lúc.', 0),
 (N'GuestClass', N'NOI_BO',       N'Nội bộ',            N'Nhân viên, đối tác, khách mời nội bộ.', 0),
 (N'GuestClass', N'CAN_LUU_Y',    N'Khách cần lưu ý',   N'Lễ tân cần chú ý khi nhận phòng (ví dụ từng phát sinh vấn đề thanh toán / ứng xử).', 1),
 -- Đơn vị tính (+13)
 (N'Unit', N'LY',     N'Ly',     NULL, NULL), (N'Unit', N'HOP',   N'Hộp',   NULL, NULL), (N'Unit', N'GOI',  N'Gói',   NULL, NULL), (N'Unit', N'BO',    N'Bộ',    NULL, NULL),
 (N'Unit', N'KG',     N'Kg',     NULL, NULL), (N'Unit', N'LIT',   N'Lít',   NULL, NULL), (N'Unit', N'TUI',  N'Túi',   NULL, NULL), (N'Unit', N'CHIEC', N'Chiếc', NULL, NULL),
 (N'Unit', N'LUOT',   N'Lượt',   NULL, NULL), (N'Unit', N'LAN',   N'Lần',   NULL, NULL), (N'Unit', N'NGAY', N'Ngày',  NULL, NULL), (N'Unit', N'NGUOI', N'Người', NULL, NULL),
 (N'Unit', N'CHUYEN', N'Chuyến', NULL, NULL),
 -- Nguồn đặt phòng (bảng BookingStatus) (+10)
 (N'BookingStatus', N'EMAIL',        N'Email',                              NULL, NULL), (N'BookingStatus', N'MXH',         N'Mạng xã hội (Zalo / Facebook)', NULL, NULL),
 (N'BookingStatus', N'DOANH_NGHIEP', N'Công ty / doanh nghiệp',             NULL, NULL), (N'BookingStatus', N'DAI_LY',     N'Đại lý du lịch',                NULL, NULL),
 (N'BookingStatus', N'GIOI_THIEU',   N'Khách giới thiệu',                   NULL, NULL), (N'BookingStatus', N'BOOKING_COM', N'Booking.com',                  NULL, NULL),
 (N'BookingStatus', N'AGODA',        N'Agoda',                              NULL, NULL), (N'BookingStatus', N'TRAVELOKA',   N'Traveloka',                    NULL, NULL),
 (N'BookingStatus', N'EXPEDIA',      N'Expedia',                            NULL, NULL), (N'BookingStatus', N'AIRBNB',      N'Airbnb',                       NULL, NULL),
 -- Hình thức thanh toán (bảng Payment) (+5)
 (N'Payment', N'QR',         N'Quét mã QR',               NULL, NULL), (N'Payment', N'VI_DIEN_TU', N'Ví điện tử',  NULL, NULL), (N'Payment', N'CONG_NO',    N'Ghi nợ công ty', NULL, NULL),
 (N'Payment', N'VOUCHER',    N'Voucher / phiếu quà tặng', NULL, NULL), (N'Payment', N'OTA_THU_HO', N'OTA thu hộ',  NULL, NULL),
 -- Loại khiếu nại (+12) — MOD-13 cần ≥ 1 loại đang Sử dụng mới ghi được khiếu nại (R-01-06-11)
 (N'ComplaintCategory', N'PHONG_OC',   N'Phòng ốc / cơ sở vật chất',                    NULL, NULL), (N'ComplaintCategory', N'VE_SINH',   N'Vệ sinh / buồng phòng',          NULL, NULL),
 (N'ComplaintCategory', N'TIENG_ON',   N'Tiếng ồn',                                     NULL, NULL), (N'ComplaintCategory', N'TIEN_NGHI', N'Tiện nghi (điều hoà, wifi, nước nóng)', NULL, NULL),
 (N'ComplaintCategory', N'DICH_VU',    N'Chất lượng dịch vụ',                           NULL, NULL), (N'ComplaintCategory', N'THAI_DO_NV', N'Thái độ nhân viên',              NULL, NULL),
 (N'ComplaintCategory', N'AN_UONG',    N'Ăn uống',                                      NULL, NULL), (N'ComplaintCategory', N'HOA_DON',   N'Hoá đơn / thanh toán',           NULL, NULL),
 (N'ComplaintCategory', N'DAT_PHONG',  N'Đặt phòng / nhận trả phòng',                   NULL, NULL), (N'ComplaintCategory', N'AN_NINH',   N'An ninh / mất đồ',               NULL, NULL),
 (N'ComplaintCategory', N'GIA_CA',     N'Giá cả',                                       NULL, NULL), (N'ComplaintCategory', N'KHAC',      N'Khác',                           NULL, NULL),
 -- Ghi chú nâng cao gắn phòng (+15): Flag 0 = hiển thị cho khách · 1 = chỉ nhân viên
 (N'AdvancedNote', N'VIEW_BIEN',       N'Hướng biển',                        NULL, 0), (N'AdvancedNote', N'VIEW_PHO',        N'Hướng phố',                        NULL, 0),
 (N'AdvancedNote', N'BAN_CONG',        N'Có ban công',                       NULL, 0), (N'AdvancedNote', N'TANG_CAO',        N'Tầng cao',                         NULL, 0),
 (N'AdvancedNote', N'YEN_TINH',        N'Phòng yên tĩnh',                    NULL, 0), (N'AdvancedNote', N'GAN_THANG_MAY',   N'Gần thang máy',                    NULL, 0),
 (N'AdvancedNote', N'KHONG_HUT_THUOC', N'Không hút thuốc',                   NULL, 0), (N'AdvancedNote', N'CUA_THONG',       N'Cửa thông phòng',                  NULL, 0),
 (N'AdvancedNote', N'CAN_DON_KY',      N'Cần dọn kỹ',                        NULL, 1), (N'AdvancedNote', N'UU_TIEN_VIP',     N'Ưu tiên khách VIP',                NULL, 1),
 (N'AdvancedNote', N'KHONG_XEP_DOAN',  N'Không xếp khách đoàn',              NULL, 1), (N'AdvancedNote', N'DIEU_HOA_ON',     N'Điều hoà ồn, chờ sửa',             NULL, 1),
 (N'AdvancedNote', N'NUOC_NONG_YEU',   N'Nước nóng yếu, chờ sửa',            NULL, 1), (N'AdvancedNote', N'MOI_SUA_CHUA',    N'Mới sửa, kiểm tra trước khi giao', NULL, 1),
 (N'AdvancedNote', N'GAN_THI_CONG',    N'Gần khu thi công',                  NULL, 1);

-- Kiểm dữ liệu nạp: mã đúng tập ký tự + độ dài; tên không rỗng
IF EXISTS (SELECT 1 FROM @Seed WHERE Code LIKE N'%[^A-Za-z0-9_-]%' OR LEN(Code) = 0 OR LEN(Code) > 50 OR LEN(Name) = 0 OR LEN(Name) > 200 OR Code <> LTRIM(RTRIM(Code)) OR Name <> LTRIM(RTRIM(Name)))
    THROW 52301, N'Có dòng nạp vi phạm quy tắc mã (chữ không dấu / số / _ / -) hoặc độ dài. Không có gì bị đổi.', 1;
DECLARE @SeedTotal int = (SELECT COUNT(*) FROM @Seed);

PRINT N'CSDL: ' + DB_NAME() + CASE WHEN @DryRun = 1 THEN N'  [CHẠY THỬ — sẽ ROLLBACK]' ELSE N'  [CHẠY THẬT]' END + N' · ' + CAST(@SeedTotal AS nvarchar(10)) + N' dòng đề xuất';

BEGIN TRAN;

DECLARE @nGuest int, @nUnit int, @nSource int, @nPay int, @nComplaint int, @nNote int, @nLedger int = 0, @k int;

-- 1. Hạng khách (có sổ nạp)
INSERT dbo.GuestClass (Code, Name, Note, IsHighlighted, [Status], CreatedDate, CreatedUser)
SELECT s.Code, s.Name, s.Note, ISNULL(s.Flag, 0), 1, @Now, @CreatedUser FROM @Seed s
WHERE s.Cat = N'GuestClass'
  AND NOT EXISTS (SELECT 1 FROM dbo.SeedLedger l WHERE l.CatalogTable = N'GuestClass' AND l.SeedKey = s.Code)
  AND NOT EXISTS (SELECT 1 FROM dbo.GuestClass x WHERE x.Code = s.Code OR x.Name = s.Name);
SET @nGuest = @@ROWCOUNT;
INSERT dbo.SeedLedger (CatalogTable, SeedKey, SeededAt)
SELECT N'GuestClass', x.Code, @Now FROM dbo.GuestClass x JOIN @Seed s ON s.Cat = N'GuestClass' AND s.Code = x.Code
WHERE x.CreatedDate = @Now AND NOT EXISTS (SELECT 1 FROM dbo.SeedLedger l WHERE l.CatalogTable = N'GuestClass' AND l.SeedKey = x.Code);
SET @nLedger += @@ROWCOUNT;

-- 2. Đơn vị tính (có sổ nạp)
INSERT dbo.Unit (Code, Name, [Status], CreatedDate, CreatedUser)
SELECT s.Code, s.Name, 1, @Now, @CreatedUser FROM @Seed s
WHERE s.Cat = N'Unit'
  AND NOT EXISTS (SELECT 1 FROM dbo.SeedLedger l WHERE l.CatalogTable = N'Unit' AND l.SeedKey = s.Code)
  AND NOT EXISTS (SELECT 1 FROM dbo.Unit x WHERE x.Code = s.Code OR x.Name = s.Name);
SET @nUnit = @@ROWCOUNT;
INSERT dbo.SeedLedger (CatalogTable, SeedKey, SeededAt)
SELECT N'Unit', x.Code, @Now FROM dbo.Unit x JOIN @Seed s ON s.Cat = N'Unit' AND s.Code = x.Code
WHERE x.CreatedDate = @Now AND NOT EXISTS (SELECT 1 FROM dbo.SeedLedger l WHERE l.CatalogTable = N'Unit' AND l.SeedKey = x.Code);
SET @nLedger += @@ROWCOUNT;

-- 3. Nguồn đặt phòng — bảng BookingStatus (có sổ nạp)
INSERT dbo.BookingStatus (Code, Name, [Status], CreatedDate, CreatedUser)
SELECT s.Code, s.Name, 1, @Now, @CreatedUser FROM @Seed s
WHERE s.Cat = N'BookingStatus'
  AND NOT EXISTS (SELECT 1 FROM dbo.SeedLedger l WHERE l.CatalogTable = N'BookingStatus' AND l.SeedKey = s.Code)
  AND NOT EXISTS (SELECT 1 FROM dbo.BookingStatus x WHERE x.Code = s.Code OR x.Name = s.Name);
SET @nSource = @@ROWCOUNT;
INSERT dbo.SeedLedger (CatalogTable, SeedKey, SeededAt)
SELECT N'BookingStatus', x.Code, @Now FROM dbo.BookingStatus x JOIN @Seed s ON s.Cat = N'BookingStatus' AND s.Code = x.Code
WHERE x.CreatedDate = @Now AND NOT EXISTS (SELECT 1 FROM dbo.SeedLedger l WHERE l.CatalogTable = N'BookingStatus' AND l.SeedKey = x.Code);
SET @nLedger += @@ROWCOUNT;

-- 4. Hình thức thanh toán — bảng Payment (có sổ nạp)
INSERT dbo.Payment (Code, Name, [Status], CreatedDate, CreatedUser)
SELECT s.Code, s.Name, 1, @Now, @CreatedUser FROM @Seed s
WHERE s.Cat = N'Payment'
  AND NOT EXISTS (SELECT 1 FROM dbo.SeedLedger l WHERE l.CatalogTable = N'Payment' AND l.SeedKey = s.Code)
  AND NOT EXISTS (SELECT 1 FROM dbo.Payment x WHERE x.Code = s.Code OR x.Name = s.Name);
SET @nPay = @@ROWCOUNT;
INSERT dbo.SeedLedger (CatalogTable, SeedKey, SeededAt)
SELECT N'Payment', x.Code, @Now FROM dbo.Payment x JOIN @Seed s ON s.Cat = N'Payment' AND s.Code = x.Code
WHERE x.CreatedDate = @Now AND NOT EXISTS (SELECT 1 FROM dbo.SeedLedger l WHERE l.CatalogTable = N'Payment' AND l.SeedKey = x.Code);
SET @nLedger += @@ROWCOUNT;

-- 5. Loại khiếu nại (KHÔNG ghi sổ được)
INSERT dbo.ComplaintCategory (Code, Name, [Status], CreatedDate, CreatedUser)
SELECT s.Code, s.Name, 1, @Now, @CreatedUser FROM @Seed s
WHERE s.Cat = N'ComplaintCategory' AND NOT EXISTS (SELECT 1 FROM dbo.ComplaintCategory x WHERE x.Code = s.Code OR x.Name = s.Name);
SET @nComplaint = @@ROWCOUNT;

-- 6. Ghi chú nâng cao (KHÔNG ghi sổ được)
INSERT dbo.AdvancedNote (Code, Name, [Type], [Status], CreatedDate, CreatedUser)
SELECT s.Code, s.Name, s.Flag, 1, @Now, @CreatedUser FROM @Seed s
WHERE s.Cat = N'AdvancedNote' AND NOT EXISTS (SELECT 1 FROM dbo.AdvancedNote x WHERE x.Code = s.Code OR x.Name = s.Name);
SET @nNote = @@ROWCOUNT;

DECLARE @tGuest int = (SELECT COUNT(*) FROM @Seed WHERE Cat = N'GuestClass'),  @tUnit int = (SELECT COUNT(*) FROM @Seed WHERE Cat = N'Unit'),
        @tSource int = (SELECT COUNT(*) FROM @Seed WHERE Cat = N'BookingStatus'), @tPay int = (SELECT COUNT(*) FROM @Seed WHERE Cat = N'Payment'),
        @tComplaint int = (SELECT COUNT(*) FROM @Seed WHERE Cat = N'ComplaintCategory'), @tNote int = (SELECT COUNT(*) FROM @Seed WHERE Cat = N'AdvancedNote');
PRINT N'1. GuestClass:        thêm ' + CAST(@nGuest AS nvarchar(10))     + N' / ' + CAST(@tGuest AS nvarchar(10));
PRINT N'2. Unit:              thêm ' + CAST(@nUnit AS nvarchar(10))      + N' / ' + CAST(@tUnit AS nvarchar(10));
PRINT N'3. BookingStatus:     thêm ' + CAST(@nSource AS nvarchar(10))    + N' / ' + CAST(@tSource AS nvarchar(10)) + N'  (nguồn đặt phòng)';
PRINT N'4. Payment:           thêm ' + CAST(@nPay AS nvarchar(10))       + N' / ' + CAST(@tPay AS nvarchar(10));
PRINT N'5. ComplaintCategory: thêm ' + CAST(@nComplaint AS nvarchar(10)) + N' / ' + CAST(@tComplaint AS nvarchar(10));
PRINT N'6. AdvancedNote:      thêm ' + CAST(@nNote AS nvarchar(10))      + N' / ' + CAST(@tNote AS nvarchar(10));
DECLARE @Added int = @nGuest + @nUnit + @nSource + @nPay + @nComplaint + @nNote;
PRINT N'TỔNG: thêm ' + CAST(@Added AS nvarchar(10)) + N' / ' + CAST(@SeedTotal AS nvarchar(10)) + N' dòng · ghi sổ SeedLedger +' + CAST(@nLedger AS nvarchar(10)) + N' (4 danh mục có sổ)';
-- Kiểm lại: mỗi dòng ghi sổ ứng với một dòng nạp của danh mục có sổ
IF @nLedger <> @nGuest + @nUnit + @nSource + @nPay THROW 52302, N'Số dòng ghi sổ SeedLedger khác số dòng nạp của 4 danh mục có sổ. ROLLBACK.', 1;

IF @DryRun = 1
BEGIN
    ROLLBACK TRAN;
    PRINT N'>>> CHẠY THỬ (@DryRun = 1): đã ROLLBACK, CSDL KHÔNG đổi. Duyệt các dòng trên rồi đặt @DryRun = 0 để chạy thật.';
END
ELSE
BEGIN
    COMMIT TRAN;
    PRINT N'>>> ĐÃ CHẠY THẬT (COMMIT). Mở các màn danh mục để xem; sửa / ngừng / xoá được như bản ghi thường.';
END

/* ── Rollback (KHÔNG tự chạy; chỉ khi dev duyệt — gỡ các dòng do script này nạp, CHƯA bị sửa; dòng đã được dùng ở nơi khác thì KHÔNG xoá) ──
   BEGIN TRAN;
     DELETE FROM dbo.AdvancedNote      WHERE CreatedUser = 0 AND UpdatedDate IS NULL AND Code IN (N'VIEW_BIEN', N'VIEW_PHO', N'BAN_CONG', N'TANG_CAO', N'YEN_TINH', N'GAN_THANG_MAY', N'KHONG_HUT_THUOC', N'CUA_THONG', N'CAN_DON_KY', N'UU_TIEN_VIP', N'KHONG_XEP_DOAN', N'DIEU_HOA_ON', N'NUOC_NONG_YEU', N'MOI_SUA_CHUA', N'GAN_THI_CONG');
     DELETE FROM dbo.ComplaintCategory WHERE CreatedUser = 0 AND UpdatedDate IS NULL AND Code IN (N'PHONG_OC', N'VE_SINH', N'TIENG_ON', N'TIEN_NGHI', N'DICH_VU', N'THAI_DO_NV', N'AN_UONG', N'HOA_DON', N'DAT_PHONG', N'AN_NINH', N'GIA_CA', N'KHAC');
     DELETE FROM dbo.Payment           WHERE CreatedUser = 0 AND UpdatedDate IS NULL AND Code IN (N'QR', N'VI_DIEN_TU', N'CONG_NO', N'VOUCHER', N'OTA_THU_HO');
     DELETE FROM dbo.BookingStatus     WHERE CreatedUser = 0 AND UpdatedDate IS NULL AND Code IN (N'EMAIL', N'MXH', N'DOANH_NGHIEP', N'DAI_LY', N'GIOI_THIEU', N'BOOKING_COM', N'AGODA', N'TRAVELOKA', N'EXPEDIA', N'AIRBNB');
     DELETE FROM dbo.Unit              WHERE CreatedUser = 0 AND UpdatedDate IS NULL AND Code IN (N'LY', N'HOP', N'GOI', N'BO', N'KG', N'LIT', N'TUI', N'CHIEC', N'LUOT', N'LAN', N'NGAY', N'NGUOI', N'CHUYEN');
     DELETE FROM dbo.GuestClass        WHERE CreatedUser = 0 AND UpdatedDate IS NULL AND Code IN (N'KHACH_QUEN', N'DOANH_NGHIEP', N'DOAN_TOUR', N'NOI_BO', N'CAN_LUU_Y');
     DELETE FROM dbo.SeedLedger        WHERE (CatalogTable = N'GuestClass' AND SeedKey IN (N'KHACH_QUEN', N'DOANH_NGHIEP', N'DOAN_TOUR', N'NOI_BO', N'CAN_LUU_Y'))
        OR (CatalogTable = N'Unit' AND SeedKey IN (N'LY', N'HOP', N'GOI', N'BO', N'KG', N'LIT', N'TUI', N'CHIEC', N'LUOT', N'LAN', N'NGAY', N'NGUOI', N'CHUYEN'))
        OR (CatalogTable = N'BookingStatus' AND SeedKey IN (N'EMAIL', N'MXH', N'DOANH_NGHIEP', N'DAI_LY', N'GIOI_THIEU', N'BOOKING_COM', N'AGODA', N'TRAVELOKA', N'EXPEDIA', N'AIRBNB'))
        OR (CatalogTable = N'Payment' AND SeedKey IN (N'QR', N'VI_DIEN_TU', N'CONG_NO', N'VOUCHER', N'OTA_THU_HO'));
   COMMIT TRAN; */
