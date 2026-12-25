---
id: F-12-07
name: Chuyển kho
module: Inventory
module_no: 12
actor: QUAN_LY_KHO — Quản lý kho
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §2.8 §3, doc/modules/MOD-12_kho-toi-thieu/04_F07_chuyen-kho.md, doc/modules/MOD-12_kho-toi-thieu/01_quy-tac-chung.md, doc/modules/MOD-12_kho-toi-thieu/05_du-lieu.md, doc/modules/MOD-12_kho-toi-thieu/07_nghiem-thu_F07.md, doc/modules/MOD-12_kho-toi-thieu/08_diem-mo.md, A-09, A-10, A-40, A-41, A-55, A-59, A-67, A-72, Q-62, Q-66, Q-67, OQ-M12-007, OQ-M12-029, OQ-M12-031, BR-M12-001, BR-M12-002, BR-M12-003, BR-M12-004, BR-M12-005, BR-M12-006, BR-M12-008, BR-M12-009, BR-M12-010, BR-M12-011, BR-M12-012, BR-M12-013, BR-M12-014, BR-M12-016, BR-M12-044, BR-M12-080, BR-M12-086, BR-M12-087, BR-M12-088, BR-M12-089, DC-08, DC-14, INV-09, INV-20, TX-28, EV-13, CR-13, A-100]
tables:
  - sql-table/StockTransfer.sql | doc-ghi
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

# F-12-07 — Chuyển kho

## Mục tiêu
Chuyển hàng của MỘT sản phẩm từ kho này sang kho khác của cùng khách sạn: mỗi phiếu chuyển đúng một sản phẩm, được ghi trong MỘT giao dịch gồm một phiếu `StockTransfer` và hai dòng sổ kho cùng `TransferId` — dòng `Export` ở kho nguồn rồi dòng `Import` ở kho đích — nên tồn tổng của sản phẩm không đổi, chỉ đổi tồn từng kho. Chuyển kho không được làm tồn kho nguồn âm. Chức năng còn có danh sách các phiếu đã chuyển (chỉ xem; phiếu chỉ ghi thêm).

Chức năng này là chức năng của key K58 ở luồng 8 (tệp luồng `16_NEW_BusinessFlow.md` mục 2.8 và §3), tác nhân Quản lý kho (`QUAN_LY_KHO`):

| Key | Tên | Hành động nhật ký | Trạng thái (từ → sang) | Quyền ở tệp luồng |
|---|---|---|---|---|
| **K58** | Chuyển kho: một phiếu một sản phẩm, ghi Export ở kho nguồn và Import ở kho đích trong một giao dịch | `TransferStock` | — → `SK.DaGhi` | `StockTransfer/Create` |

Phiếu và hai dòng kho chỉ ghi thêm nên `SK.DaGhi` là trạng thái cuối, không ai "giữ" và không có key đi ra (A-41, §2.14). Danh sách phiếu (M12-F07-VIEW) là thao tác chỉ xem, không phải key. Nhập kho là K57 (F-12-03); xem tồn là F-12-01; xem sổ (nơi hai dòng của phiếu hiện ra) là F-12-02.

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO và có vai trò Quản lý kho (quyền theo `Controller/Action` ở SSO, A-09; luồng phẳng D12). SRS cho cả Thu ngân; tệp luồng gộp thành một tác nhân (A-40). Khách sạn đang mở thuộc tập khách sạn được gán, chọn rồi không đổi (D13, A-10).
- Khách sạn đã có ngày hệ thống (dòng `TimeSystem`, MOD-11): chưa có thì nút Lưu khoá (BR-M12-016); xem danh sách vẫn dùng được.
- Khách sạn có ít nhất hai kho (danh mục kho do F-02-16 làm chủ), trong đó ít nhất một kho đích đang Sử dụng; kho nguồn đang Sử dụng hoặc đã Ngừng sử dụng đều được (để chuyển nốt tồn ra khỏi kho đã ngừng).
- Có ít nhất một sản phẩm của khách sạn với `UseWarehouse` true và `Status` true (F-02-11).

## Luồng chính
**Xem danh sách phiếu chuyển kho** (M12-F07-VIEW, LF-M12-01)
1. Người dùng mở chức năng với khách sạn đã chọn: hệ thống hiện trang đầu (50 dòng) các phiếu của khách sạn đó, sắp theo ngày giảm dần rồi số phiếu giảm dần; mỗi dòng nêu số phiếu, ngày, sản phẩm, kho nguồn, kho đích, số lượng, ghi chú, người tạo, thời điểm tạo.
2. Người dùng lọc theo Sản phẩm, Kho nguồn, Kho đích (chọn nhiều kho, kể cả kho đã Ngừng sử dụng; trống là mọi kho), Từ ngày và Đến ngày, đổi trang hoặc số dòng (tối đa 100), hoặc bấm tiêu đề cột để đổi thứ tự: máy chủ trả trang mới kèm tổng số dòng khớp.
3. Từ ngày lớn hơn Đến ngày: chặn, hiện "Từ ngày không được lớn hơn Đến ngày.", không tải danh sách. Chưa có phiếu nào hoặc bộ lọc không khớp: hiện trạng thái rỗng.

**Xem một phiếu** (xem chi tiết, `StockTransfer/Detail` [AI đề xuất])
1. Người dùng bấm đúp hoặc bấm nút Xem trên một dòng: hệ thống nạp lại phiếu theo `Id` và `HotelId` rồi mở hộp xem (không còn thì "Dữ liệu không tồn tại"), kèm hai dòng sổ kho mang `TransferId` của phiếu (Export ở kho nguồn, Import ở kho đích).

