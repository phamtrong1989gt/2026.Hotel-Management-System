---
id: PLAN-MOD-12
type: plan
module: MOD-12
title: Kế hoạch code MOD-12 Kho tối thiểu
version: 0.1
status: draft
srs_version: 0.11
contract: SRS-FLOWS@0.4.47
updated: 2026-11-20
---
# Kế hoạch code MOD-12 Kho tối thiểu

Giả định công nghệ (người dùng đồng ý, ghi để người đọc không hiểu thành yêu cầu của SRS): backend .NET 10 theo kiến trúc modular monolith, mỗi MOD là một module có ranh giới dữ liệu và giao diện công bố qua khung nhìn VW, lệnh CMD, sự kiện EV, cổng GATE; giao diện Angular 21 trở lên; cơ sở dữ liệu quan hệ có giao dịch và khoá mức dòng; một cơ sở dữ liệu cho một công ty nhiều khách sạn, mọi truy vấn kèm `HotelId`; đăng nhập, phân quyền theo mã hành động và nhật ký `AuditLog` do core của người dùng cung cấp qua một giao diện (adapter), chưa gắn cách core thực hiện. Mọi tên điểm vào API ở mục 3 là đề xuất. MOD-12 gồm nhiều kho và Chuyển kho (M12-F07) từ hợp đồng 0.4.46 (D93): sổ tồn tính theo (kho, sản phẩm), `StockMovement.WarehouseId` bắt buộc; danh mục kho `Warehouse` do MOD-02 làm chủ, MOD-12 chỉ đọc qua VW-07.

## 1. Tóm tắt

| Mục | Nội dung |
|---|---|
| Tầng và đợt | Tầng 3 (Vệ tinh), đợt xây dựng 4 theo `00_danh-sach-module.md`; làm sau MOD-08 (đợt 3) vì nhận EV-05 và EV-06 đồng bộ trong giao dịch ghi tiền, và sau MOD-11 vì cần ngày hệ thống |
| Phụ thuộc xuống | MOD-01 (VW-10 đơn vị tính), MOD-02 (VW-07 sản phẩm, cờ `UseWarehouse`, `Price`, kho `Warehouse`, CF-12, CF-31), MOD-08 (VW-05, nhận EV-05 và EV-06), MOD-11 (VW-01, VW-14) |
| Module phụ thuộc vào module này | MOD-15 đọc VW-13 (báo cáo tồn kho M15-F09 và kiểm soát nội bộ); MOD-08 gọi bộ xử lý EV-05 và EV-06 trong giao dịch của nó (CR-05); MOD-11 chạy kiểm của MOD-12 ở GATE-05, GATE-06 và Rà soát dữ liệu (XF-33); MOD-14 nhận EV-13 |
| Số liệu | 7 chức năng (M12-F01 đến M12-F07; README và `00_danh-sach-module.md` còn ghi 6, thiếu F07), 89 BR, 168 AC, 31 OQ trong đó 9 mở; 15 mã hành động; 5 bảng do MOD-12 làm chủ |
| Mức rủi ro | Cao. Lý do: bộ xử lý EV-05 và EV-06 chạy đồng bộ trong giao dịch ghi tiền của MOD-08 nên lỗi hoặc chờ khoá của MOD-12 làm hỏng cả luồng thu tiền; thứ tự khoá `Product` theo `ProductId` tăng dần; phiếu kiểm kê nhiều giao dịch có so sánh-rồi-ghi; tồn tính ra từ sổ phải chạy nhanh khi sổ lớn |
| Không làm | Không đặt hàng, FIFO, giá vốn, lô và hạn dùng (EP-07 giữ chỗ); không chặn bán khi thiếu tồn (GAP-09); không quy đổi đơn vị; không phiếu nhập hoặc chuyển nhiều dòng; không kho riêng cho tủ minibar (OQ-M12-013); không xuất file hay in; bốn kiểm toàn vẹn kho chỉ đọc và báo (BR-M12-065) |

## 2. Mô hình dữ liệu cần cài

Mọi bảng có `HotelId` bất biến; mọi dòng kho cùng `HotelId` với sản phẩm và kho (INV-16). Không có bảng, cột hay bộ nhớ nào lưu tồn làm nguồn sự thật (BR-M12-003, INV-09).

