# Resume — EInvoiceLog

> Điểm vào để làm tiếp module **EInvoiceLog** khi mất phiên. Chuẩn: `_bmad/custom/module-session-standard.md`. File này TỰ LÀM MỚI sau mỗi thay đổi (≤ ~40 dòng).

## ⚠️ Luật vibe (đọc TRƯỚC khi sửa bất cứ thứ gì)

- Vibe = **cùng chuẩn core FE + BE** như mã sinh; dùng lại lõi, cấm viết lại; lõi thiếu → ghi `backlog.md` + hỏi, **không tự vá lõi**.
- Sửa xong **đồng bộ spec** (`api.yaml` / `screens.yaml` / `model.yaml` / `flow.md` / `USAGE.md`) — hoặc `--hotfix` + ghi `drift.md` (hạn 3 ngày).
- **Postflight bắt buộc**: build + test · `/review` (BE) · `/fe-review` + `npm run check` + `tsc` + `ngc` (FE) · `screens-check` (spec) · security / log / perf theo loại. Ghi kết quả vào `history.md` cột `Kiểm` + `fp`.
- **KHÔNG** `git add / commit / push`. Dùng `/vibe` làm điểm vào.

## Mở phiên

1. Đọc [context.md](context.md) + 5 dòng đầu [history.md](history.md) + [drift.md](drift.md) (OPEN) + [decisions.md](decisions.md) (chờ chốt).
2. `node _bmad/tests/module-session-check.mjs --module EInvoiceLog` — có sửa sau lần kiểm cuối không?
3. `git status --short | head -40` (chỉ quan sát).
4. Báo ≤ 10 dòng: trạng thái, drift, việc kế tiếp. **Chờ coder xác nhận trước khi sửa.**

## Trạng thái hiện tại

- Lần kiểm cuối: 2026-12-24 (VIBE) · `fp` = `458acd9bef549984`
- Đã sinh: spec 6 tệp · BE lượt 1 (controller + dịch vụ + NA-30 + VW-12 + GATE-07/09 phía hoá đơn + sso-119) · FE lượt 2 (3 tab + 3 hộp) · test: gate kiến trúc
- Drift OPEN: 1
- Quyết định chờ coder chốt: 3 (xem [decisions.md](decisions.md))

## Việc kế tiếp

- (2026-12-24, đợt sửa sau review độc lập, decisions #28; CHƯA ghi history — điều phối ghi một lần): R1 lỗi cặp ô mốc ký đổi sang `{ signedRange: { messageKey } }` (trước đó ô đỏ mà không có câu); test đi qua `firstFieldMessageError` của lõi (đột biến đã thử).
- (2026-12-24) Review UX độc lập cụm E (chỉ FE; decisions #27): chi tiết hoá đơn 4 nhóm xếp dọc không tab, bộ lọc «Hoá đơn cần xem lại» validator hai ô, chữ nhật ký tiếng Việt, tiêu đề không Id. CHƯA làm: cột «Mã đặt phòng» (S10c) — CẦN BE (xem backlog). Orchestrator còn phải ghi dòng history.
- Review BE + FE (pt-rev); điều phối ghi dòng history.

## Không đụng

- Lõi `PTCore.*` (`src/Core/**`, `src/Services/**`), FE dùng chung `src/Core/FE/**`, phần mềm khác (`src/Apps/<Mã khác>/**`), module khác — hỏi coder trước.

## Lệnh kiểm nhanh

```
dotnet test {app_tests}/{tests_project}.csproj -c Debug -nodeReuse:false --filter "FullyQualifiedName~PMS"
# {host_project}.exe đang chạy giữ khoá DLL (MSB3027/3021, 0 lỗi C#) ⇒ thay bằng (script do repo phần mềm giữ — `{app_root}` = `src/Apps/<Mã>`, đường dẫn LOGIC; thật = `scripts/gate-be.ps1` ở gốc repo phần mềm; hiện chỉ BDS có): powershell -NoProfile -ExecutionPolicy Bypass -File {app_root}/scripts/gate-be.ps1 -Filter "FullyQualifiedName~PMS"
cd {app_fe} && npm run check && npx tsc -p tsconfig.app.json --noEmit && npx ngc -p tsconfig.app.json --noEmit
# screens-check: chạy từ thư mục LÕI (`_bmad/…` chỉ có ở lõi); `{app_contracts}` = `src/Apps/<Mã>/_contracts` (đường dẫn LOGIC — công cụ tự dịch sang repo phần mềm)
powershell -NoProfile -File _bmad/tests/screens-check.ps1 -Module {app_contracts}/modules/EInvoiceLog
```
