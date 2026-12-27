# Backlog — StockTransfer

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

`[→]` = việc theo dõi ở nơi khác: sổ của module chủ, hoặc nhóm đề nghị lõi ở [de-nghi-loi.md](../../../_plan/de-nghi-loi.md).

- [→] Lõi chưa có hàm khoá hàng (chia sẻ / độc quyền, có thời hạn) dùng chung — module đang tự viết SQL (loại LÕI · BE). ⟶ theo dõi ở sổ Stock, mục «chuyển sang dùng hàm khoá hàng của lõi» (lõi đã có từ 7.2.0).
- [→] Ô số của lõi (`ct-money`) không cho đổi câu từ chối theo ô — module đổi `messageKey` của lỗi `moneyInput` trong mã (loại LÕI · FE). ⟶ chờ lõi: nhóm 8 ở `_contracts/_plan/de-nghi-loi.md`.
- [x] Lối mở hộp từ dòng sản phẩm F-12-01 và đầu màn F-12-02 (loại VIBE · FE) — xong 2026-12-13.
- [→] (UI/UX đợt 4, 2026-12-09) Cùng nợ lõi với Stock (`ct-select-for-api` dải lỗi chồng nhãn hàng dưới; lỗi `{server}` hiện ngay khi có `[fieldControl]`; bấm nút chính khi… ⟶ chờ lõi: nhóm 8 ở `_contracts/_plan/de-nghi-loi.md`.
- [x] (2026-12-13) Mục «Export» / «Import» ở hộp xem phiếu (nêu ở «Rà UI» dưới) đã sửa thành «Xuất kho» / «Nhập kho» · FIX · FE.
- [ ] (2026-12-13) Danh sách «Người tạo» của ô lọc đọc cột `CreatedUser` rồi bỏ trùng trong bộ nhớ; khi số phiếu lớn thì thêm truy vấn DISTINCT ở repository (decisions #27) · VIBE · BE.
- [x] (2026-12-14) Test khoá ghi tồn trên SQL Server thật (`Tests/App.Tests.PMS/Modules/StockTransfer/StockLockSqlServer*.cs`, biến `TEST_PMS_SQLSERVER`) đã viết; chạy 2026-12-14 trên SQL Server cục bộ (bản sạch, READ_COMMITTED_SNAPSHOT tắt và bật): 6/6 ca đạt, CSDL tạm đã xoá. Không đặt biến môi trường thì 6 ca này BỎ QUA · TEST · BE.
- [→] (2026-12-14) Lõi để `SsoSyncSqlServerDatabase` là `internal` nên test trên chép lại phần «chỉ nhận máy cục bộ»; cần trợ giúp test SQL Server dùng chung · LÕI · BE. ⟶ chờ lõi: nhóm 14 ở `_contracts/_plan/de-nghi-loi.md`.
- [x] (2026-12-13) Chú thích trong `sso-088` còn nhắc `SearchFilterProducts` (endpoint đã đổi thành `GetFilterOptions`, cùng quyền Index — không đổi dữ liệu script) · SPEC · sql. — xong 2026-12-14 (cả `sso-106`).

## Rà UI / thao tác 2026-12-13 — chờ dev duyệt

- [x] Hộp xem phiếu hiện «Export» / «Import» trong bản tiếng Việt (`stock-transfer.movementExport` / `movementImport`) · FIX · FE. — đã sửa (i18n `movementExport` / `movementImport` = «Xuất kho» / «Nhập kho»).
- [x] (2026-12-14, phiên rà tồn kho) Cột «Số lượng» của danh sách phiếu chuyển canh phải (`stock-transfer.component.ts`, một thuộc tính) · FIX · FE · A-192; ghi ở Stock history 2026-12-14.
- [→] (review UX 2026-12-24) Nhãn nút phụ của `g-dialog-footer` là «Lưu và thêm mới» cố định (header có Input `saveNewLabel`, footer chưa có) — dev muốn «Chuyển và chuyển… ⟶ chờ lõi: nhóm 8 ở `_contracts/_plan/de-nghi-loi.md`.
- [x] (review UX 2026-12-24, KHÔNG làm — app cố định tiếng Việt) Nhãn dựng bằng `translate.instant` chưa dựng lại khi đổi ngôn ngữ · VIBE · FE. ⟶ ĐÓNG 2026-12-27 (A-238): A-237 (14): PMS chỉ chạy tiếng Việt, chưa làm nút đổi ngôn ngữ. Khi nào mở nút đó thì xem mục «dựng lại nhãn» ở sổ Reservation.
