# prep-prompt — NotificationRule (dev chốt 2026-11-29)

> Ráp ở Bước 1 của `/gen-module 43` từ: prompt `_plan/prompts/43-NotificationRule.md`, chức năng `F-14-02-quy-tac-thong-bao` (ĐÃ SỬA theo A-101, A-102 — nguồn chuẩn của quy tắc, lỗi, giao diện), `_architecture/_session/decisions.md` dòng A-101, A-102. Tệp này chỉ trỏ; lệch thì tệp chức năng đúng.

```
Module: NotificationRule   (moduleName: Main; spec = thư mục = controller = NotificationRule; route api/main/NotificationRule; FE features/main/notification-rule; entity gốc NotificationRule)
Các bảng liên quan:
- NotificationRule → (chính, OWNED)   sql-table/NotificationRule.sql (model + cấu hình EF + repository ĐÃ CÓ do #42 tạo ⇒ DÙNG LẠI, chỉ THÊM hàm cần)
- NotificationTemplate → (lookup, external — chỉ đọc: danh sách chọn, kiểm khớp và còn hoạt động; đã có)
- NotificationHotelSetting → (lookup, external — chỉ đọc ScanIntervalMinutes; đã có)
- Hotel → (lookup, external — chỉ đọc Phone, Email; đã có)
- NotificationLog, NotificationBatchItem, Reservation, ReservationRoom, ReservationRoomCustomer, Room, RoomType, Customer, CustomerChannelConsent → của ĐỢT 2: KHÔNG dùng, KHÔNG tạo model ở lượt này (kể cả NotificationBatchItem)

── MÀN HÌNH ──                       (F-14-02 mục Giao diện, phần đổi [dev duyệt 2026-11-29])
M1 Danh sách quy tắc [list] — theo khách sạn đang mở; chip trạng thái; lọc ở tiêu đề cột; Thêm mới; chọn dòng + Bật / Tắt / Xoá hàng loạt; Lịch sử
M2 Thêm / sửa quy tắc [form-dialog·dual, dialog-lg] — hai nhóm ô; Kênh theo Loại; Số nhắc và Giờ gửi hiện nhưng khoá theo Loại, điền sẵn; Mẫu theo Loại + Kênh
M3 Xác nhận xoá [confirm] · M6 Xác nhận cảnh báo [confirm]
KHÔNG có M0 (chọn phạm vi), M4 (Tuỳ biến), M5 (Quy tắc đang áp dụng).

── NGUỒN DỮ LIỆU ── (a) Operational, theo khách sạn (HotelId NOT NULL).

── RULE ── ĐỢT 1: F-14-02 R-14-02-1…30 (bỏ qua hàng «BỎ» / «HOÃN») và R-14-02-72…74; các hàng tương ứng ở «Ngoại lệ & mã lỗi», «Tác động bảng». R-14-02-31…71 KHÔNG hiện thực.

DEV CHỐT (A-102)
1. Đợt 1: chỉ quản lý quy tắc. Không xử lý sự kiện, không người nhận, không vùng đệm, không gộp lô.
2. Không chọn phạm vi, không Tuỳ biến, không hộp Quy tắc đang áp dụng. Câu lỗi: «Đã có quy tắc cho loại thông báo và kênh này», «Mẫu không khớp loại thông báo hoặc kênh của quy tắc».
3. Lượt ghi để quy tắc hoạt động đòi mẫu đang hoạt động, kiểm trong giao dịch ghi; quy tắc đang tắt vẫn sửa được khi giữ nguyên mẫu.
4. KHÔNG Xuất / Nhập Excel. CÓ BatchActivate / BatchDeactivate / BatchDelete (R-14-02-74); bật hàng loạt có cảnh báo thì hỏi một lần, chưa xác nhận không bật dòng nào.
5. 17 quy tắc mặc định nạp bằng script SQL cho khách sạn đang có: 11 hoạt động, 6 không (R-14-02-19, -20), trỏ mẫu cùng Code của chính khách sạn đó; chạy lại không đè, không trùng; CreatedUser 0. Khách sạn mới: làm sau.
6. Quyền theo R67: Index · Edit · Delete.
7. M2 phức tạp ⇒ HOÃN UI/UX: sinh bản cơ bản theo ux/kinds + control có sẵn, không CSS riêng; ghi nợ.
8. Không thêm màn / tính năng nào khác.
```
- Quy ước dự án: đọc `_contracts/_architecture/_session/conventions.md` (H1: `IHotelScoped` + `HotelScopedRepository`; không `UpdateWhereAsync` / `ExecuteUpdate`; khoá ngoại tới entity theo khách sạn qua `RequireSameHotelAsync`).
- Mẫu gần nhất: NotificationTemplate (#42) — danh mục 14 loại + kênh cho phép ở `NotificationTriggerCatalog`, hàng loạt có cờ xác nhận, dùng lại; không viết lại danh mục.
