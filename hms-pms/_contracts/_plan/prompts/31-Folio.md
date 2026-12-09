---
module: Folio
module_no: 8
plan_no: 31
controller: Folio
route: api/main/Folio
loai: nghiep-vu
luong: chot
trang_thai: da-sinh   # đã sinh đủ F-08-01…10 2026-12-01 (D-49, D-50, D-68 ở MODULES.md, A-110, A-111, A-136)
phu_thuoc: [28, 11, 15, 26, 16, 14]
features: [F-08-01, F-08-02, F-08-03, F-08-04, F-08-05, F-08-06, F-08-07, F-08-08, F-08-09, F-08-10]
tables:
  - sql-table/Transaction.sql | chu-dinh-nghia
  - sql-table/TransactionItem.sql | chu-dinh-nghia
  - sql-table/FolioPageInfo.sql | chu-dinh-nghia
  - sql-table/FolioSetting.sql | chu-dinh-nghia
  - sql-table/BatchOperation.sql | doc-ghi
  - sql-table/BatchOperationItem.sql | doc-ghi
  - sql-table/CommandRequest.sql | doc-ghi
  - sql-table/Floor.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
  - sql-table/HotelServiceBinding.sql | chi-doc
  - sql-table/Partner.sql | chi-doc
  - sql-table/PartnerReceipt.sql | chi-doc
  - sql-table/PartnerReceiptAllocation.sql | chi-doc
  - sql-table/Product.sql | chi-doc
  - sql-table/ProductsService.sql | chi-doc
  - sql-table/Reservation.sql | chi-doc
  - sql-table/ReservationRoom.sql | chi-doc
  - sql-table/ReservationRoomPrice.sql | chi-doc
  - sql-table/Room.sql | chi-doc
  - sql-table/RoomType.sql | chi-doc
  - sql-table/Service.sql | chi-doc
  - sql-table/ServiceType.sql | chi-doc
  - sql-table/Shift.sql | chi-doc
  - sql-table/TicketPriceEALCheckIn.sql | chi-doc
  - sql-table/TicketPriceEALCheckInItem.sql | chi-doc
  - sql-table/TicketPriceForDay.sql | chi-doc
  - sql-table/TicketPriceForHour.sql | chi-doc
  - sql-table/TicketPriceForHourItem.sql | chi-doc
  - sql-table/TicketPriceHourSetting.sql | chi-doc
  - sql-table/TimeSystem.sql | chi-doc
  - sql-table/Warehouse.sql | chi-doc
---

# 31 — Folio

> Prompt module v2 sinh ngày 2026-11-21 bởi `/plan-modules --cap-nhat` từ `../MODULES.md` §9.31 (nguồn sự thật — prompt này chỉ trỏ tới). **AI không tự chạy**: dev review rồi gõ `/gen-module 31`.

## Mục tiêu

Cho xem tập giao dịch của MỘT đơn theo Folio và theo trang (bill): số dư Balance của từng Folio, từng bill và cả đơn, kèm các ô tổng hợp.

Module #31/48 · lớp L6 · loại 🔁 · luồng ✅ (mọi chức năng đã chốt). Controller = tên spec = `Folio` (entity gốc `Transaction`).

## Điều kiện trước

