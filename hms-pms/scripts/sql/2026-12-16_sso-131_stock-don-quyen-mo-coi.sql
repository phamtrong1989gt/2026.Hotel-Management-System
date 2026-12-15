/*
   2026-12-16 — sso-131 (PMS): DỌN các dòng quyền MỒ CÔI của controller «Stock» (MOD-12 · F-12-01 / F-12-03, quyết định A-197 + A-200, Stock #33 / #34) khỏi danh mục của MÁY CHỦ SSO.
       Sau khi nhập kho chuyển sang phiếu (A-197) và controller Stock tách thành bốn (A-200), BE controller Stock chỉ còn các action cần quyền Index (SearchInventory · CountInventory · GetFormContext).
       Ba hành động cũ của Stock không còn action nào dùng — dev duyệt dọn (2026-12-16):
         Stock/Receive         — «Nhập kho một sản phẩm», đã BỎ cùng API ở A-197 (R-12-03-25: bỏ cả quyền); thay bằng StockReceipt/Create (sso-128, cấp ở sso-129).
         Stock/Detail          — «Xem một dòng sổ kho / dòng kho tự sinh», nay thuộc StockMovement/Detail và StockReconciliation/Detail (sso-130, quyền đã được sao chép).
         Stock/SearchProducts  — endpoint đã bỏ (Stock #33); thường KHÔNG có dòng này trong adm.RoleAction (chưa từng đăng ký ở SSO) — nếu có thì dọn luôn.
       Giữ nguyên: Stock/Index (màn Tồn kho) và mọi controller / hành động / quyền khác.
   Nguồn quyền còn hiệu lực: src/Apps/PMS/_contracts/modules/Stock/api.yaml (root Stock + extraControllers StockReceipt · StockMovement · StockReconciliation · StockIntegrity).
   Khuôn: sso-130 (đăng ký / tách) · app.yaml của PMS: permission_registry = sso, sso_code = hms.

   ⛔ CHỈ CHẠY TRÊN CSDL CỦA MÁY CHỦ SSO ĐÃ chạy 2026-10-28_sso-001_app-and-appid.sql, 2026-12-01_sso-106_stock.sql, 2026-12-15_sso-128_stock-receipt.sql, 2026-12-15_sso-129_stock-receipt-cap-quyen.sql và 2026-12-15_sso-130_stock-tach-controller.sql.
      KHÔNG chạy trên CSDL của phần mềm PMS (Operational). Từ SQL không biết CSDL có phải của SSO không → BẮT BUỘC đặt @ConfirmDb = đúng tên CSDL SSO, nếu không dừng 52003.
   ⚠ CHẠY SAU khi đã triển khai bản BE + FE tách controller (A-200) — bản BE cũ còn gọi Stock/Detail cho sổ biến động / đối soát sẽ bị chặn 403 sau khi dòng quyền này mất.

   Nhóm: C (XOÁ dòng danh mục + dòng cấp quyền trỏ tới chúng — chỉ các dòng mồ côi nói trên; không đổi lược đồ). Không FK trong SSO nên xoá adm.RoleDetail TRƯỚC, adm.RoleAction SAU.
   Chạy lặp an toàn: CÓ — không còn dòng mồ côi thì không đổi gì (0 dòng xoá).
   Giao dịch: MỘT giao dịch (XACT_ABORT ON). MẶC ĐỊNH @DryRun = 1: làm hết rồi ROLLBACK, in danh sách dòng sẽ xoá — duyệt xong đặt 0.

   LÀM GÌ (đúng thứ tự):
     0. Kiểm: bảng mã · đúng CSDL SSO · @ConfirmDb · @AppCode · các hành động THAY THẾ đã đăng ký (Stock/Index, StockReceipt/Create, StockMovement/Detail, StockReconciliation/Detail) ·
        KHÔNG vai trò nào MẤT quyền (vai trò đang có Stock/Receive phải đã có StockReceipt/Create; đang có Stock/Detail phải đã có StockMovement/Detail VÀ StockReconciliation/Detail) ·
        không bảng quyền khác (RoleActionCustom · RoleSubsystemActionCustom · RoleSubsystemDetail) còn trỏ tới dòng sắp xoá — sai thì dừng, CHƯA đổi gì.
     1. In danh sách dòng quyền sắp xoá (vai trò × hành động) — để tra khi cần khôi phục.
     2. Xoá adm.RoleDetail trỏ tới ba hành động mồ côi.
     3. Xoá adm.RoleAction của ba hành động mồ côi.
     4. Kiểm lại: ba hành động hết; Stock/Index còn nguyên cùng số quyền đã cấp; số dòng adm.RoleDetail giảm đúng bằng số dòng đã xoá; không phát sinh dòng adm.RoleDetail trỏ vào hư không.
     5. Ghi sổ adm.SchemaVersion (ngoài giao dịch, chỉ khi KHÔNG chạy thử).

   SAU KHI CHẠY THẬT: không bắt buộc khởi động lại API SSO (các dòng này không còn action nào dùng); khởi động lại nếu muốn nạp lại danh sách quyền ngay. Người dùng không phải đăng nhập lại.
   KHÔNG LÀM: không đụng controller / hành động khác, không thu quyền nào đang còn tác dụng, không đụng CSDL Operational của PMS, không xoá controller Stock.

   MÃ LỖI (THROW): 52001 sai bảng mã · 52002 chạy nhầm CSDL / thiếu script nền · 52003 chưa xác nhận CSDL · 52181 không có phần mềm mã @AppCode · 52182 @AppCode là phần mềm SSO ·
                   52311 hành động thay thế chưa đăng ký (chạy sso-128 / sso-130 trước) ·
                   52312 có vai trò sẽ MẤT quyền (chưa có quyền thay thế) — chạy sso-129 / sso-130 hoặc cấp tay rồi chạy lại ·
                   52313 bảng quyền khác còn trỏ tới dòng sắp xoá — xử lý tay rồi chạy lại ·
                   52314 kiểm lại cuối: kết quả ngoài dự kiến (đã ROLLBACK).

   Chạy:  sqlcmd -S <máy> -d <CSDL SSO> -E -b -I -f 65001 -i scripts\sql\2026-12-16_sso-131_stock-don-quyen-mo-coi.sql   (chạy ở thư mục repo hms-pms)
          (trước đó SỬA @ConfirmDb = đúng tên CSDL SSO; kiểm trước bằng @DryRun = 1; duyệt xong đặt @DryRun = 0). SAO LƯU CSDL SSO trước khi chạy thật.
   Rollback (KHÔNG tự chạy): khối cuối tệp.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
IF UNICODE(N'ồ') <> 7891 THROW 52001, N'Sai bang ma: chay lai bang sqlcmd -f 65001 -i <file>', 1;
IF OBJECT_ID(N'adm.App', N'U') IS NULL OR OBJECT_ID(N'adm.RoleAction', N'U') IS NULL OR OBJECT_ID(N'adm.RoleDetail', N'U') IS NULL OR COL_LENGTH(N'adm.RoleAction', N'AppId') IS NULL
    THROW 52002, N'Chạy nhầm CSDL hoặc thiếu script nền: không có adm.App / adm.RoleAction / adm.RoleDetail hoặc cột AppId — script này chỉ chạy trên CSDL SSO ĐÃ chạy 2026-10-28_sso-001_app-and-appid.sql. Không có gì bị đổi.', 1;
IF NOT EXISTS (SELECT 1 FROM adm.App WHERE Id = 1 AND Code = N'sso')
    THROW 52002, N'adm.App chưa có dòng Id = 1, Code = ''sso'' (script sso-001 chưa chạy xong?) — không phải CSDL SSO hợp lệ. Không có gì bị đổi.', 1;

-- ⚠ BẮT BUỘC SỬA: đặt đúng tên CSDL SSO. Để trống / sai tên → dừng, không đổi gì. KHÔNG đặt tên CSDL của phần mềm đứng một mình / liên kết.
DECLARE @ConfirmDb              sysname       = N'';
DECLARE @DryRun                 bit           = 1;                  -- MẶC ĐỊNH 1 = chạy thử (làm hết rồi ROLLBACK, in danh sách dòng sẽ xoá) · duyệt xong đặt 0 = chạy thật (COMMIT)
DECLARE @AppCode                nvarchar(64)  = N'hms';    -- adm.App.Code của phần mềm cần dọn quyền (= app.yaml sso_code, bất biến). Máy kiểm R84 (RA3) đọc dòng DECLARE này để biết script thuộc phần mềm nào — GIỮ đúng dạng `DECLARE @AppCode nvarchar(64) = N'<mã>'`.
DECLARE @AppVersion             nvarchar(20)  = N'0.1.0'; -- ghi sổ adm.SchemaVersion — sửa theo bản phát hành của dự án

IF @ConfirmDb = N'' OR DB_NAME() <> @ConfirmDb
    THROW 52003, N'CHƯA XÁC NHẬN CSDL: sửa dòng khai báo @ConfirmDb = đúng tên CSDL SSO (đang kết nối CSDL khác hoặc để trống). Script này xoá dòng quyền của một phần mềm — CHỈ dành cho CSDL của máy chủ SSO. Không có gì bị đổi.', 1;

DECLARE @AppId int, @AppType int, @AppActive bit;
SELECT @AppId = Id, @AppType = [Type], @AppActive = IsActive FROM adm.App WHERE Code = @AppCode;
IF @AppId IS NULL
    THROW 52181, N'Không có phần mềm nào mang mã @AppCode trong adm.App — kiểm lại @AppCode rồi chạy lại. Không có gì bị đổi.', 1;
IF @AppId = 1 OR @AppType = 1
    THROW 52182, N'@AppCode trỏ tới phần mềm máy chủ SSO (Type = Sso) — script này chỉ dọn quyền của phần mềm NGHIỆP VỤ. Không có gì bị đổi.', 1;

-- ═══════════════ KHAI BÁO DỮ LIỆU (chưa đụng CSDL) ═══════════════
-- Hành động MỒ CÔI cần xoá (ControllerId, ActionName) + (các) hành động thay thế: vai trò đang có hành động cũ phải đã có ĐỦ các hành động thay thế (cột Thay) — nếu không sẽ MẤT quyền, script dừng.
DECLARE @Old TABLE (ControllerId nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL, ActionName nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL, PRIMARY KEY (ControllerId, ActionName));
INSERT @Old (ControllerId, ActionName) VALUES (N'Stock', N'Receive'), (N'Stock', N'Detail'), (N'Stock', N'SearchProducts');

DECLARE @Rep TABLE (OldController nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL, OldAction nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL,
                    NewController nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL, NewAction nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL, PRIMARY KEY (OldController, OldAction, NewController, NewAction));
INSERT @Rep (OldController, OldAction, NewController, NewAction) VALUES
    (N'Stock', N'Receive', N'StockReceipt',       N'Create'),
    (N'Stock', N'Detail',  N'StockMovement',      N'Detail'),
    (N'Stock', N'Detail',  N'StockReconciliation', N'Detail');
-- (Stock/SearchProducts: endpoint bỏ hẳn, không có hành động thay thế ⇒ không có dòng trong @Rep; dòng quyền nếu có chỉ là rác.)

-- Hành động PHẢI còn nguyên sau khi dọn (kiểm lại cuối): Stock/Index và các hành động thay thế.
DECLARE @Keep TABLE (ControllerId nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL, ActionName nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL, PRIMARY KEY (ControllerId, ActionName));
INSERT @Keep (ControllerId, ActionName) VALUES
    (N'Stock', N'Index'), (N'StockReceipt', N'Create'), (N'StockMovement', N'Detail'), (N'StockReconciliation', N'Detail');

-- ═══════════════ 0. KIỂM TRƯỚC KHI ĐỔI ═══════════════
-- 0a. Hành động thay thế / hành động giữ lại đã đăng ký (sso-106 · sso-128 · sso-130).
IF EXISTS (SELECT 1 FROM @Keep k WHERE NOT EXISTS (SELECT 1 FROM adm.RoleAction a WHERE a.AppId = @AppId AND a.ControllerId = k.ControllerId COLLATE DATABASE_DEFAULT AND a.ActionName = k.ActionName COLLATE DATABASE_DEFAULT))
BEGIN
    SELECT N'Hành động thay thế CHƯA đăng ký' AS CanhBao, k.ControllerId, k.ActionName
    FROM @Keep k WHERE NOT EXISTS (SELECT 1 FROM adm.RoleAction a WHERE a.AppId = @AppId AND a.ControllerId = k.ControllerId COLLATE DATABASE_DEFAULT AND a.ActionName = k.ActionName COLLATE DATABASE_DEFAULT);
    THROW 52311, N'Hành động thay thế chưa đăng ký trong adm.RoleAction (xem danh sách vừa in): chạy 2026-12-01_sso-106_stock.sql · 2026-12-15_sso-128_stock-receipt.sql · 2026-12-15_sso-130_stock-tach-controller.sql trước. Không có gì bị đổi.', 1;
END

-- 0b. KHÔNG vai trò nào mất quyền: vai trò đang có hành động cũ mà thiếu một hành động thay thế → dừng, in danh sách.
DECLARE @Lost TABLE (RoleId int NOT NULL, OldKey nvarchar(220) COLLATE DATABASE_DEFAULT NOT NULL, MissingKey nvarchar(220) COLLATE DATABASE_DEFAULT NOT NULL);
INSERT @Lost (RoleId, OldKey, MissingKey)
SELECT d.RoleId, r.OldController + N'/' + r.OldAction, r.NewController + N'/' + r.NewAction
FROM @Rep r
JOIN adm.RoleAction oldA ON oldA.AppId = @AppId AND oldA.ControllerId = r.OldController COLLATE DATABASE_DEFAULT AND oldA.ActionName = r.OldAction COLLATE DATABASE_DEFAULT
JOIN adm.RoleDetail d    ON d.ActionId = oldA.Id
JOIN adm.RoleAction newA ON newA.AppId = @AppId AND newA.ControllerId = r.NewController COLLATE DATABASE_DEFAULT AND newA.ActionName = r.NewAction COLLATE DATABASE_DEFAULT
WHERE NOT EXISTS (SELECT 1 FROM adm.RoleDetail x WHERE x.RoleId = d.RoleId AND x.ActionId = newA.Id);
IF EXISTS (SELECT 1 FROM @Lost)
BEGIN
    SELECT N'Vai trò sẽ MẤT quyền' AS CanhBao, l.RoleId, l.OldKey AS DangCo, l.MissingKey AS ThieuQuyenThayThe FROM @Lost l ORDER BY l.RoleId, l.OldKey;
    THROW 52312, N'Có vai trò đang có quyền cũ nhưng CHƯA có quyền thay thế (xem danh sách vừa in): chạy 2026-12-15_sso-129 / sso-130 hoặc cấp tay quyền thay thế rồi chạy lại. Không có gì bị đổi.', 1;
END

-- 0c. Bảng quyền khác còn trỏ tới dòng sắp xoá → không tự xoá (chưa biết ý nghĩa), dừng. Bảng không tồn tại ở CSDL này thì bỏ qua.
DECLARE @OtherRefs int = 0;
IF OBJECT_ID(N'adm.RoleActionCustom', N'U') IS NOT NULL
    SELECT @OtherRefs += COUNT(*) FROM adm.RoleActionCustom c JOIN adm.RoleAction a ON a.Id = c.ActionId
    WHERE a.AppId = @AppId AND EXISTS (SELECT 1 FROM @Old o WHERE o.ControllerId = a.ControllerId COLLATE DATABASE_DEFAULT AND o.ActionName = a.ActionName COLLATE DATABASE_DEFAULT);
IF OBJECT_ID(N'adm.RoleSubsystemActionCustom', N'U') IS NOT NULL
    SELECT @OtherRefs += COUNT(*) FROM adm.RoleSubsystemActionCustom c JOIN adm.RoleAction a ON a.Id = c.ActionId
    WHERE a.AppId = @AppId AND EXISTS (SELECT 1 FROM @Old o WHERE o.ControllerId = a.ControllerId COLLATE DATABASE_DEFAULT AND o.ActionName = a.ActionName COLLATE DATABASE_DEFAULT);
IF OBJECT_ID(N'adm.RoleSubsystemDetail', N'U') IS NOT NULL
    SELECT @OtherRefs += COUNT(*) FROM adm.RoleSubsystemDetail c JOIN adm.RoleAction a ON a.Id = c.ActionId
    WHERE a.AppId = @AppId AND EXISTS (SELECT 1 FROM @Old o WHERE o.ControllerId = a.ControllerId COLLATE DATABASE_DEFAULT AND o.ActionName = a.ActionName COLLATE DATABASE_DEFAULT);
IF @OtherRefs > 0
    THROW 52313, N'adm.RoleActionCustom / adm.RoleSubsystemActionCustom / adm.RoleSubsystemDetail còn dòng trỏ tới hành động mồ côi sắp xoá — xử lý tay (xác định ý nghĩa) rồi chạy lại. Không có gì bị đổi.', 1;

DECLARE @n int, @nAct int, @nGrant int;
DECLARE @DetailBefore int, @DetailAfter int, @KeepGrantsBefore int, @KeepGrantsAfter int, @DanglingBefore int, @DanglingAfter int;
PRINT N'CSDL: ' + DB_NAME() + CASE WHEN @DryRun = 1 THEN N'  [CHẠY THỬ — sẽ ROLLBACK]' ELSE N'  [CHẠY THẬT]' END;
PRINT N'Phần mềm: ' + @AppCode + N' (adm.App.Id = ' + CAST(@AppId AS nvarchar(20)) + CASE WHEN @AppActive = 0 THEN N', ĐANG TẮT' ELSE N'' END + N')';

-- Mốc trước khi đổi: tổng adm.RoleDetail; số quyền đã cấp của các hành động GIỮ LẠI; số dòng adm.RoleDetail trỏ vào hư không (không có adm.RoleAction tương ứng).
SELECT @DetailBefore = COUNT(*) FROM adm.RoleDetail;
SELECT @KeepGrantsBefore = COUNT(*) FROM adm.RoleDetail d JOIN adm.RoleAction a ON a.Id = d.ActionId
WHERE a.AppId = @AppId AND EXISTS (SELECT 1 FROM @Keep k WHERE k.ControllerId = a.ControllerId COLLATE DATABASE_DEFAULT AND k.ActionName = a.ActionName COLLATE DATABASE_DEFAULT);
SELECT @DanglingBefore = COUNT(*) FROM adm.RoleDetail d WHERE NOT EXISTS (SELECT 1 FROM adm.RoleAction a WHERE a.Id = d.ActionId);

DECLARE @Ids TABLE (Id int NOT NULL PRIMARY KEY);
INSERT @Ids (Id)
SELECT a.Id FROM adm.RoleAction a WHERE a.AppId = @AppId AND EXISTS (SELECT 1 FROM @Old o WHERE o.ControllerId = a.ControllerId COLLATE DATABASE_DEFAULT AND o.ActionName = a.ActionName COLLATE DATABASE_DEFAULT);
SELECT @nAct = COUNT(*) FROM @Ids;
SELECT @nGrant = COUNT(*) FROM adm.RoleDetail d WHERE d.ActionId IN (SELECT Id FROM @Ids);

BEGIN TRAN;

-- ═══════════════ 1. Danh sách sắp xoá (để tra khi cần khôi phục) ═══════════════
SELECT CAST(N'SẼ XOÁ hành động' AS nvarchar(20)) AS ChuThich, a.Id AS ActionId, CAST(a.ControllerId AS nvarchar(24)) AS ControllerId, CAST(a.ActionName AS nvarchar(24)) AS ActionName, a.Name AS TenHienThi, a.HashRole,
       (SELECT COUNT(*) FROM adm.RoleDetail d WHERE d.ActionId = a.Id) AS SoQuyenDaCap
FROM adm.RoleAction a JOIN @Ids i ON i.Id = a.Id ORDER BY a.ControllerId, a.ActionName;
SELECT CAST(N'SẼ XOÁ quyền đã cấp' AS nvarchar(24)) AS ChuThich, d.RoleId, CAST(r.Code AS nvarchar(40)) AS VaiTro, CAST(a.ControllerId + N'/' + a.ActionName AS nvarchar(40)) AS HanhDong
FROM adm.RoleDetail d JOIN @Ids i ON i.Id = d.ActionId JOIN adm.RoleAction a ON a.Id = d.ActionId LEFT JOIN adm.Role r ON r.Id = d.RoleId
ORDER BY d.RoleId, a.ActionName;

-- ═══════════════ 2. Xoá quyền đã cấp (adm.RoleDetail) ═══════════════
DELETE d FROM adm.RoleDetail d WHERE d.ActionId IN (SELECT Id FROM @Ids);
SET @n = @@ROWCOUNT;
PRINT N'2. adm.RoleDetail: xoá ' + CAST(@n AS nvarchar(20)) + N' dòng quyền của hành động mồ côi (dự kiến ' + CAST(@nGrant AS nvarchar(20)) + N')';
IF @n <> @nGrant
    THROW 52314, N'Số dòng adm.RoleDetail xoá khác dự kiến. Đã ROLLBACK, không có gì bị đổi.', 1;

-- ═══════════════ 3. Xoá hành động (adm.RoleAction) ═══════════════
DELETE a FROM adm.RoleAction a WHERE a.Id IN (SELECT Id FROM @Ids);
SET @n = @@ROWCOUNT;
PRINT N'3. adm.RoleAction: xoá ' + CAST(@n AS nvarchar(20)) + N' hành động mồ côi (dự kiến ' + CAST(@nAct AS nvarchar(20)) + N')';
IF @n <> @nAct
    THROW 52314, N'Số dòng adm.RoleAction xoá khác dự kiến. Đã ROLLBACK, không có gì bị đổi.', 1;

-- ═══════════════ 4. Kiểm lại hình dạng cuối ═══════════════
SELECT @DetailAfter = COUNT(*) FROM adm.RoleDetail;
SELECT @KeepGrantsAfter = COUNT(*) FROM adm.RoleDetail d JOIN adm.RoleAction a ON a.Id = d.ActionId
WHERE a.AppId = @AppId AND EXISTS (SELECT 1 FROM @Keep k WHERE k.ControllerId = a.ControllerId COLLATE DATABASE_DEFAULT AND k.ActionName = a.ActionName COLLATE DATABASE_DEFAULT);
SELECT @DanglingAfter = COUNT(*) FROM adm.RoleDetail d WHERE NOT EXISTS (SELECT 1 FROM adm.RoleAction a WHERE a.Id = d.ActionId);
IF EXISTS (SELECT 1 FROM adm.RoleAction a WHERE a.AppId = @AppId AND EXISTS (SELECT 1 FROM @Old o WHERE o.ControllerId = a.ControllerId COLLATE DATABASE_DEFAULT AND o.ActionName = a.ActionName COLLATE DATABASE_DEFAULT))
   OR EXISTS (SELECT 1 FROM @Keep k WHERE NOT EXISTS (SELECT 1 FROM adm.RoleAction a WHERE a.AppId = @AppId AND a.ControllerId = k.ControllerId COLLATE DATABASE_DEFAULT AND a.ActionName = k.ActionName COLLATE DATABASE_DEFAULT))
   OR @DetailAfter <> @DetailBefore - @nGrant OR @KeepGrantsAfter <> @KeepGrantsBefore OR @DanglingAfter <> @DanglingBefore
    THROW 52314, N'Kiểm lại cuối: kết quả ngoài dự kiến (còn hành động mồ côi, mất hành động giữ lại, quyền giữ lại đổi số lượng, hoặc phát sinh dòng adm.RoleDetail trỏ vào hư không). Đã ROLLBACK, không có gì bị đổi.', 1;
PRINT N'4. Kiểm lại: hết hành động mồ côi; hành động giữ lại còn nguyên (' + CAST(@KeepGrantsAfter AS nvarchar(20)) + N' quyền đã cấp, không đổi); adm.RoleDetail ' + CAST(@DetailBefore AS nvarchar(20)) + N' → ' + CAST(@DetailAfter AS nvarchar(20)) + N' (-' + CAST(@nGrant AS nvarchar(20)) + N', đúng số quyền của dòng mồ côi); dòng trỏ vào hư không ' + CAST(@DanglingBefore AS nvarchar(20)) + N' → ' + CAST(@DanglingAfter AS nvarchar(20)) + N'.';

-- Bảng nhìn nhanh: các hành động còn lại của controller Stock.
SELECT CAST(a.ControllerId AS nvarchar(24)) AS ControllerId, CAST(a.ActionName AS nvarchar(24)) AS ActionName, a.Name AS TenHienThi, (SELECT COUNT(*) FROM adm.RoleDetail d WHERE d.ActionId = a.Id) AS SoQuyenDaCap
FROM adm.RoleAction a WHERE a.AppId = @AppId AND a.ControllerId = N'Stock' ORDER BY a.[Order], a.ActionName;

PRINT N'TỔNG: xoá hành động ' + CAST(@nAct AS nvarchar(20)) + N' · xoá quyền đã cấp ' + CAST(@nGrant AS nvarchar(20)) + N' · quyền còn tác dụng bị thu 0';

IF @DryRun = 1
BEGIN
    ROLLBACK TRAN;
    PRINT N'>>> CHẠY THỬ (@DryRun = 1): đã ROLLBACK, CSDL KHÔNG đổi. Duyệt các dòng trên rồi đặt @DryRun = 0 để chạy thật.';
END
ELSE
BEGIN
    COMMIT TRAN;
    PRINT N'>>> ĐÃ CHẠY THẬT (COMMIT): đã dọn các dòng quyền mồ côi của controller Stock (phần mềm ' + @AppCode + N').';
END

-- ── Ghi sổ (README mục 7) — NGOÀI giao dịch; chỉ khi chạy thật; thời gian = giờ Việt Nam ──
IF @DryRun = 0 AND OBJECT_ID(N'adm.SchemaVersion', N'U') IS NOT NULL
BEGIN
    UPDATE adm.SchemaVersion SET LastAppliedAt = DATEADD(HOUR, 7, SYSUTCDATETIME()), RunCount = RunCount + 1, AppliedBy = SUSER_SNAME(), HostName = HOST_NAME()
    WHERE Script = N'2026-12-16_sso-131_stock-don-quyen-mo-coi.sql';
    IF @@ROWCOUNT = 0
        INSERT INTO adm.SchemaVersion (Script, AppVersion, AppliedAt, LastAppliedAt)
        VALUES (N'2026-12-16_sso-131_stock-don-quyen-mo-coi.sql', @AppVersion, DATEADD(HOUR, 7, SYSUTCDATETIME()), DATEADD(HOUR, 7, SYSUTCDATETIME()));
END

/* ── Rollback (KHÔNG tự chạy; chỉ khi dev duyệt; thay <AppId> bằng adm.App.Id của @AppCode). Dọn là xoá dòng — khôi phục bằng MỘT trong hai cách:
   (a) Khôi phục từ bản sao lưu COPY_ONLY chụp ngay trước khi chạy thật (cách chắc nhất; cùng danh sách «SẼ XOÁ» đã in ở bước 1).
   (b) Chạy lại 2026-12-01_sso-106_stock.sql (idempotent: thêm lại Stock/Detail và Stock/Receive với đúng băm, Id mới) rồi cấp lại quyền cho vai trò theo danh sách «SẼ XOÁ quyền đã cấp» đã in ở bước 1:
         INSERT adm.RoleDetail (ActionId, RoleId)
         SELECT a.Id, <RoleId> FROM adm.RoleAction a WHERE a.AppId = <AppId> AND a.ControllerId = N'Stock' AND a.ActionName IN (N'Detail', N'Receive');
       Bản BE hiện tại KHÔNG dùng hai quyền này, nên khôi phục chỉ để đối chiếu / quay lại bản BE cũ.
   Sau đó: DELETE FROM adm.SchemaVersion WHERE Script = N'2026-12-16_sso-131_stock-don-quyen-mo-coi.sql'; ── */
