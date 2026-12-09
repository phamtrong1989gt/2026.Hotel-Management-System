# Backlog — Declaration

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

- [ ] Nối bên nhận EV-03 (`ReservationRoomCheckedInEvent`), EV-19 (`ReservationGuestChangedEvent`), EV-29 (`CustomerIdentityChangedEvent`), EV-04/08/20/25/27/28 qua `DeclarationRefresher` khi có outbox / inbox của lõi (A-55) hoặc khi dev chốt cho chạy đồng bộ có cô lập lỗi (decisions #9); EV-25 cần thêm nhánh `CheckinRevertedAt` + tiền tố «Cần huỷ khai báo; » (R-07-01-31, 32) · VIBE · BE.
- [ ] F-07-06: cài `IStayDeclarationPersonalDataHandler` (EV-24 dọn bốn cột / `ErasureRequestedAt` / xoá file lô; EV-30 đổi `CustomerId` hoặc hết hiệu lực) + kiểm GATE-11 (R-07-06-16…19) + tác vụ nền K50 (R-07-06-20) — khi #20 Customer đợt 2 xong, KHÔNG sửa tệp Customer* lúc này (DEV CHỐT 3) · VIBE · BE.
- [x] GATE-06 «sửa ngày hệ thống» (R-07-01-47, 48): ĐÃ NỐI 2026-12-01 (A-138 (1), lượt sửa #24 đợt 3) — tệp MỚI `Application/DeclarationSetDateCheck.cs` đăng ký GATE-06 (`NightAuditGate.Reopen`), chỉ chạy khi `Operation = SetDate` (Mở lại ngày ⇒ đạt), vướng Chặn `KHAI_BAO_CO_DU_LIEU` nhóm theo đơn (decisions #10 sửa lại).
- [ ] VW-15 công bố cho MOD-15 (R-07-01-46) khi #46…#48 cần · VIBE · BE.
- [ ] Tác vụ nền xoá file hết hạn mỗi 5 phút (R-07-02-16) ở Worker H4; hiện làm lười khi mở lưới lô / tải file (decisions #11) · VIBE · BE.
- [ ] Khoá con «RequestId#số lô» cho lệnh xuất nhiều lô (R-07-02-21; decisions #13) · VIBE · BE.
- [ ] Khối đầu tệp Excel F-07-07 (tên / địa chỉ / MST khách sạn, tiêu đề, người lập, chữ ký — R-07-07-28): `IExportService.ExportRowsAsync` của lõi chỉ đổ bảng; cần mẫu `export.xlsx` vẽ sẵn hoặc lõi hỗ trợ khối đầu · LÕI · BE.
- [ ] FE lượt 2: tab M1…M16 + hộp; UI/UX màn phức tạp HOÃN (DEV CHỐT 7) · VIBE · FE.
- [ ] Mở rộng `CK_StayDeclaration_ErrorCode` thêm `KY_TU_KHONG_HOP_LE` (script `/migrate`, mode sql) rồi đổi `ErrorCode` của hồ sơ có ký tự không hợp lệ XML (hiện ghi LOI_TAO_FILE + Detail KY_TU_KHONG_HOP_LE — decisions #17) · SPEC · sql/BE.
- [ ] NA-05 / NA-31: ≤ 200 dòng chi tiết nhóm theo đơn (R-07-04-22, 25) khi khuôn `NightAuditIssue` có dòng chi tiết con (GAP lõi PMS #24) · VIBE · BE.
- [ ] FE M16: bỏ cờ `logViewNext` / `LogView` (máy chủ tự ghi nhật ký khi PageIndex ≤ 1 — A-130 mục 3) · VIBE · FE.
