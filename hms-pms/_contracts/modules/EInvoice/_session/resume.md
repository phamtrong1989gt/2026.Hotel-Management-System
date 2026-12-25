# Resume — EInvoice

> Điểm vào để làm tiếp module **EInvoice** khi mất phiên. Chuẩn: `_bmad/custom/module-session-standard.md`. File này TỰ LÀM MỚI sau mỗi thay đổi (≤ ~40 dòng).

## ⚠️ Luật vibe (đọc TRƯỚC khi sửa bất cứ thứ gì)

- Vibe = **cùng chuẩn core FE + BE** như mã sinh; dùng lại lõi, cấm viết lại; lõi thiếu → ghi `backlog.md` + hỏi, **không tự vá lõi**.
- Sửa xong **đồng bộ spec** (`api.yaml` / `screens.yaml` / `model.yaml` / `flow.md` / `USAGE.md`) — hoặc `--hotfix` + ghi `drift.md` (hạn 3 ngày).
- **Postflight bắt buộc**: build + test · `/review` (BE) · `/fe-review` + `npm run check` + `tsc` + `ngc` (FE) · `screens-check` (spec) · security / log / perf theo loại. Ghi kết quả vào `history.md` cột `Kiểm` + `fp`.
- **KHÔNG** `git add / commit / push`. Dùng `/vibe` làm điểm vào.

## Mở phiên

1. Đọc [context.md](context.md) + 5 dòng đầu [history.md](history.md) + [drift.md](drift.md) (OPEN) + [decisions.md](decisions.md) (chờ chốt).
2. `node _bmad/tests/module-session-check.mjs --module EInvoice` — có sửa sau lần kiểm cuối không?
3. `git status --short | head -40` (chỉ quan sát).
4. Báo ≤ 10 dòng: trạng thái, drift, việc kế tiếp. **Chờ coder xác nhận trước khi sửa.**

## Trạng thái hiện tại

