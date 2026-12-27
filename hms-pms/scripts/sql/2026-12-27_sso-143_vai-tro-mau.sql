/*
   2026-12-27 — sso-143 (PMS): TẠO SÁU VAI TRÒ MẪU của phần mềm hms và cấp quyền theo bảng dev duyệt 27/12/2026 (A-237 mục 1).
   Nguồn: _contracts/_plan/vai-tro-mau.json (bản đọc: vai-tro-mau.md). Số quyền: LE_TAN 85 · THU_NGAN 32 · KE_TOAN 68 · QUAN_LY 180 · BUONG_PHONG 3 · KHO 26.
   Vì sao: trước đây chỉ có «Quản trị viên» giữ mọi quyền, nên người thu tiền cũng tự huỷ giao dịch và mở lại ngày được.

   ⛔ CHỈ chạy trên CSDL của máy chủ SSO. Sửa @ConfirmDb = đúng tên CSDL SSO; kiểm bằng @DryRun = 1 rồi đặt 0. SAO LƯU trước khi chạy thật.
   Điều kiện trước: đã chạy các script đăng ký chức năng của PMS tới sso-141.
   Nhóm: A (CHỈ THÊM: adm.Role, adm.RoleDetail, adm.DepartmentRole). MỘT giao dịch. Chạy lặp an toàn: CÓ — vai trò đã có mã thì GIỮ NGUYÊN,
         không thêm bớt quyền, vì khách sạn có thể đã chỉnh vai trò đó ở màn Vai trò.
   LÀM GÌ: 1 tạo vai trò còn thiếu · 2 cấp quyền cho vai trò VỪA TẠO · 3 gắn vai trò vừa tạo vào từng khách sạn (đơn vị đang dùng QUAN_TRI, trừ đơn vị gốc)
           · 4 kiểm lại · 5 ghi sổ.
   KHÔNG LÀM: không gán tài khoản nào vào vai trò (gán ở màn Người dùng của SSO); không đổi QUAN_TRI, HMS_SYSTEM, HMS_LOG.
   Khách sạn thêm SAU khi chạy: gắn vai trò cho đơn vị mới ở màn Đơn vị của SSO.
   MÃ LỖI: 52001 sai bảng mã · 52002 chạy nhầm CSDL · 52003 chưa xác nhận CSDL · 52181 không có phần mềm · 52191 có quyền chưa đăng ký ·
           52192 chưa có QUAN_TRI · 52193 trùng tên vai trò · 52194 kiểm lại cuối sai số quyền · 52195 quyền ngoài phạm vi bị đổi.

   Chạy (ở thư mục repo hms-pms):  sqlcmd -S <máy> -d <CSDL SSO> -E -b -I -f 65001 -i scripts\sql\2026-12-27_sso-143_vai-tro-mau.sql
   Rollback (KHÔNG tự chạy): khối cuối tệp.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
IF UNICODE(N'ồ') <> 7891 THROW 52001, N'Sai bang ma: chay lai bang sqlcmd -f 65001 -i <file>', 1;
IF OBJECT_ID(N'adm.App', N'U') IS NULL OR OBJECT_ID(N'adm.Role', N'U') IS NULL OR OBJECT_ID(N'adm.RoleDetail', N'U') IS NULL OR OBJECT_ID(N'adm.RoleAction', N'U') IS NULL
   OR OBJECT_ID(N'adm.DepartmentRole', N'U') IS NULL OR OBJECT_ID(N'adm.Department', N'U') IS NULL
    THROW 52002, N'Chạy nhầm CSDL hoặc thiếu bảng: script chỉ chạy trên CSDL của máy chủ SSO.', 1;

DECLARE @ConfirmDb   sysname       = N'';
DECLARE @DryRun      bit           = 1;                  -- MẶC ĐỊNH 1 = chạy thử (làm hết rồi ROLLBACK) · duyệt xong đặt 0
DECLARE @AppCode     nvarchar(64)  = N'hms';
DECLARE @AppVersion  nvarchar(20)  = N'0.1.0';
DECLARE @CreatedUser int           = 0;                  -- 0 = hệ thống / script

IF @ConfirmDb = N'' OR DB_NAME() <> @ConfirmDb
    THROW 52003, N'CHƯA XÁC NHẬN CSDL: sửa @ConfirmDb = đúng tên CSDL SSO. Không có gì bị đổi.', 1;

DECLARE @AppId int = (SELECT Id FROM adm.App WHERE Code = @AppCode);
IF @AppId IS NULL THROW 52181, N'Không có phần mềm mã @AppCode.', 1;
DECLARE @AdminRoleId int = (SELECT Id FROM adm.[Role] WHERE AppId = @AppId AND Code = N'QUAN_TRI');
IF @AdminRoleId IS NULL THROW 52192, N'Chưa có vai trò QUAN_TRI của phần mềm (chạy sso-065 trước).', 1;

-- Vai trò: (mã, tên, biểu tượng, mô tả, số quyền phải có)
DECLARE @R TABLE (Code nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL PRIMARY KEY, Name nvarchar(512) COLLATE DATABASE_DEFAULT NOT NULL, Icon nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL,
                  Descr nvarchar(1000) COLLATE DATABASE_DEFAULT NOT NULL, Expected int NOT NULL);
INSERT @R (Code, Name, Icon, Descr, Expected) VALUES
    (N'LE_TAN', N'Lễ tân', N'concierge', N'Đặt phòng, nhận và trả phòng, thu tiền của khách, mở và đóng ca của mình, khai báo lưu trú, ghi khiếu nại, đóng ngày ca đêm.', 85),
    (N'THU_NGAN', N'Thu ngân', N'point_of_sale', N'Ghi dịch vụ, tính tiền phòng, thu và hoàn tiền, huỷ giao dịch ghi sai, mở và đóng ca của mình. Chỉ xem đơn đặt phòng.', 32),
    (N'KE_TOAN', N'Kế toán', N'calculate', N'Lập, ký, phát hành và huỷ hoá đơn điện tử; thu công nợ đối tác; điều chỉnh sổ sau trả phòng hoặc sau đóng ngày; xem mọi báo cáo.', 68),
    (N'QUAN_LY', N'Quản lý', N'supervisor_account', N'Mọi việc của lễ tân, thu ngân và kho, cộng phần duyệt và các việc nhạy cảm: duyệt ca, giảm giá, sửa giá đêm, mở lại ngày, khoá phòng, sửa bảng giá. Xem mọi báo cáo.', 180),
    (N'BUONG_PHONG', N'Buồng phòng', N'cleaning_services', N'Xem phòng nào cần dọn và đổi trạng thái buồng. Không thấy tiền; ở Sơ đồ phòng vẫn thấy tên khách và số điện thoại người đặt.', 3),
    (N'KHO', N'Kho', N'warehouse', N'Nhập kho, chuyển kho, kiểm kê, khai sản phẩm. Không tự duyệt phiếu kiểm kê của mình.', 26);

-- Quyền: (mã vai trò, chức năng, các hành động cách nhau dấu phẩy)
DECLARE @G TABLE (RoleCode nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL, ControllerId nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL, Actions nvarchar(2000) COLLATE DATABASE_DEFAULT NOT NULL,
                  PRIMARY KEY (RoleCode, ControllerId));
INSERT @G (RoleCode, ControllerId, Actions) VALUES
    -- Lễ tân
    (N'LE_TAN', N'Reservation', N'Index,Export,Detail,Create,AssignRoom,CheckIn,ManageGuest,Edit,AddRoom,EditRoom,ChangePriceGroup,ChangePartner,ChangeRoomType,ChangeRoom,CheckOut,Cancel,NoShow,ChargeCancelFee,UndoCheckIn,UndoCheckOut,UndoCancel,BatchPreview,BatchRun,BatchRetry,BatchLog,SuggestRooms,ImportGuestsPreview,ImportGuestsApply'),
    (N'LE_TAN', N'RoomPlan', N'Index,CreateReservation'),
    (N'LE_TAN', N'Housekeeping', N'Index,Update'),
    (N'LE_TAN', N'RoomBlock', N'Index'),
    (N'LE_TAN', N'Customer', N'Index,Detail,Create,Edit,Delete,Copy'),
    (N'LE_TAN', N'Partner', N'Index,Edit'),
    (N'LE_TAN', N'Folio', N'Index,Detail,SavePageInfo,ClearPageInfo,PostService,PostPayment,PostPaymentAllBills,PostRoomCharge,MoveTransaction,ReceiptView,ReceiptPrint,CheckoutCondition'),
    (N'LE_TAN', N'Shift', N'Index,Detail,Open,Close,WithdrawClose'),
    (N'LE_TAN', N'ShiftCashMovement', N'Index,Detail,Add,Void'),
    (N'LE_TAN', N'Declaration', N'Index,Detail,Export,Confirm,ReportError,Retry,Redeclare'),
    (N'LE_TAN', N'Complaint', N'Index,Detail,Create,Edit,Start,Resolve,Reopen'),
    (N'LE_TAN', N'NightAudit', N'Index,Detail,CloseDay'),
    (N'LE_TAN', N'NotificationLog', N'Index,Detail,Resend'),
    (N'LE_TAN', N'TicketPriceForDay', N'Index'),
    (N'LE_TAN', N'TicketPriceForHour', N'Index'),
    (N'LE_TAN', N'TicketPriceEarlyLate', N'Index'),
    -- Thu ngân
    (N'THU_NGAN', N'Reservation', N'Index,Detail'),
    (N'THU_NGAN', N'RoomPlan', N'Index'),
    (N'THU_NGAN', N'Customer', N'Index,Detail'),
    (N'THU_NGAN', N'Folio', N'Index,Detail,SavePageInfo,ClearPageInfo,PostService,PostPayment,CancelTransaction,MoveTransaction,ReceiptView,ReceiptPrint,CheckoutCondition,PostPaymentAllBills,PostRoomCharge'),
    (N'THU_NGAN', N'Shift', N'Index,Detail,Open,Close,WithdrawClose'),
    (N'THU_NGAN', N'ShiftCashMovement', N'Index,Detail,Add,Void'),
    (N'THU_NGAN', N'EInvoice', N'Index,Detail'),
    (N'THU_NGAN', N'PartnerReceipt', N'Index,Detail'),
    (N'THU_NGAN', N'NightAudit', N'Index'),
    -- Kế toán
    (N'KE_TOAN', N'EInvoice', N'Index,CreateDraft,Detail,Export,DeleteDraft,Sign,Issue,CancelSigned,CancelIssued'),
    (N'KE_TOAN', N'EInvoiceLog', N'Index,Detail,LogIndex,Locks'),
    (N'KE_TOAN', N'EInvoiceProvider', N'Index'),
    (N'KE_TOAN', N'PartnerReceipt', N'Index,Export,Detail,Create,Reverse'),
    (N'KE_TOAN', N'Partner', N'Index,Edit,Export'),
    (N'KE_TOAN', N'PartnerGroup', N'Index'),
    (N'KE_TOAN', N'Folio', N'Index,Detail,SavePageInfo,Adjust,ReceiptView,ReceiptPrint,CheckoutCondition'),
    (N'KE_TOAN', N'Reservation', N'Index,Detail,Export'),
    (N'KE_TOAN', N'Customer', N'Index,Detail'),
    (N'KE_TOAN', N'Shift', N'Index,Detail'),
    (N'KE_TOAN', N'ShiftCashMovement', N'Index,Detail'),
    (N'KE_TOAN', N'NightAudit', N'Index,Detail'),
    (N'KE_TOAN', N'RevenueReport', N'Index,Detail,Reconciliation,ReconciliationExport,Export,Print'),
    (N'KE_TOAN', N'OperationsReport', N'Index,Detail,Export,Print'),
    (N'KE_TOAN', N'GuestReport', N'Index,Detail,Export,Print'),
    (N'KE_TOAN', N'ReportCenter', N'Index,View'),
    (N'KE_TOAN', N'Stock', N'Index'),
    (N'KE_TOAN', N'StockMovement', N'Index,Detail'),
    (N'KE_TOAN', N'StockReceipt', N'Index,Detail'),
    (N'KE_TOAN', N'StockReconciliation', N'Index,Detail'),
    (N'KE_TOAN', N'StockCount', N'Index,Detail'),
    (N'KE_TOAN', N'StockTransfer', N'Index,Detail'),
    -- Quản lý
    (N'QUAN_LY', N'Reservation', N'Index,Export,Detail,Create,AssignRoom,CheckIn,ManageGuest,Edit,AddRoom,EditRoom,ChangePriceGroup,ChangePartner,ChangeRoomType,ChangeRoom,CheckOut,Cancel,NoShow,ChargeCancelFee,UndoCheckIn,UndoCheckOut,UndoCancel,BatchPreview,BatchRun,BatchRetry,BatchLog,SuggestRooms,ImportGuestsPreview,ImportGuestsApply,EditRoomPrice'),
    (N'QUAN_LY', N'RoomPlan', N'Index,CreateReservation'),
    (N'QUAN_LY', N'Housekeeping', N'Index,Update'),
    (N'QUAN_LY', N'RoomBlock', N'Index,Create,Extend,Close,BatchCreate,Export'),
    (N'QUAN_LY', N'Customer', N'Index,Detail,Create,Edit,Delete,Export,Copy'),
    (N'QUAN_LY', N'Partner', N'Edit,Index,Delete,Export'),
    (N'QUAN_LY', N'PartnerGroup', N'Index,Edit,Export'),
    (N'QUAN_LY', N'Folio', N'Index,Detail,SavePageInfo,ClearPageInfo,PostService,PostCompensation,PostDiscount,PostPayment,CancelTransaction,MoveTransaction,ReceiptView,ReceiptPrint,CheckoutCondition,PostPaymentOnBehalf,PostPaymentAllBills,PostRoomCharge,Adjust'),
    (N'QUAN_LY', N'Shift', N'Index,Close,Detail,Open,WithdrawClose,Approve,Reject,ForceClose'),
    (N'QUAN_LY', N'ShiftCashMovement', N'Index,Detail,Add,Void,Confirm,Reject'),
    (N'QUAN_LY', N'Declaration', N'Index,Detail,Export,Confirm,ReportError,Retry,Redeclare'),
    (N'QUAN_LY', N'Complaint', N'Index,Detail,Compensate,Create,Edit,Start,Resolve,Reopen'),
    (N'QUAN_LY', N'NightAudit', N'Index,Detail,CloseDay,ReopenDay,SetDate,ScanIndex,ScanRun,ScanExport'),
    (N'QUAN_LY', N'NotificationLog', N'Index,Detail,Resend,Schedule,RunNow,Alerts,MarkSeen'),
    (N'QUAN_LY', N'EInvoice', N'Index,Detail,Export'),
    (N'QUAN_LY', N'EInvoiceLog', N'Index,Detail'),
    (N'QUAN_LY', N'PartnerReceipt', N'Index,Detail,Export'),
    (N'QUAN_LY', N'RevenueReport', N'Index,Detail,Reconciliation,ReconciliationExport,Export,Print'),
    (N'QUAN_LY', N'OperationsReport', N'Index,Detail,Export,Print'),
    (N'QUAN_LY', N'GuestReport', N'Index,Detail,Export,Print'),
    (N'QUAN_LY', N'ReportCenter', N'Index,View'),
    (N'QUAN_LY', N'Stock', N'Index'),
    (N'QUAN_LY', N'StockMovement', N'Index,Detail'),
    (N'QUAN_LY', N'StockReceipt', N'Index,Detail,Create,Cancel'),
    (N'QUAN_LY', N'StockReconciliation', N'Index,Detail'),
    (N'QUAN_LY', N'StockIntegrity', N'Index'),
    (N'QUAN_LY', N'StockCount', N'Index,Detail,Create,Edit,Delete,Post,Approve,Reject'),
    (N'QUAN_LY', N'StockTransfer', N'Index,Detail,Create'),
    (N'QUAN_LY', N'StockSetting', N'Edit'),
    (N'QUAN_LY', N'TicketPriceForDay', N'Index,Edit'),
    (N'QUAN_LY', N'TicketPriceForHour', N'Index,Edit'),
    (N'QUAN_LY', N'TicketPriceEarlyLate', N'Index,Edit'),
    (N'QUAN_LY', N'Hotel', N'Index,Detail'),
    (N'QUAN_LY', N'Room', N'Index'),
    (N'QUAN_LY', N'RoomType', N'Index'),
    (N'QUAN_LY', N'Service', N'Index'),
    (N'QUAN_LY', N'Product', N'Index,Edit,EditPricing,Export'),
    (N'QUAN_LY', N'Warehouse', N'Index,Edit'),
    (N'QUAN_LY', N'MeasureUnit', N'Index,Edit'),
    (N'QUAN_LY', N'ShiftDefinition', N'Index'),
    -- Buồng phòng
    (N'BUONG_PHONG', N'Housekeeping', N'Index,Update'),
    (N'BUONG_PHONG', N'RoomPlan', N'Index'),
    -- Kho
    (N'KHO', N'Stock', N'Index'),
    (N'KHO', N'StockMovement', N'Index,Detail'),
    (N'KHO', N'StockReceipt', N'Index,Detail,Create,Cancel'),
    (N'KHO', N'StockReconciliation', N'Index,Detail'),
    (N'KHO', N'StockIntegrity', N'Index'),
    (N'KHO', N'StockTransfer', N'Index,Detail,Create'),
    (N'KHO', N'StockCount', N'Index,Detail,Create,Edit,Delete,Post'),
    (N'KHO', N'Product', N'Index,Edit,Export'),
    (N'KHO', N'Warehouse', N'Index,Edit'),
    (N'KHO', N'MeasureUnit', N'Index,Edit');

DECLARE @Need TABLE (RoleCode nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL, ControllerId nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL, ActionName nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL,
                     ActionId int NULL, PRIMARY KEY (RoleCode, ControllerId, ActionName));
INSERT @Need (RoleCode, ControllerId, ActionName) SELECT g.RoleCode, g.ControllerId, LTRIM(RTRIM(s.value)) FROM @G g CROSS APPLY STRING_SPLIT(g.Actions, N',') s;
UPDATE n SET ActionId = a.Id FROM @Need n JOIN adm.RoleAction a ON a.AppId = @AppId AND a.ControllerId = n.ControllerId COLLATE DATABASE_DEFAULT AND a.ActionName = n.ActionName COLLATE DATABASE_DEFAULT;
IF EXISTS (SELECT 1 FROM @Need WHERE ActionId IS NULL)
BEGIN
    SELECT DISTINCT N'CHƯA ĐĂNG KÝ' AS CanhBao, ControllerId, ActionName FROM @Need WHERE ActionId IS NULL ORDER BY ControllerId, ActionName;
    THROW 52191, N'Có quyền chưa đăng ký ở adm.RoleAction (xem danh sách vừa in) — chạy các script đăng ký chức năng của PMS trước. Không có gì bị đổi.', 1;
END
IF EXISTS (SELECT 1 FROM @R r JOIN adm.[Role] x ON x.AppId = @AppId AND x.NormalizedName = UPPER(r.Name) COLLATE DATABASE_DEFAULT AND ISNULL(x.Code, N'') <> r.Code COLLATE DATABASE_DEFAULT)
BEGIN
    SELECT x.Id, x.Code, x.Name FROM @R r JOIN adm.[Role] x ON x.AppId = @AppId AND x.NormalizedName = UPPER(r.Name) COLLATE DATABASE_DEFAULT AND ISNULL(x.Code, N'') <> r.Code COLLATE DATABASE_DEFAULT;
    THROW 52193, N'Phần mềm đã có vai trò KHÁC trùng tên (xem danh sách vừa in) — đổi tên một bên rồi chạy lại. Không có gì bị đổi.', 1;
END

DECLARE @Now datetime2 = DATEADD(HOUR, 7, SYSUTCDATETIME());   -- giờ Việt Nam (cùng quy ước các script khác)
DECLARE @DetailBefore int = (SELECT COUNT(*) FROM adm.RoleDetail), @DeptBefore int = (SELECT COUNT(*) FROM adm.DepartmentRole);
PRINT N'CSDL: ' + DB_NAME() + CASE WHEN @DryRun = 1 THEN N'  [CHẠY THỬ — sẽ ROLLBACK]' ELSE N'  [CHẠY THẬT]' END;

BEGIN TRAN;

-- 1. Vai trò còn thiếu
DECLARE @New TABLE (Id int NOT NULL PRIMARY KEY, Code nvarchar(100) COLLATE DATABASE_DEFAULT NOT NULL);
INSERT adm.[Role] (Code, Icon, [Description], [Type], Name, NormalizedName, ConcurrencyStamp, CreatedUser, CreatedDate, IsSystem, AppId)
OUTPUT INSERTED.Id, INSERTED.Code INTO @New (Id, Code)
SELECT r.Code, r.Icon, r.Descr, 0, r.Name, UPPER(r.Name), CONVERT(nvarchar(36), NEWID()), @CreatedUser, @Now, 0, @AppId
FROM @R r WHERE NOT EXISTS (SELECT 1 FROM adm.[Role] x WHERE x.AppId = @AppId AND x.Code = r.Code COLLATE DATABASE_DEFAULT);
DECLARE @nRole int = @@ROWCOUNT;
DECLARE @nAll int = (SELECT COUNT(*) FROM @R);
PRINT N'1. adm.Role: thêm ' + CAST(@nRole AS nvarchar(10)) + N' / ' + CAST(@nAll AS nvarchar(10)) + N' vai trò (đã có thì giữ nguyên cả quyền)';

-- 2. Quyền, CHỈ cho vai trò vừa tạo
INSERT adm.RoleDetail (RoleId, ActionId) SELECT n.Id, d.ActionId FROM @New n JOIN @Need d ON d.RoleCode = n.Code;
DECLARE @nGrant int = @@ROWCOUNT;
PRINT N'2. adm.RoleDetail: cấp ' + CAST(@nGrant AS nvarchar(10)) + N' quyền';

-- 3. Gắn vai trò vừa tạo vào từng khách sạn
INSERT adm.DepartmentRole (DepartmentId, RoleId, CreatedUser, CreatedDate, AppId)
SELECT d.Id, n.Id, @CreatedUser, @Now, @AppId
FROM adm.DepartmentRole x JOIN adm.Department d ON d.Id = x.DepartmentId AND d.AppId = @AppId AND d.IsSystem = 0 AND d.[Status] = 1 AND d.ParentId IS NOT NULL
CROSS JOIN @New n WHERE x.RoleId = @AdminRoleId;
DECLARE @nDept int = @@ROWCOUNT;
PRINT N'3. adm.DepartmentRole: thêm ' + CAST(@nDept AS nvarchar(10)) + N' dòng (vai trò × khách sạn)';

-- 4. Kiểm lại
IF EXISTS (SELECT 1 FROM @New n JOIN @R r ON r.Code = n.Code WHERE r.Expected <> (SELECT COUNT(*) FROM adm.RoleDetail d JOIN adm.RoleAction a ON a.Id = d.ActionId AND a.AppId = @AppId WHERE d.RoleId = n.Id))
    THROW 52194, N'Kiểm lại cuối: số quyền của vai trò vừa tạo không khớp bảng. ROLLBACK.', 1;
IF (SELECT COUNT(*) FROM adm.RoleDetail) <> @DetailBefore + @nGrant OR (SELECT COUNT(*) FROM adm.DepartmentRole) <> @DeptBefore + @nDept
    THROW 52195, N'Số dòng quyền đổi ngoài phạm vi. ROLLBACK.', 1;
SELECT r.Code, r.Name, r.Expected AS TheoBang, (SELECT COUNT(*) FROM adm.RoleDetail d WHERE d.RoleId = x.Id) AS DangCo,
       (SELECT COUNT(*) FROM adm.DepartmentRole p WHERE p.RoleId = x.Id) AS SoKhachSan, CASE WHEN n.Id IS NULL THEN N'đã có' ELSE N'mới' END AS TrangThai
FROM @R r JOIN adm.[Role] x ON x.AppId = @AppId AND x.Code = r.Code COLLATE DATABASE_DEFAULT LEFT JOIN @New n ON n.Id = x.Id ORDER BY r.Code;
IF @nRole > 0 AND @nDept = 0 PRINT N'⚠ Chưa có khách sạn nào để gắn: sau khi thêm đơn vị khách sạn, gắn vai trò ở màn Đơn vị của SSO.';
PRINT N'TỔNG: vai trò +' + CAST(@nRole AS nvarchar(10)) + N' · quyền +' + CAST(@nGrant AS nvarchar(10)) + N' · vai trò theo khách sạn +' + CAST(@nDept AS nvarchar(10)) + N' · gán tài khoản 0';

IF @DryRun = 1
BEGIN
    ROLLBACK TRAN;
    PRINT N'>>> CHẠY THỬ (@DryRun = 1): đã ROLLBACK, CSDL KHÔNG đổi.';
END
ELSE
BEGIN
    COMMIT TRAN;
    PRINT N'>>> ĐÃ CHẠY THẬT (COMMIT). Gán tài khoản vào vai trò ở màn Người dùng của SSO; PMS nhận vai trò mới qua đồng bộ (≤ 5 phút).';
END;

IF @DryRun = 0 AND OBJECT_ID(N'adm.SchemaVersion', N'U') IS NOT NULL
BEGIN
    UPDATE adm.SchemaVersion SET LastAppliedAt = DATEADD(HOUR, 7, SYSUTCDATETIME()), RunCount = RunCount + 1, AppliedBy = SUSER_SNAME(), HostName = HOST_NAME()
    WHERE Script = N'2026-12-27_sso-143_vai-tro-mau.sql';
    IF @@ROWCOUNT = 0
        INSERT INTO adm.SchemaVersion (Script, AppVersion, AppliedAt, LastAppliedAt)
        VALUES (N'2026-12-27_sso-143_vai-tro-mau.sql', @AppVersion, DATEADD(HOUR, 7, SYSUTCDATETIME()), DATEADD(HOUR, 7, SYSUTCDATETIME()));
END;

/* ── Rollback (KHÔNG tự chạy; chỉ khi chưa tài khoản nào được gán sáu vai trò này) ──
   BEGIN TRAN;
     DECLARE @AppId int = (SELECT Id FROM adm.App WHERE Code = N'hms');
     DECLARE @Roles TABLE (Id int);
     INSERT @Roles SELECT Id FROM adm.[Role] WHERE AppId = @AppId AND Code IN (N'LE_TAN', N'THU_NGAN', N'KE_TOAN', N'QUAN_LY', N'BUONG_PHONG', N'KHO');
     SELECT UserId, RoleId FROM adm.UserRole WHERE RoleId IN (SELECT Id FROM @Roles);   -- có dòng ⇒ DỪNG
     DELETE FROM adm.DepartmentRole WHERE RoleId IN (SELECT Id FROM @Roles);
     DELETE FROM adm.RoleDetail     WHERE RoleId IN (SELECT Id FROM @Roles);
     DELETE FROM adm.[Role]         WHERE Id IN (SELECT Id FROM @Roles);
     DELETE FROM adm.SchemaVersion  WHERE Script = N'2026-12-27_sso-143_vai-tro-mau.sql';
   COMMIT TRAN; */
