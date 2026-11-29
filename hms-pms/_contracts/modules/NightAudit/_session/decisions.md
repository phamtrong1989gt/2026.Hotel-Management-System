# Decisions — NightAudit

Quyết định và mặc định đã chọn (kể cả mặc định AI tự chọn khi sinh / vibe) để KHÔNG hỏi lại. Trạng thái (cột cuối, bắt đầu bằng MỘT trong): `đã chốt YYYY-MM-DD` · `mặc định theo luật {R…}` (AI áp luật hiện có, không có lựa chọn thật) · `GAP khung — đã báo _pending/{slug}` (từ vựng/tài liệu không diễn đạt được, đã làm phương án gần nhất trong khung) · `chờ coder chốt — nghiệp vụ: <lý do>` (**CHỈ** quyết định đổi dữ liệu thấy được / quyền / luồng; `resume.md` chỉ đếm loại này) · `đã đổi`.

| # | Quyết định / mặc định | Lý do | Phương án khác | Trạng thái |
|---|---|---|---|---|
| 1 | **[DEV CHỐT 1]** Đợt 1 chỉ F-11-01; hoãn F-11-02…06 | Kiểm trước khi đóng ngày do module chưa sinh đăng ký ⇒ đóng ngày sẽ không kiểm gì | Thêm F-11-04 | đã chốt 2026-11-26 |
| 2 | **[DEV CHỐT 2]** Sửa H3: publisher gọi handler đồng bộ trong giao dịch tạo khách sạn | F-11-01 R-11-01-11 | Hotel tự ghi TimeSystem | đã chốt 2026-11-26 |
| 3 | **[DEV CHỐT 3]** Không nạp bù ngày hệ thống cho khách sạn cũ | Ngày bắt đầu là dữ liệu nghiệp vụ | Script nạp bù theo ngày dev cho | đã chốt 2026-11-26 |
| 4 | **[DEV CHỐT 4]** Mở từ menu; hoãn chip đầu trang; quyền chỉ đọc | UI-11-01-1 chưa kiểm khung | Dựng chip | đã chốt 2026-11-26 |
| 5 | Endpoint đọc `CurrentDate`, quyền `Index`; không seed `Detail` | Tên action theo F-11-01 «Phạm vi dữ liệu & quyền» [AI-PROPOSED]; quyền theo DEV CHỐT 4 | `GetById` / quyền riêng `CurrentDate` | mặc định theo luật R67 |
| 6 | Chưa có dòng ngày hệ thống ⇒ trả thành công, `hasBusinessDate = false` (giao diện trạng thái rỗng) | Không phải lỗi nạp; mã gợi ý `NO_SYSTEM_DATE` | `Status = false` | mặc định theo luật R-11-01-17 |
| 7 | Mở rộng đường ghi hẹp H1b: thêm đích `TimeSystem`, người gọi `NightAuditHotelCreatedHandler`; sửa ba danh sách của gate `HotelScopeArchitectureTests`. DEV CHẤP NHẬN (kiến trúc A-95, mở rộng A-86) | Bên nhận phải ghi `HotelId` khách sạn VỪA TẠO (R-11-01-3); không có đường nào khác trong H1; gate ghi rõ thêm người gọi là quyết định bảo mật | Cho `HotelService` tự ghi (trái DEV CHỐT 2) | đã chốt 2026-11-26 |
| 8 | `HotelService.CreateHotel` (#7) bắt `EventRejectedException` ngoài giao dịch và trả đúng câu của bên nhận | Thiếu thì lỗi rơi vào câu chung, trái «thông điệp hiện ở hộp thêm khách sạn» | Để lỗi chung | mặc định theo luật R-11-01-4 |
| 9 | VW-01 = `ITimeSystemView.GetAsync` (chỉ khách sạn của vai trò, `HotelId` + `Date`). THỰC TRẠNG: `RoomBlockService` (#12) và `ServiceService` (#15) vẫn đọc thẳng `ITimeSystemRepository` — R-11-01-18 «chỉ qua VW-01» CHƯA đạt ở hai nơi này (không sửa từ lượt này). DEV CHỐT: ghi NGOẠI LỆ cho hai nơi này, chuyển sang VW-01 bằng `/vibe` sau (kiến trúc A-96) | A-08; chưa module nào cần đọc chéo [AI-PROPOSED] | Chuyển #12 / #15 sang VW-01; hàm nhận `hotelId` | đã chốt 2026-11-26 |
| 10 | Mục menu mở route `night-audit`: trang một thẻ tự mở hộp M1; đóng hộp còn nút «Xem ngày hệ thống» | Menu của khung chỉ điều hướng theo đường dẫn | Trang hiện thẳng 4 ô (không hộp) | mặc định theo luật DEV CHỐT 4 |
| 11 | Menu: vùng gốc «Đóng ngày» (icon `event_available`, thứ tự 11), mục «Ngày hệ thống» (icon `today`) | MOD-11; chưa nhóm nào có ở script trước [AI-PROPOSED] | Đặt chung nhóm khác | mặc định theo luật DEV CHỐT 4 |
