---
part_of: MOD-11
file: 07_nghiem-thu_F04.md
kind: acceptance
function: M11-F04
read_first: 00_index.md
also_read: [04_F04_nhat-ky-dong-ngay.md]
---
# MOD-11 Nghiệm thu M11-F04 Nhật ký đóng ngày

| Mã | Cho trước | Khi | Thì | Quy tắc liên quan |
|---|---|---|---|---|
| AC-M11-063 | Nhật ký đóng ngày đang mở | Tìm nút Thêm, Sửa, Xoá; gọi API sửa hoặc xoá dòng | Không có nút; API từ chối; dòng giữ nguyên | BR-M11-050 |
| AC-M11-064 | Khách sạn đã đóng ngày 2026-11-14 do người dùng U lúc 2026-11-15 00:30 với Ghi chú "Ca đêm"; có một dòng Reopen kèm lý do; CF-30 là 24 giờ (khi có Mở lại ngày) | Xem Nhật ký đóng ngày | Dòng Close hiện Ngày 2026-11-14, Loại "Đóng ngày", Người thực hiện là tên của U theo core, Thời gian 2026-11-15 00:30, Ghi chú "Ca đêm"; dòng Reopen hiện Loại "Mở lại ngày" kèm lý do | BR-M11-051 |
| AC-M11-065 | Khách sạn có dòng nhật ký, trong đó có dòng Close mới ghi, một dòng Close cũ ghi trước bản 0.4.10 và dòng SetDate | MOD-15 đọc VW-14 | Nhận các cột `Id`, `HotelId`, `Date`, `Action`, `UserId`, `CreatedDate`, `Note`, `PreviousDate` và tám cột kết quả kiểm và niêm phong (`CheckCount`, `WarningCount`, `CheckSummary`, `CheckDurationMs`, `SealTransactionCount`, `SealRevenue`, `SealPayment`, `SealCash`; có giá trị ở dòng Close mới, để trống ở dòng Close cũ, dòng Reopen và dòng SetDate) của khách sạn được hỏi, kèm các dòng `NightAuditAvailability` (`NightAuditLogId`, `RoomTypeId`, `AvailableRooms`) của dòng Close; MOD-11 không có màn hình hay file báo cáo Night Audit | BR-M11-052 |
| AC-M11-066 | Dòng nhật ký mới nhất là Close của ngày 2026-11-14; CF-30 là 24 giờ (khi có Mở lại ngày) | So với `TimeSystem`; sau đó Mở lại ngày | `TimeSystem.Date` là 2026-11-15; sau Mở lại ngày dòng mới nhất là Reopen có `Date` 2026-11-14 và `TimeSystem.Date` là 2026-11-14 | BR-M11-053 |
| AC-M11-067 | Khách sạn có nhiều dòng nhật ký gồm cả Close và Reopen; CF-30 là 24 giờ (khi có Mở lại ngày) | Mở danh sách; chọn Loại "Mở lại ngày"; chọn khoảng ngày; đổi trang (theo đề xuất mặc định của OQ-M11-007) | Mặc định dòng có `Id` lớn nhất ở trên; lọc Loại chỉ còn dòng Reopen; lọc khoảng ngày chỉ còn dòng có `Date` trong khoảng; phân trang đúng | BR-M11-054 |
| AC-M11-103 | Dòng nhật ký mới nhất là SetDate với `Date` 2026-11-17 | So với `TimeSystem` | `TimeSystem.Date` là 2026-11-17, bằng `Date` của dòng SetDate | BR-M11-053 |
| AC-M11-104 | Khách sạn có dòng Close, Reopen và SetDate; CF-30 là 24 giờ (khi có Mở lại ngày) | Xem Nhật ký đóng ngày; chọn Loại "Sửa ngày hệ thống" | Dòng SetDate hiện Loại "Sửa ngày hệ thống", ngày mới, ngày trước khi sửa, người thực hiện, thời gian và lý do; bộ lọc Loại chỉ còn dòng SetDate | BR-M11-051, BR-M11-054 |
| AC-M11-137 | Khách sạn có dòng Close mới có kết quả kiểm, một dòng Close cũ không có cột kiểm, một dòng Reopen và một dòng SetDate; CF-30 là 24 giờ (khi có Mở lại ngày) | Xem Nhật ký đóng ngày | Dòng Close mới hiện Số kiểm, Số cảnh báo ghi nhận, Số cảnh báo cao, Thời gian kiểm, Tóm tắt kiểm tách từng dòng và bốn số niêm phong; dòng Close cũ hiện "Chưa có dữ liệu kiểm"; dòng Reopen và SetDate không hiện các cột này; không có nút Thêm, Sửa, Xoá | BR-M11-090, BR-M11-050 |
| AC-M11-173 | Nhật ký có 120 dòng (3 trang 50 dòng) | Nhập Từ ngày 2026-11-20 và Đến ngày 2026-11-10; xin trang 9 | Từ ngày lớn hơn Đến ngày: chặn "Từ ngày không được lớn hơn Đến ngày." và không đọc; trang 9 vượt tổng số trang trả danh sách rỗng kèm tổng số dòng 120, không báo lỗi | BR-M11-054 |
| AC-M11-194 | Nhật ký có 120 dòng gồm Đóng ngày, Mở lại ngày và Sửa ngày hệ thống; gọi thẳng API; CF-30 là 24 giờ (khi có Mở lại ngày) | Lọc chỉ `LogFromDate` 2026-11-10 (bỏ trống `LogToDate`); lọc chỉ `LogToDate` 2026-11-12; gửi `LogFromDate` là "abc"; gửi `ActionFilter` bằng 3; gửi `ActionFilter` bằng 2 | Chỉ nhập một đầu: trả dòng có `Date` từ 2026-11-10 trở đi, rồi dòng có `Date` đến hết 2026-11-12; "abc" và `ActionFilter` bằng 3 bị từ chối "Bộ lọc không hợp lệ." và không đọc; `ActionFilter` bằng 2 chỉ còn dòng SetDate | BR-M11-054 |
