/*
   2026-12-15 — stock-receipt (PMS): PHIẾU NHẬP KHO nhiều dòng (module Kho, MOD-12, F-12-03; quyết định A-197).
     (1) TẠO bảng dbo.StockReceipt (đầu phiếu: kho, ngày, nhà cung cấp gõ tay, ghi chú, trạng thái 1 Đã nhập / 2 Đã huỷ, thông tin huỷ).
     (2) THÊM cột dbo.StockMovement.StockReceiptId int NULL (dòng Import khi lập phiếu và dòng Export đối ứng khi huỷ phiếu mang số phiếu).
     (3) THÊM CHECK CK_StockMovement_Receipt: StockReceiptId chỉ đi với Import / Export, không đi cùng TransferId hay ReferenceTransactionItemId.
     (4) THÊM chỉ mục duy nhất lọc UX_StockMovement_StockReceiptId_ProductId_Type (StockReceiptId, ProductId, Type) WHERE StockReceiptId IS NOT NULL —
         mỗi (phiếu, sản phẩm) có tối đa một dòng Import và một dòng Export: chặn huỷ hai lần và hai dòng trùng sản phẩm ở tầng CSDL.
   Dòng của phiếu = các dòng StockMovement có StockReceiptId; KHÔNG có bảng dòng riêng. Không khoá ngoại (A-60). Dòng cũ có StockReceiptId = NULL: dữ liệu CŨ KHÔNG ĐỔI.
   DDL nền: _contracts/_architecture/sql-table/StockReceipt.sql và StockMovement.sql. Mã EF đi kèm: Domain/StockReceipt.cs, Persistence/Configurations/StockReceiptConfiguration.cs, StockMovementConfiguration.cs.
   THỨ TỰ TRIỂN KHAI: chạy script này TRƯỚC khi chạy bản API mới (bản API mới đọc / ghi cột StockReceiptId và bảng StockReceipt; thiếu thì lỗi). Bản API cũ vẫn chạy được trên CSDL đã đổi (cột mới cho phép trống).

   CSDL ĐÍCH: OPER (CSDL NGHIỆP VỤ của PMS, vd HMS.OPER). KHÔNG chạy trên CSDL của máy chủ SSO (tự từ chối nếu thấy adm.IdpSession / adm.App — dừng 52002).
   Nhóm: A (chỉ THÊM: bảng, cột cho phép trống, CHECK, chỉ mục; KHÔNG khoá ngoại; KHÔNG sửa / xoá dữ liệu). Chạy lặp an toàn: CÓ (mỗi đối tượng kiểm IF NOT EXISTS; đối tượng cùng tên nhưng sai định nghĩa ⇒ dừng, không đổi gì).
   Thêm CHECK dùng WITH CHECK trên cột mới toàn NULL nên thoả ngay; tạo chỉ mục lọc khoá lược đồ bảng StockMovement ngắn — vẫn nên chạy ngoài giờ cao điểm.
   MỘT giao dịch (XACT_ABORT ON, chờ khoá tối đa 30 giây). MẶC ĐỊNH @DryRun = 1: làm hết trong giao dịch rồi ROLLBACK.
   Phụ thuộc: bảng dbo.StockMovement đã có + 2026-11-20_adm-tables-for-app-db.sql (adm.SchemaVersion).

   MÃ LỖI (THROW): 52001 sai bảng mã · 52002 chạy nhầm CSDL / thiếu bảng · 52003 chưa xác nhận CSDL · 52701 bảng / cột / ràng buộc cùng tên đã có nhưng sai định nghĩa ·
         52702 chỉ mục cùng tên đã có nhưng sai định nghĩa · 52710 lược đồ sau khi thêm không đúng định nghĩa.

   Chạy:  sqlcmd -S <máy> -d <CSDL nghiệp vụ> -E -b -I -f 65001 -i scripts\sql\2026-12-15_stock-receipt.sql   (chạy ở thư mục repo hms-pms)
          Sau khi chạy thật, chạy lại NGAY một lần @DryRun = 1: phải ra các dòng «đã có … giữ nguyên», KHÔNG phải lỗi 527xx (kiểm tính idempotent).
          SAO LƯU CSDL trước khi chạy thật. Trước đó SỬA @ConfirmDb = đúng tên CSDL; kiểm bằng @DryRun = 1; duyệt xong đặt @DryRun = 0.
          Sau khi chạy thật: xuất lại baseline / schema.current.sql theo quy trình của dự án (script KHÔNG tự làm).
   Rollback (KHÔNG tự chạy; chỉ khi CHƯA có phiếu nào được lập — nếu đã có dòng StockMovement mang StockReceiptId thì KHÔNG bỏ cột):
          DROP INDEX UX_StockMovement_StockReceiptId_ProductId_Type ON dbo.StockMovement;
          ALTER TABLE dbo.StockMovement DROP CONSTRAINT CK_StockMovement_Receipt;
          ALTER TABLE dbo.StockMovement DROP COLUMN StockReceiptId;
          DROP TABLE dbo.StockReceipt;
          DELETE FROM adm.SchemaVersion WHERE Script = N'2026-12-15_stock-receipt.sql';
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET LOCK_TIMEOUT 30000;
IF UNICODE(N'ồ') <> 7891 THROW 52001, N'Sai bang ma: chay lai bang sqlcmd -f 65001 -i <file>', 1;
IF OBJECT_ID(N'dbo.StockMovement', N'U') IS NULL OR OBJECT_ID(N'adm.SchemaVersion', N'U') IS NULL
   OR OBJECT_ID(N'adm.IdpSession', N'U') IS NOT NULL OR OBJECT_ID(N'adm.App', N'U') IS NOT NULL
    THROW 52002, N'Chạy nhầm CSDL hoặc thiếu bảng: script chỉ chạy trên CSDL NGHIỆP VỤ của PMS (cần dbo.StockMovement, adm.SchemaVersion; KHÔNG được có adm.IdpSession / adm.App của máy chủ SSO). Không có gì bị đổi.', 1;

-- ⚠ BẮT BUỘC SỬA: đặt đúng tên CSDL nghiệp vụ. Để trống / sai tên → dừng, không đổi gì.
DECLARE @ConfirmDb   sysname       = N'';
DECLARE @DryRun      bit           = 1;                  -- MẶC ĐỊNH 1 = chạy thử (làm hết rồi ROLLBACK) · duyệt xong đặt 0 = chạy thật (COMMIT)
DECLARE @AppVersion  nvarchar(20)  = N'0.1.0';           -- ghi sổ adm.SchemaVersion — sửa theo bản phát hành của phần mềm

IF @ConfirmDb = N'' OR DB_NAME() <> @ConfirmDb
    THROW 52003, N'CHƯA XÁC NHẬN CSDL: sửa dòng khai báo @ConfirmDb = đúng tên CSDL nghiệp vụ (đang kết nối CSDL khác hoặc để trống). Không có gì bị đổi.', 1;

BEGIN TRAN;

-- (1) bảng dbo.StockReceipt -------------------------------------------------------------------------------------------------
IF OBJECT_ID(N'dbo.StockReceipt', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.StockReceipt (
        Id             int            IDENTITY(1,1) NOT NULL,
        HotelId        int            NOT NULL,
        WarehouseId    int            NOT NULL,
        Date           datetime2      NOT NULL,
        SupplierName   nvarchar(200)  NULL,
        Note           nvarchar(500)  NULL,
        Status         tinyint        NOT NULL,
        CancelledDate  datetime2      NULL,
        CancelledUser  int            NULL,
        CancelReason   nvarchar(500)  NULL,
        CreatedDate    datetime2      NOT NULL,
        CreatedUser    int            NOT NULL,
        CONSTRAINT PK_StockReceipt PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT CK_StockReceipt_Date CHECK (Date = CAST(CAST(Date AS date) AS datetime2)),
        CONSTRAINT CK_StockReceipt_Status CHECK (Status IN (1, 2)),
        CONSTRAINT CK_StockReceipt_Cancel CHECK (
            (Status = 1 AND CancelledDate IS NULL AND CancelledUser IS NULL AND CancelReason IS NULL)
            OR (Status = 2 AND CancelledDate IS NOT NULL AND CancelledUser IS NOT NULL AND CancelReason IS NOT NULL AND LEN(LTRIM(RTRIM(CancelReason))) > 0))
    );
    CREATE NONCLUSTERED INDEX IX_StockReceipt_HotelId_Date ON dbo.StockReceipt (HotelId, Date);
    CREATE NONCLUSTERED INDEX IX_StockReceipt_WarehouseId ON dbo.StockReceipt (WarehouseId);
    PRINT N'  + tạo bảng dbo.StockReceipt (kèm 3 CHECK và 2 chỉ mục thường)';
END
ELSE IF EXISTS (SELECT 1 FROM (VALUES (N'Id'), (N'HotelId'), (N'WarehouseId'), (N'Date'), (N'SupplierName'), (N'Note'), (N'Status'),
                                       (N'CancelledDate'), (N'CancelledUser'), (N'CancelReason'), (N'CreatedDate'), (N'CreatedUser')) v(n)
                WHERE NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.StockReceipt') AND name = v.n))
    THROW 52701, N'Bảng dbo.StockReceipt đã có nhưng thiếu cột so với định nghĩa (xem _contracts/_architecture/sql-table/StockReceipt.sql). Không có gì bị đổi.', 1;
ELSE
    PRINT N'  = đã có bảng dbo.StockReceipt — giữ nguyên';

-- (2) cột dbo.StockMovement.StockReceiptId ----------------------------------------------------------------------------------
IF COL_LENGTH(N'dbo.StockMovement', N'StockReceiptId') IS NULL
BEGIN
    ALTER TABLE dbo.StockMovement ADD StockReceiptId int NULL;
    PRINT N'  + thêm cột dbo.StockMovement.StockReceiptId int NULL';
END
ELSE IF NOT EXISTS (SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id = c.user_type_id
                    WHERE c.object_id = OBJECT_ID(N'dbo.StockMovement') AND c.name = N'StockReceiptId' AND t.name = N'int' AND c.is_nullable = 1)
    THROW 52701, N'Cột dbo.StockMovement.StockReceiptId đã có nhưng không phải int NULL. Không có gì bị đổi.', 1;
ELSE
    PRINT N'  = đã có cột dbo.StockMovement.StockReceiptId — giữ nguyên';

-- (3) CHECK CK_StockMovement_Receipt (EXEC vì cột mới vừa thêm cùng lô chưa biên dịch được trong câu lệnh tĩnh) ---------------
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE parent_object_id = OBJECT_ID(N'dbo.StockMovement') AND name = N'CK_StockMovement_Receipt')
BEGIN
    EXEC (N'ALTER TABLE dbo.StockMovement WITH CHECK ADD CONSTRAINT CK_StockMovement_Receipt CHECK (StockReceiptId IS NULL OR (Type IN (0, 1) AND TransferId IS NULL AND ReferenceTransactionItemId IS NULL))');
    PRINT N'  + thêm CHECK CK_StockMovement_Receipt';
END
ELSE
    PRINT N'  = đã có CHECK CK_StockMovement_Receipt — giữ nguyên';

-- (4) chỉ mục duy nhất lọc ---------------------------------------------------------------------------------------------------
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.StockMovement') AND name = N'UX_StockMovement_StockReceiptId_ProductId_Type')
BEGIN
    EXEC (N'CREATE UNIQUE NONCLUSTERED INDEX UX_StockMovement_StockReceiptId_ProductId_Type ON dbo.StockMovement (StockReceiptId, ProductId, Type) WHERE StockReceiptId IS NOT NULL');
    PRINT N'  + thêm chỉ mục duy nhất lọc UX_StockMovement_StockReceiptId_ProductId_Type';
END
ELSE IF NOT EXISTS (SELECT 1 FROM sys.indexes i
                    WHERE i.object_id = OBJECT_ID(N'dbo.StockMovement') AND i.name = N'UX_StockMovement_StockReceiptId_ProductId_Type'
                      AND i.type = 2 AND i.is_unique = 1 AND i.has_filter = 1
                      AND (SELECT COUNT(*) FROM sys.index_columns k WHERE k.object_id = i.object_id AND k.index_id = i.index_id AND k.is_included_column = 0) = 3)
    THROW 52702, N'Chỉ mục UX_StockMovement_StockReceiptId_ProductId_Type đã có nhưng không đúng định nghĩa (không cụm, duy nhất, có lọc, BA cột khoá). Không có gì bị đổi.', 1;
ELSE
    PRINT N'  = đã có chỉ mục UX_StockMovement_StockReceiptId_ProductId_Type — giữ nguyên';

-- kiểm cuối -----------------------------------------------------------------------------------------------------------------
IF OBJECT_ID(N'dbo.StockReceipt', N'U') IS NULL
   OR COL_LENGTH(N'dbo.StockMovement', N'StockReceiptId') IS NULL
   OR NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE parent_object_id = OBJECT_ID(N'dbo.StockMovement') AND name = N'CK_StockMovement_Receipt')
   OR NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.StockMovement') AND name = N'UX_StockMovement_StockReceiptId_ProductId_Type' AND is_unique = 1 AND has_filter = 1)
    THROW 52710, N'Lược đồ sau khi thêm không đúng định nghĩa. ROLLBACK.', 1;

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

IF @DryRun = 0
BEGIN
    UPDATE adm.SchemaVersion SET LastAppliedAt = DATEADD(HOUR, 7, SYSUTCDATETIME()), RunCount = RunCount + 1, AppliedBy = SUSER_SNAME(), HostName = HOST_NAME()
    WHERE Script = N'2026-12-15_stock-receipt.sql';
    IF @@ROWCOUNT = 0
        INSERT INTO adm.SchemaVersion (Script, AppVersion, AppliedAt, LastAppliedAt)
        VALUES (N'2026-12-15_stock-receipt.sql', @AppVersion, DATEADD(HOUR, 7, SYSUTCDATETIME()), DATEADD(HOUR, 7, SYSUTCDATETIME()));
END;
