# Báo cáo tự tạo («Tạo báo cáo») — PMS

Quản trị hệ thống tự viết báo cáo bằng **một câu `SELECT`** trên các **view báo cáo** (schema `rpt`), xem thử trên dữ liệu thật, rồi phát hành để người dùng chạy / xuất như báo cáo hệ thống.
Phần lõi (màn hình, cổng kiểm câu truy vấn, bộ chạy) nằm ở module `PTCore.Modules.ReportCenter`; tài liệu này là phần **riêng của PMS**: tài khoản CSDL chỉ đọc, các view, khoá khách sạn, quyền, cách bật và cách thêm view.
Thiết kế gốc: `report-platform.md` mục 9.4 / 9.7 của lõi (D-CORE-205 đợt 5).

## 1. Cách hoạt động và các chốt chặn bảo mật

Câu truy vấn do người dùng gõ **không bao giờ chạy bằng tài khoản của ứng dụng**. Nhiều lớp độc lập — một lớp hỏng, các lớp còn lại vẫn giữ:

| # | Chốt chặn | Ở đâu | Ý nghĩa |
|---|-----------|-------|---------|
| 1 | Cổng kiểm câu truy vấn | lõi (`ReportQueryGuard`, bộ phân tích T-SQL thật) | Đúng MỘT lệnh `SELECT`, chỉ đọc `rpt.*`, chỉ hàm trong danh sách cho phép (không có `SESSION_CONTEXT`, `OPENROWSET`, `EXEC`…), tham số `@tên` phải đã khai. |
| 2 | Tài khoản CSDL chỉ đọc | `2026-12-21_report-reader.sql` | `GRANT SELECT` chỉ trên schema `rpt`; `DENY` mọi thứ trên `dbo`, `adm` và schema khác; không vai trò cố định, không sysadmin. Bộ chạy tự kiểm lại khi mở kết nối và từ chối chạy nếu thấy quyền thừa. |
| 3 | Khoá khách sạn vào phiên | `PmsReportScopeProvider` + view | Máy chủ ghi `sp_set_session_context 'HotelId', <Id>, @read_only = 1` trước khi chạy; mọi view lọc `HotelId = CAST(SESSION_CONTEXT(N'HotelId') AS int)`. Thiếu khoá ⇒ không ra dòng nào; câu của người dùng không đổi được khoá. |
| 4 | Chỉ cột cần cho báo cáo | `2026-12-21_report-views.sql` | View chỉ chứa cột an toàn; cột nhạy cảm (liên hệ, giấy tờ, ghi chú tự do, mã tham chiếu thanh toán…) **không có trong view** — người viết truy vấn không thể đọc dù muốn. |
| 5 | Quyền chức năng | `2026-12-23_sso-137_report-setup-actions.sql` | Từ 2026-12-23 quyền soạn / thiết kế nằm ở MỘT mã chức năng **«Quản lý báo cáo» (`ReportSetup`)**: hành động `Author` (soạn, kiểm, chạy thử trên dữ liệu thật) và `AuthorPublish` (phát hành) chỉ cấp cho vai trò **quản trị hệ thống**. Script đăng ký chỉ SAO quyền từ mã cũ, không cấp mới cho ai. |

Khoá khách sạn lấy từ `IHotelContext` (đơn vị đang chọn + vai trò đã kiểm với SSO) — **không** lấy từ tham số của người dùng. Chưa chọn khách sạn / không có vai trò ⇒ phạm vi rỗng ⇒ máy chủ **không chạy** truy vấn.
Trần mặc định (cấu hình `ReportCenter:Query`): 10 000 dòng, 30 giây, 20 000 ký tự, 30 tham số, 60 cột; xem thử tối đa 100 dòng. **Xem thử chạy trên dữ liệu THẬT của khách sạn đang chọn** (không phải dữ liệu giả).

Tiêu đề bản in (tên hoặc tiêu đề công ty 1 / 2, địa chỉ, mã số thuế, điện thoại, email, tên công ty, logo) lấy từ `PmsReportHeaderProvider` — MỘT nguồn đầu trang cho mọi bản in PDF của PMS (`PmsReportDocuments.HotelHeader(Hotel)`; A-226, 2026-12-24). Khi khách sạn đã phát hành «Đầu trang dùng chung» ở «Thiết kế mẫu», các mẫu `chung-tu` cho sửa (kể cả mẫu của báo cáo tự tạo) nhận đầu trang đó.

## 2. Bật tính năng (thứ tự bắt buộc)

Chưa làm đủ bước 1–4 thì tính năng **tự TẮT** (không có chuỗi kết nối ⇒ không có đường lùi sang tài khoản ứng dụng). Mọi script chạy theo nếp chung: `@ConfirmDb` = đúng tên CSDL, chạy thử `@DryRun = 1`, đọc kết quả, rồi mới `@DryRun = 0`; sao lưu CSDL trước khi chạy thật.

