---
id: F-02-12
name: Gán dịch vụ cấu hình
module: HotelConfig
module_no: 2
actor: QUAN_TRI — Quản trị viên
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §4, doc/modules/MOD-02_cau-hinh-khach-san/04_F12_gan-dich-vu-cau-hinh.md, A-10, A-59, A-60, A-62, A-65, OQ-M02-006]
tables:
  - sql-table/HotelServiceBinding.sql | doc-ghi
  - sql-table/Service.sql | chi-doc
  - sql-table/ServiceType.sql | chi-doc
enums: [EBindingCode, EServiceNature, EBillType]
open: []
---

# F-02-12 — Gán dịch vụ cấu hình

## Mục tiêu
Chọn dịch vụ đại diện cho các việc hệ thống phải tự ghi tiền: tiền phòng theo ngày (`ROOM_DAY`), tiền phòng theo giờ (`ROOM_HOUR`), phụ phí đến sớm (`EAL_IN`), phụ phí về muộn (`EAL_OUT`), phí huỷ phòng (`CANCEL_FEE`), đền bù cho khách (`COMPENSATION`). Thay bốn cột `*ServiceId` cũ của `Hotel` bằng bảng `HotelServiceBinding` để thêm cấu hình mới bằng dữ liệu.

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO và có vai trò Quản trị viên (quyền theo `Controller/Action` ở SSO, A-09; luồng phẳng D12: vai trò quản trị có tất cả quyền).
- Khách sạn đang mở đã có `Id`; client gửi `HotelId` trong mỗi request (A-10). Chức năng nằm ở tab 1 "Thông tin chung" của hộp thoại cấu hình khách sạn, mục Gán dịch vụ cấu hình.
- Khách sạn đã có ít nhất một dịch vụ `Nature` Revenue đang Sử dụng, thuộc loại có `RequireRoom` true (F-02-10); chưa có thì không có dịch vụ nào để chọn.
- Việc gán KHÔNG bắt buộc đủ sáu mã (xem R-02-12-11).

## Luồng chính
**Xem** (M02-F12-VIEW)
1. Người dùng mở tab 1 của khách sạn đang mở: mục Gán dịch vụ cấu hình hiện bảng sáu dòng cố định theo `BindingCode`. Mỗi dòng nêu mã, ý nghĩa, dịch vụ đã gán (tên, `Price`, `TaxRate`, `ServiceCharge`) hoặc "Chưa gán" kèm hậu quả khi thiếu; dòng `COMPENSATION` ghi chú chỉ dùng ở chế độ `Normal`. Không có ô tìm, không phân trang.
2. Dòng `ROOM_DAY` đánh dấu là mã duy nhất mà kiểm tra sẵn sàng khách sạn (F-02-14) coi là bắt buộc.

**Gán** (M02-F12-ADD)
1. Người dùng bấm Gán trên dòng chưa gán: hộp thoại chọn dịch vụ mở với danh sách theo R-02-12-10.
2. Chọn một dịch vụ: hộp thoại hiện `TaxRate`, `ServiceCharge`, `IsNET` hiện tại của dịch vụ để xem trước (bắt buộc với `CANCEL_FEE`). Nút Lưu khoá khi chưa chọn dịch vụ hoặc đang xử lý.
3. Bấm Lưu: máy chủ kiểm khách sạn, loại dịch vụ, `Status`, `BillType`, `IsDiscountTrans`, `IsNET` (với `CANCEL_FEE`, `COMPENSATION`) và dịch vụ chưa gán cho mã khác; có lỗi thì hiện thông điệp, giữ hộp thoại, không ghi.
4. Hợp lệ: ghi dòng `HotelServiceBinding` kèm `HotelId`, điền `CreatedDate` / `CreatedUser`, lõi ghi nhật ký; đóng hộp thoại và nạp lại bảng sáu dòng.

