---
id: F-02-15
name: Sao chép danh mục từ khách sạn khác
module: HotelConfig
module_no: 2
actor: QUAN_TRI — Quản trị viên
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §2.12 §4, doc/modules/MOD-02_cau-hinh-khach-san/04_F15_sao-chep-danh-muc-tu-khach-san-khac.md, XF-01 bước 11, CR-10, DC-12, DC-14, INV-05, D75, D89, D92, D93, A-10, A-57, A-59, A-60, A-65, A-97, Q-56]
tables:
  - sql-table/Hotel.sql | doc-ghi
  - sql-table/ServiceType.sql | doc-ghi
  - sql-table/Service.sql | doc-ghi
  - sql-table/TaxAndServiceCharge.sql | doc-ghi
  - sql-table/RoomType.sql | doc-ghi
  - sql-table/Product.sql | doc-ghi
  - sql-table/ProductsService.sql | doc-ghi
  - sql-table/HotelServiceBinding.sql | doc-ghi
  - sql-table/Unit.sql | chi-doc
  - sql-table/Transaction.sql | chi-doc
enums: [EServiceNature, EPaymentKind, EBillType, ETaxServiceChargeType, EBindingCode]
open: []
---

# F-02-15 — Sao chép danh mục từ khách sạn khác

> **Thuật ngữ:** «nhóm nguồn khách» (`PartnerGroup`) giữ trong đặc tả — **hiển thị: Nhóm đối tác** (dev chốt 2026-12-03, Q1 — `modules/Reservation/_session/decisions.md` #93; câu báo lỗi / nhật ký / tiêu đề cột xuất của BE đã đổi chữ, tên mã / mã lỗi / tên cột giữ nguyên).

## Mục tiêu
Cho quản trị viên dựng nhanh danh mục bán của một khách sạn mới bằng cách sao chép từ một khách sạn đã cấu hình cùng công ty: loại dịch vụ, dịch vụ, mức thuế và phí, loại phòng, sản phẩm và liên kết với dịch vụ, gán `BindingCode`. Thay cho nhập lại từng bản ghi và giữ mã giống nhau giữa các khách sạn để báo cáo dễ so sánh (XF-01 bước 11). Là tiện ích một lần của luồng 12, không có vòng đời; kết quả là các bản ghi danh mục ở khách sạn đích.

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO và có vai trò Quản trị viên (quyền theo `Controller/Action` ở SSO, A-09; luồng phẳng D12).
- Khách sạn đích là khách sạn đang mở trong hộp thoại cấu hình khách sạn: đã có `Id`, `Status` true và **chưa có giao dịch nào** (đếm bảng giao dịch qua DC-12; bảng `Transaction` của MOD-08 đã có ở `sql-table/`, A-70).
- Đã có ít nhất một khách sạn khác để chọn làm nguồn.
- Đơn vị tính là danh mục riêng từng khách sạn (A-97) và không thuộc năm nhóm sao chép: khách sạn đích nên có sẵn đơn vị tính cùng `Code` (quản trị viên tự tạo ở F-01-03); thiếu thì dòng dịch vụ, sản phẩm dùng đơn vị đó báo Lỗi (R-02-15-12).
- Nên làm trước khi tạo phòng và gán dịch vụ cấu hình. Nút nằm ở tab 1 của hộp thoại khách sạn (vỏ hộp thuộc chức năng quản lý khách sạn).

## Luồng chính
1. Người dùng mở khách sạn đích bằng Sửa, vào tab 1, bấm **Sao chép danh mục từ khách sạn khác**: hệ thống kiểm điều kiện đích; đã có giao dịch thì hiện thông báo và không mở hộp thoại.
2. Người dùng chọn khách sạn nguồn và ít nhất một trong năm nhóm; nút Xem trước mở khi đã chọn đủ.
3. Bấm **Xem trước**: hệ thống dựng bảng chỉ đọc, mỗi dòng nêu nhóm, `Code` nguồn và kết quả dự kiến (Sao, Bỏ qua, Lỗi kèm lý do) cùng tổng số dòng theo từng kết quả; không ghi gì.
4. Người dùng xem bảng rồi bấm **Sao chép**: hệ thống xử lý lần lượt từng nhóm và từng dòng theo thứ tự cố định của năm nhóm; mỗi dòng là một giao dịch riêng (ghi kèm `HotelId` đích, hoặc bỏ qua, hoặc báo lỗi); sản phẩm đã có được bù liên kết còn thiếu.
5. Xong mọi dòng: hệ thống hiện bảng kết quả từng dòng (không lưu) và nạp lại các tab 2, 5, 7 và mục Gán dịch vụ cấu hình của hộp thoại khách sạn.
6. Người dùng bấm **Đóng**: không có thao tác hoàn tác; muốn bỏ bản ghi vừa sao thì xoá hoặc Ngừng sử dụng từng bản ghi ở chức năng của nó.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-02-15-1 | Khách sạn đích là khách sạn đang mở, `Status` true và chưa có giao dịch: hệ thống gọi DC-12 cho khách sạn đích, lấy số lượng ở bảng giao dịch; lớn hơn 0 thì chặn cả lệnh, không sao chép gì, hiện "Khách sạn này đã có giao dịch, không sao chép danh mục được". Khách sạn đích Ngừng sử dụng thì chức năng không dùng được. | BR-M02-118, DC-12, AC-M02-147 |
| R-02-15-2 | Khách sạn nguồn PHẢI khác khách sạn đích; danh sách chọn nguồn gồm mọi khách sạn khác (kể cả khách sạn Ngừng sử dụng); khi core bật phân quyền chỉ liệt kê khách sạn thuộc tập đã gán cho người dùng; giai đoạn 1 luồng phẳng nên liệt kê mọi khách sạn. | BR-M02-118, INV-05, A-10, D12 |
| R-02-15-3 | Đọc khách sạn nguồn ngoài khách sạn đang mở là ngoại lệ có tên của quy tắc "chỉ xử lý khách sạn đang mở": nguồn chỉ đọc, KHÔNG ghi gì vào nguồn; mọi bản ghi mới mang `HotelId` của khách sạn đích. | BR-M02-001, BR-M02-002, BR-M02-122 |
| R-02-15-4 | Có năm nhóm sao chép, người dùng chọn ít nhất một (năm hộp chọn mặc định không chọn): (1) loại dịch vụ và dịch vụ; (2) mức thuế và phí; (3) loại phòng; (4) sản phẩm và liên kết với dịch vụ; (5) gán `BindingCode`. Xử lý theo thứ tự cố định của năm nhóm, trong nhóm (1) loại dịch vụ trước dịch vụ. | BR-M02-119 |
| R-02-15-5 | KHÔNG sao chép khu vực, tầng, phòng, khoá phòng, phòng thông nhau, ghi chú gắn phòng, kho, khách sạn và dữ liệu giao dịch; KHÔNG sao chép nhóm nguồn khách, đối tác và khách hàng của MOD-03 (MOD-03 phụ thuộc MOD-02 nên MOD-02 không ghi vào bảng của MOD-03; khách sạn đích tự tạo ở MOD-03). | BR-M02-119, D75, CR-06, OQ-M02-043 (đã đóng) |
| R-02-15-6 | Hệ thống KHÔNG tự thêm nhóm (1): nhóm (4) hoặc (5) cần dịch vụ có `Code` tương ứng ở khách sạn đích; thiếu dịch vụ thì dòng phụ thuộc ghi kết quả theo R-02-15-13 và R-02-15-15. | BR-M02-119 |
| R-02-15-7 | Chỉ bản ghi nguồn có `Status` true được sao (kể cả mức thuế và phí). | BR-M02-120, BR-M02-009 |
| R-02-15-8 | Với mỗi bản ghi nguồn có `Code`, tìm `Code` ở khách sạn đích theo cách so sánh của quy tắc mã duy nhất (không phân biệt hoa thường, bỏ khoảng trắng đầu cuối, tính cả bản ghi Ngừng sử dụng): đã có thì kết quả Bỏ qua, lý do "Mã đã tồn tại", KHÔNG sửa bản ghi đích. | BR-M02-120, BR-M02-005, CR-10 |
| R-02-15-9 | Chưa có `Code` ở đích mà `Name` đã có ở đích thì kết quả Lỗi, lý do "Tên đã tồn tại", không tạo. | BR-M02-120, BR-M02-006 |
| R-02-15-10 | Còn lại thì tạo bản ghi mới ở khách sạn đích với `HotelId` đích, `Status` true, bốn cột kiểm toán theo quy tắc chung (người đang đăng nhập), các cột còn lại sao nguyên từ nguồn (kể cả `Service.IsDiscountTrans` và `Service.RequirePaymentRef`), trừ cột tham chiếu được ánh xạ sang bản ghi của đích (`ServiceTypeId`, `UnitId`; R-02-15-12). | BR-M02-120, BR-M02-013, A-97 |
| R-02-15-11 | Mức thuế và phí không có `Code`: khoá tìm là cặp (`Type`, `Percentage`); đã có ở đích thì Bỏ qua với lý do "Mức này đã tồn tại". | BR-M02-120, BR-M02-087 |
| R-02-15-12 | Dịch vụ: `ServiceTypeId` ánh xạ qua `Code` của loại dịch vụ ở khách sạn đích; không tìm thấy loại thì dòng Lỗi "Loại dịch vụ [Code] chưa có ở khách sạn đích". `UnitId` (đơn vị tính theo khách sạn, A-97) ánh xạ qua `Code`: lấy `Code` của đơn vị ở nguồn, tìm ở khách sạn đích theo cách so mã của R-02-15-8, ghi `Id` của đơn vị đích; không tìm thấy thì dòng Lỗi "Đơn vị tính [Code] chưa có ở khách sạn đích"; đơn vị ở đích đã Ngừng sử dụng thì dòng Lỗi "Đơn vị tính đã ngừng sử dụng" (sản phẩm cũng vậy). Dịch vụ không có `UnitId` ở nguồn giữ trống. Lệnh KHÔNG tự tạo đơn vị tính ở đích. | BR-M02-121, BR-M02-150 (d), A-97 [AI đề xuất: ánh xạ theo `Code`, thiếu thì Lỗi, kiểm trạng thái ở đơn vị đích, không tự tạo] |
| R-02-15-13 | Loại dịch vụ đã có cùng `Code` ở đích KHÔNG bị sửa, nhưng trước khi ghi một dịch vụ thuộc loại đó hệ thống so thuộc tính khoá: `Nature`, `PaymentKind`, `RequireRoom` phải bằng nhau và loại đích phải `Status` true. Lệch thì mọi dịch vụ của loại đó ghi Lỗi nêu từng thuộc tính lệch kèm giá trị nguồn và đích ("Loại dịch vụ [Code] ở khách sạn đích khác thuộc tính: Nature (nguồn 1, đích 0)"); loại đích Ngừng sử dụng thì "Loại dịch vụ [Code] ở khách sạn đích đã ngừng sử dụng". KHÔNG ghi dịch vụ dưới loại sai; loại do chính lệnh này vừa tạo luôn khớp nên không phải so. | BR-M02-149, BR-M02-012 |
| R-02-15-14 | Với mỗi dịch vụ được ghi, máy chủ chạy lại các kiểm của thêm dịch vụ (BR-M02-061, 062, 063, 064, 065, 141, 142, 143, 144, 153, 154) trên dịch vụ đích; vi phạm thì dòng Lỗi nêu quy tắc bị vi phạm. `RequirePaymentRef` sao nguyên giá trị nguồn; dịch vụ đích không đủ điều kiện (BR-M02-143) thì máy chủ lưu false (BR-M02-144 điểm b). | BR-M02-149, BR-M02-146 |
| R-02-15-15 | Sản phẩm: sao `Code`, `Name`, `UnitId` (ánh xạ theo R-02-15-12), `Price`, `ImportPrice`, `MinimumInventory`, `MaximumInventory`, `UseWarehouse`; mỗi liên kết với dịch vụ ánh xạ qua `Code` dịch vụ ở đích (dịch vụ `BillType` BillItems, `Status` true); liên kết không ánh xạ được thì dòng liên kết Bỏ qua kèm `Code` dịch vụ thiếu; sản phẩm còn không liên kết nào thì dòng sản phẩm Lỗi theo BR-M02-073 và không tạo sản phẩm. | BR-M02-121, BR-M02-073 |
| R-02-15-16 | Bù liên kết khi chạy lại: sản phẩm đã có cùng `Code` ở đích giữ nguyên (Bỏ qua "Mã đã tồn tại"), nhưng mỗi liên kết mà nguồn có, dịch vụ đích cùng `Code` có (`BillType` BillItems, `Status` true) và đích chưa có dòng `ProductsService` thì được tạo bù và ghi thành dòng liên kết Đã sao. Chỉ thêm dòng nối, không sửa cột nào của `Product` (ngoại lệ có tên của quy tắc không sửa bản ghi đích). | BR-M02-150 (c) |
| R-02-15-17 | Gán `BindingCode`: với mỗi mã nguồn đã gán, tìm dịch vụ ở đích có cùng `Code` với dịch vụ nguồn đã gán; không có thì Bỏ qua "Khách sạn đích chưa có dịch vụ [Code]"; đích đã có dòng gán cho mã đó thì Bỏ qua "Mã đã được gán"; dịch vụ đích không thoả BR-M02-079, 089, 142, 147 hoặc 148 thì Lỗi nêu quy tắc bị vi phạm; còn lại ghi dòng `HotelServiceBinding`. | BR-M02-121, CF-01, INV-16 |
| R-02-15-18 | Khi nhóm (2) được chọn, sau khi xử lý các mức, hệ thống sao thêm `DefaultServiceCharge` và `DefaultTaxRate` của nguồn sang đích, mỗi giá trị chỉ khi nguồn không trống và đích có mức cùng `Type` và `Percentage` đang Sử dụng (mức vừa sao hoặc đã có). Mức chưa có hoặc Ngừng sử dụng ở đích thì giá trị của đích giữ nguyên, dòng ghi Bỏ qua "Mức [Type] [Percentage] chưa có ở khách sạn đích"; giá trị đích đã bằng nguồn thì Bỏ qua "Mức mặc định đã giống". Kết quả hiện hai dòng riêng "Thuế mặc định" và "Phí dịch vụ mặc định". | BR-M02-139, CF-42 |
| R-02-15-19 | Ngoại lệ có tên của quy tắc không sửa bản ghi đích: chỉ hai cột `DefaultServiceCharge`, `DefaultTaxRate` của chính khách sạn đích, kèm `UpdatedDate`, `UpdatedUser` và nhật ký của lõi; không ghi gì vào khách sạn nguồn. | BR-M02-139, BR-M02-122 |
| R-02-15-20 | Cột mới của hợp đồng 0.4.46: danh mục kho KHÔNG sao chép; `Service.WarehouseId` KHÔNG sao (dịch vụ gắn sản phẩm ở đích để trống kho xuất, nghĩa là Kho chính của đích); `Service.ValidFrom`, `Service.ValidTo`, `Service.IsDiscountTrans`, `Service.IsCash`, `Product.UseWarehouse` sao nguyên giá trị (kể cả mã giảm giá đã hết hiệu lực); tồn và biến động kho không sao chép. | BR-M02-174 (a, b), D93 |
| R-02-15-21 | Thuế suất: (từ 2026-11-22 `Service.TaxRate` tự do 0–100 — chỉ còn kiểm miền 0–100) dịch vụ nguồn có `TaxRate` ngoài 0–100 hoặc mức `Type` Tax có `Percentage` ngoài 0, 5, 8, 10 (dữ liệu tạo trước hợp đồng 0.4.46) ghi Lỗi "Thuế suất [x] không nằm trong 0, 5, 8, 10" và KHÔNG tạo ở đích; các dòng còn lại không bị ảnh hưởng; `DefaultTaxRate` của nguồn ngoài tập thì Bỏ qua theo lý do của R-02-15-18. | BR-M02-174 (c), BR-M02-163, D92 |
| R-02-15-22 | Mỗi dòng là một giao dịch riêng; một dòng Lỗi hoặc Bỏ qua KHÔNG làm hoàn lại dòng khác. Chạy lại cùng lệnh an toàn: dòng đã sao lần trước thành Bỏ qua "Mã đã tồn tại", không tạo trùng. Lệnh không phát sự kiện nào. | BR-M02-122, CR-10 |
| R-02-15-23 | Số dòng KHÔNG bị chặn bởi `MaxRoomsPerReservation` (CF-10): tập lớn hơn CF-10 dòng tự chia thành nhiều lô tối đa CF-10 dòng, mỗi lô chạy theo lô con `BatchChunkSize` (CF-11), đọc từ khách sạn đích. Kết quả không lưu ở bảng lô (`BatchOperation`) nào. | BR-M02-122, DC-14, AC-M02-157 |
| R-02-15-24 | Xem trước (chỉ đọc, KHÔNG ghi gì): mỗi dòng nêu nhóm, `Code` nguồn và kết quả dự kiến (Sao, Bỏ qua, Lỗi kèm lý do theo các quy tắc trên) cùng tổng số dòng theo từng kết quả; bảng phân trang 100 dòng. Kết quả thực tế có thể khác Xem trước nếu dữ liệu đổi giữa hai lần bấm. | BR-M02-150 (a) |
| R-02-15-25 | Nút Xem trước khoá khi chưa chọn khách sạn nguồn hoặc chưa chọn nhóm nào; nút Sao chép chỉ mở sau khi đã Xem trước và khoá khi bảng Xem trước không có dòng nào dự kiến Sao hoặc đang xử lý. Đổi khách sạn nguồn hoặc nhóm sau khi Xem trước thì phải Xem trước lại [AI đề xuất cho phần đổi lựa chọn]. | M02-F15 Hành động và nút; [AI đề xuất] |
| R-02-15-26 | Kết quả thực hiện chỉ hiện trên màn hình (nhóm, `Code` nguồn, Đã sao, Bỏ qua hoặc Lỗi kèm lý do), KHÔNG lưu ở bảng nào; muốn xem lại thì chạy lại cùng lệnh (mọi dòng đã sao hiện Bỏ qua, dòng Lỗi hiện lại). | BR-M02-150 (b), BR-M02-122 |
| R-02-15-27 | Chấp nhận sao lại bản ghi đã xoá thật ở đích: lệnh chỉ so với bản ghi còn tồn tại, bản ghi đã xoá thật không còn dấu vết nên được sao như bản ghi mới (Đã sao); KHÔNG lưu sổ ghi nhận dòng đã sao hay đã xoá. Bản ghi Ngừng sử dụng ở đích vẫn là Bỏ qua "Mã đã tồn tại". | BR-M02-160, OQ-M02-049 (đã đóng) |
| R-02-15-28 | Mọi bản ghi mới có `HotelId` đích; mọi tham chiếu ánh xạ nằm cùng khách sạn đích (loại dịch vụ của dịch vụ, đơn vị tính của dịch vụ và sản phẩm, dịch vụ của sản phẩm và của gán); máy chủ từ chối `HotelId` khác. | BR-M02-002, BR-M02-003, A-10, A-97 |
| R-02-15-29 | Mỗi bản ghi mới sinh nhật ký thao tác do lõi ghi; riêng hai cột mặc định của khách sạn đích cũng có nhật ký. Chức năng không có thao tác hoàn tác. | BR-M02-004, BR-M02-139 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất]. Hai phần: lỗi chặn cả lệnh và kết quả từng dòng (hiện ở bảng, không phải lỗi HTTP).

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Khách sạn đích đã có giao dịch | DEST_HAS_TRANSACTIONS | "Khách sạn này đã có giao dịch, không sao chép danh mục được"; không mở hộp thoại, không sao gì |
| Khách sạn đích Ngừng sử dụng | DEST_INACTIVE | Chức năng không dùng được (nút khoá, nêu lý do) |
| Chưa chọn khách sạn nguồn hoặc chưa chọn nhóm | SOURCE_OR_GROUP_REQUIRED | Nút Xem trước khoá; máy chủ từ chối kể cả gọi thẳng API |
| Nguồn trùng đích hoặc nguồn không thuộc tập đã gán | SOURCE_INVALID | Từ chối, không ghi |
| `Code` đã có ở đích (từng dòng) | SKIP_CODE_EXISTS | Bỏ qua "Mã đã tồn tại" / "Mức này đã tồn tại" |
| `Name` đã có ở đích mà `Code` chưa có (từng dòng) | NAME_EXISTS | Lỗi "Tên đã tồn tại" |
| Loại dịch vụ chưa có ở đích, lệch thuộc tính hoặc đã ngừng sử dụng (từng dòng) | TYPE_MISSING · TYPE_ATTR_MISMATCH · TYPE_INACTIVE | Lỗi nêu thuộc tính lệch; không ghi dịch vụ |
| Đơn vị tính cùng `Code` chưa có ở đích (từng dòng) | UNIT_MISSING [AI đề xuất] | Lỗi "Đơn vị tính [Code] chưa có ở khách sạn đích" [AI đề xuất câu chữ]; không tạo bản ghi |
| Đơn vị tính ở đích đã Ngừng sử dụng (từng dòng) | UNIT_INACTIVE | Lỗi "Đơn vị tính đã ngừng sử dụng" |
| Thuế suất ngoài 0, 5, 8, 10 (từng dòng) | TAX_RATE_OUT_OF_SET | Lỗi "Thuế suất [x] không nằm trong 0, 5, 8, 10" |
| Sản phẩm không còn liên kết nào sau ánh xạ (từng dòng) | PRODUCT_NO_LINK | Lỗi theo BR-M02-073; không tạo sản phẩm |
| Dịch vụ đích chưa có để gán hoặc liên kết (từng dòng) | SERVICE_MISSING | Bỏ qua kèm `Code` dịch vụ thiếu / "Khách sạn đích chưa có dịch vụ [Code]" |
| Đích đã có dòng gán cho mã (từng dòng) | BINDING_EXISTS | Bỏ qua "Mã đã được gán" |
| Dịch vụ đích vi phạm điều kiện gán (từng dòng) | BINDING_RULE_VIOLATION | Lỗi nêu quy tắc bị vi phạm |
| Mức mặc định của nguồn chưa có ở đích (từng dòng) | DEFAULT_RATE_MISSING | Bỏ qua "Mức [Type] [Percentage] chưa có ở khách sạn đích" |
| `HotelId` đích lệch khách sạn đang mở | CONTEXT_MISMATCH | Từ chối, không ghi |

