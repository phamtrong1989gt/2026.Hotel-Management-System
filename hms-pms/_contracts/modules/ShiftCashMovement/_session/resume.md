# Resume — ShiftCashMovement

> Điểm vào để làm tiếp module **ShiftCashMovement** khi mất phiên. Chuẩn: `_bmad/custom/module-session-standard.md`. File này TỰ LÀM MỚI sau mỗi thay đổi (≤ ~40 dòng).

## ⚠️ Luật vibe (đọc TRƯỚC khi sửa bất cứ thứ gì)

- Vibe = **cùng chuẩn core FE + BE** như mã sinh; dùng lại lõi, cấm viết lại; lõi thiếu → ghi `backlog.md` + hỏi, **không tự vá lõi**.
- Sửa xong **đồng bộ spec** (`api.yaml` / `screens.yaml` / `model.yaml` / `flow.md`) — hoặc `--hotfix` + ghi `drift.md` (hạn 3 ngày).
- **Postflight bắt buộc**: build + test · `/review` (BE) · `/fe-review` + `npm run check` + `tsc` + `ngc` (FE) · `screens-check` (spec). Ghi kết quả vào `history.md` cột `Kiểm` + `fp`.
- **KHÔNG** `git add / commit / push`. Dùng `/vibe` làm điểm vào.
- GIỮ: đếm mù A-108 (không DTO / thông điệp nào trả tổng / tiền kỳ vọng); Bị từ chối KHÔNG trừ, Chờ xác nhận VẪN trừ (DEV CHỐT 2) — công thức nằm ở Shift (`ComputeCashAsync`, `FillCashBlock`).

## Mở phiên

1. Đọc [context.md](context.md) + 5 dòng đầu [history.md](history.md) + [drift.md](drift.md) (OPEN) + [decisions.md](decisions.md) (chờ chốt).
2. `node _bmad/tests/module-session-check.mjs --module ShiftCashMovement` — có sửa sau lần kiểm cuối không?
3. `git status --short | head -40` (chỉ quan sát).
4. Báo ≤ 10 dòng: trạng thái, drift, việc kế tiếp. **Chờ coder xác nhận trước khi sửa.**

## Trạng thái hiện tại

- Lần kiểm cuối: 2026-12-24 (VIBE) · `fp` = `ba67e8cd8f5880f9`
- Đã sinh (2026-12-01, gen-module #27): spec 6 tệp · BE 15 tệp + điểm nối Shift · FE 13 tệp + i18n · test BE 64 ca + node 25 ca · script SSO sso-100
- Drift OPEN: 0
- Quyết định chờ coder chốt: 0 (xem [decisions.md](decisions.md))

## Việc kế tiếp
- (2026-12-24) dev 2026-12-24 chốt review UX (decisions #22; Shift #60): hộp Ghi khoản vẽ ô ngay khi mở, bỏ «Mã khoản», «Ghi chú ca»; test `shift-ux-review` xanh; CHƯA chụp màn thật.

- 2026-12-13 (decisions #21): gom về «Ca làm việc», đổi «Nộp két» → «Nộp quỹ», sso-123 ẩn mục menu ĐÃ chạy trên dev. Còn: khởi động lại API (5701) và SSO, dev xem, kiểm các mục trong backlog.md.
- Review độc lập (chưa làm cho lượt này); kiểm khoá TX-14 trên SQL Server thật.
- 2026-12-12: thêm `ShiftCashMovement.BusinessDate` (script `2026-12-12_ca-ngay-he-thong.sql` đã chạy trên HMS.OPER dev) — hiển thị «ngày hệ thống + giờ» ở hộp ghi / chi tiết / ghi chú; danh sách khoản chưa đổi (decisions #18, Shift #43). Sau đó (decisions #20, Shift #45): thêm `DecidedBusinessDate` · `VoidedBusinessDate` (script `2026-12-12_ca-ngay-he-thong-dot-2.sql` đã chạy trên HMS.OPER dev) — hộp chi tiết hiện Giờ xác nhận / từ chối và Giờ huỷ theo ngày hệ thống.

## Không đụng

- Lõi `PTCore.*`, FE dùng chung `src/Core/FE/**`, module khác (trừ điểm nối Shift đã ghi ở context.md) — hỏi coder trước.

## Lệnh kiểm nhanh

```
dotnet test BE/Tests/App.Tests.PMS -c Release --filter "FullyQualifiedName~ShiftCashMovement"
cd FE && node --test scripts/tests/shift-cash-movement-*.test.mjs && npx ngc -p tsconfig.app.json --noEmit
powershell -NoProfile -File _bmad/tests/screens-check.ps1 -Module <hms-pms>/_contracts/modules/ShiftCashMovement   # chạy ở lõi
```
