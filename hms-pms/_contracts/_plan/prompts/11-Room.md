---
module: Room
module_no: 2
plan_no: 11
controller: Room
route: api/main/Room
loai: nghiep-vu
luong: chot
trang_thai: da-sinh   # đã sinh BE + FE 2026-11-23 (D-25 ở MODULES.md); Phòng thông nhau + Ghi chú nâng cao tách module RoomConnection / RoomAdvancedNote
phu_thuoc: [8, 9, 10, 4]
features: [F-02-05, F-02-07, F-02-08]
tables:
  - sql-table/Room.sql | chu-dinh-nghia
  - sql-table/RoomConnection.sql | chu-dinh-nghia
  - sql-table/RoomAdvancedNote.sql | chu-dinh-nghia
  - sql-table/AdvancedNote.sql | chi-doc
  - sql-table/BatchOperation.sql | doc-ghi
  - sql-table/BatchOperationItem.sql | doc-ghi
  - sql-table/CommandRequest.sql | doc-ghi
  - sql-table/Complaint.sql | chi-doc
  - sql-table/Floor.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
  - sql-table/ReservationRoom.sql | chi-doc
  - sql-table/ReservationRoomPrice.sql | chi-doc
  - sql-table/RoomBlock.sql | doc-ghi
  - sql-table/RoomMoveHistory.sql | chi-doc
  - sql-table/RoomType.sql | chi-doc
  - sql-table/StayDeclaration.sql | chi-doc
  - sql-table/TimeSystem.sql | chi-doc
  - sql-table/Transaction.sql | chi-doc
  - sql-table/Zone.sql | chi-doc
---

# 11 — Room

> Prompt module v2 sinh ngày 2026-11-21 bởi `/plan-modules --cap-nhat` từ `../MODULES.md` §9.11 (nguồn sự thật — prompt này chỉ trỏ tới). **AI không tự chạy**: dev review rồi gõ `/gen-module 11`.

## Mục tiêu

Quản lý các phòng vật lý của MỘT khách sạn: thêm lẻ, thêm theo dải (tối đa 1000 phòng mỗi lần, có bước xem trước), nhập từ file CSV (tối đa 1000 dòng và 2 MB, có bước xem trước), sửa, xoá, và bốn thao tác hàng loạt trên các…

Module #11/48 · lớp L2 · loại 🗂 · luồng ✅ (mọi chức năng đã chốt). Controller = tên spec = `Room`.

## Điều kiện trước

- Hạ tầng: **H2** (bảng nền tảng + `SeedLedger`) đã có trong CSDL; **H1** `HotelContext` (lọc `HotelId`, A-10) đã dựng; **H3** cổng sự kiện `IEventPublisher` (chức năng nhắc EV).
- Module phải ✔ trước (phụ thuộc cứng): #8 Zone (prompt `08-Zone.md`) · #9 Floor (prompt `09-Floor.md`) · #10 RoomType (prompt `10-RoomType.md`) · #4 AdvancedNote (prompt `04-AdvancedNote.md`)
- Bảng của module khác chức năng này dùng (`AdvancedNote`, `BatchOperation`, `BatchOperationItem`, `CommandRequest`, `Complaint`, `Floor`, `Hotel`, `ReservationRoom`, `ReservationRoomPrice`, `RoomBlock`, `RoomMoveHistory`, `RoomType`, `StayDeclaration`, `TimeSystem`, `Transaction`, `Zone`): **có thì dùng nguyên, chưa có thì tạo phần thiếu** (model + repository — rules.md B1–B2); không sở hữu, không sửa DDL.

## SQL

- sql-table/Room.sql
- sql-table/RoomConnection.sql
- sql-table/RoomAdvancedNote.sql
- sql-table/AdvancedNote.sql
- sql-table/BatchOperation.sql
- sql-table/BatchOperationItem.sql
- sql-table/CommandRequest.sql
- sql-table/Complaint.sql
- sql-table/Floor.sql
- sql-table/Hotel.sql
- sql-table/ReservationRoom.sql
- sql-table/ReservationRoomPrice.sql
- sql-table/RoomBlock.sql
- sql-table/RoomMoveHistory.sql
- sql-table/RoomType.sql
- sql-table/StayDeclaration.sql
- sql-table/TimeSystem.sql
- sql-table/Transaction.sql
- sql-table/Zone.sql

## Hint

(vào `/sql-interview`; **không dán DDL** — đọc các tệp ở mục SQL)

- Spec `Room`: root `Room` + `RoomConnection` + `RoomAdvancedNote` (bảng con / liên kết); `Room` 14 cột · `RoomConnection` 2 cột · `RoomAdvancedNote` 2 cột.
- Quy ước chung PMS (`../../_architecture/_session/conventions.md`): schema `dbo`, `Id int IDENTITY`, `Status bit`, KHÔNG khoá ngoại vật lý, 4 cột kiểm toán AUD4 (`CreatedUser int NOT NULL`, ghi `0` = Hệ thống cho dữ liệu nạp), collation `Vietnamese_100_CI_AS` ◐ (A-59, A-60).
- Quy tắc nghiệp vụ: các dòng `R-…` của 3 chức năng (`F-02-05-phong`, `F-02-07-phong-thong-nhau`, `F-02-08-ghi-chu-nang-cao-gan-phong`) ở `../../_architecture/features/` — nguồn chuẩn; mã lỗi và nhật ký theo từng dòng.
- Nhật ký đổi giá trị: `adm.Log` một dòng mỗi trường (A-67). Mọi truy vấn lọc theo `HotelId` (H1).

