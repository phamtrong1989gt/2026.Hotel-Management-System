---
id: PLAN-MOD-15
type: plan
module: MOD-15
title: Kế hoạch code MOD-15 Báo cáo và Dashboard
version: 0.1
status: draft
srs_version: 0.21
contract: SRS-FLOWS@0.4.47
updated: 2026-11-20
---
# Kế hoạch code MOD-15 Báo cáo và Dashboard

> Giả định công nghệ (người dùng đồng ý, chưa phải quyết định thiết kế của SRS): backend .NET 10 theo kiến trúc modular monolith, mỗi MOD là một module có ranh giới dữ liệu và giao diện công bố qua khung nhìn VW, lệnh CMD, sự kiện EV, cổng GATE; giao diện Angular 21 trở lên; cơ sở dữ liệu quan hệ có giao dịch và khoá mức dòng; một cơ sở dữ liệu cho công ty với nhiều khách sạn, mọi truy vấn kèm `HotelId`; đăng nhập, phân quyền theo mã hành động và nhật ký thao tác (`AuditLog`) do core của người dùng cung cấp qua một giao diện (adapter), chưa gắn cách core thực hiện. Mọi tên điểm vào API, tên lớp và mã lỗi trong file này là đề xuất của người lập kế hoạch; điều chưa chắc ghi ở mục 8.

Cách đọc: mã `BR-M15-nnn`, `AC-M15-nnn`, `OQ-M15-nnn`, `LF-M15-nn` và `M15-Fnn` chỉ có nghĩa trong thư mục `modules/MOD-15_bao-cao-dashboard/`; mã `VW`, `CMD`, `EV`, `GATE`, `DC`, `INV`, `CR`, `EP`, `GAP`, `CF`, `XF`, `SM` tra ở `03_luong-xuyen-module.md`. Với mỗi story, đọc `00_index.md`, `01_quy-tac-chung.md`, `05_du-lieu.md` rồi đúng file `04_Fnn_*.md` và `07_nghiem-thu_Fnn.md` của chức năng. Kế hoạch này không chép BR hay AC, chỉ trỏ bằng mã.

## 1. Tóm tắt

| Mục | Nội dung |
|---|---|
| Tầng và đợt | Tầng 4 Tổng hợp (mục 3.1 hợp đồng); đợt xây dựng 5, làm sau MOD-09 và MOD-14 vì đọc thêm VW-12 của MOD-09 và VW-15 của MOD-07 (`00_danh-sach-module.md` mục 2). Phạm vi `per_hotel`: một lần xem đúng một khách sạn, đổi khách sạn ngay trong bộ lọc (D21, BR-M15-001). |
| Phụ thuộc xuống | MOD-01 (VW-10), MOD-02 (VW-07), MOD-03 (VW-09), MOD-06 (VW-02, VW-03, VW-04, VW-21), MOD-07 (VW-15), MOD-08 (VW-05, VW-06, VW-20, VW-22), MOD-09 (VW-12), MOD-11 (VW-01, VW-14), MOD-12 (VW-13). Chỉ đọc qua VW; không đọc bảng nội bộ của module nào (BR-M15-005, CR-01). |
| Module phụ thuộc vào MOD-15 | Không có (`used_by` rỗng). MOD-16 (giai đoạn 2) có thể thêm báo cáo theo kênh bán sau qua EP-06, đọc VW-04 (`OnlineCode`); chưa có yêu cầu ở giai đoạn 1. |
| Quy mô đặc tả | 19 chức năng M15-F01 đến M15-F19 (18 báo cáo và một Dashboard là M15-F10), 160 quy tắc BR, 254 điều kiện AC, 59 điểm mở OQ trong đó 17 còn mở, 3 luồng chuẩn LF-M15-01 đến LF-M15-03. |
| Mã hành động | 58 mã (`04_phu-luc-ma-hanh-dong.md` mục MOD-15): 32 mã của F01 đến F10 không có cờ deny trong BR-M15-016; 26 mã mới khai `default: deny` (CR-13): F11 và F12 mỗi chức năng 2 mã, F13 đến F16 mỗi chức năng 3 mã, F17 và F18 mỗi chức năng 3 mã, F19 4 mã (BR-M15-016). Không có hành động nhạy cảm (mục 12 hợp đồng). |
| Cái MOD-15 không có | Không bảng riêng, không lệnh ghi, không sự kiện phát hay nhận, không cổng chặn, không máy trạng thái, không giao dịch ghi (BR-M15-004). Việc ghi duy nhất là nhật ký thao tác của core khi Xuất và In (BR-M15-013). |
| Cách cài đề xuất | Một module `Reporting` chỉ đọc: mỗi báo cáo là một bộ xử lý truy vấn (query handler) gọi các cổng đọc VW đã gom thành bộ đọc dùng chung, tính ở máy chủ, trả bảng đã phân trang cho Angular. Khối nền dùng chung (mục 6, story `F00`) làm trước: bộ đọc nhiều trang, mốc đọc nhất quán `ReadMark`, cổng chặn khách sạn, định dạng và làm tròn, phép kiểm chéo, Xuất và In. |
| Mức rủi ro | Cao: số liệu là kết quả ghép nhiều khung nhìn của bảy module với đọc nhiều trang nhất quán (BR-M15-010), quy mô 366 ngày với 120,000 giao dịch (AC-M15-182), 17 điểm mở về định nghĩa, và mọi sai lệch tính ra phải báo lỗi chứ không hiện số sai (BR-M15-011). |

## 2. Mô hình dữ liệu cần cài

MOD-15 không có bảng riêng nên không có migration. Bảng dưới liệt kê dữ liệu module đọc, cột dùng, và chỉ mục gợi ý phía module chủ (chủ module quyết định, MOD-15 không tạo chỉ mục nào). Cột "Khoá duy nhất hoặc chỉ mục bắt buộc" của MOD-15 luôn là "không có"; phần gợi ý ghi để phiếu bàn giao cho module chủ.

| Bảng | Cột chính và ràng buộc | Khoá duy nhất hoặc chỉ mục bắt buộc | Nguồn mã | Ghi chú cài đặt |
|---|---|---|---|---|
| (MOD-15 không có bảng) | Không cột nào; không bảng tổng hợp doanh thu theo ngày, không bảng lưu kết quả báo cáo, không bảng cấu hình | Không có | BR-M15-004; `05_du-lieu.md` mục 5 | Bảng đệm dựng lại được từ sổ cái là điểm mở rộng EP-06, chỉ thêm khi một báo cáo đo vượt 10 giây ở cả ba lần chạy liên tiếp (AC-M15-095, AC-M15-182); chưa đo được thì KHÔNG thêm. Kiến trúc cho phép thêm sau bằng cách đặt sau cùng cổng đọc (mục 6, story F00-26) |
| `Transaction`, `TransactionItem` qua VW-05 (MOD-08) | Cột đọc: `Id`, `HotelId`, `ReservationId`, `FolioReservationRoomId`, `UseReservationRoomId`, `RoomId`, `ServiceId`, `ServiceName`, `BindingCode`, `IsDiscountTrans`, `Nature`, `PaymentKind`, `IsCash`, `Page`, `Quantity`, `Price`, `TotalDiscount`, `PaymentRef`, `TaxRate`, `TotalFirstTax`, `TotalService`, `TotalTax`, `Total`, `ReferentId`, `ReferentType`, `PostMode`, `DateSystem`, `ShiftId`, `Note`, `CreatedDate`, `CreatedUser`, `IsNET`, `HasRealCash`; dòng chi tiết: `TransactionId`, `ProductId`, `ProductName`, `WarehouseId`, `Quantity`, `Price`. Sổ cái chỉ ghi thêm (INV-01); Payment và Deposit lưu số âm, Refund dương (DC-09); cặp huỷ tổng bằng 0 (INV-25) | Không có. Gợi ý cho MOD-08: (`HotelId`, `DateSystem`) cho dạng tổng gom bảy chiều và dạng danh sách; (`HotelId`, `ReservationId`) cho lọc theo lô tối đa 100 mã đơn; (`HotelId`, `ShiftId`) cho dạng gom theo ca | BR-M15-005, BR-M15-007, BR-M15-010, BR-M15-130 đến BR-M15-139, BR-M15-157; `05_du-lieu.md` dòng `Transaction` | Cột công bố mới: `BindingCode` và `IsDiscountTrans` (hợp đồng 0.4.29), `IsNET`, `HasRealCash` (0.4.41), `PostMode` (0.4.43), `ProductName` và `WarehouseId` của dòng chi tiết (0.4.46). Mọi dạng của VW-05 nhận và trả `ReadMark`. MOD-15 không dùng `ChargedToTime` |
| `ReservationRoom` qua VW-03 (MOD-06) | `Id`, `ReservationId`, `HotelId`, `RoomId`, `RoomTypeId`, `Status` (0 NoShow, 1 Booked, 2 Cancel, 3 Checkin, 4 Checkout), `RentalType` (0 Day, 1 Hour), `CheckInTime`, `CheckOutTime`, `StatusDateSystem`, `Adults`, `Childrens`, `Babies`, `GuestCount`, `RepresentativeGuestName` | Không có. Gợi ý cho MOD-06: (`HotelId`, `CheckInTime`), (`HotelId`, `CheckOutTime`), (`HotelId`, `StatusDateSystem`) | BR-M15-007, BR-M15-019, BR-M15-063, BR-M15-112 | Dạng đếm nhóm (ngày, loại phòng, `RentalType`, `Status`) là MỘT truy vấn logic nhiều trang (hợp đồng 0.4.40); dạng đếm nhóm theo ngày nhận hoặc ngày trả mỗi phòng-đơn một lần; lọc khoảng ngày nhận, ngày trả (0.4.35) và khoảng `StatusDateSystem` (0.4.40). `StatusDateSystem` và số khách dự kiến từ 0.4.46; `GuestCount` chỉ khách chưa gỡ (0.4.41) |
| `Reservation` qua VW-04 (MOD-06) | `Id`, `HotelId`, `BookingReference`, `Status` suy ra, `PartnerId`, `PartnerGroupId`, `OrdererFullName` (người đặt ẩn danh hoá nhận biết bằng hằng "ĐÃ ẨN DANH"), `CreatedDate` | Không có. Gợi ý cho MOD-06: (`HotelId`, `CreatedDate`) | BR-M15-129, BR-M15-132, BR-M15-134, BR-M15-159 | `CreatedDate` từ 0.4.35; lọc danh sách 1 đến 100 `ReservationId` (rỗng hoặc quá 100 bị từ chối), `Status` nhiều giá trị, chuỗi chứa trên `BookingReference` và họ tên người đặt (0.4.40). Lọc `IsHold` và `HoldUntil` (0.4.47) MOD-15 không dùng; đơn tạm giữ đếm như Booked (OQ-M15-059) |
| `ReservationRoomCustomer` qua VW-21 (MOD-06) | `ReservationRoomId`, `CustomerId`, họ tên, `CheckInTime`, `CheckOutTime` riêng của khách, `Status` của phòng-đơn | Không có | BR-M15-055, BR-M15-063, BR-M15-116, BR-M15-119 | Lọc theo danh sách tối đa 100 `ReservationId` hoặc `ReservationRoomId` (0.4.43), hoặc theo khoảng ngày giao và `Status` (0.4.35) |
| Folio và bill qua VW-06 và VW-22 (MOD-08) | VW-22: `ReservationId`, Folio, `Page`, tổng Revenue, tổng thanh toán, `Total` (số dư bill), số giao dịch hiệu lực; không có dòng trang 100; VW-06: `Balance` theo Folio, theo bill và theo đơn | Không có | BR-M15-044, BR-M15-057, BR-M15-087, BR-M15-143; DC-15; INV-02 | VW-22 lọc `BalanceSign` (`NonZero`, `Positive`, `Negative`) từ 0.4.43. Nhóm cột thông tin khách nhập tay (`FolioPageInfo`) KHÔNG nhận (BR-M15-012, D37). VW-06 và VW-20 không có `ReadMark` (OQ-M15-051) |
| `PartnerReceipt`, `PartnerReceiptAllocation` qua VW-20 (MOD-08) | `Kind` (0 phiếu thu, 1 phiếu đảo), `Amount`, `DateSystem`, `ReversesReceiptId`; phần còn nợ của từng giao dịch Receivable; công nợ còn lại, Dư chưa phân bổ, bốn thẻ tuổi nợ | Không có | BR-M15-046, BR-M15-047, BR-M15-050, BR-M15-070, BR-M15-158 | Tham số `AsOfDate`; lọc dòng phần còn nợ theo tối đa 100 `ReservationId` (0.4.41); lọc phiếu theo khoảng `DateSystem` (cột mới 0.4.47, F08 dòng Thu công nợ đối tác) |
| `NightAuditLog`, `NightAuditAvailability`, `TimeSystem` qua VW-14 và VW-01 (MOD-11) | `Action` (0 Close, 1 Reopen, 2 SetDate), `Date`, `PreviousDate`, `UserId`, `CreatedDate`, `Note`; `AvailableRooms` theo (`NightAuditLogId`, `RoomTypeId`); cột kết quả kiểm `CheckCount`, `WarningCount`, `CheckSummary`, `CheckDurationMs` và niêm phong `SealTransactionCount`, `SealRevenue`, `SealPayment`, `SealCash` | Không có | BR-M15-018, BR-M15-066 đến BR-M15-068, BR-M15-106 đến BR-M15-108 | Chỉ dòng Close có `NightAuditAvailability` và số niêm phong; ngày đóng cũ chưa có dòng thì tính trực tiếp từ VW-02 (BR-M15-018). `CheckSummary` tách năm trường tại bốn dấu hai chấm đầu |
| Khả dụng phòng qua VW-02 (MOD-06) | `TotalRooms`, `HeldRooms`, `FreeRooms` (số lớn hơn trong hai số 0 và `TotalRooms` trừ `HeldRooms`, thay tên `Available` từ 0.4.43) theo (ngày, loại phòng) | Không có | BR-M15-018, BR-M15-021, BR-M15-083 | Chỉ tính phòng-đơn Booked và Checkin nên KHÔNG dùng để đếm Phòng bán và không dùng cho công suất của ngày nhỏ hơn D. Năm bộ đếm của VW-02 MOD-15 không dùng (BR-M15-019) |
| `StockMovement`, `StockCount`, `StockCountLine` qua VW-13 (MOD-12) | `Type` (0 Import, 1 Export, 2 Adjustment), `Quantity`, `Date`, `WarehouseId`, `TransferId`, `ReferenceTransactionItemId`; tồn tính ra và Tình trạng tại ngày tra; dạng tổng (`ProductId`, `Type`, `TotalQuantity`, `MovementCount`); phiếu: `Status`, `CreatedUser`, `ResolvedUser`; dòng phiếu: `StockMovementId`, `UnitPrice`, `Result` | Không có | BR-M15-074 đến BR-M15-078, BR-M15-104 | Tình trạng tính trên tồn của tập kho đang xem, ngưỡng là của sản phẩm (0.4.47); dạng tổng 0.4.43; kho và `UnitPrice` 0.4.46. Tham số tách dòng chuyển kho (0.4.47) MOD-15 không dùng |
| `EInvoice`, `EInvoiceReservation`, `EInvoiceTaxSummary` qua VW-12 (MOD-09) | `Status` (0 Draft đến 5 Replaced), `LegalInvoiceDate`, `TaxRateType` (0 đến 5), tổng trước thuế và thuế, `IsLocked`; không có cột `Buyer*` | Không có | BR-M15-093, BR-M15-094, BR-M15-096; INV-13 | Lọc khoảng `LegalInvoiceDate`, `Status`, tối đa 100 mã đơn (0.4.40). Gộp ba loại 0% vào nhóm "0%" (0.4.46). Phía hoá đơn của F11 hoãn tới đợt nâng cấp (BR-M15-154, D87) |
| `StayDeclaration` qua VW-15 (MOD-07) | `Status` (0 đến 4), `GuestKind`, `Deadline`, `IsObsolete`, `IsPersonalDataCleared`, `CustomerId` trống là dòng thiếu khách; không có họ tên và số giấy tờ | Không có | BR-M15-090; SM-07 | Dạng đếm theo `Status`, `GuestKind`, `Deadline` nhỏ hơn thời điểm xem (0.4.40) |
| `Hotel`, `Zone`, `RoomType`, `Room`, `ServiceType`, `Service`, `HotelServiceBinding`, `Product`, `Warehouse` qua VW-07 (MOD-02) | Tên, mã, trạng thái, `Service.BillType`, `HousekeepingStatus`, `CompanyReportTitle1`, `CompanyReportTitle2`, `Logo`, `Address`; kho: `Id`, `Code`, `Name`, `IsActive` | Không có | BR-M15-002, BR-M15-014, BR-M15-015, BR-M15-029 | Liệt kê cả bản ghi Ngừng sử dụng kèm nhãn (GAP-35). `Warehouse` công bố ở VW-07 từ 0.4.46 |
| `Partner`, `PartnerGroup`, `Customer` qua VW-09 (MOD-03); `Unit`, `Nationality`, `GuestClass` qua VW-10 (MOD-01) | Nhóm cột (a) nguồn khách và đối tác, nhóm (b) khách ở mức nhận diện chỉ `Id`, `FullName`, `NationalityId`, `GuestClassId`, `IsAnonymized`; `Nationality.IsDomestic`, `GuestClass.IsHighlighted`; mọi truy vấn kèm `HotelId` của báo cáo | Không có | BR-M15-012, BR-M15-015, BR-M15-117, BR-M15-160; INV-37 | Không xin nhóm (c) liên hệ và giấy tờ, không đọc VW-18 (AC-M15-225). Tra khách theo danh sách tối đa 100 mã (0.4.40); VW-10 tra theo `Id` có cả bản ghi Ngừng sử dụng |
| Core (không phải bảng của SRS) | Tập khách sạn được gán cho người dùng, tên người dùng theo `UserId` và `CreatedUser`, danh sách người dùng cho ô Người ghi, nhật ký thao tác | Không có | BR-M15-002, BR-M15-013, BR-M15-103, OQ-M15-046 | Đặt sau một giao diện (adapter) của core; cách core thực hiện chưa biết. Khi core chưa cấu hình phân quyền (luồng phẳng, D12), danh sách khách sạn gồm mọi khách sạn |

Hằng số của module (hằng số giao diện, không phải cấu hình `CF`, đổi là sửa module; gom vào một lớp hằng số duy nhất để đo và chỉnh sau OQ-M15-021):

