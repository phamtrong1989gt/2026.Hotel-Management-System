# Backlog — Shift

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

- [ ] F-10-07 (cổng chặn, mốc đóng ngày; EV-10 / EV-11; M18) — đợt 2 sau #24 đợt 2 và hộp sự kiện lõi (A-55) · SPEC · BE+FE
- [ ] #27 (F-10-08) nối khoản Nộp két / Chi tiền mặt vào `ShiftCashMovement` và bảng khoản ở màn Đóng ca · VIBE · BE+FE
- [ ] #31 Folio thay `TransactionCashReader` (ghi `Transaction.ShiftId`) · VIBE · BE
- [ ] Migration thêm `ShiftId` / `CountedCash` vào `CommandRequest` (R-10-02-35) hoặc xác nhận lưu trong ResultJson · LÕI · BE
