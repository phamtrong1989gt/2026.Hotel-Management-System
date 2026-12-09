---
id: F-02-10
name: Dịch vụ (kể cả giá, thuế, phí)
module: HotelConfig
module_no: 2
actor: QUAN_TRI — Quản trị viên
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §4, doc/modules/MOD-02_cau-hinh-khach-san/04_F10_dich-vu.md, A-10, A-59, A-60, A-62, A-65, A-97, OQ-M02-005, OQ-M02-017, OQ-M02-042, OQ-M02-044, OQ-M02-045]
tables:
  - sql-table/Service.sql | doc-ghi
  - sql-table/ServiceType.sql | chi-doc
  - sql-table/Unit.sql | chi-doc
  - sql-table/Warehouse.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
  - sql-table/TaxAndServiceCharge.sql | chi-doc
  - sql-table/HotelServiceBinding.sql | chi-doc
  - sql-table/ProductsService.sql | doc-ghi
  - sql-table/Transaction.sql | chi-doc
  - sql-table/PartnerReceipt.sql | chi-doc
  - sql-table/TimeSystem.sql | chi-doc
enums: [EServiceNature, EPaymentKind, EBillType]
open: []
---

# F-02-10 — Dịch vụ (kể cả giá, thuế, phí)

## Mục tiêu
Quản lý các dịch vụ cụ thể của MỘT khách sạn: dịch vụ khách dùng (Revenue) và phương thức thanh toán (Payment). Dịch vụ là đơn vị thực sự được ghi thành giao dịch tiền ở MOD-08; chức năng này giữ giá niêm yết, thuế, phí dịch vụ và các cờ hành vi. Đổi giá, thuế, phí của dịch vụ đã có đi qua hành động nhạy cảm riêng (`M02-F10-EDIT_PRICING`).

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO và có vai trò Quản trị viên (quyền theo `Controller/Action` ở SSO, A-09; luồng phẳng D12: vai trò quản trị có tất cả quyền).
- Khách sạn đang mở đã có `Id`; client gửi `HotelId` trong mỗi request (A-10).
- Người dùng đã chọn một loại dịch vụ ở khung trái (F-02-09); dịch vụ mới luôn thuộc loại đang chọn và loại đó phải đang Sử dụng.
- Dịch vụ doanh thu cần đơn vị tính đang Sử dụng của khách sạn đang mở ở MOD-01 (đọc qua VW-10; danh mục riêng theo khách sạn, A-97). Dịch vụ gắn sản phẩm chọn được kho xuất (F-02-16; khách sạn luôn có Kho chính).
- Hành động `M02-F10-EDIT_PRICING` cần mã quyền riêng (hành động nhạy cảm).

## Luồng chính
**Xem danh sách** (M02-F10-VIEW)
1. Người dùng chọn một loại dịch vụ ở khung trái: khung phải nạp trang đầu dịch vụ của loại đó, theo `Code` tăng dần [theo mặc định OQ-M02-022 của SRS].
2. Người dùng tìm theo tiêu đề cột, lọc Trạng thái, đổi trang / số dòng hoặc bấm tiêu đề cột: máy chủ trả trang mới kèm tổng số dòng. Dòng có nhãn "Giao dịch Discount" (`IsDiscountTrans`), "Chưa hiệu lực" / "Hết hiệu lực" (so với ngày hệ thống, chỉ để nhìn) và "Chưa gắn sản phẩm" (`BillType` 1 chưa có sản phẩm liên kết).

**Thêm** (M02-F10-ADD)
1. Người dùng bấm Thêm dịch vụ (khoá khi loại đang chọn Ngừng sử dụng): hộp thoại mở, các trường hiện theo `Nature` của loại cha (BR-M02-062). Công tắc Trạng thái bật.
2. Loại Revenue: ô thuế, phí điền sẵn mức mặc định của khách sạn và `IsNET` điền sẵn bật (BR-M02-137); `BillType` mặc định Default; ô Kho xuất chỉ hiện khi chọn `BillType` 1; bật "Giao dịch Discount" thì `BillType` về Default và khoá, giá về 0, hiện hai ô ngày hiệu lực (BR-M02-141, BR-M02-165).
3. Loại Payment: chỉ có Mã, Tên, Trạng thái và, với `PaymentKind` Payment, Deposit hoặc Refund, ô "Vào tiền mặt của ca" bắt buộc chọn Có hoặc Không, không điền sẵn; chọn Không thì hiện ô "Bắt buộc mã tham chiếu thanh toán" tick sẵn; chọn Có thì ô đó ẩn (BR-M02-162, BR-M02-144). Loại Receivable không có ô tiền mặt (`IsCash` lưu false) nên ô "Bắt buộc mã tham chiếu thanh toán" hiện ngay, tick sẵn.
4. Bấm Lưu: máy chủ kiểm khách sạn, loại cha, bắt buộc, độ dài, miền giá trị, các điều kiện chéo trường, rồi trùng `Code` và `Name`; có lỗi thì hiện dưới đúng trường, không ghi.
5. Cảnh báo mềm (chỉ ở giao diện): thuế suất hợp lệ nhưng chưa có trong mức Tax đang Sử dụng của khách sạn (BR-M02-064); dịch vụ Deposit hoặc Refund chọn "Vào tiền mặt" Không (BR-M02-162). Người dùng xác nhận mới tiếp tục.
6. Hợp lệ: ghi bản ghi kèm `HotelId`, điền `CreatedDate` / `CreatedUser`, lõi ghi nhật ký; đóng hộp thoại và nạp lại khung phải.

**Sửa** (M02-F10-EDIT)
1. Bấm Sửa trên một dòng: hệ thống nạp lại bản ghi mới nhất theo `Id` (không còn thì báo "Dữ liệu không tồn tại") rồi mở hộp thoại; `ServiceTypeId` không đổi; `Price`, `TaxRate`, `ServiceCharge`, `IsNET` hiện chỉ đọc (đổi bằng luồng Đổi giá, thuế, phí).
2. Đổi trường khác, bấm Lưu: kiểm như khi thêm, loại trừ chính bản ghi. Mỗi lần đổi `IsAllowEditPrice` hoặc `IsDiscountTrans`, hệ thống ghi nhật ký đổi trường vào `adm.Log` của lõi (BR-M02-113, BR-M02-142; Q-58 → A-67); đổi `RequirePaymentRef` hoặc kho xuất hoặc hai ngày hiệu lực chỉ có nhật ký của lõi.
3. Đổi `IsCash` hoặc `BillType` khi dịch vụ đã có tham chiếu: máy chủ chặn (thuộc tính khoá, BR-M02-063, BR-M02-156).
4. Công tắc Trạng thái bật sang tắt: dịch vụ đang được gán cấu hình thì chặn (BR-M02-070); có tham chiếu khác thì hiện cảnh báo số lượng theo từng bảng, người dùng xác nhận mới ghi. Tắt sang bật: loại cha và kho xuất phải đang Sử dụng (BR-M02-152).
5. Ghi: điền `UpdatedDate` / `UpdatedUser`, lõi ghi nhật ký, đóng hộp thoại, nạp lại khung phải.

**Đổi giá, thuế, phí** (M02-F10-EDIT_PRICING)
1. Bấm Đổi giá, thuế, phí trên dòng dịch vụ Revenue đã có `Id` (dịch vụ Payment không có nút này): hộp thoại nhỏ mở với giá trị hiện tại của `Price`, `TaxRate`, `ServiceCharge`, `IsNET`.
2. Nhập giá trị mới, có thể chọn nhanh mức từ nút Mức thuế phí; nút Lưu khoá khi chưa hợp lệ hoặc chưa đổi giá trị nào.
3. Bấm Lưu: hệ thống hiện "Giá, thuế, phí mới chỉ áp dụng cho giao dịch phát sinh sau khi lưu" và hỏi xác nhận (BR-M02-066).
4. Xác nhận: ghi giá trị mới, điền `UpdatedDate` / `UpdatedUser`, ghi nhật ký đổi trường cho mỗi trường đổi (BR-M02-067; một dòng `adm.Log` mỗi trường, Q-58 → A-67). Từ chối xác nhận hoặc không đổi giá trị nào thì không ghi.

