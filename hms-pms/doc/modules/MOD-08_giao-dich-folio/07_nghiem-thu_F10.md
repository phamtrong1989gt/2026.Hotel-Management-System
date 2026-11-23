---
part_of: MOD-08
file: 07_nghiem-thu_F10.md
kind: acceptance
function: M08-F10
read_first: 00_index.md
also_read: [04_F10_so-trang-folio-toi-da.md]
---
# MOD-08 Nghiệm thu M08-F10 Số trang Folio tối đa

| Mã | Cho trước | Khi | Thì | Quy tắc liên quan |
|---|---|---|---|---|
| AC-M08-118 | Hộp thoại Số trang Folio tối đa | Nhập 0; nhập 100; nhập 99; nhập 6; đọc hướng dẫn trên hộp thoại | 0 và 100 bị từ chối; 99 và 6 lưu được; mặc định 6; hộp thoại hiện hướng dẫn "Mỗi trang là một bill của Folio; muốn mỗi người trả riêng một bill thì đặt số trang tối đa không nhỏ hơn số bill cần dùng"; hệ thống không tự tạo trang theo số khách | BR-M08-109 |
| AC-M08-119 | Khách sạn `MaxPage` 6; có giao dịch hiệu lực ở trang 5 | Giảm `MaxPage` xuống 4; giảm xuống 5; xem giao dịch ở trang 5 sau khi giảm | Giảm xuống 4 bị chặn "Không thể giảm xuống 4: khách sạn đang có giao dịch ở trang 5"; giảm xuống 5 thành công; giao dịch cũ giữ nguyên `Page`; chỉ thao tác mới áp giá trị mới | BR-M08-110 |
| AC-M08-120 | Khách sạn mới chưa có dòng `FolioSetting`; sau đó lưu `MaxPage` 8; sau đó sửa thành 9 | Mở chức năng; lưu lần đầu; sửa lần hai | Chưa có dòng: hiện 6 và không tạo dòng tự động; lưu lần đầu tạo đúng một dòng có `CreatedDate`, `CreatedUser`, `UpdatedDate` và `UpdatedUser` trống; sửa lần hai điền `UpdatedDate`, `UpdatedUser`; mỗi khách sạn tối đa một dòng; core ghi nhật ký thao tác | BR-M08-111 |
| AC-M08-287 | Khách sạn A chưa có dòng `FolioSetting`; quản lý mở M08-F10; giao dịch cũ có số lượng 150 | Xem giá trị mặc định; nhập `MaxQuantity` 0.5, 10,000, 200 và 9,999.999; bật `AllowManualHourPrice`; hạ `MaxQuantity` từ 200 xuống 50 rồi ghi dịch vụ số lượng 60 | Mặc định hiện `MaxQuantity` 100 và `AllowManualHourPrice` tắt; 0.5 và 10,000 bị chặn "Số lượng tối đa phải từ 1 đến 9,999.999"; 200 và 9,999.999 lưu được; hạ xuống 50 không bị chặn bởi giao dịch cũ, giao dịch số lượng 150 không đổi, lần ghi số lượng 60 bị chặn "Số lượng vượt giới hạn 50"; `AuditLog` ghi giá trị cũ và mới cùng `HotelId` | BR-M08-195, BR-M08-203 |
| AC-M08-328 | Khách sạn A có dòng `FolioSetting` `MaxPage` 6, `UpdatedDate` 2026-11-18 10:00:00; quản lý P và Q cùng mở hộp thoại (cùng `ExpectedUpdatedDate` 2026-11-18 10:00:00); khách sạn B chưa có dòng, hai quản lý cùng mở | P lưu `MaxPage` 7 lúc 10:30:00; Q lưu `MaxQuantity` 50 lúc 10:31:00; P gửi lại đúng lệnh lúc 10:30:00 (cùng `RequestId`) sau khi mất kết nối; ở khách sạn B cả hai cùng lưu lần đầu | Lệnh của P thành công, `UpdatedDate` thành 2026-11-18 10:30:00 và một dòng `AuditLog`; lệnh của Q bị `ERR-STATE` "Cấu hình số trang Folio đã được người khác sửa, hãy mở lại hộp thoại" và không ghi gì, Q mở lại thấy `MaxPage` 7 rồi lưu được; lệnh gửi lại của P trả đúng kết quả cũ, không thêm `AuditLog`; ở khách sạn B người lưu trước tạo dòng, người lưu sau nhận `ERR-STATE` chứ không nhận lỗi ràng buộc duy nhất không tên, mỗi khách sạn vẫn đúng một dòng | BR-M08-212, BR-M08-111, BR-M08-013 |
| AC-M08-329 | Khách sạn A có `MaxPage` 6; đơn BK-2026-00600 đã Checkout có giao dịch hiệu lực ở trang 5; mọi đơn còn lại chỉ có giao dịch ở trang 1 và 2 | Giảm `MaxPage` xuống 4; giảm xuống 5 | Giảm xuống 4 bị chặn "Không thể giảm xuống 4: khách sạn đang có giao dịch ở trang 5" dù đơn đã hoàn tất, vì thẻ Trang chỉ liệt kê trang từ 1 đến CF-08 và giao dịch ở trang 5 sẽ không còn thấy; giảm xuống 5 lưu được [CẦN XÁC NHẬN: OQ-M08-074] | BR-M08-110 |
