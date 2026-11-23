---
part_of: MOD-12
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
- [x] Bám hợp đồng luồng: mọi `XF`, `EV`, `INV` của MOD-12 có ở mục 6; `contract` khớp phiên bản hợp đồng; `depends_on` không trỏ lên tầng cao
- [x] Phiếu 0.4.0 của MOD-12: bảy dòng (hợp đồng 0.4.0, trả hàng một phần và đổi cờ kho, phiếu kiểm kê nhiều dòng, duyệt phiếu M12-F06, chỉ mục và bảng đệm, VW-13 là nguồn duy nhất, mục 6) đã làm; mọi `BR` mới có `AC`; mã hành động mới khai `inherit_from` hoặc `default: deny`
- [x] Hợp đồng 0.4.1: SM-10, `StockSetting`, payload EV-05 và VW-13 đã áp; OQ-M12-009 và OQ-M12-010 đã đóng, OQ-M12-011 thu hẹp về tên cột; các mã đổi nghĩa ở mục 13 hàng 0.4.1 đã đối chiếu với mục 6, chỉ TX-05 và TX-16 cần thêm chữ
- [x] Hợp đồng 0.4.10 (D48, D49): bốn kiểm NA-21 phần kho, NA-27, NA-28, NA-29 viết thành BR-M12-065, BR-M12-066, BR-M12-067, BR-M12-068, BR-M12-069, BR-M12-070 và BR-M12-072, mỗi kiểm có AC cho trường hợp đạt, vướng, ranh giới và dữ liệu cũ không quét lại; XF-32 (BR-M12-071, LF-M12-11) và XF-33 (BR-M12-070) đã áp; mục 6 nhắc XF-13, XF-32, XF-33, GATE-05, TX-21; OQ-M12-015 mở; OQ-M12-016 và OQ-M12-017 đã đóng
- [x] Hợp đồng 0.4.40 (D89) và duyệt độc lập của MOD-12, bản 0.5: BR-M12-073, BR-M12-074, BR-M12-075, BR-M12-076 và BR-M12-077 đều có AC; mọi lệnh đổi phiếu nêu `ExpectedStatus` và `ExpectedUpdatedDate`; khoá `StockCount` nằm trước khoá `Product` ở mục 3 và mục 6; `ERR-BUSY` có ở mục 3 và mục 6; VW-05 theo danh sách mã và VW-13 theo `AsOfDate` đã áp; OQ-M12-012 đã đóng; OQ-M12-018, OQ-M12-019, OQ-M12-020, OQ-M12-021, OQ-M12-022, OQ-M12-023 và OQ-M12-024 có ở mục 8 và được nhắc ở thân file; AC đã chuyển về đúng file chức năng và số AC ở `00_index.md` khớp từng file
- [x] Rà theo hợp đồng 0.4.41 (đợt R7b): BR-M12-078 và AC-M12-135 mới; OQ-M12-024 đã đóng; BR-M12-049, BR-M12-050, BR-M12-053, BR-M12-055, BR-M12-062, BR-M12-073, BR-M12-075, BR-M12-077, BR-M12-046, BR-M12-065, BR-M12-069 trỏ nguồn về hợp đồng; OQ-M12-018 nối ND-4; OQ-M12-019, OQ-M12-021, OQ-M12-022, OQ-M12-023 cập nhật; `contract` giữ `SRS-FLOWS@0.4.0`
- [x] Rà theo kết quả duyệt R9 và hợp đồng 0.4.43 (D91, module version 0.7): dòng của sản phẩm bị tắt theo dõi kho nhận `Result` Bỏ qua và tính như Khớp (BR-M12-050, BR-M12-054, BR-M12-055, BR-M12-060, AC-M12-075, AC-M12-128, AC-M12-136, AC-M12-139, OQ-M12-026); AC-M12-114 và AC-M12-115 đếm 118 dòng Khớp; mã vướng `KHO_CO_BIEN_DONG_NGAY_MOI` ghi ở GATE-06 (BR-M12-044); VW-13 dạng tổng tối đa 366 ngày (BR-M12-045, AC-M12-137); thứ tự khoá có `Partner` và `Complaint`, `RequestId` chỉ lưu Thành công và `ERR-STATE` (BR-M12-011, BR-M12-012, AC-M12-138); `ERR-BUSY` ở TX-05, TX-07 và TX-21 do MOD-08 trả; đổi tên đơn vị tính (OQ-M12-025); `contract` giữ `SRS-FLOWS@0.4.0`
- [x] Rà theo hợp đồng 0.4.44 (2026-11-20, R10b, module version 0.8): phong bì EV-05 và EV-06 thiếu trường (BR-M12-079, AC-M12-140; OQ-M12-027 đóng; ngoại lệ `CreatedUser` trống của dòng tự sinh ở BR-M12-008 và mục 5); VW-13 dạng tổng và SM-10 `Result` 4 khớp hợp đồng (BR-M12-045, BR-M12-054, BR-M12-060; OQ-M12-026 khớp); NA-21 một lý do chung và mã vướng GATE-06 đã ở BR-M12-066 và BR-M12-044; `contract` giữ `SRS-FLOWS@0.4.0`
- [x] Rà theo hợp đồng 0.4.45 (2026-11-20, R11, module version 0.9, mã K4-01, K4-13): BR-M12-012 và AC-M12-138 theo DC-08 mới; `ERR-INPUT` ở BR-M12-011 và AC-M12-141; BR-M12-026 và OQ-M12-025 đóng theo MOD-01; đã đọc AC của M12-F05 và M12-F06, tính lại số học và sửa AC-M12-098; `contract` giữ `SRS-FLOWS@0.4.0`
- [x] Rà theo hợp đồng 0.4.46 (2026-11-20, R13, module version 0.10, D92, D93): BR-M12-080, BR-M12-081, BR-M12-082, BR-M12-083, BR-M12-084, BR-M12-085, BR-M12-086, BR-M12-087, BR-M12-088, BR-M12-089; AC-M12-142, AC-M12-143, AC-M12-144, AC-M12-145, AC-M12-146, AC-M12-147, AC-M12-148, AC-M12-149, AC-M12-150, AC-M12-151, AC-M12-152, AC-M12-153, AC-M12-154, AC-M12-155, AC-M12-156, AC-M12-157, AC-M12-158, AC-M12-159, AC-M12-160, AC-M12-161, AC-M12-162; chức năng mới M12-F07 (`04_F07_chuyen-kho.md`, `07_nghiem-thu_F07.md`, LF-M12-13); sửa BR-M12-001, BR-M12-003, BR-M12-004, BR-M12-005, BR-M12-009, BR-M12-010, BR-M12-011, BR-M12-012, BR-M12-013, BR-M12-014, BR-M12-015, BR-M12-034, BR-M12-035, BR-M12-036, BR-M12-038, BR-M12-039, BR-M12-044, BR-M12-045, BR-M12-047, BR-M12-049, BR-M12-052, BR-M12-053, BR-M12-054, BR-M12-057, BR-M12-062, BR-M12-066, BR-M12-068, BR-M12-069; AC-M12-034, AC-M12-063, AC-M12-079 đặt lại theo kho, CF-30 lớn hơn 0 hoặc đơn giá chép; OQ-M12-028, OQ-M12-029, OQ-M12-030, OQ-M12-031 mở; `contract` giữ `SRS-FLOWS@0.4.0`
- [x] Rà theo hợp đồng 0.4.47 (2026-11-20, R13b, module version 0.11, mã K5-02, K5-03, K5-09, K5-10, K5-12, K5-13, K5-14): AC-M12-163, AC-M12-164, AC-M12-165, AC-M12-166, AC-M12-167, AC-M12-168 mới, AC-M12-142 viết lại theo Tình trạng của tập kho đang xem; sửa BR-M12-013, BR-M12-019, BR-M12-045, BR-M12-066, BR-M12-080, BR-M12-085, BR-M12-086, BR-M12-087; OQ-M12-028, OQ-M12-030, OQ-M12-031 đóng; mọi AC dùng Mở lại ngày đã đặt CF-30 lớn hơn 0; `contract` giữ `SRS-FLOWS@0.4.0`
- [ ] Người dùng đã đọc và xác nhận đủ ý so với nguồn
