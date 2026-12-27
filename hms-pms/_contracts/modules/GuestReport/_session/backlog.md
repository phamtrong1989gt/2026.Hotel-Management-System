# Backlog — GuestReport

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

`[→]` = việc theo dõi ở nơi khác: sổ của module chủ, hoặc nhóm đề nghị lõi ở [de-nghi-loi.md](../../../_plan/de-nghi-loi.md).

- [x] FE lượt 2: M1–M7 (route `guest-report`, thanh chọn 6 báo cáo, control có sẵn, KHÔNG CSS riêng — DEV CHỐT 8) · VIBE · FE — 2026-12-01, nợ UI ở `../ui-debt.md`
- [ ] **PMS chuyển sang dùng:** dòng con sản phẩm F-15-17 — lõi đã có dòng mở rộng cho `g-simple-table` từ 7.2.3 (`[rowDetailTemplate]`). Còn thiếu ở lõi: cấu hình cột ẩn cho `g-simple-table` (nhóm 15 ở `_contracts/_plan/de-nghi-loi.md`) · VIBE + LÕI
- [ ] DEV CHỐT 6: đo AC-M15-182 (300 phòng, 366 ngày, 120.000 giao dịch / 25.000 đơn) trước khi thêm chỉ mục (`ReservationRoom` theo HotelId + ngày trả; `Transaction` phủ ServiceId / CreatedUser / PaymentKind) hoặc bảng đệm EP-06 · VIBE · BE
- [→] Khi #28 / #31 công bố VW-03 / VW-05 dạng tổng gom (GROUP BY ở CSDL): đổi các bảng nhóm F-15-14 / 15 / 16 / 18 / 19 sang khung nhìn, bỏ trần quét (decisions #11) · VIBE… ⟶ theo dõi ở sổ RevenueReport, mục tổng gom (RevenueReport làm chủ).
- [ ] Module chủ (#33 PartnerReceipt / #31 Folio): VW-20 đọc phần còn nợ theo DANH SÁCH mã đơn (hiện phải nạp sổ của từng đối tác — decisions #15) · FIX · BE (module khác)
- [→] Lõi: `IExportService.ExportRowsAsync` chưa có dòng tiêu đề (khách sạn, logo, bộ lọc, «Số liệu lúc», người thực hiện) và nhiều trang tính — decisions #17 · LÕI · BE ⟶ chờ lõi: nhóm 4 ở `_contracts/_plan/de-nghi-loi.md`.
- [→] Lõi / OQ-M15-046: danh sách người dùng của khách sạn cho ô Người ghi F-15-17 (kể cả người đã khoá) — BE chỉ nhận `CreatedUserIds` · LÕI · FE ⟶ chờ lõi: nhóm 5 ở `_contracts/_plan/de-nghi-loi.md`.
- [→] Lõi: chưa có lớp dùng chung «hàng lọc xuất sổ» — xem `report-filter/report-filter.scss` (dùng chung với RevenueReport / OperationsReport); khi lõi có thì bỏ tệp này… ⟶ chờ lõi: nhóm 15 ở `_contracts/_plan/de-nghi-loi.md`.
- [→] Lõi: ô chọn nhiều cắt chữ «…» KHÔNG có tooltip khi mặc định chọn sẵn nhiều giá trị ⇒ ô «Loại» (Thanh toán của khách) phải rộng 27rem để hiện đủ bốn loại… ⟶ chờ lõi: nhóm 8 ở `_contracts/_plan/de-nghi-loi.md`.
- [x] 2026-12-13 (lượt ShiftCashMovement): tiêu đề nhóm trong hộp / khối in: `mat-icon` đưa vào TRONG `h3.g-cluster` để cùng dòng với tên (test `form-dialog-ul-sweep` canh), commit ec600b5. · FIX · FE
- [→] (2026-12-21, lượt Hotel «logo khách sạn», A-216) Bản in PDF và «Xem bản in» của module này nay có LOGO khách sạn ở đầu trang (gắn chung ở `PmsReportPrinter`, không đổi… ⟶ theo dõi ở sổ Hotel, mục «ba DTO đầu trang báo cáo» (cùng một việc).
- [ ] (2026-12-24, review UX S7) Ô «Mã người ghi» / «Mã ca» → ô chọn nạp sẵn (nhãn là tên; nhiều giá trị nếu BE nhận danh sách). Cần BE: `GetContext` trả `users` + `shifts` của khách sạn · BE+FE · chờ dev
- [ ] (2026-12-28, A-238 K1-10) Tên báo cáo «Tỷ lệ huỷ và NoShow» còn viết «NoShow» ở vi.json, `GuestReportRules`, mẫu in và danh mục báo cáo (`report-center-seed`): đổi thành «No-show» cùng lúc bốn nơi, kèm một script · VIBE · BE + FE + SQL
