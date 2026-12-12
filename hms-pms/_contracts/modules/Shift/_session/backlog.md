# Backlog — Shift

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

- [x] F-10-07 đợt 2 (A-126, 2026-12-01): bên nhận EV-10 / EV-11 → ShiftDayCut · NA-11…14 + GATE-06 · báo cáo bàn giao «Không rõ» · SPEC · BE+FE
- [x] #27 (F-10-08) nối khoản Nộp két / Chi tiền mặt vào `ShiftCashMovement` và bảng khoản ở màn Đóng ca · VIBE · BE+FE — khối «Trong ca» ở «Ca của tôi» 2026-12-11.
- [ ] #31 Folio thay `TransactionCashReader` (ghi `Transaction.ShiftId`) · VIBE · BE
- [ ] Migration thêm `ShiftId` / `CountedCash` vào `CommandRequest` (R-10-02-35) hoặc xác nhận lưu trong ResultJson · LÕI · BE
- [ ] SaveSetting KHÔNG có token đồng thời ngoài so ExpectedUpdatedDate (hai lệnh cùng lúc dựa vào chỉ mục duy nhất UX_ShiftSetting_HotelId ⇒ ERR-STATE) — chấp nhận ở đợt 1 (review #8) · SPEC · BE
- [ ] Nhật ký lần lưu ĐẦU của ShiftSetting chỉ liệt kê trường lệch mặc định (R-10-06-20) — giữ (review #9) · SPEC
- [ ] Hai cột phụ CommandRequest (ShiftId, CountedCash) chờ migration; hiện lưu trong ResultJson (review #6, A-108 điểm 5) · LÕI · SQL
- [ ] HasPrecision cho các cột decimal(15,2) của Shift / ShiftCloseRequest / ShiftSetting… (hiện dùng [Precision] trên entity — review #15) · FIX · BE
- [ ] F-10-07 màn «Nhật ký mốc đóng ngày» (M10-F07-VIEW, quyền đề xuất `ShiftDayCut/Index`, R-10-07-9 / 10) — chưa làm (decisions #26); làm thì cần script sso-113 · SPEC · BE+FE
- [ ] F-10-07 GATE-09 / GATE-07 (R-10-07-17…23) do Folio (#31) tự tìm ca; VW-11 (R-10-07-35 / 36) chưa có người đọc — chưa làm · SPEC · BE
- [ ] `EventId` thật + thử lại / hộp nhận khi lõi có outbox (A-55): thay mã tất định `EV-10|EV-11:{HotelId}:{NightAuditLogId}` (decisions #23). **Xử lý vận hành tới khi có outbox** — khi bên nhận ghi mốc THẤT BẠI (log Error «Ca nhận mốc đóng ngày: sự kiện {EventId} lỗi khi ghi ShiftDayCut», hoặc `EVENT_ENVELOPE_INVALID` / `HOTEL_MISMATCH`): (1) lấy `EventId` trong log ⇒ suy ra loại (EV-10 = Close 0, EV-11 = Reopen 1), `HotelId`, `NightAuditLogId`; (2) đọc dòng `NightAuditLog` cùng Id để có `Date` (= `BusinessDate`), `CreatedDate` (= `CutAt`), `UserId` (= `CutByUserId`); (3) chèn BÙ đúng MỘT dòng `ShiftDayCut` (`EventId` y hệt log, `CreatedDate` = giờ chèn) bằng script có `@DryRun` do điều phối chạy — hai chỉ mục duy nhất chặn chèn trùng nên chạy lại an toàn; (4) chưa chèn bù thì báo cáo bàn giao thiếu mốc đó, và Mở lại ngày có thể nhận `CA_CHUA_NHAN_SU_KIEN` (Cảnh báo khi khách sạn chưa có mốc nào — A-126; Chặn khi mốc mới nhất là Reopen — decisions #27) · LÕI + VẬN HÀNH · BE / SQL
- [x] `FixLink` của NA-08 / 11…14 / GATE-06 (`/main/shift?shiftId=`, `/main/folio?transactionId=`) — màn Ca / Folio CHƯA đọc tham số truy vấn để mở đúng ca / giao dịch · VIBE · FE — phần Ca XONG 2026-12-11 (`?shiftId=`, `shift/close-requests?shiftId=` → tab); phần Folio (`?transactionId=`) vẫn thuộc module Folio.
- [ ] (liên module, báo điều phối) MOD-11 `NightAuditService.Preview.cs` đặt `CanReopen = TotalIssues == 0` ⇒ vướng CẢNH BÁO `CA_CHUA_NHAN_SU_KIEN` (A-126) vẫn khoá nút Mở lại ngày ở xem trước; lệnh thật chỉ chặn theo `HasBlock` · FIX · BE (NightAudit)
- [ ] OQ-M10-043 script nạp `ShiftDayCut` từ `NightAuditLog` cũ (mặc định của đặc tả) — chưa viết; A-126 chọn Cảnh báo thay thế · SQL
- [ ] **[FE] Hộp Mở ca / Sửa tiền đầu ca / Đóng cưỡng bức / Yêu cầu đóng chưa mở được trên dev** (ca của người dùng dev đang mở, không có ca chờ đóng) — chụp ui-snap `--probe-form` khi có dữ liệu; đợt UI/UX 2026-12-09 mới có test nối dây cho các hộp này (`lot2-dialog-ux.test.mjs`) · VIBE · FE
- [x] Nút «Đóng cưỡng bức» (`shift.component.ts` ~161), «Duyệt», «Từ chối» (`close-request/shift-close-request.component.ts` ~129, 133) hiện ở MỌI dòng: khai `visible:` nhưng `g-row-actions` chỉ đọc `show` (máy chủ vẫn chặn) — thấy 2026-12-11, đã sửa 2026-12-11 (`show` thay `visible`, có kiểm thử canh) · FIX · FE
- [x] Bản mẫu thiết kế lại màn «Ca làm việc» (`features/sample/shift-work`, `ui-design.md`) CHỜ dev chốt; áp vào màn thật theo ui-design §8 — kèm thêm 26 khoá i18n shift đã có sẵn cho bản mẫu · VIBE · FE + BE — dev chốt (decisions #32), áp vào màn thật 2026-12-11, đã xoá bản mẫu.
- [x] Bản mẫu «Ca làm việc» — câu CHỜ dev trả lời trước khi áp (mặc định theo ui-design §6): (a) ca chưa đóng luôn hiện ở «Tất cả ca» [đề xuất: có, cần BE + đặc tả]; (b) báo vượt ngưỡng ngay sau «Xem chênh lệch» [có, theo SRS]; (c) vượt ngưỡng thì nút «Đóng ca» đổi tên «Gửi duyệt» [có]; (d) «Bộ lọc nâng cao» thật + số đếm ở tab «Chờ duyệt» [làm] · SPEC · FE + BE — dev trả lời, xem decisions #32.
- [ ] Chưa có loại «Thu khác» (tiền mặt vào két không gắn đơn); chỉ có Nộp két và Chi. Dev hỏi 2026-12-11 khi tính tiền cuối ca; có thêm hay không do dev quyết · SPEC · BE + FE
- [ ] Chụp `ui-snap` màn thật «Ca làm việc» (ba tab, 1366 và 1920) và dev xem; chưa chạy trên trình duyệt: tab, mở / đóng ca tại chỗ, «Gửi duyệt», chip, «Bộ lọc nâng cao», chuyển hướng route cũ · VIBE · FE
- [ ] «Bộ lọc nâng cao» của «Tất cả ca» chưa mở Loại đóng, Người duyệt, Người dùng (decisions #33): cần dev nói có dùng không · VIBE · BE
- [ ] Catalog `screenKinds` chưa có loại cho TRANG thao tác nhiều khối (không lưới, không cấu hình): `screens.yaml` ShiftMine khai tạm `settings-page` · LÕI · spec
- [ ] Ô khoảng ngày «Giờ mở» vẫn bật khi chip là Đang mở / Chờ duyệt (máy chủ bỏ qua với ca chưa đóng; có dòng chú) — chưa khoá theo chip, chưa tìm kỹ cách làm trong lõi · VIBE · FE
- [ ] [LÕI] `ct-field type="money"` khi lỗi: biểu tượng lỗi trong ô vẽ ĐÈ lên hậu tố «đ» (thấy ở ô «Tiền mặt đếm thực tế», ảnh dev 2026-12-11; gặp ở mọi ô tiền) — cần phiếu lõi, phần mềm không tự vá · CORE · FE
- [x] `GET Shift/GetCurrent` (quyền Index) trả `ExpectedCash` cho cả người không có quyền Đóng · SECURITY · BE — xong 2026-12-11: số két rút khỏi GetCurrent, đọc ở `GetCloseSheet` quyền Close (#39).
- [ ] Báo cáo bàn giao vẫn giấu số tiền mặt với chủ ca của ca chưa đóng (A-108 `NumbersHidden`) trong khi phiếu đóng ca đã cho xem — dev chốt có bỏ giấu không · NGHIỆP VỤ
- [ ] `ViewDifference` của chủ ca và CF-20 «số lần đếm lại tối đa» không còn màn nào dùng (#39; ô tham số đã ẩn) — dev chốt bỏ hẳn endpoint / cột hay giữ · BE
- [ ] Cảnh báo NA-13 «ghi sau lần đếm đầu» chỉ còn xảy ra sau khi yêu cầu đóng ca bị từ chối / rút (#39) — nếu cần giữ chốt này thì ghi dấu đếm lúc mở phiếu · NGHIỆP VỤ
