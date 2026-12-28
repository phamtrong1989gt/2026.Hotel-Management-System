---
id: F-02-11
name: Sản phẩm và liên kết với dịch vụ
module: HotelConfig
module_no: 2
actor: QUAN_LY_KHO — Quản lý kho
trang_thai: chot
ma: da-sinh
sources: [16_NEW_BusinessFlow §4, doc/modules/MOD-02_cau-hinh-khach-san/04_F11_san-pham-va-lien-ket-voi-dich-vu.md, A-10, A-59, A-60, A-62, A-65, A-97]
tables:
  - sql-table/Product.sql | doc-ghi
  - sql-table/ProductsService.sql | doc-ghi
  - sql-table/Service.sql | chi-doc
  - sql-table/Unit.sql | chi-doc
  - sql-table/Warehouse.sql | doc-ghi
  - sql-table/TransactionItem.sql | chi-doc
  - sql-table/StockMovement.sql | chi-doc
  - sql-table/StockCountLine.sql | chi-doc
  - sql-table/StockTransfer.sql | chi-doc
enums: [EBillType]
open: []
---

# F-02-11 — Sản phẩm và liên kết với dịch vụ

## Mục tiêu
Quản lý hàng hoá bán kèm của MỘT khách sạn (ví dụ bia, nước ngọt trong Minibar) và gắn mỗi sản phẩm vào một hoặc nhiều dịch vụ có `BillType` 1 (BillItems) qua bảng nối `ProductsService`. Sản phẩm mang cờ dùng kho (`UseWarehouse`) để MOD-12 biết sản phẩm nào cần theo dõi tồn. MOD-02 không ghi tồn kho.

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO và có vai trò Quản lý kho (quyền theo `Controller/Action` ở SSO, A-09; luồng phẳng D12: vai trò quản trị có tất cả quyền).
- Khách sạn đang mở đã có `Id` (tab 7 hết khoá); client gửi `HotelId` trong mỗi request (A-10).
- Để liên kết, khách sạn phải có ít nhất một dịch vụ `BillType` 1 đang Sử dụng (F-02-10). Sản phẩm là cấu hình độc lập với cây khu vực, tầng, loại phòng; khách sạn không bán hàng hoá vật lý thì bỏ qua chức năng này.
- Đơn vị tính đang Sử dụng của khách sạn đang mở ở MOD-01 (đọc qua VW-10; danh mục riêng theo khách sạn, A-97). Không có dữ liệu khởi tạo sản phẩm.

## Luồng chính
**Xem danh sách** (M02-F11-VIEW)
1. Người dùng mở tab "Mặt hàng": hệ thống hiện trang đầu danh sách sản phẩm của khách sạn đang mở, sắp theo `Code` tăng dần [theo mặc định OQ-M02-022 của SRS].
2. Người dùng tìm theo tiêu đề cột, lọc Trạng thái (Tất cả, Sử dụng, Ngừng sử dụng), đổi trang / số dòng hoặc bấm tiêu đề cột: máy chủ trả trang mới kèm tổng số dòng. Mỗi dòng hiện tên các dịch vụ liên kết; sản phẩm không còn liên kết nào hiện nhãn "Chưa gắn dịch vụ".

**Thêm** (M02-F11-ADD)
1. Người dùng bấm Thêm mới: hộp thoại trống, công tắc Trạng thái bật, ô Theo dõi tồn kho chưa chọn; ô nhiều lựa chọn Dịch vụ liên kết chỉ liệt kê dịch vụ `BillType` 1, đang Sử dụng, cùng khách sạn.
2. Nhập các trường; biểu tượng hợp lệ báo đủ / thiếu; nút Lưu khoá khi chưa hợp lệ.
3. Bấm Lưu: máy chủ kiểm khách sạn, bắt buộc, độ dài, miền giá, ngưỡng tồn, `UseWarehouse`, danh sách dịch vụ (ít nhất một), rồi trùng `Code` và `Name`; có lỗi thì hiện dưới đúng trường, không ghi.
4. Hợp lệ: ghi `Product` cùng các dòng `ProductsService` trong MỘT giao dịch; nếu `UseWarehouse` là true mà khách sạn chưa có kho nào thì tạo thêm kho "Kho chính" trong cùng giao dịch (dự phòng); điền `CreatedDate` / `CreatedUser`, lõi ghi nhật ký; đóng hộp thoại và nạp lại danh sách.

**Sửa** (M02-F11-EDIT)
1. Bấm Sửa trên một dòng: hệ thống nạp lại bản ghi mới nhất theo `Id` (không còn thì báo "Dữ liệu không tồn tại") rồi mở hộp thoại; `Price`, `ImportPrice`, `UseWarehouse` hiện chỉ đọc (đổi bằng luồng Đổi giá, giá nhập và theo dõi tồn kho); `UnitId` khoá khi sản phẩm còn tham chiếu.
2. Đổi trường khác, thêm hoặc bớt dịch vụ liên kết, bấm Lưu: kiểm như khi thêm, loại trừ chính bản ghi; vẫn phải còn ít nhất một dịch vụ liên kết.
3. Nếu công tắc Trạng thái đổi từ bật sang tắt và sản phẩm có tham chiếu: hiện cảnh báo nêu số lượng theo từng bảng, người dùng xác nhận mới ghi, từ chối thì giữ hộp thoại sửa.
4. Ghi `Product` và thay đổi `ProductsService` trong một giao dịch, điền `UpdatedDate` / `UpdatedUser`, lõi ghi nhật ký, đóng hộp thoại, nạp lại danh sách.

