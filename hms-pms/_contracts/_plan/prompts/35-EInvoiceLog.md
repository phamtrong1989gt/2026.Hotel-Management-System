---
module: EInvoiceLog
module_no: 9
plan_no: 35
controller: EInvoiceLog
route: api/main/EInvoiceLog
loai: van-hanh
luong: chot
trang_thai: da-sinh   # A-103 (2026-11-29) tạm dừng → dev mở lại 2026-12-03 («Mở lại hoá đơn điện tử») → sinh xong 2026-12-03 (D-71)
phu_thuoc: [34]
features: [F-09-06]
tables:
  - sql-table/EInvoiceProviderRef.sql | chu-dinh-nghia
  - sql-table/EInvoiceProviderLog.sql | chu-dinh-nghia
  - sql-table/EInvoice.sql | chi-doc
  - sql-table/EInvoiceItem.sql | chi-doc
  - sql-table/EInvoiceItemSource.sql | chi-doc
  - sql-table/EInvoiceProviderConfig.sql | chi-doc
  - sql-table/EInvoiceProviderConfigValue.sql | chi-doc
  - sql-table/EInvoiceReservation.sql | chi-doc
  - sql-table/EInvoiceSetting.sql | chi-doc
  - sql-table/EInvoiceTaxSummary.sql | chi-doc
  - sql-table/Hotel.sql | chi-doc
  - sql-table/Reservation.sql | chi-doc
  - sql-table/ReservationRoom.sql | chi-doc
  - sql-table/TimeSystem.sql | chi-doc
  - sql-table/Transaction.sql | chi-doc
---

# 35 — EInvoiceLog

> Prompt module v2 sinh ngày 2026-11-21 bởi `/plan-modules --cap-nhat` từ `../MODULES.md` §9.35 (nguồn sự thật — prompt này chỉ trỏ tới). **AI không tự chạy**: dev review rồi gõ `/gen-module 35`.

## Mục tiêu

Chức năng CHỈ ĐỌC của module hoá đơn điện tử: tra cứu mọi hoá đơn của khách sạn theo trạng thái và người mua, xem chi tiết và chuỗi quan hệ, xem nhật ký các lần gọi nhà cung cấp và nội dung gửi nhận, xem bill nào đang bị hoá…

Module #35/48 · lớp L7 · loại ⚙ · luồng ✅ (mọi chức năng đã chốt). Controller = tên spec = `EInvoiceLog` (entity gốc `EInvoiceProviderRef`).

## Điều kiện trước

- Hạ tầng: **H2** (bảng nền tảng + `SeedLedger`) đã có trong CSDL; **H1** `HotelContext` (lọc `HotelId`, A-10) đã dựng; **H3** cổng sự kiện `IEventPublisher` (chức năng nhắc EV).
- Module phải ✔ trước (phụ thuộc cứng): #34 EInvoice (prompt `34-EInvoice.md`)
- Bảng của module khác chức năng này dùng (`EInvoice`, `EInvoiceItem`, `EInvoiceItemSource`, `EInvoiceProviderConfig`, `EInvoiceProviderConfigValue`, `EInvoiceReservation`, `EInvoiceSetting`, `EInvoiceTaxSummary`, `Hotel`, `Reservation`, `ReservationRoom`, `TimeSystem`, `Transaction`): **có thì dùng nguyên, chưa có thì tạo phần thiếu** (model + repository — rules.md B1–B2); không sở hữu, không sửa DDL.

## SQL

- sql-table/EInvoiceProviderRef.sql
- sql-table/EInvoiceProviderLog.sql
- sql-table/EInvoice.sql
- sql-table/EInvoiceItem.sql
- sql-table/EInvoiceItemSource.sql
- sql-table/EInvoiceProviderConfig.sql
- sql-table/EInvoiceProviderConfigValue.sql
- sql-table/EInvoiceReservation.sql
- sql-table/EInvoiceSetting.sql
- sql-table/EInvoiceTaxSummary.sql
- sql-table/Hotel.sql
- sql-table/Reservation.sql
- sql-table/ReservationRoom.sql
- sql-table/TimeSystem.sql
- sql-table/Transaction.sql

