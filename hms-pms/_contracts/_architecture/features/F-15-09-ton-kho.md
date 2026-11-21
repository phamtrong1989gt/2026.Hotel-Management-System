---
id: F-15-09
name: Báo cáo tồn kho
module: Reporting
module_no: 15
actor: QUAN_LY — Quản lý khách sạn
trang_thai: de-xuat
ma: chua-sinh
sources: [16_NEW_BusinessFlow §2.13 §4, doc/modules/MOD-15_bao-cao-dashboard/04_F09_ton-kho.md, doc/modules/MOD-15_bao-cao-dashboard/01_quy-tac-chung.md, doc/modules/MOD-15_bao-cao-dashboard/05_du-lieu.md, doc/modules/MOD-15_bao-cao-dashboard/06_tich-hop.md, doc/modules/MOD-15_bao-cao-dashboard/07_nghiem-thu_F09.md, features/F-12-01-ton-kho-theo-san-pham.md, A-09, A-10, A-54, A-67, A-72, A-74, Q-70, BR-M15-001, BR-M15-003, BR-M15-004, BR-M15-005, BR-M15-006, BR-M15-007, BR-M15-008, BR-M15-010, BR-M15-011, BR-M15-012, BR-M15-013, BR-M15-014, BR-M15-015, BR-M15-016, BR-M15-073, BR-M15-074, BR-M15-075, BR-M15-076, BR-M15-077, BR-M15-078, INV-09, INV-20, GAP-09, GAP-18, OQ-M15-021, OQ-M15-043]
tables:
  - sql-table/TimeSystem.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
  - sql-table/Product.sql | chi-doc
  - sql-table/Unit.sql | chi-doc
  - sql-table/Warehouse.sql | chi-doc
  - sql-table/StockMovement.sql | chi-doc
  - sql-table/TransactionItem.sql | chi-doc
  - sql-table/Transaction.sql | chi-doc
enums: [EStockMovementType]
open: [Q-70, OQ-M15-021, OQ-M15-043]
---

# F-15-09 — Báo cáo tồn kho

## Mục tiêu
Cho người dùng xem tồn kho của các sản phẩm có bật kho ở MỘT khách sạn trong một kỳ: Tồn đầu kỳ, Nhập, Xuất, Điều chỉnh và Tồn cuối kỳ, kèm cảnh báo tồn âm, dưới mức tối thiểu hoặc vượt mức tối đa; có thể xem cộng các kho hoặc theo từng kho. Tồn là số TÍNH RA do khung nhìn VW-13 của MOD-12 trả (từ sổ biến động `StockMovement`), không phải số lưu và không nhập tay (INV-09). Bấm Tồn cuối kỳ của một sản phẩm mở danh sách biến động kho của sản phẩm trong kỳ.

Chức năng thuộc luồng 13 "Xem dữ liệu" (tệp luồng `16_NEW_BusinessFlow.md` mục 2.13 và §4, A-54): chỉ đọc, KHÔNG phải key quy trình, không đổi tồn. Đổi tồn là việc của MOD-12 (nhập kho, chuyển kho, ghi kho tự động, điều chỉnh theo phiếu kiểm kê); màn tra cứu tồn theo ngày tra của module Kho là F-12-01, còn báo cáo theo kỳ này thuộc MOD-15. MOD-15 không có bảng riêng (BR-M15-004, A-74): mọi số liệu đọc qua khung nhìn VW của module chủ. Xuất và In ghi nhật ký thao tác của lõi (BR-M15-013); Xem không ghi gì.

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO; khách sạn thuộc tập khách sạn được gán nếu lõi đã cấu hình (INV-05); luồng phẳng giai đoạn 1 nên vai trò quản trị có mọi quyền (A-09, D12).
- Khách sạn đã có dòng `TimeSystem` (ngày hệ thống D, VW-01); chưa có thì Xem khoá (R-15-09-5).
- Ô Khách sạn đã chọn; client gửi `HotelId` trong mỗi request (A-10).
- Bảng đã có (đọc qua VW): `TimeSystem`, `Hotel`, `Product`, `Unit`, `Warehouse`, `StockMovement`, `TransactionItem`, `Transaction`. Tồn tính ra và Tình trạng (VW-13) là kết quả khung nhìn của MOD-12, không phải bảng; cờ `Product.UseWarehouse` do F-02-11, danh mục kho do F-02-16.

