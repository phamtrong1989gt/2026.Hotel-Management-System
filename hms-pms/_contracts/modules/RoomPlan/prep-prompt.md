# prep-prompt — RoomPlan (dev chốt 2026-12-01, A-119)

> Ráp ở Bước 1 của `/gen-module 29-RoomPlan` từ prompt `_plan/prompts/29-RoomPlan-*.md`, các chức năng trong prompt (đã `[dev duyệt 2026-11-21]`), `_architecture/sql-table/*.sql`, `16_NEW_BusinessFlow.md` §3, decisions A-119.

```
Module: RoomPlan (moduleName Main; spec = thư mục = controller = RoomPlan; route api/main/RoomPlan; FE features/main/room-plan) — KHÔNG sở hữu bảng.
Bảng: Room, RoomType, Floor, Zone, RoomBlock, Reservation*, Transaction (qua Folio), … → chỉ đọc.
MÀN: M1 lịch phòng · M2 bảng phòng theo tầng · M3 chi tiết phòng · M4 chế độ gọn · M5 hộp tạo đơn từ sơ đồ phòng.
DEV CHỐT (A-119)
1. Phạm vi F-05-01, 02, 04.
2. Chỉ ĐỌC Reservation / Folio / Housekeeping qua repository / dịch vụ có sẵn (KHÔNG sửa tệp của các module đó; chuỗi #28, #30 có thể đang sửa).
3. Tạo đơn (F-05-04) GỌI dịch vụ tạo đơn của Reservation (#28) — không viết lại luật tạo đơn; thiếu đường gọi thì interface hẹp (điểm nối, giữ khoá tệp).
4. Lịch phòng (M1) HOÃN UI/UX: dùng control / lưới có sẵn của lõi, KHÔNG CSS riêng; ghi nợ.
5. Quyền RoomPlan/Index · CreateReservation; script 2026-12-01_sso-107_room-plan.sql, menu «Nghiệp vụ ▸ Lễ tân ▸ Sơ đồ phòng», KHÔNG cấp quyền. Không Excel.
6. Test: dữ liệu lịch đúng khách sạn, trạng thái phòng / đơn / buồng phòng đúng, tạo đơn qua dịch vụ #28, IDOR.
7. Hai lượt pt-dev (spec,be rồi fe), một review.
```
- Quy ước dự án: conventions.md (H1, RequireSameHotelAsync, không UpdateWhereAsync / ExecuteUpdate). Bài học: lessons.md (#3 đột biến trên bản sao NGOÀI cây git, #13, #18, #22, #24, #25, #26, #29).
