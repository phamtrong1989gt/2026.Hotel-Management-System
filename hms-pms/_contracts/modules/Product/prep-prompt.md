# prep-prompt — Product (dev chốt 2026-11-26)

> Ráp ở Bước 1 của `/gen-module 16 19 20 24` từ: prompt `_plan/prompts/16-Product.md`, chức năng `F-02-11-san-pham-va-lien-ket-voi-dich-vu` (R-02-11-1…28) (nguồn chuẩn của quy tắc R-… và giao diện), DDL ở `_architecture/sql-table/`. Dev nói «chốt hết theo đề xuất» (2026-11-26) — mọi mục DEV CHỐT dưới đây là CHỐT (đã chép sang `_session/decisions.md`). 

```
Module: Product                 (moduleName: Main; spec = thư mục = controller = Product; route api/main/Product; FE features/main/product; entity gốc Product)
Các bảng liên quan:
- Product → (chính, OWNED)                       sql-table/Product.sql (model + repository ĐÃ CÓ — dùng nguyên)
- ProductsService → Product (nối N-N, OWNED)     sql-table/ProductsService.sql (ĐÃ CÓ — dùng nguyên)
- Service, Unit → (lookup, external — chỉ đọc)
- Warehouse → (lookup, external — đọc-ghi theo tệp chức năng)
- StockCountLine, StockMovement, StockTransfer, TransactionItem → (lookup, external — chỉ đọc, đếm tham chiếu DC-12); StockCountLine CHƯA có model ⇒ tạo model + repository

── MÀN HÌNH ──
M1 Danh sách [list] (F-02-11 M1) — MÀN RIÊNG route product (menu cấu hình khách sạn), KHÔNG phải tab hộp khách sạn. Nút: Thêm mới, Xuất Excel, Nhập Excel, Danh mục kho (mở màn kho #14), Lịch sử. Ô chọn dòng + menu Hành động (N): Xuất đã chọn · Đặt Sử dụng · Đặt Ngừng sử dụng · Xoá hàng loạt
M2 Thêm / sửa [form-dialog dialog-lg, 3 nhóm] (F-02-11 M2)
M3 Đổi giá, giá nhập và cờ kho [form-dialog dialog-md] (F-02-11 mục Giao diện M5) — quyền Product/EditPricing, có xác nhận
+ các hộp xác nhận theo F-02-11; hộp nhập Excel và bảng kết quả hàng loạt của lõi

── NGUỒN DỮ LIỆU ── (a) Operational, theo khách sạn (HotelId)

── RULE ── theo F-02-11 R-02-11-1…28.

DEV CHỐT
1. CÓ Xuất + Nhập Excel + ô chọn dòng + hàng loạt (R-02-11-25…27); KHÔNG khai listStandard.exclude. Prompt module ghi «không Export / Import» là bản suy ra, không áp.
2. Quyền: Product/Index · Detail · Edit · Delete · Export · EditPricing (Import và bật/tắt hàng loạt dùng Edit; xoá hàng loạt dùng Delete).
3. Màn RIÊNG route product.
4. Màn M2 phức tạp ⇒ HOÃN UI/UX: sinh bản cơ bản theo ux/kinds + control có sẵn, không CSS riêng; ghi nợ UI/UX.
- Quy ước dự án: đọc `_contracts/_architecture/_session/conventions.md` (H1: entity có `HotelId` ⇒ `IHotelScoped` + `HotelScopedRepository`; không `[CategorySql]` / cache danh mục cho entity theo khách sạn).
- Giao diện đã duyệt theo từng chức năng (mục Giao diện); chỗ trái quy tắc mới thêm thì theo quy tắc.
```
