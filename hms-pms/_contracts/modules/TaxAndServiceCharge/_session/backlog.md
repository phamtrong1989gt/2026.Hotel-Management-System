# Backlog — TaxAndServiceCharge

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

- [ ] **Xem mắt FE trên trình duyệt** — FIX — FE: ô Mức đổi kiểu (select ↔ money) khi đổi Loại, khoá ba ô + pill «Mặc định của khách sạn», icon pill cột Loại (`receipt_long` · `room_service` chưa kiểm).
- [ ] **Kiểm trên SQL Server thật + pipeline MVC thật** — FIX — BE: so sánh `decimal(5,3)` ở `AnyAsync` (trùng cặp) và `CountByKeyAsync`; bộ lọc 403 / 400 của `HotelScopeViolationFilter`; mới chạy SQLite in-memory.
- [ ] **LÕI (điều phối nộp `_pending` sau xác minh)** — `CatalogImportBase.WithDuplicateCheck` chỉ nhận MỘT cột chuỗi: UNIQUE theo CẶP cột (Loại, Mức) phải tự kiểm ở `BuildImportSpec(dryRun)` (RD-76-OPTOUT + resolver hai cột; cần cờ `DefaultValue` làm dấu để resolver chạy cả ô trống) — đề xuất hàm khung nhận nhiều cột.
- [ ] **Nhật ký thao tác hàng loạt** — SPEC — một dòng tổng kết (executor) thay vì từng dòng (A-67) — chờ coder chốt (decisions #8).
- [ ] **Công thức thuế phí MOD-08** — SPEC: R-02-13-16 — module này chỉ lưu danh sách mức; công thức làm ở MOD-08.
- [ ] **LÕI (điều phối đã mở `_pending` «nhap-excel-resolver-chi-nhan-chu…»)** — LÕI: `ImportColumn.Resolver` chỉ nhận CHỮ hiển thị của ô nên cột có Resolver mất bảo vệ «dùng giá trị SỐ» của `ExcelImportService.Convert` (R4e-m2). Module #17 giảm nhẹ ở phía module: bản sao `NormalizeNumber` + từ chối ô có «%» + từ chối chữ dạng «một dấu + đúng 3 chữ số» (ô SỐ `0.000` hiện «0,100» ⇒ 100) ở CẢ HAI lượt; khi lõi cho resolver thấy giá trị SỐ thì bỏ hai quy tắc từ chối và dùng giá trị số. KHÔNG sửa lõi / `_bmad` ở lượt module.
