# Backlog — Hotel

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

- [ ] **F-02-14 + F-02-15 (phần 2) và tab 2–7 của hộp khách sạn** — VIBE / SPEC — BE + FE: làm khi #8–#17 có mã; mỗi module sau thêm tab của mình (MỘT dòng ở `getter tabs` của `hotel-edit.component.ts`, có khoá).
- [ ] **Nợ UI/UX M2 / M3** — VIBE — FE: `/ui-design Hotel --tra-no` (gộp lô với danh mục cấp khách sạn); khi đó xử lý bố cục wide / accordion, ghi chú `.g-field__note--float` (rv FE #13), pill cạnh tiêu đề.
- [ ] **Đo hiệu năng DC-12** — FIX — BE: 2 lần quét `UNION ALL` 70 bảng mỗi lần Ngừng sử dụng (FE + Sửa), `CommandTimeout` mặc định; đo trên SQL Server thật (rv BE F10).
- [ ] **Nhãn 70 bảng DC-12** — VIBE — FE: `hotel.refTable.<TableName>` đang thiếu ⇒ hiện nguyên tên bảng (D5).
- [ ] **Sửa là PUT thay toàn phần** — SPEC — BE: gọi thẳng API bỏ trường thì ghi về mặc định / NULL (rv BE F6); UI luôn gửi đủ; cân nhắc PATCH hoặc kiểm đủ trường.
- [ ] **Đọc chéo số đếm / mức thuế phí khách sạn khác** — LÕI / H1 — nợ A-84 vòng 3 mục 6a; `Hotel/Index` đọc mọi khách sạn (rv BE F8).
- [ ] **LÕI (đã báo `_pending`):** `error.interceptor` thiếu mã `HOTEL_*` · validator khoảng có câu · `confirmWithNote` ở lớp nền · `IsUniqueViolation` nhận SQLite · `AddRoleDbContextFactory<T>` · `ct-field` thiếu type `time` / hook select-api.

- [ ] **Đồng bộ spec Hotel sau UI đợt C (2026-11-22)** — SPEC — `screens.yaml` M2 / M3 · `PRD.md` §Màn hình · `ui-design.md` §2.1 / §2.2: `dialog-xl` + footer chuẩn (Đóng · Thêm khách sạn / Lưu & đóng), M3 KHÔNG còn `multi-tab-dialog` (một thân, không tab), dải tóm tắt bỏ «Kết nối kênh bán»; chạy `/vibe` → `spec-update` (+ `screens-check`).
- [ ] **Logo khách sạn — hợp đồng tải ảnh đơn qua File API** — SPEC / VIBE — BE + FE: hiện ô «Logo» là ô đường dẫn (≤ 200 ký tự, «Tải ảnh lên chưa có ở lượt này»); chọn `ct-upload-file-alt` + endpoint File API nào (câu hỏi dev) — tách khỏi `_pending` fe-form-lon (nghiệp vụ module, 2026-11-22).
- [ ] **Chuyển Hotel sang control lõi mới (Platform 2.33.0 đợt 2) sau khi dev xem bằng mắt** — VIBE — FE: bỏ `timeError` / ghi chú lỗi giờ tự viết và nhánh `codeError` (lõi: `ct-time` tự hiện lỗi; `ct-select-for-api [errorText]`); `ct-field [note] noteMode="normal|warn"` thay ~29 cụm `div.g-field` + `p`; `g-form-sections` thay `g-section-accordion`; `this.confirmWithNote(…)` thay `BatchConfirmDialogComponent` tay ở `openChannelSyncConfirm`; `kindMode="warn"` cho email / điện thoại / MST (R-02-01-7, 8); xem `fe-patterns.md` §B27.
