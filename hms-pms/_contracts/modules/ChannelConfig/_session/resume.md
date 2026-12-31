# Resume — ChannelConfig

> Điểm vào để làm tiếp module **ChannelConfig** khi mất phiên. Chuẩn: `_bmad/custom/module-session-standard.md`.

## Luật vibe (đọc TRƯỚC khi sửa)

- Cùng chuẩn core FE + BE như mã sinh; lõi thiếu thì ghi `backlog.md` + hỏi, không tự vá lõi.
- Sửa xong đồng bộ spec. KHÔNG commit / push khi chưa được yêu cầu.
- KHÔNG gọi Hotel Link thật (kể cả trong test); không chạy SQL.

## Mở phiên

1. Đọc [context.md](context.md), [history.md](history.md), [drift.md](drift.md), [decisions.md](decisions.md).
2. `node _bmad/tests/module-session-check.mjs --module ChannelConfig`.

## Trạng thái hiện tại

- 2026-12-30: spec + BE + FE xong (gen-module, D-79), đã soát mã và soát ý định, đã chạy trọn luồng với Hotel Link GIẢ (`node scripts/e2e/e2e.mjs --story channel --dll <bản dựng>`). CHƯA gọi Hotel Link thật.

## Việc kế tiếp

- Thử với Hotel Link thật khi có tài khoản: xem [drift.md](drift.md) #1; việc nhỏ ở [backlog.md](backlog.md).

## Không đụng

- Lõi `PTCore.*`, `platform`, module khác.
