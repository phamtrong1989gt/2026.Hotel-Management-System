---
module: NotificationSetting
trang_thai: no            # no | dang-lam | da-tra
ghi_ngay: 2026-11-29
tra_ngay:                 # điền khi da-tra
---
# Nợ UI/UX — NotificationSetting

> Dev chốt 2026-11-29 (prep-prompt DEV CHỐT 4, A-101): thiết kế UI/UX của màn PHỨC TẠP được HOÃN, sinh bản CƠ BẢN theo `ux/kinds/settings-page` + control có sẵn, không CSS riêng. Tệp này là sổ nợ; chạy `/ui-design NotificationSetting --tra-no` khi trả.

## Màn còn nợ
| Màn | Loại khung FE | Số đo (ô · nhóm · ô phụ thuộc · lưới con · tab) | Tiêu chí chạm | Tệp FE |
|---|---|---|---|---|
| M1 — Trang «Tham số gửi thông báo» | `settings-page` một thẻ | 9 ô · 4 nhóm · ô phụ thuộc: kiểm chéo thử lại ba ô + chu kỳ quét, hai cảnh báo xác nhận | ≥ 5 ô và ≥ 2 nhóm | `FE/src/app/features/main/notification-setting/notification-setting.component.{ts,html}` (+ `notification-setting.util.ts`, `i18n/`) |

## Điểm bản cơ bản chưa đạt mục Giao diện (xử khi trả nợ)
- Hình dạng thật trên trình duyệt CHƯA kiểm (lưới bốn ô một hàng ở màn hẹp, ghi chú khoảng dưới ô, công tắc cạnh ô số, hộp xác nhận hai câu).
- Hộp xác nhận dùng hộp xác nhận chung của lõi; chưa chỉnh cỡ `dialog-md` và bố cục hai cảnh báo (M5).
- Ô số của trình duyệt trả giá trị trống cho chữ gõ dở (vd «1e») nên ô báo «không được để trống» thay vì «phải là số nguyên» (R-14-03-23).

## Trả nợ
1. `/ui-design NotificationSetting --tra-no` → viết `ui-design.md`; `trang_thai: dang-lam`.
2. Dev duyệt → áp bằng `/vibe`. GIỮ route / API / tên trường.
3. Sạch ⇒ `trang_thai: da-tra`, điền `tra_ngay`.
