---
part_of: MOD-02
file: 04_F11_san-pham-va-lien-ket-voi-dich-vu.md
kind: function
function: M02-F11
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F11.md]
---
### M02-F11 Sản phẩm và liên kết với dịch vụ

#### Mục đích
Quản lý hàng hoá bán kèm của khách sạn (ví dụ bia, nước ngọt trong Minibar) và gắn mỗi sản phẩm vào một hoặc nhiều dịch vụ `BillType` 1 (BillItems) qua bảng nối `ProductsService`. Sản phẩm mang cờ dùng kho để MOD-12 biết sản phẩm nào cần theo dõi tồn.

#### Tác nhân và tiền điều kiện
Quản lý kho. Phạm vi `per_hotel`. Tiền điều kiện: khách sạn đang mở đã có `Id` (tab 7 hết khoá); để liên kết, khách sạn phải có ít nhất một dịch vụ `BillType` 1 đang Sử dụng. Sản phẩm là cấu hình độc lập với cây khu vực, tầng, loại phòng. Khách sạn không bán hàng hoá vật lý thì bỏ qua chức năng này.

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M02-F11-VIEW | Ô tìm nhanh; bộ lọc Trạng thái; phân trang; tiêu đề cột | Xem danh sách sản phẩm của khách sạn đang mở; cột: `Code`, `Name`, tên các dịch vụ liên kết, `UnitId`, `MinimumInventory`, `MaximumInventory`, `ImportPrice`, `Price`, `UseWarehouse`, `Status` | Luôn hiện |
| M02-F11-ADD | Nút Thêm mới; nút Lưu khi thêm | Mở hộp thoại thêm sản phẩm; ô nhiều lựa chọn Dịch vụ liên kết (`ServiceIds`) chỉ liệt kê dịch vụ `BillType` 1 | Lưu khoá khi form chưa hợp lệ hoặc đang xử lý |
| M02-F11-EDIT | Nút Sửa trên dòng; nút Lưu khi sửa; công tắc Trạng thái | Sửa sản phẩm trừ `Price`, `ImportPrice`, `UseWarehouse` (ba trường này chỉ đổi bằng M02-F11-EDIT_PRICING); thêm hoặc bớt dịch vụ liên kết; đổi trạng thái | Lưu khoá khi form chưa hợp lệ hoặc đang xử lý |
| M02-F11-EDIT_PRICING | Nút Đổi giá, giá nhập và cờ kho trên dòng sản phẩm | Mở hộp thoại nhỏ để đổi `Price`, `ImportPrice`, `UseWarehouse` (bảng Luồng đổi giá sản phẩm); hành động nhạy cảm cần mã quyền riêng | Chỉ hiện khi sản phẩm đã có `Id`; khoá khi đang xử lý |
| M02-F11-DELETE | Nút Xoá trong hộp thoại sửa | Xoá sản phẩm chưa được tham chiếu | Chỉ hiện khi sửa; khoá khi đang xử lý; chặn theo BR-M02-010 và BR-M02-076 |
| - | Nút Đóng | Đóng hộp thoại không lưu | Luôn hiện trong hộp thoại |
| - | Biểu tượng hợp lệ | Báo đã nhập đủ hoặc chưa đủ thông tin | Luôn hiện trong hộp thoại |