- Lần kiểm cuối đã ghi history: 2026-12-10 (VIBE) · `fp` = `89d863c91d9d83f1`
- Đã sinh: spec 6 tệp + _session · BE (lượt 1: F-09-01…03) · gate kiến trúc (bảng quyền + nối dây) · FE lượt 2 (11 màn) · sửa vòng 1 theo review độc lập
- **XONG phần mã (2026-12-10, trả nợ UI/UX ba hộp, decisions #31):** màn thật Lập nháp / Sửa nháp / Điều chỉnh đã dựng theo bản mẫu (`ui-design.md`), trang mẫu đã xoá; 3 lỗi nặng + 8 điểm của review độc lập đã sửa, có test chạy thật (`FE/scripts/tests/e-invoice-dialogs-behavior.test.mjs`).
- **Nghiệm thu trên màn (2026-12-10, dữ liệu thử decisions #33, #34):** hộp Lập nháp và Sửa nháp ĐẠT, đã sửa «Mô tả» xuống dòng + số trên tab hết màu đỏ. Hộp Điều chỉnh (M10) mở được, còn 2 lỗi chờ duyệt sửa (cuộn kép · Lưu không báo khi không có bill) + 1 việc ở hộp lý do — xem [backlog.md](backlog.md).
- Quyền: vai `QUAN_TRI` (RoleId 80) đã được cấp 9 quyền EInvoice trên `HMS.SSO` dev (decisions #32). Từ 2026-12-15 `QUAN_TRI` có thêm 5 quyền `EInvoiceTaxLookup` (sso-126 / sso-127, đã chạy). `HMS.OPER` dev có đúng MỘT hoá đơn: «Nháp số 2» (Id 2, 2 bill BK-2026-00002, gom tiền phòng, tổng 2.680.000, tạo khi nghiệm thu 2026-12-15, GIỮ lại cho dev thử tay); dữ liệu thử cũ của decisions #34 đã không còn.
- Drift OPEN: 3

## Việc kế tiếp

- (2026-12-25, review độc lập G-2, decisions #57, R-09-02-45 / 46) Lượt phát hành bị ngắt giữa chừng không còn gửi lại mù: mốc `IssueStartedAt` cũ ⇒ tra cứu trước / đòi tick; đã giữ chỗ thì không theo token huỷ; hỏng trước khi gửi thì tự nhả mốc. Có 15 test hành vi đầu tiên của luồng phát hành (`EInvoiceIssueInterruptedTests`). Chờ dev: nút «Đối soát» cho hoá đơn còn mốc cũ; chỉ gửi lại khi tra cứu trả đúng «Chưa có».
- (2026-12-24, đợt sửa sau review độc lập, decisions #56; CHƯA ghi history — điều phối ghi một lần): R6 «Đối soát» hết lượt thử ⇒ câu «hãy Huỷ hoá đơn đã ký»; R7 dải `.eils__warn` chỉ giữ chỗ tới khi ngữ cảnh về; R12-E nạp lưới lỗi ⇒ bỏ `reselectIds`. Test: `e-invoice-ux-review-2026-12-24` (đột biến đã thử).
- (2026-12-24) Review UX độc lập cụm E (chỉ FE; decisions #55): đã sửa S1–S6, S10a/b/d, S11, D8a–d + test `e-invoice-ux-review-2026-12-24` (đột biến đã thử); CHƯA làm: tóm tắt lý do nhà cung cấp từ chối (cần BE), lệch «lưu ở đầu / chân Đóng» (xem backlog). Orchestrator còn phải ghi dòng history.
- (2026-12-20) Báo cáo đối chiếu F-15-11 (module RevenueReport) đọc `EInvoiceReportView` và `EInvoiceReservation.IsLocked`, và mở route `e-invoice`: đổi một trong ba thì chạy lại test `RevenueReportReconciliation`.
0. **(2026-12-15, vibe #35–#41) ĐÃ DỰNG MÀN THẬT + MÁY CHỦ, ĐÃ CHẠY 3 SCRIPT SQL TRÊN DEV, ĐÃ COMMIT `6e96dcb` VÀ ĐẨY LÊN REMOTE (nhánh `feat/arch-init-pms`); đóng việc 2026-12-15 — chỉ còn dev nghiệm thu tay màn chi tiết:** một danh sách mọi trạng thái (`e-invoice`, 4 route cũ chuyển hướng) · hộp chọn bill (`bill-pick/`) · màn chi tiết MỘT trang (`form/`) · gom tiền phòng · điều chỉnh tay chặn tổng lệch · người mua theo NĐ 254/2026 · nguồn tra cứu MST (`tax-lookup/`, thẻ trên trang «Cấu hình hoá đơn điện tử», quyền riêng `EInvoiceTaxLookup`). **Việc của dev / phiên chính:** (1) chạy 3 script SQL theo thứ tự `scripts/sql/2026-12-15_einvoice-nguoi-mua-gom-phong-tra-cuu-mst.sql` (HMS.OPER) → `2026-12-15_sso-126_e-invoice-tax-lookup.sql` → `2026-12-15_sso-127_e-invoice-tax-lookup-cap-quyen.sql` (HMS.SSO), mặc định `@DryRun=1`; (2) ĐÃ chụp ui-snap danh sách + hộp «Thêm hoá đơn» + trang cấu hình + hộp «Thêm nguồn tra cứu» (0 vấn đề); màn chi tiết / sửa dòng / nút «Tra cứu» ĐÃ nghiệm thu thật 2026-12-15 (phiên chính tự lái trình duyệt qua `scripts/ui-ops`, tạo «Nháp số 2» thật; ui-snap chi tiết 1366 + 1920 mã 0 — chi tiết ở backlog); (3) nhập nguồn tra cứu thật; (4) duyệt xong thì xoá `features/sample/e-invoice-list` + `tax-lookup-source`. Quyết định AI tự chọn: decisions #42–#46. **Soát độc lập 2026-12-15 (mã + bảo mật) đã sửa một lượt** (decisions #47–#49 mới; dev chốt «giữ mặc định hết» 2026-12-15 ở #44–#51, các việc ở #50 KHÔNG làm; drift#3 còn thiếu lớp features/ cho #37, #38, #41); script SQL không đổi lược đồ (chỉ sửa chữ kiểm cột ở script einvoice đã chạy), SQL đã chạy trên dev theo điều phối. Các màn cũ đã gỡ, bản sao lưu ở `.local/einvoice-man-cu-2026-12-15/`.
1. Chờ dev duyệt sửa 3 dòng mới 2026-12-10 trong backlog (M10 ×2, hộp lý do).
2. Chờ dev: có chặn Lưu nháp / Điều chỉnh khi máy chủ báo vướng mắc không (hiện chỉ hiển thị, không chặn)?
3. Việc BE còn treo: xem [backlog.md](backlog.md) (`OriginalTaxRateType` chưa được đặt; thiếu API giao dịch nguồn / số tiền bằng chữ).
- (2026-12-14) Lượt phụ phí đến sớm / về muộn chạm `PmsModule.cs`, `main.routes.ts` ở khối riêng của nó — không có việc cho module này.

## Không đụng

- Lõi `PTCore.*` (`src/Core/**`, `src/Services/**`), FE dùng chung `src/Core/FE/**`, phần mềm khác (`src/Apps/<Mã khác>/**`), module khác — hỏi coder trước.

## Lệnh kiểm nhanh

```
dotnet test {app_tests}/{tests_project}.csproj -c Debug -nodeReuse:false --filter "FullyQualifiedName~PMS"
# {host_project}.exe đang chạy giữ khoá DLL (MSB3027/3021, 0 lỗi C#) ⇒ thay bằng (script do repo phần mềm giữ — `{app_root}` = `src/Apps/<Mã>`, đường dẫn LOGIC; thật = `scripts/gate-be.ps1` ở gốc repo phần mềm; hiện chỉ BDS có): powershell -NoProfile -ExecutionPolicy Bypass -File {app_root}/scripts/gate-be.ps1 -Filter "FullyQualifiedName~PMS"
cd {app_fe} && npm run check && npx tsc -p tsconfig.app.json --noEmit && npx ngc -p tsconfig.app.json --noEmit
# screens-check: chạy từ thư mục LÕI (`_bmad/…` chỉ có ở lõi); `{app_contracts}` = `src/Apps/<Mã>/_contracts` (đường dẫn LOGIC — công cụ tự dịch sang repo phần mềm)
powershell -NoProfile -File _bmad/tests/screens-check.ps1 -Module {app_contracts}/modules/EInvoice
```