**Đổi giá, giá nhập và theo dõi tồn kho** (M02-F11-EDIT_PRICING)
1. Bấm Đổi giá, giá nhập và theo dõi tồn kho trên dòng sản phẩm đã có `Id`: hộp thoại nhỏ mở với giá trị hiện tại của `Price`, `ImportPrice`, `UseWarehouse`.
2. Nhập giá trị mới rồi bấm Lưu: kiểm hợp lệ theo miền giá; nút Lưu khoá khi chưa hợp lệ hoặc chưa đổi giá trị nào; hệ thống hiện "Giá và việc theo dõi tồn kho mới chỉ áp dụng cho giao dịch phát sinh sau khi lưu" và hỏi xác nhận.
3. Xác nhận: ghi giá trị mới, điền `UpdatedDate` / `UpdatedUser`, ghi nhật ký đổi trường cho mỗi trường đổi (một dòng `adm.Log` mỗi trường, Q-58 → A-67); nếu `UseWarehouse` đổi từ false sang true thì hiện nhắc "Hãy nhập tồn đầu kỳ cho sản phẩm này ở màn «Phiếu nhập kho» (chọn kho nhập)" (không chặn, không ghi dữ liệu kho). Từ chối xác nhận hoặc không đổi giá trị nào thì không ghi.