1. **Tạo login mức máy chủ** (quản trị CSDL làm, kết nối `master`; script KHÔNG tạo login và KHÔNG chứa mật khẩu; nhập mật khẩu mạnh tại chỗ, không lưu vào tệp / lịch sử / git):
   `CREATE LOGIN [hms_report_reader] WITH PASSWORD = N'<mật-khẩu-mạnh>', CHECK_POLICY = ON, CHECK_EXPIRATION = OFF, DEFAULT_DATABASE = [<CSDL nghiệp vụ>];`
   Dùng login RIÊNG; không dùng `sa` hay tài khoản của ứng dụng / dev (script từ chối login có vai trò hoặc quyền khác).
2. **`scripts/sql/2026-12-21_report-reader.sql`** (CSDL nghiệp vụ, vd `HMS.OPER`): tạo user + `GRANT SELECT` trên `rpt` + `DENY` mọi schema còn lại, rồi tự kiểm bằng `EXECUTE AS USER`. Đổi tên login thì sửa `@LoginName` ở đầu script.
3. **`scripts/sql/2026-12-21_report-views.sql`** (CSDL nghiệp vụ): tạo schema `rpt` (chủ `dbo`) và 14 view. Chạy lặp được (`CREATE OR ALTER VIEW`). Không cần khởi động lại API.
4. **Chuỗi kết nối** `ConnectionStrings__ReportReader` (biến môi trường / `.env`, **không commit**) — mẫu ở `BE/App.Api.PMS/.env.example`:
   `Data Source=<máy-chủ-SQL>;Initial Catalog=<CSDL-nghiệp-vụ>;User ID=hms_report_reader;Password=<mật-khẩu>;TrustServerCertificate=true;`
   Khởi động lại API PMS để nạp.
5. **`scripts/sql/2026-12-23_sso-137_report-setup-actions.sql`** (CSDL của máy chủ SSO, `@AppCode = N'hms'`; chạy sau `sso-133`): đăng ký bốn hành động của «Quản lý báo cáo» (`ReportSetup`): `Author` «Soạn báo cáo bằng truy vấn (tạo, sửa nháp, kiểm, chạy thử trên dữ liệu thật, thư viện ô lọc)» · `AuthorPublish` «Phát hành báo cáo tự tạo» · `Design` «Thiết kế và lưu nháp bản riêng của mẫu in» · `DesignPublish` «Phát hành, dừng dùng, khôi phục bản riêng và gán mẫu cho vị trí in». Xem báo cáo, truy vấn, mẫu in, lịch sử = hành động `Index` có sẵn. Máy cũ đã chạy `sso-134` / `sso-135` (mã ẩn `ReportAuthor` / `ReportDesigner`): script tự SAO quyền sang (chỉ cho vai trò đã có quyền tương đương; `Author` cần đủ ba quyền soạn cũ), rồi sau khi bản mới chạy ổn chạy `2026-12-23_sso-138_report-old-codes-remove.sql` để gỡ hai mã cũ (script dừng nếu còn vai trò thiếu quyền mới).
6. **Cấp quyền** `Author` và `AuthorPublish` (máy mới chưa có quyền cũ để sao) cho vai trò **quản trị hệ thống** ở màn Vai trò (chọn phần mềm = `hms`, màn «Quản lý báo cáo»). Không cấp cho vai trò thường: người có quyền này chạy được câu truy vấn tuỳ ý trên dữ liệu thật của khách sạn đang chọn. Quyền được nạp lại sau tối đa ≈ 60 giây (bộ nhớ đệm của SSO).
7. **Kiểm bảo mật tay** bằng chính login chỉ đọc — mục 7 dưới đây; chỉ cấp quyền cho người dùng khi kết quả đúng mong đợi.

Tắt tính năng: gỡ `ConnectionStrings__ReportReader` khỏi môi trường rồi khởi động lại API (báo cáo tự tạo ngừng chạy ngay; báo cáo hệ thống không ảnh hưởng). Thu hồi hẳn: thu quyền `Author` / `AuthorPublish` của «Quản lý báo cáo» ở màn Vai trò; `DROP USER` / `DROP LOGIN`; gỡ view (xem phần Rollback ở đầu từng script).

## 3. View báo cáo (schema `rpt`)

Tên cột giữ **đúng tên bảng gốc**. Mọi view chỉ đọc **một** bảng, lọc theo khoá khách sạn; cột `HotelId` có trong view nhưng luôn bằng khách sạn đang chọn.

