---
id: F-12-02
name: Sổ biến động kho
module: Inventory
module_no: 12
actor: QUAN_LY_KHO — Quản lý kho
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §2.8 §4, doc/modules/MOD-12_kho-toi-thieu/04_F02_so-bien-dong-kho.md, doc/modules/MOD-12_kho-toi-thieu/01_quy-tac-chung.md, doc/modules/MOD-12_kho-toi-thieu/05_du-lieu.md, doc/modules/MOD-12_kho-toi-thieu/07_nghiem-thu_F02.md, doc/modules/MOD-12_kho-toi-thieu/08_diem-mo.md, A-09, A-10, A-41, A-42, A-59, A-72, Q-66, Q-67, OQ-M12-007, BR-M12-001, BR-M12-002, BR-M12-004, BR-M12-005, BR-M12-006, BR-M12-007, BR-M12-008, BR-M12-010, BR-M12-016, BR-M12-021, BR-M12-022, BR-M12-023, BR-M12-024, BR-M12-079, BR-M12-080, BR-M12-084, BR-M12-087, DC-14, INV-01, INV-20]
tables:
  - sql-table/StockMovement.sql | chi-doc
  - sql-table/Product.sql | chi-doc
  - sql-table/Warehouse.sql | chi-doc
  - sql-table/Unit.sql | chi-doc
  - sql-table/TransactionItem.sql | chi-doc
enums: [EStockMovementType]
open: []
---

# F-12-02 — Sổ biến động kho

## Mục tiêu
Cho Quản lý kho (và Thu ngân, Quản lý theo SRS) xem lịch sử mọi dòng nhập, xuất, điều chỉnh của sản phẩm theo dõi kho, lọc theo sản phẩm, kho, loại, nguồn và khoảng ngày. **Sổ chỉ đọc: không sửa, không xoá dòng nào**; mỗi dòng cho biết ai ghi, khi nào, ở kho nào, do thao tác tay hay do giao dịch Folio tự sinh, và (với chuyển kho) thuộc phiếu nào.

Chức năng nằm ở §4 của tệp luồng (`16_NEW_BusinessFlow.md`, mục 2.8 và §4), KHÔNG phải key quy trình: tác nhân Quản lý kho (`QUAN_LY_KHO`), loại "Đọc" (A-42). Sổ gồm các dòng do năm nguồn ghi: Nhập kho K57 (F-12-03), Chuyển kho K58 (F-12-07), ghi kho tự động K59 (F-12-05), điều chỉnh theo phiếu kiểm kê K60 đến K64 (F-12-04, F-12-06); mọi dòng ở trạng thái cuối `SK.DaGhi`. Tồn tính ra từ sổ này ở F-12-01.

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO (quyền theo `Controller/Action` ở SSO, A-09; luồng phẳng D12), khách sạn đã chọn thuộc tập khách sạn được gán (INV-05) và chọn rồi không đổi (D13); client gửi `HotelId` trong mỗi request (A-10).
- Khách sạn có thể chưa có dòng sổ nào hoặc chưa có ngày hệ thống: màn vẫn mở được (R-12-02-20, R-12-02-21).
- Bảng đã có: `StockMovement`, `Product`, `Warehouse`, `Unit`, `TransactionItem` (A-72).

## Luồng chính
**Xem sổ** (M12-F02-VIEW, LF-M12-01)
1. Người dùng mở chức năng với khách sạn đã chọn: hệ thống hiện trang đầu (50 dòng) của sổ, sắp theo `Date` giảm dần rồi `Id` giảm dần (dòng mới nhất ở trên) [theo mặc định OQ-M12-007 của SRS].
2. Người dùng lọc theo Sản phẩm (một sản phẩm), Kho (chọn nhiều kho, kể cả kho đã Ngừng sử dụng; trống là mọi kho), Loại (Tất cả, Nhập kho, Xuất kho, Điều chỉnh), Nguồn (Tất cả, Thủ công, Tự sinh), Từ ngày và Đến ngày (lọc theo `Date`); các điều kiện kết hợp cùng lúc. Đổi bộ lọc thì về trang 1.
3. Từ ngày lớn hơn Đến ngày: chặn, hiện "Từ ngày không được lớn hơn Đến ngày.", không tải danh sách. Chưa có dòng nào hoặc bộ lọc không khớp: hiện trạng thái rỗng.
4. Người dùng đổi trang, đổi số dòng (tối đa 100) hoặc bấm tiêu đề cột để đổi thứ tự: máy chủ trả trang mới kèm tổng số dòng khớp.
5. Mỗi dòng hiện: Ngày, Sản phẩm (tên kèm mã), Kho, Loại, Số lượng (đúng giá trị đã lưu), Thay đổi tồn (tính ra), Nguồn (Thủ công hoặc Tự sinh), Phiếu chuyển kho (số phiếu, khi có), Ghi chú, Người tạo, Thời điểm tạo.

