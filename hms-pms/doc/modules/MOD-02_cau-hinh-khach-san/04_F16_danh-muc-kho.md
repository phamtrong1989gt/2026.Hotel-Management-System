---
part_of: MOD-02
file: 04_F16_danh-muc-kho.md
kind: function
function: M02-F16
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F16.md]
---
### M02-F16 Danh mục kho

#### Mục đích
Quản lý danh sách kho của khách sạn (Kho chính, kho quầy bar, kho tầng). Từ hợp đồng 0.4.46 (D93) MOD-12 theo dõi tồn theo từng kho; bảng `Warehouse` do MOD-02 làm chủ vì cột `Service.WarehouseId` của M02-F10 tham chiếu bảng này và MOD-02 không được phụ thuộc MOD-12 (CR-06). Chức năng chỉ giữ danh mục kho: tồn, biến động, kiểm kê và chuyển kho thuộc MOD-12.

#### Tác nhân và tiền điều kiện
Quản lý kho. Phạm vi `per_hotel`. Tiền điều kiện: khách sạn đang mở đã có `Id` (tab 7 hết khoá). Chức năng mở bằng hộp thoại nhỏ từ nút Danh mục kho đặt ở thanh công cụ của tab 7 Mặt hàng (cùng cách nút Mức thuế phí của M02-F13 ở tab 2), luôn hiện kể cả khi chưa có sản phẩm nào. Mọi khách sạn có sẵn kho "Kho chính" (BR-M02-169) nên danh sách không bao giờ trống.

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M02-F16-VIEW | Hộp thoại Danh mục kho; ô tìm nhanh; bộ lọc Trạng thái; phân trang | Xem danh sách kho của khách sạn đang mở; ô tìm nhanh tìm trên `Code`, `Name`; cột: `Code`, `Name`, `IsActive` (nhãn Trạng thái); kho `KHO_CHINH` có nhãn "Kho mặc định" | Luôn hiện |
| M02-F16-ADD | Nút Thêm mới; nút Lưu khi thêm | Thêm một kho (BR-M02-170) | Lưu khoá khi form chưa hợp lệ hoặc đang xử lý |
| M02-F16-EDIT | Nút Sửa trên dòng; nút Lưu khi sửa; công tắc Trạng thái | Sửa `Name` (và `Code` khi kho không phải Kho chính), đổi `IsActive` (Ngừng sử dụng hoặc bật lại, BR-M02-171) | Lưu khoá khi form chưa hợp lệ hoặc đang xử lý; ô `Code` khoá ở Kho chính; công tắc Trạng thái khoá ở Kho chính và bị chặn theo BR-M02-171 |
| M02-F16-DELETE | Nút Xoá trong hộp thoại sửa | Xoá kho chưa được tham chiếu (BR-M02-172) | Chỉ hiện khi sửa kho không phải Kho chính; khoá khi đang xử lý; chặn theo BR-M02-010 |
| - | Nút Đóng | Đóng hộp thoại không lưu | Luôn hiện trong hộp thoại |
| - | Biểu tượng hợp lệ | Báo đã nhập đủ hoặc chưa đủ thông tin | Luôn hiện trong hộp thoại |

