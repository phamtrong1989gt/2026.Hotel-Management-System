# Prep-prompt — Service (#15) — DEV CHỐT 2026-11-22

> Ráp ở Bước 1 của `/gen-module 15` (phỏng vấn + hai câu hỏi làm rõ). Nguồn: `_plan/prompts/15-Service.md` + `_architecture/features/F-02-10-dich-vu.md` + `F-02-12-gan-dich-vu-cau-hinh.md` (đã cập nhật khối «Dev chốt 2026-11-22») + `_session/decisions.md` A-87 / A-88 / Q-75. Tệp này THẮNG prompt module và mục Giao diện cũ của hai chức năng khi lệch.

Module: Main                       (tên module = tên thư mục spec = `Service`; controller chính `Service`; route `api/main/Service`)

Các bảng liên quan:
- Service → (chính; sở hữu) · `HotelServiceBinding` → (sở hữu; khoá `(HotelId, BindingCode)`, KHÔNG `Id`)
- `Hotel` · `PartnerReceipt` · `ServiceType` · `TaxAndServiceCharge` · `Unit` · `Warehouse` → (lookup, external) — chỉ đọc; `Service.ServiceTypeId`, `UnitId`, `WarehouseId` kiểm CÙNG khách sạn (`RequireSameHotelAsync`, A-84); model + repository ĐÃ CÓ (dùng nguyên, KHÔNG sinh lại)
- `ProductsService` (doc-ghi) · `TimeSystem` · `Transaction` (chi-doc) → (lookup, external) — model + EF + repository CHƯA CÓ ⇒ TỰ TẠO (B2; không controller / dịch vụ / DTO); dùng để ĐẾM tham chiếu (DC-12) và nhãn «Chưa gắn sản phẩm»

── DB TABLE ──   (đọc `_architecture/sql-table/`, KHÔNG dán DDL)
Service.sql · HotelServiceBinding.sql · Hotel.sql · PartnerReceipt.sql · ProductsService.sql · ServiceType.sql · TaxAndServiceCharge.sql · TimeSystem.sql · Transaction.sql · Unit.sql · Warehouse.sql
**`CK_Service_TaxRate` đã đổi thành `BETWEEN 0 AND 100` (A-87).**

── DEV CHỐT 2026-11-22 (ghi đè prompt module / Giao diện cũ) ──
1. **Màn Dịch vụ = MÀN RIÊNG** route `service` trong menu «Cấu hình khách sạn» (KHÔNG khung phải trong tab, KHÔNG `SPLIT-OK`): MỘT lưới Dịch vụ của khách sạn đang mở, cột «Loại dịch vụ» có ô lọc ở tiêu đề cột (`select-api`, chọn MỘT — khung chưa có lọc chọn nhiều theo API cho khoá ngoại theo khách sạn, đã báo `_pending`). Mọi bộ cột đổi theo `Nature` của loại BỎ; dùng MỘT bộ cột chung + cột ẩn mặc định cho thuộc tính riêng của từng bản chất.
2. **«Gán dịch vụ cấu hình» = MÀN RIÊNG** route `hotel-service-binding` (menu «Cấu hình khách sạn»): lưới SÁU dòng cố định (`ROOM_DAY` · `ROOM_HOUR` · `EAL_IN` · `EAL_OUT` · `CANCEL_FEE` · `COMPENSATION`), hộp Gán / Đổi, xác nhận Bỏ gán; KHÔNG Excel (6 dòng). ĐẦU màn có ô lọc **Khách sạn** (A-88): danh sách do MÁY CHỦ trả theo quyền (hiện CHỈ khách sạn của vai trò — H1 / A-83; `Q-75` mở); hộp Gán / Đổi có ô Khách sạn CHỌN SẴN theo ô lọc và KHOÁ. Client gửi `hotelId` chỉ như lựa chọn; máy chủ kiểm thuộc tập được phép, khác ⇒ 403 (A-84). Endpoint đọc danh sách khách sạn được phép đặt trong controller của module.
3. **Xuất Excel + Nhập Excel: CÓ** cho màn Dịch vụ (bộ list chuẩn đầy đủ; dev: «buộc phải có nhập xuất excel»). Màn Gán: KHÔNG.
4. **Chọn dòng + hàng loạt: CÓ** — Đặt Sử dụng · Đặt Ngừng sử dụng (có hộp xác nhận đếm tham chiếu, recipe B24) · Xoá hàng loạt · **Đổi thuế suất hàng loạt** · **Đổi phí dịch vụ hàng loạt** (nhập MỘT giá trị 0–100 áp cho mọi dòng đã chọn; quyền RIÊNG cùng nhóm «Đổi giá, thuế, phí» — mỗi action đúng MỘT quyền; chỉ dịch vụ Revenue, dòng Payment bị bỏ qua kèm lý do ở bảng kết quả; MỘT hộp xác nhận nêu số dòng + giá trị mới; nhật ký lô = MỘT dòng tổng kết). Khung chưa chắc có hàng loạt «nhập một giá trị» ⇒ phương án gần nhất TRONG khung + báo `GAPS`.
5. **Thuế suất và Phí dịch vụ: nhập TỰ DO** 0–100, ≤ 2 chữ số thập phân (A-87; vd 10,5 · 5,4), kèm ô «Chọn từ danh mục» lấy GIÁ TRỊ (KHÔNG lưu Id) từ `TaxAndServiceCharge` đang Sử dụng của khách sạn (`Type` Tax cho thuế suất, `ServiceCharge` cho phí) điền vào ô. **BỎ** nút «Mức thuế phí» và «Chọn mức» (M9 thuộc F-02-13, ngoài module). Giữ cảnh báo mềm M7 «mức thuế chưa có trong danh mục» (R-02-10-13). Máy chủ: `TAX_RATE_INVALID` «Thuế suất phải từ 0 đến 100».
6. **Hộp M2 là màn PHỨC TẠP → thiết kế UI/UX HOÃN** (nợ `ui-debt.md`, sinh bản cơ bản theo `ux/kinds`; KHÔNG `pt-ui` lượt này). Cỡ hộp theo `Nature`: nếu khung chỉ cho MỘT cỡ cố định ⇒ `dialog-xl` cho cả hai và ẩn nhóm không áp dụng (báo `GAPS`).
7. Đã duyệt theo mặc định (nhắc, không hỏi lại): hộp **Đổi giá, thuế, phí** (M4 cũ; `dialog-md`) + xác nhận đổi giá (M5 cũ); cảnh báo ngừng sử dụng khi còn tham chiếu (M6 cũ); xác nhận thuế suất (M7); xác nhận Đặt cọc / Hoàn tiền không tiền mặt (M8); `Lịch sử` ở thanh công cụ (nút lõi); xoá chặn khi còn tham chiếu (DC-12).

