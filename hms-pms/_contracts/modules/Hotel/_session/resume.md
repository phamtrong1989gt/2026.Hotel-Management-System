# Resume — Hotel

> Điểm vào để làm tiếp module **Hotel** khi mất phiên. Chuẩn: `_bmad/custom/module-session-standard.md`. File này TỰ LÀM MỚI sau mỗi thay đổi (≤ ~40 dòng).

## ⚠️ Luật vibe (đọc TRƯỚC khi sửa bất cứ thứ gì)

- Vibe = **cùng chuẩn core FE + BE** như mã sinh; dùng lại lõi, cấm viết lại; lõi thiếu → ghi `backlog.md` + hỏi, **không tự vá lõi**.
- Sửa xong **đồng bộ spec** (`api.yaml` / `screens.yaml` / `model.yaml` / `flow.md` / `USAGE.md`) — hoặc `--hotfix` + ghi `drift.md` (hạn 3 ngày).
- **Postflight bắt buộc**: build + test · `/review` (BE) · `/fe-review` + `npm run check` + `tsc` + `ngc` (FE) · `screens-check` (spec) · security / log / perf theo loại. Ghi kết quả vào `history.md` cột `Kiểm` + `fp`.
- **KHÔNG** `git add / commit / push`. Dùng `/vibe` làm điểm vào.

## Mở phiên

1. Đọc [context.md](context.md) + 5 dòng đầu [history.md](history.md) + [drift.md](drift.md) (OPEN) + [decisions.md](decisions.md) (chờ chốt).
2. `node _bmad/tests/module-session-check.mjs --module Hotel` — có sửa sau lần kiểm cuối không?
3. `git status --short | head -40` (chỉ quan sát).
4. Báo ≤ 10 dòng: trạng thái, drift, việc kế tiếp. **Chờ coder xác nhận trước khi sửa.**

## Trạng thái hiện tại

