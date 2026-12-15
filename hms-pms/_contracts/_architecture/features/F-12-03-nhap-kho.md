---
id: F-12-03
name: Nhập kho (phiếu nhập kho)
module: Inventory
module_no: 12
actor: QUAN_LY_KHO — Quản lý kho
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §2.8 §3, doc/modules/MOD-12_kho-toi-thieu/04_F03_nhap-kho.md, doc/modules/MOD-12_kho-toi-thieu/01_quy-tac-chung.md, doc/modules/MOD-12_kho-toi-thieu/05_du-lieu.md, doc/modules/MOD-12_kho-toi-thieu/07_nghiem-thu_F03.md, doc/modules/MOD-12_kho-toi-thieu/08_diem-mo.md, A-09, A-10, A-40, A-41, A-55, A-59, A-67, A-72, A-197, Q-62, Q-66, Q-67, OQ-M12-007, BR-M12-001, BR-M12-005, BR-M12-006, BR-M12-011, BR-M12-012, BR-M12-013, BR-M12-014, BR-M12-016, BR-M12-025, BR-M12-026, BR-M12-027, BR-M12-028, BR-M12-029, BR-M12-080, BR-M12-083, DC-08, INV-09, INV-20, GAP-18, TX-13, EV-13]
tables:
  - sql-table/StockReceipt.sql | doc-ghi
  - sql-table/StockMovement.sql | doc-ghi
  - sql-table/Product.sql | chi-doc
  - sql-table/Warehouse.sql | chi-doc
  - sql-table/Unit.sql | chi-doc
  - sql-table/TimeSystem.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
  - sql-table/CommandRequest.sql | doc-ghi
enums: [EStockMovementType, EStockReceiptStatus, EProcessLogAction]
open: []
---

# F-12-03 — Nhập kho (phiếu nhập kho)

## Mục tiêu
Ghi hàng nhập vào MỘT kho của khách sạn bằng MỘT PHIẾU NHẬP KHO có nhiều dòng (A-197, dev chốt 2026-12-15: «nhập kho phải theo danh sách, lập đơn để nhập, nhập từng sản phẩm không ổn»): mỗi dòng là một sản phẩm có bật theo dõi kho (`Product.UseWarehouse`) với số lượng nhập; lưu phiếu là vào kho ngay (không nháp, không duyệt): mỗi dòng ghi một dòng sổ kho `Import` mang `StockReceiptId`, tồn của sản phẩm ở kho đó tăng đúng số lượng kể từ ngày hệ thống. Nhập sai thì HUỶ cả phiếu: hệ thống ghi một dòng `Export` đối ứng cho từng dòng, không xoá và không sửa dòng cũ. Tồn không lưu, luôn tính ra từ sổ (INV-09). Đây cũng là chỗ nhập tồn đầu kỳ cho sản phẩm vừa bật theo dõi kho (F-02-11 nhắc người dùng khi cờ `UseWarehouse` đổi từ false sang true).

Chức năng gồm hai key của luồng 8 (tệp luồng `16_NEW_BusinessFlow.md` mục 2.8 và §3), tác nhân Quản lý kho (`QUAN_LY_KHO`):

| Key | Tên | Hành động nhật ký | Trạng thái (từ → sang) | Quyền ở tệp luồng |
|---|---|---|---|---|
| **K57** | Lập phiếu nhập kho vào một kho, nhiều sản phẩm một phiếu | `ReceiveStock` | — → `PN.DaNhap` | `StockReceipt/Create` |
| **K81** | Huỷ phiếu nhập kho (lý do bắt buộc) | `CancelStockReceipt` | `PN.DaNhap` → `PN.DaHuy` | `StockReceipt/Cancel` |

Dòng sổ kho chỉ ghi thêm nên `SK.DaGhi` vẫn là trạng thái cuối duy nhất của DÒNG sổ (A-41, §2.14); trạng thái `PN.DaNhap` / `PN.DaHuy` là của PHIẾU. Các nguồn ghi kho khác thuộc chức năng khác: chuyển kho là K58 (F-12-07), ghi tự động theo giao dịch Folio là K59 (F-12-05), điều chỉnh theo phiếu kiểm kê là K60 đến K64 (F-12-04, F-12-06). Xem tồn là F-12-01, xem sổ là F-12-02.

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO và có vai trò Quản lý kho (quyền theo `Controller/Action` ở SSO, A-09; luồng phẳng D12). SRS còn cho Thu ngân nhập kho; tệp luồng gộp thành một tác nhân (A-40).
- Khách sạn đang mở thuộc tập khách sạn được gán, chọn rồi không đổi (D13); client gửi `HotelId` trong mỗi request (A-10).
- Khách sạn đã có ngày hệ thống (dòng `TimeSystem`, MOD-11): chưa có thì nút Lưu khoá (BR-M12-016).
- Có ít nhất một sản phẩm của khách sạn với `UseWarehouse` true và `Status` true (do F-02-11 cấu hình) và ít nhất một kho đang Sử dụng (Kho chính mã `KHO_CHINH` luôn có, F-02-01, F-02-16).

