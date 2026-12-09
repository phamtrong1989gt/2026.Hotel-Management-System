---
module: NotificationLog
module_no: 14
plan_no: 45
controller: NotificationLog
route: api/main/NotificationLog
loai: van-hanh
luong: chot
trang_thai: da-sinh   # sinh xong 2026-12-03 (D-72, A-147)
phu_thuoc: [28, 34, 20]
features: [F-14-04, F-14-05, F-14-06]
tables:
  - sql-table/NotificationLog.sql | chu-dinh-nghia
  - sql-table/NotificationBatchItem.sql | chu-dinh-nghia
  - sql-table/NotificationScheduleState.sql | chu-dinh-nghia
  - sql-table/NotificationAlertSeen.sql | chu-dinh-nghia
  - sql-table/Customer.sql | chi-doc
  - sql-table/CustomerChannelConsent.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
  - sql-table/NotificationHotelSetting.sql | chi-doc
  - sql-table/NotificationRule.sql | chi-doc
  - sql-table/NotificationTemplate.sql | chi-doc
  - sql-table/Product.sql | chi-doc
  - sql-table/Reservation.sql | chi-doc
  - sql-table/ReservationRoom.sql | chi-doc
  - sql-table/ReservationRoomCustomer.sql | chi-doc
  - sql-table/Room.sql | chi-doc
  - sql-table/RoomType.sql | chi-doc
  - sql-table/TimeSystem.sql | chi-doc
  - sql-table/Warehouse.sql | chi-doc
---

# 45 — NotificationLog

> Prompt module v2 sinh ngày 2026-11-21 bởi `/plan-modules --cap-nhat` từ `../MODULES.md` §9.45 (nguồn sự thật — prompt này chỉ trỏ tới); **sửa 2026-11-29 theo A-101**. **AI không tự chạy**: dev review rồi gõ `/gen-module 45`.

## Mục tiêu

Gửi từng thông báo email hoặc SMS qua `IMessageDispatcher` của lõi (A-101) theo MỘT khung chung (kiểm mẫu, đồng ý, địa chỉ, dựng nội dung, giao lõi gửi) và ghi đúng MỘT dòng nhật ký cho mỗi lần xử lý, kể cả lần bị bỏ qua kèm lý do;…

Module #45/48 · lớp L11 · loại ⚙ · luồng ✅ (mọi chức năng đã chốt). Controller = tên spec = `NotificationLog`.

## Điều kiện trước

- Hạ tầng: **H2** (bảng nền tảng + `SeedLedger`) đã có trong CSDL; **H1** `HotelContext` (lọc `HotelId`, A-10) đã dựng; **H3** cổng sự kiện `IEventPublisher` (chức năng nhắc EV); **H4** Worker (`{app_be}/App.Worker`, D-06).
- Module phải ✔ trước (phụ thuộc cứng): #28 Reservation (prompt `28-Reservation.md`) · #34 EInvoice (prompt `34-EInvoice.md`) · #20 Customer (prompt `20-Customer.md`)
- Bảng của module khác chức năng này dùng (`Customer`, `CustomerChannelConsent`, `Hotel`, `NotificationHotelSetting`, `NotificationRule`, `NotificationTemplate`, `Product`, `Reservation`, `ReservationRoom`, `ReservationRoomCustomer`, `Room`, `RoomType`, `TimeSystem`, `Warehouse`): **có thì dùng nguyên, chưa có thì tạo phần thiếu** (model + repository — rules.md B1–B2); không sở hữu, không sửa DDL.

## SQL

- sql-table/NotificationLog.sql
- sql-table/NotificationBatchItem.sql
- sql-table/NotificationScheduleState.sql
- sql-table/NotificationAlertSeen.sql
- sql-table/Customer.sql
- sql-table/CustomerChannelConsent.sql
- sql-table/Hotel.sql
- sql-table/NotificationHotelSetting.sql
- sql-table/NotificationRule.sql
- sql-table/NotificationTemplate.sql
- sql-table/Product.sql
- sql-table/Reservation.sql
- sql-table/ReservationRoom.sql
- sql-table/ReservationRoomCustomer.sql
- sql-table/Room.sql
- sql-table/RoomType.sql
- sql-table/TimeSystem.sql
- sql-table/Warehouse.sql

## Hint

(vào `/sql-interview`; **không dán DDL** — đọc các tệp ở mục SQL)

- Spec `NotificationLog`: root `NotificationLog` + `NotificationBatchItem` + `NotificationScheduleState` + `NotificationAlertSeen` (bảng con / liên kết); `NotificationLog` 28 cột · `NotificationBatchItem` 12 cột · `NotificationScheduleState` 8 cột · `NotificationAlertSeen` 4 cột.
- A-101: không có cấu hình nhà cung cấp ở PMS; PMS dựng nội dung từ mẫu của khách sạn rồi gọi `IMessageDispatcher` (đổi kênh 0 / 1 sang `MessageChannel` 1 / 2); tuyến của lõi theo (mục đích, kênh), không theo khách sạn (F-14-04 R-14-04-56…58). Đối chiếu hợp đồng thật: `PTCore.Application/Models/Messaging.cs`, `PTCore.Modules.Notification/Application/MessageDispatcher.cs`. Không còn quy tắc / mẫu chung.
- Quy ước chung PMS (`../../_architecture/_session/conventions.md`): schema `dbo`, `Id int IDENTITY`, `Status bit`, KHÔNG khoá ngoại vật lý, 4 cột kiểm toán AUD4 (`CreatedUser int NOT NULL`, ghi `0` = Hệ thống cho dữ liệu nạp), collation `Vietnamese_100_CI_AS` ◐ (A-59, A-60).
- Quy tắc nghiệp vụ: các dòng `R-…` của 3 chức năng (`F-14-04-gui-thong-bao-va-nhat-ky-gui`, `F-14-05-tac-vu-theo-lich-va-nhac`, `F-14-06-canh-bao-van-hanh-noi-bo`) ở `../../_architecture/features/` — nguồn chuẩn; mã lỗi và nhật ký theo từng dòng.
- Nhật ký đổi giá trị: `adm.Log` một dòng mỗi trường (A-67). Mọi truy vấn lọc theo `HotelId` (H1).

