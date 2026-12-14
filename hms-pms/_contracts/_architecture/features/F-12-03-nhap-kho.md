---
id: F-12-03
name: Nhập kho
module: Inventory
module_no: 12
actor: QUAN_LY_KHO — Quản lý kho
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §2.8 §3, doc/modules/MOD-12_kho-toi-thieu/04_F03_nhap-kho.md, doc/modules/MOD-12_kho-toi-thieu/01_quy-tac-chung.md, doc/modules/MOD-12_kho-toi-thieu/05_du-lieu.md, doc/modules/MOD-12_kho-toi-thieu/07_nghiem-thu_F03.md, doc/modules/MOD-12_kho-toi-thieu/08_diem-mo.md, A-09, A-10, A-40, A-41, A-55, A-59, A-67, A-72, Q-62, Q-66, Q-67, OQ-M12-007, BR-M12-001, BR-M12-005, BR-M12-006, BR-M12-011, BR-M12-012, BR-M12-013, BR-M12-014, BR-M12-016, BR-M12-025, BR-M12-026, BR-M12-027, BR-M12-028, BR-M12-029, BR-M12-080, BR-M12-083, DC-08, INV-09, INV-20, GAP-18, TX-13, EV-13]
tables:
  - sql-table/StockMovement.sql | doc-ghi
  - sql-table/Product.sql | chi-doc
  - sql-table/Warehouse.sql | chi-doc
  - sql-table/Unit.sql | chi-doc
  - sql-table/TimeSystem.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
  - sql-table/CommandRequest.sql | doc-ghi
enums: [EStockMovementType, EProcessLogAction]
open: []
---

# F-12-03 — Nhập kho

## Mục tiêu
Ghi hàng nhập vào MỘT kho của khách sạn: mỗi lần lưu là đúng một dòng sổ kho `Import` cho một sản phẩm có bật theo dõi kho (`Product.UseWarehouse`) vào một kho đang Sử dụng; tồn của sản phẩm ở kho đó tăng đúng số lượng nhập kể từ ngày hệ thống. Tồn không lưu, luôn tính ra từ sổ (INV-09). Đây cũng là chỗ nhập tồn đầu kỳ cho sản phẩm vừa bật theo dõi kho (F-02-11 nhắc người dùng khi cờ `UseWarehouse` đổi từ false sang true).

Chức năng này là chức năng của key K57 ở luồng 8 (tệp luồng `16_NEW_BusinessFlow.md` mục 2.8 và §3), tác nhân Quản lý kho (`QUAN_LY_KHO`):

| Key | Tên | Hành động nhật ký | Trạng thái (từ → sang) | Quyền ở tệp luồng |
|---|---|---|---|---|
| **K57** | Nhập kho vào một kho (ghi dòng Import) | `ReceiveStock` | — → `SK.DaGhi` | `Stock/Receive` |

Dòng sổ kho chỉ ghi thêm nên `SK.DaGhi` là trạng thái cuối duy nhất của dòng, không ai "giữ" và không có key đi ra (A-41, §2.14). Các nguồn ghi kho khác thuộc chức năng khác: chuyển kho là K58 (F-12-07), ghi tự động theo giao dịch Folio là K59 (F-12-05), điều chỉnh theo phiếu kiểm kê là K60 đến K64 (F-12-04, F-12-06). Xem tồn là F-12-01, xem sổ là F-12-02.

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO và có vai trò Quản lý kho (quyền theo `Controller/Action` ở SSO, A-09; luồng phẳng D12). SRS còn cho Thu ngân nhập kho; tệp luồng gộp thành một tác nhân (A-40).
- Khách sạn đang mở thuộc tập khách sạn được gán, chọn rồi không đổi (D13); client gửi `HotelId` trong mỗi request (A-10).
- Khách sạn đã có ngày hệ thống (dòng `TimeSystem`, MOD-11): chưa có thì nút Lưu khoá (BR-M12-016).
- Có ít nhất một sản phẩm của khách sạn với `UseWarehouse` true và `Status` true (do F-02-11 cấu hình) và ít nhất một kho đang Sử dụng (Kho chính mã `KHO_CHINH` luôn có, F-02-01, F-02-16).