| Hằng số | Giá trị | Nguồn mã | Ghi chú cài đặt |
|---|---|---|---|
| Số ngày tối đa một lần xem | 366 | BR-M15-007 | Máy chủ kiểm lại, không tin giao diện (BR-M15-006) |
| Cỡ trang | 20, 50, 100; mặc định 50, tối đa 100 | BR-M15-007; DC-14 | Giá trị khác bị từ chối "Tham số không hợp lệ" |
| Top dịch vụ | 5 | BR-M15-064 | Chỉ ở F07 |
| Trần Xuất và In | 50,000 dòng và 2,000 dòng | BR-M15-014; OQ-M15-021 | Bản In của F08 không tính bảng giao dịch (BR-M15-153) |
| Thời gian tối đa một lần Xem hoặc Xuất | 60 giây | BR-M15-011; OQ-M15-021 | Quá thì báo "Lỗi tính báo cáo, vui lòng thử lại." |
| Ngưỡng cân nhắc bảng đệm | 10 giây ở cả ba lần chạy liên tiếp | BR-M15-004; AC-M15-095 | Chỉ là điều kiện để mở việc thêm bảng đệm |
| Số lượt đọc lặp tối đa phần ngày hệ thống D | 5 | BR-M15-010; OQ-M15-056 | Hai lượt liên tiếp giống nhau (số dòng và từng tổng tiền) thì nhận |
| Số mã tối đa mỗi lần gọi theo lô | 100 | BR-M15-159 | Không gọi lô rỗng; chia lô khi nhiều hơn 100 |
| Số dòng lệch tối đa trong dải cảnh báo | 20 | BR-M15-011 (b) | Kèm tổng số dòng lệch |
| Độ dài từ khoá | 2 đến 100 ký tự (F05, F06, F09); ô Mã đơn hoặc số phòng tối đa 50 ký tự (F17, F18, F19) | BR-M15-006; F05, F06, F09, F17, F18, F19 | Cắt khoảng trắng hai đầu, không phân biệt hoa thường và dấu, không có ký tự đại diện |
| Tuổi nợ City Ledger | 0 đến 30, 31 đến 60, 61 đến 90, trên 90 ngày | BR-M15-047 | Tính tới ô Đến ngày (`AsOfDate`), không tính tới ngày hệ thống hiện tại |

Dữ liệu khởi tạo (seed): không có. Việc tương tự duy nhất là đăng ký 58 mã hành động ở `04_phu-luc-ma-hanh-dong.md` với core, kèm cờ `default: deny` cho 26 mã mới (story F00-02).

## 3. Lệnh ghi và giao diện lập trình đề xuất

MOD-15 không có lệnh ghi nghiệp vụ và KHÔNG gọi CMD-01 đến CMD-09 (BR-M15-004). Mọi điểm vào là truy vấn (GET) hoặc sinh tệp (POST kèm nhật ký core). Điểm vào dưới đây là đề xuất; `{hotelId}` là khách sạn đang xem, bắt buộc, máy chủ đối chiếu với tập được gán (BR-M15-003). Tiền tố chung: `/api/v1/hotels/{hotelId}`. Mọi điểm vào GET nhận `page` và `pageSize` (20, 50 hoặc 100) khi có bảng; mọi tham số được máy chủ kiểm lại (BR-M15-006).

Mã lỗi đề xuất (SRS chỉ cho thông điệp, mã là của người lập kế hoạch): `RPT-DENIED` (403, "Bạn không có quyền xem dữ liệu của khách sạn này.", BR-M15-003 a); `RPT-NOTFOUND` (404, "Không tìm thấy dữ liệu.", BR-M15-003 b, không trả dữ liệu nào); `RPT-PARAM` (400, "Tham số không hợp lệ", cả lỗi từ khoá dưới 2 ký tự "Từ khoá tối thiểu 2 ký tự" ở F05, F06, F09); `RPT-DATE` (400, các thông điệp ngày của BR-M15-006 và BR-M15-007: "Hãy chọn Từ ngày và Đến ngày", "Ngày không hợp lệ", "Từ ngày phải nhỏ hơn hoặc bằng Đến ngày", "Đến ngày không được lớn hơn ngày hệ thống [D]", "Khoảng ngày tối đa là 366 ngày", cùng thông điệp riêng của F01 và F11); `RPT-NODAY` (409, "Khách sạn chưa có ngày hệ thống"); `RPT-CALC` (500, "Lỗi tính báo cáo, vui lòng thử lại.", BR-M15-011, không trả số một phần); `RPT-LIMIT` (422, "Kết quả vượt [trần] dòng, hãy thu hẹp bộ lọc", BR-M15-014); `RPT-AUDIT` (503, "Không ghi được nhật ký thao tác, vui lòng thử lại.", BR-M15-013). Cột "Khoá giao dịch TX" của mọi dòng GET là "không có": báo cáo không mở giao dịch ghi; tính nhất quán đạt bằng `ReadMark` và đọc lặp ngày D (BR-M15-010), không bằng khoá.

| Điểm vào đề xuất (verb và đường dẫn) | Mã lệnh hoặc chức năng | Đầu vào chính | Mã lỗi | Khoá giao dịch TX | Ghi chú |
|---|---|---|---|---|---|
| GET `/api/v1/reports/hotels` | Danh sách khách sạn của ô Khách sạn (mọi báo cáo) | không | - | không có | Gồm khách sạn Ngừng sử dụng kèm nhãn; chỉ tập được gán khi core đã cấu hình (BR-M15-002) |
| GET `/api/v1/hotels/{hotelId}/reports/context` | Mọi báo cáo (nạp màn) | `hotelId` | RPT-DENIED, RPT-NODAY | không có | Trả ngày hệ thống D (VW-01) để giao diện đặt mặc định ngày (BR-M15-006) |
| GET `/api/v1/hotels/{hotelId}/reports/lookups/{lookupKey}` | Các ô chọn của bộ lọc (dùng quyền VIEW của báo cáo đang mở) | `lookupKey` thuộc room-types, service-types, services, partner-groups, partners, warehouses, users, closed-days | RPT-DENIED, RPT-PARAM | không có | Gồm bản ghi Ngừng sử dụng kèm nhãn (BR-M15-015); `closed-days` là danh sách ngày Close của F08 (BR-M15-066); `users` qua core (OQ-M15-046) |
| GET `/api/v1/hotels/{hotelId}/reports/occupancy` | M15-F01-VIEW | `fromDate`, `toDate`, `roomTypeIds`, `viewMode` 0 hoặc 1 | RPT-DATE, RPT-PARAM, RPT-CALC, RPT-NOTFOUND | không có | Đọc VW-14, VW-02, VW-03; `toDate` không lớn hơn D (BR-M15-017) |
| GET `/api/v1/hotels/{hotelId}/reports/occupancy/{date}/sold-rooms` | M15-F01-VIEW_DETAIL | `date`, `roomTypeIds` | RPT-NOTFOUND, RPT-CALC | không có | Số dòng bằng đúng Phòng bán của dòng đã bấm (BR-M15-023) |
| GET `/api/v1/hotels/{hotelId}/reports/adr` | M15-F02-VIEW | `fromDate`, `toDate`, `viewMode` 0 hoặc 1 | RPT-DATE, RPT-CALC | không có | Cảnh báo thiếu gán `ROOM_DAY` (BR-M15-029) |
| GET `/api/v1/hotels/{hotelId}/reports/revpar` | M15-F03-VIEW | `fromDate`, `toDate`, `viewMode` 0 hoặc 1 | RPT-DATE, RPT-CALC | không có | RevPAR âm hiển thị số âm (BR-M15-149) |
| GET `/api/v1/hotels/{hotelId}/reports/revenue-by-service` | M15-F04-VIEW | `fromDate`, `toDate`, `serviceTypeIds`, `viewMode` 0 hoặc 1, `groupByDate`, `discountFilter` 0 đến 2 | RPT-DATE, RPT-PARAM, RPT-CALC | không có | Hai cấp khi xem theo dịch vụ (BR-M15-040) |
| GET `/api/v1/hotels/{hotelId}/reports/revenue-by-service/details` | M15-F04-VIEW_DETAIL | khoá của dòng (ngày, dịch vụ hoặc loại dịch vụ), bộ lọc đã dùng | RPT-NOTFOUND, RPT-CALC | không có | Khoá khi `discountFilter` khác 0 (BR-M15-150); hiện cả cặp huỷ (BR-M15-038) |
| GET `/api/v1/hotels/{hotelId}/reports/ledger` | M15-F05-VIEW | `ledgerType` 0 Guest Ledger, 1 City Ledger, 2 Tiền cọc nhận trước (thêm ở cuối, CR-02), `keyword`, `balanceKind` 0 đến 2, `partnerId`, `asOfDate` | RPT-PARAM, RPT-DATE, RPT-CALC | không có | `asOfDate` sau D coi là D (BR-M15-043); Guest Ledger và Tiền cọc là số tại thời điểm xem, không có ô ngày |
| GET `/api/v1/hotels/{hotelId}/reports/ledger/details` | M15-F05-VIEW_DETAIL | `ledgerType`, mã đối tác hoặc mã đơn | RPT-NOTFOUND, RPT-CALC | không có | Chi tiết City Ledger theo đơn (BR-M15-050); chi tiết Tiền cọc theo bill (BR-M15-087) |
| GET `/api/v1/hotels/{hotelId}/reports/arrivals-departures` | M15-F06-VIEW | `reportDate`, `tab` 0 hoặc 1, `statuses`, `roomTypeIds`, `keyword`, `groupByReservation` | RPT-PARAM, RPT-CALC | không có | `reportDate` nhận ngày bất kỳ (BR-M15-051); trạng thái hợp lệ khác nhau theo thẻ (BR-M15-052, BR-M15-053) |
| GET `/api/v1/hotels/{hotelId}/reports/daily-flash` | M15-F07-VIEW | `reportDate` | RPT-DATE, RPT-CALC | không có | Mặc định ngày liền trước D nếu có dòng Close (BR-M15-059) |
| GET `/api/v1/hotels/{hotelId}/reports/night-audit` | M15-F08-VIEW | `auditDate` thuộc danh sách ngày Close, `page`, `pageSize` | RPT-PARAM, RPT-CALC | không có | Khối (a) đến (h) không phân trang, bảng giao dịch phân trang (BR-M15-069) |
| GET `/api/v1/hotels/{hotelId}/reports/inventory` | M15-F09-VIEW | `fromDate`, `toDate`, `warehouseIds` (tối đa 100), `keyword`, `warningOnly` | RPT-DATE, RPT-PARAM, RPT-CALC | không có | Không có hàng Tổng (khác đơn vị tính, BR-M15-077) |
| GET `/api/v1/hotels/{hotelId}/reports/inventory/movements` | M15-F09-VIEW_DETAIL | `productId`, khoảng ngày, `warehouseIds` | RPT-NOTFOUND, RPT-CALC | không có | Kèm cột Giao dịch liên kết đọc VW-05 theo tối đa 100 mã dòng chi tiết (BR-M15-078) |
| GET `/api/v1/hotels/{hotelId}/dashboard` | M15-F10-VIEW | `viewDate` | RPT-DATE, RPT-CALC | không có | Không phân trang; không tự nạp lại định kỳ (BR-M15-079) |
| GET `/api/v1/hotels/{hotelId}/reports/revenue-invoice-reconciliation` | M15-F11-VIEW | `fromDate`, `toDate` | RPT-DATE, RPT-CALC | không có | Hai bảng; chỉ Xuất, không In (BR-M15-099); thông điệp "Đối chiếu chỉ tính tới ngày hệ thống." |
| GET `/api/v1/hotels/{hotelId}/reports/internal-control` | M15-F12-VIEW | `fromDate`, `toDate`, `viewMode` 0 đến 2, phân trang riêng hai phần | RPT-DATE, RPT-CALC | không có | Chỉ Xuất, không In (BR-M15-105) |
| GET `/api/v1/hotels/{hotelId}/reports/source-partner-revenue` | M15-F13-VIEW | `fromDate`, `toDate`, `viewMode` 0 hoặc 1, `partnerGroupIds` (kèm "Chưa xếp nhóm"), `partnerIds` | RPT-DATE, RPT-PARAM, RPT-CALC | không có | Theo đối tác là bảng hai cấp phân trang theo dòng đối tác (BR-M15-156) |
| GET `/api/v1/hotels/{hotelId}/reports/guests-by-nationality` | M15-F14-VIEW | `fromDate`, `toDate`, `viewMode` 0 hoặc 1 | RPT-DATE, RPT-CALC | không có | Chỉ số đếm, không liệt kê khách (BR-M15-115) |
| GET `/api/v1/hotels/{hotelId}/reports/cancel-noshow-rate` | M15-F15-VIEW | `fromDate`, `toDate`, `viewMode` 0 hoặc 1, `basisMode` 0 hoặc 1, `roomTypeIds` | RPT-DATE, RPT-PARAM, RPT-CALC | không có | Ghi chú cách tính dưới bảng (BR-M15-129) |
| GET `/api/v1/hotels/{hotelId}/reports/stay-length-guests` | M15-F16-VIEW | `fromDate`, `toDate`, `roomTypeIds` | RPT-DATE, RPT-CALC | không có | Chỉ phòng-đơn Checkout thuê ngày (BR-M15-126) |
| GET `/api/v1/hotels/{hotelId}/reports/service-usage` | M15-F17-VIEW | `fromDate`, `toDate`, `serviceTypeIds`, `serviceIds`, `keyword`, `createdUserIds` (tối đa 100), `includeCancelled` | RPT-DATE, RPT-PARAM, RPT-CALC | không có | Một dòng một giao dịch, hàng Tổng toàn kỳ (BR-M15-133) |
| GET `/api/v1/hotels/{hotelId}/reports/guest-payments` | M15-F18-VIEW | `fromDate`, `toDate`, `serviceIds`, `paymentKinds`, `shiftId`, `onlyNoShift`, `keyword`, `includeCancelled` | RPT-DATE, RPT-PARAM, RPT-CALC | không có | Mã ca không thuộc khách sạn cho kết quả rỗng (BR-M15-003); `shiftId` bị khoá khi `onlyNoShift` |
| GET `/api/v1/hotels/{hotelId}/reports/reservation-summary` | M15-F19-VIEW | `fromDate`, `toDate`, `basisMode` 0 đến 2, `orderStatus` 0 đến 2, `partnerIds`, `roomKeyword` | RPT-DATE, RPT-PARAM, RPT-CALC | không có | Khoảng ngày chỉ để chọn đơn, tiền là cả đời đơn (BR-M15-143) |
| GET `/api/v1/hotels/{hotelId}/reports/reservation-summary/{reservationId}/transactions` | M15-F19-VIEW_DETAIL | `reservationId` | RPT-NOTFOUND, RPT-CALC | không có | Mọi giao dịch của đơn, không lọc trang (BR-M15-145) |
| POST `/api/v1/hotels/{hotelId}/reports/{reportKey}/exports` | M15-Fnn-EXPORT của 18 báo cáo (F01 đến F09, F11 đến F19) | bộ lọc của lần Xem gần nhất | RPT-LIMIT, RPT-AUDIT, RPT-CALC, RPT-DENIED | không có TX nghiệp vụ; ghi nhật ký core trước khi tạo tệp | Chạy lại truy vấn với `ReadMark` mới, trả `.xlsx` trong cùng yêu cầu, không lưu tệp (BR-M15-013, BR-M15-014, LF-M15-02) |
| POST `/api/v1/hotels/{hotelId}/reports/{reportKey}/prints` | M15-Fnn-PRINT của 16 báo cáo (F01 đến F09 và F13 đến F19; F10, F11, F12 không có In) | bộ lọc của lần Xem gần nhất | RPT-LIMIT, RPT-AUDIT, RPT-CALC, RPT-DENIED | như trên | Trả mô hình bản in để trình duyệt mở bản xem trước in (BR-M15-014); trần 2,000 dòng |

Quy ước lật trang và mốc đọc (đề xuất; SRS chưa nêu cách mang mốc giữa các lần gọi, xem mục 8.3): lần Xem trả về `readMark` (mốc của lần đọc VW-05 đầu tiên, khi báo cáo dùng VW-05), hàng Tổng toàn kỳ, "Số liệu lúc" và ngày hệ thống D; điểm vào lật trang nhận `readMark` cùng bộ lọc, chỉ trả dòng của trang đó với đúng mốc đã nhận và không tính lại hàng Tổng (AC-M15-230 đến AC-M15-232); bấm Xem lại, Xuất hoặc In luôn lấy mốc mới (BR-M15-010). Máy chủ không lưu mốc hay tổng nào (BR-M15-004).

## 4. Khung nhìn đọc công bố và tiêu thụ (VW), sự kiện (EV), cổng (GATE), kiểm Đóng ngày (NA)

MOD-15 không công bố khung nhìn VW, không phát và không nhận sự kiện EV, không đăng ký cổng GATE và không đăng ký kiểm Đóng ngày NA nào (BR-M15-004; `06_tich-hop.md`). Phần này là danh sách khung nhìn MOD-15 TIÊU THỤ, cùng điều kiện sẵn sàng mà module chủ phải đáp ứng trước khi story tương ứng làm được. Nhận biết "sẵn sàng" bằng kiểm thử hợp đồng với bộ giả lập (story F00-24).

| Mã | Chủ | Dạng đọc và tham số MOD-15 dùng | Chức năng dùng | Điều kiện sẵn sàng ở module chủ (bản hợp đồng) |
|---|---|---|---|---|
| VW-01 | MOD-11 | Ngày hệ thống D theo `HotelId` | F01 đến F19 | Công bố sớm từ đợt 2 (`M11-F01`); khách sạn chưa có dòng thì MOD-15 báo "Khách sạn chưa có ngày hệ thống" |
| VW-02 | MOD-06 | Dạng bảng theo khách sạn và khoảng ngày: `TotalRooms`, `HeldRooms`, `FreeRooms`; một lần cho cả báo cáo | F01, F03, F07, F08, F10 | `FreeRooms` từ 0.4.43; chỉ phòng-đơn Booked và Checkin |
| VW-03 | MOD-06 | Dạng đếm nhóm (ngày, loại phòng, `RentalType`, `Status`) kèm chiều tuỳ chọn `PartnerGroupId`, `PartnerId` và tổng `GuestCount`; dạng đếm nhóm theo ngày nhận hoặc ngày trả; dạng danh sách lọc khoảng ngày giao, nhận, trả, `StatusDateSystem`, danh sách `ReservationId` hoặc `ReservationRoomId`, từ khoá | F01 đến F03, F06 đến F08, F10, F11, F13 đến F19 | Truy vấn logic nhiều trang (0.4.40); lọc khoảng ngày nhận và trả (0.4.35); đếm theo ngày nhận (0.4.40); `StatusDateSystem` và số khách dự kiến (0.4.46) |
| VW-04 | MOD-06 | Đơn: lọc danh sách 1 đến 100 `ReservationId`, khoảng ngày tạo, `Status` nhiều giá trị, chuỗi chứa | F05, F06, F11, F13, F15, F17, F18, F19 | `CreatedDate` 0.4.35; lọc `Status` và chuỗi 0.4.40 |
| VW-05 | MOD-08 | Bốn dạng: danh sách phân trang; tổng gom bảy chiều (`DateSystem`, `ServiceId`, `BindingCode`, `Nature`, `IsDiscountTrans`, `TaxRate`, `CreatedUser`); tổng gom theo `ReservationId` hoặc `UseReservationRoomId` (kèm `PaymentKind`); gom theo `ShiftId`; mọi dạng có `ReadMark` | F02 đến F04, F07 đến F13, F15, F17 đến F19 | Dạng tổng gom bảy chiều 0.4.40 (truy vấn logic 0.4.41); gom theo `ShiftId` có bộ lọc 0.4.45; `ReadMark` 0.4.41, giới hạn commit sau mốc 0.4.44; lọc `BindingCode` 0.4.43 |
| VW-06 | MOD-08 | `Balance` theo Folio; `Balance` theo đơn nhiều đơn một lần | F06, F19 | Không có `ReadMark` (OQ-M15-051) |
| VW-07 | MOD-02 | Khách sạn, khu vực, loại phòng, phòng, loại dịch vụ, dịch vụ, sản phẩm, kho, gán dịch vụ, `HousekeepingStatus`, tiêu đề in | F01 đến F19 | `Warehouse` từ 0.4.46 |
| VW-09 | MOD-03 | Nhóm (a) và (b) kèm `HotelId`; liệt kê đối tác kể cả Ngừng sử dụng có phân trang; tra theo `Id`; tra khách theo tối đa 100 mã, chỉ xin cột nhóm (b) | F05, F06, F11, F13 đến F15, F19 | Từ 0.4.40, 0.4.41, 0.4.44 (bên đọc nêu danh sách cột) |
| VW-10 | MOD-01 | Tên đơn vị tính; quốc tịch (`Name`, `IsDomestic`); hạng khách (`Name`, `IsHighlighted`) tra theo `Id` | F09, F14 | Tra theo `Id` trả cả bản ghi Ngừng sử dụng |
| VW-12 | MOD-09 | Hoá đơn lọc khoảng `LegalInvoiceDate`, `Status`, danh sách tối đa 100 mã đơn; tổng theo `TaxRateType`; bill nằm trong hoá đơn (`IsLocked`) | F11 | MOD-09 xong ký và phát hành; trước đó F11 chạy đợt 1 (BR-M15-154) |
| VW-13 | MOD-12 | Tồn tại ngày tra kèm Tình trạng và lọc Tình trạng; dạng tổng Nhập, Xuất, Điều chỉnh theo kỳ; dạng tồn theo từng kho; biến động; phiếu kiểm kê và dòng phiếu | F09, F12 | 0.4.40, 0.4.43, 0.4.46, 0.4.47 |
| VW-14 | MOD-11 | `NightAuditLog` (Close, Reopen, SetDate); `NightAuditAvailability`; cột kết quả kiểm và niêm phong của dòng Close | F01, F03, F07, F08, F10 | Cột kết quả kiểm và niêm phong từ 0.4.10 (dòng Close cũ có thể trống); `AvailableRooms` từ 0.4.1 |
| VW-15 | MOD-07 | Dạng đếm theo `Status`, `GuestKind`, `Deadline` nhỏ hơn thời điểm xem | F10 | 0.4.40 |
| VW-20 | MOD-08 | Công nợ còn lại, Dư chưa phân bổ, bốn thẻ tuổi nợ, phần còn nợ của từng giao dịch Receivable (`AsOfDate`, lọc tối đa 100 `ReservationId`), phiếu thu và phiếu đảo lọc khoảng `DateSystem` | F05, F08, F19 | Lọc phiếu theo `DateSystem` từ 0.4.47; lọc theo mã đơn 0.4.41 |
| VW-21 | MOD-06 | Khách theo phòng-đơn: lọc danh sách `ReservationId` hoặc `ReservationRoomId`, khoảng ngày giao và `Status` | F05 đến F07, F14 | 0.4.35, 0.4.43; giờ vào và giờ rời riêng của khách 0.4.41 |
| VW-22 | MOD-08 | Bill của đơn: lọc danh sách tối đa 100 `ReservationId`, `BalanceSign`, phân trang | F05, F06, F08, F11 | 0.4.40, 0.4.43; không trả nhóm cột `FolioPageInfo` cho MOD-15 |