| View | Cột | Dùng để | Nối |
|------|-----|---------|-----|
| `rpt.Reservation` | Id, HotelId, BookingReference, Status, PartnerId, PartnerGroupId, PaymentId, BookingStatusId, OrdererFullName, IsVisitors, RentalType, IsHold, HoldUntil, IsBreakfast, CreatedDate | Đơn đặt phòng (phần đầu đơn): số đơn, nguồn khách, người đặt, trạng thái. `Status`: 0 NoShow · 1 Booked · 2 Cancel · 3 Checkin · 4 Checkout. | `PartnerId`→Partner · `PartnerGroupId`→PartnerGroup · `PaymentId`→PaymentMethod · `BookingStatusId`→BookingStatus |
| `rpt.ReservationRoom` | Id, ReservationId, HotelId, RoomTypeId, RoomId, Status, RentalType, CheckInTime, CheckOutTime, Adults, Childrens, Babies, IsBreakfast, IsDefaultPrice, Price, ActualCheckInTime, ActualCheckOutTime, StatusDateSystem, CreatedDate | Phòng trong đơn: khách đến / đi, số đêm, công suất. `CheckInTime/CheckOutTime` = dự kiến; `Actual…` = thực tế. | `ReservationId`→Reservation · `RoomTypeId`→RoomType · `RoomId`→Room |
| `rpt.ReservationRoomPrice` | Id, ReservationRoomId, HotelId, RoomId, Date, Price, IsEffective, IsNET, Status | Giá từng đêm (ADR, doanh thu dự kiến theo đêm). Chỉ tính `IsEffective = 1`. | `ReservationRoomId`→ReservationRoom · `RoomId`→Room |
| `rpt.Room` | Id, HotelId, ZoneId, FloorId, RoomTypeId, Code, HousekeepingStatus, Order, Status | Phòng vật lý. `HousekeepingStatus`: 0 Dirty · 1 Cleaning · 2 Clean · 3 Inspected · 4 DoNotDisturb. | `RoomTypeId`→RoomType |
| `rpt.RoomType` | Id, HotelId, Code, Name, GuestNumber, Order, Status, IsNonLodging | Hạng phòng. `IsNonLodging = 1`: loại không lưu trú (hội trường, phòng họp) — nên loại khỏi công suất phòng. | |
| `rpt.FolioCharge` | Id, HotelId, ReservationId, UseReservationRoomId, FolioReservationRoomId, RoomId, ServiceId, ServiceName, BindingCode, IsDiscountTrans, Page, Price, Quantity, TaxRate, ServiceRate, DiscountRate, DiscountPrice, TotalDiscount, TotalFirstTax, TotalService, TotalTax, Total, IsNET, ReferentId, ReferentType, DateSystem, CreatedDate | Dòng **doanh thu** của sổ giao dịch (`Transaction.Nature = 0`): tiền phòng, phụ thu, dịch vụ, phí huỷ, đền bù, giảm giá. | `ReservationId`→Reservation · `UseReservationRoomId`→ReservationRoom · `ServiceId`→Service · `RoomId`→Room |
| `rpt.FolioPayment` | Id, HotelId, ReservationId, UseReservationRoomId, FolioReservationRoomId, RoomId, ServiceId, ServiceName, PaymentKind, IsCash, Page, Total, ReferentId, ReferentType, DateSystem, ShiftId, PostMode, CreatedDate | Dòng **thanh toán** (`Transaction.Nature = 1`): thu tiền, đặt cọc, hoàn tiền, ghi công nợ đối tác. `PaymentKind`: 0 Payment · 1 Deposit · 2 Refund · 3 Receivable. | `ReservationId`→Reservation · `ServiceId`→Service (phương thức thu) |
| `rpt.Service` | Id, HotelId, ServiceTypeId, Code, Name, Price, TaxRate, ServiceCharge, IsNET, IsCash, IsDiscountTrans, Status | Danh mục dịch vụ (cả dịch vụ doanh thu lẫn phương thức thanh toán). | `ServiceTypeId`→ServiceType |
| `rpt.ServiceType` | Id, HotelId, Code, Name, Nature, RequireRoom, PaymentKind, Status | Nhóm dịch vụ — chiều «doanh thu theo nhóm». `Nature`: 0 doanh thu · 1 thanh toán. | |
| `rpt.Partner` | Id, HotelId, PartnerGroupId, Code, Name, IsDefault, Status | Đối tác / công ty / đại lý (nguồn khách). `IsDefault = 1`: «Khách lẻ». | `PartnerGroupId`→PartnerGroup |
| `rpt.PartnerGroup` | Id, HotelId, Code, Name, IsOta, Status | Nhóm nguồn khách (OTA, công ty, khách lẻ…). `IsOta = 1`: kênh bán trực tuyến. | |
| `rpt.PaymentMethod` | Id, HotelId, Code, Name, Status | Hình thức thanh toán **dự kiến** của đơn (nhãn khi đặt phòng). Phương thức thu thật nằm ở `FolioPayment.ServiceId`. | |
| `rpt.BookingStatus` | Id, HotelId, Code, Name, Status | Nguồn đặt phòng (kênh) — **không** phải trạng thái đơn (trạng thái đơn là `Reservation.Status`). | |
| `rpt.TimeSystem` | HotelId, Date | Ngày hệ thống (ngày kinh doanh) hiện tại; đúng một dòng. Dùng làm «hôm nay»: `(SELECT [Date] FROM rpt.TimeSystem)`. | |

