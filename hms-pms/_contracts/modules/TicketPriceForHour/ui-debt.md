---
module: TicketPriceForHour
trang_thai: dang-lam      # no | dang-lam | da-tra
ghi_ngay: 2026-11-28
tra_ngay:                 # điền khi da-tra
---
# Nợ UI/UX — TicketPriceForHour

> Dev chốt 2026-11-27 (prep-prompt mục DEV CHỐT 5): màn phức tạp HOÃN thiết kế UI/UX, sinh bản CƠ BẢN theo `ux/kinds`.

## Đã trả (2026-12-13, dev chốt trên bản mẫu)
Danh sách tiêu đề + hộp tiêu đề + hộp mốc (nợ: lưới con trong hộp, lưới cao cố định) đã thay bằng MỘT trang hai cột — `ui-design.md`.

## Còn lại trước khi đóng nợ
- Đã xem và chụp trên màn thật, đã chỉnh theo nhận xét của dev (#50…#54). Chờ dev xem lại và chốt cách báo lỗi ô giá (chỉ viền đỏ + câu ở chân thẻ) ⇒ `trang_thai: da-tra`, điền `tra_ngay`.

## Đã chấp nhận, không còn là nợ (dev chốt 2026-11-28 «theo đề xuất», phần còn hiệu lực)
- Cảnh báo giá bất thường liệt kê tối đa 15 dòng rồi «còn N chỗ lệch khác» (decisions #23, R-04-02-18).