## Hint

(vào `/sql-interview`; **không dán DDL** — đọc các tệp ở mục SQL)

- Spec `EInvoiceLog`: root `EInvoiceProviderRef` + `EInvoiceProviderLog` (bảng con / liên kết); `EInvoiceProviderRef` 7 cột · `EInvoiceProviderLog` 11 cột.
- Quy ước chung PMS (`../../_architecture/_session/conventions.md`): schema `dbo`, `Id int IDENTITY`, `Status bit`, KHÔNG khoá ngoại vật lý, 4 cột kiểm toán AUD4 (`CreatedUser int NOT NULL`, ghi `0` = Hệ thống cho dữ liệu nạp), collation `Vietnamese_100_CI_AS` ◐ (A-59, A-60).
- Quy tắc nghiệp vụ: các dòng `R-…` của `F-09-06-tra-cuu-hoa-don-va-nhat-ky-nha-cung-cap` (`../../_architecture/features/`) — nguồn chuẩn; mã lỗi và nhật ký theo từng dòng.
- Nhật ký đổi giá trị: `adm.Log` một dòng mỗi trường (A-67). Mọi truy vấn lọc theo `HotelId` (H1).

## Chức năng

| Mã | Chức năng | Trạng thái |
|---|---|---|
| F-09-06 | Tra cứu hoá đơn và nhật ký nhà cung cấp | chot |

## Màn hình

| # | Màn | Loại | Khung FE | Chức năng | Đề xuất UI/UX |
|---|---|---|---|---|---|
| M1 | Tab Hoá đơn (list) | — | — | F-09-06 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-09-06 (M1) |
| M2 | Hộp chi tiết hoá đơn (detail-dialog, dialog-fullscreen, chỉ đọc, KHÔNG footer) | hộp thoại | detail-dialog | F-09-06 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-09-06 (M2) |
| M3 | Tab Nhật ký nhà cung cấp (list, chỉ đọc) | — | — | F-09-06 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-09-06 (M3) |
| M4 | Hộp nội dung gửi và nhận (detail-dialog, dialog-xl, chỉ đọc, footer Đóng) | hộp thoại | detail-dialog | F-09-06 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-09-06 (M4) |
| M5 | Tab Bill đã lập hoá đơn (list, chỉ đọc) | — | — | F-09-06 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-09-06 (M5) |
| M6 | Hộp lọc Kiểm Đóng ngày (hộp tự dựng, dialog-md, ba nút Đặt lại · Huỷ · Áp dụng theo khuôn của filter-popup; khung filter-popup chỉ lọc một từ khoá nên không dùng cho bốn ô này) | — | — | F-09-06 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-09-06 (M7) |

## Quyền cần seed

- Bộ sinh: `EInvoiceLog/Index · Detail · Edit · Delete · Export · Import` theo **bộ list chuẩn** (Xuất · Nhập · ô chọn dòng + hành động hàng loạt; `ux/kinds/list.md`, checklist phỏng vấn): CÓ mặc định. Tắt chỉ khi nguồn CẤM tường minh (SRS «không làm», riêng tư, chỉ đọc) hoặc dev nói rõ ở phỏng vấn — «SRS không đòi» / «điểm chung C3» trong tệp chức năng KHÔNG phải lý do (A-81); chức năng không cho sửa / xoá thì bỏ `Edit` / `Delete` (theo quy tắc `R-…`).
- Đăng ký ở SSO (`permission_registry: sso`): script khuôn `sso-register-functions.sql`, `@AppCode = hms` — dev tự chạy. Tên quyền theo `Controller/Action`; mã hành động SRS chỉ là cột truy vết (A-09).

## Cần kiểm

- `/spec-lint`: R33–R35 (2 entity, không vượt 5), R74 (tên controller `EInvoiceLog` duy nhất toàn repo — đã kiểm với 60 controller lõi), R66 (`screens-check`), R79/R78 (script SQL).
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
