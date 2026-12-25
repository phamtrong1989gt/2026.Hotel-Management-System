---
module: RevenueReport
trang_thai: no            # no | dang-lam | da-tra
ghi_ngay: 2026-12-01
tra_ngay:                 # điền khi da-tra
---
# Nợ UI/UX — RevenueReport

> DEV CHỐT 7 (prep-prompt, A-124): màn bảng điều khiển HOÃN UI/UX — sinh bản CƠ BẢN theo `ux/kinds/analytics-dashboard` («xuất sổ / thống kê») + control có sẵn của lõi, KHÔNG thư viện biểu đồ mới (UI-15-01-14: không biểu đồ); CSS riêng DUY NHẤT là hàng lọc dùng chung (xem mục «Đã làm ở đợt 6»). Tệp này là sổ nợ; chạy `/ui-design RevenueReport --tra-no` khi trả.

## Màn còn nợ
| Màn | Loại khung FE | Số đo (ô · nhóm · ô phụ thuộc · lưới con · tab) | Tiêu chí chạm | Tệp FE |
|---|---|---|---|---|
| M1 — Công suất phòng | «xuất sổ» + thanh chọn 6 báo cáo + bản in | 3 ô lọc (+ Chọn / Bỏ tất cả) · 8 / 6 cột · hàng Tổng · hộp M2 | bảng phân trang có hàng Tổng chưa có khung; bản in A4 | `FE/src/app/features/main/revenue-report/occupancy/` |
| M2 — Phòng bán ngày X | `detail-dialog` xl | 8 cột · phân trang máy chủ | lưới phân trang trong hộp tự dựng | `…/revenue-report/occupancy-detail/` |
| M3 / M4 — ADR · RevPAR | «xuất sổ» + bản in | 2 ô lọc · 8 cột (+3 / +1 cột ẩn) | cấu hình cột ẩn không có ở `g-simple-table` | `…/revenue-report/adr/`, `…/revpar/` |
| M5 — Doanh thu theo nhóm dịch vụ | «xuất sổ» + dải lệch + bản in | 5 ô lọc · ≤ 8 cột · dòng nhóm / con | dòng nhóm – con, phân trang theo nhóm | `…/revenue-report/service-revenue/` |
| M6 — Giao dịch của dòng | `detail-dialog` fullscreen | 15 cột · phân trang máy chủ · hàng Tổng | ghim hai cột trái (chỉ ghim được một) | `…/revenue-report/service-revenue-detail/` |
| M7 — Báo cáo Night Audit | lưới thẻ (8 khối) + bảng giao dịch + bản in | 1 ô lọc · 4 dải ô số · 5 bảng · 1 lưới phân trang | lưới thẻ 2 cột ≥ 1280px, thanh «Đi tới» | `…/revenue-report/night-audit/`, `…/parts/revenue-report-night-audit-blocks.*` |
| M9 — Doanh thu theo nguồn khách | «xuất sổ» + bản in | 4 ô lọc · 5 cột · dòng nhóm / đối tác | ô Đối tác tìm trên máy chủ | `…/revenue-report/source/` |

