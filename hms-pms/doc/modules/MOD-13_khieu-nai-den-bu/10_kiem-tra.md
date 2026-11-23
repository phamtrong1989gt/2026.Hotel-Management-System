---
part_of: MOD-13
file: 10_kiem-tra.md
kind: checklist
read_first: 00_index.md
---
## 10. Danh sách kiểm tra

- [x] Khối YAML đủ khoá; `functions` khớp các chức năng ở mục 4
- [x] Đủ 10 tiêu đề `##` đúng thứ tự; mỗi chức năng đủ 9 khối `####` đúng thứ tự
- [x] Mọi mã đúng biểu thức và không trùng
- [x] Mọi mã được nhắc tới đã được định nghĩa
- [x] Mọi `BR` có ít nhất một `AC`
- [x] Mọi mã hành động nằm đúng chức năng và có trong mục 2
- [x] Mọi thẻ điểm chưa chắc trong thân file có mã `OQ` ở mục 8; mọi `OQ` được nhắc trong thân file
- [x] Không còn cụm bị cấm theo mục 8 và mục 9 của chuẩn (`02_chuan-md.md`)
- [x] Mọi file trong `sources` có hàng ở mục 9
- [x] Mục 6 nhắc đủ mọi luồng `XF`, sự kiện `EV` và bất biến `INV` của module theo hợp đồng bản 0.4.1
- [x] Trạng thái xử lý, phân công và ba cột thêm vào `Complaint` đã được hợp đồng 0.3.12 chốt (OQ-M13-001, OQ-M13-002, OQ-M13-003)
- [x] Đã sửa theo phiếu module 0.4.0: đền bù chỉ chế độ `Normal` và tối đa bằng số khách còn nợ của bill chịu ghi, gắn hoàn tiền sau Check-out, nhận EV-24, đăng ký GATE-11
- [ ] Kế toán thuế xác nhận thuế và phí của khoản đền bù cùng GAP-17 (OQ-M13-011)
- [ ] Pháp chế và core xem xét việc che `Description` và `ResolvedNote` khi ẩn danh hoá, gồm khiếu nại chưa đóng và kiểm "còn khiếu nại chưa đóng" ở lô hết thời hạn lưu, cùng việc nhật ký của core không chép nội dung cột văn bản tự do (OQ-M13-009, GAP-23, PC-4, CO-2, CO-3)
- [x] Hợp đồng 0.4.1 đã thêm tham số lọc theo mã khách cho VW-04 và VW-21 (OQ-M13-013 đã đóng)
- [x] Ngoại lệ có tên thứ hai của INV-05 do hợp đồng 0.4.2 thêm cho truy vấn theo mã khách không kèm `HotelId` đã bị thay bởi D75 ở hợp đồng 0.4.32: mọi truy vấn kèm `HotelId` (OQ-M13-014 đã đóng)
- [x] Hợp đồng 0.4.2 đã thêm điều kiện Folio chịu ghi chưa đóng sổ vào GATE-09 (OQ-M13-015 đã đóng)
- [x] Đã rà theo hợp đồng 0.4.1 (mục 13 hàng 0.4.1): VW-04 và VW-21 lọc theo mã khách, `UseReservationRoomId` của CMD-02, GATE-09 chế độ `Normal`, GATE-11, XF-16 bước 1, mô tả cột `RefundTransactionId`, VW-16 chưa có người đọc
- [x] Đã rà theo hợp đồng 0.4.2 (mục 13 hàng 0.4.2): `PostMode` ở VW-05 cho gắn hoàn tiền, INV-05 ngoại lệ thứ hai, GATE-09 điều kiện Folio chưa đóng sổ; các mã đổi nghĩa khác của hàng này không thuộc MOD-13
- [x] Đã rà theo hợp đồng 0.4.3 (mục 13 hàng 0.4.3): giao dịch đảo dấu do huỷ giữ `PostMode` của giao dịch gốc (BR-M13-035, BR-M13-051, AC-M13-060); INV-05 ngoại lệ thứ hai thêm EV-29 (MOD-13 không nhận EV-29) và mọi mã khác của hàng này không thuộc MOD-13
- [x] Đã rà theo hợp đồng 0.4.6 (D43): khiếu nại không còn là điều kiện của đền bù, thêm gắn đền bù đã ghi (XF-16 bước 2B, mã hành động `M13-F02-LINK_COMPENSATION`), lý do gắn tuỳ chọn và việc gắn không thuộc nhóm nhạy cảm (mục 12, OQ-M13-016 đã đóng), đóng khiếu nại chỉ nhắc theo SM-08 (OQ-M13-018 đã đóng), MOD-13 không đọc CF-29, VW-05 có `BindingCode`, đền bù do khách làm hỏng đồ là dịch vụ thường nên không gắn
- [x] Đã rà theo hợp đồng 0.4.32 (D75): truy vấn GATE-11 và bộ xử lý EV-24 kèm `HotelId` của khách, phong bì EV-24 mang `HotelId`, INV-37 (khách của khiếu nại cùng khách sạn), bỏ ngoại lệ thứ hai của INV-05 (BR-M13-001, BR-M13-052, BR-M13-053)
- [x] Đã sửa theo kết quả duyệt R6 và hợp đồng 0.4.40 (D89, module version 0.8): trần số khách còn nợ kiểm dưới khoá `Reservation` độc quyền (BR-M13-029, AC-M13-069); bộ lọc mới của VW-03, VW-04, VW-05 (BR-M13-017, BR-M13-045, BR-M13-048); một ô Số tiền đền bù (BR-M13-030, BR-M13-031, BR-M13-038); cột `RoomId` và `DateSystem` (BR-M13-060, BR-M13-061); cảnh báo trùng mềm (BR-M13-062); gỡ gắn đền bù và hoàn tiền (BR-M13-063, BR-M13-064); che `Description` khi đóng khiếu nại (BR-M13-065); EV-15 đã giao ngay (BR-M13-021); đọc hết các trang và che có khoá dòng (BR-M13-052, BR-M13-053); thông điệp máy chủ; bộ lọc Có đền bù có giá trị Đã huỷ
- [x] Hợp đồng 0.4.41 đã ghi nhận các đề nghị của MOD-13: hai cột `RoomId` và `DateSystem` ở mục 2.3, bước 2C gỡ gắn của XF-16 (hai mã gỡ gắn là hành động nhạy cảm ở mục 12), hằng "ĐÃ ẨN DANH" ổn định của VW-04 thay cho cột cờ, ngoại lệ có tên cờ cắt của GATE-11, hai tham số chuỗi của VW-04 (OQ-M13-019, OQ-M13-020, OQ-M13-024 đã đóng); chữ "không nhạy cảm" của BR-M13-063, BR-M13-064 đã sửa theo hợp đồng; `contract` giữ `SRS-FLOWS@0.4.0`
- [x] Gỡ gắn đền bù và hoàn tiền đã gắn nhầm: áp mặc định theo D89, hai mã hành động mới `M13-F02-UNLINK_COMPENSATION` và `M13-F03-UNLINK_REFUND` (BR-M13-063, BR-M13-064, OQ-M13-017 đã đóng)
- [x] Rà theo D90 và hợp đồng 0.4.42 (2026-11-19, module version 0.10): quy tắc không nhập số giấy tờ vào văn bản tự do (BR-M13-014) bỏ dẫn INV-22 (nay chỉ nghĩa ẩn danh hoá không hoàn tác) và trỏ GAP-23, D90; dẫn INV-22 ở BR-M13-052 và BR-M13-065 giữ vì là che khi ẩn danh hoá; không có chỗ che hiển thị hay mã hoá khác ở MOD-13
- [x] Rà theo kết quả duyệt lại R9 và hợp đồng 0.4.43 (2026-11-19, D91, module version 0.11): `ERR-BUSY` của lệnh ghi đền bù (BR-M13-004, BR-M13-066, AC-M13-085); `Complaint` là khoá cuối của thứ tự khoá (BR-M13-034); `RequestId` chỉ lưu Thành công và `ERR-STATE` (BR-M13-002); bộ xử lý EV-24 ghi đè mô tả khiếu nại chưa đóng và khi đóng che cả `ResolvedNote` (BR-M13-052, BR-M13-065, AC-M13-055, AC-M13-074, AC-M13-080, AC-M13-087, AC-M13-088; chờ pháp chế OQ-M13-009); BR-M13-014 đổi sang NÊN (R9-13-04); trần 1.000 khiếu nại của bộ lọc Có đền bù (BR-M13-067, AC-M13-086); sai lệch `DateSystem` quanh Đóng ngày (BR-M13-061); không đăng ký GATE-06 (BR-M13-068, AC-M13-089); R9-13-06 giữ như OQ-M13-006
- [ ] Người dùng xem mặc định của D90: giữ quy tắc không nhập số giấy tờ vào văn bản tự do (OQ-M13-025)
- [x] Rà theo hợp đồng 0.4.44 (2026-11-20, R10b, module version 0.12): `RequestId` của lệnh ghi đền bù sinh lúc mở hộp thoại (BR-M13-002; OQ-M13-029 đã đóng ở R11 theo DC-08 của hợp đồng 0.4.45); `ERR-INPUT` cho ngày mong đợi thiếu hoặc không hợp lệ (BR-M13-033, AC-M13-033, AC-M13-090); bộ xử lý EV-24 khớp XF-24 bước 4 và phong bì thiếu trường theo DC-10 (BR-M13-052, BR-M13-065, AC-M13-091; OQ-M13-028 đóng); không đăng ký GATE-06 đã ghi ở mục 6 và OQ-M13-026
- [ ] Người dùng xem mặc định của D91: ghi đè mô tả khiếu nại chưa đóng của khách ẩn danh hoá, đặt `UpdatedDate` khi ghi đè (hợp đồng 0.4.44 đã ghi cùng điều này), trần 1.000 khiếu nại của bộ lọc Có đền bù (OQ-M13-009, OQ-M13-027)
- [x] Rà theo hợp đồng 0.4.45 (2026-11-20, R11, module version 0.13, mã K4-01): `RequestId` một lần cho mỗi ý định thao tác ở mọi lệnh có hộp thoại (BR-M13-002, AC-M13-092); nút Vẫn ghi dùng cùng `RequestId` (BR-M13-062, AC-M13-073); OQ-M13-029 đóng; `contract` giữ `SRS-FLOWS@0.4.0`
- [x] Rà theo hợp đồng 0.4.46 (2026-11-20, R13, module version 0.14, D92, D93): AC-M13-089 đặt CF-30 lớn hơn 0 vì CF-30 mặc định nay là 0 (Mở lại ngày không dùng được khi CF-30 bằng 0); không có việc riêng khác của MOD-13; `contract` giữ `SRS-FLOWS@0.4.0`
- [ ] Người dùng đã đọc và xác nhận đủ ý so với nguồn
