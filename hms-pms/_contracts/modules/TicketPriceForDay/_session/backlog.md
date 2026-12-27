# Backlog — TicketPriceForDay

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

`[→]` = việc theo dõi ở nơi khác: sổ của module chủ, hoặc nhóm đề nghị lõi ở [de-nghi-loi.md](../../../_plan/de-nghi-loi.md).

- [x] Lưới M1 dùng `g-simple-table` (DEV CHỐT 1): không có cột đầu dính trái, nền cả ô cho T7 / CN và tiêu đề hai dòng — dev CHẤP NHẬN 2026-11-28, module không phải làm gì; nếu lõi cho `g-simple-table` nhận lớp theo cột / ô thì dùng lại (gợi ý, không chặn) — LÕI · FE.
- [ ] Nhóm nguồn khách bị Ngừng sử dụng sau Tìm kiếm: Áp dụng / Xoá giá vẫn ghi / xoá (chỉ Sao chép giá chặn — R-04-01-30); R-04-01-51 chỉ nói loại phòng — chờ dev chốt (PRD §9) — VIBE · BE.
- [ ] Thiết kế UI/UX hộp Sao chép giá (DEV CHỐT 5) — VIBE · FE.
- [x] (review #21, MAJOR) ĐÃ GỘP — ghi một lần lưu qua `ILogService.AddLogsAsync` của lõi (`TicketPriceForDayService.Helpers`); PRD §10 cập nhật 2026-12-03 (A-142). Số đo TRƯỚC khi gộp: Nhật ký đổi giá trị ghi từng dòng, mỗi dòng một `SaveChanges`. Đo 2026-11-28 (một lệnh Áp dụng tạo mới, SQLite trong bộ nhớ, bản Release): 92 ô → 185 dòng nhật ký, 186 lần lưu, 0,9 s · 368 ô → 737 / 738 / 1,0 s · 920 ô → 1.841 / 1.842 / 4,9 s · 1.840 ô (20 loại phòng × 92 ngày) → 3.681 / 3.682 / 18,8 s; thời gian tăng nhanh hơn tuyến tính. Chưa đo trên SQL Server (thêm độ trễ mạng mỗi lần lưu, giao dịch giữ khoá suốt lệnh). Cần đường ghi gộp ở lõi (`ILogService`) — LÕI · BE.
- [x] (review #21, MAJOR; hành vi LÕI `ct-money`) Ô tiền đổi giá trị khi gõ dấu phẩy («700,000» → 700) — ĐÓNG 2026-11-28: PMS bật `CT_MONEY_STRICT_INPUT` (`app.config.ts`): ô giữ nguyên chữ, mô hình `null`, control mang lỗi `moneyInput` cho phần lẻ vượt `maxDecimals` (kể cả số 0), dấu trừ ở ô không cho âm và (bản lõi cùng ngày) chuỗi sai dạng / ký tự lạ; «80,00» (đúng 2 chữ số lẻ) vẫn đọc là 80 theo cách đọc Việt. «Lưu tạm» xét hợp lệ cả hai form giá trước khi đọc giá (decisions #13). Còn: câu PRICE_INVALID (nguyên văn F-04-01, «9,999,999,999,999») dùng dấu phẩy — chờ dev quyết chữ — LÕI · FE.
- [→] EV-22 chuyển sang outbox của lõi khi A-55 xong — BE. ⟶ chờ lõi: nhóm 1 ở `_contracts/_plan/de-nghi-loi.md`.
- [ ] (A-142, 2026-12-03) Áp dụng / Xoá giá đọc lại trạng thái loại phòng ở ReadCommitted — cửa sổ hẹp: loại phòng bị ngừng chen giữa lúc đọc lại và lúc commit vẫn ghi được. Dev chốt GIỮ (decisions #15); nâng lên khoá hàng RoomType / Serializable nếu thấy xảy ra thật — VIBE · BE.
- [ ] (UI/UX đợt 3, 2026-12-09) Chưa mở thật để chụp trên dev: các hộp xác nhận M3 / M4 / M5 (Áp dụng, Xoá giá, Sao chép, giá bất thường); bản 2026-12-13 (ô giá sai, thanh giá một hàng, hộp sao chép một khoảng ngày) — chỉ có test nối dây, chưa có ảnh ui-snap · UI · FE
- [ ] **[VIBE] Lối tắt «Cuối tuần / Ngày thường» khi chọn ngày ở màn Giá theo ngày** — VIBE — FE — D-review UX 2026-12-24 — CHƯA làm.
