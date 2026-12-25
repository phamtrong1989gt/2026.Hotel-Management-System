---
id: PLAN-MOD-08
type: plan
module: MOD-08
title: Kế hoạch code MOD-08 Giao dịch, Folio và thanh toán
version: 0.1
status: draft
srs_version: 0.24
contract: SRS-FLOWS@0.4.47
updated: 2026-11-20
---
# Kế hoạch code MOD-08 Giao dịch, Folio và thanh toán

Giả định công nghệ (người dùng đã đồng ý, không phải điều SRS quy định): backend .NET 10 kiến trúc modular monolith, mỗi MOD là một module có ranh giới dữ liệu và giao diện công bố qua khung nhìn VW, lệnh CMD, sự kiện EV, cổng GATE; giao diện Angular 21 trở lên; cơ sở dữ liệu quan hệ có giao dịch và khoá mức dòng; một cơ sở dữ liệu cho công ty, nhiều khách sạn, mọi truy vấn kèm `HotelId`; đăng nhập, phân quyền theo mã hành động và nhật ký (`AuditLog`) do core của người dùng cung cấp qua một adapter. Cách core thực hiện chưa biết.

Cách đọc file này: mã BR, AC, OQ, VW, CMD, EV, TX, GATE, NA, XF, CF, INV, DC, GAP trỏ vào `SRS/docs/modules/MOD-08_giao-dich-folio/` (file chức năng `04_F01` đến `04_F11`, `05_du-lieu.md`, `06_tich-hop.md`, `07_nghiem-thu*.md`, `08_diem-mo.md`) và hợp đồng `SRS/docs/03_luong-xuyen-module.md` (mục 3.4 cổng, mục 3.5 danh mục NA, mục 7 khoá). Kích cỡ story: S khoảng một ngày, M hai đến ba ngày, L bốn đến sáu ngày cho một người; không có XL vì XL đã tách. Nhóm `F00` là việc nền chung của module, không phải chức năng của SRS. Tên điểm vào API và tên lớp trong file này là đề xuất.

## 1. Tóm tắt

| Mục | Nội dung |
|---|---|
| Tầng và đợt | Tầng 2 Lõi (mục 3.1 hợp đồng); đợt 3 cùng MOD-06 vì số dư từng bill quyết định Check-out, Huỷ, NoShow và đơn hoàn tất (DC-15, DC-16). Các kiểm NA của GATE-05 (F09-05 đến F09-09) chỉ chạy thật khi MOD-11 hoàn thiện Đóng ngày ở đợt 4 |
| Phụ thuộc xuống | MOD-02 (VW-07: dịch vụ, mã gán, CF-10, CF-11, CF-12, CF-29, CF-31), MOD-03 (VW-09: đối tác, cờ `IsDefault`), MOD-04 (VW-08: giá giờ, phụ phí), MOD-06 (VW-03, VW-04: phòng-đơn, đơn), MOD-11 (VW-01: ngày hệ thống). MOD-06 và MOD-08 là một nút khi kiểm vòng phụ thuộc: MOD-08 đọc dữ liệu đơn của MOD-06, MOD-06 chỉ đi sang MOD-08 qua cổng, CMD-02 và VW-06, VW-22 |
| Module phụ thuộc vào module này | MOD-09, MOD-10, MOD-12, MOD-13, MOD-15 (khai `used_by`); thêm MOD-06 (đọc VW-06 và VW-22, gọi CMD-02, nhận kiểm GATE-02, GATE-03, GATE-04, GATE-12), MOD-11 (gọi kiểm GATE-05 và GATE-06), MOD-14 (nhận EV-26) |
| Quy mô SRS | 11 chức năng, 227 BR, 396 AC, 78 OQ trong đó 25 còn mở, 5 luồng LF, 35 mã hành động (3 mã khai `default: deny`: `M08-F04-REPLACE`, `M08-F02-ADD_COMPENSATION`, `M08-F02-ADD_DISCOUNT`) |
| Mức rủi ro | Cao: đây là sổ cái tiền chỉ ghi thêm, mọi đường ghi dùng chung một hàm tính thuế phí và một thứ tự khoá nhiều tầng (`TimeSystem`, `Reservation`, `Shift`, `Transaction`, `Product`); sai một chỗ là lệch tiền, hai phiên ghi chen nhau làm hoàn tiền vượt số thừa, hoặc Check-out để lại bill khác 0 |
| Việc nền tảng phải có trước | Bảng và dịch vụ của nền tảng ứng dụng mà SRS gọi nhưng không giao cho module nào: `CommandRequest` (DC-08), `EventOutbox` và giao đồng bộ, khung lô `BatchOperation` và `BatchOperationItem` (DC-13), bộ chạy cổng (mục 3.4 hợp đồng). Xem mục 8 dòng N-1 |
| Story trong file này | 87 story: 10 S, 43 M, 34 L, không có XL (chi tiết mục 6) |

## 2. Mô hình dữ liệu cần cài

### 2.1 Bảng do MOD-08 làm chủ

| Bảng | Cột chính và ràng buộc | Khoá duy nhất hoặc chỉ mục bắt buộc | Nguồn mã | Ghi chú cài đặt |
|---|---|---|---|---|
| `Transaction` (định danh và liên kết) | `Id` int tự tăng; `HotelId` int bất biến chép từ đơn; `ReservationId` bắt buộc; `UseReservationRoomId` (phòng-đơn phát sinh, trống chỉ khi loại dịch vụ `RequireRoom` false); `FolioReservationRoomId` (trống là sổ quỹ chung); `RoomId` snapshot; `ServiceId`; `ReferentId` và `ReferentType` (0 Cancel, 1 CreateCancel, 2 Edit, 3 Replace); `ShiftId` trống được | Duy nhất có điều kiện: `ReferentId` khi `ReferentType` bằng 1 (INV-25). Chỉ mục (`HotelId`, `ReservationId`, `FolioReservationRoomId`, `Page`) cho Balance theo Folio và bill | `05_du-lieu.md` bảng Transaction; BR-M08-001, BR-M08-005, BR-M08-063; INV-16, INV-25 | Mọi khoá tham chiếu phải cùng `HotelId`: kiểm ở máy chủ khi ghi và có kiểm NA-18 phát hiện lệch. `Transaction` không có `UpdatedDate` và `UpdatedUser` |
| `Transaction` (snapshot dịch vụ) | `ServiceName` nvarchar(200); `BindingCode` varchar(50) trống được (`ROOM_DAY`, `ROOM_HOUR`, `EAL_IN`, `EAL_OUT`, `CANCEL_FEE`, `COMPENSATION`); `IsDiscountTrans` bit mặc định 0 (cột thêm ở 0.4.29, D70); `Nature` 0 Revenue hoặc 1 Payment; `PaymentKind` 0 Payment, 1 Deposit, 2 Refund, 3 Receivable, trống với Revenue; `IsCash`; `BillType` 0 hoặc 1; `TaxRate` và `ServiceRate` decimal(5,3); `IsNET`; `TaxFormulaVersion` int mặc định 1 | Không | BR-M08-011, BR-M08-178; DC-05; INV-08 | Chép lúc ghi, bất biến: dịch vụ gốc sửa sau không đổi giao dịch cũ. `TaxRate`, `ServiceRate` chọn `decimal(5,3)` theo OQ-M08-002 |
| `Transaction` (tiền) | `Price` decimal(15,2) không âm; `Quantity` decimal(15,3) khác 0; `DiscountRate` decimal(15,3) từ 0 đến 100; `DiscountPrice`; `TotalDiscount`; `TotalFirstTax`; `TotalService`; `TotalTax`; `Total`; `Page` int từ 1 đến CF-08 (tối đa 99) hoặc 100 khi đã huỷ | CHECK `Total` bằng `TotalFirstTax` cộng `TotalService` cộng `TotalTax`. Chỉ mục (`HotelId`, `DateSystem`) kèm cột phủ `ReservationId`, `UseReservationRoomId`, `Nature`, `BindingCode`, `PaymentKind`, `IsDiscountTrans`, `Total`, `TotalFirstTax` cho VW-05 dạng tổng; chỉ mục (`HotelId`, `ReservationId`) cho dạng tổng khi có danh sách đơn không nêu khoảng ngày | BR-M08-004, BR-M08-008, BR-M08-009, BR-M08-010, BR-M08-012, BR-M08-181, BR-M08-195 | Không lưu `Balance` (INV-02). Dấu của `Total` do bảng DC-09 quyết định, người dùng luôn nhập số dương (BR-M08-009). Trần: `Price` không quá 9,999,999,999,999 và `Quantity` không quá CF-43 (BR-M08-195) |
| `Transaction` (vận hành) | `DateSystem` datetime2 lưu 00:00:00; `PaymentRef` nvarchar(50) trống được; `PostMode` tinyint 0 Normal hoặc 1 Adjustment; `HasRealCash` bit mặc định 1 (0.4.40); `ChargedToTime` datetime2 chỉ ở `ROOM_HOUR` và `EAL_OUT` (0.4.5); `Note` nvarchar(500); `CreatedDate`; `CreatedUser` int mã người dùng của core | Duy nhất có điều kiện INV-28: (`UseReservationRoomId`, `DateSystem`, `BindingCode`) với `BindingCode` thuộc bốn mã tiền phòng, `Page` khác 100, `PostMode` Normal hoặc trống, `ReferentType` khác Edit | BR-M08-007, BR-M08-118, BR-M08-137, BR-M08-138, BR-M08-170, BR-M08-193, BR-M08-215 | `DateSystem` so sánh theo phần ngày ở mọi nơi. Ràng buộc INV-28 chạy trên cột `Page` mà huỷ đổi sang 100, nên huỷ giải phóng ô tiền phòng để tính lại. SRS nói ràng buộc chỉ áp cho giao dịch tạo sau nâng cấp (BR-M08-170); hệ thống mới bắt đầu bằng cơ sở dữ liệu trắng nên áp cho mọi dòng (xem mục 8.3 dòng S-2) |
| `TransactionItem` | `Id`; `HotelId`; `TransactionId`; `ProductId`; `ProductName` snapshot; `WarehouseId` trống được; `Quantity` decimal(10,3) âm khi đối trừ; `Price`; `Total` bằng Giá nhân Số lượng làm tròn đồng; `CreatedDate`; `CreatedUser` | Chỉ mục (`TransactionId`) | `05_du-lieu.md`; BR-M08-044, BR-M08-049, BR-M08-062, BR-M08-225 | Cột mới theo hợp đồng 0.4.46 và 0.4.47: `WarehouseId` chép từ `Service.WarehouseId`; trống thì lấy `Warehouse.Id` của kho `Code` bằng `KHO_CHINH`; khách sạn không có kho này thì để trống và MOD-12 đọc là Kho chính. Dòng điều chỉnh âm chép kho từ dòng chi tiết gốc, dòng đối trừ của huỷ chép kho của dòng gốc (AC-M08-390, AC-M08-391) |
| `FolioSetting` | `Id`; `HotelId` duy nhất; `MaxPage` int từ 1 đến 99 mặc định 6 (CF-08); `MaxQuantity` decimal(15,3) từ 1 đến 9,999.999 mặc định 100 (CF-43); `AllowManualHourPrice` bit mặc định tắt (CF-46); bốn cột audit | Duy nhất (`HotelId`) | BR-M08-109, BR-M08-110, BR-M08-111, BR-M08-203, BR-M08-212 | Thiếu dòng thì đọc là 6, 100 và tắt, không tự tạo dòng (CR-07). Lưu so `ExpectedUpdatedDate` với `UpdatedDate` (trống thì `CreatedDate`) |
| `FolioPageInfo` | `Id`; `HotelId`; `ReservationId`; `FolioReservationRoomId` trống là sổ quỹ chung; `Page`; `ReceiverName` 200; `ReceiverAddress` 500; `ReceiverTaxCode` 20; `ReceiverPhone` 20; `ReceiverEmail` 100; `Note` 500; bốn cột audit | Duy nhất (`HotelId`, `ReservationId`, `FolioReservationRoomId`, `Page`) với khoá trống tính là một giá trị | BR-M08-112, BR-M08-113, BR-M08-114, BR-M08-209 | Duy nhất trên cột có thể null: dùng chỉ mục duy nhất coi null bằng nhau hoặc cột tính. Không gắn `Customer` (D37). Chuyển trang và chuyển Folio không chuyển bảng này (BR-M08-114). Ẩn danh hoá bằng M08-F01-CLEAR_PAGE_INFO (OQ-M08-026) |
| `PartnerReceipt` | `Id`; `HotelId`; `PartnerId` (cùng `HotelId`, khác đối tác mặc định, INV-37); `ServiceId` (Payment không `IsCash`); `Kind` 0 phiếu thu hoặc 1 phiếu đảo; `Amount` decimal(15,2) luôn dương; `PaymentRef`; `ReversesReceiptId`; `Note`; `DateSystem`; `CreatedDate`; `CreatedUser` | Duy nhất có điều kiện: `ReversesReceiptId` khi khác trống (một phiếu bị đảo tối đa một lần) | BR-M08-127, BR-M08-128, BR-M08-131, BR-M08-134, BR-M08-192; INV-37 | Chỉ ghi thêm, không có cột sửa. Không gắn đơn, không gắn ca (BR-M08-204) |
| `PartnerReceiptAllocation` | `Id`; `HotelId`; `PartnerReceiptId`; `TransactionId` (giao dịch Receivable); `Amount` lớn hơn 0 và không vượt phần còn nợ; `CreatedDate`; `CreatedUser` | Duy nhất (`PartnerReceiptId`, `TransactionId`) | BR-M08-132, BR-M08-133, BR-M08-221 | Dòng phân bổ 0 không ghi. Phiếu đảo không có dòng phân bổ riêng |

