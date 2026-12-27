# Resume — GuestReport

> Điểm vào để làm tiếp module **GuestReport** khi mất phiên. Chuẩn: `_bmad/custom/module-session-standard.md`. File này TỰ LÀM MỚI sau mỗi thay đổi (≤ ~40 dòng).

## ⚠️ Luật vibe (đọc TRƯỚC khi sửa bất cứ thứ gì)

- Vibe = **cùng chuẩn core FE + BE** như mã sinh; dùng lại lõi, cấm viết lại; lõi thiếu → ghi `backlog.md` + hỏi, **không tự vá lõi**.
- Sửa xong **đồng bộ spec** (`api.yaml` / `screens.yaml` / `model.yaml` / `flow.md` / `USAGE.md`) — hoặc `--hotfix` + ghi `drift.md` (hạn 3 ngày).
- **Postflight bắt buộc**: build + test · `/review` (BE) · `/fe-review` + `npm run check` + `tsc` + `ngc` (FE) · `screens-check` (spec) · security / log / perf theo loại. Ghi kết quả vào `history.md` cột `Kiểm` + `fp`.
- **KHÔNG** `git add / commit / push`. Dùng `/vibe` làm điểm vào.

## Mở phiên

1. Đọc [context.md](context.md) + 5 dòng đầu [history.md](history.md) + [drift.md](drift.md) (OPEN) + [decisions.md](decisions.md) (chờ chốt).
2. `node _bmad/tests/module-session-check.mjs --module GuestReport` — có sửa sau lần kiểm cuối không?
3. `git status --short | head -40` (chỉ quan sát).
4. Báo ≤ 10 dòng: trạng thái, drift, việc kế tiếp. **Chờ coder xác nhận trước khi sửa.**

## Trạng thái hiện tại

- Lần kiểm cuối: 2026-12-28 (VIBE) · `fp` = `303a4380455c1000`
- Đã sinh: spec 5 tệp (PRD · module · model · api 12 endpoint · screens 7 màn) · BE 56 tệp mới (interface + service 10 partial, Rules / Math / Exception, 3 kiểu chiếu, 1 enum Domain, 11 lệnh, 26 DTO, controller) + 1 khối DI PmsModule · 7 export.json · sso-114 · test 8 tệp (70 ca) · FE 25 tệp `features/main/guest-report/` + 6 route + 2 test node (18 ca; nợ UI: `../ui-debt.md`)
- Drift OPEN: 0
- Quyết định chờ coder chốt: 0 (xem [decisions.md](decisions.md))

## Việc kế tiếp

- (2026-12-27) «Thanh toán của khách» nhận `?date=` từ Dashboard và không còn về trống khi mở bằng địa chỉ / F5 (`shared/report-drill.util.ts`, OperationsReport decisions #41); thêm khoảng cách giữa các khối. Đã commit 27/12 cùng đợt Dashboard một trang.
- (2026-12-24) Đợt review UX: «Tiền DV» một cột ở «Theo đơn» (màn + tệp Xuất), khoá Xuất / In khi ô lọc đã đổi, ghim cột, hộp chi tiết đơn bỏ chân «Đóng». S7 (ô chọn người ghi / ca) CHƯA làm — xem backlog.
- (2026-12-21) Logo khách sạn đã lên mọi bản in (Hotel · A-216): khi nghiệm thu bản in, kiểm góc trái đầu trang có logo và không lệch bảng.
- (2026-12-13) Tiêu đề nhóm: icon nằm TRONG `h3.g-cluster`, không làm con trực tiếp của `.g-fg__head` (commit ec600b5).
- Review (pt-rev) FE + BE; điều phối ghi history.

## Không đụng

- Lõi `PTCore.*` (`src/Core/**`, `src/Services/**`), FE dùng chung `src/Core/FE/**`, phần mềm khác (`src/Apps/<Mã khác>/**`), module khác — hỏi coder trước.

## Lệnh kiểm nhanh

```
dotnet test {app_tests}/{tests_project}.csproj -c Debug -nodeReuse:false --filter "FullyQualifiedName~PMS"
# {host_project}.exe đang chạy giữ khoá DLL (MSB3027/3021, 0 lỗi C#) ⇒ thay bằng (script do repo phần mềm giữ — `{app_root}` = `src/Apps/<Mã>`, đường dẫn LOGIC; thật = `scripts/gate-be.ps1` ở gốc repo phần mềm; hiện chỉ BDS có): powershell -NoProfile -ExecutionPolicy Bypass -File {app_root}/scripts/gate-be.ps1 -Filter "FullyQualifiedName~PMS"
cd {app_fe} && npm run check && npx tsc -p tsconfig.app.json --noEmit && npx ngc -p tsconfig.app.json --noEmit
# screens-check: chạy từ thư mục LÕI (`_bmad/…` chỉ có ở lõi); `{app_contracts}` = `src/Apps/<Mã>/_contracts` (đường dẫn LOGIC — công cụ tự dịch sang repo phần mềm)
powershell -NoProfile -File _bmad/tests/screens-check.ps1 -Module {app_contracts}/modules/GuestReport
```
