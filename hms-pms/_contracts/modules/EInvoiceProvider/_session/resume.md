# Resume — EInvoiceProvider

> Điểm vào để làm tiếp module **EInvoiceProvider** khi mất phiên. Chuẩn: `_bmad/custom/module-session-standard.md`. File này TỰ LÀM MỚI sau mỗi thay đổi (≤ ~40 dòng).

## ⚠️ Luật vibe (đọc TRƯỚC khi sửa bất cứ thứ gì)

- Vibe = **cùng chuẩn core FE + BE** như mã sinh; dùng lại lõi, cấm viết lại; lõi thiếu → ghi `backlog.md` + hỏi, **không tự vá lõi**.
- Sửa xong **đồng bộ spec** (`api.yaml` / `screens.yaml` / `model.yaml` / `flow.md` / `USAGE.md`) — hoặc `--hotfix` + ghi `drift.md` (hạn 3 ngày).
- **Postflight bắt buộc**: build + test · `/review` (BE) · `/fe-review` + `npm run check` + `tsc` + `ngc` (FE) · `screens-check` (spec) · security / log / perf theo loại. Ghi kết quả vào `history.md` cột `Kiểm` + `fp`.
- **KHÔNG** `git add / commit / push`. Dùng `/vibe` làm điểm vào.

## Mở phiên

1. Đọc [context.md](context.md) + 5 dòng đầu [history.md](history.md) + [drift.md](drift.md) (OPEN) + [decisions.md](decisions.md) (chờ chốt).
2. `node _bmad/tests/module-session-check.mjs --module EInvoiceProvider` — có sửa sau lần kiểm cuối không?
3. `git status --short | head -40` (chỉ quan sát).
4. Báo ≤ 10 dòng: trạng thái, drift, việc kế tiếp. **Chờ coder xác nhận trước khi sửa.**

## Trạng thái hiện tại

