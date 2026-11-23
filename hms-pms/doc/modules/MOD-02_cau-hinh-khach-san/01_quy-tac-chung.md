---
part_of: MOD-02
file: 01_quy-tac-chung.md
kind: rules
read_first: 00_index.md
---
## 3. Quy tắc nghiệp vụ chung

Các quy tắc dưới đây áp dụng cho cả 16 chức năng. Nội dung đầy đủ chỉ nằm ở bảng này; mỗi khối chức năng liệt kê mã quy tắc áp dụng. Quy tắc nói "bảng có cột X" chỉ có hiệu lực ở chức năng mà bảng có cột đó; bảng trường của từng chức năng cho biết cột nào có.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M02-001 | PHẢI | Mọi chức năng của module, trừ M02-F01, chỉ xử lý khách sạn đang mở trong hộp thoại cấu hình khách sạn. Khách sạn đã chọn không đổi trong hộp thoại; muốn làm việc với khách sạn khác thì đóng hộp thoại và mở khách sạn khác. Danh sách khách sạn của M02-F01 là dữ liệu chung nên không yêu cầu chọn khách sạn. Ngoại lệ có tên: M02-F15 đọc thêm một khách sạn nguồn nhưng chỉ ghi vào khách sạn đang mở (BR-M02-118). | D13; `02_DanhMuc/00_TongQuan.md` mục 2.1; `02_DanhMuc/01_Hotel.md` mục 3 |
| BR-M02-002 | PHẢI | Mỗi bản ghi của bảng riêng theo khách sạn (mọi bảng của module trừ `Hotel`, `RoomConnection`, `RoomAdvancedNote`, `ProductsService`) mang `HotelId` của khách sạn đang chọn; `HotelId` không đổi sau khi tạo. Máy chủ đối chiếu `HotelId` của bản ghi với `HotelId` của lệnh, sai thì từ chối ở máy chủ, không chỉ ẩn nút trên giao diện. Ba bảng nối kể trên thừa hưởng phạm vi khách sạn từ bảng cha. | D13; DC-02; INV-05; GAP-27; M15 test 4 |
| BR-M02-003 | PHẢI | Mọi tham chiếu giữa hai bản ghi riêng theo khách sạn phải cùng `HotelId`: `Floor` với `Zone`, `Room` với `Zone`, `Floor` và `RoomType`, `RoomBlock` với `Room`, hai phòng của `RoomConnection`, `RoomAdvancedNote` với `Room`, `Service` với `ServiceType` và `Warehouse`, `Product` với dịch vụ liên kết, `HotelServiceBinding` với `Service`. Máy chủ từ chối khi sai. | INV-16; `DB_CoSoDuLieu.md` Phần B.1 |
| BR-M02-004 | PHẢI | Mỗi thao tác thêm, sửa, xoá, đóng khoá, gán và bỏ gán sinh nhật ký thao tác do core ghi. | D14; INV-14 |
| BR-M02-005 | PHẢI | Với bảng có cột `Code` (`Hotel`, `Zone`, `Floor`, `RoomType`, `Room`, `ServiceType`, `Service`, `Product`, `Warehouse`): `Code` là trường bắt buộc và duy nhất vĩnh viễn. Phạm vi duy nhất: theo `HotelId` với bảng riêng khách sạn, toàn hệ thống với `Hotel`. So sánh không phân biệt hoa thường, sau khi bỏ khoảng trắng đầu và cuối, tính cả bản ghi đã Ngừng sử dụng. Ràng buộc duy nhất là loại thông thường, không phải chỉ mục lọc theo `Status`. `Room.Code` duy nhất theo `HotelId`, không theo khu vực hay tầng, nên hai toà của cùng khách sạn không có hai phòng cùng mã. `Floor.Code` duy nhất theo `HotelId`: [CẦN XÁC NHẬN: OQ-M02-028] | `DB_CoSoDuLieu.md` Phần C Nguyên tắc 1; INV-10; M9 mục 2 dòng 1 |
| BR-M02-006 | PHẢI | Với bảng có cột `Name` (`Hotel`, `Zone`, `Floor`, `RoomType`, `ServiceType`, `Service`, `Product`, `Warehouse`): `Name` là trường bắt buộc và duy nhất vĩnh viễn, cùng phạm vi và cùng cách so sánh với `Code` của BR-M02-005. `Room`, `RoomBlock`, `TaxAndServiceCharge`, `HotelServiceBinding` không có `Name` nên không áp dụng. Riêng `Floor.Name` duy nhất theo (`HotelId`, `ZoneId`): hai khu vực của cùng khách sạn có thể cùng có tầng "Tầng 5" (INV-10, BR-M02-095). | `DB_CoSoDuLieu.md` Phần C Nguyên tắc 1; M9 mục 2 dòng 1b; INV-10 |
| BR-M02-007 | PHẢI | Mã hoặc tên của bản ghi đã bị xoá thật được dùng lại. Mã hoặc tên của bản ghi chỉ Ngừng sử dụng KHÔNG được dùng lại (phòng "201" đã Ngừng sử dụng thì không tạo phòng mới mã "201"). | `DB_CoSoDuLieu.md` Phần C Nguyên tắc 1; M15 test 3 |
| BR-M02-008 | PHẢI | Khi `Code` hoặc `Name` trùng, hệ thống từ chối lưu, hiện lỗi "Mã đã tồn tại" hoặc "Tên đã tồn tại" ngay dưới đúng trường trùng và không ghi dữ liệu. Khi sửa, kiểm tra trùng loại trừ chính bản ghi đang sửa. | `02_DanhMuc/01_Hotel.md` mục 3; M9 mục 2 dòng 1b |
| BR-M02-009 | PHẢI | Với bảng có cột `Status` (riêng `Warehouse` dùng cột `IsActive` cùng nghĩa, BR-M02-170): `Status` mặc định `true` (Sử dụng) khi thêm. Bản ghi `Status=false` (Ngừng sử dụng) bị ẩn khỏi danh sách chọn khi tạo mới ở mọi chức năng và module khác, và vẫn hiển thị đúng ở dữ liệu lịch sử và báo cáo đã gắn nó. | `DB_CoSoDuLieu.md` Phần C Nguyên tắc 1 |
| BR-M02-010 | PHẢI | Trước khi Xoá cứng, Ngừng sử dụng hoặc đổi thuộc tính khoá của một bản ghi, hệ thống gọi hàm đếm tham chiếu của nền tảng ứng dụng (DC-12): hàm đếm qua mọi khoá ngoại của mọi module và trả danh sách (bảng, số lượng). Xoá cứng khi đếm lớn hơn 0 thì chặn, hiện "Không thể xoá vì đã có N bản ghi khác sử dụng" (N là tổng số đếm được) và chỉ cho chuyển sang Ngừng sử dụng khi bảng có `Status`. Ngừng sử dụng khi đếm lớn hơn 0 được phép: hiện cảnh báo nêu số lượng theo từng bảng và chỉ lưu khi người dùng xác nhận (trừ trường hợp BR-M02-012). Đổi thuộc tính khoá khi đếm lớn hơn 0 thì chặn (BR-M02-058, BR-M02-063, BR-M02-156, BR-M02-157). Hàm đếm loại trừ các bảng nối thuần gắn riêng của chính bản ghi (`RoomConnection`, `RoomAdvancedNote`, `ProductsService`): dòng nối không tính vào số đếm tham chiếu, bị xoá cùng bản ghi chủ khi Xoá cứng, và điều kiện chặn do dòng nối (sản phẩm còn liên kết dịch vụ) là quy tắc riêng của module (BR-M02-156), không phải kết quả của hàm đếm. OQ-M02-018 đã đóng theo DC-12. | DC-12; INV-10; `DB_CoSoDuLieu.md` Phần C Nguyên tắc 2 và Phần D; OQ-M02-018 (đã đóng) |
| BR-M02-011 | PHẢI | Với bảng có thao tác Xoá (mọi bảng của module trừ `Hotel` và `RoomBlock`), khi đếm tham chiếu bằng 0, Xoá là xoá thật và luôn hiện hộp thoại xác nhận trước khi xoá. Các dòng của bảng nối thuần gắn riêng với bản ghi bị xoá (`RoomConnection`, `RoomAdvancedNote` của phòng; `ProductsService` của sản phẩm hoặc dịch vụ) bị xoá cùng. | `DB_CoSoDuLieu.md` Phần C Nguyên tắc 2 và 5 |
| BR-M02-012 | KHÔNG ĐƯỢC | Bản ghi cha còn bản ghi con `Status=true` thì KHÔNG ĐƯỢC chuyển sang Ngừng sử dụng: khu vực còn tầng hoặc phòng đang Sử dụng; tầng còn phòng đang Sử dụng; loại phòng còn phòng đang Sử dụng; loại dịch vụ còn dịch vụ đang Sử dụng. Người dùng ngừng sử dụng lần lượt từng con rồi mới tới cha. Khách sạn không thuộc quy tắc này: khách sạn Ngừng sử dụng được ngay kèm cảnh báo của DC-12 (GAP-35). DC-12 cho phép Ngừng sử dụng kèm cảnh báo và cho phép module chặt hơn theo quy tắc nghiệp vụ riêng; việc chặn Ngừng sử dụng bản ghi cha còn con đang Sử dụng là quy tắc nội bộ của module, chặt hơn mức tối thiểu của DC-12, theo nguyên tắc cha con của nguồn (OQ-M02-025 đã đóng). Khu vực hoặc tầng còn phòng đang Sử dụng thì thông báo chặn kèm lối tới ngừng sử dụng phòng theo lô (BR-M02-096, BR-M02-097) | `DB_CoSoDuLieu.md` Phần C Nguyên tắc 4; `02_DanhMuc/00_TongQuan.md` mục 4 |
| BR-M02-013 | PHẢI | Với bảng có cột kiểm toán: `CreatedDate` và `CreatedUser` tự điền khi tạo; `UpdatedDate` và `UpdatedUser` để trống cho tới lần sửa đầu tiên, từ đó tự điền ở mỗi lần sửa. Người dùng không nhập bốn trường này. Bảng nối thuần (`RoomConnection`, `RoomAdvancedNote`, `ProductsService`) không có cột kiểm toán. Cột kiểm toán của `RoomBlock` và `HotelServiceBinding`: (OQ-M02-011 đã đóng theo D89: cả hai bảng có đủ bốn cột kiểm toán) | `DB_CoSoDuLieu.md__1.md` quy ước audit; DC-07 |
| BR-M02-151 | PHẢI | Miền giá trị do máy chủ kiểm. Mọi trường số và chuỗi có giới hạn ở cột Giới hạn của bảng trường (`Order`, `GuestNumber`, `MinutesBlock`, `Price`, `ImportPrice`, `MinimumInventory`, `MaximumInventory`, `TaxRate`, `ServiceCharge`, `Percentage`, tham số vận hành) được MÁY CHỦ kiểm lại miền và số chữ số thập phân, không chỉ nút Lưu của giao diện. Ngoài miền thì từ chối, không ghi gì, trả thông điệp theo mẫu "[Tên trường] phải từ [a] đến [b]", "[Tên trường] tối đa [n] chữ số thập phân" hoặc "[Tên trường] phải là số nguyên"; trường bắt buộc để trống thì "[Tên trường] không được để trống". Gọi thẳng máy chủ với `TaxRate` -1 hoặc 101 cho cùng kết quả như nhập ở giao diện. Ngoại lệ về miền: `TaxRate` của dịch vụ, `Percentage` của mức `Type` Tax và `Hotel.DefaultTaxRate` chỉ nhận 0, 5, 8 hoặc 10 với thông điệp "Thuế suất chỉ nhận 0, 5, 8 hoặc 10" (BR-M02-163). Thông điệp riêng của từng trường ghi ở quy tắc của chức năng; chưa ghi thì dùng mẫu này. | M9 mục 2; D89 |
| BR-M02-152 | PHẢI | Bật lại và thêm bản ghi con dưới cha (chiều ngược của BR-M02-012). KHÔNG ĐƯỢC bật `Status` true của tầng khi khu vực cha đang Ngừng sử dụng; của phòng khi khu vực, tầng hoặc loại phòng của nó đang Ngừng sử dụng; của dịch vụ khi loại dịch vụ cha đang Ngừng sử dụng. KHÔNG ĐƯỢC thêm tầng dưới khu vực, thêm phòng dưới khu vực, tầng hoặc loại phòng, thêm dịch vụ dưới loại dịch vụ đang Ngừng sử dụng. Từ chối với "Hãy dùng lại [khu vực, tầng, loại phòng hoặc loại dịch vụ] [Code] trước" (bật lại) hoặc "[Loại cha] [Code] đã ngừng sử dụng" (thêm mới) và không ghi. Máy chủ đọc lại `Status` của cha trong chính giao dịch ghi và giữ khoá hàng cha tới khi ghi xong, để cha không bị Ngừng sử dụng xen giữa hai thao tác của hai quản trị viên (không để phòng Sử dụng nằm dưới loại phòng đã ngừng làm phòng ẩn khỏi sơ đồ nhưng vẫn tính vào số phòng cho thuê). KHÔNG ĐƯỢC bật `Status` true của dịch vụ khi kho xuất của nó (`Service.WarehouseId`) đang Ngừng sử dụng: từ chối "Hãy đổi kho xuất của dịch vụ trước" và không ghi; đổi ô kho xuất sang kho đang Sử dụng (hoặc về mặc định Kho chính) trong cùng lần Lưu thì bật lại được (BR-M02-166, BR-M02-171). | BR-M02-012; BR-M02-025; BR-M02-166; BR-M02-171; INV-16; D89 |