- Hạ tầng: **H2** (bảng nền tảng + `SeedLedger`) đã có trong CSDL; **H1** `HotelContext` (lọc `HotelId`, A-10) đã dựng; **H3** cổng sự kiện `IEventPublisher` (chức năng nhắc EV).
- Module phải ✔ trước (phụ thuộc cứng): #28 Reservation (prompt `28-Reservation.md`) · #11 Room (prompt `11-Room.md`) · #15 Service (prompt `15-Service.md`) · #26 Shift (prompt `26-Shift.md`) · #16 Product (prompt `16-Product.md`) · #14 Warehouse (prompt `14-Warehouse.md`)
- Bảng của module khác chức năng này dùng (`BatchOperation`, `BatchOperationItem`, `CommandRequest`, `Floor`, `Hotel`, `HotelServiceBinding`, `Partner`, `PartnerReceipt`, `PartnerReceiptAllocation`, `Product`, `ProductsService`, `Reservation`, `ReservationRoom`, `ReservationRoomPrice`, `Room`, `RoomType`, `Service`, `ServiceType`, `Shift`, `TicketPriceEALCheckIn`, `TicketPriceEALCheckInItem`, `TicketPriceForDay`, `TicketPriceForHour`, `TicketPriceForHourItem`, `TicketPriceHourSetting`, `TimeSystem`, `Warehouse`): **có thì dùng nguyên, chưa có thì tạo phần thiếu** (model + repository — rules.md B1–B2); không sở hữu, không sửa DDL.

## SQL

- sql-table/Transaction.sql
- sql-table/TransactionItem.sql
- sql-table/FolioPageInfo.sql
- sql-table/FolioSetting.sql
- sql-table/BatchOperation.sql
- sql-table/BatchOperationItem.sql
- sql-table/CommandRequest.sql
- sql-table/Floor.sql
- sql-table/Hotel.sql
- sql-table/HotelServiceBinding.sql
- sql-table/Partner.sql
- sql-table/PartnerReceipt.sql
- sql-table/PartnerReceiptAllocation.sql
- sql-table/Product.sql
- sql-table/ProductsService.sql
- sql-table/Reservation.sql
- sql-table/ReservationRoom.sql
- sql-table/ReservationRoomPrice.sql
- sql-table/Room.sql
- sql-table/RoomType.sql
- sql-table/Service.sql
- sql-table/ServiceType.sql
- sql-table/Shift.sql
- sql-table/TicketPriceEALCheckIn.sql
- sql-table/TicketPriceEALCheckInItem.sql
- sql-table/TicketPriceForDay.sql
- sql-table/TicketPriceForHour.sql
- sql-table/TicketPriceForHourItem.sql
- sql-table/TicketPriceHourSetting.sql
- sql-table/TimeSystem.sql
- sql-table/Warehouse.sql

## Hint

(vào `/sql-interview`; **không dán DDL** — đọc các tệp ở mục SQL)

- Spec `Folio`: root `Transaction` + `TransactionItem` + `FolioPageInfo` + `FolioSetting` (bảng con / liên kết); `Transaction` 39 cột · `TransactionItem` 11 cột · `FolioPageInfo` 15 cột · `FolioSetting` 9 cột.
- Quy ước chung PMS (`../../_architecture/_session/conventions.md`): schema `dbo`, `Id int IDENTITY`, `Status bit`, KHÔNG khoá ngoại vật lý, 4 cột kiểm toán AUD4 (`CreatedUser int NOT NULL`, ghi `0` = Hệ thống cho dữ liệu nạp), collation `Vietnamese_100_CI_AS` ◐ (A-59, A-60).
- Quy tắc nghiệp vụ: các dòng `R-…` của 10 chức năng (`F-08-01-folio-va-so-giao-dich-cua-don`, `F-08-02-ghi-dich-vu-va-ban-hang-san-pham`, `F-08-03-thanh-toan-dat-coc-hoan-tien-va-ghi-cong`, `F-08-04-huy-giao-dich`, `F-08-05-chuyen-trang-va-chuyen-folio`, `F-08-06-tinh-tien-phong-hang-loat`, `F-08-07-phieu-thanh-toan-folio`, `F-08-08-dieu-chinh-sau-check-out-hoac-sau-dong`, `F-08-09-so-du-va-kiem-tra-dieu-kien-cua-folio`, `F-08-10-so-trang-folio-toi-da`) ở `../../_architecture/features/` — nguồn chuẩn; mã lỗi và nhật ký theo từng dòng.
- Nhật ký đổi giá trị: `adm.Log` một dòng mỗi trường (A-67). Mọi truy vấn lọc theo `HotelId` (H1).

