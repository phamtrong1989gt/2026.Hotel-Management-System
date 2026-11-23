---
module: Service
module_no: 2
plan_no: 15
controller: Service
route: api/main/Service
loai: nghiep-vu
luong: chot
trang_thai: da-sinh   # đã sinh BE + FE 2026-11-22 (D-24 ở MODULES.md); màn Gán tách module HotelServiceBinding
phu_thuoc: [13, 2, 14]
features: [F-02-10, F-02-12]
tables:
  - sql-table/Service.sql | chu-dinh-nghia
  - sql-table/HotelServiceBinding.sql | chu-dinh-nghia
  - sql-table/Hotel.sql | chi-doc
  - sql-table/PartnerReceipt.sql | chi-doc
  - sql-table/ProductsService.sql | doc-ghi
  - sql-table/ServiceType.sql | chi-doc
  - sql-table/TaxAndServiceCharge.sql | chi-doc
  - sql-table/TimeSystem.sql | chi-doc
  - sql-table/Transaction.sql | chi-doc
  - sql-table/Unit.sql | chi-doc
  - sql-table/Warehouse.sql | chi-doc
---

# 15 — Service

> Prompt module v2 sinh ngày 2026-11-21 bởi `/plan-modules --cap-nhat` từ `../MODULES.md` §9.15 (nguồn sự thật — prompt này chỉ trỏ tới). **AI không tự chạy**: dev review rồi gõ `/gen-module 15`.

## Mục tiêu

Quản lý các dịch vụ cụ thể của MỘT khách sạn: dịch vụ khách dùng (Revenue) và phương thức thanh toán (Payment).

Module #15/48 · lớp L2 · loại 🗂 · luồng ✅ (mọi chức năng đã chốt). Controller = tên spec = `Service`.

## Điều kiện trước

- Hạ tầng: **H2** (bảng nền tảng + `SeedLedger`) đã có trong CSDL; **H1** `HotelContext` (lọc `HotelId`, A-10) đã dựng.
- Module phải ✔ trước (phụ thuộc cứng): #13 ServiceType (prompt `13-ServiceType.md`) · #2 MeasureUnit (prompt `02-MeasureUnit.md`) · #14 Warehouse (prompt `14-Warehouse.md`)
- Bảng của module khác chức năng này dùng (`Hotel`, `PartnerReceipt`, `ProductsService`, `ServiceType`, `TaxAndServiceCharge`, `TimeSystem`, `Transaction`, `Unit`, `Warehouse`): **có thì dùng nguyên, chưa có thì tạo phần thiếu** (model + repository — rules.md B1–B2); không sở hữu, không sửa DDL.

## SQL

- sql-table/Service.sql
- sql-table/HotelServiceBinding.sql
- sql-table/Hotel.sql
- sql-table/PartnerReceipt.sql
- sql-table/ProductsService.sql
- sql-table/ServiceType.sql
- sql-table/TaxAndServiceCharge.sql
- sql-table/TimeSystem.sql
- sql-table/Transaction.sql
- sql-table/Unit.sql
- sql-table/Warehouse.sql

## Hint

(vào `/sql-interview`; **không dán DDL** — đọc các tệp ở mục SQL)

- Spec `Service`: root `Service` + `HotelServiceBinding` (bảng con / liên kết); `Service` 23 cột · `HotelServiceBinding` 7 cột.
- Quy ước chung PMS (`../../_architecture/_session/conventions.md`): schema `dbo`, `Id int IDENTITY`, `Status bit`, KHÔNG khoá ngoại vật lý, 4 cột kiểm toán AUD4 (`CreatedUser int NOT NULL`, ghi `0` = Hệ thống cho dữ liệu nạp), collation `Vietnamese_100_CI_AS` ◐ (A-59, A-60).
- Quy tắc nghiệp vụ: các dòng `R-…` của 2 chức năng (`F-02-10-dich-vu`, `F-02-12-gan-dich-vu-cau-hinh`) ở `../../_architecture/features/` — nguồn chuẩn; mã lỗi và nhật ký theo từng dòng.
- Nhật ký đổi giá trị: `adm.Log` một dòng mỗi trường (A-67). Mọi truy vấn lọc theo `HotelId` (H1).

## Chức năng

| Mã | Chức năng | Trạng thái |
|---|---|---|
| F-02-10 | Dịch vụ (kể cả giá, thuế, phí) | chot |
| F-02-12 | Gán dịch vụ cấu hình | chot |

## Màn hình

