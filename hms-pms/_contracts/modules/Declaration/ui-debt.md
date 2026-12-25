---
module: Declaration
trang_thai: dang-lam            # no | dang-lam | da-tra
ghi_ngay: 2026-12-01
tra_ngay:                 # điền khi da-tra
---
# Nợ UI/UX — Declaration

> DEV CHỐT 7 (prep-prompt, A-120): thiết kế UI/UX của màn PHỨC TẠP được HOÃN, sinh bản CƠ BẢN theo `ux/kinds` + control có sẵn của lõi, không CSS riêng. Tệp này là sổ nợ; chạy `/ui-design Declaration --tra-no` khi trả.

> 2026-12-13: bản thiết kế gộp màn (ui-design.md) đã áp vào màn thật; bảng dưới là số đo TRƯỚC khi gộp. Còn: dev xem màn thật rồi mới đặt `da-tra`.

## Màn còn nợ
| Màn | Loại khung FE | Số đo (ô · nhóm · ô phụ thuộc · lưới con · tab) | Tiêu chí chạm | Tệp FE |
|---|---|---|---|---|
| M1 — Danh sách khách cần khai báo | `list` + dải thẻ L6 + hàng chip + 2 nút lọc nhanh | 13 cột · 4 ô lọc cột · 3 thẻ · 6 tab | ≥ 2 nhóm điều khiển ngoài lưới, dải thẻ chưa kiểm khung | `FE/src/app/features/main/declaration/declaration.component.{ts,html}` |
| M2 — Hộp chi tiết hồ sơ | `detail-dialog` xl | 3 nhóm ct-info (25 dòng) · 1 lưới con phân trang | ≥ 12 trường + lưới con | `…/declaration/detail/` |
| M4 — Xuất file khai báo (2 lưới) | `list` + chọn dòng ×2 | 2 lưới (tab con) · 2 nút trang có số | hai lưới một màn chưa có khung | `…/declaration/export/` |
| M5 / M6 — Xác nhận xuất · Kết quả xuất | `confirm` md · `detail-dialog` lg | 2 g-note · ct-info · 2 bảng | tiến độ «lô k/tổng» chưa có | `…/declaration/export-confirm/`, `…/export-result/` |
| M7 / M8–M10 / M11 — Xác nhận & lỗi | `list` + 3 hộp `confirm` có ô văn bản + kết quả | 10 cột · 3 lệnh lô · ô tick chặn nút | hộp tự dựng (confirmWithNote thiếu ô tick) | `…/declaration/process*/` |
| M12 — Nhắc quá hạn | `list` + dải 4 thẻ bấm được + thẻ phòng chưa có hồ sơ | 9 cột · 4 thẻ | lưới thứ hai chưa có endpoint | `…/declaration/overdue/` |
| M16 — Danh sách khách lưu trú | «xuất sổ» (analytics-dashboard) + bản in | 6 ô lọc · 11 cột · bản in | bản in A4 chưa có tiền lệ | `…/declaration/guest-list/` **(2026-12-20: phần in đã thay bằng PDF DevExpress — D-CORE-205; không còn `window.print()`; còn nợ: logo trên mẫu.)** |

## Điểm bản cơ bản chưa đạt mục Giao diện (xử khi trả nợ)
- Hình dạng thật trên trình duyệt CHƯA kiểm (không chạy dev server — hook chặn): pill, dòng phụ của ô Họ tên, nút lọc nhanh `toggle`, dải thẻ.
- Dải thẻ quá hạn (M1, M12) vẽ bằng `g-button outlined` (không có ô số liệu `g-stat-tile`); tải lại giữ số cũ nhưng KHÔNG làm mờ khi đang tải — chỉ `aria-busy` (UI-07-01-5).
- Màn dùng `g-header` (tiêu đề) + hàng tab như mẫu `stock` — chưa đúng U21 «hàng tab thay tiêu đề trang» (UI-07-01-1 / UI-07-07-11).
- M4 «Hồ sơ đủ điều kiện xuất» / «Lô đã xuất» là HAI route (tab con) thay cho ô chuyển segmented trong một màn (UI-07-02-1).
- M4 «Tải file» trên dòng lô ẨN khi không tải được (RowAction không có `disabled` + tooltip lý do như UI-07-02 mô tả).
- M5 không có hộp chờ «Đang tạo lô k/tổng» (lệnh đồng bộ một yêu cầu — chỉ dòng «Đang tạo file…» + khoá nút).
- ~~M6 «Hồ sơ bị loại» hiện MÃ hồ sơ thay họ tên~~ — **ĐÃ TRẢ 2026-12-24** (review UX S1e): hiện họ tên lấy từ lưới (chỉ trong bộ nhớ — DEV CHỐT 4), Mã đặt phòng khi có, lý do bằng câu; bỏ cột mã hồ sơ. Còn: xuất «Tất cả» chưa có Mã đặt phòng cho hồ sơ ngoài trang đang hiện (cần BE trả tên / mã đặt phòng trong `DeclarationRowResultDTO` — backlog).
- M2 / lưới lô: «Người» hiện mã tài khoản (`#id`) — DTO không mang tên hiển thị (GAP BE).
- M3 không có bảng «Mã đặt phòng · Mã lỗi» của phòng-đơn lỗi (DTO chỉ có số `FailedRooms`).
- M7 Trạng thái là ô lọc cột (screens.yaml statusChips none), không phải hàng chip «Chờ xử lý» như hình phác F-07-03.
- M12 chỉ có SỐ «Phòng đang ở chưa có hồ sơ» + nút «Mở Làm mới dữ liệu» — thiếu lưới thứ hai (BE không có endpoint danh sách, UI-07-04-1).
- M12 Tình trạng hạn là ô lọc cột Thời gian (không hàng chip có số đếm như UI-07-04-5).
- M13–M15 tab con chưa có số đếm (UI-07-06-3 cần endpoint Count).
- M16 hàng lọc đã cân bố cục lưới 4 cột và bỏ nhóm nút «Một ngày / Khoảng ngày» (đợt UI/UX 4, 2026-12-09); nút Xuất / In khoá còn dùng `title` thay tooltip; bản in là khối dưới bảng + `window.print()` của cả trang — CHƯA có CSS in A4, dòng tiêu đề lặp mỗi trang, chân chữ ký đúng chỗ. **(2026-12-20: phần in đã thay bằng PDF DevExpress — D-CORE-205; không còn `window.print()`; còn nợ: logo trên mẫu.)**
- Cột hiện mặc định theo screens.yaml (13 cột ở M1) — vượt trần 8 của UI-07-01-4 (Quốc tịch, Ngày đi, Hạn chưa ẩn mặc định).

## Trả nợ
1. `/ui-design Declaration --tra-no` → viết `ui-design.md`; `trang_thai: dang-lam`.
2. Dev duyệt → áp bằng `/vibe`. GIỮ route / API / tên trường.
3. Sạch ⇒ `trang_thai: da-tra`, điền `tra_ngay`.
