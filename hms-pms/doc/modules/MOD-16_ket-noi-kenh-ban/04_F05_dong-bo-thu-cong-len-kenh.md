---
part_of: MOD-16
file: 04_F05_dong-bo-thu-cong-len-kenh.md
kind: function
function: M16-F05
read_first: 00_index.md
also_read: [01_quy-tac-chung.md, 05_du-lieu.md, 07_nghiem-thu_F05.md]
---
### M16-F05 Đồng bộ thủ công lên kênh

#### Mục đích
Cho phép xem trước chênh lệch giữa số phòng trống, giá và Stop Sell của SRS với giá trị đã đẩy lần cuối theo khoảng ngày và loại phòng, đẩy các ô lệch hoặc cả khoảng chọn, và chạy đồng bộ đầy đủ ban đầu. Dùng khi chạy thật lần đầu, sau sự cố, hoặc khi kênh bị sửa tay.

#### Tác nhân và tiền điều kiện
Quản lý khách sạn; Quản trị viên (Đồng bộ đầy đủ khi chuyển chạy thật). Phạm vi `per_hotel`: khách sạn đã chọn, chọn rồi không đổi. Tiền điều kiện: CF-33 bật và kết nối sẵn sàng (BR-M16-075). Chức năng chỉ ghi dòng thay đổi đi, `ChannelAriState` và nhật ký của MOD-16.

#### Hành động và nút

| Mã hành động | Nút hoặc điều khiển | Mô tả | Điều kiện hiển thị hoặc khoá |
|---|---|---|---|
| M16-F05-PREVIEW | Nút Xem trước chênh lệch; ô chọn Loại phòng, Từ ngày, Đến ngày, Nội dung đồng bộ; phân trang | Tính và hiện bảng ô SRS so với ô đã đẩy (BR-M16-077), kèm khung hướng dẫn số phòng trống tuyệt đối (BR-M16-150) | Hiện khi CF-33 bật; khoá khi phạm vi chưa hợp lệ |
| M16-F05-PUSH_DIFF | Nút Đẩy các dòng lệch | Đẩy các ô lệch hoặc chưa đẩy trong phạm vi chọn (BR-M16-078) | Khoá khi kết nối chưa sẵn sàng hoặc khi chưa có `BaselineAt` ở chế độ Chạy thật |
| M16-F05-PUSH_ALL | Nút Đẩy lại toàn bộ khoảng chọn | Đẩy mọi ô trong phạm vi kể cả ô giống (BR-M16-079) | Khoá như Đẩy các dòng lệch |
| M16-F05-FULL_SYNC | Nút Đồng bộ đầy đủ | Đẩy mọi loại phòng đã ánh xạ trên cả cửa sổ và đặt `BaselineAt` (BR-M16-080, BR-M16-081) | Khoá khi chưa có ánh xạ nào hoặc chưa chọn nhóm nguồn khách tra giá |
| - | Nút Xoá lựa chọn | Đặt lại phạm vi về mặc định | Luôn hiện |

#### Trường dữ liệu

Điều khiển của màn hình và cột của bảng xem trước; dữ liệu nguồn là `ChannelAriState` cùng các khung nhìn đọc.

| Trường | Kiểu | Bắt buộc | Giới hạn | Mặc định | Quy tắc |
|---|---|---|---|---|---|
| Loại phòng | danh sách chọn nhiều | có | loại phòng có ánh xạ hoạt động; "Tất cả" | Tất cả | BR-M16-076 |
| Từ ngày và đến ngày | date | có | trong cửa sổ đồng bộ, đến ngày không nhỏ hơn từ ngày | ngày hệ thống và hết cửa sổ | BR-M16-076; BR-M16-015 |
| Nội dung đồng bộ | danh sách chọn | có | Phòng trống và Stop Sell; Giá; Cả hai; mục Giá khoá khi khả năng đẩy giá Không, và phần Stop Sell không đẩy khi khả năng đẩy đóng bán Không (BR-M16-139) | Cả hai (Phòng trống khi khả năng đẩy giá Không) | BR-M16-076; BR-M16-139 |
| Lý do đẩy lại toàn bộ | nvarchar | không | tối đa 200 ký tự | trống | BR-M16-079 |
| Xác nhận "Vẫn đồng bộ" | bit | có khi còn đơn chưa áp | chỉ hiện ở chế độ Chạy thật khi có cảnh báo | false | BR-M16-082 |
| Cột bảng xem trước: ngày, loại phòng | date; nvarchar | không | chỉ đọc | tính ra | BR-M16-077 |
| Cột SRS: số phòng trống, giá, Stop Sell | int; decimal; bit | không | tính tại lúc bấm; giá trống khi thiếu giá; hiện "-" kèm lý do cho giá hoặc Stop Sell khi khả năng tương ứng Không (BR-M16-139) | tính ra | BR-M16-016; BR-M16-077 |
| Cột Đã đẩy: số phòng trống, giá, Stop Sell, thời điểm đẩy (`PushedAt`) | int; decimal; bit; datetime | không | từ `ChannelAriState`; "Chưa đẩy" khi chưa có dòng | tính ra | BR-M16-077 |
| Kết luận của ô | tính ra | không | Giống; Lệch; Chưa đẩy | tính ra | BR-M16-077 |
| Tổng số ô, số ô lệch, số ô chưa đẩy | int | không | chỉ đọc | tính ra | BR-M16-077 |
| Tiến độ: số ô đã gửi, số ô lỗi, số ô còn lại | int | không | chỉ đọc, cập nhật khi đang chạy | tính ra | BR-M16-083 |

