# Channel (MOD-16, kênh bán Hotel Link) — chỗ đang đứng

Cập nhật 2026-12-17. Module CHƯA sinh bằng `/gen-module` (chưa có spec, màn thật).

## Đã có
- Thiết kế UI và bản mẫu: `../ui-design.md`, `features/sample/channel-*` (chưa «chốt UI»).
- BE, phần hàng đợi (A-211): bảng `dbo.ChannelChange` + `ChannelChangeEventHandler` ghi (loại phòng, đêm đầu, đêm cuối) khi khách sạn bật `Hotel.ChannelSyncEnabled`. Khi sinh module: KHÔNG sinh lại bảng / bên nhận này.
- Script `scripts/sql/2026-12-17_channel-change.sql`: đã chạy `HMS.OPER` dev; môi trường khác chạy TRƯỚC khi đưa API mới.
- BE, đối soát 3 mức (A-212): job `pms.channel.reconcile` xếp khoảng ngày vào hàng đợi (0–7 đêm mỗi 15 phút, 8–30 mỗi giờ, 31 tới 365 mỗi đêm). Cần `Pms:NotificationScheduler:RunAsUserId / RunAsRoleCode`; dev chưa cấu hình nên job chưa chạy.

## Chưa có
- Job đẩy, kết nối API Hotel Link (chờ mã gọi API dev tự làm trước đây), ánh xạ loại phòng, cấu hình ghép nối, màn hàng đợi.

## Job đẩy phải làm
- Kiểm lại công tắc trước khi đẩy (dòng ghi lúc bật vẫn còn sau khi tắt).
- Gộp các dòng Pending trùng / liền khoảng khi đọc; tính số phòng trống tại lúc đẩy.
- Đối soát đã có (A-212): dòng RECON chỉ nói «khoảng này cần so lại»; job đẩy tính số phòng trống rồi so với số đã đẩy lần trước, khác mới gửi.
- Đổi «Số ngày đẩy trước» từ hằng 365 sang cấu hình của khách sạn khi dựng màn Cấu hình.
