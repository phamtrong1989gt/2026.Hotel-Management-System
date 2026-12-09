---
module: RoomPlan
module_no: 5
plan_no: 29
controller: RoomPlan
route: api/main/RoomPlan
loai: xem
luong: chot
trang_thai: da-sinh   # đã sinh BE + FE 2026-12-01 (D-62 ở MODULES.md, A-119)
phu_thuoc: []
features: [F-05-01, F-05-02, F-05-04]
tables:
  - sql-table/AdvancedNote.sql | chi-doc
  - sql-table/BookingStatus.sql | chi-doc
  - sql-table/Floor.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
  - sql-table/Partner.sql | chi-doc
  - sql-table/PartnerGroup.sql | chi-doc
  - sql-table/Payment.sql | chi-doc
  - sql-table/Reservation.sql | chi-doc
  - sql-table/ReservationRoom.sql | chi-doc
  - sql-table/ReservationRoomCustomer.sql | chi-doc
  - sql-table/Room.sql | chi-doc
  - sql-table/RoomAdvancedNote.sql | chi-doc
  - sql-table/RoomBlock.sql | chi-doc
  - sql-table/RoomType.sql | chi-doc
  - sql-table/TimeSystem.sql | chi-doc
  - sql-table/Zone.sql | chi-doc
---

# 29 — RoomPlan

> Prompt module v2 sinh ngày 2026-11-21 bởi `/plan-modules --cap-nhat` từ `../MODULES.md` §9.29 (nguồn sự thật — prompt này chỉ trỏ tới). **AI không tự chạy**: dev review rồi gõ `/gen-module 29`.

## Mục tiêu

Cho lễ tân (và GM, nhân viên buồng phòng) nhìn toàn bộ phòng của khách sạn đang mở theo trục ngày trong 7, 15 hoặc 31 ngày: phòng nào trống, đang ở, đã đặt, sắp trả hay hỏng, kèm bảy ô đếm kiêm bộ lọc, hàng công suất, khối…

Module #29/48 · lớp L5 · loại 📊 · luồng ✅ (mọi chức năng đã chốt). Controller = tên spec = `RoomPlan`.

## Điều kiện trước

- Hạ tầng: **H2** (bảng nền tảng + `SeedLedger`) đã có trong CSDL; **H1** `HotelContext` (lọc `HotelId`, A-10) đã dựng; **H3** cổng sự kiện `IEventPublisher` (chức năng nhắc EV).
- Module phải ✔ trước (phụ thuộc cứng): không.
- Bảng của module khác chức năng này dùng (`AdvancedNote`, `BookingStatus`, `Floor`, `Hotel`, `Partner`, `PartnerGroup`, `Payment`, `Reservation`, `ReservationRoom`, `ReservationRoomCustomer`, `Room`, `RoomAdvancedNote`, `RoomBlock`, `RoomType`, `TimeSystem`, `Zone`): **có thì dùng nguyên, chưa có thì tạo phần thiếu** (model + repository — rules.md B1–B2); không sở hữu, không sửa DDL.

## SQL

- sql-table/AdvancedNote.sql
- sql-table/BookingStatus.sql
- sql-table/Floor.sql
- sql-table/Hotel.sql
- sql-table/Partner.sql
- sql-table/PartnerGroup.sql
- sql-table/Payment.sql
- sql-table/Reservation.sql
- sql-table/ReservationRoom.sql
- sql-table/ReservationRoomCustomer.sql
- sql-table/Room.sql
- sql-table/RoomAdvancedNote.sql
- sql-table/RoomBlock.sql
- sql-table/RoomType.sql
- sql-table/TimeSystem.sql
- sql-table/Zone.sql

## Hint

(vào `/sql-interview`; **không dán DDL** — đọc các tệp ở mục SQL)

