# Decisions — NotificationRule

Quyết định và mặc định đã chọn (kể cả mặc định AI tự chọn khi sinh / vibe) để KHÔNG hỏi lại. Trạng thái (cột cuối, bắt đầu bằng MỘT trong): `đã chốt YYYY-MM-DD` · `mặc định theo luật {R…}` (AI áp luật hiện có, không có lựa chọn thật) · `GAP khung — đã báo _pending/{slug}` (từ vựng/tài liệu không diễn đạt được, đã làm phương án gần nhất trong khung) · `chờ coder chốt — nghiệp vụ: <lý do>` (**CHỈ** quyết định đổi dữ liệu thấy được / quyền / luồng; `resume.md` chỉ đếm loại này) · `đã đổi`.

| # | Quyết định / mặc định | Lý do | Phương án khác | Trạng thái |
|---|---|---|---|---|
| 1 | Đợt 1: chỉ quản lý quy tắc. Không xử lý sự kiện, không người nhận, không vùng đệm, không gộp lô (R-14-02-31…71 để đợt 2; không tạo model NotificationBatchItem); prompt giữ `chua-sinh` | prep-prompt DEV CHỐT 1 (A-102) | làm cả đợt 2 | đã chốt 2026-11-29 |
| 2 | Không chọn phạm vi, không Tuỳ biến, không hộp «Quy tắc đang áp dụng». Câu lỗi: «Đã có quy tắc cho loại thông báo và kênh này», «Mẫu không khớp loại thông báo hoặc kênh của quy tắc» | prep-prompt DEV CHỐT 2 (A-101, A-102) | quy tắc chung | đã chốt 2026-11-29 |
| 3 | Lượt ghi để quy tắc hoạt động đòi mẫu đang hoạt động, kiểm trong giao dịch ghi; quy tắc đang tắt vẫn sửa được khi giữ nguyên mẫu | prep-prompt DEV CHỐT 3 (R-14-02-72) | chỉ kiểm khi chọn mẫu | đã chốt 2026-11-29 |
| 4 | KHÔNG Xuất / Nhập Excel; CÓ BatchActivate / BatchDeactivate / BatchDelete (R-14-02-74); bật hàng loạt có cảnh báo thì hỏi một lần, chưa xác nhận không bật dòng nào | prep-prompt DEV CHỐT 4 | bộ list chuẩn đủ | đã chốt 2026-11-29 |
| 5 | 17 quy tắc mặc định nạp bằng script SQL cho khách sạn ĐANG CÓ: 11 hoạt động, 6 không (R-14-02-19, -20), trỏ mẫu cùng Code của chính khách sạn; chạy lại không đè, không trùng; CreatedUser 0; khách sạn mới LÀM SAU | prep-prompt DEV CHỐT 5 | nhận EV-18 | đã chốt 2026-11-29 |
| 6 | Quyền theo R67: Index · Edit · Delete | prep-prompt DEV CHỐT 6 | quyền Create / ViewEffective riêng | đã chốt 2026-11-29 |
| 7 | M2 phức tạp ⇒ HOÃN UI/UX: sinh bản cơ bản theo ux/kinds + control có sẵn, không CSS riêng; ghi nợ | prep-prompt DEV CHỐT 7 | thiết kế UI trước | đã chốt 2026-11-29 |
| 8 | Không thêm màn / tính năng nào khác | prep-prompt DEV CHỐT 8 | — | đã chốt 2026-11-29 |
| 9 | R-14-02-9 (chu kỳ quét) chỉ hỏi khi lượt ghi để quy tắc HOẠT ĐỘNG hoặc đặt LeadOffset mới; tắt quy tắc không đổi số nhắc thì không hỏi (như Tắt hàng loạt); R-14-02-18 chỉ khi quy tắc để hoạt động | điều phối chốt sau review #43: thống nhất đơn ↔ lô, đã cập nhật F-14-02 R-14-02-9 | hỏi cả khi tắt | đã chốt 2026-11-29 |
| 10 | Mẫu của khách sạn khác (gọi thẳng API, Thêm / Sửa) ⇒ 403, không phải TEMPLATE_MISMATCH; trong lô Bật dòng trỏ mẫu không thấy ⇒ TEMPLATE_MISMATCH | quy ước H1 (conventions.md §3: hàm theo Id ⇒ 403) | luôn trả TEMPLATE_MISMATCH | mặc định theo luật {A-84} |
| 11 | Client gửi `HotelId` khi sửa bị BỎ QUA (lệnh không có trường này), không trả IMMUTABLE_FIELD; HotelId của hàng không bao giờ đổi | H1: lệnh không nhận HotelId | khai HotelId chỉ để từ chối | mặc định theo luật {A-83} |
| 12 | Dòng đăng ký = TriggerCode ngoài 14 mã HOẶC Channel trống; chỉ đọc, không Sửa / Xoá / Bật / Tắt, không chọn hàng loạt | R-14-02-16 (đăng ký = Channel trống; chuỗi lạ không sửa được vì không có luật loại) | chỉ xét Channel trống | mặc định theo luật {R-14-02-16} [AI-PROPOSED] |
| 13 | Câu chữ AI đặt: IMMUTABLE_FIELD, REGISTERED_READONLY, «Dữ liệu vừa thay đổi, vui lòng tải lại rồi thử lại» (deadlock), «Chọn loại thông báo / kênh / mẫu» | đặc tả không cho câu | đổi câu | mặc định theo luật {R-14-02-1} [AI-PROPOSED] |
| 14 | Nhật ký đổi mẫu ghi Mã mẫu cũ → mới (không ghi Id) | dễ đọc hơn; R-14-02-28 chỉ yêu cầu «cũ → mới» | ghi Id | mặc định theo luật {R-14-02-28} [AI-PROPOSED] |
| 15 | Ô lọc cột «Mẫu» là ô chữ tìm theo Mã HOẶC Tên mẫu | UI M1 «Mẫu là ô chữ» | ô chọn mẫu | mặc định theo luật {L4} |
