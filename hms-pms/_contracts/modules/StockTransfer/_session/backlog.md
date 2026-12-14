# Backlog — StockTransfer

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

- [ ] Lõi chưa có hàm khoá hàng (chia sẻ / độc quyền, có thời hạn) dùng chung — module đang tự viết SQL (loại LÕI · BE).
- [ ] Ô số của lõi (`ct-money`) không cho đổi câu từ chối theo ô — module đổi `messageKey` của lỗi `moneyInput` trong mã (loại LÕI · FE).
- [x] Lối mở hộp từ dòng sản phẩm F-12-01 và đầu màn F-12-02 (loại VIBE · FE) — xong 2026-12-13.
- [ ] (UI/UX đợt 4, 2026-12-09) Cùng nợ lõi với Stock (`ct-select-for-api` dải lỗi chồng nhãn hàng dưới; lỗi `{server}` hiện ngay khi có `[fieldControl]`; bấm nút chính khi chỉ có lỗi nhóm thì im lặng) — xem backlog Stock · LÕI · FE.
- [x] (2026-12-13) Mục «Export» / «Import» ở hộp xem phiếu (nêu ở «Rà UI» dưới) đã sửa thành «Xuất kho» / «Nhập kho» · FIX · FE.
- [ ] (2026-12-13) Danh sách «Người tạo» của ô lọc đọc cột `CreatedUser` rồi bỏ trùng trong bộ nhớ; khi số phiếu lớn thì thêm truy vấn DISTINCT ở repository (decisions #27) · VIBE · BE.
- [ ] (2026-12-13) Chú thích trong `sso-088` còn nhắc `SearchFilterProducts` (endpoint đã đổi thành `GetFilterOptions`, cùng quyền Index — không đổi dữ liệu script) · SPEC · sql.

## Rà UI / thao tác 2026-12-13 — chờ dev duyệt

- [ ] Hộp xem phiếu hiện «Export» / «Import» trong bản tiếng Việt (`stock-transfer.movementExport` / `movementImport`) · FIX · FE.
- [x] (2026-12-14, phiên rà tồn kho) Cột «Số lượng» của danh sách phiếu chuyển canh phải (`stock-transfer.component.ts`, một thuộc tính) · FIX · FE · A-192; ghi ở Stock history 2026-12-14.
