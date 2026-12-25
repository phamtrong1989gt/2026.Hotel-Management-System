---
part_of: MOD-08
file: 05_du-lieu.md
kind: data
read_first: 00_index.md
---
## 5. Dữ liệu

| Bảng | Khoá chính | Tham chiếu | Ràng buộc duy nhất | Audit | Ghi chú |
|---|---|---|---|---|---|
| `Transaction` | `Id` | `HotelId` (bất biến); `ReservationId` (bắt buộc); `UseReservationRoomId` và `FolioReservationRoomId` tới phòng-đơn của cùng đơn (trống được; `FolioReservationRoomId` trống là sổ quỹ chung); `RoomId` (snapshot, trống được); `ServiceId`; `ReferentId` tới `Transaction` khác (trống được); `ShiftId` tới ca của MOD-10 (trống được) | `ReferentId` của các giao dịch có `ReferentType` bằng 1 (CreateCancel) duy nhất (INV-25); (`UseReservationRoomId`, `DateSystem`, `BindingCode`) duy nhất có điều kiện cho giao dịch có `BindingCode` là `ROOM_DAY`, `ROOM_HOUR`, `EAL_IN` hoặc `EAL_OUT`, chưa ở trang 100, `PostMode` `Normal` hoặc trống và `ReferentType` không phải Edit (dòng điều chỉnh một phần (chức năng sinh ra dòng điều chỉnh này đã bỏ từ 2026-12-23, Folio #55 / #68; dòng cũ vẫn tồn tại), dòng đảo dấu của nó và dòng bổ sung `Adjustment` không tính, D91, BR-M08-215), chỉ áp cho giao dịch tạo sau thời điểm nâng cấp (INV-28, BR-M08-170); khoá chống lặp (`HotelId`, `RequestId`) nằm ở `CommandRequest` của nền tảng (DC-08) | AUD2: `CreatedDate`, `CreatedUser`; KHÔNG có `UpdatedDate`, `UpdatedUser` vì sổ cái chỉ ghi thêm | Sổ cái chỉ ghi thêm (INV-01); ba cột đổi được qua XF-08: `Page`, `FolioReservationRoomId`, cùng cặp `ReferentId`, `ReferentType` khi huỷ; mọi cột khác bất biến; cho phép phân vùng hoặc lưu trữ theo năm tài chính khi giữ nguyên truy vết (GAP-32, CF-09) [CẦN XÁC NHẬN: OQ-M08-020]; cột `PaymentRef` (mã tham chiếu giao dịch, trống được) thêm ở bản 0.4.0 theo CR-01; cột `PostMode` (chế độ CMD-02 đã ghi dòng, trống nghĩa là `Normal`) thêm ở bản 0.4.2 theo CR-01 và CR-14; cột `ChargedToTime` (giờ ra đã dùng để tính tiền, chỉ ở giao dịch `ROOM_HOUR` và `EAL_OUT`, trống ở mọi giao dịch khác) thêm ở bản 0.4.5 theo CR-01 và CR-14. Giao dịch giảm giá toàn đơn (D69) là giao dịch Revenue thường có `Quantity` −1; cột `IsDiscountTrans` (snapshot của dịch vụ lúc ghi, mặc định 0, giao dịch cũ nhận 0) thêm ở bản 0.4.29 theo CR-01, CR-14 và D70. Gợi ý chỉ mục cho dạng tổng của VW-05 (BR-M08-181): (`HotelId`, `DateSystem`) kèm `ReservationId`, `UseReservationRoomId`, `Nature`, `BindingCode`, `PaymentKind`, `IsDiscountTrans`, `Total` và `TotalFirstTax`, để truy vấn khoảng 366 ngày chạy bằng quét chỉ mục; thêm chỉ mục (`HotelId`, `ReservationId`) cho dạng tổng và dạng danh sách khi có danh sách đơn mà không nêu khoảng ngày (BR-M08-180, BR-M08-185); các bộ lọc `CreatedUser`, `ServiceId`, `RoomId`, `ReferentType` của dạng danh sách (BR-M08-185) chạy trên tập đã thu hẹp bằng khoảng `DateSystem` hoặc danh sách đơn, chỉ thêm chỉ mục riêng khi đo thấy chậm; đây là gợi ý thiết kế triển khai, không phải điều kiện nghiệm thu. |
| `TransactionItem` | `Id` | `HotelId`; `TransactionId` (bắt buộc); `ProductId` (bắt buộc) | không có | AUD2: `CreatedDate`, `CreatedUser` | Chỉ có khi dịch vụ `BillType` 1; số lượng âm là dòng đối trừ hoặc điều chỉnh; không xoá (INV-01); tên đổi từ `BillItem` của bản cũ |
| `FolioSetting` | `Id` | `HotelId` | `HotelId` (mỗi khách sạn tối đa một dòng) | AUD4: `CreatedDate`, `CreatedUser`, `UpdatedDate`, `UpdatedUser` | Bảng của hợp đồng 0.4.1 (mục 2.3) để giữ CF-08, thêm ở hợp đồng 0.4.40 hai cột `MaxQuantity` (CF-43, mặc định 100) và `AllowManualHourPrice` (CF-46, mặc định tắt); thiếu dòng thì dùng 6, 100 và tắt (OQ-M08-016 đã đóng, BR-M08-203) |
| `FolioPageInfo` | `Id` | `HotelId`; `ReservationId` (bắt buộc); `FolioReservationRoomId` tới phòng-đơn của cùng đơn (trống là sổ quỹ chung) | (`HotelId`, `ReservationId`, `FolioReservationRoomId`, `Page`): mỗi bill tối đa một dòng, khoá trống tính là một giá trị | AUD4: `CreatedDate`, `CreatedUser`, `UpdatedDate`, `UpdatedUser` | Thông tin khách nhập tay của từng bill để in Phiếu thanh toán Folio (D37); không liên kết `Customer`, không sinh theo số khách; sửa được tới khi Folio đóng sổ, xoá bằng M08-F01-CLEAR_PAGE_INFO; là bản sao dữ liệu cá nhân không có khoá khách, chờ pháp chế [CẦN XÁC NHẬN: OQ-M08-026]; nhóm cột công bố qua VW-22 chỉ cho MOD-09 |
| `PartnerReceipt` | `Id` | `HotelId`; `PartnerId` (đối tác của MOD-03, PHẢI cùng `HotelId` với phiếu, INV-37); `ServiceId`; `ReversesReceiptId` tới `PartnerReceipt` khác (trống được) | `ReversesReceiptId` duy nhất có điều kiện, chỉ áp cho dòng có `ReversesReceiptId` khác trống (một phiếu bị đảo tối đa một lần; phiếu thu gốc để trống không bị ràng buộc); khoá chống lặp (`HotelId`, `RequestId`) nằm ở `CommandRequest` của nền tảng (DC-08) | AUD2: `CreatedDate`, `CreatedUser`; KHÔNG có `UpdatedDate`, `UpdatedUser` vì chỉ ghi thêm | Phiếu thu công nợ đối tác, chỉ ghi thêm (INV-01); không gắn đơn; `Kind` 0 là phiếu thu, 1 là phiếu đảo; công bố qua VW-20 |
| `PartnerReceiptAllocation` | `Id` | `HotelId`; `PartnerReceiptId` (bắt buộc); `TransactionId` tới giao dịch Receivable (bắt buộc) | (`PartnerReceiptId`, `TransactionId`) | AUD2: `CreatedDate`, `CreatedUser` | Phân bổ phiếu thu vào giao dịch Receivable; chỉ ghi thêm; phiếu đảo không có dòng phân bổ riêng; công bố qua VW-20 |

AUD2 là hai cột `CreatedDate`, `CreatedUser`; AUD4 thêm `UpdatedDate`, `UpdatedUser` (BR-M08-111). Bảng không có `Status`; `Transaction`, `TransactionItem`, `PartnerReceipt` và `PartnerReceiptAllocation` không có thao tác xoá; `FolioPageInfo` xoá bằng M08-F01-CLEAR_PAGE_INFO.

Các cột của `Transaction` (kiểu và giới hạn theo từ điển dữ liệu, bổ sung theo hợp đồng luồng mục 2.3):

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `Id` | int, tự tăng | có | không nhập | tự sinh | BR-M08-002 |
| `HotelId` | int | có | khách sạn của đơn; bất biến | từ đơn | BR-M08-001 |
| `ReservationId` | int | có | đơn đặt phòng của khách sạn | - | BR-M08-005 |
| `UseReservationRoomId` | int | không | phòng-đơn phát sinh; trống chỉ khi `RequireRoom` của loại dịch vụ là false | - | BR-M08-005, BR-M08-039 |
| `FolioReservationRoomId` | int | không | phòng-đơn chịu ghi nợ; trống là sổ quỹ chung; đổi qua chuyển Folio | theo lúc ghi | BR-M08-005, BR-M08-069 |
| `RoomId` | int | không | snapshot phòng của phòng-đơn phát sinh lúc ghi; không đổi khi đổi phòng | theo lúc ghi | BR-M08-011 |
| `ServiceId` | int | có | dịch vụ cùng khách sạn | - | BR-M08-024 |
| `ServiceName` | nvarchar(200) | có | tên dịch vụ lúc ghi; snapshot | theo dịch vụ | BR-M08-011 |
| `BindingCode` | varchar(50) | không | mã gán `HotelServiceBinding` của dịch vụ lúc ghi (`ROOM_DAY`, `ROOM_HOUR`, `EAL_IN`, `EAL_OUT`, `CANCEL_FEE`, `COMPENSATION`); trống nếu dịch vụ không được gán; bắt buộc ghi lúc post; snapshot, công bố qua VW-05 | trống | BR-M08-011, BR-M08-080 |
| `IsDiscountTrans` | bit | có | snapshot của `Service.IsDiscountTrans` lúc ghi (D70): true nghĩa là giao dịch giảm giá toàn đơn; bắt buộc ghi lúc post; không đổi về sau; công bố qua VW-05; giao dịch cũ nhận 0 | 0 | BR-M08-011, BR-M08-178 |
| `Nature` | tinyint | có | 0 Revenue, 1 Payment (gồm mọi `PaymentKind`: Payment, Deposit, Refund, Receivable); snapshot | theo dịch vụ | BR-M08-011 |
| `PaymentKind` | tinyint | không | 0 Payment, 1 Deposit, 2 Refund, 3 Receivable; trống với Revenue; snapshot (DC-05 bản 0.3.9, OQ-M08-003 đã đóng); Receivable có `Total` âm, dòng đối ứng của Đảo dấu thanh toán ngày đã đóng (`ReferentType` Edit) có `Total` dương và cộng với gốc ra 0, nên công nợ đối tác tính theo tổng `Total` có dấu (BR-M08-129, D91) | theo dịch vụ | BR-M08-009, BR-M08-011, BR-M08-129 |
| `IsCash` | bit | có | true khi dịch vụ thu hoặc chi bằng tiền mặt; snapshot (DC-05 bản 0.3.9) | false | BR-M08-011, BR-M08-018 |
| `BillType` | tinyint | có | 0 Default, 1 BillItems; snapshot | theo dịch vụ | BR-M08-011 |
| `Page` | int | có | từ 1 đến CF-08 (cận trên 99), hoặc 100 khi đã huỷ; cùng `ReservationId` và `FolioReservationRoomId` tạo thành bill (DC-15) | 1 | BR-M08-022 |
| `Price` | decimal(15,2) | có | đơn giá; giao dịch Payment mang dấu của `Total` | - | BR-M08-012 |
| `Quantity` | decimal(15,3) | có | khác 0; âm chỉ ở bốn trường hợp của BR-M08-012 | - | BR-M08-012 |
| `TaxRate` | decimal(5,3) | có | phần trăm; snapshot [LỆCH: OQ-M08-002] | theo dịch vụ | BR-M08-010 |
| `ServiceRate` | decimal(5,3) | có | phần trăm; snapshot [LỆCH: OQ-M08-002] | theo dịch vụ | BR-M08-010 |
| `DiscountRate` | decimal(15,3) | không | phần trăm từ 0 đến 100 | 0 | BR-M08-042 |
| `DiscountPrice` | decimal(15,2) | không | số tiền chiết khấu nhập | 0 | BR-M08-042 |
| `TotalDiscount` | decimal(15,2) | có | chiết khấu thực áp dụng, có dấu của Giá × Số lượng | 0 | BR-M08-010 |
| `TotalFirstTax` | decimal(15,2) | có | giá gốc thuần sau chiết khấu, trước thuế và phí | - | BR-M08-010 |
| `TotalService` | decimal(15,2) | có | phí dịch vụ | 0 | BR-M08-010 |
| `TotalTax` | decimal(15,2) | có | thuế | 0 | BR-M08-010 |
| `Total` | decimal(15,2) | có | bằng `TotalFirstTax` cộng `TotalService` cộng `TotalTax`; mang dấu theo BR-M08-009 | - | BR-M08-004, BR-M08-009 |
| `IsNET` | bit | có | true là giá đã gồm thuế và phí; snapshot | theo dịch vụ | BR-M08-010, BR-M08-011 |
| `ReferentId` | int | không | giao dịch liên quan (huỷ hoặc điều chỉnh) | trống | BR-M08-048, BR-M08-061 |
| `ReferentType` | tinyint | không | 0 Cancel, 1 CreateCancel, 2 Edit, 3 Replace (thêm ở bản 0.4.9 theo CR-01, dữ liệu cũ không đổi) | trống | BR-M08-048, BR-M08-061, BR-M08-155 |
| `DateSystem` | datetime2 | có | ngày hệ thống lúc commit; kiểu datetime2 nhưng lưu giờ 00:00:00 và mọi so sánh ngày của module (lọc, khoảng ngày, ngày bằng ngày hệ thống) theo phần ngày | ngày hệ thống | BR-M08-007 |
| `ShiftId` | int | không | ca đang mở lúc ghi; trống với Revenue | trống | BR-M08-018 |
| `PaymentRef` | nvarchar(50) | có khi `Service.RequirePaymentRef` của dịch vụ là true lúc ghi (kiểm ở GATE-09, BR-M08-188), ngược lại không | mã tham chiếu chuyển khoản hoặc máy POS; chỉ nhập cho giao dịch `Nature` Payment; từ 1 đến 50 ký tự sau khi cắt khoảng trắng đầu và cuối khi có giá trị; cảnh báo mềm khi trùng (`HotelId`, `ServiceId`, `PaymentRef`); công bố qua VW-05; giao dịch ghi trước bản 0.15 có thể trống | trống | BR-M08-118, BR-M08-188 |
| `PostMode` | tinyint | không | chế độ CMD-02 đã ghi dòng: 0 `Normal`, 1 `Adjustment`; trống nghĩa là `Normal` (bản ghi trước hợp đồng 0.4.2, CR-14); bất biến sau khi ghi; công bố qua VW-05 | 0 | BR-M08-137 |
| `HasRealCash` | bit | có | mặc định 1; bằng 0 chỉ với dòng đảo dấu của Huỷ giao dịch (CMD-03) hoặc dòng đối ứng của Đảo dấu thanh toán ở M08-F08 (CMD-02 chế độ `Adjustment`) khi giao dịch gốc `IsCash` thuộc ca đã đóng và người thực hiện xác nhận không có tiền mặt thật di chuyển (cờ theo từng giao dịch gốc: CMD-03 nhận danh sách cặp (mã giao dịch, `HasRealCash`), hợp đồng 0.4.43); dòng vẫn mang `ShiftId` của ca đang mở của người thực hiện nhưng MOD-10 không đưa vào tiền kỳ vọng của ca đó; giao dịch cũ nhận 1 (CR-14); bất biến sau khi ghi (INV-01); công bố qua VW-05 (hợp đồng 0.4.40, D89) | 1 | BR-M08-193 |
| `ChargedToTime` | datetime2 | không | giờ ra đã dùng để tính tiền (UTC+7); chỉ ghi cho giao dịch `ROOM_HOUR` và `EAL_OUT`, trống ở mọi giao dịch khác và ở bản ghi cũ (CR-14); bất biến sau khi ghi (INV-01); công bố qua VW-05 và VW-06 | trống | BR-M08-138 |
| `TaxFormulaVersion` | int | không | 1 cho công thức hiện hành; trống đọc là 1 | 1 | BR-M08-011 |
| `Note` | nvarchar(500) | không | tối đa 500 ký tự | trống | BR-M08-046, BR-M08-048 |
| `CreatedDate` | datetime2 | có | thời điểm ghi thật, khác `DateSystem` | thời điểm ghi | BR-M08-007 |
| `CreatedUser` | int, mã người dùng của core | có | người ghi | người đang đăng nhập | BR-M08-002 |

Các cột của `TransactionItem`: `Id` (int, tự tăng); `HotelId` (int, bất biến); `TransactionId` (int, có); `ProductId` (int, có); `ProductName` (nvarchar(200), snapshot tên sản phẩm lúc bán, DC-05 bản 0.3.9); `WarehouseId` (int, trống được; snapshot kho của dòng bán chép từ `Service.WarehouseId`, trống thì `Warehouse.Id` của kho `KHO_CHINH`, trống nữa khi khách sạn không có kho này, bất biến, hợp đồng 0.4.46 và 0.4.47, BR-M08-225); `Quantity` (decimal(10,3), có, âm khi đối trừ hoặc điều chỉnh); `Price` (decimal(15,2), có); `Total` (decimal(15,2), có, bằng Giá × Số lượng làm tròn đồng); `CreatedDate`, `CreatedUser` (có). Quy tắc: BR-M08-044, BR-M08-049, BR-M08-062, BR-M08-225.

Các cột của `FolioPageInfo` (thông tin khách nhập tay của một bill, D37):

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `Id` | int, tự tăng | có | không nhập | tự sinh | BR-M08-112 |
| `HotelId` | int | có | khách sạn của đơn; bất biến | từ đơn | BR-M08-001 |
| `ReservationId` | int | có | đơn của khách sạn đã chọn | - | BR-M08-112 |
| `FolioReservationRoomId` | int | không | phòng-đơn của Folio; trống là sổ quỹ chung | - | BR-M08-112 |
| `Page` | int | có | từ 1 đến CF-08 | - | BR-M08-112 |
| `ReceiverName` | nvarchar(200) | không | tên người nhận bill; cắt khoảng trắng | trống | BR-M08-112 |
| `ReceiverAddress` | nvarchar(500) | không | địa chỉ; cắt khoảng trắng | trống | BR-M08-112 |
| `ReceiverTaxCode` | nvarchar(20) | không | mã số thuế; cắt khoảng trắng | trống | BR-M08-112 |
| `ReceiverPhone` | nvarchar(20) | không | điện thoại; cắt khoảng trắng | trống | BR-M08-112 |
| `ReceiverEmail` | nvarchar(100) | không | đúng định dạng email nếu có; cắt khoảng trắng | trống | BR-M08-112 |
| `Note` | nvarchar(500) | không | ghi chú của bill; cắt khoảng trắng | trống | BR-M08-112 |
| `CreatedDate`, `CreatedUser`, `UpdatedDate`, `UpdatedUser` | datetime2 và int, mã người dùng của core | có và không | audit AUD4; `UpdatedDate`, `UpdatedUser` trống đến lần sửa đầu tiên | thời điểm và người ghi | BR-M08-112 |

Các cột của `FolioSetting` (cấu hình của khách sạn, mỗi khách sạn tối đa một dòng, BR-M08-111 và BR-M08-203):

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `Id` | int, tự tăng | có | không nhập | tự sinh | BR-M08-111 |
| `HotelId` | int | có | khách sạn đã chọn; bất biến; duy nhất | khách sạn đã chọn | BR-M08-111 |
| `MaxPage` | int | có | số nguyên từ 1 đến 99 (CF-08) | 6 | BR-M08-109, BR-M08-110 |
| `MaxQuantity` | decimal(15,3) | có | từ 1 đến 9,999.999, tối đa 3 chữ số thập phân (CF-43) | 100 | BR-M08-195, BR-M08-203 |
| `AllowManualHourPrice` | bit | có | bật hoặc tắt (CF-46) | tắt | BR-M08-202, BR-M08-203 |
| `CreatedDate`, `CreatedUser`, `UpdatedDate`, `UpdatedUser` | datetime2 và int, mã người dùng của core | có và không | audit AUD4; `UpdatedDate`, `UpdatedUser` trống đến lần sửa đầu tiên; lệnh lưu so `ExpectedUpdatedDate` với `UpdatedDate` (trống thì `CreatedDate`) | thời điểm và người ghi | BR-M08-111, BR-M08-212 |

Các cột của `PartnerReceipt` (phiếu thu công nợ đối tác, chỉ ghi thêm):

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `Id` | int, tự tăng | có | không nhập | tự sinh | BR-M08-128 |
| `HotelId` | int | có | khách sạn đã chọn; bất biến | khách sạn đã chọn | BR-M08-127 |
| `PartnerId` | int | có | đối tác khác đối tác mặc định Khách lẻ và cùng `HotelId` với phiếu (INV-37) | - | BR-M08-127 |
| `ServiceId` | int | có | dịch vụ Payment không `IsCash`, cùng khách sạn | - | BR-M08-131 |
| `Kind` | tinyint | có | 0 phiếu thu, 1 phiếu đảo | 0 | BR-M08-128 |
| `Amount` | decimal(15,2) | có | số nguyên đồng lớn hơn 0, luôn dương | - | BR-M08-131 |
| `PaymentRef` | nvarchar(50) | có khi `Service.RequirePaymentRef` của dịch vụ là true lúc ghi (BR-M08-188), ngược lại không | mã tham chiếu chuyển khoản; từ 1 đến 50 ký tự sau khi cắt khoảng trắng đầu và cuối khi có giá trị; phiếu đảo không có mã | trống | BR-M08-131, BR-M08-192 |
| `ReversesReceiptId` | int | không | chỉ có ở phiếu đảo; trỏ phiếu thu bị đảo | trống | BR-M08-134 |
| `Note` | nvarchar(500) | không | ghi chú; lý do ở phiếu đảo | trống | BR-M08-134 |
| `DateSystem` | datetime2 | có | ngày hệ thống lúc commit; lưu giờ 00:00:00 và so sánh theo phần ngày như `Transaction.DateSystem` | ngày hệ thống | BR-M08-128 |
| `CreatedDate`, `CreatedUser` | datetime2 và int, mã người dùng của core | có | audit AUD2 | thời điểm và người ghi | BR-M08-128 |

Các cột của `PartnerReceiptAllocation`: `Id` (int, tự tăng); `HotelId` (int, bất biến); `PartnerReceiptId` (int, có); `TransactionId` (int, có, giao dịch Receivable của cùng đối tác); `Amount` (decimal(15,2), có, lớn hơn 0 và không vượt phần còn nợ của giao dịch; dòng phân bổ 0 không ghi, BR-M08-221); `CreatedDate`, `CreatedUser` (có). Quy tắc: BR-M08-132, BR-M08-133.

Cột công bố cho module khác. VW-05 (Sổ giao dịch) công bố mọi cột trên của `Transaction` và `TransactionItem`, gồm tiền, dấu, `Nature`, `PaymentKind`, `IsCash`, `BindingCode`, `IsDiscountTrans`, `ShiftId`, `Page`, Folio, `ReferentId`, `ReferentType`, `UseReservationRoomId`, `PaymentRef`, `DateSystem`, `ChargedToTime`, `PostMode`, `HasRealCash` (từ bản 0.4.40), người tạo (`CreatedUser`) và thời điểm tạo (`CreatedDate`); lọc và phân trang theo Folio, trang, dịch vụ, `UseReservationRoomId`, `PostMode`, và cho các kiểm NA của GATE-05 và của XF-33: `DateSystem` (một ngày), `IsCash`, `ShiftId` (kể cả trống), cùng dạng đếm và tổng `Total` gom theo `ShiftId` (BR-M08-172; từ bản 0.4.44 dạng gom theo `ShiftId` nhận thêm `ServiceId` kèm `ServiceName` làm chiều tuỳ chọn của khoá nhóm, BR-M08-205); từ bản 0.4.37 (D84) dạng danh sách lọc thêm theo khoảng `DateSystem`, `Nature`, `PaymentKind`, danh sách `ServiceId`, `CreatedUser`, `ReservationId`, `RoomId` và `ReferentType`, và công bố rõ hai cột `Price` (đơn giá) và `TotalDiscount` (tổng chiết khấu của dòng) (BR-M08-185, BR-M08-186). VW-06 (Số dư và tiền phòng) công bố `Balance` theo Folio, theo bill và theo đơn, tổng `Total` có dấu của các giao dịch Receivable hiệu lực của đơn (từ bản 0.4.40; có dấu từ hợp đồng 0.4.43), cờ `EverHadReceivable` (đơn từng có giao dịch Receivable nào, kể cả đã đảo dấu hoặc huỷ; từ bản 0.4.45), tổng `Total` của các giao dịch `ROOM_HOUR` hiệu lực của phòng-đơn là cột `RoomHourTotal` (từ bản 0.4.44), trạng thái đã ghi đủ tiền phòng của phòng-đơn, trạng thái đóng sổ của Folio, số giao dịch còn hiệu lực và giờ ra đã dùng để tính tiền theo `UseReservationRoomId`; tham số `AsOfDate` chỉ áp cho `Balance` (BR-M08-101). VW-20 (Thu công nợ đối tác) công bố `PartnerReceipt`, `PartnerReceiptAllocation`, công nợ còn lại, dư chưa phân bổ, bốn thẻ tuổi nợ và phần còn nợ của từng giao dịch Receivable, với tham số `AsOfDate` (BR-M08-135). VW-22 (Bill của đơn) công bố mỗi bill kèm nhóm cột thông tin khách của `FolioPageInfo`, nhóm cột này chỉ MOD-09 đọc, và cờ `HasDeposit` (từ bản 0.4.44) của bill (BR-M08-126). `FolioSetting` là nội bộ, đọc qua chức năng M08-F10. Cột khác đổi tự do (CR-01).

