---
module: Stock
module_no: 12
plan_no: 38
controller: Stock
route: api/main/Stock
loai: nghiep-vu
luong: chot
trang_thai: da-sinh   # đã sinh BE + FE 2026-12-01 (D-53 ở MODULES.md, A-118, A-125)
phu_thuoc: [16, 14, 31]
features: [F-12-01, F-12-02, F-12-03, F-12-05]
tables:
  - sql-table/StockMovement.sql | chu-dinh-nghia
  - sql-table/StockReceipt.sql | chu-dinh-nghia
  - sql-table/StockSetting.sql | chu-dinh-nghia
  - sql-table/CommandRequest.sql | doc-ghi
  - sql-table/Hotel.sql | chi-doc
  - sql-table/NightAuditLog.sql | chi-doc
  - sql-table/Product.sql | chi-doc
  - sql-table/Service.sql | chi-doc
  - sql-table/StockCount.sql | chi-doc
  - sql-table/StockCountLine.sql | chi-doc
  - sql-table/TimeSystem.sql | chi-doc
  - sql-table/Transaction.sql | chi-doc
  - sql-table/TransactionItem.sql | chi-doc
  - sql-table/Unit.sql | chi-doc
  - sql-table/Warehouse.sql | chi-doc
---

# 38 — Stock

> Prompt module v2 sinh ngày 2026-11-21 bởi `/plan-modules --cap-nhat` từ `../MODULES.md` §9.38 (nguồn sự thật — prompt này chỉ trỏ tới). **AI không tự chạy**: dev review rồi gõ `/gen-module 38`.

## Mục tiêu

Cho Quản lý kho (và Thu ngân, Quản lý theo SRS) tra cứu tồn hiện tại và tồn tại một ngày bất kỳ của từng sản phẩm theo dõi kho, cộng các kho hoặc theo từng kho, kèm Tình trạng so với ngưỡng tối thiểu và tối đa của sản phẩm.

Module #38/48 · lớp L9 · loại 🔁 · luồng ✅ (mọi chức năng đã chốt). Controller = tên spec = `Stock` (entity gốc `StockMovement`).

## Điều kiện trước

- Hạ tầng: **H2** (bảng nền tảng + `SeedLedger`) đã có trong CSDL; **H1** `HotelContext` (lọc `HotelId`, A-10) đã dựng; **H3** cổng sự kiện `IEventPublisher` (chức năng nhắc EV).
- Module phải ✔ trước (phụ thuộc cứng): #16 Product (prompt `16-Product.md`) · #14 Warehouse (prompt `14-Warehouse.md`) · #31 Folio (prompt `31-Folio.md`)
- Bảng của module khác chức năng này dùng (`CommandRequest`, `Hotel`, `NightAuditLog`, `Product`, `Service`, `StockCount`, `TimeSystem`, `Transaction`, `TransactionItem`, `Unit`, `Warehouse`): **có thì dùng nguyên, chưa có thì tạo phần thiếu** (model + repository — rules.md B1–B2); không sở hữu, không sửa DDL.

## SQL

- sql-table/StockMovement.sql
- sql-table/StockReceipt.sql
- sql-table/StockSetting.sql
- sql-table/CommandRequest.sql
- sql-table/Hotel.sql
- sql-table/NightAuditLog.sql
- sql-table/Product.sql
- sql-table/Service.sql
- sql-table/StockCount.sql
- sql-table/StockCountLine.sql
- sql-table/TimeSystem.sql
- sql-table/Transaction.sql
- sql-table/TransactionItem.sql
- sql-table/Unit.sql
- sql-table/Warehouse.sql

## Hint

(vào `/sql-interview`; **không dán DDL** — đọc các tệp ở mục SQL)

