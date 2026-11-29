# prep-prompt — TicketPriceEarlyLate (dev chốt 2026-11-27)

> Ráp ở Bước 1 của `/gen-module 21 22 23` từ: prompt `_plan/prompts/23-TicketPriceEarlyLate.md`, chức năng `F-04-03-phu-phi-den-som-va-ve-muon` (R-04-03-1…46) (nguồn chuẩn của quy tắc R-… và giao diện), DDL ở `_architecture/sql-table/`.

```
Module: TicketPriceEarlyLate     (moduleName: Main; spec = thư mục = controller = TicketPriceEarlyLate; route api/main/TicketPriceEarlyLate; FE features/main/ticket-price-early-late; entity gốc TicketPriceEALCheckIn)
Các bảng liên quan:
- TicketPriceEALCheckIn → (chính, OWNED)                 sql-table/TicketPriceEALCheckIn.sql (model + repository ĐÃ CÓ)
- TicketPriceEALCheckInItem → TicketPriceEALCheckIn (con 1-N, OWNED)   sql-table/TicketPriceEALCheckInItem.sql (tạo model + repository)
- TicketPriceHourSetting → (lookup, external — chỉ đọc; chưa có model ⇒ tạo model + repository, KHÔNG controller / dịch vụ / DTO — #22 là chủ)
- RoomType, PartnerGroup, Hotel → (lookup, external — chỉ đọc)

── MÀN HÌNH ──  (F-04-03 mục Giao diện — nguồn chuẩn)
M1 Danh sách tiêu đề [list]: Thêm mới · Lịch sử · chip trạng thái · lọc ở tiêu đề cột · ô chọn dòng + hàng loạt (Ngừng hoạt động · Xoá)
M2 Hộp tiêu đề [master-detail-dialog dialog-xl]: phần cha + dòng chỉ đọc «Cách chọn mốc đang dùng» + hai tab «CheckIn sớm» / «CheckOut muộn», mỗi tab một lưới con
M3 Hộp mốc giờ lệch [form-dialog dialog-lg]
M4–M7 hộp xác nhận (bật tiêu đề · giá bất thường · xoá mốc · xoá tiêu đề)

── NGUỒN DỮ LIỆU ── (a) Operational, theo khách sạn (HotelId; mốc lấy khách sạn của tiêu đề cha)

── DỊCH VỤ NỘI BỘ ── tra phụ phí (VW-08, R-04-03-33…38)

── RULE ── theo F-04-03 R-04-03-1…46 và bảng «Ngoại lệ & mã lỗi».

DEV CHỐT
1. Danh sách tiêu đề có ô chọn dòng + hàng loạt «Ngừng hoạt động» (quyền Edit) và «Xoá» (quyền Delete); KHÔNG «Bật» hàng loạt (R-04-03-45, R-04-03-46).
2. KHÔNG Xuất và KHÔNG Nhập Excel (`listStandard.exclude: [export, import]` nếu màn khai chuẩn list).
3. Tra giá VW-08 (phụ phí) là dịch vụ NỘI BỘ của module: không API, không màn.
4. Sự kiện EV-22 phát qua cổng sự kiện trong tiến trình sẵn có (`IEventPublisher`, H3); chưa có bên nhận.
5. Màn M2 hộp tiêu đề có hai lưới con trong tab phức tạp ⇒ HOÃN thiết kế UI/UX: sinh bản cơ bản theo ux/kinds + control có sẵn, ghi nợ UI/UX.
- Quy ước dự án: đọc `_contracts/_architecture/_session/conventions.md` (H1: entity có `HotelId` ⇒ `IHotelScoped` + `HotelScopedRepository`; không `[CategorySql]` / cache danh mục cho entity theo khách sạn).
- Giao diện đã duyệt theo từng chức năng (mục Giao diện); chỗ trái quy tắc mới thêm thì theo quy tắc.
- Quyền: tên theo `Controller/Action` (A-09); mã hành động SRS chỉ để truy vết.
```