**Xoá** (M02-F11-DELETE)
1. Bấm Xoá trong hộp thoại sửa: hệ thống gọi hàm đếm tham chiếu (DC-12).
2. Có tham chiếu: chặn "Không thể xoá vì đã có N bản ghi khác sử dụng", giữ bản ghi; người dùng chỉ có thể tắt công tắc Trạng thái (kèm cảnh báo số lượng).
3. Không có tham chiếu: hộp thoại xác nhận; xác nhận thì xoá thật cùng các dòng `ProductsService` của sản phẩm, lõi ghi nhật ký, đóng hộp thoại, nạp lại danh sách; từ chối thì giữ hộp thoại sửa.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-02-11-1 | Mọi truy vấn và lệnh mang `HotelId` của khách sạn đang mở; máy chủ từ chối bản ghi của khách sạn khác (kể cả gọi thẳng API). `HotelId` không đổi sau khi tạo. Sản phẩm, đơn vị tính và dịch vụ liên kết phải cùng `HotelId`. | BR-M02-001, BR-M02-002, BR-M02-003, A-10, A-97 |
| R-02-11-2 | `Code` bắt buộc, tối đa 50 ký tự; `Name` bắt buộc, tối đa 200 ký tự; máy chủ bỏ khoảng trắng đầu và cuối rồi mới kiểm và lưu. | BR-M02-005, BR-M02-006, BR-M02-151 |
| R-02-11-3 | `Code` và `Name` duy nhất vĩnh viễn theo `HotelId`, không phân biệt hoa thường, sau khi bỏ khoảng trắng đầu và cuối, kể cả sản phẩm đã Ngừng sử dụng (ràng buộc duy nhất thường, không lọc theo `Status`). Mã hoặc tên của sản phẩm đã xoá thật được dùng lại; của sản phẩm chỉ Ngừng sử dụng thì không. | BR-M02-005, BR-M02-006, BR-M02-007, A-60 |
| R-02-11-4 | Trùng `Code` hoặc `Name` thì từ chối lưu, hiện lỗi ngay dưới đúng trường ("Mã đã tồn tại" / "Tên đã tồn tại"), không ghi; khi sửa, kiểm trùng loại trừ chính bản ghi đang sửa. | BR-M02-008 |
| R-02-11-5 | `UnitId` bắt buộc, chỉ nhận đơn vị tính đang Sử dụng của cùng khách sạn (VW-10); đơn vị tính của khách sạn khác bị từ chối ở mọi đường ghi (kể cả nhập Excel và gọi thẳng API). | BR-M02-072, A-97, A-84 |
| R-02-11-6 | `UnitId` là thuộc tính khoá theo DC-12: đổi `UnitId` khi sản phẩm còn bản ghi tham chiếu (DC-12 đếm qua danh sách tham chiếu logic (bảng, cột) do nền tảng đăng ký, A-60: không có khoá ngoại vật lý; hiện gồm `TransactionItem`, `StockMovement`, `StockCountLine`, `StockTransfer`) bị chặn "Không thể đổi vì đã có N bản ghi khác sử dụng" kèm danh sách bảng và số lượng; sản phẩm chưa có tham chiếu đổi tự do. Đổi `Name` của đơn vị tính còn tham chiếu do MOD-01 cảnh báo và yêu cầu xác nhận. | BR-M02-157, DC-12, INV-09, A-60 [AI đề xuất: cách viết DC-12 theo A-60, soát chéo Q-73] |
| R-02-11-7 | `Price` (giá bán) và `ImportPrice` (giá nhập tham khảo) bắt buộc, là số nguyên đồng từ 0 đến 9.999.999.999.999; số lẻ, số âm hoặc vượt trần bị từ chối "Giá phải là số nguyên đồng từ 0 đến 9.999.999.999.999", không ghi, ở giao diện lẫn máy chủ. `Price` 0 được phép (hàng tặng). | BR-M02-072, BR-M02-151, DC-11 |
| R-02-11-8 | `MinimumInventory` và `MaximumInventory` không bắt buộc, là số từ 0, tối đa 2 chữ số thập phân; khi có cả hai thì `MaximumInventory` không nhỏ hơn `MinimumInventory`, vi phạm thì từ chối "Tồn tối đa không được nhỏ hơn tồn tối thiểu". | BR-M02-072, BR-M02-151, OQ-M02-020 (đã đóng) |
| R-02-11-9 | `UseWarehouse` bắt buộc chọn Có hoặc Không khi thêm, KHÔNG có giá trị điền sẵn; chưa chọn mà bấm Lưu thì hiện "Chọn Có hoặc Không cho ô Theo dõi tồn kho" dưới ô và không ghi; máy chủ từ chối lệnh thêm không mang `UseWarehouse` với cùng thông điệp và không ghi. Lệnh sửa thường không mang `UseWarehouse` (cột chỉ đổi bằng `M02-F11-EDIT_PRICING`). | BR-M02-074, BR-M02-164, D92 |
| R-02-11-10 | `UseWarehouse` true nghĩa là MOD-12 ghi dòng kho khi bán và cho nhập kho thủ công; false nghĩa là sản phẩm bán được nhưng không có dòng kho. Cờ nằm ở `Product`, `Service` chỉ liên kết sản phẩm; MOD-02 không ghi tồn kho, biến động, kiểm kê hay chuyển kho. | BR-M02-074, GAP-18, BR-M02-173 |
| R-02-11-11 | Khi lưu sản phẩm có `UseWarehouse` true ở khách sạn chưa có dòng `Warehouse` nào (dự phòng cho dữ liệu nạp ngoài MOD-02), hệ thống tạo kho `KHO_CHINH` tên "Kho chính", `IsActive` true trong cùng giao dịch của lần lưu; tạo kho lỗi thì không lưu sản phẩm. | BR-M02-164, BR-M02-169 |
| R-02-11-12 | Sản phẩm PHẢI liên kết với ít nhất một dịch vụ khi lưu; mọi dịch vụ trong `ServiceIds` phải có `BillType` 1, `Status` true và cùng khách sạn. Thiếu liên kết thì từ chối "Chọn ít nhất một dịch vụ cho sản phẩm", không ghi. Mỗi liên kết là một dòng `ProductsService`. | BR-M02-073, INV-16 |
| R-02-11-13 | `Product` và các dòng `ProductsService` ghi trong MỘT giao dịch (thêm, sửa, xoá). `ProductsService` là bảng nối thuần: không có `Id`, không có `HotelId`, không có cột kiểm toán; thừa hưởng phạm vi khách sạn từ `Product`; dòng nối không tính vào số đếm tham chiếu của DC-12. | BR-M02-011, BR-M02-002, BR-M02-010, BR-M02-013 |
| R-02-11-14 | Gỡ liên kết một dịch vụ (bỏ chọn trong `ServiceIds` rồi Lưu) là xoá dòng `ProductsService`, không ảnh hưởng lịch sử: giao dịch đã ghi lưu sẵn tên và giá sản phẩm tại thời điểm bán; vẫn phải còn ít nhất một liên kết. | BR-M02-077, BR-M02-073 |
| R-02-11-15 | Sản phẩm có cột `Status` (thêm mới, mặc định true). Sản phẩm Ngừng sử dụng bị ẩn khỏi danh sách chọn khi ghi giao dịch bán mới, vẫn hiển thị đúng ở giao dịch và kho đã ghi; tắt `Status` là cách duy nhất cho sản phẩm đã được tham chiếu. | BR-M02-075, BR-M02-009, OQ-M02-001 |
| R-02-11-16 | `Price`, `ImportPrice` và `UseWarehouse` của sản phẩm đã có chỉ đổi qua hành động `M02-F11-EDIT_PRICING` (khi thêm mới nhập bình thường ở ADD); lệnh sửa thường KHÔNG mang ba trường này [AI đề xuất]. Giao dịch đã ghi giữ snapshot giá (INV-08). | BR-M02-111, INV-08 |
| R-02-11-17 | Trước khi lưu ở `M02-F11-EDIT_PRICING` hệ thống hiện "Giá và việc theo dõi tồn kho mới chỉ áp dụng cho giao dịch phát sinh sau khi lưu" và hỏi xác nhận; không bắt buộc nhập lý do. Hành động là hành động nhạy cảm: có mã quyền riêng. Mỗi trường đổi giá trị ghi vào `adm.Log` của lõi MỘT dòng (Q-58 → A-67): `Action` mang "trường: giá trị cũ → giá trị mới", `ObjectType` / `ObjectId` là chức năng / bản ghi, `DepartmentId` là khách sạn (A-56), thời điểm và người thực hiện do lõi điền; không đổi giá trị thì không ghi. | BR-M02-111, INV-21 |
| R-02-11-18 | Khi `M02-F11-EDIT_PRICING` đổi `UseWarehouse` từ false sang true và lưu thành công, hệ thống hiện nhắc nhập tồn đầu kỳ ở màn «Phiếu nhập kho» (chọn kho nhập); nhắc không chặn và không ghi dữ liệu kho. Đổi từ true sang false không nhắc (và bị chặn khi còn tồn khác 0 — R-02-11-30). | BR-M02-112, GAP-18, XF-18, dev chốt 2026-11-26 (chữ người dùng «phân hệ Kho») |
| R-02-11-19 | Xoá: đếm tham chiếu (DC-12) trước; sản phẩm chỉ xoá thật khi không còn bản ghi nào tham chiếu (DC-12 đếm qua danh sách tham chiếu logic (bảng, cột) do nền tảng đăng ký, A-60; hiện gồm `TransactionItem`, `StockMovement`, `StockCountLine`, `StockTransfer`); đếm lớn hơn 0 thì chặn "Không thể xoá vì đã có N bản ghi khác sử dụng" và chỉ cho Ngừng sử dụng; đếm bằng 0 thì hiện hộp thoại xác nhận rồi xoá thật, xoá cả dòng `ProductsService` của sản phẩm. | BR-M02-076, BR-M02-010, BR-M02-011, A-60 [AI đề xuất: cách viết DC-12 theo A-60, soát chéo Q-73] |
| R-02-11-20 | Ngừng sử dụng sản phẩm có tham chiếu được phép, kèm cảnh báo nêu số lượng theo từng bảng; chỉ lưu khi người dùng xác nhận, từ chối thì không ghi. Mỗi dòng ghi thêm phần đang mở (dev 2026-12-28): giao dịch thuộc đơn Booked hoặc In-house; dòng kiểm kê thuộc phiếu Nháp hoặc Chờ duyệt; biến động kho và phiếu chuyển không có phần đang mở. | BR-M02-076, BR-M02-010, A-241 |
| R-02-11-21 | Sản phẩm không còn dòng `ProductsService` (dịch vụ liên kết cuối bị xoá) hiện nhãn "Chưa gắn dịch vụ" ở danh sách; sản phẩm đó sửa được nhưng Lưu bị chặn theo R-02-11-12 cho tới khi chọn lại ít nhất một dịch vụ. | BR-M02-157, BR-M02-070 |
| R-02-11-22 | Bốn cột kiểm toán của `Product`: `CreatedDate`, `CreatedUser` tự điền khi tạo (người đang đăng nhập); `UpdatedDate`, `UpdatedUser` để trống tới lần sửa đầu tiên rồi tự điền ở mỗi lần sửa; người dùng không nhập. `CreatedUser` luôn có giá trị (dữ liệu nạp ghi 0). | BR-M02-013, A-59 |
| R-02-11-23 | Mỗi thao tác thêm, sửa, xoá, đổi giá sinh nhật ký thao tác do lõi ghi cùng giao dịch với bản ghi. | BR-M02-004, Q-08 CO-7 |
| R-02-11-24 | Danh sách phân trang, tìm, lọc Trạng thái, sắp xếp và đếm tổng ở máy chủ: mặc định 50 dòng, tối đa 100 dòng mỗi trang [AI đề xuất, theo BR-M01-040]; thứ tự mặc định `Code` tăng dần. | LF-M02-01, OQ-M02-022, [AI đề xuất] |
| R-02-11-25 | Xuất Excel (`POST /Export`, quyền riêng `Export`): toàn bộ sản phẩm khớp bộ lọc và tìm kiếm đang áp trong khách sạn đang mở, cùng các cột của lưới M1 cộng Ngày tạo, Ngày sửa; có «Xuất đã chọn». | dev chốt 2026-11-26 (gen-module 16 19 20 24: «chốt hết theo đề xuất») |
| R-02-11-26 | Nhập Excel (quyền `Edit`, khung nhập của lõi): chỉ THÊM mới vào khách sạn đang mở; kiểm toàn bộ trước, báo lỗi theo số dòng, xác nhận mới ghi; mỗi dòng áp ĐÚNG mọi quy tắc của thao tác Thêm (kể cả R-02-11-9: ô Theo dõi tồn kho trống là lỗi), nhập được giá bán và giá nhập như khi Thêm; ô tham chiếu (đơn vị tính, dịch vụ) theo `Code`, tra trong khách sạn đang mở. | dev chốt 2026-11-26 (gen-module 16 19 20 24: «chốt hết theo đề xuất»), A-97 |
| R-02-11-27 | Ô chọn dòng và menu «Hành động (N)»: Xuất đã chọn, Đặt Sử dụng, Đặt Ngừng sử dụng, Xoá hàng loạt; xử lý từng dòng, mỗi dòng áp quy tắc của thao tác đơn (xoá: đếm tham chiếu theo R-02-11-19), kết quả từng dòng ở bảng kết quả hàng loạt. | dev chốt 2026-11-26 (gen-module 16 19 20 24: «chốt hết theo đề xuất») |
| R-02-11-28 | Hành động đổi giá, giá nhập, cờ dùng kho (`M02-F11-EDIT_PRICING`) có quyền riêng `Product/EditPricing`; có hộp xác nhận theo R-02-11-17; lệnh Sửa thường không đổi ba trường này. | dev chốt 2026-11-26 (gen-module 16 19 20 24: «chốt hết theo đề xuất») |
| R-02-11-29 | Mã (`Code`) KHÔNG đổi được sau khi tạo (dev 2026-12-09 «các danh mục cần toàn vẹn dữ liệu, không sửa xoá vô tội vạ dẫn đến mất số liệu báo cáo»): máy chủ TỪ CHỐI lệnh Sửa mang `Code` khác mã đang lưu (so sau khi bỏ khoảng trắng đầu và cuối, phân biệt hoa thường) bằng "Mã không đổi được sau khi tạo" dưới ô `Code`, không ghi gì; hộp Sửa khoá ô Mã (biểu tượng khoá). Tạo nhầm mã thì Ngừng sử dụng, hoặc Xoá khi chưa có tham chiếu, rồi tạo bản ghi mới. | dev 2026-12-09, A-60 |
| R-02-11-30 | Tắt `UseWarehouse` (true → false) bằng `M02-F11-EDIT_PRICING` KHÔNG được khi tồn của sản phẩm khác 0 ở BẤT KỲ kho nào của khách sạn (dev 2026-12-09, toàn vẹn danh mục: tắt cờ khi còn tồn làm tồn kho và báo cáo kho mất đối chiếu). Tồn = Σ Nhập − Σ Xuất + Σ Điều chỉnh có dấu của `StockMovement` mọi ngày, kể cả kho đã Ngừng sử dụng; tồn ÂM cũng là khác 0. Máy chủ TỪ CHỐI bằng "Còn tồn ở kho <tên kho> (<số lượng>); hãy xuất hoặc điều chỉnh tồn về 0 trước khi tắt Theo dõi tồn kho" [AI đề xuất câu chữ] dưới ô `UseWarehouse`, không ghi gì; kiểm trong CÙNG giao dịch ghi (SERIALIZABLE). Bật false → true không bị chặn. | dev 2026-12-09, BR-M02-112, R-02-11-16 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất]. Thông điệp theo SRS.

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Trường bắt buộc trống (`Code`, `Name`, `UnitId`, `Price`, `ImportPrice`) | REQUIRED | "[Tên trường] không được để trống" dưới trường, không ghi |
| Vượt độ dài | LENGTH | "Mã tối đa 50 ký tự" / "Tên tối đa 200 ký tự", không ghi |
| Trùng `Code` hoặc `Name` | DUPLICATE | "Mã đã tồn tại" / "Tên đã tồn tại" dưới đúng trường, không ghi |
| `Price` hoặc `ImportPrice` lẻ, âm hoặc quá trần | PRICE_RANGE | "Giá phải là số nguyên đồng từ 0 đến 9.999.999.999.999", không ghi |
| Ngưỡng tồn âm, quá 2 chữ số thập phân, hoặc tối đa nhỏ hơn tối thiểu | INVENTORY_RANGE | "Tồn tối đa không được nhỏ hơn tồn tối thiểu" / "[Tên trường] phải từ 0 và tối đa 2 chữ số thập phân", không ghi |
| Thêm mà chưa chọn `UseWarehouse` | USE_WAREHOUSE_REQUIRED | "Chọn Có hoặc Không cho ô Theo dõi tồn kho", không ghi |
| Không có dịch vụ liên kết | SERVICE_REQUIRED | "Chọn ít nhất một dịch vụ cho sản phẩm", không ghi |
| Dịch vụ liên kết không phải `BillType` 1, không đang Sử dụng hoặc khác khách sạn | SERVICE_INVALID | Từ chối, không ghi [thông điệp do AI soạn, SRS chưa nêu] |
| Đổi `UnitId` khi sản phẩm còn tham chiếu | UNIT_LOCKED | "Không thể đổi vì đã có N bản ghi khác sử dụng" kèm bảng và số lượng, không ghi |
| Lệnh mang `HotelId` khác, hoặc sản phẩm / dịch vụ khác khách sạn | HOTEL_MISMATCH | Từ chối, không ghi |
| Sửa hoặc xoá bản ghi không còn | NOT_FOUND | "Dữ liệu không tồn tại" |
| Xoá khi còn tham chiếu | IN_USE | "Không thể xoá vì đã có N bản ghi khác sử dụng"; chỉ cho Ngừng sử dụng kèm cảnh báo |
| Sửa mang `Code` khác mã đang lưu | CODE_IMMUTABLE | "Mã không đổi được sau khi tạo" dưới ô `Code`, không ghi [dev 2026-12-09; luật mới] |
| Tắt Theo dõi tồn kho khi còn tồn khác 0 ở một kho | STOCK_REMAINS | "Còn tồn ở kho <tên kho> (<số lượng>); hãy xuất hoặc điều chỉnh tồn về 0 trước khi tắt Theo dõi tồn kho" dưới ô `UseWarehouse`, không ghi [dev 2026-12-09, AI đề xuất câu chữ] |

