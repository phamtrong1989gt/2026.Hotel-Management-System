# Resume — GuestClass

> Điểm vào để làm tiếp module **GuestClass** khi mất phiên. Chuẩn: `_bmad/custom/module-session-standard.md`. File này TỰ LÀM MỚI sau mỗi thay đổi (≤ ~40 dòng).

## ⚠️ Luật vibe (đọc TRƯỚC khi sửa bất cứ thứ gì)

- Vibe = **cùng chuẩn core FE + BE** như mã sinh; dùng lại lõi, cấm viết lại; lõi thiếu → ghi `backlog.md` + hỏi, **không tự vá lõi**.
- Sửa xong **đồng bộ spec** (`api.yaml` / `screens.yaml` / `model.yaml` / `flow.md` / `USAGE.md`) — hoặc `--hotfix` + ghi `drift.md` (hạn 3 ngày).
- **Postflight bắt buộc**: build + test · `/review` (BE) · `/fe-review` + `npm run check` + `tsc` + `ngc` (FE) · `screens-check` (spec) · security / log / perf theo loại. Ghi kết quả vào `history.md` cột `Kiểm` + `fp`.
- **KHÔNG** `git add / commit / push`. Dùng `/vibe` làm điểm vào.

## Mở phiên

1. Đọc [context.md](context.md) + 5 dòng đầu [history.md](history.md) + [drift.md](drift.md) (OPEN) + [decisions.md](decisions.md) (chờ chốt).
2. `node _bmad/tests/module-session-check.mjs --module GuestClass` — có sửa sau lần kiểm cuối không?
3. `git status --short | head -40` (chỉ quan sát).
4. Báo ≤ 10 dòng: trạng thái, drift, việc kế tiếp. **Chờ coder xác nhận trước khi sửa.**

## Trạng thái hiện tại

- Lần kiểm cuối: 2026-11-21 (GEN) · `fp` = `5bd106475ce96daf`
- Đã sinh: spec (PRD v1 + module / model / api / screens.yaml) + BE (`App.Modules.PMS`: GuestClass đủ lớp + Customer chỉ model / repo) + script SSO `sso-058` + FE (`features/main/guest-class`, 2026-11-21); test chưa sinh; `/review` (BE) và `/fe-review` chưa chạy; coder chưa dựng / xem FE bằng mắt
- Drift OPEN: 0
- Quyết định chờ coder chốt: 7 (xem [decisions.md](decisions.md))

## Việc kế tiếp

- Chạy `/review` (BE) cho lượt sinh; dev chạy tay `scripts/sql/2026-11-21_sso-058_guest-class.sql` (đặt `@ConfirmDb`, `@DryRun` 1 → 0) và tạo bảng `dbo.GuestClass` + `dbo.Customer`; chốt 7 điểm nghiệp vụ ở `decisions.md` (#5…#8, #17, #20, #25); chạy `/fe-review Module: GuestClass`, tự dựng FE và xem bằng mắt hộp M2 / M3 / M4 + hàng chip + cỡ trang 50 (agent không dựng được); rồi viết test + gate kiến trúc cho PMS (D-32 / S11). Backlog chi tiết: [backlog.md](backlog.md).

## Không đụng

- Lõi `PTCore.*` (`src/Core/**`, `src/Services/**`), FE dùng chung `src/Core/FE/**`, phần mềm khác (`src/Apps/<Mã khác>/**`), module khác — hỏi coder trước.

## Lệnh kiểm nhanh

```
dotnet test {app_tests}/{tests_project}.csproj -c Debug -nodeReuse:false --filter "FullyQualifiedName~PMS"
# {host_project}.exe đang chạy giữ khoá DLL (MSB3027/3021, 0 lỗi C#) ⇒ thay bằng (script do repo phần mềm giữ — `{app_root}` = `src/Apps/<Mã>`, đường dẫn LOGIC; thật = `scripts/gate-be.ps1` ở gốc repo phần mềm; hiện chỉ BDS có): powershell -NoProfile -ExecutionPolicy Bypass -File {app_root}/scripts/gate-be.ps1 -Filter "FullyQualifiedName~PMS"
cd {app_fe} && npm run check && npx tsc -p tsconfig.app.json --noEmit && npx ngc -p tsconfig.app.json --noEmit
# screens-check: chạy từ thư mục LÕI (`_bmad/…` chỉ có ở lõi); `{app_contracts}` = `src/Apps/<Mã>/_contracts` (đường dẫn LOGIC — công cụ tự dịch sang repo phần mềm)
powershell -NoProfile -File _bmad/tests/screens-check.ps1 -Module {app_contracts}/modules/GuestClass
```
