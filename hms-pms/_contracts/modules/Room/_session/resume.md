# Resume — Room

> Điểm vào để làm tiếp module **Room** khi mất phiên. Chuẩn: `_bmad/custom/module-session-standard.md`. File này TỰ LÀM MỚI sau mỗi thay đổi (≤ ~40 dòng).

## ⚠️ Luật vibe (đọc TRƯỚC khi sửa bất cứ thứ gì)

- Vibe = **cùng chuẩn core FE + BE** như mã sinh; dùng lại lõi, cấm viết lại; lõi thiếu → ghi `backlog.md` + hỏi, **không tự vá lõi**.
- Sửa xong **đồng bộ spec** (`api.yaml` / `screens.yaml` / `model.yaml` / `flow.md` / `USAGE.md`) — hoặc `--hotfix` + ghi `drift.md` (hạn 3 ngày).
- **Postflight bắt buộc**: build + test · `/review` (BE) · `/fe-review` + `npm run check` + `tsc` + `ngc` (FE) · `screens-check` (spec) · security / log / perf theo loại. Ghi kết quả vào `history.md` cột `Kiểm` + `fp`.
- **KHÔNG** `git add / commit / push`. Dùng `/vibe` làm điểm vào.

## Mở phiên

1. Đọc [context.md](context.md) + 5 dòng đầu [history.md](history.md) + [drift.md](drift.md) (OPEN) + [decisions.md](decisions.md) (chờ chốt).
2. `node _bmad/tests/module-session-check.mjs --module Room` — có sửa sau lần kiểm cuối không?
3. `git status --short | head -40` (chỉ quan sát).
4. Báo ≤ 10 dòng: trạng thái, drift, việc kế tiếp. **Chờ coder xác nhận trước khi sửa.**

## Trạng thái hiện tại

- Lần kiểm cuối: 2026-12-31 (VIBE) · `fp` = `029fa5521b295a51`
- Hiện trạng (2026-12-03, A-145 Lô 7): spec 5 tệp + PRD · BE 22 endpoint (6 tệp RoomService) · test BE 51 ca (`Modules/Room`) · FE màn `room` (27 tệp: M1 · M2 + 2 khối con · M3 · hộp hàng loạt · i18n vi/en) + node test `room-wiring` 29 ca · `room.util` 28 ca · `room-note-options` 12 ca · `room-connection-pick` 3 ca
- A-145 đã sửa: bỏ `Room/Detail` khỏi sso-073 (+ khối «Gỡ Detail thừa» chưa chạy trên CSDL SSO); test nhật ký so `Action` + `ObjectId`; ô Mã khoá lại khi nạp lại thấy `referenceCount` > 0; hai khối con kiểm lại sau `await` (decisions #34)
- Drift OPEN: 0
- Quyết định chờ coder chốt: 2 (xem [decisions.md](decisions.md))

## Việc kế tiếp
- 2026-12-31 (dev «ok làm tiếp đợt 3 đi», A-259, decisions #44): nhãn «Sạch» / «Đã kiểm». Đã commit 31/12/2026; máy chủ phải chạy bản dựng mới thì danh sách Buồng phòng mới đổi chữ.
- 2026-12-26 (dev «sửa ba gốc trước, bắt đầu từ tồn phòng», decisions #41, A-231; BE + spec, CHƯA commit): ngừng / đổi loại / xoá phòng kiểm tồn theo loại bằng hàm chung của Đặt phòng và lấy cùng khoá tồn. ĐÃ THỬ API THẬT 26/12 (KS01): đạt — chặn đúng câu, khoá phòng cảnh báo, tranh chấp gửi cùng lúc chỉ một bên ghi. CÒN LẠI: dev quyết hai điểm ở cuối [backlog.md](backlog.md) (gom ERR-BUSY, phòng ngoài khu vực Hotel bị chặn lây).

- (2026-12-24, ĐỢT REVIEW UX cụm H — CHỈ FE, ĐÃ SỬA, CHỜ điều phối ghi history) Đợt review UX 2026-12-24 (cụm H): ô lọc nạp sẵn, hộp hàng loạt không xám nút, công tắc «Tôi đã đọc», pill trạng thái, trackBy, chặn xoá nêu bảng. Spec đã theo mã (screens.yaml / ui-design / ui-debt / decisions #mới). Ghi chú: CHỈ FE, không đổi nghiệp vụ / BE / API; module-session-check FAIL S5 là đúng tới khi điều phối ghi history.
- Điều phối: ghi dòng FIX A-145 (`module-session-tool row`); chạy khối «Gỡ Detail thừa» của sso-073 trên SSO dev (thu quyền ở màn Vai trò trước nếu đã cấp); xác nhận RoomConnection #10 / RoomAdvancedNote #8 (còn giữ Detail).
- (VIBE 2026-12-10, decisions #39, A-164; dev «làm hướng A cho phiếu Room đi» + «Cả hai») XONG, đã commit `e2a029a` (đã lên origin): bộ đếm tham chiếu đếm thêm `BatchOperationItem` (chỉ lô Buồng phòng, tiền tố là tham số) ⇒ phòng có dòng lô không xoá thật được; `GetById` không còn đếm / bỏ `RoomDTO.ReferenceCount`; script chỉ mục `IX_BatchOperationItem_TargetId` ĐÃ chạy trên `HMS.OPER` dev 2026-12-10; CSDL khác chạy TRƯỚC khi triển khai API mới (sao lưu → DryRun → thật → DryRun lần 2). Rà độc lập 2 vòng: PASS-WITH-WARN, 0 chặn / 0 lớn; toàn bộ test BE 4430/0 và FE 3045/0 trên bản sao. Phép đếm mới CHƯA thử trên SQL Server thật, CHƯA xem trình duyệt.
- Chưa kiểm: bế tắc / Serializable thật trên SQL Server, giao diện trên trình duyệt; UI/UX M2 / M3 (nợ `ui-debt.md`).

## Không đụng

- Lõi `PTCore.*` (`src/Core/**`, `src/Services/**`), FE dùng chung `src/Core/FE/**`, phần mềm khác (`src/Apps/<Mã khác>/**`), module khác — hỏi coder trước.

## Lệnh kiểm nhanh

```
dotnet test {app_tests}/{tests_project}.csproj -c Debug -nodeReuse:false --filter "FullyQualifiedName~PMS"
# {host_project}.exe đang chạy giữ khoá DLL (MSB3027/3021, 0 lỗi C#) ⇒ thay bằng (script do repo phần mềm giữ — `{app_root}` = `src/Apps/<Mã>`, đường dẫn LOGIC; thật = `scripts/gate-be.ps1` ở gốc repo phần mềm; hiện chỉ BDS có): powershell -NoProfile -ExecutionPolicy Bypass -File {app_root}/scripts/gate-be.ps1 -Filter "FullyQualifiedName~PMS"
cd {app_fe} && npm run check && npx tsc -p tsconfig.app.json --noEmit && npx ngc -p tsconfig.app.json --noEmit
# screens-check: chạy từ thư mục LÕI (`_bmad/…` chỉ có ở lõi); `{app_contracts}` = `src/Apps/<Mã>/_contracts` (đường dẫn LOGIC — công cụ tự dịch sang repo phần mềm)
powershell -NoProfile -File _bmad/tests/screens-check.ps1 -Module {app_contracts}/modules/Room
```
