# Decisions — HotelServiceBinding

Quyết định và mặc định đã chọn (kể cả mặc định AI tự chọn khi sinh / vibe) để KHÔNG hỏi lại. Trạng thái (cột cuối, bắt đầu bằng MỘT trong): `đã chốt YYYY-MM-DD` · `mặc định theo luật {R…}` (AI áp luật hiện có, không có lựa chọn thật) · `GAP khung — đã báo _pending/{slug}` (từ vựng/tài liệu không diễn đạt được, đã làm phương án gần nhất trong khung) · `chờ coder chốt — nghiệp vụ: <lý do>` (**CHỈ** quyết định đổi dữ liệu thấy được / quyền / luồng; `resume.md` chỉ đếm loại này) · `đã đổi`.

| # | Quyết định / mặc định | Lý do | Phương án khác | Trạng thái |
|---|---|---|---|---|
| 1 | Module riêng (xem Decisions #1 của module Service) | menu / quyền riêng; R35 | gộp vào Service | chờ coder chốt — nghiệp vụ: cấu trúc quyền |
| 2 | `hotelId` client gửi chỉ là LỰA CHỌN: máy chủ kiểm thuộc tập được phép (= khách sạn của vai trò), khác ⇒ `RecordViolation(HotelAccessDeniedException)` ⇒ 403; bản ghi luôn mang `HotelId` của ngữ cảnh | A-88, A-84; prep-prompt mục 2 | tin `hotelId` của client | đã chốt 2026-11-22 |
| 3 | Gán và Đổi là MỘT action `SaveBinding` (quyền `Edit`); Bỏ gán là `DeleteBinding` (quyền `Delete`) | số action ≤ 15; R67 | tách Gán / Đổi | mặc định theo luật R67 |
| 4 | Khoá tổ hợp `(HotelId, BindingCode)` — không dùng hàm theo Id của repository; nhật ký ghi Id đối tượng 0 + mã gán trong chữ | DDL; R69 (Id nhật ký `0`) | thêm cột Id | mặc định theo luật R69 |
