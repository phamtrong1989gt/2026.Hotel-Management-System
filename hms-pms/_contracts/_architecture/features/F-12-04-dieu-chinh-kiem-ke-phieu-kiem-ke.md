---
id: F-12-04
name: Điều chỉnh kiểm kê (phiếu kiểm kê)
module: Inventory
module_no: 12
actor: QUAN_LY_KHO — Quản lý kho
trang_thai: de-xuat
ma: chua-sinh
sources: [16_NEW_BusinessFlow §2.8 §3, doc/modules/MOD-12_kho-toi-thieu/04_F04_dieu-chinh-kiem-ke-phieu-kiem-ke.md, doc/modules/MOD-12_kho-toi-thieu/01_quy-tac-chung.md, doc/modules/MOD-12_kho-toi-thieu/05_du-lieu.md, doc/modules/MOD-12_kho-toi-thieu/07_nghiem-thu_F04.md, A-09, A-10, A-16, A-18, A-55, A-59, A-60, A-67, Q-66, Q-67, OQ-M12-007, OQ-M12-011, OQ-M12-013, OQ-M12-019, OQ-M12-023, XF-18, TX-13, SM-10, CF-21, DC-08, DC-14, INV-01, INV-20]
tables:
  - sql-table/StockCount.sql | doc-ghi
  - sql-table/StockCountLine.sql | doc-ghi
  - sql-table/StockMovement.sql | doc-ghi
  - sql-table/StockSetting.sql | chi-doc
  - sql-table/Warehouse.sql | chi-doc
  - sql-table/Product.sql | chi-doc
  - sql-table/Unit.sql | chi-doc
  - sql-table/TimeSystem.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
  - sql-table/CommandRequest.sql | doc-ghi
enums: [EStockCountStatus, EStockCountLineResult, EStockMovementType, EProcessLogAction]
open: [Q-67, OQ-M12-007, OQ-M12-011, OQ-M12-013, OQ-M12-019, OQ-M12-023]
---

# F-12-04 — Điều chỉnh kiểm kê (phiếu kiểm kê)

## Mục tiêu
Đưa tồn hệ thống khớp tồn thực tế sau kiểm kê bằng MỘT phiếu nhiều dòng của MỘT kho: người dùng nhập số đếm của từng sản phẩm, hệ thống tính lệch và ghi một dòng `Adjustment` cho mỗi sản phẩm có lệch, vào ngày hệ thống (BP-24). Phiếu có dòng lệch vượt ngưỡng CF-21 đi sang Chờ duyệt để người thứ hai quyết định ở F-12-06. Không sửa dòng sổ kho cũ: sai thì lập phiếu mới.

Chức năng là chức năng của ba key ở luồng 8 (tệp luồng `16_NEW_BusinessFlow.md` mục 2.8 và §3), tác nhân Quản lý kho (`QUAN_LY_KHO`):

| Key | Tên | Hành động nhật ký | Trạng thái (từ → sang) | Quyền ở tệp luồng |
|---|---|---|---|---|
| **K60** | Lập phiếu kiểm kê và nhập số đếm (phiếu thuộc đúng một kho) | `CreateStockCount` | — → `KK.Nhap` | `StockCount/Create` |
| **K61** | Ghi phiếu kiểm kê (Đã ghi ngay, hoặc Chờ duyệt khi có dòng lệch vượt ngưỡng CF-21) | `PostStockCount` | `KK.Nhap` → `KK.DaGhi` · `KK.Nhap` → `KK.ChoDuyet` | `StockCount/Post` |
| **K62** | Xoá phiếu kiểm kê nháp | `DeleteStockCount` | `KK.Nhap` → `KK.Bo` | `StockCount/Delete` |

K61 là MỘT key có hai đích do hệ thống quyết theo CF-21 (không phải hai key). `KK.Bo` là trạng thái cuối của luồng nhưng KHÔNG có giá trị ở cột `StockCount.Status` (chỉ bốn giá trị 0 đến 3): xoá phiếu nháp là xoá thật cả phiếu lẫn dòng. Duyệt và Từ chối phiếu Chờ duyệt (K63, K64) thuộc F-12-06; dòng sổ kho tự sinh từ giao dịch của Folio (K59) thuộc F-12-05.

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO, khách sạn đang mở thuộc tập khách sạn được gán, chọn rồi không đổi (A-10, D13); giai đoạn 1 luồng phẳng, vai trò quản trị có mọi quyền (A-09, D12).
- Khách sạn đã có ngày hệ thống (MOD-11, VW-01, DC-01); chưa có thì Lập phiếu, Ghi phiếu bị khoá, xem vẫn dùng được (BR-M12-016).
- Có ít nhất một sản phẩm của khách sạn có `Product.UseWarehouse` true (mọi `Status`) và ít nhất một kho đang Sử dụng (`Warehouse`, MOD-02, F-02-16).
- Người dùng đã đếm hàng thực tế trước khi nhập số đếm.
- Với Ghi phiếu: phiếu đang Nháp. CF-21 (`StockSetting.CountApprovalThreshold`) do F-12-06 đặt; chưa đặt thì phiếu không bao giờ sang Chờ duyệt.
- Bảng đã có ở `sql-table/` (Q-66). Chưa có `EventOutbox` / `EventInbox` (chờ outbox ở lõi, A-55); chức năng này không phát sự kiện nào.

## Luồng chính
**Xem danh sách phiếu** (M12-F04-VIEW)
1. Người dùng mở chức năng: hệ thống hiện phiếu của khách sạn đang mở, mới lập trước (`CreatedDate` giảm dần), 50 dòng mỗi trang; lọc bằng chip Trạng thái, Kho, khoảng Ngày đếm. Từ ngày lớn hơn Đến ngày thì hiện "Từ ngày không được lớn hơn Đến ngày." và không tải danh sách.
2. Mỗi dòng nêu Số phiếu, Ngày đếm, Kho, Trạng thái, Lý do, Số dòng, Số dòng lệch, Người lập, Người gửi, Người duyệt hoặc từ chối.
3. Người dùng mở một phiếu: hộp phiếu hiện đầu phiếu và các dòng (phân trang ở máy chủ): Sản phẩm, Đơn vị tính, Tồn lúc bắt đầu đếm, Số đếm, Lệch dự kiến, Giá trị lệch, Vượt ngưỡng, Kết quả, Tồn lúc ghi, Lệch đã ghi, Ghi chú dòng.

**Lập phiếu — key K60 `CreateStockCount` (— → `KK.Nhap`)** (M12-F04-ADD)
1. Người dùng bấm Lập phiếu (hoặc nút Kiểm kê trên một dòng của F-12-01: phiếu mới đã có dòng của sản phẩm đó): hộp mở, giao diện đọc ngày hệ thống và sinh MỘT `RequestId` cho ý định này, giữ khi bấm lại hoặc tải lại.
2. Người dùng chọn Kho (mặc định Kho chính; từ F-12-01 lấy theo bộ lọc Kho nếu đang chọn đúng một kho) và nhập Lý do; nút Lập phiếu khoá khi chưa có ngày hệ thống, chưa chọn kho, lý do thiếu hoặc quá 400 ký tự, hoặc đang xử lý.
3. Bấm Lập phiếu: máy chủ tra `RequestId` (đã Thành công thì trả phiếu đã tạo, không tạo phiếu thứ hai), kiểm khách sạn, kho đang Sử dụng; tạo `StockCount` `Draft` với `CountDate` là ngày hệ thống, `Reason`, `CreatedDate`, `CreatedUser`; lõi ghi nhật ký (`CreateStockCount`); không có dòng `StockMovement`. Hệ thống mở thẳng phiếu vừa lập.

**Thêm dòng, nhập số đếm, lưu nháp, bỏ dòng, lấy lại tồn — thao tác con của K60** (M12-F04-EDIT; không là key, A-18)
1. Trong phiếu Nháp, người dùng chọn một sản phẩm rồi bấm Thêm sản phẩm, hoặc bấm Thêm mọi sản phẩm theo dõi kho: hệ thống thêm dòng, tính `ExpectedStock` (tồn của kho của phiếu tại ngày hệ thống, LF-M12-02) và chép `Product.Price` vào `UnitPrice`.
2. Người dùng nhập Số đếm và Ghi chú dòng; hệ thống hiện ngay Lệch dự kiến, Giá trị lệch và cờ Vượt ngưỡng (tính ra, không lưu).
3. Bấm Lưu nháp, hoặc đổi trang, đổi bộ lọc khi trang đang xem có số đếm đã sửa chưa lưu: giao diện gửi lệnh Lưu nháp (mỗi lần bấm là một `RequestId` mới) kèm `ExpectedStatus`, `ExpectedUpdatedDate` và số đếm, ghi chú của các dòng đã sửa trong trang; không ghi `StockMovement`. Lưu nháp lỗi thì giữ nguyên trang và không gửi Ghi phiếu.
4. Bấm Bỏ dòng trên dòng Chưa ghi hoặc Tồn đã đổi: dòng bị xoá khỏi phiếu. Nếu phiếu còn ít nhất một dòng và mọi dòng còn lại Đã ghi, Khớp hoặc Bỏ qua thì phiếu sang `KK.DaGhi` trong cùng giao dịch.
5. Bấm Lấy lại tồn: hệ thống tính lại `ExpectedStock` và chép lại `UnitPrice` của mọi dòng cần ghi.

