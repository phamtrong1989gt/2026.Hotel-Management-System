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

- 2026-12-11 (VIBE): (a) UI/UX màn Khách hàng (decisions #65–#67); (b) bỏ cột / ô lọc «Khách sạn», sao chép khách khách sạn khác vào menu ⋮ (decisions #68).
- Máy chủ có endpoint MỚI `Customer/Count` và đổi tên tham số ô lọc (`…Keyword`) ⇒ API phải build + khởi động lại; API bản cũ thì chip hiện «–» (404) và ô lọc cột chữ không lọc.
- Đã có: spec · BE 26 action · FE M1–M6 + hộp đợt 2 · script `sso-081` + `sso-109`.
- Drift OPEN: 0
- Quyết định chờ coder chốt: 0 (xem [decisions.md](decisions.md))

## Việc kế tiếp

- 2026-12-28 (A-243): danh sách và chip gửi bộ lọc bằng POST (decisions #77), riêng khi có «Bộ lọc nâng cao» thì đi hai đường GET `AdvancedSearchPaged` / `AdvancedCount` (#79); chỉ xem được khách sạn người dùng có vai trò (#78). API và giao diện phải lên cùng lúc, lệch bản thì danh sách báo lỗi 405.
- **2026-12-24 (dev «sửa theo mặc định» sau review độc lập, decisions #70; CHƯA commit, CHƯA ghi history — điều phối ghi):** R9 hộp Gộp — ô «Hồ sơ giữ lại» bắt buộc, «Tiếp tục» tô đỏ + nhảy tới ô (lõi), bỏ toast · R10 hộp Sao chép — cột «Chi tiết» mỗi mã một câu, mã ở tooltip · R12-B nút chuông hộp Sửa giữ chỗ, khoá khi nạp · F-03-05 M2 khớp mã. Test `customer-review-fix-20261224.test.mjs` 16 ca đạt, đột biến 14/14 đỏ.
- **2026-12-24 (dev chốt review UX, decisions #69; CHƯA commit, CHƯA ghi history — điều phối ghi):** bảng vướng chỉ Mức + Thông điệp, bỏ #id, trackBy 11 bảng, hộp trùng → `g-simple-table`, hộp Sửa không nháy (`patchDtoOnce`), D9 họ tên ở kết quả lô, số «1.000». Test cụm B 603 ca đạt; tsc 0 lỗi; ngc 0 lỗi. Chưa làm (cần BE / lõi): lọc «Nhân viên chăm sóc» nạp sẵn — xem backlog.

- 2026-12-11 (dev yêu cầu trong lượt Buồng phòng): icon loại giấy tờ ở cột «Số giấy tờ» thu còn 14px (`customer.component.html` / `.ts`, lớp `.cus-idicon`); đã chụp màn thật; CHƯA commit, nằm chung tệp với đợt UI Khách hàng.
- 2026-12-11: dev CHỐT màn Khách hàng («Customer chốt nhé») — không sửa thêm giao diện nếu dev không yêu cầu.
- Khởi động lại API rồi kiểm trên màn thật: số trên chip, bốn ô lọc cột, bộ lọc nâng cao (trường Họ tên / Điện thoại / Ngày sinh…), Xuất theo bộ lọc nâng cao.
- Backlog còn mở: phiếu lõi «Bộ lọc nâng cao» cho danh sách không ghi URL; SearchHotels trả tối đa 10 khách sạn (hộp chọn khách sạn nguồn).

## Không đụng

- Lõi `PTCore.*` (`src/Core/**`, `src/Services/**`), FE dùng chung `src/Core/FE/**`, phần mềm khác (`src/Apps/<Mã khác>/**`), module khác — hỏi coder trước.

## Lệnh kiểm nhanh

```
dotnet test BE/Tests/App.Tests.PMS/App.Tests.PMS.csproj -c Release -nodeReuse:false --filter "FullyQualifiedName~App.Tests.PMS.Modules.Customer."
# Debug bị khoá DLL khi API đang chạy (MSB3027) ⇒ dùng -c Release
# screens-check: chạy từ thư mục LÕI
powershell -NoProfile -File _bmad/tests/screens-check.ps1 -Module {app_contracts}/modules/Customer
```