── MÀN HÌNH ──   (→ /analyst; API DERIVE từ màn)
S1. Danh sách Dịch vụ [list] (F-02-10 M1) — Lọc: Loại dịch vụ (select-api, chọn MỘT) · Trạng thái (chip + cột) · tìm ở tiêu đề cột (Mã, Tên, Đơn vị) · Nút dòng: Sửa (bấm đúp cũng mở), Đổi giá, thuế, phí (chỉ Revenue, quyền riêng) · Nút trang: Thêm dịch vụ, Xuất Excel, Nhập Excel, Lịch sử · Hàng loạt: xem mục 4.
S2. Thêm / Sửa dịch vụ [form-dialog·dual] (F-02-10 M2) — ô theo `Service.sql` (khoá theo R-02-10-…); Loại dịch vụ chọn khi thêm, KHOÁ khi sửa; Giá / Thuế / Phí chỉ đọc khi sửa (đổi bằng S3); Kho xuất chỉ khi `BillType = 1`; ngày hiệu lực chỉ khi `IsDiscountTrans`; Vào tiền mặt KHÔNG chọn sẵn (Payment).
S3. Đổi giá, thuế, phí [form-dialog·dialog-md] (F-02-10 M4) → xác nhận giá cũ → mới (confirm).
S4. Hộp xác nhận: ngừng sử dụng khi còn tham chiếu · thuế suất chưa có trong danh mục · Đặt cọc / Hoàn tiền không tiền mặt · xoá · đổi thuế / phí hàng loạt (confirm).
S5. Hộp Nhập Excel (lõi) cho Dịch vụ.
G1. Gán dịch vụ cấu hình [list cố định 6 dòng] (F-02-12 M1) — ô lọc Khách sạn; nút dòng Gán / Đổi / Bỏ gán; `Lịch sử`.
G2. Hộp Gán / Đổi dịch vụ [form-dialog·dialog-md] (F-02-12 M2) — Khách sạn (khoá), Dịch vụ* (select-api có tìm, chỉ dịch vụ thoả R-02-12-10) + khối chỉ đọc Giá · Thuế · Phí · Giá đã gồm thuế phí.
G3. Xác nhận Bỏ gán [confirm·dialog-md] (F-02-12 M3).

── QUYỀN (mỗi action đúng MỘT quyền — R67/R73; `permission_registry: sso`) ──
`Service/Index · Detail · Edit · Delete · Export · Import · ChangePricing` (+ quyền của màn Gán: tách theo action đọc / ghi); hàng loạt dùng quyền hành động đơn: Đặt Sử dụng / Ngừng sử dụng = `Edit`, Xoá = `Delete`, Đổi thuế / phí hàng loạt = `ChangePricing`. Script SSO `scripts/sql/2026-11-22_sso-072_service.sql` (menu «Dịch vụ» + «Gán dịch vụ cấu hình» trong nhóm `CHKS` «Cấu hình khách sạn»; thứ tự do pt-dev chọn không trùng sso-064…071; dev tự chạy).

── RULE ──
- Nguồn chân lý: các dòng `R-02-10-*` (41) và `R-02-12-*` (19) ở hai tệp chức năng — KHÔNG chép lại, trích mã. Điều khác bản cũ đã nêu ở mục DEV CHỐT.
- Danh mục THEO KHÁCH SẠN (`IHotelScoped`, `HotelScopedRepository`, A-83 / A-84 / A-85): HotelId suy từ vai trò; khoá ngoại tới `ServiceType` / `Unit` / `Warehouse` kiểm cùng khách sạn; KHÔNG `UpdateWhereAsync` / `ExecuteUpdate`; KHÔNG `[CategorySql]` cho entity theo khách sạn.
- Tên: Mã duy nhất theo khách sạn, Tên duy nhất theo khách sạn (`UX_Service_HotelId_Code` / `_Name`) — tự pre-check như Floor (đặc thù, không cần `compositeUnique`).
- Cột trạng thái là `Status` bit (không phải `IsActive`).
- Dùng helper lõi trước khi tự viết (lessons #2): `ListStandard`, `ChangeLogText`, `createCountConfirm` / `createGuardedBulkConfirm`; hàng lọc của lõi dựng khoá `<cột>_find` (lessons #1).

Hint: Service #15 — dịch vụ cụ thể của MỘT khách sạn (Revenue / Payment) + gán dịch vụ cấu hình (sáu mã). Mẫu sống chuẩn: `ServiceType` (ô phụ thuộc, bool bắt buộc — recipe B25), `Warehouse` (tầng 3 batchActions, khoá ô theo dòng), `Floor` (khoá ngoại cha + `ct-select-for-api`), `Zone` (khuôn H1 + list chuẩn đầy đủ).
