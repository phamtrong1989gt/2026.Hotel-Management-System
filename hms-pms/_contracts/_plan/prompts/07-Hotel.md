---
module: Hotel
module_no: 2
plan_no: 7
controller: Hotel
route: api/main/Hotel
loai: nghiep-vu
luong: chot
trang_thai: da-sinh   # phần 1 (F-02-01 + resolver + H3) đã sinh + chạy thật 2026-11-22; phần 2 (F-02-14, F-02-15, tab 2–7) hoãn — xem MODULES.md §9.7 / D-20 / D-21
phu_thuoc: []
features: [F-02-01, F-02-14, F-02-15]
tables:
  - sql-table/Hotel.sql | chu-dinh-nghia
  - sql-table/PartnerGroup.sql | doc-ghi
  - sql-table/ShiftDefinition.sql | doc-ghi
  - sql-table/Payment.sql | doc-ghi
  - sql-table/ComplaintCategory.sql | doc-ghi
  - sql-table/AdvancedNote.sql | doc-ghi
  - sql-table/BookingStatus.sql | doc-ghi
  - sql-table/GuestClass.sql | doc-ghi
  - sql-table/Customer.sql | chi-doc
  - sql-table/Floor.sql | doc-ghi
  - sql-table/HotelServiceBinding.sql | doc-ghi
  - sql-table/NotificationRule.sql | doc-ghi
  - sql-table/NotificationTemplate.sql | doc-ghi
  - sql-table/Partner.sql | doc-ghi
  - sql-table/Product.sql | doc-ghi
  - sql-table/ProductsService.sql | doc-ghi
  - sql-table/Room.sql | chi-doc
  - sql-table/RoomBlock.sql | chi-doc
  - sql-table/RoomType.sql | doc-ghi
  - sql-table/Service.sql | doc-ghi
  - sql-table/ServiceType.sql | doc-ghi
  - sql-table/TaxAndServiceCharge.sql | doc-ghi
  - sql-table/TimeSystem.sql | doc-ghi
  - sql-table/Transaction.sql | chi-doc
  - sql-table/Unit.sql | doc-ghi
  - sql-table/Warehouse.sql | doc-ghi
  - sql-table/Zone.sql | doc-ghi
---

# 07 — Hotel

> Prompt module v2 sinh ngày 2026-11-21 bởi `/plan-modules --cap-nhat` từ `../MODULES.md` §9.7 (nguồn sự thật — prompt này chỉ trỏ tới). **AI không tự chạy**: dev review rồi gõ `/gen-module 7`.

## Mục tiêu

Quản lý danh sách khách sạn của công ty và thông tin chung của từng khách sạn: liên hệ và pháp lý, giờ chuẩn nhận và trả phòng, phút ân hạn, mười ba tham số vận hành, công tắc kết nối kênh bán, mức thuế và phí dịch vụ mặc định.

Module #7/48 · lớp L2 · loại 🗂 · luồng ✅ (mọi chức năng đã chốt). Controller = tên spec = `Hotel`.

## Điều kiện trước

- Hạ tầng: **H2** (bảng nền tảng + `SeedLedger`) đã có trong CSDL; **H1** `HotelContext` (lọc `HotelId`, A-10) đã dựng; **H3** cổng sự kiện `IEventPublisher` (chức năng nhắc EV).
- Module phải ✔ trước (phụ thuộc cứng): không.
- Bảng của module khác chức năng này dùng (`Customer`, `Floor`, `HotelServiceBinding`, `NotificationRule`, `NotificationTemplate`, `Partner`, `Product`, `ProductsService`, `Room`, `RoomBlock`, `RoomType`, `Service`, `ServiceType`, `TaxAndServiceCharge`, `TimeSystem`, `Transaction`, `Unit`, `Warehouse`, `Zone`): **có thì dùng nguyên, chưa có thì tạo phần thiếu** (model + repository — rules.md B1–B2); không sở hữu, không sửa DDL.

## SQL

