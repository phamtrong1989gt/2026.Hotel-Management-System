---
part_of: MOD-12
file: 05_du-lieu.md
kind: data
read_first: 00_index.md
---
## 5. Dữ liệu

| Bảng | Khoá chính | Tham chiếu | Ràng buộc duy nhất | Audit | Ghi chú |
|---|---|---|---|---|---|
| `StockMovement` | `Id` | `HotelId` tham chiếu `Hotel.Id` (bắt buộc); `ProductId` tham chiếu `Product.Id` (bắt buộc, cùng `HotelId`); `ReferenceTransactionItemId` tham chiếu `TransactionItem.Id` (trống được, chỉ có với dòng tự sinh, cùng `HotelId`); `WarehouseId` tham chiếu `Warehouse.Id` của MOD-02 (bắt buộc, cùng `HotelId`); `TransferId` tham chiếu `StockTransfer.Id` (trống được, chỉ có với hai dòng của phiếu chuyển kho) | (`Type`, `ReferenceTransactionItemId`) khi `ReferenceTransactionItemId` không trống; dòng thủ công không bị ràng buộc | AUD2 | Bảng log do MOD-12 làm chủ, chỉ ghi thêm (BR-M12-002). Cột công bố qua VW-13: `Id`, `HotelId`, `ProductId`, `WarehouseId`, `Type`, `Quantity`, `Date`, `ReferenceTransactionItemId`, `TransferId`, `Note`, `CreatedDate`, `CreatedUser`; VW-13 còn trả tồn tính ra (cộng các kho đã chọn, hoặc theo từng kho) và Tình trạng (BR-M12-019) theo (`HotelId`, `ProductId`, danh sách kho, ngày tra); từ hợp đồng 0.4.43 VW-13 có thêm dạng tổng Nhập, Xuất, Điều chỉnh theo (`ProductId`, `Type`) cho khoảng tối đa 366 ngày (BR-M12-045); không có cột nội bộ. Chỉ mục (`HotelId`, `WarehouseId`, `ProductId`, `Date`) cho tính tồn từng kho và lọc, chỉ mục (`HotelId`, `ProductId`, `Date`) cho tồn cộng các kho (BR-M12-003); chỉ mục thứ hai (`HotelId`, `Date`) cho các kiểm theo ngày của cổng (BR-M12-044, BR-M12-065, BR-M12-066, BR-M12-069). Số dòng tham chiếu một sản phẩm là đầu vào của hàm đếm tham chiếu DC-12 khi MOD-02 xoá sản phẩm |
| `StockCount` | `Id` | `HotelId` tham chiếu `Hotel.Id` (bắt buộc); `WarehouseId` tham chiếu `Warehouse.Id` của MOD-02 (bắt buộc, cùng `HotelId`, bất biến, BR-M12-082) | - | AUD4 | Bảng của mục 2.3 hợp đồng 0.4.1, đầu phiếu kiểm kê, do MOD-12 làm chủ; trạng thái theo SM-10 (BR-M12-049); số phiếu là `Id`. Phiếu không phải sổ cái: chỉ phiếu Nháp sửa và xoá được (BR-M12-050). Cột công bố qua VW-13 (trạng thái, người lập, người gửi, người duyệt hoặc từ chối và thời điểm): `Id`, `HotelId`, `WarehouseId`, `Status`, `CountDate`, `CreatedDate`, `CreatedUser`, `SubmittedUser`, `SubmittedDate`, `ResolvedUser`, `ResolvedDate`; cột còn lại là nội bộ. Cột lọc thường xuyên: `HotelId`, `Status`, `CountDate`. `UpdatedDate` cùng `Status` là dấu so sánh-rồi-ghi của phiếu (BR-M12-073) |
| `StockCountLine` | `Id` | `StockCountId` tham chiếu `StockCount.Id` (bắt buộc); `HotelId` (bằng `HotelId` của phiếu); `ProductId` tham chiếu `Product.Id` (bắt buộc, cùng `HotelId`); `StockMovementId` tham chiếu `StockMovement.Id` (trống được, chỉ có khi dòng Đã ghi) | (`StockCountId`, `ProductId`) | AUD4 | Bảng mới của bản 0.4.0, mỗi dòng một sản phẩm của phiếu. Cột công bố qua VW-13: `StockCountId`, `HotelId`, `ProductId`, `ExpectedStock`, `CountedQuantity`, `UnitPrice`, `Difference`, `Result`, `StockMovementId`; cột còn lại là nội bộ. `ProductId` là khoá ngoại tới `Product`, nên hàm đếm tham chiếu DC-12 đếm cả bảng này khi MOD-02 xoá sản phẩm |
| `StockTransfer` | `Id` | `HotelId` tham chiếu `Hotel.Id` (bắt buộc); `FromWarehouseId` và `ToWarehouseId` tham chiếu `Warehouse.Id` của MOD-02 (bắt buộc, cùng `HotelId`, khác nhau); `ProductId` tham chiếu `Product.Id` (bắt buộc, cùng `HotelId`) | - | AUD2 | Bảng của mục 2.3 hợp đồng 0.4.46 (D93), phiếu chuyển kho một sản phẩm, chỉ ghi thêm (BR-M12-088); mỗi phiếu có đúng hai dòng `StockMovement` mang `TransferId` bằng `Id` của phiếu. Tên cột kho nguồn, kho đích khớp mục 2.3 hợp đồng 0.4.47. Cột công bố qua VW-13: `Id`, `HotelId`, `FromWarehouseId`, `ToWarehouseId`, `ProductId`, `Quantity`, `Date`, `Note`, `CreatedDate`, `CreatedUser`. Chỉ mục (`HotelId`, `Date`) cho danh sách phiếu |
| `StockSetting` | `Id` | `HotelId` tham chiếu `Hotel.Id` (bắt buộc) | `HotelId` (một dòng mỗi khách sạn) | AUD4 | Bảng của mục 2.3 hợp đồng 0.4.1, cấu hình CF-21 (BR-M12-062). Không có dòng nghĩa là không có ngưỡng (CR-07). Không công bố qua khung nhìn nào |

