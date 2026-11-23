---
module: RoomType
module_no: 2
plan_no: 10
controller: RoomType
route: api/main/RoomType
loai: danh-muc
luong: chot
trang_thai: da-sinh   # đã sinh BE + FE 2026-11-22 (D-22 ở MODULES.md)
phu_thuoc: []
features: [F-02-04]
tables:
  - sql-table/RoomType.sql | chu-dinh-nghia
  - sql-table/NightAuditAvailability.sql | chi-doc
  - sql-table/ReservationRoom.sql | chi-doc
  - sql-table/Room.sql | chi-doc
  - sql-table/RoomMoveHistory.sql | chi-doc
  - sql-table/TicketPriceEALCheckIn.sql | chi-doc
  - sql-table/TicketPriceForDay.sql | chi-doc
  - sql-table/TicketPriceForHour.sql | chi-doc
---

# 10 — RoomType

> Prompt module v2 sinh ngày 2026-11-21 bởi `/plan-modules --cap-nhat` từ `../MODULES.md` §9.10 (nguồn sự thật — prompt này chỉ trỏ tới). **AI không tự chạy**: dev review rồi gõ `/gen-module 10`.

## Mục tiêu

Quản lý các hạng phòng của một khách sạn (ví dụ Standard, Deluxe).

Module #10/48 · lớp L2 · loại 📚 · luồng ✅ (mọi chức năng đã chốt). Controller = tên spec = `RoomType`.

## Điều kiện trước

- Hạ tầng: **H2** (bảng nền tảng + `SeedLedger`) đã có trong CSDL; **H1** `HotelContext` (lọc `HotelId`, A-10) đã dựng; **H3** cổng sự kiện `IEventPublisher` (chức năng nhắc EV).
- Module phải ✔ trước (phụ thuộc cứng): không.
- Bảng của module khác chức năng này dùng (`NightAuditAvailability`, `ReservationRoom`, `Room`, `RoomMoveHistory`, `TicketPriceEALCheckIn`, `TicketPriceForDay`, `TicketPriceForHour`): **có thì dùng nguyên, chưa có thì tạo phần thiếu** (model + repository — rules.md B1–B2); không sở hữu, không sửa DDL.

## SQL

- sql-table/RoomType.sql
- sql-table/NightAuditAvailability.sql
- sql-table/ReservationRoom.sql
- sql-table/Room.sql
- sql-table/RoomMoveHistory.sql
- sql-table/TicketPriceEALCheckIn.sql
- sql-table/TicketPriceForDay.sql
- sql-table/TicketPriceForHour.sql

## Hint

(vào `/sql-interview`; **không dán DDL** — đọc các tệp ở mục SQL)

- Spec `RoomType`: MỘT entity `RoomType` (10 cột).
- Quy ước chung PMS (`../../_architecture/_session/conventions.md`): schema `dbo`, `Id int IDENTITY`, `Status bit`, KHÔNG khoá ngoại vật lý, 4 cột kiểm toán AUD4 (`CreatedUser int NOT NULL`, ghi `0` = Hệ thống cho dữ liệu nạp), collation `Vietnamese_100_CI_AS` ◐ (A-59, A-60).
- Quy tắc nghiệp vụ: các dòng `R-…` của `F-02-04-loai-phong` (`../../_architecture/features/`) — nguồn chuẩn; mã lỗi và nhật ký theo từng dòng.
- Nhật ký đổi giá trị: `adm.Log` một dòng mỗi trường (A-67). Mọi truy vấn lọc theo `HotelId` (H1).

## Chức năng

| Mã | Chức năng | Trạng thái |
|---|---|---|
| F-02-04 | Loại phòng | chot |

## Màn hình

| # | Màn | Loại | Khung FE | Chức năng | Đề xuất UI/UX |
|---|---|---|---|---|---|
| M1 | Danh sách loại phòng | danh sách | list | F-02-04 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-02-04 (M1) |
| M2 | Hộp thoại thêm / sửa (dialog-md) | hộp thoại | form-dialog | F-02-04 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-02-04 (M2) |

## Quyền cần seed

- Bộ sinh: `RoomType/Index · Detail · Edit · Delete` — KHÔNG `Export` / `Import` (UI-02-04-3: SRS không có xuất / nhập file; dev duyệt); chức năng không cho sửa / xoá thì bỏ `Edit` / `Delete` (theo quy tắc `R-…`).
- Đăng ký ở SSO (`permission_registry: sso`): script khuôn `sso-register-functions.sql`, `@AppCode = hms` — dev tự chạy. Tên quyền theo `Controller/Action`; mã hành động SRS chỉ là cột truy vết (A-09).

## Cần kiểm

- `/spec-lint`: R33–R35 (1 entity, không vượt 5), R74 (tên controller `RoomType` duy nhất toàn repo — đã kiểm với 60 controller lõi), R66 (`screens-check`), R79/R78 (script SQL).
- Khớp `../../_architecture/features/`: chạy `node scripts/features/check-features.mjs --app PMS` (0 lỗi) và `check-flow-keys` (0 lỗi) sau khi sinh; lệch ⇒ sửa tệp chức năng / `sql-table` TRƯỚC, mã sau.
- `/review` + `/fe-review` (hoãn `/test` — S11). Danh mục: ô chọn nạp qua `categoryData` (cache của lõi).

## Chạy tay sau khi sinh

- Seed quyền SSO (mục "Quyền cần seed"); dev chạy script, không chạy trên CSDL thật khi chưa duyệt.
- Kiểm: người dùng khách sạn A KHÔNG đọc / sửa được bản ghi khách sạn B (A-10 — test M15 số 4 của SRS).
- Xoá: chặn khi còn bảng khác tham chiếu (DC-12) — danh sách tham chiếu logic: mặc định `sql-table/_config.json` (dev chốt theo mặc định, A-81; QP-5 ở `MODULES.md`), tạm theo từng quy tắc `R-…` của chức năng.
- Cập nhật `MODULES.md` mục 2 (cột TT), 8, 10 bằng `/plan-modules --app PMS --cap-nhat`.

## Còn mở

- Không có mã mở ở tệp chức năng.
- Điểm cần dev quyết ở giao diện: bảng "Điểm cần dev quyết" của mục Giao diện đã duyệt theo mặc định (đợt 1: A-67; đợt 2–5: A-81, 2026-11-21).
