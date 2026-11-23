---
module: Warehouse
module_no: 2
plan_no: 14
controller: Warehouse
route: api/main/Warehouse
loai: danh-muc
luong: chot
trang_thai: da-sinh   # đã sinh BE + FE 2026-11-22 (D-23 ở MODULES.md)
phu_thuoc: []
features: [F-02-16]
tables:
  - sql-table/Warehouse.sql | chu-dinh-nghia
  - sql-table/Service.sql | chi-doc
  - sql-table/StockCount.sql | chi-doc
  - sql-table/StockMovement.sql | chi-doc
  - sql-table/StockTransfer.sql | chi-doc
  - sql-table/TransactionItem.sql | chi-doc
---

# 14 — Warehouse

> Prompt module v2 sinh ngày 2026-11-21 bởi `/plan-modules --cap-nhat` từ `../MODULES.md` §9.14 (nguồn sự thật — prompt này chỉ trỏ tới). **AI không tự chạy**: dev review rồi gõ `/gen-module 14`.

## Mục tiêu

Quản lý danh sách kho của MỘT khách sạn (Kho chính, kho quầy bar, kho tầng).

Module #14/48 · lớp L2 · loại 📚 · luồng ✅ (mọi chức năng đã chốt). Controller = tên spec = `Warehouse`.

## Điều kiện trước

- Hạ tầng: **H2** (bảng nền tảng + `SeedLedger`) đã có trong CSDL; **H1** `HotelContext` (lọc `HotelId`, A-10) đã dựng.
- Module phải ✔ trước (phụ thuộc cứng): không.
- Bảng của module khác chức năng này dùng (`Service`, `StockCount`, `StockMovement`, `StockTransfer`, `TransactionItem`): **có thì dùng nguyên, chưa có thì tạo phần thiếu** (model + repository — rules.md B1–B2); không sở hữu, không sửa DDL.

## SQL

- sql-table/Warehouse.sql
- sql-table/Service.sql
- sql-table/StockCount.sql
- sql-table/StockMovement.sql
- sql-table/StockTransfer.sql
- sql-table/TransactionItem.sql

## Hint

(vào `/sql-interview`; **không dán DDL** — đọc các tệp ở mục SQL)

- Spec `Warehouse`: MỘT entity `Warehouse` (9 cột).
- Quy ước chung PMS (`../../_architecture/_session/conventions.md`): schema `dbo`, `Id int IDENTITY`, `Status bit`, KHÔNG khoá ngoại vật lý, 4 cột kiểm toán AUD4 (`CreatedUser int NOT NULL`, ghi `0` = Hệ thống cho dữ liệu nạp), collation `Vietnamese_100_CI_AS` ◐ (A-59, A-60).
- Quy tắc nghiệp vụ: các dòng `R-…` của `F-02-16-danh-muc-kho` (`../../_architecture/features/`) — nguồn chuẩn; mã lỗi và nhật ký theo từng dòng.
- Nhật ký đổi giá trị: `adm.Log` một dòng mỗi trường (A-67). Mọi truy vấn lọc theo `HotelId` (H1).

## Chức năng

| Mã | Chức năng | Trạng thái |
|---|---|---|
| F-02-16 | Danh mục kho | chot |

## Màn hình

| # | Màn | Loại | Khung FE | Chức năng | Đề xuất UI/UX |
|---|---|---|---|---|---|
| M1 | Hộp thoại Danh mục kho | hộp thoại | form-dialog | F-02-16 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-02-16 (M1) |
| M2 | Hộp thoại thêm / sửa (dialog-md, một lưới vì dưới 5 ô) | hộp thoại | form-dialog | F-02-16 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-02-16 (M2) |
| M3 | Cảnh báo ngừng sử dụng (confirm, dialog-md) | hộp thoại | confirm | F-02-16 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-02-16 (M4) |

## Quyền cần seed

- Bộ sinh: `Warehouse/Index · Detail · Edit · Delete` — KHÔNG `Export` / `Import` (UI-02-16-5: SRS không có xuất / nhập file; dev duyệt); chức năng không cho sửa / xoá thì bỏ `Edit` / `Delete` (theo quy tắc `R-…`).
- Đăng ký ở SSO (`permission_registry: sso`): script khuôn `sso-register-functions.sql`, `@AppCode = hms` — dev tự chạy. Tên quyền theo `Controller/Action`; mã hành động SRS chỉ là cột truy vết (A-09).

## Cần kiểm

- `/spec-lint`: R33–R35 (1 entity, không vượt 5), R74 (tên controller `Warehouse` duy nhất toàn repo — đã kiểm với 60 controller lõi), R66 (`screens-check`), R79/R78 (script SQL).
- Khớp `../../_architecture/features/`: chạy `node scripts/features/check-features.mjs --app PMS` (0 lỗi) và `check-flow-keys` (0 lỗi) sau khi sinh; lệch ⇒ sửa tệp chức năng / `sql-table` TRƯỚC, mã sau.
- `/review` + `/fe-review` (hoãn `/test` — S11). Danh mục: ô chọn nạp qua `categoryData` (cache của lõi).

## Chạy tay sau khi sinh

- Seed quyền SSO (mục "Quyền cần seed"); dev chạy script, không chạy trên CSDL thật khi chưa duyệt.
- Kiểm: người dùng khách sạn A KHÔNG đọc / sửa được bản ghi khách sạn B (A-10 — test M15 số 4 của SRS).
- Xoá: chặn khi còn bảng khác tham chiếu (DC-12) — danh sách tham chiếu logic: mặc định `sql-table/_config.json` (dev chốt theo mặc định, A-81; QP-5 ở `MODULES.md`), tạm theo từng quy tắc `R-…` của chức năng.
- Cập nhật `MODULES.md` mục 2 (cột TT), 8, 10 bằng `/plan-modules --app PMS --cap-nhat`.

## Còn mở

- Không có mã mở ở tệp chức năng.
- Điểm cần dev quyết ở giao diện: bảng "Điểm cần dev quyết" của mục Giao diện đã duyệt theo mặc định (đợt 1: A-67; đợt 2–5: A-81, 2026-11-21).
