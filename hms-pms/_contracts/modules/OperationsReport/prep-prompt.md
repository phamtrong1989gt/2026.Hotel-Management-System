# prep-prompt — OperationsReport (dev chốt 2026-12-01, A-128)

```
Module: OperationsReport (spec = thư mục = controller = OperationsReport; route api/main/OperationsReport; FE features/main/operations-report) — module XEM, không sở hữu bảng.
MÀN: M1 sổ công nợ đang mở + M2 chi tiết tiền cọc + M3 chi tiết công nợ đối tác · M4 khách đến / đi + M5 phòng-đơn của đơn · M6 báo cáo nhanh cuối ngày · M7 tồn kho + M8 biến động kho · M9 Dashboard · M10 kiểm soát nội bộ.
DEV CHỐT (A-128)
1. Phạm vi F-15-05, 06, 07, 09, 10, 12.
2. Khuôn #46 RevenueReport (A-124): đọc qua dịch vụ có sẵn (Folio VW-06 / 22, PartnerReceipt, Reservation, Stock #38, NightAudit), KHÔNG sửa tệp của module khác; tổng hợp ở CSDL; trần Xuất 50.000 / In 2.000 / 60 giây; định nghĩa chỉ số theo SRS.
3. Dashboard: control có sẵn, HOÃN UI/UX.
4. Quyền OperationsReport/Index · Export (+ riêng nếu đặc tả); script 2026-12-01_sso-112_operations-report.sql, menu «Báo cáo ▸ Vận hành», KHÔNG cấp quyền.
5. Test số liệu trên dữ liệu gieo + đột biến công thức; hai lượt (spec,be rồi fe), một review.
```
- Quy ước: conventions.md (H1). Bài học: lessons.md (#3 đột biến trên BẢN SAO RIÊNG ngoài cây git, #13, #22, #25, #26, #29).
