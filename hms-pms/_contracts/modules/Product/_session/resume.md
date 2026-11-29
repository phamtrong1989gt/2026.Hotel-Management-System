# Resume — Product

> Điểm vào để làm tiếp module **Product** khi mất phiên. Chuẩn: `_bmad/custom/module-session-standard.md`. File này TỰ LÀM MỚI sau mỗi thay đổi (≤ ~40 dòng).

## ⚠️ Luật vibe (đọc TRƯỚC khi sửa bất cứ thứ gì)

- Vibe = **cùng chuẩn core FE + BE** như mã sinh; dùng lại lõi, cấm viết lại; lõi thiếu → ghi `backlog.md` + hỏi, **không tự vá lõi**.
- Sửa xong **đồng bộ spec** (`api.yaml` / `screens.yaml` / `model.yaml` / `flow.md` / `USAGE.md`) — hoặc `--hotfix` + ghi `drift.md` (hạn 3 ngày).
- **Postflight bắt buộc**: build + test · `/review` (BE) · `/fe-review` + `npm run check` + `tsc` + `ngc` (FE) · `screens-check` (spec) · security / log / perf theo loại. Ghi kết quả vào `history.md` cột `Kiểm` + `fp`.
- **KHÔNG** `git add / commit / push`. Dùng `/vibe` làm điểm vào.

## Mở phiên

1. Đọc [context.md](context.md) + 5 dòng đầu [history.md](history.md) + [drift.md](drift.md) (OPEN) + [decisions.md](decisions.md) (chờ chốt).
2. `node _bmad/tests/module-session-check.mjs --module Product` — có sửa sau lần kiểm cuối không?
3. `git status --short | head -40` (chỉ quan sát).
4. Báo ≤ 10 dòng: trạng thái, drift, việc kế tiếp. **Chờ coder xác nhận trước khi sửa.**

## Trạng thái hiện tại

- Lần kiểm cuối: 2026-11-28 (FIX) · `fp` = `fc964aa12316a07c`
- Đã sinh (2026-11-26): spec (PRD + 4 yaml + ui-debt) · BE (dịch vụ, controller 17 endpoint gồm `SearchUnits` — A-97, nhập / xuất, StockCountLine) · script `sso-078` · FE `features/main/product` (route `product`) · test `Modules/Product` + node `scripts/tests/product-*.test.mjs`
- Sửa 2026-11-27 (dev chốt + review): tìm dịch vụ phía máy chủ · chữ «phân hệ Kho» · câu trần ngưỡng tồn · chú thích cũ / summary · test nhập dòng lỗi cùng Mã · CHƯA xem trên trình duyệt
- Drift OPEN: 0
- Quyết định chờ coder chốt: 0 (xem [decisions.md](decisions.md))

## Việc kế tiếp

- 2026-11-26 /vibe MeasureUnit (A-97) đã sửa phần ĐƠN VỊ TÍNH của module này (endpoint `SearchUnits`, kiểm cùng khách sạn, FE ô chọn / ô lọc) — review cùng lượt MeasureUnit rồi ghi dòng `history`.

- Review độc lập lượt sửa; dev tự chạy `sso-078` rồi xem màn thật.

## Không đụng

- Lõi `PTCore.*` (`src/Core/**`, `src/Services/**`), FE dùng chung `src/Core/FE/**`, phần mềm khác (`src/Apps/<Mã khác>/**`), module khác — hỏi coder trước.

## Lệnh kiểm nhanh

```
dotnet test BE/Tests/App.Tests.PMS/App.Tests.PMS.csproj -c Release -nodeReuse:false --filter "FullyQualifiedName~Modules.Product."
cd FE && node --test scripts/tests/product-*.test.mjs && npm run check && npx tsc -p tsconfig.app.json --noEmit && npx ngc -p tsconfig.app.json --noEmit
# screens-check: chạy từ thư mục LÕI
powershell -NoProfile -File _bmad/tests/screens-check.ps1 -Module <repo hms-pms>/_contracts/modules/Product
```
