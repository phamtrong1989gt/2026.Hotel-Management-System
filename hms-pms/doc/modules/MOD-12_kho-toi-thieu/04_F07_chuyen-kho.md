---
part_of: MOD-12
file: 04_F07_chuyen-kho.md
kind: function
function: M12-F07
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F07.md]
---
### M12-F07 Chuyển kho

#### Mục đích
Cho nhân viên kho hoặc thu ngân chuyển hàng của một sản phẩm từ kho này sang kho khác của cùng khách sạn: mỗi phiếu chuyển đúng một sản phẩm, sinh một dòng Export ở kho nguồn và một dòng Import ở kho đích cùng `TransferId`, tồn tổng của sản phẩm không đổi (XF-18 bước 5, D93). Chuyển kho không được làm tồn kho nguồn âm.

#### Tác nhân và tiền điều kiện
Nhân viên kho; Thu ngân. Phạm vi `per_hotel`: khách sạn đã chọn, chọn rồi không đổi (D13). Tiền điều kiện: người dùng đã đăng nhập qua core; khách sạn thuộc tập khách sạn được gán (INV-05); khách sạn đã có ngày hệ thống (BR-M12-016); khách sạn có ít nhất hai kho (do MOD-02 làm chủ), trong đó ít nhất một kho đích đang Sử dụng; kho nguồn đang Sử dụng hoặc đã Ngừng sử dụng đều được (để chuyển nốt tồn ra khỏi kho đã ngừng); có ít nhất một sản phẩm của khách sạn với `UseWarehouse` true và `Status` true.

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M12-F07-VIEW | Bộ lọc Sản phẩm, Kho nguồn, Kho đích, Từ ngày, Đến ngày; phân trang; tiêu đề cột | Xem danh sách phiếu chuyển kho; cột: Số phiếu (`Id`), Ngày (`Date`), Sản phẩm, Kho nguồn, Kho đích, Số lượng, Ghi chú, Người tạo, Thời điểm tạo | Luôn hiện, chỉ đọc |
| M12-F07-ADD | Hộp thoại Chuyển kho: ô chọn Sản phẩm; ô chọn Kho nguồn; ô chọn Kho đích; ô Số lượng; ô Ngày (chỉ đọc); ô Ghi chú; nút Lưu | Ghi một phiếu chuyển kho cùng hai dòng kho (BR-M12-087); hộp thoại hiện thêm đơn vị tính, Tồn kho nguồn, Tồn kho đích, Tồn kho nguồn sau chuyển và Tồn kho đích sau chuyển (chỉ đọc) | Nút Lưu khoá khi form chưa hợp lệ, khi khách sạn chưa có ngày hệ thống hoặc khi đang xử lý |
| - | Nút Đóng | Đóng hộp thoại không lưu | Luôn hiện trong hộp thoại |
| - | Biểu tượng hợp lệ | Báo đã nhập đủ hoặc chưa đủ thông tin | Luôn hiện trong hộp thoại |

