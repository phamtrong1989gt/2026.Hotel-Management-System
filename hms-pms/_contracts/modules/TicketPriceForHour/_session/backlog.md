# Backlog — TicketPriceForHour

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

- [ ] Nợ UI/UX (DEV CHỐT 5): M2 hộp tiêu đề có lưới con (UI-04-02-3/4/5/8) — sinh bản cơ bản ở lượt FE, thiết kế sau · VIBE · FE
- [ ] Cảnh báo thiếu giá ngày khi lưu tham số hỏi «tồn tại» MỖI cặp đang bật (repository giá ngày chưa có truy vấn gom theo cặp): sau khi #21 xong, thêm một hàm gom vào `ITicketPriceForDayRepository` rồi thay vòng lặp · VIBE · BE
- [ ] Kiểm tìm Tên bỏ dấu trên SQL Server thật (R-04-02-25; kể cả «đ») — bài thử SQLite chỉ khoá câu SQL dịch ra · FIX · BE
- [ ] Kiểm đua thêm mốc / xoá tiêu đề trên SQL Server thật (đọc lại cha sau khi ghi + giao dịch Serializable khi xoá) · FIX · BE
- [x] Hàm số giờ tính, miền giá và số giờ thiếu mốc đang gọi từ lớp quy tắc của phụ phí (`TicketPriceEALRules`) và dòng nhật ký cờ Hoạt động từ `TicketPriceEALChangeLog`: đổi sang lớp trung tính của module khi sửa #23 · VIBE · BE — ĐÓNG 28/11: hai module đã gọi lớp trung tính `Application/{RatePriceRules,RatePriceChangeLog}.cs`
- [ ] Lõi: bộ nhận deadlock `SqlDeadlock` nằm ở module IdP, module nghiệp vụ không dùng được; chuyển về Framework · LÕI · BE
- [ ] Lõi: chưa có hàm tìm chuỗi không phân biệt dấu dùng chung (module tự có `AccentInsensitiveSearch`) · LÕI · BE
- [ ] EV-22 chờ outbox của lõi (A-55) · SPEC · BE
- [ ] Lõi / test: `HttpContextStub` dùng chung một `DefaultHttpContext` tĩnh ⇒ chạy song song có lúc hỏng `FeatureCollection` và đỏ dây chuyền (lượt 28/11: 553/1515 đỏ, hai lượt chạy lại xanh; đã ghi ở backlog module Customer) · LÕI · BE
- [x] Bài thử mức cô lập khi xoá của phụ phí (#23) đọc mức từ giao dịch SQLite nên không phân biệt được ReadCommitted / Serializable: đổi sang ghi mức được yêu cầu (mẫu `TicketPriceForHourIsolationRecorder`) · FIX · BE — ĐÓNG 28/11: #23 đã có `TicketPriceEarlyLateIsolationRecorder` ghi mức được yêu cầu
- [x] Hộp sửa tiêu đề gửi tên cũ đè tên người khác vừa đổi khi người dùng chưa chạm ô Tên (R-04-02-48) · FIX · FE — ĐÓNG 28/11: `decideName` trong `features/shared/rate-price.util.ts`, test dữ liệu cũ + đột biến trên bản sao
- [ ] Còn khoảng hở của R-04-02-48: bản ghi không có phiên bản, người khác đổi tên / cờ SAU lần đọc lại và TRƯỚC lệnh ghi (kể cả lúc hộp M4 đang mở) vẫn bị ghi đè; muốn đóng hẳn phải có kiểm phiên bản ở máy chủ · VIBE · BE+FE (chờ dev chốt)
- [ ] Cùng kiểu «ô chưa chạm gửi giá trị lúc mở hộp», CHƯA sửa (ngoài hai hộp tiêu đề): hộp mốc M3 (giờ + bảy giá) và hộp tham số M8 (cách chọn mốc, số giờ chuyển giá ngày) · FIX · FE (chờ dev chốt)
- [ ] (A-142, 2026-12-03) `Persistence/ConcurrentWriteConflict.cs` (helper bế tắc tự viết) — module này đã thôi dùng (`RatePriceRules.IsWriteConflict` = lõi `SqlConcurrencyErrors` + `IsUniqueViolation`); tệp còn được Declaration / EInvoiceProvider / EInvoiceTaxRateMap / NotificationSetting gọi ⇒ chuyển các module đó rồi xoá tệp — ngoài phạm vi module · BE.
- [ ] (A-142, 2026-12-03) Hộp Thêm / Sửa MỐC chưa theo dõi đổi khách sạn (`hotelChanged`): máy chủ đã chặn (tiêu đề cha theo khách sạn ⇒ «Dữ liệu không tồn tại»); thêm chặn ở giao diện nếu dev muốn đồng bộ với hộp tiêu đề — VIBE · FE.
