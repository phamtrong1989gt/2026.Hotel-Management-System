---
part_of: MOD-14
file: 07_nghiem-thu.md
kind: acceptance
read_first: 00_index.md
---
## 7. Điều kiện nghiệm thu

| Mã | Cho trước | Khi | Thì | Quy tắc liên quan |
|---|---|---|---|---|
| AC-M14-002 | Quản trị viên chọn khách sạn A ở một chức năng riêng theo khách sạn | Thêm bản ghi; rồi gọi API ghi bản ghi của A bằng lệnh mang `HotelId` của khách sạn B | Bản ghi mới có `HotelId` là A và không đổi khi sửa; lệnh mang B bị từ chối, không ghi gì | BR-M14-001 |
| AC-M14-003 | Đồng hồ máy chủ là 2026-11-14 18:30 UTC | MOD-14 ghi một dòng `NotificationLog` | `CreatedDate` là 2026-11-15 01:30 (UTC+7); bảng không có cột múi giờ | BR-M14-002 |
| AC-M14-004 | Quản trị viên đổi `ApiSecret` của một cấu hình rồi thêm, sửa, xoá một mẫu và một quy tắc | Kiểm nhật ký thao tác của core | Mỗi thao tác có một dòng nhật ký kèm `HotelId` (trống với bản dùng chung) và giá trị trước, sau; thao tác đổi `ApiSecret` ghi giá trị cũ và giá trị mới nguyên văn như mọi cột | BR-M14-003 |
| AC-M14-006 | Hộp thoại mẫu hoặc quy tắc | Mở danh sách chọn `TriggerCode` | Có đúng mười bốn giá trị theo danh mục loại thông báo và không có giá trị khác | BR-M14-005 |
| AC-M14-008 | Khách sạn A chưa cấu hình nhà cung cấp; quy tắc chung hoạt động | MOD-06 tạo đơn thành công ở khách sạn A | Đơn tạo xong và MOD-06 trả kết quả ngay cả khi bộ nhận của MOD-14 tạm ngừng (MOD-06 không có lệnh gọi đồng bộ sang MOD-14; EV-01 nằm trong `EventOutbox` cùng giao dịch tạo đơn và được xử lý khi MOD-14 chạy lại); MOD-14 ghi một dòng Skipped `KHONG_CO_NHA_CUNG_CAP` cho mỗi quy tắc áp dụng; khách sạn không có quy tắc hoạt động nào cho `EV-01` thì ghi một dòng Skipped `KHONG_CO_QUY_TAC` có `Channel` và `TemplateId` trống | BR-M14-007 |
| AC-M14-154 | Mẫu chung T1 (`HotelId` trống); khách sạn A có mẫu riêng TA; khách sạn B có mẫu riêng TB, cấu hình nhà cung cấp CB và một quy tắc tham chiếu T1 | Quản trị viên chọn khách sạn A: xem danh sách mẫu; mở sửa TB bằng mã; gọi API đọc CB; sửa T1 ở phạm vi khách sạn A; xoá T1 ở phạm vi Chung | Danh sách của A có T1 và TA, không có TB; mở TB và đọc CB đều trả "Dữ liệu không tồn tại", cùng thông điệp với mã không tồn tại; sửa T1 ở phạm vi khách sạn A bị từ chối vì dòng `HotelId` trống chỉ ghi bằng phạm vi Chung; xoá T1 bị chặn "Không thể xoá vì đã có N bản ghi khác sử dụng" với N là tổng ở mọi khách sạn, không nêu tên khách sạn B | BR-M14-001, BR-M14-015 |