Các luồng chuẩn của module (mỗi luồng là một bảng). Danh sách và thao tác của chức năng nào dùng cách hiển thị nào (dòng sửa tại chỗ hay hộp thoại) ghi ở bảng Hành động của chức năng đó.

Luồng LF-M02-01: Xem danh sách trong khách sạn đang mở.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Mở chức năng (tab) trong hộp thoại khách sạn | Hệ thống hiện trang đầu của danh sách, chỉ gồm bản ghi của khách sạn đang mở (BR-M02-001), theo thứ tự sắp xếp mặc định [CẦN XÁC NHẬN: OQ-M02-022] |
| 2 | Người dùng | Nhập chuỗi vào ô tìm nhanh (nếu chức năng có ô này) | Danh sách chỉ còn bản ghi có `Code` hoặc `Name` chứa chuỗi nhập |
| 3 | Người dùng | Chọn bộ lọc Trạng thái (Tất cả, Sử dụng, Không sử dụng) nếu bảng có `Status` | Danh sách chỉ còn bản ghi có `Status` tương ứng |
| 4 | Người dùng | Đổi trang, đổi số dòng, hoặc bấm tiêu đề cột | Danh sách tải lại theo trang và thứ tự sắp xếp mới |

Luồng LF-M02-02: Thêm bản ghi.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Bấm Thêm mới hoặc Thêm dòng | Hệ thống mở hộp thoại trống hoặc dòng trống ở chế độ sửa; công tắc Trạng thái bật nếu bảng có `Status` (BR-M02-009); các trường có mặc định hiện giá trị mặc định |
| 2 | Người dùng | Nhập các trường | Biểu tượng hợp lệ báo đủ hoặc thiếu thông tin; nút Lưu khoá khi form chưa hợp lệ |
| 3 | Người dùng | Bấm Lưu | Hệ thống kiểm tra `Code` và `Name` trùng (BR-M02-005, BR-M02-006) và kiểm tra tham chiếu cùng `HotelId` (BR-M02-003) |
| 4 | Hệ thống | Có lỗi | Hiện lỗi dưới trường lỗi, giữ nguyên hộp thoại hoặc dòng, không ghi (BR-M02-008) |
| 5 | Hệ thống | Hợp lệ | Ghi bản ghi kèm `HotelId` (BR-M02-002), điền `CreatedDate` và `CreatedUser` (BR-M02-013); core ghi nhật ký (BR-M02-004) |
| 6 | Hệ thống | Sau khi ghi | Đóng hộp thoại hoặc thoát chế độ sửa dòng và nạp lại danh sách (OQ-M02-021 đã đóng theo D89) |