## Luồng chính
1. Người dùng mở màn: giao diện hiện hàng lọc; ô Khách sạn tự chọn theo R-15-09-2; chưa chọn được thì báo cáo chưa chạy. Có khách sạn thì đọc D (VW-01) và đặt Từ ngày là ngày đầu của tháng chứa D, Đến ngày là D (R-15-09-6).
2. Người dùng chỉnh bộ lọc (Từ ngày, Đến ngày, Kho, Tìm kiếm, Chỉ hiện sản phẩm có cảnh báo) rồi bấm Xem. Giao diện kiểm ngày và từ khoá (R-15-09-6, R-15-09-7); sai thì báo dưới ô và không gửi.
3. Máy chủ kiểm lại mọi tham số, đối chiếu `HotelId` với tập đã gán và với mọi mã kho trong yêu cầu (R-15-09-3).
4. Máy chủ đọc `Product` của khách sạn qua VW-07 lấy sản phẩm cần xét và `Unit` qua VW-10 lấy tên đơn vị tính (R-15-09-16, R-15-09-19).
5. Máy chủ đọc VW-13: tồn tính ra tại hai ngày tra (ngày liền trước Từ ngày và Đến ngày) kèm Tình trạng tại Đến ngày (ô Kho trống: dạng tổng; ô Kho có chọn: dạng tồn theo từng kho với danh sách `WarehouseId`), cùng dạng tổng Nhập, Xuất, Điều chỉnh theo (sản phẩm, loại biến động) với `FromDate`, `ToDate` của kỳ (một truy vấn logic không phân trang) (R-15-09-10 đến R-15-09-15).
6. Máy chủ gán Nhập, Xuất, Điều chỉnh cho từng sản phẩm (loại không có dòng thì bằng 0), kiểm công thức Tồn cuối kỳ, gán Cảnh báo từ Tình trạng; áp ô Tìm kiếm và hộp Chỉ hiện sản phẩm có cảnh báo; sắp theo mã sản phẩm rồi mã kho, phân trang (R-15-09-13, R-15-09-17, R-15-09-20).
7. Giao diện hiện bảng, "Số liệu lúc" và ngày hệ thống D. Lỗi hoặc quá 60 giây ở bất kỳ truy vấn nào hoặc công thức tồn sai: hiện "Lỗi tính báo cáo, vui lòng thử lại." và KHÔNG hiện số nào (R-15-09-25).
8. Người dùng bấm con số Tồn cuối kỳ của một dòng: hộp thoại chi tiết hiện biến động kho của sản phẩm trong kỳ, phân trang; với mỗi trang máy chủ lấy `ReferenceTransactionItemId` của các dòng rồi đọc VW-05 theo danh sách tối đa 100 mã dòng chi tiết để ra mã giao dịch liên kết (R-15-09-21 đến R-15-09-23).
9. Xuất hoặc In: máy chủ chạy lại truy vấn với đúng bộ lọc của lần Xem gần nhất, kiểm trần dòng, ghi nhật ký thao tác của lõi rồi mới tạo tệp `.xlsx` hoặc mở bản xem trước in (R-15-09-27 đến R-15-09-29).

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-15-09-1 | Chức năng chỉ đọc: KHÔNG ghi dữ liệu nghiệp vụ, KHÔNG gọi lệnh ghi, KHÔNG nhận hay phát sự kiện (kể cả EV-13 cảnh báo tồn do MOD-12 phát), KHÔNG có bảng riêng và KHÔNG có bảng tồn nào được lưu hay sửa; một lần Xem, Xuất hoặc In không tạo, sửa, xoá bản ghi nào của PMS. Chức năng không thuộc key nên KHÔNG dùng enum `EProcessLogAction`. | BR-M15-004, BR-M15-076, A-54, A-74 |
| R-15-09-2 | Mỗi lần xem tính đúng MỘT khách sạn, chọn ở ô Khách sạn (bắt buộc), KHÔNG cộng gộp hai khách sạn. Mặc định: tập khách sạn xem được chỉ có một thì tự chọn; không thì khách sạn chọn gần nhất ở một báo cáo bất kỳ trong cùng phiên, miễn còn thuộc tập; chưa có thì để trống và chưa chạy. Danh sách gồm cả khách sạn Ngừng sử dụng (nhãn "Ngừng sử dụng"). Khi đổi khách sạn: ô Kho về trống, Từ ngày và Đến ngày về mặc định theo D của khách sạn mới; Tìm kiếm và hộp Chỉ hiện sản phẩm có cảnh báo giữ nguyên. | BR-M15-001, BR-M15-002, BR-M15-015, A-10 |
| R-15-09-3 | Máy chủ chặn truy cập chéo khách sạn ở mọi yêu cầu, kể cả gọi thẳng API. (a) `HotelId` ngoài tập đã gán: từ chối "Bạn không có quyền xem dữ liệu của khách sạn này." và KHÔNG trả dữ liệu. (b) Mã bản ghi mang trong yêu cầu (mã kho của ô Kho, mã sản phẩm của hộp chi tiết) không thuộc `HotelId` của yêu cầu: trả "Không tìm thấy dữ liệu." cho cả yêu cầu, KHÔNG bỏ riêng mã sai để chạy phần còn lại. Ẩn nút ở giao diện không thay được việc chặn này. | BR-M15-003, BR-M15-078, DC-02, INV-05, INV-16, A-10 |
| R-15-09-4 | Dữ liệu của module khác chỉ đọc qua khung nhìn do module chủ công bố: VW-01 (ngày hệ thống), VW-05 (mã giao dịch chứa dòng chi tiết bán hàng của hộp chi tiết), VW-07 (khách sạn, `Product`, `Warehouse`, tiêu đề Xuất và In), VW-10 (`Unit`), VW-13 (biến động, tồn tính ra, Tình trạng, dạng tổng Nhập, Xuất, Điều chỉnh). Tồn kho chỉ lấy từ VW-13; MOD-15 KHÔNG tự cộng lại tồn từ dòng thô và KHÔNG đọc bảng nội bộ của module khác. | BR-M15-005, BR-M15-074, CR-01, M4-20 |
| R-15-09-5 | Ngày hệ thống D của khách sạn đọc từ VW-01. Khách sạn chưa có ngày hệ thống: hiện "Khách sạn chưa có ngày hệ thống" và khoá nút Xem. Giờ hiển thị theo giờ Việt Nam UTC+7. | BR-M15-006, DC-01 |
| R-15-09-6 | Mặc định Từ ngày là ngày đầu của tháng chứa D và Đến ngày là D, nên Tồn cuối kỳ mặc định là tồn hiện tại. Giao diện kiểm theo thứ tự và báo lỗi đầu tiên gặp, ngay dưới ô, không chạy: ô ngày trống "Hãy chọn Từ ngày và Đến ngày", sai định dạng "Ngày không hợp lệ"; Từ ngày lớn hơn Đến ngày "Từ ngày phải nhỏ hơn hoặc bằng Đến ngày"; Đến ngày lớn hơn D "Tồn kho chỉ tính tới ngày hệ thống." (mỗi dòng biến động mang đúng ngày hệ thống lúc ghi, không có dòng đề ngày tương lai, INV-20); số ngày (Đến ngày trừ Từ ngày cộng 1) quá 366 "Khoảng ngày tối đa là 366 ngày". Máy chủ kiểm lại cùng điều kiện và cùng thông điệp. | BR-M15-073, BR-M15-006, BR-M15-007, INV-20, DC-01 |
| R-15-09-7 | Ô Tìm kiếm cắt khoảng trắng hai đầu, từ 2 đến 100 ký tự khi có nhập; ít hơn 2 ký tự thì báo "Từ khoá tối thiểu 2 ký tự" và không chạy; khớp một phần mã hoặc tên sản phẩm của danh sách sản phẩm đọc từ VW-07, không phân biệt hoa thường và dấu, ký tự thường (không đại diện); lọc làm ở máy chủ, KHÔNG truyền từ khoá cho VW-13; ô trắng là không lọc. | BR-M15-073, BR-M15-006 |
| R-15-09-8 | Hộp Chỉ hiện sản phẩm có cảnh báo (mặc định tắt) giữ các dòng có Tình trạng của VW-13 khác Bình thường (tức cột Cảnh báo khác trống); lọc ở máy chủ theo Tình trạng của VW-13. | BR-M15-073, BR-M15-076 |
| R-15-09-9 | Ô Kho chọn nhiều, tối đa 100 kho, liệt kê kho của khách sạn đang chọn đọc qua VW-07, gồm cả kho Ngừng sử dụng kèm nhãn "Ngừng sử dụng"; quá 100 kho hoặc mã kho ngoài miền bị từ chối "Tham số không hợp lệ". Ô trống nghĩa là mọi kho: tồn là tổng các kho, không có cột Kho, mỗi sản phẩm một dòng. Ô có chọn: mỗi (kho, sản phẩm) một dòng, có cột Kho. | BR-M15-074, BR-M15-015, BR-M15-006 |
| R-15-09-10 | Tồn của một sản phẩm tại hết ngày X là số tính ra do VW-13 trả theo ngày tra X (tổng `Quantity` loại Import (0) cộng tổng `Quantity` loại Adjustment (2, có dấu) trừ tổng `Quantity` loại Export (1, lưu số dương) của các biến động có `Date` không sau X). MOD-15 KHÔNG tự cộng lại tồn từ dòng thô. Tồn đầu kỳ là tồn VW-13 tại ngày tra liền trước Từ ngày; Tồn cuối kỳ là tồn VW-13 tại ngày tra Đến ngày. | BR-M15-074, INV-09, INV-20, XF-18 |
| R-15-09-11 | Nhập, Xuất, Điều chỉnh là các tổng theo kỳ đọc từ VW-13 dạng tổng theo (sản phẩm, loại biến động): tham số `FromDate`, `ToDate` bằng Từ ngày và Đến ngày của báo cáo (hai đầu tính cả, tối đa 366 ngày), KHÔNG nêu danh sách `ProductId` (mọi sản phẩm của khách sạn); một truy vấn logic KHÔNG phân trang, mỗi dòng kết quả là (`ProductId`, `Type`, `TotalQuantity`, `MovementCount`) cho mỗi cặp có ít nhất một dòng kho trong kỳ, tối đa ba dòng mỗi sản phẩm; `TotalQuantity` của Nhập (Import, 0) và Xuất (Export, 1) là số dương, của Điều chỉnh (Adjustment, 2) là tổng có dấu; loại không có dòng thì đọc là 0. MOD-15 cộng dồn vào từng sản phẩm, KHÔNG đọc từng dòng biến động của kỳ (kỳ 366 ngày của khách sạn lớn có hàng chục nghìn dòng Export). Dạng này KHÔNG trả tồn nên tồn và Tình trạng vẫn đọc ở dạng ngày tra. Nhập gồm cả dòng Import tự sinh khi huỷ giao dịch bán hoặc điều chỉnh số lượng âm. | BR-M15-074, BR-M15-007, D91, GAP-18, EStockMovementType |
| R-15-09-12 | Tồn cuối kỳ PHẢI bằng Tồn đầu kỳ cộng Nhập cộng Điều chỉnh trừ Xuất; sai thì báo "Lỗi tính báo cáo, vui lòng thử lại." và KHÔNG hiện số (phép kiểm cộng). VW-13 không có `ReadMark` nên các lần đọc VW-13 của một lần Xem không chung một giao dịch: phép kiểm công thức này cũng là chỗ bắt được dòng kho ghi chen giữa hai lần đọc, người dùng bấm Xem lại. | BR-M15-074, BR-M15-011, BR-M15-010 (b) |
| R-15-09-13 | Ô Kho có chọn: truyền danh sách `WarehouseId` cho VW-13 (dạng tồn theo từng kho và dạng tổng có chiều kho); công thức Tồn cuối kỳ áp cho từng dòng kho. Dòng Export của kho nguồn và dòng Import của kho đích của phiếu chuyển kho (`StockMovement.TransferId`) tính vào Xuất và Nhập của từng kho, nên ở dạng mọi kho Nhập và Xuất cùng tăng đúng số chuyển và Tồn cuối kỳ không đổi; MOD-15 KHÔNG dùng tham số tách dòng chuyển kho của VW-13 nên hiện đúng sổ biến động. | BR-M15-074, D93, hợp đồng 0.4.46, 0.4.47, OQ-M15-057 |
| R-15-09-14 | Khi ô Kho có chọn, báo cáo chỉ liệt kê cặp (kho, sản phẩm) có ít nhất một dòng `StockMovement` đến Đến ngày: kho đã chọn mà sản phẩm chưa có dòng nào ở đó thì KHÔNG hiện dòng 0 (Tồn đầu kỳ và Tồn cuối kỳ của dòng đó vô nghĩa). Ô Kho trống thì sản phẩm thuộc R-15-09-16 luôn có một dòng. | BR-M15-075, hợp đồng 0.4.47 |
| R-15-09-15 | Cột Kho (chỉ khi ô Kho có chọn) là `Warehouse.Name` theo `WarehouseId` của dòng (VW-07), kể cả kho Ngừng sử dụng; ô Kho trống thì không có cột này. | BR-M15-074, BR-M15-015 |
| R-15-09-16 | Báo cáo gồm sản phẩm của khách sạn (`HotelId`, đọc `Product` qua VW-07) thuộc một trong hai nhóm: có `UseWarehouse` true; hoặc `UseWarehouse` false nhưng Tồn cuối kỳ khác 0 hoặc có biến động trong kỳ (cờ tắt không hồi tố, dòng kho cũ giữ nguyên). Sản phẩm đã Ngừng sử dụng vẫn hiện khi Tồn cuối kỳ khác 0 hoặc có biến động trong kỳ, vì kho vẫn phải đối chiếu được. Sản phẩm không thuộc hai nhóm không có dòng. Thứ tự: `Product.Code` tăng dần, rồi `Warehouse.Code` tăng dần khi ô Kho có chọn. | BR-M15-075, GAP-18, XF-18 |
| R-15-09-17 | Cột Cảnh báo lấy Tình trạng mà VW-13 trả cho sản phẩm tại ngày tra Đến ngày, tính trên tồn của đúng tập kho mà dòng đang hiện (ô Kho trống: tồn cộng mọi kho; ô Kho có chọn: tồn của kho của dòng; ngưỡng là của sản phẩm): "Đã tắt theo dõi" khi `UseWarehouse` false; "Tồn âm" khi tồn nhỏ hơn 0 (bán không bị chặn khi thiếu tồn, GAP-09); "Dưới tối thiểu" khi `MinimumInventory` có giá trị và tồn nhỏ hơn nó; "Vượt tối đa" khi `MaximumInventory` có giá trị và tồn lớn hơn nó (theo thứ tự xét của MOD-12); "Bình thường" hiển thị trống. MOD-15 KHÔNG tự so tồn với `MinimumInventory` hay `MaximumInventory`, chỉ hiển thị cảnh báo, KHÔNG phát sự kiện và KHÔNG gửi thông báo. | BR-M15-076, GAP-09, EV-13, hợp đồng 0.4.40, 0.4.47 |
| R-15-09-18 | Cột Tồn tối thiểu và Tồn tối đa là `Product.MinimumInventory`, `Product.MaximumInventory` chỉ để xem, "-" khi không có giá trị; ngưỡng luôn là của sản phẩm, KHÔNG theo kho (INV-09), nên cùng một sản phẩm có thể "Dưới tối thiểu" ở một kho và Bình thường ở kho khác. Khi ô Kho có chọn, bảng có chú thích "Ngưỡng tồn tối thiểu và tối đa là của sản phẩm, không theo kho." | BR-M15-076, INV-09, OQ-M15-057 |
| R-15-09-19 | Đơn vị tính là `Unit.Name` của `Product.UnitId`, đọc qua VW-10 theo `Id` nên đơn vị đã Ngừng sử dụng vẫn hiện đúng tên; tên sản phẩm Ngừng sử dụng vẫn hiện ở dữ liệu cũ. Số lượng hiển thị tối đa ba chữ số thập phân, số âm có dấu trừ. Báo cáo KHÔNG có hàng Tổng (sản phẩm khác đơn vị không cộng được) và KHÔNG hiển thị giá vốn hay giá trị tồn (giá vốn và đa kho là điểm mở rộng EP-07); KHÔNG đọc `Product.Price`, `Product.ImportPrice`. | BR-M15-077, BR-M15-008, BR-M15-015, EP-07 |
| R-15-09-20 | Bảng chính phân trang, đếm và sắp xếp ở máy chủ theo DC-14: ba mức 20, 50, 100 dòng mỗi trang, mặc định 50, tối đa 100; hiện tổng số dòng khớp bộ lọc; KHÔNG có truy vấn trả toàn bộ. Máy chủ từ chối cỡ trang ngoài 20, 50, 100 bằng "Tham số không hợp lệ". | BR-M15-007, BR-M15-006, DC-14 |
| R-15-09-21 | Hộp thoại chi tiết (VIEW_DETAIL) mở khi bấm con số Tồn cuối kỳ của một dòng sản phẩm: liệt kê các dòng biến động kho của sản phẩm có `Date` trong khoảng đã chọn (và thuộc các kho của ô Kho khi có chọn), sắp theo `Date` rồi `Id` tăng dần, phân trang theo DC-14; con số khoá khi sản phẩm không có biến động nào trong khoảng. Yêu cầu chi tiết chạy qua luồng LF-M15-03 và máy chủ đối chiếu `HotelId` (R-15-09-3). | BR-M15-078, LF-M15-03, BR-M15-003 |
| R-15-09-22 | Cột của hộp chi tiết: Ngày (`Date`), Loại (Nhập, Xuất hoặc Điều chỉnh theo `Type`), Kho (tên theo `WarehouseId`, VW-07), Số lượng (`Quantity`), Ghi chú (`Note`), Giao dịch liên kết, Người ghi (tên người dùng của lõi theo `CreatedUser`), Thời điểm ghi (`CreatedDate`). Giao dịch liên kết là mã giao dịch chứa dòng chi tiết bán hàng mà dòng Export hoặc Import tự sinh liên kết tới; dòng nhập tay hoặc điều chỉnh kiểm kê hiện "-". Với mỗi trang chi tiết (tối đa 100 dòng) máy chủ lấy các `ReferenceTransactionItemId` của trang rồi đọc VW-05 lọc theo danh sách tối đa 100 mã dòng chi tiết bán hàng (điểm (d) của VW-05, truyền `ReadMark` của lần Xem) để lấy mã giao dịch, KHÔNG gọi từng dòng; lô rỗng thì không gọi. | BR-M15-078, BR-M15-010, XF-18, D91 |
| R-15-09-23 | Cột Ghi chú của hộp chi tiết là văn bản nhân viên gõ (`StockMovement.Note`), có thể chứa họ tên hoặc số điện thoại khách: chờ pháp chế. Mặc định đề xuất của SRS là hiện ở màn nhưng không xuất và không in; Xuất và In của F-15-09 chỉ lấy bảng chính (không gồm hộp chi tiết) nên không có cột này. Nhật ký thao tác không chứa giá trị ghi chú. | BR-M15-012, BR-M15-078, OQ-M15-043 |
| R-15-09-24 | Đọc nhất quán: các lần đọc VW-05 của hộp chi tiết dùng cùng `ReadMark` của lần Xem để trang sau không dịch dòng; `ReadMark` không hợp lệ bị VW-05 từ chối và báo như một truy vấn lỗi. VW-13 không có `ReadMark` (mỗi lần gọi đọc trạng thái tại lúc gọi), việc lệch giữa các lần đọc xử lý bằng phép kiểm công thức (R-15-09-12). | BR-M15-010, OQ-M15-041 |
| R-15-09-25 | Một truy vấn lỗi hoặc quá 60 giây cho một lần Xem hoặc một lần Xuất thì báo cáo hiện "Lỗi tính báo cáo, vui lòng thử lại." và KHÔNG hiện số nào của lần chạy đó, kể cả tổng một phần; hai nút Xuất và In khoá. Công thức tồn sai cũng báo lỗi này và máy chủ ghi nhật ký máy chủ (không phải nhật ký thao tác của lõi) tên phép kiểm, `HotelId`, bộ lọc và tối đa 20 sản phẩm gây lệch. 60 giây là hằng số giao diện. | BR-M15-011, OQ-M15-021 |
| R-15-09-26 | Báo cáo không đọc VW-09 hay VW-18 và không hiện thông tin khách; tên người ghi biến động là tên người dùng của lõi. Số liệu tồn không phải dữ liệu cá nhân. | BR-M15-012, BR-M15-160 |
| R-15-09-27 | Xuất lấy bảng chính đang xem, đúng bộ lọc của lần Xem gần nhất, mọi dòng khớp (không phân trang) tới trần 50,000 dòng; vượt thì KHÔNG tạo tệp, hiện "Kết quả vượt 50,000 dòng, hãy thu hẹp bộ lọc" và không ghi nhật ký. Tệp `.xlsx` có tiêu đề gồm `CompanyReportTitle1`, `CompanyReportTitle2`, `Name`, `Address`, `Logo` của khách sạn, tên báo cáo, bộ lọc, "Số liệu lúc" và người thực hiện. | BR-M15-014, OQ-M15-021 |
| R-15-09-28 | In dùng đúng bộ lọc của lần Xem gần nhất, lấy mọi dòng khớp tới trần 2,000 dòng; vượt thì KHÔNG mở bản in, hiện "Kết quả vượt 2,000 dòng, hãy thu hẹp bộ lọc". In mở bản xem trước in của trình duyệt với cùng tiêu đề như tệp Xuất. | BR-M15-014, OQ-M15-021 |
| R-15-09-29 | Mỗi lần Xuất hoặc In PHẢI sinh MỘT dòng nhật ký thao tác của lõi (`adm.Log`, A-67): người thực hiện, thời điểm, tên báo cáo, khách sạn (`DepartmentId`) và bộ lọc (khách sạn, Từ ngày, Đến ngày, Kho, Tìm kiếm, Chỉ hiện sản phẩm có cảnh báo), ghi TRƯỚC khi tạo tệp hoặc mở bản in. Không ghi được thì KHÔNG tạo tệp, KHÔNG mở bản in và hiện "Không ghi được nhật ký thao tác, vui lòng thử lại."; Xem không ghi nhật ký. Chuỗi hành động nhật ký ("Xuất báo cáo", "In báo cáo") và cách điền `ObjectType`, `ObjectId` là [AI đề xuất]. | BR-M15-013, A-67, D14, INV-14 |
| R-15-09-30 | Trang hiện "Số liệu lúc" (ngày giờ UTC+7 của lần đọc đầu tiên) và ngày hệ thống D. Xuất và In chạy lại truy vấn nên số của tệp hoặc bản in có thể khác lần Xem nếu dữ liệu đã đổi giữa hai lần; "Số liệu lúc" của tệp ghi đúng mốc của lần chạy lại. | BR-M15-010, BR-M15-014, LF-M15-02 |
| R-15-09-31 | Mã hành động SRS (chỉ để truy vết, không dùng làm tên quyền): `M15-F09-VIEW`, `M15-F09-VIEW_DETAIL`, `M15-F09-EXPORT`, `M15-F09-PRINT`. Core chưa cấu hình phân quyền thì mọi nút dùng được (luồng phẳng); MOD-15 không có hành động nhạy cảm. | BR-M15-016, A-09, D12 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất]. Thông điệp theo SRS.

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| `HotelId` ngoài tập khách sạn đã gán cho người dùng | HOTEL_FORBIDDEN [AI đề xuất] | "Bạn không có quyền xem dữ liệu của khách sạn này."; không trả dữ liệu |
| Mã kho hoặc mã sản phẩm trong yêu cầu thuộc khách sạn khác | NOT_FOUND [AI đề xuất] | "Không tìm thấy dữ liệu." cho cả yêu cầu; không bỏ riêng mã sai |
| Tham số ngoài miền (cỡ trang, quá 100 kho) | INVALID_PARAMETER [AI đề xuất] | "Tham số không hợp lệ"; không trả dữ liệu |
| Khách sạn chưa có ngày hệ thống | NO_TIME_SYSTEM [AI đề xuất] | "Khách sạn chưa có ngày hệ thống"; khoá nút Xem |
| Ô ngày trống, sai định dạng, Từ lớn hơn Đến, quá 366 ngày | DATE_INVALID [AI đề xuất] | Một trong các câu "Hãy chọn Từ ngày và Đến ngày", "Ngày không hợp lệ", "Từ ngày phải nhỏ hơn hoặc bằng Đến ngày", "Khoảng ngày tối đa là 366 ngày"; không chạy |
| Đến ngày lớn hơn ngày hệ thống | DATE_AFTER_SYSTEM_DATE [AI đề xuất] | "Tồn kho chỉ tính tới ngày hệ thống."; không chạy; máy chủ cũng từ chối |
| Từ khoá ít hơn 2 ký tự | KEYWORD_TOO_SHORT [AI đề xuất] | "Từ khoá tối thiểu 2 ký tự"; không chạy |
| Truy vấn lỗi, quá 60 giây, công thức tồn sai | REPORT_FAILED [AI đề xuất] | "Lỗi tính báo cáo, vui lòng thử lại."; không hiện số nào; khoá Xuất và In |
| Kho đã chọn mà sản phẩm chưa có dòng biến động ở kho đó | Không phải lỗi | Không hiện dòng 0 cho cặp (kho, sản phẩm) đó |
| Xuất quá 50,000 dòng | EXPORT_LIMIT [AI đề xuất] | "Kết quả vượt 50,000 dòng, hãy thu hẹp bộ lọc"; không tạo tệp; không ghi nhật ký |
| In quá 2,000 dòng | PRINT_LIMIT [AI đề xuất] | "Kết quả vượt 2,000 dòng, hãy thu hẹp bộ lọc"; không mở bản in |
| Lõi không ghi được nhật ký thao tác khi Xuất hoặc In | LOG_FAILED [AI đề xuất] | "Không ghi được nhật ký thao tác, vui lòng thử lại."; không tạo tệp; không mở bản in |
| Người dùng không có quyền xem, xem chi tiết, xuất hoặc in | FORBIDDEN [AI đề xuất] | Ẩn hoặc khoá nút; gọi thẳng API bị từ chối |

