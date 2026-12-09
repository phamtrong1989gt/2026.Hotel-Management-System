---
module: PartnerReceipt
module_no: 8
plan_no: 32
controller: PartnerReceipt
route: api/main/PartnerReceipt
loai: nghiep-vu
luong: chot
trang_thai: da-sinh   # đã sinh BE + FE đủ chức năng 2026-12-01 (D-58 ở MODULES.md, A-115)
phu_thuoc: [19, 15, 31]
features: [F-08-11]
tables:
  - sql-table/PartnerReceipt.sql | chu-dinh-nghia
  - sql-table/PartnerReceiptAllocation.sql | chu-dinh-nghia
  - sql-table/CommandRequest.sql | doc-ghi
  - sql-table/Hotel.sql | chi-doc
  - sql-table/Partner.sql | chi-doc
  - sql-table/Reservation.sql | chi-doc
  - sql-table/Service.sql | chi-doc
  - sql-table/ServiceType.sql | chi-doc
  - sql-table/TimeSystem.sql | chi-doc
  - sql-table/Transaction.sql | chi-doc
---

# 32 — PartnerReceipt

> Prompt module v2 sinh ngày 2026-11-21 bởi `/plan-modules --cap-nhat` từ `../MODULES.md` §9.32 (nguồn sự thật — prompt này chỉ trỏ tới). **AI không tự chạy**: dev review rồi gõ `/gen-module 32`.

## Mục tiêu

Cho kế toán thu tiền công nợ của đối tác (các giao dịch Receivable ghi ở F-08-03 hoặc F-08-08) bằng phiếu thu KHÔNG gắn đơn, phân bổ vào các giao dịch Receivable cũ nhất; theo dõi công nợ còn lại và tuổi nợ của từng đối tác;…

Module #32/48 · lớp L6 · loại 🔁 · luồng ✅ (mọi chức năng đã chốt). Controller = tên spec = `PartnerReceipt`.

## Điều kiện trước

- Hạ tầng: **H2** (bảng nền tảng + `SeedLedger`) đã có trong CSDL; **H1** `HotelContext` (lọc `HotelId`, A-10) đã dựng.
- Module phải ✔ trước (phụ thuộc cứng): #19 Partner (prompt `19-Partner.md`) · #15 Service (prompt `15-Service.md`) · #31 Folio (prompt `31-Folio.md`)
- Bảng của module khác chức năng này dùng (`CommandRequest`, `Hotel`, `Partner`, `Reservation`, `Service`, `ServiceType`, `TimeSystem`, `Transaction`): **có thì dùng nguyên, chưa có thì tạo phần thiếu** (model + repository — rules.md B1–B2); không sở hữu, không sửa DDL.

## SQL

- sql-table/PartnerReceipt.sql
- sql-table/PartnerReceiptAllocation.sql
- sql-table/CommandRequest.sql
- sql-table/Hotel.sql
- sql-table/Partner.sql
- sql-table/Reservation.sql
- sql-table/Service.sql
- sql-table/ServiceType.sql
- sql-table/TimeSystem.sql
- sql-table/Transaction.sql

## Hint

(vào `/sql-interview`; **không dán DDL** — đọc các tệp ở mục SQL)

- Spec `PartnerReceipt`: root `PartnerReceipt` + `PartnerReceiptAllocation` (bảng con / liên kết); `PartnerReceipt` 12 cột · `PartnerReceiptAllocation` 7 cột.
- Quy ước chung PMS (`../../_architecture/_session/conventions.md`): schema `dbo`, `Id int IDENTITY`, `Status bit`, KHÔNG khoá ngoại vật lý, 4 cột kiểm toán AUD4 (`CreatedUser int NOT NULL`, ghi `0` = Hệ thống cho dữ liệu nạp), collation `Vietnamese_100_CI_AS` ◐ (A-59, A-60).
- Quy tắc nghiệp vụ: các dòng `R-…` của `F-08-11-thu-cong-no-doi-tac` (`../../_architecture/features/`) — nguồn chuẩn; mã lỗi và nhật ký theo từng dòng.
- Nhật ký đổi giá trị: `adm.Log` một dòng mỗi trường (A-67). Mọi truy vấn lọc theo `HotelId` (H1).

## Chức năng

| Mã | Chức năng | Trạng thái |
|---|---|---|
| F-08-11 | Thu công nợ đối tác | chot |

## Màn hình

| # | Màn | Loại | Khung FE | Chức năng | Đề xuất UI/UX |
|---|---|---|---|---|---|
| M1 | Danh sách công nợ đối tác | danh sách | list | F-08-11 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-08-11 (M1) |
| M2 | Hộp công nợ của đối tác | hộp thoại | detail-dialog | F-08-11 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-08-11 (M2) |
| M3 | Hộp Phiếu thu công nợ | hộp thoại | form-dialog | F-08-11 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-08-11 (M3) |

## Quyền cần seed

- Bộ sinh (chỉ ĐỌC): `PartnerReceipt/Index · Detail · Export`; thao tác ghi đi qua hành động riêng bên dưới — KHÔNG seed `Edit` / `Delete` nếu chức năng không có (xem quy tắc `R-…`).
- Riêng (tệp luồng §3): `PartnerReceipt/Create`, `PartnerReceipt/Reverse`.
- Đăng ký ở SSO (`permission_registry: sso`): script khuôn `sso-register-functions.sql`, `@AppCode = hms` — dev tự chạy. Tên quyền theo `Controller/Action`; mã hành động SRS chỉ là cột truy vết (A-09).

## Cần kiểm

- `/spec-lint`: R33–R35 (2 entity, không vượt 5), R74 (tên controller `PartnerReceipt` duy nhất toàn repo — đã kiểm với 60 controller lõi), R66 (`screens-check`), R79/R78 (script SQL).
- Khớp `../../_architecture/features/`: chạy `node scripts/features/check-features.mjs --app PMS` (0 lỗi) và `check-flow-keys` (0 lỗi) sau khi sinh; lệch ⇒ sửa tệp chức năng / `sql-table` TRƯỚC, mã sau.
- `/review` + `/fe-review` (hoãn `/test` — S11).

## Chạy tay sau khi sinh

- Seed quyền SSO (mục "Quyền cần seed"); dev chạy script, không chạy trên CSDL thật khi chưa duyệt.
- Kiểm: người dùng khách sạn A KHÔNG đọc / sửa được bản ghi khách sạn B (A-10 — test M15 số 4 của SRS).
- Cập nhật `MODULES.md` mục 2 (cột TT), 8, 10 bằng `/plan-modules --app PMS --cap-nhat`.

## Còn mở

- Không có mã mở ở tệp chức năng.
- Điểm mở SRS (`OQ-…`) và bảng "Điểm cần dev quyết" của mục Giao diện: dev đã chốt theo mặc định (đợt 1: A-67; đợt 2–5: A-81, 2026-11-21) — ghi ở mục `## Còn mở` của từng tệp chức năng.
