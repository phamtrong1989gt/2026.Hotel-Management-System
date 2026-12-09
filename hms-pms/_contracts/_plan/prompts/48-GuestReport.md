---
module: GuestReport
module_no: 15
plan_no: 48
controller: GuestReport
route: api/main/GuestReport
loai: xem
luong: chot
trang_thai: da-sinh   # đã sinh BE + FE 2026-12-01 (D-67 ở MODULES.md, A-133)
phu_thuoc: []
features: [F-15-14, F-15-15, F-15-16, F-15-17, F-15-18, F-15-19]
tables:
  - sql-table/Customer.sql | chi-doc
  - sql-table/GuestClass.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
  - sql-table/HotelServiceBinding.sql | chi-doc
  - sql-table/Partner.sql | chi-doc
  - sql-table/PartnerGroup.sql | chi-doc
  - sql-table/PartnerReceipt.sql | chi-doc
  - sql-table/PartnerReceiptAllocation.sql | chi-doc
  - sql-table/Reservation.sql | chi-doc
  - sql-table/ReservationRoom.sql | chi-doc
  - sql-table/ReservationRoomCustomer.sql | chi-doc
  - sql-table/Room.sql | chi-doc
  - sql-table/RoomType.sql | chi-doc
  - sql-table/Service.sql | chi-doc
  - sql-table/ServiceType.sql | chi-doc
  - sql-table/TimeSystem.sql | chi-doc
  - sql-table/Transaction.sql | chi-doc
  - sql-table/TransactionItem.sql | chi-doc
---

# 48 — GuestReport

> Prompt module v2 sinh ngày 2026-11-21 bởi `/plan-modules --cap-nhat` từ `../MODULES.md` §9.48 (nguồn sự thật — prompt này chỉ trỏ tới). **AI không tự chạy**: dev review rồi gõ `/gen-module 48`.

## Mục tiêu

Cho Quản lý khách sạn và Chủ sở hữu xem số khách khác nhau đã lưu trú trong một khoảng ngày của MỘT khách sạn, nhóm theo quốc tịch (kèm cờ khách trong nước) hoặc theo hạng khách, để biết cơ cấu khách.

Module #48/48 · lớp L12 · loại 📊 · luồng ✅ (mọi chức năng đã chốt). Controller = tên spec = `GuestReport`.

## Điều kiện trước

- Hạ tầng: **H2** (bảng nền tảng + `SeedLedger`) đã có trong CSDL; **H1** `HotelContext` (lọc `HotelId`, A-10) đã dựng; **H3** cổng sự kiện `IEventPublisher` (chức năng nhắc EV).
- Module phải ✔ trước (phụ thuộc cứng): không.
- Bảng của module khác chức năng này dùng (`Customer`, `GuestClass`, `Hotel`, `HotelServiceBinding`, `Partner`, `PartnerGroup`, `PartnerReceipt`, `PartnerReceiptAllocation`, `Reservation`, `ReservationRoom`, `ReservationRoomCustomer`, `Room`, `RoomType`, `Service`, `ServiceType`, `TimeSystem`, `Transaction`, `TransactionItem`): **có thì dùng nguyên, chưa có thì tạo phần thiếu** (model + repository — rules.md B1–B2); không sở hữu, không sửa DDL.

## SQL

- sql-table/Customer.sql
- sql-table/GuestClass.sql
- sql-table/Hotel.sql
- sql-table/HotelServiceBinding.sql
- sql-table/Partner.sql
- sql-table/PartnerGroup.sql
- sql-table/PartnerReceipt.sql
- sql-table/PartnerReceiptAllocation.sql
- sql-table/Reservation.sql
- sql-table/ReservationRoom.sql
- sql-table/ReservationRoomCustomer.sql
- sql-table/Room.sql
- sql-table/RoomType.sql
- sql-table/Service.sql
- sql-table/ServiceType.sql
- sql-table/TimeSystem.sql
- sql-table/Transaction.sql
- sql-table/TransactionItem.sql

## Hint

(vào `/sql-interview`; **không dán DDL** — đọc các tệp ở mục SQL)

