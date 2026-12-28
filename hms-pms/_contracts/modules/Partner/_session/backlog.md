# Backlog — Partner

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

`[→]` = việc theo dõi ở nơi khác: sổ của module chủ, hoặc nhóm đề nghị lõi ở [de-nghi-loi.md](../../../_plan/de-nghi-loi.md).

- [ ] Tra cứu mã số thuế (R-03-02-14…16): chờ chọn dịch vụ ngoài (R-03-02-36) · VIBE · BE/FE
- [→] Đọc chéo khách sạn có phân trang ở CSDL (hiện `GetAllFromHotelAsync` tải hết tập khớp bộ lọc rồi cắt trang; từ 2026-12-03 có trần 1000 dòng ⇒ báo «lọc hẹp hơn», nhưng… ⟶ theo dõi ở mục «máy chủ vẫn nhận hotelId» của sổ này (nếu dev gỡ đọc chéo thì mục này hết).
- [ ] **PMS chuyển sang dùng:** nhập Excel — lõi đã có mức cảnh báo riêng cho dòng hợp lệ từ 7.2.0 (`Warning` / `Warned`); module đang nối câu cảnh báo vào `Message` · VIBE · BE/FE
- [→] `CatalogImportBase.WithDuplicateCheck` ghi nhớ giá trị của cả dòng bị loại vì lỗi khác ⇒ lượt Kiểm tra lệch lượt Nhập · LÕI · BE ⟶ chờ lõi: nhóm 9 ở `_contracts/_plan/de-nghi-loi.md`.
- [x] Từ giai đoạn phân quyền theo khách sạn: kiểm vai trò ở khách sạn nguồn trước khi đọc chéo (A-84) · FIX · BE ⟶ ĐÓNG 2026-12-28 (A-243, decisions #39).
- [→] Khung chưa có kiểu ô lưới HAI DÒNG («Mã / MST») — module vẽ bằng `[content]` · LÕI · FE ⟶ chờ lõi: nhóm 15 ở `_contracts/_plan/de-nghi-loi.md`.
- [→] Nút tác vụ trên dòng chưa có trạng thái khoá (chỉ ẩn / hiện) — chế độ chỉ đọc phải ẩn nút Sửa · LÕI · FE ⟶ chờ lõi: nhóm 15 ở `_contracts/_plan/de-nghi-loi.md`.
- [x] `ct-field type="select-api"` chưa nhận danh sách ban đầu — module dùng thẳng `ct-select-for-api` · LÕI · FE ⟶ ĐÓNG 2026-12-27 (A-238): lõi đã có từ 7.2.3: `ct-field type="select-api"` nhận `filteredOptions`, `placeholder`, `loadInitial`. Ô đang dùng thẳng `ct-select-for-api` vẫn đúng, đổi khi sửa hộp.
- [→] Lõi: cột lưới không khai `width` (vd cột Tên) bị ép về ~0px khi tổng các cột còn lại đã ≥ bề ngang khung (Partner / PartnerGroup / Floor / RoomType / AdvancedNote đều… ⟶ chờ lõi: nhóm 15 ở `_contracts/_plan/de-nghi-loi.md`.
- [ ] **Đọc chéo khách sạn ở Đối tác và Nhóm đối tác** — dev 2026-12-28 (A-243): GIỮ, chỉ cho khách sạn người dùng có vai trò (decisions #39). Còn theo dõi các mục kéo theo: phân trang ở CSDL, thứ tự chữ có dấu, trần 1000 dòng. Ghi chép trước khi chốt:  (chủ chung của sáu mục): màn không còn xem khách sạn khác từ 2026-12-11 nhưng máy chủ vẫn nhận `hotelId` (SearchPaged / Count / SearchHotels đọc chéo). Đề nghị: gỡ ở máy chủ; gỡ xong thì các mục phân trang đọc chéo, thứ tự chữ có dấu, trần 1000 dòng của Partner và PartnerGroup hết luôn. Riêng Khách hàng còn hộp «Sao chép khách từ khách sạn khác» nên không gỡ · BE
