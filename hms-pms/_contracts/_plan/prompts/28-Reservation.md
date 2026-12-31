---
module: Reservation
module_no: 6
plan_no: 28
controller: Reservation
route: api/main/Reservation
loai: nghiep-vu
luong: chot
trang_thai: da-sinh   # đã sinh đủ F-06-* 2026-12-01 (D-47, D-52, D-63, D-69 ở MODULES.md, A-108…, A-113, A-127, A-137)
phu_thuoc: [19, 18, 6, 3, 20, 10, 11]
features: [F-06-01, F-06-02, F-06-03, F-06-04, F-06-05, F-06-06, F-06-07, F-06-08, F-06-09, F-06-10, F-06-11, F-06-12, F-06-13, F-06-14, F-06-15]
tables:
  - sql-table/Reservation.sql | chu-dinh-nghia
  - sql-table/ReservationRoom.sql | chu-dinh-nghia
  - sql-table/ReservationRoomPrice.sql | chu-dinh-nghia
  - sql-table/RoomMoveHistory.sql | chu-dinh-nghia
  - sql-table/ReservationRoomCustomer.sql | chu-dinh-nghia
  - sql-table/BatchOperation.sql | doc-ghi
  - sql-table/BatchOperationItem.sql | doc-ghi
  - sql-table/BookingStatus.sql | chi-doc
  - sql-table/CommandRequest.sql | doc-ghi
  - sql-table/Customer.sql | chi-doc
  - sql-table/CustomerChannelConsent.sql | chi-doc
  - sql-table/Floor.sql | chi-doc
  - sql-table/FolioSetting.sql | chi-doc
  - sql-table/GuestClass.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
  - sql-table/HotelServiceBinding.sql | chi-doc
  - sql-table/Partner.sql | chi-doc
  - sql-table/PartnerGroup.sql | chi-doc
  - sql-table/Payment.sql | chi-doc
  - sql-table/Room.sql | chi-doc
  - sql-table/RoomBlock.sql | chi-doc
  - sql-table/RoomConnection.sql | chi-doc
  - sql-table/RoomType.sql | chi-doc
  - sql-table/Service.sql | chi-doc
  - sql-table/ServiceType.sql | chi-doc
  - sql-table/Shift.sql | chi-doc
  - sql-table/StayDeclaration.sql | chi-doc
  - sql-table/StayDeclarationSetting.sql | chi-doc
  - sql-table/TicketPriceForDay.sql | chi-doc
  - sql-table/TicketPriceForHour.sql | chi-doc
  - sql-table/TicketPriceForHourItem.sql | chi-doc
  - sql-table/TicketPriceHourSetting.sql | chi-doc
  - sql-table/TimeSystem.sql | chi-doc
  - sql-table/Transaction.sql | doc-ghi
  - sql-table/Zone.sql | chi-doc
---

# 28 — Reservation

> Prompt module v2 sinh ngày 2026-11-21 bởi `/plan-modules --cap-nhat` từ `../MODULES.md` §9.28 (nguồn sự thật — prompt này chỉ trỏ tới). **AI không tự chạy**: dev review rồi gõ `/gen-module 28`.

## Mục tiêu

Cho Lễ tân (và Nhân viên đặt phòng, Quản lý) xem danh sách đơn đặt phòng của MỘT khách sạn, tìm và lọc theo trạng thái, từ khoá, khoảng ngày nhận, khoảng ngày trả và đối tác, rồi mở hộp thoại đơn: nơi xem thông tin người đặt…

Module #28/48 · lớp L5 · loại 🔁 · luồng ✅ (mọi chức năng đã chốt). Controller = tên spec = `Reservation`.

## Điều kiện trước

- Hạ tầng: **H2** (bảng nền tảng + `SeedLedger`) đã có trong CSDL; **H1** `HotelContext` (lọc `HotelId`, A-10) đã dựng; **H3** cổng sự kiện `IEventPublisher` (chức năng nhắc EV); **H5** bộ đếm `BookingReference` (QP-7); cần có: NightAudit (ngày hệ thống, cổng VW-01).
- Module phải ✔ trước (phụ thuộc cứng): #19 Partner (prompt `19-Partner.md`) · #18 PartnerGroup (prompt `18-PartnerGroup.md`) · #6 PaymentMethod (prompt `06-PaymentMethod.md`) · #3 BookingStatus (prompt `03-BookingStatus.md`) · #20 Customer (prompt `20-Customer.md`) · #10 RoomType (prompt `10-RoomType.md`) · #11 Room (prompt `11-Room.md`)
- Bảng của module khác chức năng này dùng (`BatchOperation`, `BatchOperationItem`, `BookingStatus`, `CommandRequest`, `Customer`, `CustomerChannelConsent`, `Floor`, `FolioSetting`, `GuestClass`, `Hotel`, `HotelServiceBinding`, `Partner`, `PartnerGroup`, `Payment`, `Room`, `RoomBlock`, `RoomConnection`, `RoomType`, `Service`, `TicketPriceForDay`, `TicketPriceForHour`, `TicketPriceForHourItem`, `TicketPriceHourSetting`, `TimeSystem`, `Transaction`, `Zone`): **có thì dùng nguyên, chưa có thì tạo phần thiếu** (model + repository — rules.md B1–B2); không sở hữu, không sửa DDL.