Sự kiện: không phát, không nhận. Cổng GATE: không đăng ký, không kiểm. Kiểm Đóng ngày NA: không đăng ký; Night Audit chỉ hiển thị kết quả kiểm đã lưu ở dòng Close, không chạy lại, không gọi GATE-05 (BR-M15-108). CMD: không gọi. Khung nhìn chưa có người đọc ở giai đoạn 1 và MOD-15 không đọc: VW-11, VW-16, VW-17, VW-18 (OQ-M15-012 đã đóng).

Cổng sang core cần có (adapter): tập khách sạn được gán cho người dùng; ghi nhật ký thao tác cho Xuất và In; tên người dùng theo mã; danh sách người dùng cho ô Người ghi kèm nhãn "Đã khoá" (OQ-M15-046); mã hành động theo nút.

## 5. Màn hình và thành phần giao diện

Mọi màn dùng chung bộ khối dựng ở story F00-21, F00-22, F00-23: thanh bộ lọc (ô Khách sạn bắt buộc, ô ngày, nút Xem, nút Đặt lại bộ lọc), bảng kết quả (phân trang 20, 50, 100 mặc định 50, hàng Tổng toàn kỳ, tô nổi), dải cảnh báo, dòng "Số liệu lúc" kèm ngày hệ thống D, nút Xuất và In. Điều kiện chung của nút Xem: khoá khi chưa chọn khách sạn, khi khách sạn chưa có ngày hệ thống, hoặc đang chạy; bộ lọc sai báo lỗi ngay dưới ô khi bấm Xem (BR-M15-006). Nút Xuất và In khoá khi báo cáo chưa chạy hoặc đang lỗi. Khi đổi khách sạn, các ô lọc theo danh mục về trống và ô ngày về mặc định theo D của khách sạn mới (BR-M15-001).

| Chức năng | Màn hoặc hộp thoại | Thành phần chính | Điều kiện hiện và khoá nút | Ghi chú |
|---|---|---|---|---|
| M15-F01 | Màn Công suất phòng; hộp thoại chi tiết ngày | Ô Loại phòng chọn nhiều kèm Chọn tất cả và Bỏ tất cả; ô Cách xem; cột Số liệu nhãn Tạm tính; dòng chú thích đổi phòng (BR-M15-147) | VIEW_DETAIL chỉ ở cách Theo ngày, khoá khi Phòng bán bằng 0; ngày D nhãn Tạm tính | Công suất của hàng Tổng tính từ tổng, không trung bình các % (BR-M15-021) |
| M15-F02 | Màn ADR | Ô Cách xem Theo ngày hoặc Theo tháng; cột Doanh thu thuê giờ và Giảm giá toàn đơn (chỉ xem); cảnh báo thiếu gán `ROOM_DAY` | Nhãn Tạm tính ở dòng ngày D hoặc tháng chứa D | ADR "-" khi Phòng-đêm bán bằng 0 (BR-M15-027) |
| M15-F03 | Màn RevPAR | Như F02 kèm ba cột tham chiếu Phòng-đêm bán, Công suất, ADR | Như F02 | RevPAR tính trực tiếp từ các tổng, không nhân hai số đã làm tròn (BR-M15-034) |
| M15-F04 | Màn Doanh thu theo nhóm dịch vụ; hộp thoại chi tiết giao dịch | Ô Loại dịch vụ nhiều; Xem theo; ô Giảm giá toàn đơn (Tất cả, Chỉ khoản giảm, Trừ khoản giảm); hộp Chia theo ngày; bảng hai cấp; cột Doanh thu thuần, Phí dịch vụ, Thuế, Tổng cộng, Tỷ trọng; nhãn "Lệch [n] đồng" | VIEW_DETAIL khoá khi Tổng cộng bằng 0 và dòng không có giao dịch, và khi ô Giảm giá toàn đơn khác Tất cả (BR-M15-150) | Tổng cộng (`Total`) là số chính, ba khoản là cột phụ (BR-M15-037) |
| M15-F05 | Màn Sổ công nợ ba thẻ; hộp thoại chi tiết City Ledger và Tiền cọc | Thẻ Guest Ledger, Tiền cọc nhận trước, City Ledger; ô Tìm kiếm (thẻ 1 và 3), Loại số dư, Đối tác, Đến ngày (thẻ City Ledger); nút Mở Folio | Ô Tìm kiếm cần từ 2 ký tự; Mở Folio chỉ điều hướng sang MOD-08, không ghi gì (BR-M15-049) | Dư nợ và Dư có không bù trừ; Dư nợ chưa nhận phòng chỉ ghi chú (BR-M15-151, OQ-M15-044) |
| M15-F06 | Màn Khách đến và đi | Ô Ngày; thẻ Khách đến và Khách đi; ô Trạng thái nhiều; Loại phòng; Tìm kiếm; hộp Gom theo đơn; khối tổng hợp đầu bảng; nút Mở đơn | Dòng "Chưa đến", "Chờ trả phòng", Số dư Folio khác 0 hoặc Bill khác 0 được tô nổi (BR-M15-054, BR-M15-057) | Cột Buồng phòng chỉ ở thẻ Khách đến, dòng Chưa đến, khi Ngày bằng D (BR-M15-056) |
| M15-F07 | Màn Báo cáo nhanh cuối ngày (một trang) | Ô Ngày kinh doanh; khối Công suất, ADR và RevPAR, Doanh thu, Khách đến và đi, bảng Top 5 | Nhãn Đã chốt, Tạm tính hoặc Chưa có số chốt | Bố cục để In vừa một trang giấy khổ dọc; Xuất một trang tính (BR-M15-065) |
| M15-F08 | Màn Night Audit tám khối | Ô Ngày kinh doanh là danh sách ngày Close; khối đầu báo cáo, (a) đến (h); bảng giao dịch phân trang | Khách sạn chưa có dòng Close nào thì hiện thông báo thay cho báo cáo (BR-M15-066) | Bản In không gồm bảng giao dịch; Xuất mỗi khối một trang tính, bảng giao dịch ở trang riêng (BR-M15-153) |
| M15-F09 | Màn Tồn kho; hộp thoại biến động | Ô Kho nhiều (tối đa 100), Tìm kiếm, hộp Chỉ hiện sản phẩm có cảnh báo; cột Kho chỉ khi có chọn kho | VIEW_DETAIL khoá khi sản phẩm không có biến động trong khoảng | Không có hàng Tổng (BR-M15-077); cột Cảnh báo có chú thích tập kho (BR-M15-076) |
| M15-F10 | Dashboard | Ô Ngày xem; nút Làm mới; bốn thẻ (Tỷ lệ lấp đầy, ADR, RevPAR, Số phòng trống ngày mai); thẻ Khai báo quá hạn; bảng phòng trống ngày mai theo loại phòng | Chỉ VIEW, không Xuất hay In; Làm mới khoá khi chưa chọn khách sạn hoặc chưa có ngày hệ thống | Xem chi tiết chỉ điều hướng sang báo cáo hoặc MOD-07, không ghi (BR-M15-085, AC-M15-104) |
| M15-F11 | Màn Đối chiếu doanh thu và hoá đơn | Bảng nhóm thuế suất năm dòng (0%, 5%, 8%, 10%, Khác); bảng Bill chưa có hoá đơn; chỉ Xuất | Đợt 1: phía hoá đơn và ba cột Chênh lệch hiện "-" kèm "Hoá đơn chưa phát hành được ở bản này" (BR-M15-154) | Không có nút In |
| M15-F12 | Màn Báo cáo kiểm soát nội bộ | Ô Xem theo (Theo người, Theo tháng, Theo người và tháng); phần Đền bù và điều chỉnh; phần Điều chỉnh kiểm kê | Chỉ Xuất, không In | Hai phần phân trang riêng (BR-M15-105) |
| M15-F13 | Màn Doanh thu và số đêm theo nhóm nguồn khách và đối tác | Ô Xem theo; ô Nhóm nguồn khách nhiều kèm mục "Chưa xếp nhóm"; ô Đối tác nhiều; bảng hai cấp khi theo đối tác | Đổi khách sạn thì ô Đối tác về trống (INV-37) | Hàng Tổng bằng tổng cả kỳ, không chỉ trang đang xem |
| M15-F14 | Màn Khách theo quốc tịch và hạng khách | Ô Xem theo; khối tổng hợp đầu bảng; dòng "Đã ẩn danh hoá"; cột Trong nước, Nổi bật | Không liệt kê khách | Không hiện số giấy tờ (BR-M15-012) |
| M15-F15 | Màn Tỷ lệ huỷ và NoShow | Ô Xem theo; ô Tính theo (Ngày nhận, Ngày đặt); ô Loại phòng; cột Phí huỷ ghi trong kỳ; dòng "Tính theo: ..." | "-" khi Phòng-đơn đã đặt bằng 0 | Tỷ lệ của hàng Tổng tính từ tổng (BR-M15-123) |
| M15-F16 | Màn Số đêm lưu trú trung bình và số khách | Ô Loại phòng nhiều; dòng "Phòng-đơn thuê giờ không tính" dưới bảng | "-" khi Số phòng-đơn bằng 0 | Hai số trung bình hai chữ số thập phân |
| M15-F17 | Màn Danh sách dịch vụ sử dụng | Ô Loại dịch vụ, Dịch vụ, Mã đơn hoặc số phòng, Người ghi (nhiều); hộp Gồm giao dịch đã huỷ và dòng đảo dấu; dòng con của giao dịch bán theo sản phẩm; cột Giá đã gồm thuế phí | Ô Dịch vụ về trống khi đổi ô Loại dịch vụ (BR-M15-130) | Cột Ghi chú theo OQ-M15-043 |
| M15-F18 | Màn Báo cáo thanh toán của khách | Ô Hình thức thanh toán, Loại, Ca (nhập mã), hộp Chỉ giao dịch không gắn ca, Mã đơn hoặc số phòng, hộp Gồm giao dịch đã huỷ; bảng giao dịch; bảng tổng theo hình thức; bảng tiền mặt theo ca | Ô Ca khoá khi hộp Chỉ giao dịch không gắn ca bật (BR-M15-135) | Ba bảng cùng bộ lọc; Số tiền theo quy ước dấu của BR-M15-008 |
| M15-F19 | Màn Báo cáo theo đơn; hộp thoại chi tiết đơn | Ô Tính theo (Ngày trả, Ngày nhận, Ngày ghi giao dịch), Trạng thái đơn, Đối tác nhiều, Số phòng; tiêu đề cột tiền "Luỹ kế đến [Số liệu lúc]" | VIEW_DETAIL khoá khi đơn không có giao dịch | Chú thích khoảng ngày chỉ dùng để chọn đơn (BR-M15-143) |

## 6. Danh sách story

Quy ước. Mã story `ST-M15-Fnn-kk` bám chức năng `M15-Fnn`; riêng `F00` là khối nền chung của module (quy tắc BR-M15-001 đến BR-M15-016 và ba luồng LF-M15-01 đến LF-M15-03), không phải một chức năng của SRS. Trong cột Phụ thuộc viết tắt `F00-03` là `ST-M15-F00-03`. Vì MOD-15 chỉ đọc nên các loại story được hiểu như sau: "dữ liệu" là cổng đọc VW, mã hành động hoặc ràng buộc; "lệnh" là việc duy nhất có tác dụng phụ, tức Xuất và In kèm nhật ký core; "khung nhìn" là truy vấn tính và điểm vào API chỉ đọc; "giao diện" là Angular; "sự kiện" không có; "kiểm thử" là kiểm thử theo dải AC. Cỡ tương đối: S nửa ngày đến một ngày, M một đến hai ngày, L hai đến bốn ngày; không có story XL. Dải AC ghi ở story kiểm thử cuối mỗi chức năng; các story khác chỉ ghi AC then chốt.

### 6.0 Nhóm story theo nguồn dữ liệu

Việc chia nhóm theo nguồn dữ liệu quyết định thứ tự làm (mục 9): làm xong bộ đọc của một nhóm thì mọi báo cáo dùng nhóm đó chỉ còn là ghép cột và giao diện.

| Nhóm | Khung nhìn đọc | Chức năng dùng | Story nền | Ghi chú |
|---|---|---|---|---|
| G1 Phòng-đêm | VW-01, VW-02, VW-03 (đếm nhóm), VW-14 | F01, F02, F03, F07, F08, F10 (và số đêm của F13) | F00-14, F00-15 | Khả dụng chốt lúc đóng ngày hoặc tính trực tiếp; Phòng bán đếm từ VW-03, không dùng `HeldRooms` |
| G2 Doanh thu tổng gom | VW-05 dạng tổng gom bảy chiều, theo `ReservationId`, theo `UseReservationRoomId` | F02, F03, F04, F07, F08, F10, F11, F12 (mẫu số), F13, F15, F19 | F00-16, F00-17 | Mọi tổng là `Total`; không tính lại thuế phí; đọc mọi trang rồi cộng dồn |
| G3 Danh sách giao dịch | VW-05 dạng danh sách phân trang, dạng gom theo `ShiftId` | F04 và F19 (chi tiết), F08 (bảng giao dịch), F09 (giao dịch liên kết), F12 (đền bù, điều chỉnh), F17, F18 | F00-04, F00-08, F00-29 | Nhạy cảm nhất với `ReadMark` và hàng Tổng đọc mọi trang |
| G4 Công nợ và bill | VW-22, VW-20, VW-06, VW-04 | F05, F06 (cột phụ), F08 (khối e, f), F11 (bill), F19 (công nợ đối tác) | F00-28, F00-13 | Tính theo bill (DC-15), không theo Folio |
| G5 Đặt phòng và khách | VW-03 (danh sách), VW-04, VW-21, VW-09, VW-10 | F06, F13, F14, F15, F16 và phần làm giàu của F17, F18, F19 | F00-27, F00-29, F00-12 | Khách của báo cáo là khách của khách sạn đang xem (D75, INV-37) |
| G6 Kho | VW-13, VW-07 (`Product`, `Warehouse`), VW-10 | F09, F12 (điều chỉnh kiểm kê) | F00-03 | Tồn là số tính ra, không tự cộng lại dòng thô (BR-M15-005) |
| G7 Hoá đơn và khai báo | VW-12, VW-15 | F11 (phía hoá đơn), F10 (thẻ Khai báo quá hạn) | không có | Phụ thuộc MOD-09 và MOD-07 xong; F11 phía hoá đơn làm ở đợt nâng cấp D87 |
| G8 Nhật ký đóng ngày | VW-14 | F07 (ngày mặc định), F08 (khối g, h), F01, F03, F10 | F00-14 | Dòng Close có `Id` lớn nhất của ngày; bỏ dòng SetDate |

### 6.1 F00 Nền chung của module