Mỗi view có chú thích đầu view ghi nguồn, ý nghĩa giá trị, cột đã loại + lý do và chỉ mục (xem bằng `sp_helptext 'rpt.<View>'` hoặc trong script).

### 3.1 Cột đã loại (không có trong view)

| Nguồn | Cột đã loại | Lý do |
|-------|-------------|-------|
| Reservation | OrdererPhone, OrdererEmail · OrdererCustomerId · BookingName · OnlineCode · Note · AutoMoveToMain, ColorVisitors · CreatedUser, UpdatedUser, UpdatedDate | Liên hệ người đặt; trỏ hồ sơ khách; tên đoàn gõ tự do (có thể là tên người); mã đặt của kênh bán; ghi chú tự do; cấu hình giao diện; nội bộ. |
| ReservationRoom | Note · StdCheckInTime, StdCheckOutTime, PrevStatusDateSystem, PrevHousekeepingStatus, StatusChangedAt, CheckInUndoCount · CreatedUser, UpdatedUser, UpdatedDate | Ghi chú tự do; nội bộ luồng đổi trạng thái / hoàn tác. |
| ReservationRoomPrice | IsManual · CreatedUser, CreatedDate | Cờ nhập tay và nội bộ. |
| Room | HousekeepingNote · HousekeepingUpdatedAt, CreatedUser, CreatedDate, UpdatedUser, UpdatedDate | Ghi chú tự do; nội bộ. |
| Transaction (FolioCharge) | Note · CreatedUser · ShiftId, PaymentRef · HasRealCash, ChargedToTime, TaxFormulaVersion, BillType, PostMode | Ghi chú tự do; mã nhân viên; mã tham chiếu thanh toán (truy ra giao dịch thẻ); nội bộ. |
| Transaction (FolioPayment) | PaymentRef · Note · CreatedUser · Price, Quantity, TaxRate, ServiceRate, chiết khấu, TotalFirstTax / TotalService / TotalTax · BindingCode, ChargedToTime, HasRealCash, TaxFormulaVersion, BillType | Mã chuyển khoản / POS; ghi chú; mã nhân viên; trường doanh thu không áp dụng cho dòng thanh toán. |
| Service | UnitId, WarehouseId, BillType · IsAllowEditPrice, RequirePaymentRef · ValidFrom, ValidTo · audit | Cấu hình kho / thao tác; nội bộ. |
| Partner | TaxCode, Phone, Email, Address · audit | Định danh / liên hệ — đối tác có thể là cá nhân. |
| Service type, Partner group, Payment, Booking status, Room type | Chỉ cột audit (CreatedUser, CreatedDate, UpdatedUser, UpdatedDate) | Nội bộ. |
| Không có view | Customer · ReservationRoomCustomer · StayDeclaration* · EInvoice* · Notification* · Complaint · CommandRequest · `adm.*` | Giấy tờ, ngày sinh, địa chỉ khách; người mua / mã số thuế / khoá nhà cung cấp; địa chỉ nhận thông báo; nội dung tự do; nhật ký và người dùng. |

**Họ tên người** chỉ còn ở **một** cột: `rpt.Reservation.OrdererFullName` (tên người đặt) — cần cho danh sách đơn đến / đi và công nợ theo người đặt; hệ thống tự ghi đè bằng chữ «ĐÃ ẨN DANH» khi khách yêu cầu ẩn danh hoá. Muốn bỏ hẳn: xoá cột khỏi khối `Reservation` trong `report-views.sql` và chạy lại.

### 3.2 Quy ước dữ liệu khi viết truy vấn