## Phạm vi dữ liệu & quyền
- Người dùng thấy tồn của mọi sản phẩm và kho của MỘT khách sạn đã chọn mỗi lần; không thấy khách sạn khác dù gọi thẳng API (A-10, INV-05). Khi lõi chưa cấu hình phân quyền (luồng phẳng, D12) danh sách khách sạn gồm mọi khách sạn.
- Tác nhân: tệp luồng §4 ghi `QUAN_LY` (người xem chính, chốt ở GĐ 4, A-54); SRS ghi Quản lý kho là người dùng chính; F-12-01 (cùng nguồn VW-13) gán `QUAN_LY_KHO`. Luồng phẳng nên chưa lệch hành vi.
- Quyền theo `Controller/Action` ở SSO (A-09), chức năng không thuộc key nên tên quyền chưa có ở tệp luồng; đề xuất `Reporting/StockReportIndex` (xem), `Reporting/StockReportDetail` (hộp chi tiết biến động), `Reporting/StockReportExport`, `Reporting/StockReportPrint` [AI đề xuất]. Mã truy vết SRS (không dùng làm tên quyền): M15-F09-VIEW, M15-F09-VIEW_DETAIL, M15-F09-EXPORT, M15-F09-PRINT.
- Cột Ghi chú ở hộp chi tiết có thể chứa thông tin cá nhân nhập tay, chờ pháp chế (R-15-09-23).