## Luồng chính
**Lập phiếu nhập kho — key K57 `ReceiveStock` (— → `PN.DaNhap`)** (M12-F03-ADD, LF-M12-03)
1. Người dùng mở màn Phiếu nhập kho (mục menu «Phiếu nhập kho» ngay sau «Tồn kho») rồi bấm `Nhập kho`, hoặc bấm `Nhập kho` trên một dòng sản phẩm của F-12-01 hay nút `Nhập kho` ở F-12-01 / F-12-02 (phiếu mở với sản phẩm của dòng đã nằm sẵn trong bảng hàng, số lượng để trống). Hệ thống đọc ngày hệ thống từ VW-01 và giữ làm `ExpectedDate`, sinh MỘT `RequestId` cho ý định này và giữ nó khi bấm lại hoặc tải lại, rồi mở hộp lập phiếu (M1). Khách sạn chưa có ngày hệ thống thì hiện "Khách sạn chưa có ngày hệ thống" và khoá nút Lưu.
2. Người dùng chọn kho nhập (mặc định Kho chính) và, tuỳ chọn, gõ tên nhà cung cấp.
3. Người dùng thêm TỪNG DÒNG: gõ để tìm sản phẩm, nhập số lượng, nhấn Enter (hoặc bấm `Thêm dòng`) thì dòng nằm vào bảng hàng nhập, ô tìm trống lại cho dòng kế. Gõ lại một sản phẩm đã có thì cộng số lượng vào dòng sẵn có và báo. Mỗi dòng hiện đơn vị tính (VW-10), Tồn hiện tại của kho đã chọn và Sau nhập (tính ra, chưa ghi); dòng bỏ được bằng nút xoá của dòng.
4. Người dùng bấm `Nhập kho`: giao diện gửi lệnh mang `RequestId` và `ExpectedDate` đã giữ, kho, nhà cung cấp, ghi chú và danh sách dòng (sản phẩm, số lượng).
5. Máy chủ tra `RequestId`: đã xử lý (chỉ kết quả Thành công được lưu) thì trả kết quả cũ, không ghi lần hai. Chưa có thì mở giao dịch TX-13: lấy khoá chia sẻ `TimeSystem` của khách sạn, đọc lại ngày hệ thống, so với `ExpectedDate` (khác thì `ERR-DAY`; chờ khoá quá hạn thì `ERR-BUSY`; thiếu hoặc sai `ExpectedDate` thì `ERR-INPUT`; cả ba trường hợp không ghi gì).
6. Máy chủ lấy khoá độc quyền hàng `Product` của MỌI sản phẩm trong phiếu theo thứ tự `Id` tăng dần (khoá tồn, tránh khoá chéo), rồi kiểm khách sạn, kho (cùng khách sạn, đang Sử dụng), từng sản phẩm (`UseWarehouse` true, `Status` true, không trùng), từng số lượng, ngày, nhà cung cấp và ghi chú. Vi phạm: hiện lỗi nói rõ DÒNG nào (sản phẩm nào), giữ nguyên hộp, không ghi gì (cả phiếu hoặc không gì).
7. Hợp lệ: ghi một dòng `StockReceipt` (`Status` 1) rồi mỗi dòng của phiếu một dòng `StockMovement` (khoá `Product` vẫn giữ): `Type` 0 (`Import`), `Quantity` đã nhập, `WarehouseId` là kho của phiếu, `Date` là ngày hệ thống, `StockReceiptId` là số phiếu, `ReferenceTransactionItemId` và `TransferId` trống, `HotelId` bằng `HotelId` của sản phẩm, `CreatedDate` và `CreatedUser` tự điền.
8. Ngay sau các dòng ghi, trong cùng giao dịch, máy chủ tính tồn hiện tại của (kho, sản phẩm) cho TỪNG sản phẩm (LF-M12-04): sản phẩm nào còn nhỏ hơn 0 thì ghi một EV-13 vào hàng đợi sự kiện (không đồng bộ, mang sản phẩm, kho và tồn hiện tại của kho); từ 0 trở lên thì không phát gì.
9. Commit; lõi ghi MỘT dòng nhật ký thao tác hành động `ReceiveStock` cho cả phiếu cùng giao dịch; giao diện hiện thông báo thành công, đóng hộp và nạp lại danh sách nơi đã mở hộp (OQ-M12-007).

