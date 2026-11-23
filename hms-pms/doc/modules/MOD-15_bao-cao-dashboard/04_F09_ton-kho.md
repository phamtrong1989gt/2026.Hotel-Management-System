---
part_of: MOD-15
file: 04_F09_ton-kho.md
kind: function
function: M15-F09
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F09.md]
---
### M15-F09 Tồn kho

#### Mục đích
Cho quản lý kho xem tồn kho của các sản phẩm có bật kho: tồn đầu kỳ, nhập, xuất, điều chỉnh và tồn cuối kỳ, kèm cảnh báo tồn âm, dưới mức tối thiểu hoặc vượt mức tối đa. Tồn là số tính ra từ biến động kho, không phải số lưu.

#### Tác nhân và tiền điều kiện
Quản lý kho. Phạm vi `per_hotel`: người dùng chọn khách sạn trong bộ lọc và đổi được (D21). Tiền điều kiện: người dùng đã đăng nhập qua core; khách sạn thuộc tập được gán nếu core đã cấu hình (INV-05); khách sạn đã có ngày hệ thống (BR-M15-006).

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M15-F09-VIEW | Ô chọn Khách sạn; ô chọn Từ ngày và Đến ngày; ô Tìm kiếm; hộp chọn Chỉ hiện sản phẩm có cảnh báo; nút Xem; bảng kết quả; phân trang | Chọn bộ lọc, chạy và xem báo cáo tồn kho | Luôn hiện, chỉ đọc. Nút Xem khoá khi chưa chọn khách sạn, khi khách sạn chưa có ngày hệ thống hoặc khi đang chạy (bộ lọc sai thì báo lỗi dưới ô khi bấm Xem, BR-M15-006) |
| M15-F09-VIEW_DETAIL | Con số Tồn cuối kỳ của một dòng sản phẩm | Mở hộp thoại danh sách biến động kho của sản phẩm trong khoảng đã chọn | Khoá khi sản phẩm không có biến động nào trong khoảng |
| M15-F09-EXPORT | Nút Xuất | Xuất bảng đang xem ra tệp Excel (LF-M15-02) | Khoá khi báo cáo chưa chạy hoặc đang lỗi |
| M15-F09-PRINT | Nút In | In bảng đang xem (LF-M15-02) | Khoá khi báo cáo chưa chạy hoặc đang lỗi |
| - | Nút Đặt lại bộ lọc | Đưa các ô lọc về giá trị mặc định, giữ nguyên khách sạn đang chọn | Luôn hiện |
| - | Nút Đóng của hộp thoại chi tiết | Đóng hộp thoại, không đổi gì | Chỉ hiện trong hộp thoại chi tiết |

