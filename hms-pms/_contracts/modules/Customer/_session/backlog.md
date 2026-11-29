# Backlog — Customer

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

- [x] ~~GuestClass — đếm tham chiếu `Customer.GuestClassId` LIÊN KHÁCH SẠN~~ — ĐÓNG 2026-11-26 (A-97): hạng khách theo khách sạn nên đếm trong khách sạn là đúng (`decisions.md` #8)
- [x] ~~FE khách hàng (M1–M6)~~ — đã sinh (pha `fe`, 2026-11-26) và sửa theo review; CHƯA chạy trên trình duyệt. Ghi nhớ cho vibe: `expectedUpdatedDate` gửi lại NGUYÊN CHUỖI; `EditCustomerCommand` thay toàn phần (gửi đủ 12 ô); cảnh báo mềm FE tính; `field = ConfirmWarnings` ⇒ `FindDuplicates` (ẩn «Vẫn tạo mới» khi `isBlocking`).
- [ ] **Hộp M2 — thiết kế UI/UX** — VIBE — FE: HOÃN theo DEV CHỐT 6.
- [ ] **Chức năng hoãn** F-03-05 / 07 / 08 (ẩn danh hoá, gộp, sao chép) — GEN: dùng `Customer` + `IdDocRevision` / `MergedIntoId`; `BatchOperation*` chưa tạo.
- [ ] **Đăng ký tham chiếu DC-12 ở nền tảng** (QP-5) — LÕI — BE: năm bảng đếm đang khai tại chỗ trong `CustomerReferenceCounter`.
- [ ] **EV-29 qua outbox** (A-55) — LÕI — BE: hiện phát đồng bộ qua `IEventPublisher`, chưa có bên nhận.
- [ ] **Đọc chéo phân trang ở CSDL** — LÕI/module — BE: khách sạn nhiều khách thì đọc chéo tải hết theo điều kiện rồi sắp + cắt trang TRONG BỘ NHỚ.
- [ ] **Chuỗi tìm nhanh nằm trên URL** (`SearchPaged?fullName=` có thể là tên / điện thoại / số giấy tờ) — LÕI / vận hành — cấu hình nhật ký của máy chủ web và gateway để KHÔNG giữ chuỗi truy vấn của endpoint này (hoặc cho danh sách nhận bộ lọc qua thân POST).
- [ ] **Kiểm trên SQL Server thật**: biểu thức tìm / so trùng điện thoại (`REPLACE` / `SUBSTRING`), khoá hàng khi xoá, hai lệnh thêm trùng số đồng thời.
- [ ] A-97: trước khi dùng trên CSDL cũ phải chạy script chuyển dữ liệu chung (trỏ lại `Customer.GuestClassId` sang hạng của đúng khách sạn theo `Code`); hồ sơ còn trỏ hạng khách sạn khác sẽ bị 403 khi Sửa (`decisions.md` #25) · SQL
- [ ] **Khoá giả khi chưa chạy SSO** — LÕI (khung): chưa chạy `sso-081` thì quyền khai ở màn nhận khoá giả (fail-closed) nên nút bị ẩn / khoá; không có thông báo «chưa đăng ký chức năng» để phân biệt với thiếu quyền.
- [ ] **Deadlock của giao dịch Serializable** (thêm khách, CMD-04, xoá) — CHƯA đo trên SQL Server thật; hai lệnh đồng thời có thể bị huỷ một bên (lỗi chung, người dùng thử lại) — đo tải trước khi MOD-06 gọi CMD-04.
- [ ] **VW-09 tìm nhanh theo phạm vi người đọc** — SPEC / BE: hiện khớp cả số giấy tờ / điện thoại dù người đọc (MOD-14, MOD-15) không được đọc hai cột đó (đúng chữ R-03-03-50) ⇒ có thể dò giá trị; chốt TRƯỚC khi sinh MOD-14 / MOD-15.
- [ ] **Tra tên người dùng** (ô «Nhân viên chăm sóc», người đổi đồng ý, `SearchCareStaff`) — BE: đọc bảng người dùng của lõi, chỉ lọc «chưa khoá», chưa giới hạn theo đơn vị của khách sạn.
- [ ] **Ca test dùng chung `HttpContextStub` của lõi có thể đỏ ngẫu nhiên** — LÕI / test: một `DefaultHttpContext` tĩnh dùng chung, `Request.RouteValues` khởi tạo trễ không an toàn đa luồng (thấy 1 lần `NullReferenceException` ở `LogService.WriteAsync` khi chạy song song, 2026-11-27).
