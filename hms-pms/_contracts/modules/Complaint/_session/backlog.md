# Backlog — Complaint

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

- [ ] K56 — che `Description` / `ResolvedNote` khi nhận EV-24 (R-13-01-33…38; OQ-M13-009) — chuỗi #20 đợt 2 (A-121) đang làm (`ComplaintCustomerAnonymizedHandler`); rà khớp spec Complaint khi chuỗi đó xong · SPEC · BE
- [ ] GATE-11 — chuỗi #20 đợt 2 (A-121) đã thêm `ComplaintCustomerGateCheck`; rà khớp R-13-01-29…32 khi chuỗi đó xong · SPEC · BE
- [ ] EV-15 — phát sự kiện «khiếu nại được ghi nhận» qua outbox của lõi khi A-55 xong (R-13-01-16) · LÕI · BE
- [ ] Người phụ trách theo khách sạn — lõi chưa có API người dùng theo đơn vị (CO-4, A-57); hiện lấy mọi người dùng chưa khoá · LÕI · BE
- [ ] Khoá hàng `Complaint` (XLOCK) + chuỗi khoá TX-05 của đền bù chưa thử trên SQL Server thật — test dùng khoá giả ghi thứ tự · FIX · BE
- [ ] FE lượt 2 (M1–M15) + i18n + route `complaint` + test node; UI/UX màn phức tạp (M1, M4, M9) hoãn — ghi `ui-debt.md` · VIBE · FE
- [ ] SearchAssignees trả MỌI người dùng SSO chưa khoá (luồng phẳng giai đoạn 1, decisions #16) — giới hạn theo khách sạn khi bật phân quyền (cần API người dùng theo đơn vị của lõi, CO-4) · LÕI · BE (review #41 mục 9)
- [ ] Bộ lọc danh sách dựng predicate tự viết (ComplaintService.Read Predicate) thay vì SearchBuilder / SearchPredicateBuilder của lõi — lệch quy ước chung PMS, ghi nhận (review #41 mục 9); chuyển khi lõi có kiểu lọc theo nhóm trạng thái / tập Id tính ra · FIX · BE
- [ ] Hộp Đền bù (Complaint) chưa có khối tóm tắt tiền kiểu dòng bill như các hộp chọn dịch vụ của Folio (dev 2026-12-03: «chọn dịch vụ đều show trước thuế · thuế · tiền thuế · sau thuế giống bill»; Folio decisions #50 — dùng lại `folio/amount-summary` + GET Folio/AmountPreview). Dev chốt: chưa làm lượt này · VIBE · FE
- (2026-12-17) Dashboard (OperationsReport, lệnh GetOverview) đọc IComplaintService.Summary của module này, chỉ đọc; đổi ý nghĩa / chữ ký thì chạy lại test OperationsReportOverview*.