**Huỷ phiếu nhập kho — key K81 `CancelStockReceipt` (`PN.DaNhap` → `PN.DaHuy`)**
1. Người dùng mở phiếu (M3) và bấm `Huỷ phiếu`, hộp xác nhận hiện số phiếu, số dòng và, nếu có, các sản phẩm sẽ ÂM kho sau khi huỷ; lý do bắt buộc. Giao diện sinh `RequestId` mới cho ý định này.
2. Máy chủ tra `RequestId`; mở giao dịch: khoá chia sẻ `TimeSystem` (đọc ngày hệ thống hiện tại), khoá `Product` độc quyền của mọi sản phẩm trong phiếu theo `Id` tăng dần, RỒI mới đọc lại phiếu: phiếu không phải `PN.DaNhap` (đã huỷ trước đó) thì `ERR-STATE` "Phiếu này đã được huỷ", không ghi gì.
3. Với mỗi dòng của phiếu ghi một dòng `Export` (cùng sản phẩm, kho, số lượng; `Date` là ngày hệ thống lúc huỷ; `StockReceiptId` là số phiếu; `Note` "Huỷ phiếu nhập số N"), đổi phiếu sang `Status` 2 kèm `CancelledDate`, `CancelledUser`, `CancelReason`, phát EV-13 cho từng sản phẩm còn tồn nhỏ hơn 0, rồi commit; lõi ghi dòng nhật ký `CancelStockReceipt` (lý do là lý do huỷ). Huỷ KHÔNG bị chặn vì tồn không đủ (R-12-03-16): chỉ cảnh báo.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-12-03-1 | Chức năng thuộc hai key của luồng 8 (tác nhân `QUAN_LY_KHO`): K57 `ReceiveStock` (quyền `StockReceipt/Create`, `— → PN.DaNhap`) và K81 `CancelStockReceipt` (quyền `StockReceipt/Cancel`, `PN.DaNhap → PN.DaHuy`). Mỗi lần lưu thành công ghi đúng MỘT dòng `StockReceipt`, mỗi dòng của phiếu đúng một dòng sổ kho `Import` và đúng một dòng nhật ký thao tác `ReceiveStock`; `SK.DaGhi` là trạng thái cuối của dòng sổ, không có key đi ra. | 16_NEW_BusinessFlow §3 (K57, K81), §2.14, A-40, A-41, A-197 |
| R-12-03-2 | Mọi lệnh và truy vấn mang `HotelId` của khách sạn đang mở. `HotelId` của phiếu và của mọi dòng ghi bằng `HotelId` của sản phẩm; kho cũng phải cùng `HotelId` với sản phẩm và với lệnh. Sai thì từ chối và không ghi gì, kể cả khi gọi thẳng API không qua giao diện. | BR-M12-001, BR-M12-080, A-10, INV-05 |
| R-12-03-3 | Mỗi dòng có Sản phẩm bắt buộc, chỉ nhận sản phẩm cùng khách sạn có `UseWarehouse` true và `Status` true; danh sách chọn chỉ gồm sản phẩm đạt. Chưa chọn thì không thêm được dòng ("Vui lòng chọn sản phẩm."). Lệnh gọi thẳng bị từ chối, nêu rõ dòng sai: không có `ProductId` thì cùng thông điệp trên; `UseWarehouse` false thì "Sản phẩm không theo dõi kho"; `Status` false thì "Sản phẩm đã ngừng sử dụng" (Nhập kho không cho sản phẩm Ngừng sử dụng); sản phẩm khác khách sạn theo R-12-03-2. Sản phẩm điền sẵn khi mở từ F-12-01 chỉ là gợi ý của giao diện, máy chủ vẫn kiểm đủ. | BR-M12-025, BR-M12-005, OQ-M12-004 (đã đóng), GAP-18, INV-16 |
| R-12-03-4 | Một phiếu nhập vào đúng MỘT kho (nhập vào hai kho là hai phiếu). Kho bắt buộc, là kho đang Sử dụng của khách sạn đang mở, điền sẵn Kho chính (kho có `Code` `KHO_CHINH`) hoặc kho của dòng khi mở từ F-12-01 ở chế độ theo từng kho. Lệnh gọi thẳng không mang `WarehouseId` bị từ chối "Vui lòng chọn kho." và không ghi; kho khác khách sạn hoặc đã Ngừng sử dụng bị từ chối "Kho không thuộc khách sạn này hoặc đã ngừng sử dụng". Kho đã Ngừng sử dụng không có trong danh sách chọn. | BR-M12-083, BR-M12-080, BR-M12-001, AC-M12-144 |
| R-12-03-5 | `Quantity` của mỗi dòng bắt buộc, lớn hơn 0, tối đa 9.999.999,999 và tối đa 3 chữ số thập phân. Không đạt thì khoá nút Lưu và hiện dưới đúng ô Số lượng của dòng MỘT thông điệp, xét theo thứ tự: trống hoặc nhỏ hơn hoặc bằng 0 thì "Số lượng nhập phải lớn hơn 0"; lớn hơn 9.999.999,999 thì "Số lượng nhập tối đa 9.999.999,999"; quá 3 chữ số thập phân thì "Số lượng nhập tối đa 3 chữ số thập phân". Lệnh gọi thẳng bị từ chối cùng thông điệp kèm tên sản phẩm của dòng sai, không ghi. | BR-M12-026, BR-M12-004, AC-M12-002, AC-M12-003 |
| R-12-03-6 | Số lượng tính theo ĐÚNG đơn vị tính của sản phẩm (đơn vị hiện cạnh số lượng của dòng, lấy tên `Unit` theo `Product.UnitId` mỗi lần xem, VW-10); KHÔNG quy đổi đơn vị (người nhập tự đổi thùng ra lon) và không có ô quy đổi. MOD-12 không lưu bản sao tên đơn vị nên đổi `Name` của đơn vị đang dùng làm số lượng đã ghi đổi nghĩa; MOD-12 không chặn việc đó, MOD-01 đã làm cảnh báo xác nhận. Nhập nhầm đơn vị thì huỷ phiếu rồi lập phiếu mới (R-12-03-26), hoặc sửa bằng phiếu kiểm kê (F-12-04). | BR-M12-026, OQ-M12-020 (đã đóng), OQ-M12-025 (đã đóng) |
| R-12-03-7 | `Date` của phiếu và của mọi dòng Import luôn là ngày hệ thống của khách sạn lúc ghi (ngày thuần, giờ 00:00:00): hộp không có ô chọn ngày; lệnh mang `Date` nhỏ hơn hoặc lớn hơn ngày hệ thống bị từ chối "Ngày phải bằng ngày hệ thống [ngày hệ thống]" và không ghi. Không ghi lùi, không ghi tương lai. Mọi so sánh ngày dùng ngày hệ thống (DC-01), không dùng ngày đồng hồ. | BR-M12-006, BR-M12-027, BR-M12-007, INV-20, DC-01, AC-M12-007 |
| R-12-03-8 | `Note` của phiếu không bắt buộc, tối đa 500 ký tự, bỏ khoảng trắng đầu và cuối; quá 500 ký tự thì khoá nút Lưu và hiện "Ghi chú tối đa 500 ký tự." (500 ký tự và trống đều lưu được). | BR-M12-028, AC-M12-009 |
| R-12-03-9 | Bấm Lưu hợp lệ ghi MỘT dòng `StockReceipt` (`Status` 1, `Date` là ngày hệ thống, `CreatedDate` giờ Việt Nam UTC+7, `CreatedUser` là người bấm Lưu) và, cho mỗi dòng của phiếu, MỘT dòng `StockMovement`: `Type` 0, `Quantity` như đã nhập, `WarehouseId` là kho của phiếu, `Date` là ngày hệ thống, `StockReceiptId` là số phiếu, `ReferenceTransactionItemId` và `TransferId` trống, `HotelId` bằng `HotelId` của sản phẩm, `CreatedDate` và `CreatedUser` như phiếu. Tồn của từng sản phẩm ở kho đã chọn tăng đúng `Quantity` của dòng. Tất cả trong MỘT giao dịch: lỗi thì không có phiếu, không có dòng kho nào. | BR-M12-029, BR-M12-010, BR-M12-008, BR-M12-007, BP-22 |
| R-12-03-10 | Mỗi dòng của hộp hiện Đơn vị tính, Tồn hiện tại và Sau nhập (bằng Tồn hiện tại cộng số lượng của dòng) của KHO ĐÃ CHỌN, chỉ đọc, 3 chữ số thập phân, tính ra từ sổ tại ngày hệ thống theo LF-M12-02 và tính lại khi đổi kho; không lưu ở đâu. Sau nhập nhỏ hơn 0 thì dòng đổi sang tông cảnh báo, không chặn (R-12-03-16). | BR-M12-003, BR-M12-083, LF-M12-02, INV-09 |
| R-12-03-11 | Khách sạn chưa có dòng `TimeSystem`: VW-01 không trả ngày, hộp hiện "Khách sạn chưa có ngày hệ thống" và nút Lưu khoá; xem tồn, xem sổ và xem phiếu (F-12-01, F-12-02, M2, M3) vẫn dùng được. | BR-M12-016, GAP-01, INV-24, AC-M12-019 |
| R-12-03-12 | Lệnh lập phiếu mang `ExpectedDate` (ngày hệ thống mà hộp đã đọc từ VW-01). `ExpectedDate` thiếu hoặc không phải ngày hợp lệ thì trả `ERR-INPUT` "Lệnh thiếu ngày hệ thống hoặc ngày không hợp lệ, hãy tải lại màn hình rồi làm lại", từ chối trước khi lấy khoá. Khác ngày hệ thống đọc lại dưới khoá chia sẻ thì trả `ERR-DAY` "Ngày hệ thống đã đổi từ [ngày cũ] sang [ngày mới], vui lòng tải lại màn hình; chỉ ghi sang ngày mới sau khi bạn xác nhận lại." và không ghi gì. Lệnh huỷ không mang `ExpectedDate` (dòng đối ứng luôn mang ngày hệ thống lúc huỷ). | BR-M12-011, AC-M12-141 |
| R-12-03-13 | Lập phiếu và huỷ phiếu đều là MỘT giao dịch TX-13 với thứ tự khoá: khoá chia sẻ `TimeSystem` của khách sạn trước tiên (rồi đọc lại ngày hệ thống), sau đó khoá `Product` độc quyền của MỌI sản phẩm trong phiếu theo `Id` tăng dần (khoá tồn) TRƯỚC khi kiểm cờ, ghi dòng và tính tồn; khoá giữ tới commit. Lệnh huỷ đọc lại trạng thái phiếu SAU khi đã có khoá (không tin bản đọc trước khoá). Nhờ đó hai giao dịch đồng thời cùng sản phẩm ghi lần lượt, tồn và EV-13 của lệnh sau thấy lệnh trước, và hai lệnh huỷ cùng phiếu không ghi dòng đối ứng hai lần. | BR-M12-011, TX-13 |
| R-12-03-14 | Chờ khoá chia sẻ `TimeSystem` (Đóng ngày, Mở lại ngày hoặc Sửa ngày đang giữ) quá `Hotel.GateRunTimeoutSeconds` (CF-31, mặc định 60) cộng 5 giây, tức 65 giây khi để mặc định, thì trả `ERR-BUSY` "Hệ thống đang đóng ngày, thử lại sau ít phút", không ghi gì; giao diện giữ nguyên hộp và mọi giá trị đã nhập, mở lại nút Lưu. MOD-12 đọc CF-31 qua VW-07 và KHÔNG tự đặt thời hạn riêng; `ERR-BUSY` khác `ERR-DAY`. | BR-M12-011, CF-31, Hotel.sql |
| R-12-03-15 | `RequestId` (DC-08) do giao diện sinh cho MỖI ý định ghi (một lần lập phiếu, một lần huỷ phiếu) và giữ nguyên khi bấm lại, gửi lại hoặc tải lại màn hình; sau một lần Thành công, ý định kế tiếp mang `RequestId` MỚI. Máy chủ tra `RequestId` TRƯỚC khi so `ExpectedDate` hay lấy khoá, và chỉ lưu kết quả Thành công theo (`HotelId`, `RequestId`) ở `CommandRequest`; `ERR-BUSY`, `ERR-DAY`, `ERR-INPUT`, `ERR-STATE` và mọi từ chối khác KHÔNG lưu nên gửi lại cùng `RequestId` sau khi tải lại hoặc sau khi Đóng ngày xong vẫn chạy được. Gửi lại cùng cặp đã lưu thì trả kết quả cũ (`ERR-DUP`), không ghi lần hai; bấm đúp Lưu không ghi hai phiếu. | BR-M12-012, DC-08, INV-19, CommandRequest.sql, AC-M12-138 |
| R-12-03-16 | KHÔNG chặn nhập hay huỷ vì tồn đang âm hay sẽ âm: tồn âm là hợp lệ. Sau mọi dòng ghi, nếu tồn hiện tại của kho của dòng vẫn nhỏ hơn 0 thì phát EV-13, kể cả khi chính dòng Nhập kho vừa làm tồn tăng lên; mỗi sản phẩm còn âm phát MỘT EV-13 cho mỗi lệnh (lập phiếu hoặc huỷ phiếu), MOD-12 không gộp (MOD-14 gộp theo kho, sản phẩm, ngày hệ thống). Hộp xác nhận huỷ báo trước những sản phẩm sẽ âm để người dùng quyết. | BR-M12-014, BR-M12-013, GAP-09 |
| R-12-03-17 | EV-13 mang sản phẩm, kho và tồn hiện tại của kho đó; `HotelId` và người thực hiện nằm ở phong bì (DC-10). Phát không đồng bộ, ghi vào hàng đợi sự kiện trong CÙNG giao dịch với dòng kho; bên nhận là MOD-14 (cảnh báo cho người quản lý, luồng 11). Phát qua outbox của lõi [chờ A-55]. | BR-M12-013, DC-10, EV-13, XF-17, A-55 |
| R-12-03-18 | Dòng `StockMovement` chỉ ghi thêm: KHÔNG có nút, lệnh hay API sửa hoặc xoá dòng, kể cả người có quyền cao nhất; phiếu nhập cũng không sửa số liệu, không xoá. Ghi nhầm sửa bằng cách HUỶ phiếu (R-12-03-26) rồi lập phiếu mới, hoặc bằng một dòng Điều chỉnh của phiếu kiểm kê (F-12-04), hoặc chuyển kho (F-12-07) khi nhầm kho. | BR-M12-002, INV-01, A-197 |
| R-12-03-19 | Nhập kho KHÔNG ghi giá nhập, giá vốn, số hoá đơn, lô hay hạn dùng (`StockMovement` không có `UnitCost`; `Product.ImportPrice` chỉ tham khảo và không do chức năng này đọc hay ghi); không có danh mục nhà cung cấp, không đặt hàng nhà cung cấp, không FIFO hay FEFO. Ngoại lệ duy nhất (A-197): phiếu có ô «Nhà cung cấp» là CHỮ GÕ TAY, tối đa 200 ký tự, không bắt buộc, chỉ để người dùng nhớ hàng về từ đâu. Thêm giá vốn sau là điểm mở rộng EP-07. | BR-M12-015, EP-07, A-197 |
| R-12-03-20 | Một phiếu có từ 1 đến 200 dòng, mỗi sản phẩm TỐI ĐA MỘT dòng (đảo luật cũ «một lần lưu một sản phẩm», A-197). Giao diện gộp khi người dùng gõ lại một sản phẩm đã có (cộng số lượng vào dòng sẵn có và báo); lệnh gọi thẳng có hai dòng cùng sản phẩm bị từ chối "Sản phẩm [tên] bị nhập hai dòng", không có dòng nào, và phiếu rỗng bị từ chối "Phiếu cần có ít nhất một sản phẩm". | BR-M12-083, A-197 |
| R-12-03-21 | Nhật ký thao tác do lõi ghi vào `adm.Log` trong cùng giao dịch: MỘT dòng cho cả phiếu, hành động `ReceiveStock` (lập) hoặc `CancelStockReceipt` (huỷ, kèm lý do), `ObjectType` / `ObjectId` = chức năng / phiếu nhập, `DepartmentId` = khách sạn (A-67); lập phiếu không phải hành động nhạy cảm nên không bắt buộc lý do, huỷ thì lý do bắt buộc (R-12-03-26). Nội dung nhật ký kể số dòng và tên các sản phẩm theo kiểu số Việt. Nhập kho không chứa dữ liệu cá nhân của khách nên không áp quy tắc "đã đổi" của Q-62. | BR-M12-009, A-67, Q-62 [AI đề xuất] |
| R-12-03-22 | Dòng ghi mang ngày hệ thống lúc ghi (dòng Import mang ngày lập phiếu, dòng Export đối ứng mang ngày huỷ) nên được tính vào các kiểm theo ngày của MOD-12 ở MOD-11: Mở lại ngày và Sửa ngày hệ thống bị chặn (GATE-06) khi kho đã có dòng mang ngày từ `FromDate`, và kiểm NA-21 của Đóng ngày soi dòng ghi sai ngày. Dòng đã ghi không sửa được, muốn đổi thì huỷ phiếu hoặc bù bằng phiếu kiểm kê ở ngày hiện tại. | BR-M12-044, BR-M12-066, BR-M12-002 |
| R-12-03-23 | Tồn đầu kỳ của sản phẩm vừa bật `UseWarehouse` được nhập bằng chức năng này (hoặc phiếu kiểm kê): đổi cờ không hồi tố nên tồn bắt đầu từ 0; tắt cờ thì ngừng ghi dòng Nhập kho mới (dòng cũ giữ nguyên). F-02-11 hiện nhắc nhập tồn đầu kỳ khi cờ đổi từ false sang true; nhắc đó không chặn và không ghi dữ liệu kho. | BR-M12-005, GAP-18, F-02-11 R-02-11-18 |
| R-12-03-24 | Lưu thành công thì đóng hộp, hiện toast "Đã nhập [N] sản phẩm vào [Kho]" và nạp lại danh sách nơi đã mở (M2, F-12-01 hoặc F-12-02); KHÔNG còn nút `Nhập và nhập tiếp` của bản một sản phẩm (nhiều mặt hàng đã gõ trong cùng một phiếu). Lưu bị từ chối vì bất kỳ lý do nào thì KHÔNG có phiếu, KHÔNG có dòng kho nào, KHÔNG có EV-13 và KHÔNG có nhật ký; hộp giữ nguyên mọi dòng đã gõ để sửa. | LF-M12-03 bước 10, OQ-M12-007, A-197 |
| R-12-03-25 | Quyền theo `Controller/Action` ở SSO (A-09), controller `StockReceipt` trong nhóm «Kho hàng»: `Index` (xem danh sách), `Detail` (xem một phiếu), `Create` (K57), `Cancel` (K81); mã truy vết SRS `M12-F03-ADD` (không dùng làm tên quyền). Quyền `Stock/Receive` của bản một sản phẩm BỎ cùng API cũ (A-197). Giai đoạn 1 luồng phẳng: vai trò quản trị có tất cả quyền (D12). Nút `Nhập kho` ở F-12-01 và F-12-02 hiện theo quyền `StockReceipt/Create`. | A-09, 16_NEW_BusinessFlow §3, M12-F03-ADD, A-197 |
| R-12-03-26 | Huỷ phiếu (K81) chỉ với phiếu `PN.DaNhap`; lý do bắt buộc (sau khi bỏ khoảng trắng đầu cuối), tối đa 500 ký tự: "Vui lòng nhập lý do huỷ." / "Lý do huỷ tối đa 500 ký tự." Huỷ được vào BẤT KỲ ngày nào sau ngày lập phiếu (không giới hạn như «trong ngày»): dòng đối ứng mang ngày hệ thống lúc huỷ, nên số liệu các ngày đã đóng không đổi. Mỗi dòng của phiếu sinh đúng MỘT dòng `Export` (cùng sản phẩm, kho, số lượng), phiếu chuyển `PN.DaHuy` kèm `CancelledDate`, `CancelledUser`, `CancelReason` trong cùng giao dịch; `PN.DaHuy` là trạng thái cuối, không huỷ lần hai, không khôi phục (nhập lại thì lập phiếu mới). Phiếu khác khách sạn thì coi như không tìm thấy. | A-197, BR-M12-002 |
| R-12-03-27 | Chỉ mục duy nhất lọc `UX_StockMovement_StockReceiptId_ProductId_Type` ở DB bảo đảm mỗi (phiếu, sản phẩm) có tối đa một dòng `Import` và một dòng `Export` — hai lệnh huỷ đồng thời hay hai dòng trùng sản phẩm không thể cùng ghi. `CK_StockMovement_Receipt` chỉ cho `StockReceiptId` đi với `Import` / `Export` không có `TransferId` và `ReferenceTransactionItemId`. | A-197 |
| R-12-03-28 | Sổ biến động (F-12-02) hiện dòng Import của phiếu là «Nhập kho» với chứng từ «Phiếu nhập N», dòng Export đối ứng là «Huỷ nhập» với cùng chứng từ; nhóm lọc «Nhập kho» của F-12-02 gồm cả hai (cùng một phiếu), nhóm «Xuất kho» KHÔNG gồm dòng huỷ nhập. Báo cáo kho theo kỳ trừ số huỷ nhập khỏi cột «Nhập» và KHÔNG cộng vào cột «Xuất», để huỷ phiếu không làm đội số xuất. | A-197, F-12-02 |
| R-12-03-29 | Màn danh sách M2: một dòng một phiếu; cột Số phiếu, Ngày nhập, Kho, Nhà cung cấp, Sản phẩm (tên hai sản phẩm đầu và «+N»), Số dòng, Người nhập, Trạng thái (Đã nhập / Đã huỷ), Hành động; ô lọc theo cột (số phiếu, khoảng ngày, kho, nhà cung cấp, sản phẩm có trong phiếu, người nhập) và chip Tất cả / Đã nhập / Đã huỷ có số đếm. Phạm vi một khách sạn (một vai trò một khách sạn): KHÔNG có cột hay ô lọc Khách sạn. | A-197, UI-12-03-8 |
| R-12-03-30 | Xem một phiếu (M3) trả đủ đầu phiếu, người lập, các dòng (sản phẩm, đơn vị, số lượng) kèm Tồn hiện tại của kho của phiếu (để báo trước sản phẩm sẽ âm khi huỷ) và, với phiếu đã huỷ, người huỷ, thời điểm huỷ, lý do. | A-197 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất] (mã `ERR-*` theo hợp đồng liên module). Thông điệp theo SRS; câu không có ở SRS đánh dấu [AI đề xuất]. Lỗi theo dòng luôn kèm tên sản phẩm của dòng.

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Phiếu không có dòng nào | REQUIRED | "Phiếu cần có ít nhất một sản phẩm"; không ghi |
| Phiếu quá 200 dòng | LENGTH | "Một phiếu tối đa 200 sản phẩm"; không ghi |
| Hai dòng cùng một sản phẩm (gọi thẳng) | DUPLICATE | "Sản phẩm [tên] bị nhập hai dòng"; không ghi |
| Chưa chọn sản phẩm của dòng (kể cả gọi thẳng không có `ProductId`) | REQUIRED | "Vui lòng chọn sản phẩm."; không ghi |
| Sản phẩm của dòng có `UseWarehouse` false | PRODUCT_NOT_TRACKED | "Sản phẩm không theo dõi kho"; không ghi |
| Sản phẩm của dòng có `Status` false | PRODUCT_INACTIVE | "Sản phẩm đã ngừng sử dụng"; không ghi |
| Sản phẩm hoặc kho thuộc khách sạn khác, hoặc `HotelId` lệch | HOTEL_MISMATCH | Từ chối ở máy chủ, không ghi [AI đề xuất tên mã] |
| Chưa chọn kho (gọi thẳng không mang `WarehouseId`) | REQUIRED | "Vui lòng chọn kho."; không ghi |
| Kho khác khách sạn hoặc đã Ngừng sử dụng | WAREHOUSE_INVALID | "Kho không thuộc khách sạn này hoặc đã ngừng sử dụng"; không ghi |
| `Quantity` của dòng trống, bằng 0 hoặc âm | QUANTITY_INVALID | "Số lượng nhập phải lớn hơn 0"; khoá Lưu; không ghi |
| `Quantity` của dòng lớn hơn 9.999.999,999 | QUANTITY_TOO_LARGE | "Số lượng nhập tối đa 9.999.999,999"; không ghi |
| `Quantity` của dòng quá 3 chữ số thập phân | QUANTITY_SCALE | "Số lượng nhập tối đa 3 chữ số thập phân"; không ghi |
| `Date` khác ngày hệ thống (gọi thẳng) | DATE_NOT_SYSTEM | "Ngày phải bằng ngày hệ thống [ngày hệ thống]"; không ghi |
| `Note` quá 500 ký tự hoặc nhà cung cấp quá 200 ký tự | LENGTH | "Ghi chú tối đa 500 ký tự." / "Nhà cung cấp tối đa 200 ký tự."; khoá Lưu; không ghi |
| Khách sạn chưa có ngày hệ thống | NO_SYSTEM_DATE | "Khách sạn chưa có ngày hệ thống"; khoá Lưu; xem tồn và sổ vẫn dùng được [AI đề xuất tên mã] |
| `ExpectedDate` thiếu hoặc sai | ERR-INPUT | "Lệnh thiếu ngày hệ thống hoặc ngày không hợp lệ, hãy tải lại màn hình rồi làm lại"; không ghi; không lưu theo `RequestId` |
| Ngày hệ thống đổi giữa lúc mở hộp và lúc lưu | ERR-DAY | "Ngày hệ thống đã đổi từ [ngày cũ] sang [ngày mới], vui lòng tải lại màn hình; chỉ ghi sang ngày mới sau khi bạn xác nhận lại."; không ghi; không lưu theo `RequestId` |
| Chờ khoá `TimeSystem` quá CF-31 cộng 5 giây | ERR-BUSY | "Hệ thống đang đóng ngày, thử lại sau ít phút"; giữ giá trị đã nhập; không lưu theo `RequestId` |
| Gửi lại cùng `RequestId` đã Thành công | ERR-DUP | Trả kết quả cũ, không ghi lần hai |
| Huỷ không có lý do hoặc lý do quá 500 ký tự | REASON_REQUIRED / LENGTH | "Vui lòng nhập lý do huỷ." / "Lý do huỷ tối đa 500 ký tự."; không ghi |
| Huỷ phiếu không tồn tại hoặc thuộc khách sạn khác | NOT_FOUND | "Không tìm thấy phiếu nhập"; không ghi |
| Huỷ phiếu đã huỷ | ERR-STATE | "Phiếu này đã được huỷ"; không ghi; không lưu theo `RequestId` |
| Lỗi ghi phiếu, dòng hoặc hàng đợi sự kiện | WRITE_FAILED | Hoàn lại cả giao dịch, không có phiếu hay dòng kho nào; hiện lỗi chung và cho thử lại [AI đề xuất tên mã và câu chữ] |
| Sửa hoặc xoá phiếu hoặc dòng sổ kho | NOT_SUPPORTED | Không có thao tác đó; từ chối nếu gọi thẳng API |

