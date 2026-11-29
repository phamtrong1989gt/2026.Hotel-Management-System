---
module: NotificationRule
module_no: 14
plan_no: 43
controller: NotificationRule
route: api/main/NotificationRule
loai: danh-muc
luong: chot
trang_thai: chua-sinh
phu_thuoc: []
features: [F-14-02]
tables:
  - sql-table/NotificationRule.sql | chu-dinh-nghia
  - sql-table/Customer.sql | chi-doc
  - sql-table/CustomerChannelConsent.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
  - sql-table/NotificationBatchItem.sql | doc-ghi
  - sql-table/NotificationHotelSetting.sql | chi-doc
  - sql-table/NotificationLog.sql | doc-ghi
  - sql-table/NotificationTemplate.sql | chi-doc
  - sql-table/Reservation.sql | chi-doc
  - sql-table/ReservationRoom.sql | chi-doc
  - sql-table/ReservationRoomCustomer.sql | chi-doc
  - sql-table/Room.sql | chi-doc
  - sql-table/RoomType.sql | chi-doc
---

# 43 — NotificationRule

> Prompt module v2 sinh ngày 2026-11-21 bởi `/plan-modules --cap-nhat` từ `../MODULES.md` §9.43 (nguồn sự thật — prompt này chỉ trỏ tới); **sửa 2026-11-29 theo A-101**. **AI không tự chạy**: dev review rồi gõ `/gen-module 43`.

## Mục tiêu

Khai báo, cho từng loại thông báo (TriggerCode) và từng kênh (Channel), mẫu nào được dùng (TemplateId) và với bốn loại mốc nhắc thì nhắc trước bao lâu (LeadOffset) và gửi lúc mấy giờ (SendAtTime), thay cho enum loại sự kiện và… Quy tắc THEO KHÁCH SẠN (A-101).

Module #43/48 · lớp L11 · loại 📚 · luồng ✅ (mọi chức năng đã chốt). Controller = tên spec = `NotificationRule`.

## Điều kiện trước

- Hạ tầng: **H2** (bảng nền tảng + `SeedLedger`) đã có trong CSDL; **H1** `HotelContext` (lọc `HotelId`, A-10) đã dựng; **H3** cổng sự kiện `IEventPublisher` (chức năng nhắc EV).
- Module phải ✔ trước (phụ thuộc cứng): không.
- Bảng của module khác chức năng này dùng (`Customer`, `CustomerChannelConsent`, `Hotel`, `NotificationBatchItem`, `NotificationHotelSetting`, `NotificationLog`, `NotificationTemplate`, `Reservation`, `ReservationRoom`, `ReservationRoomCustomer`, `Room`, `RoomType`): **có thì dùng nguyên, chưa có thì tạo phần thiếu** (model + repository — rules.md B1–B2); không sở hữu, không sửa DDL.

## SQL

- sql-table/NotificationRule.sql
- sql-table/Customer.sql
- sql-table/CustomerChannelConsent.sql
- sql-table/Hotel.sql
- sql-table/NotificationBatchItem.sql
- sql-table/NotificationHotelSetting.sql
- sql-table/NotificationLog.sql
- sql-table/NotificationTemplate.sql
- sql-table/Reservation.sql
- sql-table/ReservationRoom.sql
- sql-table/ReservationRoomCustomer.sql
- sql-table/Room.sql
- sql-table/RoomType.sql

## Hint

(vào `/sql-interview`; **không dán DDL** — đọc các tệp ở mục SQL)

