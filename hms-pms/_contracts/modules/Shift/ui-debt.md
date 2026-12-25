---
module: Shift
trang_thai: no            # no | dang-lam | da-tra
ghi_ngay: 2026-11-29
tra_ngay:                 # điền khi da-tra
---
# Nợ UI/UX — Shift

> Gen-module Bước 1b: dev chốt HOÃN UI/UX cho các màn phức tạp (A-104, DEV CHỐT 8). Bản hiện tại chỉ dùng `ux/kinds` + control có sẵn, KHÔNG CSS riêng.

## Màn còn nợ
| Màn | Vì sao nợ | Cần số đo |
|---|---|---|
| M1 / M4 / M5 «Ca của tôi» | trang một màn thay đổi nút theo trạng thái ca; bước đếm mù (nhập → Xem → Đóng) | số đo bố cục tab «Ca của tôi» |
| M13 Hộp đóng cưỡng bức (dialog-lg) | hai bước đếm mù trong một hộp, bảng số liệu ẩn / hiện | số đo hộp lg + bảng theo phương thức |
| M15 Báo cáo bàn giao ca (dialog-fullscreen) | sáu khối, bố cục in A4 dọc, không logo | mẫu in A4 **(2026-12-20: phần in đã thay bằng PDF DevExpress — D-CORE-205; không còn `window.print()`; còn nợ: logo trên mẫu.)** |
| M16 Hộp tham số kiểm soát ca (dialog-lg, 2 cột) | ba công tắc «Dùng …» + ô giá trị phụ thuộc | số đo form 2 cột |

## Điểm bản cơ bản chưa đạt mục Giao diện (xử khi trả nợ)
- Bố cục in A4 riêng (`@media print`) của M15 — bản cơ bản in bằng hộp in của trình duyệt. **(2026-12-20: phần in đã thay bằng PDF DevExpress — D-CORE-205; không còn `window.print()`; còn nợ: logo trên mẫu.)**
- Dải «Ghi sau lần đếm đầu» / «Huỷ sau lần đếm đầu» ở M15 dùng nhãn chữ thường, chưa có pill.
- Bảng «Khoản nộp két / chi tiền mặt» ở M4 (F-10-08) chưa có (#27).
- (dev 2026-12-24 chốt review UX, cụm D) M13 và M16 đã bỏ khoá nút chính theo form và vẽ ô ngay khi mở (S5c / S6, decisions #60); phần nợ số đo bố cục ở bảng trên vẫn còn.

## Trả nợ
Chạy `pt-ui` cho các màn trên khi có số đo, rồi đặt `trang_thai: da-tra`.
