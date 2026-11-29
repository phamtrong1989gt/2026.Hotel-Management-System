---
module: EInvoice
module_no: 9
plan_no: 34
controller: EInvoice
route: api/main/EInvoice
loai: nghiep-vu
luong: chot
trang_thai: tam-dong   # A-103 (2026-11-29): dev hoãn module hoá đơn điện tử ở phiên bản này; mở lại bằng chua-sinh khi dev nói
phu_thuoc: [31, 28]
features: [F-09-01, F-09-02, F-09-03]
tables:
  - sql-table/EInvoice.sql | chu-dinh-nghia
  - sql-table/EInvoiceItem.sql | chu-dinh-nghia
  - sql-table/EInvoiceItemSource.sql | chu-dinh-nghia
  - sql-table/EInvoiceReservation.sql | chu-dinh-nghia
  - sql-table/EInvoiceTaxSummary.sql | chu-dinh-nghia
  - sql-table/CommandRequest.sql | doc-ghi
  - sql-table/Customer.sql | chi-doc
  - sql-table/EInvoiceProviderConfig.sql | chi-doc
  - sql-table/EInvoiceProviderConfigValue.sql | chi-doc
  - sql-table/EInvoiceProviderLog.sql | doc-ghi
  - sql-table/EInvoiceProviderRef.sql | doc-ghi
  - sql-table/EInvoiceSetting.sql | chi-doc
  - sql-table/EInvoiceTaxRateMap.sql | chi-doc
  - sql-table/FolioPageInfo.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
  - sql-table/Partner.sql | chi-doc
  - sql-table/PartnerGroup.sql | chi-doc
  - sql-table/Reservation.sql | chi-doc
  - sql-table/ReservationRoom.sql | chi-doc
  - sql-table/Room.sql | chi-doc
  - sql-table/Service.sql | chi-doc
  - sql-table/TimeSystem.sql | chi-doc
  - sql-table/Transaction.sql | chi-doc
  - sql-table/TransactionItem.sql | chi-doc
  - sql-table/Unit.sql | chi-doc
---

# 34 — EInvoice

> Prompt module v2 sinh ngày 2026-11-21 bởi `/plan-modules --cap-nhat` từ `../MODULES.md` §9.34 (nguồn sự thật — prompt này chỉ trỏ tới). **AI không tự chạy**: dev review rồi gõ `/gen-module 34`.

## Mục tiêu

Lập hoá đơn điện tử ở trạng thái Nháp (Draft) từ bill (một trang của một Folio) của một hoặc nhiều đơn hoàn tất cùng khách sạn: chọn bill, chọn người mua (điền sẵn từ thông tin khách của bill, đối tác của đơn), kiểm điều kiện…

Module #34/48 · lớp L7 · loại 🔁 · luồng ✅ (mọi chức năng đã chốt). Controller = tên spec = `EInvoice`.

## Điều kiện trước

- Hạ tầng: **H2** (bảng nền tảng + `SeedLedger`) đã có trong CSDL; **H1** `HotelContext` (lọc `HotelId`, A-10) đã dựng; **H3** cổng sự kiện `IEventPublisher` (chức năng nhắc EV).
- Module phải ✔ trước (phụ thuộc cứng): #31 Folio (prompt `31-Folio.md`) · #28 Reservation (prompt `28-Reservation.md`)
- Bảng của module khác chức năng này dùng (`CommandRequest`, `Customer`, `EInvoiceProviderConfig`, `EInvoiceProviderConfigValue`, `EInvoiceProviderLog`, `EInvoiceProviderRef`, `EInvoiceSetting`, `EInvoiceTaxRateMap`, `FolioPageInfo`, `Hotel`, `Partner`, `PartnerGroup`, `Reservation`, `ReservationRoom`, `Room`, `Service`, `TimeSystem`, `Transaction`, `TransactionItem`, `Unit`): **có thì dùng nguyên, chưa có thì tạo phần thiếu** (model + repository — rules.md B1–B2); không sở hữu, không sửa DDL.

## SQL

- sql-table/EInvoice.sql
- sql-table/EInvoiceItem.sql
- sql-table/EInvoiceItemSource.sql
- sql-table/EInvoiceReservation.sql
- sql-table/EInvoiceTaxSummary.sql
- sql-table/CommandRequest.sql
- sql-table/Customer.sql
- sql-table/EInvoiceProviderConfig.sql
- sql-table/EInvoiceProviderConfigValue.sql
- sql-table/EInvoiceProviderLog.sql
- sql-table/EInvoiceProviderRef.sql
- sql-table/EInvoiceSetting.sql
- sql-table/EInvoiceTaxRateMap.sql
- sql-table/FolioPageInfo.sql
- sql-table/Hotel.sql
- sql-table/Partner.sql
- sql-table/PartnerGroup.sql
- sql-table/Reservation.sql
- sql-table/ReservationRoom.sql
- sql-table/Room.sql
- sql-table/Service.sql
- sql-table/TimeSystem.sql
- sql-table/Transaction.sql
- sql-table/TransactionItem.sql
- sql-table/Unit.sql

## Hint

(vào `/sql-interview`; **không dán DDL** — đọc các tệp ở mục SQL)

