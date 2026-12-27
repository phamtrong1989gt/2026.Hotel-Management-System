# Backlog — TaxAndServiceCharge

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

`[→]` = việc theo dõi ở nơi khác: sổ của module chủ, hoặc nhóm đề nghị lõi ở [de-nghi-loi.md](../../../_plan/de-nghi-loi.md).

- [ ] **Xem mắt FE** — còn: ô Mức đổi kiểu khi đổi Loại, khoá ba ô của dòng «Mặc định của khách sạn». Danh sách và hộp Thêm đã mở thật 25/12/2026 (`.local/review-20261225/snap/e-gia-dich-vu/muc-thue-phi*.jpg`) · FIX · FE
- [ ] **Kiểm trên SQL Server thật + pipeline MVC thật** — FIX — BE: so sánh `decimal(5,3)` ở `AnyAsync` (trùng cặp) và `CountByKeyAsync`; bộ lọc 403 / 400 của `HotelScopeViolationFilter`; mới chạy SQLite in-memory.
- [→] **LÕI (điều phối nộp `_pending` sau xác minh)** — `CatalogImportBase.WithDuplicateCheck` chỉ nhận MỘT cột chuỗi: UNIQUE theo CẶP cột (Loại, Mức) phải tự kiểm ở… ⟶ chờ lõi: nhóm 9 ở `_contracts/_plan/de-nghi-loi.md`.
- [ ] **Nhật ký thao tác hàng loạt** — SPEC — một dòng tổng kết (executor) thay vì từng dòng (A-67) — chờ coder chốt (decisions #8).
- [ ] **Công thức thuế phí MOD-08** — SPEC: R-02-13-16 — module này chỉ lưu danh sách mức; công thức làm ở MOD-08.
- [ ] **PMS chuyển sang dùng:** nhập Excel cột Mức — lõi đã có `CellResolver` + `ImportCell` giữ kiểu số của ô từ 7.1.0; bỏ bản sao `NormalizeNumber` và luật từ chối chữ tự viết ở module · VIBE · BE