## Tác động bảng
Chức năng không ghi bảng PMS nào. Mọi truy vấn kèm `HotelId`.

| Bảng | Thao tác | Cột |
|---|---|---|
| `TimeSystem` | SELECT | `HotelId`, `Date` (VW-01: ngày hệ thống D) |
| `Hotel` | SELECT | `Id`, `Code`, `Name`, `Status`, `Address`, `CompanyReportTitle1`, `CompanyReportTitle2`, `Logo` (VW-07: ô Khách sạn, tiêu đề Xuất và In) |
| `Product` | SELECT | `Id`, `HotelId`, `Code`, `Name`, `UnitId`, `MinimumInventory`, `MaximumInventory`, `UseWarehouse`, `Status` (VW-07; KHÔNG đọc `Price`, `ImportPrice`) |
| `Unit` | SELECT | `Id`, `Name` (VW-10, tra theo `Id` nên có cả đơn vị Ngừng sử dụng) |
| `Warehouse` | SELECT | `Id`, `HotelId`, `Code`, `Name`, `IsActive` (VW-07: ô Kho, cột Kho) |
| `StockMovement` | SELECT | `Id`, `HotelId`, `ProductId`, `WarehouseId`, `TransferId`, `Type`, `Quantity`, `Date`, `ReferenceTransactionItemId`, `Note`, `CreatedDate`, `CreatedUser` (không đọc trực tiếp: qua VW-13 tồn tính ra tại ngày tra kèm Tình trạng, dạng tổng Nhập, Xuất, Điều chỉnh, danh sách biến động của hộp chi tiết) |
| `TransactionItem` | SELECT | `Id`, `TransactionId` (VW-05 điểm (d): nối dòng kho với giao dịch bán của hộp chi tiết) |
| `Transaction` | SELECT | `Id`, `HotelId` (VW-05: mã giao dịch chứa dòng chi tiết bán hàng; `ReadMark` của lần Xem) |
| `adm.Log` (lõi) | INSERT | Chỉ khi Xuất hoặc In: người thực hiện, thời điểm, hành động, `ObjectType`, `DepartmentId` (khách sạn), bộ lọc; không ghi khi Xem |

