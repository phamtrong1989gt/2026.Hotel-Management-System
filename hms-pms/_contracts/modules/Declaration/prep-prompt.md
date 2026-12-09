# prep-prompt — Declaration (dev chốt 2026-12-01, A-120)

> Ráp ở Bước 1 của `/gen-module 37-Declaration` từ prompt `_plan/prompts/37-Declaration-*.md`, các chức năng trong prompt (đã `[dev duyệt 2026-11-21]`), `_architecture/sql-table/*.sql`, `16_NEW_BusinessFlow.md` §3, decisions A-120.

```
Module: Declaration (moduleName Main; spec = thư mục = controller = Declaration; route api/main/Declaration; FE features/main/declaration)
Bảng: StayDeclaration (sở hữu, dùng lại nếu có), StayDeclarationHistory, StayDeclarationExport → TỰ TẠO; Reservation*, Customer, StayDeclarationSetting (#36), … → chỉ đọc.
MÀN: M1–M16 như prompt 37.
DEV CHỐT (A-120)
1. Phạm vi F-07-01, 02, 03, 04, 06, 07.
2. Xuất FILE khai báo theo định dạng đặc tả (không gửi thẳng cổng công an).
3. F-07-06 (dữ liệu cá nhân khi ẩn danh / gộp khách): để chỗ cắm (interface) + backlog, nối khi #20 đợt 2 xong — chuỗi #20 đang chạy song song, KHÔNG sửa tệp Customer.
4. Dữ liệu cá nhân: không vào nhật ký / dấu RequestId; quyền xem theo đặc tả.
5. Quyền Declaration/Index · Detail · Export · Confirm · Redeclare · ReportError · Retry; script 2026-12-01_sso-108_declaration.sql, menu theo menu.md, KHÔNG cấp quyền.
6. Test hành vi + đột biến: danh sách cần khai báo đúng, xuất / xác nhận / báo lỗi / khai lại / thử lại chuyển trạng thái đúng, quá hạn, IDOR, RequestId.
7. Hai lượt pt-dev (spec,be rồi fe), một review; màn phức tạp HOÃN UI/UX.
```
- Quy ước dự án: conventions.md (H1, RequireSameHotelAsync, không UpdateWhereAsync / ExecuteUpdate). Bài học: lessons.md (#3 đột biến trên bản sao NGOÀI cây git, #13, #18, #22, #24, #25, #26, #29).
