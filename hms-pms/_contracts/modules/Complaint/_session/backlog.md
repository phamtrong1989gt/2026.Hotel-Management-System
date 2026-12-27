# Backlog — Complaint

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

`[→]` = việc theo dõi ở nơi khác: sổ của module chủ, hoặc nhóm đề nghị lõi ở [de-nghi-loi.md](../../../_plan/de-nghi-loi.md).

- [x] K56 — che `Description` / `ResolvedNote` khi nhận EV-24 (R-13-01-33…38; OQ-M13-009) — chuỗi #20 đợt 2 (A-121) đang làm (`ComplaintCustomerAnonymizedHandler`); rà khớp spec Complaint khi chuỗi đó xong · SPEC · BE ⟶ ĐÓNG 2026-12-27 (A-238): `ComplaintCustomerAnonymizedHandler.cs:70-78` che `Description` và `ResolvedNote` đúng R-13-01-33…37.
- [x] GATE-11 — chuỗi #20 đợt 2 (A-121) đã thêm `ComplaintCustomerGateCheck`; rà khớp R-13-01-29…32 khi chuỗi đó xong · SPEC · BE ⟶ ĐÓNG 2026-12-27 (A-238): `ComplaintCustomerGateCheck` đã cài.
- [→] EV-15 — phát sự kiện «khiếu nại được ghi nhận» qua outbox của lõi khi A-55 xong (R-13-01-16) · LÕI · BE ⟶ chờ lõi: nhóm 1 ở `_contracts/_plan/de-nghi-loi.md`.
- [→] Người phụ trách theo khách sạn — lõi chưa có API người dùng theo đơn vị (CO-4, A-57); hiện lấy mọi người dùng chưa khoá · LÕI · BE ⟶ theo dõi ở mục SearchAssignees của sổ này (trùng).
- [ ] Khoá hàng `Complaint` (XLOCK) + chuỗi khoá TX-05 của đền bù chưa thử trọn trên SQL Server thật — test dùng khoá giả ghi thứ tự. Khoá ngày hệ thống ĐÃ thử trên SQL Server thật (2026-12-27, A-238: `Tests/App.Tests.PMS/SqlServer/`). CÒN: khoá dòng khiếu nại · FIX · BE
- [x] FE lượt 2 (M1–M15) + i18n + route `complaint` + test node; UI/UX màn phức tạp (M1, M4, M9) hoãn — ghi `ui-debt.md` · VIBE · FE ⟶ ĐÓNG 2026-12-27 (A-238): màn khiếu nại đã dựng và đã mở thật 25/12/2026.
- [→] SearchAssignees trả MỌI người dùng SSO chưa khoá (luồng phẳng giai đoạn 1, decisions #16) — giới hạn theo khách sạn khi bật phân quyền (cần API người dùng theo đơn vị… ⟶ chờ lõi: nhóm 5 ở `_contracts/_plan/de-nghi-loi.md`.
- [x] (VIBE 2026-12-11: chuyển sang SearchBuilder) Bộ lọc danh sách dựng predicate tự viết (ComplaintService.Read Predicate) thay vì SearchBuilder / SearchPredicateBuilder của lõi — lệch quy ước chung PMS, ghi nhận (review #41 mục 9); chuyển khi lõi có kiểu lọc theo nhóm trạng thái / tập Id tính ra · FIX · BE
- [ ] Hộp Đền bù (Complaint) chưa có khối tóm tắt tiền kiểu dòng bill như các hộp chọn dịch vụ của Folio (dev 2026-12-03: «chọn dịch vụ đều show trước thuế · thuế · tiền thuế · sau thuế giống bill»; Folio decisions #50 — dùng lại `folio/amount-summary` + GET Folio/AmountPreview). Dev chốt: chưa làm lượt này · VIBE · FE
- [x] (VIBE 2026-12-11: gộp thành ô «Phòng / đơn») **[LÕI] Ô «Tìm đơn» + «Đơn» của hộp Ghi khiếu nại gộp được thành MỘT ô chọn có tìm trên máy chủ** — cần control chọn-tìm theo API (select-api có `key`) cho danh sách đơn; hiện hai ô (gõ ≥ 2 ký tự rồi chọn). Ghi nợ lõi, không vá trong PMS (dev 2026-12-09) · LÕI · FE
- [ ] Từ khoá chưa khớp tên khách đại diện (R-13-01-5); truy vấn cũ và mới chỉ khớp mã đặt phòng, tên đặt, người đặt, số phòng (VIBE 2026-12-11, chưa làm lượt này) · VIBE · BE
- [ ] API `GET Complaint/Summary` không còn màn nào gọi sau khi bỏ ô số liệu — quyết giữ hay gỡ (kèm `api.yaml`, test quyền) · SPEC · BE
- [ ] Ô «Người phụ trách» của bộ lọc chỉ nạp 20 người đầu — nợ cũ · VIBE · FE
- [ ] Người chỉ có `Complaint/Index` vẫn dò được mô tả bằng ô từ khoá (R-13-04-10 khớp `Description`, có từ trước; số trên chip đổi theo) — muốn chặn trọn thì bỏ khớp nội dung khi thiếu Detail · FIX · BE
- [→] **[LÕI]** `screens-check` C38 không cho khai chip trạng thái khi cột trạng thái không có ô lọc ⇒ `screens.yaml` thiếu khối `statusChips`, sinh lại theo đặc tả sẽ mất… ⟶ chờ lõi: nhóm 12 ở `_contracts/_plan/de-nghi-loi.md`.
- [ ] F-13-02 (khoảng dòng 175) còn ghi hộp đền bù «khoá khi form chưa hợp lệ» — rà với màn thật và decisions #28 · SPEC · FE
- [x] (2026-12-11: đã chụp danh sách, hộp ghi, chi tiết, Sửa, bộ lọc — ui-design §9 vòng thật-1) Màn thật Khiếu nại sau đợt UI
- [ ] Ô «Phòng / đơn» khi không có đơn đang ở thì mở ra trống, ô tìm của lõi ghi «Tìm kiếm theo tên...» (thực ra tìm được cả số phòng, mã đặt phòng) — cân nhắc lời gợi ý · VIBE · FE (chữ ô tìm là của lõi)
- (2026-12-17) Dashboard (OperationsReport, lệnh GetOverview) đọc IComplaintService.Summary của module này, chỉ đọc; đổi ý nghĩa / chữ ký thì chạy lại test OperationsReportOverview*.
