---
part_of: MOD-01
file: 07_nghiem-thu_F02.md
kind: acceptance
function: M01-F02
read_first: 00_index.md
also_read: [04_F02_hang-khach.md]
---
# MOD-01 Nghiệm thu M01-F02 Hạng khách

| Mã | Cho trước | Khi | Thì | Quy tắc liên quan |
|---|---|---|---|---|
| AC-M01-021 | Hộp thoại Hạng khách đang mở | Nhập `Note` 2001 ký tự | Nút Lưu bị khoá; `Note` để trống vẫn lưu được | BR-M01-019 |
| AC-M01-025 | Hạng khách đang được một `Customer` tham chiếu | Bấm Xoá | Hệ thống chặn xoá | BR-M01-022 |
| AC-M01-032 | Khách thuộc hạng "VIP" | Đổi hạng của khách sang "Thường" | Giá phòng của đơn đã có không đổi; giá của đơn mới tính theo bảng giá, không theo hạng | BR-M01-020 |
| AC-M01-033 | Hạng "VIP" có `IsHighlighted` true, hạng "Thường" có `IsHighlighted` false; khách A thuộc "VIP", khách B thuộc "Thường" | Mở đơn hoặc Check-in cho khách A, rồi cho khách B; sau đó đổi `IsHighlighted` của "Thường" sang true và mở đơn của khách B | Giao diện (do MOD-06) hiện banner nổi bật cho khách A và không hiện cho khách B; sau khi đổi cờ thì lần mở đơn của khách B có banner | BR-M01-021 |
| AC-M01-043 | Hộp thoại Hạng khách ở chế độ thêm | Nhập `Code` và `Name` hợp lệ, không bật ô Nổi bật, bấm Lưu; mở sửa, bật ô Nổi bật rồi Lưu | Lần lưu đầu `IsHighlighted` false; sau lần sửa `IsHighlighted` true; VW-10 trả cột `IsHighlighted` của `GuestClass` đúng giá trị | BR-M01-021 |
