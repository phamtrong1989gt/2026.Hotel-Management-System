---
module: NotificationTemplate
module_no: 14
plan_no: 42
controller: NotificationTemplate
route: api/main/NotificationTemplate
loai: danh-muc
luong: chot
trang_thai: da-sinh
phu_thuoc: []
features: [F-14-01]
tables:
  - sql-table/NotificationTemplate.sql | chu-dinh-nghia
  - sql-table/Hotel.sql | chi-doc
  - sql-table/NotificationLog.sql | chi-doc
  - sql-table/NotificationRule.sql | chi-doc
---

# 42 — NotificationTemplate

> Prompt module v2 sinh ngày 2026-11-21 bởi `/plan-modules --cap-nhat` từ `../MODULES.md` §9.42 (nguồn sự thật — prompt này chỉ trỏ tới); **sửa 2026-11-29 theo A-101** (`../../_architecture/_session/decisions.md`). **AI không tự chạy**: dev review rồi gõ `/gen-module 42`.

## Mục tiêu

Quản lý mẫu nội dung thông báo (tiêu đề và thân thông báo có biến {{Tên}}) của KHÁCH SẠN ĐANG MỞ cho từng loại thông báo (TriggerCode, mười bốn loại) và từng kênh (Channel: Email, SMS, Internal): xem, thêm, sửa, xoá, xem trước, Bật / Tắt / Xoá hàng loạt (A-101).

Module #42/48 · lớp L11 · loại 📚 · luồng ✅ (mọi chức năng đã chốt). Controller = tên spec = `NotificationTemplate`.

## Điều kiện trước

- Hạ tầng: **H2** (bảng nền tảng + `SeedLedger`) đã có trong CSDL; **H1** `HotelContext` (lọc `HotelId`, A-10) đã dựng. H3 (cổng sự kiện) KHÔNG cần ở lượt này: phần EV-18 hoãn (A-101).
- CSDL đã cài bản cũ: chạy trước script `scripts/sql/2026-11-29_thong-bao-mau-quy-tac-theo-khach-san.sql` (repo phần mềm; `HotelId` thành NOT NULL).
- Module phải ✔ trước (phụ thuộc cứng): không.
- Bảng của module khác chức năng này dùng (`Hotel`, `NotificationLog`, `NotificationRule`): **có thì dùng nguyên, chưa có thì tạo phần thiếu** (model + repository — rules.md B1–B2); không sở hữu, không sửa DDL.

## SQL

- sql-table/NotificationTemplate.sql
- sql-table/Hotel.sql
- sql-table/NotificationLog.sql
- sql-table/NotificationRule.sql

## Hint

(vào `/sql-interview`; **không dán DDL** — đọc các tệp ở mục SQL)