#### Trường dữ liệu

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `Id` | int, tự tăng | có | - | tự sinh | Không nhập |
| `HotelId` | int | có | khách sạn đang mở | khách sạn đang mở | BR-M02-002 |
| `Code` | nvarchar | có | tối đa 50 ký tự | - | BR-M02-005, BR-M02-007, BR-M02-008 |
| `Name` | nvarchar | có | tối đa 200 ký tự | - | BR-M02-006, BR-M02-007, BR-M02-008 |
| `UnitId` | int, tham chiếu `Unit` của MOD-01 | có | chỉ đơn vị tính đang Sử dụng (VW-10); khoá khi sản phẩm còn `StockMovement` hoặc `TransactionItem` (BR-M02-157) | - | BR-M02-072, BR-M02-157 |
| `Price` | decimal(15,2) | có | giá bán, số nguyên đồng từ 0 đến 9,999,999,999,999 (0 được phép cho hàng tặng) | - | BR-M02-072, BR-M02-111, BR-M02-151 |
| `ImportPrice` | decimal(15,2) | có | giá nhập tham khảo, số nguyên đồng từ 0 đến 9,999,999,999,999 | - | BR-M02-072, BR-M02-111, BR-M02-151 |
| `MinimumInventory` | decimal(10,2) | không | ngưỡng cảnh báo tồn tối thiểu, từ 0, tối đa 2 chữ số thập phân, không lớn hơn `MaximumInventory` khi có cả hai | trống | BR-M02-072, BR-M02-151 |
| `MaximumInventory` | decimal(10,2) | không | ngưỡng tồn tối đa, từ 0, tối đa 2 chữ số thập phân, không nhỏ hơn `MinimumInventory` khi có cả hai | trống | BR-M02-072, BR-M02-151 |
| `UseWarehouse` | bit | có | chọn Có (true) hoặc Không (false), KHÔNG điền sẵn (D92); true nghĩa là MOD-12 theo dõi tồn kho của sản phẩm; thêm mới theo GAP-18 | không có, phải chọn khi thêm | BR-M02-074, BR-M02-111, BR-M02-112, BR-M02-164 |
| `ServiceIds` | danh sách int, ghi vào `ProductsService` | có | ít nhất một dịch vụ `BillType` 1, đang Sử dụng, cùng khách sạn | - | BR-M02-073, BR-M02-077 |
| `Status` | bit | có | true hoặc false; cột thêm mới: [LỆCH: OQ-M02-001] | true | BR-M02-009, BR-M02-075 |
| `CreatedDate` | datetime2 | có | - | thời điểm tạo | BR-M02-013 |
| `CreatedUser` | int, mã người dùng của core | có | - | người dùng đang đăng nhập | BR-M02-013 |
| `UpdatedDate` | datetime2 | không | - | trống | BR-M02-013 |
| `UpdatedUser` | int, mã người dùng của core | không | - | trống | BR-M02-013 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M02-001, BR-M02-002, BR-M02-003, BR-M02-004, BR-M02-005, BR-M02-006, BR-M02-007, BR-M02-008, BR-M02-009, BR-M02-010, BR-M02-011, BR-M02-012, BR-M02-013, BR-M02-151, BR-M02-152.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M02-072 | PHẢI | `UnitId`, `Price`, `ImportPrice` là bắt buộc; `MinimumInventory`, `MaximumInventory` không bắt buộc. `Price` và `ImportPrice` là số nguyên đồng từ 0 đến 9,999,999,999,999 (khớp quy ước số tiền đồng của DC-11); số lẻ, số âm hoặc vượt trần bị từ chối "Giá phải là số nguyên đồng từ 0 đến 9,999,999,999,999" (BR-M02-151); `Price` 0 được phép (hàng tặng). `MinimumInventory` và `MaximumInventory` là số từ 0, tối đa 2 chữ số thập phân; khi có cả hai thì `MaximumInventory` không nhỏ hơn `MinimumInventory`, vi phạm thì từ chối "Tồn tối đa không được nhỏ hơn tồn tối thiểu" (OQ-M02-020 đã đóng theo D89). | `02_DanhMuc/01_Hotel.md` mục 3.5; `DB_CoSoDuLieu.md` Phần B.1 (`Product`); D89 |
| BR-M02-073 | PHẢI | Sản phẩm PHẢI liên kết với ít nhất một dịch vụ khi lưu; chỉ dịch vụ `BillType` 1 (BillItems), `Status` true và cùng khách sạn được chọn. Thiếu liên kết thì từ chối "Chọn ít nhất một dịch vụ cho sản phẩm". Mỗi liên kết là một dòng `ProductsService`. | `02_DanhMuc/01_Hotel.md` mục 3.5 (BP-03c); M9 mục 2 dòng 5; INV-16 |
| BR-M02-074 | PHẢI | `UseWarehouse` là bắt buộc và KHÔNG có giá trị điền sẵn (D92, BR-M02-164): cờ trừ kho nằm ở `Product`, `Service` chỉ chọn sản phẩm (GAP-18). `UseWarehouse` true thì MOD-12 ghi dòng kho khi bán và cho nhập kho thủ công; false thì sản phẩm bán được nhưng không có dòng kho. Điểm mở OQ-M02-015 về giá trị mặc định đã đóng: hợp đồng 0.4.46 chốt không điền sẵn, phải chọn rõ. | GAP-18; D92; `07_VanHanhHeThong/02_Kho.md` mục 1 và 3 |
| BR-M02-075 | PHẢI | Sản phẩm có cột `Status` (thêm mới, mặc định true) [LỆCH: OQ-M02-001]. Sản phẩm Ngừng sử dụng bị ẩn khỏi danh sách chọn khi ghi giao dịch bán mới và vẫn hiển thị đúng ở giao dịch và kho đã ghi. Tắt `Status` là cách duy nhất cho sản phẩm đã được tham chiếu. | `DB_CoSoDuLieu.md` Phần D (Product); `DB_CoSoDuLieu.md` Phần C Nguyên tắc 1 |
| BR-M02-076 | PHẢI | Sản phẩm chỉ xoá thật khi DC-12 đếm không còn bản ghi nào tham chiếu qua mọi khoá ngoại tới `Product` (hiện gồm `TransactionItem`, `StockMovement`, `StockCountLine` và `StockTransfer`); ngược lại chỉ Ngừng sử dụng, kèm cảnh báo nêu số lượng. Khi xoá thật, các dòng `ProductsService` của sản phẩm bị xoá cùng (BR-M02-011). | DC-12; `DB_CoSoDuLieu.md` Phần D (Product); `02_DanhMuc/01_Hotel.md` mục 3.5 |
| BR-M02-077 | PHẢI | Gỡ liên kết một dịch vụ khỏi sản phẩm (bỏ chọn trong `ServiceIds` rồi Lưu) là xoá dòng `ProductsService` và không ảnh hưởng lịch sử: giao dịch đã ghi lưu sẵn tên và giá sản phẩm tại thời điểm bán. Vẫn phải còn ít nhất một liên kết theo BR-M02-073. | `02_DanhMuc/01_Hotel.md` mục 3.5; `DB_CoSoDuLieu.md` Phần C Nguyên tắc 5 |
| BR-M02-111 | PHẢI | `Price`, `ImportPrice` và `UseWarehouse` của sản phẩm đã có chỉ đổi qua hành động M02-F11-EDIT_PRICING, không đổi ở M02-F11-EDIT (khi thêm mới nhập bình thường ở M02-F11-ADD). Trước khi lưu, hệ thống hiện "Giá và cờ kho mới chỉ áp dụng cho giao dịch phát sinh sau khi lưu" và hỏi xác nhận; giao dịch đã ghi giữ snapshot giá (INV-08). Mỗi trường đổi giá trị ghi vào `AuditLog` một dòng gồm tên bảng, mã bản ghi, tên trường, giá trị cũ, giá trị mới, thời điểm, người thực hiện và `HotelId`; không đổi giá trị thì không ghi. Hành động là hành động nhạy cảm có mã quyền riêng, không bắt buộc nhập lý do. | INV-21; INV-08; mục 12 hợp đồng |
| BR-M02-112 | PHẢI | Khi M02-F11-EDIT_PRICING đổi `UseWarehouse` từ false sang true và lưu thành công, hệ thống hiện nhắc "Hãy nhập tồn đầu kỳ cho sản phẩm này ở chức năng nhập kho thủ công của MOD-12 (chọn kho nhập)"; nhắc không chặn và không ghi dữ liệu kho (MOD-02 không ghi tồn kho). Đổi từ true sang false không nhắc. | GAP-18; XF-18 bước 1 |
| BR-M02-157 | PHẢI | `Product.UnitId` là thuộc tính khoá theo DC-12: đổi `UnitId` khi sản phẩm còn bản ghi tham chiếu qua mọi khoá ngoại tới `Product` (hiện gồm `TransactionItem`, `StockMovement`, `StockCountLine` và `StockTransfer`) bị chặn "Không thể đổi vì đã có N bản ghi khác sử dụng" kèm danh sách bảng và số lượng (đổi đơn vị làm số tồn đã tính theo đơn vị cũ đổi nghĩa, INV-09); đổi `Name` của đơn vị tính còn tham chiếu do MOD-01 cảnh báo và yêu cầu xác nhận vì cũng làm số tồn đổi nghĩa; sản phẩm chưa có tham chiếu đổi tự do. Danh sách sản phẩm hiện nhãn "Chưa gắn dịch vụ" ở sản phẩm không còn dòng `ProductsService` (xoá dịch vụ cuối của sản phẩm, BR-M02-070); sản phẩm đó sửa được nhưng Lưu bị chặn theo BR-M02-073 cho tới khi chọn lại ít nhất một dịch vụ. | DC-12; INV-09; D89 |
| BR-M02-164 | PHẢI | Bắt buộc chọn `UseWarehouse` khi thêm sản phẩm (D92). Ô nhãn "Theo dõi tồn kho" có hai lựa chọn Có và Không, KHÔNG điền sẵn; chưa chọn thì nút Lưu khoá và hiện "Chọn Có hoặc Không cho ô Theo dõi tồn kho" dưới ô; máy chủ từ chối lệnh thêm không mang `UseWarehouse` với cùng thông điệp và không ghi. Lệnh sửa không mang `UseWarehouse` giữ giá trị đang lưu (cột chỉ đổi bằng `M02-F11-EDIT_PRICING`, BR-M02-111); sản phẩm tạo trước hợp đồng 0.4.46 giữ giá trị đã lưu. Lý do: sản phẩm quên bật theo dõi kho vắng mặt khỏi báo cáo tồn kho mà không có cảnh báo (GAP-18, INV-09), nên người nhập phải quyết định rõ. Chọn Có thì MOD-12 theo dõi tồn của sản phẩm theo từng kho (kho nhập do MOD-12 chọn lúc Nhập kho, kho xuất do dịch vụ gắn sản phẩm quyết định, BR-M02-166). Khi lưu sản phẩm `UseWarehouse` true mà khách sạn chưa có kho nào thì hệ thống tạo kho "Kho chính" trong cùng giao dịch (BR-M02-169). | GAP-18; INV-09; XF-18; D92 |

