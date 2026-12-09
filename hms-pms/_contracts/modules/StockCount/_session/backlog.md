# Backlog — StockCount

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

- [x] FE 6 màn M1–M6 + hộp xác nhận + nối lối «Kiểm kê» của màn tồn kho #38 · VIBE · FE — xong 2026-12-01 (nợ UI/UX: `ui-debt.md`).
- [ ] Khung `child-grid` chưa có ô nhập số tại chỗ (UI-12-04-2: Số đếm / Ghi chú dòng nhập trong lưới, lưu theo trang) — cần ngoại lệ có tên cho «lưới có ô nhập» · LÕI · FE.
- [ ] `IStockService` (#38) chưa có hàm ghi dòng Điều chỉnh công khai — #39 ghi qua `IStockMovementRepository` + `IStockTransferRowLock` (cùng đường K57) · VIBE · BE (module Stock).
- [ ] Lõi chưa có hàm khoá hàng dùng chung — #39 lặp khuôn `StockTransferRepository.Locks.cs` ở `StockCountRepository.Locks.cs` · LÕI · BE.
- [ ] Probe r84 đọc quyền theo MỘT controller / spec — endpoint gác bằng controller khác (`SetThreshold` ⇒ `StockSetting/Edit`) không được kiểm RA3 · LÕI · spec.
- [ ] Gửi lại cùng RequestId sau khi lệnh nhiều giao dịch đứt giữa chừng ⇒ ERR-STATE thay vì chạy tiếp (decisions #15) · FIX · BE — điều phối chốt giữ (2026-12-01).
- [ ] `ct-money` của lõi nên chuyển tiếp NG_VALIDATORS khi dùng `[ngModel]` / `[formControl]` trên thẻ (hiện chỉ chế độ `[options]` mang lỗi `moneyInput`) — #39 đã chuyển ô Số đếm sang FormGroup + ControlOptions · LÕI · FE.
- [ ] Ghi chú cấp quyền cho quản trị: vai trò có `StockCount/Edit` không kèm `Stock/Index` nếu muốn đếm mù có hiệu lực (A-139 (5)) · VIBE · tài liệu.