**Ghi phiếu — key K61 `PostStockCount` (`KK.Nhap` → `KK.DaGhi` hoặc `KK.ChoDuyet`)** (M12-F04-POST)
1. Người dùng bấm Ghi phiếu: giao diện lưu số đếm đã sửa chưa lưu bằng lệnh Lưu nháp, hiện hộp xác nhận tóm tắt (số dòng cần ghi, số dòng lệch, số dòng vượt ngưỡng), sinh `RequestId` cho ý định này; người dùng xác nhận.
2. Lệnh Ghi phiếu mang `RequestId`, `ExpectedDate`, `ExpectedStatus`, `ExpectedUpdatedDate`; KHÔNG mang số đếm và KHÔNG mang `ExpectedStock` (máy chủ dùng giá trị đã lưu ở `StockCountLine`).
3. Giao dịch đầu phiếu (TX-13): lấy khoá chia sẻ `TimeSystem` và đọc lại ngày hệ thống; lấy khoá `StockCount` độc quyền; so trạng thái và `UpdatedDate`; kiểm phiếu có dòng, mọi dòng cần ghi có số đếm hợp lệ, `HotelId`.
4. Xét CF-21 theo từng dòng cần ghi. Có ít nhất một dòng vượt ngưỡng (`CountDate` không nhỏ hơn ngày hệ thống): phiếu sang `KK.ChoDuyet`, lưu `SubmittedUser`, `SubmittedDate`, `ThresholdAtSubmit`, đặt `UpdatedDate`; KHÔNG ghi `StockMovement` nào; lõi ghi nhật ký (`PostStockCount`); kết thúc.
5. Không có dòng vượt ngưỡng (hoặc CF-21 chưa đặt): commit giao dịch đầu phiếu rồi ghi từng sản phẩm, MỖI sản phẩm một giao dịch TX-13, theo `ProductId` tăng dần: khoá `TimeSystem` chia sẻ, khoá `StockCount`, khoá `Product` độc quyền; đọc lại Kết quả dòng; tính tồn S; so S với `ExpectedStock`. Khác nhau: Kết quả Tồn đã đổi, không ghi. Bằng nhau: lệch bằng 0 thì Khớp; lệch khác 0 thì ghi MỘT dòng `Adjustment` (kho của phiếu, ngày hệ thống) và Kết quả Đã ghi; lệch quá giới hạn một dòng kho thì giữ Chưa ghi.
6. Sau dòng cuối (và cả khi không còn dòng cần ghi) hệ thống tính trạng thái phiếu: có ít nhất một dòng và mọi dòng Đã ghi, Khớp hoặc Bỏ qua thì `KK.DaGhi`; còn dòng cần ghi thì phiếu giữ Nháp. Hiện bảng kết quả từng dòng.

**Xác nhận tồn mới và ghi lại** (thao tác con của K61, `M12-F04-POST`)
1. Có dòng Tồn đã đổi: màn phiếu hiện thông báo vàng trên dòng đó nêu tồn lúc bắt đầu đếm, tồn lúc ghi, số đếm và Lệch mới (số đếm trừ tồn lúc ghi). Người dùng đếm lại và sửa số đếm nếu cần (Lưu nháp), rồi bấm Xác nhận tồn mới và ghi lại.
2. Lệnh mang `ExpectedStock` bằng tồn lúc ghi đã hiện của từng dòng Tồn đã đổi; máy chủ đặt `StockCountLine.ExpectedStock` của dòng bằng giá trị đó, chép lại `UnitPrice`, xét lại CF-21 cho các dòng cần ghi rồi chạy lại từ bước 5 của Ghi phiếu. Tồn đổi lần nữa thì dòng lại Tồn đã đổi.

