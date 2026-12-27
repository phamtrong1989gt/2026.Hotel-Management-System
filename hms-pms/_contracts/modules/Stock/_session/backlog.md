# Backlog — Stock

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

`[→]` = việc theo dõi ở nơi khác: sổ của module chủ, hoặc nhóm đề nghị lõi ở [de-nghi-loi.md](../../../_plan/de-nghi-loi.md).

- [x] FE 8 màn M1–M8 (lượt 2 của gen-module, DEV CHỐT 6) · VIBE · FE — xong 2026-12-01 (nợ UI/UX: `ui-debt.md`).
- [x] BE `StockService.SearchInventory` so tên cột sắp PHÂN BIỆT hoa / thường sau `ValidateSortBy` (`"ProductName"`, `"Stock"`) — FE đang đổi khoá cột về chữ BE (`inventorySortBy`); nên so `OrdinalIgnoreCase` ở BE · FIX · BE. ⟶ ĐÓNG 2026-12-27 (A-238): `StockService.Inventory.cs:38` so tên cột không phân biệt hoa / thường.
- [x] Màn Đóng ngày / Mở lại ngày (#NightAudit): `NIGHT_AUDIT_FIX_ROUTES` đã có `stock`, `stock-movement` (route phẳng từ A-200, 2026-12-15) cùng `stock-count`, `stock-count/approve` · VIBE · FE (module NightAudit).
- [x] Lối tắt «Kiểm kê» (M1 ⋮), «Phiếu kiểm kê» (M2 ⋮ trang), tab #39 và lối sửa `stock-count…` chờ #39 sinh màn · VIBE · FE. (2026-12-13: M2 ⋮ trang «Phiếu kiểm kê» đã có; 2026-12-15: «Kiểm kê» là mục menu riêng, không còn hàng tab chung nên không còn tab #39 phải thêm.) ⟶ ĐÓNG 2026-12-27 (A-238): lối sang phiếu kiểm kê có ở `stock.component.ts:321`; `stock-count` có trong `STOCK_FIX_ROUTES`.
- [x] «Chuyển kho» từ M1 / M2 mở hộp #40 tại chỗ, điền sẵn sản phẩm / kho (R-12-01-20) — xong 2026-12-13 · VIBE · FE.
- [→] `g-header` của lõi chưa có khe đặt hàng tab THAY tiêu đề trang (UI-12-01-1) — đang đặt `g-tabs headerOnly` dưới đầu trang · LÕI · FE. ⟶ chờ lõi: nhóm 12 ở `_contracts/_plan/de-nghi-loi.md`.
- [x] Chế độ `Scan` (XF-33) của bốn kiểm khi MOD-11 có chế độ này (R-12-05-36, 37) · VIBE · BE. ⟶ ĐÓNG 2026-12-27 (A-238): ba kiểm kho khai `SupportsScan => true` (Âm kho, Lệch giao dịch, Sai ngày); MOD-11 đã có màn Rà soát.
- [x] Khung `screens-check` C38 đòi action tên đúng `Count` cho MỌI màn có hàng chip — module có hai hàng chip trên hai tập dữ liệu (M1 Tình trạng, M2 Loại) phải khai `supportActions: Count` cho M1 · LÕI · spec. ⟶ ĐÓNG 2026-12-27 (A-238): lõi đã có từ 7.2.0: C38 nhận `statusChips.countAction` cho module nhiều lưới (03/12).
- [ ] **PMS chuyển sang dùng hàm khoá hàng của lõi** (chủ chung của Kho, Kiểm kê, Chuyển kho, Ca, Ngày hệ thống): lõi đã có `RowLockExtensions.LockRowsAsync` từ bản 7.2.0 (chia sẻ / độc quyền, có thời hạn). Bốn tệp còn tự viết SQL khoá: `StockTransferRepository.Locks.cs`, `StockCountRepository.Locks.cs`, `ShiftRepository.Locks.cs`, `TimeSystemRepository.Locks.cs` · VIBE · BE.
- [→] Khi outbox / inbox của lõi có (A-55): đổi điểm nối `IFolioStockSink` sang EV-05 / EV-06 thật (quy tắc R-12-05-4…19 không đổi) · VIBE · BE. ⟶ chờ lõi: nhóm 1 ở `_contracts/_plan/de-nghi-loi.md`.
- [→] (UI/UX đợt 4, 2026-12-09) NỢ LÕI (ghi nhận, không vá ở PMS): (1) `ct-select-for-api` — dải lỗi dưới ô chồng lên nhãn của hàng ô bên dưới; (2) `ct-select-for-api` kèm… ⟶ chờ lõi: nhóm 8 ở `_contracts/_plan/de-nghi-loi.md`.
- [x] (UI/UX đợt 4, 2026-12-09) Màn Nhập kho đã chụp ui-snap (probe XANH); các hàng lọc M1 / Toàn vẹn đã chụp sau khi đổi lưới · UI · FE (đã xong, ghi để theo dõi). ⟶ ĐÓNG 2026-12-27 (A-238): chính mục này ghi «đã xong».
- [x] 2026-12-13 (lượt ShiftCashMovement): tiêu đề nhóm trong hộp / khối in: `mat-icon` đưa vào TRONG `h3.g-cluster` để cùng dòng với tên (test `form-dialog-ul-sweep` canh), commit ec600b5. Chỉ dòng tiêu đề đã vào git, phần còn lại của lượt sửa trước ở tệp đó vẫn chưa commit. · FIX · FE
- [x] (2026-12-13) Câu thông báo / nhật ký của Kiểm kê, Nhập kho, cổng toàn vẹn kho còn viết số bất biến «1,234.5» — đã chốt đổi kiểu Việt «1.234,5» (StockTransfer decisions #28). XONG: máy chủ `StockTransferRules.FormatQuantity` (nhật ký Nhập kho / Kiểm kê, câu cổng toàn vẹn kho dùng hàm này); Nhập kho FE `sentenceNumber` + câu vượt trần (FE + `StockRules.MsgQuantityTooLarge`). CÒN (module StockCount): câu «Số đếm phải từ 0 đến 9,999,999.999» ở `StockCountRules.MsgCountInvalid` và `stock-count/i18n/{vi,en}.json` · FIX · BE + FE. Phần còn lại của StockCount đã là kiểu Việt (đối chiếu mã 2026-12-14) — xong.
- [x] (2026-12-13) Ô lọc Sản phẩm của M2 sổ biến động và M5 dòng kho tự sinh: đã đổi sang chọn nạp sẵn (`GetFilterOptions`) — xong 2026-12-13 · FIX · BE + FE + spec.
- [x] (2026-12-14) Hộp Nhập kho: máy chủ đã ghi thì không bỏ phản hồi nữa (`dropWriteReply`) — trước đây hộp «bỏ thay đổi» mở / hộp bị đóng lúc đang gửi làm mất câu báo, mã chờ đã khép ⇒ có thể ghi lần hai · FIX · FE.
- [ ] **PMS chuyển sang dùng:** lúc đang lưu nút × vẫn đóng được hộp ⇒ màn phía sau không tải lại. Lõi đã có `[canClose]` trên `g-dialog-header` (có trong bản lõi 7.3.0 PMS đang ghim): trả false khi đang lưu. Chuyển trang (`closeOnNavigation`) thì lõi chưa chặn · FIX · FE.
- [ ] (2026-12-14) M5 gọi `GetFilterOptions` chỉ lấy sản phẩm nhưng máy chủ vẫn đọc người ghi + tra tên: chưa tách vì phải đổi hợp đồng API (tham số / endpoint mới) cho một lượt đọc một lần mỗi vai trò; phần nạp nguyên bản ghi sản phẩm đã đổi sang chiếu cột · VIBE · BE + FE + spec.

## Rà UI / thao tác 2026-12-13 (đã nhìn màn thật: .local/ui-snap/review-ton-kho-*) — DEV DUYỆT 2026-12-13 («ok làm đi, thêm cả nút Nhập và nhập tiếp»); CHỜ phiên «Chuyển kho chuẩn core» xong rồi sửa (trùng tệp stock/)

- [x] M1 «Tồn» ép 3 số lẻ: 96 hiện «96,000» — xong 2026-12-13 (UI-12-01-5) · FIX · FE + spec.
- [x] M2 cột «Nghiệp vụ» + «Chứng từ», chip 4 nhóm — xong 2026-12-13 · VIBE · BE + FE + spec. CÒN để dev cân nhắc: bỏ tab «Dòng kho tự sinh» khi sổ đã đủ thông tin.
- [x] M2 «Ghi lúc» / «Người ghi» hiện mặc định, bỏ «Nguồn» / «Số lượng» / «Loại» khỏi lưới — xong 2026-12-13 · VIBE · FE + spec. (2026-12-14: giờ ghi gộp vào dòng phụ của «Người ghi», decisions #28 chờ dev.)
- [x] M1 nút trang «Nhập kho» — xong 2026-12-13 · VIBE · FE + spec.
- [x] «Nhập và nhập tiếp» giữ kho (đảo UI-12-03-2, dev chốt) — xong 2026-12-13 · VIBE · FE + spec.
- [x] Tab «Kiểm toàn vẹn kho» không còn mã kỹ thuật, bỏ nút «Làm mới» trùng — xong 2026-12-13 · FIX · FE + spec.
- [x] Cột số canh phải ở M1, M2, M5 và lưới Chuyển kho — xong 2026-12-13 · FIX · FE + spec.
- [x] Tiêu đề «Tồn» — xong 2026-12-13 · FIX · FE.
- [x] M2 menu trang «Phiếu kiểm kê» (R-12-02-18) — xong 2026-12-13 · VIBE · FE.
- [→] (2026-12-13) CHỜ DEV: `g-dialog-footer` của lõi không cho đổi nhãn nút «Lưu và thêm mới» và không có khe đặt nút phụ TRƯỚC nút chính — «Nhập và nhập tiếp» đang nằm SAU… ⟶ chờ lõi: nhóm 8 ở `_contracts/_plan/de-nghi-loi.md`.
- [x] (2026-12-14) Nút «Xem giao dịch» hiện cả khi không có Folio/Detail: dev chốt giữ nguyên (decisions #30) · SPEC.
- [x] (2026-12-14) CHỜ DEV (DDL phải duyệt): index cho `StockCountLine.StockMovementId` — sổ biến động đọc số phiếu kiểm kê theo cột này · sql · BE. — 2026-12-14 dev duyệt: `IX_StockCountLine_StockMovementId` (sql-table, EF, script `scripts/sql/2026-12-14_stock-count-line-movement-index.sql`; đã chạy trên CSDL dev `HMS.OPER` 2026-12-14, môi trường khác chưa chạy).
- [x] (2026-12-14) M5 «Dòng kho tự sinh» ở 1366 còn cuộn ngang và ô lọc «Ngày» cắt chữ gợi ý (có từ trước) · VIBE · FE. — xong 2026-12-14 (ô Ngày bản gọn, thu cột, khoá `StockReconciliationV2`; chưa xem trên trình duyệt).
- [ ] (2026-12-14) M1 ô lọc «Tình trạng» còn `#findTpl` tự viết · FIX · FE. (UL21 ở M1 / M7 đã sửa 2026-12-14.)
- [x] (2026-12-13) M1 «Làm mới» không đọc lại ngày hệ thống (R-12-01-19) — có từ trước lượt này · FIX · FE. — xong 2026-12-14.
- [ ] (2026-12-13) `screens-check` C48: M5 cột Số lượng chưa lọc nâng cao được · VIBE · BE + spec (chờ dev cần). (M2 Ghi lúc / Ghi chú đã khai `advancedExclude` 2026-12-14.)
- [x] (2026-12-13) Chưa xem trên trình duyệt: cột / chip / ô lọc mới của M2, liên kết Chứng từ, chân hộp Nhập kho, tab Kiểm toàn vẹn (không chạy `ui-snap` trong lượt) · UI · FE. — đóng 2026-12-14 theo ghi nhận của điều phối (dòng đã cũ).
- [x] (2026-12-16, thấy ở lượt OperationsReport, KHÔNG sửa) Test FE scripts/tests/lot4-dialog-ux.test.mjs đỏ: còn đòi ô «Ngày kiểm» nằm trong g-form-row, trong khi commit 9568609 đã đưa ô vào khe toolbar-actions của lưới · FIX · FE ⟶ ĐÓNG 2026-12-27 (A-238): `lot4-dialog-ux.test.mjs:151` đã đòi ô «Ngày kiểm» ở khe `toolbar-actions`.
- [ ] (review UX 2026-12-24, KHÔNG làm theo dev) Dòng mới thêm lên ĐẦU bảng dòng của Phiếu nhập kho (hiện nối cuối) · VIBE · FE — dev chưa chốt.
- [ ] (review UX 2026-12-24, hỏi dev) Hộp chi tiết Sổ biến động còn dòng «Mã dòng chi tiết giao dịch» (`referenceTransactionItemId`, chỉ dòng tự sinh) — cùng loại Id nội bộ với S1c; chưa bỏ vì ngoài danh sách · VIBE · FE.
- [x] (review UX 2026-12-24, KHÔNG làm — app cố định tiếng Việt) Nhãn dựng bằng `translate.instant` chưa dựng lại khi đổi ngôn ngữ · VIBE · FE. ⟶ ĐÓNG 2026-12-27 (A-238): A-237 (14): PMS chỉ chạy tiếng Việt, chưa làm nút đổi ngôn ngữ. Khi nào mở nút đó thì xem mục «dựng lại nhãn» ở sổ Reservation.