**Chuyển kho — key K58 `TransferStock` (— → `SK.DaGhi`)** (M12-F07-ADD, LF-M12-13)
1. Người dùng bấm `Chuyển kho` trên dòng sản phẩm của F-12-01 (sản phẩm điền sẵn; kho nguồn điền sẵn là kho của dòng khi đang xem theo từng kho), hoặc nút `Chuyển kho` ở F-12-02 [AI đề xuất, UI-12-07-10], hoặc nút của chính chức năng (ba lối cùng mở một hộp). Hệ thống đọc ngày hệ thống từ VW-01 và giữ làm `ExpectedDate`, sinh MỘT `RequestId` cho ý định này và giữ nó khi bấm lại hoặc tải lại, rồi mở hộp thoại. Khách sạn chưa có ngày hệ thống thì khoá nút Lưu.
2. Người dùng chọn sản phẩm, Kho nguồn (mặc định Kho chính) và Kho đích. Hộp hiện đơn vị tính (VW-10) cùng tồn hiện tại của sản phẩm ở kho nguồn và ở kho đích (LF-M12-02); hai kho trùng nhau thì báo lỗi dưới ô Kho đích.
3. Người dùng nhập số lượng chuyển, chọn hai kho và ghi chú tuỳ chọn (ngày ghi sổ chỉ hiện thành dòng chữ «Ngày ghi sổ … (ngày hệ thống)», không có ô để sửa). Hộp hiện tồn sau chuyển của hai kho (tính ra, chưa ghi); số lượng lớn hơn tồn kho nguồn thì báo lỗi dưới ô Số lượng và khoá nút Lưu.
4. Người dùng bấm Lưu: giao diện gửi lệnh mang `RequestId` đã sinh lúc mở hộp, `ExpectedDate` đã đọc lúc đó và `ExpectedStock` là tồn kho nguồn đã hiện.
5. Máy chủ tra `RequestId`: đã xử lý (chỉ `OK` và `ERR-STATE` được lưu) thì trả kết quả cũ, không ghi lần hai. Chưa có thì mở giao dịch TX-28: lấy khoá chia sẻ `TimeSystem`, đọc lại ngày hệ thống (khác `ExpectedDate` thì `ERR-DAY`; chờ khoá quá hạn thì `ERR-BUSY`; thiếu hoặc sai `ExpectedDate` hay `ExpectedStock` thì `ERR-INPUT`; cả ba trường hợp không ghi gì).
6. Máy chủ lấy khoá độc quyền hàng `Product` của sản phẩm rồi kiểm khách sạn, sản phẩm (`UseWarehouse` true, `Status` true), hai kho (khác nhau, cùng khách sạn, kho đích đang Sử dụng) và số lượng. Vi phạm: hiện lỗi dưới đúng trường, không ghi.
7. Máy chủ tính tồn S của sản phẩm ở kho nguồn (LF-M12-02) dưới khoá `Product` và so với `ExpectedStock`: khác nhau thì KHÔNG ghi, trả `ERR-STATE`, giao diện hiện lại tồn mới S để người dùng xác nhận; bằng nhau thì kiểm S không nhỏ hơn số lượng chuyển (nhỏ hơn thì chặn, nêu tồn kho nguồn).
8. Hợp lệ: ghi `StockTransfer`, rồi hai dòng `StockMovement` cùng `ProductId`, `Quantity`, `Date` (ngày hệ thống), `TransferId` (số phiếu) và `ReferenceTransactionItemId` trống: dòng `Export` ở kho nguồn ghi trước, dòng `Import` ở kho đích ghi sau.
9. Sau mỗi dòng ghi, trong cùng giao dịch, máy chủ tính tồn của (kho của dòng, sản phẩm) (LF-M12-04): dòng Export không làm kho nguồn âm nên không phát gì; dòng Import ở kho đích còn nhỏ hơn 0 thì phát EV-13 (mang kho đích) qua bộ phát sự kiện trong tiến trình, cùng giao dịch (A-100).
10. Commit; lõi ghi nhật ký thao tác hành động `TransferStock` cùng giao dịch; giao diện đóng hộp, hiện thông báo thành công và nạp lại danh sách (mặc định SRS, OQ-M12-007). Tồn tổng của sản phẩm không đổi.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-12-07-1 | Chức năng thuộc key K58 `TransferStock` của luồng 8 (tác nhân `QUAN_LY_KHO`, quyền `StockTransfer/Create`, từ → sang `— → SK.DaGhi`): mỗi lần lưu thành công ghi đúng MỘT phiếu `StockTransfer`, đúng HAI dòng sổ kho và một dòng nhật ký thao tác hành động `TransferStock`; `SK.DaGhi` là trạng thái cuối, không có key đi ra. Xem danh sách phiếu là thao tác chỉ xem, không phải key. | 16_NEW_BusinessFlow §3 (K58), §2.14, A-40, A-41 |
| R-12-07-2 | Mọi lệnh và truy vấn mang `HotelId` của khách sạn đang mở. `HotelId` của phiếu và của hai dòng kho bằng `HotelId` của sản phẩm; hai kho cũng phải cùng `HotelId` với sản phẩm và với lệnh. Sai thì từ chối và không ghi gì, kể cả khi gọi thẳng API; danh sách chỉ trả phiếu của khách sạn đang mở. | BR-M12-001, BR-M12-080, A-10, INV-05 |
| R-12-07-3 | Một phiếu chuyển đúng MỘT sản phẩm từ một kho nguồn sang một kho đích; chuyển nhiều sản phẩm là nhiều phiếu, mỗi phiếu một giao dịch. Phiếu nhiều dòng là điểm mở rộng sau, cần hợp đồng đổi `StockTransfer` thành đầu phiếu và dòng phiếu. | BR-M12-086, BR-M12-088, OQ-M12-029 (mở) |
| R-12-07-4 | Sản phẩm bắt buộc, cùng khách sạn, `UseWarehouse` true và `Status` true. Chưa chọn thì hiện "Vui lòng chọn sản phẩm."; `UseWarehouse` false thì "Sản phẩm không theo dõi kho"; `Status` false thì "Sản phẩm đã ngừng sử dụng"; sản phẩm khác khách sạn theo R-12-07-2. Lệnh gọi thẳng bị từ chối cùng thông điệp, không ghi gì. Sản phẩm điền sẵn khi mở từ F-12-01 chỉ là gợi ý của giao diện. | BR-M12-086, BR-M12-005, AC-M12-157 |
| R-12-07-5 | Kho nguồn bắt buộc, cùng khách sạn, đang Sử dụng HOẶC đã Ngừng sử dụng (để chuyển nốt tồn ra khỏi kho đã ngừng); chưa chọn thì "Vui lòng chọn kho nguồn."; kho khác khách sạn thì "Kho nguồn không thuộc khách sạn này". Danh sách chọn gồm cả kho đã ngừng kèm nhãn "(đã ngừng)"; điền sẵn Kho chính (hoặc kho của dòng khi mở từ F-12-01 theo từng kho). | BR-M12-086, BR-M12-080, OQ-M12-031 (đã đóng), AC-M12-166 |
| R-12-07-6 | Kho đích bắt buộc, cùng khách sạn và đang Sử dụng; chưa chọn thì "Vui lòng chọn kho đích."; kho khác khách sạn hoặc đã Ngừng sử dụng thì "Kho không thuộc khách sạn này hoặc đã ngừng sử dụng". Danh sách chọn Kho đích chỉ gồm kho đang Sử dụng. Khi đúng MỘT kho đang Sử dụng khác kho nguồn mà ô Kho đích đang trống hoặc trùng nguồn thì giao diện điền sẵn kho đó (cả khi đổi Kho nguồn), không đè lựa chọn hợp lệ [dev duyệt 2026-12-13]. | BR-M12-086, BR-M12-080, AC-M12-157, AC-M12-166 |
| R-12-07-7 | Hai kho phải khác nhau: trùng thì "Kho nguồn và kho đích phải khác nhau" dưới ô Kho đích và khoá nút Lưu; lệnh gọi thẳng bị từ chối cùng thông điệp. Ràng buộc `CK_StockTransfer_Warehouses` của CSDL là lưới an toàn. | BR-M12-086, StockTransfer.sql |
| R-12-07-8 | `Quantity` bắt buộc, lớn hơn 0, tối đa 9.999.999,999 và tối đa 3 chữ số thập phân; mỗi vi phạm hiện đúng MỘT thông điệp dưới ô Số lượng, xét theo thứ tự: trống hoặc nhỏ hơn hoặc bằng 0 thì "Số lượng chuyển phải lớn hơn 0"; lớn hơn 9.999.999,999 thì "Số lượng chuyển tối đa 9.999.999,999"; quá 3 chữ số thập phân thì "Số lượng chuyển tối đa 3 chữ số thập phân". Số lượng tính theo đúng đơn vị tính của sản phẩm, không quy đổi. Mọi số trong câu thông báo và ghi nhật ký của chuyển kho viết kiểu Việt Nam «1.234,5» (chấm nghìn, phẩy thập phân), không theo ngôn ngữ máy [dev duyệt 2026-12-13]. | BR-M12-086, BR-M12-004, BR-M12-026 |
| R-12-07-9 | Thứ tự kiểm của một lệnh: sản phẩm (khách sạn, `UseWarehouse`, `Status`) → kho nguồn → kho đích → hai kho khác nhau → số lượng (lớn hơn 0, tối đa, số thập phân) → tồn kho nguồn đủ số chuyển. Mỗi vi phạm hiện đúng MỘT thông điệp dưới đúng ô và khoá nút Lưu; lệnh gọi thẳng bị từ chối cùng thông điệp và KHÔNG ghi gì. | BR-M12-086 |
| R-12-07-10 | Tồn S của sản phẩm ở kho nguồn lúc ghi (tính dưới khoá `Product`) PHẢI không nhỏ hơn số lượng chuyển, nếu không thì chặn "Kho nguồn chỉ còn [tồn] [đơn vị]; không chuyển được [số lượng]." Kho nguồn có tồn bằng 0 hoặc âm thì không chuyển được. Đây là ngoại lệ có tên duy nhất của BR-M12-014 (bán, nhập và điều chỉnh không bị chặn vì tồn), vì chuyển kho không được làm tồn kho nguồn âm. | BR-M12-086, BR-M12-014, AC-M12-155 |
| R-12-07-11 | Tồn kho đích không bị giới hạn: chuyển vào kho đang âm vẫn ghi được. Dòng `Import` ở kho đích mà tồn còn nhỏ hơn 0 sau dòng đó thì phát đúng một EV-13 mang kho đích; dòng `Export` ở kho nguồn không làm tồn nhỏ hơn 0 nên không phát. | BR-M12-086, BR-M12-013, AC-M12-159 |
| R-12-07-12 | `Date` của phiếu và hai dòng kho luôn là ngày hệ thống lúc ghi (ngày thuần): giao diện chỉ hiện dòng chữ «Ngày ghi sổ … (ngày hệ thống)», không có ô để sửa; không ghi lùi, không ghi tương lai; so sánh ngày dùng ngày hệ thống (DC-01), không dùng ngày đồng hồ. | BR-M12-006, BR-M12-087, INV-20, DC-01 |
| R-12-07-13 | `Note` không bắt buộc, tối đa 500 ký tự; quá thì hiện "Ghi chú tối đa 500 ký tự." và khoá nút Lưu. `StockTransfer.Note` giữ đủ ghi chú (tối đa 500 ký tự). | BR-M12-087, AC-M12-167 |
| R-12-07-14 | Bấm Lưu hợp lệ ghi trong MỘT giao dịch TX-28: `StockTransfer` (`HotelId`, `FromWarehouseId`, `ToWarehouseId`, `ProductId`, `Quantity`, `Date`, `Note`, `CreatedDate`, `CreatedUser`), rồi hai dòng `StockMovement` cùng `ProductId`, `Quantity`, `Date`, `TransferId` bằng `Id` của phiếu và `ReferenceTransactionItemId` trống: dòng `Export` (`Type` 1) ở kho nguồn ghi TRƯỚC, dòng `Import` (`Type` 0) ở kho đích ghi SAU. Lỗi ghi ở bất kỳ bước nào thì không có phiếu nào và không có dòng nào. Tồn tổng của sản phẩm không đổi. | BR-M12-087, BR-M12-010, BR-M12-004, TX-28 |
| R-12-07-15 | `Note` của MỖI dòng kho là "Chuyển kho [số phiếu]" ghép với ": " và ghi chú của phiếu nếu có, cắt ở 500 ký tự (cắt phần ghi chú, không cắt phần "Chuyển kho [số phiếu]: "); ghi chú dài đúng 500 ký tự vẫn ghi được, không bị từ chối. Phiếu không có ghi chú thì `Note` dòng kho chỉ là "Chuyển kho [số phiếu]". | BR-M12-087, AC-M12-167 |
| R-12-07-16 | Lệnh mang `ExpectedDate` (ngày hệ thống hộp đã đọc từ VW-01): thiếu hoặc không hợp lệ thì `ERR-INPUT`, từ chối trước khi lấy khoá; khác ngày hệ thống đọc lại dưới khoá chia sẻ `TimeSystem` thì `ERR-DAY` "Ngày hệ thống đã đổi từ [ngày cũ] sang [ngày mới], vui lòng tải lại màn hình; chỉ ghi sang ngày mới sau khi bạn xác nhận lại."; không ghi gì. | BR-M12-011, BR-M12-087, AC-M12-158 |
| R-12-07-17 | Chuyển kho là MỘT giao dịch TX-28 với thứ tự khoá: khoá chia sẻ `TimeSystem` trước tiên (rồi đọc lại ngày hệ thống), sau đó khoá `Product` độc quyền của sản phẩm; tồn kho nguồn được tính dưới khoá `Product` nên hai lệnh đồng thời cùng sản phẩm ghi lần lượt. Chờ khoá chia sẻ `TimeSystem` quá `Hotel.GateRunTimeoutSeconds` (CF-31, mặc định 60) cộng 5 giây, tức 65 giây khi để mặc định, thì `ERR-BUSY` "Hệ thống đang đóng ngày, thử lại sau ít phút", không ghi gì, giao diện giữ nguyên hộp; MOD-12 đọc CF-31 qua VW-07 và KHÔNG tự đặt thời hạn riêng. | BR-M12-011, BR-M12-087, TX-28, CF-31 |
| R-12-07-18 | Lệnh mang `ExpectedStock` (tồn kho nguồn mà hộp đã hiện lúc người dùng xem; có thể âm). Máy chủ so với tồn S lúc ghi: khác nhau thì KHÔNG ghi, trả `ERR-STATE` "Tồn của [sản phẩm] ở [kho nguồn] đã đổi từ [ExpectedStock] sang [S] kể từ lúc bạn xem; kiểm tra lại số lượng rồi xác nhận."; giao diện hiện lại tồn mới S và chỉ gửi lệnh mới (`RequestId` mới, `ExpectedStock` bằng S) khi người dùng bấm Lưu lần nữa; bằng nhau thì kiểm R-12-07-9 rồi ghi. `ExpectedStock` thiếu thì từ chối (`ERR-INPUT`), không ghi gì. | BR-M12-087, AC-M12-156 |
| R-12-07-19 | `RequestId` (DC-08) do giao diện sinh MỘT lần khi mở hộp thoại và giữ khi bấm lại, gửi lại hoặc tải lại. Máy chủ tra `RequestId` TRƯỚC khi so `ExpectedDate`, `ExpectedStock` hay lấy khoá, và chỉ lưu kết quả `OK` và `ERR-STATE` theo (`HotelId`, `RequestId`) ở `CommandRequest`; `ERR-BUSY`, `ERR-DAY`, `ERR-INPUT` và mọi từ chối khác KHÔNG lưu nên gửi lại cùng `RequestId` sau khi tải lại hoặc sau khi Đóng ngày xong vẫn chạy được. Gửi lại cùng cặp đã lưu thì trả kết quả của lần đầu (`ERR-DUP`), không ghi lần hai; sau `ERR-STATE` hay Thành công giao diện sinh `RequestId` mới. Ngoại lệ: trong một hộp, mã đang giữ (nội dung khác) và nội dung sắp gửi đều còn một lần gửi chưa rõ kết quả thì lần bấm đó KHÔNG gửi, hộp nhắc kiểm Sổ biến động; bấm lần nữa mới gửi, bằng mã của lần chờ trùng nội dung ([AI đề xuất] cách xử lý, chờ dev xác nhận — decisions #29 của module). | BR-M12-012, BR-M12-087, DC-08, INV-19, CommandRequest.sql, AC-M12-158 |
| R-12-07-20 | Phiếu `StockTransfer` và hai dòng kho của nó chỉ ghi thêm: KHÔNG sửa, KHÔNG huỷ, KHÔNG xoá; không có nút hay lệnh làm việc đó. Chuyển nhầm thì chuyển ngược bằng một phiếu mới từ kho đích về kho nguồn (cần tồn kho đích đủ), hoặc sửa tồn từng kho bằng phiếu kiểm kê (F-12-04). | BR-M12-088, BR-M12-002, INV-01, AC-M12-160 |
| R-12-07-21 | Phiếu và hai dòng cùng ngày hệ thống lúc ghi nên Mở lại ngày và Sửa ngày hệ thống tính hai dòng này vào kiểm GATE-06 của MOD-12 (kho có dòng mang ngày từ `FromDate` thì chặn). | BR-M12-088, BR-M12-044, GATE-06 |
| R-12-07-22 | Sau mỗi dòng ghi (Export rồi Import), MOD-12 tính tồn hiện tại của (kho của dòng, sản phẩm) tại ngày hệ thống trong cùng giao dịch: nhỏ hơn 0 thì phát EV-13 (mang sản phẩm, kho và tồn hiện tại của kho) qua bộ phát sự kiện trong tiến trình, trong cùng giao dịch, sau khi ghi và trước commit; không gộp sự kiện (MOD-14 gộp theo kho, sản phẩm, ngày hệ thống). Đổi sang outbox của lõi khi A-55 xong, không đổi chỗ gọi. | BR-M12-013, BR-M12-087, EV-13, A-55, A-100 |
| R-12-07-23 | Hộp hiện đơn vị tính (tên `Unit` theo `Product.UnitId`, VW-10), Tồn kho nguồn, Tồn kho đích, Tồn kho nguồn sau chuyển (bằng tồn kho nguồn trừ `Quantity`) và Tồn kho đích sau chuyển (bằng tồn kho đích cộng `Quantity`): chỉ đọc, 3 chữ số thập phân, tính ra từ sổ tại ngày hệ thống (LF-M12-02), không lưu ở đâu; tính lại khi đổi sản phẩm hoặc kho. | BR-M12-003, BR-M12-087, LF-M12-02, INV-09 |
| R-12-07-24 | Khách sạn chưa có dòng `TimeSystem`: hộp hiện "Khách sạn chưa có ngày hệ thống" và nút Lưu khoá; xem danh sách phiếu vẫn dùng được. | BR-M12-016, GAP-01, INV-24 |
| R-12-07-25 | Danh sách phiếu (M12-F07-VIEW): bộ lọc Sản phẩm (một), Kho nguồn và Kho đích (mỗi ô chọn nhiều kho của khách sạn, kể cả kho Ngừng sử dụng, trống là mọi kho), Từ ngày và Đến ngày (lọc theo `Date`); các điều kiện kết hợp cùng lúc. Từ ngày lớn hơn Đến ngày thì "Từ ngày không được lớn hơn Đến ngày." và không tải danh sách (kiểm cả ở máy chủ). Không điền một đầu của khoảng ngày nghĩa là không giới hạn phía đó. | BR-M12-089, BR-M12-001 |
| R-12-07-26 | Danh sách sắp mặc định theo `Date` giảm dần rồi `Id` giảm dần; bấm tiêu đề cột đổi thứ tự; phân trang, lọc và đếm ở máy chủ (DC-14), mặc định 50 dòng mỗi trang, tối đa 100, kèm tổng số dòng khớp bộ lọc. Các giá trị mặc định này do người viết SRS đề xuất. | BR-M12-089, DC-14, OQ-M12-007 (mở) |
| R-12-07-27 | Cột danh sách: Số phiếu (`Id`, bằng `TransferId` của hai dòng kho), Ngày, Sản phẩm (tên kèm mã), Kho nguồn, Kho đích (tên kho đọc qua `Warehouse`, kho đã ngừng vẫn hiện tên), Số lượng, Ghi chú, Người tạo (tên người dùng của lõi), Thời điểm tạo (giờ UTC+7). Danh sách KHÔNG có nút sửa, huỷ hay xoá phiếu. | BR-M12-089, BR-M12-087, BR-M12-088 |
| R-12-07-28 | Mã hành động mới khai theo CR-13: `M12-F07-VIEW` khai `inherit_from` `M12-F02-VIEW` (người xem sổ biến động xem được phiếu); `M12-F07-ADD` khai `default: deny` (chuyển kho làm đổi tồn từng kho nên do quản trị chọn người được dùng). Giai đoạn 1 luồng phẳng: vai trò quản trị có tất cả quyền (D12, A-09). Chuyển kho KHÔNG phải hành động nhạy cảm (không bắt buộc lý do, không có nhật ký trước và sau riêng) ngoài nhật ký thao tác của lõi. | BR-M12-089, CR-13, A-09, D12 |
| R-12-07-29 | Nhật ký thao tác do lõi ghi vào `adm.Log` trong cùng giao dịch với phiếu và hai dòng kho: hành động `TransferStock`, `ObjectType` / `ObjectId` = chức năng / phiếu chuyển, `DepartmentId` = khách sạn (A-67). Phiếu do chức năng tạo mới nên không có "trường đổi" để ghi theo trường. Chuyển kho không chứa dữ liệu cá nhân của khách (`Note` là chữ nhân viên nhập) nên không áp quy tắc "đã đổi" của Q-62. | BR-M12-009, A-67, Q-62 [AI đề xuất] |
| R-12-07-30 | Khách sạn chỉ có một kho (hoặc không có kho đích đang Sử dụng): hộp mở được nhưng không chọn được Kho đích; hiện "Khách sạn cần ít nhất hai kho để chuyển kho" kèm lời nhắc thêm kho ở Danh mục kho (F-02-16) và khoá nút Lưu. | [AI đề xuất], BR-M12-086 |
| R-12-07-31 | Quyền theo `Controller/Action` ở SSO (A-09): K58 `StockTransfer/Create`; danh sách `StockTransfer/Index` và xem một phiếu `StockTransfer/Detail` là thao tác chỉ xem [AI đề xuất tên]. Mã truy vết SRS (không dùng làm tên quyền): M12-F07-VIEW, M12-F07-ADD. Quyền kiểm ở nút Lưu của hộp: nút `Chuyển kho` ở F-12-01 và F-12-02 luôn hiện; người không có quyền vẫn mở được hộp nhưng không ghi được (máy chủ từ chối). Người không có quyền mở hộp thì thấy câu «chưa được cấp quyền chuyển kho» và trong hộp không có nút `Chuyển kho`. | A-09, 16_NEW_BusinessFlow §3 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất] (mã `ERR-*` theo hợp đồng liên module). Thông điệp theo SRS; câu không có ở SRS đánh dấu [AI đề xuất].

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Chưa chọn sản phẩm | REQUIRED | "Vui lòng chọn sản phẩm."; khoá Lưu; không ghi |
| Sản phẩm có `UseWarehouse` false | PRODUCT_NOT_TRACKED | "Sản phẩm không theo dõi kho"; không ghi |
| Sản phẩm có `Status` false | PRODUCT_INACTIVE | "Sản phẩm đã ngừng sử dụng"; không ghi |
| Sản phẩm hoặc kho thuộc khách sạn khác, hoặc `HotelId` lệch | HOTEL_MISMATCH | Từ chối ở máy chủ, không ghi [AI đề xuất tên mã] |
| Chưa chọn kho nguồn / kho đích | REQUIRED | "Vui lòng chọn kho nguồn." / "Vui lòng chọn kho đích."; không ghi |
| Kho nguồn không thuộc khách sạn này | SOURCE_WAREHOUSE_INVALID | "Kho nguồn không thuộc khách sạn này"; không ghi |
| Kho đích khác khách sạn hoặc đã Ngừng sử dụng | TARGET_WAREHOUSE_INVALID | "Kho không thuộc khách sạn này hoặc đã ngừng sử dụng"; không ghi |
| Kho nguồn và kho đích trùng nhau | SAME_WAREHOUSE | "Kho nguồn và kho đích phải khác nhau" dưới ô Kho đích; không ghi |
| `Quantity` trống, bằng 0 hoặc âm | QUANTITY_INVALID | "Số lượng chuyển phải lớn hơn 0"; khoá Lưu; không ghi |
| `Quantity` lớn hơn 9.999.999,999 | QUANTITY_TOO_LARGE | "Số lượng chuyển tối đa 9.999.999,999"; không ghi |
| `Quantity` quá 3 chữ số thập phân | QUANTITY_SCALE | "Số lượng chuyển tối đa 3 chữ số thập phân"; không ghi |
| `Quantity` lớn hơn tồn kho nguồn (kể cả tồn bằng 0 hoặc âm) | SOURCE_STOCK_INSUFFICIENT | "Kho nguồn chỉ còn [tồn] [đơn vị]; không chuyển được [số lượng]."; khoá Lưu; không ghi |
| `Note` quá 500 ký tự | LENGTH | "Ghi chú tối đa 500 ký tự."; khoá Lưu; không ghi |
| Khách sạn chưa có ngày hệ thống | NO_SYSTEM_DATE | "Khách sạn chưa có ngày hệ thống"; khoá Lưu [AI đề xuất tên mã] |
| Khách sạn chưa đủ hai kho | NOT_ENOUGH_WAREHOUSES | "Khách sạn cần ít nhất hai kho để chuyển kho"; khoá Lưu [AI đề xuất tên mã và câu chữ] |
| `ExpectedDate` hoặc `ExpectedStock` thiếu, hoặc `ExpectedDate` sai | ERR-INPUT | "Lệnh thiếu ngày hệ thống hoặc ngày không hợp lệ, hãy tải lại màn hình rồi làm lại"; không ghi; không lưu theo `RequestId` |
| Ngày hệ thống đổi giữa lúc mở hộp và lúc lưu | ERR-DAY | "Ngày hệ thống đã đổi từ [ngày cũ] sang [ngày mới], vui lòng tải lại màn hình; chỉ ghi sang ngày mới sau khi bạn xác nhận lại."; không ghi; không lưu theo `RequestId` |
| Chờ khoá `TimeSystem` quá CF-31 cộng 5 giây | ERR-BUSY | "Hệ thống đang đóng ngày, thử lại sau ít phút"; giữ giá trị đã nhập; không lưu theo `RequestId` |
| Tồn kho nguồn lúc ghi khác `ExpectedStock` | ERR-STATE | Không ghi; "Tồn của [sản phẩm] ở [kho nguồn] đã đổi từ [ExpectedStock] sang [S] kể từ lúc bạn xem; kiểm tra lại số lượng rồi xác nhận."; lưu theo `RequestId`; giao diện hiện lại tồn mới, sinh `RequestId` mới |
| Gửi lại cùng `RequestId` đã xử lý | ERR-DUP | Trả kết quả của lần đầu, không ghi lần hai |
| Lỗi ghi phiếu, dòng kho hoặc lỗi ở bên nhận sự kiện | WRITE_FAILED | Hoàn lại cả giao dịch, không có phiếu hay dòng nào; hiện lỗi chung và cho thử lại [AI đề xuất tên mã và câu chữ] |
| Từ ngày lớn hơn Đến ngày (danh sách) | RANGE_INVALID | "Từ ngày không được lớn hơn Đến ngày."; chặn, không tải danh sách |
| Ngày sai định dạng hoặc bộ lọc ngoài miền (danh sách) | FILTER_INVALID | "Bộ lọc không hợp lệ."; từ chối, không đọc [AI đề xuất câu chữ] |
| Số trang vượt tổng số trang (danh sách) | (không lỗi) | Trả danh sách rỗng kèm tổng số dòng |
| Sửa, huỷ hoặc xoá phiếu / dòng kho | NOT_SUPPORTED | Không có thao tác đó; từ chối nếu gọi thẳng API |
| Mở một phiếu không còn hoặc thuộc khách sạn khác | NOT_FOUND | "Dữ liệu không tồn tại" |

