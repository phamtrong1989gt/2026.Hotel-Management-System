/*
   2026-12-11 — sap-lai-loai-dich-vu (PMS): sắp lại loại dịch vụ DOANH THU của khách sạn đang có cho khớp bộ chuẩn mới (dev chốt 2026-12-11).
     Đổi TÊN loại (mã giữ nguyên): PHU_PHI «Phụ phí và đền bù» → «Phí huỷ và đền bù» · MINIBAR «Minibar và đồ uống» → «Minibar» · TIEN_ICH «Tiện ích và vận chuyển» → «Dịch vụ khác».
     Chuyển loại PHU_PHI → TIEN_PHONG: ba dịch vụ PHU_PHI_DEN_SOM · PHU_PHI_VE_MUON · PHU_THU_THEM_NGUOI (phụ thu phòng là doanh thu phòng).

   GIỮ SỐ BÁO CÁO: báo cáo doanh thu gom theo loại HIỆN TẠI của dịch vụ ⇒ dịch vụ ĐÃ CÓ giao dịch thì KHÔNG chuyển (in ra để xem). Tên loại khách sạn đã tự đặt khác thì KHÔNG đè.

   CSDL ĐÍCH: OPER (CSDL nghiệp vụ). Nhóm: B (sửa dữ liệu — ngoại lệ của «chỉ THÊM»: UPDATE Name, ServiceTypeId). Chạy lặp an toàn: CÓ. MỘT giao dịch. MẶC ĐỊNH @DryRun = 1: làm rồi ROLLBACK.
   MÃ LỖI: 52001 sai bảng mã · 52002 chạy nhầm CSDL · 52003 chưa xác nhận CSDL.
   Chạy:  sqlcmd -S <máy> -d <CSDL nghiệp vụ> -E -b -I -f 65001 -i scripts/sql/2026-12-11_sap-lai-loai-dich-vu.sql   (SAO LƯU trước khi chạy thật; sửa @ConfirmDb, @DryRun)
   Hoàn tác (KHÔNG tự chạy): khôi phục từ bản sao lưu.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET LOCK_TIMEOUT 30000;
IF UNICODE(N'ồ') <> 7891 THROW 52001, N'Sai bang ma: chay lai bang sqlcmd -f 65001 -i <file>', 1;
IF OBJECT_ID(N'dbo.ServiceType', N'U') IS NULL OR OBJECT_ID(N'dbo.Service', N'U') IS NULL OR OBJECT_ID(N'dbo.[Transaction]', N'U') IS NULL OR OBJECT_ID(N'adm.SchemaVersion', N'U') IS NULL
   OR OBJECT_ID(N'adm.App', N'U') IS NOT NULL
    THROW 52002, N'Chạy nhầm CSDL: script chỉ chạy trên CSDL NGHIỆP VỤ của PMS. Không có gì bị đổi.', 1;

DECLARE @ConfirmDb  sysname      = N'';   -- ⚠ BẮT BUỘC SỬA: đúng tên CSDL nghiệp vụ
DECLARE @DryRun     bit          = 1;     -- 1 = chạy thử (ROLLBACK) · 0 = chạy thật
DECLARE @AppVersion nvarchar(20) = N'0.1.0';
IF @ConfirmDb <> DB_NAME() THROW 52003, N'CHƯA XÁC NHẬN CSDL: sửa @ConfirmDb = đúng tên CSDL nghiệp vụ. Không có gì bị đổi.', 1;

DECLARE @Now datetime2 = DATEADD(HOUR, 7, SYSUTCDATETIME());
DECLARE @nName int, @nMove int;
BEGIN TRAN;

UPDATE t SET t.Name = r.NewName, t.UpdatedDate = @Now, t.UpdatedUser = 0
FROM dbo.ServiceType t
JOIN (VALUES
    (N'PHU_PHI',  N'Phụ phí và đền bù',      N'Phí huỷ và đền bù'),
    (N'MINIBAR',  N'Minibar và đồ uống',     N'Minibar'),
    (N'TIEN_ICH', N'Tiện ích và vận chuyển', N'Dịch vụ khác')) r (Code, OldName, NewName)
  ON r.Code = t.Code AND r.OldName = t.Name
WHERE t.Nature = 0
  AND NOT EXISTS (SELECT 1 FROM dbo.ServiceType x WHERE x.HotelId = t.HotelId AND x.Id <> t.Id AND x.Name = r.NewName);
SET @nName = @@ROWCOUNT;

UPDATE s SET s.ServiceTypeId = room.Id, s.UpdatedDate = @Now, s.UpdatedUser = 0
FROM dbo.Service s
JOIN dbo.ServiceType cur ON cur.Id = s.ServiceTypeId AND cur.Code = N'PHU_PHI'
JOIN dbo.ServiceType room ON room.HotelId = s.HotelId AND room.Code = N'TIEN_PHONG' AND room.Status = 1 AND room.Nature = cur.Nature AND room.RequireRoom = cur.RequireRoom
WHERE s.Code IN (N'PHU_PHI_DEN_SOM', N'PHU_PHI_VE_MUON', N'PHU_THU_THEM_NGUOI')
  AND NOT EXISTS (SELECT 1 FROM dbo.[Transaction] x WHERE x.ServiceId = s.Id);
SET @nMove = @@ROWCOUNT;

PRINT N'Đổi tên loại: ' + CAST(@nName AS nvarchar(10)) + N' · chuyển dịch vụ sang «Tiền phòng»: ' + CAST(@nMove AS nvarchar(10));

-- Còn nằm ở loại cũ (đã có giao dịch, hoặc khách sạn thiếu loại «Tiền phòng»): để nguyên, xem tay.
SELECT s.HotelId, s.Code AS ConONhomCu, (SELECT COUNT(*) FROM dbo.[Transaction] x WHERE x.ServiceId = s.Id) AS SoGiaoDich
FROM dbo.Service s JOIN dbo.ServiceType cur ON cur.Id = s.ServiceTypeId AND cur.Code = N'PHU_PHI'
WHERE s.Code IN (N'PHU_PHI_DEN_SOM', N'PHU_PHI_VE_MUON', N'PHU_THU_THEM_NGUOI');

SELECT t.HotelId, t.Code, t.Name, (SELECT COUNT(*) FROM dbo.Service s WHERE s.ServiceTypeId = t.Id) AS SoDichVu
FROM dbo.ServiceType t WHERE t.Nature = 0 ORDER BY t.HotelId, t.Id;

PRINT CASE WHEN @DryRun = 1 THEN N'[CHẠY THỬ — sẽ ROLLBACK]' ELSE N'[CHẠY THẬT]' END;

IF @DryRun = 1
    ROLLBACK;
ELSE
BEGIN
    UPDATE adm.SchemaVersion SET LastAppliedAt = @Now, RunCount = RunCount + 1, AppliedBy = SUSER_SNAME(), HostName = HOST_NAME()
    WHERE Script = N'2026-12-11_sap-lai-loai-dich-vu.sql';
    IF @@ROWCOUNT = 0
        INSERT INTO adm.SchemaVersion (Script, AppVersion, AppliedAt, LastAppliedAt)
        VALUES (N'2026-12-11_sap-lai-loai-dich-vu.sql', @AppVersion, @Now, @Now);
    COMMIT;
END;
