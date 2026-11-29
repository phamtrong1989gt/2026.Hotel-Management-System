# prep-prompt — TicketPriceForHour (dev chốt 2026-11-27)

> Ráp ở Bước 1 của `/gen-module 21 22 23` từ: prompt `_plan/prompts/22-TicketPriceForHour.md`, chức năng `F-04-02-gia-theo-gio` (R-04-02-1…47) (nguồn chuẩn của quy tắc R-… và giao diện), DDL ở `_architecture/sql-table/`.

```
Module: TicketPriceForHour       (moduleName: Main; spec = thư mục = controller = TicketPriceForHour; route api/main/TicketPriceForHour; FE features/main/ticket-price-for-hour; entity gốc TicketPriceForHour)
Các bảng liên quan:
- TicketPriceForHour → (chính, OWNED)                    sql-table/TicketPriceForHour.sql (model + repository ĐÃ CÓ)
- TicketPriceForHourItem → TicketPriceForHour (con 1-N, OWNED)   sql-table/TicketPriceForHourItem.sql (tạo model + repository)
- TicketPriceHourSetting → (một dòng mỗi khách sạn, OWNED)       sql-table/TicketPriceHourSetting.sql (#23 chạy trước có thể ĐÃ tạo model + repository — dùng nguyên, bổ sung phần thiếu)
- TicketPriceForDay, TicketPriceEALCheckIn, TicketPriceEALCheckInItem, RoomType, PartnerGroup, Hotel → (lookup, external — chỉ đọc; EALCheckInItem do #23 tạo)

── MÀN HÌNH ──  (F-04-02 mục Giao diện — nguồn chuẩn)
M1 Danh sách tiêu đề [list]: Thêm mới · Tham số giá giờ · Lịch sử · dải tóm tắt tham số · chip trạng thái · lọc ở tiêu đề cột · ô chọn dòng + hàng loạt (Ngừng hoạt động · Xoá)
M2 Hộp tiêu đề [master-detail-dialog dialog-xl]: phần cha + lưới con «Mốc giờ»
M3 Hộp mốc giờ [form-dialog dialog-lg]
M4–M7 hộp xác nhận (bật tiêu đề · giá bất thường · xoá mốc · xoá tiêu đề)
M8 Hộp tham số giá giờ [form-dialog dialog-md] · M9 thông báo cảnh báo sau lưu tham số

── NGUỒN DỮ LIỆU ── (a) Operational, theo khách sạn (HotelId; mốc lấy khách sạn của tiêu đề cha)

── DỊCH VỤ NỘI BỘ ── tra giá giờ (VW-08, R-04-02-34…39)

── RULE ── theo F-04-02 R-04-02-1…47 và bảng «Ngoại lệ & mã lỗi».

DEV CHỐT
1. Danh sách tiêu đề có ô chọn dòng + hàng loạt «Ngừng hoạt động» (quyền Edit) và «Xoá» (quyền Delete); KHÔNG «Bật» hàng loạt (R-04-02-46, R-04-02-47).
2. KHÔNG Xuất và KHÔNG Nhập Excel (`listStandard.exclude: [export, import]` nếu màn khai chuẩn list).
3. Tra giá VW-08 (giá giờ, có chuyển giá ngày) là dịch vụ NỘI BỘ của module: không API, không màn.
4. Sự kiện EV-22 phát qua cổng sự kiện trong tiến trình sẵn có (`IEventPublisher`, H3); chưa có bên nhận.
5. Màn M2 hộp tiêu đề có lưới con phức tạp ⇒ HOÃN thiết kế UI/UX: sinh bản cơ bản theo ux/kinds + control có sẵn, ghi nợ UI/UX.
- Quy ước dự án: đọc `_contracts/_architecture/_session/conventions.md` (H1: entity có `HotelId` ⇒ `IHotelScoped` + `HotelScopedRepository`; không `[CategorySql]` / cache danh mục cho entity theo khách sạn).
- Giao diện đã duyệt theo từng chức năng (mục Giao diện); chỗ trái quy tắc mới thêm thì theo quy tắc.
- Quyền: tên theo `Controller/Action` (A-09); mã hành động SRS chỉ để truy vết.
```