**Xoá phiếu nháp — key K62 `DeleteStockCount` (`KK.Nhap` → `KK.Bo`)** (M12-F04-DELETE)
1. Người dùng bấm Xoá phiếu nháp trên phiếu Nháp không có dòng Đã ghi, Khớp hoặc Bỏ qua: hộp xác nhận nêu số dòng sẽ mất.
2. Xác nhận: máy chủ chạy một giao dịch so sánh-rồi-ghi, xoá `StockCount` cùng mọi `StockCountLine` của nó; lõi ghi nhật ký (`DeleteStockCount`). Từ chối xác nhận thì không xoá.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-12-04-1 | Mọi thao tác chỉ xử lý khách sạn đang mở; `HotelId` của phiếu, của dòng, của sản phẩm và của kho phải bằng nhau và không đổi sau khi tạo; máy chủ từ chối khi sai (kể cả gọi thẳng API) và không ghi gì. | BR-M12-001, A-10 |
| R-12-04-2 | Chức năng thuộc ba key: K60 `CreateStockCount` (— → `KK.Nhap`), K61 `PostStockCount` (`KK.Nhap` → `KK.DaGhi` hoặc `KK.ChoDuyet`), K62 `DeleteStockCount` (`KK.Nhap` → `KK.Bo`); mỗi key ghi nhật ký với đúng hành động đó. Lưu nháp, Thêm dòng, Bỏ dòng, Lấy lại tồn, Xác nhận tồn mới là thao tác con, không là key. | 16_NEW_BusinessFlow §3, A-18 |
| R-12-04-3 | Mỗi phiếu thuộc đúng MỘT kho: `StockCount.WarehouseId` bắt buộc, chọn khi lập, mặc định Kho chính (kho `KHO_CHINH`), phải là kho đang Sử dụng của khách sạn lúc lập, bất biến sau khi tạo. Khác thì từ chối "Kho không thuộc khách sạn này hoặc đã ngừng sử dụng"; thiếu thì "Vui lòng chọn kho." và khoá Lập phiếu. Muốn kiểm kê hai kho thì lập hai phiếu. | BR-M12-082, BR-M12-080 |
| R-12-04-4 | Phiếu đã lập vẫn ghi và duyệt được khi kho Ngừng sử dụng sau đó (việc đếm là để đưa tồn về đúng thực tế); dòng `Adjustment` mang kho của phiếu. | BR-M12-082, BR-M12-080 |
| R-12-04-5 | `Reason` bắt buộc: sau khi bỏ khoảng trắng đầu và cuối phải còn 1 đến 400 ký tự; thiếu thì "Vui lòng nhập lý do kiểm kê.", quá thì "Lý do kiểm kê tối đa 400 ký tự."; cả hai khoá Lập phiếu. | BR-M12-033 |
| R-12-04-6 | `StockCountLine.Note` không bắt buộc, tối đa 400 ký tự; quá thì "Ghi chú dòng tối đa 400 ký tự." dưới ô và khoá Lưu nháp. | BR-M12-033 |
| R-12-04-7 | Lập phiếu tạo `StockCount` ở `Draft` với `CountDate` là ngày hệ thống lúc lập (ngày thuần, chỉ đọc, không đổi khi Lấy lại tồn), `CreatedUser` là người lập. Một khách sạn có nhiều phiếu Nháp cùng lúc được; không có ràng buộc duy nhất ở DB. | BR-M12-051, StockCount.sql |
| R-12-04-8 | Lập phiếu từ nút Kiểm kê trên một dòng ở F-12-01 thì phiếu mới đã có dòng của sản phẩm đó; kho lấy theo bộ lọc Kho đang chọn nếu là một kho. | BR-M12-051, LF-M12-08 |
| R-12-04-9 | Khách sạn chưa có ngày hệ thống: hiện "Khách sạn chưa có ngày hệ thống"; Lập phiếu và Ghi phiếu khoá; xem danh sách phiếu vẫn dùng được. | BR-M12-016, GAP-01 |
| R-12-04-10 | Sản phẩm chọn được cho dòng: cùng khách sạn, `UseWarehouse` true, MỌI `Status` (kể cả Ngừng sử dụng, để đưa tồn sản phẩm đã ngừng về đúng thực tế). `UseWarehouse` false bị từ chối "Sản phẩm không theo dõi kho". | BR-M12-030, OQ-M12-004 (đã đóng) |
| R-12-04-11 | Mỗi sản phẩm tối đa MỘT dòng trong một phiếu: thêm lần hai bị chặn "Sản phẩm đã có trong phiếu"; chỉ mục duy nhất (`StockCountId`, `ProductId`) là chốt cuối ở DB. | BR-M12-052, StockCountLine.sql |
| R-12-04-12 | Thêm mọi sản phẩm theo dõi kho thêm mọi sản phẩm cùng khách sạn có `UseWarehouse` true chưa có dòng trong phiếu (mọi `Status`); phiếu không giới hạn số dòng ngoài số sản phẩm theo dõi kho (62 mặt hàng minibar một phiếu là bình thường). | BR-M12-052, S4-34 |
| R-12-04-13 | Lúc thêm dòng, `ExpectedStock` = tồn của (kho của phiếu, sản phẩm) tính từ sổ tại ngày hệ thống (LF-M12-02), có thể âm; Lấy lại tồn tính lại `ExpectedStock` của mọi dòng cần ghi. Tồn không lưu ở đâu khác ngoài sổ. | BR-M12-052, BR-M12-003 |
| R-12-04-14 | `UnitPrice` là `Product.Price` hệ thống chép vào dòng lúc thêm dòng, chép lại cùng lúc với `ExpectedStock` khi Lấy lại tồn hoặc Xác nhận tồn mới; người dùng không nhập; Lưu nháp, Ghi phiếu, gửi duyệt và Duyệt KHÔNG đổi; đổi `Product.Price` ở MOD-02 sau đó không đổi `UnitPrice` của dòng đã có (nên phiếu không vượt hay hết vượt ngưỡng chỉ vì giá bán đổi). Sản phẩm `Price` 0 có `UnitPrice` 0. | BR-M12-081, BR-M12-052, OQ-M12-028 (đã đóng) |
| R-12-04-15 | `CountedQuantity` từ 0 đến 9,999,999.999, tối đa 3 chữ số thập phân; sai thì "Số đếm phải từ 0 đến 9,999,999.999" dưới ô; thiếu khi Ghi phiếu thì "Dòng chưa có số đếm"; cả hai khoá Ghi phiếu. Người dùng KHÔNG nhập mức lệch: hệ thống tính lệch bằng số đếm trừ tồn lúc ghi. | BR-M12-031 |
| R-12-04-16 | Màn phiếu hiện ba giá trị tính ra, không lưu: Lệch dự kiến (số đếm trừ `ExpectedStock`, có dấu); Giá trị lệch (giá trị tuyệt đối của Lệch dự kiến nhân `UnitPrice`, làm tròn nửa lên về đồng); cờ Vượt ngưỡng. Lệch dự kiến chỉ để xem: số lệch được ghi là số tính lại dưới khoá `Product` lúc ghi. Màn KHÔNG hiện cảnh báo tồn sau điều chỉnh nhỏ hơn 0 (tồn sau khi ghi bằng số đếm, không âm). | BR-M12-034, BR-M12-014 |
| R-12-04-17 | Phiếu Chờ duyệt, Đã ghi hoặc Từ chối KHÔNG sửa số đếm, KHÔNG thêm hay bỏ dòng, KHÔNG xoá; không có nút hay lệnh làm việc đó. Trong phiếu Nháp, dòng Đã ghi, Khớp hoặc Bỏ qua KHÔNG sửa và KHÔNG bỏ; dòng Chưa ghi và Tồn đã đổi sửa và bỏ được. | BR-M12-050 |
| R-12-04-18 | Số đếm và ghi chú dòng đã sửa chưa lưu PHẢI được lưu trước khi đổi trang, đổi bộ lọc hoặc Ghi phiếu bằng lệnh Lưu nháp (`RequestId` riêng); Lưu nháp lỗi (`ERR-STATE` hoặc số đếm sai) thì không đổi trang và không gửi Ghi phiếu; trang đang xem có số đếm sai thì chặn đổi trang "Sửa số đếm sai trước khi sang trang khác."; Lưu nháp khoá khi đang xử lý hoặc có số đếm sai. | BR-M12-074, BR-M12-051 |
| R-12-04-19 | Sau lệnh Bỏ dòng, phiếu còn ít nhất một dòng và mọi dòng còn lại Đã ghi, Khớp hoặc Bỏ qua thì phiếu sang Đã ghi trong cùng giao dịch của lệnh, đặt `UpdatedDate`, lõi ghi nhật ký (phiếu Nháp không bị cụt); bỏ hết dòng thì phiếu rỗng và xoá được. | BR-M12-050, BR-M12-055, OQ-M12-024 (đã đóng) |
| R-12-04-20 | Ghi phiếu chạy trong giao dịch đầu phiếu với thứ tự kiểm: lệnh còn khớp `ExpectedStatus` và `ExpectedUpdatedDate`; phiếu có ít nhất một dòng; mọi dòng cần ghi (Kết quả Chưa ghi hoặc Tồn đã đổi) có số đếm hợp lệ; khách sạn có ngày hệ thống; `HotelId` của phiếu bằng của lệnh. Sai thì hiện lỗi dưới đúng dòng, giữ phiếu Nháp, không ghi gì. | BR-M12-053, BR-M12-074 |
| R-12-04-21 | Phiếu không còn dòng cần ghi (mọi dòng Đã ghi, Khớp hoặc Bỏ qua) thì Ghi phiếu bỏ bước xét CF-21, không ghi `StockMovement`, chỉ chạy bước tính trạng thái phiếu. | BR-M12-053, BR-M12-055 |
| R-12-04-22 | Dòng cần ghi vượt ngưỡng khi CF-21 đã đặt, Lệch (số đếm trừ `ExpectedStock`, 3 chữ số thập phân, không làm tròn) khác 0 và (CF-21 bằng 0 hoặc Giá trị lệch lớn hơn CF-21); kiểm Lệch khác 0 trước rồi so Giá trị lệch. CF-21 bằng 0: mọi dòng Lệch khác 0 vượt kể cả `Price` 0; CF-21 lớn hơn 0: `Price` 0 không vượt; bằng ngưỡng thì không vượt. CF-21 so từng dòng, không có ngưỡng tổng giá trị lệch cả phiếu. | BR-M12-053, BR-M12-034, OQ-M12-019, OQ-M12-021 (đã đóng) |
| R-12-04-23 | K61 hai đích: có ít nhất một dòng cần ghi vượt ngưỡng thì CẢ phiếu sang `KK.ChoDuyet` và KHÔNG ghi `StockMovement` nào, kể cả dòng không vượt; lưu `SubmittedUser`, `SubmittedDate`, `ThresholdAtSubmit` (CF-21 lúc gửi). Không có dòng vượt, hoặc CF-21 chưa đặt (khi đó phiếu không bao giờ sang Chờ duyệt), thì ghi từng dòng. | BR-M12-053, 16_NEW_BusinessFlow §3 K61 |
| R-12-04-24 | Ghi phiếu có dòng vượt ngưỡng mà `CountDate` nhỏ hơn ngày hệ thống thì phiếu KHÔNG sang Chờ duyệt: hiện "Phiếu lập ngày [CountDate] đã quá ngày, không gửi duyệt được; lập phiếu mới để đếm lại.", phiếu giữ Nháp, không ghi `StockMovement`, không đổi `UpdatedDate`. Phiếu qua ngày không có dòng vượt ngưỡng (hoặc CF-21 chưa đặt) vẫn ghi được. | BR-M12-075, BR-M12-077, OQ-M12-023 |
| R-12-04-25 | Ghi từng sản phẩm: MỖI sản phẩm một giao dịch TX-13, các sản phẩm theo `ProductId` tăng dần. Trong giao dịch của một sản phẩm: khoá chia sẻ `TimeSystem` rồi đọc lại ngày hệ thống; khoá `StockCount` độc quyền, so Trạng thái phiếu với `ExpectedStatus`; khoá `Product` độc quyền; đọc lại Kết quả của dòng dưới hai khoá và bỏ qua dòng đã Đã ghi, Khớp hoặc Bỏ qua do lệnh khác ghi (không tính lại); kiểm sản phẩm cùng `HotelId`. Phiếu kiểm kê không chạy qua `BatchOperation` (TX-16). | BR-M12-054, BR-M12-011, BR-M12-073 |
| R-12-04-26 | Tồn S của (kho của phiếu, sản phẩm) khác `ExpectedStock` (giá trị trong lệnh nếu lệnh nêu dòng đó, nếu không thì giá trị đã lưu) thì KHÔNG ghi: dòng có Kết quả Tồn đã đổi, `StockAtPosting` là S, `ResultMessage` là thông điệp `ERR-STATE` "Tồn của [sản phẩm] đã đổi từ [ExpectedStock] sang [S] kể từ lúc bắt đầu đếm; kiểm tra lại số đếm rồi xác nhận." | BR-M12-054, BR-M12-074 |
| R-12-04-27 | S bằng `ExpectedStock`: Lệch là số đếm đã lưu trừ S. Lệch bằng 0 thì Kết quả Khớp, `Difference` 0, không ghi dòng kho. Lệch khác 0 thì ghi đúng MỘT dòng `StockMovement`: `Type` 2 (`Adjustment`), `Quantity` bằng Lệch có dấu (âm giảm tồn, dương tăng tồn), `WarehouseId` là kho của phiếu, `Date` là NGÀY HỆ THỐNG lúc ghi (không phải `CountDate`), `ReferenceTransactionItemId` trống, `HotelId` của sản phẩm, `CreatedUser` là người bấm Ghi phiếu; Kết quả Đã ghi, đặt `Difference`, `StockAtPosting`, `StockMovementId`. | BR-M12-035, BR-M12-032, BR-M12-054 |
| R-12-04-28 | `Note` của dòng `Adjustment` có dạng "Phiếu kiểm kê [số phiếu]. [ghi chú dòng nếu có, nếu không thì lý do kiểm kê]", tối đa 500 ký tự (400 ký tự cộng phần đầu tối đa 26 ký tự cho số phiếu tới 10 chữ số). | BR-M12-033, StockMovement.sql |
| R-12-04-29 | Giá trị tuyệt đối của Lệch lớn hơn 9,999,999.999 (giới hạn `Quantity` một dòng kho) thì dòng KHÔNG được ghi: giữ Chưa ghi, `StockAtPosting` là S, `Difference` trống, `ResultMessage` "Lệch vượt giới hạn một dòng kho."; các dòng khác vẫn ghi và phiếu giữ trạng thái hiện tại. Người dùng đưa Lệch về trong giới hạn bằng Nhập kho (F-12-03), hoặc sửa số đếm rồi Xác nhận tồn mới, hoặc bỏ dòng khi phiếu còn Nháp. | BR-M12-076, BR-M12-004 |
| R-12-04-30 | Sản phẩm có `UseWarehouse` false lúc ghi (MOD-02 tắt theo dõi kho sau lúc thêm dòng) thì dòng nhận Kết quả Bỏ qua, `ResultMessage` "Sản phẩm không còn theo dõi kho; dòng này được bỏ qua.", không ghi `StockMovement`, `StockAtPosting` và `Difference` trống; tính như Khớp khi xét trạng thái phiếu và KHÔNG xử lý lại dù MOD-02 bật lại cờ. | BR-M12-054, BR-M12-005, OQ-M12-026 (đã đóng) |
| R-12-04-31 | Một dòng lỗi hoặc Tồn đã đổi KHÔNG hoàn lại dòng khác đã ghi (mỗi sản phẩm một giao dịch). Lỗi ghi của một dòng: hoàn lại giao dịch của dòng đó, dòng giữ Kết quả cũ, `ResultMessage` nêu lỗi. | BR-M12-054 |
| R-12-04-32 | Trạng thái phiếu tính sau mỗi lần chạy ghi (kể cả khi không còn dòng cần ghi) và sau lệnh Bỏ dòng: có ít nhất một dòng và mọi dòng Đã ghi, Khớp hoặc Bỏ qua thì `KK.DaGhi`; còn dòng cần ghi thì giữ nguyên trạng thái. Đã ghi là trạng thái cuối, KHÔNG chuyển lại. | BR-M12-055, BR-M12-049, SM-10 |
| R-12-04-33 | K61 có kết cục thứ ba ngoài hai đích của tệp luồng: phiếu giữ `KK.Nhap` khi còn dòng Tồn đã đổi, lệch vượt giới hạn một dòng kho hoặc dòng lỗi; người dùng xem lại rồi Xác nhận tồn mới và ghi lại. Kết cục này không có hàng riêng ở §3 (xem Còn mở). | BR-M12-055, BR-M12-076 [AI đề xuất] |
| R-12-04-34 | Xác nhận tồn mới và ghi lại: hiện lại từng dòng Tồn đã đổi (tồn lúc bắt đầu đếm, tồn lúc ghi, số đếm, Lệch mới); lệnh mang `ExpectedStock` bằng tồn lúc ghi đã hiện của từng dòng đó; máy chủ đặt `StockCountLine.ExpectedStock` bằng giá trị này ngay ở giao dịch đầu phiếu, TRƯỚC khi xét lại CF-21. Dòng không nêu trong lệnh dùng `ExpectedStock` đã lưu; nếu tồn lúc ghi khác thì dòng thành Tồn đã đổi và không được ghi (an toàn). Dòng đã Đã ghi hoặc Khớp bị bỏ qua dù lệnh mang `ExpectedStock` cũ. | BR-M12-055, BR-M12-074, BR-M12-081 |
| R-12-04-35 | Mọi lệnh đổi phiếu (Lưu nháp, Thêm dòng, Bỏ dòng, Lấy lại tồn, Xoá phiếu nháp, Ghi phiếu, Xác nhận tồn mới) viết dạng so sánh-rồi-ghi: mang `ExpectedStatus` và `ExpectedUpdatedDate`; dưới khoá `StockCount` mà lệch thì `ERR-STATE` "Phiếu kiểm kê [số phiếu] đã đổi từ lúc bạn mở (trạng thái hiện tại: [trạng thái]); tải lại phiếu rồi làm lại." và không ghi gì. Mỗi lần ghi vào phiếu hoặc một dòng đặt `UpdatedDate`, `UpdatedUser` của phiếu và `UpdatedDate` mới PHẢI lớn hơn giá trị cũ; lệnh thành công trả `UpdatedDate` mới để dùng cho lệnh kế tiếp. Lệnh nhiều giao dịch so cả hai ở giao dịch đầu phiếu, giao dịch từng sản phẩm và giao dịch tính trạng thái chỉ so Trạng thái. | BR-M12-073, SM-10 |
| R-12-04-36 | Thứ tự khoá của lệnh đổi phiếu: khoá chia sẻ `TimeSystem` TRƯỚC TIÊN, rồi khoá `StockCount` độc quyền, rồi khoá `Product` độc quyền theo `ProductId` tăng dần (lấy ngược là lỗi thiết kế). Thêm dòng và Lấy lại tồn chỉ đọc tồn nên không lấy khoá `Product`; `ExpectedStock` lưu chỉ là mốc so sánh, được kiểm lại dưới khoá `Product` lúc ghi. | BR-M12-073, BR-M12-011 |
| R-12-04-37 | Lệnh ghi mang `ExpectedDate` (ngày hệ thống màn đã đọc). `ExpectedDate` thiếu hoặc sai kiểu thì `ERR-INPUT` "Lệnh thiếu ngày hệ thống hoặc ngày không hợp lệ, hãy tải lại màn hình rồi làm lại", từ chối trước khi lấy khoá; khác ngày hệ thống hiện tại thì `ERR-DAY` "Ngày hệ thống đã đổi từ [ngày cũ] sang [ngày mới], vui lòng tải lại màn hình; chỉ ghi sang ngày mới sau khi bạn xác nhận lại."; chờ khoá `TimeSystem` quá CF-31 giây cộng 5 giây (`Hotel.GateRunTimeoutSeconds`, trống tính 60) thì `ERR-BUSY` "Hệ thống đang đóng ngày, thử lại sau ít phút". Cả ba không ghi gì, KHÔNG lưu theo `RequestId`; lệnh nhiều giao dịch dừng và dòng chưa chạy giữ nguyên Kết quả. | BR-M12-011, DC-08 |
| R-12-04-38 | `RequestId` sinh MỘT lần cho mỗi ý định: Lập phiếu, Ghi phiếu, Xác nhận tồn mới sinh khi mở hộp hoặc form và giữ khi bấm lại, gửi lại hoặc tải lại; Lưu nháp, Thêm dòng, Bỏ dòng, Lấy lại tồn, Xoá phiếu nháp không có hộp riêng nên mỗi lần bấm là thao tác mới (`RequestId` mới), còn bấm đúp lúc nút khoá và gửi lại do mất kết nối dùng cùng `RequestId`. Máy chủ tra `RequestId` TRƯỚC khi so `ExpectedDate`, `ExpectedStatus` hay lấy khoá; chỉ lưu Thành công và `ERR-STATE` ở `CommandRequest`; gửi lại cùng cặp trả kết quả cũ (Ghi phiếu: bảng kết quả từng dòng; Lập phiếu: phiếu đã tạo), không ghi lần hai. Lệnh nhiều giao dịch mất kết nối giữa chừng được chạy tiếp từ đầu: dòng đã xong bị bỏ qua và bước tính trạng thái vẫn chạy. | BR-M12-012, BR-M12-051, DC-08 |
| R-12-04-39 | Xoá phiếu nháp CHỈ với phiếu Nháp không có dòng nào Đã ghi, Khớp hoặc Bỏ qua (phiếu đã ghi một phần được giữ làm chứng từ): xoá THẬT `StockCount` cùng mọi `StockCountLine` trong một giao dịch so sánh-rồi-ghi (R-12-04-35); không có giá trị `KK.Bo` ở `StockCount.Status`. Phiếu Chờ duyệt, Đã ghi, Từ chối không xoá được. | BR-M12-050, BR-M12-073, StockCount.sql, 16_NEW_BusinessFlow §3 K62 |
| R-12-04-40 | `StockMovement` chỉ ghi thêm (INV-01): dòng `Adjustment` do phiếu sinh KHÔNG sửa, KHÔNG xoá. Điều chỉnh nhầm được sửa bằng một phiếu mới có số đếm đúng, dòng cũ giữ nguyên. Chức năng không chặn vì tồn không đủ hay tồn âm và không phát EV-13 (dòng `Adjustment` đưa tồn về số đếm không âm). | BR-M12-002, BR-M12-014, BR-M12-013, INV-01 |
| R-12-04-41 | Ghi phiếu, Ghi phiếu có dòng vượt ngưỡng và Xác nhận tồn mới là hành động nhạy cảm: lý do bắt buộc là lý do kiểm kê của phiếu; nhật ký ghi trước và sau (trạng thái phiếu trước và sau và, với mỗi dòng đã ghi, tồn trước, số đếm, lệch, tồn sau, mã dòng `StockMovement`), không xoá, không che. Lập phiếu, Lưu nháp, Thêm dòng, Bỏ dòng, Lấy lại tồn, Xoá phiếu nháp sinh nhật ký thao tác của lõi. | BR-M12-056, BR-M12-009, D32 |
| R-12-04-42 | Nhật ký ghi vào `adm.Log` của lõi cùng giao dịch với dữ liệu nghiệp vụ, MỘT dòng mỗi trường đổi (`Status`, `SubmittedUser`, `Result` của dòng…): `Action` = "trường: cũ → mới", `ObjectType` / `ObjectId` là chức năng / số phiếu, `DepartmentId` là khách sạn. Hành động quy trình ghi theo R-12-04-2; thao tác con chỉ có nhật ký thao tác, không có mã `EProcessLogAction` riêng. Không có bảng `AuditLog`. | A-67, BR-M12-009 [AI đề xuất cách ghi thao tác con] |
| R-12-04-43 | Chức năng không đọc và không ghi cột cá nhân nào của `Customer` (`FullName`, `IdentificationCard`, `Birthday`, `Phone`, `Email`, `Address`, `Note`) hay bản chép của chúng; nhật ký chỉ ghi mã người dùng của lõi và nội dung nghiệp vụ kho (lý do, ghi chú dòng, số liệu tồn). Người dùng không nhập thông tin khách vào `Reason`, `Note`. | Q-62, A-67 [AI đề xuất] |
| R-12-04-44 | Danh sách phiếu và danh sách dòng của một phiếu phân trang, lọc, sắp xếp và đếm ở máy chủ (DC-14): 50 dòng mỗi trang, tối đa 100, kèm tổng số dòng khớp bộ lọc. Bộ lọc: Trạng thái (0 `Draft`, 1 `PendingApproval`, 2 `Posted`, 3 `Rejected`; mặc định Tất cả), Kho, khoảng `CountDate`. Thứ tự mặc định `CreatedDate` giảm dần. | BR-M12-049, BR-M12-051, DC-14, OQ-M12-007 |
| R-12-04-45 | CF-21 đọc từ `StockSetting.CountApprovalThreshold` của khách sạn (một dòng mỗi khách sạn); chưa có dòng hoặc cột trống là không có ngưỡng (CR-07), MOD-12 không đặt mặc định; việc cần duyệt dựa vào ngưỡng tại lúc gửi (`ThresholdAtSubmit`), đổi CF-21 sau đó không đổi phiếu đang chờ. Đặt ngưỡng thuộc F-12-06. | BR-M12-062, CR-07, CR-09 |
| R-12-04-46 | Hàng cấp vào tủ minibar của phòng không có kho riêng theo phòng: tồn hệ thống gộp kho tổng và tủ phòng, nên người kiểm kê đếm cả tủ phòng trước khi nhập số đếm của kho chứa; khách sạn muốn tách thì tạo kho quầy hoặc kho tầng ở MOD-02 và chuyển hàng bằng Chuyển kho (F-12-07). | OQ-M12-013 [mặc định đang dùng] |
| R-12-04-47 | Bốn cột kiểm toán của `StockCount` và `StockCountLine`: `CreatedDate`, `CreatedUser` tự điền khi tạo (giờ UTC+7); `UpdatedDate`, `UpdatedUser` tự điền khi phiếu hoặc dòng đổi; `CreatedUser` 0 là Hệ thống (A-59). Dòng `StockMovement` chỉ có `CreatedDate`, `CreatedUser` (không có `UpdatedDate`, `UpdatedUser`). | BR-M12-007, BR-M12-008, A-59 |
| R-12-04-48 | Phiếu Chờ duyệt (đã gửi) và phiếu Nháp lập trước ngày hệ thống còn treo được kiểm NA-27 `KIEM_KE_TREO` ở Đóng ngày (mức Cảnh báo, không chặn; F-12-05); duyệt và từ chối phiếu Chờ duyệt do người thứ hai làm ở F-12-06 (K63, K64). | BR-M12-067, 16_NEW_BusinessFlow §3 K63 K64 |

