# Backlog — ComplaintCategory

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

- [x] Sinh spec / BE / FE bằng chuỗi agent `pt-agent-*` (2026-11-21): spec → BE → gate máy → review BE → FE → review FE → sửa BE + PRD; build Release 0 lỗi / 0 cảnh báo, `App.Tests.PMS` 115/115, FE `ngc --noEmit` 0 lỗi · GEN · BE+FE+spec
- [x] Script đăng ký quyền SSO `ComplaintCategory/Index · Detail · Edit · Delete · Export` → `scripts/sql/2026-11-21_sso-062_complaint-category.sql`; r84 RA3 xanh · GEN · BE
- [ ] **Dev chạy tay** `sso-062` (đặt `@ConfirmDb`, `@DryRun` 1 → 0), khởi động lại API SSO, cấp quyền cho vai trò ở màn Vai trò (phần mềm `hms`) · VIBE · SQL
- [ ] **Dev tự build FE + xem bằng mắt**: M1 danh sách (hàng chip, cỡ trang 50, cột Mã 190px), M2 form 3 ô (lỗi trùng dưới ô), M3 / M4 / M6 hộp xác nhận đếm-trước, Xuất / Nhập Excel, trạng thái rỗng — FE chưa được mở trong trình duyệt ở bất kỳ bước nào · VIBE · FE
- [ ] Tạo bảng `dbo.ComplaintCategory` + `dbo.Complaint` (`/migrate` từ `_architecture/sql-table`) TRƯỚC khi bật Xoá / Ngừng sử dụng (Complaint thuộc MOD-13); thêm vào baseline SQL khi PMS có · VIBE · SQL
- [ ] Test HÀNH VI (dự án chốt «mã trước, test sau» — D-32 / S11; review BE nêu R52): trùng Mã / Tên hoa-thường, cỡ trang 50 / 100, chặn xoá khi còn tham chiếu, IN_USE lô, Count = SearchPaged, Edit / Delete khi bản ghi mất. PMS chưa có `SqliteAppTestContext` · VIBE · BE
- [ ] `export.xlsx` mẫu cho Xuất Excel (R47.G WARN: lõi sinh trang tính trần) — dev cung cấp · VIBE · BE
- [x] Chốt 8 điểm ở `decisions.md` (#6…#12 và #14): icon hay pill, độ dài Mã N, quyền hai hàm đếm, ép xác nhận ở máy chủ, nhật ký lô, Lưu không đổi gì, Nhập có dòng lỗi, QP-5 · VIBE · spec — đã chốt 2026-11-21 theo mặc định (dev «Làm đi»)
- [x] Sửa nợ khuôn «Status mặc định true» ở lệnh Sửa (bool? + [Required] + guard `is null`; test EditComplaintCategoryCommandStatusTests 5 ca; probe = 0) · FIX · BE
- [x] Chuyển FE sang helper lõi `count-confirm` (M3 / M4 / M6); ngc / tsc 0 lỗi, check:all không thêm đỏ; review FE phần đã đổi PASS-WITH-WARN · FIX · FE
- [ ] Commit LÕI (helper `src/Core/FE/platform/ui/dialogs/count-confirm/` + test) TRƯỚC khi commit module; dev quyết ghi CHANGELOG / `versions.ts` (ui/dialogs 2.5.0 → 2.6.0) + cập nhật recipe B24 · LÕI
- [ ] Đề xuất cho LÕI / khung: (a) helper chung cho khối «đếm-trước rồi xác nhận» (`bulkDeactivate` + `confirmDeactivateBulk` ≈ 55 dòng + hộp M4 ≈ 60 dòng, lặp NGUYÊN khối ở BookingStatus / ComplaintCategory / PaymentMethod — đủ 3 mẫu); (b) lệnh Sửa không nên có `Status = true` mặc định (decisions #13); (c) FE `runBulk` chưa có cờ bận khi lô còn đang gọi · LÕI
- [ ] Gợi ý `/fe-review` còn mở (minor): thống nhất chữ «xóa» (FE) ↔ «xoá» (BE `InUseMessage`); `ct-toggle-field` chưa có dòng giải thích ở `decisions.md` (mặc định theo lớp lõi `_custom.scss`, dùng ở 4 module PMS) · VIBE · FE
- [ ] Gợi ý `/review` còn mở (minor): hai literal «Cần cung cấp SelectedIds.» / «Số lượng vượt quá giới hạn…» chép lại câu của `BatchActionExecutor`; quyền `Detail` đăng ký ở SSO nhưng chưa endpoint nào dùng (tiền lệ sso-060) · VIBE · BE
- [x] Rà độc lập: `pt-agent-gate-code-reviewer` BE (0 chặn · 0 major · 9 minor) + FE (PASS-WITH-WARN · 0 chặn · 1 major chờ dev · 4 minor) — chưa chạy `/security-review` · `/perf-review` (không nằm trong lượt gen) · REVIEW
