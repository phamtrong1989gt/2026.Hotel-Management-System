# prep-prompt — AdvancedNote (dev chốt 2026-11-21)

> Ráp bởi `/gen-module 04` từ: prompt `_plan/prompts/04-AdvancedNote.md`, chức năng `_architecture/features/F-01-05-ghi-chu-nang-cao.md` (giao diện `[dev duyệt 2026-11-21]`, M1–M2 + M5–M6; quy tắc R-01-05-1…R-01-05-23), DDL `_architecture/sql-table/AdvancedNote.sql` (+ `RoomAdvancedNote.sql` chỉ đọc), enum `EAdvancedNoteType` (`_architecture/enums.md`), `MODULES.md` §9.4. Dev nói "chốt" (2026-11-21; rồi "chốt hết nhé") cho phỏng vấn `/sql-interview` — mọi điểm dưới đây là CHỐT. Mẫu so sánh: `BookingStatus` (#3, cùng khuôn: CÓ Xuất / Nhập Excel + ô chọn dòng + menu hàng loạt). KHÁC #3: (1) có cột `Type` (ô chọn, cho trống) + lọc theo Loại; (2) có nút "Lưu và tạo mới tiếp" khi THÊM (R-01-05-13); (3) KHÔNG có dữ liệu khởi tạo; (4) chi-doc là `RoomAdvancedNote` (khoá chính ghép RoomId + AdvancedNoteId) — đếm theo `AdvancedNoteId`.

## DEV CHỐT 2026-11-22 (ĐÈ lên mọi dòng bên dưới nói Xuất / Nhập Excel — nêu ở «KHÁC VỚI BẢN DEV ĐÃ OK»)
1. **KHÔNG Xuất Excel, KHÔNG Nhập Excel** (dev: «Đồng ý và ko có xuất nhập excel») ⇒ `listStandard.exclude: [export, import]` (lý do: dev chốt tường minh 2026-11-22; đảo UI-01-05-2 đã duyệt 2026-11-21): KHÔNG endpoint `Export` / `ImportTemplate` / `Import`, KHÔNG nút Xuất / Nhập ở M1, KHÔNG menu «Xuất đã chọn», KHÔNG màn M5, KHÔNG `Export/AdvancedNote/export.json`, KHÔNG quyền `Export`, KHÔNG `AdvancedNoteImportService`. R-01-05-19 và R-01-05-20 của `F-01-05` KHÔNG sinh mã. CÒN: ô chọn dòng + hàng loạt (Đặt Sử dụng · Đặt Ngừng sử dụng · Xoá hàng loạt, mục phá huỷ cuối).
2. **Vị trí màn = màn riêng** route FE `advanced-note`; danh mục DÙNG CHUNG (không `HotelId`) — cùng khuôn #1 / #2 / #3. Cột Trạng thái là cột icon (`cell: status`, `preset: active`, `find: bool`) như #8 / #10 / #13.
3. Hộp M6 «Ngừng sử dụng hàng loạt» theo MỘT cách thống nhất của PMS (helper `createGuardedBulkConfirm`; `AdvancedNote` không có «con đang dùng chặn» ⇒ đường mặc định như #3 / #5 / #6). Nhật ký thao tác hàng loạt = MỘT dòng tổng kết.
4. Script SSO: `scripts/sql/2026-11-22_sso-069_advanced-note.sql` (khuôn `sso-register-functions.sql`, `@AppCode = hms`; quyền Index · Detail · Edit · Delete) — KHÔNG chạy SQL.

```
Module: AdvancedNote                    (→ sinh vào App.Modules.PMS, moduleName: Main — S1; tên spec = thư mục spec = controller = AdvancedNote; route api/main/AdvancedNote; entity gốc `AdvancedNote`)
Các bảng liên quan:
- AdvancedNote → (chính, OWNED — chu-dinh-nghia)  DDL: sql-table/AdvancedNote.sql (đọc từ tệp, KHÔNG dán)
- RoomAdvancedNote → (lookup, external — chi-doc)  DDL: sql-table/RoomAdvancedNote.sql; model + repository tạo theo B2 (CHƯA có), KHÔNG controller / dịch vụ / DTO; chỉ để ĐẾM tham chiếu `RoomAdvancedNote.AdvancedNoteId` (DC-12)
- ApplicationUser → Core (lookup, external)         (cột kiểm toán CreatedUser / UpdatedUser)

── DB TABLE ──
sql-table/AdvancedNote.sql   (Id, Code, Name, Type tinyint NULL, Status + AUD4; CK_AdvancedNote_Type IN (0,1) hoặc NULL; UX_AdvancedNote_Code, UX_AdvancedNote_Name; KHÔNG dữ liệu khởi tạo)
sql-table/RoomAdvancedNote.sql  (chỉ đọc)
enum EAdvancedNoteType: 0 GuestFacing (Khách thấy được) · 1 InternalOnly (Chỉ nhân viên thấy) · trống = Chưa phân loại — enum CHƯA có mã ⇒ tạo theo khuôn enum của khung (đọc `_architecture/enums.md`)

── MÀN HÌNH ──                          (đã [dev duyệt 2026-11-21]; chi tiết ở mục Giao diện của F-01-05)
1. Danh sách [list]  (M1, F-01-05)
   Cột: ô chọn dòng (colSelect, ĐẦU TIÊN, trước STT) · STT · Mã · Tên · Loại (Chưa phân loại / Khách thấy được / Chỉ nhân viên thấy) · Trạng thái · Ngày tạo · Ngày sửa
   Lọc: chip Trạng thái (Tất cả · Sử dụng · Không sử dụng, kèm số đếm); tìm ở TIÊU ĐỀ CỘT (Mã, Tên, Trạng thái; Loại = ô chọn một hoặc nhiều giá trị, có "Chưa phân loại" — OQ-M01-003 chốt theo mặc định, R-01-05-12) — KHÔNG có ô tìm nhanh riêng (luật L4)
   Sắp xếp mặc định Id giảm dần; phân trang MẶC ĐỊNH 50 dòng, tối đa 100 (R-01-05-18)
   Rỗng chưa có dữ liệu: "Chưa có ghi chú nâng cao" + nút "Thêm ghi chú nâng cao"
   Nút trang: Thêm mới, Xuất Excel, Nhập Excel, Lịch sử · Nút dòng: Sửa (bấm đúp cũng mở)
   Chọn dòng (chỉ trong trang hiện tại) ⇒ menu "Hành động (N)" + "✕ Bỏ chọn" (bulkActions, mục phá huỷ đặt CUỐI): Xuất đã chọn · Đặt Sử dụng · Đặt Ngừng sử dụng · Xoá hàng loạt
2. Thêm/Sửa [form-dialog·dual, dialog-md]  (M2, F-01-05)
   Field: Mã* (chữ, ≤ 50) · Tên* (chữ, ≤ 200) · Loại (ô chọn: Chưa phân loại · Khách thấy được · Chỉ nhân viên thấy; trống sẵn) · Trạng thái (công tắc, bật sẵn)
   Nút: Lưu (chính), Lưu và tạo mới tiếp (CHỈ khi thêm; lưu rồi làm trống Code + Name, giữ hộp mở — R-01-05-13), Đóng, Xoá (chỉ khi sửa)
3. Xác nhận xoá [confirm, dialog-sm]  (M3)
4. Cảnh báo ngừng sử dụng khi còn tham chiếu [confirm, dialog-md, Xác nhận / Từ chối]  (M4)
5. Nhập Excel [hộp thoại nhập của lõi — GImportDialog; kiểm trước, nhập sau]  (M5) — tệp mẫu Mã · Tên · Loại · Trạng thái
6. Xác nhận đặt Ngừng sử dụng hàng loạt [confirm, dialog-md, Xác nhận / Từ chối]  (M6) — MỘT hộp chung, nêu tổng số bản ghi đang tham chiếu + số của từng dòng
   (Xoá hàng loạt: hộp xác nhận có ô "Tôi hiểu…" + bảng kết quả từng dòng — hộp của lõi `bulkDelete()` / `BulkResultDialog`, không tự thiết kế)

── NGUỒN DỮ LIỆU ──
(a) Operational (mặc định) — danh mục DÙNG CHUNG, KHÔNG có HotelId (A-10, BR-M01-015, R-01-05-17)

── RULE (nghiệp vụ) ──
- Status = classification toggle (Sử dụng / Không sử dụng), KHÔNG phải lifecycle. Đổi true → false rồi Lưu: đếm tham chiếu (DC-12: `RoomAdvancedNote.AdvancedNoteId`); đếm > 0 ⇒ cảnh báo "Bản ghi đang được N bản ghi khác sử dụng" (M4), chỉ ghi khi người dùng xác nhận (R-01-05-8). Bản ghi Ngừng sử dụng bị ẩn khỏi ô chọn tạo mới ở module khác (R-01-05-7).
- Xoá: đếm tham chiếu trước; > 0 ⇒ chặn "Không thể xoá vì đã có N bản ghi khác sử dụng", chỉ cho Ngừng sử dụng; = 0 ⇒ xác nhận rồi xoá thật (R-01-05-9, R-01-05-11).
- Code: nhập tay (MANUAL), SỬA ĐƯỢC sau khi tạo (R-01-05-6; nơi khác tham chiếu theo Id). Bắt buộc, ≤ 50, bỏ khoảng trắng đầu/cuối, chỉ chữ không dấu / số / `_` / `-` (R-01-05-1). KHÔNG có luật xác nhận đổi tên.
- Code và Name duy nhất VĨNH VIỄN, không phân biệt hoa thường, tính cả bản ghi Ngừng sử dụng (R-01-05-3, R-01-05-4); trùng ⇒ lỗi dưới đúng ô (R-01-05-5).
- Type (R-01-05-10): không bắt buộc; chỉ nhận trống / 0 / 1. Trống KHÔNG là lỗi (hiện "Chưa phân loại"). Giai đoạn 1 chưa có màn nào cho khách dùng giá trị này — MOD-01 chỉ lưu và công bố Type.
- KHÔNG có dữ liệu khởi tạo (R-01-05-14): quản trị viên tự tạo.
- XUẤT EXCEL (R-01-05-19): `POST /Export`, quyền `Export` (RIÊNG), xuất TOÀN BỘ bản ghi khớp bộ lọc + tìm đang áp; cột Mã · Tên · Loại · Trạng thái · Ngày tạo · Ngày sửa.
- NHẬP EXCEL (R-01-05-20): `GET /ImportTemplate` + `POST /Import` (khung lõi CatalogImportBase), quyền `Edit`; kiểm toàn bộ trước, báo lỗi theo số dòng, xác nhận mới ghi; mỗi dòng áp R-01-05-1…R-01-05-5 + R-01-05-10 (Loại: trống / "Khách thấy được" / "Chỉ nhân viên thấy"; giá trị khác ⇒ TYPE_INVALID; trống = chưa phân loại), trùng Code / Name với CSDL VÀ giữa các dòng trong tệp; Status trống = true; CHỈ THÊM mới; mỗi bản ghi nhập ghi nhật ký + CreatedDate / CreatedUser.
- HÀNG LOẠT (R-01-05-21…R-01-05-23): xử lý TỪNG dòng độc lập, kết quả từng dòng ở bảng kết quả hàng loạt; quyền theo hành động đơn (Xoá = `Delete`; Đặt Sử dụng / Ngừng sử dụng = `Edit`; Xuất đã chọn = `Export`); KHÔNG có đổi Loại hàng loạt.
  · Xoá hàng loạt: kiểm tham chiếu từng dòng (R-01-05-9); dòng còn RoomAdvancedNote tham chiếu ⇒ chặn (IN_USE), giữ nguyên; dòng khác vẫn xoá.
  · Đặt Ngừng sử dụng hàng loạt: đếm tham chiếu các dòng đang Sử dụng đã chọn; tổng > 0 ⇒ MỘT hộp xác nhận chung (M6); xác nhận ⇒ áp mọi dòng đã chọn; từ chối ⇒ không ghi gì. Đặt Sử dụng hàng loạt: không cần xác nhận.
  · Xuất đã chọn: xuất đúng các Id đã chọn.
- Nhật ký: adm.Log một dòng mỗi trường đổi (A-67). Sau Lưu: đóng hộp thoại, nạp lại danh sách (UI-01-05-3; "Lưu và tạo mới tiếp" thì giữ hộp).
- listStandard: KHÔNG khai `exclude` (CÓ xuất + nhập) + `pageSize: { default: 50, max: 100 }` (LS8 — R-01-05-18). Tìm ở tiêu đề cột thay ô tìm nhanh (UI-01-05-1, luật L4). Bật / tắt hàng loạt = bulk-toggle của cột Status — làm đúng cách #3 BookingStatus đã làm (đọc `_contracts/modules/BookingStatus`).
- Quyền: AdvancedNote/Index · Detail · Edit · Delete · Export (Import dùng Edit).

Hint: Danh mục dùng chung (4 cột nghiệp vụ gồm Type enum cho trống + AUD4), cùng khuôn #3 BookingStatus; thêm cột Loại + "Lưu và tạo mới tiếp". RoomAdvancedNote chỉ là bảng chi-doc để đếm tham chiếu.
```
