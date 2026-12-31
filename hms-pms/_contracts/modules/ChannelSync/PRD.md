---
module: ChannelSync
modulePrefix: App
dataContext: B
version: 1
bmad_artifact: PRD
format_version: 1
generated: 2026-12-30
generator: /spec-prep (pt-dev, gen-module #51)
status: draft
---

# PRD — ChannelSync (Đồng bộ phòng trống) — MOD-16 · F-16-04, F-16-05, F-16-08

> Đầu vào: `prep-prompt.md` (dev chốt C1–C9, R1–R3, A-255) · `_architecture/features/F-16-04-*.md` (R-16-04-*), `F-16-05-*.md` (R-16-05-*), `F-16-08-*.md` (R-16-08-*) — KHÔNG chép luật, trích mã · R-16-07-19 · `conventions.md` H1 · DDL `ChannelChange`, `ChannelConnectionState`, `ChannelSyncLog`.
> MỘT controller `ChannelSync` (route `api/main/ChannelSync`): Index · Detail · Push. KHÔNG Create / Edit / Delete / Import / Export.

## 1. Mục đích
Đẩy số phòng trống của khách sạn lên Hotel Link: job tự động theo hàng đợi `ChannelChange`, màn lịch loại phòng × đêm để đối chiếu và đẩy tay, hộp «Nhật ký Hotel Link».

## 2. Schema
Không bảng mới. Đọc ghi `ChannelChange` (A-211, entity gốc), `ChannelConnectionState` (chỉ qua `IChannelConnectionStateStore`), `ChannelSyncLog` (chỉ ghi qua `IChannelSyncLogWriter`); đọc cấu hình kết nối, ghép loại phòng, đơn kênh, phòng, khoá phòng, đặt phòng, ngày hệ thống.

## 3. Thành phần chính
- `IChannelRoomNumbers`: MỘT hàm tính số cần đẩy cho job, màn và đẩy tay (R-16-04-1, R-16-04-2, R-16-05-2, R-16-05-10); số phòng lấy qua `IReservationAvailability`.
- `IChannelPushRunner`: MỘT bộ đẩy (đoạn tối đa 10 ngày, chỉ gửi ô khác, gộp ngày, kiểm lại cấu hình và hạn thuê trước mỗi lần gửi) — R-16-04-3, 5, 6, 8, 11.
- `IChannelAutoPush` + job `pms.channel.push` (nhịp 1 phút) — R-16-04-4, 7, 9; dọn hàng đợi 30 ngày, nhật ký 90 ngày (R-16-04-12, R-16-08-6).
- Nối vào phần nhận đơn (#50) và loại phòng: `ChannelOrderHoldView` trừ phần đặt phòng cùng mã đang giữ (R-16-07-19); `IChannelStockQueue` xếp hàng khi đơn giữ / nhả chỗ (mã `DON-KENH`) và khi loại phòng đổi trạng thái (`LOAI-PHONG`, R-16-04-2); lượt kéo còn đơn chưa đọc được tính là chưa đạt (R-16-06-6); nhật ký lỗi lặp chặn ở `ChannelSyncLogWriter` (R-16-08-2, 3).
- Đối soát ba mức (`ChannelReconcileScheduler`) dùng `PushDays` của khách sạn, chỉ khi Chạy thật (R-16-04-10).

## 4. Endpoint (7)
| Action | Quyền | Luật |
|---|---|---|
| `POST Board` | Index | R-16-05-1, 2, 11 — không gọi Hotel Link |
| `POST ReadChannel` | Index | R-16-04-5; R-16-05-9 |
| `POST Holds` | Index | R-16-05-10 |
| `POST Push` | Push | R-16-05-3…8 |
| `POST SearchLogs` | Index | R-16-08-4, 5 |
| `GET LogUsers` | Index | R-16-08-5 (danh sách ô lọc «người chạy») |
| `GET GetLog/{id}` | Detail | R-16-08-4 |

## 5. Cấu hình máy chủ
`Pms:ChannelPush:Enabled` (mặc định bật). Job chạy bằng tài khoản `Pms:NotificationScheduler:RunAs*` như các job kênh bán khác.

## 6. Điểm AI suy thêm [AI-PROPOSED]
- Đẩy tay xong ở chế độ Chạy thật thì xếp dòng `ChannelChange` mã nguồn `MANUAL` cho ô gửi khác số PMS, để lượt tự động sau đưa về (R-16-05-5 «lượt đẩy tự động sau ghi đè»).
- Lượt tự động có việc LUÔN kéo đơn ngay trước khi gửi (không theo công tắc «Tự kéo đơn»), quá 2 phút giữa lượt thì kéo lại; chưa kéo bù xong (`FirstLivePullDone` = false) coi là chưa nhận được đơn (điều phối chốt, soát #51).
- Khi không chắc, chỉ gửi số 0 hoặc số nhỏ hơn số kênh đang giữ (điều phối chốt).
- Mọi loại (từ hai) bị từ chối cùng một câu = lỗi chung, thử lại (điều phối chốt).
- Đẩy tay không kéo đơn trước (R-16-05-8).
- Loại phòng đã ghép mà ngừng dùng: đẩy tay chỉ nhận số 0 (R-16-04-2).
- Mã bỏ qua `QUA_NGAY`, `NGOAI_PHAM_VI`, `DA_DAY` (dòng Lỗi đã được đẩy lại).
- «Đêm đầu được đẩy» = muộn hơn giữa ngày hệ thống và ngày đồng hồ; `PushDays` tính từ đêm đó.
- Tên khách ở khung giữ chỗ = người đặt của đơn (trống thì tên đặt chỗ); đơn kênh = khách của đơn.
- Một loại phòng bị từ chối lúc gửi chung thì gửi lại từng loại để tách kết quả (R-16-04-6).
- `LastPullAt` / `LastPullOrders` = lượt kéo ĐẠT gần nhất, không thêm cột; kéo lùi từ mốc đó, trần 60 ngày.
- Đơn có mã mà không đọc / không ghi được ⇒ bản tối giản «Cần xử lý» (mang theo phòng, ngày của bản đang giữ chỗ nếu có); đơn này và đơn loại thông báo lạ chỉ người xử lý, «Thử lại» không tự áp.
- Dòng Lỗi được đưa về chờ đẩy lại: đối soát (cách lần trước ≥ 1 giờ), đẩy tay gửi được loại đó, lưu ghép loại phòng.
- Bật lại công tắc nhận ra ở lượt kéo / đẩy tay bằng `ChannelSyncChangedAt` > `LastPullAt`, không sửa dịch vụ Khách sạn (R-16-01-8).
- Chặn lặp nhật ký chỉ áp cho dòng lỗi không gửi / nhận được gì (`ItemCount` = 0) để dòng có dữ liệu vẫn được ghi.