| Bảng | Cột chính và ràng buộc | Khoá duy nhất hoặc chỉ mục bắt buộc | Nguồn mã | Ghi chú cài đặt |
|---|---|---|---|---|
| `StockMovement` | `Id`, `HotelId`, `ProductId`, `WarehouseId` (bắt buộc, kho cùng `HotelId`), `Type` (0 Import, 1 Export, 2 Adjustment), `Quantity` decimal(10,3) (Import và Export lớn hơn 0, Adjustment khác 0, tối đa 9,999,999.999 theo giá trị tuyệt đối), `Date` (ngày thuần, bằng ngày hệ thống lúc ghi), `ReferenceTransactionItemId` (trống ở dòng thủ công), `TransferId` (chỉ ở hai dòng của phiếu chuyển kho), `Note` (tối đa 500, bắt buộc với Adjustment), `CreatedDate`, `CreatedUser` (cho phép trống chỉ với dòng tự sinh nhận phong bì thiếu người thực hiện, BR-M12-079) | Duy nhất (`Type`, `ReferenceTransactionItemId`) khi `ReferenceTransactionItemId` không trống; chỉ mục (`HotelId`, `WarehouseId`, `ProductId`, `Date`) cho tồn từng kho; chỉ mục (`HotelId`, `ProductId`, `Date`) cho tồn cộng các kho; chỉ mục (`HotelId`, `Date`) cho kiểm theo ngày của cổng | `05_du-lieu.md`; BR-M12-002 đến BR-M12-010, BR-M12-080 | Bảng log chỉ ghi thêm (INV-01): không có đường sửa hay xoá trong ứng dụng, nên cài bằng quyền cơ sở dữ liệu chỉ INSERT. Cột công bố qua VW-13 liệt kê ở `05_du-lieu.md`. Export lưu số dương và trừ khi tính tồn (GAP-09) |
| `StockCount` | `Id` (số phiếu), `HotelId`, `WarehouseId` (bất biến), `Status` (0 Draft, 1 PendingApproval, 2 Posted, 3 Rejected), `CountDate` (ngày hệ thống lúc lập), `Reason` (1 đến 400 ký tự), `SubmittedUser`, `SubmittedDate`, `ThresholdAtSubmit` decimal(15,2), `ResolvedUser`, `ResolvedDate`, `ResolveNote` (tối đa 500), audit AUD4 | Chỉ mục (`HotelId`, `Status`, `CountDate`) | `05_du-lieu.md`; BR-M12-049, BR-M12-051, BR-M12-073, BR-M12-082 | `Status` cùng `UpdatedDate` là dấu so sánh-rồi-ghi (`ExpectedStatus`, `ExpectedUpdatedDate`); `UpdatedDate` đặt khi phiếu hoặc một dòng đổi và luôn lớn hơn giá trị cũ. Chỉ phiếu Nháp sửa và xoá được (BR-M12-050) |
| `StockCountLine` | `Id`, `StockCountId`, `HotelId`, `ProductId` (sản phẩm `UseWarehouse` true), `ExpectedStock` decimal(15,3) (tồn lúc bắt đầu đếm, có thể âm), `CountedQuantity` decimal(10,3) (0 đến 9,999,999.999, bắt buộc khi ghi), `UnitPrice` decimal(15,2) (chép `Product.Price` lúc thêm dòng), `Result` (0 NotPosted, 1 Posted, 2 Matched, 3 StockChanged, 4 Skipped), `StockAtPosting`, `Difference`, `StockMovementId`, `ResultMessage` (tối đa 500), `Note` (tối đa 400), audit AUD4 | Duy nhất (`StockCountId`, `ProductId`); chỉ mục (`StockCountId`) | `05_du-lieu.md`; BR-M12-052, BR-M12-054, BR-M12-055, BR-M12-081 | `ProductId` là khoá ngoại nên DC-12 đếm cả bảng này khi MOD-02 xoá sản phẩm. Giá trị `Result` chỉ thêm ở cuối (CR-02). Lệch bằng số đếm trừ tồn lúc ghi; giá trị lệch bằng lệch nhân `UnitPrice` làm tròn nửa lên (DC-11) |
| `StockTransfer` | `Id`, `HotelId`, `FromWarehouseId`, `ToWarehouseId` (khác nhau, kho đích đang Sử dụng), `ProductId` (`UseWarehouse` true, `Status` true), `Quantity` (lớn hơn 0, không vượt tồn kho nguồn lúc ghi), `Date`, `Note` (tối đa 500), audit AUD2 | Chỉ mục (`HotelId`, `Date`); `TransferId` của `StockMovement` tham chiếu `Id` | `05_du-lieu.md`; BR-M12-086 đến BR-M12-089 | Chỉ ghi thêm. Mỗi phiếu có đúng hai dòng `StockMovement` mang `TransferId`: một Export ở kho nguồn và một Import ở kho đích; ghi trong một giao dịch (TX-28) |
| `StockSetting` | `Id`, `HotelId`, `CountApprovalThreshold` decimal(15,2) (số nguyên đồng từ 0, tối đa 13 chữ số, trống là không có ngưỡng), audit AUD4 | Duy nhất (`HotelId`) | `05_du-lieu.md`; BR-M12-062; CF-21 | Không có dòng nghĩa là không có ngưỡng (CR-07); chỉ áp cho phiếu gửi sau khi đặt hoặc đổi (CR-09), phiếu đã gửi giữ `ThresholdAtSubmit` |

### 2.1 Dữ liệu khởi tạo (seed)

| Hạng mục | Nội dung | Khi nào nạp | Nguồn mã | Ghi chú cài đặt |
|---|---|---|---|---|
| Kho chính | Dòng `Warehouse` mã `KHO_CHINH` của mỗi khách sạn | Do MOD-02 tạo khi khởi tạo khách sạn (XF-01 bước 2) hoặc khi bật theo dõi kho đầu tiên; MOD-12 không nạp | Hợp đồng mục 2.3 hàng `Warehouse`; BR-M12-080 | MOD-12 phải kiểm có Kho chính; `StockMovement.WarehouseId` trống ở sự kiện nghĩa là Kho chính |
| `StockSetting` | Không có seed | - | BR-M12-062 | Ngưỡng chỉ có khi quản lý đặt ở `M12-F06-SETTING_EDIT` |
| Dữ liệu cũ | Không chuyển dữ liệu kho từ hệ thống cũ | - | `00_index.md` mục "Không làm" | Cơ sở dữ liệu trắng, không chuyển dữ liệu cũ; câu "dữ liệu cũ nhận Kho chính" ở SRS chỉ áp khi nâng cấp mềm (CR-14) |

## 3. Lệnh ghi và giao diện lập trình (đề xuất)

Tiền tố đề xuất `/api/hotels/{hotelId}/stock`. Mọi lệnh ghi mang `RequestId` (DC-08, BR-M12-012: sinh một lần cho mỗi ý định thao tác, chỉ lưu kết quả Thành công và `ERR-STATE`) và `ExpectedDate` (ngày hệ thống lúc xem; thiếu hoặc sai thì `ERR-INPUT`, BR-M12-011). Khoá theo thứ tự hợp đồng mục 7: chia sẻ `TimeSystem`, rồi `StockCount` độc quyền, rồi `Product` độc quyền theo `ProductId` tăng dần; chờ khoá `TimeSystem` quá CF-31 giây cộng 5 giây thì `ERR-BUSY`. Bộ xử lý EV-05 và EV-06 không phải điểm vào HTTP mà là hàm nội bộ gọi trong giao dịch của MOD-08.