| Mã story | Tiêu đề | Loại | Phụ thuộc | Cỡ | Quy tắc và AC liên quan | Ghi chú rủi ro |
|---|---|---|---|---|---|---|
| ST-M15-F00-01 | Khung module Reporting: cổng đọc cho từng VW và cho core (tập khách sạn, nhật ký thao tác, người dùng); cấm tham chiếu bảng nội bộ module khác | dữ liệu | MOD-01 đến MOD-12 (VW đã công bố), core | M | BR-M15-004, BR-M15-005; AC-M15-006, AC-M15-007 | Đặt quy tắc kiểm kiến trúc (không tham chiếu bảng ngoài) ngay từ đầu để AC-M15-007 tự đạt |
| ST-M15-F00-02 | Đăng ký 58 mã hành động với core, 26 mã mới mặc định deny | dữ liệu | F00-01 | S | BR-M15-016; AC-M15-020; `04_phu-luc-ma-hanh-dong.md` | Đối chiếu danh sách mã với phụ lục bằng một kiểm thử tự động |
| ST-M15-F00-03 | Bộ đọc nhiều trang "một truy vấn logic": đọc mọi trang theo thứ tự cố định, cộng dồn vào bộ đếm rồi bỏ trang, dừng khi một trang lỗi | khung nhìn | F00-01 | L | BR-M15-007, BR-M15-011; AC-M15-181, AC-M15-182 | Không sót, không đếm trùng giữa hai trang; không giữ dòng nhóm sau khi cộng; hàng Tổng toàn kỳ, không chỉ trang xem |
| ST-M15-F00-04 | Mốc đọc nhất quán của lần Xem: lần đọc VW-05 đầu không truyền `ReadMark` và nhận mốc, các lần sau truyền lại; ghi "Số liệu lúc" | khung nhìn | F00-03 | M | BR-M15-010 (a1, c); AC-M15-014, AC-M15-187 | Mốc không lưu ở máy chủ; mỗi lần Xem và mỗi lần chạy lại của Xuất hoặc In lấy mốc mới; mốc sai thì báo như truy vấn lỗi |
| ST-M15-F00-05 | Tách kỳ chứa ngày D và đọc lặp phần ngày D (tối đa 5 lượt, so số dòng và từng tổng tiền, nhận khi hai lượt liên tiếp giống nhau) | khung nhìn | F00-04 | L | BR-M15-010 (a2), BR-M15-011; OQ-M15-056; AC-M15-238 | Rủi ro cao nhất của module: giao dịch cấp `Id` trước mốc nhưng commit sau; hết 5 lượt phải báo lỗi, không hiện số; tách dạng gom theo `ShiftId` thêm `DateSystem` vào khoá nhóm |
| ST-M15-F00-06 | Cổng chặn truy cập chéo khách sạn: đối chiếu `HotelId` yêu cầu với tập được gán và `HotelId` của mọi mã bản ghi mang trong yêu cầu | khung nhìn | F00-01 | M | BR-M15-001 đến BR-M15-003; AC-M15-001 đến AC-M15-005, AC-M15-183, AC-M15-184, AC-M15-186, AC-M15-188 | Hai nhánh lỗi khác nhau (403 và 404); mã sai làm hỏng cả yêu cầu, không bỏ riêng mã sai để chạy tiếp; ngoài luồng phẳng phải kiểm lại tập gán ở mỗi yêu cầu |
| ST-M15-F00-07 | Kiểm tham số máy chủ dùng chung: thứ tự báo lỗi ngày, trần 366 ngày, miền giá trị chọn một, cỡ trang, chuẩn hoá ô chuỗi | khung nhìn | F00-06 | M | BR-M15-006, BR-M15-007; AC-M15-008 đến AC-M15-011, AC-M15-184, AC-M15-185 | Gọi thẳng API vẫn bị chặn với đúng thông điệp; chuỗi cắt khoảng trắng, so khớp không phân biệt hoa thường và dấu |
| ST-M15-F00-08 | Khung kết quả bảng: phân trang, sắp xếp, tổng số dòng khớp bộ lọc và hàng Tổng toàn kỳ ở máy chủ | khung nhìn | F00-03 | S | BR-M15-007; DC-14; AC-M15-011, AC-M15-092 | Hàng Tổng không được lấy từ trang đang xem |
| ST-M15-F00-09 | Phong bì lỗi và khung phép kiểm chéo: loại (a) cộng sai thì báo "Lỗi tính báo cáo, vui lòng thử lại." và không hiện số; loại (b) ghi nhật ký máy chủ; hết hạn 60 giây | khung nhìn | F00-03 | M | BR-M15-011; AC-M15-015, AC-M15-189 | Thông điệp riêng của VW (mốc sai, danh sách rỗng, quá 100 mã) không chuyển cho người dùng và là lỗi chương trình |
| ST-M15-F00-10 | Thư viện định dạng và làm tròn dùng chung máy chủ và giao diện: VND nguyên, dấu phân cách, "-" khi mẫu số 0, nửa lên, phần trăm một chữ số thập phân | khung nhìn | không có | M | BR-M15-008, BR-M15-009; AC-M15-012, AC-M15-013 | Làm tròn nửa lên chỉ ở bước hiển thị và chỉ từ tổng chưa làm tròn; mặc định của .NET là làm tròn chẵn nên phải chọn kiểu làm tròn tường minh; số âm chưa rõ (mục 8) |
| ST-M15-F00-11 | Quy ước dấu tiền thanh toán theo ba loại cột và bảng nhãn Loại giao dịch từ `Page` và `ReferentType` | khung nhìn | F00-10 | S | BR-M15-008 (1) đến (3), BR-M15-131; OQ-M15-052 | Cùng một giao dịch phải cùng dấu ở F08, F18, F19 |
| ST-M15-F00-12 | Tra tên theo `Id` có cả bản ghi Ngừng sử dụng (phòng, loại phòng, dịch vụ, loại dịch vụ, đối tác, kho, đơn vị, người dùng core) với bộ đệm trong một yêu cầu | khung nhìn | F00-01 | M | BR-M15-015; AC-M15-019, AC-M15-128 | Ô lọc liệt kê cả bản ghi Ngừng sử dụng kèm nhãn và về trống khi đổi khách sạn |
| ST-M15-F00-13 | Đọc theo lô mã đơn: chia lô tối đa 100, bỏ qua lô rỗng, không bao giờ gửi quá 100 | khung nhìn | F00-03 | S | BR-M15-159, BR-M15-011 | Dùng lại ở F05, F06, F11, F13, F15, F17, F18, F19 |
| ST-M15-F00-14 | Dịch vụ Phòng khả dụng theo (đêm, loại phòng): số chốt VW-14 cho ngày đã đóng có dòng lưu, ngược lại `TotalRooms` của VW-02; nhãn Đã chốt, Tạm tính, Chưa có số chốt | khung nhìn | F00-03 | L | BR-M15-017, BR-M15-018, BR-M15-032, BR-M15-060, BR-M15-061; AC-M15-021, AC-M15-088, AC-M15-090, AC-M15-102 | Ngày đã mở lại và chưa đóng lại, ngày bị bỏ qua khi sửa ngày hệ thống, dòng Close cũ chưa có `NightAuditAvailability`; loại phòng không có dòng lưu thì tính 0 |
| ST-M15-F00-15 | Dịch vụ Phòng-đêm bán từ VW-03 dạng đếm nhóm (thuê ngày, Checkin hoặc Checkout) và Đã đặt chưa đến (Booked) | khung nhìn | F00-03 | M | BR-M15-019, BR-M15-020, BR-M15-022, BR-M15-026; AC-M15-022, AC-M15-023, AC-M15-181 | Thuê giờ không vào; phòng-đơn Checkin sắp trả không tính đêm D; ngày nhận bằng ngày trả không vào đêm nào; OQ-M15-055 |
| ST-M15-F00-16 | Bộ cộng doanh thu từ VW-05 dạng tổng gom bảy chiều: lọc Revenue, phân tiền phòng theo `BindingCode` đã chép, tách `IsDiscountTrans`, cộng `Total`, `TotalFirstTax`, `TotalService`, `TotalTax` | khung nhìn | F00-03, F00-04, F00-05 | L | BR-M15-007, BR-M15-009, BR-M15-025, BR-M15-036; AC-M15-013, AC-M15-182 | 9,150 dòng nhóm là 92 trang; không lọc theo `Page` (cặp huỷ tự triệt tiêu); không dùng cấu hình `HotelServiceBinding` hiện tại để phân loại |
| ST-M15-F00-17 | Phát hiện dòng lệch dữ liệu gốc (`Total` khác tổng ba khoản): nhãn "Lệch [n] đồng", dải cảnh báo tối đa 20 dòng, có trong Xuất và In | khung nhìn | F00-09, F00-16 | M | BR-M15-011 (b), BR-M15-037; OQ-M15-053; AC-M15-193, AC-M15-236 | Không chặn báo cáo; hàng Tổng lệch so với tổng các dòng mới là lỗi |
| ST-M15-F00-18 | Dịch vụ Xuất `.xlsx`: chạy lại truy vấn với mốc mới, kiểm trần 50,000 dòng, ghi nhật ký core trước khi tạo tệp, tiêu đề khách sạn và bộ lọc | lệnh | F00-09, core | L | BR-M15-013, BR-M15-014; LF-M15-02; AC-M15-017, AC-M15-018, AC-M15-093, AC-M15-094 | Không ghi được nhật ký thì không tạo tệp; vượt trần thì không ghi nhật ký; thư viện tạo `.xlsx` do nhóm chọn [CẦN XÁC NHẬN] |
| ST-M15-F00-19 | Dịch vụ In: mô hình bản in cho bản xem trước của trình duyệt, trần 2,000 dòng, ghi nhật ký trước | lệnh | F00-18 | M | BR-M15-013, BR-M15-014; AC-M15-093, AC-M15-094 | F10, F11, F12 không có In; bản In của F08 không gồm bảng giao dịch |
| ST-M15-F00-20 | Khung hộp thoại chi tiết (LF-M15-03): yêu cầu chi tiết mang `HotelId` và khoá dòng, đối chiếu như LF-M15-01 bước 4, phân trang | khung nhìn | F00-06, F00-08 | S | BR-M15-003; LF-M15-03; AC-M15-005 | Mã bản ghi của khách sạn khác coi như không tìm thấy |
| ST-M15-F00-21 | Angular: thanh bộ lọc dùng chung (ô Khách sạn bắt buộc, ô ngày, Xem, Đặt lại) và nhớ khách sạn đã chọn trong phiên | giao diện | F00-06, F00-07 | M | BR-M15-001, BR-M15-002, BR-M15-006; AC-M15-001, AC-M15-002, AC-M15-008 đến AC-M15-010, AC-M15-186 | Khi đổi khách sạn: ô lọc theo danh mục về trống, ô ngày về mặc định theo D của khách sạn mới; mã đã nhớ mà không còn trong tập được gán thì bỏ |
| ST-M15-F00-22 | Angular: bảng kết quả dùng chung (phân trang 20, 50, 100; hàng Tổng; tô nổi; dải cảnh báo; nhãn Tạm tính; "Số liệu lúc") và nút Xuất, In | giao diện | F00-08, F00-17, F00-10 | L | BR-M15-007, BR-M15-008, BR-M15-011, BR-M15-014; AC-M15-011, AC-M15-012, AC-M15-092 | Hai nút khoá khi chưa chạy hoặc đang lỗi; không hiện số một phần khi lỗi |
| ST-M15-F00-23 | Angular: hộp thoại chi tiết dùng chung và điều hướng chéo (Mở Folio, Mở đơn, mở báo cáo từ Dashboard) | giao diện | F00-20 | S | LF-M15-03; BR-M15-049, BR-M15-085 | Điều hướng không ghi gì; quyền xem do module đích kiểm |
| ST-M15-F00-24 | Bộ giả lập các VW và kiểm thử hợp đồng: đếm trang đã đọc, giữ mốc, chen giao dịch giữa hai lần đọc, giả lập lỗi | kiểm thử | F00-03 | L | AC-M15-014, AC-M15-181, AC-M15-182, AC-M15-187, AC-M15-238 | Dùng cho mọi story kiểm thử; là cách kiểm "sẵn sàng" của module chủ trước khi ghép thật |
| ST-M15-F00-25 | Bộ kiểm thử chung: cô lập khách sạn, không ghi dữ liệu, nhất quán đọc, lỗi không hiện số, Xuất và In, mã hành động | kiểm thử | F00-01 đến F00-23 | M | AC-M15-001 đến AC-M15-020, AC-M15-092 đến AC-M15-095, AC-M15-182 đến AC-M15-189, AC-M15-225 | AC-M15-006 đối chiếu số bản ghi trước và sau khi Xem, Xuất, In |
| ST-M15-F00-26 | Phép đo hiệu năng 366 ngày và điểm đặt bảng đệm EP-06 (chưa làm bảng đệm) | kiểm thử | F00-16, F04-01 | M | BR-M15-004; OQ-M15-021; AC-M15-095, AC-M15-182 | 300 phòng, 120,000 giao dịch, đo ba lần liên tiếp; chỉ khi vượt 10 giây cả ba lần mới mở việc thêm bảng đệm dựng lại được |
| ST-M15-F00-27 | Dịch vụ tên khách theo phòng-đơn: VW-21 và VW-09 (chỉ cột nhóm (b)), tối đa ba tên rồi "và N khách khác", khách ẩn danh hoá hiện đúng giá trị ẩn danh | khung nhìn | F00-12, F00-13 | M | BR-M15-012, BR-M15-055, BR-M15-160; AC-M15-016, AC-M15-225 | Không xin nhóm (c); không đọc VW-18; không số giấy tờ, không `FolioPageInfo` |
| ST-M15-F00-28 | Dịch vụ bill của đơn: VW-22 theo lô mã đơn với `BalanceSign`, giữ bill còn dư, tách Dư nợ và Dư có | khung nhìn | F00-13 | M | BR-M15-044, BR-M15-087; DC-15; AC-M15-045, AC-M15-046 | Bill khác 0 hiện đủ cả khi `Balance` của Folio bằng 0; không có dòng trang 100 |
| ST-M15-F00-29 | Dịch vụ ngữ cảnh đơn: VW-04, VW-03, VW-07 theo lô mã đơn để lấy `BookingReference`, người đặt, đối tác, số phòng, ngày nhận, ngày trả, khách đại diện | khung nhìn | F00-12, F00-13 | M | BR-M15-132, BR-M15-134, BR-M15-137, BR-M15-142, BR-M15-159 | Mỗi trang kết quả chỉ một lô cho mỗi khung nhìn; số phòng lấy từ `RoomId` đã chép vào giao dịch, không đổi khi phòng-đơn đổi phòng |

### 6.2 M15-F01 Công suất phòng

| Mã story | Tiêu đề | Loại | Phụ thuộc | Cỡ | Quy tắc và AC liên quan | Ghi chú rủi ro |
|---|---|---|---|---|---|---|
| ST-M15-F01-01 | Truy vấn công suất Theo ngày: Phòng khả dụng, Phòng bán, Đã đặt chưa đến, Phòng chưa bán, Công suất, nhãn Tạm tính cho đêm D | khung nhìn | F00-14, F00-15 | M | BR-M15-017 đến BR-M15-022; AC-M15-021 đến AC-M15-024 | Công suất hàng Tổng từ tổng: 11 chia 18 là 61.1, không phải trung bình 62.5 (AC-M15-024) |
| ST-M15-F01-02 | Cách xem Theo loại phòng, chú thích phòng-đơn đã đổi sang loại khác, hàng Tổng | khung nhìn | F01-01 | S | BR-M15-022, BR-M15-147; AC-M15-027, AC-M15-217 | Phòng-đơn đổi phòng tính theo loại phòng hiện tại nên công suất một loại có thể vượt 100 và không cắt (OQ-M15-045) |
| ST-M15-F01-03 | Điểm vào VIEW công suất: ghép hai cách xem, kiểm `toDate` không lớn hơn D với thông điệp riêng, mặc định D trừ 6 ngày | khung nhìn | F01-02, F00-07 | S | BR-M15-017; AC-M15-025, AC-M15-026 | Phòng khả dụng bằng 0 hiện "-", không hiện 0 hay 100 |
| ST-M15-F01-04 | Hộp thoại chi tiết phòng-đơn đã bán trong đêm (VIEW_DETAIL) | khung nhìn | F01-01, F00-20 | M | BR-M15-023; AC-M15-028 | Số dòng bằng đúng Phòng bán; loại phòng-đơn có ngày nhận bằng ngày trả |
| ST-M15-F01-05 | Màn Angular Công suất: bộ lọc, hai cách xem, chọn tất cả loại phòng, nhãn Tạm tính | giao diện | F00-21, F00-22, F01-03 | M | BR-M15-017, BR-M15-022; AC-M15-025 | Nút chi tiết chỉ ở cách Theo ngày |
| ST-M15-F01-06 | Xuất và In công suất | lệnh | F00-18, F00-19, F01-03 | S | BR-M15-013, BR-M15-014; AC-M15-017, AC-M15-018 | Chú thích Tạm tính và đổi phòng phải có trong tệp và bản in |
| ST-M15-F01-07 | Kiểm thử F01 theo dải AC, gồm quy mô 366 ngày | kiểm thử | F01-01 đến F01-06 | M | AC-M15-021 đến AC-M15-028, AC-M15-088, AC-M15-090, AC-M15-091, AC-M15-181, AC-M15-217 | AC-M15-091: 300 phòng, 366 ngày, 40,000 phòng-đơn, VW-02 đọc một lần |

### 6.3 M15-F02 ADR

| Mã story | Tiêu đề | Loại | Phụ thuộc | Cỡ | Quy tắc và AC liên quan | Ghi chú rủi ro |
|---|---|---|---|---|---|---|
| ST-M15-F02-01 | Doanh thu phòng theo ngày hoặc tháng (`ROOM_DAY`, `EAL_IN`, `EAL_OUT`), thuê giờ ở cột riêng, giảm giá toàn đơn ở cột phụ | khung nhìn | F00-16 | M | BR-M15-024, BR-M15-025, BR-M15-028, BR-M15-148; AC-M15-029, AC-M15-030, AC-M15-087 | Ví dụ AC-M15-030: 2,600,000 chia 5 phòng-đêm là 520,000, thuê giờ 200,000 không vào ADR |
| ST-M15-F02-02 | Phòng-đêm bán theo kỳ và ADR; hàng Tổng bằng tổng doanh thu chia tổng phòng-đêm | khung nhìn | F00-15, F02-01 | S | BR-M15-026, BR-M15-027; AC-M15-031 đến AC-M15-033 | ADR "-" khi Phòng-đêm bán bằng 0; không trung bình các ADR |
| ST-M15-F02-03 | Cảnh báo "Khách sạn chưa cấu hình dịch vụ tiền phòng theo ngày" khi kỳ không có giao dịch `ROOM_DAY` và khách sạn chưa gán | khung nhìn | F02-01 | S | BR-M15-029; AC-M15-254 | Có giao dịch `ROOM_DAY` thì tính bình thường dù cấu hình gán đã đổi; ngày đã đóng thiếu gán vẫn hiện Phòng bán (AC-M15-254) |
| ST-M15-F02-04 | Điểm vào VIEW ADR: Theo ngày và Theo tháng (tháng chỉ một phần cộng đúng phần ngày được chọn), nhãn Tạm tính | khung nhìn | F02-02, F02-03 | S | BR-M15-024; AC-M15-029 | Tháng chứa D mang nhãn Tạm tính |
| ST-M15-F02-05 | Màn Angular ADR | giao diện | F00-21, F00-22, F02-04 | S | BR-M15-024 đến BR-M15-029 | Dùng chung thành phần Theo ngày hoặc Theo tháng với F03 |
| ST-M15-F02-06 | Xuất và In ADR | lệnh | F00-18, F00-19 | S | BR-M15-013, BR-M15-014 | - |
| ST-M15-F02-07 | Kiểm thử F02 theo dải AC | kiểm thử | F02-01 đến F02-06 | S | AC-M15-029 đến AC-M15-033, AC-M15-087, AC-M15-105, AC-M15-157, AC-M15-190 | AC-M15-190: giảm giá toàn đơn âm 250,000 không trừ vào ADR 500,000 |

### 6.4 M15-F03 RevPAR

| Mã story | Tiêu đề | Loại | Phụ thuộc | Cỡ | Quy tắc và AC liên quan | Ghi chú rủi ro |
|---|---|---|---|---|---|---|
| ST-M15-F03-01 | Phòng-đêm khả dụng theo kỳ và RevPAR từ doanh thu phòng chia phòng-đêm khả dụng | khung nhìn | F00-14, F00-16 | M | BR-M15-030 đến BR-M15-033; AC-M15-034 | Ví dụ AC-M15-034: 10 phòng, 2 phòng khoá, doanh thu phòng 2,600,000 thì RevPAR 325,000 |
| ST-M15-F03-02 | Ba cột tham chiếu (Phòng-đêm bán, Công suất, ADR) và cột Giảm giá toàn đơn; RevPAR âm hiển thị số âm | khung nhìn | F03-01, F00-15 | S | BR-M15-034, BR-M15-149; AC-M15-035, AC-M15-191 | Tính từ tổng, không nhân hai số đã làm tròn |
| ST-M15-F03-03 | Điểm vào VIEW RevPAR (Theo ngày, Theo tháng) và cảnh báo thiếu gán `ROOM_DAY` | khung nhìn | F03-02 | S | BR-M15-030, BR-M15-031 | Điều chỉnh sau đóng ngày làm RevPAR của ngày ghi đổi, không đổi ngày cũ (BR-M15-149) |
| ST-M15-F03-04 | Màn Angular RevPAR, Xuất và In | giao diện | F00-21, F00-22, F00-18, F03-03 | M | BR-M15-030 đến BR-M15-034 | - |
| ST-M15-F03-05 | Kiểm thử F03 theo dải AC | kiểm thử | F03-01 đến F03-04 | S | AC-M15-034 đến AC-M15-036, AC-M15-158, AC-M15-191 | - |

