---
part_of: MOD-12
file: 04_F03_nhap-kho.md
kind: function
function: M12-F03
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F03.md]
---
### M12-F03 Nhập kho

#### Mục đích
Cho nhân viên kho hoặc thu ngân ghi hàng nhập vào kho: mỗi lần lưu là một dòng Import cho một sản phẩm theo dõi kho vào đúng một kho (D93). Tồn của sản phẩm ở kho đó tăng đúng số lượng nhập kể từ ngày của dòng (BP-22).

#### Tác nhân và tiền điều kiện
Nhân viên kho; Thu ngân. Phạm vi `per_hotel`: khách sạn đã chọn, chọn rồi không đổi (D13). Tiền điều kiện: người dùng đã đăng nhập qua core; khách sạn thuộc tập khách sạn được gán (INV-05); khách sạn đã có ngày hệ thống (BR-M12-016); có ít nhất một sản phẩm của khách sạn với `UseWarehouse` true và `Status` true.

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M12-F03-ADD | Hộp thoại Nhập kho: ô chọn Sản phẩm; ô chọn Kho; ô Số lượng; ô Ngày (chỉ đọc); ô Ghi chú; nút Lưu | Ghi một dòng Import cho sản phẩm đã chọn vào kho đã chọn; hộp thoại hiện thêm đơn vị tính, Tồn hiện tại và Tồn sau nhập của kho đã chọn (chỉ đọc) | Nút Lưu khoá khi form chưa hợp lệ, khi khách sạn chưa có ngày hệ thống hoặc khi đang xử lý |
| - | Nút Đóng | Đóng hộp thoại không lưu | Luôn hiện trong hộp thoại |
| - | Biểu tượng hợp lệ | Báo đã nhập đủ hoặc chưa đủ thông tin | Luôn hiện trong hộp thoại |

