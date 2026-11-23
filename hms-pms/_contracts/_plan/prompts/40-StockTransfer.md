---
module: StockTransfer
module_no: 12
plan_no: 40
controller: StockTransfer
route: api/main/StockTransfer
loai: nghiep-vu
luong: chot
trang_thai: chua-sinh
phu_thuoc: [14, 16]
features: [F-12-07]
tables:
  - sql-table/StockTransfer.sql | chu-dinh-nghia
  - sql-table/CommandRequest.sql | doc-ghi
  - sql-table/Hotel.sql | chi-doc
  - sql-table/Product.sql | chi-doc
  - sql-table/StockMovement.sql | doc-ghi
  - sql-table/TimeSystem.sql | chi-doc
  - sql-table/Unit.sql | chi-doc
  - sql-table/Warehouse.sql | chi-doc
---

# 40 — StockTransfer

> Prompt module v2 sinh ngày 2026-11-21 bởi `/plan-modules --cap-nhat` từ `../MODULES.md` §9.40 (nguồn sự thật — prompt này chỉ trỏ tới). **AI không tự chạy**: dev review rồi gõ `/gen-module 40`.

## Mục tiêu

Chuyển hàng của MỘT sản phẩm từ kho này sang kho khác của cùng khách sạn: mỗi phiếu chuyển đúng một sản phẩm, được ghi trong MỘT giao dịch gồm một phiếu StockTransfer và hai dòng sổ kho cùng TransferId — dòng Export ở kho…

Module #40/48 · lớp L9 · loại 🔁 · luồng ✅ (mọi chức năng đã chốt). Controller = tên spec = `StockTransfer`.

## Điều kiện trước

- Hạ tầng: **H2** (bảng nền tảng + `SeedLedger`) đã có trong CSDL; **H1** `HotelContext` (lọc `HotelId`, A-10) đã dựng; **H3** cổng sự kiện `IEventPublisher` (chức năng nhắc EV).
- Module phải ✔ trước (phụ thuộc cứng): #14 Warehouse (prompt `14-Warehouse.md`) · #16 Product (prompt `16-Product.md`)
- Bảng của module khác chức năng này dùng (`CommandRequest`, `Hotel`, `Product`, `StockMovement`, `TimeSystem`, `Unit`, `Warehouse`): **có thì dùng nguyên, chưa có thì tạo phần thiếu** (model + repository — rules.md B1–B2); không sở hữu, không sửa DDL.

## SQL

- sql-table/StockTransfer.sql
- sql-table/CommandRequest.sql
- sql-table/Hotel.sql
- sql-table/Product.sql
- sql-table/StockMovement.sql
- sql-table/TimeSystem.sql
- sql-table/Unit.sql
- sql-table/Warehouse.sql

## Hint

(vào `/sql-interview`; **không dán DDL** — đọc các tệp ở mục SQL)

- Spec `StockTransfer`: MỘT entity `StockTransfer` (10 cột).
- Quy ước chung PMS (`../../_architecture/_session/conventions.md`): schema `dbo`, `Id int IDENTITY`, `Status bit`, KHÔNG khoá ngoại vật lý, 4 cột kiểm toán AUD4 (`CreatedUser int NOT NULL`, ghi `0` = Hệ thống cho dữ liệu nạp), collation `Vietnamese_100_CI_AS` ◐ (A-59, A-60).
- Quy tắc nghiệp vụ: các dòng `R-…` của `F-12-07-chuyen-kho` (`../../_architecture/features/`) — nguồn chuẩn; mã lỗi và nhật ký theo từng dòng.
- Nhật ký đổi giá trị: `adm.Log` một dòng mỗi trường (A-67). Mọi truy vấn lọc theo `HotelId` (H1).

## Chức năng

| Mã | Chức năng | Trạng thái |
|---|---|---|
| F-12-07 | Chuyển kho | chot |

## Màn hình

| # | Màn | Loại | Khung FE | Chức năng | Đề xuất UI/UX |
|---|---|---|---|---|---|
| M1 | Danh sách phiếu chuyển kho | danh sách | list | F-12-07 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-12-07 (M1) |
| M2 | Hộp Chuyển kho (dialog-lg) | hộp thoại | form-dialog | F-12-07 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-12-07 (M2) |
| M3 | Hộp xem phiếu (dialog-lg, chỉ đọc, footer Đóng) | hộp thoại | detail-dialog | F-12-07 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-12-07 (M3) |

## Quyền cần seed

- Bộ sinh (chỉ ĐỌC): `StockTransfer/Index · Detail · Export`; thao tác ghi đi qua hành động riêng bên dưới — KHÔNG seed `Edit` / `Delete` nếu chức năng không có (xem quy tắc `R-…`).
- Riêng (tệp luồng §3): `StockTransfer/Create`.
- Đăng ký ở SSO (`permission_registry: sso`): script khuôn `sso-register-functions.sql`, `@AppCode = hms` — dev tự chạy. Tên quyền theo `Controller/Action`; mã hành động SRS chỉ là cột truy vết (A-09).

## Cần kiểm

- `/spec-lint`: R33–R35 (1 entity, không vượt 5), R74 (tên controller `StockTransfer` duy nhất toàn repo — đã kiểm với 60 controller lõi), R66 (`screens-check`), R79/R78 (script SQL).
- Khớp `../../_architecture/features/`: chạy `node scripts/features/check-features.mjs --app PMS` (0 lỗi) và `check-flow-keys` (0 lỗi) sau khi sinh; lệch ⇒ sửa tệp chức năng / `sql-table` TRƯỚC, mã sau.
- `/review` + `/fe-review` (hoãn `/test` — S11).

## Chạy tay sau khi sinh

- Seed quyền SSO (mục "Quyền cần seed"); dev chạy script, không chạy trên CSDL thật khi chưa duyệt.
- Kiểm: người dùng khách sạn A KHÔNG đọc / sửa được bản ghi khách sạn B (A-10 — test M15 số 4 của SRS).
- Cập nhật `MODULES.md` mục 2 (cột TT), 8, 10 bằng `/plan-modules --app PMS --cap-nhat`.

## Còn mở

- Không có mã mở ở tệp chức năng.
- Điểm mở SRS (`OQ-…`) và bảng "Điểm cần dev quyết" của mục Giao diện: dev đã chốt theo mặc định (đợt 1: A-67; đợt 2–5: A-81, 2026-11-21) — ghi ở mục `## Còn mở` của từng tệp chức năng.
