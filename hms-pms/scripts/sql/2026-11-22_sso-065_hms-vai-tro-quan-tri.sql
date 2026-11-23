/*
   2026-11-22 — sso-065 (PMS): DỰNG đơn vị RIÊNG của phần mềm hms, TẠO vai trò «Quản trị viên» (QUAN_TRI), CẤP toàn bộ hành động đã đăng ký (sso-058…064),
   GẮN vai trò vào các đơn vị đó và GÁN tài khoản quản trị — để PMS có đơn vị + người dùng + vai trò + quyền đầu tiên qua đồng bộ SSO (Deployment__SsoSync__Mode = Apply).
   Vì sao: chẩn đoán 2026-11-22 — adm.App Id 12 'hms' có 0 hành động / 0 vai trò / 0 đơn vị / 0 người dùng ở HMS.SSO; đồng bộ Users của PMS bị chặn «SSO trả 0 mục» 670+ lượt.
   QUY TẮC SSO (SsoAppAccessResolver.UserIdsWithRoleInApp, SsoScimDirectory — cycle U cách A): MỖI PHẦN MỀM CÓ ĐƠN VỊ RIÊNG. Một tài khoản chỉ thuộc phần mềm khi có dòng
   UserRoleDepartment với role.AppId = phần mềm VÀ department.AppId = phần mềm VÀ department.Status = 1. Đơn vị của phần mềm khác (vd 2028…2031 của app 11) KHÔNG tính.
   Bản đầu của script này (cùng tên) gán vào đơn vị NV của app 11 — SAI quy tắc trên nên bị lọc; bản này sửa và DỌN hai dòng sai đã tạo (DepartmentRole + UserRoleDepartment trỏ đơn vị của app khác).
   Nguồn khuôn: các script sso-0NN cùng thư mục (DryRun mặc định, @ConfirmDb, MỘT giao dịch, ghi sổ adm.SchemaVersion).

   ⛔ CHỈ CHẠY TRÊN CSDL CỦA MÁY CHỦ SSO (HMS.SSO). KHÔNG chạy trên CSDL của phần mềm PMS (Operational). @ConfirmDb = đúng tên CSDL SSO, nếu không dừng 52003.
   Điều kiện TRƯỚC: đã chạy sso-058…064 (adm.RoleAction của app hms có hành động) — nếu không dừng 52191.

   Nhóm: A (THÊM; chỉ XOÁ hai kiểu dòng SAI do bản đầu tạo: DepartmentRole / UserRoleDepartment của vai trò @RoleCode trỏ tới đơn vị KHÔNG thuộc phần mềm). KHÔNG đụng vai trò, người dùng, quyền, đơn vị của phần mềm khác.
   Chạy lặp an toàn: CÓ. Giao dịch: MỘT giao dịch (XACT_ABORT ON). MẶC ĐỊNH @DryRun = 1: làm hết rồi ROLLBACK, in số dòng sẽ thêm / xoá — duyệt xong đặt 0.

   LÀM GÌ (đúng thứ tự):
     0. Kiểm: bảng mã · đúng CSDL SSO · @ConfirmDb · phần mềm @AppCode (không phải phần mềm SSO) · app đã có hành động · tài khoản @AdminUserName
     1. adm.Department      3 đơn vị của phần mềm (AppId = app): [hệ thống gốc, mã rỗng] · HO «Văn phòng công ty» (cấp công ty — KHÔNG gắn khách sạn) · KS01 / KS02 «Khách sạn mẫu 1 / 2» (đơn vị cho K77 chọn khi thêm khách sạn; đổi tên ở màn Đơn vị của SSO)
     2. adm.Role            vai trò @RoleCode của app — chưa có (AppId, Code) thì thêm.
     3. adm.DepartmentRole  vai trò thuộc HO, KS01, KS02 — chưa có thì thêm.
     4. adm.RoleDetail      cấp MỌI hành động của app cho vai trò (gồm ChannelSync — quyền nhạy cảm R-02-01-44: bỏ dòng khỏi vai trò ở màn Vai trò nếu không muốn cấp).
     5. adm.UserRoleDepartment + adm.UserRole   gán tài khoản @AdminUserName vào vai trò ở HO, KS01, KS02 (đổi ngữ cảnh bằng header RoleCode = QUAN_TRI-HO / QUAN_TRI-KS01…).
     6. Dọn: xoá DepartmentRole / UserRoleDepartment của vai trò này trỏ đơn vị KHÔNG thuộc phần mềm (dòng sai của bản đầu).
     7. Kiểm lại: vai trò đủ hành động; ≥ 1 tài khoản thuộc phần mềm theo ĐÚNG truy vấn SCIM; RoleDetail của phần mềm khác không đổi.
     8. Ghi sổ adm.SchemaVersion (ngoài giao dịch, chỉ khi KHÔNG chạy thử).

   SAU KHI CHẠY THẬT: đồng bộ SSO của PMS (mỗi ~5 phút) kéo đơn vị / vai trò / người dùng về (PMS sẽ ngừng dùng / gỡ nối dữ liệu của app 11 còn sót); nếu SSO API giữ cache quyền / menu thì khởi động lại API SSO.
   Mã vai trò gửi lên API = {QUAN_TRI}-{mã đơn vị}, ví dụ QUAN_TRI-HO.
   KHÔNG LÀM: không tạo tài khoản (tạo bằng màn SSO, mật khẩu cần băm đúng), không đổi mật khẩu, không cấp quyền cho vai trò của phần mềm khác.

   MÃ LỖI (THROW): 52001 sai bảng mã · 52002 thiếu bảng / chạy nhầm CSDL · 52003 chưa xác nhận CSDL · 52181 không có phần mềm mã @AppCode · 52182 @AppCode là phần mềm SSO ·
                   52191 phần mềm chưa có hành động (chạy sso-058…064 trước) · 52193 không có tài khoản · 52194 kiểm lại cuối: thiếu quyền ·
                   52195 RoleDetail của phần mềm khác bị đổi (không được phép) · 52196 sau script vẫn không có tài khoản nào thuộc phần mềm theo truy vấn SCIM.

   Chạy:  sqlcmd -S <máy> -d <CSDL SSO> -E -b -I -f 65001 -i scripts\sql\2026-11-22_sso-065_hms-vai-tro-quan-tri.sql   (chạy ở thư mục repo hms-pms)
          (trước đó SỬA @ConfirmDb = đúng tên CSDL SSO; kiểm trước bằng @DryRun = 1; duyệt xong đặt @DryRun = 0). SAO LƯU CSDL SSO trước khi chạy thật.
   Rollback (KHÔNG tự chạy): khối cuối tệp.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
IF UNICODE(N'ồ') <> 7891 THROW 52001, N'Sai bang ma: chay lai bang sqlcmd -f 65001 -i <file>', 1;
IF OBJECT_ID(N'adm.App', N'U') IS NULL OR OBJECT_ID(N'adm.Role', N'U') IS NULL OR OBJECT_ID(N'adm.DepartmentRole', N'U') IS NULL OR OBJECT_ID(N'adm.RoleDetail', N'U') IS NULL
   OR OBJECT_ID(N'adm.RoleAction', N'U') IS NULL OR OBJECT_ID(N'adm.UserRoleDepartment', N'U') IS NULL OR OBJECT_ID(N'adm.UserRole', N'U') IS NULL
   OR OBJECT_ID(N'adm.Department', N'U') IS NULL OR OBJECT_ID(N'adm.[User]', N'U') IS NULL
    THROW 52002, N'Chạy nhầm CSDL hoặc thiếu bảng: script này chỉ chạy trên CSDL của máy chủ SSO (cần adm.App / Role / DepartmentRole / RoleDetail / RoleAction / UserRoleDepartment / UserRole / Department / User). Không có gì bị đổi.', 1;

-- ⚠ BẮT BUỘC SỬA: đặt đúng tên CSDL SSO. Để trống / sai tên → dừng, không đổi gì.
DECLARE @ConfirmDb              sysname       = N'';
DECLARE @DryRun                 bit           = 1;                  -- MẶC ĐỊNH 1 = chạy thử (làm hết rồi ROLLBACK, in số dòng sẽ thêm / xoá) · duyệt xong đặt 0 = chạy thật (COMMIT)
DECLARE @AppCode                nvarchar(64)  = N'hms';             -- adm.App.Code của phần mềm (= app.yaml sso_code)
DECLARE @RoleCode               nvarchar(64)  = N'QUAN_TRI';        -- mã vai trò (actor QUAN_TRI của F-02-01)
DECLARE @RoleName               nvarchar(256) = N'Quản trị viên';
DECLARE @RoleDescription        nvarchar(512) = N'Quản trị viên khách sạn: cấu hình khách sạn, danh mục dùng chung (vai trò khởi tạo cho lần chạy thử đầu tiên của PMS)';
DECLARE @RoleIcon               nvarchar(100) = N'admin_panel_settings';
DECLARE @AdminUserName          nvarchar(256) = N'admin';           -- tài khoản (đã có ở SSO) được gán vai trò
DECLARE @AppVersion             nvarchar(20)  = N'0.1.0';           -- ghi sổ adm.SchemaVersion
DECLARE @CreatedUser            int           = 0;                  -- 0 = hệ thống / script

IF @ConfirmDb = N'' OR DB_NAME() <> @ConfirmDb
    THROW 52003, N'CHƯA XÁC NHẬN CSDL: sửa dòng khai báo @ConfirmDb = đúng tên CSDL SSO (đang kết nối CSDL khác hoặc để trống). Không có gì bị đổi.', 1;

DECLARE @AppId int, @AppType int;
SELECT @AppId = Id, @AppType = [Type] FROM adm.App WHERE Code = @AppCode;
IF @AppId IS NULL THROW 52181, N'Không có phần mềm mã @AppCode ở adm.App. Không có gì bị đổi.', 1;
IF @AppType = 1   THROW 52182, N'@AppCode là phần mềm SSO (Type = 1) — script này chỉ dành cho phần mềm nghiệp vụ. Không có gì bị đổi.', 1;

DECLARE @ActionCount int = (SELECT COUNT(*) FROM adm.RoleAction WHERE AppId = @AppId);
IF @ActionCount = 0 THROW 52191, N'Phần mềm chưa có hành động nào ở adm.RoleAction — chạy các script đăng ký chức năng (sso-058…064) TRƯỚC. Không có gì bị đổi.', 1;

DECLARE @UserId int = (SELECT Id FROM adm.[User] WHERE UserName = @AdminUserName);
IF @UserId IS NULL THROW 52193, N'Không có tài khoản @AdminUserName ở adm.User. Không có gì bị đổi.', 1;

DECLARE @Now datetime2 = DATEADD(HOUR, 7, SYSUTCDATETIME());   -- giờ Việt Nam (cùng quy ước các script khác)
DECLARE @OtherDetailBefore int = (SELECT COUNT(*) FROM adm.RoleDetail d JOIN adm.Role r ON r.Id = d.RoleId WHERE r.AppId <> @AppId);

-- Đơn vị của phần mềm (khoá tìm: AppId + Code). Cha tính theo mã cha ('' = không cha).
DECLARE @Units TABLE (Code nvarchar(64) NOT NULL, Name nvarchar(256) NOT NULL, ParentCode nvarchar(64) NULL, UnitType int NOT NULL, IsSys bit NOT NULL, Note nvarchar(500) NULL, GiveRole bit NOT NULL);
INSERT @Units (Code, Name, ParentCode, UnitType, IsSys, Note, GiveRole) VALUES
    (N'',     N'Hệ thống',                NULL,   1, 1, N'Đơn vị gốc của hệ thống (khuôn như phần mềm khác); không gắn khách sạn.', 0),
    (N'HO',   N'Văn phòng công ty',       NULL,   0, 0, N'Cấp công ty — nơi quản trị làm việc khi chưa chọn khách sạn; KHÔNG gắn khách sạn.', 1),
    (N'KS01', N'Khách sạn mẫu 1',         N'HO',  0, 0, N'Đơn vị mẫu: chọn khi thêm khách sạn (K77) — đổi tên ở màn Đơn vị của SSO.', 1),
    (N'KS02', N'Khách sạn mẫu 2',         N'HO',  0, 0, N'Đơn vị mẫu thứ hai (thử nhiều khách sạn).', 1);

PRINT N'CSDL: ' + DB_NAME() + CASE WHEN @DryRun = 1 THEN N'  [CHẠY THỬ — sẽ ROLLBACK]' ELSE N'  [CHẠY THẬT]' END;
PRINT N'Phần mềm: ' + @AppCode + N' (adm.App.Id = ' + CAST(@AppId AS nvarchar(10)) + N') · ' + CAST(@ActionCount AS nvarchar(10)) + N' hành động · tài khoản ' + @AdminUserName + N' (Id ' + CAST(@UserId AS nvarchar(10)) + N')';

BEGIN TRAN;

-- 1. Đơn vị RIÊNG của phần mềm
DECLARE @DeptAdded int = 0;
-- 1a. thêm đơn vị chưa có (theo AppId + Code); cha để NULL trước, gắn ở 1b
INSERT INTO adm.Department (Code, Name, ParentId, [Type], Note, IsSystem, [Status], CreatedDate, CreatedUser, AppId)
SELECT u.Code, u.Name, NULL, u.UnitType, u.Note, u.IsSys, 1, @Now, @CreatedUser, @AppId
FROM @Units u WHERE NOT EXISTS (SELECT 1 FROM adm.Department d WHERE d.AppId = @AppId AND d.Code = u.Code);
SET @DeptAdded = @@ROWCOUNT;
-- 1b. gắn cha cho đơn vị vừa thêm (ParentId còn NULL) theo mã cha
UPDATE d SET ParentId = p.Id
FROM adm.Department d
JOIN @Units u ON u.Code = d.Code AND d.AppId = @AppId
JOIN adm.Department p ON p.AppId = @AppId AND p.Code = u.ParentCode
WHERE u.ParentCode IS NOT NULL AND d.ParentId IS NULL AND d.CreatedDate = @Now;
DECLARE @UnitCount int = (SELECT COUNT(*) FROM @Units);
PRINT N'1. adm.Department: thêm ' + CAST(@DeptAdded AS nvarchar(10)) + N' / ' + CAST(@UnitCount AS nvarchar(10)) + N' đơn vị của phần mềm (đã có thì giữ nguyên)';

-- 2. Vai trò
DECLARE @RoleAdded int = 0, @RoleId int;
IF NOT EXISTS (SELECT 1 FROM adm.Role WHERE AppId = @AppId AND Code = @RoleCode)
BEGIN
    INSERT INTO adm.Role (Code, Name, NormalizedName, Description, Icon, [Type], IsSystem, AppId, ConcurrencyStamp, CreatedUser, CreatedDate)
    VALUES (@RoleCode, @RoleName, UPPER(@RoleName), @RoleDescription, @RoleIcon, 0, 0, @AppId, CONVERT(nvarchar(36), NEWID()), @CreatedUser, @Now);
    SET @RoleAdded = 1;
END
SELECT @RoleId = Id FROM adm.Role WHERE AppId = @AppId AND Code = @RoleCode;
PRINT N'2. adm.Role: ' + CASE WHEN @RoleAdded = 1 THEN N'thêm vai trò ' ELSE N'đã có vai trò ' END + @RoleCode + N' (Id ' + CAST(@RoleId AS nvarchar(10)) + N')';

-- 3. Vai trò thuộc các đơn vị được phép (GiveRole = 1)
INSERT INTO adm.DepartmentRole (DepartmentId, RoleId, CreatedUser, CreatedDate, AppId)
SELECT d.Id, @RoleId, @CreatedUser, @Now, @AppId
FROM @Units u JOIN adm.Department d ON d.AppId = @AppId AND d.Code = u.Code
WHERE u.GiveRole = 1 AND NOT EXISTS (SELECT 1 FROM adm.DepartmentRole x WHERE x.DepartmentId = d.Id AND x.RoleId = @RoleId);
DECLARE @DeptRoleAdded int = @@ROWCOUNT;
PRINT N'3. adm.DepartmentRole: thêm ' + CAST(@DeptRoleAdded AS nvarchar(10)) + N' (HO, KS01, KS02 ↔ ' + @RoleCode + N')';

-- 4. Cấp MỌI hành động của app cho vai trò
INSERT INTO adm.RoleDetail (ActionId, RoleId)
SELECT a.Id, @RoleId FROM adm.RoleAction a
WHERE a.AppId = @AppId AND NOT EXISTS (SELECT 1 FROM adm.RoleDetail d WHERE d.RoleId = @RoleId AND d.ActionId = a.Id);
DECLARE @DetailAdded int = @@ROWCOUNT;
PRINT N'4. adm.RoleDetail: cấp thêm ' + CAST(@DetailAdded AS nvarchar(10)) + N' / ' + CAST(@ActionCount AS nvarchar(10)) + N' hành động cho ' + @RoleCode;

-- 5. Gán tài khoản vào vai trò ở các đơn vị
INSERT INTO adm.UserRoleDepartment (UserId, RoleId, DepartmentId)
SELECT @UserId, @RoleId, d.Id
FROM @Units u JOIN adm.Department d ON d.AppId = @AppId AND d.Code = u.Code
WHERE u.GiveRole = 1 AND NOT EXISTS (SELECT 1 FROM adm.UserRoleDepartment x WHERE x.UserId = @UserId AND x.RoleId = @RoleId AND x.DepartmentId = d.Id);
DECLARE @UrdAdded int = @@ROWCOUNT;
DECLARE @UrAdded int = 0;
IF NOT EXISTS (SELECT 1 FROM adm.UserRole WHERE UserId = @UserId AND RoleId = @RoleId)
BEGIN
    INSERT INTO adm.UserRole (UserId, RoleId) VALUES (@UserId, @RoleId);
    SET @UrAdded = 1;
END
PRINT N'5. Gán tài khoản ' + @AdminUserName + N': UserRoleDepartment +' + CAST(@UrdAdded AS nvarchar(10)) + N' · UserRole +' + CAST(@UrAdded AS nvarchar(10));

-- 6. Dọn dòng SAI (bản đầu của script này): của vai trò này nhưng trỏ đơn vị KHÔNG thuộc phần mềm
DELETE FROM adm.DepartmentRole
WHERE RoleId = @RoleId AND AppId = @AppId AND DepartmentId NOT IN (SELECT Id FROM adm.Department WHERE AppId = @AppId);
DECLARE @DeptRoleDeleted int = @@ROWCOUNT;
DELETE FROM adm.UserRoleDepartment
WHERE RoleId = @RoleId AND DepartmentId NOT IN (SELECT Id FROM adm.Department WHERE AppId = @AppId);
DECLARE @UrdDeleted int = @@ROWCOUNT;
PRINT N'6. Dọn dòng sai: xoá DepartmentRole ' + CAST(@DeptRoleDeleted AS nvarchar(10)) + N' · UserRoleDepartment ' + CAST(@UrdDeleted AS nvarchar(10)) + N' (trỏ đơn vị của phần mềm khác)';

-- 7. Kiểm lại
DECLARE @Granted int = (SELECT COUNT(*) FROM adm.RoleDetail d JOIN adm.RoleAction a ON a.Id = d.ActionId WHERE d.RoleId = @RoleId AND a.AppId = @AppId);
IF @Granted <> @ActionCount THROW 52194, N'Kiểm lại cuối: vai trò chưa có đủ hành động của phần mềm. ROLLBACK.', 1;
DECLARE @OtherDetailAfter int = (SELECT COUNT(*) FROM adm.RoleDetail d JOIN adm.Role r ON r.Id = d.RoleId WHERE r.AppId <> @AppId);
IF @OtherDetailAfter <> @OtherDetailBefore THROW 52195, N'RoleDetail của phần mềm khác bị đổi — không được phép. ROLLBACK.', 1;
DECLARE @ScimUsers int = (SELECT COUNT(DISTINCT urd.UserId) FROM adm.UserRoleDepartment urd
                          JOIN adm.Role r ON r.Id = urd.RoleId JOIN adm.Department d ON d.Id = urd.DepartmentId
                          WHERE r.AppId = @AppId AND d.AppId = @AppId AND d.[Status] = 1);   -- ĐÚNG truy vấn SsoAppAccessResolver.UserIdsWithRoleInApp
IF @ScimUsers < 1 THROW 52196, N'Sau script vẫn không có tài khoản nào thuộc phần mềm theo truy vấn SCIM (role.AppId = dept.AppId = phần mềm, đơn vị Status = 1). ROLLBACK.', 1;
PRINT N'7. Kiểm lại: ' + @RoleCode + N' có ' + CAST(@Granted AS nvarchar(10)) + N' / ' + CAST(@ActionCount AS nvarchar(10)) + N' hành động; ' + CAST(@ScimUsers AS nvarchar(10)) + N' tài khoản thuộc phần mềm theo truy vấn SCIM; RoleDetail của phần mềm khác không đổi (' + CAST(@OtherDetailAfter AS nvarchar(10)) + N' dòng).';
PRINT N'TỔNG: đơn vị +' + CAST(@DeptAdded AS nvarchar(10)) + N' · vai trò +' + CAST(@RoleAdded AS nvarchar(10)) + N' · đơn vị-vai trò +' + CAST(@DeptRoleAdded AS nvarchar(10)) + N' · cấp quyền +' + CAST(@DetailAdded AS nvarchar(10)) + N' · gán tài khoản +' + CAST(@UrdAdded AS nvarchar(10)) + N' · dọn dòng sai -' + CAST(@DeptRoleDeleted + @UrdDeleted AS nvarchar(10));

IF @DryRun = 1
BEGIN
    ROLLBACK TRAN;
    PRINT N'>>> CHẠY THỬ (@DryRun = 1): đã ROLLBACK, CSDL KHÔNG đổi. Duyệt các dòng trên rồi đặt @DryRun = 0 để chạy thật.';
END
ELSE
BEGIN
    COMMIT TRAN;
    PRINT N'>>> ĐÃ CHẠY THẬT (COMMIT). Đồng bộ SSO của PMS sẽ kéo đơn vị / vai trò / người dùng về (≤ 5 phút); khởi động lại API SSO nếu SSO giữ cache quyền / menu.';
END

-- ── Ghi sổ — NGOÀI giao dịch; chỉ khi chạy thật; thời gian = giờ Việt Nam ──
IF @DryRun = 0 AND OBJECT_ID(N'adm.SchemaVersion', N'U') IS NOT NULL
BEGIN
    UPDATE adm.SchemaVersion SET LastAppliedAt = DATEADD(HOUR, 7, SYSUTCDATETIME()), RunCount = RunCount + 1, AppliedBy = SUSER_SNAME(), HostName = HOST_NAME()
    WHERE Script = N'2026-11-22_sso-065_hms-vai-tro-quan-tri.sql';
    IF @@ROWCOUNT = 0
        INSERT INTO adm.SchemaVersion (Script, AppVersion, AppliedAt, LastAppliedAt)
        VALUES (N'2026-11-22_sso-065_hms-vai-tro-quan-tri.sql', @AppVersion, DATEADD(HOUR, 7, SYSUTCDATETIME()), DATEADD(HOUR, 7, SYSUTCDATETIME()));
END

/* ── Rollback (KHÔNG tự chạy; chỉ khi dev duyệt — gỡ vai trò + đơn vị khởi tạo của MỘT phần mềm; thay <AppId> bằng adm.App.Id của @AppCode, <RoleId> bằng Id vai trò @RoleCode của app đó) ──
   BEGIN TRAN;
     DELETE FROM adm.UserRoleDepartment WHERE RoleId = <RoleId>;
     DELETE FROM adm.UserRole           WHERE RoleId = <RoleId>;
     DELETE FROM adm.RoleDetail         WHERE RoleId = <RoleId>;
     DELETE FROM adm.DepartmentRole     WHERE RoleId = <RoleId> AND AppId = <AppId>;
     DELETE FROM adm.Role               WHERE Id = <RoleId> AND AppId = <AppId>;
     DELETE FROM adm.Department         WHERE AppId = <AppId> AND Code IN (N'', N'HO', N'KS01', N'KS02') AND CreatedUser = 0;   -- CHỈ khi chưa có dữ liệu nào dùng các đơn vị này
     DELETE FROM adm.SchemaVersion      WHERE Script = N'2026-11-22_sso-065_hms-vai-tro-quan-tri.sql';
   COMMIT TRAN; */
