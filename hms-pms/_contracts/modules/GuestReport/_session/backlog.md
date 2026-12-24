# Backlog — GuestReport

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

- [x] FE lượt 2: M1–M7 (route `guest-report`, thanh chọn 6 báo cáo, control có sẵn, KHÔNG CSS riêng — DEV CHỐT 8) · VIBE · FE — 2026-12-01, nợ UI ở `../ui-debt.md`
- [ ] Lõi: `g-simple-table` chưa có dòng mở rộng (dòng con sản phẩm F-15-17) và cấu hình cột ẩn · LÕI · FE
- [ ] DEV CHỐT 6: đo AC-M15-182 (300 phòng, 366 ngày, 120.000 giao dịch / 25.000 đơn) trước khi thêm chỉ mục (`ReservationRoom` theo HotelId + ngày trả; `Transaction` phủ ServiceId / CreatedUser / PaymentKind) hoặc bảng đệm EP-06 · VIBE · BE
- [ ] Khi #28 / #31 công bố VW-03 / VW-05 dạng tổng gom (GROUP BY ở CSDL): đổi các bảng nhóm F-15-14 / 15 / 16 / 18 / 19 sang khung nhìn, bỏ trần quét (decisions #11) · VIBE · BE
- [ ] Module chủ (#33 PartnerReceipt / #31 Folio): VW-20 đọc phần còn nợ theo DANH SÁCH mã đơn (hiện phải nạp sổ của từng đối tác — decisions #15) · FIX · BE (module khác)
- [ ] Lõi: `IExportService.ExportRowsAsync` chưa có dòng tiêu đề (khách sạn, logo, bộ lọc, «Số liệu lúc», người thực hiện) và nhiều trang tính — decisions #17 · LÕI · BE
- [ ] Lõi / OQ-M15-046: danh sách người dùng của khách sạn cho ô Người ghi F-15-17 (kể cả người đã khoá) — BE chỉ nhận `CreatedUserIds` · LÕI · FE
- [x] 2026-12-13 (lượt ShiftCashMovement): tiêu đề nhóm trong hộp / khối in: `mat-icon` đưa vào TRONG `h3.g-cluster` để cùng dòng với tên (test `form-dialog-ul-sweep` canh), commit ec600b5. · FIX · FE
- [ ] (2026-12-21, lượt Hotel «logo khách sạn», A-216) Bản in PDF và «Xem bản in» của module này nay có LOGO khách sạn ở đầu trang (gắn chung ở `PmsReportPrinter`, không đổi mã của module); ba DTO đầu trang báo cáo trên MÀN HÌNH (`*ReportHeaderDTO.Logo`) vẫn mang đường dẫn cũ, chưa dùng ảnh — chỉ đổi nếu màn cần hiện logo · VIBE · BE+FE