## Phạm vi dữ liệu & quyền
- Quản lý kho thấy và sửa mọi sản phẩm của khách sạn đang mở; không thấy sản phẩm của khách sạn khác (A-10). Giai đoạn 1 mọi người dùng vào được mọi khách sạn (D12).
- Quyền theo `Controller/Action` ở SSO (A-09). Mã truy vết SRS (không dùng làm tên quyền): M02-F11-VIEW, -ADD, -EDIT, -DELETE; **M02-F11-EDIT_PRICING là hành động nhạy cảm** nên tách thành một action riêng ở SSO để cấp quyền riêng.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `Product` | SELECT | `Id`, `Code`, `Name`, `UnitId`, `Price`, `ImportPrice`, `MinimumInventory`, `MaximumInventory`, `UseWarehouse`, `Status`, `CreatedDate`, `UpdatedDate` (lọc theo `HotelId`) |
| `Product` | INSERT | `HotelId`, `Code`, `Name`, `UnitId`, `Price`, `ImportPrice`, `MinimumInventory`, `MaximumInventory`, `UseWarehouse`, `Status`, `CreatedDate`, `CreatedUser` |
| `Product` | UPDATE | `Code`, `Name`, `UnitId`, `MinimumInventory`, `MaximumInventory`, `Status`, `UpdatedDate`, `UpdatedUser` (`Price`, `ImportPrice`, `UseWarehouse` chỉ ở luồng Đổi giá, giá nhập và theo dõi tồn kho) |
| `Product` | DELETE | một dòng theo `Id`, chỉ khi không còn tham chiếu |
| `ProductsService` | SELECT | `ProductId`, `ServiceId` — tên các dịch vụ liên kết, nhãn "Chưa gắn dịch vụ" |
| `ProductsService` | INSERT / DELETE | một dòng cho mỗi dịch vụ được thêm / bỏ liên kết; xoá hết dòng của sản phẩm khi xoá thật |
| `Service` | SELECT | `Id`, `HotelId`, `Code`, `Name`, `BillType`, `Status` — danh sách dịch vụ chọn được và kiểm điều kiện liên kết |
| `Unit` | SELECT | `Id`, `HotelId`, `Code`, `Name`, `Status` — danh sách chọn đơn vị đang Sử dụng của khách sạn đang mở, kiểm cùng khách sạn, tra theo `Code` khi nhập Excel |
| `Warehouse` | SELECT COUNT | `HotelId` — khách sạn đã có kho nào chưa (dự phòng R-02-11-11) |
| `Warehouse` | INSERT | `HotelId`, `Code` (`KHO_CHINH`), `Name` ("Kho chính"), `IsActive`, `CreatedDate`, `CreatedUser` — chỉ khi lưu sản phẩm `UseWarehouse` true mà khách sạn chưa có kho |
| `adm.Log` (lõi; bảng của lõi nên không khai ở front matter, A-67) | INSERT | một dòng cho mỗi trường đổi ở `M02-F11-EDIT_PRICING` (`Price`, `ImportPrice`, `UseWarehouse`): "trường: cũ → mới" ở `Action`, `ObjectType` / `ObjectId` là chức năng / bản ghi, `DepartmentId` là khách sạn |
| `TransactionItem` (MOD-08), `StockMovement`, `StockCountLine`, `StockTransfer` (MOD-12) | SELECT COUNT | `ProductId` — bảng đã có ở `sql-table/` (A-70, A-72); cột tham chiếu tới `Product` mà DC-12 đếm (qua danh sách tham chiếu logic do nền tảng đăng ký, A-60) khi xoá, ngừng sử dụng và khoá `UnitId` |