Luồng LF-M02-03: Sửa bản ghi.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Bấm Sửa trên một dòng | Hệ thống nạp lại bản ghi mới nhất theo `Id` rồi mở hộp thoại hoặc bật chế độ sửa dòng; nếu bản ghi không còn thì báo "Dữ liệu không tồn tại" |
| 2 | Người dùng | Đổi trường rồi bấm Lưu | Hệ thống kiểm tra trùng, loại trừ chính bản ghi này (BR-M02-008), và kiểm tra tham chiếu cùng `HotelId` (BR-M02-003) |
| 3 | Hệ thống | Có lỗi | Hiện lỗi dưới trường lỗi, không ghi |
| 4 | Hệ thống | Hợp lệ | Ghi bản ghi, điền `UpdatedDate` và `UpdatedUser` (BR-M02-013); core ghi nhật ký (BR-M02-004); đóng hộp thoại hoặc thoát chế độ sửa dòng và nạp lại danh sách (OQ-M02-021 đã đóng theo D89) |
| 5 | Người dùng | Bấm Huỷ trên dòng đang sửa tại chỗ | Dòng mới chưa lưu bị bỏ; dòng đã có nạp lại giá trị đã lưu theo `Id`; không ghi gì |

Luồng LF-M02-04: Xoá bản ghi hoặc ngừng sử dụng.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Người dùng | Bấm Xoá | Hệ thống gọi hàm đếm tham chiếu của nền tảng (DC-12, BR-M02-010) |
| 2 | Hệ thống | Có tham chiếu | Chặn, hiện "Không thể xoá vì đã có N bản ghi khác sử dụng", giữ nguyên bản ghi; người dùng có thể tắt công tắc Trạng thái ở luồng LF-M02-03: hệ thống hiện cảnh báo nêu số lượng theo từng bảng và chỉ lưu khi người dùng xác nhận; còn bản ghi con đang Sử dụng thì việc tắt bị chặn (BR-M02-012) |
| 3 | Hệ thống | Không có tham chiếu | Hiện hộp thoại xác nhận xoá (BR-M02-011) |
| 4 | Người dùng | Xác nhận | Xoá thật cùng các dòng bảng nối gắn riêng với bản ghi, core ghi nhật ký (BR-M02-004), nạp lại danh sách; mã và tên được dùng lại (BR-M02-007) |
| 5 | Người dùng | Từ chối ở hộp thoại xác nhận | Không xoá, giữ nguyên màn hình hiện tại |

