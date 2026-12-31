# prep-prompt — ChannelOrder (dev chốt 2026-12-30)

> Ráp từ `_plan/prompts/50-ChannelOrder.md`, các chức năng F-16-06, F-16-07 (nguồn chuẩn của quy tắc, lỗi, giao diện) và bốn câu trả lời của dev (A-255). KHÔNG sửa tệp này; lệch thì ghi `DEVIATIONS`.

```
Module: ChannelOrder   (moduleName: Main; spec = thư mục = controller = ChannelOrder; route api/main/ChannelOrder; FE features/main/channel-order; entity gốc ChannelOrder)
Các bảng liên quan (DDL ở _architecture/sql-table/):
- ChannelOrder → (chính, OWNED) CHƯA có model
- ChannelOrderEvent → (con, OWNED, chỉ thêm) CHƯA có model
- ChannelConnection, ChannelConnectionState, ChannelRoomMap, ChannelSyncLog → (external, chủ #49) đã có model
- Reservation, ReservationRoom, ReservationRoomPrice, CommandRequest → ghi QUA `IChannelReservationGateway` của module Đặt phòng
- RoomType, BookingStatus, Partner, Payment, Hotel, TimeSystem → (external) đã có model

── MÀN HÌNH ──
M1 Danh sách «Đơn từ Hotel Link» [list] · M2 Hộp «Chi tiết đơn» [detail-dialog, dialog-2xl] · M3 Hộp nhập lý do [form-dialog, dialog-md]. Bản mẫu `/sample/channel-order` đã chốt.
KHÔNG Create / Edit / Delete / Import / Export.

── API (tên gợi ý, đổi khi khung bắt buộc) ──
- POST `SearchPaged` (Index) · GET `GetById/{id}` (Detail) · POST `PullNow` (Pull) · POST `Retry` · `MarkHandled` · `Ignore` (Handle) · POST `ApplyOverbook` (Overbook)
- POST `api/main/ChannelWebhook/{key}`: controller riêng, ẩn danh, giới hạn tần suất, luôn 200 rỗng

── NGUỒN DỮ LIỆU ── Operational, theo khách sạn (HotelId suy từ vai trò, client không gửi).

── RULE ── mọi dòng R-16-* của F-16-06, F-16-07; bảng «Ngoại lệ & mã lỗi», «Phạm vi dữ liệu & quyền», «Tác động bảng».

── DEV CHỐT (A-255, 2026-12-30; phỏng vấn trong phiên này) ──
C1. Ba màn Cấu hình, Đơn, Đồng bộ ĐÚNG bản mẫu đã chốt. Không thêm màn, không thêm ô, không thêm chữ giải thích dài.
C2. Đơn mới / sửa / huỷ TỰ áp vào đặt phòng; chỉ đơn vướng vào «Cần xử lý».
C3. Giá phòng = giá kênh, đã gồm thuế phí. Cọc, phí, dịch vụ thêm chỉ hiện tham khảo, không ghi vào bill.
C4. Mọi đơn kênh gắn MỘT đối tác, MỘT nguồn đặt, MỘT hình thức thanh toán mặc định; tên trang bán ghi trong đơn.
C5. Chỉ đẩy số phòng trống. Chưa đẩy giá, chưa đóng bán.
C6. Một cặp tài khoản API chung ở `.env` máy chủ, không hiện ở màn, không vào nhật ký.
C7. Kéo đơn mỗi phút là đường chính; webhook chỉ là tín hiệu xin kéo ngay, không đọc nội dung.
C8. KHÔNG gọi Hotel Link thật (kể cả trong test). Thử bằng máy chủ giả lập `scripts/hotellink-sim` do điều phối viết.
C9. Giải pháp đơn giản, dùng cái sẵn có; một vai trò = một khách sạn (không cột / ô lọc Khách sạn); không hiện mã kỹ thuật trên màn.

── KỸ THUẬT (điều phối) ──
R1. Cổng `IChannelReservationGateway` + bản cài nằm ở tệp riêng của module Đặt phòng (`Application/ChannelReservationGateway*.cs`), gọi lại đường tạo / sửa / huỷ sẵn có; KHÔNG chép luật, KHÔNG ghi thẳng bảng.
R2. Job `pms.channel.pull` theo khuôn `ChannelReconcileScheduler`.
R3. «Áp dù hết phòng»: đường tạo đơn KHÔNG có cờ vượt (`ReservationService.Stock.cs`, decisions #95). Thêm tham số nội bộ bỏ qua riêng bước kiểm số trống, chỉ cổng kênh truyền được; phải có test canh rằng lệnh của controller Đặt phòng không bật được nó.
R4. Áp Sửa: phối hợp các lệnh sẵn có (Edit, AddRoom, EditRoom, EditRoomPrices, Cancel), mỗi lệnh một giao dịch riêng, `RequestId` suy từ mã đơn + phiên bản + bước, nên thử lại không làm hai lần.
```
- Quy ước dự án: `_contracts/_architecture/_session/conventions.md` (H1: `IHotelScoped` + `HotelScopedRepository`; không `ExecuteUpdate`; AUD4; nhật ký `adm.Log` một dòng mỗi trường).