#### Quy tắc áp dụng
Quy tắc chung: BR-M16-001, BR-M16-002, BR-M16-003, BR-M16-004, BR-M16-005, BR-M16-006, BR-M16-007, BR-M16-008, BR-M16-009, BR-M16-010, BR-M16-011, BR-M16-012, BR-M16-013, BR-M16-014, BR-M16-015, BR-M16-016, BR-M16-017, BR-M16-018, BR-M16-019, BR-M16-020, BR-M16-021, BR-M16-022, BR-M16-023, BR-M16-024, BR-M16-137, BR-M16-138, BR-M16-139, BR-M16-140, BR-M16-141, BR-M16-142, BR-M16-143, BR-M16-144, BR-M16-145.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M16-075 | PHẢI | Các hành động của chức năng chỉ chạy khi CF-33 bật và kết nối sẵn sàng theo BR-M16-013; riêng Đồng bộ đầy đủ không đòi `BaselineAt` vì chính nó đặt mốc đó. Dùng được ở cả chế độ Thử và Chạy thật; ở chế độ Thử mọi thao tác gửi thao tác thử (BR-M16-014), hoặc chạy khô khi bộ chuyển đổi không có môi trường thử riêng (BR-M16-140). Xem trước chỉ đọc, không ghi gì. | D51 điểm 3, 5; BR-M16-013 |
| BR-M16-076 | PHẢI | Phạm vi chọn gồm loại phòng (một, nhiều hoặc tất cả loại đã ánh xạ), từ ngày, đến ngày trong cửa sổ đồng bộ (BR-M16-015) và nội dung (Phòng trống và Stop Sell; Giá; Cả hai). Khoảng ngoài cửa sổ hoặc loại phòng chưa ánh xạ bị chặn. Đồng bộ đầy đủ có phạm vi cố định: mọi loại phòng đã ánh xạ, cả cửa sổ, cả hai nội dung. | DC-20; BR-M16-015 |
| BR-M16-077 | PHẢI | `M16-F05-PREVIEW` tính tại lúc bấm và không lưu: mỗi ô (loại phòng, ngày) hiện số phòng trống, giá (đã gồm thuế phí) và Stop Sell theo SRS (BR-M16-016), giá trị đã đẩy lần cuối từ `ChannelAriState` kèm `PushedAt` (hoặc "Chưa đẩy") và kết luận Giống, Lệch hoặc Chưa đẩy; kèm tổng số ô, số ô lệch, số ô chưa đẩy; phân trang theo BR-M16-023. Bản xem trước chỉ để tham khảo: lệnh đẩy tính lại tại lúc đẩy nên số ô thực có thể khác. | D51 điểm 3; INV-32 |
| BR-M16-078 | PHẢI | `M16-F05-PUSH_DIFF` ghi dòng thay đổi nguồn `MANUAL` cho phạm vi chọn (`ForceAll` false) rồi chạy ngay theo LF-M16-04; chỉ ô lệch hoặc chưa đẩy tại lúc đẩy được gửi; khi bộ chuyển đổi có khả năng lấy số phòng trống hiện có thì ô còn được so với số đọc từ kênh (BR-M16-149). Kết quả báo số ô đã gửi, số ô được kênh xác nhận và số ô lỗi. | XF-34; BR-M16-017 |
| BR-M16-079 | PHẢI | `M16-F05-PUSH_ALL` như PUSH_DIFF nhưng `ForceAll` true: gửi mọi ô trong phạm vi kể cả ô giống, dùng khi kênh bị sửa tay hoặc nghi ngờ lệch. Hộp xác nhận nêu số ô sẽ gửi; lý do tuỳ chọn tối đa 200 ký tự ghi vào nhật ký. | BR-M16-017; mục 12 hợp đồng |
| BR-M16-080 | PHẢI | `M16-F05-FULL_SYNC` trong một giao dịch ghi dòng thay đổi nguồn `FULL` (`ForceAll` true, loại Cả hai, mang một `RunId` mới) cho mọi loại phòng đã ánh xạ trên cả cửa sổ và chuyển mọi dòng Pending cũ của khách sạn sang Skipped (bị thay thế); rồi chạy ngay như PUSH_ALL. Người dùng xác nhận một lần; hành động nên có lý do ghi nhật ký nhưng không bắt buộc. | XF-37 bước 5; mục 12 hợp đồng |
| BR-M16-081 | PHẢI | Khi mọi dòng nguồn `FULL` của một `RunId` sang Done, hệ thống đặt `BaselineAt` bằng thời điểm bắt đầu lần chạy đó (sự kiện phát sinh trong lúc chạy đã ghi dòng thay đổi riêng nên job bù ở lượt kế). Còn dòng Failed hoặc Pending thì chưa đặt `BaselineAt`; các dòng đó thử lại theo BR-M16-012 và `BaselineAt` được đặt ngay khi dòng cuối của `RunId` xong. Job đẩy tự động chỉ chạy sau khi có `BaselineAt` (BR-M16-013). | XF-37 bước 5; BR-M16-002 |
| BR-M16-082 | PHẢI | Ở chế độ Chạy thật, trước khi Đồng bộ đầy đủ hệ thống kiểm còn đơn kênh ở New, Applying hoặc NeedAction có ngày trả không nhỏ hơn ngày hệ thống (đơn mà số phòng trống chưa trừ). Nếu có thì hiện cảnh báo nêu số đơn kèm lối tới M16-F07; người dùng phải chọn "Vẫn đồng bộ" mới chạy và lựa chọn ghi vào nhật ký. Chế độ Thử không cảnh báo. | GAP-48; XF-37 bước 5 |
| BR-M16-083 | PHẢI | Đồng bộ thủ công chạy nền theo lô; màn hình hiện tiến độ (số ô đã gửi, đã lỗi, còn lại) và kết quả cuối, đóng màn hình không dừng lượt chạy. Một khách sạn chỉ có một lượt đẩy chạy tại một thời điểm (thuê hạn Push dùng chung với job): bấm khi đang có lượt chạy thì trả "Đang có lượt đồng bộ chạy". Đồng bộ KHÔNG chặn đặt phòng; số liệu SRS đổi trong lúc chạy được job bù ở lượt kế vì sự kiện vẫn ghi dòng thay đổi. | TX-23; BR-M16-003 |
| BR-M16-084 | PHẢI | Mỗi lần đồng bộ thủ công ghi một dòng nhật ký tổng (người thực hiện, phạm vi, số ô, kết quả, `IsTest`) ngoài các dòng của từng lần gọi. Ở chế độ Thử có môi trường thử riêng các dòng mang `IsTest` true và `ChannelAriState` vẫn được ghi để xem trước hoạt động, rồi bị xoá khi chuyển Chạy thật (BR-M16-034); khi chạy khô các dòng mang `IsTest` true nhưng `ChannelAriState` không được ghi (BR-M16-140). | BR-M16-022; mục 12 hợp đồng |

