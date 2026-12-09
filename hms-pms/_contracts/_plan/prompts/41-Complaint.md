---
module: Complaint
module_no: 13
plan_no: 41
controller: Complaint
route: api/main/Complaint
loai: nghiep-vu
luong: chot
trang_thai: da-sinh   # đã sinh BE + FE đủ chức năng 2026-12-01 (D-61 ở MODULES.md, A-116)
phu_thuoc: [28, 11, 5, 31]
features: [F-13-01, F-13-02, F-13-03, F-13-04]
tables:
  - sql-table/Complaint.sql | chu-dinh-nghia
  - sql-table/CommandRequest.sql | doc-ghi
  - sql-table/ComplaintCategory.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
  - sql-table/HotelServiceBinding.sql | chi-doc
  - sql-table/Reservation.sql | chi-doc
  - sql-table/ReservationRoom.sql | chi-doc
  - sql-table/ReservationRoomCustomer.sql | chi-doc
  - sql-table/Room.sql | chi-doc
  - sql-table/Service.sql | chi-doc
  - sql-table/TimeSystem.sql | chi-doc
  - sql-table/Transaction.sql | chi-doc
---

# 41 — Complaint

> Prompt module v2 sinh ngày 2026-11-21 bởi `/plan-modules --cap-nhat` từ `../MODULES.md` §9.41 (nguồn sự thật — prompt này chỉ trỏ tới). **AI không tự chạy**: dev review rồi gõ `/gen-module 41`.

## Mục tiêu

Ghi nhận khiếu nại của khách gắn với MỘT đơn đặt phòng của khách sạn đang mở, kèm loại khiếu nại, mức độ, phòng liên quan (tuỳ chọn) và mô tả; sửa nội dung khi khiếu nại còn thuộc nhóm Chưa xử lý xong.

Module #41/48 · lớp L10 · loại 🔁 · luồng ✅ (mọi chức năng đã chốt). Controller = tên spec = `Complaint`.

## Điều kiện trước

- Hạ tầng: **H2** (bảng nền tảng + `SeedLedger`) đã có trong CSDL; **H1** `HotelContext` (lọc `HotelId`, A-10) đã dựng; **H3** cổng sự kiện `IEventPublisher` (chức năng nhắc EV).
- Module phải ✔ trước (phụ thuộc cứng): #28 Reservation (prompt `28-Reservation.md`) · #11 Room (prompt `11-Room.md`) · #5 ComplaintCategory (prompt `05-ComplaintCategory.md`) · #31 Folio (prompt `31-Folio.md`)
- Bảng của module khác chức năng này dùng (`CommandRequest`, `ComplaintCategory`, `Hotel`, `HotelServiceBinding`, `Reservation`, `ReservationRoom`, `ReservationRoomCustomer`, `Room`, `Service`, `TimeSystem`, `Transaction`): **có thì dùng nguyên, chưa có thì tạo phần thiếu** (model + repository — rules.md B1–B2); không sở hữu, không sửa DDL.

## SQL

- sql-table/Complaint.sql
- sql-table/CommandRequest.sql
- sql-table/ComplaintCategory.sql
- sql-table/Hotel.sql
- sql-table/HotelServiceBinding.sql
- sql-table/Reservation.sql
- sql-table/ReservationRoom.sql
- sql-table/ReservationRoomCustomer.sql
- sql-table/Room.sql
- sql-table/Service.sql
- sql-table/TimeSystem.sql
- sql-table/Transaction.sql

## Hint

(vào `/sql-interview`; **không dán DDL** — đọc các tệp ở mục SQL)

- Spec `Complaint`: MỘT entity `Complaint` (19 cột).
- Quy ước chung PMS (`../../_architecture/_session/conventions.md`): schema `dbo`, `Id int IDENTITY`, `Status bit`, KHÔNG khoá ngoại vật lý, 4 cột kiểm toán AUD4 (`CreatedUser int NOT NULL`, ghi `0` = Hệ thống cho dữ liệu nạp), collation `Vietnamese_100_CI_AS` ◐ (A-59, A-60).
- Quy tắc nghiệp vụ: các dòng `R-…` của 4 chức năng (`F-13-01-ghi-khieu-nai`, `F-13-02-den-bu-bang-tien`, `F-13-03-theo-doi-xu-ly`, `F-13-04-danh-sach-va-tim-kiem-khieu-nai`) ở `../../_architecture/features/` — nguồn chuẩn; mã lỗi và nhật ký theo từng dòng.
- Nhật ký đổi giá trị: `adm.Log` một dòng mỗi trường (A-67). Mọi truy vấn lọc theo `HotelId` (H1).

## Chức năng

