---
module: EInvoiceProvider
module_no: 9
plan_no: 33
controller: EInvoiceProvider
route: api/main/EInvoiceProvider
loai: danh-muc
luong: chot
trang_thai: chua-sinh
phu_thuoc: []
features: [F-09-04, F-09-05]
tables:
  - sql-table/EInvoiceProviderConfig.sql | chu-dinh-nghia
  - sql-table/EInvoiceProviderConfigValue.sql | chu-dinh-nghia
  - sql-table/EInvoiceSetting.sql | chu-dinh-nghia
  - sql-table/EInvoiceTaxRateMap.sql | chu-dinh-nghia
  - sql-table/CommandRequest.sql | doc-ghi
  - sql-table/EInvoice.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
  - sql-table/Transaction.sql | chi-doc
---

# 33 — EInvoiceProvider

> Prompt module v2 sinh ngày 2026-11-21 bởi `/plan-modules --cap-nhat` từ `../MODULES.md` §9.33 (nguồn sự thật — prompt này chỉ trỏ tới). **AI không tự chạy**: dev review rồi gõ `/gen-module 33`.

## Mục tiêu

Khai báo nhà cung cấp hoá đơn điện tử của khách sạn (ProviderCode chọn trong danh sách bộ chuyển đổi đã cài, mẫu số, ký hiệu, địa chỉ kết nối, tài khoản, khoá, các khoá riêng của nhà cung cấp, nhãn môi trường Thử hoặc Thật);…

Module #33/48 · lớp L7 · loại 📚 · luồng ✅ (mọi chức năng đã chốt). Controller = tên spec = `EInvoiceProvider` (entity gốc `EInvoiceProviderConfig`).

## Điều kiện trước

- Hạ tầng: **H2** (bảng nền tảng + `SeedLedger`) đã có trong CSDL; **H1** `HotelContext` (lọc `HotelId`, A-10) đã dựng.
- Module phải ✔ trước (phụ thuộc cứng): không.
- Bảng của module khác chức năng này dùng (`CommandRequest`, `EInvoice`, `Hotel`, `Transaction`): **có thì dùng nguyên, chưa có thì tạo phần thiếu** (model + repository — rules.md B1–B2); không sở hữu, không sửa DDL.

## SQL

- sql-table/EInvoiceProviderConfig.sql
- sql-table/EInvoiceProviderConfigValue.sql
- sql-table/EInvoiceSetting.sql
- sql-table/EInvoiceTaxRateMap.sql
- sql-table/CommandRequest.sql
- sql-table/EInvoice.sql
- sql-table/Hotel.sql
- sql-table/Transaction.sql

## Hint

(vào `/sql-interview`; **không dán DDL** — đọc các tệp ở mục SQL)

- Spec `EInvoiceProvider`: root `EInvoiceProviderConfig` + `EInvoiceProviderConfigValue` + `EInvoiceSetting` + `EInvoiceTaxRateMap` (bảng con / liên kết); `EInvoiceProviderConfig` 16 cột · `EInvoiceProviderConfigValue` 9 cột · `EInvoiceSetting` 12 cột · `EInvoiceTaxRateMap` 8 cột.
- Quy ước chung PMS (`../../_architecture/_session/conventions.md`): schema `dbo`, `Id int IDENTITY`, `Status bit`, KHÔNG khoá ngoại vật lý, 4 cột kiểm toán AUD4 (`CreatedUser int NOT NULL`, ghi `0` = Hệ thống cho dữ liệu nạp), collation `Vietnamese_100_CI_AS` ◐ (A-59, A-60).
- Quy tắc nghiệp vụ: các dòng `R-…` của 2 chức năng (`F-09-04-cau-hinh-nha-cung-cap-va-thiet-lap`, `F-09-05-anh-xa-muc-thue`) ở `../../_architecture/features/` — nguồn chuẩn; mã lỗi và nhật ký theo từng dòng.
- Nhật ký đổi giá trị: `adm.Log` một dòng mỗi trường (A-67). Mọi truy vấn lọc theo `HotelId` (H1).

## Chức năng

| Mã | Chức năng | Trạng thái |
|---|---|---|
| F-09-04 | Cấu hình nhà cung cấp và thiết lập | chot |
| F-09-05 | Ánh xạ mức thuế | chot |

## Màn hình

| # | Màn | Loại | Khung FE | Chức năng | Đề xuất UI/UX |
|---|---|---|---|---|---|
| M1 | Trang Cấu hình hoá đơn điện tử (settings-page) | trang | settings-page | F-09-04 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-09-04 (M1) |
| M2 | Hộp cấu hình (form-dialog, dialog-lg, 2 cột, một hộp cho thêm và sửa) | hộp thoại | form-dialog | F-09-04 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-09-04 (M2) |
| M3 | Hộp xác nhận đóng dòng cũ (confirm, dialog-md) | hộp thoại | confirm | F-09-04 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-09-04 (M3) |
| M4 | Hộp xác nhận xoá giá trị khoá (confirm, dialog-md) | hộp thoại | confirm | F-09-04 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-09-04 (M4) |
| M5 | Hộp bảng khả năng (detail-dialog, dialog-xl, chỉ đọc, footer Đóng) | hộp thoại | detail-dialog | F-09-04 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-09-04 (M6) |
| M6 | Màn Ánh xạ mức thuế | — | — | F-09-05 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-09-05 (M1) |
| M7 | Hộp ánh xạ (dialog-md, một hộp cho thêm và sửa) | hộp thoại | form-dialog | F-09-05 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-09-05 (M2) |
| M8 | Hộp xác nhận xoá (confirm, dialog-sm) | hộp thoại | confirm | F-09-05 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-09-05 (M3) |

## Quyền cần seed

- Bộ sinh: `EInvoiceProvider/Index · Detail · Edit · Delete · Export · Import` theo **bộ list chuẩn** (Xuất · Nhập · ô chọn dòng + hành động hàng loạt; `ux/kinds/list.md`, checklist phỏng vấn): CÓ mặc định. Tắt chỉ khi nguồn CẤM tường minh (SRS «không làm», riêng tư, chỉ đọc) hoặc dev nói rõ ở phỏng vấn — «SRS không đòi» / «điểm chung C3» trong tệp chức năng KHÔNG phải lý do (A-81); chức năng không cho sửa / xoá thì bỏ `Edit` / `Delete` (theo quy tắc `R-…`).
- Đăng ký ở SSO (`permission_registry: sso`): script khuôn `sso-register-functions.sql`, `@AppCode = hms` — dev tự chạy. Tên quyền theo `Controller/Action`; mã hành động SRS chỉ là cột truy vết (A-09).

## Cần kiểm

- `/spec-lint`: R33–R35 (4 entity, không vượt 5), R74 (tên controller `EInvoiceProvider` duy nhất toàn repo — đã kiểm với 60 controller lõi), R66 (`screens-check`), R79/R78 (script SQL).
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