### 2.2 Bảng và cột của module khác mà MOD-08 đọc

| Bảng | Cột chính và ràng buộc | Khoá duy nhất hoặc chỉ mục bắt buộc | Nguồn mã | Ghi chú cài đặt |
|---|---|---|---|---|
| `Service`, `ServiceType`, `HotelServiceBinding` (MOD-02) | `Nature`, `PaymentKind`, `IsCash`, `BillType`, `Price`, `TaxRate`, `ServiceCharge`, `IsNET`, `IsAllowEditPrice`, `IsDiscountTrans`, `ValidFrom`, `ValidTo`, `RequirePaymentRef`, `WarehouseId`; loại dịch vụ `RequireRoom`; mã gán sáu giá trị | - | VW-07; BR-M08-023, BR-M08-188, BR-M08-208, BR-M08-224, BR-M08-225 | Chỉ đọc qua VW-07, không truy vấn thẳng bảng. Cờ `IsCash` do MOD-02 bắt buộc chọn rõ (AC-M08-394) |
| `Hotel` (MOD-02) | `CompensationRequiresComplaint` (CF-29), `GateRunTimeoutSeconds` (CF-31, mặc định 60), CF-10, CF-11, CF-12 | - | VW-07; BR-M08-014, BR-M08-144 | CF-31 đọc mỗi lệnh ghi để đặt thời hạn chờ khoá |
| `Reservation`, `ReservationRoom`, `ReservationRoomPrice` (MOD-06) | Trạng thái nhóm SM-01, `RentalType`, ngày giờ nhận trả, giờ thực, giờ chuẩn, giá từng đêm kèm `IsNET`, `AutoMoveToMain`, đối tác | - | VW-03, VW-04; BR-M08-006, BR-M08-040, BR-M08-076 | MOD-08 không ghi các bảng này |
| `Partner` (MOD-03), `Warehouse` (MOD-02) | `IsDefault` của đối tác; kho `KHO_CHINH` | - | VW-09, VW-07; BR-M08-053, BR-M08-225 | VW-09 luôn kèm `HotelId` của Folio (D75) |

### 2.3 Hạ tầng nền tảng MOD-08 dùng nhưng không làm chủ

| Bảng | Cột chính và ràng buộc | Khoá duy nhất hoặc chỉ mục bắt buộc | Nguồn mã | Ghi chú cài đặt |
|---|---|---|---|---|
| `CommandRequest` | (`HotelId`, `RequestId`, kết quả); chỉ lưu kết quả Thành công và `ERR-STATE` | Duy nhất (`HotelId`, `RequestId`); khoá con của lô (`BatchId`, số thứ tự dòng) | DC-08; BR-M08-013 | `ERR-BUSY`, `ERR-DAY`, `ERR-INPUT` và mọi từ chối khác không lưu |
| `EventOutbox` | Phong bì sự kiện theo DC-10, ghi cùng giao dịch | Duy nhất `EventId` | DC-10; EV-26 | EV-05 và EV-06 giao đồng bộ cho MOD-12 trong chính giao dịch, không qua outbox bất đồng bộ |
| `BatchOperation`, `BatchOperationItem` | Lô, trạng thái SM-09, kết quả từng dòng | Duy nhất khoá con (`BatchId`, số thứ tự dòng) | DC-13; BR-M08-122, BR-M08-214 | Hai loại thao tác của MOD-08 đăng ký vào khung (EP-16): `GHI_DICH_VU_THEO_SO_PHONG`, `TINH_TIEN_PHONG` |
| `AuditLog` (core) | Người, thời điểm, giá trị cũ và mới, `HotelId` | - | BR-M08-020; INV-14, INV-21; D32 | Qua adapter của core. Nhật ký không xoá và không che (D32) nên không ghi giá trị cũ của thông tin khách đã xoá (BR-M08-113) |

### 2.4 Dữ liệu khởi tạo (seed)

MOD-08 không có dữ liệu khởi tạo riêng. Không tạo trước dòng `FolioSetting` (CR-07, BR-M08-111). Mã gán dịch vụ (`ROOM_DAY` đến `COMPENSATION`) và dịch vụ thanh toán là dữ liệu cấu hình của MOD-02, nằm ở danh sách khởi tạo MOD-01 và MOD-02 (OQ-M01-008); thiếu mã gán thì MOD-08 chặn đúng luồng liên quan (BR-M08-023, BR-M08-222) chứ không chặn cả module.

## 3. Lệnh ghi và giao diện lập trình đề xuất

Tên điểm vào dưới đây là đề xuất. Tiền tố chung `/api/hotels/{hotelId}`; `hotelId` phải khớp ngữ cảnh khách sạn đã chọn (INV-05, BR-M08-001). Mọi lệnh ghi mang `requestId` do giao diện sinh khi mở hộp thoại và `expectedDate` là ngày hệ thống người dùng đang thấy (BR-M08-007, BR-M08-013), trừ lệnh lưu và xoá thông tin khách của bill và lệnh lưu `FolioSetting`. Đường dẫn của từng lệnh quyết định nguồn gọi để máy chủ chặn dịch vụ gán mã đặc biệt gửi sai đường (BR-M08-196). Các hàng ghi "trong tiến trình" là giao diện nội bộ giữa module, không mở ra ngoài.

