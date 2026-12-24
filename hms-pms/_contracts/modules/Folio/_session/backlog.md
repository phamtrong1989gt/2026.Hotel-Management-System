# Backlog — Folio

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

## Lỗi tìm được khi chạy thử toàn luồng 2026-12-11 (đã tái hiện trên bản sao CSDL; 5 mục đầu ĐÃ SỬA 2026-12-12 — decisions #76, test `FolioFix20261211Tests`, `folio-fix-20261211.test.mjs`; còn mở 2 mục cuối)

- [x] **CHẶN** Điều chỉnh sau ngày đóng: thêm dòng 0 đồng + công nợ + hoàn tiền mặt được nhận (thử 5.000.000: két chi, nợ đối tác tăng, không có doanh thu). R-08-08-16: tổng dòng cân phải bằng |S| · FIX · BE ⟶ ĐÓNG 2026-12-12 (#76 b): dòng «add» 0 đồng bị từ chối `AMOUNT_ZERO`, S = 0 không có dòng cân.
- [x] **CHẶN** Đền bù rồi huỷ chính dịch vụ đó ⇒ bill âm, hoàn được tiền mặt dù khách chưa trả đồng nào (thử 500.000) · FIX · BE (chặn huỷ khi đền bù còn lại vượt số khách nợ) ⟶ ĐÓNG 2026-12-12 (#76 a): `COMPENSATION_OVER` ở Huỷ / Điều chỉnh / Điều chỉnh sau ngày đóng; `MoveTransaction` đã soát (SIGN_RULE chặn sẵn).
- [x] **CHẶN** Điều chỉnh giảm dịch vụ đã thu + hoàn tiền ⇒ mọi bill 0 nhưng phòng bị báo «thu thừa», không trả được phòng (dòng hoàn không đính phòng) · FIX · BE ⟶ ĐÓNG 2026-12-12 (#76 c): dòng cân mang phòng của dòng được điều chỉnh, nhiều phòng thì tách theo phòng.
- [x] Phiếu thanh toán: đảo khoản thu làm «Đã thanh toán» sai dấu, phiếu không cộng khớp (in −4.500.000, đúng −5.500.000; `FolioRules.Dot2.cs` Math.Abs) · FIX · BE ⟶ ĐÓNG 2026-12-12 (#76 d): cộng có dấu.
- [x] Hai yêu cầu giống hệt gửi cùng lúc: một cái báo «Thao tác không thành công» dù giao dịch đã ghi (kiểm trùng trước khi lấy khoá) · FIX · BE ⟶ ĐÓNG 2026-12-12 (#76 e): kiểm lại sau khi lấy khoá, trả kết quả của lần đầu.
- [ ] Giảm giá toàn đơn không trần (đúng R-08-02-43e): gõ thừa số thì bill âm và hoàn được tiền mặt — dev cân nhắc có đặt trần không · SPEC · BE
- [ ] Dịch vụ giảm giá đang cấu hình tắt IsNET ⇒ «Giảm theo %» luôn bị từ chối (kiểm dữ liệu khởi tạo) · DATA

- [ ] Lượt FE của #31 (M1–M6, M8–M10, M13, M25; route `folio`; `features/shared/request-intent.util.ts` — bài học #22; FE KHÔNG tính tiền để ghi — `FolioMath` chỉ ở BE) · SPEC · FE
- [ ] ĐỢT 2 (A-110): F-08-05 chuyển trang / chuyển Folio · F-08-07 phiếu thanh toán · F-08-09 số dư và kiểm điều kiện + M11 thanh toán thay khách bỏ đi, M12 thanh toán các bill còn dư, M14 huỷ và ghi lại (K18) · SPEC · BE+FE
- [x] ĐỢT 3 (A-136) phần spec + BE xong 2026-12-01: F-08-06 tính tiền phòng hàng loạt, F-08-08 điều chỉnh sau Check-out / đóng ngày + M7 ghi theo số phòng (cần `BatchOperation` / `BatchOperationItem`) · SPEC · BE+FE
- [ ] EV-05 (RoomPlan #29, trừ kho #38) và EV-06 (huỷ trả kho): phát ĐỒNG BỘ trong cùng giao dịch khi có bên nhận; EV-26 (lô) khi có hộp sự kiện lõi (A-55) · VIBE · BE
- [ ] Bán sản phẩm bật kho: nối trừ kho khi làm #38 Stock (đợt 1 KHÔNG trừ kho — DEV CHỐT 3) · VIBE · BE
- [ ] Kiểm hoá đơn MOD-09 (`BILL_TRONG_HOA_DON` / `GIAO_DICH_TRONG_HOA_DON`) khi có #34; kiểm phân bổ phiếu thu công nợ khi có #32; kiểm đóng ngày NA khi có #24 đợt 2 · VIBE · BE
- [ ] `TransactionCashReader` (Shift #26): giữ nguyên — #31 chỉ GHI đúng cột; nếu khối «Sửa sổ» của ca cần thêm trường thì sửa ở #26, không ở đây · VIBE · BE
- [ ] Điều chỉnh một phần nhiều giao dịch theo % / số tiền cho dịch vụ `BillType` 1 (đợt 1 chỉ `BillType` 0 — decisions #14) · SPEC · BE
- [ ] Làm tròn số ÂM của thuế phí: đang nửa ra xa số 0 (đối xứng); chờ kế toán thuế OQ-M08-001 · SPEC · BE
- [ ] Kiểm khoá TX-05 / TX-07 (`TransactionRepository.Locks.cs`) và thứ tự khoá trên SQL Server thật (test BE dùng khoá giả ghi thứ tự) · FIX · BE
- [ ] Đơn nhiều phòng-đơn: GetFolio tự làm mới 5 giây quét MỌI giao dịch của đơn (SumByBillAsync đọc ba cột hẹp + FillTotalsAsync) — cân nhắc GROUP BY ở CSDL SQL Server khi có số đo · FIX · BE
- [ ] G4: liệt kê mã giao dịch vướng GATE-07 ở thông điệp huỷ (hiện nối theo giao dịch); G5: số bill có thông tin khách ở bảng bill · SPEC · BE
- [ ] (a) FillTotalsAsync / SearchBills / SumByBillAsync nhóm trong bộ nhớ (đọc ba cột hẹp của cả đơn) — đã ghi ở dòng «Đơn nhiều phòng-đơn» phía trên; giữ · FIX · BE
- [ ] (b) Giảm MaxPage (R-08-10-6) không khoá với PostService đang chạy: một giao dịch commit đúng lúc có thể nằm ở trang vừa vượt — xác suất thấp, GĐ 6 xác nhận có cần khoá hay không · SPEC · BE
- [ ] (c) Số CÒN LẠI theo sản phẩm (và theo giao dịch) chưa có trong API cho hộp Điều chỉnh một phần (M6) — FE chỉ biết số gốc; thêm vào GetTransaction hoặc endpoint riêng · VIBE · BE+FE
- [ ] (d) FE hộp đền bù so «Số tiền» với số dư, còn BE so |Total| (gồm thuế phí khi dịch vụ không IsNET) ⇒ lệch hiển thị; chốt khi làm lượt sửa FE (dịch vụ COMPENSATION bắt buộc IsNET nên thường khớp) · SPEC · FE
- [ ] (e) Màn chọn đơn (mục menu «Folio», route folio) dùng Reservation/Index để tìm đơn: cần cấp kèm quyền Reservation/Index cho vai trò thu ngân hoặc endpoint tìm đơn riêng ở Folio · SPEC · BE+FE
- [ ] (f) RowVersion trên Transaction (R49) chưa có — chống ghi đè đồng thời đang bù bằng khoá hàng độc quyền (giao dịch gốc, FolioPageInfo, FolioSetting); thêm cột khi có migration · LÕI · BE
- [x] ĐỢT 2 (A-111) xong phần BE: F-08-05, F-08-07, F-08-09 (phần dưới) + M11, M12, M14 · SPEC · BE
- [ ] Lượt FE của ĐỢT 2 (M11, M12, M14, M15, M16, M20, M24; nút «Mở Folio» ở hộp đơn Đặt phòng — điểm nối #28) — dùng `ReplaceBlockCode`, `RemainingQuantity`, `BlockedIds`, `BillsWithInfoCount`, SearchBills(BalanceSign, OnlyOpenFolios) · SPEC · FE
- [ ] Reservation #28 đợt 3 gọi `IFolioBalanceView` (VW-06 / VW-22, DC-16) và `IFolioCheckoutGate` (GATE-03 / 04) cho Check-out / huỷ / NoShow · VIBE · BE (#28)
- [ ] GATE-06, GATE-10, GATE-12 chờ module chủ #24 đợt 2 / #29 / #34 (GATE-05 NA-06, NA-07, NA-15…24, NA-34 ĐÃ cài 2026-12-12, decisions #82) · SPEC · BE
- [ ] Nhóm cột thông tin khách của VW-22 chỉ cho MOD-09 (R-08-09-24) — làm cùng #34 · SPEC · BE
- [ ] EV-07 (chuyển trang / Folio) khi có bên nhận / hộp sự kiện lõi (A-55) · VIBE · BE
- [ ] Kiểm hoá đơn #34 (BILL_TRONG_HOA_DON) cho chuyển trang / Folio / huỷ / huỷ và ghi lại · VIBE · BE
- [ ] An toàn tổng Balance sau chuyển (BALANCE_MISMATCH) là lưới không với tới bằng API công khai — chỉ có đột biến đo qua tổng, chưa có test kích hoạt trực tiếp · FIX · BE
- [ ] Khoá thật SQL Server của MoveTransaction / ReplaceTransaction / PostPaymentAllBills chưa thử (test dùng khoá giả ghi thứ tự) · FIX · BE
- [ ] VW-22 / `SearchBills` (và `CheckoutCondition`, `GetOrderBalance`) gom bill + Skip/Take TRONG BỘ NHỚ (biên 100 đơn × trần trang): đơn lớn cần GROUP BY + phân trang ở CSDL SQL Server; `CheckoutCondition` hiện đọc tối đa 10 trang × 100 bill rồi báo `MoreBillCount` · FIX · BE
- [x] Huỷ và ghi lại đổi Payment / Deposit sang SỐ NHỎ HƠN có thể làm Refund đã ghi vượt số dư của bill (dev chấp nhận, Q1 review đợt 2) — chỉ kiểm trần Refund khi giao dịch cũ là Refund; cân nhắc kiểm bill sau thay thế · SPEC · BE — **đóng: tính năng đã bỏ 2026-12-11 (decisions #68)**
- [x] `GetTransaction` trả `DiscountRate` / `DiscountPrice` (giá trị cũ) cho hộp M14; `ReplaceTransaction` fail-closed khi thiếu chiết khấu (decisions #36) · FIX · BE+FE
- [ ] Khoá thật SQL Server (TX-05 / TX-07) của MoveTransaction / ReplaceTransaction / PostPaymentAllBills / PostPaymentOnBehalf CHƯA thử trên SQL Server thật (test dùng khoá giả ghi thứ tự) — thử khi có môi trường · FIX · BE
- [ ] IN PHIẾU (M20) dùng `window.print()` in cả khung ứng dụng: thiếu `@media print` DÙNG CHUNG của lõi (cùng cách Shift đang làm); xin lõi thêm kiểu in dùng chung rồi bỏ nợ UI-08-07-1 · LÕI · FE
- [ ] `ReceiptView` kèm thông tin khách của bill mà không kiểm quyền `Folio/Index` ở máy chủ (decisions #35): cấp kèm hai quyền; xin lõi hàm kiểm quyền theo mã trong dịch vụ nếu cần ẩn 6 cột · LÕI · BE
- [ ] `movePlan` (FE) chỉ kèm dòng điều chỉnh ĐANG HIỆN ở trang bảng hiện tại; bảng giao dịch CÓ phân trang nên dòng điều chỉnh ở trang khác không được kèm ⇒ BE `ADJUSTMENT_PAIR`. Đã giảm nhẹ: câu giải thích riêng `folio.code.ADJUSTMENT_PAIR` (hướng dẫn lọc bảng theo giao dịch gốc); sửa gọn hơn = BE tự kèm dòng điều chỉnh hiệu lực của gốc đã chọn (đổi R-08-05-13) · SPEC · BE+FE
- [ ] Lượt FE của ĐỢT 3: M7 (hộp ba trạng thái), M17 / M18 / M19 (hộp tính tiền phòng 2xl + xác nhận + kết quả), M21 / M22 / M23 (màn điều chỉnh fullscreen + xác nhận + không mở được); nút «Ghi dịch vụ theo số phòng», menu TIỀN PHÒNG HỆ THỐNG, «ĐIỀU CHỈNH SAU CHECK-OUT» ở M1; áp ui-design.md (5 điểm) + sửa M5 «Lưu và thêm mới» mất dịch vụ (BR-M08-047) + test · SPEC · FE
- [ ] `BatchOperationItem` không có cột số tiền tạm tính / số tiền mới / mã giao dịch ⇒ bảng kết quả phát lại (ERR-DUP) chỉ còn mã; thêm cột bằng migration khi bảng nền tảng được mở (A-63, CR-01) · LÕI · BE
- [ ] F-08-06 lô chạy ĐỒNG BỘ trong yêu cầu (như lô Buồng phòng #30): khách sạn lớn (≥ 300 dòng) có thể chạy lâu — cân nhắc chạy nền + thanh tiến độ khi có số đo · FIX · BE+FE
- [ ] EV-26 (lô kết thúc) và EV-05 tới MOD-12 ngoài điểm nối kho K59 chưa phát (chờ A-55); GATE-09 phần hoá đơn MOD-09 (BILL_TRONG_HOA_DON) chờ #34 · VIBE · BE
- [ ] FixLink của vướng NA-06 `THIEU_TIEN_PHONG` tới màn tính tiền phòng (R-08-06-33) — thuộc #24 (FolioRoomChargeNightAuditCheck ghi «không có màn») · VIBE · BE (#24)
- [ ] spec-lint R35: api.yaml 29 endpoint > 25 — chờ dev chọn giữ (một module, tệp partial) hay tách module spec cho thao tác lô / sau đóng (decisions #46) · SPEC · BE
- [ ] Khoá CHIA SẺ phòng-đơn (A-136 mục 4) mới thử bằng khoá giả; thử khoá thật SQL Server chen hoàn tác Check-in khi có môi trường · FIX · BE
- [ ] (review đợt 3 · major 3) M17 ROOM_HOUR / EAL_OUT không ghi được từ giao diện: lối vào có giờ ra thật (`CheckoutTime`, R-08-06-9a) là hộp Check-out của #28 — đã ghi một dòng ở `Reservation/_session/backlog.md` + drift #1; khi #28 làm xong thì đóng drift · VIBE · FE (#28)
- [ ] (Reservation decisions #91, 2026-12-03 — hộp CHI TIẾT ĐƠN) Reservation đã THÊM vào điểm nối của Folio (chỉ thêm, không đổi hàm cũ): VW-06 `IFolioBalanceView.GetChargedNightsAsync` (đêm đã có tiền phòng của nhiều phòng-đơn — một lần đọc, cùng điều kiện ChargedNights), VW-05 `IFolioTransactionView.ListPaymentsAsync` / `GetMoneyTotalsAsync` + kiểu `FolioPaymentQuery` / `FolioPaymentRow` / `FolioPaymentKindTotal` / `FolioPaymentPage` / `FolioMoneyTotals` — review độc lập phía Folio + ghi dòng lịch sử (fp Folio đổi) — REVIEW
- [ ] (dev 2026-12-08, decisions #55) DỌN «Điều chỉnh một phần» đã gỡ lối vào ở M1: FE `main/folio/adjust/` (tệp còn, không ai mở; khoá i18n `folio.adjust.*`, `folio.action.adjust`), `adjustableRows` ở `folio.util.ts`, phương thức `adjustPartial` ở `folio.service.ts`; BE `AdjustPartial` + `AdjustFolioPartialCommand`; quyền SSO `AdjustPartial`; `screens.yaml` M6 + `api.yaml`. GIỮ «Điều chỉnh sau Check-out / sau đóng ngày» và nhãn dòng «Điều chỉnh» của dữ liệu đã có · SPEC · BE+FE
- [ ] (dev 2026-12-08) Sau khi dev xem màn thật đã áp bản mẫu: xoá `features/sample/folio-adjust-preview` (lượt này CỐ Ý không `git mv` / không xoá vì thư mục chưa được git theo dõi) và ghi ngày chuyển vào `ui-design.md` · VIBE · FE [2026-12-10, #62: v2.8 đã áp tại chỗ, bản mẫu vẫn giữ — chờ dev «chốt UI»]
- [x] (review 2026-12-08, ngoài phạm vi lượt áp mẫu) Hộp «Huỷ và ghi lại» (`folio/replace`) vẫn chỉ báo lỗi số lượng món ở khối chung, chưa đỏ đúng ô như hộp Thêm dịch vụ · VIBE · FE — **đóng: tính năng đã bỏ 2026-12-11 (decisions #68)**
- [ ] (2026-12-08) Sau «Lưu & đóng» → câu xác nhận → «Quay lại», tiêu điểm rơi ra `body` (chân hộp của lõi khoá nút đang giữ tiêu điểm trong lúc hỏi) · LÕI (chưa mở phiếu — chờ dev) · FE
- [ ] (review 2026-12-08, #56) Đơn tự chuyển ghi: thu vào Folio phòng, mất phản hồi, mở lại khi màn ĐÃ hiện «Đã cân» thì đích thành sổ quỹ chung, mã yêu cầu mới, không có cảnh báo «đã ghi» nếu thu lại. Đề xuất: mở hộp mà còn lần gửi chưa rõ kết quả (cùng loại, cùng đơn) thì nhắc «kiểm sổ trước khi thu lại» (cần `RequestIntent` ở `features/shared` cho biết còn lần chờ) · VIBE · FE
- [ ] (review 2026-12-08, có từ trước) Đang xem trang lớn hơn giới hạn trang của khách sạn: nút «Hoàn tiền» xét số dư trang đang xem, còn hộp ghi Trang 1 (dải «Ghi vào» có hiện) · VIBE · FE
- [ ] (soát độc lập danh sách v2.7, 2026-12-09) Lọc «Phòng» khớp cả phòng huỷ / không đến (như Đặt phòng R-06-01-5) trong khi ô Phòng chỉ liệt kê phòng còn hiệu lực — dev quyết có giới hạn riêng cho màn Folio không · VIBE · BE
- [ ] (soát độc lập danh sách v2.7, 2026-12-09) Mã phòng trong ô Phòng xếp theo chữ nên «10» đứng trước «9» — đổi sang so sánh tự nhiên nếu dev muốn · VIBE · BE
- [ ] (soát độc lập danh sách v2.7, 2026-12-09) GetOrderSummaries quét giao dịch lần thứ ba mỗi trang (nạp cả thực thể phòng-đơn / đơn chỉ để lấy Id) — chiếu cột cần dùng, đo trên dữ liệu thật · FIX · BE
- [ ] (soát độc lập danh sách v2.7, 2026-12-09) checkKeyword của Folio lặp keywordState (reservation.list.util); hai điều «gửi inHouseFirst» / «bật showSearchRejection» chỉ canh bằng regex — tách hàm dựng tham số để test hành vi · VIBE · FE
- [ ] (soát độc lập, 2026-12-09) Vai Thu ngân CHƯA có trong CSDL dev (chỉ Quản trị viên giữ Reservation/Index + Folio/Index) — khi tạo vai phải cấp CẢ HAI (danh sách Folio đọc Reservation/SearchPaged); script đăng ký không cấp quyền cho vai · GHI CHÚ
- [ ] (2026-12-10, #62) ĐỀ XUẤT phiếu lõi, CHƯA mở, chờ dev: lớp `.g-col-3`; `g-button` có icon cuối / mũi tên menu; `.icon-sm` bị `.mat-icon` đè (hộp 24 × 24, giả thuyết chưa thử). Có rồi thì bỏ `.fo-pc__span-3`, `.fo-menuic`, `.fo-t2ic` · LÕI · FE
- [ ] (2026-12-10, #62) Nhánh ba cột của `post-service/folio-post-body` (mở không kèm loại) không còn lối vào; dọn hoặc giữ — dev quyết khi «chốt UI» · VIBE · FE
- [ ] (2026-12-10, từ Reservation #130) `FE/scripts/tests/folio-money-path.test.mjs` còn ghi «Count trả năm lối tắt»; `GET Reservation/Count` nay trả SÁU (thêm «Chưa xếp hôm nay» = 6). Test vẫn xanh (màn chọn đơn lọc theo id) — chỉ sửa câu mô tả khi tiện · SỔ.
- [ ] (2026-12-11, decisions #68) Quyền `Folio/ReplaceTransaction` còn trong SSO (script `sso-099`) nhưng không endpoint nào dùng — muốn gỡ khỏi màn phân quyền thì viết script SSO riêng.
- [x] Tính tiền phòng TOÀN khách sạn không còn lối vào từ giao diện (dev 2026-12-11, decisions #73) mà Đóng ngày vẫn chặn `THIEU_TIEN_PHONG` (F-11-02 R-11-02-23): phải mở từng đơn để tính. Cần thì làm lối vào ở màn Đóng ngày — chờ dev quyết · VIBE · FE (#MOD-11) — **đóng 2026-12-11: đã có lối vào ở màn Đóng ngày (decisions #75)**
- [ ] (decisions #82 g) NA-18: dòng chi tiết (`TransactionItem`) mang `HotelId` khách sạn khác không đọc được qua repository có phạm vi khách sạn — chỉ bắt được sản phẩm lạ; cần đọc chéo khách sạn nếu muốn đủ R-08-09-54 · VIBE · BE

## Chạy thử full luồng ghi thật 2026-12-24 (CSDL dev KS01, gọi API thật qua phiên trình duyệt)

- [x] `PostRoomCharge` gửi lặp cùng `requestId` (ERR-DUP) trả `countProcessed: 2` nhưng `total: 0`: nhánh trùng của `RunBatchAsync` gọi `BuildBatchResult(..., outcomes: [])` mà `Total` chỉ cộng dòng có `TransactionId`. **Đã sửa 2026-12-25:** `Total` cộng Thành tiền của mọi dòng Đã xử lý (khớp `CountProcessed`) — áp cho cả M7 ghi dịch vụ theo phòng; lượt Thử lại nay cũng tính dòng đã ghi ở lượt trước. `transactionId` / `message` vắng ở bản phát lại là đúng thiết kế (decisions #41, bảng lô không lưu), không sửa. Test canh: `FolioRoomChargeTests` (gửi lặp, Thử lại + bấm lại), `FolioServiceByRoomTests` (gửi lặp). Kiểm trên API thật 2026-12-25 (KS01): gửi lặp 3 lô của 22–23/12 ⇒ ERR-DUP, `total` 3.580.000 / 2.800.000 / 0 (lô toàn TRUNG) khớp lần chạy gốc, CSDL không thêm dòng · FIX · BE
