# Resume — PartnerReceipt

> Điểm vào để làm tiếp module **PartnerReceipt** khi mất phiên. Chuẩn: `_bmad/custom/module-session-standard.md`. File này TỰ LÀM MỚI sau mỗi thay đổi (≤ ~40 dòng).

## ⚠️ Luật vibe (đọc TRƯỚC khi sửa bất cứ thứ gì)

- Vibe = **cùng chuẩn core FE + BE** như mã sinh; dùng lại lõi, cấm viết lại; lõi thiếu → ghi `backlog.md` + hỏi, **không tự vá lõi**.
- Sửa xong **đồng bộ spec** (`api.yaml` / `screens.yaml` / `model.yaml` / `flow.md`) — hoặc `--hotfix` + ghi `drift.md` (hạn 3 ngày).
- **Postflight bắt buộc**: build + test · `/review` (BE) · `/fe-review` + `npm run check` + `tsc` + `ngc` (FE) · `screens-check` (spec). Ghi kết quả vào `history.md` cột `Kiểm` + `fp`.
- **KHÔNG** `git add / commit / push`. Dùng `/vibe` làm điểm vào.
- GIỮ: phiếu / phân bổ CHỈ GHI THÊM (R-08-11-8); công nợ TÍNH RA bằng `PartnerDebtMath` (một nơi, BE + VW-20); Receivable CHỈ đọc qua `IFolioReceivableView` (DEV CHỐT 4); chặn thu vượt (DEV CHỐT 2); không tiền mặt / ca.

## Mở phiên

1. Đọc [context.md](context.md) + 5 dòng đầu [history.md](history.md) + [drift.md](drift.md) (OPEN) + [decisions.md](decisions.md) (chờ chốt).
2. `node _bmad/tests/module-session-check.mjs --module PartnerReceipt` — có sửa sau lần kiểm cuối không?
3. `git status --short | head -40` (chỉ quan sát).
4. Báo ≤ 10 dòng: trạng thái, drift, việc kế tiếp. **Chờ coder xác nhận trước khi sửa.**

## Trạng thái hiện tại

- Lần kiểm cuối: 2026-12-09 (FIX) · `fp` = `cbdfa73d9f8f764c`
- Đã sinh (2026-12-01, gen-module #32): spec 6 tệp · BE + điểm nối Folio (3 tệp mới) · FE 16 tệp + i18n · test BE + node · script SSO sso-103
- Drift OPEN: 0
- Quyết định chờ coder chốt: 0 (xem [decisions.md](decisions.md))

## Việc kế tiếp

- (2026-12-13) Tiêu đề nhóm: icon nằm TRONG `h3.g-cluster`, không làm con trực tiếp của `.g-fg__head` (commit ec600b5).
- Review độc lập (điều phối); chạy sso-103 (`@ConfirmDb`, `@DryRun = 1` trước); tạo bảng `dbo.PartnerReceiptAllocation`; nối R-08-11-39 ở Folio khi chuỗi #28 / #41 nhả tệp.

## Không đụng

- Lõi `PTCore.*`, FE dùng chung `src/Core/FE/**`, module khác (trừ điểm nối đã ghi ở context.md) — hỏi coder trước.

## Lệnh kiểm nhanh

```
dotnet test BE/Tests/App.Tests.PMS -c Release --filter "FullyQualifiedName~Modules.PartnerReceipt"
cd FE && node --test scripts/tests/partner-receipt-*.test.mjs && npx ngc -p tsconfig.app.json --noEmit
powershell -NoProfile -File _bmad/tests/screens-check.ps1 -Module <hms-pms>/_contracts/modules/PartnerReceipt   # chạy ở lõi
```
