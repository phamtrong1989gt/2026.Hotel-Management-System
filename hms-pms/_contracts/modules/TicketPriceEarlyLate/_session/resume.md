# Resume — TicketPriceEarlyLate

> Điểm vào để làm tiếp module **TicketPriceEarlyLate** khi mất phiên. Chuẩn: `_bmad/custom/module-session-standard.md`. File này TỰ LÀM MỚI sau mỗi thay đổi (≤ ~40 dòng).

## ⚠️ Luật vibe (đọc TRƯỚC khi sửa bất cứ thứ gì)

- Vibe = **cùng chuẩn core FE + BE** như mã sinh; dùng lại lõi, cấm viết lại; lõi thiếu → ghi `backlog.md` + hỏi, **không tự vá lõi**.
- Sửa xong **đồng bộ spec** (`api.yaml` / `screens.yaml` / `model.yaml` / `flow.md` / `USAGE.md`) — hoặc `--hotfix` + ghi `drift.md` (hạn 3 ngày).
- **Postflight bắt buộc**: build + test · `/review` (BE) · `/fe-review` + `npm run check` + `tsc` + `ngc` (FE) · `screens-check` (spec) · security / log / perf theo loại. Ghi kết quả vào `history.md` cột `Kiểm` + `fp`.
- **KHÔNG** `git add / commit / push`. Dùng `/vibe` làm điểm vào.

## Mở phiên

1. Đọc [context.md](context.md) + 5 dòng đầu [history.md](history.md) + [drift.md](drift.md) (OPEN) + [decisions.md](decisions.md) (chờ chốt).
2. `node _bmad/tests/module-session-check.mjs --module TicketPriceEarlyLate` — có sửa sau lần kiểm cuối không?
3. `git status --short | head -40` (chỉ quan sát).
4. Báo ≤ 10 dòng: trạng thái, drift, việc kế tiếp. **Chờ coder xác nhận trước khi sửa.**

## Trạng thái hiện tại

- Dòng lịch sử cuối: 2026-12-03 (FIX, A-143) — `fp` xem cột `fp` của [history.md](history.md).
- Đã sinh: spec 6 tệp · 17 endpoint · FE 13 tệp + route · script sso-085 (đã chạy trên HMS.SSO, cấp quyền bằng sso-086).
- Hàm dùng chung với giá theo giờ: `Application/RatePriceRules.cs`, `Application/RatePriceChangeLog.cs`; test dùng chung `TicketPriceForHour/TicketPriceReferenceReadProbe.cs`, `TicketPriceDeadlockInterceptor.cs`.
- Lượt FIX A-145 (2026-12-03, Lô 9) ĐÃ LÀM, chờ review + dòng lịch sử của điều phối: lô Xoá từ chối dòng bằng `BatchRowException` (bỏ từ điển `raced`); Thêm tiêu đề đọc lại loại phòng / nhóm TRONG giao dịch Serializable, bế tắc ⇒ CONCURRENT_WRITE (decisions #33–#34; test `TicketPriceEarlyLateCreateRecheckTests`).
- Drift OPEN: 0
- Quyết định chờ coder chốt: 0 (xem [decisions.md](decisions.md))

## Việc kế tiếp

- Điều phối: review lượt A-145 → ghi dòng lịch sử FIX. Coder xem màn trên trình duyệt; kiểm Serializable / bế tắc trên SQL Server thật.

## Không đụng

- Lõi `PTCore.*` (`src/Core/**`, `src/Services/**`), FE dùng chung `src/Core/FE/**`, phần mềm khác (`src/Apps/<Mã khác>/**`), module khác — hỏi coder trước.

## Lệnh kiểm nhanh

```
dotnet test {app_tests}/{tests_project}.csproj -c Debug -nodeReuse:false --filter "FullyQualifiedName~PMS"
# {host_project}.exe đang chạy giữ khoá DLL (MSB3027/3021, 0 lỗi C#) ⇒ thay bằng (script do repo phần mềm giữ — `{app_root}` = `src/Apps/<Mã>`, đường dẫn LOGIC; thật = `scripts/gate-be.ps1` ở gốc repo phần mềm; hiện chỉ BDS có): powershell -NoProfile -ExecutionPolicy Bypass -File {app_root}/scripts/gate-be.ps1 -Filter "FullyQualifiedName~PMS"
cd {app_fe} && npm run check && npx tsc -p tsconfig.app.json --noEmit && npx ngc -p tsconfig.app.json --noEmit
# screens-check: chạy từ thư mục LÕI (`_bmad/…` chỉ có ở lõi); `{app_contracts}` = `src/Apps/<Mã>/_contracts` (đường dẫn LOGIC — công cụ tự dịch sang repo phần mềm)
powershell -NoProfile -File _bmad/tests/screens-check.ps1 -Module {app_contracts}/modules/TicketPriceEarlyLate
```
