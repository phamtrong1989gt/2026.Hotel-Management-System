# Resume — RoomPlan

> Điểm vào để làm tiếp module **RoomPlan** khi mất phiên. Chuẩn: `_bmad/custom/module-session-standard.md`. File này TỰ LÀM MỚI sau mỗi thay đổi (≤ ~40 dòng).

## ⚠️ Luật vibe (đọc TRƯỚC khi sửa bất cứ thứ gì)

- Vibe = **cùng chuẩn core FE + BE** như mã sinh; dùng lại lõi, cấm viết lại; lõi thiếu → ghi `backlog.md` + hỏi, **không tự vá lõi**.
- Sửa xong **đồng bộ spec** (`api.yaml` / `screens.yaml` / `model.yaml` / `flow.md` / `USAGE.md`) — hoặc `--hotfix` + ghi `drift.md` (hạn 3 ngày).
- **Postflight bắt buộc**: build + test · `/review` (BE) · `/fe-review` + `npm run check` + `tsc` + `ngc` (FE) · `screens-check` (spec) · security / log / perf theo loại. Ghi kết quả vào `history.md` cột `Kiểm` + `fp`.
- **KHÔNG** `git add / commit / push`. Dùng `/vibe` làm điểm vào.

## Mở phiên

1. Đọc [context.md](context.md) + 5 dòng đầu [history.md](history.md) + [drift.md](drift.md) (OPEN) + [decisions.md](decisions.md) (chờ chốt).
2. `node _bmad/tests/module-session-check.mjs --module RoomPlan` — có sửa sau lần kiểm cuối không?
3. `git status --short | head -40` (chỉ quan sát).
4. Báo ≤ 10 dòng: trạng thái, drift, việc kế tiếp. **Chờ coder xác nhận trước khi sửa.**

## Trạng thái hiện tại

- Lần kiểm cuối: 2026-12-09 (FIX) · `fp` = `c32bd362fe2ff947`
- Đã sinh: spec 6 tệp · BE 37 tệp mới (+3 dòng DI PmsModule; 2026-12-06 thêm `GetSummary.DisplayTotals`) · sso-107 · test BE RoomPlan 68 ca · FE `features/main/room-plan` đã chốt UI + chuyển sang màn thật (test FE 140 ca; history dòng VIBE 2026-12-06)
- Drift OPEN: 0
- Quyết định chờ coder chốt: 2 (xem [decisions.md](decisions.md))
- VIBE 2026-12-04 (spec + FE, chưa ghi history — điều phối ghi): decisions #11 ĐỔI = đã chốt — giá tay M5 cần `Reservation/SetManualPrice` (máy chủ chặn MANUAL_PRICE_FORBIDDEN; FE ẩn ô khi thiếu quyền, lỗi về ⇒ câu i18n dưới công tắc); test room-plan util + wiring 25 ca.

## Việc kế tiếp

- **2026-12-09: quét giờ + hộp «Tạo đơn» theo bố cục «Thêm mới» XONG (decisions #27, #28; history có đủ); chưa commit.** DEV thử trên trình duyệt thật: kéo giờ, hộp Tạo đơn vừa khung 1366×768, đóng hộp chưa sửa không hỏi «bỏ thay đổi».
- **2026-12-09: hộp «Chi tiết phòng» theo bản mẫu dev duyệt XONG (decisions #29, ui-design mục 11; spec + FE; rà độc lập, sửa 8/9 điểm nhỏ; history đã ghi, S4 thiếu «review» vì BE không đổi); chưa commit.**
- **2026-12-09: hộp «Cập nhật buồng phòng» theo bản mẫu dev duyệt + sửa hai lỗi lưu XONG (decisions #30, #31 sau rà độc lập, ui-design mục 12; FE + spec; history CHỜ điều phối ghi); chưa commit.**
- **2026-12-09: hộp «Kết quả đặt buồng phòng hàng loạt» theo bản mẫu dev duyệt + sửa lỗi hộp cũ XONG (decisions #32, ui-design mục 13; FE + spec; bản mẫu đã xoá; rà độc lập: 2 blocker + 2 major + 6 minor đã sửa (decisions #33), chờ rà lại; history CHỜ điều phối ghi); chưa commit.**
- Kế tiếp: dev xem hộp Chi tiết phòng, hộp buồng phòng (hai lối mở) và hộp kết quả lô trên trình duyệt thật. Còn mở: bỏ hai endpoint `GetCreateContext` / `SearchPartners` không còn gọi; «Theo giờ» chưa khoá khi khách sạn chưa gán dịch vụ giờ.
- DEV: xem lại popover lọc trạng thái Lịch (backlog).
- Nợ UI mở: UI-05-01-D1 (Shift+mũi tên), UI-05-01-D2 (tách tệp lớn) — xem `backlog.md`; kiểm thật các ca chưa có dữ liệu dev (phòng Hỏng, ERR-DAY, > 50 phòng…).
- #14 (Reservation #115) và #13 (Reservation #110): hộp Tạo đơn M5 đã đủ trong history cũ; decisions #4 chờ coder chốt (Reservation backlog #95 nói đã lỗi thời).

## Không đụng

- Lõi `PTCore.*` (`src/Core/**`, `src/Services/**`), FE dùng chung `src/Core/FE/**`, phần mềm khác (`src/Apps/<Mã khác>/**`), module khác — hỏi coder trước.

## Lệnh kiểm nhanh

```
dotnet test {app_tests}/{tests_project}.csproj -c Debug -nodeReuse:false --filter "FullyQualifiedName~PMS"
# {host_project}.exe đang chạy giữ khoá DLL (MSB3027/3021, 0 lỗi C#) ⇒ thay bằng (script do repo phần mềm giữ — `{app_root}` = `src/Apps/<Mã>`, đường dẫn LOGIC; thật = `scripts/gate-be.ps1` ở gốc repo phần mềm; hiện chỉ BDS có): powershell -NoProfile -ExecutionPolicy Bypass -File {app_root}/scripts/gate-be.ps1 -Filter "FullyQualifiedName~PMS"
cd {app_fe} && npm run check && npx tsc -p tsconfig.app.json --noEmit && npx ngc -p tsconfig.app.json --noEmit
# screens-check: chạy từ thư mục LÕI (`_bmad/…` chỉ có ở lõi); `{app_contracts}` = `src/Apps/<Mã>/_contracts` (đường dẫn LOGIC — công cụ tự dịch sang repo phần mềm)
powershell -NoProfile -File _bmad/tests/screens-check.ps1 -Module {app_contracts}/modules/RoomPlan
```