**Xem một dòng** (xem chi tiết, `StockMovement/Detail` [AI đề xuất, UI-12-02-1])
1. Người dùng bấm đúp hoặc nút Xem trên một dòng: hệ thống nạp lại dòng theo `Id` và `HotelId` rồi mở hộp xem (không còn thì "Dữ liệu không tồn tại"), kèm đơn vị tính của sản phẩm, mã dòng chi tiết giao dịch (dòng tự sinh) và ghi chú đủ 500 ký tự.

**Lối tắt**
1. `Nhập kho` mở hộp của F-12-03; `Chuyển kho` mở hộp của F-12-07 [AI đề xuất, UI-12-02-5]; `Phiếu kiểm kê` mở danh sách phiếu của F-12-04; trên dòng, `Xem tồn` mở F-12-01 đã lọc theo sản phẩm của dòng; trên dòng Tự sinh, `Xem giao dịch` mở giao dịch nguồn ở MOD-08 (quyền xem giao dịch do MOD-08 kiểm). Quyền ghi kiểm ở nút Lưu của chức năng đích.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-12-02-1 | Chức năng chỉ ĐỌC và KHÔNG thuộc key nào (§4 tệp luồng, loại "Đọc"): không có nút, lệnh hay API sửa hoặc xoá dòng; gọi API sửa hoặc xoá bị từ chối và dòng giữ nguyên. Sổ không có thao tác ghi nào. | 16_NEW_BusinessFlow §4, A-42, BR-M12-002, AC-M12-143 |
| R-12-02-2 | `StockMovement` chỉ ghi thêm: ứng dụng KHÔNG sửa hoặc xoá dòng nào, kể cả người có quyền cao nhất. Dòng ghi nhầm được sửa bằng một dòng Điều chỉnh (`Adjustment`) mới do phiếu kiểm kê mới sinh ra (F-12-04), có số lượng đối trừ. Chỉ cho phép phân vùng hoặc lưu trữ theo năm tài chính khi truy vết giữ nguyên. | BR-M12-002, INV-01 |
| R-12-02-3 | Mọi truy vấn mang `HotelId` của khách sạn đang mở; máy chủ đối chiếu `HotelId` của truy vấn với sản phẩm và kho trong bộ lọc, từ chối khi sai (kể cả gọi thẳng API) và không đọc dòng của khách sạn khác. | BR-M12-001, BR-M12-080, A-10, INV-05 |
| R-12-02-4 | Cột `Loại` hiện theo `Type` (`EStockMovementType`): 0 "Nhập kho" (`Import`), 1 "Xuất kho" (`Export`), 2 "Điều chỉnh" (`Adjustment`). Giá trị mới chỉ thêm ở cuối, không đổi số (CR-02). | BR-M12-004, 05_du-lieu, CR-02 |
| R-12-02-5 | Cột `Số lượng` hiện ĐÚNG giá trị đã lưu: dòng Nhập kho dương, dòng Xuất kho (Export lưu số dương), dòng Điều chỉnh có dấu (âm giảm tồn, dương tăng tồn). `Quantity` là decimal(10,3), hiện tối đa 3 chữ số thập phân. | BR-M12-022, BR-M12-004, AC-M12-042 |
| R-12-02-6 | Cột `Thay đổi tồn` TÍNH RA, không lưu: Nhập kho là cộng `Quantity`, Xuất kho là trừ `Quantity` (số âm), Điều chỉnh là `Quantity` có dấu. Vì vậy dòng Xuất kho hiện Số lượng dương nhưng Thay đổi tồn âm (giải chỗ SRS cũ mô tả dấu không khớp, GAP-09). | BR-M12-022, GAP-09, INV-09, AC-M12-042 |
| R-12-02-7 | Cột `Nguồn` TÍNH RA: "Thủ công" khi `ReferenceTransactionItemId` trống, "Tự sinh" khi có giá trị; dòng Tự sinh hiện kèm mã dòng chi tiết giao dịch (`TransactionItem.Id`). Hai dòng của phiếu chuyển kho có `ReferenceTransactionItemId` trống nên là "Thủ công". | BR-M12-023, BR-M12-010, INV-20 |
| R-12-02-8 | Cột `Phiếu chuyển kho` hiện `TransferId` (số phiếu) khi dòng thuộc một phiếu chuyển kho (hai dòng cùng `TransferId`: một Export ở kho nguồn, một Import ở kho đích); các dòng khác để trống. | BR-M12-010, BR-M12-087, AC-M12-143 |
| R-12-02-9 | Cột `Kho` hiện tên kho theo `WarehouseId` (đọc qua `Warehouse`, VW-07); kho đã Ngừng sử dụng vẫn hiện tên vì còn dữ liệu. Mọi dòng đều có kho (`WarehouseId` bắt buộc). | BR-M12-080, BR-M12-084, 04_F02 (Trường dữ liệu) |
| R-12-02-10 | Cột `Sản phẩm` hiện `Product.Name` kèm `Product.Code`. Dòng của sản phẩm đã tắt theo dõi kho (`UseWarehouse` false) vẫn hiện trong sổ và bộ lọc Sản phẩm vẫn chọn được sản phẩm đó: đổi cờ không hồi tố, dòng đã ghi giữ nguyên. | BR-M12-001, BR-M12-005, AC-M12-039 |
| R-12-02-11 | Bộ lọc: Sản phẩm (một sản phẩm của khách sạn), Kho (một hoặc nhiều kho, trống là mọi kho), Loại (Tất cả, 0, 1, 2), Nguồn (Tất cả, Thủ công, Tự sinh), Từ ngày và Đến ngày (theo `Date`). Các điều kiện kết hợp cùng lúc; không điền đầu nào của khoảng ngày nghĩa là không giới hạn phía đó. | BR-M12-021, BR-M12-084, AC-M12-041, AC-M12-143 |
| R-12-02-12 | Từ ngày lớn hơn Đến ngày thì hiện "Từ ngày không được lớn hơn Đến ngày." và không tải danh sách (kiểm cả ở giao diện lẫn máy chủ, kể cả gọi thẳng API). | BR-M12-021, AC-M12-041 |
| R-12-02-13 | Danh sách sắp mặc định theo `Date` giảm dần rồi `Id` giảm dần; bấm tiêu đề cột đổi thứ tự; phân trang, lọc, sắp xếp và đếm ở máy chủ (DC-14), mặc định 50 dòng mỗi trang, tối đa 100, kèm tổng số dòng khớp bộ lọc. Các giá trị mặc định này do người viết SRS đề xuất. | BR-M12-024, DC-14, OQ-M12-007 (mở), AC-M12-043 |
| R-12-02-14 | Sổ KHÔNG có ô tìm nhanh từ khoá (SRS): chọn sản phẩm bằng bộ lọc Sản phẩm. Trên giao diện bộ lọc Sản phẩm là ô lọc ở tiêu đề cột Sản phẩm (luật L4). | 04_F02 (Luồng), BR-M12-021 |
| R-12-02-15 | `Date` là ngày thuần (giờ 00:00:00), hiện chỉ ngày; luôn bằng ngày hệ thống lúc ghi (không ghi lùi, không ghi tương lai). `CreatedDate` là thời điểm ghi theo giờ Việt Nam UTC+7, hiện cả giờ; bảng không có cột múi giờ. `StockMovement` KHÔNG có `UpdatedDate`, `UpdatedUser`. | BR-M12-006, BR-M12-007, BR-M12-008, D28 |
| R-12-02-16 | Cột `Người tạo` hiện tên người dùng của lõi theo `CreatedUser` (người bấm Lưu với dòng Nhập kho và Chuyển kho; người bấm Ghi phiếu hoặc Duyệt với dòng Điều chỉnh; người thực hiện trên phong bì sự kiện với dòng tự sinh). `CreatedUser` = 0 (dữ liệu nạp hoặc dòng tự sinh thiếu người thực hiện) hiện "Hệ thống"; không tìm thấy tên thì hiện mã. DDL đặt cột `NOT NULL` với 0 = Hệ thống thay cho NULL của SRS. | BR-M12-008, BR-M12-079, A-59, Q-66 (điểm 6) [AI đề xuất cách hiện] |
| R-12-02-17 | Cột `Ghi chú` hiện `Note` (tối đa 500 ký tự). Dòng Điều chỉnh luôn có ghi chú; hai dòng của phiếu chuyển kho có dạng "Chuyển kho [số phiếu]" ghép ": " và ghi chú của phiếu (cắt ở 500 ký tự). | BR-M12-004, BR-M12-087, StockMovement.sql |
| R-12-02-18 | Lối tắt: `Nhập kho` mở hộp F-12-03 và `Phiếu kiểm kê` mở danh sách phiếu F-12-04 (luôn hiện; quyền kiểm ở nút Lưu và các nút của chức năng đích); `Xem tồn` trên mỗi dòng mở F-12-01 đã lọc theo sản phẩm của dòng; `Xem giao dịch` chỉ hiện trên dòng có `ReferenceTransactionItemId` và mở giao dịch nguồn ở MOD-08 (quyền xem giao dịch do MOD-08 kiểm). | 04_F02 (bảng nút), BR-M12-023 |
| R-12-02-19 | Nút `Chuyển kho` ở đầu sổ mở hộp F-12-07: LF-M12-13 bước 1 nói hộp mở được từ M12-F02, nhưng bảng nút của M12-F02 không liệt kê nút này. Đề xuất thêm nút ở sổ cho khớp luồng. | LF-M12-13, 04_F02 (bảng nút) [AI đề xuất] |
| R-12-02-20 | Khách sạn chưa có ngày hệ thống (chưa có dòng `TimeSystem`): xem sổ vẫn dùng được (sổ không cần ngày hệ thống); chỉ các lệnh ghi ở chức năng đích bị khoá. | BR-M12-016, GAP-01, AC-M12-019 |
| R-12-02-21 | Khách sạn chưa có dòng sổ nào, hoặc bộ lọc không khớp dòng nào: hiện trạng thái rỗng (khác câu cho hai trường hợp, xem mục Giao diện), không báo lỗi. | LF-M12-01 [AI đề xuất câu chữ] |
| R-12-02-22 | Xem sổ là thao tác chỉ đọc: không có giao dịch ghi, không khoá `TimeSystem` hay `Product`, không ghi dòng `StockMovement`, không phát sự kiện, không ghi nhật ký của lõi cho thao tác xem. | 04_F02 (Hậu điều kiện); không khoá và không nhật ký [AI đề xuất] |
| R-12-02-23 | Sổ không xuất file và không in; báo cáo tồn kho và kiểm soát điều chỉnh thuộc MOD-15 (đọc VW-13). Sổ không có `Xuất Excel`. | 00_index (Không làm), BR-M12-045 |
| R-12-02-24 | Quyền theo `Controller/Action` ở SSO (A-09): danh sách `StockMovement/Index` và xem một dòng `StockMovement/Detail` là thao tác chỉ xem, không phải key [AI đề xuất tên]; mã truy vết SRS (không dùng làm tên quyền): M12-F02-VIEW. SRS cho cả Thu ngân và Quản lý; tệp luồng gán `QUAN_LY_KHO`; luồng phẳng D12. | A-09, 16_NEW_BusinessFlow §4, M12-F02-VIEW |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất]. Thông điệp theo SRS khi SRS có nêu.

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Từ ngày lớn hơn Đến ngày | RANGE_INVALID | "Từ ngày không được lớn hơn Đến ngày."; chặn, không tải danh sách |
| Ngày sai định dạng, `Type` hoặc Nguồn ngoài giá trị cho phép | FILTER_INVALID | "Bộ lọc không hợp lệ."; từ chối, không đọc [AI đề xuất câu chữ] |
| Sản phẩm hoặc kho trong bộ lọc thuộc khách sạn khác, hoặc `HotelId` lệch | HOTEL_MISMATCH | Từ chối ở máy chủ, không đọc dữ liệu khách sạn kia [AI đề xuất tên mã] |
| Số trang vượt tổng số trang | (không lỗi) | Trả danh sách rỗng kèm tổng số dòng |
| Khách sạn chưa có dòng sổ nào, hoặc bộ lọc không khớp | (không lỗi) | Trạng thái rỗng (xem mục Giao diện) |
| Gọi API sửa hoặc xoá dòng sổ | NOT_SUPPORTED | Không có thao tác đó; từ chối, dòng giữ nguyên |
| Mở một dòng không còn hoặc thuộc khách sạn khác | NOT_FOUND | "Dữ liệu không tồn tại" |
| Mở giao dịch nguồn mà giao dịch không còn hoặc người dùng không có quyền xem | (do MOD-08) | MOD-08 trả "Dữ liệu không tồn tại" hoặc từ chối theo quyền của MOD-08 |
| Tải sổ lỗi hoặc quá thời gian | LOAD_FAILED | Hiện trạng thái lỗi tải kèm "Thử lại" [AI đề xuất] |

