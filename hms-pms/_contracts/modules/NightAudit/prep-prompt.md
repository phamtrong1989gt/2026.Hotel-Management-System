# prep-prompt — NightAudit (dev chốt 2026-11-26)

> Ráp ở Bước 1 của `/gen-module 16 19 20 24` từ: prompt `_plan/prompts/24-NightAudit.md`, chức năng `F-11-01-ngay-he-thong` (R-11-01-…) (nguồn chuẩn của quy tắc R-… và giao diện), DDL ở `_architecture/sql-table/`. Dev nói «chốt hết theo đề xuất» (2026-11-26) — mọi mục DEV CHỐT dưới đây là CHỐT (đã chép sang `_session/decisions.md`). PHẠM VI ĐỢT 1: CHỈ F-11-01.

```
Module: NightAudit              (moduleName: Main; spec = thư mục = controller = NightAudit; route api/main/NightAudit; FE features/main/night-audit; entity gốc TimeSystem)
Các bảng liên quan:
- TimeSystem → (chính, OWNED)     sql-table/TimeSystem.sql (model + repository ĐÃ CÓ — dùng nguyên)
- Hotel → (lookup, external — chỉ đọc)
- NightAuditLog, NightAuditAvailability, CommandRequest, Room, RoomBlock, RoomType, Zone: thuộc F-11-02…06 (HOÃN) — KHÔNG tạo / không dùng ở đợt này

── MÀN HÌNH ──
M1 Hộp «Ngày hệ thống» [detail-dialog dialog-md, chỉ đọc, footer Đóng, nút Tải lại] (F-11-01 M1) — mở từ mục menu «Ngày hệ thống» (nhóm Đóng ngày). KHÔNG làm chip ngày ở thanh đầu ứng dụng. Khách sạn chưa có dòng ⇒ «Khách sạn chưa có ngày hệ thống» (R-11-01-17)
KHÔNG có danh sách, KHÔNG Thêm / Sửa / Xoá / Xuất / Nhập (module chỉ đọc + bên nhận sự kiện)

── NGUỒN DỮ LIỆU ── (a) Operational, theo khách sạn

── RULE ── theo F-11-01: K22 nhận EV-18 (HotelCreatedEvent) ĐỒNG BỘ trong CÙNG giao dịch tạo khách sạn và tạo đúng một dòng TimeSystem (INV-24, UX_TimeSystem_HotelId; R-11-01-10, R-11-01-11); công bố VW-01 (HotelId, Date) cho module khác (R-11-01-18).

DEV CHỐT
1. Đợt 1 chỉ F-11-01; HOÃN F-11-02 (đóng ngày), 03, 04, 05, 06.
2. ĐƯỢC SỬA hạ tầng H3: IEventPublisher phải GỌI các IEventHandler<T> đã đăng ký, đồng bộ trong giao dịch đang mở; lỗi của bên nhận làm giao dịch tạo khách sạn rollback (Application/Events/*, đăng ký DI). Không dựng outbox (A-55). Kiểm lại test của Hotel #7 còn xanh và sửa chú thích / test khẳng định «publisher không gọi handler».
3. KHÔNG nạp bù TimeSystem cho khách sạn đã tạo trước (không viết script nạp bù).
4. Mở từ menu «Ngày hệ thống»; hoãn chip đầu trang. Quyền chỉ đọc: NightAudit/Index (và Detail nếu endpoint cần) — KHÔNG seed Edit / Delete / Export / CloseDay / ReopenDay / SetDate đợt này.
5. Prompt module giữ trạng thái chưa xong (MỘT PHẦN) cho tới đợt 2.
- Quy ước dự án: đọc `_contracts/_architecture/_session/conventions.md` (H1: entity có `HotelId` ⇒ `IHotelScoped` + `HotelScopedRepository`; không `[CategorySql]` / cache danh mục cho entity theo khách sạn).
- Giao diện đã duyệt theo từng chức năng (mục Giao diện); chỗ trái quy tắc mới thêm thì theo quy tắc.
```