#### Trường dữ liệu

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `Id` | int, tự tăng | có | - | tự sinh | Không nhập |
| `HotelId` | int | có | khách sạn đang mở | khách sạn đang mở | BR-M02-002 |
| `Code` | nvarchar | có | tối đa 50 ký tự; `KHO_CHINH` là mã dành riêng của Kho chính | - | BR-M02-005, BR-M02-007, BR-M02-008, BR-M02-169, BR-M02-170 |
| `Name` | nvarchar | có | tối đa 200 ký tự | - | BR-M02-006, BR-M02-007, BR-M02-008, BR-M02-170 |
| `IsActive` | bit | có | true hoặc false; cột thay cho `Status` theo hợp đồng 0.4.46 | true | BR-M02-009, BR-M02-170, BR-M02-171 |
| `CreatedDate` | datetime2 | có | - | thời điểm tạo | BR-M02-013 |
| `CreatedUser` | int, mã người dùng của core | có | - | người dùng đang đăng nhập | BR-M02-013 |
| `UpdatedDate` | datetime2 | không | - | trống | BR-M02-013 |
| `UpdatedUser` | int, mã người dùng của core | không | - | trống | BR-M02-013 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M02-001, BR-M02-002, BR-M02-003, BR-M02-004, BR-M02-005, BR-M02-006, BR-M02-007, BR-M02-008, BR-M02-009, BR-M02-010, BR-M02-011, BR-M02-012, BR-M02-013, BR-M02-151, BR-M02-152, BR-M02-175.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M02-169 | PHẢI | Kho chính (D93). (a) Mỗi khách sạn có đúng một kho `Code` `KHO_CHINH`, `Name` "Kho chính" khi tạo, `IsActive` true, gọi là Kho chính. `KHO_CHINH` là mã dành riêng: MOD-02 và MOD-12 nhận ra Kho chính bằng mã này (mã ghi ở mục 2.3 và VW-07 của hợp đồng 0.4.47, X30 và X32; OQ-M02-056 đã đóng); kho khác KHÔNG được dùng mã này (so sánh theo BR-M02-005). (b) Khi thêm khách sạn, hệ thống tạo Kho chính trong cùng giao dịch với `Hotel`, ba mức thuế phí mặc định và EV-18 (BR-M02-015); tạo kho lỗi thì không tạo khách sạn. (c) Khách sạn tạo trước hợp đồng 0.4.46 chưa có kho: bước chuyển dữ liệu chạy một lần khi nâng cấp và lặp lại an toàn (CR-10: tìm theo (`HotelId`, `Code`) trước khi tạo) tạo Kho chính cho mỗi khách sạn chưa có; không ghi `AuditLog`; MOD-12 chuyển các dòng kho cũ vào Kho chính. (d) Dự phòng cho dữ liệu nạp ngoài MOD-02: khi lưu sản phẩm có `UseWarehouse` true (M02-F11) ở khách sạn chưa có dòng kho nào, hệ thống tạo Kho chính trong cùng giao dịch của lần lưu; đây là chỗ "khi bật theo dõi kho đầu tiên" của hợp đồng. (e) `Service.WarehouseId` trống nghĩa là Kho chính (BR-M02-166); vì Kho chính luôn tồn tại và không Ngừng sử dụng được (BR-M02-171), mọi dịch vụ gắn sản phẩm đều có kho xuất. Kho chính do tập lệnh tạo mang `CreatedUser` là người dùng hệ thống do core cấp, hoặc trống nếu core chưa cấp (DC-07). | CF-07; XF-01 bước 2; CR-10; DC-07; INV-09; D93 |
| BR-M02-170 | PHẢI | Bảng `Warehouse` và mọi cột (D93). Cột: `Id`, `HotelId` (bất biến, BR-M02-002), `Code` (bắt buộc, tối đa 50 ký tự), `Name` (bắt buộc, tối đa 200 ký tự), `IsActive` (bit, mặc định true) và bốn cột kiểm toán (BR-M02-013; hợp đồng 0.4.46 liệt kê năm cột đầu, MOD-02 thêm bốn cột kiểm toán như mọi bảng riêng khách sạn có thao tác sửa, DC-07). `Code` và `Name` duy nhất theo `HotelId`, vĩnh viễn, so sánh theo BR-M02-005 và BR-M02-006 (INV-10), tính cả kho Ngừng sử dụng; trùng thì hiện "Mã đã tồn tại" hoặc "Tên đã tồn tại" dưới ô (BR-M02-008). `IsActive` mang đúng nghĩa của `Status` ở BR-M02-009: kho Ngừng sử dụng bị ẩn khỏi danh sách chọn khi tạo mới và vẫn hiện đúng ở dữ liệu cũ. `Code` sửa được ở kho thường, khoá ở Kho chính; `Name` sửa được ở mọi kho kể cả Kho chính (đổi tên hiển thị, `Code` `KHO_CHINH` giữ nguyên). Đổi `Code` hoặc `Name` không đổi tham chiếu vì các bảng khác tham chiếu bằng `Id`. Hai khách sạn có thể cùng một `Code` (ví dụ `KHO_CHINH`) vì mã duy nhất theo `HotelId`. | INV-10; DC-07; VW-07; D93 |
| BR-M02-171 | PHẢI | Ngừng sử dụng kho (DC-12, D93). (a) Kho chính KHÔNG Ngừng sử dụng được: hiện "Kho chính là kho mặc định, không ngừng sử dụng được" và không ghi. (b) Kho đang được ít nhất một dịch vụ `Status` true chọn làm `Service.WarehouseId` KHÔNG Ngừng sử dụng được: hiện "Kho đang là kho xuất của dịch vụ [Code]; hãy đổi kho của dịch vụ trước", nêu tối đa 10 mã dịch vụ đầu theo `Code` kèm tổng số; đây là quy tắc nội bộ chặt hơn mức tối thiểu của DC-12 (như BR-M02-012). (c) Với kho còn lại, hệ thống gọi DC-12 (đếm qua mọi khoá ngoại tới `Warehouse`: `Service`, `TransactionItem`, `StockMovement`, `StockCount`, `StockTransfer`); đếm lớn hơn 0 thì hiện cảnh báo nêu số lượng theo từng bảng kèm dòng "Nên chuyển hết tồn của kho sang kho khác ở MOD-12 trước; nếu còn tồn thì vẫn chuyển ra được sau khi kho Ngừng sử dụng" và chỉ lưu khi người dùng xác nhận (BR-M02-010). MOD-02 không đọc tồn nên không tự biết kho còn tồn hay không; hợp đồng 0.4.47 (X33, X34) cho kho đã Ngừng sử dụng làm kho nguồn của Chuyển kho, nên không có tồn nào bị kẹt (OQ-M02-057 đã đóng). (d) Kho Ngừng sử dụng bị ẩn khỏi mọi danh sách chọn khi tạo mới (BR-M02-009): ô kho xuất của dịch vụ (BR-M02-166) cùng những ô chọn kho của MOD-12 (Nhập kho, phiếu kiểm kê, Kho đích của phiếu chuyển kho); riêng ô Kho nguồn của phiếu chuyển kho vẫn liệt kê kho đã ngừng để chuyển nốt tồn (hợp đồng 0.4.47); kho vẫn hiện đúng ở dữ liệu và báo cáo đã có. (e) Bật lại kho (`IsActive` true) làm được ngay, không có điều kiện cha. | DC-12; BR-M02-009; BR-M02-010; BR-M02-012; TX-28; D93 |
| BR-M02-172 | PHẢI | Xoá kho (DC-12, D93). Chỉ xoá thật khi hàm đếm DC-12 không còn bản ghi tham chiếu qua mọi khoá ngoại tới `Warehouse` (BR-M02-010, BR-M02-011): đếm lớn hơn 0 thì chặn "Không thể xoá vì đã có N bản ghi khác sử dụng" và chỉ cho Ngừng sử dụng theo BR-M02-171. Kho chính KHÔNG xoá được kể cả khi chưa có tham chiếu: hiện "Kho chính là kho mặc định, không xoá được" và không ghi. Xoá thật luôn hiện hộp thoại xác nhận; `Code` và `Name` của kho đã xoá thật dùng lại được (BR-M02-007). | DC-12; INV-10; D93 |
| BR-M02-175 | PHẢI | Mã hành động của danh mục kho khai theo CR-13. `M02-F16-VIEW` khai `inherit_from` `M02-F11-VIEW` (người đã xem được sản phẩm thì xem được danh mục kho khi nâng cấp khách sạn đã có người dùng); `M02-F16-ADD`, `M02-F16-EDIT` và `M02-F16-DELETE` khai `default: deny`: không ai tự có quyền thêm, sửa (kể cả Ngừng sử dụng và bật lại kho) hay xoá kho cho tới khi quản trị cấp mã ở core (D12). Bốn mã này không phải mã nhạy cảm của mục 12 hợp đồng: không bắt buộc lý do và không có nhật ký trước và sau riêng ngoài nhật ký thao tác của core (BR-M02-004). Danh sách mã hành động mới cho core đối chiếu do `gen-action-appendix.js` sinh (CR-13). | CR-04; CR-13; D12; cùng cách của MOD-12 |
| BR-M02-173 | PHẢI | Công bố và ranh giới của danh mục kho (D93). MOD-02 công bố bảng `Warehouse` (`Id`, `HotelId`, `Code`, `Name`, `IsActive`) qua VW-07 cho MOD-08 (chép `TransactionItem.WarehouseId` lúc ghi, trống thì Kho chính) và MOD-12 (danh mục kho, các ô chọn kho, tên kho ở màn tồn) cùng mọi module cần tên kho. MOD-02 chỉ lưu danh mục: KHÔNG ghi `StockMovement`, `StockCount`, `StockTransfer` hay `TransactionItem`, KHÔNG tính tồn và KHÔNG phát sự kiện nào khi thêm, sửa, Ngừng sử dụng hay xoá kho. Mọi truy vấn kèm `HotelId` (D79); kho của khách sạn khác không đọc, không chọn và không tham chiếu được (BR-M02-003). Mỗi thao tác thêm, sửa, Ngừng sử dụng, bật lại và xoá core ghi nhật ký (BR-M02-004); mục 12 hợp đồng không liệt kê hành động nhạy cảm của kho nên không có mã nhạy cảm riêng và không ghi `AuditLog` riêng (INV-21 không liệt kê bảng này). | VW-07; DC-02; CR-06; D79; D93 |