## Phạm vi dữ liệu & quyền
- Phạm vi theo khách sạn đang mở (khách sạn đích): mọi bản ghi mới ghi vào khách sạn đích. Khách sạn nguồn chỉ đọc, là ngoại lệ có tên (INV-05); khi sau này bật phân quyền theo khách sạn thì danh sách nguồn giới hạn theo tập đã gán.
- Quyền theo `Controller/Action` ở SSO (A-09). Mã truy vết SRS (không dùng làm tên quyền): M02-F15-COPY (dùng chung cho Xem trước và Sao chép).

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `Hotel` | SELECT | nguồn: `Id`, `Code`, `Name`, `Status`, `DefaultServiceCharge`, `DefaultTaxRate`; đích: `Id`, `Status`, `MaxRoomsPerReservation`, `BatchChunkSize` |
| `Hotel` | UPDATE (đích) | `DefaultServiceCharge`, `DefaultTaxRate`, `UpdatedDate`, `UpdatedUser` — chỉ khi nhóm (2) được chọn |
| `ServiceType` | SELECT (nguồn, đích) · INSERT (đích) | `Code`, `Name`, `Nature`, `RequireRoom`, `PaymentKind`, `Status`; ghi thêm `HotelId`, bốn cột kiểm toán |
| `Service` | SELECT (nguồn, đích) · INSERT (đích) | `ServiceTypeId` (ánh xạ qua `Code` loại), `Code`, `Name`, `UnitId`, `Price`, `TaxRate`, `ServiceCharge`, `IsNET`, `BillType`, `IsAllowEditPrice`, `IsDiscountTrans`, `IsCash`, `RequirePaymentRef`, `ValidFrom`, `ValidTo`, `Status`; KHÔNG ghi `WarehouseId` |
| `TaxAndServiceCharge` | SELECT (nguồn, đích) · INSERT (đích) | `Type`, `Percentage`, `Status`, `HotelId`, bốn cột kiểm toán |
| `RoomType` | SELECT (nguồn, đích) · INSERT (đích) | `Code`, `Name`, `GuestNumber`, `Order`, `Status`, `HotelId`, bốn cột kiểm toán |
| `Product` | SELECT (nguồn, đích) · INSERT (đích) | `Code`, `Name`, `UnitId`, `Price`, `ImportPrice`, `MinimumInventory`, `MaximumInventory`, `UseWarehouse`, `Status`, `HotelId`, bốn cột kiểm toán |
| `ProductsService` | SELECT (nguồn, đích) · INSERT (đích) | `ProductId`, `ServiceId` (ánh xạ qua `Code` sản phẩm và dịch vụ); gồm dòng bù khi chạy lại |
| `HotelServiceBinding` | SELECT (nguồn, đích) · INSERT (đích) | `BindingCode`, `ServiceId` (ánh xạ qua `Code` dịch vụ), `HotelId`, bốn cột kiểm toán |
| `Unit` | SELECT (nguồn, đích) | nguồn: `Id`, `HotelId`, `Code` (lấy mã theo `UnitId` của bản ghi nguồn); đích: `Id`, `HotelId`, `Code`, `Status` — ánh xạ theo `Code`, kiểm còn Sử dụng; không ghi bảng này |
| Bảng giao dịch (`Transaction`, MOD-08) | SELECT COUNT qua DC-12 | bảng đã có ở `sql-table/` (A-70) — số giao dịch của khách sạn đích; lớn hơn 0 thì chặn cả lệnh; khai ở `tables:` là chỉ đọc |
| Nhật ký của lõi (`adm.Log`) | INSERT do lõi | Mỗi bản ghi mới và hai cột mặc định của khách sạn đích |

