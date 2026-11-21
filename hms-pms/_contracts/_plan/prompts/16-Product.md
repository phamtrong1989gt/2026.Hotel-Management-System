---
module: Product
module_no: 2
plan_no: 16
controller: Product
route: api/main/Product
loai: nghiep-vu
luong: chot
trang_thai: chua-sinh
phu_thuoc: [2, 15]
features: [F-02-11]
tables:
  - sql-table/Product.sql | chu-dinh-nghia
  - sql-table/ProductsService.sql | chu-dinh-nghia
  - sql-table/Service.sql | chi-doc
  - sql-table/StockCountLine.sql | chi-doc
  - sql-table/StockMovement.sql | chi-doc
  - sql-table/StockTransfer.sql | chi-doc
  - sql-table/TransactionItem.sql | chi-doc
  - sql-table/Unit.sql | chi-doc
  - sql-table/Warehouse.sql | doc-ghi
---

# 16 — Product

> Prompt module v2 sinh ngày 2026-11-21 bởi `/plan-modules --cap-nhat` từ `../MODULES.md` §9.16 (nguồn sự thật — prompt này chỉ trỏ tới). **AI không tự chạy**: dev review rồi gõ `/gen-module 16`.

## Mục tiêu

Quản lý hàng hoá bán kèm của MỘT khách sạn (ví dụ bia, nước ngọt trong Minibar) và gắn mỗi sản phẩm vào một hoặc nhiều dịch vụ có BillType 1 (BillItems) qua bảng nối ProductsService.

Module #16/48 · lớp L2 · loại 🗂 · luồng ✅ (mọi chức năng đã chốt). Controller = tên spec = `Product`.

## Điều kiện trước

- Hạ tầng: **H2** (bảng nền tảng + `SeedLedger`) đã có trong CSDL; **H1** `HotelContext` (lọc `HotelId`, A-10) đã dựng.
- Module phải ✔ trước (phụ thuộc cứng): #2 MeasureUnit, #15 Service (luồng ◐ — chưa có prompt; làm xong luồng rồi mới chạy module này).
- Bảng của module khác chức năng này dùng (`Service`, `StockCountLine`, `StockMovement`, `StockTransfer`, `TransactionItem`, `Unit`, `Warehouse`): **có thì dùng nguyên, chưa có thì tạo phần thiếu** (model + repository — rules.md B1–B2); không sở hữu, không sửa DDL.

## SQL

- sql-table/Product.sql
- sql-table/ProductsService.sql
- sql-table/Service.sql
- sql-table/StockCountLine.sql
- sql-table/StockMovement.sql
- sql-table/StockTransfer.sql
- sql-table/TransactionItem.sql
- sql-table/Unit.sql
- sql-table/Warehouse.sql

## Hint

(vào `/sql-interview`; **không dán DDL** — đọc các tệp ở mục SQL)

- Spec `Product`: root `Product` + `ProductsService` (bảng con / liên kết); `Product` 15 cột · `ProductsService` 2 cột.
- Quy ước chung PMS (`../../_architecture/_session/conventions.md`): schema `dbo`, `Id int IDENTITY`, `Status bit`, KHÔNG khoá ngoại vật lý, 4 cột kiểm toán AUD4 (`CreatedUser int NOT NULL`, ghi `0` = Hệ thống cho dữ liệu nạp), collation `Vietnamese_100_CI_AS` ◐ (A-59, A-60).
- Quy tắc nghiệp vụ: các dòng `R-…` của `F-02-11-san-pham-va-lien-ket-voi-dich-vu` (`../../_architecture/features/`) — nguồn chuẩn; mã lỗi và nhật ký theo từng dòng.
- Nhật ký đổi giá trị: `adm.Log` một dòng mỗi trường (A-67). Mọi truy vấn lọc theo `HotelId` (H1).

## Chức năng

| Mã | Chức năng | Trạng thái |
|---|---|---|
| F-02-11 | Sản phẩm và liên kết với dịch vụ | chot |

## Màn hình

| # | Màn | Loại | Khung FE | Chức năng | Đề xuất UI/UX |
|---|---|---|---|---|---|
| M1 | Danh sách sản phẩm | danh sách | list | F-02-11 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-02-11 (M1) |
| M2 | Hộp thoại thêm / sửa (dialog-lg, ba nhóm có tiêu đề vì nhiều hơn 5 ô) | hộp thoại | form-dialog | F-02-11 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-02-11 (M2) |
| M3 | Hộp thoại Đổi giá, giá nhập và cờ kho (dialog-md) | hộp thoại | form-dialog | F-02-11 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-02-11 (M5) |

Màn xem: không có — thông tin xem ngay trong lưới và các hộp thao tác (luật D11; `[AI đề xuất]`, dev duyệt ở `/sql-interview`).

## Quyền cần seed

- Bộ sinh: `Product/Index · Detail · Edit · Delete` — KHÔNG `Export` / `Import` (UI-02-11-5: SRS không có xuất / nhập file; dev duyệt); chức năng không cho sửa / xoá thì bỏ `Edit` / `Delete` (theo quy tắc `R-…`).
- Đăng ký ở SSO (`permission_registry: sso`): script khuôn `sso-register-functions.sql`, `@AppCode = hms` — dev tự chạy. Tên quyền theo `Controller/Action`; mã hành động SRS chỉ là cột truy vết (A-09).

## Cần kiểm

- `/spec-lint`: R33–R35 (2 entity, không vượt 5), R74 (tên controller `Product` duy nhất toàn repo — đã kiểm với 60 controller lõi), R66 (`screens-check`), R79/R78 (script SQL).
- Khớp `../../_architecture/features/`: chạy `node scripts/features/check-features.mjs --app PMS` (0 lỗi) và `check-flow-keys` (0 lỗi) sau khi sinh; lệch ⇒ sửa tệp chức năng / `sql-table` TRƯỚC, mã sau.
- `/review` + `/fe-review` (hoãn `/test` — S11).

## Chạy tay sau khi sinh

- Seed quyền SSO (mục "Quyền cần seed"); dev chạy script, không chạy trên CSDL thật khi chưa duyệt.
- Kiểm: người dùng khách sạn A KHÔNG đọc / sửa được bản ghi khách sạn B (A-10 — test M15 số 4 của SRS).
- Cập nhật `MODULES.md` mục 2 (cột TT), 8, 10 bằng `/plan-modules --app PMS --cap-nhat`.

## Còn mở

- Không có mã mở ở tệp chức năng.
- Điểm cần dev quyết ở giao diện: bảng "Điểm cần dev quyết" của mục Giao diện (đợt 1 đã duyệt theo mặc định ở A-67; đợt khác chờ Q-60…Q-73).