Luồng LF-M02-05: Cấu hình ban đầu của một khách sạn mới (XF-01 bước 2, 4, 5, 6, 11, 12).

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Quản trị viên | Thêm khách sạn ở tab 1 của M02-F01, nhập thông tin, giờ chuẩn, ngày hệ thống bắt đầu (điền sẵn ngày hôm nay UTC+7, không lớn hơn hôm nay cộng một ngày) và (tuỳ chọn) tham số vận hành | Có `Hotel`, có mức thuế phí mặc định, có kho "Kho chính" (BR-M02-169), EV-18 đồng bộ cho MOD-11 tạo `TimeSystem`; thiếu ngày bắt đầu thì không tạo |
| 2 | Hệ thống | Sau khi lưu khách sạn mới, giữ hộp thoại mở và chuyển sang chế độ sửa (OQ-M02-021 đã đóng theo D89) | Các tab 2 đến 7 hết bị khoá |
| 3 | Quản trị viên | Tạo ít nhất một khu vực loại `Hotel` (M02-F02), rồi tầng theo từng khu vực (M02-F03), loại phòng (M02-F04) | Đủ điều kiện tạo phòng |
| 4 | Quản trị viên | Tạo phòng (M02-F05): từng phòng, theo dải hoặc nhập từ file (LF-M02-06) | Phòng hiện trên sơ đồ phòng; thiếu khu vực loại `Hotel` thì không tạo được phòng |
| 5 | Quản trị viên | Tạo loại dịch vụ (M02-F09) và dịch vụ (M02-F10): ít nhất một loại `Revenue` có `RequireRoom` với các dịch vụ tiền phòng; một loại `Payment` với `PaymentKind` Payment và dịch vụ Tiền mặt (`IsCash`) cùng Chuyển khoản; loại `PaymentKind` Deposit với dịch vụ Đặt cọc; loại `PaymentKind` Refund với dịch vụ Hoàn tiền; tuỳ chọn loại `PaymentKind` Receivable với dịch vụ Ghi công nợ đối tác; dịch vụ thanh toán không nhập giá và đơn vị tính (BR-M02-154) | Có thể thanh toán, đặt cọc, hoàn tiền ở MOD-08; thiếu Đặt cọc hoặc Hoàn tiền thì số dư âm lúc Check-out không có đường về 0; dịch vụ không tiền mặt có ô Bắt buộc mã tham chiếu thanh toán tick sẵn (BR-M02-143) |
| 6 | Quản trị viên | Gán dịch vụ cho `ROOM_DAY` (bắt buộc); tuỳ chọn `ROOM_HOUR`, `EAL_IN`, `EAL_OUT`, `CANCEL_FEE`, `COMPENSATION` (M02-F12); mỗi dịch vụ chỉ gán cho một mã (BR-M02-147); mọi dịch vụ gán PHẢI thuộc loại `Revenue` có `RequireRoom` true và có `BillType` 0; dịch vụ gán `CANCEL_FEE` và `COMPENSATION` PHẢI có `IsNET` true | Tính được tiền phòng của biến thể đã gán; thiếu mã nào thì chặn biến thể tương ứng, không chặn biến thể khác |
| 7 | Quản trị viên | Tuỳ chọn tạo thêm kho ngoài Kho chính (M02-F16); tạo sản phẩm và liên kết với dịch vụ (M02-F11) nếu khách sạn bán hàng hoá; dịch vụ gắn sản phẩm chọn kho xuất ở M02-F10 (BR-M02-166) | Không bắt buộc nếu khách sạn không bán hàng hoá vật lý; dịch vụ để trống kho xuất thì xuất từ Kho chính |
| 8 | Quản trị viên | Tuỳ chọn, làm trước bước 3 khi khách sạn mới dùng lại danh mục của khách sạn khác: Sao chép danh mục từ khách sạn khác (M02-F15) | Bảng kết quả từng dòng (đã sao, bỏ qua, lỗi); khách sạn đã có giao dịch thì chặn cả lệnh |
| 9 | Quản trị viên | Tuỳ chọn, làm lúc nào cũng được: Kiểm tra sẵn sàng khách sạn (M02-F14) | Danh sách điều kiện cấu hình còn thiếu và lời nhắc điều kiện của module khác; không chặn thao tác nào |

