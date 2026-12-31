---
module: ChannelConfig
modulePrefix: App
dataContext: B
version: 1
bmad_artifact: PRD
format_version: 1
generated: 2026-12-30
generator: /spec-prep (pt-dev, gen-module #49)
status: draft
---

# PRD — ChannelConfig (Cấu hình Hotel Link) — MOD-16 · F-16-01, F-16-02

> Đầu vào: `prep-prompt.md` (dev chốt C1–C9, A-255) · `_architecture/features/F-16-01-*.md` (R-16-01-*), `F-16-02-*.md` (R-16-02-*) — KHÔNG chép luật, trích mã · `conventions.md` H1 · DDL `sql-table/ChannelConnection.sql`, `ChannelConnectionState.sql`, `ChannelRoomMap.sql`, `ChannelSyncLog.sql`, `ChannelChange.sql`, `Hotel.sql`.
> MỘT controller `ChannelConfig` (route `api/main/ChannelConfig`): Index · Edit. Một trang một bản ghi mỗi khách sạn: KHÔNG danh sách, xoá, hàng loạt, Excel.

## 1. Mục đích
Nhân viên có quyền cấu hình kết nối Hotel Link của khách sạn đang mở: công tắc «Sử dụng Hotel Link», mã khách sạn và khoá, chế độ Chạy thử / Chạy thật, ghép loại phòng, giá trị mặc định cho đơn từ kênh, lịch đẩy tồn và kéo đơn.
Module cũng để lại bộ dùng chung cho #50 (nhận đơn) và #51 (đẩy tồn): `IHotelLinkClient` (đủ sáu lệnh), `IChannelSyncLogWriter`, `IChannelConnectionStateStore`, cổng `IChannelOrderRequeue` (bản rỗng).

## 2. Schema
`ChannelConnection` (một hàng mỗi khách sạn; khoá xác thực mã hoá) · `ChannelConnectionState` (một hàng mỗi khách sạn) · `ChannelRoomMap` · `ChannelSyncLog` · ghi thêm vào `ChannelChange` (hàng đợi đẩy, đã có) và `Hotel.ChannelSyncEnabled` (qua cổng của module Khách sạn). Script tạo bảng do điều phối viết.

## 3. Endpoint (8)
| Action | Quyền | Luật |
|---|---|---|
| `GET Get` | Index | R-16-01-3, 4, 13; R-16-02-3 |
| `POST SetActive` | Edit | R-16-01-1…3 |
| `POST SaveConnection` | Edit | R-16-01-4…9, 14 |
| `POST SaveRoomMap` | Edit | R-16-02-1…7, 11 |
| `POST SaveDefaults` | Edit | R-16-02-7, 8 |
| `POST SaveSchedule` | Edit | R-16-01-12, 14 |
| `POST TestConnection` | Edit | R-16-01-10, 11, 20 |
| `POST FetchRoomTypes` | Edit | R-16-02-10 |

## 4. Cấu hình máy chủ
`Pms:HotelLink` = `BaseUrl`, `UserName`, `Password`, `PublicBaseUrl`, `CallGapSeconds` (bí mật chỉ ở `.env`). «Đã nối được với kênh» = đủ ba giá trị đầu (R-16-01-3).

## 5. Tham chiếu chặn xoá (R-16-02-9)
Loại phòng đang ghép, nguồn đặt phòng / đối tác / hình thức thanh toán đang là mặc định: đếm vào phần chặn xoá sẵn có của bốn module đó.

## 6. Điểm AI suy thêm [AI-PROPOSED]
- (Điều phối quyết) Ở Kiểm tra kết nối và Lấy loại phòng, Hotel Link trả `result = false` cũng đánh dấu kết nối hỏng (`LastAuthOk` = false), ngoài HTTP 401 / 403; dạng báo sai khoá thật chưa biết (drift #1).
- Hàng đợi FULL / MAP chỉ ghi khi khách sạn đang bật công tắc (chú thích DDL `ChannelChange`).
- Đổi mã khách sạn trên Hotel Link thì bỏ danh sách loại phòng đã lấy.
- Nhập lại khoá (ô khoá không trống) coi là đổi khoá.
- Giãn cách 3 giây tính từ lúc lần gọi trước kết thúc.
- Cảnh báo «Ngừng sử dụng hàng loạt» của nguồn đặt phòng / hình thức thanh toán đếm cả cấu hình kênh; phần «đang mở» chỉ đếm đơn.
- Bốn thẻ dùng chung một mốc khoá lạc quan (khuôn A-142).