| # | Màn | Loại | Khung FE | Chức năng | Đề xuất UI/UX |
|---|---|---|---|---|---|
| M1 | ~~Khung phải Dịch vụ~~ → **Màn riêng route `service`** (dev chốt 2026-11-22: một lưới, lọc Loại dịch vụ ở tiêu đề cột; hộp khách sạn không còn tab) | danh sách | list | F-02-10 | [dev duyệt 2026-11-21] + khối «Dev chốt 2026-11-22» ở mục Giao diện của F-02-10 (M1) |
| M2 | Hộp thoại thêm / sửa dịch vụ | hộp thoại | form-dialog | F-02-10 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-02-10 (M2) |
| M3 | Hộp thoại Đổi giá, thuế, phí (dialog-md) | hộp thoại | form-dialog | F-02-10 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-02-10 (M4) |
| M4 | ~~Thẻ Gán dịch vụ cấu hình~~ → **Màn riêng route `hotel-service-binding`** (module `HotelServiceBinding`, tách vì R35 + một menu một controller; có ô lọc Khách sạn, hộp Gán chọn sẵn + khoá — A-88) | danh sách cố định 6 dòng | list | F-02-12 | [dev duyệt 2026-11-21] + khối «Dev chốt 2026-11-22» ở mục Giao diện của F-02-12 (M1) |
| M5 | Hộp thoại chọn dịch vụ (dialog-md) | hộp thoại | form-dialog | F-02-12 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-02-12 (M2) |
| M6 | Xác nhận bỏ gán (confirm, dialog-md) | hộp thoại | confirm | F-02-12 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-02-12 (M3) |

Màn xem: không có — thông tin xem ngay trong lưới và các hộp thao tác (luật D11; `[AI đề xuất]`, dev duyệt ở `/sql-interview`).

## Quyền cần seed

- **Dev chốt 2026-11-22:** màn Dịch vụ CÓ Xuất + Nhập Excel; hàng loạt thêm Đổi thuế suất / Đổi phí dịch vụ (quyền riêng `ChangePricing`); thuế suất tự do 0–100 (A-87); nút M9 «Mức thuế phí» / «Chọn mức» BỎ; màn Gán thuộc module `HotelServiceBinding` (`Index · Edit · Delete`, KHÔNG Excel). Quyền thật xem `modules/Service/api.yaml` + `sso-072`.
- Bộ sinh: `Service/Index · Detail · Edit · Delete · Export · Import` theo **bộ list chuẩn** (Xuất · Nhập · ô chọn dòng + hành động hàng loạt; `ux/kinds/list.md`, checklist phỏng vấn): CÓ mặc định. Tắt chỉ khi nguồn CẤM tường minh (SRS «không làm», riêng tư, chỉ đọc) hoặc dev nói rõ ở phỏng vấn — «SRS không đòi» / «điểm chung C3» trong tệp chức năng KHÔNG phải lý do (A-81); chức năng không cho sửa / xoá thì bỏ `Edit` / `Delete` (theo quy tắc `R-…`).
- Đăng ký ở SSO (`permission_registry: sso`): script khuôn `sso-register-functions.sql`, `@AppCode = hms` — dev tự chạy. Tên quyền theo `Controller/Action`; mã hành động SRS chỉ là cột truy vết (A-09).

## Cần kiểm

- `/spec-lint`: R33–R35 (2 entity, không vượt 5), R74 (tên controller `Service` duy nhất toàn repo — đã kiểm với 60 controller lõi), R66 (`screens-check`), R79/R78 (script SQL).
- Khớp `../../_architecture/features/`: chạy `node scripts/features/check-features.mjs --app PMS` (0 lỗi) và `check-flow-keys` (0 lỗi) sau khi sinh; lệch ⇒ sửa tệp chức năng / `sql-table` TRƯỚC, mã sau.
- `/review` + `/fe-review` (hoãn `/test` — S11).

## Chạy tay sau khi sinh

- Seed quyền SSO (mục "Quyền cần seed"); dev chạy script, không chạy trên CSDL thật khi chưa duyệt.
- Kiểm: người dùng khách sạn A KHÔNG đọc / sửa được bản ghi khách sạn B (A-10 — test M15 số 4 của SRS).
- Xoá: chặn khi còn bảng khác tham chiếu (DC-12) — danh sách tham chiếu logic: mặc định `sql-table/_config.json` (dev chốt theo mặc định, A-81; QP-5 ở `MODULES.md`), tạm theo từng quy tắc `R-…` của chức năng tới khi có cơ chế.
- Cập nhật `MODULES.md` mục 2 (cột TT), 8, 10 bằng `/plan-modules --app PMS --cap-nhat`.

## Còn mở

- Không có mã mở ở tệp chức năng.
- Điểm mở SRS (`OQ-…`) và bảng "Điểm cần dev quyết" của mục Giao diện: dev đã chốt theo mặc định (đợt 1: A-67; đợt 2–5: A-81, 2026-11-21) — ghi ở mục `## Còn mở` của từng tệp chức năng.
