---
module: PaymentMethod
module_no: 1
plan_no: 6
controller: PaymentMethod
route: api/main/PaymentMethod
loai: danh-muc
luong: chot
trang_thai: da-sinh
phu_thuoc: []
features: [F-01-07]
tables:
  - sql-table/Payment.sql | chu-dinh-nghia
  - sql-table/Reservation.sql | chi-doc
---

# 06 — PaymentMethod

> Prompt module v2 sinh ngày 2026-11-21 bởi `/plan-modules --cap-nhat` từ `../MODULES.md` §9.6 (nguồn sự thật — prompt này chỉ trỏ tới). **AI không tự chạy**: dev review rồi gõ `/gen-module 06`.

## Mục tiêu

Quản lý danh mục hình thức thanh toán (Tiền mặt, Chuyển khoản, Thẻ…) chọn khi tạo đơn đặt phòng; chỉ là nhãn tham khảo, không phải dịch vụ thanh toán.

Module #6/48 · lớp L1 · loại 📚 · luồng ✅ (mọi chức năng đã chốt). Controller = tên spec = `PaymentMethod` — **chạy `/gen-module` với tên spec PaymentMethod**, entity gốc `Payment` (D-02).

## Điều kiện trước

- Hạ tầng: **H2** (bảng nền tảng + `SeedLedger`) đã có trong CSDL (danh mục dùng chung — KHÔNG có `HotelId`, A-10).
- Module phải ✔ trước (phụ thuộc cứng): không.
- Bảng của module khác chức năng này dùng (`Reservation`): **có thì dùng nguyên, chưa có thì tạo phần thiếu** (model + repository — rules.md B1–B2); không sở hữu, không sửa DDL.

## SQL

- sql-table/Payment.sql
- sql-table/Reservation.sql

## Hint

(vào `/sql-interview`; **không dán DDL** — đọc các tệp ở mục SQL)

- Spec `PaymentMethod`: MỘT entity `Payment` (8 cột).
- Quy ước chung PMS (`../../_architecture/_session/conventions.md`): schema `dbo`, `Id int IDENTITY`, `Status bit`, KHÔNG khoá ngoại vật lý, 4 cột kiểm toán AUD4 (`CreatedUser int NOT NULL`, ghi `0` = Hệ thống cho dữ liệu nạp), collation `Vietnamese_100_CI_AS` ◐ (A-59, A-60).
- Màn danh sách CÓ: Xuất Excel, Nhập Excel, ô chọn dòng (`colSelect`) + menu "Hành động (N)" (Xuất đã chọn · Đặt Sử dụng · Đặt Ngừng sử dụng · Xoá hàng loạt) — R-01-07-19…23 (dev chốt 2026-11-21 ở gen-module 03, áp "như #3").
- Quy tắc nghiệp vụ: các dòng `R-…` của `F-01-07-hinh-thuc-thanh-toan` (`../../_architecture/features/`) — nguồn chuẩn; mã lỗi và nhật ký theo từng dòng.
- Nhật ký đổi giá trị: `adm.Log` một dòng mỗi trường (A-67). Danh mục dùng chung nên không lọc theo khách sạn.

## Chức năng

| Mã | Chức năng | Trạng thái |
|---|---|---|
| F-01-07 | Hình thức thanh toán | chot |

## Màn hình

| # | Màn | Loại | Khung FE | Chức năng | Đề xuất UI/UX |
|---|---|---|---|---|---|
| M1 | Danh sách hình thức thanh toán | danh sách | list | F-01-07 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-01-07 (M1) |
| M2 | Hộp thoại thêm / sửa (dialog-md) | hộp thoại | form-dialog | F-01-07 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-01-07 (M2) |
| M5 | Nhập Excel | hộp thoại nhập (lõi) | import-dialog | F-01-07 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-01-07 (M5) |
| M6 | Xác nhận đặt Ngừng sử dụng hàng loạt | xác nhận | confirm | F-01-07 | [dev duyệt 2026-11-21] chi tiết ở mục Giao diện của F-01-07 (M6) |

## Quyền cần seed

- Bộ sinh: `PaymentMethod/Index · Detail · Edit · Delete · Export` — nhập Excel dùng quyền `Edit`; hành động hàng loạt theo quyền hành động đơn (Xoá = `Delete`, Đặt Sử dụng / Ngừng sử dụng = `Edit`, Xuất đã chọn = `Export`). Dev chốt 2026-11-21 CÓ xuất / nhập / hàng loạt, đảo UI-01-07-2 cũ.
- Đăng ký ở SSO (`permission_registry: sso`): script khuôn `sso-register-functions.sql`, `@AppCode = hms` — dev tự chạy. Tên quyền theo `Controller/Action`; mã hành động SRS chỉ là cột truy vết (A-09).

## Cần kiểm

- `/spec-lint`: R33–R35 (1 entity, không vượt 5), R74 (tên controller `PaymentMethod` duy nhất toàn repo — đã kiểm với 60 controller lõi), R66 (`screens-check`), R79/R78 (script SQL).
- Khớp `../../_architecture/features/`: chạy `node scripts/features/check-features.mjs --app PMS` (0 lỗi) và `check-flow-keys` (0 lỗi) sau khi sinh; lệch ⇒ sửa tệp chức năng / `sql-table` TRƯỚC, mã sau.
- `/review` + `/fe-review` (hoãn `/test` — S11). Danh mục: ô chọn nạp qua `categoryData` (cache của lõi).

## Chạy tay sau khi sinh

- Seed quyền SSO (mục "Quyền cần seed"); dev chạy script, không chạy trên CSDL thật khi chưa duyệt.
- Xoá: chặn khi còn bảng khác tham chiếu (DC-12) — danh sách tham chiếu logic chưa chốt nơi giữ (QP-5 ở `MODULES.md`), tạm theo từng quy tắc `R-…` của chức năng.
- Cập nhật `MODULES.md` mục 2 (cột TT), 8, 10 bằng `/plan-modules --app PMS --cap-nhat`.

## Còn mở

- Không có mã mở ở tệp chức năng.
- Điểm cần dev quyết ở giao diện: bảng "Điểm cần dev quyết" của mục Giao diện (đợt 1 đã duyệt theo mặc định ở A-67; đợt khác chờ Q-60…Q-73).