#### Trường dữ liệu

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| Sản phẩm (bộ lọc) | int, tham chiếu `Product` | không | sản phẩm của khách sạn đang chọn | trống | BR-M12-001, BR-M12-089 |
| Kho nguồn, Kho đích (bộ lọc) | danh sách chọn nhiều | không | kho của khách sạn đang chọn, kể cả kho Ngừng sử dụng; trống là mọi kho | trống | BR-M12-001, BR-M12-089 |
| Từ ngày, Đến ngày (bộ lọc) | date | không | Từ ngày không lớn hơn Đến ngày (vi phạm hiện "Từ ngày không được lớn hơn Đến ngày."); lọc theo `Date` | trống | BR-M12-089 |
| `StockTransfer.Id` (Số phiếu) | int, tự tăng | có | hiển thị; bằng `TransferId` của hai dòng kho | tự sinh | BR-M12-087 |
| `StockTransfer.ProductId` | int, tham chiếu `Product` | có | chỉ sản phẩm cùng khách sạn có `UseWarehouse` true và `Status` true; chưa chọn hiện "Vui lòng chọn sản phẩm." | trống; sản phẩm của dòng khi mở từ M12-F01 | BR-M12-001, BR-M12-005, BR-M12-086 |
| `StockTransfer.FromWarehouseId` (Kho nguồn) | int, tham chiếu `Warehouse` của MOD-02 | có | kho của khách sạn đang chọn, đang Sử dụng hoặc đã Ngừng sử dụng (kho đã ngừng hiện nhãn "(đã ngừng)"); chưa chọn hiện "Vui lòng chọn kho nguồn." | Kho chính (kho của dòng khi mở từ M12-F01 theo từng kho) | BR-M12-080, BR-M12-086 |
| `StockTransfer.ToWarehouseId` (Kho đích) | int, tham chiếu `Warehouse` của MOD-02 | có | kho đang Sử dụng của khách sạn đang chọn, khác Kho nguồn; chưa chọn hiện "Vui lòng chọn kho đích." | trống | BR-M12-080, BR-M12-086 |
| `StockTransfer.Quantity` | decimal(10,3) | có | lớn hơn 0; tối đa 9,999,999.999; tối đa 3 chữ số thập phân; không lớn hơn tồn kho nguồn; theo đơn vị tính của sản phẩm | trống | BR-M12-004, BR-M12-086 |
| `StockTransfer.Date` | datetime2, ngày thuần | có | luôn bằng ngày hệ thống; chỉ đọc | ngày hệ thống | BR-M12-006, BR-M12-087 |
| `StockTransfer.Note` | nvarchar(500) | không | tối đa 500 ký tự; quá thì hiện "Ghi chú tối đa 500 ký tự." | trống | BR-M12-087 |
| `HotelId` | int | có | khách sạn đang chọn | khách sạn đang chọn | BR-M12-001 |
| `ExpectedDate` | date | có | bằng ngày hệ thống mà hộp thoại đã đọc từ VW-01 | ngày hệ thống lúc mở hộp thoại | BR-M12-011, BR-M12-087 |
| `ExpectedStock` | decimal(15,3) | có | bằng Tồn kho nguồn mà hộp thoại đã hiện lúc người dùng xem; có thể âm | tồn kho nguồn đã hiện | BR-M12-087 |
| `RequestId` | chuỗi định danh | có | duy nhất theo (`HotelId`, `RequestId`) | giao diện sinh một lần khi mở hộp thoại, giữ khi bấm lại hoặc tải lại | BR-M12-012 |
| Đơn vị tính | nvarchar, hiển thị | có | tên `Unit` theo `Product.UnitId` (VW-10) | - | BR-M12-086 |
| Tồn kho nguồn, Tồn kho đích | decimal, tính ra, không lưu | có | chỉ đọc, 3 chữ số thập phân, tại ngày hệ thống (LF-M12-02) | - | BR-M12-003 |
| Tồn sau chuyển của kho nguồn và kho đích | decimal, tính ra, không lưu | có | chỉ đọc; kho nguồn bằng tồn kho nguồn trừ `Quantity`, kho đích bằng tồn kho đích cộng `Quantity` | - | BR-M12-003, BR-M12-087 |
| `StockTransfer.CreatedDate`, `StockTransfer.CreatedUser` | datetime2, int (mã người dùng của core) | có | tự điền, giờ UTC+7 | thời điểm ghi, người đang đăng nhập | BR-M12-007, BR-M12-008 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M12-001, BR-M12-002, BR-M12-003, BR-M12-004, BR-M12-005, BR-M12-006, BR-M12-007, BR-M12-008, BR-M12-009, BR-M12-010, BR-M12-011, BR-M12-012, BR-M12-013, BR-M12-014, BR-M12-015, BR-M12-016, BR-M12-080.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M12-086 | PHẢI | Điều kiện của phiếu chuyển kho (D93, XF-18 bước 5). Một phiếu chuyển đúng một sản phẩm từ một kho nguồn sang một kho đích. Mỗi vi phạm hiện đúng một thông điệp dưới đúng ô và khoá nút Lưu; lệnh gọi thẳng bị từ chối với cùng thông điệp, không ghi gì. Thứ tự kiểm: sản phẩm cùng khách sạn, `UseWarehouse` true ("Sản phẩm không theo dõi kho") và `Status` true ("Sản phẩm đã ngừng sử dụng"); kho nguồn cùng khách sạn, đang Sử dụng hoặc đã Ngừng sử dụng ("Kho nguồn không thuộc khách sạn này"), và kho đích cùng khách sạn, đang Sử dụng ("Kho không thuộc khách sạn này hoặc đã ngừng sử dụng"); kho nguồn đã Ngừng sử dụng vẫn chuyển ra được để chuyển nốt tồn (hợp đồng 0.4.47, X33, X34; OQ-M12-031 đã đóng); hai kho khác nhau ("Kho nguồn và kho đích phải khác nhau"); số lượng lớn hơn 0 ("Số lượng chuyển phải lớn hơn 0"), tối đa 9,999,999.999 ("Số lượng chuyển tối đa 9,999,999.999") và tối đa 3 chữ số thập phân ("Số lượng chuyển tối đa 3 chữ số thập phân"); tồn của sản phẩm ở kho nguồn lúc ghi (dưới khoá `Product`) không nhỏ hơn số lượng chuyển ("Kho nguồn chỉ còn [tồn] [đơn vị]; không chuyển được [số lượng]."). Chuyển kho KHÔNG được làm tồn kho nguồn âm, nên kho nguồn có tồn bằng 0 hoặc âm thì không chuyển được: đây là ngoại lệ có tên của BR-M12-014 (bán, nhập và điều chỉnh không bị chặn vì tồn). Tồn kho đích không bị giới hạn: chuyển vào kho đang âm vẫn ghi được. Số lượng tính theo đúng đơn vị tính của sản phẩm, không quy đổi (BR-M12-026). | XF-18 bước 5; INV-09; TX-28; D93 |
| BR-M12-087 | PHẢI | Ghi phiếu chuyển kho (TX-28, D93). Bấm Lưu hợp lệ thì trong MỘT giao dịch TX-28: ghi `StockTransfer` (`HotelId`, `FromWarehouseId`, `ToWarehouseId`, `ProductId`, `Quantity`, `Date` là ngày hệ thống, `Note`, `CreatedDate`, `CreatedUser`), rồi ghi hai dòng `StockMovement` cùng `ProductId`, `Quantity`, `Date`, `TransferId` là `Id` của phiếu và `ReferenceTransactionItemId` trống: dòng Export ở kho nguồn ghi trước, dòng Import ở kho đích ghi sau; `Note` của mỗi dòng là "Chuyển kho [số phiếu]" ghép với ": " và ghi chú của phiếu nếu có, cắt ở 500 ký tự (cắt phần ghi chú; `StockTransfer.Note` giữ đủ ghi chú tối đa 500 ký tự). Lệnh mang `RequestId`, `ExpectedDate` và `ExpectedStock`. Giao dịch lấy khoá chia sẻ `TimeSystem` rồi đọc lại ngày hệ thống (khác `ExpectedDate` thì `ERR-DAY`; chờ khoá quá CF-31 giây cộng 5 giây thì `ERR-BUSY`), lấy khoá `Product` độc quyền của sản phẩm, tính tồn S của sản phẩm ở kho nguồn (LF-M12-02) và so với `ExpectedStock`: khác nhau thì KHÔNG ghi, trả `ERR-STATE` "Tồn của [sản phẩm] ở [kho nguồn] đã đổi từ [ExpectedStock] sang [S] kể từ lúc bạn xem; kiểm tra lại số lượng rồi xác nhận.", giao diện hiện lại tồn mới S và chỉ gửi lệnh mới (`RequestId` mới, `ExpectedStock` bằng S) khi người dùng bấm Lưu lần nữa; bằng nhau thì kiểm BR-M12-086 rồi ghi. Gửi lại cùng `RequestId` đã xử lý trả kết quả của lần đầu (`ERR-DUP`), không ghi lần hai (BR-M12-012). `ExpectedDate` hoặc `ExpectedStock` thiếu thì từ chối, không ghi gì (mã `ERR-INPUT` của mục 7 hợp đồng 0.4.47 đã liệt kê TX-28). Sau mỗi dòng đã ghi chạy LF-M12-04: dòng Export không làm kho nguồn âm nên không phát EV-13; dòng Import ở kho đích còn nhỏ hơn 0 thì phát EV-13 mang kho đích (BR-M12-013). Tồn tổng của sản phẩm không đổi. | TX-28; XF-18 bước 5; INV-20; DC-08; mục 7 hợp đồng; D93 |
| BR-M12-088 | PHẢI | Phiếu chuyển kho chỉ ghi thêm (D93). `StockTransfer` và hai dòng kho của nó KHÔNG sửa, KHÔNG huỷ, KHÔNG xoá (BR-M12-002); không có nút hay lệnh làm việc đó. Chuyển nhầm thì chuyển ngược bằng một phiếu mới từ kho đích về kho nguồn (cần tồn kho đích đủ), hoặc sửa tồn từng kho bằng phiếu kiểm kê. Mỗi phiếu một sản phẩm; chuyển nhiều sản phẩm là nhiều phiếu, mỗi phiếu một giao dịch [CẦN XÁC NHẬN: OQ-M12-029]. Phiếu và hai dòng kho cùng ngày hệ thống lúc ghi, nên Mở lại ngày và Sửa ngày hệ thống tính hai dòng này vào kiểm GATE-06 (BR-M12-044). | INV-01; INV-20; D93 |
| BR-M12-089 | PHẢI | Xem phiếu chuyển kho và mã hành động (D93, CR-13). M12-F07-VIEW liệt kê `StockTransfer` của khách sạn đang chọn, lọc theo Sản phẩm, Kho nguồn, Kho đích, Từ ngày và Đến ngày (các điều kiện kết hợp cùng lúc; Từ ngày lớn hơn Đến ngày thì hiện "Từ ngày không được lớn hơn Đến ngày." và không tải danh sách), sắp theo `Date` giảm dần rồi `Id` giảm dần, 50 dòng mỗi trang, tối đa 100, kèm tổng số dòng khớp bộ lọc (DC-14) [CẦN XÁC NHẬN: OQ-M12-007]. Hai mã hành động mới của bản 0.4.46 khai theo CR-13: `M12-F07-VIEW` khai `inherit_from` `M12-F02-VIEW`; `M12-F07-ADD` khai `default: deny` (chuyển kho làm đổi tồn từng kho nên do quản trị chọn người được dùng; mục 12 hợp đồng không liệt kê chuyển kho là hành động nhạy cảm nên không bắt buộc lý do và không có nhật ký trước và sau riêng, ngoài nhật ký thao tác của core, BR-M12-009). Tên kho đọc qua VW-07; số phiếu và kho là cột công bố của VW-13 (BR-M12-045). | CR-04; CR-13; DC-14; VW-13; D12; D93 |