- Lần kiểm cuối có dòng lịch sử: 2026-12-03 (FIX) · `fp` = `ee443949fd903a3e` — đã sửa SAU đó (A-145 lô 10, chưa có dòng lịch sử: điều phối ghi; `module-session-check` S5 FAIL là dự kiến).
- Đã sinh: spec + BE + test BE + FE hai màn + test node + script SSO sso-089 (chưa chạy). Số đo ở `logs/gen-module.state.md`. Chưa xem trên trình duyệt.
- A-145 (2026-12-03, review toàn bộ danh mục lô 10 — decisions #34–#37): Sửa ánh xạ mức thuế có khoá lạc quan (`ExpectedUpdatedDate` + concurrency token + ERR-STATE, hộp nạp lại dòng); `EInvoiceProviderConfig.UpdatedDate` concurrency token + mốc `Next` khi đóng dòng + ERR-STATE Sửa gắn field; `ConcurrentWriteConflict.IsConflict` ⇒ `EInvoiceProviderRules.IsWriteConflict` (lõi); «Lưu thiết lập» dừng khi khách sạn đổi / trang huỷ / hộp «Bỏ thay đổi?» mở (`hotelChanged`); miễn trừ UL22 hộp cấu hình ở `hms/scripts/ui-known-debt.txt`.
- Drift OPEN: 0
- Quyết định chờ coder chốt: 4 (xem [decisions.md](decisions.md))

## Việc kế tiếp

- (2026-12-24, ĐỢT REVIEW UX cụm H — CHỈ FE, ĐÃ SỬA, CHỜ điều phối ghi history) Đợt review UX 2026-12-24 (cụm H): bỏ ô «Hỗ trợ kiểm tra kết nối»; EInvoiceTaxRateMap: «Lịch sử» hiện thẳng, trackBy, NOFIELD-OK, ngày ẩn. Spec đã theo mã (screens.yaml / ui-design / ui-debt / decisions #mới). Ghi chú: CHỈ FE, không đổi nghiệp vụ / BE / API; module-session-check FAIL S5 là đúng tới khi điều phối ghi history.
- **UI M1 (decisions #41, 2026-12-15): XONG** — màn thật theo bố cục A đã dựng, bản mẫu đã xoá, spec đã đồng bộ. M2 hộp Thêm/Sửa và hộp Bảng khả năng làm sau đó (xem hai dòng dưới); thẻ MST báo 404 tới khi dev build lại BE (controller EInvoiceTaxLookup viết sau lần build 14/12 23:59) và chạy sso-126 / sso-127.
- **UI M2 (decisions #43, 2026-12-15): XONG** — dev «chốt UI, dựng hộp thật đi»: hộp Thêm/Sửa thật theo bố cục «Bảng tài khoản và khoá» (`form/einvoice-provider-credentials.component.{ts,html}` + HTML hộp ba nhóm); bản mẫu `features/sample/einvoice-provider-form`, dòng route và khối i18n `sample` đã xoá. Sửa kèm F-1 («Hiệu lực từ» hộp Thêm hiện giờ hiện tại, `toPickerMoment`), F-2 (nạp hỏng chỉ còn nút Đóng, khung lỗi bấm được), UI-09-04-16 (`usedNote`). Spec đã đồng bộ (screens.yaml M2, F-09-04 UI-09-04-13…16, ui-debt). Đã tự soi bằng `ui-snap` (ảnh đã xoá 2026-12-16), `--probe-form` XANH. Đổi ngôn ngữ lúc hộp đang mở (2026-12-15): nhãn cột «Mục» của bảng khoá + tên «Thử» / «Thật» của ô Môi trường dựng lại bằng `onLangChanged` (không gọi API, giữ giá trị đang gõ). Dev đã xem và đóng nợ giao diện 2026-12-15 (decisions #46).
- **UI M5/M6 hộp Bảng khả năng (decisions #45, 2026-12-15): XONG, ĐÃ ĐÓNG NỢ** — dev «chốt UI, dựng hộp khả năng thật đi»: hộp `capability/` dùng MỘT `ct-info layout="table" bordered columns=1` chia 5 nhóm theo việc (22 dòng, nhãn không số, «không có» chữ mờ, rỗng ⇒ `g-empty-state`); gom nhóm ở `einvoice-provider.util.ts` (`CAPABILITY_GROUPS` + `capabilityOptions`, thay `capabilityRows`); bản mẫu `features/sample/einvoice-provider-capability`, dòng route và khối i18n `sample` đã xoá. Spec đã đồng bộ (screens.yaml M5, F-09-04 M6 + UI-09-04-9 / -17…19, ui-debt). Đã tự soi bằng `ui-snap` trên MINVOICE và VIETTEL (ảnh đã xoá 2026-12-16). Test node 46/46 (thêm 3 ca gom nhóm + 1 ca nối dây). Dev «đóng nợ giao diện einvoice-provider» 2026-12-15 ⇒ ui-debt `da-tra` + dòng D-76 ở `MODULES.md` (decisions #46). `/fe-review` đã chạy 2026-12-15: PASS-WITH-WARN (hộp khả năng sửa 1 lỗi đổi-ngôn-ngữ; 2 WARN của hộp cấu hình M2 đã sửa cùng ngày — xem backlog); 3 cổng của `check:all` đỏ NGOÀI phạm vi (UL33 sample/e-invoice-list · method-docs Reservation · unit Stock + Declaration).

- Điều phối: chạy `npm run i18n:build` + `npm run check`, ghi dòng lịch sử A-145. Coder: chạy sso-089, cấp quyền, dựng FE và xem hai màn (thử: đổi khách sạn lúc đang Lưu thiết lập; hai người sửa cùng một ánh xạ mức thuế).

## Không đụng

- Lõi `PTCore.*` (`src/Core/**`, `src/Services/**`), FE dùng chung `src/Core/FE/**`, phần mềm khác (`src/Apps/<Mã khác>/**`), module khác — hỏi coder trước.

## Lệnh kiểm nhanh

```
dotnet test {app_tests}/{tests_project}.csproj -c Debug -nodeReuse:false --filter "FullyQualifiedName~PMS"
# {host_project}.exe đang chạy giữ khoá DLL (MSB3027/3021, 0 lỗi C#) ⇒ thay bằng (script do repo phần mềm giữ — `{app_root}` = `src/Apps/<Mã>`, đường dẫn LOGIC; thật = `scripts/gate-be.ps1` ở gốc repo phần mềm; hiện chỉ BDS có): powershell -NoProfile -ExecutionPolicy Bypass -File {app_root}/scripts/gate-be.ps1 -Filter "FullyQualifiedName~PMS"
cd {app_fe} && npm run check && npx tsc -p tsconfig.app.json --noEmit && npx ngc -p tsconfig.app.json --noEmit
# screens-check: chạy từ thư mục LÕI (`_bmad/…` chỉ có ở lõi); `{app_contracts}` = `src/Apps/<Mã>/_contracts` (đường dẫn LOGIC — công cụ tự dịch sang repo phần mềm)
powershell -NoProfile -File _bmad/tests/screens-check.ps1 -Module {app_contracts}/modules/EInvoiceProvider
```
