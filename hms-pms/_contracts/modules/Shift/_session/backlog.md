# Backlog — Shift

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

- [x] F-10-07 đợt 2 (A-126, 2026-12-01): bên nhận EV-10 / EV-11 → ShiftDayCut · NA-11…14 + GATE-06 · báo cáo bàn giao «Không rõ» · SPEC · BE+FE
- [ ] #27 (F-10-08) nối khoản Nộp két / Chi tiền mặt vào `ShiftCashMovement` và bảng khoản ở màn Đóng ca · VIBE · BE+FE
- [ ] #31 Folio thay `TransactionCashReader` (ghi `Transaction.ShiftId`) · VIBE · BE
- [ ] Migration thêm `ShiftId` / `CountedCash` vào `CommandRequest` (R-10-02-35) hoặc xác nhận lưu trong ResultJson · LÕI · BE
- [ ] SaveSetting KHÔNG có token đồng thời ngoài so ExpectedUpdatedDate (hai lệnh cùng lúc dựa vào chỉ mục duy nhất UX_ShiftSetting_HotelId ⇒ ERR-STATE) — chấp nhận ở đợt 1 (review #8) · SPEC · BE
- [ ] Nhật ký lần lưu ĐẦU của ShiftSetting chỉ liệt kê trường lệch mặc định (R-10-06-20) — giữ (review #9) · SPEC
- [ ] Hai cột phụ CommandRequest (ShiftId, CountedCash) chờ migration; hiện lưu trong ResultJson (review #6, A-108 điểm 5) · LÕI · SQL
- [ ] HasPrecision cho các cột decimal(15,2) của Shift / ShiftCloseRequest / ShiftSetting… (hiện dùng [Precision] trên entity — review #15) · FIX · BE
- [ ] F-10-07 màn «Nhật ký mốc đóng ngày» (M10-F07-VIEW, quyền đề xuất `ShiftDayCut/Index`, R-10-07-9 / 10) — chưa làm (decisions #26); làm thì cần script sso-113 · SPEC · BE+FE
- [ ] F-10-07 GATE-09 / GATE-07 (R-10-07-17…23) do Folio (#31) tự tìm ca; VW-11 (R-10-07-35 / 36) chưa có người đọc — chưa làm · SPEC · BE
- [ ] `EventId` thật + thử lại / hộp nhận khi lõi có outbox (A-55): thay mã tất định `EV-10|EV-11:{HotelId}:{NightAuditLogId}` (decisions #23). **Xử lý vận hành tới khi có outbox** — khi bên nhận ghi mốc THẤT BẠI (log Error «Ca nhận mốc đóng ngày: sự kiện {EventId} lỗi khi ghi ShiftDayCut», hoặc `EVENT_ENVELOPE_INVALID` / `HOTEL_MISMATCH`): (1) lấy `EventId` trong log ⇒ suy ra loại (EV-10 = Close 0, EV-11 = Reopen 1), `HotelId`, `NightAuditLogId`; (2) đọc dòng `NightAuditLog` cùng Id để có `Date` (= `BusinessDate`), `CreatedDate` (= `CutAt`), `UserId` (= `CutByUserId`); (3) chèn BÙ đúng MỘT dòng `ShiftDayCut` (`EventId` y hệt log, `CreatedDate` = giờ chèn) bằng script có `@DryRun` do điều phối chạy — hai chỉ mục duy nhất chặn chèn trùng nên chạy lại an toàn; (4) chưa chèn bù thì báo cáo bàn giao thiếu mốc đó, và Mở lại ngày có thể nhận `CA_CHUA_NHAN_SU_KIEN` (Cảnh báo khi khách sạn chưa có mốc nào — A-126; Chặn khi mốc mới nhất là Reopen — decisions #27) · LÕI + VẬN HÀNH · BE / SQL
- [ ] `FixLink` của NA-08 / 11…14 / GATE-06 (`/main/shift?shiftId=`, `/main/folio?transactionId=`) — màn Ca / Folio CHƯA đọc tham số truy vấn để mở đúng ca / giao dịch · VIBE · FE
- [ ] (liên module, báo điều phối) MOD-11 `NightAuditService.Preview.cs` đặt `CanReopen = TotalIssues == 0` ⇒ vướng CẢNH BÁO `CA_CHUA_NHAN_SU_KIEN` (A-126) vẫn khoá nút Mở lại ngày ở xem trước; lệnh thật chỉ chặn theo `HasBlock` · FIX · BE (NightAudit)
- [ ] OQ-M10-043 script nạp `ShiftDayCut` từ `NightAuditLog` cũ (mặc định của đặc tả) — chưa viết; A-126 chọn Cảnh báo thay thế · SQL
