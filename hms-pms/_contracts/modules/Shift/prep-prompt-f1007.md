# prep-prompt — Shift F-10-07 (dev chốt 2026-12-01, A-126)

```
Module: Shift — MỞ RỘNG (spec + mã đợt 1 đã có).
DEV CHỐT (A-126)
1. F-10-07: bên nhận EV-10 / EV-11 ghi ShiftDayCut (bảng sở hữu theo sql-table; tạo model nếu chưa có), báo cáo bàn giao chia giao dịch theo ngày kinh doanh.
2. Đăng ký kiểm ca vào cổng đóng ngày / mở lại ngày theo đặc tả (NA-08 ShiftOpen đã do #24 cài — KHÔNG trùng; chỉ thêm kiểm còn thiếu của F-10-07; GATE-06 của MOD-10).
3. Bên nhận chạy ngoài giao dịch đóng ngày (A-123): giao dịch riêng, idempotent theo (khách sạn, ngày), lỗi ghi log không lan.
4. OQ-M10-043: thiếu mốc cũ ⇒ CẢNH BÁO CA_CHUA_NHAN_SU_KIEN.
5. Giữ đếm mù A-108; không đổi hợp đồng ShiftCashAggregateDTO.
6. Test hành vi + đột biến; một lượt, một review.
```
- Quy ước: conventions.md (H1). Bài học: lessons.md (#3 đột biến trên BẢN SAO RIÊNG ngoài cây git, #13, #22, #25, #26, #29).
