---
module: NotificationRule
trang_thai: no            # no | dang-lam | da-tra
ghi_ngay: 2026-11-29
tra_ngay:                 # điền khi da-tra
---
# Nợ UI/UX — NotificationRule

> `/gen-module` Bước 1b HOÃN thiết kế UI/UX (dev chốt 2026-11-29, prep-prompt DEV CHỐT 7, A-102). Module đã sinh bản CƠ BẢN theo `ux/kinds` + control có sẵn, không CSS riêng. Tệp này là sổ nợ; `/ui-design --no` liệt kê mọi nợ.

## Màn còn nợ
| Màn | Loại khung FE | Số đo (ô · nhóm · ô phụ thuộc · lưới con · tab) | Tiêu chí chạm | Tệp FE đã sinh |
|---|---|---|---|---|
| M2 — Thêm / sửa quy tắc | form-dialog `dialog-lg` | 6 ô · 3 nhóm · ô phụ thuộc (Kênh theo Loại, Số nhắc / Giờ gửi khoá + điền sẵn theo Loại, Mẫu theo Loại + Kênh) · 0 lưới con · 0 tab | ô phụ thuộc | `FE/src/app/features/main/notification-rule/edit/` |

## Gợi ý sớm (điểm bản cơ bản chưa đạt mục Giao diện của F-14-02)
- Ô «Loại thông báo» chưa có đầu nhóm, chỉ nối « · Nhóm» sau tên (control chọn của lõi chưa có).
- Ô «Mẫu» là ô chọn thường nạp bằng tay từ `TemplateOptions` (chưa có `select-api` phụ thuộc hai ô); nhãn «ngừng hoạt động» nối vào chữ dòng.
- Giờ gửi dùng ô giờ của lõi bước 30 phút; giờ lẻ (08:15) chưa chọn được từ danh sách, phải gõ.
- Mã loại đứng sau tên ở lưới (nhãn nhỏ), sắp cột Loại theo mã lưu nên thứ tự không theo tên hiển thị.
- ~~Ô lọc cột Trạng thái dùng kiểu `status` của lõi nên hiện «Sử dụng / Không sử dụng», chưa phải «Hoạt động / Ngừng hoạt động».~~ **ĐÃ TRẢ 2026-12-24** (dev chốt review UX D13: từ chung «Sử dụng / Ngừng sử dụng»; ô lọc dùng `find: { type: status, trueLabel: base.pill.inUse, falseLabel: base.pill.notInUse }` của lõi).
- Cột Giờ gửi hiện bằng cột chữ phụ (`sendAtText`) vì gate UI-07 chưa nhận `cellTime()`.
- R-14-02-6 «khoá nút Lưu» khi chưa có mẫu phù hợp: bản cơ bản KHÔNG khoá nút mà chặn trong `saveApi` (ô Mẫu bắt buộc nên form không hợp lệ + hiện câu «Chưa có mẫu hoạt động phù hợp…» dưới ô); khoá thật nút Lưu để bản thiết kế UI/UX làm.
- Chưa mở màn nào trên trình duyệt.

## Trả nợ
1. `/ui-design NotificationRule --tra-no` → viết `ui-design.md`; `trang_thai: dang-lam`.
2. Dev duyệt → áp bằng `/vibe`. GIỮ route / API / tên trường.
3. Sạch ⇒ `trang_thai: da-tra`, điền `tra_ngay`, thêm dòng `D-xx` ở `MODULES.md`.
