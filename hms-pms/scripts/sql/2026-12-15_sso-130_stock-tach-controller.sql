/*
   2026-12-15 — sso-130 (PMS): TÁCH controller «Stock» thành 4 mục menu phẳng của nhóm «Kho hàng» (MOD-12 · F-12-01 / F-12-02 / F-12-05, quyết định A-200, Stock #34) của phần mềm PMS (Property Management System) vào danh mục của MÁY CHỦ SSO.
       Dev bỏ «hàng tab chung» của module Kho (tab lồng xấu): mỗi màn thành MỘT mục menu riêng, route phẳng — vì menu lõi sáng mục khi đường dẫn = route HOẶC bắt đầu bằng route + «/», nên mọi route phải phẳng.
       BE tách StockController (10 endpoint chỉ đọc) thành 4 controller, MỖI action MỘT quyền (Index / Detail):
         Stock               (route stock)                 Index                         — M1 Tồn kho (đã có từ sso-106; chỉ đổi thứ tự menu + chữ tên hành động Index)
         StockMovement       (route stock-movement)        Index · Detail                — M2 Sổ biến động + M3 hộp xem một dòng sổ            (MỚI)
         StockReconciliation (route stock-reconciliation)  Index · Detail                — M5 Đối soát kho (dòng kho tự sinh) + M6 hộp chi tiết (MỚI)
         StockIntegrity      (route stock-integrity)       Index                         — M7 Kiểm toàn vẹn kho (M8 dùng dòng đã tải)          (MỚI)
   Nguồn quyền: src/Apps/PMS/_contracts/modules/Stock/api.yaml (root + extraControllers StockMovement · StockReconciliation · StockIntegrity).
   Khuôn: sso-128 (đăng ký) + sso-129 (cấp quyền) + _bmad/custom/templates/sql/sso-register-functions.sql; app.yaml của PMS: permission_registry = sso, sso_code = hms.

   ⛔ CHỈ CHẠY TRÊN CSDL CỦA MÁY CHỦ SSO ĐÃ chạy 2026-10-28_sso-001_app-and-appid.sql, 2026-12-01_sso-106_stock.sql, 2026-12-01_sso-113_stock-count.sql và 2026-12-15_sso-128_stock-receipt.sql.
      KHÔNG chạy trên CSDL của phần mềm PMS (Operational). Từ SQL không biết CSDL có phải của SSO không → BẮT BUỘC đặt @ConfirmDb = đúng tên CSDL SSO, nếu không dừng 52003.
   ⚠ CHẠY TRƯỚC khi triển khai bản BE + FE tách controller (FE mới gọi api/main/StockMovement … nên vai trò chưa có quyền mới sẽ bị chặn 403). Chạy xong KHỞI ĐỘNG LẠI API SSO.

   Nhóm: B (THÊM dòng danh mục + SỬA thứ tự menu + CẤP quyền theo quyền đã có — không đổi lược đồ, không xoá dòng nào, không thu quyền của ai).
   Chạy lặp an toàn: CÓ — mỗi dòng kiểm sự có mặt / giá trị đích trước khi thêm hoặc sửa; lần hai không đổi gì (0 dòng thêm, 0 dòng đổi thứ tự, 0 quyền mới).
   Giao dịch: MỘT giao dịch (XACT_ABORT ON). MẶC ĐỊNH @DryRun = 1: làm hết rồi ROLLBACK, in số dòng sẽ thêm / đổi — duyệt xong đặt 0.

   LÀM GÌ (đúng thứ tự):
     0. Kiểm: bảng mã · đúng CSDL SSO · @ConfirmDb · @AppCode · công thức băm · HashRole lệch / trùng · mã controller trùng nhóm Core · quyền nguồn Stock/Index, Stock/Detail đã đăng ký — sai thì dừng, CHƯA đổi gì.
     1. adm.RoleGroup      vùng gốc «Nghiệp vụ» ▸ nhóm «Kho hàng» — tìm theo (AppId, cha, tên); chưa có thì tạo; có rồi giữ nguyên.
     2. adm.RoleController thêm StockMovement · StockReconciliation · StockIntegrity vào nhóm «Kho hàng» (chưa có (AppId, Id) thì thêm; có rồi giữ nguyên tên / biểu tượng / route).
     3. adm.RoleAction     StockMovement: Index · Detail; StockReconciliation: Index · Detail; StockIntegrity: Index — chưa có (AppId, ControllerId, ActionName) thì thêm.
     4. THỨ TỰ MENU của nhóm «Kho hàng» — LẦN NÀY ĐỔI CÓ CHỦ Ý (khác sso-128, vốn KHÔNG ghi đè thứ tự): bảy mục theo đúng thứ tự dev chốt
          1 Tồn kho (Stock) · 2 Phiếu nhập kho (StockReceipt) · 3 Chuyển kho (StockTransfer) · 4 Kiểm kê (StockCount) · 5 Sổ biến động (StockMovement) · 6 Đối soát kho (StockReconciliation) · 7 Kiểm toàn vẹn kho (StockIntegrity).
        Chỉ sửa cột [Order] của đúng bảy controller này khi chúng nằm trong nhóm «Kho hàng» và [Order] khác giá trị đích (không đổi tên / nhóm / biểu tượng). In giá trị CŨ → MỚI để tra khi cần quay lại.
     5. Chữ hiển thị của controller Stock (nay chỉ còn «Tồn kho»): mô tả mục menu và tên hành động Index («Xem tồn kho, sổ biến động, đối soát … và kiểm toàn vẹn kho») đổi thành «Xem tồn kho» — CHỈ khi còn đúng chữ cũ của sso-106
        (Id / ActionName / HashRole KHÔNG đổi ⇒ quyền đã cấp giữ nguyên).
     6. CẤP quyền SAO CHÉP từ quyền cũ (không cấp cho vai trò chưa có quyền Kho):
          vai trò có Stock/Index  → nhận StockMovement/Index · StockReconciliation/Index · StockIntegrity/Index;
          vai trò có Stock/Detail → nhận StockMovement/Detail · StockReconciliation/Detail.
        Chỉ THÊM dòng adm.RoleDetail(ActionId, RoleId) còn thiếu; không xoá, không đổi dòng nào. Các dòng mồ côi Stock/Receive · Stock/Detail (và Stock/SearchProducts nếu còn) GIỮ NGUYÊN.
     7. Kiểm lại hình dạng cuối: mọi hành động khai có mặt và băm đúng; thứ tự menu đúng; số dòng adm.RoleDetail mới = đúng số cặp (vai trò × quyền nguồn) còn thiếu; mọi dòng adm.RoleDetail cũ vẫn còn (không thu quyền).
     8. Ghi sổ adm.SchemaVersion (ngoài giao dịch, chỉ khi KHÔNG chạy thử).

   SAU KHI CHẠY THẬT: khởi động lại API SSO (nạp lại cache quyền / menu); người dùng đăng nhập lại (hoặc chờ đồng bộ) để nhận quyền mới. PMS nhận qua đồng bộ SSO (chế độ Linked).
   KHÔNG LÀM: không tạo phần mềm, không tạo vai trò, không gán tài khoản / đơn vị, không cấp quyền cho vai trò chưa có quyền Kho, không xoá dòng quyền cũ của controller Stock, không đụng CSDL Operational của PMS.

   MÃ LỖI (THROW): 52001 sai bảng mã · 52002 chạy nhầm CSDL / thiếu script nền · 52003 chưa xác nhận CSDL · 52181 không có phần mềm mã @AppCode · 52182 @AppCode là phần mềm SSO ·
                   52183 công thức băm lệch mã · 52184 dòng đã có nhưng HashRole lệch · 52185 HashRole trùng một cặp khác · 52186 mã controller trùng nhóm Core (AppId = 0) ·
                   52187 kiểm lại cuối: hành động khai báo thiếu / băm sai ·
                   52197 thứ tự menu cuối không đúng bảng đích (controller chưa nằm trong nhóm «Kho hàng» hoặc [Order] lệch) ·
                   52198 quyền nguồn Stock/Index hoặc Stock/Detail chưa đăng ký (chạy sso-106 trước) — không có gì để sao chép ·
                   52199 adm.RoleDetail đổi ngoài dự kiến (số dòng mới ≠ số cặp cần cấp, còn vai trò thiếu quyền mới, hoặc có quyền cũ bị mất).

   Chạy:  sqlcmd -S <máy> -d <CSDL SSO> -E -b -I -f 65001 -i scripts\sql\2026-12-15_sso-130_stock-tach-controller.sql   (chạy ở thư mục repo hms-pms)
          (trước đó SỬA @ConfirmDb = đúng tên CSDL SSO; kiểm trước bằng @DryRun = 1; duyệt xong đặt @DryRun = 0). SAO LƯU CSDL SSO trước khi chạy thật.
   Rollback (KHÔNG tự chạy): khối cuối tệp.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
IF UNICODE(N'ồ') <> 7891 THROW 52001, N'Sai bang ma: chay lai bang sqlcmd -f 65001 -i <file>', 1;
IF OBJECT_ID(N'adm.App', N'U') IS NULL OR OBJECT_ID(N'adm.RoleGroup', N'U') IS NULL OR OBJECT_ID(N'adm.RoleController', N'U') IS NULL OR OBJECT_ID(N'adm.RoleAction', N'U') IS NULL
    OR OBJECT_ID(N'adm.RoleDetail', N'U') IS NULL OR COL_LENGTH(N'adm.RoleGroup', N'AppId') IS NULL OR COL_LENGTH(N'adm.RoleController', N'AppId') IS NULL OR COL_LENGTH(N'adm.RoleAction', N'AppId') IS NULL
    THROW 52002, N'Chạy nhầm CSDL hoặc thiếu script nền: không có adm.App / adm.RoleGroup / adm.RoleController / adm.RoleAction / adm.RoleDetail hoặc cột AppId — script này chỉ chạy trên CSDL SSO ĐÃ chạy 2026-10-28_sso-001_app-and-appid.sql. Không có gì bị đổi.', 1;
IF NOT EXISTS (SELECT 1 FROM adm.App WHERE Id = 1 AND Code = N'sso')
    THROW 52002, N'adm.App chưa có dòng Id = 1, Code = ''sso'' (script sso-001 chưa chạy xong?) — không phải CSDL SSO hợp lệ. Không có gì bị đổi.', 1;

-- ⚠ BẮT BUỘC SỬA: đặt đúng tên CSDL SSO. Để trống / sai tên → dừng, không đổi gì. KHÔNG đặt tên CSDL của phần mềm đứng một mình / liên kết.
DECLARE @ConfirmDb              sysname       = N'';
DECLARE @DryRun                 bit           = 1;                  -- MẶC ĐỊNH 1 = chạy thử (làm hết rồi ROLLBACK, in số dòng sẽ thêm / đổi) · duyệt xong đặt 0 = chạy thật (COMMIT)
DECLARE @AppCode                nvarchar(64)  = N'hms';    -- adm.App.Code của phần mềm cần đăng ký chức năng (= app.yaml sso_code, bất biến). Máy kiểm R84 (RA3) đọc dòng DECLARE này để biết script thuộc phần mềm nào — GIỮ đúng dạng `DECLARE @AppCode nvarchar(64) = N'<mã>'`.
DECLARE @AppVersion             nvarchar(20)  = N'0.1.0'; -- ghi sổ adm.SchemaVersion — sửa theo bản phát hành của dự án
DECLARE @CreatedUser            int           = 0;                  -- Id ghi vào cột CreatedUser / UpdatedUser (0 = hệ thống / script, cùng dòng seed adm.App)

IF @ConfirmDb = N'' OR DB_NAME() <> @ConfirmDb
    THROW 52003, N'CHƯA XÁC NHẬN CSDL: sửa dòng khai báo @ConfirmDb = đúng tên CSDL SSO (đang kết nối CSDL khác hoặc để trống). Script này đăng ký chức năng của một phần mềm — CHỈ dành cho CSDL của máy chủ SSO. Không có gì bị đổi.', 1;

DECLARE @AppId int, @AppType int, @AppActive bit;
SELECT @AppId = Id, @AppType = [Type], @AppActive = IsActive FROM adm.App WHERE Code = @AppCode;
IF @AppId IS NULL
    THROW 52181, N'Không có phần mềm nào mang mã @AppCode trong adm.App — tạo phần mềm ở màn Danh mục phần mềm (hoặc kiểm lại @AppCode) rồi chạy lại. Không có gì bị đổi.', 1;
IF @AppId = 1 OR @AppType = 1
    THROW 52182, N'@AppCode trỏ tới phần mềm máy chủ SSO (Type = Sso) — script này chỉ đăng ký chức năng của phần mềm NGHIỆP VỤ. Không có gì bị đổi.', 1;

-- ═══════════════ KHAI BÁO DỮ LIỆU (chưa đụng CSDL) ═══════════════
-- Nhóm menu: GKey duy nhất trong script; ParentKey NULL = vùng gốc. Nhóm đã có (cùng AppId + cha + tên) thì GIỮ NGUYÊN, không ghi đè Order / Icon / Description.
--   Hàng:  ('KEY', NULL | 'KEYCHA', N'Tên', N'icon', N'Mô tả', thứ tự, 0)      (cột cuối IsSystem: giữ 0 — khuôn này không dùng)
DECLARE @Grp TABLE (GKey varchar(30) COLLATE DATABASE_DEFAULT NOT NULL PRIMARY KEY, ParentKey varchar(30) COLLATE DATABASE_DEFAULT NULL, Name nvarchar(400) COLLATE DATABASE_DEFAULT NOT NULL,
                    Icon nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL, Description nvarchar(1000) COLLATE DATABASE_DEFAULT NOT NULL, [Order] int NOT NULL, IsSystem bit NOT NULL, Id int NULL);
INSERT @Grp (GKey, ParentKey, Name, Icon, Description, [Order], IsSystem) VALUES
    -- A-140 C1: cấu trúc hai vùng của sso-096 / _contracts/_plan/menu.md — tên vùng / nhóm KHỚP CHÍNH XÁC sso-096, tìm theo AppId + cha + tên.
    ('NV', NULL, N'Nghiệp vụ', N'work', N'Vùng gốc: công việc hằng ngày của khách sạn (lễ tân, thu ngân, kho hàng, khai báo lưu trú, đóng ngày)', 1, 0),
    ('KH', 'NV', N'Kho hàng', N'inventory', N'Nhóm: kho hàng — tồn kho, sổ biến động, nhập kho, chuyển kho, kiểm kê (MOD-12)', 3, 0);

-- Controller (mục menu): Id = RoleController.Id = tên controller; RouterLink = route FE (rỗng nếu không có trang web).
--   Hàng:  (N'Controller', 'KEYNHOM', N'Tên menu', N'Mô tả', thứ tự, N'icon', N'route-fe', 0, 1)
--   Giá trị CUỐI = IsShow: 1 = hiện ở menu SSO (thường); 0 = controller ẨN. Ba mục này là màn riêng ⇒ 1.
--   Biểu tượng theo dev duyệt: receipt_long (Sổ biến động) · fact_check (Đối soát kho) · rule (Kiểm toàn vẹn kho). LƯU Ý: StockCount (sso-113) cũng đang dùng fact_check — hai mục cùng biểu tượng; muốn khác thì sửa icon ở màn Danh mục chức năng của SSO, không cần sửa script.
DECLARE @Ctl TABLE (Id nvarchar(450) COLLATE DATABASE_DEFAULT NOT NULL PRIMARY KEY, GKey varchar(30) COLLATE DATABASE_DEFAULT NOT NULL, Name nvarchar(200) COLLATE DATABASE_DEFAULT NOT NULL,
                    Description nvarchar(1000) COLLATE DATABASE_DEFAULT NOT NULL, [Order] int NOT NULL, Icon nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL, RouterLink nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL, IsSystem bit NOT NULL, IsShow bit NOT NULL DEFAULT 1);
INSERT @Ctl (Id, GKey, Name, Description, [Order], Icon, RouterLink, IsSystem, IsShow) VALUES
    (N'StockMovement', 'KH', N'Sổ biến động', N'Sổ biến động kho (chỉ đọc): mọi dòng nhập · xuất · chuyển · kiểm kê của khách sạn, lọc theo kho / sản phẩm / loại / ngày; xem chi tiết một dòng sổ', 5, N'receipt_long', N'stock-movement', 0, 1),
    (N'StockReconciliation', 'KH', N'Đối soát kho', N'Đối soát kho (chỉ đọc): các dòng kho tự sinh từ phòng / dịch vụ / bán hàng đối chiếu với giao dịch gốc; xem chi tiết một dòng', 6, N'fact_check', N'stock-reconciliation', 0, 1),
    (N'StockIntegrity', 'KH', N'Kiểm toàn vẹn kho', N'Kiểm toàn vẹn kho (chỉ đọc): liệt kê các điểm vướng của sổ kho so với tồn, dòng tự sinh và ngày chưa đóng để người quản lý xử lý', 7, N'rule', N'stock-integrity', 0, 1);

-- Hành động: (ControllerId, ActionName, Tên hiển thị, Thứ tự, IsShow). HashRole là cột TÍNH: MD5 của chữ thường "controller/action", băm ASCII (varchar, KHÔNG nvarchar/UTF-16) = UtilityFunction.Md5Hash của mã.
-- MỘT nơi duy nhất tính băm: bước kiểm mẫu, kiểm trùng, thêm dòng và kiểm lại cuối đều dùng cột này.
DECLARE @Act TABLE (ControllerId nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL, ActionName nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL, Name nvarchar(200) COLLATE DATABASE_DEFAULT NOT NULL,
                    [Order] int NOT NULL, IsShow bit NOT NULL,
                    HashRole AS LOWER(CONVERT(varchar(32), HASHBYTES('MD5', CONVERT(varchar(600), LOWER(ControllerId + N'/' + ActionName))), 2)),
                    PRIMARY KEY (ControllerId, ActionName));
INSERT @Act (ControllerId, ActionName, Name, [Order], IsShow) VALUES
    -- StockMovement  (api.yaml extraControllers: SearchPaged · Count · GetFilterOptions · GetFormContext ⇒ Index · GetById ⇒ Detail)
    (N'StockMovement', N'Index', N'Xem sổ biến động kho', 1, 1),
    (N'StockMovement', N'Detail', N'Xem một dòng sổ biến động kho', 2, 1),
    -- StockReconciliation  (SearchPaged · GetFilterOptions · GetFormContext ⇒ Index · GetById ⇒ Detail)
    (N'StockReconciliation', N'Index', N'Xem đối soát kho', 1, 1),
    (N'StockReconciliation', N'Detail', N'Xem chi tiết một dòng kho tự sinh', 2, 1),
    -- StockIntegrity  (SearchPaged · GetFormContext ⇒ Index)
    (N'StockIntegrity', N'Index', N'Xem kiểm toàn vẹn kho', 1, 1);

-- Thứ tự menu đích của nhóm «Kho hàng» (bảy mục; dev chốt 2026-12-15, A-200). Chỉ sửa [Order] của đúng bảy controller này.
DECLARE @Ord TABLE (Id nvarchar(450) COLLATE DATABASE_DEFAULT NOT NULL PRIMARY KEY, [Order] int NOT NULL);
INSERT @Ord (Id, [Order]) VALUES
    (N'Stock', 1), (N'StockReceipt', 2), (N'StockTransfer', 3), (N'StockCount', 4), (N'StockMovement', 5), (N'StockReconciliation', 6), (N'StockIntegrity', 7);

-- Sao chép quyền: vai trò có (nguồn) thì nhận (đích). Chỉ vai trò ĐÃ có quyền nguồn — vai trò không có quyền Kho không được cấp gì.
DECLARE @Copy TABLE (SrcController nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL, SrcAction nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL,
                     DstController nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL, DstAction nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL, PRIMARY KEY (SrcController, SrcAction, DstController, DstAction));
INSERT @Copy (SrcController, SrcAction, DstController, DstAction) VALUES
    (N'Stock', N'Index',  N'StockMovement',       N'Index'),
    (N'Stock', N'Index',  N'StockReconciliation', N'Index'),
    (N'Stock', N'Index',  N'StockIntegrity',      N'Index'),
    (N'Stock', N'Detail', N'StockMovement',       N'Detail'),
    (N'Stock', N'Detail', N'StockReconciliation', N'Detail');

DECLARE @NCtl int = (SELECT COUNT(*) FROM @Ctl);
DECLARE @NAct int = (SELECT COUNT(*) FROM @Act a WHERE EXISTS (SELECT 1 FROM @Ctl c WHERE c.Id = a.ControllerId));

-- ═══════════════ 0. KIỂM TRƯỚC KHI ĐỔI ═══════════════
-- 0a. Công thức băm khớp mã: ba cặp mẫu cố định đối chiếu hằng số tính NGOÀI SQL (Node: MD5 của chữ thường "controller/action"; VmsAppPermissions.Hash("Login") của mã C# cho cùng giá trị).
--     Tính trực tiếp từ chuỗi mẫu bằng CÙNG công thức của cột tính @Act.HashRole — không phụ thuộc dữ liệu của script này.
DECLARE @HashOk int;
SELECT @HashOk = COUNT(*) FROM (VALUES
        (N'VmsApp',        N'Login', '7ad9b309fdfd07521ad0f29a632b438c'),
        (N'PlaceNational', N'Live',  '715a3ce49dff33ccd17307a74dcbe4e4'),
        (N'SystemConfig',  N'Index', '17bacab3b66e09a222171b0dc9cbf87b')) p (c, a, h)
    WHERE LOWER(CONVERT(varchar(32), HASHBYTES('MD5', CONVERT(varchar(600), LOWER(p.c + N'/' + p.a))), 2)) = p.h;
IF @HashOk <> 3
    THROW 52183, N'Công thức băm HashRole trong script KHÔNG khớp băm mã tính (ba cặp mẫu VmsApp/Login · PlaceNational/Live · SystemConfig/Index) — sai bảng mã hoặc công thức bị sửa. Không có gì bị đổi.', 1;

-- 0b. Dòng đã có cùng (controller, action) nhưng HashRole khác → bộ lọc quyền sẽ không bao giờ khớp: dừng, in danh sách, KHÔNG tự sửa.
IF EXISTS (SELECT 1 FROM @Act a JOIN @Ctl s ON s.Id = a.ControllerId
           JOIN adm.RoleAction x ON x.AppId = @AppId AND x.ControllerId = a.ControllerId AND x.ActionName = a.ActionName WHERE ISNULL(x.HashRole, N'') <> a.HashRole COLLATE DATABASE_DEFAULT)
BEGIN
    SELECT N'HashRole lệch công thức MD5(chữ thường controller/action)' AS CanhBao, x.Id, x.ControllerId, x.ActionName, x.HashRole AS HashDangCo, a.HashRole AS HashKyVong
    FROM @Act a JOIN @Ctl s ON s.Id = a.ControllerId JOIN adm.RoleAction x ON x.AppId = @AppId AND x.ControllerId = a.ControllerId AND x.ActionName = a.ActionName
    WHERE ISNULL(x.HashRole, N'') <> a.HashRole COLLATE DATABASE_DEFAULT;
    THROW 52184, N'Có dòng adm.RoleAction đã tồn tại nhưng HashRole khác công thức MD5(chữ thường "controller/action") (xem danh sách vừa in) — sửa tay rồi chạy lại. Không có gì bị đổi.', 1;
END

-- 0c. HashRole của dòng sắp thêm trùng một cặp KHÁC đã có trong cùng phần mềm (chỉ mục duy nhất (AppId, HashRole)).
IF EXISTS (SELECT 1 FROM @Act a JOIN @Ctl s ON s.Id = a.ControllerId
           JOIN adm.RoleAction x ON x.AppId = @AppId AND x.HashRole = a.HashRole COLLATE DATABASE_DEFAULT AND (x.ControllerId <> a.ControllerId OR x.ActionName <> a.ActionName))
BEGIN
    SELECT N'HashRole trùng một cặp khác' AS CanhBao, x.Id, x.ControllerId AS DangCo_Controller, x.ActionName AS DangCo_Action, a.ControllerId AS Moi_Controller, a.ActionName AS Moi_Action
    FROM @Act a JOIN @Ctl s ON s.Id = a.ControllerId JOIN adm.RoleAction x ON x.AppId = @AppId AND x.HashRole = a.HashRole COLLATE DATABASE_DEFAULT AND (x.ControllerId <> a.ControllerId OR x.ActionName <> a.ActionName);
    THROW 52185, N'HashRole của một hành động sắp thêm trùng một cặp (controller, action) khác đã có trong cùng phần mềm (xem danh sách vừa in). Không có gì bị đổi.', 1;
END

-- 0d. Mã riêng của phần mềm KHÔNG được trùng mã nhóm Core (AppId = 0) — thiết kế mục 6 (cùng luật sso-012: 52010).
IF EXISTS (SELECT 1 FROM adm.RoleController c JOIN @Ctl s ON s.Id = c.Id COLLATE DATABASE_DEFAULT WHERE c.AppId = 0)
    THROW 52186, N'Nhóm Core (AppId = 0) đã có controller cùng mã với một chức năng sắp đăng ký — mã riêng của phần mềm không được trùng mã nhóm Core. Không có gì bị đổi.', 1;

-- 0e. Quyền nguồn của việc sao chép phải đã đăng ký (sso-106: Stock/Index · Stock/Detail) — thiếu thì không có gì để sao chép, dừng.
IF EXISTS (SELECT 1 FROM (SELECT DISTINCT SrcController, SrcAction FROM @Copy) s
           WHERE NOT EXISTS (SELECT 1 FROM adm.RoleAction a WHERE a.AppId = @AppId AND a.ControllerId = s.SrcController COLLATE DATABASE_DEFAULT AND a.ActionName = s.SrcAction COLLATE DATABASE_DEFAULT))
    THROW 52198, N'Quyền nguồn Stock/Index hoặc Stock/Detail chưa đăng ký trong adm.RoleAction của phần mềm (chạy 2026-12-01_sso-106_stock.sql trước) — không có gì để sao chép. Không có gì bị đổi.', 1;

DECLARE @Now datetime2 = DATEADD(HOUR, 7, SYSUTCDATETIME());   -- giờ Việt Nam (cùng quy ước các script khác)
DECLARE @n int, @nGrp int = 0, @nCtlAdded int = 0, @nActAdded int = 0, @nOrder int = 0, @nOrderSkip int = 0, @nRename int = 0, @nNeed int = 0, @nGranted int = 0;
DECLARE @DetailBefore int, @DetailAfter int, @OldBefore int, @OldAfter int, @KhoGroupId int;
PRINT N'CSDL: ' + DB_NAME() + CASE WHEN @DryRun = 1 THEN N'  [CHẠY THỬ — sẽ ROLLBACK]' ELSE N'  [CHẠY THẬT]' END;
PRINT N'Phần mềm: ' + @AppCode + N' (adm.App.Id = ' + CAST(@AppId AS nvarchar(20)) + CASE WHEN @AppActive = 0 THEN N', ĐANG TẮT' ELSE N'' END + N') · phạm vi: ' + CAST(@NCtl AS nvarchar(20)) + N' controller mới, ' + CAST(@NAct AS nvarchar(20)) + N' hành động mới';

-- Số dòng adm.RoleDetail trước khi đổi; «cũ» = các dòng KHÔNG trỏ tới hành động đích của script này (phải giữ nguyên 100 % sau khi chạy).
SELECT @DetailBefore = COUNT(*) FROM adm.RoleDetail;
SELECT @OldBefore = COUNT(*) FROM adm.RoleDetail d
WHERE NOT EXISTS (SELECT 1 FROM adm.RoleAction a JOIN @Act s ON s.ControllerId = a.ControllerId COLLATE DATABASE_DEFAULT AND s.ActionName = a.ActionName COLLATE DATABASE_DEFAULT
                  WHERE a.AppId = @AppId AND a.Id = d.ActionId);

BEGIN TRAN;

-- ═══════════════ 1. Nhóm menu ═══════════════
-- 1a. Vùng gốc (ParentId = 0): tìm theo (AppId, tên); chưa có thì tạo; ghi lại Id.
INSERT adm.RoleGroup (Name, Icon, Description, [Order], IsShow, ParentId, AppId, CreatedDate, CreatedUser)
SELECT g.Name, g.Icon, g.Description, g.[Order], 1, 0, @AppId, @Now, @CreatedUser
FROM @Grp g
WHERE g.ParentKey IS NULL
  AND NOT EXISTS (SELECT 1 FROM adm.RoleGroup x WHERE x.AppId = @AppId AND x.ParentId = 0 AND x.Name = g.Name COLLATE DATABASE_DEFAULT);
SET @n = @@ROWCOUNT; SET @nGrp += @n;
UPDATE g SET g.Id = (SELECT MIN(x.Id) FROM adm.RoleGroup x WHERE x.AppId = @AppId AND x.ParentId = 0 AND x.Name = g.Name COLLATE DATABASE_DEFAULT)
FROM @Grp g WHERE g.ParentKey IS NULL;
-- 1b. Nhóm con: cha đã có Id (bước 1a); tìm theo (AppId, cha, tên); chưa có thì tạo.
INSERT adm.RoleGroup (Name, Icon, Description, [Order], IsShow, ParentId, AppId, CreatedDate, CreatedUser)
SELECT g.Name, g.Icon, g.Description, g.[Order], 1, p.Id, @AppId, @Now, @CreatedUser
FROM @Grp g JOIN @Grp p ON p.GKey = g.ParentKey
WHERE g.ParentKey IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM adm.RoleGroup x WHERE x.AppId = @AppId AND x.ParentId = p.Id AND x.Name = g.Name COLLATE DATABASE_DEFAULT);
SET @n = @@ROWCOUNT; SET @nGrp += @n;
UPDATE g SET g.Id = (SELECT MIN(x.Id) FROM adm.RoleGroup x WHERE x.AppId = @AppId AND x.ParentId = p.Id AND x.Name = g.Name COLLATE DATABASE_DEFAULT)
FROM @Grp g JOIN @Grp p ON p.GKey = g.ParentKey WHERE g.ParentKey IS NOT NULL;
SELECT @KhoGroupId = Id FROM @Grp WHERE GKey = 'KH';
PRINT N'1. adm.RoleGroup: thêm ' + CAST(@nGrp AS nvarchar(20)) + N' nhóm (nhóm đã có thì giữ nguyên tên / thứ tự / biểu tượng); nhóm «Kho hàng» Id = ' + ISNULL(CAST(@KhoGroupId AS nvarchar(20)), N'?');

-- ═══════════════ 2. Controller ═══════════════
INSERT adm.RoleController (Id, AppId, GroupId, Name, Description, [Order], IsShow, Href, Icon, RouterLink, CreatedUser, CreatedDate)
SELECT c.Id, @AppId, g.Id, c.Name, c.Description, c.[Order], c.IsShow, N'', c.Icon, c.RouterLink, @CreatedUser, @Now
FROM @Ctl c JOIN @Grp g ON g.GKey = c.GKey
WHERE g.Id IS NOT NULL AND NOT EXISTS (SELECT 1 FROM adm.RoleController x WHERE x.AppId = @AppId AND x.Id = c.Id COLLATE DATABASE_DEFAULT);
SET @nCtlAdded = @@ROWCOUNT;
PRINT N'2. adm.RoleController: thêm ' + CAST(@nCtlAdded AS nvarchar(20)) + N' / ' + CAST(@NCtl AS nvarchar(20)) + N' controller (đã có thì giữ nguyên tên / nhóm / biểu tượng / route)';

-- ═══════════════ 3. Hành động ═══════════════
IF @DryRun = 1
    SELECT CAST(N'SẼ THÊM hành động' AS nvarchar(20)) AS ChuThich, CAST(a.ControllerId AS nvarchar(24)) AS ControllerId, CAST(a.ActionName AS nvarchar(24)) AS ActionName, a.HashRole
    FROM @Act a JOIN @Ctl s ON s.Id = a.ControllerId
    WHERE NOT EXISTS (SELECT 1 FROM adm.RoleAction x WHERE x.AppId = @AppId AND x.ControllerId = a.ControllerId COLLATE DATABASE_DEFAULT AND x.ActionName = a.ActionName COLLATE DATABASE_DEFAULT)
    ORDER BY a.ControllerId, a.[Order];
INSERT adm.RoleAction (ControllerId, AppId, Name, ActionName, Description, [Order], IsShow, HashRole)
SELECT a.ControllerId, @AppId, a.Name, a.ActionName, N'', a.[Order], a.IsShow, a.HashRole
FROM @Act a JOIN @Ctl s ON s.Id = a.ControllerId
WHERE EXISTS (SELECT 1 FROM adm.RoleController c WHERE c.AppId = @AppId AND c.Id = a.ControllerId COLLATE DATABASE_DEFAULT)
  AND NOT EXISTS (SELECT 1 FROM adm.RoleAction x WHERE x.AppId = @AppId AND x.ControllerId = a.ControllerId COLLATE DATABASE_DEFAULT AND x.ActionName = a.ActionName COLLATE DATABASE_DEFAULT);
SET @nActAdded = @@ROWCOUNT;
PRINT N'3. adm.RoleAction: thêm ' + CAST(@nActAdded AS nvarchar(20)) + N' / ' + CAST(@NAct AS nvarchar(20)) + N' hành động (đã có thì giữ nguyên)';

-- ═══════════════ 4. Thứ tự menu của nhóm «Kho hàng» (đổi CÓ CHỦ Ý) ═══════════════
-- Chỉ bảy controller của bảng @Ord, chỉ khi đang nằm trong nhóm «Kho hàng» và [Order] khác đích. Không đổi tên / nhóm / biểu tượng / route.
SELECT CAST(N'ĐỔI THỨ TỰ MENU' AS nvarchar(20)) AS ChuThich, CAST(c.Id AS nvarchar(24)) AS ControllerId, c.[Order] AS OrderCu, o.[Order] AS OrderMoi
FROM adm.RoleController c JOIN @Ord o ON o.Id = c.Id COLLATE DATABASE_DEFAULT
WHERE c.AppId = @AppId AND c.GroupId = @KhoGroupId AND c.[Order] <> o.[Order]
ORDER BY o.[Order];
UPDATE c SET c.[Order] = o.[Order], c.UpdatedDate = @Now, c.UpdatedUser = @CreatedUser
FROM adm.RoleController c JOIN @Ord o ON o.Id = c.Id COLLATE DATABASE_DEFAULT
WHERE c.AppId = @AppId AND c.GroupId = @KhoGroupId AND c.[Order] <> o.[Order];
SET @nOrder = @@ROWCOUNT;
-- Controller của bảng đích nhưng KHÔNG nằm trong nhóm «Kho hàng» (hoặc chưa đăng ký): bỏ qua, chỉ báo — không tự chuyển nhóm.
SELECT @nOrderSkip = COUNT(*) FROM @Ord o
WHERE NOT EXISTS (SELECT 1 FROM adm.RoleController c WHERE c.AppId = @AppId AND c.Id = o.Id COLLATE DATABASE_DEFAULT AND c.GroupId = @KhoGroupId);
PRINT N'4. Thứ tự menu nhóm «Kho hàng»: đổi ' + CAST(@nOrder AS nvarchar(20)) + N' controller; bỏ qua ' + CAST(@nOrderSkip AS nvarchar(20)) + N' (chưa đăng ký hoặc nằm ngoài nhóm «Kho hàng»)';

-- ═══════════════ 5. Chữ hiển thị của controller Stock (tên hành động Index + mô tả mục menu) ═══════════════
-- Chỉ khi còn đúng chữ cũ của sso-106 (nói cả sổ biến động / đối soát / toàn vẹn — nay đã tách sang controller khác). Id / ActionName / HashRole KHÔNG đổi.
UPDATE a SET a.Name = N'Xem tồn kho'
FROM adm.RoleAction a
WHERE a.AppId = @AppId AND a.ControllerId = N'Stock' AND a.ActionName = N'Index'
  AND a.Name = N'Xem tồn kho, sổ biến động, đối soát dòng kho tự sinh và kiểm toàn vẹn kho';
SET @nRename = @@ROWCOUNT;
UPDATE c SET c.Description = N'Xem tồn kho theo sản phẩm và theo kho (chỉ đọc): tồn tại một ngày bất kỳ, tình trạng so với ngưỡng; nhập kho, chuyển kho, sổ biến động, đối soát và kiểm toàn vẹn là các mục menu riêng'
FROM adm.RoleController c
WHERE c.AppId = @AppId AND c.Id = N'Stock'
  AND c.Description = N'Xem tồn kho theo sản phẩm và theo kho, sổ biến động kho, nhập kho, đối soát dòng kho tự sinh khi bán sản phẩm và kiểm toàn vẹn kho';
SET @nRename += @@ROWCOUNT;   -- @@ROWCOUNT của câu UPDATE ngay trên (SET đầu dòng đọc nó trước khi đổi)
PRINT N'5. Chữ hiển thị của Stock (tên hành động Index + mô tả mục menu): đổi ' + CAST(@nRename AS nvarchar(20)) + N' dòng (đã đổi hoặc dev tự sửa thì giữ nguyên)';

-- ═══════════════ 6. Cấp quyền SAO CHÉP từ quyền cũ ═══════════════
-- Cặp (vai trò × hành động đích) còn thiếu = vai trò đang có hành động NGUỒN mà chưa có hành động ĐÍCH.
DECLARE @Need TABLE (RoleId int NOT NULL, ActionId int NOT NULL, SrcKey nvarchar(220) COLLATE DATABASE_DEFAULT NOT NULL, DstKey nvarchar(220) COLLATE DATABASE_DEFAULT NOT NULL, PRIMARY KEY (RoleId, ActionId));
INSERT @Need (RoleId, ActionId, SrcKey, DstKey)
SELECT d.RoleId, dst.Id, MIN(k.SrcController + N'/' + k.SrcAction), MIN(k.DstController + N'/' + k.DstAction)
FROM @Copy k
JOIN adm.RoleAction src ON src.AppId = @AppId AND src.ControllerId = k.SrcController COLLATE DATABASE_DEFAULT AND src.ActionName = k.SrcAction COLLATE DATABASE_DEFAULT
JOIN adm.RoleDetail d   ON d.ActionId = src.Id
JOIN adm.RoleAction dst ON dst.AppId = @AppId AND dst.ControllerId = k.DstController COLLATE DATABASE_DEFAULT AND dst.ActionName = k.DstAction COLLATE DATABASE_DEFAULT
WHERE NOT EXISTS (SELECT 1 FROM adm.RoleDetail x WHERE x.RoleId = d.RoleId AND x.ActionId = dst.Id)
GROUP BY d.RoleId, dst.Id;
SELECT @nNeed = COUNT(*) FROM @Need;

IF @DryRun = 1
    SELECT CAST(N'SẼ CẤP quyền' AS nvarchar(20)) AS ChuThich, n.DstKey AS HanhDong, COUNT(*) AS SoVaiTro
    FROM @Need n GROUP BY n.DstKey ORDER BY n.DstKey;

INSERT adm.RoleDetail (ActionId, RoleId)
SELECT n.ActionId, n.RoleId FROM @Need n;
SET @nGranted = @@ROWCOUNT;
PRINT N'6. adm.RoleDetail: cấp thêm ' + CAST(@nGranted AS nvarchar(20)) + N' dòng (dự kiến ' + CAST(@nNeed AS nvarchar(20)) + N') — chỉ cho vai trò ĐÃ có Stock/Index hoặc Stock/Detail';

-- ═══════════════ 7. Kiểm lại hình dạng cuối ═══════════════
-- 7a. Hành động khai báo đủ và băm đúng.
SELECT @n = COUNT(*) FROM @Act a JOIN @Ctl s ON s.Id = a.ControllerId
WHERE NOT EXISTS (SELECT 1 FROM adm.RoleAction x WHERE x.AppId = @AppId AND x.ControllerId = a.ControllerId COLLATE DATABASE_DEFAULT AND x.ActionName = a.ActionName COLLATE DATABASE_DEFAULT AND x.HashRole = a.HashRole COLLATE DATABASE_DEFAULT);
IF @n > 0
    THROW 52187, N'Kiểm lại cuối: còn hành động khai báo thiếu hoặc HashRole sai sau khi thêm (controller chưa tạo được? nhóm menu thiếu?). Đã ROLLBACK, không có gì bị đổi.', 1;
-- 7b. Thứ tự menu: mọi controller của bảng đích đang nằm trong nhóm «Kho hàng» phải đúng [Order] đích.
IF EXISTS (SELECT 1 FROM adm.RoleController c JOIN @Ord o ON o.Id = c.Id COLLATE DATABASE_DEFAULT WHERE c.AppId = @AppId AND c.GroupId = @KhoGroupId AND c.[Order] <> o.[Order])
   OR EXISTS (SELECT 1 FROM @Ctl s WHERE NOT EXISTS (SELECT 1 FROM adm.RoleController c WHERE c.AppId = @AppId AND c.Id = s.Id COLLATE DATABASE_DEFAULT AND c.GroupId = @KhoGroupId))
    THROW 52197, N'Kiểm lại cuối: thứ tự menu nhóm «Kho hàng» chưa đúng bảng đích, hoặc một controller mới chưa nằm trong nhóm «Kho hàng». Đã ROLLBACK, không có gì bị đổi.', 1;
-- 7c. Quyền: không còn vai trò thiếu quyền mới; số dòng mới = đúng số cặp cần cấp; mọi dòng cũ còn nguyên (không thu quyền).
SELECT @DetailAfter = COUNT(*) FROM adm.RoleDetail;
SELECT @OldAfter = COUNT(*) FROM adm.RoleDetail d
WHERE NOT EXISTS (SELECT 1 FROM adm.RoleAction a JOIN @Act s ON s.ControllerId = a.ControllerId COLLATE DATABASE_DEFAULT AND s.ActionName = a.ActionName COLLATE DATABASE_DEFAULT
                  WHERE a.AppId = @AppId AND a.Id = d.ActionId);
IF EXISTS (SELECT 1 FROM @Copy k
           JOIN adm.RoleAction src ON src.AppId = @AppId AND src.ControllerId = k.SrcController COLLATE DATABASE_DEFAULT AND src.ActionName = k.SrcAction COLLATE DATABASE_DEFAULT
           JOIN adm.RoleDetail d   ON d.ActionId = src.Id
           JOIN adm.RoleAction dst ON dst.AppId = @AppId AND dst.ControllerId = k.DstController COLLATE DATABASE_DEFAULT AND dst.ActionName = k.DstAction COLLATE DATABASE_DEFAULT
           WHERE NOT EXISTS (SELECT 1 FROM adm.RoleDetail x WHERE x.RoleId = d.RoleId AND x.ActionId = dst.Id))
   OR @nGranted <> @nNeed OR @DetailAfter <> @DetailBefore + @nNeed OR @OldAfter <> @OldBefore
    THROW 52199, N'Kiểm lại cuối: adm.RoleDetail đổi ngoài dự kiến (số dòng mới khác số cặp cần cấp, còn vai trò thiếu quyền mới, hoặc có quyền cũ bị mất). Đã ROLLBACK, không có gì bị đổi.', 1;
PRINT N'7. Kiểm lại: đủ ' + CAST(@NAct AS nvarchar(20)) + N' hành động, băm đúng; thứ tự menu đúng; adm.RoleDetail ' + CAST(@DetailBefore AS nvarchar(20)) + N' → ' + CAST(@DetailAfter AS nvarchar(20)) + N' (+' + CAST(@nNeed AS nvarchar(20)) + N' đúng số cặp cần cấp); ' + CAST(@OldAfter AS nvarchar(20)) + N' dòng quyền cũ còn nguyên — KHÔNG thu quyền của ai.';

-- Bảng nhìn nhanh: mỗi controller Kho hàng, thứ tự, route, số vai trò có Index (để dev đối chiếu với màn Vai trò).
SELECT CAST(c.[Order] AS int) AS ThuTu, CAST(c.Id AS nvarchar(24)) AS ControllerId, CAST(c.Name AS nvarchar(30)) AS TenMenu, c.RouterLink,
       (SELECT COUNT(DISTINCT d.RoleId) FROM adm.RoleAction a JOIN adm.RoleDetail d ON d.ActionId = a.Id WHERE a.AppId = @AppId AND a.ControllerId = c.Id AND a.ActionName = N'Index') AS SoVaiTroCoIndex
FROM adm.RoleController c
WHERE c.AppId = @AppId AND c.GroupId = @KhoGroupId
ORDER BY c.[Order], c.Id;

PRINT N'TỔNG: nhóm +' + CAST(@nGrp AS nvarchar(20)) + N' · controller +' + CAST(@nCtlAdded AS nvarchar(20)) + N' · hành động +' + CAST(@nActAdded AS nvarchar(20)) + N' · đổi thứ tự menu ' + CAST(@nOrder AS nvarchar(20))
    + N' · đổi chữ hành động ' + CAST(@nRename AS nvarchar(20)) + N' · cấp quyền +' + CAST(@nGranted AS nvarchar(20)) + N' · thu quyền 0';

IF @DryRun = 1
BEGIN
    ROLLBACK TRAN;
    PRINT N'>>> CHẠY THỬ (@DryRun = 1): đã ROLLBACK, CSDL KHÔNG đổi. Duyệt các dòng trên rồi đặt @DryRun = 0 để chạy thật.';
END
ELSE
BEGIN
    COMMIT TRAN;
    PRINT N'>>> ĐÃ CHẠY THẬT (COMMIT): đã tách controller Kho của phần mềm ' + @AppCode + N'. Khởi động lại API SSO để nạp lại quyền / menu; người dùng đăng nhập lại để nhận quyền mới.';
END

-- ── Ghi sổ (README mục 7) — NGOÀI giao dịch; chỉ khi chạy thật; thời gian = giờ Việt Nam ──
IF @DryRun = 0 AND OBJECT_ID(N'adm.SchemaVersion', N'U') IS NOT NULL
BEGIN
    UPDATE adm.SchemaVersion SET LastAppliedAt = DATEADD(HOUR, 7, SYSUTCDATETIME()), RunCount = RunCount + 1, AppliedBy = SUSER_SNAME(), HostName = HOST_NAME()
    WHERE Script = N'2026-12-15_sso-130_stock-tach-controller.sql';
    IF @@ROWCOUNT = 0
        INSERT INTO adm.SchemaVersion (Script, AppVersion, AppliedAt, LastAppliedAt)
        VALUES (N'2026-12-15_sso-130_stock-tach-controller.sql', @AppVersion, DATEADD(HOUR, 7, SYSUTCDATETIME()), DATEADD(HOUR, 7, SYSUTCDATETIME()));
END

/* ── Rollback (KHÔNG tự chạy; chỉ khi dev duyệt; thay <AppId> bằng adm.App.Id của @AppCode). Khôi phục về trước sso-130 — chạy cùng lúc với bản BE + FE cũ (controller Stock đủ 10 endpoint ở api/main/Stock) ──
   BEGIN TRAN;
     -- 1. Thu các quyền mới (chỉ quyền của ba controller mới; các quyền của controller Stock chưa hề bị đổi nên vai trò vẫn đủ quyền cũ):
     DELETE d FROM adm.RoleDetail d JOIN adm.RoleAction a ON a.Id = d.ActionId
       WHERE a.AppId = <AppId> AND a.ControllerId IN (N'StockMovement', N'StockReconciliation', N'StockIntegrity');
     DELETE FROM adm.RoleAction     WHERE AppId = <AppId> AND ControllerId IN (N'StockMovement', N'StockReconciliation', N'StockIntegrity');
     DELETE FROM adm.RoleController WHERE AppId = <AppId> AND Id IN (N'StockMovement', N'StockReconciliation', N'StockIntegrity');
     -- 2. Thứ tự menu: đặt lại [Order] theo cột OrderCu mà bước 4 đã in (bốn controller cũ Stock · StockReceipt · StockTransfer · StockCount), ví dụ:
     --    UPDATE adm.RoleController SET [Order] = <OrderCu> WHERE AppId = <AppId> AND Id = N'<Controller>';
     -- 3. Chữ hiển thị (nếu muốn quay lại chữ cũ của sso-106):
     UPDATE adm.RoleAction SET Name = N'Xem tồn kho, sổ biến động, đối soát dòng kho tự sinh và kiểm toàn vẹn kho' WHERE AppId = <AppId> AND ControllerId = N'Stock' AND ActionName = N'Index';
     UPDATE adm.RoleController SET Description = N'Xem tồn kho theo sản phẩm và theo kho, sổ biến động kho, nhập kho, đối soát dòng kho tự sinh khi bán sản phẩm và kiểm toàn vẹn kho' WHERE AppId = <AppId> AND Id = N'Stock';
     DELETE FROM adm.SchemaVersion  WHERE Script = N'2026-12-15_sso-130_stock-tach-controller.sql';
   COMMIT TRAN;   -- nhóm menu «Kho hàng» giữ lại (dùng chung với các chức năng khác của phần mềm) */
