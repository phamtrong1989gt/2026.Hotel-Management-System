---
part_of: MOD-09
file: 04_F05_anh-xa-muc-thue.md
kind: function
function: M09-F05
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F05.md]
---
### M09-F05 Ánh xạ mức thuế

#### Mục đích
Khai báo bảng ánh xạ từ mức thuế suất của giao dịch (`TaxRate`, tính theo phần trăm) sang loại thuế suất của hoá đơn (`TaxRateType`), để một hoá đơn có nhiều mức thuế, để chặn khi gặp mức thuế chưa ánh xạ và để bộ chuyển đổi gửi đúng mã thuế của nhà cung cấp (BR-M09-130).

#### Tác nhân và tiền điều kiện
Kế toán; Quản trị viên. Phạm vi `per_hotel`: khách sạn đã chọn, chọn rồi không đổi. Tiền điều kiện: người dùng đã đăng nhập qua core. Chưa có dòng ánh xạ nào thì chưa lập được hoá đơn có giao dịch chịu thuế (BR-M09-023).

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M09-F05-VIEW | Danh sách ánh xạ (cột Mức thuế, Loại thuế suất, ngày tạo, ngày sửa); khung Mức thuế chưa ánh xạ (cột Mức thuế, Số giao dịch) | Xem bảng ánh xạ cùng mức thuế đang có trong giao dịch Revenue của khách sạn mà bảng chưa có (BR-M09-082) | Luôn hiện, chỉ đọc |
| M09-F05-ADD | Nút Thêm ánh xạ; ô Mức thuế; ô Loại thuế suất; nút Lưu | Thêm một dòng ánh xạ | Lưu khoá khi form chưa hợp lệ hoặc đang xử lý |
| M09-F05-EDIT | Nút Sửa trên dòng; ô Loại thuế suất; nút Lưu | Đổi loại thuế suất của một mức thuế (mức thuế không đổi) | Lưu khoá khi form chưa hợp lệ hoặc đang xử lý |
| M09-F05-DELETE | Nút Xoá trong hộp thoại sửa; hộp thoại xác nhận | Xoá dòng ánh xạ (BR-M09-081) | Chỉ hiện khi sửa; khoá khi đang xử lý |
| M09-F05-SEED_DEFAULT | Nút Thêm ba mức phổ biến | Thêm các dòng 5 sang `Percent5`, 8 sang `Percent8`, 10 sang `Percent10` nếu chưa có (BR-M09-080) | Chỉ hiện khi khách sạn thiếu ít nhất một trong ba mức; khoá khi đang xử lý |
| - | Nút Đóng | Đóng hộp thoại không lưu | Luôn hiện trong hộp thoại |