#### Luồng
Áp dụng LF-M02-01, LF-M02-02, LF-M02-03, LF-M02-04. Khác biệt: ở LF-M02-02 bước 3 và LF-M02-03 bước 2, hệ thống kiểm thêm BR-M02-073; ở LF-M02-02 bước 5 và LF-M02-03 bước 4, hệ thống ghi sản phẩm cùng các dòng `ProductsService` trong cùng một giao dịch; ở LF-M02-04 bước 4, xoá thật xoá cả dòng `ProductsService` của sản phẩm.

Luồng riêng của chức năng: Đổi giá, giá nhập và cờ kho của sản phẩm.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Quản lý kho | Bấm Đổi giá, giá nhập và cờ kho trên dòng sản phẩm | Hộp thoại nhỏ mở với giá trị hiện tại của `Price`, `ImportPrice`, `UseWarehouse` |
| 2 | Quản lý kho | Nhập giá trị mới rồi bấm Lưu | Kiểm hợp lệ theo BR-M02-072; nút Lưu khoá khi chưa hợp lệ; hiện "Giá và cờ kho mới chỉ áp dụng cho giao dịch phát sinh sau khi lưu" và hỏi xác nhận (BR-M02-111) |
| 3 | Quản lý kho | Xác nhận | Ghi giá trị mới, điền `UpdatedDate` và `UpdatedUser`; ghi `AuditLog` cho mỗi trường đổi; core ghi nhật ký; bật `UseWarehouse` thì hiện nhắc tồn đầu kỳ (BR-M02-112) |
| 4 | Quản lý kho | Từ chối xác nhận hoặc không đổi giá trị nào | Không ghi |