## Giao diện
[dev duyệt 2026-11-21] (sửa 2026-11-26 theo R-02-11-25…R-02-11-28: UI-02-11-5 đã đảo / bổ sung; chỗ mô tả giao diện cũ trái các quy tắc này thì THEO quy tắc) (Q-56, theo mặc định: chấp nhận điểm chung C1–C5 và các điểm đề xuất của từng bảng) Căn cứ: loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`list`, `form-dialog`, `confirm`, `multi-tab-dialog` trong `fe-ui-catalog.yaml`; `ux/kinds/list.md`, `form-dialog.md`, `confirm.md`, `multi-tab-dialog.md`); cột và ô lấy từ bảng Trường dữ liệu của SRS (`04_F11_san-pham-va-lien-ket-voi-dich-vu`). **SRS không có mockup** nhưng có mô tả vị trí (tab 7 "Mặt hàng"), cột và nút, nên bố cục còn lại là thiết kế mới của AI (D10).

**Màn và luồng.** Chức năng là tab 7 "Mặt hàng" của hộp thoại cấu hình khách sạn (`multi-tab-dialog`, `dialog-fullscreen`, do F-02-01 dựng; tab 7 bị khoá cho tới khi khách sạn có `Id`). M1 Danh sách sản phẩm (lưới danh sách nhúng trong tab) → bấm **Thêm mới**, hoặc bấm đúp / nút Sửa trên dòng → M2 Hộp thoại thêm / sửa (`form-dialog`, `dialog-lg`, dùng chung cho thêm và sửa) → bấm **Xoá** trong hộp thoại sửa → M3 Xác nhận xoá (`confirm`, `dialog-sm`); đổi công tắc Trạng thái từ bật sang tắt khi còn tham chiếu → M4 Cảnh báo ngừng sử dụng (`confirm`, `dialog-md`, nút Xác nhận / Từ chối); nút **Đổi giá, giá nhập và theo dõi tồn kho** trên dòng → M5 Hộp thoại đổi giá (`form-dialog`, `dialog-md`) → Lưu → M6 Xác nhận đổi giá (`confirm`, `dialog-md`) → nếu bật theo dõi kho M7 Nhắc tồn đầu kỳ (hộp thông báo, `dialog-sm`); nút **Danh mục kho** ở thanh công cụ mở hộp thoại của F-02-16. Nút **Lịch sử** ở đầu danh sách mở nhật ký thao tác của lõi. Không có màn xem riêng (danh mục, D11). Lưới CRUD nhúng trong tab dùng khuôn `child-grid` (chưa có mẫu biên dịch sống, chưa kiểm bằng gate).