## Phạm vi dữ liệu & quyền
- Quản lý kho chỉ nhập, xem và huỷ phiếu trong kho và sản phẩm của khách sạn đang mở; không thấy hay nhập cho khách sạn khác (A-10). SRS còn cho Thu ngân; tệp luồng gán `QUAN_LY_KHO` cho K57 và K81 (A-40); luồng phẳng D12.
- Quyền theo `Controller/Action` ở SSO (A-09), tên ở tệp luồng §3: K57 `StockReceipt/Create`, K81 `StockReceipt/Cancel`; xem danh sách `StockReceipt/Index`, xem phiếu `StockReceipt/Detail` (quyền đọc, không phải key). Mã truy vết SRS (không dùng làm tên quyền): M12-F03-ADD.
- Có màn danh sách riêng (M2, mục menu «Phiếu nhập kho» ngay sau «Tồn kho») và hộp xem phiếu (M3); xem dòng sổ do phiếu ghi ở F-12-02, xem tồn ở F-12-01.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `StockReceipt` | INSERT | `HotelId`, `WarehouseId`, `Date`, `SupplierName`, `Note`, `Status` (1), `CreatedDate`, `CreatedUser` — đúng MỘT dòng mỗi lần lập phiếu |
| `StockReceipt` | UPDATE | `Status` (1 → 2), `CancelledDate`, `CancelledUser`, `CancelReason` — đúng MỘT lần, khi huỷ phiếu; không cột nào khác đổi |
| `StockReceipt` | SELECT | mọi cột (lọc `HotelId`) — danh sách M2, xem phiếu M3, đọc lại phiếu dưới khoá khi huỷ |
| `StockMovement` | INSERT | `HotelId`, `ProductId`, `WarehouseId`, `Type` (0 khi lập, 1 khi huỷ), `Quantity`, `Date`, `StockReceiptId`, `Note` (huỷ), `CreatedDate`, `CreatedUser`; `ReferenceTransactionItemId` và `TransferId` để trống — một dòng mỗi sản phẩm của phiếu, mỗi lần lập hoặc huỷ |
| `StockMovement` | SELECT | `Type`, `Quantity`, `Date`, `WarehouseId`, `ProductId`, `StockReceiptId` (lọc `HotelId`) — cộng dồn để tính Tồn hiện tại, Sau nhập và tồn sau dòng ghi cho EV-13 (LF-M12-02, LF-M12-04); lấy các dòng của một phiếu để hiện và để huỷ |
| `Product` | SELECT | `Id`, `HotelId`, `Code`, `Name`, `UnitId`, `UseWarehouse`, `Status` — danh sách chọn, kiểm khách sạn và cờ; giữ khoá độc quyền hàng `Product` trong TX-13 (khoá tồn); KHÔNG ghi |
| `Warehouse` | SELECT | `Id`, `HotelId`, `Code`, `Name`, `IsActive` — danh sách chọn kho đang Sử dụng, nhận ra Kho chính theo `Code` `KHO_CHINH`; KHÔNG ghi (bảng của MOD-02) |
| `Unit` | SELECT | `Id`, `Name` — tên đơn vị tính theo `Product.UnitId` (VW-10) |
| `TimeSystem` | SELECT | `HotelId`, `Date` — ngày hệ thống (VW-01) làm `ExpectedDate` và đọc lại dưới khoá chia sẻ trong TX-13; KHÔNG ghi (MOD-11 làm chủ) |
| `Hotel` | SELECT | `GateRunTimeoutSeconds` (CF-31) — thời hạn chờ khoá `TimeSystem`, qua VW-07 |
| `CommandRequest` | SELECT / INSERT | `HotelId`, `RequestId`, `ResultCode` (`OK`), `ResultJson`, `CreatedDate` — tra trước khi ghi, lưu kết quả Thành công |
| `adm.Log` (lõi) | INSERT | Một dòng nhật ký thao tác `ReceiveStock` hoặc `CancelStockReceipt` cùng giao dịch (A-67). Bảng lõi, không nằm ở `sql-table/` nên không khai ở `tables:` |

