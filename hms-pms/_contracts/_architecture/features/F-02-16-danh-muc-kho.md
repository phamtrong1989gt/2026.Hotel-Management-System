---
id: F-02-16
name: Danh mục kho
module: HotelConfig
module_no: 2
actor: QUAN_LY_KHO — Quản lý kho
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §4, doc/modules/MOD-02_cau-hinh-khach-san/04_F16_danh-muc-kho.md, A-10, A-59, A-60, A-62, A-65]
tables:
  - sql-table/Warehouse.sql | doc-ghi
  - sql-table/Service.sql | chi-doc
  - sql-table/TransactionItem.sql | chi-doc
  - sql-table/StockMovement.sql | chi-doc
  - sql-table/StockCount.sql | chi-doc
  - sql-table/StockTransfer.sql | chi-doc
enums: []
open: []
---

# F-02-16 — Danh mục kho

## Mục tiêu
Quản lý danh sách kho của MỘT khách sạn (Kho chính, kho quầy bar, kho tầng). MOD-12 theo dõi tồn theo từng kho; bảng `Warehouse` do MOD-02 làm chủ vì cột `Service.WarehouseId` của F-02-10 tham chiếu bảng này và MOD-02 không phụ thuộc MOD-12. Chức năng chỉ giữ danh mục kho: tồn, biến động, kiểm kê và chuyển kho thuộc MOD-12.

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO và có vai trò Quản lý kho (quyền theo `Controller/Action` ở SSO, A-09; luồng phẳng D12: vai trò quản trị có tất cả quyền).
- Khách sạn đang mở đã có `Id` (tab 7 hết khoá); client gửi `HotelId` trong mỗi request (A-10). Chức năng mở bằng hộp thoại nhỏ từ nút Danh mục kho ở thanh công cụ tab 7 "Mặt hàng", luôn hiện kể cả khi chưa có sản phẩm nào.
- Mọi khách sạn có sẵn kho "Kho chính" (mã `KHO_CHINH`) do F-02-01 tạo cùng khách sạn, nên danh sách không bao giờ trống.

## Luồng chính
**Xem danh sách** (M02-F16-VIEW)
1. Người dùng bấm Danh mục kho: hộp thoại mở, hiện trang đầu danh sách kho của khách sạn đang mở, sắp theo `Code` tăng dần [theo mặc định OQ-M02-022 của SRS]; kho `KHO_CHINH` có nhãn "Kho mặc định".
2. Người dùng tìm theo `Code` hoặc `Name`, lọc Trạng thái (Tất cả, Sử dụng, Ngừng sử dụng), đổi trang / số dòng hoặc bấm tiêu đề cột: máy chủ trả trang mới kèm tổng số dòng.

**Thêm** (M02-F16-ADD)
1. Người dùng bấm Thêm mới: hộp thoại trống, công tắc Trạng thái bật.
2. Nhập `Code`, `Name`; biểu tượng hợp lệ báo đủ / thiếu; nút Lưu khoá khi chưa hợp lệ.
3. Bấm Lưu: máy chủ kiểm khách sạn, bắt buộc, độ dài, rồi trùng `Code` và `Name` (mã `KHO_CHINH` đã có nên kho thường không dùng được); có lỗi thì hiện dưới đúng trường, không ghi.
4. Hợp lệ: ghi bản ghi kèm `HotelId`, điền `CreatedDate` / `CreatedUser`, lõi ghi nhật ký; đóng hộp thoại thêm và nạp lại danh sách.

**Sửa** (M02-F16-EDIT)
1. Bấm Sửa trên một dòng: hệ thống nạp lại bản ghi mới nhất theo `Id` (không còn thì báo "Dữ liệu không tồn tại") rồi mở hộp thoại. Ở Kho chính, ô `Code` và công tắc Trạng thái bị khoá; `Name` vẫn sửa được.
2. Đổi trường, bấm Lưu: kiểm như khi thêm, loại trừ chính bản ghi.
3. Ghi: điền `UpdatedDate` / `UpdatedUser`, lõi ghi nhật ký, đóng hộp thoại, nạp lại danh sách. Đổi `Name` không đổi tham chiếu vì các bảng khác tham chiếu bằng `Id`; `Code` không đổi được (R-02-16-9).