## Ngoại lệ & mã lỗi
Mã `ERR-*` theo hợp đồng liên module; tên mã còn lại là gợi ý [AI đề xuất], chốt ở GĐ 6. Thông điệp theo SRS.

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Chưa chọn kho khi lập phiếu | REQUIRED | "Vui lòng chọn kho."; khoá Lập phiếu |
| Kho thuộc khách sạn khác hoặc đã ngừng sử dụng | WAREHOUSE_INVALID | "Kho không thuộc khách sạn này hoặc đã ngừng sử dụng"; không ghi |
| `Reason` thiếu hoặc quá 400 ký tự | REQUIRED / LENGTH | "Vui lòng nhập lý do kiểm kê." / "Lý do kiểm kê tối đa 400 ký tự."; khoá Lập phiếu |
| `Note` dòng quá 400 ký tự | LENGTH | "Ghi chú dòng tối đa 400 ký tự."; khoá Lưu nháp |
| Sản phẩm không theo dõi kho | PRODUCT_NOT_TRACKED | "Sản phẩm không theo dõi kho"; không thêm dòng |
| Sản phẩm đã có trong phiếu | LINE_DUPLICATE | "Sản phẩm đã có trong phiếu"; không thêm dòng |
| Số đếm âm, vượt giới hạn hoặc quá 3 chữ số thập phân | COUNT_INVALID | "Số đếm phải từ 0 đến 9,999,999.999" dưới ô; khoá Ghi phiếu |
| Dòng cần ghi chưa có số đếm | COUNT_REQUIRED | "Dòng chưa có số đếm"; khoá Ghi phiếu |
| Đổi trang khi trang đang xem có số đếm sai | PAGE_BLOCKED | "Sửa số đếm sai trước khi sang trang khác."; giữ trang |
| Từ ngày lớn hơn Đến ngày | RANGE_INVALID | "Từ ngày không được lớn hơn Đến ngày."; không tải danh sách |
| Khách sạn chưa có ngày hệ thống | NO_SYSTEM_DATE | "Khách sạn chưa có ngày hệ thống"; khoá Lập phiếu, Ghi phiếu |
| Phiếu hoặc `UpdatedDate` đã đổi từ lúc mở | ERR-STATE | "Phiếu kiểm kê [số phiếu] đã đổi từ lúc bạn mở (trạng thái hiện tại: [trạng thái]); tải lại phiếu rồi làm lại."; lưu theo `RequestId`; giao diện sinh `RequestId` mới |
| Sửa, thêm, bỏ dòng hoặc xoá trên phiếu không phải Nháp, hoặc sửa dòng Đã ghi, Khớp, Bỏ qua | NOT_SUPPORTED | Không có nút; từ chối nếu gọi thẳng API |
| Xoá phiếu đã có dòng Đã ghi, Khớp hoặc Bỏ qua | DELETE_NOT_ALLOWED | Từ chối, không xoá [AI đề xuất tên mã và câu chữ] |
| Ghi phiếu có dòng vượt ngưỡng mà `CountDate` nhỏ hơn ngày hệ thống | SUBMIT_AFTER_DAY | "Phiếu lập ngày [CountDate] đã quá ngày, không gửi duyệt được; lập phiếu mới để đếm lại."; phiếu giữ Nháp |
| Tồn lúc ghi khác `ExpectedStock` | ERR-STATE (kết quả dòng) | Dòng Tồn đã đổi, không ghi; thông báo vàng, người dùng Xác nhận tồn mới và ghi lại |
| Lệch vượt 9,999,999.999 | QUANTITY_LIMIT | "Lệch vượt giới hạn một dòng kho."; dòng giữ Chưa ghi |
| Sản phẩm không còn theo dõi kho lúc ghi | (kết quả dòng) | Dòng Bỏ qua: "Sản phẩm không còn theo dõi kho; dòng này được bỏ qua." |
| Ngày hệ thống đổi giữa lúc mở màn và lúc ghi | ERR-DAY | "Ngày hệ thống đã đổi từ [ngày cũ] sang [ngày mới], vui lòng tải lại màn hình; chỉ ghi sang ngày mới sau khi bạn xác nhận lại."; không lưu theo `RequestId` |
| `ExpectedDate` thiếu hoặc không hợp lệ | ERR-INPUT | "Lệnh thiếu ngày hệ thống hoặc ngày không hợp lệ, hãy tải lại màn hình rồi làm lại"; không ghi, không lưu |
| Chờ khoá `TimeSystem` quá CF-31 giây cộng 5 giây | ERR-BUSY | "Hệ thống đang đóng ngày, thử lại sau ít phút"; giữ hộp; không lưu theo `RequestId` |
| Gửi lại cùng `RequestId` đã Thành công | ERR-DUP | Trả kết quả cũ, không ghi lần hai |
| Sản phẩm, kho hoặc phiếu thuộc khách sạn khác | HOTEL_MISMATCH | Từ chối ở máy chủ, không ghi |
| Phiếu hoặc sản phẩm không còn | NOT_FOUND | "Dữ liệu không tồn tại" |

