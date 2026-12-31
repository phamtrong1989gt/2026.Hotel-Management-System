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

- Lần kiểm cuối: 2026-12-31 (VIBE) · `fp` = `bad8747a31ef95c4`
- Đã sinh: spec 6 tệp · BE 37 tệp mới (+3 dòng DI PmsModule; 2026-12-06 thêm `GetSummary.DisplayTotals`) · sso-107 · test BE RoomPlan 68 ca · FE `features/main/room-plan` đã chốt UI + chuyển sang màn thật (test FE room-plan 431 ca (2026-12-09); history dòng VIBE 2026-12-06)
- Drift OPEN: 0
- Quyết định chờ coder chốt: 2 (xem [decisions.md](decisions.md))
- VIBE 2026-12-04 (spec + FE, chưa ghi history — điều phối ghi): decisions #11 ĐỔI = đã chốt — giá tay M5 cần `Reservation/SetManualPrice` (máy chủ chặn MANUAL_PRICE_FORBIDDEN; FE ẩn ô khi thiếu quyền, lỗi về ⇒ câu i18n dưới công tắc); test room-plan util + wiring 25 ca.

## Việc kế tiếp
- 2026-12-31 (dev «ok làm tiếp đợt 3 đi», A-259, decisions #45): ô lọc để trống ghi «Tất cả», «Tải lại», chân hộp một kiểu. Đã commit 31/12/2026.
- **2026-12-24 (dev «sửa theo mặc định» sau review độc lập, decisions #41; CHƯA commit, CHƯA ghi history — điều phối ghi):** R12-B nút «Khoá phòng…» / «Mở khoá…» ở Chi tiết phòng giữ chỗ, khoá tới khi có dữ liệu · F-05-02 M2 + `ui-design.md` §11 khớp mã. Test `room-plan-ux-fix-20261224.test.mjs` 18 ca đạt, đột biến 3/3 đỏ.
- **2026-12-24 (dev chốt review UX, decisions #39–#40; CHƯA commit, CHƯA ghi history — điều phối ghi):** hộp Chi tiết có nút «Khoá phòng…» / «Mở khoá…» (R-05-02-28 đổi) · nhãn thanh đơn · hộp Tạo đơn công tắc «Thuê theo giờ» · bỏ mã kỹ thuật ở hộp kết quả lô · số «1.000». Test cụm B 603 ca đạt; tsc 0 lỗi; ngc 0 lỗi; CÒN: dev xem màn thật (backlog) · rà độc lập · ghi history.
- (2026-12-17) Dashboard (OperationsReport, lệnh GetOverview) đọc IRoomPlanService.GetSummary (Counts, gồm UrgentClean) của module này, chỉ đọc; đổi ý nghĩa / chữ ký thì chạy lại test OperationsReportOverview*.
- **2026-12-10 (dev, 0b #26, decisions #38; CHƯA commit, CHỜ dev xem):** chế độ gọn bỏ bước bắt chọn khu / tầng. Đã sửa FE + test + screens.yaml + F-05-02. Còn: ghi history.
- **2026-12-10 (dev «loading mượt hơn», decisions #37 · A-167; CHƯA commit, CHỜ dev xem):** vào lại sơ đồ vẽ ngay bản lần trước (`room-plan.restore.ts` / `.snapshot.ts`) + mọi hộp thoại ẩn tới khi nạp xong (≤ 400 ms). test room-plan + hộp 459 ca đạt, ngc 0. CÒN: dev xem màn thật · rà độc lập · ghi history.
- (2026-12-10, từ Reservation) `room-plan-create.test.mjs` có thể treo khi chạy gộp — xem [backlog.md](backlog.md) mục cuối.
- **2026-12-10 (dev #23–#25, ĐÃ commit `be45654`, đã lên origin; dev duyệt giao diện):** Bảng phòng cuộn trong khung ở cả hai chế độ · Chế độ gọn mọi tầng cùng bộ cột cố định · hai hộp Tạo đơn: hàng đối tác 2 ô. Còn: ui-snap chưa đăng nhập được (cần tài khoản thử mới); test `room-plan-create` thỉnh thoảng treo khi chạy chung (backlog).
- **2026-12-10 (dev #22, ui-design 0b / mục 11.4; ĐÃ commit `44ceb6e`, đã lên origin):** hộp Chi tiết phòng — ba thẻ (đơn · Khoá phòng · Vị trí) từ `ct-info table bordered` sang `inline` (hết bảng viền lồng thẻ viền); thẻ Buồng phòng GIỮ dựng tay (cần lõi: giữ xuống dòng + chip xuống dòng — backlog). Rà độc lập PASS-WITH-WARN. **DEV xem trên màn thật** (ui-snap không đăng nhập được — cần tài khoản thử mới); `labelWidth` khoá 136px + chiều cao là ước tính; chờ dev quyết dòng «Lý do» khoá cho trọn hàng (backlog).
- **2026-12-09: quét giờ + bốn hộp con theo bản mẫu dev duyệt XONG, ĐÃ COMMIT `be7ae23` (đã lên origin):** hộp «Tạo đơn» (decisions #27, #28), «Chi tiết phòng» (#29, ui-design mục 11), «Cập nhật buồng phòng» (#30, #31, mục 12), «Kết quả đặt buồng phòng hàng loạt» (#32–#34, mục 13; bản mẫu đã xoá). Rà độc lập nhiều lượt, đã sửa hết blocker / major; history đã ghi đủ (S4 thiếu «review» vì BE không đổi).
- **2026-12-09 (vòng 2): rà theo yêu cầu + ca biên rồi sửa 6 lỗi nhỏ phía giao diện, ĐÃ COMMIT `c88284e` (đã lên origin)** — decisions #35, A-162: ghi chú ≤ 500 đếm sau cắt đầu cuối; khung theo giờ lấy ngày hệ thống của hộp; Lưu khi giờ còn 00:00 kiểm lại phòng trên đúng khung đã đổi (nhịp gộp 400 ms bỏ khi đã có lượt kiểm trực tiếp; không kiểm sau khi lệnh tạo đã phát). Rà lại: PASS-WITH-WARN (0 blocker, 0 major, 3 minor → backlog). CHƯA xem trên trình duyệt thật.
- **2026-12-09 (vòng 3, decisions #36; cùng đợt Housekeeping #23): hộp kết quả lô ở sơ đồ đón `REQUEST_ID_CONFLICT` ở cả ba đường (lô đầu / Thử lại / Tiếp tục): câu riêng, không toast xanh, không gửi lại cùng mã, khép mã, không đọc lại lưới. XONG, ĐÃ COMMIT `9f81ad4` (đã lên origin).** Rà độc lập: PASS-WITH-WARN (0 blocker, 0 major; còn: `hasBatchRows` lặp `settlesIntent`, ghi backlog). CHƯA xem trình duyệt thật.
- Kế tiếp: dev xem hộp Tạo đơn (Lưu khi giờ 00:00, dán ghi chú dài), Chi tiết phòng, hộp buồng phòng (hai lối mở) và hộp kết quả lô trên trình duyệt thật. Còn mở: bỏ hai endpoint `GetCreateContext` / `SearchPartners` không còn gọi; «Theo giờ» chưa khoá khi khách sạn chưa gán dịch vụ giờ.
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
