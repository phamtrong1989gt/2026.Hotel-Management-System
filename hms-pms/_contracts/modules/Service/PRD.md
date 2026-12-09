---
module: Service
modulePrefix: App
dataContext: B
version: 1
bmad_artifact: PRD
format_version: 1
generated: 2026-11-22
generator: /spec-prep
status: reviewed
---

# PRD — Service (Dịch vụ) — module #15

> Đầu vào: `prep-prompt.md` (DEV CHỐT 2026-11-22, KHÔNG sửa; thắng prompt module / mục Giao diện cũ) · chức năng `_architecture/features/F-02-10-dich-vu.md` (R-02-10-1…41, KHÔNG chép lại — trích mã) · DDL `_architecture/sql-table/Service.sql` (CK_Service_TaxRate `BETWEEN 0 AND 100`, A-87) · quy ước `_architecture/_session/conventions.md` §3 (H1 / A-83 / A-84 / A-85 / A-88).
> `status: reviewed` vì dev chốt prep-prompt 2026-11-22; điều AI suy thêm gắn `[AI-PROPOSED]`, điều nguồn chưa chốt gắn `[NEEDS CONFIRMATION: …]`. Màn «Gán dịch vụ cấu hình» (F-02-12) là module anh em `HotelServiceBinding` (cùng lượt sinh) — xem DEVIATION D1.
> Mẫu sống: `Zone` (khuôn H1 + list chuẩn + hàng loạt + đếm tham chiếu + Excel), `Warehouse` (tầng 3 `batchActions` cột bool, `IsAlreadyInTargetState`), `Floor` (khoá ngoại cha cùng khách sạn, `SearchZones`).

## 0. Executive Summary

- **Mục đích:** danh mục dịch vụ CỤ THỂ của MỘT khách sạn: Revenue (khách dùng: giá niêm yết, thuế suất, phí dịch vụ, cờ hành vi) và Payment (phương thức thanh toán). Là đơn vị mà MOD-08 ghi thành giao dịch tiền (R-02-10 Mục tiêu).
- **Stakeholders:** Quản trị viên · MOD-08 / MOD-09 (đọc qua VW-07, snapshot lúc ghi) · module Gán dịch vụ cấu hình (`HotelServiceBinding`) · module Sản phẩm (`ProductsService`).
- **Độ phức tạp:** Medium — 1 entity gốc 23 cột, luật chéo trường theo `Nature` của loại cha (Revenue 14 ô / Payment 5 ô), khoá thuộc tính (`BillType`, `IsCash`), 5 bảng chỉ đọc để đếm / kiểm.
- **Rủi ro chính:** (1) `Service` đang là mô hình chỉ đọc của module MeasureUnit / ServiceType / Warehouse ⇒ chuyển sang `IHotelScoped` làm hàm đếm `Service.UnitId` của MeasureUnit chỉ còn thấy khách sạn đang chọn (đóng 2026-11-26: đơn vị tính chuyển theo khách sạn — A-97); (2) đổi thuế / phí hàng loạt «nhập MỘT giá trị» chưa có sẵn trong khung (GAP G1); (3) danh sách tham chiếu logic DC-12 chưa chốt nơi giữ (QP-5) `[NEEDS CONFIRMATION: QP-5]`.
- **Ngoài phạm vi:** quản lý mức thuế phí (F-02-13); liên kết sản phẩm ↔ dịch vụ (F-02-11, chỉ ĐẾM `ProductsService`); chặn ghi giao dịch hết hiệu lực (MOD-08 GATE-09); thiết kế UI/UX hộp M2 (HOÃN — nợ `ui-debt.md`, dev chốt 2026-11-22).

## 1. Mục đích

Quản lý dịch vụ của khách sạn đang làm việc: thêm / sửa / xoá, ngừng sử dụng, đổi giá-thuế-phí (hành động nhạy cảm riêng), nhập / xuất Excel và thao tác nhiều dòng một lần (Đặt Sử dụng · Ngừng sử dụng · Xoá · Đổi thuế suất · Đổi phí dịch vụ). Mỗi dịch vụ thuộc đúng MỘT khách sạn; `HotelId` KHÔNG do giao diện gửi — máy chủ suy từ vai trò (A-83). Màn riêng route `service` trong menu «Thiết lập ▸ Dịch vụ và sản phẩm» (prep-prompt mục 1; vùng gốc «Cấu hình khách sạn» cũ đổi theo sso-096 — A-140 C1).

