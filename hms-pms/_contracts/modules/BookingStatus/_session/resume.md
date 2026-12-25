# Resume — BookingStatus

> Điểm vào để làm tiếp module **BookingStatus** khi mất phiên. Chuẩn: `_bmad/custom/module-session-standard.md`. File này TỰ LÀM MỚI sau mỗi thay đổi (≤ ~40 dòng).

## ⚠️ Luật vibe (đọc TRƯỚC khi sửa bất cứ thứ gì)

- Vibe = **cùng chuẩn core FE + BE** như mã sinh; dùng lại lõi, cấm viết lại; lõi thiếu → ghi `backlog.md` + hỏi, **không tự vá lõi**.
- Sửa xong **đồng bộ spec** (`api.yaml` / `screens.yaml` / `model.yaml` / `flow.md` / `USAGE.md`) — hoặc `--hotfix` + ghi `drift.md` (hạn 3 ngày).
- **Postflight bắt buộc**: build + test · `/review` (BE) · `/fe-review` + `npm run check` + `tsc` + `ngc` (FE) · `screens-check` (spec) · security / log / perf theo loại. Ghi kết quả vào `history.md` cột `Kiểm` + `fp`.
- **KHÔNG** `git add / commit / push`. Dùng `/vibe` làm điểm vào.

## Mở phiên

1. Đọc [context.md](context.md) + 5 dòng đầu [history.md](history.md) + [drift.md](drift.md) (OPEN) + [decisions.md](decisions.md) (chờ chốt).
2. `node _bmad/tests/module-session-check.mjs --module BookingStatus` — có sửa sau lần kiểm cuối không?
3. `git status --short | head -40` (chỉ quan sát).
4. Báo ≤ 10 dòng: trạng thái, drift, việc kế tiếp. **Chờ coder xác nhận trước khi sửa.**

## Trạng thái hiện tại

- Lần kiểm cuối (history): 2026-12-02 (FIX) · `fp` = `2cdd1149a804420b` — lượt A-145 (2026-12-03) CHƯA có dòng history (điều phối ghi sau review) ⇒ `module-session-check` S5 đỏ là đúng tới lúc đó.
- Đã có: spec (PRD v2 + module / model / api / screens.yaml) + BE (`BookingStatusService` theo khách sạn, lô Bật / Tắt / Xoá, Xuất / Nhập Excel) + script SSO `sso-060` (Index · Edit · Delete · Export) + FE (`features/main/booking-status`, M1–M6) + test BE (quyền, phạm vi, mốc, nhật ký, lô Xoá Serializable, «Lưu» giữ hộp, xoá 1205, tranh chấp trùng ⇒ field) + test FE (`booking-status-context`, `catalog-edit-stamp`).
- Chuẩn đã áp: A-140 · A-142 · A-145 (2026-12-03, Lô 1): spec theo A-107 (khách sạn mới nạp 14 nguồn chuẩn), PRD bỏ Detail, M3 / M4 qua helper lõi `createCountConfirm`, trùng chỉ mục khi tranh chấp trả field; decisions #16 ĐÓNG (`Reservation` đã `IHotelScoped`) — decisions #20.
- 2026-12-24 (review UX cụm A, chỉ FE): D13 trạng thái pill «Sử dụng / Ngừng sử dụng», ẩn «Ngày tạo / Ngày sửa», «Lịch sử» nút thẳng; S6 `patchDtoOnce`; S11 chính tả — xem decisions #23. History: điều phối ghi sau review (S5 FAIL dự kiến).
- Drift OPEN: 0
- Quyết định chờ coder chốt: 7 (xem [decisions.md](decisions.md))

## Việc kế tiếp

- Điều phối: review lượt A-145 rồi ghi dòng history. Dev: chốt các điểm chờ ở `decisions.md` (review 2026-12-03 nêu #5, #6, #7, #9, #11, #12, #19); tự dựng FE và xem M1–M6 bằng mắt. Backlog: [backlog.md](backlog.md).

## Không đụng

- Lõi `PTCore.*` (`src/Core/**`, `src/Services/**`), FE dùng chung `src/Core/FE/**`, phần mềm khác (`src/Apps/<Mã khác>/**`), module khác — hỏi coder trước.

## Lệnh kiểm nhanh

```
dotnet test {app_tests}/{tests_project}.csproj -c Debug -nodeReuse:false --filter "FullyQualifiedName~PMS"
# {host_project}.exe đang chạy giữ khoá DLL (MSB3027/3021, 0 lỗi C#) ⇒ thay bằng (script do repo phần mềm giữ — `{app_root}` = `src/Apps/<Mã>`, đường dẫn LOGIC; thật = `scripts/gate-be.ps1` ở gốc repo phần mềm; hiện chỉ BDS có): powershell -NoProfile -ExecutionPolicy Bypass -File {app_root}/scripts/gate-be.ps1 -Filter "FullyQualifiedName~PMS"
cd {app_fe} && npm run check && npx tsc -p tsconfig.app.json --noEmit && npx ngc -p tsconfig.app.json --noEmit
# screens-check: chạy từ thư mục LÕI (`_bmad/…` chỉ có ở lõi); `{app_contracts}` = `src/Apps/<Mã>/_contracts` (đường dẫn LOGIC — công cụ tự dịch sang repo phần mềm)
powershell -NoProfile -File _bmad/tests/screens-check.ps1 -Module {app_contracts}/modules/BookingStatus
```
