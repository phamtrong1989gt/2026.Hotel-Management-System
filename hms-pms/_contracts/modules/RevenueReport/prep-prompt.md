# prep-prompt — RevenueReport (dev chốt 2026-12-01, A-124)

> Ráp ở Bước 1 của `/gen-module 46` từ prompt `_plan/prompts/46-RevenueReport.md`, chức năng F-15-01, 02, 03, 04, 08, 13 (đã `[dev duyệt 2026-11-21]`), decisions A-124.

```
Module: RevenueReport (moduleName Main; spec = thư mục = controller = RevenueReport; route api/main/RevenueReport; FE features/main/revenue-report) — module XEM, KHÔNG sở hữu bảng.
Bảng (chỉ đọc): Reservation*, Room, RoomType, Transaction / TransactionItem (QUA dịch vụ Folio), NightAuditLog, NightAuditAvailability, Partner, PartnerGroup, PartnerReceipt, Hotel, HotelServiceBinding, Service, ServiceType, TimeSystem. KHÔNG đọc EInvoice* (F-15-11 hoãn).
MÀN: M1 công suất phòng + M2 chi tiết phòng bán · M3 ADR · M4 RevPAR · M5 doanh thu theo nhóm dịch vụ + M6 chi tiết giao dịch · M7 báo cáo Night Audit · M9 doanh thu và số đêm theo nhóm nguồn khách / đối tác. KHÔNG dựng M8.
DEV CHỐT (A-124)
1. Phạm vi F-15-01, 02, 03, 04, 08, 13; HOÃN F-15-11 (#34 tạm dừng). Prompt 46 giữ `chua-sinh`.
2. Đọc qua dịch vụ / repository có sẵn (Folio IFolioBalanceView / sổ giao dịch, NightAudit, Reservation); KHÔNG sửa tệp của các module đó (chuỗi #28, #24 đang chạy). Tổng hợp (GROUP BY / SUM) ở CSDL, phân trang, trần dòng; không N+1.
3. OQ-M15-021: trần Xuất 50.000 dòng · In 2.000 dòng · thời gian tối đa 60 giây (vượt ⇒ thông báo, không trả nửa vời). OQ-M15-033: định nghĩa chỉ số theo SRS (ghi rõ công thức trong spec).
4. Cô lập khách sạn (H1) cho mọi truy vấn; dữ liệu cá nhân không vào Xuất / nhật ký ngoài trường đặc tả cho phép.
5. Quyền RevenueReport/Index · Export (+ hành động riêng nếu đặc tả); script 2026-12-01_sso-110_revenue-report.sql, menu «Báo cáo ▸ Doanh thu» (theo _plan/menu.md), KHÔNG cấp quyền.
6. Test: số liệu đúng trên bộ dữ liệu gieo (công suất, ADR, RevPAR theo định nghĩa; doanh thu theo nhóm khớp sổ giao dịch, loại giao dịch huỷ / trang 100), biên kỳ, trần, IDOR khách sạn khác; đột biến cho công thức.
7. Hai lượt pt-dev (spec,be rồi fe), một review; màn bảng điều khiển HOÃN UI/UX (control có sẵn, không CSS riêng).
```
- Quy ước: conventions.md (H1). Bài học: lessons.md (#3 đột biến trên bản sao ngoài cây git, #24, #25, #29).
