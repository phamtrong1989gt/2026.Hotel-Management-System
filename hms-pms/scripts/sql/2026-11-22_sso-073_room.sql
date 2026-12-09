/*
   Sửa 2026-12-03 (A-145, dev chốt theo review toàn bộ danh mục): BỎ quyền Room/Detail thừa — không endpoint nào của RoomController dùng ([AuthorizePermission] chỉ Index · Edit · Delete · Export; danh mục không có màn xem riêng).
       Script KHÔNG xoá dòng adm.RoleAction đã có (khuôn chỉ THÊM): gỡ Room/Detail trên CSDL SSO đã chạy bản cũ — câu lệnh ở khối «Gỡ Detail thừa» cuối tệp (KHÔNG tự chạy; điều phối chạy).
       RoomConnection / RoomAdvancedNote vẫn khai Detail theo quyết định RoomConnection #10 / RoomAdvancedNote #8 (A-142, «GIỮ NGUYÊN») — chờ điều phối xác nhận có gỡ theo A-145 không.
   Sửa 2026-12-01 (A-140 C1): khai nhóm theo cấu trúc hai vùng sso-096 — chạy lặp sau sso-096 không tạo nhóm gốc thừa.
       Menu nay: Room → «Thiết lập» ▸ «Khách sạn và phòng» · RoomConnection → «Thiết lập» ▸ «Khách sạn và phòng» · RoomAdvancedNote → «Thiết lập» ▸ «Khách sạn và phòng». Không khai vùng gốc cũ «Cấu hình khách sạn» trong @Grp.
   2026-11-22 — sso-073 (PMS): ĐĂNG KÝ BA CHỨC NĂNG «Phòng» (Room — MOD-02 · F-02-05, module #11; THEO KHÁCH SẠN — HotelId suy từ vai trò, A-83), «Phòng thông nhau» (RoomConnection — F-02-07) và «Ghi chú nâng cao gắn phòng» (RoomAdvancedNote — F-02-08) của phần mềm PMS (Property Management System) vào danh mục của MÁY CHỦ SSO, ĐÚNG phần mềm (adm.App.Code = @AppCode = 'hms').
       Room — phòng vật lý của MỘT khách sạn: danh sách / tìm / đếm theo trạng thái / Thứ tự điền sẵn theo tầng / nạp khu vực · tầng · loại phòng · ghi chú cho ô chọn / đếm tham chiếu (DC-12) / xem trước cổng GATE-08 · thêm · sửa (qua GATE-08) · xoá · Tạo theo dải (Xem trước + Tạo) · hàng loạt (Đổi loại phòng · Gán ghi chú · Ngừng sử dụng) · xuất / nhập Excel.
       RoomConnection — phòng thông nhau của một phòng (NẰM TRONG hộp Sửa phòng, KHÔNG màn riêng): xem · thêm · gỡ. RoomAdvancedNote — ghi chú nâng cao gắn phòng (NẰM TRONG hộp Sửa phòng, KHÔNG màn riêng): xem · gắn · gỡ.
   Nguồn quyền: src/Apps/PMS/_contracts/modules/Room/api.yaml (R67 + permission tường minh: SearchPaged · Count · GetById · GetNextOrder · SearchZones · SearchFloors · SearchRoomTypes · SearchAdvancedNotes · CountReferences · CountReferencesBatch ⇒ Index · CheckGate · Create · Edit · PreviewRange · CreateRange · BatchChangeRoomType · BatchAssignNote · BatchDeactivate · ImportTemplate · Import ⇒ Edit · Delete ⇒ Delete · Export ⇒ Export),
       .../RoomConnection/api.yaml (GetByRoom · SearchRooms ⇒ Index · Create ⇒ Edit · Delete ⇒ Delete) và .../RoomAdvancedNote/api.yaml (GetByRoom · SearchNotes ⇒ Index · Create ⇒ Edit · Delete ⇒ Delete). Nhập Excel dùng quyền Edit (khung không có quyền Import riêng — như Zone). Quyền Detail được đăng ký theo bộ mặc định (Index · Detail · Edit · Delete) nhưng KHÔNG endpoint nào dùng.
       Script này KHÔNG cấp quyền cho vai trò nào: Room do Quản trị viên, RoomConnection / RoomAdvancedNote do Quản lý khách sạn (A-90 mục 1) — người quản trị cấp ở màn Vai trò của SSO.
   Khuôn: _bmad/custom/templates/sql/sso-register-functions.sql; app.yaml của PMS: permission_registry = sso, sso_code = hms (adm.App.Id = 12 ở CSDL SSO dev HMS.SSO).
   Menu: vùng gốc «Thiết lập» ▸ nhóm «Khách sạn và phòng» (cấu trúc hai vùng sso-096; tìm theo (AppId, cha, tên) nên chạy lặp / theo thứ tự nào cũng không tạo trùng) ▸ mục «Phòng» (route room, thứ tự 5, icon meeting_room [AI-PROPOSED]).
       RoomConnection / RoomAdvancedNote KHÔNG có menu riêng: khuôn đăng ký BẮT BUỘC mỗi controller thuộc một nhóm nên đăng ký CHỨC NĂNG ẨN (IsShow = 0, RouterLink rỗng) dưới nhóm «Khách sạn và phòng» — để vẫn cấp quyền được ở màn Vai trò mà không hiện thêm mục menu (GAP của khuôn: cột IsShow của controller đặt cứng 1 ⇒ script này đổi sang lấy từ khai báo).

   ⛔ CHỈ CHẠY TRÊN CSDL CỦA MÁY CHỦ SSO ĐÃ chạy 2026-10-28_sso-001_app-and-appid.sql (có adm.App + dòng 'sso' + cột AppId). KHÔNG chạy trên CSDL của phần mềm PMS (Operational).
      Từ SQL không biết CSDL có phải của SSO không → BẮT BUỘC đặt @ConfirmDb = đúng tên CSDL SSO, nếu không dừng 52003.

   Nhóm: A (chỉ THÊM dữ liệu danh mục chức năng — không đổi lược đồ, không ghi đè tên / thứ tự / biểu tượng của dòng đã có).
   Chạy lặp an toàn: CÓ — mỗi dòng kiểm sự có mặt trước khi thêm; lần hai không đổi gì.
   Giao dịch: MỘT giao dịch (XACT_ABORT ON). MẶC ĐỊNH @DryRun = 1: làm hết rồi ROLLBACK, in số dòng sẽ thêm — duyệt xong đặt 0.

   LÀM GÌ (đúng thứ tự):
     0. Kiểm: bảng mã · đúng CSDL SSO (có adm.App / AppId / dòng 'sso') · @ConfirmDb · @AppCode · công thức băm · HashRole lệch / trùng · mã controller trùng nhóm Core — sai thì dừng, CHƯA đổi gì.
     1. adm.RoleGroup      vùng gốc «Thiết lập» ▸ nhóm «Khách sạn và phòng» (cấu trúc hai vùng sso-096) — tìm theo (AppId, cha, tên); chưa có thì tạo.
     2. adm.RoleController ba controller Room · RoomConnection · RoomAdvancedNote (Id = tên controller, đúng tên lớp XxxController bỏ chữ Controller; Room RouterLink room, hai controller con IsShow = 0 và RouterLink rỗng) — chưa có (AppId, Id) thì thêm.
     3. adm.RoleAction     Room: Index · Edit · Delete · Export (Detail đã bỏ 2026-12-03, A-145); RoomConnection · RoomAdvancedNote: Index · Detail · Edit · Delete — chưa có (AppId, ControllerId, ActionName) thì thêm.
     4. Kiểm lại hình dạng cuối (mọi hành động khai có mặt, băm đúng) và CHỨNG MINH không cấp quyền: số dòng adm.RoleDetail trước = sau.
     5. Ghi sổ adm.SchemaVersion (ngoài giao dịch, chỉ khi KHÔNG chạy thử).

   SAU KHI CHẠY THẬT: khởi động lại API SSO (nạp lại cache quyền / menu); CẤP quyền cho vai trò quản trị ở màn Vai trò của SSO (chọn phần mềm = hms). PMS nhận qua đồng bộ SSO (chế độ Linked). Sau đó chạy lại: node _bmad/tests/probes/r84-role-actions.mjs <thư mục module Room> (và RoomConnection · RoomAdvancedNote; RA3 hết ERROR).
   KHÔNG LÀM: không tạo phần mềm, không tạo vai trò, không gán tài khoản / đơn vị, không cấp quyền cho vai trò nào.

   MÃ LỖI (THROW): 52001 sai bảng mã · 52002 chạy nhầm CSDL / thiếu script nền · 52003 chưa xác nhận CSDL · 52181 không có phần mềm mã @AppCode · 52182 @AppCode là phần mềm SSO ·
                   52183 công thức băm lệch mã · 52184 dòng đã có nhưng HashRole lệch · 52185 HashRole trùng một cặp khác · 52186 mã controller trùng nhóm Core (AppId = 0) ·
                   52187 kiểm lại cuối: hành động khai báo thiếu / băm sai · 52188 adm.RoleDetail bị đổi (không được phép).

   Chạy:  sqlcmd -S <máy> -d <CSDL SSO> -E -b -I -f 65001 -i scripts\sql\2026-11-22_sso-073_room.sql   (chạy ở thư mục repo hms-pms)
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
    ('KP', 'TL', N'Khách sạn và phòng', N'apartment', N'Nhóm: khách sạn, khu vực, tầng, loại phòng, phòng (MOD-02)', 1, 0);

-- Controller (mục menu): Id = RoleController.Id = tên controller; RouterLink = route FE (rỗng nếu không có trang web).
--   Hàng:  (N'Controller', 'KEYNHOM', N'Tên menu', N'Mô tả', thứ tự, N'icon', N'route-fe', 0)
DECLARE @Ctl TABLE (Id nvarchar(450) COLLATE DATABASE_DEFAULT NOT NULL PRIMARY KEY, GKey varchar(30) COLLATE DATABASE_DEFAULT NOT NULL, Name nvarchar(200) COLLATE DATABASE_DEFAULT NOT NULL,
                    Description nvarchar(1000) COLLATE DATABASE_DEFAULT NOT NULL, [Order] int NOT NULL, Icon nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL, RouterLink nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL, IsSystem bit NOT NULL, IsShow bit NOT NULL);
INSERT @Ctl (Id, GKey, Name, Description, [Order], Icon, RouterLink, IsSystem, IsShow) VALUES
    (N'Room', 'KP', N'Phòng', N'Danh mục phòng của khách sạn (khu vực · tầng · loại phòng): thêm, sửa, xoá, tạo theo dải, nhập / xuất Excel, thao tác hàng loạt (đổi loại, gán ghi chú, ngừng sử dụng)', 5, N'meeting_room', N'room', 0, 1),
    (N'RoomConnection', 'KP', N'Phòng thông nhau', N'Chức năng ẨN (nằm trong hộp Sửa phòng): thêm / gỡ phòng thông nhau của một phòng', 6, N'door_front', N'', 0, 0),
    (N'RoomAdvancedNote', 'KP', N'Ghi chú nâng cao gắn phòng', N'Chức năng ẨN (nằm trong hộp Sửa phòng): gắn / gỡ ghi chú nâng cao của một phòng', 7, N'sticky_note_2', N'', 0, 0);

-- Hành động: (ControllerId, ActionName, Tên hiển thị, Thứ tự, IsShow). HashRole là cột TÍNH: MD5 của chữ thường "controller/action", băm ASCII (varchar, KHÔNG nvarchar/UTF-16) = UtilityFunction.Md5Hash của mã.
-- MỘT nơi duy nhất tính băm: bước kiểm mẫu, kiểm trùng, thêm dòng và kiểm lại cuối đều dùng cột này.
--   Hàng:  (N'Controller', N'Action', N'Tên hiển thị', thứ tự, 1)      — quyền nhạy cảm (Emergency*…) vẫn chỉ ĐĂNG KÝ ở đây; cấp cho vai trò là việc của quản trị viên ở màn Vai trò.
DECLARE @Act TABLE (ControllerId nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL, ActionName nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL, Name nvarchar(200) COLLATE DATABASE_DEFAULT NOT NULL,
                    [Order] int NOT NULL, IsShow bit NOT NULL,
                    HashRole AS LOWER(CONVERT(varchar(32), HASHBYTES('MD5', CONVERT(varchar(600), LOWER(ControllerId + N'/' + ActionName))), 2)),
                    PRIMARY KEY (ControllerId, ActionName));
INSERT @Act (ControllerId, ActionName, Name, [Order], IsShow) VALUES
    -- Room
    (N'Room', N'Index', N'Danh sách', 1, 1),
    (N'Room', N'Edit', N'Cập nhật', 3, 1),          -- thứ tự giữ như bản cũ (dòng đã có không bị ghi đè); Detail (2) đã bỏ 2026-12-03 (A-145)
    (N'Room', N'Delete', N'Xóa', 4, 1),
    (N'Room', N'Export', N'Xuất Excel', 5, 1),
    -- RoomConnection
    (N'RoomConnection', N'Index', N'Danh sách', 1, 1),
    (N'RoomConnection', N'Detail', N'Chi tiết', 2, 1),
    (N'RoomConnection', N'Edit', N'Thêm', 3, 1),
    (N'RoomConnection', N'Delete', N'Gỡ', 4, 1),
    -- RoomAdvancedNote
    (N'RoomAdvancedNote', N'Index', N'Danh sách', 1, 1),
    (N'RoomAdvancedNote', N'Detail', N'Chi tiết', 2, 1),
    (N'RoomAdvancedNote', N'Edit', N'Gắn', 3, 1),
    (N'RoomAdvancedNote', N'Delete', N'Gỡ', 4, 1);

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
SELECT c.Id, @AppId, g.Id, c.Name, c.Description, c.[Order], c.IsShow, N'', c.Icon, c.RouterLink, @CreatedUser, @Now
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
    WHERE Script = N'2026-11-22_sso-073_room.sql';
    IF @@ROWCOUNT = 0
        INSERT INTO adm.SchemaVersion (Script, AppVersion, AppliedAt, LastAppliedAt)
        VALUES (N'2026-11-22_sso-073_room.sql', @AppVersion, DATEADD(HOUR, 7, SYSUTCDATETIME()), DATEADD(HOUR, 7, SYSUTCDATETIME()));
END

/* ── Rollback (KHÔNG tự chạy; chỉ khi dev duyệt — gỡ chức năng chưa ai dùng của MỘT phần mềm; thay <AppId> bằng adm.App.Id của @AppCode; DỪNG nếu có RoleDetail trỏ tới) ──
   BEGIN TRAN;
     -- hành động đã được cấp cho vai trò? Nếu SELECT dưới có dòng thì KHÔNG xoá, tìm hiểu trước:
     SELECT d.RoleId, a.ControllerId, a.ActionName FROM adm.RoleDetail d JOIN adm.RoleAction a ON a.Id = d.ActionId WHERE a.AppId = <AppId>;
     DELETE FROM adm.RoleAction     WHERE AppId = <AppId> AND Id NOT IN (SELECT ActionId FROM adm.RoleDetail) AND ControllerId IN (<danh sách controller của script này>);
     DELETE FROM adm.RoleController WHERE AppId = <AppId> AND Id IN (<danh sách controller của script này>) AND NOT EXISTS (SELECT 1 FROM adm.RoleAction a WHERE a.AppId = <AppId> AND a.ControllerId = adm.RoleController.Id);
     DELETE FROM adm.SchemaVersion  WHERE Script = N'2026-11-22_sso-073_room.sql';
   COMMIT TRAN;   -- nhóm menu giữ lại (dùng chung với các chức năng khác của phần mềm) */

/* ── Gỡ Detail thừa (2026-12-03, A-145 — KHÔNG tự chạy; điều phối / dev chạy tay trên CSDL SSO đã chạy bản cũ của script này; thay <AppId> bằng adm.App.Id của @AppCode; chạy lặp an toàn) ──
   BEGIN TRAN;
     -- Room/Detail đã được cấp cho vai trò? Có dòng ⇒ thu quyền ở màn Vai trò trước, KHÔNG xoá thẳng:
     SELECT d.RoleId FROM adm.RoleDetail d JOIN adm.RoleAction a ON a.Id = d.ActionId WHERE a.AppId = <AppId> AND a.ControllerId = N'Room' AND a.ActionName = N'Detail';
     DELETE FROM adm.RoleAction WHERE AppId = <AppId> AND ControllerId = N'Room' AND ActionName = N'Detail' AND Id NOT IN (SELECT ActionId FROM adm.RoleDetail);
   COMMIT TRAN;   -- xong: khởi động lại API SSO (nạp lại cache quyền) */