**Ngừng sử dụng và bật lại** (luồng riêng của M02-F16-EDIT)
1. Người dùng mở Sửa kho, tắt công tắc Trạng thái rồi Lưu: hệ thống kiểm theo thứ tự — Kho chính thì chặn; kho đang là kho xuất của dịch vụ `Status` true thì chặn và nêu mã dịch vụ.
2. Kho qua hai kiểm trên: hệ thống gọi hàm đếm tham chiếu (DC-12); đếm bằng 0 thì ghi `IsActive` false ngay; đếm lớn hơn 0 thì hiện cảnh báo nêu số lượng theo từng bảng.
3. Người dùng xác nhận: ghi `IsActive` false, điền `UpdatedDate` / `UpdatedUser`, lõi ghi nhật ký; kho ẩn khỏi các ô chọn kho khi tạo mới. Từ chối xác nhận thì không đổi.
4. Bật lại công tắc ở kho Ngừng sử dụng rồi Lưu: `IsActive` true ngay, kho hiện lại ở các ô chọn kho.

**Xoá** (M02-F16-DELETE)
1. Bấm Xoá trong hộp thoại sửa (không có ở Kho chính): hệ thống gọi hàm đếm tham chiếu (DC-12).
2. Có tham chiếu: chặn "Không thể xoá vì đã có N bản ghi khác sử dụng", giữ bản ghi; người dùng chỉ có thể Ngừng sử dụng.
3. Không có tham chiếu: hộp thoại xác nhận; xác nhận thì xoá thật, lõi ghi nhật ký, đóng hộp thoại, nạp lại danh sách; từ chối thì giữ hộp thoại sửa.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-02-16-1 | Mọi truy vấn và lệnh mang `HotelId` của khách sạn đang mở; máy chủ từ chối bản ghi của khách sạn khác (kể cả gọi thẳng API). `HotelId` không đổi sau khi tạo; kho của khách sạn khác không đọc, không chọn và không tham chiếu được. | BR-M02-001, BR-M02-002, BR-M02-003, BR-M02-173, A-10 |
| R-02-16-2 | `Code` bắt buộc, tối đa 50 ký tự; `Name` bắt buộc, tối đa 200 ký tự; máy chủ bỏ khoảng trắng đầu và cuối rồi mới kiểm và lưu. | BR-M02-170, BR-M02-005, BR-M02-006, BR-M02-151 |
| R-02-16-3 | `Code` và `Name` duy nhất vĩnh viễn theo `HotelId`, không phân biệt hoa thường, sau khi bỏ khoảng trắng đầu và cuối, kể cả kho Ngừng sử dụng (ràng buộc duy nhất thường, không lọc theo `IsActive`). Hai khách sạn có thể cùng một `Code` (ví dụ `KHO_CHINH`). | BR-M02-170, BR-M02-005, BR-M02-006, INV-10, A-60 |
| R-02-16-4 | Trùng `Code` hoặc `Name` thì từ chối lưu, hiện lỗi ngay dưới đúng trường ("Mã đã tồn tại" / "Tên đã tồn tại"), không ghi; khi sửa, kiểm trùng loại trừ chính bản ghi. Mã hoặc tên của kho đã xoá thật dùng lại được; của kho chỉ Ngừng sử dụng thì không. | BR-M02-008, BR-M02-007, BR-M02-170 |
| R-02-16-5 | `KHO_CHINH` là mã dành riêng của Kho chính: MOD-02 và MOD-12 nhận ra Kho chính bằng mã này; kho khác KHÔNG được dùng mã này (so sánh theo quy tắc không phân biệt hoa thường, nên "kho_chinh" cũng trùng). | BR-M02-169, BR-M02-005, OQ-M02-056 (đã đóng) |
| R-02-16-6 | Mỗi khách sạn có đúng một Kho chính (`Code` `KHO_CHINH`, `Name` "Kho chính", `IsActive` true), tạo trong cùng giao dịch với `Hotel` (F-02-01); tạo kho lỗi thì không tạo khách sạn. | BR-M02-169, BR-M02-015 |
| R-02-16-7 | Dự phòng cho dữ liệu nạp ngoài MOD-02: khi lưu sản phẩm có `UseWarehouse` true (F-02-11) ở khách sạn chưa có dòng `Warehouse` nào, hệ thống tạo Kho chính trong cùng giao dịch của lần lưu đó. | BR-M02-169, BR-M02-164 |
| R-02-16-8 | Kho chính: `Code` khoá không sửa (cùng luật bất biến của mọi kho — R-02-16-9); `Name` sửa được (đổi tên hiển thị, `Code` giữ nguyên); KHÔNG Ngừng sử dụng được ("Kho chính là kho mặc định, không ngừng sử dụng được") và KHÔNG xoá được kể cả khi chưa có tham chiếu ("Kho chính là kho mặc định, không xoá được"). Nhờ vậy khách sạn luôn còn đúng một Kho chính đang Sử dụng. | BR-M02-170, BR-M02-171, BR-M02-172 |
| R-02-16-9 | Kho thường: `Name` sửa được; `Code` KHÔNG đổi được sau khi tạo như mọi danh mục (dev 2026-12-09 «các danh mục cần toàn vẹn dữ liệu, không sửa xoá vô tội vạ dẫn đến mất số liệu báo cáo»; thay «Code và Name sửa được»): máy chủ TỪ CHỐI lệnh Sửa mang `Code` khác mã đang lưu (so sau khi bỏ khoảng trắng đầu và cuối, phân biệt hoa thường) bằng "Mã không đổi được sau khi tạo" dưới ô `Code`, không ghi gì; hộp Sửa khoá ô Mã. Đổi `Name` không đổi tham chiếu vì các bảng khác (`Service`, `TransactionItem`, `StockMovement`, `StockCount`, `StockTransfer`) tham chiếu bằng `Id`. | BR-M02-170, dev 2026-12-09 |
| R-02-16-10 | Cột trạng thái của kho là `IsActive` (thay cho `Status` theo hợp đồng), mặc định true khi thêm, mang đúng nghĩa của `Status`. Kho Ngừng sử dụng bị ẩn khỏi mọi danh sách chọn khi tạo mới (ô kho xuất của dịch vụ cùng các ô chọn kho của MOD-12), trừ ô Kho nguồn của Chuyển kho (F-12-07): ô này vẫn liệt kê kho đã ngừng kèm nhãn "(đã ngừng)" vì kho đã ngừng vẫn là kho nguồn được (R-02-16-13), còn ô Kho đích chỉ nhận kho đang Sử dụng; kho Ngừng sử dụng vẫn hiển thị đúng ở dữ liệu cũ và báo cáo đã gắn nó. | BR-M02-009, BR-M02-170, BR-M02-171, X33, X34 [AI đề xuất: nêu ngoại lệ ô Kho nguồn và nhãn "(đã ngừng)", soát chéo Q-73] |
| R-02-16-11 | Ngừng sử dụng kho kiểm theo thứ tự: (a) Kho chính thì chặn; (b) kho đang là kho xuất (`Service.WarehouseId`) của ít nhất một dịch vụ `Status` true thì chặn "Kho đang là kho xuất của dịch vụ [Code]; hãy đổi kho của dịch vụ trước", nêu tối đa 10 mã dịch vụ đầu theo `Code` kèm tổng số; (c) kho còn lại gọi DC-12. Đây là quy tắc nội bộ chặt hơn mức tối thiểu của DC-12. | BR-M02-171, DC-12, BR-M02-012 |
| R-02-16-12 | Bước (c) của R-02-16-11: đếm DC-12 qua danh sách tham chiếu logic (bảng, cột) do nền tảng đăng ký (A-60: không có khoá ngoại vật lý) tới `Warehouse` (`Service`, `TransactionItem`, `StockMovement`, `StockCount`, `StockTransfer`) lớn hơn 0 thì hiện cảnh báo nêu số lượng theo từng bảng kèm dòng "Nên chuyển hết tồn của kho sang kho khác ở MOD-12 trước; nếu còn tồn thì vẫn chuyển ra được sau khi kho Ngừng sử dụng" và chỉ lưu khi người dùng xác nhận; đếm bằng 0 thì ghi ngay. MOD-02 không đọc tồn nên không tự biết kho còn tồn hay không. | BR-M02-171, BR-M02-010, OQ-M02-057 (đã đóng) |
| R-02-16-13 | Bật lại kho (`IsActive` true) làm được ngay, không có điều kiện cha. Kho đã Ngừng sử dụng vẫn là kho nguồn của Chuyển kho ở MOD-12 (kho đích phải đang Sử dụng). | BR-M02-171, X33, X34 |
| R-02-16-14 | Xoá: gọi DC-12 trước; đếm lớn hơn 0 thì chặn "Không thể xoá vì đã có N bản ghi khác sử dụng" và chỉ cho Ngừng sử dụng theo R-02-16-11; đếm bằng 0 thì luôn hiện hộp thoại xác nhận rồi xoá thật. Kho chính không xoá được theo R-02-16-8. | BR-M02-172, BR-M02-010, BR-M02-011 |
| R-02-16-15 | MOD-02 chỉ lưu danh mục kho: KHÔNG ghi `StockMovement`, `StockCount`, `StockTransfer` hay `TransactionItem`, KHÔNG tính tồn và KHÔNG phát sự kiện nào khi thêm, sửa, Ngừng sử dụng hay xoá kho. | BR-M02-173, CR-06 |
| R-02-16-16 | MOD-02 công bố `Warehouse` (`Id`, `HotelId`, `Code`, `Name`, `IsActive`) qua VW-07 cho MOD-08 (chép `TransactionItem.WarehouseId` lúc ghi, trống thì Kho chính) và MOD-12 (danh mục kho, các ô chọn kho). | BR-M02-173, VW-07, D93 |
| R-02-16-17 | Bốn cột kiểm toán: `CreatedDate`, `CreatedUser` tự điền khi tạo (người đang đăng nhập); `UpdatedDate`, `UpdatedUser` để trống tới lần sửa đầu tiên rồi tự điền ở mỗi lần sửa; người dùng không nhập. `CreatedUser` luôn có giá trị: Kho chính do K77 (F-02-01) hoặc do lệnh lưu sản phẩm (R-02-16-7) tạo ghi người đang đăng nhập, khớp F-02-01 R-02-01-49; chỉ dòng NẠP bằng script ghi 0 (A-59 thay cho "trống" của BR-M02-169 e). | BR-M02-013, BR-M02-169, A-59 [AI đề xuất: Kho chính do ứng dụng tạo ghi người đang đăng nhập, soát chéo Q-73] |
| R-02-16-18 | Mỗi thao tác thêm, sửa, Ngừng sử dụng, bật lại và xoá sinh nhật ký thao tác do lõi ghi cùng giao dịch với bản ghi; không có `AuditLog` riêng và không có mã hành động nhạy cảm. | BR-M02-004, BR-M02-173, Q-08 CO-7 |
| R-02-16-19 | Danh sách phân trang, tìm, lọc Trạng thái, sắp xếp và đếm tổng ở máy chủ: mặc định 50 dòng, tối đa 100 dòng mỗi trang [AI đề xuất, theo BR-M01-040]; thứ tự mặc định `Code` tăng dần. | LF-M02-01, OQ-M02-022, [AI đề xuất] |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất]. Thông điệp theo SRS.

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| `Code` hoặc `Name` rỗng (kể cả toàn khoảng trắng) | REQUIRED | "Mã không được để trống" / "Tên không được để trống" dưới trường, không ghi |
| Vượt độ dài | LENGTH | "Mã tối đa 50 ký tự" / "Tên tối đa 200 ký tự" dưới trường, không ghi |
| Trùng `Code` hoặc `Name` (kể cả dùng mã `KHO_CHINH` cho kho thường) | DUPLICATE | "Mã đã tồn tại" / "Tên đã tồn tại" dưới đúng trường, không ghi |
| Sửa mang `Code` khác mã đang lưu (mọi kho, kể cả Kho chính) | CODE_IMMUTABLE | "Mã không đổi được sau khi tạo" dưới ô `Code`, không ghi [dev 2026-12-09; thay MAIN_WAREHOUSE_CODE_LOCKED «Mã của Kho chính không đổi được»] |
| Ngừng sử dụng Kho chính | MAIN_WAREHOUSE_NO_DEACTIVATE | "Kho chính là kho mặc định, không ngừng sử dụng được", không ghi |
| Xoá Kho chính | MAIN_WAREHOUSE_NO_DELETE | "Kho chính là kho mặc định, không xoá được", không ghi |
| Ngừng sử dụng kho đang là kho xuất của dịch vụ `Status` true | USED_BY_ACTIVE_SERVICE | "Kho đang là kho xuất của dịch vụ [Code]; hãy đổi kho của dịch vụ trước" (tối đa 10 mã kèm tổng số), không ghi |
| Xoá khi còn tham chiếu | IN_USE | "Không thể xoá vì đã có N bản ghi khác sử dụng"; chỉ cho Ngừng sử dụng |
| Lệnh mang `HotelId` khác, hoặc sửa / xoá kho của khách sạn khác | HOTEL_MISMATCH | Từ chối, không ghi, không lộ dữ liệu khách sạn khác |
| Sửa hoặc xoá bản ghi không còn | NOT_FOUND | "Dữ liệu không tồn tại" |

