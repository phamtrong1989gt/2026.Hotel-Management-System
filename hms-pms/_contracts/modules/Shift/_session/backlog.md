# Backlog — Shift

Việc còn mở và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec). Số `#nn` ở cột quyết định xem [decisions.md](decisions.md).

Đợt UI/UX đã đóng 2026-12-13. Không mục nào dưới đây chặn việc dùng màn.

`[→]` = việc theo dõi ở nơi khác: sổ của module chủ, hoặc nhóm đề nghị lõi ở [de-nghi-loi.md](../../../_plan/de-nghi-loi.md).

## Ý để sau (chưa hỏi chốt, đang chạy như hiện tại)
- [ ] (dev 2026-12-24 chốt review UX, chưa làm) «Trễ 1 ngày» ở trang Ngày hệ thống vẫn tông cam như «trễ nhiều ngày» — đổi màu cần dev chốt · FE · Shift/NightAudit
- [ ] (dev 2026-12-24 chốt review UX, chưa làm) «Ca của tôi» vừa đóng xong: ba số (kỳ vọng · đếm · chênh lệch) chưa thẳng hàng với nhau — cần số đo / bản mẫu · FE
- [ ] (dev 2026-12-24 chốt review UX, chưa làm) ScreenSnapshot cho trang «Ca của tôi» (hiện ngay từ cache rồi cập nhật) — chưa có khoá cache theo tài khoản + khách sạn · FE
- [ ] (dev 2026-12-24 chốt review UX, hỏi lại) Cột «Mã ca» (Tra cứu ca, Yêu cầu đóng ca), dòng «Mã ca» ở báo cáo và «Mã GD» ở bảng khoản vẫn còn vì liên kết sâu ?shiftId= lọc theo mã — nếu muốn bỏ hẳn thì đổi liên kết sang lọc theo chủ ca + ngày · FE

