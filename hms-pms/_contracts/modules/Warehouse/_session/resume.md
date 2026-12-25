# Resume — Warehouse

> Điểm vào để làm tiếp module **Warehouse** khi mất phiên. Chuẩn: `_bmad/custom/module-session-standard.md`. File này TỰ LÀM MỚI sau mỗi thay đổi (≤ ~40 dòng).

## ⚠️ Luật vibe (đọc TRƯỚC khi sửa bất cứ thứ gì)

- Vibe = **cùng chuẩn core FE + BE** như mã sinh; dùng lại lõi, cấm viết lại; lõi thiếu → ghi `backlog.md` + hỏi, **không tự vá lõi**.
- Sửa xong **đồng bộ spec** (`api.yaml` / `screens.yaml` / `model.yaml` / `flow.md` / `USAGE.md`) — hoặc `--hotfix` + ghi `drift.md` (hạn 3 ngày).
- **Postflight bắt buộc**: build + test · `/review` (BE) · `/fe-review` + `npm run check` + `tsc` + `ngc` (FE) · `screens-check` (spec) · security / log / perf theo loại. Ghi kết quả vào `history.md` cột `Kiểm` + `fp`.
- **KHÔNG** `git add / commit / push`. Dùng `/vibe` làm điểm vào.

## Mở phiên

1. Đọc [context.md](context.md) + 5 dòng đầu [history.md](history.md) + [drift.md](drift.md) (OPEN) + [decisions.md](decisions.md) (chờ chốt).
2. `node _bmad/tests/module-session-check.mjs --module Warehouse` — có sửa sau lần kiểm cuối không?
3. `git status --short | head -40` (chỉ quan sát).
4. Báo ≤ 10 dòng: trạng thái, drift, việc kế tiếp. **Chờ coder xác nhận trước khi sửa.**

## Trạng thái hiện tại

- Đã sinh đủ: spec (2026-11-22) · BE `WarehouseService` (.cs / .Read / .Batch / .Helpers) + controller 11 endpoint + 4 bảng chi-doc để đếm · FE `features/main/warehouse` (lưới + hộp Thêm / Sửa + M3 / M4 / M6) · test BE `Modules/Warehouse/` + FE `scripts/tests/warehouse-*`.
- Đã qua: A-140 (mốc ExpectedUpdatedDate, xoá Serializable, xoá lô ValidateInTransaction) và A-145 (2026-12-03, decisions #29): Sửa tắt kho Serializable + bế tắc ⇒ ConcurrentWrite; lô Ngừng đếm lại trong PerRow Serializable; 3 lô MapFailure + Next(ctx.Now); FE đổi khách sạn (lưới + hộp); bỏ quyền Detail.
- Lần kiểm cuối có history: 2026-12-02 (FIX) — dòng history của A-145 do điều phối ghi.
- Drift OPEN: 1
- Quyết định chờ coder chốt: 3 (xem [decisions.md](decisions.md))

## Việc kế tiếp

- Điều phối: chạy khối «Gỡ Detail thừa» cuối `scripts/sql/2026-11-22_sso-071_warehouse.sql` trên SSO dev; ghi history A-145; `npm run check` + `i18n:build` một lần cuối.
- Còn chưa kiểm: bế tắc / Serializable thật trên SQL Server (SQLite luôn Serializable — test đọc mức cô lập đã xin); giao diện đổi khách sạn bằng mắt.
- Review UX 2026-12-24 (dev chốt, cụm F): pill Sử dụng / Ngừng sử dụng, ngày tạo-sửa ẩn, «Lịch sử» nút thẳng, câu xoá nêu loại — decisions #32; chưa xem trên trình duyệt.

## Không đụng

- Lõi `PTCore.*` (`src/Core/**`, `src/Services/**`), FE dùng chung `src/Core/FE/**`, phần mềm khác (`src/Apps/<Mã khác>/**`), module khác — hỏi coder trước.

## Lệnh kiểm nhanh

```
dotnet test {app_tests}/{tests_project}.csproj -c Debug -nodeReuse:false --filter "FullyQualifiedName~PMS"
# {host_project}.exe đang chạy giữ khoá DLL (MSB3027/3021, 0 lỗi C#) ⇒ thay bằng (script do repo phần mềm giữ — `{app_root}` = `src/Apps/<Mã>`, đường dẫn LOGIC; thật = `scripts/gate-be.ps1` ở gốc repo phần mềm; hiện chỉ BDS có): powershell -NoProfile -ExecutionPolicy Bypass -File {app_root}/scripts/gate-be.ps1 -Filter "FullyQualifiedName~PMS"
cd {app_fe} && npm run check && npx tsc -p tsconfig.app.json --noEmit && npx ngc -p tsconfig.app.json --noEmit
# screens-check: chạy từ thư mục LÕI (`_bmad/…` chỉ có ở lõi); `{app_contracts}` = `src/Apps/<Mã>/_contracts` (đường dẫn LOGIC — công cụ tự dịch sang repo phần mềm)
powershell -NoProfile -File _bmad/tests/screens-check.ps1 -Module {app_contracts}/modules/Warehouse
```