## Phạm vi dữ liệu & quyền
- Quản lý kho thấy và sửa mọi kho của khách sạn đang mở; không thấy kho của khách sạn khác (A-10). Giai đoạn 1 mọi người dùng vào được mọi khách sạn (D12).
- Quyền theo `Controller/Action` ở SSO (A-09). Mã truy vết SRS (không dùng làm tên quyền): M02-F16-VIEW, -ADD, -EDIT (kể cả Ngừng sử dụng và bật lại kho), -DELETE. SRS còn khai `M02-F16-VIEW` `inherit_from` `M02-F11-VIEW` và ba mã còn lại `default: deny` (BR-M02-175, CR-13); đó là cơ chế của hợp đồng SRS, còn ở PMS quyền gắn theo `Controller/Action` ở SSO và giai đoạn 1 luồng phẳng, nên hai khai báo này chỉ còn là gợi ý cấp quyền: khi lập vai trò Quản lý kho ở SSO, cho xem danh mục kho cùng quyền xem sản phẩm và chỉ cấp thêm, sửa, xoá kho khi quản trị quyết định [AI đề xuất].

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `Warehouse` | SELECT | `Id`, `Code`, `Name`, `IsActive`, `CreatedDate`, `UpdatedDate` (lọc theo `HotelId`) |
| `Warehouse` | INSERT | `HotelId`, `Code`, `Name`, `IsActive`, `CreatedDate`, `CreatedUser` |
| `Warehouse` | UPDATE | `Code` (trừ Kho chính), `Name`, `IsActive` (trừ Kho chính), `UpdatedDate`, `UpdatedUser` |
| `Warehouse` | DELETE | một dòng theo `Id`, chỉ khi không còn tham chiếu và không phải Kho chính |
| `Service` | SELECT COUNT | `WarehouseId` — đếm tham chiếu (DC-12) khi xoá và ngừng sử dụng; `Status`, `Code` — dịch vụ đang Sử dụng chọn kho làm kho xuất (chặn ngừng sử dụng, nêu tối đa 10 mã) |
| `TransactionItem` (MOD-08), `StockMovement`, `StockCount`, `StockTransfer` (MOD-12) | SELECT COUNT | `WarehouseId` (`StockTransfer`: `FromWarehouseId`, `ToWarehouseId`) — bảng đã có ở `sql-table/` (A-70, A-72); cột tham chiếu tới `Warehouse` mà DC-12 đếm (qua danh sách tham chiếu logic do nền tảng đăng ký, A-60) khi xoá và ngừng sử dụng |

