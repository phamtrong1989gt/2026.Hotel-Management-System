---
module: NightAudit
module_no: 11
plan_no: 24
controller: NightAudit
route: api/main/NightAudit
loai: nghiep-vu
luong: chot
trang_thai: da-sinh   # đã sinh đủ F-11-01…06 2026-12-01 (D-31, D-54, D-65 ở MODULES.md, A-114, A-135, A-138)
phu_thuoc: [10]
features: [F-11-01, F-11-02, F-11-03, F-11-04, F-11-05, F-11-06]
tables:
  - sql-table/TimeSystem.sql | chu-dinh-nghia
  - sql-table/NightAuditLog.sql | chu-dinh-nghia
  - sql-table/NightAuditAvailability.sql | chu-dinh-nghia
  - sql-table/CommandRequest.sql | doc-ghi
  - sql-table/Hotel.sql | chi-doc
  - sql-table/Room.sql | chi-doc
  - sql-table/RoomBlock.sql | chi-doc
  - sql-table/RoomType.sql | chi-doc
  - sql-table/Zone.sql | chi-doc
---

# 24 — NightAudit

> Prompt module v2 sinh ngày 2026-11-21 bởi `/plan-modules --cap-nhat` từ `../MODULES.md` §9.24 (nguồn sự thật — prompt này chỉ trỏ tới). **AI không tự chạy**: dev review rồi gõ `/gen-module 24`.

## Mục tiêu

Giữ ngày hệ thống (ngày kinh doanh) của từng khách sạn: mỗi khách sạn có đúng một dòng TimeSystem, công bố qua VW-01 cho mọi module đọc, và hiển thị cho người dùng.

Module #24/48 · lớp L4 · loại 🔁 · luồng ✅ (mọi chức năng đã chốt). Controller = tên spec = `NightAudit` (entity gốc `TimeSystem`).

## Điều kiện trước

- Hạ tầng: **H2** (bảng nền tảng + `SeedLedger`) đã có trong CSDL; **H1** `HotelContext` (lọc `HotelId`, A-10) đã dựng; **H3** cổng sự kiện `IEventPublisher` (chức năng nhắc EV).
- Module phải ✔ trước (phụ thuộc cứng): #10 RoomType (prompt `10-RoomType.md`)
- Bảng của module khác chức năng này dùng (`CommandRequest`, `Hotel`, `Room`, `RoomBlock`, `RoomType`, `Zone`): **có thì dùng nguyên, chưa có thì tạo phần thiếu** (model + repository — rules.md B1–B2); không sở hữu, không sửa DDL.

## SQL

- sql-table/TimeSystem.sql
- sql-table/NightAuditLog.sql
- sql-table/NightAuditAvailability.sql
- sql-table/CommandRequest.sql
- sql-table/Hotel.sql
- sql-table/Room.sql
- sql-table/RoomBlock.sql
- sql-table/RoomType.sql
- sql-table/Zone.sql

## Hint

(vào `/sql-interview`; **không dán DDL** — đọc các tệp ở mục SQL)

- Spec `NightAudit`: root `TimeSystem` + `NightAuditLog` + `NightAuditAvailability` (bảng con / liên kết); `TimeSystem` 3 cột · `NightAuditLog` 16 cột · `NightAuditAvailability` 3 cột.
- Quy ước chung PMS (`../../_architecture/_session/conventions.md`): schema `dbo`, `Id int IDENTITY`, `Status bit`, KHÔNG khoá ngoại vật lý, 4 cột kiểm toán AUD4 (`CreatedUser int NOT NULL`, ghi `0` = Hệ thống cho dữ liệu nạp), collation `Vietnamese_100_CI_AS` ◐ (A-59, A-60).
- Quy tắc nghiệp vụ: các dòng `R-…` của 6 chức năng (`F-11-01-ngay-he-thong`, `F-11-02-dong-ngay`, `F-11-03-mo-lai-ngay`, `F-11-04-nhat-ky-dong-ngay`, `F-11-05-sua-ngay-he-thong`, `F-11-06-ra-soat-du-lieu`) ở `../../_architecture/features/` — nguồn chuẩn; mã lỗi và nhật ký theo từng dòng.
- Nhật ký đổi giá trị: `adm.Log` một dòng mỗi trường (A-67). Mọi truy vấn lọc theo `HotelId` (H1).

## Chức năng

| Mã | Chức năng | Trạng thái |
|---|---|---|
| F-11-01 | Ngày hệ thống | chot |
| F-11-02 | Đóng ngày | chot |
| F-11-03 | Mở lại ngày | chot |
| F-11-04 | Nhật ký đóng ngày | chot |
| F-11-05 | Sửa ngày hệ thống | chot |
| F-11-06 | Rà soát dữ liệu | chot |