**Đổi** (M02-F12-EDIT)
1. Người dùng bấm Đổi trên dòng đã gán: hộp thoại chọn dịch vụ mở với dịch vụ đang gán được chọn sẵn; danh sách vẫn hiện dịch vụ đang gán cho chính mã này.
2. Chọn dịch vụ khác, bấm Lưu: kiểm như khi gán; hợp lệ thì đổi `ServiceId` của dòng, giải phóng dịch vụ cũ trong cùng giao dịch, điền `UpdatedDate` / `UpdatedUser`, lõi ghi nhật ký, đóng hộp thoại, nạp lại bảng. Chọn lại chính dịch vụ đang gán thì không đổi gì.

**Bỏ gán** (M02-F12-DELETE)
1. Người dùng bấm Bỏ gán trên dòng đã gán: hộp thoại xác nhận nêu hậu quả của mã (R-02-12-12).
2. Xác nhận: xoá dòng `HotelServiceBinding`, lõi ghi nhật ký, nạp lại bảng; dòng trở về "Chưa gán". Từ chối thì không bỏ gán.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-02-12-1 | Mọi truy vấn và lệnh mang `HotelId` của khách sạn đang mở; máy chủ từ chối bản ghi của khách sạn khác (kể cả gọi thẳng API). Dịch vụ được gán phải cùng `HotelId` với dòng gán. | BR-M02-001, BR-M02-002, BR-M02-003, A-10 |
| R-02-12-2 | `BindingCode` là danh mục cố định, chỉ nhận một trong bảy mã `ROOM_DAY`, `ROOM_HOUR`, `EAL_IN`, `EAL_OUT`, `CANCEL_FEE`, `COMPENSATION`, `DEPOSIT` (**[THÊM 2026-12-03 theo dev]** `DEPOSIT` thêm cuối — R-02-12-20); mã mới chỉ thêm ở cuối, không đổi tên, không bỏ mã cũ. Mã ngoài danh mục bị máy chủ từ chối. | BR-M02-078, BR-M02-090, CR-02, CR-03 |
| R-02-12-3 | Mỗi cặp (`HotelId`, `BindingCode`) có tối đa một dòng và mỗi cặp (`HotelId`, `ServiceId`) có tối đa một dòng. | BR-M02-078, BR-M02-147 |
| R-02-12-4 | Với sáu mã `ROOM_DAY`…`COMPENSATION` (KHÔNG áp cho `DEPOSIT` — xem R-02-12-20), dịch vụ được gán PHẢI cùng `HotelId`, thuộc loại dịch vụ có `Nature` 0 (Revenue) và `RequireRoom` true, và có `Status` true. Sai thì từ chối "Dịch vụ phải thuộc khách sạn này, thuộc loại dịch vụ Revenue và loại đó phải có yêu cầu gắn phòng", không ghi. | BR-M02-079, XF-01 bước 6, OQ-M02-004 (đã đóng) |
| R-02-12-5 | Dịch vụ gán cho cả sáu mã PHẢI có `BillType` 0 (Default); gán dịch vụ `BillType` 1 bị từ chối "Dịch vụ gắn sản phẩm không gán được cho cấu hình [BindingCode]", không ghi. | BR-M02-148, BR-M02-069 |
| R-02-12-6 | Dịch vụ `IsDiscountTrans` true KHÔNG gán được cho cả sáu mã: từ chối "Dịch vụ giảm giá toàn đơn không gán được cho cấu hình [BindingCode]", không ghi. | BR-M02-079, BR-M02-142 |
| R-02-12-7 | Dịch vụ gán cho `CANCEL_FEE` hoặc `COMPENSATION` PHẢI có `IsNET` true để số tiền nhập bằng `Total`; gán dịch vụ `IsNET` false bị từ chối "Dịch vụ gán cho CANCEL_FEE hoặc COMPENSATION phải bật IsNET để số tiền nhập bằng tổng tiền", không ghi. | BR-M02-089, DC-04 |
| R-02-12-8 | Một dịch vụ chỉ gán cho tối đa một mã của cùng khách sạn: gán dịch vụ đã gán cho mã khác bị từ chối "Dịch vụ đang được gán cho cấu hình [BindingCode]" (mã đang giữ dịch vụ), không ghi. Đổi gán một mã sang dịch vụ khác giải phóng dịch vụ cũ trong cùng giao dịch. | BR-M02-147, DC-05, INV-28 |
| R-02-12-9 | Máy chủ kiểm lại mọi điều kiện R-02-12-4 đến R-02-12-8 lúc lưu; danh sách chọn ở giao diện chỉ là gợi ý. | BR-M02-147, BR-M02-080 |
| R-02-12-10 | Danh sách chọn dịch vụ chỉ hiện dịch vụ thoả R-02-12-4, có `IsDiscountTrans` false, có `BillType` 0 và chưa gán cho mã khác của khách sạn (khi đổi gán một mã thì dịch vụ đang gán cho chính mã đó vẫn hiện); với `CANCEL_FEE` và `COMPENSATION` chỉ hiện thêm dịch vụ có `IsNET` true. Loại của dịch vụ đang được gán không đổi `RequireRoom` sang false được, nên điều kiện này luôn giữ sau khi gán. | BR-M02-080, BR-M02-058 |
| R-02-12-11 | Việc gán KHÔNG bắt buộc đủ sáu mã; riêng `ROOM_DAY` là điều kiện bắt buộc duy nhất của kiểm tra sẵn sàng (F-02-14). Mã nào chưa gán thì chỉ chặn biến thể hoặc luồng dùng đúng mã đó ở module khác và KHÔNG chặn mã khác. | BR-M02-081, CF-01, CR-07, D89 |
| R-02-12-12 | Bảng M02-F12-VIEW và hộp thoại bỏ gán nêu hậu quả khi thiếu từng mã: `ROOM_DAY` chặn tính tiền phòng theo ngày và Check-in phòng-đơn thuê ngày; `ROOM_HOUR` chặn tiền phòng theo giờ và Check-in phòng-đơn thuê giờ; `EAL_IN` chặn phụ phí đến sớm; `EAL_OUT` chặn phụ phí về muộn; `CANCEL_FEE` khoá ô Phí huỷ của hộp Huỷ hoặc NoShow và chỉ cho huỷ phòng-đơn khi mọi bill của Folio phòng-đơn bằng 0; `COMPENSATION` không ghi được đền bù (nút Ghi đền bù ở Folio và từ khiếu nại). Việc chặn thật do MOD-08, MOD-06, MOD-13 làm. **[THÊM 2026-12-03]** `DEPOSIT`: form Tạo đơn không chọn sẵn phương thức cọc (người dùng tự chọn trong danh sách dịch vụ đặt cọc — R-02-12-20). | BR-M02-081, GAP-13, GAP-14, GATE-02, D92 |
| R-02-12-13 | Thuế và phí của dịch vụ gán cho `CANCEL_FEE` do kế toán thuế cấu hình, hệ thống KHÔNG có giá trị mặc định: khi chọn dịch vụ cho `CANCEL_FEE`, hộp thoại hiện `TaxRate`, `ServiceCharge`, `IsNET` hiện tại để người gán xem trước khi Lưu; muốn đổi thì dùng `M02-F10-EDIT_PRICING`. Không chặn gán. | BR-M02-082, OQ-M02-006, GAP-17 |
| R-02-12-14 | Dịch vụ gán cho `COMPENSATION` chỉ dùng ở chế độ `Normal` của lệnh ghi giao dịch tiền (số lượng âm và lý do thuộc MOD-08, MOD-13), không dùng ở chế độ `Adjustment` và không chọn được ở màn ghi dịch vụ thường; MOD-02 chỉ lưu việc gán. | BR-M02-083, BR-M02-089, DC-09 |
| R-02-12-15 | Đổi hoặc bỏ gán chỉ có hiệu lực cho giao dịch phát sinh sau; giao dịch đã ghi giữ nguyên dịch vụ đã chốt và `BindingCode` đã chép (MOD-08 chép lúc ghi), không bị sửa. Vì mỗi dịch vụ gán tối đa một mã nên `BindingCode` tra từ dịch vụ ra đúng một mã. | BR-M02-084, BR-M02-090, INV-08, DC-05 |
| R-02-12-16 | Bỏ gán luôn hiện hộp thoại xác nhận nêu hậu quả của mã theo R-02-12-12; chỉ xoá dòng khi người dùng xác nhận. Dịch vụ đang được gán không xoá và không Ngừng sử dụng được (quy tắc ở F-02-10). | BR-M02-084, BR-M02-011, BR-M02-070 |
| R-02-12-17 | Bốn cột kiểm toán của `HotelServiceBinding`: `CreatedDate`, `CreatedUser` tự điền khi gán; `UpdatedDate`, `UpdatedUser` để trống tới lần đổi gán đầu tiên rồi tự điền ở mỗi lần đổi; người dùng không nhập. `CreatedUser` luôn có giá trị (dữ liệu nạp ghi 0). | BR-M02-013, OQ-M02-011 (đã đóng), A-59 |
| R-02-12-18 | Mỗi thao tác gán, đổi gán, bỏ gán sinh nhật ký thao tác do lõi ghi cùng giao dịch với bản ghi. | BR-M02-004, Q-08 CO-7 |
| R-02-12-19 | Bảng cố định bảy dòng (thứ tự = thứ tự danh mục, `DEPOSIT` cuối), không có ô tìm, không phân trang, không có cột `Status`; MOD-02 công bố `HotelId`, `BindingCode`, `ServiceId` qua VW-07 cho module khác. | LF-M02-01, 05_du-lieu, VW-07 |
| R-02-12-20 | **[THÊM 2026-12-03 theo dev]** Mã `DEPOSIT` (Đặt cọc) có luật dịch vụ hợp lệ RIÊNG, thay R-02-12-4 cho riêng mã này (sáu mã cũ KHÔNG đổi luật): dịch vụ PHẢI cùng `HotelId`, thuộc loại dịch vụ có `Nature` 1 (Payment) và `PaymentKind` 1 (Deposit), loại và dịch vụ đều `Status` true; sai thì từ chối "Dịch vụ phải thuộc khách sạn này, đang sử dụng và thuộc loại dịch vụ Payment có loại thanh toán Đặt cọc", không ghi. R-02-12-3, -5, -6, -8, -9, -15…18 vẫn áp; R-02-12-7 không áp. Danh sách chọn dịch vụ của mã này (R-02-12-10) lọc theo luật này. Mã chỉ dùng để CHỌN SẴN ô «Phương thức cọc» ở form Tạo đơn (F-06-02 R-06-02-37); giao dịch cọc KHÔNG mang `BindingCode` (`Transaction.BindingCode` trống như mọi giao dịch K15). Thiếu gán ⇒ form không chọn sẵn, người dùng tự chọn. CSDL: nới `CK_HotelServiceBinding_BindingCode` bằng `scripts/sql/2026-12-03_hsb-binding-deposit.sql`. | dev chốt 2026-12-03 (đặt cọc lúc tạo đơn), F-06-02 R-06-02-37, CR-02 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất]. Thông điệp theo SRS.

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Chưa chọn dịch vụ | REQUIRED | Nút Lưu khoá; máy chủ từ chối "Dịch vụ không được để trống", không ghi |
| `BindingCode` ngoài sáu mã | BINDING_CODE_INVALID | Từ chối, không ghi |
| Dịch vụ khác khách sạn, loại không phải Revenue có `RequireRoom`, hoặc `Status` false | SERVICE_NOT_ELIGIBLE | "Dịch vụ phải thuộc khách sạn này, thuộc loại dịch vụ Revenue và loại đó phải có yêu cầu gắn phòng", không ghi |
| Dịch vụ `BillType` 1 | SERVICE_BILL_ITEMS | "Dịch vụ gắn sản phẩm không gán được cho cấu hình [BindingCode]", không ghi |
| Dịch vụ `IsDiscountTrans` true | SERVICE_DISCOUNT | "Dịch vụ giảm giá toàn đơn không gán được cho cấu hình [BindingCode]", không ghi |
| `CANCEL_FEE` hoặc `COMPENSATION` gán dịch vụ `IsNET` false | SERVICE_ISNET_REQUIRED | "Dịch vụ gán cho CANCEL_FEE hoặc COMPENSATION phải bật IsNET để số tiền nhập bằng tổng tiền", không ghi |
| Dịch vụ đã gán cho mã khác | SERVICE_ALREADY_BOUND | "Dịch vụ đang được gán cho cấu hình [BindingCode]", không ghi |
| Lệnh mang `HotelId` khác, hoặc dịch vụ khác khách sạn | HOTEL_MISMATCH | Từ chối, không ghi |
| Đổi hoặc bỏ gán dòng không còn, hoặc dịch vụ vừa bị xoá | NOT_FOUND | "Dữ liệu không tồn tại" |

