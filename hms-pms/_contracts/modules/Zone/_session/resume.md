# Resume — Zone

> Điểm vào để làm tiếp module **Zone** khi mất phiên. Chuẩn: `_bmad/custom/module-session-standard.md`. File này TỰ LÀM MỚI sau mỗi thay đổi (≤ ~40 dòng).

## ⚠️ Luật vibe (đọc TRƯỚC khi sửa bất cứ thứ gì)

- Vibe = **cùng chuẩn core FE + BE** như mã sinh; dùng lại lõi, cấm viết lại; lõi thiếu → ghi `backlog.md` + hỏi, **không tự vá lõi**.
- Sửa xong **đồng bộ spec** (`api.yaml` / `screens.yaml` / `model.yaml` / `flow.md` / `USAGE.md`) — hoặc `--hotfix` + ghi `drift.md` (hạn 3 ngày).
- **Postflight bắt buộc**: build + test · `/review` (BE) · `/fe-review` + `npm run check` + `tsc` + `ngc` (FE) · `screens-check` (spec) · security / log / perf theo loại. Ghi kết quả vào `history.md` cột `Kiểm` + `fp`.
- **KHÔNG** `git add / commit / push`. Dùng `/vibe` làm điểm vào.

## Mở phiên

1. Đọc [context.md](context.md) + 5 dòng đầu [history.md](history.md) + [drift.md](drift.md) (OPEN) + [decisions.md](decisions.md) (chờ chốt).
2. `node _bmad/tests/module-session-check.mjs --module Zone` — có sửa sau lần kiểm cuối không?
3. `git status --short | head -40` (chỉ quan sát).
4. Báo ≤ 10 dòng: trạng thái, drift, việc kế tiếp. **Chờ coder xác nhận trước khi sửa.**

## Trạng thái hiện tại

- Lần ghi history cuối: 2026-12-02 (FIX) · `fp` = `28211967d7ff665f`. Lượt A-145 (2026-12-03, dưới đây) **CHƯA ghi history** (điều phối ghi sau gate cuối) ⇒ `module-session-check` S5 FAIL là dự kiến
- Hiện trạng: ĐÃ sinh đủ spec + BE + FE (route `zone`) + test; theo chuẩn danh mục A-140 / A-141 (mốc + concurrency token, Sửa / Xoá / lô Xoá Serializable, MapFailure 1205 ⇒ CONCURRENT_WRITE, hộp chặn đổi khách sạn, lưới hotelTurn / sameTurn báo `zone.hotelChanged`)
- A-145: lô Ngừng đếm lại trong PerRow Serializable; lô Bật / Ngừng dùng Next(…, ctx.Now); Xoá concurrency đọc lại (ERR-STATE / NotFound); `sso-066` bỏ Detail — test `ZoneBatchRecheckTests` 4 ca (decisions #21)
- Drift OPEN: 0
- Quyết định chờ coder chốt: 3 (xem [decisions.md](decisions.md))

## Việc kế tiếp

- (2026-12-24, ĐỢT REVIEW UX cụm H — CHỈ FE, ĐÃ SỬA, CHỜ điều phối ghi history) Đợt review UX 2026-12-24 (cụm H): «Lịch sử» hiện thẳng, pill trạng thái, chặn xoá nêu bảng, chính tả. Spec đã theo mã (screens.yaml / ui-design / ui-debt / decisions #mới). Ghi chú: CHỈ FE, không đổi nghiệp vụ / BE / API; module-session-check FAIL S5 là đúng tới khi điều phối ghi history.
- Điều phối: gỡ `Zone/Detail` trên CSDL SSO dev bằng khối «Gỡ Detail thừa» cuối `scripts/sql/2026-11-22_sso-066_zone.sql`, khởi động lại API SSO; ghi history.
- Còn mở (framework, điều phối ghi phiếu lõi): hộp Nhập Excel không theo dõi đổi khách sạn. Kiểm trên SQL Server thật (Serializable / bế tắc chỉ đo ở SQLite). Dev: chốt #8–#10. Backlog: [backlog.md](backlog.md).

## Không đụng

- Lõi `PTCore.*` (`src/Core/**`, `src/Services/**`), FE dùng chung `src/Core/FE/**`, phần mềm khác (`src/Apps/<Mã khác>/**`), module khác — hỏi coder trước.

## Lệnh kiểm nhanh

```
dotnet test {app_tests}/{tests_project}.csproj -c Debug -nodeReuse:false --filter "FullyQualifiedName~PMS"
# {host_project}.exe đang chạy giữ khoá DLL (MSB3027/3021, 0 lỗi C#) ⇒ thay bằng (script do repo phần mềm giữ — `{app_root}` = `src/Apps/<Mã>`, đường dẫn LOGIC; thật = `scripts/gate-be.ps1` ở gốc repo phần mềm; hiện chỉ BDS có): powershell -NoProfile -ExecutionPolicy Bypass -File {app_root}/scripts/gate-be.ps1 -Filter "FullyQualifiedName~PMS"
cd {app_fe} && npm run check && npx tsc -p tsconfig.app.json --noEmit && npx ngc -p tsconfig.app.json --noEmit
# screens-check: chạy từ thư mục LÕI (`_bmad/…` chỉ có ở lõi); `{app_contracts}` = `src/Apps/<Mã>/_contracts` (đường dẫn LOGIC — công cụ tự dịch sang repo phần mềm)
powershell -NoProfile -File _bmad/tests/screens-check.ps1 -Module {app_contracts}/modules/Zone
```