- sql-table/Hotel.sql
- sql-table/Customer.sql
- sql-table/Floor.sql
- sql-table/HotelServiceBinding.sql
- sql-table/NotificationRule.sql
- sql-table/NotificationTemplate.sql
- sql-table/Partner.sql
- sql-table/GuestClass.sql
- sql-table/BookingStatus.sql
- sql-table/AdvancedNote.sql
- sql-table/ComplaintCategory.sql
- sql-table/Payment.sql
- sql-table/ShiftDefinition.sql
- sql-table/PartnerGroup.sql
- sql-table/Product.sql
- sql-table/ProductsService.sql
- sql-table/Room.sql
- sql-table/RoomBlock.sql
- sql-table/RoomType.sql
- sql-table/Service.sql
- sql-table/ServiceType.sql
- sql-table/TaxAndServiceCharge.sql
- sql-table/TimeSystem.sql
- sql-table/Transaction.sql
- sql-table/Unit.sql
- sql-table/Warehouse.sql
- sql-table/Zone.sql

## Hint

(vào `/sql-interview`; **không dán DDL** — đọc các tệp ở mục SQL)

- Spec `Hotel`: MỘT entity `Hotel` (38 cột).
- Quy ước chung PMS (`../../_architecture/_session/conventions.md`): schema `dbo`, `Id int IDENTITY`, `Status bit`, KHÔNG khoá ngoại vật lý, 4 cột kiểm toán AUD4 (`CreatedUser int NOT NULL`, ghi `0` = Hệ thống cho dữ liệu nạp), collation `Vietnamese_100_CI_AS` ◐ (A-59, A-60).
- Quy tắc nghiệp vụ: các dòng `R-…` của 3 chức năng (`F-02-01-khach-san`, `F-02-14-kiem-tra-san-sang-khach-san`, `F-02-15-sao-chep-danh-muc-tu-khach-san-khac`) ở `../../_architecture/features/` — nguồn chuẩn; mã lỗi và nhật ký theo từng dòng.
- Nhật ký đổi giá trị: `adm.Log` một dòng mỗi trường (A-67). Mọi truy vấn lọc theo `HotelId` (H1).

## Chức năng

| Mã | Chức năng | Trạng thái |
|---|---|---|
| F-02-01 | Khách sạn | chot |
| F-02-14 | Kiểm tra sẵn sàng khách sạn | chot |
| F-02-15 | Sao chép danh mục từ khách sạn khác | chot |

## Màn hình

| # | Màn | Loại | Khung FE | Chức năng | Đề xuất UI/UX |
|---|---|---|---|---|---|
| M1 | Danh sách khách sạn | danh sách | list | F-02-01 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-02-01 (M1) |
| M2 | Hộp thêm khách sạn (K77) | — | — | F-02-01 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-02-01 (M2) |
| M3 | Hộp khách sạn bảy tab (sửa) | — | — | F-02-01 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-02-01 (M3) |
| M4 | Hộp Kiểm tra sẵn sàng | hộp thoại | detail-dialog | F-02-14 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-02-14 (M1) |
| M5 | Hộp sao chép (dialog-xl, có footer tự dựng) | — | — | F-02-15 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-02-15 (M1) |

## Quyền cần seed

- Bộ sinh: `Hotel/Index · Detail · Edit · Delete · Export · Import` theo **bộ list chuẩn** (Xuất · Nhập · ô chọn dòng + hành động hàng loạt; `ux/kinds/list.md`, checklist phỏng vấn): CÓ mặc định. Tắt chỉ khi nguồn CẤM tường minh (SRS «không làm», riêng tư, chỉ đọc) hoặc dev nói rõ ở phỏng vấn — «SRS không đòi» / «điểm chung C3» trong tệp chức năng KHÔNG phải lý do (A-81); chức năng không cho sửa / xoá thì bỏ `Edit` / `Delete` (theo quy tắc `R-…`).
- Riêng (tệp luồng §3): `Hotel/Create`.
- Đăng ký ở SSO (`permission_registry: sso`): script khuôn `sso-register-functions.sql`, `@AppCode = hms` — dev tự chạy. Tên quyền theo `Controller/Action`; mã hành động SRS chỉ là cột truy vết (A-09).

## Cần kiểm

- `/spec-lint`: R33–R35 (1 entity, không vượt 5), R74 (tên controller `Hotel` duy nhất toàn repo — đã kiểm với 60 controller lõi), R66 (`screens-check`), R79/R78 (script SQL).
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