## SQL

- sql-table/Reservation.sql
- sql-table/ReservationRoom.sql
- sql-table/ReservationRoomPrice.sql
- sql-table/RoomMoveHistory.sql
- sql-table/ReservationRoomCustomer.sql
- sql-table/BatchOperation.sql
- sql-table/BatchOperationItem.sql
- sql-table/BookingStatus.sql
- sql-table/CommandRequest.sql
- sql-table/Customer.sql
- sql-table/CustomerChannelConsent.sql
- sql-table/Floor.sql
- sql-table/FolioSetting.sql
- sql-table/GuestClass.sql
- sql-table/Hotel.sql
- sql-table/HotelServiceBinding.sql
- sql-table/Partner.sql
- sql-table/PartnerGroup.sql
- sql-table/Payment.sql
- sql-table/Room.sql
- sql-table/RoomBlock.sql
- sql-table/RoomConnection.sql
- sql-table/RoomType.sql
- sql-table/Service.sql
- sql-table/ServiceType.sql
- sql-table/Shift.sql
- sql-table/StayDeclaration.sql
- sql-table/StayDeclarationSetting.sql
- sql-table/TicketPriceForDay.sql
- sql-table/TicketPriceForHour.sql
- sql-table/TicketPriceForHourItem.sql
- sql-table/TicketPriceHourSetting.sql
- sql-table/TimeSystem.sql
- sql-table/Transaction.sql
- sql-table/Zone.sql

## Hint

(vào `/sql-interview`; **không dán DDL** — đọc các tệp ở mục SQL)

- **ĐỢT 1 (A-104, 2026-11-29):** F-06-01, 02, 03, 05, 09; không thanh toán lúc tạo đơn; các đợt 2–4 xem decisions A-104. Không tạo model `BatchOperation` / `BatchOperationItem` / `FolioSetting`. Prompt giữ `chua-sinh`; module phụ thuộc hỏi dev trước khi chạy.
- Spec `Reservation`: root `Reservation` + `ReservationRoom` + `ReservationRoomPrice` + `RoomMoveHistory` + `ReservationRoomCustomer` (bảng con / liên kết); `Reservation` 26 cột · `ReservationRoom` 28 cột · `ReservationRoomPrice` 10 cột · `RoomMoveHistory` 12 cột · `ReservationRoomCustomer` 9 cột.
- Quy ước chung PMS (`../../_architecture/_session/conventions.md`): schema `dbo`, `Id int IDENTITY`, `Status bit`, KHÔNG khoá ngoại vật lý, 4 cột kiểm toán AUD4 (`CreatedUser int NOT NULL`, ghi `0` = Hệ thống cho dữ liệu nạp), collation `Vietnamese_100_CI_AS` ◐ (A-59, A-60).
- Quy tắc nghiệp vụ: các dòng `R-…` của 15 chức năng (`F-06-01-xem-va-tim-don`, `F-06-02-tao-don`, `F-06-03-xep-phong-va-gan-phong`, `F-06-04-sua-don`, `F-06-05-check-in`, `F-06-06-doi-phong`, `F-06-07-check-out`, `F-06-08-huy-va-noshow`, `F-06-09-khach-trong-phong`, `F-06-10-hoan-tac-check-in`, `F-06-11-thao-tac-hang-loat-tren-phong-don`, `F-06-12-xep-phong-tu-dong`, `F-06-13-nhap-danh-sach-khach-tu-file`, `F-06-14-hoan-tac-check-out`, `F-06-15-hoan-tac-huy-hoac-noshow`) ở `../../_architecture/features/` — nguồn chuẩn; mã lỗi và nhật ký theo từng dòng.
- Nhật ký đổi giá trị: `adm.Log` một dòng mỗi trường (A-67). Mọi truy vấn lọc theo `HotelId` (H1).

## Chức năng