Kho chính được tạo cùng khách sạn ở F-02-01 (INSERT `Warehouse`); chức năng này không tạo, chỉ quản lý.

## Giao diện
[dev duyệt 2026-11-21] (Q-56, theo mặc định: chấp nhận điểm chung C1–C5 và các điểm đề xuất của từng bảng) Căn cứ: loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`list`, `form-dialog`, `confirm` trong `fe-ui-catalog.yaml`; `ux/kinds/list.md`, `form-dialog.md`, `confirm.md`, `detail-dialog.md` mục "Footer theo cỡ hộp"); cột và ô lấy từ bảng Trường dữ liệu của SRS (`04_F16_danh-muc-kho`). **SRS không có mockup** nhưng có mô tả vị trí (hộp thoại nhỏ mở từ nút Danh mục kho ở thanh công cụ tab 7), cột và nút, nên bố cục còn lại là thiết kế mới của AI (D10).

**Màn và luồng.** M1 Hộp thoại "Danh mục kho" (danh sách có thao tác, `dialog-lg`, footer chỉ có nút Đóng) mở từ nút **Danh mục kho** ở thanh công cụ tab 7 "Mặt hàng" của hộp thoại cấu hình khách sạn → bấm **Thêm mới**, hoặc bấm đúp / nút Sửa trên dòng → M2 Hộp thoại thêm / sửa (`form-dialog`, `dialog-md`, dùng chung cho thêm và sửa; mở chồng lên M1) → bấm **Xoá** trong hộp thoại sửa (không có ở Kho chính) → M3 Xác nhận xoá (`confirm`, `dialog-sm`); tắt công tắc Trạng thái và qua hai kiểm đầu → M4 Cảnh báo ngừng sử dụng (`confirm`, `dialog-md`, nút Xác nhận / Từ chối, nêu số lượng theo từng bảng và dòng nhắc chuyển tồn). Các lỗi chặn (Kho chính, kho đang là kho xuất của dịch vụ) hiện ngay trong M2, giữ hộp thoại. Nút **Lịch sử** ở đầu danh sách mở nhật ký thao tác của lõi. Không có màn xem riêng (danh mục, D11). Hộp danh sách có lưới thêm, sửa, xoá bên trong là khuôn chưa có mẫu biên dịch sống (`master-detail-dialog` mới ở mức scaffold; chưa kiểm bằng gate); xem UI-02-16-1.

