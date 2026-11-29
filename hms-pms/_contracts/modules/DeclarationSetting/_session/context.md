---
module: DeclarationSetting
project: PMS          # App.Modules.PMS
feModule: main        # features/main/declaration-setting
# scope = glob (từ gốc 1.DzonAI) của DẤU VÂN TAY fp — chuẩn §4. Luôn loại: _session/**, logs/**, bin/**, obj/**, node_modules/**. Dòng bắt đầu `!` = glob LOẠI TRỪ (vd tệp tên ghép của module khác lọt vào `*{M}*`)
# (Khối dưới chỉ là MẪU: `module-session-tool init` GHI ĐÈ bằng scope sinh từ tên module + mọi entity trong model.yaml. Tệp dùng chung / DTO tên riêng thêm tay; kiểm: `scope-gaps`.)
scope:
  - _contracts/modules/DeclarationSetting/**
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*DeclarationSetting*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*StayDeclarationSetting*
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/DeclarationSetting/**
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Persistence/*StayDeclarationRepository.cs
  - src/Apps/PMS/BE/App.Api.PMS/Export/DeclarationSetting/**
  - src/Apps/PMS/FE/src/app/features/main/declaration-setting/**
  - src/Apps/PMS/FE/scripts/tests/declaration-setting-*.test.mjs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*StayDeclarationSetting*
  - src/Apps/PMS/scripts/sql/*declaration-setting*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Persistence/StayGuestNationalityCount.cs
---

# Context — DeclarationSetting

## Ý nghĩa module

Quản trị viên xem và chỉnh bảy tham số khai báo lưu trú của MỘT khách sạn (hạn khai báo, giờ giữ file, năm lưu hồ sơ, ngưỡng tuổi, bộ chuyển đổi) trên một trang cấu hình, kèm ba ô đếm số khách theo loại (F-07-05 R-07-05-1…22).

## Đã sinh và đã vibe

| Lớp | Sinh bởi bộ sinh | Thêm bằng vibe |
|---|---|---|
| Spec | PRD · module · model · api (3 action) · screens (1 màn) · `scripts/sql/2026-11-28_sso-087_declaration-setting.sql` (pt-dev #36, 2026-11-28) | — |
| BE | entity + EF + repository `StayDeclarationSetting`, dịch vụ, controller `api/main/DeclarationSetting`, 5 DTO, 1 lệnh; thêm MỘT hàm đếm vào `StayDeclarationRepository` | — |
| FE | `features/main/declaration-setting/` (page · model · service · util · i18n vi/en) + khối route | — |
| Test | BE `Tests/App.Tests.PMS/Modules/DeclarationSetting/` 60 ca · FE `scripts/tests/declaration-setting-{util,wiring}.test.mjs` 30 ca (sau hai lượt sửa theo review) | — |

## Điểm nối dùng chung đã sửa

- `BE/Modules/App.Modules.PMS/PmsModule.cs` — khối «MOD-07 · F-07-05 … module #36»: `AddRoutedRepository<IStayDeclarationSettingRepository,…>` + `AddRoleService<IDeclarationSettingService,…>`.
- `BE/Modules/App.Modules.PMS/Persistence/IPmsDbContext.cs` — `DbSet<StayDeclarationSetting> StayDeclarationSettings`.
- `BE/Modules/App.Modules.PMS/Persistence/{IStayDeclarationRepository,StayDeclarationRepository}.cs` (tạo ở #11) — thêm `CountCurrentGuestsByNationalityAsync` + sửa một câu chú thích lớp.
- `BE/Modules/App.Modules.PMS/README.md` (2 dòng bảng «Hiện có gì») · `BE/Tests/App.Tests.PMS/README.md` (2 dòng).
- `FE/src/app/features/main/main.routes.ts` — khối «module 36 DeclarationSetting» (route + `canDeactivate`).
- Dùng lại KHÔNG sửa: `CommandRequestGuard`, `ShiftDefinitionRules.TryParseTime / FormatTime`, `ConcurrentWriteConflict`, FE `shift-definition.util` (`integerOrNull`, `minutesOf`, `normalizeTime`, `trimmedText`, `newRequestId`). `HotelReferenceTables` đã có `StayDeclarationSetting` từ trước.

## Việc còn mở

- Chạy `sso-087` trên CSDL SSO rồi cấp quyền (dev). Bảng `StayDeclarationSetting` phải có trong CSDL PMS (DDL `_architecture/sql-table/`).
- `decisions.md` #5 chờ chốt (khách nhiều hồ sơ khác quốc tịch). UI/UX còn nợ (`ui-debt.md`). Chưa thử trên trình duyệt.