**M1 — Danh sách sản phẩm.** Thanh công cụ trong tab (nút cỡ `sm`): tiêu đề "Mặt hàng" kèm dòng giải thích, nút `Thêm mới` (chính), `Danh mục kho`, `Lịch sử`. Hàng chip trạng thái: *Tất cả · Sử dụng · Ngừng sử dụng* (kèm số đếm). Lưới (≤ 8 cột hiện mặc định): STT · Mã · Tên · Dịch vụ liên kết · Đơn vị · Giá bán · Theo dõi tồn kho · Trạng thái; cấu hình cột cho thêm Giá nhập, Tồn tối thiểu, Tồn tối đa. Dịch vụ liên kết hiện dạng nhãn nhỏ (nhiều nhãn, quá chiều rộng thì "+N"); nhãn "Chưa gắn dịch vụ" (màu cảnh báo) cạnh Tên khi không còn liên kết. Theo dõi tồn kho hiện Có / Không; Trạng thái là pill có viền. Hàng tìm ở tiêu đề cột (Mã, Tên, Đơn vị, Trạng thái); sắp xếp mặc định `Code` tăng dần; phân trang 50 dòng (tối đa 100). Tác vụ dòng: `Sửa` (nút icon, bấm đúp cũng mở), `Đổi giá, giá nhập và theo dõi tồn kho` (nút icon, ẩn nếu người dùng không có quyền riêng). Rỗng chưa có dữ liệu: "Chưa có sản phẩm" + nút "Thêm sản phẩm" (kèm câu "Bỏ qua nếu khách sạn không bán hàng hoá"); rỗng do lọc: câu riêng + "Xóa bộ lọc"; lỗi tải: "Thử lại".