Không ghi vào khách sạn nguồn, không ghi vào bảng của MOD-03, không có bảng lưu kết quả, không phát sự kiện (nên không cần `EventOutbox`, A-55).

## Giao diện
[dev duyệt 2026-11-21] (Q-56, theo mặc định: chấp nhận điểm chung C1–C5 và các điểm đề xuất của từng bảng) Căn cứ: loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`form-dialog`, `confirm`, `wizard` trong `fe-ui-catalog.yaml`; `ux/kinds/form-dialog.md`, `confirm.md`, `wizard.md`, `list.md`); ô và cột lấy từ bảng Trường dữ liệu của SRS (`04_F15`). **SRS có mô tả bằng chữ** (nút ở tab 1, ô chọn khách sạn nguồn, năm hộp chọn nhóm, nút Xem trước và Sao chép, bảng Xem trước và kết quả phân trang 100 dòng, nút Đóng) **nhưng không có mockup hay hình vẽ**, nên bố cục là thiết kế mới của AI (D10).

**Về `wizard`.** Chức năng này đúng hình dạng quy trình nhiều bước phụ thuộc nhau của `wizard.md` (chọn → xem trước → thực thi → kết quả; việc có tác dụng phụ chỉ ở bước cuối; bước cuối cho xem lại tóm tắt trước khi thực thi). Nhưng `fe-ui-catalog.yaml` và `wizard.md` ghi: **hiện 0 module nghiệp vụ dùng `wizard`, `mat-stepper` chưa có wrapper `g-*`, và trước khi sinh phải xác nhận có consumer thật, nếu chưa thì ghi `CẦN QUYẾT` thay vì dựng**. Vì chức năng này sẽ là consumer đầu tiên, đề xuất mặc định **không dựng `wizard`** mà dùng **`form-dialog` dạng khối tuần tự** (một hộp, ba khối hiện lần lượt theo trạng thái), là thứ khung có sẵn và đúng với câu "việc làm được bằng một form thì không dùng wizard" của `wizard.md`; `wizard` ghi thành điểm `CẦN QUYẾT` UI-02-15-1.

