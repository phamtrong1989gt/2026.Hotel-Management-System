# Resume — RoomType

> Điểm vào để làm tiếp module **RoomType** khi mất phiên. Chuẩn: `_bmad/custom/module-session-standard.md`. File này TỰ LÀM MỚI sau mỗi thay đổi (≤ ~40 dòng).

## ⚠️ Luật vibe (đọc TRƯỚC khi sửa bất cứ thứ gì)

- Vibe = **cùng chuẩn core FE + BE** như mã sinh; dùng lại lõi, cấm viết lại; lõi thiếu → ghi `backlog.md` + hỏi, **không tự vá lõi**.
- Sửa xong **đồng bộ spec** (`api.yaml` / `screens.yaml` / `model.yaml` / `flow.md` / `USAGE.md`) — hoặc `--hotfix` + ghi `drift.md` (hạn 3 ngày).
- **Postflight bắt buộc**: build + test · `/review` (BE) · `/fe-review` + `npm run check` + `tsc` + `ngc` (FE) · `screens-check` (spec) · security / log / perf theo loại. Ghi kết quả vào `history.md` cột `Kiểm` + `fp`.
- **KHÔNG** `git add / commit / push`. Dùng `/vibe` làm điểm vào.

## Mở phiên

1. Đọc [context.md](context.md) + 5 dòng đầu [history.md](history.md) + [drift.md](drift.md) (OPEN) + [decisions.md](decisions.md) (chờ chốt).
2. `node _bmad/tests/module-session-check.mjs --module RoomType` — có sửa sau lần kiểm cuối không?
3. `git status --short | head -40` (chỉ quan sát).
4. Báo ≤ 10 dòng: trạng thái, drift, việc kế tiếp. **Chờ coder xác nhận trước khi sửa.**

## Trạng thái hiện tại

- Lần kiểm cuối (history): 2026-12-03 (FIX) · `fp` = `78d0aae019885837` — đã sửa sau đó (A-145)
- Đã có: spec (PRD + module / model / api / screens.yaml) · BE `RoomTypeService` (.cs / .Read / .Batch / .Helpers) + nhập / xuất Excel · test BE 14 tệp (`BE/Tests/App.Tests.PMS/Modules/RoomType`, có `RoomTypeReviewA145Tests`) · FE `features/main/room-type` + test node `room-type.util` · script SSO `sso-067` (4 hành động Index · Edit · Delete · Export — Detail bỏ A-145)
- Drift OPEN: 0
- Quyết định chờ coder chốt: 0 (xem [decisions.md](decisions.md))

## Việc kế tiếp
- 2026-12-26 (lượt «tồn phòng», decisions #23, A-231; BE + spec, CHƯA commit): ngừng loại phòng bị chặn khi còn phòng đã đặt hoặc đang ở (`STAY_ACTIVE`), lấy khoá tồn. Thử API thật 26/12: không chạm được STAY_ACTIVE (luật «còn phòng Sử dụng» chặn trước) — nhánh này chỉ test tự động phủ. CÒN LẠI: câu R-02-04-23 còn chữ «phòng-đơn» (backlog).
- (2026-12-24, ĐỢT REVIEW UX cụm H — CHỈ FE, ĐÃ SỬA, CHỜ điều phối ghi history) Đợt review UX 2026-12-24 (cụm H): «Lịch sử» hiện thẳng, pill trạng thái, chặn xoá nêu bảng + «Ngừng sử dụng thay vì xoá», chính tả. Spec đã theo mã (screens.yaml / ui-design / ui-debt / decisions #mới). Ghi chú: CHỈ FE, không đổi nghiệp vụ / BE / API; module-session-check FAIL S5 là đúng tới khi điều phối ghi history.
- Hội trường «Không lưu trú» (A-190, 2026-12-14): đã có mã. Khởi động lại API bản mới; CSDL khác chạy `scripts/sql/2026-12-14_room-type-khong-luu-tru.sql` TRƯỚC API; bấm thử khi có loại phòng hội trường.

- Đợt sửa A-145 (2026-12-03, review toàn bộ danh mục Lô 3 — dev chốt theo đề xuất) ĐÃ SỬA, CHỜ điều phối: gate cây thật + ghi dòng history FIX + chốt `fp` (`module-session-check` hiện FAIL S5 là đúng — sửa sau lần kiểm cuối). Chi tiết: [decisions.md](decisions.md) dòng A-145 cuối bảng.
- Điều phối chạy khối «A-145 — gỡ Detail thừa» cuối `scripts/sql/2026-11-22_sso-067_room-type.sql` trên CSDL SSO dev (gỡ `RoomType/Detail`), rồi khởi động lại API SSO.

## Không đụng

- Lõi `PTCore.*` (`src/Core/**`, `src/Services/**`), FE dùng chung `src/Core/FE/**`, phần mềm khác (`src/Apps/<Mã khác>/**`), module khác — hỏi coder trước.

## Lệnh kiểm nhanh

```
dotnet test BE/Tests/App.Tests.PMS/App.Tests.PMS.csproj -c Release --filter "FullyQualifiedName~Modules.RoomType"
# API PMS dev đang chạy giữ khoá DLL bản Debug (MSB3027) ⇒ luôn build / test bản Release; qua khoá: node scripts/tab-lock.mjs run --name build --repo <hms-pms> --owner RoomType -- dotnet …
cd FE && npm run check && npx tsc -p tsconfig.app.json --noEmit && npx ngc -p tsconfig.app.json --noEmit
# screens-check: chạy từ thư mục LÕI (`_bmad/…` chỉ có ở lõi)
powershell -NoProfile -File _bmad/tests/screens-check.ps1 -Module {app_contracts}/modules/RoomType
```