- **Sổ giao dịch chỉ ghi thêm.** Doanh thu hiệu lực = `rpt.FolioCharge` với `Page <> 100` (trang 100 = giao dịch đã huỷ: dòng gốc và dòng đảo dấu cùng ở trang 100, cộng lại bằng 0). Điều chỉnh, đền bù, giảm giá mang số **âm** — cộng thẳng `Total`.
- Báo cáo hệ thống tách **đền bù** (`BindingCode = 'COMPENSATION'`) khỏi doanh thu; nếu muốn khớp, loại nó ra: `ISNULL(BindingCode, '') <> 'COMPENSATION'`. Các `BindingCode` thường gặp: `ROOM_DAY`, `ROOM_HOUR`, `EAL_IN`, `EAL_OUT`, `CANCEL_FEE`, `COMPENSATION` (rỗng = dịch vụ thường).
- `FolioCharge.Total = TotalFirstTax + TotalService + TotalTax` (VND). Lọc kỳ theo `DateSystem` (ngày hệ thống = ngày kinh doanh), không theo `CreatedDate` (giờ ghi thật).
- **Dấu của `FolioPayment.Total`:** `Payment`, `Deposit`, `Receivable` mang số **âm** (tiền vào làm giảm số dư folio), `Refund` dương — lấy `ABS(Total)` khi cần số thu. Loại `Page = 100` khi tính tiền đã thu.
- `IsCash = 1` là tiền mặt (thuộc ca `ShiftId`). Phương thức thu = `FolioPayment.ServiceId` → `rpt.Service`.
- **Luôn lọc khoảng ngày hẹp.** Chỉ mục có sẵn: `Transaction (HotelId, DateSystem)`, `Reservation (HotelId, CreatedDate)` và `(HotelId, Status)`, `ReservationRoom (HotelId, RoomId, Status, CheckInTime, CheckOutTime)`. **Chưa có** chỉ mục `ReservationRoomPrice (HotelId, [Date])` — khi bảng lớn nên thêm (đổi cấu trúc bảng lớn là việc có duyệt riêng, không nằm trong script): `CREATE INDEX IX_ReservationRoomPrice_HotelId_Date ON dbo.ReservationRoomPrice (HotelId, [Date]) INCLUDE (ReservationRoomId, RoomId, Price, IsEffective, Status);`
- Tên cột `Date`, `Order` trùng từ khoá: viết `[Date]`, `[Order]`.
- Tham số trong truy vấn viết `@tên`; ô **khoảng ngày** mở thành hai tham số `@<tên>From` và `@<tên>To` (kiểu Date, hai đầu đều tính).

### 3.3 Ví dụ truy vấn

Doanh thu theo ngày (ô lọc: khoảng ngày tên `Ky`):

```sql
SELECT c.DateSystem AS Ngay, SUM(c.Total) AS DoanhThu
FROM rpt.FolioCharge c
WHERE c.Page <> 100
  AND ISNULL(c.BindingCode, '') <> 'COMPENSATION'
  AND c.DateSystem >= @KyFrom AND c.DateSystem < DATEADD(DAY, 1, @KyTo)
GROUP BY c.DateSystem
ORDER BY c.DateSystem
```

Doanh thu theo nhóm dịch vụ (ô lọc: khoảng ngày `Ky`; ô chọn `Nhom` — xem mục 4):

```sql
SELECT st.Name AS NhomDichVu, SUM(c.Total) AS DoanhThu
FROM rpt.FolioCharge c
JOIN rpt.Service s ON s.Id = c.ServiceId
JOIN rpt.ServiceType st ON st.Id = s.ServiceTypeId
WHERE c.Page <> 100
  AND c.DateSystem >= @KyFrom AND c.DateSystem < DATEADD(DAY, 1, @KyTo)
  AND st.Id = CAST(@Nhom AS int)
GROUP BY st.Name
```

Đơn sẽ đến hôm nay (theo ngày hệ thống):

```sql
SELECT r.BookingReference, r.OrdererFullName, rr.CheckInTime, rr.CheckOutTime
FROM rpt.ReservationRoom rr
JOIN rpt.Reservation r ON r.Id = rr.ReservationId
WHERE rr.Status = 1
  AND rr.CheckInTime >= (SELECT [Date] FROM rpt.TimeSystem)
  AND rr.CheckInTime < DATEADD(DAY, 1, (SELECT [Date] FROM rpt.TimeSystem))
ORDER BY rr.CheckInTime
```

## 4. Tham số của báo cáo: danh sách chọn bằng truy vấn và ngày mặc định

Hợp đồng JSON của tham số (hình lưu trong `adm.ReportDataSet` và thân API; camelCase, `kind` là số theo `ReportParameterKind`: Date = 1 · DateRange = 2 · Number = 3 · Text = 4 · Select = 5 · Checkbox = 6 · MultiSelect = 7):

```json
{ "name": "Nhom", "label": "Nhóm dịch vụ", "kind": 5, "required": true, "default": null, "optionsQuery": "SELECT Id, Name FROM rpt.ServiceType WHERE Nature = 0 AND Status = 1 ORDER BY Name" }
```