## Màn hình

| # | Màn | Loại | Khung FE | Chức năng | Đề xuất UI/UX |
|---|---|---|---|---|---|
| M1 | Hộp Ngày hệ thống (dialog-md) | hộp thoại | detail-dialog | F-11-01 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-11-01 (M1) |
| M2 | Màn Đóng ngày | — | — | F-11-02 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-11-02 (M1) |
| M3 | Hộp xác nhận đóng ngày (dialog-xl, hộp tự dựng, không confirmWithNote vì cần nhiều ô lý do) | hộp thoại | confirm | F-11-02 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-11-02 (M2) |
| M4 | Kết quả lỗi | — | — | F-11-02 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-11-02 (M3) |
| M5 | Màn Mở lại ngày | — | — | F-11-03 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-11-03 (M1) |
| M6 | Hộp cảnh báo trách nhiệm (confirmWithNote, dialog-md) | — | — | F-11-03 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-11-03 (M2) |
| M7 | Kết quả lỗi | — | — | F-11-03 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-11-03 (M3) |
| M8 | Danh sách nhật ký đóng ngày | danh sách | list | F-11-04 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-11-04 (M1) |
| M9 | Hộp xem một dòng (dialog-xl, chỉ đọc, footer Đóng) | hộp thoại | detail-dialog | F-11-04 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-11-04 (M2) |
| M10 | Màn Sửa ngày hệ thống | — | — | F-11-05 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-11-05 (M1) |
| M11 | Hộp xác nhận sửa ngày (confirmWithNote, dialog-md) | hộp thoại | confirm | F-11-05 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-11-05 (M2) |
| M12 | Kết quả lỗi | — | — | F-11-05 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-11-05 (M3) |
| M13 | Màn Rà soát dữ liệu | — | — | F-11-06 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-11-06 (M1) |
| M14 | Hộp vướng của một kiểm trong một ngày (dialog-xl, chỉ đọc, footer Đóng) | hộp thoại | detail-dialog | F-11-06 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-11-06 (M2) |

## Quyền cần seed

- Bộ sinh (chỉ ĐỌC): `NightAudit/Index · Detail · Export`; thao tác ghi đi qua hành động riêng bên dưới — KHÔNG seed `Edit` / `Delete` nếu chức năng không có (xem quy tắc `R-…`).
- Riêng (tệp luồng §3): `NightAudit/CloseDay`, `NightAudit/ReopenDay`, `NightAudit/SetDate`.
- Đăng ký ở SSO (`permission_registry: sso`): script khuôn `sso-register-functions.sql`, `@AppCode = hms` — dev tự chạy. Tên quyền theo `Controller/Action`; mã hành động SRS chỉ là cột truy vết (A-09).

## Cần kiểm

- `/spec-lint`: R33–R35 (3 entity, không vượt 5), R74 (tên controller `NightAudit` duy nhất toàn repo — đã kiểm với 60 controller lõi), R66 (`screens-check`), R79/R78 (script SQL).
- Khớp `../../_architecture/features/`: chạy `node scripts/features/check-features.mjs --app PMS` (0 lỗi) và `check-flow-keys` (0 lỗi) sau khi sinh; lệch ⇒ sửa tệp chức năng / `sql-table` TRƯỚC, mã sau.
- `/review` + `/fe-review` (hoãn `/test` — S11).

## Chạy tay sau khi sinh

- Seed quyền SSO (mục "Quyền cần seed"); dev chạy script, không chạy trên CSDL thật khi chưa duyệt.
- Kiểm: người dùng khách sạn A KHÔNG đọc / sửa được bản ghi khách sạn B (A-10 — test M15 số 4 của SRS).
- Cập nhật `MODULES.md` mục 2 (cột TT), 8, 10 bằng `/plan-modules --app PMS --cap-nhat`.

## Còn mở

- Không có mã mở ở tệp chức năng.
- Điểm mở SRS (`OQ-…`) và bảng "Điểm cần dev quyết" của mục Giao diện: dev đã chốt theo mặc định (đợt 1: A-67; đợt 2–5: A-81, 2026-11-21) — ghi ở mục `## Còn mở` của từng tệp chức năng.
- **ĐỢT 2 (A-114, 2026-12-01):** F-11-02, 03, 04; F-11-05, 06 = đợt 3. Prompt giữ `chua-sinh`.
- **ĐỢT 3 (A-135, 2026-12-01):** F-11-05, 06 + chế độ Scan. Xong ⇒ `da-sinh`.
