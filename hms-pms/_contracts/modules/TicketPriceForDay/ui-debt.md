---
module: TicketPriceForDay
trang_thai: no            # no | dang-lam | da-tra
ghi_ngay: 2026-11-28
tra_ngay:                 # điền khi da-tra
---
# Nợ UI/UX — TicketPriceForDay

> Dev chốt 2026-11-27 (prep-prompt mục DEV CHỐT 5): màn phức tạp HOÃN thiết kế UI/UX, sinh bản CƠ BẢN theo `ux/kinds`.

## Màn còn nợ
| Màn | Loại khung FE | Số đo (ô · nhóm · ô phụ thuộc · lưới con · tab) | Tiêu chí chạm | Tệp FE đã sinh |
|---|---|---|---|---|
| M2 — Hộp sao chép giá | form-dialog `dialog-xl` | khoảng 10 ô · 3 nhóm · Hướng và Giá trị phụ thuộc Điều chỉnh · 1 bảng xem trước · 0 tab | ≥ 3 nhóm; ô phụ thuộc | `FE/src/app/features/main/ticket-price-for-day/copy/` |

## Dev đã chấp nhận (2026-11-28) — KHÔNG còn là nợ
- Lưới M1: cột loại phòng không dính trái, tiêu đề ngày một dòng, nền thứ Bảy / Chủ nhật chỉ phủ nội dung ô (bảng chỉ đọc của lõi; decisions #12).
- Hộp M2: đổi chữ hai lựa chọn «Ô đích đã có giá» và ẩn ba nhãn nhóm nút (decisions #8, #12).

## Còn nợ
- Thiết kế UI/UX tổng thể của hộp M2 (DEV CHỐT 5) chưa làm.

## Trả nợ
1. `/ui-design TicketPriceForDay --tra-no` → viết `ui-design.md`; `trang_thai: dang-lam`.
2. Dev duyệt → áp bằng `/vibe`. GIỮ route / API / tên trường.
3. Sạch ⇒ `trang_thai: da-tra`, điền `tra_ngay`.
