---
module: AdvancedNote
module_no: 1
plan_no: 4
controller: AdvancedNote
route: api/main/AdvancedNote
loai: danh-muc
luong: chot
trang_thai: da-sinh   # đã sinh BE + FE 2026-11-22 (D-23 ở MODULES.md)
phu_thuoc: []
features: [F-01-05]
tables:
  - sql-table/AdvancedNote.sql | chu-dinh-nghia
  - sql-table/RoomAdvancedNote.sql | chi-doc
---

# 04 — AdvancedNote

> Prompt module v2 sinh ngày 2026-11-21 bởi `/plan-modules --cap-nhat` từ `../MODULES.md` §9.4 (nguồn sự thật — prompt này chỉ trỏ tới). **AI không tự chạy**: dev review rồi gõ `/gen-module 4`.

## Mục tiêu

Quản lý danh mục nhãn ghi chú nâng cao gắn vào phòng (ví dụ "Phòng hướng biển", "Cần dọn kỹ"); mỗi nhãn có thể phân loại hiển thị cho khách hoặc chỉ nhân viên.

Module #4/48 · lớp L1 · loại 📚 · luồng ✅ (mọi chức năng đã chốt). Controller = tên spec = `AdvancedNote`.

## Điều kiện trước

- Hạ tầng: **H2** (bảng nền tảng + `SeedLedger`) đã có trong CSDL; **H1** `HotelContext` (lọc `HotelId`, A-10) đã dựng.
- Module phải ✔ trước (phụ thuộc cứng): không.
- Bảng của module khác chức năng này dùng (`RoomAdvancedNote`): **có thì dùng nguyên, chưa có thì tạo phần thiếu** (model + repository — rules.md B1–B2); không sở hữu, không sửa DDL.

## SQL

- sql-table/AdvancedNote.sql
- sql-table/RoomAdvancedNote.sql

## Hint

(vào `/sql-interview`; **không dán DDL** — đọc các tệp ở mục SQL)

- Spec `AdvancedNote`: MỘT entity `AdvancedNote` (9 cột).
- Quy ước chung PMS (`../../_architecture/_session/conventions.md`): schema `dbo`, `Id int IDENTITY`, `Status bit`, KHÔNG khoá ngoại vật lý, 4 cột kiểm toán AUD4 (`CreatedUser int NOT NULL`, ghi `0` = Hệ thống cho dữ liệu nạp), collation `Vietnamese_100_CI_AS` ◐ (A-59, A-60).
- Quy tắc nghiệp vụ: các dòng `R-…` của `F-01-05-ghi-chu-nang-cao` (`../../_architecture/features/`) — nguồn chuẩn; mã lỗi và nhật ký theo từng dòng.
- Nhật ký đổi giá trị: `adm.Log` một dòng mỗi trường (A-67). Danh mục dùng chung — KHÔNG có `HotelId`, không lọc theo khách sạn (R-01-05-17; dòng cũ "Mọi truy vấn lọc theo HotelId (H1)" là lệch khuôn, đã sửa 2026-11-21).

## Chức năng

| Mã | Chức năng | Trạng thái |
|---|---|---|
| F-01-05 | Ghi chú nâng cao | chot |

## Màn hình

| # | Màn | Loại | Khung FE | Chức năng | Đề xuất UI/UX |
|---|---|---|---|---|---|
| M1 | Danh sách ghi chú nâng cao | danh sách | list | F-01-05 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-01-05 (M1) |
| M2 | Hộp thoại thêm / sửa (dialog-md) | hộp thoại | form-dialog | F-01-05 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-01-05 (M2) |
| M5 | ~~Nhập Excel~~ — BỎ (dev chốt 2026-11-22: «ko có xuất nhập excel»; đảo UI-01-05-2) | — | — | F-01-05 | KHÔNG sinh (không endpoint `Export` / `ImportTemplate` / `Import`, không quyền `Export`) |
| M6 | Xác nhận đặt Ngừng sử dụng hàng loạt | xác nhận | confirm | F-01-05 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-01-05 (M6) |

## Quyền cần seed

- Bộ sinh: `AdvancedNote/Index · Detail · Edit · Delete` theo **bộ list chuẩn BỎ Xuất / Nhập Excel** (dev chốt 2026-11-22 — đảo «CÓ Xuất · Nhập» của 2026-11-21; VẪN có ô chọn dòng + hành động hàng loạt): hành động hàng loạt theo quyền hành động đơn (Xoá = `Delete`, Đặt Sử dụng / Ngừng sử dụng = `Edit`) — mỗi action đúng MỘT quyền (R67/R73). KHÔNG quyền `Export`, KHÔNG «Xuất đã chọn».
- Đăng ký ở SSO (`permission_registry: sso`): script khuôn `sso-register-functions.sql`, `@AppCode = hms` — dev tự chạy. Tên quyền theo `Controller/Action`; mã hành động SRS chỉ là cột truy vết (A-09).

## Cần kiểm

- `/spec-lint`: R33–R35 (1 entity, không vượt 5), R74 (tên controller `AdvancedNote` duy nhất toàn repo — đã kiểm với 60 controller lõi), R66 (`screens-check`), R79/R78 (script SQL).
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
