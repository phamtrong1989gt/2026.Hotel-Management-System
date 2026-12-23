/*
   2026-12-22 — PMS: nạp THƯ VIỆN Ô LỌC của khách sạn cho «Tạo báo cáo» (báo cáo tự tạo) — 12 ô dùng chung («Ngày», «Loại phòng», «Nhóm dịch vụ», «Hình thức thanh toán»…) để quản trị hệ thống chọn lại
   thay vì gõ lại ở từng báo cáo. Dev chốt 22/12/2026: «thêm các thư viện ô lọc cho phần mềm hotel». Ô «Kỳ báo cáo» (Ky) do script của lõi nạp sẵn — KHÔNG nạp lại ở đây.

   ⛔ CHẠY TRÊN CSDL NGHIỆP VỤ CỦA PMS, SAU src/Core/scripts/sql/2026-12-21_report-parameter-library.sql (bảng adm.ReportParameterDefinition) VÀ 2026-12-21_report-views.sql (schema rpt: câu lấy lựa chọn đọc view rpt.*).
   Nhóm: A (CHỈ THÊM dòng còn thiếu theo mã, không phân biệt hoa thường; dòng đã có — kể cả đã sửa / ngừng dùng — GIỮ NGUYÊN). Chạy lặp an toàn. Không đổi bảng, không khoá ngoại.

   BẢN CHỤP, KHÔNG liên kết sống (luật của lõi): giao diện «Thêm từ thư viện» SAO ô vào báo cáo; sửa thư viện sau này không đổi báo cáo đã soạn. Khi quản trị gõ @Mã trong câu truy vấn, ô trùng mã tự dựng từ thư viện.
   Cách dùng từng ô trong câu SELECT: docs/bao-cao-tu-tao.md mục «Thư viện ô lọc của PMS».
   Luật ô (cổng kiểm của lõi): mã = tên tham số SQL; ô chọn BẮT BUỘC có câu lấy lựa chọn: một SELECT trả ĐÚNG HAI cột (giá trị, nhãn), không tham số, ≤ 200 dòng (vượt ⇒ ô LỖI, không cắt) — nên KHÔNG có ô «Phòng» /
   «Đối tác» (khách sạn lớn vượt 200). Câu chạy bằng tài khoản chỉ đọc, khoá khách sạn theo phiên ⇒ danh sách luôn là của khách sạn đang chọn. Bài kiểm PMS (PmsReportLibraryTests) đọc CHÍNH tệp này và cho từng ô
   qua cổng kiểm của lõi + luật ô; sửa tệp mà ô sai thì bài kiểm đỏ.

   Chạy: sqlcmd -S <máy> -d <CSDL PMS> -E -b -I -f 65001 -i <tệp> — sửa @ConfirmDb; @DryRun = 1 chạy thử (ROLLBACK), 0 chạy thật.
   Rollback (KHÔNG tự chạy; chỉ gỡ ô do script này nạp, ô khác giữ): DELETE adm.ReportParameterDefinition WHERE Code IN (<12 mã dưới đây>) AND CreatedUser = 0;
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
IF UNICODE(N'ồ') <> 7891 THROW 52001, N'Sai bang ma: chay lai bang sqlcmd -f 65001 -i <file>', 1;
IF OBJECT_ID(N'adm.App', N'U') IS NOT NULL
    THROW 52002, N'Chạy nhầm CSDL: đây là CSDL của máy chủ SSO. Không có gì bị đổi.', 1;
IF OBJECT_ID(N'adm.ReportParameterDefinition', N'U') IS NULL
    THROW 52004, N'Chưa có adm.ReportParameterDefinition: chạy src/Core/scripts/sql/2026-12-21_report-parameter-library.sql trước. Không có gì bị đổi.', 1;
IF OBJECT_ID(N'rpt.RoomType', N'V') IS NULL OR OBJECT_ID(N'rpt.ServiceType', N'V') IS NULL OR OBJECT_ID(N'rpt.Service', N'V') IS NULL
   OR OBJECT_ID(N'rpt.PartnerGroup', N'V') IS NULL OR OBJECT_ID(N'rpt.BookingStatus', N'V') IS NULL
    THROW 52005, N'Chưa có view báo cáo (schema rpt): chạy 2026-12-21_report-views.sql trước — câu lấy lựa chọn của các ô đọc các view này. Không có gì bị đổi.', 1;

DECLARE @ConfirmDb  sysname        = N'';
DECLARE @DryRun     bit            = 1;
DECLARE @AppVersion nvarchar(20)   = N'0.1.0';

IF @ConfirmDb = N'' OR DB_NAME() <> @ConfirmDb
    THROW 52003, N'CHƯA XÁC NHẬN CSDL: sửa dòng DECLARE @ConfirmDb = đúng tên CSDL của PMS.', 1;

PRINT N'CSDL: ' + DB_NAME() + CASE WHEN @DryRun = 1 THEN N'  [CHẠY THỬ — sẽ ROLLBACK]' ELSE N'  [CHẠY THẬT]' END;

DECLARE @Now datetime2 = DATEADD(HOUR, 7, SYSUTCDATETIME());

-- Kind: 1 Date · 4 Text · 5 Select · 6 Checkbox · 7 MultiSelect. Ô nhiều lựa chọn gửi vào SQL dạng chữ 'a,b,c' (rỗng = NULL): WHERE (@X IS NULL OR t.Id IN (SELECT CAST(value AS int) FROM STRING_SPLIT(@X, N',')))
-- Hàng đầu mỗi ô trong khối VALUES: (Mã, Nhãn, Kind, Bắt buộc, Mặc định, Câu lấy lựa chọn, Thứ tự). Thứ tự bắt đầu từ 20 vì «Ky» của lõi giữ 10.
DECLARE @Lib TABLE (Code nvarchar(41) COLLATE DATABASE_DEFAULT NOT NULL PRIMARY KEY, Label nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL, Kind int NOT NULL, Required bit NOT NULL,
                    DefaultValue nvarchar(200) COLLATE DATABASE_DEFAULT NULL, OptionsQuery nvarchar(max) COLLATE DATABASE_DEFAULT NULL, SortOrder int NOT NULL);
INSERT @Lib (Code, Label, Kind, Required, DefaultValue, OptionsQuery, SortOrder) VALUES
    (N'Ngay', N'Ngày', 1, 0, N'today', NULL, 20),
    (N'LoaiPhongIds', N'Loại phòng', 7, 0, NULL,
     N'SELECT Id, Name FROM rpt.RoomType WHERE Status = 1 ORDER BY [Order], Name', 30),
    (N'NhomDichVuIds', N'Nhóm dịch vụ', 7, 0, NULL,
     N'SELECT Id, Name FROM rpt.ServiceType WHERE Nature = 0 AND Status = 1 ORDER BY Name', 40),
    (N'DichVuIds', N'Dịch vụ', 7, 0, NULL,
     N'SELECT s.Id, s.Name FROM rpt.Service s JOIN rpt.ServiceType t ON t.Id = s.ServiceTypeId WHERE t.Nature = 0 AND s.Status = 1 ORDER BY s.Name', 50),
    (N'HinhThucThanhToanIds', N'Hình thức thanh toán', 7, 0, NULL,
     N'SELECT s.Id, s.Name FROM rpt.Service s JOIN rpt.ServiceType t ON t.Id = s.ServiceTypeId WHERE t.Nature = 1 AND s.Status = 1 ORDER BY s.Name', 60),
    (N'LoaiThanhToanIds', N'Loại thanh toán', 7, 0, NULL,
     N'SELECT v.Id, v.Name FROM (VALUES (0, N''Thanh toán'', 1), (1, N''Đặt cọc'', 2), (2, N''Hoàn tiền'', 3), (3, N''Ghi công nợ'', 4)) AS v(Id, Name, Sort) ORDER BY v.Sort', 70),
    (N'NhomNguonKhachIds', N'Nhóm nguồn khách', 7, 0, NULL,
     N'SELECT Id, Name FROM rpt.PartnerGroup WHERE Status = 1 ORDER BY Name', 80),
    (N'NguonDatIds', N'Nguồn đặt phòng', 7, 0, NULL,
     N'SELECT Id, Name FROM rpt.BookingStatus WHERE Status = 1 ORDER BY Name', 90),
    (N'TrangThaiDon', N'Trạng thái đơn', 5, 0, NULL,
     N'SELECT v.Id, v.Name FROM (VALUES (1, N''Booked'', 1), (3, N''In-house'', 2), (4, N''Checked out'', 3), (2, N''Cancelled'', 4), (0, N''No-show'', 5)) AS v(Id, Name, Sort) ORDER BY v.Sort', 100),
    (N'HinhThucThue', N'Hình thức thuê', 5, 0, NULL,
     N'SELECT v.Id, v.Name FROM (VALUES (0, N''Theo ngày'', 1), (1, N''Theo giờ'', 2)) AS v(Id, Name, Sort) ORDER BY v.Sort', 110),
    (N'GomDaHuy', N'Gồm giao dịch đã huỷ', 6, 0, NULL, NULL, 120),
    (N'TuKhoa', N'Từ khoá', 4, 0, NULL, NULL, 130);

BEGIN TRAN;

INSERT adm.ReportParameterDefinition (Code, Label, Kind, Required, DefaultValue, OptionsQuery, IsActive, SortOrder, CreatedDate, CreatedUser)
SELECT l.Code, l.Label, l.Kind, l.Required, l.DefaultValue, l.OptionsQuery, 1, l.SortOrder, @Now, 0
FROM @Lib l
WHERE NOT EXISTS (SELECT 1 FROM adm.ReportParameterDefinition x WHERE LOWER(x.Code) = LOWER(l.Code));
PRINT N'1. adm.ReportParameterDefinition: thêm ' + CAST(@@ROWCOUNT AS nvarchar(20)) + N' ô (ô đã có theo mã thì giữ nguyên)';

IF EXISTS (SELECT 1 FROM @Lib l WHERE NOT EXISTS (SELECT 1 FROM adm.ReportParameterDefinition x WHERE LOWER(x.Code) = LOWER(l.Code)))
    THROW 52009, N'Kiểm lại cuối: còn ô chưa nạp được. Đã ROLLBACK.', 1;

IF @DryRun = 1
BEGIN
    ROLLBACK TRAN;
    PRINT N'>>> CHẠY THỬ (@DryRun = 1): đã ROLLBACK, CSDL KHÔNG đổi.';
END
ELSE
BEGIN
    COMMIT TRAN;
    PRINT N'>>> ĐÃ CHẠY THẬT (COMMIT).';
END

IF @DryRun = 0 AND OBJECT_ID(N'adm.SchemaVersion', N'U') IS NOT NULL
BEGIN
    UPDATE adm.SchemaVersion SET LastAppliedAt = @Now, RunCount = RunCount + 1, AppliedBy = SUSER_SNAME(), HostName = HOST_NAME()
    WHERE Script = N'2026-12-22_report-parameter-library-pms.sql';
    IF @@ROWCOUNT = 0
        INSERT INTO adm.SchemaVersion (Script, AppVersion, AppliedAt, LastAppliedAt) VALUES (N'2026-12-22_report-parameter-library-pms.sql', @AppVersion, @Now, @Now);
END
