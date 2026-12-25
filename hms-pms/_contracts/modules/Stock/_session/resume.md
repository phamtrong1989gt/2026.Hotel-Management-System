# Resume — Stock

> Điểm vào để làm tiếp module **Stock** khi mất phiên. Chuẩn: `_bmad/custom/module-session-standard.md`. File này TỰ LÀM MỚI sau mỗi thay đổi (≤ ~40 dòng).

## ⚠️ Luật vibe (đọc TRƯỚC khi sửa bất cứ thứ gì)

- Vibe = **cùng chuẩn core FE + BE** như mã sinh; dùng lại lõi, cấm viết lại; lõi thiếu → ghi `backlog.md` + hỏi, **không tự vá lõi**.
- Sửa xong **đồng bộ spec** (`api.yaml` / `screens.yaml` / `model.yaml` / `flow.md` / `USAGE.md`) — hoặc `--hotfix` + ghi `drift.md` (hạn 3 ngày).
- **Postflight bắt buộc**: build + test · `/review` (BE) · `/fe-review` + `npm run check` + `tsc` + `ngc` (FE) · `screens-check` (spec) · security / log / perf theo loại. Ghi kết quả vào `history.md` cột `Kiểm` + `fp`.
- **KHÔNG** `git add / commit / push`. Dùng `/vibe` làm điểm vào.

## Mở phiên

1. Đọc [context.md](context.md) + 5 dòng đầu [history.md](history.md) + [drift.md](drift.md) (OPEN) + [decisions.md](decisions.md) (chờ chốt).
2. `node _bmad/tests/module-session-check.mjs --module Stock` — có sửa sau lần kiểm cuối không?
3. `git status --short | head -40` (chỉ quan sát).
4. Báo ≤ 10 dòng: trạng thái, drift, việc kế tiếp. **Chờ coder xác nhận trước khi sửa.**

## Trạng thái hiện tại