Luồng LF-M02-06: Tạo phòng theo dải hoặc nhập phòng từ file.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Quản trị viên | Bấm Tạo theo dải hoặc Nhập từ file ở tab Phòng | Khách sạn chưa có khu vực loại `Hotel` đang Sử dụng thì hiện thông báo của BR-M02-034 và không mở hộp thoại |
| 2 | Quản trị viên | Chọn khu vực, tầng, loại phòng; nhập tiền tố, số bắt đầu, số lượng, bước nhảy, số chữ số (hoặc chọn file) | Biểu tượng hợp lệ báo đủ hoặc thiếu; nút Xem trước khoá khi form chưa hợp lệ (BR-M02-100, BR-M02-102) |
| 3 | Quản trị viên | Bấm Xem trước | Hệ thống dựng bảng từng mã: Hợp lệ, Bỏ qua (mã đã tồn tại) hoặc Chặn; không ghi gì; bảng phân trang 100 dòng (BR-M02-101) |
| 4 | Hệ thống | Có dòng Chặn (khu vực, tầng hoặc loại phòng không hợp lệ) | Nút Tạo khoá; nêu từng lý do; không tạo phòng nào |
| 5 | Quản trị viên | Bấm Tạo khi không có dòng Chặn | Hệ thống ghi các phòng Hợp lệ theo lô (mỗi lô tối đa CF-10 phòng, lô con CF-11, mỗi phòng một giao dịch riêng), kèm `HotelId`, `HousekeepingStatus` 0, `Status` true, `Order` tự tăng và cột kiểm toán (BR-M02-035, BR-M02-100); core ghi nhật ký (BR-M02-004) |
| 6 | Hệ thống | Sau khi ghi | Hiện bảng kết quả từng mã, phân trang 100 dòng (Đã tạo, Bỏ qua kèm lý do, Lỗi kèm lý do khi một phòng vỡ ràng buộc giữa chừng) và nạp lại danh sách phòng; một phòng lỗi ghi không hoàn lại phòng khác |
| 7 | Quản trị viên | Bấm Đóng ở bước 3 | Không ghi gì |