**Màn và luồng.**
- Bấm nút `Sao chép danh mục từ khách sạn khác` ở tab 1 của hộp khách sạn (nút chỉ hiện khi khách sạn đã có `Id`; khoá và có tooltip "Khách sạn đã ngừng sử dụng" khi đích Ngừng sử dụng) → kiểm điều kiện đích: đã có giao dịch → M2 Thông báo chặn (`confirm`, `dialog-sm`, chỉ nút `Đóng`); còn lại → M1 Hộp sao chép (mở chồng trên hộp khách sạn).
- M1 (`form-dialog` dạng khối, `dialog-xl`) có ba khối hiện tuần tự: **A Chọn nguồn và nhóm** → bấm `Xem trước` → **B Xem trước** → bấm `Sao chép` → **C Kết quả**. Từ B có thể `Quay lại chọn` (về A, giữ lựa chọn). Từ C có thể `Xem trước lại` (về B với lựa chọn cũ).
- Không có màn xem riêng, không có danh sách (D11 không áp dụng: tiện ích một lần).

**M1 — Hộp sao chép (`dialog-xl`, có footer tự dựng).** Đầu hộp: tiêu đề "Sao chép danh mục vào {Tên khách sạn đích}". Thân và footer đổi theo khối:
- **Khối A.** Nhóm "Khách sạn nguồn": ô chọn có tìm "Khách sạn nguồn*" (mọi khách sạn khác; khách sạn Ngừng sử dụng có hậu tố "(ngừng sử dụng)"). Nhóm "Nội dung cần sao chép": năm hộp chọn (`checkbox`), mặc định không chọn — "Loại dịch vụ và dịch vụ", "Mức thuế và phí", "Loại phòng", "Sản phẩm và liên kết với dịch vụ", "Gán dịch vụ cấu hình"; một dòng chú thích: "Sản phẩm và Gán dịch vụ cần dịch vụ cùng mã ở khách sạn đích; chưa có thì dòng đó được bỏ qua — hãy chọn cả 'Loại dịch vụ và dịch vụ'." và "Không sao chép khu vực, tầng, phòng, khoá phòng, kho, nhóm nguồn khách, đối tác, khách hàng." Footer: `Xem trước` (chính; khoá tới khi chọn đủ nguồn và nhóm), `Đóng`.
- **Khối B — Xem trước.** Dải đếm theo kết quả dự kiến (pill có viền): Sao N · Bỏ qua N · Lỗi N. Bảng (có STT): Nhóm · Mã nguồn · Kết quả dự kiến · Lý do. Phân trang 100 dòng. Footer: `Sao chép` (chính; khoá khi không có dòng Sao hoặc đang xử lý), `Quay lại chọn`, `Đóng`.
- **Khối C — Kết quả.** Dải đếm: Đã sao N · Bỏ qua N · Lỗi N; cùng bảng như B nhưng cột Kết quả là Đã sao, Bỏ qua hoặc Lỗi; ghi chú "Kết quả này không được lưu; chạy lại để xem lại." Footer: `Đóng` (chính), `Xem trước lại`.
- Đang xử lý: nút `Sao chép` quay vòng và khoá, `Đóng` và `Quay lại chọn` khoá, không đóng được bằng Esc; hộp mở với `disableClose`. Xong khối C thì hộp khách sạn nạp lại các tab 2, 5, 7 và mục Gán dịch vụ cấu hình.