AUD2 là hai cột `CreatedDate`, `CreatedUser` của bảng log chỉ ghi thêm (`StockMovement`, `StockTransfer`) (quy ước của từ điển dữ liệu: bảng log và sự kiện không có `UpdatedDate`, `UpdatedUser`; BR-M12-008). AUD4 là bốn cột `CreatedDate`, `CreatedUser`, `UpdatedDate`, `UpdatedUser` của bảng sửa được, dùng cho `StockCount`, `StockCountLine` và `StockSetting`. Không có bảng, cột hay bộ nhớ nào lưu tồn làm nguồn sự thật (BR-M12-003); bảng đệm dựng lại được chỉ theo BR-M12-064. Chủ của `StockMovement`, `StockCount`, `StockCountLine`, `StockTransfer` và `StockSetting` là MOD-12; bảng `Warehouse` (danh mục kho, Kho chính là `Code` `KHO_CHINH`) do MOD-02 làm chủ và MOD-12 chỉ đọc qua VW-07; module khác không ghi các bảng của MOD-12, chỉ đọc qua VW-13. Dòng Export và Import tự sinh do MOD-12 ghi khi nhận EV-05 và EV-06 (mục 2.1 của hợp đồng luồng).

Cột của `StockMovement` (theo từ điển dữ liệu, Phần B.6):

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `Id` | int, tự tăng | có | - | tự sinh | Không nhập |
| `HotelId` | int | có | tham chiếu `Hotel.Id`; bằng `HotelId` của sản phẩm | khách sạn đang chọn hoặc `HotelId` của phong bì sự kiện | BR-M12-001 |
| `ProductId` | int | có | tham chiếu `Product.Id`; sản phẩm có `UseWarehouse` true tại lúc ghi | - | BR-M12-005 |
| `WarehouseId` | int | có | tham chiếu `Warehouse.Id` của MOD-02, cùng `HotelId`; dòng thủ công chỉ vào kho đang Sử dụng, trừ Adjustment của phiếu đã lập (BR-M12-082) và Export của Chuyển kho ở kho nguồn đã ngừng (BR-M12-086); dòng tự sinh theo kho của sự kiện (trống là Kho chính); dữ liệu cũ nhận Kho chính | Kho chính | BR-M12-080, BR-M12-085 |
| `Type` | tinyint | có | 0 Import; 1 Export; 2 Adjustment | - | BR-M12-004 |
| `Quantity` | decimal(10,3) | có | Import và Export lớn hơn 0; Adjustment khác 0; tối đa 9,999,999.999 theo giá trị tuyệt đối | - | BR-M12-004 |
| `Date` | datetime2, ngày thuần | có | bằng ngày hệ thống tại lúc ghi | ngày hệ thống | BR-M12-006 |
| `ReferenceTransactionItemId` | int | không | trống với dòng thủ công; có giá trị với dòng tự sinh | trống | BR-M12-010 |
| `TransferId` | int | không | tham chiếu `StockTransfer.Id`; chỉ có với hai dòng của phiếu chuyển kho (một Export, một Import) | trống | BR-M12-010, BR-M12-087 |
| `Note` | nvarchar(500) | không | tối đa 500 ký tự; bắt buộc với Adjustment | trống | BR-M12-033 |
| `CreatedDate` | datetime2 | có | giờ Việt Nam UTC+7 | thời điểm ghi | BR-M12-008 |
| `CreatedUser` | int, mã người dùng của core | có, trừ dòng tự sinh nhận từ phong bì thiếu người thực hiện (cột cho phép NULL chỉ ở trường hợp này) | - | người thực hiện | BR-M12-008, BR-M12-079 |