### 6.5 M15-F04 Doanh thu theo nhóm dịch vụ

| Mã story | Tiêu đề | Loại | Phụ thuộc | Cỡ | Quy tắc và AC liên quan | Ghi chú rủi ro |
|---|---|---|---|---|---|---|
| ST-M15-F04-01 | Truy vấn doanh thu theo loại dịch vụ và theo dịch vụ (hai cấp; sắp Tổng cộng giảm dần rồi `Code`) từ VW-05 tổng gom | khung nhìn | F00-16, F00-12 | M | BR-M15-035 đến BR-M15-036, BR-M15-040; AC-M15-037 đến AC-M15-040 | Doanh thu theo `Nature` đã chép lúc ghi, không theo `Nature` hiện tại của dịch vụ |
| ST-M15-F04-02 | Ba khoản và Tổng cộng, số lượng có dấu, tỷ trọng, nhãn "Lệch [n] đồng" | khung nhìn | F00-17, F04-01 | M | BR-M15-037, BR-M15-039, BR-M15-041; AC-M15-013, AC-M15-042, AC-M15-193 | Ví dụ AC-M15-013: 384,999 doanh thu thuần, 19,250 phí dịch vụ, 32,340 thuế, 436,589 tổng cộng |
| ST-M15-F04-03 | Bộ lọc Chia theo ngày và ô Giảm giá toàn đơn (Tất cả, Chỉ khoản giảm, Trừ khoản giảm) | khung nhìn | F04-01 | S | BR-M15-035, BR-M15-150; AC-M15-044, AC-M15-192 | Ô này không đổi cách phân nhóm theo loại dịch vụ |
| ST-M15-F04-04 | Điểm vào VIEW và VIEW_DETAIL: hộp thoại giao dịch của một dòng, kể cả cặp huỷ; khoá chi tiết khi lọc giảm giá khác Tất cả | khung nhìn | F04-02, F04-03, F00-20 | M | BR-M15-038, BR-M15-042, BR-M15-150; AC-M15-039, AC-M15-043 | Tổng từng cột tiền của danh sách chi tiết bằng đúng số của dòng đã bấm |
| ST-M15-F04-05 | Màn Angular Doanh thu theo nhóm dịch vụ (bảng hai cấp, dải cảnh báo lệch) | giao diện | F00-21, F00-22, F04-04 | M | BR-M15-035 đến BR-M15-042 | - |
| ST-M15-F04-06 | Xuất và In doanh thu | lệnh | F00-18, F00-19 | S | BR-M15-013, BR-M15-014, BR-M15-011 | Dải cảnh báo lệch phải có trong tệp |
| ST-M15-F04-07 | Kiểm thử F04, gồm quy mô 366 ngày và đọc ngày D | kiểm thử | F04-01 đến F04-06 | M | AC-M15-037 đến AC-M15-044, AC-M15-182, AC-M15-184, AC-M15-192, AC-M15-193, AC-M15-238 | Chạy phép đo AC-M15-182 trên F04 (story F00-26) |

### 6.6 M15-F05 Sổ công nợ đang mở

| Mã story | Tiêu đề | Loại | Phụ thuộc | Cỡ | Quy tắc và AC liên quan | Ghi chú rủi ro |
|---|---|---|---|---|---|---|
| ST-M15-F05-01 | Guest Ledger: đơn Checkin, bill khác 0 theo VW-22, Dư nợ và Dư có, lọc Loại số dư, sắp theo giá trị tuyệt đối | khung nhìn | F00-28 | L | BR-M15-043 đến BR-M15-045; AC-M15-045, AC-M15-046, AC-M15-194, AC-M15-240 | Giữ mọi bill còn dư để sắp thứ tự, chưa có trần (OQ-M15-048); đơn Booked, Checkout, đơn mọi bill bằng 0 không hiện |
| ST-M15-F05-02 | Guest Ledger: tên khách, Folio và Trang, ngày nhận và ngày trả, tìm kiếm từ 2 ký tự | khung nhìn | F05-01, F00-27 | M | BR-M15-044, BR-M15-045; AC-M15-052 | Folio sổ quỹ chung hiện khoảng sớm nhất và muộn nhất của đơn |
| ST-M15-F05-03 | Thẻ Tiền cọc nhận trước: đơn Booked, bill âm là cọc, bill dương là Dư nợ chưa nhận phòng | khung nhìn | F00-28 | M | BR-M15-087, BR-M15-151; AC-M15-096, AC-M15-196 | Dư nợ chưa nhận phòng chỉ để xem, không bù với cọc (OQ-M15-044) |
| ST-M15-F05-04 | City Ledger: công nợ còn lại, bốn thẻ tuổi nợ, Dư chưa phân bổ, số đơn, ngày công nợ cũ nhất và gần nhất theo `AsOfDate` | khung nhìn | F00-12, F00-13 | L | BR-M15-046 đến BR-M15-048; AC-M15-047 đến AC-M15-049, AC-M15-097, AC-M15-098, AC-M15-120 | Đối tác Khách lẻ không hiện dòng; tuổi nợ tính tới `AsOfDate`, ranh giới 30 và 31, 60 và 61, 90 và 91 ngày; Ví dụ AC-M15-047: 3,500,000 tuổi 0 đến 30 ngày |
| ST-M15-F05-05 | Hộp thoại chi tiết City Ledger (đơn có phần còn nợ) và chi tiết Tiền cọc (bill có cọc) | khung nhìn | F05-03, F05-04, F00-20 | M | BR-M15-050, BR-M15-087; AC-M15-051, AC-M15-195, AC-M15-229 | Phần còn nợ đọc từ VW-20 lọc tối đa 100 `ReservationId` |
| ST-M15-F05-06 | Phép kiểm chéo từng dòng đối tác (bốn thẻ tuổi nợ cộng Dư chưa phân bổ) và hàng Tổng ba thẻ; điểm vào VIEW với `ledgerType` 0, 1, 2 | khung nhìn | F05-01 đến F05-05, F00-09 | M | BR-M15-011 (a), BR-M15-047; CR-02 | `ledgerType` 2 thêm ở cuối, không đổi số cũ |
| ST-M15-F05-07 | Màn Angular ba thẻ, nút Mở Folio, hộp thoại chi tiết | giao diện | F00-21, F00-22, F00-23, F05-06 | L | BR-M15-043 đến BR-M15-050; AC-M15-050 | Mở Folio chỉ điều hướng, đúng Folio và trang của dòng |
| ST-M15-F05-08 | Xuất và In theo thẻ đang xem | lệnh | F00-18, F00-19 | S | BR-M15-013, BR-M15-014 | - |
| ST-M15-F05-09 | Kiểm thử F05 theo dải AC, gồm cô lập hai khách sạn cùng tên khách và đối tác | kiểm thử | F05-01 đến F05-08 | M | AC-M15-045 đến AC-M15-052, AC-M15-096 đến AC-M15-098, AC-M15-120, AC-M15-127, AC-M15-128, AC-M15-194 đến AC-M15-196, AC-M15-229, AC-M15-240 | AC-M15-045: bốn dòng bill, Dư nợ 600,000 và Dư có 400,000 không bù trừ |

### 6.7 M15-F06 Danh sách khách đến và đi

| Mã story | Tiêu đề | Loại | Phụ thuộc | Cỡ | Quy tắc và AC liên quan | Ghi chú rủi ro |
|---|---|---|---|---|---|---|
| ST-M15-F06-01 | Thẻ Khách đến: VW-03 theo ngày nhận và Trạng thái, thứ tự, số đêm, nhãn trạng thái | khung nhìn | F00-27, F00-29 | M | BR-M15-051, BR-M15-052, BR-M15-054; AC-M15-053, AC-M15-054, AC-M15-056 | Cancel mặc định ẩn nhưng bật được; ngày chọn bất kỳ, kể cả đã qua và sắp tới |
| ST-M15-F06-02 | Thẻ Khách đi hai nhánh rời nhau: Checkout theo `StatusDateSystem`, Checkin theo ngày trả dự kiến | khung nhìn | F06-01 | M | BR-M15-053; AC-M15-055, AC-M15-246 | Rời sớm làm ngày trả đã bị cắt nên không dùng `CheckOutTime` cho Checkout (D92) |
| ST-M15-F06-03 | Cột phụ: Khách ở, Người đặt, Đối tác, Phòng "Chưa xếp", Buồng phòng và "Chờ khách cũ trả" | khung nhìn | F06-01, F06-02 | M | BR-M15-055, BR-M15-056; AC-M15-057, AC-M15-058, AC-M15-099, AC-M15-247 | Cột Buồng phòng chỉ ở thẻ Khách đến, dòng Chưa đến, khi Ngày bằng D; số khách dự kiến "dự kiến N" khi chưa gán khách |
| ST-M15-F06-04 | Cột Số dư Folio (VW-06) và Bill khác 0 (VW-22, `BalanceSign` `NonZero`) cho thẻ Khách đi | khung nhìn | F00-28 | M | BR-M15-057; AC-M15-059 | Lô rỗng thì không gọi; nhắc xử lý trước Check-out |
| ST-M15-F06-05 | Khối tổng hợp đầu bảng, Gom theo đơn, tìm kiếm hai nhánh (VW-04 tối đa 100 mã đơn) | khung nhìn | F06-03 | M | BR-M15-051, BR-M15-058, BR-M15-088; AC-M15-060, AC-M15-100, AC-M15-197 | Khối tổng hợp không theo ô Trạng thái; gom theo đơn ở máy chủ, đơn đoàn không chiếm CF-10 dòng liền nhau |
| ST-M15-F06-06 | Điểm vào VIEW và màn Angular hai thẻ, tô nổi dòng cần xử lý, nút Mở đơn | giao diện | F00-21, F00-22, F00-23, F06-05 | M | BR-M15-054, BR-M15-057 | Từ khoá từ 2 ký tự |
| ST-M15-F06-07 | Xuất và In theo thẻ đang xem | lệnh | F00-18, F00-19 | S | BR-M15-013, BR-M15-014 | - |
| ST-M15-F06-08 | Kiểm thử F06 theo dải AC | kiểm thử | F06-01 đến F06-07 | M | AC-M15-053 đến AC-M15-060, AC-M15-099, AC-M15-100, AC-M15-197, AC-M15-246, AC-M15-247 | - |

### 6.8 M15-F07 Báo cáo nhanh cuối ngày

| Mã story | Tiêu đề | Loại | Phụ thuộc | Cỡ | Quy tắc và AC liên quan | Ghi chú rủi ro |
|---|---|---|---|---|---|---|
| ST-M15-F07-01 | Ngày mặc định (liền trước D nếu có dòng Close) và nhãn Đã chốt, Tạm tính, Chưa có số chốt | khung nhìn | F00-14 | S | BR-M15-059, BR-M15-060; AC-M15-061, AC-M15-062 | Ngày bị bỏ qua khi sửa ngày hệ thống không có dòng Close |
| ST-M15-F07-02 | Công suất, ADR, RevPAR của ngày | khung nhìn | F00-14, F00-15, F00-16 | M | BR-M15-061; AC-M15-063, AC-M15-254 | Thiếu gán `ROOM_DAY` thì ADR và RevPAR hiện "-" kèm cảnh báo |
| ST-M15-F07-03 | Khối doanh thu: Tổng doanh thu, dòng phụ Doanh thu thuần, Phí dịch vụ, Thuế; Tiền phòng, Thuê giờ, Dịch vụ khác; phép kiểm cộng | khung nhìn | F00-16, F00-17 | M | BR-M15-062; AC-M15-064, AC-M15-236 | Ba số "trong đó" phải cộng bằng Tổng doanh thu, nếu không là lỗi (a); ba số phụ lệch chỉ là dải cảnh báo (b) |
| ST-M15-F07-04 | Phòng đến, Phòng đi, Khách đến, Khách đi (VW-03 đếm theo ngày nhận, danh sách lọc `StatusDateSystem`, VW-21) | khung nhìn | F00-27 | M | BR-M15-063; AC-M15-065, AC-M15-198 | Phòng đi theo `StatusDateSystem` của phòng-đơn Checkout |
| ST-M15-F07-05 | Top 5 dịch vụ theo tổng `Total`, loại `ROOM_DAY`, `ROOM_HOUR`, `EAL_IN`, `EAL_OUT`, `CANCEL_FEE` | khung nhìn | F00-16 | S | BR-M15-064; AC-M15-066, AC-M15-159, AC-M15-251 | Gộp theo `ServiceId`; ví dụ AC-M15-105: "Ăn sáng" gán mã khác vẫn vào Top 5 |
| ST-M15-F07-06 | Điểm vào VIEW và màn Angular một trang, bố cục In khổ dọc, Xuất một trang tính | giao diện | F00-21, F00-22, F07-01 đến F07-05 | M | BR-M15-065; AC-M15-067 | Một trang giấy khổ dọc là yêu cầu bố cục, kiểm bằng xem trước in |
| ST-M15-F07-07 | Kiểm thử F07 theo dải AC | kiểm thử | F07-01 đến F07-06 | M | AC-M15-061 đến AC-M15-067, AC-M15-159, AC-M15-198, AC-M15-234, AC-M15-236, AC-M15-251, AC-M15-254 | - |

### 6.9 M15-F08 Báo cáo Night Audit

| Mã story | Tiêu đề | Loại | Phụ thuộc | Cỡ | Quy tắc và AC liên quan | Ghi chú rủi ro |
|---|---|---|---|---|---|---|
| ST-M15-F08-01 | Danh sách ngày Close, đầu báo cáo (người đóng, thời điểm, ghi chú, số lần mở lại) và trạng thái ngày | khung nhìn | F00-12 | M | BR-M15-066 đến BR-M15-068; AC-M15-068, AC-M15-102 | Bỏ dòng SetDate; mỗi ngày chỉ một lần dù đóng nhiều lần (AC-M15-102) |
| ST-M15-F08-02 | Khối (a) công suất và (b) doanh thu theo loại dịch vụ của ngày | khung nhìn | F00-14, F00-15, F00-16 | M | BR-M15-070; AC-M15-069, AC-M15-072 | Tổng cộng là `Total`; ba khoản là cột phụ |
| ST-M15-F08-03 | Khối (c) thanh toán theo hình thức, (d) theo ca (gom theo `ShiftId`, `TotalPositive`, `TotalNegative`, `HasRealCash`), dòng Thu công nợ đối tác (VW-20 theo `DateSystem`) | khung nhìn | F00-04, F00-11 | L | BR-M15-008, BR-M15-070; AC-M15-070, AC-M15-227 | Ba quy ước dấu khác nhau trong cùng một báo cáo (OQ-M15-052); ca kéo qua nửa đêm chia theo ngày kinh doanh |
| ST-M15-F08-04 | Khối (e) Biến động công nợ (giữ dấu lưu) và (f) Tiền cọc nhận trước (nhãn "Tại thời điểm xem") | khung nhìn | F00-28 | M | BR-M15-070, BR-M15-089; AC-M15-101 | Khối (f) chỉ có ở ngày Close mới nhất, ngày khác hiện "-" |
| ST-M15-F08-05 | Khối (g) Kết quả kiểm: tách `CheckSummary` (năm trường tại bốn dấu hai chấm đầu), mức R, W, H, tên người dùng | khung nhìn | F00-12 | M | BR-M15-106, BR-M15-108; AC-M15-121, AC-M15-122, AC-M15-126 | Dòng Close cũ có cột trống thì hiện thông báo, không lỗi; không chạy lại kiểm |
| ST-M15-F08-06 | Khối (h) Niêm phong bốn số giữ dấu lưu và đối chiếu Khớp, Lệch, "-" | khung nhìn | F08-02, F08-03 | M | BR-M15-107; OQ-M15-026; AC-M15-123 đến AC-M15-125 | Số thanh toán trên báo cáo được đổi về dấu lưu trước khi so; chỉ hiển thị, không chặn |
| ST-M15-F08-07 | Bảng giao dịch của ngày (kể cả trang 100 và dòng đảo dấu) và nhãn Loại giao dịch | khung nhìn | F00-08, F00-11 | M | BR-M15-069, BR-M15-071, BR-M15-072; AC-M15-071, AC-M15-073, AC-M15-074, AC-M15-237 | Điều chỉnh sau đóng ngày nằm ở báo cáo của ngày ghi, không phải ngày đã đóng |
| ST-M15-F08-08 | Điểm vào VIEW ghép tám khối và màn Angular | giao diện | F00-21, F00-22, F08-01 đến F08-07 | L | BR-M15-066 đến BR-M15-072 | Khối không phân trang, bảng giao dịch phân trang |
| ST-M15-F08-09 | Xuất mỗi khối một trang tính, In không gồm bảng giao dịch | lệnh | F00-18, F00-19 | M | BR-M15-014, BR-M15-153; AC-M15-199 | Trần In 2,000 dòng không tính bảng giao dịch |
| ST-M15-F08-10 | Kiểm thử F08 theo dải AC | kiểm thử | F08-01 đến F08-09 | L | AC-M15-068 đến AC-M15-074, AC-M15-089, AC-M15-101, AC-M15-102, AC-M15-121 đến AC-M15-126, AC-M15-199, AC-M15-227, AC-M15-237, AC-M15-241, AC-M15-253 | Ví dụ AC-M15-123: niêm phong 12 giao dịch, doanh thu 3,465,000, tiền mặt âm 2,000,000, bốn dòng "Khớp" |

### 6.10 M15-F09 Tồn kho

| Mã story | Tiêu đề | Loại | Phụ thuộc | Cỡ | Quy tắc và AC liên quan | Ghi chú rủi ro |
|---|---|---|---|---|---|---|
| ST-M15-F09-01 | Tập sản phẩm cần xét (bật kho, hoặc tắt kho nhưng tồn khác 0 hay có biến động trong kỳ) và đơn vị tính | khung nhìn | F00-12 | M | BR-M15-075, BR-M15-077; AC-M15-077, AC-M15-079 | Cờ tắt không hồi tố |
| ST-M15-F09-02 | Tồn đầu kỳ và cuối kỳ (VW-13 tại ngày tra), Nhập, Xuất, Điều chỉnh từ dạng tổng; kiểm tồn cuối bằng đầu cộng nhập cộng điều chỉnh trừ xuất | khung nhìn | F00-03, F09-01 | M | BR-M15-073, BR-M15-074; AC-M15-076, AC-M15-228, AC-M15-242 | Xuất lưu số dương, Điều chỉnh có dấu (INV-09); sai phép kiểm là lỗi |
| ST-M15-F09-03 | Chế độ theo kho (tối đa 100 kho, cặp kho và sản phẩm có biến động), cột Cảnh báo theo tập kho đang xem, hộp Chỉ hiện sản phẩm có cảnh báo | khung nhìn | F09-02 | L | BR-M15-074, BR-M15-075, BR-M15-076; AC-M15-078, AC-M15-103, AC-M15-249 | Ngưỡng là của sản phẩm; ô Kho trống thì tồn là tổng các kho |
| ST-M15-F09-04 | Hộp thoại biến động của sản phẩm và cột Giao dịch liên kết (VW-05 lọc tối đa 100 mã dòng chi tiết, cùng `ReadMark`) | khung nhìn | F00-04, F00-20 | M | BR-M15-078; AC-M15-080 | Ghi chú biến động kho có thể chứa dữ liệu cá nhân (OQ-M15-043) |
| ST-M15-F09-05 | Điểm vào VIEW và màn Angular Tồn kho; không hàng Tổng | giao diện | F00-21, F00-22, F09-03, F09-04 | M | BR-M15-073, BR-M15-077; AC-M15-075, AC-M15-235 | Số lượng tối đa ba chữ số thập phân |
| ST-M15-F09-06 | Xuất và In tồn kho | lệnh | F00-18, F00-19 | S | BR-M15-013, BR-M15-014 | - |
| ST-M15-F09-07 | Kiểm thử F09 theo dải AC | kiểm thử | F09-01 đến F09-06 | M | AC-M15-075 đến AC-M15-080, AC-M15-103, AC-M15-228, AC-M15-235, AC-M15-242, AC-M15-249 | - |

