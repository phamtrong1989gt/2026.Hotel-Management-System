---
module: NotificationSetting
project: PMS          # App.Modules.PMS
feModule: main        # features/main/notification-setting
# scope = glob (từ gốc 1.DzonAI) của DẤU VÂN TAY fp — chuẩn §4. Luôn loại: _session/**, logs/**, bin/**, obj/**, node_modules/**. Dòng bắt đầu `!` = glob LOẠI TRỪ (vd tệp tên ghép của module khác lọt vào `*{M}*`)
# (Khối dưới chỉ là MẪU: `module-session-tool init` GHI ĐÈ bằng scope sinh từ tên module + mọi entity trong model.yaml. Tệp dùng chung / DTO tên riêng thêm tay; kiểm: `scope-gaps`.)
scope:
  - _contracts/_architecture/sql-table/NotificationHotelSetting.sql
  - _contracts/modules/NotificationSetting/**
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*NotificationSetting*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*NotificationHotelSetting*
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/NotificationSetting/**
  - src/Apps/PMS/BE/App.Api.PMS/Export/NotificationSetting/**
  - src/Apps/PMS/FE/src/app/features/main/notification-setting/**
  - src/Apps/PMS/FE/scripts/tests/notification-setting-*.test.mjs
  - src/Apps/PMS/scripts/sql/*notification-setting*
---

# Context — NotificationSetting

## Ý nghĩa module

Quản trị viên xem và sửa chín tham số gửi thông báo của MỘT khách sạn (gộp đơn đoàn, thử lại, chờ gộp lô, chu kỳ quét, hạn lưu địa chỉ nhận, đơn kênh bán) trên một trang; kiểm chéo chặn lưu và hai cảnh báo phải xác nhận (F-14-03 R-14-03-1…36; nhà cung cấp gửi tin dùng của lõi, A-101).

## Đã sinh và đã vibe

| Lớp | Sinh bởi bộ sinh | Thêm bằng vibe |
|---|---|---|
| Spec | PRD · module · model · api (2 action) · screens (1 màn) · ui-debt · `scripts/sql/2026-11-29_sso-092_notification-setting.sql` (pt-dev #44, 2026-11-29) | — |
| BE | entity + EF + repository `NotificationHotelSetting`, dịch vụ, controller `api/main/NotificationSetting`, 4 DTO, 1 lệnh | — |
| FE | `features/main/notification-setting/` (page · model · service · util · i18n vi/en) + khối route | — |
| Test | BE `Tests/App.Tests.PMS/Modules/NotificationSetting/` 51 ca · FE `scripts/tests/notification-setting-{util,wiring,flow}.test.mjs` 30 ca (sau lượt sửa theo review) | — |

## Điểm nối dùng chung đã sửa

- `BE/Modules/App.Modules.PMS/PmsModule.cs` — khối «MOD-14 · F-14-03 … module #44»: `AddRoutedRepository<INotificationHotelSettingRepository,…>` + `AddRoleService<INotificationSettingService,…>`.
- `BE/Modules/App.Modules.PMS/Persistence/IPmsDbContext.cs` — `DbSet<NotificationHotelSetting> NotificationHotelSettings`.
- `BE/Modules/App.Modules.PMS/Persistence/HotelReferenceTables.cs` — bỏ dòng bảng `NotificationProviderConfig` (A-101).
- `FE/src/app/features/main/hotel/i18n/{vi,en}.json` — bỏ nhãn `NotificationProviderConfig` (A-101).
- `FE/src/app/features/main/main.routes.ts` — import `unsavedChangesGuard` + khối «module 44 NotificationSetting».
- `BE/Modules/App.Modules.PMS/README.md` (2 dòng bảng «Hiện có gì») · `BE/Tests/App.Tests.PMS/README.md` (2 dòng) · `scripts/sql/README.md` (mục «Đăng ký chức năng ở SSO», dòng sso-092).
- Dùng lại KHÔNG sửa: `INotificationRuleRepository` + `NotificationRule` + `NotificationTriggerCodes` (#42), `INotificationLogRepository` (#20), `ConcurrentWriteConflict`, `ChangeLogText` (lõi), FE `shift-definition.util.integerOrNull`, lõi `unsaved-changes` + `ConfirmationDialogComponent`.

## Việc còn mở

- Chạy `sso-092` trên CSDL SSO rồi cấp quyền (dev). Bảng `NotificationHotelSetting` phải có trong CSDL PMS (DDL `_architecture/sql-table/`).
- `decisions.md` #8, #9, #12, #15 chờ chốt. UI/UX còn nợ (`ui-debt.md`). Chưa thử trên trình duyệt.
