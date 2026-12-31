---
module: ChannelConfig
module_no: 16
plan_no: 49
controller: ChannelConfig
route: api/main/ChannelConfig
loai: danh-muc
luong: chot
trang_thai: da-sinh   # đã sinh BE + FE 2026-12-30 (D-79 ở MODULES.md, A-255)
phu_thuoc: [7, 10, 3, 19, 6]
features: [F-16-01, F-16-02]
tables:
  - sql-table/ChannelConnection.sql | chu-dinh-nghia
  - sql-table/ChannelConnectionState.sql | chu-dinh-nghia
  - sql-table/ChannelRoomMap.sql | chu-dinh-nghia
  - sql-table/ChannelSyncLog.sql | chu-dinh-nghia
  - sql-table/BookingStatus.sql | chi-doc
  - sql-table/ChannelChange.sql | doc-ghi
  - sql-table/Hotel.sql | doc-ghi
  - sql-table/Partner.sql | chi-doc
  - sql-table/Payment.sql | chi-doc
  - sql-table/Room.sql | chi-doc
  - sql-table/RoomType.sql | chi-doc
  - sql-table/TimeSystem.sql | chi-doc
---

# 49 — ChannelConfig

> Prompt module v2 viết ngày 2026-12-30 theo A-255 (dev chốt giao diện và phạm vi bản đầu của Hotel Link). Nguồn sự thật: `../MODULES.md` §9.49 và các tệp chức năng.

## Mục tiêu

Trang cấu hình Hotel Link của một khách sạn (công tắc, kết nối, ghép loại phòng, mặc định cho đơn, lịch chạy) và BỘ GỌI Hotel Link dùng chung cho #50, #51.

Module #49/51 · lớp L13 · loại 🗂 · luồng ✅. Controller = tên spec = `ChannelConfig`.

## Điều kiện trước

- Hạ tầng: **H1** `HotelContext`, **H2** bảng nền tảng: đã có.
- Module phải ✔ trước (phụ thuộc cứng): #7, #10, #3, #19, #6.
- Bảng của module khác: dùng nguyên entity / repository có sẵn, không sửa DDL.

## SQL

- sql-table/ChannelConnection.sql
- sql-table/ChannelConnectionState.sql
- sql-table/ChannelRoomMap.sql
- sql-table/ChannelSyncLog.sql
- sql-table/BookingStatus.sql
- sql-table/ChannelChange.sql
- sql-table/Hotel.sql
- sql-table/Partner.sql
- sql-table/Payment.sql
- sql-table/Room.sql
- sql-table/RoomType.sql
- sql-table/TimeSystem.sql

## Hint

(vào `/sql-interview`; dev đã chốt 2026-12-30, xem `modules/ChannelConfig/prep-prompt.md`)

- Spec `ChannelConfig`: entity gốc `ChannelConnection` (mỗi khách sạn tối đa một dòng, `IHotelScoped`); ba entity con: `ChannelConnectionState`, `ChannelRoomMap`, `ChannelSyncLog`. Mẫu trang một bản ghi: `NotificationSetting` (#44).
- Bộ gọi Hotel Link: `IHotelLinkClient` + `HotelLinkClient` (R-16-01-15 … 19), khoá mã hoá cột như `EInvoiceProviderConfig.ApiSecretEnc`. Cấu hình `Pms:HotelLink` (`BaseUrl`, `UserName`, `Password`, `PublicBaseUrl`, `CallGapSeconds`), giá trị thật ở `.env`.
- Công tắc = `Hotel.ChannelSyncEnabled`, ghi qua cổng module Khách sạn công bố; `ChannelConnectionOptions.Available` tính từ cấu hình `Pms:HotelLink` (R-16-01-3), sửa test `DangKyThatCuaModule_ChuaNoiDuocKenh` cho khớp.
- Khai `IChannelOrderRequeue` (bản rỗng) cho #50 cài (R-16-02-7).
- Quy ước chung PMS (`../../_architecture/_session/conventions.md`): schema `dbo`, không khoá ngoại vật lý, AUD4 (A-59, A-60), `HotelScopedRepository` (H1), nhật ký `adm.Log` một dòng mỗi trường (A-67).
- Không bí mật nào vào mã, tài liệu, nhật ký, test. Không gọi Hotel Link thật; thử bằng máy chủ giả lập `scripts/hotellink-sim`.

## Chức năng

| Mã | Chức năng | Trạng thái |
|---|---|---|
| F-16-01 | Cấu hình kết nối Hotel Link | chot |
| F-16-02 | Ghép loại phòng và mặc định cho đơn kênh | chot |

## Màn hình

| # | Màn | Loại | Khung FE | Chức năng | Bản mẫu | Đề xuất UI/UX |
|---|---|---|---|---|---|---|
| M1 | Cấu hình Hotel Link | trang | settings-page | F-16-01, F-16-02 | có | [dev duyệt 2026-12-30] mục Giao diện của chức năng + `modules/ChannelConfig/ui-design.md` |

## Quyền cần seed

- `ChannelConfig/Index · Edit`. KHÔNG `Create`, `Delete`, `Detail`, `Export`, `Import` (trang một bản ghi).
- Đăng ký ở SSO bằng script `scripts/sql/*_sso-nnn_*.sql` (khuôn `sso-register-functions.sql`, `@AppCode = hms`).

## Cần kiểm

- `/spec-lint` (R33–R35, R66, R74, R79/R78); `check-features --app PMS` và `check-flow-keys` 0 lỗi.
- Người dùng khách sạn A không đọc / sửa được dữ liệu khách sạn B (A-10).
- Không có khoá, mật khẩu, mã thông báo, thông tin khách ở nhật ký.

## Chạy tay sau khi sinh

- Script bảng (CSDL PMS), script quyền (CSDL SSO).
- Khai `Pms__HotelLink__*` ở `.env` của máy chủ.

## Còn mở

- Mục `## Còn mở` của từng chức năng.
