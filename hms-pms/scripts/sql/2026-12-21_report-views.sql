/*
   2026-12-21 — report-views (PMS): TẠO schema rpt và 14 VIEW BÁO CÁO cho «Tạo báo cáo» — báo cáo tự tạo bằng câu truy vấn (lõi D-CORE-205 đợt 5; thiết kế: src/Core/_session/backlog/report-platform.md mục 9.4 và 9.7).
     Quản trị hệ thống viết câu SELECT; máy chủ chạy câu đó bằng tài khoản CSDL CHỈ ĐỌC (xem 2026-12-21_report-reader.sql) chỉ thấy schema rpt, và KHOÁ khách sạn vào phiên kết nối:
       sp_set_session_context @key = N'HotelId', @value = <Id khách sạn>, @read_only = 1.
     MỌI view dưới đây lọc  WHERE HotelId = CAST(SESSION_CONTEXT(N'HotelId') AS int)  — thiếu khoá ⇒ NULL ⇒ KHÔNG ra dòng nào; không view nào có đường không lọc, không view nào nối nhiều bảng (nên không thể lẫn khách sạn).
     Chỉ có cột cần cho báo cáo quản lý. ĐÃ LOẠI mọi cột nhạy cảm (số giấy tờ, điện thoại, email, địa chỉ khách, ngày sinh, thẻ / tài khoản ngân hàng, mã tham chiếu thanh toán, mật khẩu / khoá / cấu hình nhà cung cấp, nhật ký,
     ghi chú tự do). Từng view ghi nguồn bảng + cột đã loại + lý do ngay trong chú thích đầu view (xem được bằng sp_helptext hoặc ở đây).

   DANH SÁCH VIEW (14): Reservation · ReservationRoom · ReservationRoomPrice · Room · RoomType · FolioCharge · FolioPayment · Service · ServiceType · Partner · PartnerGroup · PaymentMethod · BookingStatus · TimeSystem.
     Tên cột giữ đúng tên bảng gốc. Họ tên khách: CHỈ rpt.Reservation.OrdererFullName (tên người đặt) — lý do ở chú thích view; không có bảng Customer / khách lưu trú / người đi cùng nào.
     Không hề có view cho: Customer · ReservationRoomCustomer · StayDeclaration* (giấy tờ, ngày sinh, địa chỉ) · EInvoice* (người mua, mã số thuế, khoá nhà cung cấp) · Notification* (địa chỉ nhận, cấu hình) · Complaint (nội dung tự do) · CommandRequest · adm.* (nhật ký, người dùng).

   CHẠY TRÊN CSDL NGHIỆP VỤ (vd HMS.OPER), SAU HOẶC TRƯỚC 2026-12-21_report-reader.sql (cả hai tự tạo schema rpt nếu thiếu). KHÔNG chạy trên CSDL của máy chủ SSO (tự từ chối nếu thấy adm.IdpSession / adm.App — dừng 52002).
   Nhóm: A (chỉ THÊM schema và view; KHÔNG sửa bảng, KHÔNG đụng dữ liệu, KHÔNG khoá ngoại). Chạy lặp an toàn: CÓ (CREATE OR ALTER VIEW). MỘT giao dịch; MẶC ĐỊNH @DryRun = 1: làm hết rồi ROLLBACK.
   Phụ thuộc: các bảng nguồn (khớp EF) và adm.SchemaVersion (2026-11-20_adm-tables-for-app-db.sql). Thiếu bảng / cột ⇒ dừng 52921 kèm tên view, không đổi gì (vd chưa chạy 2026-12-14_room-type-khong-luu-tru.sql ⇒ thiếu RoomType.IsNonLodging).
   Thêm view mới: thêm MỘT khối INSERT @V ở dưới (cùng khuôn: chú thích đầu view · một bảng · WHERE HotelId = {HOTEL}), chạy lại script, thêm vào docs/bao-cao-tu-tao.md. Cuối script có kiểm tự động: mọi view trong rpt phải lọc theo khoá khách sạn,
   không có đối tượng nào ngoài view, không có tên cột nhạy cảm — vi phạm ⇒ ROLLBACK.

   CHỈ MỤC (không tạo ở đây — đổi cấu trúc bảng lớn là việc có duyệt riêng): đã có (HotelId, DateSystem) cho Transaction, (HotelId, CreatedDate) · (HotelId, Status) cho Reservation, (HotelId, RoomId, Status, CheckInTime, CheckOutTime) cho ReservationRoom.
   CHƯA có: ReservationRoomPrice (HotelId, [Date]) — khuyến nghị  IX_ReservationRoomPrice_HotelId_Date (HotelId, [Date]) INCLUDE (ReservationRoomId, RoomId, Price, IsEffective, Status)  khi bảng lớn (báo cáo ADR / công suất theo đêm).

   MÃ LỖI (THROW): 52001 sai bảng mã · 52002 chạy nhầm CSDL / thiếu bảng nền · 52003 chưa xác nhận CSDL · 52921 không tạo được một view (thiếu bảng / cột) · 52922 schema rpt thuộc người khác dbo (chuỗi quyền sở hữu sẽ không hoạt động)
   · 52923 trong rpt có đối tượng không phải view · 52924 có view không lọc theo khoá khách sạn · 52925 có cột có tên nhạy cảm · 52926 số view sau khi tạo không khớp.

   Chạy:  sqlcmd -S <máy> -d <CSDL nghiệp vụ> -E -b -I -f 65001 -i scripts\sql\2026-12-21_report-views.sql   (chạy ở thư mục repo hms-pms)
          SỬA @ConfirmDb = đúng tên CSDL; kiểm bằng @DryRun = 1; duyệt xong đặt @DryRun = 0. Chạy xong KHÔNG cần khởi động lại API.
   Rollback (KHÔNG tự chạy; chỉ gỡ view, không mất dữ liệu): DROP VIEW rpt.Reservation, rpt.ReservationRoom, rpt.ReservationRoomPrice, rpt.Room, rpt.RoomType, rpt.FolioCharge, rpt.FolioPayment, rpt.Service, rpt.ServiceType,
          rpt.Partner, rpt.PartnerGroup, rpt.PaymentMethod, rpt.BookingStatus, rpt.TimeSystem;  rồi (nếu schema trống và không dùng nữa) DROP SCHEMA rpt;  DELETE FROM adm.SchemaVersion WHERE Script = N'2026-12-21_report-views.sql';
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET LOCK_TIMEOUT 30000;
IF UNICODE(N'ồ') <> 7891 THROW 52001, N'Sai bang ma: chay lai bang sqlcmd -f 65001 -i <file>', 1;
IF OBJECT_ID(N'dbo.Hotel', N'U') IS NULL OR OBJECT_ID(N'dbo.Reservation', N'U') IS NULL OR OBJECT_ID(N'dbo.[Transaction]', N'U') IS NULL OR OBJECT_ID(N'adm.SchemaVersion', N'U') IS NULL
   OR OBJECT_ID(N'adm.IdpSession', N'U') IS NOT NULL OR OBJECT_ID(N'adm.App', N'U') IS NOT NULL
    THROW 52002, N'Chạy nhầm CSDL hoặc thiếu bảng: script chỉ chạy trên CSDL NGHIỆP VỤ của PMS (cần dbo.Hotel, dbo.Reservation, dbo.[Transaction], adm.SchemaVersion; KHÔNG được có adm.IdpSession / adm.App của máy chủ SSO). Không có gì bị đổi.', 1;

-- ⚠ BẮT BUỘC SỬA: đặt đúng tên CSDL nghiệp vụ. Để trống / sai tên → dừng, không đổi gì.
DECLARE @ConfirmDb   sysname       = N'';
DECLARE @DryRun      bit           = 1;                  -- MẶC ĐỊNH 1 = chạy thử (làm hết rồi ROLLBACK) · duyệt xong đặt 0 = chạy thật (COMMIT)
DECLARE @AppVersion  nvarchar(20)  = N'0.1.0';           -- ghi sổ adm.SchemaVersion — sửa theo bản phát hành của phần mềm

IF @ConfirmDb = N'' OR DB_NAME() <> @ConfirmDb
    THROW 52003, N'CHƯA XÁC NHẬN CSDL: sửa dòng khai báo @ConfirmDb = đúng tên CSDL nghiệp vụ (đang kết nối CSDL khác hoặc để trống). Không có gì bị đổi.', 1;

-- ═══════════════ KHAI BÁO VIEW (chưa đụng CSDL) ═══════════════
-- Body = chú thích đầu view + MỘT câu SELECT một bảng. {HOTEL} được thay bằng CAST(SESSION_CONTEXT(N'HotelId') AS int). Body KHÔNG được chứa dấu nháy đơn.
DECLARE @V TABLE (Seq int IDENTITY(1,1) NOT NULL PRIMARY KEY, Name sysname NOT NULL, Body nvarchar(max) NOT NULL);

INSERT @V (Name, Body) VALUES (N'Reservation', N'/* rpt.Reservation — ĐƠN đặt phòng (phần đầu của đơn). Nguồn: dbo.Reservation.
   Status: 0 NoShow · 1 Booked · 2 Cancel · 3 Checkin · 4 Checkout. RentalType: 0 theo ngày · 1 theo giờ. IsHold = 1: đơn tạm giữ (HoldUntil là hạn nhắc).
   Nối: PartnerId → rpt.Partner · PartnerGroupId → rpt.PartnerGroup · PaymentId → rpt.PaymentMethod · BookingStatusId → rpt.BookingStatus · các phòng của đơn: rpt.ReservationRoom.ReservationId = Id.
   GIỮ OrdererFullName: danh sách đơn đến / đi và công nợ theo người đặt cần nhận ra người đặt; hệ thống tự ghi đè bằng chữ ĐÃ ẨN DANH khi khách yêu cầu ẩn danh hoá. Muốn bỏ hẳn: xoá cột này khỏi view.
   ĐÃ LOẠI: OrdererPhone, OrdererEmail (liên hệ) · OrdererCustomerId (trỏ hồ sơ khách) · BookingName (tên đoàn / sự kiện gõ tự do, có thể là tên người) · OnlineCode (mã đặt của kênh bán) · Note (ghi chú tự do)
            · AutoMoveToMain, ColorVisitors (cấu hình giao diện) · CreatedUser, UpdatedUser, UpdatedDate (nội bộ).
   Chỉ mục có sẵn: IX_Reservation_HotelId_CreatedDate (HotelId, CreatedDate) · IX_Reservation_HotelId_Status (HotelId, Status). */
