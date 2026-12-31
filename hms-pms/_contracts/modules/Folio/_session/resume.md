# Resume — Folio

> Điểm vào để làm tiếp module **Folio** khi mất phiên. Chuẩn: `_bmad/custom/module-session-standard.md`. File này TỰ LÀM MỚI sau mỗi thay đổi (≤ ~40 dòng).

## ⚠️ Luật vibe (đọc TRƯỚC khi sửa bất cứ thứ gì)

- Vibe = **cùng chuẩn core FE + BE** như mã sinh; dùng lại lõi, cấm viết lại; lõi thiếu → ghi `backlog.md` + hỏi, **không tự vá lõi**.
- Sửa xong **đồng bộ spec** (`api.yaml` / `screens.yaml` / `model.yaml` / `flow.md`) — hoặc `--hotfix` + ghi `drift.md` (hạn 3 ngày).
- **Postflight bắt buộc**: build + test · `/review` (BE) · `/fe-review` + `npm run check` + `tsc` + `ngc` (FE) · `screens-check` (spec). Ghi kết quả vào `history.md` cột `Kiểm` + `fp`.
- **KHÔNG** `git add / commit / push`. Dùng `/vibe` làm điểm vào.

## Mở phiên

1. Đọc [context.md](context.md) + 5 dòng đầu [history.md](history.md) + [drift.md](drift.md) (OPEN) + [decisions.md](decisions.md) (chờ chốt).
2. `node _bmad/tests/module-session-check.mjs --module Folio` — có sửa sau lần kiểm cuối không?
3. `git status --short | head -40` (chỉ quan sát).
4. Báo ≤ 10 dòng: trạng thái, drift, việc kế tiếp. **Chờ coder xác nhận trước khi sửa.**

## Trạng thái hiện tại