### 6.11 M15-F10 Dashboard của quản lý khách sạn

| Mã story | Tiêu đề | Loại | Phụ thuộc | Cỡ | Quy tắc và AC liên quan | Ghi chú rủi ro |
|---|---|---|---|---|---|---|
| ST-M15-F10-01 | Thẻ Tỷ lệ lấp đầy, ADR, RevPAR của Ngày xem và Lũy kế tháng, nhãn Đã chốt hoặc Tạm tính | khung nhìn | F00-14, F00-15, F00-16 | M | BR-M15-079 đến BR-M15-082, BR-M15-084; AC-M15-081, AC-M15-082, AC-M15-084, AC-M15-160 | Lũy kế tháng cộng tử số chia cộng mẫu số, không trung bình |
| ST-M15-F10-02 | Quy tắc "chưa ghi tiền phòng" của ngày chưa đóng: ADR và RevPAR hiện "-" kèm giải thích | khung nhìn | F10-01 | S | BR-M15-152; AC-M15-200 | Chỉ khi Doanh thu phòng bằng 0 và Phòng bán lớn hơn 0 |
| ST-M15-F10-03 | Thẻ Số phòng trống ngày mai và bảng theo loại phòng (VW-02 `FreeRooms`, "Vượt N phòng") | khung nhìn | F00-03 | M | BR-M15-083; AC-M15-083 | Luôn tính cho đêm D+1, không phụ thuộc Ngày xem; khác ô Trống của sơ đồ phòng |
| ST-M15-F10-04 | Thẻ Khai báo quá hạn từ VW-15 (loại hồ sơ Đã khai báo, `IsObsolete`, `IsPersonalDataCleared`, Deadline trống hoặc chưa tới) | khung nhìn | MOD-07 (VW-15) | M | BR-M15-090; AC-M15-104 | Tính tại "Số liệu lúc" theo giờ UTC+7, không đổi theo Ngày xem; ví dụ AC-M15-104: tổng 16, Việt Nam 9, Nước ngoài 5, Chưa có khách 2 |
| ST-M15-F10-05 | Điểm vào VIEW Dashboard và màn Angular: bốn thẻ, thẻ khai báo, bảng ngày mai, nút Làm mới, điều hướng Xem chi tiết | giao diện | F00-21, F00-23, F10-01 đến F10-04 | M | BR-M15-079, BR-M15-085, BR-M15-086; AC-M15-085, AC-M15-086 | Giai đoạn 1 không tự nạp lại, không dự báo, không so cùng kỳ, không biểu đồ |
| ST-M15-F10-06 | Kiểm thử F10 theo dải AC | kiểm thử | F10-01 đến F10-05 | M | AC-M15-081 đến AC-M15-086, AC-M15-104, AC-M15-160, AC-M15-200, AC-M15-254 | AC-M15-254: dữ liệu cũ thiếu gán `ROOM_DAY` vẫn hiện Phòng bán |

### 6.12 M15-F11 Đối chiếu doanh thu và hoá đơn

Theo D87 và BR-M15-154, F11 làm hai đợt: đợt 1 chỉ có bảng Bill chưa có hoá đơn và phía sổ cái; đợt nâng cấp thêm phía hoá đơn khi MOD-09 có ký và phát hành. Story ghi "đợt nâng cấp" ở cột Ghi chú rủi ro.

| Mã story | Tiêu đề | Loại | Phụ thuộc | Cỡ | Quy tắc và AC liên quan | Ghi chú rủi ro |
|---|---|---|---|---|---|---|
| ST-M15-F11-01 | Phía sổ cái: VW-05 tổng gom theo `TaxRate` đã chép, năm nhóm 0%, 5%, 8%, 10%, Khác | khung nhìn | F00-16 | M | BR-M15-091, BR-M15-092, BR-M15-094; AC-M15-107 | So `TaxRate` đến 3 chữ số thập phân; mức ngoài bốn mức vào "Khác" |
| ST-M15-F11-02 | Phía hoá đơn: VW-12 hoá đơn Issued và Adjusted theo `LegalInvoiceDate`, ghép `TaxRateType` vào nhóm (ba loại 0% vào "0%") | khung nhìn | MOD-09 (VW-12) | M | BR-M15-093, BR-M15-094; OQ-M15-017; AC-M15-108 | Đợt nâng cấp: chờ MOD-09 ký và phát hành; ánh xạ `TaxRateType` chờ kế toán thuế |
| ST-M15-F11-03 | Chênh lệch, hàng Tổng và hiển thị "-" ở đợt 1 | khung nhìn | F11-01 | S | BR-M15-095, BR-M15-154; AC-M15-109, AC-M15-110, AC-M15-201 | Chênh lệch có dấu, khác 0 tô nổi; đợt 1 kèm "Hoá đơn chưa phát hành được ở bản này"; chuyển đợt tự động khi VW-12 có hoá đơn Issued hoặc Adjusted của khách sạn, không có cấu hình riêng |
| ST-M15-F11-04 | Bảng Bill chưa có hoá đơn: đơn hoàn tất trong kỳ (ngày hoàn tất là `StatusDateSystem` lớn nhất), bill từ VW-22, loại bill đã nằm trong hoá đơn còn hiệu lực | khung nhìn | F00-28, F00-29 | L | BR-M15-096 đến BR-M15-098; DC-16; AC-M15-111, AC-M15-112 | Chỉ bill có tổng Revenue lớn hơn 0 và chưa `IsLocked`; bill chỉ trong hoá đơn nháp vẫn hiện; hoàn tác Check-out làm đơn hết hoàn tất |
| ST-M15-F11-05 | Điểm vào VIEW (thông điệp "Đối chiếu chỉ tính tới ngày hệ thống.") và màn Angular hai bảng | giao diện | F00-21, F00-22, F11-03, F11-04 | M | BR-M15-091, BR-M15-098; AC-M15-106 | - |
| ST-M15-F11-06 | Xuất hai trang tính "Đối chiếu" và "Bill chưa có hoá đơn" (không In) | lệnh | F00-18 | S | BR-M15-099, BR-M15-013; AC-M15-113 | - |
| ST-M15-F11-07 | Kiểm thử F11 theo dải AC (đợt 1) và bổ sung kiểm thử phía hoá đơn ở đợt nâng cấp | kiểm thử | F11-01 đến F11-06 | M | AC-M15-106 đến AC-M15-113, AC-M15-201 | Phần phía hoá đơn của dải AC chỉ chạy được khi MOD-09 xong |

### 6.13 M15-F12 Báo cáo kiểm soát nội bộ

| Mã story | Tiêu đề | Loại | Phụ thuộc | Cỡ | Quy tắc và AC liên quan | Ghi chú rủi ro |
|---|---|---|---|---|---|---|
| ST-M15-F12-01 | Đền bù và điều chỉnh: VW-05 danh sách ba bộ lọc rời nhau (`BindingCode` `COMPENSATION`; `PostMode` Adjustment; `ReferentType` Edit cùng `PostMode` Normal), cộng dồn theo người ghi và tháng | khung nhìn | F00-03, F00-04 | L | BR-M15-101 đến BR-M15-103, BR-M15-155; AC-M15-115, AC-M15-116, AC-M15-233 | Dạng tổng gom không có `PostMode` và `ReferentType` nên phải đọc danh sách; số hiện là số đối của tổng |
| ST-M15-F12-02 | Giảm trừ, doanh thu phòng làm mẫu số (tổng gom) và tỷ lệ trên doanh thu phòng | khung nhìn | F00-16, F12-01 | M | BR-M15-103; AC-M15-117 | Tỷ lệ "-" khi mẫu số bằng 0; tính từ tổng |
| ST-M15-F12-03 | Điều chỉnh kiểm kê: VW-13 biến động Adjustment, dòng phiếu (`UnitPrice`), phiếu, nhóm theo người lập, người duyệt, tuần bắt đầu thứ Hai | khung nhìn | F00-03, F00-12 | M | BR-M15-104; OQ-M15-023; AC-M15-118, AC-M15-243 | Giá trị theo `UnitPrice` chép lúc ghi, không theo giá hiện hành |
| ST-M15-F12-04 | Điểm vào VIEW (hai phần phân trang riêng) và màn Angular hai phần | giao diện | F00-21, F00-22, F12-02, F12-03 | M | BR-M15-100, BR-M15-103, BR-M15-105; AC-M15-114 | Mặc định ba tháng gần nhất |
| ST-M15-F12-05 | Xuất hai trang tính (không In) | lệnh | F00-18 | S | BR-M15-105, BR-M15-013; AC-M15-119 | Báo cáo không hiện họ tên hay số giấy tờ khách |
| ST-M15-F12-06 | Kiểm thử F12 theo dải AC | kiểm thử | F12-01 đến F12-05 | M | AC-M15-114 đến AC-M15-119, AC-M15-202, AC-M15-233, AC-M15-243, AC-M15-244 | - |

### 6.14 M15-F13 Doanh thu và số đêm theo nhóm nguồn khách và đối tác

| Mã story | Tiêu đề | Loại | Phụ thuộc | Cỡ | Quy tắc và AC liên quan | Ghi chú rủi ro |
|---|---|---|---|---|---|---|
| ST-M15-F13-01 | Doanh thu theo đơn (VW-05 gom theo `ReservationId`) ghép nhóm nguồn khách và đối tác của đơn (VW-04 theo lô) | khung nhìn | F00-13, F00-16 | L | BR-M15-110, BR-M15-111, BR-M15-114; AC-M15-130, AC-M15-161, AC-M15-204 | Lấy nhóm của đơn, không lấy nhóm mặc định của đối tác (OQ-M15-033); doanh thu có thể âm |
| ST-M15-F13-02 | Số đêm theo (nhóm, đối tác): VW-03 đếm nhóm có chiều `PartnerGroupId` và `PartnerId` | khung nhìn | F00-15 | M | BR-M15-112, BR-M15-114; AC-M15-132, AC-M15-151 | Số đêm cùng định nghĩa phòng-đêm bán của F01 |
| ST-M15-F13-03 | Hợp doanh thu và số đêm, lọc nhóm kèm "Chưa xếp nhóm" và đối tác, hai cấp theo đối tác phân trang theo dòng đối tác, tỷ trọng, kiểm tổng | khung nhìn | F13-01, F13-02 | M | BR-M15-109, BR-M15-113, BR-M15-156; AC-M15-129, AC-M15-131, AC-M15-203 | Nhóm "Chưa xếp nhóm" không phải `PartnerGroup.Id`; tổng các dòng phải bằng hàng Tổng |
| ST-M15-F13-04 | Điểm vào VIEW và màn Angular | giao diện | F00-21, F00-22, F13-03 | M | BR-M15-109, BR-M15-156; AC-M15-133, AC-M15-134 | Đổi khách sạn thì ô Đối tác về trống |
| ST-M15-F13-05 | Xuất và In | lệnh | F00-18, F00-19 | S | BR-M15-013, BR-M15-014 | - |
| ST-M15-F13-06 | Kiểm thử F13 theo dải AC | kiểm thử | F13-01 đến F13-05 | M | AC-M15-129 đến AC-M15-134, AC-M15-151, AC-M15-161, AC-M15-189, AC-M15-203, AC-M15-204 | AC-M15-189: tổng các dòng khác hàng Tổng thì lỗi, không hiện số |

### 6.15 M15-F14 Khách theo quốc tịch và hạng khách

| Mã story | Tiêu đề | Loại | Phụ thuộc | Cỡ | Quy tắc và AC liên quan | Ghi chú rủi ro |
|---|---|---|---|---|---|---|
| ST-M15-F14-01 | Tập khách lưu trú trong kỳ: VW-21 theo khoảng ngày giao và Status, VW-03 nhánh trả đúng `Từ ngày`, khử trùng `CustomerId` | khung nhìn | F00-03, F00-13 | L | BR-M15-116, BR-M15-119; AC-M15-152, AC-M15-205 | Khách trả phòng đúng `Từ ngày` vẫn được tính; đọc theo trang rồi khử trùng, không giữ toàn bộ dòng |
| ST-M15-F14-02 | Tra khách VW-09 theo lô tối đa 100 (chỉ cột nhóm (b)) và VW-10 quốc tịch, hạng; dòng "Đã ẩn danh hoá" | khung nhìn | F00-12, F14-01 | M | BR-M15-117, BR-M15-160; AC-M15-135, AC-M15-136, AC-M15-137, AC-M15-221 | Không chia quốc tịch và hạng cho khách đã ẩn danh hoá; Trong nước theo `IsDomestic` |
| ST-M15-F14-03 | Khối tổng hợp đầu bảng, tỷ trọng, kiểm tổng, điểm vào VIEW | khung nhìn | F14-02 | S | BR-M15-115, BR-M15-118; AC-M15-139 | Có dòng "Phòng-đơn lưu trú chưa gán khách"; báo cáo chỉ đếm, không liệt kê khách |
| ST-M15-F14-04 | Màn Angular, Xuất và In | giao diện | F00-21, F00-22, F00-18, F14-03 | M | BR-M15-115, BR-M15-012; AC-M15-138 | Không số giấy tờ ở màn, tệp hay bản in |
| ST-M15-F14-05 | Kiểm thử F14 theo dải AC | kiểm thử | F14-01 đến F14-04 | M | AC-M15-135 đến AC-M15-139, AC-M15-152, AC-M15-205, AC-M15-221, AC-M15-225 | - |

### 6.16 M15-F15 Tỷ lệ huỷ và NoShow

| Mã story | Tiêu đề | Loại | Phụ thuộc | Cỡ | Quy tắc và AC liên quan | Ghi chú rủi ro |
|---|---|---|---|---|---|---|
| ST-M15-F15-01 | Cách tính Ngày nhận: VW-03 đếm nhóm theo ngày nhận (loại phòng, Status, nhóm nguồn khách của đơn), đếm mọi trạng thái | khung nhìn | F00-03 | M | BR-M15-121, BR-M15-122, BR-M15-125; AC-M15-140, AC-M15-153, AC-M15-155, AC-M15-224 | Một truy vấn logic, không đọc từng trang để đếm |
| ST-M15-F15-02 | Cách tính Ngày đặt: VW-04 theo khoảng ngày tạo đơn (UTC+7), VW-03 theo lô mã đơn | khung nhìn | F00-13 | M | BR-M15-125, BR-M15-129; AC-M15-141, AC-M15-154, AC-M15-239 | Là ngoại lệ có tên (c) của BR-M15-007: đọc theo trang, cộng dồn rồi bỏ trang; đơn tạm giữ đếm như Booked (OQ-M15-059) |
| ST-M15-F15-03 | Ba tỷ lệ từ tổng, "-" khi mẫu số 0, hàng Tổng; hai cách xem (loại phòng, nhóm nguồn khách) | khung nhìn | F15-01, F15-02 | S | BR-M15-120, BR-M15-123; AC-M15-142, AC-M15-248 | Không phải trung bình các tỷ lệ |
| ST-M15-F15-04 | Phí huỷ ghi trong kỳ: VW-05 gom theo `UseReservationRoomId` hoặc `ReservationId`, `BindingCode` `CANCEL_FEE`, tra loại phòng của phòng-đơn có phí | khung nhìn | F00-16, F00-13 | M | BR-M15-124, BR-M15-125; AC-M15-143, AC-M15-144, AC-M15-206 | "-" khi chưa gán dịch vụ phí huỷ và kỳ không có giao dịch; phí huỷ là dịch vụ thường (D36) |
| ST-M15-F15-05 | Điểm vào VIEW và màn Angular; ghi chú "Tính theo: ..." ở màn, tệp, bản in | giao diện | F00-21, F00-22, F15-03, F15-04 | M | BR-M15-129; AC-M15-145 | - |
| ST-M15-F15-06 | Xuất và In | lệnh | F00-18, F00-19 | S | BR-M15-013, BR-M15-014 | - |
| ST-M15-F15-07 | Kiểm thử F15 theo dải AC | kiểm thử | F15-01 đến F15-06 | M | AC-M15-140 đến AC-M15-145, AC-M15-153 đến AC-M15-155, AC-M15-206, AC-M15-224, AC-M15-239, AC-M15-248 | NoShow đã đủ ở ngày đã đóng vì NA-03 là Chặn |

### 6.17 M15-F16 Số đêm lưu trú trung bình và số khách

| Mã story | Tiêu đề | Loại | Phụ thuộc | Cỡ | Quy tắc và AC liên quan | Ghi chú rủi ro |
|---|---|---|---|---|---|---|
| ST-M15-F16-01 | Truy vấn phòng-đơn Checkout thuê ngày theo khoảng ngày trả, số đêm, `GuestCount`, trung bình theo loại phòng, đếm riêng thuê giờ | khung nhìn | F00-03, F00-12 | M | BR-M15-126 đến BR-M15-128; AC-M15-146 đến AC-M15-148, AC-M15-156, AC-M15-207 | Phòng-đơn trả cùng ngày nhận có 0 đêm; số khách là số đã gán; kiểm tổng các dòng bằng hàng Tổng |
| ST-M15-F16-02 | Điểm vào VIEW và màn Angular; Xuất và In | giao diện | F00-21, F00-22, F00-18, F16-01 | M | BR-M15-126, BR-M15-127; AC-M15-149, AC-M15-150 | Hai số trung bình hai chữ số thập phân |
| ST-M15-F16-03 | Kiểm thử F16 theo dải AC | kiểm thử | F16-01, F16-02 | S | AC-M15-146 đến AC-M15-150, AC-M15-156, AC-M15-207 | - |

### 6.18 M15-F17 Danh sách dịch vụ sử dụng

