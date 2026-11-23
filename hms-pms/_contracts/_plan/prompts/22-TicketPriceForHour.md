---
module: TicketPriceForHour
module_no: 4
plan_no: 22
controller: TicketPriceForHour
route: api/main/TicketPriceForHour
loai: nghiep-vu
luong: chot
trang_thai: chua-sinh
phu_thuoc: [18, 10]
features: [F-04-02]
tables:
  - sql-table/TicketPriceForHour.sql | chu-dinh-nghia
  - sql-table/TicketPriceForHourItem.sql | chu-dinh-nghia
  - sql-table/TicketPriceHourSetting.sql | chu-dinh-nghia
  - sql-table/Hotel.sql | chi-doc
  - sql-table/PartnerGroup.sql | chi-doc
  - sql-table/RoomType.sql | chi-doc
  - sql-table/TicketPriceEALCheckIn.sql | chi-doc
  - sql-table/TicketPriceEALCheckInItem.sql | chi-doc
  - sql-table/TicketPriceForDay.sql | chi-doc
---

# 22 — TicketPriceForHour

> Prompt module v2 sinh ngày 2026-11-21 bởi `/plan-modules --cap-nhat` từ `../MODULES.md` §9.22 (nguồn sự thật — prompt này chỉ trỏ tới). **AI không tự chạy**: dev review rồi gõ `/gen-module 22`.

## Mục tiêu

Cho Quản lý khách sạn khai báo giá thuê phòng theo giờ: mỗi tiêu đề gắn với MỘT loại phòng và MỘT nhóm nguồn khách, chứa các mốc giờ, mỗi mốc có bảy giá theo thứ trong tuần.

Module #22/48 · lớp L3 · loại 🗂 · luồng ✅ (mọi chức năng đã chốt). Controller = tên spec = `TicketPriceForHour`.

## Điều kiện trước

- Hạ tầng: **H2** (bảng nền tảng + `SeedLedger`) đã có trong CSDL; **H1** `HotelContext` (lọc `HotelId`, A-10) đã dựng; **H3** cổng sự kiện `IEventPublisher` (chức năng nhắc EV).
- Module phải ✔ trước (phụ thuộc cứng): #18 PartnerGroup (prompt `18-PartnerGroup.md`) · #10 RoomType (prompt `10-RoomType.md`)
- Bảng của module khác chức năng này dùng (`Hotel`, `PartnerGroup`, `RoomType`, `TicketPriceEALCheckIn`, `TicketPriceEALCheckInItem`, `TicketPriceForDay`): **có thì dùng nguyên, chưa có thì tạo phần thiếu** (model + repository — rules.md B1–B2); không sở hữu, không sửa DDL.

## SQL

- sql-table/TicketPriceForHour.sql
- sql-table/TicketPriceForHourItem.sql
- sql-table/TicketPriceHourSetting.sql
- sql-table/Hotel.sql
- sql-table/PartnerGroup.sql
- sql-table/RoomType.sql
- sql-table/TicketPriceEALCheckIn.sql
- sql-table/TicketPriceEALCheckInItem.sql
- sql-table/TicketPriceForDay.sql

## Hint

(vào `/sql-interview`; **không dán DDL** — đọc các tệp ở mục SQL)

- Spec `TicketPriceForHour`: root `TicketPriceForHour` + `TicketPriceForHourItem` + `TicketPriceHourSetting` (bảng con / liên kết); `TicketPriceForHour` 10 cột · `TicketPriceForHourItem` 10 cột · `TicketPriceHourSetting` 8 cột.
- Quy ước chung PMS (`../../_architecture/_session/conventions.md`): schema `dbo`, `Id int IDENTITY`, `Status bit`, KHÔNG khoá ngoại vật lý, 4 cột kiểm toán AUD4 (`CreatedUser int NOT NULL`, ghi `0` = Hệ thống cho dữ liệu nạp), collation `Vietnamese_100_CI_AS` ◐ (A-59, A-60).
- Quy tắc nghiệp vụ: các dòng `R-…` của `F-04-02-gia-theo-gio` (`../../_architecture/features/`) — nguồn chuẩn; mã lỗi và nhật ký theo từng dòng.
- Nhật ký đổi giá trị: `adm.Log` một dòng mỗi trường (A-67). Mọi truy vấn lọc theo `HotelId` (H1).

## Chức năng

| Mã | Chức năng | Trạng thái |
|---|---|---|
| F-04-02 | Giá theo giờ | chot |

## Màn hình

| # | Màn | Loại | Khung FE | Chức năng | Đề xuất UI/UX |
|---|---|---|---|---|---|
| M1 | Danh sách tiêu đề giá giờ | danh sách | list | F-04-02 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-04-02 (M1) |
| M2 | Hộp tiêu đề giá giờ (master-detail-dialog, dialog-xl) | hộp thoại | master-detail-dialog | F-04-02 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-04-02 (M2) |
| M3 | Hộp mốc giờ (dialog-lg) | hộp thoại | form-dialog | F-04-02 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-04-02 (M3) |

## Quyền cần seed

- Bộ sinh: `TicketPriceForHour/Index · Detail · Edit · Delete · Export · Import` theo **bộ list chuẩn** (Xuất · Nhập · ô chọn dòng + hành động hàng loạt; `ux/kinds/list.md`, checklist phỏng vấn): CÓ mặc định. Tắt chỉ khi nguồn CẤM tường minh (SRS «không làm», riêng tư, chỉ đọc) hoặc dev nói rõ ở phỏng vấn — «SRS không đòi» / «điểm chung C3» trong tệp chức năng KHÔNG phải lý do (A-81); chức năng không cho sửa / xoá thì bỏ `Edit` / `Delete` (theo quy tắc `R-…`).
- Đăng ký ở SSO (`permission_registry: sso`): script khuôn `sso-register-functions.sql`, `@AppCode = hms` — dev tự chạy. Tên quyền theo `Controller/Action`; mã hành động SRS chỉ là cột truy vết (A-09).

## Cần kiểm

- `/spec-lint`: R33–R35 (3 entity, không vượt 5), R74 (tên controller `TicketPriceForHour` duy nhất toàn repo — đã kiểm với 60 controller lõi), R66 (`screens-check`), R79/R78 (script SQL).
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