## Phạm vi dữ liệu & quyền
- Người dùng chỉ thấy và xử lý phiếu của khách sạn đang mở (A-10, D13); giai đoạn 1 luồng phẳng (D12). SRS cho cả Nhân viên kho và Quản lý lập phiếu; tệp luồng gán K60 đến K62 cho `QUAN_LY_KHO` (A-16), luồng phẳng nên không chặn ai.
- Quyền theo `Controller/Action` ở SSO (A-09), tên ở tệp luồng §3: K60 `StockCount/Create`, K61 `StockCount/Post`, K62 `StockCount/Delete`. Xem danh sách và mở phiếu là thao tác chỉ xem, không là key (tên `StockCount/Index` [AI đề xuất]). Thao tác con Lưu nháp, Thêm dòng, Bỏ dòng, Lấy lại tồn dùng quyền `StockCount/Edit` [AI đề xuất]; Xác nhận tồn mới dùng quyền của Ghi phiếu (`StockCount/Post`). Mã truy vết SRS (không dùng làm tên quyền): `M12-F04-VIEW`, `-ADD`, `-EDIT`, `-DELETE`, `-POST`; Ghi phiếu khai `inherit_from` mã `M12-F04-ADD` để quyền cũ vẫn ghi được (BR-M12-056).
- Duyệt, Từ chối và đặt ngưỡng CF-21 không thuộc chức năng này (F-12-06).

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `StockCount` | SELECT | `Id`, `HotelId`, `WarehouseId`, `Status`, `CountDate`, `Reason`, `SubmittedUser`, `SubmittedDate`, `ThresholdAtSubmit`, `ResolvedUser`, `ResolvedDate`, `ResolveNote`, `CreatedDate`, `CreatedUser`, `UpdatedDate`, `UpdatedUser` (lọc `HotelId`, `Status`, `WarehouseId`, `CountDate`); giữ khoá độc quyền hàng phiếu khi ghi |
| `StockCount` | INSERT | `HotelId`, `WarehouseId`, `Status` (0), `CountDate`, `Reason`, `CreatedDate`, `CreatedUser` — K60 |
| `StockCount` | UPDATE | `Status` (sang 1 hoặc 2), `SubmittedUser`, `SubmittedDate`, `ThresholdAtSubmit` (khi sang Chờ duyệt), `UpdatedDate`, `UpdatedUser` — K61 và thao tác con |
| `StockCount` | DELETE | một dòng phiếu Nháp không có dòng Đã ghi, Khớp, Bỏ qua — K62 (xoá thật) |
| `StockCountLine` | SELECT | mọi cột (lọc `StockCountId`, `HotelId`); Tồn lúc ghi, Lệch đã ghi là `StockAtPosting`, `Difference` |
| `StockCountLine` | INSERT | `StockCountId`, `HotelId`, `ProductId`, `ExpectedStock`, `UnitPrice`, `Result` (0), `CreatedDate`, `CreatedUser` — Thêm dòng |
| `StockCountLine` | UPDATE | `CountedQuantity`, `Note` (Lưu nháp); `ExpectedStock`, `UnitPrice` (Lấy lại tồn, Xác nhận tồn mới); `Result`, `StockAtPosting`, `Difference`, `StockMovementId`, `ResultMessage` (Ghi phiếu); `UpdatedDate`, `UpdatedUser` |
| `StockCountLine` | DELETE | một dòng Chưa ghi hoặc Tồn đã đổi (Bỏ dòng); mọi dòng của phiếu khi K62 |
| `StockMovement` | SELECT | `Type`, `Quantity`, `Date`, `WarehouseId`, `ProductId`, `HotelId` — tính tồn S tại ngày hệ thống (LF-M12-02) |
| `StockMovement` | INSERT | `HotelId`, `ProductId`, `WarehouseId` (kho của phiếu), `Type` (2), `Quantity` (lệch có dấu), `Date` (ngày hệ thống), `Note`, `CreatedDate`, `CreatedUser` — mỗi dòng có lệch khác 0 khi ghi; `ReferenceTransactionItemId`, `TransferId` trống |
| `StockSetting` | SELECT | `HotelId`, `CountApprovalThreshold` — CF-21 lúc Ghi phiếu |
| `Warehouse` | SELECT | `Id`, `HotelId`, `Code`, `Name`, `IsActive` — chọn kho, kiểm kho Sử dụng cùng khách sạn |
| `Product` | SELECT | `Id`, `HotelId`, `Code`, `Name`, `UnitId`, `Price`, `UseWarehouse`, `Status` — chọn sản phẩm, chép `UnitPrice`, kiểm cờ lúc ghi (giữ khoá độc quyền hàng sản phẩm) |
| `Unit` | SELECT | `Name` — tên đơn vị tính theo `Product.UnitId` |
| `TimeSystem` | SELECT | `HotelId`, `Date` — ngày hệ thống (VW-01), giữ khoá chia sẻ trong giao dịch ghi |
| `Hotel` | SELECT | `GateRunTimeoutSeconds` (CF-31) — thời hạn chờ khoá `TimeSystem` |
| `CommandRequest` | SELECT / INSERT | `HotelId`, `RequestId`, `ResultCode` (`OK` hoặc `ERR-STATE`), `ReasonCode`, `ResultJson`, `CreatedDate` — tra trước khi ghi, lưu kết quả Thành công và `ERR-STATE` |
| `adm.Log` (lõi; bảng của lõi nên không khai ở front matter, A-67) | INSERT | nhật ký thao tác và nhật ký đổi giá trị từng trường, cùng giao dịch với dữ liệu nghiệp vụ |

