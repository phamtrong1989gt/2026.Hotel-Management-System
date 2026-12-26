---
description: "Gen-module: sinh trọn một hoặc nhiều module từ prompt trong `_plan/prompts`: phỏng vấn → spec → BE → FE → review bắt buộc → đề xuất điểm kẹt cho `_bmad/_pending` (dev xác nhận mới tạo; không sửa tệp hệ thống). Dùng khi làm module mới; chỉ dừng khi cần người trả lời hoặc có FAIL."
argument-hint: "<số module 01–48 (theo _plan/prompts/README.md) | đường dẫn tệp prompt | nhiều module: '03 05 06'> [--co-test] [--khong-fe] [--tung-buoc] [--ui-ngay (dựng mẫu cho mọi màn phức tạp, kể cả màn kế hoạch ghi «Bản mẫu: không»)]"
---

Đọc và thực thi đầy đủ hướng dẫn tại `_bmad/custom/prompts/gen-module.prompt.md` — **MỖI lần gọi lệnh PHẢI dùng công cụ Read đọc lại tệp này** (KHÔNG dựa vào bản đã đọc trước đó trong phiên: tệp có thể đã đổi, vd luật nhiều module).

**Tham số** (`$ARGUMENTS`): MỘT số module (`03`) hoặc đường dẫn tệp prompt; **hoặc NHIỀU số module cách nhau bằng dấu cách (`10 13 14`) = chế độ NHIỀU MODULE TRONG MỘT TAB — HỢP LỆ**, đừng hiểu là «module 10 kèm tham số lạ»: làm theo mục «NHIỀU MODULE TRONG MỘT TAB» và Bước 0 của prompt (phỏng vấn từng module, mỗi module MỘT lần «chốt», rồi mỗi module MỘT chuỗi agent `pt-*` chạy song song). Số = module kế hoạch = tiền tố tệp `_plan/prompts/NN-*.md`. Cờ bắt đầu bằng `--`.

$ARGUMENTS