#### Luồng
Áp dụng LF-M02-01, LF-M02-02, LF-M02-03, LF-M02-04. Khác biệt: danh sách mở bằng hộp thoại nhỏ từ tab 7 (không phải hộp thoại toàn màn hình); ở LF-M02-02 bước 3 và LF-M02-03 bước 2, hệ thống kiểm `Code`, `Name` duy nhất theo `HotelId` (BR-M02-170) và chặn mã dành riêng `KHO_CHINH` ở kho thường (BR-M02-169); ở LF-M02-04 bước 1, Kho chính không xoá được (BR-M02-172).

Luồng riêng của chức năng: Ngừng sử dụng kho.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Quản lý kho | Mở Sửa kho, tắt công tắc Trạng thái rồi Lưu | Hệ thống kiểm theo thứ tự: Kho chính thì chặn (BR-M02-171 a); kho đang là kho xuất của dịch vụ `Status` true thì chặn và nêu mã dịch vụ (BR-M02-171 b) |
| 2 | Hệ thống | Kho qua hai kiểm trên | Gọi DC-12; đếm bằng 0 thì ghi `IsActive` false ngay; đếm lớn hơn 0 thì hiện cảnh báo số lượng theo bảng (BR-M02-171 c) |
| 3 | Quản lý kho | Xác nhận | Ghi `IsActive` false, điền `UpdatedDate` và `UpdatedUser`; core ghi nhật ký; kho ẩn khỏi các ô chọn kho khi tạo mới |
| 4 | Quản lý kho | Từ chối xác nhận | Không đổi `IsActive` |
| 5 | Quản lý kho | Bật lại công tắc ở kho Ngừng sử dụng rồi Lưu | `IsActive` true; kho hiện lại ở các ô chọn kho |