## Chức năng

| Mã | Chức năng | Trạng thái |
|---|---|---|
| F-08-01 | Folio và sổ giao dịch của đơn | chot |
| F-08-02 | Ghi dịch vụ và bán hàng sản phẩm | chot |
| F-08-03 | Thanh toán, đặt cọc, hoàn tiền và ghi công nợ đối tác | chot |
| F-08-04 | Huỷ giao dịch | chot |
| F-08-05 | Chuyển trang và chuyển Folio | chot |
| F-08-06 | Tính tiền phòng hàng loạt | chot |
| F-08-07 | Phiếu thanh toán Folio | chot |
| F-08-08 | Điều chỉnh sau Check-out hoặc sau đóng ngày | chot |
| F-08-09 | Số dư và kiểm tra điều kiện của Folio | chot |
| F-08-10 | Số trang Folio tối đa | chot |

## Màn hình

| # | Màn | Loại | Khung FE | Chức năng | Đề xuất UI/UX |
|---|---|---|---|---|---|
| M1 | Màn Folio của đơn (hộp toàn màn hình, khung 1·2) | — | — | F-08-01 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-08-01 (M1) |
| M2 | Hộp chi tiết giao dịch (dialog-xl, chỉ đọc) | hộp thoại | detail-dialog | F-08-01 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-08-01 (M2) |
| M3 | Hộp Thông tin khách của bill (dialog-lg) | hộp thoại | form-dialog | F-08-01 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-08-01 (M3) |
| M4 | Hộp xoá thông tin khách của đơn (confirm có ghi chú, dialog-md, mở bằng confirmWithNote) | hộp thoại | confirm | F-08-01 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-08-01 (M4) |
| M5 | Hộp Thêm giao dịch dịch vụ (dialog-xl) | hộp thoại | form-dialog | F-08-02 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-08-02 (M1) |
| M6 | Hộp Điều chỉnh một phần (dialog-lg) | hộp thoại | form-dialog | F-08-02 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-08-02 (M2) |
| M7 | Hộp Ghi dịch vụ theo số phòng (dialog-xl, một hộp ba trạng thái, dải chữ "1 Nhập › 2 Xem trước › 3 Kết quả", không dùng mat-stepper) | hộp thoại | form-dialog | F-08-02 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-08-02 (M3) |
| M8 | Hộp Ghi đền bù (dialog-lg) | hộp thoại | form-dialog | F-08-02 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-08-02 (M4) |
| M9 | Hộp Giảm giá toàn đơn (dialog-lg) | hộp thoại | form-dialog | F-08-02 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-08-02 (M5) |
| M10 | Hộp thanh toán (dialog-lg) | — | — | F-08-03 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-08-03 (M1) |
| M11 | Hộp Thanh toán thay khách bỏ đi (dialog-lg) | hộp thoại | form-dialog | F-08-03 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-08-03 (M2) |
| M12 | Hộp Thanh toán các bill còn số dư (dialog-xl) | hộp thoại | form-dialog | F-08-03 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-08-03 (M3) |
| M13 | Hộp Huỷ giao dịch (dialog-lg) | — | — | F-08-04 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-08-04 (M1) |
| M14 | Hộp Huỷ và ghi lại (dialog-2xl) | hộp thoại | form-dialog | F-08-04 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-08-04 (M2) |
| M15 | Hộp Chuyển trang (dialog-md) | — | — | F-08-05 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-08-05 (M1) |
| M16 | Hộp Chuyển FOLIO (dialog-md) | — | — | F-08-05 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-08-05 (M2) |
| M17 | Xem trước (dialog-2xl) | hộp thoại | form-dialog | F-08-06 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-08-06 (M1) |
| M18 | Xác nhận Commit (confirm, dialog-md) | hộp thoại | confirm | F-08-06 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-08-06 (M2) |
| M19 | Kết quả (cùng hộp, dialog-2xl) | hộp thoại | form-dialog | F-08-06 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-08-06 (M1) |
| M20 | Hộp phiếu thanh toán Folio (dialog-xl) | hộp thoại | detail-dialog | F-08-07 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-08-07 (M1) |
| M21 | Màn điều chỉnh (dialog-fullscreen) | — | — | F-08-08 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-08-08 (M1) |
| M22 | Xác nhận điều chỉnh (confirm, dialog-md) | hộp thoại | confirm | F-08-08 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-08-08 (M2) |
| M23 | Không mở được | hộp thoại | confirm | F-08-08 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-08-08 (M4) |
| M24 | Khối Điều kiện trả phòng | — | — | F-08-09 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-08-09 (M1) |
| M25 | Hộp Cấu hình Folio | hộp thoại | form-dialog | F-08-10 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-08-10 (M1) |

