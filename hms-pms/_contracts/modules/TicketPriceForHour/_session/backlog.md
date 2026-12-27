# Backlog — TicketPriceForHour

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

`[→]` = việc theo dõi ở nơi khác: sổ của module chủ, hoặc nhóm đề nghị lõi ở [de-nghi-loi.md](../../../_plan/de-nghi-loi.md).

## Còn mở

- [ ] (2026-12-13) Chưa chạy trên SQL Server thật bằng tay: xoá bảng giá, lưu khi người khác vừa sửa (ERR-STATE), đổi khách sạn lúc đang mở trang; Lưu bảng giá thì dev đã thử được (bảng Standard đơn). Tự điền ô trống, hỏi bỏ thay đổi, tạo bảng, thêm mốc đã thử trên trình duyệt · UI · FE+BE
- [ ] (2026-12-13, review FE) Tự điền ô trống khi rời ô và `submit()` của bảng giá chỉ có test soi chuỗi (component cần Angular) · UI · FE
- [ ] (2026-12-13, review FE) Lệnh TẠO bảng mất phản hồi: giao diện đọc lại và nhận bảng đã ghi; nếu lần đọc lại cũng lỗi thì bấm Lưu lại vẫn có thể sinh bảng «(2)» — muốn chặn hẳn phải có khoá chống gửi trùng ở máy chủ · VIBE · BE+FE (chờ dev chốt)
- [ ] (2026-12-14) Bề rộng 1024 phải cuộn ngang mới thấy Chủ nhật (bảy cột giá tối thiểu 92px); cỡ điện thoại chỉ xem được tạm — làm riêng nếu dev cần nhập giá trên máy nhỏ · UI · FE
- [→] Lõi: hộp lỗi nổi + biểu tượng lỗi của ô `ct-money` / `ct-field` đè lên số trong ô bảng hẹp; màn này tự ẩn (decisions #51) — lõi nên có chế độ cho ô lưới · LÕI · FE ⟶ chờ lõi: nhóm 8 ở `_contracts/_plan/de-nghi-loi.md`.
- [ ] (2026-12-14, review FE — cải tiến, không phải lỗi) Chú giải trạng thái chỉ hiện khi rê chuột vào biểu tượng (người dùng bàn phím không thấy); `aria-orientation` giữ «dọc» khi tab đã nằm ngang; dòng chân thẻ `role="status"` bọc cả câu cố định; `adopt()` và tự điền mới dò bằng chuỗi (phần so bảng đã thành hàm thuần `sameAsShown` có test) · UI · FE
- [x] Lõi: bộ nhận deadlock `SqlDeadlock` nằm ở module IdP, module nghiệp vụ không dùng được; chuyển về Framework · LÕI · BE ⟶ ĐÓNG 2026-12-27 (A-238): lõi đã có từ 7.2.0: `SqlConcurrencyErrors` ở Framework; `RatePriceRules.IsWriteConflict` đang dùng.
- [ ] **PMS chuyển sang dùng** (chủ chung của hai màn giá): lõi đã có `AccentInsensitiveFilter` từ 7.2.0; bỏ bản riêng `Persistence/AccentInsensitiveSearch.cs` · VIBE · BE
- [→] EV-22 chờ outbox của lõi (A-55) · SPEC · BE ⟶ chờ lõi: nhóm 1 ở `_contracts/_plan/de-nghi-loi.md`.
- [→] Lõi / test: `HttpContextStub` dùng chung một `DefaultHttpContext` tĩnh ⇒ chạy song song có lúc hỏng `FeatureCollection` và đỏ dây chuyền (đã ghi ở backlog module… ⟶ chờ lõi: nhóm 14 ở `_contracts/_plan/de-nghi-loi.md`.
- [ ] (A-142) `Persistence/ConcurrentWriteConflict.cs` — module này đã thôi dùng; tệp còn được Declaration / EInvoiceProvider / EInvoiceTaxRateMap / NotificationSetting gọi ⇒ chuyển các module đó rồi xoá tệp — ngoài phạm vi module · BE

## Đã đóng

- [x] 2026-11-28 — hàm số giờ tính / miền giá / nhãn nhật ký dùng chung với #23 (`RatePriceRules`, `RatePriceChangeLog`); bài thử mức cô lập của #23; hộp sửa tiêu đề không còn gửi tên cũ đè tên mới.
- [x] 2026-12-03 — cảnh báo thiếu giá ngày đếm bằng một truy vấn (`PricedPairsAsync`, decisions #34).
- [x] 2026-12-13 — HẾT HIỆU LỰC vì màn đã thay bằng trang 2 cột (danh sách + hộp tiêu đề + hộp mốc đã gỡ, decisions #44 / #46): nợ UI/UX M2; ảnh các hộp mốc / xoá / bật; «ô chưa chạm gửi giá trị lúc mở hộp»; hộp mốc chưa theo dõi đổi khách sạn; khoảng hở R-04-02-48 (nay cả bảng khoá theo `UpdatedDate`); kiểm tìm Tên bỏ dấu và đua thêm mốc / xoá tiêu đề (API tìm và API mốc đã gỡ).
- [x] 2026-12-14 — đọc lại trước khi hỏi bật bảng (#54, cùng `TicketPriceEarlyLate` #43): đã làm, thử màn thật, commit `6f13b27`.
- [ ] (2026-12-14) `RatePriceRules.SameTier` + `Command/TicketPriceItemExpected.cs` chỉ còn bài thử của module này gọi ⇒ dọn · VIBE · BE
- [ ] (2026-12-14, đóng phiên) Các sửa sau review FE (#53) và phần #54 chưa review độc lập · FE
- [ ] (2026-12-14) Cột loại phòng và bảng giá gần giống màn phụ phí ⇒ gộp vào `features/shared`; điều kiện chờ («Giá theo giờ» đã commit) đã đạt · VIBE · FE
