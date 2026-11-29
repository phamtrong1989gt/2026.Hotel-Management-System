---
module: DeclarationSetting
trang_thai: no            # no | dang-lam | da-tra
ghi_ngay: 2026-11-28
tra_ngay:                 # điền khi da-tra
---
# Nợ UI/UX — DeclarationSetting

> Dev chốt 2026-11-28 (prep-prompt mục DEV CHỐT): thiết kế UI/UX của màn PHỨC TẠP được HOÃN, sinh bản CƠ BẢN theo `ux/kinds` + control có sẵn, không CSS riêng. Tệp này là sổ nợ; chạy `/ui-design DeclarationSetting --tra-no` khi trả.

## Màn còn nợ
| Màn | Loại khung FE | Số đo (ô · nhóm · ô phụ thuộc · lưới con · tab) | Tiêu chí chạm | Tệp FE |
|---|---|---|---|---|
| M1 — Trang «Hạn khai báo và thời hạn lưu» | `settings-page` hai thẻ | 7 ô · 3 nhóm · ô phụ thuộc: hai giờ hạn kiểm chéo, Lưu bật khi chưa có hàng · 3 ô số chỉ đọc | ≥ 5 ô và ≥ 2 nhóm | `FE/src/app/features/main/declaration-setting/declaration-setting.component.{ts,html}` (+ `declaration-setting.util.ts`, `i18n/`) |

## Điểm bản cơ bản chưa đạt mục Giao diện (xử khi trả nợ)
- Hình dạng thật trên trình duyệt CHƯA kiểm (pill xám «Đang dùng mặc định», lưới 3 cột, hậu tố đơn vị, ô khoá của người chỉ xem, tooltip nút Lưu).
- Dải ba ô số: tải lại giữ số cũ nhưng KHÔNG làm mờ khi đang tải (mẫu `list.md` L6 cần CSS riêng — hoãn); chỉ có `aria-busy`.
- Ô giờ `ct-time` gợi ý bước 30 phút (gõ tay giờ lẻ như 23:15): chưa thử trên trình duyệt (UI-07-05-4).
- Ghi chú dưới ô dài (câu tác động + mặc định) — chưa cân bố cục khi màn hẹp.
- Pill «Đang dùng mặc định» đứng riêng một dòng dưới dải ghi chú (không cùng hàng như hình phác).
- Trang đứng riêng; chưa vào hàng tab chung của module (UI-07-01-1).

## Trả nợ
1. `/ui-design DeclarationSetting --tra-no` → viết `ui-design.md`; `trang_thai: dang-lam`.
2. Dev duyệt → áp bằng `/vibe`. GIỮ route / API / tên trường.
3. Sạch ⇒ `trang_thai: da-tra`, điền `tra_ngay`.
