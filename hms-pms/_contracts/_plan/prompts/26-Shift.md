---
module: Shift
module_no: 10
plan_no: 26
controller: Shift
route: api/main/Shift
loai: nghiep-vu
luong: chot
trang_thai: da-sinh   # đã sinh BE + FE đủ chức năng 2026-12-01 (D-46, D-60 ở MODULES.md, A-126)
phu_thuoc: [25, 24]
features: [F-10-01, F-10-02, F-10-03, F-10-04, F-10-05, F-10-06, F-10-07]
tables:
  - sql-table/Shift.sql | chu-dinh-nghia
  - sql-table/ShiftOpeningEdit.sql | chu-dinh-nghia
  - sql-table/ShiftCloseRequest.sql | chu-dinh-nghia
  - sql-table/ShiftSetting.sql | chu-dinh-nghia
  - sql-table/ShiftDayCut.sql | chu-dinh-nghia
  - sql-table/CommandRequest.sql | doc-ghi
  - sql-table/Hotel.sql | chi-doc
  - sql-table/ShiftCashMovement.sql | chi-doc
  - sql-table/ShiftDefinition.sql | chi-doc
  - sql-table/TimeSystem.sql | chi-doc
  - sql-table/Transaction.sql | chi-doc
---

# 26 — Shift

> Prompt module v2 sinh ngày 2026-11-21 bởi `/plan-modules --cap-nhat` từ `../MODULES.md` §9.26 (nguồn sự thật — prompt này chỉ trỏ tới). **AI không tự chạy**: dev review rồi gõ `/gen-module 26`.

## Mục tiêu

Cho thu ngân (hoặc lễ tân, luồng phẳng) mở ca làm việc với số tiền mặt đầu ca, để mọi giao dịch tiền mặt của người đó trong ca được gắn vào ca và đối soát lúc đóng ca.

Module #26/48 · lớp L4 · loại 🔁 · luồng ✅ (mọi chức năng đã chốt). Controller = tên spec = `Shift`.

## Điều kiện trước

- Hạ tầng: **H2** (bảng nền tảng + `SeedLedger`) đã có trong CSDL; **H1** `HotelContext` (lọc `HotelId`, A-10) đã dựng; **H3** cổng sự kiện `IEventPublisher` (chức năng nhắc EV); cần có: cổng ITransactionCashReader (Folio cài sau — D-05).
- Module phải ✔ trước (phụ thuộc cứng): #25 ShiftDefinition (prompt `25-ShiftDefinition.md`) · #24 NightAudit (prompt `24-NightAudit.md`)
- Bảng của module khác chức năng này dùng (`CommandRequest`, `Hotel`, `ShiftCashMovement`, `ShiftDefinition`, `TimeSystem`, `Transaction`): **có thì dùng nguyên, chưa có thì tạo phần thiếu** (model + repository — rules.md B1–B2); không sở hữu, không sửa DDL.

## SQL

- sql-table/Shift.sql
- sql-table/ShiftOpeningEdit.sql
- sql-table/ShiftCloseRequest.sql
- sql-table/ShiftSetting.sql
- sql-table/ShiftDayCut.sql
- sql-table/CommandRequest.sql
- sql-table/Hotel.sql
- sql-table/ShiftCashMovement.sql
- sql-table/ShiftDefinition.sql
- sql-table/TimeSystem.sql
- sql-table/Transaction.sql

## Hint

(vào `/sql-interview`; **không dán DDL** — đọc các tệp ở mục SQL)

- **ĐỢT 1 (A-104, 2026-11-29):** F-10-01…06; HOÃN F-10-07. Model + repository `ShiftOpeningEdit`, `ShiftCloseRequest`, `ShiftSetting`, `ShiftDayCut`, `ShiftCashMovement` đều tạo; `ShiftDayCut` và `ShiftCashMovement` không màn / logic. Số tiền mặt đọc `Transaction` qua `ITransactionCashReader`. KHÔNG Export / Import. Prompt giữ `chua-sinh` tới khi có đợt 2 (F-10-07).
- Spec `Shift`: root `Shift` + `ShiftOpeningEdit` + `ShiftCloseRequest` + `ShiftSetting` + `ShiftDayCut` (bảng con / liên kết); `Shift` 30 cột · `ShiftOpeningEdit` 8 cột · `ShiftCloseRequest` 15 cột · `ShiftSetting` 12 cột · `ShiftDayCut` 9 cột.
- Quy ước chung PMS (`../../_architecture/_session/conventions.md`): schema `dbo`, `Id int IDENTITY`, `Status bit`, KHÔNG khoá ngoại vật lý, 4 cột kiểm toán AUD4 (`CreatedUser int NOT NULL`, ghi `0` = Hệ thống cho dữ liệu nạp), collation `Vietnamese_100_CI_AS` ◐ (A-59, A-60).
- Quy tắc nghiệp vụ: các dòng `R-…` của 7 chức năng (`F-10-01-mo-ca`, `F-10-02-dong-ca`, `F-10-03-duyet-chenh-lech-ca`, `F-10-04-dong-ca-cuong-buc`, `F-10-05-danh-sach-ca-va-bao-cao-ban-giao-ca`, `F-10-06-nguong-chenh-lech-va-tham-so-kiem-soat`, `F-10-07-kiem-tra-ca-cho-cong-chan-moc-dong-ngay`) ở `../../_architecture/features/` — nguồn chuẩn; mã lỗi và nhật ký theo từng dòng.
- Nhật ký đổi giá trị: `adm.Log` một dòng mỗi trường (A-67). Mọi truy vấn lọc theo `HotelId` (H1).

