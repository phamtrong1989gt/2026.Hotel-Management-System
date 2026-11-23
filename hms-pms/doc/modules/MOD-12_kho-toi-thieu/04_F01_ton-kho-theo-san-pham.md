---
part_of: MOD-12
file: 04_F01_ton-kho-theo-san-pham.md
kind: function
function: M12-F01
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F01.md]
---
## 4. Đặc tả chức năng

### M12-F01 Tồn kho theo sản phẩm

#### Mục đích
Cho nhân viên kho, thu ngân và quản lý tra cứu tồn hiện tại và tồn tại một ngày bất kỳ của từng sản phẩm theo dõi kho. Tồn luôn tính ra từ sổ biến động, không nhập tay (BP-25).

#### Tác nhân và tiền điều kiện
Nhân viên kho; Thu ngân; Quản lý. Phạm vi `per_hotel`: khách sạn đã chọn, chọn rồi không đổi (D13). Tiền điều kiện: người dùng đã đăng nhập qua core và khách sạn thuộc tập khách sạn được gán (INV-05). Ngày tra mặc định lấy ngày hệ thống từ VW-01.

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M12-F01-VIEW | Ô tìm nhanh; ô chọn Ngày tra; bộ lọc Kho; công tắc Xem theo từng kho; bộ lọc Tình trạng; phân trang; tiêu đề cột | Xem, tìm, lọc, sắp xếp danh sách sản phẩm theo dõi kho cùng tồn tại ngày tra (cộng các kho đã chọn, hoặc từng dòng một (kho, sản phẩm) khi bật Xem theo từng kho, BR-M12-084); cột: `Code`, `Name`, Kho (chỉ ở chế độ theo từng kho), đơn vị tính, tồn tại ngày tra, `MinimumInventory`, `MaximumInventory`, tình trạng | Luôn hiện, chỉ đọc |
| - | Nút Làm mới | Đọc lại ngày hệ thống từ VW-01 và tính lại tồn | Luôn hiện |
| - | Nút Xem biến động trên dòng | Mở M12-F02 đã lọc theo sản phẩm của dòng | Luôn hiện trên mỗi dòng |
| - | Nút Nhập kho trên dòng | Mở hộp thoại của M12-F03 với sản phẩm của dòng đã chọn sẵn (và kho của dòng khi đang xem theo từng kho); quyền kiểm ở nút Lưu của M12-F03 | Chỉ hiện khi sản phẩm có `UseWarehouse` true và `Status` true |
| - | Nút Chuyển kho trên dòng | Mở hộp thoại của M12-F07 với sản phẩm của dòng đã chọn sẵn (và kho nguồn là kho của dòng khi đang xem theo từng kho); quyền kiểm ở nút Lưu của M12-F07 | Chỉ hiện khi sản phẩm có `UseWarehouse` true và `Status` true |
| - | Nút Kiểm kê trên dòng | Mở màn lập phiếu của M12-F04 với phiếu Nháp mới đã có dòng của sản phẩm đã chọn; quyền kiểm ở nút Lập phiếu của M12-F04 | Chỉ hiện khi sản phẩm có `UseWarehouse` true |

