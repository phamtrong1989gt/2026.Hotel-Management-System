---
module: OperationsReport
trang_thai: dang-lam      # no | dang-lam | da-tra
ghi_ngay: 2026-12-01
tra_ngay:                 # điền khi da-tra
---
# Nợ UI/UX — OperationsReport

> DEV CHỐT 3 (prep-prompt, A-128): Dashboard và các báo cáo HOÃN UI/UX — sinh bản CƠ BẢN theo `ux/kinds/analytics-dashboard` («xuất sổ / thống kê») + control có sẵn của lõi (`g-stat-tiles`, `g-simple-table`, `g-note`, `ct-info`), KHÔNG CSS riêng, KHÔNG thư viện biểu đồ mới. Khuôn như #46 RevenueReport (lớp nền `parts/` riêng của module). Tệp FE: `FE/src/app/features/main/operations-report/`.

## Màn còn nợ
| Màn | Loại khung FE | Số đo (ô · nhóm · ô phụ thuộc · lưới con · tab) | Tiêu chí chạm | Tệp FE |
|---|---|---|---|---|
| M1 — Sổ công nợ đang mở | «xuất sổ» + ô «Sổ» 3 thẻ + bản in | 2–3 ô lọc / thẻ · 11 / 9 / 13 cột · hàng Tổng · 2 hộp | cấu hình cột ẩn (UI-15-05-11: 8 cột mặc định) không có ở `g-simple-table` ⇒ đang hiện đủ cột; sắp theo tiêu đề cột Guest Ledger chưa có (gửi SortBy trống = thứ tự mặc định R-15-05-18); đổi thẻ ĐỌC LẠI thẻ đã Xem thay vì giữ kết quả cũ | `…/operations-report/ledger/` |
| M2 / M3 — Tiền cọc · Công nợ đối tác | `detail-dialog` md / lg | 4 / 5 cột · M3 phân trang máy chủ | lưới phân trang trong hộp tự dựng | `…/deposit-detail/`, `…/city-ledger-detail/` |
| M4 / M5 — Khách đến và đi · phòng-đơn của đơn | «xuất sổ» + ô «Sổ» 2 thẻ + khối tổng hợp | 5 ô lọc · ≤ 16 cột · dòng phụ (đối tác, loại phòng, số đêm…) | dòng phụ trong ô chưa có ⇒ cột riêng; dòng tô nền cảnh báo chỉ bằng pill chữ + biểu tượng ở cột Trạng thái | `…/arrival/`, `…/arrival-rooms/` |
| M6 — Báo cáo nhanh cuối ngày | lưới thẻ số + Top 5 | 1 ô lọc · 5 dải ô số · 1 bảng | dải `g-status-band` chưa có ⇒ `g-note` theo tông; ô hero `card-stat` chưa dùng; bản in một trang A4 dọc | `…/daily-flash/`, `…/parts/operations-report-flash-blocks.*` |
| M7 / M8 — Tồn kho · biến động kho | «xuất sổ» + bản in · `detail-dialog` xl | 4 ô lọc · 13 cột · dải `ct-info` + 9 cột | pill Cảnh báo / Loại vẽ bằng tông chữ (`cellTone`); dòng phụ «mã · đơn vị · kho» thành cột riêng | `…/stock/`, `…/stock-movements/` |
| M9 — Dashboard | **Gói A + Gói B đã dựng 2026-12-16** theo bản mẫu dev chốt: dải trạng thái · ô chỉ số · khách đến và đi + tình trạng phòng · 7 ngày + dịch vụ · cột «Cần chú ý» đủ · 14 đêm · đêm mai | 1 ô lọc ngày | Màn thật Gói A đã xem 2026-12-16; phần Gói B CHƯA chụp màn thật (điều phối chụp, dev xem) | `…/dashboard/`, `…/parts/ops-dash-*` |
| M10 — Kiểm soát nội bộ | hai card bảng | 2 ô lọc · 11 + 8 cột · hai phân trang | thanh «Đi tới» chưa có; tiêu đề cột nhóm Đền bù / Điều chỉnh (đang ghép chữ «Đền bù: …»); dòng phụ «Trong đó thuần» thành cột riêng | `…/internal-control/` |
| Bản in (M1, M4, M6, M7) | khối in trong trang | — | ĐÃ THAY 2026-12-20 bằng PDF dựng ở dịch vụ báo cáo (A4, tiêu đề cột lặp mỗi trang); khối in HTML cũ còn trong mã nhưng không dùng — chờ dọn | `…/parts/operations-report-print.*` |

## Đã làm ở đợt UI/UX 6 (2026-12-09, dev duyệt phác «ok, 1 đổi ô chọn, 2 giữ»)
- Hàng lọc dựng lại theo khuôn «xuất sổ»: MỘT hàng ô lọc xuống dòng được (rộng theo nội dung, không chia lưới đều), hàng nút riêng (Xem · Đặt lại · Xuất Excel · In), dòng «Ngày hệ thống …» dưới cùng; nhãn ô đầu không còn bị cắt. CSS dùng chung ở `FE/src/app/features/main/report-filter/report-filter.scss` (chỉ token `--g-*`, biến độ rộng `--rpt-w-*`, theo tiền lệ `room-plan.component.scss`) — LÕI chưa có lớp «hàng lọc xuất sổ» dùng chung; khi có thì bỏ tệp này.
- Nhóm nút liền khối (`ct-choice-group`) trong hàng lọc đổi thành ô chọn một giá trị có nhãn (`ct-select-for-storage`): Kiểm soát nội bộ «Xem theo», Sổ công nợ «Loại số dư». Chữ ô trống đổi «Chọn bộ lọc rồi bấm Xem»; nhãn Kiểm soát nội bộ «Xem theo».
- «Sổ» (Guest Ledger | Tiền cọc | City Ledger; Khách đến | Khách đi) GIỮ `g-tabs variant="segmented"` — chuẩn lõi, dev chốt giữ.
- Nút «Xem» vẫn khoá khi bộ lọc sai và nêu lý do ở tooltip (khoá trạng thái có chủ ý).
- Ô chọn nhiều + nút «Chọn tất cả / Bỏ tất cả» (Khách đến, Tồn kho) gói một khối `.rpt-pair`; ô «Trạng thái» (Khách đến) rộng riêng `--rpt-w-wide` 27rem vì mặc định chọn sẵn bốn trạng thái mà lõi cắt chữ «…» không có tooltip (nợ lõi).

## Đã làm ở đợt review UX 2026-12-24 (dev chốt)
- Dashboard lên làm màn đầu; khoá Xuất / In khi ô lọc đã đổi; đổi thẻ Khách đến ↔ đi tự đọc lại; «Tiền DV» một ô; tiền có «đ»; cột «Hành động»; bảng trong hộp dense + trackBy; hộp chỉ xem đóng bằng Esc; bảng rộng ghim cột. Chưa làm: gom kiểu tab / hàng tab nhảy, phím tắt kỳ của `ct-date-range` (lõi) — xem backlog.