**Xoá** (M02-F10-DELETE)
1. Bấm Xoá trong hộp thoại sửa: dịch vụ đang được gán cấu hình thì chặn "Dịch vụ đang được gán cho cấu hình [BindingCode]; hãy bỏ gán trước"; ngược lại hệ thống gọi hàm đếm tham chiếu (DC-12).
2. Có tham chiếu (giao dịch hoặc bản ghi khác): chặn "Không thể xoá vì đã có N bản ghi khác sử dụng", giữ bản ghi; người dùng có thể Ngừng sử dụng kèm cảnh báo nêu số lượng.
3. Không có tham chiếu: hộp thoại xác nhận; xác nhận thì xoá thật cùng các dòng `ProductsService` của dịch vụ, lõi ghi nhật ký, nạp lại khung phải; sản phẩm mất liên kết cuối của nó hiện nhãn "Chưa gắn dịch vụ".

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-02-10-1 | Mọi truy vấn và lệnh mang `HotelId` của khách sạn đang mở; máy chủ từ chối bản ghi của khách sạn khác (kể cả gọi thẳng API). `HotelId` không đổi sau khi tạo. Loại dịch vụ, đơn vị tính, kho xuất và dịch vụ gán phải cùng `HotelId` với dịch vụ. | BR-M02-001, BR-M02-002, BR-M02-003, A-10, A-97 |
| R-02-10-2 | `Code` bắt buộc, tối đa 50 ký tự; `Name` bắt buộc, tối đa 200 ký tự; máy chủ bỏ khoảng trắng đầu và cuối rồi mới kiểm và lưu. | BR-M02-005, BR-M02-006, BR-M02-151 |
| R-02-10-3 | `Code` và `Name` duy nhất vĩnh viễn theo `HotelId`, không phân biệt hoa thường, sau khi bỏ khoảng trắng đầu và cuối, kể cả dịch vụ đã Ngừng sử dụng (ràng buộc duy nhất thường, không lọc theo `Status`). Mã hoặc tên của bản ghi đã xoá thật được dùng lại; của bản ghi chỉ Ngừng sử dụng thì không. | BR-M02-005, BR-M02-006, BR-M02-007, A-60 |
| R-02-10-4 | Trùng `Code` hoặc `Name` thì từ chối lưu, hiện lỗi ngay dưới đúng trường ("Mã đã tồn tại" / "Tên đã tồn tại"), không ghi; khi sửa, kiểm trùng loại trừ chính bản ghi đang sửa. | BR-M02-008 |
| R-02-10-5 | `ServiceTypeId` bắt buộc, lấy từ loại đang chọn ở khung trái, phải là loại cùng khách sạn và đang Sử dụng, và KHÔNG đổi khi sửa. | BR-M02-061, BR-M02-003, BR-M02-152 |
| R-02-10-6 | Thêm dịch vụ dưới loại đang Ngừng sử dụng bị từ chối "[Loại dịch vụ] [Code] đã ngừng sử dụng"; bật lại (`Status` true) dịch vụ khi loại cha đang Ngừng sử dụng bị từ chối "Hãy dùng lại loại dịch vụ [Code] trước". Máy chủ đọc lại `Status` của loại cha trong chính giao dịch ghi và giữ khoá hàng cha tới khi ghi xong. | BR-M02-152 |
| R-02-10-7 | Trường hiện hoặc ẩn theo `Nature` của loại cha. `Nature` 0 (Revenue): `UnitId`, `Price`, `TaxRate`, `ServiceCharge`, `IsNET`, `BillType`, `IsAllowEditPrice`, `IsDiscountTrans` hiện và bắt buộc. `Nature` 1 (Payment): các trường này ẩn và máy chủ lưu `Price` 0, `UnitId` trống, `TaxRate` 0, `ServiceCharge` 0, `IsNET` false, `BillType` 0, `IsAllowEditPrice` false, `IsDiscountTrans` false bất kể giá trị gửi lên; `IsCash` chỉ hiện ở Payment; `RequirePaymentRef` hiện theo R-02-10-28. | BR-M02-062, BR-M02-154 |
| R-02-10-8 | Dịch vụ `Nature` 0: `UnitId` bắt buộc, chỉ nhận đơn vị tính đang Sử dụng của cùng khách sạn (VW-10); đơn vị tính của khách sạn khác bị từ chối ở mọi đường ghi (kể cả nhập Excel và gọi thẳng API). Dịch vụ `Nature` 1 không có giá niêm yết và đơn vị tính; MOD-08 và module khác KHÔNG đọc `Price` hay `UnitId` của dịch vụ thanh toán và không điền sẵn ô số tiền bằng giá niêm yết. | BR-M02-061, BR-M02-154, A-97, A-84 |
| R-02-10-9 | `Price` (dịch vụ `Nature` 0) bắt buộc, là số nguyên đồng từ 0 đến 9,999,999,999,999; số lẻ, số âm hoặc vượt trần bị từ chối "Giá phải là số nguyên đồng từ 0 đến 9,999,999,999,999", không ghi, ở giao diện lẫn máy chủ. | BR-M02-061, BR-M02-151, DC-11 |
| R-02-10-10 | `TaxRate` là phần trăm (5 nghĩa là 5%), nhập TỰ DO từ 0 đến 100, tối đa 2 chữ số thập phân (vd 10,5 · 5,4) — dev chốt 2026-11-22, thay luật «chỉ 0, 5, 8, 10» (D92) CHO RIÊNG `Service`; giá trị ngoài 0–100 bị từ chối "Thuế suất phải từ 0 đến 100", không ghi, ở giao diện lẫn máy chủ. `Hotel.DefaultTaxRate`, mức Tax của `TaxAndServiceCharge` và ánh xạ hoá đơn điện tử (MOD-09) VẪN chỉ 0, 5, 8, 10. | BR-M02-064, BR-M02-151, dev 2026-11-22 (thay BR-M02-163 cho Service) |
| R-02-10-11 | `ServiceCharge` là phần trăm từ 0 đến 100, tối đa 2 chữ số thập phân; ngoài khoảng hoặc quá 2 chữ số thập phân bị từ chối ("Phí dịch vụ phải từ 0 đến 100" / "Phí dịch vụ tối đa 2 chữ số thập phân"), không ghi. Đơn vị và độ chính xác còn chờ kế toán thuế xác nhận [OQ-M02-005: giữ mặc định này]. | BR-M02-064, BR-M02-151, OQ-M02-005 |
| R-02-10-12 | Khi mở hộp thoại thêm dịch vụ Revenue: `TaxRate` điền sẵn `Hotel.DefaultTaxRate`, `ServiceCharge` điền sẵn `Hotel.DefaultServiceCharge`, `IsNET` điền sẵn true; người dùng sửa được từng ô. Cột mặc định của khách sạn trống thì ô để trống. Điền sẵn chỉ xảy ra lúc mở form thêm: KHÔNG sửa dịch vụ đã có, KHÔNG hồi tố, KHÔNG đổi cách tính giao dịch; hộp thoại Đổi giá, thuế, phí KHÔNG điền sẵn gì. | BR-M02-137, BR-M02-136, CF-42 |
| R-02-10-13 | Cảnh báo mềm: `TaxRate` hợp lệ nhưng không trùng `Percentage` nào của mức Tax đang Sử dụng ở khách sạn thì hiện "Mức thuế chưa có trong danh sách mức của khách sạn; hoá đơn điện tử có thể không ánh xạ được loại thuế suất" và vẫn lưu khi người dùng xác nhận. Xác nhận chỉ ở giao diện, máy chủ không đòi cờ xác nhận. **Từ 2026-11-22 TaxRate tự do nên giá trị như 10,5 luôn gặp cảnh báo này trừ khi danh mục thuế suất của khách sạn có mức cùng giá trị.** | BR-M02-064, BR-M02-163 |
| R-02-10-14 | `IsNET` true nghĩa là giá nhập đã gồm thuế và phí (giá cuối khách trả, Gross); false nghĩa là thuế và phí cộng thêm ngoài giá. Công thức tách ngược và làm tròn thuộc MOD-08 (DC-04); MOD-02 chỉ lưu `TaxRate`, `ServiceCharge`, `IsNET`. | BR-M02-065, DC-04 |
| R-02-10-15 | `Price`, `TaxRate`, `ServiceCharge` (và `IsNET` [OQ-M02-017: giữ mặc định có]) của dịch vụ đã có chỉ đổi qua hành động `M02-F10-EDIT_PRICING`; lệnh sửa thường KHÔNG mang bốn trường này [AI đề xuất]. Giá, thuế, phí mới chỉ áp dụng cho giao dịch phát sinh sau khi lưu; giao dịch đã ghi giữ giá, thuế, phí đã chốt (INV-08). | BR-M02-066, INV-08, OQ-M02-017 |
| R-02-10-16 | Trước khi lưu ở `M02-F10-EDIT_PRICING` hệ thống hiện "Giá, thuế, phí mới chỉ áp dụng cho giao dịch phát sinh sau khi lưu" và hỏi xác nhận; không bắt buộc nhập lý do. Hành động là hành động nhạy cảm: có mã quyền riêng. Chỉ có ở dịch vụ đã có `Id` và thuộc loại `Nature` 0. | BR-M02-066, BR-M02-154 |
| R-02-10-17 | Mỗi lần `M02-F10-EDIT_PRICING` đổi giá trị, hệ thống ghi vào `adm.Log` của lõi MỘT dòng cho mỗi trường đổi (Q-58 → A-67): `Action` mang "trường: giá trị cũ → giá trị mới", `ObjectType` / `ObjectId` là chức năng / bản ghi, `DepartmentId` là khách sạn (A-56), thời điểm và người thực hiện do lõi điền; không đổi giá trị thì không ghi dòng nào. | BR-M02-067, INV-21 |
| R-02-10-18 | Dịch vụ đang được gán `CANCEL_FEE` hoặc `COMPENSATION` không đổi `IsNET` sang false được: báo "Dịch vụ đang được gán cho cấu hình [BindingCode] nên phải giữ IsNET bật". | BR-M02-066, BR-M02-089 |
| R-02-10-19 | `BillType` chỉ nhận 0 (Default) hoặc 1 (BillItems, ghi giao dịch theo từng sản phẩm). Dịch vụ `BillType` 1 chưa có sản phẩm liên kết hiện nhãn "Chưa gắn sản phẩm"; việc chặn ghi giao dịch thật cho dịch vụ này thuộc MOD-08 (đọc liên kết qua VW-07). `Service` KHÔNG có cờ dùng kho (cờ nằm ở `Product.UseWarehouse`). | BR-M02-069, BR-M02-068 |
| R-02-10-20 | `BillType` là thuộc tính khoá khi còn dòng `ProductsService`: đổi từ 1 sang 0 khi còn sản phẩm liên kết bị chặn "Không thể đổi vì còn N sản phẩm liên kết; hãy gỡ liên kết ở sản phẩm trước"; đổi sang 1 khi dịch vụ đang gán ở `HotelServiceBinding` hoặc có `IsDiscountTrans` true cũng bị chặn. Đổi từ 1 sang 0 được phép thì `WarehouseId` về trống. Việc chặn này là quy tắc riêng, không phải kết quả hàm đếm DC-12. | BR-M02-156, BR-M02-148, BR-M02-142, BR-M02-010 |
| R-02-10-21 | `IsAllowEditPrice` (cờ cho sửa giá tay khi ghi giao dịch) mặc định false, hiện ở dịch vụ Revenue; mỗi lần đổi ghi `adm.Log` như R-02-10-17, không cần mã quyền riêng. | BR-M02-062, BR-M02-113, INV-21 |
| R-02-10-22 | `IsDiscountTrans` (nhãn "Giao dịch Discount", mặc định false) đánh dấu dịch vụ giảm giá toàn đơn; chỉ hiện ở dịch vụ loại `Nature` 0. Khi bật: `BillType` phải là 0 và ô khoá, `Price` điền sẵn 0 khi thêm, `IsAllowEditPrice` giữ giá trị đã lưu nhưng không có tác dụng, `IsNET` KHÔNG bị khoá. Tắt cờ thì ô `BillType` mở lại và hai ngày hiệu lực về trống. Mỗi lần đổi `IsDiscountTrans` ghi `adm.Log` như R-02-10-17 (MỘT dòng cho mỗi trường đổi, `Action` = "trường: cũ → mới"). MOD-08 tính qua DC-04 với số lượng −1; MOD-02 chỉ lưu cờ. | BR-M02-141, DC-04, D69, A-67 [AI đề xuất: ghi rõ nhật ký đổi `IsDiscountTrans` cho khớp mục Tác động bảng và luồng Sửa, soát chéo Q-73] |
| R-02-10-23 | Điều kiện bật `IsDiscountTrans` (máy chủ kiểm, giao diện chỉ gợi ý): (a) `BillType` 1 không bật được "Dịch vụ gắn sản phẩm không thể là giao dịch giảm giá"; (b) dịch vụ đang gán `ROOM_DAY`, `ROOM_HOUR`, `EAL_IN`, `EAL_OUT`, `CANCEL_FEE` hoặc `COMPENSATION` không bật được "Dịch vụ đang được gán cho cấu hình [BindingCode] nên không thể là giao dịch giảm giá"; (c) khi cờ bật, đổi `BillType` sang 1 bị từ chối "Dịch vụ giảm giá không thể gắn sản phẩm". Mặc định chờ OQ-M02-042: cho bật hoặc tắt khi dịch vụ đã có giao dịch (giao dịch cũ giữ snapshot), không thêm loại cha riêng cho nhóm giảm giá. | BR-M02-142, OQ-M02-042, INV-08 |
| R-02-10-24 | `IsCash` ("Vào tiền mặt của ca") chỉ đặt được cho dịch vụ có loại cha `Nature` 1 và `PaymentKind` 0, 1 hoặc 2; khi thêm bắt buộc chọn Có hoặc Không và KHÔNG có giá trị điền sẵn; chưa chọn thì nút Lưu khoá và hiện "Chọn Có hoặc Không cho ô Vào tiền mặt của ca"; máy chủ từ chối lệnh thêm không mang `IsCash` với cùng thông điệp. Lệnh sửa không mang `IsCash` giữ giá trị đang lưu. | BR-M02-063, BR-M02-162, D92 |
| R-02-10-25 | Loại cha có `PaymentKind` 3 (Receivable, ghi công nợ): ô `IsCash` ẩn và dịch vụ lưu false; lệnh mang `IsCash` true bị từ chối "Dịch vụ công nợ không dùng cờ tiền mặt". Ở loại `Nature` 0 `IsCash` lưu false. | BR-M02-153, INV-18 |
| R-02-10-26 | `IsCash` là thuộc tính khoá: khi DC-12 đếm tham chiếu tới dịch vụ lớn hơn 0 (giao dịch `Transaction.ServiceId`, phiếu thu đối tác `PartnerReceipt.ServiceId` hoặc gán cấu hình `HotelServiceBinding.ServiceId`) thì KHÔNG đổi được, báo "Không thể đổi vì đã có N bản ghi khác sử dụng". Đổi `IsCash` làm đổi điều kiện của `RequirePaymentRef` theo R-02-10-28. | BR-M02-063, DC-12 [AI đề xuất: bổ sung `PartnerReceipt.ServiceId` (dịch vụ Payment) theo `sql-table/`, soát chéo Q-73] |
| R-02-10-27 | Dịch vụ `PaymentKind` 1 (Đặt cọc) hoặc 2 (Hoàn tiền) khi bấm Lưu với `IsCash` Không hiện hộp thoại "Dịch vụ này không vào tiền mặt của ca" với nút Xác nhận và Quay lại, chỉ lưu khi xác nhận; hiện khi thêm với Không và khi sửa đổi từ Có sang Không; sửa trường khác của dịch vụ đã là Không thì không hỏi lại; dịch vụ `PaymentKind` 0 không hỏi. Xác nhận chỉ ở giao diện. | BR-M02-162 |
| R-02-10-28 | `RequirePaymentRef` quyết định MOD-08 có bắt buộc `PaymentRef` khi ghi giao dịch hoặc phiếu thu của dịch vụ này. Đủ điều kiện khi loại cha `Nature` 1 và `IsCash` false: thêm thì ô hiện và KHÔNG tick sẵn (false — **[dev 2026-12-09]** «không ép mã tham chiếu»), người dùng tick được; không đủ điều kiện (loại cha `Nature` 0 hoặc `IsCash` true) thì ô ẩn và máy chủ lưu false bất kể giá trị gửi lên, không báo lỗi. Lệnh thêm đủ điều kiện không gửi giá trị thì lưu true; lệnh sửa không gửi giá trị thì giữ giá trị đang lưu. | BR-M02-143, BR-M02-144, D88 |
| R-02-10-29 | **[dev 2026-12-09]** Dịch vụ Receivable không tiền mặt cũng mặc định `RequirePaymentRef` false; quản trị viên bật cờ nếu khách sạn muốn bắt mã (đóng OQ-M02-044). `RequirePaymentRef` KHÔNG phải thuộc tính khoá, không cần mã quyền riêng, không hỏi xác nhận riêng; giá trị mới chỉ áp cho lần ghi sau của MOD-08. Đổi cờ chỉ có nhật ký của lõi, không ghi `AuditLog` riêng [OQ-M02-045: giữ mặc định này]. | BR-M02-143, BR-M02-144, OQ-M02-044, OQ-M02-045 |
| R-02-10-30 | `WarehouseId` ("Kho xuất khi bán") không bắt buộc, chỉ hiện và lưu ở dịch vụ `BillType` 1 (dịch vụ khác lưu trống bất kể giá trị gửi lên); trống nghĩa là Kho chính. Danh sách chọn gồm "Mặc định: Kho chính" và mọi kho `IsActive` true của khách sạn; kho khác khách sạn hoặc đã ngừng bị từ chối "Kho không thuộc khách sạn này hoặc đã ngừng sử dụng". Lệnh sửa không đổi `WarehouseId` thì máy chủ không kiểm lại kho; chỉ kiểm khi đặt `WarehouseId` mới hoặc khi bật lại dịch vụ. | BR-M02-166, BR-M02-003, BR-M02-152 |
| R-02-10-31 | Bật lại dịch vụ khi kho xuất của nó đang Ngừng sử dụng bị từ chối "Hãy đổi kho xuất của dịch vụ trước"; đổi ô kho xuất sang kho đang Sử dụng (hoặc về mặc định) trong cùng lần Lưu thì bật lại được. Mọi sản phẩm liên kết với dịch vụ cùng xuất từ một kho này. Đổi `WarehouseId` là sửa thường (không khoá, không mã quyền riêng), có dòng chú thích "Kho mới chỉ áp dụng cho giao dịch phát sinh sau khi lưu"; giao dịch đã ghi giữ kho đã chép. | BR-M02-152, BR-M02-166, DC-05 |
| R-02-10-32 | `ValidFrom` ("Có hiệu lực từ ngày") và `ValidTo` ("Có hiệu lực đến ngày"): kiểu ngày, không bắt buộc, chỉ hiện và nhập được ở dịch vụ `IsDiscountTrans` true; dịch vụ khác lưu hai cột trống bất kể giá trị gửi lên. Cả hai ngày tính cả ngày đó; chỉ nhập một ngày thì phía kia không giới hạn; để trống cả hai là luôn có hiệu lực; cả hai có giá trị thì `ValidTo` không nhỏ hơn `ValidFrom`, nhỏ hơn thì từ chối "Ngày hết hiệu lực không được trước ngày bắt đầu hiệu lực" (giao diện và máy chủ). Sửa hai ô là sửa thường, không mã quyền riêng, không `AuditLog` riêng. | BR-M02-165, D93 |
| R-02-10-33 | Nhãn "Chưa hiệu lực" (`ValidFrom` lớn hơn ngày hệ thống) và "Hết hiệu lực" (`ValidTo` nhỏ hơn ngày hệ thống) chỉ để người dùng nhìn, không đổi `Status`. MOD-02 chỉ lưu và công bố hai cột qua VW-07; việc chặn ghi giao dịch với mã hết hiệu lực là của MOD-08 (GATE-09); MOD-02 KHÔNG chặn ghi giao dịch và KHÔNG sửa giao dịch đã ghi. | BR-M02-165, GATE-09 |
| R-02-10-34 | Mỗi phương thức thanh toán là một dịch vụ riêng thuộc một loại `Nature` 1; KHÔNG có dịch vụ thanh toán hỗn hợp. Cần phân biệt tiền mặt cho Đặt cọc và Hoàn tiền thì tạo dịch vụ riêng cho từng phương thức và đặt `IsCash` ở từng dịch vụ. | BR-M02-071 |
| R-02-10-35 | `Status` mặc định true khi thêm. Dịch vụ Ngừng sử dụng bị ẩn khỏi danh sách chọn khi tạo mới ở mọi chức năng và module khác, vẫn hiện đúng ở dữ liệu lịch sử. Ngừng sử dụng khi DC-12 đếm lớn hơn 0 (dịch vụ đã có giao dịch hoặc phiếu thu đối tác) được phép kèm cảnh báo nêu số lượng theo từng bảng, chỉ lưu khi người dùng xác nhận. | BR-M02-009, BR-M02-010, BR-M02-070 |
| R-02-10-36 | Dịch vụ đang được gán ở `HotelServiceBinding` KHÔNG ĐƯỢC Ngừng sử dụng hay xoá: báo "Dịch vụ đang được gán cho cấu hình [BindingCode]; hãy bỏ gán trước". Quy tắc chặt hơn mức tối thiểu của DC-12 và được DC-12 cho phép. | BR-M02-070, DC-12, CF-01 |
| R-02-10-37 | Xoá: đếm tham chiếu (DC-12) trước; đếm lớn hơn 0 thì chặn "Không thể xoá vì đã có N bản ghi khác sử dụng" và chỉ cho Ngừng sử dụng; đếm bằng 0 thì hiện hộp thoại xác nhận rồi xoá thật. Hàm đếm không tính dòng `ProductsService`, nên dịch vụ chỉ còn liên kết sản phẩm vẫn xoá được; xoá thật thì các dòng `ProductsService` của dịch vụ bị xoá cùng. | BR-M02-070, BR-M02-010, BR-M02-011 |
| R-02-10-38 | Bốn cột kiểm toán: `CreatedDate`, `CreatedUser` tự điền khi tạo (người đang đăng nhập); `UpdatedDate`, `UpdatedUser` để trống tới lần sửa đầu tiên rồi tự điền ở mỗi lần sửa; người dùng không nhập. `CreatedUser` luôn có giá trị (dữ liệu nạp ghi 0). | BR-M02-013, A-59 |
| R-02-10-39 | Mỗi thao tác thêm, sửa, xoá, đổi giá sinh nhật ký thao tác do lõi ghi cùng giao dịch với bản ghi. | BR-M02-004, Q-08 CO-7 |
| R-02-10-40 | Danh sách phân trang, tìm, lọc Trạng thái, sắp xếp và đếm tổng ở máy chủ: mặc định 50 dòng, tối đa 100 dòng mỗi trang [AI đề xuất, theo BR-M01-040]; thứ tự mặc định `Code` tăng dần. | LF-M02-01, OQ-M02-022, [AI đề xuất] |
| R-02-10-41 | Không có dịch vụ khởi tạo: quản trị viên tự tạo dịch vụ theo cấu hình ban đầu (tiền phòng, Tiền mặt, Chuyển khoản, Đặt cọc, Hoàn tiền, tuỳ chọn Ghi công nợ đối tác). Dịch vụ thanh toán không nhập giá và đơn vị tính. | LF-M02-05 bước 5, BR-M02-145, BR-M02-154 |
| R-02-10-42 | Mã (`Code`) KHÔNG đổi được sau khi tạo (dev 2026-12-09 «các danh mục cần toàn vẹn dữ liệu, không sửa xoá vô tội vạ dẫn đến mất số liệu báo cáo»): máy chủ TỪ CHỐI lệnh Sửa mang `Code` khác mã đang lưu (so sau khi bỏ khoảng trắng đầu và cuối, phân biệt hoa thường) bằng "Mã không đổi được sau khi tạo" dưới ô `Code`, không ghi gì; hộp Sửa khoá ô Mã (biểu tượng khoá). Tạo nhầm mã thì Ngừng sử dụng, hoặc Xoá khi chưa có tham chiếu, rồi tạo bản ghi mới. | dev 2026-12-09, A-60 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất]. Thông điệp theo SRS.

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Trường bắt buộc trống (`Code`, `Name`, `UnitId`, `Price`, `TaxRate`, `ServiceCharge`, `IsNET`, `BillType`, `IsCash` khi thêm) | REQUIRED | "[Tên trường] không được để trống" dưới trường; riêng `IsCash`: "Chọn Có hoặc Không cho ô Vào tiền mặt của ca"; không ghi |
| Vượt độ dài | LENGTH | "Mã tối đa 50 ký tự" / "Tên tối đa 200 ký tự", không ghi |
| Trùng `Code` hoặc `Name` | DUPLICATE | "Mã đã tồn tại" / "Tên đã tồn tại" dưới đúng trường, không ghi |
| `Price` lẻ, âm hoặc quá trần | PRICE_RANGE | "Giá phải là số nguyên đồng từ 0 đến 9,999,999,999,999", không ghi |
| `TaxRate` ngoài 0–100 (hoặc quá 2 chữ số thập phân) | TAX_RATE_INVALID | "Thuế suất phải từ 0 đến 100", không ghi |
| `ServiceCharge` ngoài 0 đến 100 hoặc quá 2 chữ số thập phân | SERVICE_CHARGE_RANGE | "Phí dịch vụ phải từ 0 đến 100" / "Phí dịch vụ tối đa 2 chữ số thập phân", không ghi |
| Lệnh mang `HotelId` khác, hoặc loại cha, kho, dịch vụ khác khách sạn | HOTEL_MISMATCH | Từ chối, không ghi |
| Sửa hoặc xoá bản ghi không còn | NOT_FOUND | "Dữ liệu không tồn tại" |
| Thêm dịch vụ dưới loại đang Ngừng sử dụng | PARENT_INACTIVE | "[Loại dịch vụ] [Code] đã ngừng sử dụng", không ghi |
| Bật lại dịch vụ khi loại cha đang Ngừng sử dụng | PARENT_INACTIVE_REENABLE | "Hãy dùng lại loại dịch vụ [Code] trước", không ghi |
| Bật lại dịch vụ khi kho xuất đang Ngừng sử dụng | WAREHOUSE_INACTIVE_REENABLE | "Hãy đổi kho xuất của dịch vụ trước", không ghi |
| Kho xuất khác khách sạn hoặc đã ngừng | WAREHOUSE_INVALID | "Kho không thuộc khách sạn này hoặc đã ngừng sử dụng", không ghi |
| `IsCash` true ở dịch vụ công nợ | CASH_NOT_ALLOWED | "Dịch vụ công nợ không dùng cờ tiền mặt", không ghi |
| Đổi `IsCash` khi đã có tham chiếu | KEY_ATTRIBUTE_LOCKED | "Không thể đổi vì đã có N bản ghi khác sử dụng", không ghi |
| Đổi `BillType` 1 sang 0 khi còn sản phẩm liên kết | BILL_TYPE_LOCKED | "Không thể đổi vì còn N sản phẩm liên kết; hãy gỡ liên kết ở sản phẩm trước", không ghi |
| Bật `IsDiscountTrans` khi `BillType` 1 hoặc đang gán cấu hình; đổi `BillType` sang 1 khi đã là giảm giá | DISCOUNT_CONFLICT | "Dịch vụ gắn sản phẩm không thể là giao dịch giảm giá" / "Dịch vụ đang được gán cho cấu hình [BindingCode] nên không thể là giao dịch giảm giá" / "Dịch vụ giảm giá không thể gắn sản phẩm", không ghi |
| `ValidTo` nhỏ hơn `ValidFrom` | VALID_RANGE | "Ngày hết hiệu lực không được trước ngày bắt đầu hiệu lực", không ghi |
| Đổi `IsNET` sang false khi đang gán `CANCEL_FEE` hoặc `COMPENSATION` | BOUND_KEEP_ISNET | "Dịch vụ đang được gán cho cấu hình [BindingCode] nên phải giữ IsNET bật", không ghi |
| Ngừng sử dụng hoặc xoá dịch vụ đang được gán cấu hình | BOUND_TO_CONFIG | "Dịch vụ đang được gán cho cấu hình [BindingCode]; hãy bỏ gán trước", không ghi |
| Xoá khi còn tham chiếu | IN_USE | "Không thể xoá vì đã có N bản ghi khác sử dụng"; chỉ cho Ngừng sử dụng kèm cảnh báo |
| Sửa mang `Code` khác mã đang lưu | CODE_IMMUTABLE | "Mã không đổi được sau khi tạo" dưới ô `Code`, không ghi [dev 2026-12-09; luật mới] |