#### Trường dữ liệu

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| Ngày tra | date | có | không giới hạn; chọn được ngày quá khứ hoặc tương lai | ngày hệ thống (VW-01) | BR-M12-016, BR-M12-018 |
| Kho (bộ lọc) | danh sách chọn nhiều | không | kho của khách sạn đang chọn, kể cả kho Ngừng sử dụng (còn dữ liệu); trống là mọi kho | trống | BR-M12-001, BR-M12-084 |
| Xem theo từng kho (công tắc) | có hoặc không | có | bật thì mỗi dòng là một (kho, sản phẩm) có tồn; tắt thì mỗi dòng là một sản phẩm với tồn cộng các kho đã chọn | tắt | BR-M12-084 |
| Kho (cột) | nvarchar, `Warehouse.Name` theo `WarehouseId`, đọc qua VW-07 | có ở chế độ theo từng kho | hiển thị; kho đã Ngừng sử dụng vẫn hiện tên | - | BR-M12-084 |
| Từ khoá tìm nhanh | nvarchar | không | khớp `Code` hoặc `Name` của sản phẩm chứa chuỗi, không phân biệt hoa thường | trống | BR-M12-017 |
| Tình trạng (bộ lọc) | lựa chọn | không | Tất cả; Đã tắt theo dõi; Tồn âm; Dưới tối thiểu; Vượt tối đa; Bình thường; là tham số lọc của VW-13 nên lọc ở máy chủ | Tất cả | BR-M12-019, BR-M12-045 |
| `Product.Code` | nvarchar | có | hiển thị, tối đa 50 ký tự | - | BR-M12-017 |
| `Product.Name` | nvarchar | có | hiển thị, tối đa 200 ký tự | - | BR-M12-017 |
| Đơn vị tính | nvarchar, `Unit.Name` theo `Product.UnitId` | có | hiển thị | - | BR-M12-017 |
| Tồn tại ngày tra | decimal, tính ra, không lưu | có | 3 chữ số thập phân; có thể âm | - | BR-M12-003, BR-M12-018, BR-M12-020 |
| `Product.MinimumInventory` | decimal(10,2) | không | hiển thị | trống | BR-M12-019 |
| `Product.MaximumInventory` | decimal(10,2) | không | hiển thị | trống | BR-M12-019 |
| `Product.UseWarehouse` | bit | có | hiển thị | - | BR-M12-005, BR-M12-017 |
| Tình trạng (cột) | lựa chọn, tính ra | có | năm giá trị theo BR-M12-019 | - | BR-M12-019 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M12-001, BR-M12-002, BR-M12-003, BR-M12-004, BR-M12-005, BR-M12-006, BR-M12-007, BR-M12-008, BR-M12-009, BR-M12-010, BR-M12-011, BR-M12-012, BR-M12-013, BR-M12-014, BR-M12-015, BR-M12-016, BR-M12-080.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M12-017 | PHẢI | Danh sách của M12-F01 gồm sản phẩm của khách sạn đang chọn thoả một trong hai điều kiện: `UseWarehouse` true; hoặc đã có ít nhất một dòng `StockMovement`. Sản phẩm có `UseWarehouse` false và chưa có dòng nào KHÔNG hiện. Đơn vị tính lấy tên `Unit` theo `Product.UnitId` qua VW-10, kể cả đơn vị đã Ngừng sử dụng. | `07_VanHanhHeThong/02_Kho.md` mục 1; GAP-18; VW-10; `UX_PhanTichManHinh.md` mục 12 (tab Mặt hàng) |
| BR-M12-018 | PHẢI | Ngày tra mặc định là ngày hệ thống; người dùng chọn được ngày bất kỳ. Tồn tại ngày tra tính theo BR-M12-003 (dòng có `Date` không lớn hơn ngày tra). Ngày tra lớn hơn ngày hệ thống cho cùng giá trị với tồn hiện tại, vì không có dòng nào mang ngày tương lai (BR-M12-006). | BP-25; INV-09; INV-20 |
| BR-M12-019 | PHẢI | Cột Tình trạng có năm giá trị, xét theo thứ tự: Đã tắt theo dõi (`UseWarehouse` false); Tồn âm (tồn đang hiện nhỏ hơn 0); Dưới tối thiểu (`MinimumInventory` có giá trị và tồn đang hiện nhỏ hơn `MinimumInventory`); Vượt tối đa (`MaximumInventory` có giá trị và tồn lớn hơn `MaximumInventory`); Bình thường (còn lại). Bộ lọc Tình trạng thêm giá trị Tất cả (mặc định). Hai ngưỡng chỉ dùng để hiển thị, không phát sự kiện (người điều phối đã chốt; OQ-M12-005 đã đóng). Từ hợp đồng 0.4.46 (D93) và 0.4.47 (X05a) "tồn đang hiện" là tồn cộng các kho của tập kho đang xem (bộ lọc Kho; trống là mọi kho) hoặc tồn của dòng ở chế độ Xem theo từng kho; mọi giá trị của Tình trạng, kể cả Tồn âm, tính trên tồn đó, còn ngưỡng `MinimumInventory` và `MaximumInventory` luôn là của sản phẩm (màn hiện chú thích "Ngưỡng là của sản phẩm"; không có ngưỡng riêng từng kho). Một kho âm mà tổng các kho đang xem không âm thì không hiện Tồn âm ở chế độ cộng các kho: xem ở chế độ Xem theo từng kho, hoặc qua EV-13 và NA-28 (BR-M12-068), vốn kiểm theo từng kho (OQ-M12-030 đã đóng). Tồn tính ra và Tình trạng chỉ có một nơi tính là VW-13 (BR-M12-045): M12-F01 và MOD-15 đều đọc hai giá trị này từ VW-13, không tự cộng lại từ dòng thô. Ngày tra của M12-F01 là tham số `AsOfDate` của VW-13 và bộ lọc Tình trạng là tham số lọc của VW-13 (hợp đồng 0.4.40, D89): giao diện gọi VW-13 một lần cho mỗi trang, tồn và Tình trạng cùng một ngày tra, tổng số dòng khớp đếm ở máy chủ; giao diện KHÔNG lọc lại Tình trạng trên trang đã tải. | DB Phần B.1 (`Product`); `M13_HaTangDevOps.md` mục 2 điểm 3; VW-13; 0.4.0; M4-20 |
| BR-M12-020 | KHÔNG ĐƯỢC | M12-F01 KHÔNG cho nhập hay sửa số tồn trực tiếp và KHÔNG ghi dữ liệu. Muốn đổi tồn phải ghi dòng qua Nhập kho hoặc phiếu kiểm kê. | `07_VanHanhHeThong/02_Kho.md` mục 4 (BP-25); INV-09 |
| BR-M12-084 | PHẢI | Xem tồn theo kho (D93). M12-F01 và M12-F02 có bộ lọc Kho (một hoặc nhiều kho của khách sạn, kể cả kho Ngừng sử dụng vì còn dữ liệu; trống là mọi kho). Ở M12-F01 mặc định mỗi dòng là một sản phẩm với tồn bằng tổng các kho đã chọn; công tắc Xem theo từng kho (mặc định tắt) đổi thành mỗi dòng là một (kho, sản phẩm), có thêm cột Kho, và chỉ liệt kê cặp (kho, sản phẩm) có ít nhất một dòng `StockMovement` đến ngày tra (sản phẩm theo dõi kho chưa có dòng nào ở kho đó thì không hiện ở kho đó; đúng như VW-13 đã công bố từ hợp đồng 0.4.47). Tồn và Tình trạng của mỗi dòng lấy từ VW-13 (dạng tồn theo từng kho khi bật công tắc, dạng tồn cộng các kho đã chọn khi tắt; BR-M12-045); giao diện KHÔNG tự cộng lại. Tên kho đọc qua VW-07. M12-F01 chỉ đọc, không ghi (BR-M12-020). | VW-13; VW-07; INV-09; D93; hợp đồng 0.4.47 (X05a, X05b) |
| BR-M12-064 | CÓ THỂ | Khi đo thấy tính tồn của một (kho, sản phẩm) từ sổ quá chậm, MOD-12 CÓ THỂ thêm bảng đệm tồn dựng lại được (EP-06). Bảng đệm KHÔNG phải nguồn sự thật: chỉ được cập nhật trong cùng giao dịch ghi `StockMovement`, dưới khoá `Product` của sản phẩm (BR-M12-011); xoá đi dựng lại từ sổ được; mọi kết quả đọc PHẢI bằng tồn tính trực tiếp từ sổ, khi lệch thì sổ thắng và bảng đệm được dựng lại. Giai đoạn 1 tính trực tiếp từ sổ có chỉ mục (BR-M12-003); ngưỡng thời gian "quá chậm" chưa có số [CẦN XÁC NHẬN: OQ-M12-014]. | EP-06; INV-09; 0.4.0; M4-19 |

