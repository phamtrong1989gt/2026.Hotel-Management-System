# Resume — TicketPriceForDay

> Điểm vào để làm tiếp module **TicketPriceForDay** khi mất phiên. Chuẩn: `_bmad/custom/module-session-standard.md`. File này TỰ LÀM MỚI sau mỗi thay đổi (≤ ~40 dòng).

## ⚠️ Luật vibe (đọc TRƯỚC khi sửa bất cứ thứ gì)

- Vibe = **cùng chuẩn core FE + BE** như mã sinh; dùng lại lõi, cấm viết lại; lõi thiếu → ghi `backlog.md` + hỏi, **không tự vá lõi**.
- Sửa xong **đồng bộ spec** (`api.yaml` / `screens.yaml` / `model.yaml` / `flow.md` / `USAGE.md`) — hoặc `--hotfix` + ghi `drift.md` (hạn 3 ngày).
- **Postflight bắt buộc**: build + test · `/review` (BE) · `/fe-review` + `npm run check` + `tsc` + `ngc` (FE) · `screens-check` (spec) · security / log / perf theo loại. Ghi kết quả vào `history.md` cột `Kiểm` + `fp`.
- **KHÔNG** `git add / commit / push`. Dùng `/vibe` làm điểm vào.

## Mở phiên

1. Đọc [context.md](context.md) + 5 dòng đầu [history.md](history.md) + [drift.md](drift.md) (OPEN) + [decisions.md](decisions.md) (chờ chốt).
2. `node _bmad/tests/module-session-check.mjs --module TicketPriceForDay` — có sửa sau lần kiểm cuối không?
3. `git status --short | head -40` (chỉ quan sát).
4. Báo ≤ 10 dòng: trạng thái, drift, việc kế tiếp. **Chờ coder xác nhận trước khi sửa.**

## Trạng thái hiện tại

- Dòng lịch sử cuối: 2026-12-13 (VIBE, rà soát độc lập) — `fp` xem cột `fp` của [history.md](history.md).
- Đã sinh: spec 5 tệp · BE · FE 10 tệp · script sso-083 (đã chạy trên HMS.SSO, cấp quyền bằng sso-086; nhóm hai vùng A-140 C1).
- Đã làm và đã review: VIBE R-04-01-51 (từ chối cả lệnh khi gửi loại phòng đã ngừng), A-142 (bế tắc ⇒ ConcurrentWrite, giữ ReadCommitted — decisions #15; hộp Sao chép chặn đổi khách sạn — #17).
- Đã làm và đã review 2026-12-13: A-145 (đổi khách sạn) và đợt thiết kế lại #20…#34; rà soát độc lập báo 1 lỗi chặn (giá sai không đỏ), đã sửa cùng các lỗi nhỏ (#35…#37).
- Drift OPEN: 0
- Quyết định chờ coder chốt: 0 (xem [decisions.md](decisions.md))

## Việc kế tiếp

- (2026-12-24, ĐỢT REVIEW UX cụm H — CHỈ FE, ĐÃ SỬA, CHỜ điều phối ghi history) Đợt review UX 2026-12-24 (cụm H): trackBy hộp sao chép giá, chính tả «Xoá lọc». Spec đã theo mã (screens.yaml / ui-design / ui-debt / decisions #mới). Ghi chú: CHỈ FE, không đổi nghiệp vụ / BE / API; module-session-check FAIL S5 là đúng tới khi điều phối ghi history.
- MODULE ĐÃ ĐÓNG 2026-12-13 (đã commit, chưa push; `git log` lọc TicketPriceForDay). Sau đóng còn thêm #38 (xoá giá kiểm số ô).
- API dev 5701 đã khởi động lại 2026-12-13 10:52 ⇒ đang chạy luật xoá #38.
- Chưa chụp kiểm bằng ui-snap bản cuối (thanh một hàng, hộp sao chép, ô giá sai) — dev xem trên màn thật.
- Còn treo, dev chưa chốt: biểu tượng ở ô bất thường; ô Loại phòng ghi «Tất cả (n)».
- Ngoài module (chưa làm): chữ «Nhóm nguồn khách» còn ở Partner, Customer, báo cáo, giá theo giờ, phụ phí sớm / muộn và tệp mẫu nhập Excel Đối tác; `ct-money` của lõi không nhận `aria-label` (ui-debt.md).

## Không đụng

- Lõi `PTCore.*` (`src/Core/**`, `src/Services/**`), FE dùng chung `src/Core/FE/**`, phần mềm khác (`src/Apps/<Mã khác>/**`), module khác — hỏi coder trước.

## Lệnh kiểm nhanh

```
dotnet test {app_tests}/{tests_project}.csproj -c Debug -nodeReuse:false --filter "FullyQualifiedName~PMS"
# {host_project}.exe đang chạy giữ khoá DLL (MSB3027/3021, 0 lỗi C#) ⇒ thay bằng (script do repo phần mềm giữ — `{app_root}` = `src/Apps/<Mã>`, đường dẫn LOGIC; thật = `scripts/gate-be.ps1` ở gốc repo phần mềm; hiện chỉ BDS có): powershell -NoProfile -ExecutionPolicy Bypass -File {app_root}/scripts/gate-be.ps1 -Filter "FullyQualifiedName~PMS"
cd {app_fe} && npm run check && npx tsc -p tsconfig.app.json --noEmit && npx ngc -p tsconfig.app.json --noEmit
# screens-check: chạy từ thư mục LÕI (`_bmad/…` chỉ có ở lõi); `{app_contracts}` = `src/Apps/<Mã>/_contracts` (đường dẫn LOGIC — công cụ tự dịch sang repo phần mềm)
powershell -NoProfile -File _bmad/tests/screens-check.ps1 -Module {app_contracts}/modules/TicketPriceForDay
```
