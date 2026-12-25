# Resume — Shift

> Điểm vào để làm tiếp module **Shift** khi mất phiên. Chuẩn: `_bmad/custom/module-session-standard.md`. File này TỰ LÀM MỚI sau mỗi thay đổi (≤ ~40 dòng).

## ⚠️ Luật vibe (đọc TRƯỚC khi sửa bất cứ thứ gì)

- Vibe = **cùng chuẩn core FE + BE** như mã sinh; dùng lại lõi, cấm viết lại; lõi thiếu → ghi `backlog.md` + hỏi, **không tự vá lõi**.
- Sửa xong **đồng bộ spec** (`api.yaml` / `screens.yaml` / `model.yaml` / `flow.md` / `USAGE.md`) — hoặc `--hotfix` + ghi `drift.md` (hạn 3 ngày).
- **Postflight bắt buộc**: build + test · `/review` (BE) · `/fe-review` + `npm run check` + `tsc` + `ngc` (FE) · `screens-check` (spec) · security / log / perf theo loại. Ghi kết quả vào `history.md` cột `Kiểm` + `fp`.
- **KHÔNG** `git add / commit / push` trong lượt vibe (chỉ khi coder yêu cầu). Dùng `/vibe` làm điểm vào.

## Mở phiên

1. Đọc [context.md](context.md) + 5 dòng đầu [history.md](history.md) + [drift.md](drift.md) (OPEN) + [decisions.md](decisions.md) (chờ chốt).
2. `node _bmad/tests/module-session-check.mjs --module Shift` — có sửa sau lần kiểm cuối không?
3. `git status --short | head -40` (chỉ quan sát).
4. Báo ≤ 10 dòng: trạng thái, drift, việc kế tiếp. **Chờ coder xác nhận trước khi sửa.**

## Trạng thái hiện tại — ĐÃ ĐÓNG đợt UI/UX (2026-12-13)

- Đã commit trên nhánh `feat/arch-init-pms` (chưa push). Drift OPEN: 0. Lần kiểm cuối `fp` = `2f0a09963045df5a`.
- Màn: «Ca làm việc» = trang «Ca của tôi» hai cột + hộp «Tra cứu ca» + hộp «Yêu cầu đóng ca» (lọc cột, chip trạng thái); hộp «Đóng ca», hộp «Chi tiết» tiền mặt trong ca.
- Luật chính: sổ ca bám NGÀY HỆ THỐNG (#43…#46) · còn ca chưa đóng thì Đóng ngày CHẶN (#47 / A-178) · CF-44 «một két chung» mặc định BẬT khi chưa lưu tham số (#49 / A-180).
- SQL dev đã chạy trên HMS.OPER: `2026-12-12_ca-ngay-he-thong.sql` và `…-dot-2.sql`. Môi trường khác phải chạy hai script này trước khi dùng bản mới.
- Kiểm cuối: BE Shift 352/352 · node Shift 142/142 · tsc, ngc sạch · screens-check PASS. Soát độc lập: 1 lỗi lớn + 3 nhỏ đã sửa (chưa soát lại sau khi sửa).

## Việc kế tiếp
- (2026-12-24) dev 2026-12-24 chốt review UX (decisions #60, cụm D): FE-only — Tra cứu ca hai nút, nút chính không khoá theo form, ô vẽ ngay khi mở, bỏ mã ca trên màn; test `shift-ux-review` + đột biến xanh; CHƯA chụp màn thật. Việc chưa làm ở backlog.md.

- (2026-12-17) Dashboard (OperationsReport, lệnh GetOverview) đọc IShiftService.Count (chip Open) + CountCloseRequestsAsync (chip Pending) của module này, chỉ đọc; đổi ý nghĩa / chữ ký thì chạy lại test OperationsReportOverview*.
- Không còn quyết định treo trong [decisions.md](decisions.md) (6 mục chốt 2026-12-13).
- [backlog.md](backlog.md): các hộp chưa bấm thử vì dev thiếu dữ liệu · #31 (Folio) · mục lõi · vài ý để sau.

## Không đụng

- Lõi `PTCore.*` (`src/Core/**`, `src/Services/**`), FE dùng chung `src/Core/FE/**`, phần mềm khác (`src/Apps/<Mã khác>/**`), module khác — hỏi coder trước.

## Lệnh kiểm nhanh (từ gốc `hms-pms`)

```
dotnet test BE/Tests/App.Tests.PMS --filter "FullyQualifiedName~Modules.Shift"
cd FE && npm run i18n:build && npx tsc -p tsconfig.app.json --noEmit && npx ngc -p tsconfig.app.json --noEmit
node --test FE/scripts/tests/shift-*.test.mjs
# screens-check: chạy từ thư mục LÕI
powershell -NoProfile -File _bmad/tests/screens-check.ps1 -Module "<đường dẫn hms-pms>/_contracts/modules/Shift"
```