- Spec `Stock`: root `StockMovement` + `StockSetting` (bảng con / liên kết); `StockMovement` 12 cột · `StockSetting` 7 cột.
- Quy ước chung PMS (`../../_architecture/_session/conventions.md`): schema `dbo`, `Id int IDENTITY`, `Status bit`, KHÔNG khoá ngoại vật lý, 4 cột kiểm toán AUD4 (`CreatedUser int NOT NULL`, ghi `0` = Hệ thống cho dữ liệu nạp), collation `Vietnamese_100_CI_AS` ◐ (A-59, A-60).
- Quy tắc nghiệp vụ: các dòng `R-…` của 4 chức năng (`F-12-01-ton-kho-theo-san-pham`, `F-12-02-so-bien-dong-kho`, `F-12-03-nhap-kho`, `F-12-05-ghi-kho-tu-dong-va-doi-soat-giao-dich`) ở `../../_architecture/features/` — nguồn chuẩn; mã lỗi và nhật ký theo từng dòng.
- Nhật ký đổi giá trị: `adm.Log` một dòng mỗi trường (A-67). Mọi truy vấn lọc theo `HotelId` (H1).

## Chức năng

| Mã | Chức năng | Trạng thái |
|---|---|---|
| F-12-01 | Tồn kho theo sản phẩm | chot |
| F-12-02 | Sổ biến động kho | chot |
| F-12-03 | Nhập kho | chot |
| F-12-05 | Ghi kho tự động và đối soát giao dịch | chot |

## Màn hình

| # | Màn | Loại | Khung FE | Chức năng | Đề xuất UI/UX |
|---|---|---|---|---|---|
| M1 | Danh sách tồn kho | danh sách | list | F-12-01 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-12-01 (M1) |
| M2 | Danh sách sổ biến động | danh sách | list | F-12-02 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-12-02 (M1) |
| M3 | Hộp xem một dòng (dialog-lg, chỉ đọc, footer Đóng) | hộp thoại | detail-dialog | F-12-02 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-12-02 (M2) |
| M4 | Hộp Nhập kho (dialog-md) | hộp thoại | form-dialog | F-12-03 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-12-03 (M1) |
| M5 | Đối soát dòng kho tự sinh | danh sách | list | F-12-05 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-12-05 (M1) |
| M6 | Chi tiết dòng kho (dialog-xl, chỉ đọc) | hộp thoại | detail-dialog | F-12-05 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-12-05 (M2) |
| M7 | Kiểm toàn vẹn kho | danh sách | list | F-12-05 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-12-05 (M3) |
| M8 | Chi tiết vướng (dialog-md, chỉ đọc) | hộp thoại | detail-dialog | F-12-05 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-12-05 (M4) |

## Quyền cần seed

- Bộ sinh (chỉ ĐỌC): `Stock/Index · Detail · Export`; thao tác ghi đi qua hành động riêng bên dưới — KHÔNG seed `Edit` / `Delete` nếu chức năng không có (xem quy tắc `R-…`).
- Riêng (tệp luồng §3): `Stock/Receive`.
- Đăng ký ở SSO (`permission_registry: sso`): script khuôn `sso-register-functions.sql`, `@AppCode = hms` — dev tự chạy. Tên quyền theo `Controller/Action`; mã hành động SRS chỉ là cột truy vết (A-09).

## Cần kiểm

- `/spec-lint`: R33–R35 (2 entity, không vượt 5), R74 (tên controller `Stock` duy nhất toàn repo — đã kiểm với 60 controller lõi), R66 (`screens-check`), R79/R78 (script SQL).
- Khớp `../../_architecture/features/`: chạy `node scripts/features/check-features.mjs --app PMS` (0 lỗi) và `check-flow-keys` (0 lỗi) sau khi sinh; lệch ⇒ sửa tệp chức năng / `sql-table` TRƯỚC, mã sau.
- `/review` + `/fe-review` (hoãn `/test` — S11).

## Chạy tay sau khi sinh

- Seed quyền SSO (mục "Quyền cần seed"); dev chạy script, không chạy trên CSDL thật khi chưa duyệt.
- Kiểm: người dùng khách sạn A KHÔNG đọc / sửa được bản ghi khách sạn B (A-10 — test M15 số 4 của SRS).
- Cập nhật `MODULES.md` mục 2 (cột TT), 8, 10 bằng `/plan-modules --app PMS --cap-nhat`.

## Còn mở

- Không có mã mở ở tệp chức năng.
- Điểm mở SRS (`OQ-…`) và bảng "Điểm cần dev quyết" của mục Giao diện: dev đã chốt theo mặc định (đợt 1: A-67; đợt 2–5: A-81, 2026-11-21) — ghi ở mục `## Còn mở` của từng tệp chức năng.