## Phạm vi dữ liệu & quyền
- Quản lý kho thấy và chuyển hàng giữa các kho của khách sạn đang mở; không thấy hay chuyển ở khách sạn khác (A-10). SRS còn cho Thu ngân; tệp luồng gán `QUAN_LY_KHO` cho K58 (A-40); luồng phẳng D12.
- Quyền theo `Controller/Action` ở SSO (A-09), tên ở tệp luồng §3: K58 `StockTransfer/Create`; xem danh sách và xem một phiếu là thao tác chỉ xem (`StockTransfer/Index`, `StockTransfer/Detail` [AI đề xuất]). Mã truy vết SRS (không dùng làm tên quyền): M12-F07-VIEW (`inherit_from` `M12-F02-VIEW`), M12-F07-ADD (`default: deny`).
- Hai dòng sổ kho của phiếu hiện ở F-12-02 (cột Phiếu chuyển kho) và làm đổi tồn ở F-12-01.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `StockTransfer` | INSERT | `HotelId`, `FromWarehouseId`, `ToWarehouseId`, `ProductId`, `Quantity`, `Date`, `Note`, `CreatedDate`, `CreatedUser` — đúng MỘT phiếu mỗi lần lưu; không UPDATE, không DELETE |
| `StockTransfer` | SELECT | `Id`, `Date`, `ProductId`, `FromWarehouseId`, `ToWarehouseId`, `Quantity`, `Note`, `CreatedUser`, `CreatedDate` (lọc `HotelId`, `ProductId`, kho nguồn, kho đích, `Date`; sắp `Date` giảm dần rồi `Id` giảm dần; phân trang) — danh sách và xem một phiếu |
| `StockMovement` | INSERT | Hai dòng: `HotelId`, `ProductId`, `WarehouseId` (kho nguồn cho dòng Export, kho đích cho dòng Import), `Type` (1 rồi 0), `Quantity`, `Date`, `TransferId`, `Note`, `CreatedDate`, `CreatedUser`; `ReferenceTransactionItemId` để trống |
| `StockMovement` | SELECT | `Type`, `Quantity`, `Date`, `WarehouseId`, `ProductId` (lọc `HotelId`) — cộng dồn tồn kho nguồn, kho đích (LF-M12-02) và tồn sau từng dòng cho EV-13; `Id`, `Type`, `WarehouseId`, `Quantity` theo `TransferId` để hiện hai dòng ở hộp xem phiếu |
| `Product` | SELECT | `Id`, `HotelId`, `Code`, `Name`, `UnitId`, `UseWarehouse`, `Status` — danh sách chọn, kiểm khách sạn và cờ; giữ khoá độc quyền hàng `Product` trong TX-28; KHÔNG ghi |
| `Warehouse` | SELECT | `Id`, `HotelId`, `Code`, `Name`, `IsActive` — danh sách Kho nguồn (đang Sử dụng và đã ngừng) và Kho đích (đang Sử dụng), tên kho ở danh sách; KHÔNG ghi (bảng của MOD-02) |
| `Unit` | SELECT | `Id`, `Name` — tên đơn vị tính theo `Product.UnitId` (VW-10) |
| `TimeSystem` | SELECT | `HotelId`, `Date` — ngày hệ thống (VW-01) làm `ExpectedDate` và đọc lại dưới khoá chia sẻ trong TX-28; KHÔNG ghi (MOD-11 làm chủ) |
| `Hotel` | SELECT | `GateRunTimeoutSeconds` (CF-31) — thời hạn chờ khoá `TimeSystem`, qua VW-07 |
| `CommandRequest` | SELECT / INSERT | `HotelId`, `RequestId`, `ResultCode` (`OK` hoặc `ERR-STATE`), `ReasonCode` (với `ERR-STATE`: tồn kho nguồn đã đổi [AI đề xuất tên mã]), `ResultJson`, `CreatedDate` — tra trước khi ghi, lưu kết quả Thành công và `ERR-STATE` |
| `adm.Log` (lõi) | INSERT | Một dòng nhật ký thao tác `TransferStock` cùng giao dịch (A-67). Bảng lõi, không nằm ở `sql-table/` nên không khai ở `tables:` |

