/*
   Sửa 2026-12-03 (A-145, dev chốt sau review toàn bộ danh mục): BỎ quyền Service/Detail thừa — không endpoint nào của ServiceController dùng (api.yaml chỉ Index · Edit · Delete · Export · ChangePricing). Service nay khai 5 hành động; HotelServiceBinding giữ 3 (đã bỏ Detail từ A-142).
       Script KHÔNG xoá dòng adm.RoleAction đã có (khuôn chỉ THÊM): gỡ Detail (Service và HotelServiceBinding) trên CSDL SSO đã chạy bản cũ — khối «A-145 — gỡ Detail thừa» cuối tệp (KHÔNG tự chạy; điều phối chạy).
   Sửa 2026-12-01 (A-140 C1): khai nhóm theo cấu trúc hai vùng sso-096 — chạy lặp sau sso-096 không tạo nhóm gốc thừa.
       Menu nay: Service → «Thiết lập» ▸ «Dịch vụ và sản phẩm» · HotelServiceBinding → «Thiết lập» ▸ «Dịch vụ và sản phẩm». Tên vùng gốc cũ «Cấu hình khách sạn» ở mục «Menu» bên dưới là lịch sử, KHÔNG còn khai trong @Grp.
   2026-11-22 — sso-072 (PMS): ĐĂNG KÝ HAI CHỨC NĂNG «Dịch vụ» (Service — MOD-02 · F-02-10, module #15) và «Gán dịch vụ cấu hình» (HotelServiceBinding — MOD-02 · F-02-12, module anh em) của phần mềm PMS (Property Management System) vào danh mục của MÁY CHỦ SSO, ĐÚNG phần mềm (AppId của @AppCode = hms).
       Service — danh mục dịch vụ CỤ THỂ của một khách sạn (Revenue / Payment): danh sách / tìm / đếm theo trạng thái / đếm tham chiếu · thêm · sửa · ĐỔI GIÁ, THUẾ, PHÍ (quyền riêng ChangePricing, kể cả đổi thuế / phí hàng loạt) · xoá thật khi không còn tham chiếu và không đang gán cấu hình · xuất / nhập Excel · thao tác hàng loạt.
       HotelServiceBinding — gán sáu mã cấu hình (ROOM_DAY · ROOM_HOUR · EAL_IN · EAL_OUT · CANCEL_FEE · COMPENSATION) cho dịch vụ: xem bảng sáu dòng · Gán / Đổi · Bỏ gán.
   Nguồn quyền: src/Apps/PMS/_contracts/modules/Service/api.yaml (R67 + permission tường minh: SearchPaged · Count · GetById · CountReferences · CountReferencesBatch · SearchServiceTypes · SearchWarehouses · SearchTaxLevels · SearchChargeLevels · GetCreateDefaults ⇒ Index ·
     Create · Edit · BatchActivate · BatchDeactivate · ImportTemplate · Import ⇒ Edit · Delete · BatchDelete ⇒ Delete · Export ⇒ Export · ChangePricing · BatchSetTaxRate · BatchSetServiceCharge ⇒ ChangePricing) và .../HotelServiceBinding/api.yaml (GetBindings · SearchHotels · SearchEligibleServices ⇒ Index · SaveBinding ⇒ Edit · DeleteBinding ⇒ Delete).
   HotelServiceBinding KHÔNG đăng ký Detail (2026-12-03, A-142: không endpoint / nút nào dùng — CSDL đã chạy bản cũ thì dòng RoleAction Detail còn lại, gỡ bằng khối «A-145 — gỡ Detail thừa» cuối tệp). Service: quyền Detail (bộ mặc định của prompt 15-Service.md) ĐÃ BỎ 2026-12-03 (A-145) — KHÔNG endpoint nào dùng (danh mục không có màn xem riêng, D11); khung KHÔNG có quyền Import riêng: Import / ImportTemplate dùng Edit (DEVIATION D4 như Zone). Script này KHÔNG cấp quyền cho vai trò nào.
   Quyền ChangePricing (hành động nhạy cảm, R-02-10-16) chỉ ĐĂNG KÝ ở đây; cấp cho vai trò là việc của quản trị viên ở màn Vai trò.
   Khuôn: _bmad/custom/templates/sql/sso-register-functions.sql; app.yaml của PMS: permission_registry = sso, sso_code = hms (adm.App.Id = 12 ở CSDL SSO dev HMS.SSO).
   Menu: vùng gốc «Cấu hình khách sạn» (icon apartment — ĐÃ có ở sso-064; tìm theo (AppId, cha, tên) nên chạy lặp / theo thứ tự nào cũng không tạo trùng) ▸ mục «Dịch vụ» (route service, thứ tự 10, icon receipt_long [AI-PROPOSED]) và «Gán dịch vụ cấu hình» (route hotel-service-binding, thứ tự 11, icon link [AI-PROPOSED]) — hai mục menu = hai controller (Service · HotelServiceBinding) nên quyền gán cấu hình độc lập với quyền dịch vụ. Thứ tự KHÔNG trùng sso-064…071 (1 hotel · 2 zone · 3 floor · 4 room-type · 9 service-type · 16 warehouse).

   ⛔ CHỈ CHẠY TRÊN CSDL CỦA MÁY CHỦ SSO ĐÃ chạy 2026-10-28_sso-001_app-and-appid.sql (có adm.App + dòng 'sso' + cột AppId). KHÔNG chạy trên CSDL của phần mềm PMS (Operational).
      Từ SQL không biết CSDL có phải của SSO không → BẮT BUỘC đặt @ConfirmDb = đúng tên CSDL SSO, nếu không dừng 52003.

   Nhóm: A (chỉ THÊM dữ liệu danh mục chức năng — không đổi lược đồ, không ghi đè tên / thứ tự / biểu tượng của dòng đã có).
   Chạy lặp an toàn: CÓ — mỗi dòng kiểm sự có mặt trước khi thêm; lần hai không đổi gì.
   Giao dịch: MỘT giao dịch (XACT_ABORT ON). MẶC ĐỊNH @DryRun = 1: làm hết rồi ROLLBACK, in số dòng sẽ thêm — duyệt xong đặt 0.

   LÀM GÌ (đúng thứ tự):
     0. Kiểm: bảng mã · đúng CSDL SSO (có adm.App / AppId / dòng 'sso') · @ConfirmDb · @AppCode · công thức băm · HashRole lệch / trùng · mã controller trùng nhóm Core — sai thì dừng, CHƯA đổi gì.
     1. adm.RoleGroup      vùng gốc «Thiết lập» ▸ nhóm «Dịch vụ và sản phẩm» (cấu trúc hai vùng sso-096) — tìm theo (AppId, cha, tên); chưa có thì tạo.
     2. adm.RoleController hai controller Service · HotelServiceBinding (Id = tên controller, đúng tên lớp XxxController bỏ chữ Controller; RouterLink khớp route FE) — chưa có (AppId, Id) thì thêm.
     3. adm.RoleAction     Service: Index · Edit · Delete · Export · ChangePricing (KHÔNG Detail — A-145); HotelServiceBinding: Index · Edit · Delete (KHÔNG Detail — review đợt 2 2026-12-03, A-142, HotelServiceBinding decisions #7) — chưa có (AppId, ControllerId, ActionName) thì thêm.
     4. Kiểm lại hình dạng cuối (mọi hành động khai có mặt, băm đúng) và CHỨNG MINH không cấp quyền: số dòng adm.RoleDetail trước = sau.
     5. Ghi sổ adm.SchemaVersion (ngoài giao dịch, chỉ khi KHÔNG chạy thử).

   SAU KHI CHẠY THẬT: khởi động lại API SSO (nạp lại cache quyền / menu); CẤP quyền cho vai trò quản trị ở màn Vai trò của SSO (chọn phần mềm = hms). PMS nhận qua đồng bộ SSO (chế độ Linked). Sau đó chạy lại: node _bmad/tests/probes/r84-role-actions.mjs (RA3 / RA4).
   KHÔNG LÀM: không tạo phần mềm, không tạo vai trò, không gán tài khoản / đơn vị, không cấp quyền cho vai trò nào.

   MÃ LỖI (THROW): 52001 sai bảng mã · 52002 chạy nhầm CSDL / thiếu script nền · 52003 chưa xác nhận CSDL · 52181 không có phần mềm mã @AppCode · 52182 @AppCode là phần mềm SSO ·
                   52183 công thức băm lệch mã · 52184 dòng đã có nhưng HashRole lệch · 52185 HashRole trùng một cặp khác · 52186 mã controller trùng nhóm Core · 52187 kiểm lại cuối: hành động khai báo thiếu / băm sai · 52188 adm.RoleDetail bị đổi (không được phép).

   Chạy:  sqlcmd -S <máy> -d <CSDL SSO> -E -b -I -f 65001 -i scripts\sql\2026-11-22_sso-072_service.sql   (chạy ở thư mục repo hms-pms)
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
DECLARE @DryRun                 bit           = 1;                  -- MẶC ĐỊNH 1 = chạy thử (làm hết rồi ROLLBACK, in số dòng sẽ thêm) · duyệt xong đặt 0 = chạy thật (COMMIT)
DECLARE @AppCode                nvarchar(64)  = N'hms';    -- adm.App.Code của phần mềm cần đăng ký chức năng (= app.yaml sso_code, bất biến). Máy kiểm R84 (RA3) đọc dòng DECLARE này để biết script thuộc phần mềm nào — GIỮ đúng dạng `DECLARE @AppCode nvarchar(64) = N'<mã>'`.
DECLARE @AppVersion             nvarchar(20)  = N'0.1.0'; -- ghi sổ adm.SchemaVersion — sửa theo bản phát hành của dự án
DECLARE @CreatedUser            int           = 0;                  -- Id ghi vào cột CreatedUser (0 = hệ thống / script, cùng dòng seed adm.App)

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
    -- A-140 C1: cấu trúc hai vùng của sso-096 / _contracts/_plan/menu.md — tên vùng / nhóm KHỚP CHÍNH XÁC sso-096, tìm theo AppId + cha + tên — KHÔNG khai nhóm gốc cũ «Cấu hình khách sạn».
    ('TL', NULL, N'Thiết lập', N'settings', N'Vùng gốc: thiết lập của khách sạn (khách sạn và phòng, dịch vụ và sản phẩm, bảng giá, đối tác và hạng khách, danh mục chung, quy định vận hành, thông báo, hoá đơn điện tử)', 2, 0),
    ('DV', 'TL', N'Dịch vụ và sản phẩm', N'room_service', N'Nhóm: loại dịch vụ, dịch vụ, gán dịch vụ, sản phẩm, đơn vị tính, kho, mức thuế phí (MOD-01 · MOD-02)', 2, 0);

-- Controller (mục menu): Id = RoleController.Id = tên controller; RouterLink = route FE (rỗng nếu không có trang web).
--   Hàng:  (N'Controller', 'KEYNHOM', N'Tên menu', N'Mô tả', thứ tự, N'icon', N'route-fe', 0)
DECLARE @Ctl TABLE (Id nvarchar(450) COLLATE DATABASE_DEFAULT NOT NULL PRIMARY KEY, GKey varchar(30) COLLATE DATABASE_DEFAULT NOT NULL, Name nvarchar(200) COLLATE DATABASE_DEFAULT NOT NULL,
                    Description nvarchar(1000) COLLATE DATABASE_DEFAULT NOT NULL, [Order] int NOT NULL, Icon nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL, RouterLink nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL, IsSystem bit NOT NULL);
INSERT @Ctl (Id, GKey, Name, Description, [Order], Icon, RouterLink, IsSystem) VALUES
    (N'Service', 'DV', N'Dịch vụ', N'Danh mục dịch vụ của khách sạn (tiền phòng, dịch vụ khách dùng, phương thức thanh toán): thêm, sửa, đổi giá thuế phí, xoá, xuất / nhập Excel, thao tác hàng loạt', 10, N'receipt_long', N'service', 0),
    (N'HotelServiceBinding', 'DV', N'Gán dịch vụ cấu hình', N'Gán dịch vụ cho sáu việc hệ thống tự ghi tiền (tiền phòng ngày / giờ, phụ phí đến sớm / về muộn, phí huỷ, đền bù): gán, đổi, bỏ gán', 11, N'link', N'hotel-service-binding', 0);

-- Hành động: (ControllerId, ActionName, Tên hiển thị, Thứ tự, IsShow). HashRole là cột TÍNH: MD5 của chữ thường "controller/action", băm ASCII (varchar, KHÔNG nvarchar/UTF-16) = UtilityFunction.Md5Hash của mã.
-- MỘT nơi duy nhất tính băm: bước kiểm mẫu, kiểm trùng, thêm dòng và kiểm lại cuối đều dùng cột này.
--   Hàng:  (N'Controller', N'Action', N'Tên hiển thị', thứ tự, 1)      — quyền nhạy cảm (Emergency*…) vẫn chỉ ĐĂNG KÝ ở đây; cấp cho vai trò là việc của quản trị viên ở màn Vai trò.
DECLARE @Act TABLE (ControllerId nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL, ActionName nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL, Name nvarchar(200) COLLATE DATABASE_DEFAULT NOT NULL,
                    [Order] int NOT NULL, IsShow bit NOT NULL,
                    HashRole AS LOWER(CONVERT(varchar(32), HASHBYTES('MD5', CONVERT(varchar(600), LOWER(ControllerId + N'/' + ActionName))), 2)),
                    PRIMARY KEY (ControllerId, ActionName));
INSERT @Act (ControllerId, ActionName, Name, [Order], IsShow) VALUES
    -- Service
    (N'Service', N'Index', N'Danh sách', 1, 1),
    (N'Service', N'Edit', N'Cập nhật', 3, 1),          -- thứ tự giữ như bản cũ (dòng đã có không bị ghi đè); Detail (2) đã bỏ 2026-12-03 A-145
    (N'Service', N'Delete', N'Xóa', 4, 1),
    (N'Service', N'Export', N'Xuất Excel', 5, 1),
    (N'Service', N'ChangePricing', N'Đổi giá, thuế, phí', 6, 1),
    -- HotelServiceBinding
    (N'HotelServiceBinding', N'Index', N'Danh sách', 1, 1),
    (N'HotelServiceBinding', N'Edit', N'Gán / đổi', 3, 1),
    (N'HotelServiceBinding', N'Delete', N'Bỏ gán', 4, 1);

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

DECLARE @Now datetime2 = DATEADD(HOUR, 7, SYSUTCDATETIME());   -- giờ Việt Nam (cùng quy ước các script khác)
DECLARE @n int, @nGrp int = 0, @nCtlAdded int = 0, @nActAdded int = 0, @DetailBefore int, @DetailAfter int;
PRINT N'CSDL: ' + DB_NAME() + CASE WHEN @DryRun = 1 THEN N'  [CHẠY THỬ — sẽ ROLLBACK]' ELSE N'  [CHẠY THẬT]' END;
PRINT N'Phần mềm: ' + @AppCode + N' (adm.App.Id = ' + CAST(@AppId AS nvarchar(20)) + CASE WHEN @AppActive = 0 THEN N', ĐANG TẮT' ELSE N'' END + N') · phạm vi: ' + CAST(@NCtl AS nvarchar(20)) + N' controller, ' + CAST(@NAct AS nvarchar(20)) + N' hành động';

SELECT @DetailBefore = COUNT(*) FROM adm.RoleDetail;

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
PRINT N'1. adm.RoleGroup: thêm ' + CAST(@nGrp AS nvarchar(20)) + N' nhóm (nhóm đã có thì giữ nguyên tên / thứ tự / biểu tượng)';

-- ═══════════════ 2. Controller ═══════════════
INSERT adm.RoleController (Id, AppId, GroupId, Name, Description, [Order], IsShow, Href, Icon, RouterLink, CreatedUser, CreatedDate)
SELECT c.Id, @AppId, g.Id, c.Name, c.Description, c.[Order], 1, N'', c.Icon, c.RouterLink, @CreatedUser, @Now
FROM @Ctl c JOIN @Grp g ON g.GKey = c.GKey
WHERE g.Id IS NOT NULL AND NOT EXISTS (SELECT 1 FROM adm.RoleController x WHERE x.AppId = @AppId AND x.Id = c.Id COLLATE DATABASE_DEFAULT);
SET @nCtlAdded = @@ROWCOUNT;
PRINT N'2. adm.RoleController: thêm ' + CAST(@nCtlAdded AS nvarchar(20)) + N' / ' + CAST(@NCtl AS nvarchar(20)) + N' controller (đã có thì giữ nguyên tên / nhóm / thứ tự)';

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

-- ═══════════════ 4. Kiểm lại hình dạng cuối + chứng minh KHÔNG cấp quyền ═══════════════
SELECT @n = COUNT(*) FROM @Act a JOIN @Ctl s ON s.Id = a.ControllerId
WHERE NOT EXISTS (SELECT 1 FROM adm.RoleAction x WHERE x.AppId = @AppId AND x.ControllerId = a.ControllerId COLLATE DATABASE_DEFAULT AND x.ActionName = a.ActionName COLLATE DATABASE_DEFAULT AND x.HashRole = a.HashRole COLLATE DATABASE_DEFAULT);
IF @n > 0
    THROW 52187, N'Kiểm lại cuối: còn hành động khai báo thiếu hoặc HashRole sai sau khi thêm (controller chưa tạo được? nhóm menu thiếu?). Đã ROLLBACK, không có gì bị đổi.', 1;
SELECT @DetailAfter = COUNT(*) FROM adm.RoleDetail;
IF @DetailAfter <> @DetailBefore
    THROW 52188, N'adm.RoleDetail bị đổi — script này KHÔNG được cấp / thu quyền cho vai trò nào. Đã ROLLBACK.', 1;
PRINT N'4. Kiểm lại: đủ ' + CAST(@NAct AS nvarchar(20)) + N' hành động, băm đúng; adm.RoleDetail không đổi (' + CAST(@DetailAfter AS nvarchar(20)) + N' dòng) — script KHÔNG cấp quyền cho vai trò nào.';

PRINT N'TỔNG: nhóm +' + CAST(@nGrp AS nvarchar(20)) + N' · controller +' + CAST(@nCtlAdded AS nvarchar(20)) + N' · hành động +' + CAST(@nActAdded AS nvarchar(20)) + N' · cấp quyền 0';

IF @DryRun = 1
BEGIN
    ROLLBACK TRAN;
    PRINT N'>>> CHẠY THỬ (@DryRun = 1): đã ROLLBACK, CSDL KHÔNG đổi. Duyệt các dòng trên rồi đặt @DryRun = 0 để chạy thật.';
END
ELSE
BEGIN
    COMMIT TRAN;
    PRINT N'>>> ĐÃ CHẠY THẬT (COMMIT): đã đăng ký chức năng của phần mềm ' + @AppCode + N'. Khởi động lại API SSO để nạp lại quyền / menu. Cấp quyền cho vai trò: trong màn Vai trò (chọn phần mềm = ' + @AppCode + N').';
END

-- ── Ghi sổ (README mục 7) — NGOÀI giao dịch; chỉ khi chạy thật; thời gian = giờ Việt Nam ──
IF @DryRun = 0 AND OBJECT_ID(N'adm.SchemaVersion', N'U') IS NOT NULL
BEGIN
    UPDATE adm.SchemaVersion SET LastAppliedAt = DATEADD(HOUR, 7, SYSUTCDATETIME()), RunCount = RunCount + 1, AppliedBy = SUSER_SNAME(), HostName = HOST_NAME()
    WHERE Script = N'2026-11-22_sso-072_service.sql';
    IF @@ROWCOUNT = 0
        INSERT INTO adm.SchemaVersion (Script, AppVersion, AppliedAt, LastAppliedAt)
        VALUES (N'2026-11-22_sso-072_service.sql', @AppVersion, DATEADD(HOUR, 7, SYSUTCDATETIME()), DATEADD(HOUR, 7, SYSUTCDATETIME()));
END

/* ── Rollback (KHÔNG tự chạy; chỉ khi dev duyệt — gỡ chức năng chưa ai dùng của MỘT phần mềm; thay <AppId> bằng adm.App.Id của @AppCode; DỪNG nếu có RoleDetail trỏ tới) ──
   BEGIN TRAN;
     -- hành động đã được cấp cho vai trò? Nếu SELECT dưới có dòng thì KHÔNG xoá, tìm hiểu trước:
     SELECT d.RoleId, a.ControllerId, a.ActionName FROM adm.RoleDetail d JOIN adm.RoleAction a ON a.Id = d.ActionId WHERE a.AppId = <AppId>;
     DELETE FROM adm.RoleAction     WHERE AppId = <AppId> AND Id NOT IN (SELECT ActionId FROM adm.RoleDetail) AND ControllerId IN (<danh sách controller của script này>);
     DELETE FROM adm.RoleController WHERE AppId = <AppId> AND Id IN (<danh sách controller của script này>) AND NOT EXISTS (SELECT 1 FROM adm.RoleAction a WHERE a.AppId = <AppId> AND a.ControllerId = adm.RoleController.Id);
     DELETE FROM adm.SchemaVersion  WHERE Script = N'2026-11-22_sso-072_service.sql';
   COMMIT TRAN;   -- nhóm menu giữ lại (dùng chung với các chức năng khác của phần mềm) */

