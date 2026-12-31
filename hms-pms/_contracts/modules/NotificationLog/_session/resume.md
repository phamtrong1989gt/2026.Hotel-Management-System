# Resume — NotificationLog

> Điểm vào để làm tiếp module **NotificationLog** khi mất phiên. Chuẩn: `_bmad/custom/module-session-standard.md`. File này TỰ LÀM MỚI sau mỗi thay đổi (≤ ~40 dòng).

## ⚠️ Luật vibe (đọc TRƯỚC khi sửa bất cứ thứ gì)

- Vibe = **cùng chuẩn core FE + BE** như mã sinh; dùng lại lõi, cấm viết lại; lõi thiếu → ghi `backlog.md` + hỏi, **không tự vá lõi**.
- Sửa xong **đồng bộ spec** (`api.yaml` / `screens.yaml` / `model.yaml` / `flow.md` / `USAGE.md`) — hoặc `--hotfix` + ghi `drift.md` (hạn 3 ngày).
- **Postflight bắt buộc**: build + test · `/review` (BE) · `/fe-review` + `npm run check` + `tsc` + `ngc` (FE) · `screens-check` (spec) · security / log / perf theo loại. Ghi kết quả vào `history.md` cột `Kiểm` + `fp`.
- **KHÔNG** `git add / commit / push`. Dùng `/vibe` làm điểm vào.

## Mở phiên

1. Đọc [context.md](context.md) + 5 dòng đầu [history.md](history.md) + [drift.md](drift.md) (OPEN) + [decisions.md](decisions.md) (chờ chốt).
2. `node _bmad/tests/module-session-check.mjs --module NotificationLog` — có sửa sau lần kiểm cuối không?
3. `git status --short | head -40` (chỉ quan sát).
4. Báo ≤ 10 dòng: trạng thái, drift, việc kế tiếp. **Chờ coder xác nhận trước khi sửa.**

## Trạng thái hiện tại

- Lần kiểm cuối: 2026-12-31 (VIBE) · `fp` = `2e41b86d51067b19`
- Đã sinh: spec 6 tệp · BE 73 tệp mới + 4 sửa · test gate 39 ca · SQL 2 (gen #45 lượt 1, 2026-12-03)
- Drift OPEN: 2
- Quyết định chờ coder chốt: 4 (xem [decisions.md](decisions.md))

## Việc kế tiếp

- 2026-12-28 (A-243): Quản trị viên đã có đủ bảy quyền của màn (decisions #30, `sso-145`); máy khác chạy script này sau `sso-120`.
- (2026-12-24) Sau review độc lập (R8): hộp chi tiết báo `onChanged` ngay khi gửi lại xong ⇒ lưới nạp lại cả khi đóng bằng Esc / bấm ra ngoài (trước đó trả `undefined` nên lưới đứng yên). Test hành vi + đột biến: `notification-log-reload-1224.test.mjs`. Chưa ghi history (điều phối ghi sau review).
- (2026-12-24) Đợt review UX: hộp chi tiết bỏ «#id», dòng liên kết ghi «Thời điểm · Kênh», nhóm «Chi tiết kỹ thuật» đóng sẵn; hộp chỉ xem đóng bằng Esc.
- Chạy script nới CHECK lý do + sso-120; cấu hình tài khoản job; FE lượt 2 (pt-dev #2).

## Không đụng

- Lõi `PTCore.*` (`src/Core/**`, `src/Services/**`), FE dùng chung `src/Core/FE/**`, phần mềm khác (`src/Apps/<Mã khác>/**`), module khác — hỏi coder trước.

## Lệnh kiểm nhanh

```
dotnet test {app_tests}/{tests_project}.csproj -c Debug -nodeReuse:false --filter "FullyQualifiedName~PMS"
# {host_project}.exe đang chạy giữ khoá DLL (MSB3027/3021, 0 lỗi C#) ⇒ thay bằng (script do repo phần mềm giữ — `{app_root}` = `src/Apps/<Mã>`, đường dẫn LOGIC; thật = `scripts/gate-be.ps1` ở gốc repo phần mềm; hiện chỉ BDS có): powershell -NoProfile -ExecutionPolicy Bypass -File {app_root}/scripts/gate-be.ps1 -Filter "FullyQualifiedName~PMS"
cd {app_fe} && npm run check && npx tsc -p tsconfig.app.json --noEmit && npx ngc -p tsconfig.app.json --noEmit
# screens-check: chạy từ thư mục LÕI (`_bmad/…` chỉ có ở lõi); `{app_contracts}` = `src/Apps/<Mã>/_contracts` (đường dẫn LOGIC — công cụ tự dịch sang repo phần mềm)
powershell -NoProfile -File _bmad/tests/screens-check.ps1 -Module {app_contracts}/modules/NotificationLog
```