## Phạm vi dữ liệu & quyền
- Quản trị viên thấy và sửa việc gán của khách sạn đang mở; không thấy khách sạn khác (A-10). Giai đoạn 1 mọi người dùng vào được mọi khách sạn (D12).
- Quyền theo `Controller/Action` ở SSO (A-09). Mã truy vết SRS (không dùng làm tên quyền): M02-F12-VIEW, -ADD, -EDIT, -DELETE (Bỏ gán). Chức năng không có hành động nhạy cảm riêng.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `HotelServiceBinding` | SELECT | `HotelId`, `BindingCode`, `ServiceId` (lọc theo `HotelId`) |
| `HotelServiceBinding` | INSERT | `HotelId`, `BindingCode`, `ServiceId`, `CreatedDate`, `CreatedUser` |
| `HotelServiceBinding` | UPDATE | `ServiceId`, `UpdatedDate`, `UpdatedUser` (một dòng theo `HotelId`, `BindingCode`) |
| `HotelServiceBinding` | DELETE | một dòng theo `HotelId`, `BindingCode` (Bỏ gán) |
| `Service` | SELECT | `Id`, `HotelId`, `ServiceTypeId`, `Code`, `Name`, `Price`, `TaxRate`, `ServiceCharge`, `IsNET`, `BillType`, `IsDiscountTrans`, `Status` — danh sách chọn, xem trước thuế phí, kiểm điều kiện gán |
| `ServiceType` | SELECT | `Id`, `Nature`, `RequireRoom`, `Status` — loại của dịch vụ được gán phải Revenue và gắn phòng |
| `Transaction` (MOD-08) | — | bảng đã có ở `sql-table/` (A-70) — chép `BindingCode` lúc ghi giao dịch; không phải khoá ngoại và không bị sửa khi đổi hoặc bỏ gán |