## Luồng chính
**Nhập kho — key K57 `ReceiveStock` (— → `SK.DaGhi`)** (M12-F03-ADD, LF-M12-03)
1. Người dùng bấm `Nhập kho` trên một dòng sản phẩm của F-12-01 (sản phẩm điền sẵn; kho điền sẵn là kho của dòng khi F-12-01 đang xem theo từng kho) hoặc nút `Nhập kho` ở F-12-02. Hệ thống đọc ngày hệ thống từ VW-01 và giữ làm `ExpectedDate`, sinh MỘT `RequestId` cho ý định này và giữ nó khi bấm lại hoặc tải lại, rồi mở hộp thoại. Khách sạn chưa có ngày hệ thống thì hiện "Khách sạn chưa có ngày hệ thống" và khoá nút Lưu.
2. Người dùng chọn sản phẩm (nếu chưa điền sẵn) và kho nhập (mặc định Kho chính). Hộp hiện đơn vị tính của sản phẩm (VW-10) và Tồn hiện tại của kho đã chọn, tính từ sổ tại ngày hệ thống (LF-M12-02).
3. Người dùng nhập số lượng (ô Ngày chỉ đọc, bằng ngày hệ thống) và ghi chú tuỳ chọn. Hộp hiện Tồn sau nhập (tính ra, chưa ghi); biểu tượng hợp lệ báo đủ hoặc thiếu; nút Lưu khoá khi form chưa hợp lệ.
4. Người dùng bấm Lưu: giao diện gửi lệnh mang `RequestId` đã sinh lúc mở hộp và `ExpectedDate` đã đọc lúc đó.
5. Máy chủ tra `RequestId`: đã xử lý (chỉ kết quả Thành công được lưu) thì trả kết quả cũ, không ghi lần hai. Chưa có thì mở giao dịch TX-13: lấy khoá chia sẻ `TimeSystem` của khách sạn, đọc lại ngày hệ thống, so với `ExpectedDate` (khác thì `ERR-DAY`; chờ khoá quá hạn thì `ERR-BUSY`; thiếu hoặc sai `ExpectedDate` thì `ERR-INPUT`; cả ba trường hợp không ghi gì).
6. Máy chủ lấy khoá độc quyền hàng `Product` của sản phẩm (khoá tồn), rồi kiểm khách sạn, sản phẩm (`UseWarehouse` true, `Status` true), kho (cùng khách sạn, đang Sử dụng), số lượng, ngày và ghi chú. Vi phạm: hiện lỗi dưới đúng trường, giữ nguyên hộp, không ghi.
7. Hợp lệ: ghi đúng một dòng `StockMovement` (khoá `Product` vẫn giữ): `Type` 0 (`Import`), `Quantity` đã nhập, `WarehouseId` là kho đã chọn, `Date` là ngày hệ thống, `ReferenceTransactionItemId` và `TransferId` trống, `HotelId` bằng `HotelId` của sản phẩm, `CreatedDate` và `CreatedUser` tự điền.
8. Ngay sau dòng ghi, trong cùng giao dịch, máy chủ tính tồn hiện tại của (kho, sản phẩm) (LF-M12-04): còn nhỏ hơn 0 thì ghi EV-13 vào hàng đợi sự kiện (không đồng bộ, mang sản phẩm, kho và tồn hiện tại của kho); từ 0 trở lên thì không phát gì.
9. Commit; lõi ghi nhật ký thao tác hành động `ReceiveStock` cùng giao dịch; giao diện hiện thông báo thành công rồi đóng hộp (nút `Nhập kho`) hoặc giữ hộp để nhập tiếp (nút `Nhập và nhập tiếp`, R-12-03-24); danh sách nơi đã mở hộp được nạp lại khi hộp đóng (OQ-M12-007; dev chốt 2026-12-13).

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-12-03-1 | Chức năng thuộc key K57 `ReceiveStock` của luồng 8 (tác nhân `QUAN_LY_KHO`, quyền `Stock/Receive`, từ → sang `— → SK.DaGhi`): mỗi lần lưu thành công ghi đúng MỘT dòng sổ kho `Import` và đúng một dòng nhật ký thao tác với hành động `ReceiveStock`; `SK.DaGhi` là trạng thái cuối, không có key đi ra. | 16_NEW_BusinessFlow §3 (K57), §2.14, A-40, A-41 |
| R-12-03-2 | Mọi lệnh và truy vấn mang `HotelId` của khách sạn đang mở. `HotelId` của dòng ghi bằng `HotelId` của sản phẩm; kho cũng phải cùng `HotelId` với sản phẩm và với lệnh. Sai thì từ chối và không ghi gì, kể cả khi gọi thẳng API không qua giao diện. | BR-M12-001, BR-M12-080, A-10, INV-05 |
| R-12-03-3 | Sản phẩm bắt buộc, chỉ nhận sản phẩm cùng khách sạn có `UseWarehouse` true và `Status` true; danh sách chọn chỉ gồm sản phẩm đạt. Chưa chọn thì hiện "Vui lòng chọn sản phẩm." dưới ô Sản phẩm và khoá nút Lưu. Lệnh gọi thẳng bị từ chối: không có `ProductId` thì cùng thông điệp trên; `UseWarehouse` false thì "Sản phẩm không theo dõi kho"; `Status` false thì "Sản phẩm đã ngừng sử dụng" (Nhập kho không cho sản phẩm Ngừng sử dụng); sản phẩm khác khách sạn theo R-12-03-2. Sản phẩm hoặc kho điền sẵn khi mở từ F-12-01 chỉ là gợi ý của giao diện, máy chủ vẫn kiểm đủ. | BR-M12-025, BR-M12-005, OQ-M12-004 (đã đóng), GAP-18, INV-16 |
| R-12-03-4 | Nhập vào đúng MỘT kho. Kho bắt buộc, là kho đang Sử dụng của khách sạn đang mở, điền sẵn Kho chính (kho có `Code` `KHO_CHINH`) hoặc kho của dòng khi mở từ F-12-01 ở chế độ theo từng kho. Lệnh gọi thẳng không mang `WarehouseId` bị từ chối "Vui lòng chọn kho." và không ghi; kho khác khách sạn hoặc đã Ngừng sử dụng bị từ chối "Kho không thuộc khách sạn này hoặc đã ngừng sử dụng". Kho đã Ngừng sử dụng không có trong danh sách chọn. | BR-M12-083, BR-M12-080, BR-M12-001, AC-M12-144 |
| R-12-03-5 | `Quantity` bắt buộc, lớn hơn 0, tối đa 9.999.999,999 và tối đa 3 chữ số thập phân. Không đạt thì khoá nút Lưu và hiện dưới ô Số lượng đúng MỘT thông điệp, xét theo thứ tự: trống hoặc nhỏ hơn hoặc bằng 0 thì "Số lượng nhập phải lớn hơn 0"; lớn hơn 9.999.999,999 thì "Số lượng nhập tối đa 9.999.999,999"; quá 3 chữ số thập phân thì "Số lượng nhập tối đa 3 chữ số thập phân". Lệnh gọi thẳng bị từ chối cùng thông điệp, không ghi. | BR-M12-026, BR-M12-004, AC-M12-002, AC-M12-003 |
| R-12-03-6 | Số lượng tính theo ĐÚNG đơn vị tính của sản phẩm (đơn vị hiện cạnh ô Số lượng, lấy tên `Unit` theo `Product.UnitId` mỗi lần xem, VW-10); KHÔNG quy đổi đơn vị (người nhập tự đổi thùng ra lon) và không có ô quy đổi. MOD-12 không lưu bản sao tên đơn vị nên đổi `Name` của đơn vị đang dùng làm số lượng đã ghi đổi nghĩa; MOD-12 không chặn việc đó, MOD-01 đã làm cảnh báo xác nhận. Nhập nhầm đơn vị sửa bằng phiếu kiểm kê (F-12-04). | BR-M12-026, OQ-M12-020 (đã đóng), OQ-M12-025 (đã đóng) |
| R-12-03-7 | `Date` luôn là ngày hệ thống của khách sạn lúc ghi (ngày thuần, giờ 00:00:00): ô Ngày chỉ đọc; lệnh mang `Date` nhỏ hơn hoặc lớn hơn ngày hệ thống bị từ chối "Ngày phải bằng ngày hệ thống [ngày hệ thống]" và không ghi. Không ghi lùi, không ghi tương lai. Mọi so sánh ngày dùng ngày hệ thống (DC-01), không dùng ngày đồng hồ. | BR-M12-006, BR-M12-027, BR-M12-007, INV-20, DC-01, AC-M12-007 |
| R-12-03-8 | `Note` không bắt buộc, tối đa 500 ký tự, bỏ khoảng trắng đầu và cuối; quá 500 ký tự thì khoá nút Lưu và hiện "Ghi chú tối đa 500 ký tự." (500 ký tự và trống đều lưu được). | BR-M12-028, AC-M12-009 |
| R-12-03-9 | Bấm Lưu hợp lệ ghi đúng một dòng `StockMovement`: `Type` 0, `Quantity` như đã nhập, `WarehouseId` là kho đã chọn, `Date` là ngày hệ thống, `ReferenceTransactionItemId` và `TransferId` trống (dòng thủ công), `HotelId` bằng `HotelId` của sản phẩm, `CreatedDate` (giờ Việt Nam UTC+7) và `CreatedUser` (người bấm Lưu) tự điền. Tồn của sản phẩm ở kho đã chọn tăng đúng `Quantity`. | BR-M12-029, BR-M12-010, BR-M12-008, BR-M12-007, BP-22 |
| R-12-03-10 | Hộp hiện Đơn vị tính, Tồn hiện tại và Tồn sau nhập (bằng Tồn hiện tại cộng `Quantity`) của KHO ĐÃ CHỌN, chỉ đọc, 3 chữ số thập phân, tính ra từ sổ tại ngày hệ thống theo LF-M12-02 và tính lại khi đổi sản phẩm hoặc kho; không lưu ở đâu. | BR-M12-003, BR-M12-083, LF-M12-02, INV-09 |
| R-12-03-11 | Khách sạn chưa có dòng `TimeSystem`: VW-01 không trả ngày, hộp hiện "Khách sạn chưa có ngày hệ thống" và nút Lưu khoá; xem tồn và xem sổ (F-12-01, F-12-02) vẫn dùng được. | BR-M12-016, GAP-01, INV-24, AC-M12-019 |
| R-12-03-12 | Lệnh mang `ExpectedDate` (ngày hệ thống mà hộp đã đọc từ VW-01). `ExpectedDate` thiếu hoặc không phải ngày hợp lệ thì trả `ERR-INPUT` "Lệnh thiếu ngày hệ thống hoặc ngày không hợp lệ, hãy tải lại màn hình rồi làm lại", từ chối trước khi lấy khoá. Khác ngày hệ thống đọc lại dưới khoá chia sẻ thì trả `ERR-DAY` "Ngày hệ thống đã đổi từ [ngày cũ] sang [ngày mới], vui lòng tải lại màn hình; chỉ ghi sang ngày mới sau khi bạn xác nhận lại." và không ghi gì. | BR-M12-011, AC-M12-141 |
| R-12-03-13 | Nhập kho là MỘT giao dịch TX-13 với thứ tự khoá: khoá chia sẻ `TimeSystem` của khách sạn trước tiên (rồi đọc lại ngày hệ thống), sau đó khoá `Product` độc quyền của sản phẩm (khoá tồn) TRƯỚC khi kiểm cờ, ghi dòng và tính tồn; khoá giữ tới commit. Nhờ đó hai giao dịch đồng thời cùng sản phẩm ghi lần lượt và tồn cùng EV-13 của dòng sau thấy dòng trước. | BR-M12-011, TX-13 |
| R-12-03-14 | Chờ khoá chia sẻ `TimeSystem` (Đóng ngày, Mở lại ngày hoặc Sửa ngày đang giữ) quá `Hotel.GateRunTimeoutSeconds` (CF-31, mặc định 60) cộng 5 giây, tức 65 giây khi để mặc định, thì trả `ERR-BUSY` "Hệ thống đang đóng ngày, thử lại sau ít phút", không ghi gì; giao diện giữ nguyên hộp và mọi giá trị đã nhập, mở lại nút Lưu. MOD-12 đọc CF-31 qua VW-07 và KHÔNG tự đặt thời hạn riêng; `ERR-BUSY` khác `ERR-DAY`. | BR-M12-011, CF-31, Hotel.sql |
| R-12-03-15 | `RequestId` (DC-08) do giao diện sinh cho MỖI lần nhập (một ý định ghi) và giữ nguyên khi bấm lại, gửi lại hoặc tải lại màn hình; sau một lần Thành công, lần nhập kế tiếp (kể cả trong cùng hộp khi bấm `Nhập và nhập tiếp`) mang `RequestId` MỚI. Máy chủ tra `RequestId` TRƯỚC khi so `ExpectedDate` hay lấy khoá, và chỉ lưu kết quả Thành công (và `ERR-STATE`, không xảy ra ở lệnh này) theo (`HotelId`, `RequestId`) ở `CommandRequest`; `ERR-BUSY`, `ERR-DAY`, `ERR-INPUT` và mọi từ chối khác KHÔNG lưu nên gửi lại cùng `RequestId` sau khi tải lại hoặc sau khi Đóng ngày xong vẫn chạy được. Gửi lại cùng cặp đã lưu thì trả kết quả cũ (`ERR-DUP`), không ghi lần hai; bấm đúp Lưu không ghi hai dòng. Sau kết quả Thành công giao diện sinh `RequestId` mới. | BR-M12-012, DC-08, INV-19, CommandRequest.sql, AC-M12-138 |
| R-12-03-16 | KHÔNG chặn nhập vì tồn đang âm hay lý do tồn nào khác: tồn âm là hợp lệ. Dòng `Import` luôn làm tồn tăng, nhưng sau mọi dòng ghi, nếu tồn hiện tại của kho của dòng vẫn nhỏ hơn 0 thì vẫn phát EV-13, kể cả khi chính dòng Nhập kho vừa làm tồn tăng lên; mỗi dòng làm tồn còn âm phát một EV-13, MOD-12 không gộp (MOD-14 gộp theo kho, sản phẩm, ngày hệ thống). | BR-M12-014, BR-M12-013, GAP-09 |
| R-12-03-17 | EV-13 mang sản phẩm, kho và tồn hiện tại của kho đó; `HotelId` và người thực hiện nằm ở phong bì (DC-10). Phát không đồng bộ, ghi vào hàng đợi sự kiện trong CÙNG giao dịch với dòng kho; bên nhận là MOD-14 (cảnh báo cho người quản lý, luồng 11). Phát qua outbox của lõi [chờ A-55]. | BR-M12-013, DC-10, EV-13, XF-17, A-55 |
| R-12-03-18 | Dòng `StockMovement` chỉ ghi thêm: KHÔNG có nút, lệnh hay API sửa hoặc xoá dòng, kể cả người có quyền cao nhất. Ghi nhầm (sai số lượng, sai kho, sai đơn vị) sửa bằng một dòng Điều chỉnh của phiếu kiểm kê mới (F-12-04), hoặc chuyển kho (F-12-07) khi nhầm kho. | BR-M12-002, INV-01 |
| R-12-03-19 | Nhập kho KHÔNG ghi giá nhập, giá vốn, nhà cung cấp, lô hay hạn dùng (`StockMovement` không có `UnitCost`; `Product.ImportPrice` chỉ tham khảo và không do chức năng này đọc hay ghi); không đặt hàng nhà cung cấp, không FIFO hay FEFO. Thêm giá vốn sau là điểm mở rộng EP-07. | BR-M12-015, EP-07 |
| R-12-03-20 | Mỗi lần lưu là MỘT sản phẩm vào MỘT kho: nhập cùng sản phẩm vào hai kho là hai lần lưu, nhập nhiều sản phẩm là nhiều lần lưu; không có phiếu nhập nhiều dòng. | BR-M12-083, 00_index (Không làm) |
| R-12-03-21 | Nhật ký thao tác do lõi ghi vào `adm.Log` trong cùng giao dịch với dòng kho: hành động `ReceiveStock`, `ObjectType` / `ObjectId` = chức năng / dòng sổ kho vừa ghi, `DepartmentId` = khách sạn (A-67); không phải hành động nhạy cảm nên không bắt buộc lý do. Dòng sổ do chức năng tạo mới nên không có "trường đổi" nào để ghi theo trường. Nhập kho không chứa dữ liệu cá nhân của khách (`Note` là chữ nhân viên nhập, không chép bảy cột cá nhân của `Customer`) nên không áp quy tắc "đã đổi" của Q-62. | BR-M12-009, A-67, Q-62 [AI đề xuất] |
| R-12-03-22 | Dòng ghi mang ngày hệ thống lúc ghi nên được tính vào các kiểm theo ngày của MOD-12 ở MOD-11: Mở lại ngày và Sửa ngày hệ thống bị chặn (GATE-06) khi kho đã có dòng mang ngày từ `FromDate`, và kiểm NA-21 của Đóng ngày soi dòng ghi sai ngày. Dòng đã ghi không sửa được, muốn đổi thì bù bằng phiếu kiểm kê ở ngày hiện tại. | BR-M12-044, BR-M12-066, BR-M12-002 |
| R-12-03-23 | Tồn đầu kỳ của sản phẩm vừa bật `UseWarehouse` được nhập bằng chức năng này (hoặc phiếu kiểm kê): đổi cờ không hồi tố nên tồn bắt đầu từ 0; tắt cờ thì ngừng ghi dòng Nhập kho mới (dòng cũ giữ nguyên). F-02-11 hiện nhắc nhập tồn đầu kỳ khi cờ đổi từ false sang true; nhắc đó không chặn và không ghi dữ liệu kho. | BR-M12-005, GAP-18, F-02-11 R-02-11-18 |
| R-12-03-24 | Lưu thành công bằng nút `Nhập kho` thì đóng hộp và nạp lại danh sách nơi đã mở (F-12-01 hoặc F-12-02). Nút `Nhập và nhập tiếp` (dev chốt 2026-12-13) giữ hộp mở và giữ Kho đã chọn, xoá Sản phẩm, Số lượng và Ghi chú, sinh `RequestId` mới (R-12-03-15), vẫn chống gửi trùng như nút `Nhập kho`, báo thành công từng lần; hộp đóng sau đó thì danh sách nạp lại. Lưu bị từ chối vì bất kỳ lý do nào thì KHÔNG có dòng kho nào, KHÔNG có EV-13 và KHÔNG có nhật ký; hộp giữ nguyên để sửa. | LF-M12-03 bước 10, OQ-M12-007 (chốt 2026-12-13) |
| R-12-03-25 | Quyền theo `Controller/Action` ở SSO (A-09): K57 `Stock/Receive`; mã truy vết SRS `M12-F03-ADD` (không dùng làm tên quyền). Giai đoạn 1 luồng phẳng: vai trò quản trị có tất cả quyền (D12). Quyền kiểm ở nút Lưu của hộp: nút `Nhập kho` ở F-12-01 và F-12-02 luôn hiện, người không có quyền bị từ chối khi lưu. | A-09, 16_NEW_BusinessFlow §3, M12-F03-ADD |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất] (mã `ERR-*` theo hợp đồng liên module). Thông điệp theo SRS; câu không có ở SRS đánh dấu [AI đề xuất].

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Chưa chọn sản phẩm (kể cả gọi thẳng không có `ProductId`) | REQUIRED | "Vui lòng chọn sản phẩm." dưới ô Sản phẩm; khoá Lưu; không ghi |
| Sản phẩm có `UseWarehouse` false | PRODUCT_NOT_TRACKED | "Sản phẩm không theo dõi kho"; không ghi |
| Sản phẩm có `Status` false | PRODUCT_INACTIVE | "Sản phẩm đã ngừng sử dụng"; không ghi |
| Sản phẩm hoặc kho thuộc khách sạn khác, hoặc `HotelId` lệch | HOTEL_MISMATCH | Từ chối ở máy chủ, không ghi [AI đề xuất tên mã] |
| Chưa chọn kho (gọi thẳng không mang `WarehouseId`) | REQUIRED | "Vui lòng chọn kho."; không ghi |
| Kho khác khách sạn hoặc đã Ngừng sử dụng | WAREHOUSE_INVALID | "Kho không thuộc khách sạn này hoặc đã ngừng sử dụng"; không ghi |
| `Quantity` trống, bằng 0 hoặc âm | QUANTITY_INVALID | "Số lượng nhập phải lớn hơn 0"; khoá Lưu; không ghi |
| `Quantity` lớn hơn 9.999.999,999 | QUANTITY_TOO_LARGE | "Số lượng nhập tối đa 9.999.999,999"; không ghi |
| `Quantity` quá 3 chữ số thập phân | QUANTITY_SCALE | "Số lượng nhập tối đa 3 chữ số thập phân"; không ghi |
| `Date` khác ngày hệ thống (gọi thẳng) | DATE_NOT_SYSTEM | "Ngày phải bằng ngày hệ thống [ngày hệ thống]"; không ghi |
| `Note` quá 500 ký tự | LENGTH | "Ghi chú tối đa 500 ký tự."; khoá Lưu; không ghi |
| Khách sạn chưa có ngày hệ thống | NO_SYSTEM_DATE | "Khách sạn chưa có ngày hệ thống"; khoá Lưu; xem tồn và sổ vẫn dùng được [AI đề xuất tên mã] |
| `ExpectedDate` thiếu hoặc sai | ERR-INPUT | "Lệnh thiếu ngày hệ thống hoặc ngày không hợp lệ, hãy tải lại màn hình rồi làm lại"; không ghi; không lưu theo `RequestId` |
| Ngày hệ thống đổi giữa lúc mở hộp và lúc lưu | ERR-DAY | "Ngày hệ thống đã đổi từ [ngày cũ] sang [ngày mới], vui lòng tải lại màn hình; chỉ ghi sang ngày mới sau khi bạn xác nhận lại."; không ghi; không lưu theo `RequestId` |
| Chờ khoá `TimeSystem` quá CF-31 cộng 5 giây | ERR-BUSY | "Hệ thống đang đóng ngày, thử lại sau ít phút"; giữ giá trị đã nhập; không lưu theo `RequestId` |
| Gửi lại cùng `RequestId` đã Thành công | ERR-DUP | Trả kết quả cũ, không ghi lần hai |
| Lỗi ghi dòng hoặc ghi hàng đợi sự kiện | WRITE_FAILED | Hoàn lại cả giao dịch, không có dòng kho nào; hiện lỗi chung và cho thử lại [AI đề xuất tên mã và câu chữ] |
| Sửa hoặc xoá dòng sổ kho | NOT_SUPPORTED | Không có thao tác đó; từ chối nếu gọi thẳng API |

