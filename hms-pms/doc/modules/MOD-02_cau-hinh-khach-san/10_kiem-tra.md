---
part_of: MOD-02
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
- [x] Mục 6 nhắc đủ mọi luồng `XF`, sự kiện `EV` và bất biến `INV` mà module tham gia; khoá `contract` khớp bản hợp đồng
- [x] Rà theo quyết định D88 (hợp đồng 0.4.39): cờ `Service.RequirePaymentRef` ở BR-M02-143, BR-M02-144, BR-M02-145, BR-M02-146; AC-M02-190, AC-M02-191, AC-M02-192, AC-M02-193, AC-M02-194; OQ-M02-044 và OQ-M02-045 còn mở ở mục 8; `contract` giữ `SRS-FLOWS@0.4.0`
- [x] Rà theo duyệt R6 và hợp đồng 0.4.40 (D89): BR-M02-147, BR-M02-148, BR-M02-149, BR-M02-150, BR-M02-151, BR-M02-152, BR-M02-153, BR-M02-154, BR-M02-155, BR-M02-156, BR-M02-157; AC-M02-195, AC-M02-196, AC-M02-197, AC-M02-198, AC-M02-199, AC-M02-200, AC-M02-201, AC-M02-202, AC-M02-203, AC-M02-204, AC-M02-205, AC-M02-206, AC-M02-207, AC-M02-208, AC-M02-209, AC-M02-210, AC-M02-211, AC-M02-212, AC-M02-213, AC-M02-214, AC-M02-215, AC-M02-216, AC-M02-217, AC-M02-218, AC-M02-219, AC-M02-220, AC-M02-221, AC-M02-222, AC-M02-223, AC-M02-224, AC-M02-225, AC-M02-226, AC-M02-227, AC-M02-228, AC-M02-229, AC-M02-230, AC-M02-231; OQ-M02-046 còn mở, OQ-M02-047 và OQ-M02-048 đã đóng theo D89; `contract` giữ `SRS-FLOWS@0.4.0`
- [x] Rà theo hợp đồng 0.4.41 (đợt R7b): BR-M02-158, BR-M02-159, BR-M02-160; AC-M02-232, AC-M02-233, AC-M02-234; OQ-M02-049 đã đóng; BR-M02-018, BR-M02-091, BR-M02-094, BR-M02-101, BR-M02-126, BR-M02-128, BR-M02-134, BR-M02-143, BR-M02-154 sửa nguồn hoặc chữ; OQ-M02-027, OQ-M02-044 cập nhật (ND-1); `contract` giữ `SRS-FLOWS@0.4.0`
- [x] Rà theo kết quả duyệt lại R9 và hợp đồng 0.4.43 (2026-11-19, D91, module version 0.22): CF-31 có cận trên 300 và AC-M02-112 đặt CF-31 đủ lớn cho CF-12 bằng 120 (R9-02-01, BR-M02-091, BR-M02-128, AC-M02-166); TX-11 nhận `ERR-BUSY`, khoá con của lô là (`BatchId`, số thứ tự dòng) (R9-02-02, BR-M02-045, BR-M02-088, BR-M02-103, BR-M02-107, BR-M02-158, BR-M02-161, AC-M02-235, AC-M02-236); `ReservationRetentionYears` nhận qua `M02-F01-EDIT` ở API (R9-02-03, BR-M02-155, AC-M02-207); AC-M02-070 làm được đủ ba trường hợp (R9-02-04); hàm đếm sản phẩm tính cả `StockCountLine` (R9-02-05, BR-M02-076, BR-M02-157, AC-M02-092, AC-M02-229); nguồn trích `BillType` 0 trỏ hợp đồng (R9-02-06); OQ-M02-043 sửa chữ (R9-02-07); hàng DC-14 thêm M02-F15 (R9-02-08); `Order` của tầng, loại phòng và dải, cảnh báo Kitchen và SPA (R9-02-09, BR-M02-024, BR-M02-028, BR-M02-031, BR-M02-100, BR-M02-101, AC-M02-237, OQ-M02-050, OQ-M02-051); R6-02-04 còn chờ pháp chế PC-6 (OQ-M02-035)
- [x] Rà theo hợp đồng 0.4.44 (2026-11-20, R10b, module version 0.23): dòng lô `ERR-BUSY` không dừng lô, Thử lại cùng `BatchOperation` và EV-26 mới (BR-M02-103, BR-M02-161, AC-M02-129; OQ-M02-052 đóng); năm giá trị `HousekeepingStatus` ở bảng Trường của M02-F05; cận dưới 2000-01-01 của ngày bắt đầu (BR-M02-094, AC-M02-238); nhật ký trước và sau của CF-30 (BR-M02-127, AC-M02-239, OQ-M02-053 đóng); OQ-M02-054 mở (ngưỡng cảnh báo giá bất thường, chờ người dùng); `contract` giữ `SRS-FLOWS@0.4.0`
- [x] Rà theo hợp đồng 0.4.45 (2026-11-20, R11, module version 0.24, mã K4-03, K4-11, K4-01): CF-31 từ 5 đến 295 giây (BR-M02-091, BR-M02-128, AC-M02-112, AC-M02-166, OQ-M02-037); cận dưới 2000-01-01 theo hợp đồng (BR-M02-094, AC-M02-238, OQ-M02-055 đóng); `RequestId` của khoá phòng (BR-M02-107); `contract` giữ `SRS-FLOWS@0.4.0`
- [x] Rà theo hợp đồng 0.4.46 (2026-11-20, R13, module version 0.25, D92, D93): BR-M02-162, BR-M02-163, BR-M02-164, BR-M02-165, BR-M02-166, BR-M02-167, BR-M02-168, BR-M02-169, BR-M02-170, BR-M02-171, BR-M02-172, BR-M02-173, BR-M02-174; AC-M02-240, AC-M02-241, AC-M02-242, AC-M02-243, AC-M02-244, AC-M02-245, AC-M02-246, AC-M02-247, AC-M02-248, AC-M02-249, AC-M02-250, AC-M02-251, AC-M02-252, AC-M02-253, AC-M02-254, AC-M02-255, AC-M02-256, AC-M02-257; chức năng mới M02-F16 (`04_F16_danh-muc-kho.md`, `07_nghiem-thu_F16.md`); OQ-M02-015 và OQ-M02-056 đóng, OQ-M02-057 mở; sửa BR-M02-015, BR-M02-039, BR-M02-063, BR-M02-064, BR-M02-074, BR-M02-081, BR-M02-085, BR-M02-091, BR-M02-092, BR-M02-108, BR-M02-115, BR-M02-116, BR-M02-117, BR-M02-126, BR-M02-136, BR-M02-144; AC-M02-076, AC-M02-077, AC-M02-087, AC-M02-090, AC-M02-102, AC-M02-111, AC-M02-113, AC-M02-135, AC-M02-143, AC-M02-162, AC-M02-179, AC-M02-180, AC-M02-190, AC-M02-191, AC-M02-225, AC-M02-230, AC-M02-235 đặt lại theo quy ước mới; mọi AC dùng Mở lại ngày đã đặt CF-30 lớn hơn 0 (AC-M02-164, AC-M02-239); `contract` giữ `SRS-FLOWS@0.4.0`
- [x] Rà theo hợp đồng 0.4.47 (2026-11-20, R13b, module version 0.26, mã K5-06, K5-08, K5-09, K5-12, K5-13, K6-08): BR-M02-175, AC-M02-258, AC-M02-259 mới; sửa BR-M02-152, BR-M02-166, BR-M02-169, BR-M02-171, BR-M02-076, BR-M02-157; OQ-M02-056 và OQ-M02-057 đóng; `contract` giữ `SRS-FLOWS@0.4.0`
- [ ] Người dùng đã đọc và xác nhận đủ ý so với nguồn
