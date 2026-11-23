/*
   2026-11-22 — pms-don-du-lieu-quyen-bphcm (PMS): DỌN dữ liệu quyền của phần mềm BPHCM (app 11) còn nằm SAI CHỖ trong CSDL NGHIỆP VỤ của PMS.
   Vì sao: CSDL PMS (HMS.OPER) từng đồng bộ khi AppId còn trỏ app 11, nên chứa 9 vai trò BP_*, 8 nhóm menu, 36 controller, 166 hành động của BPHCM. Sau khi hms (app 12) có dữ liệu riêng ở SSO và đồng bộ
   Users + Permissions thành công (2026-11-22), đồng bộ đã gỡ 221 dòng cấp quyền (RoleDetail) và ngừng dùng 4 đơn vị của BPHCM, nhưng KHÔNG xoá vai trò / nhóm / controller / hành động vì chúng là dữ liệu danh mục
   (không thuộc phạm vi hms nên cũng không bao giờ bị đồng bộ thêm lại). Script này xoá chúng cho gọn (màn Vai trò của PMS không còn BP_*).

   ⛔ CHỈ CHẠY TRÊN CSDL NGHIỆP VỤ CỦA PHẦN MỀM (HMS.OPER). Cần đọc được CSDL SSO cùng máy chủ ([HMS.SSO]) để xác định dòng nào thuộc app 11 (cột AppId chỉ có ở SSO) — KHÔNG đoán theo tên.
   Nhóm: B (XOÁ dòng — chỉ dòng thuộc app 11 theo SSO). Chạy lặp an toàn: CÓ (lần hai xoá 0 dòng). KHÔNG đụng dòng của hms (app 12) hay nhóm Core (AppId 0).
   Fail-safe: nếu còn dòng phụ thuộc (RoleDetail / DepartmentRole / UserRole / UserRoleDepartment / RoleActionCustom) trỏ tới dòng sắp xoá ⇒ DỪNG (52401), KHÔNG xoá cưỡng bức.
   Giao dịch: MỘT giao dịch (XACT_ABORT ON). MẶC ĐỊNH @DryRun = 1: làm hết rồi ROLLBACK, in số dòng sẽ xoá — duyệt xong đặt 0.
   KHÔNG đụng adm.Department (4 đơn vị BPHCM đã Status = 0, giữ như dòng ngừng dùng) và adm.User.
   Sao lưu: nên có bản sao lưu HMS.OPER trước khi chạy thật (đã có …\Backup\HMS.OPER_sau-nap-danh-muc-va-dong-bo_2026-11-22_0929.bak).

   MÃ LỖI (THROW): 52001 sai bảng mã · 52002 chạy nhầm CSDL / thiếu bảng / không đọc được CSDL SSO · 52003 chưa xác nhận CSDL · 52401 còn dòng phụ thuộc · 52402 số dòng còn lại sau xoá khác kỳ vọng.

   Chạy:  sqlcmd -S <máy> -d <CSDL nghiệp vụ> -E -b -I -f 65001 -i scripts\sql\2026-11-22_pms-don-du-lieu-quyen-bphcm.sql   (SỬA @ConfirmDb; kiểm @DryRun = 1 trước)
   Rollback: khôi phục từ bản sao lưu (không có khối rollback tự động vì là XOÁ dữ liệu đã đồng bộ; nguồn gốc vẫn ở SSO app 11).
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
IF UNICODE(N'ồ') <> 7891 THROW 52001, N'Sai bang ma: chay lai bang sqlcmd -f 65001 -i <file>', 1;
IF OBJECT_ID(N'adm.Role', N'U') IS NULL OR OBJECT_ID(N'adm.RoleGroup', N'U') IS NULL OR OBJECT_ID(N'adm.RoleController', N'U') IS NULL OR OBJECT_ID(N'adm.RoleAction', N'U') IS NULL
   OR OBJECT_ID(N'adm.RoleDetail', N'U') IS NULL OR OBJECT_ID(N'adm.DepartmentRole', N'U') IS NULL OR OBJECT_ID(N'adm.UserRole', N'U') IS NULL
   OR OBJECT_ID(N'adm.UserRoleDepartment', N'U') IS NULL OR OBJECT_ID(N'adm.RoleActionCustom', N'U') IS NULL
   OR OBJECT_ID(N'adm.IdpSession', N'U') IS NOT NULL OR OBJECT_ID(N'adm.App', N'U') IS NOT NULL
    THROW 52002, N'Chạy nhầm CSDL hoặc thiếu bảng: script chỉ chạy trên CSDL NGHIỆP VỤ của PMS (cần adm.Role / RoleGroup / RoleController / RoleAction / RoleDetail / DepartmentRole / UserRole / UserRoleDepartment / RoleActionCustom; KHÔNG được có adm.IdpSession / adm.App của máy chủ SSO). Không có gì bị đổi.', 1;
IF OBJECT_ID(N'[HMS.SSO].adm.RoleAction', N'U') IS NULL
    THROW 52002, N'Không đọc được CSDL SSO ([HMS.SSO]) từ phiên này — cần nó để biết dòng nào thuộc app 11. Không có gì bị đổi.', 1;

-- ⚠ BẮT BUỘC SỬA: đặt đúng tên CSDL nghiệp vụ. Để trống / sai tên → dừng, không đổi gì.
DECLARE @ConfirmDb              sysname       = N'';
DECLARE @DryRun                 bit           = 1;                  -- MẶC ĐỊNH 1 = chạy thử (làm hết rồi ROLLBACK, in số dòng sẽ xoá) · duyệt xong đặt 0 = chạy thật (COMMIT)
DECLARE @OldAppId               int           = 11;                 -- app cần dọn (bphcm)

IF @ConfirmDb = N'' OR DB_NAME() <> @ConfirmDb
    THROW 52003, N'CHƯA XÁC NHẬN CSDL: sửa dòng khai báo @ConfirmDb = đúng tên CSDL nghiệp vụ (đang kết nối CSDL khác hoặc để trống). Không có gì bị đổi.', 1;

-- Tập dòng thuộc app cũ THEO SSO, LOẠI TRỪ mọi Id mà phần mềm GIỮ LẠI (hms) hoặc nhóm lõi (AppId 0) cũng dùng.
-- Lưu ý: RoleController.Id là CHUỖI (vd 'User') nên nhiều phần mềm có controller trùng tên; PMS chỉ giữ MỘT dòng theo Id ⇒ chỉ cần không xoá Id mà hms / lõi dùng. Dòng trùng tên với app KHÁC (1 / 6 / 8) vẫn xoá vì PMS không thuộc các app đó.
DECLARE @KeepAppId int = 12;                                          -- phần mềm của PMS (adm.App.Code = 'hms')
SELECT Id INTO #Roles       FROM [HMS.SSO].adm.Role           WHERE AppId = @OldAppId AND Id NOT IN (SELECT Id FROM [HMS.SSO].adm.Role           WHERE AppId IN (@KeepAppId, 0));
SELECT Id INTO #Groups      FROM [HMS.SSO].adm.RoleGroup      WHERE AppId = @OldAppId AND Id NOT IN (SELECT Id FROM [HMS.SSO].adm.RoleGroup      WHERE AppId IN (@KeepAppId, 0));
SELECT Id INTO #Controllers FROM [HMS.SSO].adm.RoleController WHERE AppId = @OldAppId AND Id NOT IN (SELECT Id FROM [HMS.SSO].adm.RoleController WHERE AppId IN (@KeepAppId, 0));
SELECT Id INTO #Actions     FROM [HMS.SSO].adm.RoleAction     WHERE AppId = @OldAppId AND Id NOT IN (SELECT Id FROM [HMS.SSO].adm.RoleAction     WHERE AppId IN (@KeepAppId, 0));

PRINT N'CSDL: ' + DB_NAME() + CASE WHEN @DryRun = 1 THEN N'  [CHẠY THỬ — sẽ ROLLBACK]' ELSE N'  [CHẠY THẬT]' END + N' · dọn dữ liệu quyền của app ' + CAST(@OldAppId AS nvarchar(10));

-- Fail-safe: còn dòng phụ thuộc trỏ tới dòng sắp xoá thì DỪNG
DECLARE @Dep int =
      (SELECT COUNT(*) FROM adm.RoleDetail d WHERE d.RoleId IN (SELECT Id FROM #Roles) OR d.ActionId IN (SELECT Id FROM #Actions))
    + (SELECT COUNT(*) FROM adm.DepartmentRole x WHERE x.RoleId IN (SELECT Id FROM #Roles))
    + (SELECT COUNT(*) FROM adm.UserRole x WHERE x.RoleId IN (SELECT Id FROM #Roles))
    + (SELECT COUNT(*) FROM adm.UserRoleDepartment x WHERE x.RoleId IN (SELECT Id FROM #Roles))
    + (SELECT COUNT(*) FROM adm.RoleActionCustom x WHERE x.ActionId IN (SELECT Id FROM #Actions));
IF @Dep > 0 THROW 52401, N'Còn dòng phụ thuộc (RoleDetail / DepartmentRole / UserRole / UserRoleDepartment / RoleActionCustom) trỏ tới dòng sắp xoá — dừng, không xoá cưỡng bức. Không có gì bị đổi.', 1;

BEGIN TRAN;
DECLARE @nAction int, @nCtl int, @nGroup int, @nRole int;
DELETE FROM adm.RoleAction     WHERE Id IN (SELECT Id FROM #Actions);     SET @nAction = @@ROWCOUNT;
DELETE FROM adm.RoleController WHERE Id IN (SELECT Id FROM #Controllers); SET @nCtl    = @@ROWCOUNT;
DELETE FROM adm.RoleGroup      WHERE Id IN (SELECT Id FROM #Groups);      SET @nGroup  = @@ROWCOUNT;
DELETE FROM adm.Role           WHERE Id IN (SELECT Id FROM #Roles);       SET @nRole   = @@ROWCOUNT;
PRINT N'1. adm.RoleAction:     xoá ' + CAST(@nAction AS nvarchar(10));
PRINT N'2. adm.RoleController: xoá ' + CAST(@nCtl AS nvarchar(10));
PRINT N'3. adm.RoleGroup:      xoá ' + CAST(@nGroup AS nvarchar(10));
PRINT N'4. adm.Role:           xoá ' + CAST(@nRole AS nvarchar(10));

-- Kiểm lại: không còn dòng thuộc app cũ; phần của phần mềm khác nguyên vẹn
DECLARE @Left int = (SELECT COUNT(*) FROM adm.RoleAction WHERE Id IN (SELECT Id FROM #Actions))
                  + (SELECT COUNT(*) FROM adm.RoleController WHERE Id IN (SELECT Id FROM #Controllers))
                  + (SELECT COUNT(*) FROM adm.RoleGroup WHERE Id IN (SELECT Id FROM #Groups))
                  + (SELECT COUNT(*) FROM adm.Role WHERE Id IN (SELECT Id FROM #Roles));
IF @Left <> 0 THROW 52402, N'Sau khi xoá vẫn còn dòng thuộc app cũ. ROLLBACK.', 1;
DECLARE @aR int = (SELECT COUNT(*) FROM adm.Role), @aG int = (SELECT COUNT(*) FROM adm.RoleGroup), @aC int = (SELECT COUNT(*) FROM adm.RoleController), @aA int = (SELECT COUNT(*) FROM adm.RoleAction);
PRINT N'TỔNG: xoá ' + CAST(@nAction + @nCtl + @nGroup + @nRole AS nvarchar(10)) + N' dòng · còn lại trong PMS: Role ' + CAST(@aR AS nvarchar(10)) + N' · RoleGroup ' + CAST(@aG AS nvarchar(10)) + N' · RoleController ' + CAST(@aC AS nvarchar(10)) + N' · RoleAction ' + CAST(@aA AS nvarchar(10));

IF @DryRun = 1
BEGIN
    ROLLBACK TRAN;
    PRINT N'>>> CHẠY THỬ (@DryRun = 1): đã ROLLBACK, CSDL KHÔNG đổi. Duyệt các dòng trên rồi đặt @DryRun = 0 để chạy thật.';
END
ELSE
BEGIN
    COMMIT TRAN;
    PRINT N'>>> ĐÃ CHẠY THẬT (COMMIT). PMS chỉ còn dữ liệu quyền của hms; đồng bộ SSO sẽ không thêm lại dòng của app 11.';
END
DROP TABLE #Roles; DROP TABLE #Groups; DROP TABLE #Controllers; DROP TABLE #Actions;