Sự kiện EV-13 (tồn kho đích nhỏ hơn 0 sau dòng Import) phát bằng bộ phát sự kiện trong tiến trình (A-100); outbox của lõi chờ A-55, chưa có bảng `EventOutbox` ở PMS nên không khai ở `tables:`. Bảng thông báo và nhật ký gửi của MOD-14, nơi bên nhận EV-13 ghi cảnh báo tồn âm (F-14-06), đã có ở `sql-table/` (A-74) nhưng không khai ở `tables:` vì chức năng này không đọc và không ghi các bảng đó.

## Giao diện
[dev duyệt 2026-11-21] [sửa 2026-11-28 theo A-100: màn đứng riêng, mục menu riêng] [sửa 2026-12-13, dev duyệt: hàng tab chung của module Kho, hộp mở tại chỗ từ F-12-01 / F-12-02, truy vết phiếu, bộ lọc nạp sẵn (UI-12-07-10, UI-12-07-12)] (Q-67, theo mặc định: chấp nhận các điểm đề xuất và điểm chung ở decisions.md; A-81) Căn cứ: loại màn, cỡ hộp, nút và thông báo lấy từ khung FE (`list`, `form-dialog`, `detail-dialog` trong `fe-ui-catalog.yaml`; `ux/kinds/list.md`, `form-dialog.md`, `detail-dialog.md`); cột, bộ lọc, ô và thông điệp lấy từ bảng Hành động và Trường dữ liệu của SRS (`04_F07_chuyen-kho`) và AC-M12-154…160, 166, 167. **SRS chỉ mô tả bằng chữ (danh sách phiếu, hộp thoại Chuyển kho, các ô tồn chỉ đọc), không có mockup**, nên bố cục chi tiết là thiết kế mới của AI (D10). **Màn xem (D11):** SRS không nêu màn xem một phiếu, nhưng phiếu có 9 trường hiển thị (nhiều hơn 8 cột của lưới), người dùng chủ yếu đọc và đối chiếu, và có dữ liệu con (hai dòng sổ kho của phiếu), đạt ba tiêu chí của `detail-dialog.md` — nên đề xuất M3.