**M2 — Hộp thoại thêm / sửa (`dialog-lg`, ba nhóm có tiêu đề vì nhiều hơn 5 ô).** [dev duyệt 2026-12-09, đợt «dễ nhập»: chỉ đổi cách xếp ô, không đổi nghiệp vụ] Ô hay nhập đứng đầu, đúng thứ tự gõ; ô ít dùng xuống «Tuỳ chọn khác». Nhóm "Thông tin chính": Mã* (chữ, ≤ 50; khoá khi sửa, R-02-11-29), Tên* (chữ, ≤ 200), Đơn vị tính* (ô chọn đơn vị đang Sử dụng; khoá khi còn tham chiếu, kèm ghi chú "Đã có N bản ghi sử dụng nên không đổi được"), Giá bán* (số nguyên đồng), Giá nhập* (số nguyên đồng), Theo dõi tồn kho* (hai nút chọn tròn Có / Không, KHÔNG chọn sẵn; ghi chú "Có: «Kho hàng» theo dõi tồn của sản phẩm theo từng kho"). Nhóm "Dịch vụ bán": Dịch vụ liên kết* (ô nhiều lựa chọn có tìm, chỉ dịch vụ `BillType` 1 đang Sử dụng; ghi chú "Sản phẩm bán qua các dịch vụ này; cần ít nhất một"). Nhóm "Tuỳ chọn khác": Tồn tối thiểu và Tồn tối đa (hai ô số, ≤ 2 chữ số thập phân), Trạng thái (công tắc, bật sẵn). Khi sửa: Giá bán, Giá nhập, Theo dõi tồn kho hiện chỉ đọc kèm ghi chú "Muốn đổi, dùng nút Đổi giá, giá nhập và theo dõi tồn kho ở dòng sản phẩm". Khách sạn chưa có dịch vụ `BillType` 1: dải `g-note` "Chưa có dịch vụ ghi bill theo sản phẩm; hãy tạo ở tab Mã giao dịch - Dịch vụ" và không lưu được. Nút: `Lưu` (chính; luôn bấm được — còn ô trống / sai thì hiện lỗi dưới mọi ô và đưa con trỏ tới ô lỗi đầu), `Lưu và thêm mới` (khi thêm; nhớ lại Đơn vị tính và Dịch vụ liên kết vừa dùng, các ô còn lại để trống), `Đóng` (luôn hiện), `Xoá` (chỉ khi sửa; khoá khi đang xử lý), biểu tượng hợp lệ. Lỗi hiện dưới đúng ô.

**M5 — Hộp thoại Đổi giá, giá nhập và theo dõi tồn kho (`dialog-md`).** Tên sản phẩm ở đầu hộp; ba ô: Giá bán*, Giá nhập*, Theo dõi tồn kho (công tắc, chọn sẵn giá trị hiện tại — dev 2026-12-09); ghi chú nổi "Giá và việc theo dõi tồn kho mới chỉ áp dụng cho giao dịch phát sinh sau khi lưu". Nút `Lưu thay đổi` (chính; khoá khi chưa hợp lệ hoặc chưa đổi giá trị nào) → M6 hiện giá trị cũ → mới từng trường, nút `Xác nhận` / `Huỷ`; `Đóng`.

