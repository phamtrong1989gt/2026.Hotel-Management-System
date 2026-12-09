---
module: StockCount
module_no: 12
plan_no: 39
controller: StockCount
route: api/main/StockCount
loai: nghiep-vu
luong: chot
trang_thai: da-sinh   # đã sinh BE + FE 2026-12-01 (D-66 ở MODULES.md, A-132, A-139)
phu_thuoc: [14, 16, 38]
features: [F-12-04, F-12-06]
tables:
  - sql-table/StockCount.sql | chu-dinh-nghia
  - sql-table/StockCountLine.sql | chu-dinh-nghia
  - sql-table/CommandRequest.sql | doc-ghi
  - sql-table/Hotel.sql | chi-doc
  - sql-table/Product.sql | chi-doc
  - sql-table/StockMovement.sql | doc-ghi
  - sql-table/StockSetting.sql | doc-ghi
  - sql-table/TimeSystem.sql | chi-doc
  - sql-table/Unit.sql | chi-doc
  - sql-table/Warehouse.sql | chi-doc
---

# 39 — StockCount

> Prompt module v2 sinh ngày 2026-11-21 bởi `/plan-modules --cap-nhat` từ `../MODULES.md` §9.39 (nguồn sự thật — prompt này chỉ trỏ tới). **AI không tự chạy**: dev review rồi gõ `/gen-module 39`.

## Mục tiêu

Đưa tồn hệ thống khớp tồn thực tế sau kiểm kê bằng MỘT phiếu nhiều dòng của MỘT kho: người dùng nhập số đếm của từng sản phẩm, hệ thống tính lệch và ghi một dòng Adjustment cho mỗi sản phẩm có lệch, vào ngày hệ thống (BP-24).

Module #39/48 · lớp L9 · loại 🔁 · luồng ✅ (mọi chức năng đã chốt). Controller = tên spec = `StockCount`.

## Điều kiện trước

- Hạ tầng: **H2** (bảng nền tảng + `SeedLedger`) đã có trong CSDL; **H1** `HotelContext` (lọc `HotelId`, A-10) đã dựng; **H3** cổng sự kiện `IEventPublisher` (chức năng nhắc EV).
- Module phải ✔ trước (phụ thuộc cứng): #14 Warehouse (prompt `14-Warehouse.md`) · #16 Product (prompt `16-Product.md`) · #38 Stock (prompt `38-Stock.md`)
- Bảng của module khác chức năng này dùng (`CommandRequest`, `Hotel`, `Product`, `StockMovement`, `StockSetting`, `TimeSystem`, `Unit`, `Warehouse`): **có thì dùng nguyên, chưa có thì tạo phần thiếu** (model + repository — rules.md B1–B2); không sở hữu, không sửa DDL.

## SQL

- sql-table/StockCount.sql
- sql-table/StockCountLine.sql
- sql-table/CommandRequest.sql
- sql-table/Hotel.sql
- sql-table/Product.sql
- sql-table/StockMovement.sql
- sql-table/StockSetting.sql
- sql-table/TimeSystem.sql
- sql-table/Unit.sql
- sql-table/Warehouse.sql

## Hint

(vào `/sql-interview`; **không dán DDL** — đọc các tệp ở mục SQL)

- Spec `StockCount`: root `StockCount` + `StockCountLine` (bảng con / liên kết); `StockCount` 16 cột · `StockCountLine` 17 cột.
- Quy ước chung PMS (`../../_architecture/_session/conventions.md`): schema `dbo`, `Id int IDENTITY`, `Status bit`, KHÔNG khoá ngoại vật lý, 4 cột kiểm toán AUD4 (`CreatedUser int NOT NULL`, ghi `0` = Hệ thống cho dữ liệu nạp), collation `Vietnamese_100_CI_AS` ◐ (A-59, A-60).
- Quy tắc nghiệp vụ: các dòng `R-…` của 2 chức năng (`F-12-04-dieu-chinh-kiem-ke-phieu-kiem-ke`, `F-12-06-duyet-phieu-kiem-ke`) ở `../../_architecture/features/` — nguồn chuẩn; mã lỗi và nhật ký theo từng dòng.
- Nhật ký đổi giá trị: `adm.Log` một dòng mỗi trường (A-67). Mọi truy vấn lọc theo `HotelId` (H1).

## Chức năng

| Mã | Chức năng | Trạng thái |
|---|---|---|
| F-12-04 | Điều chỉnh kiểm kê (phiếu kiểm kê) | chot |
| F-12-06 | Duyệt phiếu kiểm kê | chot |

## Màn hình

| # | Màn | Loại | Khung FE | Chức năng | Đề xuất UI/UX |
|---|---|---|---|---|---|
| M1 | Danh sách phiếu kiểm kê | danh sách | list | F-12-04 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-12-04 (M1) |
| M2 | Hộp lập phiếu (dialog-md) | hộp thoại | form-dialog | F-12-04 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-12-04 (M2) |
| M3 | Hộp phiếu kiểm kê (dialog-3xl) | hộp thoại | master-detail-dialog | F-12-04 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-12-04 (M3) |
| M4 | Danh sách phiếu để duyệt | danh sách | list | F-12-06 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-12-06 (M1) |
| M5 | Màn phiếu để duyệt (dialog-fullscreen, không footer) | — | — | F-12-06 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-12-06 (M2) |
| M6 | Hộp đặt ngưỡng (dialog-md) | hộp thoại | form-dialog | F-12-06 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-12-06 (M5) |

## Quyền cần seed

- Bộ sinh (chỉ ĐỌC): `StockCount/Index · Detail · Export`; thao tác ghi đi qua hành động riêng bên dưới — KHÔNG seed `Edit` / `Delete` nếu chức năng không có (xem quy tắc `R-…`).
- Riêng (tệp luồng §3): `StockCount/Approve`, `StockCount/Create`, `StockCount/Delete`, `StockCount/Post`, `StockCount/Reject`.
- Đăng ký ở SSO (`permission_registry: sso`): script khuôn `sso-register-functions.sql`, `@AppCode = hms` — dev tự chạy. Tên quyền theo `Controller/Action`; mã hành động SRS chỉ là cột truy vết (A-09).

## Cần kiểm

- `/spec-lint`: R33–R35 (2 entity, không vượt 5), R74 (tên controller `StockCount` duy nhất toàn repo — đã kiểm với 60 controller lõi), R66 (`screens-check`), R79/R78 (script SQL).
- Khớp `../../_architecture/features/`: chạy `node scripts/features/check-features.mjs --app PMS` (0 lỗi) và `check-flow-keys` (0 lỗi) sau khi sinh; lệch ⇒ sửa tệp chức năng / `sql-table` TRƯỚC, mã sau.
- `/review` + `/fe-review` (hoãn `/test` — S11).

## Chạy tay sau khi sinh

- Seed quyền SSO (mục "Quyền cần seed"); dev chạy script, không chạy trên CSDL thật khi chưa duyệt.
- Kiểm: người dùng khách sạn A KHÔNG đọc / sửa được bản ghi khách sạn B (A-10 — test M15 số 4 của SRS).
- Cập nhật `MODULES.md` mục 2 (cột TT), 8, 10 bằng `/plan-modules --app PMS --cap-nhat`.

## Còn mở

- Không có mã mở ở tệp chức năng.
- Điểm mở SRS (`OQ-…`) và bảng "Điểm cần dev quyết" của mục Giao diện: dev đã chốt theo mặc định (đợt 1: A-67; đợt 2–5: A-81, 2026-11-21) — ghi ở mục `## Còn mở` của từng tệp chức năng.