**M1 — Hộp thoại Danh mục kho.** Đầu hộp: tiêu đề "Danh mục kho" kèm dòng "Kho xuất mặc định của dịch vụ gắn sản phẩm là Kho chính"; nút `Thêm mới` (chính, cỡ `sm`), `Lịch sử`. Hàng chip trạng thái: *Tất cả · Sử dụng · Ngừng sử dụng* (kèm số đếm). Lưới (≤ 8 cột hiện mặc định): STT · Mã · Tên · Trạng thái · Ngày tạo · Ngày sửa · thao tác. Hàng tìm ở tiêu đề cột (Mã, Tên, Trạng thái); sắp xếp mặc định `Code` tăng dần; phân trang 50 dòng (tối đa 100). Kho `KHO_CHINH` có pill "Kho mặc định" cạnh Tên; Trạng thái là pill có viền ("Sử dụng" / "Ngừng sử dụng"). Danh sách không bao giờ trống nên không có trạng thái rỗng chưa có dữ liệu; rỗng do lọc: câu riêng + "Xóa bộ lọc"; lỗi tải: "Thử lại". Footer: `Đóng`.

**M2 — Hộp thoại thêm / sửa (`dialog-md`, một lưới vì dưới 5 ô).** Ô: Mã* (chữ, ≤ 50; khoá ở Kho chính), Tên* (chữ, ≤ 200), Trạng thái (công tắc, bật sẵn; khoá ở Kho chính). Ở Kho chính hai ô khoá thật (`disabled`) kèm ghi chú "Kho chính là kho mặc định: mã không đổi, không ngừng sử dụng" và nút Xoá ẩn. Khi tắt công tắc mà bị chặn vì kho đang là kho xuất của dịch vụ: thông báo lỗi trong hộp nêu tối đa 10 mã dịch vụ dạng nhãn kèm "và N dịch vụ khác", giữ hộp thoại. Nút: `Lưu` (chính; khoá khi form chưa hợp lệ hoặc đang xử lý), `Đóng` (luôn hiện), `Xoá` (chỉ khi sửa kho thường; khoá khi đang xử lý), biểu tượng hợp lệ. Lỗi hiện dưới đúng ô.