## Phạm vi dữ liệu & quyền
- Quản lý kho thấy mọi dòng sổ của khách sạn đang mở; không thấy khách sạn khác (A-10). SRS cho cả Thu ngân và Quản lý xem; tệp luồng gán `QUAN_LY_KHO` (A-40); luồng phẳng D12.
- Quyền theo `Controller/Action` ở SSO (A-09): `StockMovement/Index`, `StockMovement/Detail` [AI đề xuất]; không có quyền ghi vì chức năng không ghi. Mã truy vết SRS: M12-F02-VIEW.
- MOD-15 đọc `StockMovement` qua VW-13, không qua màn này.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `StockMovement` | SELECT | `Id`, `Date`, `ProductId`, `WarehouseId`, `Type`, `Quantity`, `ReferenceTransactionItemId`, `TransferId`, `Note`, `CreatedUser`, `CreatedDate` (lọc `HotelId`, `ProductId`, `WarehouseId`, `Type`, nguồn theo `ReferenceTransactionItemId` trống hay không, `Date`; sắp `Date` giảm dần rồi `Id` giảm dần; phân trang); `Thay đổi tồn` và `Nguồn` tính ra khi đọc, không lưu |
| `Product` | SELECT | `Id`, `HotelId`, `Code`, `Name`, `UnitId` — tên và mã ở cột Sản phẩm, danh sách bộ lọc Sản phẩm, đơn vị ở hộp xem |
| `Warehouse` | SELECT | `Id`, `HotelId`, `Code`, `Name`, `IsActive` — cột Kho và bộ lọc Kho (kể cả kho đã ngừng); bảng của MOD-02 |
| `Unit` | SELECT | `Id`, `Name` — tên đơn vị tính theo `Product.UnitId` ở hộp xem (VW-10); bảng của MOD-01 |
| `TransactionItem` | SELECT | `Id`, `TransactionId`, `HotelId` — chỉ để suy giao dịch nguồn của dòng Tự sinh cho nút `Xem giao dịch` (mở ở MOD-08); bảng của MOD-08 |
| `adm.User` (lõi) | SELECT | `Id`, `DisplayName` (dự phòng `UserName`) — tên Người tạo. Bảng lõi, không nằm ở `sql-table/` nên không khai ở `tables:` |
| Mọi bảng | INSERT / UPDATE / DELETE | Không có; chức năng chỉ đọc, không DELETE (INV-01) |