Sự kiện EV-13 (tồn nhỏ hơn 0 sau dòng ghi) phát qua outbox của lõi [chờ A-55]; chưa có bảng `EventOutbox` ở PMS nên không khai ở `tables:`. Bảng thông báo và nhật ký gửi của MOD-14, nơi bên nhận EV-13 ghi cảnh báo tồn âm (F-14-06), đã có ở `sql-table/` (A-74) nhưng không khai ở `tables:` vì chức năng này không đọc và không ghi các bảng đó.

## Giao diện
[dev duyệt 2026-12-15] (bản mẫu `features/sample/stock-receipt`, A-197) Căn cứ: loại màn, cỡ hộp, nút và thông báo lấy từ khung FE (`list`, `form-dialog`, `dialog-xl` trong `fe-ui-catalog.yaml`); bố cục theo bản mẫu dev đã xem (dev: «ok làm thật đi»). Thay hộp một sản phẩm cũ (M1 bản 2026-11-21 / 2026-12-09, dev duyệt theo mặc định A-81).

**Màn và luồng.** Ba màn: M2 Danh sách phiếu nhập (mục menu trái «Phiếu nhập kho» của nhóm «Kho hàng»; A-200: không còn hàng tab); M1 Hộp Lập phiếu nhập kho (`form-dialog`, `dialog-xl`) mở từ nút `Nhập kho` của M2, của F-12-01 (nút đầu trang, menu dòng — sản phẩm của dòng nằm sẵn trong bảng hàng, số lượng trống) và của F-12-02; M3 Hộp Xem phiếu (`dialog-lg`) mở từ dòng của M2, có nút `Huỷ phiếu` dẫn tới hộp xác nhận có ô lý do bắt buộc. Lưu thành công → đóng hộp, toast, nạp lại danh sách nơi mở (OQ-M12-007).