**M4 — Cảnh báo ngừng sử dụng (`confirm`, `dialog-md`).** Tiêu đề "Ngừng sử dụng kho?"; thân: hậu quả (kho ẩn khỏi các ô chọn kho khi tạo mới, dữ liệu cũ giữ nguyên) và số lượng theo từng bảng (ví dụ "Dịch vụ 0 · Giao dịch 12 · Biến động kho 40"), cuối là dòng "Nên chuyển hết tồn của kho sang kho khác ở MOD-12 trước; nếu còn tồn thì vẫn chuyển ra được sau khi kho Ngừng sử dụng"; nút `Xác nhận` và `Từ chối`.

**Hình phác (M1 / M2).**
```
 M1 (lg)  Danh mục kho                          [Thêm mới] [Lịch sử]       Tất cả | Sử dụng | Ngừng
 STT Mã         Tên                       Trạng thái   Ngày tạo    Ngày sửa
  1  KHO_CHINH  Kho chính (Kho mặc định)  Sử dụng      21/11/2026
  2  KHO_QUAY   Kho quầy bar              Sử dụng      21/11/2026             [Sửa]
                                                                                  [Đóng]

 M2 (md)  Kho
   Mã*  [ KHO_QUAY ]      Tên*  [ Kho quầy bar ]      Trạng thái (●)
   [Xoá]                                                    [Đóng] [Lưu]
```