Chức năng KHÔNG đọc `StockCount`, `StockCountLine`, `StockTransfer`, `StockSetting` (báo cáo phiếu kiểm kê là F-15-12) và không có bảng của đợt sau.

## Giao diện
[AI đề xuất — chờ dev duyệt, Q-70] Căn cứ: loại màn, cỡ, hàng lọc, bảng chỉ xem phân trang, hộp chi tiết và trạng thái lấy từ khung FE (`analytics-dashboard` khuôn «xuất sổ / thống kê», `readonly-table paging: true` và `detail-dialog` trong `fe-ui-catalog.yaml`; `ux/kinds/analytics-dashboard.md`, `ux/kinds/list.md`, `ux/kinds/detail-dialog.md`, `ux/ux-global.md`); bộ lọc, cột, nhãn và thông điệp lấy từ bảng Hành động, Trường dữ liệu và quy tắc BR-M15-073 đến BR-M15-078 của SRS (`04_F09_ton-kho`) và AC-M15-075 đến AC-M15-080, 103, 228, 235, 242, 249. **SRS chỉ mô tả bằng chữ, không có mockup** (bản cũ chưa có báo cáo này), nên bố cục chi tiết là thiết kế mới của AI (D10). Khung FE chưa có mẫu báo cáo «bảng tồn theo kỳ có hộp chi tiết»; chưa kiểm template nào khớp hoàn toàn (D4): M1 mượn khuôn xuất sổ / thống kê, phương án thay thế là `list` (UI-15-09-6).

