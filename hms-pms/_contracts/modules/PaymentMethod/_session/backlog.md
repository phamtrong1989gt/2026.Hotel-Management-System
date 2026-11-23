# Backlog — PaymentMethod

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

- [x] Sinh spec / BE / FE bằng chuỗi agent `pt-agent-*` (2026-11-21): spec → BE → gate máy → review BE → sửa BE → FE → review FE → sửa PRD; build Release 0 lỗi / 0 cảnh báo, `App.Tests.PMS` 115/115, FE `ngc --noEmit` 0 lỗi · GEN · BE+FE+spec
- [x] Script đăng ký quyền SSO `PaymentMethod/Index · Detail · Edit · Delete · Export` → `scripts/sql/2026-11-21_sso-063_payment-method.sql`; r84 RA3 xanh · GEN · BE
- [ ] **Dev chạy tay** `sso-063` (đặt `@ConfirmDb`, `@DryRun` 1 → 0), khởi động lại API SSO, cấp quyền cho vai trò ở màn Vai trò (phần mềm `hms`) · VIBE · SQL
- [ ] **Dev tự build FE + xem bằng mắt**: M1 danh sách (hàng chip, cỡ trang 50, cột Mã 190px), M2 form 3 ô (lỗi trùng dưới ô), M3 / M4 / M6 hộp xác nhận đếm-trước, Xuất / Nhập Excel, trạng thái rỗng — FE chưa được mở trong trình duyệt ở bất kỳ bước nào · VIBE · FE
- [ ] Tạo bảng `dbo.Payment` + nạp 3 dòng khởi tạo `TIEN_MAT` / `CHUYEN_KHOAN` / `THE` + `SeedLedger` (script cài đặt từ `_architecture/sql-table/Payment.sql`, R-01-07-13 / R-01-07-18) TRƯỚC khi bật Xoá / Ngừng sử dụng; `dbo.Reservation` thuộc #28 · VIBE · SQL
- [ ] Test HÀNH VI (D-32 / S11; review BE nêu R52): trùng Mã / Tên hoa-thường, cỡ trang 50 / 100, chặn xoá khi còn đơn, IN_USE lô, đếm `CountReservationsByPaymentAsync` (EF GroupBy trên `PaymentId.Value`), Count = SearchPaged. PMS chưa có `SqliteAppTestContext` · VIBE · BE
- [ ] `export.xlsx` mẫu cho Xuất Excel (R47.G WARN) — dev cung cấp · VIBE · BE
- [x] Chốt 8 điểm ở `decisions.md` (#7…#13 và #15): icon hay pill, độ dài Mã N, quyền hai hàm đếm, ép xác nhận ở máy chủ, nhật ký lô, Lưu không đổi gì, Nhập có dòng lỗi, QP-5 · VIBE · spec — đã chốt 2026-11-21 theo mặc định (dev «Làm đi»)
- [ ] Gom hai đường đếm `Reservation.PaymentId` về MỘT khi #28 sinh (chuyển `CountReservationsByPaymentAsync` sang `IReservationRepository` nếu chủ #28 đồng ý) · VIBE · BE
- [x] Sửa nợ khuôn «Status mặc định true» ở lệnh Sửa (bool? + [Required] + guard `is null`; test EditPaymentCommandStatusTests 6 ca; probe = 0) · FIX · BE
- [x] Chuyển FE sang helper lõi `count-confirm` (M3 / M4 / M6); ngc / tsc 0 lỗi, check:all không thêm đỏ; review FE phần đã đổi PASS-WITH-WARN · FIX · FE
- [ ] Commit LÕI (helper `src/Core/FE/platform/ui/dialogs/count-confirm/` + test) TRƯỚC khi commit module; dev quyết ghi CHANGELOG / `versions.ts` (ui/dialogs 2.5.0 → 2.6.0) + cập nhật recipe B24 · LÕI
- [ ] Đề xuất cho LÕI / khung (đã ghi `_bmad/_pending`): helper khối «đếm-trước rồi xác nhận» + cờ bận `runBulk` (đủ 3 mẫu); khoá nút + toast khi Xuất Excel; lệnh Sửa `Status = true`; tài liệu Export theo controller / entity; `ct` vá cache sau commit · LÕI
- [ ] Gợi ý `/fe-review` còn mở (minor): hộp M4 không nêu Mã / Tên (theo R-01-07-8); chính tả «xóa» (FE) ↔ «xoá» (BE); `MinUserRef` tự khai trùng ở 5 module `features/main` (ứng viên kiểu dùng chung ở lõi); `Validators.maxLength` đo chuỗi chưa cắt khoảng trắng · VIBE · FE
- [ ] Gợi ý `/review` còn mở (minor): quyền `Detail` đăng ký ở SSO nhưng chưa endpoint nào dùng (tiền lệ sso-060 / sso-062); nhập tối đa 2000 dòng gọi vá cache từng dòng (như BookingStatus) · VIBE · BE
- [x] Rà độc lập: `pt-agent-gate-code-reviewer` BE (0 chặn · 3 major chờ dev · 6 minor) + FE (PASS-WITH-WARN · 0 chặn · 3 ⚠️ · 6 ℹ️) — chưa chạy `/security-review` · `/perf-review` (không nằm trong lượt gen) · REVIEW
