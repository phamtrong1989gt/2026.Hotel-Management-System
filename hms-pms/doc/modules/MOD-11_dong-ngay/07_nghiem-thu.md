---
part_of: MOD-11
file: 07_nghiem-thu.md
kind: acceptance
read_first: 00_index.md
---
## 7. Điều kiện nghiệm thu

| Mã | Cho trước | Khi | Thì | Quy tắc liên quan |
|---|---|---|---|---|
| AC-M11-001 | Người dùng đã chọn khách sạn A; CF-30 là 24 giờ (khi có Mở lại ngày) | Gửi lệnh Đóng ngày, lệnh Mở lại ngày hoặc truy vấn nhật ký mang `HotelId` của khách sạn B, gọi thẳng API không qua giao diện | Máy chủ từ chối; không dữ liệu nào của khách sạn B đổi hoặc bị đọc | BR-M11-001 |
| AC-M11-002 | Hai khách sạn A và B; ngày hệ thống của A là 2026-11-14, của B là 2026-11-20; ngày đồng hồ là 2026-11-20; cả hai đủ điều kiện đóng ngày; A trễ 6 ngày nên có vướng Cảnh báo cần lý do `NGAY_HE_THONG_TRE` (NA-37) và người đóng ngày đã nhập lý do "Quên đóng ngày vì nghỉ lễ" | Đóng ngày khách sạn A thành công | Ngày của A là 2026-11-15, ngày của B vẫn là 2026-11-20; `NightAuditLog` chỉ có thêm dòng của A | BR-M11-001 |
| AC-M11-003 | Khách sạn A đã có một dòng `TimeSystem` | Cố tạo dòng `TimeSystem` thứ hai cho A, qua EV-18 hoặc ghi trực tiếp | Bị từ chối vì `HotelId` là duy nhất; A vẫn đúng một dòng | BR-M11-002 |
| AC-M11-004 | Ngày hệ thống 2026-11-14; ngày đồng hồ giờ Việt Nam là 2026-11-15 00:30 | Người dùng mở Ngày hệ thống; một module khác đọc VW-01 | `Date` là 2026-11-14 phần giờ 00:00:00; `ClockDate` là 2026-11-15; `LagDays` là 1; VW-01 trả 2026-11-14, không trả 2026-11-15 | BR-M11-003, BR-M11-006 |
| AC-M11-006 | `NightAuditLog` đã có dòng | Cố sửa hoặc xoá một dòng qua giao diện hoặc API của ứng dụng | Không có chức năng đó; yêu cầu bị từ chối; dòng giữ nguyên | BR-M11-005 |
| AC-M11-007 | Ngày hệ thống 2026-11-14; ngày đồng hồ giờ Việt Nam là 2026-11-15 00:30 | Đóng ngày thành công | `CreatedDate` của dòng Close có giờ 00:30 ngày 2026-11-15 theo giờ Việt Nam; `Date` của dòng là 2026-11-14; bảng không có cột múi giờ | BR-M11-006 |
| AC-M11-008 | Khách sạn không có dòng `TimeSystem`; CF-30 là 24 giờ (khi có Mở lại ngày) | Mở Ngày hệ thống, Đóng ngày, Mở lại ngày, Sửa ngày hệ thống và Nhật ký đóng ngày | Ngày hệ thống hiện "Khách sạn chưa có ngày hệ thống"; nút Đóng ngày, Mở lại ngày và Sửa ngày hệ thống khoá; VW-01 không trả dòng; nhật ký không có dòng | BR-M11-007 |
| AC-M11-009 | Đóng ngày, Mở lại ngày và Sửa ngày hệ thống đã thành công; một khách sạn vừa được tạo; CF-30 là 24 giờ (khi có Mở lại ngày) | Xem nhật ký thao tác của core | Mỗi thao tác có một dòng kèm người thực hiện và `HotelId`; Đóng ngày, Mở lại ngày và Sửa ngày hệ thống kèm ngày hệ thống trước và sau; Mở lại ngày và Sửa ngày hệ thống kèm lý do; việc tạo `TimeSystem` cũng có một dòng; nhật ký của core không xoá, không che | BR-M11-008 |

