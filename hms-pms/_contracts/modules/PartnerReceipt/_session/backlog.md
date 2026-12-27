# Backlog — PartnerReceipt

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

`[→]` = việc theo dõi ở nơi khác: sổ của module chủ, hoặc nhóm đề nghị lõi ở [de-nghi-loi.md](../../../_plan/de-nghi-loi.md).

- [x] R-08-11-39 đã nối vào `FolioService.Cancel` (F-08-04) — vòng sửa #32, 2026-12-01 (`RECEIVABLE_ALLOCATED` + BlockedIds; test qua FolioService thật). Replace (`FolioService.Replace.cs:74`) và AdjustPartial (`FolioService.Adjust.cs:239`, chỉ Revenue) đã chặn Receivable — đã kiểm · FIX · BE
- [x] F-08-08 «Điều chỉnh sau đóng sổ / đảo dấu» (chưa sinh) PHẢI gọi `IPartnerReceiptAllocationCheck.GetAllocatedAsync` dưới khoá giao dịch gốc khi sinh (R-08-11-39) · VIBE · BE ⟶ ĐÓNG 2026-12-27 (A-238): `FolioService.AdjustAfter.cs:291` gọi `GetAllocatedAsync` trước khi điều chỉnh sau ngày đóng.
- [→] Huỷ Receivable CHƯA phân bổ khi đối tác còn dư chưa phân bổ ⇒ công nợ âm: TẠM CHẤP NHẬN (M1 / NA-23 hiện số âm) — chờ dev xác nhận luật (điều phối 2026-12-01) · SPEC… ⟶ theo dõi ở sổ Folio, hai mục «khe công nợ» (decisions #86) (mã phải sửa nằm ở Folio).
- [ ] M1 / VW-20 tính công nợ trong bộ nhớ trên mọi Receivable của khách sạn (decisions #19) — vượt ~50 000 dòng thì chuyển tổng hợp xuống CSDL · PERF · BE
- [x] Đóng ngày NA-23 `CONG_NO_DOI_TAC_LECH` / NA-21 phiếu thu (R-08-11-48) thuộc F-08-09 / #24 — chưa có ở module này · VIBE · BE ⟶ ĐÓNG 2026-12-27 (A-238): `FolioPartnerDebtMismatchNightAuditCheck.cs` (NA-23) và phần NA-21 đã cài.
- [ ] Khoá TX-19 (HOLDLOCK TimeSystem → XLOCK Partner → XLOCK Transaction) chưa thử trọn trên SQL Server thật — test dùng khoá giả ghi thứ tự. Khoá ngày hệ thống ĐÃ thử trên SQL Server thật (2026-12-27, A-238: `Tests/App.Tests.PMS/SqlServer/`). CÒN: khoá dòng đối tác và giao dịch · FIX · BE
- [ ] **[FE] Hộp Phiếu thu công nợ / Đảo phiếu thu chưa mở trên dev** (chưa có dòng công nợ) — chụp ui-snap `--probe-form` khi có dữ liệu · VIBE · FE
- [x] **[Lỗi — rà 2026-12-13 · sửa 2026-12-13, chưa thử trên trình duyệt]** Hộp Phiếu thu: đề xuất phân bổ chỉ chạy khi bấm «Tự phân bổ» (`autoAllocate` không gắn vào ô Số tiền) ⇒ không bấm thì cả phiếu thành dư chưa phân bổ, khoản nợ và tuổi nợ không giảm; trái R-08-11-23 · FIX · FE
- [x] **[Lỗi — rà 2026-12-13 · sửa 2026-12-13, chưa thử trên trình duyệt]** Nút «Lịch sử» ở hộp công nợ đối tác dùng `data.dto.id` = Id ĐỐI TÁC với đối tượng log `PartnerReceipt` (ObjectId = Id phiếu) ⇒ hiện nhật ký sai bản ghi · FIX · FE
- [x] **[Thiết kế lại — dev «chốt UI» 2026-12-13]** Bố cục A (hộp xl) đã chuyển sang màn thật, trang mẫu đã xoá ([ui-design.md](../ui-design.md) mục 7b–9) · VIBE · FE + spec
- [x] Chụp `ui-snap` màn thật 2026-12-13 (danh sách · hộp công nợ · hộp Thu công nợ, thăm dò form) — mã 0; ui-design.md mục 9 vòng thật-1 · UI · FE
- [ ] Thử tay (dev): gõ số tiền ⇒ tự phân bổ · lập một phiếu ⇒ mở rộng dòng phiếu, Đảo phiếu · nút «Lịch sử» bằng tài khoản CÓ quyền nhật ký — công cụ chụp không làm được (không ghi dữ liệu, không gõ chữ) · TEST · FE
- [x] 2026-12-13 (lượt ShiftCashMovement): tiêu đề nhóm trong hộp / khối in: `mat-icon` đưa vào TRONG `h3.g-cluster` để cùng dòng với tên (test `form-dialog-ul-sweep` canh), commit ec600b5. Chỉ dòng tiêu đề đã vào git, phần còn lại của lượt sửa trước ở tệp đó vẫn chưa commit. · FIX · FE
- [x] 2026-12-14 chụp danh sách + hộp công nợ, bấm hai nút Xuất Excel (nhật ký `adm.Log` thành công) · UI · FE
- [ ] Chụp hộp Thu công nợ khi có đối tác còn nợ; dev mở hai tệp Excel xem nội dung (công cụ chụp chặn tải tệp) · UI · FE
- [x] Quyền `PartnerReceipt/Export` đã cấp cho vai trò `QUAN_TRI` ở CSDL dev (sso-125, dev «ok cấp đi» 2026-12-13); môi trường khác chạy sso-124 rồi sso-125 · SPEC · SQL
- [x] **[Phát hiện 2026-12-14 · sửa cùng ngày (dev «ok sửa đi»), chưa xem trên trình duyệt]** Danh sách đặt lại MỌI bộ lọc (kể cả lựa chọn công nợ) khi lõi phát `{kind:account}` do nạp lại thông tin tài khoản cùng khách sạn (`onContextChanged`, cùng nếp `complaint`, `folio`). Đề xuất: chỉ đặt lại khi đổi khách sạn (`sameHotel`), chờ dev · FIX · FE
- [x] **[Soát độc lập 2026-12-14 — NẶNG]** Bảng phân bổ (hộp Thu công nợ) theo dõi hàng theo số thứ tự ⇒ từ trang 2 (> 50 khoản) ô nhập ghi vào khoản của trang 1; thêm `[trackBy]` theo `transactionId`. Chưa tái hiện / chưa thử trên trình duyệt · FIX · FE
- [x] Soát 2026-12-14: «Xóa bộ lọc» đếm lại chip ngay · lỗi Xuất Excel ở hộp nêu lý do máy chủ · PRD / model.yaml / F-08-11 còn ghi bản cũ · FIX · FE + spec
- [ ] Test của bảng phân bổ qua trang, giữ bộ lọc, nút Xuất Excel mới chỉ khớp chuỗi trong mã (chưa có test hành vi) · TEST · FE
- [ ] Thử tay bảng phân bổ khi đối tác có hơn 50 khoản còn nợ (gõ ở trang 2) · TEST · FE

## Review UX 2026-12-24 (dev «chốt review UX», decisions #34) — việc CHƯA làm
- [ ] Bảng phiếu thu: căn số sang phải thẳng cột + màu số âm / dương (phiếu đảo) · FE · giữ cho lượt UI sau
- [x] «Dịch vụ» và «Phương thức» ở màn công nợ đối tác — GIỮ nguyên theo UI-PR-7 (dev đã chọn); chỉ mở lại khi dev đổi ý · ghi nhận ⟶ ĐÓNG 2026-12-27 (A-238): dev đã chọn giữ nguyên (UI-PR-7), không có việc.
- [ ] Câu lỗi kèm gợi ý cách sửa · nhấp đúp so với nhấp đơn · gợi ý «Tích ô đầu dòng…» · «0» → «—» ở các ô số · VIBE · FE (dev nhận mặc định «để sau»)
- [ ] Khoá nút công nợ đối tác khi đối tác đang bị xử lý ở nơi khác — cần BE trả cờ / khoá · VIBE · BE + FE
- [x] (đã đóng) Lấy tên phiếu bằng ngày + số tiền ở FE; không cần BE đổi. «Giao dịch {id}:» trong câu vướng của máy chủ do Folio (`FolioService.Cancel.cs`) — xem backlog Folio mục «Review UX 2026-12-24» · BE ⟶ ĐÓNG 2026-12-27 (A-238): chính mục này ghi «đã đóng».
