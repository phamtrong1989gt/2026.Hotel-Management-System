# Decisions — RoomConnection

Quyết định và mặc định đã chọn (kể cả mặc định AI tự chọn khi sinh / vibe) để KHÔNG hỏi lại. Trạng thái (cột cuối, bắt đầu bằng MỘT trong): `đã chốt YYYY-MM-DD` · `mặc định theo luật {R…}` (AI áp luật hiện có, không có lựa chọn thật) · `GAP khung — đã báo _pending/{slug}` (từ vựng/tài liệu không diễn đạt được, đã làm phương án gần nhất trong khung) · `chờ coder chốt — nghiệp vụ: <lý do>` (**CHỈ** quyết định đổi dữ liệu thấy được / quyền / luồng; `resume.md` chỉ đếm loại này) · `đã đổi`.

| # | Quyết định / mặc định | Lý do | Phương án khác | Trạng thái |
|---|---|---|---|---|
| 1 | Controller RIÊNG `RoomConnection` (Quản lý khách sạn), 4 endpoint; KHÔNG route / menu FE — khối nằm trong hộp Sửa phòng | prep-prompt Room DEV CHỐT mục 1; A-90 mục 1; R35 | gộp vào RoomController | đã chốt 2026-11-22 |
| 2 | Phạm vi khách sạn THỪA HƯỞNG từ `Room` (bảng không `HotelId`): dịch vụ nạp CẢ HAI phòng bằng `IRoomRepository.GetByIdAsync` (có phạm vi) — khách sạn khác ⇒ 403; repository thường `RoutedEntityRepository` | R-02-07-4; conventions §3 (H1) | thêm cột `HotelId` vào bảng nối (lệch DDL) | mặc định theo luật R-02-07-4 |
| 3 | Cặp lưu `RoomId` = min, `ConnectedRoomId` = max; kiểm trùng theo CẢ HAI chiều; xoá nhận hai Id thứ tự bất kỳ; đọc theo phòng X tra hai cột rồi đảo về phía người dùng (`RoomId` = phòng đang mở, `OtherRoomId`) | R-02-07-1/2/9 | — | mặc định theo luật R-02-07-1 |
| 4 | Ô chọn phòng phân trang + đếm ở máy chủ (mặc định 50, tối đa 100): chỉ phòng đang Sử dụng, khác chính nó, chưa nối; `GetByRoom` KHÔNG phân trang [AI-PROPOSED: một phòng ít khi quá vài cặp] | R-02-07-11 (DC-14); R88 v2 áp cho con 1-N dạng lưới lớn | phân trang cả `GetByRoom` | mặc định theo luật R-02-07-11 |
| 5 | Nhật ký ghi theo PHÒNG ĐANG MỞ (đối tượng «Room», Id = phòng) — bảng nối không có `Id`; câu «Thêm / Gỡ phòng thông nhau: …»; KHÔNG sự kiện | R-02-07-10; AppLogObjectIdRulesTests (LOG-01) | Id 0 như HotelServiceBinding | mặc định theo luật R-02-07-10 |
| 6 | Quyền: `Index` (xem + ô chọn) · `Edit` (thêm) · `Delete` (gỡ); script `2026-11-22_sso-073_room.sql` đăng ký chức năng ẨN (IsShow = 0, RouterLink rỗng) dưới «Cấu hình khách sạn» | R67/R73; khuôn đăng ký bắt buộc mỗi controller thuộc một nhóm | menu riêng | GAP khung — đã báo _pending/sso-register-controller-an (điều phối ghi — xem báo cáo GAPS) |
