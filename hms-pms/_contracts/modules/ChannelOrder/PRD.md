---
module: ChannelOrder
modulePrefix: App
dataContext: B
version: 1
bmad_artifact: PRD
format_version: 1
generated: 2026-12-30
generator: /spec-prep (pt-dev, gen-module #50)
status: draft
---

# PRD — ChannelOrder (Đơn từ Hotel Link) — MOD-16 · F-16-06, F-16-07

> Đầu vào: `prep-prompt.md` (dev chốt, A-255) · `_architecture/features/F-16-06-*.md` (R-16-06-*), `F-16-07-*.md` (R-16-07-*) · R-06-02-35, R-06-04-32, R-06-08-30 — KHÔNG chép luật, trích mã · DDL `sql-table/ChannelOrder.sql`, `ChannelOrderEvent.sql`.

## 1. Mục đích
Nhận đơn đặt phòng từ kênh bán qua Hotel Link vào hộp thư của khách sạn, áp thành tạo / sửa / huỷ đặt phòng, và cho người xử lý đơn bị vướng.

## 2. Schema
`ChannelOrder` (một hàng mỗi PHIÊN BẢN đơn; duy nhất theo khách sạn + mã đơn + mã băm nội dung) · `ChannelOrderEvent` (nhật ký xử lý). Đặt phòng CHỈ ghi qua `IChannelReservationGateway` (dịch vụ Đặt phòng sẵn có).

## 3. Endpoint
| Action | Quyền | Luật |
|---|---|---|
| `GET SearchPaged` · `GET Count` · `GET GetStatus` | Index | R-16-07-20 |
| `GET GetById/{id}` | Detail | R-16-06-14 |
| `POST PullNow` | Pull | R-16-06-1 |
| `POST Retry` | Handle | R-16-07-14, 18 |
| `POST MarkHandled` | Handle | R-16-07-16, 18 |
| `POST Ignore` | Handle | R-16-07-17, 18 |
| `POST ApplyOverbook` | Overbook | R-16-07-15 |
| `POST ChannelWebhook/{key}` (mã được gỡ khỏi đường dẫn trước pipeline) | ẩn danh | R-16-06-2, 3 |

## 4. Việc nền và cấu hình
Job `pms.channel.pull` (nhịp 1 phút, `Pms:ChannelPull:Enabled`; tài khoản chạy job `Pms:NotificationScheduler:RunAs*`): kéo khi tới hạn hoặc webhook xin; mỗi ngày xoá dữ liệu khách quá 30 ngày (R-16-06-14).

## 5. Cổng cho module khác
`IChannelOrderHoldView` — phòng của đơn CHƯA vào đặt phòng theo loại phòng × đêm (R-16-07-19), #51 đọc khi đẩy tồn. `IChannelPullRunner` — #51 gọi trước khi đẩy.

## 6. Điểm AI suy thêm [AI-PROPOSED]
1. Số người lớn / trẻ em kênh gửi hiểu là của MỖI phòng.
2. Tắt «Kéo đơn» ⇒ không kéo tự động (kể cả do webhook), đơn đang chờ vẫn được áp lại; «Kéo ngay» vẫn chạy.
3. Điện thoại / email không hợp lệ thì bỏ; đơn không còn liên hệ nào VẪN tạo / sửa đặt phòng (chỉ đường kênh bỏ bước kiểm R-06-02-18; API của người dùng vẫn đòi).
4. Đang ở Chạy thử thì không cho Thử lại / Áp dù hết phòng đơn cũ.
5. Đơn huỷ gặp lỗi không tạm thời ⇒ «Còn giao dịch trên bill».
6. «Bản hiện hành» của một mã = dòng Id lớn nhất khác «Đã có bản mới hơn»; khách sửa quay lại nội dung cũ ⇒ dòng mới (mã băm thêm muối, không đổi bảng). Một lượt kéo trả nhiều bản: chỉ bản cuối (Huỷ đứng cuối) được làm bản hiện hành.
7. Sửa đổi ngày nhận về quá khứ, hoặc đơn mới có ngày nhận đã qua ⇒ «Ngày nhận đã qua»; ngày nhận không đổi thì vẫn sửa được.
8. Đơn đã «Bỏ qua» mà kênh gửi bản Sửa ⇒ Cần xử lý «Đơn đã bỏ qua»; bản Huỷ áp như thường (kể cả khi đơn đã đi qua Chạy thử).
9. Mã đơn từng gắn đặt phòng mà nay không đặt phòng nào còn mang ⇒ «Không thấy đặt phòng», không tạo đặt phòng thứ hai.
10. «New» đứng cuối khi đơn đang là Huỷ (trang bán mở lại) ⇒ Cần xử lý, không tự tạo — thay cho cách hiểu «bản cũ về muộn» của R-16-06-10 ở ca này (F-16-06 do điều phối sửa).
11. Đơn còn «Chờ áp» và mã có bản ghi hỏng trong lượt thì chưa báo «đã nhận».
12. Đơn có mã không đọc / không ghi được ⇒ một bản tối giản «Cần xử lý» (`DU_LIEU_KHONG_HOP_LE`), lượt kéo vẫn đạt; loại thông báo lạ của mã chưa có đơn ⇒ «Cần xử lý» như đơn Mới. Hai loại này chỉ người xử lý. Thiếu mã đơn ⇒ chỉ ghi Nhật ký (#51).
