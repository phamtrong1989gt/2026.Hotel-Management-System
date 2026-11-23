---
part_of: MOD-02
file: 07_nghiem-thu_F04.md
kind: acceptance
function: M02-F04
read_first: 00_index.md
also_read: [04_F04_loai-phong.md]
---
# MOD-02 Nghiệm thu M02-F04 Loại phòng

| Mã | Cho trước | Khi | Thì | Quy tắc liên quan |
|---|---|---|---|---|
| AC-M02-035 | Dòng thêm loại phòng đang mở | Không nhập `GuestNumber` | `GuestNumber` mặc định 2; lưu được | BR-M02-030 |
| AC-M02-036 | Khách sạn A đã có loại phòng "Standard" (`Order` 1) và "Deluxe" (`Order` 5); khách sạn B chưa có loại phòng; dòng thêm loại phòng đang mở | Xem ô `Order` ở A và ở B; xoá trắng ô `Order` ở A rồi Lưu | Ô điền sẵn 6 ở A (lớn nhất 5 cộng 1) và 1 ở B; sau khi xoá trắng dòng chưa hợp lệ, Lưu khoá và hệ thống không điền lại | BR-M02-031 |
| AC-M02-037 | Loại phòng L1 còn phòng và đã có phòng-đơn; loại phòng L2 chưa được tham chiếu | Bấm Xoá L1; tắt Trạng thái L1 khi còn phòng đang Sử dụng; bấm Xoá L2 | L1 bị chặn xoá; tắt Trạng thái của L1 bị chặn cho tới khi mọi phòng Ngừng sử dụng; L2 xoá được sau xác nhận | BR-M02-012, BR-M02-032 |
| AC-M02-214 | Dòng thêm loại phòng đang mở | Nhập `GuestNumber` 0, 21, 1,5, 1 và 20; nhập `Order` -1 và 10000; gửi thẳng lệnh `GuestNumber` 0 | 0, 21 và 1,5 bị từ chối "Sức chứa phải là số nguyên từ 1 đến 20"; `Order` -1 và 10000 bị từ chối "Thứ tự phải là số nguyên từ 0 đến 9999"; cả hai ở giao diện lẫn máy chủ và không ghi gì; 1 và 20 lưu được | BR-M02-030, BR-M02-031, BR-M02-151 |
