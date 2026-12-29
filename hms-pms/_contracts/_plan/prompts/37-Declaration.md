---
module: Declaration
module_no: 7
plan_no: 37
controller: Declaration
route: api/main/Declaration
loai: nghiep-vu
luong: chot
trang_thai: da-sinh   # đã sinh BE + FE đủ chức năng 2026-12-01 (D-59 ở MODULES.md, A-120, A-130)
phu_thuoc: [28, 20, 11]
features: [F-07-01, F-07-02, F-07-03, F-07-04, F-07-06, F-07-07]
tables:
  - sql-table/StayDeclaration.sql | chu-dinh-nghia
  - sql-table/StayDeclarationHistory.sql | chu-dinh-nghia
  - sql-table/StayDeclarationExport.sql | chu-dinh-nghia
  - sql-table/CommandRequest.sql | doc-ghi
  - sql-table/Customer.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
  - sql-table/Reservation.sql | chi-doc
  - sql-table/ReservationRoom.sql | chi-doc
  - sql-table/ReservationRoomCustomer.sql | chi-doc
  - sql-table/Room.sql | chi-doc
  - sql-table/RoomType.sql | chi-doc
  - sql-table/StayDeclarationSetting.sql | chi-doc
  - sql-table/TimeSystem.sql | chi-doc
---

# 37 — Declaration

> Prompt module v2 sinh ngày 2026-11-21 bởi `/plan-modules --cap-nhat` từ `../MODULES.md` §9.37 (nguồn sự thật — prompt này chỉ trỏ tới). **AI không tự chạy**: dev review rồi gõ `/gen-module 37`.

## Mục tiêu

Lập và hiển thị danh sách khách đã đến cần khai báo lưu trú theo giờ Check-in thực: họ tên, quốc tịch, số giấy tờ cùng loại giấy tờ, ngày đến, trạng thái khai báo (năm trạng thái KB.*) và các mục còn thiếu.

Module #37/48 · lớp L8 · loại 🔁 · luồng ✅ (mọi chức năng đã chốt). Controller = tên spec = `Declaration` (entity gốc `StayDeclaration`).

## Điều kiện trước

- Hạ tầng: **H2** (bảng nền tảng + `SeedLedger`) đã có trong CSDL; **H1** `HotelContext` (lọc `HotelId`, A-10) đã dựng; **H3** cổng sự kiện `IEventPublisher` (chức năng nhắc EV); **H4** Worker (`{app_be}/App.Worker`, D-06).
- Module phải ✔ trước (phụ thuộc cứng): #28 Reservation (prompt `28-Reservation.md`) · #20 Customer (prompt `20-Customer.md`) · #11 Room (prompt `11-Room.md`)
- Bảng của module khác chức năng này dùng (`CommandRequest`, `Customer`, `Hotel`, `Reservation`, `ReservationRoom`, `ReservationRoomCustomer`, `Room`, `StayDeclarationSetting`, `TimeSystem`): **có thì dùng nguyên, chưa có thì tạo phần thiếu** (model + repository — rules.md B1–B2); không sở hữu, không sửa DDL.

## SQL

- sql-table/StayDeclaration.sql
- sql-table/StayDeclarationHistory.sql
- sql-table/StayDeclarationExport.sql
- sql-table/CommandRequest.sql
- sql-table/Customer.sql
- sql-table/Hotel.sql
- sql-table/Reservation.sql
- sql-table/ReservationRoom.sql
- sql-table/ReservationRoomCustomer.sql
- sql-table/Room.sql
- sql-table/RoomType.sql
- sql-table/StayDeclarationSetting.sql
- sql-table/TimeSystem.sql

## Hint

(vào `/sql-interview`; **không dán DDL** — đọc các tệp ở mục SQL)

- Spec `Declaration`: root `StayDeclaration` + `StayDeclarationHistory` + `StayDeclarationExport` (bảng con / liên kết); `StayDeclaration` 36 cột · `StayDeclarationHistory` 9 cột · `StayDeclarationExport` 13 cột.
- Quy ước chung PMS (`../../_architecture/_session/conventions.md`): schema `dbo`, `Id int IDENTITY`, `Status bit`, KHÔNG khoá ngoại vật lý, 4 cột kiểm toán AUD4 (`CreatedUser int NOT NULL`, ghi `0` = Hệ thống cho dữ liệu nạp), collation `Vietnamese_100_CI_AS` ◐ (A-59, A-60).
- Quy tắc nghiệp vụ: các dòng `R-…` của 6 chức năng (`F-07-01-danh-sach-khach-can-khai-bao`, `F-07-02-xuat-file-khai-bao`, `F-07-03-xac-nhan-da-khai-bao-xu-ly-loi-va-khai`, `F-07-04-nhac-khai-bao-qua-han`, `F-07-06-du-lieu-ca-nhan-khi-an-danh-hoa-va-gop`, `F-07-07-danh-sach-khach-luu-tru-giao-cong-an`) ở `../../_architecture/features/` — nguồn chuẩn; mã lỗi và nhật ký theo từng dòng.
- Nhật ký đổi giá trị: `adm.Log` một dòng mỗi trường (A-67). Mọi truy vấn lọc theo `HotelId` (H1).