#### Luồng
Áp dụng LF-M12-13 (chuyển kho trong giao dịch TX-28), LF-M12-02 (tính tồn của hai kho) và LF-M12-04 (kiểm tồn âm sau mỗi dòng ghi). Xem danh sách theo LF-M12-01 với bộ lọc ở BR-M12-089 và thứ tự mặc định `Date` giảm dần rồi `Id` giảm dần. Khác biệt: M12-F07 không có ô tìm nhanh; hộp thoại Chuyển kho mở từ nút Chuyển kho của M12-F01, M12-F02 hoặc của chính chức năng.

#### Hậu điều kiện
Sau khi lưu thành công: có thêm đúng một `StockTransfer` và hai dòng `StockMovement` cùng `TransferId` (Export ở kho nguồn, Import ở kho đích, cùng `Quantity` và `Date`); tồn kho nguồn giảm và tồn kho đích tăng đúng `Quantity`, tồn tổng của sản phẩm không đổi; EV-13 nằm trong `EventOutbox` chỉ khi tồn kho đích còn nhỏ hơn 0 sau dòng Import; core có nhật ký của thao tác; phiếu và hai dòng không sửa, không xoá được. Khi bị từ chối (kể cả `ERR-STATE`, `ERR-DAY`, `ERR-BUSY`): không phiếu nào và không dòng nào được ghi, không sự kiện nào được phát.

#### Nghiệm thu
AC-M12-154, AC-M12-155, AC-M12-156, AC-M12-157, AC-M12-158, AC-M12-159, AC-M12-160, AC-M12-166, AC-M12-167.

#### Nguồn
Hợp đồng luồng 0.4.46 (D93): XF-18 bước 5, TX-28, INV-09, INV-20, mục 2.1 hàng MOD-12 (`StockTransfer`), mục 2.3 (bảng `StockTransfer`, cột `StockMovement.TransferId`), EP-07; `_session/reviews/R9_5BA/R13_viec-theo-module.md` mục MOD-12. Nguồn cũ không có chuyển kho (một kho ngầm định); chức năng là thiết kế mới của hợp đồng 0.4.46. Tên cột `FromWarehouseId` và `ToWarehouseId` đã khớp mục 2.3 hợp đồng 0.4.47 (X31).