| Mã | Chức năng | Trạng thái |
|---|---|---|
| F-06-01 | Xem và tìm đơn | chot |
| F-06-02 | Tạo đơn | chot |
| F-06-03 | Xếp phòng và gán phòng | chot |
| F-06-04 | Sửa đơn | chot |
| F-06-05 | Check-in | chot |
| F-06-06 | Đổi phòng | chot |
| F-06-07 | Check-out | chot |
| F-06-08 | Huỷ và NoShow | chot |
| F-06-09 | Khách trong phòng | chot |
| F-06-10 | Hoàn tác Check-in | chot |
| F-06-11 | Thao tác hàng loạt trên phòng-đơn | chot |
| F-06-12 | Xếp phòng tự động | chot |
| F-06-13 | Nhập danh sách khách từ file | chot |
| F-06-14 | Hoàn tác Check-out | chot |
| F-06-15 | Hoàn tác Huỷ hoặc NoShow | chot |

## Màn hình

| # | Màn | Loại | Khung FE | Chức năng | Đề xuất UI/UX |
|---|---|---|---|---|---|
| M1 | Danh sách đơn | danh sách | list | F-06-01 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-06-01 (M1) |
| M2 | Hộp thoại đơn (master-detail-dialog, cỡ fullscreen, không footer) | hộp thoại | master-detail-dialog | F-06-01 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-06-01 (M2) |
| M3 | Bộ lọc nâng cao (filter-popup) | — | filter-popup | F-06-01 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-06-01 (M3) |
| M4 | Xác nhận xuất (confirm có ghi chú, dialog-md) | hộp thoại | confirm | F-06-01 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-06-01 (M4) |
| M5 | Form tạo đơn (fullscreen) | hộp thoại | form-dialog | F-06-02 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-06-02 (M1) |
| M6 | Hộp giá nhập tay (dialog-lg) | hộp thoại | form-dialog | F-06-02 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-06-02 (M2) |
| M7 | Hộp xếp phòng (dialog-md, ≤ 5 ô) | hộp thoại | form-dialog | F-06-03 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-06-03 (M1) |
| M8 | Hộp thêm đơn phòng (dialog-lg) | hộp thoại | form-dialog | F-06-04 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-06-04 (M1) |
| M9 | Hộp cập nhật đơn phòng (dialog-lg) | hộp thoại | form-dialog | F-06-04 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-06-04 (M2) |
| M10 | Hộp xác nhận có lý do (confirm có ghi chú, dialog-md) | hộp thoại | confirm | F-06-04 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-06-04 (M3) |
| M11 | Hộp đổi loại phòng (dialog-md) | hộp thoại | form-dialog | F-06-04 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-06-04 (M4) |
| M12 | Thông báo chặn Check-in (dialog-md) | hộp thoại | confirm | F-06-05 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-06-05 (M1) |
| M13 | Hộp xác nhận Check-in (dialog-md) | — | dialog-md | F-06-05 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-06-05 (M2) |
| M14 | Hộp Đổi phòng (dialog-lg, 3 nhóm vì có ≥ 5 ô) | hộp thoại | form-dialog | F-06-06 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-06-06 (M2) |
| M15 | Hộp xác nhận (confirm) | hộp thoại | confirm | F-06-06 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-06-06 (M3) |
| M16 | Khối Lịch sử đổi phòng (chỉ đọc, ở khối IV của hộp thoại đơn) | — | — | F-06-06 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-06-06 (M4) |
| M17 | Hộp xác nhận Check-out (dialog-xl, hộp tự dựng) | hộp thoại | confirm | F-06-07 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-06-07 (M2) |
| M18 | Hộp cảnh báo rời sớm (confirm tự dựng, dialog-md) | hộp thoại | confirm | F-06-07 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-06-07 (M3) |
| M19 | Hộp xác nhận (dialog-lg) | hộp thoại | confirm | F-06-08 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-06-08 (M2) |
| M20 | Hộp nhắc (confirm, dialog-md) | hộp thoại | confirm | F-06-08 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-06-08 (M3) |
| M21 | Khối Danh sách khách hàng | — | — | F-06-09 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-06-09 (M1) |
| M22 | Hộp chọn khách có sẵn (dialog-md) | hộp thoại | form-dialog | F-06-09 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-06-09 (M2) |
| M23 | Hộp thêm khách mới (dialog-lg, 3 nhóm) | hộp thoại | form-dialog | F-06-09 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-06-09 (M3) |
| M24 | Hộp trùng hồ sơ (hộp tự dựng, dialog-lg) | — | — | F-06-09 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-06-09 (M4) |
| M25 | Hộp cập nhật giờ (dialog-md) | hộp thoại | form-dialog | F-06-09 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-06-09 (M5) |
| M26 | Hộp xem thông tin khách trong phòng (detail-dialog, dialog-lg, chỉ đọc) | hộp thoại | detail-dialog | F-06-09 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-06-09 (M6) |
| M27 | Hộp gỡ khách (confirm tự dựng, dialog-md) | hộp thoại | confirm | F-06-09 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-06-09 (M7) |
| M28 | Hộp ghi chú khi tick (confirmWithNote) | — | — | F-06-09 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-06-09 (M8) |
| M29 | Hộp hoàn tác (confirmWithNote, dialog-md) | — | — | F-06-10 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-06-10 (M2) |
| M30 | Thanh hành động và nút điểm vào | — | — | F-06-11 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-06-11 (M1) |
| M31 | Hộp thao tác hàng loạt (dialog-2xl) | hộp thoại | form-dialog | F-06-11 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-06-11 (M2) |
| M32 | Xác nhận ngày mới (confirm, dialog-md) | hộp thoại | confirm | F-06-11 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-06-11 (M3) |
| M33 | Tab "Nhật ký thao tác hàng loạt" | — | — | F-06-11 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-06-11 (M4) |
| M34 | Hộp gợi ý xếp phòng (dialog-xl) | hộp thoại | form-dialog | F-06-12 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-06-12 (M1) |
| M35 | Xác nhận (confirm, dialog-sm) | hộp thoại | confirm | F-06-12 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-06-12 (M2) |
| M36 | Hộp nhập danh sách khách (dialog-2xl) | hộp thoại | form-dialog | F-06-13 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-06-13 (M1) |
| M37 | Xác nhận (confirm, dialog-md) | hộp thoại | confirm | F-06-13 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-06-13 (M2) |
| M38 | Hộp hoàn tác Check-out (dialog-md) | hộp thoại | confirm | F-06-14 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-06-14 (M1) |
| M39 | Hộp hoàn tác Huỷ hoặc NoShow (dialog-md) | hộp thoại | confirm | F-06-15 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-06-15 (M1) |