## Chức năng

| Mã | Chức năng | Trạng thái |
|---|---|---|
| F-07-01 | Danh sách khách cần khai báo | chot |
| F-07-02 | Xuất file khai báo | chot |
| F-07-03 | Xác nhận đã khai báo, xử lý lỗi và khai báo lại | chot |
| F-07-04 | Nhắc khai báo quá hạn | chot |
| F-07-06 | Dữ liệu cá nhân khi ẩn danh hoá và gộp khách | chot |
| F-07-07 | Danh sách khách lưu trú giao cơ quan công an | chot |

## Màn hình

| # | Màn | Loại | Khung FE | Chức năng | Đề xuất UI/UX |
|---|---|---|---|---|---|
| M1 | Danh sách khách cần khai báo | danh sách | list | F-07-01 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-07-01 (M1) |
| M2 | Hộp chi tiết hồ sơ (dialog-xl, chỉ đọc) | hộp thoại | detail-dialog | F-07-01 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-07-01 (M2) |
| M3 | Kết quả làm mới (confirm thông báo, dialog-md) | hộp thoại | confirm | F-07-01 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-07-01 (M3) |
| M4 | Xuất file khai báo | danh sách | list | F-07-02 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-07-02 (M1) |
| M5 | Hộp xác nhận xuất (dialog-md) | hộp thoại | confirm | F-07-02 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-07-02 (M2) |
| M6 | Kết quả xuất (dialog-lg) | — | — | F-07-02 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-07-02 (M3) |
| M7 | Xác nhận đã khai báo | danh sách | list | F-07-03 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-07-03 (M1) |
| M8 | Hộp xác nhận đã khai báo (dialog-md) | hộp thoại | confirm | F-07-03 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-07-03 (M2) |
| M9 | Hộp báo lỗi (dialog-md) | hộp thoại | confirm | F-07-03 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-07-03 (M3) |
| M10 | Hộp khai báo lại (dialog-md) | hộp thoại | confirm | F-07-03 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-07-03 (M4) |
| M11 | Kết quả từng dòng (dialog-lg) | — | — | F-07-03 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-07-03 (M5) |
| M12 | Nhắc khai báo quá hạn | danh sách | list | F-07-04 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-07-04 (M1) |
| M13 | Đã dọn | — | — | F-07-06 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-07-06 (M1) |
| M14 | Chờ dọn khi hết thời hạn lưu | — | — | F-07-06 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-07-06 (M2) |
| M15 | Hết thời hạn lưu | — | — | F-07-06 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-07-06 (M3) |
| M16 | Danh sách khách lưu trú | trang | analytics-dashboard | F-07-07 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-07-07 (M1) |

## Quyền cần seed

- Bộ sinh (chỉ ĐỌC): `Declaration/Index · Detail · Export`; thao tác ghi đi qua hành động riêng bên dưới — KHÔNG seed `Edit` / `Delete` nếu chức năng không có (xem quy tắc `R-…`).
- Riêng (tệp luồng §3): `Declaration/Confirm`, `Declaration/Export`, `Declaration/Redeclare`, `Declaration/ReportError`, `Declaration/Retry`.
- Đăng ký ở SSO (`permission_registry: sso`): script khuôn `sso-register-functions.sql`, `@AppCode = hms` — dev tự chạy. Tên quyền theo `Controller/Action`; mã hành động SRS chỉ là cột truy vết (A-09).

## Cần kiểm

- `/spec-lint`: R33–R35 (3 entity, không vượt 5), R74 (tên controller `Declaration` duy nhất toàn repo — đã kiểm với 60 controller lõi), R66 (`screens-check`), R79/R78 (script SQL).
- Khớp `../../_architecture/features/`: chạy `node scripts/features/check-features.mjs --app PMS` (0 lỗi) và `check-flow-keys` (0 lỗi) sau khi sinh; lệch ⇒ sửa tệp chức năng / `sql-table` TRƯỚC, mã sau.
- `/review` + `/fe-review` (hoãn `/test` — S11).

## Chạy tay sau khi sinh

- Seed quyền SSO (mục "Quyền cần seed"); dev chạy script, không chạy trên CSDL thật khi chưa duyệt.
- Kiểm: người dùng khách sạn A KHÔNG đọc / sửa được bản ghi khách sạn B (A-10 — test M15 số 4 của SRS).
- Cập nhật `MODULES.md` mục 2 (cột TT), 8, 10 bằng `/plan-modules --app PMS --cap-nhat`.

## Còn mở

- `Q-05` (ẩn danh hoá khách mâu thuẫn với nhật ký bất biến): chờ pháp chế NĐ 13/2023 — KHÔNG chặn thiết kế (A-81); các tệp chức năng liên quan giữ mã này ở `open:`.
- Điểm mở SRS (`OQ-…`) và bảng "Điểm cần dev quyết" của mục Giao diện: dev đã chốt theo mặc định (đợt 1: A-67; đợt 2–5: A-81, 2026-11-21) — ghi ở mục `## Còn mở` của từng tệp chức năng.