| Điểm vào đề xuất | Mã lệnh hoặc chức năng | Đầu vào chính | Mã lỗi | Khoá giao dịch TX | Ghi chú |
|---|---|---|---|---|---|
| GET `/products` | `M12-F01-VIEW` | `asOfDate`, `warehouseIds`, `splitByWarehouse`, `status` Tình trạng, tìm nhanh, trang | - | Chỉ đọc | Danh sách sản phẩm `UseWarehouse` true kèm tồn tính ra (BR-M12-017 đến BR-M12-019, BR-M12-084) |
| GET `/movements` | `M12-F02-VIEW` | `productId`, `warehouseIds`, `type`, nguồn, `from`, `to`, trang | - | Chỉ đọc | Thay đổi tồn tính ra, không lưu (BR-M12-022) |
| POST `/imports` | `M12-F03-ADD` | `productId`, `warehouseId`, `quantity`, `note`, `ExpectedDate`, `RequestId` | `ERR-DAY`, `ERR-DUP`, `ERR-STATE`, `ERR-BUSY`, `ERR-INPUT` | TX-13 | Ghi một dòng Import vào kho đã chọn, phát EV-13 nếu tồn kho đó nhỏ hơn 0 (BR-M12-029, BR-M12-083) |
| GET và POST `/counts` | `M12-F04-VIEW`, `M12-F04-ADD` | bộ lọc trạng thái, kho, ngày; khi lập: `warehouseId`, `reason` | `ERR-BUSY`, `ERR-INPUT` | Giao dịch ngắn | Lập phiếu Nháp với `CountDate` bằng ngày hệ thống (BR-M12-051) |
| PUT `/counts/{id}` | `M12-F04-EDIT` | `ExpectedStatus`, `ExpectedUpdatedDate`, số đếm và ghi chú từng dòng của trang | `ERR-STATE` | Khoá `StockCount` độc quyền | Lưu nháp (BR-M12-073) |
| POST và DELETE `/counts/{id}/lines` | `M12-F04-EDIT` | `productId` hoặc "thêm mọi sản phẩm theo dõi kho"; mã dòng | `ERR-STATE`, `ERR-DUP` | Khoá `StockCount` độc quyền | Duy nhất (`StockCountId`, `ProductId`); chép `ExpectedStock` và `UnitPrice` lúc thêm (BR-M12-052, BR-M12-081) |
| POST `/counts/{id}/refresh-expected` | `M12-F04-EDIT` | `ExpectedStatus`, `ExpectedUpdatedDate` | `ERR-STATE` | Khoá `StockCount` | Lấy lại tồn lúc bắt đầu đếm và đơn giá |
| DELETE `/counts/{id}` | `M12-F04-DELETE` | `ExpectedStatus` | `ERR-STATE` | Khoá `StockCount` | Chỉ phiếu Nháp không có dòng Đã ghi, Khớp hoặc Bỏ qua (BR-M12-050) |
| POST `/counts/{id}/post` | `M12-F04-POST` | `ExpectedStatus`, `ExpectedUpdatedDate`, `ExpectedStock` từng dòng theo BR-M12-074, lý do, `ExpectedDate` | `ERR-STATE`, `ERR-DAY`, `ERR-BUSY`, `ERR-DUP`, `ERR-INPUT` | TX-13 một giao dịch cho mỗi sản phẩm theo `ProductId` tăng dần; ngoài lô `BatchOperation` (TX-16 không tham gia) | Dòng vượt CF-21 chuyển Chờ duyệt, ngược lại ghi từng sản phẩm; hành động nhạy cảm, lý do và nhật ký trước sau (BR-M12-053 đến BR-M12-056) |
| POST `/counts/{id}/confirm-new-stock` | `M12-F04-POST` | các dòng Tồn đã đổi kèm tồn mới xác nhận | `ERR-STATE`, `ERR-DAY` | TX-13 như trên | Dòng `Result` 3 StockChanged hiện lại để xác nhận (BR-M12-055) |
| GET `/counts?status=1` và GET `/counts/{id}` | `M12-F06-VIEW` | `status`, trang | - | Chỉ đọc | Phiếu Chờ duyệt kèm tồn hiện tại và lệch hiện tại (BR-M12-063) |
| POST `/counts/{id}/approve` | `M12-F06-APPROVE` | `ExpectedStatus`, `ExpectedUpdatedDate`, `resolveNote` bắt buộc | `ERR-STATE`, `ERR-DAY`, `ERR-BUSY` | TX-13 theo sản phẩm; kiểm người duyệt khác người lập và người gửi | Chỉ khi `CountDate` không nhỏ hơn ngày hệ thống (BR-M12-077); hành động nhạy cảm |
| POST `/counts/{id}/reject` | `M12-F06-REJECT` | `ExpectedStatus`, `ExpectedUpdatedDate`, lý do bắt buộc | `ERR-STATE`, `ERR-BUSY` | Khoá `StockCount` | Không ghi `StockMovement` (BR-M12-061) |
| GET và PUT `/settings` | `M12-F06-SETTING_EDIT` | `countApprovalThreshold` hoặc trống | `ERR-INPUT` | Giao dịch ngắn | Nhắc người thứ hai khi lưu (BR-M12-062) |
| GET `/reconciliation` | `M12-F05-VIEW` | `productId`, `warehouseIds`, `type`, `from`, `to`, trang | - | Chỉ đọc | Dòng tự sinh kèm giao dịch nguồn qua VW-05, một lần gọi cho mỗi trang (BR-M12-046) |
| GET `/integrity` | `M12-F05-VIEW` | khoảng ngày, loại kiểm | - | Chỉ đọc | Tab Kiểm toàn vẹn kho dùng cùng quyền (BR-M12-072) |
| GET và POST `/transfers` | `M12-F07-VIEW`, `M12-F07-ADD` | `productId`, `fromWarehouseId`, `toWarehouseId`, `quantity`, `note`, `ExpectedDate`, `ExpectedStock` (tồn kho nguồn lúc xem), `RequestId` | `ERR-DAY`, `ERR-DUP`, `ERR-STATE`, `ERR-BUSY`, `ERR-INPUT` | TX-28: chia sẻ `TimeSystem`, rồi `Product` độc quyền | Ghi một `StockTransfer` cùng Export rồi Import mang `TransferId` (BR-M12-087); kho nguồn đã Ngừng sử dụng vẫn hợp lệ |

## 4. Khung nhìn, sự kiện, cổng và kiểm Đóng ngày

### 4.1 Khung nhìn