- Spec `RoomPlan`: module KHÔNG có bảng sở hữu — đọc dữ liệu qua khung nhìn / bảng của module khác (làm tay hoặc `/vibe`, không qua bộ sinh CRUD).
- Quy ước chung PMS (`../../_architecture/_session/conventions.md`): schema `dbo`, `Id int IDENTITY`, `Status bit`, KHÔNG khoá ngoại vật lý, 4 cột kiểm toán AUD4 (`CreatedUser int NOT NULL`, ghi `0` = Hệ thống cho dữ liệu nạp), collation `Vietnamese_100_CI_AS` ◐ (A-59, A-60).
- Quy tắc nghiệp vụ: các dòng `R-…` của 3 chức năng (`F-05-01-lich-phong-kieu-a`, `F-05-02-bang-phong-theo-tang-kieu-b`, `F-05-04-tao-don-keo-tha-cho-khach-vang-lai`) ở `../../_architecture/features/` — nguồn chuẩn; mã lỗi và nhật ký theo từng dòng.
- Nhật ký đổi giá trị: `adm.Log` một dòng mỗi trường (A-67). Mọi truy vấn lọc theo `HotelId` (H1).

## Chức năng

| Mã | Chức năng | Trạng thái |
|---|---|---|
| F-05-01 | Lịch phòng (kiểu A) | chot |
| F-05-02 | Bảng phòng theo tầng (kiểu B) | chot |
| F-05-04 | Tạo đơn kéo thả cho khách vãng lai | chot |

## Màn hình

| # | Màn | Loại | Khung FE | Chức năng | Đề xuất UI/UX |
|---|---|---|---|---|---|
| M1 | Lịch phòng | — | — | F-05-01 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-05-01 (M1) |
| M2 | Bảng phòng | — | — | F-05-02 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-05-02 (M1) |
| M3 | Bảng chi tiết phòng (detail-dialog, dialog-xl, footer chỉ Đóng) | hộp thoại | detail-dialog | F-05-02 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-05-02 (M2) |
| M4 | Chế độ gọn | — | — | F-05-02 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-05-02 (M3) |
| M5 | Hộp tạo đơn từ sơ đồ phòng (dialog-xl, footer của form-dialog) | hộp thoại | form-dialog | F-05-04 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-05-04 (M1) |

## Quyền cần seed

- Module KHÔNG có bảng sở hữu: quyền `RoomPlan/Index` (+ `Export` / hành động riêng theo chức năng); làm tay hoặc `/vibe`, không qua bộ sinh CRUD.
- Riêng (tệp luồng §3): `RoomPlan/CreateReservation`.
- Đăng ký ở SSO (`permission_registry: sso`): script khuôn `sso-register-functions.sql`, `@AppCode = hms` — dev tự chạy. Tên quyền theo `Controller/Action`; mã hành động SRS chỉ là cột truy vết (A-09).

## Cần kiểm

- `/spec-lint`: R33–R35 (không có entity, không vượt 5), R74 (tên controller `RoomPlan` duy nhất toàn repo — đã kiểm với 60 controller lõi), R66 (`screens-check`), R79/R78 (script SQL).
- Khớp `../../_architecture/features/`: chạy `node scripts/features/check-features.mjs --app PMS` (0 lỗi) và `check-flow-keys` (0 lỗi) sau khi sinh; lệch ⇒ sửa tệp chức năng / `sql-table` TRƯỚC, mã sau.
- `/review` + `/fe-review` (hoãn `/test` — S11).

## Chạy tay sau khi sinh

- Seed quyền SSO (mục "Quyền cần seed"); dev chạy script, không chạy trên CSDL thật khi chưa duyệt.
- Kiểm: người dùng khách sạn A KHÔNG đọc / sửa được bản ghi khách sạn B (A-10 — test M15 số 4 của SRS).
- Cập nhật `MODULES.md` mục 2 (cột TT), 8, 10 bằng `/plan-modules --app PMS --cap-nhat`.

## Còn mở

- `Q-05` (ẩn danh hoá khách mâu thuẫn với nhật ký bất biến): chờ pháp chế NĐ 13/2023 — KHÔNG chặn thiết kế (A-81); các tệp chức năng liên quan giữ mã này ở `open:`.
- Điểm mở SRS (`OQ-…`) và bảng "Điểm cần dev quyết" của mục Giao diện: dev đã chốt theo mặc định (đợt 1: A-67; đợt 2–5: A-81, 2026-11-21) — ghi ở mục `## Còn mở` của từng tệp chức năng.