## Chức năng

| Mã | Chức năng | Trạng thái |
|---|---|---|
| F-02-05 | Phòng | chot |
| F-02-07 | Phòng thông nhau | chot |
| F-02-08 | Ghi chú nâng cao gắn phòng | chot |

## Màn hình

| # | Màn | Loại | Khung FE | Chức năng | Đề xuất UI/UX |
|---|---|---|---|---|---|
| M1 | Danh sách phòng | danh sách | list | F-02-05 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-02-05 (M1) |
| M2 | Hộp phòng (thêm / sửa) | — | — | F-02-05 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-02-05 (M2) |
| M3 | Hộp tạo hàng loạt (theo dải hoặc từ file) | — | — | F-02-05 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-02-05 (M3) |
| M4 | Hộp thao tác hàng loạt | — | — | F-02-05 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-02-05 (M4) |
| M5 | Khối Phòng thông nhau | — | child-grid | F-02-07 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-02-07 (M1) |
| M6 | Hộp chọn phòng (dialog-sm, compact, không có "Lưu và thêm mới") | hộp thoại | form-dialog | F-02-07 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-02-07 (M2) |
| M7 | Xác nhận gỡ (dialog-sm) | hộp thoại | confirm | F-02-07 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-02-07 (M3) |
| M8 | Khối Ghi chú nâng cao | — | child-grid | F-02-08 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-02-08 (M1) |
| M9 | Hộp chọn nhãn (dialog-sm, compact, không có "Lưu và thêm mới") | hộp thoại | form-dialog | F-02-08 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-02-08 (M2) |
| M10 | Xác nhận gỡ (dialog-sm) | hộp thoại | confirm | F-02-08 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-02-08 (M3) |

Màn xem: không có — thông tin xem ngay trong lưới và các hộp thao tác (luật D11; `[AI đề xuất]`, dev duyệt ở `/sql-interview`).

## Quyền cần seed

- Bộ sinh: `Room/Index · Detail · Edit · Delete · Export · Import` theo **bộ list chuẩn** (Xuất · Nhập · ô chọn dòng + hành động hàng loạt; `ux/kinds/list.md`, checklist phỏng vấn): CÓ mặc định. Tắt chỉ khi nguồn CẤM tường minh (SRS «không làm», riêng tư, chỉ đọc) hoặc dev nói rõ ở phỏng vấn — «SRS không đòi» / «điểm chung C3» trong tệp chức năng KHÔNG phải lý do (A-81); chức năng không cho sửa / xoá thì bỏ `Edit` / `Delete` (theo quy tắc `R-…`).
- Đăng ký ở SSO (`permission_registry: sso`): script khuôn `sso-register-functions.sql`, `@AppCode = hms` — dev tự chạy. Tên quyền theo `Controller/Action`; mã hành động SRS chỉ là cột truy vết (A-09).

## Cần kiểm

- `/spec-lint`: R33–R35 (3 entity, không vượt 5), R74 (tên controller `Room` duy nhất toàn repo — đã kiểm với 60 controller lõi), R66 (`screens-check`), R79/R78 (script SQL).
- Khớp `../../_architecture/features/`: chạy `node scripts/features/check-features.mjs --app PMS` (0 lỗi) và `check-flow-keys` (0 lỗi) sau khi sinh; lệch ⇒ sửa tệp chức năng / `sql-table` TRƯỚC, mã sau.
- `/review` + `/fe-review` (hoãn `/test` — S11).

## Chạy tay sau khi sinh

- Seed quyền SSO (mục "Quyền cần seed"); dev chạy script, không chạy trên CSDL thật khi chưa duyệt.
- Kiểm: người dùng khách sạn A KHÔNG đọc / sửa được bản ghi khách sạn B (A-10 — test M15 số 4 của SRS).
- Xoá: chặn khi còn bảng khác tham chiếu (DC-12) — danh sách tham chiếu logic: mặc định `sql-table/_config.json` (dev chốt theo mặc định, A-81; QP-5 ở `MODULES.md`), tạm theo từng quy tắc `R-…` của chức năng tới khi có cơ chế.
- Cập nhật `MODULES.md` mục 2 (cột TT), 8, 10 bằng `/plan-modules --app PMS --cap-nhat`.

## Còn mở

- Không có mã mở ở tệp chức năng.
- Điểm mở SRS (`OQ-…`) và bảng "Điểm cần dev quyết" của mục Giao diện: dev đã chốt theo mặc định (đợt 1: A-67; đợt 2–5: A-81, 2026-11-21) — ghi ở mục `## Còn mở` của từng tệp chức năng.
