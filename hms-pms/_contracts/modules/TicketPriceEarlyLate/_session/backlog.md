# Backlog — TicketPriceEarlyLate

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

- [ ] Nợ UI/UX (DEV CHỐT 5): M2 hộp tiêu đề có hai lưới con trong tab (UI-04-03-3/5/6/8) — sinh bản cơ bản ở lượt FE, thiết kế sau · VIBE · FE
- [ ] Kiểm tìm Tên bỏ dấu trên SQL Server thật (R-04-03-26; kể cả «đ») — bài thử SQLite chỉ khoá câu SQL dịch ra · FIX · BE
- [ ] Lõi: bộ nhận deadlock `SqlDeadlock` nằm ở module IdP, module nghiệp vụ không dùng được; chuyển về Framework · LÕI · BE
- [ ] Lõi: chưa có hàm tìm chuỗi không phân biệt dấu dùng chung · LÕI · BE
- [ ] EV-22 chờ outbox của lõi (A-55) · SPEC · BE
- [ ] Nợ UI/UX M2 sau lượt FE: lưới mốc cao cố định (fe-layout-lint UL2), bộ phân trang vẫn hiện khi một trang (UI-04-03-5), dòng «Cách chọn mốc» + dải cảnh báo dựng tay · VIBE · FE
- [x] Lõi: `ct-money` chưa có chế độ «không làm tròn» — ĐÓNG 2026-11-28: PMS bật `CT_MONEY_STRICT_INPUT`, ô từ chối thay vì làm tròn (decisions #22) · LÕI · FE
- [ ] Xem hộp M1–M7 bằng mắt trên trình duyệt (chưa chạy) · VIBE · FE
- [x] Hộp sửa tiêu đề gửi tên cũ đè tên người khác vừa đổi khi người dùng chưa chạm ô Tên (R-04-03-47) · FIX · FE — ĐÓNG 28/11: `decideName` trong `features/shared/rate-price.util.ts`, test dữ liệu cũ + đột biến trên bản sao
- [ ] Còn khoảng hở của R-04-03-47: bản ghi không có phiên bản, người khác đổi tên / cờ SAU lần đọc lại và TRƯỚC lệnh ghi (kể cả lúc hộp M4 đang mở) vẫn bị ghi đè; muốn đóng hẳn phải có kiểm phiên bản ở máy chủ · VIBE · BE+FE (chờ dev chốt)
- [ ] Cùng kiểu «ô chưa chạm gửi giá trị lúc mở hộp», CHƯA sửa (ngoài hộp tiêu đề): hộp mốc M3 (giờ + bảy giá) · FIX · FE (chờ dev chốt)
- [ ] (A-142, 2026-12-03) `Persistence/ConcurrentWriteConflict.cs` (helper bế tắc tự viết) — module này đã thôi dùng (`RatePriceRules.IsWriteConflict` = lõi `SqlConcurrencyErrors` + `IsUniqueViolation`); tệp còn được Declaration / EInvoiceProvider / EInvoiceTaxRateMap / NotificationSetting gọi ⇒ chuyển các module đó rồi xoá tệp — ngoài phạm vi module · BE.
- [ ] (A-142, 2026-12-03) Hộp Thêm / Sửa MỐC chưa theo dõi đổi khách sạn (`hotelChanged`): máy chủ đã chặn (tiêu đề cha theo khách sạn ⇒ «Dữ liệu không tồn tại»); thêm chặn ở giao diện nếu dev muốn đồng bộ với hộp tiêu đề — VIBE · FE.