#### Trường dữ liệu

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| `EInvoiceTaxRateMap.Id` | int, tự tăng | có | - | tự sinh | Không nhập |
| `EInvoiceTaxRateMap.HotelId` | int, tham chiếu `Hotel.Id` | có | bằng khách sạn đã chọn; không đổi sau khi tạo | khách sạn đã chọn | BR-M09-001 |
| `EInvoiceTaxRateMap.TaxRate` | decimal(5,3) | có | từ 0 đến 100, tối đa 3 chữ số thập phân, tính theo phần trăm; duy nhất theo (`HotelId`, `TaxRate`); không đổi khi sửa | - | BR-M09-078 |
| `EInvoiceTaxRateMap.TaxRateType` | tinyint | có | 0 `Percent0`, 1 `Percent5`, 2 `Percent8`, 3 `Percent10`, 4 `KCT_KhongChiuThue`, 5 `KKKNT_KhongKeKhai` | - | BR-M09-078, BR-M09-079 |
| `EInvoiceTaxRateMap.CreatedDate` | datetime2 | có | - | thời điểm tạo | BR-M09-002 |
| `EInvoiceTaxRateMap.CreatedUser` | int, mã người dùng của core | có | - | người đang đăng nhập | BR-M09-002 |
| `EInvoiceTaxRateMap.UpdatedDate` | datetime2 | không | điền từ lần sửa đầu tiên | trống | BR-M09-002 |
| `EInvoiceTaxRateMap.UpdatedUser` | int, mã người dùng của core | không | - | trống | BR-M09-002 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M09-001, BR-M09-002, BR-M09-003, BR-M09-004, BR-M09-005, BR-M09-006, BR-M09-007, BR-M09-008, BR-M09-009, BR-M09-010, BR-M09-011, BR-M09-012, BR-M09-013, BR-M09-014, BR-M09-015, BR-M09-016, BR-M09-017, BR-M09-109, BR-M09-111, BR-M09-112, BR-M09-113, BR-M09-114, BR-M09-115, BR-M09-131, BR-M09-132, BR-M09-133, BR-M09-134.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M09-078 | PHẢI | `TaxRate` và `TaxRateType` bắt buộc. `TaxRate` từ 0 đến 100 với tối đa 3 chữ số thập phân và là phần trăm; duy nhất trong khách sạn, trùng thì từ chối "Mức thuế đã được ánh xạ". `TaxRateType` là một trong sáu giá trị 0 đến 5. Đơn vị phần trăm của `TaxRate` theo mặc định của DC-04 và GAP-17. [LỆCH: OQ-M09-003] | DB B.7 (`EInvoiceItem.TaxRateType`); GAP-17; DC-04 |
| BR-M09-079 | PHẢI | Cặp hợp lệ để tiền thuế của dòng hoá đơn khớp loại thuế suất: `Percent0` chỉ với `TaxRate` 0; `Percent5` chỉ với 5; `Percent8` chỉ với 8; `Percent10` chỉ với 10; `KCT_KhongChiuThue` và `KKKNT_KhongKeKhai` chỉ với 0. Sai cặp thì từ chối "Loại thuế suất [tên] không khớp mức thuế [x]%". | DB B.7 (`EInvoiceTaxSummary`); INV-23 |
| BR-M09-080 | PHẢI | Không có ánh xạ ngầm. Nút Thêm ba mức phổ biến chỉ thêm 5 sang `Percent5`, 8 sang `Percent8`, 10 sang `Percent10` cho mức chưa có, bỏ qua mức đã có. Mức 0 KHÔNG được thêm tự động vì `Percent0`, `KCT_KhongChiuThue` hay `KKKNT_KhongKeKhai` là quyết định của kế toán; người dùng tự thêm. Vì ánh xạ duy nhất theo (`HotelId`, `TaxRate`) (BR-M09-078), mức 0 chỉ gán được đúng một trong ba loại cho mọi dịch vụ của khách sạn; khách sạn có cả dịch vụ 0% chịu thuế và dịch vụ không chịu thuế chưa lập đúng được bằng bảng ánh xạ theo mức thuế. Thuế suất của dịch vụ doanh thu chỉ nhận 0, 5, 8 hoặc 10 (MOD-02, D92, hợp đồng 0.4.46, KT-11), nên giao dịch ghi từ bản này chỉ mang bốn mức đó và nút Thêm ba mức phổ biến cộng mức 0 người dùng tự thêm phủ đủ bốn mức; mức khác (ví dụ 3.5) chỉ còn ở dữ liệu cũ, không có loại đích theo BR-M09-079 nên bill chứa nó vẫn bị chặn lập với `MUC_THUE_CHUA_ANH_XA` (BR-M09-023). Báo cáo đối chiếu doanh thu và hoá đơn của MOD-15 gộp ba loại 0% (`Percent0`, `KCT_KhongChiuThue`, `KKKNT_KhongKeKhai`) vào nhóm "0%" vì sổ cái chỉ có mức 0 (D92); VW-12 vẫn công bố từng `TaxRateType`. [CẦN XÁC NHẬN: OQ-M09-003] | XF-14 bước 1; CR-07 |
| BR-M09-081 | PHẢI | Xoá ánh xạ là xoá cứng sau hộp thoại xác nhận "Xoá ánh xạ mức thuế [x]%?". Chỉ ảnh hưởng lần lập và lần ký sau: nháp có dòng thuộc mức đó bị chặn ở bước lưu hoặc ký tới khi thêm lại ánh xạ (BR-M09-023, BR-M09-040); hoá đơn đã ký KHÔNG đổi vì `TaxRateType` đã ghi cứng. | CR-09; DC-05 |
| BR-M09-082 | PHẢI | Khung Mức thuế chưa ánh xạ liệt kê các `TaxRate` khác nhau của giao dịch `Nature` Revenue, chưa ở trang 100, của khách sạn đã chọn (đọc VW-05) mà bảng ánh xạ chưa có, kèm số giao dịch; chỉ đọc. | VW-05; XF-14 bước 1 |
| BR-M09-083 | PHẢI | Sửa hoặc xoá ánh xạ không đổi hoá đơn đã ký. Nháp lấy `TaxRateType` mới khi lưu hoặc khi ký (BR-M09-040 điều kiện 5), nên nháp lập trước khi đổi ánh xạ không bị sai. Danh sách ánh xạ sắp theo `TaxRate` tăng dần, hiện đủ, không phân trang. | INV-01; BR-M09-040 |
| BR-M09-130 | PHẢI | Mã thuế gửi đi (D81): bộ chuyển đổi tự ánh xạ `TaxRateType` của dòng và của `EInvoiceTaxSummary` sang giá trị của nhà cung cấp, không có bảng ánh xạ riêng từng nhà cung cấp. `MINVOICE`: chuỗi số "0" cho `Percent0`, "5" cho `Percent5`, "8" cho `Percent8`, "10" cho `Percent10`, "-1" cho `KCT_KhongChiuThue`, "-2" cho `KKKNT_KhongKeKhai` theo ghi chú chép từ tài liệu M-Invoice trong mã của người dùng. `FAST`: số nguyên phần trăm 8 cho `Percent8` và 10 cho `Percent10`; các loại thuế suất khác chưa khai. `VIETTEL`: số 0 cho `Percent0`, 5 cho `Percent5`, 8 cho `Percent8`, 10 cho `Percent10`; `KCT_KhongChiuThue` và `KKKNT_KhongKeKhai` chưa khai. Loại thuế suất mà bộ chuyển đổi chưa khai giá trị gửi đi thì bước Ký chặn theo BR-M09-120 mục (6), không gửi giá trị đoán. [CẦN XÁC NHẬN: OQ-M09-038] | D81; DC-21; HD-1; HD-3 |

