---
description: "Gen-module: MỘT lệnh cho cả chuỗi — đọc prompt module trong {app_contracts}/_plan/prompts → /sql-interview (hỏi dev) → khi dev nói 'ok/chốt' thì TỰ chạy tiếp /spec-prep → /scaffold (bỏ /test theo D-32) → /fe-developer → /review (BE) + /fe-review (FE) BẮT BUỘC chạy thật ngay sau khi sinh, sửa lỗi ❌ → cập nhật MODULES.md → ghi mọi điểm kẹt của khung (AI không hiểu / không có control FE / gate báo sai) thành prompt vào _bmad/_pending/ (KHÔNG sửa tệp hệ thống _bmad). Chỉ dừng khi cần người trả lời hoặc có FAIL."
argument-hint: "<số module 01–48 (theo _plan/prompts/README.md) | đường dẫn tệp prompt | nhiều module: '03 05 06'> [--co-test] [--khong-fe] [--tung-buoc] [--ui-ngay]"
---

Đọc và thực thi đầy đủ hướng dẫn tại `_bmad/custom/prompts/gen-module.prompt.md` — **MỖI lần gọi lệnh PHẢI dùng công cụ Read đọc lại tệp này** (KHÔNG dựa vào bản đã đọc trước đó trong phiên: tệp có thể đã đổi, vd luật nhiều module).

**Tham số** (`$ARGUMENTS`): MỘT số module (`03`) hoặc đường dẫn tệp prompt; **hoặc NHIỀU số module cách nhau bằng dấu cách (`10 13 14`) = chế độ NHIỀU MODULE TRONG MỘT TAB — HỢP LỆ**, đừng hiểu là «module 10 kèm tham số lạ»: làm theo mục «NHIỀU MODULE TRONG MỘT TAB» và Bước 0 của prompt (phỏng vấn từng module, mỗi module MỘT lần «chốt», rồi mỗi module MỘT chuỗi agent `pt-*` chạy song song). Số = module kế hoạch = tiền tố tệp `_plan/prompts/NN-*.md`. Cờ bắt đầu bằng `--`.

$ARGUMENTS