| Mã | Chiều | Nội dung và cột chính | Bên liên quan | Ghi chú |
|---|---|---|---|---|
| VW-13 | Công bố | Biến động (`Id`, `HotelId`, `ProductId`, `WarehouseId`, `Type`, `Quantity`, `Date`, `ReferenceTransactionItemId`, `TransferId`, `Note`, `CreatedDate`, `CreatedUser`); tồn tính ra tại `AsOfDate` cộng các kho đã chọn hoặc theo từng kho; Tình trạng (Đã tắt theo dõi, Tồn âm, Dưới tối thiểu, Vượt tối đa, Bình thường) tính trên tồn cộng các kho của tập kho đang xem; phiếu kiểm kê và dòng phiếu (trạng thái, người lập, người gửi, người duyệt hoặc từ chối, thời điểm); phiếu chuyển kho; dạng tổng Nhập, Xuất, Điều chỉnh theo (`ProductId`, `Type`) cho khoảng tối đa 366 ngày kèm tham số `SplitTransfer` | MOD-15 đọc | Dạng tổng là ngoại lệ có tên của DC-14 (trả trọn một lần); dạng theo từng kho chỉ trả cặp có dòng (BR-M12-045, BR-M12-019) |
| VW-07 | Đọc | `Product` (`UseWarehouse`, `Status`, `UnitId`, `Price`, ngưỡng tồn), `Service.WarehouseId`, `Warehouse`, CF-12, CF-31 | MOD-02 chủ | Phiếu dùng `Product.Price` lúc thêm dòng (BR-M12-081) |
| VW-05 | Đọc | `TransactionItem` của giao dịch gốc; dòng chi tiết giao dịch một ngày để đối chiếu; lọc danh sách tối đa 100 mã | MOD-08 chủ | NA-29 và màn đối soát |
| VW-01, VW-14 | Đọc | Ngày hệ thống; thời điểm ghi dòng Close theo ngày | MOD-11 chủ | VW-14 chỉ cho NA-21 phần kho ở chế độ Rà soát (BR-M12-070) |
| VW-10 | Đọc | Tên đơn vị tính tra theo `Id`, kể cả bản ghi Ngừng sử dụng | MOD-01 chủ | - |

### 4.2 Sự kiện

| Mã | Chiều | Payload chính | Đồng bộ | Ghi chú |
|---|---|---|---|---|
| EV-05 | Nhận | Giao dịch được ghi: dòng chi tiết (`TransactionItem`) kèm `ReferentId`, `ReferentType`, kho của dòng bán (trống là Kho chính), `HotelId`, thời điểm, người thực hiện | Đồng bộ trong TX-05 | Dòng chi tiết dương ghi Export; âm có `ReferentId` ghi Import chỉ khi giao dịch gốc đã sinh Export (BR-M12-036, BR-M12-037, BR-M12-057); lỗi làm giao dịch ghi tiền thất bại |
| EV-06 | Nhận | Giao dịch được huỷ: mã giao dịch gốc | Đồng bộ trong TX-07 và TX-21 | Ghi dòng đối ứng vào đúng kho của dòng gốc, không xét cờ `UseWarehouse` hiện tại (BR-M12-039, BR-M12-058) |
| EV-13 | Phát | Tồn của (kho, sản phẩm) nhỏ hơn 0 sau một dòng ghi: sản phẩm, kho, tồn hiện tại của kho đó | Không đồng bộ, qua `EventOutbox` | Gộp theo (kho, sản phẩm, ngày) (BR-M12-013); MOD-14 nhận |

### 4.3 Cổng và kiểm Đóng ngày

| Mã | Chiều | Kiểm hoặc điều kiện | Mức | Ghi chú |
|---|---|---|---|---|
| NA-21 (phần kho) | Đăng ký GATE-05 | `GHI_SAI_NGAY`: dòng kho ngày lớn hơn D, trừ cặp tự sinh của giao dịch bán đã huỷ mang ngày lớn hơn D | Cảnh báo cần lý do | Một dòng kết quả kể cả khi đạt (BR-M12-066) |
| NA-27 | Đăng ký GATE-05 | `KIEM_KE_TREO`: phiếu Chờ duyệt, hoặc Nháp có `CountDate` nhỏ hơn D | Cảnh báo | Không chạy trong Rà soát dữ liệu (BR-M12-067) |
| NA-28 | Đăng ký GATE-05 | `TON_AM`: sản phẩm bật kho có tồn nhỏ hơn 0 ở bất kỳ kho nào | Cảnh báo | Theo từng kho (BR-M12-068) |
| NA-29 | Đăng ký GATE-05 | `KHO_LECH_GIAO_DICH`: dòng chi tiết thiếu dòng kho, số lượng lệch, kho lệch, hoặc dòng tự sinh mất giao dịch nguồn | Cảnh báo | Đọc VW-05 theo lô 100 mã (BR-M12-069) |
| GATE-06 | Đăng ký | `KHO_CO_BIEN_DONG_NGAY_MOI`: kho có biến động mang ngày từ `FromDate` thì chặn Mở lại ngày và Sửa ngày hệ thống | Chặn | BR-M12-044; đếm mọi kho, bỏ cặp tự sinh của giao dịch bán đã huỷ |
| XF-33 | Tham gia Rà soát | Chạy NA-21 phần kho và NA-29 theo từng ngày, NA-28 một lần, không chạy NA-27 | Chỉ đọc | `FixLink` mở M12-F01 hoặc M12-F02 (BR-M12-070) |

Thời hạn: mỗi kiểm trong CF-12 giây (mặc định 15), cả lần chạy trong CF-31 giây (mặc định 60); quá hạn bị MOD-11 ghi vướng Chặn `QUA_THOI_GIAN` (NA-10).

## 5. Màn hình và thành phần giao diện