- Spec `NotificationTemplate`: MỘT entity `NotificationTemplate` (14 cột), THEO KHÁCH SẠN (`IHotelScoped`, repository `HotelScopedRepository`; client không gửi `HotelId`; không `[CategorySql]` / cache danh mục lõi — conventions mục 3).
- Phạm vi A-101: KHÔNG chọn phạm vi, KHÔNG «Tạo bản riêng», KHÔNG cảnh báo mẫu chung, KHÔNG nhận EV-18, KHÔNG Xuất / Nhập Excel (`listStandard.exclude: [export, import]`, lý do A-101); CÓ ô chọn dòng + `BatchActivate` · `BatchDeactivate` · `BatchDelete` (R-14-01-35…38: một hộp xác nhận chung khi Tắt mẫu đang được quy tắc dùng, máy chủ kiểm lại cờ xác nhận; Xoá lô loại từng dòng bị chặn, dòng khác vẫn xoá).
- Script SQL nạp 17 mẫu mặc định cho từng khách sạn đang có: viết trong lượt sinh này (R-14-01-22, -23, -26, -27; nguyên văn `doc/modules/MOD-14_thong-bao-tu-dong/05_du-lieu.md`; chạy lại không trùng, không đè bản đã sửa; `CreatedUser` 0). Không INSERT ở tệp bảng (A-64).
- Không sinh quy tắc (`NotificationRule` chỉ đọc để đếm tham chiếu; 17 quy tắc nạp khi sinh #43).
- Quy ước chung PMS (`../../_architecture/_session/conventions.md`): schema `dbo`, `Id int IDENTITY`, `Status bit`, KHÔNG khoá ngoại vật lý, 4 cột kiểm toán AUD4 (`CreatedUser int NOT NULL`, ghi `0` = Hệ thống cho dữ liệu nạp), collation `Vietnamese_100_CI_AS` ◐ (A-59, A-60).
- Quy tắc nghiệp vụ: các dòng `R-…` của `F-14-01-mau-thong-bao` (`../../_architecture/features/`) — nguồn chuẩn; mã lỗi và nhật ký theo từng dòng; dòng ghi «BỎ theo A-101» / «HOÃN theo A-101» KHÔNG hiện thực.
- Nhật ký đổi giá trị: `adm.Log` một dòng mỗi trường (A-67). Mọi truy vấn lọc theo `HotelId` (H1).

## Chức năng

| Mã | Chức năng | Trạng thái |
|---|---|---|
| F-14-01 | Mẫu thông báo | chot |

## Màn hình

| # | Màn | Loại | Khung FE | Chức năng | Đề xuất UI/UX |
|---|---|---|---|---|---|
| M1 | Chọn phạm vi — BỎ theo A-101, không dựng | — | — | F-14-01 | [dev duyệt 2026-11-29] (A-101): bỏ; F-14-01 mục Giao diện (M0) |
| M2 | Danh sách mẫu của khách sạn, chọn dòng, Bật / Tắt / Xoá hàng loạt | danh sách | list | F-14-01 | [dev duyệt 2026-11-29] (A-101); chi tiết ở mục Giao diện của F-14-01 (M1) |
| M3 | Hộp thêm / sửa mẫu (dialog-lg) | hộp thoại | form-dialog | F-14-01 | [dev duyệt 2026-11-21, sửa 2026-11-29 theo A-101]; F-14-01 (M2) |
| M4 | Hộp xem trước (dialog-lg, mở chồng) | hộp thoại | detail-dialog | F-14-01 | [dev duyệt 2026-11-21]; F-14-01 (M3) |
| M5 | Xác nhận xoá, cảnh báo khi lưu, Tắt / Xoá hàng loạt | hộp thoại | confirm | F-14-01 | F-14-01 (M4, M6, M7, M8; M5 cũ bỏ theo A-101) |

## Quyền cần seed

- `NotificationTemplate/Index · Edit · Delete` theo R67 (A-101; cách gán ở F-14-01 mục Phạm vi dữ liệu & quyền): thêm, sửa, `BatchActivate` / `BatchDeactivate` dùng `Edit`; `BatchDelete` dùng `Delete`; xem, nạp một mẫu, đếm, Xem trước dùng `Index`. KHÔNG `Create` / `Preview` riêng, KHÔNG `Export` / `Import` / `CopyShared`.
- Đăng ký ở SSO (`permission_registry: sso`): script khuôn `sso-register-functions.sql`, `@AppCode = hms` — dev tự chạy. Tên quyền theo `Controller/Action`; mã hành động SRS chỉ là cột truy vết (A-09).

## Cần kiểm

- `/spec-lint`: R33–R35 (1 entity, không vượt 5), R74 (tên controller `NotificationTemplate` duy nhất toàn repo — đã kiểm với 60 controller lõi), R66 (`screens-check`), R79/R78 (script SQL).
- Khớp `../../_architecture/features/`: chạy `node scripts/features/check-features.mjs --app PMS` (0 lỗi) và `check-flow-keys` (0 lỗi) sau khi sinh; lệch ⇒ sửa tệp chức năng / `sql-table` TRƯỚC, mã sau.
- Test: mẫu khách sạn khác bị từ chối (đơn và lô); lô Xoá có dòng bị chặn; lô Tắt thiếu cờ xác nhận không ghi gì; script nạp chạy hai lần không trùng, không đè bản sửa.
- `/review` + `/fe-review` (hoãn `/test` — S11). `/spec-lint` R83: ngoại lệ Xuất / Nhập có lý do A-101.

## Chạy tay sau khi sinh

- Seed quyền SSO (mục "Quyền cần seed"); dev chạy script, không chạy trên CSDL thật khi chưa duyệt.
- Script nạp 17 mẫu mặc định: chạy sau script chuyển lược đồ, theo luật SQL của dự án (sao lưu, chạy thử, chạy thật, SELECT kiểm).
- Kiểm: người dùng khách sạn A KHÔNG đọc / sửa được bản ghi khách sạn B (A-10 — test M15 số 4 của SRS).
- Xoá: chặn khi mẫu còn hoạt động hoặc còn `NotificationRule` / `NotificationLog` tham chiếu (R-14-01-14, DC-12); danh sách tham chiếu logic: mặc định `sql-table/_config.json` (A-81; QP-5 ở `MODULES.md`).
- Cập nhật `MODULES.md` mục 2 (cột TT), 8, 10 bằng `/plan-modules --app PMS --cap-nhat`.

## Còn mở

- Không có mã mở ở tệp chức năng.
- Chi tiết [AI đề xuất] theo A-101 (trần lô, xác nhận ở máy chủ, 403 cho khách sạn khác, phạm vi script nạp): mục `## Còn mở` của F-14-01, dev xác nhận ở `/sql-interview`.
- Khách sạn mới chưa tự có mẫu (A-101: làm sau). UI/UX phức tạp hoãn, ghi nợ (A-101).
- Điểm mở SRS (`OQ-…`) và bảng "Điểm cần dev quyết" của mục Giao diện: dev đã chốt theo mặc định (đợt 1: A-67; đợt 2–5: A-81, 2026-11-21) — ghi ở mục `## Còn mở` của từng tệp chức năng.
