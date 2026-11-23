# prep-prompt — PaymentMethod (dev chốt 2026-11-21)

> Ráp bởi `/gen-module 06` từ: prompt `_plan/prompts/06-PaymentMethod.md`, chức năng `_architecture/features/F-01-07-hinh-thuc-thanh-toan.md` (giao diện `[dev duyệt 2026-11-21]`, M1–M2 + M5–M6; quy tắc R-01-07-1…R-01-07-23), DDL `_architecture/sql-table/Payment.sql` (+ `Reservation.sql` chỉ đọc), `MODULES.md` §9.6. Dev nói "chốt" (2026-11-21) cho phỏng vấn `/sql-interview` — mọi điểm dưới đây là CHỐT. Mẫu so sánh: `BookingStatus` (#3, dev chốt cùng ngày): cùng cấu trúc — CÓ Xuất / Nhập Excel + ô chọn dòng + menu hàng loạt (dev chọn "như #3 cho cả 5 module" khi chạy đồng loạt; #1 và #2 KHÔNG có). Khác #3: tên controller / spec = `PaymentMethod` nhưng entity / bảng = `Payment` (KHÔNG đổi tên bảng); CÓ dữ liệu khởi tạo 3 dòng.

```
Module: PaymentMethod                    (→ sinh vào App.Modules.PMS, moduleName: Main — S1; tên spec = thư mục spec = controller = PaymentMethod; route api/main/PaymentMethod; entity gốc `Payment`)
Các bảng liên quan:
- Payment → (chính, OWNED — chu-dinh-nghia)  DDL: sql-table/Payment.sql (đọc từ tệp, KHÔNG dán)
- Reservation → (lookup, external — chi-doc)        DDL: sql-table/Reservation.sql; model + repository tạo theo B2 (CHƯA có), KHÔNG controller / dịch vụ / DTO; chỉ để ĐẾM tham chiếu `Reservation.PaymentId` (DC-12; cột `int NULL`, có IX_Reservation_PaymentId)
- ApplicationUser → Core (lookup, external)         (cột kiểm toán CreatedUser / UpdatedUser)

── DB TABLE ──
sql-table/Payment.sql   (Id, Code, Name, Status + AUD4; UX_Payment_Code, UX_Payment_Name; dữ liệu khởi tạo TIEN_MAT / CHUYEN_KHOAN / THE ở cuối tệp)
sql-table/Reservation.sql     (chỉ đọc)

── MÀN HÌNH ──                          (đã [dev duyệt 2026-11-21]; chi tiết ở mục Giao diện của F-01-07)
1. Danh sách [list]  (M1, F-01-07)
   Cột: ô chọn dòng (colSelect, ĐẦU TIÊN, trước STT) · STT · Mã · Tên · Trạng thái · Ngày tạo · Ngày sửa
   Lọc: chip Trạng thái (Tất cả · Sử dụng · Không sử dụng, kèm số đếm); tìm ở TIÊU ĐỀ CỘT (Mã, Tên, Trạng thái) — KHÔNG có ô tìm nhanh riêng (luật L4)
   Sắp xếp mặc định Id giảm dần; phân trang MẶC ĐỊNH 50 dòng, tối đa 100 (R-01-07-17)
   Rỗng chưa có dữ liệu: "Chưa có hình thức thanh toán" + nút thêm
   Nút trang: Thêm mới, Xuất Excel, Nhập Excel, Lịch sử · Nút dòng: Sửa (bấm đúp cũng mở)
   Chọn dòng (chỉ trong trang hiện tại) ⇒ menu "Hành động (N)" + "✕ Bỏ chọn" (bulkActions, mục phá huỷ đặt CUỐI): Xuất đã chọn · Đặt Sử dụng · Đặt Ngừng sử dụng · Xoá hàng loạt
2. Thêm/Sửa [form-dialog·dual, dialog-md]  (M2, F-01-07)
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
- Status = classification toggle (Sử dụng / Không sử dụng), KHÔNG phải lifecycle. Đổi true → false rồi Lưu: đếm tham chiếu (DC-12: `Reservation.PaymentId`); đếm > 0 ⇒ cảnh báo "Bản ghi đang được N bản ghi khác sử dụng" (M4), chỉ ghi khi người dùng xác nhận (R-01-07-8). Bản ghi Ngừng sử dụng bị ẩn khỏi ô chọn tạo mới ở module khác (R-01-07-7).
- Xoá: đếm tham chiếu trước; > 0 ⇒ chặn "Không thể xoá vì đã có N bản ghi khác sử dụng", chỉ cho Ngừng sử dụng; = 0 ⇒ xác nhận rồi xoá thật (R-01-07-9, R-01-07-11).
- Code: nhập tay (MANUAL), SỬA ĐƯỢC sau khi tạo (R-01-07-6, BR-M01-008; nơi khác tham chiếu theo Id). Bắt buộc, ≤ 50, bỏ khoảng trắng đầu/cuối, chỉ chữ không dấu / số / `_` / `-` (R-01-07-1). KHÔNG có luật xác nhận đổi tên.
- Code và Name duy nhất VĨNH VIỄN trong hệ thống, không phân biệt hoa thường, tính cả bản ghi Ngừng sử dụng (R-01-07-3, R-01-07-4); trùng ⇒ lỗi dưới đúng ô "Mã đã tồn tại" / "Tên đã tồn tại" (R-01-07-5).
- Dữ liệu khởi tạo TIEN_MAT / CHUYEN_KHOAN / THE là bản ghi thường (R-01-07-13); do SCRIPT cài đặt nạp cùng SeedLedger (R-01-07-18), KHÔNG do màn hình tạo. Giá trị `Payment` KHÔNG điều khiển logic và KHÔNG đổi giao dịch (R-01-07-10); chọn bắt buộc khi tạo đơn là việc của MOD-06 (R-01-07-12).
- XUẤT EXCEL (R-01-07-19): `POST /Export`, quyền `Export` (RIÊNG), xuất TOÀN BỘ bản ghi khớp bộ lọc + tìm đang áp (không chỉ trang xem); cột Mã · Tên · Trạng thái · Ngày tạo · Ngày sửa.
- NHẬP EXCEL (R-01-07-20): `GET /ImportTemplate` + `POST /Import` (khung lõi CatalogImportBase), quyền `Edit`; kiểm toàn bộ trước, báo lỗi theo số dòng, xác nhận mới ghi; mỗi dòng áp R-01-07-1…R-01-07-5, trùng Code / Name với CSDL VÀ giữa các dòng trong tệp; Status trống = true; CHỈ THÊM mới, không cập nhật bản ghi có sẵn; mỗi bản ghi nhập ghi nhật ký + CreatedDate / CreatedUser.
- HÀNG LOẠT (R-01-07-21…R-01-07-23): xử lý TỪNG dòng độc lập, kết quả từng dòng ở bảng kết quả hàng loạt; quyền theo hành động đơn (Xoá = `Delete`; Đặt Sử dụng / Ngừng sử dụng = `Edit`; Xuất đã chọn = `Export`); mỗi dòng đổi ghi nhật ký như đơn.
  · Xoá hàng loạt: kiểm tham chiếu từng dòng (R-01-07-9); dòng còn Reservation tham chiếu ⇒ chặn (IN_USE), giữ nguyên; dòng khác vẫn xoá.
  · Đặt Ngừng sử dụng hàng loạt: đếm tham chiếu các dòng đang Sử dụng đã chọn; tổng > 0 ⇒ MỘT hộp xác nhận chung (M6) nêu tổng + số từng dòng; xác nhận ⇒ áp mọi dòng đã chọn; từ chối ⇒ không ghi gì. Đặt Sử dụng hàng loạt: không cần xác nhận.
  · Xuất đã chọn: xuất đúng các Id đã chọn.
- Nhật ký: adm.Log một dòng mỗi trường đổi (A-67). Sau Lưu: đóng hộp thoại, nạp lại danh sách (UI-01-07-3).
- listStandard: KHÔNG khai `exclude` (CÓ xuất + nhập; R83 mặc định CÓ Thêm mới · Xuất Excel · Nhập Excel · Lịch sử · Xuất đã chọn · Xoá hàng loạt) + `pageSize: { default: 50, max: 100 }` (khoá LS8 của r83 — R-01-07-17; FE đọc `default` → accessor `defaultPageSize`; BE đọc `default` + `max` → `NormalizePageSize`). Tìm ở tiêu đề cột thay ô tìm nhanh (UI-01-07-1, luật L4). Hành động đặt Sử dụng / Ngừng sử dụng hàng loạt = bulk-toggle của cột Status (bool_toggle preset); làm đúng cách #3 BookingStatus đã làm (đọc `_contracts/modules/BookingStatus` nếu đã có).
- Quyền: PaymentMethod/Index · Detail · Edit · Delete · Export (Import dùng Edit).

Hint: Danh mục dùng chung đơn giản (3 cột nghiệp vụ + AUD4), cùng khuôn #3 BookingStatus (có Xuất / Nhập Excel + hàng loạt). Reservation chỉ là bảng chi-doc để đếm tham chiếu.
```
