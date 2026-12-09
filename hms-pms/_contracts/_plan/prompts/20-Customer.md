---
module: Customer
module_no: 3
plan_no: 20
controller: Customer
route: api/main/Customer
loai: nghiep-vu
luong: chot
trang_thai: da-sinh   # đã sinh BE + FE đủ chức năng 2026-12-01 (D-32, D-57 ở MODULES.md, A-67, A-121, A-129)
phu_thuoc: [1]
features: [F-03-03, F-03-04, F-03-05, F-03-07, F-03-08]
tables:
  - sql-table/Customer.sql | chu-dinh-nghia
  - sql-table/CustomerChannelConsent.sql | chu-dinh-nghia
  - sql-table/BatchOperation.sql | doc-ghi
  - sql-table/BatchOperationItem.sql | doc-ghi
  - sql-table/CommandRequest.sql | doc-ghi
  - sql-table/EInvoice.sql | chi-doc
  - sql-table/GuestClass.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
  - sql-table/NotificationLog.sql | chi-doc
  - sql-table/Partner.sql | doc-ghi
  - sql-table/PartnerGroup.sql | chi-doc
  - sql-table/Reservation.sql | chi-doc
  - sql-table/ReservationRoomCustomer.sql | chi-doc
  - sql-table/StayDeclaration.sql | chi-doc
---

# 20 — Customer

> Prompt module v2 sinh ngày 2026-11-21 bởi `/plan-modules --cap-nhat` từ `../MODULES.md` §9.20 (nguồn sự thật — prompt này chỉ trỏ tới). **AI không tự chạy**: dev review rồi gõ `/gen-module 20`.

## Mục tiêu

Quản lý hồ sơ khách (người thực sự ở phòng) của MỘT khách sạn: xem, tìm, lọc; thêm kèm cảnh báo mềm khi trùng khách; sửa; xoá hồ sơ tạo nhầm chưa được tham chiếu.

Module #20/48 · lớp L3 · loại 🗂 · luồng ✅ (mọi chức năng đã chốt). Controller = tên spec = `Customer`.

## Điều kiện trước

- Hạ tầng: **H2** (bảng nền tảng + `SeedLedger`) đã có trong CSDL; **H1** `HotelContext` (lọc `HotelId`, A-10) đã dựng; **H3** cổng sự kiện `IEventPublisher` (chức năng nhắc EV).
- Module phải ✔ trước (phụ thuộc cứng): #1 GuestClass (prompt `01-GuestClass.md`)
- Bảng của module khác chức năng này dùng (`BatchOperation`, `BatchOperationItem`, `CommandRequest`, `EInvoice`, `GuestClass`, `Hotel`, `NotificationLog`, `Partner`, `PartnerGroup`, `Reservation`, `ReservationRoomCustomer`, `StayDeclaration`): **có thì dùng nguyên, chưa có thì tạo phần thiếu** (model + repository — rules.md B1–B2); không sở hữu, không sửa DDL.

## SQL

- sql-table/Customer.sql
- sql-table/CustomerChannelConsent.sql
- sql-table/BatchOperation.sql
- sql-table/BatchOperationItem.sql
- sql-table/CommandRequest.sql
- sql-table/EInvoice.sql
- sql-table/GuestClass.sql
- sql-table/Hotel.sql
- sql-table/NotificationLog.sql
- sql-table/Partner.sql
- sql-table/PartnerGroup.sql
- sql-table/Reservation.sql
- sql-table/ReservationRoomCustomer.sql
- sql-table/StayDeclaration.sql

## Hint

(vào `/sql-interview`; **không dán DDL** — đọc các tệp ở mục SQL)

- Spec `Customer`: root `Customer` + `CustomerChannelConsent` (bảng con / liên kết); `Customer` 21 cột · `CustomerChannelConsent` 9 cột.
- Quy ước chung PMS (`../../_architecture/_session/conventions.md`): schema `dbo`, `Id int IDENTITY`, `Status bit`, KHÔNG khoá ngoại vật lý, 4 cột kiểm toán AUD4 (`CreatedUser int NOT NULL`, ghi `0` = Hệ thống cho dữ liệu nạp), collation `Vietnamese_100_CI_AS` ◐ (A-59, A-60).
- Quy tắc nghiệp vụ: các dòng `R-…` của 5 chức năng (`F-03-03-khach-hang`, `F-03-04-dong-y-nhan-thong-bao`, `F-03-05-an-danh-hoa-khach`, `F-03-07-gop-khach`, `F-03-08-sao-chep-ho-so-khach-tu-khach-san-khac`) ở `../../_architecture/features/` — nguồn chuẩn; mã lỗi và nhật ký theo từng dòng.
- Nhật ký đổi giá trị: `adm.Log` một dòng mỗi trường (A-67). Mọi truy vấn lọc theo `HotelId` (H1).

## Chức năng

| Mã | Chức năng | Trạng thái |
|---|---|---|
| F-03-03 | Khách hàng | chot |
| F-03-04 | Đồng ý nhận thông báo | chot |
| F-03-05 | Ẩn danh hoá khách | chot |
| F-03-07 | Gộp khách | chot |
| F-03-08 | Sao chép hồ sơ khách từ khách sạn khác | chot |