| Chức năng | Màn hoặc hộp thoại | Thành phần chính | Điều kiện hiện và khoá nút | Ghi chú |
|---|---|---|---|---|
| M12-F01 | Màn Tồn kho theo sản phẩm | Ô tìm nhanh, ô chọn Ngày tra, bộ lọc Kho (một hoặc nhiều), công tắc Xem theo từng kho, bộ lọc Tình trạng, bảng tồn, phân trang | Luôn hiện, chỉ đọc | Cột Tình trạng năm giá trị; phân trang ở máy chủ (DC-14) |
| M12-F02 | Màn Sổ biến động kho | Bộ lọc Sản phẩm, Kho, Loại, Nguồn, Từ ngày, Đến ngày; cột Ngày, Sản phẩm, Kho, Loại, Số lượng, Thay đổi tồn, Nguồn, Phiếu chuyển kho, Ghi chú, Người tạo | Luôn hiện, chỉ đọc | Sắp xếp mặc định `Date` giảm dần (BR-M12-024) |
| M12-F03 | Hộp thoại Nhập kho | Ô Sản phẩm, ô Kho, ô Số lượng, ô Ngày chỉ đọc, ô Ghi chú, hiển thị đơn vị tính, Tồn hiện tại và Tồn sau nhập của kho đã chọn; nút Lưu | Lưu khoá khi số lượng không lớn hơn 0 hoặc đang xử lý | OQ-M12-007 chưa chốt đóng hay giữ hộp thoại sau khi lưu |
| M12-F04 | Màn Phiếu kiểm kê (danh sách, soạn, ghi) | Bộ lọc Trạng thái, Kho, ngày; nút Lập phiếu với ô Kho và Lý do; bảng dòng phân trang kèm Tồn lúc bắt đầu đếm, Số đếm, Lệch dự kiến, Giá trị lệch, Kết quả; nút Thêm sản phẩm, Thêm mọi sản phẩm theo dõi kho, Bỏ dòng, Lấy lại tồn, Lưu nháp, Ghi phiếu, Xác nhận tồn mới và ghi lại, Xoá phiếu nháp | Lập phiếu khoá khi chưa có ngày hệ thống, chưa chọn kho hoặc thiếu Lý do; Xoá chỉ hiện ở phiếu Nháp không có dòng đã ghi | Lưu số đếm của trang đang sửa trước khi Ghi (BR-M12-053) |
| M12-F05 | Màn Đối soát giao dịch và tab Kiểm toàn vẹn kho | Bộ lọc Sản phẩm, Kho, Loại, ngày; cột Nguồn dòng, mã giao dịch nguồn; bốn loại kiểm toàn vẹn kèm liên kết sửa | Chỉ đọc; quyền `M12-F05-VIEW` | Một lần gọi VW-05 cho mỗi trang |
| M12-F06 | Màn Duyệt phiếu kiểm kê | Bộ lọc Trạng thái (mặc định Chờ duyệt), bảng phiếu, ô Ngưỡng duyệt hiện tại, nút Duyệt và Từ chối với hộp thoại ghi chú hoặc lý do, công tắc Dùng ngưỡng và nút Lưu ngưỡng | Duyệt và Từ chối khoá khi người dùng là người lập hoặc người gửi, hoặc `CountDate` nhỏ hơn ngày hệ thống | Hiện "Chưa có người thứ hai" khi không ai duyệt được (BR-M12-078) |
| M12-F07 | Hộp thoại Chuyển kho và danh sách phiếu chuyển | Ô Sản phẩm, Kho nguồn, Kho đích, Số lượng, Ngày chỉ đọc, Ghi chú; hiển thị Tồn kho nguồn và Tồn kho đích trước và sau; bộ lọc danh sách | Lưu khoá khi kho nguồn trùng kho đích hoặc số lượng vượt tồn kho nguồn | OQ-M12-029: mỗi phiếu một sản phẩm |

## 6. Danh sách story

Quy ước kích cỡ: S dưới một ngày; M một đến hai ngày; L ba đến năm ngày; XL phải tách. AC của từng chức năng ở `07_nghiem-thu_Fnn.md` cùng số chức năng; AC chung ở `07_nghiem-thu.md`.

