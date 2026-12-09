# Nợ UI/UX — Complaint (#41, lượt FE)

DEV CHỐT 9 (A-116): màn phức tạp ⇒ HOÃN UI/UX; dựng bằng `ux/kinds` + control có sẵn của lõi, KHÔNG SCSS riêng; luật bố cục lõi 7.2 (toolbar chip do màn vẽ — PMS chưa bật `provideAdaptiveToolbar`). Nợ:

| Mã | Màn | Nợ |
|---|---|---|
| UI-13-01-1 | M1 ô chọn đơn | `ct-select-for-api` gửi `key` và đọc DANH SÁCH; `SearchReservations` nhận `Keyword` và trả `{ items, hasMore }` ⇒ dựng ô «Tìm đơn» (≥ 2 ký tự, debounce 300 ms) + ô chọn «Đơn» riêng; một ô gợi ý có tìm từ xa đúng mẫu UI-13-01-1 chờ lõi |
| UI-13-04-4 | M15 lọc Người phụ trách | ô lọc cột ẩn dùng `select` với danh sách cố định «Chưa phân công» · «Tôi» + 20 người dùng đầu của lõi (`SearchAssignees` rỗng); `findSelectApi` không có mục cố định nên chưa tìm từ xa được người thứ 21 trở đi |
| UI-13-04-2 | M15 ba thẻ đếm | `g-stat-tile` bấm được dựng bằng `div role="button"` (lõi chưa có thẻ số bấm được) |
| UI-13-02-5 / UI-13-03 M5 | M6 / M13 lưới chọn giao dịch | bảng `g-table` tự dựng trong hộp, cột chọn là nút biểu tượng radio (template `list-in-dialog` / `child-grid` chưa kiểm) |
| UI-13-02 M5 | M7 xác nhận gắn | `ConfirmationDialogComponent` chỉ có `message` ⇒ «Khiếu nại · Giao dịch · Số tiền» là MỘT dòng chữ, chưa phải khung `ct-info table bordered` |
| UI-13-03 M1 | M9 đầu hộp | pill Trạng thái / Mức độ đặt ở đầu THÂN (tiêu đề `g-dialog-header` chỉ nhận chuỗi); dòng `g-audit-line` hiện giờ dạng `yyyy-MM-dd HH:mm` thô |
| UI-13-03-2 | M9 nút | nút nghiệp vụ ở `g-dialog-header [actions]` (tối đa 5 cùng lúc + Lịch sử); nút khối Đền bù / Hoàn tiền là `g-button` cỡ sm trong tiêu đề nhóm (UI-13-02-2, UI-13-03-6) |
| UI-13-02-6 / UI-13-03-7 | M8 / M14 gỡ gắn | `confirmWithNote` của lõi, nhãn ô ghi đè «Lý do gỡ gắn (bắt buộc)», nút phụ «Đóng» (lõi đã cho ghi đè `noteLabel` / `cancelLabel`) — không còn lệch chữ SRS |

## Lượt FE (2026-12-01) — đã dựng

| Màn (screens.yaml) | Tệp |
|---|---|
| M15 ComplaintList | `features/main/complaint/complaint.component` |
| M1 ComplaintForm + M2 ComplaintDuplicateConfirm | `edit/complaint-edit.component` (M2 = hộp xác nhận lõi, «Vẫn ghi» cùng RequestId) |
| M9 ComplaintDetail (+ M3 khối Đền bù, khối Hoàn tiền; Bắt đầu xử lý; M8 / M14 gỡ gắn) | `detail/complaint-detail.component` |
| M10 ComplaintAssignForm | `assign/complaint-assign-form.component` |
| M11 ComplaintResolveForm + M12 ComplaintReopenForm | `close/complaint-close-form.component` (chế độ `resolve` / `reopen`) |
| M4 ComplaintCompensateForm + M5 ComplaintCompensateConfirm | `compensate/complaint-compensate-form.component` |
| M6 + M7 ComplaintLinkCompensation*, M13 ComplaintLinkRefundForm | `link/complaint-link-form.component` (chế độ `compensation` / `refund`) |
