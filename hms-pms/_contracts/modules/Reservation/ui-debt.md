# Nợ UI/UX — Reservation (đợt 1)

DEV CHỐT 7 (A-104): màn phức tạp ⇒ HOÃN UI/UX; dựng bằng `ux/kinds` + control có sẵn, KHÔNG CSS riêng. Nợ:

| Mã | Màn | Nợ |
|---|---|---|
| UI-06-01-1 | M2 hộp đơn | khung `master-detail-dialog` fullscreen chưa có mẫu biên dịch sống — dùng `g-form-sections` + bảng con; bốn khối I–IV |
| UI-06-02-2 | M5 form tạo | lưới dòng loại phòng (Count, Adults, Tồn, giá nhập tay) trong một giao dịch — chưa có tiền lệ |
| UI-06-05-6 | M13 xác nhận Check-in | cần ô tick theo TỪNG khách — hộp lõi `confirmWithNote` không đủ ⇒ hộp tự dựng |
| UI-06-09-x | M21–M28 khách trong phòng | banner khách hạng cao, hộp trùng hồ sơ (M24) |
| — | Số dư Folio | cột «Số dư Folio» chờ MOD-08 (#31): trả null |

## Lượt FE 1 (2026-11-30) — đã dựng / chưa dựng

| Màn | Trạng thái |
|---|---|
| M1 danh sách đơn (lọc Trạng thái · Tìm kiếm · Ngày nhận / trả · Đối tác, dải tạm giữ quá hạn) | ✔ `features/main/reservation/reservation.component` |
| M2 hộp đơn (bốn khối, banner hạng cao, lược đồ giá, khách CHỈ XEM) | ✔ `detail/` (bảng HTML thường — chưa có khung master-detail fullscreen, UI-06-01-1) |
| M7 xếp phòng | ✔ `assign/` |
| M12 + M13 Check-in (chặn, cảnh báo, ô tick đồng ý theo khách) | ✔ `check-in/` |
| M4 xác nhận xuất + nút Xuất | ✔ ở hộp đơn (confirmWithNote, không bộ lọc riêng của bảng phòng-đơn; M3 bộ lọc nâng cao CHƯA) |
| M5 + M6 form tạo đơn, dòng loại phòng, giá nhập tay | ✔ `create/` (dòng loại phòng dựng bằng nhóm control riêng; chưa có ô giá theo từng đêm `ManualPrices`) |
| M21–M28 ghi khách trong phòng | ✔ `guest/` (ứng viên trùng M24 hiện theo mã hồ sơ, chưa có họ tên / số giấy tờ ứng viên) |
| Nút «Thêm mới» ở danh sách | ✔ hiện, quyền Create |