**M2 — Thông báo chặn** (`confirm`, `dialog-sm`, chỉ nút `Đóng`): "Khách sạn này đã có giao dịch, không sao chép danh mục được".

**Trạng thái và thông báo.** Chưa chọn nguồn hoặc nhóm: Xem trước khoá, chú thích dưới ô "Chọn khách sạn nguồn và ít nhất một nhóm". Xem trước rỗng (nguồn không có bản ghi `Status` true ở các nhóm đã chọn): "Không có bản ghi nào để sao chép" và `Sao chép` khoá. Lỗi dựng Xem trước hoặc lỗi chạy cả lệnh: `g-error-state` + "Thử lại". Thành công: toast `success` "Đã sao chép: N đã sao, N bỏ qua, N lỗi". Không có chế độ chỉ đọc.

**Hình phác (khối B).**
```
 M1  Sao chép danh mục vào KS Biển Xanh                                  [x]
 Khách sạn nguồn: KS Hải Đăng      [x] Loại dịch vụ và dịch vụ  [ ] Thuế và phí ...
 -- Xem trước --  Sao 41 | Bỏ qua 2 | Lỗi 2
 STT  Nhóm        Mã nguồn  Kết quả dự kiến  Lý do
  1   Loại DV     TM        Sao
  2   Dịch vụ     SV1       Bỏ qua           Mã đã tồn tại
  3   Dịch vụ     SV9       Lỗi              Tên đã tồn tại
  ...                                       (phân trang 100 dòng)
                                  [Quay lại chọn]  [Sao chép]  [Đóng]
```