**M1 — Hộp Lập phiếu nhập kho (`dialog-xl`).** Tiêu đề «Nhập kho». Đầu thân: dòng chữ chỉ đọc «Ngày ghi sổ [dd/MM/yyyy] (ngày hệ thống)» (vẫn giữ `ExpectedDate`). Hộp KHÔNG tự đưa con trỏ vào ô nào khi mở (UL31). Ba nhóm có tiêu đề (`section.g-fg`):
- **Thông tin phiếu**: Kho (bắt buộc, ô chọn kho đang Sử dụng, điền sẵn Kho chính) và Nhà cung cấp (chữ, không bắt buộc, 200 ký tự), hai ô cùng hàng.
- **Hàng nhập**: hàng nhập gồm ô tìm sản phẩm (gõ để lọc theo mã hoặc tên, danh sách gợi ý chỉ hiện khi có chữ), ô Số lượng (hậu tố là đơn vị của sản phẩm vừa chọn) và nút `Thêm dòng`. Chọn sản phẩm bằng Enter thì con trỏ nhảy sang Số lượng; Enter ở Số lượng thêm dòng, xoá hai ô và đưa con trỏ về ô tìm để gõ dòng kế; Enter ở ô tìm trống không làm gì. Dưới là bảng hàng nhập (`g-simple-table` gọn, có viền, `trackBy` theo mã sản phẩm): STT · Sản phẩm «Tên (Mã)» · Đơn vị · Tồn hiện tại · Số lượng (ô nhập số, sửa được) · Sau nhập (tô cảnh báo khi nhỏ hơn 0) · nút xoá dòng (cột «Hành động»); bảng rỗng hiện «Chưa có sản phẩm nào — gõ ở trên để thêm». Dòng mới nối ở cuối bảng. Gõ lại sản phẩm đã có thì cộng số lượng vào dòng đó, dòng đó chớp tông cảnh báo kèm câu «Đã cộng thêm vào dòng sẵn có».
- **Tuỳ chọn khác**: Ghi chú (`textarea`, đếm ký tự, 500).
Chân hộp: bên trái «N sản phẩm», nút `Đóng` và nút chính `Nhập kho`. Lỗi chặn từ máy chủ (`ERR-DAY`, `ERR-BUSY`, `ERR-INPUT`, lỗi theo dòng, lỗi ghi) hiện `g-note` tông lỗi ở đầu thân, nói rõ dòng nào, giữ mọi dòng đã gõ, mở lại nút; không có nút `Dùng ngày mới` (đóng hộp và mở lại để đọc ngày mới: phiếu mới là ý định mới). Đang lưu: nút quay, `Đóng` khoá. Không có hộp xác nhận trước khi ghi (UI-12-03-4), vì phiếu huỷ được.