## Phạm vi dữ liệu & quyền
- Quản trị viên thấy và sửa mọi dịch vụ của khách sạn đang mở; không thấy dịch vụ của khách sạn khác (A-10). Giai đoạn 1 mọi người dùng vào được mọi khách sạn (D12).
- Quyền theo `Controller/Action` ở SSO (A-09). Mã truy vết SRS (không dùng làm tên quyền): M02-F10-VIEW, -ADD, -EDIT, -DELETE; **M02-F10-EDIT_PRICING là hành động nhạy cảm** nên tách thành một action riêng ở SSO để cấp quyền riêng (luồng phẳng D12: vai trò quản trị có tất cả quyền).

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `Service` | SELECT | mọi cột của SRS công bố qua VW-07 (`Id`, `ServiceTypeId`, `Code`, `Name`, `UnitId`, `Price`, `TaxRate`, `ServiceCharge`, `IsNET`, `BillType`, `IsAllowEditPrice`, `IsDiscountTrans`, `IsCash`, `RequirePaymentRef`, `WarehouseId`, `ValidFrom`, `ValidTo`, `Status`), `CreatedDate`, `UpdatedDate` (lọc theo `HotelId` và `ServiceTypeId`) |
| `Service` | INSERT | `HotelId`, `ServiceTypeId`, `Code`, `Name`, `UnitId`, `Price`, `TaxRate`, `ServiceCharge`, `IsNET`, `BillType`, `IsAllowEditPrice`, `IsDiscountTrans`, `IsCash`, `RequirePaymentRef`, `WarehouseId`, `ValidFrom`, `ValidTo`, `Status`, `CreatedDate`, `CreatedUser` |
| `Service` | UPDATE | `Code`, `Name`, `UnitId`, `BillType`, `IsAllowEditPrice`, `IsDiscountTrans`, `IsCash`, `RequirePaymentRef`, `WarehouseId`, `ValidFrom`, `ValidTo`, `Status`, `UpdatedDate`, `UpdatedUser` (`Price`, `TaxRate`, `ServiceCharge`, `IsNET` chỉ ở luồng Đổi giá, thuế, phí) |
| `Service` | DELETE | một dòng theo `Id`, chỉ khi không còn tham chiếu và không đang gán cấu hình |
| `ServiceType` | SELECT | `Id`, `Code`, `Name`, `Nature`, `RequireRoom`, `PaymentKind`, `Status` — loại cha quyết định trường hiện và điều kiện thêm |
| `Unit` | SELECT | `Id`, `HotelId`, `Name`, `Status` — danh sách chọn đơn vị đang Sử dụng của khách sạn đang mở và kiểm cùng khách sạn |
| `Warehouse` | SELECT | `Id`, `HotelId`, `Code`, `Name`, `IsActive` — danh sách chọn kho xuất; kiểm kho cùng khách sạn và đang Sử dụng |
| `Hotel` | SELECT | `DefaultTaxRate`, `DefaultServiceCharge` — điền sẵn khi thêm dịch vụ Revenue |
| `TaxAndServiceCharge` | SELECT | `Type`, `Percentage`, `Status` — chọn nhanh và cảnh báo mềm thuế suất chưa có trong danh sách mức |
| `HotelServiceBinding` | SELECT | `BindingCode`, `ServiceId` — kiểm dịch vụ đang gán cấu hình (chặn ngừng, xoá, bật `IsDiscountTrans`, đổi `BillType`, đổi `IsNET`) |
| `ProductsService` | SELECT COUNT | `ServiceId` — đếm sản phẩm liên kết (khoá `BillType`, nhãn "Chưa gắn sản phẩm") |
| `ProductsService` | DELETE | các dòng của dịch vụ bị xoá thật, cùng giao dịch |
| `adm.Log` (lõi; bảng của lõi nên không khai ở front matter, A-67) | INSERT | một dòng cho mỗi trường đổi ở `M02-F10-EDIT_PRICING` (`Price`, `TaxRate`, `ServiceCharge`, `IsNET`) và mỗi lần đổi `IsAllowEditPrice`, `IsDiscountTrans`: "trường: cũ → mới" ở `Action`, `ObjectType` / `ObjectId` là chức năng / bản ghi, `DepartmentId` là khách sạn |
| `Transaction` (MOD-08) | SELECT COUNT (qua DC-12) | `ServiceId` — bảng đã có ở `sql-table/` (A-70); cột tham chiếu tới `Service` mà DC-12 đếm qua danh sách tham chiếu logic do nền tảng đăng ký (A-60: không có khoá ngoại vật lý) |
| `PartnerReceipt` (MOD-08) | SELECT COUNT (qua DC-12) | `ServiceId` — dịch vụ Payment (`PaymentKind` 0, không tiền mặt) của phiếu thu đối tác; cột tham chiếu tới `Service` mà DC-12 đếm, nên dịch vụ Payment đã có phiếu thu chịu khoá `IsCash` (R-02-10-26) |
| `TimeSystem` (MOD-11) | SELECT | `Date` — ngày hệ thống cho nhãn "Chưa hiệu lực" / "Hết hiệu lực" (bảng đã có ở `sql-table/`, A-68) |