- Lần kiểm cuối: 2026-12-31 (VIBE) · `fp` = `391ce61e5b10d9be`
- Đã sinh: BE 60 tệp mới (50 mã + 10 test, kể cả script SSO 064) · FE 9 tệp + 1 test node (16 ca) · test `Modules/Hotel` 77 ca (tổng `App.Tests.PMS` 549/549)
- Sửa 2026-12-03 (review đợt 2, A-142; history đã ghi): khoá lạc quan Sửa / ChannelSync (decisions #18), Ngừng KHÔNG Serializable + deadlock ⇒ ConcurrentWrite (#17), ListStandard (#19), CF-27 bắt buộc (#20), nhãn 75 bảng (#21); test `HotelStampAndIsolationTests` (6 ca)
- Sửa 2026-12-03 (rereview đợt 2, A-143 — điều phối ghi history): ChannelSync mang mốc + FE đổ lại form sau ChannelSync (#22), M2 «Lưu và thêm mới» không mở M3 — chấp nhận (#23), CF-27 FE thiếu ⇒ null (#24), UL14 nợ / UL27 bỏ width (#25)
- Sửa 2026-12-03 (A-145 — review toàn bộ danh mục, chuỗi 5 cùng TaxAndServiceCharge; CHƯA có dòng history — điều phối ghi sau review ⇒ `module-session-check` S5 báo fp đổi là đúng): Sửa đổi mức mặc định kiểm lại trong giao dịch SERIALIZABLE (#27), ChannelSync chỉ TẮT khi khách sạn Ngừng (BE + FE khoá chiều Bật), hàm thuần `runChannelToggle` + test hành vi node
- Drift OPEN: 0
- Quyết định chờ coder chốt: 0 (xem [decisions.md](decisions.md))

## Việc kế tiếp

- (2026-12-29, A-251, decisions #37) Không bật được «Kết nối kênh bán» khi phần mềm chưa nối được với kênh, tắt vẫn được. ĐÃ bấm thử trên API dev dựng từ 37f94e63: KS02 công tắc khoá, gọi thẳng máy chủ bị từ chối dưới ô; KS01 tắt thật lúc 12:16 (dev bảo tắt), công tắc khoá ngay sau đó. Câu ở hộp Thêm (`hotel.ratesOnCreate`) chỉ còn hứa sửa được phí và thuế. Khi có mã nối kênh thì đặt `ChannelConnectionOptions.Available = true`.
- (2026-12-28) Trang hồ sơ + hộp tab dọc ĐÃ NỐI vào màn thật (decisions #34, `ui-design.md` §11). Trang: `hotel.component` → `parts/hotel-board`; hộp: `edit/hotel-edit.component` → `parts/hotel-form-tabs`; nhóm ô: `parts/hotel-groups.ts`; chọn khách sạn: `hotel-pick.util.ts`. Đã bấm thử trên API thật 2026-12-28 (phần còn lại ở backlog).
- (2026-12-24, ĐỢT REVIEW UX cụm H — CHỈ FE, ĐÃ SỬA, CHỜ điều phối ghi history) Đợt review UX 2026-12-24 (cụm H): nút «Lịch sử» hiện thẳng, ngày tạo/sửa ẩn, chữ «Quá thời gian»; D14: «Đơn vị / Mã» vẫn sửa được (dev giữ). Spec đã theo mã (screens.yaml / ui-design / ui-debt / decisions #mới). Ghi chú: CHỈ FE, không đổi nghiệp vụ / BE / API; module-session-check FAIL S5 là đúng tới khi điều phối ghi history.
- (2026-12-21, CHẶNG 2 XONG MÃ — decisions #29) Logo khách sạn = ảnh nhúng `LogoImage` (bảng `dbo.Hotel`, script `scripts/sql/2026-12-21_hotel-logo-image.sql` ĐÃ CHẠY ở HMS.OPER). BE: thực thể phụ `HotelLogoImage` CHIA BẢNG với `Hotel` (≈ 70 chỗ đọc cả hàng không kéo ảnh), lớp luật `HotelLogoImageRules` (lúc lưu + lúc in), `PmsReportLogo` gắn logo của khách sạn ĐANG CHỌN vào `PmsReportPrinter` (PDF + xem) và `PmsReportHeaderProvider`. FE: `g-image-picker` trong «Công ty và báo cáo», control ẩn `logo` gửi lại đường dẫn cũ, chặn sớm ảnh loại khác PNG / JPEG. Gate: BE toàn bộ 5278 đạt / 0 hỏng / 8 bỏ qua; FE `check:unit` 7306 đạt. CÒN (phiên chính): ui-snap hộp Thêm + Sửa; in thử trên API thật (logo ở đầu trang PDF + bản xem); khổ 80 mm (nếu vỡ thì bỏ logo riêng 80 mm); đột biến BE; ghi dòng history; quyết định A-216 (xem backlog).
- (2026-12-13) `hotel/i18n/vi.json`: nhãn ShiftCashMovement đổi thành «Nộp quỹ…» (commit 5239830).
- **Phần 1 ĐÃ ĐÓNG + CHẠY THẬT OK (2026-11-22, D-20 / D-21):** SSO + PMS đã nạp dữ liệu nền, dev đăng nhập `admin` và thêm khách sạn đầu tiên (K77) thành công; việc kế: PHẦN 2 (F-02-14, F-02-15, tab 2–7 do các module sau thêm), nợ UI/UX trả sau (`ui-debt.md`), dev xác nhận A-86 / collation A-60 (G10 = decisions #9, QP-5 = decisions #8 đã chốt 2026-12-03). Chưa thử khoá lạc quan trên SQL Server thật / trình duyệt.

## Không đụng

- Lõi `PTCore.*` (`src/Core/**`, `src/Services/**`), FE dùng chung `src/Core/FE/**`, phần mềm khác (`src/Apps/<Mã khác>/**`), module khác — hỏi coder trước.

## Lệnh kiểm nhanh

```
dotnet test {app_tests}/{tests_project}.csproj -c Debug -nodeReuse:false --filter "FullyQualifiedName~PMS"
# {host_project}.exe đang chạy giữ khoá DLL (MSB3027/3021, 0 lỗi C#) ⇒ thay bằng (script do repo phần mềm giữ — `{app_root}` = `src/Apps/<Mã>`, đường dẫn LOGIC; thật = `scripts/gate-be.ps1` ở gốc repo phần mềm; hiện chỉ BDS có): powershell -NoProfile -ExecutionPolicy Bypass -File {app_root}/scripts/gate-be.ps1 -Filter "FullyQualifiedName~PMS"
cd {app_fe} && npm run check && npx tsc -p tsconfig.app.json --noEmit && npx ngc -p tsconfig.app.json --noEmit
# screens-check: chạy từ thư mục LÕI (`_bmad/…` chỉ có ở lõi); `{app_contracts}` = `src/Apps/<Mã>/_contracts` (đường dẫn LOGIC — công cụ tự dịch sang repo phần mềm)
powershell -NoProfile -File _bmad/tests/screens-check.ps1 -Module {app_contracts}/modules/Hotel
```