## Chức năng

| Mã | Chức năng | Trạng thái |
|---|---|---|
| F-14-04 | Gửi thông báo và nhật ký gửi | chot |
| F-14-05 | Tác vụ theo lịch và nhắc | chot |
| F-14-06 | Cảnh báo vận hành nội bộ | chot |

## Màn hình

| # | Màn | Loại | Khung FE | Chức năng | Đề xuất UI/UX |
|---|---|---|---|---|---|
| M1 | Nhật ký gửi thông báo | danh sách | list | F-14-04 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-14-04 (M1) |
| M2 | Chi tiết dòng nhật ký (dialog-xl) | hộp thoại | detail-dialog | F-14-04 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-14-04 (M2) |
| M3 | Xác nhận gửi lại (confirm, dialog-md, API chạy trong hộp) | hộp thoại | confirm | F-14-04 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-14-04 (M3) |
| M4 | Hộp gửi tới địa chỉ khác (dialog-md) | hộp thoại | form-dialog | F-14-04 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-14-04 (M4) |
| M5 | Tác vụ theo lịch và nhắc | trang | ops-config-page | F-14-05 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-14-05 (M1) |
| M6 | Xác nhận chạy ngay (confirm, dialog-md) | hộp thoại | confirm | F-14-05 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-14-05 (M2) |
| M7 | Cảnh báo vận hành | danh sách | list | F-14-06 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-14-06 (M1) |
| M8 | Nội dung cảnh báo (dialog-md) | hộp thoại | detail-dialog | F-14-06 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-14-06 (M2) |

## Quyền cần seed

- Bộ sinh: `NotificationLog/Index · Detail · Edit · Delete · Export · Import` theo **bộ list chuẩn** (Xuất · Nhập · ô chọn dòng + hành động hàng loạt; `ux/kinds/list.md`, checklist phỏng vấn): CÓ mặc định. Tắt chỉ khi nguồn CẤM tường minh (SRS «không làm», riêng tư, chỉ đọc) hoặc dev nói rõ ở phỏng vấn — «SRS không đòi» / «điểm chung C3» trong tệp chức năng KHÔNG phải lý do (A-81); chức năng không cho sửa / xoá thì bỏ `Edit` / `Delete` (theo quy tắc `R-…`).
- Riêng (tệp luồng §3): `NotificationLog/Resend`.
- Đăng ký ở SSO (`permission_registry: sso`): script khuôn `sso-register-functions.sql`, `@AppCode = hms` — dev tự chạy. Tên quyền theo `Controller/Action`; mã hành động SRS chỉ là cột truy vết (A-09).

## Cần kiểm

- `/spec-lint`: R33–R35 (4 entity, không vượt 5), R74 (tên controller `NotificationLog` duy nhất toàn repo — đã kiểm với 60 controller lõi), R66 (`screens-check`), R79/R78 (script SQL).
- Khớp `../../_architecture/features/`: chạy `node scripts/features/check-features.mjs --app PMS` (0 lỗi) và `check-flow-keys` (0 lỗi) sau khi sinh; lệch ⇒ sửa tệp chức năng / `sql-table` TRƯỚC, mã sau.
- `/review` + `/fe-review` (hoãn `/test` — S11).

## Chạy tay sau khi sinh

- Seed quyền SSO (mục "Quyền cần seed"); dev chạy script, không chạy trên CSDL thật khi chưa duyệt.
- Kiểm: người dùng khách sạn A KHÔNG đọc / sửa được bản ghi khách sạn B (A-10 — test M15 số 4 của SRS).
- Xoá: chặn khi còn bảng khác tham chiếu (DC-12) — danh sách tham chiếu logic: mặc định `sql-table/_config.json` (dev chốt theo mặc định, A-81; QP-5 ở `MODULES.md`), tạm theo từng quy tắc `R-…` của chức năng tới khi có cơ chế.
- Cập nhật `MODULES.md` mục 2 (cột TT), 8, 10 bằng `/plan-modules --app PMS --cap-nhat`.

## Còn mở

- Hỏi ở `/sql-interview` (A-101; mặc định [AI đề xuất] ở mục `## Còn mở` và R-14-04-13, -26, -43, -57, -58 của F-14-04): mã mục đích gửi và cách lập tuyến ở lõi, trường yêu cầu gửi và chế độ gửi, ánh xạ mã lỗi của lõi sang lý do bỏ qua, khoá chống lặp, thời gian chờ khoá, nối thư trả lại (K75), độ dài hai cột nhà cung cấp; phần màn đổi do A-101 (ghi chú 2026-11-29 ở mục Giao diện của F-14-04…06).
- `Q-05` (ẩn danh hoá khách mâu thuẫn với nhật ký bất biến): chờ pháp chế NĐ 13/2023 — KHÔNG chặn thiết kế (A-81); các tệp chức năng liên quan giữ mã này ở `open:`.
- Điểm mở SRS (`OQ-…`) và bảng "Điểm cần dev quyết" của mục Giao diện: dev đã chốt theo mặc định (đợt 1: A-67; đợt 2–5: A-81, 2026-11-21) — ghi ở mục `## Còn mở` của từng tệp chức năng.