#### Trường dữ liệu

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `HotelId` (ô Khách sạn) | int | có | khách sạn thuộc tập xem được | khách sạn dùng gần nhất trong phiên | BR-M15-001, BR-M15-002, BR-M15-003 |
| `FromDate` (Từ ngày) | date | có | không lớn hơn `ToDate`; khoảng tối đa 366 ngày | ngày đầu của tháng chứa D | BR-M15-006, BR-M15-007, BR-M15-073 |
| `ToDate` (Đến ngày) | date | có | không lớn hơn D | D | BR-M15-006, BR-M15-073 |
| `WarehouseIds` (Kho) | danh sách `Warehouse.Id`, chọn nhiều | không | kho của khách sạn đang chọn đọc qua VW-07, gồm cả kho Ngừng sử dụng kèm nhãn "Ngừng sử dụng"; tối đa 100 kho; đổi khách sạn thì về trống | rỗng, nghĩa là mọi kho | BR-M15-001, BR-M15-015, BR-M15-074 |
| `Keyword` (Tìm kiếm) | nvarchar | không | từ 2 đến 100 ký tự khi có nhập; khớp một phần mã hoặc tên sản phẩm; không phân biệt hoa thường | trống | BR-M15-073 |
| `WarningOnly` (Chỉ hiện sản phẩm có cảnh báo) | bit | có | true hoặc false | false | BR-M15-073, BR-M15-076 |
| Mã sản phẩm, Tên sản phẩm, Đơn vị tính | chuỗi, chỉ hiển thị | không | `Product.Code`; `Product.Name`; `Unit.Name` của `Product.UnitId` | tính khi nạp | BR-M15-075, BR-M15-077 |
| Kho | chuỗi, chỉ hiển thị | không | chỉ có khi ô Kho có chọn: `Warehouse.Name` theo `WarehouseId` của dòng (VW-07); ô Kho trống thì không có cột này và tồn là tổng các kho | tính khi nạp | BR-M15-074 |
| Tồn đầu kỳ | decimal ba chữ số thập phân, chỉ hiển thị | không | tồn tính ra của VW-13 tại ngày tra liền trước `FromDate` | tính khi nạp | BR-M15-074 |
| Nhập | decimal ba chữ số thập phân, chỉ hiển thị | không | tổng `Quantity` loại Import (0) có `Date` trong kỳ | tính khi nạp | BR-M15-074 |
| Xuất | decimal ba chữ số thập phân, chỉ hiển thị | không | tổng `Quantity` loại Export (1) có `Date` trong kỳ, số dương | tính khi nạp | BR-M15-074 |
| Điều chỉnh | decimal ba chữ số thập phân, chỉ hiển thị | không | tổng `Quantity` có dấu loại Adjustment (2) có `Date` trong kỳ | tính khi nạp | BR-M15-074 |
| Tồn cuối kỳ | decimal ba chữ số thập phân, chỉ hiển thị | không | tồn tính ra của VW-13 tại ngày tra `ToDate` | tính khi nạp | BR-M15-074 |
| Tồn tối thiểu, Tồn tối đa | decimal, chỉ hiển thị | không | `Product.MinimumInventory`, `Product.MaximumInventory`; "-" khi không có giá trị | tính khi nạp | BR-M15-076 |
| Cảnh báo | chuỗi, chỉ hiển thị | không | Tình trạng của VW-13 tại ngày tra `ToDate`, tính trên tồn của tập kho mà dòng hiện (ô Kho trống: cộng mọi kho; ô Kho có chọn: kho của dòng; ngưỡng là của sản phẩm): "Đã tắt theo dõi", "Tồn âm", "Dưới tối thiểu", "Vượt tối đa"; trống khi Tình trạng là Bình thường | tính khi nạp | BR-M15-076 |
| Chi tiết: Ngày, Loại, Kho, Số lượng, Ghi chú, Giao dịch liên kết, Người ghi, Thời điểm ghi | chỉ hiển thị | không | `Date`; Nhập, Xuất hoặc Điều chỉnh theo `Type`; tên kho theo `WarehouseId` (VW-07); `Quantity`; `Note`; mã giao dịch của dòng chi tiết bán hàng nếu có; `CreatedUser`; `CreatedDate` | tính khi nạp | BR-M15-078 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M15-001, BR-M15-002, BR-M15-003, BR-M15-004, BR-M15-005, BR-M15-006, BR-M15-007, BR-M15-008, BR-M15-009, BR-M15-010, BR-M15-011, BR-M15-012, BR-M15-013, BR-M15-014, BR-M15-015, BR-M15-016.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M15-073 | PHẢI | Mặc định `Từ ngày` là ngày đầu của tháng chứa D và `Đến ngày` là D, nên Tồn cuối kỳ mặc định là tồn hiện tại. `Đến ngày` KHÔNG lớn hơn D vì mỗi dòng biến động kho mang đúng ngày hệ thống lúc ghi, không có dòng nào đề ngày tương lai (INV-20); lớn hơn D thì báo "Tồn kho chỉ tính tới ngày hệ thống." và không chạy. Ô Tìm kiếm có từ 2 ký tự trở lên (ít hơn thì báo "Từ khoá tối thiểu 2 ký tự" và không chạy, cùng quy tắc với M15-F06) và khớp một phần mã hoặc tên sản phẩm của danh sách sản phẩm đọc từ VW-07; việc lọc làm ở máy chủ, không truyền từ khoá cho VW-13. Hộp Chỉ hiện sản phẩm có cảnh báo giữ các dòng có cột Cảnh báo khác trống. | `M18_BaoCaoDashboard.md` báo cáo 10 (thời gian thực); INV-20; DC-01 |
| BR-M15-074 | PHẢI | Tồn của một sản phẩm tại hết ngày X là số tính ra do VW-13 trả theo ngày tra X (bằng tổng `Quantity` loại Import (0) cộng tổng `Quantity` loại Adjustment (2, có dấu) trừ tổng `Quantity` loại Export (1, lưu số dương) của các biến động có `Date` không sau X, INV-09); MOD-15 KHÔNG tự cộng lại tồn từ dòng thô và không có bảng tồn riêng. Tồn đầu kỳ là tồn VW-13 tại ngày tra liền trước `Từ ngày`; Tồn cuối kỳ là tồn VW-13 tại ngày tra `Đến ngày`. Nhập, Xuất, Điều chỉnh là các tổng tương ứng theo kỳ của biến động có `Date` trong kỳ (Nhập loại 0, Xuất loại 1 số dương, Điều chỉnh loại 2 có dấu), đọc từ VW-13 dạng tổng Nhập, Xuất, Điều chỉnh theo (sản phẩm, loại biến động) (hợp đồng 0.4.43, D91; tên tham số và cột theo hợp đồng 0.4.44): tham số `FromDate` và `ToDate` bằng `Từ ngày` và `Đến ngày` của báo cáo (hai đầu tính cả, `ToDate` không nhỏ hơn `FromDate`, tối đa 366 ngày, đã kiểm ở BR-M15-006 và BR-M15-007), không nêu danh sách `ProductId` (nghĩa là mọi sản phẩm của khách sạn; danh sách tuỳ chọn tối đa 100 mã); mỗi dòng kết quả là (`ProductId`, `Type`, `TotalQuantity`, `MovementCount`) cho mỗi (sản phẩm, loại biến động) có ít nhất một dòng kho trong khoảng, `TotalQuantity` của Nhập (Import, 0) và Xuất (Export, 1) là số dương còn của Điều chỉnh (Adjustment, 2) là tổng có dấu, loại không có dòng kho thì không có dòng và đọc là 0; đây là một truy vấn logic không phân trang (tối đa ba dòng cho mỗi sản phẩm) và KHÔNG trả tồn, nên Tồn đầu kỳ, Tồn cuối kỳ và Tình trạng vẫn đọc ở dạng ngày tra `AsOfDate`; MOD-15 cộng dồn vào từng sản phẩm, KHÔNG đọc từng dòng biến động của kỳ (kỳ 366 ngày của khách sạn 300 phòng có hàng chục nghìn dòng Export, mỗi lần bán minibar một dòng); MOD-15 chỉ kiểm công thức tồn bên dưới, không tự cộng lại từ dòng thô. Tồn cuối kỳ PHẢI bằng Tồn đầu kỳ cộng Nhập cộng Điều chỉnh trừ Xuất, sai thì báo lỗi theo BR-M15-011. Nhập gồm cả dòng Import tự sinh khi huỷ giao dịch hoặc điều chỉnh số lượng âm (GAP-18). Ô Kho (hợp đồng 0.4.46, D93, VW-13): ô trống thì đọc tồn cộng các kho và dạng tổng không có chiều kho, mỗi sản phẩm một dòng như trước; ô có chọn từ một đến 100 kho thì truyền danh sách `WarehouseId` cho VW-13 (dạng tồn theo từng kho và dạng tổng có chiều kho), mỗi (kho, sản phẩm) có ít nhất một dòng `StockMovement` đến `Đến ngày` một dòng kèm cột Kho (kho đã chọn mà sản phẩm chưa có dòng nào thì không hiện dòng 0, BR-M15-075; hợp đồng 0.4.47), công thức Tồn cuối kỳ bằng Tồn đầu kỳ cộng Nhập cộng Điều chỉnh trừ Xuất áp cho từng dòng kho; dòng Export của kho nguồn và dòng Import của kho đích của phiếu chuyển kho (`StockMovement.TransferId`) tính vào Xuất và Nhập của từng kho, nên ở dạng mọi kho Nhập và Xuất cùng tăng đúng số chuyển và Tồn cuối kỳ không đổi; MOD-15 không dùng tham số tuỳ chọn tách dòng chuyển kho của VW-13 (hợp đồng 0.4.47), nên hiện đúng sổ biến động (OQ-M15-057 đã đóng). | `M18_BaoCaoDashboard.md` báo cáo 10 (tồn hiện tại là tổng `Quantity` theo sản phẩm); INV-09; GAP-09; GAP-18; XF-18 bước 3; VW-13; M4-20 |
| BR-M15-075 | PHẢI | Báo cáo gồm sản phẩm của khách sạn (`HotelId`, đọc `Product` qua VW-07) thuộc một trong hai nhóm: có `UseWarehouse` true; hoặc có `UseWarehouse` false nhưng Tồn cuối kỳ khác 0 hoặc có biến động trong kỳ (cờ tắt không hồi tố, dòng kho cũ giữ nguyên, GAP-18). Sản phẩm đã Ngừng sử dụng vẫn hiện khi Tồn cuối kỳ khác 0 hoặc có biến động trong kỳ, vì kho vẫn phải đối chiếu được. Sản phẩm không thuộc hai nhóm không có dòng. Thứ tự dòng: `Product.Code` tăng dần, rồi `Warehouse.Code` tăng dần khi ô Kho có chọn. Khi ô Kho có chọn, báo cáo chỉ liệt kê cặp (kho, sản phẩm) có ít nhất một dòng `StockMovement` đến `Đến ngày`, cùng quy tắc của MOD-12 ở dạng tồn theo từng kho (hợp đồng 0.4.47): kho đã chọn mà sản phẩm chưa có dòng nào ở đó thì không hiện dòng 0, vì Tồn đầu kỳ và Tồn cuối kỳ của dòng đó vô nghĩa; ô Kho trống thì sản phẩm thuộc hai nhóm trên luôn có một dòng. | `M18_BaoCaoDashboard.md` báo cáo 10; VW-07; VW-13; XF-18 bước 1; GAP-18 |
| BR-M15-076 | PHẢI | Cột Cảnh báo lấy Tình trạng mà VW-13 trả cho sản phẩm tại ngày tra `Đến ngày` (hợp đồng 0.4.40: VW-13 tính tồn tại một ngày tra kèm Tình trạng của sản phẩm tại ngày đó và lọc được theo Tình trạng, nên hộp Chỉ hiện sản phẩm có cảnh báo lọc ở máy chủ theo Tình trạng khác Bình thường); quy tắc xác định Tình trạng là của MOD-12 và chỉ có một nơi tính là VW-13, MOD-15 KHÔNG tự so tồn với `MinimumInventory` hay `MaximumInventory`. Năm giá trị theo thứ tự xét của MOD-12: "Đã tắt theo dõi" khi `UseWarehouse` false; "Tồn âm" khi tồn nhỏ hơn 0 (bán không bị chặn khi thiếu tồn, GAP-09); "Dưới tối thiểu" khi `MinimumInventory` có giá trị và tồn nhỏ hơn nó; "Vượt tối đa" khi `MaximumInventory` có giá trị và tồn lớn hơn nó; "Bình thường" hiển thị trống. Cột Tồn tối thiểu và Tồn tối đa chỉ để xem (`Product` qua VW-07). Hộp Chỉ hiện sản phẩm có cảnh báo giữ các dòng có Tình trạng khác Bình thường. MOD-15 chỉ hiển thị cảnh báo, KHÔNG phát sự kiện và KHÔNG gửi thông báo (EV-13 do MOD-12 phát). Từ hợp đồng 0.4.47, Tình trạng luôn tính trên đúng tập kho mà dòng đang hiện, cùng cách tính của MOD-12: ô Kho trống thì dòng của sản phẩm tính trên tồn cộng mọi kho (VW-13 dạng tổng); ô Kho có chọn thì mỗi dòng (kho, sản phẩm) tính trên tồn của kho đó (VW-13 dạng tồn theo từng kho), còn `MinimumInventory` và `MaximumInventory` luôn là ngưỡng của sản phẩm, không theo kho (INV-09), nên cùng một sản phẩm có thể "Dưới tối thiểu" ở một kho và Bình thường ở kho khác; khi ô Kho có chọn, bảng có chú thích "Ngưỡng tồn tối thiểu và tối đa là của sản phẩm, không theo kho." (OQ-M15-057 đã đóng). | GAP-09; GAP-18; EV-13; XF-18 bước 4; VW-13; M4-20 |
| BR-M15-077 | PHẢI | Đơn vị tính là `Unit.Name` của `Product.UnitId`, đọc qua VW-10 theo `Id` nên đơn vị đã Ngừng sử dụng vẫn hiện đúng tên (BR-M15-015). Số lượng hiển thị tối đa ba chữ số thập phân. Báo cáo KHÔNG có hàng Tổng vì sản phẩm khác đơn vị không cộng được. Báo cáo không hiển thị giá vốn hay giá trị tồn (giá vốn và đa kho là điểm mở rộng EP-07). | VW-10; EP-07; `M18_BaoCaoDashboard.md` báo cáo 10 |
| BR-M15-078 | PHẢI | Hộp thoại chi tiết của một sản phẩm liệt kê các dòng biến động kho của sản phẩm có `Date` trong khoảng đã chọn (và thuộc các kho của ô Kho khi có chọn), sắp theo `Date` rồi `Id` tăng dần, phân trang. Cột Giao dịch liên kết là mã giao dịch chứa dòng chi tiết bán hàng mà dòng Export hoặc Import tự sinh liên kết tới; dòng nhập tay hoặc điều chỉnh kiểm kê để "-". Với mỗi trang chi tiết (tối đa 100 dòng) MOD-15 lấy các mã dòng chi tiết bán hàng (`ReferenceTransactionItemId`) của trang rồi đọc VW-05 lọc theo danh sách tối đa 100 mã dòng chi tiết (điểm (d) của VW-05, truyền `ReadMark` của lần Xem) để lấy mã giao dịch chứa dòng đó, không gọi cho từng dòng. Yêu cầu chi tiết chạy qua LF-M15-03 và máy chủ đối chiếu `HotelId` (BR-M15-003). Các cột của VW-13 mà MOD-15 dùng ghi ở mục 5. Cột Ghi chú là văn bản tự do của nhân viên, việc hiện, xuất và in cột này chờ pháp chế [CẦN XÁC NHẬN: OQ-M15-043]. | VW-13; INV-20; XF-18 |

