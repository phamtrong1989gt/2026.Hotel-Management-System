---
module: NotificationLog
project: PMS          # App.Modules.PMS
feModule: main        # features/main/notification-log
# scope = glob (từ gốc 1.DzonAI) của DẤU VÂN TAY fp — chuẩn §4. Luôn loại: _session/**, logs/**, bin/**, obj/**, node_modules/**. Dòng bắt đầu `!` = glob LOẠI TRỪ (vd tệp tên ghép của module khác lọt vào `*{M}*`)
# (Khối dưới chỉ là MẪU: `module-session-tool init` GHI ĐÈ bằng scope sinh từ tên module + mọi entity trong model.yaml. Tệp dùng chung / DTO tên riêng thêm tay; kiểm: `scope-gaps`.)
scope:
  - _contracts/modules/NotificationLog/**
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*NotificationLog*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*NotificationSend*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/NotificationContentBuilder.cs
  - src/Apps/PMS/FE/scripts/tests/notification-log-util.test.mjs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*NotificationCompose*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*NotificationDispatch*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*NotificationTargetReader*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*NotificationAlert*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*NotificationAddressMasker*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*NotificationSchedule*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*NotificationScan*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*NotificationMilestone*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*NotificationEventScope*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*NotificationBatchItem*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*NotificationReasonCodes*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*NotificationReasonOption*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*NotificationResend*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*NotificationRunNow*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*NotificationStockNegativeHandler*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*NotificationNightAudit*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*NotificationShiftClosedHandler*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*NotificationCustomer*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Domain/ENotificationLogStatus.cs
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/NotificationLog/**/*NotificationLog*
  - src/Apps/PMS/BE/App.Api.PMS/Export/NotificationLog/**
  - src/Apps/PMS/FE/src/app/features/main/notification-log/**
  - src/Apps/PMS/scripts/sql/*notification-log*
---

# Context — NotificationLog

## Ý nghĩa module

Khung gửi thông báo chung của MOD-14 (Email / SMS qua IMessageDispatcher của lõi, Internal cho cảnh báo) + nhật ký gửi CHỈ ghi thêm (F-14-04), quét nhắc theo lịch + Chạy ngay (F-14-05), cảnh báo vận hành nội bộ + huy hiệu theo người dùng (F-14-06). Theo khách sạn (H1). Lễ tân / quản lý xem nhật ký, gửi lại thư lỗi; quản lý theo dõi tác vụ và cảnh báo.

## Đã sinh và đã vibe

| Lớp | Sinh bởi bộ sinh | Thêm bằng vibe |
|---|---|---|
| Spec | PRD v1 · module · model · api (12 endpoint) · screens (6 màn + 2 confirm) · flow — gen #45 | — |
| BE | 3 entity + EF + repo mới, khung gửi (composer · gateway · sender · alert writer · masker · target reader), 7 bên nhận sự kiện, runner + BackgroundService, dịch vụ + controller 12 action — gen #45 | — |
| FE | 19 tệp: M1 list + chip · M2 chi tiết (Gửi lại M3 confirm lõi, M4 hộp tự dựng) · M5 ops-config-page + M6 · M7 list + huy hiệu + M8; hàng tab ba route con — gen #45 lượt 2 | — |
| Test | gate nối dây + bảng quyền (D-32: không test hành vi) | — |

## Điểm nối dùng chung đã sửa

- `BE/Modules/App.Modules.PMS/PmsModule.cs` — khối «MOD-14 · F-14-04 / 05 / 06 … (NotificationLog; module #45)»: 3 AddRoutedRepository, 2 AddOptions, 7 AddScoped dịch vụ + 2 AddRoleService, NotificationEventScope, 7 IEventHandler, AddHostedService<NotificationScheduler>
- `BE/Modules/App.Modules.PMS/Persistence/IPmsDbContext.cs` — 3 DbSet (NotificationBatchItems, NotificationScheduleStates, NotificationAlertSeens)
- `BE/Modules/App.Modules.PMS/Persistence/INotificationLogRepository.cs` + `NotificationLogRepository.cs` (#20 tạo) — THÊM CountByStatusAsync, TryAcquireSendLockAsync
- `BE/Modules/App.Modules.PMS/Application/Events/NotificationMilestoneEvent.cs` (tệp MỚI trong thư mục sự kiện chung)
- `FE/src/app/features/main/main.routes.ts` — khối «module 45 NotificationLog»: ba route `notification-log` · `notification-log/schedule` · `notification-log/alerts`

## Việc còn mở

- K75 STUB, GAP job nền (tài khoản dịch vụ), GAP menu một controller, script nới CHECK lý do chờ chạy, FE lượt 2 — xem backlog.md / decisions.md #12–#19
