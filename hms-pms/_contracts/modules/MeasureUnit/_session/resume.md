# Resume — MeasureUnit

> Điểm vào để làm tiếp module **MeasureUnit** khi mất phiên. Chuẩn: `_bmad/custom/module-session-standard.md`. File này TỰ LÀM MỚI sau mỗi thay đổi (≤ ~40 dòng).

## ⚠️ Luật vibe (đọc TRƯỚC khi sửa bất cứ thứ gì)

- Vibe = **cùng chuẩn core FE + BE** như mã sinh; dùng lại lõi, cấm viết lại; lõi thiếu → ghi `backlog.md` + hỏi, **không tự vá lõi**.
- Sửa xong **đồng bộ spec** (`api.yaml` / `screens.yaml` / `model.yaml` / `flow.md` / `USAGE.md`) — hoặc `--hotfix` + ghi `drift.md` (hạn 3 ngày).
- **Postflight bắt buộc**: build + test · `/review` (BE) · `/fe-review` + `npm run check` + `tsc` + `ngc` (FE) · `screens-check` (spec) · security / log / perf theo loại. Ghi kết quả vào `history.md` cột `Kiểm` + `fp`.
- **KHÔNG** `git add / commit / push`. Dùng `/vibe` làm điểm vào.

## Mở phiên

1. Đọc [context.md](context.md) + 5 dòng đầu [history.md](history.md) + [drift.md](drift.md) (OPEN) + [decisions.md](decisions.md) (chờ chốt).
2. `node _bmad/tests/module-session-check.mjs --module MeasureUnit` — có sửa sau lần kiểm cuối không?
3. `git status --short | head -40` (chỉ quan sát).
4. Báo ≤ 10 dòng: trạng thái, drift, việc kế tiếp. **Chờ coder xác nhận trước khi sửa.**

## Trạng thái hiện tại

- Lần kiểm cuối (history): 2026-12-03 (FIX) · `fp` = `9dce5e467c097380` — lượt A-145 (2026-12-03) CHƯA có dòng history (điều phối ghi sau review) ⇒ `module-session-check` S5 đỏ là đúng tới lúc đó.
- Đã có: spec (PRD v2 + module / model / api / screens.yaml) + BE (`UnitService` theo khách sạn; `Product` / `Service` dùng qua `SearchUnits`) + script SSO `sso-059` (Index · Edit · Delete) + FE (`features/main/measure-unit`, M1–M5) + test BE (quyền, phạm vi, mốc, nhật ký, xoá / đổi tên Serializable + 1205, tranh chấp trùng ⇒ field) + test FE (`measure-unit-wiring`, `catalog-edit-stamp`).
- Chuẩn đã áp: A-140 · A-142 · A-145 (2026-12-03, Lô 1): spec theo A-107 (khách sạn mới nạp 19 đơn vị chuẩn), PRD bỏ Detail, đổi tên CHƯA xác nhận đếm + ghi trong giao dịch SERIALIZABLE (1205 ⇒ ConcurrentWrite), trùng chỉ mục khi tranh chấp trả field — decisions #36. FE M3 / M4 / M5 GIỮ khối tự viết (một lần đếm cho M5 + M4) [AI-PROPOSED].
- Drift OPEN: 0
- Quyết định chờ coder chốt: 10 (xem [decisions.md](decisions.md))

## Việc kế tiếp

- Điều phối: review lượt A-145 rồi ghi dòng history. Dev: chốt các điểm chờ ở `decisions.md` (review 2026-12-03 nêu #7–#10, #12, #16, #21–#23 / #30, #33); script chuyển dữ liệu A-97 (decisions #33). Backlog: [backlog.md](backlog.md).
- Review UX 2026-12-24 (dev chốt, cụm F): pill Sử dụng / Ngừng sử dụng, ngày tạo-sửa ẩn, «Lịch sử» nút thẳng, bỏ «bản ghi» — decisions #39; chưa xem trên trình duyệt.

## Không đụng

- Lõi `PTCore.*` (`src/Core/**`, `src/Services/**`), FE dùng chung `src/Core/FE/**`, phần mềm khác (`src/Apps/<Mã khác>/**`), module khác — hỏi coder trước.

## Lệnh kiểm nhanh

```
dotnet test BE/Tests/App.Tests.PMS/App.Tests.PMS.csproj -c Release -nodeReuse:false --filter "FullyQualifiedName~Modules.MeasureUnit.|FullyQualifiedName~Modules.Product.|FullyQualifiedName~Modules.Service.|FullyQualifiedName~Architecture|FullyQualifiedName~HotelScope"
# {host_project}.exe đang chạy giữ khoá DLL (MSB3027/3021, 0 lỗi C#) ⇒ thay bằng (script do repo phần mềm giữ — `{app_root}` = `src/Apps/<Mã>`, đường dẫn LOGIC; thật = `scripts/gate-be.ps1` ở gốc repo phần mềm; hiện chỉ BDS có): powershell -NoProfile -ExecutionPolicy Bypass -File {app_root}/scripts/gate-be.ps1 -Filter "FullyQualifiedName~PMS"
cd {app_fe} && npm run check && npx tsc -p tsconfig.app.json --noEmit && npx ngc -p tsconfig.app.json --noEmit
# screens-check: chạy từ thư mục LÕI (`_bmad/…` chỉ có ở lõi); `{app_contracts}` = `src/Apps/<Mã>/_contracts` (đường dẫn LOGIC — công cụ tự dịch sang repo phần mềm)
powershell -NoProfile -File _bmad/tests/screens-check.ps1 -Module {app_contracts}/modules/MeasureUnit
```