#### Luồng
Áp dụng LF-M15-01, LF-M15-02, LF-M15-03. Các bước tính riêng của chức năng:

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Hệ thống | Đọc `Product` của khách sạn qua VW-07 lấy sản phẩm bật kho; đọc VW-10 lấy tên đơn vị tính | Danh sách sản phẩm cần xét (BR-M15-075, BR-M15-077) |
| 2 | Hệ thống | Đọc VW-13 lấy tồn tính ra tại hai ngày tra (ngày liền trước `Từ ngày` và `Đến ngày`), Tình trạng tại `Đến ngày` (ô Kho trống: dạng tổng, tồn cộng mọi kho; ô Kho có chọn: dạng tồn theo từng kho với danh sách `WarehouseId` của ô Kho, mỗi (kho, sản phẩm) mang tồn và Tình trạng của chính kho đó) cùng dạng tổng Nhập, Xuất, Điều chỉnh theo (sản phẩm, loại biến động) với `FromDate`, `ToDate` của kỳ (một truy vấn logic không phân trang) | Tồn đầu kỳ, Tồn cuối kỳ, Tình trạng và ba tổng theo kỳ của từng sản phẩm (BR-M15-074, BR-M15-076) |
| 3 | Hệ thống | Gán Nhập, Xuất, Điều chỉnh theo kỳ cho từng sản phẩm từ `TotalQuantity` của dòng (`ProductId`, `Type`) của dạng tổng VW-13 (loại không có dòng thì bằng 0); kiểm Tồn cuối kỳ bằng Tồn đầu kỳ cộng Nhập cộng Điều chỉnh trừ Xuất; gán Cảnh báo từ Tình trạng của VW-13 | Bảng kết quả; sai công thức: lỗi theo BR-M15-011 (BR-M15-074, BR-M15-076) |
| 4 | Hệ thống | Áp ô Tìm kiếm và hộp Chỉ hiện sản phẩm có cảnh báo; sắp theo mã | Bảng hiển thị (BR-M15-073, BR-M15-075) |
| 5 | Hệ thống (hộp thoại chi tiết) | Đọc VW-13 danh sách biến động của sản phẩm theo trang; với mỗi trang lấy `ReferenceTransactionItemId` của các dòng rồi đọc VW-05 lọc theo danh sách tối đa 100 mã dòng chi tiết, cùng `ReadMark` của lần Xem | Cột Giao dịch liên kết (BR-M15-078) |

