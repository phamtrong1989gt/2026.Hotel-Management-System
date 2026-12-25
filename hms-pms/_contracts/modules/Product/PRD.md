---
module: Product
modulePrefix: App
dataContext: B
version: 1
bmad_artifact: PRD
format_version: 1
generated: 2026-11-26
generator: /spec-prep
status: reviewed
---

# PRD — Product (Sản phẩm) — module #16

> Đầu vào: `prep-prompt.md` (DEV CHỐT 2026-11-26, KHÔNG sửa; thắng prompt module / mục Giao diện cũ) · chức năng `_architecture/features/F-02-11-san-pham-va-lien-ket-voi-dich-vu.md` (R-02-11-1…28, KHÔNG chép lại — trích mã) · DDL `_architecture/sql-table/{Product,ProductsService,StockCountLine}.sql` · quy ước `_architecture/_session/conventions.md` §3 (H1 / A-83 / A-84 / A-85).
> `status: reviewed` vì dev chốt prep-prompt 2026-11-26; điều AI suy thêm gắn `[AI-PROPOSED]`, điều nguồn chưa chốt gắn `[NEEDS CONFIRMATION: …]`.
> Mẫu sống: `Service` (#15 — cột tra cứu, hành động đổi giá, đếm tham chiếu, hàng loạt, Xuất / Nhập Excel).

## 0. Executive Summary

- **Mục đích:** quản lý hàng hoá bán kèm của MỘT khách sạn và gắn mỗi sản phẩm vào một hoặc nhiều dịch vụ `BillType` 1 qua bảng nối `ProductsService` (F-02-11 mục Mục tiêu).
- **Stakeholders:** Quản lý kho (`QUAN_LY_KHO`) · MOD-08 (đọc, snapshot giá lúc ghi) · MOD-12 (kho, theo `UseWarehouse`) · MOD-01 (đơn vị tính).
- **Độ phức tạp:** Medium — 1 entity gốc 15 cột + 1 bảng nối 2 cột, 4 bảng đếm tham chiếu, đường ghi đổi giá riêng, nhập Excel có cột nhiều mã dịch vụ.
- **Rủi ro chính:** (1) `Product` đang là mô hình chỉ đọc ⇒ module chủ chuyển sang `IHotelScoped` (A-84) làm hàm đếm `Product.UnitId` của MeasureUnit chỉ còn thấy khách sạn của request (đóng 2026-11-26: đơn vị tính chuyển theo khách sạn — A-97); (2) danh sách tham chiếu logic DC-12 do module giữ tại chỗ, nền tảng chưa có nơi đăng ký `[NEEDS CONFIRMATION: QP-5]`.
- **Ngoài phạm vi:** ghi tồn kho / biến động / kiểm kê / chuyển kho (MOD-12, R-02-11-10); đổi `Name` đơn vị tính (MOD-01, R-02-11-6); thiết kế UI/UX hộp M2 (HOÃN — nợ `ui-debt.md`, DEV CHỐT 4).

## 1. Mục đích

Thêm / sửa / xoá sản phẩm của khách sạn đang làm việc, gắn dịch vụ bán, đổi giá - giá nhập - theo dõi tồn kho (hành động nhạy cảm riêng), ngừng sử dụng, nhập / xuất Excel và thao tác nhiều dòng. `HotelId` KHÔNG do giao diện gửi — máy chủ suy từ vai trò (A-83). Màn RIÊNG route `product` trong menu «Thiết lập ▸ Dịch vụ và sản phẩm» (DEV CHỐT 3; vùng gốc «Cấu hình khách sạn» cũ đổi theo sso-096 — A-140 C1).

## 2. Schema attributes (vocabulary)

`audit: AUD4` (A-59) · `naturalKey: [HotelId+Code, HotelId+Name]` (R-02-11-3) · `permission: Index · Edit · Delete · Export · EditPricing` (DEV CHỐT 2) · `volume: small` (vài trăm dòng / khách sạn) `[AI-PROPOSED]` · `hotelScoped: true` · `categoryData: không sqlCache` (A-84 mục 4; không enum; đơn vị tính theo khách sạn (A-97) nạp qua `Product/SearchUnits`).

## 3. SQL DDL

Đọc `_architecture/sql-table/Product.sql` (15 cột) và `ProductsService.sql` (2 cột, khoá chính tổ hợp) — KHÔNG dán lại, KHÔNG sửa DDL.

### Bảng dùng chung (luật B1–B2)
`Product`, `ProductsService`, `Service`, `Unit`, `Warehouse`, `StockMovement`, `StockTransfer`, `TransactionItem` ĐÃ có model + repository (dùng nguyên; chỉ THÊM hàm đếm theo sản phẩm). `Product` được CHUYỂN sang `IHotelScoped` + `HotelScopedRepository` (đã có cột `HotelId`, việc của module chủ — A-84). `StockCountLine` CHƯA có ⇒ tạo model + enum `EStockCountLineResult` + EF + repository (KHÔNG controller / dịch vụ / DTO).

Chú thích đầu `Product.sql` ghi «Xoá chỉ là Ngừng sử dụng» và «UnitId khoá khi còn StockMovement / TransactionItem» — bản cũ; THEO chức năng: xoá thật khi 0 tham chiếu (R-02-11-19) và đếm đủ bốn bảng (R-02-11-6).

## 4. Entity tree

`Product` (root, `IAggregateRoot`, `IHotelScoped`) — bảng nối `ProductsService` (không `Id`, không `HotelId`; phạm vi khách sạn thừa hưởng từ `Product` đã nạp bằng repository có phạm vi — R-02-11-13). Controller `ProductController`, route `api/main/Product`.

## 5. Functions / Endpoints (17 action — R35 ≤ 25)

| # | Action | Quyền | Ghi chú (luật) |
|---|---|---|---|
| 5.1 | SearchPaged | Index | Sản phẩm của khách sạn (R-02-11-1); mặc định 50 / tối đa 100, `Code` tăng dần (R-02-11-24). Tìm ở tiêu đề cột Mã · Tên · Đơn vị (chọn nhiều), lọc Trạng thái. Mỗi dòng mang tên đơn vị, dịch vụ liên kết, cờ «Chưa gắn dịch vụ» (R-02-11-21) |
| 5.2 | Count | Index | Hàng chip Tất cả · Sử dụng · Ngừng sử dụng |
| 5.3 | GetById | Index | Nạp lại bản ghi mới nhất; không còn ⇒ «Dữ liệu không tồn tại»; khách sạn khác ⇒ 403 |
| 5.4 | Create | Edit | R-02-11-2…5, 7…13, 22, 23; cũng là đường ghi mỗi dòng Nhập Excel (R-02-11-26) |
| 5.5 | Edit | Edit | KHÔNG mang Price / ImportPrice / UseWarehouse (R-02-11-16); R-02-11-6, 12…15, 21 |
| 5.6 | EditPricing | **EditPricing** | R-02-11-16…18, 28 |
| 5.7 | Delete | Delete | R-02-11-19; xoá cả dòng `ProductsService` (R-02-11-13) |
| 5.8 | CountReferences | Index | DC-12: TransactionItem · StockMovement · StockCountLine · StockTransfer (xoá, ngừng sử dụng, khoá đơn vị — R-02-11-6/19/20) |
| 5.9 | CountReferencesBatch | Index | Hộp cảnh báo «Đặt Ngừng sử dụng» hàng loạt (R-02-11-20, 27) |
| 5.10 | BatchDelete | Delete | Mỗi dòng áp R-02-11-19 (R-02-11-27) |
| 5.11 | BatchActivate / BatchDeactivate | Edit | R-02-11-27; luật từng dòng ở §9.9 |
| 5.12 | Export · ImportTemplate · Import | Export · Edit · Edit | R-02-11-25, 26 |
| 5.13 | SearchServices | Index | Dịch vụ `BillType` 1, đang Sử dụng, cùng khách sạn cho ô «Dịch vụ liên kết» (R-02-11-12; UI-02-11-2): tìm phía máy chủ theo từ khoá Mã / Tên, ≤ 50 mỗi lượt; giao diện giữ mọi mục đang chọn ngoài trang kết quả (dev chốt 2026-11-26) |
| 5.14 | SearchUnits | Index | Đơn vị tính của khách sạn đang mở (A-97) cho ô «Đơn vị» ở lưới và hộp nhập: trả mọi đơn vị kèm `Status`, giao diện chỉ liệt kê đơn vị đang Sử dụng ở ô nhập (xem mục màn hình) |

## 6. Validation rules

Thứ tự kiểm theo mục Luồng chính của F-02-11 (khách sạn → bắt buộc → độ dài → miền giá → ngưỡng tồn → `UseWarehouse` → dịch vụ → trùng Mã rồi Tên).

| Trường | Luật | Thông điệp |
|---|---|---|
| Code / Name | cắt khoảng trắng đầu-cuối; bắt buộc; ≤ 50 / ≤ 200 (R-02-11-2); duy nhất theo khách sạn kể cả Ngừng sử dụng (R-02-11-3/4) | «Mã không được để trống» · «Mã tối đa 50 ký tự» · «Mã đã tồn tại» (tương tự Tên) |
| UnitId | bắt buộc; đơn vị CỦA KHÁCH SẠN đang mở, kiểm ở mọi đường ghi kể cả giữ nguyên (khách sạn khác ⇒ 403 — A-97); đang Sử dụng (R-02-11-5) — khi Sửa chỉ kiểm trạng thái lúc ĐỔI đơn vị `[AI-PROPOSED: đơn vị đã gắn bị ngừng sau đó không được làm sản phẩm hết sửa được]`; đổi khi còn tham chiếu ⇒ chặn (R-02-11-6) | «Đơn vị tính không được để trống» · «Đơn vị tính không tồn tại hoặc đã ngừng sử dụng» `[AI-PROPOSED]` · «Không thể đổi vì đã có N bản ghi khác sử dụng (…bảng: số)» |
| Price / ImportPrice | bắt buộc; số nguyên đồng 0 … 9.999.999.999.999 (R-02-11-7) | «Giá bán không được để trống» · «Giá nhập không được để trống» · «Giá phải là số nguyên đồng từ 0 đến 9.999.999.999.999» |
| MinimumInventory / MaximumInventory | tuỳ chọn; ≥ 0, ≤ 2 chữ số thập phân; Max ≥ Min (R-02-11-8); trần 99,999,999.99 theo `decimal(10,2)` `[AI-PROPOSED]` | «Tồn tối thiểu phải từ 0 và tối đa 2 chữ số thập phân» · «Tồn tối đa không được nhỏ hơn tồn tối thiểu» |
| UseWarehouse | bắt buộc chọn khi Thêm và khi đổi giá, không điền sẵn (R-02-11-9) | «Chọn Có hoặc Không cho ô Theo dõi tồn kho» |
| ServiceIds | ≥ 1; mọi dịch vụ `BillType` 1, đang Sử dụng, cùng khách sạn — kiểm lại ở MỌI lần Lưu (R-02-11-12, 21); Id khách sạn khác ⇒ 403 | «Chọn ít nhất một dịch vụ cho sản phẩm» · «Dịch vụ liên kết không hợp lệ: …» `[AI-PROPOSED — SRS chưa nêu]` |
| Status | bool; Thêm mặc định bật (R-02-11-15); lệnh Sửa BẮT BUỘC gửi (bài học #13) | «Trạng thái không được để trống» |

## 7. Permission matrix

`Product/Index · Edit · Delete · Export · EditPricing` (DEV CHỐT 2; `Detail` bỏ 2026-12-03 — A-145). Nhập Excel và bật / tắt hàng loạt = `Edit`; xoá hàng loạt = `Delete`; đổi giá / giá nhập / theo dõi tồn kho = `EditPricing` (R-02-11-28). `Detail` (bộ chốt ban đầu) ĐÃ BỎ khỏi script 2026-12-03 (A-145): không endpoint nào dùng (không màn xem riêng — D11); CSDL SSO đã chạy bản cũ gỡ bằng khối «A-145 — gỡ Detail thừa» cuối script. Script `scripts/sql/2026-11-26_sso-078_product.sql` — dev tự chạy.

## 8. State machine

Không có. `Status` là bit Sử dụng / Ngừng sử dụng.

## 9. Edge cases

- **9.1** Trùng Mã / Tên (R-02-11-3/4): lỗi dưới đúng ô; Mã / Tên của sản phẩm đã xoá thật dùng lại được.
- **9.2** Thêm sản phẩm `UseWarehouse` Có (hoặc Sửa / đổi giá một sản phẩm đang Có) ở khách sạn chưa có kho nào ⇒ tạo `KHO_CHINH` «Kho chính» trong CÙNG giao dịch; tạo lỗi ⇒ không lưu gì (R-02-11-11).
- **9.3** Sửa không đổi trường nào và không đổi liên kết ⇒ không ghi, không nhật ký; đổi giá không đổi giá trị ⇒ không ghi (R-02-11-17).
- **9.4** Đổi `UseWarehouse` Không → Có qua EditPricing ⇒ máy chủ trả cờ nhắc nhập tồn đầu kỳ (`NeedsOpeningStock`), không ghi dữ liệu kho (R-02-11-18); Có → Không không nhắc.
- **9.5** Dịch vụ đã liên kết nay Ngừng sử dụng / đổi `BillType` ⇒ lần Sửa kế tiếp bị từ chối tới khi bỏ liên kết (F-02-11 mục Còn mở `[AI-PROPOSED]` của tệp chức năng).
- **9.6** Sản phẩm mất hết liên kết (dịch vụ bị xoá) ⇒ nhãn «Chưa gắn dịch vụ»; Sửa phải chọn lại (R-02-11-21). Đổi giá KHÔNG đòi liên kết (không phải trường của thao tác đó) `[AI-PROPOSED]`.
- **9.7** Xoá: đếm bốn bảng trong giao dịch ghi **Serializable** (9.13); > 0 ⇒ «Không thể xoá vì đã có N bản ghi khác sử dụng» (câu của máy chủ; màn FE nêu từng LOẠI «đang có 3 dịch vụ, 12 giao dịch dùng sản phẩm này. Hãy ngừng sử dụng thay vì xoá.» — dev chốt review UX 2026-12-24, S10; số liệu vẫn từ máy chủ); = 0 ⇒ xoá thật sản phẩm + dòng liên kết (R-02-11-19).
- **9.8** Ngừng sử dụng khi còn tham chiếu: được phép, cảnh báo và xác nhận là bước của giao diện (CountReferences) — máy chủ không ép cờ xác nhận `[AI-PROPOSED: cùng khuôn Service #15]` (R-02-11-20).
- **9.9** Hàng loạt (R-02-11-27): Đặt Sử dụng — dòng không có dịch vụ liên kết hợp lệ bị bỏ kèm lý do (cùng luật Lưu, R-02-11-12) `[NEEDS CONFIRMATION: Q1]`; Đặt Ngừng sử dụng — không kiểm liên kết (ngừng là lối thoát duy nhất của sản phẩm đã tham chiếu, R-02-11-15) `[NEEDS CONFIRMATION: Q1]`; dòng đã đúng trạng thái bỏ qua; xoá — `IN_USE` theo dòng.
- **9.10** Khách sạn khác (bản ghi hoặc dịch vụ liên kết) ⇒ 403 `HotelAccessDeniedException`; đơn vị chưa gán khách sạn ⇒ fail-closed 400 (R-02-11-1, A-84).
- **9.11** Nhập Excel (R-02-11-26): hai lượt «Kiểm tra» / «Nhập» dùng chung bộ đọc và bộ kiểm; ô «Mã dịch vụ» nhiều mã cách nhau bằng dấu `;` `[AI-PROPOSED]`; ô chữ có một dấu phân cách và đúng 3 chữ số bị từ chối vì không rõ nghìn hay thập phân — cột giá chỉ dấu `.`, cột ngưỡng tồn cả `.` và `,` (bài học #15) `[AI-PROPOSED]`.
- **9.12** Khoá lạc quan + ghi tranh chấp (A-140 C2 / C3, A-141; dev chốt theo đề xuất reviewer 2026-12-03 — A-142): lệnh Sửa VÀ Đổi giá mang `ExpectedUpdatedDate` (`[Required]`; = `UpdatedDate`, chưa sửa lần nào thì `CreatedDate`) — thiếu ⇒ «Thiếu mốc thời gian của bản ghi…», lệch ⇒ ERR-STATE «Dữ liệu đã được người khác thay đổi — hãy tải lại rồi làm lại» (`field = ExpectedUpdatedDate`), KHÔNG ghi; hộp nạp lại bản ghi. `UpdatedDate` là concurrency token (`ProductConfiguration`): ghi chen sau bước so mốc ⇒ ERR-STATE (hàng còn) / «Dữ liệu không tồn tại» (hàng mất). Mốc mới = `CatalogEditStamp.Next` (luôn tăng); lô bật / tắt dùng `Next(…, ctx.Now)`.
- **9.13** Mức cô lập (A-142, lessons #26): Sửa (nạp + UNIT_LOCKED + đọc lại dịch vụ liên kết + ghi) và Xoá đơn (nạp lại + đếm bốn bảng + xoá) chạy trong MỘT giao dịch **Serializable**; Xoá hàng loạt đếm trong giao dịch lô (`ValidateInTransaction`, Atomic **Serializable**); Đặt Sử dụng hàng loạt đọc lại liên kết + dịch vụ trong giao dịch **Serializable** của TỪNG dòng (Atomic=false — dev chốt Q2). Bế tắc 1205 ⇒ «Dữ liệu vừa được người khác đổi cùng lúc…» (`ResponseMessages.ConcurrentWrite`); ở lô ⇒ mã dòng `CONCURRENT_WRITE` (`MapFailure = HotelCatalogWriteErrors.MapBatchFailure`, cả 3 lô). Đổi giá giữ mức mặc định RepeatableRead (không đếm tham chiếu) + khoá lạc quan.
- **9.14** Đổi khách sạn khi màn / hộp đang mở (A-140 C7, lessons #25): lưới tăng lượt `hotelTurn` và bỏ dòng của khách sạn cũ; lệnh ghi hàng loạt còn treo (kể cả «Thử lại», hộp xác nhận) báo «Khách sạn đang làm việc đã đổi…» rồi không gửi; hộp Sửa / Đổi giá chặn Lưu / Xoá (`hotelChanged`).

## 10. Notes

Nhật ký `adm.Log` (A-67, R-02-11-17/23), cùng giao dịch, dòng nhật ký trước lần lưu cuối: Thêm = một dòng thao tác `[AI-PROPOSED]`; Sửa = một dòng mỗi trường đổi (kể cả danh sách dịch vụ); đổi giá = một dòng mỗi trường; Xoá = một dòng; hàng loạt = MỘT dòng tổng kết (executor). KHÔNG `UpdateWhereAsync` / `ExecuteUpdate` (A-85). Bốn cột kiểm toán (R-02-11-22). Chữ nhật ký dùng `ChangeLogText`, kẹp trang dùng `ListStandard` của lõi.

## 11. CategoryData

Đơn vị tính (danh mục theo khách sạn — A-97) nạp qua `GET Product/SearchUnits` (quyền Index; mọi đơn vị của khách sạn kèm `Status`, giao diện chỉ liệt kê đơn vị đang Sử dụng + đơn vị đang gắn); không còn `categoryData.Units`. KHÔNG enum mới ở module. KHÔNG sqlCache cho `Product` / `Service` / `Warehouse` (theo khách sạn).

## 12. Screen inventory (prep-prompt «MÀN HÌNH»)

| Màn | Loại | uses |
|---|---|---|
| ProductList (M1) | list | SearchPaged · Count · CountReferences · CountReferencesBatch · SearchUnits · Export · ImportTemplate · Import · BatchDelete · BatchActivate · BatchDeactivate |
| ProductForm (M2) | form-dialog·dual `dialog-lg` | GetById · Create · Edit · Delete · CountReferences · SearchServices · SearchUnits |
| ProductPricingForm (M3) | form-dialog `dialog-md` | GetById · EditPricing (+ xác nhận giá cũ → mới) |
| Hộp xác nhận | confirm (extraScreens) | xoá · ngừng sử dụng khi còn tham chiếu · ngừng hàng loạt · đổi giá · nhắc tồn đầu kỳ |
| Hộp Nhập Excel · xoá hàng loạt | hộp lõi | ImportTemplate · Import · BatchDelete |

Màn RIÊNG route `product` (DEV CHỐT 3 — đảo phần «tab 7 Mặt hàng» của F-02-11); nút trang có «Danh mục kho» (mở màn `warehouse`) và «Lịch sử». UI/UX M2 HOÃN.

## 📋 Dev verify checklist

- [ ] Q1 luật liên kết khi Đặt Sử dụng / Ngừng sử dụng hàng loạt (§9.9).
- [x] Nợ MeasureUnit: đếm `Product.UnitId` liên khách sạn — đóng 2026-11-26 (A-97: đơn vị tính theo khách sạn, đếm trong khách sạn là đúng).
- [ ] QP-5: nơi đăng ký danh sách tham chiếu logic DC-12.