Luồng LF-M02-07: Thao tác hàng loạt trên các phòng đã chọn (lô của DC-13, dòng là phòng).

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Quản trị viên | Chọn các phòng ở danh sách (hộp chọn từng dòng hoặc Chọn tất cả theo bộ lọc) rồi chọn một trong bốn thao tác: Đổi loại phòng, Gán ghi chú nâng cao, Khoá phòng, Ngừng sử dụng | Số phòng chọn lớn hơn CF-10 thì hệ thống tự chia thành nhiều lô tối đa CF-10 phòng, không chặn (BR-M02-099) |
| 2 | Quản trị viên | Nhập tham số của thao tác: loại phòng mới; ghi chú nâng cao; loại khoá, lý do, ngày bắt đầu, ngày cuối khoá dự kiến; Ngừng sử dụng không có tham số | Hợp lệ theo quy tắc của từng chức năng |
| 3 | Hệ thống | Xem trước: chạy GATE-08 một lần cho tập phòng với ba thao tác có cổng (BR-M02-104) | Bảng từng phòng: Hợp lệ, Cảnh báo (gộp theo đơn nêu mã đơn và ngày), Chặn kèm thông điệp của bên đăng ký; không ghi gì |
| 4 | Quản trị viên | Xác nhận một lần | Cảnh báo mềm tính là đã xác nhận cho cả lần chạy; dòng Chặn không chạy nhưng được ghi vào lô với kết quả Lỗi kèm mã vướng của GATE-08 (BR-M02-104); hệ thống tạo `BatchOperation` (SM-09 từ Chờ xác nhận sang Đang chạy) mang `RequestId` và `ExpectedDate` |
| 5 | Hệ thống | Chạy tuần tự theo mã phòng tăng dần, trong từng lô, theo lô con CF-11 phòng; mỗi phòng một giao dịch riêng (BR-M02-103) | Từng phòng: Đã xử lý, Bỏ qua (kèm lý do) hoặc Lỗi (kèm mã `ERR-STATE`, `ERR-ROOM` hoặc `ERR-BUSY`); dòng `ERR-BUSY` không dừng lô (BR-M02-161); một dòng Lỗi không hoàn lại dòng khác |
| 6 | Hệ thống | Kết thúc | Bảng kết quả từng phòng; Thử lại chỉ chạy các dòng Lỗi trong cùng `BatchOperation`; ngày hệ thống lệch `ExpectedDate` giữa chừng thì lô Dừng do `ERR-DAY` và tiếp tục sau khi người dùng xác nhận ngày mới; phát EV-26 mỗi lần lô sang Hoàn tất, Hoàn tất có lỗi hoặc Dừng do `ERR-DAY`, kể cả sau Thử lại |

