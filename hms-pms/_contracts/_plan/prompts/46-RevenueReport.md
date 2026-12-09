---
module: RevenueReport
module_no: 15
plan_no: 46
controller: RevenueReport
route: api/main/RevenueReport
loai: xem
luong: chot
trang_thai: da-sinh   # đã sinh BE + FE 2026-12-01 (D-56 ở MODULES.md, A-124, A-131)
phu_thuoc: []
features: [F-15-01, F-15-02, F-15-03, F-15-04, F-15-08, F-15-11, F-15-13]
tables:
  - sql-table/EInvoice.sql | chi-doc
  - sql-table/EInvoiceReservation.sql | chi-doc
  - sql-table/EInvoiceTaxSummary.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
  - sql-table/HotelServiceBinding.sql | chi-doc
  - sql-table/NightAuditAvailability.sql | chi-doc
  - sql-table/NightAuditLog.sql | chi-doc
  - sql-table/Partner.sql | chi-doc
  - sql-table/PartnerGroup.sql | chi-doc
  - sql-table/PartnerReceipt.sql | chi-doc
  - sql-table/Reservation.sql | chi-doc
  - sql-table/ReservationRoom.sql | chi-doc
  - sql-table/Room.sql | chi-doc
  - sql-table/RoomBlock.sql | chi-doc
  - sql-table/RoomType.sql | chi-doc
  - sql-table/Service.sql | chi-doc
  - sql-table/ServiceType.sql | chi-doc
  - sql-table/TimeSystem.sql | chi-doc
  - sql-table/Transaction.sql | chi-doc
  - sql-table/Zone.sql | chi-doc
---

# 46 — RevenueReport

> Prompt module v2 sinh ngày 2026-11-21 bởi `/plan-modules --cap-nhat` từ `../MODULES.md` §9.46 (nguồn sự thật — prompt này chỉ trỏ tới). **AI không tự chạy**: dev review rồi gõ `/gen-module 46`.

## Mục tiêu

Cho Lễ tân và Quản lý khách sạn xem tỷ lệ phòng-đêm đã bán trên phòng-đêm khả dụng của MỘT khách sạn, theo từng ngày hoặc theo từng loại phòng, trong một khoảng ngày không vượt ngày hệ thống.

Module #46/48 · lớp L12 · loại 📊 · luồng ✅ (mọi chức năng đã chốt). Controller = tên spec = `RevenueReport`.

## Điều kiện trước

- Hạ tầng: **H2** (bảng nền tảng + `SeedLedger`) đã có trong CSDL; **H1** `HotelContext` (lọc `HotelId`, A-10) đã dựng.
- Module phải ✔ trước (phụ thuộc cứng): không.
- Bảng của module khác chức năng này dùng (`EInvoice`, `EInvoiceReservation`, `EInvoiceTaxSummary`, `Hotel`, `HotelServiceBinding`, `NightAuditAvailability`, `NightAuditLog`, `Partner`, `PartnerGroup`, `PartnerReceipt`, `Reservation`, `ReservationRoom`, `Room`, `RoomBlock`, `RoomType`, `Service`, `ServiceType`, `TimeSystem`, `Transaction`, `Zone`): **có thì dùng nguyên, chưa có thì tạo phần thiếu** (model + repository — rules.md B1–B2); không sở hữu, không sửa DDL.

## SQL

- sql-table/EInvoice.sql
- sql-table/EInvoiceReservation.sql
- sql-table/EInvoiceTaxSummary.sql
- sql-table/Hotel.sql
- sql-table/HotelServiceBinding.sql
- sql-table/NightAuditAvailability.sql
- sql-table/NightAuditLog.sql
- sql-table/Partner.sql
- sql-table/PartnerGroup.sql
- sql-table/PartnerReceipt.sql
- sql-table/Reservation.sql
- sql-table/ReservationRoom.sql
- sql-table/Room.sql
- sql-table/RoomBlock.sql
- sql-table/RoomType.sql
- sql-table/Service.sql
- sql-table/ServiceType.sql
- sql-table/TimeSystem.sql
- sql-table/Transaction.sql
- sql-table/Zone.sql

## Hint

(vào `/sql-interview`; **không dán DDL** — đọc các tệp ở mục SQL)

