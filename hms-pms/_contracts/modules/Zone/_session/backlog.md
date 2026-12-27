# Backlog — Zone

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

`[→]` = việc theo dõi ở nơi khác: sổ của module chủ, hoặc nhóm đề nghị lõi ở [de-nghi-loi.md](../../../_plan/de-nghi-loi.md).

- [ ] **Lối «Ngừng sử dụng các phòng của khu vực» (R-02-02-12)** — chưa có — VIBE / SPEC — BE + FE. Phần tab «Khu vực» trong hộp khách sạn: theo dõi ở sổ Hotel, mục F-02-14 + F-02-15.
- [x] **FE khu vực (`features/main/zone`)** — gen-module — FE: bước `/fe-developer` của `/gen-module 08`; kèm nhánh mã `HOTEL_ACCESS_DENIED` / `HOTEL_NOT_ASSIGNED` / `HOTEL_RESOLVE_FAILED` ở FE (README H1 «Việc FE»; lõi chưa có nhánh — đã `_pending`).
- [x] **LÕI (điều phối nộp `_pending` sau xác minh):** `ExcelImportService.Convert` — enum nền `byte` + ô SỐ ném `ArgumentException` (`Enum.IsDefined(Type, int)`) ⇒ «giá trị không hợp lệ»; workaround ở `ZoneImportService.ResolveType`. `CatalogImportBase.WithDuplicateCheck` nay dùng được cho cột UNIQUE THEO KHÁCH SẠN nhờ repository có phạm vi (ghi lại để sửa chú thích lõi «chỉ cho cột UNIQUE TOÀN BẢNG»).
- [ ] **Kiểm trên SQL Server thật + pipeline MVC thật** — FIX: `CountByZoneAsync` (GROUP BY + `COUNT(CASE …)`), bộ lọc 403 / 400 của `HotelScopeViolationFilter`; mới chạy SQLite in-memory.
- [x] **Danh sách tham chiếu DC-12 (QP-5)** — SPEC: hàm đếm biết cứng hai tham chiếu `Floor.ZoneId`, `Room.ZoneId`; khi có bảng khác mang `ZoneId` thì thêm MỘT khối ở `ZoneService.CountReferenceItemsAsync`. ⟶ ĐÓNG 2026-12-27 (A-238 mục 3): vẫn khai tại chỗ nhưng nay có test canh `Architecture/CatalogReferenceColumnsTests.cs` — cột mới trỏ về danh mục mà quên khai thì test đỏ.
- [ ] FE: hộp Sửa còn khối `g-field__note--warn` viết tay, chưa dùng `titleParams` cho hộp M4. Phần BE (`ListStandard` / `ChangeLogText`) đã xong · VIBE · FE
- Đóng 2026-11-22: mục FE đã sinh; mục LÕI `ExcelImportService.Convert` (enum nền `byte` + ô số) đã sửa ở lõi (`_pending/_done`) — nhánh số của `Resolver` riêng của module còn lại là nợ nhỏ, bỏ khi dev chạy `/vibe`.