## Giao diện
[dev duyệt 2026-11-21] (Q-56, theo mặc định: chấp nhận điểm chung C1–C5 và các điểm đề xuất của từng bảng) Căn cứ: loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`list`, `form-dialog`, `confirm`, `multi-tab-dialog` trong `fe-ui-catalog.yaml`; `ux/kinds/list.md`, `form-dialog.md`, `confirm.md`, `multi-tab-dialog.md`); cột và ô lấy từ bảng Trường dữ liệu của SRS (`04_F10_dich-vu`). **SRS không có mockup** nhưng có mô tả bố cục (khung phải của tab 2, cột, nút, nhãn trên dòng), nên phần còn lại là thiết kế mới của AI (D10).

**Dev chốt 2026-11-22 (ghi đè các điểm tương ứng ở bảng «Điểm cần dev quyết» dưới):** (1) **UI-02-10-1:** KHÔNG làm khung phải trong tab của hộp khách sạn (hộp khách sạn không còn tab): Dịch vụ là **MÀN RIÊNG route `service`** trong menu «Cấu hình khách sạn» (cùng cách Zone / RoomType / ServiceType), MỘT lưới Dịch vụ của khách sạn, cột «Loại dịch vụ» có ô lọc ở tiêu đề cột; M2 có ô «Loại dịch vụ» (chọn khi thêm, KHOÁ khi sửa) và bố cục đổi theo Bản chất của loại; không cần ngoại lệ `SPLIT-OK`. (2) **UI-02-10-8:** CÓ Xuất Excel + Nhập Excel (bộ list chuẩn đầy đủ; dev: «buộc phải có nhập xuất excel»). (3) **Hàng loạt:** CÓ ô chọn dòng + Đặt Sử dụng / Ngừng sử dụng / Xoá hàng loạt + **Đổi thuế suất hàng loạt** + **Đổi phí dịch vụ hàng loạt** (nhập MỘT giá trị áp cho mọi dòng đã chọn; quyền RIÊNG như «Đổi giá, thuế, phí»; chỉ dịch vụ Revenue — dòng Payment bị bỏ qua kèm lý do; một hộp xác nhận nêu số dòng và giá trị cũ → mới). (4) **UI-02-10-4 / R-02-10-10:** Thuế suất và Phí dịch vụ nhập tự do + chọn từ danh mục (lấy giá trị); bỏ nút M9. (5) Hộp M2 thuộc loại PHỨC TẠP (Revenue 14 ô, 3 nhóm, ô phụ thuộc) — thiết kế UI/UX HOÃN (nợ `ui-debt.md`), dùng `ux/kinds` cơ bản.

