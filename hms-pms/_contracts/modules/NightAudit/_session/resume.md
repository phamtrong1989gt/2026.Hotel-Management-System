# Resume — NightAudit

> Điểm vào để làm tiếp module **NightAudit** khi mất phiên. Chuẩn: `_bmad/custom/module-session-standard.md`. File này TỰ LÀM MỚI sau mỗi thay đổi (≤ ~40 dòng).

## ⚠️ Luật vibe (đọc TRƯỚC khi sửa bất cứ thứ gì)

- Vibe = **cùng chuẩn core FE + BE** như mã sinh; dùng lại lõi, cấm viết lại; lõi thiếu → ghi `backlog.md` + hỏi, **không tự vá lõi**.
- Sửa xong **đồng bộ spec** (`api.yaml` / `screens.yaml` / `model.yaml` / `flow.md` / `USAGE.md`) — hoặc `--hotfix` + ghi `drift.md` (hạn 3 ngày).
- **Postflight bắt buộc**: build + test · `/review` (BE) · `/fe-review` + `npm run check` + `tsc` + `ngc` (FE) · `screens-check` (spec) · security / log / perf theo loại. Ghi kết quả vào `history.md` cột `Kiểm` + `fp`.
- **KHÔNG** `git add / commit / push`. Dùng `/vibe` làm điểm vào.

## Mở phiên

1. Đọc [context.md](context.md) + 5 dòng đầu [history.md](history.md) + [drift.md](drift.md) (OPEN) + [decisions.md](decisions.md) (chờ chốt).
2. `node _bmad/tests/module-session-check.mjs --module NightAudit` — có sửa sau lần kiểm cuối không?
3. `git status --short | head -40` (chỉ quan sát).
4. Báo ≤ 10 dòng: trạng thái, drift, việc kế tiếp. **Chờ coder xác nhận trước khi sửa.**

## Trạng thái hiện tại

- Lần kiểm cuối: 2026-12-29 (VIBE) · `fp` = `9688ec173b77fdec`
- Đã sinh 2026-11-26 → 12-01 (ba đợt, F-11-01…06, spec + BE + FE); 2026-12-12 / 13 vẽ lại giao diện (một trang «Ngày hệ thống» + các hộp, decisions #40…#46), soát lệch BE↔FE (#47, #48), bỏ hoá đơn điện tử khỏi đóng ngày (#49), dọn để đóng (#50). Bảng `NightAuditLog` + quyền đã có ở CSDL dev (hộp Đóng ngày chạy được trên màn thật).
- Drift OPEN: 0
- Quyết định chờ coder chốt: 0 (xem [decisions.md](decisions.md))

## Việc kế tiếp
- 2026-12-28 (Reservation #185, A-247): điều kiện NA-02 / NA-03 / NA-04 chuyển vào `ReservationDayWorkRules`, dùng chung với nhãn «Hôm nay: n việc» của đơn; kết quả kiểm Đóng ngày không đổi (test `DoiChieu_CungKetQuaVoiKiemDongNgay`). Cùng ngày NA-07 và NA-19 tách hàm phạm vi để dùng chung như vậy (Reservation #186, A-248).
- (2026-12-24) dev 2026-12-24 chốt review UX (decisions #52, cụm D): FE-only — nút chính xác nhận không khoá theo form, lỗi theo ô ở Rà soát / Sửa ngày, hỏi bỏ thay đổi khi đóng, số kiểu Việt, bỏ mã NA-nn / «ms» trên màn, Đóng ngày xong đóng cả hộp; test `night-audit-ux-review` + đột biến xanh; CHƯA chụp màn thật. Còn lại ở backlog.md.

- (2026-12-17) Dashboard (OperationsReport, lệnh GetOverview) đọc INightAuditService.GetCurrentDate (LagDays) của module này, chỉ đọc; đổi ý nghĩa / chữ ký thì chạy lại test OperationsReportOverview*.
- (2026-12-13) Test `night-audit-names` bỏ dòng kiểm màn danh sách thu chi đã xoá (commit 5239830).
- **TẠM ĐÓNG 2026-12-13** (dev: «tạm đóng sẽ chờ yêu cầu test full luồng sau»). Phần dọn (decisions #50) đã commit cục bộ, chưa push; BE trên bản sạch 4598/4598. Chờ dev yêu cầu **test full luồng**.
- Khi test full luồng: xem cả hộp xác nhận đóng ngày, Nhật ký, Rà soát trên màn thật (chưa chụp); thử khoá XLOCK / HOLDLOCK của Đóng ngày trên SQL Server thật (mới kiểm bằng giàn SQLite).
- Chờ dev chốt: NA-19 phòng đã Check-out thiếu tiền đêm cũ — link sang Folio nhưng không ghi được đêm đó (chỉ gặp với dữ liệu bất thường).
- (2026-12-14) Lượt phụ phí đến sớm / về muộn chạm `PmsModule.cs` ở khối riêng của nó — không có việc cho module này.

## Không đụng

- Lõi `PTCore.*` (`src/Core/**`, `src/Services/**`), FE dùng chung `src/Core/FE/**`, phần mềm khác (`src/Apps/<Mã khác>/**`), module khác — hỏi coder trước.

## Lệnh kiểm nhanh

```
dotnet test {app_tests}/{tests_project}.csproj -c Debug -nodeReuse:false --filter "FullyQualifiedName~PMS"
# {host_project}.exe đang chạy giữ khoá DLL (MSB3027/3021, 0 lỗi C#) ⇒ thay bằng (script do repo phần mềm giữ — `{app_root}` = `src/Apps/<Mã>`, đường dẫn LOGIC; thật = `scripts/gate-be.ps1` ở gốc repo phần mềm; hiện chỉ BDS có): powershell -NoProfile -ExecutionPolicy Bypass -File {app_root}/scripts/gate-be.ps1 -Filter "FullyQualifiedName~PMS"
cd {app_fe} && npm run check && npx tsc -p tsconfig.app.json --noEmit && npx ngc -p tsconfig.app.json --noEmit
# screens-check: chạy từ thư mục LÕI (`_bmad/…` chỉ có ở lõi); `{app_contracts}` = `src/Apps/<Mã>/_contracts` (đường dẫn LOGIC — công cụ tự dịch sang repo phần mềm)
powershell -NoProfile -File _bmad/tests/screens-check.ps1 -Module {app_contracts}/modules/NightAudit
```