**M2 — Danh sách phiếu nhập.** Cột: STT · Số phiếu · Ngày nhập · Kho · Nhà cung cấp · Sản phẩm (hai tên đầu và «+N») · Số dòng (ẩn mặc định) · Người nhập (ẩn mặc định khi cửa sổ hẹp) · Trạng thái (viên thuốc Đã nhập / Đã huỷ) · Hành động (ghim phải: `Xem`, `Huỷ phiếu` khi phiếu Đã nhập). Ô lọc nằm ở đầu cột (số phiếu, khoảng ngày, kho, nhà cung cấp, sản phẩm — danh sách sản phẩm nạp sẵn, người nhập); chip trạng thái Tất cả / Đã nhập / Đã huỷ có số đếm; nút đầu trang `Nhập kho`; KHÔNG có `Xuất Excel` (UI-12-03-8). Cuộn trong khung, thanh lọc đứng yên.

**M3 — Hộp Xem phiếu (`dialog-lg`).** Bảng thông tin (Số phiếu, Ngày nhập, Kho, Nhà cung cấp, Người nhập, Lập lúc, Ghi chú; phiếu huỷ thêm Người huỷ, Huỷ lúc, Lý do huỷ), nhóm «Hàng nhập» là bảng dòng chỉ đọc (STT · Sản phẩm · Đơn vị · Số lượng), chân có `Huỷ phiếu` (nút viền, tông nguy hiểm, chỉ khi phiếu Đã nhập và có quyền) và `Đóng`. `Huỷ phiếu` mở hộp xác nhận chung của lõi có ô lý do bắt buộc; nội dung nêu số phiếu, số dòng và dòng «Sẽ âm kho: [tên] ([tồn sau huỷ])» cho từng sản phẩm sẽ âm (không chặn). Thành công: toast «Đã huỷ phiếu nhập số N»; hộp xem GIỮ MỞ và hiện phiếu «Đã huỷ» kèm Người huỷ · Huỷ lúc · Lý do huỷ (nút `Huỷ phiếu` ẩn); danh sách nơi mở (M2, sổ biến động) nạp lại khi đóng hộp.

