# prep-prompt — Warehouse (dev chốt 2026-11-22)

> Ráp bởi `/gen-module 04 09 14` từ: prompt `_plan/prompts/14-Warehouse.md`, chức năng `_architecture/features/F-02-16-danh-muc-kho.md` (giao diện `[dev duyệt 2026-11-21]`; quy tắc R-02-16-1…19 là NGUỒN ĐẦY ĐỦ — dưới đây chỉ nêu điểm then chốt), DDL `_architecture/sql-table/*.sql`, quy ước dự án `_architecture/_session/conventions.md`. Dev nói «Đồng ý và ko có xuất nhập excel» (2026-11-22).

## DEV CHỐT 2026-11-22 (khác tệp chức năng / prompt module — nêu ở «KHÁC VỚI BẢN DEV ĐÃ OK»)
1. **Vị trí màn = MÀN RIÊNG trong menu «Cấu hình khách sạn»** (route FE `warehouse`, M1 là MÀN LƯỚI — KHÔNG hộp `dialog-lg` mở từ nút «Danh mục kho» ở tab 7 của hộp khách sạn như UI-02-16-1) — cùng quyết định #8 / #10 / #13; hộp nhúng làm ở «phần 2» của Hotel (#7).
2. **KHÔNG Xuất Excel, KHÔNG Nhập Excel** (dev 2026-11-22: «ko có xuất nhập excel») ⇒ `listStandard.exclude: [export, import]` (lý do: dev chốt tường minh 2026-11-22; trái luật A-81 «SRS không đòi ≠ cấm» nhưng dev đã nói rõ ⇒ được tắt); KHÔNG endpoint `Export` / `ImportTemplate` / `Import`, KHÔNG nút Xuất / Nhập ở M1, KHÔNG menu «Xuất đã chọn», KHÔNG màn M5 Nhập Excel, KHÔNG `Export/{Entity}/export.json`, KHÔNG quyền `Export`. CÒN: ô chọn dòng + hàng loạt (Đặt Sử dụng · Đặt Ngừng sử dụng · Xoá hàng loạt, mục phá huỷ cuối) — dev «Đồng ý» bản tóm tắt 2026-11-22 có hàng loạt. (UI-02-16-5 / điểm chung C3 cũng «không có».)
3. **Cột trạng thái là `IsActive`** (R-02-16-10, đúng DDL), KHÔNG `Status`: DTO / lệnh / lưới / bộ lọc chip gọi `IsActive`; spec ghi rõ để khung (mặc định giả định `Status`) không sinh sai — lệch khung ⇒ `GAPS` + ghi `_pending`, KHÔNG đổi DDL.
4. **Kho chính (`KHO_CHINH`)**: mã dành riêng (R-02-16-5); `Code` KHOÁ (không sửa), `Name` sửa được; KHÔNG Ngừng sử dụng, KHÔNG xoá (R-02-16-8) — hộp Sửa: ô Mã + công tắc khoá thật (disabled) kèm lý do, ẨN nút Xoá, pill «Kho mặc định» ở dòng (UI-02-16-2); kho khác KHÔNG được dùng mã `KHO_CHINH` (kể cả `kho_chinh`). Hàng loạt: dòng Kho chính BỊ CHẶN (không đổi Status / không xoá) và ghi rõ; nhập Excel không có (bỏ).
5. Kho thường Ngừng sử dụng kiểm theo thứ tự (R-02-16-11): (a) Kho chính ⇒ chặn; (b) là kho xuất của ≥ 1 `Service` đang Status true ⇒ chặn «Kho đang là kho xuất của dịch vụ [Code]; hãy đổi kho của dịch vụ trước», liệt kê TỐI ĐA 10 mã dịch vụ dạng nhãn ngay trong hộp sửa (UI-02-16-3, KHÔNG liên kết điều hướng); (c) DC-12 đếm (`Service`, `TransactionItem`, `StockMovement`, `StockCount`, `StockTransfer`) > 0 ⇒ cảnh báo M4 nêu số theo từng bảng + dòng nhắc chuyển tồn (UI-02-16-4).
6. UI/UX: M2 đơn giản (3 ô, 1 nhóm) ⇒ KHÔNG có nợ UI/UX.