## Màn hình

| # | Màn | Loại | Khung FE | Chức năng | Đề xuất UI/UX |
|---|---|---|---|---|---|
| M1 | Danh sách khách | danh sách | list | F-03-03 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-03-03 (M1) |
| M2 | Hộp khách (thêm / sửa / chỉ đọc) | hộp thoại | form-dialog | F-03-03 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-03-03 (M2) |
| M3 | Cảnh báo trùng | hộp thoại | confirm | F-03-03 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-03-03 (M3) |
| M4 | Hộp Đồng ý nhận thông báo (dialog-md) | hộp thoại | form-dialog | F-03-04 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-03-04 (M1) |
| M5 | Chọn khách sạn (dialog-sm) | — | — | F-03-05 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-03-05 (M0) |
| M6 | Danh sách khách | danh sách | list | F-03-05 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-03-05 (M1) |
| M7 | Hộp ẩn danh hoá khách (dialog-lg) | — | — | F-03-05 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-03-05 (M2) |
| M8 | Hộp ẩn danh hoá theo lô (dialog-2xl) | — | — | F-03-05 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-03-05 (M3) |
| M9 | Hộp gộp khách (dialog-xl, có footer) | hộp thoại | form-dialog | F-03-07 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-03-07 (M1) |
| M10 | Hộp xác nhận gộp (dialog-lg, thứ tự hậu quả → đối tượng → lý do → footer) | hộp thoại | confirm | F-03-07 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-03-07 (M2) |
| M11 | phần liên quan | danh sách | list | F-03-08 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-03-08 (M1) |
| M12 | Hộp sao chép (dialog-xl, có footer tự dựng, mở với disableClose) | hộp thoại | form-dialog | F-03-08 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-03-08 (M2) |

Màn xem: không có — thông tin xem ngay trong lưới và các hộp thao tác (luật D11; `[AI đề xuất]`, dev duyệt ở `/sql-interview`).

## Quyền cần seed

- Bộ sinh: `Customer/Index · Detail · Edit · Delete · Export · Import` theo **bộ list chuẩn** (Xuất · Nhập · ô chọn dòng + hành động hàng loạt; `ux/kinds/list.md`, checklist phỏng vấn): CÓ mặc định. Tắt chỉ khi nguồn CẤM tường minh (SRS «không làm», riêng tư, chỉ đọc) hoặc dev nói rõ ở phỏng vấn — «SRS không đòi» / «điểm chung C3» trong tệp chức năng KHÔNG phải lý do (A-81); chức năng không cho sửa / xoá thì bỏ `Edit` / `Delete` (theo quy tắc `R-…`).
- Riêng (tệp luồng §3): `Customer/Anonymize`, `Customer/Copy`, `Customer/Create`, `Customer/Delete`, `Customer/Merge`.
- Đăng ký ở SSO (`permission_registry: sso`): script khuôn `sso-register-functions.sql`, `@AppCode = hms` — dev tự chạy. Tên quyền theo `Controller/Action`; mã hành động SRS chỉ là cột truy vết (A-09).

## Cần kiểm

- `/spec-lint`: R33–R35 (2 entity, không vượt 5), R74 (tên controller `Customer` duy nhất toàn repo — đã kiểm với 60 controller lõi), R66 (`screens-check`), R79/R78 (script SQL).
- Khớp `../../_architecture/features/`: chạy `node scripts/features/check-features.mjs --app PMS` (0 lỗi) và `check-flow-keys` (0 lỗi) sau khi sinh; lệch ⇒ sửa tệp chức năng / `sql-table` TRƯỚC, mã sau.
- `/review` + `/fe-review` (hoãn `/test` — S11).

## Chạy tay sau khi sinh

- Seed quyền SSO (mục "Quyền cần seed"); dev chạy script, không chạy trên CSDL thật khi chưa duyệt.
- Kiểm: người dùng khách sạn A KHÔNG đọc / sửa được bản ghi khách sạn B (A-10 — test M15 số 4 của SRS).
- Xoá: chặn khi còn bảng khác tham chiếu (DC-12) — danh sách tham chiếu logic: mặc định `sql-table/_config.json` (dev chốt theo mặc định, A-81; QP-5 ở `MODULES.md`), tạm theo từng quy tắc `R-…` của chức năng tới khi có cơ chế.
- Cập nhật `MODULES.md` mục 2 (cột TT), 8, 10 bằng `/plan-modules --app PMS --cap-nhat`.

## Còn mở

- `Q-05` (ẩn danh hoá khách mâu thuẫn với nhật ký bất biến): chờ pháp chế NĐ 13/2023 — KHÔNG chặn thiết kế (A-81); các tệp chức năng liên quan giữ mã này ở `open:`.
- Điểm mở SRS (`OQ-…`) và bảng "Điểm cần dev quyết" của mục Giao diện: dev đã chốt theo mặc định (đợt 1: A-67; đợt 2–5: A-81, 2026-11-21) — ghi ở mục `## Còn mở` của từng tệp chức năng.
