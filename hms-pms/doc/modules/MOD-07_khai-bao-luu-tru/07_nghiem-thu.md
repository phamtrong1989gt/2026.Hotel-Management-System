---
part_of: MOD-07
file: 07_nghiem-thu.md
kind: acceptance
read_first: 00_index.md
---
## 7. Điều kiện nghiệm thu

| Mã | Cho trước | Khi | Thì | Quy tắc liên quan |
|---|---|---|---|---|
| AC-M07-001 | Người dùng đã chọn khách sạn A | Gửi lệnh làm mới, xuất file, xác nhận hoặc truy vấn danh sách mang `HotelId` của khách sạn B, gọi thẳng API không qua giao diện | Máy chủ từ chối; không hồ sơ, lô hay cấu hình nào của B bị đọc hoặc đổi; hồ sơ của A luôn cùng `HotelId` với phòng-đơn của nó | BR-M07-001 |
| AC-M07-002 | Lễ tân xuất một lô, xác nhận một hồ sơ, báo lỗi một hồ sơ, thử lại một hồ sơ; quản trị viên lưu cấu hình hạn | Xem nhật ký thao tác của core và `StayDeclarationHistory` | Mỗi thao tác có một dòng nhật ký kèm người và `HotelId`; mỗi lần đổi `Status` có một dòng lịch sử với `Trigger` tương ứng (`EXPORT`, `CONFIRM`, `REPORT_ERROR`, `RETRY`); nhật ký và lịch sử không chứa họ tên hay số giấy tờ | BR-M07-002 |