## Giao diện
[dev duyệt 2026-11-21] (Q-56, theo mặc định: chấp nhận điểm chung C1–C5 và các điểm đề xuất của từng bảng) Căn cứ: loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`form-dialog`, `confirm`, `multi-tab-dialog` trong `fe-ui-catalog.yaml`; `ux/kinds/form-dialog.md`, `confirm.md`, `multi-tab-dialog.md`, thẻ `g-card--titled` của `settings-page.md`, `list.md` ngoại lệ `FIND-NA` cho bảng cố định ≤ 10 dòng); cột và ô lấy từ bảng Trường dữ liệu của SRS (`04_F12_gan-dich-vu-cau-hinh`). **SRS không có mockup** nhưng có mô tả vị trí (tab 1), bảng sáu dòng và nút, nên bố cục còn lại là thiết kế mới của AI (D10).

**Dev chốt 2026-11-22 (ghi đè UI-02-12-1):** hộp khách sạn không còn tab ⇒ «Gán dịch vụ cấu hình» là **MÀN RIÊNG route `hotel-service-binding`** (menu «Cấu hình khách sạn»): lưới sáu dòng cố định; ĐẦU màn có ô lọc **Khách sạn** (danh sách do máy chủ trả theo quyền — hiện đúng khách sạn của vai trò, H1 / A-83); hộp Gán / Đổi có ô **Khách sạn chọn sẵn theo ô lọc và KHOÁ** (dev: «chọn hotel ở list, ấn thêm mới thì chọn sẵn hotel ấy và select disable đi»); mục đích: tra cứu được dữ liệu khách sạn khác khi H1 cho phép nhiều khách sạn cho một đơn vị (hiện `UX_Hotel_DepartmentMappingId` = 1 đơn vị ↔ 1 khách sạn nên danh sách chỉ có MỘT khách sạn; việc nới là quyết định kiến trúc riêng — xem `Q-75` ở `_session/decisions.md`). Lưới vẫn cố định sáu dòng, không Excel.

