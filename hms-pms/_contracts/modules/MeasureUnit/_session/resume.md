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

- Lần kiểm cuối: 2026-11-27 (VIBE) · `fp` = `abdbb36f79cd8530`
- Đã sinh: spec (PRD v1 + module / model / api / screens.yaml, 2026-11-21) + BE (2026-11-21: `Unit` đủ lớp, `Product` / `Service` chỉ model + EF + repository, `MeasureUnitController` 7 endpoint) + gate bảng quyền `MeasureUnitControllersPermissionTests` + script SSO `2026-11-21_sso-059_measure-unit.sql` + FE (2026-11-21: `features/main/measure-unit` — M1 danh sách · M2 hộp thêm / sửa · M3 xoá · M4 ngừng sử dụng · M5 đổi tên · route `measure-unit`; tsc / ngc exit 0); test hành vi chưa sinh
- **2026-11-26 /vibe A-97 — chuyển THEO KHÁCH SẠN** (spec v2 + BE + FE + test): `Unit : IHotelScoped`, repository có phạm vi, bỏ `categoryData.Units`; Sản phẩm / Dịch vụ nạp qua `SearchUnits` và kiểm đơn vị cùng khách sạn ở mọi đường ghi; đóng nợ đếm liên khách sạn (Product decisions #6, Service #23)
- Drift OPEN: 0
- Quyết định chờ coder chốt: 10 (xem [decisions.md](decisions.md))

## Việc kế tiếp

- Review độc lập lượt A-97 (BE + FE, gồm phần đơn vị ở Product / Service) → ghi dòng `history`. Script chuyển dữ liệu A-97 (decisions #33 — phải đi cùng triển khai). Chốt các điểm chờ ở `decisions.md` (#23 = N của `CODE-LEN` cột Mã). Backlog: [backlog.md](backlog.md).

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