#### Luồng
Không áp dụng luồng chuẩn nào của mục 3 vì chức năng chỉ quản lý bảng ánh xạ. Luồng thêm ánh xạ khi lập hoá đơn bị chặn:

Luồng thêm ánh xạ từ thông báo thiếu.

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Kế toán | Ở M09-F01 gặp vướng `MUC_THUE_CHUA_ANH_XA`, bấm Mở Ánh xạ mức thuế | Hệ thống mở M09-F05 với khung Mức thuế chưa ánh xạ (BR-M09-082) |
| 2 | Kế toán | Bấm Thêm ánh xạ, nhập mức thuế và loại thuế suất, bấm Lưu | Hệ thống kiểm cặp hợp lệ và trùng (BR-M09-078, BR-M09-079); trùng hoặc sai cặp thì không lưu |
| 3 | Kế toán | Quay lại M09-F01 và lập lại | Mức đã ánh xạ thì qua; còn mức thiếu thì tiếp tục chặn |

#### Hậu điều kiện
Sau thêm hoặc sửa thành công: dòng ánh xạ có trong danh sách, mức thuế duy nhất trong khách sạn, cặp mức thuế và loại thuế suất hợp lệ. Sau xoá: dòng không còn, hoá đơn đã ký không đổi. Core có nhật ký của thao tác.

#### Nghiệm thu
AC-M09-089, AC-M09-090, AC-M09-091, AC-M09-092, AC-M09-093, AC-M09-094, AC-M09-095, AC-M09-096, AC-M09-108, AC-M09-109, AC-M09-190, AC-M09-256

#### Nguồn
`M12_PhapLyTuanThu.md` mục 1 điểm 4 (thuế suất tham số hoá); DB Phần B.7 (`EInvoiceItem.TaxRateType`, `EInvoiceTaxSummary`); DB Phần E (`ETaxRateType`); `M10_KeToanTaiChinh.md` mục 2 dòng 1 và 5 (công thức nối tiếp, làm tròn); hợp đồng XF-14 bước 1, GAP-17, DC-04, CR-07; D81 và hợp đồng 0.4.36: DC-21, HD-1, HD-3.