## Phạm vi dữ liệu & quyền
- Quản lý kho chỉ nhập vào kho và sản phẩm của khách sạn đang mở; không thấy hay nhập cho khách sạn khác (A-10). SRS còn cho Thu ngân; tệp luồng gán `QUAN_LY_KHO` cho K57 (A-40); luồng phẳng D12.
- Quyền theo `Controller/Action` ở SSO (A-09), tên ở tệp luồng §3: K57 `Stock/Receive`. Mã truy vết SRS (không dùng làm tên quyền): M12-F03-ADD.
- Chức năng không có màn danh sách riêng: xem dòng vừa ghi ở F-12-02, xem tồn ở F-12-01.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `StockMovement` | INSERT | `HotelId`, `ProductId`, `WarehouseId`, `Type` (0), `Quantity`, `Date`, `Note`, `CreatedDate`, `CreatedUser`; `ReferenceTransactionItemId` và `TransferId` để trống — đúng MỘT dòng mỗi lần lưu |
| `StockMovement` | SELECT | `Type`, `Quantity`, `Date`, `WarehouseId`, `ProductId` (lọc `HotelId`) — cộng dồn để tính Tồn hiện tại, Tồn sau nhập và tồn sau dòng ghi cho EV-13 (LF-M12-02, LF-M12-04); không trả dòng thô ra màn |
| `Product` | SELECT | `Id`, `HotelId`, `Code`, `Name`, `UnitId`, `UseWarehouse`, `Status` — danh sách chọn, kiểm khách sạn và cờ; giữ khoá độc quyền hàng `Product` trong TX-13 (khoá tồn); KHÔNG ghi |
| `Warehouse` | SELECT | `Id`, `HotelId`, `Code`, `Name`, `IsActive` — danh sách chọn kho đang Sử dụng, nhận ra Kho chính theo `Code` `KHO_CHINH`; KHÔNG ghi (bảng của MOD-02) |
| `Unit` | SELECT | `Id`, `Name` — tên đơn vị tính theo `Product.UnitId` (VW-10) |
| `TimeSystem` | SELECT | `HotelId`, `Date` — ngày hệ thống (VW-01) làm `ExpectedDate` và đọc lại dưới khoá chia sẻ trong TX-13; KHÔNG ghi (MOD-11 làm chủ) |
| `Hotel` | SELECT | `GateRunTimeoutSeconds` (CF-31) — thời hạn chờ khoá `TimeSystem`, qua VW-07 |
| `CommandRequest` | SELECT / INSERT | `HotelId`, `RequestId`, `ResultCode` (`OK`), `ResultJson`, `CreatedDate` — tra trước khi ghi, lưu kết quả Thành công |
| `adm.Log` (lõi) | INSERT | Một dòng nhật ký thao tác `ReceiveStock` cùng giao dịch (A-67). Bảng lõi, không nằm ở `sql-table/` nên không khai ở `tables:` |

