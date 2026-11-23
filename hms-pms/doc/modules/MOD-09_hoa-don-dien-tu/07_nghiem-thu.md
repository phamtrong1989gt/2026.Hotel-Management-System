---
part_of: MOD-09
file: 07_nghiem-thu.md
kind: acceptance
read_first: 00_index.md
---
## 7. Điều kiện nghiệm thu

| Mã | Cho trước | Khi | Thì | Quy tắc liên quan |
|---|---|---|---|---|
| AC-M09-032 | Lệnh tạo nháp đã xử lý với `RequestId` R | Gửi lại lệnh với `RequestId` R | `ERR-DUP` với thông điệp "Lệnh này đã được xử lý ở lần gửi trước, kết quả lần đó được giữ nguyên."; chỉ có một nháp | BR-M09-009 |
| AC-M09-062 | Hoá đơn có `BuyerIdCard` "079123456789" (số giả), cấu hình `MINVOICE` có khoá và token đăng nhập, cờ `SendBuyerIdToProvider` Bật, `BuyerIdType` 1; phát hành thành công | Xem `EInvoiceProviderLog` và nhật ký | Bộ chuyển đổi nhận số nguyên văn; `RequestPayload` và `ResponsePayload` lưu nguyên nội dung đã gửi và nhận, gồm "079123456789" và phản hồi đăng nhập kèm token, không có dấu `*`; nhật ký thao tác không chứa nội dung file | BR-M09-010, BR-M09-011, BR-M09-013 |
| AC-M09-108 | Người dùng được gán khách sạn H1 | Gọi thẳng API xem, sửa, ký hoặc huỷ hoá đơn, cấu hình, ánh xạ của H2 | Máy chủ từ chối vì `HotelId` khác; mọi danh sách chỉ có dữ liệu H1 | BR-M09-001 |
| AC-M09-109 | MOD-06 không trả lời (lỗi hoặc quá thời gian) khi chạy kiểm tra GATE-10 | Kế toán tạo nháp hoặc ký | Có một vướng Chặn "Không kiểm tra được điều kiện của MOD-06, vui lòng thử lại"; không ghi gì | BR-M09-016 |
| AC-M09-110 | Hoá đơn Signed, Issued | Tìm cách sửa người mua, sửa dòng, xoá hoá đơn; sửa hay xoá dòng `EInvoiceProviderLog` | Không có nút; gọi API nhận `ERR-STATE`; dòng log và nội dung hoá đơn không đổi; chỉ cột vòng đời đổi theo SM-02 | BR-M09-003, BR-M09-004 |

| AC-M09-249 | Khách sạn H1; lệnh tạo nháp gọi thẳng API thiếu `PaymentMethod` với `RequestId` R; nháp đã tạo thành công với `RequestId` S; nháp N vừa bị phiên khác chuyển sang Signed (dữ liệu dựng sẵn) | Gửi lệnh R bị từ chối vì thiếu `PaymentMethod`, rồi gửi lại R với đủ dữ liệu; gửi lại S; sửa N với `RequestId` T rồi gửi lại T | Lệnh R lần đầu bị từ chối và KHÔNG lưu kết quả nên lần hai với cùng R tạo được đúng một nháp; gửi lại S trả `ERR-DUP` kèm kết quả cũ và chỉ có một nháp; sửa N trả `ERR-STATE` và kết quả được lưu theo T nên gửi lại T trả lại `ERR-STATE`; giao diện sinh `RequestId` mới cho lần bấm sau khi tải lại nháp | BR-M09-009 |