Cột của `StockCount` (bảng của mục 2.3 hợp đồng 0.4.1, trạng thái theo SM-10; tên cột công bố qua VW-13 do người viết đặt [CẦN XÁC NHẬN: OQ-M12-011]):

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `Id` | int, tự tăng | có | - | tự sinh | Không nhập |
| `HotelId` | int | có | tham chiếu `Hotel.Id`; bất biến sau khi tạo | khách sạn đang chọn | BR-M12-001 |
| `WarehouseId` | int | có | tham chiếu `Warehouse.Id` của MOD-02, cùng `HotelId`; chọn khi lập phiếu; bất biến sau khi tạo; dữ liệu cũ nhận Kho chính | Kho chính | BR-M12-080, BR-M12-082 |
| `Status` | tinyint | có | 0 Draft; 1 PendingApproval; 2 Posted; 3 Rejected | 0 | BR-M12-049 |
| `CountDate` | datetime2, ngày thuần | có | ngày hệ thống lúc lập phiếu | ngày hệ thống | BR-M12-051 |
| `Reason` | nvarchar(400) | có | từ 1 đến 400 ký tự | - | BR-M12-033 |
| `SubmittedUser` | int, mã người dùng của core | không | người bấm Ghi phiếu làm phiếu sang Chờ duyệt | trống | BR-M12-053 |
| `SubmittedDate` | datetime2 | không | thời điểm phiếu sang Chờ duyệt | trống | BR-M12-053 |
| `ThresholdAtSubmit` | decimal(15,2) | không | CF-21 lúc phiếu sang Chờ duyệt | trống | BR-M12-053, BR-M12-062 |
| `ResolvedUser` | int, mã người dùng của core | không | người duyệt hoặc từ chối | trống | BR-M12-059 |
| `ResolvedDate` | datetime2 | không | thời điểm duyệt hoặc từ chối | trống | BR-M12-060, BR-M12-061 |
| `ResolveNote` | nvarchar(500) | không | ghi chú duyệt hoặc lý do từ chối | trống | BR-M12-060, BR-M12-061 |
| `CreatedDate` | datetime2 | có | giờ Việt Nam UTC+7 | thời điểm lập phiếu | BR-M12-007 |
| `CreatedUser` | int, mã người dùng của core | có | người lập | người đang đăng nhập | BR-M12-008 |
| `UpdatedDate` | datetime2 | không | giờ Việt Nam UTC+7; đặt khi phiếu hoặc một dòng của phiếu đổi và luôn lớn hơn giá trị cũ; là dấu so sánh-rồi-ghi của phiếu (`ExpectedUpdatedDate` của lệnh) | trống | BR-M12-007, BR-M12-073 |
| `UpdatedUser` | int, mã người dùng của core | không | người sửa gần nhất | trống | BR-M12-008 |

