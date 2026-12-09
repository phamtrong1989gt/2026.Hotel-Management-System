# Resume — Reservation

> Điểm vào để làm tiếp module **Reservation** khi mất phiên. Chuẩn: `_bmad/custom/module-session-standard.md`. File này TỰ LÀM MỚI sau mỗi thay đổi (≤ ~40 dòng).

## ⚠️ Luật vibe (đọc TRƯỚC khi sửa bất cứ thứ gì)

- Vibe = **cùng chuẩn core FE + BE** như mã sinh; dùng lại lõi, cấm viết lại; lõi thiếu → ghi `backlog.md` + hỏi, **không tự vá lõi**.
- Sửa xong **đồng bộ spec** (`api.yaml` / `screens.yaml` / `model.yaml` / `flow.md` / `USAGE.md`) — hoặc `--hotfix` + ghi `drift.md` (hạn 3 ngày).
- **Postflight bắt buộc**: build + test · `/review` (BE) · `/fe-review` + `npm run check` + `tsc` + `ngc` (FE) · `screens-check` (spec) · security / log / perf theo loại. Ghi kết quả vào `history.md` cột `Kiểm` + `fp`.
- **KHÔNG** `git add / commit / push`. Dùng `/vibe` làm điểm vào.

## Mở phiên

1. Đọc [context.md](context.md) + 5 dòng đầu [history.md](history.md) + [drift.md](drift.md) (OPEN) + [decisions.md](decisions.md) (chờ chốt).
2. `node _bmad/tests/module-session-check.mjs --module Reservation` — có sửa sau lần kiểm cuối không?
3. `git status --short | head -40` (chỉ quan sát).
4. Báo ≤ 10 dòng: trạng thái, drift, việc kế tiếp. **Chờ coder xác nhận trước khi sửa.**

## Trạng thái hiện tại

