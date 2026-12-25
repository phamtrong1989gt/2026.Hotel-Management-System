# Backlog — Partner

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

- [ ] Tra cứu mã số thuế (R-03-02-14…16): chờ chọn dịch vụ ngoài (R-03-02-36) · VIBE · BE/FE
- [ ] Đọc chéo khách sạn có phân trang ở CSDL (hiện `GetAllFromHotelAsync` tải hết tập khớp bộ lọc rồi cắt trang; từ 2026-12-03 có trần 1000 dòng ⇒ báo «lọc hẹp hơn», nhưng vẫn nạp cả tập trước khi so trần — cần hàm `Take` / `Count` đọc chéo ở lớp nền HotelScope, ngoài module) · LÕI/module · BE
- [ ] Khung nhập Excel chưa có mức CẢNH BÁO riêng cho dòng hợp lệ (module nối vào `Message`) · LÕI · BE/FE
- [ ] `CatalogImportBase.WithDuplicateCheck` ghi nhớ giá trị của cả dòng bị loại vì lỗi khác ⇒ lượt Kiểm tra lệch lượt Nhập · LÕI · BE
- [ ] Từ giai đoạn phân quyền theo khách sạn: kiểm vai trò ở khách sạn nguồn trước khi đọc chéo (A-84) · FIX · BE
- [ ] Khung chưa có kiểu ô lưới HAI DÒNG («Mã / MST») — module vẽ bằng `[content]` · LÕI · FE
- [ ] Nút tác vụ trên dòng chưa có trạng thái khoá (chỉ ẩn / hiện) — chế độ chỉ đọc phải ẩn nút Sửa · LÕI · FE
- [ ] `ct-field type="select-api"` chưa nhận danh sách ban đầu — module dùng thẳng `ct-select-for-api` · LÕI · FE
- [ ] Lõi: cột lưới không khai `width` (vd cột Tên) bị ép về ~0px khi tổng các cột còn lại đã ≥ bề ngang khung (Partner / PartnerGroup / Floor / RoomType / AdvancedNote đều gặp ở 1366px; đã chữa ở PMS bằng độ rộng riêng + xuống dòng) — đề nghị lõi đặt độ rộng tối thiểu cho cột chữ · LÕI · FE
- [ ] (2026-12-11) Màn không còn xem khách sạn khác nhưng máy chủ vẫn nhận `hotelId` (SearchPaged / Count / SearchHotels đọc chéo) — dev quyết giữ hay gỡ; gỡ thì đóng luôn các mục đọc chéo ở trên · BE