**Hình phác (M1).**
```
 M1 (xl)  Nhập kho                                                        [x]
  ⓘ Ngày ghi sổ 15/12/2026 (ngày hệ thống)
  Thông tin phiếu
   Kho*  [ Kho chính            v ]     Nhà cung cấp  [                     ]
  Hàng nhập
   [ gõ để tìm sản phẩm                ]  [ Số lượng ] lon  [Thêm dòng]
   STT  Sản phẩm            Đơn vị  Tồn hiện tại  Số lượng  Sau nhập   Hành động
    1   Bia Heineken (BIA1)  lon          24         [48]       72        [x]
    2   Nước suối (NS500)    chai        100         [60]      160        [x]
  Tuỳ chọn khác
   Ghi chú [                                                          ]  0/500
  2 sản phẩm                                              [Đóng] [Nhập kho]
```

**Điểm cần dev quyết**
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-12-03-1 | [dev chốt 2026-12-15] Nhập kho là PHIẾU nhiều dòng, gõ từng dòng (tìm sản phẩm → số lượng → Enter); lưu là vào kho ngay; sai thì huỷ phiếu | Nhập từ file Excel nhiều dòng: ngoài yêu cầu, cần thêm quyền và hợp đồng |
| UI-12-03-2 | [dev chốt] Một phiếu một kho; gõ trùng sản phẩm thì gộp vào dòng sẵn có | Cho nhiều kho một phiếu: bảng dòng phải thêm cột Kho, huỷ và EV-13 phức tạp hơn |
| UI-12-03-3 | Danh sách sản phẩm nạp một lần theo kho khi mở hộp (sản phẩm theo dõi kho kèm tồn từng kho) và lọc cục bộ khi gõ; không gọi API mỗi lần gõ | `select-api` tìm qua API: gọn khi danh mục rất dài nhưng mỗi phím một lần gọi |
| UI-12-03-4 | Không có hộp xác nhận trước khi ghi: bảng đã hiện Tồn hiện tại và Sau nhập, và nhập sai thì huỷ phiếu được | Thêm hộp xác nhận: thêm một cú bấm mỗi lần nhập |
| UI-12-03-5 | Mở từ dòng sản phẩm của F-12-01 thì sản phẩm đó nằm sẵn trong bảng hàng với số lượng trống (chỉ là gợi ý, R-12-03-3); dòng xoá được | Không điền sẵn: người dùng gõ lại sản phẩm, chậm hơn |
| UI-12-03-6 | Gặp `ERR-DAY` thì giữ hộp, hiện `g-note` yêu cầu đóng và mở lại hộp (số lượng đã gõ mất) | Nút `Dùng ngày mới` giữ các dòng đã gõ: tiện nhưng thêm một luồng xác nhận hiếm gặp |
| UI-12-03-7 | Sau nhập vẫn âm thì dòng đổi tông cảnh báo, không chặn lưu (BR-M12-014); huỷ phiếu làm âm kho cũng chỉ cảnh báo trong hộp xác nhận | Chặn huỷ khi sẽ âm: an toàn hơn nhưng khoá người dùng khi hàng đã xuất |
| UI-12-03-8 | Không có `Xuất Excel`, `Nhập Excel`, `Lịch sử` ở M2 (SRS không xuất file; điểm chung C3) | Xuất Excel danh sách phiếu: thêm quyền riêng và mẫu xuất |

## Còn mở
- Giao diện: dev đã chốt trên bản mẫu ngày 2026-12-15 (A-197); UI/UX tinh chỉnh sau khi xem màn thật theo `_contracts/modules/Stock/ui-design.md`.
- OQ-M12-007 (SRS, mở ở tầm SRS): hộp đóng sau khi lưu (R-12-03-24); bỏ nút `Nhập và nhập tiếp` vì một phiếu đã chứa nhiều dòng.
- `StockMovement.CreatedUser` ở DDL là `NOT NULL`, 0 = Hệ thống (A-59, A-81 điểm 6), trong khi SRS cho NULL ở dòng tự sinh thiếu người thực hiện (BR-M12-079). Không ảnh hưởng chức năng này: dòng của phiếu luôn có người bấm Lưu hoặc Huỷ. Điểm này đã gom ở A-81.
- `StockMovement` không có CHECK ràng buộc ngày hệ thống hay kho đang Sử dụng (cần bảng khác): hai luật đó do máy chủ kiểm (R-12-03-4, R-12-03-7); `CK_StockMovement_Date` chỉ bảo đảm ngày thuần.
- Phát EV-13 qua outbox của lõi [chờ A-55]; việc gộp cảnh báo tồn âm trong một ngày hệ thống là của MOD-14 (F-14-06, R-14-06-7); bảng thông báo đã có ở `sql-table/` (A-74).
