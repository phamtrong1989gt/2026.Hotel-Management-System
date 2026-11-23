---
part_of: MOD-02
file: 07_nghiem-thu_F08.md
kind: acceptance
function: M02-F08
read_first: 00_index.md
also_read: [04_F08_ghi-chu-nang-cao-gan-phong.md]
---
# MOD-02 Nghiệm thu M02-F08 Ghi chú nâng cao gắn phòng

| Mã | Cho trước | Khi | Thì | Quy tắc liên quan |
|---|---|---|---|---|
| AC-M02-064 | Có ghi chú "View đẹp" đang Sử dụng ở MOD-01 | Gắn ghi chú đó cho phòng "201" | Lưu một dòng (phòng "201", "View đẹp"); phòng hiện nhãn | BR-M02-053 |
| AC-M02-065 | Phòng "201" đã có nhãn "View đẹp"; có nhãn "Cũ" đã Ngừng sử dụng, đã gắn cho phòng "202" từ trước | Gắn lại "View đẹp" cho "201"; mở danh sách chọn nhãn; mở phòng "202" | Gắn lại bị từ chối với "Phòng đã có ghi chú này"; "Cũ" không có trong danh sách chọn; phòng "202" vẫn hiển thị nhãn "Cũ" | BR-M02-053 |
| AC-M02-066 | Phòng "201" có hai nhãn: một `GuestFacing`, một `InternalOnly` | Mở danh sách ghi chú của phòng | Hiện cả hai nhãn kèm `Type`; hệ thống lưu cả hai loại | BR-M02-054 |
| AC-M02-067 | Phòng "201" đang có nhãn "View đẹp" | Gỡ nhãn rồi xác nhận | Dòng nối bị xoá; bản ghi "View đẹp" ở MOD-01 còn nguyên | BR-M02-055 |
| AC-M02-154 | Ghi chú nâng cao "Gần thang máy" ở MOD-01 có `Type` trống; phòng "201" chưa có ghi chú này và đã có một ghi chú `GuestFacing` | Gắn ghi chú "Gần thang máy" cho phòng "201"; mở danh sách ghi chú của phòng | Gắn được và không báo lỗi; dòng ghi chú hiện `Type` là "Chưa phân loại"; hai nhãn cùng hiện; MOD-02 không đổi hay suy ra `Type` và không ẩn nhãn nào | BR-M02-054 |
