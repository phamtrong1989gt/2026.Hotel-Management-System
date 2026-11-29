# Resume — PaymentMethod

> Điểm vào để làm tiếp module **PaymentMethod** khi mất phiên. Chuẩn: `_bmad/custom/module-session-standard.md`. File này TỰ LÀM MỚI sau mỗi thay đổi (≤ ~40 dòng).

## ⚠️ Luật vibe (đọc TRƯỚC khi sửa bất cứ thứ gì)

- Vibe = **cùng chuẩn core FE + BE** như mã sinh; dùng lại lõi, cấm viết lại; lõi thiếu → ghi `backlog.md` + hỏi, **không tự vá lõi**.
- Sửa xong **đồng bộ spec** (`api.yaml` / `screens.yaml` / `model.yaml` / `flow.md` / `USAGE.md`) — hoặc `--hotfix` + ghi `drift.md` (hạn 3 ngày).
- **Postflight bắt buộc**: build + test · `/review` (BE) · `/fe-review` + `npm run check` + `tsc` + `ngc` (FE) · `screens-check` (spec) · security / log / perf theo loại. Ghi kết quả vào `history.md` cột `Kiểm` + `fp`.
- **KHÔNG** `git add / commit / push`. Dùng `/vibe` làm điểm vào.

## Mở phiên

1. Đọc [context.md](context.md) + 5 dòng đầu [history.md](history.md) + [drift.md](drift.md) (OPEN) + [decisions.md](decisions.md) (chờ chốt).
2. `node _bmad/tests/module-session-check.mjs --module PaymentMethod` — có sửa sau lần kiểm cuối không?
3. `git status --short | head -40` (chỉ quan sát).
4. Báo ≤ 10 dòng: trạng thái, drift, việc kế tiếp. **Chờ coder xác nhận trước khi sửa.**

## Trạng thái hiện tại

- Lần kiểm cuối: 2026-11-27 (VIBE) · `fp` = `b79ba889754fc609`
- Đã sinh (2026-11-21): spec 6 tệp (PRD v1 + 4 yaml + prep-prompt) · BE 17 tệp (+6 điểm nối chung) · FE 8 tệp (+ route) · script SSO `sso-063` · test 1 lớp (bảng quyền R67) trong 115 test xanh; `review` (BE) 0 chặn, `fe-review` PASS-WITH-WARN 0 chặn; test hành vi chưa sinh (D-32); FE chưa ai xem trong trình duyệt
- 2026-11-27 `/vibe` A-97: THEO KHÁCH SẠN (spec PRD v2 + BE + FE + test) đã làm, CHƯA ghi history (điều phối ghi sau review độc lập) ⇒ `module-session-check` S5 đỏ là đúng cho tới lúc đó
- Drift OPEN: 0
- Quyết định chờ coder chốt: 1 (xem [decisions.md](decisions.md))

## Việc kế tiếp

- Điều phối: review độc lập lượt A-97 rồi ghi dòng history; script chuyển dữ liệu chung của đợt A-97 (kể cả sửa script seed 2026-11-22) — `backlog.md`.
- Dev: chạy tay `scripts/sql/2026-11-21_sso-063_payment-method.sql` (`@ConfirmDb`, `@DryRun` 1 → 0), tạo bảng `dbo.Payment` bản theo khách sạn (không dữ liệu khởi tạo), tự build FE và xem M1–M4 / M6 / Xuất / Nhập bằng mắt (8 quyết định lặp lại đã chốt theo mặc định, xem `decisions.md`) — xem `backlog.md`.

## Không đụng

- Lõi `PTCore.*` (`src/Core/**`, `src/Services/**`), FE dùng chung `src/Core/FE/**`, phần mềm khác (`src/Apps/<Mã khác>/**`), module khác — hỏi coder trước.

## Lệnh kiểm nhanh

```
dotnet test {app_tests}/{tests_project}.csproj -c Debug -nodeReuse:false --filter "FullyQualifiedName~PMS"
# {host_project}.exe đang chạy giữ khoá DLL (MSB3027/3021, 0 lỗi C#) ⇒ thay bằng (script do repo phần mềm giữ — `{app_root}` = `src/Apps/<Mã>`, đường dẫn LOGIC; thật = `scripts/gate-be.ps1` ở gốc repo phần mềm; hiện chỉ BDS có): powershell -NoProfile -ExecutionPolicy Bypass -File {app_root}/scripts/gate-be.ps1 -Filter "FullyQualifiedName~PMS"
cd {app_fe} && npm run check && npx tsc -p tsconfig.app.json --noEmit && npx ngc -p tsconfig.app.json --noEmit
# screens-check: chạy từ thư mục LÕI (`_bmad/…` chỉ có ở lõi); `{app_contracts}` = `src/Apps/<Mã>/_contracts` (đường dẫn LOGIC — công cụ tự dịch sang repo phần mềm)
powershell -NoProfile -File _bmad/tests/screens-check.ps1 -Module {app_contracts}/modules/PaymentMethod
```
