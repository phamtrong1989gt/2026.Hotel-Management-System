# Resume — HotelServiceBinding

> Điểm vào để làm tiếp module **HotelServiceBinding** khi mất phiên. Chuẩn: `_bmad/custom/module-session-standard.md`. File này TỰ LÀM MỚI sau mỗi thay đổi (≤ ~40 dòng).

## ⚠️ Luật vibe (đọc TRƯỚC khi sửa bất cứ thứ gì)

- Vibe = **cùng chuẩn core FE + BE** như mã sinh; dùng lại lõi, cấm viết lại; lõi thiếu → ghi `backlog.md` + hỏi, **không tự vá lõi**.
- Sửa xong **đồng bộ spec** (`api.yaml` / `screens.yaml` / `model.yaml` / `flow.md` / `USAGE.md`) — hoặc `--hotfix` + ghi `drift.md` (hạn 3 ngày).
- **Postflight bắt buộc**: build + test · `/review` (BE) · `/fe-review` + `npm run check` + `tsc` + `ngc` (FE) · `screens-check` (spec) · security / log / perf theo loại. Ghi kết quả vào `history.md` cột `Kiểm` + `fp`.
- **KHÔNG** `git add / commit / push`. Dùng `/vibe` làm điểm vào.

## Mở phiên

1. Đọc [context.md](context.md) + 5 dòng đầu [history.md](history.md) + [drift.md](drift.md) (OPEN) + [decisions.md](decisions.md) (chờ chốt).
2. `node _bmad/tests/module-session-check.mjs --module HotelServiceBinding` — có sửa sau lần kiểm cuối không?
3. `git status --short | head -40` (chỉ quan sát).
4. Báo ≤ 10 dòng: trạng thái, drift, việc kế tiếp. **Chờ coder xác nhận trước khi sửa.**

## Trạng thái hiện tại

- Lần kiểm cuối: 2026-12-14 (VIBE) · `fp` = `a1afbcf5a633b997`
- Đã sinh: spec 4 tệp + PRD · BE (xem module Service) · test 9 ca
- Sửa 2026-12-03 (review đợt 2, A-142; history đã ghi): `ExpectedServiceId` ở Gán / Đổi / Bỏ gán + Serializable + deadlock ⇒ ConcurrentWrite (decisions #5 #6), sso-072 bỏ `Detail` (#7 — RoleAction Detail cũ ĐÃ GỠ trên HMS.SSO dev 2026-12-03, A-142(10)), FE đổi khách sạn khuôn Floor (#8); test BE `HotelServiceBindingStateTests` (6 ca) + node util / wiring
- Sửa 2026-12-03 (rereview đợt 2, A-143): hộp Gán / Đổi trả `[hideSaveNew]` — miễn trừ UL22 (#9); PRD menu «Thiết lập ▸ Dịch vụ và sản phẩm» (sso-096); test bind thật `HotelServiceBindingBindingTests`
- Sửa 2026-12-03 (A-145, review toàn bộ danh mục): hộp Gán / Đổi KHOÁ khi khách sạn thật sự đổi lúc hộp mở — ô Dịch vụ `[disabled]` + `[searchBlocked]` (ngừng gọi tìm với khách sạn cũ), footer chỉ còn Đóng, g-note + toast; hàm thuần `dialogShouldLock` + test util / wiring (#10). Khối gỡ Detail của sso-072 gồm cả HotelServiceBinding (đã gỡ trên dev — chạy lại xoá 0 dòng)
- Drift OPEN: 0
- Quyết định chờ coder chốt: 0 (xem [decisions.md](decisions.md))

## Việc kế tiếp

- 2026-12-13 (decisions #13, A-185): bỏ ô chọn Khách sạn + ẩn cột mã — ĐÃ soi màn thật (ui-snap 20261213-2319, đạt). Còn hai việc ở backlog.md (API SearchHotels hết nơi gọi · mã kỹ thuật còn lộ từ máy chủ).
- 2026-12-13 / 14 (decisions #14, #15): hộp Gán / Đổi chọn bằng bảng, lọc theo tên + loại — đã soi hộp Đổi trên màn thật (ui-snap 20261214-0018, 0024). Chờ dev: khởi động lại API (trần 50 → 500) · thử gõ tên (công cụ chụp không gõ được) · xem hộp Gán.
- Còn từ trước: chưa xem hộp khoá khi đổi khách sạn / chưa thử SQL Server thật (A-145).

## Không đụng

- Lõi `PTCore.*` (`src/Core/**`, `src/Services/**`), FE dùng chung `src/Core/FE/**`, phần mềm khác (`src/Apps/<Mã khác>/**`), module khác — hỏi coder trước.

## Lệnh kiểm nhanh

```
dotnet test {app_tests}/{tests_project}.csproj -c Debug -nodeReuse:false --filter "FullyQualifiedName~PMS"
# {host_project}.exe đang chạy giữ khoá DLL (MSB3027/3021, 0 lỗi C#) ⇒ thay bằng (script do repo phần mềm giữ — `{app_root}` = `src/Apps/<Mã>`, đường dẫn LOGIC; thật = `scripts/gate-be.ps1` ở gốc repo phần mềm; hiện chỉ BDS có): powershell -NoProfile -ExecutionPolicy Bypass -File {app_root}/scripts/gate-be.ps1 -Filter "FullyQualifiedName~PMS"
cd {app_fe} && npm run check && npx tsc -p tsconfig.app.json --noEmit && npx ngc -p tsconfig.app.json --noEmit
# screens-check: chạy từ thư mục LÕI (`_bmad/…` chỉ có ở lõi); `{app_contracts}` = `src/Apps/<Mã>/_contracts` (đường dẫn LOGIC — công cụ tự dịch sang repo phần mềm)
powershell -NoProfile -File _bmad/tests/screens-check.ps1 -Module {app_contracts}/modules/HotelServiceBinding
```
