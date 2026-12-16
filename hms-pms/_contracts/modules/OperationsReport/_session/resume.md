# Resume — OperationsReport

> Điểm vào để làm tiếp module **OperationsReport** khi mất phiên. Chuẩn: `_bmad/custom/module-session-standard.md`. File này TỰ LÀM MỚI sau mỗi thay đổi (≤ ~40 dòng).

## ⚠️ Luật vibe (đọc TRƯỚC khi sửa bất cứ thứ gì)

- Vibe = **cùng chuẩn core FE + BE** như mã sinh; dùng lại lõi, cấm viết lại; lõi thiếu → ghi `backlog.md` + hỏi, **không tự vá lõi**.
- Sửa xong **đồng bộ spec** (`api.yaml` / `screens.yaml` / `model.yaml` / `flow.md` / `USAGE.md`) — hoặc `--hotfix` + ghi `drift.md` (hạn 3 ngày).
- **Postflight bắt buộc**: build + test · `/review` (BE) · `/fe-review` + `npm run check` + `tsc` + `ngc` (FE) · `screens-check` (spec) · security / log / perf theo loại. Ghi kết quả vào `history.md` cột `Kiểm` + `fp`.
- **KHÔNG** `git add / commit / push`. Dùng `/vibe` làm điểm vào.

## Mở phiên

1. Đọc [context.md](context.md) + 5 dòng đầu [history.md](history.md) + [drift.md](drift.md) (OPEN) + [decisions.md](decisions.md) (chờ chốt).
2. `node _bmad/tests/module-session-check.mjs --module OperationsReport` — có sửa sau lần kiểm cuối không?
3. `git status --short | head -40` (chỉ quan sát).
4. Báo ≤ 10 dòng: trạng thái, drift, việc kế tiếp. **Chờ coder xác nhận trước khi sửa.**

## Trạng thái hiện tại

- Lần kiểm cuối: 2026-12-16 (VIBE) · `fp` = `6310f095c1e97c39`
- Đã sinh: spec 5 tệp (PRD · module · model · api 16 endpoint · screens 10 màn) · BE ≈ 55 tệp mới (+1 khối DI PmsModule) · 8 export.json · sso-112 · test 7 tệp · FE chưa (lượt 2)
- Drift OPEN: 0
- Quyết định chờ coder chốt: 1 (xem [decisions.md](decisions.md))

## Việc kế tiếp

- (2026-12-16) Dashboard M9 Gói A đã dựng xong (BE + màn thật, đã xoá trang mẫu), đã review và sửa. Đã xem màn thật 2026-12-16 (Dashboard + 5 tab, ảnh `20261216-1647` · `1651` · `1654`).
- (2026-12-16) Gói A đã commit riêng (chưa push). KHÔNG nằm trong commit đó, còn chưa commit trong cây: hàng lọc đợt UI/UX 6 (09/12, gồm `report-filter.scss`), khoảng cách `g-stack--sm` (11/12), nhãn trạng thái tiếng Anh.
- Sau đó: Gói B (khách đến / đi, tình trạng phòng, đủ «Cần chú ý»; dùng `ops-dash-movement` · `ops-dash-room-mix` đã chuyển sẵn). Việc hoãn W2 · W5 · W6 · G3 · G6 ở backlog.
- (2026-12-13) Tiêu đề nhóm: icon nằm TRONG `h3.g-cluster`, không làm con trực tiếp của `.g-fg__head` (commit ec600b5).
- decisions #3 (gộp quyền) chờ coder chốt.

## Không đụng

- Lõi `PTCore.*` (`src/Core/**`, `src/Services/**`), FE dùng chung `src/Core/FE/**`, phần mềm khác (`src/Apps/<Mã khác>/**`), module khác — hỏi coder trước.

## Lệnh kiểm nhanh

```
dotnet test {app_tests}/{tests_project}.csproj -c Debug -nodeReuse:false --filter "FullyQualifiedName~PMS"
# {host_project}.exe đang chạy giữ khoá DLL (MSB3027/3021, 0 lỗi C#) ⇒ thay bằng (script do repo phần mềm giữ — `{app_root}` = `src/Apps/<Mã>`, đường dẫn LOGIC; thật = `scripts/gate-be.ps1` ở gốc repo phần mềm; hiện chỉ BDS có): powershell -NoProfile -ExecutionPolicy Bypass -File {app_root}/scripts/gate-be.ps1 -Filter "FullyQualifiedName~PMS"
cd {app_fe} && npm run check && npx tsc -p tsconfig.app.json --noEmit && npx ngc -p tsconfig.app.json --noEmit
# screens-check: chạy từ thư mục LÕI (`_bmad/…` chỉ có ở lõi); `{app_contracts}` = `src/Apps/<Mã>/_contracts` (đường dẫn LOGIC — công cụ tự dịch sang repo phần mềm)
powershell -NoProfile -File _bmad/tests/screens-check.ps1 -Module {app_contracts}/modules/OperationsReport
```
