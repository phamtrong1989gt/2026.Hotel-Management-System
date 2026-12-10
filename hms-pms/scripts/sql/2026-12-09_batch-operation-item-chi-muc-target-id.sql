/*
   2026-12-09 — batch-operation-item-chi-muc-target-id (PMS): THÊM chỉ mục thường IX_BatchOperationItem_TargetId ON dbo.BatchOperationItem (TargetId) —
   phục vụ ĐẾM THAM CHIẾU PHÒNG của module Phòng (MOD-02 F-02-05, DC-12, R-02-05-14, dev chốt 2026-12-09 «Cả hai» ở phiếu «RoomReferenceCounter thiếu BatchOperationItem»):
   bộ đếm đếm thêm bảng thứ tám = dòng của lô Buồng phòng (BatchOperation.OperationType bắt đầu «HousekeepingStatus.», TargetId = Id phòng) bằng MỘT câu
       SELECT TargetId, COUNT(*) FROM dbo.BatchOperationItem x
       WHERE x.TargetId IN (<Id phòng>) AND EXISTS (SELECT 1 FROM dbo.BatchOperation b WHERE b.BatchId = x.BatchId AND b.OperationType LIKE 'HousekeepingStatus.%')
       GROUP BY x.TargetId;
   (câu trên chỉ MINH HOẠ — câu EF thật dùng tham số varchar cho tiền tố + điều kiện b.HotelId = <khách sạn của yêu cầu> do bộ lọc khách sạn của DbContext thêm vào.)
   Khoá chính (BatchId, ItemNo) KHÔNG có chỉ mục theo TargetId ⇒ câu trên quét cả bảng mỗi lần bấm Xoá / xem số tham chiếu phòng. Chỉ mục này giúp SEEK theo TargetId (cùng mục đích và cùng cách đặt tên với
   IX_ReservationRoom_RoomId · IX_ReservationRoomPrice_RoomId · IX_StayDeclaration_RoomId · IX_RoomBlock_RoomId · IX_Complaint_RoomId — «đếm tham chiếu phòng (DC-12)»; RoomMoveHistory đếm theo From / To).

   VÌ SAO KHÔNG INCLUDE (BatchId): khoá chính CLUSTERED (BatchId, ItemNo) được SQL Server TỰ gắn vào mọi chỉ mục không cụm làm con trỏ dòng ⇒ chỉ mục (TargetId) ĐÃ chứa BatchId (và ItemNo):
   phần lọc TargetId IN (…), điều kiện nối b.BatchId = x.BatchId và GROUP BY TargetId đều chỉ đọc chỉ mục (CHỈ phần tra BatchOperation.OperationType theo khoá chính BatchId còn đọc bảng lô). Thêm INCLUDE (BatchId) là thừa.
   TargetId là bigint (khớp cột; Id phòng int so sánh với danh sách bigint nên SEEK được, không ép kiểu cột).
   TargetId ĐA NGHĨA (phòng-đơn / phòng / khách tuỳ loại lô — Folio, Xoá khách, Nhập đặt phòng cũng ghi dòng) nên chỉ mục KHÔNG lọc theo loại lô: loại lô lọc ở câu truy vấn qua BatchOperation, không phải ở chỉ mục.

   Mã EF đi kèm: Persistence/Configurations/BatchOperationItemConfiguration.cs (HasIndex(TargetId) tên IX_BatchOperationItem_TargetId). DDL nền: _contracts/_architecture/sql-table/BatchOperationItem.sql (đã thêm dòng chỉ mục).
   Dữ liệu KHÔNG đổi, không cột mới, không khoá ngoại (A-60, R55).
   THỨ TỰ TRIỂN KHAI — CHẠY SCRIPT NÀY TRƯỚC khi triển khai bản API mới (đếm tham chiếu Buồng phòng ở Xoá phòng): KẾT QUẢ đếm vẫn ĐÚNG khi chưa có chỉ mục, nhưng Xoá phòng chạy SERIALIZABLE nên phép đếm thứ tám
   QUÉT cả bảng và giữ khoá khoảng trên cả bảng ⇒ chặn mọi ghi vào dbo.BatchOperationItem (MỌI loại lô: buồng phòng, Folio, Xoá khách, Nhập đặt phòng) trong lúc Xoá phòng; khoá khoảng HẸP (chỉ các giá trị TargetId được hỏi)
   chỉ có khi ĐÃ có chỉ mục này.

   CSDL ĐÍCH: OPER (CSDL NGHIỆP VỤ của PMS, vd HMS.OPER). KHÔNG chạy trên CSDL của máy chủ SSO (tự từ chối nếu thấy adm.IdpSession / adm.App — dừng 52002).
   Nhóm: A (chỉ THÊM chỉ mục thường; KHÔNG khoá ngoại). Chạy lặp an toàn: CÓ (IF NOT EXISTS sys.indexes; chỉ mục cùng tên nhưng sai cột ⇒ dừng 52702, không đổi gì).
   BẢNG LỚN: lô buồng phòng ghi MỘT dòng cho mỗi phòng mỗi lần cập nhật ⇒ bảng có thể lớn — tạo chỉ mục khoá lược đồ bảng trong lúc xây: CHẠY NGOÀI GIỜ CAO ĐIỂM (không dùng ONLINE = ON vì chỉ có ở bản Enterprise).
   MỘT giao dịch (XACT_ABORT ON, chờ khoá tối đa 30 giây). MẶC ĐỊNH @DryRun = 1: làm hết trong giao dịch rồi ROLLBACK.
   Phụ thuộc: bảng BatchOperationItem đã có (module #30 Housekeeping) + 2026-11-20_adm-tables-for-app-db.sql (adm.SchemaVersion).

   MÃ LỖI (THROW): 52001 sai bảng mã · 52002 chạy nhầm CSDL / thiếu bảng · 52003 chưa xác nhận CSDL · 52702 chỉ mục cùng tên đã có nhưng sai cột / không phải chỉ mục không cụm ·
         52710 lược đồ sau khi thêm không đúng định nghĩa.

   Chạy:  sqlcmd -S <máy> -d <CSDL nghiệp vụ> -E -b -I -f 65001 -i scripts\sql\2026-12-09_batch-operation-item-chi-muc-target-id.sql   (chạy ở thư mục repo hms-pms)
          Sau khi chạy thật, chạy lại NGAY một lần @DryRun = 1: phải ra dòng «đã có chỉ mục … giữ nguyên», KHÔNG phải lỗi 52702 (kiểm tính idempotent — chưa kiểm được trên SQL Server thật khi viết script).
          SAO LƯU CSDL trước khi chạy thật. Trước đó SỬA @ConfirmDb = đúng tên CSDL; kiểm bằng @DryRun = 1; duyệt xong đặt @DryRun = 0.
          Sau khi chạy thật: xuất lại baseline / schema.current.sql theo quy trình của dự án (script KHÔNG tự làm).
   Rollback (KHÔNG tự chạy; chỉ mục thêm vào nên bỏ đi không mất dữ liệu): DROP INDEX IX_BatchOperationItem_TargetId ON dbo.BatchOperationItem;
          DELETE FROM adm.SchemaVersion WHERE Script = N'2026-12-09_batch-operation-item-chi-muc-target-id.sql';
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET LOCK_TIMEOUT 30000;
IF UNICODE(N'ồ') <> 7891 THROW 52001, N'Sai bang ma: chay lai bang sqlcmd -f 65001 -i <file>', 1;
IF OBJECT_ID(N'dbo.BatchOperationItem', N'U') IS NULL OR OBJECT_ID(N'adm.SchemaVersion', N'U') IS NULL
   OR OBJECT_ID(N'adm.IdpSession', N'U') IS NOT NULL OR OBJECT_ID(N'adm.App', N'U') IS NOT NULL
    THROW 52002, N'Chạy nhầm CSDL hoặc thiếu bảng: script chỉ chạy trên CSDL NGHIỆP VỤ của PMS (cần dbo.BatchOperationItem, adm.SchemaVersion; KHÔNG được có adm.IdpSession / adm.App của máy chủ SSO). Không có gì bị đổi.', 1;

-- ⚠ BẮT BUỘC SỬA: đặt đúng tên CSDL nghiệp vụ. Để trống / sai tên → dừng, không đổi gì.
DECLARE @ConfirmDb   sysname       = N'';
DECLARE @DryRun      bit           = 1;                  -- MẶC ĐỊNH 1 = chạy thử (làm hết rồi ROLLBACK) · duyệt xong đặt 0 = chạy thật (COMMIT)
DECLARE @AppVersion  nvarchar(20)  = N'0.1.0';           -- ghi sổ adm.SchemaVersion — sửa theo bản phát hành của phần mềm

IF @ConfirmDb = N'' OR DB_NAME() <> @ConfirmDb
    THROW 52003, N'CHƯA XÁC NHẬN CSDL: sửa dòng khai báo @ConfirmDb = đúng tên CSDL nghiệp vụ (đang kết nối CSDL khác hoặc để trống). Không có gì bị đổi.', 1;

BEGIN TRAN;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.BatchOperationItem') AND name = N'IX_BatchOperationItem_TargetId')
BEGIN
    CREATE NONCLUSTERED INDEX IX_BatchOperationItem_TargetId ON dbo.BatchOperationItem (TargetId);   -- đếm tham chiếu phòng (MOD-02, DC-12)
    PRINT N'  + thêm chỉ mục IX_BatchOperationItem_TargetId (TargetId)';
END
ELSE IF NOT EXISTS (SELECT 1 FROM sys.indexes i
                    JOIN sys.index_columns ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id AND ic.is_included_column = 0
                    JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
                    WHERE i.object_id = OBJECT_ID(N'dbo.BatchOperationItem') AND i.name = N'IX_BatchOperationItem_TargetId'
                      AND i.type = 2 AND i.is_unique = 0 AND i.has_filter = 0
                      AND ic.key_ordinal = 1 AND c.name = N'TargetId'
                      AND (SELECT COUNT(*) FROM sys.index_columns k WHERE k.object_id = i.object_id AND k.index_id = i.index_id AND k.is_included_column = 0) = 1)
    THROW 52702, N'Chỉ mục IX_BatchOperationItem_TargetId đã có nhưng không đúng định nghĩa (không cụm, không duy nhất, không lọc, MỘT cột khoá TargetId). Không có gì bị đổi.', 1;
ELSE
    PRINT N'  = đã có chỉ mục IX_BatchOperationItem_TargetId — giữ nguyên';

-- kiểm cuối
IF NOT EXISTS (SELECT 1 FROM sys.indexes i
               JOIN sys.index_columns ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id AND ic.is_included_column = 0 AND ic.key_ordinal = 1
               JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
               WHERE i.object_id = OBJECT_ID(N'dbo.BatchOperationItem') AND i.name = N'IX_BatchOperationItem_TargetId' AND i.type = 2 AND c.name = N'TargetId')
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
    WHERE Script = N'2026-12-09_batch-operation-item-chi-muc-target-id.sql';
    IF @@ROWCOUNT = 0
        INSERT INTO adm.SchemaVersion (Script, AppVersion, AppliedAt, LastAppliedAt)
        VALUES (N'2026-12-09_batch-operation-item-chi-muc-target-id.sql', @AppVersion, DATEADD(HOUR, 7, SYSUTCDATETIME()), DATEADD(HOUR, 7, SYSUTCDATETIME()));
END;
