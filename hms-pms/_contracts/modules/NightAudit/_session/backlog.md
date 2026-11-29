# Backlog — NightAudit

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

- [ ] Đợt 2: F-11-02…06 (đóng ngày, mở lại, nhật ký, sửa ngày, rà soát) — SPEC + BE + FE.
- [ ] Chip ngày hệ thống ở thanh đầu ứng dụng (UI-11-01-1, hoãn theo DEV CHỐT 4) — LÕI FE nếu khung chưa có điểm gắn.
- [ ] Spec Hotel (#7) PRD §9.3 / §10 còn ghi «H3 chỉ ghi log, chưa bên nhận» — đồng bộ bằng `/spec-update` của module Hotel (không sửa từ lượt này).
- [x] (review vòng một M2) Hồ sơ H1b đã theo mã (2026-11-26): `A-95`, `A-86` trỏ sang, `conventions.md` §3, README module · dev chốt.
- [ ] (review vòng một M6; ngoại lệ A-96, dev chốt 2026-11-26) `RoomBlockService` (#12) + `ServiceService` (#15) đọc thẳng `ITimeSystemRepository` — chuyển sang `ITimeSystemView` (R-11-01-18) bằng `/vibe` của module chủ · VIBE · BE.
- [ ] Quy tắc ngày bắt đầu (đổi UTC+7, cận 2000-01-01, hôm nay + 1) khai ở HAI nơi: `NightAuditDateRules` và `HotelService.Validation` (#7) — gom một nơi khi sửa #7 · VIBE · BE.
- [ ] Hai câu của F-11-01 lệch nhau khi chưa có dòng: R-11-01-17 «các ô còn lại để trống» ↔ mục Giao diện M1 «thay toàn bộ thân bằng g-empty-state (các ô không hiện)». Mã theo mục Giao diện — sửa tệp chức năng · SPEC.
- [ ] Kiểu ngày ở model FE: `businessDate` / `clockDate` khai `string` — lý do: giá trị chạy thật là chuỗi ISO, hiển thị qua `ct-info` `type: date`, cùng cách `room-block.model.ts` / `partner.model.ts`; `type-mapping.yaml` (DateTime → `Date`) và đa số model khác khai `Date` — dev chốt có gom về một kiểu không · FIX · FE.
- [x] Chú thích «hai repository» ở `WarehouseRepository.cs`, `TaxAndServiceChargeRepository.cs`, `TestSoftDeleteRepository.cs` đã sửa (2026-11-26).