**Dev 2026-12-09 «ưu tiên dễ nhập, dễ sử dụng» (ghi đè M2 / M4, UI-02-10-3 và phần «ô chọn» của UI-02-10-4 bên dưới về cỡ hộp, control, vị trí ô; không đổi quy tắc `R-…`):** (1) Hộp Thêm / Sửa là `dialog-lg` cho cả hai bản chất. Ô hay nhập đứng đầu, đúng thứ tự gõ: Loại · Mã · Tên · Đơn vị · Giá · Thuế suất · Phí. Ô ít dùng gom ở nhóm «Tuỳ chọn khác»: Giá đã gồm thuế phí · Cho sửa giá · Cách ghi bill · Kho xuất · Giao dịch Discount + hai ngày · Sử dụng. (2) «Cách ghi bill» (Một dòng theo dịch vụ / Theo từng sản phẩm) và «Vào tiền mặt của ca» (Có / Không, vẫn KHÔNG chọn sẵn) là nút chọn tròn; «Giá đã gồm thuế phí» giữ công tắc. Không dùng nhóm nút liền khối (dev xem màn thật: «không đẹp»). (3) Hộp Thêm / Sửa KHÔNG còn ô «Chọn từ danh mục» thuế / phí (mức mặc định điền sẵn, gõ đè được; cảnh báo R-02-10-13 giữ nguyên). Hộp Đổi giá vẫn còn hai ô đó, đặt bên cạnh ô số. (4) «Lưu và thêm mới» giữ Loại dịch vụ và Đơn vị tính. (5) **Mã chỉ nhập khi thêm:** hộp Sửa khoá ô Mã (icon ổ khoá); gõ sai mã thì xoá khi chưa dùng rồi tạo lại. Đây là khoá ở GIAO DIỆN: máy chủ vẫn nhận `Code` ở lệnh Sửa (cột UPDATE ở trên giữ nguyên).

