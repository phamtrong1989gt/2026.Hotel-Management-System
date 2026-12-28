# Resume — Partner

> Điểm vào để làm tiếp module **Partner** khi mất phiên. Chuẩn: `_bmad/custom/module-session-standard.md`. File này TỰ LÀM MỚI sau mỗi thay đổi (≤ ~40 dòng).

## ⚠️ Luật vibe (đọc TRƯỚC khi sửa bất cứ thứ gì)

- Vibe = **cùng chuẩn core FE + BE** như mã sinh; dùng lại lõi, cấm viết lại; lõi thiếu → ghi `backlog.md` + hỏi, **không tự vá lõi**.
- Sửa xong **đồng bộ spec** (`api.yaml` / `screens.yaml` / `model.yaml` / `flow.md` / `USAGE.md`) — hoặc `--hotfix` + ghi `drift.md` (hạn 3 ngày).
- **Postflight bắt buộc**: build + test · `/review` (BE) · `/fe-review` + `npm run check` + `tsc` + `ngc` (FE) · `screens-check` (spec) · security / log / perf theo loại. Ghi kết quả vào `history.md` cột `Kiểm` + `fp`.
- **KHÔNG** `git add / commit / push`. Dùng `/vibe` làm điểm vào.

## Mở phiên

1. Đọc [context.md](context.md) + 5 dòng đầu [history.md](history.md) + [drift.md](drift.md) (OPEN) + [decisions.md](decisions.md) (chờ chốt).
2. `node _bmad/tests/module-session-check.mjs --module Partner` — có sửa sau lần kiểm cuối không?
3. `git status --short | head -40` (chỉ quan sát).
4. Báo ≤ 10 dòng: trạng thái, drift, việc kế tiếp. **Chờ coder xác nhận trước khi sửa.**

## Trạng thái hiện tại

- 2026-12-11 (VIBE): bỏ cột / ô lọc «Khách sạn» và đường xem khách sạn khác (decisions mới nhất); máy chủ không đổi — màn chỉ còn khách sạn của vai trò.
- Lần kiểm cuối: 2026-12-28 (VIBE) · `fp` = `5a8b6e54e7fed928`
- Đã sinh (2026-11-26): spec 5 tệp · BE `Partner` 18 endpoint · script SSO `sso-079` · test 7 ca (`Modules/Partner`) · FE `features/main/partner` + 31 ca test node (`partner.util` 18 · `partner.wiring` 13)
- Sửa 2026-12-03 (FIX, đợt rà danh mục 2 — dev chốt theo đề xuất reviewer, A-142; CHƯA có dòng history — điều phối ghi sau review): khoá lạc quan Sửa (A-140 C2 / A-141), Xoá đơn + Xoá lô SERIALIZABLE, `MapFailure` ba lô, `Next(ctx.Now)`, đọc chéo trần 1000, FE `hotelTurn` / `sameTurn` / `hotelChanged` + cột Trạng thái độ rộng chuẩn, sso-079 bỏ `Detail`; test `PartnerStampAndIsolationTests` (decisions #25–#29)
- Sửa 2026-12-03 (FIX A-145, review toàn bộ danh mục Lô 9 — CHƯA có dòng history, điều phối ghi): Thêm / Sửa đối tác đọc lại nhóm (còn, cùng khách sạn, Sử dụng khi Thêm / đổi nhóm) TRONG giao dịch ghi SERIALIZABLE (`ReloadWritableGroupAsync`) + Thêm bắt bế tắc 1205 ⇒ `ConcurrentWrite`; test `PartnerGroupRereadInWriteTests` (decisions #31)
- Drift OPEN: 0
- Quyết định chờ coder chốt: 0 (xem [decisions.md](decisions.md))

## Việc kế tiếp

- 2026-12-28 (A-243): chỉ xem được đối tác của khách sạn khác mà người dùng có vai trò (decisions #39); giao diện không đổi.
- (2026-12-24, ĐỢT REVIEW UX cụm H — CHỈ FE, ĐÃ SỬA, CHỜ điều phối ghi history) Đợt review UX 2026-12-24 (cụm H): «Lịch sử» hiện thẳng, pill trạng thái, bảng trùng đối tác gọn + trackBy. Spec đã theo mã (screens.yaml / ui-design / ui-debt / decisions #mới). Ghi chú: CHỈ FE, không đổi nghiệp vụ / BE / API; module-session-check FAIL S5 là đúng tới khi điều phối ghi history.
- Điều phối: review độc lập lượt 2026-12-03 (A-142 + A-145) + gate toàn bộ rồi ghi dòng history; gỡ dòng `Partner/Detail` trên CSDL SSO (khối «Gỡ Detail thừa» cuối sso-079 — agent không chạy SQL).
- Dev: cấp quyền `Partner/*` và xem màn trên trình duyệt (khoá lạc quan: mở hộp Sửa, Ngừng hàng loạt ở tab khác, Lưu ⇒ phải báo «đã được người khác thay đổi» và nạp lại).

## Không đụng

- Lõi `PTCore.*` (`src/Core/**`, `src/Services/**`), FE dùng chung `src/Core/FE/**`, phần mềm khác (`src/Apps/<Mã khác>/**`), module khác — hỏi coder trước.

## Lệnh kiểm nhanh

```
dotnet test {app_tests}/{tests_project}.csproj -c Debug -nodeReuse:false --filter "FullyQualifiedName~PMS"
# {host_project}.exe đang chạy giữ khoá DLL (MSB3027/3021, 0 lỗi C#) ⇒ thay bằng (script do repo phần mềm giữ — `{app_root}` = `src/Apps/<Mã>`, đường dẫn LOGIC; thật = `scripts/gate-be.ps1` ở gốc repo phần mềm; hiện chỉ BDS có): powershell -NoProfile -ExecutionPolicy Bypass -File {app_root}/scripts/gate-be.ps1 -Filter "FullyQualifiedName~PMS"
cd {app_fe} && npm run check && npx tsc -p tsconfig.app.json --noEmit && npx ngc -p tsconfig.app.json --noEmit
# screens-check: chạy từ thư mục LÕI (`_bmad/…` chỉ có ở lõi); `{app_contracts}` = `src/Apps/<Mã>/_contracts` (đường dẫn LOGIC — công cụ tự dịch sang repo phần mềm)
powershell -NoProfile -File _bmad/tests/screens-check.ps1 -Module {app_contracts}/modules/Partner
```
