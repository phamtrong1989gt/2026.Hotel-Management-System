# Resume — Shift

> Điểm vào để làm tiếp module **Shift** khi mất phiên. Chuẩn: `_bmad/custom/module-session-standard.md`. File này TỰ LÀM MỚI sau mỗi thay đổi (≤ ~40 dòng).

## ⚠️ Luật vibe (đọc TRƯỚC khi sửa bất cứ thứ gì)

- Vibe = **cùng chuẩn core FE + BE** như mã sinh; dùng lại lõi, cấm viết lại; lõi thiếu → ghi `backlog.md` + hỏi, **không tự vá lõi**.
- Sửa xong **đồng bộ spec** (`api.yaml` / `screens.yaml` / `model.yaml` / `flow.md` / `USAGE.md`) — hoặc `--hotfix` + ghi `drift.md` (hạn 3 ngày).
- **Postflight bắt buộc**: build + test · `/review` (BE) · `/fe-review` + `npm run check` + `tsc` + `ngc` (FE) · `screens-check` (spec) · security / log / perf theo loại. Ghi kết quả vào `history.md` cột `Kiểm` + `fp`.
- **KHÔNG** `git add / commit / push`. Dùng `/vibe` làm điểm vào.

## Mở phiên

1. Đọc [context.md](context.md) + 5 dòng đầu [history.md](history.md) + [drift.md](drift.md) (OPEN) + [decisions.md](decisions.md) (chờ chốt).
2. `node _bmad/tests/module-session-check.mjs --module Shift` — có sửa sau lần kiểm cuối không?
3. `git status --short | head -40` (chỉ quan sát).
4. Báo ≤ 10 dòng: trạng thái, drift, việc kế tiếp. **Chờ coder xác nhận trước khi sửa.**

## Trạng thái hiện tại