Bảng của đợt sau không khai ở `tables:` vì chưa có tệp ở `sql-table/`: không có bảng nào cần cho chức năng này. Chức năng không phát sự kiện nên không đụng `EventOutbox`; EV-13 chỉ do dòng Export, Import làm tồn âm (F-12-05, phát qua outbox của lõi [chờ A-55]), không do dòng `Adjustment`.

## Giao diện
[AI đề xuất — chờ dev duyệt, Q-67] Căn cứ: (a) nhãn cột, ô, nút và thông điệp lấy từ bảng Trường dữ liệu, Hành động và quy tắc của SRS (`04_F04_dieu-chinh-kiem-ke-phieu-kiem-ke`, `01_quy-tac-chung`); (b) loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`list`, `form-dialog`, `master-detail-dialog`, `confirm` trong `fe-ui-catalog.yaml`; `ux/kinds/list.md`, `form-dialog.md`, `master-detail-dialog.md`, `confirm.md`, `detail-dialog.md`); (c) luồng và quy tắc lấy từ chính chức năng. **SRS chỉ mô tả bằng chữ (ô, nút, cột, thông điệp), không có mockup**, nên bố cục chi tiết là thiết kế mới của AI (D10). **Hai chỗ khung FE chưa có tiền lệ**: (1) `master-detail-dialog` là "scaffold, CHƯA có mẫu biên dịch sống" và `child-grid` chỉ sửa từng dòng bằng hộp riêng, KHÔNG có ô nhập số ngay trong lưới (SRS cần nhập số đếm tại chỗ cho cả trăm dòng rồi Lưu nháp theo trang); (2) "Lưu nháp" nhiều dòng một lần là một lệnh gửi nhiều dòng, trong khi khung `child-grid` lưu từng thao tác của từng dòng. Cách thay thế ở UI-12-04-2. Mọi điểm "chưa kiểm" là chưa thử qua gate.

**Màn và luồng.** M1 Danh sách phiếu kiểm kê (`list`, trang) → **Lập phiếu** → M2 Hộp lập phiếu (`form-dialog`, `dialog-md`) → tạo xong mở M3 Hộp phiếu kiểm kê (`master-detail-dialog`, `dialog-3xl`, gộp xem và sửa theo trạng thái phiếu); bấm một dòng của M1 mở thẳng M3. Từ M3: **Ghi phiếu** → M4 Xác nhận ghi phiếu (`confirm`, `dialog-md`); **Xác nhận tồn mới và ghi lại** → M5 Xác nhận tồn mới (`confirm`, `dialog-lg`); **Xoá phiếu nháp** → M6 Xác nhận xoá phiếu nháp (`confirm`, `dialog-md`, nguy hiểm). Nút **Lịch sử** mở nhật ký thao tác của lõi. Màn xem phiếu (D11) đạt tiêu chí (nhiều trường, dòng con 1-N, hành động gắn bản ghi) nhưng sửa là thao tác chính nên gộp xem và sửa MỘT hộp M3 có chế độ đọc theo trạng thái, không dựng màn xem riêng.

