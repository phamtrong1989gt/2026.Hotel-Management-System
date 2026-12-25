# Resume — ComplaintCategory

> Điểm vào để làm tiếp module **ComplaintCategory** khi mất phiên. Chuẩn: `_bmad/custom/module-session-standard.md`. File này TỰ LÀM MỚI sau mỗi thay đổi (≤ ~40 dòng).

## ⚠️ Luật vibe (đọc TRƯỚC khi sửa bất cứ thứ gì)

- Vibe = **cùng chuẩn core FE + BE** như mã sinh; dùng lại lõi, cấm viết lại; lõi thiếu → ghi `backlog.md` + hỏi, **không tự vá lõi**.
- Sửa xong **đồng bộ spec** (`api.yaml` / `screens.yaml` / `model.yaml` / `flow.md` / `USAGE.md`) — hoặc `--hotfix` + ghi `drift.md` (hạn 3 ngày).
- **Postflight bắt buộc**: build + test · `/review` (BE) · `/fe-review` + `npm run check` + `tsc` + `ngc` (FE) · `screens-check` (spec) · security / log / perf theo loại. Ghi kết quả vào `history.md` cột `Kiểm` + `fp`.
- **KHÔNG** `git add / commit / push`. Dùng `/vibe` làm điểm vào.

## Mở phiên

1. Đọc [context.md](context.md) + 5 dòng đầu [history.md](history.md) + [drift.md](drift.md) (OPEN) + [decisions.md](decisions.md) (chờ chốt).
2. `node _bmad/tests/module-session-check.mjs --module ComplaintCategory` — có sửa sau lần kiểm cuối không?
3. `git status --short | head -40` (chỉ quan sát).
4. Báo ≤ 10 dòng: trạng thái, drift, việc kế tiếp. **Chờ coder xác nhận trước khi sửa.**

## Trạng thái hiện tại

- Lần ghi history cuối: 2026-12-02 (FIX) · `fp` = `0b290e28e7d41d52`. Lượt A-145 (2026-12-03, dưới đây) **CHƯA ghi history** (điều phối ghi sau gate cuối) ⇒ `module-session-check` S5 FAIL là dự kiến
- Hiện trạng: danh mục THEO KHÁCH SẠN (A-97, dữ liệu HMS.OPER đã chuyển 2026-11-27) theo chuẩn danh mục A-140 (mốc + concurrency token, Xoá / lô Xoá Serializable, MapFailure, Next(…, ctx.Now), hộp chặn đổi khách sạn); module dùng #41 Khiếu nại ĐÃ sinh (VW-10 = `Complaint/CategoryOptions`)
- A-145: lệnh hàng loạt sau đổi khách sạn báo `complaint-category.hotelChanged` (test node `complaint-category-context` 13 ca, đột biến bỏ báo ⇒ đỏ); `sso-062` bỏ Detail; #21 đóng (decisions #22)
- Drift OPEN: 0
- Quyết định chờ coder chốt: 0 (xem [decisions.md](decisions.md))

## Việc kế tiếp

- (2026-12-24) Đợt review UX: trạng thái «Sử dụng / Ngừng sử dụng» bằng chữ, ẩn Ngày tạo / Ngày sửa, «Lịch sử» nút thẳng, nút «Huỷ» ở hộp ngừng sử dụng.
- Điều phối: gỡ `ComplaintCategory/Detail` trên CSDL SSO dev bằng khối «Gỡ Detail thừa» cuối `scripts/sql/2026-11-21_sso-062_complaint-category.sql`, khởi động lại API SSO; `npm run i18n:build` / `npm run check` một lần cuối; ghi history.
- Còn mở (framework, điều phối ghi phiếu lõi): hộp Nhập Excel không theo dõi đổi khách sạn (lõi `writeStamp` chỉ theo scopeView). Dev: tự build FE và xem M1–M4 / M6 / Xuất / Nhập. Backlog: [backlog.md](backlog.md).

## Không đụng

- Lõi `PTCore.*` (`src/Core/**`, `src/Services/**`), FE dùng chung `src/Core/FE/**`, phần mềm khác (`src/Apps/<Mã khác>/**`), module khác — hỏi coder trước.

## Lệnh kiểm nhanh

```
dotnet test {app_tests}/{tests_project}.csproj -c Debug -nodeReuse:false --filter "FullyQualifiedName~PMS"
# {host_project}.exe đang chạy giữ khoá DLL (MSB3027/3021, 0 lỗi C#) ⇒ thay bằng (script do repo phần mềm giữ — `{app_root}` = `src/Apps/<Mã>`, đường dẫn LOGIC; thật = `scripts/gate-be.ps1` ở gốc repo phần mềm; hiện chỉ BDS có): powershell -NoProfile -ExecutionPolicy Bypass -File {app_root}/scripts/gate-be.ps1 -Filter "FullyQualifiedName~PMS"
cd {app_fe} && npm run check && npx tsc -p tsconfig.app.json --noEmit && npx ngc -p tsconfig.app.json --noEmit
# screens-check: chạy từ thư mục LÕI (`_bmad/…` chỉ có ở lõi); `{app_contracts}` = `src/Apps/<Mã>/_contracts` (đường dẫn LOGIC — công cụ tự dịch sang repo phần mềm)
powershell -NoProfile -File _bmad/tests/screens-check.ps1 -Module {app_contracts}/modules/ComplaintCategory
```
