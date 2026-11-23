---
module: NotificationTemplate
module_no: 14
plan_no: 42
controller: NotificationTemplate
route: api/main/NotificationTemplate
loai: danh-muc
luong: chot
trang_thai: chua-sinh
phu_thuoc: []
features: [F-14-01]
tables:
  - sql-table/NotificationTemplate.sql | chu-dinh-nghia
  - sql-table/Hotel.sql | chi-doc
  - sql-table/NotificationLog.sql | chi-doc
  - sql-table/NotificationRule.sql | doc-ghi
---

# 42 — NotificationTemplate

> Prompt module v2 sinh ngày 2026-11-21 bởi `/plan-modules --cap-nhat` từ `../MODULES.md` §9.42 (nguồn sự thật — prompt này chỉ trỏ tới). **AI không tự chạy**: dev review rồi gõ `/gen-module 42`.

## Mục tiêu

Quản lý mẫu nội dung thông báo (tiêu đề và thân thông báo có biến {{Tên}}) cho từng loại thông báo (TriggerCode, mười bốn loại) và từng kênh (Channel: Email, SMS, Internal).

Module #42/48 · lớp L11 · loại 📚 · luồng ✅ (mọi chức năng đã chốt). Controller = tên spec = `NotificationTemplate`.

## Điều kiện trước

- Hạ tầng: **H2** (bảng nền tảng + `SeedLedger`) đã có trong CSDL; **H1** `HotelContext` (lọc `HotelId`, A-10) đã dựng; **H3** cổng sự kiện `IEventPublisher` (chức năng nhắc EV).
- Module phải ✔ trước (phụ thuộc cứng): không.
- Bảng của module khác chức năng này dùng (`Hotel`, `NotificationLog`, `NotificationRule`): **có thì dùng nguyên, chưa có thì tạo phần thiếu** (model + repository — rules.md B1–B2); không sở hữu, không sửa DDL.

## SQL

- sql-table/NotificationTemplate.sql
- sql-table/Hotel.sql
- sql-table/NotificationLog.sql
- sql-table/NotificationRule.sql

## Hint

(vào `/sql-interview`; **không dán DDL** — đọc các tệp ở mục SQL)

- Spec `NotificationTemplate`: MỘT entity `NotificationTemplate` (14 cột).
- Quy ước chung PMS (`../../_architecture/_session/conventions.md`): schema `dbo`, `Id int IDENTITY`, `Status bit`, KHÔNG khoá ngoại vật lý, 4 cột kiểm toán AUD4 (`CreatedUser int NOT NULL`, ghi `0` = Hệ thống cho dữ liệu nạp), collation `Vietnamese_100_CI_AS` ◐ (A-59, A-60).
- Quy tắc nghiệp vụ: các dòng `R-…` của `F-14-01-mau-thong-bao` (`../../_architecture/features/`) — nguồn chuẩn; mã lỗi và nhật ký theo từng dòng.
- Nhật ký đổi giá trị: `adm.Log` một dòng mỗi trường (A-67). Mọi truy vấn lọc theo `HotelId` (H1).

## Chức năng

| Mã | Chức năng | Trạng thái |
|---|---|---|
| F-14-01 | Mẫu thông báo | chot |

## Màn hình

| # | Màn | Loại | Khung FE | Chức năng | Đề xuất UI/UX |
|---|---|---|---|---|---|
| M1 | Chọn phạm vi | — | — | F-14-01 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-14-01 (M0) |
| M2 | Danh sách mẫu | danh sách | list | F-14-01 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-14-01 (M1) |
| M3 | Hộp thêm / sửa mẫu (dialog-lg) | hộp thoại | form-dialog | F-14-01 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-14-01 (M2) |

## Quyền cần seed

- Bộ sinh: `NotificationTemplate/Index · Detail · Edit · Delete · Export · Import` theo **bộ list chuẩn** (Xuất · Nhập · ô chọn dòng + hành động hàng loạt; `ux/kinds/list.md`, checklist phỏng vấn): CÓ mặc định. Tắt chỉ khi nguồn CẤM tường minh (SRS «không làm», riêng tư, chỉ đọc) hoặc dev nói rõ ở phỏng vấn — «SRS không đòi» / «điểm chung C3» trong tệp chức năng KHÔNG phải lý do (A-81); chức năng không cho sửa / xoá thì bỏ `Edit` / `Delete` (theo quy tắc `R-…`).
- Đăng ký ở SSO (`permission_registry: sso`): script khuôn `sso-register-functions.sql`, `@AppCode = hms` — dev tự chạy. Tên quyền theo `Controller/Action`; mã hành động SRS chỉ là cột truy vết (A-09).

## Cần kiểm

- `/spec-lint`: R33–R35 (1 entity, không vượt 5), R74 (tên controller `NotificationTemplate` duy nhất toàn repo — đã kiểm với 60 controller lõi), R66 (`screens-check`), R79/R78 (script SQL).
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
