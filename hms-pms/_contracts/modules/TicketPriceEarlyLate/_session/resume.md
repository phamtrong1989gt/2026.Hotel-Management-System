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

- Dòng lịch sử cuối: 2026-12-14 (VIBE, màn một trang) — `fp` xem cột `fp` của [history.md](history.md).
- Hiện có: 3 action (GetBoard · SaveTable · DeleteTable) · trang hai cột `features/main/ticket-price-early-late/` · spec đồng bộ. Bản thiết kế đã chốt: `ui-design.md`.
- Đã commit 2026-12-14: 7283f21 (đã push). API PMS chạy bản dựng từ trước 7283f21 thì khởi động lại trước khi thử màn.
- Hàm dùng chung với giá theo giờ: `Application/RatePriceRules.cs`, `Application/RatePriceChangeLog.cs`, `features/shared/rate-price.util.ts`; test dùng chung `TicketPriceForHour/TicketPriceReferenceReadProbe.cs`, `TicketPriceDeadlockInterceptor.cs`, `TicketPriceForHourRaceInterceptor.cs`, `TicketPriceForHourIsolationRecorder.cs`.
- Drift OPEN: 0
- Quyết định chờ coder chốt: 0 (xem [decisions.md](decisions.md))

## Việc kế tiếp

- Giao diện: dev chốt trên màn thật 2026-12-14, nợ UI/UX đã đóng (D-73).
- Tranh chấp trên SQL Server thật 2026-12-17: đã sửa (bế tắc thì máy chủ tự chạy lại, decisions #45), thử lại đạt. Còn «Giá theo giờ» chưa thử (xem `backlog.md`).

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
