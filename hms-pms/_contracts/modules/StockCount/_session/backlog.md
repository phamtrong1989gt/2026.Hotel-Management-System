# Backlog — StockCount

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

`[→]` = việc theo dõi ở nơi khác: sổ của module chủ, hoặc nhóm đề nghị lõi ở [de-nghi-loi.md](../../../_plan/de-nghi-loi.md).

- [x] FE 6 màn M1–M6 + hộp xác nhận + nối lối «Kiểm kê» của màn tồn kho #38 · VIBE · FE — xong 2026-12-01 (nợ UI/UX: `ui-debt.md`).
- [→] Khung `child-grid` chưa có ô nhập số tại chỗ (UI-12-04-2: Số đếm / Ghi chú dòng nhập trong lưới, lưu theo trang) — cần ngoại lệ có tên cho «lưới có ô nhập» · LÕI · FE. ⟶ chờ lõi: nhóm 12 ở `_contracts/_plan/de-nghi-loi.md`.
- [ ] `IStockService` (#38) chưa có hàm ghi dòng Điều chỉnh công khai — #39 ghi qua `IStockMovementRepository` + `IStockTransferRowLock` (cùng đường K57) · VIBE · BE (module Stock).
- [→] Lõi chưa có hàm khoá hàng dùng chung — #39 lặp khuôn `StockTransferRepository.Locks.cs` ở `StockCountRepository.Locks.cs` · LÕI · BE. ⟶ theo dõi ở sổ Stock, mục «chuyển sang dùng hàm khoá hàng của lõi» (lõi đã có từ 7.2.0).
- [→] Probe r84 đọc quyền theo MỘT controller / spec — endpoint gác bằng controller khác (`SetThreshold` ⇒ `StockSetting/Edit`) không được kiểm RA3 · LÕI · spec. ⟶ chờ lõi: nhóm 12 ở `_contracts/_plan/de-nghi-loi.md`.
- [ ] Gửi lại cùng RequestId sau khi lệnh nhiều giao dịch đứt giữa chừng ⇒ ERR-STATE thay vì chạy tiếp (decisions #15) · FIX · BE — điều phối chốt giữ (2026-12-01).
- [x] `ct-money` của lõi nên chuyển tiếp NG_VALIDATORS khi dùng `[ngModel]` / `[formControl]` trên thẻ (hiện chỉ chế độ `[options]` mang lỗi `moneyInput`) — #39 đã chuyển ô Số đếm sang FormGroup + ControlOptions · LÕI · FE. ⟶ ĐÓNG 2026-12-27 (A-238): lõi đã có từ 7.2.3: `ct-money` khai `NG_VALIDATORS` nên lỗi `moneyInput` tới được `[formControl]`. Ô Số đếm đang chạy đúng, không phải đổi.
- [ ] Ghi chú cấp quyền cho quản trị: vai trò có `StockCount/Edit` không kèm `Stock/Index` nếu muốn đếm mù có hiệu lực (A-139 (5)) · VIBE · tài liệu.
- [ ] (UI/UX đợt 4, 2026-12-09) Chưa mở thật để chụp trên dev (không có dữ liệu phiếu): hộp Duyệt / Từ chối, hộp Đặt ngưỡng, form phiếu kiểm kê 3xl — chỉ có test nối dây (`lot4-dialog-ux.test.mjs`); hộp Lập phiếu đã chụp, probe XANH · UI · FE.

## Rà UI / thao tác 2026-12-13 (đọc mã, CHƯA nhìn màn thật) — đã áp 2026-12-14

- [x] Mở phiếu Chờ duyệt từ danh sách chính không có Duyệt / Từ chối (đề xuất gộp M4 vào M1, mở hộp theo trạng thái) · VIBE · FE + spec.
- [x] M3 không hiện lý do từ chối / ghi chú duyệt · FIX · FE.
- [x] M5 thiếu cột Ghi chú dòng, không đánh dấu dòng vượt ngưỡng · FIX · FE.
- [x] Phiếu Đã ghi / Từ chối: M5 ba cột «—»; `difference` (lệch đã ghi) không màn nào hiện · FIX · FE.
- [x] «Ghi phiếu» khoá không nói lý do, không có «đã đếm x/y»; `missingCountLineCount` cũ sau lưu ngầm · FIX · FE.
- [x] M3 / M5 dùng lớp không tồn tại (`g-table`, `g-grid--sidebar`, `g-row--warn`) ⇒ chuyển `g-simple-table dense` (trả UI-39-1, UI-39-4) · FIX · FE.
- [x] M3 nạp lại cả thân hộp bằng skeleton sau mỗi lệnh, mất vị trí cuộn · FIX · FE.
- [x] Trạng thái trong hộp là chữ trơn (không dùng `cell` của lưới); khối thông tin lặp Số phiếu / Kho · VIBE · FE.
- [ ] M1 / M4: ô lọc Kho tự viết `#findTpl`; `width` tay (UL27 ×2), cột hành động giãn; máy chủ không lọc qua `SearchBuilder`; hai màn cùng tiêu đề · VIBE · FE + BE.
- [x] Câu máy chủ lộ «NA-27», «core» (`MsgSecondPersonGuide`, `MsgSecondPersonReminder`) · FIX · BE.
- [x] Đếm mù: ẩn cột toàn «—»; CTA «Thêm mọi sản phẩm» ở khung rỗng; thêm theo mã sản phẩm; Enter nhảy ô kế; lọc «Chưa đếm» (cần tham số BE) · VIBE · FE + BE.
- [x] Bỏ dòng không hỏi (mất số đã đếm) · VIBE · FE.
- [→] Cổng `check:controls` chỉ bắt `g-table-lite` viết tay, không bắt lớp `g-table` · LÕI · FE. ⟶ chờ lõi: nhóm 12 ở `_contracts/_plan/de-nghi-loi.md`.

## Còn lại sau lượt áp 2026-12-14

- [ ] Phiếu Đã ghi: dòng ghi lệch 0 vẫn có thể mang dấu «Vượt ngưỡng» (cờ theo lệch dự kiến lúc gửi) · nghiệp vụ, chỉ làm khi dev yêu cầu.
- [ ] `SearchReview` / `CountReview` FE không gọi nữa — giữ hay bỏ (contract) · VIBE · BE + spec.
- [ ] Lọc «Có lệch» / «Vượt ngưỡng» đọc mọi dòng của phiếu (≤ 1.000) rồi lọc theo Id; chưa đo trên SQL Server thật · PERF · BE.
- [ ] Cột Kết quả ở màn xem xét theo đầu phiếu + trang đang xem: dòng lỗi còn «Chưa ghi» ở trang sau chỉ lộ khi mở trang đó · FIX · BE (trả số dòng có câu lỗi).
- [ ] Mô tả controller ẩn `StockSetting` trong `sso-113` còn ghi «mở từ màn duyệt phiếu» · tài liệu · SQL (không đáng chạy riêng).
- [ ] Chưa thao tác thật các nút ghi trên trình duyệt (ảnh `ui-snap` chỉ mở màn).
- [ ] (review UX 2026-12-24, KHÔNG làm theo dev) Enter ở dòng CUỐI một trang của màn đếm sang trang kế · VIBE · FE — dev chưa chốt.
- [ ] (review UX 2026-12-24, KHÔNG làm theo dev) Màn duyệt kiểm kê: thêm chữ cạnh icon cảnh báo «tồn đã đổi» (hiện chỉ icon + tooltip) · VIBE · FE — dev chưa chốt.
- [x] (review UX 2026-12-24, KHÔNG làm — app cố định tiếng Việt) Nhãn dựng bằng `translate.instant` chưa dựng lại khi đổi ngôn ngữ · VIBE · FE. ⟶ ĐÓNG 2026-12-27 (A-238): A-237 (14): PMS chỉ chạy tiếng Việt, chưa làm nút đổi ngôn ngữ. Khi nào mở nút đó thì xem mục «dựng lại nhãn» ở sổ Reservation.
