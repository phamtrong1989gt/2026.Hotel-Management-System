---
part_of: MOD-13
file: 07_nghiem-thu.md
kind: acceptance
read_first: 00_index.md
---
## 7. Điều kiện nghiệm thu

| Mã | Cho trước | Khi | Thì | Quy tắc liên quan |
|---|---|---|---|---|
| AC-M13-001 | Hai khách sạn A và B; người dùng đang chọn khách sạn A; đơn của khách sạn B | Gọi lệnh ghi khiếu nại với `HotelId` của A và đơn của B, kể cả gọi thẳng API không qua giao diện | Hệ thống từ chối với "Không tìm thấy đơn trong khách sạn này", không ghi `Complaint`, không phát EV-15 | BR-M13-001, BR-M13-012 |
| AC-M13-002 | Khách sạn A có 3 khiếu nại, khách sạn B có 2 khiếu nại, đều ở nhóm Chưa xử lý xong | Người dùng mở danh sách ở khách sạn A rồi chọn khách sạn B | Khách sạn A hiện đúng 3 khiếu nại, khách sạn B hiện đúng 2; sửa một khiếu nại không làm đổi `HotelId` của nó | BR-M13-001 |
| AC-M13-003 | Hộp thoại Ghi khiếu nại đã nhập hợp lệ | Gửi lệnh Lưu hai lần với cùng `RequestId` | Chỉ có một `Complaint` được tạo; lần gửi sau nhận kết quả lần đầu kèm `ERR-DUP` "Lệnh này đã được xử lý ở lần gửi trước, kết quả lần đó được giữ nguyên." | BR-M13-002, BR-M13-004 |
| AC-M13-004 | Khiếu nại Open do hai người dùng X và Y cùng mở để sửa | X lưu sửa mô tả xong, rồi Y lưu sửa mô tả đã mở từ trước | Y nhận `ERR-STATE` "Khiếu nại đã thay đổi so với lúc bạn mở, vui lòng tải lại rồi làm lại."; dữ liệu X đã lưu giữ nguyên | BR-M13-003, BR-M13-004 |
| AC-M13-005 | Khiếu nại vừa tạo, chưa sửa lần nào | Quản lý phân công cho người dùng U | `UpdatedDate` và `UpdatedUser` được điền; `CreatedDate` và `CreatedUser` không đổi; core có một dòng nhật ký ghi giá trị trước và sau của `AssignedUserId` | BR-M13-005, BR-M13-009 |
| AC-M13-006 | Khiếu nại ở bất kỳ trạng thái nào | Người dùng xem mọi nút của danh sách và chi tiết, hoặc gọi lệnh xoá khiếu nại | Không có nút hay lệnh Xoá khiếu nại; khiếu nại còn nguyên | BR-M13-006 |
| AC-M13-007 | (a) Khiếu nại Resolved; (b) khiếu nại InProgress; (c) khiếu nại Open chưa có người phụ trách | (a) Gọi lệnh sửa hoặc bắt đầu xử lý; (b) gọi `M13-F03-REOPEN` (lệnh duy nhất đưa về Open, chỉ chấp nhận khiếu nại Resolved); (c) gọi lệnh chuyển sang InProgress | (a) và (b): bị từ chối với `ERR-STATE`, `Status` và `ResolvedNote` không đổi; (c): bị chặn "Chưa có người phụ trách, hãy phân công trước"; chuyển hợp lệ chỉ gồm Open sang InProgress, InProgress sang Resolved, Open sang Resolved và Resolved sang Open (mở lại) | BR-M13-007 |
| AC-M13-008 | Hộp thoại Ghi khiếu nại đã nhập đơn, loại và mô tả | Để trống Mức độ; rồi chọn Cao; rồi gửi qua API giá trị 3 | Để trống: nút Lưu khoá; chọn Cao: lưu `Severity` 2; giá trị 3 bị từ chối với "Mức độ không hợp lệ" | BR-M13-008 |
| AC-M13-009 | Ngày hệ thống của khách sạn là 2026-11-14 vì chưa đóng ngày; đồng hồ UTC+7 là 2026-11-15 lúc 00:30 | Lễ tân ghi khiếu nại | Ngày ghi nhận là 2026-11-15; lọc Từ ngày và Đến ngày cùng 2026-11-15 có khiếu nại này, lọc cùng 2026-11-14 không có | BR-M13-010 |
| AC-M13-010 | Người dùng có mọi quyền ở giai đoạn 1 | Kiểm các lệnh ghi mà MOD-13 cung cấp | MOD-13 chỉ ghi bảng `Complaint` và EV-15; không có lệnh tạo, sửa, xoá, huỷ hay chuyển `Transaction` hoặc `TransactionItem`; giao dịch đền bù chỉ phát sinh qua CMD-02 ở chức năng đền bù | BR-M13-011, BR-M13-013 |
| AC-M13-011 | Khách sạn có năm đơn lần lượt ở trạng thái Booked, Checkin, Checkout, Cancel, NoShow | Ghi một khiếu nại cho từng đơn | Cả năm khiếu nại được ghi | BR-M13-012 |
| AC-M13-012 | Hộp thoại Ghi khiếu nại đang mở | Mở ô Mô tả, nhập mô tả có chuỗi 12 chữ số rồi bấm Lưu; sau đó một người đọc VW-16 (báo cáo thêm qua EP-06) đọc VW-16 | Ô Mô tả hiện dòng nhắc "Không nhập số giấy tờ của khách"; khiếu nại vẫn lưu được vì hệ thống chỉ nhắc, không dò nội dung và không từ chối; VW-16 không có cột `Description` và `ResolvedNote` | BR-M13-014 |
| AC-M13-013 | Khiếu nại Open ở khách sạn A, khiếu nại khác ở khách sạn B | Người đọc VW-16 (báo cáo thêm qua EP-06) lọc theo `HotelId` của A | Nhận đúng các cột công bố ở mục 5 gồm `TransactionId` và `RefundTransactionId`; chỉ có khiếu nại của khách sạn A | BR-M13-015, BR-M13-014 |

