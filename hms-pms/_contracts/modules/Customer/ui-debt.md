# Nợ UI/UX — Customer đợt 2 (A-121; F-03-05 / F-03-07 / F-03-08)

> UI/UX HOÃN ở Bước 1b (`logs/gen-module.state.md`). Lượt `fe` (pt-dev, 2026-12-01) dựng M7 / M8 / M9 + M10 / M12 của `screens.yaml` theo mục «Giao diện» đã duyệt của ba tệp chức năng, mượn khuôn lõi
> (hộp tự dựng + `g-simple-table` như hộp lô housekeeping); các điểm dưới đây là chỗ CHƯA khớp hẳn hoặc CHƯA thấy bằng mắt — rà khi làm UI/UX. Chưa màn nào được mở trên trình duyệt (agent không build / không chạy dev server).

| # | Màn | Nợ | Hiện làm | Nguồn |
|---|---|---|---|---|
| UD-1 | M7 Ẩn danh hoá | Khối «Đơn của khách» (mã đặt phòng ≤ 200, cuộn) + liên kết «Xoá thông tin khách của bill» (MOD-08, mở chồng) CHƯA dựng: GATE-11 chưa có bên đăng ký MOD-06 / 08 (decisions #39) nên không có dữ liệu mã đặt phòng; vướng nào về cũng hiện ở bảng Mức · Mã · Thông điệp · Module | `anonymize/customer-anonymize.component.html` | UI-03-05-5 |
| UD-2 | M7 / M8 | Dải bước «1 Nhập lý do › 2 Xác nhận» là một dòng chữ nhỏ (không thanh bước của lõi) | `step1` / `step2` | UI-03-05-1/7 |
| UD-3 | M8 Lô | Câu xác nhận «Sẽ ẩn danh hoá X khách, chạy Y lô (mỗi lô tối đa CF-10)» rút còn «hệ thống tự chia lô» — DTO quét không mang CF-10 | i18n `batch.summary` | F-03-05 M3 trạng thái 2 |
| UD-4 | M8 Lô | «Danh sách cảnh báo gộp (số khách có cảnh báo theo loại)» chỉ còn TỔNG số khách có cảnh báo — DTO ứng viên chỉ có `WarningCount`, không có loại | `warnedCount` | F-03-05 M3 trạng thái 2 |
| UD-5 | M8 Lô | Thanh «đã xử lý X/Y» khi chạy KHÔNG có — lô chạy đồng bộ trong một yêu cầu (decisions #40) ⇒ chỉ «Đang xử lý…» | `batch.running` | F-03-05 M3 trạng thái 3 |
| UD-6 | M8 Lô | Chip lọc kết quả dựng bằng nhóm `g-button` (tonal = đang chọn), không phải `g-status-chips` của lõi (chip đó gắn lưới danh sách) | `customer-anonymize-batch.component.html` | UI-03-05-10 |
| UD-7 | M8 Lô | «Chọn tất cả c khách» chọn trên tập ĐÃ QUÉT ở trình duyệt (gửi danh sách Id, trần 5000) — không gửi «bộ lọc + số khách mong đợi» cho máy chủ dựng tập như UI-03-05-8 đề xuất | `selectAll()` | UI-03-05-8 |
| UD-8 | M9 Gộp | Ô «Hồ sơ còn lại» = ô gõ + bảng kết quả có nút «Chọn» thay ô chọn có tìm (`ct-select-for-api` gửi `key`, SearchPaged đọc `fullName` — xem GAPS lượt fe) | `merge/customer-merge.component.html` | UI-03-07-5 |
| UD-9 | M9 Gộp | «Giữ hồ sơ này» là một ô `choice` (Hồ sơ A / Hồ sơ B) DƯỚI bảng so sánh, không phải hàng cuối của bảng ba cột | `ct-field type="choice"` | UI-03-07-1/2 |
| UD-10 | M9 Gộp | Hàng khác nhau giữa hai hồ sơ chỉ tô màu chữ primary — chưa có kiểu nhấn của lõi cho «khác nhau» | `[class.g-text--primary]="row.differs"` | UI-03-07-1 |
| UD-11 | M10 | Vướng cảnh báo hiện dạng dòng chữ (thông điệp; mã + tên module ở tooltip từ 2026-12-24 — hết viên mã trên chữ chính), chưa có «mã đặt phòng Booked kèm ngày nhận» (MOD-06 chưa đăng ký) | `merge/customer-merge-confirm.component.html` | F-03-07 M2 (3) |
| UD-12 | M12 Sao chép | Dải đếm khối B / C bằng `g-status` cạnh nhau (không «pill có viền» riêng); «Đã có ở khách sạn đích» / «Không sao được» dùng tông mặc định (xám) | `copy/customer-copy.component.html` | F-03-08 M2 khối B |
| UD-13 | M12 Sao chép | «(tối đa CF-11)» chỉ hiện SAU lần «Xem trước» (CF-11 của đích chỉ có trong `CustomerCopyPreviewDTO.Limit`); quá trần ⇒ máy chủ báo «Chỉ chọn tối đa N khách mỗi lần» ở g-note lỗi | `copy.limit` | F-03-08 M2 khối A |
| UD-14 | M1 | Nút «Sao chép về khách sạn của tôi» luôn hiện (khoá + tooltip) khi có quyền Copy; «Ẩn danh hoá theo lô» màu danger ngoài menu ⋮ — rà số nút đầu trang (Thêm · Xuất · Nhập · Lô · Sao chép · Lịch sử) | `get pageActions()` | F-03-08 M1, F-03-05 M1 |