#### Trường dữ liệu

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `ProductId` | int, tham chiếu `Product` | có | chỉ sản phẩm cùng khách sạn có `UseWarehouse` true và `Status` true; chưa chọn hiện "Vui lòng chọn sản phẩm." | trống; sản phẩm của dòng khi mở từ M12-F01 | BR-M12-001, BR-M12-005, BR-M12-025 |
| `WarehouseId` | int, tham chiếu `Warehouse` của MOD-02 | có | kho đang Sử dụng của khách sạn đang chọn; chưa chọn hiện "Vui lòng chọn kho." | Kho chính (kho của dòng khi mở từ M12-F01 theo từng kho) | BR-M12-001, BR-M12-080, BR-M12-083 |
| `Quantity` | decimal(10,3) | có | lớn hơn 0; tối đa 9,999,999.999; tối đa 3 chữ số thập phân; tính theo đúng đơn vị tính của sản phẩm, không quy đổi | trống | BR-M12-004, BR-M12-026 |
| `Date` | datetime2, ngày thuần | có | luôn bằng ngày hệ thống; chỉ đọc | ngày hệ thống | BR-M12-006, BR-M12-027 |
| `Note` | nvarchar | không | tối đa 500 ký tự; quá thì hiện "Ghi chú tối đa 500 ký tự." | trống | BR-M12-028 |
| `Type` | tinyint | có | cố định 0 Import; không có ô nhập | 0 | BR-M12-004, BR-M12-029 |
| `ReferenceTransactionItemId` | int | không | luôn trống với dòng thủ công | trống | BR-M12-010 |
| `HotelId` | int | có | khách sạn đang chọn | khách sạn đang chọn | BR-M12-001 |
| `ExpectedDate` | date | có | bằng ngày hệ thống mà hộp thoại đã đọc từ VW-01 | ngày hệ thống lúc mở hộp thoại | BR-M12-011 |
| `RequestId` | chuỗi định danh | có | duy nhất theo (`HotelId`, `RequestId`) | giao diện sinh một lần khi mở hộp thoại, giữ khi bấm lại hoặc tải lại (hợp đồng 0.4.45) | BR-M12-012 |
| Đơn vị tính | nvarchar, hiển thị | có | tên `Unit` theo `Product.UnitId` | - | BR-M12-025 |
| Tồn hiện tại | decimal, tính ra, không lưu | có | chỉ đọc, 3 chữ số thập phân; tồn của kho đã chọn | - | BR-M12-003, BR-M12-083 |
| Tồn sau nhập | decimal, tính ra, không lưu | có | chỉ đọc; bằng Tồn hiện tại cộng `Quantity` | - | BR-M12-003, BR-M12-027 |
| `CreatedDate` | datetime2 | có | tự điền, giờ UTC+7 | thời điểm ghi | BR-M12-007, BR-M12-008 |
| `CreatedUser` | int, mã người dùng của core | có | tự điền | người dùng đang đăng nhập | BR-M12-008 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M12-001, BR-M12-002, BR-M12-003, BR-M12-004, BR-M12-005, BR-M12-006, BR-M12-007, BR-M12-008, BR-M12-009, BR-M12-010, BR-M12-011, BR-M12-012, BR-M12-013, BR-M12-014, BR-M12-015, BR-M12-016, BR-M12-080.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M12-025 | PHẢI | Danh sách chọn sản phẩm của Nhập kho chỉ gồm sản phẩm cùng khách sạn có `UseWarehouse` true và `Status` true. Chưa chọn sản phẩm thì hiện "Vui lòng chọn sản phẩm." dưới ô Sản phẩm và khoá nút Lưu; lệnh gọi thẳng không có `ProductId` bị từ chối với cùng thông điệp. Lệnh gọi thẳng với sản phẩm không đạt bị từ chối: "Sản phẩm không theo dõi kho" khi `UseWarehouse` false; "Sản phẩm đã ngừng sử dụng" khi `Status` false; sản phẩm khác khách sạn theo BR-M12-001. Việc chặn sản phẩm Ngừng sử dụng do người điều phối đã chốt (OQ-M12-004 đã đóng). | `07_VanHanhHeThong/02_Kho.md` mục 3 (Nhập kho: chỉ chọn sản phẩm có `UseWarehouse` true); GAP-18; INV-16 |
| BR-M12-026 | PHẢI | `Quantity` của Nhập kho là bắt buộc, lớn hơn 0, tối đa 9,999,999.999 và tối đa 3 chữ số thập phân. Không đạt thì khoá nút Lưu và hiện dưới ô Số lượng đúng một thông điệp, xét theo thứ tự: trống hoặc nhỏ hơn hoặc bằng 0 thì "Số lượng nhập phải lớn hơn 0"; lớn hơn 9,999,999.999 thì "Số lượng nhập tối đa 9,999,999.999"; quá 3 chữ số thập phân thì "Số lượng nhập tối đa 3 chữ số thập phân". Số lượng tính theo đúng đơn vị tính của sản phẩm (đơn vị hiện cạnh ô Số lượng); module KHÔNG quy đổi đơn vị, người nhập tự đổi (OQ-M12-020 đã đóng). Tên đơn vị lấy theo `Product.UnitId` mỗi lần xem (VW-10) và MOD-12 không lưu bản sao tên, nên đổi `Name` của một đơn vị đang dùng ở MOD-01 làm mọi số lượng đã ghi của sản phẩm dùng đơn vị đó đổi nghĩa; MOD-12 không chặn việc này; MOD-01 đã làm cảnh báo xác nhận khi đổi `Name` của đơn vị còn tham chiếu (nêu số bản ghi tham chiếu theo từng bảng, người dùng xác nhận mới lưu), nên số lượng đã ghi không bị đổi nghĩa âm thầm, và MOD-12 không đổi cách ghi hay hiển thị (OQ-M12-025 đã đóng). | `07_VanHanhHeThong/02_Kho.md` mục 3 và mục 5 (Import lớn hơn 0) |
| BR-M12-027 | PHẢI | `Date` của Nhập kho luôn là ngày hệ thống: ô Ngày chỉ đọc và hiện ngày hệ thống; lệnh mang `Date` khác ngày hệ thống (nhỏ hơn hoặc lớn hơn) bị từ chối theo BR-M12-006. Hợp đồng 0.3.11 đã chốt nên OQ-M12-003 đã đóng. | `07_VanHanhHeThong/02_Kho.md` mục 3 (Nhập kho: `Date` mặc định ngày hệ thống); INV-20; XF-18 bước 1 |
| BR-M12-028 | PHẢI | `Note` của Nhập kho không bắt buộc, tối đa 500 ký tự; quá 500 ký tự thì khoá nút Lưu và hiện "Ghi chú tối đa 500 ký tự." | `07_VanHanhHeThong/02_Kho.md` mục 3 và mục 5 |
| BR-M12-029 | PHẢI | Bấm Lưu hợp lệ thì ghi đúng một dòng: `Type` 0, `Quantity` như đã nhập, `WarehouseId` là kho đã chọn, `Date` là ngày hệ thống, `ReferenceTransactionItemId` và `TransferId` trống, `HotelId` bằng `HotelId` của sản phẩm. Tồn của sản phẩm ở kho đã chọn tăng đúng `Quantity`. | BP-22; `07_VanHanhHeThong/02_Kho.md` mục 3 và mục 4 |
| BR-M12-083 | PHẢI | Nhập kho vào đúng một kho (D93, XF-18 bước 1). Ô Kho bắt buộc, danh sách gồm kho đang Sử dụng của khách sạn đang chọn, điền sẵn Kho chính (hoặc kho của dòng khi mở từ M12-F01 ở chế độ theo từng kho); điền sẵn chỉ là gợi ý của giao diện: lệnh gọi thẳng không mang `WarehouseId` bị từ chối "Vui lòng chọn kho." và không ghi. Kho khác khách sạn hoặc đã Ngừng sử dụng bị từ chối "Kho không thuộc khách sạn này hoặc đã ngừng sử dụng" (BR-M12-001, BR-M12-080). Mỗi lần lưu là một sản phẩm vào một kho; nhập cùng sản phẩm vào hai kho là hai lần lưu. Tồn hiện tại và Tồn sau nhập của hộp thoại là tồn của kho đã chọn (LF-M12-02). | XF-18 bước 1; INV-09; D93 |

