/*
   2026-12-22 — sso-136 (PMS): GỌN MENU «Báo cáo» — ẨN ba mục «Doanh thu», «Vận hành», «Khách»; menu chỉ còn «Báo cáo» (trung tâm báo cáo) và «Quản lý báo cáo» (A-219).
       Dev: «bỏ đi, chỉ để lại báo cáo vì thấy nó trùng lặp» (22/12/2026) — mục «Báo cáo» chung đã có 18 báo cáo hệ thống chạy từ CÙNG nguồn dữ liệu với ba màn này.
       Ba controller RevenueReport · OperationsReport · GuestReport GIỮ NGUYÊN cùng mọi quyền (Index · Detail · Export · Print …), chỉ ẩn khỏi menu (IsShow = 0).
       Quyền GIỮ vì: xem một báo cáo ở mục chung còn đòi quyền chức năng của màn nguồn (RevenueReport / OperationsReport / GuestReport) — gỡ quyền thì báo cáo chung cũng không xem được.
   Đổi đúng MỘT thứ của phần mềm @AppCode, ba controller trên: adm.RoleController.IsShow 1 → 0. Tên, hành động, thứ tự, vai trò đã cấp KHÔNG đổi.
       Địa chỉ FE (revenue-report · operations-report · guest-report) vẫn mở được khi gõ thẳng đường dẫn nếu có quyền.
       HỆ QUẢ ĐÃ BÁO DEV: «Đối chiếu doanh thu và hoá đơn» (F-15-11), «Dashboard» vận hành (M9), «Giám sát nội bộ» và các hộp chi tiết bấm xuống chưa có báo cáo tương ứng ở mục chung ⇒ hết đường vào từ menu.

   ⛔ CHỈ CHẠY TRÊN CSDL CỦA MÁY CHỦ SSO, SAU sso-110 / 112 / 114 / 133. KHÔNG chạy trên CSDL của phần mềm PMS (Operational).
      Từ SQL không biết CSDL có phải của SSO không → BẮT BUỘC đặt @ConfirmDb = đúng tên CSDL SSO, nếu không dừng 52003.

   Nhóm: B (SỬA cờ hiện của dòng danh mục chức năng — không đổi lược đồ, không thêm / xoá dòng, không đụng phân quyền).
   Chạy lặp an toàn: CÓ — chỉ sửa dòng còn IsShow = 1; lần hai không đổi gì.
   Giao dịch: MỘT giao dịch (XACT_ABORT ON). MẶC ĐỊNH @DryRun = 1: làm hết rồi ROLLBACK, in số dòng sẽ đổi — duyệt xong đặt 0.
   SAU KHI CHẠY THẬT: menu nạp lại sau khi cache quyền hết hạn (khoảng 60 giây) hoặc khởi động lại API SSO; PMS nhận qua đồng bộ SSO (chế độ Linked).

   MÃ LỖI (THROW): 52001 sai bảng mã · 52002 chạy nhầm CSDL · 52003 chưa xác nhận CSDL · 52181 không có phần mềm mã @AppCode · 52182 @AppCode là phần mềm SSO ·
                   52191 thiếu controller của báo cáo chung ReportCenter (chạy sso-133 trước — nếu không thì ẩn xong sẽ hết đường vào mọi báo cáo) · 52190 adm.RoleDetail bị đổi (không được phép).
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
IF UNICODE(N'ồ') <> 7891 THROW 52001, N'Sai bang ma: chay lai bang sqlcmd -f 65001 -i <file>', 1;
IF OBJECT_ID(N'adm.App', N'U') IS NULL OR OBJECT_ID(N'adm.RoleController', N'U') IS NULL OR OBJECT_ID(N'adm.RoleAction', N'U') IS NULL
    OR OBJECT_ID(N'adm.RoleDetail', N'U') IS NULL OR COL_LENGTH(N'adm.RoleController', N'AppId') IS NULL OR COL_LENGTH(N'adm.RoleAction', N'AppId') IS NULL
    THROW 52002, N'Chạy nhầm CSDL hoặc thiếu script nền: không có adm.App / adm.RoleController / adm.RoleAction / adm.RoleDetail hoặc cột AppId — script này chỉ chạy trên CSDL SSO. Không có gì bị đổi.', 1;

-- ⚠ BẮT BUỘC SỬA: đặt đúng tên CSDL SSO. Để trống / sai tên → dừng, không đổi gì.
DECLARE @ConfirmDb   sysname       = N'';
DECLARE @DryRun      bit           = 1;                  -- MẶC ĐỊNH 1 = chạy thử · duyệt xong đặt 0 = chạy thật (COMMIT)
DECLARE @AppCode     nvarchar(64)  = N'hms';    -- adm.App.Code của phần mềm (= app.yaml sso_code). Máy kiểm R84 đọc dòng DECLARE này — GIỮ đúng dạng `DECLARE @AppCode nvarchar(64) = N'<mã>'`.
DECLARE @AppVersion  nvarchar(20)  = N'0.1.0';

IF @ConfirmDb = N'' OR DB_NAME() <> @ConfirmDb
    THROW 52003, N'CHƯA XÁC NHẬN CSDL: sửa dòng khai báo @ConfirmDb = đúng tên CSDL SSO (đang kết nối CSDL khác hoặc để trống). Không có gì bị đổi.', 1;

DECLARE @AppId int, @AppType int;
SELECT @AppId = Id, @AppType = [Type] FROM adm.App WHERE Code = @AppCode;
IF @AppId IS NULL
    THROW 52181, N'Không có phần mềm nào mang mã @AppCode trong adm.App. Không có gì bị đổi.', 1;
IF @AppId = 1 OR @AppType = 1
    THROW 52182, N'@AppCode trỏ tới phần mềm máy chủ SSO — script này chỉ sửa chức năng của phần mềm NGHIỆP VỤ. Không có gì bị đổi.', 1;
IF NOT EXISTS (SELECT 1 FROM adm.RoleController WHERE AppId = @AppId AND Id = N'ReportCenter' AND IsShow = 1)
    THROW 52191, N'Chưa có mục menu «Báo cáo» (controller ReportCenter, IsShow = 1) — chạy 2026-12-20_sso-133_report-center.sql trước, nếu không ẩn ba mục này sẽ hết đường vào báo cáo. Không có gì bị đổi.', 1;

DECLARE @Ctl TABLE (Id nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL PRIMARY KEY);
INSERT @Ctl (Id) VALUES (N'RevenueReport'), (N'OperationsReport'), (N'GuestReport');

DECLARE @nCtl int = 0, @DetailBefore int, @DetailAfter int;
PRINT N'CSDL: ' + DB_NAME() + CASE WHEN @DryRun = 1 THEN N'  [CHẠY THỬ — sẽ ROLLBACK]' ELSE N'  [CHẠY THẬT]' END;

SELECT @DetailBefore = COUNT(*) FROM adm.RoleDetail;

BEGIN TRAN;

UPDATE x SET x.IsShow = 0
FROM adm.RoleController x JOIN @Ctl c ON c.Id = x.Id COLLATE DATABASE_DEFAULT
WHERE x.AppId = @AppId AND x.IsShow <> 0;
SET @nCtl = @@ROWCOUNT;

SELECT @DetailAfter = COUNT(*) FROM adm.RoleDetail;
IF @DetailAfter <> @DetailBefore
    THROW 52190, N'adm.RoleDetail bị đổi — script này KHÔNG được cấp / thu quyền cho vai trò nào. Đã ROLLBACK.', 1;

SELECT Id, Name, IsShow, RouterLink FROM adm.RoleController WHERE AppId = @AppId AND Id IN (N'ReportCenter', N'RevenueReport', N'OperationsReport', N'GuestReport', N'ReportSetup') ORDER BY [Order];
PRINT N'TỔNG: controller đổi ' + CAST(@nCtl AS nvarchar(20)) + N' · quyền đã cấp không đổi';

IF @DryRun = 1
BEGIN
    ROLLBACK TRAN;
    PRINT N'>>> CHẠY THỬ (@DryRun = 1): đã ROLLBACK, CSDL KHÔNG đổi. Duyệt rồi đặt @DryRun = 0 để chạy thật.';
END
ELSE
BEGIN
    COMMIT TRAN;
    PRINT N'>>> ĐÃ CHẠY THẬT (COMMIT). Menu nạp lại sau khi cache quyền hết hạn (~60 giây) hoặc khởi động lại API SSO.';
END

-- ── Ghi sổ (README mục 7) — NGOÀI giao dịch; chỉ khi chạy thật; thời gian = giờ Việt Nam ──
IF @DryRun = 0 AND OBJECT_ID(N'adm.SchemaVersion', N'U') IS NOT NULL
BEGIN
    UPDATE adm.SchemaVersion SET LastAppliedAt = DATEADD(HOUR, 7, SYSUTCDATETIME()), RunCount = RunCount + 1, AppliedBy = SUSER_SNAME(), HostName = HOST_NAME()
    WHERE Script = N'2026-12-22_sso-136_report-menu-gon-lai.sql';
    IF @@ROWCOUNT = 0
        INSERT INTO adm.SchemaVersion (Script, AppVersion, AppliedAt, LastAppliedAt)
        VALUES (N'2026-12-22_sso-136_report-menu-gon-lai.sql', @AppVersion, DATEADD(HOUR, 7, SYSUTCDATETIME()), DATEADD(HOUR, 7, SYSUTCDATETIME()));
END

/* ── Rollback (KHÔNG tự chạy; chỉ khi dev duyệt): UPDATE adm.RoleController SET IsShow = 1 WHERE AppId = <AppId> AND Id IN (N'RevenueReport', N'OperationsReport', N'GuestReport');
      rồi DELETE FROM adm.SchemaVersion WHERE Script = N'2026-12-22_sso-136_report-menu-gon-lai.sql'; ── */
