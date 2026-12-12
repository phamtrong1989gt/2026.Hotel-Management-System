# Resume — NightAudit

> Điểm vào để làm tiếp module **NightAudit** khi mất phiên. Chuẩn: `_bmad/custom/module-session-standard.md`. File này TỰ LÀM MỚI sau mỗi thay đổi (≤ ~40 dòng).

## ⚠️ Luật vibe (đọc TRƯỚC khi sửa bất cứ thứ gì)

- Vibe = **cùng chuẩn core FE + BE** như mã sinh; dùng lại lõi, cấm viết lại; lõi thiếu → ghi `backlog.md` + hỏi, **không tự vá lõi**.
- Sửa xong **đồng bộ spec** (`api.yaml` / `screens.yaml` / `model.yaml` / `flow.md` / `USAGE.md`) — hoặc `--hotfix` + ghi `drift.md` (hạn 3 ngày).
- **Postflight bắt buộc**: build + test · `/review` (BE) · `/fe-review` + `npm run check` + `tsc` + `ngc` (FE) · `screens-check` (spec) · security / log / perf theo loại. Ghi kết quả vào `history.md` cột `Kiểm` + `fp`.
- **KHÔNG** `git add / commit / push`. Dùng `/vibe` làm điểm vào.

## Mở phiên

1. Đọc [context.md](context.md) + 5 dòng đầu [history.md](history.md) + [drift.md](drift.md) (OPEN) + [decisions.md](decisions.md) (chờ chốt).
2. `node _bmad/tests/module-session-check.mjs --module NightAudit` — có sửa sau lần kiểm cuối không?
3. `git status --short | head -40` (chỉ quan sát).
4. Báo ≤ 10 dòng: trạng thái, drift, việc kế tiếp. **Chờ coder xác nhận trước khi sửa.**

## Trạng thái hiện tại

- Lần kiểm cuối: 2026-12-13 (VIBE) · `fp` = `dfe443d79eab2f2c`
- Đã sinh (2026-11-26, đợt 1 F-11-01): spec 5 tệp · BE + H3 + script `sso-080` · FE `main/night-audit` · test BE 31 ca / FE 11 ca. Đã review độc lập vòng một (0 blocker / 6 major / 8 minor) và sửa vòng hai; CHƯA review lại, CHƯA chạy SQL / trình duyệt.
- Đợt 2 (A-114, 2026-12-01, pt-dev `spec,be`): spec cập nhật (PRD §13, 10 endpoint, 7 màn) · BE Đóng ngày / Mở lại ngày / Nhật ký + cơ chế `INightAuditCheck` + 9 kiểm ở module chủ · `sso-102` · test BE `Modules/NightAudit` 78 ca. FE đợt 2 + đợt 3 đã làm.
- 2026-12-12: màn Đóng ngày vẽ lại (decisions #40), rồi theo decisions #41: bỏ lối tính tiền phòng (chuyển sang đầu trang màn Folio, NA-06 có fixLink sang Folio của đơn), nút «Đóng ngày» nằm trong dải trạng thái khi đóng được, tác vụ bảng Vướng là icon. Chưa commit.
- Drift OPEN: 0
- Quyết định chờ coder chốt: 0 (xem [decisions.md](decisions.md))

## Việc kế tiếp

- Khởi động lại API PMS để lối sửa mới, câu báo mang tên module và luật «Sửa ngày» theo ngày hệ thống có hiệu lực (FE đã đọc được bản mới).
- Chờ dev xem hộp xác nhận đóng ngày, hộp xem nhật ký, hộp rà soát trên màn thật (chưa chụp).
- Backlog còn mở đáng làm: MOD-09 chưa đăng ký kiểm GATE-06 (hoá đơn lập sau đóng không chặn Mở lại ngày).
- Xoá bản mẫu `features/sample/night-audit-close-preview` + dòng route sau khi dev đã xem trạng thái xanh.
- (ghi từ 2026-12-01, chưa xác nhận lại) Dev: chạy `sso-080` (nếu chưa) + `2026-12-01_sso-102_night-audit-dot-2.sql`, cấp quyền `NightAudit/CloseDay` · `ReopenDay` · `Detail`; tạo bảng `dbo.NightAuditLog` ở CSDL PMS; thử khoá XLOCK / HOLDLOCK trên SQL Server thật.

## Không đụng

- Lõi `PTCore.*` (`src/Core/**`, `src/Services/**`), FE dùng chung `src/Core/FE/**`, phần mềm khác (`src/Apps/<Mã khác>/**`), module khác — hỏi coder trước.

## Lệnh kiểm nhanh

```
dotnet test {app_tests}/{tests_project}.csproj -c Debug -nodeReuse:false --filter "FullyQualifiedName~PMS"
# {host_project}.exe đang chạy giữ khoá DLL (MSB3027/3021, 0 lỗi C#) ⇒ thay bằng (script do repo phần mềm giữ — `{app_root}` = `src/Apps/<Mã>`, đường dẫn LOGIC; thật = `scripts/gate-be.ps1` ở gốc repo phần mềm; hiện chỉ BDS có): powershell -NoProfile -ExecutionPolicy Bypass -File {app_root}/scripts/gate-be.ps1 -Filter "FullyQualifiedName~PMS"
cd {app_fe} && npm run check && npx tsc -p tsconfig.app.json --noEmit && npx ngc -p tsconfig.app.json --noEmit
# screens-check: chạy từ thư mục LÕI (`_bmad/…` chỉ có ở lõi); `{app_contracts}` = `src/Apps/<Mã>/_contracts` (đường dẫn LOGIC — công cụ tự dịch sang repo phần mềm)
powershell -NoProfile -File _bmad/tests/screens-check.ps1 -Module {app_contracts}/modules/NightAudit
```