| Điểm vào đề xuất | Mã lệnh hoặc chức năng | Đầu vào chính | Mã lỗi | Khoá giao dịch TX | Ghi chú |
|---|---|---|---|---|---|
| `GET /reservations/{reservationId}/folios` | M08-F01-VIEW | Bộ lọc trạng thái phòng, ba công tắc dấu dư nợ, ô tìm, trang | Đơn khác khách sạn trả "Dữ liệu không tồn tại" (BR-M08-028) | Không | Một Folio cho mỗi phòng-đơn cộng sổ quỹ chung nhãn MAIN, 10 Folio mỗi trang (BR-M08-029) |
| `GET /reservations/{reservationId}/folios/{folioKey}/bills` | M08-F01-VIEW | `folioKey` là mã phòng-đơn hoặc `main` | - | Không | Thẻ Trang: bill có giao dịch, nhãn HUỶ cho trang 100, nhãn CHƯA TẠO (BR-M08-031) |
| `GET /reservations/{reservationId}/ledger-summary` | M08-F01-VIEW | Bill đang chọn | - | Không | Các ô Tổng dư nợ, Tổng thanh toán, Tổng dịch vụ, Tổng tiền phòng, Tổng phí huỷ, Tổng đền bù, Tổng giảm giá toàn đơn (BR-M08-034, BR-M08-179) |
| `GET /transactions` | VW-05 dạng danh sách | Folio, trang, dịch vụ, phòng phát sinh, `PostMode`, khoảng `DateSystem` (tối đa 366 ngày), `Nature`, `PaymentKind`, danh sách `ServiceId`, `CreatedUser`, `ReservationId`, `RoomId`, `ReferentType`, `BindingCode`, `IsCash`, `ShiftId`; trang 50 mặc định, tối đa 100 | `ERR-INPUT` khi danh sách đơn rỗng hoặc quá 100 | Không | Cũng là nguồn của bảng giao dịch ở màn Folio. Luôn kèm `HotelId` ở lớp truy cập dữ liệu (BR-M08-184) |
| `GET /transactions/aggregates` | VW-05 dạng tổng gom | `groupBy` là `reservation`, `reservationRoom`, `serviceDate` hoặc `shift`; khoảng ngày tối đa 366 ngày hoặc danh sách tối đa 100 `ReservationId`; `readMark` | `ERR-INPUT` | Không | Trả `Total`, `TotalFirstTax`, số dòng; dạng `shift` trả `TotalPositive` và `TotalNegative` tách dấu (BR-M08-180 đến BR-M08-183, BR-M08-205, BR-M08-206) |
| `GET /transactions/{transactionId}` | M08-F01-VIEW_DETAIL | - | - | Không | Hộp thoại chỉ đọc, kèm dòng chi tiết và liên kết huỷ (BR-M08-037) |
| `PUT /reservations/{reservationId}/folio-page-infos` | M08-F01-EDIT_PAGE_INFO, TX-26 | `folioKey`, `page`, sáu cột nhập tay, `expectedUpdatedDate`, `requestId` | `ERR-STATE` (dòng bị người khác sửa hoặc xoá, Folio đã đóng sổ) | Khoá chia sẻ `Reservation`; không lấy `TimeSystem` nên không có `ERR-BUSY` | Email và độ dài chặn, mã số thuế chỉ cảnh báo mềm (BR-M08-112, BR-M08-209) |
| `DELETE /reservations/{reservationId}/folio-page-infos` | M08-F01-CLEAR_PAGE_INFO, TX-27 | Lý do 1 đến 500 ký tự, `requestId` | `ERR-STATE` | Khoá `Reservation` độc quyền; không lấy `TimeSystem` | Hành động nhạy cảm; AuditLog đếm số bill đã xoá, không ghi giá trị cũ (BR-M08-113) |
| `POST /reservations/{reservationId}/service-charges` | CMD-02 `Normal`; M08-F02-ADD, M08-F02-SAVE_AND_NEW | Dòng gồm `serviceId`, `useReservationRoomId`, Folio, `page`, `quantity`, `price`, chiết khấu, dòng sản phẩm, `note` | `ERR-INPUT`, `ERR-DAY`, `ERR-DUP`, `ERR-STATE`, `ERR-BUSY`; vướng GATE-09 theo BR-M08-017, BR-M08-195 | TX-05: `TimeSystem` chia sẻ, `Reservation` chia sẻ, `Shift` chia sẻ, `Product` độc quyền cho sản phẩm bật kho | Dịch vụ `COMPENSATION`, `CANCEL_FEE`, `IsDiscountTrans` bị chặn ở đường này (BR-M08-196). Phát EV-05 đồng bộ |
| `POST /reservations/{reservationId}/payments` | CMD-02 `Normal`; M08-F03-ADD, M08-F03-SAVE_AND_NEW | `paymentKind` 0 đến 3, `serviceId`, Folio, `page`, `amount`, `paymentRef`, `note` | Như trên; "Số tiền không thể bằng 0"; "Bạn chưa mở ca"; trần hoàn tiền và công nợ (BR-M08-117, BR-M08-017) | TX-05; dòng Refund hoặc Receivable lấy `Reservation` độc quyền ngay từ đầu (BR-M08-015 điểm a) | `PaymentRef` bắt buộc khi `RequirePaymentRef` của dịch vụ là true (BR-M08-188) |
| `POST /reservations/{reservationId}/payments/settle-bills` | M08-F03-PAY_ALL_BILLS | Danh sách (bill, dịch vụ), `expectedBillBalances` bắt buộc, `requestId`, `expectedDate` | `ERR-STATE` khi một bill lệch số dư; mã lỗi thiếu tham số chưa chốt (OQ-M08-075) | TX-05 một lần nhiều dòng; `Reservation` độc quyền ngay từ đầu | Một dòng vướng thì không ghi dòng nào (BR-M08-120) |
| `POST /reservations/{reservationId}/payments/on-behalf` | M08-F03-PAY_ON_BEHALF | `serviceId`, bill đích, `amount`, lý do 1 đến 500 ký tự | Chặn khi bill không có số dư dương | TX-05; `Reservation` độc quyền; cờ `PayOnBehalf` do máy chủ đặt | Hành động nhạy cảm (BR-M08-119, BR-M08-226) |
| `POST /reservations/{reservationId}/compensations` | M08-F02-ADD_COMPENSATION | Phòng liên quan, bill chịu ghi, số tiền dương, lý do bắt buộc | `ERR-STATE` khi CF-29 đã Bật; "Đền bù vượt số khách còn nợ [X]" | TX-05; `Reservation` độc quyền | `Quantity` −1, dịch vụ gán `COMPENSATION`, chỉ khi CF-29 Tắt (BR-M08-140 đến BR-M08-144) |
| `POST /reservations/{reservationId}/discounts` | M08-F02-ADD_DISCOUNT | Dịch vụ giảm giá, bill chịu ghi, kiểu `amount` hoặc `percent`, lý do bắt buộc | "Mã giảm giá [tên] không còn hiệu lực" (BR-M08-224) | TX-05; kiểu phần trăm lấy `Reservation` độc quyền để tính cơ sở | `Quantity` −1, không bị trần số dư (BR-M08-173 đến BR-M08-177) |
| `POST /reservations/{reservationId}/partial-adjustments` (ĐÃ BỎ 2026-12-23, Folio #55 / #68) | M08-F02-ADJUST_PARTIAL (ĐÃ BỎ 2026-12-23, Folio #55 / #68) | Danh sách (giao dịch gốc, kiểu `quantity`, `amount` hoặc `percent`, giá trị), lý do | "Số lượng điều chỉnh vượt số lượng còn lại [X]" | TX-05 mang `ReferentId`: khoá giao dịch gốc độc quyền theo `Id` tăng dần | Dòng cuối nhận phần dư (BR-M08-116, BR-M08-199) |
| `POST /batch-operations` | M08-F02-BATCH_ADD hoặc M08-F06-COMMIT | `type` là `GHI_DICH_VU_THEO_SO_PHONG` hoặc `TINH_TIEN_PHONG`, dòng, `requestId`, `expectedDate` | `ERR-LIMIT` khi lô thuộc một đơn quá CF-10; `ERR-DAY` dừng lô; dòng `ERR-BUSY` không dừng lô | TX-16: mỗi dòng gọi TX-05 riêng, khoá con (`BatchId`, số thứ tự dòng) | Phạm vi khách sạn tự chia nhiều lô, lô con `RequestId` sinh xác định (BR-M08-122, BR-M08-219) |
| `POST /batch-operations/{batchId}/retry` | Thử lại dòng lỗi | `requestId` mới | Như lô | TX-16 | Lệnh mới, chỉ chạy dòng Lỗi, cập nhật cùng `BatchOperation`, phát EV-26 (BR-M08-214) |
| `GET /batch-operations/{batchId}` | Kết quả lô | - | - | Không | Bảng kết quả từng dòng (Đã xử lý, Bỏ qua do trùng, Cần xác nhận lại, Lỗi, Chưa xử lý (ERR-DAY)) |
| `GET /room-charge-previews` | M08-F06-VIEW_DAY, VIEW_HOUR, VIEW_EAL_IN, VIEW_EAL_OUT | `variant`, phạm vi một đơn hoặc toàn khách sạn, tầng, đơn, loại thuê, trang, `checkoutTime` do MOD-06 truyền | Dòng lỗi `PHONG_KHONG_CON_CHECKIN`, `THIEU_GIA`, `THIEU_MOC_GIO`, `TRUNG`; dòng chỉ xem `CHUA_CO_GIO_RA` | Không (chỉ đọc) | Tối đa 100 dòng mỗi trang; "Chọn tất cả theo bộ lọc" (BR-M08-082, BR-M08-121, BR-M08-201) |
| `POST /transactions/cancellations` | CMD-03 huỷ; M08-F04-CANCEL | Tối đa 200 mã giao dịch cùng bill, lý do, cặp (mã, `hasRealCash`) cho gốc tiền mặt của ca đã chốt | `ERR-STATE`, `ERR-DAY`, `ERR-DUP`, `ERR-BUSY`, `ERR-INPUT` | TX-07: `TimeSystem` chia sẻ, `Reservation`, `Shift` chia sẻ, giao dịch gốc độc quyền theo `Id` tăng dần, `Product` | GATE-07 `Operation` huỷ; một giao dịch vướng thì từ chối cả lệnh (BR-M08-059 đến BR-M08-066, BR-M08-193) |
| `POST /transactions/{transactionId}/replacements` | M08-F04-REPLACE, TX-21 | Giá trị mới của dịch vụ, số lượng, giá, chiết khấu, bill đích, lý do | `ERR-STATE`, `ERR-DAY`, `ERR-DUP`, `ERR-BUSY` | TX-21: đúng thứ tự `TimeSystem`, `Reservation`, `Shift`, giao dịch cũ, `Product` | Huỷ cũ rồi ghi mới trong một giao dịch cơ sở dữ liệu; EV-06 rồi EV-05; hành động nhạy cảm, mã `default: deny` (BR-M08-147, BR-M08-154) |
| `POST /transactions/page-moves` và `POST /transactions/folio-moves` | CMD-03; M08-F05-MOVE_PAGE, M08-F05-MOVE_FOLIO | Mã giao dịch (kèm dòng điều chỉnh đi cùng, tối đa 200), trang hoặc Folio đích, ghi chú | "Trang đích không hợp lệ", "Folio đích không hợp lệ", `ERR-STATE`, `ERR-DAY` | TX-07 | Kiểm tổng `Balance` đơn không đổi và dấu bill sau chuyển trong cùng giao dịch (BR-M08-070, BR-M08-197, BR-M08-198) |
| `GET /reservations/{reservationId}/folios/{folioKey}/statement` | M08-F07-VIEW, M08-F07-PRINT | `page` hoặc `all` | - | Không | Phiếu không phải hoá đơn, không in số giấy tờ (BR-M08-088, BR-M08-091). In bằng hộp thoại in của trình duyệt (BR-M08-092) |
| `GET /reservations/{reservationId}/adjustment-context` | M08-F08-VIEW | - | Chặn khi đơn không thoả BR-M08-093 | Không | Giao dịch hiệu lực theo Folio và trang, bảng bill |
| `POST /reservations/{reservationId}/post-checkout-adjustments` | CMD-02 `Adjustment`; M08-F08-ADJUST | Danh sách dòng: điều chỉnh có gốc, dòng bổ sung, dòng đảo dấu thanh toán, dòng cân; lý do; tối đa CF-10 dòng | `ERR-LIMIT`, `ERR-STATE`, `ERR-DAY`, `ERR-DUP`, `ERR-BUSY`; "Số dư của bill sau điều chỉnh khác 0, không ghi" | TX-05 một lần nhiều dòng; giao dịch gốc độc quyền theo `Id` tăng dần | Mọi dòng vào sổ quỹ chung; mỗi bill bị chạm về 0 (BR-M08-094 đến BR-M08-099, BR-M08-220) |
| `GET /reservations/{reservationId}/checkout-conditions` | M08-F09-VIEW | Phòng-đơn | - | Không | Xem trước cùng kiểm với GATE-03, chỉ đọc (BR-M08-108) |
| `GET /folio-settings` và `PUT /folio-settings` | M08-F10-VIEW, M08-F10-EDIT | `maxPage`, `maxQuantity`, `allowManualHourPrice`, `expectedUpdatedDate`, `requestId` | `ERR-STATE`; "không giảm được MaxPage" khi còn giao dịch hiệu lực ở trang lớn hơn (BR-M08-110) | Không lấy `TimeSystem` | Đổi chỉ áp cho thao tác mới (BR-M08-110) |
| `GET /partner-receivables` và `GET /partner-receivables/{partnerId}` | M08-F11-VIEW, VW-20 | `asOfDate`, tìm đối tác, trang | - | Không | Công nợ còn lại, dư chưa phân bổ, bốn thẻ tuổi nợ (BR-M08-129, BR-M08-130) |
| `POST /partner-receipts` | CMD-06; M08-F11-ADD_RECEIPT | `partnerId`, `serviceId`, `amount`, `paymentRef`, danh sách phân bổ tối đa 200 dòng, `note` | `ERR-STATE` ("Số tiền vượt công nợ còn lại [X]"), `ERR-DAY`, `ERR-DUP`, `ERR-BUSY`, `ERR-INPUT` | TX-19: `TimeSystem` chia sẻ, `Partner` độc quyền, giao dịch Receivable độc quyền theo `Id` tăng dần | Không gắn đơn, không gắn ca; chặn dịch vụ tiền mặt (BR-M08-131, BR-M08-133, BR-M08-204) |
| `POST /partner-receipts/{receiptId}/reversals` | M08-F11-REVERSE | Lý do bắt buộc | `ERR-STATE` khi phiếu đã bị đảo hoặc là phiếu đảo | TX-19 | Hành động nhạy cảm (BR-M08-134) |
| Trong tiến trình: `ILedgerPoster.PostAsync` | CMD-02 do MOD-06 và MOD-13 gọi | Phí huỷ `CANCEL_FEE` (MOD-06, XF-11), nhập tay tiền giờ `ROOM_HOUR` (MOD-06, XF-10 bước 3), đền bù từ khiếu nại (MOD-13, XF-16 bước 2) | Như CMD-02 | TX-05, commit riêng | Máy chủ kiểm nguồn gọi (BR-M08-196, BR-M08-207); phí huỷ commit riêng trước khi MOD-06 đổi trạng thái (TX-06) |

## 4. Khung nhìn đọc công bố và tiêu thụ (VW), sự kiện phát và nhận (EV), cổng đăng ký (GATE), kiểm Đóng ngày (NA)

### 4.1 Khung nhìn MOD-08 công bố

| Khung nhìn | Nội dung và tham số chính | Người đọc | Nguồn mã |
|---|---|---|---|
| VW-05 Sổ giao dịch | Dạng danh sách; dạng đếm và tổng theo `ShiftId` (hai tổng tách dấu, chiều tuỳ chọn `ServiceId`, `DateSystem`, `Nature`, `PaymentKind`, `IsCash`, `HasRealCash`); dạng tổng theo đơn, phòng-đơn, ngày dịch vụ cho khoảng tối đa 366 ngày; `ReadMark`; lọc `BindingCode` | MOD-09, MOD-10, MOD-12, MOD-13, MOD-15 | BR-M08-172, BR-M08-180 đến BR-M08-187, BR-M08-205, BR-M08-206, BR-M08-210 |
| VW-06 Số dư và tiền phòng | `Balance` theo Folio, bill, đơn (có tham số `AsOfDate` chỉ cho `Balance`); đã ghi đủ tiền phòng theo phòng phát sinh; trạng thái đóng sổ Folio; giờ ra đã dùng `ChargedToTime`; `RoomHourTotal`; tổng Receivable có dấu; `EverHadReceivable`; cờ `AllowManualHourPrice` | MOD-06, MOD-15 | BR-M08-101, BR-M08-102 |
| VW-20 Thu công nợ đối tác | Phiếu thu, phân bổ, công nợ còn lại, dư chưa phân bổ, bốn thẻ tuổi nợ, phần còn nợ từng Receivable; `AsOfDate`; lọc khoảng `DateSystem` | MOD-15 | BR-M08-129, BR-M08-130, BR-M08-135 |
| VW-22 Bill của đơn | Mỗi dòng một bill, số dư, `HasDeposit`, nhóm cột thông tin khách (chỉ MOD-09); lọc `BalanceSign`, tối đa 100 mã đơn | MOD-06, MOD-09, MOD-13, MOD-15 | BR-M08-126; DC-16 |

### 4.2 Khung nhìn MOD-08 tiêu thụ

| Khung nhìn | Dùng để | Chủ | Nguồn mã |
|---|---|---|---|
| VW-01 | `ExpectedDate` và `DateSystem` lúc commit, dải cảnh báo ngày trễ từ hai ngày | MOD-11 | BR-M08-007, BR-M08-223 |
| VW-03, VW-04 | Trạng thái, `RentalType`, ngày giờ nhận trả, giờ thực, giờ chuẩn, giá từng đêm, `AutoMoveToMain`, đối tác | MOD-06 | BR-M08-040, BR-M08-076 |
| VW-07 | Dịch vụ, mã gán, `RequirePaymentRef`, CF-10, CF-11, CF-12, CF-29, CF-31, kho `KHO_CHINH` | MOD-02 | BR-M08-014, BR-M08-144, BR-M08-225 |
| VW-08 | Giá giờ, phụ phí đến sớm và về muộn, `PriceBasis`, `Notice`, mã `THIEU_GIA` và `THIEU_MOC_GIO` | MOD-04 | BR-M08-077, BR-M08-139 |
| VW-09 | `IsDefault` của đối tác, truy vấn kèm `HotelId` | MOD-03 | BR-M08-053; INV-37 |
| VW-11, VW-12 | Không đọc trực tiếp; kiểm ca và hoá đơn đi qua cổng do MOD-10 và MOD-09 đăng ký | - | OQ-M08-007 đã đóng |

### 4.3 Sự kiện

| Sự kiện | Chiều | Payload chính | Nguồn mã |
|---|---|---|---|
| EV-05 Giao dịch được ghi | Phát, đồng bộ cho MOD-12 trong TX-05 | Mã giao dịch, dòng chi tiết (sản phẩm, số lượng có dấu, `WarehouseId`), dịch vụ, tổng tiền, ngày hệ thống, `ReferentId`, `ReferentType`; không phát cho giao dịch đảo dấu của huỷ; giao dịch mới của Huỷ và ghi lại mang `ReferentType` Replace | BR-M08-019, BR-M08-099 |
| EV-06 Giao dịch được huỷ | Phát, đồng bộ cho MOD-12 | Mã giao dịch gốc, mã giao dịch đảo dấu, dòng đối trừ kèm mã dòng gốc và `WarehouseId` của dòng gốc | BR-M08-062 |
| EV-07 Giao dịch được chuyển | Phát, không đồng bộ, chưa có bên nhận | Mã giao dịch, Folio và trang cũ và mới; mỗi giao dịch một sự kiện | BR-M08-074; EP-04 |
| EV-26 Lô thao tác kết thúc | Phát, không đồng bộ, MOD-14 nhận | Loại thao tác, trạng thái Hoàn tất, Hoàn tất có lỗi hoặc Dừng do `ERR-DAY`, không mang mã đơn khi lô ở phạm vi khách sạn | BR-M08-122, BR-M08-214 |
| EV-18 và các EV khác | MOD-08 không nhận sự kiện nào | - | `06_tich-hop.md` |

### 4.4 Cổng GATE

| Cổng | Vai trò MOD-08 | Kiểm của MOD-08 | Nguồn mã |
|---|---|---|---|
| GATE-09 Ghi giao dịch tiền | Chủ cổng | Phòng phát sinh và Folio chịu ghi theo nhóm trạng thái, Folio chưa đóng sổ, trần hoàn tiền, trần đền bù, trần công nợ, `PaymentRef` theo cờ, hiệu lực mã giảm giá, mỗi bill bị chạm về 0 ở `Adjustment`, giới hạn số lượng và đơn giá; nhận kiểm ca của MOD-10 và kiểm hoá đơn của MOD-09 | BR-M08-017, BR-M08-195, BR-M08-224 |
| GATE-07 Huỷ hoặc chuyển giao dịch | Chủ cổng | Folio chưa đóng sổ, điều kiện huỷ 1 đến 8, ngày bằng ngày hệ thống (chỉ khi huỷ); nhận kiểm của MOD-09 và MOD-10 (`SourceShiftClosed` theo từng mã gốc) | BR-M08-060, BR-M08-193 |
| GATE-02 Check-in | Đăng ký kiểm | Chặn thiếu gán `ROOM_DAY` hoặc `ROOM_HOUR` (mã `THIEU_GAN_TIEN_PHONG`); cảnh báo mềm đến sớm chưa có `EAL_IN` | BR-M08-123, BR-M08-222 |
| GATE-03 Check-out | Đăng ký kiểm | Đủ tiền phòng theo `CheckoutDate` và `SameDayCheckout`; mọi bill của Folio phòng bằng 0; phòng cuối thì đơn thoả DC-16; cảnh báo mềm về muộn chưa có `EAL_OUT` | BR-M08-102, BR-M08-103 |
| GATE-04 Huỷ hoặc NoShow | Đăng ký kiểm | Mọi bill của Folio phòng-đơn được chọn bằng 0; sau thao tác đơn không còn Booked hoặc Checkin thì thoả DC-16 | BR-M08-104 |
| GATE-05 Đóng ngày và Rà soát | Đăng ký kiểm | NA-06, NA-07, NA-15 đến NA-24, NA-34 (xem 4.5) | BR-M08-105, BR-M08-157 đến BR-M08-169 |
| GATE-06 Mở lại ngày, Sửa ngày | Đăng ký kiểm | Chưa có giao dịch hiệu lực hoặc phiếu thu gốc chưa bị đảo mang `DateSystem` từ `FromDate` | BR-M08-106 |
| GATE-10 Lập hoá đơn | Đăng ký kiểm | Tổng đơn và mọi bill bằng 0, mã vướng `SO_DU_BILL` | BR-M08-125 |
| GATE-12 Hoàn tác Huỷ hoặc NoShow | Đăng ký kiểm | Chặn khi phòng-đơn còn `CANCEL_FEE` hiệu lực, mã `CON_PHI_HUY` | BR-M08-124 |

### 4.5 Kiểm Đóng ngày NA do MOD-08 trả

| Kiểm | Mã vướng và mức | Rà soát | Nguồn mã |
|---|---|---|---|
| NA-06 | `THIEU_TIEN_PHONG`, Chặn | Theo ngày | BR-M08-105, BR-M08-158 |
| NA-07 | `SO_DU_DON_KHAC_0`, Chặn | Theo ngày | BR-M08-105, BR-M08-158 |
| NA-15 | `TIEN_PHONG_TRUNG`, Chặn | Theo ngày | BR-M08-159, BR-M08-215 |
| NA-16 | `GIAO_DICH_SAI_SO`, Chặn | Theo ngày | BR-M08-160 |
| NA-17 | `TRANG_100_KHONG_CAN`, Chặn | Theo ngày | BR-M08-161 |
| NA-18 | `THAM_CHIEU_CHEO`, Chặn | Theo ngày | BR-M08-162 |
| NA-19 | `SO_DU_FOLIO_PHONG_CUOI` và `THIEU_TIEN_PHONG_PHONG_CUOI`, Chặn | Theo ngày | BR-M08-163 |
| NA-20 | `SO_DU_DON_KHAC_0`, Cảnh báo cần lý do | Theo ngày | BR-M08-164 |
| NA-21 (sổ cái và phiếu thu) | `GHI_SAI_NGAY`, Cảnh báo cần lý do | Theo ngày | BR-M08-165 |
| NA-22 | `TIEN_PHONG_LECH_GIA_CHOT`, Cảnh báo | Theo ngày | BR-M08-166 |
| NA-23 | `CONG_NO_DOI_TAC_LECH`, Cảnh báo | Theo ngày | BR-M08-167 |
| NA-24 | `THIEU_GAN_ROOM_DAY`, Cảnh báo cần lý do | Không | BR-M08-168 |
| NA-34 | `NIEM_PHONG_LECH`, Cảnh báo cao; trả bốn giá trị niêm phong của ngày vừa đóng | Theo ngày | BR-M08-169; INV-29 |

Mỗi kiểm luôn trả đúng một dòng kết quả kể cả khi đạt, tối đa 200 dòng vướng chi tiết kèm bảng đếm theo người, viết dạng tập (một truy vấn theo khách sạn), trả lời trong CF-12 giây; vướng mang `ActorUser`, `ActedAt`, `FixLink` (BR-M08-157, BR-M08-171).

## 5. Màn hình và thành phần giao diện

| Chức năng | Màn hoặc hộp thoại | Thành phần chính | Điều kiện hiện và khoá nút | Ghi chú |
|---|---|---|---|---|
| M08-F01 | Màn Folio của đơn (màn trung tâm) | Tiêu đề, ba công tắc dấu dư nợ, ô tìm, thẻ Folio (mã, phòng, trạng thái, dư nợ xanh hoặc đỏ), thẻ Trang, bảng giao dịch theo nhóm loại dịch vụ, ô tổng hợp, menu Hành động, dải ngày hệ thống trễ | Khoá nút theo trạng thái Folio và đơn (BR-M08-035); máy chủ vẫn kiểm lại; tự làm mới danh sách Folio mỗi 20 giây và ô tổng mỗi 5 giây, đơn từ 20 phòng-đơn thì chậm hơn (BR-M08-033) | Nên làm bằng một component cha và các hộp thoại con; trạng thái chọn Folio và trang giữ qua lần làm mới |
| M08-F01 | Hộp thoại Xem chi tiết giao dịch | Mọi cột công bố, dòng sản phẩm, `ShiftId`, người tạo, giao dịch đối ứng | Luôn hiện, không có nút Lưu (BR-M08-037) | - |
| M08-F01 | Hộp thoại Thông tin khách của bill; mục Xoá thông tin khách của đơn | Sáu ô, nút Lưu; ô Lý do và nút Xác nhận thực hiện | Nút Lưu khoá khi email hoặc điện thoại sai định dạng hoặc vượt độ dài; mã số thuế sai chỉ cảnh báo; Xoá khoá khi chưa có lý do hoặc đơn không có thông tin khách (BR-M08-112, BR-M08-113) | Mở được cả khi bill chưa có giao dịch (thẻ CHƯA TẠO) |
| M08-F02 | Hộp thoại Thêm giao dịch dịch vụ | Chọn dịch vụ theo nhóm, ô Phòng-đơn phát sinh, Folio và trang điền sẵn theo DC-17, số lượng, giá, chiết khấu, bảng sản phẩm, ghi chú; nút Lưu và đóng, Lưu và thêm mới | Khoá khi form chưa hợp lệ; hỏi "Bạn có muốn tạo không?" (BR-M08-025); ô Giá khoá khi `IsAllowEditPrice` false; ô Lý do sửa giá chỉ hiện khi giá khác niêm yết | Giữ `requestId` khi bấm lại; sinh mới sau lần ghi thành công hoặc `ERR-STATE` (BR-M08-013) |
| M08-F02 | Hộp thoại Điều chỉnh một phần (ĐÃ BỎ 2026-12-23, Folio #55 / #68) | Kiểu Số lượng, Phần trăm, Số tiền; nhiều dòng cùng bill; lý do | Kiểu Số lượng chỉ khi chọn đúng một dòng; khoá khi Folio đóng sổ | Hiện số lượng còn lại |
| M08-F02 | Hộp thoại Ghi đền bù; hộp thoại Giảm giá toàn đơn | Phòng liên quan, bill chịu ghi, số dư hiện tại và sau khi ghi, số tiền hoặc kiểu giảm, lý do | Nút GHI ĐỀN BÙ ẩn khi CF-29 Bật; giảm giá phần trăm khoá khi dịch vụ `IsNET` false (BR-M08-144, BR-M08-177) | Vượt số khách còn nợ: đền bù chặn, giảm giá chỉ cảnh báo |
| M08-F02 | Hộp thoại Ghi dịch vụ theo số phòng | Bảng nhiều dòng (số phòng, dịch vụ hoặc sản phẩm, số lượng), Xem trước, Xác nhận và ghi, bảng kết quả, Thử lại dòng lỗi | Xác nhận khoá khi còn dòng Chặn chưa sửa | Mở được ở phạm vi khách sạn từ menu POS (BR-M08-115) |
| M08-F03 | Hộp thoại Thanh toán, Đặt cọc, Hoàn tiền, Công nợ | Phương thức, Folio và trang, số tiền, nút Tính số dư về 0, mã tham chiếu, ghi chú | Công nợ khoá khi đơn chỉ có đối tác mặc định; dấu sao `PaymentRef` theo cờ dịch vụ (BR-M08-190) | Liên kết sang thanh toán chung các bill khi từ hai bill còn số dư (BR-M08-227) |
| M08-F03 | Hộp thoại Thanh toán các bill còn số dư; mục Thanh toán thay khách bỏ đi | Bảng bill (trang, Folio, số dư), dịch vụ Payment và Refund, lý do | Khoá khi đơn không còn bill khác 0 hoặc chưa chọn dịch vụ cho loại bill có mặt | Gửi kèm `expectedBillBalances` (BR-M08-120) |
| M08-F04 | Hộp thoại Huỷ giao dịch | Danh sách giao dịch chọn, lý do, ô "Có trả hoặc nhận tiền mặt thật" cho gốc tiền mặt của ca đã chốt | Khoá khi quá 200 dòng hoặc chưa có lý do; dòng trang 100 không chọn được | Ô mặc định đã tích (BR-M08-193) |
| M08-F04 | Hộp thoại Huỷ và ghi lại | Mọi ô là giá trị cũ, nút Khôi phục cạnh ô đã đổi, khung Thay đổi, hộp xác nhận | Nút Lưu khoá khi chưa có thay đổi hoặc chưa có lý do; giao dịch không đủ điều kiện thì không mở hộp thoại và nêu lý do (BR-M08-148 đến BR-M08-153) | Một màu nhấn thống nhất cho ô đã đổi |
| M08-F05 | Hộp thoại Chuyển trang, Chuyển FOLIO | Số giao dịch chọn (kèm dòng điều chỉnh đi cùng), Folio đích, trang đích, ghi chú | Trang và Folio trùng nguồn, Folio đóng sổ bị khoá trong danh sách chọn | Chọn gốc tự chọn kèm dòng điều chỉnh (BR-M08-198) |
| M08-F06 | Màn xem trước tiền phòng bốn biến thể | Công tắc phạm vi, lọc tầng, đơn, loại thuê, bảng phân trang 50 dòng, Chọn tất cả theo bộ lọc, trang và ghi chú chung, nút Commit | Commit khoá khi không có dòng hợp lệ; giờ ra chỉ đọc khi còn `ROOM_HOUR` hoặc `EAL_OUT` hiệu lực | Mở được từ hộp thoại Check-out của MOD-06 và từ dòng vướng `THIEU_TIEN_PHONG` của Đóng ngày |
| M08-F07 | Hộp thoại Phiếu thanh toán Folio | Ô Folio, ô Trang (Tất cả trang), khung xem trước, nút In phiếu, nút Thông tin khách | In khoá khi chưa chọn Folio; hiện được ở mọi trạng thái Folio | In bằng hộp thoại in của trình duyệt |
| M08-F08 | Màn Điều chỉnh sau Check-out | Danh sách giao dịch hiệu lực theo Folio và trang, bảng bill, dòng điều chỉnh, dòng bổ sung, Đảo dấu thanh toán, dòng cân, lý do | Xác nhận khoá khi thiếu lý do hoặc mỗi bill chưa về 0 | Hành động nhạy cảm (BR-M08-097) |
| M08-F09 | Khung Điều kiện trả phòng trên thẻ Folio | Số dư từng bill, `Balance` đơn, trạng thái đủ tiền phòng, danh sách vướng | Chỉ với Folio phòng của phòng-đơn giữ chỗ hoặc đang ở; chỉ đọc | Kết quả tham khảo, kiểm thật chạy lại ở cổng (BR-M08-108) |
| M08-F10 | Mục Số trang Folio tối đa trong cấu hình khách sạn | Ô số trang, ô số lượng tối đa, công tắc nhập tay tiền giờ | Lưu khoá khi giá trị sai | Cảnh báo khi giảm dưới trang đang có giao dịch (BR-M08-110) |
| M08-F11 | Màn Công nợ đối tác; hộp thoại Phiếu thu công nợ; hộp thoại Đảo phiếu | Danh sách đối tác, bốn thẻ tuổi nợ, bảng Receivable còn nợ, phiếu thu và phân bổ, nút Tự phân bổ, ô lý do | THU CÔNG NỢ khoá khi đối tác mặc định hoặc công nợ bằng 0 | Chỉ dịch vụ không tiền mặt |

## 6. Danh sách story

| Mã story | Tiêu đề | Loại | Phụ thuộc | Kích cỡ | Quy tắc và AC liên quan | Ghi chú rủi ro |
|---|---|---|---|---|---|---|
| ST-M08-F00-01 | Lược đồ `Transaction` và `TransactionItem`, chỉ ghi thêm, chỉ mục INV-25 và INV-28 | dữ liệu | Nền tảng migration | L | BR-M08-001 đến 011, 137, 193 đến 195, 215; AC-M08-001 đến 016, 218 | Chỉ mục duy nhất có điều kiện sai làm ERR-DUP oan hoặc để trùng lọt; chặn UPDATE ngoài bốn cột |
| ST-M08-F00-02 | Lược đồ `FolioSetting`, `FolioPageInfo`, `PartnerReceipt`, `PartnerReceiptAllocation` | dữ liệu | F00-01 | M | BR-M08-109 đến 114, 127 đến 134, 203; AC-M08-118 đến 120, 167 đến 172 | Duy nhất trên khoá có thể null của `FolioPageInfo` |
| ST-M08-F00-03 | Hàm tính thuế phí DC-04, bảng dấu DC-09 và snapshot DC-05 | lệnh | Không | M | BR-M08-009 đến 012; AC-M08-009 đến 017, 232, 233, 239 | Làm tròn nửa lên theo độ lớn về đồng, tách ngược `IsNET`; một hàm duy nhất cho mọi đường ghi |
| ST-M08-F00-04 | Khung lệnh ghi: `RequestId`, `ExpectedDate`, `ERR-INPUT`, `ERR-DAY`, `ERR-DUP`, `ERR-BUSY`, đọc CF-31 | lệnh | Nền tảng `CommandRequest`; F00-07 | L | BR-M08-007, 013, 014, 015; AC-M08-018 đến 021, 305, 335 | Thứ tự tra `RequestId` trước so ngày và trước khi lấy khoá; chỉ lưu kết quả Thành công và `ERR-STATE` |
| ST-M08-F00-05 | Bộ trợ giúp khoá theo thứ tự mục 7 hợp đồng và thời hạn chờ khoá | lệnh | F00-04 | M | BR-M08-014, 015; AC-M08-020, 021, 126, 305 | Lấy sai thứ tự gây khoá chéo; khoá chia sẻ phải giữ tới hết giao dịch, cần thử trên đúng CSDL |
| ST-M08-F00-06 | Đường ghi chung CMD-02 chế độ `Normal` (TX-05): gán `ShiftId`, ghi, EV-05 đồng bộ | lệnh | F00-01, 03, 04, 05, 07, 08 | L | BR-M08-016, 018 đến 020, 022 đến 024, 196; AC-M08-022 đến 028, 355, 356 | Một đường duy nhất tạo `Transaction`; sai nguồn gọi cho dịch vụ gán mã đặc biệt phải bị chặn |
| ST-M08-F00-07 | Lớp đọc VW-01, VW-03, VW-04, VW-07, VW-08, VW-09 và bản giả cho kiểm thử | khung nhìn | Hợp đồng các VW của MOD-02, 03, 04, 06, 11 | M | BR-M08-005, 006, 184; AC-M08-004, 005, 176, 177 | Đọc thẳng bảng module khác là vi phạm ranh giới; mọi truy vấn kèm `HotelId` |
| ST-M08-F00-08 | Phát sự kiện EV-05, EV-06, EV-07, EV-26 | sự kiện | F00-06; nền tảng `EventOutbox` | M | BR-M08-019, 074, 099, 122; AC-M08-026, 027, 083, 108 | EV-05 và EV-06 đồng bộ: MOD-12 lỗi thì giao dịch ghi hỏng |
| ST-M08-F00-09 | Đăng ký 35 mã hành động và adapter core: người dùng, AuditLog | lệnh | Adapter core | S | BR-M08-021, 194; INV-14, INV-21; AC-M08-029, 073 | Ba mã `default: deny`; lý do bắt buộc ở các hành động nhạy cảm |
| ST-M08-F00-10 | Bộ kiểm thử đồng thời chung: dựng hai phiên có rào chắn, giữ khoá giả lập, kiểm bất biến sau mỗi kịch bản | kiểm thử | F00-05, F00-06 | L | AC-M08-020, 021, 126, 305; INV-02, INV-04, INV-17, INV-25 | Phải xong trước các story kiểm thử của F02 đến F11; chạy trên đúng loại CSDL sản xuất |
| ST-M08-F01-01 | Khung nhìn `Balance` theo Folio, bill, đơn, danh sách Folio, thẻ trang | khung nhìn | F00-01 | M | BR-M08-004, 028 đến 031, 034, 179; AC-M08-003, 036 đến 039 | `Balance` luôn tính ra, không lưu; trang 100 cộng vào Folio nhưng cặp huỷ tự bằng 0 |
| ST-M08-F01-02 | VW-05 dạng danh sách và bộ lọc mở rộng | khung nhìn | F00-01 | L | BR-M08-032, 172, 184 đến 187; AC-M08-040, 130, 231, 259 đến 262, 309, 385 | Phân trang và đếm ở máy chủ; luôn kèm `HotelId` |
| ST-M08-F01-03 | VW-05 dạng tổng gom theo đơn và phòng-đơn | khung nhìn | F01-02 | L | BR-M08-180 đến 184; AC-M08-251 đến 259, 263, 264, 298, 321 đến 323 | Khoảng tối đa 366 ngày phải chạy bằng quét chỉ mục; thứ tự phân trang đầy đủ; tổng gom khớp `Balance` đơn (INV-02) |
| ST-M08-F01-04 | VW-05 dạng gom theo `ShiftId`, ngày dịch vụ và mốc đọc `ReadMark` | khung nhìn | F01-02 | L | BR-M08-172, 205, 206, 210; AC-M08-298, 299, 309, 310, 322, 323, 375, 381, 385 | MOD-10 tính tiền mặt kỳ vọng từ đây; `ReadMark` có giới hạn đã biết (BR-M08-210) |
| ST-M08-F01-05 | Lệnh lưu thông tin khách của bill (TX-26) | lệnh | F00-02, 04 | M | BR-M08-112, 209; AC-M08-127, 302, 314, 317 đến 320 | So-rồi-ghi theo `ExpectedUpdatedDate`; không lấy `TimeSystem` |
| ST-M08-F01-06 | Lệnh xoá thông tin khách của bill theo đơn (TX-27) | lệnh | F01-05 | S | BR-M08-113, 114; AC-M08-128, 129, 315, 320 | AuditLog đếm số bill, không ghi giá trị cũ (D32) |
| ST-M08-F01-07 | Giao diện khung màn Folio: danh sách Folio, lọc, thẻ trang, tự làm mới, dải ngày trễ | giao diện | F01-01 | L | BR-M08-028 đến 033, 223; AC-M08-036 đến 041, 130 đến 132, 388 | Nạp lại không làm mất Folio và trang đang chọn |
| ST-M08-F01-08 | Giao diện bảng giao dịch theo nhóm, hộp thoại chi tiết, các ô tổng hợp | giao diện | F01-02, F01-07 | M | BR-M08-032, 034, 037, 179; AC-M08-040, 042, 045, 243 | Nhãn đầy đủ của ô Tổng thanh toán và phạm vi "(bill đang chọn)" của ô giảm giá |
| ST-M08-F01-09 | Giao diện menu Hành động và quy tắc khoá nút | giao diện | F01-07 | M | BR-M08-035, 036; AC-M08-043, 044, 128, 315 | Khoá nút chỉ là gợi ý, máy chủ kiểm lại |
| ST-M08-F01-10 | Giao diện hộp thoại Thông tin khách của bill và Xoá thông tin khách | giao diện | F01-05, F01-06 | M | BR-M08-112, 113; AC-M08-127, 128, 302, 314, 315 | Mã số thuế chỉ cảnh báo mềm |
| ST-M08-F01-11 | Kiểm thử chức năng F01 và nhóm đồng thời lưu và xoá thông tin khách | kiểm thử | F01-01 đến 10 | M | AC-M08-036 đến 045, 127 đến 132, 251 đến 264, 298 đến 323 | Nhóm T-13 mục 7 |
| ST-M08-F02-01 | Lệnh ghi dịch vụ thường `BillType` 0 (CMD-02 `Normal`) | lệnh | F00-06 | L | BR-M08-038 đến 043, 045 đến 047, 195, 211; AC-M08-012, 046 đến 051, 053 đến 055, 138, 139 | Kiểm phòng phát sinh, trạng thái, giá được sửa, chiết khấu, số lượng tối đa |
| ST-M08-F02-02 | Lệnh bán theo sản phẩm `BillType` 1: dòng `TransactionItem`, kho, EV-05 | lệnh | F02-01 | L | BR-M08-044, 225; AC-M08-052, 390, 391 | Bán dưới kho không chặn (GAP-09); `WarehouseId` chép đúng kho |
| ST-M08-F02-03 | Lệnh điều chỉnh một phần, nhiều giao dịch, phần dư dòng cuối (ĐÃ BỎ 2026-12-23, Folio #55 / #68) | lệnh | F02-01 | L | BR-M08-048, 049, 116, 199; AC-M08-056 đến 058, 124, 135, 137, 238, 279, 280, 324 đến 326 | Khoá giao dịch gốc độc quyền; không tính lại thuế mà lấy phần còn lại |
| ST-M08-F02-04 | Lệnh ghi đền bù thẳng ở Folio (CF-29) | lệnh | F02-01 | M | BR-M08-140 đến 146, 218; AC-M08-188 đến 197, 278 | Khoá `Reservation` độc quyền; kiểm lại CF-29 trong giao dịch |
| ST-M08-F02-05 | Lệnh giảm giá toàn đơn theo số tiền và phần trăm | lệnh | F02-01 | L | BR-M08-173 đến 178, 224; AC-M08-232 đến 245, 333, 335, 389 | Phần trăm tính trên bill chịu ghi dưới khoá độc quyền; thuế phí tách ngược theo `IsNET` |
| ST-M08-F02-06 | Lệnh lô ghi dịch vụ theo số phòng (khung lô, EP-16) | lệnh | F00-06; nền tảng lô | L | BR-M08-115, 214; AC-M08-133, 134, 181, 185, 331, 332 | Một dòng lỗi không hoàn lại dòng khác; `ERR-DAY` dừng lô, `ERR-BUSY` không dừng |
| ST-M08-F02-07 | Giao diện hộp thoại Thêm giao dịch dịch vụ | giao diện | F02-01 | M | BR-M08-038, 039, 041, 042, 045 đến 047; AC-M08-046 đến 051, 053 | Điền sẵn Folio và trang theo DC-17 |
| ST-M08-F02-08 | Giao diện hộp thoại Điều chỉnh một phần (ĐÃ BỎ 2026-12-23, Folio #55 / #68) | giao diện | F02-03 | M | BR-M08-048, 049, 116; AC-M08-056 đến 058 | Số lượng còn lại hiện cho từng sản phẩm |
| ST-M08-F02-09 | Giao diện hộp thoại Ghi đền bù | giao diện | F02-04 | S | BR-M08-140 đến 143; AC-M08-188 đến 191 | Ẩn nút khi CF-29 Bật |
| ST-M08-F02-10 | Giao diện hộp thoại Giảm giá toàn đơn | giao diện | F02-05 | M | BR-M08-173 đến 177; AC-M08-232 đến 242 | Số giảm ước tính tính ở máy chủ, giao diện chỉ hiện |
| ST-M08-F02-11 | Giao diện hộp thoại Ghi dịch vụ theo số phòng | giao diện | F02-06 | L | BR-M08-115, 214; AC-M08-331 đến 335 | Xem trước từng dòng; bảng kết quả theo trạng thái dòng |
| ST-M08-F02-12 | Kiểm thử F02 và nhóm tiền, đồng thời | kiểm thử | F02-01 đến 11 | M | AC-M08-012 đến 058, 124, 133 đến 139, 181 đến 197, 232 đến 248, 278 đến 280, 331 đến 335 | Nhóm T-1, T-3, T-4, T-5, T-7 mục 7 |
| ST-M08-F03-01 | Lệnh thanh toán, đặt cọc, hoàn tiền, ghi công nợ đối tác | lệnh | F00-06 | L | BR-M08-050 đến 058, 118, 188, 190, 208; AC-M08-014, 059 đến 067, 265 đến 271 | Dấu theo `PaymentKind`; `PaymentRef` theo cờ dịch vụ; tiền mặt cần ca mở |
| ST-M08-F03-02 | Trần hoàn tiền, đền bù, công nợ: khoá `Reservation` độc quyền, đọc lại số dư dưới khoá | lệnh | F03-01 | M | BR-M08-015, 117; AC-M08-140, 234, 277, 341 | Hai phiên cùng bill chạy tuần tự, lệnh sau bị chặn bởi chính kiểm trần |
| ST-M08-F03-03 | Lệnh thanh toán thay khách bỏ đi và ghi công nợ cá nhân | lệnh | F03-01 | M | BR-M08-119, 226; AC-M08-142, 339, 378, 386, 392 | Cờ `PayOnBehalf` do máy chủ đặt |
| ST-M08-F03-04 | Lệnh thanh toán các bill còn số dư với `ExpectedBillBalances` | lệnh | F03-01 | L | BR-M08-120, 227; AC-M08-143, 267, 336, 337, 377, 395 | Bill lệch số dư thì `ERR-STATE`, mã khi thiếu tham số chưa chốt (OQ-M08-075) |
| ST-M08-F03-05 | Giao diện hộp thoại thanh toán, nút Tính số dư về 0, mã tham chiếu | giao diện | F03-01 | M | BR-M08-051, 054, 058, 118, 190; AC-M08-060, 063, 067, 265 đến 267 | `RequestId` sinh lại sau lần ghi thành công |
| ST-M08-F03-06 | Giao diện thanh toán các bill còn số dư và thanh toán thay khách bỏ đi | giao diện | F03-03, F03-04 | M | BR-M08-119, 120, 227; AC-M08-336, 337, 395 | Bảng bill đọc từ VW-22 |
| ST-M08-F03-07 | Kiểm thử F03 và nhóm hoàn tiền đồng thời | kiểm thử | F03-01 đến 06 | M | AC-M08-059 đến 067, 140 đến 144, 265 đến 277, 336 đến 345 | Nhóm T-4, T-9 mục 7 |
| ST-M08-F04-01 | Lệnh huỷ giao dịch (CMD-03 huỷ, TX-07, GATE-07) | lệnh | F00-06, F00-08 | L | BR-M08-059 đến 066; AC-M08-068 đến 075, 124, 125, 145 đến 147 | Một giao dịch vướng thì từ chối cả lệnh; một giao dịch gốc chỉ một giao dịch đảo dấu |
| ST-M08-F04-02 | Cờ `HasRealCash` và `SourceShiftClosed` khi huỷ giao dịch tiền mặt của ca đã chốt | lệnh | F04-01; MOD-10 F07 | M | BR-M08-065, 193; AC-M08-074, 275, 276, 304, 342, 346, 376 | Dòng đảo dấu vẫn mang `ShiftId` ca đang mở nhưng không vào tiền kỳ vọng |
| ST-M08-F04-03 | Lệnh Huỷ và ghi lại (TX-21) | lệnh | F04-01, F02-01, F03-01 | L | BR-M08-147, 148, 153 đến 156, 189; AC-M08-202 đến 214, 268, 341, 344, 345 | Gộp khoá TX-07 và TX-05 đúng thứ tự; không giữ khoá giao dịch trước khi xin `TimeSystem` |
| ST-M08-F04-04 | Giao dịch đối trừ dòng chi tiết và EV-06 theo kho | lệnh | F04-01 | M | BR-M08-062, 152; AC-M08-071, 202, 207, 391 | Đảo từng dòng kho vào đúng kho của dòng gốc |
| ST-M08-F04-05 | Giao diện hộp thoại Huỷ giao dịch | giao diện | F04-01, F04-02 | M | BR-M08-059, 064, 065, 193; AC-M08-068 đến 075, 125 | Ô tiền mặt thật chỉ hiện với gốc tiền mặt của ca đã chốt |
| ST-M08-F04-06 | Giao diện hộp thoại Huỷ và ghi lại: khung Thay đổi, Khôi phục, xác nhận | giao diện | F04-03 | L | BR-M08-149 đến 153; AC-M08-202 đến 207 | Khung Thay đổi tính phía giao diện nhưng số kết quả do máy chủ |
| ST-M08-F04-07 | Kiểm thử F04 và nhóm huỷ đồng thời | kiểm thử | F04-01 đến 06 | M | AC-M08-022, 068 đến 075, 145 đến 147, 202 đến 214, 341 đến 346 | Nhóm T-5, T-6 mục 7 |
| ST-M08-F05-01 | Lệnh chuyển trang và chuyển Folio (CMD-03, TX-07), EV-07 | lệnh | F00-06 | L | BR-M08-067 đến 072, 074, 197, 198, 213; AC-M08-076 đến 083, 148, 149, 283, 284, 347 | Tổng `Balance` đơn không đổi; gốc đi cùng dòng điều chỉnh |
| ST-M08-F05-02 | Giao diện hộp thoại Chuyển trang và Chuyển FOLIO | giao diện | F05-01 | M | BR-M08-067 đến 069, 073, 198; AC-M08-076 đến 078, 330 | Chọn gốc tự chọn kèm dòng điều chỉnh |
| ST-M08-F05-03 | Kiểm thử F05, chuỗi chuyển A, B, C về A | kiểm thử | F05-01, F05-02 | S | AC-M08-027, 079, 149, 283, 372 | Nhóm T-13 mục 7 |
| ST-M08-F06-01 | Xem trước tiền phòng theo ngày: ứng viên, chống tính trùng, giá đêm đã chốt | khung nhìn | F00-07 | L | BR-M08-075, 076, 081, 121; AC-M08-084, 085, 090, 150, 152, 353, 368 | Phạm vi toàn khách sạn rất lớn: phân trang và đếm ở máy chủ |
| ST-M08-F06-02 | Xem trước tiền phòng theo giờ và phụ phí đến sớm, về muộn; giờ ra tính tiền | khung nhìn | F06-01; MOD-04 VW-08 | L | BR-M08-077 đến 079, 138, 139, 201; AC-M08-086 đến 088, 093, 152, 182, 184, 187, 382, 383 | Giờ ra chỉ đọc khi còn `ROOM_HOUR` hoặc `EAL_OUT`; dòng chưa có giờ ra chỉ xem |
| ST-M08-F06-03 | Lệnh Commit theo lô, partial-commit, chạy lại cùng `RequestId` | lệnh | F06-01, F06-02, F02-06 | L | BR-M08-084, 085, 122, 219; AC-M08-093, 094, 151, 185, 218, 352, 368 | Bấm hai lần và hai lô chồng nhau; dòng lệch tiền trả lại để xác nhận lại |
| ST-M08-F06-04 | Nhập tay tiền giờ khi thiếu mốc giờ (CF-46) do MOD-06 gọi | lệnh | F00-06; MOD-06 | M | BR-M08-202, 207; AC-M08-029, 291, 292, 307, 356 | `IsNET` true cho tiền giờ nhập tay; mã hành động nằm ở MOD-06 |
| ST-M08-F06-05 | Chặn tiền phòng ghi trùng ba lớp (INV-28) | dữ liệu | F00-01, F06-03 | M | BR-M08-170, 215; AC-M08-135, 218, 353 đến 355, 361 | Cặp huỷ và dòng điều chỉnh không tính vào ô |
| ST-M08-F06-06 | Giao diện màn xem trước tiền phòng bốn biến thể | giao diện | F06-01 đến 03 | L | BR-M08-075, 083, 086, 087, 121, 219; AC-M08-084, 092, 095, 096, 150, 368 | Chọn tất cả theo bộ lọc dùng `RequestId` xác định |
| ST-M08-F06-07 | Kiểm thử F06 và nhóm Commit đồng thời | kiểm thử | F06-01 đến 06 | M | AC-M08-084 đến 096, 150 đến 152, 182 đến 187, 218, 290, 291, 307, 352, 353, 356, 368, 382, 383 | Nhóm T-8 mục 7 |
| ST-M08-F07-01 | Khung nhìn dữ liệu phiếu thanh toán Folio | khung nhìn | F01-01, F01-05 | S | BR-M08-088 đến 091; AC-M08-097 đến 101 | Không in số giấy tờ (OQ-M08-062) |
| ST-M08-F07-02 | Giao diện hộp thoại phiếu, xem trước và in | giao diện | F07-01 | M | BR-M08-089, 090, 092; AC-M08-097 đến 101, 155, 296 | In bằng trình duyệt (OQ-M08-015) |
| ST-M08-F07-03 | Kiểm thử F07 | kiểm thử | F07-01, F07-02 | S | AC-M08-097 đến 101, 155, 296, 314 | - |
| ST-M08-F08-01 | Khung nhìn màn Điều chỉnh sau Check-out | khung nhìn | F01-01 | M | BR-M08-093, 100; AC-M08-102, 109, 158 | Điều kiện mở theo BR-M08-093 |
| ST-M08-F08-02 | Lệnh điều chỉnh có giao dịch gốc và dòng bổ sung (CMD-02 `Adjustment`) | lệnh | F00-06, F02-03 | L | BR-M08-094, 095, 098, 200, 216, 220; AC-M08-103, 104, 107, 122, 153, 156, 288, 289, 365 | Mọi dòng vào sổ quỹ chung; tối đa CF-10 dòng; dòng bổ sung `ROOM_DAY` vẫn tính doanh thu |
| ST-M08-F08-03 | Lệnh đảo dấu thanh toán và cờ `HasRealCash` | lệnh | F08-02 | M | BR-M08-094, 193; AC-M08-144, 273 đến 276, 342, 346 | Gốc chỉ được đảo một lần; khoá giao dịch gốc theo `Id` |
| ST-M08-F08-04 | Dòng cân bill về 0 và kiểm mỗi bill bị chạm trong cùng giao dịch | lệnh | F08-02 | L | BR-M08-095, 096, 098; AC-M08-103 đến 105, 157, 159, 269, 288 | Dòng cân Payment hoặc Receivable hoặc Refund; bill đích phải số dư 0 hoặc chưa có giao dịch |
| ST-M08-F08-05 | Sửa lần Điều chỉnh sau Check-out ghi sai | lệnh | F08-02 | M | BR-M08-217; AC-M08-366 | Hạn chế đã biết ở OQ-M08-070 |
| ST-M08-F08-06 | Giao diện màn Điều chỉnh sau Check-out | giao diện | F08-01 đến 04 | L | BR-M08-097, 100, 191; AC-M08-106, 109, 269 | Mã tham chiếu theo từng dòng cân |
| ST-M08-F08-07 | Kiểm thử F08 | kiểm thử | F08-01 đến 06 | M | AC-M08-102 đến 109, 122, 144, 153 đến 159, 175, 177, 269, 273 đến 276, 288, 289, 364 đến 366, 369 | Nhóm T-11 mục 7 |
| ST-M08-F09-01 | VW-06 số dư và tiền phòng, trạng thái đủ tiền phòng | khung nhìn | F01-01, F00-07 | L | BR-M08-101, 102; AC-M08-110, 111, 123, 152, 153, 179, 182, 183, 282, 359 đến 363 | Đêm tặng bằng điều chỉnh tính là đủ; `CheckoutDate` và `SameDayCheckout` |
| ST-M08-F09-02 | VW-22 bill của đơn và hàm đơn hoàn tất DC-16 | khung nhìn | F01-01 | M | BR-M08-026, 126; AC-M08-020, 034, 164, 166, 186, 300 | Bộ lọc `BalanceSign`, cờ `HasDeposit` |
| ST-M08-F09-03 | Kiểm GATE-03 (Check-out) và GATE-04 (Huỷ hoặc NoShow) | lệnh | F09-01, F09-02 | L | BR-M08-103, 104; AC-M08-034, 112, 113, 161, 166, 183, 359, 360, 392 | MOD-06 đọc lại mọi bill trong cùng giao dịch Check-out (TX-04) |
| ST-M08-F09-04 | Kiểm GATE-02, GATE-06, GATE-10, GATE-12 | lệnh | F09-02 | M | BR-M08-106, 123, 124, 125, 222; AC-M08-115, 160, 162, 163, 165, 198 đến 201, 387 | GATE-06 chỉ tính phiếu thu gốc chưa bị đảo |
| ST-M08-F09-05 | NA-06, NA-07, NA-19, NA-20, NA-24 | lệnh | F09-01, F09-02 | L | BR-M08-105, 158, 163, 164, 168; AC-M08-114, 216, 222, 223, 227, 359, 361, 362, 387 | Viết dạng tập; thuê ngày ra trong ngày nhận không thiếu tiền phòng (D83) |
| ST-M08-F09-06 | NA-15, NA-16, NA-17, NA-18 | lệnh | F00-01 | L | BR-M08-159 đến 162; AC-M08-214, 217, 219 đến 221, 354, 357, 358, 384 | Cặp huỷ trang 100 miễn kiểm dấu; `Total` 0 hợp lệ |
| ST-M08-F09-07 | NA-21, NA-22, NA-23 | lệnh | F00-01, F11-02 | M | BR-M08-165 đến 167; AC-M08-224 đến 226, 282, 393 | Phiếu thu gốc đã đảo miễn |
| ST-M08-F09-08 | NA-34 và bốn giá trị niêm phong | lệnh | F00-01 | M | BR-M08-169; AC-M08-228 đến 230 | Giữ dấu lưu của `Total`; niêm phong là số ròng |
| ST-M08-F09-09 | Lối mở chỗ sửa `FixLink` và khung chung của kiểm NA | lệnh | F09-05 đến 08 | S | BR-M08-157, 171; AC-M08-215, 229, 230, 282, 362 | Chỉ hiển thị đường dẫn |
| ST-M08-F09-10 | Giao diện khung Điều kiện trả phòng trên thẻ Folio | giao diện | F09-03 | S | BR-M08-108; AC-M08-117 | Kết quả tham khảo |
| ST-M08-F09-11 | Kiểm thử F09 và nhóm niêm phong | kiểm thử | F09-01 đến 10 | M | AC-M08-034, 110 đến 117, 123, 153, 160 đến 166, 179, 183, 186, 198 đến 201, 214 đến 230, 272, 281, 282, 300, 348, 354, 357 đến 362, 374, 379, 380, 384, 387, 393 | Nhóm T-12 mục 7 |
| ST-M08-F10-01 | Lệnh lưu `FolioSetting` | lệnh | F00-02 | M | BR-M08-109 đến 111, 203, 212; AC-M08-118 đến 120, 287, 328, 329 | So `ExpectedUpdatedDate`; giảm `MaxPage` bị chặn khi còn giao dịch hiệu lực ở trang lớn hơn |
| ST-M08-F10-02 | Giao diện cấu hình số trang, số lượng tối đa, nhập tay tiền giờ | giao diện | F10-01 | S | BR-M08-109, 110, 203; AC-M08-118, 119 | - |
| ST-M08-F10-03 | Kiểm thử F10 | kiểm thử | F10-01, F10-02 | S | AC-M08-118 đến 120, 287, 328, 329 | - |
| ST-M08-F11-01 | Khung nhìn công nợ đối tác và tuổi nợ (VW-20) | khung nhìn | F00-02 | L | BR-M08-129, 130, 135; AC-M08-167, 173, 180, 297, 311, 363, 364, 374, 396 | Công nợ theo tổng `Total` có dấu, gồm dòng đảo dấu của ngày đã đóng |
| ST-M08-F11-02 | Lệnh phiếu thu và phân bổ (CMD-06, TX-19) | lệnh | F11-01, F00-05 | L | BR-M08-127, 128, 131 đến 133, 136, 192, 204, 221; AC-M08-168 đến 172, 174, 250, 270, 349, 350 | Khoá `Partner` độc quyền rồi Receivable theo `Id`; kiểm công nợ dưới khoá |
| ST-M08-F11-03 | Lệnh phiếu đảo | lệnh | F11-02 | M | BR-M08-134; AC-M08-170, 270, 350 | Một phiếu bị đảo tối đa một lần |
| ST-M08-F11-04 | Giao diện màn Công nợ đối tác | giao diện | F11-01 | M | BR-M08-129, 130; AC-M08-167, 173, 180 | Bốn thẻ tuổi nợ |
| ST-M08-F11-05 | Giao diện hộp thoại phiếu thu, phân bổ tự động và chỉnh tay, đảo phiếu | giao diện | F11-02, F11-03 | L | BR-M08-132, 134, 221; AC-M08-168, 169, 170, 250 | Tự phân bổ từ cũ nhất đến mới nhất theo `DateSystem` rồi `Id` |
| ST-M08-F11-06 | Kiểm thử F11 và nhóm công nợ đồng thời | kiểm thử | F11-01 đến 05 | M | AC-M08-167 đến 174, 180, 250, 270, 297, 301, 306, 311, 349, 350, 363, 364, 370, 371, 396 | Nhóm T-10 mục 7 |

## 7. Nhóm kiểm thử khó phải có

Điều kiện chung của mục này. Thứ nhất, chạy trên đúng loại cơ sở dữ liệu sản xuất, không dùng cơ sở dữ liệu trong bộ nhớ, vì khoá chia sẻ, khoá độc quyền, ràng buộc duy nhất có điều kiện và thời hạn chờ khoá là hành vi của cơ sở dữ liệu. Thứ hai, bộ dựng hai phiên có rào chắn cho phép giữ một giao dịch ngay sau khi lấy khoá để phiên kia vào; mỗi kịch bản lặp ít nhất 200 lần vì các AC dùng cụm "nhiều lần". Thứ ba, móc giả lập giữ khoá quá CF-31 giây cộng 5 giây bằng cách đặt CF-31 ngắn trong kiểm thử. Thứ tư, sau mỗi kịch bản kiểm bốn bất biến: tổng `Total` theo đơn bằng tổng `Balance` các Folio (INV-02); mỗi cặp huỷ ở trang 100 cộng ra 0 (NA-17); không giao dịch nào mang `DateSystem` khác ngày hệ thống lúc commit (INV-04); mỗi giao dịch gốc có tối đa một giao dịch đảo dấu (INV-25). Tiền dùng đúng số VND nguyên đồng của AC.

| Nhóm | Kịch bản và ví dụ số | Kết quả bắt buộc | Dải AC | Cách kiểm |
|---|---|---|---|---|
| T-1 Tính thuế phí | Giá 1,000,000, phí 5, thuế 10, `IsNET` false cho 50,000, 105,000, tổng 1,155,000; giá 1,155,000 `IsNET` true ra đúng bốn số trên; giá 100,000, phí 5, thuế 8, `IsNET` true ra `TotalFirstTax` 88,184, phí 4,409, thuế 7,407 (ví dụ (e) của OQ-M08-001); giảm giá `IsNET` true 100,000 với phí 5 và thuế 10 ra `TotalFirstTax` −86,580, phí −4,329, thuế −9,091; giảm 10 phần trăm của 2,310,000 ra −231,000 gồm −200,000, −10,000, −21,000; điều chỉnh làm hết số lượng còn lại lấy phần còn lại của từng thành phần | Làm tròn nửa lên theo độ lớn về đồng nguyên ngay sau mỗi bước; phần dư làm tròn khi tách ngược dồn vào `TotalFirstTax`; `Total` luôn bằng tổng ba thành phần; dòng điều chỉnh có thể khác Giá nhân Số lượng nên NA-16 không kiểm điều đó | AC-M08-009 đến 017, 232 đến 239, 247, 248, 324 đến 326, 373 | Kiểm thử đơn vị và kiểm thử theo thuộc tính (nhiều giá, thuế, phí ngẫu nhiên) cho `ITaxCalculator`; một bộ ví dụ số lấy nguyên từ AC |
| T-2 Dấu và số dư | Payment, Deposit, Receivable âm; Refund dương; đảo dấu bằng âm của gốc; điều chỉnh số lượng âm; Revenue `Total` 0 hợp lệ; folio có cặp huỷ 100,000 và −100,000, `Balance` 600,000 | `Balance` Folio, bill, đơn tính ra từ `Total` và khớp nhau; tổng đơn bằng tổng Folio kể cả sổ quỹ chung | AC-M08-003, 034, 164, 166, 186, 300 | Kiểm tích hợp trên CSDL thật; so với dạng tổng của VW-05 trong khoảng chứa mọi `DateSystem` của đơn (BR-M08-182) |
| T-3 Check-out, Đóng ngày, ca xen vào ghi tiền | Check-out phòng 101 (mọi bill 0) với ghi dịch vụ 200,000 vào Folio 101 chạy đồng thời; Đóng ngày với ghi tiền đang chạy; đóng ca với ghi tiền mặt và bán 1 Bia bật kho hai phiên | Chỉ một kết quả hợp lệ: ghi tiền commit trước thì Check-out bị chặn vì bill khác 0, hoặc Check-out commit trước thì ghi tiền bị chặn vì Folio đóng sổ; ghi tiền sau Đóng ngày nhận `ERR-DAY`; ca đã đóng giữa lúc kiểm và lúc ghi thì `ERR-STATE`; hai phiên bán Bia khoá `Product` lần lượt, mỗi phiên ghi kho đúng một lần | AC-M08-020, 021, 126 | Hai phiên có rào chắn; kịch bản phối hợp với MOD-06 TX-04, MOD-11 TX-08, MOD-10 TX-14 |
| T-4 Hoàn tiền, đền bù, công nợ, giảm giá phần trăm cùng bill | Bill thừa 500,000, hai thu ngân cùng hoàn 500,000; bill nợ 300,000, hai lễ tân cùng đền bù 200,000 (CF-29 Tắt); hai lệnh Huỷ và ghi lại hai Refund T1 và T2 cùng bill | Lệnh có Refund, `COMPENSATION`, Receivable hoặc giảm giá phần trăm lấy `Reservation` độc quyền ngay từ đầu nên chạy tuần tự: hoàn 500,000 một lần, lệnh sau bị chặn "Hoàn tiền vượt số khách đang thừa 0"; đền bù lần hai bị chặn "Đền bù vượt số khách còn nợ 100,000"; bill không bao giờ dương vì Refund hoặc âm vì đền bù | AC-M08-140, 190, 234, 277, 278, 341 | Hai phiên có rào chắn; kiểm cả đường gọi bởi MOD-13 vì dùng cùng khoá |
| T-5 Điều chỉnh và huỷ cùng giao dịch gốc | Gốc "Giặt là" số lượng 3 giá 30,000, hai lễ tân cùng điều chỉnh q bằng 2; hai người cùng huỷ giao dịch 600; điều chỉnh xen với huỷ gốc; hai kế toán cùng đảo dấu một thanh toán 5,000,000 | Khoá giao dịch gốc độc quyền theo `Id` tăng dần: dòng đầu −2, dòng sau bị chặn "Số lượng điều chỉnh vượt số lượng còn lại 1"; huỷ lần hai nhận `ERR-STATE`; đảo dấu lần hai bị chặn "Giao dịch này đã được đảo dấu"; mỗi gốc tối đa một giao dịch đảo dấu | AC-M08-072, 274, 279, 280, 285 | Hai phiên có rào chắn; thêm kiểm ràng buộc duy nhất INV-25 bằng chèn trực tiếp |
| T-6 Huỷ và ghi lại xen Đóng ngày | Giao dịch G 90,000 có một dòng điều chỉnh A; X mở Huỷ và ghi lại G, Y huỷ A, Z bấm Đóng ngày cùng lúc; Huỷ và ghi lại minibar 100,000 thành 120,000 xen Đóng ngày, lặp với dòng của lô | Mọi lệnh lấy khoá cùng thứ tự `TimeSystem`, `Reservation`, `Shift`, giao dịch theo `Id`, `Product`; không vòng chờ; chỉ một kết quả hợp lệ: cặp huỷ và giao dịch mới cùng mang ngày vừa đóng và được GATE-05 kiểm, hoặc nhận `ERR-DAY` rồi ghi sang ngày mới; quá CF-31 giây cộng 5 giây thì `ERR-BUSY` | AC-M08-344, 341, 345; AC-M11-161 | Ba phiên có rào chắn; bắt buộc kiểm không có khoá chết bằng thời gian chờ ngắn |
| T-7 Chống ghi lặp và thứ tự kiểm | Bấm xác nhận hai lần cùng `RequestId`; lần đầu đã commit, ngày hệ thống đã đổi, gửi lại; gửi lại sau `ERR-BUSY`; hộp thoại mở lại sinh `RequestId` mới | Lần gửi lại trả kết quả lần đầu (`ERR-DUP`) chứ không `ERR-DAY` hay `ERR-STATE` oan; `ERR-BUSY`, `ERR-DAY`, `ERR-INPUT` không lưu theo `RequestId` nên thử lại chạy thật; lệnh thiếu `ExpectedDate` bị `ERR-INPUT` trước khi lấy khoá | AC-M08-018, 305, 317, 335, 351 | Kiểm tích hợp; tra `RequestId` phải đứng trước so ngày và trước khóa độc quyền |
| T-8 Tiền phòng trùng và lô | Hai lễ tân cùng Commit tiền phòng theo ngày cho phòng-đơn 101 ngày 2026-11-14; huỷ giao dịch rồi Commit lại; lô 3 dòng 201, 202, 203 với dòng 2 chạy lúc Đóng ngày giữ khoá quá hạn; Thử lại dòng lỗi rồi gửi lại cùng `RequestId` | Chỉ một giao dịch `ROOM_DAY`; người sau nhận `ERR-DUP` "Tiền phòng ngày 2026-11-14 của phòng 101 đã ghi" hoặc dòng "Bỏ qua do trùng"; huỷ rồi tính lại được; dòng 2 Lỗi `ERR-BUSY` Thử lại được, lô không dừng; Thử lại không tạo giao dịch kép | AC-M08-093, 135, 218, 331, 332, 352, 353, 368 | Hai phiên và kiểm trực tiếp chỉ mục duy nhất có điều kiện; mô phỏng khoá quá hạn |
| T-9 Thanh toán các bill còn số dư | Bill trang 1 Folio 101 nợ 300,000; hai thu ngân cùng thanh toán các bill còn số dư với số dư kỳ vọng 300,000 | Hai lệnh chạy tuần tự dưới khoá `Reservation` độc quyền: lệnh đầu ghi Payment 300,000, lệnh sau thấy số dư 0 khác 300,000 nên `ERR-STATE` và không ghi dòng nào; chọn thay khách bỏ đi chỉ cho bill dương | AC-M08-336, 337, 339, 377, 378, 392, 395 | Hai phiên có rào chắn |
| T-10 Thu công nợ đối tác | Receivable R1 còn nợ 100,000,000, hai thu ngân cùng thu 100,000,000; đối tác ABC công nợ 200,000,000 (R1 120,000,000 và R2 80,000,000), T1 phiếu 200,000,000 phân bổ 0, T2 phiếu 200,000,000 phân bổ đủ | Khoá `Partner` độc quyền nên tuần tự; phiên sau nhận `ERR-STATE` "Số tiền vượt công nợ còn lại [X]"; không phân bổ quá phần còn nợ; công nợ không âm; Receivable đã phân bổ không huỷ được trước khi đảo phiếu | AC-M08-167 đến 174, 349, 350 | Hai phiên có rào chắn; kiểm công nợ tính theo `Total` có dấu |
| T-11 Điều chỉnh sau Check-out | Dòng điều chỉnh có gốc, dòng bổ sung, đảo dấu thanh toán, dòng cân Payment, Receivable hoặc Refund; bill đích đã có số dư khác 0; tối đa CF-10 dòng; đảo dấu thanh toán tiền mặt của ca đã đóng với `HasRealCash` bằng 0 | Mỗi bill bị chạm có số dư 0 sau lệnh, nếu không huỷ toàn bộ "Số dư của bill sau điều chỉnh khác 0, không ghi"; dòng bổ sung `ROOM_DAY` vẫn vào doanh thu phòng; `HasRealCash` 0 không vào tiền kỳ vọng của ca | AC-M08-103 đến 109, 156 đến 159, 273 đến 276, 288, 289, 342, 346, 364 đến 366, 376 | Kiểm tích hợp và cặp với kiểm tiền kỳ vọng của MOD-10 (AC-M10-106, 107) |
| T-12 Niêm phong và kiểm NA | Số liệu niêm phong của ngày vừa đóng theo dấu lưu: `SealPayment` và `SealCash` thường âm, `SealCash` là số ròng gồm cọc và hoàn tiền mặt; sửa dữ liệu ngoài ứng dụng rồi Đóng ngày lần sau; NA-15 đến NA-24 mỗi kiểm một dòng kể cả khi đạt | NA-34 báo `NIEM_PHONG_LECH` mức Cảnh báo cao khi lệch; dòng Close cũ không có niêm phong thì Đạt; NA-16 bắt Revenue âm trái quy tắc nhưng không bắt `Total` 0; NA-17 không bắt cặp huỷ trang 100 hợp lệ | AC-M08-214 đến 230, 354, 357 đến 362, 384; AC-M11-183, 184 | Kiểm tích hợp với bộ chạy cổng của MOD-11; tạo dữ liệu hỏng bằng chèn trực tiếp |
| T-13 Bất biến sổ cái và chuyển | Gửi lệnh đổi `Total`, `Price`, `Note` của giao dịch đã ghi; chuyển khoản cọc −500,000 ra khỏi bill còn dòng Refund; chuỗi chuyển Folio A, B, C rồi về A | Chỉ bốn cột `Page`, `FolioReservationRoomId`, `ReferentId`, `ReferentType` đổi được và kèm AuditLog; chuyển làm bill vi phạm điều kiện hoàn tiền bị chặn; `Balance` từng Folio trở về giá trị ban đầu, tổng đơn không đổi ở mọi bước | AC-M08-002, 076 đến 083, 149, 283 | Kiểm tích hợp; thêm kiểm bằng quyền cơ sở dữ liệu cấm UPDATE ngoài cột cho phép |
| T-14 Đa khách sạn | Gửi CMD-02 với `HotelId` của khách sạn A nhưng dịch vụ của khách sạn B; truy vấn VW-05 mọi dạng; đối tác của khách sạn khác | Mọi lệnh bị từ chối không ghi gì; mọi truy vấn kèm `HotelId` ở lớp truy cập dữ liệu dùng chung | AC-M08-001, 004, 005, 176, 177 | Kiểm tích hợp và kiểm tĩnh: quét mã tìm truy vấn thiếu `HotelId` (BR-M08-184) |
| T-15 Quy mô | VW-05 dạng tổng khoảng 366 ngày; lô 100 dòng; GATE-05 của MOD-08 trong CF-12 giây ở khách sạn vài trăm phòng; danh sách đơn tối đa 100 mã | Truy vấn 366 ngày chạy bằng quét chỉ mục; mỗi kiểm trả trong CF-12 giây; không truy vấn nào trả toàn bộ | AC-M08-256, 258, 264, 298, 321 đến 323 | Kiểm tải với dữ liệu mô phỏng nhiều năm; đo kế hoạch truy vấn |

## 8. Điểm mở chặn việc cài và giả định tạm

### 8.1 Điểm mở của SRS ảnh hưởng thiết kế (OQ còn mở)

| Điểm | Ảnh hưởng thiết kế | Mặc định đề xuất cho cài đặt |
|---|---|---|
| OQ-M08-001 (chờ kế toán thuế, GAP-17) | Công thức DC-04 và cách tách ngược `IsNET` ảnh hưởng mọi số tiền | Cài đúng BR-M08-010; đặt công thức sau giao diện `ITaxCalculator` kèm `TaxFormulaVersion` để đổi công thức không sửa dữ liệu cũ |
| OQ-M08-002 | Kiểu cột `TaxRate`, `ServiceRate` | `decimal(5,3)` |
| OQ-M08-010, 011 | Giới hạn điều chỉnh một phần (ĐÃ BỎ 2026-12-23, Folio #55 / #68); `DiscountPrice` là số tiền cả dòng | Giới hạn bằng số lượng còn lại; `DiscountPrice` cho cả dòng, chỉ nhập một trong hai |
| OQ-M08-012 | Ô tổng hợp cứng theo nhóm dịch vụ | Sáu ô cố định theo mã gán và `Nature` cộng bảng tổng theo loại dịch vụ (BR-M08-034) |
| OQ-M08-015, 025 | Mẫu in; phiếu thu và phiếu chi theo chế độ kế toán | In bằng hộp thoại in trình duyệt; chưa làm phiếu thu chi |
| OQ-M08-019 | Khung Điều kiện trả phòng | Làm, chỉ đọc |
| OQ-M08-020 | Lưu trữ sổ cái theo năm tài chính | Không phân vùng; giữ khoá `DateSystem` ở đầu chỉ mục để phân vùng được sau |
| OQ-M08-024 | Chu kỳ làm mới đơn lớn | Đơn từ 20 phòng-đơn: Folio 60 giây, ô tổng 30 giây; dưới 20: 20 giây và 5 giây |
| OQ-M08-026 | `FolioPageInfo` là bản sao dữ liệu cá nhân, thời hạn lưu | Giữ theo thời hạn lưu của đơn; ẩn danh bằng xoá thông tin khách |
| OQ-M08-031 | Thu công nợ vượt công nợ còn lại | Chặn; dư chưa phân bổ chỉ khi phân bổ ít hơn số tiền phiếu |
| OQ-M08-032 | Thuế phần giảm của điều chỉnh | Theo tỷ lệ giao dịch gốc |
| OQ-M08-034 | Tổn thất khi nhân viên trả thay khách bỏ đi | Ghi thanh toán thật kèm lý do; không có loại Xoá nợ |
| OQ-M08-053, 054, 055 | `PaymentRef` khi Huỷ và ghi lại, ở dòng đảo dấu, ở Receivable | Bắt lại mã chỉ khi đổi dịch vụ hoặc đổi mã; dòng đảo dấu để trống; cờ đọc theo từng dịch vụ |
| OQ-M08-056, 059 | `HasRealCash` ở Huỷ và ghi lại và ở huỷ chéo ca đang mở | Không có ô ở hai trường hợp này, dòng đảo dấu luôn `HasRealCash` bằng 1 |
| OQ-M08-062 | Số giấy tờ trên Phiếu thanh toán | Không thêm cột; chờ người dùng |
| OQ-M08-064 | VW-22 chỉ liệt kê bill có giao dịch hiệu lực | Giữ như hợp đồng 0.4.44 |
| OQ-M08-070 | Không sửa được đảo dấu nhầm hoặc đền bù, giảm giá ghi thiếu ở đơn đã hoàn tất | Giữ hạn chế; nếu cần thì nâng hợp đồng cho `Adjustment` nhận `COMPENSATION` và `IsDiscountTrans` |
| OQ-M08-074 | Giảm `MaxPage` bị giao dịch của đơn đã hoàn tất cũ chặn | Giữ; chưa đổi BR-M08-031 |
| OQ-M08-075 | Mã lỗi khi thiếu `ExpectedBillBalances` | `ERR-INPUT`, không ghi, không lưu `RequestId` (chờ hợp đồng nêu rõ) |
| OQ-M08-076 | Có cần màn gộp ba bước khách bỏ đi còn nợ | Không; ba bước nằm ở MOD-03, MOD-06, MOD-08 |

### 8.2 Điều chặn hoặc rủi ro ngoài danh sách OQ

| Mã | Điều cần chốt | Ảnh hưởng | Mặc định đề xuất |
|---|---|---|---|
| N-1 | Nền tảng ứng dụng: `CommandRequest`, `EventOutbox`, bộ chạy cổng, khung lô `BatchOperation`, hàm DC-18 không thuộc module nào nhưng ba module này dùng | Chặn F00-04, F00-06, F00-08, F02-06, F06-03 | Kiến trúc BMAD tạo module nền tảng trước đợt 1 và công bố giao diện cho các module lõi |
| N-2 | Chọn cơ sở dữ liệu cụ thể: cách giữ khoá chia sẻ tới hết giao dịch, thời hạn chờ khoá, ràng buộc duy nhất có điều kiện trên cột có thể null | Quyết định cách cài khoá của mục 7 hợp đồng và chỉ mục INV-25, INV-28, `FolioPageInfo` | Bọc sau giao diện `ILockManager` có ba thao tác lấy khoá chia sẻ, lấy khoá độc quyền, lấy theo thứ tự; kiểm thử trên đúng cơ sở dữ liệu đã chọn |
| N-3 | Giao diện core: lấy người dùng, ghi AuditLog trong cùng giao dịch hay sau commit | MOD-08 cần AuditLog cho đổi `Page`, huỷ, đảo dấu, điều chỉnh (BR-M08-020) | Cài qua adapter nhận một giao dịch cơ sở dữ liệu; lỗi ghi nhật ký của lệnh thao tác sổ cái thì rollback (như OQ-M11-027 đề xuất cho Đóng ngày) |

### 8.3 Mâu thuẫn hoặc chỗ chưa khớp trong SRS (mỗi điều một dòng)

| Mã | Điều thấy | Cách tạm xử lý |
|---|---|---|
| S-1 | `05_du-lieu.md` và AC-M08-002 nói sổ cái chỉ có "ba cột" đổi được (`Page`, `FolioReservationRoomId` và cặp `ReferentId`, `ReferentType`) trong khi BR-M08-002 và INV-01 nói "bốn cột" | Cài theo bốn cột; đếm cặp liên kết huỷ là hai cột |
| S-2 | BR-M08-170 nói ràng buộc tiền phòng trùng chỉ áp cho giao dịch tạo sau thời điểm nâng cấp (CR-09), trong khi `01_tong-quan-va-quy-uoc.md` mục 1 nói hệ thống mới bắt đầu bằng cơ sở dữ liệu trắng | Áp cho mọi dòng, không cần mốc thời điểm nâng cấp |
| S-3 | `Transaction.DateSystem` khai `datetime2` lưu 00:00:00 trong khi mọi so sánh theo phần ngày; dễ sinh lỗi khi so sánh giờ | Cài `datetime2` đúng SRS và luôn so sánh theo phần ngày qua một hàm dùng chung; đề nghị kiến trúc xét kiểu ngày nếu không đổi hợp đồng khung nhìn |

### 8.4 Phần chưa đọc

Chưa đọc từng dòng: toàn văn các BR dài của M08-F02, M08-F06, M08-F08, M08-F09 (chỉ đọc phần đầu của đa số BR và toàn văn BR-M08-007, 009, 010, 013, 014, 015, 017, 060, 070 đến 073, 096, 102, 122, 170); `07_nghiem-thu*.md` (chỉ đọc khoảng 60 AC mẫu, dải AC ở mục 6 lấy tự động theo cột "Quy tắc liên quan" của từng AC); `09_truy-vet.md`, `10_kiem-tra.md`; các luồng LF-M08-01 đến LF-M08-05 và phần Hậu điều kiện của từng chức năng; mục 3.2 và 3.3 của hợp đồng ngoài các hàng được `06_tich-hop.md` trích; các OQ đã đóng.

## 9. Thứ tự cài đề xuất trong module

| Bước | Việc | Story hoặc nhóm story | Điều kiện để sang bước sau |
|---|---|---|---|
| 1 | Chốt nền tảng và cơ sở dữ liệu (mục 8.2 N-1, N-2, N-3); dựng lớp đọc VW-01, VW-03, VW-04, VW-07, VW-09 bản giả | F00-07 | Có `CommandRequest`, `EventOutbox`, `ILockManager` dùng được |
| 2 | Hàm tính thuế phí và bảng dấu, kiểm thử theo ví dụ số | F00-03 | Bộ ví dụ T-1 xanh |
| 3 | Lược đồ sổ cái và chỉ mục | F00-01, F00-02 | Chạy được INV-25, INV-28 trên cơ sở dữ liệu thật |
| 4 | Khung lệnh ghi, khoá, đường ghi chung CMD-02, bộ kiểm thử đồng thời | F00-04, F00-05, F00-06, F00-08, F00-09, F00-10 | T-7 và T-3 (phần Check-out với ghi tiền) xanh |
| 5 | Thanh toán và ghi dịch vụ cơ bản, `Balance` và bill, VW-06 và VW-22, các cổng MOD-06 cần ngay | F03-01, F03-02, F02-01, F01-01, F09-01, F09-02, F09-03, F09-04 | MOD-06 Check-out, Huỷ, NoShow dùng được cổng thật |
| 6 | Huỷ, Huỷ và ghi lại, chuyển trang và Folio | F04-01 đến F04-04, F05-01 | T-5, T-6, T-13 xanh |
| 7 | Bán theo sản phẩm, điều chỉnh một phần (ĐÃ BỎ 2026-12-23, Folio #55 / #68), đền bù, giảm giá | F02-02 đến F02-05 | T-1, T-4 xanh; EV-05 và EV-06 chạy với MOD-12 giả |
| 8 | Tính tiền phòng hàng loạt và lô | F02-06, F06-01 đến F06-05 | T-8 xanh |
| 9 | Thanh toán các bill còn số dư, thay khách bỏ đi | F03-03, F03-04 | T-9 xanh |
| 10 | Điều chỉnh sau Check-out | F08-01 đến F08-05 | T-11 xanh |
| 11 | VW-05 các dạng, phục vụ MOD-10, MOD-12, MOD-15 | F01-02, F01-03, F01-04 | MOD-10 tính được tiền mặt kỳ vọng từ VW-05 |
| 12 | Công nợ đối tác | F11-01 đến F11-03 | T-10 xanh |
| 13 | Thông tin khách của bill, phiếu thanh toán, cấu hình | F01-05, F01-06, F07-01, F10-01 | - |
| 14 | Giao diện của mọi chức năng, theo thứ tự màn Folio rồi các hộp thoại | F01-07 đến F01-10, F02-07 đến F02-11, F03-05, F03-06, F04-05, F04-06, F05-02, F06-06, F07-02, F08-06, F09-10, F10-02, F11-04, F11-05 | Kiểm thử giao diện từng chức năng |
| 15 | Kiểm NA của GATE-05 khi MOD-11 đã có bộ chạy cổng (đợt 4) | F09-05 đến F09-09 | T-12 xanh cùng bộ chạy cổng của MOD-11 |
| 16 | Kiểm thử từng chức năng và toàn module | F01-11, F02-12, F03-07, F04-07, F05-03, F06-07, F07-03, F08-07, F09-11, F10-03, F11-06 | Nhóm T-1 đến T-15 xanh, T-15 đo hiệu năng |
