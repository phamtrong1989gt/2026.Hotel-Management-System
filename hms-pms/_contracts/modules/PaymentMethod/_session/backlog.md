# Backlog — PaymentMethod

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

- [x] Sinh spec / BE / FE bằng chuỗi agent `pt-agent-*` (2026-11-21): spec → BE → gate máy → review BE → sửa BE → FE → review FE → sửa PRD; build Release 0 lỗi / 0 cảnh báo, `App.Tests.PMS` 115/115, FE `ngc --noEmit` 0 lỗi · GEN · BE+FE+spec
- [x] Script đăng ký quyền SSO `PaymentMethod/Index · Detail · Edit · Delete · Export` → `scripts/sql/2026-11-21_sso-063_payment-method.sql`; r84 RA3 xanh · GEN · BE
- [ ] **Dev chạy tay** `sso-063` (đặt `@ConfirmDb`, `@DryRun` 1 → 0), khởi động lại API SSO, cấp quyền cho vai trò ở màn Vai trò (phần mềm `hms`) · VIBE · SQL
- [ ] **Dev tự build FE + xem bằng mắt**: M1 danh sách (hàng chip, cỡ trang 50, cột Mã 190px), M2 form 3 ô (lỗi trùng dưới ô), M3 / M4 / M6 hộp xác nhận đếm-trước, Xuất / Nhập Excel, trạng thái rỗng — FE chưa được mở trong trình duyệt ở bất kỳ bước nào · VIBE · FE
- [ ] Tạo bảng `dbo.Payment` bản theo khách sạn (`HotelId`, `UX_Payment_HotelId_*`; KHÔNG dữ liệu khởi tạo, KHÔNG `SeedLedger` — A-97, thay bản nạp 3 dòng) từ `_architecture/sql-table/Payment.sql` TRƯỚC khi bật Xoá / Ngừng sử dụng; `dbo.Reservation` thuộc #28 · VIBE · SQL
- [ ] Test HÀNH VI còn thiếu (D-32 / S11): trùng Mã / Tên hoa-thường (SQLite không dùng collation CSDL thật), cỡ trang 50 / 100. Đã có từ 2026-11-27 (`PaymentMethodHotelScopeTests`): phạm vi khách sạn, trùng theo khách sạn, chặn xoá khi còn đơn, IN_USE lô, đếm gom, nhập Excel · VIBE · BE
- [ ] `export.xlsx` mẫu cho Xuất Excel (R47.G WARN) — dev cung cấp · VIBE · BE
- [x] Chốt 8 điểm ở `decisions.md` (#7…#13 và #15): icon hay pill, độ dài Mã N, quyền hai hàm đếm, ép xác nhận ở máy chủ, nhật ký lô, Lưu không đổi gì, Nhập có dòng lỗi, QP-5 · VIBE · spec — đã chốt 2026-11-21 theo mặc định (dev «Làm đi»)
- [x] Gom hai đường đếm `Reservation.PaymentId` về MỘT: `IReservationRepository.CountByPaymentAsync(hotelId, ids)` (2026-11-27, A-97) · VIBE · BE
- [x] Sửa nợ khuôn «Status mặc định true» ở lệnh Sửa (bool? + [Required] + guard `is null`; test EditPaymentCommandStatusTests 6 ca; probe = 0) · FIX · BE
- [x] Chuyển FE sang helper lõi `count-confirm` (M3 / M4 / M6); ngc / tsc 0 lỗi, check:all không thêm đỏ; review FE phần đã đổi PASS-WITH-WARN · FIX · FE
- [ ] Commit LÕI (helper `src/Core/FE/platform/ui/dialogs/count-confirm/` + test) TRƯỚC khi commit module; dev quyết ghi CHANGELOG / `versions.ts` (ui/dialogs 2.5.0 → 2.6.0) + cập nhật recipe B24 · LÕI
- [ ] Đề xuất cho LÕI / khung (đã ghi `_bmad/_pending`): helper khối «đếm-trước rồi xác nhận» + cờ bận `runBulk` (đủ 3 mẫu); khoá nút + toast khi Xuất Excel; lệnh Sửa `Status = true`; tài liệu Export theo controller / entity; `ct` vá cache sau commit · LÕI
- [ ] Gợi ý `/fe-review` còn mở (minor): hộp M4 không nêu Mã / Tên (theo R-01-07-8); chính tả «xóa» (FE) ↔ «xoá» (BE); `MinUserRef` tự khai trùng ở 5 module `features/main` (ứng viên kiểu dùng chung ở lõi); `Validators.maxLength` đo chuỗi chưa cắt khoảng trắng · VIBE · FE
- [ ] Gợi ý `/review` còn mở (minor): quyền `Detail` đăng ký ở SSO nhưng chưa endpoint nào dùng (tiền lệ sso-060 / sso-062); nhập tối đa 2000 dòng gọi vá cache từng dòng (như BookingStatus) · VIBE · BE
- [x] Rà độc lập: `pt-agent-gate-code-reviewer` BE (0 chặn · 3 major chờ dev · 6 minor) + FE (PASS-WITH-WARN · 0 chặn · 3 ⚠️ · 6 ℹ️) — chưa chạy `/security-review` · `/perf-review` (không nằm trong lượt gen) · REVIEW
- [x] A-97 (2026-11-27, /vibe): chuyển Hình thức thanh toán sang THEO KHÁCH SẠN (spec + BE + FE + test) + sửa gate cache danh mục khi PMS không còn `[CategorySql]` · VIBE · BE/FE/spec
- [ ] A-97: script chuyển dữ liệu (thêm `HotelId`, chép hình thức cho MỌI khách sạn đang có, trỏ lại `Reservation.PaymentId` theo `Code`, đổi chỉ mục `UX_Payment_HotelId_*`) — MỘT script chung ở lượt sau; CHƯA có thì màn lỗi trên CSDL cũ (thiếu cột `HotelId`) · VIBE · SQL
- [ ] Script `scripts/sql/2026-11-22_seed-danh-muc-khach-san.sql` chèn `Payment` (và các danh mục khác) KHÔNG có `HotelId` ⇒ sẽ lỗi trên bảng mới; xử lý cùng script chuyển dữ liệu (điều phối) · VIBE · SQL
- [ ] A-97: «khách sạn mới tự tạo danh mục mặc định» (TIEN_MAT / CHUYEN_KHOAN / THE — R-01-07-13, R-01-07-18) — làm sau · VIBE · BE
- [ ] Khi sinh MOD-06: `Reservation` sang `IHotelScoped` + repository có phạm vi, gỡ khỏi `OutstandingReadOnlyModels` (rà các phép đếm của Partner / PartnerGroup / Customer — decisions #19); kiểm `PaymentId` cùng khách sạn trước khi lưu đơn; mở API ô chọn (VW-10, decisions #22) · VIBE · BE
- [ ] FE: hộp Thêm / Sửa đang mở khi đổi khách sạn KHÔNG tự đóng — Sửa / Xoá bị máy chủ chặn 403, nhưng Lưu của hộp Thêm sẽ ghi vào khách sạn MỚI; hộp Nhập Excel của lõi cũng vậy (dùng chung mọi màn theo khách sạn ⇒ đề xuất lõi đóng hộp khi đổi đơn vị) · VIBE · FE / LÕI
- [ ] Nhóm menu SSO của script `sso-063` (nếu đặt «Danh mục dùng chung») không còn đúng tên với danh mục theo khách sạn — dev chốt · SPEC · SQL
- [ ] CÓ SẴN (không do A-97): `PaymentService` còn `NormalizePageSize` / `ValidateSortBy` / `Quote` / `FlagText` tự viết (bài học #2: dùng `ListStandard` / `ChangeLogText` của lõi) · FIX · BE
