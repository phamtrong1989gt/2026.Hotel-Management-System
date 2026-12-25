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

- Lần kiểm cuối: 2026-12-24 (VIBE) · `fp` = `55fccd8665f89bd7`
- Đã sinh (2026-12-01, gen-module #32): spec 6 tệp · BE + điểm nối Folio (3 tệp mới) · FE 16 tệp + i18n · test BE + node · script SSO sso-103, sso-122, sso-124 (Export), sso-125 (cấp Export cho `QUAN_TRI`; đã chạy CSDL dev)
- Drift OPEN: 0
- Quyết định chờ coder chốt: 0 (xem [decisions.md](decisions.md))

## Việc kế tiếp

- 2026-12-24 (sau review độc lập, decisions #35; chỉ FE, chưa bấm thử trên màn thật, chưa commit): dòng ĐẢO phiếu thu gọi «Đảo phiếu thu ngày … (số tiền)», không trùng tên phiếu gốc — nhãn nút mở / thu gọn, dòng chân phần mở rộng, tiêu đề nhật ký cùng một hàm `receiptName`.

- 2026-12-24: SỬA THEO REVIEW UX cụm C (decisions #34; chỉ FE): phiếu thu gọi bằng «Phiếu thu ngày … (số tiền)» thay Id · `[trackBy]` hai bảng; CHƯA bấm thử trên màn thật, chưa commit; việc chưa làm ở cuối [backlog.md](backlog.md).
- **Đóng phiên 2026-12-14:** dev xem giao diện «oke»; Xuất Excel + «Tất cả · Còn nợ · Hết nợ» + soát độc lập xong. **ĐÃ COMMIT** 2026-12-14 trên `feat/arch-init-pms` (chưa push), gồm cả đợt thiết kế lại từ 2026-12-13. Kiểm bản sạch: BE PMS 4629/4629, `ngc` sạch, test FE module 34/34; `check:unit` còn 24 đỏ ở module khác (`room-plan-create.test.mjs` treo, phải tắt tay). Chỉ `lot2-dialog-ux.test.mjs` (lẫn 5 module) chưa vào git.
- Khởi động lại API PMS để nhận câu lỗi / định dạng số mới. Bản sửa sau soát (trackBy, giữ bộ lọc, lỗi xuất) CHƯA xem trên trình duyệt.
- Còn: chụp hộp Thu công nợ khi có đối tác còn nợ; mở thử hai tệp Excel; test hành vi bảng phân bổ (backlog). Dev xem thêm #30, #32, #33.
- Môi trường khác: chạy sso-103, sso-122, sso-124, sso-125; nối R-08-11-39 ở F-08-08 khi sinh.

## Không đụng

- Lõi `PTCore.*`, FE dùng chung `src/Core/FE/**`, module khác (trừ điểm nối đã ghi ở context.md) — hỏi coder trước.

## Lệnh kiểm nhanh

```
dotnet test BE/Tests/App.Tests.PMS -c Release --filter "FullyQualifiedName~Modules.PartnerReceipt"
cd FE && node --test scripts/tests/partner-receipt-*.test.mjs && npx ngc -p tsconfig.app.json --noEmit
powershell -NoProfile -File _bmad/tests/screens-check.ps1 -Module <hms-pms>/_contracts/modules/PartnerReceipt   # chạy ở lõi
```
