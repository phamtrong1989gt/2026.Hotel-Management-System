# prep-prompt — ComplaintCategory (dev chốt 2026-11-21)

> Ráp bởi `/gen-module 05` từ: prompt `_plan/prompts/05-ComplaintCategory.md`, chức năng `_architecture/features/F-01-06-loai-khieu-nai.md` (giao diện `[dev duyệt 2026-11-21]`, M1–M2 + M5–M6; quy tắc R-01-06-1…R-01-06-20), DDL `_architecture/sql-table/ComplaintCategory.sql` (+ `Complaint.sql` chỉ đọc), `MODULES.md` §9.5. Dev nói "chốt" (2026-11-21) cho phỏng vấn `/sql-interview` — mọi điểm dưới đây là CHỐT. Mẫu so sánh: `BookingStatus` (#3, dev chốt cùng ngày): cùng cấu trúc — CÓ Xuất / Nhập Excel + ô chọn dòng + menu hàng loạt (dev chọn "như #3 cho cả 5 module" khi chạy đồng loạt; #1 và #2 KHÔNG có). Khác #3: KHÔNG có dữ liệu khởi tạo.

```
Module: ComplaintCategory                    (→ sinh vào App.Modules.PMS, moduleName: Main — S1; tên spec = thư mục spec = controller = ComplaintCategory; route api/main/ComplaintCategory; entity gốc `ComplaintCategory`)
Các bảng liên quan:
- ComplaintCategory → (chính, OWNED — chu-dinh-nghia)  DDL: sql-table/ComplaintCategory.sql (đọc từ tệp, KHÔNG dán)
- Complaint → (lookup, external — chi-doc)        DDL: sql-table/Complaint.sql; model + repository tạo theo B2 (CHƯA có), KHÔNG controller / dịch vụ / DTO; chỉ để ĐẾM tham chiếu `Complaint.ComplaintCategoryId` (DC-12; cột `int NOT NULL`, có IX_Complaint_ComplaintCategoryId)
- ApplicationUser → Core (lookup, external)         (cột kiểm toán CreatedUser / UpdatedUser)

── DB TABLE ──
sql-table/ComplaintCategory.sql   (Id, Code, Name, Status + AUD4; UX_ComplaintCategory_Code, UX_ComplaintCategory_Name)
sql-table/Complaint.sql     (chỉ đọc)

── MÀN HÌNH ──                          (đã [dev duyệt 2026-11-21]; chi tiết ở mục Giao diện của F-01-06)
1. Danh sách [list]  (M1, F-01-06)
   Cột: ô chọn dòng (colSelect, ĐẦU TIÊN, trước STT) · STT · Mã · Tên · Trạng thái · Ngày tạo · Ngày sửa
   Lọc: chip Trạng thái (Tất cả · Sử dụng · Không sử dụng, kèm số đếm); tìm ở TIÊU ĐỀ CỘT (Mã, Tên, Trạng thái) — KHÔNG có ô tìm nhanh riêng (luật L4)
   Sắp xếp mặc định Id giảm dần; phân trang MẶC ĐỊNH 50 dòng, tối đa 100 (R-01-06-15)
   Rỗng chưa có dữ liệu: "Chưa có loại khiếu nại" + nút thêm; kèm dòng nhắc "Cần ít nhất một loại đang Sử dụng để nhân viên ghi được khiếu nại" (BR-M01-041)
   Nút trang: Thêm mới, Xuất Excel, Nhập Excel, Lịch sử · Nút dòng: Sửa (bấm đúp cũng mở)
   Chọn dòng (chỉ trong trang hiện tại) ⇒ menu "Hành động (N)" + "✕ Bỏ chọn" (bulkActions, mục phá huỷ đặt CUỐI): Xuất đã chọn · Đặt Sử dụng · Đặt Ngừng sử dụng · Xoá hàng loạt
2. Thêm/Sửa [form-dialog·dual, dialog-md]  (M2, F-01-06)
   Field: Mã* (chữ, ≤ 50) · Tên* (chữ, ≤ 200) · Trạng thái (công tắc, bật sẵn)
   Nút: Lưu (chính), Đóng, Xoá (chỉ khi sửa)
3. Xác nhận xoá [confirm, dialog-sm]  (M3)
4. Cảnh báo ngừng sử dụng khi còn tham chiếu [confirm, dialog-md, Xác nhận / Từ chối]  (M4)
5. Nhập Excel [hộp thoại nhập của lõi — GImportDialog; kiểm trước, nhập sau]  (M5) — tệp mẫu Mã · Tên · Trạng thái
6. Xác nhận đặt Ngừng sử dụng hàng loạt [confirm, dialog-md, Xác nhận / Từ chối]  (M6) — MỘT hộp chung, nêu tổng số bản ghi đang tham chiếu + số của từng dòng
   (Xoá hàng loạt: hộp xác nhận có ô "Tôi hiểu…" + bảng kết quả từng dòng — hộp của lõi `bulkDelete()` / `BulkResultDialog`, không tự thiết kế)

── NGUỒN DỮ LIỆU ──
(a) Operational (mặc định) — danh mục DÙNG CHUNG, KHÔNG có HotelId (A-10, BR-M01-015)

── RULE (nghiệp vụ) ──
- Status = classification toggle (Sử dụng / Không sử dụng), KHÔNG phải lifecycle. Đổi true → false rồi Lưu: đếm tham chiếu (DC-12: `Complaint.ComplaintCategoryId`); đếm > 0 ⇒ cảnh báo "Bản ghi đang được N bản ghi khác sử dụng" (M4), chỉ ghi khi người dùng xác nhận (R-01-06-8). Bản ghi Ngừng sử dụng bị ẩn khỏi ô chọn tạo mới ở module khác (R-01-06-7).
- Xoá: đếm tham chiếu trước; > 0 ⇒ chặn "Không thể xoá vì đã có N bản ghi khác sử dụng", chỉ cho Ngừng sử dụng; = 0 ⇒ xác nhận rồi xoá thật (R-01-06-9, R-01-06-10).
- Code: nhập tay (MANUAL), SỬA ĐƯỢC sau khi tạo (R-01-06-6, BR-M01-008; nơi khác tham chiếu theo Id). Bắt buộc, ≤ 50, bỏ khoảng trắng đầu/cuối, chỉ chữ không dấu / số / `_` / `-` (R-01-06-1). KHÔNG có luật xác nhận đổi tên.
- Code và Name duy nhất VĨNH VIỄN trong hệ thống, không phân biệt hoa thường, tính cả bản ghi Ngừng sử dụng (R-01-06-3, R-01-06-4); trùng ⇒ lỗi dưới đúng ô "Mã đã tồn tại" / "Tên đã tồn tại" (R-01-06-5).
- KHÔNG có dữ liệu khởi tạo (R-01-06-11, BR-M01-041): chưa có loại Sử dụng nào thì MOD-13 chưa ghi được khiếu nại; quản trị viên phải thêm bằng màn này.
- XUẤT EXCEL (R-01-06-16): `POST /Export`, quyền `Export` (RIÊNG), xuất TOÀN BỘ bản ghi khớp bộ lọc + tìm đang áp (không chỉ trang xem); cột Mã · Tên · Trạng thái · Ngày tạo · Ngày sửa.
- NHẬP EXCEL (R-01-06-17): `GET /ImportTemplate` + `POST /Import` (khung lõi CatalogImportBase), quyền `Edit`; kiểm toàn bộ trước, báo lỗi theo số dòng, xác nhận mới ghi; mỗi dòng áp R-01-06-1…R-01-06-5, trùng Code / Name với CSDL VÀ giữa các dòng trong tệp; Status trống = true; CHỈ THÊM mới, không cập nhật bản ghi có sẵn; mỗi bản ghi nhập ghi nhật ký + CreatedDate / CreatedUser.
- HÀNG LOẠT (R-01-06-18…R-01-06-20): xử lý TỪNG dòng độc lập, kết quả từng dòng ở bảng kết quả hàng loạt; quyền theo hành động đơn (Xoá = `Delete`; Đặt Sử dụng / Ngừng sử dụng = `Edit`; Xuất đã chọn = `Export`); mỗi dòng đổi ghi nhật ký như đơn.
  · Xoá hàng loạt: kiểm tham chiếu từng dòng (R-01-06-9); dòng còn Complaint tham chiếu ⇒ chặn (IN_USE), giữ nguyên; dòng khác vẫn xoá.
  · Đặt Ngừng sử dụng hàng loạt: đếm tham chiếu các dòng đang Sử dụng đã chọn; tổng > 0 ⇒ MỘT hộp xác nhận chung (M6) nêu tổng + số từng dòng; xác nhận ⇒ áp mọi dòng đã chọn; từ chối ⇒ không ghi gì. Đặt Sử dụng hàng loạt: không cần xác nhận.
  · Xuất đã chọn: xuất đúng các Id đã chọn.
- Nhật ký: adm.Log một dòng mỗi trường đổi (A-67). Sau Lưu: đóng hộp thoại, nạp lại danh sách (UI-01-06-3).
- listStandard: KHÔNG khai `exclude` (CÓ xuất + nhập; R83 mặc định CÓ Thêm mới · Xuất Excel · Nhập Excel · Lịch sử · Xuất đã chọn · Xoá hàng loạt) + `pageSize: { default: 50, max: 100 }` (khoá LS8 của r83 — R-01-06-15; FE đọc `default` → accessor `defaultPageSize`; BE đọc `default` + `max` → `NormalizePageSize`). Tìm ở tiêu đề cột thay ô tìm nhanh (UI-01-06-1, luật L4). Hành động đặt Sử dụng / Ngừng sử dụng hàng loạt = bulk-toggle của cột Status (bool_toggle preset); làm đúng cách #3 BookingStatus đã làm (đọc `_contracts/modules/BookingStatus` nếu đã có).
- Quyền: ComplaintCategory/Index · Detail · Edit · Delete · Export (Import dùng Edit).

Hint: Danh mục dùng chung đơn giản (3 cột nghiệp vụ + AUD4), cùng khuôn #3 BookingStatus (có Xuất / Nhập Excel + hàng loạt). Complaint chỉ là bảng chi-doc để đếm tham chiếu.
```
