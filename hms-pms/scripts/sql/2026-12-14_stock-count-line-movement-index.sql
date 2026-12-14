/*
   2026-12-14 — stock-count-line-movement-index (PMS): THÊM chỉ mục thường IX_StockCountLine_StockMovementId ON dbo.StockCountLine (StockMovementId) —
   phục vụ SỔ BIẾN ĐỘNG KHO (module Kho, MOD-12): màn sổ biến động lọc / tra dòng phiếu kiểm kê theo StockMovementId để hiện chứng từ của dòng điều chỉnh.
   Bảng chỉ có chỉ mục (StockCountId, ProductId) và (ProductId) ⇒ lọc theo StockMovementId phải quét cả bảng.

   VÌ SAO KHÔNG LỌC (WHERE StockMovementId IS NOT NULL) / KHÔNG INCLUDE: theo đúng một định nghĩa với DDL nền và cấu hình EF — chỉ mục thường một cột khoá.
   Mã EF đi kèm: Persistence/Configurations/StockCountLineConfiguration.cs (HasIndex(StockMovementId) tên IX_StockCountLine_StockMovementId). DDL nền: _contracts/_architecture/sql-table/StockCountLine.sql (đã thêm dòng chỉ mục).
   Dữ liệu KHÔNG đổi, không cột mới, không khoá ngoại (A-60).
   THỨ TỰ TRIỂN KHAI: chạy trước hay sau bản API đều được — thiếu chỉ mục thì kết quả vẫn đúng, chỉ chậm hơn.

   CSDL ĐÍCH: OPER (CSDL NGHIỆP VỤ của PMS, vd HMS.OPER). KHÔNG chạy trên CSDL của máy chủ SSO (tự từ chối nếu thấy adm.IdpSession / adm.App — dừng 52002).
   Nhóm: A (chỉ THÊM chỉ mục thường; KHÔNG khoá ngoại). Chạy lặp an toàn: CÓ (IF NOT EXISTS sys.indexes; chỉ mục cùng tên nhưng sai cột ⇒ dừng 52702, không đổi gì).
   Tạo chỉ mục khoá lược đồ bảng trong lúc xây — bảng nhỏ (một dòng cho mỗi sản phẩm của mỗi phiếu kiểm kê); vẫn nên chạy ngoài giờ cao điểm.
   MỘT giao dịch (XACT_ABORT ON, chờ khoá tối đa 30 giây). MẶC ĐỊNH @DryRun = 1: làm hết trong giao dịch rồi ROLLBACK.
   Phụ thuộc: bảng dbo.StockCountLine đã có (module Kiểm kê kho) + 2026-11-20_adm-tables-for-app-db.sql (adm.SchemaVersion).

   MÃ LỖI (THROW): 52001 sai bảng mã · 52002 chạy nhầm CSDL / thiếu bảng · 52003 chưa xác nhận CSDL · 52702 chỉ mục cùng tên đã có nhưng sai cột / không phải chỉ mục không cụm ·
         52710 lược đồ sau khi thêm không đúng định nghĩa.

   Chạy:  sqlcmd -S <máy> -d <CSDL nghiệp vụ> -E -b -I -f 65001 -i scripts\sql\2026-12-14_stock-count-line-movement-index.sql   (chạy ở thư mục repo hms-pms)
          Sau khi chạy thật, chạy lại NGAY một lần @DryRun = 1: phải ra dòng «đã có chỉ mục … giữ nguyên», KHÔNG phải lỗi 52702 (kiểm tính idempotent — chưa kiểm được trên SQL Server thật khi viết script).
          SAO LƯU CSDL trước khi chạy thật. Trước đó SỬA @ConfirmDb = đúng tên CSDL; kiểm bằng @DryRun = 1; duyệt xong đặt @DryRun = 0.
          Sau khi chạy thật: xuất lại baseline / schema.current.sql theo quy trình của dự án (script KHÔNG tự làm).
   Rollback (KHÔNG tự chạy; chỉ mục thêm vào nên bỏ đi không mất dữ liệu): DROP INDEX IX_StockCountLine_StockMovementId ON dbo.StockCountLine;
          DELETE FROM adm.SchemaVersion WHERE Script = N'2026-12-14_stock-count-line-movement-index.sql';
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET LOCK_TIMEOUT 30000;
IF UNICODE(N'ồ') <> 7891 THROW 52001, N'Sai bang ma: chay lai bang sqlcmd -f 65001 -i <file>', 1;
IF OBJECT_ID(N'dbo.StockCountLine', N'U') IS NULL OR OBJECT_ID(N'adm.SchemaVersion', N'U') IS NULL
   OR OBJECT_ID(N'adm.IdpSession', N'U') IS NOT NULL OR OBJECT_ID(N'adm.App', N'U') IS NOT NULL
    THROW 52002, N'Chạy nhầm CSDL hoặc thiếu bảng: script chỉ chạy trên CSDL NGHIỆP VỤ của PMS (cần dbo.StockCountLine, adm.SchemaVersion; KHÔNG được có adm.IdpSession / adm.App của máy chủ SSO). Không có gì bị đổi.', 1;

-- ⚠ BẮT BUỘC SỬA: đặt đúng tên CSDL nghiệp vụ. Để trống / sai tên → dừng, không đổi gì.
DECLARE @ConfirmDb   sysname       = N'';
DECLARE @DryRun      bit           = 1;                  -- MẶC ĐỊNH 1 = chạy thử (làm hết rồi ROLLBACK) · duyệt xong đặt 0 = chạy thật (COMMIT)
DECLARE @AppVersion  nvarchar(20)  = N'0.1.0';           -- ghi sổ adm.SchemaVersion — sửa theo bản phát hành của phần mềm

IF @ConfirmDb = N'' OR DB_NAME() <> @ConfirmDb
    THROW 52003, N'CHƯA XÁC NHẬN CSDL: sửa dòng khai báo @ConfirmDb = đúng tên CSDL nghiệp vụ (đang kết nối CSDL khác hoặc để trống). Không có gì bị đổi.', 1;

BEGIN TRAN;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.StockCountLine') AND name = N'IX_StockCountLine_StockMovementId')
BEGIN
    CREATE NONCLUSTERED INDEX IX_StockCountLine_StockMovementId ON dbo.StockCountLine (StockMovementId);   -- sổ biến động lọc theo dòng kho (MOD-12)
    PRINT N'  + thêm chỉ mục IX_StockCountLine_StockMovementId (StockMovementId)';
END
ELSE IF NOT EXISTS (SELECT 1 FROM sys.indexes i
                    JOIN sys.index_columns ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id AND ic.is_included_column = 0
                    JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
                    WHERE i.object_id = OBJECT_ID(N'dbo.StockCountLine') AND i.name = N'IX_StockCountLine_StockMovementId'
                      AND i.type = 2 AND i.is_unique = 0 AND i.has_filter = 0
                      AND ic.key_ordinal = 1 AND c.name = N'StockMovementId'
                      AND (SELECT COUNT(*) FROM sys.index_columns k WHERE k.object_id = i.object_id AND k.index_id = i.index_id AND k.is_included_column = 0) = 1)
    THROW 52702, N'Chỉ mục IX_StockCountLine_StockMovementId đã có nhưng không đúng định nghĩa (không cụm, không duy nhất, không lọc, MỘT cột khoá StockMovementId). Không có gì bị đổi.', 1;
ELSE
    PRINT N'  = đã có chỉ mục IX_StockCountLine_StockMovementId — giữ nguyên';

-- kiểm cuối
IF NOT EXISTS (SELECT 1 FROM sys.indexes i
               JOIN sys.index_columns ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id AND ic.is_included_column = 0 AND ic.key_ordinal = 1
               JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
               WHERE i.object_id = OBJECT_ID(N'dbo.StockCountLine') AND i.name = N'IX_StockCountLine_StockMovementId' AND i.type = 2 AND c.name = N'StockMovementId')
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
    WHERE Script = N'2026-12-14_stock-count-line-movement-index.sql';
    IF @@ROWCOUNT = 0
        INSERT INTO adm.SchemaVersion (Script, AppVersion, AppliedAt, LastAppliedAt)
        VALUES (N'2026-12-14_stock-count-line-movement-index.sql', @AppVersion, DATEADD(HOUR, 7, SYSUTCDATETIME()), DATEADD(HOUR, 7, SYSUTCDATETIME()));
END;