**Dev chốt 2026-12-13 (ghi đè phần ô lọc Khách sạn của chốt 2026-11-22; A-185):** màn KHÔNG có ô chọn **Khách sạn**, cả ở đầu màn lẫn trong hộp Gán / Đổi, vì chọn vai trò đã là chọn đơn vị, tức chọn khách sạn. Màn không gửi `HotelId`; máy chủ suy khách sạn từ đơn vị của vai trò và vẫn kiểm R-02-12-1. Cột mã cấu hình ẩn mặc định (bật lại được), «Ý nghĩa» là cột đầu; tiêu đề hộp và câu xác nhận nêu ý nghĩa, không nêu mã. Hình phác dưới đây còn cột Mã và mã trong tiêu đề là bản cũ.

**Dev chốt 2026-12-13 (hộp chọn dịch vụ):** hộp Gán / Đổi chọn dịch vụ bằng **bảng**, không dùng ô chọn xổ xuống: mọi dịch vụ đủ điều kiện hiện sẵn kèm Giá, Thuế, Phí, Giá đã gồm thuế phí (R-02-12-13, UI-02-12-2), dịch vụ đang gán đứng đầu, chỉ hiện tên; bảng có cột Loại và hàng lọc theo tên (không cần dấu) và theo loại dịch vụ (dev 2026-12-14). Dưới bảng có câu «Khoản đã ghi giữ dịch vụ cũ» (khi Đổi) và «Sửa giá, thuế, phí ở màn Dịch vụ»; Đổi mà không có dịch vụ nào khác đủ điều kiện thì hộp nói thẳng.

