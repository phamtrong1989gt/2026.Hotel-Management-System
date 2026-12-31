# prep-prompt — ChannelSync (dev chốt 2026-12-30)

> Ráp từ `_plan/prompts/51-ChannelSync.md`, các chức năng F-16-04, F-16-05, F-16-08 (nguồn chuẩn của quy tắc, lỗi, giao diện) và bốn câu trả lời của dev (A-255). KHÔNG sửa tệp này; lệch thì ghi `DEVIATIONS`.

```
Module: ChannelSync   (moduleName: Main; spec = thư mục = controller = ChannelSync; route api/main/ChannelSync; FE features/main/channel-sync; entity gốc ChannelChange)
Các bảng liên quan (DDL ở _architecture/sql-table/):
- ChannelChange → (chính, OWNED) ĐÃ có model + repository (A-211), dùng nguyên
- ChannelConnection, ChannelConnectionState, ChannelRoomMap, ChannelSyncLog (chủ #49), ChannelOrder (chủ #50) → (external) đã có model
- Hotel, RoomType, Room, RoomBlock, Reservation, ReservationRoom, TimeSystem → (external) đã có model; số phòng lấy qua `IReservationAvailability`

── MÀN HÌNH ──
M1 Màn «Đồng bộ phòng trống» [lưới riêng] · M2 Hộp «Nhật ký Hotel Link» [danh sách trong hộp, dialog-2xl] · M3 Hộp «Dữ liệu gửi nhận» [dialog-lg]. Bản mẫu `/sample/channel-sync` đã chốt; khối `channel-sync-board`, `channel-sync-holds` đã có ở `features/main/channel-sync/parts/`: NỐI, không vẽ lại.
KHÔNG Create / Edit / Delete / Import / Export.

── API (tên gợi ý, đổi khi khung bắt buộc) ──
- POST `Board` (Index): số PMS theo loại phòng × ngày + thẻ số · POST `ReadChannel` (Index): số Hotel Link đang giữ · POST `Holds` (Index): phòng đang giữ chỗ của một ô · POST `Push` (Push)
- POST `SearchLogs` (Index) · GET `GetLog/{id}` (Detail)

── NGUỒN DỮ LIỆU ── Operational, theo khách sạn (HotelId suy từ vai trò, client không gửi).

── RULE ── mọi dòng R-16-* của F-16-04, F-16-05, F-16-08; bảng «Ngoại lệ & mã lỗi», «Phạm vi dữ liệu & quyền», «Tác động bảng».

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
R1. MỘT hàm tính số cần đẩy cho job, màn và đẩy tay.
R2. Job `pms.channel.push` theo khuôn `ChannelReconcileScheduler`; đối soát ba mức dùng `PushDays` của khách sạn.
R3. Lần chạy đầu của khách sạn: dòng `ChannelChange` chờ có đêm đã qua thì bỏ qua, còn lại gộp.
```
- Quy ước dự án: `_contracts/_architecture/_session/conventions.md` (H1: `IHotelScoped` + `HotelScopedRepository`; không `ExecuteUpdate`; AUD4; nhật ký `adm.Log` một dòng mỗi trường).