**Màn và luồng.** M1 Danh sách phiếu chuyển kho (`list`, chỉ đọc, nằm trong hàng tab chung của module Kho, xem UI-12-01-1) → bấm `Chuyển kho` → M2 Hộp Chuyển kho (`form-dialog`, `dialog-lg`); bấm đúp hoặc nút `Xem` trên dòng → M3 Hộp xem phiếu (`detail-dialog`, `dialog-lg`, footer chỉ nút `Đóng`). M2 mở TẠI CHỖ (không rời màn) từ ba nơi: nút `Chuyển kho` của M1, mục «Chuyển kho» trên dòng sản phẩm của F-12-01 (sản phẩm điền sẵn; Kho nguồn là kho của dòng khi đang xem theo từng kho) và nút `Chuyển kho` của F-12-02; xong thì lưới của màn đang đứng nạp lại; nút chính của hộp theo quyền `StockTransfer/Create` dù mở từ đâu (UI-12-07-10). M3 mở thêm được từ dòng chuyển kho của F-12-02 (mục «Xem phiếu chuyển kho») và từ hộp xem dòng sổ, khi có quyền `StockTransfer/Detail`. Không có màn sửa, huỷ, xoá phiếu; không có hộp xác nhận (UI-12-07-5).

**M1 — Danh sách phiếu chuyển kho.** Màn riêng có mục menu riêng (A-100), đầu màn có hàng tab chung của module Kho: Tồn kho · Sổ biến động · Chuyển kho · Đối soát kho (UI-12-01-1). Đầu trang `g-header`: tiêu đề "Chuyển kho"; bên phải nút `Chuyển kho` (chính), nút trợ giúp; KHÔNG có `Xuất Excel`, `Lịch sử` (UI-12-07-8). Không có hàng chip trạng thái (phiếu không có trạng thái). Lưới (8 cột hiện mặc định): STT · Số phiếu · Ngày · Sản phẩm (tên, dòng phụ mã) · Kho nguồn · Kho đích · Số lượng · Người tạo. Cột ẩn mặc định (bật trong cấu hình cột): Ghi chú · Thời điểm tạo. Kho đã Ngừng sử dụng hiện kèm "(đã ngừng)". Hàng tìm ở tiêu đề cột (dùng chung cho «Bộ lọc nâng cao»): **Số phiếu**, **Ngày** (khoảng từ–đến, cho phép một đầu), **Sản phẩm** và **Người tạo** (chọn một, danh sách nạp sẵn; sản phẩm gồm cả đã ngừng / thôi theo dõi kho, chữ là tên kèm tình trạng), **Kho nguồn** và **Kho đích** (chọn nhiều). Số lượng, Ghi chú, Thời điểm tạo không có ô lọc; sắp mặc định ngày giảm dần rồi số phiếu giảm dần; phân trang 50 dòng (tối đa 100). Lỗi "Từ ngày không được lớn hơn Đến ngày." chặn gọi (ô khoảng của lõi không cho chọn Từ > Đến). Cột tác vụ: nút `Xem`; không có nút sửa, huỷ, xoá. Rỗng chưa có dữ liệu: "Chưa có phiếu chuyển kho nào." + nút "Chuyển kho"; rỗng do lọc: câu riêng + "Xóa bộ lọc"; lỗi tải: "Thử lại".

