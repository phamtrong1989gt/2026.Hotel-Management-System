---
module: ChannelSync
module_no: 16
plan_no: 51
controller: ChannelSync
route: api/main/ChannelSync
loai: nghiep-vu
luong: chot
trang_thai: da-sinh   # đã sinh BE + FE 2026-12-30 (D-79 ở MODULES.md, A-255)
phu_thuoc: [49, 50]
features: [F-16-04, F-16-05, F-16-08]
tables:
  - sql-table/ChannelChange.sql | chu-dinh-nghia
  - sql-table/ChannelConnection.sql | chi-doc
  - sql-table/ChannelConnectionState.sql | doc-ghi
  - sql-table/ChannelOrder.sql | chi-doc
  - sql-table/ChannelRoomMap.sql | chi-doc
  - sql-table/ChannelSyncLog.sql | doc-ghi
  - sql-table/Hotel.sql | chi-doc
  - sql-table/Reservation.sql | chi-doc
  - sql-table/ReservationRoom.sql | chi-doc
  - sql-table/Room.sql | chi-doc
  - sql-table/RoomBlock.sql | chi-doc
  - sql-table/RoomType.sql | chi-doc
  - sql-table/TimeSystem.sql | chi-doc
---

# 51 — ChannelSync

> Prompt module v2 viết ngày 2026-12-30 theo A-255 (dev chốt giao diện và phạm vi bản đầu của Hotel Link). Nguồn sự thật: `../MODULES.md` §9.51 và các tệp chức năng.

## Mục tiêu

Đẩy số phòng trống lên Hotel Link: job tự động theo hàng đợi, màn lịch để đối chiếu và đẩy tay, nhật ký gửi nhận.

Module #51/51 · lớp L13 · loại 🔁 · luồng ✅. Controller = tên spec = `ChannelSync`.

## Điều kiện trước

- Hạ tầng: **H1** `HotelContext`, **H2** bảng nền tảng: đã có.
- Module phải ✔ trước (phụ thuộc cứng): #49, #50.
- Bảng của module khác: dùng nguyên entity / repository có sẵn, không sửa DDL.

## SQL

- sql-table/ChannelChange.sql
- sql-table/ChannelConnection.sql
- sql-table/ChannelConnectionState.sql
- sql-table/ChannelOrder.sql
- sql-table/ChannelRoomMap.sql
- sql-table/ChannelSyncLog.sql
- sql-table/Hotel.sql
- sql-table/Reservation.sql
- sql-table/ReservationRoom.sql
- sql-table/Room.sql
- sql-table/RoomBlock.sql
- sql-table/RoomType.sql
- sql-table/TimeSystem.sql

## Hint

(vào `/sql-interview`; dev đã chốt 2026-12-30, xem `modules/ChannelSync/prep-prompt.md`)

- Spec `ChannelSync`: entity gốc `ChannelChange` (đã có entity, EF, repository: dùng nguyên, không sinh lại). Màn không phải danh sách CRUD: lưới loại phòng × ngày; hộp nhật ký là danh sách của `ChannelSyncLog` (chủ ở #49).
- MỘT hàm tính số cần đẩy dùng chung cho job, màn và đẩy tay (R-16-04-1, R-16-05-2), dựa trên `IReservationAvailability`.
- Job `pms.channel.push` theo khuôn `ChannelReconcileScheduler`; đối soát ba mức chuyển sang `PushDays` của khách sạn (R-16-04-10).
- Khối giao diện đã có: `features/main/channel-sync/parts/channel-sync-board`, `channel-sync-holds`: NỐI dữ liệu, không vẽ lại.
- Quy ước chung PMS (`../../_architecture/_session/conventions.md`): schema `dbo`, không khoá ngoại vật lý, AUD4 (A-59, A-60), `HotelScopedRepository` (H1), nhật ký `adm.Log` một dòng mỗi trường (A-67).
- Không bí mật nào vào mã, tài liệu, nhật ký, test. Không gọi Hotel Link thật; thử bằng máy chủ giả lập `scripts/hotellink-sim`.

## Chức năng

| Mã | Chức năng | Trạng thái |
|---|---|---|
| F-16-04 | Đẩy số phòng trống lên Hotel Link theo lịch | chot |
| F-16-05 | Đồng bộ phòng trống thủ công | chot |
| F-16-08 | Nhật ký Hotel Link | chot |

## Màn hình

| # | Màn | Loại | Khung FE | Chức năng | Bản mẫu | Đề xuất UI/UX |
|---|---|---|---|---|---|---|
| M1 | Đồng bộ phòng trống | trang | màn riêng (lưới) | F-16-04, F-16-05 | có | [dev duyệt 2026-12-30] mục Giao diện của chức năng + `modules/ChannelConfig/ui-design.md` |
| M2 | Nhật ký Hotel Link | hộp thoại | list trong hộp | F-16-08 | có | [dev duyệt 2026-12-30] mục Giao diện của chức năng + `modules/ChannelConfig/ui-design.md` |
| M3 | Dữ liệu gửi nhận | hộp thoại | detail-dialog | F-16-08 | có | [dev duyệt 2026-12-30] mục Giao diện của chức năng + `modules/ChannelConfig/ui-design.md` |

## Quyền cần seed

- `ChannelSync/Index · Detail · Push`. KHÔNG `Create`, `Edit`, `Delete`, `Export`, `Import`.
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