#### Luồng
Áp dụng LF-M16-04. Bước khác biệt của Đồng bộ đầy đủ ban đầu:

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | Quản trị viên | Bấm Đồng bộ đầy đủ | Hệ thống kiểm đơn kênh chưa áp ở chế độ Chạy thật; có thì hiện cảnh báo (BR-M16-082) |
| 2 | Hệ thống | Ghi dòng `FULL` cho mọi loại phòng đã ánh xạ trên cả cửa sổ, chuyển dòng Pending cũ sang Skipped trong một giao dịch | Lỗi ghi: không đổi gì (BR-M16-080) |
| 3 | Hệ thống | Chạy nền các dòng `FULL`; tính lại từng ô, gửi cả ô giống, ghi `ChannelAriState` cho ô được kênh xác nhận | Ô lỗi: dòng Failed hoặc Pending thử lại (BR-M16-012) |
| 4 | Hệ thống | Mọi dòng của `RunId` Done thì đặt `BaselineAt` | Job đẩy tự động bắt đầu chạy (BR-M16-081) |

#### Hậu điều kiện
Phạm vi đã chọn được đẩy theo yêu cầu và `ChannelAriState` ghi đúng các ô kênh đã xác nhận. Sau Đồng bộ đầy đủ thành công `BaselineAt` có giá trị và kênh khớp SRS cho cả cửa sổ. Không có dữ liệu của module khác thay đổi.

#### Nghiệm thu
AC-M16-064, AC-M16-065, AC-M16-066, AC-M16-067, AC-M16-068, AC-M16-069, AC-M16-070, AC-M16-071, AC-M16-143, AC-M16-144, AC-M16-146, AC-M16-155.

#### Nguồn
`HOTELLINK_tai-lieu-cong-khai.md` (kiểm thử bằng giao dịch thử trước khi đồng bộ thời gian thực; cửa sổ tới 720 ngày); D51 điểm 3, 4 và 5 (đồng bộ thủ công có xem trước chênh lệch, đồng bộ đầy đủ, chế độ thử); hợp đồng bản 0.4.15: XF-34, XF-37, DC-20, INV-32. D82 (nội dung đồng bộ theo khả năng, chạy khô khi không có môi trường thử riêng, so với số phòng trống đọc từ kênh) và hợp đồng bản 0.4.36: DC-21, EP-21. Nguồn cũ không có chức năng này: toàn bộ là thiết kế mới của người viết.