Giao dịch nguồn của dòng Tự sinh mở ở MOD-08 (bảng `Transaction` chỉ do MOD-08 đọc để hiện, chức năng này không đọc). Báo cáo tồn kho và kiểm soát điều chỉnh của MOD-15 đọc sổ qua VW-13, không qua chức năng này (F-15-09, F-15-12); MOD-15 không có bảng riêng.

## Giao diện
[dev duyệt 2026-11-21] (Q-67, theo mặc định: chấp nhận các điểm đề xuất và điểm chung ở decisions.md; A-81) Căn cứ: loại màn, cỡ hộp, nút, hàng chip và hàng tìm ở cột lấy từ khung FE (`list`, `detail-dialog` trong `fe-ui-catalog.yaml`; `ux/kinds/list.md`, `detail-dialog.md`, `ux/ux-global.md` §4b U21); cột, bộ lọc, nút và thông điệp lấy từ bảng Hành động và Trường dữ liệu của SRS (`04_F02_so-bien-dong-kho`) và AC-M12-041, 042, 043, 143. **SRS chỉ mô tả bằng chữ (bộ lọc, phân trang, danh sách cột, bốn nút), không có mockup**, nên bố cục chi tiết là thiết kế mới của AI (D10). **Màn xem (D11):** SRS không nêu màn xem một dòng, nhưng bản ghi có 11 trường hiển thị (nhiều hơn 8 cột của lưới) và người dùng chủ yếu đọc và đối chiếu, đạt hai tiêu chí của `detail-dialog.md` — nên đề xuất M2.