**Màn và luồng.** Chức năng là khung phải của tab 2 "Mã giao dịch - Dịch vụ" trong hộp thoại cấu hình khách sạn (`multi-tab-dialog`, `dialog-fullscreen`, do F-02-01 dựng), cạnh khung trái Loại dịch vụ (F-02-09). M1 Khung phải Dịch vụ của loại đang chọn (lưới danh sách nhúng trong tab) → bấm **Thêm dịch vụ**, hoặc bấm đúp / nút Sửa trên dòng → M2 Hộp thoại thêm / sửa dịch vụ (`form-dialog`, dùng chung cho thêm và sửa; cỡ `dialog-xl` cho loại Revenue, `dialog-md` cho loại Payment) → bấm **Xoá** trong M2 → M3 Xác nhận xoá (`confirm`, `dialog-sm`); nút **Đổi giá, thuế, phí** trên dòng Revenue → M4 Hộp thoại đổi giá (`form-dialog`, `dialog-md`) → Lưu → M5 Xác nhận đổi giá (`confirm`, `dialog-md`, nút Xác nhận / Huỷ); đổi công tắc Trạng thái từ bật sang tắt khi còn tham chiếu → M6 Cảnh báo ngừng sử dụng (`confirm`, `dialog-md`); Lưu với thuế suất chưa có trong danh sách mức → M7 Xác nhận thuế suất (`confirm`, `dialog-md`); Lưu dịch vụ Đặt cọc hoặc Hoàn tiền với "Vào tiền mặt" Không → M8 Xác nhận không tiền mặt (`confirm`, `dialog-md`, nút Xác nhận / Quay lại); nút **Mức thuế phí** → M9 Hộp thoại mức thuế phí của F-02-13 (cũng mở được từ M2 và M4 ở chế độ chọn nhanh vào ô thuế hoặc phí). Nút **Lịch sử** ở thanh công cụ khung mở nhật ký thao tác của lõi. Không có màn xem riêng (danh mục, D11). Hai khung trái / phải là điểm khung chưa có tiền lệ sống (xem UI-02-10-1); lưới CRUD nhúng trong tab dùng khuôn `child-grid` (chưa có mẫu biên dịch sống, chưa kiểm bằng gate).