Sự kiện EV-13 (tồn nhỏ hơn 0 sau dòng ghi) phát qua outbox của lõi [chờ A-55]; chưa có bảng `EventOutbox` ở PMS nên không khai ở `tables:`. Bảng thông báo và nhật ký gửi của MOD-14, nơi bên nhận EV-13 ghi cảnh báo tồn âm (F-14-06), đã có ở `sql-table/` (A-74) nhưng không khai ở `tables:` vì chức năng này không đọc và không ghi các bảng đó.

## Giao diện
[dev duyệt 2026-11-21] (Q-67, theo mặc định: chấp nhận các điểm đề xuất và điểm chung ở decisions.md; A-81) Căn cứ: loại màn, cỡ hộp, nút và thông báo lấy từ khung FE (`form-dialog`, `dialog-md` trong `fe-ui-catalog.yaml`; `ux/kinds/form-dialog.md`); ô, nút và thông điệp lấy từ bảng Hành động, Trường dữ liệu và Quy tắc của SRS (`04_F03_nhap-kho`) cùng AC-M12-001…009, 134, 144. **SRS chỉ mô tả bằng chữ (hộp thoại, các ô, biểu tượng hợp lệ), không có mockup**, nên bố cục chi tiết là thiết kế mới của AI (D10). Chức năng không có màn danh sách riêng: hộp mở từ F-12-01 và F-12-02.

