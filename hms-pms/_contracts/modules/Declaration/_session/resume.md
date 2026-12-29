# Resume — Declaration

> Điểm vào để làm tiếp module **Declaration** khi mất phiên. Chuẩn: `_bmad/custom/module-session-standard.md`. File này TỰ LÀM MỚI sau mỗi thay đổi (≤ ~40 dòng).

## ⚠️ Luật vibe (đọc TRƯỚC khi sửa bất cứ thứ gì)

- Vibe = **cùng chuẩn core FE + BE** như mã sinh; dùng lại lõi, cấm viết lại; lõi thiếu → ghi `backlog.md` + hỏi, **không tự vá lõi**.
- Sửa xong **đồng bộ spec** (`api.yaml` / `screens.yaml` / `model.yaml` / `flow.md` / `USAGE.md`) — hoặc `--hotfix` + ghi `drift.md` (hạn 3 ngày).
- **Postflight bắt buộc**: build + test · `/review` (BE) · `/fe-review` + `npm run check` + `tsc` + `ngc` (FE) · `screens-check` (spec) · security / log / perf theo loại. Ghi kết quả vào `history.md` cột `Kiểm` + `fp`.
- **KHÔNG** `git add / commit / push`. Dùng `/vibe` làm điểm vào.

## Mở phiên

1. Đọc [context.md](context.md) + 5 dòng đầu [history.md](history.md) + [drift.md](drift.md) (OPEN) + [decisions.md](decisions.md) (chờ chốt).
2. `node _bmad/tests/module-session-check.mjs --module Declaration` — có sửa sau lần kiểm cuối không?
3. `git status --short | head -40` (chỉ quan sát).
4. Báo ≤ 10 dòng: trạng thái, drift, việc kế tiếp. **Chờ coder xác nhận trước khi sửa.**

## Trạng thái hiện tại

- Lần kiểm cuối: 2026-12-29 (VIBE) · `fp` = `e49f1afcae91f20a`
- Đã sinh: spec · BE · FE · test; 2026-12-13 đã gộp màn (1 màn chính + 3 hộp danh sách), đã rà soát độc lập HAI lần, đã sửa các điểm của lần hai (phần sửa đợt cuối chưa rà lại độc lập). CHƯA đóng: chưa chạy tay luồng xuất file trên màn thật.
- Drift OPEN: 0
- Quyết định chờ coder chốt: 0 (xem [decisions.md](decisions.md))

## Việc kế tiếp
- 2026-12-29 (dev «cho NA-31 tính theo từng khách luôn đi», decisions #35, A-250; đã commit 29/12): NA-31, dòng báo trên màn và nhãn «Hôm nay» của đơn dùng chung `DeclarationMissingRecords`, đếm theo từng khách. Khởi động lại API 5701 và máy chủ giao diện mới thấy.
- 2026-12-25 (review độc lập G-1, decisions #31, R-07-01-53 / R-07-07-36): khách gỡ TRƯỚC khi phòng nhận phòng không lập hồ sơ, không vào tệp xuất / danh sách giao công an (`DeclarationRules.LeftBeforeArrival`, «nghi ngờ thì giữ khách»). Hồ sơ cũ chỉ hết hiệu lực khi bấm «Làm mới». CHỜ DEV: thêm cột đánh dấu ở module Đặt phòng để hết phải suy luận; hồ sơ Đã khai báo của người chưa đến có cần «Cần huỷ khai báo» không.
- 2026-12-24 (đợt sửa sau review độc lập, decisions #29; CHƯA ghi history — điều phối ghi một lần): R7 dải `.dcs__warn` chỉ giữ chỗ tới khi thẻ đếm về; R12-E câu đọc được cho 5 mã lý do còn thiếu (`ERR-BUSY` · `BATCH_FAILED` · `READ_FAILED` · `NOT_ELIGIBLE` · `FAILED`), test đọc BE để mã mới thiếu câu thì đỏ.
- 2026-12-24 (review UX cụm E, chỉ FE; decisions #28): hộp công an khoá Xuất / In khi bộ lọc đã đổi chưa Xem lại (S8), «Hồ sơ bị loại» hiện tên + mã đặt phòng + lý do đọc được (S1e), hộp xác nhận xuất gọn (S1g). CHƯA làm: «Quá hạn 75 giờ…», nhóm «Phiên bản», câu hỏi «định dạng chạy thử nộp được cổng chưa» (xem backlog). Orchestrator còn phải ghi dòng history.
- 2026-12-24: dev CHỐT giữ nguyên hạn khai báo khi ngày hệ thống trễ (decisions #27, F1): Check-in vẫn báo «Quá hạn» ngay, NA-05 chỉ cảnh báo. Không còn mục chờ chốt.
- Hội trường «Không lưu trú» (A-190, 2026-12-14): đã có mã. Khởi động lại API bản mới; CSDL khác chạy `scripts/sql/2026-12-14_room-type-khong-luu-tru.sql` TRƯỚC API; bấm thử khi có loại phòng hội trường.

1. Chạy tay trên màn thật: xuất file → xác nhận → báo lỗi → khai báo lại; in thử (API PMS đã khởi động lại bằng mã mới ngày 2026-12-13).
2. Đã commit: c12038a, 9845b9f (đã có trên origin) và đợt sửa rà soát lần 2 (chưa push).

## Không đụng

- Lõi `PTCore.*` (`src/Core/**`, `src/Services/**`), FE dùng chung `src/Core/FE/**`, phần mềm khác (`src/Apps/<Mã khác>/**`), module khác — hỏi coder trước.

## Lệnh kiểm nhanh

```
dotnet test {app_tests}/{tests_project}.csproj -c Debug -nodeReuse:false --filter "FullyQualifiedName~PMS"
# {host_project}.exe đang chạy giữ khoá DLL (MSB3027/3021, 0 lỗi C#) ⇒ thay bằng (script do repo phần mềm giữ — `{app_root}` = `src/Apps/<Mã>`, đường dẫn LOGIC; thật = `scripts/gate-be.ps1` ở gốc repo phần mềm; hiện chỉ BDS có): powershell -NoProfile -ExecutionPolicy Bypass -File {app_root}/scripts/gate-be.ps1 -Filter "FullyQualifiedName~PMS"
cd {app_fe} && npm run check && npx tsc -p tsconfig.app.json --noEmit && npx ngc -p tsconfig.app.json --noEmit
# screens-check: chạy từ thư mục LÕI (`_bmad/…` chỉ có ở lõi); `{app_contracts}` = `src/Apps/<Mã>/_contracts` (đường dẫn LOGIC — công cụ tự dịch sang repo phần mềm)
powershell -NoProfile -File _bmad/tests/screens-check.ps1 -Module {app_contracts}/modules/Declaration
```