- Lần kiểm cuối: 2026-12-12 (VIBE) · `fp` = `ea400d12c70767a3`
- Đã sinh (2026-11-29, gen-module #26): spec 7 tệp · BE ~70 tệp (71 ca Shift) · FE 8 màn + panel + i18n vi/en + 2 test node (34 ca) · script SSO sso-094
- Drift OPEN: 0
- Quyết định chờ coder chốt: 6 (xem [decisions.md](decisions.md))

## Việc kế tiếp

- 2026-12-11: đóng ca đã đổi (nút «Đóng ca», khối rộng hết trang, hiện tiền mặt kỳ vọng — decisions #38), đã soát độc lập và sửa; bản mẫu đã xoá; CHƯA commit (tệp mới: list/, parts/, scss đầu trang, ShiftSearchFilter.cs, ShiftListTests.cs, lot2-dialog-ux.test.mjs).
- 2026-12-12: «Ca của tôi» hai cột — bảng «Tiền trong ca» luôn hiện (bấm số thu / hoàn / nộp két / chi ⇒ hộp «Chi tiết», `GetCashLines`), «Kết thúc ca» + nút lớn mở HỘP «Đóng ca» (#39…#41); API 5701 đã khởi động lại bản có `GetCashLines`. CHƯA commit.
- 2026-12-12 (sau): sổ ca BÁM NGÀY HỆ THỐNG (decisions #43, thay #42): thêm cột `Shift.BusinessDate` · `Shift.ClosedBusinessDate` · `ShiftCashMovement.BusinessDate` (script `2026-12-12_ca-ngay-he-thong.sql`, ĐÃ chạy trên HMS.OPER dev, sao lưu `.local/backup/ca-ngay-he-thong-truoc-20261212`; ca 2 + 4 khoản cũ đã gán 01/12); màn hiện «ngày hệ thống + giờ» qua `systemAt`. Decisions #44: «Tất cả ca» + danh sách khoản nộp két / chi + «Chi chờ xác nhận» cũng đã theo ngày hệ thống (hiển thị + lọc khoảng ngày; khoảng mặc định kết thúc ở Ngày HT). Decisions #45 (sau đó): phiếu chờ duyệt đóng ca, lịch sử sửa tiền đầu ca, giờ đếm lần đầu, giờ xác nhận / huỷ khoản cũng đã theo ngày hệ thống — script `2026-12-12_ca-ngay-he-thong-dot-2.sql` (6 cột `date NULL`) ĐÃ chạy trên HMS.OPER dev, sao lưu `.local/backup/ca-ngay-he-thong-dot-2-truoc-20261212`; dòng dev cũ đã gán 01/12; API 5701 đã khởi động lại. CÒN LẠI: «Bộ lọc nâng cao» theo `OpenedAt` / `ClosedAt` vẫn giờ thật; (đã sửa decisions #46: khoảng mặc định của «Tất cả ca» tự đặt lại theo Ngày HT khi nạp lại trang); sửa `06_tich-hop.md` / BR-M10-002 trong doc/ cho khớp.
- 2026-12-12 (chốt cuối, decisions #47 / A-178): ĐÓNG NGÀY THEO MÔ HÌNH OPERA — còn ca chưa đóng (của người khác = NA-08; của chính mình, kể cả «Chờ xác nhận» = NA-14) thì LUÔN CHẶN (Block), không còn mức Cảnh báo. Đã BỎ tham số CF-24 `AllowOtherShiftCarryOver` khỏi «Tham số ca» (còn 5 giá trị; cột DB + thuộc tính entity giữ, không dùng, không SQL); CF-45 chỉ còn nhắc «Ca đã mở quá n giờ». Mã vướng / lớp NA-14 đã ĐỔI TÊN ở decisions #48 (A-179): `CA_NGUOI_DONG_QUA_24H` → `CA_CUA_MINH_CON_MO`, `ShiftOwnOverdueNightAuditCheck` → `ShiftOwnOpenNightAuditCheck` (hành vi không đổi, không đổi CSDL). Tính năng duyệt (CF-05 / CF-19) mặc định tắt. Đã đồng bộ spec (api / model / screens / flow / module), `_architecture` (A-178, F-10-07/06/04, F-11-02, 16_NEW_BusinessFlow), SRS gốc (MOD-10, MOD-11, doc/03) và viết tài liệu logic đầy đủ: [logic-ca-day-du.md](../logic-ca-day-du.md). Kiểm: BE `Shift|NightAudit` 486/486; FE node 85/85, tsc + ngc sạch, check-unit 7017. CHƯA commit; API 5701 cần khởi động lại bản mới.
- Việc còn mở ở [backlog.md](backlog.md); kiểm khoá TX-14 trên SQL Server thật; chạy sso-094.

## Không đụng

- Lõi `PTCore.*` (`src/Core/**`, `src/Services/**`), FE dùng chung `src/Core/FE/**`, phần mềm khác (`src/Apps/<Mã khác>/**`), module khác — hỏi coder trước.

## Lệnh kiểm nhanh

```
dotnet test {app_tests}/{tests_project}.csproj -c Debug -nodeReuse:false --filter "FullyQualifiedName~Main"
# {host_project}.exe đang chạy giữ khoá DLL (MSB3027/3021, 0 lỗi C#) ⇒ thay bằng (script do repo phần mềm giữ — `{app_root}` = `src/Apps/<Mã>`, đường dẫn LOGIC; thật = `scripts/gate-be.ps1` ở gốc repo phần mềm; hiện chỉ BDS có): powershell -NoProfile -ExecutionPolicy Bypass -File {app_root}/scripts/gate-be.ps1 -Filter "FullyQualifiedName~Main"
cd {app_fe} && npm run check && npx tsc -p tsconfig.app.json --noEmit && npx ngc -p tsconfig.app.json --noEmit
# screens-check: chạy từ thư mục LÕI (`_bmad/…` chỉ có ở lõi); `{app_contracts}` = `src/Apps/<Mã>/_contracts` (đường dẫn LOGIC — công cụ tự dịch sang repo phần mềm)
powershell -NoProfile -File _bmad/tests/screens-check.ps1 -Module {app_contracts}/modules/Shift
```