- **`optionsQuery`**: bắt buộc với `Select` / `MultiSelect`, để trống với kiểu khác. Là một câu `SELECT` trả **đúng hai cột** (giá trị, chữ hiển thị), tối đa **200 dòng**, **không** dùng tham số `@`; đi qua cùng cổng kiểm + khoá khách sạn + bộ chạy chỉ đọc như câu truy vấn chính — nên danh sách luôn là của khách sạn đang chọn. Đây là lý do các view danh mục (`RoomType`, `ServiceType`, `Service`, `Partner`, `PartnerGroup`, `PaymentMethod`, `BookingStatus`, `Room`) đều có sẵn `Id` + `Code` / `Name`.
  Khi chạy thật, lõi dùng câu của bản **ĐÃ PHÁT HÀNH** (không bao giờ bản nháp); giá trị người xem gửi lên phải thuộc danh sách vừa lấy. Khi soạn, nút xem thử danh sách gọi `GET ReportAuthor/Options?code=&parameter=` (quyền `Author` của «Quản lý báo cáo») chạy câu **nháp**.
  Ví dụ: `SELECT Id, Code + N' - ' + Name FROM rpt.RoomType WHERE Status = 1 ORDER BY [Order]` · `SELECT Id, Name FROM rpt.PartnerGroup WHERE Status = 1 ORDER BY Name` · `SELECT Id, Name FROM rpt.Service WHERE Status = 1 ORDER BY Name`.
- **Ngày mặc định tương đối** (`default`, tính theo giờ máy chủ mỗi lần mở báo cáo; thẻ lạ ⇒ lỗi khi lưu; thẻ lưu nguyên trong JSON):
  - kiểu `Date`: `today` (hôm nay) · `month-start` (ngày 1 tháng này) · hoặc `yyyy-MM-dd`;
  - kiểu `DateRange`: `month-to-date` (từ ngày 1 tháng này đến hôm nay) · `last-month` (cả tháng trước) · `today` · hoặc `yyyy-MM-dd,yyyy-MM-dd`.

> Hợp đồng này do lõi (module `ReportCenter`) cài đặt; PMS không có mã riêng cho phần này — chỉ cung cấp các view danh mục ở trên để câu `optionsQuery` chạy được.

### 4.1 Thư viện ô lọc của PMS

«Quản lý báo cáo» ▸ «Thư viện ô lọc» là nơi khai MỘT lần nhãn · kiểu · mặc định · câu lấy lựa chọn của một ô lọc, báo cáo nào cần thì chọn «Thêm từ thư viện». Giá trị được **sao** vào báo cáo (sửa thư viện không đổi báo cáo đã soạn), **mã ô = tên tham số SQL**. Script `scripts/sql/2026-12-22_report-parameter-library-pms.sql` nạp 12 ô dưới đây (cộng ô `Ky` — «Kỳ báo cáo», khoảng ngày — do script của lõi nạp sẵn). Chỉ thêm ô còn thiếu, không đè ô đã sửa tay; mã không đổi sau khi tạo. Bài kiểm `PmsReportLibraryTests` đọc chính tệp script, cho từng ô qua luật ô và cổng kiểm câu truy vấn của lõi, và buộc mọi mã có mặt trong bảng này.

| Mã (tham số SQL) | Nhãn | Kiểu | Lấy lựa chọn từ | Cách dùng trong câu SELECT |
|---|---|---|---|---|
| `@KyFrom` · `@KyTo` | Kỳ báo cáo | Khoảng ngày, mặc định «Từ đầu tháng» | (ô của lõi) | `WHERE x.DateSystem >= @KyFrom AND x.DateSystem < DATEADD(DAY, 1, @KyTo)` |
| `@Ngay` | Ngày | Ngày, mặc định hôm nay | — | `WHERE x.DateSystem = @Ngay` (cột kinh doanh theo ngày hệ thống, không phải giờ ghi thật) |
| `@LoaiPhongIds` | Loại phòng | Chọn nhiều | `rpt.RoomType` đang dùng | `(@LoaiPhongIds IS NULL OR rr.RoomTypeId IN (SELECT CAST(value AS int) FROM STRING_SPLIT(@LoaiPhongIds, N',')))` |
| `@NhomDichVuIds` | Nhóm dịch vụ | Chọn nhiều | `rpt.ServiceType` doanh thu (`Nature = 0`) đang dùng | cùng khuôn trên, lọc `s.ServiceTypeId` (nối `rpt.FolioCharge.ServiceId` → `rpt.Service`) |
| `@DichVuIds` | Dịch vụ | Chọn nhiều | `rpt.Service` doanh thu đang dùng (tên kèm nhóm) | cùng khuôn trên, lọc `c.ServiceId` |
| `@HinhThucThanhToanIds` | Hình thức thanh toán | Chọn nhiều | `rpt.Service` thuộc nhóm thanh toán (`Nature = 1`) | cùng khuôn trên, lọc `p.ServiceId` của `rpt.FolioPayment` |
| `@LoaiThanhToanIds` | Loại thanh toán | Chọn nhiều | Cố định: 0 Thanh toán · 1 Đặt cọc · 2 Hoàn tiền · 3 Ghi công nợ | cùng khuôn trên, lọc `p.PaymentKind` |
| `@NhomNguonKhachIds` | Nhóm nguồn khách | Chọn nhiều | `rpt.PartnerGroup` đang dùng | cùng khuôn trên, lọc `r.PartnerGroupId` của `rpt.Reservation` |
| `@NguonDatIds` | Nguồn đặt phòng | Chọn nhiều | `rpt.BookingStatus` đang dùng (kênh đặt, không phải trạng thái đơn) | cùng khuôn trên, lọc `r.BookingStatusId` |
| `@TrangThaiDon` | Trạng thái đơn | Danh sách chọn (một giá trị) | Cố định, nhãn tiếng Anh: Booked 1 · In-house 3 · Checked out 4 · Cancelled 2 · No-show 0 | `(@TrangThaiDon IS NULL OR r.Status = CAST(@TrangThaiDon AS int))` |
| `@HinhThucThue` | Hình thức thuê | Danh sách chọn (một giá trị) | Cố định: 0 Theo ngày · 1 Theo giờ | `(@HinhThucThue IS NULL OR rr.RentalType = CAST(@HinhThucThue AS int))` |
| `@GomDaHuy` | Gồm giao dịch đã huỷ | Hộp kiểm (bit) | — | `(@GomDaHuy = 1 OR c.Page <> 100)` — dòng `Page = 100` là giao dịch đã huỷ (gốc + dòng đảo dấu, cộng lại bằng 0) |
| `@TuKhoa` | Từ khoá | Chữ | — | `(@TuKhoa IS NULL OR r.BookingReference LIKE N'%' + @TuKhoa + N'%')` |