- [ ] Báo cáo bàn giao vẫn giấu số tiền mặt với chủ ca của ca chưa đóng (A-108 `NumbersHidden`) trong khi phiếu đóng ca đã cho xem — có bỏ giấu không · NGHIỆP VỤ
- [ ] `ViewDifference` của chủ ca và CF-20 «số lần đếm lại tối đa» không còn màn nào dùng (#39; ô tham số đã ẩn) — bỏ hẳn endpoint / cột hay giữ · BE
- [ ] Cảnh báo NA-13 «ghi sau lần đếm đầu» chỉ còn xảy ra sau khi yêu cầu đóng ca bị từ chối / rút (#39) — nếu cần giữ chốt này thì ghi dấu đếm lúc mở phiếu · NGHIỆP VỤ
- [ ] Chưa có loại «Thu khác» (tiền mặt vào két không gắn đơn); chỉ có Nộp két và Chi · SPEC · BE+FE
- [→] «Bộ lọc nâng cao» không có ở danh sách trong hộp: lõi `BaseMainModuleComponent.initAdvancedSearch` bỏ qua khi có `MatDialogRef` (#53). Cột đã lọc được Loại đóng / Người… ⟶ chờ lõi: nhóm 15 ở `_contracts/_plan/de-nghi-loi.md`.

## Chưa bấm thử trên màn thật (dữ liệu dev chưa đủ)

- [ ] Sửa tiền đầu ca · Đóng cưỡng bức (cả trong hộp báo cáo) · Yêu cầu đóng ca có dữ liệu · hộp «Chi tiết» tiền mặt · VIBE · FE
- [x] Hộp Đóng ca + Mở ca: bấm thật trên dev 2026-12-16 (đóng ca #4 khớp 6.770.000, mở lại ca #5 cùng tiền đầu ca; hai lệnh HTTP 200, soát CSDL đúng). Chưa thử nhánh có chênh lệch / chờ duyệt.
- [x] Câu `shift.sharedFrom` (khối Mở ca) lẫn chữ tiếng Anh: «ca Closed gần nhất» → «ca đã đóng gần nhất» — sửa 2026-12-16.
- [ ] Liên kết sâu `?shiftId=` từ Đóng ngày · hộp con chồng hộp · nút Back · đổi khách sạn khi hộp đang mở · VIBE · FE
- [ ] Ô lọc hộp «Chi tiết»: «không phân biệt hoa thường và dấu» trên SQL Server thật (test chỉ canh câu lệnh mang COLLATE; SQLite không kiểm được) · VIBE · BE
- [ ] Khoá TX-14 trên SQL Server thật. Khoá ngày hệ thống ĐÃ thử trên SQL Server thật (2026-12-27, A-238: `Tests/App.Tests.PMS/SqlServer/`; `scripts/e2e/race.mjs`: hai máy cùng mở ca chỉ được một ca). CÒN: khoá dòng ca (hai người cùng đóng một ca, đóng ca lúc đang thu tiền) · VIBE · BE

## Kỹ thuật

- [x] #31 Folio thay `TransactionCashReader` (ghi `Transaction.ShiftId`) · VIBE · BE ⟶ ĐÓNG 2026-12-27 (A-238): `TransactionCashReader` đọc `Transaction.ShiftId` thật.
- [ ] SaveSetting không có token đồng thời ngoài so `ExpectedUpdatedDate` (hai lệnh cùng lúc dựa vào chỉ mục duy nhất `UX_ShiftSetting_HotelId` ⇒ ERR-STATE) — chấp nhận ở đợt 1 (review #8) · SPEC · BE
- [ ] Nhật ký lần lưu ĐẦU của ShiftSetting chỉ liệt kê trường lệch mặc định (R-10-06-20) — giữ (review #9) · SPEC
- [ ] HasPrecision cho các cột decimal(15,2) của Shift / ShiftCloseRequest / ShiftSetting… (hiện dùng `[Precision]` trên entity — review #15) · FIX · BE
- [ ] F-10-07 GATE-09 / GATE-07 (R-10-07-17…23) do Folio (#31) tự tìm ca; VW-11 (R-10-07-35 / 36) chưa có người đọc · SPEC · BE
- [ ] OQ-M10-043 script nạp `ShiftDayCut` từ `NightAuditLog` cũ — chưa viết; A-126 chọn Cảnh báo thay thế · SQL
- [ ] Ô khoảng ngày «Giờ mở» vẫn bật khi chip là Đang mở / Chờ duyệt (máy chủ bỏ qua với ca chưa đóng; có dòng chú) · VIBE · FE
- [ ] Test wiring Ca chủ yếu dò chuỗi, cân nhắc test hành vi (#58) · VIBE · FE

## Liên module · lõi · vận hành

- [x] (báo điều phối) MOD-11 `NightAuditService.Preview.cs` đặt `CanReopen = TotalIssues == 0` ⇒ vướng CẢNH BÁO `CA_CHUA_NHAN_SU_KIEN` (A-126) vẫn khoá nút Mở lại ngày ở xem trước; lệnh thật chỉ chặn theo `HasBlock`. Kiểm lại vì module Đóng ngày đã sửa nhiều từ lúc ghi · FIX · BE (NightAudit) ⟶ ĐÓNG 2026-12-27 (A-238): `NightAuditService.Preview.cs:151` nay là `!run.HasBlock && !mismatch`: cảnh báo không còn khoá nút.
- [ ] `FixLink` `/main/folio?transactionId=`: màn Folio chưa đọc tham số (phần Ca `?shiftId=` đã xong) · VIBE · FE (Folio)
- [→] `EventId` thật + thử lại / hộp nhận khi lõi có outbox (A-55): thay mã tất định `EV-10|EV-11:{HotelId}:{NightAuditLogId}` (#23). **Xử lý vận hành tới khi có outbox** — khi bên nhận ghi mốc THẤT BẠI (log Error «Ca nhận mốc đóng ngày: sự kiện {EventId} lỗi khi ghi ShiftDayCut», hoặc `EVENT_ENVELOPE_INVALID` / `HOTEL_MISMATCH`): (1) lấy `EventId` trong log ⇒ suy ra loại (EV-10 = Close 0, EV-11 = Reopen 1), `HotelId`, `NightAuditLogId`; (2) đọc dòng `NightAuditLog` cùng Id để có `Date` (= `BusinessDate`), `CreatedDate` (= `CutAt`), `UserId` (= `CutByUserId`); (3) chèn BÙ đúng MỘT dòng `ShiftDayCut` (`EventId` y hệt log, `CreatedDate` = giờ chèn) bằng script có `@DryRun` do điều phối chạy — hai chỉ mục duy nhất chặn chèn trùng nên chạy lại an toàn; (4) chưa chèn bù thì báo cáo bàn giao thiếu mốc đó, và Mở lại ngày có thể nhận `CA_CHUA_NHAN_SU_KIEN` (Cảnh báo khi khách sạn chưa có mốc nào — A-126; Chặn khi mốc mới nhất là Reopen — #27) · LÕI + VẬN HÀNH · BE / SQL ⟶ chờ lõi: nhóm 1 ở `_contracts/_plan/de-nghi-loi.md` (cách xử lý vận hành ở trên vẫn dùng tới lúc đó).
- [→] [LÕI] Catalog `screenKinds` chưa có loại cho TRANG thao tác nhiều khối: `screens.yaml` ShiftMine khai tạm `settings-page` · spec ⟶ chờ lõi: nhóm 12 ở `_contracts/_plan/de-nghi-loi.md`.
- [→] [LÕI] `ct-field type="money"` khi lỗi: biểu tượng lỗi vẽ đè lên hậu tố «đ» (mọi ô tiền) — cần phiếu lõi · FE ⟶ chờ lõi: nhóm 8 ở `_contracts/_plan/de-nghi-loi.md`.
- [ ] (2026-12-24, A-226 «Đầu trang dùng chung») Bản in «Báo cáo bàn giao ca» in thẳng KHÔNG qua vị trí in nên CHƯA nhận «Đầu trang dùng chung» của lõi (đầu trang đã đủ trường, đã đúng khách sạn đang chọn): khai mẫu `ban-giao-ca` (A4 dọc, `Editable`, dữ liệu mẫu dựng bằng chính `PmsReportDocuments.Shift`) + vị trí in (vd `ban-giao-ca`, module «Ca») ở `PmsReportPrintSlots` rồi đổi `ShiftController.ReportPdf` sang `printer.RenderAsync(slotCode, …)` · VIBE · BE (cần dev chốt tên mẫu / vị trí; bản riêng khách sạn sẽ có khi khai)

## Đã đóng

- decisions #11, #16, #25, #26, #27, #34: dev chốt giữ theo cách đang chạy (2026-12-13). #26 = không làm màn «Nhật ký mốc đóng ngày» (nếu sau này làm thì cần script sso-113).
- F-10-07 đợt 2 (A-126): bên nhận EV-10 / EV-11, NA-11…14, GATE-06 — 2026-12-01.
- #27 nối Nộp két / Chi vào `ShiftCashMovement` và bảng khoản; thiết kế lại màn theo bản mẫu (#32), bản mẫu đã xoá — 2026-12-11.
- `FixLink` phần Ca (`?shiftId=`); nút dòng dùng `show` thay `visible`; số két rút khỏi `GetCurrent` (#39) — 2026-12-11.
- Trang «Ca làm việc» bỏ tab, «Tra cứu ca» / «Yêu cầu đóng ca» thành hộp, lọc cột + chip trạng thái, soát độc lập và sửa (#50…#58); bỏ khoá `shift.lines.reservation` — 2026-12-13.
- (2026-12-17) Dashboard (OperationsReport, lệnh GetOverview) đọc IShiftService.Count (chip Open) + CountCloseRequestsAsync (chip Pending) của module này, chỉ đọc; đổi ý nghĩa / chữ ký thì chạy lại test OperationsReportOverview*.
