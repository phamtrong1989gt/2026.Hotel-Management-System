# Resume — TicketPriceForHour

> Điểm vào để làm tiếp module **TicketPriceForHour** khi mất phiên. Chuẩn: `_bmad/custom/module-session-standard.md`. File này TỰ LÀM MỚI sau mỗi thay đổi (≤ ~40 dòng).

## ⚠️ Luật vibe (đọc TRƯỚC khi sửa bất cứ thứ gì)

- Vibe = **cùng chuẩn core FE + BE** như mã sinh; dùng lại lõi, cấm viết lại; lõi thiếu → ghi `backlog.md` + hỏi, **không tự vá lõi**.
- Sửa xong **đồng bộ spec** (`api.yaml` / `screens.yaml` / `model.yaml` / `flow.md` / `USAGE.md`) — hoặc `--hotfix` + ghi `drift.md` (hạn 3 ngày).
- **Postflight bắt buộc**: build + test · `/review` (BE) · `/fe-review` + `npm run check` + `tsc` + `ngc` (FE) · `screens-check` (spec) · security / log / perf theo loại. Ghi kết quả vào `history.md` cột `Kiểm` + `fp`.
- **KHÔNG** `git add / commit / push`. Dùng `/vibe` làm điểm vào.

## Mở phiên

1. Đọc [context.md](context.md) + 5 dòng đầu [history.md](history.md) + [drift.md](drift.md) (OPEN) + [decisions.md](decisions.md) (chờ chốt).
2. `node _bmad/tests/module-session-check.mjs --module TicketPriceForHour` — có sửa sau lần kiểm cuối không?
3. `git status --short | head -40` (chỉ quan sát).
4. Báo ≤ 10 dòng: trạng thái, drift, việc kế tiếp. **Chờ coder xác nhận trước khi sửa.**

## Trạng thái hiện tại

- Lượt VIBE 2026-12-13 (dev chốt): trang 2 cột + `GetBoard` / `SaveTable` / `DeleteTable`, đã gỡ API + hộp cũ + bản mẫu; spec đã đồng bộ (quyết định #44…#49).
- Đã kiểm: BE toàn bộ App.Tests.PMS 4633 / 0 · `ngc` + `tsc` 0 · `screens-check` PASS. `npm run check` còn đỏ 2 cổng của tệp phiên khác (chú thích hàm Reservation, ô Khai báo «Khách giao công an»); ESLint chưa cài.
- Review độc lập BE + FE xong, đã sửa; dòng lịch sử VIBE 2026-12-13 đã ghi. Sau sửa: module + kiến trúc BE 264 / 0, test FE module 68 / 0, `ngc` 0.
- Màn thật đã chụp và thử (tự điền, đổi loại phòng, hỏi bỏ thay đổi); dev chê «giật» + cột loại phòng ⇒ đã sửa (#50, ui-design vòng thật-1), test FE module 46 / 0, `ngc` + `tsc` 0. Lượt sửa này tự kiểm, chưa review độc lập. Chưa bấm Lưu / Xoá thật.
- Lượt 2026-12-13 tiếp (#51): loại phòng thành tab dọc kiểu Folio (ô nhóm đối tác nằm đầu cột), đầu bảng tô màu + viền mảnh, ô giá sai chỉ viền đỏ + câu lỗi ở chân thẻ. Test FE module 48 / 0, `ngc` 0. Tự kiểm, chưa review độc lập.
- Lượt 2026-12-14 (#52): tab phòng chỉ tên + biểu tượng, cột «Số giờ» 84px, màn ≤ 1100px tab thành hàng ngang, ô lọc bỏ dấu *. Đã chụp 1024 / 1366 / 1920 + phòng chưa có giá, bảng mới, tự điền, thêm mốc, hộp Cách tính giờ.
- **Đóng phiên 2026-12-14 (#53)**: review FE độc lập #50…#52 (BLOCK: mở lại trang nhảy sang nhóm đối tác khác) → sửa đủ 7 điểm, chưa review lại lần hai; đã thử lại điểm nặng trên màn thật. Test module (util + wiring) 41 / 0 · `tsc` + `ngc` 0 · `screens-check` PASS. Test FE toàn app bỏ `room-plan-create.test.mjs` (treo): 7068 đạt / 1 đỏ (phiên khác) / 20 bỏ qua. `npm run check` đỏ ở method-docs (Đặt phòng, Kiểm kê); các cổng sau đó chạy riêng đều qua.
- Đã commit (`f37f9df` và lượt #54 sau đó), chưa push. Drift OPEN: 0

## Việc kế tiếp

- Chờ dev xem lại tab loại phòng / bảng giá (#50…#53) và chốt: ô giá sai chỉ viền đỏ, câu lỗi ở chân thẻ (ui-design.md mục 3 — lệch luật chung); dev thử Lưu / Xoá bảng giá trên CSDL dev.
- (2026-12-14, #54) Đọc lại trước khi hỏi bật bảng: đã làm cả hai màn và thử màn thật; phần #54 đã commit, chưa review độc lập.

## Không đụng

- Lõi `PTCore.*` (`src/Core/**`, `src/Services/**`), FE dùng chung `src/Core/FE/**`, phần mềm khác (`src/Apps/<Mã khác>/**`), module khác — hỏi coder trước.

## Lệnh kiểm nhanh

```
dotnet test {app_tests}/{tests_project}.csproj -c Debug -nodeReuse:false --filter "FullyQualifiedName~PMS"
# {host_project}.exe đang chạy giữ khoá DLL (MSB3027/3021, 0 lỗi C#) ⇒ thay bằng (script do repo phần mềm giữ — `{app_root}` = `src/Apps/<Mã>`, đường dẫn LOGIC; thật = `scripts/gate-be.ps1` ở gốc repo phần mềm; hiện chỉ BDS có): powershell -NoProfile -ExecutionPolicy Bypass -File {app_root}/scripts/gate-be.ps1 -Filter "FullyQualifiedName~PMS"
cd {app_fe} && npm run check && npx tsc -p tsconfig.app.json --noEmit && npx ngc -p tsconfig.app.json --noEmit
# screens-check: chạy từ thư mục LÕI (`_bmad/…` chỉ có ở lõi); `{app_contracts}` = `src/Apps/<Mã>/_contracts` (đường dẫn LOGIC — công cụ tự dịch sang repo phần mềm)
powershell -NoProfile -File _bmad/tests/screens-check.ps1 -Module {app_contracts}/modules/TicketPriceForHour
```
