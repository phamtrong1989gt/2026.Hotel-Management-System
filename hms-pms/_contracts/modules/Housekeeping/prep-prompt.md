# prep-prompt — Housekeeping (dev chốt 2026-12-01, A-117)

> Ráp ở Bước 1 của `/gen-module 30` từ: prompt `_plan/prompts/30-Housekeeping.md`, chức năng `F-05-03` (đã `[dev duyệt 2026-11-21]`), `_architecture/sql-table/*.sql`, `16_NEW_BusinessFlow.md` (K65, K66, K67), decisions A-81, A-117.

```
Module: Housekeeping   (moduleName: Main; spec = thư mục = controller = Housekeeping; route api/main/Housekeeping; FE features/main/housekeeping) — module KHÔNG sở hữu bảng (ghi các cột buồng phòng của Room)
Các bảng liên quan:
- Room → (doc-ghi: CHỈ các cột buồng phòng — trạng thái, ghi chú, HousekeepingUpdatedAt…; model + repository ĐÃ CÓ, chỉ thêm hàm; KHÔNG đổi cột / EF)
- BatchOperation, BatchOperationItem → (doc-ghi, CHƯA CÓ ⇒ TỰ TẠO model + EF + repository + DbSet + DI theo sql-table — bảng DÙNG CHUNG cho lô của các module sau; IHotelScoped)
- CommandRequest → (external, RequestId)
- AdvancedNote, Floor, Hotel, ReservationRoom, … → (lookup, chỉ đọc)

── MÀN HÌNH ── (F-05-03 Giao diện, [dev duyệt 2026-11-21]) M1 hộp cập nhật buồng phòng (dialog-md) · M2 đổi nhanh (chế độ gọn, màn nhỏ) · M3 hộp đặt trạng thái cho nhiều phòng (lô, dialog-xl) · M4 xác nhận tiếp tục lô. Màn xem: không có (thao tác trên lưới phòng). Điểm vào: màn/lưới phòng theo mục Giao diện (route riêng `housekeeping` nếu đặc tả cần lưới riêng).

── RULE ── F-05-03: mọi hàng R-05-03-*, «Ngoại lệ & mã lỗi», «Tác động bảng», K65 (cập nhật tay), K66 / K67 (tự đặt Dirty).

DEV CHỐT (A-117)
1. Phạm vi = F-05-03 trọn. Xong thì prompt 30 đổi `da-sinh` (phần tự động chưa có nguồn sự kiện thì ghi backlog — xem 3).
2. Năm trạng thái Dirty · Cleaning · Clean · Inspected · DoNotDisturb (OQ-M05-012: thiết kế mới, không giữ màn cũ; OQ-M05-023: có DoNotDisturb «Không làm phiền»). OQ-M05-024: đổi riêng ghi chú KHÔNG đổi HousekeepingUpdatedAt. OQ-M05-041: Mở lại ngày KHÔNG hoàn tác phòng đã đặt Dirty.
3. Tự đặt Dirty (Check-out, phòng cũ sau đổi phòng, đóng ngày khi CF-27 bật; trả trạng thái khi hoàn tác Check-out): Housekeeping CHỈ THÊM bên nhận sự kiện (`IEventPublisher` đồng bộ trong tiến trình) cho các sự kiện mà #28 / #24 phát. #28 đợt 2 (Check-out, đổi phòng) và #24 đợt 2 (đóng ngày) ĐANG CHẠY SONG SONG: KHÔNG sửa tệp của họ; nếu sự kiện chưa được phát / chưa có lớp sự kiện thì để chỗ cắm + test bỏ qua có lý do + backlog (điều phối nối lại khi hai chuỗi kia xong).
4. Lô nhiều phòng: BatchOperation / BatchOperationItem (tạo model); thực hiện theo mẫu lô F-02-05 / đặc tả (từng dòng, kết quả từng dòng, tiếp tục lô).
5. Quyền: `Housekeeping/Index` · `Update` (theo tệp luồng §3; tự động không cần quyền người dùng); script `2026-12-01_sso-105_housekeeping.sql`, menu «Nghiệp vụ ▸ Lễ tân ▸ Buồng phòng», route `housekeeping`; KHÔNG cấp quyền. Không Xuất / Nhập Excel.
6. Test hành vi + đột biến: chuyển trạng thái hợp lệ / không hợp lệ, ghi chú không đổi mốc thời gian, lô (một dòng lỗi không phá lô, tiếp tục lô, RequestId lô), IDOR khách sạn khác, RequestId / ERR-DUP / ERR-STATE, bên nhận sự kiện (nếu có nguồn).
7. Một lượt `pt-dev` (`spec,be,fe`), một review.
8. Không thêm màn / tính năng nào khác.
```
- Mẫu: Room (#11), RoomBlock (#12) cho lưới phòng; lô: tìm mẫu lô có sẵn (`code-find.mjs "BatchOperation|batchActions"`); `module-outline.mjs Room`.