**M1 — Danh sách phiếu kiểm kê.** Đầu trang: tiêu đề, nút `Lập phiếu` (chính), `Lịch sử`, trợ giúp; không có Xuất / Nhập Excel (SRS "không xuất file, không in", điểm chung C3). Hàng chip trạng thái kèm số đếm (qua endpoint `Count`): *Tất cả · Nháp · Chờ duyệt · Đã ghi · Từ chối*, mặc định "Tất cả" [AI đề xuất]. Lưới (STT đầu; 8 cột hiện mặc định): STT · Số phiếu · Ngày đếm · Kho · Trạng thái (pill: Nháp xám, Chờ duyệt cam, Đã ghi xanh, Từ chối đỏ; có chữ) · Lý do (xuống dòng, có `title`) · Số dòng · Số dòng lệch; cột ẩn mặc định, bật ở cấu hình cột: Người lập · Người gửi · Người duyệt hoặc từ chối · Ngày tạo. Tìm và lọc ở TIÊU ĐỀ CỘT (luật L4): Số phiếu (số), Ngày đếm (khoảng ngày; Từ ngày lớn hơn Đến ngày thì báo "Từ ngày không được lớn hơn Đến ngày." và không tải), Kho (chọn), Trạng thái (chip). Sắp mặc định `CreatedDate` giảm dần; phân trang 50 dòng (tối đa 100). Bấm đúp hoặc nút `Mở phiếu` trên dòng mở M3. Rỗng chưa có phiếu: "Chưa có phiếu kiểm kê" + nút "Lập phiếu"; rỗng do lọc: câu riêng + "Xóa bộ lọc"; lỗi tải: "Thử lại". Khách sạn chưa có ngày hệ thống: dải thông tin "Khách sạn chưa có ngày hệ thống", nút Lập phiếu khoá.

**M2 — Hộp lập phiếu (`dialog-md`).** Dải chỉ đọc "Ngày đếm [dd/MM/yyyy] (ngày hệ thống)". Ô: Kho* (ô chọn, các kho đang Sử dụng, mặc định Kho chính), Lý do* (nhiều dòng, ≤ 400, đếm ký tự). Lỗi hiện dưới ô. Nút: `Lập phiếu` (chính; khoá khi form chưa hợp lệ, chưa có ngày hệ thống hoặc đang xử lý), `Đóng`; KHÔNG có "Lập và thêm mới". Thành công: đóng M2, mở M3 của phiếu vừa lập, toast "Đã lập phiếu kiểm kê [số phiếu]".

**M3 — Hộp phiếu kiểm kê (`dialog-3xl`).** Đầu hộp (`g-dialog-header`): "Phiếu kiểm kê [số phiếu] · [Kho]", pill trạng thái; nút trên đầu hộp: `Lịch sử` và menu ⋮ chứa `Lấy lại tồn` và `Xoá phiếu nháp` (nguy hiểm, cuối menu; chỉ hiện trên phiếu Nháp không có dòng Đã ghi, Khớp, Bỏ qua). *Khối cha* (`ct-info` bảng, chỉ đọc): Số phiếu · Ngày đếm · Kho · Trạng thái · Lý do · Người lập · Người gửi · Người duyệt hoặc từ chối (ba ô sau chỉ hiện khi có giá trị). Dưới đó dải `g-note` theo trạng thái: Nháp có dòng Tồn đã đổi → tông vàng "N dòng có tồn đã đổi: kiểm tra số đếm rồi Xác nhận tồn mới và ghi lại"; Chờ duyệt → "Phiếu chờ người khác duyệt (khác người lập và người gửi)"; Đã ghi và Từ chối → chế độ đọc. *Khối dòng* (`child-grid`, phân trang ở máy chủ 50 dòng, tối đa 100): hàng công cụ gồm ô chọn Sản phẩm + `Thêm sản phẩm`, `Thêm mọi sản phẩm theo dõi kho` (chỉ phiếu Nháp). Cột (STT đầu; 8 hiện mặc định): STT · Sản phẩm (tên kèm mã, đơn vị tính ở dòng phụ) · Tồn lúc bắt đầu đếm · Số đếm (ô nhập số, chỉ phiếu Nháp và dòng Chưa ghi hoặc Tồn đã đổi) · Lệch dự kiến (có dấu, kèm mũi tên) · Giá trị lệch (kèm biểu tượng và chữ "Vượt ngưỡng" khi vượt) · Kết quả (pill: Chưa ghi xám, Đã ghi xanh, Khớp xanh nhạt, Tồn đã đổi vàng, Bỏ qua xám; tooltip là `ResultMessage`) · Ghi chú dòng (ô nhập, ≤ 400); cột ẩn mặc định: Tồn lúc ghi · Lệch đã ghi. Cột tác vụ: `Bỏ dòng` (chỉ dòng Chưa ghi hoặc Tồn đã đổi trên phiếu Nháp). Dòng Tồn đã đổi: nền vàng + biểu tượng cảnh báo + chữ, dòng tóm tắt "Tồn đã đổi từ [x] sang [y]; Lệch mới [z]". Dòng chưa lưu (đã sửa số đếm hoặc ghi chú) có chấm đánh dấu; số đếm sai: viền đỏ và câu lỗi dưới ô. Lọc ở tiêu đề cột: Sản phẩm (chữ), Kết quả (chọn). *Chân hộp* (`g-dialog-footer`, chỉ phiếu Nháp): `Đóng`, `Lưu nháp` (phụ; khoá khi đang xử lý hoặc có số đếm sai), `Ghi phiếu` (chính; khoá khi chưa có ngày hệ thống, còn dòng cần ghi thiếu số đếm, phiếu không có dòng nào hoặc đang xử lý), và `Xác nhận tồn mới và ghi lại` (chính, thay cho Ghi phiếu khi có dòng Tồn đã đổi). Phiếu không phải Nháp: chỉ `Đóng`. Đóng hộp khi còn thay đổi chưa lưu nháp: hỏi "Bỏ các thay đổi chưa lưu?" [đề xuất UX]. Số dòng phiếu rỗng: "Phiếu chưa có sản phẩm" + hai nút thêm.

**M4 / M5 / M6 (hộp xác nhận).** M4 (`confirm`, md, thuận): tiêu đề "Ghi phiếu kiểm kê [số phiếu]?"; hậu quả nổi bật bằng `g-note`: nếu giao diện thấy có dòng Vượt ngưỡng "Có K dòng lệch vượt ngưỡng duyệt [CF-21]: phiếu sẽ chuyển Chờ duyệt, chưa ghi vào kho" (tông cảnh báo), nếu không "Ghi N dòng điều chỉnh vào sổ kho ngày [ngày hệ thống]; dòng đã ghi không sửa, không xoá được" (tông thông tin); khung `ct-info` đối tượng (Số phiếu, Kho, Số dòng cần ghi, Số dòng lệch, Số dòng vượt ngưỡng); nút `Ghi phiếu` / `Huỷ`. Dự báo ở giao diện chỉ để báo trước, máy chủ vẫn quyết định theo CF-21 lúc ghi. M5 (`confirm`, lg, thuận): tiêu đề "Xác nhận tồn mới và ghi lại?", bảng nhỏ chỉ xem các dòng Tồn đã đổi (Sản phẩm · Tồn lúc bắt đầu đếm · Tồn lúc ghi · Số đếm · Lệch mới), câu "Tồn của các sản phẩm này đã đổi từ lúc bạn bắt đầu đếm; xác nhận nghĩa là bạn đã kiểm tra số đếm", nút `Xác nhận và ghi lại` / `Huỷ`. M6 (`confirm`, md, nguy hiểm, nút không nhận tiêu điểm mặc định): "Xoá phiếu nháp [số phiếu]?", câu "Xoá phiếu cùng [N] dòng của nó; không khôi phục được. Muốn đếm lại thì lập phiếu mới", nút `Xoá phiếu nháp` (nguy hiểm) / `Huỷ`. Sau Ghi phiếu thành công: M3 nạp lại, cột Kết quả cập nhật, toast tóm tắt "Đã ghi X dòng · Khớp Y · Tồn đã đổi Z · Bỏ qua W" (hoặc "Phiếu đã chuyển Chờ duyệt"); từ chối xác nhận: không thông báo.

**Hình phác (M1 / M3).**
```
 M1  Phiếu kiểm kê                                          [Lập phiếu] [Lịch sử]
 Tất cả (24) | Nháp (2) | Chờ duyệt (1) | Đã ghi (19) | Từ chối (2)
 STT Số phiếu Ngày đếm  Kho         Trạng thái  Lý do               Số dòng Số dòng lệch
  1  118      21/11/2026 Kho chính  Nháp        Kiểm kê cuối tháng  62      5
  2  117      20/11/2026 Quầy bar   Chờ duyệt   Kiểm quầy bar       18      3
 M3 (3xl)  Phiếu kiểm kê 118 · Kho chính  [Nháp]            [Lịch sử] [⋮]
  Ngày đếm 21/11/2026  Lý do: Kiểm kê cuối tháng  Người lập: ql_kho1
  ! 1 dòng có tồn đã đổi: kiểm tra số đếm rồi Xác nhận tồn mới và ghi lại
  [Sản phẩm v] [Thêm sản phẩm] [Thêm mọi sản phẩm theo dõi kho]
  STT Sản phẩm        Tồn bđ đếm  Số đếm   Lệch    Giá trị lệch  Kết quả       Ghi chú
   1  Coca 330ml (CC1)   24       [ 22   ]  -2      30,000        Chưa ghi      [        ]
   2  Nước suối (NS1)    10       [ 10   ]   0      0             Khớp
   3  Bia Tiger (BT1)     8       [  5   ]  -3      ▲ 90,000 Vượt  Tồn đã đổi   [hao hụt ]
                                         [Đóng] [Lưu nháp] [Xác nhận tồn mới và ghi lại]
```

