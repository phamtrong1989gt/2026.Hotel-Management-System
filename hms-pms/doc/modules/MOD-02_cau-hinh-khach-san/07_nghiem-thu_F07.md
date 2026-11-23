---
part_of: MOD-02
file: 07_nghiem-thu_F07.md
kind: acceptance
function: M02-F07
read_first: 00_index.md
also_read: [04_F07_phong-thong-nhau.md]
---
# MOD-02 Nghiệm thu M02-F07 Phòng thông nhau

| Mã | Cho trước | Khi | Thì | Quy tắc liên quan |
|---|---|---|---|---|
| AC-M02-059 | Phòng "201" và "202" cùng khách sạn, chưa thông nhau | Thêm cặp (201, 202); sau đó thêm cặp (202, 201) | Lần đầu lưu một dòng với `RoomId` nhỏ hơn đứng trước; lần hai bị từ chối với "Hai phòng này đã thông nhau" | BR-M02-049 |
| AC-M02-060 | Hộp thoại sửa phòng "201" đang mở | Mở danh sách chọn phòng thông nhau; gửi lệnh nối phòng "201" với chính nó thẳng tới máy chủ | Danh sách chọn không có chính phòng "201"; lệnh nối với chính nó bị từ chối | BR-M02-050 |
| AC-M02-061 | Phòng "301" thuộc khách sạn B; phòng "205" của khách sạn A đã Ngừng sử dụng | Mở danh sách chọn phòng thông nhau cho phòng "201" của khách sạn A; gửi lệnh nối "201" với "301" thẳng tới máy chủ | Danh sách chọn không có "301" và "205"; lệnh nối với "301" bị từ chối | BR-M02-050, BR-M02-051 |
| AC-M02-062 | Phòng "201" đã thông nhau với "202" | Thêm cặp (201, 203) | Lưu thành công; "201" có hai liên kết | BR-M02-051 |
| AC-M02-063 | Cặp (201, 202) đang có; một đơn đoàn đã xếp vào hai phòng này | Bấm Xoá liên kết rồi xác nhận | Cặp bị xoá thật; đơn đã xếp không đổi; việc xếp phòng không bị chặn dù thiếu hay có cặp | BR-M02-052 |
