---
module: NotificationRule
project: PMS          # App.Modules.PMS
feModule: main        # features/main/notification-rule
# scope = glob (từ gốc 1.DzonAI) của DẤU VÂN TAY fp — chuẩn §4. Luôn loại: _session/**, logs/**, bin/**, obj/**, node_modules/**. Dòng bắt đầu `!` = glob LOẠI TRỪ (vd tệp tên ghép của module khác lọt vào `*{M}*`)
scope:
  - _contracts/_architecture/sql-table/NotificationRule.sql
  - _contracts/modules/NotificationRule/**
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*NotificationRule*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/ENotificationLeadUnit.cs
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/NotificationRule/**
  - src/Apps/PMS/FE/src/app/features/main/notification-rule/**
  - src/Apps/PMS/FE/scripts/tests/notification-rule*
  - src/Apps/PMS/scripts/sql/*notification-rule*
  - src/Apps/PMS/scripts/sql/*seed-quy-tac-thong-bao*
---

# Context — NotificationRule

## Ý nghĩa module

Quy tắc thông báo (MOD-14 · F-14-02, module #43, ĐỢT 1 — A-102) THEO KHÁCH SẠN cho Quản trị viên: với từng loại thông báo (14 loại) và kênh (Email / SMS / Internal) chọn mẫu dùng (mẫu của #42), bốn loại mốc nhắc có thêm số nhắc trước (`LeadOffset`) và giờ gửi (`SendAtTime`). Xem, thêm, sửa, xoá, Bật / Tắt / Xoá hàng loạt; cảnh báo chu kỳ quét (R-14-02-9) và thiếu điện thoại / email (R-14-02-18) đòi xác nhận một lần (`ConfirmWarnings`). KHÔNG xử lý sự kiện, KHÔNG gửi (R-14-02-31…71 để đợt 2), KHÔNG Xuất / Nhập Excel. 17 quy tắc mặc định nạp bằng script SQL.

## Đã sinh và đã vibe

| Lớp | Sinh bởi bộ sinh | Thêm bằng vibe |
|---|---|---|
| Spec | PRD · module · model · api · screens (11 action, 2 màn + 2 xác nhận) · _session | — |
| BE | `NotificationRuleService` (+ Read / Batch / Helpers), `NotificationRuleRules` (hàm thuần), `NotificationRuleController` (11 endpoint), Command ×6, DTO ×3, `ENotificationLeadUnit`, hàm `CountByIsActiveAsync` + `[SearchDefaultSort]` thêm vào model / repository của #42 | — |
| FE | `features/main/notification-rule` (danh sách, hộp thêm / sửa, hàm thuần, i18n vi / en) | — |
| Test | BE 84 ca (Rules · Write · Batch · Isolation · Permission · SeedScript); FE node 22 ca (form.util 13 · wiring 9) | — |
| SQL | `2026-11-29_sso-093_notification-rule.sql` (SSO) · `2026-11-29_seed-quy-tac-thong-bao-theo-khach-san.sql` (CSDL nghiệp vụ) — CHỈ VIẾT, điều phối chạy | — |

## Điểm nối dùng chung đã sửa

- `src/Apps/PMS/BE/Modules/App.Modules.PMS/PmsModule.cs`: thêm 1 dòng `services.AddRoleService<INotificationRuleService, NotificationRuleService>(...)` (sau khối #44); repository `INotificationRuleRepository` + mẫu + tham số + khách sạn dùng đăng ký sẵn (luật B2).
- `src/Apps/PMS/BE/Modules/App.Modules.PMS/Application/PmsMappingProfile.cs`: thêm khối `NotificationRule → NotificationRuleDTO`.
- `src/Apps/PMS/FE/src/app/features/main/main.routes.ts`: route `notification-rule`.
- `src/Apps/PMS/scripts/sql/README.md`: hai dòng cho hai script mới.
- Model / repository của #42 (`Domain/NotificationRule.cs`, `Persistence/INotificationRuleRepository.cs`, `NotificationRuleRepository.cs`): chỉ THÊM `[SearchDefaultSort]` và `CountByIsActiveAsync`, không đổi chữ ký có sẵn (#42, #44 vẫn xanh).
- `FE/src/assets/i18n-platform/{vi,en}.json`: sinh lại bằng `npm run i18n:build`.

## Việc còn mở

- Đợt 2 (R-14-02-31…71): xử lý sự kiện, người nhận, đồng ý, `NotificationBatchItem`, gộp lô — chờ #28, #34, #45 và hộp sự kiện của lõi (A-55). Prompt giữ `chua-sinh`.
- Khách sạn mới tự nạp 17 quy tắc (EV-18, R-14-02-22, -23) — HOÃN (A-101).
- UI/UX M2 HOÃN (xem `../ui-debt.md`).
- Điều phối chạy 2 script SQL (xem `decisions.md`, README scripts/sql).
