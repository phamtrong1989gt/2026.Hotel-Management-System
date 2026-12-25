# Nợ UI/UX — NightAudit đợt 2 (A-114; F-11-02 / 03 / 04)

> UI/UX HOÃN ở Bước 1b (`logs/gen-module.state.md`). Lượt `fe` (pt-dev, 2026-12-01) dựng đủ 7 màn của `screens.yaml` theo mục «Giao diện» đã duyệt, mượn khuôn lõi; các điểm dưới đây là chỗ CHƯA khớp hẳn hoặc CHƯA thấy bằng mắt — rà khi làm UI/UX.
> Chưa màn nào được mở trên trình duyệt (agent không build / không chạy dev server).

| # | Màn | Nợ | Hiện làm | Nguồn |
|---|---|---|---|---|
| UD-1 | NightAuditCloseBoard | Đã giải quyết 2026-12-12: hàng lọc Module · Mức · Xóa lọc nằm đầu thẻ cạnh tab «Vướng»; F-11-02 đã sửa theo (decisions #40) | `parts/night-audit-close-work.component.html` | F-11-02 M1 |
| UD-2 | Close / Reopen board, M2 | Màu pill: «Cảnh báo cần lý do» cam và «Cảnh báo cao» đỏ nhạt chưa có tông lõi (`.g-status--*` chỉ success · warn · error · info · primary) ⇒ dùng warn / error + icon khác (`edit_note`, `priority_high`) | `night-audit.util.ts → levelTone` | UI-11-02 thẻ Kết quả kiểm |
| UD-3 | NightAuditCloseConfirm | Đã giải quyết 2026-12-13 (decisions #47): hộp xác nhận ghi «n/N» khi còn cảnh báo chưa liệt kê | `apply()` + `warningRows` | F-11-02 M2 (3) |
| UD-4 | Close / Reopen board | Câu chờ «Đang chạy các kiểm (tối đa [CF-31] giây)…» viết chung «tối đa vài chục giây» — DTO xem trước không mang CF-31 | i18n `closeDay.running` | F-11-02 M1 «Trạng thái» |
| UD-5 | Trang gốc `night-audit` | Hết hiệu lực 2026-12-13 (decisions #43…#46): các màn con mở bằng hộp từ trang «Ngày hệ thống», trang không tự mở hộp | `night-audit.component.ts → pageActions` | decisions #10, #17 |
| UD-6 | NightAuditReopenConfirm | Hộp tự dựng (khuôn Shift M7/M9/M10) thay `confirmWithNote` của lõi — xem DEVIATION ở báo cáo lượt `fe` | `reopen/night-audit-reopen-confirm.component.*` | UI-11-03-2 |
| UD-7 | NightAuditReopenBoard | Hàng thông tin dựng bằng `<dl class="g-cluster">` (không `ct-info`) vì ô «Hạn mở lại» cần nhãn icon + chữ và chữ phụ cách bật | `reopen/night-audit-reopen.component.html` | F-11-03 M1 |
| UD-8 | Bảng Vướng | Nút «Xem đầy đủ» mở màn danh sách của module sở hữu (route của lối sửa, bỏ tham số) — chưa lọc theo mã kiểm; route chưa có màn (vd `folio/room-charge` của NA-06 `THIEU_TIEN_PHONG`) ⇒ KHÔNG gắn liên kết | `resolveFixLink`, `NIGHT_AUDIT_FIX_ROUTES` | F-11-02 M1 thẻ Vướng |
| UD-9 | NightAuditReopenBoard | Cột bảng Vướng theo `screens.yaml` (Mã vướng · Thông điệp · Module · Người thực hiện) — UI-11-03-7 ghi «không cột Người thực hiện, có Nhóm / Số vướng»; spec và tệp chức năng lệch nhau | `parts/night-audit-issue-table.component.ts` (mode `reopen`) | screens.yaml vs UI-11-03-7 |
| UD-10 | NightAuditCloseConfirm | Đã giải quyết 2026-12-24 (dev 2026-12-24 chốt review UX S5a, decisions #52): nút chính KHÔNG khoá theo ô lý do — bấm khi còn ô lỗi thì lõi tô đỏ mọi ô và nhảy tới ô đầu tiên; chỉ khoá khi đang gửi / bị chặn / chưa có kết quả | `canConfirm` + `revealErrors()` | F-11-02 M2 (6), R-11-02-54 |
| UD-11 | NightAuditLogList | Ô lọc Ngày tự vẽ ở `#findTpl` (ct-date-range ghi `fromDate` / `toDate` — `findDateRange` của lõi ghi `{key}From/To` không khớp BE) | `log/night-audit-log.component.html` | F-11-04 M1 |
| UD-12 | Bảng Vướng (lối sửa) | Đã giải quyết 2026-12-13 (decisions #47): lối sửa mở đúng màn, đúng tham số; có bài kiểm | module chủ |
| UD-13 | NightAuditScanBoard (đợt 3) | Không có tiến độ «Đã xong x trên n ngày» cập nhật định kỳ, không nút Dừng: lượt chạy ĐỒNG BỘ (decisions #31) — màn hiện vạch tiến trình, rời màn = huỷ (không lưu); «Chạy lại riêng ngày» chỉ ở ngày «Chưa rà soát xong» | `scan/night-audit-scan.component.ts` |
| UD-14 | NightAuditScanBoard | Xuất chỉ Excel (CSV của R-11-06-30 chưa có ở lõi — decisions #33); không hộp chọn định dạng | `scan/night-audit-scan.component.ts` `exportFile` |
| UD-15 | NightAuditScanBoard | Bảng tổng theo mã kiểm / người dựng bằng `<dl class="g-cluster">` (không bảng / biểu đồ); tổng theo ngày nằm ở thẻ «Ngày» | `scan/night-audit-scan.component.html` |
| UD-16 | NightAuditSetDateBoard | Ô Ngày mới không giới hạn lịch chọn (minDate / maxDate) — máy chủ trả câu điều kiện của N (R-11-05-5…7) và màn hiện dưới ô; ô luôn nhập được (R-11-05-30) | `set-date/night-audit-set-date.component.html` |
| UD-17 | NightAuditSetDateBoard / ScanBoard | Vào bằng nút trong trang «Ngày hệ thống» (không mục menu — decisions #29); hộp Rà soát, Nhật ký, xác nhận đóng ngày chưa chụp trên màn thật | `night-audit.component.ts` |
| UD-18 | NightAudit (cả cụm) | Đã giải quyết 2026-12-24 (dev 2026-12-24 chốt review UX, decisions #52): hộp Rà soát / Sửa ngày dùng lỗi theo ô của lõi (S5b), ba hộp xác nhận hỏi «Bỏ thay đổi chưa lưu?» khi đóng sau khi đã gõ (S10), con số trong câu viết kiểu Việt (S9), không mã NA-nn / «ms» trên màn (S1) | `scan/`, `set-date/`, `close/`, `reopen/` | UL26, form-dialog.md |