**Màn và luồng.** Chức năng là một thẻ trong tab 1 "Thông tin chung" của hộp thoại cấu hình khách sạn (`multi-tab-dialog`, `dialog-fullscreen`, do F-02-01 dựng), đặt dưới nhóm "Thuế và phí dịch vụ mặc định" của khách sạn. M1 Thẻ "Gán dịch vụ cấu hình" (`g-card--titled` chứa lưới ngắn cố định sáu dòng) → bấm **Gán** hoặc **Đổi** trên dòng → M2 Hộp thoại chọn dịch vụ (`form-dialog`, `dialog-md`, dùng chung cho gán và đổi) → Lưu → về M1; bấm **Bỏ gán** → M3 Xác nhận bỏ gán (`confirm`, `dialog-md`, nút Bỏ gán / Huỷ). Nút **Lịch sử** ở đầu thẻ mở nhật ký thao tác của lõi. Không có màn xem riêng (D11). Lưới sáu dòng cố định thuộc ngoại lệ `FIND-NA` của khung (không hàng tìm, không phân trang); thẻ cấu hình nằm trong tab của hộp lớn là khuôn chưa có mẫu sống chạy được (chưa kiểm bằng gate).

**M1 — Thẻ Gán dịch vụ cấu hình.** Tiêu đề thẻ (icon + "Gán dịch vụ cấu hình") kèm một dòng giải thích "Chọn dịch vụ để hệ thống tự ghi tiền phòng, phụ phí, phí huỷ và đền bù"; nút `Lịch sử` ở đầu thẻ. Khách sạn chưa có dịch vụ Revenue có `RequireRoom` đang Sử dụng: dải `g-note` "Chưa có dịch vụ để gán. Hãy tạo ở tab Mã giao dịch - Dịch vụ" kèm nút chuyển sang tab 2, các nút Gán khoá. Lưới sáu dòng (≤ 8 cột): STT · Mã · Ý nghĩa · Dịch vụ đã gán · Giá · Thuế (%) · Phí dịch vụ (%) · thao tác. Thứ tự dòng cố định theo danh mục: `ROOM_DAY`, `ROOM_HOUR`, `EAL_IN`, `EAL_OUT`, `CANCEL_FEE`, `COMPENSATION`. Ô "Dịch vụ đã gán" hiện mã và tên dịch vụ; dòng chưa gán hiện "Chưa gán" (pill xám) kèm câu hậu quả bằng chữ nhỏ (R-02-12-12); dòng `ROOM_DAY` chưa gán thêm pill cảnh báo "Bắt buộc để qua kiểm tra sẵn sàng"; dòng `COMPENSATION` kèm ghi chú "Chỉ dùng ở chế độ Normal" (tooltip). Dòng đã gán: nút `Đổi` và `Bỏ gán`; dòng chưa gán: nút `Gán` (nút cỡ `sm`). Không có chip trạng thái vì bảng không có `Status`. Lỗi tải: "Thử lại".

