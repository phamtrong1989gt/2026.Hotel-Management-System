# prep-prompt — StockTransfer (dev chốt 2026-11-28)

> Ráp ở Bước 1 của `/gen-module 33 36 40` từ: prompt `_plan/prompts/40-StockTransfer.md`, chức năng `F-12-07-chuyen-kho` (R-12-07-1…31, nguồn chuẩn của quy tắc và giao diện; đã sửa theo A-100), DDL ở `_architecture/sql-table/`. Dev nói «chốt hết theo đề xuất» (2026-11-28) — mọi mục DEV CHỐT là CHỐT (đã chép sang `_session/decisions.md`).

```
Module: StockTransfer   (moduleName: Main; spec = thư mục = controller = StockTransfer; route api/main/StockTransfer; FE features/main/stock-transfer; entity gốc StockTransfer)
Các bảng liên quan:
- StockTransfer → (chính, OWNED)          sql-table/StockTransfer.sql (model + repository ĐÃ CÓ — dùng nguyên; chỉ thêm phần thiếu)
- StockMovement → (external, đọc-ghi: INSERT hai dòng; SELECT cộng tồn)
- Product, Warehouse, Unit, TimeSystem, Hotel → (lookup, external — chỉ đọc)
- CommandRequest → (external, đọc-ghi theo RequestId)

── MÀN HÌNH ──
M1 Danh sách phiếu [list, chỉ đọc] — màn đứng riêng, mục menu riêng; không chip trạng thái; cột tác vụ chỉ «Xem»; nút «Chuyển kho»
M2 Hộp «Chuyển kho» [form-dialog dialog-lg, 2 nhóm]
M3 Hộp xem phiếu [detail-dialog dialog-lg, chỉ đọc, footer Đóng] kèm bảng hai dòng sổ kho

── NGUỒN DỮ LIỆU ── (a) Operational, theo khách sạn (HotelId)

── RULE ── theo F-12-07 R-12-07-1…31 và bảng «Ngoại lệ & mã lỗi».

DEV CHỐT
1. KHÔNG Xuất / Nhập Excel, KHÔNG ô chọn dòng / hàng loạt, KHÔNG Lịch sử, KHÔNG Sửa / Xoá (khai listStandard.exclude). Prompt module ghi quyền Export là bản suy ra, không áp.
2. Quyền: StockTransfer/Index · Detail · Create.
3. Màn đứng riêng, mục menu riêng; chỉ nút «Chuyển kho» của chính màn (lối từ F-12-01, F-12-02 làm sau).
4. EV-13 phát bằng IEventPublisher trong tiến trình, trong giao dịch, trước commit (A-100). Chưa có bên nhận.
5. Hộp M2 phức tạp ⇒ HOÃN UI/UX: sinh bản cơ bản theo ux/kinds + control có sẵn, không CSS riêng; ghi nợ.
```
- Quy ước dự án: đọc `_contracts/_architecture/_session/conventions.md` (H1: entity có `HotelId` ⇒ `IHotelScoped` + `HotelScopedRepository`; không `[CategorySql]` / cache danh mục cho entity theo khách sạn).
- Khoá TX-28 (R-12-07-17): khoá chia sẻ `TimeSystem` trước tiên, rồi khoá độc quyền hàng `Product`; chờ tối đa `Hotel.GateRunTimeoutSeconds` (mặc định 60) + 5 giây ⇒ `ERR-BUSY`. Mã PMS CHƯA có chỗ nào khoá hàng kiểu này ⇒ tìm cơ chế lõi / module đã sinh trước; không có thì làm ở repository của module và báo GAP.
- CSDL dev hiện KHÔNG có dòng `TimeSystem` ⇒ nút Lưu khoá cho tới khi khách sạn có ngày hệ thống (đúng R-12-07-24, không phải lỗi).