**Màn và luồng.** M1 Hộp Nhập kho (`form-dialog`, `dialog-md`), mở từ nút `Nhập kho` trên dòng sản phẩm của F-12-01 (sản phẩm điền sẵn; kho điền sẵn là kho của dòng khi đang xem theo từng kho) hoặc nút `Nhập kho` ở đầu F-12-02. Lưu thành công → đóng hộp, toast, nạp lại danh sách nơi mở (mặc định SRS, OQ-M12-007). Không có màn sửa, xoá, không có hộp xác nhận (UI-12-03-4); dòng đã ghi chỉ xem được ở F-12-02.

**M1 — Hộp Nhập kho (`dialog-md`).** Đầu hộp: tiêu đề "Nhập kho"; không có nút `Lịch sử` (chỉ tạo mới). Thân [dev duyệt 2026-12-09, UI/UX đợt 4]: dòng chữ chỉ đọc «Ngày ghi sổ [dd/MM/yyyy] (ngày hệ thống)» ở đầu thân (thay ô Ngày khoá cứng, vẫn nằm trong form để gửi `ExpectedDate`); hai nhóm có tiêu đề (`section.g-fg`, biểu tượng cùng dòng với chữ): **Hàng nhập** (Sản phẩm · Số lượng | Kho · dải tồn) và **Tuỳ chọn khác** (Ghi chú). Thứ tự Tab theo cách gõ: Sản phẩm → Số lượng → Kho → Ghi chú. Dấu * do lõi vẽ, nhãn không gõ tay:

