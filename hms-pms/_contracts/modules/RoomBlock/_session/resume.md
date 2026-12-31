# Resume — RoomBlock

> Điểm vào để làm tiếp module **RoomBlock** khi mất phiên. Chuẩn: `_bmad/custom/module-session-standard.md`. File này TỰ LÀM MỚI sau mỗi thay đổi (≤ ~40 dòng).

## ⚠️ Luật vibe (đọc TRƯỚC khi sửa bất cứ thứ gì)

- Vibe = **cùng chuẩn core FE + BE** như mã sinh; dùng lại lõi, cấm viết lại; lõi thiếu → ghi `backlog.md` + hỏi, **không tự vá lõi**.
- Sửa xong **đồng bộ spec** (`api.yaml` / `screens.yaml` / `model.yaml` / `flow.md` / `USAGE.md`) — hoặc `--hotfix` + ghi `drift.md` (hạn 3 ngày).
- **Postflight bắt buộc**: build + test · `/review` (BE) · `/fe-review` + `npm run check` + `tsc` + `ngc` (FE) · `screens-check` (spec) · security / log / perf theo loại. Ghi kết quả vào `history.md` cột `Kiểm` + `fp`.
- **KHÔNG** `git add / commit / push`. Dùng `/vibe` làm điểm vào.

## Mở phiên

1. Đọc [context.md](context.md) + 5 dòng đầu [history.md](history.md) + [drift.md](drift.md) (OPEN) + [decisions.md](decisions.md) (chờ chốt).
2. `node _bmad/tests/module-session-check.mjs --module RoomBlock` — có sửa sau lần kiểm cuối không?
3. `git status --short | head -40` (chỉ quan sát).
4. Báo ≤ 10 dòng: trạng thái, drift, việc kế tiếp. **Chờ coder xác nhận trước khi sửa.**

## Trạng thái hiện tại

- Lần kiểm cuối: 2026-12-31 (FIX) · `fp` = `541f112739d95584`
- Đã sinh: spec 4 tệp + PRD · BE (8 endpoint, 81 ca test `Modules.RoomBlock.`, toàn App.Tests.PMS 871/871) · FE (14 tệp `features/main/room-block` + THÊM màn Room; 41/41 + 48/48)
- Drift OPEN: 0
- Quyết định chờ coder chốt: 3 (xem [decisions.md](decisions.md))

## Việc kế tiếp
- **2026-12-31 (dev «sửa luôn ba chỗ câu chữ trong hộp cảnh báo», decisions #44):** hộp M5 sau khi khoá phòng đang có đơn: khách sắp trả chỉ còn là lưu ý (không đòi xếp lại phòng), câu nêu «trùng với thời gian khoá», không lặp mã đơn. Mã + test + đặc tả xong. CÒN: API dev dựng lại mới có câu mới của máy chủ.
- **2026-12-31 (dev «sửa hai lỗi nhỏ còn lại», decisions #43):** đóng hộp khi lệnh đang gửi ⇒ danh sách tự nạp lại khi có kết quả; hai lần gửi cùng mã chạy song song ⇒ lần sau nhận lại kết quả lần đầu (dùng `CommandRequestGuard` chung). Mã + test + đặc tả xong. CÒN: API dev dựng lại mới có phần máy chủ.
- **2026-12-26 (lượt «tồn phòng», decisions #38, A-231; BE + spec, CHƯA commit):** khoá phòng / gia hạn / lô chạy cổng trong giao dịch dưới khoá tồn + khoá hàng phòng; khoá làm loại phòng thiếu chỗ thì thêm dòng cảnh báo. CÒN LẠI: dev quyết có hiện cảnh báo thiếu tồn ở kết quả khoá hàng loạt không (decisions #15, backlog). ĐÃ THỬ API THẬT 26/12 (KS01): khoá phòng làm Family thiếu ⇒ ghi + đúng câu cảnh báo; khoá gửi cùng lúc với đơn mới vẫn thấy đơn và cảnh báo.
- **2026-12-24 (dev «sửa theo mặc định», decisions #37; CHỈ tài liệu, CHƯA ghi history — điều phối ghi):** F-02-06 M4 / M5 chốt theo mã (một câu «Phòng nhận khách lại từ [ngày].», không vế «nếu không còn khoá khác»).
- **2026-12-24 (dev chốt review UX, decisions #36; CHƯA commit, CHƯA ghi history — điều phối ghi):** «Loại» thành radio «Tên: mô tả» (M2 + B6) · hộp Mở khoá một câu · bỏ chữ «module» / «máy chủ» · «Xoá bộ lọc». Test cụm B 603 ca đạt; tsc 0 lỗi; ngc 0 lỗi; CÒN: dev xem màn thật · ghi history.

- Điều phối: chốt Bước 5 (ghi dòng GEN bằng `module-session-tool row`); dev chạy sso-074 + tạo bảng `CommandRequest` / chỉ mục `UX_RoomBlock_RoomId_Type_Open` (xem `backlog.md`).

## Không đụng

- Lõi `PTCore.*` (`src/Core/**`, `src/Services/**`), FE dùng chung `src/Core/FE/**`, phần mềm khác (`src/Apps/<Mã khác>/**`), module khác — hỏi coder trước.

## Lệnh kiểm nhanh

```
dotnet test {app_tests}/{tests_project}.csproj -c Debug -nodeReuse:false --filter "FullyQualifiedName~PMS"
# {host_project}.exe đang chạy giữ khoá DLL (MSB3027/3021, 0 lỗi C#) ⇒ thay bằng (script do repo phần mềm giữ — `{app_root}` = `src/Apps/<Mã>`, đường dẫn LOGIC; thật = `scripts/gate-be.ps1` ở gốc repo phần mềm; hiện chỉ BDS có): powershell -NoProfile -ExecutionPolicy Bypass -File {app_root}/scripts/gate-be.ps1 -Filter "FullyQualifiedName~PMS"
cd {app_fe} && npm run check && npx tsc -p tsconfig.app.json --noEmit && npx ngc -p tsconfig.app.json --noEmit
# screens-check: chạy từ thư mục LÕI (`_bmad/…` chỉ có ở lõi); `{app_contracts}` = `src/Apps/<Mã>/_contracts` (đường dẫn LOGIC — công cụ tự dịch sang repo phần mềm)
powershell -NoProfile -File _bmad/tests/screens-check.ps1 -Module {app_contracts}/modules/RoomBlock
```
