# Backlog — Shift

Việc còn mở và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec). Số `#nn` ở cột quyết định xem [decisions.md](decisions.md).

Đợt UI/UX đã đóng 2026-12-13. Không mục nào dưới đây chặn việc dùng màn.

## Chờ dev chốt (đang chạy theo mặc định)

- [ ] decisions #11: thêm hai cột `ShiftId` / `CountedCash` vào `CommandRequest` bằng migration, hay giữ trong `ResultJson` (mặc định: giữ) · LÕI · SQL
- [ ] decisions #16: vị trí menu «Thu ngân» theo sso-096 · SPEC
- [ ] decisions #25: NA-12 có cần đọc chéo khách sạn để nêu chủ ca khách sạn khác không (mặc định: không) · SPEC · BE
- [ ] decisions #26: màn «Nhật ký mốc đóng ngày» (M10-F07-VIEW, quyền `ShiftDayCut/Index`, R-10-07-9 / 10) — chưa làm; làm thì cần script sso-113 · SPEC · BE+FE
- [ ] decisions #27: mốc mới nhất là Reopen thì GATE-06 giữ Chặn hay hạ Cảnh báo (mặc định: Chặn) · SPEC · BE
- [ ] decisions #34: ca chưa đóng có đứng đầu cả khi người dùng sắp theo cột không · SPEC · BE
- [ ] Báo cáo bàn giao vẫn giấu số tiền mặt với chủ ca của ca chưa đóng (A-108 `NumbersHidden`) trong khi phiếu đóng ca đã cho xem — có bỏ giấu không · NGHIỆP VỤ
- [ ] `ViewDifference` của chủ ca và CF-20 «số lần đếm lại tối đa» không còn màn nào dùng (#39; ô tham số đã ẩn) — bỏ hẳn endpoint / cột hay giữ · BE
- [ ] Cảnh báo NA-13 «ghi sau lần đếm đầu» chỉ còn xảy ra sau khi yêu cầu đóng ca bị từ chối / rút (#39) — nếu cần giữ chốt này thì ghi dấu đếm lúc mở phiếu · NGHIỆP VỤ
- [ ] Chưa có loại «Thu khác» (tiền mặt vào két không gắn đơn); chỉ có Nộp két và Chi · SPEC · BE+FE
- [ ] «Bộ lọc nâng cao» không có ở danh sách trong hộp: lõi `BaseMainModuleComponent.initAdvancedSearch` bỏ qua khi có `MatDialogRef` (#53). Cột đã lọc được Loại đóng / Người dùng (#54); «Người duyệt» chưa có ô lọc (#33) — có đề nghị lõi bật không · XIN CHỐT · lõi

## Chưa bấm thử trên màn thật (dữ liệu dev chưa đủ)

- [ ] Hộp Đóng ca · Sửa tiền đầu ca · Đóng cưỡng bức (cả trong hộp báo cáo) · Yêu cầu đóng ca có dữ liệu · hộp «Chi tiết» tiền mặt · VIBE · FE
- [ ] Liên kết sâu `?shiftId=` từ Đóng ngày · hộp con chồng hộp · nút Back · đổi khách sạn khi hộp đang mở · VIBE · FE
- [ ] Ô lọc hộp «Chi tiết»: «không phân biệt hoa thường và dấu» trên SQL Server thật (test chỉ canh câu lệnh mang COLLATE; SQLite không kiểm được) · VIBE · BE
- [ ] Khoá TX-14 trên SQL Server thật · VIBE · BE

## Kỹ thuật

- [ ] #31 Folio thay `TransactionCashReader` (ghi `Transaction.ShiftId`) · VIBE · BE
- [ ] SaveSetting không có token đồng thời ngoài so `ExpectedUpdatedDate` (hai lệnh cùng lúc dựa vào chỉ mục duy nhất `UX_ShiftSetting_HotelId` ⇒ ERR-STATE) — chấp nhận ở đợt 1 (review #8) · SPEC · BE
- [ ] Nhật ký lần lưu ĐẦU của ShiftSetting chỉ liệt kê trường lệch mặc định (R-10-06-20) — giữ (review #9) · SPEC
- [ ] HasPrecision cho các cột decimal(15,2) của Shift / ShiftCloseRequest / ShiftSetting… (hiện dùng `[Precision]` trên entity — review #15) · FIX · BE
- [ ] F-10-07 GATE-09 / GATE-07 (R-10-07-17…23) do Folio (#31) tự tìm ca; VW-11 (R-10-07-35 / 36) chưa có người đọc · SPEC · BE
- [ ] OQ-M10-043 script nạp `ShiftDayCut` từ `NightAuditLog` cũ — chưa viết; A-126 chọn Cảnh báo thay thế · SQL
- [ ] Ô khoảng ngày «Giờ mở» vẫn bật khi chip là Đang mở / Chờ duyệt (máy chủ bỏ qua với ca chưa đóng; có dòng chú) · VIBE · FE
- [ ] Test wiring Ca chủ yếu dò chuỗi, cân nhắc test hành vi (#58) · VIBE · FE

## Liên module · lõi · vận hành

- [ ] (báo điều phối) MOD-11 `NightAuditService.Preview.cs` đặt `CanReopen = TotalIssues == 0` ⇒ vướng CẢNH BÁO `CA_CHUA_NHAN_SU_KIEN` (A-126) vẫn khoá nút Mở lại ngày ở xem trước; lệnh thật chỉ chặn theo `HasBlock`. Kiểm lại vì module Đóng ngày đã sửa nhiều từ lúc ghi · FIX · BE (NightAudit)
- [ ] `FixLink` `/main/folio?transactionId=`: màn Folio chưa đọc tham số (phần Ca `?shiftId=` đã xong) · VIBE · FE (Folio)
- [ ] `EventId` thật + thử lại / hộp nhận khi lõi có outbox (A-55): thay mã tất định `EV-10|EV-11:{HotelId}:{NightAuditLogId}` (#23). **Xử lý vận hành tới khi có outbox** — khi bên nhận ghi mốc THẤT BẠI (log Error «Ca nhận mốc đóng ngày: sự kiện {EventId} lỗi khi ghi ShiftDayCut», hoặc `EVENT_ENVELOPE_INVALID` / `HOTEL_MISMATCH`): (1) lấy `EventId` trong log ⇒ suy ra loại (EV-10 = Close 0, EV-11 = Reopen 1), `HotelId`, `NightAuditLogId`; (2) đọc dòng `NightAuditLog` cùng Id để có `Date` (= `BusinessDate`), `CreatedDate` (= `CutAt`), `UserId` (= `CutByUserId`); (3) chèn BÙ đúng MỘT dòng `ShiftDayCut` (`EventId` y hệt log, `CreatedDate` = giờ chèn) bằng script có `@DryRun` do điều phối chạy — hai chỉ mục duy nhất chặn chèn trùng nên chạy lại an toàn; (4) chưa chèn bù thì báo cáo bàn giao thiếu mốc đó, và Mở lại ngày có thể nhận `CA_CHUA_NHAN_SU_KIEN` (Cảnh báo khi khách sạn chưa có mốc nào — A-126; Chặn khi mốc mới nhất là Reopen — #27) · LÕI + VẬN HÀNH · BE / SQL
- [ ] [LÕI] Catalog `screenKinds` chưa có loại cho TRANG thao tác nhiều khối: `screens.yaml` ShiftMine khai tạm `settings-page` · spec
- [ ] [LÕI] `ct-field type="money"` khi lỗi: biểu tượng lỗi vẽ đè lên hậu tố «đ» (mọi ô tiền) — cần phiếu lõi · FE

## Đã đóng

- F-10-07 đợt 2 (A-126): bên nhận EV-10 / EV-11, NA-11…14, GATE-06 — 2026-12-01.
- #27 nối Nộp két / Chi vào `ShiftCashMovement` và bảng khoản; thiết kế lại màn theo bản mẫu (#32), bản mẫu đã xoá — 2026-12-11.
- `FixLink` phần Ca (`?shiftId=`); nút dòng dùng `show` thay `visible`; số két rút khỏi `GetCurrent` (#39) — 2026-12-11.
- Trang «Ca làm việc» bỏ tab, «Tra cứu ca» / «Yêu cầu đóng ca» thành hộp, lọc cột + chip trạng thái, soát độc lập và sửa (#50…#58); bỏ khoá `shift.lines.reservation` — 2026-12-13.
