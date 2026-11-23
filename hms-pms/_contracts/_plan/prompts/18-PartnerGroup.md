---
module: PartnerGroup
module_no: 3
plan_no: 18
controller: PartnerGroup
route: api/main/PartnerGroup
loai: danh-muc
luong: chot
trang_thai: da-sinh   # đã sinh BE + FE 2026-11-23 (D-28 ở MODULES.md)
phu_thuoc: []
features: [F-03-01]
tables:
  - sql-table/PartnerGroup.sql | chu-dinh-nghia
  - sql-table/Hotel.sql | chi-doc
  - sql-table/Partner.sql | chi-doc
  - sql-table/Reservation.sql | chi-doc
  - sql-table/TicketPriceEALCheckIn.sql | chi-doc
  - sql-table/TicketPriceForDay.sql | chi-doc
  - sql-table/TicketPriceForHour.sql | chi-doc
---

# 18 — PartnerGroup

> Prompt module v2 sinh ngày 2026-11-21 bởi `/plan-modules --cap-nhat` từ `../MODULES.md` §9.18 (nguồn sự thật — prompt này chỉ trỏ tới). **AI không tự chạy**: dev review rồi gõ `/gen-module 18`.

## Mục tiêu

Quản lý danh mục nhóm nguồn khách (kênh bán) của MỘT khách sạn: Khách lẻ, Đại lý, OTA, Khách quen hoặc Công ty… Nhóm nguồn khách là khoá tra bảng giá mặc định khi đặt phòng (MOD-04) và là nhóm mà mỗi đối tác (F-03-02) thuộc…

Module #18/48 · lớp L3 · loại 📚 · luồng ✅ (mọi chức năng đã chốt). Controller = tên spec = `PartnerGroup`.

## Điều kiện trước

- Hạ tầng: **H2** (bảng nền tảng + `SeedLedger`) đã có trong CSDL; **H1** `HotelContext` (lọc `HotelId`, A-10) đã dựng.
- Module phải ✔ trước (phụ thuộc cứng): không.
- Bảng của module khác chức năng này dùng (`Hotel`, `Partner`, `Reservation`, `TicketPriceEALCheckIn`, `TicketPriceForDay`, `TicketPriceForHour`): **có thì dùng nguyên, chưa có thì tạo phần thiếu** (model + repository — rules.md B1–B2); không sở hữu, không sửa DDL.

## SQL

- sql-table/PartnerGroup.sql
- sql-table/Hotel.sql
- sql-table/Partner.sql
- sql-table/Reservation.sql
- sql-table/TicketPriceEALCheckIn.sql
- sql-table/TicketPriceForDay.sql
- sql-table/TicketPriceForHour.sql

## Hint

(vào `/sql-interview`; **không dán DDL** — đọc các tệp ở mục SQL)

- Spec `PartnerGroup`: MỘT entity `PartnerGroup` (10 cột).
- Quy ước chung PMS (`../../_architecture/_session/conventions.md`): schema `dbo`, `Id int IDENTITY`, `Status bit`, KHÔNG khoá ngoại vật lý, 4 cột kiểm toán AUD4 (`CreatedUser int NOT NULL`, ghi `0` = Hệ thống cho dữ liệu nạp), collation `Vietnamese_100_CI_AS` ◐ (A-59, A-60).
- Quy tắc nghiệp vụ: các dòng `R-…` của `F-03-01-nhom-nguon-khach` (`../../_architecture/features/`) — nguồn chuẩn; mã lỗi và nhật ký theo từng dòng.
- Nhật ký đổi giá trị: `adm.Log` một dòng mỗi trường (A-67). Mọi truy vấn lọc theo `HotelId` (H1).

## Chức năng

| Mã | Chức năng | Trạng thái |
|---|---|---|
| F-03-01 | Nhóm nguồn khách | chot |

## Màn hình

| # | Màn | Loại | Khung FE | Chức năng | Đề xuất UI/UX |
|---|---|---|---|---|---|
| M1 | Danh sách nhóm nguồn khách | danh sách | list | F-03-01 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-03-01 (M1) |
| M2 | Hộp thoại thêm / sửa (dialog-md) | hộp thoại | form-dialog | F-03-01 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-03-01 (M2) |
| M3 | Xác nhận xoá (dialog-sm) | hộp thoại | confirm | F-03-01 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-03-01 (M3) |

## Quyền cần seed

- Bộ sinh: `PartnerGroup/Index · Detail · Edit · Delete · Export · Import` theo **bộ list chuẩn** (Xuất · Nhập · ô chọn dòng + hành động hàng loạt; `ux/kinds/list.md`, checklist phỏng vấn): CÓ mặc định. Tắt chỉ khi nguồn CẤM tường minh (SRS «không làm», riêng tư, chỉ đọc) hoặc dev nói rõ ở phỏng vấn — «SRS không đòi» / «điểm chung C3» trong tệp chức năng KHÔNG phải lý do (A-81); chức năng không cho sửa / xoá thì bỏ `Edit` / `Delete` (theo quy tắc `R-…`).
- Đăng ký ở SSO (`permission_registry: sso`): script khuôn `sso-register-functions.sql`, `@AppCode = hms` — dev tự chạy. Tên quyền theo `Controller/Action`; mã hành động SRS chỉ là cột truy vết (A-09).

## Cần kiểm

- `/spec-lint`: R33–R35 (1 entity, không vượt 5), R74 (tên controller `PartnerGroup` duy nhất toàn repo — đã kiểm với 60 controller lõi), R66 (`screens-check`), R79/R78 (script SQL).
- Khớp `../../_architecture/features/`: chạy `node scripts/features/check-features.mjs --app PMS` (0 lỗi) và `check-flow-keys` (0 lỗi) sau khi sinh; lệch ⇒ sửa tệp chức năng / `sql-table` TRƯỚC, mã sau.
- `/review` + `/fe-review` (hoãn `/test` — S11). Danh mục: ô chọn nạp qua `categoryData` (cache của lõi).

## Chạy tay sau khi sinh

- Seed quyền SSO (mục "Quyền cần seed"); dev chạy script, không chạy trên CSDL thật khi chưa duyệt.
- Kiểm: người dùng khách sạn A KHÔNG đọc / sửa được bản ghi khách sạn B (A-10 — test M15 số 4 của SRS).
- Xoá: chặn khi còn bảng khác tham chiếu (DC-12) — danh sách tham chiếu logic: mặc định `sql-table/_config.json` (dev chốt theo mặc định, A-81; QP-5 ở `MODULES.md`), tạm theo từng quy tắc `R-…` của chức năng tới khi có cơ chế.
- Cập nhật `MODULES.md` mục 2 (cột TT), 8, 10 bằng `/plan-modules --app PMS --cap-nhat`.

## Còn mở

- Không có mã mở ở tệp chức năng.
- Điểm mở SRS (`OQ-…`) và bảng "Điểm cần dev quyết" của mục Giao diện: dev đã chốt theo mặc định (đợt 1: A-67; đợt 2–5: A-81, 2026-11-21) — ghi ở mục `## Còn mở` của từng tệp chức năng.