**M2 — Hộp Chuyển kho (`dialog-lg`).** Đầu hộp: tiêu đề "Chuyển kho"; không có `Lịch sử`. Thân [dev duyệt 2026-12-09, UI/UX đợt 4]: dòng chữ chỉ đọc «Ngày ghi sổ [dd/MM/yyyy] (ngày hệ thống)» ở đầu thân (thay ô Ngày khoá cứng, vẫn nằm trong form để gửi `ExpectedDate`); hai nhóm có tiêu đề (`section.g-fg`, biểu tượng cùng dòng với chữ); thứ tự Tab theo cách gõ: Sản phẩm → Số lượng → Kho nguồn → Kho đích → Ghi chú; dấu * do lõi vẽ, nhãn không gõ tay:
- Nhóm **Hàng chuyển**: Sản phẩm* (`select-api`, tìm theo mã hoặc tên, `g-col-full`; chỉ sản phẩm `UseWarehouse` và `Status` true; điền sẵn khi mở từ dòng F-12-01, ô hiện đúng nhãn sản phẩm); MỘT hàng 3 cột (`g-form-row--3`): Số lượng* (`number` 3 chữ số thập phân, hậu tố là tên đơn vị tính), Kho nguồn* (`select`, kho đang Sử dụng và kho đã ngừng kèm "(đã ngừng)", điền sẵn Kho chính hoặc kho của dòng), Kho đích* (`select`, chỉ kho đang Sử dụng; điền sẵn khi chỉ có một kho hợp lệ); khi đổi sản phẩm hoặc kho, dải tồn giữ số cũ (chữ mờ) tới khi số mới về — số cũ chỉ để hiển thị, kiểm đủ tồn và khoá nút chỉ theo tồn đã đọc của đúng cặp đang chọn; dải chỉ đọc hai cột (`ct-info layout="inline"`): "Kho nguồn: Tồn hiện tại [24] → Tồn sau chuyển [14]" và "Kho đích: Tồn hiện tại [6] → Tồn sau chuyển [16]".
- Nhóm **Tuỳ chọn khác**: Ghi chú (`textarea` 2 dòng, đếm ký tự, tối đa 500, `g-col-full`).

