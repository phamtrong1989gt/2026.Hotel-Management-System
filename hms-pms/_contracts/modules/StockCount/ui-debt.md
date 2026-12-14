---
module: StockCount
trang_thai: dang-lam            # no | dang-lam | da-tra
ghi_ngay: 2026-12-01
tra_ngay:                 # điền khi da-tra
---
# Nợ UI/UX — StockCount

> Gen-module 2026-12-01 (state Bước 1b «UI/UX HOÃN»): 6 màn + 5 hộp sinh bản CƠ BẢN theo `ux/kinds/{list,form-dialog,master-detail-dialog,detail-dialog,confirm}` + control có sẵn của lõi, KHÔNG CSS riêng. Tệp này là sổ nợ; chạy `/ui-design StockCount --tra-no` để trả.

## Màn còn nợ
| Màn | Loại khung FE | Số đo (ô · nhóm · ô phụ thuộc · lưới con · tab) | Tiêu chí chạm | Tệp FE |
|---|---|---|---|---|
| M3 Phiếu kiểm kê | master-detail-dialog 3xl | 2 ô nhập / dòng × tới 100 dòng · 1 lưới con · 0 tab | lưới có ô nhập (GAP khung) | `features/main/stock-count/form/` |
| M5 Màn phiếu để duyệt | detail-dialog fullscreen | 0 ô · 1 lưới con · bố cục hai cột | bố cục fullscreen hai cột | `features/main/stock-count/review-detail/` |
| M4 Danh sách phiếu để duyệt | list | 11 cột · chip · dải ngưỡng | tiêu đề trang dùng chung `stock-count.title` với M1 | `features/main/stock-count/review/` |

## Mục nợ
| Mã | Mô tả | Cách tạm | Hướng trả |
|---|---|---|---|
| UI-39-1 | GAP G3 / UI-12-04-2: `child-grid` của khung chưa có ô nhập số tại chỗ | Bảng `g-table` + `ct-money` / `ct-textbox` theo dòng (như hộp bán sản phẩm của Folio), phân trang `mat-paginator` riêng; ô tiền báo lỗi `moneyInput` thì khoá Lưu nháp / Ghi phiếu / đổi trang | Khung thêm biến thể «lưới có ô nhập» (`child-grid` editable) rồi chuyển M3 sang |
| UI-39-2 | M4 (xác nhận Ghi phiếu) không dự báo «ghi ngay / chuyển Chờ duyệt» theo dòng vì đếm mù (DEV CHỐT 1 thắng UI-12-04-4) | Câu hậu quả chung + số dòng cần ghi | Giữ (đúng DEV CHỐT 1) |
| UI-39-3 | M5 Xác nhận tồn mới dùng hộp xác nhận của lõi: bảng dòng Tồn đã đổi hiện dạng dòng chữ, không phải bảng nhỏ | Mỗi dòng một câu «sản phẩm: tồn lúc bắt đầu đếm · tồn lúc ghi · số đếm · lệch mới» | Hộp riêng với `g-simple-table` |
| UI-39-4 | Lọc ở tiêu đề cột của lưới dòng (Sản phẩm chữ, Kết quả chọn) đặt trong `<th>` tự dựng, không qua `g-cell-find` | `ct-textbox` / `ct-select-for-storage` có nhãn | Khi có lưới con có ô nhập của khung |
| UI-39-5 | M1 và M4 cùng tiêu đề trang «Kiểm kê» (cùng `modulePrefix`) | Nút «Duyệt phiếu» / «Danh sách phiếu» chuyển qua lại | Đặt tiêu đề riêng cho M4 |
| UI-39-6 | Nút «Duyệt» / «Từ chối» khoá ở đầu hộp M5 dùng `tooltip` để báo lý do; câu hướng dẫn đầy đủ ở `g-note` cột trái (UI-12-06-7) | — | Kiểm trên trình duyệt |
