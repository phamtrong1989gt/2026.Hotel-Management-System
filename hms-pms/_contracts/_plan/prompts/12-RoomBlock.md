---
module: RoomBlock
module_no: 2
plan_no: 12
controller: RoomBlock
route: api/main/RoomBlock
loai: nghiep-vu
luong: chot
trang_thai: da-sinh   # đã sinh BE + FE 2026-11-23 (D-26 ở MODULES.md); khoá hàng loạt + hộp mở từ màn Room
phu_thuoc: [11]
features: [F-02-06]
tables:
  - sql-table/RoomBlock.sql | chu-dinh-nghia
  - sql-table/CommandRequest.sql | doc-ghi
  - sql-table/Hotel.sql | chi-doc
  - sql-table/Room.sql | chi-doc
  - sql-table/TimeSystem.sql | chi-doc
---

# 12 — RoomBlock

> Prompt module v2 sinh ngày 2026-11-21 bởi `/plan-modules --cap-nhat` từ `../MODULES.md` §9.12 (nguồn sự thật — prompt này chỉ trỏ tới). **AI không tự chạy**: dev review rồi gõ `/gen-module 12`.

## Mục tiêu

Khoá một phòng khỏi việc nhận khách khi phòng hỏng hoặc cần bảo trì (OutOfOrder: hỏng tạm thời, bắt buộc có ngày cuối dự kiến; OutOfService: ngừng phục vụ dài hạn, không có ngày cuối).

Module #12/48 · lớp L2 · loại 🔁 · luồng ✅ (mọi chức năng đã chốt). Controller = tên spec = `RoomBlock`.

## Điều kiện trước

- Hạ tầng: **H2** (bảng nền tảng + `SeedLedger`) đã có trong CSDL; **H1** `HotelContext` (lọc `HotelId`, A-10) đã dựng; **H3** cổng sự kiện `IEventPublisher` (chức năng nhắc EV).
- Module phải ✔ trước (phụ thuộc cứng): #11 Room (prompt `11-Room.md`).
- Bảng của module khác chức năng này dùng (`CommandRequest`, `Hotel`, `Room`, `TimeSystem`): **có thì dùng nguyên, chưa có thì tạo phần thiếu** (model + repository — rules.md B1–B2); không sở hữu, không sửa DDL.

## SQL

- sql-table/RoomBlock.sql
- sql-table/CommandRequest.sql
- sql-table/Hotel.sql
- sql-table/Room.sql
- sql-table/TimeSystem.sql

## Hint

(vào `/sql-interview`; **không dán DDL** — đọc các tệp ở mục SQL)

- Spec `RoomBlock`: MỘT entity `RoomBlock` (12 cột).
- Quy ước chung PMS (`../../_architecture/_session/conventions.md`): schema `dbo`, `Id int IDENTITY`, `Status bit`, KHÔNG khoá ngoại vật lý, 4 cột kiểm toán AUD4 (`CreatedUser int NOT NULL`, ghi `0` = Hệ thống cho dữ liệu nạp), collation `Vietnamese_100_CI_AS` ◐ (A-59, A-60).
- Quy tắc nghiệp vụ: các dòng `R-…` của `F-02-06-khoa-phong` (`../../_architecture/features/`) — nguồn chuẩn; mã lỗi và nhật ký theo từng dòng.
- Nhật ký đổi giá trị: `adm.Log` một dòng mỗi trường (A-67). Mọi truy vấn lọc theo `HotelId` (H1).

## Chức năng

| Mã | Chức năng | Trạng thái |
|---|---|---|
| F-02-06 | Khoá phòng | chot |

## Màn hình

| # | Màn | Loại | Khung FE | Chức năng | Đề xuất UI/UX |
|---|---|---|---|---|---|
| M1 | Danh sách khoá của một phòng | danh sách | list | F-02-06 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-02-06 (M1) |
| M2 | Hộp khoá phòng (dialog-md) | hộp thoại | form-dialog | F-02-06 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-02-06 (M2) |
| M3 | Hộp gia hạn (dialog-md) | hộp thoại | form-dialog | F-02-06 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-02-06 (M3) |

Màn xem: không có — thông tin xem ngay trong lưới và các hộp thao tác (luật D11; `[AI đề xuất]`, dev duyệt ở `/sql-interview`).

## Quyền cần seed

- Bộ sinh (chỉ ĐỌC): `RoomBlock/Index · Detail · Export`; thao tác ghi đi qua hành động riêng bên dưới — KHÔNG seed `Edit` / `Delete` nếu chức năng không có (xem quy tắc `R-…`).
- Riêng (tệp luồng §3): `RoomBlock/Close`, `RoomBlock/Create`, `RoomBlock/Extend`.
- Đăng ký ở SSO (`permission_registry: sso`): script khuôn `sso-register-functions.sql`, `@AppCode = hms` — dev tự chạy. Tên quyền theo `Controller/Action`; mã hành động SRS chỉ là cột truy vết (A-09).

## Cần kiểm

- `/spec-lint`: R33–R35 (1 entity, không vượt 5), R74 (tên controller `RoomBlock` duy nhất toàn repo — đã kiểm với 60 controller lõi), R66 (`screens-check`), R79/R78 (script SQL).
- Khớp `../../_architecture/features/`: chạy `node scripts/features/check-features.mjs --app PMS` (0 lỗi) và `check-flow-keys` (0 lỗi) sau khi sinh; lệch ⇒ sửa tệp chức năng / `sql-table` TRƯỚC, mã sau.
- `/review` + `/fe-review` (hoãn `/test` — S11).

## Chạy tay sau khi sinh

- Seed quyền SSO (mục "Quyền cần seed"); dev chạy script, không chạy trên CSDL thật khi chưa duyệt.
- Kiểm: người dùng khách sạn A KHÔNG đọc / sửa được bản ghi khách sạn B (A-10 — test M15 số 4 của SRS).
- Cập nhật `MODULES.md` mục 2 (cột TT), 8, 10 bằng `/plan-modules --app PMS --cap-nhat`.

## Còn mở

- Không có mã mở ở tệp chức năng.
- Điểm cần dev quyết ở giao diện: bảng "Điểm cần dev quyết" của mục Giao diện đã duyệt theo mặc định (đợt 1: A-67; đợt 2–5: A-81, 2026-11-21).
