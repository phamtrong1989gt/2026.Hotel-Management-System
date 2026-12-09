---
module: ShiftCashMovement
module_no: 10
plan_no: 27
controller: ShiftCashMovement
route: api/main/ShiftCashMovement
loai: nghiep-vu
luong: chot
trang_thai: da-sinh   # đã sinh BE + FE 2026-12-01 (D-51 ở MODULES.md, A-112)
phu_thuoc: [26]
features: [F-10-08]
tables:
  - sql-table/ShiftCashMovement.sql | chu-dinh-nghia
  - sql-table/CommandRequest.sql | doc-ghi
  - sql-table/Hotel.sql | chi-doc
  - sql-table/Shift.sql | chi-doc
  - sql-table/ShiftSetting.sql | chi-doc
  - sql-table/TimeSystem.sql | chi-doc
---

# 27 — ShiftCashMovement

> Prompt module v2 sinh ngày 2026-11-21 bởi `/plan-modules --cap-nhat` từ `../MODULES.md` §9.27 (nguồn sự thật — prompt này chỉ trỏ tới). **AI không tự chạy**: dev review rồi gõ `/gen-module 27`.

## Mục tiêu

Cho chủ ca ghi khoản tiền mặt đưa ra khỏi két trong ca (nộp về két sắt, hoặc chi tiền mặt) để tiền mặt kỳ vọng khi đóng ca khớp tiền thực có trong két; huỷ khoản ghi nhầm; và cho người thứ hai xác nhận hoặc từ chối khoản chi…

Module #27/48 · lớp L4 · loại 🔁 · luồng ✅ (mọi chức năng đã chốt). Controller = tên spec = `ShiftCashMovement`.

## Điều kiện trước

- Hạ tầng: **H2** (bảng nền tảng + `SeedLedger`) đã có trong CSDL; **H1** `HotelContext` (lọc `HotelId`, A-10) đã dựng.
- Module phải ✔ trước (phụ thuộc cứng): #26 Shift (prompt `26-Shift.md`)
- Bảng của module khác chức năng này dùng (`CommandRequest`, `Hotel`, `Shift`, `ShiftSetting`, `TimeSystem`): **có thì dùng nguyên, chưa có thì tạo phần thiếu** (model + repository — rules.md B1–B2); không sở hữu, không sửa DDL.

## SQL

- sql-table/ShiftCashMovement.sql
- sql-table/CommandRequest.sql
- sql-table/Hotel.sql
- sql-table/Shift.sql
- sql-table/ShiftSetting.sql
- sql-table/TimeSystem.sql

## Hint

(vào `/sql-interview`; **không dán DDL** — đọc các tệp ở mục SQL)

- Spec `ShiftCashMovement`: MỘT entity `ShiftCashMovement` (17 cột).
- Quy ước chung PMS (`../../_architecture/_session/conventions.md`): schema `dbo`, `Id int IDENTITY`, `Status bit`, KHÔNG khoá ngoại vật lý, 4 cột kiểm toán AUD4 (`CreatedUser int NOT NULL`, ghi `0` = Hệ thống cho dữ liệu nạp), collation `Vietnamese_100_CI_AS` ◐ (A-59, A-60).
- Quy tắc nghiệp vụ: các dòng `R-…` của `F-10-08-nop-ket-va-chi-tien-mat-trong-ca` (`../../_architecture/features/`) — nguồn chuẩn; mã lỗi và nhật ký theo từng dòng.
- Nhật ký đổi giá trị: `adm.Log` một dòng mỗi trường (A-67). Mọi truy vấn lọc theo `HotelId` (H1).

## Chức năng

| Mã | Chức năng | Trạng thái |
|---|---|---|
| F-10-08 | Nộp két và chi tiền mặt trong ca | chot |

## Màn hình

| # | Màn | Loại | Khung FE | Chức năng | Đề xuất UI/UX |
|---|---|---|---|---|---|
| M1 | Trang Nộp két và chi tiền mặt | danh sách | list | F-10-08 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-10-08 (M1) |
| M2 | Hộp ghi khoản (dialog-md) | hộp thoại | form-dialog | F-10-08 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-10-08 (M2) |
| M3 | Hộp huỷ khoản | hộp thoại | confirm | F-10-08 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-10-08 (M3) |
| M4 | Hộp xác nhận hoặc từ chối khoản chi | hộp thoại | confirm | F-10-08 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-10-08 (M4) |
| M5 | Hộp xem khoản (dialog-xl, chỉ đọc, footer Đóng) | hộp thoại | detail-dialog | F-10-08 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-10-08 (M5) |

## Quyền cần seed

- Bộ sinh (chỉ ĐỌC): `ShiftCashMovement/Index · Detail · Export`; thao tác ghi đi qua hành động riêng bên dưới — KHÔNG seed `Edit` / `Delete` nếu chức năng không có (xem quy tắc `R-…`).
- Riêng (tệp luồng §3): `ShiftCashMovement/Add`, `ShiftCashMovement/Confirm`, `ShiftCashMovement/Reject`, `ShiftCashMovement/Void`.
- Đăng ký ở SSO (`permission_registry: sso`): script khuôn `sso-register-functions.sql`, `@AppCode = hms` — dev tự chạy. Tên quyền theo `Controller/Action`; mã hành động SRS chỉ là cột truy vết (A-09).

## Cần kiểm

- `/spec-lint`: R33–R35 (1 entity, không vượt 5), R74 (tên controller `ShiftCashMovement` duy nhất toàn repo — đã kiểm với 60 controller lõi), R66 (`screens-check`), R79/R78 (script SQL).
- Khớp `../../_architecture/features/`: chạy `node scripts/features/check-features.mjs --app PMS` (0 lỗi) và `check-flow-keys` (0 lỗi) sau khi sinh; lệch ⇒ sửa tệp chức năng / `sql-table` TRƯỚC, mã sau.
- `/review` + `/fe-review` (hoãn `/test` — S11).

## Chạy tay sau khi sinh

- Seed quyền SSO (mục "Quyền cần seed"); dev chạy script, không chạy trên CSDL thật khi chưa duyệt.
- Kiểm: người dùng khách sạn A KHÔNG đọc / sửa được bản ghi khách sạn B (A-10 — test M15 số 4 của SRS).
- Cập nhật `MODULES.md` mục 2 (cột TT), 8, 10 bằng `/plan-modules --app PMS --cap-nhat`.

## Còn mở

- Không có mã mở ở tệp chức năng.
- Điểm mở SRS (`OQ-…`) và bảng "Điểm cần dev quyết" của mục Giao diện: dev đã chốt theo mặc định (đợt 1: A-67; đợt 2–5: A-81, 2026-11-21) — ghi ở mục `## Còn mở` của từng tệp chức năng.