- Lần kiểm cuối: 2026-12-24 (VIBE) · `fp` = `578626c84da48a4e`
- Đã sinh: spec 7 tệp + `ui-design.md` (13 endpoint, 8 màn) · BE + FE 8 màn · test BE `Modules/Stock` + FE `scripts/tests/stock-*`
- Đợt 2026-12-13 / 14 (rà UI / thao tác tồn kho, decisions #20–#29): spec + BE + FE + test xong, review một vòng, sửa xong và đã xem màn thật; việc còn lại sau 07350b3 (gồm test khoá ghi tồn trên SQL Server thật) đã làm; `history.md` đã ghi.
- Drift OPEN: 0
- Quyết định chờ coder chốt: 0 (xem [decisions.md](decisions.md))

## Việc kế tiếp

- (2026-12-16) 1 test FE đỏ ở lot4-dialog-ux (ô «Ngày kiểm» đã chuyển lên thanh công cụ lưới) — xem backlog.

- (2026-12-16) **Bỏ hàng tab chung, 7 mục PHẲNG ở menu trái nhóm «Kho hàng»** (decisions #34 đảo #7, kiến trúc A-200): controller `Stock` tách 4 (`Stock` · `StockMovement` · `StockReconciliation` · `StockIntegrity`), FE route phẳng `stock-movement` / `stock-reconciliation` / `stock-integrity` (route cũ `stock/<màn>` chỉ chuyển hướng), bỏ `StockTabsComponent`; SQL dev `sso-130` ĐÃ chạy (sao lưu COPY_ONLY trước, kiểm lại bằng SELECT), API PMS đã build + chạy lại, đã chụp màn 1366 / 1920 — mỗi trang sáng đúng một mục. CHƯA commit. Môi trường khác chạy `sso-130` (sau `sso-106` · `113` · `128`) TRƯỚC khi triển khai BE + FE và khởi động lại SSO API; dòng quyền SSO mồ côi `Stock/Receive` · `Stock/Detail` đã dọn ở dev bằng `sso-131` (decisions #35; môi trường khác chạy SAU khi triển khai BE + FE); chưa chạy review độc lập (pt-rev) cho đợt tách.
- (2026-12-15) **Phiếu nhập kho** (decisions #32, kiến trúc A-197) ĐÃ DỰNG XONG, đã commit 1af2a86 (cùng lát Tồn kho đưa Kho / Ngày tra vào ô lọc cột, #31): kiến trúc F-12-03 + `StockReceipt.sql`, SQL dev (`2026-12-15_stock-receipt.sql`, `sso-128` đăng ký, `sso-129` cấp QUAN_TRI), BE controller `StockReceipt` (bỏ `Stock/Receive`), FE `features/main/stock-receipt` (M9–M11; bỏ hộp cũ + bản mẫu), review độc lập đã sửa, API chạy lại. Đã thử THẬT 2026-12-15 trên màn (CSDL dev): lưu phiếu số 1 (1 Bia Heineken, Kho chính) rồi huỷ — ghi đúng một dòng Import + một dòng Export đối ứng cùng ngày hệ thống 11/12, tồn về nguyên 96, hai dòng nhật ký, sổ biến động hiện «Nhập hàng» / «Huỷ nhập» + «Phiếu nhập #1» (phiếu số 1 còn lại ở dev, trạng thái Đã huỷ; sổ chỉ ghi thêm nên không xoá). Vòng 2 thật: phiếu số 2 hai dòng, gõ «2,5» + gõ trùng Heineken 1 → gộp 3,5; ô trống / chưa có dòng báo lỗi đúng và không ghi; lưu rồi huỷ → 4 dòng sổ, tồn Heineken và Coca-Cola về nguyên 96 (phiếu số 2 cũng còn ở dev, Đã huỷ). Còn: môi trường khác chạy 3 script SQL trước khi triển khai BE, cấp `StockReceipt/*` cho vai trò khác QUAN_TRI; endpoint chết `Stock/SearchProducts` ĐÃ BỎ theo lời dev 2026-12-15 (decisions #33; chưa commit) — hàng SSO mồ côi `Stock/SearchProducts` và `Stock/Receive` còn trong CSDL, dọn riêng nếu dev muốn.

- (2026-12-15) Màn Tồn kho đã chuyển Kho / Ngày tra vào hàng lọc (decisions #31), đã thao tác thật; đã commit cùng 1af2a86.
- (2026-12-14) Dev bấm thử «Nhập và nhập tiếp» bằng một lần lưu thật; môi trường khác còn phải chạy `sso-088` · `sso-106` · `2026-12-14_stock-count-line-movement-index.sql`, triển khai API và FE cùng đợt.
- (2026-12-13) Tiêu đề nhóm: icon nằm TRONG `h3.g-cluster`, không làm con trực tiếp của `.g-fg__head` (commit ec600b5).
- Còn ở `backlog.md`: số bất biến ở module StockCount; nợ lõi nhãn nút «Lưu và thêm mới».
- Review UX 2026-12-24 (dev chốt, cụm F): Đối soát kho ẩn «Mã giao dịch», tiêu đề hộp «Dòng kho · SP · ngày», Phiếu nhập SAVENEW-NA — xem decisions #37; chưa xem trên trình duyệt.

## Không đụng

- Lõi `PTCore.*` (`src/Core/**`, `src/Services/**`), FE dùng chung `src/Core/FE/**`, phần mềm khác (`src/Apps/<Mã khác>/**`), module khác — hỏi coder trước.

## Lệnh kiểm nhanh

```
dotnet test {app_tests}/{tests_project}.csproj -c Debug -nodeReuse:false --filter "FullyQualifiedName~PMS"
# {host_project}.exe đang chạy giữ khoá DLL (MSB3027/3021, 0 lỗi C#) ⇒ thay bằng (script do repo phần mềm giữ — `{app_root}` = `src/Apps/<Mã>`, đường dẫn LOGIC; thật = `scripts/gate-be.ps1` ở gốc repo phần mềm; hiện chỉ BDS có): powershell -NoProfile -ExecutionPolicy Bypass -File {app_root}/scripts/gate-be.ps1 -Filter "FullyQualifiedName~PMS"
cd {app_fe} && npm run check && npx tsc -p tsconfig.app.json --noEmit && npx ngc -p tsconfig.app.json --noEmit
# screens-check: chạy từ thư mục LÕI (`_bmad/…` chỉ có ở lõi); `{app_contracts}` = `src/Apps/<Mã>/_contracts` (đường dẫn LOGIC — công cụ tự dịch sang repo phần mềm)
powershell -NoProfile -File _bmad/tests/screens-check.ps1 -Module {app_contracts}/modules/Stock
```