## 2. Schema attributes (vocabulary)

`audit: AUD4` (CreatedDate / CreatedUser / UpdatedDate / UpdatedUser — A-59) · `naturalKey: [HotelId+Code, HotelId+Name]` · `permission: Index · Edit · Delete · Export · ChangePricing` · `volume: small` (vài chục – vài trăm dòng / khách sạn) · `hotelScoped: true` · `categoryData: không sqlCache` (A-84 mục 4; chỉ enum; đơn vị tính theo khách sạn (A-97) nạp qua `Service/SearchUnits`).

## 3. SQL DDL

Đọc `_architecture/sql-table/Service.sql` (23 cột) — KHÔNG dán lại. Bảng liên quan chỉ đọc: `ServiceType` · `Unit` · `Warehouse` · `Hotel` · `TaxAndServiceCharge` · `HotelServiceBinding` (sở hữu bởi module HotelServiceBinding) · `ProductsService` (doc-ghi: đếm + xoá cùng dịch vụ) · `Transaction` · `PartnerReceipt` · `TimeSystem` (chỉ đếm / đọc ngày).

### Bảng dùng chung (tự tạo nếu thiếu — luật B1–B2)
`Service`, `ServiceType`, `Unit`, `Warehouse`, `Hotel`, `TaxAndServiceCharge` ĐÃ có model + repository (dùng nguyên). `Service` được CHUYỂN sang `IHotelScoped` + `HotelScopedRepository` (đã có cột `HotelId`). CHƯA có ⇒ TẠO model + EF + repository (KHÔNG controller / dịch vụ / DTO): `ProductsService` (khoá chính tổ hợp, không `HotelId`) · `TimeSystem` (`IHotelScoped`) · `Transaction` (`IHotelScoped`) · `PartnerReceipt` (`IHotelScoped`).

## 4. Entity tree

`Service` (root, `IAggregateRoot`, `IHotelScoped`) — single-entity, không con. Controller `ServiceController`, route `api/main/Service`.

## 5. Functions / Endpoints (22 action — R35 ≤ 25)

