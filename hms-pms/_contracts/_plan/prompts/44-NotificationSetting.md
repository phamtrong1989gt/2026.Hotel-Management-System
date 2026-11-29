---
module: NotificationSetting
module_no: 14
plan_no: 44
controller: NotificationSetting
route: api/main/NotificationSetting
loai: danh-muc
luong: chot
trang_thai: da-sinh
phu_thuoc: []
features: [F-14-03]
tables:
  - sql-table/NotificationHotelSetting.sql | chu-dinh-nghia
  - sql-table/Hotel.sql | chi-doc
  - sql-table/NotificationLog.sql | chi-doc
  - sql-table/NotificationRule.sql | chi-doc
---

# 44 — NotificationSetting

> Prompt module v2 sinh ngày 2026-11-21 bởi `/plan-modules --cap-nhat` từ `../MODULES.md` §9.44 (nguồn sự thật — prompt này chỉ trỏ tới); **sửa 2026-11-29 theo A-101**. **AI không tự chạy**: dev review rồi gõ `/gen-module 44`.

## Mục tiêu

Cho từng khách sạn xem và sửa THAM SỐ GỬI THÔNG BÁO trên một trang (chín ô). Nhà cung cấp, bí mật, tuyến gửi dùng của lõi (`PTCore.Modules.Notification`), PMS không có bảng, màn hay API nhà cung cấp (A-101).

Module #44/48 · lớp L11 · loại 📚 · luồng ✅ (mọi chức năng đã chốt). Controller = tên spec = `NotificationSetting` (entity gốc `NotificationHotelSetting`).

## Điều kiện trước

- Hạ tầng: **H2** (bảng nền tảng + `SeedLedger`) đã có trong CSDL; **H1** `HotelContext` (lọc `HotelId`, A-10) đã dựng.
- Module phải ✔ trước (phụ thuộc cứng): không.
- Bảng của module khác chức năng này dùng (`Hotel`, `NotificationLog`, `NotificationRule`): **có thì dùng nguyên, chưa có thì tạo phần thiếu** (model + repository — rules.md B1–B2); không sở hữu, không sửa DDL.

## SQL

- sql-table/NotificationHotelSetting.sql
- sql-table/Hotel.sql
- sql-table/NotificationLog.sql
- sql-table/NotificationRule.sql

## Hint

(vào `/sql-interview`; **không dán DDL** — đọc các tệp ở mục SQL)

- Spec `NotificationSetting`: MỘT entity `NotificationHotelSetting` (16 cột), mỗi khách sạn tối đa một dòng (`IHotelScoped`; client không gửi `HotelId`); chưa có dòng thì trả mặc định, lần lưu đầu tạo dòng.
- Chín ô (R-14-03-21, -22); `ProviderTimeoutSeconds` không hiện, không có trong lệnh, không ghi khi sửa (R-14-03-35). Giữ kiểm chéo chặn, cảnh báo chu kỳ quét và đếm dòng sẽ bị che (R-14-03-24…26; đọc `NotificationRule`, `NotificationLog`).
- Dòng `R-…` ghi «BỎ theo A-101» KHÔNG hiện thực. KHÔNG sửa lõi, không bọc lại API gửi tin của lõi.
- Quy ước chung PMS (`../../_architecture/_session/conventions.md`): schema `dbo`, `Id int IDENTITY`, `Status bit`, KHÔNG khoá ngoại vật lý, 4 cột kiểm toán AUD4 (`CreatedUser int NOT NULL`, ghi `0` = Hệ thống cho dữ liệu nạp), collation `Vietnamese_100_CI_AS` ◐ (A-59, A-60).
- Quy tắc nghiệp vụ: các dòng `R-…` của `F-14-03-cau-hinh-nha-cung-cap` (`../../_architecture/features/`; tên tệp giữ nguyên) — nguồn chuẩn; mã lỗi và nhật ký theo từng dòng.
- Nhật ký đổi giá trị: `adm.Log` một dòng mỗi trường (A-67). Mọi truy vấn lọc theo `HotelId` (H1).

## Chức năng

| Mã | Chức năng | Trạng thái |
|---|---|---|
| F-14-03 | Tham số gửi thông báo của khách sạn | chot |

## Màn hình

| # | Màn | Loại | Khung FE | Chức năng | Đề xuất UI/UX |
|---|---|---|---|---|---|
| M1 | Trang tham số gửi thông báo (chín ô) | trang | settings-page | F-14-03 | [dev duyệt 2026-11-29] (A-101); chi tiết ở mục Giao diện của F-14-03 (M1) |
| M2 | Hộp thêm / sửa cấu hình — BỎ theo A-101, không dựng | — | — | F-14-03 | A-101: bỏ |
| M3 | Xác nhận cảnh báo (dialog-md) | hộp thoại | confirm | F-14-03 | F-14-03 mục Giao diện (M5) |

## Quyền cần seed

- `NotificationSetting/Index · Edit` (A-101). KHÔNG `Create`, `Delete`, `Detail`, `Verify`, `Export`, `Import`: trang một bản ghi, không áp bộ list chuẩn (A-101).
- Đăng ký ở SSO (`permission_registry: sso`): script khuôn `sso-register-functions.sql`, `@AppCode = hms` — dev tự chạy. Tên quyền theo `Controller/Action`; mã hành động SRS chỉ là cột truy vết (A-09).

## Cần kiểm

- `/spec-lint`: R33–R35 (1 entity), R74 (tên controller `NotificationSetting` duy nhất toàn repo — đã kiểm với 60 controller lõi), R66 (`screens-check`), R79/R78 (script SQL).
- Khớp `../../_architecture/features/`: chạy `node scripts/features/check-features.mjs --app PMS` (0 lỗi) và `check-flow-keys` (0 lỗi) sau khi sinh; lệch ⇒ sửa tệp chức năng / `sql-table` TRƯỚC, mã sau.
- `/review` + `/fe-review` (hoãn `/test` — S11).

## Chạy tay sau khi sinh

- Seed quyền SSO (mục "Quyền cần seed"); dev chạy script, không chạy trên CSDL thật khi chưa duyệt.
- Kiểm: người dùng khách sạn A KHÔNG đọc / sửa được bản ghi khách sạn B (A-10 — test M15 số 4 của SRS).
- Cập nhật `MODULES.md` mục 2 (cột TT), 8, 10 bằng `/plan-modules --app PMS --cap-nhat`.

## Còn mở

- Không có mã mở ở tệp chức năng.
- Chi tiết [AI đề xuất]: mục `## Còn mở` của F-14-03, dev xác nhận ở `/sql-interview`.
- Mã mục đích gửi và tuyến gửi ở lõi chờ phỏng vấn #45 (F-14-04 R-14-04-57). Bảng cũ `NotificationProviderConfig` ở CSDL đã cài để nguyên tới khi dev bảo xoá.
- Điểm mở SRS (`OQ-…`) và bảng "Điểm cần dev quyết" của mục Giao diện: dev đã chốt theo mặc định (đợt 1: A-67; đợt 2–5: A-81, 2026-11-21) — ghi ở mục `## Còn mở` của từng tệp chức năng.