/* ── A-145 — gỡ Detail thừa (2026-12-03; KHÔNG tự chạy — điều phối / dev chạy tay trên CSDL SSO đã chạy bản cũ của script này; chạy lặp an toàn: lần hai xoá 0 dòng) ──
   Service/Detail và HotelServiceBinding/Detail (HSB đã bỏ khỏi khai báo từ A-142).
   Detail không endpoint / nút nào dùng ⇒ thu dòng cấp quyền Detail (không đổi quyền thật của ai) rồi xoá hành động. Sau khi chạy: khởi động lại API SSO (nạp lại cache quyền / menu).
   SET XACT_ABORT ON;
   BEGIN TRAN;
     DECLARE @AppIdDetail int = (SELECT Id FROM adm.App WHERE Code = N'hms');
     -- xem trước: vai trò đang được cấp Detail
     SELECT d.RoleId, a.ControllerId, a.ActionName FROM adm.RoleDetail d JOIN adm.RoleAction a ON a.Id = d.ActionId
       WHERE a.AppId = @AppIdDetail AND a.ControllerId IN (N'Service', N'HotelServiceBinding') AND a.ActionName = N'Detail';
     DELETE d FROM adm.RoleDetail d JOIN adm.RoleAction a ON a.Id = d.ActionId
       WHERE a.AppId = @AppIdDetail AND a.ControllerId IN (N'Service', N'HotelServiceBinding') AND a.ActionName = N'Detail';
     DELETE FROM adm.RoleAction WHERE AppId = @AppIdDetail AND ControllerId IN (N'Service', N'HotelServiceBinding') AND ActionName = N'Detail';
     -- kiểm: phải còn 0 dòng
     SELECT COUNT(*) AS DetailConLai FROM adm.RoleAction WHERE AppId = @AppIdDetail AND ControllerId IN (N'Service', N'HotelServiceBinding') AND ActionName = N'Detail';
   COMMIT TRAN; */
