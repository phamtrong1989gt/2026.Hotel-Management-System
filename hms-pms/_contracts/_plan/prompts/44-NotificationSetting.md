---
module: NotificationSetting
module_no: 14
plan_no: 44
controller: NotificationSetting
route: api/main/NotificationSetting
loai: danh-muc
luong: chot
trang_thai: chua-sinh
phu_thuoc: []
features: [F-14-03]
tables:
  - sql-table/NotificationProviderConfig.sql | chu-dinh-nghia
  - sql-table/NotificationHotelSetting.sql | chu-dinh-nghia
  - sql-table/Hotel.sql | chi-doc
  - sql-table/NotificationLog.sql | chi-doc
  - sql-table/NotificationRule.sql | chi-doc
---

# 44 — NotificationSetting

> Prompt module v2 sinh ngày 2026-11-21 bởi `/plan-modules --cap-nhat` từ `../MODULES.md` §9.44 (nguồn sự thật — prompt này chỉ trỏ tới). **AI không tự chạy**: dev review rồi gõ `/gen-module 44`.

## Mục tiêu

Cho từng khách sạn khai báo nhà cung cấp gửi Email và SMS mà không gắn một nhà cung cấp cụ thể: mã nhà cung cấp (ProviderCode) là chuỗi tự do, mỗi mã ứng với một bộ chuyển đổi ở mã (EP-03).

Module #44/48 · lớp L11 · loại 📚 · luồng ✅ (mọi chức năng đã chốt). Controller = tên spec = `NotificationSetting` (entity gốc `NotificationProviderConfig`).

## Điều kiện trước

- Hạ tầng: **H2** (bảng nền tảng + `SeedLedger`) đã có trong CSDL; **H1** `HotelContext` (lọc `HotelId`, A-10) đã dựng.
- Module phải ✔ trước (phụ thuộc cứng): không.
- Bảng của module khác chức năng này dùng (`Hotel`, `NotificationLog`, `NotificationRule`): **có thì dùng nguyên, chưa có thì tạo phần thiếu** (model + repository — rules.md B1–B2); không sở hữu, không sửa DDL.

## SQL

- sql-table/NotificationProviderConfig.sql
- sql-table/NotificationHotelSetting.sql
- sql-table/Hotel.sql
- sql-table/NotificationLog.sql
- sql-table/NotificationRule.sql

## Hint

(vào `/sql-interview`; **không dán DDL** — đọc các tệp ở mục SQL)

- Spec `NotificationSetting`: root `NotificationProviderConfig` + `NotificationHotelSetting` (bảng con / liên kết); `NotificationProviderConfig` 15 cột · `NotificationHotelSetting` 16 cột.
- Quy ước chung PMS (`../../_architecture/_session/conventions.md`): schema `dbo`, `Id int IDENTITY`, `Status bit`, KHÔNG khoá ngoại vật lý, 4 cột kiểm toán AUD4 (`CreatedUser int NOT NULL`, ghi `0` = Hệ thống cho dữ liệu nạp), collation `Vietnamese_100_CI_AS` ◐ (A-59, A-60).
- Quy tắc nghiệp vụ: các dòng `R-…` của `F-14-03-cau-hinh-nha-cung-cap` (`../../_architecture/features/`) — nguồn chuẩn; mã lỗi và nhật ký theo từng dòng.
- Nhật ký đổi giá trị: `adm.Log` một dòng mỗi trường (A-67). Mọi truy vấn lọc theo `HotelId` (H1).

## Chức năng

| Mã | Chức năng | Trạng thái |
|---|---|---|
| F-14-03 | Cấu hình nhà cung cấp gửi thông báo | chot |

## Màn hình

| # | Màn | Loại | Khung FE | Chức năng | Đề xuất UI/UX |
|---|---|---|---|---|---|
| M1 | Trang cấu hình (settings-page) | trang | settings-page | F-14-03 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-14-03 (M1) |
| M2 | Hộp thêm / sửa cấu hình (dialog-lg) | hộp thoại | form-dialog | F-14-03 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-14-03 (M2) |

## Quyền cần seed

- Bộ sinh: `NotificationSetting/Index · Detail · Edit · Delete · Export · Import` theo **bộ list chuẩn** (Xuất · Nhập · ô chọn dòng + hành động hàng loạt; `ux/kinds/list.md`, checklist phỏng vấn): CÓ mặc định. Tắt chỉ khi nguồn CẤM tường minh (SRS «không làm», riêng tư, chỉ đọc) hoặc dev nói rõ ở phỏng vấn — «SRS không đòi» / «điểm chung C3» trong tệp chức năng KHÔNG phải lý do (A-81); chức năng không cho sửa / xoá thì bỏ `Edit` / `Delete` (theo quy tắc `R-…`).
- Đăng ký ở SSO (`permission_registry: sso`): script khuôn `sso-register-functions.sql`, `@AppCode = hms` — dev tự chạy. Tên quyền theo `Controller/Action`; mã hành động SRS chỉ là cột truy vết (A-09).

## Cần kiểm

- `/spec-lint`: R33–R35 (2 entity, không vượt 5), R74 (tên controller `NotificationSetting` duy nhất toàn repo — đã kiểm với 60 controller lõi), R66 (`screens-check`), R79/R78 (script SQL).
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