**Màn và luồng.** M1 Báo cáo tồn kho (TRANG chỉ đọc, `analytics-dashboard` mượn khuôn, nằm trong nhóm menu Báo cáo) → bấm con số Tồn cuối kỳ của một dòng → M2 Hộp biến động kho của sản phẩm (`detail-dialog` cỡ `xl`, chỉ đọc) → `Đóng` về M1. Xuất → tải `.xlsx` bảng chính; In → bản xem trước in bảng chính. Không có màn thêm, sửa, xoá, không hộp xác nhận. Không có màn xem riêng của sản phẩm: M2 là lối xem chi tiết duy nhất (D11).

**M1 — Màn Báo cáo tồn kho.** Đầu trang: tiêu đề "Báo cáo tồn kho" kèm tên khách sạn; bên phải `Xuất` và `In` (viền, có chữ), khoá khi báo cáo chưa chạy hoặc đang lỗi (UI-15-09-2, UI-15-09-3). Hàng lọc (MỘT hàng flex-wrap, ô cỡ `sm`):

| Ô | Nhãn | Loại ô | Bắt buộc | Ghi chú |
|---|---|---|---|---|
| `HotelId` | Khách sạn | chọn một | có | kèm "Ngừng sử dụng"; tự chọn theo R-15-09-2 |
| `FromDate` | Từ ngày | ngày | có | mặc định ngày đầu tháng chứa D |
| `ToDate` | Đến ngày | ngày | có | mặc định D; không lớn hơn D |
| `WarehouseIds` | Kho | chọn nhiều (tối đa 100) | không | kèm "Ngừng sử dụng"; trống là mọi kho cộng gộp; về trống khi đổi khách sạn |
| `Keyword` | Tìm kiếm | ô chữ 2 đến 100 ký tự | không | khớp mã hoặc tên sản phẩm (UI-15-09-9) |
| `WarningOnly` | Chỉ hiện sản phẩm có cảnh báo | hộp chọn | có (mặc định tắt) | giữ dòng có Cảnh báo |
| — | `Xem` (nút chính) · `Đặt lại bộ lọc` (nút icon) | nút | — | `Xem` khoá khi chưa chọn khách sạn, chưa có ngày hệ thống hoặc đang chạy (UI-15-09-1) |

