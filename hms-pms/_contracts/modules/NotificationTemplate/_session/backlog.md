# Backlog — NotificationTemplate

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

`[→]` = việc theo dõi ở nơi khác: sổ của module chủ, hoặc nhóm đề nghị lõi ở [de-nghi-loi.md](../../../_plan/de-nghi-loi.md).

- [x] Khách sạn mới tự nạp 17 mẫu (EV-18) — ĐÃ CÓ theo A-107 (HotelDefaultsHotelCreatedHandler, đồng bộ trong giao dịch tạo khách sạn); cập nhật 2026-12-01 (A-140).
- [ ] UI/UX M2: ô chọn Loại có đầu nhóm, khung xem trước cạnh ô nội dung (UI-14-01-5 phương án khác) — SPEC · FE · HOÃN (A-101).
- [→] LÕI (đề xuất, không tự vá): ô chọn kho cục bộ có đầu nhóm; ô lưới hai dòng (tên + mã nhỏ bên dưới). ⟶ chờ lõi: nhóm 15 ở `_contracts/_plan/de-nghi-loi.md`.
- [ ] #43 khi ghi quy tắc (tạo / bật / đổi mẫu): kiểm mẫu đang hoạt động TRONG giao dịch ghi — chiều ngược của phép kiểm R-14-01-13 / -37 — VIBE · BE (module #43).
- [ ] Lõi đã có nhãn riêng cho ô lọc bool (`trueLabel` / `falseLabel`, 7.2.0): PMS chuyển ô lọc trạng thái sang «Hoạt động / Ngừng hoạt động». Còn thiếu ở lõi: lô từng dòng có điểm kiểm trong giao dịch cho CẢ LÔ (nhóm 10 ở `_contracts/_plan/de-nghi-loi.md`) · VIBE + LÕI
- [ ] Ghi nợ A-140: chưa kiểm độ dài tin SMS SAU khi điền biến (chỉ kiểm mẫu, `NotificationTemplateRules.SmsBodyMaxLength`). Phần thoát HTML đã xong (`NotificationContentBuilder.cs:57`) · VIBE · BE
- [x] [framework] (A-140 review — điều phối chuyển lõi, KHÔNG tự vá): lô Atomic có ValidateInTransaction ném lỗi (deadlock 1205) ⇒ BatchActionExecutor ghi lỗi gốc Id 0 (mang câu MapFailure) + ATOMIC_ROLLBACK cho từng dòng; hộp kết quả lô hiện một dòng «Id 0» không gắn bản ghi nào. Đề xuất: lỗi gốc hiện ở phần tóm tắt, không thành dòng · LÕI · BE+FE. ⟶ ĐÓNG 2026-12-27 (A-238): lõi đã có từ 7.2.3: lỗi cấp lô nằm ở `BatchError`, không còn thành dòng «Id 0».
- [x] UI/UX đợt 5 (2026-12-09): bỏ « *» gõ tay; ba nhóm, công tắc xuống «Tuỳ chọn khác»; cột Loại thông báo 340px — decisions #31.
- [→] LÕI (đề xuất, đợt 5, bằng chứng ui-snap 20261209-1648): `requiredWithMessage` / khoá `required` mang `messageKey` KHÔNG hiện trên ô chữ / ô số (ct-textbox, ct-textarea… ⟶ chờ lõi: nhóm 8 ở `_contracts/_plan/de-nghi-loi.md`.
- [x] 2026-12-13 (lượt ShiftCashMovement): tiêu đề nhóm trong hộp / khối in: `mat-icon` đưa vào TRONG `h3.g-cluster` để cùng dòng với tên (test `form-dialog-ul-sweep` canh), commit ec600b5. Chỉ dòng tiêu đề đã vào git, phần còn lại của lượt sửa trước ở tệp đó vẫn chưa commit. · FIX · FE
- [x] 2026-12-15 (lượt Chuyển kho): `FE/scripts/tests/lot5-ui-ux.test.mjs` đòi `params.max` là số, đỏ từ 607f7b2 (câu lỗi viết số kiểu Việt Nam nên `max` là chữ) — đã sửa kỳ vọng trong bài kiểm, mã không đổi.