| Mã story | Tiêu đề | Loại | Phụ thuộc | Cỡ | Quy tắc và AC liên quan | Ghi chú rủi ro |
|---|---|---|---|---|---|---|
| ST-M15-F17-01 | Truy vấn giao dịch Revenue phân trang (VW-05 danh sách): bộ lọc loại dịch vụ, dịch vụ, người ghi tối đa 100, mã đơn hoặc số phòng, hộp Gồm giao dịch đã huỷ; thứ tự `DateSystem` rồi `Id` | khung nhìn | F00-04, F00-08 | L | BR-M15-130, BR-M15-131, BR-M15-133, BR-M15-134; AC-M15-162, AC-M15-163, AC-M15-166, AC-M15-167, AC-M15-187 | Khi hộp huỷ tắt lọc trang khác 100; mọi trang cùng một `ReadMark` |
| ST-M15-F17-02 | Làm giàu dòng: mã đơn, số phòng, khách, nhóm dịch vụ (VW-04, VW-03, VW-07 theo lô) | khung nhìn | F00-29 | M | BR-M15-132, BR-M15-159; AC-M15-164, AC-M15-223 | Tên dịch vụ là tên đã chép vào giao dịch |
| ST-M15-F17-03 | Hàng Tổng toàn kỳ (đọc mọi trang), nhãn "Lệch [n] đồng", dải cảnh báo | khung nhìn | F00-17, F17-01 | M | BR-M15-133, BR-M15-134, BR-M15-011; AC-M15-165, AC-M15-218, AC-M15-230 | Quy mô: 230 giao dịch ba trang (AC-M15-187); kỳ 366 ngày có thể tới hàng trăm trang |
| ST-M15-F17-04 | Dòng con của giao dịch bán theo sản phẩm (`BillType` 1, `TransactionItem`) và cột Giá đã gồm thuế phí (`IsNET`) | khung nhìn | F17-02 | M | BR-M15-157; AC-M15-208, AC-M15-250 | Dòng cha có `Quantity` 1 và `Price` bằng tổng thành tiền các dòng con |
| ST-M15-F17-05 | Lọc Người ghi qua danh sách người dùng của core kèm nhãn "Đã khoá" | dữ liệu | core | M | BR-M15-130; OQ-M15-046; AC-M15-209 | Core chưa xác minh có sẵn (mục 8) |
| ST-M15-F17-06 | Điểm vào VIEW và màn Angular (nhiều ô lọc, dòng con mở rộng) | giao diện | F00-21, F00-22, F17-03, F17-04, F17-05 | L | BR-M15-130 đến BR-M15-133; AC-M15-162 | Đổi ô Loại dịch vụ thì bỏ dịch vụ không còn thuộc |
| ST-M15-F17-07 | Xuất và In (cột Ghi chú theo OQ-M15-043) | lệnh | F00-18, F00-19 | S | BR-M15-013, BR-M15-014; OQ-M15-043 | Đặt cột Ghi chú sau một cờ để pháp chế đổi sau |
| ST-M15-F17-08 | Kiểm thử F17 theo dải AC | kiểm thử | F17-01 đến F17-07 | M | AC-M15-162 đến AC-M15-167, AC-M15-208, AC-M15-209, AC-M15-218, AC-M15-223, AC-M15-230, AC-M15-250 | - |

### 6.19 M15-F18 Báo cáo thanh toán của khách

| Mã story | Tiêu đề | Loại | Phụ thuộc | Cỡ | Quy tắc và AC liên quan | Ghi chú rủi ro |
|---|---|---|---|---|---|---|
| ST-M15-F18-01 | Truy vấn giao dịch Payment phân trang: hình thức, loại (`PaymentKind`), ca, giao dịch không gắn ca, mã đơn hoặc số phòng, hộp huỷ | khung nhìn | F00-04, F00-08 | L | BR-M15-135 đến BR-M15-137; AC-M15-168, AC-M15-169, AC-M15-172, AC-M15-213 | Cột Số tiền là số đối của `Total`; Hoàn tiền là số âm |
| ST-M15-F18-02 | Làm giàu dòng (mã đơn, số phòng hoặc "Sổ quỹ chung", khách thanh toán, hình thức) và cột Loại giao dịch | khung nhìn | F00-29, F00-11 | M | BR-M15-137; AC-M15-171, AC-M15-252 | Khách thanh toán là khách đại diện của phòng-đơn chịu ghi nợ |
| ST-M15-F18-03 | Bảng tổng theo hình thức thanh toán (Tiền mặt, Thanh toán, Đặt cọc, Hoàn tiền, Ghi công nợ, Thực thu) đọc mọi trang cùng mốc | khung nhìn | F00-04, F18-01 | M | BR-M15-138, BR-M15-139; AC-M15-170, AC-M15-222 | Thực thu không gồm Ghi công nợ (OQ-M15-039) |
| ST-M15-F18-04 | Bảng tiền mặt theo ca (VW-05 gom theo `ShiftId`, `TotalPositive`, `TotalNegative`, `HasRealCash`), dòng "Không gắn ca" và "Sửa sổ không có tiền thật" | khung nhìn | F00-04, F00-11 | L | BR-M15-138, BR-M15-008; AC-M15-210, AC-M15-211, AC-M15-226, AC-M15-231 | Thu và Chi hiện số dương, Thực thu tiền mặt là Thu trừ Chi và có thể âm; khớp cách đếm báo cáo ca của MOD-10 |
| ST-M15-F18-05 | Phép kiểm chéo hai bảng (bỏ khi lọc ca hoặc khi hộp huỷ tắt) và ô Ca nhập mã (mã không thuộc khách sạn cho kết quả rỗng) | khung nhìn | F18-03, F18-04, F00-09 | M | BR-M15-135, BR-M15-136, BR-M15-003; AC-M15-212, AC-M15-245 | Cặp huỷ chéo ca không nằm cùng trong ô Ca nên không kiểm chéo trong trường hợp đó |
| ST-M15-F18-06 | Điểm vào VIEW và màn Angular ba bảng | giao diện | F00-21, F00-22, F18-02, F18-03, F18-04 | L | BR-M15-135 đến BR-M15-139; AC-M15-173 | Ô Ca khoá khi hộp Chỉ giao dịch không gắn ca bật |
| ST-M15-F18-07 | Xuất và In | lệnh | F00-18, F00-19 | S | BR-M15-013, BR-M15-014 | - |
| ST-M15-F18-08 | Kiểm thử F18 theo dải AC, gồm 366 ngày với 40,000 giao dịch và 1,098 ca | kiểm thử | F18-01 đến F18-07 | M | AC-M15-168 đến AC-M15-173, AC-M15-210 đến AC-M15-213, AC-M15-222, AC-M15-226, AC-M15-231, AC-M15-245, AC-M15-252 | AC-M15-231: 400 trang VW-05 danh sách và 44 trang dạng gom theo ca trong chưa đến 60 giây |

### 6.20 M15-F19 Báo cáo theo đơn

| Mã story | Tiêu đề | Loại | Phụ thuộc | Cỡ | Quy tắc và AC liên quan | Ghi chú rủi ro |
|---|---|---|---|---|---|---|
| ST-M15-F19-01 | Chọn đơn theo Tính theo (Ngày trả, Ngày nhận từ VW-03; Ngày ghi giao dịch từ VW-05), Trạng thái đơn, Đối tác, Số phòng | khung nhìn | F00-13 | L | BR-M15-140, BR-M15-141, BR-M15-146; AC-M15-174, AC-M15-175, AC-M15-180, AC-M15-214 | Khoảng ngày chỉ dùng để chọn đơn; tập phòng-đơn Booked, Checkin, Checkout dùng chung cho mọi cột |
| ST-M15-F19-02 | Cột thông tin đơn: Khách, Đối tác, Số phòng, Ngày nhận, Ngày trả, Số đêm theo lịch | khung nhìn | F00-29, F19-01 | M | BR-M15-142; AC-M15-176 | Khách ẩn danh hoá hiện đúng giá trị ẩn danh |
| ST-M15-F19-03 | Cột tiền: VW-05 gom theo `ReservationId` kèm `PaymentKind`, Tiền phòng, Dịch vụ khác, Giảm giá toàn đơn, Tổng cộng, Đã thanh toán, Ghi công nợ, Còn lại | khung nhìn | F00-16, F00-11 | M | BR-M15-143; AC-M15-177, AC-M15-215 | Tiền là cả đời đơn đến lúc xem, tiêu đề cột ghi "Luỹ kế đến [Số liệu lúc]" |
| ST-M15-F19-04 | Công nợ đối tác còn lại (VW-20 theo lô) và phép kiểm Còn lại trừ Ghi công nợ bằng `Balance` của VW-06, chạy lại một lần khi lệch | khung nhìn | F19-03, F00-13 | L | BR-M15-143, BR-M15-158; OQ-M15-051; AC-M15-216, AC-M15-219 | VW-06 và VW-20 không có `ReadMark` nên có thể lệch giả; AC-M15-216: đơn lệch thật 10,000 báo lỗi, đơn lệch giả hết sau lần chạy lại |
| ST-M15-F19-05 | Hàng Tổng đọc lần lượt mọi lô khớp bộ lọc | khung nhìn | F19-03, F19-04 | M | BR-M15-144, BR-M15-146; AC-M15-178, AC-M15-220, AC-M15-232 | Cùng mốc đọc; số đơn khớp, tổng số đêm và các cột tiền |
| ST-M15-F19-06 | Hộp thoại chi tiết đơn (VW-05 danh sách theo `ReservationId`, không lọc trang) | khung nhìn | F00-20, F00-11 | M | BR-M15-145; AC-M15-179 | Gồm cặp huỷ, Payment và giao dịch ghi lại |
| ST-M15-F19-07 | Điểm vào VIEW và màn Angular | giao diện | F00-21, F00-22, F19-05, F19-06 | M | BR-M15-140 đến BR-M15-145 | Chú thích khoảng ngày chỉ để chọn đơn |
| ST-M15-F19-08 | Xuất và In | lệnh | F00-18, F00-19 | S | BR-M15-013, BR-M15-014 | - |
| ST-M15-F19-09 | Kiểm thử F19 theo dải AC | kiểm thử | F19-01 đến F19-08 | M | AC-M15-174 đến AC-M15-180, AC-M15-214 đến AC-M15-216, AC-M15-219, AC-M15-220, AC-M15-232 | - |

## 7. Nhóm kiểm thử khó phải có

Điều kiện bắt buộc cho mọi nhóm: chạy với bộ giả lập VW (story F00-24) có đếm trang, giữ mốc và chen giao dịch; mỗi nhóm có một kiểm thử tự động đối chiếu với tổng tính độc lập (không chạy lại chính công thức của mã đang kiểm).

| Nhóm kiểm thử khó | Vì sao khó | Ví dụ số hoặc kịch bản (từ AC) | Dải AC | Story |
|---|---|---|---|---|
| Cô lập khách sạn và gọi thẳng API | Ẩn nút ở giao diện không thay được chặn ở máy chủ; hai nhánh lỗi khác nhau; mã bản ghi của khách sạn khác không được lộ | Người dùng chỉ được gán khách sạn A gọi với `HotelId` của B: từ chối "Bạn không có quyền xem dữ liệu của khách sạn này."; mã giao dịch của B trong yêu cầu của A: "Không tìm thấy dữ liệu."; hai khách sạn cùng có khách "Nguyễn An" và đối tác "Công ty ABC" không được lẫn | AC-M15-001 đến AC-M15-005, AC-M15-127, AC-M15-128, AC-M15-133, AC-M15-137, AC-M15-183, AC-M15-184, AC-M15-186, AC-M15-188 | F00-06, F00-25 |
| Chỉ đọc | Một lần Xem, Xuất, In không được ghi gì, không gọi CMD nào, và đổi cột nội bộ của module chủ không được ảnh hưởng | Đếm số bản ghi `Transaction`, `Reservation`, `ReservationRoom`, `StockMovement`, `TimeSystem` trước và sau; đổi tên một cột nội bộ rồi chạy lại công suất và doanh thu | AC-M15-006, AC-M15-007 | F00-01, F00-25 |
| Tổng bằng đúng tổng `Total` và không tính lại | Làm tròn nhiều bước làm lệch đồng; dữ liệu cũ có `Total` lệch ba khoản | Hai giao dịch 323,190 và 113,399: doanh thu thuần 384,999, phí dịch vụ 19,250, thuế 32,340, tổng cộng 436,589. Nhóm có `Total` 323,191 so ba khoản 323,190: hiện số, nhãn "Lệch 1 đồng", hàng Tổng cộng 1,478,191, không chặn | AC-M15-013, AC-M15-193, AC-M15-236 | F00-10, F00-17, F04-02, F07-03 |
| Tỷ lệ tính từ tổng, không trung bình các tỷ lệ | Dễ viết sai thành trung bình cộng; làm tròn nửa lên chỉ ở bước hiển thị | Ngày 1: khả dụng 10, bán 5; ngày 2: khả dụng 8, bán 6: hàng Tổng 61.1 (11 chia 18), không phải 62.5. Doanh thu phòng 2,600,000 với 5 phòng-đêm bán và 8 phòng khả dụng: ADR 520,000, RevPAR 325,000, công suất 62.5. Dashboard: lấp đầy 62.5 và lũy kế 60.0 (60 chia 100); ADR 577,500, RevPAR 360,938 (2,887,500 chia 8 là 360,937.5 làm tròn lên) | AC-M15-024, AC-M15-030, AC-M15-034, AC-M15-035, AC-M15-082, AC-M15-160 | F00-10, F01-01, F02-02, F03-01, F10-01 |
| Giảm giá toàn đơn và điều chỉnh sau đóng ngày không vào ADR, RevPAR | Cùng giao dịch vừa nằm trong tổng doanh thu của F04 và F07, vừa không nằm trong doanh thu phòng | 5 phòng-đêm, doanh thu phòng 2,500,000, giảm giá toàn đơn âm 250,000: ADR 500,000 và cột phụ âm 250,000; điều chỉnh sau đóng ngày âm 100,000 nằm ở ngày ghi, không đổi ngày cũ | AC-M15-190, AC-M15-191, AC-M15-192 | F02-01, F03-02, F04-03 |
| Đọc nhiều trang như một truy vấn logic | Dễ dừng ở trang đầu hoặc đếm trùng; kỳ 366 ngày nhân loại phòng nhân trạng thái vượt 100 dòng nhóm | 366 ngày, hai loại phòng, hai trạng thái: 1,464 dòng nhóm đọc 15 trang, mỗi đêm Phòng bán 7, tổng 2,562 (366 nhân 7). 120,000 giao dịch, 9,150 dòng nhóm: đọc 92 trang, không đọc từng giao dịch | AC-M15-181, AC-M15-182, AC-M15-228, AC-M15-091 | F00-03, F00-16, F01-07, F04-07 |
| Nhất quán khi đọc nhiều trang và đọc lặp ngày D | Giao dịch ghi hoặc huỷ chen giữa các lần đọc; commit sau mốc; mốc không lưu ở máy chủ | 230 giao dịch ba trang, một giao dịch trang 1 bị huỷ giữa chừng: hàng Tổng đúng 230 theo mốc. Kỳ 10 đến 19/11: ngày đã qua 5,000,000 một mốc; ngày D lượt 1 là 200,000, lượt 2 là 300,000, lượt 3 là 300,000 nên nhận: 5,300,000, không phải 5,200,000; năm lượt mà hai lượt cuối vẫn khác thì báo lỗi | AC-M15-014, AC-M15-187, AC-M15-238 | F00-04, F00-05, F17-01 |
| Lệch giả do khung nhìn không có `ReadMark` | VW-06 và VW-20 đọc tại lúc gọi, VW-05 đọc tại mốc | F19: đơn BK-0300 lệch thật 10,000 thì báo "Lỗi tính báo cáo, vui lòng thử lại." sau một lần chạy lại; đơn BK-0301 lệch giả do huỷ chen giữa thì hết lệch ở lần chạy lại | AC-M15-216, AC-M15-219 | F19-04 |
| Lỗi thì không hiện số | Phải loại cả tổng một phần; phân biệt phép kiểm cộng (chặn) và lệch dữ liệu gốc (cảnh báo) | VW-05 lỗi hoặc quá 60 giây: không số nào, Xuất và In khoá; hàng Tổng khác tổng các dòng ở 25 đơn: lỗi; ghi nhật ký máy chủ tối đa 20 mã gây lệch | AC-M15-015, AC-M15-189, AC-M15-218 | F00-09, F00-17 |
| Đã chốt, Tạm tính, ngày mở lại, sửa ngày hệ thống | Nguồn Phòng khả dụng đổi theo trạng thái ngày; dòng Close cũ chưa có `NightAuditAvailability` | 10 phòng, 2 phòng khoá OutOfOrder bao trùm đêm: khả dụng 8; mọi phòng khoá: công suất "-"; ngày đóng trước 0.4.0 và ngày đã mở lại chưa đóng lại tính từ VW-02; sửa ngày hệ thống 11 sang 20: ô ngày chỉ liệt kê ngày Close | AC-M15-021, AC-M15-026, AC-M15-088, AC-M15-090, AC-M15-102, AC-M15-062 | F00-14, F07-01, F08-01 |
| Phòng bán và đổi phòng | VW-02 không đếm phòng-đơn Checkout; phòng-đơn đổi phòng tính theo loại hiện tại | Checkout 8 đến 10/11 tính đêm 8 và 9, không tính đêm 10; Checkin sắp trả không tính đêm D; thuê giờ không vào; phòng-đơn đổi sang Deluxe: hai đêm tính vào Deluxe, tổng khách sạn không đổi | AC-M15-022, AC-M15-023, AC-M15-217, AC-M15-181 | F00-15, F01-02 |
| Guest Ledger theo bill và tiền cọc | Folio `Balance` bằng 0 vẫn hiện hai bill; không bù trừ Dư nợ và Dư có | Bốn bill: K1 Dư nợ 500,000, K2 Dư có 300,000, K3 hai bill 100,000 và 100,000; hàng Tổng Dư nợ 600,000, Dư có 400,000. Cọc 500,000 kèm Dư nợ chưa nhận phòng 300,000 không bù trừ. VW-22 gọi theo lô 100, 100, 50 với `BalanceSign` | AC-M15-045, AC-M15-046, AC-M15-096, AC-M15-194, AC-M15-196, AC-M15-240 | F05-01, F05-03, F00-28 |
| City Ledger: tuổi nợ, phiếu thu, phiếu đảo | Tuổi tính tới ô Đến ngày chứ không tới D; phần còn nợ trừ phân bổ và phần đã đảo; đối tác Khách lẻ không có dòng | Hai giao dịch 2,000,000 (tuổi 9 ngày) và 1,500,000 (tuổi 6 ngày): công nợ 3,500,000 ở thẻ 0 đến 30 ngày. Giao dịch cũ hơn 366 ngày vẫn có phần còn nợ khi tra theo mã đơn. Phiếu đảo làm dòng đối tác còn Công nợ 0 nhưng thẻ tuổi vẫn 400,000 | AC-M15-047 đến AC-M15-049, AC-M15-097, AC-M15-098, AC-M15-120, AC-M15-195, AC-M15-229 | F05-04, F05-05 |
| Night Audit: niêm phong, kết quả kiểm, quy ước dấu | Ba quy ước dấu cùng một báo cáo; số niêm phong giữ dấu lưu còn số trên báo cáo phải đổi dấu trước khi so | Ngày 17/11: niêm phong 12 giao dịch, doanh thu 3,465,000, thanh toán âm 3,465,000, tiền mặt âm 2,000,000; báo cáo có tiền mặt 2,000,000 và chuyển khoản 1,465,000 (số đối): bốn dòng "Khớp"; không có nút chạy lại kiểm | AC-M15-123 đến AC-M15-126, AC-M15-070, AC-M15-227 | F08-03, F08-05, F08-06 |
| Bảng tiền mặt theo ca và quy mô thanh toán | Dạng gom theo `ShiftId` tách thu và chi, tách dòng "Sửa sổ không có tiền thật", ca kéo qua nửa đêm | 366 ngày, 40,000 giao dịch Payment, 1,098 ca: 400 trang danh sách và 44 trang dạng gom theo ca (4,392 dòng nhóm), không quá 60 giây; lật trang không đọc lại | AC-M15-210, AC-M15-211, AC-M15-226, AC-M15-231, AC-M15-245 | F18-04, F18-08 |
| Đối chiếu doanh thu và hoá đơn | Hai nguồn cắt kỳ khác nhau (`DateSystem` và `LegalInvoiceDate`); gộp ba loại 0%; đợt 1 chưa có hoá đơn | Nhóm 10%: sổ cái 10,500,000, thuế 1,050,000, tổng 11,550,000; hoá đơn 9,450,000, 945,000, 10,395,000; chênh lệch 1,050,000, 105,000, 1,155,000. Đợt 1 hiện "-" kèm "Hoá đơn chưa phát hành được ở bản này". Bill chưa có hoá đơn: ngày hoàn tất đơn là `StatusDateSystem` lớn nhất | AC-M15-107 đến AC-M15-112, AC-M15-201 | F11-01 đến F11-04, F11-07 |
| Bốn báo cáo thống kê | Định nghĩa khách lưu trú, khử trùng, nhóm của đơn đổi theo thời điểm xem | Nhóm "Công ty" doanh thu 6,098,190 (2,310,000 cộng 323,190 cộng 3,465,000); khách đã gỡ trước `Từ ngày` không tính; số khách trung bình dùng số đã gán (2, không phải 3); đổi nhóm của đơn làm số của kỳ đã qua đổi theo thời điểm xem | AC-M15-130, AC-M15-132, AC-M15-135, AC-M15-136, AC-M15-146, AC-M15-204, AC-M15-205, AC-M15-207 | F13-01, F14-01, F16-01 |
| Quy mô danh sách chi tiết | Hàng Tổng đòi đọc mọi trang; chỉ lật trang thì không đọc lại | F17: 120,000 giao dịch, 1,200 trang; F18: 400 trang; F19: 25,000 đơn, 250 lô nhân 5 khung nhìn; mỗi lần không quá 60 giây; lật trang chỉ đọc một trang với cùng mốc | AC-M15-230, AC-M15-231, AC-M15-232, AC-M15-220 | F17-03, F18-08, F19-05 |
| Không lộ dữ liệu cá nhân | Báo cáo nằm cạnh nhiều khung nhìn có dữ liệu cá nhân; chỉ được xin đúng cột | Hồ sơ khách có số giấy tờ "079123456789": không màn, tệp hay bản in nào có; VW-09 chỉ được xin cột nhóm (a) và (b); không gọi VW-18; không đọc thông tin khách nhập tay theo bill | AC-M15-016, AC-M15-138, AC-M15-221, AC-M15-225 | F00-27, F14-04 |
| Xuất, In, trần dòng, nhật ký | Nhật ký phải ghi trước khi tạo tệp; vượt trần thì không ghi nhật ký | Đúng 50,000 dòng xuất được, 50,001 bị chặn; 2,001 dòng không In được; core không ghi được nhật ký thì không tạo tệp và không mở bản in | AC-M15-017, AC-M15-018, AC-M15-093, AC-M15-094, AC-M15-113, AC-M15-119, AC-M15-199 | F00-18, F00-19 |
| Khai báo quá hạn của Dashboard | Loại trừ nhiều nhóm hồ sơ; tính tại "Số liệu lúc" không theo Ngày xem | 9 khách Việt Nam, 5 khách nước ngoài, 2 dòng thiếu khách quá hạn: tổng 16; không tính Đã khai báo, `IsObsolete`, `IsPersonalDataCleared`, Deadline trống, chưa tới hạn | AC-M15-104 | F10-04 |
| Mã hành động và quyền | 58 mã, 26 mã mặc định deny | Đối chiếu từng nút với mã ở mục 2 của chức năng; core chưa cấu hình thì mọi người dùng có mọi quyền | AC-M15-020 | F00-02 |