| Mã story | Tiêu đề | Loại | Phụ thuộc | Kích cỡ | Quy tắc và AC liên quan | Ghi chú rủi ro |
|---|---|---|---|---|---|---|
| ST-M12-F02-01 | Tạo bảng `StockMovement`, khoá ngoại `Warehouse` và các chỉ mục | dữ liệu | MOD-02 (`Product`, `Warehouse`) | M | BR-M12-001 đến BR-M12-010, BR-M12-080; INV-01 | Chỉ mục quyết định tốc độ tính tồn (OQ-M12-014); quyền chỉ INSERT |
| ST-M12-F02-02 | Hàm tính tồn theo (kho, sản phẩm) tại ngày tra và Tình trạng | khung nhìn | ST-M12-F02-01 | M | BR-M12-003, BR-M12-019; AC-M12-038, AC-M12-142 | Dùng chung F01, F04, F05, F07; âm và ngưỡng của sản phẩm |
| ST-M12-F01-01 | Khung nhìn danh sách tồn: cộng kho, từng kho, bộ lọc, phân trang | khung nhìn | ST-M12-F02-02 | M | BR-M12-017, BR-M12-018, BR-M12-084; AC-M12-142 | Dạng theo từng kho chỉ trả cặp có dòng |
| ST-M12-F01-02 | Giao diện Tồn kho theo sản phẩm | giao diện | ST-M12-F01-01 | M | BR-M12-017 đến BR-M12-019 | - |
| ST-M12-F01-03 | Kiểm thử F01 (12 AC) | kiểm thử | ST-M12-F01-02 | S | `07_nghiem-thu_F01.md` | - |
| ST-M12-F02-03 | Khung nhìn sổ biến động: lọc, Thay đổi tồn, Nguồn | khung nhìn | ST-M12-F02-01 | M | BR-M12-021 đến BR-M12-024 | - |
| ST-M12-F02-04 | Công bố VW-13: phiếu, phiếu chuyển, dạng tổng 366 ngày, `SplitTransfer` | khung nhìn | ST-M12-F02-03 | L | BR-M12-045; AC-M12-168 | MOD-15 phụ thuộc; ngoại lệ DC-14 của dạng tổng |
| ST-M12-F02-05 | Giao diện Sổ biến động và kiểm thử F02 (4 AC) | giao diện | ST-M12-F02-03 | S | `07_nghiem-thu_F02.md` | - |
| ST-M12-F03-01 | Lệnh Nhập kho: kiểm sản phẩm, kho đang Sử dụng, ngày, trần số lượng, EV-13 | lệnh | ST-M12-F02-02, ST-M12-F05-04 | M | BR-M12-025 đến BR-M12-029, BR-M12-083; AC-M12-002 | Tiền kho: số lượng 3 chữ số thập phân; TX-13 |
| ST-M12-F03-02 | Giao diện hộp thoại Nhập kho | giao diện | ST-M12-F03-01 | S | BR-M12-026 đến BR-M12-029 | OQ-M12-007 mặc định giữ đóng sau lưu |
| ST-M12-F03-03 | Kiểm thử F03 (8 AC) | kiểm thử | ST-M12-F03-02 | S | `07_nghiem-thu_F03.md` | - |
| ST-M12-F04-01 | Tạo bảng `StockCount`, `StockCountLine` | dữ liệu | ST-M12-F02-01 | M | BR-M12-049, BR-M12-052, BR-M12-081, BR-M12-082 | `UnitPrice` chép lúc thêm dòng |
| ST-M12-F04-02 | Lệnh lập phiếu và xoá phiếu Nháp | lệnh | ST-M12-F04-01 | S | BR-M12-050, BR-M12-051, BR-M12-033 | - |
| ST-M12-F04-03 | Lệnh thêm, bỏ dòng và lưu nháp số đếm (so sánh-rồi-ghi) | lệnh | ST-M12-F04-02 | M | BR-M12-030 đến BR-M12-032, BR-M12-052, BR-M12-073; AC-M12-109, AC-M12-111 | Hai người mở cùng phiếu: so sánh `ExpectedUpdatedDate` |
| ST-M12-F04-04 | Lệnh Lấy lại tồn và đơn giá | lệnh | ST-M12-F04-03 | M | BR-M12-052, BR-M12-074, BR-M12-081; AC-M12-146 | Đổi giá bán giữa chừng không đổi ngưỡng đã chụp |
| ST-M12-F04-05 | Lệnh Ghi phiếu: tính lệch dưới khoá `Product`, mỗi sản phẩm một giao dịch tăng dần | lệnh | ST-M12-F04-03, ST-M12-F05-04 | L | BR-M12-035, BR-M12-053, BR-M12-054, BR-M12-076; AC-M12-017, AC-M12-109, AC-M12-118 | Nhiều giao dịch cho một lệnh nên cần kết quả từng dòng và gửi lại cùng `RequestId` |
| ST-M12-F04-06 | Máy trạng thái SM-10 và kiểm ngưỡng CF-21 sang Chờ duyệt | lệnh | ST-M12-F04-05, ST-M12-F06-01 | M | BR-M12-049, BR-M12-053, BR-M12-060, BR-M12-075; AC-M12-064, AC-M12-065, AC-M12-112, AC-M12-113, AC-M12-117 | So từng dòng (không tổng phiếu); ngưỡng 0 là mọi dòng lệch cần duyệt |
| ST-M12-F04-07 | Lệnh Xác nhận tồn mới và ghi lại các dòng Tồn đã đổi | lệnh | ST-M12-F04-05 | M | BR-M12-055; AC-M12-111 | - |
| ST-M12-F04-08 | Giao diện phiếu: danh sách, soạn dòng phân trang, đơn giá và giá trị lệch | giao diện | ST-M12-F04-03, ST-M12-F04-04 | L | BR-M12-034, BR-M12-051, BR-M12-052 | Phiếu tới 100 dòng trở lên, phân trang và lưu số đếm của trang trước khi chuyển |
| ST-M12-F04-09 | Giao diện Ghi phiếu và Xác nhận tồn mới | giao diện | ST-M12-F04-05, ST-M12-F04-07 | M | BR-M12-053, BR-M12-055 | - |
| ST-M12-F04-10 | Kiểm thử F04 (41 AC) | kiểm thử | ST-M12-F04-01 đến ST-M12-F04-09 | L | `07_nghiem-thu_F04.md` | Cần kiểm thử đồng thời hai phiên |
| ST-M12-F05-01 | Bộ xử lý EV-05 đồng bộ: Export, Import trả hàng, kho của dòng bán | sự kiện | ST-M12-F02-01 | L | BR-M12-036 đến BR-M12-038, BR-M12-057, BR-M12-085; AC-M12-021, AC-M12-026, AC-M12-057 | Lỗi làm hỏng giao dịch ghi tiền của MOD-08; không được chờ khoá `TimeSystem` riêng |
| ST-M12-F05-02 | Bộ xử lý EV-06 và luồng XF-32 (EV-06 rồi EV-05 trong TX-21) | sự kiện | ST-M12-F05-01 | M | BR-M12-039, BR-M12-040, BR-M12-058, BR-M12-071; AC-M12-054 | Cờ `UseWarehouse` đổi giữa chừng không đổi kết quả đảo |
| ST-M12-F05-03 | Xử lý lặp lại, phong bì thiếu trường, thứ tự khoá `Product` tăng dần | sự kiện | ST-M12-F05-01 | M | BR-M12-041 đến BR-M12-043, BR-M12-079; AC-M12-050, AC-M12-140 | Hai giao dịch lấy sản phẩm ngược thứ tự không được khoá chéo |
| ST-M12-F05-04 | Phát EV-13 gộp theo (kho, sản phẩm, ngày) sau mọi dòng ghi | sự kiện | ST-M12-F02-02 | S | BR-M12-013; AC-M12-021 | Dùng chung F03, F04, F05, F07; không chặn bán khi tồn âm (GAP-09) |
| ST-M12-F05-05 | Kiểm GATE-06 `KHO_CO_BIEN_DONG_NGAY_MOI` | sự kiện | ST-M12-F02-01 | S | BR-M12-044 | Bỏ cặp tự sinh của giao dịch bán đã huỷ |
| ST-M12-F05-06 | Kiểm NA-21 phần kho và NA-29 | sự kiện | ST-M12-F02-01 | L | BR-M12-065, BR-M12-066, BR-M12-069; AC-M12-082, AC-M12-093, AC-M12-163 | Đọc VW-05 theo lô 100 mã; hết hạn CF-12 thì chủ cổng ghi vướng |
| ST-M12-F05-07 | Kiểm NA-27 và NA-28 | sự kiện | ST-M12-F04-01 | S | BR-M12-067, BR-M12-068; AC-M12-091 | - |
| ST-M12-F05-08 | Tham gia Rà soát dữ liệu XF-33 và liên kết sửa `FixLink` | sự kiện | ST-M12-F05-06, ST-M12-F05-07 | M | BR-M12-070 | Cần VW-14 |
| ST-M12-F05-09 | Khung nhìn đối soát dòng tự sinh và tab Kiểm toàn vẹn kho | khung nhìn | ST-M12-F05-06 | M | BR-M12-046, BR-M12-047, BR-M12-072 | - |
| ST-M12-F05-10 | Giao diện đối soát và Kiểm toàn vẹn kho | giao diện | ST-M12-F05-09 | M | BR-M12-046, BR-M12-047, BR-M12-072 | - |
| ST-M12-F05-11 | Kiểm thử F05 (60 AC): đồng thời, trả hàng, huỷ, đổi cờ | kiểm thử | ST-M12-F05-01 đến ST-M12-F05-10 | L | `07_nghiem-thu_F05.md` | Nhóm AC nhiều nhất của module |
| ST-M12-F06-01 | Bảng `StockSetting` và lệnh đặt ngưỡng CF-21 | lệnh | MOD-02 (`Hotel`) | S | BR-M12-062; AC-M12-064, AC-M12-065 | Nhắc người thứ hai khi lưu |
| ST-M12-F06-02 | Lệnh Duyệt: người thứ hai, ghi Adjustment từng dòng | lệnh | ST-M12-F04-06 | L | BR-M12-059, BR-M12-060, BR-M12-077, BR-M12-078; AC-M12-117 | `CountDate` nhỏ hơn ngày hệ thống khoá Duyệt (OQ-M12-023); mã `default: deny` |
| ST-M12-F06-03 | Lệnh Từ chối | lệnh | ST-M12-F04-06 | S | BR-M12-061 | Không ghi `StockMovement` |
| ST-M12-F06-04 | Khung nhìn danh sách phiếu chờ duyệt và chi tiết dòng | khung nhìn | ST-M12-F04-01 | M | BR-M12-063 | - |
| ST-M12-F06-05 | Giao diện Duyệt phiếu và ngưỡng | giao diện | ST-M12-F06-02, ST-M12-F06-03, ST-M12-F06-04 | M | BR-M12-062, BR-M12-063 | - |
| ST-M12-F06-06 | Kiểm thử F06 (20 AC) | kiểm thử | ST-M12-F06-05 | M | `07_nghiem-thu_F06.md` | - |
| ST-M12-F07-01 | Tạo bảng `StockTransfer` | dữ liệu | ST-M12-F02-01 | S | BR-M12-087, BR-M12-088 | Chỉ ghi thêm |
| ST-M12-F07-02 | Lệnh Chuyển kho (TX-28): kiểm tồn kho nguồn, hai dòng Export và Import | lệnh | ST-M12-F07-01, ST-M12-F02-02, ST-M12-F05-04 | L | BR-M12-086, BR-M12-087, BR-M12-089; AC-M12-166, AC-M12-167 | Không cho tồn kho nguồn âm; kho nguồn đã Ngừng sử dụng vẫn hợp lệ |
| ST-M12-F07-03 | Khung nhìn danh sách phiếu chuyển kho | khung nhìn | ST-M12-F07-01 | S | BR-M12-089 | Cột công bố ở `05_du-lieu.md` |
| ST-M12-F07-04 | Giao diện hộp thoại Chuyển kho và danh sách | giao diện | ST-M12-F07-02, ST-M12-F07-03 | M | BR-M12-086, BR-M12-087 | OQ-M12-029 chờ quyết định phiếu nhiều dòng |
| ST-M12-F07-05 | Kiểm thử F07 (9 AC) | kiểm thử | ST-M12-F07-04 | M | `07_nghiem-thu_F07.md` | - |
| ST-M12-F00-01 | Kiểm thử chung: số liệu, đồng thời, cách ly khách sạn (14 AC) | kiểm thử | mọi story của module | M | `07_nghiem-thu.md` | - |

