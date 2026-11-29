# prep-prompt — Customer (dev chốt 2026-11-26)

> Ráp ở Bước 1 của `/gen-module 16 19 20 24` từ: prompt `_plan/prompts/20-Customer.md`, chức năng `F-03-03-khach-hang` (R-03-03-1…64) + `F-03-04-dong-y-nhan-thong-bao` (nguồn chuẩn của quy tắc R-… và giao diện), DDL ở `_architecture/sql-table/`. Dev nói «chốt hết theo đề xuất» (2026-11-26) — mọi mục DEV CHỐT dưới đây là CHỐT (đã chép sang `_session/decisions.md`). PHẠM VI ĐỢT 1: chỉ F-03-03 và F-03-04.

```
Module: Customer                (moduleName: Main; spec = thư mục = controller = Customer; route api/main/Customer; FE features/main/customer; entity gốc Customer)
Các bảng liên quan:
- Customer → (chính, OWNED)                      sql-table/Customer.sql (ĐÃ CÓ — dùng nguyên)
- CustomerChannelConsent → Customer (con, OWNED) sql-table/CustomerChannelConsent.sql (CHƯA CÓ ⇒ tạo)
- Partner → (lookup, external — đọc-ghi: «Tạo đối tác từ khách này», DÙNG luật của module Partner #19 đã sinh)
- CommandRequest → (lookup, external — đọc-ghi, chống gửi trùng; dùng lớp chung CommandRequestGuard nếu khớp)
- GuestClass, Hotel, PartnerGroup, Reservation, ReservationRoomCustomer, StayDeclaration, NotificationLog → (lookup, external — chỉ đọc; đếm tham chiếu DC-12)
- BatchOperation, BatchOperationItem: THUỘC F-03-05 (HOÃN) — KHÔNG tạo ở đợt này

── MÀN HÌNH ──  (đợt 1 = M1–M4 của prompt)
M1 Danh sách khách [list] (F-03-03 M1) — Nút: Thêm mới, Xuất Excel, Nhập Excel, Lịch sử; ô chọn dòng + Xuất đã chọn (KHÔNG xoá hàng loạt, KHÔNG chip trạng thái). KHÔNG dựng nút «Ẩn danh hoá theo lô», «Sao chép về khách sạn của tôi», «Gộp khách», «Ẩn danh hoá» (chức năng hoãn)
M2 Hộp khách thêm / sửa / chỉ đọc [form-dialog dialog-lg, 13 ô 4 nhóm] (F-03-03 M2)
M3 Cảnh báo trùng (F-03-03 M3) + các hộp xác nhận M4–M6 của F-03-03 thuộc đợt 1
M4 Đồng ý nhận thông báo [form-dialog dialog-md] (F-03-04 M1)

── NGUỒN DỮ LIỆU ── (a) Operational, theo khách sạn; dữ liệu CÁ NHÂN (R-03-03-61)

── RULE ── theo F-03-03 R-03-03-1…64 và F-03-04 (R-03-04-…).

DEV CHỐT
1. Đợt 1 chỉ F-03-03 + F-03-04; HOÃN F-03-05 (ẩn danh hoá), F-03-07 (gộp), F-03-08 (sao chép).
2. Xuất: quyền riêng Customer/Export, chỉ khách sạn đang mở, bỏ khách đã ẩn danh hoá, KHÔNG xuất số giấy tờ và ngày sinh, ghi nhật ký mỗi lần xuất (R-03-03-62).
3. Nhập: chỉ thêm mới; trùng số giấy tờ hoặc điện thoại (với CSDL hoặc trong tệp) = LỖI dòng (R-03-03-63).
4. Ô chọn dòng + Xuất đã chọn; KHÔNG xoá hàng loạt (R-03-03-64).
5. «Tạo đối tác từ khách này» dùng luật của module Partner (#19).
6. M2 phức tạp ⇒ HOÃN UI/UX, ghi nợ.
- Quy ước dự án: đọc `_contracts/_architecture/_session/conventions.md` (H1: entity có `HotelId` ⇒ `IHotelScoped` + `HotelScopedRepository`; không `[CategorySql]` / cache danh mục cho entity theo khách sạn).
- Giao diện đã duyệt theo từng chức năng (mục Giao diện); chỗ trái quy tắc mới thêm thì theo quy tắc.
```