Dưới hàng lọc: dòng "Số liệu lúc [giờ] · Ngày hệ thống [D]" (UI-15-09-5), rồi bảng kết quả (`readonly-table`, `paging: true`, máy chủ phân trang 50 dòng, chọn 20, 50, 100; chiều cao lấp phần còn lại của trang). 8 cột hiện mặc định (UI-15-09-7): STT · Sản phẩm (tên đậm; dòng phụ: mã · đơn vị tính; khi ô Kho có chọn thêm "· [Kho]") · Tồn đầu kỳ · Nhập · Xuất · Điều chỉnh · Tồn cuối kỳ (số căn phải, gạch chân khi bấm được, UI-15-09-8) · Cảnh báo (pill; dòng phụ "Tối thiểu [n] · Tối đa [n]", "-" khi không có). Số lượng căn phải, tối đa ba chữ số thập phân, số âm có dấu trừ; pill Cảnh báo: "Tồn âm" đỏ, "Dưới tối thiểu" cam, "Vượt tối đa" xanh dương, "Đã tắt theo dõi" xám có biểu tượng, "Bình thường" để trống (chữ kèm biểu tượng, không dựa riêng màu). KHÔNG có hàng Tổng. Khi ô Kho có chọn, chú thích dưới bảng: "Ngưỡng tồn tối thiểu và tối đa là của sản phẩm, không theo kho."

Trạng thái: chưa chọn khách sạn: `g-empty-state` "Chọn khách sạn để xem báo cáo"; khách sạn chưa có ngày hệ thống: `g-note` "Khách sạn chưa có ngày hệ thống", nút Xem khoá; rỗng sau khi chạy: "Không có sản phẩm khớp bộ lọc" kèm nút `Đặt lại bộ lọc` khi bộ lọc khác mặc định; lỗi: xem UI-15-09-4; lỗi ô ngày hiện ngay dưới ô.

**M2 — Hộp biến động kho của sản phẩm.** `detail-dialog` cỡ `xl`, chỉ đọc, mở từ con số Tồn cuối kỳ (UI-15-09-10). Header: tên sản phẩm và mã. Dải thông tin gọn (`ct-info`): Đơn vị tính · Từ ngày — Đến ngày · Kho (hoặc "Mọi kho") · Tồn đầu kỳ · Tồn cuối kỳ. Bảng phân trang (`readonly-table`, 50 dòng, sắp `Date` rồi `Id` tăng dần): STT · Ngày · Loại (pill Nhập, Xuất, Điều chỉnh) · Kho · Số lượng · Giao dịch liên kết (mã, hoặc "-") · Người ghi (dòng phụ: Thời điểm ghi) · Ghi chú (UI-15-09-11). Footer chỉ có nút `Đóng` (hộp `xl` có footer). Lỗi đọc hộp: `g-error-state` trong hộp kèm `Thử lại`.

**Hình phác (M1 và M2).**
```
 M1  Báo cáo tồn kho · KS Demo                                           [Xuất] [In]
 Khách sạn [KS Demo v] Từ [01/11/2026] Đến [21/11/2026] Kho [Tất cả kho v] Tìm [.....] [ ] Chỉ hiện có cảnh báo  [Xem] (↺)
 Số liệu lúc 21/11/2026 08:30 · Ngày hệ thống 21/11/2026
 STT Sản phẩm                   Tồn đầu  Nhập     Xuất    Điều chỉnh  Tồn cuối   Cảnh báo
  1  Bia 333 lon                  9.000  100.000   40.000    -2.000     67.000    (Dưới tối thiểu)
     BIA333 · Lon                                                                Tối thiểu 70 · Tối đa -
  2  Nước suối                   20.000   10.000   35.000    -5.000    -10.000    (Tồn âm)
 Tổng 118 sản phẩm                                                         Trang 1/3  50 dòng
 M2 (xl)  Biến động kho · Bia 333 lon (BIA333)
  Lon · 01/11/2026 — 21/11/2026 · Mọi kho · Tồn đầu 9.000 · Tồn cuối 67.000
  STT Ngày        Loại      Kho        Số lượng  Giao dịch liên kết  Người ghi (thời điểm)   Ghi chú
   1  05/11/2026  (Xuất)    Kho chính   30.000   GD-001234           Lan (05/11 14:02)       -
                                                                                      [Đóng]
```

