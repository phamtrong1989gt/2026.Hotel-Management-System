# prep-prompt — NotificationTemplate (dev chốt 2026-11-29)

> Ráp ở Bước 1 của `/gen-module 42 44` từ: prompt `_plan/prompts/42-NotificationTemplate.md`, chức năng `F-14-01-mau-thong-bao` (ĐÃ SỬA theo A-101 — nguồn chuẩn của quy tắc, lỗi, giao diện), `_architecture/_session/decisions.md` dòng A-101. Tệp này chỉ trỏ; lệch thì tệp chức năng đúng.

```
Module: NotificationTemplate   (moduleName: Main; spec = thư mục = controller = NotificationTemplate; route api/main/NotificationTemplate; FE features/main/notification-template; entity gốc NotificationTemplate)
Các bảng liên quan:
- NotificationTemplate → (chính, OWNED)   sql-table/NotificationTemplate.sql (CHƯA có model ⇒ tạo model + repository)
- NotificationRule → (lookup, external — đếm tham chiếu)   sql-table/NotificationRule.sql (CHƯA có model ⇒ tạo model + repository, KHÔNG controller / dịch vụ / DTO; module này tạo, #44 dùng lại)
- NotificationLog, Hotel → (lookup, external — chỉ đọc; đã có model)

── MÀN HÌNH ──                       (F-14-01 mục Giao diện, [dev duyệt 2026-11-21] + phần đổi [dev duyệt 2026-11-29])
M1 Danh sách mẫu [list] — theo khách sạn đang mở; chip trạng thái; hàng tìm ở tiêu đề cột; Thêm mới; chọn dòng + Bật / Tắt / Xoá hàng loạt; Lịch sử
M2 Thêm / sửa mẫu [form-dialog·dual, dialog-lg] — hai nhóm ô, ô phụ thuộc theo loại và kênh, hàng chip biến cho phép
M3 Xem trước [detail-dialog, dialog-lg, mở chồng lên M2]
M4 Xác nhận xoá [confirm] · M6 Xác nhận cảnh báo [confirm]
KHÔNG có M0 (chọn phạm vi) và M5 (chọn mẫu chung).

── NGUỒN DỮ LIỆU ── (a) Operational, theo khách sạn (HotelId NOT NULL).

── RULE ── theo F-14-01: mọi hàng R-14-01-1…38 KHÔNG ghi «BỎ» / «HOÃN», bảng «Ngoại lệ & mã lỗi», «Tác động bảng».

DEV CHỐT (A-101)
1. Mẫu THEO KHÁCH SẠN; không mẫu chung, không chọn phạm vi, không «Tạo bản riêng».
2. Mẫu giữ ở bảng PMS (dbo.NotificationTemplate); KHÔNG dùng bảng mẫu của lõi. Việc gửi thuộc #45 (không làm ở đây).
3. 17 mẫu mặc định nạp bằng script SQL cho khách sạn ĐANG CÓ: chạy lại không tạo trùng, không đè bản đã sửa, CreatedUser 0. Khách sạn mới: LÀM SAU (không móc vào sự kiện tạo khách sạn). Quy tắc mặc định: làm ở #43.
4. KHÔNG Xuất / Nhập Excel (listStandard.exclude: export, import — lý do A-101). CÓ BatchActivate / BatchDeactivate / BatchDelete, giữ cảnh báo và chặn của đặc tả.
5. Quyền theo R67: Index · Edit · Delete (không Create / Preview riêng).
6. Mặc định điều phối chọn cho câu mở của lượt sửa đặc tả (hẹp nhất): tắt lô có mẫu đang được quy tắc dùng mà thiếu cờ xác nhận ⇒ không ghi dòng nào; bật lô không cảnh báo OptOutText; hộp xoá không có câu «mẫu sẽ được thêm lại».
7. M2 phức tạp ⇒ HOÃN UI/UX: sinh bản cơ bản theo ux/kinds + control có sẵn, không CSS riêng; ghi nợ.
8. Không thêm màn / tính năng nào khác.
```
- Quy ước dự án: đọc `_contracts/_architecture/_session/conventions.md` (H1: entity có `HotelId` ⇒ `IHotelScoped` + `HotelScopedRepository`; không `UpdateWhereAsync` / `ExecuteUpdate`; không `[CategorySql]` / cache danh mục cho entity theo khách sạn).
- Nội dung 17 mẫu: bảng dữ liệu khởi tạo ở `doc/modules/MOD-14_thong-bao-tu-dong/05_du-lieu.md` (CHỈ ĐỌC; lấy nguyên văn `Code`, `Name`, `TriggerCode`, `Channel`, `Subject`, `BodyTemplate`; mẫu SMS `Subject` NULL).