**Màn và luồng.** M1 Danh sách sổ biến động (`list`, chỉ đọc, nằm trong hàng tab chung của module Kho, xem UI-12-01-1) → bấm đúp hoặc nút `Xem` trên dòng → M2 Hộp xem một dòng (`detail-dialog`, `dialog-lg`, footer chỉ nút `Đóng`). Từ M1: `Nhập kho` → hộp F-12-03; `Chuyển kho` → hộp F-12-07 (UI-12-02-5); `Phiếu kiểm kê` → danh sách phiếu F-12-04; menu ⋮ của dòng: `Xem tồn` → F-12-01 đã lọc theo sản phẩm, `Xem giao dịch` (dòng Tự sinh) → giao dịch ở MOD-08. Không có màn thêm, sửa, xoá, không có hộp xác nhận.

**M1 — Danh sách sổ biến động.** Đầu trang: hàng tab chung (tab "Sổ biến động"); bên phải nút `Nhập kho` (chính), `Chuyển kho` (viền), menu ⋮ của trang có `Phiếu kiểm kê`, nút trợ giúp; KHÔNG có `Xuất Excel`, `Lịch sử` (UI-12-02-9). Hàng chip Loại: *Tất cả · Nhập kho · Xuất kho · Điều chỉnh* (kèm số đếm theo bộ lọc đang áp; mặc định "Tất cả"; UI-12-02-3). Lưới (8 cột hiện mặc định): STT · Ngày · Sản phẩm (tên đậm, dòng phụ mã) · Kho · Loại (pill xám có biểu tượng: nhập, xuất, điều chỉnh) · Số lượng (căn phải, đúng giá trị lưu) · Thay đổi tồn (căn phải, có dấu rõ "+10", "−4"; không tô đỏ, UI-12-02-7) · Nguồn (pill xám "Thủ công" / "Tự sinh"). Cột ẩn mặc định (bật trong cấu hình cột): Phiếu chuyển kho · Ghi chú · Người tạo · Thời điểm tạo (UI-12-02-2). Hàng tìm ở tiêu đề cột: **Ngày** (khoảng từ–đến, cho phép một đầu), **Sản phẩm** (chọn một, tìm qua API), **Kho** (chọn nhiều, kèm "(đã ngừng)" cho kho ngừng), **Loại** (đồng bộ với chip), **Nguồn** (Tất cả, Thủ công, Tự sinh); sắp mặc định ngày giảm dần rồi `Id` giảm dần; phân trang 50 dòng (tối đa 100). Lỗi "Từ ngày không được lớn hơn Đến ngày." hiện ngay dưới ô lọc ngày và chặn gọi. Cột tác vụ: nút `Xem` (mở M2) và menu ⋮ (`Xem tồn`; `Xem giao dịch` chỉ ở dòng Tự sinh); không có nút sửa hay xoá. Mặc định không giới hạn thời gian, đúng SRS (UI-12-02-6). Rỗng chưa có dữ liệu: "Chưa có biến động kho nào." kèm nút "Nhập kho"; rỗng do lọc: "Không có biến động khớp bộ lọc." + nút "Xóa bộ lọc"; lỗi tải: `g-error-state` + "Thử lại".