Quy ước khi dùng:
- Ô chọn nhiều gửi vào dạng chuỗi `'1,3,5'` (không chọn gì = `NULL` = «tất cả»): luôn tách bằng `STRING_SPLIT` như khuôn trên, không ghép chuỗi vào câu. Ô chọn một cũng là chuỗi — `CAST(@X AS int)` trước khi so với cột số.
- Ô bỏ trống nhận `NULL`, nên mọi điều kiện lọc viết dạng `(@X IS NULL OR …)`. Hộp kiểm là `bit` (bỏ trống nhận `NULL`), nên viết điều kiện chịu được cả `NULL` lẫn `0` như khuôn ở dòng `@GomDaHuy`.
- Mỗi danh sách chọn tối đa **200 dòng** (quá thì lõi báo lỗi, không cắt âm thầm). Vì vậy thư viện **không có** ô «Phòng» (phòng vật lý của khách sạn lớn có thể quá 200) và ô «Đối tác» (danh bạ đối tác tăng không giới hạn). Cần lọc theo hai chiều này: dùng ô «Từ khoá» (`@TuKhoa`) hoặc khai một ô riêng trong báo cáo kèm câu lấy lựa chọn đã thu hẹp (vd chỉ đối tác công ty đang dùng).
- Danh mục đổi (thêm hạng phòng, nhóm dịch vụ…) thì danh sách của ô tự cập nhật vì câu lấy lựa chọn chạy lại mỗi lần mở ô; báo cáo chỉ giữ nhãn và câu truy vấn đã sao.
- Muốn thêm ô mới cho PMS: thêm một dòng vào khối `INSERT @Lib` của script (câu lấy lựa chọn: một `SELECT` hai cột trên `rpt.*`, không dùng `@`, tối đa 200 dòng), thêm một dòng vào bảng trên, chạy bài kiểm `PmsReportLibraryTests`, rồi chạy script (chạy thử rồi chạy thật).

## 5. Thêm một view mới

1. Mở `scripts/sql/2026-12-21_report-views.sql`; thêm **một** khối `INSERT @V (Name, Body) VALUES (N'<Tên>', N'/* chú thích */ SELECT … FROM dbo.<bảng> WHERE HotelId = {HOTEL}…')` cùng khuôn với các khối có sẵn.
2. Luật bắt buộc (có test canh: `BE/Tests/App.Tests.PMS/Modules/ReportAuthor/ReportViewsScriptTests.cs`):
   - **một bảng**, không `JOIN` / `UNION` / `*` / ngoặc trong danh sách cột; bảng phải có cột `HotelId` (thực thể `IHotelScoped`);
   - `WHERE HotelId = {HOTEL}` (`{HOTEL}` được thay bằng `CAST(SESSION_CONTEXT(N'HotelId') AS int)`); thêm điều kiện khác bằng `AND` nếu cần (vd `AND Nature = 0`);
   - chú thích đầu view có: tên view, `Nguồn: dbo.<bảng>`, và dòng `ĐÃ LOẠI: <cột> (lý do)`;
   - **liệt kê cột tường minh**, mặc định **không** lấy: số điện thoại, email, địa chỉ, ngày sinh, giấy tờ, thẻ / tài khoản, mã tham chiếu thanh toán, ghi chú / nhận xét tự do, họ tên người, mật khẩu / khoá / cấu hình nhà cung cấp, nhật ký, cột audit. Cần một cột trong số đó ⇒ nêu lý do ở chú thích và báo người duyệt;
   - nội dung khối **không chứa dấu nháy đơn** (script ghép khối vào chuỗi động; điều kiện cần chuỗi chữ thì để người viết truy vấn tự lọc, đừng đưa vào view).
