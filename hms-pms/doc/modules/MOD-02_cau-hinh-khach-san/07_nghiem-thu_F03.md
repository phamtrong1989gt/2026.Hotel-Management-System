---
part_of: MOD-02
file: 07_nghiem-thu_F03.md
kind: acceptance
function: M02-F03
read_first: 00_index.md
also_read: [04_F03_tang.md]
---
# MOD-02 Nghiệm thu M02-F03 Tầng

| Mã | Cho trước | Khi | Thì | Quy tắc liên quan |
|---|---|---|---|---|
| AC-M02-032 | Tab Tầng, thanh tab ngang đang chọn khu vực Z1 | Thêm dòng tầng; sau đó sửa tầng đã lưu | `ZoneId` điền sẵn là Z1; khi sửa không đổi được `ZoneId` | BR-M02-027 |
| AC-M02-033 | Khu vực Z1 đã có tầng "Tầng 1" (`Order` 1) và "Tầng 2" (`Order` 2); dòng thêm tầng đang mở ở Z1; khu vực Z2 chưa có tầng | Xem ô `Order` ở Z1 và ở Z2; xoá trắng ô `Order` ở Z1 rồi Lưu; sau đó nhập `Order` 3 | Ô điền sẵn 3 ở Z1 (lớn nhất 2 cộng 1) và 1 ở Z2 (chưa có tầng); lần xoá trắng: dòng chưa hợp lệ, Lưu khoá và hệ thống không điền lại; nhập 3: lưu được | BR-M02-028 |
| AC-M02-034 | Bảng `Floor` | Xem cột của tab Tầng và cấu trúc bảng | Không có cột `Type` | BR-M02-029 |
| AC-M02-116 | Khách sạn có hai khu vực "Toà A" và "Toà B"; tầng "Tầng 5" đã có ở "Toà A" | Thêm tầng "Tầng 5" ở "Toà B"; thêm lại tầng "Tầng 5" ở "Toà A"; thêm tầng "TẦNG 5 " (chữ hoa, có khoảng trắng cuối) ở "Toà A" | Lần một lưu được; lần hai và lần ba bị từ chối với "Tên đã tồn tại" dưới ô `Name` | BR-M02-006, BR-M02-095 |
| AC-M02-119 | Tầng "Tầng 12" còn 14 phòng đang Sử dụng | Tắt công tắc Trạng thái của tầng; bấm nút Ngừng sử dụng các phòng của tầng, xem trước, xác nhận; tắt lại công tắc | Lần đầu bị chặn kèm nút dẫn tới tab Phòng đã lọc theo tầng; sau khi 14 phòng Ngừng sử dụng thì tắt công tắc tầng lưu được | BR-M02-097, BR-M02-012 |
| AC-M02-213 | Dòng thêm tầng đang mở; khu vực "Toà A" đang Ngừng sử dụng và có một tầng đã Ngừng sử dụng | Nhập `Order` -1, 10000, 1,5 và 0; gửi thẳng lệnh `Order` 10000; thêm tầng dưới "Toà A"; bật lại tầng đã ngừng của "Toà A" | -1, 10000 và 1,5 bị từ chối "Thứ tự phải là số nguyên từ 0 đến 9999" ở giao diện và ở máy chủ; 0 lưu được; hai tầng cùng `Order` được phép; thêm tầng dưới khu vực đang Ngừng sử dụng bị từ chối "Khu vực Toà A đã ngừng sử dụng"; bật lại tầng khi khu vực còn ngừng bị từ chối "Hãy dùng lại khu vực Toà A trước" | BR-M02-028, BR-M02-151, BR-M02-152 |
