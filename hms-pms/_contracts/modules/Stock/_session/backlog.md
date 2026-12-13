# Backlog — Stock

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

- [x] FE 8 màn M1–M8 (lượt 2 của gen-module, DEV CHỐT 6) · VIBE · FE — xong 2026-12-01 (nợ UI/UX: `ui-debt.md`).
- [ ] BE `StockService.SearchInventory` so tên cột sắp PHÂN BIỆT hoa / thường sau `ValidateSortBy` (`"ProductName"`, `"Stock"`) — FE đang đổi khoá cột về chữ BE (`inventorySortBy`); nên so `OrdinalIgnoreCase` ở BE · FIX · BE.
- [ ] Màn Đóng ngày / Mở lại ngày (#NightAudit) chưa mở lối sửa của bốn kiểm kho: `NIGHT_AUDIT_FIX_ROUTES` thiếu `stock`, `stock/movement` (route đã có từ #38) · VIBE · FE (module NightAudit).
- [ ] Lối tắt «Kiểm kê» (M1 ⋮), «Phiếu kiểm kê» (M2 ⋮ trang), tab #39 và lối sửa `stock-count…` chờ #39 sinh màn · VIBE · FE.
- [ ] «Chuyển kho» từ M1 chỉ mở màn #40 — hộp #40 chưa nhận sản phẩm / kho điền sẵn (R-12-01-20) · VIBE · FE (module StockTransfer).
- [ ] `g-header` của lõi chưa có khe đặt hàng tab THAY tiêu đề trang (UI-12-01-1) — đang đặt `g-tabs headerOnly` dưới đầu trang · LÕI · FE.
- [ ] Chế độ `Scan` (XF-33) của bốn kiểm khi MOD-11 có chế độ này (R-12-05-36, 37) · VIBE · BE.
- [ ] Khung `screens-check` C38 đòi action tên đúng `Count` cho MỌI màn có hàng chip — module có hai hàng chip trên hai tập dữ liệu (M1 Tình trạng, M2 Loại) phải khai `supportActions: Count` cho M1 · LÕI · spec.
- [ ] Lõi chưa có hàm khoá hàng (chia sẻ / độc quyền, có thời hạn) dùng chung — dùng lại `IStockTransferRowLock` của #40 · LÕI · BE.
- [ ] Khi outbox / inbox của lõi có (A-55): đổi điểm nối `IFolioStockSink` sang EV-05 / EV-06 thật (quy tắc R-12-05-4…19 không đổi) · VIBE · BE.
- [x] 2026-12-13 (lượt ShiftCashMovement): tiêu đề nhóm trong hộp / khối in: `mat-icon` đưa vào TRONG `h3.g-cluster` để cùng dòng với tên (test `form-dialog-ul-sweep` canh), commit ec600b5. Chỉ dòng tiêu đề đã vào git, phần còn lại của lượt sửa trước ở tệp đó vẫn chưa commit. · FIX · FE
