---
module: OperationsReport
module_no: 15
plan_no: 47
controller: OperationsReport
route: api/main/OperationsReport
loai: xem
luong: chot
trang_thai: da-sinh   # đã sinh BE + FE 2026-12-01 (D-64 ở MODULES.md, A-128, A-131)
phu_thuoc: []
features: [F-15-05, F-15-06, F-15-07, F-15-09, F-15-10, F-15-12]
tables:
  - sql-table/Customer.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
  - sql-table/HotelServiceBinding.sql | chi-doc
  - sql-table/NightAuditAvailability.sql | chi-doc
  - sql-table/NightAuditLog.sql | chi-doc
  - sql-table/Partner.sql | chi-doc
  - sql-table/PartnerGroup.sql | chi-doc
  - sql-table/PartnerReceipt.sql | chi-doc
  - sql-table/PartnerReceiptAllocation.sql | chi-doc
  - sql-table/Product.sql | chi-doc
  - sql-table/Reservation.sql | chi-doc
  - sql-table/ReservationRoom.sql | chi-doc
  - sql-table/ReservationRoomCustomer.sql | chi-doc
  - sql-table/Room.sql | chi-doc
  - sql-table/RoomBlock.sql | chi-doc
  - sql-table/RoomType.sql | chi-doc
  - sql-table/Service.sql | chi-doc
  - sql-table/ServiceType.sql | chi-doc
  - sql-table/StayDeclaration.sql | chi-doc
  - sql-table/StockCount.sql | chi-doc
  - sql-table/StockCountLine.sql | chi-doc
  - sql-table/StockMovement.sql | chi-doc
  - sql-table/TimeSystem.sql | chi-doc
  - sql-table/Transaction.sql | chi-doc
  - sql-table/TransactionItem.sql | chi-doc
  - sql-table/Unit.sql | chi-doc
  - sql-table/Warehouse.sql | chi-doc
---

# 47 — OperationsReport

> Prompt module v2 sinh ngày 2026-11-21 bởi `/plan-modules --cap-nhat` từ `../MODULES.md` §9.47 (nguồn sự thật — prompt này chỉ trỏ tới). **AI không tự chạy**: dev review rồi gõ `/gen-module 47`.

## Mục tiêu

Cho Lễ tân và Kế toán xem công nợ đang mở của MỘT khách sạn trên ba thẻ.

Module #47/48 · lớp L12 · loại 📊 · luồng ✅ (mọi chức năng đã chốt). Controller = tên spec = `OperationsReport`.

## Điều kiện trước

- Hạ tầng: **H2** (bảng nền tảng + `SeedLedger`) đã có trong CSDL; **H1** `HotelContext` (lọc `HotelId`, A-10) đã dựng; **H3** cổng sự kiện `IEventPublisher` (chức năng nhắc EV).
- Module phải ✔ trước (phụ thuộc cứng): không.
- Bảng của module khác chức năng này dùng (`Customer`, `Hotel`, `HotelServiceBinding`, `NightAuditAvailability`, `NightAuditLog`, `Partner`, `PartnerGroup`, `PartnerReceipt`, `PartnerReceiptAllocation`, `Product`, `Reservation`, `ReservationRoom`, `ReservationRoomCustomer`, `Room`, `RoomBlock`, `RoomType`, `Service`, `ServiceType`, `StayDeclaration`, `StockCount`, `StockCountLine`, `StockMovement`, `TimeSystem`, `Transaction`, `TransactionItem`, `Unit`, `Warehouse`): **có thì dùng nguyên, chưa có thì tạo phần thiếu** (model + repository — rules.md B1–B2); không sở hữu, không sửa DDL.

## SQL

- sql-table/Customer.sql
- sql-table/Hotel.sql
- sql-table/HotelServiceBinding.sql
- sql-table/NightAuditAvailability.sql
- sql-table/NightAuditLog.sql
- sql-table/Partner.sql
- sql-table/PartnerGroup.sql
- sql-table/PartnerReceipt.sql
- sql-table/PartnerReceiptAllocation.sql
- sql-table/Product.sql
- sql-table/Reservation.sql
- sql-table/ReservationRoom.sql
- sql-table/ReservationRoomCustomer.sql
- sql-table/Room.sql
- sql-table/RoomBlock.sql
- sql-table/RoomType.sql
- sql-table/Service.sql
- sql-table/ServiceType.sql
- sql-table/StayDeclaration.sql
- sql-table/StockCount.sql
- sql-table/StockCountLine.sql
- sql-table/StockMovement.sql
- sql-table/TimeSystem.sql
- sql-table/Transaction.sql
- sql-table/TransactionItem.sql
- sql-table/Unit.sql
- sql-table/Warehouse.sql

## Hint

(vào `/sql-interview`; **không dán DDL** — đọc các tệp ở mục SQL)

