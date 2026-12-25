# Backlog — Warehouse

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

- [x] **BE khuôn module (bước `/developer` của `/gen-module 14`)** — gen-module — BE: dịch vụ + controller 11 endpoint + DTO / lệnh; model / EF / repository `StockCount` · `StockMovement` · `StockTransfer` · `TransactionItem` (chỉ để đếm); hai hàm đọc THÊM vào `IServiceRepository` (`CountByWarehouseAsync` + ≤ 10 mã dịch vụ đang dùng làm kho xuất); script SSO `sso-071`.
- [x] **FE kho (`features/main/warehouse`)** — gen-module — FE: bước `/fe-developer`; kèm nhánh mã `HOTEL_*` ở FE (README H1 «Việc FE»).
- [ ] **Hộp «Danh mục kho» nhúng tab 7 của hộp khách sạn** — VIBE / SPEC — FE: làm ở «phần 2» của Hotel (#7); dev chốt 2026-11-22 KHÔNG làm lượt này (M1 là màn lưới riêng).
- [ ] **Ô chọn kho cho Dịch vụ (#15) / MOD-08 / MOD-12 (VW-07, R-02-16-16)** — SPEC — BE + FE: API có phạm vi (ẩn kho Ngừng sử dụng khi tạo mới; ô Kho nguồn của Chuyển kho vẫn liệt kê kho đã ngừng kèm «(đã ngừng)») — làm ở module dùng.
- [ ] **Dự phòng tạo Kho chính khi lưu sản phẩm `UseWarehouse` ở khách sạn chưa có kho (R-02-16-7)** — SPEC — BE: việc của module Sản phẩm (F-02-11), không ở module này.
- [ ] **Viết lại hai hàm đọc của `ServiceRepository` bằng `ScopedQueryAsync`** — VIBE — BE: khi #15 Service thành `IHotelScoped`.
- [ ] **Danh sách tham chiếu DC-12 (QP-5)** — SPEC: hàm đếm biết cứng năm tham chiếu; khi có bảng khác mang `WarehouseId` thì thêm MỘT khối ở dịch vụ.
- [ ] **LÕI (điều phối nộp sau xác minh):** (1) preset `Activate` / `Deactivate` gắn cứng cột `Status` enum, không nhận cột bool tên khác (vd `IsActive`); (2) SLS thiếu khoá khoá-ô / pill theo dữ liệu dòng (`lockedWhen` — ca thứ 2 sau ServiceType #13). — **Kết quả Bước 6 (2026-11-22):** đã báo `_pending` cho (1) preset `Activate` / `Deactivate` gắn cột `Status` enum (9/9 module PMS cột bool tự khai tầng 3) và (2) ca gặp thêm của khoá SLS theo dữ liệu dòng (`lockedWhen`); `count-confirm` lọc dòng đếm 0 ⇒ `_pending` (noise, chờ dev trả lời có cần hộp cho Kho chính 0 tham chiếu không); **KHÔNG báo** (đã xác minh): `ListStandard.ValidateSortBy` nhiều cột — đúng thiết kế (doc `ListStandard.cs:37-42`, FE chỉ gửi một cột); `TWIN_MIN_SHARED = 40` — ngưỡng cố ý, Warehouse không có module song sinh.
- [x] **Chú thích xml `Domain/Warehouse.cs`** — FIX nhỏ — BE: câu «bảng DO MODULE KHÁC SỞ HỮU … sinh sau» đã lỗi thời khi module này ra mã (chỉ chú thích, không đổi hành vi).
- [ ] **XEM BẰNG MẮT (chưa ai mở trình duyệt):** màn danh sách + hộp M2 + hộp M3 / M4 / M6; mọi điều «CHƯA thấy bằng mắt» ở `logs`/báo cáo FE chốt ở đây · VIBE · FE
- [ ] **Chờ dev chọn:** nhãn nút hộp M4 chưa thống nhất giữa các module (Zone / ServiceType «Xác nhận / Từ chối» ↔ Floor / RoomType «Ngừng sử dụng / Huỷ») — chọn MỘT rồi sửa các module lệch · SPEC · FE
- [ ] **Sửa chữ spec:** câu báo trùng Mã / Tên là câu CỦA LÕI («{nhãn} 'X' đã tồn tại», khoá trường `Code` / `Name`) — sửa PRD / tệp chức năng cho khớp thay vì câu rút gọn · SPEC · spec
- [ ] **TEST thêm (review BE minor 1 / 2 / 6):** Sửa kho CÓ bản ghi với Mã / Tên rỗng hoặc quá dài (`WarehouseService.cs:209`); hàng chéo khách sạn mới nạp cho 2 / 5 bảng đếm + điều kiện From ≠ To (`StockTransferRepository.cs:43`); ba nhánh `catch` unique / concurrency chưa có ca đua · VIBE · BE test
- [ ] **Quyền `Detail` đăng ký nhưng không dùng** (`scripts/sql/2026-11-22_sso-071_warehouse.sql:88`) — bỏ khỏi script hoặc gắn vào action đọc chi tiết · SPEC · BE
- [ ] **Hàng loạt xin ≤ 10 mã dịch vụ cho MỖI kho bị chặn = 1 + N truy vấn** (decisions #22, chấp nhận) — gộp thành một truy vấn khi số kho lô lớn · VIBE · BE
- [ ] **Sửa chữ PRD §9.17 / F-02-16:** hộp M6 KHÔNG hiện khi chỉ có Kho chính (0 tham chiếu) — helper lõi lọc dòng đếm 0, máy chủ vẫn chặn ở bảng kết quả (D1, dev chấp nhận) · SPEC · spec
- [ ] (review UX 2026-12-24) Hàm `deleteBlockedList` có 3 bản sao (warehouse / measure-unit / product) vì không sửa được `features/shared` — nên gom về shared hoặc cho `count-confirm` của lõi nhận nhãn loại · LÕI · FE.
