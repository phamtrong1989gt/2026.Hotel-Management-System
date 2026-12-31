# Resume — ChannelOrder

> Điểm vào để làm tiếp module **ChannelOrder** khi mất phiên. Chuẩn: `_bmad/custom/module-session-standard.md`.

## Luật vibe (đọc TRƯỚC khi sửa)

- Cùng chuẩn core FE + BE như mã sinh; lõi thiếu thì ghi `backlog.md` + hỏi, không tự vá lõi.
- KHÔNG gọi Hotel Link thật (kể cả trong test); không chạy SQL.

## Mở phiên

1. Đọc [context.md](context.md), [drift.md](drift.md), [decisions.md](decisions.md), [backlog.md](backlog.md).
2. `node _bmad/tests/module-session-check.mjs --module ChannelOrder`.

## Đang ở đâu (2026-12-30)

- 2026-12-30: spec + BE + FE xong (gen-module, D-79), đã soát mã và soát ý định, đã chạy trọn luồng với Hotel Link GIẢ (`node scripts/e2e/e2e.mjs --story channel --dll <bản dựng>`). CHƯA gọi Hotel Link thật.

## Việc kế tiếp

- Thử với Hotel Link thật khi có tài khoản: xem [drift.md](drift.md) #1; việc nhỏ ở [backlog.md](backlog.md).