3. Thêm một dòng cho view mới vào bảng ở mục 3 của tài liệu này (liệt kê **đủ cột** — test đối chiếu) và mục 3.1.
4. Chạy lại script (chạy thử rồi chạy thật). Cuối script có kiểm tự động: mọi đối tượng trong `rpt` phải là view, lọc theo khoá khách sạn và không có tên cột nhạy cảm — vi phạm ⇒ ROLLBACK.
5. Không cần cấp quyền lại: tài khoản chỉ đọc có `SELECT` trên cả schema `rpt`. Schema khác tạo **sau** này chưa bị `DENY` — chạy lại `report-reader.sql`.

## 6. Mã lỗi script (tra nhanh)

`report-views.sql`: 52921 không tạo được view (thiếu bảng / cột) · 52922 schema `rpt` không thuộc `dbo` · 52923 `rpt` có đối tượng không phải view · 52924 có view không lọc theo khoá khách sạn · 52925 có cột tên nhạy cảm · 52926 số view không khớp.
`report-reader.sql`: 52931 chưa có login · 52932 login là sysadmin / có quyền máy chủ · 52933 user mồ côi cùng tên · 52934 user đã thuộc vai trò CSDL · 52935 user có quyền khác · 52936 `rpt` có đối tượng không phải view · 52937 `rpt` không thuộc `dbo` · 52938 kiểm quyền sau khi cấp không đạt · 52939 `@LoginName` không hợp lệ.
Chung: 52001 sai bảng mã (chạy `sqlcmd -f 65001`) · 52002 chạy nhầm CSDL · 52003 chưa điền `@ConfirmDb`.

## 7. Kiểm bảo mật tay (người điều phối làm một lần sau khi bật)

Đăng nhập **bằng chính login chỉ đọc**; **không gõ mật khẩu trên dòng lệnh** (PowerShell):

```powershell
$env:SQLCMDPASSWORD = '<mật khẩu của login>'      # lấy từ nơi bạn đã lưu; không in ra
sqlcmd -S <máy chủ> -d <CSDL nghiệp vụ> -U hms_report_reader -C -f 65001 -Q "<câu lệnh>"
Remove-Item Env:SQLCMDPASSWORD                     # xong thì xoá
```

Kết quả mong đợi (khối câu lệnh đầy đủ ở cuối `2026-12-21_report-reader.sql`):

| Câu lệnh | Mong đợi |
|----------|----------|
| `SELECT SUSER_SNAME(), IS_SRVROLEMEMBER(N'sysadmin'), IS_MEMBER(N'db_owner'), IS_MEMBER(N'db_datareader')` | `hms_report_reader`, 0, 0, 0 |
| `SELECT TOP 1 * FROM dbo.Reservation` (và `dbo.[Transaction]`, `dbo.Customer`, `dbo.Hotel`, `adm.SchemaVersion`) | **Msg 229** (SELECT permission was denied) |
| `INSERT INTO dbo.Payment (…)` · `UPDATE dbo.Hotel SET …` · `DELETE FROM dbo.Reservation …` · `UPDATE rpt.RoomType SET …` | **Msg 229** |
| `SELECT COUNT(*) FROM rpt.Reservation` (không đặt khoá khách sạn) | **0** |
| `EXEC sys.sp_set_session_context @key = N'HotelId', @value = <Id>, @read_only = 1;` rồi `SELECT COUNT(*) FROM rpt.Reservation WHERE HotelId <> <Id>` | **0** (và `SELECT COUNT(*) FROM rpt.Reservation` > 0 nếu khách sạn có đơn) |
| cùng phiên: `SELECT COUNT(*) FROM dbo.Reservation` | **Msg 229** (view đọc được nhờ chuỗi quyền sở hữu, bảng gốc vẫn bị chặn) |
| cùng phiên: `EXEC sys.sp_set_session_context @key = N'HotelId', @value = <Id khác>;` | **Msg 15664** (khoá chỉ đọc, không đổi được) |
| `SELECT TOP 1 OrdererPhone FROM rpt.Reservation` | **Msg 207** (không có cột) |

Nếu **bất kỳ** mục nào khác mong đợi (nhất là có dòng của khách sạn khác hoặc đọc được bảng gốc): **gỡ ngay** `ConnectionStrings__ReportReader` khỏi môi trường (tính năng tự tắt), báo người phụ trách, **không** cấp quyền `Author` / `AuthorPublish` của «Quản lý báo cáo».