## Quyền cần seed

- Bộ sinh (chỉ ĐỌC): `Folio/Index · Detail · Export`; thao tác ghi đi qua hành động riêng bên dưới — KHÔNG seed `Edit` / `Delete` nếu chức năng không có (xem quy tắc `R-…`).
- Riêng (tệp luồng §3): `Folio/Adjust`, `Folio/CancelTransaction`, `Folio/MoveTransaction`, `Folio/PostPayment`, `Folio/PostRoomCharge`, `Folio/PostService`, `Folio/ReplaceTransaction`.
- Đăng ký ở SSO (`permission_registry: sso`): script khuôn `sso-register-functions.sql`, `@AppCode = hms` — dev tự chạy. Tên quyền theo `Controller/Action`; mã hành động SRS chỉ là cột truy vết (A-09).

## Cần kiểm

- `/spec-lint`: R33–R35 (4 entity, không vượt 5), R74 (tên controller `Folio` duy nhất toàn repo — đã kiểm với 60 controller lõi), R66 (`screens-check`), R79/R78 (script SQL).
- Khớp `../../_architecture/features/`: chạy `node scripts/features/check-features.mjs --app PMS` (0 lỗi) và `check-flow-keys` (0 lỗi) sau khi sinh; lệch ⇒ sửa tệp chức năng / `sql-table` TRƯỚC, mã sau.
- `/review` + `/fe-review` (hoãn `/test` — S11).

## Chạy tay sau khi sinh

- Seed quyền SSO (mục "Quyền cần seed"); dev chạy script, không chạy trên CSDL thật khi chưa duyệt.
- Kiểm: người dùng khách sạn A KHÔNG đọc / sửa được bản ghi khách sạn B (A-10 — test M15 số 4 của SRS).
- Cập nhật `MODULES.md` mục 2 (cột TT), 8, 10 bằng `/plan-modules --app PMS --cap-nhat`.

## Còn mở

- Không có mã mở ở tệp chức năng.
- Điểm mở SRS (`OQ-…`) và bảng "Điểm cần dev quyết" của mục Giao diện: dev đã chốt theo mặc định (đợt 1: A-67; đợt 2–5: A-81, 2026-11-21) — ghi ở mục `## Còn mở` của từng tệp chức năng.
- **ĐỢT 1 (A-110, 2026-11-30):** F-08-01, 02, 03, 04 (chỉ huỷ), 10; không dựng M7, M11, M12, M14–M24; không trừ kho khi bán sản phẩm; đợt 2 = F-08-05, 07, 09; đợt 3 = F-08-06, 08. Prompt giữ `chua-sinh`; module phụ thuộc hỏi dev trước khi chạy.
- **ĐỢT 2 (A-111, 2026-12-01):** F-08-05, 07, 09 (phần Check-out + số dư), M11, M12, M14; đợt 3 = F-08-06, 08 + M7. Prompt giữ `chua-sinh`.
- **ĐỢT 3 (A-136, 2026-12-01):** F-08-06, 08 + M7 + khoá phòng-đơn khi ghi + nợ UI. Xong ⇒ `da-sinh`.
