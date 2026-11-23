---
part_of: MOD-15
file: 07_nghiem-thu_F03.md
kind: acceptance
function: M15-F03
read_first: 00_index.md
also_read: [04_F03_revpar-doanh-thu-tren-phong-kha-dung.md]
---
# MOD-15 Nghiệm thu M15-F03 RevPAR (doanh thu trên phòng khả dụng)

| Mã | Cho trước | Khi | Thì | Quy tắc liên quan |
|---|---|---|---|---|
| AC-M15-034 | Ngày 2026-11-10: 10 phòng với 2 phòng bị khoá (Phòng khả dụng 8); 5 phòng-đêm bán; doanh thu phòng 2,600,000 (tổng `Total` của giao dịch mang `BindingCode` `ROOM_DAY` cộng `EAL_IN`); giao dịch `ROOM_HOUR` có `Total` 200,000 | Xem RevPAR ngày 2026-11-10 | Phòng-đêm khả dụng 8; Doanh thu phòng 2,600,000; RevPAR 325,000 (2,600,000 chia 8); doanh thu thuê giờ không nằm trong RevPAR | BR-M15-030, BR-M15-031, BR-M15-032, BR-M15-033 |
| AC-M15-035 | Ngày có Doanh thu phòng 2,600,000, Phòng bán 5, Phòng khả dụng 8 | Xem RevPAR kèm ba cột tham chiếu | Công suất 62.5; ADR 520,000; RevPAR 325,000 tính trực tiếp từ các tổng và bằng ADR nhân Công suất; báo cáo không nhân hai số đã làm tròn | BR-M15-034 |
| AC-M15-036 | Mọi phòng của khách sạn bị khoá hiệu lực suốt ngày 2026-11-10 | Xem RevPAR ngày 2026-11-10 | RevPAR hiện "-"; không chia cho 0; phòng bị khoá không nằm trong mẫu số | BR-M15-032, BR-M15-033 |
| AC-M15-158 | Ngày 2026-11-10: 10 phòng với 2 phòng bị khoá (Phòng khả dụng 8); 5 phòng-đêm bán; năm giao dịch `ROOM_DAY`, mỗi giao dịch một đêm giá 500,000, phí dịch vụ 5%, thuế 10% (`TotalFirstTax` 500,000; `TotalService` 25,000; `TotalTax` 52,500; `Total` 577,500); một giao dịch `ROOM_HOUR` có `Total` 231,000 | Xem RevPAR ngày 2026-11-10 kèm ba cột tham chiếu | Doanh thu phòng 2,887,500 (5 nhân 577,500); RevPAR 360,938 (2,887,500 chia 8 là 360,937.5, làm tròn nửa lên); ADR tham chiếu 577,500; Công suất 62.5; RevPAR không phải 312,500 (2,500,000 chia 8, tính từ `TotalFirstTax`); doanh thu thuê giờ không nằm trong RevPAR; bảng không có cột Doanh thu thuần, Phí dịch vụ hay Thuế | BR-M15-031, BR-M15-033, BR-M15-034 |
| AC-M15-191 | Ngày 2026-11-10 đã đóng: Phòng khả dụng 10, Doanh thu phòng 2,500,000, giảm giá toàn đơn (`IsDiscountTrans` true) `Total` âm 250,000; ngày 2026-11-12 có điều chỉnh sau đóng ngày `ROOM_DAY` âm 100,000 và Phòng khả dụng 10 | Xem RevPAR Theo ngày kỳ 2026-11-10 đến 2026-11-12 | Ngày 2026-11-10: RevPAR 250,000 (2,500,000 chia 10), cột Giảm giá toàn đơn âm 250,000 không trừ vào RevPAR; ngày 2026-11-12: RevPAR âm 10,000 hiển thị số âm có dấu trừ, không hiện "-"; RevPAR ngày 2026-11-10 không đổi | BR-M15-149, BR-M15-033 |
