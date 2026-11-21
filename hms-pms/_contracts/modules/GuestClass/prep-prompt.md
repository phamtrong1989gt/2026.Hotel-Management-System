# prep-prompt — GuestClass (dev chốt 2026-11-21)

> Ráp bởi `/gen-module 01` từ: prompt `_plan/prompts/01-GuestClass.md`, chức năng `_architecture/features/F-01-02-hang-khach.md` (giao diện `[dev duyệt 2026-11-21]`, M1–M4), DDL `_architecture/sql-table/GuestClass.sql`, `MODULES.md` §9.1. Dev nói "chốt" (2026-11-21) cho phỏng vấn `/sql-interview` — mọi điểm dưới đây là CHỐT.

```
Module: GuestClass                       (→ sinh vào App.Modules.PMS, moduleName: Main — S1; tên spec = thư mục spec = controller = GuestClass; route api/main/GuestClass)
Các bảng liên quan:
- GuestClass → (chính, OWNED — chu-dinh-nghia)    DDL: sql-table/GuestClass.sql (đọc từ tệp, KHÔNG dán)
- Customer → (lookup, external — chi-doc)          DDL: sql-table/Customer.sql; model + repository tạo theo B2 (CHƯA có), KHÔNG controller / dịch vụ / DTO; chỉ để ĐẾM tham chiếu `Customer.GuestClassId` (DC-12)
- ApplicationUser → Core (lookup, external)         (cột kiểm toán CreatedUser / UpdatedUser)

── DB TABLE ──
sql-table/GuestClass.sql          (Id, Code, Name, Note, IsHighlighted, Status + AUD4; UX_GuestClass_Code, UX_GuestClass_Name; dữ liệu khởi tạo THUONG / VIP / VVIP ở cuối tệp)
sql-table/Customer.sql            (chỉ đọc)

── MÀN HÌNH ──                          (đã [dev duyệt 2026-11-21]; chi tiết ở mục Giao diện của F-01-02)
1. Danh sách [list]  (M1, F-01-02)
   Cột: STT · Mã · Tên · Ghi chú (cắt, rê chuột xem đủ) · Nổi bật (dấu ✓) · Trạng thái · Ngày tạo · Ngày sửa
   Lọc: chip Trạng thái (Tất cả · Sử dụng · Không sử dụng, kèm số đếm); tìm ở TIÊU ĐỀ CỘT (Mã, Tên, Trạng thái) — KHÔNG có ô tìm nhanh riêng (luật L4)
   Sắp xếp mặc định Id giảm dần; phân trang 50 dòng
   Nút trang: Thêm mới, Lịch sử · Nút dòng: Sửa (bấm đúp cũng mở)
   KHÔNG có: Xuất Excel, Nhập Excel, thao tác hàng loạt
2. Thêm/Sửa [form-dialog·dual, dialog-md]  (M2, F-01-02)
   Field: Mã* (chữ, ≤ 50) · Tên* (chữ, ≤ 200) · Ghi chú (nhiều dòng, ≤ 2000) · Nổi bật (công tắc, tắt sẵn) · Trạng thái (công tắc, bật sẵn)
   Nút: Lưu (chính), Đóng, Xoá (chỉ khi sửa)
3. Xác nhận xoá [confirm, dialog-sm]  (M3)
4. Cảnh báo ngừng sử dụng khi còn tham chiếu [confirm, dialog-md, Xác nhận / Từ chối]  (M4)

── NGUỒN DỮ LIỆU ──
(a) Operational (mặc định) — danh mục DÙNG CHUNG, KHÔNG có HotelId (A-10, BR-M01-015)

── RULE (nghiệp vụ) ──
- Status = classification toggle (Sử dụng / Không sử dụng), KHÔNG phải lifecycle. Đổi true → false rồi Lưu: đếm tham chiếu (DC-12); đếm > 0 ⇒ cảnh báo "Bản ghi đang được N bản ghi khác sử dụng" (M4), chỉ ghi khi người dùng xác nhận (R-01-02-8). Bản ghi Ngừng sử dụng bị ẩn khỏi ô chọn tạo mới ở module khác (R-01-02-7).
- Xoá: đếm tham chiếu trước; > 0 ⇒ chặn "Không thể xoá vì đã có N bản ghi khác sử dụng", chỉ cho Ngừng sử dụng; = 0 ⇒ xác nhận rồi xoá thật (R-01-02-9, R-01-02-13: `Customer.GuestClassId`).
- Code: nhập tay (MANUAL), SỬA ĐƯỢC sau khi tạo (EDITABLE — R-01-02-6, BR-M01-008; nơi khác tham chiếu theo Id). Bắt buộc, ≤ 50, bỏ khoảng trắng đầu/cuối, chỉ chữ không dấu / số / `_` / `-` (R-01-02-1).
- Code và Name duy nhất VĨNH VIỄN trong hệ thống, không phân biệt hoa thường, tính cả bản ghi Ngừng sử dụng (R-01-02-3, R-01-02-4); trùng ⇒ lỗi dưới đúng ô "Mã đã tồn tại" / "Tên đã tồn tại" (R-01-02-5).
- IsHighlighted = cờ nổi bật (bit, mặc định false), công bố cho module khác (VW-10); MOD-01 chỉ lưu — banner thuộc MOD-06 (R-01-02-12).
- Hạng khách KHÔNG ảnh hưởng giá (R-01-02-11). Dữ liệu khởi tạo THUONG / VIP / VVIP là bản ghi thường (R-01-02-14).
- Nhật ký: adm.Log một dòng mỗi trường đổi (A-67). Sau Lưu: đóng hộp thoại, nạp lại danh sách (UI-01-02-3).
- listStandard: `exclude: [export, import]` (R83 chỉ nhận tập con của {export, import}) + `reason` — SRS MOD-01 không có xuất / nhập file (UI-01-02-2, dev duyệt 2026-11-21; LS3w sẽ WARN vì tắt export — đã có dev duyệt). KHÔNG có thao tác hàng loạt: không khai `colSelect` / `BatchDelete` / `exportSelectedBulk` (không phải giá trị của `exclude`). Tìm ở tiêu đề cột thay ô tìm nhanh (UI-01-02-1, luật L4).
- Quyền: GuestClass/Index · Detail · Edit · Delete (KHÔNG Export / Import).

Hint: Danh mục dùng chung đơn giản nhất của PMS (6 cột nghiệp vụ + AUD4); phép thử S1 (bộ sinh chỉ THÊM theo entity vào App.Modules.PMS). Customer chỉ là bảng chi-doc để đếm tham chiếu.
```