#### Luồng
Áp dụng LF-M12-03. Khác biệt: ở bước 3, ô Ngày chỉ đọc; ở bước 7, hệ thống kiểm theo BR-M12-025, BR-M12-026, BR-M12-027, BR-M12-028 và BR-M12-083; ở bước 8, dòng được ghi với `Type` 0 theo BR-M12-029. Sau bước 9, nếu tồn hiện tại của kho đã chọn vẫn nhỏ hơn 0 thì EV-13 được phát (BR-M12-013), kể cả khi dòng Nhập kho đã làm tồn tăng lên.

#### Hậu điều kiện
Sau khi lưu thành công: có thêm đúng một dòng `StockMovement` `Type` 0 với `Quantity` và `Note` đã nhập, `Date` là ngày hệ thống, `ReferenceTransactionItemId` trống; tồn của sản phẩm ở kho đã chọn tăng đúng `Quantity`; EV-13 (mang kho) nằm trong `EventOutbox` nếu tồn hiện tại của kho đó nhỏ hơn 0; core có nhật ký của thao tác; dòng không sửa, không xoá được. Khi bị từ chối: không dòng nào được ghi và không sự kiện nào được phát.

#### Nghiệm thu
AC-M12-001, AC-M12-002, AC-M12-003, AC-M12-004, AC-M12-005, AC-M12-006, AC-M12-007, AC-M12-008, AC-M12-009, AC-M12-010, AC-M12-011, AC-M12-019, AC-M12-020, AC-M12-048, AC-M12-049, AC-M12-052, AC-M12-131, AC-M12-134, AC-M12-138, AC-M12-141, AC-M12-144.

#### Nguồn
`07_VanHanhHeThong/02_Kho.md` mục 3 (Nhập kho) và mục 4 (BP-22); DB Phần B.6 (`StockMovement`); XF-18 bước 1; INV-20. Khác SRS cũ: `Date` bắt buộc bằng ngày hệ thống theo INV-20 và chỉ đọc (SRS cũ chỉ ghi mặc định ngày hệ thống, sửa được); thêm kiểm `Status` của sản phẩm (OQ-M12-004 đã đóng); thêm `RequestId` và `ExpectedDate` chống ghi hai lần và chống ghi sang ngày đã đổi. Bản 0.5 (D89): thông điệp riêng cho từng vi phạm của Số lượng, Sản phẩm và Ghi chú; không quy đổi đơn vị (OQ-M12-020); `ERR-BUSY` khi chờ khoá Đóng ngày quá hạn (BR-M12-011).