- Spec `GuestReport`: module KHÔNG có bảng sở hữu — đọc dữ liệu qua khung nhìn / bảng của module khác (làm tay hoặc `/vibe`, không qua bộ sinh CRUD).
- Quy ước chung PMS (`../../_architecture/_session/conventions.md`): schema `dbo`, `Id int IDENTITY`, `Status bit`, KHÔNG khoá ngoại vật lý, 4 cột kiểm toán AUD4 (`CreatedUser int NOT NULL`, ghi `0` = Hệ thống cho dữ liệu nạp), collation `Vietnamese_100_CI_AS` ◐ (A-59, A-60).
- Quy tắc nghiệp vụ: các dòng `R-…` của 6 chức năng (`F-15-14-khach-theo-quoc-tich-va-hang-khach`, `F-15-15-ty-le-huy-va-noshow`, `F-15-16-so-dem-luu-tru-trung-binh-va-so-khach`, `F-15-17-danh-sach-dich-vu-su-dung`, `F-15-18-bao-cao-thanh-toan-cua-khach`, `F-15-19-bao-cao-theo-don`) ở `../../_architecture/features/` — nguồn chuẩn; mã lỗi và nhật ký theo từng dòng.
- Nhật ký đổi giá trị: `adm.Log` một dòng mỗi trường (A-67). Mọi truy vấn lọc theo `HotelId` (H1).

## Chức năng

| Mã | Chức năng | Trạng thái |
|---|---|---|
| F-15-14 | Khách theo quốc tịch và hạng khách | chot |
| F-15-15 | Tỷ lệ huỷ và NoShow | chot |
| F-15-16 | Số đêm lưu trú trung bình và số khách | chot |
| F-15-17 | Danh sách dịch vụ sử dụng | chot |
| F-15-18 | Báo cáo thanh toán của khách | chot |
| F-15-19 | Báo cáo theo đơn | chot |

## Màn hình

| # | Màn | Loại | Khung FE | Chức năng | Đề xuất UI/UX |
|---|---|---|---|---|---|
| M1 | Màn của Khách theo quốc tịch và hạng khách — xem mục Giao diện | — | — | F-15-14 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-15-14 |
| M2 | Màn của Tỷ lệ huỷ và NoShow — xem mục Giao diện | — | — | F-15-15 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-15-15 |
| M3 | Báo cáo | trang | analytics-dashboard | F-15-16 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-15-16 (M1) |
| M4 | Báo cáo | trang | analytics-dashboard | F-15-17 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-15-17 (M1) |
| M5 | Báo cáo | trang | analytics-dashboard | F-15-18 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-15-18 (M1) |
| M6 | Báo cáo | trang | analytics-dashboard | F-15-19 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-15-19 (M1) |

Màn xem: không có — thông tin xem ngay trong lưới và các hộp thao tác (luật D11; `[AI đề xuất]`, dev duyệt ở `/sql-interview`).

## Quyền cần seed

- Module KHÔNG có bảng sở hữu: quyền `GuestReport/Index` (+ `Export` / hành động riêng theo chức năng); làm tay hoặc `/vibe`, không qua bộ sinh CRUD.
- Đăng ký ở SSO (`permission_registry: sso`): script khuôn `sso-register-functions.sql`, `@AppCode = hms` — dev tự chạy. Tên quyền theo `Controller/Action`; mã hành động SRS chỉ là cột truy vết (A-09).

## Cần kiểm

- `/spec-lint`: R33–R35 (không có entity, không vượt 5), R74 (tên controller `GuestReport` duy nhất toàn repo — đã kiểm với 60 controller lõi), R66 (`screens-check`), R79/R78 (script SQL).
- Khớp `../../_architecture/features/`: chạy `node scripts/features/check-features.mjs --app PMS` (0 lỗi) và `check-flow-keys` (0 lỗi) sau khi sinh; lệch ⇒ sửa tệp chức năng / `sql-table` TRƯỚC, mã sau.
- `/review` + `/fe-review` (hoãn `/test` — S11).

## Chạy tay sau khi sinh

- Seed quyền SSO (mục "Quyền cần seed"); dev chạy script, không chạy trên CSDL thật khi chưa duyệt.
- Kiểm: người dùng khách sạn A KHÔNG đọc / sửa được bản ghi khách sạn B (A-10 — test M15 số 4 của SRS).
- Cập nhật `MODULES.md` mục 2 (cột TT), 8, 10 bằng `/plan-modules --app PMS --cap-nhat`.

## Còn mở

- Không có mã mở ở tệp chức năng.
- Điểm mở SRS (`OQ-…`) và bảng "Điểm cần dev quyết" của mục Giao diện: dev đã chốt theo mặc định (đợt 1: A-67; đợt 2–5: A-81, 2026-11-21) — ghi ở mục `## Còn mở` của từng tệp chức năng.