**M1 — Khung phải Dịch vụ.** Đầu khung (thanh công cụ trong tab, nút cỡ `sm`): tiêu đề "Dịch vụ", dòng phụ nêu loại đang chọn (tên loại + pill Bản chất, ví dụ "Phòng · Doanh thu"); nút `Thêm dịch vụ` (chính; khoá kèm tooltip khi loại đang Ngừng sử dụng), `Mức thuế phí` (luôn hiện kể cả khi chưa chọn loại), `Lịch sử`. Hàng chip trạng thái: *Tất cả · Sử dụng · Ngừng sử dụng* (kèm số đếm). Lưới (≤ 8 cột hiện mặc định), bộ cột đổi theo `Nature` của loại đang chọn: **Revenue** STT · Mã · Tên · Đơn vị · Giá · Thuế (%) · Phí dịch vụ (%) · Trạng thái (cấu hình cột cho thêm Giá đã gồm thuế phí, Cách ghi bill, Cho sửa giá, Giao dịch Discount, Kho xuất, Có hiệu lực từ / đến); **Payment** STT · Mã · Tên · Vào tiền mặt · Bắt buộc mã tham chiếu · Trạng thái. Nhãn "Giao dịch Discount", "Chưa hiệu lực", "Hết hiệu lực", "Chưa gắn sản phẩm" là pill nhỏ cạnh Tên (xám, riêng nhãn cảnh báo dùng màu cảnh báo). Hàng tìm ở tiêu đề cột (Mã, Tên, Đơn vị; Trạng thái); sắp xếp mặc định `Code` tăng dần; phân trang 50 dòng (tối đa 100). Tác vụ dòng: `Sửa` (nút icon, bấm đúp cũng mở), `Đổi giá, thuế, phí` (nút icon, chỉ dịch vụ Revenue, ẩn nếu người dùng không có quyền riêng), menu ⋮ nếu thêm tác vụ. Chưa chọn loại: khung hiện "Chọn một loại dịch vụ ở khung bên trái"; loại đang Ngừng sử dụng: dải `g-note` cảnh báo "Loại dịch vụ đã ngừng sử dụng: không thêm được dịch vụ mới và không bật lại được dịch vụ cũ". Rỗng chưa có dữ liệu: "Loại này chưa có dịch vụ" + nút "Thêm dịch vụ"; rỗng do lọc: câu riêng + "Xóa bộ lọc"; lỗi tải: "Thử lại".

**M2 — Hộp thoại thêm / sửa dịch vụ.** Dải tóm tắt đầu thân hộp: "Loại dịch vụ: [tên] ([Bản chất], [Loại thanh toán nếu có])" chỉ đọc (loại không đổi khi sửa). *Loại Revenue (`dialog-xl`, ba nhóm có tiêu đề):* nhóm "Thông tin chính" — Mã* (chữ, ≤ 50), Tên* (chữ, ≤ 200), Đơn vị tính* (ô chọn, đơn vị đang Sử dụng), Trạng thái (công tắc, bật sẵn); nhóm "Giá, thuế, phí" — Giá niêm yết* (số nguyên đồng; khi bật Giao dịch Discount thì ô về 0 và khoá), Thuế suất* (ô chọn 0% · 5% · 8% · 10%, điền sẵn mặc định khách sạn), Phí dịch vụ (%)* (ô số, ≤ 2 chữ số thập phân, điền sẵn mặc định khách sạn; nút nhỏ "Chọn mức" mở M9), Giá đã gồm thuế phí (công tắc, bật sẵn; ghi chú "Bật: giá nhập đã gồm thuế và phí"); nhóm "Cách ghi giao dịch" — Cách ghi bill* (ô chọn hai giá trị: Một dòng theo dịch vụ / Theo từng sản phẩm; khoá khi bật Giao dịch Discount), Cho sửa giá khi ghi giao dịch (công tắc), Giao dịch Discount (công tắc; ghi chú "Dịch vụ giảm giá toàn đơn; số tiền nhập lúc ghi"), Kho xuất khi bán (ô chọn "Mặc định: Kho chính" và các kho đang Sử dụng; chỉ hiện khi Theo từng sản phẩm; ghi chú nổi "Kho mới chỉ áp dụng cho giao dịch phát sinh sau khi lưu"), Có hiệu lực từ ngày / đến ngày (hai ô ngày cùng một hàng; chỉ hiện khi bật Giao dịch Discount). Khi sửa, nhóm "Giá, thuế, phí" hiện chỉ đọc kèm ghi chú "Muốn đổi, dùng nút Đổi giá, thuế, phí ở dòng dịch vụ". *Loại Payment (`dialog-md`, một lưới):* Mã*, Tên*, Trạng thái (công tắc), Vào tiền mặt của ca* (ô chọn Có / Không, KHÔNG chọn sẵn; ẩn ở loại Ghi công nợ), Bắt buộc mã tham chiếu thanh toán (công tắc; chỉ hiện khi Vào tiền mặt là Không, hoặc ngay từ đầu ở loại Ghi công nợ; bật sẵn). Nút: `Lưu` (chính; khoá khi form chưa hợp lệ hoặc đang xử lý), `Đóng` (luôn hiện), `Xoá` (chỉ khi sửa; khoá khi đang xử lý), biểu tượng hợp lệ. Lỗi hiện dưới đúng ô; ô khoá do điều kiện chéo hiện lý do ở ghi chú dưới ô.

**M4 — Hộp thoại Đổi giá, thuế, phí (`dialog-md`).** Tên dịch vụ và loại ở đầu hộp; bốn ô: Giá niêm yết*, Thuế suất*, Phí dịch vụ (%)*, Giá đã gồm thuế phí; ghi chú nổi "Giá, thuế, phí mới chỉ áp dụng cho giao dịch phát sinh sau khi lưu"; không điền sẵn mức mặc định. Nút `Lưu thay đổi` (chính; khoá khi chưa hợp lệ hoặc chưa đổi giá trị nào) → M5 hiện giá trị cũ → mới từng trường, nút `Xác nhận` / `Huỷ`; `Đóng`.

