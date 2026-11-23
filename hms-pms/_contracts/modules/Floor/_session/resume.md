# Resume — Floor

> Điểm vào để làm tiếp module **Floor** khi mất phiên. Chuẩn: `_bmad/custom/module-session-standard.md`. File này TỰ LÀM MỚI sau mỗi thay đổi (≤ ~40 dòng).

## ⚠️ Luật vibe (đọc TRƯỚC khi sửa bất cứ thứ gì)

- Vibe = **cùng chuẩn core FE + BE** như mã sinh; dùng lại lõi, cấm viết lại; lõi thiếu → ghi `backlog.md` + hỏi, **không tự vá lõi**.
- Sửa xong **đồng bộ spec** (`api.yaml` / `screens.yaml` / `model.yaml` / `flow.md` / `USAGE.md`) — hoặc `--hotfix` + ghi `drift.md` (hạn 3 ngày).
- **Postflight bắt buộc**: build + test · `/review` (BE) · `/fe-review` + `npm run check` + `tsc` + `ngc` (FE) · `screens-check` (spec) · security / log / perf theo loại. Ghi kết quả vào `history.md` cột `Kiểm` + `fp`.
- **KHÔNG** `git add / commit / push`. Dùng `/vibe` làm điểm vào.

## Mở phiên

1. Đọc [context.md](context.md) + 5 dòng đầu [history.md](history.md) + [drift.md](drift.md) (OPEN) + [decisions.md](decisions.md) (chờ chốt).
2. `node _bmad/tests/module-session-check.mjs --module Floor` — có sửa sau lần kiểm cuối không?
3. `git status --short | head -40` (chỉ quan sát).
4. Báo ≤ 10 dòng: trạng thái, drift, việc kế tiếp. **Chờ coder xác nhận trước khi sửa.**

## Trạng thái hiện tại

- Lần kiểm cuối: 2026-11-22 (GEN) · `fp` = `49b4bf772459dde8`
- Đã sinh: spec (PRD + module / model / api / screens.yaml, 14 action) · BE chưa (model + EF + `IFloorRepository` đã có từ chuỗi Zone #8) · FE chưa · test chưa
- Drift OPEN: 1
- Quyết định chờ coder chốt: 2 (xem [decisions.md](decisions.md))

## Việc kế tiếp

- Bước 3b: BE `FloorService` / `FloorController` + `IRoomRepository.CountByFloorAsync` + script SSO `sso-070` (`pt-agent-dev-backend`); sau đó review BE, `/fe-developer` cho `features/main/floor`.

## Không đụng

- Lõi `PTCore.*` (`src/Core/**`, `src/Services/**`), FE dùng chung `src/Core/FE/**`, phần mềm khác (`src/Apps/<Mã khác>/**`), module khác (kể cả ZoneController / spec Zone) — hỏi coder trước.

## Lệnh kiểm nhanh

```
dotnet test BE/Tests/App.Tests.PMS/App.Tests.PMS.csproj -c Release --filter "FullyQualifiedName~Modules.Floor"
# API PMS dev đang chạy giữ khoá DLL bản Debug (MSB3027) ⇒ luôn build / test bản Release; qua khoá: node scripts/tab-lock.mjs run --name build --repo <hms-pms> --owner Floor -- dotnet …
cd FE && npm run check && npx tsc -p tsconfig.app.json --noEmit && npx ngc -p tsconfig.app.json --noEmit
# screens-check: chạy từ thư mục LÕI (`_bmad/…` chỉ có ở lõi)
powershell -NoProfile -File _bmad/tests/screens-check.ps1 -Module {app_contracts}/modules/Floor
```