**Điểm cần dev quyết** (dev đã duyệt cả bảng theo mặc định 2026-11-21, Q-56; điểm chung C1–C5 ở `decisions.md`)
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-02-16-1 | Hộp danh sách `dialog-lg` mở từ nút "Danh mục kho" ở tab 7 (đúng SRS), có lưới và nút Thêm / Sửa bên trong, mở chồng hộp thêm / sửa `md` | `dialog-md` đúng chữ "hộp thoại nhỏ" của SRS, bỏ hai cột Ngày tạo, Ngày sửa; hoặc đặt danh sách kho thành khối ngay trong tab 7 (không dùng hộp chồng hộp) |
| UI-02-16-2 | Kho chính hiện pill "Kho mặc định", ô Mã và công tắc Trạng thái khoá sẵn kèm lý do, ẩn nút Xoá | Để mở hết và chặn lúc Lưu hoặc Xoá bằng thông báo của BR-M02-171, BR-M02-172: người dùng thử rồi mới biết bị chặn |
| UI-02-16-3 | Thông báo chặn "kho đang là kho xuất của dịch vụ" liệt kê tối đa 10 mã dịch vụ dạng nhãn ngay trong hộp sửa kho | Thêm liên kết "Mở dịch vụ" mỗi mã để chuyển sang tab 2: tiện hơn nhưng cần điều hướng chéo tab trong hộp lớn |
| UI-02-16-4 | Cảnh báo ngừng sử dụng (M4) là hộp xác nhận hai nút "Xác nhận" / "Từ chối", nêu số lượng theo từng bảng và dòng nhắc chuyển tồn | Chỉ một dòng tổng số, không chia theo bảng: ít thông tin hơn BR-M02-171 |
| UI-02-16-5 | Tìm ở **tiêu đề cột** (Mã, Tên) thay "ô tìm nhanh" của SRS; không có Xuất / Nhập Excel (điểm chung C1, C3) | Thêm ô "Tìm nhanh" chung (trái luật L4 của khung FE, cần ngoại lệ có tên) hoặc `Xuất Excel` theo chuẩn list (R83): thêm endpoint `Export` |
| UI-02-16-6 | Lưu xong đóng hộp thêm / sửa và nạp lại danh sách (SRS OQ-M02-021 đã đóng) | Giữ hộp mở để nhập tiếp: thêm nút "Lưu và tạo mới tiếp" |

## Còn mở
- Giao diện: dev đã duyệt theo mặc định ngày 2026-11-21 (A-67); sáu điểm UI-02-16-1 đến -6 ở trên.
- Ghi chú, không phải câu hỏi mở của chức năng (không đưa vào `open:` theo A-65): SRS (`08_diem-mo`) còn ghi OQ-M02-022 (thứ tự sắp xếp mặc định) ở trạng thái mở, tệp dùng `Code` tăng dần; BR-M02-175 (`inherit_from`, `default: deny`) lệch với mô hình quyền theo `Controller/Action` của PMS (xem mục Phạm vi dữ liệu & quyền); BR-M02-169 e cho `CreatedUser` trống còn A-59 đặt `CreatedUser` NOT NULL (0 cho dữ liệu nạp bằng script, người đang đăng nhập cho dữ liệu do ứng dụng tạo, kể cả Kho chính do K77) — tệp theo A-59.
- Đã sửa theo soát chéo 2026-11-21 (mặc định ◐ của AI, dev đã duyệt gộp theo mặc định ngày 2026-11-21 (A-81)): R-02-16-17 (`CreatedUser` của Kho chính do K77 tạo là người đang đăng nhập, khớp F-02-01); R-02-16-10 (ngoại lệ ô Kho nguồn của Chuyển kho F-12-07); DC-12 đếm qua danh sách tham chiếu logic, không phải khoá ngoại vật lý (R-02-16-12, A-60); nhãn bộ lọc "Ngừng sử dụng".
