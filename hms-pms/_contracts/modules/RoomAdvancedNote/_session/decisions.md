# Decisions — RoomAdvancedNote

Quyết định và mặc định đã chọn (kể cả mặc định AI tự chọn khi sinh / vibe) để KHÔNG hỏi lại. Trạng thái (cột cuối, bắt đầu bằng MỘT trong): `đã chốt YYYY-MM-DD` · `mặc định theo luật {R…}` (AI áp luật hiện có, không có lựa chọn thật) · `GAP khung — đã báo _pending/{slug}` (từ vựng/tài liệu không diễn đạt được, đã làm phương án gần nhất trong khung) · `chờ coder chốt — nghiệp vụ: <lý do>` (**CHỈ** quyết định đổi dữ liệu thấy được / quyền / luồng; `resume.md` chỉ đếm loại này) · `đã đổi`.

| # | Quyết định / mặc định | Lý do | Phương án khác | Trạng thái |
|---|---|---|---|---|
| 1 | Controller RIÊNG `RoomAdvancedNote` (Quản lý khách sạn), 4 endpoint; KHÔNG route / menu FE — khối nằm trong hộp Sửa phòng | prep-prompt Room DEV CHỐT mục 1; A-90 mục 1; R35 | gộp vào RoomController | đã chốt 2026-11-22 |
| 2 | Phạm vi khách sạn THỪA HƯỞNG từ `Room`: phòng nạp bằng `IRoomRepository.GetByIdAsync` (có phạm vi) — khách sạn khác ⇒ 403; nhãn là danh mục DÙNG CHUNG nên KHÔNG lọc khách sạn; model + repository ĐÃ CÓ — chỉ THÊM hai hàm đọc | R-02-08-7; conventions §3 (H1) | — | mặc định theo luật R-02-08-7 |
| 3 | Hai câu SRS KHÁC NHAU: gắn LẺ trùng ⇒ «Phòng đã có ghi chú này» (BR-M02-053, ở module này); gán HÀNG LOẠT ⇒ Bỏ qua «Đã gắn ghi chú này» (BR-M02-105, ở module Room) | R-02-08-2; R-02-05-38 | dùng một câu cho cả hai | mặc định theo luật R-02-08-2 |
| 4 | Nhãn đã gắn rồi mới Ngừng sử dụng VẪN hiện ở `GetByRoom`; ô chọn chỉ nhãn đang Sử dụng chưa gắn; `Type` trống = «Chưa phân loại» — MOD-02 không suy diễn / không ẩn theo `Type` | R-02-08-3/4/5 | — | mặc định theo luật R-02-08-3 |
| 5 | Nhật ký ghi theo PHÒNG (đối tượng «Room», Id = phòng) — bảng nối không có `Id`; KHÔNG sự kiện; ô chọn nhãn tối đa 50 mục, không phân trang [AI-PROPOSED] | R-02-08-9; AppLogObjectIdRulesTests (LOG-01) | Id 0 | mặc định theo luật R-02-08-9 |
| 6 | Quyền: `Index` (xem + ô chọn) · `Edit` (gắn) · `Delete` (gỡ); chức năng ẨN ở script `2026-11-22_sso-073_room.sql` (IsShow = 0) | R67/R73 | menu riêng | GAP khung — đã báo _pending/sso-register-controller-an (điều phối ghi — xem báo cáo GAPS) |
