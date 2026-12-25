# Resume — Service

> Điểm vào để làm tiếp module **Service** khi mất phiên. Chuẩn: `_bmad/custom/module-session-standard.md`. File này TỰ LÀM MỚI sau mỗi thay đổi (≤ ~40 dòng).

## ⚠️ Luật vibe (đọc TRƯỚC khi sửa bất cứ thứ gì)

- Vibe = **cùng chuẩn core FE + BE** như mã sinh; dùng lại lõi, cấm viết lại; lõi thiếu → ghi `backlog.md` + hỏi, **không tự vá lõi**.
- Sửa xong **đồng bộ spec** (`api.yaml` / `screens.yaml` / `model.yaml` / `flow.md` / `USAGE.md`) — hoặc `--hotfix` + ghi `drift.md` (hạn 3 ngày).
- **Postflight bắt buộc**: build + test · `/review` (BE) · `/fe-review` + `npm run check` + `tsc` + `ngc` (FE) · `screens-check` (spec) · security / log / perf theo loại. Ghi kết quả vào `history.md` cột `Kiểm` + `fp`.
- **KHÔNG** `git add / commit / push`. Dùng `/vibe` làm điểm vào.

## Mở phiên

1. Đọc [context.md](context.md) + 5 dòng đầu [history.md](history.md) + [drift.md](drift.md) (OPEN) + [decisions.md](decisions.md) (chờ chốt).
2. `node _bmad/tests/module-session-check.mjs --module Service` — có sửa sau lần kiểm cuối không?
3. `git status --short | head -40` (chỉ quan sát).
4. Báo ≤ 10 dòng: trạng thái, drift, việc kế tiếp. **Chờ coder xác nhận trước khi sửa.**

## Trạng thái hiện tại

- Lần kiểm cuối: 2026-12-24 (VIBE) · `fp` = `4578b06755e18d0b`
- Đã sinh: spec 4 tệp + PRD · BE: Domain 6 mới (+ sửa `Service.cs`) · Persistence 15 mới (+ sửa 3) · Application 34 · Controllers 2 · `Export/Service/export.json` · script SSO 1 · test 13 tệp (11 lớp) / 85 ca (thư mục Service) (đo bằng lệnh, xem `gen-module.state.md`)
- Sửa 2026-12-03 (A-142, review danh mục đợt 2 — dev chốt theo đề xuất): khoá lạc quan Sửa + Đổi giá (`ExpectedUpdatedDate`, token `UpdatedDate`, `Next`) · Sửa nạp + chốt KEY_ATTRIBUTE_LOCKED / BILL_TYPE_LOCKED / BOUND_TO_CONFIG trong Serializable · Xoá đơn Serializable · 5 lô `MapFailure` + `Next(ctx.Now)`, Xoá lô `ValidateInTransaction` · Đặt Sử dụng đọc lại loại cha / kho trong PerRow · FE `hotelTurn` / `sameTurn` (cả Đổi thuế / phí qua 2 lần chờ) / `hotelChanged` / `withEditStamp` · cột Trạng thái bỏ width tay · test bind «?unitIds=1,2» (decisions #24–#28)
- Drift OPEN: 0
- Sửa 2026-12-03 (A-143, re-review đợt 2 Lô 1 — dev chốt theo đề xuất): «Đặt Ngừng sử dụng» lô đọc lại dòng gán trong Serializable từng dòng · Đổi giá tắt IsNET chạy Serializable · lô Đổi thuế / phí ghi mỗi dịch vụ một dòng «cũ → mới» (`RowAuditAction`) · test hàng mất ⇒ NotFound + test trực tiếp `HotelScopedDbContext` khoá tổ hợp (decisions #29–#31)
- Sửa 2026-12-03 (A-145, review toàn bộ danh mục — dev chốt theo đề xuất): sso-072 bỏ quyền `Service/Detail` thừa (Service nay 5 hành động; HotelServiceBinding giữ 3) + khối gỡ Detail cuối tệp · bốn cột cờ `isNET` / `isAllowEditPrice` / `isDiscountTrans` / `isCash` bỏ width tay (UL27) · PRD quyền + menu «Thiết lập ▸ Dịch vụ và sản phẩm» (decisions #32)
- Quyết định chờ coder chốt: 0 (xem [decisions.md](decisions.md))

## Việc kế tiếp

- (2026-12-24, ĐỢT REVIEW UX cụm H — CHỈ FE, ĐÃ SỬA, CHỜ điều phối ghi history) Đợt review UX 2026-12-24 (cụm H): ô lọc Loại dịch vụ nạp sẵn, lưới 4 cột ở hộp Sửa, hộp đổi thuế hàng loạt không xám nút, pill, chặn xoá nêu bảng. Spec đã theo mã (screens.yaml / ui-design / ui-debt / decisions #mới). Ghi chú: CHỈ FE, không đổi nghiệp vụ / BE / API; module-session-check FAIL S5 là đúng tới khi điều phối ghi history.
- Điều phối chạy khối «A-145 — gỡ Detail thừa» cuối script trên SSO dev (thu RoleDetail + xoá RoleAction Detail), khởi động lại API SSO.
- Review độc lập lượt A-145 rồi điều phối ghi dòng `history`; dev xem màn thật (Sửa / Đổi giá hai tab, đổi khách sạn khi hộp mở, Đổi thuế hàng loạt).
- Nợ còn: [backlog.md](backlog.md) (Serializable thật trên SQL Server, CHECK 48 advancedExclude, guard Edit null ở tầng dịch vụ).

## Không đụng

- Lõi `PTCore.*` (`src/Core/**`, `src/Services/**`), FE dùng chung `src/Core/FE/**`, phần mềm khác (`src/Apps/<Mã khác>/**`), module khác — hỏi coder trước.

## Lệnh kiểm nhanh

```
dotnet test {app_tests}/{tests_project}.csproj -c Debug -nodeReuse:false --filter "FullyQualifiedName~PMS"
# {host_project}.exe đang chạy giữ khoá DLL (MSB3027/3021, 0 lỗi C#) ⇒ thay bằng (script do repo phần mềm giữ — `{app_root}` = `src/Apps/<Mã>`, đường dẫn LOGIC; thật = `scripts/gate-be.ps1` ở gốc repo phần mềm; hiện chỉ BDS có): powershell -NoProfile -ExecutionPolicy Bypass -File {app_root}/scripts/gate-be.ps1 -Filter "FullyQualifiedName~PMS"
cd {app_fe} && npm run check && npx tsc -p tsconfig.app.json --noEmit && npx ngc -p tsconfig.app.json --noEmit
# screens-check: chạy từ thư mục LÕI (`_bmad/…` chỉ có ở lõi); `{app_contracts}` = `src/Apps/<Mã>/_contracts` (đường dẫn LOGIC — công cụ tự dịch sang repo phần mềm)
powershell -NoProfile -File _bmad/tests/screens-check.ps1 -Module {app_contracts}/modules/Service
```