**Hình phác (M1 / M2).**
```
 M1  Dịch vụ — Phòng · Doanh thu      [Thêm dịch vụ] [Mức thuế phí] [Lịch sử]     Tất cả | Sử dụng | Ngừng
 STT Mã       Tên                          Đơn vị  Giá       Thuế  Phí DV  Trạng thái   [Sửa] [Đổi giá]
  1  TP_NGAY  Tiền phòng theo ngày         Đêm     500.000   10%   5%      Sử dụng
  2  GIAMGIA  Giảm giá toàn đơn  (Giao dịch Discount) (Chưa hiệu lực)
                                           Phần    0         10%   5%      Sử dụng

 M2 (xl, Revenue)  Thêm dịch vụ — Loại: Phòng (Doanh thu)
  -- Thông tin chính --     Mã* [ TP_NGAY ]  Tên* [ Tiền phòng theo ngày ]  Đơn vị* [ Đêm v ]  Trạng thái (●)
  -- Giá, thuế, phí --      Giá* [ 500000 ]  Thuế suất* [ 10% v ]  Phí DV (%)* [ 5 ] [Chọn mức]  Giá đã gồm thuế phí (●)
  -- Cách ghi giao dịch --  Cách ghi bill* [ Một dòng theo dịch vụ v ]  Cho sửa giá ( )  Giao dịch Discount ( )
                            Kho xuất [ Mặc định: Kho chính v ] (chỉ khi Theo từng sản phẩm)
                            Hiệu lực từ [ dd/mm/yyyy ] đến [ dd/mm/yyyy ] (chỉ khi Giao dịch Discount)
  [Xoá]                                                                       [Đóng] [Lưu]

 M2 (md, Payment — Đặt cọc)  Mã* [ COC_CK ]  Tên* [ Đặt cọc chuyển khoản ]  Trạng thái (●)
                             Vào tiền mặt của ca*  ( ) Có  ( ) Không        Bắt buộc mã tham chiếu thanh toán (●)
```

**Điểm cần dev quyết** (dev đã duyệt cả bảng theo mặc định 2026-11-21, Q-56; điểm chung C1–C5 ở `decisions.md`)
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-02-10-1 | Hai khung trái (loại) / phải (dịch vụ) đúng SRS, khai ngoại lệ `SPLIT-OK` và ghi quyết định ở `decisions.md` của module (cùng điểm UI-02-09-1) | Một lưới dịch vụ cả khách sạn có cột "Loại dịch vụ" lọc ở tiêu đề cột: không cần ngoại lệ nhưng lệch SRS và form thêm phải có ô chọn loại |
| UI-02-10-2 | Bộ cột đổi theo `Nature` của loại đang chọn (Revenue 8 cột, Payment 6 cột); vì dịch vụ Payment không có cột Đơn vị và Giá nên chữ "-" của BR-M02-154 không còn dùng | Một bộ cột cố định như SRS và hiện "-" ở ô không áp dụng: nhiều cột trống ở loại Payment, cột quan trọng (Vào tiền mặt) bị ẩn mặc định |
| UI-02-10-3 | Hộp thoại thêm / sửa đổi cỡ theo `Nature`: `dialog-xl` ba nhóm cho Revenue, `dialog-md` cho Payment | Một cỡ `dialog-lg` cho cả hai: hộp Payment thưa, hộp Revenue phải cuộn |
| UI-02-10-4 | **[dev chốt 2026-11-22]** Thuế suất và Phí dịch vụ đều là ô SỐ nhập tự do (≤ 2 chữ số thập phân), kèm ô «Chọn từ danh mục» lấy GIÁ TRỊ (KHÔNG lưu Id) từ danh mục mức thuế / mức phí của khách sạn (`TaxAndServiceCharge` đang Sử dụng, `Type` Tax / ServiceCharge) rồi điền vào ô; BỎ nút «Mức thuế phí» và «Chọn mức» (hộp quản lý mức thuộc F-02-13, ngoài module #15) — (bản cũ: Thuế suất là ô chọn bốn giá trị 0 · 5 · 8 · 10; Phí dịch vụ kèm nút «Chọn mức» mở hộp mức thuế phí) | Cả hai là ô số tự do + chọn nhanh như chữ của SRS ("nhập hoặc chọn nhanh"): người dùng gõ sai thuế suất mới thấy lỗi lúc Lưu |
| UI-02-10-5 | Giá, thuế, phí, `IsNET` chỉ đọc ở hộp sửa; đổi bằng nút Đổi giá, thuế, phí ở dòng (đúng BR-M02-066); hộp M5 xác nhận không có ô lý do | Thêm nút "Đổi giá, thuế, phí" ngay trong hộp sửa; hoặc M5 có ô ghi chú tuỳ chọn (SRS chỉ nói không bắt buộc lý do) |
| UI-02-10-6 | Hai hộp xác nhận mềm khi Lưu (thuế suất chưa có trong mức, rồi Đặt cọc / Hoàn tiền không tiền mặt) hiện lần lượt, mỗi hộp một câu; hộp nào bị từ chối thì dừng và không ghi | Gộp hai cảnh báo vào một hộp liệt kê từng điều |
| UI-02-10-7 | Nhãn trên dòng (Giao dịch Discount, Chưa hiệu lực, Hết hiệu lực, Chưa gắn sản phẩm) là pill nhỏ cạnh Tên | Một cột "Lưu ý" riêng: thêm cột vào bộ cột mặc định (vượt 8 cột ở Revenue) |
| UI-02-10-8 | Tìm ở **tiêu đề cột** (Mã, Tên, Đơn vị) thay "ô tìm nhanh" của SRS; không có Xuất / Nhập Excel (điểm chung C1, C3) | Thêm ô "Tìm nhanh" chung (trái luật L4 của khung FE, cần ngoại lệ có tên) hoặc `Xuất Excel` theo chuẩn list (R83): thêm endpoint `Export` |

## Còn mở
- Giao diện: dev đã duyệt theo mặc định ngày 2026-11-21 (A-67); tám điểm UI-02-10-1 đến -8 ở trên.
- **OQ-M02-005** (SRS) — đơn vị và độ chính xác của `TaxRate` / `ServiceCharge` (kế toán thuế chưa xác nhận). Đang dùng: phần trăm, nhập tối đa 2 chữ số thập phân; từ D92 thuế suất chỉ nhận 0, 5, 8, 10 nên phần thập phân chỉ còn áp cho phí dịch vụ — **từ 2026-11-22 (dev) `Service.TaxRate` tự do 0–100, 2 chữ số thập phân**; ánh xạ hoá đơn điện tử (MOD-09) cho mức lạ là việc của MOD-09.
- **OQ-M02-017** (SRS) — `IsNET` có thuộc nhóm "đổi giá, thuế, phí" cần mã quyền riêng và `AuditLog` không. Đang dùng: Có, `IsNET` đi cùng `M02-F10-EDIT_PRICING`.
- **OQ-M02-042** (SRS) — ba điều của dịch vụ giảm giá: khoá `IsDiscountTrans` khi đã có giao dịch, khoá `IsAllowEditPrice`, loại cha riêng. Đang dùng: không khoá cờ, không khoá `IsAllowEditPrice` (chỉ không có tác dụng), không thêm loại cha riêng.
- ✔ **OQ-M02-044** (SRS) — mặc định `RequirePaymentRef`: **đóng 2026-12-09**, dev chốt «không ép mã tham chiếu» ⇒ false cho mọi dịch vụ thanh toán mới.
- **OQ-M02-045** (SRS) — có ghi `AuditLog` mỗi lần đổi `RequirePaymentRef` không. Đang dùng: không, chỉ có nhật ký của lõi.
- Vì còn năm câu OQ trên nên `trang_thai: de-xuat`.
- Nơi lưu nhật ký đổi giá trị từng trường — **đã chốt 2026-11-21 (A-67)**: dùng `adm.Log` của lõi, mỗi trường đổi một dòng, `DepartmentId` là khách sạn; không thêm bảng, không sửa lõi. Chưa có OQ nào của SRS liên quan; nếu sau này cần lọc nhật ký theo khách sạn nhanh hơn thì xét lại (thêm cột `HotelId` ở lõi hoặc bảng riêng).
- Ghi chú: SRS (`08_diem-mo`) còn ghi OQ-M02-022 (thứ tự sắp xếp mặc định) ở trạng thái mở; tệp dùng mặc định của SRS (`Code` tăng dần).
- Đã sửa theo soát chéo 2026-11-21 (A-81, mặc định ◐ của AI): DC-12 đếm thêm `PartnerReceipt.ServiceId` (R-02-10-26, R-02-10-35) và bảng đó khai ở `tables:` là chỉ đọc; R-02-10-22 ghi rõ nhật ký `adm.Log` khi đổi `IsDiscountTrans` (A-67); nhãn bộ lọc "Ngừng sử dụng".
