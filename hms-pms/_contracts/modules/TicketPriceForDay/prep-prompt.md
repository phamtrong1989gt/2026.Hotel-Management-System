# prep-prompt — TicketPriceForDay (dev chốt 2026-11-27)

> Ráp ở Bước 1 của `/gen-module 21 22 23` từ: prompt `_plan/prompts/21-TicketPriceForDay.md`, chức năng `F-04-01-gia-theo-ngay` (R-04-01-1…50) (nguồn chuẩn của quy tắc R-… và giao diện), DDL ở `_architecture/sql-table/`.

```
Module: TicketPriceForDay        (moduleName: Main; spec = thư mục = controller = TicketPriceForDay; route api/main/TicketPriceForDay; FE features/main/ticket-price-for-day; entity gốc TicketPriceForDay)
Các bảng liên quan:
- TicketPriceForDay → (chính, OWNED)        sql-table/TicketPriceForDay.sql (model + repository ĐÃ CÓ — dùng nguyên; có HotelId ⇒ H1)
- RoomType, PartnerGroup → (lookup, external — chỉ đọc)

── MÀN HÌNH ──  (F-04-01 mục Giao diện — nguồn chuẩn)
M1 Giá theo ngày [trang riêng, khuôn analytics-dashboard tĩnh]: hàng lọc Từ ngày* · Đến ngày* (mặc định hôm nay UTC+7) · Loại phòng* (chọn nhiều, Chọn tất cả / Bỏ tất cả) · Nhóm nguồn khách* (chọn một, nhãn «(chưa có giá)») · Tìm kiếm · Xóa lọc. Khối «Giá mới»: bảy ô tick thứ · Giá áp dụng chung · Giá riêng mỗi loại phòng · Lưu tạm (chỉ tính trên màn) · Áp dụng · Xoá giá. Lưới loại phòng × ngày trả trọn một lần, tô ô đổi và ô giá bất thường. Đầu trang: Sao chép giá · Lịch sử.
M2 Hộp sao chép giá [form-dialog dialog-xl]: nhóm Nguồn · Đích · Điều chỉnh + bảng xem trước phân trang máy chủ (50, tối đa 100) · Xem trước · Áp dụng sao chép · Đóng
M3 / M4 / M5 hộp xác nhận (áp dụng · xoá giá · sao chép)

── NGUỒN DỮ LIỆU ── (a) Operational, theo khách sạn (HotelId)

── DỊCH VỤ NỘI BỘ ── tra giá ngày (VW-08): một ngày và khoảng ngày ≤ 720 (R-04-01-40…44)

── RULE ── theo F-04-01 R-04-01-1…50 và bảng «Ngoại lệ & mã lỗi».

DEV CHỐT
1. Lưới M1: thử bảng chỉ đọc của lõi với cột sinh lúc chạy (UI-04-01-1); không tô được ô xem trước ⇒ viết bảng riêng trong module theo màu / cỡ chữ (token) của lõi và báo GAP.
2. KHÔNG Xuất và KHÔNG Nhập Excel (`listStandard.exclude: [export, import]` nếu màn khai chuẩn list).
3. Tra giá VW-08 (giá một ngày và khoảng ngày ≤ 720) là dịch vụ NỘI BỘ của module: không API, không màn.
4. Sự kiện EV-22 phát qua cổng sự kiện trong tiến trình sẵn có (`IEventPublisher`, H3); chưa có bên nhận.
5. Màn M2 Sao chép giá (≈ 10 ô · 3 nhóm · ô phụ thuộc) phức tạp ⇒ HOÃN thiết kế UI/UX: sinh bản cơ bản theo ux/kinds + control có sẵn, ghi nợ UI/UX.
- Quy ước dự án: đọc `_contracts/_architecture/_session/conventions.md` (H1: entity có `HotelId` ⇒ `IHotelScoped` + `HotelScopedRepository`; không `[CategorySql]` / cache danh mục cho entity theo khách sạn).
- Giao diện đã duyệt theo từng chức năng (mục Giao diện); chỗ trái quy tắc mới thêm thì theo quy tắc.
- Quyền: tên theo `Controller/Action` (A-09); mã hành động SRS chỉ để truy vết.
```