## Điểm bản cơ bản chưa đạt mục Giao diện (xử khi trả nợ)
- Hình dạng thật: hàng lọc 6 báo cáo đã chụp ui-snap (đợt 6, 1366px, sạch); CHƯA kiểm trên dữ liệu thật: nút liên kết trong ô số, pill «Tạm tính».
- Bảng báo cáo vẽ bằng `g-simple-table` + `mat-paginator` (cần hàng Tổng chân bảng — `g-table-template` không có); mất hộp «Cấu hình cột»: cột ẩn mặc định (ADR ba cột thành phần, RevPAR Phòng-đêm bán, M7 ba khoản + Ghi chú) đổi thành nút «Hiện cột…» (ADR / RevPAR) hoặc hiện sẵn (M7 Ghi chú); tiêu đề cột không có `title` giải thích (chuyển thành dòng chú thích dưới bảng).
- Hàng Tổng KHÔNG vẽ khi bảng rỗng (luật của `g-simple-table`) — đặc tả muốn «hàng Tổng 0».
- Không ô Khách sạn trong hàng lọc: khách sạn = khách sạn của vai trò đang chọn (A-83, decisions #4) — tên khách sạn ở phụ đề thẻ kết quả.
- Màn dùng `g-header` + hàng tab như mẫu `stock` (chưa đúng U21 «hàng tab thay tiêu đề trang»); mỗi báo cáo là một route con, không phải một trang `fix-page--fill` lấp khung nhìn.
- «Đang tính báo cáo…» sau 10 giây chưa có (chỉ skeleton / vạch tiến trình).
- Bấm «Xem» lại thì bảng cũ biến mất, chỉ còn skeleton (lớp nền chung của các báo cáo, gồm cả «Đối chiếu»); đặc tả UI-15-11-3 / -6 muốn giữ bảng kèm lớp phủ.
- M7: thanh «Đi tới» theo thẻ, lưới hai cột từ 1280px và liên kết sang Nhật ký đóng ngày (UI-15-08-17) chưa dựng; bảng giao dịch chưa có dòng phụ (Phòng · Folio · Trang / Loại dịch vụ / Người ghi).
- M6: chỉ ghim được cột đầu (`stickyFirstColumn`), đặc tả muốn ghim STT + Mã giao dịch; pill «Loại giao dịch» là chữ thường.
- Bản in: từ 2026-12-20 «In» tải PDF dựng ở dịch vụ báo cáo (A4, tiêu đề cột lặp mỗi trang); còn thiếu chữ ký, logo. Khối in HTML cũ còn trong mã nhưng không dùng — chờ dọn.
- M9 ô Đối tác: nạp tối đa 1.000 đối tác rồi tìm trên máy khách — `ct-select-for-api` gửi `key`, `GetPartners` đọc `Keyword` (backlog).

## Đã làm ở đợt UI/UX 6 (2026-12-09, dev duyệt phác «ok, 1 đổi ô chọn, 2 giữ»)
- Hàng lọc dựng lại theo khuôn «xuất sổ»: MỘT hàng ô lọc xuống dòng được (rộng theo nội dung, không chia lưới đều), hàng nút riêng (Xem · Đặt lại · Xuất Excel · In), dòng «Ngày hệ thống …» dưới cùng; nhãn ô đầu không còn bị cắt. CSS dùng chung ở `FE/src/app/features/main/report-filter/report-filter.scss` (chỉ token `--g-*`, biến độ rộng `--rpt-w-*`, theo tiền lệ `room-plan.component.scss`) — LÕI chưa có lớp «hàng lọc xuất sổ» dùng chung; khi có thì bỏ tệp này.
- Nhóm nút liền khối (`ct-choice-group`) trong hàng lọc đổi thành ô chọn một giá trị có nhãn (`ct-select-for-storage`): Công suất phòng, ADR, RevPAR, Nhóm dịch vụ (cùng nhãn «Cách xem») và Nguồn khách («Xem theo») — 5 nhóm. Chữ ô trống đổi «Chọn bộ lọc rồi bấm Xem» (bỏ «khách sạn» — màn không có ô Khách sạn).
- «Sổ» (Guest Ledger | Tiền cọc | City Ledger; Khách đến | Khách đi) GIỮ `g-tabs variant="segmented"` — chuẩn lõi, dev chốt giữ.
- Nút «Xem» vẫn khoá khi bộ lọc sai và nêu lý do ở tooltip (khoá trạng thái có chủ ý).
- Ô chọn nhiều + nút «Chọn tất cả / Bỏ tất cả» (Công suất phòng) gói một khối `.rpt-pair` — xuống dòng thì cùng xuống. Ô chọn của lõi có sàn ≈ 244px nên không thu hẹp hơn.

## Đã làm ở đợt review UX 2026-12-24 (dev chốt)
- Khoá Xuất / In khi ô lọc đã đổi; nhận `?date=` từ Dashboard; mã ca → «Ca {{n}}»; bỏ «Thời gian chạy kiểm (giây)»; «Sổ cái» → «Doanh thu ghi sổ»; «8%» và «đ»; bảng trong hộp dense + trackBy; hộp chỉ xem đóng bằng Esc.
