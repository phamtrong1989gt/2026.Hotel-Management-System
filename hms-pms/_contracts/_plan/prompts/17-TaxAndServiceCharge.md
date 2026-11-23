---
module: TaxAndServiceCharge
module_no: 2
plan_no: 17
controller: TaxAndServiceCharge
route: api/main/TaxAndServiceCharge
loai: danh-muc
luong: chot
trang_thai: da-sinh   # đã sinh BE + FE 2026-11-23 (D-27 ở MODULES.md)
phu_thuoc: []
features: [F-02-13]
tables:
  - sql-table/TaxAndServiceCharge.sql | chu-dinh-nghia
  - sql-table/Hotel.sql | chi-doc
---

# 17 — TaxAndServiceCharge

> Prompt module v2 sinh ngày 2026-11-21 bởi `/plan-modules --cap-nhat` từ `../MODULES.md` §9.17 (nguồn sự thật — prompt này chỉ trỏ tới). **AI không tự chạy**: dev review rồi gõ `/gen-module 17`.

## Mục tiêu

Quản lý danh sách các mức phần trăm thuế và phí dịch vụ của MỘT khách sạn để chọn nhanh khi cấu hình thuế suất (TaxRate) và phí dịch vụ (ServiceCharge) của dịch vụ, tránh gõ tay lặp lại.

Module #17/48 · lớp L2 · loại 📚 · luồng ✅ (mọi chức năng đã chốt). Controller = tên spec = `TaxAndServiceCharge`.

## Điều kiện trước

- Hạ tầng: **H2** (bảng nền tảng + `SeedLedger`) đã có trong CSDL; **H1** `HotelContext` (lọc `HotelId`, A-10) đã dựng.
- Module phải ✔ trước (phụ thuộc cứng): không.
- Bảng của module khác chức năng này dùng (`Hotel`): **có thì dùng nguyên, chưa có thì tạo phần thiếu** (model + repository — rules.md B1–B2); không sở hữu, không sửa DDL.

## SQL

- sql-table/TaxAndServiceCharge.sql
- sql-table/Hotel.sql

## Hint

(vào `/sql-interview`; **không dán DDL** — đọc các tệp ở mục SQL)

- Spec `TaxAndServiceCharge`: MỘT entity `TaxAndServiceCharge` (9 cột).
- Quy ước chung PMS (`../../_architecture/_session/conventions.md`): schema `dbo`, `Id int IDENTITY`, `Status bit`, KHÔNG khoá ngoại vật lý, 4 cột kiểm toán AUD4 (`CreatedUser int NOT NULL`, ghi `0` = Hệ thống cho dữ liệu nạp), collation `Vietnamese_100_CI_AS` ◐ (A-59, A-60).
- Quy tắc nghiệp vụ: các dòng `R-…` của `F-02-13-thue-va-phi` (`../../_architecture/features/`) — nguồn chuẩn; mã lỗi và nhật ký theo từng dòng.
- Nhật ký đổi giá trị: `adm.Log` một dòng mỗi trường (A-67). Mọi truy vấn lọc theo `HotelId` (H1).

## Chức năng

| Mã | Chức năng | Trạng thái |
|---|---|---|
| F-02-13 | Thuế và phí | chot |

## Màn hình

| # | Màn | Loại | Khung FE | Chức năng | Đề xuất UI/UX |
|---|---|---|---|---|---|
| M1 | Hộp thoại Mức thuế phí | hộp thoại | form-dialog | F-02-13 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-02-13 (M1) |
| M2 | Hộp thoại thêm / sửa (dialog-md, một lưới vì dưới 5 ô) | hộp thoại | form-dialog | F-02-13 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-02-13 (M2) |
| M3 | Xác nhận xoá (confirm, dialog-sm) | hộp thoại | confirm | F-02-13 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-02-13 (M3) |

## Quyền cần seed

- Bộ sinh: `TaxAndServiceCharge/Index · Detail · Edit · Delete · Export · Import` theo **bộ list chuẩn** (Xuất · Nhập · ô chọn dòng + hành động hàng loạt; `ux/kinds/list.md`, checklist phỏng vấn): CÓ mặc định. Tắt chỉ khi nguồn CẤM tường minh (SRS «không làm», riêng tư, chỉ đọc) hoặc dev nói rõ ở phỏng vấn — «SRS không đòi» / «điểm chung C3» trong tệp chức năng KHÔNG phải lý do (A-81); chức năng không cho sửa / xoá thì bỏ `Edit` / `Delete` (theo quy tắc `R-…`).
- Đăng ký ở SSO (`permission_registry: sso`): script khuôn `sso-register-functions.sql`, `@AppCode = hms` — dev tự chạy. Tên quyền theo `Controller/Action`; mã hành động SRS chỉ là cột truy vết (A-09).

## Cần kiểm

- `/spec-lint`: R33–R35 (1 entity, không vượt 5), R74 (tên controller `TaxAndServiceCharge` duy nhất toàn repo — đã kiểm với 60 controller lõi), R66 (`screens-check`), R79/R78 (script SQL).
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