**Điểm cần dev quyết**
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-15-09-1 | Điểm chung của báo cáo MOD-15 — bộ lọc: hàng lọc trên cùng (một hàng, ô cỡ `sm`) gồm ô Khách sạn (chọn một, bắt buộc, kèm nhãn "Ngừng sử dụng"), các ô lọc của báo cáo, nút `Xem` (chính) và nút icon `Đặt lại bộ lọc`; báo cáo chỉ chạy khi bấm `Xem`, ô ngày sai báo ngay dưới ô | Tự chạy khi đổi ô lọc: ít thao tác hơn nhưng mỗi lần đổi chạy lại nhiều khung nhìn (tải nặng) và lệch SRS ("bấm Xem") |
| UI-15-09-2 | Điểm chung của báo cáo MOD-15 — Xuất: nút `Xuất` (viền, có chữ) ở đầu trang, khoá khi chưa chạy hoặc đang lỗi; máy chủ tạo `.xlsx` trong cùng yêu cầu và trình duyệt tải về (khoá nút, toast "Đang tạo tệp…"), không lưu tệp | Tạo tệp ở nền rồi báo khi xong: không chặn màn nhưng phải lưu tệp tạm, ngoài SRS (OQ-M15-021 chọn trần số dòng, không chạy nền) |
| UI-15-09-3 | Điểm chung của báo cáo MOD-15 — In: nút `In` (viền, có chữ) cạnh `Xuất`, mở bản xem trước in của trình duyệt từ một khuôn in riêng của báo cáo; khung FE chưa có tiền lệ trang in (chưa kiểm) | In ra tệp PDF do máy chủ dựng: giữ nguyên bố cục nhưng cần bộ dựng PDF; khung FE đã gỡ `report-viewer` vì CSP chặn khung nhúng |
| UI-15-09-4 | Điểm chung của báo cáo MOD-15 — trạng thái rỗng, lỗi, đang tải: lần đầu `g-skeleton` ở bảng (riêng dải ô số vẽ đủ ô rồi điền); tải lại giữ dữ liệu cũ kèm vạch tiến trình; rỗng "Không có dữ liệu trong khoảng đã chọn" kèm hàng tổng bằng 0; lỗi `g-error-state` "Lỗi tính báo cáo, vui lòng thử lại." kèm `Thử lại` và KHÔNG hiện số nào của lần chạy; chưa chọn khách sạn: "Chọn khách sạn để xem báo cáo" | Báo lỗi bằng toast rồi để màn trống: gọn hơn nhưng người dùng dễ bỏ sót và không có nút `Thử lại` |
| UI-15-09-5 | Điểm chung của báo cáo MOD-15 — bố cục: báo cáo là TRANG trong menu Báo cáo (không hộp thoại), đầu trang là tiêu đề + tên khách sạn + `Xuất`, `In`, rồi hàng lọc, rồi khối kết quả cuộn tự nhiên; giữ dòng "Số liệu lúc [giờ] · Ngày hệ thống [D]" vì SRS đòi (BR-M15-010 (c)), chỉ bỏ vế "không thời gian thực" mà khuôn FE cấm | Bỏ dòng "Số liệu lúc" cho khớp khuôn FE: trái SRS và người dùng không biết số lấy lúc nào |
| UI-15-09-6 | M1 là TRANG mượn khuôn «xuất sổ / thống kê» của `analytics-dashboard` (hàng lọc, `readonly-table paging: true`, bộ lọc ở khối `form` chung, cột không khai `find`); chưa kiểm template khớp hoàn toàn | `list` với `g-table-template`: có sẵn phân trang, sắp, cấu hình cột và tìm ở tiêu đề cột (luật L4) nhưng ô Từ ngày, Đến ngày, Kho là tham số báo cáo chứ không phải lọc cột; cùng cách F-12-01 dùng cho tra cứu tồn |
| UI-15-09-7 | Gộp 11 cột của SRS xuống 8 cột hiện mặc định: Mã sản phẩm, Tên sản phẩm, Đơn vị tính, Kho vào một cột Sản phẩm (tên đậm, dòng phụ mã · đơn vị · kho); Tồn tối thiểu và Tồn tối đa vào dòng phụ của Cảnh báo; Xuất ra đủ từng cột riêng | Tách đủ 12 cột (có cột Kho): cuộn ngang, khó đọc; hoặc ẩn bớt cột Nhập, Xuất mặc định: mất số liệu chính của báo cáo |
| UI-15-09-8 | Con số Tồn cuối kỳ gạch chân, bấm được để mở M2 (đúng SRS: "con số Tồn cuối kỳ"); khoá (không gạch chân) khi sản phẩm không có biến động trong kỳ, kèm `title` giải thích | Thêm cột tác vụ có nút icon `Xem biến động` ở cuối dòng: dễ thấy hơn nhưng thêm cột và lệch SRS |
| UI-15-09-9 | Ô Tìm kiếm là ô riêng ở hàng lọc (tham số của báo cáo, chạy khi bấm `Xem`, 2 ký tự trở lên) | Ô tìm ở tiêu đề cột Sản phẩm theo luật L4 (khớp mã và tên, như F-12-01): đúng khuôn danh sách nhưng chạy ngay khi gõ Enter, tách khỏi nút `Xem` và lệch SRS |
| UI-15-09-10 | M2 là hộp `detail-dialog` `xl` riêng của báo cáo (đúng SRS: hộp thoại chi tiết, mã hành động VIEW_DETAIL), thân là bảng tự dựng phân trang kiểu `readonly-table paging: true` vì `child-grid` của khung FE dành cho bảng con 1-N của bản ghi cha | Liên kết sang Sổ biến động kho của module Kho (F-12-02) đã lọc theo sản phẩm và khoảng ngày: tái dùng màn có sẵn, không viết thêm hộp, nhưng khác module và quyền (người xem báo cáo chưa chắc có quyền kho) và lệch SRS |
| UI-15-09-11 | Cột Ghi chú trong M2 có hiện ở màn (ngoài Xuất và In, vì F-15-09 không xuất hộp chi tiết); chờ pháp chế (OQ-M15-043) nên hiện theo mặc định của SRS | Ẩn cột Ghi chú cả ở màn cho tới khi pháp chế xác nhận: an toàn hơn nhưng mất ngữ cảnh của dòng nhập tay hoặc điều chỉnh |
| UI-15-09-12 | Pill Cảnh báo có chữ và biểu tượng (không dựa riêng màu); "Bình thường" để trống đúng SRS; dòng phụ Tối thiểu, Tối đa luôn hiện để người xem thấy ngưỡng | Cột Tồn tối thiểu và Tồn tối đa riêng (ẩn mặc định, bật được trong cấu hình cột): đúng SRS hơn nhưng thêm cột |

## Còn mở
- Giao diện: chờ dev duyệt (Q-70); chưa có nhãn `[dev duyệt …]`.
- OQ-M15-021 (SRS) — ba hằng số do người viết SRS đề xuất: trần Xuất 50,000 dòng, trần In 2,000 dòng, 60 giây cho một lần Xem hoặc Xuất (R-15-09-25, R-15-09-27, R-15-09-28); mặc định đang dùng: chọn trần số dòng, không chạy nền, không lưu tệp; đổi khi đo thực tế.
- OQ-M15-043 (SRS) — pháp chế: cột Ghi chú văn bản tự do ở hộp chi tiết (R-15-09-23, UI-15-09-11): mặc định đang dùng là hiện ở màn, không xuất, không in; chưa áp thành quy tắc cứng.
- Ngoài `open:` nhưng ghi để theo dõi: OQ-M15-057 (ô Kho, Tình trạng theo từng kho, ngưỡng của sản phẩm không theo kho) đã đóng ở SRS, đã áp ở R-15-09-13, R-15-09-17, R-15-09-18. Mọi số tồn và Tình trạng là số của VW-13 (MOD-12) nên điểm mở của F-12-01 về tồn theo ngày tra (OQ-M12-007, OQ-M12-014) nếu đổi thì báo cáo này đổi theo, MOD-15 không tự tính lại.
- Tác nhân: tệp luồng ghi `QUAN_LY`, SRS ghi Quản lý kho, F-12-01 ghi `QUAN_LY_KHO`; không đổi hành vi ở luồng phẳng, chốt lại khi bật phân quyền (A-54). Tên chức năng lấy "Báo cáo tồn kho" theo tệp luồng §4 (SRS ghi "Tồn kho") để phân biệt với F-12-01 "Tồn kho theo sản phẩm".
- Tên quyền `Reporting/StockReportIndex`, `Reporting/StockReportDetail`, `Reporting/StockReportExport`, `Reporting/StockReportPrint` và chuỗi hành động nhật ký Xuất, In là [AI đề xuất], chốt ở GĐ 6.
