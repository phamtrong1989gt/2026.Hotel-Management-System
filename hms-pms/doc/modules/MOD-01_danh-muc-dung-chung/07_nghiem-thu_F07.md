---
part_of: MOD-01
file: 07_nghiem-thu_F07.md
kind: acceptance
function: M01-F07
read_first: 00_index.md
also_read: [04_F07_hinh-thuc-thanh-toan.md]
---
# MOD-01 Nghiệm thu M01-F07 Hình thức thanh toán

| Mã | Cho trước | Khi | Thì | Quy tắc liên quan |
|---|---|---|---|---|
| AC-M01-030 | Hình thức thanh toán đang được một `Reservation` tham chiếu | Bấm Xoá | Hệ thống chặn xoá | BR-M01-030 |
| AC-M01-031 | Đơn có hình thức thanh toán "Tiền mặt" và đã có giao dịch | Đổi hình thức thanh toán của đơn sang "Chuyển khoản" | Không có giao dịch nào được tạo hay đổi; số dư công nợ không đổi | BR-M01-029 |
| AC-M01-035 | Form tạo đơn đặt phòng ở MOD-06 đang mở | Người dùng không chọn hình thức thanh toán rồi bấm Lưu | Đơn không được lưu và form báo thiếu hình thức thanh toán; chọn một hình thức đang Sử dụng thì lưu được; hình thức Ngừng sử dụng không có trong danh sách chọn | BR-M01-031, BR-M01-010 |