| # | Action | Quyền | Ghi chú (luật) |
|---|---|---|---|
| 5.1 | SearchPaged | Index | Mọi dịch vụ của khách sạn (R-02-10-1), mặc định 50 / tối đa 100, `Code` tăng dần (R-02-10-40). Lọc ở tiêu đề cột: Loại dịch vụ (`serviceTypeId`, chọn MỘT) · Mã · Tên · Đơn vị (chọn nhiều) · Trạng thái. DTO mang nhãn «Giao dịch Discount» (`IsDiscountTrans`), «Chưa hiệu lực» / «Hết hiệu lực» (so ngày `TimeSystem`, R-02-10-33), «Chưa gắn sản phẩm» (`BillType` 1, 0 dòng `ProductsService`, R-02-10-19) |
| 5.2 | Count | Index | Hàng chip trạng thái (`StatusCountBuilder.BuildBool`) |
| 5.3 | GetById | Index | Nạp lại bản ghi mới nhất; khách sạn khác ⇒ 403 (R-02-10-1) |
| 5.4 | Create | Edit | R-02-10-2…13, 22–32, 35; cũng là đường ghi mỗi dòng Nhập Excel |
| 5.5 | Edit | Edit | R-02-10-5/6/15/18–31/36; KHÔNG mang Price / TaxRate / ServiceCharge / IsNET / ServiceTypeId |
| 5.6 | ChangePricing | **ChangePricing** | R-02-10-15…18: đổi Price · TaxRate · ServiceCharge · IsNET của dịch vụ Revenue; MỘT dòng `adm.Log` mỗi trường đổi |
| 5.7 | Delete | Delete | R-02-10-36/37; xoá cả dòng `ProductsService` của dịch vụ |
| 5.8 | CountReferences | Index | DC-12: Transaction + PartnerReceipt (+ dòng gán `HotelServiceBinding` chặn ngừng / xoá) |
| 5.9 | CountReferencesBatch | Index | Cho hộp xác nhận ngừng sử dụng hàng loạt (recipe B24) |
| 5.10 | BatchDelete | Delete | Cùng luật Delete đơn (R57 đối xứng) |
| 5.11 | BatchActivate / BatchDeactivate | Edit | Bật cần loại cha + kho xuất đang Sử dụng (R-02-10-6/31); tắt chặn khi đang gán cấu hình (R-02-10-36) |
| 5.12 | BatchSetTaxRate · BatchSetServiceCharge | **ChangePricing** | Nhập MỘT giá trị 0–100 (≤ 2 chữ số thập phân) cho mọi dòng chọn; chỉ Revenue — dòng Payment bị bỏ qua kèm lý do (`PAYMENT_SERVICE`); nhật ký: MỖI dịch vụ đã đổi một dòng «Thuế suất / Phí dịch vụ: cũ → mới» + MỘT dòng tổng kết của lô (A-143, decisions #22); hàng loạt «nhập một giá trị» là GAP G1 |
| 5.13 | Export · ImportTemplate · Import | Export · Edit · Edit | R67 (khung không có quyền Import riêng — D4 như Zone) |
| 5.14 | SearchServiceTypes | Index | Loại dịch vụ của khách sạn (`activeOnly`), kèm Nature / PaymentKind / RequireRoom cho bố cục hộp M2 |
| 5.15 | SearchWarehouses | Index | Kho đang Sử dụng của khách sạn (+ «Mặc định: Kho chính» do giao diện thêm, R-02-10-30) |
| 5.16 | SearchTaxLevels · SearchChargeLevels | Index | `TaxAndServiceCharge` đang Sử dụng của khách sạn (`Type` Tax / ServiceCharge) — trả `Percentage`, KHÔNG lưu Id (prep-prompt mục 5) |
| 5.17 | GetCreateDefaults | Index | `Hotel.DefaultTaxRate` / `DefaultServiceCharge` điền sẵn khi thêm dịch vụ Revenue (R-02-10-12) |

## 6. Validation rules

Mã ≤ 50 / Tên ≤ 200, cắt khoảng trắng đầu-cuối ở máy chủ (R-02-10-2) · trùng Mã / Tên theo khách sạn, kể cả Ngừng sử dụng (R-02-10-3/4) · `Price` số nguyên đồng 0…9,999,999,999,999 (`PRICE_RANGE`, R-02-10-9) · `TaxRate` 0–100, ≤ 2 chữ số thập phân (`TAX_RATE_INVALID` «Thuế suất phải từ 0 đến 100», R-02-10-10) · `ServiceCharge` 0–100, ≤ 2 chữ số thập phân (`SERVICE_CHARGE_RANGE`, R-02-10-11) · ô theo `Nature` (R-02-10-7/8) · `IsCash` bắt buộc khi thêm Payment kind 0/1/2, cấm true ở Receivable (R-02-10-24/25) · Kho xuất chỉ khi `BillType` 1 (R-02-10-30) · ngày hiệu lực chỉ khi `IsDiscountTrans` (R-02-10-32) · `Price` / `Quantity` không có luật làm tròn ở module này (DC-04 thuộc MOD-08).

## 7. Permission matrix

`Service/Index · Edit · Delete · Export · ChangePricing` (mỗi action ĐÚNG MỘT quyền — R67 / R73). `Detail` ĐÃ BỎ khỏi script 2026-12-03 (A-145): không endpoint nào dùng (danh mục không có màn xem riêng, D11); CSDL SSO đã chạy bản cũ gỡ bằng khối «A-145 — gỡ Detail thừa» cuối script. `ChangePricing` = quyền riêng của hành động nhạy cảm (R-02-10-16; dev chốt «cùng nhóm Đổi giá, thuế, phí»). Hàng loạt dùng quyền hành động đơn: Đặt Sử dụng / Ngừng sử dụng = `Edit`, Xoá = `Delete`, Đổi thuế / phí = `ChangePricing`. Script `scripts/sql/2026-11-22_sso-072_service.sql`; menu «Dịch vụ» (route `service`) trong nhóm «Thiết lập ▸ Dịch vụ và sản phẩm» (sso-096) — dev tự chạy.

## 8. State machine

Không có. `Status` là bit Sử dụng / Ngừng sử dụng, KHÔNG vòng đời.

## 9. Edge cases

- **9.1** Trùng Mã / Tên (R-02-10-3/4): lỗi dưới đúng ô; Mã / Tên của bản ghi đã xoá thật dùng lại được.
- **9.2** Loại cha Ngừng sử dụng: thêm bị chặn `PARENT_INACTIVE`; bật lại dịch vụ bị chặn `PARENT_INACTIVE_REENABLE` (R-02-10-6). Máy chủ đọc lại `Status` loại cha TRONG giao dịch ghi.
- **9.3** Payment: các ô Revenue bị bỏ qua và lưu giá trị cố định (R-02-10-7) bất kể client gửi gì; Receivable: `IsCash` luôn false.
- **9.4** `IsDiscountTrans`: bật khi `BillType` 1 hoặc đang gán cấu hình ⇒ `DISCOUNT_CONFLICT`; tắt cờ ⇒ hai ngày hiệu lực về trống (R-02-10-22/23/32).
- **9.5** `BillType` 1 → 0 khi còn `ProductsService` ⇒ `BILL_TYPE_LOCKED` (R-02-10-20); đổi → 0 ⇒ `WarehouseId` về trống.
- **9.6** Ngừng sử dụng / xoá khi đang gán cấu hình ⇒ `BOUND_TO_CONFIG` (R-02-10-36); còn tham chiếu khác: ngừng được kèm cảnh báo (giao diện, recipe B24), xoá bị chặn `IN_USE` (R-02-10-35/37).
- **9.7** `IsNET` → false khi đang gán `CANCEL_FEE` / `COMPENSATION` ⇒ `BOUND_KEEP_ISNET` (R-02-10-18).
- **9.8** Khách sạn khác (kể cả khoá ngoại `ServiceTypeId` / `WarehouseId`) ⇒ 403 `HotelAccessDeniedException` (A-84); đơn vị chưa gán khách sạn ⇒ fail-closed (400).
- **9.9** Đổi thuế / phí hàng loạt: dòng Payment bỏ qua kèm lý do; dòng đã đúng giá trị mới ⇒ bỏ qua (idempotent); giá trị ngoài 0–100 hoặc > 2 chữ số thập phân ⇒ từ chối cả lô, không ghi.
- **9.10** `TimeSystem` chưa có dòng của khách sạn ⇒ nhãn «Chưa hiệu lực» / «Hết hiệu lực» KHÔNG hiện (chỉ để nhìn, R-02-10-33) [AI-PROPOSED].
- **9.11** Nhập Excel: cột Loại dịch vụ theo Mã loại; mỗi dòng ghi qua `Create` (H1, HotelId từ vai trò); bước BE có test.
- **9.12** Khoá lạc quan + ghi tranh chấp (A-140 C2 / C3, A-141; dev chốt theo đề xuất reviewer 2026-12-03 — A-142): lệnh Sửa VÀ Đổi giá (`ChangePricing`, tiền) mang `ExpectedUpdatedDate` (`[Required]`; = `UpdatedDate`, chưa sửa lần nào thì `CreatedDate`) — thiếu ⇒ «Thiếu mốc thời gian của bản ghi…», lệch ⇒ ERR-STATE «Dữ liệu đã được người khác thay đổi — hãy tải lại rồi làm lại» (`field = ExpectedUpdatedDate`), KHÔNG ghi; hộp nạp lại bản ghi. `UpdatedDate` là concurrency token (`ServiceConfiguration`): ghi chen sau bước so mốc (vd đổi thuế / phí hàng loạt) ⇒ ERR-STATE (hàng còn) / «Dữ liệu không tồn tại» (hàng mất). Mốc mới = `CatalogEditStamp.Next` (luôn tăng); 4 lô ghi cột dùng `Next(…, ctx.Now)`.
- **9.13** Mức cô lập (A-142, lessons #26): Sửa nạp bản ghi + kiểm Nature / trùng + chốt KEY_ATTRIBUTE_LOCKED · BILL_TYPE_LOCKED · DISCOUNT_CONFLICT · BOUND_TO_CONFIG · bật lại + ghi trong MỘT giao dịch **Serializable** (dev chốt Q3: chấp nhận ConcurrentWrite); Xoá đơn nạp lại + đếm + đọc dòng gán + xoá trong giao dịch **Serializable**; Xoá hàng loạt đếm trong giao dịch lô (`ValidateInTransaction`, Atomic **Serializable**); Đặt Sử dụng hàng loạt đọc lại loại cha + kho xuất trong giao dịch **Serializable** của TỪNG dòng (Atomic=false — dev chốt Q2); Đặt Ngừng sử dụng hàng loạt đọc lại dòng gán (BOUND_TO_CONFIG) trong giao dịch **Serializable** của TỪNG dòng (A-143). Bế tắc 1205 ⇒ `ResponseMessages.ConcurrentWrite`; ở lô ⇒ mã dòng `CONCURRENT_WRITE` (`MapFailure = HotelCatalogWriteErrors.MapBatchFailure`, cả 5 lô). Đổi giá: khi TẮT `IsNET` (true → false) chạy giao dịch **Serializable** — phép đọc lại dòng gán BOUND_KEEP_ISNET giữ khoá khoảng tới khi commit nên «Gán dịch vụ cấu hình» CANCEL_FEE / COMPENSATION chen vào phải chờ (hoặc bế tắc ⇒ ConcurrentWrite), không lọt cặp «IsNET tắt + đang gán» (A-143); các đổi giá khác giữ RepeatableRead + khoá lạc quan (A-142). Hàng bị xoá chen ở Sửa / Đổi giá / Xoá ⇒ «Dữ liệu không tồn tại».
- **9.14** Đổi khách sạn khi màn / hộp đang mở (A-140 C7, lessons #25): lưới tăng lượt `hotelTurn` và bỏ dòng của khách sạn cũ; lệnh ghi hàng loạt còn treo (kể cả «Đổi thuế / phí» qua hai hộp chờ, «Thử lại», hộp xác nhận) báo «Khách sạn đang làm việc đã đổi…» rồi không gửi; hộp Sửa / Đổi giá chặn Lưu / Xoá (`hotelChanged`).

## 10. Notes

Nhật ký `adm.Log` một dòng mỗi trường đổi (A-67, R-02-10-17/21/22/39), dòng nhật ký TRƯỚC lần lưu; hàng loạt = MỘT dòng tổng kết (executor), riêng lô Đổi thuế / phí THÊM mỗi dịch vụ đã đổi một dòng «cũ → mới» cùng giao dịch của dòng (`RowAuditAction`, A-143). KHÔNG `UpdateWhereAsync` / `ExecuteUpdate` (A-85). Chữ nhật ký dùng `ChangeLogText`, kẹp trang dùng `ListStandard` của lõi (lessons #2).

## 11. CategoryData

Enum `EBillType` → `BillTypes`; `EServiceTypeNature` / `EServiceTypePaymentKind` đã có ở module ServiceType. Đơn vị tính (danh mục theo khách sạn — A-97) nạp qua `GET Service/SearchUnits` (quyền Index; mọi đơn vị của khách sạn kèm `Status`, giao diện chỉ liệt kê đơn vị đang Sử dụng + đơn vị đang gắn); máy chủ kiểm đơn vị cùng khách sạn ở mọi đường ghi (R-02-10-8); không còn `categoryData.Units`. KHÔNG sqlCache cho `Service` / `ServiceType` / `Warehouse` (theo khách sạn).

## 12. Screen inventory (prep-prompt «MÀN HÌNH»)

| Màn | Loại | uses |
|---|---|---|
| ServiceList (S1) | list | SearchPaged · Count · SearchServiceTypes · SearchUnits · Export · ImportTemplate · Import · BatchDelete · BatchActivate · BatchDeactivate · BatchSetTaxRate · BatchSetServiceCharge · ChangePricing (nút dòng) |
| ServiceForm (S2) | form-dialog·dual `dialog-xl` | GetById · Create · Edit · Delete · SearchServiceTypes · SearchUnits · SearchWarehouses · SearchTaxLevels · SearchChargeLevels · GetCreateDefaults |
| ServicePricingForm (S3) | form-dialog `dialog-md` | ChangePricing (+ xác nhận giá cũ → mới) |
| Hộp xác nhận (S4) | confirm × 5 (extraScreens) | xoá · ngừng sử dụng khi còn tham chiếu · ngừng hàng loạt · đổi thuế / phí hàng loạt · (cảnh báo mềm thuế / Đặt cọc-Hoàn tiền: chữ FE) |
| Hộp Nhập Excel (S5) | hộp lõi | ImportTemplate · Import |

Hộp M2: dialog-xl cho cả hai `Nature` (GAP G2 — khung chỉ cho MỘT cỡ cố định), ẩn nhóm không áp dụng; UI/UX HOÃN (nợ `ui-debt.md`).

## 📋 Dev verify checklist

- [ ] D1 tách «Gán dịch vụ cấu hình» sang module `HotelServiceBinding` (menu riêng ⇒ controller riêng ⇒ quyền riêng).
- [x] Nợ MeasureUnit: đếm `Service.UnitId` liên khách sạn — đóng 2026-11-26 (A-97: đơn vị tính theo khách sạn, đếm trong khách sạn là đúng).
- [ ] Mức giá trị `TaxRate` ngoài danh mục thuế: cảnh báo mềm M7 ở giao diện (R-02-10-13).
