/*
   kiem-thieu-script (PMS): CSDL nghiệp vụ này còn THIẾU script nào của bản phần mềm đang có trong kho? So danh sách dưới đây (loại «install» và «schema» của install-order.json) với sổ adm.SchemaVersion.
   Mặc định CHỈ ĐỌC. Chạy trước khi đưa bản API mới lên: có dòng «THIẾU» thì chạy script đó trước.

   CSDL CÀI MỚI từ schema.current.sql: các script loại «schema» đã gộp sẵn nhưng sổ còn trống. Đặt @GhiSoCaiMoi = 1 MỘT lần để ghi chúng vào sổ;
   chỉ nhận khi CSDL chưa có khách sạn nào, để không ghi khống cho CSDL đang dùng.

   Chạy:  sqlcmd -S <máy> -d <CSDL nghiệp vụ> -E -b -I -f 65001 -i scripts\sql\kiem-thieu-script.sql
   MÃ LỖI: 52001 sai bảng mã · 52002 chạy nhầm CSDL · 52830 xin ghi sổ ở CSDL đã có khách sạn · 52831 xin ghi sổ ở CSDL dựng từ bản cũ.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
IF UNICODE(N'ồ') <> 7891 THROW 52001, N'Sai bang ma: chay lai bang sqlcmd -f 65001 -i <file>', 1;
IF OBJECT_ID(N'dbo.Hotel', N'U') IS NULL OR OBJECT_ID(N'adm.SchemaVersion', N'U') IS NULL OR OBJECT_ID(N'adm.IdpSession', N'U') IS NOT NULL OR OBJECT_ID(N'adm.App', N'U') IS NOT NULL
    THROW 52002, N'Chạy nhầm CSDL: cần CSDL NGHIỆP VỤ của PMS (dbo.Hotel, adm.SchemaVersion).', 1;

DECLARE @GhiSoCaiMoi bit = 0;                             -- 1 = ghi sổ các script đã gộp trong schema.current.sql (chỉ CSDL vừa cài mới)
DECLARE @AppVersion  nvarchar(20) = N'0.1.0';

DECLARE @Can TABLE (Script nvarchar(200) NOT NULL PRIMARY KEY, Loai varchar(10) NOT NULL);
INSERT INTO @Can (Script, Loai) VALUES
    (N'2026-11-20_adm-tables-for-app-db.sql', 'install'),
    (N'2026-11-27_mod01-danh-muc-theo-khach-san.sql', 'schema'),
    (N'2026-11-28_einvoice-ma-hoa-khoa-nha-cung-cap.sql', 'schema'),
    (N'2026-11-29_thong-bao-mau-quy-tac-theo-khach-san.sql', 'schema'),
    (N'2026-12-01_lo-dat-phong-them-cot-batch-operation.sql', 'schema'),
    (N'2026-12-03_hsb-binding-deposit.sql', 'schema'),
    (N'2026-12-03_notification-log-reason-codes.sql', 'schema'),
    (N'2026-12-03_reservation-room-price-is-manual.sql', 'schema'),
    (N'2026-12-09_batch-operation-item-chi-muc-target-id.sql', 'schema'),
    (N'2026-12-10_reservation-room-chi-muc-sap-ngay-den.sql', 'schema'),
    (N'2026-12-11_chia-thanh-toan-no-rang-buoc.sql', 'schema'),
    (N'2026-12-12_ca-ngay-he-thong-dot-2.sql', 'schema'),
    (N'2026-12-12_ca-ngay-he-thong.sql', 'schema'),
    (N'2026-12-14_room-type-khong-luu-tru.sql', 'schema'),
    (N'2026-12-14_stock-count-line-movement-index.sql', 'schema'),
    (N'2026-12-15_einvoice-nguoi-mua-gom-phong-tra-cuu-mst.sql', 'schema'),
    (N'2026-12-15_stock-receipt.sql', 'schema'),
    (N'2026-12-17_channel-change.sql', 'schema'),
    (N'2026-12-20_report-center-seed.sql', 'install'),
    (N'2026-12-21_hotel-logo-image.sql', 'schema'),
    (N'2026-12-21_report-reader.sql', 'install'),
    (N'2026-12-21_report-views.sql', 'install'),
    (N'2026-12-22_report-parameter-library-pms.sql', 'install'),
    (N'2026-12-27_goi-gia-cot-cho.sql', 'schema'),
    (N'2026-12-27_reservation-room-chi-muc-kiem-ton.sql', 'schema'),
    (N'2026-12-27_service-thue-suat-0-100.sql', 'schema'),
    (N'2026-12-28_report-center-seed-bo-sung.sql', 'install'),
    (N'2026-12-28_transaction-chi-muc-so-du-bill.sql', 'schema'),
    (N'2026-12-30_channel-tables.sql', 'schema');

IF @GhiSoCaiMoi = 1
BEGIN
    IF EXISTS (SELECT 1 FROM dbo.Hotel) THROW 52830, N'CSDL đã có khách sạn: không ghi sổ khống. Chạy từng script còn thiếu.', 1;
    -- CSDL dựng từ bản cũ mà chưa có khách sạn: thiếu bảng, cột hoặc ràng buộc của các script gần đây
    IF COL_LENGTH(N'dbo.BatchOperation', N'ParamsJson') IS NULL OR COL_LENGTH(N'dbo.ShiftCashMovement', N'DecidedBusinessDate') IS NULL
       OR OBJECT_ID(N'dbo.StockReceipt', N'U') IS NULL OR OBJECT_ID(N'dbo.ChannelChange', N'U') IS NULL OR OBJECT_ID(N'dbo.ChannelOrderEvent', N'U') IS NULL
       OR COL_LENGTH(N'dbo.ReservationRoom', N'RatePlanId') IS NULL
       OR NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.ReservationRoom') AND name = N'IX_ReservationRoom_HotelId_Status_CheckOutTime')
       OR NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Service_TaxRate' AND definition LIKE N'%100%')
        THROW 52831, N'CSDL không dựng từ schema.current.sql của bản này: không ghi sổ khống. Chạy từng script còn thiếu.', 1;
    INSERT INTO adm.SchemaVersion (Script, AppVersion, AppliedAt, LastAppliedAt)
    SELECT c.Script, @AppVersion, DATEADD(HOUR, 7, SYSUTCDATETIME()), DATEADD(HOUR, 7, SYSUTCDATETIME())
    FROM @Can c WHERE c.Loai = 'schema' AND NOT EXISTS (SELECT 1 FROM adm.SchemaVersion v WHERE v.Script = c.Script);
    PRINT N'Đã ghi sổ ' + CAST(@@ROWCOUNT AS nvarchar(10)) + N' script đã gộp trong bản cài mới.';
END;

SELECT N'THIẾU: ' + c.Script AS [Script còn thiếu] FROM @Can c
WHERE NOT EXISTS (SELECT 1 FROM adm.SchemaVersion v WHERE v.Script = c.Script) ORDER BY c.Script;
IF @@ROWCOUNT = 0 PRINT N'ĐỦ: mọi script cần có đã được ghi sổ.';