```
Module: Warehouse                    (→ sinh vào App.Modules.PMS, moduleName: Main — S1; tên spec = thư mục spec = controller = Warehouse; route api/main/Warehouse; entity gốc `Warehouse`)
Các bảng liên quan:
- Warehouse → (chính, OWNED — chu-dinh-nghia)  DDL: sql-table/Warehouse.sql (đọc từ tệp, KHÔNG dán) — model + EF + repository ĐÃ CÓ (Hotel #7 tạo cho K77 «Kho chính»): DÙNG NGUYÊN, KHÔNG ghi đè; chỉ THÊM service / controller / DTO / test (+ hàm đọc nếu cần, chỉ THÊM)
- Service → (lookup, external — chi-doc)  DDL: sql-table/Service.sql — model + repository ĐÃ CÓ (module #13 ServiceType đã thêm `CountByServiceTypeAsync`): dùng nguyên; THÊM hàm đọc `CountByWarehouseAsync` (+ lấy ≤ 10 mã dịch vụ đang Status true có `WarehouseId` = kho) vào `IServiceRepository` / `ServiceRepository` — chỉ THÊM, không đổi thành viên khác (viết lại bằng `ScopedQueryAsync` khi #15 Service thành `IHotelScoped`)
- StockCount → (lookup, external — chi-doc)  DDL: sql-table/StockCount.sql — CHƯA có: tạo model + repository theo B2, KHÔNG controller / dịch vụ / DTO; CHỈ để đếm `WarehouseId` (DC-12)
- StockMovement → (lookup, external — chi-doc)  DDL: sql-table/StockMovement.sql — như trên
- StockTransfer → (lookup, external — chi-doc)  DDL: sql-table/StockTransfer.sql — như trên (kho nguồn / kho đích: đếm cả hai cột nếu DDL có)
- TransactionItem → (lookup, external — chi-doc)  DDL: sql-table/TransactionItem.sql — như trên
- ApplicationUser → Core (lookup, external) (CreatedUser / UpdatedUser)

── DB TABLE ──
sql-table/Warehouse.sql  (Id, HotelId, Code ≤ 50, Name ≤ 200, IsActive + AUD4; UX_Warehouse_HotelId_Code, UX_Warehouse_HotelId_Name)
sql-table/Service.sql · StockCount.sql · StockMovement.sql · StockTransfer.sql · TransactionItem.sql  (chỉ đọc)

── MÀN HÌNH ──                          (đã [dev duyệt 2026-11-21]; chi tiết ở mục Giao diện của tệp chức năng; M6 = hộp chuẩn của khung, mẫu #8 / #10 / #13)
1. Danh sách [list]  (M1, F-02-16) — MÀN RIÊNG (route `warehouse`)
   Cột: ô chọn dòng (colSelect, ĐẦU TIÊN) · STT · Mã (Kho chính kèm pill «Kho mặc định») · Tên · Trạng thái (cột icon `cell: status`, `preset: active`, `find: bool`, cột dữ liệu = `IsActive`) · Ngày tạo · Ngày sửa
   Lọc: chip Trạng thái (Tất cả · Sử dụng · Ngừng sử dụng, kèm số đếm); tìm ở TIÊU ĐỀ CỘT (Mã, Tên); sắp xếp mặc định `Code` tăng dần (R-02-16-19); phân trang 50 / tối đa 100
   Nút trang: Thêm mới, Lịch sử (KHÔNG Xuất / Nhập) · Nút dòng: Sửa; Xoá = nút Xoá ở footer hộp Sửa (ẨN với Kho chính)
   Chọn dòng ⇒ menu "Hành động (N)": Đặt Sử dụng · Đặt Ngừng sử dụng · Xoá hàng loạt (KHÔNG «Xuất đã chọn»); dòng Kho chính + dòng là kho xuất của dịch vụ đang dùng ⇒ BỊ CHẶN theo dòng (kết quả hàng loạt nêu lý do)
2. Thêm/Sửa [form-dialog·dual, dialog-md]  (M2, F-02-16) — Mã* (≤ 50; khoá ở Kho chính) · Tên* (≤ 200) · Trạng thái (công tắc `IsActive`, bật sẵn; khoá ở Kho chính); 3 ô < 5 ⇒ MỘT khối form không tiêu đề nhóm; Kho chính: `g-note` «Kho chính là kho mặc định: mã không đổi được, không ngừng sử dụng, không xoá»
3. Xác nhận xoá [confirm, dialog-sm] (M3) · 4. Cảnh báo ngừng sử dụng khi còn tham chiếu [confirm, dialog-md, Xác nhận / Từ chối] (M4) nêu số theo từng bảng (Dịch vụ n · Giao dịch n · Biến động kho n · Kiểm kê n · Chuyển kho n) · 6. Xác nhận đặt Ngừng sử dụng hàng loạt (M6); (BỎ M5 Nhập Excel)

── NGUỒN DỮ LIỆU ──
(a) Operational — THEO KHÁCH SẠN: `Warehouse` có cột `HotelId` ⇒ `IHotelScoped`, repository kế thừa `HotelScopedRepository<,>` (đã có); `HotelId` suy từ vai trò, KHÔNG client gửi; Id khách sạn khác ⇒ 403 (A-84 §3). KHÔNG `[CategorySql]` / `ICategoryCacheService`. Danh sách chọn kho của module khác (VW-07, R-02-16-16) = việc của module dùng (#15 Service, MOD-08, MOD-12) — module này KHÔNG làm ô chọn cho họ ngoài DTO rút gọn nếu spec cần.

── RULE (nghiệp vụ) ──   (nguồn đầy đủ: R-02-16-1…19 ở tệp chức năng — dưới đây là các điểm then chốt)
- Mọi truy vấn / lệnh mang `HotelId`; không đổi sau khi tạo (R-02-16-1). Code ≤ 50, Name ≤ 200 bắt buộc, bỏ khoảng trắng (R-02-16-2); `Code` và `Name` duy nhất theo HotelId, không phân biệt hoa thường, tính cả Ngừng sử dụng (R-02-16-3); mã / tên của kho đã XOÁ thật dùng lại được, của kho chỉ Ngừng sử dụng thì không (R-02-16-4).
- `KHO_CHINH` dành riêng (R-02-16-5); Kho chính do Hotel K77 tạo (R-02-16-6 — KHÔNG làm lại ở module này); Kho chính: Code khoá, Name sửa được, KHÔNG ngừng / xoá (R-02-16-8); kho thường sửa Code / Name được, tham chiếu theo Id (R-02-16-9).
- Ngừng sử dụng theo thứ tự (a) Kho chính (b) kho xuất của Service đang dùng (c) DC-12 > 0 ⇒ cảnh báo (R-02-16-11, -12); bật lại làm được ngay (R-02-16-13); Xoá: DC-12 trước, > 0 ⇒ chặn IN_USE; = 0 ⇒ xác nhận rồi xoá; Kho chính không xoá (R-02-16-14). Module CHỈ lưu danh mục kho: KHÔNG ghi StockMovement / StockCount / StockTransfer / TransactionItem, KHÔNG tính tồn, KHÔNG phát sự kiện (R-02-16-15).
- Bốn cột kiểm toán + nhật ký `adm.Log` MỘT dòng mỗi trường (A-67); hàng loạt = MỘT dòng tổng kết. Hộp M6 theo MỘT cách thống nhất của PMS (đếm CẢ dòng sẽ bị chặn + «sẽ bị chặn (…)» — `createGuardedBulkConfirm` + `blockedBy` / `lineParams` như Zone #8; dòng chặn = Kho chính hoặc kho xuất của Service đang dùng).
- Quyền: Warehouse/Index · Detail · Edit · Delete (KHÔNG Export). Script SSO `scripts/sql/2026-11-22_sso-071_warehouse.sql` — nhóm menu `CHKS` đã có; KHÔNG chạy SQL.
- listStandard: `exclude: [export, import]` (dev chốt 2026-11-22) + `pageSize: { default: 50, max: 100 }`; bulk: Delete · Activate · Deactivate; `CountReferences` / `CountReferencesBatch` theo khuôn #8 / #10 / #13.
- Danh sách SSO: nhóm menu, icon, thứ tự do script `sso-071` quyết theo mẫu các module cùng nhóm (điều phối chốt, ghi `decisions.md`).
```
