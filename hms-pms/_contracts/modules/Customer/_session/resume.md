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

- Lần kiểm cuối: 2026-11-28 (FIX) · `fp` = `e027fef8465a7d0c`
- Đã sinh: spec 5 tệp (16 action) · BE 16 endpoint · FE M1–M6 · script `sso-081` (chưa chạy) · test BE 47 ca (`Modules.Customer.`).
- Review độc lập 2026-11-26: PASS-WITH-WARN, 0 blocker; 2 major đã xử lý (A-97; dev chốt câu 7).
- Drift OPEN: 0
- Quyết định chờ coder chốt: 5 (xem [decisions.md](decisions.md))

## Việc kế tiếp

- Dev chạy script bảng + `sso-081`, mở thử trên trình duyệt (chưa ai chạy); chốt các quyết định còn mở; hỏi pháp chế về nhật ký đối tác (decisions #17).

## Không đụng

- Lõi `PTCore.*` (`src/Core/**`, `src/Services/**`), FE dùng chung `src/Core/FE/**`, phần mềm khác (`src/Apps/<Mã khác>/**`), module khác — hỏi coder trước.

## Lệnh kiểm nhanh

```
dotnet test BE/Tests/App.Tests.PMS/App.Tests.PMS.csproj -c Release -nodeReuse:false --filter "FullyQualifiedName~App.Tests.PMS.Modules.Customer."
# Debug bị khoá DLL khi API đang chạy (MSB3027) ⇒ dùng -c Release
# screens-check: chạy từ thư mục LÕI
powershell -NoProfile -File _bmad/tests/screens-check.ps1 -Module {app_contracts}/modules/Customer
```
