---
module: NotificationTemplate
trang_thai: no            # no | dang-lam | da-tra
ghi_ngay: 2026-11-29
tra_ngay:                 # điền khi da-tra
---
# Nợ UI/UX — NotificationTemplate

> `/gen-module` Bước 1b HOÃN thiết kế UI/UX (dev chốt 2026-11-29, prep-prompt DEV CHỐT 7). Module đã sinh bản CƠ BẢN theo `ux/kinds` + control có sẵn, không CSS riêng. Tệp này là sổ nợ; `/ui-design --no` liệt kê mọi nợ.

## Màn còn nợ
| Màn | Loại khung FE | Số đo (ô · nhóm · ô phụ thuộc · lưới con · tab) | Tiêu chí chạm | Tệp FE đã sinh |
|---|---|---|---|---|
| M2 — Thêm / sửa mẫu | form-dialog `dialog-lg` | 7 ô · 3 nhóm · ô phụ thuộc (Kênh theo Loại, Tiêu đề theo Kênh, biến theo Loại + Kênh) · 0 lưới con · 0 tab | ô phụ thuộc | `FE/src/app/features/main/notification-template/edit/` |

## Gợi ý sớm (điểm bản cơ bản chưa đạt mục Giao diện của F-14-01)
- Ô «Loại thông báo» chưa có đầu nhóm, chỉ nối « · Nhóm» sau tên (control chọn của lõi chưa có).
- Mã loại đứng sau tên trên lưới thay vì dòng nhỏ bên dưới; sắp cột Loại theo mã lưu nên thứ tự không theo tên hiển thị.
- ~~Ô lọc cột Trạng thái dùng kiểu `status` của lõi nên hiện «Sử dụng / Không sử dụng», chưa phải «Hoạt động / Ngừng hoạt động» (nhãn riêng: đã báo `_pending`), không chọn nhiều.~~ **ĐÃ TRẢ 2026-12-24** (dev chốt review UX D13: từ chung «Sử dụng / Ngừng sử dụng»; nhãn ô lọc đặt qua `trueLabel` / `falseLabel` = `base.pill.inUse` / `base.pill.notInUse`); phần «không chọn nhiều» còn nguyên.
- Nút «Xem trước» nằm ở khe trái chân hộp, khác hình phác.
- Chèn biến tại vị trí con trỏ tự làm bằng nút + vị trí chọn của ô nhập: cần xem trên trình duyệt.
- Chưa mở màn nào trên trình duyệt.

## Trả nợ
1. `/ui-design NotificationTemplate --tra-no` → viết `ui-design.md`; `trang_thai: dang-lam`.
2. Dev duyệt → áp bằng `/vibe`. GIỮ route / API / tên trường.
3. Sạch ⇒ `trang_thai: da-tra`, điền `tra_ngay`, thêm dòng `D-xx` ở `MODULES.md`.
