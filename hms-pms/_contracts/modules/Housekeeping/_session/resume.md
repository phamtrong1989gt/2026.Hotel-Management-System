# Resume — Housekeeping

> Điểm vào để làm tiếp module **Housekeeping** khi mất phiên. Chuẩn: `_bmad/custom/module-session-standard.md`. File này TỰ LÀM MỚI sau mỗi thay đổi (≤ ~40 dòng).

## ⚠️ Luật vibe (đọc TRƯỚC khi sửa bất cứ thứ gì)

- Vibe = **cùng chuẩn core FE + BE** như mã sinh; dùng lại lõi, cấm viết lại; lõi thiếu → ghi `backlog.md` + hỏi, **không tự vá lõi**.
- Sửa xong **đồng bộ spec** (`api.yaml` / `screens.yaml` / `model.yaml` / `flow.md` / `USAGE.md`) — hoặc `--hotfix` + ghi `drift.md` (hạn 3 ngày).
- **Postflight bắt buộc**: build + test · `/review` (BE) · `/fe-review` + `npm run check` + `tsc` + `ngc` (FE) · `screens-check` (spec) · security / log / perf theo loại. Ghi kết quả vào `history.md` cột `Kiểm` + `fp`.
- **KHÔNG** `git add / commit / push`. Dùng `/vibe` làm điểm vào.

## Mở phiên

1. Đọc [context.md](context.md) + 5 dòng đầu [history.md](history.md) + [drift.md](drift.md) (OPEN) + [decisions.md](decisions.md) (chờ chốt).
2. `node _bmad/tests/module-session-check.mjs --module Housekeeping` — có sửa sau lần kiểm cuối không?
3. `git status --short | head -40` (chỉ quan sát).
4. Báo ≤ 10 dòng: trạng thái, drift, việc kế tiếp. **Chờ coder xác nhận trước khi sửa.**

## Trạng thái hiện tại

- Lần kiểm cuối: 2026-12-24 (VIBE) · `fp` = `acef72d43f462306`
- Đã sinh: spec 6 tệp · BE 45 tệp (+ 2 tệp nối) · FE 11 tệp (+ route) · test BE 16 tệp · test FE housekeeping-* 97 ca (2026-12-11) · SQL sso-105
- Drift OPEN: 0
- Quyết định chờ coder chốt: 2 (xem [decisions.md](decisions.md))

## Việc kế tiếp

- (VIBE + FIX 2026-12-11, decisions #25) XONG, CHƯA commit; chờ dev xem. Đã chạy thật: «Bộ lọc nâng cao» lọc Loại phòng = Deluxe còn 5/20 phòng; ô lọc cột Loại phòng, Tầng mở đủ danh sách. Test BE Housekeeping 112/112, FE 97/97. Cổng FE còn đỏ ở Folio / ngày hệ thống (không do lượt này).
- (FIX 2026-12-09, decisions #18–#20) Hộp lô (mã yêu cầu theo nội dung, mất phản hồi, phòng đã đổi sau lô, thông báo lỗi) và hộp sửa một phòng (không đè ghi chú, «Lưu» giữ hộp đúng): rà độc lập hai lượt, đã sửa; ĐÃ COMMIT `be7ae23` (đã lên origin).
- (FIX 2026-12-09 vòng 2, decisions #21, A-162) Rà theo yêu cầu + ca biên rồi sửa 3 lỗi: bấm đúp «Tiếp tục» một hộp xác nhận; chưa có ngày hệ thống thì «Xác nhận» khoá kèm lý do; nút MỚI «Tải lại kết quả» (chỉ đọc) khi lô lớn còn «Đang chạy» (backlog #14). Rà lại: PASS-WITH-WARN (0 blocker, 0 major, 5 minor → backlog). ĐÃ COMMIT `c88284e` (đã lên origin). CHƯA xem trên trình duyệt thật, chưa thử cổng 504 thật.
- (VIBE 2026-12-09, decisions #23, A-163; dev «ok làm 4 điểm backlog đó đi») XONG, ĐÃ COMMIT `9f81ad4` (đã lên origin): dòng tóm tắt lô ghi đối tượng `Housekeeping` / Id `BatchOperation:{Id lô}` (hiện trong Lịch sử); máy chủ từ chối `REQUEST_ID_CONFLICT` (so đích + tập phòng, không so ngày); `ExpectedDate` giữ lúc MỞ hộp + dòng «Ngày hệ thống»; nút «Gỡ lô kẹt và chạy tiếp» (sau «Tải lại kết quả» vẫn Đang chạy), kẹt theo nhịp lớn nhất của cả ý định, dòng chưa chạy mà phòng không còn ⇒ Bỏ qua NOT_FOUND. Rà độc lập 2 lượt: BE PASS, FE PASS. CHƯA xem trình duyệt thật, chưa CSDL thật, chưa thử cổng 504.
- Còn mở (backlog): PHIẾU Room — `RoomReferenceCounter` thiếu `BatchOperationItem`, dòng Lỗi thường của phòng đã xoá kẹt `ITEMS_INCOMPLETE` ở «Thử lại» (chờ dev); các ca biên nhỏ của lô kẹt; lỗi 500 → trang /error của lõi (phiếu lõi, chờ dev); UL27 cũ ở `housekeeping.component.ts:49` (cột `housekeepingStatus` khai width tay).
- (RoomPlan 2026-12-06) Sơ đồ phòng đã gọi API Housekeeping ở màn thật; chỉ cần nhớ báo RoomPlan khi đổi QuickUpdate / BatchUpdate / BatchRetry / BatchResume.
- Review độc lập (`pt-rev`) rồi điều phối ghi dòng GEN; nối bên nhận EV-27 khi #28 phát (backlog).
- Review UX 2026-12-24 (dev chốt, cụm F): hộp lô bỏ cột Lô / mã thô, bảng dense + trackBy, hộp Cập nhật không nháy — xem decisions #27; chưa xem trên trình duyệt.

## Không đụng

- Lõi `PTCore.*` (`src/Core/**`, `src/Services/**`), FE dùng chung `src/Core/FE/**`, phần mềm khác (`src/Apps/<Mã khác>/**`), module khác — hỏi coder trước.

## Lệnh kiểm nhanh

```
dotnet test {app_tests}/{tests_project}.csproj -c Debug -nodeReuse:false --filter "FullyQualifiedName~PMS"
# {host_project}.exe đang chạy giữ khoá DLL (MSB3027/3021, 0 lỗi C#) ⇒ thay bằng (script do repo phần mềm giữ — `{app_root}` = `src/Apps/<Mã>`, đường dẫn LOGIC; thật = `scripts/gate-be.ps1` ở gốc repo phần mềm; hiện chỉ BDS có): powershell -NoProfile -ExecutionPolicy Bypass -File {app_root}/scripts/gate-be.ps1 -Filter "FullyQualifiedName~PMS"
cd {app_fe} && npm run check && npx tsc -p tsconfig.app.json --noEmit && npx ngc -p tsconfig.app.json --noEmit
# screens-check: chạy từ thư mục LÕI (`_bmad/…` chỉ có ở lõi); `{app_contracts}` = `src/Apps/<Mã>/_contracts` (đường dẫn LOGIC — công cụ tự dịch sang repo phần mềm)
powershell -NoProfile -File _bmad/tests/screens-check.ps1 -Module {app_contracts}/modules/Housekeeping
```