| Ô | Nhóm | Bắt buộc | Loại ô | Ghi chú |
|---|---|---|---|---|
| Sản phẩm | Hàng nhập | có | `select-api` (tìm theo `Code` hoặc `Name`, hiện "Mã · Tên"), `g-col-full` | chỉ sản phẩm `UseWarehouse` và `Status` true; điền sẵn khi mở từ dòng F-12-01 nhưng vẫn đổi được (UI-12-03-5); chưa chọn: "Vui lòng chọn sản phẩm." |
| Kho | Hàng nhập (cùng hàng với Số lượng) | có | `select` kho đang Sử dụng | điền sẵn Kho chính hoặc kho của dòng; chưa chọn: "Vui lòng chọn kho." |
| Ngày | (đầu thân) | có | KHÔNG vẽ ô: dòng chữ «Ngày ghi sổ [dd/MM/yyyy] (ngày hệ thống)»; control `disabled` vẫn nằm trong form | bằng ngày hệ thống; không chọn được ngày khác |
| Số lượng | Hàng nhập | có | `number`, 3 chữ số thập phân, hậu tố là tên đơn vị tính của sản phẩm | lỗi theo R-12-03-5 dưới ô; hậu tố trống tới khi chọn sản phẩm |
| Ghi chú | Tuỳ chọn khác | không | `textarea` 2 dòng, đếm ký tự, `g-col-full` | tối đa 500 ký tự |

