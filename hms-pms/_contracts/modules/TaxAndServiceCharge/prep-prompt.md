# Prep-prompt — TaxAndServiceCharge (#17) — DEV CHỐT 2026-11-23

> Ráp ở Bước 1 của `/gen-module 17 18 25` (dev: «hốt hết theo đề xuất»). Nguồn: `_plan/prompts/17-TaxAndServiceCharge.md` + `_architecture/features/F-02-13-thue-va-phi.md` + `_architecture/_session/decisions.md` **A-92** (+ A-87 về thuế suất của Service). Tệp này THẮNG prompt module và mục Giao diện cũ khi lệch. Chức năng đã có khối chú thích «Giai đoạn bộ sinh #17».

Module: Main                       (MỘT module / MỘT thư mục spec `TaxAndServiceCharge`; controller chính `TaxAndServiceCharge`; route `api/main/TaxAndServiceCharge`)

Các bảng liên quan:
- `TaxAndServiceCharge` → (chính; sở hữu — model + EF + repository ĐÃ CÓ từ #15; dùng nguyên, CHỈ THÊM phương thức; kiểm `IHotelScoped` / `HotelScopedRepository`, chưa có thì chuyển như #15 đã làm cho `Service`)
- `Hotel` → (lookup, external) — ĐÃ CÓ; đọc `DefaultTaxRate` / `DefaultServiceCharge` để nhận ra mức mặc định

── DB TABLE ──   (đọc `_architecture/sql-table/`, KHÔNG dán DDL)
TaxAndServiceCharge.sql · Hotel.sql

── DEV CHỐT 2026-11-23 (ghi đè prompt module / Giao diện cũ; chi tiết ở A-92) ──
1. **MÀN RIÊNG** route `tax-and-service-charge` (menu «Cấu hình khách sạn», nhóm `CHKS`): lưới `list` + hộp thêm / sửa `dialog-md` + xác nhận xoá. KHÔNG hộp mở từ khung dịch vụ, KHÔNG «Chọn nhanh» (Service #15 đã có «Chọn từ danh mục»; dev đã bỏ nút «Mức thuế phí» / «Chọn mức»).
2. **GIỮ** thuế (Type 0) chỉ 0 / 5 / 8 / 10 (R-02-13-3, D92; thông điệp «Thuế suất chỉ nhận 0, 5, 8 hoặc 10») và phí dịch vụ (Type 1) 0–100 ≤ 2 chữ số thập phân (R-02-13-4); KHÔNG nới thuế tự do. Ô Mức: Loại = Thuế ⇒ ô chọn 0% · 5% · 8% · 10%; Loại = Phí dịch vụ ⇒ ô số; đổi Loại ⇒ ô Mức làm trống (UI-02-13). CK của DDL là lưới an toàn, máy chủ vẫn kiểm trước.
3. **Danh sách chuẩn ĐẦY ĐỦ:** Xuất Excel · Nhập Excel (hộp lõi; cột Loại · Mức (%); cặp (Type, Percentage) trùng ⇒ lỗi dòng) · ô chọn dòng + hàng loạt Đặt Sử dụng / Ngừng sử dụng / Xoá. Số tham chiếu LUÔN 0 (R-02-13-8, không khoá ngoại) ⇒ xoá chỉ cần xác nhận thường (không hộp đếm B24). Mức ĐANG LÀ MẶC ĐỊNH của khách sạn (cặp Type + Percentage = `Hotel.DefaultTaxRate` / `DefaultServiceCharge`) KHÔNG xoá / ngừng / đổi Loại hay Mức được (R-02-13-10): ô khoá thật + ghi chú, nút Xoá ẩn; hàng loạt báo từng dòng «Mức này đang là mức … mặc định của khách sạn». Nhận ra mức mặc định bằng HÀM THUẦN có test.
4. Không tìm theo mã / tên (bảng không có `Code`, `Name`); lọc Loại + Trạng thái; sắp Loại rồi Mức tăng dần; 50 dòng, tối đa 100 (R-02-13-15); pill nhỏ «Mặc định của khách sạn» ở dòng tương ứng; nút `Lịch sử` (lõi).
5. Mọi màn ĐƠN GIẢN (M2 ba ô) ⇒ KHÔNG nợ UI/UX, KHÔNG `ui-debt.md`; sinh theo `ux/kinds`; KHÔNG CSS riêng.

── MÀN HÌNH ──   (→ /analyst; API DERIVE từ màn)
T1. Danh sách Mức thuế phí [list] — lọc chip Trạng thái + ô lọc Loại; cột STT · Loại (pill) · Mức (%) · Trạng thái · Ngày tạo · Ngày sửa; nút trang Thêm mới · Xuất Excel · Nhập Excel · Lịch sử; hàng loạt như mục 3.
T2. Hộp thêm / sửa [form-dialog·dual·dialog-md] — Loại* · Mức (%)* · Trạng thái (bật sẵn); Xoá chỉ khi sửa.
T3. Xác nhận xoá [confirm·dialog-sm] — «Xoá mức thuế phí?»; thân nêu «Dịch vụ đã dùng mức này giữ nguyên số phần trăm đã lưu».
T4. Hộp Nhập Excel (lõi).

── QUYỀN (mỗi action đúng MỘT quyền — R67/R73; `permission_registry: sso`) ──
`TaxAndServiceCharge/Index · Detail · Edit · Delete · Export · Import(=Edit)`; hàng loạt dùng quyền hành động đơn (Đặt Sử dụng / Ngừng = `Edit`, Xoá = `Delete`). Script SSO `scripts/sql/2026-11-23_sso-075_tax-and-service-charge.sql` (menu «Mức thuế phí» trong nhóm `CHKS`; sau `sso-074`; dev tự chạy).

── RULE ──
- Nguồn chân lý: các dòng `R-02-13-*` (16) — KHÔNG chép lại, trích mã. Đối chiếu R-… TRƯỚC khi viết spec (lessons #4).
- Danh mục THEO KHÁCH SẠN (`IHotelScoped`; A-83 / A-84 / A-85): `HotelId` suy từ vai trò; `HotelId` bất biến; KHÔNG `UpdateWhereAsync` / `ExecuteUpdate`; nhật ký đổi giá trị MỘT dòng mỗi trường cũ → mới (A-67).
- Dùng helper lõi trước khi tự viết (lessons #2): `ListStandard`, `ChangeLogText`, `ToDisplayName`, `StatusCountBuilder` (chip), `IExportRowsEnricher` nếu `export.json` có cột tra cứu (lessons #11), `createCountConfirm` / `createGuardedBulkConfirm` (lessons #5); hàng lọc dựng khoá `<cột>_find` (lessons #1); đếm test bằng filter có dấu chấm cuối (lessons #10); lệnh Sửa có bool / enum: nullable + `[Required]` (lessons #13); hàng loạt «nhập một giá trị» khoá idempotency mang giá trị (lessons #12).
- **Tra cứu rẻ:** xem mẫu bằng `module-outline.mjs` (mặc định `--budget 14` KB); tìm kiếm bằng `code-find.mjs` (trần 30 dòng) thay `grep -rn`; tệp chức năng đọc theo mục bằng `feature-section.mjs <F-NN-NN> --for be|fe`; tóm tắt sinh từ mã: `be-core-api.md` · `fe-platform-api.md` · `fe-control-inputs.md`; GỘP các lệnh độc lập vào MỘT lượt.
- Mẫu: `Zone` (khuôn H1 + list chuẩn + hàng loạt + enum Type), `ServiceType` / `Floor` nếu cần ô phụ thuộc.

Hint: TaxAndServiceCharge #17 — danh mục mức thuế / phí dịch vụ của MỘT khách sạn (chỉ đầu vào chọn nhanh; công thức tính ở MOD-08).
