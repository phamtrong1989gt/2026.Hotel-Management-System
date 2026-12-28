# Resume — RevenueReport

> Điểm vào để làm tiếp module **RevenueReport** khi mất phiên. Chuẩn: `_bmad/custom/module-session-standard.md`. File này TỰ LÀM MỚI sau mỗi thay đổi (≤ ~40 dòng).

## ⚠️ Luật vibe (đọc TRƯỚC khi sửa bất cứ thứ gì)

- Vibe = **cùng chuẩn core FE + BE** như mã sinh; dùng lại lõi, cấm viết lại; lõi thiếu → ghi `backlog.md` + hỏi, **không tự vá lõi**.
- Sửa xong **đồng bộ spec** (`api.yaml` / `screens.yaml` / `model.yaml` / `flow.md` / `USAGE.md`) — hoặc `--hotfix` + ghi `drift.md` (hạn 3 ngày).
- **Postflight bắt buộc**: build + test · `/review` (BE) · `/fe-review` + `npm run check` + `tsc` + `ngc` (FE) · `screens-check` (spec) · security / log / perf theo loại. Ghi kết quả vào `history.md` cột `Kiểm` + `fp`.
- **KHÔNG** `git add / commit / push`. Dùng `/vibe` làm điểm vào.

## Mở phiên

1. Đọc [context.md](context.md) + 5 dòng đầu [history.md](history.md) + [drift.md](drift.md) (OPEN) + [decisions.md](decisions.md) (chờ chốt).
2. `node _bmad/tests/module-session-check.mjs --module RevenueReport` — có sửa sau lần kiểm cuối không?
3. `git status --short | head -40` (chỉ quan sát).
4. Báo ≤ 10 dòng: trạng thái, drift, việc kế tiếp. **Chờ coder xác nhận trước khi sửa.**

## Trạng thái hiện tại

- Lần kiểm cuối: 2026-12-28 (VIBE) · `fp` = `b38cf07396e73300`
- Đã sinh: spec 5 tệp (PRD · module · model · api 17 endpoint · screens 9 màn) · BE ≈ 45 tệp mới (+1 dòng DI PmsModule) · 7 export.json · sso-110 + sso-132 (đã chạy HMS.SSO dev; hai quyền Reconciliation chưa cấp vai trò nào) · test 7 tệp · FE 29 tệp `features/main/revenue-report/` + 7 route + 2 test node (nợ UI: `../ui-debt.md`)
- Drift OPEN: 0
- Quyết định chờ coder chốt: 2 (xem [decisions.md](decisions.md))

## Việc kế tiếp

- (2026-12-28) «Đối chiếu doanh thu và hoá đơn» đã có bản DevExpress ở màn «Báo cáo» (decisions #29, A-244, R-15-11-35); đã xem PDF thật do Report Service dựng; đã mở trên màn thật 28/12 (KS01, 01/12 đến 26/12: ghi sổ 12.415.000, hoá đơn 2.645.000, chênh 9.770.000, 4 bill; khớp màn cũ và SELECT). Quản trị viên được cấp quyền xem và xuất bằng `sso-147` (dev duyệt 28/12, đã chạy HMS.SSO dev). Script `scripts/sql/2026-12-28_report-center-seed-bo-sung.sql` đã chạy ở HMS.OPER dev; máy chủ khác phải chạy.
- (2026-12-27) Báo cáo mở từ Dashboard bằng địa chỉ / F5 không còn về trống (`shared/report-drill.util.ts`, OperationsReport decisions #41). Đã commit 27/12 cùng đợt Dashboard một trang.
- (2026-12-24) Đợt review UX: khoá Xuất / In khi ô lọc đã đổi; nhận `?date=` từ Dashboard vận hành; «Ca {{n}}», «Doanh thu ghi sổ», thuế «8%», «đ» ở Night Audit. Cần ghi history sau review độc lập.
- (2026-12-21) Logo khách sạn đã lên mọi bản in (Hotel · A-216): khi nghiệm thu bản in, kiểm góc trái đầu trang có logo và không lệch bảng.
- (2026-12-20) F-15-11 Đối chiếu hoá đơn đã có mã và đã rà độc lập (đã sửa 2 lỗi nặng): cấp quyền cho vai trò rồi xem trên màn thật (ui-snap chưa chạy). Chờ dev: ngày hệ thống trễ giờ thật thì hoá đơn ký hôm nay không vào kỳ; trang cần cả quyền `Index` + `Reconciliation`; chữ «Chưa gán phòng»; Excel chưa có Logo.
- (2026-12-16) Từ Dashboard (OperationsReport): màn báo cáo doanh thu cần nhận khoảng ngày từ đường dẫn — xem backlog.

- (2026-12-13) Tiêu đề nhóm: icon nằm TRONG `h3.g-cluster`, không làm con trực tiếp của `.g-fg__head` (commit ec600b5).
- Review (pt-rev) FE + BE; điều phối ghi history; decisions #3 (gộp quyền) chờ coder chốt; backlog: bí danh `Key` cho GetPartners (ô Đối tác M9).

## Không đụng

- Lõi `PTCore.*` (`src/Core/**`, `src/Services/**`), FE dùng chung `src/Core/FE/**`, phần mềm khác (`src/Apps/<Mã khác>/**`), module khác — hỏi coder trước.

## Lệnh kiểm nhanh

```
dotnet test {app_tests}/{tests_project}.csproj -c Debug -nodeReuse:false --filter "FullyQualifiedName~PMS"
# {host_project}.exe đang chạy giữ khoá DLL (MSB3027/3021, 0 lỗi C#) ⇒ thay bằng (script do repo phần mềm giữ — `{app_root}` = `src/Apps/<Mã>`, đường dẫn LOGIC; thật = `scripts/gate-be.ps1` ở gốc repo phần mềm; hiện chỉ BDS có): powershell -NoProfile -ExecutionPolicy Bypass -File {app_root}/scripts/gate-be.ps1 -Filter "FullyQualifiedName~PMS"
cd {app_fe} && npm run check && npx tsc -p tsconfig.app.json --noEmit && npx ngc -p tsconfig.app.json --noEmit
# screens-check: chạy từ thư mục LÕI (`_bmad/…` chỉ có ở lõi); `{app_contracts}` = `src/Apps/<Mã>/_contracts` (đường dẫn LOGIC — công cụ tự dịch sang repo phần mềm)
powershell -NoProfile -File _bmad/tests/screens-check.ps1 -Module {app_contracts}/modules/RevenueReport
```
