# Resume — OperationsReport

> Điểm vào để làm tiếp module **OperationsReport** khi mất phiên. Chuẩn: `_bmad/custom/module-session-standard.md`. File này TỰ LÀM MỚI sau mỗi thay đổi (≤ ~40 dòng).

## ⚠️ Luật vibe (đọc TRƯỚC khi sửa bất cứ thứ gì)

- Vibe = **cùng chuẩn core FE + BE** như mã sinh; dùng lại lõi, cấm viết lại; lõi thiếu → ghi `backlog.md` + hỏi, **không tự vá lõi**.
- Sửa xong **đồng bộ spec** (`api.yaml` / `screens.yaml` / `model.yaml` / `flow.md` / `USAGE.md`) — hoặc `--hotfix` + ghi `drift.md` (hạn 3 ngày).
- **Postflight bắt buộc**: build + test · `/review` (BE) · `/fe-review` + `npm run check` + `tsc` + `ngc` (FE) · `screens-check` (spec) · security / log / perf theo loại. Ghi kết quả vào `history.md` cột `Kiểm` + `fp`.
- **KHÔNG** `git add / commit / push`. Dùng `/vibe` làm điểm vào.

## Mở phiên

1. Đọc [context.md](context.md) + 5 dòng đầu [history.md](history.md) + [drift.md](drift.md) (OPEN) + [decisions.md](decisions.md) (chờ chốt).
2. `node _bmad/tests/module-session-check.mjs --module OperationsReport` — có sửa sau lần kiểm cuối không?
3. `git status --short | head -40` (chỉ quan sát).
4. Báo ≤ 10 dòng: trạng thái, drift, việc kế tiếp. **Chờ coder xác nhận trước khi sửa.**

## Trạng thái hiện tại

- Lần kiểm cuối: 2026-12-31 (VIBE) · `fp` = `26f65a3610d4b015`
- Đã sinh: spec 5 tệp (PRD · module · model · api 16 endpoint · screens 11 màn) · BE ≈ 55 tệp mới (+1 khối DI PmsModule) · 8 export.json · sso-112 · test 7 tệp · FE chưa (lượt 2)
- Drift OPEN: 0
- Quyết định chờ coder chốt: 1 (xem [decisions.md](decisions.md))

## Việc kế tiếp

