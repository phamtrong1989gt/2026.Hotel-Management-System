# Resume — StockTransfer

> Điểm vào để làm tiếp module **StockTransfer** khi mất phiên. Chuẩn: `_bmad/custom/module-session-standard.md`. File này TỰ LÀM MỚI sau mỗi thay đổi (≤ ~40 dòng).

## ⚠️ Luật vibe (đọc TRƯỚC khi sửa bất cứ thứ gì)

- Vibe = **cùng chuẩn core FE + BE** như mã sinh; dùng lại lõi, cấm viết lại; lõi thiếu → ghi `backlog.md` + hỏi, **không tự vá lõi**.
- Sửa xong **đồng bộ spec** (`api.yaml` / `screens.yaml` / `model.yaml` / `flow.md` / `USAGE.md`) — hoặc `--hotfix` + ghi `drift.md` (hạn 3 ngày).
- **Postflight bắt buộc**: build + test · `/review` (BE) · `/fe-review` + `npm run check` + `tsc` + `ngc` (FE) · `screens-check` (spec) · security / log / perf theo loại. Ghi kết quả vào `history.md` cột `Kiểm` + `fp`.
- **KHÔNG** `git add / commit / push`. Dùng `/vibe` làm điểm vào.

## Mở phiên

1. Đọc [context.md](context.md) + 5 dòng đầu [history.md](history.md) + [drift.md](drift.md) (OPEN) + [decisions.md](decisions.md) (chờ chốt).
2. `node _bmad/tests/module-session-check.mjs --module StockTransfer` — có sửa sau lần kiểm cuối không?
3. `git status --short | head -40` (chỉ quan sát).
4. Báo ≤ 10 dòng: trạng thái, drift, việc kế tiếp. **Chờ coder xác nhận trước khi sửa.**

## Trạng thái hiện tại

- Lần kiểm cuối: 2026-12-24 (VIBE) · `fp` = `4b0137161e92f077`
- Đã sinh (2026-11-28, gen-module #40): spec 6 tệp · BE 22 tệp mới + sửa tệp nối chung · FE 12 tệp · test BE module + node (sau các vòng sửa review) · script SSO `sso-088` (chưa chạy)
- Drift OPEN: 0
- Quyết định chờ coder chốt: 1 (xem [decisions.md](decisions.md))

## Việc kế tiếp

- (2026-12-14, phiên rà tồn kho) Cột «Số lượng» của danh sách phiếu đã canh phải (một thuộc tính ở `stock-transfer.component.ts`); sổ biến động của Stock mở phiếu chuyển và dùng kiểu danh sách lọc của module này (A-192).
- (2026-12-14) Đã review độc lập và sửa (decisions #29). KHÔNG làm «Chuyển và tiếp tục».
- (2026-12-15) Đã xem hộp trên màn thật và kiểm khoá trên SQL Server cục bộ (25/25 test khoá). Còn nhỏ: chữ gợi ý ô lọc «Số phiếu» bị cắt ở cột 110px; câu thiếu quyền và đổi khách sạn chưa xem được trên màn.
- Review còn để lại (nhỏ): nút vẫn sáng khi chỉ có lỗi cấp hộp (nợ lõi, backlog.md); `sentenceNumber` dựng Intl riêng; test nối dây còn soi chuỗi.
- Review UX 2026-12-24 (dev chốt, cụm F): cột Sản phẩm một dòng; hộp Chuyển kho có «Lưu và thêm mới» giữ hai kho (decisions #30); nhãn «Chuyển và chuyển tiếp» chờ lõi (backlog).

## Không đụng

- Lõi `PTCore.*` (`src/Core/**`, `src/Services/**`), FE dùng chung `src/Core/FE/**`, phần mềm khác (`src/Apps/<Mã khác>/**`), module khác — hỏi coder trước.

## Lệnh kiểm nhanh

```
dotnet test {app_tests}/{tests_project}.csproj -c Debug -nodeReuse:false --filter "FullyQualifiedName~PMS"
# {host_project}.exe đang chạy giữ khoá DLL (MSB3027/3021, 0 lỗi C#) ⇒ thay bằng (script do repo phần mềm giữ — `{app_root}` = `src/Apps/<Mã>`, đường dẫn LOGIC; thật = `scripts/gate-be.ps1` ở gốc repo phần mềm; hiện chỉ BDS có): powershell -NoProfile -ExecutionPolicy Bypass -File {app_root}/scripts/gate-be.ps1 -Filter "FullyQualifiedName~PMS"
cd {app_fe} && npm run check && npx tsc -p tsconfig.app.json --noEmit && npx ngc -p tsconfig.app.json --noEmit
# screens-check: chạy từ thư mục LÕI (`_bmad/…` chỉ có ở lõi); `{app_contracts}` = `src/Apps/<Mã>/_contracts` (đường dẫn LOGIC — công cụ tự dịch sang repo phần mềm)
powershell -NoProfile -File _bmad/tests/screens-check.ps1 -Module {app_contracts}/modules/StockTransfer
```