- Spec `RevenueReport`: module KHÔNG có bảng sở hữu — đọc dữ liệu qua khung nhìn / bảng của module khác (làm tay hoặc `/vibe`, không qua bộ sinh CRUD).
- Quy ước chung PMS (`../../_architecture/_session/conventions.md`): schema `dbo`, `Id int IDENTITY`, `Status bit`, KHÔNG khoá ngoại vật lý, 4 cột kiểm toán AUD4 (`CreatedUser int NOT NULL`, ghi `0` = Hệ thống cho dữ liệu nạp), collation `Vietnamese_100_CI_AS` ◐ (A-59, A-60).
- Quy tắc nghiệp vụ: các dòng `R-…` của 7 chức năng (`F-15-01-cong-suat-phong-occupancy`, `F-15-02-adr-gia-phong-binh-quan-thuc-thu`, `F-15-03-revpar-doanh-thu-tren-phong-kha-dung`, `F-15-04-doanh-thu-theo-nhom-dich-vu`, `F-15-08-bao-cao-night-audit`, `F-15-11-doi-chieu-doanh-thu-va-hoa-don`, `F-15-13-doanh-thu-va-so-dem-theo-nhom-nguon-khach-va-doi-tac`) ở `../../_architecture/features/` — nguồn chuẩn; mã lỗi và nhật ký theo từng dòng.
- Nhật ký đổi giá trị: `adm.Log` một dòng mỗi trường (A-67). Mọi truy vấn lọc theo `HotelId` (H1).

## Chức năng

| Mã | Chức năng | Trạng thái |
|---|---|---|
| F-15-01 | Công suất phòng (Occupancy) | chot |
| F-15-02 | ADR (giá phòng bình quân thực thu) | chot |
| F-15-03 | RevPAR (doanh thu trên phòng khả dụng) | chot |
| F-15-04 | Doanh thu theo nhóm dịch vụ | chot |
| F-15-08 | Báo cáo Night Audit | chot |
| F-15-11 | Đối chiếu doanh thu và hoá đơn | chot |
| F-15-13 | Doanh thu và số đêm theo nhóm nguồn khách và đối tác | chot |

## Màn hình

| # | Màn | Loại | Khung FE | Chức năng | Đề xuất UI/UX |
|---|---|---|---|---|---|
| M1 | Báo cáo công suất phòng | — | — | F-15-01 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-15-01 (M1) |
| M2 | Hộp chi tiết phòng bán (dialog-xl, chỉ đọc) | hộp thoại | detail-dialog | F-15-01 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-15-01 (M2) |
| M3 | Báo cáo ADR | — | — | F-15-02 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-15-02 (M1) |
| M4 | Báo cáo RevPAR | — | — | F-15-03 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-15-03 (M1) |
| M5 | Báo cáo doanh thu theo nhóm dịch vụ | — | — | F-15-04 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-15-04 (M1) |
| M6 | Hộp chi tiết giao dịch (dialog-fullscreen, chỉ đọc, không footer) | hộp thoại | detail-dialog | F-15-04 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-15-04 (M2) |
| M7 | Màn Báo cáo Night Audit | — | — | F-15-08 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-15-08 (M1) |
| M8 | Màn của Đối chiếu doanh thu và hoá đơn — xem mục Giao diện | — | — | F-15-11 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-15-11 |
| M9 | Màn của Doanh thu và số đêm theo nhóm nguồn khách và đối tác — xem mục Giao diện | — | — | F-15-13 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-15-13 |

## Quyền cần seed

- Module KHÔNG có bảng sở hữu: quyền `RevenueReport/Index` (+ `Export` / hành động riêng theo chức năng); làm tay hoặc `/vibe`, không qua bộ sinh CRUD.
- Đăng ký ở SSO (`permission_registry: sso`): script khuôn `sso-register-functions.sql`, `@AppCode = hms` — dev tự chạy. Tên quyền theo `Controller/Action`; mã hành động SRS chỉ là cột truy vết (A-09).

## Cần kiểm

- `/spec-lint`: R33–R35 (không có entity, không vượt 5), R74 (tên controller `RevenueReport` duy nhất toàn repo — đã kiểm với 60 controller lõi), R66 (`screens-check`), R79/R78 (script SQL).
- Khớp `../../_architecture/features/`: chạy `node scripts/features/check-features.mjs --app PMS` (0 lỗi) và `check-flow-keys` (0 lỗi) sau khi sinh; lệch ⇒ sửa tệp chức năng / `sql-table` TRƯỚC, mã sau.
- `/review` + `/fe-review` (hoãn `/test` — S11).

## Chạy tay sau khi sinh

- Seed quyền SSO (mục "Quyền cần seed"); dev chạy script, không chạy trên CSDL thật khi chưa duyệt.
- Kiểm: người dùng khách sạn A KHÔNG đọc / sửa được bản ghi khách sạn B (A-10 — test M15 số 4 của SRS).
- Cập nhật `MODULES.md` mục 2 (cột TT), 8, 10 bằng `/plan-modules --app PMS --cap-nhat`.

## Còn mở

- Không có mã mở ở tệp chức năng.
- Điểm mở SRS (`OQ-…`) và bảng "Điểm cần dev quyết" của mục Giao diện: dev đã chốt theo mặc định (đợt 1: A-67; đợt 2–5: A-81, 2026-11-21) — ghi ở mục `## Còn mở` của từng tệp chức năng.
- **ĐỢT 1 (A-124, 2026-12-01):** F-15-01, 02, 03, 04, 08, 13; F-15-11 hoãn (#34 tạm dừng). Prompt giữ `chua-sinh`.
