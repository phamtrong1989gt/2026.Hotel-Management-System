# Resume — Complaint

> Điểm vào để làm tiếp module **Complaint** khi mất phiên. Chuẩn: `_bmad/custom/module-session-standard.md`. File này TỰ LÀM MỚI sau mỗi thay đổi (≤ ~40 dòng).

## ⚠️ Luật vibe (đọc TRƯỚC khi sửa bất cứ thứ gì)

- Vibe = **cùng chuẩn core FE + BE** như mã sinh; dùng lại lõi, cấm viết lại; lõi thiếu → ghi `backlog.md` + hỏi, **không tự vá lõi**.
- Sửa xong **đồng bộ spec** (`api.yaml` / `screens.yaml` / `model.yaml` / `flow.md` / `USAGE.md`) — hoặc `--hotfix` + ghi `drift.md` (hạn 3 ngày).
- **Postflight bắt buộc**: build + test · `/review` (BE) · `/fe-review` + `npm run check` + `tsc` + `ngc` (FE) · `screens-check` (spec) · security / log / perf theo loại. Ghi kết quả vào `history.md` cột `Kiểm` + `fp`.
- **KHÔNG** `git add / commit / push`. Dùng `/vibe` làm điểm vào.
- GIỮ: đền bù CHỈ qua `IFolioCompensationPoster` (không ghi thẳng Transaction); đọc giao dịch CHỈ qua `IFolioTransactionView`; khoá Complaint là khoá CUỐI; K56 / GATE-11 / EV-15 hoãn (DEV CHỐT 1).

## Mở phiên

1. Đọc [context.md](context.md) + 5 dòng đầu [history.md](history.md) + [drift.md](drift.md) (OPEN) + [decisions.md](decisions.md) (chờ chốt).
2. `node _bmad/tests/module-session-check.mjs --module Complaint` — có sửa sau lần kiểm cuối không?
3. `git status --short | head -40` (chỉ quan sát).
4. Báo ≤ 10 dòng: trạng thái, drift, việc kế tiếp. **Chờ coder xác nhận trước khi sửa.**

## Trạng thái hiện tại

- Lần ghi history cuối: 2026-12-03 (FIX — tác dụng phụ chéo) · `fp` = `4ebdf80d9bafbad0`. Lượt A-145 (2026-12-03, dưới đây) **CHƯA ghi history** (điều phối ghi sau gate cuối) ⇒ `module-session-check` S5 FAIL là dự kiến
- Hiện trạng: ĐÃ sinh spec + BE + FE (`features/main/complaint`, test node `complaint-util` / `complaint-wiring`) cho F-13-01…04 (trừ K56, DEV CHỐT 1); deadlock 1205 ⇒ ERR-BUSY (#25)
- A-145: Thêm / Sửa đọc lại loại khiếu nại dưới khoá chia sẻ giữ tới commit (`IComplaintRowLock.LockCategoryAsync`) — test `ComplaintCategoryLockTests` 6 ca (decisions #27)
- Drift OPEN: 0
- Quyết định chờ coder chốt: 1 (xem [decisions.md](decisions.md))

## Việc kế tiếp

- (2026-12-17) Dashboard (OperationsReport, lệnh GetOverview) đọc IComplaintService.Summary của module này, chỉ đọc; đổi ý nghĩa / chữ ký thì chạy lại test OperationsReportOverview*.
- Điều phối: ghi history lượt A-145; kiểm khoá loại trên SQL Server thật (khoá giả ở SQLite chỉ chứng minh thứ tự + nằm trong giao dịch); chạy `sso-104` (`@ConfirmDb`, `@DryRun = 1` trước) nếu chưa chạy.
- Dev: tự build FE và xem màn khiếu nại trong trình duyệt. Backlog: [backlog.md](backlog.md).

## Không đụng

- Lõi `PTCore.*` (`src/Core/**`, `src/Services/**`), FE dùng chung `src/Core/FE/**`, phần mềm khác (`src/Apps/<Mã khác>/**`), module khác — hỏi coder trước.

## Lệnh kiểm nhanh

```
dotnet test BE/Tests/App.Tests.PMS -c Release --filter "FullyQualifiedName~Complaint"
# {host_project}.exe đang chạy giữ khoá DLL (MSB3027/3021, 0 lỗi C#) ⇒ thay bằng (script do repo phần mềm giữ — `{app_root}` = `src/Apps/<Mã>`, đường dẫn LOGIC; thật = `scripts/gate-be.ps1` ở gốc repo phần mềm; hiện chỉ BDS có): powershell -NoProfile -ExecutionPolicy Bypass -File {app_root}/scripts/gate-be.ps1 -Filter "FullyQualifiedName~PMS"
cd {app_fe} && npm run check && npx tsc -p tsconfig.app.json --noEmit && npx ngc -p tsconfig.app.json --noEmit
# screens-check: chạy từ thư mục LÕI (`_bmad/…` chỉ có ở lõi); `{app_contracts}` = `src/Apps/<Mã>/_contracts` (đường dẫn LOGIC — công cụ tự dịch sang repo phần mềm)
powershell -NoProfile -File _bmad/tests/screens-check.ps1 -Module {app_contracts}/modules/Complaint
```
