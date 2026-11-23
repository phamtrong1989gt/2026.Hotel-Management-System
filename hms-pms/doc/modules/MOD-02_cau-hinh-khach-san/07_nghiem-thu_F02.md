---
part_of: MOD-02
file: 07_nghiem-thu_F02.md
kind: acceptance
function: M02-F02
read_first: 00_index.md
also_read: [04_F02_khu-vuc.md]
---
# MOD-02 Nghiệm thu M02-F02 Khu vực

| Mã | Cho trước | Khi | Thì | Quy tắc liên quan |
|---|---|---|---|---|
| AC-M02-016 | Khu vực còn một tầng đang Sử dụng | Tắt công tắc Trạng thái của khu vực rồi Lưu; sau đó ngừng sử dụng mọi phòng của khu vực bằng thao tác hàng loạt (BR-M02-096), ngừng sử dụng tầng rồi tắt lại | Lần đầu bị chặn; sau khi con đã Ngừng sử dụng thì lưu được | BR-M02-012, BR-M02-096 |
| AC-M02-027 | Dòng thêm khu vực đang mở | Không chọn `Type`, nhập `Code` và `Name`, bấm Lưu; thêm hai khu vực khác với `Type` Kitchen và SPA | `Type` mặc định là Other (3); hệ thống hiện cảnh báo "Khu vực loại khác Hotel sẽ không hiện trên sơ đồ phòng" và VẪN lưu; khu vực Kitchen và SPA lưu được và không hiện cảnh báo này | BR-M02-023, BR-M02-024 |
| AC-M02-028 | Dòng thêm khu vực đang mở | Chọn `Type` Hotel, nhập `Code` và `Name`, bấm Lưu | Lưu thành công, không có cảnh báo về sơ đồ phòng | BR-M02-024 |
| AC-M02-029 | Khách sạn có bốn khu vực với `Type` lần lượt Hotel, Kitchen, SPA, Other, đều Sử dụng | Mở hộp thoại thêm phòng | Danh sách khu vực chỉ có khu vực Hotel; Kitchen, SPA, Other không có | BR-M02-025 |
| AC-M02-030 | Khu vực Z1 loại Hotel đang có phòng | Đổi `Type` của Z1 sang SPA rồi Lưu | Từ chối với "Khu vực đang có phòng, không thể đổi sang loại khác Hotel"; `Type` giữ Hotel | BR-M02-026 |
| AC-M02-118 | Khu vực "Toà A" còn 14 phòng đang Sử dụng thuộc tầng "Tầng 12" | Tắt công tắc Trạng thái của khu vực; bấm nút Ngừng sử dụng các phòng của khu vực, xem trước, xác nhận; sau đó ngừng sử dụng các tầng rồi tắt lại công tắc khu vực | Lần đầu bị chặn kèm nút dẫn tới tab Phòng đã lọc theo khu vực với 14 phòng được chọn; sau thao tác 14 phòng Ngừng sử dụng; ngừng sử dụng tầng rồi khu vực lưu được | BR-M02-096, BR-M02-012 |