## 7. Nhóm kiểm thử khó phải có

| Nhóm | Tình huống và ví dụ số | Dải AC | Ghi chú |
|---|---|---|---|
| Bán đồng thời khi tồn thấp | Tồn Bia là 3, hai phiên cùng bán 2 chai: cả hai thành công, hai dòng Export 2, tồn cuối -1, đúng một EV-13 | AC-M12-021 | Không chặn bán (GAP-09) |
| Khoá không chéo | Hai giao dịch bán hai sản phẩm theo thứ tự ngược nhau cùng commit: không khoá chéo vì lấy khoá `Product` theo `ProductId` tăng dần | AC-M12-050 | TX-05, TX-21 |
| Phiếu kiểm kê đồng thời | Hai nhân viên mở phiếu Nháp cùng lúc với `ExpectedUpdatedDate` T0, một người đã Ghi dòng A rồi người kia Ghi; người kia Lưu nháp sau khi `UpdatedDate` đổi | AC-M12-109, AC-M12-111 | Gửi lại cùng `RequestId` chỉ xử lý dòng chưa có kết quả |
| Ngưỡng duyệt CF-21 | Ngưỡng 510,000 và giá trị lệch 510,000 không vượt; ngưỡng 0 thì mọi dòng lệch cần duyệt kể cả giá bán 0; chưa đặt ngưỡng thì phiếu 5,000,000 vẫn ghi ngay; đổi giá bán sau khi thêm dòng không đổi giá trị lệch | AC-M12-064, AC-M12-065, AC-M12-112, AC-M12-113, AC-M12-146 | Số nguyên đồng, làm tròn nửa lên |
| Biên số lượng | Tồn âm -9,000,000 đếm 9,000,000 lệch 18,000,000; Nhập 9,999,999; tối đa 9,999,999.999 theo giá trị tuyệt đối | AC-M12-118, AC-M12-002 | Kiểu decimal(10,3) |
| Trả hàng và huỷ | Điều chỉnh một phần âm có `ReferentId` sinh Import chỉ khi gốc đã sinh Export; không `ReferentId` thì không ghi và không lỗi; tắt `UseWarehouse` sau khi bán vẫn đảo đúng | AC-M12-026, AC-M12-054, AC-M12-057 | EV-05, EV-06 |
| Nhiều kho | Bia tồn 12 ở Kho chính và -3 ở Quầy bar, tổng 9, ngưỡng tối thiểu 5; Tình trạng tính trên tồn cộng các kho; chuyển kho không để tồn kho nguồn âm | AC-M12-142, AC-M12-166 | Dạng theo từng kho chỉ trả cặp có dòng |
| Kiểm Đóng ngày | Giao dịch bán, giao dịch không sản phẩm kho, `UseWarehouse` false; bốn loại lệch NA-29; tồn âm ở một kho; phiếu treo | AC-M12-082, AC-M12-091, AC-M12-093, AC-M12-163 | Chỉ đọc, không tự sửa |
| Cách ly khách sạn | Gọi thẳng API với sản phẩm hoặc kho của khách sạn khác bị từ chối | AC trong `07_nghiem-thu.md` | INV-05, INV-16 |

## 8. Điểm mở chặn việc cài và giả định tạm