#### Hậu điều kiện
Không dữ liệu nào đổi; không có bảng tồn nào được lưu hay sửa. Người dùng thấy bảng tồn kho của đúng khách sạn đã chọn, kèm "Số liệu lúc" và ngày hệ thống. Xuất và In sinh nhật ký thao tác của core (BR-M15-013).

#### Nghiệm thu
AC-M15-001, AC-M15-002, AC-M15-003, AC-M15-004, AC-M15-005, AC-M15-006, AC-M15-007, AC-M15-008, AC-M15-009, AC-M15-010, AC-M15-011, AC-M15-014, AC-M15-015, AC-M15-017, AC-M15-018, AC-M15-019, AC-M15-020, AC-M15-075, AC-M15-076, AC-M15-077, AC-M15-078, AC-M15-079, AC-M15-080, AC-M15-092, AC-M15-093, AC-M15-094, AC-M15-103, AC-M15-228, AC-M15-235, AC-M15-242, AC-M15-249.

#### Nguồn
`M18_BaoCaoDashboard.md` mục 1 báo cáo 10 (Stock Report: `StockMovement`, tồn hiện tại là tổng `Quantity` theo sản phẩm, công thức chốt ở tài liệu kho; cho quản lý kho, thời gian thực); `DB_CoSoDuLieu.md__3.md` mục B.6 (`StockMovement`: `Type` 0 Import, 1 Export, 2 Adjustment, `Quantity`, `Date`, `ReferenceTransactionItemId`); INV-09, INV-20; GAP-09, GAP-18; VW-13. Bản cũ chưa có báo cáo này. Bản 0.4.0: tồn và Tình trạng đọc từ VW-13, ba tổng Nhập, Xuất, Điều chỉnh theo kỳ (phiếu dòng M4-20) đọc từ VW-13 dạng tổng của hợp đồng 0.4.43 (D91).

