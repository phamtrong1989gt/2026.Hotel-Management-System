# Resume — TicketPriceForHour

> Điểm vào để làm tiếp module **TicketPriceForHour** khi mất phiên. Chuẩn: `_bmad/custom/module-session-standard.md`. File này TỰ LÀM MỚI sau mỗi thay đổi (≤ ~40 dòng).

## ⚠️ Luật vibe (đọc TRƯỚC khi sửa bất cứ thứ gì)

- Vibe = **cùng chuẩn core FE + BE** như mã sinh; dùng lại lõi, cấm viết lại; lõi thiếu → ghi `backlog.md` + hỏi, **không tự vá lõi**.
- Sửa xong **đồng bộ spec** (`api.yaml` / `screens.yaml` / `model.yaml` / `flow.md` / `USAGE.md`) — hoặc `--hotfix` + ghi `drift.md` (hạn 3 ngày).
- **Postflight bắt buộc**: build + test · `/review` (BE) · `/fe-review` + `npm run check` + `tsc` + `ngc` (FE) · `screens-check` (spec) · security / log / perf theo loại. Ghi kết quả vào `history.md` cột `Kiểm` + `fp`.
- **KHÔNG** `git add / commit / push`. Dùng `/vibe` làm điểm vào.

## Mở phiên

1. Đọc [context.md](context.md) + 5 dòng đầu [history.md](history.md) + [drift.md](drift.md) (OPEN) + [decisions.md](decisions.md) (chờ chốt).
2. `node _bmad/tests/module-session-check.mjs --module TicketPriceForHour` — có sửa sau lần kiểm cuối không?
3. `git status --short | head -40` (chỉ quan sát).
4. Báo ≤ 10 dòng: trạng thái, drift, việc kế tiếp. **Chờ coder xác nhận trước khi sửa.**

## Trạng thái hiện tại

- **Phiên đã đóng 2026-12-14.** Màn một trang hai cột + `GetBoard` / `SaveTable` / `DeleteTable` / `GetSetting` / `SaveSetting`; API, hộp và bản mẫu cũ đã gỡ; spec đồng bộ (decisions #44…#54). Drift OPEN: 0.
- Đã commit + push: `f37f9df` (màn mới), `6f13b27` (#54 đọc lại trước khi hỏi bật bảng). Một dòng «ẩn câu ghi chú giá khi có lỗi» nằm trong `7283f21` (commit phụ phí).
- Kiểm lần cuối: bản sạch `tsc` + `ngc` 0 · test FE hai màn giá + quét hộp 87 / 0. BE toàn App.Tests.PMS trên bản sạch trước `f37f9df`: 4601 / 0. `check:all` còn đỏ cổng của phần khác.
- Chưa review độc lập: các sửa sau review FE (#53) và phần #54.
- Còn chưa commit (không thuộc phiên này): dòng đổi số sang kiểu Việt của phiên «Chuyển kho».

## Việc kế tiếp

- Chờ dev xem màn và chốt: ô giá sai chỉ viền đỏ, câu lỗi ở chân thẻ (ui-design.md mục 3 — lệch luật chung); chốt xong thì đóng `ui-debt.md`.
- Chờ dev thử trên CSDL dev: xoá bảng giá · lưu khi người khác vừa sửa · đổi khách sạn khi trang đang mở.
- Việc còn lại (review độc lập, gộp phần dùng chung với màn phụ phí, dọn mã không ai gọi) ở `backlog.md`.

## Không đụng

- Lõi `PTCore.*` (`src/Core/**`, `src/Services/**`), FE dùng chung `src/Core/FE/**`, phần mềm khác (`src/Apps/<Mã khác>/**`), module khác — hỏi coder trước.

## Lệnh kiểm nhanh

```
dotnet test {app_tests}/{tests_project}.csproj -c Debug -nodeReuse:false --filter "FullyQualifiedName~PMS"
# {host_project}.exe đang chạy giữ khoá DLL (MSB3027/3021, 0 lỗi C#) ⇒ thay bằng (script do repo phần mềm giữ — `{app_root}` = `src/Apps/<Mã>`, đường dẫn LOGIC; thật = `scripts/gate-be.ps1` ở gốc repo phần mềm; hiện chỉ BDS có): powershell -NoProfile -ExecutionPolicy Bypass -File {app_root}/scripts/gate-be.ps1 -Filter "FullyQualifiedName~PMS"
cd {app_fe} && npm run check && npx tsc -p tsconfig.app.json --noEmit && npx ngc -p tsconfig.app.json --noEmit
# screens-check: chạy từ thư mục LÕI (`_bmad/…` chỉ có ở lõi); `{app_contracts}` = `src/Apps/<Mã>/_contracts` (đường dẫn LOGIC — công cụ tự dịch sang repo phần mềm)
powershell -NoProfile -File _bmad/tests/screens-check.ps1 -Module {app_contracts}/modules/TicketPriceForHour
```