#### Hậu điều kiện
Sau thêm hoặc sửa thành công: kho có trong danh sách và chọn được ở ô kho xuất của dịch vụ (M02-F10) cùng các ô chọn kho của MOD-12 nếu `IsActive` true. Sau Ngừng sử dụng thành công: kho bị ẩn khỏi các ô chọn khi tạo mới, dữ liệu cũ giữ nguyên. Sau xoá thành công: kho không còn, `Code` và `Name` dùng lại được. Core có nhật ký của thao tác. Khách sạn luôn còn đúng một Kho chính đang Sử dụng.

#### Nghiệm thu
AC-M02-001, AC-M02-002, AC-M02-003, AC-M02-004, AC-M02-005, AC-M02-006, AC-M02-007, AC-M02-008, AC-M02-009, AC-M02-010, AC-M02-011, AC-M02-012, AC-M02-013, AC-M02-014, AC-M02-015, AC-M02-016, AC-M02-017, AC-M02-253, AC-M02-254, AC-M02-255, AC-M02-257, AC-M02-258.

#### Nguồn
Hợp đồng luồng 0.4.46 (D93): mục 2.1 hàng MOD-02 (bảng `Warehouse` do MOD-02 làm chủ), mục 2.3 (bảng `Warehouse`, cột `Service.WarehouseId`), VW-07, INV-09, INV-10, INV-20, DC-12, EP-07; `_session/reviews/R9_5BA/R13_viec-theo-module.md` mục MOD-02. Nguồn cũ không có danh mục kho (chỉ một kho ngầm định); danh mục kho là thiết kế mới của hợp đồng 0.4.46. Hợp đồng 0.4.47 ghi mã dành riêng `KHO_CHINH` và cho kho nguồn đã ngừng chuyển ra (X30, X32, X33, X34). Việc MOD-02 làm chủ bảng (thay vì MOD-12 như brief R13 ghi) theo mục 3.1 và CR-06: `Service.WarehouseId` của MOD-02 tham chiếu bảng này và MOD-02 không phụ thuộc MOD-12.