Lỗi theo ô (đúng thông điệp ở R-12-07-4…13): "Kho nguồn và kho đích phải khác nhau" dưới ô Kho đích; "Kho nguồn chỉ còn [tồn] [đơn vị]; không chuyển được [số lượng]." dưới ô Số lượng (kèm khoá nút). `ERR-STATE` hiện `g-note` tông cảnh báo ở đầu thân với câu của SRS, cập nhật dải Tồn kho nguồn bằng S, GIỮ số lượng đã nhập (nếu vượt S thì lỗi dưới ô Số lượng và nút khoá) và sinh `RequestId` mới. `ERR-DAY`, `ERR-BUSY`, `ERR-INPUT`, lỗi ghi: `g-note` tông lỗi ở đầu thân, giữ mọi giá trị đã nhập, mở lại nút; `ERR-DAY` kèm nút phụ `Dùng ngày mới` (đọc lại VW-01, cập nhật Ngày, `ExpectedDate` và các ô Tồn, giữ `RequestId`). Khách sạn chưa có ngày hệ thống hoặc chưa đủ hai kho: `g-note` tông cảnh báo ở đầu thân và nút chính khoá. Footer (hộp `lg` có footer): nút chính `Chuyển kho` (`[jumpToInvalid]`: luôn bấm được khi form thiếu ô — hiện mọi lỗi và nhảy tới ô lỗi đầu; chỉ khoá khi đang xử lý; chưa có ngày hệ thống hoặc chưa đủ hai kho thì không ghi và đã có dải báo trên đầu thân), nút `Đóng`, biểu tượng hợp lệ báo đủ hoặc thiếu; KHÔNG có `Xoá`, KHÔNG có "Lưu và thêm mới" (UI-12-07-4). Thông báo thành công là toast có đối tượng: "Đã chuyển [10] [chai] [Bia] từ [Kho chính] sang [Quầy bar] (phiếu [12])".

**M3 — Hộp xem phiếu (`dialog-lg`, chỉ đọc, footer `Đóng`; nạp trước khi mở, khung xương chỉ hiện khi chờ lâu).** Đầu hộp: tiêu đề "Phiếu chuyển kho [số phiếu] · [Ngày dd/MM/yyyy]"; không có nút `Sửa`, `Huỷ`, `Lịch sử`. Thân: `ct-info layout="table" [bordered]="true" columns="2"` (nhãn dài nhất đo bằng Chrome để đặt `labelWidth`; ô rỗng "—"): nhóm **Phiếu** (Số phiếu · Ngày · Sản phẩm kèm mã · Đơn vị tính · Số lượng · Ghi chú, cả hàng) và nhóm **Kho và người ghi** (Kho nguồn · Kho đích · Người tạo · Thời điểm tạo); dưới là khối chỉ xem `readonly-table` gọn "Hai dòng sổ kho của phiếu": Loại (Xuất kho · Nhập kho) · Kho · Số lượng · Thay đổi tồn (−10, +10). Nạp: `g-skeleton`; không còn phiếu: `g-empty-state` "Dữ liệu không tồn tại"; lỗi nạp: `g-error-state` + "Thử lại".

**Hình phác (M1 / M2).**
```
 M1  Chuyển kho                                       [Chuyển kho] [?]
 STT Số phiếu Ngày       Sản phẩm      Kho nguồn  Kho đích   Số lượng Người tạo
  1  12       21/11/2026 Bia 333 lon   Kho chính  Quầy bar   10       kho01
  2  11       20/11/2026 Lạc rang      Quầy bar   Kho chính  4        kho01

 M2 (lg)  Chuyển kho                                                     [x]
  ⓘ Ngày ghi sổ 21/11/2026 (ngày hệ thống)
  Hàng chuyển   Sản phẩm* [ BIA333 · Bia 333 lon                      v ]
                Số lượng* [ 10 ] lon   Kho nguồn* [ Kho chính v ]   Kho đích* [ Quầy bar v ]
                Kho chính: Tồn 24 → 14        Quầy bar: Tồn 6 → 16
  Tuỳ chọn khác Ghi chú    [ Bổ sung quầy bar                         ]
                                              (hợp lệ)  [Đóng] [Chuyển kho]
```