## 8. Điểm mở chặn việc cài và giả định tạm

### 8.1 Điểm mở OQ còn mở của MOD-15 (17 điểm)

Không điểm nào chặn hoàn toàn một story; mỗi điểm đã có mặc định trong SRS. Cột cuối cho biết story chịu ảnh hưởng nếu mặc định đổi.

| Mã | Điều chưa chắc | Mặc định đề xuất và giả định tạm khi cài | Story chịu ảnh hưởng |
|---|---|---|---|
| OQ-M15-017 | Kế toán thuế xác nhận ánh xạ `TaxRateType` sang mức thuế, cắt kỳ hoá đơn theo `LegalInvoiceDate`, chỉ tính hoá đơn Issued và Adjusted | Giữ ba cách của BR-M15-093; làm phía hoá đơn ở đợt nâng cấp | F11-02, F11-03 |
| OQ-M15-021 | Bốn hằng số do người viết đề xuất: trần Xuất 50,000, trần In 2,000, ngưỡng 10 giây, hạn 60 giây | Gom vào một lớp hằng số, chỉnh sau khi đo (story F00-26) | F00-18, F00-19, F00-09, F00-26 |
| OQ-M15-023 | Định nghĩa báo cáo kiểm soát nội bộ (người ghi, tuần bắt đầu thứ Hai, giá trị theo `UnitPrice`) | Giữ định nghĩa hiện có; quản lý khách sạn xác nhận | F12-01 đến F12-03 |
| OQ-M15-026 | Có giữ cột Số trên báo cáo và Đối chiếu ở khối (h) Night Audit không | Giữ; chỉ hiển thị, không chặn; muốn bỏ thì giữ bốn số niêm phong | F08-06 |
| OQ-M15-033 | Định nghĩa bốn báo cáo thống kê: nhóm của đơn, khách đã ẩn danh hoá một dòng riêng, khách lưu trú theo khoảng ngày, phí huỷ tính theo ngày ghi | Giữ định nghĩa hiện có | F13-01, F14-01, F14-02, F15-04, F16-01 |
| OQ-M15-039 | Định nghĩa ba báo cáo chi tiết: nhãn "Đã huỷ" của F17 và F18, Thực thu không gồm Ghi công nợ, ô Ca là ô nhập mã ở đợt 1, tiền F19 là cả đời đơn | Giữ định nghĩa hiện có; ô Ca nhập mã vì MOD-15 không đọc VW-11 | F17-01, F18-03, F18-05, F19-03 |
| OQ-M15-043 | Pháp chế: hiện, xuất, in cột Ghi chú văn bản tự do cho khách đã ẩn danh hoá | Chưa áp quy tắc nào; cài như SRS hiện nay (hiện, xuất, in bình thường) nhưng đặt cột Ghi chú của Xuất và In sau một cờ duy nhất để đổi nhanh khi pháp chế quyết | F08-07, F09-04, F17-07 |
| OQ-M15-044 | Đơn chưa Check-in chỉ có dư nợ không nằm ở thẻ nào của F05 | Chỉ ghi chú đầu thẻ Tiền cọc và cột Dư nợ chưa nhận phòng cho đơn có cọc | F05-03 |
| OQ-M15-045 | Công suất theo loại phòng khi phòng-đơn Đổi phòng: VW-03 đếm theo loại hiện tại | Chấp nhận hạn chế, kèm chú thích; cần MOD-06 công bố đếm theo loại từng đêm mới sửa được | F01-02 |
| OQ-M15-046 | Core cung cấp danh sách người dùng theo khách sạn kể cả người đã khoá cho ô Người ghi | Chưa xác minh core có sẵn. Giả định tạm của người lập kế hoạch (không có trong SRS): nếu core chưa có thì giao diện ẩn ô Người ghi của F17 và F18 trong lúc chờ; lọc theo `CreatedUser` ở VW-05 vẫn sẵn để bật lại | F17-05, F17-06, F18-01 |
| OQ-M15-048 | Guest Ledger và Tiền cọc giữ mọi bill còn dư để sắp thứ tự, chưa có trần | Không đặt trần ở giai đoạn 1 (khách sạn 300 phòng có vài trăm bill còn dư); đo bằng phép đo quy mô | F05-01, F05-03 |
| OQ-M15-051 | VW-06 và VW-20 không có `ReadMark` nên phép kiểm Còn lại trừ Ghi công nợ có thể lệch giả | Chạy lại cả lần Xem một lần với mốc mới trước khi báo lỗi; đề nghị hợp đồng cho VW-06 nhận `ReadMark` | F19-04 |
| OQ-M15-052 | Quy ước dấu thống nhất: Night Audit khối Thanh toán đổi sang số đối của `Total` | Giữ quy ước của BR-M15-008; đổi lại chỉ ở khối (c) và khối (h) của F08 | F00-11, F08-03, F08-06, F18-02 |
| OQ-M15-053 | Có hiện số kèm dải cảnh báo khi `Total` lệch tổng ba khoản, hay chặn | Hiện số kèm dải cảnh báo; phép kiểm cộng sai vẫn chặn | F00-17, F04-02, F07-03, F17-03 |
| OQ-M15-055 | Phòng bán và Phòng đến dùng `CheckInTime` (ngày nhận theo đơn); Check-in sớm hoặc muộn có đổi `CheckInTime` không | Giữ `CheckInTime` là ngày nhận theo đơn, không đổi khi Check-in; MOD-06 xác nhận khi lập kế hoạch MOD-06 | F00-15, F07-04 |
| OQ-M15-056 | Số lượt đọc lặp tối đa phần ngày D và chuẩn "cùng kết quả" | Tối đa 5 lượt; hết 5 lượt mà hai lượt cuối vẫn khác thì báo lỗi; đề nghị hợp đồng cho VW-05 cách đọc nhất quán không cần lặp | F00-05 |
| OQ-M15-059 | Đơn tạm giữ đếm như Booked ở F01, F06, F15 | Chưa tách; có thể thêm nhãn "Tạm giữ" đọc `IsHold` của VW-04 sau | F01-01, F06-01, F15-03 |

### 8.2 Điều kiện từ module khác (chưa phải OQ)

| Điều kiện | Ảnh hưởng | Cách xử lý đề xuất |
|---|---|---|
| MOD-08 công bố VW-05 đủ bốn dạng cùng `ReadMark` và lọc `BindingCode` | Thiếu thì F00-04, F00-05, F00-16 và mọi báo cáo doanh thu chỉ chạy được với bộ giả lập | Kiểm thử hợp đồng với bộ giả lập (F00-24); ghép thật khi MOD-08 xong |
| MOD-06 công bố VW-03 dạng đếm nhóm một truy vấn logic và đếm theo ngày nhận hoặc ngày trả | Thiếu thì F01, F02, F03, F07, F10, F13, F15 không tính được Phòng bán | Như trên |
| MOD-09 có ký và phát hành (VW-12 có hoá đơn Issued hoặc Adjusted) | F11 phía hoá đơn và ba cột Chênh lệch | Làm đợt 1 trước, đợt nâng cấp sau theo BR-M15-154; chuyển đợt tự động, không cấu hình |
| MOD-07 công bố VW-15 dạng đếm | Thẻ Khai báo quá hạn của F10 | Làm F10 trước với bốn thẻ chỉ số; thẻ Khai báo quá hạn thêm sau (story F10-04) |
| Core cung cấp tập khách sạn được gán, nhật ký thao tác, tên và danh sách người dùng | F00-06, F00-18, F00-19, F17-05 | Dựng sau một giao diện (adapter) với bản giả lập; luồng phẳng cho phép chạy trước khi core cấu hình quyền (D12) |

### 8.3 Lỗi, mâu thuẫn và điều SRS chưa nêu (người lập kế hoạch ghi, không sửa SRS)

| Điều ghi nhận | Cách cài tạm | Nơi liên quan |
|---|---|---|
| BR-M15-006 liệt kê M15-F12 là chức năng một ngày (xoá trắng ô ngày thì lấy mặc định), nhưng F12 dùng khoảng `Từ ngày` và `Đến ngày` (BR-M15-100) và F08 chọn ngày trong danh sách ngày Close (BR-M15-066) | Cài F12 là chức năng theo khoảng ngày, mặc định ba tháng gần nhất; F08 theo danh sách | `01_quy-tac-chung.md`, `04_F12`, `04_F08` |
| `00_index.md` mục Thứ tự triển khai dùng "đợt 1" và "đợt nâng cấp" (D87) trùng chữ với "đợt xây dựng 1 đến 5" của `00_danh-sach-module.md` | Trong kế hoạch này gọi là "đợt 1 theo D87" và "đợt nâng cấp D87" | `00_index.md`, BR-M15-154 |
| AC-M15-254 nằm ở `07_nghiem-thu_F07.md` nhưng kiểm cả Night Audit (F08) và Dashboard (F10); `04_F10` liệt kê AC-M15-254 còn `07_nghiem-thu_F10.md` không chứa mã này | Story kiểm thử F10 và F07 cùng trỏ AC-M15-254 | `04_F10`, `07_nghiem-thu_F07.md` |
| Làm tròn "nửa lên" (BR-M15-009) không nói với số âm; RevPAR âm vẫn hiển thị (BR-M15-149) nên -2.5 có thể thành -2 hoặc -3 | Đề xuất làm tròn xa số 0 (kiểu tường minh, không dùng mặc định làm tròn chẵn); [CẦN XÁC NHẬN: người dùng hoặc kế toán] | F00-10 |
| SRS không nêu cách lật trang nhận lại mốc `ReadMark` và hàng Tổng: mốc "không lưu ở máy chủ" (BR-M15-010) nhưng AC-M15-230 đòi lật trang chỉ đọc một trang với cùng mốc và không đọc lại 1,200 trang | Đề xuất: lần Xem trả về `readMark` và hàng Tổng; giao diện giữ cả hai và gửi lại `readMark` khi lật trang; điểm vào lật trang chỉ trả dòng. Không lưu gì ở máy chủ (khớp BR-M15-004) | F00-04, F00-08, F17-03, F18-06, F19-05 |
| Thời gian không quá 60 giây (AC-M15-230, AC-M15-231, AC-M15-232) tương ứng 1,200 trang tuần tự, 444 trang tuần tự, 1,250 lần gọi; chưa có số đo nào của VW-05 thật; điều kiện bảng đệm EP-06 chỉ đo ở AC-M15-182 | Đo sớm bằng story F00-26 trên cả F17, F18, F19 chứ không chỉ F04; nếu vượt thì báo người dùng thu hẹp khoảng ngày (không có trong SRS) hoặc mở EP-06 cho riêng báo cáo đó | F00-26, F17-03, F18-08, F19-05 |

Phần chưa đọc: không đọc `09_truy-vet.md` và `10_kiem-tra.md` của MOD-15; mục 7 (giao dịch và khoá) và mục 8 (bất biến) của hợp đồng không đọc vì MOD-15 không có TX; các quy tắc dài của MOD-15 (BR-M15-007, BR-M15-010, BR-M15-070, BR-M15-114, BR-M15-119, BR-M15-125, BR-M15-134, BR-M15-139, BR-M15-146) chỉ đọc phần đầu khi lập story, người cài phải đọc trọn trước khi làm; 254 điều kiện AC chỉ đọc toàn văn khoảng 40 điều kiện, phần còn lại chỉ đọc đầu cột Khi và Thì nên ánh xạ AC đến story ở mục 6 là theo dải mã và theo nội dung đầu cột, cần người cài đối chiếu lại; không đọc mục 2.3 của hợp đồng (cột mới) ngoài các cột được nêu ở `05_du-lieu.md` và mục 3.2.

## 9. Thứ tự cài đề xuất trong module

Thứ tự theo nhóm nguồn dữ liệu (mục 6.0): làm nền chung và nhóm rủi ro đọc nhất quán trước, rồi từng nhóm; trong mỗi nhóm làm báo cáo dễ nhất trước để ổn định đường ống Xem, Xuất, In. Điều kiện vào đợt 5: module chủ đã công bố khung nhìn đúng dạng ở mục 4; chưa có thì dùng bộ giả lập (F00-24).

| Bước | Việc làm | Story hoặc nhóm story | Ghi chú |
|---|---|---|---|
| 0 | Khung module, mã hành động, cổng core, bộ giả lập VW | F00-01, F00-02, F00-24 | Bộ giả lập có đếm trang, giữ mốc và chen giao dịch là điều kiện để kiểm mọi bước sau |
| 1 | Nền bảo mật và kiểm đầu vào | F00-06, F00-07, F00-12, F00-13 | Làm trước mọi báo cáo; xong thì AC-M15-001 đến AC-M15-005 chạy được |
| 2 | Nền đọc nhất quán: đọc nhiều trang, `ReadMark`, đọc lặp ngày D | F00-03, F00-04, F00-05 | Rủi ro cao nhất; làm sớm để phát hiện giới hạn hợp đồng (OQ-M15-056) |
| 3 | Nền hiển thị: định dạng, làm tròn, dấu, khung bảng, phép kiểm chéo, nhãn lệch | F00-08, F00-09, F00-10, F00-11, F00-17 | Quyết định cách làm tròn số âm (mục 8.3) trước bước này |
| 4 | Nền Xuất và In, hộp thoại chi tiết, giao diện dùng chung | F00-18, F00-19, F00-20, F00-21, F00-22, F00-23 | Từ đây mỗi báo cáo chỉ còn ghép cột và cột xuất |
| 5 | Nhóm G1 phòng-đêm | F00-14, F00-15, rồi F01 | F01 là báo cáo chuẩn đầu tiên đi hết đường ống (Xem, chi tiết, Xuất, In) |
| 6 | Nhóm G2 doanh thu tổng gom | F00-16, rồi F04, F02, F03 | F04 đầu tiên vì không cần G1; F02 và F03 ghép G1 và G2; chạy phép đo AC-M15-182 (F00-26) ngay sau F04 |
| 7 | Báo cáo ghép G1 và G2 và dữ liệu đóng ngày | F07, F08 (trừ khối (e), (f)), F10 (bốn thẻ chỉ số, trừ thẻ Khai báo quá hạn) | F08 khối (g) và (h) cần cột kết quả kiểm và niêm phong của MOD-11 |
| 8 | Nhóm G3 danh sách giao dịch | F00-29, rồi F17, F18, F19 (trừ F19-04) | Phép đo AC-M15-230 đến AC-M15-232 làm cuối bước này; F19-04 cần G4 nên làm ở bước 9 |
| 9 | Nhóm G4 công nợ và bill | F00-28, rồi F05, F06, F08 (khối (e), (f)), F11 đợt 1, F19-04 | F11 đợt 1 chưa cần hoá đơn |
| 10 | Nhóm G5 đặt phòng và khách | F00-27, rồi F16, F15, F13, F14 | F16 đơn giản nhất làm đầu; F14 cần quyền VW-09 nhóm (b) |
| 11 | Nhóm G6 kho | F09, F12 | Cần MOD-12 đợt 4 xong dạng tổng và kho (0.4.46, 0.4.47) |
| 12 | Nhóm G7 | F10-04 khi MOD-07 xong; F11-02 và phần phía hoá đơn của F11-03 khi MOD-09 có ký và phát hành | Đợt nâng cấp D87; không có cấu hình riêng |
| 13 | Nghiệm thu: bộ kiểm thử chung, phép đo quy mô, rà soát dữ liệu cá nhân | F00-25, F00-26 và story kiểm thử của từng chức năng | Chạy lại AC-M15-001 đến AC-M15-020, AC-M15-092 đến AC-M15-095, AC-M15-182 đến AC-M15-189, AC-M15-225 trên bản ghép thật |
