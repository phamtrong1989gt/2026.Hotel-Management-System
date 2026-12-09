/*
   2026-12-03 — hsb-binding-deposit (PMS): NỚI ràng buộc CK_HotelServiceBinding_BindingCode của dbo.HotelServiceBinding — THÊM ở cuối mã DEPOSIT (dev chốt 2026-12-03: đặt cọc lúc tạo đơn —
   dịch vụ gán DEPOSIT được CHỌN SẴN ở ô «Phương thức cọc» của form Tạo đơn; F-02-12 R-02-12-20, F-06-02 R-06-02-37).
   Sáu mã cũ GIỮ NGUYÊN (CR-02: giá trị mới chỉ thêm ở cuối). Mã EF đi kèm: Domain/HotelServiceBindingCodes.cs (Deposit). Chưa chạy script ⇒ chỉ thao tác Gán dịch vụ cho DEPOSIT bị CSDL từ chối;
   form Tạo đơn vẫn chạy (không có dòng DEPOSIT ⇒ không chọn sẵn, người dùng tự chọn phương thức cọc).
   DDL nền: _contracts/_architecture/sql-table/HotelServiceBinding.sql (đã thêm 'DEPOSIT' cùng lượt); enums.md EBindingCode 7 mã.

   CSDL ĐÍCH: OPER (CSDL NGHIỆP VỤ của PMS, vd HMS.OPER). KHÔNG chạy trên CSDL của máy chủ SSO (tự từ chối nếu thấy adm.IdpSession / adm.App — dừng 52002).
   Nhóm: A (chỉ NỚI một CHECK — mọi dòng hợp lệ cũ vẫn hợp lệ; KHÔNG khoá ngoại — A-60). Chạy lặp an toàn: CÓ (ràng buộc đã có DEPOSIT ⇒ không đổi gì).
   MỘT giao dịch (XACT_ABORT ON, chờ khoá tối đa 30 giây). MẶC ĐỊNH @DryRun = 1: làm hết trong giao dịch rồi ROLLBACK.
   Phụ thuộc: bảng dbo.HotelServiceBinding + 2026-11-20_adm-tables-for-app-db.sql (adm.SchemaVersion).

   MÃ LỖI (THROW): 52001 sai bảng mã · 52002 chạy nhầm CSDL / thiếu bảng · 52003 chưa xác nhận CSDL · 52710 ràng buộc sau khi đổi không đúng định nghĩa.

   Chạy:  sqlcmd -S <máy> -d <CSDL nghiệp vụ> -E -b -I -f 65001 -i scripts\sql\2026-12-03_hsb-binding-deposit.sql   (chạy ở thư mục repo hms-pms)
          SAO LƯU CSDL trước khi chạy thật. Trước đó SỬA @ConfirmDb = đúng tên CSDL; kiểm bằng @DryRun = 1; duyệt xong đặt @DryRun = 0.
   Rollback (KHÔNG tự chạy; chỉ khi CHƯA có dòng nào mang mã DEPOSIT): dựng lại CK_HotelServiceBinding_BindingCode với 6 mã cũ
          ('ROOM_DAY', 'ROOM_HOUR', 'EAL_IN', 'EAL_OUT', 'CANCEL_FEE', 'COMPENSATION');
          DELETE FROM adm.SchemaVersion WHERE Script = N'2026-12-03_hsb-binding-deposit.sql';
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET LOCK_TIMEOUT 30000;
IF UNICODE(N'ồ') <> 7891 THROW 52001, N'Sai bang ma: chay lai bang sqlcmd -f 65001 -i <file>', 1;
IF OBJECT_ID(N'dbo.HotelServiceBinding', N'U') IS NULL OR OBJECT_ID(N'adm.SchemaVersion', N'U') IS NULL
   OR OBJECT_ID(N'adm.IdpSession', N'U') IS NOT NULL OR OBJECT_ID(N'adm.App', N'U') IS NOT NULL
    THROW 52002, N'Chạy nhầm CSDL hoặc thiếu bảng: script chỉ chạy trên CSDL NGHIỆP VỤ của PMS (cần dbo.HotelServiceBinding, adm.SchemaVersion; không có adm.App / adm.IdpSession). Không có gì bị đổi.', 1;

-- ⚠ BẮT BUỘC SỬA: đặt đúng tên CSDL nghiệp vụ. Để trống / sai tên → dừng, không đổi gì.
DECLARE @ConfirmDb   sysname       = N'';
DECLARE @DryRun      bit           = 1;                  -- MẶC ĐỊNH 1 = chạy thử (làm hết rồi ROLLBACK) · duyệt xong đặt 0 = chạy thật (COMMIT)
DECLARE @AppVersion  nvarchar(20)  = N'0.1.0';           -- ghi sổ adm.SchemaVersion — sửa theo bản phát hành của phần mềm

IF @ConfirmDb = N'' OR DB_NAME() <> @ConfirmDb
    THROW 52003, N'CHƯA XÁC NHẬN CSDL: sửa dòng khai báo @ConfirmDb = đúng tên CSDL nghiệp vụ (đang kết nối CSDL khác hoặc để trống). Không có gì bị đổi.', 1;

PRINT N'CSDL: ' + DB_NAME() + CASE WHEN @DryRun = 1 THEN N'  [CHẠY THỬ — sẽ ROLLBACK]' ELSE N'  [CHẠY THẬT]' END;

BEGIN TRAN;

DECLARE @Def nvarchar(max) = (SELECT definition FROM sys.check_constraints WHERE name = N'CK_HotelServiceBinding_BindingCode' AND parent_object_id = OBJECT_ID(N'dbo.HotelServiceBinding'));
IF @Def IS NOT NULL AND @Def LIKE N'%''DEPOSIT''%'
    PRINT N'Ràng buộc đã có mã DEPOSIT — không đổi gì.';
ELSE
BEGIN
    IF @Def IS NOT NULL
        ALTER TABLE dbo.HotelServiceBinding DROP CONSTRAINT CK_HotelServiceBinding_BindingCode;
    ALTER TABLE dbo.HotelServiceBinding WITH CHECK ADD CONSTRAINT CK_HotelServiceBinding_BindingCode CHECK (BindingCode IN (
        'ROOM_DAY', 'ROOM_HOUR', 'EAL_IN', 'EAL_OUT', 'CANCEL_FEE', 'COMPENSATION', 'DEPOSIT'));
    PRINT N'Đã nới CK_HotelServiceBinding_BindingCode: 6 → 7 mã.';
END;

SET @Def = (SELECT definition FROM sys.check_constraints WHERE name = N'CK_HotelServiceBinding_BindingCode' AND parent_object_id = OBJECT_ID(N'dbo.HotelServiceBinding') AND is_disabled = 0 AND is_not_trusted = 0);
IF @Def IS NULL OR @Def NOT LIKE N'%''DEPOSIT''%' OR @Def NOT LIKE N'%''COMPENSATION''%' OR @Def NOT LIKE N'%''ROOM_DAY''%'
    THROW 52710, N'Ràng buộc sau khi đổi không đúng định nghĩa. ROLLBACK.', 1;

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
    WHERE Script = N'2026-12-03_hsb-binding-deposit.sql';
    IF @@ROWCOUNT = 0
        INSERT INTO adm.SchemaVersion (Script, AppVersion, AppliedAt, LastAppliedAt)
        VALUES (N'2026-12-03_hsb-binding-deposit.sql', @AppVersion, DATEADD(HOUR, 7, SYSUTCDATETIME()), DATEADD(HOUR, 7, SYSUTCDATETIME()));
END;
