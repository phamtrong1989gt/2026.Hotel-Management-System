---
module: RevenueReport
trang_thai: no            # no | dang-lam | da-tra
ghi_ngay: 2026-12-01
tra_ngay:                 # điền khi da-tra
---
# Nợ UI/UX — RevenueReport

> DEV CHỐT 7 (prep-prompt, A-124): màn bảng điều khiển HOÃN UI/UX — sinh bản CƠ BẢN theo `ux/kinds/analytics-dashboard` («xuất sổ / thống kê») + control có sẵn của lõi, KHÔNG CSS riêng, KHÔNG thư viện biểu đồ mới (UI-15-01-14: không biểu đồ). Tệp này là sổ nợ; chạy `/ui-design RevenueReport --tra-no` khi trả.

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
- Hình dạng thật trên trình duyệt CHƯA kiểm (không chạy dev server — hook chặn): độ rộng ô lọc, `ct-date-range` trong hàng lọc, nút liên kết trong ô số, pill «Tạm tính».
- Bảng báo cáo vẽ bằng `g-simple-table` + `mat-paginator` (cần hàng Tổng chân bảng — `g-table-template` không có); mất hộp «Cấu hình cột»: cột ẩn mặc định (ADR ba cột thành phần, RevPAR Phòng-đêm bán, M7 ba khoản + Ghi chú) đổi thành nút «Hiện cột…» (ADR / RevPAR) hoặc hiện sẵn (M7 Ghi chú); tiêu đề cột không có `title` giải thích (chuyển thành dòng chú thích dưới bảng).
- Hàng Tổng KHÔNG vẽ khi bảng rỗng (luật của `g-simple-table`) — đặc tả muốn «hàng Tổng 0».
- Không ô Khách sạn trong hàng lọc: khách sạn = khách sạn của vai trò đang chọn (A-83, decisions #4) — tên khách sạn ở phụ đề thẻ kết quả.
- Màn dùng `g-header` + hàng tab như mẫu `stock` (chưa đúng U21 «hàng tab thay tiêu đề trang»); mỗi báo cáo là một route con, không phải một trang `fix-page--fill` lấp khung nhìn.
- «Đang tính báo cáo…» sau 10 giây chưa có (chỉ skeleton / vạch tiến trình).
- M7: thanh «Đi tới» theo thẻ, lưới hai cột từ 1280px và liên kết sang Nhật ký đóng ngày (UI-15-08-17) chưa dựng; bảng giao dịch chưa có dòng phụ (Phòng · Folio · Trang / Loại dịch vụ / Người ghi).
- M6: chỉ ghim được cột đầu (`stickyFirstColumn`), đặc tả muốn ghim STT + Mã giao dịch; pill «Loại giao dịch» là chữ thường.
- Bản in: in CẢ khung trang (`window.print()` — nợ đã biết UI-08-07-1), chưa có khuôn A4, dòng tiêu đề lặp mỗi trang, chữ ký.
- M9 ô Đối tác: nạp tối đa 1.000 đối tác rồi tìm trên máy khách — `ct-select-for-api` gửi `key`, `GetPartners` đọc `Keyword` (backlog).
