# prep-prompt — Stock (dev chốt 2026-12-01, A-118)

> Ráp ở Bước 1 của `/gen-module 38-Stock` từ prompt `_plan/prompts/38-Stock-*.md`, các chức năng trong prompt (đã `[dev duyệt 2026-11-21]`), `_architecture/sql-table/*.sql`, `16_NEW_BusinessFlow.md` §3, decisions A-118.

```
Module: Stock (moduleName Main; spec = thư mục = controller = Stock; route api/main/Stock; FE features/main/stock)
Bảng: StockMovement (+ bảng sở hữu theo prompt) → dùng lại nếu đã có; StockSetting → TỰ TẠO; Product, Warehouse, Transaction (qua Folio) … → chỉ đọc.
MÀN: M1 tồn kho · M2 sổ biến động · M3 xem một dòng · M4 nhập kho · M5 đối soát dòng kho tự sinh · M6 chi tiết dòng kho · M7 kiểm toàn vẹn kho · M8 chi tiết vướng.
DEV CHỐT (A-118)
1. Phạm vi F-12-01, 02, 03, 05 (F-12-04, 06 thuộc #39).
2. Ghi kho tự động khi Folio bán sản phẩm bật kho: THÊM bên nhận sự kiện / interface hẹp phía Folio (điểm nối, SHARED_FILES, giữ khoá tệp) — KHÔNG đổi logic tiền, khoá, ca của Folio; huỷ / điều chỉnh giao dịch bán ⇒ dòng kho đảo theo đặc tả.
3. Không Nhập Excel; Xuất Excel theo đặc tả (quyền Export nếu có).
4. Quyền Stock/Index · Detail · Receive (+ Export); script 2026-12-01_sso-106_stock.sql, menu «Nghiệp vụ ▸ Kho» (theo menu.md), KHÔNG cấp quyền.
5. Test hành vi + đột biến: tồn sau nhập / bán / huỷ, đối soát phát hiện lệch, IDOR khách sạn khác, RequestId.
6. Hai lượt pt-dev nếu > 15 endpoint hoặc > 3 màn (spec,be rồi fe), một review.
```
- Quy ước dự án: conventions.md (H1, RequireSameHotelAsync, không UpdateWhereAsync / ExecuteUpdate). Bài học: lessons.md (#3 đột biến trên bản sao NGOÀI cây git, #13, #18, #22, #24, #25, #26, #29).
