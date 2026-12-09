# Resume — Customer

> Điểm vào để làm tiếp module **Customer** khi mất phiên. Chuẩn: `_bmad/custom/module-session-standard.md`. File này TỰ LÀM MỚI sau mỗi thay đổi (≤ ~40 dòng).

## ⚠️ Luật vibe (đọc TRƯỚC khi sửa bất cứ thứ gì)

- Vibe = **cùng chuẩn core FE + BE** như mã sinh; dùng lại lõi, cấm viết lại; lõi thiếu → ghi `backlog.md` + hỏi, **không tự vá lõi**.
- Sửa xong **đồng bộ spec** (`api.yaml` / `screens.yaml` / `model.yaml` / `flow.md` / `USAGE.md`) — hoặc `--hotfix` + ghi `drift.md` (hạn 3 ngày).
- **Postflight bắt buộc**: build + test · `/review` (BE) · `/fe-review` + `npm run check` + `tsc` + `ngc` (FE) · `screens-check` (spec) · security / log / perf theo loại. Ghi kết quả vào `history.md` cột `Kiểm` + `fp`.
- **KHÔNG** `git add / commit / push`. Dùng `/vibe` làm điểm vào.
- Dữ liệu CÁ NHÂN: bảy cột của R-03-03-61 không vào nhật ký / câu lỗi / log kỹ thuật; xuất không có số giấy tờ và ngày sinh.

## Mở phiên

1. Đọc [context.md](context.md) + 5 dòng đầu [history.md](history.md) + [drift.md](drift.md) (OPEN) + [decisions.md](decisions.md) (chờ chốt).
2. `node _bmad/tests/module-session-check.mjs --module Customer` — có sửa sau lần kiểm cuối không?
3. `git status --short | head -40` (chỉ quan sát).
4. Báo ≤ 10 dòng: trạng thái, drift, việc kế tiếp. **Chờ coder xác nhận trước khi sửa.**

## Trạng thái hiện tại

- Dòng lịch sử cuối: 2026-12-03 (FIX, A-142 / A-143) — `fp` xem cột `fp` của [history.md](history.md).
- Đã có: spec 5 tệp · BE đợt 1 (16 endpoint) + đợt 2 (9 endpoint: Anonymize ×5, Merge ×2, Copy ×2; GATE-11, EV-24/26/30, phía MOD-13 K56) · FE M1–M6 + hộp đợt 2 (M7 / M8 / M9-M10 / M12) · script `sso-081` (5 quyền, bỏ Detail 2026-12-03) + `sso-109`.
- GATE-11 đã có đủ bên đăng ký MOD-06 (Reservation), MOD-07 (Declaration), MOD-09 (EInvoice), MOD-13 (Complaint) — `PmsModule.cs`.
- Lượt FIX A-145 (2026-12-03, Lô 9) ĐÃ LÀM, chờ review + dòng lịch sử của điều phối: câu chặn MOD-09 thêm «của khách sạn [mã]» (R-09-01-43) + test hành vi `CustomerEInvoiceGateTests` (4 ca); hộp M7 / M8 / M9-M10 / M12 chỉ đóng khi khách sạn THẬT SỰ đổi (`closesOnHotelChange`, decisions #58–#59).
- Drift OPEN: 0
- Quyết định chờ coder chốt: 0 (xem [decisions.md](decisions.md))

## Việc kế tiếp

- Điều phối: review lượt A-145 → ghi dòng lịch sử FIX. Còn mở (backlog): kiểm «thời hạn lưu» của lô ẩn danh hoá (`IsBatch`, CON_THOI_HAN_LUU), bên nhận EV-24 / EV-30 của MOD-06 / 07 / 09 / 14 còn thiếu.
- Dev chạy script bảng + `sso-081` / `sso-109`, mở thử trên trình duyệt; hỏi pháp chế về nhật ký đối tác (decisions #17).

## Không đụng

- Lõi `PTCore.*` (`src/Core/**`, `src/Services/**`), FE dùng chung `src/Core/FE/**`, phần mềm khác (`src/Apps/<Mã khác>/**`), module khác — hỏi coder trước.

## Lệnh kiểm nhanh

```
dotnet test BE/Tests/App.Tests.PMS/App.Tests.PMS.csproj -c Release -nodeReuse:false --filter "FullyQualifiedName~App.Tests.PMS.Modules.Customer."
# Debug bị khoá DLL khi API đang chạy (MSB3027) ⇒ dùng -c Release
# screens-check: chạy từ thư mục LÕI
powershell -NoProfile -File _bmad/tests/screens-check.ps1 -Module {app_contracts}/modules/Customer
```