- Lần kiểm cuối: 2026-12-09 (VIBE) · `fp` = `a2c1cea22cbb5fbd`
- Đã sinh (2026-11-29, gen-module #28 lượt 1): spec 7 tệp · BE ~75 tệp (service 8 partial, 21 endpoint) · test BE 60 ca · script SSO `sso-095` (chưa chạy) · FE CHƯA (lượt 2)
- Drift OPEN: 0
- Quyết định chờ coder chốt: 12 (xem [decisions.md](decisions.md))
- ĐỢT 2 (A-113, 2026-12-01, lượt `spec,be`): +16 endpoint (sửa đơn, thêm phòng, đổi ngày, đổi nhóm / đối tác / loại phòng, xác nhận đặt phòng, đổi phòng, Check-out, Huỷ / NoShow, phí huỷ qua Folio); sso-101 (CHƯA chạy); điểm nối Folio `IFolioCancelFeePoster`.
- ĐỢT 3 (A-127, 2026-12-01, lượt `spec,be,fe`): hoàn tác Check-in / Check-out / Huỷ-NoShow MỘT phòng-đơn (+4 endpoint, 41 tổng); sso-111 (CHƯA chạy); Folio THÊM `HasRoomHour` / `CancelFeeTotal` ở VW-06; EV-25 / 27 / 28 (bên nhận EV-27 do #30).
- ĐỢT 4 (A-137, 2026-12-01, lượt `spec,be`): khung lô F-06-11 / 12 / 13 (+11 endpoint, 52 tổng); migration cột BatchOperation* + sso-117 (CHƯA chạy); FE lượt sau.

## Việc kế tiếp

- ĐỢT #118 (2026-12-06, dev «chốt theo mặc định» — lượt vibe spec,fe,test — một agent): lưới «Phòng & giá» của hộp Chi tiết đơn MẶC ĐỊNH chỉ MỘT cột đêm = đêm của NGÀY HỆ THỐNG («Hôm nay · T3 01/12», cột 150 px; ngoài kỳ ⇒ đêm gần nhất + chú thích dưới lưới); nút «Xem tất cả lược đồ giá» ⇄ «Chỉ xem hôm nay» (mọi đêm như #114b); «Sửa giá» CHỈ ở chế độ xem tất cả (lưới 1 đêm luôn có; đang sửa khoá chuyển chế độ); mở hộp luôn «hôm nay», nạp lại giữ chế độ; BE KHÔNG đổi (tối ưu nạp riêng đêm hôm nay — backlog). Hàm thuần `shownNights` / `nightsView` / `legendKeys(only)`; test `reservation-grid-118.test.mjs` 17 ca, đột biến 9/9; spec `ui-design-detail.md` v2.20, decisions #118 (câu hỏi 1366 chờ dev). Việc kế tiếp: điều phối review độc lập + ghi dòng lịch sử (S4 / S5 FAIL tới lúc đó là dự kiến); chụp lại ảnh ngoài kỳ khi có đơn thật. · (RoomPlan 2026-12-06: Tạo đơn M5 mở từ Lịch phòng mới, hợp đồng Reservation không đổi.)
- ĐỢT #117 (2026-12-06, dev «chốt theo đề xuất» sau review lần 7 — lượt vibe spec,fe,test — một agent): A = hộp Huỷ phòng «CHỈ lõi» hoàn toàn: bỏ `feeTried` / `feeFieldIssue` / dòng `VALIDATE-OK`; validator Phí / Trang chỉ kiểm ĐỊNH DẠNG (`cancelFeeValidator`, `cancelPageValidator` trong `reservation.edit.util.ts`); nút phụ «Ghi phí huỷ» KHOÁ tới khi Phí + Trang đủ và hợp lệ (`feePostable` = `cancelFeePostable`); nút chính `form.invalid` ⇒ chạm mọi ô + nhảy ô sai đầu. B = mã chết (`writeBlocked`, `cancelGuideKey`, `FIELD_ERROR_KEYS`, `primaryLocked`, `undoErrorKey`, `rowErrorView`), 47 khoá i18n mồ côi (vi = en = 1350), một hàm lộ lỗi chung `revealInvalidFields` (`reservation.write-base.ts`; create / check-in / RoomPlan Tạo đơn dùng chung). C = BE `ReservationRoomFilter114Tests` +2 ca xuất chip `Unassigned` / `NoGuest`. Kết quả: `decisions.md` #117, `ui-design-detail.md` v2.19; backlog đóng W1 / W2 / N2 / N3. Còn mở: W3 (đã có phiếu lõi — probe gõ chữ, CHỜ LÕI), W4, N1, N4, N5, 5 khoá `guest.err.*`, công cụ quét i18n mồ côi chuẩn; history.md: điều phối ghi.
- ĐỢT #115 + #116 (2026-12-06, phiếu điều phối — lượt vibe spec,be,fe,test — một agent): #115 = «Validate = CHỈ lõi» cho 9 form + Check-in + RoomPlan Tạo đơn (bỏ getter `feeError`, `setErrors` tay ⇒ `placeServerFieldError`, Sửa đơn «một trong hai» đỏ cả hai ô; thăm dò `--probe-form` XANH 8 hộp, `.local/ui-snap/115-*`; Check-out / Đổi phòng / Hoàn tác KHÔNG mở được trên dữ liệu dev). #116 = W1 xuất theo bộ lọc đang áp (`roomListFilter`) · W3 `FindConflictAsync` overload `businessNow` (UndoCheckOut / precheck / UndoCancel một mốc) · N1 `None` ⇒ MsgGuestNotCreated · N2 i18n tên dự phòng · N3 screens.yaml · N4 căn «Tổng». decisions #115 + #116 (RoomPlan #14); ui-design-detail v2.18. CÒN: N5 test regex, đề nghị lõi (ô lọc «Số phòng» sát phễu), dữ liệu dev cho 3 hộp. history.md: điều phối ghi (S5 fp đổi).
- ĐỢT #114b (2026-12-06, dev chốt sau ảnh #114 — lượt vibe be,fe,test,spec — một agent): cột Phòng 84 → 132 (ô lọc đọc trọn; khối trái 500, ngưỡng dính 4 = 1154); cột Khách BỎ ô lọc ⇒ «Tìm tên khách» ô tìm LÕI hàng công cụ (`guestSearchStep`, `guestName`); ô Loại phòng «Tất cả» + MỌI loại của đơn (BE `GetRoomCounts.roomTypes`); khung hẹp Tiền DV → Đã TT → Số dư Folio → Tổng. Ảnh `.local/ui-snap/114b-luoi`. Test `reservation-grid-114b.test.mjs` (đột biến 14/14).
- ĐỢT #114 (2026-12-05, dev chốt — lượt vibe spec,be,fe,test — một agent): hộp Khách validate CHỈ lõi (bỏ tự focus khi mở + errorKey / attempted / revealError / focusFirst ⇒ markAllAsTouched + focusFirstInvalid); lint lõi UL31 / UL32 nối vào `npm run check` FE (nợ UL31 9 tệp ở `hms/scripts/ui-known-debt.txt` ⇒ ĐỢT #115); lưới «Phòng & giá» `[stickyEnd]` theo khung (hẹp chỉ «Tổng») + lọc trong cột (roomCode / guestName / roomTypeId, bỏ ô tìm hàng công cụ); BE RoomCode / GuestName. CHỜ: khởi động lại API + ảnh 1366 + thăm dò `ui-snap --probe-form` (vỏ `scripts/ui-snap-jpg.mjs`) SAU (điều phối). Kế: ĐỢT #115 (backlog).
- ĐỢT #113 (2026-12-05, dev chốt — lượt vibe spec,be,fe,test — một agent): lưới «Phòng & giá» — BỎ nút «Tìm» + ô nổi, ô tìm của `g-list-toolbar` luôn hiện (`keywordStep`: 1 ký tự chờ, không gọi API; lệch DT-11 vì lõi bắt buộc `searchLabel`); ba cột tiền mỗi phòng ở nhóm dính PHẢI Tổng → Tiền DV → Đã TT → Số dư Folio (`[stickyStart]=5` `[stickyEnd]=4`; `roomMoneyColumns`); BE `FolioCharges` / `FolioPaid` / `FolioRoomPosted` từ `FolioOrderBalance.RoomMoney` (cùng lần đọc `GetOrderBalanceAsync`, 0 truy vấn thêm); nạp lại giữ lưới cũ (`gridGate`). Test FE `reservation-grid-113.test.mjs` 12 ca (đột biến 13/13), BE `ReservationRoomMoney113Tests` 5 ca (đột biến 6/6). CÒN: điều phối khởi động lại API + chụp cột tiền; dev xem 1366 (0 đêm trọn — backlog #113); history do điều phối ghi. Chi tiết: decisions #113, `ui-design-detail.md` v2.15.
- ĐỢT #112 (2026-12-05, dev báo «Khách mới không lưu» + Giới tính dùng SELECT — lượt fix fe,be,test,spec — một agent): HAI nguyên nhân gốc tái hiện thật — (FE) Giới tính bắt buộc là nhóm nút ẩn nhãn ⇒ nút dừng ở ô `sex` không ai thấy ⇒ thành Ô CHỌN bắt buộc; (BE) `AddNewGuest` gọi CMD-04 thiếu `Mode = Apply` ⇒ «Created» không ghi, không gán ⇒ sửa + chặn «Created không mã» ở BE và FE (`newGuestLanded`); thiếu quyền ⇒ báo. Kết quả: `ui-design-guest.md` mục 13. Còn: **khởi động lại API** rồi xác minh lưu thật một lần + «Khách cũ» tìm «khach thu» (backlog «Đợt #112»); history.md: điều phối ghi.
- ĐỢT #111 (2026-12-05, dev chốt — lượt vibe spec,fe,test — một agent): dải đầu hộp Chi tiết đơn 8 ô RỘNG BẰNG NHAU (subgrid 3 hàng; 2 × 4 khi < 1600 px) — Trạng thái «Lập …», Đối tác chỉ nhóm, Lưu trú gọn (thứ ở tooltip), ô MỚI «Tổng tiền dịch vụ» (= balance + paidNet, không đổi BE) — + cột «Số dư Folio» trong khối dính lưới Phòng & giá. Kết quả: `ui-design-detail.md` v2.14. Còn: backlog «Đợt #111» (một bảng màu số dư cho cả hộp — hỏi dev; P-3); history.md: điều phối ghi.
- ĐỢT #110 (2026-12-05, dev chốt theo mặc định — lượt vibe spec,fe,be,test — một agent): C sửa sau review lần 5 (C1 tooltip cột Nhóm đối tác / Đối tác, C2 ẩn «Tên đặt phòng» khi ẩn danh, C3 test đồng hồ GetUndoPrecheck, C4 nit) · A hộp Khách cũ / Khách mới theo `ui-design-guest.md` mục 12 (URL tuyệt đối mọi ô tìm form, `g-errors-inline`, «Khách mới» từ hộp cũ, hai nhóm, tự điền Loại giấy tờ, «Khách có hồ sơ», điền sẵn theo cả đơn; BE tìm khách không dấu) · B «Nạp mượt» (`ui-design.md` mục cuối). Còn mở: backlog «Đợt #110» (FindConflictAsync đồng hồ, EV-24 BookingName, nạp mượt module khác, phiếu lõi L-1…L-5 + LÕI-NM). history.md: điều phối ghi.
- ĐỢT #109 (2026-12-05, dev chốt 11 mục sau review lần 4 — lượt vibe spec,fe,be,test xong — một agent): W1 typePx · W2 dải Người đặt chỉ SĐT · W3 screens.yaml (bỏ khoá `matrix:` — GAP CHECK 46) · W4 RoomPlan fullscreen · W5 UndoCheckOut một businessNow · tự cuộn chỉ mở / trang / lọc · nit (i18n P./#id/T, ⓘ bàn phím, Lịch sử) · tab Thông tin đơn ĐẦY ĐỦ ba nhóm. Kết quả: `ui-design-detail.md` v2.12. Còn: khởi động lại API (W5), điều phối ghi history + review; hỏi dev nhãn autoMoveToMain; backlog «N-còn».

- HỘP CHI TIẾT ĐƠN v2 (decisions #108, 2026-12-04, lượt vibe spec,fe,be,test xong — một agent): dải 7 ô ở `[summary-band]`, lưới `g-list-toolbar` + `g-simple-table` dính lõi, Loại phòng nhận phần dư (`--rv-type-w`), Thanh toán chip có số + rỗng thật, Thông tin đơn MỘT ct-info, Lịch sử BẢNG; B1 EditRoom `businessNow` một lần, B2 test applock UndoCheckOut; RoomPlan Tạo đơn 2xl. Kết quả / lệch: `ui-design-detail.md` v2.11. Còn: khởi động lại API (B1), điều phối ghi history + review; phiếu lõi P-1…P-4 + 3 phiếu nhỏ (backlog «Hộp Chi tiết đơn v2»); câu hỏi: hộp CHI TIẾT từ Sơ đồ phòng vẫn `dialog-xl`.
- REVIEW ĐỘC LẬP LẦN 2 — 8 MỤC (decisions #107, 2026-12-04, lượt fix spec,be,fe,test xong — một agent): QUÁ HẠN theo GIỜ nghiệp vụ (giờ trả < ngày hệ thống + giờ hiện tại) cho Tồn theo khoảng / theo đêm / phòng thật INV-15 (`IReservationAvailability.BusinessNow`, đồng hồ tiêm cho test); hoàn tác Check-out kiểm INV-15 + Tồn THẬT trên khoảng SAU hoàn tác (applock tồn trước đọc, `HET_PHONG`); thuê giờ quá giờ giữ phòng thật; test controller RoomPlan đọc quyền SetManualPrice; Mã OTA LUÔN hiện (thay #105 S2, gỡ `IsOta` / `PartnerGroupIsOta`). Điều phối: khởi động lại API, review độc lập, ghi dòng `row` (S4 / S5 FAIL tới lúc đó là dự kiến); chờ dev xác nhận mục 2 giữ `GATE_BLOCKED`.

- REVIEW ĐỘC LẬP 10 MỤC (decisions #106, 2026-12-04, lượt fix spec,be,fe,test xong — một agent): khởi động lại API (EditRoom / INV-15 / GetEmptyRooms theo khoảng đang giữ, Check-out lô bỏ giờ chung cho phòng có tiền giờ / phụ phí, CreateByRoom kiểm SetManualPrice, giá tay trùng đêm, «Còn nợ» HAVING); review độc lập; RoomPlan (controller + service) có đổi chữ ký — module RoomPlan cập nhật spec / decisions #11; ghi dòng lịch sử (S4 / S5 FAIL tới lúc đó là dự kiến).

- RÚT GỌN FORM TẠO ĐƠN (decisions #105, 2026-12-04, lượt vibe spec,be,fe,test xong — một agent): S1 Thanh toán chọn sẵn TIEN_MAT · S2 Mã OTA chỉ khi nhóm OTA · S3 Tên đặt phòng chỉ khi Khách đoàn (xuống hàng 2 Tùy chọn thêm) · S4 bỏ công tắc FOLIO Main ở form tạo · L1 nhóm một đối tác ⇒ chọn sẵn. BE chỉ THÊM trường đọc `IsOta` (SearchPartnerGroups) + `PartnerGroupIsOta` (GetFormContext.defaultPartner) ⇒ điều phối khởi động lại API rồi chụp 1920 `--open-add`; review độc lập; dev nhìn 2 điểm [AI-PROPOSED] ở #105; ghi dòng lịch sử (S4 / S5 FAIL tới lúc đó là dự kiến).

- ĐỢT 2026-12-04 «giờ chọn tay + Tồn theo thời gian» (decisions #103 / #104, DT-22…24, hộp Tạo đơn 3xl — lượt `spec,be,fe,test` xong): khởi động lại API; chụp 1920 `--open-add` (3xl) + hộp chi tiết (D1–D3); review độc lập; Sơ đồ phòng còn `dialog-xl` (module RoomPlan — backlog); ghi dòng lịch sử (S4 / S5 FAIL dự kiến).

- ĐỢT SỬA GỘP «NGÀY HỆ THỐNG» (decisions #102, 2026-12-04, lượt `spec,be,fe,test` xong — một agent): khởi động lại API (VW-02 Checkin quá hạn + cộng dồn theo mốc, giờ thực tế = ngày hệ thống + giờ, bỏ EditActualCheckOut ở máy chủ, GetAvailability trả `nights`); review độc lập; dev xác nhận 3 điểm [AI-PROPOSED] ở #102; backlog «Đợt sửa gộp 2026-12-04» (chỉ mục VW-02 đề xuất, dòng SSO EditActualCheckOut, F-11-02 câu NA-04); ghi dòng lịch sử (S4 / S5 FAIL tới lúc đó là dự kiến).

- FIX ĐÊM MỚI GIÁ 0 ⇒ DEV CHỐT «đêm mới LUÔN theo bảng giá» (2026-12-04, decisions #97, lượt `fix be,test,spec` xong): khởi động lại API; review độc lập BE (EditRoom / CheckInPricesAsync); chạy script CHỈ ĐỌC `2026-12-04_kiem-dem-gia-tay-gia-0.sql` để xem dữ liệu cũ (backlog); FE M2 «giá ước tính» đã theo luật mới (đêm cũ giá lưu + đêm thêm bảng giá) — review FE / fe-review; câu THIEU_GIA EditRoom / Check-in đổi «… cập nhật bảng giá rồi thử lại»; ghi dòng lịch sử (S5 FAIL tới lúc đó là dự kiến).

- GIỜ CHUẨN THUÊ NGÀY (decisions #98, 2026-12-04, xong BE + FE + test): khởi động lại API (máy chủ bỏ qua giờ gửi khi thuê ngày) rồi chụp lại 1920; review.
- REVIEW HỘP TẠO ĐƠN 2026-12-04 (decisions #96, lượt fix spec,be,fe,test xong — 31 mục): điều phối chạy `sso-122` (SSO) rồi cấp quyền `Reservation/SetManualPrice` cho vai trò cần nhập giá tay; khởi động lại API (CreateReservation / AddRoom nhận quyền, GetFormContext trả partnerGroupName); chụp lại 1920 (lỗi dòng / bảng nổi khách cũ); review lại; ghi dòng lịch sử (S4 / S5 FAIL tới lúc đó là dự kiến). Mục để sau: backlog «Review hộp Tạo đơn 2026-12-04».

- KHÔNG CHO ĐẶT VƯỢT (2026-12-04, decisions #95, lượt `spec,be,test` xong): FE (agent khác) gắn `HET_PHONG` vào ô theo `field` / `stockShortages`, trần Số phòng = Tồn; review độc lập BE; khởi động lại API; dev xác nhận 2 điểm [AI-PROPOSED] (gia hạn phòng-đơn đã xếp, hoàn tác Huỷ có phòng); dữ liệu dev đã đặt vượt từ trước KHÔNG tự sửa (backlog); ghi dòng lịch sử sau review.

- HỘP CHI TIẾT ĐƠN (2026-12-03, decisions #86–#91, lượt `spec,be,test` xong): điều phối chạy SQL `2026-12-03_reservation-room-price-is-manual.sql` (OPER, TRƯỚC API mới) + `sso-121` (SSO) rồi cấp quyền EditRoomPrice; review độc lập BE (B1–B6 + điểm nối Folio VW-05 / VW-06); lượt FE theo `ui-design-detail.md` + api.yaml khối cuối; ghi dòng lịch sử (S5 FAIL tới lúc đó là dự kiến — gồm cả sửa của lượt đặt cọc #85).

- ĐỢT 4: FE ĐÃ dựng (4 màn); review độc lập; điều phối chạy migration OPER + sso-117 sau review, ghi dòng `row`; nợ D4 chọn tất cả theo bộ lọc (ui-debt).

- ĐỢT 3: review độc lập, chạy `sso-111`, ghi dòng `row` (S5 FAIL tới lúc đó là dự kiến); chốt decisions #38, #43, #44.
- ĐỢT 2: lượt FE (`fe`) theo screens.yaml (9 màn mới) + ui-debt; điều phối: review độc lập, chạy `sso-101`, ghi dòng `row` (S4 / S5 FAIL tới lúc đó là dự kiến). Còn hoãn: backlog «Đợt 2 còn hoãn».

## Không đụng

- Lõi `PTCore.*` (`src/Core/**`, `src/Services/**`), FE dùng chung `src/Core/FE/**`, phần mềm khác (`src/Apps/<Mã khác>/**`), module khác — hỏi coder trước.

## Lệnh kiểm nhanh

```
dotnet test {app_tests}/{tests_project}.csproj -c Debug -nodeReuse:false --filter "FullyQualifiedName~PMS"
# {host_project}.exe đang chạy giữ khoá DLL (MSB3027/3021, 0 lỗi C#) ⇒ thay bằng (script do repo phần mềm giữ — `{app_root}` = `src/Apps/<Mã>`, đường dẫn LOGIC; thật = `scripts/gate-be.ps1` ở gốc repo phần mềm; hiện chỉ BDS có): powershell -NoProfile -ExecutionPolicy Bypass -File {app_root}/scripts/gate-be.ps1 -Filter "FullyQualifiedName~PMS"
cd {app_fe} && npm run check && npx tsc -p tsconfig.app.json --noEmit && npx ngc -p tsconfig.app.json --noEmit
# screens-check: chạy từ thư mục LÕI (`_bmad/…` chỉ có ở lõi); `{app_contracts}` = `src/Apps/<Mã>/_contracts` (đường dẫn LOGIC — công cụ tự dịch sang repo phần mềm)
powershell -NoProfile -File _bmad/tests/screens-check.ps1 -Module {app_contracts}/modules/Reservation
```
