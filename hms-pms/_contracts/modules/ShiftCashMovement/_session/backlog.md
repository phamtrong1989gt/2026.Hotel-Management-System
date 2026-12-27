# Backlog — ShiftCashMovement

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

- [ ] Khoá TX-14 (HOLDLOCK TimeSystem → XLOCK Shift) chưa thử trọn trên SQL Server thật — test dùng khoá giả ghi thứ tự. Khoá ngày hệ thống ĐÃ thử trên SQL Server thật (2026-12-27, A-238: `Tests/App.Tests.PMS/SqlServer/`). CÒN: khoá dòng ca · FIX · BE
- [ ] Màn Đóng ca (#26) chưa liệt kê khoản của ca ngay ở hộp Đóng ca (backlog #26) — ngoài F-10-08 · VIBE · FE
- [ ] **[FE] Chưa nhìn bằng mắt trên dev:** nút lấy phần vượt tiền đầu ca; hộp Xác nhận / Từ chối; cảnh báo vượt hạn mức với hạn mức THẬT đặt ở «Tham số ca» (ảnh 2026-12-13 gán tạm 1.000.000 trong trình duyệt vì khách sạn mẫu chưa đặt). Đã chụp 2026-12-13: hộp Nộp, Chi, huỷ, xem, «Chi chờ xác nhận», dòng «Còn lại», khung vượt tiền trong két, khung vượt hạn mức · VIBE · FE
- [ ] Người duyệt khoản Chi phải vào được trang «Ca làm việc» (trang «Nộp quỹ và chi tiền mặt» đã ẩn khỏi menu — sso-123); vai trò chỉ có quyền ShiftCashMovement thì không còn lối vào · VIBE · BE/SSO
- [x] **[LÕI] Cổng `fe-layout-lint` UL24 gợi ý khuôn làm icon rớt dòng** — câu lỗi bảo đặt `mat-icon` + `h3` trong `.g-fg__head`, mà `_form-groups.scss` cho `.g-fg__head` xếp DỌC. Khuôn đúng (doc-v3 form-groups): icon NẰM TRONG `h3.g-cluster`. Cổng nên đổi câu gợi ý và bắt `mat-icon` là con trực tiếp của `.g-fg__head`. PMS đã sửa 26 chỗ và có test canh (`form-dialog-ul-sweep`) · LÕI · tools — ĐÃ có phiếu `_bmad/_pending/2026-12-13_PMS_ul24-goi-y-khuon-lam-icon-tieu-de-nhom-rot-dong.prompt.md` (chờ `/pending`) ⟶ ĐÓNG 2026-12-27 (A-238): lõi đã sửa câu gợi ý của cổng UL24 (phiếu 13/12 đã xong).
- [ ] (dev 2026-12-24 chốt review UX, chưa làm) Khoá i18n `id` / `columns.id` («Mã khoản») còn trong vi.json / en.json nhưng không dùng nữa — dọn ở lượt có sửa bundle · FE
