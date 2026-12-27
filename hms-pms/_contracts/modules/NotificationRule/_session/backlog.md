# Backlog — NotificationRule

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

`[→]` = việc theo dõi ở nơi khác: sổ của module chủ, hoặc nhóm đề nghị lõi ở [de-nghi-loi.md](../../../_plan/de-nghi-loi.md).

- [→] Đợt 2: xử lý sự kiện R-14-02-31…71 (người nhận, đồng ý, vùng đệm `NotificationBatchItem`, gộp lô) — VIBE · BE · HOÃN (A-102), chờ #28, #34, #45 và hộp sự kiện của lõi… ⟶ chờ lõi: nhóm 1 ở `_contracts/_plan/de-nghi-loi.md`.
- [x] Khách sạn mới tự nạp 17 quy tắc (EV-18) — ĐÃ CÓ theo A-107 (HotelDefaultsHotelCreatedHandler); cập nhật 2026-12-01 (A-140).
- [ ] UI/UX M2: ô chọn Loại có đầu nhóm, Mẫu có tìm, ghi chú khoá — SPEC · FE · HOÃN (A-102), xem ui-debt.md.
- [x] LÕI (đề xuất): gate `UI-07` (`check-ui-rules.mjs`) chưa nhận `cellTime()` ở `col('xxxTime')` — đang dùng cột chữ phụ `sendAtText`. ⟶ ĐÓNG 2026-12-27 (A-238): cổng UI-07 của lõi đã nhận `cellTime()`.
- [ ] Lõi đã có nhãn riêng cho ô lọc bool (`trueLabel` / `falseLabel`, 7.2.0): PMS chuyển sang dùng. Còn thiếu ở lõi: `select-api` phụ thuộc HAI ô (Loại + Kênh) — nhóm 7 ở `_contracts/_plan/de-nghi-loi.md` · VIBE + LÕI
- [ ] Kiểm tay trên trình duyệt: hộp M2 (điền sẵn số nhắc / giờ, khoá ô, hộp cảnh báo), Bật hàng loạt có cảnh báo, dòng đăng ký (chưa có dòng nào ở giai đoạn 1).
- [ ] A-140 review (decisions #17 giữ): mốc ExpectedUpdatedDate lấy từ bản VỪA ĐỌC LẠI nên ô người dùng ĐÃ CHẠM thắng thay đổi của người khác ở CÙNG ô (ô chưa chạm lấy giá trị mới — bài học #20). Khi cần phát hiện xung đột cùng ô: gửi thêm mốc lúc mở hộp, ô đã chạm mà bản đọc lại khác bản lúc mở ⇒ hỏi người dùng · VIBE · FE+BE.
- [x] UI/UX đợt 5 (2026-12-09): bỏ « *» gõ tay; Loại · Kênh · Mẫu một hàng; công tắc xuống «Tuỳ chọn khác»; cột 340px — decisions #21.
- [→] LÕI (đề xuất, đợt 5): `ct-select-for-api` — dải lỗi dưới ô có thể đè nhãn của hàng kế tiếp khi ô Mẫu báo lỗi; chưa vá ở PMS (không chạm lõi). ⟶ chờ lõi: nhóm 8 ở `_contracts/_plan/de-nghi-loi.md`.
- [→] LÕI (đề xuất, đợt 5, bằng chứng ui-snap 20261209-1648): `requiredWithMessage` / khoá `required` mang `messageKey` KHÔNG hiện trên ô chữ / ô số (ct-textbox, ct-textarea… ⟶ chờ lõi: nhóm 8 ở `_contracts/_plan/de-nghi-loi.md`.
- [x] 2026-12-13 (lượt ShiftCashMovement): tiêu đề nhóm trong hộp / khối in: `mat-icon` đưa vào TRONG `h3.g-cluster` để cùng dòng với tên (test `form-dialog-ul-sweep` canh), commit ec600b5. Chỉ dòng tiêu đề đã vào git, phần còn lại của lượt sửa trước ở tệp đó vẫn chưa commit. · FIX · FE