**M2 — Hộp xem một dòng (`dialog-lg`, chỉ đọc, footer `Đóng`).** Đầu hộp: tiêu đề "[Loại] · [Sản phẩm] · [Ngày dd/MM/yyyy]" kèm pill Loại; nút phụ `Xem tồn` và (dòng Tự sinh) `Xem giao dịch`; không có nút `Sửa`, `Xoá`, `Lịch sử`. Thân: `ct-info layout="table" [bordered]="true" columns="2"` (nhãn dài nhất đo bằng Chrome để đặt `labelWidth`; ô rỗng "—"):

| Nhóm | Ô | Điều kiện hiện |
|---|---|---|
| Biến động | Ngày · Loại · Sản phẩm (kèm mã) · Đơn vị tính · Kho · Số lượng · Thay đổi tồn | luôn có |
| Nguồn | Nguồn · Mã dòng chi tiết giao dịch · Phiếu chuyển kho · Ghi chú (cả hàng, nhiều dòng) | mã dòng chi tiết chỉ dòng Tự sinh; số phiếu chỉ dòng chuyển kho |
| Ghi nhận | Người tạo · Thời điểm tạo (dd/MM/yyyy HH:mm) | luôn có |

Nạp: `g-skeleton`; không còn dòng: `g-empty-state` "Dữ liệu không tồn tại"; lỗi nạp: `g-error-state` + "Thử lại".

