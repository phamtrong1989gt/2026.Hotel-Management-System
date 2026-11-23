---
part_of: MOD-07
file: 07_nghiem-thu_F05.md
kind: acceptance
function: M07-F05
read_first: 00_index.md
also_read: [04_F05_han-khai-bao-va-thoi-han-luu.md]
---
# MOD-07 Nghiệm thu M07-F05 Hạn khai báo và thời hạn lưu

| Mã | Cho trước | Khi | Thì | Quy tắc liên quan |
|---|---|---|---|---|
| AC-M07-049 | Khách sạn chưa có hàng `StayDeclarationSetting` | Mở M07-F05, bấm Sửa rồi Lưu không đổi giá trị; lưu lần hai | Màn hình hiện 23:00, 08:00, 12, 4, 10 năm, ngưỡng tuổi 12 và bộ chuyển đổi mặc định kèm "Đang dùng mặc định"; hạn khai báo và `GuestKind` tính theo mặc định; sau Lưu có đúng một hàng cho khách sạn; lưu lần hai không tạo hàng thứ hai | BR-M07-046 |
| AC-M07-050 | M07-F05 đang sửa | Nhập `ForeignDeadlineHours` 0 rồi 73; `ExportFileRetentionHours` 0 rồi 25; `RecordRetentionYears` 0 rồi 31; để trống một ô; rồi nhập giá trị hợp lệ | Các trường hợp đầu khoá nút Lưu; giá trị hợp lệ (số giờ hạn từ 1 đến 72, số giờ giữ file từ 1 đến 24, số năm lưu hồ sơ từ 1 đến 30, giờ phút từ 00:00 đến 23:59) lưu được; màn hình không có ô nhập mã quốc tịch trong nước | BR-M07-047 |
| AC-M07-051 | Một lô cũ có `FileExpiresAt` đã tính theo 24 giờ; hồ sơ khách nước ngoài chưa khai báo có hạn theo 12 giờ | Đổi `ExportFileRetentionHours` sang 6 và `ForeignDeadlineHours` sang 24 | Lô cũ giữ `FileExpiresAt`; lô mới dùng 6 giờ; hạn của hồ sơ khách nước ngoài chưa khai báo tính theo 24 giờ ở lần truy vấn kế tiếp | BR-M07-048 |
| AC-M07-052 | Quản trị viên đổi `ForeignDeadlineHours` từ 12 sang 24 | Xem nhật ký thao tác của core | Có một dòng với giá trị trước 12 và sau 24, người và thời điểm; `UpdatedDate`, `UpdatedUser` được điền | BR-M07-049 |
| AC-M07-081 | Khách sạn Hải Đăng giữ cấu hình mặc định; khách sạn Biển Xanh đặt `ForeignDeadlineHours` 24 | Khách Việt Nam nhận phòng 23:30 và khách nước ngoài nhận phòng 21:30 ở cả hai khách sạn; xem M07-F04 | Hải Đăng: hạn khách Việt Nam 08:00 hôm sau, hạn khách nước ngoài 09:30 hôm sau; Biển Xanh: hạn khách Việt Nam 08:00 hôm sau, hạn khách nước ngoài 21:30 hôm sau; đổi cấu hình có hiệu lực ngay ở lần truy vấn kế tiếp; cấu hình của khách sạn này không đổi hạn của khách sạn kia | BR-M07-041, BR-M07-048, BR-M07-046 |
| AC-M07-120 | M07-F05 đang sửa; khách sạn chưa có hàng cấu hình | Nhập `NoIdAgeThreshold` -1, rồi 19, rồi để trống, rồi 0, rồi 12; mở một khách sạn khác chưa lưu | -1, 19 và trống khoá nút Lưu; 0 và 12 lưu được, 0 nghĩa là khách tick ở mọi tuổi vẫn `THIEU_GIAY_TO`; khách sạn chưa có hàng hiện 12 kèm "Đang dùng mặc định" | BR-M07-091, BR-M07-046 |
| AC-M07-121 | M07-F05 đang sửa | Nhập `DomesticCutoffTime` 23:00 với `DomesticNextDayDeadlineTime` 23:00; với 23:30; với 08:00; gọi thẳng API lưu cặp 23:00 và 23:30 | Hai giá trị bằng nhau và giờ hôm sau muộn hơn đều khoá nút Lưu và hiện "Giờ hạn sáng hôm sau phải sớm hơn giờ hạn trong ngày", máy chủ từ chối cùng thông điệp; cặp 23:00 và 08:00 lưu được | BR-M07-092, BR-M07-047 |
| AC-M07-122 | Giai đoạn 1 chỉ có bộ chuyển đổi mặc định chạy thử; khách sạn chưa chỉnh `FormatCode` | Mở M07-F05 xem ô Bộ chuyển đổi định dạng; gọi thẳng API lưu `FormatCode` "KHONG_TON_TAI"; lưu để trống rồi xuất một lô; đổi `FormatCode` sau đó rồi xem lô cũ | Ô chọn chỉ có bộ chuyển đổi mặc định; mã "KHONG_TON_TAI" bị từ chối; để trống nghĩa là bộ mặc định; lô xuất lưu `FormatCode` đúng bộ đã dùng; lô cũ giữ `FormatCode` đã dùng khi cấu hình đổi | BR-M07-093, BR-M07-028 |
