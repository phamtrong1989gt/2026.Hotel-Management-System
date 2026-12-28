# Resume — PartnerGroup

> Điểm vào để làm tiếp module **PartnerGroup** khi mất phiên. Chuẩn: `_bmad/custom/module-session-standard.md`. File này TỰ LÀM MỚI sau mỗi thay đổi (≤ ~40 dòng).

## ⚠️ Luật vibe (đọc TRƯỚC khi sửa bất cứ thứ gì)

- Vibe = **cùng chuẩn core FE + BE** như mã sinh; dùng lại lõi, cấm viết lại; lõi thiếu → ghi `backlog.md` + hỏi, **không tự vá lõi**.
- Sửa xong **đồng bộ spec** (`api.yaml` / `screens.yaml` / `model.yaml` / `flow.md` / `USAGE.md`) — hoặc `--hotfix` + ghi `drift.md` (hạn 3 ngày).
- **Postflight bắt buộc**: build + test · `/review` (BE) · `/fe-review` + `npm run check` + `tsc` + `ngc` (FE) · `screens-check` (spec) · security / log / perf theo loại. Ghi kết quả vào `history.md` cột `Kiểm` + `fp`.
- **KHÔNG** `git add / commit / push`. Dùng `/vibe` làm điểm vào.

## Mở phiên

1. Đọc [context.md](context.md) + 5 dòng đầu [history.md](history.md) + [drift.md](drift.md) (OPEN) + [decisions.md](decisions.md) (chờ chốt).
2. `node _bmad/tests/module-session-check.mjs --module PartnerGroup` — có sửa sau lần kiểm cuối không?
3. `git status --short | head -40` (chỉ quan sát).
4. Báo ≤ 10 dòng: trạng thái, drift, việc kế tiếp. **Chờ coder xác nhận trước khi sửa.**

## Trạng thái hiện tại

- 2026-12-11 (VIBE): bỏ cột / ô lọc «Khách sạn» và đường xem khách sạn khác (decisions mới nhất); máy chủ không đổi — màn chỉ còn khách sạn của vai trò.
- Lần kiểm cuối: 2026-12-28 (VIBE) · `fp` = `41d13423adf230b6`
- Đã sinh (2026-11-23, pt-dev): spec 5 tệp + `_session` · BE 23 tệp mới (PartnerGroup + Partner chi-doc, service 4 tệp partial, controller 15 endpoint, export.json) + 8 repository thêm `CountByPartnerGroupAsync` + script SSO `sso-076` · FE 9 tệp (`features/main/partner-group`) + route + 2 tệp test node (17 ca) · test BE `Modules/PartnerGroup` 33 ca (11 tệp)
- Sửa 2026-12-01 (A-140) — xem history. Sửa 2026-12-03 (FIX A-145, review toàn bộ danh mục Lô 4 — CHƯA có dòng history, điều phối ghi): hộp Thêm / Sửa gửi `hotelId` khách sạn đã biết lúc mở (`writeHotelIdOf`, khác null ⇒ máy chủ 403 khi lệch) + `hotelChanged` / `sameHotel` (kiểm lại sau mỗi await, khoá i18n `partner-group.hotelChanged`); 3 lô `MapFailure` + `Next(ctx.Now)`; Xoá đơn bắt 1205 ⇒ `ConcurrentWrite`; sso-076 bỏ `Detail` (decisions #12 đổi, #19); test BE `PartnerGroupBatchStampAndDeadlockTests`, test node `writeHotelIdOf` + wiring hộp đổi khách sạn
- Drift OPEN: 0
- Quyết định chờ coder chốt: 6 (xem [decisions.md](decisions.md))

## Việc kế tiếp

- 2026-12-28 (A-243): chỉ xem được nhóm đối tác của khách sạn khác mà người dùng có vai trò (decisions #26); giao diện không đổi.
- (2026-12-24, ĐỢT REVIEW UX cụm H — CHỈ FE, ĐÃ SỬA, CHỜ điều phối ghi history) Đợt review UX 2026-12-24 (cụm H): «Lịch sử» hiện thẳng, pill trạng thái, chặn xoá thêm câu «ngừng sử dụng thay vì xoá». Spec đã theo mã (screens.yaml / ui-design / ui-debt / decisions #mới). Ghi chú: CHỈ FE, không đổi nghiệp vụ / BE / API; module-session-check FAIL S5 là đúng tới khi điều phối ghi history.
- Điều phối: gate độc lập (dotnet test · ngc · node test · `npm run i18n:build` / `npm run check`) → review lượt A-145 → ghi dòng history; gỡ dòng `PartnerGroup/Detail` trên CSDL SSO (khối «Gỡ Detail thừa» cuối sso-076 — agent không chạy SQL).
- Dev: xem trên trình duyệt — mở hộp Thêm, đổi vai trò sang khách sạn khác ở tab khác, Lưu ⇒ phải báo «Khách sạn đang làm việc đã đổi…», không ghi.

## Không đụng

- Lõi `PTCore.*` (`src/Core/**`, `src/Services/**`), FE dùng chung `src/Core/FE/**`, phần mềm khác (`src/Apps/<Mã khác>/**`), module khác — hỏi coder trước.

## Lệnh kiểm nhanh

```
dotnet test {app_tests}/{tests_project}.csproj -c Debug -nodeReuse:false --filter "FullyQualifiedName~PMS"
# {host_project}.exe đang chạy giữ khoá DLL (MSB3027/3021, 0 lỗi C#) ⇒ thay bằng (script do repo phần mềm giữ — `{app_root}` = `src/Apps/<Mã>`, đường dẫn LOGIC; thật = `scripts/gate-be.ps1` ở gốc repo phần mềm; hiện chỉ BDS có): powershell -NoProfile -ExecutionPolicy Bypass -File {app_root}/scripts/gate-be.ps1 -Filter "FullyQualifiedName~PMS"
cd {app_fe} && npm run check && npx tsc -p tsconfig.app.json --noEmit && npx ngc -p tsconfig.app.json --noEmit
# screens-check: chạy từ thư mục LÕI (`_bmad/…` chỉ có ở lõi); `{app_contracts}` = `src/Apps/<Mã>/_contracts` (đường dẫn LOGIC — công cụ tự dịch sang repo phần mềm)
powershell -NoProfile -File _bmad/tests/screens-check.ps1 -Module {app_contracts}/modules/PartnerGroup
```
