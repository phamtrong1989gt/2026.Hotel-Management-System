# prep-prompt — ChannelConfig (dev chốt 2026-12-30)

> Ráp từ `_plan/prompts/49-ChannelConfig.md`, các chức năng F-16-01, F-16-02 (nguồn chuẩn của quy tắc, lỗi, giao diện) và bốn câu trả lời của dev (A-255). KHÔNG sửa tệp này; lệch thì ghi `DEVIATIONS`.

```
Module: ChannelConfig   (moduleName: Main; spec = thư mục = controller = ChannelConfig; route api/main/ChannelConfig; FE features/main/channel-config; entity gốc ChannelConnection)
Các bảng liên quan (DDL ở _architecture/sql-table/):
- ChannelConnection → (chính, OWNED) CHƯA có model
- ChannelConnectionState → (con, OWNED, hệ thống ghi) CHƯA có model
- ChannelRoomMap → (con, OWNED) CHƯA có model
- ChannelSyncLog → (con, OWNED, chỉ thêm) CHƯA có model; #51 đọc
- ChannelChange, Hotel, RoomType, Room, BookingStatus, Partner, Payment, TimeSystem → (external) đã có model + repository, dùng nguyên

── MÀN HÌNH ──
M1 Trang «Cấu hình Hotel Link» [settings-page]: dải trạng thái + công tắc; bốn thẻ, mỗi thẻ một nút Lưu. Bản mẫu `/sample/channel-config` đã chốt.
KHÔNG lưới danh sách, hộp thêm / sửa, xoá, Import, Export.

── API (tên gợi ý, đổi khi khung bắt buộc) ──
- GET `Get` (Index): cấu hình + tình trạng + dải trạng thái + bảng ghép phòng + danh sách chọn (nguồn đặt, đối tác, thanh toán, loại phòng trên Hotel Link) trong MỘT lời gọi
- POST `SetActive` · `SaveConnection` · `SaveRoomMap` · `SaveDefaults` · `SaveSchedule` · `TestConnection` · `FetchRoomTypes` (Edit)

── NGUỒN DỮ LIỆU ── Operational, theo khách sạn (HotelId suy từ vai trò, client không gửi).

── RULE ── mọi dòng R-16-* của F-16-01, F-16-02; bảng «Ngoại lệ & mã lỗi», «Phạm vi dữ liệu & quyền», «Tác động bảng».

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
R1. Bộ gọi `IHotelLinkClient` thuộc module này: GetToken (nội bộ), GetRoomTypes, GetBookings, ReadNotification, GetInventory, SaveInventory. #50, #51 chỉ gọi, không viết thêm lớp HTTP.
R2. `HttpClient` qua `IHttpClientFactory`; test bằng `HttpMessageHandler` giả.
R3. Điều phối viết: script tạo 6 bảng, script quyền SSO, máy chủ giả lập. Agent KHÔNG viết ba thứ đó.
```
- Quy ước dự án: `_contracts/_architecture/_session/conventions.md` (H1: `IHotelScoped` + `HotelScopedRepository`; không `ExecuteUpdate`; AUD4; nhật ký `adm.Log` một dòng mỗi trường).