| Mã | Chức năng | Trạng thái |
|---|---|---|
| F-13-01 | Ghi khiếu nại | chot |
| F-13-02 | Đền bù bằng tiền | chot |
| F-13-03 | Theo dõi xử lý | chot |
| F-13-04 | Danh sách và tìm kiếm khiếu nại | chot |

## Màn hình

| # | Màn | Loại | Khung FE | Chức năng | Đề xuất UI/UX |
|---|---|---|---|---|---|
| M1 | Hộp Ghi khiếu nại / Sửa khiếu nại (dialog-lg) | hộp thoại | form-dialog | F-13-01 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-13-01 (M1) |
| M2 | Hộp cảnh báo trùng (dialog-md) | hộp thoại | confirm | F-13-01 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-13-01 (M2) |
| M3 | Khối Đền bù (trong chi tiết khiếu nại) | — | — | F-13-02 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-13-02 (M1) |
| M4 | Hộp ghi đền bù (dialog-lg) | hộp thoại | form-dialog | F-13-02 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-13-02 (M2) |
| M5 | Hộp xác nhận ghi đền bù (confirm, dialog-md) | hộp thoại | confirm | F-13-02 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-13-02 (M3) |
| M6 | Hộp gắn đền bù đã ghi (dialog-xl) | hộp thoại | form-dialog | F-13-02 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-13-02 (M4) |
| M7 | Hộp xác nhận gắn (confirm, dialog-md) | hộp thoại | confirm | F-13-02 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-13-02 (M5) |
| M8 | Hộp gỡ gắn đền bù (confirm có lý do, dialog-md, confirmWithNote của lõi) | hộp thoại | confirm | F-13-02 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-13-02 (M6) |
| M9 | Chi tiết khiếu nại (dialog-xl, chỉ đọc, footer chỉ nút Đóng) | hộp thoại | detail-dialog | F-13-03 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-13-03 (M1) |
| M10 | Hộp phân công (dialog-md) | hộp thoại | form-dialog | F-13-03 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-13-03 (M2) |
| M11 | Hộp đã xử lý xong (dialog-md) | hộp thoại | form-dialog | F-13-03 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-13-03 (M3) |
| M12 | Hộp mở lại (dialog-md) | hộp thoại | form-dialog | F-13-03 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-13-03 (M4) |
| M13 | Hộp gắn hoàn tiền (dialog-xl) | hộp thoại | form-dialog | F-13-03 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-13-03 (M5) |
| M14 | Hộp gỡ gắn hoàn tiền (confirm có lý do, dialog-md, confirmWithNote của lõi) | hộp thoại | confirm | F-13-03 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-13-03 (M6) |
| M15 | Danh sách khiếu nại | danh sách | list | F-13-04 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-13-04 (M1) |

## Quyền cần seed

- Bộ sinh (chỉ ĐỌC): `Complaint/Index · Detail · Export`; thao tác ghi đi qua hành động riêng bên dưới — KHÔNG seed `Edit` / `Delete` nếu chức năng không có (xem quy tắc `R-…`).
- Riêng (tệp luồng §3): `Complaint/Compensate`, `Complaint/Create`, `Complaint/Reopen`, `Complaint/Resolve`, `Complaint/Start`.
- Đăng ký ở SSO (`permission_registry: sso`): script khuôn `sso-register-functions.sql`, `@AppCode = hms` — dev tự chạy. Tên quyền theo `Controller/Action`; mã hành động SRS chỉ là cột truy vết (A-09).

## Cần kiểm

- `/spec-lint`: R33–R35 (1 entity, không vượt 5), R74 (tên controller `Complaint` duy nhất toàn repo — đã kiểm với 60 controller lõi), R66 (`screens-check`), R79/R78 (script SQL).
- Khớp `../../_architecture/features/`: chạy `node scripts/features/check-features.mjs --app PMS` (0 lỗi) và `check-flow-keys` (0 lỗi) sau khi sinh; lệch ⇒ sửa tệp chức năng / `sql-table` TRƯỚC, mã sau.
- `/review` + `/fe-review` (hoãn `/test` — S11).

## Chạy tay sau khi sinh

- Seed quyền SSO (mục "Quyền cần seed"); dev chạy script, không chạy trên CSDL thật khi chưa duyệt.
- Kiểm: người dùng khách sạn A KHÔNG đọc / sửa được bản ghi khách sạn B (A-10 — test M15 số 4 của SRS).
- Cập nhật `MODULES.md` mục 2 (cột TT), 8, 10 bằng `/plan-modules --app PMS --cap-nhat`.

## Còn mở

- Không có mã mở ở tệp chức năng.
- Điểm mở SRS (`OQ-…`) và bảng "Điểm cần dev quyết" của mục Giao diện: dev đã chốt theo mặc định (đợt 1: A-67; đợt 2–5: A-81, 2026-11-21) — ghi ở mục `## Còn mở` của từng tệp chức năng.