**M2 — Hộp thoại chọn dịch vụ (`dialog-md`).** Tiêu đề "Gán dịch vụ cho [mã] — [ý nghĩa]". Ô: Dịch vụ* (ô chọn có tìm; mỗi mục hiện mã, tên và loại dịch vụ; chỉ dịch vụ thoả R-02-12-10). Dưới ô là khối chỉ đọc (`ct-info`) của dịch vụ đã chọn: Giá niêm yết · Thuế suất · Phí dịch vụ · Giá đã gồm thuế phí, kèm ghi chú "Muốn đổi, dùng nút Đổi giá, thuế, phí ở tab Mã giao dịch - Dịch vụ". Danh sách chọn rỗng: câu "Chưa có dịch vụ phù hợp cho cấu hình này" kèm điều kiện (dịch vụ doanh thu, loại có yêu cầu gắn phòng, ghi bill một dòng, chưa gán mã khác; với `CANCEL_FEE`, `COMPENSATION` cần bật Giá đã gồm thuế phí). Nút: `Lưu` (chính; khoá khi chưa chọn dịch vụ hoặc đang xử lý), `Đóng` (luôn hiện). Lỗi máy chủ (R-02-12-4 đến R-02-12-8) hiện dưới ô Dịch vụ, giữ hộp thoại.

**M3 — Xác nhận bỏ gán (`confirm`, `dialog-md`).** Tiêu đề "Bỏ gán dịch vụ?"; thân: hậu quả đứng đầu (câu theo R-02-12-12 của mã), đối tượng (mã, tên dịch vụ đang gán), một dòng "Giao dịch đã ghi giữ nguyên dịch vụ cũ"; nút `Bỏ gán` (cảnh báo) và `Huỷ`.