- (2026-12-28) «Kiểm soát nội bộ» đã có bản DevExpress ở màn «Báo cáo» (decisions #50, A-244, R-15-12-39); đã mở trên màn thật 28/12 (KS01, 01/10 đến 26/12: doanh thu phòng 11.180.000 khớp SELECT, kỳ này không có đền bù / điều chỉnh nên bảng chỉ có dòng Tổng). Script `scripts/sql/2026-12-28_report-center-seed-bo-sung.sql` đã chạy ở HMS.OPER dev; máy chủ khác phải chạy thì báo cáo mới hiện. Dev quyết: bỏ nốt liên kết «Mở báo cáo đầy đủ» ở ô «Đền bù và điều chỉnh» và xoá các trang báo cáo cũ.
- (2026-12-28) Dashboard không còn dẫn sang các trang báo cáo cũ (decisions #48, #49): bỏ nút «Báo cáo chi tiết» và liên kết «Mở báo cáo đầy đủ», trừ Đền bù và điều chỉnh → Kiểm soát nội bộ. CHƯA quyết: có xoá các trang cũ (operations-report/*, revenue-report/*, guest-report/*) không; muốn xoá thì Kiểm soát nội bộ và Đối chiếu doanh thu và hoá đơn phải có bản ở màn «Báo cáo» trước.
- (2026-12-28) Lũy kế Công suất, ADR, RevPAR của tháng khách sạn bắt đầu hoạt động tính từ ngày đó (decisions #47, A-240, R-15-10-48): ngày bắt đầu = dòng Close sớm nhất, chưa Close thì ngày hệ thống; API trả `monthFrom`, nhãn «Lũy kế từ dd/MM», hộp ADR / RevPAR đi cùng kỳ; Tổng doanh thu vẫn từ ngày 1. Đã soát độc lập và sửa. Commit 28/12/2026 trên nền 37282f7a. Trước khi commit màn mới xem bằng phản hồi vá trên trình duyệt thử. Giới hạn đã ghi ở R-15-10-48: khách sạn đóng ngày chạy thử trước khi đón khách thì kỳ tính từ ngày chạy thử.
- (2026-12-27) Bấm số trên Dashboard mở hộp chi tiết chỉ xem (decisions #46, A-239, R-15-10-47): 11 ô / dòng, một khuôn `dashboard-detail/`, cột và kỳ đọc ở `parts/ops-dash-detail.util.ts`; Đóng ngày, Ca, Tình trạng phòng vẫn chuyển màn. Cùng đợt: bảng đêm mai và trục tiền (decisions #44). BE không đổi. «Mở báo cáo đầy đủ» mở đúng khoảng ngày / thẻ của bảng (`?from=`, `?tab=1`). Đã sửa theo fe-review và xem màn thật ngày 24/12, ngày hệ thống, cỡ 1920 và 1366. Commit 28/12/2026 trên nền 0a72e840.
- (2026-12-26) Dashboard một trang cho lãnh đạo ĐÃ ÁP vào màn thật (decisions #39, #40; R-15-10-44…46): bỏ dải tab, bốn ô tiền, biểu đồ và phòng trống ngay trên trang, chỉ để xem; BE không đổi. Review độc lập đã sửa hết. Đã chụp màn thật và đo tốc độ 26–27/12 (dev cho phép), sửa các chỗ thấy trên màn: `../ui-design.md` mục 11.6, decisions #41. Đã commit 27/12. Còn chờ: đo bốn ô tiền trên dữ liệu thật (dữ liệu dev quá nhỏ — backlog); hai góp ý cho lõi (menu trái tính quyền mỗi lượt vẽ, ô chọn cao hơn ô ngày) chờ dev quyết có mở việc ở lõi không.
- (2026-12-25) Menu có lại mục «Dashboard», mục đầu tiên sau «Bàn làm việc» (decisions #37, A-228, script sso-140 đã chạy trên CSDL SSO dev; không đổi mã). Mục menu mở route `operations-report`: Dashboard là màn đầu của route này nhờ D4a (decisions #30, đợt review UX 24/12) — đợt đó commit SAU thì trước lúc ấy bản đã commit mở «Sổ công nợ đang mở». Ba chú thích đường menu ở `screens.yaml`, `main.routes.ts`, `operations-report-tabs.component.ts` đã sửa trong cây làm việc, đi cùng commit của đợt review UX (nằm trên dòng của đợt đó). Máy chủ khác: chạy sso-140 sau sso-136.
- (2026-12-24) Sau review độc lập (R12-G, R13-G): `?date=` của Dashboard chỉ nhận ngày lịch thật (`2026-02-30` bị bỏ — `isCalendarDay` ở util); đổi thẻ Khách đến ↔ đi khi lượt Xem còn bay ⇒ `restartView` (lượt thẻ cũ bị bỏ, kể cả lỗi về muộn); chú thích route Sổ công nợ / ui-design.md theo route hiện tại. Test: `operations-report-race-1224.test.mjs`. Chưa ghi history (điều phối ghi sau review).
- (2026-12-24) Đợt review UX: Dashboard là màn gốc `operations-report` (Sổ công nợ ở `/ledger`), Dashboard mang Ngày xem sang trang đích, khoá Xuất / In khi ô lọc đã đổi, «Tiền DV» một ô (cả Xuất / In). Cần chạy lại `module-session-check` và ghi history sau khi review độc lập.
- (2026-12-21) Logo khách sạn đã lên mọi bản in (Hotel · A-216): khi nghiệm thu bản in, kiểm góc trái đầu trang có logo và không lệch bảng.
- (2026-12-17) Gói B đã dựng, qua review, đã chụp màn thật (ảnh `20261217-0020`) và commit + push theo lời dev (9072dfa). Việc hoãn ở backlog.
- (2026-12-16) Dashboard M9 Gói A đã dựng xong (BE + màn thật, đã xoá trang mẫu), đã review và sửa. Đã xem màn thật 2026-12-16 (Dashboard + 5 tab, ảnh `20261216-1647` · `1651` · `1654`).
- (2026-12-16) Gói A đã commit và push (4a54bc9). KHÔNG nằm trong commit đó, còn chưa commit trong cây: hàng lọc đợt UI/UX 6 (09/12, gồm `report-filter.scss`), khoảng cách `g-stack--sm` (11/12), nhãn trạng thái tiếng Anh.
- (2026-12-13) Tiêu đề nhóm: icon nằm TRONG `h3.g-cluster`, không làm con trực tiếp của `.g-fg__head` (commit ec600b5).
- decisions #3 (gộp quyền) chờ coder chốt.

## Không đụng

- Lõi `PTCore.*` (`src/Core/**`, `src/Services/**`), FE dùng chung `src/Core/FE/**`, phần mềm khác (`src/Apps/<Mã khác>/**`), module khác — hỏi coder trước.

## Lệnh kiểm nhanh

```
dotnet test {app_tests}/{tests_project}.csproj -c Debug -nodeReuse:false --filter "FullyQualifiedName~PMS"
# {host_project}.exe đang chạy giữ khoá DLL (MSB3027/3021, 0 lỗi C#) ⇒ thay bằng (script do repo phần mềm giữ — `{app_root}` = `src/Apps/<Mã>`, đường dẫn LOGIC; thật = `scripts/gate-be.ps1` ở gốc repo phần mềm; hiện chỉ BDS có): powershell -NoProfile -ExecutionPolicy Bypass -File {app_root}/scripts/gate-be.ps1 -Filter "FullyQualifiedName~PMS"
cd {app_fe} && npm run check && npx tsc -p tsconfig.app.json --noEmit && npx ngc -p tsconfig.app.json --noEmit
# screens-check: chạy từ thư mục LÕI (`_bmad/…` chỉ có ở lõi); `{app_contracts}` = `src/Apps/<Mã>/_contracts` (đường dẫn LOGIC — công cụ tự dịch sang repo phần mềm)
powershell -NoProfile -File _bmad/tests/screens-check.ps1 -Module {app_contracts}/modules/OperationsReport
```
