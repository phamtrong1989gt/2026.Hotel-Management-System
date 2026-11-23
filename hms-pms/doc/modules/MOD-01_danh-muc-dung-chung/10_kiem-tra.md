---
part_of: MOD-01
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
- [x] Dữ liệu khởi tạo của Đơn vị tính, Hình thức thanh toán, Nguồn đặt phòng và Hạng khách ghi đủ 16 dòng với `Code` ở mục 6; không còn thẻ chưa chắc cho bốn danh mục này (OQ-M01-008 đã đóng theo D88)
- [x] Dữ liệu khởi tạo Quốc tịch ghi đủ 31 dòng ở mục 6 với `Code` hai chữ cái ISO 3166-1, `Name` duy nhất, `PrefixPhone` đúng dạng dấu cộng rồi 1 đến 4 chữ số; `Currency` và `Exchange` chỉ có ở `VN`; tổng 47 dòng khớp BR-M01-034, AC-M01-053 và AC-M01-068; OQ-M01-007 còn mở chờ người dùng xem và bổ sung
- [x] Mỗi quy tắc kiểm dữ liệu vào ở máy chủ (BR-M01-016, BR-M01-043, BR-M01-047, BR-M01-048, BR-M01-053) có AC gọi thẳng máy chủ (AC-M01-056, AC-M01-057, AC-M01-064, AC-M01-065, AC-M01-066)
- [x] Bảng nội bộ `SeedLedger` có ở mục 5 và có AC cho xoá dòng khởi tạo, đổi cả `Code` lẫn `Name`, dòng trùng tên (AC-M01-058, AC-M01-059, AC-M01-060)
- [x] Mọi `Code` của dữ liệu khởi tạo đúng tập ký tự của BR-M01-048; không còn "ví dụ" trong hàng quy tắc `BR` (BR-M01-042 đã bỏ)
- [x] Rà theo hợp đồng 0.4.41 (đợt R7b): BR-M01-054, BR-M01-055; AC-M01-070, AC-M01-071; OQ-M01-015 đã đóng; BR-M01-036, BR-M01-040, BR-M01-050 trỏ nguồn về hợp đồng; OQ-M01-004, OQ-M01-007, OQ-M01-009, OQ-M01-010 cập nhật; `contract` giữ `SRS-FLOWS@0.4.0`
- [x] Rà theo D91 và hợp đồng 0.4.43 (2026-11-19, module version 0.12.0): tám phát hiện THẤP R9-01-01 đến R9-01-08; dữ liệu khởi tạo quốc tịch chỉ có `VN` (BR-M01-037, BR-M01-055, AC-M01-038, AC-M01-041, AC-M01-071); cận dưới 0.0001 của `Exchange` (BR-M01-043, AC-M01-050, AC-M01-073); `ConfirmLargeRateChange` (BR-M01-053, AC-M01-066); xoá trống `Currency` của bản ghi Ngừng sử dụng (BR-M01-052, AC-M01-074); cảnh báo xác nhận đổi `Name` đơn vị tính còn tham chiếu (BR-M01-008, BR-M01-056, AC-M01-072, OQ-M01-017 đã đóng); hàng `Payment` ở mục 5; AC-M01-060 ghi theo mặc định OQ-M01-014; OQ-M01-016 mở (không nạp thêm quốc tịch); `contract` giữ `SRS-FLOWS@0.4.0`
- [x] Rà theo hợp đồng 0.4.44 (2026-11-20, R10b, module version 0.13.0): hợp đồng không đổi mã nào thuộc MOD-01 và không có việc chéo; đã đọc lại bảy chức năng của module, `05_du-lieu`, `06_tich-hop`, `07_nghiem-thu*` và `09_truy-vet` của bản R10 và sửa ba chỗ chữ (BR-M01-008, BR-M01-051, OQ-M01-009); số dòng khởi tạo 6, 3, 4, 3 và 31 (tổng 47) và số học của AC-M01-050, AC-M01-066 đã tính lại; `contract` giữ `SRS-FLOWS@0.4.0`
- [ ] Người dùng đã đọc và xác nhận đủ ý so với nguồn