- Spec `OperationsReport`: module KHÔNG có bảng sở hữu — đọc dữ liệu qua khung nhìn / bảng của module khác (làm tay hoặc `/vibe`, không qua bộ sinh CRUD).
- Quy ước chung PMS (`../../_architecture/_session/conventions.md`): schema `dbo`, `Id int IDENTITY`, `Status bit`, KHÔNG khoá ngoại vật lý, 4 cột kiểm toán AUD4 (`CreatedUser int NOT NULL`, ghi `0` = Hệ thống cho dữ liệu nạp), collation `Vietnamese_100_CI_AS` ◐ (A-59, A-60).
- Quy tắc nghiệp vụ: các dòng `R-…` của 6 chức năng (`F-15-05-so-cong-no-dang-mo-guest-ledger-tien-coc`, `F-15-06-danh-sach-khach-den-va-di-arrival-va`, `F-15-07-bao-cao-nhanh-cuoi-ngay-cua-quan-ly`, `F-15-09-ton-kho`, `F-15-10-dashboard-cua-quan-ly-khach-san`, `F-15-12-bao-cao-kiem-soat-noi-bo`) ở `../../_architecture/features/` — nguồn chuẩn; mã lỗi và nhật ký theo từng dòng.
- Nhật ký đổi giá trị: `adm.Log` một dòng mỗi trường (A-67). Mọi truy vấn lọc theo `HotelId` (H1).

## Chức năng

| Mã | Chức năng | Trạng thái |
|---|---|---|
| F-15-05 | Sổ công nợ đang mở (Guest Ledger, tiền cọc nhận trước và City Ledger) | chot |
| F-15-06 | Danh sách khách đến và đi (Arrival, Departure) | chot |
| F-15-07 | Báo cáo nhanh cuối ngày của quản lý (Daily Flash) | chot |
| F-15-09 | Báo cáo tồn kho | chot |
| F-15-10 | Dashboard của quản lý khách sạn | chot |
| F-15-12 | Báo cáo kiểm soát nội bộ | chot |

## Màn hình

| # | Màn | Loại | Khung FE | Chức năng | Đề xuất UI/UX |
|---|---|---|---|---|---|
| M1 | Sổ công nợ đang mở | — | — | F-15-05 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-15-05 (M1) |
| M2 | Hộp chi tiết tiền cọc (dialog-md, chỉ đọc) | hộp thoại | detail-dialog | F-15-05 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-15-05 (M2) |
| M3 | Hộp chi tiết công nợ đối tác (dialog-lg, chỉ đọc) | hộp thoại | detail-dialog | F-15-05 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-15-05 (M3) |
| M4 | Màn Danh sách khách đến và đi | — | — | F-15-06 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-15-06 (M1) |
| M5 | Hộp xem phòng-đơn của một đơn (chỉ khi bật Gom theo đơn) | — | — | F-15-06 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-15-06 (M2) |
| M6 | Màn Báo cáo nhanh cuối ngày | — | — | F-15-07 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-15-07 (M1) |
| M7 | Màn Báo cáo tồn kho | — | — | F-15-09 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-15-09 (M1) |
| M8 | Hộp biến động kho của sản phẩm | hộp thoại | detail-dialog | F-15-09 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-15-09 (M2) |
| M9 | Màn Dashboard | — | — | F-15-10 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-15-10 (M1) |
| M10 | Màn của Báo cáo kiểm soát nội bộ — xem mục Giao diện | — | — | F-15-12 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-15-12 |

## Quyền cần seed

- Module KHÔNG có bảng sở hữu: quyền `OperationsReport/Index` (+ `Export` / hành động riêng theo chức năng); làm tay hoặc `/vibe`, không qua bộ sinh CRUD.
- Đăng ký ở SSO (`permission_registry: sso`): script khuôn `sso-register-functions.sql`, `@AppCode = hms` — dev tự chạy. Tên quyền theo `Controller/Action`; mã hành động SRS chỉ là cột truy vết (A-09).

## Cần kiểm

- `/spec-lint`: R33–R35 (không có entity, không vượt 5), R74 (tên controller `OperationsReport` duy nhất toàn repo — đã kiểm với 60 controller lõi), R66 (`screens-check`), R79/R78 (script SQL).
- Khớp `../../_architecture/features/`: chạy `node scripts/features/check-features.mjs --app PMS` (0 lỗi) và `check-flow-keys` (0 lỗi) sau khi sinh; lệch ⇒ sửa tệp chức năng / `sql-table` TRƯỚC, mã sau.
- `/review` + `/fe-review` (hoãn `/test` — S11).

## Chạy tay sau khi sinh

- Seed quyền SSO (mục "Quyền cần seed"); dev chạy script, không chạy trên CSDL thật khi chưa duyệt.
- Kiểm: người dùng khách sạn A KHÔNG đọc / sửa được bản ghi khách sạn B (A-10 — test M15 số 4 của SRS).
- Cập nhật `MODULES.md` mục 2 (cột TT), 8, 10 bằng `/plan-modules --app PMS --cap-nhat`.

## Còn mở

- Không có mã mở ở tệp chức năng.
- Điểm mở SRS (`OQ-…`) và bảng "Điểm cần dev quyết" của mục Giao diện: dev đã chốt theo mặc định (đợt 1: A-67; đợt 2–5: A-81, 2026-11-21) — ghi ở mục `## Còn mở` của từng tệp chức năng.
