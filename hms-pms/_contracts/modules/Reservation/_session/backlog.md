# Backlog — Reservation

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

Chỉ chứa việc CÒN MỞ (dọn 2026-12-10, đối chiếu với mã). Việc đã đóng và bản trước khi dọn: [backlog-archive.md](backlog-archive.md). «(chưa kiểm lại)» = chưa đối chiếu được lúc dọn.

`[→]` = việc theo dõi ở nơi khác: sổ của module chủ, hoặc nhóm đề nghị lõi ở [de-nghi-loi.md](../../../_plan/de-nghi-loi.md).

## Đáng làm trước

- [x] **B01** Số giấy tờ trên URL — PMS làm được rồi: lõi 7.3.0 đã cho `ct-select-for-api` gửi POST (`searchMethod="post"`). Bật POST ở ô «Khách cũ» (`SearchGuestCustomers`) và `SearchCustomers` (SĐT / họ tên người đặt), rồi bỏ đường GET. Gợi ý «Khách mới» đã sang POST (decisions #133) · AN NINH · BE + FE ⟶ ĐÓNG 2026-12-28 (A-243, decisions #184).
- [ ] **B02** Hộp Check-out chưa mở hộp «Tính tiền phòng» của Folio (ROOM_HOUR / EAL_OUT, truyền giờ rời thực); hiện chỉ mở từ màn Folio (`folio-main.component.ts:1148`). (review #31 đợt 3) · VIBE · FE Ghi 2026-12-12: B89 đã đóng bằng ô «Giờ ra» của hộp tính tiền phòng (Folio #77); còn lối vào có giờ ra TỪ hộp Check-out.
- [ ] **B03** EV-24 ẩn danh người đặt chưa che `BookingName` của đơn đoàn (`ReservationCustomerErasureHandler`) ⇒ đơn đã ẩn danh còn tên. (review lần 5) · FIX · BE
- [→] **B83** Lưới của lõi: hai cột ghim phải (Số dư Folio + nút tác vụ) hở một vạch ~1 px, thấy mẩu chữ của cột đang cuộn bên dưới (ảnh `res-134b`, #134). Chưa tìm nguyên… ⟶ chờ lõi: nhóm 15 ở `_contracts/_plan/de-nghi-loi.md`.

## Chưa xem trên màn thật / chưa kiểm

- [ ] **B98** Hộp Check-in: tiêu đề ẩn của bảng khách đọc nguyên «Khách trong phòng ({{n}})» (chỉ trình đọc màn hình; có từ trước #164). · FIX · FE
- [ ] **B96** Tên khoản phụ phí chưa thống nhất: hộp Check-in / Check-out ghi «Phụ phí đến sớm / về muộn», menu Folio và tab khai giá còn tên khác — chờ dev chọn một tên. · VIBE · FE
- [ ] **B10** Cần dữ liệu có phòng đang ở: Check-out, Đổi phòng, Hoàn tác Check-in / Check-out, Gỡ khách, Không đến một phòng, popup Rút ngày trả, ô khoá ở hộp Check-out; kèm `--probe-form`. (#115, #122, #124) · TEST · DỮ LIỆU
- [ ] **B11** Lô (xem trước, Không đến, Đổi ngày trả, Thêm nhiều phòng, nhập khách xem trước / kết quả); trạng thái bị chặn, lỗi tải, lỗi nạp khách; khách đoàn, tạm giữ, thuê giờ, chỉ xem, hồ sơ đã gắn; Xuất Excel + hộp Khách sau #118. (#122, #124, #128) · TEST
- [ ] **B12** Hộp Chi tiết / Tạo đơn: chế độ «Sửa giá» (tài khoản chụp thiếu quyền `EditRoomPrice`), ✎ giá tay, cọc + mã tham chiếu, «Khách có hồ sơ», nạp lại không chớp / giữ con trỏ, hai lớp mờ chồng, Sửa đơn chỉ xem, tiếng Anh, khổ < 961px, đi Tab bằng bàn phím. (#118, #120, #121, #125) · TEST
- [ ] **B13** Danh sách: tiếng Anh, pill khác «Đã đặt», trang đủ 50 dòng, «Bộ lọc nâng cao», lọc ngày gọn. Lưới đơn: ba cột tiền chưa thấy số khác 0; ảnh «ngoài kỳ lưu trú» mới là mô phỏng. (#113, #118, #119) · TEST
- [ ] **B14** Khoá thật SQL Server của TryClaim lô chưa chạy trên CSDL thật; tìm khách không dấu («Nguyen» ra «Nguyễn») chưa thử trên collation dev. (đợt 4, #110 A7) · TEST

## Chức năng hoãn

- [ ] **B20** Cảnh báo mềm «đơn khác cùng đối tác / cùng điện thoại giao khoảng ngày» (R-06-02-8, UI-06-02-5). · VIBE · BE + FE
- [ ] **B21** Đổi kiểu thuê giờ → ngày (R-06-04-21), sửa giờ vào thực (R-06-04-22), nhập tay tiền giờ khi thiếu mốc (R-06-07-34/35, cần đường ghi ở Folio). (#32, #35) · VIBE · BE / FE
- [ ] **B22** Tạo đơn: màu lịch (UI-06-02-6), lưới giá tay THEO ĐÊM (UI-06-02-3, GAP G4), «Thêm mới người đặt» (UI-06-02-8) — `ui-design.md` ~895, chờ dev bỏ hay làm. · SPEC · FE
- [ ] **B23** Lô Check-out: một giờ rời cố định cho mọi dòng + «Ra trong ngày nhận phòng». (#55; chưa kiểm lại) · BE
- [ ] **B24** UI-06-13-5 / -8 / -9 (dev chốt không làm ở đợt 3). · FE
- [ ] **B25** Quyền `OverridePriceGroup` chưa làm (CR-13). · SPEC · BE
- [ ] **B26** VW-03 đếm nhóm (R-06-01-23) và công bố view cho module khác khi có bên gọi. (chưa kiểm lại) · BE
- [ ] **B27** Cọc TIỀN MẶT khi chưa mở ca chỉ biết lúc bấm Lưu: `GetFormContext` trả `hasOpenShift` + cảnh báo ở ô Phương thức. (review hộp Tạo đơn #29) · VIBE · BE + FE

## Chờ dev quyết

- [ ] **B30** Ba bảng màu cho số dư: `balanceTone` (0 xanh · dương đỏ · âm vàng), danh sách / dải đầu `balanceView` (dương vàng · âm xanh), cột lưới #111 (âm info) — chọn một. · FE
- [ ] **B31** Đặt cọc lúc tạo đơn có đòi thêm `Folio/PostPayment` không; trùng mã tham chiếu cọc đang CHẶN, có cho «vẫn ghi» không. (#85) · SPEC · BE / FE
- [ ] **B32** Gỡ khách trước giờ vào của dòng: đang mặc định giờ vào của dòng. (R-06-09-18) · SPEC · BE
- [ ] **B33** «Tổng tiền đã thu» (cột bật lại) hiện số âm; chip «Tất cả n» tab Thanh toán đếm khác hàng tổng vì dòng huỷ. (#109, #119) · FE
- [ ] **B34** Danh sách: hai phòng-đơn cùng một phòng thật hiện mã hai lần — khử trùng không. (#130) · FE
- [ ] **B35** Hộp Sửa phòng: nạp lại đêm đã ghi tiền bị lỗi thì mất dòng ở «Thay đổi khi lưu» — giữ số cũ không. (#126) · FE
- [ ] **B36** Mã `EditActualCheckOut` không còn nơi đọc; gỡ dòng SSO không. (#102) · SPEC · SQL
- [ ] **B37** Dòng lô: lưu thêm `ResultDetail` / `FeeTransactionId` / `ItemParamsJson` / `HotelId` không. (#49) · SQL · BE
- [ ] **B38** Mã đặt phòng: đang `sp_getapplock` + MAX; đổi sang bảng đếm nếu dev cấp DDL. (H5, QP-7) · SPEC · BE

## Chờ module khác

- [ ] **B40** MOD-02: công bố CMD-05 để khoá phòng cũ khi đổi phòng. (R-06-06-23) · BE
- [ ] **B41** Customer: mã lỗi riêng của CMD-04 cho dòng nhập. (#57) · BE
- [ ] **B42** Sửa câu test «năm lối tắt» (`folio-money-path.test.mjs`, nay sáu). Phần cổng `CON_PHI_HUY` giao Folio làm chủ (sổ Folio, mục GATE-12) vì đó là quy tắc tiền của Folio · TEST
- [→] **B43** Declaration: dùng `ReservationListRooms.NaturalKey`, bỏ bản `private` ở `DeclarationService.GuestList.cs:268`. (#130) · BE ⟶ theo dõi ở sổ Declaration, mục `NaturalKey` (mã phải sửa ở `DeclarationService.GuestList.cs`).
- [ ] **B44** RoomPlan: F-05-04 R-05-04-24 còn ghi «không chặn theo tồn» (nay K02 chặn `HET_PHONG`); chưa kiểm hộp K02 gắn lỗi theo ô. (#95) · SPEC · FE
- [ ] **B45** «Nạp mượt» cho module khác (Folio đã dùng `LoadGate`; còn lại chưa kiểm). (#110) · FE

## Đề xuất cho lõi

- [ ] **B51** Lõi đã có thanh cuộn mảnh cho bảng (`[thinScrollbar]`, 7.2.3 — việc chuyển sang dùng nằm ở mục B60). Còn thiếu ở lõi: tooltip rê chuột nhận TemplateRef · `ct-select-for-storage plain` bỏ placeholder khi giá trị 0 · chip không số · câu dài của `g-errors-inline` không đẩy hàng dưới (chưa kiểm lại từng ý với 7.3.0). Nhóm 8 ở `_contracts/_plan/de-nghi-loi.md` · LÕI
- [ ] **B52** Lõi đã có: `ct-choice-group` vẽ lỗi bắt buộc (06/12), `placeholderLabel` cho ô tìm của `ct-select-for-api`. Còn thiếu ở lõi: `(searchChange)` + dòng «＋ Tạo mới», `[autoOpen]`; `readonly-table` cấm `find`. Nhóm 8 ở `_contracts/_plan/de-nghi-loi.md` · LÕI
- [→] **B84** Chưa có phiếu (chờ dev gật): `ct-select-for-api` / `-multi` của lõi không có chế độ ô lọc ⇒ ở hàng lọc bảng vẽ cỡ ô form, mũi tên ▼ thay phễu. App đang đỡ bằng… ⟶ chờ lõi: nhóm 7 ở `_contracts/_plan/de-nghi-loi.md`.

## Kỹ thuật nhỏ (perf, test, nit)

- [ ] **B60** Hộp Chi tiết: dùng bản lõi đã có thay chỗ vá — `[hideZeroChips]` (đang `visibleChips`), `.g-band-items` (đang `.rv-band__cell`), `[thinScrollbar]` (đang đặt `scrollbarWidth` bằng JS, `reservation-detail.component.ts:926`), cột `fill`, `.g-table-wrap`, chân bảng «4 phòng», lỗi của `ct-stepper` / câu `mat-error`. · VIBE · FE
- [ ] **B61** Perf: đổi nhóm / đối tác đọc đêm đã ghi tiền + giá TỪNG phòng-đơn (#91) · chưa có báo giá theo lô · lưới nạp đủ đêm rồi ẩn cột (#118) · xem trước nhập gọi lại CMD-04 mọi dòng, vòng lô không trần thời gian (#58; hai ý cuối chưa kiểm lại). · BE
- [ ] **B62** Tồn / khoá: xem trước lô Thêm phòng chưa kiểm Tồn · ~~Đổi phòng sang loại khác chưa kiểm Tồn loại mới (#95)~~ (ĐÃ làm 2026-12-25, decisions #169) · `AddRoom` chưa khoá chia sẻ RoomType (#72) · ~~chưa có chỉ mục `IX_ReservationRoom_HotelId_Status_CheckOutTime` cho truy vấn Tồn (#102)~~ (ĐÃ có 2026-12-27, decisions #177). · BE · SQL
- [ ] **B63** Một đồng hồ: `FindConflictAsync` còn bản tự đọc giờ ở Assign / CreateByRoom / EditHelpers / Move / RoomPlan Create. (review lần 7 W4) · BE
- [ ] **B64** Lô: lệnh đơn lẻ chưa nhận `BatchId`, AssignRoom / AddGuest chưa nhận `ExpectedDate`, nhập khách chưa gửi `ExpectedStatus`. (#51, #53, #59) · BE
- [ ] **B65** Tạo đơn tự viết `focusField / focusRow` sau lỗi máy chủ; hộp Xếp phòng `markAllAsTouched` mà không nhảy ô (`reservation-assign-form.component.ts:198`). (review lần 7) · FE
- [ ] **B66** Lỗi trùng mã đặt phòng trực tuyến không trả `field` (`ReservationService.Create.cs:120`) · nhật ký giá còn dạng «700,000» (`ReservationEditRules.cs:162`). · BE
- [ ] **B67** Khung xương thẻ khách đếm cả khách đã rời · tick «Không có giấy tờ» rồi đổi phòng thì nhảy về phòng cũ · Tạo đơn chưa gõ được tới khi tồn + giá về; đổi khách sạn rồi «Thử lại» có thể ra bảng rỗng. (#121; hai ý sau chưa kiểm lại) · FE
- [ ] **B68** Bố cục: Tạo đơn / Check-in 2 cảnh báo ở 1366×768 phải cuộn · hơn 5 loại phòng thì hộp nở một lần · 1920 xem tất cả đêm tràn 10px · cột «Lưu trú» 168 nếu mã phòng dài hơn 3 ký tự · ô ngày giờ «Thêm nhiều phòng» hiện giây. (chưa kiểm lại) · FE
- [ ] **B69** Nit #118: câu `outsideBefore` khi ngày rơi khoảng trống; chú thích ngoài kỳ có thể bị cắt; ngưỡng `stickyEnd` tính theo cột 110. (chưa kiểm lại) · FE
- [ ] **B70** UndoCheckOut mới đo phần kiểm (thêm `CodeErrRoom` ở phần ghi) · quét khoá i18n mồ côi cần công cụ hiểu `modulePrefix` · BE trả `ServiceAmount` / `RoomPostedAmount` (tuỳ chọn). (chưa kiểm lại) · TEST · BE
- [ ] **B71** Tài liệu còn câu cũ: `ui-design.md` ~722 / 796 / 816 nói trần CF-16 · F-06-07 dòng 114 nói NA-04 so «đồng hồ UTC+7». Hộp Check-in chưa hiện số dư Folio (chưa kiểm spec còn đòi không). · SPEC

## Dữ liệu / triển khai

- [ ] **B80** Máy / môi trường khác: chạy script chỉ mục 2026-12-10 + `reservation-room-price-is-manual` (trước API), `hsb-binding-deposit`, sso-121 rồi cấp quyền `EditRoomPrice` / `SetManualPrice`; xuất lại baseline / `schema.current.sql`. (chưa kiểm dev đã chạy hết chưa) · SQL
- [ ] **B81** Dữ liệu cũ: đêm giá 0 (chạy script chỉ đọc `2026-12-04_kiem-dem-gia-tay-gia-0.sql`) · đơn đã đặt vượt tồn — dev quyết cách dọn. (#95, #97) · DATA
- [ ] **B82** Người đã lưu cấu hình cột trước #119 còn thấy bộ cột cũ ⇒ bấm «Khôi phục mặc định»; chưa đo thời gian sắp «Lưu trú» trên dữ liệu lớn. · DATA
- [ ] Chưa in / thu gộp đơn sảnh + đơn phòng (A-186 hoãn) · VIBE · BE+FE (phần «công suất / RevPAR còn tính hội trường» XONG 2026-12-27: `Application/NonLodgingRooms.cs`, R-02-04-24, A-238)
- (2026-12-17) Dashboard (OperationsReport, lệnh GetOverview) đọc IReservationService.GetOverdueHoldCount + chip «Chưa xếp» của CountShortcutsAsync của module này, chỉ đọc; đổi ý nghĩa / chữ ký thì chạy lại test OperationsReportOverview*.
- [ ] (Folio #84, review 2026-12-17) Hộp Hoàn tác Huỷ / NoShow chỉ báo «còn phí huỷ» trước vướng «hết phòng»: huỷ phí xong mới biết không hoàn tác được, phiếu thu cân kẹt ở Folio phòng — báo cả hai cùng lúc · VIBE · BE

## Rà soát UX 2026-12-24 (cụm Đặt phòng)

- [→] **B100** `framework` (đề xuất lõi, chưa có phiếu): `findSelectApi` thiếu `loadInitial` ⇒ ô lọc cột «Đối tác» mở ra rỗng (cột «Nhóm đối tác» đã nạp sẵn bằng… ⟶ chờ lõi: nhóm 7 ở `_contracts/_plan/de-nghi-loi.md`.
- [ ] **B101** Chữ «Tiền phòng» còn ở tên dịch vụ cấu hình / tab «Tiền phòng hệ thống» của Folio / dòng trạng thái Check-out «Tiền phòng: đã ghi đủ …» (ngoài danh sách chốt 2026-12-24; = UI-RV-3) — hỏi dev có đổi sang «Tiền DV» không · FE. (Phần tiêu đề Excel danh sách đơn đã đóng 2026-12-24 — xem backlog-archive.md.)
- [ ] **B103** Cụm Sơ đồ phòng dùng lại `ReservationCreateFormComponent`: chọn «Thuê theo giờ» (D10) + hỏi «Bỏ thông tin đã nhập?» (S10) đã có hiệu lực ở đó; nhãn «Thuê theo giờ» phải khớp ở màn riêng của cụm đó · FE
- [ ] (2026-12-25, từ A1-2) Hộp Đổi phòng: phòng trống của loại đã hết chỗ nay KHÔNG hiện trong danh sách mà không có lời giải thích ⇒ lễ tân thấy phòng trống trên Sơ đồ phòng nhưng không chọn được. Đề xuất: `GetMoveRooms` trả thêm tên các loại bị ẩn + màn hiện một dòng «Không hiện phòng loại … vì các đơn chưa xếp phòng đã giữ hết» · VIBE · BE + FE (chờ dev)
- [ ] (2026-12-25, câu hỏi của người review A1-2, thuộc chủ đề T2 của đợt review) Có cần quyền riêng cho «đổi vượt» khi phòng cũ hỏng mà loại đích hết chỗ không? Hiện chặn cứng như mọi lệnh khác của #95 · chờ dev

- [ ] (2026-12-25, review độc lập bản sửa A1-2) Lệnh Đổi phòng vẫn NHẬN phòng đích ngoài khu vực loại Hotel khi gọi thẳng API (danh sách thì không mời; có từ trước): Tồn đếm loại đích nhưng tổng phòng của loại không gồm phòng đó. Có chặn ở lệnh ghi cho khớp danh sách không? · chờ dev · BE
- [ ] (2026-12-25, review độc lập bản sửa A1-2) `UndoCheckOutStockAsync` tự tính «loại Tồn đếm phòng-đơn» bằng loại của phòng thật mà không lọc phòng Ngừng / khu vực (khác `ReservationStockTimeline.StockTypeOf`): chuyển sang dùng hàm chung · FIX · BE
- [ ] (2026-12-25, từ #170, [AI-PROPOSED]) Đang bấm chip «Thanh toán» thì hàng tổng ghi «Tiền thanh toán (n dòng)» với tổng mang dấu ÂM như sổ (cùng dấu các dòng trong bảng); dòng Folio / Trang lại ghi «Tiền thanh toán» số DƯƠNG. Dev muốn hàng tổng cũng dương thì đổi ở `txSummary`.
- [ ] (chủ chung cho mọi module — chỉ làm khi mở nút đổi ngôn ngữ, hiện chưa có: A-237 (14)) Hộp / tab giữ chữ đã dịch bằng `translate.instant` lúc dựng không tự dựng lại khi đổi ngôn ngữ: `reservation-transactions-tab`, hộp hàng loạt của Room, và các màn khác của Hoá đơn, Khai báo, Buồng phòng, Kho, Sơ đồ phòng, Đóng ngày, Báo cáo, Folio. Cách làm: gom `build()` + `onLangChange` + `takeUntilDestroyed` · FE.
- [ ] (2026-12-25, [AI-PROPOSED] theo review độc lập, chờ dev) «· k đã huỷ» ở hàng tổng nay đếm dòng huỷ CÙNG LOẠI với n (trước đếm mọi dòng huỷ đang hiện). Dev muốn đếm mọi dòng thì đổi ở `txSummary`.
- [ ] **[BE/ĐO] (2026-12-26, vòng sửa «tồn phòng», K2-14; KHÔNG làm) `IReservationAvailability.CheckSupplyCutAsync` cần đo trên SQL Server thật** — đọc ngày hệ thống HAI lần (một ở hàm, một trong `WindowDataAsync`), nạp MỌI phòng-đơn tương lai của khách sạn (cận trên `DateTime.MaxValue`), và lô 100 phòng chạy lại cổng cho TỪNG phòng trong giao dịch riêng (mỗi lần một lượt quét) dưới khoá tồn; đo thời gian giữ khoá + ~~cân nhắc chỉ mục `(HotelId, Status, CheckOutTime)`~~ (chỉ mục ĐÃ có 2026-12-27, decisions #177; hỏi tồn một đêm 69 → 5 ms) — BE (decisions #171).
- [→] (2026-12-26, lượt sửa 1 A-233, KHÔNG làm — chờ lượt riêng) GATE-03 (`FolioCheckoutGate.cs` ~136-139) cảnh báo «muộn … phút, chưa có phụ phí về muộn» khi ngày của giờ trả… ⟶ theo dõi ở sổ Folio, mục GATE-03 «chưa có phụ phí về muộn» (mã phải sửa là `FolioCheckoutGate.cs`).

- [x] (2026-12-27, K2-11) Cột chuỗi DDL `NOT NULL` mà cấu hình EF chưa khai `IsRequired` · FIX · BE ⟶ ĐÓNG 2026-12-27 (A-238): danh sách nợ có vì test so mô hình ĐANG CHẠY, mà lõi (`GlobalModelRules`) đổi mọi chuỗi thành cho NULL; `EfModelMatchesDdlTests` nay so mô hình CẤU HÌNH của module, nợ = 0.
- [x] (2026-12-27, K6-13 mẫu 4 = A1-19 của review 25/12) Lệnh cũ `Reservation/ChangePriceGroup` (giao diện không gọi nữa, decisions #100) vẫn mở và không kiểm đối tác của đơn có thuộc nhóm mới ⇒ gọi thẳng API tạo được đơn lệch nhóm, trái #100. Sửa: từ chối `PARTNER_NOT_IN_GROUP` ở nhánh không gửi đối tác (`ReservationService.Sensitive.cs`, `RunRegroupAsync`), hoặc gỡ hẳn action + quyền · FIX · BE ⟶ ĐÓNG 2026-12-28 (A-243, decisions #183: gỡ đường API, giữ quyền).
- [x] (2026-12-28, sót của A-238 K1-10) Tab Lịch sử của đơn: cột «Phòng» còn hiện số nội bộ («#1032») khi phòng chưa xếp, trong khi chỗ khác của hộp đơn ghi «Chưa xếp · Deluxe · 2» · FIX · BE (`ReservationDetailService.History.cs` biến `labels`; DTO `RoomLabel`) ⇒ dùng `PmsRoomLabels`, sửa mô tả DTO / api.yaml, thêm test **ĐÓNG 2026-12-28 (A-241).**
- [ ] (2026-12-28, review A-241 góp ý 5) Ô lọc «Phòng» của tab Lịch sử đếm số thứ tự phòng chưa xếp theo các phòng ĐÃ NẠP (`roomRefText`), còn cột «Phòng» đếm theo cả đơn ở máy chủ ⇒ đơn đoàn hơn một trang (50 phòng) có thể ghi hai số khác nhau cho cùng một phòng · FIX · FE (`reservation-detail.component.ts` `historyRoomOptions`) · có từ trước, đơn dưới 50 phòng không bị
- [ ] (2026-12-28) `scripts/e2e/e2e.mjs` chưa mở hộp chi tiết đơn trên màn thật nên không bắt được lỗi của #182 · thêm bước mở hộp đơn, bấm đủ tab và nút, rồi đếm lỗi trang = 0 · CÔNG CỤ ⟶ MỘT PHẦN 2026-12-28 (#185): đã mở hộp đơn, bấm «Hôm nay», ghi tiền phòng và xem nhãn đổi; CÒN bấm đủ tab và đếm lỗi trang
- [x] (2026-12-28, review #185) Đơn đã trả hết phòng trong ngày mà Folio còn số dư vẫn làm Đóng ngày vướng nhưng nhãn «Hôm nay» không nêu ⟶ ĐÓNG 2026-12-28 (#186, A-248).
- [x] (2026-12-28, thấy khi làm #186) Danh sách đơn vẫn hiện nút «Thu tiền» cho đơn đã trả / huỷ hết phòng mà sổ khác 0 (`rowPrimary` chỉ xét số dư) ⇒ mở Folio nhưng sổ đã đóng, không thu được. Hiếm gặp (Check-out và Huỷ chặn khi sổ khác 0) · FIX · FE (`reservation.list.util.ts`): đơn đã đóng thì để «Xem đơn» ⟶ ĐÓNG 2026-12-28 (#187).
- [x] (2026-12-28, tách từ dòng trên) Khách chưa khai báo lưu trú (NA-31) chưa có ở nhãn «Hôm nay» ⟶ ĐÓNG 2026-12-29 (#188, A-249).
- [ ] (2026-12-31, decisions #197, #198) Check-in / Check-out theo LÔ vẫn mở hộp hỏi lại; một phòng thì đã bỏ khi không có gì cần lưu ý · VIBE · FE · chờ dev quyết có làm theo không.
- [ ] (2026-12-31, nhỏ) Hộp Check-in phòng thuê GIỜ đến sớm hơn giờ chuẩn vẫn tô cam dòng «Sớm … (chuẩn 14:00)» dù thuê giờ không có phụ phí đến sớm và không hỏi lại · FIX · FE.
- [ ] (2026-12-31, soát độc lập #117, hiếm) Đồng hồ đã sang ngày trả nhưng chưa Đóng ngày: khách trả muộn đúng ngày trả của họ không còn câu nhắc phụ phí. Lúc đó phụ phí cũng chưa ghi được (R-08-06-8), phải Đóng ngày trước · muốn hộp nhắc «Đóng ngày trước rồi mới Check-out» thì dev quyết · VIBE · BE + FE.