#### Hậu điều kiện
Sau thêm hoặc sửa thành công: sản phẩm cùng các liên kết có trong danh sách; MOD-08 chọn được sản phẩm khi ghi giao dịch của dịch vụ liên kết; MOD-12 đọc `UseWarehouse`. Sau xoá thành công: sản phẩm và liên kết không còn, mã và tên dùng lại được. Core có nhật ký của thao tác. Sau đổi giá, giá nhập hoặc cờ kho thành công: giá trị mới chỉ áp dụng cho giao dịch phát sinh sau; có dòng `AuditLog` cho mỗi trường đổi.

#### Nghiệm thu
AC-M02-001, AC-M02-002, AC-M02-003, AC-M02-004, AC-M02-005, AC-M02-006, AC-M02-007, AC-M02-008, AC-M02-009, AC-M02-010, AC-M02-011, AC-M02-012, AC-M02-013, AC-M02-014, AC-M02-015, AC-M02-016, AC-M02-017, AC-M02-088, AC-M02-089, AC-M02-090, AC-M02-091, AC-M02-092, AC-M02-093, AC-M02-139, AC-M02-140, AC-M02-228, AC-M02-229, AC-M02-249.

#### Nguồn
`02_DanhMuc/01_Hotel.md` mục 3.5 (Product, BP-03c); `DB_CoSoDuLieu.md` Phần B.1 (`Product`, `ProductsService`), Phần C Nguyên tắc 1 và 5, Phần D; `07_VanHanhHeThong/02_Kho.md` mục 1, 3 và 5; `M9_QuyTacValidate.md` mục 2 dòng 5; `M16_OnboardingHotelMoi.md` mục 3 bước 9; GAP-18. Khác bản cũ: thêm `UseWarehouse` ở sản phẩm (bản cũ để ở dịch vụ); thêm cột `Status`. Mâu thuẫn của nguồn: bảng dữ liệu không có cột `Status` của `Product` nhưng quy tắc xoá yêu cầu Ngừng sử dụng: [LỆCH: OQ-M02-001].

