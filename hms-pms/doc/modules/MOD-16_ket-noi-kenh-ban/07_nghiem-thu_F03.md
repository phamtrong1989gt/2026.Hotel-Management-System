---
part_of: MOD-16
file: 07_nghiem-thu_F03.md
kind: acceptance
function: M16-F03
read_first: 00_index.md
also_read: [04_F03_dong-ban-stop-sell.md]
---
# MOD-16 Nghiệm thu M16-F03 Đóng bán (Stop Sell)

| Mã | Cho trước | Khi | Thì | Quy tắc liên quan |
|---|---|---|---|---|
| AC-M16-042 | Ngày hệ thống 2026-11-18; Deluxe đã ánh xạ, Family chưa ánh xạ | Thêm quy tắc đóng bán: (a) từ ngày 2026-11-17; (b) đến ngày nhỏ hơn từ ngày; (c) đến ngày 2028-12-01; (d) thiếu lý do; (e) loại phòng Family; (f) Deluxe từ 2026-12-24 đến 2026-12-26 lý do "Sửa hồ bơi" | (a) đến (e) bị chặn và nêu điều kiện sai; (f) lưu được | BR-M16-048 |
| AC-M16-043 | Quy tắc đóng bán Deluxe 2026-12-24 đến 2026-12-26 đang hiệu lực | Lễ tân tạo đơn Deluxe ngày 2026-12-25 trong SRS | Đơn tạo được, không bị chặn; số phòng trống SRS (VW-02) không đổi; chỉ ô trên kênh ở Stop Sell | BR-M16-049, BR-M16-050 |
| AC-M16-044 | Hai quy tắc Deluxe 2026-12-24 đến 2026-12-26 và 2026-12-26 đến 2026-12-28; ô Standard 2026-12-30 thiếu giá, `CloseWhenNoPrice` bật | Job tính Stop Sell | Deluxe từ 24 đến 28 đều Stop Sell (hợp của hai quy tắc, ngày 26 chỉ một ô); Standard 2026-12-30 Stop Sell và không đẩy giá; quy tắc cho mọi loại phòng áp cả loại phòng ánh xạ sau đó | BR-M16-050, BR-M16-066 |
| AC-M16-045 | Có 4 loại phòng đã ánh xạ | Lưu quy tắc đóng bán cho mọi loại phòng; sau đó lưu quy tắc trùng hoàn toàn | Trong cùng giao dịch có 4 dòng thay đổi nguồn `MANUAL` loại Phòng trống và Stop Sell; lượt đẩy kế đẩy Stop Sell; quy tắc trùng chỉ cảnh báo mềm, không chặn | BR-M16-051 |
| AC-M16-046 | Quy tắc đang hiệu lực Deluxe 2026-12-24 đến 2026-12-26 và một quy tắc đã hết hạn | Sửa đến ngày thành 2026-12-30; tìm cách đổi loại phòng; tìm nút Sửa của quy tắc hết hạn | Sửa được và ghi dòng thay đổi cho hợp khoảng cũ và mới; không có ô đổi loại phòng; quy tắc hết hạn không có nút Sửa | BR-M16-052 |
| AC-M16-047 | Quy tắc Deluxe 2026-12-24 đến 2026-12-26 đang hiệu lực | Mở bán lại không lý do; rồi có lý do; tìm nút xoá | Thiếu lý do bị từ chối; sau đó `IsActive` false, `ClosedAt` và `ClosedBy` ghi, có dòng thay đổi cho phần từ ngày hệ thống trở đi, lượt đẩy kế mở bán lại ô trên kênh; không có nút xoá | BR-M16-053 |
| AC-M16-048 | Quy tắc có đến ngày 2026-11-10, ngày hệ thống 2026-11-18 | Mở danh sách quy tắc; job đẩy chạy | Quy tắc hiện Đã hết hạn, không còn tác dụng, không sinh dòng thay đổi mới; ngày đã qua không được đẩy | BR-M16-054 |
| AC-M16-049 | Có 12 quy tắc ở các trạng thái khác nhau | Mở danh sách mặc định; rồi lọc Đã hết hạn | Mặc định chỉ Đang hiệu lực và Sắp hiệu lực theo từ ngày tăng dần, phía trên hiện số ngày đang đóng của từng loại phòng; phân trang 50 dòng | BR-M16-055 |
| AC-M16-153 | Hotel Link khai đẩy đóng bán và hạn chế Không; có một quy tắc đóng bán đã lưu từ trước | Quản lý mở M16-F03, thử bấm Thêm, Sửa và Mở bán lại; job đẩy chạy | Ba nút khoá kèm lý do "Nhà cung cấp chưa khai khả năng đẩy đóng bán và hạn chế, nên quy tắc đóng bán chưa đẩy lên kênh được"; màn vẫn xem được quy tắc đã lưu kèm cảnh báo; khung hướng dẫn nêu số phòng tuyệt đối, số phòng giữ lại ở M16-F02 và khoá phòng ở MOD-02; quy tắc đã lưu không làm đổi lô đẩy | BR-M16-148, BR-M16-139, BR-M16-150 |