**Hình phác (M1 / M2).**
```
 M1  Sổ biến động kho (tab)                       [Nhập kho] [Chuyển kho] [⋮] [?]
 Tất cả (6) | Nhập kho (2) | Xuất kho (3) | Điều chỉnh (1)
 STT Ngày       Sản phẩm          Kho        Loại      Số lượng Thay đổi tồn Nguồn
  1  21/11/2026 Bia 333 lon       Quầy bar   Xuất kho   2       -2           Tự sinh
  2  21/11/2026 Bia 333 lon       Quầy bar   Nhập kho   10      +10          Thủ công
  3  21/11/2026 Bia 333 lon       Kho chính  Xuất kho   10      -10          Thủ công
  4  20/11/2026 Lạc rang          Kho chính  Điều chỉnh -3      -3           Thủ công

 M2 (lg)  Xuất kho · Bia 333 lon · 21/11/2026       [Xem tồn] [Xem giao dịch] [x]
  Biến động  Ngày 21/11/2026 | Loại Xuất kho | Sản phẩm Bia 333 lon (BIA333) | Kho Quầy bar
             Số lượng 2 lon | Thay đổi tồn -2
  Nguồn      Tự sinh | Mã dòng chi tiết 1042 | Ghi chú ...
  Ghi nhận   Người tạo thu01 | Thời điểm tạo 21/11/2026 10:15
                                                                          [Đóng]
```