**Điểm cần dev quyết**
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-12-04-1 | M3 gộp xem và sửa MỘT hộp `master-detail-dialog` `dialog-3xl` có chế độ đọc theo trạng thái phiếu (sửa là thao tác chính); khung chưa có mẫu biên dịch sống (chưa kiểm template) | (A) Hộp `dialog-fullscreen` không footer, mọi nút ở đầu hộp: rộng hơn cho lưới 8 cột nhưng nút `Lưu nháp` và `Ghi phiếu` lên đầu hộp. (B) Tách hai màn: xem (`detail-dialog`) và sửa: hai bản của cùng bố cục, dễ lệch nhau |
| UI-12-04-2 | Ô Số đếm và Ghi chú dòng nhập NGAY trong lưới bằng control ô nhập trong bảng, lưu theo trang bằng `Lưu nháp` (đúng BR-M12-074). Khung KHÔNG có ô nhập số trong `child-grid` (chưa kiểm khả thi và gate): cần ngoại lệ có tên cho "lưới có ô nhập" | (A) Mỗi dòng mở một `form-dialog` `dialog-sm` nhập số đếm và ghi chú (đúng khung, lưu từng dòng): 62 mặt hàng là 62 lần mở hộp và mất ý nghĩa Lưu nháp theo trang. (B) Nhập số đếm trong MỘT hộp bảng nhập nhanh theo trang (ô nhập có mũi tên chuyển ô), vẫn là control mới |
| UI-12-04-3 | Giữ đúng nhãn SRS: `Lập phiếu`, `Lưu nháp`, `Ghi phiếu`, `Xác nhận tồn mới và ghi lại`, `Xoá phiếu nháp`, `Lấy lại tồn`; `Lấy lại tồn` và `Xoá phiếu nháp` ở menu ⋮ đầu hộp (hộp có nhiều nút theo detail-dialog D2) | Đặt cả hai nút ra footer: dễ thấy nhưng `Xoá phiếu nháp` nằm cạnh `Ghi phiếu` dễ bấm nhầm |
| UI-12-04-4 | Ghi phiếu luôn qua M4 xác nhận, có dự báo "ghi ngay" hay "chuyển Chờ duyệt" tính ở giao diện từ cờ Vượt ngưỡng (máy chủ quyết định lúc ghi); SRS không nêu xác nhận cho Ghi phiếu, đề xuất vì ghi vào sổ chỉ ghi thêm không hoàn tác được | Không hỏi xác nhận, ghi ngay như nút thường: đúng chữ SRS, nhưng một cú bấm nhầm ghi N dòng điều chỉnh không sửa được |
| UI-12-04-5 | `Lấy lại tồn` và `Thêm mọi sản phẩm theo dõi kho` chạy ngay, chỉ có toast kết quả (thao tác không phá huỷ); Lấy lại tồn không đổi số đếm đã nhập | Hỏi xác nhận trước Lấy lại tồn vì nó đổi mốc tồn của mọi dòng cần ghi |
| UI-12-04-6 | Cột hiện mặc định ≤ 8 ở cả M1 và lưới của M3; "Vượt ngưỡng" không là cột riêng mà là biểu tượng kèm chữ trong ô Giá trị lệch; Tồn lúc ghi và Lệch đã ghi ẩn mặc định | Hiện cột Vượt ngưỡng riêng (SRS liệt kê là một cột): thành 9 cột, vượt luật "≤ 8 cột hiện mặc định" |
| UI-12-04-7 | "Số dòng lệch" ở M1 là số dòng có số đếm đã nhập và Lệch dự kiến khác 0 (SRS có cột này nhưng không định nghĩa) [AI đề xuất]; tính ở máy chủ | Chỉ đếm dòng Vượt ngưỡng: có ích cho người duyệt nhưng khác tên cột |
| UI-12-04-8 | Chip trạng thái ở M1 mặc định "Tất cả" (SRS: bộ lọc Trạng thái mặc định Tất cả); thứ tự `CreatedDate` giảm dần (OQ-M12-007) | Mặc định chip "Nháp" để thấy phiếu cần làm tiếp; hoặc sắp theo `CountDate` |
| UI-12-04-9 | Không có Xuất Excel hay in phiếu (SRS "không xuất file, không in"; điểm chung C3); phiếu giấy kiểm kê để đếm tay lấy bằng cách tự chép từ màn | Thêm nút `Xuất Excel` / in phiếu đếm trống (cột Sản phẩm, Tồn, ô Số đếm để trống): ngoài SRS, cần endpoint `Export` và thêm quy tắc "không lộ tồn cho người đếm mù" nếu muốn |
| UI-12-04-10 | Thông báo vàng "Tồn đã đổi" đặt ở dòng (nền vàng + biểu tượng + chữ) và tóm tắt ở `g-note` đầu hộp, không chỉ dựa vào màu | Chỉ tô vàng: gọn nhưng người mù màu không phân biệt |

## Còn mở
- Giao diện: toàn bộ mục Giao diện chờ dev duyệt (Q-67); đổi nhãn đầu mục thành `[dev duyệt YYYY-MM-DD]` khi duyệt.
- OQ-M12-007 (mở): thứ tự mặc định của danh sách phiếu `CreatedDate` giảm dần, 50 dòng mỗi trang, hộp thoại đóng và danh sách nạp lại sau khi lập phiếu; đang dùng mặc định này (R-12-04-44, UI-12-04-8).
- OQ-M12-011 (mở): tên cột `StockCount` và `StockCountLine` do người viết SRS đặt, chờ hợp đồng; đang dùng đúng tên ở `sql-table/StockCount.sql`, `StockCountLine.sql` (Q-66); hợp đồng đặt khác thì module đổi theo.
- OQ-M12-013 (mở): không tạo kho riêng cho từng tủ minibar; người kiểm kê đếm cả tủ phòng; đang dùng mặc định này (R-12-04-46).
- OQ-M12-019 (mở): CF-21 so từng dòng, không có ngưỡng tổng giá trị lệch của cả phiếu; phiếu 62 dòng mỗi dòng dưới ngưỡng, hoặc mọi phiếu khi chưa đặt CF-21, được một người ghi mà không cần người thứ hai; đang giữ theo hợp đồng 0.4.41 (R-12-04-22).
- OQ-M12-023 (mở): phiếu Nháp lập hôm trước, qua ngày mới gửi duyệt: đang chặn gửi duyệt khi có dòng vượt ngưỡng (R-12-04-24); phương án khác là cho Lấy lại tồn đặt lại `CountDate` về ngày hệ thống.
- Tệp luồng §3 chưa nêu: (1) kết cục thứ ba của K61 (phiếu giữ `KK.Nhap` khi còn dòng Tồn đã đổi, lệch vượt giới hạn hoặc dòng lỗi); (2) đường `KK.Nhap` → `KK.DaGhi` do lệnh Bỏ dòng (R-12-04-19), tệp luồng chỉ gắn chuyển này với K61 Ghi phiếu; (3) K61 Ghi phiếu khi không còn dòng cần ghi chỉ tính trạng thái. Đang coi cả ba là phần của K61 và ghi nhật ký `PostStockCount` [AI đề xuất]; dev quyết có sửa tệp luồng không (luật E4).
- Tệp luồng ghi K60 là "— → `KK.Nhap`" và K62 "`KK.Nhap` → `KK.Bo`", còn `StockCount.Status` chỉ có bốn giá trị (không có `KK.Bo`): xoá thật phiếu nháp (Q-66 điểm 10); không phải chỗ lệch cần sửa, chỉ nhắc để GĐ 6 không thêm giá trị 4 vào enum.
- Thao tác con (Lưu nháp, Thêm dòng, Bỏ dòng, Lấy lại tồn) chỉ có nhật ký thao tác, không có mã `EProcessLogAction` (R-12-04-42) và dùng quyền `StockCount/Edit` [AI đề xuất]; tệp luồng không có key cho các thao tác này (A-18).
- SRS (BR-M12-056) ghi Ghi phiếu có lý do bắt buộc chính là lý do kiểm kê của phiếu; không có ô lý do riêng ở M4. Đang theo SRS.
- Phiếu Chờ duyệt không có người thứ hai (OQ-M12-018) và việc duyệt thuộc F-12-06; chức năng này chỉ gửi phiếu sang `KK.ChoDuyet`.
