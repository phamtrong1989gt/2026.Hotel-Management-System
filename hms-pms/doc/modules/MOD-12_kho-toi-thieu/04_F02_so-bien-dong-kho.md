---
part_of: MOD-12
file: 04_F02_so-bien-dong-kho.md
kind: function
function: M12-F02
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F02.md]
---
### M12-F02 Sổ biến động kho

#### Mục đích
Cho nhân viên kho và quản lý xem lịch sử mọi dòng nhập, xuất, điều chỉnh của sản phẩm theo dõi kho, lọc theo sản phẩm, loại, nguồn và khoảng ngày. Sổ chỉ đọc: không sửa, không xoá dòng nào.

#### Tác nhân và tiền điều kiện
Nhân viên kho; Thu ngân; Quản lý. Phạm vi `per_hotel`: khách sạn đã chọn, chọn rồi không đổi (D13). Tiền điều kiện: người dùng đã đăng nhập qua core và khách sạn thuộc tập khách sạn được gán (INV-05).

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M12-F02-VIEW | Bộ lọc Sản phẩm, Kho, Loại, Nguồn, Từ ngày, Đến ngày; phân trang; tiêu đề cột | Xem, lọc, sắp xếp sổ biến động; cột: Ngày (`Date`), Sản phẩm, Kho, Loại, Số lượng, Thay đổi tồn, Nguồn, Phiếu chuyển kho (`TransferId`), Ghi chú (`Note`), Người tạo, Thời điểm tạo | Luôn hiện, chỉ đọc |
| - | Nút Nhập kho | Mở hộp thoại của M12-F03; quyền kiểm ở nút Lưu của M12-F03 | Luôn hiện |
| - | Nút Phiếu kiểm kê | Mở danh sách phiếu của M12-F04; quyền kiểm ở các nút của M12-F04 | Luôn hiện |
| - | Nút Xem tồn trên dòng | Mở M12-F01 đã lọc theo sản phẩm của dòng | Luôn hiện trên mỗi dòng |
| - | Nút Xem giao dịch trên dòng tự sinh | Mở giao dịch nguồn ở MOD-08; quyền xem giao dịch do MOD-08 kiểm | Chỉ hiện khi `ReferenceTransactionItemId` có giá trị |