**Điểm cần dev quyết**
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-12-07-1 | Có M3 hộp xem phiếu (đạt ba tiêu chí D11: 9 trường, đọc đối chiếu, hai dòng kho con), mở bằng bấm đúp hoặc nút `Xem`; thêm quyền `StockTransfer/Detail` [AI đề xuất] ngoài tệp luồng §3 | Chỉ lưới và cấu hình cột (Ghi chú, Thời điểm tạo xem ở cột ẩn): bỏ `Detail`, nhưng người dùng không thấy hai dòng sổ kho của phiếu ở đây (phải sang F-12-02) |
| UI-12-07-2 | Hộp Chuyển kho `dialog-lg` (hai nhóm «Hàng chuyển» — Sản phẩm, rồi Số lượng, Kho nguồn, Kho đích cùng một hàng 3 cột — và «Tuỳ chọn khác»; dev duyệt 2026-12-09) để dải tồn hai kho nằm cạnh nhau | `dialog-md` xếp dọc: hẹp hơn nhưng dải tồn hai kho chồng lên nhau, phải cuộn |
| UI-12-07-3 | Danh sách Kho đích gồm mọi kho đang Sử dụng, kể cả kho đang chọn làm nguồn; chọn trùng thì lỗi "Kho nguồn và kho đích phải khác nhau" dưới ô Kho đích (đúng chữ SRS) | Loại kho nguồn khỏi danh sách đích: người dùng không bao giờ gặp lỗi trùng nhưng đổi Kho nguồn phải tải lại danh sách đích |
| UI-12-07-4 | Nút `Chuyển kho` (đóng hộp và nạp lại danh sách sau khi lưu, mặc định SRS ở OQ-M12-007) VÀ «Lưu và thêm mới» của lõi (dev chốt review UX 2026-12-24, D5a): giữ Kho nguồn · Kho đích, xoá sản phẩm, số lượng và ghi chú, sinh `RequestId` mới, đọc lại tồn; vẫn MỘT sản phẩm mỗi phiếu (OQ-M12-029). Nhãn nút phụ do lõi cố định | Chỉ nút `Chuyển kho` đóng hộp (mặc định SRS cũ; đóng hộp bắt mở lại để chuyển mặt hàng kế tiếp) |
| UI-12-07-5 | Không có hộp xác nhận trước khi ghi: hộp đã hiện sẵn tồn sau chuyển của hai kho để người dùng tự kiểm | Thêm hộp xác nhận ("Chuyển [10] [chai] [Bia] từ [Kho chính] sang [Quầy bar]?") vì phiếu không huỷ được, chỉ chuyển ngược: an toàn hơn nhưng thêm một cú bấm mỗi lần |
| UI-12-07-6 | Gặp `ERR-STATE` thì hộp giữ nguyên, hiện `g-note` và tồn mới, giữ số lượng đã nhập (đúng AC-M12-156: sửa số lượng rồi bấm Lưu lần nữa) | Đóng hộp và buộc mở lại: đơn giản hơn nhưng mất số lượng và ghi chú đã gõ |
| UI-12-07-7 | Lưới 8 cột hiện mặc định (STT, Số phiếu, Ngày, Sản phẩm, Kho nguồn, Kho đích, Số lượng, Người tạo); Ghi chú và Thời điểm tạo ẩn mặc định (xem ở M3 hoặc bật ở cấu hình cột) | Hiện Ghi chú thay Người tạo: đúng thứ tự cột SRS hơn nhưng người tạo là thông tin truy trách nhiệm |
| UI-12-07-8 | KHÔNG có `Xuất Excel`, `Nhập Excel`, `Lịch sử` ở danh sách và không có chip trạng thái (phiếu chỉ ghi thêm, không có trạng thái; điểm chung C1, C3; SRS không xuất file) | Thêm `Xuất Excel` theo chuẩn list: thêm endpoint `Export`, ngoài SRS; thêm `Lịch sử` mở nhật ký lõi lọc theo phiếu: cần quyền xem nhật ký lõi |
| UI-12-07-9 | Không có nút sửa, huỷ, xoá, kể cả `Chuyển ngược` trên dòng (chuyển nhầm thì mở hộp Chuyển kho và chọn ngược lại, R-12-07-20) | Thêm nút `Chuyển ngược` trên dòng mở M2 điền sẵn sản phẩm, đổi chỗ hai kho và số lượng của phiếu: nhanh hơn khi chuyển nhầm nhưng kho nguồn cũ phải còn Sử dụng để làm kho đích |
| UI-12-07-10 | Hộp Chuyển kho mở tại chỗ từ nút của M1, từ dòng sản phẩm F-12-01 và từ đầu F-12-02 [dev duyệt 2026-12-13; thay đề xuất 2026-11-28 «chỉ mở từ màn»] | Không thêm nút ở F-12-02 (đúng bảng nút của SRS M12-F02, lệch chữ của LF-M12-13) |
| UI-12-07-11 | Khách sạn chưa đủ hai kho: nút `Chuyển kho` vẫn hiện, hộp mở với `g-note` "Khách sạn cần ít nhất hai kho để chuyển kho" và nút chính khoá | Ẩn nút `Chuyển kho` khi khách sạn chỉ có một kho: gọn hơn nhưng người dùng không biết vì sao không thấy chức năng |
| UI-12-07-12 | Mục menu riêng, tiêu đề trang, và hàng tab chung của module Kho ở đầu màn [dev duyệt 2026-12-13] | Mở từ hàng tab chung của module Kho ngay đợt này (UI-12-01-1): cần các màn anh em chưa sinh |

## Còn mở
- [sinh mã 2026-11-28, chờ dev] Chờ khoá hàng `Product` quá hạn cũng trả câu «Hệ thống đang đóng ngày…» của `ERR-BUSY`; ngày lọc sai định dạng bị khung từ chối trước nên không ra câu «Bộ lọc không hợp lệ.»; danh sách chỉ sắp theo Số phiếu, Ngày, Số lượng, Thời điểm tạo; ghi chú dài quá 500 ký tự bị khung từ chối trước khi tra `RequestId`.
- Giao diện: đề xuất của AI ở mục Giao diện, dev đã duyệt theo mặc định ngày 2026-11-21 (A-81).
- OQ-M12-007 (SRS, mở): giá trị mặc định của giao diện — thứ tự sắp xếp (ngày giảm dần rồi số phiếu giảm dần), 50 dòng mỗi trang, hộp Chuyển kho đóng hay giữ mở sau khi lưu. Đang dùng mặc định của SRS (R-12-07-26, UI-12-07-4).
- OQ-M12-029 (SRS, mở): có cần phiếu chuyển kho nhiều dòng (nhiều sản phẩm một phiếu) không. Đang dùng mặc định của SRS: mỗi phiếu một sản phẩm, chuyển cả xe hàng nhiều mặt là nhiều phiếu (R-12-07-3); phiếu nhiều dòng cần hợp đồng đổi `StockTransfer` thành đầu phiếu và dòng phiếu. `UI-12-07-4` (nút chuyển tiếp) là cách giảm thao tác trong lúc chờ.
- SRS lệch: LF-M12-13 bước 1 nói hộp Chuyển kho mở được từ M12-F02 nhưng bảng nút của M12-F02 (F-12-02) không có nút Chuyển kho; đã đề xuất thêm nút ở F-12-02 (UI-12-07-10), không sửa SRS. Hai lối vào còn lại (M12-F01 và nút của chính chức năng) khớp SRS.
- `CommandRequest.ResultCode` ở DDL chỉ nhận `OK` và `ERR-STATE`; `ERR-DUP` không phải mã lưu mà là cách hợp đồng gọi việc trả kết quả cũ khi gửi lại cùng `RequestId`. Cột phụ `ReasonCode` cho `ERR-STATE` của chuyển kho là tên gợi ý [AI đề xuất]; cột phụ của lệnh này nếu cần thêm bằng script migration (CR-01, A-63).
- `StockTransfer` không có ràng buộc "tồn kho nguồn đủ" và "kho đích đang Sử dụng" ở DB (cần bảng khác): do máy chủ kiểm (R-12-07-6, R-12-07-10); `CK_StockTransfer_Warehouses` chỉ bảo đảm hai kho khác nhau.
- Phát EV-13 bằng bộ phát sự kiện trong tiến trình (A-100), chưa có bên nhận cho tới khi sinh F-14-06; chuyển sang outbox khi A-55 xong. Gộp cảnh báo tồn âm là việc của MOD-14 (F-14-06, R-14-06-7); bảng thông báo đã có ở `sql-table/` (A-74).
