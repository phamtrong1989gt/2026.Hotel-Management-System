---
module: Shift
project: PMS          # App.Modules.PMS
feModule: main        # features/main/shift
# scope = glob (từ gốc 1.DzonAI) của DẤU VÂN TAY fp — chuẩn §4. Luôn loại: _session/**, logs/**, bin/**, obj/**, node_modules/**. Dòng bắt đầu `!` = glob LOẠI TRỪ (vd tệp tên ghép của module khác lọt vào `*{M}*`)
scope:
  - _contracts/modules/Shift/**
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*Shift*
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Application/TransactionCashReader.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Application/ITransactionCashReader.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Application/Events/ShiftClosedEvent.cs
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/Domain/ENightAuditAction.cs
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/Shift/**
  - src/Apps/PMS/FE/src/app/features/main/shift/**
  - src/Apps/PMS/FE/scripts/tests/shift-*.test.mjs
  - src/Apps/PMS/scripts/sql/*shift*
---

# Context — Shift

## Ý nghĩa module

Ca làm việc (MOD-10): thu ngân mở ca với tiền đầu ca, đóng ca theo hai bước đếm mù, chênh lệch vượt ngưỡng cần người thứ hai duyệt, quản lý đóng cưỡng bức, danh sách ca + báo cáo bàn giao, tham số kiểm soát ca. Dữ liệu THEO KHÁCH SẠN; một người chỉ có tối đa một ca chưa đóng mỗi khách sạn. Đợt 1 = F-10-01…06; đợt 2 (A-126) = F-10-07: bên nhận EV-10 / EV-11 ghi ShiftDayCut, kiểm ca NA-11…14 + GATE-06 cho cổng của MOD-11. Nguồn: PRD.md §0, §1.

## Đã sinh và đã vibe

| Lớp | Sinh bởi bộ sinh | Thêm bằng vibe |
|---|---|---|
| Spec | PRD · module · model · api · screens · flow · ui-debt (2026-11-29) | — |
| BE | Domain 12 · Persistence ~19 · Application ~38 · Controller 1 (18 endpoint) | — |
| FE | features/main/shift: danh sách ca + yêu cầu đóng ca + 6 hộp + báo cáo + panel (2026-11-29) | — |
| Test | BE 71 ca Modules.Shift + node 34 ca (shift-util, shift-wiring) | F-10-07: ShiftDayCutTests + ShiftGateCheckTests (BE) · shift-daycut.test.mjs (node) |

## Điểm nối dùng chung đã sửa

- `BE/Modules/App.Modules.PMS/PmsModule.cs` (đăng ký DI 5 repository + khoá hàng + cổng đọc tiền mặt + dịch vụ; F-10-07: bộ ghi mốc + 2 bên nhận + 5 kiểm cổng) · `Persistence/IPmsDbContext.cs` (5 DbSet) · `Application/PmsMappingProfile.cs` (2 ánh xạ đọc) · `scripts/sql/README.md` (1 dòng) · `FE/src/app/features/main/main.routes.ts` (2 route) · `FE/src/assets/i18n-platform/{vi,en}.json` (sinh từ i18n:build) · `Persistence/ShiftRepository.cs` (partial + khoá, từ #25)

## Việc còn mở

- Xem backlog.md (F-10-07, #27, #31, migration CommandRequest) và decisions.md (mặc định chờ xác nhận).
