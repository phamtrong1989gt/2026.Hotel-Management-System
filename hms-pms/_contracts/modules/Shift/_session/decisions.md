# Decisions — Shift

Quyết định và mặc định đã chọn (kể cả mặc định AI tự chọn khi sinh / vibe) để KHÔNG hỏi lại. Trạng thái (cột cuối, bắt đầu bằng MỘT trong): `đã chốt YYYY-MM-DD` · `mặc định theo luật {R…}` (AI áp luật hiện có, không có lựa chọn) · `chờ dev xác nhận` / `chờ điều phối` (AI tự chọn, cần người duyệt).

| # | Quyết định / mặc định | Lý do | Phương án khác | Trạng thái |
|---|---|---|---|---|
| 1 | **[DEV CHỐT 1]** ĐỢT 1 = F-10-01…06; F-10-07 hoãn (cần #24 đợt 2 và hộp sự kiện lõi A-55); KHÔNG hiện thực EV-10 / EV-11, R-10-07-*, M18 | prep-prompt.md DEV CHỐT 1 (A-104) | Làm cả 7 chức năng | đã chốt 2026-11-29 (dev: «chốt hết theo đề xuất», A-104) |
| 2 | **[DEV CHỐT 2]** Số tiền mặt của ca đọc qua giao diện `ITransactionCashReader` (hiện thực đọc thẳng bảng Transaction; bằng 0 tới khi có #31); giao diện nằm ở BE module | DEV CHỐT 2 | Chờ #31 | đã chốt 2026-11-29 (A-104) |
| 3 | **[DEV CHỐT 3]** Khoản chi tiền mặt (ShiftCashMovement, #27) chưa có: kiểm «còn khoản chi chờ xác nhận» luôn đạt (đọc bảng, 0 dòng); #27 nối vào cùng repository | DEV CHỐT 3 | Chặn tới khi có #27 | đã chốt 2026-11-29 (A-104) |
| 4 | **[DEV CHỐT 4]** EV-14 phát bằng `IEventPublisher` trong tiến trình, trong giao dịch đóng ca; chưa có bên nhận (#45 đợt 2) | DEV CHỐT 4; A-55 outbox chờ lõi | Chờ outbox lõi | đã chốt 2026-11-29 (A-104) |
| 5 | **[DEV CHỐT 5]** KHÔNG Xuất / Nhập Excel (`listStandard.exclude: export, import`); báo cáo bàn giao in bằng hộp in của trình duyệt | SRS «không xuất file» (R-10-05-7 / 29) | Xuất Excel | đã chốt 2026-11-29 (A-104) |
| 6 | **[DEV CHỐT 6]** Quyền: Index · Detail + riêng Open · Close · WithdrawClose · Approve · Reject · ForceClose (+ Edit cho tham số F-10-06); không cấp quyền cho vai trò (điều phối làm) | DEV CHỐT 6; R67; bài học #28 | Tên quyền Current / EditOpening / ViewDifference riêng | đã chốt 2026-11-29 (A-104) |
| 7 | **[DEV CHỐT 7]** Idempotency: RequestId / CommandRequest theo đặc tả; FE sinh mã MỘT lần theo ý định (`features/shared/request-intent.util.ts`, bài học #22) | DEV CHỐT 7 | — | đã chốt 2026-11-29 (A-104) |
| 8 | **[DEV CHỐT 8]** Màn phức tạp (M2, M13, M15, M16) ⇒ HOÃN UI/UX, ghi nợ (ui-debt.md) | DEV CHỐT 8 | Chạy pt-ui ngay | đã chốt 2026-11-29 (A-104) |
| 9 | **[DEV CHỐT 9]** Không thêm màn / tính năng nào khác | DEV CHỐT 9 | — | đã chốt 2026-11-29 (A-104) |
| 10 | [AI-PROPOSED] Model `Shift` ở mã chỉ có 3 cột (#25 tạo tối thiểu để đếm) ⇒ #26 BỔ SUNG 27 cột còn lại theo Shift.sql và sở hữu bảng; ba cột cũ giữ nguyên (lời giao ghi «Shift ĐỦ» là chưa đúng với mã) | Đối chiếu Domain/Shift.cs với sql-table/Shift.sql | Tạo entity mới | mặc định theo luật B1–B2 (dùng lại, chỉ thêm) |
| 11 | [AI-PROPOSED] Hai cột phụ `ShiftId` / `CountedCash` của CommandRequest (R-10-02-35) KHÔNG thêm vào bảng nền tảng: lưu trong `ResultJson` của ERR-STATE `EXPECTED_CASH_DOI` để lệnh Xem xin miễn đếm lại (R-10-02-14); thêm cột bằng migration là việc của điều phối | Không có script migration trong phạm vi; không sửa bảng nền tảng | Migration thêm hai cột | chờ coder chốt — nghiệp vụ: có thêm hai cột phụ vào CommandRequest bằng migration hay giữ trong ResultJson |
| 12 | [AI-PROPOSED] Sửa tiền đầu ca chung quyền `Open`; Xem chênh lệch chung quyền `Close`; Xem chênh lệch của quản lý chung `ForceClose`; lưu tham số = `Edit` | Bài học #28 (R67) + DEV CHỐT 6 | Tên quyền riêng EditOpening / ViewDifference | mặc định theo luật R67 |
| 13 | [AI-PROPOSED] Danh sách ca KHÔNG tính tiền kỳ vọng của ca chưa đóng (chỉ cột đã lưu lúc đóng); báo cáo bàn giao M15 tính tại lúc xem | R-10-05-17 cần giao dịch của từng ca — N+1 ở danh sách | Tính từng dòng | mặc định theo luật R-10-05-17 và R-10-06-18 |
| 14 | [AI-PROPOSED] Cảnh báo mềm «khách sạn ít người» (M17): lõi chưa cấp danh sách người dùng gán cho khách sạn ⇒ dùng số người khác nhau có ca (`KnownUserCount`) | R-10-06-18 cho phép dự phòng này | Chờ lõi | mặc định theo luật R-10-05-17 và R-10-06-18 |
| 15 | [AI-PROPOSED] ERR-STATE do ExpectedCash đổi được lưu ở CÙNG giao dịch chính (lệnh không ghi gì khác) thay vì giao dịch riêng | Mã đơn giản, vẫn đúng R-10-02-22 | Giao dịch riêng như RejectStateAsync | mặc định theo luật R-10-02-22 |
| 16 | [AI-PROPOSED] Menu: vùng gốc «Nghiệp vụ» ▸ nhóm «Thu ngân» ▸ «Ca làm việc» theo sso-096 / menu.md | Điều phối sắp xếp hai vùng gốc | Nhóm gốc «Ca làm việc» | chờ coder chốt — nghiệp vụ: vị trí menu «Thu ngân» theo sso-096 |
