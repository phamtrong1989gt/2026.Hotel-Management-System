---
part_of: MOD-10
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
- [x] Bám hợp đồng luồng 0.4.0 và đã rà các chỗ đổi nghĩa của bản 0.4.1: mục 6 nêu đủ luồng XF, sự kiện EV, bất biến INV có MOD-10
- [x] Bám hợp đồng luồng 0.4.10 (D48, D49): NA-08, NA-11, NA-12, NA-13, NA-14 có BR, AC, dòng đăng ký ở mục 6 và dòng XF-33; mỗi vướng mang `ActorUser`, `ActedAt`, `FixLink`
- [x] Rà theo quyết định D89 (hợp đồng 0.4.40, đợt sửa R7 theo báo cáo R6 của BA2): `HasRealCash` ở BR-M10-091, BR-M10-009, BR-M10-012; két chung ở BR-M10-092; đếm lại ở BR-M10-073, BR-M10-074, BR-M10-093, BR-M10-094, BR-M10-095; CF-45 ở BR-M10-064, BR-M10-097; cấu hình ca ở BR-M10-098; chín mã BR mới BR-M10-091, BR-M10-092, BR-M10-093, BR-M10-094, BR-M10-095, BR-M10-096, BR-M10-097, BR-M10-098, BR-M10-099 và mười chín mã AC mới liên tục từ AC-M10-100 (kết thúc ở AC-M10-118); OQ-M10-028, OQ-M10-029, OQ-M10-031, OQ-M10-032, OQ-M10-033 đã đóng, OQ-M10-030 và OQ-M10-034 còn mở ở mục 8; `contract` giữ `SRS-FLOWS@0.4.0`
- [x] Rà theo hợp đồng 0.4.41 (D89, đợt sửa R7b, bản module 0.7): BR-M10-100 (cột Mã ca) là mã BR mới; sửa BR-M10-012, BR-M10-043, BR-M10-058, BR-M10-063, BR-M10-097; mã AC mới AC-M10-119, AC-M10-120; mã OQ mới OQ-M10-035; OQ-M10-028 và OQ-M10-029 đã đóng, OQ-M10-034 nối ND-3 còn mở; `contract` giữ `SRS-FLOWS@0.4.0`
- [x] Rà theo hợp đồng 0.4.43 (D91, đợt sửa R10, bản module 0.8, sau duyệt lại R9 của BA N2): lệnh Xem chênh lệch ở BR-M10-101, BR-M10-102, BR-M10-073, BR-M10-074, BR-M10-093; mã `RequestId` và `ERR-BUSY` ở BR-M10-014, BR-M10-015; đếm mù ở BR-M10-065; hai tổng tách dấu ở BR-M10-009; dòng Sửa sổ ở BR-M10-046, BR-M10-047, BR-M10-049, BR-M10-091; số bàn giao và két chung ở BR-M10-092, BR-M10-104; máy chủ kiểm đầu vào ở BR-M10-103; thứ tự khoá ở BR-M10-057; ngoại lệ INV-05 của NA-12 ở BR-M10-086; khoảng nửa mở và (c1), (c2) của NA-13 ở BR-M10-089, BR-M10-095; phong bì thiếu trường ở BR-M10-105; `ClosedByUserId` ở BR-M10-035, BR-M10-063; năm mã BR mới BR-M10-101, BR-M10-102, BR-M10-103, BR-M10-104, BR-M10-105; hai mươi lăm mã AC mới liên tục từ AC-M10-121 (kết thúc ở AC-M10-145); tám mã OQ mới liên tục từ OQ-M10-036 (kết thúc ở OQ-M10-043; OQ-M10-037, OQ-M10-039, OQ-M10-040 đã đóng; OQ-M10-036, OQ-M10-038, OQ-M10-041, OQ-M10-042, OQ-M10-043 còn mở); OQ-M10-035 đã đóng, OQ-M10-034 còn mở chờ ND-3; `contract` giữ `SRS-FLOWS@0.4.0`
- [x] Rà theo hợp đồng 0.4.44 (D91, đợt sửa R10b, bản module 0.9): `SourceShiftClosed` đúng cả với ca PendingClose và danh sách mã giao dịch gốc ở BR-M10-012, BR-M10-058, BR-M10-091; khoá Mở ca khi CF-44 bật ở BR-M10-015, BR-M10-092; NA-13 (c1) ở BR-M10-094, BR-M10-095; XF-12 bước 3 ở BR-M10-093, BR-M10-101, BR-M10-102; nguồn đọc VW-05 ở BR-M10-046; hai mã AC mới AC-M10-146, AC-M10-147; OQ-M10-038, OQ-M10-041, OQ-M10-042 đã đóng, OQ-M10-021, OQ-M10-022, OQ-M10-026, OQ-M10-030, OQ-M10-034, OQ-M10-036, OQ-M10-043 còn mở; `contract` giữ `SRS-FLOWS@0.4.0`
- [x] Rà theo hợp đồng 0.4.45 và kiểm lại V3 (D91, đợt R11, bản module 0.10): cột phụ `CommandRequest` ở BR-M10-093, BR-M10-102 và `05_du-lieu`; một đường đọc VW-05 ở LF-M10-01, BR-M10-072, BR-M10-046; NA-13 (c2) ở BR-M10-095; `SourceShiftClosed` ở BR-M10-012; một mã AC mới AC-M10-148, không đổi số BR và OQ; đã đọc `04_F03`, `04_F06`, `09_truy-vet` và `10_kiem-tra`, chỉ thấy chữ `RequestId` ở bước luồng (đã sửa); `contract` giữ `SRS-FLOWS@0.4.0`
- [x] Rà theo hợp đồng 0.4.46 (D92, D93, đợt R13, bản module 0.11): chức năng mới M10-F09 và file `04_F09_danh-muc-ca.md`, `07_nghiem-thu_F09.md` (BR-M10-107, BR-M10-108, BR-M10-109, BR-M10-110, BR-M10-111, BR-M10-112, BR-M10-114, BR-M10-115); Mở ca chọn ca ở BR-M10-113, BR-M10-019; `ThresholdAtClose` ở BR-M10-106, BR-M10-087, LF-M10-02 bước 6 và `05_du-lieu`; GATE-06 ở BR-M10-060, BR-M10-105; nguồn `IsCash` ở BR-M10-085; mười ba mã AC mới AC-M10-149, AC-M10-150, AC-M10-151, AC-M10-152, AC-M10-153, AC-M10-154, AC-M10-155, AC-M10-156, AC-M10-157, AC-M10-158, AC-M10-159, AC-M10-160, AC-M10-161; ba OQ mới OQ-M10-044, OQ-M10-045, OQ-M10-046 (mở) và OQ-M10-026 đã đóng; mọi AC dùng Mở lại ngày đã đặt CF-30 là 24 giờ ở phần Cho; ví dụ số tính lại bằng tay ở AC-M10-151 (150,000 so 200,000 và 100,000 và 500,000) và AC-M10-156 (biên 06:00, 14:00, 22:00 của ba ca); `contract` giữ `SRS-FLOWS@0.4.0`
- [x] Rà theo hợp đồng 0.4.47 (đợt R13b, bản module 0.12): `ThresholdAtCloseSet` ở BR-M10-106, BR-M10-087 và `05_du-lieu`, OQ-M10-046 đã đóng; DC-10 ở BR-M10-105 và OQ-M10-037; AC-M10-150 sửa nhãn; không đổi số BR và AC, không mã mới; `09_truy-vet` của MOD-10 không có hàng CF-27 hay CF-47 nên không có chữ cũ cần gắn nhãn; `contract` giữ `SRS-FLOWS@0.4.0`
- [ ] Người dùng đã đọc và xác nhận đủ ý so với nguồn