**Hình phác (M1 / M2).**
```
 M1  Mặt hàng     [Thêm mới] [Danh mục kho] [Lịch sử]     Tất cả | Sử dụng | Ngừng
 STT Mã     Tên           Dịch vụ liên kết      Đơn vị  Giá bán   Theo dõi kho  Trạng thái   [Sửa] [Đổi giá]
  1  BIA33  Bia lon 330   Minibar, Quầy bar     Lon     25.000    Có            Sử dụng
  2  NUOC   Nước suối     (Chưa gắn dịch vụ)    Chai    10.000    Không         Sử dụng

 M2 (lg)  Sản phẩm
  -- Thông tin chính --   Mã* [ BIA33 ]  Tên* [ Bia lon 330 ]
                          Đơn vị* [ Lon v ]  Giá bán* [ 25000 ]  Giá nhập* [ 18000 ]
                          Theo dõi tồn kho* ( ) Có ( ) Không
  -- Dịch vụ bán --       Dịch vụ liên kết* [ Minibar x ] [ Quầy bar x ] [+]
  -- Tuỳ chọn khác --     Tồn tối thiểu [ 10 ]  Tồn tối đa [ 200 ]  Trạng thái (●)
  [Xoá]                                          [Đóng] [Lưu và thêm mới] [Lưu & đóng]
```

**Điểm cần dev quyết** (dev đã duyệt cả bảng theo mặc định 2026-11-21, Q-56; điểm chung C1–C5 ở `decisions.md`)
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-02-11-1 | Lưới hiện 8 cột mặc định (STT, Mã, Tên, Dịch vụ liên kết, Đơn vị, Giá bán, Theo dõi tồn kho, Trạng thái); Giá nhập, Tồn tối thiểu, Tồn tối đa ẩn, bật qua cấu hình cột | Hiện đủ 10 cột của SRS cộng STT (11 cột, vượt giới hạn 8 cột của khung FE) |
| UI-02-11-2 | Ô Dịch vụ liên kết là ô nhiều lựa chọn có tìm, chỉ liệt kê dịch vụ `BillType` 1 đang Sử dụng; chưa có dịch vụ nào thì không lưu được, kèm dải hướng dẫn | Cho tạo nhanh dịch vụ ngay từ hộp sản phẩm: vượt phạm vi SRS, cần thêm endpoint và quyền |
| UI-02-11-3 | Giá bán, Giá nhập, Theo dõi tồn kho chỉ đọc ở hộp sửa; đổi bằng nút ở dòng (đúng BR-M02-111) | Thêm nút "Đổi giá, giá nhập và theo dõi tồn kho" ngay trong hộp sửa: ít thao tác nhưng hộp sửa có hai đường ghi |
| UI-02-11-4 | Nhắc tồn đầu kỳ (BR-M02-112) là hộp thông báo một nút "Đã hiểu" sau khi lưu, người dùng phải đọc | Toast cảnh báo tự tắt: nhẹ hơn nhưng dễ bỏ sót câu nhắc |
| UI-02-11-5 | Tìm ở **tiêu đề cột** (Mã, Tên, Đơn vị); **CÓ** Xuất Excel, Nhập Excel, ô chọn dòng và hàng loạt; màn RIÊNG route `product` (không phải tab của hộp khách sạn) — dev chốt 2026-11-26 | Không Xuất / Nhập Excel: `listStandard.exclude` kèm lý do |
| UI-02-11-6 | Lưu xong đóng hộp thoại và nạp lại danh sách (SRS LF-M02-02 bước 6, OQ-M02-021 đã đóng) | Giữ hộp thoại mở để nhập tiếp: thêm nút "Lưu và tạo mới tiếp" (hữu ích khi nhập nhiều mặt hàng) |

## Còn mở
- Giao diện: dev đã duyệt theo mặc định ngày 2026-11-21 (A-67); sáu điểm UI-02-11-1 đến -6 ở trên.
- Nơi lưu nhật ký đổi giá trị từng trường — **đã chốt 2026-11-21 (A-67)**: dùng `adm.Log` của lõi, mỗi trường đổi một dòng, `DepartmentId` là khách sạn; không thêm bảng, không sửa lõi.
- Đã sửa theo soát chéo 2026-11-21 (mặc định ◐ của AI, dev đã duyệt gộp theo mặc định ngày 2026-11-21 (A-81)): DC-12 đếm qua danh sách tham chiếu logic, không phải khoá ngoại vật lý (R-02-11-6, R-02-11-19, A-60); nhãn bộ lọc "Ngừng sử dụng".
- Ghi chú, không phải câu hỏi mở của chức năng (không đưa vào `open:` theo A-65): SRS (`08_diem-mo`) còn ghi **OQ-M02-001** (`Product.Status` thêm mới) ở trạng thái mở với mặc định "thêm cột `Status` bit, mặc định true" — `sql-table/Product.sql` đã có cột này và tệp theo đúng mặc định đó; **OQ-M02-022** (thứ tự sắp xếp mặc định) cũng còn mở, tệp dùng `Code` tăng dần.
- SRS chưa nói rõ khi sửa sản phẩm mà một dịch vụ đã liên kết từ trước nay Ngừng sử dụng: tệp theo chữ BR-M02-073 (mọi dịch vụ trong danh sách phải đang Sử dụng nên lần Lưu kế tiếp bị từ chối cho tới khi bỏ liên kết đó) [AI đề xuất].