#### Luồng
Áp dụng LF-M12-01 (xem danh sách) và LF-M12-02 (tính tồn của từng dòng tại ngày tra). Khác biệt: ở LF-M12-01 bước 2, ô tìm nhanh khớp `Code` hoặc `Name` của sản phẩm; ở bước 3, bộ lọc là Tình trạng; thứ tự sắp xếp mặc định theo `Code` sản phẩm tăng dần [CẦN XÁC NHẬN: OQ-M12-007]. Nút Làm mới chạy lại LF-M12-02 cho các dòng đang hiện.

#### Hậu điều kiện
Sau khi xem: không dữ liệu nào đổi; không dòng `StockMovement` nào được ghi; không sự kiện nào được phát.

#### Nghiệm thu
AC-M12-006, AC-M12-008, AC-M12-019, AC-M12-036, AC-M12-037, AC-M12-038, AC-M12-039, AC-M12-040, AC-M12-047, AC-M12-049, AC-M12-052, AC-M12-076, AC-M12-077, AC-M12-081, AC-M12-133, AC-M12-142, AC-M12-161, AC-M12-162, AC-M12-168.

#### Nguồn
`07_VanHanhHeThong/02_Kho.md` mục 1 và mục 4 (BP-25); DB Phần B.1 (`Product`) và Phần B.6; `M18_BaoCaoDashboard.md` báo cáo 10; `M13_HaTangDevOps.md` mục 2 điểm 3; `UX_PhanTichManHinh.md` mục 12. Màn hình này là thiết kế mới: SRS cũ chỉ có bảng lịch sử biến động, tồn chỉ nằm ở báo cáo Stock Report; các cột Tình trạng và Ngày tra là đề xuất của người viết, đã được người điều phối chấp nhận (OQ-M12-005 đã đóng). Bản 0.4.0: tồn tính ra và Tình trạng lấy từ VW-13 (BR-M12-019); chỉ mục và bảng đệm dựng lại được (BR-M12-003, BR-M12-064; M4-19, M4-20). Bản 0.5 (D89): VW-13 nhận `AsOfDate` và lọc Tình trạng ở máy chủ (BR-M12-019, BR-M12-045).