| Mã | Nội dung ảnh hưởng | Mặc định đề xuất để cài | Ảnh hưởng story |
|---|---|---|---|
| OQ-M12-014 | Ngưỡng thời gian nào thêm bảng đệm tồn (EP-06) | Tính trực tiếp từ sổ có chỉ mục; đo trên dữ liệu thật rồi mới thêm bảng đệm dựng lại được (BR-M12-064) | ST-M12-F02-01, ST-M12-F02-02 |
| OQ-M12-018, OQ-M12-019 | Chỉ có một người có mã Duyệt hoặc người duyệt trùng người lập: phiếu kẹt Chờ duyệt; CF-21 so từng dòng không so tổng phiếu | Giữ hành vi đặc tả (chờ người thứ hai, ND-4); không thêm ngưỡng tổng | ST-M12-F06-02, ST-M12-F04-06 |
| OQ-M12-023 | Phiếu Nháp lập hôm trước, gửi duyệt ở ngày sau thì Duyệt bị khoá | Giữ BR-M12-077: người lập Lấy lại tồn hoặc lập phiếu mới | ST-M12-F04-06, ST-M12-F06-02 |
| OQ-M12-029 | Chuyển kho nhiều sản phẩm trong một phiếu | Mỗi phiếu một sản phẩm như đặc tả | ST-M12-F07-02, ST-M12-F07-04 |
| OQ-M12-013 | Kho riêng cho tủ minibar của phòng | Không làm; kiểm kê đếm cả tủ vào kho tổng | ST-M12-F04-08 |
| OQ-M12-015 | Cờ `UseWarehouse` đổi trong ngày nên NA-29 theo cờ tại lúc kiểm có thể báo sai | Kiểm theo cờ tại lúc kiểm (BR-M12-069); ghi vào cảnh báo | ST-M12-F05-06 |
| OQ-M12-007 | Thứ tự sắp xếp mặc định, số dòng mỗi trang, hộp thoại Nhập kho đóng hay giữ mở | Trang 50 dòng (DC-14); Nhập kho đóng sau khi lưu thành công | ST-M12-F01-02, ST-M12-F03-02 |
| OQ-M12-011 | Tên cột công bố của `StockCount` và `StockCountLine` do người viết đặt | Dùng tên ở `05_du-lieu.md` | ST-M12-F04-01, ST-M12-F02-04 |

Điểm thấy trong SRS khi lập kế hoạch (ghi để chủ SRS xem, không tự sửa):

| Điểm | Mô tả | Gợi ý |
|---|---|---|
| Số chức năng lệch giữa tài liệu | `README.md` và `00_danh-sach-module.md` mục 2 ghi MOD-12 có 6 chức năng và số liệu 168 AC; `00_index.md` của module có 7 chức năng (thêm M12-F07 Chuyển kho) và 15 mã hành động | Làm mới README và danh sách module cho khớp `00_index.md` |
| Kho riêng của dịch vụ | `Service.WarehouseId` trống nghĩa là Kho chính (hợp đồng 0.4.47) nhưng hợp đồng mục 2.3 nêu kho do MOD-02 làm chủ; MOD-12 cần Kho chính tồn tại trước khi nhận EV-05 | Ghi bước kiểm tồn tại Kho chính ở bước 1 của mục 9; nếu thiếu thì EV-05 báo lỗi rõ chứ không đoán |
| Kho đích ngừng sử dụng giữa lúc kiểm và lúc ghi | TX-28 chỉ nêu khoá `Product`; chưa thấy nêu cách bảo đảm kho đích còn Sử dụng đến lúc commit | Người cài đọc lại trạng thái kho đích trong cùng giao dịch trước khi ghi; xác nhận với chủ SRS |

Phần chưa đọc: nội dung đầy đủ của `01_quy-tac-chung.md` ngoài 80 ký tự đầu mỗi BR, `07_nghiem-thu_F04.md`, `07_nghiem-thu_F05.md` (chỉ lấy AC có ví dụ số), `09_truy-vet.md`, `10_kiem-tra.md`, bảng LF của module.

## 9. Thứ tự cài đề xuất trong module

| Bước | Nội dung | Story hoặc nhóm | Điều kiện đầu vào |
|---|---|---|---|
| 1 | Bảng `StockMovement`, hàm tính tồn theo (kho, sản phẩm), kiểm Kho chính tồn tại | ST-M12-F02-01, ST-M12-F02-02 | MOD-02 có `Product`, `Warehouse` (`KHO_CHINH`); MOD-11 có VW-01 |
| 2 | Phát EV-13 và Nhập kho | ST-M12-F05-04, ST-M12-F03-01, ST-M12-F03-02 | Bước 1; hạ tầng `EventOutbox` của nền tảng |
| 3 | Khung nhìn tồn và sổ biến động kèm giao diện | ST-M12-F01-01 đến ST-M12-F01-02, ST-M12-F02-03, ST-M12-F02-05 | Bước 1 |
| 4 | Bộ xử lý EV-05 và EV-06 (cùng MOD-08) và xử lý lặp lại | ST-M12-F05-01, ST-M12-F05-02, ST-M12-F05-03 | MOD-08 phát EV-05, EV-06 trong TX-05, TX-07, TX-21; kiểm thử chung với MOD-08 |
| 5 | Chuyển kho | ST-M12-F07-01 đến ST-M12-F07-04 | Bước 1 và 2 |
| 6 | Phiếu kiểm kê: bảng, lập, soạn, lấy lại tồn, ghi, xác nhận tồn mới | ST-M12-F04-01 đến ST-M12-F04-05, ST-M12-F04-07 | Bước 1 và 2 |
| 7 | Ngưỡng CF-21, SM-10, duyệt và từ chối | ST-M12-F06-01 đến ST-M12-F06-04, ST-M12-F04-06 | Bước 6 |
| 8 | Giao diện phiếu và duyệt | ST-M12-F04-08, ST-M12-F04-09, ST-M12-F06-05 | Bước 6 và 7 |
| 9 | Kiểm Đóng ngày, GATE-06, Rà soát dữ liệu, đối soát | ST-M12-F05-05 đến ST-M12-F05-10, ST-M12-F02-04 | MOD-11 làm chủ GATE-05, GATE-06 (đợt 2 và hoàn thiện đợt 4) |
| 10 | Kiểm thử từng chức năng và kiểm thử chung | ST-M12-F01-03, ST-M12-F02-05, ST-M12-F03-03, ST-M12-F04-10, ST-M12-F05-11, ST-M12-F06-06, ST-M12-F07-05, ST-M12-F00-01 | Bước 1 đến 9 |
