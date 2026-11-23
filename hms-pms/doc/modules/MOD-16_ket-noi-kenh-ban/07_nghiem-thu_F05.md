---
part_of: MOD-16
file: 07_nghiem-thu_F05.md
kind: acceptance
function: M16-F05
read_first: 00_index.md
also_read: [04_F05_dong-bo-thu-cong-len-kenh.md]
---
# MOD-16 Nghiệm thu M16-F05 Đồng bộ thủ công lên kênh

| Mã | Cho trước | Khi | Thì | Quy tắc liên quan |
|---|---|---|---|---|
| AC-M16-064 | Kết nối ở chế độ Thử đã sẵn sàng; một kết nối khác ở Chạy thật chưa có `BaselineAt` | (a) Xem trước; (b) Đẩy các dòng lệch; (c) Đồng bộ đầy đủ; (d) chọn từ ngày 2026-11-10 khi ngày hệ thống 2026-11-18; (e) chọn loại phòng chưa ánh xạ | (a) chạy được ở cả hai chế độ và chỉ đọc; (b) bị khoá khi Chạy thật chưa có `BaselineAt`; (c) chạy được; (d) và (e) bị chặn | BR-M16-075, BR-M16-076 |
| AC-M16-065 | Phạm vi Deluxe 2026-12-01 đến 2026-12-31 trong đó 5 ô lệch, 3 ô chưa từng đẩy | Bấm Xem trước chênh lệch | Bảng hiện từng ô số phòng, giá (đã gồm thuế phí), Stop Sell của SRS và đã đẩy kèm `PushedAt`, kết luận Giống, Lệch, Chưa đẩy; tổng 31 ô, 5 lệch, 3 chưa đẩy; không ghi dữ liệu; số ô thực lúc đẩy có thể khác | BR-M16-077 |
| AC-M16-066 | 5 ô lệch trong phạm vi chọn | Bấm Đẩy các dòng lệch | Ghi dòng nguồn `MANUAL` với `ForceAll` false và chạy ngay; chỉ 5 ô được gửi; kết quả báo số đã gửi, số được kênh xác nhận, số lỗi | BR-M16-078 |
| AC-M16-067 | Phạm vi 31 ô, trong đó 26 ô giống | Bấm Đẩy lại toàn bộ khoảng chọn và xác nhận | Hộp xác nhận nêu 31 ô; cả 31 ô được gửi kể cả ô giống; nhật ký tổng ghi người thực hiện, phạm vi, số ô | BR-M16-079 |
| AC-M16-068 | Chế độ Chạy thật, 3 loại phòng ánh xạ, cửa sổ 365 ngày, còn 10 dòng Pending cũ | Bấm Đồng bộ đầy đủ; một dòng `FULL` lỗi `TAM_THOI` rồi thành công ở lần thử lại | Trong một giao dịch ghi 3 dòng `FULL` (`ForceAll` true, cùng `RunId`) và chuyển 10 dòng cũ sang Skipped; `BaselineAt` chưa đặt khi còn dòng lỗi và được đặt bằng thời điểm bắt đầu ngay khi dòng cuối Done; sau đó job đẩy tự chạy | BR-M16-080, BR-M16-081 |
| AC-M16-069 | Chế độ Chạy thật; còn 2 đơn kênh NeedAction có ngày trả sau ngày hệ thống; một khách sạn khác ở chế độ Thử | Bấm Đồng bộ đầy đủ ở cả hai | Chế độ Chạy thật hiện cảnh báo 2 đơn kèm lối tới M16-F07 và chỉ chạy khi chọn "Vẫn đồng bộ", lựa chọn được ghi nhật ký; chế độ Thử không cảnh báo | BR-M16-082 |
| AC-M16-070 | Đồng bộ đang chạy; lễ tân đặt phòng mới trong lúc chạy | Đóng màn hình; bấm Đẩy các dòng lệch lần nữa | Lượt chạy tiếp tục sau khi đóng; bấm lại trả "Đang có lượt đồng bộ chạy"; việc đặt phòng không bị chặn; thay đổi phát sinh ghi dòng riêng và job bù ở lượt kế | BR-M16-083 |
| AC-M16-071 | Bộ chuyển đổi có môi trường thử riêng (không có thì áp AC-M16-144); kết nối ở chế độ Thử | Đồng bộ thủ công rồi chuyển sang Chạy thật | Nhật ký tổng cùng các dòng gọi mang `IsTest` true; `ChannelAriState` được ghi lúc thử và bị xoá khi chuyển Chạy thật | BR-M16-084 |
| AC-M16-144 | Bộ chuyển đổi khai môi trường thử riêng Không; kết nối ở chế độ Thử, kết nối sẵn sàng, 3 loại phòng đã ánh xạ; kênh có 2 đơn | Quản trị viên bấm Đồng bộ đầy đủ rồi nhân viên bấm Kéo ngay | Mỗi lô ghi một dòng nhật ký `IsTest` true với thông điệp "Chạy khô: chưa gửi lên kênh" và kênh không nhận lệnh đẩy hay lệnh xác nhận nào; các dòng `FULL` sang Done, `BaselineAt` có giá trị, `ChannelAriState` không có dòng nào; 2 đơn ghi TestOnly, `AckState` 0, `PullCursor` không dời; điều kiện (e) của BR-M16-033 đạt; sau Chuyển sang chạy thật lô đầu gửi lệnh ghi thật tới kênh | BR-M16-140, BR-M16-014, BR-M16-033 |
