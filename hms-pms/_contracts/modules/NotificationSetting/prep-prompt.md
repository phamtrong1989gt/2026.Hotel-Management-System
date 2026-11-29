# prep-prompt — NotificationSetting (dev chốt 2026-11-29)

> Ráp ở Bước 1 của `/gen-module 42 44` từ: prompt `_plan/prompts/44-NotificationSetting.md`, chức năng `F-14-03-cau-hinh-nha-cung-cap` (ĐÃ SỬA theo A-101, nay là «Tham số gửi thông báo của khách sạn» — nguồn chuẩn của quy tắc, lỗi, giao diện), `_architecture/_session/decisions.md` dòng A-101. Tệp này chỉ trỏ; lệch thì tệp chức năng đúng.

```
Module: NotificationSetting   (moduleName: Main; spec = thư mục = controller = NotificationSetting; route api/main/NotificationSetting; FE features/main/notification-setting; entity gốc NotificationHotelSetting)
Các bảng liên quan:
- NotificationHotelSetting → (chính, OWNED)   sql-table/NotificationHotelSetting.sql (CHƯA có model ⇒ tạo model + repository)
- NotificationRule → (lookup, external — chỉ đọc, tìm số phút nhắc nhỏ nhất)   model + repository do chuỗi #42 NotificationTemplate tạo, module này DÙNG LẠI
- NotificationLog, Hotel → (lookup, external — chỉ đọc; đã có model)

── MÀN HÌNH ──                       (F-14-03 mục Giao diện, phần đổi [dev duyệt 2026-11-29])
M1 Trang «Tham số gửi thông báo» [settings-page, MỘT thẻ, một form, một nút Lưu tham số] — chín ô (tám số + một công tắc), nhóm: Gộp và thử lại · Chờ gộp lô · Quét · Lưu trữ và đơn kênh bán; dải «đang dùng giá trị mặc định» khi chưa có hàng; Tải lại · Lịch sử
M5 Xác nhận cảnh báo [confirm] — hạ hạn lưu địa chỉ nhận / chu kỳ quét lớn so với số nhắc
KHÔNG có lưới, hộp thêm / sửa, Kiểm tra kết nối, hộp xoá.

── NGUỒN DỮ LIỆU ── (a) Operational, theo khách sạn (HotelId); mỗi khách sạn tối đa một hàng, chưa có hàng thì dùng mặc định.

── RULE ── theo F-14-03: mọi hàng R-14-03-* KHÔNG ghi «BỎ», bảng «Ngoại lệ & mã lỗi», «Tác động bảng».

DEV CHỐT (A-101)
1. Cấu hình nhà cung cấp gửi tin dùng của LÕI; PMS KHÔNG có bảng, màn hay API nhà cung cấp; bảng NotificationProviderConfig đã bỏ khỏi đặc tả (xoá mọi chỗ mã PMS còn nhắc nó).
2. Bỏ ô «Thời gian chờ nhà cung cấp»: cột ProviderTimeoutSeconds giữ nguyên, API không trả, không ghi khi sửa (dòng mới nhận giá trị mặc định).
3. Quyền: NotificationSetting/Index · Edit. KHÔNG danh sách, KHÔNG Xuất / Nhập Excel, KHÔNG hàng loạt, KHÔNG Xoá.
4. Trang M1 phức tạp ⇒ HOÃN UI/UX: sinh bản cơ bản theo ux/kinds/settings-page + control có sẵn, không CSS riêng; ghi nợ.
5. Không thêm màn / tính năng nào khác.
```
- Quy ước dự án: đọc `_contracts/_architecture/_session/conventions.md` (H1: entity có `HotelId` ⇒ `IHotelScoped` + `HotelScopedRepository`).
- Mẫu cùng loại đã sinh: DeclarationSetting (#36) — trang cấu hình một hàng mỗi khách sạn, `declaration-setting.util.ts` (`SaveIntent` chỉ khi đặc tả đòi `RequestId`; chức năng này KHÔNG đặt `RequestId`).