**Điểm cần dev quyết** (dev đã duyệt cả bảng theo mặc định 2026-11-21, Q-56; điểm chung C1–C5 ở `decisions.md`)
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-02-15-1 | **Đã quyết theo mặc định (dev 2026-11-21, A-81).** Dùng `form-dialog` dạng khối tuần tự (A Chọn → B Xem trước → C Kết quả) trong một hộp `dialog-xl`, footer tự dựng; không dựng `wizard` vì khung chưa có consumer và `mat-stepper` chưa có wrapper `g-*` | Dựng `wizard` ba bước (`mat-stepper`, `[linear]`, bước cuối `[editable]="false"`, nút Tiếp theo / Quay lại / Sao chép): trở thành consumer đầu tiên, cần dev xác nhận và thêm wrapper ở lõi (việc của dev, không tự sửa `src/Core/FE`); chưa kiểm bằng gate nào |
| UI-02-15-2 | Hộp mở chồng cỡ `dialog-xl`, có footer; đóng bị khoá khi đang xử lý | Cỡ `2xl` cho bảng rộng hơn; hoặc hộp `fullscreen` không footer (nút ở đầu hộp): quá lớn cho sáu ô nhập |
| UI-02-15-3 | Xem trước và Kết quả trả **trọn trong phản hồi** của lệnh (kết quả không lưu, BR-M02-150 b) rồi **phân trang 100 dòng ở trình duyệt**; đây là ngoại lệ có tên của luật "không lọc, sắp xếp, phân trang phía client cho CRUD" của `list.md` vì kết quả không phải bản ghi CRUD và không có bảng lưu; số dòng bị giới hạn bởi số bản ghi nguồn | Phân trang ở máy chủ (DC-14) đòi lưu kết quả tạm theo lần chạy (trái "không lưu ở bảng nào") hoặc chạy lại truy vấn mỗi trang (kết quả có thể trôi) |
| UI-02-15-4 | Đích đã có giao dịch: chặn bằng hộp `confirm` `dialog-sm` chỉ nút `Đóng` trước khi mở M1; đích Ngừng sử dụng: nút ở tab 1 khoá kèm tooltip | Thông báo bằng toast `warn` (mất nhanh); hoặc ẩn hẳn nút khi đích Ngừng sử dụng (ít thông tin hơn) |
| UI-02-15-5 | Năm hộp chọn nhóm riêng, mặc định không chọn (đúng SRS); đổi nguồn hoặc nhóm sau khi Xem trước thì huỷ bảng Xem trước và khoá `Sao chép` tới khi Xem trước lại [AI đề xuất] | Giữ bảng Xem trước cũ khi đổi lựa chọn (nhanh hơn nhưng bảng có thể không khớp lựa chọn mới); thêm nút "Chọn tất cả" cho năm hộp |
| UI-02-15-6 | Không có Xuất Excel, không có nút "Sao chép danh sách lỗi" (SRS: không có xuất file; điểm chung C3) | Thêm "Sao chép danh sách lỗi" như hộp kết quả lô của khung (`BulkResultDialog`) hoặc `Xuất Excel` kết quả: thêm endpoint, kết quả vốn không lưu nên phải gửi lại cả bảng |
| UI-02-15-7 | Không có nút "Dừng" khi đang chạy (mỗi dòng một giao dịch, không hoàn tác, SRS không có đường huỷ giữa chừng) | Thêm nút "Dừng": cần cơ chế dừng lô ở máy chủ, các dòng đã ghi vẫn giữ |