**Điểm cần dev quyết**
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-12-02-1 | Có màn xem một dòng M2 (đạt hai tiêu chí D11: 11 trường, đọc đối chiếu), mở bằng bấm đúp hoặc nút `Xem`; thêm quyền `StockMovement/Detail` [AI đề xuất] ngoài tệp luồng §4 (chỉ ghi "xem, lọc") | Chỉ lưới và cấu hình cột: bỏ `Detail`, Ghi chú đủ 500 ký tự và mã dòng chi tiết phải đọc ở cột ẩn, khó đọc hơn |
| UI-12-02-2 | 8 cột hiện mặc định (STT, Ngày, Sản phẩm, Kho, Loại, Số lượng, Thay đổi tồn, Nguồn); Phiếu chuyển kho, Ghi chú, Người tạo, Thời điểm tạo ẩn mặc định (xem ở M2 hoặc bật ở cấu hình cột) | Hiện Ghi chú và Người tạo, ẩn Số lượng (vì Thay đổi tồn đã nói đủ): người dùng thấy ngay ai ghi nhưng lệch chữ "Số lượng hiển thị đúng giá trị đã lưu" của SRS ở lưới mặc định |
| UI-12-02-3 | Hàng chip Loại có số đếm (qua endpoint `Count`, ngoài SRS) cùng ô lọc Loại ở tiêu đề cột; mặc định "Tất cả" | Chỉ ô lọc Loại ở tiêu đề cột, không chip và không `Count`: gọn hơn, lệch điểm chung C1 |
| UI-12-02-4 | Bộ lọc Nguồn là ô lọc ở tiêu đề cột Nguồn (Tất cả, Thủ công, Tự sinh), không có chip riêng | Thêm chip Nguồn cạnh chip Loại: nhanh hơn nhưng hai hàng chip dễ rối |
| UI-12-02-5 | Thêm nút `Chuyển kho` ở đầu sổ [AI đề xuất]: LF-M12-13 nói hộp Chuyển kho mở được từ M12-F02 nhưng bảng nút SRS của M12-F02 không có nút này | Không thêm: đúng bảng nút SRS, hộp Chuyển kho chỉ mở từ F-12-01 và từ màn chuyển kho (F-12-07) |
| UI-12-02-6 | Mặc định không giới hạn thời gian (đúng SRS: Từ ngày, Đến ngày trống là không giới hạn); không dùng `defaultTimeWindow` | Mặc định cửa sổ 31 ngày gần nhất: sổ lâu năm tải nhanh hơn nhưng "Xóa bộ lọc" về cửa sổ chứ không về tất cả, lệch SRS |
| UI-12-02-7 | Thay đổi tồn hiện dấu rõ ("+10", "−4"), không tô đỏ số âm (số âm là bình thường với dòng xuất) | Tô đỏ số âm: bắt mắt hơn nhưng gần như mọi dòng bán đều đỏ nên mất tác dụng |
| UI-12-02-8 | Số phiếu chuyển kho hiện chữ thuần ở cột ẩn "Phiếu chuyển kho" và ở M2, không liên kết sang F-12-07 | Số phiếu là liên kết mở hộp xem phiếu (M3 của F-12-07): tiện hơn nhưng thêm quyền kiểm chéo giữa hai chức năng |
| UI-12-02-9 | KHÔNG có `Xuất Excel`, `Nhập Excel`, `Lịch sử` (SRS: không xuất file; sổ chính là nhật ký của kho, không có thao tác sửa để ghi nhật ký; điểm chung C2, C3; báo cáo thuộc MOD-15) | Thêm `Xuất Excel` theo chuẩn list: thêm endpoint `Export` và mã hành động, ngoài SRS và trùng việc của MOD-15 |
| UI-12-02-10 | Menu ⋮ của trang chứa `Phiếu kiểm kê` (đã có tab riêng trong hàng tab chung của module Kho, UI-12-01-1), hai nút chính `Nhập kho` và `Chuyển kho` hiện ngoài (tối đa hai nút chính cạnh hàng tab) | Nút `Phiếu kiểm kê` hiện ngoài đúng chữ SRS "Luôn hiện": ba nút cạnh hàng tab, trùng với tab |

## Còn mở
- Giao diện: đề xuất của AI ở mục Giao diện, dev đã duyệt theo mặc định ngày 2026-11-21 (A-81).
- OQ-M12-007 (SRS, mở): giá trị mặc định của giao diện — thứ tự sắp xếp của sổ và số dòng mỗi trang. Đang dùng mặc định của SRS: `Date` giảm dần rồi `Id` giảm dần, 50 dòng mỗi trang (R-12-02-13); do chính người viết SRS đề xuất (BR-M12-024).
- SRS lệch: bảng nút của M12-F02 không có nút Chuyển kho trong khi LF-M12-13 bước 1 nói hộp Chuyển kho mở được từ M12-F02; đã đề xuất thêm nút (R-12-02-19, UI-12-02-5), không sửa SRS.
- `StockMovement.CreatedUser` ở DDL là `NOT NULL`, 0 = Hệ thống (A-59, A-81 điểm 6), trong khi SRS (BR-M12-008, BR-M12-079, `05_du-lieu`) cho NULL ở dòng tự sinh thiếu người thực hiện: màn hiện "Hệ thống" cho giá trị 0 (R-12-02-16); điểm này đã gom ở A-81, dev đã duyệt theo mặc định ngày 2026-11-21 (A-81).
- Khung nhìn VW-13, VW-07, VW-10 là của hợp đồng liên module, chưa có mã; việc đọc khung nhìn hay đọc thẳng bảng chốt ở GĐ 6. Nút `Xem giao dịch` mở màn của MOD-08 (F-08-01, chức năng xem sổ giao dịch của đơn): đích mở cụ thể chốt khi GĐ 6 ghép hai module; `TransactionItem` chỉ dùng để suy `TransactionId` [AI đề xuất].