## Chức năng

| Mã | Chức năng | Trạng thái |
|---|---|---|
| F-10-01 | Mở ca | chot |
| F-10-02 | Đóng ca | chot |
| F-10-03 | Duyệt chênh lệch ca | chot |
| F-10-04 | Đóng ca cưỡng bức | chot |
| F-10-05 | Danh sách ca và báo cáo bàn giao ca | chot |
| F-10-06 | Ngưỡng chênh lệch và tham số kiểm soát ca | chot |
| F-10-07 | Kiểm tra ca cho cổng chặn và mốc đóng ngày | chot |

## Màn hình

| # | Màn | Loại | Khung FE | Chức năng | Đề xuất UI/UX |
|---|---|---|---|---|---|
| M1 | Màn Mở ca | — | — | F-10-01 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-10-01 (M1) |
| M2 | Hộp Mở ca (dialog-md, form-dialog create-only) | — | — | F-10-01 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-10-01 (M2) |
| M3 | Hộp sửa tiền đầu ca (dialog-md, form-dialog edit-only) | hộp thoại | form-dialog | F-10-01 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-10-01 (M3) |
| M4 | Màn Đóng ca, trạng thái Đang mở | — | — | F-10-02 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-10-02 (M1) |
| M5 | các trạng thái khác | — | — | F-10-02 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-10-02 (M1) |
| M6 | Hộp xác nhận đóng ca (confirm, dialog-md) | hộp thoại | confirm | F-10-02 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-10-02 (M2) |
| M7 | Hộp rút yêu cầu (confirmWithNote, dialog-md) | — | — | F-10-02 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-10-02 (M3) |
| M8 | Danh sách yêu cầu đóng ca | danh sách | list | F-10-03 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-10-03 (M1) |
| M9 | Hộp duyệt (confirmWithNote, dialog-md) | — | — | F-10-03 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-10-03 (M2) |
| M10 | Hộp từ chối (confirmWithNote, dialog-md) | — | — | F-10-03 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-10-03 (M3) |
| M11 | Xem yêu cầu (detail-dialog, dialog-lg, chỉ đọc) | hộp thoại | detail-dialog | F-10-03 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-10-03 (M4) |
| M12 | Ca chưa đóng | danh sách | list | F-10-04 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-10-04 (M1) |
| M13 | Hộp đóng cưỡng bức (dialog-lg) | — | — | F-10-04 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-10-04 (M2) |
| M14 | Danh sách ca | danh sách | list | F-10-05 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-10-05 (M1) |
| M15 | Báo cáo bàn giao ca (dialog-fullscreen, chỉ đọc, KHÔNG footer) | hộp thoại | detail-dialog | F-10-05 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-10-05 (M2) |
| M16 | Hộp tham số kiểm soát ca (dialog-lg, 2 cột) | hộp thoại | form-dialog | F-10-06 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-10-06 (M1) |
| M17 | Hộp cảnh báo khách sạn ít người (confirm, dialog-md) | hộp thoại | confirm | F-10-06 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-10-06 (M2) |
| M18 | Danh sách mốc đóng ngày đã nhận | danh sách | list | F-10-07 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-10-07 (M1) |

## Quyền cần seed

- Bộ sinh (chỉ ĐỌC): `Shift/Index · Detail · Export`; thao tác ghi đi qua hành động riêng bên dưới — KHÔNG seed `Edit` / `Delete` nếu chức năng không có (xem quy tắc `R-…`).
- Riêng (tệp luồng §3): `Shift/Approve`, `Shift/Close`, `Shift/ForceClose`, `Shift/Open`, `Shift/Reject`, `Shift/WithdrawClose`.
- Đăng ký ở SSO (`permission_registry: sso`): script khuôn `sso-register-functions.sql`, `@AppCode = hms` — dev tự chạy. Tên quyền theo `Controller/Action`; mã hành động SRS chỉ là cột truy vết (A-09).

## Cần kiểm

- `/spec-lint`: R33–R35 (5 entity, không vượt 5), R74 (tên controller `Shift` duy nhất toàn repo — đã kiểm với 60 controller lõi), R66 (`screens-check`), R79/R78 (script SQL).
- Khớp `../../_architecture/features/`: chạy `node scripts/features/check-features.mjs --app PMS` (0 lỗi) và `check-flow-keys` (0 lỗi) sau khi sinh; lệch ⇒ sửa tệp chức năng / `sql-table` TRƯỚC, mã sau.
- `/review` + `/fe-review` (hoãn `/test` — S11).

## Chạy tay sau khi sinh

- Seed quyền SSO (mục "Quyền cần seed"); dev chạy script, không chạy trên CSDL thật khi chưa duyệt.
- Kiểm: người dùng khách sạn A KHÔNG đọc / sửa được bản ghi khách sạn B (A-10 — test M15 số 4 của SRS).
- Cập nhật `MODULES.md` mục 2 (cột TT), 8, 10 bằng `/plan-modules --app PMS --cap-nhat`.

## Còn mở

- Không có mã mở ở tệp chức năng.
- Điểm mở SRS (`OQ-…`) và bảng "Điểm cần dev quyết" của mục Giao diện: dev đã chốt theo mặc định (đợt 1: A-67; đợt 2–5: A-81, 2026-11-21) — ghi ở mục `## Còn mở` của từng tệp chức năng.
- **F-10-07 (A-126, 2026-12-01):** bên nhận EV-10 / EV-11 + ShiftDayCut + kiểm cổng đóng / mở lại ngày.