## Quyền cần seed

- Bộ sinh (chỉ ĐỌC): `Reservation/Index · Detail · Export`; thao tác ghi đi qua hành động riêng bên dưới — KHÔNG seed `Edit` / `Delete` nếu chức năng không có (xem quy tắc `R-…`).
- Riêng (tệp luồng §3): `Reservation/AddRoom`, `Reservation/AssignRoom`, `Reservation/Cancel`, `Reservation/ChangeRoom`, `Reservation/CheckIn`, `Reservation/CheckOut`, `Reservation/Create`, `Reservation/NoShow`, `Reservation/UndoCancel`, `Reservation/UndoCheckIn`, `Reservation/UndoCheckOut`.
- Đăng ký ở SSO (`permission_registry: sso`): script khuôn `sso-register-functions.sql`, `@AppCode = hms` — dev tự chạy. Tên quyền theo `Controller/Action`; mã hành động SRS chỉ là cột truy vết (A-09).

## Cần kiểm

- `/spec-lint`: R33–R35 (5 entity, không vượt 5), R74 (tên controller `Reservation` duy nhất toàn repo — đã kiểm với 60 controller lõi), R66 (`screens-check`), R79/R78 (script SQL).
- Khớp `../../_architecture/features/`: chạy `node scripts/features/check-features.mjs --app PMS` (0 lỗi) và `check-flow-keys` (0 lỗi) sau khi sinh; lệch ⇒ sửa tệp chức năng / `sql-table` TRƯỚC, mã sau.
- `/review` + `/fe-review` (hoãn `/test` — S11).

## Chạy tay sau khi sinh

- Seed quyền SSO (mục "Quyền cần seed"); dev chạy script, không chạy trên CSDL thật khi chưa duyệt.
- Kiểm: người dùng khách sạn A KHÔNG đọc / sửa được bản ghi khách sạn B (A-10 — test M15 số 4 của SRS).
- Cập nhật `MODULES.md` mục 2 (cột TT), 8, 10 bằng `/plan-modules --app PMS --cap-nhat`.

## Còn mở

- `Q-05` (ẩn danh hoá khách mâu thuẫn với nhật ký bất biến): chờ pháp chế NĐ 13/2023 — KHÔNG chặn thiết kế (A-81); các tệp chức năng liên quan giữ mã này ở `open:`.
- Điểm mở SRS (`OQ-…`) và bảng "Điểm cần dev quyết" của mục Giao diện: dev đã chốt theo mặc định (đợt 1: A-67; đợt 2–5: A-81, 2026-11-21) — ghi ở mục `## Còn mở` của từng tệp chức năng.
- **ĐỢT 2 (A-113, 2026-12-01):** F-06-04, 06, 07, 08 (một phòng-đơn); hoàn tác = đợt 3; lô = đợt 4. Prompt giữ `chua-sinh`.
- **ĐỢT 3 (A-127, 2026-12-01):** F-06-10, 14, 15 (hoàn tác). Đợt 4 = F-06-11…13. Prompt giữ `chua-sinh`.
- **ĐỢT 4 (A-137, 2026-12-01):** F-06-11, 12, 13 (lô, xếp phòng tự động, nhập khách từ file) + migration BatchOperation. Xong ⇒ `da-sinh`.