- Spec `EInvoice`: root `EInvoice` + `EInvoiceItem` + `EInvoiceItemSource` + `EInvoiceReservation` + `EInvoiceTaxSummary` (bảng con / liên kết); `EInvoice` 56 cột · `EInvoiceItem` 16 cột · `EInvoiceItemSource` 10 cột · `EInvoiceReservation` 8 cột · `EInvoiceTaxSummary` 6 cột.
- Quy ước chung PMS (`../../_architecture/_session/conventions.md`): schema `dbo`, `Id int IDENTITY`, `Status bit`, KHÔNG khoá ngoại vật lý, 4 cột kiểm toán AUD4 (`CreatedUser int NOT NULL`, ghi `0` = Hệ thống cho dữ liệu nạp), collation `Vietnamese_100_CI_AS` ◐ (A-59, A-60).
- Quy tắc nghiệp vụ: các dòng `R-…` của 3 chức năng (`F-09-01-lap-hoa-don-nhap`, `F-09-02-ky-va-phat-hanh`, `F-09-03-dieu-chinh-thay-the-va-huy-hoa-don-da`) ở `../../_architecture/features/` — nguồn chuẩn; mã lỗi và nhật ký theo từng dòng.
- Nhật ký đổi giá trị: `adm.Log` một dòng mỗi trường (A-67). Mọi truy vấn lọc theo `HotelId` (H1).

## Chức năng

| Mã | Chức năng | Trạng thái |
|---|---|---|
| F-09-01 | Lập hoá đơn nháp | chot |
| F-09-02 | Ký và phát hành | chot |
| F-09-03 | Điều chỉnh, thay thế và huỷ hoá đơn đã phát hành | chot |

## Màn hình

| # | Màn | Loại | Khung FE | Chức năng | Đề xuất UI/UX |
|---|---|---|---|---|---|
| M1 | Danh sách hoá đơn nháp | danh sách | list | F-09-01 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-09-01 (M1) |
| M2 | Bill chưa lập hoá đơn | danh sách | list | F-09-01 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-09-01 (M2) |
| M3 | Chọn bill để lập hoá đơn | danh sách | list | F-09-01 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-09-01 (M3) |
| M4 | Hộp lập hoá đơn nháp (dialog-xl, hai cột) | hộp thoại | form-dialog | F-09-01 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-09-01 (M4) |
| M5 | Hộp sửa nháp (dialog-fullscreen, KHÔNG footer) | hộp thoại | multi-tab-dialog | F-09-01 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-09-01 (M5) |
| M6 | Danh sách hoá đơn chờ ký và đã ký | danh sách | list | F-09-02 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-09-02 (M1) |
| M7 | Hộp xác nhận ký (và ký và phát hành, phát hành) | hộp thoại | confirm | F-09-02 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-09-02 (M2) |
| M8 | Danh sách hoá đơn đã phát hành | danh sách | list | F-09-03 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-09-03 (M1) |
| M9 | Hộp huỷ hoá đơn đã phát hành (dialog-md, hộp tự dựng) | — | — | F-09-03 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-09-03 (M4) |
| M10 | Hộp sửa nháp điều chỉnh (master-detail-dialog, dialog-2xl) | hộp thoại | master-detail-dialog | F-09-03 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-09-03 (M5) |
| M11 | Hộp chuỗi quan hệ (detail-dialog, dialog-xl, footer Đóng) | hộp thoại | detail-dialog | F-09-03 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-09-03 (M6) |

## Quyền cần seed

- Bộ sinh (chỉ ĐỌC): `EInvoice/Index · Detail · Export`; thao tác ghi đi qua hành động riêng bên dưới — KHÔNG seed `Edit` / `Delete` nếu chức năng không có (xem quy tắc `R-…`).
- Riêng (tệp luồng §3): `EInvoice/CancelIssued`, `EInvoice/CancelSigned`, `EInvoice/CreateDraft`, `EInvoice/DeleteDraft`, `EInvoice/Issue`, `EInvoice/Sign`.
- Đăng ký ở SSO (`permission_registry: sso`): script khuôn `sso-register-functions.sql`, `@AppCode = hms` — dev tự chạy. Tên quyền theo `Controller/Action`; mã hành động SRS chỉ là cột truy vết (A-09).

## Cần kiểm

- `/spec-lint`: R33–R35 (5 entity, không vượt 5), R74 (tên controller `EInvoice` duy nhất toàn repo — đã kiểm với 60 controller lõi), R66 (`screens-check`), R79/R78 (script SQL).
- Khớp `../../_architecture/features/`: chạy `node scripts/features/check-features.mjs --app PMS` (0 lỗi) và `check-flow-keys` (0 lỗi) sau khi sinh; lệch ⇒ sửa tệp chức năng / `sql-table` TRƯỚC, mã sau.
- `/review` + `/fe-review` (hoãn `/test` — S11).

## Chạy tay sau khi sinh

- Seed quyền SSO (mục "Quyền cần seed"); dev chạy script, không chạy trên CSDL thật khi chưa duyệt.
- Kiểm: người dùng khách sạn A KHÔNG đọc / sửa được bản ghi khách sạn B (A-10 — test M15 số 4 của SRS).
- Cập nhật `MODULES.md` mục 2 (cột TT), 8, 10 bằng `/plan-modules --app PMS --cap-nhat`.

## Còn mở

- Không có mã mở ở tệp chức năng.
- Điểm mở SRS (`OQ-…`) và bảng "Điểm cần dev quyết" của mục Giao diện: dev đã chốt theo mặc định (đợt 1: A-67; đợt 2–5: A-81, 2026-11-21) — ghi ở mục `## Còn mở` của từng tệp chức năng.