Trong nhóm "Hàng nhập", dưới hàng Số lượng | Kho là dải chỉ đọc (`ct-info layout="inline"`): "Tồn hiện tại ở [Kho]: [24] [chai] → Tồn sau nhập: [34] [chai]"; chưa chọn đủ sản phẩm và kho thì hiện "—". Tồn sau nhập nhỏ hơn 0 thì dải đổi sang tông cảnh báo kèm chữ "Kho này vẫn âm sau khi nhập" (không chặn, R-12-03-16); sản phẩm chưa có dòng kho nào ở mọi kho thì có dòng gợi ý "Sản phẩm chưa có biến động kho; lần nhập này là tồn đầu kỳ". Khách sạn chưa có ngày hệ thống: `g-note` tông cảnh báo "Khách sạn chưa có ngày hệ thống" ở đầu thân và nút chính khoá.

Lỗi chặn từ máy chủ (`ERR-DAY`, `ERR-BUSY`, `ERR-INPUT`, lỗi ghi) hiện `g-note` tông lỗi ở đầu thân hộp, giữ mọi giá trị đã nhập, mở lại nút. Với `ERR-DAY` kèm nút phụ `Dùng ngày mới`: đọc lại VW-01, cập nhật ô Ngày, `ExpectedDate` và Tồn, giữ `RequestId` (R-12-03-15); người dùng bấm `Nhập kho` lần nữa mới ghi sang ngày mới (UI-12-03-6). Footer (hộp `md` có footer, `g-dialog-footer`): nút chính `Nhập kho` (`[jumpToInvalid]`: luôn bấm được khi form thiếu ô — hiện mọi lỗi và nhảy tới ô lỗi đầu; khoá khi đang nạp ngữ cảnh; ngày hệ thống chưa có / chưa đọc được tồn thì không ghi và đã có dải báo trên đầu thân), nút `Đóng`, biểu tượng hợp lệ báo đủ hoặc thiếu; KHÔNG có `Xoá`; nút phụ `Nhập và nhập tiếp` (cùng quyền nhập kho, cùng kiểm như `Nhập kho`; UI-12-03-2). `Nhập và nhập tiếp` xong: giữ hộp và Kho, xoá Sản phẩm, Số lượng, Ghi chú, đọc lại dải tồn khi chọn sản phẩm mới. Thông báo thành công là toast có đối tượng: "Đã nhập [24] [chai] [Bia] vào [Kho chính]". Đang lưu: nút quay, `Đóng` khoá; Esc không đóng khi có thay đổi chưa lưu (hỏi trước).

**Hình phác (M1).**
```
 M1 (md)  Nhập kho                                                        [x]
  ⓘ Ngày ghi sổ 21/11/2026 (ngày hệ thống)
  Hàng nhập
   Sản phẩm*  [ BIA333 · Bia 333 lon                                   v ]
   Số lượng*  [ 24            ] lon      Kho*  [ Kho chính          v ]
   Tồn hiện tại ở Kho chính: 24 lon  →  Tồn sau nhập: 48 lon
  Tuỳ chọn khác
   Ghi chú    [ Nhập thùng 24 lon từ nhà cung cấp A                      ]
                                                      0/500
                                               (hợp lệ)   [Đóng] [Nhập kho]
```