Cột của `StockCountLine` (bảng của mục 2.3 hợp đồng 0.4.1; tên cột do người viết đặt, OQ-M12-011):

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `Id` | int, tự tăng | có | - | tự sinh | Không nhập |
| `StockCountId` | int | có | tham chiếu `StockCount.Id` | - | BR-M12-049 |
| `HotelId` | int | có | bằng `HotelId` của phiếu và của sản phẩm | `HotelId` của phiếu | BR-M12-001 |
| `ProductId` | int | có | tham chiếu `Product.Id`; sản phẩm có `UseWarehouse` true; duy nhất trong phiếu | - | BR-M12-030, BR-M12-052 |
| `ExpectedStock` | decimal(15,3) | có | tồn lúc bắt đầu đếm; có thể âm | tồn lúc thêm dòng | BR-M12-052 |
| `CountedQuantity` | decimal(10,3) | không | từ 0 đến 9,999,999.999; trống đến khi người dùng nhập; bắt buộc khi ghi | trống | BR-M12-031 |
| `UnitPrice` | decimal(15,2) | có | `Product.Price` hệ thống chép vào dòng lúc thêm dòng, chép lại cùng `ExpectedStock` khi Lấy lại tồn hoặc Xác nhận tồn mới; dữ liệu cũ chép `Product.Price` lúc chuyển dữ liệu | `Product.Price` lúc thêm dòng | BR-M12-053, BR-M12-081 |
| `Result` | tinyint | có | 0 NotPosted; 1 Posted; 2 Matched; 3 StockChanged; 4 Skipped (Bỏ qua do sản phẩm không còn theo dõi kho, hợp đồng 0.4.43) | 0 | BR-M12-054, BR-M12-055 |
| `StockAtPosting` | decimal(15,3) | không | tồn đọc dưới khoá `Product` ở lần ghi gần nhất | trống | BR-M12-054 |
| `Difference` | decimal(15,3) | không | số đếm trừ tồn lúc ghi | trống | BR-M12-054 |
| `StockMovementId` | int | không | tham chiếu `StockMovement.Id`; chỉ có khi `Result` là 1 | trống | BR-M12-035 |
| `ResultMessage` | nvarchar(500) | không | thông điệp của lần ghi gần nhất | trống | BR-M12-054 |
| `Note` | nvarchar(400) | không | ghi chú riêng của dòng | trống | BR-M12-033 |
| `CreatedDate` | datetime2 | có | giờ Việt Nam UTC+7 | thời điểm thêm dòng | BR-M12-007 |
| `CreatedUser` | int, mã người dùng của core | có | người thêm dòng | người đang đăng nhập | BR-M12-008 |
| `UpdatedDate` | datetime2 | không | giờ Việt Nam UTC+7 | trống | BR-M12-007 |
| `UpdatedUser` | int, mã người dùng của core | không | người sửa gần nhất | trống | BR-M12-008 |

Cột của `StockTransfer` (bảng của mục 2.3 hợp đồng 0.4.46; chỉ ghi thêm, AUD2):

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `Id` | int, tự tăng | có | số phiếu; bằng `TransferId` của hai dòng kho | tự sinh | BR-M12-087 |
| `HotelId` | int | có | tham chiếu `Hotel.Id`; bằng `HotelId` của sản phẩm và của hai kho | khách sạn đang chọn | BR-M12-001 |
| `FromWarehouseId` | int | có | kho nguồn, tham chiếu `Warehouse.Id`, đang Sử dụng hoặc đã Ngừng sử dụng lúc ghi | - | BR-M12-086 |
| `ToWarehouseId` | int | có | kho đích, tham chiếu `Warehouse.Id`, đang Sử dụng lúc ghi, khác kho nguồn | - | BR-M12-086 |
| `ProductId` | int | có | tham chiếu `Product.Id`; sản phẩm có `UseWarehouse` true và `Status` true tại lúc ghi | - | BR-M12-086 |
| `Quantity` | decimal(10,3) | có | lớn hơn 0; tối đa 9,999,999.999; không lớn hơn tồn kho nguồn lúc ghi | - | BR-M12-004, BR-M12-086 |
| `Date` | datetime2, ngày thuần | có | bằng ngày hệ thống tại lúc ghi | ngày hệ thống | BR-M12-006, BR-M12-087 |
| `Note` | nvarchar(500) | không | tối đa 500 ký tự | trống | BR-M12-087 |
| `CreatedDate` | datetime2 | có | giờ Việt Nam UTC+7 | thời điểm ghi | BR-M12-008 |
| `CreatedUser` | int, mã người dùng của core | có | người bấm Lưu | người đang đăng nhập | BR-M12-008 |

Cột của `StockSetting` (mục 2.3 hợp đồng 0.4.1: `HotelId`, `CountApprovalThreshold`, cột audit, tối đa một dòng mỗi khách sạn; OQ-M12-009 đã đóng):

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `Id` | int, tự tăng | có | - | tự sinh | Không nhập |
| `HotelId` | int | có | tham chiếu `Hotel.Id`; duy nhất | khách sạn đang chọn | BR-M12-001, BR-M12-062 |
| `CountApprovalThreshold` | decimal(15,2) | không | số nguyên đồng từ 0 trở lên, tối đa 13 chữ số; trống là không có ngưỡng (CF-21) | trống | BR-M12-062 |
| `CreatedDate` | datetime2 | có | giờ Việt Nam UTC+7 | thời điểm tạo dòng | BR-M12-007 |
| `CreatedUser` | int, mã người dùng của core | có | người tạo dòng | người đang đăng nhập | BR-M12-008 |
| `UpdatedDate` | datetime2 | không | giờ Việt Nam UTC+7 | trống | BR-M12-007 |
| `UpdatedUser` | int, mã người dùng của core | không | người đổi ngưỡng gần nhất | trống | BR-M12-062 |

