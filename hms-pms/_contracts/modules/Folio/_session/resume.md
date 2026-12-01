# Resume — Folio

> Điểm vào để làm tiếp module **Folio** khi mất phiên. Chuẩn: `_bmad/custom/module-session-standard.md`. File này TỰ LÀM MỚI sau mỗi thay đổi (≤ ~40 dòng).

## ⚠️ Luật vibe (đọc TRƯỚC khi sửa bất cứ thứ gì)

- Vibe = **cùng chuẩn core FE + BE** như mã sinh; dùng lại lõi, cấm viết lại; lõi thiếu → ghi `backlog.md` + hỏi, **không tự vá lõi**.
- Sửa xong **đồng bộ spec** (`api.yaml` / `screens.yaml` / `model.yaml` / `flow.md`) — hoặc `--hotfix` + ghi `drift.md` (hạn 3 ngày).
- **Postflight bắt buộc**: build + test · `/review` (BE) · `/fe-review` + `npm run check` + `tsc` + `ngc` (FE) · `screens-check` (spec). Ghi kết quả vào `history.md` cột `Kiểm` + `fp`.
- **KHÔNG** `git add / commit / push`. Dùng `/vibe` làm điểm vào.

## Mở phiên

1. Đọc [context.md](context.md) + 5 dòng đầu [history.md](history.md) + [drift.md](drift.md) (OPEN) + [decisions.md](decisions.md) (chờ chốt).
2. `node _bmad/tests/module-session-check.mjs --module Folio` — có sửa sau lần kiểm cuối không?
3. `git status --short | head -40` (chỉ quan sát).
4. Báo ≤ 10 dòng: trạng thái, drift, việc kế tiếp. **Chờ coder xác nhận trước khi sửa.**

## Trạng thái hiện tại

- Lần kiểm cuối: 2026-12-01 (GEN) · `fp` = `499aafc00683302a`
- Đã sinh (2026-11-30, gen-module #31, lượt 1/2): spec 7 tệp + `_session` · BE (16 endpoint, 77 ca test) · script SSO sso-098 · FE CHƯA.
- Drift OPEN: 0
- Quyết định chờ coder chốt: 2 (xem [decisions.md](decisions.md))

## Việc kế tiếp

- Lượt FE (`pt-dev` phase `fe`, chỉ khi BE xanh) → review độc lập → điều phối chạy `2026-11-30_sso-098_folio.sql` (`@DryRun` 1 rồi 0) → đợt 2 (F-08-05, 07, 09 + M11, M12, M14).

## Không đụng

- Lõi `PTCore.*` (`src/Core/**`, `src/Services/**`), FE dùng chung, phần mềm khác, module khác (Shift #26, Reservation #28, Service #15 …) — hỏi coder trước.

## Lệnh kiểm nhanh

```
dotnet test BE/Tests/App.Tests.PMS -c Release --filter "FullyQualifiedName~Modules.Folio"
powershell -NoProfile -File _bmad/tests/screens-check.ps1 -Module {app_contracts}/modules/Folio
```
