---
part_of: MOD-04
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
- [x] Bám hợp đồng luồng: mục 6 nhắc đủ XF-01, XF-02, XF-03, XF-04, XF-06, XF-21, EV-22, INV-10, INV-21, VW-08 và CF-18; `depends_on` chỉ trỏ MOD-02 và MOD-03 (cùng tầng Nền)
- [x] Phiếu 0.4.0 của MOD-04: sáu dòng (hợp đồng 0.4.0, Sao chép giá, `IsNET`, `AuditLog` cùng hành động nhạy cảm, CF-18, mục 6) đã làm; mọi `BR` mới có `AC`; hai mã hành động mới khai `inherit_from`
- [x] Rà bản 0.4.1 của hợp đồng: `TicketPriceHourSetting`, `PriceBasis`, `Notice`, INV-21 và mục 12 khớp module; xoá thật gọi đếm tham chiếu DC-12 (BR-M04-072); mục 6 đối chiếu với các mã đổi nghĩa của mục 13 hàng 0.4.1, chỉ INV-05, INV-10, INV-21 và VW-08 liên quan MOD-04
- [x] Rà bản 0.4.4 của hợp đồng: `IsNET` của ô giá ngày khi giá giờ chuyển sang giá ngày, `Notice` hiện ở xem trước ghi tiền phòng, giờ ra tính tiền (VW-08, CF-18, XF-06); các mã đổi nghĩa khác của hàng 0.4.4 (XF-10, XF-21, INV-21, mục 12, DC-14, XF-26, CR-13) không đổi quy tắc nào của MOD-04
- [x] Rà bản 0.4.5 của hợp đồng: `IsNET` của ô giá ngày trống thì theo `ROOM_DAY` nếu đã gán, không thì `ROOM_HOUR` (VW-08, CF-18); các mã đổi nghĩa khác ở hàng 0.4.5 (DC-13, DC-14, XF-26, SM-09, CF-10, CF-11, XF-06 bước 2 và 4, XF-10, XF-27, GAP-36, GATE-03, mục 12) không đổi quy tắc nào của MOD-04
- [x] Rà bản 0.4.15 của hợp đồng: VW-08 thêm dạng khoảng ngày (BR-M04-073, BR-M04-074, BR-M04-075, BR-M04-076, LF-M04-12); các mã đổi nghĩa khác của hàng 0.4.15 (VW-04, VW-07, CMD-08, EV-31, EV-32, EV-33, XF-34, XF-35, XF-36, XF-37) không đổi quy tắc nào của MOD-04; EV-22 vẫn do MOD-04 phát, chỉ thêm bên nhận MOD-16 mà MOD-04 không biết (CR-05)
- [x] Rà theo hợp đồng 0.4.32 (D75): nhóm nguồn khách thuộc khách sạn của bảng giá (BR-M04-077, AC-M04-089, AC-M04-090); INV-37 có ở mục 6; các mã đổi nghĩa khác của hàng 0.4.32 (VW-18, CMD-04, CMD-07, GATE-11, EV-24, EV-29, EV-30) không có trong MOD-04; `contract` giữ `SRS-FLOWS@0.4.0`
- [x] Rà theo hợp đồng 0.4.40 (D89, duyệt R6): mốc giờ và mốc phụ phí có cột `IsNET` ghi true (BR-M04-078, BR-M04-079, T34); cảnh báo thiếu mốc giờ, nhãn "(chưa có giá giờ)" (BR-M04-080, BR-M04-081, T32); số giờ tính 0 chọn mốc nhỏ nhất (BR-M04-039, BR-M04-054, OQ-M04-019); MOD-06 tra thử VW-08 giá giờ lúc tạo đơn và Check-in (mục 6); Lưu tạm giá riêng từng loại phòng và kiểm lệch giá lúc Áp dụng (BR-M04-020, BR-M04-021, BR-M04-082); mọi BR mới có AC; OQ-M04-010, OQ-M04-011, OQ-M04-014 đã đóng theo D89; `contract` giữ `SRS-FLOWS@0.4.0`
- [x] Rà theo hợp đồng 0.4.41 (R7b, D89): `MinutesBlock` gọi là phút ân hạn và lần tra thử `Minutes` bằng `MinutesBlock` cộng 1 (BR-M04-039, BR-M04-054, BR-M04-080, BR-M04-084, AC-M04-098); chỉ đọc nhóm (a) của VW-09 (BR-M04-083, AC-M04-097); OQ-M04-019 giữ mở nối ND-2; mọi BR mới có AC; các mã đổi nghĩa khác của hàng 0.4.41 không đổi quy tắc nào của MOD-04; `contract` giữ `SRS-FLOWS@0.4.0`
- [x] Rà theo hợp đồng 0.4.42 (D90, bỏ che và mã hoá): nhóm (c) của VW-09 trả số giấy tờ nguyên văn nên câu liệt kê nhóm (c) ở BR-M04-083 bỏ chữ "đã che"; MOD-04 vẫn chỉ đọc nhóm (a), không xin cột nào của `Customer` (AC-M04-097); không có BR hay AC mới; MOD-04 không lưu, không hiện số giấy tờ; các mã đổi nghĩa khác của hàng 0.4.42 (INV-22, VW-18, hành động xem giấy tờ ở mục 12) không có trong MOD-04; nhật ký của core không xoá, không che (D32) giữ; `contract` giữ `SRS-FLOWS@0.4.0`
- [x] Rà theo hợp đồng 0.4.43 (D91, R10, báo cáo duyệt lại R9 của MOD-04): ngoại lệ có tên của DC-14 cho VW-08 dạng khoảng ngày (BR-M04-025, BR-M04-074); `Minutes` đổi từ giây bằng cách cắt giây (BR-M04-012, AC-M04-103); số giờ tính 0 chỉ áp cho giá giờ (BR-M04-039, BR-M04-054, OQ-M04-019, OQ-M04-024, AC-M04-104); XF-02 bước 3 thay bước 1 ở BR-M04-080 và mục 6; các điểm module tự sửa theo R9: tiêu đề mới tắt (BR-M04-085, BR-M04-088), ràng buộc duy nhất có điều kiện (BR-M04-086, BR-M04-089), ngữ cảnh tìm kiếm của ba nút (BR-M04-093), so và ghi cùng giao dịch (BR-M04-082), mã băm xem trước và thứ tự trạng thái (BR-M04-064, BR-M04-092), thông điệp theo trường (BR-M04-090), giá bất thường (BR-M04-091), cảnh báo thiếu ô giá ngày (BR-M04-087) và thiếu mốc phụ phí (BR-M04-094); mọi BR mới có AC; OQ-M04-020 và OQ-M04-023 đóng theo D91; các mã đổi nghĩa khác của hàng 0.4.43 không đổi quy tắc nào của MOD-04; `contract` giữ `SRS-FLOWS@0.4.0`
- [x] Rà theo hợp đồng 0.4.44 (R10b): VW-08 ghi rõ lời gọi phụ phí có số giờ tính 0 bị từ chối (BR-M04-054, AC-M04-104, OQ-M04-024 đóng); lưới giá ngày thuộc ngoại lệ (a) của DC-14 (BR-M04-025, BR-M04-074); Xoá giá nhiều ô gọi DC-12 theo lô tối đa 100 mã (BR-M04-072, AC-M04-079, AC-M04-117, OQ-M04-022 đóng); tên tiêu đề giữ duy nhất theo khách sạn, chặt hơn INV-10 của hợp đồng (BR-M04-028, BR-M04-042); OQ-M04-021 giữ mở chờ người dùng; mọi BR đổi có AC; các mã đổi nghĩa khác của hàng 0.4.44 không đổi quy tắc nào của MOD-04; `contract` giữ `SRS-FLOWS@0.4.0`
- [ ] Người dùng đã đọc và xác nhận đủ ý so với nguồn