- Lần kiểm cuối: 2026-12-31 (FIX) · `fp` = `93641308544f046f`
- Đã sinh (2026-11-30, gen-module #31, lượt 1/2): spec 7 tệp + `_session` · BE (16 endpoint, 77 ca test) · script SSO sso-098 · FE đã làm ở lượt sau.
- Drift OPEN: 0
- Quyết định chờ coder chốt: 5 (xem [decisions.md](decisions.md))

## Việc kế tiếp

- 2026-12-31 (dev «ok sửa luôn câu cảnh báo sai ở máy chủ đi», A-260, decisions #117): cổng Check-out không nhắc phụ phí về muộn khi chưa tới ngày trả; `FolioCheckoutGateRequest` có thêm `SystemDate`, nơi gọi mới có truyền giờ rời thực thì phải truyền kèm. Đã commit `35006f2f`, API dev 5701 đã có, đã thử trên màn thật.
- 2026-12-31 (dev «ok làm tiếp đợt 3 đi», A-259, decisions #115, #116): đơn từ 5 Folio trở xuống không hiện ô tìm / bộ lọc; Folio đã đóng sổ khoá đủ nút ghi, đơn còn phòng mở thì menu vẫn cho việc cấp đơn. Chỉ giao diện. Đã commit 31/12/2026; ba hộp của Khai báo lưu trú chưa theo chân hộp chung (ngoại lệ `LATER` trong test `basic-screens-uniform`), làm khi module đó rảnh.
- 2026-12-31 (dev «sửa luôn mẫu phiếu thanh toán cho gọn một trang đi», decisions #111): phiếu thanh toán gộp «Nhận phòng – Trả phòng» một ô, «In lúc» lên dòng phụ; phiếu của BK-2026-00003 phòng 503 từ hai trang còn một. Đã commit `5f845a19`; đã in thử phòng 503 trên API dev 31/12: đúng một trang. Bill có thông tin công ty vẫn dễ sang trang hai (backlog).
- 2026-12-30 (dev «nêu thêm phòng còn lệch tiền vào nhãn «Hôm nay» luôn đi», decisions #110, A-256): nhãn «Hôm nay» ở Màn Folio có việc «Phòng phải trả, tiền thu chưa khớp», nút «Xem Folio» tới nơi chứa phần lệch. API dev 5701 đã có (bản `422f9eb7`, 31/12/2026). Đã commit 2026-12-31.
- 2026-12-29 (dev «đổi mặc định hoàn tiền sang «Không gắn phòng» luôn đi», decisions #109, A-254): hộp Hoàn tiền ở sổ quỹ chung chọn sẵn «Không gắn phòng», trừ khi đúng một phòng thu thừa hoặc chính cọc của phòng duy nhất đang nằm ở đó. API dev 5701 đã có (bản `422f9eb7`, 31/12/2026). Đã commit 2026-12-31.
- 2026-12-29 (dev «thêm việc «còn dư tiền khách, cần hoàn» luôn đi», decisions #108, A-253): nhãn «Hôm nay» ở Màn Folio có việc hoàn tiền, nút «Hoàn tiền» mở đúng Folio và trang còn dư; máy chủ báo chưa hoàn thẳng được thì nút là «Xem Folio». API dev 5701 đã có (bản `422f9eb7`, 31/12/2026). Đã commit 2026-12-31. Chờ dev: có nêu phòng lệch tiền đính phòng không (backlog).
- 2026-12-29 (dev «làm nhãn «Hôm nay» cho màn Folio luôn đi», decisions #107, A-252): Màn Folio có nhãn «Hôm nay: n việc» về tiền, dùng lại `Reservation/GetTodayWork`. API dev 5701 đã có (bản `422f9eb7`, 31/12/2026). Đã commit 2026-12-31. Phòng còn dư tiền khách: đã thêm ở #108.
- 2026-12-28 (Reservation #185, A-247): VW-06 thêm `GetRoomsMissingNightAsync` (phòng của MỘT đơn thiếu tiền đêm), gọi chung hàm `FolioRoomChargeNightAuditCheck.MissingAsync` với NA-06 — đổi điều kiện ở đó thì nhãn «Hôm nay» của đơn đổi theo. Hộp «Tiền phòng» nay mở được từ hộp chi tiết đơn. Thêm `GetUnsettledFinalBillsAsync` (bill chưa về 0 của phòng đã trả / huỷ của MỘT đơn, chung hàm phạm vi với NA-07 / NA-19; Reservation #186, A-248).
- 2026-12-28 (dev «sửa luôn hai mục «nên sửa» còn lại trong backlog đi», decisions #106): lỗi hệ thống ở một dòng của lô lưu `ERR-ROW`; xem trước tiền giờ và phụ phí tra giá một lượt cho cả tập phòng (`QuoteRoomChargesAsync` ở `FolioService.RoomCharge.cs`, `LookupManyAsync` ở hai bộ tra giá). Giá không đổi; chỉ máy chủ, không đổi API, không đổi CSDL. Đã commit `a2b9ad8e` 29/12; API dev 5701 đã có (bản `422f9eb7`, 31/12/2026).
- 2026-12-28 (dev «sửa luôn lỗi gửi lại đó kèm test đi», decisions #105): gửi lại / Thử lại lô tiền phòng và lô dịch vụ theo số phòng trả đúng khoản đã ghi trong sổ, không ghi lần hai. Khung lô ở `FolioService.Batch.cs`; tham số lô ở `FolioBatchParams`. Chỉ máy chủ, không đổi CSDL, không đổi giao diện. Đã commit `1a8d967b` 28/12; API dev 5701 đã có (bản `422f9eb7`, 31/12/2026). Hai mục «nên sửa» còn lại của lượt /review: đã sửa ở #106.
- 2026-12-28 (dev «đồng ý, làm theo hướng này luôn đi», decisions #104): «Tiền phòng ▾» ở Màn Folio thành MỘT nút, mở hộp «Tiền phòng» liệt kê sẵn khoản còn thiếu của mọi phòng đang ở trong đơn; hộp cũ chỉ còn cho toàn khách sạn. Chỉ FE. Đã đi qua mọi trạng thái trên màn thật bằng phản hồi giả; Đã ghi THẬT 2026-12-29 trên API dev (đơn thử BK-2026-00019, phòng 101 + 103): tiền đêm và phí Check-in sớm, 4 khoản 3.330.000, khớp bảng giá và sổ; mở lại hộp báo đã ghi đủ. Chưa thử thật tiền giờ và phí Check-out muộn. Đã chạy /review máy chủ phần tiền phòng 2026-12-28: hai mục chú thích đã sửa, hai cảnh báo (gửi lại cùng mã, thiếu test) đã làm ở #105, còn hai (cuối [backlog.md](backlog.md)).
- 2026-12-28 (A-243): quyền mồ côi `Folio/ReplaceTransaction` đã xoá ở SSO dev bằng `sso-146` (decisions #103); máy khác chạy script này sau `sso-099`.
- 2026-12-28 (dev «có đồng ý», decisions #102, A-242): Phiếu thanh toán đưa cho khách không còn số âm; máy chủ dựng một thân phiếu (`FolioReceiptBuilder` → `FolioReceiptBodyDTO`), bản in PDF và khung xem trước hộp «In phiếu» dùng chung. Sửa nội dung phiếu thì sửa ở `FolioReceiptBuilder.cs` / `FolioReceiptTotalKeys.cs` (nhãn tiếng Việt) + `folio.receipt.*` ở i18n (test `folio-receipt.test.mjs` so hai bên). Hộp «In phiếu» của FE này cần API dựng từ cùng commit trở đi (thân phiếu cũ không đọc được). Dev cho commit 2026-12-28. Chờ dev: ba mục «Phiếu thanh toán đưa cho khách» ở [backlog.md](backlog.md).

- 2026-12-27 (A-235, decisions #97): Chuyển / Chia không được làm tiền thật đã thu ròng của bill âm và thấp hơn trước (R-08-05-12 (c)); câu riêng bill nguồn / bill đích / Chia; thử API thật đạt (BK-2026-00018 đã huỷ). Đã commit `600c2ab2` 27/12. Còn chờ dev: bảng PAY_ALL hiện trần, Huỷ dòng Thanh toán sau khi đã hoàn (A-235 giữ nguyên), tên Folio hiện mã phòng-đơn.

- 2026-12-26 (A-232, decisions #95 — gốc «tiền của bill» của review kiến trúc): trần hoàn = min(số thừa, tiền thật đã thu ròng), MỘT hàm `FolioRules.MoneyOf` + MỘT cửa `EnsureRefundAllowed` cho lệnh Hoàn tiền / PAY_ALL_BILLS (theo bill) và dòng cân Điều chỉnh sau Check-out (theo cả đơn, chỉ so tiền thật của đơn); máy chủ trả `RefundableMax`, FE dùng số đó. ĐÃ THỬ API THẬT (run-pms-20261226c): 7 ca Hoàn tiền / PAY_ALL trên đơn thử BK-15 (đã huỷ) + 6 ca xem trước điều chỉnh BK-2 đạt. CHƯA bấm thử hộp Hoàn tiền trên trình duyệt, đã commit `8f8b0832` 26/12. Chờ dev: lỗ lách qua Chuyển / Chia dòng thanh toán (backlog), bảng PAY_ALL hiện trần, nhãn «Tính số dư về 0» khi Hoàn tiền.

- 2026-12-25 (dev xem ảnh Folio 503, decisions #93, #94; đã chụp màn thật): bảng giao dịch của Màn Folio — chân bảng «Tiền DV (n dòng)» chỉ cộng dòng dịch vụ; cột số tiền «Thuế & phí» thay bằng «Phí» · «Thuế» ghi phần trăm (dev đã xác nhận nhãn «Phí»). Dòng sổ VW-05 có thêm `TaxRate`, `ServiceRate` cho tab «Giao dịch» của đơn (Reservation #170, đã commit `2e1b39d5` 25/12). CHỜ DEV: bản ba dòng chân bảng cần lõi; nhãn khi bảng nhiều trang / đang lọc (xem cuối [backlog.md](backlog.md)).

- 2026-12-24 (sau review độc lập, decisions #91; chỉ FE, chưa bấm thử trên màn thật, đã commit `2403b5e8` 25/12): câu chặn huỷ «công nợ âm» giữ SỐ TIỀN (câu máy chủ) · câu riêng theo mã chỉ khi mọi khối cùng loại · hộp «In phiếu» tự dựng tên Folio · xác nhận Đền bù / Giảm giá theo D1a · «Tiền mặt (Tiền mặt)» ở Thanh toán các bill · F-08-07 UI-08-07-6 sửa theo mã. Còn lại: bản in PDF còn nhãn máy chủ (dev Q2 «để sau», backlog).

- 2026-12-24: SỬA THEO REVIEW UX cụm C (decisions #87 – #90; chỉ FE): hộp ghi tiền hiện số người gõ + động từ · xác nhận Chuyển có «Từ → đích» · «In phiếu» mở sẵn Folio + Trang · Id nội bộ → tên đọc được · `[trackBy]` · dọn khoá thừa; CHƯA bấm thử trên màn thật, đã commit `2403b5e8` 25/12; việc còn lại ở cuối [backlog.md](backlog.md) («Review UX 2026-12-24»).
- 2026-12-24: GHI NỢ ba khe công nợ của kiểm «huỷ Receivable làm công nợ âm» (decisions #86 a/b/c; backlog 4 dòng cuối) — dev chưa yêu cầu sửa. Làm thì gộp (b)+(c) thành MỘT thiết kế khoá Partner, thử trên SQL Server thật.
- 2026-12-17: sửa huỷ phí huỷ / no-show trên Folio đóng sổ (decisions #84, A-214); CHƯA thử trên màn thật (cần đơn huỷ trong ngày); FE chờ dòng `override` ở trang chủ PMS mới biên dịch được.
- 2026-12-13 (Reservation #165): phụ phí đến sớm không còn khoá giờ trả; cờ VW-06 `HasHourOrSurcharge` hiện không còn bên đọc (đã sửa câu ở R-08-09-22, KHÔNG sửa mã Folio).
- 2026-12-12 (#81): đầu trang danh sách Folio có nút «Tính tiền phòng toàn khách sạn» (chuyển từ Đóng ngày); chờ dev xem. Đã soát độc lập + kiểm lại 2026-12-13.
- 2026-12-12: sửa theo soát độc lập (decisions #79, #80): huỷ / điều chỉnh một phần khi đơn có đền bù ⇒ khoá Reservation độc quyền; Chia chuẩn hoá trùng đích theo phòng thực tế; «Cancelled» ở câu loại trừ hàng loạt Reservation; api.yaml thêm `RoomDue` + `COMPENSATION_OVER`. API đang chạy cần khởi động lại để nạp; chưa review độc lập, chưa commit.
- 2026-12-11: «Chia cho các phòng» (#71) xong máy chủ + màn thật + đặc tả, đã bấm thử tới hộp hỏi lại (CHƯA bấm ghi thật); API đang chạy cần khởi động lại; chưa review độc lập, chưa commit.
- 2026-12-11: số tổng hợp chỉ còn Tiền DV · Tiền thanh toán (#69), đã bấm thử trên trình duyệt; chia theo loại ở BÁO CÁO dev để sau.
- 2026-12-11: ĐÃ BỎ «Huỷ và ghi lại» (#68) ở máy chủ, màn thật, bản mẫu, đặc tả; API đang chạy cần khởi động lại; chưa review độc lập, chưa commit.
- 2026-12-11: khuôn hộp ghi đợt 1 ĐÃ ÁP màn thật (#66) và khoá giá món (#67); đã bấm thử trên trình duyệt (ảnh `.local/ui-ops/folio-that/`), chờ dev xem; API đang chạy cần khởi động lại để nạp #67; chưa commit.
- (2026-12-10, từ Reservation #130) API Count của đơn có thêm lối tắt 6 — xem [backlog.md](backlog.md) mục cuối.
- 2026-12-10: bản mẫu v2.8 đã áp vào màn thật (#62), chờ dev xem trên trình duyệt; bản mẫu `folio-adjust-preview` giữ tới khi dev «chốt UI»; Minibar ở CSDL dev chưa gắn sản phẩm; chờ dev: đề xuất phiếu lõi và #63.
- 2026-12-09: danh sách Folio v2.7 đã áp màn thật (#61). API PMS đã khởi động lại 2026-12-09 10:59, lọc «Tên đặt phòng» đã kiểm trên màn (kể cả gõ không dấu). CHƯA thấy trên màn (dữ liệu dev chưa có): thứ tự đơn đang ở đứng đầu, «… +n» của đơn vừa có phòng đã gán vừa có phòng chưa gán — mới kiểm bằng bài kiểm tự động.
- 2026-12-09: hộp Thêm dịch vụ ba cột + danh sách Folio đã áp vào màn thật (#59), đã sửa theo soát độc lập (#60) — chờ dev xem. Bản mẫu `folio-adjust-preview` GIỮ LẠI (dev 2026-12-09: «chưa cần xóa bản mẫu đi vội đâu») — chỉ xoá khi dev bảo; dọn «Điều chỉnh một phần» (`backlog.md`).
- Hai mẫu lỗi của #60 đã sửa xong ở module khác (2026-12-09). Chờ dev: các điểm giữ nguyên.

## Không đụng

- Lõi `PTCore.*` (`src/Core/**`, `src/Services/**`), FE dùng chung, phần mềm khác, module khác (Shift #26, Reservation #28, Service #15 …) — hỏi coder trước.

## Lệnh kiểm nhanh

```
dotnet test BE/Tests/App.Tests.PMS -c Release --filter "FullyQualifiedName~Modules.Folio"
powershell -NoProfile -File _bmad/tests/screens-check.ps1 -Module {app_contracts}/modules/Folio
```
