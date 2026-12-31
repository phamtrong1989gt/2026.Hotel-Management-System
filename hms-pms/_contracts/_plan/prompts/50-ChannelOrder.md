---
module: ChannelOrder
module_no: 16
plan_no: 50
controller: ChannelOrder
route: api/main/ChannelOrder
loai: nghiep-vu
luong: chot
trang_thai: da-sinh   # đã sinh BE + FE 2026-12-30 (D-79 ở MODULES.md, A-255)
phu_thuoc: [49, 28]
features: [F-16-06, F-16-07]
tables:
  - sql-table/ChannelOrder.sql | chu-dinh-nghia
  - sql-table/ChannelOrderEvent.sql | chu-dinh-nghia
  - sql-table/BookingStatus.sql | chi-doc
  - sql-table/ChannelConnection.sql | chi-doc
  - sql-table/ChannelConnectionState.sql | doc-ghi
  - sql-table/ChannelRoomMap.sql | chi-doc
  - sql-table/ChannelSyncLog.sql | doc-ghi
  - sql-table/CommandRequest.sql | doc-ghi
  - sql-table/Hotel.sql | chi-doc
  - sql-table/Partner.sql | chi-doc
  - sql-table/Payment.sql | chi-doc
  - sql-table/Reservation.sql | doc-ghi
  - sql-table/ReservationRoom.sql | doc-ghi
  - sql-table/ReservationRoomPrice.sql | doc-ghi
  - sql-table/RoomType.sql | chi-doc
  - sql-table/TimeSystem.sql | chi-doc
---

# 50 — ChannelOrder

> Prompt module v2 viết ngày 2026-12-30 theo A-255 (dev chốt giao diện và phạm vi bản đầu của Hotel Link). Nguồn sự thật: `../MODULES.md` §9.50 và các tệp chức năng.

## Mục tiêu

Hộp thư đơn từ Hotel Link: kéo mỗi phút, webhook xin kéo ngay, tự áp vào đặt phòng (tạo, sửa, huỷ), màn danh sách và hộp chi tiết để xử lý đơn vướng.

Module #50/51 · lớp L13 · loại 🔁 · luồng ✅. Controller = tên spec = `ChannelOrder`.

## Điều kiện trước

- Hạ tầng: **H1** `HotelContext`, **H2** bảng nền tảng: đã có.
- Module phải ✔ trước (phụ thuộc cứng): #49, #28.
- Bảng của module khác: dùng nguyên entity / repository có sẵn, không sửa DDL.

## SQL

- sql-table/ChannelOrder.sql
- sql-table/ChannelOrderEvent.sql
- sql-table/BookingStatus.sql
- sql-table/ChannelConnection.sql
- sql-table/ChannelConnectionState.sql
- sql-table/ChannelRoomMap.sql
- sql-table/ChannelSyncLog.sql
- sql-table/CommandRequest.sql
- sql-table/Hotel.sql
- sql-table/Partner.sql
- sql-table/Payment.sql
- sql-table/Reservation.sql
- sql-table/ReservationRoom.sql
- sql-table/ReservationRoomPrice.sql
- sql-table/RoomType.sql
- sql-table/TimeSystem.sql

## Hint

(vào `/sql-interview`; dev đã chốt 2026-12-30, xem `modules/ChannelOrder/prep-prompt.md`)

- Spec `ChannelOrder`: entity gốc `ChannelOrder`, con `ChannelOrderEvent`. Danh sách chỉ đọc kèm bốn lệnh (Thử lại, Áp dù hết phòng, Đã xử lý tay, Bỏ qua) và Kéo ngay; KHÔNG Create / Edit / Delete / Export / Import.
- Cổng `IChannelReservationGateway` (CMD-08) là phần MỞ RỘNG của module Đặt phòng: tệp riêng `Application/ChannelReservationGateway*.cs`, gọi lại đúng đường tạo / sửa / huỷ sẵn có (R-06-02-35, R-06-04-32, R-06-08-30), không chép lại luật.
- Job `pms.channel.pull` theo khuôn `ChannelReconcileScheduler` (nhịp 1 phút, ngữ cảnh từng khách sạn, tài khoản chạy job dùng chung).
- Webhook: controller riêng `ChannelWebhook`, `[AllowAnonymous]` + `[EnableRateLimiting("webhook")]` như `MessagingWebhooksController` của lõi, trả 200 rỗng cho mọi trường hợp (R-16-06-2).
- Cài `IChannelOrderRequeue` của #49.
- Quy ước chung PMS (`../../_architecture/_session/conventions.md`): schema `dbo`, không khoá ngoại vật lý, AUD4 (A-59, A-60), `HotelScopedRepository` (H1), nhật ký `adm.Log` một dòng mỗi trường (A-67).
- Không bí mật nào vào mã, tài liệu, nhật ký, test. Không gọi Hotel Link thật; thử bằng máy chủ giả lập `scripts/hotellink-sim`.

## Chức năng

| Mã | Chức năng | Trạng thái |
|---|---|---|
| F-16-06 | Nhận đơn từ Hotel Link | chot |
| F-16-07 | Áp đơn kênh vào đặt phòng và danh sách đơn | chot |

## Màn hình

| # | Màn | Loại | Khung FE | Chức năng | Bản mẫu | Đề xuất UI/UX |
|---|---|---|---|---|---|---|
| M1 | Đơn từ Hotel Link | danh sách | list | F-16-06, F-16-07 | có | [dev duyệt 2026-12-30] mục Giao diện của chức năng + `modules/ChannelConfig/ui-design.md` |
| M2 | Chi tiết đơn | hộp thoại | detail-dialog | F-16-07 | có | [dev duyệt 2026-12-30] mục Giao diện của chức năng + `modules/ChannelConfig/ui-design.md` |
| M3 | Hộp nhập lý do | hộp thoại | form-dialog | F-16-07 | không | [dev duyệt 2026-12-30] mục Giao diện của chức năng + `modules/ChannelConfig/ui-design.md` |

## Quyền cần seed

- `ChannelOrder/Index · Detail · Pull · Handle · Overbook`. KHÔNG `Create`, `Edit`, `Delete`, `Export`, `Import`.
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
