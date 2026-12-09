# prep-prompt — NightAudit ĐỢT 2 (dev chốt 2026-12-01, A-114) — BỔ SUNG cho `prep-prompt.md` (đợt 1, F-11-01)

> Đợt 1 ĐÃ xong (Ngày hệ thống F-11-01). Đợt 2 MỞ RỘNG module `NightAudit` (cùng controller, spec, FE `features/main/night-audit`). Nguồn chuẩn: `F-11-02`, `F-11-03`, `F-11-04` (đã `[dev duyệt 2026-11-21]`).

```
Module: NightAudit   (spec = thư mục = controller = NightAudit; route api/main/NightAudit) — MỞ RỘNG
Bảng: TimeSystem, NightAuditAvailability → ĐÃ CÓ (dùng lại). NightAuditLog → CHƯA CÓ ⇒ TỰ TẠO model + EF + repository + DbSet + DI (theo sql-table/NightAuditLog.sql; IHotelScoped). CommandRequest đọc-ghi. Hotel, Room, RoomBlock, RoomType, Zone chỉ đọc.

── MÀN HÌNH ── (mục Giao diện đã duyệt) F-11-02 Đóng ngày (xem trước kết quả bộ kiểm NA / GATE-05, nhập lý do cho vướng Cảnh báo cần lý do, xác nhận) · F-11-03 Mở lại ngày (lý do bắt buộc) · F-11-04 Nhật ký đóng ngày (danh sách + xem một lần đóng).

DEV CHỐT (A-114)
1. ĐỢT 2 = F-11-02, F-11-03, F-11-04. KHÔNG làm F-11-05 (sửa ngày hệ thống), F-11-06 (rà soát dữ liệu) — đợt 3. Prompt 24 giữ `chua-sinh`.
2. Bộ kiểm toàn vẹn (NA, GATE-05) và cổng mở lại (GATE-06): dựng CƠ CHẾ ĐĂNG KÝ (interface để module khác đăng ký kiểm, ví dụ `INightAuditCheck` — đọc F-11-02 «Luồng chính» + R-…), rồi CHỈ cài các kiểm thuộc module ĐÃ CÓ mà đặc tả gán (Shift #26: ca chưa đóng; Folio #31: số dư / tiền phòng thiếu theo GATE-05 / NA đã nêu ở F-08-09; Reservation #28: phòng-đơn quá hạn Check-out / NoShow nếu đặc tả gán). Kiểm của module chưa sinh (hoá đơn #34, Housekeeping #30, Stock #38, NA-34 niêm phong…): để chỗ cắm, ghi backlog, KHÔNG giả lập «đạt».
   Cài kiểm của Folio / Shift / Reservation: đặt trong module CHỦ của dữ liệu (đăng ký vào cơ chế của NightAudit) — nếu chuỗi #28 (song song) đang giữ khoá tệp Reservation thì chờ khoá; KHÔNG sửa logic nghiệp vụ của module đó ngoài lớp kiểm mới.
3. Bản lưu tạm kết quả xem trước giữ 60 phút (R-11-02-7): dùng bộ nhớ đệm có sẵn của lõi (tìm bằng `code-find.mjs`, ví dụ `IDistributedCache` / cache service của lõi); không tự dựng.
4. Mở lại ngày: CF-30 mặc định 0 giờ (D93) ⇒ mặc định không mở lại được; màn báo «Không cho mở lại» và nêu cách bật. OQ-M11-002: `Date` của dòng Reopen = ngày được mở lại. OQ-M11-006: giữ `UserId` ở NightAuditLog. OQ-M11-018: không thêm cột, tính từ `CheckSummary`.
5. Đóng ngày (TX-08): khoá độc quyền TimeSystem, chạy bộ kiểm trong giao dịch, ghi NightAuditLog + nhật ký lõi cùng giao dịch, phát EV-10 / EV-11 qua `IEventPublisher` (đồng bộ, đã có; bên nhận #26 F-10-07 làm sau). RequestId / CommandRequest (lessons #22). Ngày mới cho mọi bảng đọc `TimeSystem` (Folio, Shift, Reservation dùng `ExpectedDate` ⇒ ERR-DAY khi lệch) — có test.
6. Quyền: theo tệp luồng §3 (K22…K25 phần đợt 2) tên `NightAudit/<Action>`; script `2026-12-01_sso-102_night-audit-dot-2.sql` (chỉ đăng ký hành động mới, KHÔNG cấp quyền).
7. Test hành vi + đột biến: đóng ngày bị chặn khi còn vướng Chặn, Cảnh báo thiếu lý do, đúng một ngày tiến, chạy lặp (RequestId), xem trước hết hạn, mở lại trong / ngoài CF-30, mở lại khi ngày mới đã có dữ liệu (GATE-06), IDOR khách sạn khác, nhật ký đúng.
8. Một lượt `pt-dev` (`spec,be,fe`) nếu ≤ 15 endpoint, nếu không thì hai lượt; một review. Chạy SONG SONG với #27 và #28 đợt 2; owner `NightAudit`; tệp nối chung giữ khoá `--file`.
9. Không thêm màn / tính năng nào khác.
```
- Mẫu: NightAudit đợt 1, Shift (#26), Folio (`IFolioCheckoutGate` là mẫu một cổng kiểm trong tiến trình).