**Điểm cần dev quyết**
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-12-03-1 | [dev duyệt 2026-12-09] Hộp `form-dialog` `dialog-md`: ô Ngày khoá cứng thành chữ «Ngày ghi sổ [dd/MM/yyyy] (ngày hệ thống)» ở đầu thân; hai nhóm «Hàng nhập» (Sản phẩm · Số lượng cùng hàng Kho) và «Tuỳ chọn khác» (Ghi chú) theo thứ tự gõ | (phương án cũ: giữ ô Ngày chỉ đọc trong lưới 5 ô chia nhóm «Nhập vào đâu» / «Nhập bao nhiêu»; hoặc `dialog-lg` 2 cột rộng hơn: dư chỗ cho dải tồn nhưng thừa với 5 ô |
| UI-12-03-2 | Nút chính `Nhập kho` (đóng hộp, nạp lại danh sách) và nút phụ `Nhập và nhập tiếp` (giữ hộp và Kho, xoá Sản phẩm, Số lượng, Ghi chú, `RequestId` mới, thông báo từng lần) — dev chốt 2026-12-13, đảo mặc định cũ (không có "Lưu và thêm mới") | Chỉ nút `Nhập kho`: đúng chữ "đóng hộp thoại" của SRS nhưng nhập nhiều mặt hàng một lượt phải mở lại hộp mỗi lần |
| UI-12-03-3 | Ô Sản phẩm là `select-api` tìm qua API (danh sách sản phẩm một khách sạn có thể dài; cùng kiểu ô lọc sản phẩm ở F-12-02) | `select` cục bộ nạp sẵn mọi sản phẩm theo dõi kho: gọn hơn nhưng tải nặng khi nhiều sản phẩm |
| UI-12-03-4 | Không có hộp xác nhận trước khi ghi: Nhập kho là thao tác thường xuyên, hộp đã hiện sẵn Tồn hiện tại và Tồn sau nhập để người dùng tự kiểm | Thêm hộp xác nhận ("Nhập [24] [chai] [Bia] vào [Kho chính]?") vì dòng không sửa, không xoá được: an toàn hơn nhưng thêm một cú bấm mỗi lần nhập |
| UI-12-03-5 | Sản phẩm điền sẵn khi mở từ dòng F-12-01 vẫn đổi được (chỉ là gợi ý, R-12-03-3) | Khoá ô Sản phẩm khi mở từ dòng: tránh nhập nhầm sang sản phẩm khác nhưng phải đóng hộp để chọn lại |
| UI-12-03-6 | Gặp `ERR-DAY` thì hộp giữ nguyên, hiện `g-note` và nút `Dùng ngày mới` để người dùng xác nhận (đúng chữ "chỉ ghi sang ngày mới sau khi bạn xác nhận lại") | Đóng hộp và buộc mở lại: đơn giản hơn nhưng mất số lượng và ghi chú đã gõ |
| UI-12-03-7 | Tồn sau nhập vẫn âm thì dải đổi tông cảnh báo kèm chữ, không chặn lưu (BR-M12-014) | Không cảnh báo: đúng nghĩa đen SRS nhưng người nhập không biết kho vẫn âm cho tới khi MOD-14 gửi cảnh báo |
| UI-12-03-8 | Không có `Xuất Excel`, `Nhập Excel`, `Lịch sử` (không phải danh mục; SRS không xuất file, mỗi lần lưu một dòng; điểm chung C3) | Nhập Excel nhiều dòng một lúc: ngoài SRS, cần phiếu nhập nhiều dòng và hợp đồng đổi (00_index "Không làm") |

## Còn mở
- Giao diện: đề xuất của AI ở mục Giao diện, dev đã duyệt theo mặc định ngày 2026-11-21 (A-81).
- OQ-M12-007 (SRS, mở ở tầm SRS): giá trị mặc định của giao diện — hộp Nhập kho đóng hay giữ mở sau khi lưu thành công. Dev chốt 2026-12-13 cho chức năng này: hai nút, `Nhập kho` đóng hộp và `Nhập và nhập tiếp` giữ hộp (R-12-03-24, UI-12-03-2).
- `ERR-STATE` không xảy ra ở Nhập kho (lệnh không mang `ExpectedStock` hay `ExpectedStatus`): bảng `CommandRequest` chỉ lưu `OK` ở lệnh này; `ERR-DUP` không phải mã lưu mà là cách hợp đồng gọi việc trả kết quả cũ khi gửi lại cùng `RequestId`.
- `StockMovement.CreatedUser` ở DDL là `NOT NULL`, 0 = Hệ thống (A-59, A-81 điểm 6), trong khi SRS cho NULL ở dòng tự sinh thiếu người thực hiện (BR-M12-079). Không ảnh hưởng chức năng này: dòng Nhập kho luôn có người bấm Lưu. Điểm này đã gom ở A-81, dev đã duyệt theo mặc định ngày 2026-11-21 (A-81).
- `StockMovement` không có CHECK ràng buộc ngày hệ thống hay kho đang Sử dụng (cần bảng khác): hai luật đó do máy chủ kiểm (R-12-03-4, R-12-03-7); `CK_StockMovement_Date` chỉ bảo đảm ngày thuần.
- Phát EV-13 qua outbox của lõi [chờ A-55]; việc gộp cảnh báo tồn âm trong một ngày hệ thống là của MOD-14 (F-14-06, R-14-06-7); bảng thông báo đã có ở `sql-table/` (A-74).