#### Trường dữ liệu

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| Sản phẩm (bộ lọc) | int, tham chiếu `Product` | không | sản phẩm của khách sạn đang chọn | trống | BR-M12-001, BR-M12-021 |
| Kho (bộ lọc) | danh sách chọn nhiều | không | kho của khách sạn đang chọn, kể cả kho Ngừng sử dụng; trống là mọi kho | trống | BR-M12-001, BR-M12-021, BR-M12-084 |
| Loại (bộ lọc) | lựa chọn | không | Tất cả; 0 Import (Nhập kho); 1 Export (Xuất kho); 2 Adjustment (Điều chỉnh) | Tất cả | BR-M12-004, BR-M12-021 |
| Nguồn (bộ lọc) | lựa chọn | không | Tất cả; Thủ công; Tự sinh | Tất cả | BR-M12-021, BR-M12-023 |
| Từ ngày, Đến ngày | date | không | Từ ngày không lớn hơn Đến ngày (vi phạm hiện "Từ ngày không được lớn hơn Đến ngày."); lọc theo `Date` | trống | BR-M12-021 |
| `StockMovement.Date` | datetime2, ngày thuần | có | hiển thị | - | BR-M12-006 |
| Sản phẩm (cột) | nvarchar, `Product.Name` kèm `Product.Code` | có | hiển thị | - | BR-M12-001 |
| `StockMovement.WarehouseId` (cột Kho) | int, hiển thị `Warehouse.Name` đọc qua VW-07 | có | hiển thị; kho Ngừng sử dụng vẫn hiện tên | - | BR-M12-080 |
| `StockMovement.Type` | tinyint | có | 0 Import; 1 Export; 2 Adjustment | - | BR-M12-004 |
| `StockMovement.Quantity` | decimal(10,3) | có | hiển thị đúng giá trị lưu (Export hiển thị số dương) | - | BR-M12-004, BR-M12-022 |
| Thay đổi tồn | decimal, tính ra, không lưu | có | Import cộng; Export trừ; Adjustment theo dấu | - | BR-M12-022 |
| Nguồn (cột) | lựa chọn, tính ra | có | Thủ công; Tự sinh | - | BR-M12-023 |
| `StockMovement.ReferenceTransactionItemId` | int | không | hiển thị mã dòng chi tiết khi Tự sinh | trống | BR-M12-010 |
| `StockMovement.TransferId` | int | không | hiển thị số phiếu chuyển kho khi dòng thuộc một phiếu chuyển (hai dòng cùng `TransferId`) | trống | BR-M12-010, BR-M12-087 |
| `StockMovement.Note` | nvarchar(500) | không | hiển thị | trống | BR-M12-004 |
| `StockMovement.CreatedUser` | int, hiển thị tên người dùng của core | có | hiển thị | - | BR-M12-008 |
| `StockMovement.CreatedDate` | datetime2 | có | hiển thị, giờ UTC+7 | - | BR-M12-007, BR-M12-008 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M12-001, BR-M12-002, BR-M12-003, BR-M12-004, BR-M12-005, BR-M12-006, BR-M12-007, BR-M12-008, BR-M12-009, BR-M12-010, BR-M12-011, BR-M12-012, BR-M12-013, BR-M12-014, BR-M12-015, BR-M12-016, BR-M12-080.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M12-021 | PHẢI | Bộ lọc của M12-F02: Sản phẩm (một sản phẩm), Kho (một hoặc nhiều kho, trống là mọi kho, BR-M12-084), Loại (Tất cả, 0 Nhập kho, 1 Xuất kho, 2 Điều chỉnh), Nguồn (Tất cả, Thủ công, Tự sinh), Từ ngày và Đến ngày (lọc theo `Date`, Từ ngày không lớn hơn Đến ngày; vi phạm thì hiện "Từ ngày không được lớn hơn Đến ngày." và không tải danh sách). Các điều kiện kết hợp cùng lúc. Không điền Từ ngày hoặc Đến ngày nghĩa là không giới hạn phía đó. | `07_VanHanhHeThong/02_Kho.md` mục 3 (Danh sách) |
| BR-M12-022 | PHẢI | Cột Thay đổi tồn tính ra, không lưu: Import là cộng `Quantity`; Export là trừ `Quantity`; Adjustment là `Quantity` có dấu. Cột Số lượng hiển thị đúng giá trị đã lưu, nên Export hiển thị số dương và Thay đổi tồn của dòng đó là số âm. | GAP-09; INV-09; `07_VanHanhHeThong/02_Kho.md` mục 3 (Danh sách: số lượng dương hoặc âm tuỳ loại) |
| BR-M12-023 | PHẢI | Cột Nguồn là "Thủ công" khi `ReferenceTransactionItemId` trống và "Tự sinh" khi có giá trị; dòng Tự sinh hiển thị kèm mã dòng chi tiết giao dịch. | INV-20; `07_VanHanhHeThong/02_Kho.md` mục 3 |
| BR-M12-024 | PHẢI | Thứ tự sắp xếp mặc định của M12-F02 là `Date` giảm dần rồi `Id` giảm dần; người dùng bấm tiêu đề cột để đổi thứ tự. Số dòng mỗi trang mặc định là 50, tối đa 100, kèm tổng số dòng khớp bộ lọc (DC-14). Các giá trị mặc định này do người viết đề xuất: [CẦN XÁC NHẬN: OQ-M12-007] | `07_VanHanhHeThong/02_Kho.md` mục 3 (Danh sách); DC-14; 0.4.0 |

#### Luồng
Áp dụng LF-M12-01. Khác biệt: ở bước 2, M12-F02 không có ô tìm nhanh (chọn sản phẩm bằng bộ lọc Sản phẩm); ở bước 3, bộ lọc gồm Sản phẩm, Kho, Loại, Nguồn, Từ ngày và Đến ngày (BR-M12-021); thứ tự sắp xếp mặc định theo BR-M12-024. Không có bước ghi.

#### Hậu điều kiện
Sau khi xem: không dữ liệu nào đổi; không có nút hay lệnh sửa hoặc xoá dòng nào (BR-M12-002).

#### Nghiệm thu
AC-M12-006, AC-M12-011, AC-M12-019, AC-M12-036, AC-M12-041, AC-M12-042, AC-M12-043, AC-M12-047, AC-M12-049, AC-M12-143.

#### Nguồn
`07_VanHanhHeThong/02_Kho.md` mục 3 (Danh sách: lọc theo `ProductId`, `Type`, khoảng ngày; cột Ngày, Sản phẩm, Loại, Số lượng, Ghi chú, Người tạo); DB Phần B.6 (`StockMovement`) và Phần C Nguyên tắc 3. Khác bản đặc tả cũ: thêm cột Thay đổi tồn để giải quyết chỗ mô tả dấu số lượng không khớp (đã chốt ở GAP-09: Export lưu số dương); thêm bộ lọc Nguồn. Ba chỗ của SRS cũ mô tả dấu `Quantity` của Export không khớp nhau; GAP-09 đã chốt Export lưu số dương và trừ khi tính tồn, nên không còn điểm mở.