SELECT Id, HotelId, BookingReference, Status, PartnerId, PartnerGroupId, PaymentId, BookingStatusId, OrdererFullName, IsVisitors, RentalType, IsHold, HoldUntil, IsBreakfast, CreatedDate
FROM dbo.Reservation
WHERE HotelId = {HOTEL}');

INSERT @V (Name, Body) VALUES (N'ReservationRoom', N'/* rpt.ReservationRoom — PHÒNG-ĐƠN: mỗi dòng là một phòng trong một đơn, giữ trạng thái lưu trú (nguồn của công suất phòng, số đêm, khách đến / đi). Nguồn: dbo.ReservationRoom.
   Status: 0 NoShow · 1 Booked · 2 Cancel · 3 Checkin · 4 Checkout. RoomId rỗng tới khi xếp phòng. CheckInTime / CheckOutTime = giờ DỰ KIẾN; ActualCheckInTime / ActualCheckOutTime = giờ THỰC (rỗng khi chưa xảy ra).
   Số đêm dự kiến = DATEDIFF(DAY, CheckInTime, CheckOutTime). Price chỉ là giá nhập MỘT giá cho mọi đêm khi IsDefaultPrice = 0; giá chốt từng đêm nằm ở rpt.ReservationRoomPrice.
   Nối: ReservationId → rpt.Reservation · RoomTypeId → rpt.RoomType · RoomId → rpt.Room.
   ĐÃ LOẠI: Note (ghi chú tự do) · StdCheckInTime, StdCheckOutTime, PrevStatusDateSystem, PrevHousekeepingStatus, StatusChangedAt, CheckInUndoCount (nội bộ luồng đổi trạng thái / hoàn tác) · CreatedUser, UpdatedUser, UpdatedDate (nội bộ).
   Chỉ mục có sẵn: (HotelId, RoomId, Status, CheckInTime, CheckOutTime) — lọc chỉ theo ngày mà không kèm RoomId thì quét các dòng của khách sạn: nên thêm điều kiện Status và khoảng ngày hẹp. */
SELECT Id, ReservationId, HotelId, RoomTypeId, RoomId, Status, RentalType, CheckInTime, CheckOutTime, Adults, Childrens, Babies, IsBreakfast, IsDefaultPrice, Price, ActualCheckInTime, ActualCheckOutTime, StatusDateSystem, CreatedDate
FROM dbo.ReservationRoom
WHERE HotelId = {HOTEL}');

INSERT @V (Name, Body) VALUES (N'ReservationRoomPrice', N'/* rpt.ReservationRoomPrice — GIÁ TỪNG ĐÊM của phòng-đơn (nguồn của ADR, doanh thu dự kiến theo đêm). Nguồn: dbo.ReservationRoomPrice.
   Chỉ tính đêm IsEffective = 1 (đêm bị cắt do sửa ngày / rời sớm vẫn còn dòng nhưng IsEffective = 0). Price đã gồm thuế phí khi IsNET = 1 hoặc rỗng (rỗng = theo dịch vụ tiền phòng theo ngày). [Date] là ngày của đêm (00:00:00).
   Status theo phòng-đơn cha: 0 NoShow · 1 Booked · 2 Cancel · 3 Checkin · 4 Checkout. Nối: ReservationRoomId → rpt.ReservationRoom.Id · RoomId → rpt.Room.
   ĐÃ LOẠI: IsManual (cờ nhập tay, nội bộ) · CreatedUser, CreatedDate (nội bộ).
   Chỉ mục: CHƯA có (HotelId, [Date]) — khuyến nghị IX_ReservationRoomPrice_HotelId_Date (HotelId, [Date]) INCLUDE (ReservationRoomId, RoomId, Price, IsEffective, Status) khi bảng lớn; luôn lọc khoảng [Date] hẹp. */
SELECT Id, ReservationRoomId, HotelId, RoomId, [Date], Price, IsEffective, IsNET, Status
FROM dbo.ReservationRoomPrice
WHERE HotelId = {HOTEL}');

INSERT @V (Name, Body) VALUES (N'Room', N'/* rpt.Room — PHÒNG vật lý. Nguồn: dbo.Room. Status = 1 đang sử dụng. HousekeepingStatus: 0 Dirty · 1 Cleaning · 2 Clean · 3 Inspected · 4 DoNotDisturb.
   Nối: RoomTypeId → rpt.RoomType.Id. ZoneId / FloorId là mã khu vực / tầng (chưa có view tên tầng).
   ĐÃ LOẠI: HousekeepingNote (ghi chú tự do của buồng phòng) · HousekeepingUpdatedAt, CreatedUser, CreatedDate, UpdatedUser, UpdatedDate (nội bộ).
   Chỉ mục có sẵn: UX_Room_HotelId_Code (HotelId, Code). */
SELECT Id, HotelId, ZoneId, FloorId, RoomTypeId, Code, HousekeepingStatus, [Order], Status
FROM dbo.Room
WHERE HotelId = {HOTEL}');

INSERT @V (Name, Body) VALUES (N'RoomType', N'/* rpt.RoomType — HẠNG (loại) phòng. Nguồn: dbo.RoomType. Status = 1 đang sử dụng. IsNonLodging = 1: loại không lưu trú (hội trường, phòng họp) — nên loại khỏi công suất phòng.
   GuestNumber: sức chứa mặc định. ĐÃ LOẠI: CreatedUser, CreatedDate, UpdatedUser, UpdatedDate (nội bộ). Chỉ mục có sẵn: UX_RoomType_HotelId_Code (HotelId, Code). */
SELECT Id, HotelId, Code, Name, GuestNumber, [Order], Status, IsNonLodging
FROM dbo.RoomType
WHERE HotelId = {HOTEL}');

INSERT @V (Name, Body) VALUES (N'FolioCharge', N'/* rpt.FolioCharge — DÒNG DOANH THU của sổ giao dịch (tiền phòng, phụ thu đến sớm / về muộn, dịch vụ, phí huỷ, đền bù, giảm giá toàn đơn). Nguồn: dbo.[Transaction] lọc Nature = 0.
   Sổ cái CHỈ GHI THÊM nên khi tính doanh thu: bỏ dòng Page = 100 (giao dịch đã huỷ — dòng gốc và dòng đảo dấu cùng ở trang 100, cộng lại bằng 0); các dòng điều chỉnh (ReferentType = 2), đền bù, giảm giá mang số âm — cộng thẳng Total.
   Total = TotalFirstTax + TotalService + TotalTax (VND). Báo cáo hệ thống tách đền bù (BindingCode = COMPENSATION) khỏi doanh thu. BindingCode: ROOM_DAY, ROOM_HOUR, EAL_IN, EAL_OUT, CANCEL_FEE, COMPENSATION (rỗng = dịch vụ thường).
   Lọc kỳ theo DateSystem (ngày hệ thống = ngày kinh doanh); CreatedDate là giờ ghi thật. Nối: ReservationId → rpt.Reservation · UseReservationRoomId → rpt.ReservationRoom · ServiceId → rpt.Service · RoomId → rpt.Room.
   ĐÃ LOẠI: Note (ghi chú tự do) · CreatedUser (mã nhân viên) · ShiftId, PaymentRef (không áp dụng cho doanh thu; mã tham chiếu thanh toán có thể truy ra giao dịch thẻ) · HasRealCash, ChargedToTime, TaxFormulaVersion, BillType, PostMode (nội bộ).
   Chỉ mục có sẵn: IX_Transaction_HotelId_DateSystem (HotelId, DateSystem) INCLUDE (…, Nature, BindingCode, Total, TotalFirstTax) — luôn lọc khoảng DateSystem. */
SELECT Id, HotelId, ReservationId, UseReservationRoomId, FolioReservationRoomId, RoomId, ServiceId, ServiceName, BindingCode, IsDiscountTrans, Page, Price, Quantity, TaxRate, ServiceRate, DiscountRate, DiscountPrice, TotalDiscount, TotalFirstTax, TotalService, TotalTax, Total, IsNET, ReferentId, ReferentType, DateSystem, CreatedDate
FROM dbo.[Transaction]
WHERE HotelId = {HOTEL} AND Nature = 0');

INSERT @V (Name, Body) VALUES (N'FolioPayment', N'/* rpt.FolioPayment — DÒNG THANH TOÁN của sổ giao dịch (thu tiền, đặt cọc, hoàn tiền, ghi công nợ đối tác). Nguồn: dbo.[Transaction] lọc Nature = 1.
   PaymentKind: 0 Payment (thanh toán) · 1 Deposit (đặt cọc) · 2 Refund (hoàn tiền) · 3 Receivable (ghi công nợ đối tác). Dấu của Total: Payment, Deposit, Receivable ÂM (tiền vào làm giảm số dư folio); Refund DƯƠNG — lấy ABS khi cần số thu.
   Phương thức thu = ServiceId → rpt.Service (dịch vụ Nature 1). IsCash = 1: tiền mặt (thuộc ca ShiftId). Page = 100: đã huỷ (gốc và dòng đảo dấu cùng trang 100, cộng lại bằng 0) — loại khi tính tiền đã thu.
   Lọc kỳ theo DateSystem (ngày hệ thống). Nối: ReservationId → rpt.Reservation · FolioReservationRoomId → rpt.ReservationRoom · ServiceId → rpt.Service.
   ĐÃ LOẠI: PaymentRef (mã chuyển khoản / máy POS — truy ra được giao dịch thẻ, tài khoản) · Note (ghi chú tự do) · CreatedUser (mã nhân viên) · Price, Quantity, TaxRate, ServiceRate, chiết khấu, TotalFirstTax / TotalService / TotalTax (với dòng thanh toán đều bằng Total hoặc 0)
            · BindingCode, ChargedToTime, HasRealCash, TaxFormulaVersion, BillType (nội bộ / không áp dụng).
   Chỉ mục có sẵn: IX_Transaction_HotelId_DateSystem (HotelId, DateSystem) — luôn lọc khoảng DateSystem. */
SELECT Id, HotelId, ReservationId, UseReservationRoomId, FolioReservationRoomId, RoomId, ServiceId, ServiceName, PaymentKind, IsCash, Page, Total, ReferentId, ReferentType, DateSystem, ShiftId, PostMode, CreatedDate
FROM dbo.[Transaction]
WHERE HotelId = {HOTEL} AND Nature = 1');

INSERT @V (Name, Body) VALUES (N'Service', N'/* rpt.Service — DỊCH VỤ (cả dịch vụ doanh thu lẫn phương thức thanh toán). Nguồn: dbo.Service. Status = 1 đang sử dụng. Price là giá niêm yết; TaxRate, ServiceCharge là phần trăm.
   Nối: ServiceTypeId → rpt.ServiceType.Id (Nature 0 = doanh thu, 1 = thanh toán) · rpt.FolioCharge.ServiceId / rpt.FolioPayment.ServiceId = Id. IsDiscountTrans = 1: dịch vụ giảm giá toàn đơn.
   ĐÃ LOẠI: UnitId, WarehouseId, BillType (cấu hình kho / bán hàng) · IsAllowEditPrice, RequirePaymentRef (cấu hình thao tác) · ValidFrom, ValidTo (hiệu lực giảm giá) · CreatedUser, CreatedDate, UpdatedUser, UpdatedDate (nội bộ).
   Chỉ mục có sẵn: UX_Service_HotelId_Code (HotelId, Code). */
SELECT Id, HotelId, ServiceTypeId, Code, Name, Price, TaxRate, ServiceCharge, IsNET, IsCash, IsDiscountTrans, Status
FROM dbo.Service
WHERE HotelId = {HOTEL}');

INSERT @V (Name, Body) VALUES (N'ServiceType', N'/* rpt.ServiceType — LOẠI (nhóm) dịch vụ — chiều «doanh thu theo nhóm dịch vụ». Nguồn: dbo.ServiceType. Nature: 0 Revenue (dịch vụ khách dùng) · 1 Payment (thanh toán).
   PaymentKind (chỉ khi Nature = 1): 0 Payment · 1 Deposit · 2 Refund · 3 Receivable. RequireRoom = 1: bắt buộc chọn phòng khi ghi. Status = 1 đang sử dụng.
   ĐÃ LOẠI: CreatedUser, CreatedDate, UpdatedUser, UpdatedDate (nội bộ). Chỉ mục có sẵn: UX_ServiceType_HotelId_Code (HotelId, Code). */
SELECT Id, HotelId, Code, Name, Nature, RequireRoom, PaymentKind, Status
FROM dbo.ServiceType
WHERE HotelId = {HOTEL}');

INSERT @V (Name, Body) VALUES (N'Partner', N'/* rpt.Partner — ĐỐI TÁC / công ty / đại lý (nguồn khách). Nguồn: dbo.Partner. IsDefault = 1: đối tác mặc định «Khách lẻ». Status = 1 đang sử dụng.
   Nối: PartnerGroupId → rpt.PartnerGroup.Id · rpt.Reservation.PartnerId = Id.
   ĐÃ LOẠI: TaxCode, Phone, Email, Address (định danh / liên hệ — đối tác có thể là cá nhân) · CreatedUser, CreatedDate, UpdatedUser, UpdatedDate (nội bộ). Chỉ mục có sẵn: UX_Partner_HotelId_Code (HotelId, Code). */
SELECT Id, HotelId, PartnerGroupId, Code, Name, IsDefault, Status
FROM dbo.Partner
WHERE HotelId = {HOTEL}');

INSERT @V (Name, Body) VALUES (N'PartnerGroup', N'/* rpt.PartnerGroup — NHÓM NGUỒN KHÁCH (OTA, công ty, khách lẻ…). Nguồn: dbo.PartnerGroup. IsOta = 1: nhóm kênh bán trực tuyến. Status = 1 đang sử dụng.
   Nối: rpt.Partner.PartnerGroupId = Id · rpt.Reservation.PartnerGroupId = Id (nhóm áp giá cho toàn đơn).
   ĐÃ LOẠI: CreatedUser, CreatedDate, UpdatedUser, UpdatedDate (nội bộ). Chỉ mục có sẵn: UX_PartnerGroup_HotelId_Code (HotelId, Code). */
SELECT Id, HotelId, Code, Name, IsOta, Status
FROM dbo.PartnerGroup
WHERE HotelId = {HOTEL}');

INSERT @V (Name, Body) VALUES (N'PaymentMethod', N'/* rpt.PaymentMethod — HÌNH THỨC THANH TOÁN DỰ KIẾN của đơn (nhãn tham khảo khi đặt phòng, Reservation.PaymentId). Nguồn: dbo.Payment. Status = 1 đang sử dụng.
   Phương thức thu THẬT của từng khoản tiền nằm ở rpt.FolioPayment.ServiceId → rpt.Service, không phải bảng này.
   ĐÃ LOẠI: CreatedUser, CreatedDate, UpdatedUser, UpdatedDate (nội bộ). Chỉ mục có sẵn: UX_Payment_HotelId_Code (HotelId, Code). */
SELECT Id, HotelId, Code, Name, Status
FROM dbo.Payment
WHERE HotelId = {HOTEL}');

INSERT @V (Name, Body) VALUES (N'BookingStatus', N'/* rpt.BookingStatus — NGUỒN ĐẶT PHÒNG (kênh: trực tiếp, điện thoại, website…; KHÔNG phải trạng thái của đơn — trạng thái đơn là rpt.Reservation.Status). Nguồn: dbo.BookingStatus. Status = 1 đang sử dụng.
   Nối: rpt.Reservation.BookingStatusId = Id. ĐÃ LOẠI: CreatedUser, CreatedDate, UpdatedUser, UpdatedDate (nội bộ). Chỉ mục có sẵn: UX_BookingStatus_HotelId_Code (HotelId, Code). */
SELECT Id, HotelId, Code, Name, Status
FROM dbo.BookingStatus
WHERE HotelId = {HOTEL}');

INSERT @V (Name, Body) VALUES (N'TimeSystem', N'/* rpt.TimeSystem — NGÀY HỆ THỐNG (ngày kinh doanh) hiện tại của khách sạn; đúng một dòng. Nguồn: dbo.TimeSystem. [Date] có giờ 00:00:00; khác ngày lịch khi chưa Đóng ngày.
   Dùng làm «hôm nay» của báo cáo: WHERE x.DateSystem = (SELECT [Date] FROM rpt.TimeSystem). ĐÃ LOẠI: Id (nội bộ). Chỉ mục có sẵn: UX_TimeSystem_HotelId (HotelId). */
SELECT HotelId, [Date]
FROM dbo.TimeSystem
WHERE HotelId = {HOTEL}');

DECLARE @NV int = (SELECT COUNT(*) FROM @V);
DECLARE @HotelExpr nvarchar(200) = N'CAST(SESSION_CONTEXT(N''HotelId'') AS int)';

PRINT N'CSDL: ' + DB_NAME() + CASE WHEN @DryRun = 1 THEN N'  [CHẠY THỬ — sẽ ROLLBACK]' ELSE N'  [CHẠY THẬT]' END + N' · ' + CAST(@NV AS nvarchar(20)) + N' view khai báo';

-- ═══════════════ LÀM (một giao dịch; lỗi ở bất kỳ bước nào ⇒ ROLLBACK) ═══════════════
DECLARE @Cur sysname = N'(schema rpt)', @Sql nvarchar(max), @i int = 1, @Bad int, @Msg nvarchar(2000);
BEGIN TRY
    BEGIN TRAN;

    -- 1. Schema rpt thuộc dbo: view (chủ dbo) đọc bảng dbo mà người dùng chỉ-đọc bị DENY được nhờ CHUỖI QUYỀN SỞ HỮU — chỉ đúng khi cùng chủ.
    IF SCHEMA_ID(N'rpt') IS NULL
    BEGIN
        EXEC (N'CREATE SCHEMA rpt AUTHORIZATION dbo');
        PRINT N'1. tạo schema rpt (chủ dbo)';
    END
    ELSE IF (SELECT principal_id FROM sys.schemas WHERE name = N'rpt') <> (SELECT principal_id FROM sys.schemas WHERE name = N'dbo')
        THROW 52922, N'Schema rpt đã có nhưng KHÔNG cùng chủ với dbo — chuỗi quyền sở hữu sẽ không hoạt động. Đổi chủ: ALTER AUTHORIZATION ON SCHEMA::rpt TO dbo (hoặc xoá schema rpt trống rồi chạy lại). Không có gì bị đổi.', 1;
    ELSE
        PRINT N'1. = đã có schema rpt (chủ dbo)';

    -- 2. Tạo / sửa từng view.
    WHILE @i <= @NV
    BEGIN
        SELECT @Cur = Name, @Sql = N'CREATE OR ALTER VIEW rpt.' + QUOTENAME(Name) + N' AS' + NCHAR(10) + REPLACE(Body, N'{HOTEL}', @HotelExpr) FROM @V WHERE Seq = @i;
        EXEC (@Sql);
        SET @i += 1;
    END
    SET @Cur = N'(kiểm cuối)';
    PRINT N'2. CREATE OR ALTER ' + CAST(@NV AS nvarchar(20)) + N' view trong schema rpt';

    -- 3. KIỂM CUỐI — vi phạm ⇒ ROLLBACK.
    SELECT @Bad = COUNT(*) FROM @V x WHERE NOT EXISTS (SELECT 1 FROM sys.views v WHERE v.schema_id = SCHEMA_ID(N'rpt') AND v.name = x.Name);
    IF @Bad > 0 THROW 52926, N'Kiểm cuối: số view trong rpt không khớp danh sách khai báo. ROLLBACK.', 1;

    SELECT @Bad = COUNT(*) FROM sys.objects WHERE schema_id = SCHEMA_ID(N'rpt') AND type <> N'V';
    IF @Bad > 0 THROW 52923, N'Kiểm cuối: trong schema rpt có đối tượng KHÔNG phải view (bảng / hàm / thủ tục). Tài khoản chỉ-đọc được cấp SELECT trên cả schema nên rpt chỉ được chứa view. ROLLBACK.', 1;

    SELECT @Bad = COUNT(*) FROM sys.views v JOIN sys.sql_modules m ON m.object_id = v.object_id
    WHERE v.schema_id = SCHEMA_ID(N'rpt') AND m.definition NOT LIKE N'%SESSION_CONTEXT(N''HotelId'')%';
    IF @Bad > 0
    BEGIN
        SELECT N'View KHÔNG lọc theo khoá khách sạn' AS CanhBao, v.name AS ViewName FROM sys.views v JOIN sys.sql_modules m ON m.object_id = v.object_id
        WHERE v.schema_id = SCHEMA_ID(N'rpt') AND m.definition NOT LIKE N'%SESSION_CONTEXT(N''HotelId'')%';
        THROW 52924, N'Kiểm cuối: có view trong rpt KHÔNG lọc theo SESSION_CONTEXT(N''HotelId'') (xem danh sách vừa in) — sẽ lộ dữ liệu khách sạn khác. ROLLBACK.', 1;
    END

    SELECT @Bad = COUNT(*) FROM sys.columns c JOIN sys.views v ON v.object_id = c.object_id
    WHERE v.schema_id = SCHEMA_ID(N'rpt') AND EXISTS (SELECT 1 FROM (VALUES
        (N'%Phone%'), (N'%Email%'), (N'%Address%'), (N'%Birth%'), (N'%Passport%'), (N'%Identif%'), (N'%IdNumber%'), (N'%Cccd%'), (N'%Cmnd%'), (N'%Password%'), (N'%Secret%'), (N'%Token%'), (N'%ApiKey%'),
        (N'%Credential%'), (N'%CardNo%'), (N'%CardNumber%'), (N'%Bank%'), (N'%Account%'), (N'%Iban%'), (N'%PaymentRef%'), (N'%Note%'), (N'%Remark%'), (N'%Comment%'), (N'%Signature%'), (N'%Salt%')) p (x) WHERE c.name LIKE p.x);
    IF @Bad > 0
    BEGIN
        SELECT N'Cột có tên nhạy cảm' AS CanhBao, v.name AS ViewName, c.name AS ColumnName FROM sys.columns c JOIN sys.views v ON v.object_id = c.object_id
        WHERE v.schema_id = SCHEMA_ID(N'rpt') AND EXISTS (SELECT 1 FROM (VALUES
            (N'%Phone%'), (N'%Email%'), (N'%Address%'), (N'%Birth%'), (N'%Passport%'), (N'%Identif%'), (N'%IdNumber%'), (N'%Cccd%'), (N'%Cmnd%'), (N'%Password%'), (N'%Secret%'), (N'%Token%'), (N'%ApiKey%'),
            (N'%Credential%'), (N'%CardNo%'), (N'%CardNumber%'), (N'%Bank%'), (N'%Account%'), (N'%Iban%'), (N'%PaymentRef%'), (N'%Note%'), (N'%Remark%'), (N'%Comment%'), (N'%Signature%'), (N'%Salt%')) p (x) WHERE c.name LIKE p.x);
        THROW 52925, N'Kiểm cuối: có view trong rpt chứa cột mang tên nhạy cảm (xem danh sách vừa in). ROLLBACK.', 1;
    END
    PRINT N'3. Kiểm cuối: ' + CAST(@NV AS nvarchar(20)) + N' view đủ, mọi view lọc theo khoá khách sạn, rpt chỉ có view, không cột tên nhạy cảm';

    -- 4. Liệt kê (xem khi chạy thử).
    SELECT v.name AS [View], COUNT(c.column_id) AS SoCot
    FROM sys.views v JOIN sys.columns c ON c.object_id = v.object_id WHERE v.schema_id = SCHEMA_ID(N'rpt') GROUP BY v.name ORDER BY v.name;

    IF @DryRun = 1
    BEGIN
        ROLLBACK TRAN;
        PRINT N'>>> CHẠY THỬ (@DryRun = 1): đã ROLLBACK, CSDL KHÔNG đổi.';
    END
    ELSE
    BEGIN
        COMMIT TRAN;
        PRINT N'>>> ĐÃ CHẠY THẬT (COMMIT): schema rpt có ' + CAST(@NV AS nvarchar(20)) + N' view.';
    END
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRAN;
    IF ERROR_NUMBER() BETWEEN 52900 AND 52999 THROW;   -- lỗi do chính script này ném: giữ nguyên số và chữ
    SET @Msg = N'Không tạo được view rpt.' + @Cur + N' (lỗi ' + CAST(ERROR_NUMBER() AS nvarchar(20)) + N': ' + ERROR_MESSAGE() + N'). Thiếu bảng / cột? Chạy các script migrate còn thiếu rồi chạy lại. Đã ROLLBACK, không có gì bị đổi.';
    THROW 52921, @Msg, 1;
END CATCH;

-- ── Ghi sổ (README mục 7) — NGOÀI giao dịch; chỉ khi chạy thật; thời gian = giờ Việt Nam ──
IF @DryRun = 0
BEGIN
    UPDATE adm.SchemaVersion SET LastAppliedAt = DATEADD(HOUR, 7, SYSUTCDATETIME()), RunCount = RunCount + 1, AppliedBy = SUSER_SNAME(), HostName = HOST_NAME()
    WHERE Script = N'2026-12-21_report-views.sql';
    IF @@ROWCOUNT = 0
        INSERT INTO adm.SchemaVersion (Script, AppVersion, AppliedAt, LastAppliedAt)
        VALUES (N'2026-12-21_report-views.sql', @AppVersion, DATEADD(HOUR, 7, SYSUTCDATETIME()), DATEADD(HOUR, 7, SYSUTCDATETIME()));
END;