- **ĐỢT 1 (A-102, 2026-11-29):** chỉ R-14-02-1…30 và R-14-02-72…74; R-14-02-31…71 HOÃN đợt 2 ⇒ prompt giữ `chua-sinh`; module phụ thuộc (#45) phải hỏi dev trước khi chạy. Model + repository `NotificationRule` đã có (#42 tạo).
- Spec `NotificationRule`: MỘT entity `NotificationRule` (12 cột), theo khách sạn (`HotelId` NOT NULL, H1).
- A-101: bỏ quy tắc chung, bước chọn phạm vi, «Tuỳ biến từ quy tắc chung»; 17 quy tắc mặc định nạp khi sinh module này cho khách sạn đang có, trỏ mẫu của cùng khách sạn (R-14-02-21; cần mẫu của #42 đã nạp); phần EV-18 / khách sạn mới hoãn. Dòng `R-…` ghi «BỎ theo A-101» / «HOÃN theo A-101» KHÔNG hiện thực.
- Quy ước chung PMS (`../../_architecture/_session/conventions.md`): schema `dbo`, `Id int IDENTITY`, `Status bit`, KHÔNG khoá ngoại vật lý, 4 cột kiểm toán AUD4 (`CreatedUser int NOT NULL`, ghi `0` = Hệ thống cho dữ liệu nạp), collation `Vietnamese_100_CI_AS` ◐ (A-59, A-60).
- Quy tắc nghiệp vụ: các dòng `R-…` của `F-14-02-quy-tac-thong-bao` (`../../_architecture/features/`) — nguồn chuẩn; mã lỗi và nhật ký theo từng dòng.
- Nhật ký đổi giá trị: `adm.Log` một dòng mỗi trường (A-67). Mọi truy vấn lọc theo `HotelId` (H1).

## Chức năng

| Mã | Chức năng | Trạng thái |
|---|---|---|
| F-14-02 | Quy tắc thông báo | chot |

## Màn hình

| # | Màn | Loại | Khung FE | Chức năng | Đề xuất UI/UX |
|---|---|---|---|---|---|
| M1 | Chọn phạm vi — BỎ theo A-101, không dựng | — | — | F-14-02 | A-101: bỏ; F-14-02 mục Giao diện (ghi chú 2026-11-29) |
| M2 | Danh sách quy tắc | danh sách | list | F-14-02 | [dev duyệt 2026-11-21]; phần đổi [dev duyệt 2026-11-29] (A-102); F-14-02 (M1) |
| M3 | Hộp thêm / sửa quy tắc (dialog-lg) | hộp thoại | form-dialog | F-14-02 | [dev duyệt 2026-11-21]; phần đổi [dev duyệt 2026-11-29] (A-102); F-14-02 (M2) |

## Quyền cần seed

- `NotificationRule/Index · Edit · Delete` theo R67 (A-102): thêm, sửa, `BatchActivate` / `BatchDeactivate` dùng `Edit`; `BatchDelete` dùng `Delete`; xem, nạp một, danh sách chọn mẫu dùng `Index`. KHÔNG `Export` / `Import`.
- Đăng ký ở SSO (`permission_registry: sso`): script khuôn `sso-register-functions.sql`, `@AppCode = hms` — dev tự chạy. Tên quyền theo `Controller/Action`; mã hành động SRS chỉ là cột truy vết (A-09).

## Cần kiểm

- `/spec-lint`: R33–R35 (1 entity, không vượt 5), R74 (tên controller `NotificationRule` duy nhất toàn repo — đã kiểm với 60 controller lõi), R66 (`screens-check`), R79/R78 (script SQL).
- Khớp `../../_architecture/features/`: chạy `node scripts/features/check-features.mjs --app PMS` (0 lỗi) và `check-flow-keys` (0 lỗi) sau khi sinh; lệch ⇒ sửa tệp chức năng / `sql-table` TRƯỚC, mã sau.
- `/review` + `/fe-review` (hoãn `/test` — S11). Danh mục: ô chọn nạp qua `categoryData` (cache của lõi).

## Chạy tay sau khi sinh

- Seed quyền SSO (mục "Quyền cần seed"); dev chạy script, không chạy trên CSDL thật khi chưa duyệt.
- Kiểm: người dùng khách sạn A KHÔNG đọc / sửa được bản ghi khách sạn B (A-10 — test M15 số 4 của SRS).
- Xoá: chặn khi còn bảng khác tham chiếu (DC-12) — danh sách tham chiếu logic: mặc định `sql-table/_config.json` (dev chốt theo mặc định, A-81; QP-5 ở `MODULES.md`), tạm theo từng quy tắc `R-…` của chức năng tới khi có cơ chế.
- Cập nhật `MODULES.md` mục 2 (cột TT), 8, 10 bằng `/plan-modules --app PMS --cap-nhat`.

## Còn mở

- Không có mã mở ở tệp chức năng.
- Đã chốt ở `/sql-interview` ngày 2026-11-29 (A-102). Đợt 2: xử lý sự kiện R-14-02-31…71.
- Điểm mở SRS (`OQ-…`) và bảng "Điểm cần dev quyết" của mục Giao diện: dev đã chốt theo mặc định (đợt 1: A-67; đợt 2–5: A-81, 2026-11-21) — ghi ở mục `## Còn mở` của từng tệp chức năng.
