---
module: NotificationTemplate
project: PMS          # App.Modules.PMS
feModule: main        # features/main/notification-template
# scope = glob (từ gốc 1.DzonAI) của DẤU VÂN TAY fp — chuẩn §4. Luôn loại: _session/**, logs/**, bin/**, obj/**, node_modules/**. Dòng bắt đầu `!` = glob LOẠI TRỪ (vd tệp tên ghép của module khác lọt vào `*{M}*`)
# (Khối dưới chỉ là MẪU: `module-session-tool init` GHI ĐÈ bằng scope sinh từ tên module + mọi entity trong model.yaml. Tệp dùng chung / DTO tên riêng thêm tay; kiểm: `scope-gaps`.)
scope:
  - _contracts/_architecture/sql-table/NotificationTemplate.sql
  - src/Apps/PMS/scripts/sql/2026-11-29_thong-bao-mau-quy-tac-theo-khach-san.sql
  - _contracts/modules/NotificationTemplate/**
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*NotificationTemplate*
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/NotificationTemplate/**
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*NotificationTrigger*.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*NotificationVariable*.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/NotificationChannelRuleDTO.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*NotificationRule*.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/NotificationLogRepository.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/INotificationLogRepository.cs
  - src/Apps/PMS/FE/scripts/tests/notification-template*
  - src/Apps/PMS/scripts/sql/*seed-mau-thong-bao*
  - src/Apps/PMS/FE/src/app/features/main/notification-template/**
  - src/Apps/PMS/scripts/sql/*notification-template*
---

# Context — NotificationTemplate

## Ý nghĩa module

Mẫu nội dung thông báo (tiêu đề + nội dung có biến `{{Tên}}`) của khách sạn đang mở, cho 14 loại thông báo × kênh Email / SMS / Internal, cho Quản trị viên — MOD-14 · F-14-01, module #42, THEO KHÁCH SẠN (H1, A-101). Thêm / sửa (kiểm `RowVersion`) / xoá có chặn / xem trước bằng giá trị cố định / Bật · Tắt · Xoá hàng loạt; KHÔNG Xuất / Nhập Excel; KHÔNG gửi (#45). Danh mục loại + biến cố định ở mã (`NotificationTriggerCatalog`, `NotificationVariables`); bộ kiểm / dựng chữ là hàm thuần (`NotificationTemplateRules`, `NotificationTemplateRenderer`) để #43 / #45 dùng lại. Nguồn: PRD.md §0 + §12, F-14-01, prep-prompt.md.

## Đã sinh và đã vibe

| Lớp | Sinh bởi bộ sinh | Thêm bằng vibe |
|---|---|---|
| Spec | PRD.md + module / model / api / screens.yaml + prep-prompt.md, 2026-11-29 (13 action; 2 màn + 4 extraScreens; không flow.md) | — |
| BE | pt-dev 2026-11-29: entity + enum + danh mục + repository, `NotificationTemplateService` (partial .cs / .Read / .Batch / .Helpers), controller 13 endpoint, bộ kiểm / dựng thuần; model + repository `NotificationRule` (bảng của #43); hàm đếm theo mẫu ở repository Rule + Log; script sso-091 + seed 17 mẫu | — |
| FE | pt-dev 2026-11-29: `features/main/notification-template` (model · service · form.util · danh sách · hộp sửa · hộp xem trước · i18n vi / en) + route `notification-template` | — |
| Test | BE `Modules/NotificationTemplate/` (quyền, cô lập khách sạn, hàng loạt, ghi, bộ kiểm thuần, script nạp) + FE `scripts/tests/notification-template-*.test.mjs` | — |

## Điểm nối dùng chung đã sửa

2026-11-29 (chỉ THÊM, giữ khoá tab-lock): `PmsModule.cs` (đăng ký repository `NotificationRule`; repository + dịch vụ mẫu) · `Persistence/IPmsDbContext.cs` (2 `DbSet`) · `Application/PmsMappingProfile.cs` (khối «NotificationTemplate») · README module PMS + README test · `FE/src/app/features/main/main.routes.ts` (khối «module 42») · `scripts/sql/README.md` (2 dòng). `NotificationLogRepository` / `INotificationLogRepository` (của #20) THÊM `CountByTemplateAsync`. Không sửa `OperationalContext` / host.

## Việc còn mở

- Chạy tay (điều phối / dev): script sso-091 (CSDL SSO) + seed mẫu (CSDL nghiệp vụ) + cấp quyền.
- Nợ UI/UX M2 (A-101 HOÃN) — `ui-debt.md` do điều phối tạo.
- Khách sạn mới chưa tự có mẫu (A-101: làm sau) — backlog.md.
