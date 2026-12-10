---
description: "Quét an ninh HỘP-ĐEN phần mềm ĐANG CHẠY (live/động) bằng SecScan: nhận 1 domain/app, tự lấy thông số từ SecScan/.local, xác nhận ủy quyền, chạy full (TLS/header/cổng/OIDC/token-giả/gateway-bypass), trả report. Tách bạch /security-review (quét MÃ)."
argument-hint: "[<domain|app>] [--ports]   (bỏ trống = liệt kê phần mềm quét được)"
---

Đọc và thực thi đầy đủ hướng dẫn tại `_bmad/custom/prompts/security-live.prompt.md` với đối số bên dưới. Nhớ: CHỈ quét hệ thống được phép, GET-only, không brute, không tự đăng nhập, không in bí mật. Bỏ trống đối số ⇒ liệt kê phần mềm quét được rồi hỏi người dùng chốt.

$ARGUMENTS
