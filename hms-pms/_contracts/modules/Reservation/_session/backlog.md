# Backlog — Reservation

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

- [ ] FE đợt 1 (lượt 2): danh sách, hộp đơn, form tạo, xếp phòng, Check-in, khách trong phòng — VIBE · FE
- [ ] GATE-11 (R-06-09-30…32) và bộ nhận EV-24 / EV-30 (R-06-09-33…36): chờ module Customer phát hai sự kiện (F-03-05, F-03-07) — VIBE · BE
- [ ] GATE-08 (R-06-03-18) cho MOD-02 khi khoá phòng / đổi loại phòng; VW-02 dạng lịch phòng (R-06-03-16); VW-03 đếm nhóm (R-06-01-23); VW-04 / VW-21 công bố cho module khác — VIBE · BE (khi có bên gọi)
- [ ] Cảnh báo mềm «đơn khác cùng đối tác / cùng điện thoại giao khoảng ngày» (R-06-02-8) — VIBE · BE
- [ ] Phụ phí đến sớm `EAL_IN` (cảnh báo Check-in b, R-06-05-13) và số dư Folio: chờ MOD-08 (#31) — VIBE · BE
- [ ] Mã nhạy cảm `SetManualPrice` / `OverridePriceGroup` (CR-13): kiểm quyền riêng ở máy chủ nếu dev chốt — SPEC · BE
- [ ] Bảng đếm `BookingReference` (H5, QP-7): thay `sp_getapplock` + MAX nếu dev cấp DDL — LÕI/SPEC · BE
- [ ] Đợt 2–4: sửa đơn (F-06-04), đổi phòng (F-06-06), check-out, huỷ / noshow, hoàn tác, hàng loạt, xếp tự động, nhập khách — theo A-104
- [ ] Cảnh báo mềm «đơn khác cùng đối tác / cùng điện thoại người đặt giao khoảng ngày» (R-06-02-8) — HOÃN theo review (A-109), không làm đợt 1 — VIBE · BE
- [ ] Gỡ khách TRƯỚC giờ vào của chính dòng (phòng-đơn Booked chưa tới ngày nhận): hiện mặc định giờ vào của dòng — làm rõ với dev (R-06-09-18) — SPEC · BE
- [ ] ManualPrices (lưới giá theo đêm) ở M6 chưa có ô nhập FE (BE đã nhận) — VIBE · FE
