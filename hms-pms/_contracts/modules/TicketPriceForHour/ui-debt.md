---
module: TicketPriceForHour
trang_thai: no            # no | dang-lam | da-tra
ghi_ngay: 2026-11-28
tra_ngay:                 # điền khi da-tra
---
# Nợ UI/UX — TicketPriceForHour

> Dev chốt 2026-11-27 (prep-prompt mục DEV CHỐT 5): màn phức tạp HOÃN thiết kế UI/UX, sinh bản CƠ BẢN theo `ux/kinds`.

## Màn còn nợ
| Màn | Loại khung FE | Số đo (ô · nhóm · ô phụ thuộc · lưới con · tab) | Tiêu chí chạm | Tệp FE đã sinh |
|---|---|---|---|---|
| M2 — Hộp tiêu đề giá giờ | master-detail-dialog `dialog-xl` | 4 ô · 1 nhóm · 0 phụ thuộc · 1 lưới con · 0 tab | lưới con | `FE/src/app/features/main/ticket-price-for-hour/{edit,item}/` |

## Điểm bản cơ bản chưa đạt
- Lưới mốc trong hộp cao cố định (như module phụ phí) — fe-layout-lint UL2, decisions #35.

## Đã chấp nhận, không còn là nợ (dev chốt 2026-11-28 «theo đề xuất»)
- M1 không có «Xoá» ở menu dòng (xoá trong hộp sửa; decisions #17).
- Hộp xác nhận xoá (đơn và hàng loạt) dùng của lõi (decisions #18, #24).
- M5 liệt kê tối đa 15 dòng rồi «còn N chỗ lệch khác» (decisions #23, R-04-02-18).
- M8: ô số giờ chuyển giá ngày là ô chữ có kiểm (decisions #25).

## Trả nợ
1. `/ui-design TicketPriceForHour --tra-no` → viết `ui-design.md`; `trang_thai: dang-lam`.
2. Dev duyệt → áp bằng `/vibe`. GIỮ route / API / tên trường.
3. Sạch ⇒ `trang_thai: da-tra`, điền `tra_ngay`.