**Hình phác (M1 / M2).**
```
 M1  Gán dịch vụ cấu hình                                                      [Lịch sử]
 STT Mã          Ý nghĩa               Dịch vụ đã gán                  Giá      Thuế  Phí DV
  1  ROOM_DAY    Tiền phòng theo ngày  TP_NGAY — Tiền phòng theo ngày 500.000  10%   5%     [Đổi] [Bỏ gán]
  2  ROOM_HOUR   Tiền phòng theo giờ   Chưa gán — chặn tiền phòng theo giờ và Check-in thuê giờ        [Gán]
  5  CANCEL_FEE  Phí huỷ phòng         PHI_HUY — Phí huỷ phòng         100.000  10%   0%     [Đổi] [Bỏ gán]
  6  COMPENSATION Đền bù cho khách     Chưa gán — không ghi được đền bù (chỉ chế độ Normal)           [Gán]

 M2 (md)  Gán dịch vụ cho CANCEL_FEE — Phí huỷ phòng
   Dịch vụ*  [ PHI_HUY — Phí huỷ phòng (Phòng) v ]
   Giá niêm yết 100.000 · Thuế suất 10% · Phí dịch vụ 0% · Giá đã gồm thuế phí: Có     (chỉ đọc)
                                                              [Đóng] [Lưu]
```

**Điểm cần dev quyết** (dev đã duyệt cả bảng theo mặc định 2026-11-21, Q-56; điểm chung C1–C5 ở `decisions.md`)
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-02-12-1 | Mục là một thẻ trong tab 1, đúng SRS (`00_index`: tab 1 gồm F-02-01, F-02-12, F-02-14, F-02-15) | Mở bằng nút "Gán dịch vụ cấu hình" ở tab 1 thành hộp thoại `dialog-lg`: tab 1 gọn hơn, nhưng thêm một lần bấm; không thêm tab riêng vì khung giới hạn tối đa 7 tab |
| UI-02-12-2 | Hộp chọn hiện xem trước Giá, Thuế, Phí, Giá đã gồm thuế phí cho cả sáu mã (SRS bắt buộc cho `CANCEL_FEE`, không cấm các mã còn lại) | Chỉ hiện cho `CANCEL_FEE` đúng chữ BR-M02-082: hộp gọn hơn nhưng người gán `ROOM_DAY` không thấy giá |
| UI-02-12-3 | Hậu quả khi chưa gán hiện thẳng trong dòng bằng chữ nhỏ | Hiện qua tooltip trên pill "Chưa gán": bảng gọn hơn nhưng người dùng phải rê chuột mới thấy hậu quả |
| UI-02-12-4 | Nút Gán / Đổi / Bỏ gán đặt thẳng ở mỗi dòng (cỡ `sm`) | Gom vào menu ⋮ của dòng: gọn hơn nhưng thêm một lần bấm cho việc chỉ có ba thao tác |
| UI-02-12-5 | Bảng cố định sáu dòng: không hàng tìm, không phân trang, không chip trạng thái, không Xuất / Nhập Excel (điểm chung C1 không áp dụng vì bảng không có `Status`; C3) | Thêm `Xuất Excel` theo chuẩn list (R83): không có ý nghĩa với sáu dòng |
| UI-02-12-6 | Khi chưa có dịch vụ đủ điều kiện, dải thông báo kèm nút chuyển sang tab 2 và khoá các nút Gán | Chỉ hiện danh sách chọn rỗng trong M2 (không dải): ít thông tin hơn cho người mới cấu hình |

## Còn mở
- Giao diện: dev đã duyệt theo mặc định ngày 2026-11-21 (A-67); sáu điểm UI-02-12-1 đến -6 ở trên.
- **OQ-M02-006** (SRS) — thuế và phí của dịch vụ gán cho `CANCEL_FEE` do kế toán thuế cấu hình, không có mặc định; việc cấu hình thể hiện ở đâu và có chặn gán khi chưa có xác nhận của kế toán không. Đang dùng: không chặn; khi gán hiện `TaxRate`, `ServiceCharge`, `IsNET` của dịch vụ để người gán kiểm tra; không có giá trị điền sẵn. Vì còn câu này nên `trang_thai: de-xuat`.
