# Backlog — Warehouse

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

`[→]` = việc theo dõi ở nơi khác: sổ của module chủ, hoặc nhóm đề nghị lõi ở [de-nghi-loi.md](../../../_plan/de-nghi-loi.md).

- [x] **BE khuôn module (bước `/developer` của `/gen-module 14`)** — gen-module — BE: dịch vụ + controller 11 endpoint + DTO / lệnh; model / EF / repository `StockCount` · `StockMovement` · `StockTransfer` · `TransactionItem` (chỉ để đếm); hai hàm đọc THÊM vào `IServiceRepository` (`CountByWarehouseAsync` + ≤ 10 mã dịch vụ đang dùng làm kho xuất); script SSO `sso-071`.
- [x] **FE kho (`features/main/warehouse`)** — gen-module — FE: bước `/fe-developer`; kèm nhánh mã `HOTEL_*` ở FE (README H1 «Việc FE»).
- [→] **Hộp «Danh mục kho» nhúng tab 7 của hộp khách sạn** — VIBE / SPEC — FE: làm ở «phần 2» của Hotel (#7); dev chốt 2026-11-22 KHÔNG làm lượt này (M1 là màn lưới riêng). ⟶ theo dõi ở sổ Hotel, mục F-02-14 + F-02-15 (hộp khách sạn nay một thân, không tab; chờ dev quyết có còn làm không).
- [x] **Ô chọn kho cho Dịch vụ (#15) / MOD-08 / MOD-12 (VW-07, R-02-16-16)** — SPEC — BE + FE: API có phạm vi (ẩn kho Ngừng sử dụng khi tạo mới; ô Kho nguồn của Chuyển kho vẫn liệt kê kho đã ngừng kèm «(đã ngừng)») — làm ở module dùng. ⟶ ĐÓNG 2026-12-27 (A-238): ô chọn kho đã có ở module Dịch vụ và các màn kho (nhập, kiểm kê, chuyển kho).
- [ ] **Dự phòng tạo Kho chính khi lưu sản phẩm `UseWarehouse` ở khách sạn chưa có kho (R-02-16-7)** — SPEC — BE: việc của module Sản phẩm (F-02-11), không ở module này.
- [ ] **Viết lại hai hàm đọc của `ServiceRepository` bằng `ScopedQueryAsync`** — VIBE — BE: khi #15 Service thành `IHotelScoped`.
- [x] **Danh sách tham chiếu DC-12 (QP-5)** — SPEC: hàm đếm biết cứng năm tham chiếu; khi có bảng khác mang `WarehouseId` thì thêm MỘT khối ở dịch vụ. ⟶ ĐÓNG 2026-12-27 (A-238 mục 3): vẫn khai tại chỗ nhưng nay có test canh `Architecture/CatalogReferenceColumnsTests.cs` — cột mới trỏ về danh mục mà quên khai thì test đỏ.
- [ ] Lõi đã có preset `Activate` / `Deactivate` cho cột bool tên bất kỳ từ 23/11 (`field: IsActive`): PMS chuyển sang khai preset khi sinh lại. Còn thiếu ở lõi: khoá-ô / pill theo dữ liệu dòng trong `screens.yaml` (`lockedWhen`) — nhóm 12 ở `_contracts/_plan/de-nghi-loi.md` · LÕI
- [x] **Chú thích xml `Domain/Warehouse.cs`** — FIX nhỏ — BE: câu «bảng DO MODULE KHÁC SỞ HỮU … sinh sau» đã lỗi thời khi module này ra mã (chỉ chú thích, không đổi hành vi).
- [ ] **XEM BẰNG MẮT** — còn hộp xác nhận xoá / ngừng sử dụng (M3 / M4 / M6). Danh sách và hộp Thêm đã mở thật 25/12/2026 (`.local/review-20261225/snap/f-kho/kho*.jpg`) · VIBE · FE
- [→] **Chờ dev chọn:** nhãn nút hộp M4 chưa thống nhất giữa các module (Zone / ServiceType «Xác nhận / Từ chối» ↔ Floor / RoomType «Ngừng sử dụng / Huỷ») — chọn MỘT rồi sửa… ⟶ theo dõi ở sổ Floor, mục «nhãn nút hộp M4» (trùng).
- [→] **Sửa chữ spec:** câu báo trùng Mã / Tên là câu CỦA LÕI («{nhãn} 'X' đã tồn tại», khoá trường `Code` / `Name`) — sửa PRD / tệp chức năng cho khớp thay vì câu rút gọn… ⟶ theo dõi ở sổ Floor, mục «câu báo trùng Mã / Tên» (trùng).
- [ ] **TEST thêm (review BE minor 1 / 2 / 6):** Sửa kho CÓ bản ghi với Mã / Tên rỗng hoặc quá dài (`WarehouseService.cs:209`); hàng chéo khách sạn mới nạp cho 2 / 5 bảng đếm + điều kiện From ≠ To (`StockTransferRepository.cs:43`); ba nhánh `catch` unique / concurrency chưa có ca đua · VIBE · BE test
- [ ] **Quyền `Detail` đăng ký nhưng không dùng** (`scripts/sql/2026-11-22_sso-071_warehouse.sql:88`) — bỏ khỏi script hoặc gắn vào action đọc chi tiết · SPEC · BE
- [ ] **Hàng loạt xin ≤ 10 mã dịch vụ cho MỖI kho bị chặn = 1 + N truy vấn** (decisions #22, chấp nhận) — gộp thành một truy vấn khi số kho lô lớn · VIBE · BE
- [ ] **Sửa chữ PRD §9.17 / F-02-16:** hộp M6 KHÔNG hiện khi chỉ có Kho chính (0 tham chiếu) — helper lõi lọc dòng đếm 0, máy chủ vẫn chặn ở bảng kết quả (D1, dev chấp nhận) · SPEC · spec
- [→] (review UX 2026-12-24) Hàm `deleteBlockedList` có 3 bản sao (warehouse / measure-unit / product) vì không sửa được `features/shared` — nên gom về shared hoặc cho… ⟶ chờ lõi: nhóm 14 ở `_contracts/_plan/de-nghi-loi.md`.
