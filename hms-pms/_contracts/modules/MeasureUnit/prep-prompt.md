# prep-prompt — MeasureUnit (dev chốt 2026-11-21)

> Ráp bởi `/gen-module 02` từ: prompt `_plan/prompts/02-MeasureUnit.md`, chức năng `_architecture/features/F-01-03-don-vi-tinh.md` (giao diện `[dev duyệt 2026-11-21]`, M1–M5), DDL `_architecture/sql-table/Unit.sql` (+ `Product.sql`, `Service.sql` chỉ đọc), `MODULES.md` §9.2. Dev nói "chốt" (2026-11-21) cho phỏng vấn `/sql-interview` — mọi điểm dưới đây là CHỐT. Mẫu so sánh: `GuestClass` (module #1, đã sinh) — khác ở: ba trường (không Ghi chú / Nổi bật), HAI bảng chi-doc để đếm tham chiếu, và quy tắc xác nhận đổi tên (`ConfirmUnitRename`).

```
Module: MeasureUnit                      (→ sinh vào App.Modules.PMS, moduleName: Main — S1; tên spec = thư mục spec = controller = MeasureUnit; route api/main/MeasureUnit; entity gốc `Unit` — D-02)
Các bảng liên quan:
- Unit → (chính, OWNED — chu-dinh-nghia)       DDL: sql-table/Unit.sql (đọc từ tệp, KHÔNG dán)
- Product → (lookup, external — chi-doc)        DDL: sql-table/Product.sql; model + repository tạo theo B2 (CHƯA có), KHÔNG controller / dịch vụ / DTO; chỉ để ĐẾM tham chiếu `Product.UnitId`
- Service → (lookup, external — chi-doc)        DDL: sql-table/Service.sql; như Product — đếm `Service.UnitId`
- ApplicationUser → Core (lookup, external)     (cột kiểm toán CreatedUser / UpdatedUser)

── DB TABLE ──
sql-table/Unit.sql          (Id, Code, Name, Status + AUD4; UX_Unit_Code, UX_Unit_Name; dữ liệu khởi tạo CAI / CHAI / LON / DEM / GIO / PHAN ở cuối tệp)
sql-table/Product.sql       (chỉ đọc)
sql-table/Service.sql       (chỉ đọc)

── MÀN HÌNH ──                          (đã [dev duyệt 2026-11-21]; chi tiết ở mục Giao diện của F-01-03)
1. Danh sách [list]  (M1, F-01-03)
   Cột: STT · Mã · Tên · Trạng thái · Ngày tạo · Ngày sửa
   Lọc: chip Trạng thái (Tất cả · Sử dụng · Không sử dụng, kèm số đếm); tìm ở TIÊU ĐỀ CỘT (Mã, Tên, Trạng thái) — KHÔNG có ô tìm nhanh riêng (luật L4)
   Sắp xếp mặc định Id giảm dần; phân trang MẶC ĐỊNH 50 dòng, tối đa 100 (R-01-03-18)
   Nút trang: Thêm mới, Lịch sử · Nút dòng: Sửa (bấm đúp cũng mở)
   KHÔNG có: Xuất Excel, Nhập Excel, thao tác hàng loạt
2. Thêm/Sửa [form-dialog·dual, dialog-md]  (M2, F-01-03)
   Field: Mã* (chữ, ≤ 50) · Tên* (chữ, ≤ 100) · Trạng thái (công tắc, bật sẵn)
   Nút: Lưu (chính), Đóng, Xoá (chỉ khi sửa)
3. Xác nhận xoá [confirm, dialog-sm]  (M3)
4. Cảnh báo ngừng sử dụng khi còn tham chiếu [confirm, dialog-md, Xác nhận / Từ chối]  (M4)
5. Cảnh báo đổi tên khi còn tham chiếu [confirm, dialog-md, "Xác nhận đổi tên" / "Từ chối"]  (M5) — nội dung nêu tổng N và số theo từng bảng (Service, Product)

── NGUỒN DỮ LIỆU ──
(a) Operational (mặc định) — danh mục DÙNG CHUNG, KHÔNG có HotelId (A-10, BR-M01-015)

── RULE (nghiệp vụ) ──
- Status = classification toggle (Sử dụng / Không sử dụng), KHÔNG phải lifecycle. Đổi true → false rồi Lưu: đếm tham chiếu (DC-12: `Service.UnitId` + `Product.UnitId`); đếm > 0 ⇒ cảnh báo "Bản ghi đang được N bản ghi khác sử dụng" kèm số từng bảng (M4), chỉ ghi khi người dùng xác nhận (R-01-03-8). Bản ghi Ngừng sử dụng bị ẩn khỏi ô chọn tạo mới ở module khác (R-01-03-7).
- Xoá: đếm tham chiếu trước; > 0 ⇒ chặn "Không thể xoá vì đã có N bản ghi khác sử dụng", chỉ cho Ngừng sử dụng; = 0 ⇒ xác nhận rồi xoá thật (R-01-03-9, R-01-03-10).
- ĐỔI TÊN (khác GuestClass): sửa `Name` (giá trị sau khi bỏ khoảng trắng đầu/cuối khác giá trị đang lưu; chỉ đổi hoa-thường hay dấu cũng tính là đổi) khi đơn vị còn bản ghi tham chiếu ⇒ cảnh báo M5 (R-01-03-11). Lệnh Sửa mang tham số `ConfirmUnitRename` (bit, ĐẦU VÀO của lệnh, KHÔNG lưu ở `Unit`, mặc định false): máy chủ TỪ CHỐI đổi `Name` của đơn vị còn tham chiếu khi tham số ≠ true, kể cả gọi thẳng API — mã lỗi UNIT_RENAME_UNCONFIRMED, câu "Đơn vị tính đang được sử dụng, cần xác nhận đổi tên", không ghi (R-01-03-12). Một lần Lưu vừa đổi tên vừa tắt Trạng thái: hộp M5 hiện TRƯỚC hộp M4; từ chối ở hộp nào cũng không ghi gì (R-01-03-13).
- Code: nhập tay (MANUAL), SỬA ĐƯỢC sau khi tạo (EDITABLE — R-01-03-6, BR-M01-008; nơi khác tham chiếu theo Id). Bắt buộc, ≤ 50, bỏ khoảng trắng đầu/cuối, chỉ chữ không dấu / số / `_` / `-` (R-01-03-1).
- Code và Name duy nhất VĨNH VIỄN trong hệ thống, không phân biệt hoa thường, tính cả bản ghi Ngừng sử dụng (R-01-03-3, R-01-03-4); trùng ⇒ lỗi dưới đúng ô "Mã đã tồn tại" / "Tên đã tồn tại" (R-01-03-5).
- Dữ liệu khởi tạo CAI / CHAI / LON / DEM / GIO / PHAN là bản ghi thường (R-01-03-14); do SCRIPT cài đặt nạp (R-01-03-19), KHÔNG do màn hình tạo.
- Nhật ký: adm.Log một dòng mỗi trường đổi (A-67). Sau Lưu: đóng hộp thoại, nạp lại danh sách (UI-01-03-3).
- listStandard: `exclude: [export, import]` (R83 chỉ nhận tập con của {export, import}) + `reason` — SRS MOD-01 không có xuất / nhập file (UI-01-03-2, dev duyệt 2026-11-21; LS3w sẽ WARN vì tắt export — đã có dev duyệt) + `pageSize: { default: 50, max: 100 }` (khoá LS8 của r83 — R-01-03-18; spec-lint kiểm; FE đọc `default` → accessor `defaultPageSize`; BE đọc `default` + `max` → `NormalizePageSize`). KHÔNG có thao tác hàng loạt: không khai `colSelect` / `BatchDelete` / `exportSelectedBulk` (không phải giá trị của `exclude`). Tìm ở tiêu đề cột thay ô tìm nhanh (UI-01-03-1, luật L4).
- Quyền: MeasureUnit/Index · Detail · Edit · Delete (KHÔNG Export / Import).

Hint: Danh mục dùng chung đơn giản (3 cột nghiệp vụ + AUD4) nhưng có luật xác nhận đổi tên (ConfirmUnitRename) và đếm tham chiếu HAI bảng; phép thử thứ hai của bộ sinh S1 (chỉ THÊM theo entity vào App.Modules.PMS). Product / Service chỉ là bảng chi-doc để đếm tham chiếu.
```
