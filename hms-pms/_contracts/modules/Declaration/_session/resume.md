# Resume — Declaration

> Điểm vào để làm tiếp module **Declaration** khi mất phiên. Chuẩn: `_bmad/custom/module-session-standard.md`. File này TỰ LÀM MỚI sau mỗi thay đổi (≤ ~40 dòng).

## ⚠️ Luật vibe (đọc TRƯỚC khi sửa bất cứ thứ gì)

- Vibe = **cùng chuẩn core FE + BE** như mã sinh; dùng lại lõi, cấm viết lại; lõi thiếu → ghi `backlog.md` + hỏi, **không tự vá lõi**.
- Sửa xong **đồng bộ spec** (`api.yaml` / `screens.yaml` / `model.yaml` / `flow.md` / `USAGE.md`) — hoặc `--hotfix` + ghi `drift.md` (hạn 3 ngày).
- **Postflight bắt buộc**: build + test · `/review` (BE) · `/fe-review` + `npm run check` + `tsc` + `ngc` (FE) · `screens-check` (spec) · security / log / perf theo loại. Ghi kết quả vào `history.md` cột `Kiểm` + `fp`.
- **KHÔNG** `git add / commit / push`. Dùng `/vibe` làm điểm vào.

## Mở phiên

1. Đọc [context.md](context.md) + 5 dòng đầu [history.md](history.md) + [drift.md](drift.md) (OPEN) + [decisions.md](decisions.md) (chờ chốt).
2. `node _bmad/tests/module-session-check.mjs --module Declaration` — có sửa sau lần kiểm cuối không?
3. `git status --short | head -40` (chỉ quan sát).
4. Báo ≤ 10 dòng: trạng thái, drift, việc kế tiếp. **Chờ coder xác nhận trước khi sửa.**

## Trạng thái hiện tại

- Lần kiểm cuối: 2026-12-13 (FIX) · `fp` = `72fa550182248ab0`
- Đã sinh: spec · BE · FE · test; 2026-12-13 đã gộp màn (1 màn chính + 3 hộp danh sách) — đã rà soát độc lập, sửa đủ và ghi history; chờ dev xem thật
- Drift OPEN: 0
- Quyết định chờ coder chốt: 1 (xem [decisions.md](decisions.md))

## Việc kế tiếp

- (2026-12-13) Tiêu đề nhóm: icon nằm TRONG `h3.g-cluster`, không làm con trực tiếp của `.g-fg__head` (commit ec600b5).
- (2026-12-13, decisions #22–#24) Đã áp bản mẫu vào màn thật. Đã review + ghi history. Đã chụp màn thật có 9 hồ sơ (lưới, chi tiết, chọn dòng, hộp xuất, Quá hạn). Còn: dev bấm thử Xuất file → Xác nhận đã khai báo / Báo lỗi / Khai báo lại, «Lô đã xuất» có dữ liệu, in giấy, ba hộp, bản in, link cũ (backlog «Đợt gộp màn»).
- (2026-12-10, từ Reservation #130) Gộp `NaturalKey` về một chỗ — xem [backlog.md](backlog.md) mục cuối.
- Dev chạy sso-108 + tạo hai bảng mới (nếu chưa).

## Không đụng

- Lõi `PTCore.*` (`src/Core/**`, `src/Services/**`), FE dùng chung `src/Core/FE/**`, phần mềm khác (`src/Apps/<Mã khác>/**`), module khác — hỏi coder trước.

## Lệnh kiểm nhanh

```
dotnet test {app_tests}/{tests_project}.csproj -c Debug -nodeReuse:false --filter "FullyQualifiedName~PMS"
# {host_project}.exe đang chạy giữ khoá DLL (MSB3027/3021, 0 lỗi C#) ⇒ thay bằng (script do repo phần mềm giữ — `{app_root}` = `src/Apps/<Mã>`, đường dẫn LOGIC; thật = `scripts/gate-be.ps1` ở gốc repo phần mềm; hiện chỉ BDS có): powershell -NoProfile -ExecutionPolicy Bypass -File {app_root}/scripts/gate-be.ps1 -Filter "FullyQualifiedName~PMS"
cd {app_fe} && npm run check && npx tsc -p tsconfig.app.json --noEmit && npx ngc -p tsconfig.app.json --noEmit
# screens-check: chạy từ thư mục LÕI (`_bmad/…` chỉ có ở lõi); `{app_contracts}` = `src/Apps/<Mã>/_contracts` (đường dẫn LOGIC — công cụ tự dịch sang repo phần mềm)
powershell -NoProfile -File _bmad/tests/screens-check.ps1 -Module {app_contracts}/modules/Declaration
```