## Còn mở
- Giao diện: dev đã duyệt theo mặc định ngày 2026-11-21 (A-67); M1, M2 và bảy điểm UI-02-15-1…7; riêng UI-02-15-1 là `CẦN QUYẾT` vì `wizard` chưa có consumer.
- [AI đề xuất, A-97] Đơn vị tính theo khách sạn: ánh xạ `UnitId` theo `Code` ở khách sạn đích, thiếu thì dòng Lỗi, không tự tạo (R-02-15-12). Tên khác nhau giữa hai đơn vị cùng `Code` không làm dòng lỗi.
- Ghi nhận để dev biết (không có mã câu hỏi): (a) bảng giao dịch ở MOD-08 đã có tệp `sql-table/` (A-70) và khai ở `tables:` là chỉ đọc; điều kiện "chưa có giao dịch" ghi ở Tác động bảng; việc đếm do DC-12 làm; (b) SRS hành động không nói nút ở tab 1 khoá hay ẩn khi khách sạn đích Ngừng sử dụng (chỉ tiền điều kiện `Status` true) — đang dùng "khoá kèm tooltip"; (c) BR-M02-122 nói số dòng tự chia lô (DC-14) còn BR-M02-150 (b) nói kết quả không lưu — nên chức năng KHÔNG dùng `BatchOperation` / `BatchOperationItem` của thao tác hàng loạt trên phòng, và phân trang kết quả theo UI-02-15-3.
